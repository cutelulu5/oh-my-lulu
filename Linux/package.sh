#!/usr/bin/env bash
# Invoked by build-linux.sh --package. Always stage in a fresh directory.
set -euo pipefail
version="$1-1"
arch=$2
dest=$3
binary="$dest/oh-my-lulu"
machine=$(LC_ALL=C readelf -h "$binary" | awk '/Machine:/{print $NF}')
case "$arch/$machine" in
    amd64/X86-64) cpu=x86_64 ;;
    arm64/AArch64) cpu=aarch64 ;;
    *) echo "程序架构 $machine 与目标包架构 $arch 不匹配。" >&2; exit 1 ;;
esac
portable="oh-my-lulu-$1-linux-$cpu"
deb="oh-my-lulu_${version}_${arch}.deb"
shift 3
runner=("$@")
stage=$(mktemp -d "$PWD/build/linux/package.XXXXXXXX")
trap 'rm -rf -- "$stage"' EXIT
# Preserve the executable bit and bundle the notices for the portable build.
mkdir "$stage/$portable"
install -m 755 "$binary" "$stage/$portable/oh-my-lulu"
install -m 644 LICENSE Linux/README.txt "$dest"/dotnet-{LICENSE,THIRD-PARTY-NOTICES}.txt "$stage/$portable/"
tar --sort=name --owner=0 --group=0 --numeric-owner -czf "dist/$portable.tar.gz" -C "$stage" "$portable"
mkdir "$stage/check"
tar -xzf "dist/$portable.tar.gz" -C "$stage/check"
cmp "$binary" "$stage/check/$portable/oh-my-lulu"
test -x "$stage/check/$portable/oh-my-lulu"
(cd dist && sha256sum "$portable.tar.gz" > "$portable.tar.gz.sha256")

pkg="$stage/debian/oh-my-lulu"
doc="$pkg/usr/share/doc/oh-my-lulu"
install -Dm755 "$binary" "$pkg/usr/bin/oh-my-lulu"
desktop-file-validate Linux/oh-my-lulu.desktop
install -Dm644 Linux/oh-my-lulu.desktop "$pkg/usr/share/applications/oh-my-lulu.desktop"
"${runner[@]}" "$binary" --render-icon "$stage/oh-my-lulu.png"
install -Dm644 "$stage/oh-my-lulu.png" "$pkg/usr/share/icons/hicolor/256x256/apps/oh-my-lulu.png"
install -Dm644 LICENSE "$doc/copyright"
install -m644 "$dest"/dotnet-{LICENSE,THIRD-PARTY-NOTICES}.txt "$doc"
mkdir -p "$pkg/DEBIAN"
printf 'Source: oh-my-lulu\n\nPackage: oh-my-lulu\nArchitecture: %s\n' "$arch" > "$stage/debian/control"
# Let dpkg-shlibdeps read the target libraries and their symbols without installing them.
if (( ${#runner[@]} )) && [[ -n ${SYSROOT:-} ]]; then
    for metadata in "$SYSROOT"/debian/*/DEBIAN; do
        [[ -d "$metadata" ]] || { echo "请将目标运行库用 dpkg-deb -R 解包到 SYSROOT/debian/各包名 下。" >&2; exit 1; }
        ln -s -- "${metadata%/DEBIAN}" "$stage/debian/"
    done
fi
deps=$(cd "$stage" && DEB_HOST_ARCH="$arch" dpkg-shlibdeps -O -edebian/oh-my-lulu/usr/bin/oh-my-lulu)
[[ "$deps" == shlibs:Depends=* ]]
cat > "$pkg/DEBIAN/control" <<CONTROL
Package: oh-my-lulu
Version: $version
Section: utils
Priority: optional
Architecture: $arch
Maintainer: Oh My Lulu <368256976+cutelulu5@users.noreply.github.com>
Homepage: https://github.com/cutelulu5/oh-my-lulu
Depends: ${deps#shlibs:Depends=}
Recommends: fonts-noto-cjk
Installed-Size: $(du -sk "$pkg/usr" | cut -f1)
Description: Oh My Lulu desktop pet and reminders for X11
 Two animated capybaras with customizable outfits, interactive gestures
 and a local schedule. Requires an X11 session.
CONTROL
(cd "$pkg" && find usr -type f -print0 | LC_ALL=C sort -z | xargs -0 md5sum > DEBIAN/md5sums)
dpkg-deb --root-owner-group -Zxz --build "$pkg" "dist/$deb"
dpkg-deb -R "dist/$deb" "$stage/check"
cmp "$binary" "$stage/check/usr/bin/oh-my-lulu"
(cd "$stage/check" && md5sum --check DEBIAN/md5sums)
(cd dist && sha256sum "$deb" > "$deb.sha256")

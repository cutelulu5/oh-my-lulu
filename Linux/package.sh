#!/usr/bin/env bash
# Invoked by build-linux.sh --package. Always stage in a fresh directory.
set -euo pipefail
version="$1-1"
portable="oh-my-lulu-$1-linux-x86_64"
deb="oh-my-lulu_${version}_amd64.deb"
stage=$(mktemp -d "$PWD/build/linux/package.XXXXXXXX")
trap 'rm -rf -- "$stage"' EXIT
# Preserve the executable bit and bundle the notices for the portable build.
mkdir "$stage/$portable"
install -m 755 dist/oh-my-lulu "$stage/$portable/oh-my-lulu"
install -m 644 LICENSE Linux/README.txt dist/dotnet-{LICENSE,THIRD-PARTY-NOTICES}.txt "$stage/$portable/"
tar --sort=name --owner=0 --group=0 --numeric-owner -czf "dist/$portable.tar.gz" -C "$stage" "$portable"
mkdir "$stage/check"
tar -xzf "dist/$portable.tar.gz" -C "$stage/check"
cmp dist/oh-my-lulu "$stage/check/$portable/oh-my-lulu"
test -x "$stage/check/$portable/oh-my-lulu"
(cd dist && sha256sum "$portable.tar.gz" > "$portable.tar.gz.sha256")

pkg="$stage/debian/oh-my-lulu"
doc="$pkg/usr/share/doc/oh-my-lulu"
install -Dm755 dist/oh-my-lulu "$pkg/usr/bin/oh-my-lulu"
desktop-file-validate Linux/oh-my-lulu.desktop
install -Dm644 Linux/oh-my-lulu.desktop "$pkg/usr/share/applications/oh-my-lulu.desktop"
dist/oh-my-lulu --render-icon "$stage/oh-my-lulu.png"
install -Dm644 "$stage/oh-my-lulu.png" "$pkg/usr/share/icons/hicolor/256x256/apps/oh-my-lulu.png"
install -Dm644 LICENSE "$doc/copyright"
install -m644 dist/dotnet-{LICENSE,THIRD-PARTY-NOTICES}.txt "$doc"
mkdir -p "$pkg/DEBIAN"
printf 'Source: oh-my-lulu\n\nPackage: oh-my-lulu\nArchitecture: amd64\n' > "$stage/debian/control"
deps=$(cd "$stage" && dpkg-shlibdeps -O -e"debian/oh-my-lulu/usr/bin/oh-my-lulu")
[[ "$deps" == shlibs:Depends=* ]]
cat > "$pkg/DEBIAN/control" <<CONTROL
Package: oh-my-lulu
Version: $version
Section: utils
Priority: optional
Architecture: amd64
Maintainer: Oh My Lulu <368256976+cutelulu5@users.noreply.github.com>
Homepage: https://github.com/cutelulu5/oh-my-lulu
Depends: ${deps#shlibs:Depends=}
Recommends: fonts-noto-cjk
Installed-Size: $(du -sk "$pkg/usr" | cut -f1)
Description: Oh My Lulu desktop pet and reminders for X11
 Two animated capybaras with customizable outfits, interactive gestures
 and a local schedule. Requires an X11 session.
CONTROL
dpkg-deb --root-owner-group -Zxz --build "$pkg" "dist/$deb"
dpkg-deb -x "dist/$deb" "$stage/check"
cmp dist/oh-my-lulu "$stage/check/usr/bin/oh-my-lulu"
(cd dist && sha256sum "$deb" > "$deb.sha256")

#!/usr/bin/env bash
# Build from the repository root. Nothing is installed on the host.
set -euo pipefail
cd -- "$(dirname -- "${BASH_SOURCE[0]}")"
verify=0 desktop=0 package=0 restore=1
for option in "$@"; do
    case "$option" in
        --verify) verify=1 ;;
        --desktop-test) verify=1; desktop=1 ;;
        --package) package=1 ;;
        --no-restore) restore=0 ;;
        -h|--help)
            echo "用法  ./build-linux.sh [--verify] [--desktop-test] [--package] [--no-restore]"
            echo "默认生成 dist/oh-my-lulu。--desktop-test 在独立 Xvfb 桌面测试，--package 生成 deb 包和便携压缩包。"
            exit 0 ;;
        *) echo "未知参数 $option" >&2; exit 2 ;;
    esac
done

case "$(uname -sm)" in
    "Linux x86_64") rid=linux-x64 ;;
    *) echo "请在 x86_64 Linux 上构建。" >&2; exit 1 ;;
esac
# An unpacked SDK can be used on a machine without a system-wide dotnet.
if ! command -v dotnet >/dev/null && [[ -x build/linux-tools/dotnet/dotnet ]]; then
    export DOTNET_ROOT="$PWD/build/linux-tools/dotnet" DOTNET_CLI_HOME="$PWD/build/linux-tools/home"
    export NUGET_PACKAGES="$PWD/build/linux-tools/packages" PATH="$DOTNET_ROOT:$PATH"
fi
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_GENERATE_ASPNET_CERTIFICATE=false
for tool in dotnet g++ ar clang pkg-config; do
    command -v "$tool" >/dev/null || { echo "缺少 $tool，请参照 README 安装构建依赖。" >&2; exit 1; }
done
modules=(Qt5Widgets Qt5Network xcb xcb-shape x11 xext)
pkg-config --print-errors --exists "${modules[@]}"
version=$(sed -n 's/^\[assembly: AssemblyVersion("\([0-9.]*\)\.0")\]$/\1/p' Desktop/Program.cs)
[[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || { echo '无法读取版本号。' >&2; exit 1; }
out="$PWD/build/linux"
mkdir -p "$out" dist
if (( restore )); then dotnet restore Linux/Lulu.csproj -r "$rid"; fi

read -r -a flags <<< "$(pkg-config --cflags "${modules[@]}")"
read -r -a libs <<< "$(pkg-config --libs "${modules[@]}")"
objects=()
for src in Linux/*.cpp; do
    obj="$out/$(basename "$src" .cpp).o"
    if [[ ! -f "$obj" || "$src" -nt "$obj" || Linux/desktop.h -nt "$obj" || build-linux.sh -nt "$obj" ]]; then
        g++ -std=c++17 -O2 -fPIC -Wall -Wextra -Werror "${flags[@]}" -c "$src" -o "$obj"
    fi
    objects+=("$obj")
done
ar rcs "$out/libluluqt.a" "${objects[@]}"
if (( verify )); then
    dotnet build Linux/Lulu.csproj --no-restore -r "$rid" -c Debug -p:LinuxTests=true \
        -p:Optimize=true -o "$out/tests"
    g++ -shared -Wl,-z,defs -o "$out/tests/libluluqt.so" "${objects[@]}" "${libs[@]}"
    dotnet "$out/tests/oh-my-lulu.dll" --verify
fi

dotnet publish Linux/Lulu.csproj --no-restore -c Release -r "$rid" -p:Version="$version" -o "$out/publish"
binary="$out/publish/oh-my-lulu"
"$binary" --version
if (( desktop )); then python3 Tests/LinuxDesktop.py "$binary"; fi

# Keep the native runtime notices alongside the executable and in the package.
install -m 644 LICENSE dist/oh-my-lulu.LICENSE
install -m 644 "$out/publish/LICENSE.TXT" dist/dotnet-LICENSE.txt
install -m 644 "$out/publish/THIRD-PARTY-NOTICES.TXT" dist/dotnet-THIRD-PARTY-NOTICES.txt
install -m 755 "$binary" dist/oh-my-lulu
(cd dist && sha256sum oh-my-lulu > oh-my-lulu.sha256)
if (( package )); then bash Linux/package.sh "$version"; fi

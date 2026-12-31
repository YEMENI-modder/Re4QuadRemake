#!/usr/bin/env bash
# Builds Re4QuadRemake on Linux with Mono and makes Re4QuadRemake.zip, like the GitHub workflow (.github/workflows/main.yml) does on Windows.
# The program itself runs on Windows, Wine or Winlator, not on Linux Mono alone.
#   Debian / Ubuntu: sudo apt install mono-complete curl unzip zip
set -euo pipefail
cd "$(dirname "$0")"

NUGET_URL="${NUGET_URL:-https://www.nuget.org/api/v2/package}"
COMPILER_VERSION=3.11.0
PROJECT=Re4QuadRemake.csproj
TEMP_PROJECT=Re4QuadRemake.linux.csproj
OUT=bin/Release
STAGE=release/Re4QuadRemake
ZIP=Re4QuadRemake.zip

fail() { echo; echo "ERROR: $1" >&2; exit 1; }
trap 'rm -f "$TEMP_PROJECT"' EXIT

echo "[1/4] Looking for the build tools..."
[ -f "$PROJECT" ] || fail "$PROJECT was not found. Put this file next to it."
[ -f packages.config ] || fail "packages.config was not found."
for tool in mono xbuild curl unzip zip; do
    command -v "$tool" >/dev/null || fail "$tool is missing. On Debian or Ubuntu: sudo apt install mono-complete curl unzip zip"
done

echo "[2/4] Restoring the NuGet packages..."
get_package() { # id version
    local folder="packages/$1.$2"
    [ -f "$folder/.done" ] && return
    echo "      $1 $2"
    rm -rf "$folder"
    mkdir -p "$folder"
    curl -fsSL --retry 3 -o "$folder.nupkg" "$NUGET_URL/$1/$2" || fail "$1 $2 could not be downloaded."
    unzip -q -o "$folder.nupkg" -d "$folder" || fail "The package $1 $2 is damaged."
    rm -f "$folder.nupkg"
    touch "$folder/.done"
}
while read -r id version; do
    get_package "$id" "$version"
done < <(tr -d '\r' < packages.config | sed -nE 's/.*<package id="([^"]+)" version="([^"]+)".*/\1 \2/p')

# Windows does not care about upper and lower case in names, Linux does
while read -r hint; do
    [ -e "$hint" ] && continue
    found="$(find packages -ipath "$hint" | head -n 1)"
    [ -n "$found" ] || fail "$hint was not found. Is its package in packages.config?"
    mkdir -p "$(dirname "$hint")"
    cp "$found" "$hint"
done < <(tr -d '\r' < "$PROJECT" | sed -nE 's/.*<HintPath>([^<]+)<.*/\1/p' | tr '\\' '/')

# The compiler of Mono (mcs) can not build this project. Some systems have Roslyn in Mono, the others get it from NuGet.
CSC_DIR=
for folder in "$(dirname "$(readlink -f "$(command -v mono)")")/../lib/mono/4.5" /usr/lib/mono/4.5; do
    if [ -f "$folder/csc.exe" ]; then CSC_DIR="$(cd "$folder" && pwd)"; break; fi
done
if [ -z "$CSC_DIR" ]; then
    get_package Microsoft.Net.Compilers "$COMPILER_VERSION"
    CSC_DIR="$PWD/packages/Microsoft.Net.Compilers.$COMPILER_VERSION/tools"
    [ -f "$CSC_DIR/csc.exe" ] || fail "csc.exe was not found in the compiler package."
    chmod +x "$CSC_DIR/csc.exe"
fi

echo "[3/4] Building..."
# xbuild does not find references that carry a version in their name
sed -E 's/(<Reference Include="[^",]+),[^"]*"/\1"/' "$PROJECT" > "$TEMP_PROJECT"
rm -rf "$OUT"
xbuild "$TEMP_PROJECT" /nologo /v:minimal /p:Configuration=Release /p:Platform=AnyCPU /p:LangVersion=7.3 \
    "/p:CscToolPath=$CSC_DIR" /p:CscToolExe=csc.exe || fail "The build failed. The errors are above."
[ -f "$OUT/Re4QuadRemake.exe" ] || fail "$OUT/Re4QuadRemake.exe was not made."
# xbuild does not understand the wildcard links of these two folders
rm -rf "$OUT/data" "$OUT/lang"
cp -r Add-ons/data Add-ons/lang "$OUT/"

echo "[4/4] Making $ZIP..."
rm -rf release "$ZIP"
mkdir -p "$STAGE/DLLS New"
cp -r "$OUT/." "$STAGE/"
# The DLLs go in "DLLS New", the program puts them in place when it starts. See src/Class/UpdateFiles.cs
mv "$STAGE"/*.dll "$STAGE/DLLS New/"
[ -f "$STAGE/DLLS New/OpenTK.dll" ] || fail "OpenTK.dll is missing in DLLS New."
(cd release && zip -qr "../$ZIP" Re4QuadRemake)

echo
echo "Done."
echo "  Program: $OUT/Re4QuadRemake.exe"
echo "  Release: $ZIP"

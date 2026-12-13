#!/bin/sh
# Run on macOS with the .NET editor and matching desktop export templates installed.
set -eu
project=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)
cd "$project"
editor=${GODOT:-godot}
out="$project/dist"
mkdir -p "$out"
touch "$out/.gdignore"
stage=$(mktemp -d "${TMPDIR:-/tmp}/tank-release.XXXXXX")
trap 'rm -rf "$stage"' EXIT
mkdir -p "$stage/windows" "$stage/linux" "$stage/mac"
dotnet build TankGame.csproj
"$editor" --headless --editor --import
"$editor" --headless --export-release "macOS Universal" "$stage/mac.zip"
"$editor" --headless --export-release "Linux x64" "$stage/linux/TankGame.x86_64"
"$editor" --headless --export-release "Windows x64" "$stage/windows/TankGame.exe"
ditto -x -k "$stage/mac.zip" "$stage/mac"
for platform in mac windows linux; do
  target="$stage/$platform"
  mkdir -p "$target/docs"
  cp LICENSE README.md THIRD_PARTY_NOTICES.md "$target/"
  cp docs/PLAY.md docs/*LICENSE.txt docs/*-THIRD-PARTY-NOTICES.txt "$target/docs/"
done
ditto -c -k --sequesterRsrc "$stage/mac" "$stage/TankTrouble-macOS.zip"
(cd "$stage/windows" && zip -qr "$stage/TankTrouble-Windows-x64.zip" .)
tar -czf "$stage/TankTrouble-Linux-x64.tar.gz" -C "$stage/linux" .
mv "$stage"/TankTrouble-* "$out/"


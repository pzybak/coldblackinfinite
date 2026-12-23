#!/bin/sh
# Build copies of the game that run without any tools installed. usage: tools/package.sh [linux] [windows] [server]   Result: dist/
set -e
cd "$(dirname "$0")/.."; R=$PWD; V=4.7.2; D=$R/tools/godot; G=$D/Godot_v$V-stable_mono_linux.x86_64; T=$D/data/godot/export_templates/$V.stable.mono
export XDG_DATA_HOME=$D/data; [ $# -gt 0 ] || set -- linux windows server; VER=$(git describe --always --dirty)
server() {
  for A in linux-x64 linux-arm64 win-x64; do
    N=coldblackinfinite-server-$A; O=$R/dist/$N; rm -rf "$O"; mkdir -p "$O/licences"
    dotnet publish server -c Release -r $A --self-contained -p:PublishSingleFile=true -p:DebugType=none -o "$O" -v q --nologo
    cp LICENSE NOTICE docs/network.md "$O/"; cp licences/dotnet*.txt licences/LiteNetLib.txt licences/musl-fdlibm.txt "$O/licences/"; echo "$VER" > "$O/VERSION.txt"
    case $A in win*) (cd dist && rm -f "$N.zip" && zip -qr "$N.zip" "$N");; *) cp server/coldblack-server.service "$O/"; tar -C dist -czf "dist/$N.tar.gz" "$N";; esac
  done
}
engine() {
  [ -x "$G" ] || { echo "Run ./run.sh once first; it fetches Godot."; exit 1; }
  if [ ! -e "$T/windows_release_x86_64.exe" ] || [ ! -e "$T/linux_release.x86_64" ]; then
    N=Godot_v$V-stable_mono_export_templates.tpz; U=https://github.com/godotengine/godot/releases/download/$V-stable; mkdir -p "$D/dl" "$T"
    curl -fL "$U/$N" -o "$D/dl/$N"; curl -fsL "$U/SHA512-SUMS.txt" -o "$D/dl/SHA512-SUMS.txt"; (cd "$D/dl" && grep " $N\$" SHA512-SUMS.txt | sha512sum -c -)
    unzip -oqj "$D/dl/$N" templates/version.txt templates/linux_release.x86_64 templates/windows_release_x86_64.exe -d "$T"; rm -r "$D/dl"
  fi
}
for P in "$@"; do
  if [ "$P" = server ]; then server; continue; fi; engine
  O=$R/dist/coldblackinfinite-$P; rm -rf "$O"; mkdir -p "$O"; case $P in windows) F=coldblackinfinite.exe;; linux) F=coldblackinfinite;; *) echo "linux, windows or server"; exit 1;; esac
  (cd client && "$G" --headless --path . --export-release "$P" "$O/$F") > "$R/dist/$P.log" 2>&1 || { tail -20 "$R/dist/$P.log"; exit 1; }
  # Godot reports success even when the game code is missing from the result
  if grep -q "^ERROR" "$R/dist/$P.log" || [ ! -e "$O/$F" ] || ! ls -d "$O"/data_* > /dev/null 2>&1; then grep "^ERROR" "$R/dist/$P.log" | head; echo "The $P package is not usable"; exit 1; fi
  cp LICENSE NOTICE "$O/"; cp -r licences "$O/"; cp client/fonts/OFL-*.txt "$O/licences/"; echo "$VER" > "$O/VERSION.txt"; if [ $P = windows ]; then (cd dist && rm -f "coldblackinfinite-$P.zip" && zip -qr "coldblackinfinite-$P.zip" "coldblackinfinite-$P"); else tar -C dist -czf "dist/coldblackinfinite-$P.tar.gz" "coldblackinfinite-$P"; fi
done
ls -lh dist | grep coldblack

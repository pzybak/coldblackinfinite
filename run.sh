#!/bin/sh
# Build and start the game. Needs the .NET 10 SDK; fetches the official Godot 4.7.2 .NET build on first run.
set -e
cd "$(dirname "$0")"
V=4.7.2-stable; D=tools/godot; N=Godot_v${V}_mono_linux; G=$D/${N}.x86_64
if [ ! -x "$G" ]; then
  mkdir -p $D/dl; U=https://github.com/godotengine/godot/releases/download/$V
  curl -fL "$U/${N}_x86_64.zip" -o "$D/dl/${N}_x86_64.zip"; curl -fL "$U/SHA512-SUMS.txt" -o $D/dl/SHA512-SUMS.txt
  (cd $D/dl && grep " ${N}_x86_64.zip\$" SHA512-SUMS.txt | sha512sum -c -)
  unzip -q "$D/dl/${N}_x86_64.zip" -d $D/dl; mv $D/dl/${N}_x86_64/* $D/; rm -r $D/dl
fi
if head -c 40 client/models/drover.glb | grep -q git-lfs; then echo "The models and textures are missing. Install Git LFS, then run: git lfs install && git lfs pull"; exit 1; fi
dotnet build client -v q
# models and textures are converted once, and again after they change
if [ ! -e client/.godot/assets-ready ] || [ -n "$(find client/models client/textures -newer client/.godot/assets-ready)" ]; then "$G" --headless --path client --import; touch client/.godot/assets-ready; fi
exec "$G" --path client "$@"

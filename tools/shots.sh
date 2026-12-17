#!/bin/sh
# Render the screenshot tour without touching the desktop. usage: tools/shots.sh OUTDIR [name filter]
cd "$(dirname "$0")/../client" && mkdir -p "$1" && if ! dotnet build -v q > "$1/build.log" 2>&1; then grep -E "error" "$1/build.log" | sort -u; exit 1; fi
G=../tools/godot/Godot_v4.7.2-stable_mono_linux.x86_64; if [ -n "$(find models textures sounds -newer .godot/assets-ready 2>/dev/null)" ] || [ ! -e .godot/assets-ready ]; then "$G" --headless --path . --import > "$1/import.log" 2>&1; touch .godot/assets-ready; fi
xvfb-run -a -s "-screen 0 1600x900x24" ../tools/godot/Godot_v4.7.2-stable_mono_linux.x86_64 --path . --audio-driver Dummy -- --tour "$1" $2 2>&1 | grep -v "^$"

#!/bin/sh
# Rebuild the models in client/models with Blender. usage: art/build.sh [model name...]
cd "$(dirname "$0")/.." || exit 1
mkdir -p art/.cache && dotnet run -c Release --project tests -- --solids art/.cache > /dev/null
blender -b --factory-startup --python-exit-code 1 -P art/build.py -- "$@" 2>&1 | grep -E "triangles|no collision|Error|error|File|line" 
case " $* " in *" crew"*|"  ") blender -b --factory-startup --python-exit-code 1 -P art/far.py 2>&1 | grep -E "far:|no colour|Error|error";; esac

#!/bin/sh
# Rebuild the models in client/models with Blender. usage: art/build.sh [model name...]
cd "$(dirname "$0")/.." && blender -b --factory-startup --python-exit-code 1 -P art/kestrel.py -- "$@" 2>&1 | grep -E "triangles|Error|error|File|line" 

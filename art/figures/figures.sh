#!/bin/bash
# Makes people. usage: art/figures/figures.sh look NAME...   draws figures of cast3.py (suit3 crew3 docker3 ... p1 to p10) into art/.cache/figures/
#                      art/figures/figures.sh game           builds the player and the suit for the game (client/models/fig_*.glb, client/textures/fig_*)
# See README.md here for what has to be fetched first.
cd "$(dirname "$0")/../.." || exit 1; W=$PWD/art/.cache/figures; export BLENDER_USER_RESOURCES=$W/blender; mkdir -p "$W"
bl() { timeout 300 blender -b -t 4 --python-exit-code 1 -P "$@"; }
look() { bl art/figures/cast3.py -- "$1" > "$W/$1.log" 2>&1; echo "$1: exit $?"; grep -hE "TRIS|Error" "$W/$1.log" | grep -v HIPEW; }
light() { [ -e "$W/$1.blend" ] || look "$1"; bl art/figures/light.py -- "$W/$1.blend" "$W/light" "$2" "$3" > "$W/$2.log" 2>&1; echo "$2: exit $?"; grep -hE "OUT|Error" "$W/$2.log" | grep -v HIPEW; }
case "$1" in
look) shift; export -f bl look; export W; printf '%s\n' "$@" | xargs -P 3 -I{} bash -c 'look {}';;
game) light crew3 fig_crew 26000 & light suit3 fig_suit 30000 & wait; cp "$W"/light/fig_*.glb client/models/ && cp "$W"/light/textures/fig_* client/textures/;;
*) sed -n 2,4p art/figures/figures.sh;;
esac

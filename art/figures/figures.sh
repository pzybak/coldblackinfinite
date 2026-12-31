#!/bin/bash
# Makes people. usage: art/figures/figures.sh look NAME...   draws figures of cast3.py (suit3 crew3 docker3 ... p1 to p10) into art/.cache/figures/
#                      art/figures/figures.sh game           builds the pressure suit for the game (client/models/fig_suit.glb, client/textures/fig_suit_*)
#                      art/figures/figures.sh pieces [NAME...]   builds the clothes that mix (parts.py) into art/.cache/figures/pieces/
#                      art/figures/figures.sh heads|install   builds the heads, hands and rough bodies; copies all pieces into client/ and makes their light twins
#                      art/figures/figures.sh walk            makes the twelve light bodies of the city crowds from the pieces, into client/
# See README.md here for what has to be fetched first.
cd "$(dirname "$0")/../.." || exit 1; W=$PWD/art/.cache/figures; export BLENDER_USER_RESOURCES=$W/blender; mkdir -p "$W"
bl() { timeout 300 blender -b -t 4 --python-exit-code 1 -P "$@"; }
look() { bl art/figures/cast3.py -- "$1" > "$W/$1.log" 2>&1; echo "$1: exit $?"; grep -hE "TRIS|Error" "$W/$1.log" | grep -v HIPEW; }
light() { [ -e "$W/$1.blend" ] || look "$1"; bl art/figures/light.py -- "$W/$1.blend" "$W/light" "$2" "$3" > "$W/$2.log" 2>&1; echo "$2: exit $?"; grep -hE "OUT|Error" "$W/$2.log" | grep -v HIPEW; }
piece() {
  bl art/figures/parts.py -- "$1" > "$W/pc_$1.log" 2>&1 || { echo "$1: not made"; grep -hE "Error|line [0-9]+, in" "$W/pc_$1.log" | grep -v HIPEW; return; }
  case $1 in top*) t=16000 s=1024;; legs*) t=5500 s=1024;; boots*|gear*) t=4500 s=512;; hat*|face*) t=9000 s=512;; *) t=3000 s=512;; esac
  PIECE=1 bl art/figures/light.py -- "$W/pc_$1.blend" "$W/pieces" "wr_$1" $t $s >> "$W/pc_$1.log" 2>&1; echo "$1: exit $? $(grep -hoE 'OUT outfit.*' "$W/pc_$1.log")"; rm -f "$W/pc_$1.blend"; }
case "$1" in
pieces) shift; [ $# = 0 ] && set -- top{0..11} legs{0..2} boots{0..2} gear{1..4}{a,b,c} neck{1,2} face1 hat{1..5}; export -f bl piece; export W; printf '%s\n' "$@" | xargs -P 3 -I{} bash -c 'piece {}';;
look) shift; export -f bl look; export W; printf '%s\n' "$@" | xargs -P 3 -I{} bash -c 'look {}';;
game) SUIT=1 light suit3 fig_suit 30000; bl art/figures/fingers.py -- "$W/suit3.blend" "$W/light/fig_suit.glb" outfit suit grip | grep -E "^FINGER|Error"; cp "$W"/light/fig_suit.glb client/models/; for t in col nrm orm glow id1 id2 id3 crest stripe tape; do cp "$W/light/textures/fig_suit_$t.jpg" client/textures/; done;;
heads) bl art/figures/heads.py -- "$W/pieces" 2>&1 | grep -E "^HEAD|Error" | grep -v HIPEW; bl art/figures/fingers.py -- "$W/crew3.blend" "$W/pieces/hands.glb" skin plain grip,cup,pinch | grep -E "^FINGER|Error"; bl art/figures/fithair.py -- "$W/pieces" 2>&1 | grep -E "Error|line [0-9]" | grep -v HIPEW; bl art/figures/fars.py -- "$W/pieces" 2>&1 | grep -E "^FAR|Error" | grep -v HIPEW;;
walk) mkdir -p "$W/walk"; export -f bl; export W; seq 0 11 | xargs -P 3 -I{} bash -c 'bl art/figures/walk.py -- "$W/pieces" "$W/walk" {} > "$W/walk/{}.log" 2>&1; echo "walk{}: exit $? $(grep -hE "^WALK|Error" "$W/walk/{}.log" | grep -v HIPEW)"'
  cp "$W"/walk/walk*.glb client/models/people/; for t in col nrm; do magick montage $(for i in $(seq 0 11); do echo "$W/walk/walk${i}_$t.png"; done) -tile 4x3 -geometry 512x512+0+0 -depth 8 -define png:color-type=2 "client/textures/walk_$t.png"; done;;
install) python3 -I art/figures/install.py; ls client/models/people/{wr_*,hair*,hands,head?,head??}.glb client/models/fig_suit.glb | xargs -P 4 -n 11 bash -c 'timeout 200 blender -b -t 3 --python-exit-code 1 -P art/figures/mids.py -- "$@"' _ 2>&1 | grep -E "Error|line [0-9]"; echo "light twins: $(ls client/models/people/mid_*.glb client/models/mid_*.glb | wc -l)";;
*) sed -n 2,6p art/figures/figures.sh;;
esac

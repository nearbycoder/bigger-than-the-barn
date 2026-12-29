#!/bin/bash
# Photographs models from build/models:  tools/peek.sh spoon teacup      -> build/peek/<name>.png (two views side by side: 3/4 front, 3/4 back from above)
#   VIEWS="0,10 90,10 180,30" (yaw,pitch; yaw 0 looks at the model's front, +Z)   ZOOM=2.5 AT=0,-.3,.4 (Blender axes: x, back(-front), up; in radii)   RES=900 SPP=40 SHEET=out.png (all names on one sheet)
. "$(dirname "$0")/os.sh"
R="$(cd "$(dirname "$0")/.." && pwd)"; O="$R/build/peek"; mkdir -p "$O"
one() { "$(command -v blender || echo "$HOME/.local/bin/blender")" -b --factory-startup -P "$R/tools/peek.py" -- "$O/$1" "$1" 2>&1 | grep -E '^!!|Error|error' ; [ -f "$O/$1.0.png" ] && magick $(ls "$O/$1".[0-9].png) +append "$O/$1.png" && unlink "$O/$1.0.png"; for i in 1 2 3 4 5 6 7; do [ -f "$O/$1.$i.png" ] && unlink "$O/$1.$i.png"; done; echo "$O/$1.png"; }
export -f one; export R O; printf "%s\n" "$@" | xargs -P 4 -I{} bash -c 'one {}'
[ -z "$SHEET" ] || { L=(); for n in "$@"; do L+=(-label "$n" "$O/$n.png"); done; magick montage "${L[@]}" -tile 3x -geometry 620x310+4+4 -background '#222' -fill white "$SHEET"; echo "$SHEET"; }

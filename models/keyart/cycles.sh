#!/bin/bash
# Traces pictures with Blender's Cycles instead of Bloodshot (same .shot file, same models):  models/keyart/cycles.sh cut:spoon sit flap:0 hero     SCALE=.5 SPP=48 JOBS=3
R="$(cd "$(dirname "$0")/../.." && pwd)"; export R O="$R/build/keyart" PY="${PY:-python3}" SCALE="${SCALE:-1}" SPP="${SPP:-64}"; mkdir -p "$O"
one() {
  n="${1//[:,]/-}"; case "$1" in cut:*|flap:*|sit|peek) c=clear; f="$n.cut.png" ;; *) c=""; f="$n.png" ;; esac
  s=$("$PY" "$R/models/keyart/shot.py" "$1" "$O/$n.shot" 2>"$O/$n.log" | tail -1) || { cat "$O/$n.log"; return 1; }; s=$(awk -v s="$s" -v k="$SCALE" 'BEGIN{split(s,a,"x"); print int(a[1]*k/2)*2 "x" int(a[2]*k/2)*2}')
  "$HOME/.local/bin/blender" -b --factory-startup -P "$R/models/keyart/blend.py" -- "$O/$n.shot" "$O/$f" "$s" "$SPP" $c 2>&1 | grep -E "Error|error|line [0-9]" ; rm -f "$O/$n.shot"; ls "$O/$f"
}
export -f one; printf "%s\n" "$@" | xargs -P "${JOBS:-3}" -I{} bash -c 'one {}'

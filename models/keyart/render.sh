#!/bin/bash
# Path traces pictures:  models/keyart/render.sh <picture> [...]    e.g. cut:spoon cut:barn sit flap:0 hero icon      SPP=, SCALE=0.5 for a quick look
# Out: build/keyart/<picture>.png (colon becomes -). Cut-outs are traced twice, once as a white shape, to get clean edges.
R="$(cd "$(dirname "$0")/../.." && pwd)"; O="$R/build/keyart"; B="${BLOODSHOT:-$HOME/idle8/bttb-bloodshot}-keyart"; PY="${PY:-python3}"; mkdir -p "$O"
one() {
  n="${1//[:,]/-}"; case "$1" in cut:*|flap:*|sit) m="$O/$n.mask.shot" ;; *) m="" ;; esac
  s=$("$PY" "$R/models/keyart/shot.py" "$1" "$O/$n.shot" $m) || return 1; w=${s%x*} h=${s#*x}; k="${SCALE:-1}"; w=$(awk "BEGIN{print int($w*$k/2)*2}"); h=$(awk "BEGIN{print int($h*$k/2)*2}")
  cd "$B"; KEYART="$O/$n.shot" ./target/bttb_keyart --still "$O/$n.png" --at f0 --size "${w}x$h" --scale 1 2>&1 | tail -3
  if [ -n "$m" ]; then BLOODSHOT_SPP=24 KEYART="$m" ./target/bttb_keyart --still "$O/$n.mask.png" --at f0 --size "${w}x$h" --scale 1 2>&1 | tail -3
    magick "$O/$n.png" \( "$O/$n.mask.png" -colorspace Gray -auto-level \) -alpha off -compose CopyOpacity -composite "$O/$n.cut.png"; fi
  rm -f "$O/$n.shot" "$m"; echo "$O/$n.png"
}
[ -n "$SPP" ] && export BLOODSHOT_SPP="$SPP"; unset SPP; for p in "$@"; do one "$p"; done

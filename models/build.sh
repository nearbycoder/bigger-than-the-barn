#!/bin/bash
# Builds one family of models with Bloodshot, bakes and packs them for the game, and photographs them.
#   models/build.sh <family> [names...]          e.g. models/build.sh small spoon teacup
# Sources: models/<family>/*.blood + models/_kit/*.blood. Out: build/models/*.bsm, game/Assets/Resources/Models/*.bytes, build/peek/<name>.png
# NOPEEK=1 skips the pictures. Each family has its own copy of the Bloodshot checkout, so families build side by side.
. "$(dirname "$0")/../tools/os.sh"
set -e
R="$(cd "$(dirname "$0")/.." && pwd)"; F="${1:?family}"; shift || true; SRC="${BLOODSHOT:-$HOME/idle8/bttb-bloodshot}"; B="$SRC-$F"
[ -d "$B" ] || clone "$SRC" "$B"
D="$B/src/examples/studies/bttb_$F"; mkdir -p "$D" "$R/build/models"; rm -f "${D:?}"/*.blood
for f in "$R"/models/_kit/*.blood "$R"/models/"$F"/*.blood; do sed "s/bloodshot\.FAMILY/bloodshot.bttb_$F/g" "$f" > "$D/$(basename "$f")"; done
cd "$B"; ./scripts/bloodshot build "bttb_$F" 2>&1 | tail -${LINES_:-40}; [ "${PIPESTATUS[0]}" = 0 ] || exit 1
if [ $# -gt 0 ]; then N="$*"; else N="$(./target/bttb_$F . list 2>&1)"; fi
printf "%s\n" $N | xargs -P 6 -n 1 "./target/bttb_$F" "$R/build/models" 2>&1 | grep -v '_l[12]:' || true
cd "$R"; "$R/tools/bake.sh" $N; [ -n "$NOPEEK" ] || "$R/tools/peek.sh" $N

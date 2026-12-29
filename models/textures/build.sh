#!/bin/bash
# Bakes the game's tiling materials with Bloodshot.   models/textures/build.sh [layer names, or extras: noise caustics water env ...]
# Sources: models/textures/*.blood. Tiles: build/tex/*. Sheets: game/Assets/Art/{Surface,Bump,Noise,Caustics,Water,Env}.png. pack.py only puts the channels and tiles together.
set -e
R="$(cd "$(dirname "$0")/../.." && pwd)"; SRC="${BLOODSHOT:-$HOME/idle8/bttb-bloodshot}"; B="$SRC-tex"
[ -d "$B" ] || cp -a --reflink=auto "$SRC" "$B"
D="$B/src/examples/studies/bttb_textures"; mkdir -p "$D" "$R/build/tex" "$R/game/Assets/Art"
cp "$R"/models/textures/*.blood "$D/"
cd "$B"; ./scripts/bloodshot build bttb_textures 2>&1 | tail -${LINES_:-40}; [ "${PIPESTATUS[0]}" = 0 ] || exit 1
if [ $# -gt 0 ]; then N="$*"; else N="$("$B/target/bttb_textures" list 2>&1)"; fi
printf "%s\n" $N | xargs -P 12 -n 1 "$B/target/bttb_textures" "$R/build/tex"
"${PY:-$HOME/idle8/bttb-venv/bin/python}" "$R/models/textures/pack.py" "$R"

#!/bin/bash
# Builds the key art film in its own copy of the Bloodshot checkout.  Then: models/keyart/shot.py <picture> writes a .shot, models/keyart/render.sh renders it.
set -e
R="$(cd "$(dirname "$0")/../.." && pwd)"; SRC="${BLOODSHOT:-$HOME/idle8/bttb-bloodshot}"; B="$SRC-keyart"; [ -d "$B" ] || cp -a --reflink=auto "$SRC" "$B"
mkdir -p "$B/src/examples/studies/bttb_keyart"; cp "$R/models/keyart/keyart.blood" "$B/src/examples/studies/bttb_keyart/main.blood"; cd "$B"; ./scripts/bloodshot build bttb_keyart

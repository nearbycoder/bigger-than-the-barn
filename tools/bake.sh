#!/bin/bash
# tools/bake.sh name...   build/models/<name>*.bsm -> game/Assets/Resources/Models/<name>*.bytes. Models listed in AIR have no ground under them.
. "$(dirname "$0")/os.sh"
R="$(cd "$(dirname "$0")/.." && pwd)"; mkdir -p "$R/build/bin" "$R/game/Assets/Resources/Models"
[ "$R/build/bin/bake" -nt "$R/tools/bake.c" ] || { { if [ -n "$MAC" ]; then cc -O3 -mcpu=native -Xclang -fopenmp -I"$BREW/opt/libomp/include" -o "$R/build/bin/bake.$$" "$R/tools/bake.c" -L"$BREW/opt/libomp/lib" -lomp -lm; else gcc -O3 -march=native -fopenmp -o "$R/build/bin/bake.$$" "$R/tools/bake.c" -lm; fi; } && mv "$R/build/bin/bake.$$" "$R/build/bin/bake"; }
AIR=" dragon jackdaw swallow cloud colander scarf goggles cape collar crown mother_head mother_claw "
for n in "$@"; do G=1; [[ "$AIR" == *" $n "* ]] && G=0; for l in "" _l1 _l2; do [ -f "$R/build/models/$n$l.bsm" ] && OMP_NUM_THREADS=8 "$R/build/bin/bake" "$R/build/models/$n$l.bsm" "$R/game/Assets/Resources/Models/$n$l.bytes" $G; done; done; exit 0

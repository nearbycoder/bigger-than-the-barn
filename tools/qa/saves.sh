#!/bin/bash
# Save tests with the built game, in a private home, never the real saves:   tools/qa/saves.sh [--game <file>]
#   write, load again, damaged save, both copies damaged, a save from a newer version, a save from an older one, export and import.
# Each run is a fresh start of the game. Exit 0 when every one passes. Pictures and logs: build/shots/saves/<step>
. "$(dirname "$0")/../os.sh"
set -uo pipefail; T="$(cd "$(dirname "$0")/.." && pwd)"; R="$(cd "$T/.." && pwd)"; O="$R/build/shots/saves"; X=("$@"); BAD=0; mkdir -p "$O/home"; H="$O/home"; rm -rf "$H/unity3d" "$H/Library"; export XDG_CONFIG_HOME="$H"; [ -z "$MAC" ] || { export CFFIXED_USER_HOME="$H"; mkdir -p "$H/Library/Application Support" "$H/Library/Preferences"; }
run() { local n="$1" s="$2"; "$T/play.sh" "$s" "$O/$n" --size 960x540 --limit 300 "${X[@]}" -- -save > "$O/$n.txt" 2>&1; local c=$?; if [ $c = 0 ]; then echo "good  $n"; else echo "BAD   $n (exit $c, $O/$n.txt)"; grep -aE "FAIL|expected|PILOT|no build for this computer|no report" "$O/$n.txt" | head -5 | sed 's/^/      /'; BAD=1; fi; [ $c = 2 ] && exit 2; return 0; }
need() { if eval "$2"; then echo "good  $1"; else echo "BAD   $1"; BAD=1; fi; }
# header KIT1|version|sequence|time|crc of "version|sequence|time|json", then the json
edit() { python3 -I - "$1" "$2" <<'P'
import sys, zlib
p, how = sys.argv[1:]; b = open(p, 'rb').read(); head, js = b.split(b'\n', 1); h = head.decode('utf-8-sig').split('|')
if how == 'cut': b = b[:len(b) // 2]
elif how == 'flip': i = len(b) * 2 // 3; b = b[:i] + bytes([b[i] ^ 1]) + b[i + 1:]
elif how == 'check':
    assert zlib.crc32(b'|'.join(x.encode() for x in h[1:4]) + b'|' + js) == int(h[4], 16), 'the check sum in this test does not match the game any more'
else:
    h[1] = how; h[4] = '%08x' % zlib.crc32('|'.join(h[1:4]).encode() + b'|' + js); b = '|'.join(h).encode() + b'\n' + js
open(p, 'wb').write(b)
P
}
run write "until ready; new skip; size 3; own claw1; wait 3; save; wait 1; expect saved; state; quit"
F="$(find "$H" -name save.kit | head -1)"; [ -n "$F" ] || { echo "BAD   no save.kit was written under $H"; exit 1; }
edit "$F" check || BAD=1; cp "$F" "$O/good.kit"
only() { local d; d="$(dirname "$F")"; rm -f "$d"/save.kit*; cp "$O/good.kit" "$F"; }
only; run load      "until ready; expect saved; expect !recovered; continue; expect size>=2.9; expect size<4.5; expect owned>=1; shot loaded; quit"
only; run export    "until ready; continue; export; expect size>=2.9; quit"
only; cp "$F" "$F.bak"; edit "$F" cut;  run cut  "until ready; expect recovered; continue; expect size>=2.9; shot message; quit"
only; cp "$F" "$F.bak"; edit "$F" flip; run flip "until ready; expect recovered; continue; expect size>=2.9; quit"
only; cp "$F" "$F.bak"; edit "$F" cut; edit "$F.bak" cut; run both "until ready; expect recovered; expect size<1; new skip; wait 3; save; expect saved; quit"
need "both: the damaged file is kept as .bad" '[ -f "$F.bad" ]'
only; edit "$F" 99; run newer "until ready; expect size<1; new skip; wait 3; save; quit"
need "newer: the newer save is kept as .newer" '[ -f "$F.newer" ]'
only; edit "$F" 0;  run older "until ready; expect !recovered; continue; expect size>=2.9; quit"
[ $BAD = 0 ] && echo "GOOD: saves" || echo "BAD: saves"; exit $BAD

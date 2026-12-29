#!/bin/bash
# Looks at the game without building a player: play mode in a batch-mode editor, about 40 s. Same script words as play.sh (docs/TESTING.md).
#   tools/look.sh "until ready; act 3; goto town; wait 1; shot town; quit" [out folder] [1280x720]
#   tools/look.sh --views "farm=-20,14,-60,20,-8,50 near=@1.4,.3,1.6,200,-4,40" [--act 3] [--dragon 9] [--at town] [--hour 17] [--mood market]      one picture per camera
#   tools/look.sh --models "barn cow church" [--turn 205]      models one by one in the game's light          --shaders   compile every shader and list the errors
# Another editor has the project open? PROJ=<copy>. Pictures: build/shots or the folder. True screen pictures and frame times: tools/play.sh.
. "$(dirname "$0")/os.sh"
set -uo pipefail; T="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$T/.." && pwd)"; [ $# -gt 0 ] || { sed -n 2,7p "$0"; exit 2; }
M=Run; A=(-force-vulkan); [ -z "$MAC" ] || A=(-silent); O="$R/build/shots"; case "$1" in --views) M=Views; A+=(-views "$2"); shift 2;; --models) M=Models; A+=(-models "${2// /,}"); shift 2;; --shaders) exec "$T/unity.sh" Bttb.EditorTools.Peek.Shaders;; *) A+=(-test "$1"); shift;; esac
while [ $# -gt 0 ]; do case "$1" in --*) A+=("-${1#--}" "$2"); shift 2;; [0-9]*x[0-9]*) A+=(-size "$1"); shift;; *) O="$(realpath -m "$1")"; shift;; esac; done
mkdir -p "$O"; NOQUIT=1 LOG="${LOG:-$O/editor.log}" MAX="${MAX:-80}" "$T/unity.sh" "Bttb.EditorTools.Peek.$M" "${A[@]}" -shots "$O" -testout "$O"; C=$?; ls -t "$O"/*.png 2>/dev/null | head -40; exit $C

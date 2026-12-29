#!/bin/bash
# The standard set of pictures (tools/qa/shots.txt): every act and size, dens, night, storm, phone and portrait.
#   tools/shots.sh                all of them, from the built game        tools/shots.sh a3_town a3_den     only these
#   tools/shots.sh --editor ...   from the editor in play mode, when there is no build yet           OUT=<folder> (build/shots/set)
# Makes sheet.jpg with all of them side by side. Exit 1 if any run had errors.
. "$(dirname "$0")/os.sh"
set -uo pipefail; T="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$T/.." && pwd)"; O="${OUT:-$R/build/shots/set}"; mkdir -p "$O"; ED=0; W=(); for a in "$@"; do case "$a" in --editor) ED=1;; *) W+=("$a");; esac; done
trim() { sed 's/^[[:space:]]*//;s/[[:space:]]*$//'; }; BAD=0; declare -A BY; ORDER=(); ALL=()
while IFS='|' read -r n s c; do n="$(echo "$n" | trim)"; [ -z "$n" ] || [ "${n:0:1}" = "#" ] && continue; [ ${#W[@]} -gt 0 ] && [[ ! " ${W[*]} " == *" $n "* ]] && continue; s="$(echo "$s" | trim)"; c="$(echo "$c" | trim)"; [ -n "${BY[$s]:-}" ] || ORDER+=("$s"); BY[$s]="${BY[$s]:-} log == $n; $c; shot $n; follow; hour -1; ui 1;"; ALL+=("$n"); done < "$T/qa/shots.txt"
for s in "${ORDER[@]}"; do echo "== $s"; S="until ready;${BY[$s]} quit"; if [ $ED = 1 ]; then "$T/look.sh" "$S" "$O/$s" "$s" --most 1500; else "$T/play.sh" "$S" "$O/$s" --size "$s" --fresh --limit 1200; fi || BAD=1; mv -f "$O/$s"/*.png "$O/" 2>/dev/null; done
F=(); for n in "${ALL[@]}"; do [ -f "$O/$n.png" ] && F+=("$O/$n.png") || { echo "missing $n"; BAD=1; }; done
[ ${#F[@]} -gt 0 ] && magick montage -font "$R/game/Assets/Resources/UI/Fonts/AlegreyaSans-Medium.ttf" "${F[@]}" -resize 640x360 -geometry 640x360+6+6 -tile 4x -background '#16120f' -fill '#e8dcc8' -label '%t' "$O/sheet.jpg" && echo "$O/sheet.jpg"; exit $BAD

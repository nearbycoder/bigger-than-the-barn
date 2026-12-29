#!/bin/bash
# Proof of the twelve graphics techniques: the same camera, the world standing still, each technique on and then off. Scenes and cameras: tools/qa/proof.txt
#   tools/proof.sh            all twelve from the built game -> docs/graphics/NN-name-{on,off}.jpg and docs/GRAPHICS.md with the measured difference
#   tools/proof.sh 6 9        only these        tools/proof.sh --editor ...   from the editor        SIZE=1600x900
# Exit 1 when a technique makes less than LEAST (0.35) percent of difference: then it cannot be seen and does not count.
. "$(dirname "$0")/os.sh"
set -uo pipefail; T="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$T/.." && pwd)"; O="$R/build/shots/proof"; D="$R/docs/graphics"; mkdir -p "$O" "$D"; SIZE="${SIZE:-1600x900}"; ED=0; W=(); for a in "$@"; do case "$a" in --editor) ED=1;; *) W+=("$a");; esac; done
trim() { sed 's/^[[:space:]]*//;s/[[:space:]]*$//'; }; S="until ready; tier 3;"; BAD=0
while IFS='|' read -r n f t w c; do n="$(echo "$n" | trim)"; [ -z "$n" ] || [ "${n:0:1}" = "#" ] && continue; [ ${#W[@]} -gt 0 ] && [[ ! " ${W[*]} " == *" $n "* ]] && continue; f="$(printf %02d "$n")-$(echo "$f" | trim)"; c="$(echo "$c" | trim)"; S="$S log == $f; follow; $c; ui 0; wait 1.2; freeze; wait .4; shot $f-on; lab $n 0; wait .5; shot $f-off; lab $n 1; freeze 0; ui 1;"; done < "$T/qa/proof.txt"
if [ $ED = 1 ]; then "$T/look.sh" "$S quit" "$O" "$SIZE" --most 1500; else "$T/play.sh" "$S quit" "$O" --size "$SIZE" --fresh --limit 1200; fi || BAD=1
for f in "$O"/[01][0-9]-*-o*.png; do [ -f "$f" ] && magick "$f" -quality 90 "$D/$(basename "${f%.png}").jpg"; done
{ echo "# Graphics: twelve techniques, on and off"; echo; echo "Taken from the running game by \`tools/proof.sh\`: same camera, same moment, one switch. The same switches are in the game under Settings, Graphics lab. *Difference* is the average change over the whole picture; *touched* is the share of pixels that change visibly (more than 3 percent)."; echo
  echo "| # | Technique | On | Off | Difference | Touched | Look at |"; echo "| --- | --- | --- | --- | --- | --- | --- |"
  while IFS='|' read -r n f t w c; do n="$(echo "$n" | trim)"; [ -z "$n" ] || [ "${n:0:1}" = "#" ] && continue; f="$(printf %02d "$n")-$(echo "$f" | trim)"; t="$(echo "$t" | trim)"; w="$(echo "$w" | trim)"; A="$D/$f-on.jpg"; B="$D/$f-off.jpg"; if [ -f "$A" ] && [ -f "$B" ]; then
      M=$(magick "$A" "$B" -compose difference -composite -colorspace gray -format '%[fx:mean*100]' info: 2>/dev/null); U=$(magick "$A" "$B" -compose difference -composite -colorspace gray -threshold 3% -format '%[fx:mean*100]' info: 2>/dev/null); M=$(printf %.2f "$M"); U=$(printf %.1f "$U")
      if awk "BEGIN{exit !($M < ${LEAST:-0.35})}"; then echo "WEAK $f: only $M percent" >&2; echo weak >> "$O/.weak"; fi; echo "$f difference $M percent, touched $U percent" >&2; echo "| $(printf %02d "$n") | $t | ![on](graphics/$f-on.jpg) | ![off](graphics/$f-off.jpg) | $M % | $U % | $w |"
    else echo "missing $f" >&2; echo weak >> "$O/.weak"; echo "| $(printf %02d "$n") | $t | not taken yet | | | | $w |"; fi; done < "$T/qa/proof.txt"; } > "$R/docs/GRAPHICS.md"
[ -f "$O/.weak" ] && { BAD=1; unlink "$O/.weak"; }; echo "docs/GRAPHICS.md"; exit $BAD

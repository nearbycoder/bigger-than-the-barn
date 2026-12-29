#!/bin/bash
# Cuts the trailer and the silent loop from the films in build/shots/films (tools/qa/films.txt), with the game's own music.
#   tools/trailer.sh           -> press/trailer.mp4 (1920x1080, 60 fps), press/loop.mp4 (1280x720, silent)
# The cut is tools/qa/trailer.txt: film | from (s) | length (s) | words over it ("-" for none)
set -euo pipefail; R="$(cd "$(dirname "$0")/.." && pwd)"; F="$R/build/shots/films"; W="$R/build/tmp/cut"; mkdir -p "$W" "$R/press"; rm -f "$W"/*; FONT="$R/game/Assets/Resources/UI/Fonts/Caprasimo-Regular.ttf"; n=0; L=0; : > "$W/list"
while IFS='|' read -r f a d t; do f="$(echo $f)"; [ -z "$f" ] || [ "${f:0:1}" = "#" ] && continue; a="$(echo $a)"; d="$(echo $d)"; t="$(echo "$t" | sed 's/^ *//;s/ *$//')"; o="$W/$(printf %02d $n).mp4"; n=$((n+1)); L=$(awk "BEGIN{print $L+$d}")
  E=(-an -r 60 -c:v libx264 -preset fast -crf 15 -pix_fmt yuv420p)
  if [ "$f" = card ]; then ffmpeg -v error -y -loop 1 -t "$d" -i "$R/$a" -vf "scale=2112:1188:force_original_aspect_ratio=increase,crop=2112:1188,zoompan=z='1.0+0.0004*on':x='iw/2-(iw/zoom/2)':y='ih/2-(ih/zoom/2)':d=1:s=1920x1080:fps=60" "${E[@]}" -t "$d" "$o" < /dev/null
  elif [ "$t" = - ]; then ffmpeg -v error -y -ss "$a" -t "$d" -i "$F/$f.mp4" "${E[@]}" "$o" < /dev/null
  else magick -size 1920x220 xc:none -font "$FONT" -pointsize 74 -gravity center -fill '#1a0d06' -annotate +0+4 "$t" -blur 0x10 -channel A -evaluate multiply 1.6 +channel \( -size 1920x220 xc:none -font "$FONT" -pointsize 74 -gravity center -fill '#fff0cf' -annotate +0+0 "$t" \) -composite "$W/t$n.png"
    ffmpeg -v error -y -ss "$a" -t "$d" -i "$F/$f.mp4" -loop 1 -t "$d" -i "$W/t$n.png" -filter_complex "[1]format=rgba,fade=in:st=0.15:d=0.3:alpha=1,fade=out:st=$(awk "BEGIN{print $d-.4}"):d=0.3:alpha=1[t];[0][t]overlay=0:H-300" "${E[@]}" -t "$d" "$o" < /dev/null; fi
  echo "file '$o'" >> "$W/list"; done < "${CUT:-$R/tools/qa/trailer.txt}"
M="$R/game/Assets/Resources/Music/${MUSIC:-theme_3}.ogg"
ffmpeg -v error -y -f concat -safe 0 -i "$W/list" -ss "${AT:-0}" -t "$L" -i "$M" -filter_complex "[0:v]fade=in:0:20,fade=out:st=$(awk "BEGIN{print $L-.8}"):d=0.8[v];[1:a]loudnorm=I=-15:TP=-1.5,afade=in:d=0.15,afade=out:st=$(awk "BEGIN{print $L-2}"):d=2[a]" -map '[v]' -map '[a]' -c:v libx264 -preset slow -crf 24 -maxrate 6M -bufsize 12M -pix_fmt yuv420p -c:a aac -b:a 192k -movflags +faststart -map_metadata -1 "$R/press/trailer.mp4"
echo "trailer $L s, $(du -h "$R/press/trailer.mp4" | cut -f1)"
# The loop: tools/qa/loop.txt (film | from | length), hard cuts, no sound, no words
rm -f "$W/list2"; n=0; while IFS='|' read -r f a d; do f="$(echo $f)"; [ -z "$f" ] || [ "${f:0:1}" = "#" ] && continue; o="$W/l$n.mp4"; n=$((n+1)); ffmpeg -v error -y -ss "$(echo $a)" -t "$(echo $d)" -i "$F/$f.mp4" -an -r 30 -vf scale=1280:720:flags=lanczos -c:v libx264 -preset fast -crf 14 -pix_fmt yuv420p "$o" < /dev/null; echo "file '$o'" >> "$W/list2"; done < "$R/tools/qa/loop.txt"
ffmpeg -v error -y -f concat -safe 0 -i "$W/list2" -an -c:v libx264 -preset slow -b:v 2700k -maxrate 4M -bufsize 6M -pix_fmt yuv420p -movflags +faststart -map_metadata -1 "$R/press/loop.mp4"
echo "loop $(ffprobe -v error -show_entries format=duration -of csv=p=0 "$R/press/loop.mp4") s, $(du -h "$R/press/loop.mp4" | cut -f1)"

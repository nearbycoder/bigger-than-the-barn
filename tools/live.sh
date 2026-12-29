#!/bin/bash
# The project that the editor has open is a copy, so that people can go on writing in game/ while Unity imports:   tools/live.sh in | back | path
#   in    game/ -> build/live/game (scripts, shaders, models). Library stays.      back   what Setup made there (Refs, settings, scene, metas) -> game/
. "$(dirname "$0")/os.sh"
set -euo pipefail; R="$(cd "$(dirname "$0")/.." && pwd)"; L="$R/build/live/game"; mkdir -p "$L"
X=(--exclude /Library --exclude /Temp --exclude /Logs --exclude /UserSettings --exclude /obj --exclude /.git --exclude '*.csproj' --exclude '*.slnx' --exclude /NuGet.config --exclude /global.json --exclude .DS_Store)
case "${1:-in}" in
  in) rsync -a --delete --exclude /ProjectSettings --exclude /Assets/Settings --exclude /Assets/Scenes --exclude Refs.asset --exclude Refs.asset.meta "${X[@]}" --filter='P *.meta' "$R/game/" "$L/"; for d in ProjectSettings Assets/Settings Assets/Scenes; do [ -d "$L/$d" ] || rsync -a "$R/game/$d" "$L/$(dirname $d)/"; done;;
  back) rsync -a "$L/ProjectSettings" "$R/game/"; for d in Settings Scenes; do rsync -a "$L/Assets/$d" "$R/game/Assets/"; done; [ ! -f "$L/Assets/Resources/Refs.asset" ] || cp -p "$L"/Assets/Resources/Refs.asset* "$R/game/Assets/Resources/"; rsync -a --ignore-existing --include '*/' --include '*.meta' --exclude '*' "$L/Assets/" "$R/game/Assets/"; rsync -a "$L/Packages/" "$R/game/Packages/"; rsync -a "$L"/Assets/*.asset "$L"/Assets/*.asset.meta "$R/game/Assets/";;
  path) echo "$L";;
esac

#!/bin/bash
# Plays the whole story without Unity (rules only), as a careful, a sloppy and an idle player, in a few seconds. Fails when anything is out of reach, dull for four minutes, not a number, or lost in a save.
#   tools/bot.sh [--seeds 5] [--player careful] [--all]     --all prints every event of the first run
#   tools/bot.sh --write                                    also writes docs/BALANCE.md
#   tools/bot.sh --tune                                     prints the prices that would make each upgrade come on time
. "$(dirname "$0")/os.sh"
set -e
R="$(cd "$(dirname "$0")/.." && pwd)"; V=$(awk '/m_EditorVersion:/{print $2}' "$R/game/ProjectSettings/ProjectVersion.txt" 2>/dev/null || true); D="${DOTNET_DIR:-$(unity_data "${V:-7000.0.0b2}")/DotNetSdk}"
[ -x "$D/dotnet" ] || { echo "no .NET SDK at $D (set DOTNET_DIR)"; exit 2; }
ARGS=(); for a in "$@"; do if [ "$a" = --write ]; then ARGS+=(--md "$R/docs/BALANCE.md"); else ARGS+=("$a"); fi; done
FILES=(); while IFS= read -r f; do FILES+=("$f"); done < <(find "$R/tools/bot" "$R/game/Assets/Rules" -name '*.cs' | sort)
KEY=$(cat "${FILES[@]}" | sha1sum | cut -c1-16); O="$R/build/bot/$KEY"; export DOTNET_ROOT="$D" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
if [ ! -f "$O/ok" ]; then
  mkdir -p "$O"; CSC=$(ls -d "$D"/sdk/*/Roslyn/bincore/csc.dll | tail -1); FW=$(ls -d "$D"/shared/Microsoft.NETCore.App/* | tail -1); VER=$(basename "$FW")
  { printf '%s\n' -nologo -optimize+ -debug:embedded -langversion:latest -nullable:disable -nowarn:1701,1702,8632,0649,0414,0169 "-out:\"$O/bot.dll\""; for r in "$FW"/System*.dll "$FW"/netstandard.dll "$FW"/mscorlib.dll; do case "$r" in *Native*) ;; *) echo "-r:\"$r\"";; esac; done; printf '"%s"\n' "${FILES[@]}"; } > "$O/bot.rsp"
  "$D/dotnet" exec "$CSC" -noconfig "@$O/bot.rsp" || exit 2
  echo "{\"runtimeOptions\":{\"tfm\":\"net${VER%%.*}.0\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$VER\"},\"configProperties\":{\"System.Globalization.Invariant\":true}}}" > "$O/bot.runtimeconfig.json"; touch "$O/ok"
fi
exec "$D/dotnet" exec "$O/bot.dll" "${ARGS[@]}"

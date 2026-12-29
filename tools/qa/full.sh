#!/bin/bash
# Compiles everything the editor compiles (rules, kit, game, editor code) in one go, without starting Unity:  tools/qa/full.sh [only errors mentioning this text]
# Slower than tools/check.sh, but it also covers game/Assets/Editor and the kit's own editor code.
. "$(dirname "$0")/../os.sh"
R="$(cd "$(dirname "$0")/../.." && pwd)"; D="$(unity_data 7000.0.0b2)"; S="$D/DotNetSdk"; export DOTNET_ROOT="$S" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1; CSC=$(ls -d "$S"/sdk/*/Roslyn/bincore/csc.dll | tail -1); FW=$(ls -d "$S"/shared/Microsoft.NETCore.App/* | tail -1); T="$(mktemp -d)"; OS_=LINUX; [ -z "$MAC" ] || OS_=OSX
{ printf '%s\n' -nologo -target:library -langversion:latest -nullable:disable -unsafe -nowarn:1701,1702,8632,0649,0169,0414,0067,0618,0162 -define:UNITY_7000,UNITY_7000_0_OR_NEWER,UNITY_6000_0_OR_NEWER,ENABLE_INPUT_SYSTEM,UNITY_STANDALONE_$OS_,UNITY_STANDALONE,UNITY_EDITOR,UNITY_EDITOR_$OS_ "-out:\"$T/all.dll\""
  for r in "$FW"/System*.dll "$FW"/netstandard.dll "$FW"/mscorlib.dll "$FW"/Microsoft.CSharp.dll; do case "$r" in *Native*) ;; *) echo "-r:\"$r\"";; esac; done; for r in "$D"/Managed/UnityEngine/Unity{Engine,Editor}*.dll; do echo "-r:\"$r\""; done
  for r in "$R"/build/ref/*.dll; do case "$r" in *Bttb*|*Assembly-CSharp*|*Kit.*) ;; *) echo "-r:\"$r\"";; esac; done; find "$R/game/Assets/Rules" "$R/game/Assets/Kit" "$R/game/Assets/Scripts" "$R/game/Assets/Editor" -name '*.cs' | sed 's/.*/"&"/'; } > "$T/all.rsp"
E=$("$S/dotnet" exec "$CSC" -noconfig "@$T/all.rsp" 2>&1 | grep -E 'error' | sed "s#$R/game/##" | sort -u); OK=0; [ -f "$T/all.dll" ] && { OK=1; unlink "$T/all.dll"; }; unlink "$T/all.rsp"; rmdir "$T"
if [ -n "$E" ]; then if [ -n "${1:-}" ]; then echo "$E" | grep -F "$1" | head -40; echo "($(echo "$E" | wc -l) errors in all)"; else echo "$E" | head -60; fi; exit 1; fi; [ $OK = 1 ] && echo "everything compiles" || { echo "the compiler gave no answer"; exit 1; }

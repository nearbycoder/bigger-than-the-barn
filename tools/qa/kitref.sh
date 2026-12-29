#!/bin/bash
# Compiles the kit's runtime into build/ref/Kit.Runtime.dll, so that tools/check.sh understands code that uses Kit.*. Run it again after the kit changes:  tools/qa/kitref.sh
. "$(dirname "$0")/../os.sh"
R="$(cd "$(dirname "$0")/../.." && pwd)"; D="$(unity_data 7000.0.0b2)"; OS_=LINUX; [ -z "$MAC" ] || OS_=OSX; S="$D/DotNetSdk"; export DOTNET_ROOT="$S" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1; CSC=$(ls -d "$S"/sdk/*/Roslyn/bincore/csc.dll | tail -1); FW=$(ls -d "$S"/shared/Microsoft.NETCore.App/* | tail -1); T="$(mktemp)"
{ printf '%s\n' -nologo -target:library -langversion:latest -nullable:disable -unsafe -nowarn:1701,1702,8632,0649,0169,0414,0067,0618,0162 -define:UNITY_7000,UNITY_7000_0_OR_NEWER,UNITY_6000_0_OR_NEWER,ENABLE_INPUT_SYSTEM,UNITY_STANDALONE_$OS_,UNITY_STANDALONE "-out:\"$R/build/ref/Kit.Runtime.new\""
  for r in "$FW"/System*.dll "$FW"/netstandard.dll "$FW"/mscorlib.dll "$FW"/Microsoft.CSharp.dll; do case "$r" in *Native*) ;; *) echo "-r:\"$r\"";; esac; done; for r in "$D"/Managed/UnityEngine/UnityEngine*.dll; do echo "-r:\"$r\""; done
  for r in "$R"/build/ref/*.dll; do case "$r" in *Bttb*|*Assembly-CSharp*|*Editor*|*Kit.Runtime*) ;; *) echo "-r:\"$r\"";; esac; done; find "$R/game/Assets/Kit/Runtime" -name '*.cs' -not -path '*/Editor/*' | sed 's/.*/"&"/'; } > "$T"
E=$("$S/dotnet" exec "$CSC" -noconfig "@$T" 2>&1 | grep -E 'error' | sort -u); unlink "$T"; if [ -n "$E" ]; then echo "$E" | head -20; exit 1; fi; mv "$R/build/ref/Kit.Runtime.new" "$R/build/ref/Kit.Runtime.dll"; echo "build/ref/Kit.Runtime.dll"

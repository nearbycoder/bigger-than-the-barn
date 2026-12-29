#!/bin/bash
mkdir -p /dev/shm/bttb-rig
# run.sh shots.txt out.png
H="$(dirname "$0")"; D=$HOME/Sites/bigger-than-the-barn/game/Assets/Scripts/Dragon; S="$HOME/Unity/Hub/Editor/7000.0.0b2/Editor/Data/DotNetSdk"; export DOTNET_ROOT="$S" DOTNET_CLI_TELEMETRY_OPTOUT=1
CSC=$(ls -d "$S"/sdk/*/Roslyn/bincore/csc.dll | tail -1); FW=$(ls -d "$S"/shared/Microsoft.NETCore.App/* | tail -1)
if [ ! -f "/dev/shm/bttb-rig/rt.dll" ] || [ "$D/DragonRig.Pose.cs" -nt "/dev/shm/bttb-rig/rt.dll" ] || [ "$D/DragonRig.Skin.cs" -nt "/dev/shm/bttb-rig/rt.dll" ] || [ "$H/Main.cs" -nt "/dev/shm/bttb-rig/rt.dll" ]; then
{ echo 'using System.Collections.Generic; using UnityEngine; using Bttb; static partial class T {'; sed -n '/static List<Models.Raw> StandIn()/,$p' "$D/DragonRig.Body.cs" | sed '$d' | sed '$d'; echo '}'; } > "$H/Stand.cs"
{ printf '%s\n' -nologo -target:exe -langversion:latest -nowarn:0649,0169,0414,0162 -optimize; for r in "$FW"/System*.dll "$FW"/netstandard.dll "$FW"/mscorlib.dll; do case "$r" in *Native*) ;; *) echo "-r:\"$r\"";; esac; done; echo "-out:/dev/shm/bttb-rig/rt.dll"; echo "$H/Stub.cs"; echo "$H/Main.cs"; echo "$H/Stand.cs"; echo "$D/DragonRig.Pose.cs"; echo "$D/DragonRig.Skin.cs"; } > "/dev/shm/bttb-rig/rt.rsp"
"$S/dotnet" exec "$CSC" -noconfig "@/dev/shm/bttb-rig/rt.rsp" | grep error | head -20
echo '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}' > "/dev/shm/bttb-rig/rt.runtimeconfig.json"; fi
"$S/dotnet" exec "/dev/shm/bttb-rig/rt.dll" "${MODEL:-$HOME/Sites/bigger-than-the-barn/game/Assets/Resources/Models/dragon.bytes}" "$2" "$1"

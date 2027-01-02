#!/bin/bash
# Lightning Rod's two new looks in the real ultimate, played by the game in the 3D view (ShotRodMock.cs, Docs/LightningRodRework.md), as videos and sheets.
#   Tools/Preview/rodmock.sh <every>[,<from>,<to>] [cloud] [drums] [today]   -> out/rm-<look>.mp4 (at the real speed) and .png (a sheet)
# Their models first: QUICK=1 Tools/Blender/.venv/bin/python Tools/Blender/rod_looks.py Tools/Preview/out/rod/Assets/Resources/Models
# Env: RODZOOM (2), RODX, RODY (the camera), RODSHOTS (s between the enemies' volleys: 0.3), RODLABEL=1 (the time on the sheet), REDUCED=1, RMBUILD=0 (keep the last build), CROP (1120x640), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/rmsrc; mkdir -p $S out/rod; R=../../Assets/Scripts; M=$R/Game/Views/Models; how="${1:-2}"; shift; [ $# = 0 ] && set -- cloud drums
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS="${CLIPFPS:-$((60 / ${how%%,*}))}"
if [ "$RMBUILD" != 0 ]; then
  sed -E '/void (DrawRodAura|DrawRodSparks|DrawRodGlow|DrawRodBoltFx|DrawRodArcFx)\(/{n;s/\{/{ if (ThrOn) return;/}' $R/Game/LightningRodLook.cs > $S/LightningRodLook.cs
  sed 's/^\( *\)ZpDraw(glow);/\1ThrDraw(glow); ZpDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed '/void ZpFloor()/{n;s/{/{ ThrFloor();/}' $M/BallLightning.cs > $S/BallLightning.cs
  sed 's/^\( *\)DrawHelis(t);/\1ThrSolids(t); DrawHelis(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/StageClip(name)/RodMockClip(name, frame) || &/' ShotGpu.cs > $S/ShotGpu.cs
  for h in ThrOn:LightningRodLook ThrDraw:KatanaMoves ThrFloor:BallLightning ThrSolids:WorldRenderer RodMockClip:ShotGpu; do
    grep -q "${h%:*}" "$S/${h#*:}.cs" || { echo "the game's code has moved: the hook ${h%:*} found no place in ${h#*:}.cs"; exit 1; }; done
  skip=$(ls $S/*.cs | xargs -n1 basename | grep -v ShotGpu | sed 's/^/\//; s/$/$/' | paste -sd'|')
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/rodmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/*.cs $R/Core/**/*.cs $(ls $R/Game/**/*.cs | grep -vE "$skip") > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out/rod; names=()
for s in "$@"; do rm -f "rm-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'RODCLIP="$1,'"$how"'" mono "$0" "rm-$1" 3 0.5 1 hud > /dev/null 2> "rm-$1.log"; tail -1 "rm-$1.log"' ../rodmock.exe
for s in "$@"; do names+=("rm-$s"); done
python3 ../../katana.py "${CROP:-1120x640}" "${names[@]}"; mv -f rm-*.mp4 rm-*.png .. 2> /dev/null

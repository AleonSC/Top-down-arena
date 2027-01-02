#!/bin/bash
# Lightning Rod played by the game among shooting enemies, in the 3D view (ShotRodMock.cs, Docs/LightningRodRework.md), as videos and sheets.
#   Tools/Preview/rodmock.sh <every>[,<from>,<to>] [today] [drums]   -> out/rm-<look>.mp4 (at the real speed) and .png (a sheet)
# Clips: today (the look in the game), and drums, the mockup that wasn't picked. Its model first: cd Tools/Blender; QUICK=1 .venv/bin/python rod_looks.py ../Preview/out/rod/Assets/Resources/Models
# Env: RODZOOM (2.25), RODX, RODY (the camera), RODSHOTS (s between the enemies' volleys: 0.3), RODWALK=<px/s> (you run meanwhile), RODMASTER=1, RODBEHIND=1 (enemies behind the cloud), RODFX=0 (Visual effects off), REDUCED=1, RODCOST=1 (ms a frame), RODLABEL=1 (the time on the sheet), RMBUILD=0 (keep the last build), RMTAG (a second name for the clip), CROP (1120x640), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of `drums`: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/rmsrc; mkdir -p $S out/rod; R=../../Assets/Scripts; M=$R/Game/Views/Models; how="${1:-2}"; shift; [ $# = 0 ] && set -- today
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS="${CLIPFPS:-$((60 / ${how%%,*}))}"
if [ "$RMBUILD" != 0 ]; then
  sed -E '/void (DrawRodAura|DrawRodSparks|DrawRodGlow|DrawRodBoltFx|DrawRodArcFx)\(/{n;s/\{/{ if (ThrOn) return;/}' $R/Game/LightningRodLook.cs > $S/LightningRodLook.cs
  sed 's/^\( *\)ZpDraw(glow);/\1ThrDraw(glow); ZpDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed '/void ZpFloor()/{n;s/{/{ ThrFloor();/}' $M/BallLightning.cs > $S/BallLightning.cs
  sed 's/^\( *\)DrawHelis(t);/\1ThrSolids(t); DrawHelis(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/bool ThdMade => /&!ThrOn \&\& /' $M/Thunderhead.cs > $S/Thunderhead.cs
  sed 's/StageClip(name)/RodMockClip(name, frame) || &/' ShotGpu.cs > $S/ShotGpu.cs
  for h in ThrOn:LightningRodLook ThrOn:Thunderhead ThrDraw:KatanaMoves ThrFloor:BallLightning ThrSolids:WorldRenderer RodMockClip:ShotGpu; do
    grep -q "${h%:*}" "$S/${h#*:}.cs" || { echo "the game's code has moved: the hook ${h%:*} found no place in ${h#*:}.cs"; exit 1; }; done
  skip=$(ls $S/*.cs | xargs -n1 basename | grep -v ShotGpu | sed 's/^/\//; s/$/$/' | paste -sd'|')
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/rodmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/*.cs $R/Core/**/*.cs $(ls $R/Game/**/*.cs | grep -vE "$skip") > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out/rod; T="$RMTAG"; names=()
for s in "$@"; do rm -f "rm-$s$T"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'RODCLIP="$1,'"$how"'" mono "$0" "rm-$1'"$T"'" 3 0.5 1 hud > /dev/null 2> "rm-$1'"$T"'.log"; tail -2 "rm-$1'"$T"'.log"' ../rodmock.exe
for s in "$@"; do names+=("rm-$s$T"); done
python3 ../../katana.py "${CROP:-1120x640}" "${names[@]}"; for n in "${names[@]}"; do mv -f "$n.mp4" "$n.png" .. 2> /dev/null; done; true

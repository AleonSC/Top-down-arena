#!/bin/bash
# The Guard's nightstick rework acted out in the 3D view (ShotGuardMock.cs, Docs/GuardRework.md), several at once, as videos and sheets.
#   Tools/Preview/guardmock.sh <every>[,<from>,<to>] <id> ...   -> out/gk-<id>.mp4 (60 a second) and .png (a sheet)
# Ids: today drill twirl hook throw bat whistle pair. Env: GKZOOM, GKLABEL=1 (the clip's time on each frame), GKBUILD=0 (keep the last build), CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first. Needs what gpu.py and Tools/Blender/guard.py need.
cd "$(dirname "$0")"; shopt -s globstar; S=out/gksrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 GUARDBYTES="$PWD/$S/Guard.bytes"
if [ "$GKBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  python3 ../Blender/guard_mock.py "$GUARDBYTES" > $S/poses.log 2>&1 & poses=$!
  sed 's/^\( *\)OaDraw(glow);/\1GkFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/^\( *\)if (idle)$/\1if (GkPose(e, m, going, ref rate)) { }\n\1else if (idle)/; s/^\( *\)FigureCol(m, "Stick"/\1if (!GkNoStick(e)) FigureCol(m, "Stick"/; s/^\( *\)FigureDraw(m);/\1FigureDraw(m); GkExtra(e, m);/' $M/GuardModel.cs > $S/GuardModel.cs
  sed '/void DrawGuardFloor(float t)/{n;s/{/{ if (GkFloor(t)) return;/}' $R/Game/GuardLook.cs > $S/GuardLook.cs
  sed 's/if (game.Rallied(e))/if (!GkAct \&\& game.Rallied(e))/' $R/Game/WardenLook.cs > $S/WardenLook.cs
  sed 's/if (game.Rallied(e))/if (!GkAct \&\& game.Rallied(e))/' $M/SculptedPrison.cs > $S/SculptedPrison.cs
  sed 's/if (StageClip(name)/if (GuardClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q GkFx $S/KatanaMoves.cs && [ "$(grep -c 'GkPose\|GkNoStick\|GkExtra' $S/GuardModel.cs)" = 3 ] && grep -q GkFloor $S/GuardLook.cs && grep -q GkAct $S/WardenLook.cs && grep -q GkAct $S/SculptedPrison.cs && grep -q GuardClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/guardmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/ShotGpu.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/GuardModel.cs$\|/GuardLook.cs$\|/WardenLook.cs$\|/SculptedPrison.cs$') $S/KatanaMoves.cs $S/GuardModel.cs $S/GuardLook.cs $S/WardenLook.cs $S/SculptedPrison.cs > $S/log 2>&1 || { grep error $S/log | head -20; exit 1; }
  wait $poses || { tail -5 $S/poses.log; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do rm -f "gk-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'GUARDMOCK="$1,'"$how"'" mono "$0" "gk-$1" 3 0.5 1 hud > /dev/null 2> "gk-$1.log"' guardmock.exe
for s in "$@"; do names+=("gk-$s"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

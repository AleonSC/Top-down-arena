#!/bin/bash
# The Warden's Thug and its rework's mockups in the 3D view (ShotThugMock.cs, Docs/ThugRework.md), several at once, as videos and sheets.
#   Tools/Preview/thugmock.sh <every>[,<from>,<to>] <id> ...   -> out/tm-<id>.mp4 (60 a second) and .png (a sheet)
# Ids: today throw combo rush break. Env: TMZOOM, TMTIME=1 (the time on each frame, not its caption), TMBUILD=0 (keep the last build), CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Its extra clips are Tools/Blender/thug_mock.py's (needs `bpy`; PY=<python>), kept in out/. The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/tmsrc; F=out/Assets/Resources/Figures; mkdir -p $S $F; R=../../Assets/Scripts; how="$1"; shift
export SAYPX="${SAYPX:-32}" GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1
[ $F/ThugMock.bytes -nt ../Blender/thug_mock.py ] || ${PY:-python3} ../Blender/thug_mock.py "$PWD/$F/ThugMock.bytes" > $S/figure.log 2>&1 || { tail -5 $S/figure.log; exit 1; }
if [ "$TMBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/FigureMesh.Get("Thug")/FigureMesh.Get("ThugMock")/; s/^\( *\)if (!msSteps.TryGetValue(e.Id, out var step))/\1TmLook(e, ref wind, ref jab, ref brace);\n&/; s/^\( *\)FigureEase(step, t, rate);/\1TmPose(m, e, ref rate);\n&/; s/"TapeP", HeavyTape.Mix(PunchTell, hot)/"Tape", HeavyTape.Mix(PunchTell, TmHotR(e, 0f)), 0.8f); FigureCol(m, &/' $M/ThugModel.cs > $S/ThugModel.cs
  sed 's/^\( *\)FigureEase(step, t, 34f);/\1float tmRate = 34f; TmPose(m, e, ref tmRate);\n\1FigureEase(step, t, tmRate);\n\1TmTip(m, e);/' $M/RioterModel.cs > $S/RioterModel.cs
  sed 's/int stage = thrownOn ||/int stage = tmNow != null || thrownOn ||/' $M/SculptedEnemies.cs > $S/SculptedEnemies.cs
  sed 's/^\( *\)OaDraw(glow);/\1TmFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/^\( *\)DrawThugFloor(t);/\1if (!TmFloor(t)) DrawThugFloor(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/if (StageClip(name)/if (ThugClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in "ThugMock ThugModel" "TmLook ThugModel" "TmPose ThugModel" "TmHotR ThugModel" "TmTip RioterModel" "tmNow SculptedEnemies" "TmFx KatanaMoves" "TmFloor WorldRenderer" "ThugClip ShotGpu"; do set -- $h "$@"; grep -q "$1" "$S/$2.cs" || { echo "the game's code has moved: $1 found no place in $2.cs"; exit 1; }; shift 2; done
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/thugmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/ShotGpu.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/ThugModel.cs$\|/RioterModel.cs$\|/SculptedEnemies.cs$\|/KatanaMoves.cs$\|/WorldRenderer.cs$') $S/{ThugModel,RioterModel,SculptedEnemies,KatanaMoves,WorldRenderer}.cs > $S/log 2>&1 || { grep error $S/log | head -20; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do rm -f "tm-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'THUGMOCK="$1,'"$how"'" mono "$0" "tm-$1" 3 0.5 1 hud > /dev/null 2> "tm-$1.log"' thugmock.exe
for s in "$@"; do names+=("tm-$s"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

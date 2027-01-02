#!/bin/bash
# Rescue Hounds acted out in the 3D view (ShotHoundMock.cs; Docs/RescueHounds.md), as a video and a sheet.
#   Tools/Preview/houndmock.sh <every>[,<from>,<to>] <clip> ...   -> out/hh-<clip>.mp4 (at the real speed) and .png (a sheet)
# Clips: hounds, model. The dog's model first: `python Tools/Blender/hound_looks.py Tools/Preview/out/hound` (the Python of Tools/Blender/build.sh's .venv).
# Env: HHZOOM (2.35), HHLABEL=1 (the time on the sheet), REDUCED=1, HHBUILD=0 (keep the last build), CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first. Needs what gpu.py needs, and ffmpeg.
cd "$(dirname "$0")"; shopt -s globstar; S=out/hhsrc; mkdir -p $S; R=../../Assets/Scripts; M=$R/Game/Views/Models; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS="${CLIPFPS:-$((60 / ${how%%,*}))}"
if [ "$HHBUILD" != 0 ]; then
  sed 's/void BmDraw(BmPart p,/void BmDraw0(BmPart p,/' $M/BlenderModel.cs > $S/BlenderModel.cs
  sed 's/bool BmGrunt(Enemy e,/bool BmGrunt0(Enemy e,/; s/bool BmBrute(Enemy e,/bool BmBrute0(Enemy e,/' $M/BasicBlender.cs > $S/BasicBlender.cs
  sed '/void CfThings()/{n;s/{/{ HhThings();/}; /void CfBossDraw(bool glow)/{n;s/{/{ HhAir(glow);/}' $M/CardBossMoves.cs > $S/CardBossMoves.cs
  sed 's/if (ArmCheck(name, frame)/if (HoundClip(name, frame) || ArmCheck(name, frame)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in BlenderModel:BmDraw0 BasicBlender:BmGrunt0 BasicBlender:BmBrute0 CardBossMoves:HhThings CardBossMoves:HhAir ShotGpu:HoundClip; do grep -q "${h#*:}" "$S/${h%%:*}.cs" || { echo "the game's code has moved: no place for the hook $h"; exit 1; }; done
  mcs -langversion:7.2 -d:HOUNDMOCK -nowarn:414,168,1717,169,649,219,618 -out:out/houndmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/**/*.cs $(ls $R/Game/**/*.cs | grep -v '/BlenderModel.cs$\|/BasicBlender.cs$\|/CardBossMoves.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=(); for s in "$@"; do rm -f "hh-$s"-[0-9]*.gpu; names+=("hh-$s"); done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I{} sh -c 'HOUNDCLIP="{},'"$how"'" mono houndmock.exe "hh-{}" 3 0.5 3 hud > /dev/null 2> "hh-{}.log"'
python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"

#!/bin/bash
# The Vein Tithe's rework acted out in the 3D view (ShotTitheMock.cs, Docs/VeinTitheRework.md), as videos and sheets.
#   Tools/Preview/tithemock.sh <every>[,<from>,<to>] <id> ...   -> out/tt-<id>.mp4 (at the real speed) and .png (a sheet)
# Ids: bloodroot openheart. Today's: CASTEVERY=1 CASTFREE=1 CASTAIM=0 CASTCAM=60 CASTZOOM=2 CASTTO=5 CROP=1120x620 cast.sh tt-today a:VeinTithe.
# Env: TTZOOM, TTLABEL=1 (the move's own time on the sheet), TTBUILD=0 (keep the last build), CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4). Needs what gpu.py needs, and ffmpeg.
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/ttsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS="${CLIPFPS:-$((60 / ${how%%,*}))}"
if [ "$TTBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1LkFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/^\( *\)b\.K\.Stepped = true;/\1VtMPose(p, b, v);\n&/' $M/HemoMoves.cs > $S/HemoMoves.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ LkFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/^\( *\)DrawHelis(t);/\1VtMSolids(); DrawHelis(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed '/void DrawAirTrails(/{n;s/{/{ if (LkNow != null) return;/}' $R/Game/AirTrailLooks.cs > $S/AirTrailLooks.cs
  sed 's/if (StageClip(name)/if (TitheClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in LkFx:KatanaMoves VtMPose:HemoMoves LkFloor:MeleeLooks LkLift:LaunchLook VtMSolids:WorldRenderer TitheClip:ShotGpu "if (LkNow:AirTrailLooks"; do
    grep -q "${h%:*}" "$S/${h#*:}.cs" || { echo "the game's code has moved: the hook ${h%:*} found no place in ${h#*:}.cs"; exit 1; }; done
  skip=$(ls $S/*.cs | xargs -n1 basename | grep -v ShotGpu | sed 's/^/\//; s/$/$/' | paste -sd'|')
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/tithemock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/*.cs $R/Core/**/*.cs $(ls $R/Game/**/*.cs | grep -vE "$skip") > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=()
for s in "$@"; do rm -f "tt-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'TITHECLIP="$1,'"$how"'" mono "$0" "tt-$1" 3 0.5 1 hud > /dev/null 2> "tt-$1.log"' tithemock.exe
for s in "$@"; do names+=("tt-$s"); done
python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"

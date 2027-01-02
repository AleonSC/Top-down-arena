#!/bin/bash
# The Nodachi acted out in the 3D view (ShotNodMock.cs), several clips at once, as videos and sheets: the game's own moves, and the two stance changes that weren't picked (Docs/NodachiRework.md).
#   Tools/Preview/nodmock.sh <every> <name>=<move>[+<move>...][,<tail s>] ...   -> out/nd-<name>.mp4 (60 a second) and .png (a sheet)
# Moves: the game's t00-t03 (Arashi), t10-t13 (Mamori), ebb, surge, plain-in plain-out (a switch while they cool down); not picked: root-in root-out iai-in iai-out; wait:<s>.
# Each goes on at the moment the next press would count; the last one plays out. The whole flow: flow=t00+t01+t02+t03+ebb+t10+t11+t12+t13+surge
# Env: NODZOOM (3.3), NODAIM (degrees), NODEXTRA (extra projectiles), NODSAY=1 (the move's name on it), NODBUILD=0 (keep the last build), CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of the unpicked ones: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/ndsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 KNIGHT=1 NOHUD=1
if [ "$NODBUILD" != 0 ]; then
  N=NodachiFxLook.cs
  sed '/void NodDraw(bool glow)/{n;s/{/{ NodMockFx(glow);/};/void NodFloor()/{n;s/{/{ NodMockFloor();/};s/if (fx.Kind != FxKind.NodStep ||/if (fx.Kind != FxKind.NodStep || NodMocks.Hides(fx) ||/;s/^\( *\)from = 9f; to = 0f;/\1from = 9f; to = 0f; if (NodMocks.Lit(code, ref from, ref to)) return;/' $R/Game/$N > $S/$N
  sed 's/if (StageClip(name)/if (NodMockClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  [ "$(grep -c NodMock $S/$N)" = 5 ] && grep -q NodMockClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/nodmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/**/*.cs $(ls $R/Game/**/*.cs | grep -v "/$N\$") $S/$N $S/ShotGpu.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do n="nd-${s%%=*}"; names+=("$n"); rm -f "$n"-[0-9]*.gpu; v="${s#*=}"; t="${v#*,}"; [ "$t" = "$v" ] && t=0; echo "$n ${v%%,*} $t"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'NODCLIP="$2,'"$how"',$3" mono "$0" "$1" 3 0.5 1 hud > /dev/null 2> "$1.log"' nodmock.exe
for s in "$@"; do names+=("nd-${s%%=*}"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

#!/bin/bash
# The Bo Staff's own moves played in the 3D view (ShotBoMock.cs, Docs/BoStaffRework.md), several clips at once, as videos and sheets.
#   Tools/Preview/bomock.sh <every> <name>=<move>[+<move>...][,<tail s>] ...   -> out/bo-<name>.mp4 (60 a second) and .png (a sheet)
# Moves: River: tap reap mill pool; Mountain: ram long falls pillar; the Alt's: kick (into Mountain), gate (into River), plain-in plain-out (a switch while they cool down); wait:<s>.
# Each goes on as the next press would count; the last one plays out. Env: BOZOOM (2.9), BOAIM (degrees), BOLOOK (how far it has turned its aim by the middle of a move), BOEXTRA (extra projectiles),
# BOSAY=1 (the move's name on it), BOBUILD=0 (keep the last build), CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
cd "$(dirname "$0")"; shopt -s globstar; S=out/bosrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 KNIGHT=1 NOHUD=1
if [ "$BOBUILD" != 0 ]; then
  sed 's/if (StageClip(name)/if (BoMockClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q BoMockClip $S/ShotGpu.cs || { echo "ShotGpu.cs has moved: the hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/bomock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/**/*.cs $R/Game/**/*.cs $S/ShotGpu.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do n="bo-${s%%=*}"; names+=("$n"); rm -f "$n"-[0-9]*.gpu; v="${s#*=}"; t="${v#*,}"; [ "$t" = "$v" ] && t=0; echo "$n ${v%%,*} $t"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'BOCLIP="$2,'"$how"',$3" mono "$0" "$1" 3 0.5 1 hud > /dev/null 2> "$1.log"' bomock.exe
for s in "$@"; do names+=("bo-${s%%=*}"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

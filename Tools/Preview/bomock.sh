#!/bin/bash
# The Bo Staff's two-stance rework acted out in the 3D view (ShotBoMock.cs, Docs/BoStaffRework.md), several clips at once, as videos and sheets.
#   Tools/Preview/bomock.sh <every> <name>=<move>[+<move>...][,<tail s>] ...   -> out/bo-<name>.mp4 (60 a second) and .png (a sheet)
# Moves (BoMocks in ShotBoMock.cs): River: tap reap mill pool tail; Mountain: ram long falls pillar lever; the Alt's: perch kick (into Mountain), gate fly (into River); <move>-r: held as River before and after (no stances); wait:<s>. today: the
# game's own chain and shove, played by the game. Each goes on as the next press would count; the last one plays out. Env: BOZOOM (2.9), BOSAY=1 (the move's name on it), BOBUILD=0 (keep the
# last build), CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/bosrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 KNIGHT=1 NOHUD=1
if [ "$BOBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1BoMockFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed '/case WeaponId.BoStaff:  \/\/ (its swing/s/$/\n if (BoMocks.On) return BoBegan(now, out move, out age);/; /bool NjPlace(Player p, WpItem w/{n;s/{/{ if (BoPlace(p, w, ref at, ref x)) return true;/}; s/^\( *\)njGripR = figR; njGripL = figL;/&\n\1if (BoHands(p)) return;/' $M/NinjaMoves.cs > $S/NinjaMoves.cs
  sed 's/^\( *\)WpDraw(w, at, x, w.Px \/ mU);/\1BoSee(p, w, at, x); WpDraw(BoGrown(p, w), at, x, BoGrown(p, w).Px \/ mU);/' $M/WeaponBlender.cs > $S/WeaponBlender.cs
  sed '/void DrawBoStaffPips(Player p, float t)/{n;s/{/{ if (BoMocks.On) return;/}' $R/Game/BoStaffLook.cs > $S/BoStaffLook.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ BoMockFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed 's/if (StageClip(name)/if (BoMockClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q BoMockFx $S/KatanaMoves.cs && [ "$(grep -c 'BoBegan\|BoPlace\|BoHands' $S/NinjaMoves.cs)" = 3 ] && grep -q BoSee $S/WeaponBlender.cs && grep -q BoMocks $S/BoStaffLook.cs && grep -q BoMockFloor $S/MeleeLooks.cs && grep -q BoMockClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/bomock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/NinjaMoves.cs$\|/WeaponBlender.cs$\|/BoStaffLook.cs$\|/MeleeLooks.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do n="bo-${s%%=*}"; names+=("$n"); rm -f "$n"-[0-9]*.gpu; v="${s#*=}"; t="${v#*,}"; [ "$t" = "$v" ] && t=0; echo "$n ${v%%,*} $t"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'BOCLIP="$2,'"$how"',$3" mono "$0" "$1" 3 0.5 1 hud > /dev/null 2> "$1.log"' bomock.exe
for s in "$@"; do names+=("bo-${s%%=*}"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

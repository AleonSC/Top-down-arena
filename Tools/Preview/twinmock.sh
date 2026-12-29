#!/bin/bash
# The Twin Rifle's rework acted out in the 3D view (ShotTwinMock.cs, Docs/TwinRifleRework.md), several moves at once, as videos and sheets.
#   Tools/Preview/twinmock.sh <every>[,<from>,<to>] <move> ...   -> out/tm-<move>.mp4 (60 a second) and .png (a sheet)
# Moves: onetwo redline scissors (Fire) skeet blowback flank biggun dive (Alt). Env: TMZOOM, TMBODY=1 (the camera on the body), TMLABEL=1 (the move's own time on the sheet), TMBUILD=0 (keep the last build),
# CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4). The game's code has nothing of it: copies of three of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/tmsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$TMBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/KtBody KtPose(Player p) => /&RgOn(p) ? RgK(p) : /; s/^\( *\)OaDraw(glow);/\1RgFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/^\( *\)bool ammo = id == WeaponId.OutOfAmmo;/\1if (RgOn(p)) return RgSoldier(p, r, t, col);\n&/' $M/Soldier3D.cs > $S/Soldier3D.cs
  sed 's/if (StageClip(name)/if (TwinMockClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q RgK $S/KatanaMoves.cs && grep -q RgFx $S/KatanaMoves.cs && grep -q RgSoldier $S/Soldier3D.cs && grep -q TwinMockClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/twinmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/ShotGpu.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/Soldier3D.cs$') $S/KatanaMoves.cs $S/Soldier3D.cs > $S/log 2>&1 || { grep error $S/log | head; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do rm -f "tm-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'TWINMOCK="$1,'"$how"'" mono "$0" "tm-$1" 3 0.5 1 hud > /dev/null 2> "tm-$1.log"' twinmock.exe
for s in "$@"; do names+=("tm-$s"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

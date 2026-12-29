#!/bin/bash
# The Double Barrel's rework acted out in the 3D view (ShotDoubleMock.cs, Docs/DoubleBarrelRework.md), several moves at once, as videos and sheets.
#   Tools/Preview/doublemock.sh <every>[,<from>,<to>] <move> ...   -> out/dm-<move>.mp4 (60 a second) and .png (a sheet)
# Moves: popup snap stock (Fire) both backfire circle grapnel hoist (Alt). Env: DMZOOM, DMBODY=1 (the camera on the body), DMLABEL=1 (the move's own time on the sheet), DMBUILD=0 (keep the last build),
# CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4). The game's code has nothing of it: copies of three of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/dmsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$DMBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/KtBody KtPose(Player p) => /&DmOn(p) ? DmK(p) : /; s/^\( *\)OaDraw(glow);/\1DmFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/^\( *\)bool ammo = id == WeaponId.OutOfAmmo;/\1if (DmOn(p)) return DmSoldier(p, r, t, col);\n&/' $M/Soldier3D.cs > $S/Soldier3D.cs
  sed 's/if (StageClip(name)/if (DoubleMockClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q DmK $S/KatanaMoves.cs && grep -q DmFx $S/KatanaMoves.cs && grep -q DmSoldier $S/Soldier3D.cs && grep -q DoubleMockClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/doublemock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/ShotGpu.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/Soldier3D.cs$') $S/KatanaMoves.cs $S/Soldier3D.cs > $S/log 2>&1 || { grep error $S/log | head; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do rm -f "dm-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'DOUBLEMOCK="$1,'"$how"'" mono "$0" "dm-$1" 3 0.5 1 hud > /dev/null 2> "dm-$1.log"' doublemock.exe
for s in "$@"; do names+=("dm-$s"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

#!/bin/bash
# The Scattergun's rework acted out in the 3D view (ShotScatterMock.cs, Docs/ScattergunRework.md), several moves at once, as videos and sheets.
#   Tools/Preview/scattermock.sh <every>[,<from>,<to>] <move> ...   -> out/sx-<move>.mp4 (60 a second) and .png (a sheet)
# Moves: breach slamfire spincock (Fire) skeet dragon overpump blastjump sender (Alt). Env: SXZOOM, SXLABEL=1 (the move's own time on the sheet), SXBUILD=0 (keep the last build), CROP (1080x560),
# SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4). The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/sxsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$SXBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/KtBody KtPose(Player p) => /&SxOn(p) ? SxK(p) : /; s/^\( *\)OaDraw(glow);/\1SxFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/^\( *\)bool ammo = id == WeaponId.OutOfAmmo;/\1if (SxOn(p)) return SxSoldier(p, r, t, col);\n&/' $M/Soldier3D.cs > $S/Soldier3D.cs
  sed 's/if (p.Weapon.Id != WeaponId.Scattergun || p.ScatShells/if (SxNow != null || p.Weapon.Id != WeaponId.Scattergun || p.ScatShells/' $R/Game/TankAltLook.cs > $S/TankAltLook.cs
  sed 's/if (StageClip(name)/if (ScatClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q SxK $S/KatanaMoves.cs && grep -q SxFx $S/KatanaMoves.cs && grep -q SxSoldier $S/Soldier3D.cs && grep -q SxNow $S/TankAltLook.cs && grep -q ScatClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/scattermock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/ShotGpu.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/Soldier3D.cs$\|/TankAltLook.cs$') $S/KatanaMoves.cs $S/Soldier3D.cs $S/TankAltLook.cs > $S/log 2>&1 || { grep error $S/log | head -20; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do rm -f "sx-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'SCATCLIP="$1,'"$how"'" mono "$0" "sx-$1" 3 0.5 1 hud > /dev/null 2> "sx-$1.log"' scattermock.exe
for s in "$@"; do names+=("sx-$s"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

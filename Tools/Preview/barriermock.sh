#!/bin/bash
# The Barrier's rework acted out in the 3D view (ShotBarrierMock.cs, Docs/BarrierRework.md), several at once, as videos and sheets.
#   Tools/Preview/barriermock.sh <every>[,<from>,<to>] <id> ...   -> out/zb-<id>.mp4 (60 a second) and .png (a sheet)
# Ids: today payback toss ball lockup spread; the Deployable Cover's (ShotCoverMock.cs, Docs/CoverRework.md): covtoday kick rampart nest timber flail. Env: ZBZOOM, ZBLABEL=1 (the move's own time on the sheet), ZBBUILD=0 (keep the last build), CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/zbsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1
if [ "$ZBBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/KtBody KtPose(Player p) => /&ZbOn(p) ? ZbK(p) : /; s/^\( *\)OaDraw(glow);/\1ZbFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/^\( *\)bool ammo = id == WeaponId.OutOfAmmo;/\1if (ZbOn(p)) return ZbSoldier(p, r, t, col);\n&/' $M/Soldier3D.cs > $S/Soldier3D.cs
  sed 's/if (p.Weapon.Id != WeaponId.Scattergun || p.ScatShells/if (ZbNow != null || p.Weapon.Id != WeaponId.Scattergun || p.ScatShells/' $R/Game/TankAltLook.cs > $S/TankAltLook.cs
  sed 's/if (StageClip(name)/if (BarClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  sed '/^ *void DrawCover(Zone z, float t)/,/{/s/{/{ if (ZcThings()) return;/' $R/Game/DeployableCoverLook.cs > $S/DeployableCoverLook.cs
  grep -q ZcThings $S/DeployableCoverLook.cs && grep -q ZbK $S/KatanaMoves.cs && grep -q ZbFx $S/KatanaMoves.cs && grep -q ZbSoldier $S/Soldier3D.cs && grep -q ZbNow $S/TankAltLook.cs && grep -q BarClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/barriermock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/ShotGpu.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/Soldier3D.cs$\|/TankAltLook.cs$\|/DeployableCoverLook.cs$') $S/DeployableCoverLook.cs $S/KatanaMoves.cs $S/Soldier3D.cs $S/TankAltLook.cs > $S/log 2>&1 || { grep error $S/log | head -20; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do rm -f "zb-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'BARMOCK="$1,'"$how"'" mono "$0" "zb-$1" 3 0.5 3 hud > /dev/null 2> "zb-$1.log"' barriermock.exe
for s in "$@"; do names+=("zb-$s"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

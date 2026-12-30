#!/bin/bash
# The Grenade Launcher's rework acted out in the 3D view (ShotNadeMock.cs, Docs/GrenadeLauncherRework.md), several moves at once, as videos and sheets.
#   Tools/Preview/nademock.sh <every>[,<from>,<to>] <move> ...   -> out/gx-<move>.mp4 (60 a second) and .png (a sheet)
# Moves: skip daisy mortar (Fire) flash roll rain deliver swing (Alt). Env: GXZOOM, GXLABEL=1 (the move's own time on the sheet), GXBUILD=0 (keep the last build), CROP (1080x560),
# SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4). The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/gxsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$GXBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/KtBody KtPose(Player p) => /&GxOn(p) ? GxK(p) : /; s/^\( *\)OaDraw(glow);/\1GxFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed '0,/^\( *\)bool ammo = id == WeaponId.OutOfAmmo;/s//\1if (GxOn(p)) return GxSoldier(p, r, t, col);\n&/' $M/Soldier3D.cs > $S/Soldier3D.cs
  sed '/void DrawGlPips(Player p)/{n;s/{/{ if (GxNow != null) return;/}' $R/Game/GrenadeLauncherLook.cs > $S/GrenadeLauncherLook.cs
  sed 's/if (StageClip(name)/if (NadeClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q GxK $S/KatanaMoves.cs && grep -q GxFx $S/KatanaMoves.cs && grep -q GxSoldier $S/Soldier3D.cs && grep -q GxNow $S/GrenadeLauncherLook.cs && grep -q NadeClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/nademock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/ShotGpu.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/Soldier3D.cs$\|/GrenadeLauncherLook.cs$') $S/KatanaMoves.cs $S/Soldier3D.cs $S/GrenadeLauncherLook.cs > $S/log 2>&1 || { grep error $S/log | head -20; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do rm -f "gx-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'NADECLIP="$1,'"$how"'" mono "$0" "gx-$1" 3 0.5 1 hud > /dev/null 2> "gx-$1.log"' nademock.exe
for s in "$@"; do names+=("gx-$s"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

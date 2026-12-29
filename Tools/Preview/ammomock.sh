#!/bin/bash
# Out of Ammo's rework acted out in the 3D view (ShotAmmoMock.cs, Docs/OutOfAmmoRework.md), several moves at once, as videos and sheets.
#   Tools/Preview/ammomock.sh <every>[,<from>,<to>] <move> ...   -> out/oa-<move>.mp4 (60 a second) and .png (a sheet)
# Moves: clubs pin stilts (Fire) mincer homerun lastround longlegs cymbals (Alt). Env: OAZOOM, OALABEL=1 (the move's own time on the sheet), OABUILD=0 (keep the last build), CROP (1080x560),
# SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4). The game's code has nothing of it: copies of three of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/oasrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$OABUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/KtBody KtPose(Player p) => /&OaOn(p) ? OaK(p) : /; s/^\( *\)BkDraw(glow);/\1OaFx(glow); BkDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/^\( *\)bool ammo = id == WeaponId.OutOfAmmo;/\1if (OaOn(p)) return OaSoldier(p, r, t, col);\n&/' $M/Soldier3D.cs > $S/Soldier3D.cs
  sed 's/^\( *\)DrawAmmoSmears(p, t);/\1if (OaNow == null) DrawAmmoSmears(p, t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/if (StageClip(name)/if (AmmoClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q OaK $S/KatanaMoves.cs && grep -q OaFx $S/KatanaMoves.cs && grep -q OaSoldier $S/Soldier3D.cs && grep -q OaNow $S/WorldRenderer.cs && grep -q AmmoClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/ammomock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/ShotGpu.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/Soldier3D.cs$\|/WorldRenderer.cs$') $S/KatanaMoves.cs $S/Soldier3D.cs $S/WorldRenderer.cs > $S/log 2>&1 || { grep error $S/log | head; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do rm -f "oa-$s"-[0-9]*.gpu; names+=("oa-$s"); echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'AMMOCLIP="$1,'"$how"'" mono "$0" "oa-$1" 3 0.5 1 hud > /dev/null 2> "oa-$1.log"' ammomock.exe
for s in "$@"; do names+=("oa-$s"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

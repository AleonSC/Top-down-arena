#!/bin/bash
# The Shuriken's rework acted out in the 3D view (ShotStarMock.cs, Docs/ShurikenRework.md), several moves at once, as videos and sheets.
#   Tools/Preview/starmock.sh <every>[,<from>,<to>] <move> ...   -> out/sk-<move>.mp4 (60 a second) and .png (a sheet)
# Moves: crosscut skip buzzsaw (Fire), reel grind rider wire (Alt), today today-alt (the ones in the game, played by the game). Env: LKZOOM (3.05), LKLABEL=1 (the move's own time on the sheet),
# LKBUILD=0 (keep the last build), CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4). The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/sksrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 KNIGHT=1 NOHUD=1
if [ "$LKBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1ZkFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/^\( *\)if (!PwLone \&\& game != null)$/\1if (!ZkBody(p, b, now) \&\& !PwLone \&\& game != null)/' $M/NinjaMoves.cs > $S/NinjaMoves.cs
  sed 's/^\( *\)if (GreatStarHeld(p))  \/\/ the Great Star stance/\1if (ZkHand(p, t)) break;\n&/' $M/HeldWeaponsBlender.cs > $S/HeldWeaponsBlender.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ ZkFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/if (StageClip(name)/if (StarClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q ZkFx $S/KatanaMoves.cs && [ "$(grep -c ZkBody $S/NinjaMoves.cs)" = 1 ] && grep -q ZkHand $S/HeldWeaponsBlender.cs && grep -q ZkFloor $S/MeleeLooks.cs && grep -q LkLift $S/LaunchLook.cs && grep -q StarClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/starmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/NinjaMoves.cs$\|/HeldWeaponsBlender.cs$\|/MeleeLooks.cs$\|/LaunchLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do rm -f "sk-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'STARCLIP="$1,'"$how"'" mono "$0" "sk-$1" 3 0.5 1 hud > /dev/null 2> "sk-$1.log"' starmock.exe
for s in "$@"; do names+=("sk-$s"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

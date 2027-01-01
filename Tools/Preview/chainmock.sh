#!/bin/bash
# The Chain Light rework's mockups (ShotChainMock.cs, Docs/ChainLightRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/chainmock.sh <every> [<look> ...]   -> out/cl-<look>.mp4 (60 a second) and .png (a sheet); no looks: all nine
# Looks: ring live glass (Fire) shackle trip wheel anchor (Alt) today today-alt (the game's own). Env: ORBLABEL=1 (the time on the sheet), ORBZOOM, ORBBODY=1 (the camera on the body), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Needs what gpu.py needs, and ffmpeg. The game's code has nothing of it: copies of a few files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/clsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- ring live glass shackle trip wheel anchor today today-alt
if [ -z "$NOBUILD" ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)DrawHelis(t);/\1DrawChainMock(t); DrawHelis(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/^\( *\)CmWatch(p, b, now, fresh);/\1{ if (!ClPlay(p, b, now)) CmWatch(p, b, now, fresh); }/' $M/SpellMoves.cs > $S/SpellMoves.cs
  sed 's/WpPut("ChainRod");/if (ClNoRod) break; &/' $M/HeldWeaponsBlender.cs > $S/HeldWeaponsBlender.cs
  sed 's/if (StageClip(name)/if (ChainClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q DrawChainMock $S/WorldRenderer.cs && grep -q ClPlay $S/SpellMoves.cs && grep -q ClNoRod $S/HeldWeaponsBlender.cs && grep -q ChainClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/chainmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/SpellMoves.cs$\|/HeldWeaponsBlender.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head; exit 1; }
fi
cd out; names=(); for x in "$@"; do names+=("cl-$x"); rm -f "cl-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "CHAINMOCK=@,$every mono chainmock.exe cl-@ 3 0.5 2 hud > /dev/null 2> cl-@.log || tail -3 cl-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

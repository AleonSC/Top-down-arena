#!/bin/bash
# The Meteor rework's mockups (ShotMeteorMock.cs, Docs/MeteorRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/meteormock.sh <every> [<look> ...]   -> out/mm-<look>.mp4 (60 a second over <every>) and .png (a sheet); no looks: all five
# Looks: now (the game's) grow core skip roll. Env: METEORAT=<s>,<s>,... (only those moments), METEORLABEL=1 (the time on the sheet), METEORZOOM, METEORBODY=1 (the camera on the body), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Needs what gpu.py needs, and ffmpeg. The game's code has nothing of it: copies of three files are compiled here, changed to ask the mockup first. <every> 0: only build it.
cd "$(dirname "$0")"; shopt -s globstar; S=out/mmsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS=$((60 / (every > 0 ? every : 1))); [ $# = 0 ] && set -- now grow core skip roll
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)DrawHelis(t);/\1DrawMeteorMock(t); DrawHelis(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/^\( *\)CmWatch(p, b, now, fresh);/\1{ if (!MmPlay(p, b, now)) CmWatch(p, b, now, fresh); }/' $R/Game/Views/Models/SpellMoves.cs > $S/SpellMoves.cs
  sed 's/if (StageClip(name)/if (MeteorClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q DrawMeteorMock $S/WorldRenderer.cs && grep -q MmPlay $S/SpellMoves.cs && grep -q MeteorClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/meteormock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/SpellMoves.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head; exit 1; }
fi
[ "$every" = 0 ] && exit 0
cd out; names=(); for x in "$@"; do names+=("mm-$x"); rm -f "mm-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "METEORMOCK=@,$every mono meteormock.exe mm-@ 3 0.5 1 hud > /dev/null 2> mm-@.log || tail -3 mm-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

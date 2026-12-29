#!/bin/bash
# The Radiant Orb rework's mockups (ShotOrbMock.cs, Docs/RadiantOrbRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/orbmock.sh <every> [<look> ...]   -> out/om-<look>.mp4 (60 a second) and .png (a sheet); no looks: all ten
# Looks: today keep noon stars (Fire) flare nova step lasso split rise (Alt). Env: ORBLABEL=1 (the time on the sheet), ORBZOOM, ORBBODY=1 (the camera on the body), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Needs what gpu.py needs, and ffmpeg. The game's code has nothing of it: copies of three files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/omsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- today keep noon stars flare nova step lasso split rise
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)DrawHelis(t);/\1DrawOrbMock(t); DrawHelis(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/^\( *\)CmWatch(p, b, now, fresh);/\1{ if (!RoPlay(p, b, now)) CmWatch(p, b, now, fresh); }/' $R/Game/Views/Models/SpellMoves.cs > $S/SpellMoves.cs
  sed 's/if (StageClip(name)/if (OrbClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q DrawOrbMock $S/WorldRenderer.cs && grep -q RoPlay $S/SpellMoves.cs && grep -q OrbClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/orbmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/SpellMoves.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head; exit 1; }
fi
cd out; names=(); for x in "$@"; do names+=("om-$x"); rm -f "om-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "ORBMOCK=@,$every mono orbmock.exe om-@ 3 0.5 2 hud > /dev/null 2> om-@.log || tail -3 om-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

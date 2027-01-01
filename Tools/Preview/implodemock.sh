#!/bin/bash
# The Implosion rework's mockups (ShotImplodeMock.cs, Docs/ImplosionRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/implodemock.sh <every> [<look> ...]   -> out/ix-<look>.mp4 (60 a second over <every>) and .png (a sheet); no looks: all ten
# Looks: today today-alt (the game itself) cage moons wring (Fire) sun gem clash weight maw (Alt). Env: IXAT=<s>,<s>,... (only those moments), IXLABEL=1 (the time on the sheet), IXZOOM, IXBODY=1 (the camera on the body), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Needs what gpu.py needs, and ffmpeg. The game's code has nothing of it: copies of three files are compiled here, changed to ask the mockup first. <every> 0: only build it.
cd "$(dirname "$0")"; shopt -s globstar; S=out/ixsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS=$((60 / (every > 0 ? every : 1))); [ $# = 0 ] && set -- today today-alt cage moons wring sun gem clash weight maw
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)DrawHelis(t);/\1IxFx(t); DrawHelis(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/^\( *\)HmWatch(p, b, first);/\1HmWatch(p, b, first); IxPlay(p, b, now);/' $R/Game/Views/Models/HemoMoves.cs > $S/HemoMoves.cs
  sed 's/if (StageClip(name)/if (ImplodeClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q IxFx $S/WorldRenderer.cs && grep -q IxPlay $S/HemoMoves.cs && grep -q ImplodeClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/implodemock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/HemoMoves.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
[ "$every" = 0 ] && exit 0
cd out; names=(); for x in "$@"; do names+=("ix-$x"); rm -f "ix-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "IXMOCK=@,$every mono implodemock.exe ix-@ 3 0.5 1 hud > /dev/null 2> ix-@.log || tail -3 ix-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

#!/bin/bash
# The Blizzard rework's mockups (ShotBlizzMock.cs, Docs/BlizzardRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/blizzmock.sh <every> [<look> ...]   -> out/bz-<look>.mp4 (60 a second over <every>) and .png (a sheet); no looks: all five
# Looks: now (the game's) wind devil hail winter. Env: BLIZZAT=<s>,<s>,... (only those moments), BLIZZTO=<s>, BLIZZLABEL=1 (the time on the sheet), BLIZZZOOM, BLIZZBODY=1 (the camera on the body), NOBUILD=1, CROP (1080x600), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Needs what gpu.py needs, and ffmpeg. The game's code has nothing of it: copies of three files are compiled here, changed to ask the mockup first. <every> 0: only build it.
cd "$(dirname "$0")"; shopt -s globstar; S=out/bzsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS=$((60 / (every > 0 ? every : 1))); [ $# = 0 ] && set -- now wind devil hail winter
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)DrawHelis(t);/\1DrawBlizzMock(t); DrawHelis(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/^\( *\)CmWatch(p, b, now, fresh);/\1{ if (!BlzPlay(p, b, now)) CmWatch(p, b, now, fresh); }/' $R/Game/Views/Models/SpellMoves.cs > $S/SpellMoves.cs
  sed 's/if (StageClip(name)/if (BlizzClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q DrawBlizzMock $S/WorldRenderer.cs && grep -q BlzPlay $S/SpellMoves.cs && grep -q BlizzClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/blizzmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/SpellMoves.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head; exit 1; }
fi
[ "$every" = 0 ] && exit 0
cd out; names=(); for x in "$@"; do names+=("bz-$x"); rm -f "bz-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "BLIZZMOCK=@,$every mono blizzmock.exe bz-@ 3 0.5 1 hud > /dev/null 2> bz-@.log || tail -3 bz-@.log"
python3 ../katana.py "${CROP:-1080x600}" "${names[@]}"

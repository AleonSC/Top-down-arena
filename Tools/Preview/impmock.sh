#!/bin/bash
# The Imp Caller rework's mockups (ShotImpMock.cs, Docs/ImpCallerRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/impmock.sh <every> [<look> ...]   -> out/ic-<look>.mp4 (60 a second over <every>) and .png (a sheet); no looks: all nine
# Looks: now nowalt (today's) kick cling tower (Fire) pit swap ring brute (Alt). Env: IMPAT=<s>,<s>,... (only those moments), IMPLABEL=1 (the time on the sheet), IMPZOOM, IMPBODY=1 (the camera on the body), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Needs what gpu.py needs, and ffmpeg. The game's code has nothing of it: copies of three files are compiled here, changed to ask the mockup first. <every> 0: only build it.
cd "$(dirname "$0")"; shopt -s globstar; S=out/icsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS=$((60 / (every > 0 ? every : 1))); [ $# = 0 ] && set -- now nowalt kick cling tower pit swap ring brute
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)DrawHelis(t);/\1DrawImpMock(t); DrawHelis(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/^\( *\)SmFidget(p, b, kit, now);/\1SmFidget(p, b, kit, now); IcPlay(p, b, kit, now);/' $R/Game/Views/Models/SummonerMoves.cs > $S/SummonerMoves.cs
  sed 's/if (StageClip(name)/if (ImpClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q DrawImpMock $S/WorldRenderer.cs && grep -q IcPlay $S/SummonerMoves.cs && grep -q ImpClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/impmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/SummonerMoves.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
[ "$every" = 0 ] && exit 0
cd out; names=(); for x in "$@"; do names+=("ic-$x"); rm -f "ic-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "IMPMOCK=@,$every mono impmock.exe ic-@ 3 0.5 1 hud > /dev/null 2> ic-@.log || tail -3 ic-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

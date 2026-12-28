#!/bin/bash
# The Fireball rework's mockups (ShotBallMock.cs, Docs/FireballThrow.md) as looping videos, through the game's shaders:
#   Tools/Preview/ballmock.sh <look>:<element> ...   -> out/bm-<look>-<element>.mp4, .png (a still, 1.55 s in or BALLSTILL)
# Env: BALLAT=<s>,<s>,... (only those moments, as stills x-000.png ...), CROP (1080x560), JOBS (4), NOBUILD=1. Needs what gpu.py needs, and ffmpeg.
here="$(dirname "$0")"; export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1
cd "$here"; shopt -s globstar; mkdir -p out/bmsrc; R=../../Assets/Scripts
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)DrawHelis(t);/\1DrawBallMock(t); DrawHelis(t);/' $R/Game/WorldRenderer.cs > out/bmsrc/WorldRenderer.cs
  mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:out/ballmock.exe Stubs.cs Shot*.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$') out/bmsrc/WorldRenderer.cs > out/bmsrc/log 2>&1 || { grep error out/bmsrc/log | head; exit 1; }
fi
cd out; names=()
for x in "$@"; do n="bm-${x/:/-}"; names+=("$n"); rm -f "$n"-[0-9]*.gpu; echo "$x $n"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'BALLMOCK=$0,2 mono ballmock.exe $1 3 0.5 1 hud > /dev/null 2> $1.log || tail -3 $1.log'
for x in "$@"; do names+=("bm-${x/:/-}"); done
python3 ../ballmock.py "${CROP:-1080x560}" "${names[@]}"

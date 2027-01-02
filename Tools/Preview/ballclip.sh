#!/bin/bash
# The Fireball, Waterball and Earthball through the real game (ShotBalls.cs) as looping videos, drawn by the game's shaders:
#   Tools/Preview/ballclip.sh <primary|lob>:<Fireball|Waterball|Earthball> ...   -> out/bc-<look>-<ball>.mp4, .png
# Env: BALLAT=<s>,<s>,... (only those moments, as stills x-000.png ...), CROP (1080x560), JOBS (4), NOBUILD=1. Needs what gpu.py needs, and ffmpeg.
here="$(dirname "$0")"; export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts
[ -n "$NOBUILD" ] || mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:out/ballclip.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > out/ballclip.log 2>&1 || { grep error out/ballclip.log | head; exit 1; }
cd out; names=()
for x in "$@"; do n="bc-${x/:/-}"; names+=("$n"); rm -f "$n"-[0-9]*.gpu; done
for x in "$@"; do echo "$x bc-${x/:/-}"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'BALLCLIP=$0 mono ballclip.exe $1 3 0.5 1 hud > /dev/null 2> $1.log || tail -3 $1.log'
python3 ../loopclip.py "${CROP:-1080x560}" "${names[@]}"

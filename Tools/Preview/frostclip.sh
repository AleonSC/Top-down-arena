#!/bin/bash
# The Frost Lance through the real game (ShotFrost.cs) as looping videos, drawn by the game's shaders:
#   Tools/Preview/frostclip.sh [garden] [winterfall] [both]   -> out/fc-<look>.mp4, .png
# Env: BALLAT=<s>,<s>,... (only those moments, as stills fc-<look>-000.png ...), CROP (1080x560), JOBS (3), NOBUILD=1. Needs what gpu.py needs, and ffmpeg.
here="$(dirname "$0")"; export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts
[ $# = 0 ] && set -- garden winterfall both
[ -n "$NOBUILD" ] || mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:out/frostclip.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > out/frostclip.log 2>&1 || { grep error out/frostclip.log | head; exit 1; }
cd out; names=()
for x in "$@"; do names+=("fc-$x"); rm -f "fc-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-3}" -I@ sh -c 'FROSTCLIP=@ mono frostclip.exe fc-@ 3 0.5 1 hud > /dev/null 2> fc-@.log || tail -3 fc-@.log'
python3 ../loopclip.py "${CROP:-1080x560}" "${names[@]}"

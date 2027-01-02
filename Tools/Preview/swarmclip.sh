#!/bin/bash
# The Needle Swarm through the real game (ShotSwarmPlay.cs) in the 3D view, drawn by the game's shaders:
#   Tools/Preview/swarmclip.sh <every> [fire] [alt]   -> out/ns-<look>.mp4 (60 a second at every 1) and .png (a sheet)
# Env: SWARMLABEL=1 (the time on the sheet), SWARMZOOM, SWARMEND (s), SWARMBODY=1 (the camera on the body), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (2). Needs what gpu.py needs, and ffmpeg.
cd "$(dirname "$0")"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- fire alt
[ -n "$NOBUILD" ] || mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/swarmclip.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > out/swarmclip.log 2>&1 || { grep error out/swarmclip.log | head; exit 1; }
cd out; names=(); for x in "$@"; do names+=("ns-$x"); rm -f "ns-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-2}" -I@ sh -c "SWARMPLAY=@,$every mono swarmclip.exe ns-@ 3 0.5 2 hud > /dev/null 2> ns-@.log || tail -3 ns-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

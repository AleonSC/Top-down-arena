#!/bin/bash
# The Transfusion Darts through the real game (ShotDarts.cs) in the 3D view, drawn by the game's shaders:
#   Tools/Preview/dartclip.sh <every> [fire] [mate] [alt]   -> out/dp-<look>.mp4 (60 a second at every 1) and .png (a sheet)
# Env: DARTLABEL=1 (the time on the sheet), DARTZOOM, DARTEND (s), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (3). Needs what gpu.py needs, and ffmpeg.
cd "$(dirname "$0")"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- fire mate alt
[ -n "$NOBUILD" ] || mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/dartclip.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > out/dartclip.log 2>&1 || { grep error out/dartclip.log | head; exit 1; }
cd out; names=(); for x in "$@"; do names+=("dp-$x"); rm -f "dp-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-3}" -I@ sh -c "DARTPLAY=@,$every mono dartclip.exe dp-@ 3 0.5 2 hud > /dev/null 2> dp-@.log || tail -3 dp-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

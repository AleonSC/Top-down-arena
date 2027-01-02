#!/bin/bash
# The Acupuncture Needles through the real game (ShotNeedles.cs) in the 3D view, drawn by the game's shaders:
#   Tools/Preview/needleclip.sh <every> [fire] [mate] [alt]   -> out/np-<look>.mp4 (60 a second at every 1) and .png (a sheet)
# Env: NEEDLELABEL=1 (the time on the sheet), NEEDLEZOOM, NEEDLEEND (s), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (3). Needs what gpu.py needs, and ffmpeg.
cd "$(dirname "$0")"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- fire mate alt
[ -n "$NOBUILD" ] || mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/needleclip.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > out/needleclip.log 2>&1 || { grep error out/needleclip.log | head; exit 1; }
cd out; names=(); for x in "$@"; do names+=("np-$x"); rm -f "np-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-3}" -I@ sh -c "NEEDLEPLAY=@,$every mono needleclip.exe np-@ 3 0.5 2 hud > /dev/null 2> np-@.log || tail -3 np-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

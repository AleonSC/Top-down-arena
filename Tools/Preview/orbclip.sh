#!/bin/bash
# The Radiant Orb through the real game (ShotOrb.cs) in the 3D view, drawn by the game's shaders:
#   Tools/Preview/orbclip.sh <every> [fire] [alt]   -> out/op-<look>.mp4 (60 a second at every 1) and .png (a sheet)
# Env: ORBLABEL=1 (the time on the sheet), ORBZOOM, NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (2). Needs what gpu.py needs, and ffmpeg.
cd "$(dirname "$0")"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- fire alt
[ -n "$NOBUILD" ] || mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/orbclip.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > out/orbclip.log 2>&1 || { grep error out/orbclip.log | head; exit 1; }
cd out; names=(); for x in "$@"; do names+=("op-$x"); rm -f "op-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-2}" -I@ sh -c "ORBPLAY=@,$every mono orbclip.exe op-@ 3 0.5 2 hud > /dev/null 2> op-@.log || tail -3 op-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

#!/bin/bash
# The Vein Tether through the real game (ShotVein.cs) in the 3D view, drawn by the game's shaders:
#   Tools/Preview/veinclip.sh <every> [fire] [alt] [boss]   -> out/vt-<look>.mp4 (60 a second at every 1) and .png (a sheet)
# Env: VEINLABEL=1 (the time since the press on the sheet), VEINFROM, VEINTO (s), VEINZOOM, NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (2). Needs what gpu.py needs, and ffmpeg.
cd "$(dirname "$0")"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- fire alt
[ -n "$NOBUILD" ] || mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/veinclip.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > out/veinclip.log 2>&1 || { grep error out/veinclip.log | head; exit 1; }
cd out; names=(); for x in "$@"; do names+=("vt-$x"); rm -f "vt-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-2}" -I@ sh -c "VEINPLAY=@,$every mono veinclip.exe vt-@ 3 0.5 2 hud > /dev/null 2> vt-@.log || tail -3 vt-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

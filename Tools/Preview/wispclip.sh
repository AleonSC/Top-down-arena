#!/bin/bash
# The Wisp Lantern through the real game (ShotWisp.cs) in the 3D view, drawn by the game's shaders:
#   Tools/Preview/wispclip.sh <every> [fire] [alt]   -> out/wp-<look>.mp4 (60 a second at every 1) and .png (a sheet)
# Env: WISPLABEL=1 (the time on the sheet), WISPZOOM, NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (2). Needs what gpu.py needs, and ffmpeg.
cd "$(dirname "$0")"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- fire alt
[ -n "$NOBUILD" ] || mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/wispclip.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > out/wispclip.log 2>&1 || { grep error out/wispclip.log | head; exit 1; }
cd out; names=(); for x in "$@"; do names+=("wp-$x"); rm -f "wp-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-2}" -I@ sh -c "WISPPLAY=@,$every mono wispclip.exe wp-@ 3 0.5 2 hud > /dev/null 2> wp-@.log || tail -3 wp-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

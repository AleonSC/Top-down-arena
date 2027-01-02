#!/bin/bash
# The Wolf Whistle through the real game (ShotWolf.cs) in the 3D view, drawn by the game's shaders:
#   Tools/Preview/wolfclip.sh <every> [sweep] [one] [alt]   -> out/wf-<look>.mp4 (60 a second at every 1) and .png (a sheet)
# Env: WOLFLABEL=1 (the time on the sheet), WOLFZOOM, WOLFPACKN (wolves), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (2). Needs what gpu.py needs, and ffmpeg.
cd "$(dirname "$0")"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- sweep one alt
[ -n "$NOBUILD" ] || mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/wolfclip.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > out/wolfclip.log 2>&1 || { grep error out/wolfclip.log | head; exit 1; }
cd out; names=(); for x in "$@"; do names+=("wf-$x"); rm -f "wf-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-2}" -I@ sh -c "WOLFPLAY=@,$every mono wolfclip.exe wf-@ 3 0.5 2 hud > /dev/null 2> wf-@.log || tail -3 wf-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

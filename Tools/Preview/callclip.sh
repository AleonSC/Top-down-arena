#!/bin/bash
# The reworked Calling weapons through the real game (ShotCall.cs) in the 3D view, drawn by the game's shaders:
#   Tools/Preview/callclip.sh <every> <weapon>-<fire|alt> ...   -> out/cg-<look>.mp4 (60 a second at every 1) and .png (a sheet)
# Env: CALLLABEL=1 (the time on the sheet), CALLZOOM, CALLX (the camera, px ahead of you: 150), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (2). Needs what gpu.py needs, and ffmpeg.
cd "$(dirname "$0")"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- siege-fire siege-alt
[ -n "$NOBUILD" ] || mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/callclip.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > out/callclip.log 2>&1 || { grep error out/callclip.log | head; exit 1; }
cd out; names=(); for x in "$@"; do names+=("cg-$x"); rm -f "cg-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-2}" -I@ sh -c "CALLPLAY=@,$every mono callclip.exe cg-@ 3 0.5 2 hud > /dev/null 2> cg-@.log || tail -3 cg-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

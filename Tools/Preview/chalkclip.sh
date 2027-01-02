#!/bin/bash
# The Spirit Chalk through the real game (ShotChalkPlay.cs) in the 3D view, drawn by the game's shaders:
#   Tools/Preview/chalkclip.sh <every> [fire] [lone] [alt]   -> out/cp-<look>.mp4 (60 a second over <every>) and .png (a sheet)
# Env: CHALKLABEL=1 (the time on the sheet), CHALKZOOM, NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (3). Needs what gpu.py needs, and ffmpeg.
cd "$(dirname "$0")"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS=$((60 / (every > 0 ? every : 1))); [ $# = 0 ] && set -- fire lone alt
[ -n "$NOBUILD" ] || mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/chalkclip.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > out/chalkclip.log 2>&1 || { grep error out/chalkclip.log | head; exit 1; }
cd out; names=(); for x in "$@"; do names+=("cp-$x"); rm -f "cp-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-3}" -I@ sh -c "CHALKPLAY=@,$every mono chalkclip.exe cp-@ 3 0.5 2 hud > /dev/null 2> cp-@.log || tail -3 cp-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

#!/bin/bash
# The Blood Shell through the real game (ShotShell.cs) in the 3D view, drawn by the game's shaders:
#   Tools/Preview/shellclip.sh <every> [burst] [drop] [walk]   -> out/sh-<look>.mp4 (60 a second at every 1) and .png (a sheet)
# Env: SHELLGUN=<WeaponId> (BloodBlast), SHELLLABEL=1 (the time on the sheet), SHELLZOOM, SHELLFROM and SHELLTO (s), REDUCED=1, NOBUILD=1, CROP (1080x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (3). Needs what gpu.py needs, and ffmpeg.
cd "$(dirname "$0")"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS="${CLIPFPS:-$((60 / every))}"; [ $# = 0 ] && set -- burst drop walk
[ -n "$NOBUILD" ] || mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/shellclip.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > out/shellclip.log 2>&1 || { grep error out/shellclip.log | head; exit 1; }
cd out; names=(); for x in "$@"; do names+=("sh-$x"); rm -f "sh-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-3}" -I@ sh -c "SHELLPLAY=@,$every mono shellclip.exe sh-@ 3 0.5 3 hud > /dev/null 2> sh-@.log; tail -3 sh-@.log"
python3 ../katana.py "${CROP:-1080x620}" "${names[@]}"

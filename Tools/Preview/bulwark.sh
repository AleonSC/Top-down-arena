#!/bin/bash
# The Bulwark Barrier rework's moves acted out in the 3D view (ShotBulwark.cs), several at once, as videos and sheets.
#   Tools/Preview/bulwark.sh <every>[,<from>,<to>] <move> ...   -> out/nj-bw-<move>.mp4 (60 a second) and .png (a sheet)
# Moves: breaker discus vault plough repulse surf rampart. Env: BWZOOM, BWLABEL=1 (the move's own time on the sheet), BWBUILD=0 (keep the last build), and ninja.sh's CROP, SHEET, SHEETK, ONLYSHEET, JOBS.
here="$(dirname "$0")"; how="$1"; shift
export GPU=1 VIEW=3d KNIGHT=1 NINJA=0 NOHUD=1
[ "$BWBUILD" = 0 ] || NJEXE=bulwark.exe NJBUILD=1 "$here/ninja.sh" 1 || exit 1
cd "$here/out"; names=()
for s in "$@"; do rm -f "nj-bw-$s"-[0-9]*.gpu; names+=("nj-bw-$s"); echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'BULWARKCLIP="$1,'"$how"'" mono "$0" "nj-bw-$1" 3 0.5 1 hud > /dev/null 2> "nj-bw-$1.log"' bulwark.exe
for s in "$@"; do names+=("nj-bw-$s"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

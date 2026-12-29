#!/bin/bash
# The Kusarigama rework's moves acted out in the 3D view (ShotKusari.cs), several at once, as videos and sheets.
#   Tools/Preview/kusari.sh <every>[,<from>,<to>] <move> ...   -> out/nj-ks-<move>.mp4 (60 a second) and .png (a sheet)
# Moves: string4 string5 reap meteor twin grinder leash bound mill dragnet. Env: KSZOOM, KSLABEL=1 (the move's own time on the sheet), and ninja.sh's CROP, SHEET, SHEETK, ONLYSHEET, JOBS.
here="$(dirname "$0")"; how="$1"; shift
export GPU=1 VIEW=3d KNIGHT=1 NINJA=0 NOHUD=1
NJEXE=kusari.exe NJBUILD=1 "$here/ninja.sh" 1 || exit 1
cd "$here/out"; names=()
for s in "$@"; do rm -f "nj-ks-$s"-[0-9]*.gpu; names+=("nj-ks-$s"); echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'KUSARICLIP="$1,'"$how"'" mono "$0" "nj-ks-$1" 3 0.5 1 hud > /dev/null 2> "nj-ks-$1.log"' kusari.exe
for s in "$@"; do names+=("nj-ks-$s"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

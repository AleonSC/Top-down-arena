#!/bin/bash
# The Warden's Thug fighting for real in the 3D view (ShotThugClip.cs): its Rioter Toss and its Bull Rush, as videos and sheets.
#   Tools/Preview/thugclip.sh <every>[,<from>,<to>] <toss|rush> ...   -> out/tc-<id>.mp4 (60 a second) and .png (a sheet)
# Env: TMTIME=1 (the time on each frame), CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1.
cd "$(dirname "$0")"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; how="$1"; shift; exe="thugclip.$$.exe"; trap 'rm -f "'"$PWD"'/out/$exe"' EXIT
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1
mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > "out/$exe.log" 2>&1 || { grep error "out/$exe.log"; exit 1; }
rm -f "out/$exe.log"; cd out; names=()
for s in "$@"; do rm -f "tc-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P 2 -L1 sh -c 'THUGCLIP="$1,'"$how"'" mono "$0" "tc-$1" 3 0.5 1 hud > /dev/null 2> "tc-$1.log"' "$exe"
for s in "$@"; do names+=("tc-$s"); tail -2 "tc-$s.log"; done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

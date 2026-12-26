#!/bin/bash
# The Katana's 3D moves (Views/Models/KatanaMoves.cs) as videos and sheets: the combo, the parry cancel and the dash on three grunts (ShotKatana.cs).
#   Tools/Preview/katana.sh <out> "<trail 0-2>[,<every>[,<from>,<to>]]" ...   -> out/<out>-<trail>.mp4 (60 a second; its step's name in the corner) and .png (a sheet of it)
# Env: KATANAZOOM (2.5), KATANAHP, CROP=<w>x<h> (640x480), SHEET=<columns> (6: the sheet's; 0: none), SHEETK=<its frames' size> (0.5), ONLYSHEET=1 (no video), JOBS (4).
here="$(dirname "$0")"; out="$1"; shift
export GPU=1 VIEW=3d KNIGHT=1 NINJA=0 NOHUD=1
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe="katana.$$.exe"; trap 'rm -f "out/$exe"' EXIT
mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/*.cs $R/Game/**/*.cs > /dev/null || exit 1
cd out; names=(); i=0
for clip in "$@"; do
  IFS=, read -r tr _ <<< "$clip"; name="$out-$tr"; rm -f "$name"-[0-9]*.gpu; names+=("$name")
  KATANACLIP="$clip" mono "$exe" "$name" 3 0.5 1 hud > /dev/null 2> "$name.log" &
  i=$((i + 1)); [ $((i % 4)) = 0 ] && wait
done; wait
python3 ../katana.py "${CROP:-640x480}" "${names[@]}"

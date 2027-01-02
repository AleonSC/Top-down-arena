#!/bin/bash
# The Katana's 3D moves (Views/Models/KatanaMoves.cs) as a video and a sheet: the combo, the parry cancel and the dash on three grunts (ShotKatana.cs).
#   Tools/Preview/katana.sh <out> [<every>[,<from>,<to>]]   -> out/<out>.mp4 (60 a second; its step's name in the corner) and .png (a sheet of it)
# Env: KATANAZOOM (2.5), KATANAHP, CROP=<w>x<h> (640x480), SHEET=<columns> (6: the sheet's; 0: none), SHEETK=<its frames' size> (0.5), ONLYSHEET=1 (no video), JOBS (4).
here="$(dirname "$0")"; out="$1"
export GPU=1 VIEW=3d KNIGHT=1 NINJA=0 NOHUD=1
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe="katana.$$.exe"; trap 'rm -f "out/$exe"' EXIT
mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > /dev/null || exit 1
cd out; rm -f "$out"-[0-9]*.gpu
KATANACLIP="${2:-1}" mono "$exe" "$out" 3 0.5 1 hud > /dev/null 2> "$out.log"
python3 ../katana.py "${CROP:-640x480}" "$out"

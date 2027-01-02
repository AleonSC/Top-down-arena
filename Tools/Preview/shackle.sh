#!/bin/bash
# The Warden's iron ball (ShotShackle.cs), as a video and a sheet.
#   Tools/Preview/shackle.sh <out>   -> out/<out>.mp4 (30 a second) and .png
# Env: EVERY (2: every 2nd step), RANGE=<from>,<to> (steps, 60 a second), SHACKLEZOOM (2.7), SHACKLEGUN, and katana.py's: CROP (960x600), SHEET, SHEETK, ONLYSHEET, JOBS.
here="$(dirname "$0")"; out="$1"
export GPU=1 VIEW=3d NOHUD=1 CLIPFPS="${CLIPFPS:-30}"
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe="shackle.$$.exe"; trap 'rm -f "out/$exe"' EXIT
mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs | grep 'error CS' && exit 1
cd out; rm -f "$out"-[0-9]*.gpu
SHACKLECLIP="${EVERY:-2}${RANGE:+,$RANGE}" mono "$exe" "$out" 3 0.5 1 hud > /dev/null 2> "$out.log"
python3 ../katana.py "${CROP:-960x600}" "$out"

#!/bin/bash
# MOCKUP: the Warden's opener, the Ball and Chain (ShotShackle.cs), as a video and a sheet a look (0 iron, 1 spiked, 2 the Warden's own).
#   Tools/Preview/shackle.sh <out> [<look>[ <look>...]]   -> out/<out>-<look>.mp4 (30 a second) and .png
# Env: EVERY (2: every 2nd step), RANGE=<from>,<to> (steps, 60 a second), SHACKLEZOOM (2.7), and katana.py's: CROP (960x600), SHEET, SHEETK, ONLYSHEET, JOBS.
here="$(dirname "$0")"; out="$1"; shift; looks="${*:-0 1 2}"
export GPU=1 VIEW=3d NOHUD=1 CLIPFPS="${CLIPFPS:-30}"
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe="shackle.$$.exe"; trap 'rm -f "out/$exe"' EXIT
mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/*.cs $R/Game/**/*.cs | grep 'error CS' && exit 1
cd out; names=()
for k in $looks; do
  rm -f "$out-$k"-[0-9]*.gpu; names+=("$out-$k")
  SHACKLECLIP="$k,${EVERY:-2}${RANGE:+,$RANGE}" mono "$exe" "$out-$k" 3 0.5 1 hud > /dev/null 2> "$out-$k.log" &
done
wait
python3 ../katana.py "${CROP:-960x600}" "${names[@]}"

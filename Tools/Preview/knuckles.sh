#!/bin/bash
# The Arc Knuckles in the real game (Core/ArcKnuckles.cs, Views/Models/KnuckleMoves.cs) as videos and sheets (ShotKnuckles.cs plays them), several at once.
#   Tools/Preview/knuckles.sh <every> <show> ...   -> out/kn-<show>.mp4 (60 a second, its move's name in the corner) and .png (a sheet)
# Shows: combo chain air heavy counter hang. Env: KNZOOM, KNAIM, KNFROM, KNHANG=2, KNAT=<x>,<y> (the middle, px from the player), CROP=<w>x<h> (720x540), SHEET, SHEETK, ONLYSHEET=1.
here="$(dirname "$0")"; how="$1"; shift
export GPU=1 VIEW=3d KNIGHT=1 NINJA=0 NOHUD=1
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe="knuckles.$$.exe"; trap 'rm -f "out/$exe"' EXIT
mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > "out/$exe.log" || { grep error "out/$exe.log"; exit 1; }
rm -f "out/$exe.log"
cd out; for s in "$@"; do rm -f "kn-$s"-[0-9]*.gpu; KNCLIP="$s,$how" mono "$exe" "kn-$s" 3 0.5 1 hud > /dev/null 2> "kn-$s.log" & done; wait
python3 ../katana.py "${CROP:-720x540}" "${@/#/kn-}"

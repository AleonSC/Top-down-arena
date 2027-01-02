#!/bin/bash
# The Twin Blades in the 3D view (Views/Models/TwinMoves.cs, ShotTwin.cs), through the real game: the chain, Twin Fang and a parry mid-chain as videos and sheets.
#   Tools/Preview/twin.sh <out> [<every>]   -> out/<out>-chain.mp4, -fang.mp4, -parry.mp4 (and .png with SHEET)
# Env: TWINONLY="chain fang", TWINZOOM (4.2), CROP=<w>x<h> (720x500), SHEET=<columns> (0: none), SHEETK (0.5), ONLYSHEET=1 (no video), JOBS (4).
here="$(dirname "$0")"; out="$1"
export GPU=1 VIEW=3d KNIGHT=1 NINJA=0 NOHUD=1 SHEET="${SHEET:-0}"
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe="twin.$$.exe"; trap 'rm -f "out/$exe"' EXIT
mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs 2>&1 | grep error && exit 1
cd out; rm -f "$out"-[cfp]*.gpu
names=""; for t in ${TWINONLY:-chain fang parry}; do names="$names $out-$t"; done
# (each in a run of its own, side by side: no marks on the floor from the one before)
for n in $names; do echo "${n#$out-}"; done | TWINCLIP="${2:-1}" xargs -P "${JOBS:-4}" -I{} sh -c 'TWINONLY={} mono "$1" "$2" 3 0.5 1 hud > /dev/null 2> "$2-{}.err"' _ "$exe" "$out"
python3 ../katana.py "${CROP:-720x500}" $names

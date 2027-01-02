#!/bin/bash
# An enemy attacking you for real in the 3D view, frame by frame in one picture (ShotFoeClip.cs): its moves, its shots, its hits.
#   Tools/Preview/foeclip.sh <out> <EnemyType>,<seconds>[,<every>[,<how far you stand>]]   -> out/<out>.png; ANIM=1: out/<out>-r0.webp too, looping (<every> 2: at the game's speed)
# Env: ZOOM (8), FOETURN=<deg> (90: you're below it), FOEAHEAD=<px> (14: how far toward you the camera looks), CROP=<w>x<h> (each frame's middle, default 640x480), BASICOLD=1.
# e.g. ANIM=1 Tools/Preview/foeclip.sh sniper Sniper,3.2,2,200
here="$(dirname "$0")"; out="$1"; export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 FOECLIP="$2"
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe="foeclip.$$.exe"; trap 'rm -f "'"$PWD"'/out/$exe"' EXIT
mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > /dev/null 2>&1 || exit 1
cd out; rm -f "$out-r0"-[0-9]*.gpu
mono "$exe" "$out-r0" -50 1 1 hud 2>&1 > /dev/null | grep -E "shot at|foe clip|rror"
python3 ../melee.py "$out.png" "${CROP:-640x480}" "$out-r0=${2%%,*}"

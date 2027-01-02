#!/bin/bash
# A melee weapon's real swings in the 3D view, frame by frame side by side in one picture (ShotMelee.cs), to compare looks with.
#   Tools/Preview/melee.sh <out> <WeaponId>,<from>,<to>[,<every>] [<look> ...]   -> out/<out>.png: a row a look ("label=<step>,<flinch>,<kill>[,<flow>]"; default "=1,1,2")
# Env: ANIM=1 (a looping out/<out>-r<n>.webp a look as well, at the game's speed with <every> 2), MELEEFOE, MELEEHP, MELEEAIM, MELEEZOOM, MELEEDIST, MELEEWALL, MELEEBLAST, MELEEHOLD, MELEEFREE, MELEEDODGE (ShotMelee.cs); CROP=<w>x<h> (each frame's middle, default 460x420).
# e.g. MELEEHP=10 Tools/Preview/melee.sh kills Greatsword,8,40,6 "As now=0,0,0" "Knocked flying=1,1,2"
here="$(dirname "$0")"; out="$1"; clip="$2"; shift 2; [ $# = 0 ] && set -- "=1,1,2"
export GPU=1 VIEW=3d KNIGHT=1 NINJA=0 NOHUD=1 MELEECLIP="$clip"
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe="melee.$$.exe"; trap 'rm -f "out/$exe"' EXIT
mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > /dev/null || exit 1
cd out; i=0; rows=()
for look in "$@"; do
  name="$out-r$i"; rm -f "$name"-[0-9]*.gpu
  MELEELOOK="${look#*=}" mono "$exe" "$name" 3 0.5 1 hud > /dev/null 2> "$name.log" &
  rows+=("$name=${look%%=*}"); i=$((i + 1)); [ $((i % 3)) = 0 ] && wait
done; wait
python3 ../melee.py "$out.png" "${CROP:-460x420}" "${rows[@]}"

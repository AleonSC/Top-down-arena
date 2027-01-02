#!/bin/bash
# Do a player's arms go through its own body? Every weapon (or those named) played in the real game and the 3D view, each arm measured against the torso and the head (ShotArms.cs).
#   Tools/Preview/arms.sh [<WeaponId> ...]                                 -> a line a weapon and part, the worst first
#   ARMSHOW=<from>,<to>,<every> ARMPART=fire Tools/Preview/arms.sh <WeaponId>  -> out/arms-<WeaponId>.png: those frames side by side (CROP=<w>x<h>, default 300x320)
# Over 1.5 in for more than a few frames shows; a jump over 10 is an elbow that snaps (Docs/BlenderModels.md, "Arms and the body"). All 95 weapons: about 2 to 3 minutes.
#   ARMCAST=<AbilityId> Tools/Preview/arms.sh <WeaponId> ...               -> that ability's move, cast with those weapons in hand
# Env: JOBS (4), ARMLOG=1 (every arm of every frame), ARMZOOM.
cd "$(dirname "$0")"; export GPU=1 VIEW=3d KNIGHT=1 NINJA=0 NOHUD=1
shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe="arms.$$.exe"; trap "rm -f '$PWD/out/arms.$$.'*" EXIT
mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > "out/arms.$$.log" 2>&1 || { grep error "out/arms.$$.log"; exit 1; }
[ $# = 0 ] && set -- $(sed -n '/enum WeaponId/,/^    }/p' $R/Core/Defs.cs | grep -oE '^ +[A-Z][A-Za-z0-9]+,' | tr -d ' ,')
cd out
if [ -n "$ARMSHOW" ]; then
  rm -f "arms-$1"-[0-9]*.gpu; ARMCHECK="$1" mono "$exe" "arms-$1" 1 0.5 1 hud 2> "arms-$1.log"; python3 ../melee.py "arms-$1.png" "${CROP:-300x320}" "arms-$1="; exit
fi
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -n 4 sh -c 'e=$1; shift; ARMCHECK=$(IFS=+; echo "$*") mono "$e" "arms.$$" 1 0.5 1 hud 2> /dev/null' _ "$exe" > "arms.$$.txt"
sort -k4,4 -rn "arms.$$.txt"

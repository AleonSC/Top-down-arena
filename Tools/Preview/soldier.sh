#!/bin/bash
# The Soldier in the 3D view, how it carries itself (Views/Models/SoldierPose3D.cs, ShotSoldier.cs) as videos and sheets, each clip a job:
#   Tools/Preview/soldier.sh "<name>|<Role>/<WeaponId>|<scene>|<camera>" ...   -> out/<name>.mp4 (and .png with SHEET=<columns>)
# scenes: ready, fire, run, movefire, runfire, reload, dodge, alt, still, cast:<AbilityId>, castfire:<AbilityId> (shooting meanwhile), castrun:<AbilityId> (running), press:<AbilityId> (the real key press). camera (may be left out): aim=,zoom=,side=,up=,tilt=,cast=,reach=,ally=,total=,foes=,shots=,at=<frame> (that one only)
# Env: SDCLIP=<every> (2: 30 a second), SDZOOM (6), SDTILT (56; 30 as in the game), SDAIM (0.5), SDUP (26), SDTOTAL (frames), CROP=<w>x<h> (400x440), SHEET (0), SHEETK, ONLYSHEET=1, JOBS (4), EXE=<a build to use>.
here="$(dirname "$0")"
export GPU=1 VIEW=3d KNIGHT=1 NINJA=0 NOHUD=1 SHEET="${SHEET:-0}" SDCLIP="${SDCLIP:-2}"; export CLIPFPS="${CLIPFPS:-$((60 / SDCLIP))}"
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe="${EXE:-sd.$$.exe}"
if [ -z "$EXE" ]; then trap 'rm -f "out/$exe"' EXIT; mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs 2>&1 | grep error && exit 1; fi
cd out; names=""; for j in "$@"; do n="${j%%|*}"; names="$names $n"; rm -f "$n"-[0-9]*.gpu; done
# (the clips shared out over JOBS runs of the game, side by side)
k="${JOBS:-4}"; for ((i = 0; i < k; i++)); do part=""; for ((q = i; q <= $#; q += k)); do [ "$q" -gt 0 ] && part="$part;${!q}"; done; [ -z "$part" ] || SDJOBS="${part#;}" mono "$exe" "sd$i" 3 0.5 1 hud > /dev/null 2> "sd$i.err" & done; wait
[ -n "$NODRAW" ] || python3 ../katana.py "${CROP:-400x440}" $names

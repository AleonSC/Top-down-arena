#!/bin/bash
# How figures walk in the 3D view (Core/WalkMotion.cs) as a video and a sheet (ShotWalk.cs): a player running, strafing, backing off, turning; or enemies.
#   Tools/Preview/walk.sh <out> [<class>/<role>[/<WeaponId>] | <EnemyType>,<EnemyType>,...] [<every>[,<from>,<to>]]   -> out/<out>.mp4 (60 a second) and .png (a sheet of it)
# Env: WALKZOOM (4), WALKTILT=80 (nearly from the side), CROP=<w>x<h> (640x480), SHEET=<columns> (6: the sheet's; 0: none), SHEETK=<its frames' size> (0.5), ONLYSHEET=1 (no video), JOBS (4).
here="$(dirname "$0")"; out="$1"
export GPU=1 VIEW=3d KNIGHT=1 NINJA=0 NOHUD=1
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe="walk.$$.exe"; trap 'rm -f "out/$exe"' EXIT
mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > /dev/null 2>&1 || { mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs | grep error; exit 1; }
cd out; rm -f "$out"-[0-9]*.gpu
WALKWHO="${2:-Soldier/Dps}" WALKCLIP="${3:-1}" mono "$exe" "$out" 3 0.5 1 hud > /dev/null 2> "$out.log"
python3 ../katana.py "${CROP:-640x480}" "$out"

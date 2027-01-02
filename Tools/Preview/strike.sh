#!/bin/bash
# The DPS Soldier's abilities in the 3D view, through the real game (ShotDpsSoldier.cs, whose env settings it takes): a sheet of frames each, and a video with SCEVERY=1 or 2.
#   Tools/Preview/strike.sh <out> <PoisonDart|Airstrike|Claymore|TacticalVest|RocketDrop> ...   -> out/<out>-<ability>.png (and .mp4)
# Env: CROP=<w>x<h> (1000x640), SHEET=<columns> (4), SHEETK (0.5), JOBS (4), EXE=<built strike.exe in out/> (not built again), KEEP=1 leaves it there.
here="$(dirname "$0")"; out="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 SHEET="${SHEET:-4}" SCEVERY="${SCEVERY:-6}"; if [ "$SCEVERY" -gt 2 ]; then export ONLYSHEET=1; else export CLIPFPS=$((60 / SCEVERY)); fi
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe="${EXE:-strike.exe}"
if [ -z "$EXE" ]; then
  [ -z "$KEEP" ] && trap 'rm -f "out/$exe"' EXIT
  mcs -langversion:7.2 -nowarn:414,168,169,649,219,618,1717 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs 2>&1 | grep error && exit 1
fi
cd out; names=""; for w in "$@"; do names="$names $out-$w"; rm -f "$out-$w"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I{} sh -c 'n="$2-{}"; DPSCLIP={} mono "$1" "$n" 3 0.1 3 hud > /dev/null 2> "$n.log" || { echo "$n: "; tail -4 "$n.log"; }' _ "$exe" "$out"
python3 ../katana.py "${CROP:-1000x640}" $names

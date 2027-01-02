#!/bin/bash
# The lobby's loadout preview playing a weapon, as the game draws it in the 3D view (ShotStage.cs): a sheet of frames each, and a video.
#   Tools/Preview/stage.sh <out> <WeaponId>[:alt|:ability|:ult|:skin|:chicken] ... (:ability2, :ult4: another of its role's)   -> out/<out>-<WeaponId>[-alt].png (and .mp4 with STAGEEVERY=1)
# Env: STAGEFROM, STAGETO (s), STAGEEVERY (frames), STAGEZOOM, STAGETURN (deg), STAGENEAR (px: framed on the player), SHEET=<columns> (8), SHEETK (0.5), JOBS (4), EXE=<built shot.exe> (not built again).
here="$(dirname "$0")"; out="$1"; shift
export GPU=1 VIEW=3d BIG=1 SHEET="${SHEET:-8}" STAGEEVERY="${STAGEEVERY:-6}"; [ "$STAGEEVERY" = 1 ] || export ONLYSHEET=1
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe="${EXE:-stage.$$.exe}"
if [ -z "$EXE" ]; then
  trap 'rm -f "out/$exe"' EXIT
  mcs -langversion:7.2 -nowarn:414,168,169,649,219,618,1717 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs 2>&1 | grep error && exit 1
fi
cd out; names=""; for w in "$@"; do n="$out-${w/:/-}"; names="$names $n"; rm -f "$n"-[0-9]*.gpu "$n.box"; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I{} sh -c 'n="$2-$(echo {} | tr : -)"; STAGECLIP={} mono "$1" "$n" 3 0.1 1 lobby > /dev/null 2> "$n.err" || { echo "$n: "; tail -12 "$n.err"; }' _ "$exe" "$out"
read -r x y w h < "${names##* }.box"; f() { printf %.0f "$(echo "$1 * 2" | bc)"; }
CROPAT="$(f "$x"),$(f "$y")" python3 ../katana.py "$(f "$w")x$(f "$h")" $names

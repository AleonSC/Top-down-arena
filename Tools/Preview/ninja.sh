#!/bin/bash
# What a Ninja's body (NJKIT=Knight: a Knight's, or any class's) does in the 3D view (ShotNinja.cs), several shows at once, as videos and sheets.
#   Tools/Preview/ninja.sh <every>[,<from>,<to>] <name>=<show> ...   -> out/nj-<name>.mp4 (60 a second) and .png (a sheet)
# Shows: stand:<Role>[/<WeaponId>] run:... dodge:... fire:<WeaponId> alt:<WeaponId> (NJKEYS="alt 10-13;fire 80-83": when the keys are down) ride:Shuriken (the Great Star: a route drawn and ridden) cast:<AbilityId>[/<WeaponId>]. Env: ShotNinja.cs's, CROP=<w>x<h> (640x480), SHEET, SHEETK, ONLYSHEET=1, JOBS (4), NJEXE=<name> (keeps the program in out/ and uses it again; NJBUILD=1 builds it). NJSHOTS="10-70/5": enemy shots from ahead, between those frames, one every so many.
here="$(dirname "$0")"; how="$1"; shift
export GPU=1 VIEW=3d KNIGHT=1 NINJA=0 NOHUD=1
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe="${NJEXE:-ninja.$$.exe}"; [ -n "$NJEXE" ] || trap 'rm -f "out/$exe"' EXIT
[ -n "$NJEXE" ] && [ "$NJBUILD" != 1 ] || mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > "out/$exe.log" 2>&1 || { grep error "out/$exe.log"; exit 1; }
rm -f "out/$exe.log"; cd out; [ $# -gt 0 ] || exit 0; names=()
for s in "$@"; do n="nj-${s%%=*}"; names+=("$n"); rm -f "$n"-[0-9]*.gpu; echo "$n ${s#*=}"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'NINJACLIP="$2,'"$how"'" mono "$0" "$1" 3 0.5 "${NJPLAYERS:-1}" hud > /dev/null 2> "$1.log"' "$exe"
for s in "$@"; do names+=("nj-${s%%=*}"); done
python3 ../katana.py "${CROP:-640x480}" "${names[@]}"

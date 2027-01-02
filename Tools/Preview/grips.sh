#!/bin/bash
# Hands in a weapon, and a weapon in the body, measured in the 3D view: every weapon through its real moves (ShotGrip.cs, grips.py): a line for each, the numbers explained in grips.py.
#   Tools/Preview/grips.sh [<WeaponId>[:tap|:alt|:althold] ...]   (none: all of them, :tap and :alt)
# Env: CASTAIM, CASTTO (s), CASTEVERY (frames), JOBS (4), EXE=<built grips.exe in out/> (not built again). Needs mono and numpy.
here="$(dirname "$0")"; export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CASTEVERY="${CASTEVERY:-8}" OMP_NUM_THREADS=1 OPENBLAS_NUM_THREADS=1
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe="${EXE:-grips.$$.exe}"
if [ -z "$EXE" ]; then
  trap 'rm -f "out/$exe"' EXIT
  mcs -langversion:7.2 -nowarn:414,168,169,649,219,618,1717 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs 2>&1 | grep error && exit 1
fi
[ $# = 0 ] && set -- $(sed -n '/enum WeaponId/,/^    }/p' $R/Core/Defs.cs | grep -oE '^        [A-Z][A-Za-z]+' | sed 's/ *\(.*\)/\1:tap \1:alt/')
cd out; d="$(mktemp -d -p .)"
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I{} sh -c 'GRIPDUMP="$2/$(echo {} | tr : -).grip" CASTCLIP={} mono "$1" x 3 0.1 1 hud > /dev/null 2> "$2/err" || { echo "{}:"; tail -3 "$2/err"; }' _ "$exe" "$d"
python3 ../grips.py "$d"/*.grip; rm -r "$d"

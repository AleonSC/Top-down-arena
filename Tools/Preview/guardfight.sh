#!/bin/bash
# The riot Guard fighting you by the game's own rules in the 3D view (ShotGuardFight.cs), several at once, as videos and sheets.
#   Tools/Preview/guardfight.sh <every> <string|sergeant|bat|bats> ...   -> out/gf-<id>.mp4 (<every> 1: at the game's speed) and .png (a sheet)
# Env: GFZOOM, GFLEN=<s>, GKLABEL=1 (the time and the Guard's stage on each frame), GKBUILD=0 (keep the last build), CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4). Needs what gpu.py needs.
cd "$(dirname "$0")"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1
[ "$GKBUILD" = 0 ] || mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/guardfight.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > out/guardfight.log 2>&1 || { grep error out/guardfight.log | head -20; exit 1; }
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do rm -f "gf-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'GUARDFIGHT="$1,'"$how"'" mono "$0" "gf-$1" 3 0.5 1 hud > /dev/null 2> "gf-$1.log"' guardfight.exe
for s in "$@"; do names+=("gf-$s"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

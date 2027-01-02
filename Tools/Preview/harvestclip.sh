#!/bin/bash
# Crimson Harvest as the game draws it (ShotHarvest.cs: cast at a pack, held, thrown) in the 3D view, as a video and a sheet.
#   Tools/Preview/harvestclip.sh <every> [play] [play-close]   -> out/hc-<name>.mp4 (at the real speed) and .png (a sheet); -close: the ball near by, till the throw
# Env: HARVESTFROM, HARVESTTO and HARVESTGO (s: from, to, the throw), HARVESTZOOM, HARVESTX, HARVESTY (the camera), HARVESTFOES, HARVESTLABEL=1 (the time on the sheet), HARVESTDOWN=<s> (its owner goes down),
# HARVESTCOST=1 (what its drawing takes), REDUCED=1, NOBUILD=1, CROP (1120x640), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
cd "$(dirname "$0")"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; every="${1:-2}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS="${CLIPFPS:-$((60 / every))}"; [ $# = 0 ] && set -- play play-close
[ -n "$NOBUILD" ] || mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/harvestclip.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > out/harvestclip.log 2>&1 || { grep error out/harvestclip.log | head; exit 1; }
cd out; names=(); for x in "$@"; do names+=("hc-$x"); rm -f "hc-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "HARVESTPLAY=$every mono harvestclip.exe hc-@ 3 0.5 1 hud > /dev/null 2> hc-@.log; tail -3 hc-@.log"
python3 ../katana.py "${CROP:-1120x640}" "${names[@]}"

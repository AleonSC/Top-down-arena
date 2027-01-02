#!/bin/bash
shopt -s globstar
# The run's camera turned with the middle button in the 3D view (ShotCamDrag.cs): the pointer and you must stay put on the screen while it turns.
#   Tools/Preview/camdragcheck.sh    -> "CAMDRAG ok", or each failure and exit 1
cd "$(dirname "$0")"
R=../../Assets/Scripts
mkdir -p out/camdragcheck
mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:out/camdragcheck/shot.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs >out/camdragcheck/build.log 2>&1 \
  || { grep -v warning out/camdragcheck/build.log; echo "compile failed"; exit 1; }
cd out/camdragcheck
CAMDRAG=1 VIEW=3d NINJA=0 NOOFFER=1 TMPDIR="$PWD" mono shot.exe x 3 0.1 1 hud >log 2>&1
code=$?
grep "^CAMDRAG" log || tail -20 log  # (neither: it crashed)
exit $code

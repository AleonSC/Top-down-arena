#!/bin/bash
shopt -s globstar
# The Cell Editor's input check (ShotCedCheck.cs): drives the real editor with mouse and key events through the Unity stubs
# (no Unity, no Pillow) and checks UNDO, Escape, unsaved cells, zoom, the hover ring, copy / paste and the ARENAS tab's SELECT.
#   Tools/Preview/cedcheck.sh      -> "CEDCHECK ok (n checks)", or each failure and exit 1
set -e
cd "$(dirname "$0")"
R=../../Assets/Scripts
mkdir -p out/cedcheck
mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:out/cedcheck/shot.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs >out/cedcheck/build.log 2>&1 \
  || { grep -v warning out/cedcheck/build.log; echo "compile failed"; exit 1; }
cd out/cedcheck
CEDCHECK=1 CELLED=0 TMPDIR="$PWD" mono shot.exe cedcheck 6 12.2 1 celled | grep CEDCHECK
exit ${PIPESTATUS[0]}

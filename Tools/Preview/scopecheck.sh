#!/bin/bash
shopt -s globstar
# The Game Mode page's boss display (ShotScope.cs): drags each Campaign boss round with mouse events through the Unity stubs, a frame at
# a time in the 3D view, and checks that it stays the same boss and faces the way it was dragged in every frame (and that Quick Play's bosses roll by, but not under the pointer).
#   Tools/Preview/scopecheck.sh    -> "SCOPECHECK ok", or each failure and exit 1
set -e
cd "$(dirname "$0")"
R=../../Assets/Scripts
mkdir -p out/scopecheck
mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:out/scopecheck/shot.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs >out/scopecheck/build.log 2>&1 \
  || { grep -v warning out/scopecheck/build.log; echo "compile failed"; exit 1; }
cd out/scopecheck
N=4  # (a few at once: each takes a while to pose its bosses)
for k in $(seq 0 $((N - 1))); do
  mkdir -p $k
  (cd $k && VIEW=3d SCOPECHECK=$k/$N TMPDIR="$PWD" mono ../shot.exe x 6 12.2 1 lobby >log 2>&1; echo $? >exit) &
done
wait
bad=0
for k in $(seq 0 $((N - 1))); do
  if [ "$(cat $k/exit)" != 0 ]; then
    bad=1
    grep "SCOPECHECK FAIL" $k/log || tail -20 $k/log  # (no failed check: it crashed)
  fi
done
[ $bad = 0 ] && echo "SCOPECHECK ok" || { echo "SCOPECHECK FAILED"; exit 1; }

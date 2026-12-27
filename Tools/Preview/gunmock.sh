#!/bin/bash
# MOCK: the Soldier gun shuffle (Core/GunMock.cs) firing in the 3D view, one looping clip and a strip per option.
#   Tools/Preview/gunmock.sh <every> [<option> ...]    -> out/gm-<option>.webp, out/gm-<option>.png (EVERY 3: 20 frames a second)
# Options: twin-now twin-a twin-b pistols smg-now smg-a smg-b
here="$(dirname "$0")"; every="$1"; shift; [ $# = 0 ] && set -- twin-now twin-a twin-b pistols smg-now smg-a smg-b
export GPU=1 VIEW=3d KNIGHT=1 NINJA=0 NOHUD=1 MELEEZOOM="${MELEEZOOM:-3.1}" MELEEDIST="${MELEEDIST:-165}"
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe="gunmock.$$.exe"; trap 'rm -f "out/$exe"' EXIT
mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/*.cs $R/Game/**/*.cs > out/gunmock.log 2>&1 || { grep error out/gunmock.log; exit 1; }
cd out
one() {
  case $1 in
    twin-now) m=0; c=TwinRifle,150,342;; twin-a) m=1; c=TwinRifle,150,342;; twin-b) m=2; c=TwinRifle,150,342;;
    pistols) m=3; c=TwinPistols,30,126;; smg-now) m=0; c=BurstSmg,0,150;; smg-a) m=4; c=BurstSmg,0,150;; smg-b) m=5; c=BurstSmg,0,150;; esac
  rm -f "gm-$1"-[0-9]*.gpu
  GUNMOCK=$m MELEECLIP="$c,$every" mono "$exe" "gm-$1" 3 0.5 1 hud > /dev/null 2> "gm-$1.log"
  python3 ../gunmock.py "gm-$1" "$every"
}
for o in "$@"; do one "$o" & [ "$(jobs -r | wc -l)" -ge 4 ] && wait -n; done; wait

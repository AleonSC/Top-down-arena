#!/bin/bash
# The Hive Censer through the real game (ShotHiveCenser.cs) in the 3D view, drawn by the game's shaders:
#   Tools/Preview/hiveclip.sh <every>   -> out/hive-censer.mp4 (60 a second at every 1) and .png (a sheet)
# Env: HMFROM, HMTO (s), HMCALL (Hive Call at, 6.7), HMLABEL=1 (the time on the sheet), HMZOOM, HMX, HMY, HMBODY=1 (the camera on the body), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1. Needs what gpu.py needs, and ffmpeg.
cd "$(dirname "$0")"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1
[ -n "$NOBUILD" ] || mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/hiveclip.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > out/hiveclip.log 2>&1 || { grep error out/hiveclip.log | head; exit 1; }
cd out; rm -f hive-censer-[0-9]*.gpu
HIVECLIP="${1:-1}" mono hiveclip.exe hive-censer 3 0.5 2 hud > /dev/null 2> hive-censer.log || tail -3 hive-censer.log
python3 ../katana.py "${CROP:-1080x560}" hive-censer

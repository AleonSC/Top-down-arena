#!/bin/bash
# The Orbital Laser (Game/OrbitalLaserLook.cs) played in the real game and drawn as the graphics card does (ShotOrbital.cs), in the 3D view.
#   Tools/Preview/orbital.sh <out> <s>,<s>,...            -> out/<out>.png: a sheet of the strike at those times since its cast
#   Tools/Preview/orbital.sh <out> <from>:<to>:<fps>      -> out/<out>.mp4 too
# Env: ORBCAP=1 (mastered), ORBROOM=1 (the run's own walls), ORBAT=<x>,<y>, WALLBOSS=<boss> (its arena), REDUCED=1, ZOOM, CAMAT, CROP=<w>x<h> (1280x720),
# SHEET=<columns> (3), SHEETK (0.5), JOBS (4); NOBUILD=1: the last build again. Needs what gpu.py needs.
name="$1"; export ORBCLIP="$2" ORBITAL=0 GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 ZOOM="${ZOOM:-1.0}" CAMAT="${CAMAT:-${ORBAT:-1000,420}}"
cd "$(dirname "$0")"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe=orbital.exe
[ -n "$NOBUILD" ] || mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > out/orbital.log 2>&1 || { grep error out/orbital.log; exit 1; }
cd out; rm -f "$name"-[0-9]*.gpu; mono "$exe" "$name" "${WAVE:-3}" 0.5 1 hud > /dev/null 2> "$name.log"
case "$ORBCLIP" in *:*) export CLIPFPS="${ORBCLIP##*:}";; *) export ONLYSHEET=1;; esac
SHEET="${SHEET:-3}" python3 ../katana.py "${CROP:-1280x720}" "$name"

#!/bin/bash
# Tools/Preview/record.sh <folder> [Warden Lich ...]: every boss's clips as the game draws them, part by part (ShotRecord.cs), for Tools/Blender/blend_moves.py. Needs mono.
shopt -s globstar
set -e
mkdir -p "$1"; to=$(cd "$1" && pwd); shift
cd "$(dirname "$0")"
R=../../Assets/Scripts
exe="$to/record.exe"
rm -f "$to"/*.rec
mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:"$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs >/dev/null 2>&1 || { echo "the preview doesn't compile: Tools/CompileCheck/check.sh"; exit 1; }
mkdir -p out; cd out
ask() { RECORD="$to" RECORDONLY="$1" NINJA=0 VIEW=3d mono "$exe" record 9 1 1 hud 2>&1 >/dev/null | tail -12; [ -s "$to/$1Moves.rec" ]; }
export -f ask; export to exe
printf '%s\n' ${@:-Warden Queen Reaper Singularity Colossus Duelist Lich Herald Devourer Eclipse} | xargs -P "$(nproc)" -I{} bash -c 'ask {}'  # (several at once)

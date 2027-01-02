#!/bin/bash
# The Blood Golem through the real game (ShotGolem.cs) in the 3D view, drawn by the game's shaders:
#   Tools/Preview/golemclip.sh <every> [pack] [boss] [friend] [plain]   -> out/go-<look>.mp4 (60 a second at every 1) and .png (a sheet)
# Env: GOLEMLABEL=1 (the time since the start on the sheet), GOLEMFROM, GOLEMTO (s), GOLEMZOOM, GOLEMALT (s, when the Alt is pressed), NOBUILD=1, CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (2). Needs what gpu.py needs, and ffmpeg.
cd "$(dirname "$0")"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- pack boss
[ -n "$NOBUILD" ] || mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/golemclip.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > out/golemclip.log 2>&1 || { grep error out/golemclip.log | head; exit 1; }
cd out; names=(); for x in "$@"; do names+=("go-$x"); rm -f "go-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-2}" -I@ sh -c "GOLEMPLAY=@,$every mono golemclip.exe go-@ 3 0.5 2 hud > /dev/null 2> go-@.log || tail -3 go-@.log"
python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"

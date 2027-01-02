#!/bin/bash
# Living Bolt through the real game (ShotBolt.cs) in the 3D view, drawn by the game's shaders:
#   Tools/Preview/boltclip.sh <every> [pack] [boss] [friend] [plain]   -> out/lb-<look>.mp4 (60 a second at every 1) and .png (a sheet)
# Env: BOLTLABEL=1 (the time since the start on the sheet), BOLTFROM, BOLTTO (s), BOLTZOOM, NOBUILD=1, CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (2). Needs what gpu.py needs, and ffmpeg.
cd "$(dirname "$0")"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- pack boss
[ -n "$NOBUILD" ] || mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/boltclip.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > out/boltclip.log 2>&1 || { grep error out/boltclip.log | head; exit 1; }
cd out; names=(); for x in "$@"; do names+=("lb-$x"); rm -f "lb-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-2}" -I@ sh -c "BOLTPLAY=@,$every mono boltclip.exe lb-@ 3 0.5 2 hud > /dev/null 2> lb-@.log || tail -3 lb-@.log"
python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"

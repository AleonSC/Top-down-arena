#!/bin/bash
# Aeroaegis through the real game (ShotAero.cs) in the 3D view, drawn by the game's shaders:
#   Tools/Preview/aeroclip.sh <every>[,<from>,<to>] [self] [ally] [mastered] [break]   -> out/ae-<which>.mp4 and .png (a sheet); from and to in frames, 60 a second
# Env: AEROGUN=<WeaponId> (WindClash), AEROLABEL=1 (the time on the sheet), AEROZOOM (3), REDUCED=1, NOBUILD=1, CROP (1000x600), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4). Its log says how far the caster's arms were in its body (arms.sh's measure: over 1.5 shows, a jump over 10 is a snap). Needs what gpu.py needs, and ffmpeg.
cd "$(dirname "$0")"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS="${CLIPFPS:-$((60 / ${every%%,*}))}"; [ $# = 0 ] && set -- self ally mastered break
[ -n "$NOBUILD" ] || mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/aeroclip.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > out/aeroclip.log 2>&1 || { grep error out/aeroclip.log | head; exit 1; }
cd out; names=(); for x in "$@"; do names+=("ae-$x"); rm -f "ae-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "AEROPLAY=@,$every mono aeroclip.exe ae-@ 3 0.5 3 hud > /dev/null 2> ae-@.log; tail -2 ae-@.log"
python3 ../katana.py "${CROP:-1000x600}" "${names[@]}"

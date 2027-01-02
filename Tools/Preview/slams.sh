#!/bin/bash
# The ground rippling under each weapon's slam (Game/GroundRippleLook.cs, ShotSlams.cs), in the real game and the 3D view. Says which weapons never rippled.
#   Tools/Preview/slams.sh <every> <frames> [<WeaponId> ...]   -> out/slam-<WeaponId>.png (a sheet) and .mp4; no weapons: every one that slams
# Env: SLAMZOOM (1.7), SLAMSKIP, SLAMFOES=<n> (3; a crowd), REDUCED=1, CROP=<w>x<h> (720x480), SHEET=<columns> (6), SHEETK (0.5), ONLYSHEET=1 (no video), JOBS (4).
here="$(dirname "$0")"; how="$1,$2"; shift 2
[ $# = 0 ] && set -- Warhammer Quarterstaff Vowguard TwinBlades Greatsword ArcKnuckles Katana Nunchaku StormHammer FrostLance Stonespear GolemStaff BoneGuard WyvernStaff BumbleRemote BloodBlast HeartFlail
export GPU=1 VIEW=3d KNIGHT=1 NINJA=0 NOHUD=1
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe="slams.$$.exe"; trap 'rm -f "out/$exe"' EXIT
mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > "out/$exe.log" || { grep error "out/$exe.log"; exit 1; }
rm -f "out/$exe.log"; cd out;
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I{} sh -c 'rm -f slam-{}-[0-9]*.gpu; SLAMCLIP="{},$2" mono "$1" slam-{} 3 0.5 1 hud > /dev/null 2> slam-{}.log; tail -1 slam-{}.log' _ "$exe" "$how"
made=(); for w in "$@"; do ls "slam-$w"-[0-9]*.gpu > /dev/null 2>&1 && made+=("slam-$w"); done
[ ${#made[@]} = 0 ] || python3 ../katana.py "${CROP:-720x480}" "${made[@]}"

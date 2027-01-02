#!/bin/bash
# A caster close up in the 3D view, through the real game: its body, hands and what it holds as it casts (ShotCast.cs). A sheet of frames each, and a video.
#   Tools/Preview/cast.sh <out> <WeaponId>[:tap|:alt|:althold] a:<AbilityId> ...   -> out/<out>-<WeaponId>[-alt].png (and .mp4 with CASTEVERY=1 or 2)
# Env: CASTTO, CASTAT, CASTHOLD (s), CASTEVERY (frames), CASTZOOM, CASTCAM (px along the aim), CASTAIM (rad), CASTWALK=1, CASTFREE=1 (the enemies walk), CASTFOE=<EnemyType>, CASTAROUND=<n> (eight or more all round it), CASTPRESS=<s> (the key again), CASTHURT=1 (it can be hurt), REDUCED=1 (ShotCast.cs); CROP=<w>x<h> (520x520), SHEET=<columns> (8), SHEETK (0.5), JOBS (4), EXE=<built cast.exe in out/> (not built again).
# Needs what gpu.py needs, and ffmpeg.
here="$(dirname "$0")"; out="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 SHEET="${SHEET:-8}" CASTEVERY="${CASTEVERY:-6}"; if [ "$CASTEVERY" -gt 2 ]; then export ONLYSHEET=1; else export CLIPFPS=$((60 / CASTEVERY)); fi
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe="${EXE:-cast.$$.exe}"
if [ -z "$EXE" ]; then
  trap 'rm -f "out/$exe"' EXIT
  mcs -langversion:7.2 -nowarn:414,168,169,649,219,618,1717 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs 2>&1 | grep error && exit 1
fi
cd out; names=""; for w in "$@"; do n="$out-${w//:/-}"; names="$names $n"; rm -f "$n"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I{} sh -c 'n="$2-$(echo {} | tr : -)"; CASTCLIP={} mono "$1" "$n" 3 0.1 1 hud > /dev/null 2> "$n.log" || { echo "$n: "; tail -4 "$n.log"; }' _ "$exe" "$out"
python3 ../katana.py "${CROP:-520x520}" $names

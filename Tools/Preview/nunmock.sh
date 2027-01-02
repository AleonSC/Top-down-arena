#!/bin/bash
# The Nunchaku's moves played by the game in the 3D view (ShotNunMock.cs, Docs/NunchakuRework.md), several clips at once, as videos and sheets.
#   Tools/Preview/nunmock.sh <every> <name>=<move>[+<move>...][,<tail s>] ...   -> out/nu-<name>.mp4 (60 a second) and .png (a sheet)
# Moves: Storm snap coil drum clap; Windmill saw gate cross link; the stance changes rotor and fall (plain: one while its move cools down); hold:<s>: standing, under fire in the Windmill; wait:<s>.
# Each goes on at the moment the next press would count; the last one plays out. The whole flow: flow=snap+coil+drum+clap+rotor+hold:0.8+saw+gate+cross+link+fall
# Env: NUNZOOM (3.5), NUNAIM (degrees), NUNEXTRA (extra projectiles), NUNSWATS (shots already counted), NUNSAY=1 (the stance and move on it), NUNBUILD=0 (keep the last build; no clips: build only),
# CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
cd "$(dirname "$0")"; shopt -s globstar; S=out/nusrc; rm -rf $S; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 KNIGHT=1 NOHUD=1
if [ "$NUNBUILD" != 0 ]; then
  sed 's/if (StageClip(name)/if (NunMockClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs; grep -q NunMockClip $S/ShotGpu.cs || { echo "ShotGpu.cs has moved: no place for the clip"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/nunmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/**/*.cs $R/Game/**/*.cs $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do n="nu-${s%%=*}"; names+=("$n"); rm -f "$n"-[0-9]*.gpu; v="${s#*=}"; t="${v#*,}"; [ "$t" = "$v" ] && t=0; echo "$n ${v%%,*} $t"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'NUNCLIP="$2,'"$how"',$3" mono "$0" "$1" 3 0.5 1 hud > /dev/null 2> "$1.log"' nunmock.exe
for s in "$@"; do names+=("nu-${s%%=*}"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

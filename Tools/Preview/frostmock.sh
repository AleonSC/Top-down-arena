#!/bin/bash
# The Frost Lance rework's mockups (ShotFrostMock.cs, Docs/FrostLanceRework.md) as looping videos, through the game's shaders:
#   Tools/Preview/frostmock.sh [<look> ...]   -> out/fm-<look>.mp4, .png (a still, BALLSTILL s in); no looks: all eight
# Env: BALLAT=<s>,<s>,... (only those moments, as stills x-000.png ...), CROP (1080x560), JOBS (4), NOBUILD=1. Needs what gpu.py needs, and ffmpeg.
here="$(dirname "$0")"; export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1
cd "$here"; shopt -s globstar; mkdir -p out/fmsrc; R=../../Assets/Scripts
[ $# = 0 ] && set -- today skewer garden vault zero charge hurl rampart
if [ -z "$NOBUILD" ]; then
  sed -e 's/^\( *\)DrawHelis(t);/\1DrawFrostMock(t); DrawHelis(t);/' -e 's/PvAloft(HeroAloft(p));/PvAloft(fmLook != null ? FmUp : HeroAloft(p));/' $R/Game/WorldRenderer.cs > out/fmsrc/WorldRenderer.cs
  sed -e '/FlPose FlPoseOf(Player p, float t)/{n;s/{/{ if (FmOwnPose) return FmPose(out _, out _);/}' \
      -e 's/wpRest = FlNewest/wpRest = !FmOwnPose \&\& FlNewest/' -e 's/^\( *\)WpAdd("FrostLance", /\1if (FmOwnPose) { FmPose(out wpZ, out wpSlope); }\n&/' $R/Game/FrostLanceLook.cs > out/fmsrc/FrostLanceLook.cs
  mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:out/frostmock.exe Stubs.cs Shot*.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/FrostLanceLook.cs$') out/fmsrc/*.cs > out/fmsrc/log 2>&1 || { grep error out/fmsrc/log | head; exit 1; }
fi
cd out; names=()
for x in "$@"; do names+=("fm-$x"); rm -f "fm-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c 'FROSTMOCK=@,2 mono frostmock.exe fm-@ 3 0.5 1 hud > /dev/null 2> fm-@.log || tail -3 fm-@.log'
python3 ../ballmock.py "${CROP:-1080x560}" "${names[@]}"

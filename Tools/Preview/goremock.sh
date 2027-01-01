#!/bin/bash
# The Gore Mortar rework's mockups (ShotGoreMock.cs, Docs/GoreMortarRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/goremock.sh <every> [<look> ...]   -> out/gm-<look>.mp4 (60 a second over <every>) and .png (a sheet); no looks: all eight
# Looks: today today-alt (the game's) shells jaws drum (Fire) hand leap roll (Alt). Env: GOREAT=<s>,<s>,... (only those moments), GORELABEL=1 (the time on the sheet), GOREZOOM, GOREBODY=1 (the camera on the body), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Needs what gpu.py needs, and ffmpeg. The game's code has nothing of it: copies of five files are compiled here, changed to ask the mockup first. <every> 0: only build it.
cd "$(dirname "$0")"; shopt -s globstar; S=out/gmsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS=$((60 / (every > 0 ? every : 1))); [ $# = 0 ] && set -- today today-alt shells jaws drum hand leap roll
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)DrawHelis(t);/\1DrawGoreMock(t); DrawHelis(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/^\( *\)HmWatch(p, b, first);/\1HmWatch(p, b, first); GbPlay(p, b, now);/' $R/Game/Views/Models/HemoMoves.cs > $S/HemoMoves.cs
  sed 's/float LiftOf(Enemy e) => /&GbLift(e, out float gk) ? gk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/if (wet && age > 0.15f)/if (wet \&\& age > 0.15f \&\& gbLook == null)/' $R/Game/GoreMortarLook.cs > $S/GoreMortarLook.cs  # (the closing rim: too many rings where pools overlap)
  sed 's/if (StageClip(name)/if (GoreClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q DrawGoreMock $S/WorldRenderer.cs && grep -q GbPlay $S/HemoMoves.cs && grep -q GbLift $S/LaunchLook.cs && grep -q 'gbLook == null' $S/GoreMortarLook.cs && grep -q GoreClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/goremock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/HemoMoves.cs$\|/LaunchLook.cs$\|/GoreMortarLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head; exit 1; }
fi
[ "$every" = 0 ] && exit 0
cd out; names=(); for x in "$@"; do names+=("gm-$x"); rm -f "gm-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "GOREMOCK=@,$every mono goremock.exe gm-@ 3 0.5 2 hud > /dev/null 2> gm-@.log || tail -3 gm-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

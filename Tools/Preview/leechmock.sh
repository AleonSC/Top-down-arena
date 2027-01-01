#!/bin/bash
# The Leech Tendrils rework's mockups (ShotLeechMock.cs, Docs/LeechTendrilsRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/leechmock.sh <every> [<look> ...]   -> out/lt-<look>.mp4 (60 a second) and .png (a sheet); no looks: all ten
# Looks: today today-alt (the game itself, as it is now) thresh frenzy under (Fire) swallow stride kraken shield brood (Alt). Env: LTLABEL=1 (the time on the sheet), LTFROM, LTTO (s), LTZOOM, LTBODY=1 (the camera on the body), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Needs what gpu.py needs, and ffmpeg. The game's code has nothing of it: copies of a few files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/ltsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- today today-alt thresh frenzy under swallow stride kraken shield brood
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)DrawHelis(t);/\1LcFx(t); DrawHelis(t);/; s/^\( *\)DrawAirTrails();/\1if (!LcOn) DrawAirTrails();/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/^\( *\)HmWatch(p, b, first);/&\n\1LcPlay(p, b, now);/' $R/Game/Views/Models/HemoMoves.cs > $S/HemoMoves.cs
  sed 's/^\( *\)WpPut("LeechMaw");/&\n\1if (LcBig()) break;/' $R/Game/Views/Models/HeldWeaponsBlender.cs > $S/HeldWeaponsBlender.cs
  sed 's/float LiftOf(Enemy e) => /&LcLift(e, out float lcUp) ? lcUp : /; /float DrawAirMark(/{n;s/{/{ if (LcOn) return 0f;/}' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed '/void DrawLeechTendrils(float t)/{n;s/{/{ if (LcBig()) return;/}' $R/Game/HemomancerLook.cs > $S/HemomancerLook.cs
  sed 's/if (StageClip(name)/if (LeechClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q LcFx $S/WorldRenderer.cs && grep -q LcPlay $S/HemoMoves.cs && grep -q LcBig $S/HeldWeaponsBlender.cs && grep -q 'LcOn) DrawAir' $S/WorldRenderer.cs && grep -q LcOn $S/LaunchLook.cs && grep -q LcLift $S/LaunchLook.cs && grep -q LcBig $S/HemomancerLook.cs && grep -q LeechClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/leechmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/HemoMoves.cs$\|/HeldWeaponsBlender.cs$\|/LaunchLook.cs$\|/HemomancerLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head; exit 1; }
fi
cd out; names=(); for x in "$@"; do names+=("lt-$x"); rm -f "lt-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "LEECHMOCK=@,$every mono leechmock.exe lt-@ 3 0.5 2 hud > /dev/null 2> lt-@.log || tail -3 lt-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

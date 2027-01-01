#!/bin/bash
# The Honeybee Staff rework's mockups (ShotBeeMock.cs, Docs/HoneybeeRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/beemock.sh <every> [<look> ...]   -> out/bee-<look>.mp4 (60 a second over <every>) and .png (a sheet); no looks: all eight
# Looks: today (the game's) squad giant comb lift (Fire) gild wax boil (the bees and your honey). Env: BEEAT=<s>,<s>,... (only those moments), BEELABEL=1 (the time on the sheet), BEEZOOM, BEEBODY=1 (the camera on the body), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Needs what gpu.py needs, and ffmpeg. The game's code has nothing of it: copies of four files are compiled here, changed to ask the mockup first. <every> 0: only build it.
cd "$(dirname "$0")"; shopt -s globstar; S=out/beesrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS=$((60 / (every > 0 ? every : 1))); [ $# = 0 ] && set -- today squad giant comb lift gild wax boil
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)DrawHelis(t);/\1DrawBeeMock(t); DrawHelis(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/^\( *\)SmWatch(p, b, now);/\1{ SmWatch(p, b, now); QbPlay(p, b, now); }/' $R/Game/Views/Models/SummonerMoves.cs > $S/SummonerMoves.cs
  sed 's/float LiftOf(Enemy e) => /&QbLift(e, out float qb) ? qb : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/if (StageClip(name)/if (BeeClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q DrawBeeMock $S/WorldRenderer.cs && grep -q QbPlay $S/SummonerMoves.cs && grep -q QbLift $S/LaunchLook.cs && grep -q BeeClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/beemock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/SummonerMoves.cs$\|/LaunchLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head; exit 1; }
fi
[ "$every" = 0 ] && exit 0
cd out; names=(); for x in "$@"; do names+=("bee-$x"); rm -f "bee-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "BEEMOCK=@,$every mono beemock.exe bee-@ 3 0.5 2 hud > /dev/null 2> bee-@.log || tail -3 bee-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

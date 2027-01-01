#!/bin/bash
# The Needle Swarm's rework mockups (ShotSwarmMock.cs, Docs/NeedleSwarmRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/swarmmock.sh <every>[,<from>,<to>] [<look> ...]   -> out/sw-<look>.mp4 (60 a second) and .png (a sheet); from, to: seconds; no looks: all ten
# Looks: today today-alt (the game itself, as it is now: swarmclip.sh shows it better) wings screw flock (Fire) storm lance maiden maw lotus (Alt). Env: SWLABEL=1 (the time on the sheet), SWZOOM, SWBODY=1 (the camera on the body), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Needs what gpu.py needs, and ffmpeg. The game's code has nothing of it: copies of a few files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/swsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- today today-alt wings screw flock storm lance maiden maw lotus
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)DrawHelis(t);/\1NwFx(t); DrawHelis(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/var clip = HmClipOf(b.Move);/var clip = NwBody(p, b, now) ?? HmClipOf(b.Move);/' $R/Game/Views/Models/HemoMoves.cs > $S/HemoMoves.cs
  rm -f $S/NeedleSwarmLook.cs; sed '/void DrawSwarms(float t)/{n;s/{/{ if (NwOn) return;/}' $R/Game/Views/Models/SwarmMoves.cs > $S/SwarmMoves.cs
  sed 's/if (StageClip(name)/if (SwarmClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q NwFx $S/WorldRenderer.cs && grep -q NwBody $S/HemoMoves.cs && grep -q NwOn $S/SwarmMoves.cs && grep -q SwarmClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/swarmmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/HemoMoves.cs$\|/SwarmMoves.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head; exit 1; }
fi
cd out; names=(); for x in "$@"; do names+=("sw-$x"); rm -f "sw-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "SWARMMOCK=@,$every mono swarmmock.exe sw-@ 3 0.5 1 hud > /dev/null 2> sw-@.log || tail -3 sw-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

#!/bin/bash
# The Wisp Lantern rework's mockups (ShotWispMock.cs, Docs/WispLanternRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/wispmock.sh <every> [<look> ...]   -> out/wl-<look>.mp4 (60 a second) and .png (a sheet); no looks: all nine
# Looks: lights lamp haunt (Fire, three presses each) gulp out away cage (Alt), today today-alt (the game's own, played by the game).
# Env: WISPLABEL=1 (the time on the sheet), WISPZOOM, WISPBODY=1 (the camera on the body), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Needs what gpu.py needs, and ffmpeg. The game's code has nothing of it: copies of three files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/wlsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- lights lamp haunt gulp out away cage today today-alt
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)DrawHelis(t);/\1DrawWispMock(t); DrawHelis(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/^\( *\)SmWatch(p, b, now);/\1{ if (!WlPlay(b, now)) SmWatch(p, b, now); }/' $R/Game/Views/Models/SummonerMoves.cs > $S/SummonerMoves.cs
  sed 's/^\( *\)WpPut("WispLantern");/\1if (WlOff) { WpPut("WlStick"); break; } WpPut("WispLantern");/' $R/Game/Views/Models/HeldWeaponsBlender.cs > $S/HeldWeaponsBlender.cs
  sed 's/if (StageClip(name)/if (WispClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q DrawWispMock $S/WorldRenderer.cs && grep -q WlPlay $S/SummonerMoves.cs && grep -q WlOff $S/HeldWeaponsBlender.cs && grep -q WispClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/wispmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/SummonerMoves.cs$\|/HeldWeaponsBlender.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -20; exit 1; }
fi
cd out; names=(); for x in "$@"; do names+=("wl-$x"); rm -f "wl-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "WISPMOCK=@,$every mono wispmock.exe wl-@ 3 0.5 2 hud > /dev/null 2> wl-@.log || tail -3 wl-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

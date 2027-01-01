#!/bin/bash
# The Wolf Whistle rework's mockups (ShotWolfMock.cs, Docs/WolfWhistleRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/wolfmock.sh <every> [<look> ...]   -> out/wm-<look>.mp4 (60 a second) and .png (a sheet); no looks: all of them
# Looks: today (the game itself) notes point run (Fire) ride ring howl fetch (Alt). Env: WMLABEL=1 (the time on the sheet), WMZOOM, NOBUILD=1, CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Needs what gpu.py needs, and ffmpeg. The game's code has nothing of it: copies of a few files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/wmsrc; mkdir -p $S; R=../../Assets/Scripts; M=$R/Game/Views/Models; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- today notes point run ride ring howl fetch
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)DrawHelis(t);/\1DrawWolfMock(t); DrawHelis(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/^\( *\)SmWatch(p, b, now);/\1{ if (!WmPlay(p, b, now)) SmWatch(p, b, now); }/' $M/SummonerMoves.cs > $S/SummonerMoves.cs
  sed 's/if (!MsMinion(m, t, bAlpha))/if (!MsMinion(m, t, bAlpha, 1f, WmLift(m)))/' $R/Game/WolfLook.cs > $S/WolfLook.cs
  sed 's/MsBiteOf(v, 8f, out float jaw, out float lunge);/& WmJaw(m, ref jaw, ref lunge);/; s/howl = MnHeld(t, mn.Calls, 0.16f, 0.95f, 0.25f)/howl = Mathf.Max(WmHowl(m), MnHeld(t, mn.Calls, 0.16f, 0.95f, 0.25f))/; s/0.17f \* bound - 0.03f \* jaw/WmPitch(m) + &/' $M/AbilityBeasts.cs > $S/AbilityBeasts.cs
  sed 's/if (StageClip(name)/if (WolfClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q DrawWolfMock $S/WorldRenderer.cs && grep -q WmPlay $S/SummonerMoves.cs && grep -q WmLift $S/WolfLook.cs && grep -q WmJaw $S/AbilityBeasts.cs && grep -q WmHowl $S/AbilityBeasts.cs && grep -q WmPitch $S/AbilityBeasts.cs && grep -q WolfClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/wolfmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/SummonerMoves.cs$\|/WolfLook.cs$\|/AbilityBeasts.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -20; exit 1; }
fi
cd out; names=(); for x in "$@"; do names+=("wm-$x"); rm -f "wm-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "WOLFMOCK=@,$every mono wolfmock.exe wm-@ 3 0.5 1 hud > /dev/null 2> wm-@.log || tail -3 wm-@.log"
python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"

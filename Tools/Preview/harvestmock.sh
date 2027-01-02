#!/bin/bash
# Crimson Harvest's new looks (ShotHarvestMock.cs, Docs/CrimsonHarvestLooks.md) in the real ult, played by the game (ShotHarvest.cs) in the 3D view, as videos and sheets.
#   Tools/Preview/harvestmock.sh <every> [burst] [rose]   -> out/hv-<look>.mp4 (at the real speed) and .png (a sheet)
# (today: the look in the game now, as harvestclip.sh.) burst-close (and so on): the ball near by, till the throw.
# Env: HARVESTFROM, HARVESTTO and HARVESTGO (s: from, to, the throw), HARVESTZOOM, HARVESTX, HARVESTY (the camera), HARVESTFOES, HARVESTLABEL=1 (the time on the sheet), REDUCED=1, NOBUILD=1, CROP (1120x640), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of them: copies of three of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/hvsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-2}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS="${CLIPFPS:-$((60 / every))}"; [ $# = 0 ] && set -- burst rose burst-close rose-close
if [ -z "$NOBUILD" ]; then
  sed '/void DrawHarvest(Player p, float t)/{n;s/{/{ if (HkOn) { HkPlayer(p); return; }/}; /void DrawHarvestThrowFx(Effect fx)/{n;s/{/{ if (HkOn) { HkThrow(fx); return; }/}' $R/Game/CrimsonHarvestLook.cs > $S/CrimsonHarvestLook.cs
  sed '/void VbDraw3D(bool glow)/{n;s/{/{ HkTick();/}; /void VbFloor()/{n;s/{/{ HkTick();/}' $R/Game/BloodBlastFxLook.cs > $S/BloodBlastFxLook.cs
  sed '/void CbSee(Effect fx)/{n;s/{/{ if (HkOn) return;/}' $R/Game/CrimsonHarvestBurst.cs > $S/CrimsonHarvestBurst.cs
  for h in CrimsonHarvestLook:HkPlayer CrimsonHarvestLook:HkThrow BloodBlastFxLook:HkTick CrimsonHarvestBurst:HkOn; do
    f="${h%%:*}"; grep -q "${h#*:}" "$S/$f.cs" || { echo "the game's code has moved: no place for the hook $h"; exit 1; }
  done
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/harvestmock.exe Stubs.cs Shot*.cs $R/Core/**/*.cs $(ls $R/Game/**/*.cs | grep -v '/CrimsonHarvestLook.cs$\|/CrimsonHarvestBurst.cs$\|/BloodBlastFxLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=(); for x in "$@"; do names+=("hv-$x"); rm -f "hv-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "HARVESTLOOK=@ HARVESTPLAY=$every mono harvestmock.exe hv-@ 3 0.5 1 hud > /dev/null 2> hv-@.log; tail -3 hv-@.log"
python3 ../katana.py "${CROP:-1120x640}" "${names[@]}"

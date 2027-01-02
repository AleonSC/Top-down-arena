#!/bin/bash
# Aeroaegis reworked, acted out in the 3D view (ShotAeroMock.cs, Docs/AeroaegisRework.md), several clips at once, as videos and sheets.
#   Tools/Preview/aeromock.sh <every>[,<from>,<to>] <id> ...   -> out/ag-<id>.mp4 (at the real speed) and .png (a sheet)
# Ids: serpent hurricane today, and with -ally (serpent-ally, ...): cast on a teammate. Env: AGZOOM (2.7), AGLABEL=1 (the time on the sheet), REDUCED=1, AGBUILD=0 (keep the last build), CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first. Needs what gpu.py needs, and ffmpeg.
cd "$(dirname "$0")"; shopt -s globstar; S=out/agsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS="${CLIPFPS:-$((60 / ${how%%,*}))}"
if [ "$AGBUILD" != 0 ]; then
  sed 's/^\( *\)OaDraw(glow);/\1AgDraw(glow); OaDraw(glow);/' $R/Game/Views/Models/KatanaMoves.cs > $S/KatanaMoves.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ AgFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed '/void DrawAeroaegis(Player p, float t)/{n;s/{/{ if (AgNow != null) return;/}' $R/Game/AeroaegisLook.cs > $S/AeroaegisLook.cs
  sed 's/if (ArmCheck(name, frame)/if (AeroClip(name, frame) || ArmCheck(name, frame)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in KatanaMoves:AgDraw MeleeLooks:AgFloor AeroaegisLook:AgNow ShotGpu:AeroClip; do grep -q "${h#*:}" "$S/${h%%:*}.cs" || { echo "the game's code has moved: no place for the hook $h"; exit 1; }; done
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/aeromock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/**/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/MeleeLooks.cs$\|/AeroaegisLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do rm -f "ag-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -I{} sh -c 'AEROCLIP="{},'"$how"'" mono aeromock.exe "ag-{}" 3 0.5 3 hud > /dev/null 2> "ag-{}.log"'
for s in "$@"; do names+=("ag-$s"); done
python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"

#!/bin/bash
# Wind Clash's rework acted out in the 3D view (ShotWindMock.cs, Docs/WindClashRework.md), several clips at once, as videos and sheets.
#   Tools/Preview/windmock.sh <every>[,<from>,<to>] <clip> ...   -> out/wc-<clip>.mp4 (60 a second) and .png (a sheet)
# Clips: show (chain one, the switch, chain two, the switch back), gust, whirl, sw-tail, sw-under, a-both, game (Wind Clash as it's built, played by the game itself: both chains and both switches); c-<move>: a move of a
# chain cut out for the chain builder; or a move by itself: palms scythe updraft ram cross flurry | drag wheel twister down lap | tail clap undertow draft.
# Env: LKZOOM, LKLABEL=1 (the move's own time on the sheet), LKBUILD=0 (keep the last build), CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The mockup's own acting isn't in the game's code: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/wcsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$LKBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1LkFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/^\( *\)b.Free = free;/\1if (WqPose(p, b, v, now)) steps = true;\n&/' $M/SpellMoves.cs > $S/SpellMoves.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ LkFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/if (StageClip(name)/if (WindClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in KatanaMoves:LkFx SpellMoves:WqPose MeleeLooks:LkFloor LaunchLook:LkLift ShotGpu:WindClip; do
    grep -q "${h#*:}" "$S/${h%%:*}.cs" || { echo "the game's code has moved: no place for the hook $h"; exit 1; }
  done
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/windmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/SpellMoves.cs$\|/MeleeLooks.cs$\|/LaunchLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
[ $# = 0 ] && exit 0
cd out; names=()
for s in "$@"; do rm -f "wc-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -I{} sh -c 'WINDCLIP="{},'"$how"'" mono windmock.exe "wc-{}" 3 0.5 1 hud > /dev/null 2> "wc-{}.log"'
for s in "$@"; do names+=("wc-$s"); done
python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"

#!/bin/bash
# The Embolus Spears' rework acted out in the 3D view (ShotEmbolusMock.cs, Docs/EmbolusSpearsRework.md), several clips at once, as videos and sheets.
#   Tools/Preview/embolusmock.sh <every>[,<from>,<to>] <clip> ...   -> out/em-<clip>.mp4 (60 a second) and .png (a sheet)
# Clips: today (the weapon as it is, played by the game); a-<alt>: impaler great maiden tourniquet descent; chain (the proposed chain); c-<move>, a move cut out for the chain builder: cross drill root rain wheel line.
# Env: LKZOOM, LKLABEL=1 (the move's own time on the sheet), LKBUILD=0 (keep the last build), CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/emsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$LKBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1LkFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/^\( *\)\/\/ always: breathing.*$/\1if (EmOn(p)) { EmPose(v); quiet = 0f; }\n&/; s/^\( *\)HmBleed(p, b, dt, u);/\1if (EmOn(p)) { b.K.At = now - 0.45f; b.Feet = 1f; }\n&/' $M/HemoMoves.cs > $S/HemoMoves.cs
  sed '/float EsHeldGrow(Player p, int i)/{n;s/{/{ if (EmOn(p)) return EmGrow(i);/}' $R/Game/EmbolusLook.cs > $S/EmbolusLook.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ LkFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/if (StageClip(name)/if (EmbolusClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in KatanaMoves:LkFx HemoMoves:EmPose HemoMoves:b.Feet.=.1f EmbolusLook:EmGrow MeleeLooks:LkFloor LaunchLook:LkLift ShotGpu:EmbolusClip; do
    grep -q "${h#*:}" "$S/${h%%:*}.cs" || { echo "the game's code has moved: no place for the hook $h"; exit 1; }
  done
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/embolusmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/HemoMoves.cs$\|/EmbolusLook.cs$\|/MeleeLooks.cs$\|/LaunchLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=()
for s in "$@"; do rm -f "em-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -I{} sh -c 'EMBOLUSCLIP="{},'"$how"'" mono embolusmock.exe "em-{}" 3 0.5 1 hud > /dev/null 2> "em-{}.log" || tail -3 "em-{}.log"'
for s in "$@"; do names+=("em-$s"); done
python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"

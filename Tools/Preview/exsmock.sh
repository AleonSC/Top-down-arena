#!/bin/bash
# Exsanguinate's rework acted out in the 3D view (ShotExsMock.cs, Docs/ExsanguinateRework.md), several clips at once, as videos and sheets.
#   Tools/Preview/exsmock.sh <every>[,<from>,<to>] <clip> ...   -> out/xs-<clip>.mp4 (at the real speed) and .png (a sheet)
# Clips: whirlpool gallows, and today (the one in the game, played by the game: the Gallows since it was built).
# Env: XSFOES=<n> (`today` with only the last n of its enemies: 1 is the heavy one, 0 nobody), XSZOOM, XSLABEL=1 (the move's own time on the sheet), XSBUILD=0 (keep the last build), CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/xssrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 CLIPFPS="${CLIPFPS:-$((60 / ${how%%,*}))}"
if [ "$XSBUILD" != 0 ]; then
  sed 's/^\( *\)b\.K\.Stepped = true;/\1XsPose(p, b, v);\n&/' $R/Game/Views/Models/HemoMoves.cs > $S/HemoMoves.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed '/void EnemyLean(Enemy e)/{n;s/{/{ if (XsLean(e)) return;/}' $R/Game/Bodies.cs > $S/Bodies.cs
  sed '/void DrawLeeches()/{n;s/{/{ XsDraw();/}' $R/Game/Views/Models/LeechMoves.cs > $S/LeechMoves.cs
  sed 's/if (StageClip(name)/if (ExsClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in XsPose:HemoMoves LkLift:LaunchLook XsLean:Bodies XsDraw:LeechMoves ExsClip:ShotGpu; do
    grep -q "${h%:*}" "$S/${h#*:}.cs" || { echo "the game's code has moved: the hook ${h%:*} found no place in ${h#*:}.cs"; exit 1; }; done
  skip=$(ls $S/*.cs | xargs -n1 basename | grep -v ShotGpu | sed 's/^/\//; s/$/$/' | paste -sd'|')
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/exsmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/*.cs $R/Core/**/*.cs $(ls $R/Game/**/*.cs | grep -vE "$skip") > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=()
for s in "$@"; do rm -f "xs-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'XSCLIP="$1,'"$how"'" mono "$0" "xs-$1" 3 0.5 1 hud > /dev/null 2> "xs-$1.log"' exsmock.exe
for s in "$@"; do names+=("xs-$s"); done
python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"

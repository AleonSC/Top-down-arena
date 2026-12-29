#!/bin/bash
# The Blood Brawler in the game, and its rework's mockups (ShotBrawlerMock.cs, Docs/BloodBrawler.md), as looping videos, through the game's shaders:
#   Tools/Preview/brawlermock.sh <show> ...   -> out/bw-<show>.mp4 (60 a second)
# Shows: today (the string as the game draws it) todayflail todayhammer (its Alt; BWROUNDS=<Puppeteer stacks>) · mockups: heavy boxer (the string) grip flail barrage falling clap (Alts). Env: EVERY (1), FROM and TO (frames), SHEET=<columns> (a sheet of the frames instead,
# out/bw-<show>.png, SHEETK its scale), CROP (1080x560), BWZOOM, JOBS (4), NOBUILD=1. Needs what gpu.py needs, and ffmpeg (HANDOFF.md, section 3).
here="$(cd "$(dirname "$0")" && pwd)"; export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1
cd "$here"; shopt -s globstar; S=out/bwsrc; mkdir -p $S; R=../../Assets/Scripts
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)DrawBsFists(p, t);/\1if (!BwDraw(p, t)) DrawBsFists(p, t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs; sed 's/(fx, f, t) => DrawBsBlowFx(fx);/(fx, f, t) => { if (bwLook == null || bwLook == "today") DrawBsBlowFx(fx); };/' $R/Game/WorldEffects.cs > $S/WorldEffects.cs
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/brawlermock.exe Stubs.cs Shot*.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/WorldEffects.cs$') $S/WorldRenderer.cs $S/WorldEffects.cs > $S/log 2>&1 || { grep error $S/log | head; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd $S; names=()
for x in "$@"; do names+=("bw-$x"); rm -f "bw-$x"-[0-9]*.gpu; echo "$x"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'BWMOCK="$0,'"${EVERY:-1}${FROM:+,$FROM,$TO}"'" mono ../brawlermock.exe "bw-$0" 3 0.5 1 hud > /dev/null 2> "bw-$0.log"'
for x in "$@"; do names+=("bw-$x"); done
[ -n "$SHEET" ] && export ONLYSHEET=1 || export SHEET=0
python3 ../../katana.py "${CROP:-1080x560}" "${names[@]}" && for n in "${names[@]}"; do [ -n "$ONLYSHEET" ] && mv $n.png .. || mv $n.mp4 ..; done

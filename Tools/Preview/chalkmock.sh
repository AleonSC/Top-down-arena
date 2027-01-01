#!/bin/bash
# The Spirit Chalk rework's mockups (ShotChalkMock.cs, Docs/SpiritChalkRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/chalkmock.sh <every> [<look> ...]   -> out/ck-<look>.mp4 (60 a second over <every>) and .png (a sheet); no looks: all eight
# Looks: today today-alt (the game's) draw snap rise (Fire) whale door dust (Alt). Env: CHALKAT=<s>,<s>,... (only those moments), CHALKLABEL=1 (the time on the sheet), CHALKZOOM, CHALKBODY=1 (the camera on the body), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Needs what gpu.py needs, and ffmpeg. The game's code has nothing of it: copies of five files are compiled here, changed to ask the mockup first. <every> 0: only build it.
cd "$(dirname "$0")"; shopt -s globstar; S=out/cksrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS=$((60 / (every > 0 ? every : 1))); [ $# = 0 ] && set -- today today-alt draw snap rise whale door dust
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)DrawHelis(t);/\1DrawChalkMock(t); DrawHelis(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/^\( *\)SmWatch(p, b, now);/\1{ SmWatch(p, b, now); ScPlay(p, b, now); }/' $R/Game/Views/Models/SummonerMoves.cs > $S/SummonerMoves.cs
  sed 's/if (StageClip(name)/if (ChalkClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for f in HealerAura HealingAura; do sed "/void Draw$f(Player p, float t)/{n;s/{/{ if (scQuiet) return;/}" $R/Game/${f}Look.cs > $S/${f}Look.cs; grep -q scQuiet $S/${f}Look.cs || { echo "$f: a hook found no place"; exit 1; }; done  # (the Healer's aura would hide the floor)
  grep -q DrawChalkMock $S/WorldRenderer.cs && grep -q ScPlay $S/SummonerMoves.cs && grep -q ChalkClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/chalkmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/SummonerMoves.cs$\|/HealerAuraLook.cs$\|/HealingAuraLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head; exit 1; }
fi
[ "$every" = 0 ] && exit 0
cd out; names=(); for x in "$@"; do names+=("ck-$x"); rm -f "ck-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "CHALKMOCK=@,$every mono chalkmock.exe ck-@ 3 0.5 2 hud > /dev/null 2> ck-@.log || tail -3 ck-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

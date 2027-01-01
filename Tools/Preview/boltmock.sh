#!/bin/bash
# Living Bolt's rework mockups (ShotBoltMock.cs, Docs/LivingBoltRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/boltmock.sh <every> [<look> ...]   -> out/bv-<look>.mp4 (60 a second) and .png (a sheet); no looks: all six
# Looks: today (the game itself, as it is now) raiju skyfall circuit doubles ball. Env: BVLABEL=1 (the time on the sheet), BVFROM, BVTO (s), BVZOOM (2.45), NOBUILD=1, CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Needs what gpu.py needs, and ffmpeg. The game's code has nothing of it: copies of a few files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/bvsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- today raiju skyfall circuit doubles ball
if [ -z "$NOBUILD" ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1BvFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/^\( *\)CmWatch(p, b, now, fresh);/\1{ CmWatch(p, b, now, fresh); BvClip(p, b, now); }/; s/if (b == null || p.VanishT > 0f || PvHidesMe(p))/if (b == null || p.VanishT > 0f || PvHidesMe(p) || BvHid(p))/' $M/SpellMoves.cs > $S/SpellMoves.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ BvFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed '/bool BoltHides(Player p)/{n;s/{/{ if (BvHid(p)) return true;/}' $R/Game/LivingBoltLook.cs > $S/LivingBoltLook.cs
  sed '/void DrawBallOrbit(Player p/{n;s/{/{ if (BvOn) return;/}' $R/Game/BallOrbitLook.cs > $S/BallOrbitLook.cs
  sed 's/if (StageClip(name)/if (BoltClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in KatanaMoves:BvFx SpellMoves:BvClip MeleeLooks:BvFloor LivingBoltLook:BvHid BallOrbitLook:BvOn ShotGpu:BoltClip; do grep -q "${h#*:}" "$S/${h%%:*}.cs" || { echo "the game's code has moved: no place for the hook $h"; exit 1; }; done
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/boltmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/SpellMoves.cs$\|/MeleeLooks.cs$\|/LivingBoltLook.cs$\|/BallOrbitLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=(); for x in "$@"; do names+=("bv-$x"); rm -f "bv-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "BOLTMOCK=@,$every mono boltmock.exe bv-@ 3 0.5 1 hud > /dev/null 2> bv-@.log || tail -3 bv-@.log"
python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"

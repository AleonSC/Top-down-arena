#!/bin/bash
# The Storm Hammer's rework acted out in the 3D view (ShotStormMock.cs, Docs/StormHammerRework.md), several clips at once, as videos and sheets.
#   Tools/Preview/stormmock.sh <every>[,<from>,<to>] <clip> ...   -> out/st-<clip>.mp4 (60 a second) and .png (a sheet)
# Clips: show-<alt> (the chain, then that Alt), a-<alt> (the Alt alone), chain, today (the built chain and Alt, played by the game); c-<move>: a move cut out for the chain builder; or a move by itself: hurl crescent ricochet skyfall tether. Alts: slam god bolt storm.
# Env: LKZOOM, LKLABEL=1 (the move's own time on the sheet), LKBUILD=0 (keep the last build), CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/stsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$LKBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1LkFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/KmSet KmSetOf(Player p) => /&StSets(p) ?? (/; /KmSet KmSetOf(Player p) =>/s/;\s*$/);/' $M/KnightMoves.cs > $S/KnightMoves.cs
  sed '/KmMove KmMoveOf(Player p)/{n;n;s/var o = new KmMove();/& if (StMove(p, ref o)) return o;/}' $M/KnightClips.cs > $S/KnightClips.cs
  sed 's/bool CmHas(Player p) => /&!StOn(p) \&\& /' $M/SpellMoves.cs > $S/SpellMoves.cs
  sed '/bool LookDrawsArms(Player p)/{n;s/{/{ if (StOn(p)) return true;/}; s/^\( *\)PvFigureArms(!ownArms, rhx.*$/&\n\1StHold(p);/' $R/Game/CharacterModels.cs > $S/CharacterModels.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ LkFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed 's/if (held) DrawStormHammerIdle(p);/if (held \&\& !StOn(p)) DrawStormHammerIdle(p);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/if (StageClip(name)/if (StormClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in KatanaMoves:LkFx KnightMoves:StSets KnightClips:StMove SpellMoves:StOn CharacterModels:StOn CharacterModels:StHold MeleeLooks:LkFloor LaunchLook:LkLift WorldRenderer:StOn ShotGpu:StormClip; do
    grep -q "${h#*:}" "$S/${h%%:*}.cs" || { echo "the game's code has moved: no place for the hook $h"; exit 1; }
  done
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/stormmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/KnightMoves.cs$\|/KnightClips.cs$\|/SpellMoves.cs$\|/CharacterModels.cs$\|/MeleeLooks.cs$\|/LaunchLook.cs$\|/WorldRenderer.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=()
for s in "$@"; do rm -f "st-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -I{} sh -c 'STORMCLIP="{},'"$how"'" mono stormmock.exe "st-{}" 3 0.5 1 hud > /dev/null 2> "st-{}.log"'
for s in "$@"; do names+=("st-$s"); done
python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"

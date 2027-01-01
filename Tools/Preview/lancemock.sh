#!/bin/bash
# The Lance's stance rework acted out in the 3D view (ShotLanceMock.cs, Docs/LanceRework.md), several takes at once, as videos and sheets.
#   Tools/Preview/lancemock.sh <every>[,<from>,<to>] <move>[+<move>...] ...   -> out/ln-<moves>.mp4 (60 a second) and .png (a sheet)
# Moves: Shield stance jab low bash sweep breach brace; Rush stance run hoist ride timber whirl; switches vault follow (into Rush) hook drop (into Shield). `loop`: both stances and both
# switches as one take. `today`: the chain and Hook & Haul in the game.
# Env: LKZOOM, LKLABEL=1 (the take's own time on the sheet), LKNAMES=1 (each move's name on the picture), LKBUILD=0 (keep the last build), CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/lnsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$LKBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1LkFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/KmSet KmSetOf(Player p) => /&LnmSets(p) ?? (/; /KmSet KmSetOf(Player p) =>/s/;\s*$/);/; s/to - along \* 6f, along/to - along * LnmGrip, along/; s/if (shield < 0 && on > 0f)/if (on > 0f \&\& (shield < 0 || LnmFree \&\& i == l))/; s/else if (moved && end < 90f/else if (LnmFree) { }\n            &/' $M/KnightMoves.cs > $S/KnightMoves.cs
  sed 's/case WeaponId.Lance: KmPlay/case WeaponId.Lance: if (!LnmMove(ref o)) KmPlay/' $M/KnightClips.cs > $S/KnightClips.cs
  sed '/void DrawLanceIdle(Player p, float t)/{n;s/{/{ if (p.Weapon.Id == WeaponId.Lance \&\& !p.Downed \&\& LnmHold(p)) return;/}' $R/Game/LanceLook.cs > $S/LanceLook.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ LkFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/if (StageClip(name)/if (LanceClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in KatanaMoves:LkFx KnightMoves:LnmSets KnightMoves:LnmGrip 'KnightMoves:LnmFree .. i' 'KnightMoves:else if (LnmFree)' KnightClips:LnmMove LanceLook:LnmHold MeleeLooks:LkFloor LaunchLook:LkLift ShotGpu:LanceClip; do
    grep -q "${h#*:}" "$S/${h%%:*}.cs" || { echo "the game's code has moved: no place for the hook $h"; exit 1; }
  done
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/lancemock.exe Stubs.cs $(ls Shot*.cs | grep -v "^ShotGpu.cs$") $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/KnightMoves.cs$\|/KnightClips.cs$\|/LanceLook.cs$\|/MeleeLooks.cs$\|/LaunchLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=()
for s in "$@"; do rm -f "ln-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -I{} sh -c 'LANCECLIP="{},'"$how"'" mono lancemock.exe "ln-{}" 3 0.5 1 hud > /dev/null 2> "ln-{}.log"'
for s in "$@"; do names+=("ln-$s"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

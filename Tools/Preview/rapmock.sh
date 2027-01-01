#!/bin/bash
# The Rapier's two-stance rework acted out in the 3D view (ShotRapMock.cs, Docs/RapierRework.md), several clips at once, as videos and sheets.
#   Tools/Preview/rapmock.sh <every>[,<from>,<to>] <clip> ...   -> out/rp-<clip>.mp4 (60 a second) and .png (a sheet)
# Clips: loop (Point's chain, Passata, Edge's chain, Riposte), point, edge, game (the Rapier as it's built, played by the game itself: both chains and both switches); c-<move>: a move cut out of the loop for the
# chain builder; or a move by itself: thrust double envelop heart flurry over | cut moulinet pirouette flourish hem rose | passata kick riposte fleche.
# Env: LKZOOM, LKLABEL=1 (the move's own time on the sheet), LKBUILD=0 (keep the last build), CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/rpsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$LKBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1LkFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/KmSet KmSetOf(Player p) => /&RqSets(p) ?? (/; /KmSet KmSetOf(Player p) =>/s/;\s*$/);/; s/E = e, Rose = b.Rare/E = e, Rose = b.Rare || LkNow != null \&\& rqEdge/; /void KmLeft(float/{n;s/{/{ if (RqLeft(v, l)) return;/}' $M/KnightMoves.cs > $S/KnightMoves.cs
  sed 's/case WeaponId.Rapier: KmRapier/case WeaponId.Rapier: if (!RqMove(ref o)) KmRapier/' $M/KnightClips.cs > $S/KnightClips.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ LkFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed '/void DrawRapierIdle(Player p, float t)/{n;s/{/{ if (p.Weapon.Id == WeaponId.Rapier \&\& !p.Downed \&\& RqHold(p)) return;/}' $R/Game/RapierLook.cs > $S/RapierLook.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/bool dashing = raw > FeelDashSpeed \&\& /&LkNow == null \&\& /' $R/Game/MoveFeel.cs > $S/MoveFeel.cs
  sed 's/if (StageClip(name)/if (RapClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in KatanaMoves:LkFx KnightMoves:RqSets KnightMoves:RqLeft KnightMoves:rqEdge MoveFeel:LkNow KnightClips:RqMove MeleeLooks:LkFloor RapierLook:RqHold LaunchLook:LkLift ShotGpu:RapClip; do
    grep -q "${h#*:}" "$S/${h%%:*}.cs" || { echo "the game's code has moved: no place for the hook $h"; exit 1; }
  done
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/rapmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/KnightMoves.cs$\|/KnightClips.cs$\|/MeleeLooks.cs$\|/RapierLook.cs$\|/LaunchLook.cs$\|/MoveFeel.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=()
for s in "$@"; do rm -f "rp-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -I{} sh -c 'RAPCLIP="{},'"$how"'" mono rapmock.exe "rp-{}" 3 0.5 1 hud > /dev/null 2> "rp-{}.log"'
for s in "$@"; do names+=("rp-$s"); done
python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"

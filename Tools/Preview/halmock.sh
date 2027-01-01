#!/bin/bash
# The Halberd's two-stance rework acted out in the 3D view (ShotHalMock.cs, Docs/HalberdRework.md), several clips at once, as videos and sheets.
#   Tools/Preview/halmock.sh <every>[,<from>,<to>] <clip> ...   -> out/hb-<clip>.mp4 (60 a second) and .png (a sheet)
# Clips: show (chain one, the switch, chain two, the switch back), reaper, pike, sw-hook, sw-vault, a-hook, a-vault, game (the Halberd as it's built, played by the game itself: both chains and both switches); c-<move>: a move of a chain cut out for the chain builder; or a move by itself: sweep return reap wheel chop hew | thrust second butt rend flurry lunge | hook whirl vault retreat.
# Env: LKZOOM, LKLABEL=1 (the move's own time on the sheet), LKBUILD=0 (keep the last build), CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The mockup's own acting isn't in the game's code: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/hbsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$LKBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1LkFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/KmSet KmSetOf(Player p) => /&HqSets(p) ?? (/; /KmSet KmSetOf(Player p) =>/s/;\s*$/);/' $M/KnightMoves.cs > $S/KnightMoves.cs
  sed 's/case WeaponId.Halberd: KmHalberd/case WeaponId.Halberd: if (!HqMove(ref o)) KmHalberd/' $M/KnightClips.cs > $S/KnightClips.cs
  sed '/void DrawHalberdIdle(Player p, float t)/{n;s/{/{ if (p.Weapon.Id == WeaponId.Halberd \&\& !p.Downed \&\& HqHold(p)) return;/}' $R/Game/HalberdLook.cs > $S/HalberdLook.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ LkFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed '/void DrawHealerAura(Player p, float t)/{n;s/{/{ if (LightMockOn) return;/}' $R/Game/HealerAuraLook.cs > $S/HealerAuraLook.cs
  sed '/void DrawHealingAura(Player p, float t)/{n;s/{/{ if (LightMockOn) return;/}' $R/Game/HealingAuraLook.cs > $S/HealingAuraLook.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/if (StageClip(name)/if (HalClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q 'LkFx' $S/KatanaMoves.cs && grep -q HqSets $S/KnightMoves.cs && grep -q HqMove $S/KnightClips.cs && grep -q HqHold $S/HalberdLook.cs && grep -q LkFloor $S/MeleeLooks.cs && grep -q LkLift $S/LaunchLook.cs && grep -q LightMockOn $S/HealerAuraLook.cs && grep -q LightMockOn $S/HealingAuraLook.cs && grep -q HalClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/halmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/ShotGpu.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/KnightMoves.cs$\|/KnightClips.cs$\|/HalberdLook.cs$\|/MeleeLooks.cs$\|/LaunchLook.cs$\|/HealerAuraLook.cs$\|/HealingAuraLook.cs$') $S/K*.cs $S/HalberdLook.cs $S/MeleeLooks.cs $S/LaunchLook.cs $S/Heal*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=()
for s in "$@"; do rm -f "hb-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'HALCLIP="$1,'"$how"'" mono "$0" "hb-$1" 3 0.5 1 hud > /dev/null 2> "hb-$1.log"' halmock.exe
for s in "$@"; do names+=("hb-$s"); done
python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"

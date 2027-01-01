#!/bin/bash
# The Lightbringer's rework acted out in the 3D view (ShotLightMock.cs, Docs/LightbringerRework.md), several moves at once, as videos and sheets.
#   Tools/Preview/lightmock.sh <every>[,<from>,<to>] <move> ...   -> out/lk-<move>.mp4 (60 a second) and .png (a sheet)
# The third rework (ShotLbMock.cs) too: take, blades, blacksun, c-dawn ... (its Shows, Cuts and Moves).
# Moves: sparks daybreak bell (Fire) arise guardian flash path (Alt), today today-alt (the one in the game). Env: LKZOOM, LKLABEL=1 (the move's own time on the sheet), LKBUILD=0 (keep the last build),
# CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4). The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/lksrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$LKBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1LkFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/KmSet KmSetOf(Player p) => /&LkSets(p) ?? (/; /KmSet KmSetOf(Player p) =>/s/;\s*$/);/' $M/KnightMoves.cs > $S/KnightMoves.cs
  sed 's/case WeaponId.Lightbringer: KmPlay/case WeaponId.Lightbringer: if (!LkMove(ref o)) KmPlay/' $M/KnightClips.cs > $S/KnightClips.cs
  sed '/void DrawLightIdle(Player p, float t)/{n;s/{/{ if (p.Weapon.Id == WeaponId.Lightbringer \&\& !p.Downed \&\& LkHold(p)) return;/}' $R/Game/LightbringerLook.cs > $S/LightbringerLook.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ LkFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed '/void DrawHealerAura(Player p, float t)/{n;s/{/{ if (LightMockOn) return;/}' $R/Game/HealerAuraLook.cs > $S/HealerAuraLook.cs
  sed '/void DrawHealingAura(Player p, float t)/{n;s/{/{ if (LightMockOn) return;/}' $R/Game/HealingAuraLook.cs > $S/HealingAuraLook.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/if (StageClip(name)/if (LightClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q 'LkFx' $S/KatanaMoves.cs && grep -q LkSets $S/KnightMoves.cs && grep -q LkMove $S/KnightClips.cs && grep -q LkHold $S/LightbringerLook.cs && grep -q LkFloor $S/MeleeLooks.cs && grep -q LkLift $S/LaunchLook.cs && grep -q LightMockOn $S/HealerAuraLook.cs && grep -q LightMockOn $S/HealingAuraLook.cs && grep -q LightClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/lightmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/ShotGpu.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/KnightMoves.cs$\|/KnightClips.cs$\|/LightbringerLook.cs$\|/MeleeLooks.cs$\|/LaunchLook.cs$\|/HealerAuraLook.cs$\|/HealingAuraLook.cs$') $S/K*.cs $S/LightbringerLook.cs $S/MeleeLooks.cs $S/LaunchLook.cs $S/Heal*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=()
for s in "$@"; do rm -f "lk-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'LIGHTCLIP="$1,'"$how"'" mono "$0" "lk-$1" 3 0.5 3 hud > /dev/null 2> "lk-$1.log"' lightmock.exe
for s in "$@"; do names+=("lk-$s"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

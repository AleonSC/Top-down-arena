#!/bin/bash
# The Vowguard's rework acted out in the 3D view (ShotVowMock.cs, Docs/VowguardRework.md), several moves at once, as videos and sheets.
#   Tools/Preview/vowmock.sh <every>[,<from>,<to>] <move> ...   -> out/vg-<move>.mp4 (60 a second) and .png (a sheet)
# Moves: for the chain builder, one camera: mv-<VgMove> (the game's own move), c-<name> (ChainCuts in ShotVowMock.cs: the new moves and the stance switches).
# Or a whole mockup: plant vault cash rising flurry sunfall mirror halo rebound thorn seal oathbond intercede rampart; today today-alt (the one in the game).
# Env: LKZOOM, LKLABEL=1 (the move's own time on the sheet), LKBUILD=0 (keep the last build), CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/vgsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$LKBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1LkFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/KmSet KmSetOf(Player p) => /&VmSets(p) ?? (/; /KmSet KmSetOf(Player p) =>/s/;\s*$/);/' $M/KnightMoves.cs > $S/KnightMoves.cs
  sed 's/case WeaponId.Vowguard: KmVow/case WeaponId.Vowguard: if (!VmMove(ref o)) KmVow/' $M/KnightClips.cs > $S/KnightClips.cs
  sed '/void DrawVgIdle(Player p, float t)/{n;s/{/{ if (p.Weapon.Id == WeaponId.Vowguard \&\& !p.Downed \&\& VmHold(p)) return;/}' $R/Game/VowguardLook.cs > $S/VowguardLook.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ LkFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed '/void DrawHealerAura(Player p, float t)/{n;s/{/{ if (LightMockOn) return;/}' $R/Game/HealerAuraLook.cs > $S/HealerAuraLook.cs
  sed '/void DrawHealingAura(Player p, float t)/{n;s/{/{ if (LightMockOn) return;/}' $R/Game/HealingAuraLook.cs > $S/HealingAuraLook.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/if (StageClip(name)/if (VowClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q 'LkFx' $S/KatanaMoves.cs && grep -q VmSets $S/KnightMoves.cs && grep -q VmMove $S/KnightClips.cs && grep -q VmHold $S/VowguardLook.cs && grep -q LkFloor $S/MeleeLooks.cs && grep -q LkLift $S/LaunchLook.cs && grep -q LightMockOn $S/HealerAuraLook.cs && grep -q LightMockOn $S/HealingAuraLook.cs && grep -q VowClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/vowmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/ShotGpu.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/KnightMoves.cs$\|/KnightClips.cs$\|/VowguardLook.cs$\|/MeleeLooks.cs$\|/LaunchLook.cs$\|/HealerAuraLook.cs$\|/HealingAuraLook.cs$') $S/K*.cs $S/VowguardLook.cs $S/MeleeLooks.cs $S/LaunchLook.cs $S/Heal*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=()
for s in "$@"; do rm -f "vg-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'VOWCLIP="$1,'"$how"'" mono "$0" "vg-$1" 3 0.5 3 hud > /dev/null 2> "vg-$1.log"' vowmock.exe
for s in "$@"; do names+=("vg-$s"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

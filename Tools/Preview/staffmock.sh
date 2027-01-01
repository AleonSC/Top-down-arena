#!/bin/bash
# The Quarterstaff's rework acted out in the 3D view (ShotStaffMock.cs, Docs/QuarterstaffRework.md), several clips at once, as videos and sheets.
#   Tools/Preview/staffmock.sh <every>[,<from>,<to>] <clip> ...   -> out/qs-<clip>.mp4 (60 a second) and .png (a sheet)
# Clips: chain (the chain as proposed), a-search a-wisp a-gather a-stamp a-left a-throw (the Alts), today today-alt (the chain and Gathering Light in the game, played by the game); c-<move>: a move of the chain cut out for the chain builder; or a move by itself: sweep return halo slam cast lift onetwo trip kick | search wisp gather stamp left throw.
# Env: LKZOOM, LKLABEL=1 (the move's own time on the sheet), LKBUILD=0 (keep the last build), CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/qssrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$LKBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1LkFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/KmSet KmSetOf(Player p) => /&QsSets(p) ?? (/; /KmSet KmSetOf(Player p) =>/s/;\s*$/);/; s/(3f - to.z) /(3f - to.z - QsUp(v)) /; s/(to.z - 2f) /(to.z - 2f + QsUp(v)) /; /KmSample(p, b, set, KtAt(/{s/along \* (tip + slide)/along * (QsFootNow ? slide - tail - 10f : tip + slide)/; s/along \* Mathf.Max(/along * (QsFootNow ? slide - tail + set.Wide : Mathf.Max(/; s/)));$/))));/}' $M/KnightMoves.cs > $S/KnightMoves.cs
  sed 's/case WeaponId.Quarterstaff: KmStaff/case WeaponId.Quarterstaff: if (!QsMove(ref o)) KmStaff/' $M/KnightClips.cs > $S/KnightClips.cs
  sed '/void DrawQuarterstaff(Player p, float t)/{n;s/{/{ if (QsHold(p)) return;/}' $R/Game/QuarterstaffLook.cs > $S/QuarterstaffLook.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ LkFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed '/void DrawHealerAura(Player p, float t)/{n;s/{/{ if (LightMockOn) return;/}' $R/Game/HealerAuraLook.cs > $S/HealerAuraLook.cs
  sed '/void DrawHealingAura(Player p, float t)/{n;s/{/{ if (LightMockOn) return;/}' $R/Game/HealingAuraLook.cs > $S/HealingAuraLook.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/if (StageClip(name)/if (StaffClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q 'LkFx' $S/KatanaMoves.cs && grep -q QsSets $S/KnightMoves.cs && [ "$(grep -c QsUp $S/KnightMoves.cs)" = 2 ] && grep -q 'QsFootNow.*QsFootNow' $S/KnightMoves.cs && grep -q QsMove $S/KnightClips.cs && grep -q QsHold $S/QuarterstaffLook.cs && grep -q LkFloor $S/MeleeLooks.cs && grep -q LkLift $S/LaunchLook.cs && grep -q LightMockOn $S/HealerAuraLook.cs && grep -q LightMockOn $S/HealingAuraLook.cs && grep -q StaffClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/staffmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/ShotGpu.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/KnightMoves.cs$\|/KnightClips.cs$\|/QuarterstaffLook.cs$\|/MeleeLooks.cs$\|/LaunchLook.cs$\|/HealerAuraLook.cs$\|/HealingAuraLook.cs$') $S/K*.cs $S/QuarterstaffLook.cs $S/MeleeLooks.cs $S/LaunchLook.cs $S/Heal*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=()
for s in "$@"; do rm -f "qs-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'STAFFCLIP="$1,'"$how"'" mono "$0" "qs-$1" 3 0.5 3 hud > /dev/null 2> "qs-$1.log"' staffmock.exe
for s in "$@"; do names+=("qs-$s"); done
python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"

#!/bin/bash
# The Ofuda's rework acted out in the 3D view (ShotOfudaMock.cs, Docs/OfudaRework.md), several moves at once, as videos and sheets.
#   Tools/Preview/ofudamock.sh <every>[,<from>,<to>] <move> ...   -> out/om-<move>.mp4 (60 a second) and .png (a sheet)
# Moves: cling serpent rope (Fire) gate doll seal (Alt), today today-alt (what was built, played by the game on the same stages). Env: LKZOOM, LKLABEL=1 (the move's own time on the sheet), LKBUILD=0 (keep the last build),
# CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4). The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/omsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$LKBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1LkFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/^\( *\)int kind = 0;$/\1int kind = 0; var om = OmBody(p, b);/; s/^\( *\)var n = b\.K\.Now;$/\1if (om != null) { kind = 1; clip = om; at = now; b.Alt = false; }\n&/; s/float t = now - b\.At, back = /float t = OmClock(b, now - b.At), back = /' $M/NinjaMoves.cs > $S/NinjaMoves.cs
  sed 's/^\( *\)case WeaponId.Ofuda:.*$/&\n\1    if (OmHeld(t)) break;/' $M/HeldWeaponsBlender.cs > $S/HeldWeaponsBlender.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ LkFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed '/void DrawHealerAura(Player p, float t)/{n;s/{/{ if (LightMockOn) return;/}' $R/Game/HealerAuraLook.cs > $S/HealerAuraLook.cs
  sed '/void DrawHealingAura(Player p, float t)/{n;s/{/{ if (LightMockOn) return;/}' $R/Game/HealingAuraLook.cs > $S/HealingAuraLook.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/if (StageClip(name)/if (OfudaClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q LkFx $S/KatanaMoves.cs && grep -q 'om = OmBody' $S/NinjaMoves.cs && grep -q 'clip = om;' $S/NinjaMoves.cs && grep -q OmClock $S/NinjaMoves.cs && grep -q OmHeld $S/HeldWeaponsBlender.cs && grep -q LkFloor $S/MeleeLooks.cs && grep -q LkLift $S/LaunchLook.cs && grep -q LightMockOn $S/HealerAuraLook.cs && grep -q LightMockOn $S/HealingAuraLook.cs && grep -q OfudaClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/ofudamock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/NinjaMoves.cs$\|/HeldWeaponsBlender.cs$\|/MeleeLooks.cs$\|/LaunchLook.cs$\|/HealerAuraLook.cs$\|/HealingAuraLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do rm -f "om-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'OFUDACLIP="$1,'"$how"'" mono "$0" "om-$1" 3 0.5 3 hud > /dev/null 2> "om-$1.log"' ofudamock.exe
for s in "$@"; do names+=("om-$s"); done
python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"

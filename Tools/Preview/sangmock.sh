#!/bin/bash
# The Sanguine Orb rework's mockups (ShotSangMock.cs, Docs/SanguineOrbRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/sangmock.sh <every>[,<from>,<to>] [<look> ...]   -> out/sg-<look>.mp4 (60 a second) and .png (a sheet); no looks: all of them
# Looks: volley moons bats (Fire) drown roll maw strings (Alt), and today, today-alt (the weapon as it is, played by the game). Env: SANGLABEL=1 (the move's time on the sheet),
# SANGZOOM, SANGBODY=1 (the camera on the body), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Needs what gpu.py needs, and ffmpeg. The game's code has nothing of it: copies of a few files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/sgsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- today today-alt volley moons bats drown roll maw strings
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)DrawHelis(t);/\1DrawSangMock(); DrawHelis(t);/; s/^\( *\)DrawAirTrails();/\1if (sqLook == null) DrawAirTrails();/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/^\( *\)var clip = HmClipOf(b.Move);/\1SqPlay(p, b, now);\n&/; s/^\( *\)b.K.Stepped = true;/\1if (sqLook != null) v[KtUp] += SqLift(sqT) \/ u;\n&/' $R/Game/Views/Models/HemoMoves.cs > $S/HemoMoves.cs
  sed 's/^\( *\)case WeaponId.SanguineOrb:/&\n\1    if (!SqHeld()) { WpPut("BloodDrop", 6f, 0f, 0f, 0f, 0.01f); DrawBloodReserve(p, t); break; }/' $R/Game/Views/Models/HeldWeaponsBlender.cs > $S/HeldWeaponsBlender.cs
  sed '/void DrawHealerAura(Player p, float t)/{n;s/{/{ if (sqStage) return;/}' $R/Game/HealerAuraLook.cs > $S/HealerAuraLook.cs
  sed 's/if (StageClip(name)/if (SangClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q DrawSangMock $S/WorldRenderer.cs && grep -q SqPlay $S/HemoMoves.cs && grep -q SqLift $S/HemoMoves.cs && grep -q SqHeld $S/HeldWeaponsBlender.cs && grep -q sqStage $S/HealerAuraLook.cs && grep -q SangClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/sangmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/HemoMoves.cs$\|/HeldWeaponsBlender.cs$\|/HealerAuraLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head; exit 1; }
fi
cd out; names=(); for x in "$@"; do names+=("sg-$x"); rm -f "sg-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "SANGMOCK=@,$every mono sangmock.exe sg-@ 3 0.5 2 hud > sg-@.log 2>&1 || tail -3 sg-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

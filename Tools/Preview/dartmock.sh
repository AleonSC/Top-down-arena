#!/bin/bash
# The Transfusion Darts rework's mockups (ShotDartMock.cs, Docs/TransfusionDartsRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/dartmock.sh <every> [<look> ...]   -> out/dm-<look>.mp4 (60 a second) and .png (a sheet); no looks: all nine
# Looks: today today-alt (the game itself, as it is now: dartclip.sh shows it better) line thirst cross (Fire) draw bag maiden stream (Alt).
# Env: DMLABEL=1 (the time on the sheet), DMFROM, DMTO (s), DMZOOM, DMBODY=1 (the camera on the body), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Needs what gpu.py needs, and ffmpeg. The game's code has nothing of it: copies of a few files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/dmsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-1}"; shift; V=$R/Game/Views/Models
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- today today-alt line thirst cross draw bag maiden stream
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)DrawHelis(t);/\1TxFx(t); DrawHelis(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/^\( *\)float t = (now - b.At) \* b.Pace, over = 1f, into = 1f;/&\n\1TxPlay(p, b, ref clip, ref t, now);/; s/^\( *\)b.K.Stepped = true;/\1if (TxOn \&\& p.Weapon.Id == WeaponId.TransfusionDarts) b.Feet = 1f;\n&/' $V/HemoMoves.cs > $S/HemoMoves.cs
  sed '/case WeaponId.TransfusionDarts:$/{n;s/if (PwLone/if (TxOn) WpNothing(); else &/}' $V/HeldWeaponsBlender.cs > $S/HeldWeaponsBlender.cs
  sed '/void DrawDarts(float t)/,/return;/s/if (!Ef3D)/if (!Ef3D || TxOn)/' $V/DartMoves.cs > $S/DartMoves.cs
  sed 's/bool FormHides(Player p) => Ef3D && (/&TxGone(p) || /' $V/SculptedForms.cs > $S/SculptedForms.cs
  sed '/void DrawHealerAura(Player p, float t)/{n;s/{/{ if (TxOn) return;/}' $R/Game/HealerAuraLook.cs > $S/HealerAuraLook.cs
  sed '/void DrawHealingAura(Player p, float t)/{n;s/{/{ if (TxOn) return;/}' $R/Game/HealingAuraLook.cs > $S/HealingAuraLook.cs
  sed 's/if (StageClip(name)/if (DartClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in TxFx:WorldRenderer TxPlay:HemoMoves TxOn:HemoMoves TxOn:HeldWeaponsBlender TxOn:DartMoves TxGone:SculptedForms TxOn:HealerAuraLook TxOn:HealingAuraLook DartClip:ShotGpu; do grep -q "${h%:*}" "$S/${h#*:}.cs" || { echo "the game's code has moved: a hook found no place (${h#*:}.cs)"; exit 1; }; done
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/dartmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/\(WorldRenderer\|HemoMoves\|DartMoves\|HeldWeaponsBlender\|SculptedForms\|HealerAuraLook\|HealingAuraLook\).cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head; exit 1; }
fi
cd out; names=(); for x in "$@"; do names+=("dm-$x"); rm -f "dm-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "DARTMOCK=@,$every mono dartmock.exe dm-@ 3 0.5 2 hud > /dev/null 2> dm-@.log || tail -3 dm-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

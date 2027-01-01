#!/bin/bash
# The Hive Censer rework's mockups (ShotHiveMock.cs, Docs/HiveCenserRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/hivemock.sh <every> [<look> ...]   -> out/hv-<look>.mp4 (60 a second at every 1) and .png (a sheet)
# Env: HMFROM, HMTO (s), HMLABEL=1, HMZOOM, HMBODY=1 (the camera on the body), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
cd "$(dirname "$0")"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1
if [ -z "$NOBUILD" ]; then
  S=out/hivemock-src; rm -rf $S; mkdir -p $S
  sed 's/if (StageClip(name)/if (HiveClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  sed 's/void DrawHealerAura(Player p, float t)/void DrawHealerAura(Player p, float t) { }\n        void CzAuraWas(Player p, float t)/' $R/Game/HealerAuraLook.cs > $S/HealerAuraLook.cs  # (its ring hides the weapon's own)
  sed "s/case WeaponId.HiveCenser:  \/\/ round and round/case WeaponId.HiveCenser: if (CzOn) break;/; s/v\[k\] = Mathf.Lerp(v\[k\], held, on);/v[k] = Mathf.Lerp(v[k], CzOn \&\& k == KtBlade ? CzWrap(v[k], held) : held, on);/" $R/Game/Views/Models/SummonerMoves.cs > $S/SummonerMoves.cs
  for f in HiveCenserLook; do sed 's/void DrawHiveFloor(float t)/void DrawHiveFloor(float t) { if (CzOn) { CzTick(); CzFloor(t); } else CzFloorWas(t); }\n        void CzFloorWas(float t)/; s/void DrawHiveOver(float t)/void DrawHiveOver(float t) { if (CzOn) CzOver(t); else CzOverWas(t); }\n        void CzOverWas(float t)/; s/void DrawHiveGlow()/void DrawHiveGlow() { if (CzOn) CzSpecks(czT); else CzGlowWas(); }\n        void CzGlowWas()/; s/void DrawChitin(Player p, float t)/void DrawChitin(Player p, float t) { if (CzOn) CzChitin(p, t); else CzChitinWas(p, t); }\n        void CzChitinWas(Player p, float t)/; s/void DrawHiveCallFx(Effect fx)/void DrawHiveCallFx(Effect fx) { if (!CzOn) CzCallWas(fx); }\n        void CzCallWas(Effect fx)/' $R/Game/$f.cs > $S/$f.cs; done
  grep -q CzTick $S/HiveCenserLook.cs && grep -q CzOver $S/HiveCenserLook.cs && grep -q CzChitin $S/HiveCenserLook.cs && grep -q CzCallWas $S/HiveCenserLook.cs && grep -q 'CzOn) break' $S/SummonerMoves.cs && grep -q CzWrap $S/SummonerMoves.cs && grep -q CzAuraWas $S/HealerAuraLook.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/hivemock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/HealerAuraLook.cs$\|/SummonerMoves.cs$\|/HiveCenserLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head; exit 1; }
fi
cd out; names=(); for x in "$@"; do names+=("hv-$x"); rm -f "hv-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "HIVEMOCK=@,$every mono hivemock.exe hv-@ 3 0.5 2 hud > /dev/null 2> hv-@.log || tail -3 hv-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

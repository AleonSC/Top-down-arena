#!/bin/bash
# The Treant Rod's rework acted out in the 3D view (ShotTreantMock.cs, Docs/TreantRodRework.md), several moves at once, as videos and sheets.
#   Tools/Preview/treantmock.sh <every>[,<from>,<to>] <move> ...   -> out/tr-<move>.mp4 (60 a second) and .png (a sheet)
# Moves: lash sweep rise fork reel fist (Fire) uproot swing fruit (Alt), today today-alt (the ones in the game). Env: LKZOOM, LKLABEL=1 (the move's own time on the sheet),
# LKBUILD=0 (keep the last build), CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4). The game's code has nothing of it: copies of a few of its files are compiled here,
# changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/trsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$LKBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1LkFx(glow); TrFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/^\( *\)SmUnder(p, b, kit, t, v);$/&\n\1if (TrPose(p, v)) return;/; s/^\( *\)SmFidget(p, b, kit, now);/\1if (!TrOn) SmFidget(p, b, kit, now); else TrStep(p, b, now);/' $M/SummonerMoves.cs > $S/SummonerMoves.cs
  sed '/void DrawTreant(Minion m, float t, bool dazed)/{n;s/{/{ TrRoots();/}' $R/Game/RootLook.cs > $S/RootLook.cs
  sed '/bool BmTreant(Minion m, float t)/,/^        }/{s/^\( *\)float rattle = .*/\1TrArms(ref raise, ref slam, ref come);\n&/; s/^\( *\)float lean = .*/&\n\1lean += TrLean;/; s/^\( *\)var root = .*/&\n\1root = TrFoot(k, root);/; s/^\( *\)hand = Vector3.Lerp(.*/&\n\1hand = TrHand(s, hand);/}' $M/AbilityCreatures.cs > $S/AbilityCreatures.cs
  sed '/float MsMinionFace(Minion m, float t)/{n;s/{/{ if (TrOn \&\& m.Kind == MinionKind.Treant) return TrNow.Tree(LkT).Face;/}; s/^\( *\)MnCome(m, t, ref size, ref z);/&\n\1TrCome(m, ref size, ref z);/' $M/SculptedMinions.cs > $S/SculptedMinions.cs
  sed 's/if (p.Weapon.Id == WeaponId.TreantRod)/if (p.Weapon.Id == WeaponId.TreantRod \&\& !TrOn)/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ TrFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed '/void DrawHealerAura(Player p, float t)/{n;s/{/{ if (LightMockOn) return;/}' $R/Game/HealerAuraLook.cs > $S/HealerAuraLook.cs
  sed '/void DrawHealingAura(Player p, float t)/{n;s/{/{ if (LightMockOn) return;/}' $R/Game/HealingAuraLook.cs > $S/HealingAuraLook.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/if (StageClip(name)/if (TreantClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in KatanaMoves:TrFx SummonerMoves:TrPose SummonerMoves:TrStep RootLook:TrRoots AbilityCreatures:TrArms AbilityCreatures:TrLean AbilityCreatures:TrFoot AbilityCreatures:TrHand SculptedMinions:TrNow \
    SculptedMinions:TrCome WorldRenderer:TrOn MeleeLooks:TrFloor HealerAuraLook:LightMockOn HealingAuraLook:LightMockOn LaunchLook:LkLift ShotGpu:TreantClip; do
    grep -q "${h#*:}" "$S/${h%%:*}.cs" || { echo "the game's code has moved: no place for the hook $h"; exit 1; }
  done
  skip=$(cd $S; ls *.cs | grep -v ShotGpu | sed 's/.*/\/&$/' | paste -sd'|')
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/treantmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -vE "$skip") $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=()
for s in "$@"; do rm -f "tr-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -I{} sh -c 'TREANTCLIP="{},'"$how"'" mono treantmock.exe "tr-{}" 3 0.5 3 hud > /dev/null 2> "tr-{}.log"'
for s in "$@"; do names+=("tr-$s"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

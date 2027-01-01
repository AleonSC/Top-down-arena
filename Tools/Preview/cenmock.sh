#!/bin/bash
# The Censer's rework acted out in the 3D view (ShotCenMock.cs, Docs/CenserRework.md), several clips at once, as videos and sheets.
#   Tools/Preview/cenmock.sh <every>[,<from>,<to>] <clip> ...   -> out/cn-<clip>.mp4 (60 a second) and .png (a sheet)
# Clips: chain (the proposed chain), a-offering a-answer a-lifeline a-halo a-great (the Alts), game (the Censer as it's built, played by the game itself: the chain, then Lifeline to an ally, then one with nobody there); c-<move>: a move of the chain cut out for
# the chain builder; or a move by itself: sweep return rise bened toll wreath lash cross gather star wheel scatter.
# Env: LKZOOM, LKLABEL=1 (the move's own time on the sheet), LKBUILD=0 (keep the last build), CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The mockup's own acting isn't in the game's code: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/cnsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$LKBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1LkFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/KmSet KmSetOf(Player p) => /&CqSets(p) ?? (/; /KmSet KmSetOf(Player p) =>/s/;\s*$/);/; /void KmSample(Player p/{n;s/{/{ CqSample(p, b, ref tip, ref mid);/}; s/if (k.Weapon == WeaponId.Censer)/if (k.Weapon == WeaponId.Censer \&\& LkNow == null)/' $M/KnightMoves.cs > $S/KnightMoves.cs
  sed 's/case WeaponId.Censer: KmCenser/case WeaponId.Censer: if (!CqMove(ref o)) KmCenser/' $M/KnightClips.cs > $S/KnightClips.cs
  sed '/pvJoin = 0;  \/\/ (nothing drawn/{n;s/$/ CqChain(p);/}' $M/WeaponBlender.cs > $S/WeaponBlender.cs
  sed '/void DrawCenser(Player p, float t)/{n;s/{/{ if (!p.Downed \&\& CqHold(p)) return;/}' $R/Game/CenserLook.cs > $S/CenserLook.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ LkFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed '/void DrawHealerAura(Player p, float t)/{n;s/{/{ if (LightMockOn) return;/}' $R/Game/HealerAuraLook.cs > $S/HealerAuraLook.cs
  sed '/void DrawHealingAura(Player p, float t)/{n;s/{/{ if (LightMockOn) return;/}' $R/Game/HealingAuraLook.cs > $S/HealingAuraLook.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/if (StageClip(name)/if (CenClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in LkFx:KatanaMoves CqSets:KnightMoves CqSample:KnightMoves CqMove:KnightClips CqChain:WeaponBlender CqHold:CenserLook LkFloor:MeleeLooks LkLift:LaunchLook LightMockOn:HealerAuraLook LightMockOn:HealingAuraLook CenClip:ShotGpu; do
    grep -q "${h%:*}" "$S/${h#*:}.cs" || { echo "the game's code has moved: the hook ${h%:*} found no place in ${h#*:}.cs"; exit 1; }; done
  skip=$(ls $S/*.cs | xargs -n1 basename | grep -v ShotGpu | sed 's/^/\//; s/$/$/' | paste -sd'|')
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/cenmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/*.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -vE "$skip") > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=()
for s in "$@"; do rm -f "cn-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'CENCLIP="$1,'"$how"'" mono "$0" "cn-$1" 3 0.5 3 hud > /dev/null 2> "cn-$1.log"' cenmock.exe
for s in "$@"; do names+=("cn-$s"); done
python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"

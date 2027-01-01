#!/bin/bash
# The Censer's rework acted out in the 3D view (ShotCenMock.cs, Docs/CenserRework.md), several clips at once, as videos and sheets.
#   Tools/Preview/cenmock.sh <every>[,<from>,<to>] <clip> ...   -> out/cn-<clip>.mp4 (60 a second) and .png (a sheet)
# Clips: chain (the proposed chain), a-offering a-answer a-lifeline a-halo a-great (the Alts), today (the rite and Censer Cast, played by the game); c-<move>: a move of the chain cut out for
# the chain builder; or a move by itself: sweep return rise bened toll wreath lash cross gather star wheel scatter.
# Env: LKZOOM, LKLABEL=1 (the move's own time on the sheet), LKBUILD=0 (keep the last build), CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/cnsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$LKBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1LkFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/KmSet KmSetOf(Player p) => /&CnSets(p) ?? (/; /KmSet KmSetOf(Player p) =>/s/;\s*$/);/; /void KmSample(Player p/{n;s/{/{ CnSample(p, b, ref tip, ref mid);/}' $M/KnightMoves.cs > $S/KnightMoves.cs
  sed 's/case WeaponId.Censer: KmPlay/case WeaponId.Censer: if (!CnMove(ref o)) KmPlay/' $M/KnightClips.cs > $S/KnightClips.cs
  sed '/pvJoin = 0;  \/\/ (nothing drawn/{n;s/$/ CnChain(p);/}' $M/WeaponBlender.cs > $S/WeaponBlender.cs
  sed '/void DrawCenser(Player p, float t)/{n;s/{/{ if (!p.Downed \&\& CnHold(p)) return;/}' $R/Game/CenserLook.cs > $S/CenserLook.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ LkFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed '/void DrawHealerAura(Player p, float t)/{n;s/{/{ if (LightMockOn) return;/}' $R/Game/HealerAuraLook.cs > $S/HealerAuraLook.cs
  sed '/void DrawHealingAura(Player p, float t)/{n;s/{/{ if (LightMockOn) return;/}' $R/Game/HealingAuraLook.cs > $S/HealingAuraLook.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/if (StageClip(name)/if (CenClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in LkFx:KatanaMoves CnSets:KnightMoves CnSample:KnightMoves CnMove:KnightClips CnChain:WeaponBlender CnHold:CenserLook LkFloor:MeleeLooks LkLift:LaunchLook LightMockOn:HealerAuraLook LightMockOn:HealingAuraLook CenClip:ShotGpu; do
    grep -q "${h%:*}" "$S/${h#*:}.cs" || { echo "the game's code has moved: the hook ${h%:*} found no place in ${h#*:}.cs"; exit 1; }; done
  skip=$(ls $S/*.cs | xargs -n1 basename | grep -v ShotGpu | sed 's/^/\//; s/$/$/' | paste -sd'|')
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/cenmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/*.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -vE "$skip") > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=()
for s in "$@"; do rm -f "cn-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'CENCLIP="$1,'"$how"'" mono "$0" "cn-$1" 3 0.5 3 hud > /dev/null 2> "cn-$1.log"' cenmock.exe
for s in "$@"; do names+=("cn-$s"); done
python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"

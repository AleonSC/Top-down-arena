#!/bin/bash
# The Twin Tessen's moves and its rework's spares played in the 3D view (ShotTesMock.cs, Docs/TessenRework.md), several clips at once, as videos and sheets.
#   Tools/Preview/tesmock.sh <every> <name>=<move>[+<move>...][,<tail s>] ...   -> out/tt-<name>.mp4 (60 a second) and .png (a sheet)
# Moves (TesMocks in ShotTesMock.cs): the game's own t1-t5 (the Paper Crane) and dance (the Alt); mockups not picked: snap scoop storm wave moon, and the Alts cyclone swallows crane; wait:<s>.
# Env: TESZOOM (3), TESLOOK=<x>,<y> (where it looks, from the player), TESCAM=still, TESAIM (degrees; the game's own moves only), TESSAY=1 (the move and its time on it), TESBUILD=0 (keep the last build), TESONLY=1 (build and stop), CROP (1080x560),
# SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/ttsrc; mkdir -p $S; rm -f $S/NinjaMoves.cs; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 KNIGHT=1 NOHUD=1
if [ "$TESBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1TesFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/^\( *\)TtFans(p);/\1if (!TesGone(p)) TtFans(p);/' $M/WeaponBlender.cs > $S/WeaponBlender.cs
  sed '/void DrawTessenUnder(Player p, float t)/{n;s/{/{ TesLoose(p);/};/void DrawTessenPips(/{n;s/{/{ if (TesOn) return;/}' $R/Game/TwinTessenLook.cs > $S/TwinTessenLook.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ TesFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed '/void DrawHealerAura(Player p, float t)/{n;s/{/{ if (TesOn) return;/}' $R/Game/HealerAuraLook.cs > $S/HealerAuraLook.cs
  sed '/void DrawHealingAura(Player p, float t)/{n;s/{/{ if (TesOn) return;/}' $R/Game/HealingAuraLook.cs > $S/HealingAuraLook.cs
  sed 's/if (StageClip(name)/if (TesMockClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q TesFx $S/KatanaMoves.cs && grep -q TesGone $S/WeaponBlender.cs && grep -q TesLoose $S/TwinTessenLook.cs && grep -q TesOn $S/TwinTessenLook.cs && grep -q TesFloor $S/MeleeLooks.cs && grep -q TesOn $S/HealerAuraLook.cs && grep -q TesOn $S/HealingAuraLook.cs && grep -q TesMockClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/tesmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/**/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/WeaponBlender.cs$\|/TwinTessenLook.cs$\|/MeleeLooks.cs$\|/HealerAuraLook.cs$\|/HealingAuraLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
[ "$TESONLY" = 1 ] && exit 0; [ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do n="tt-${s%%=*}"; rm -f "$n"-[0-9]*.gpu; v="${s#*=}"; t="${v#*,}"; [ "$t" = "$v" ] && t=0; echo "$n ${v%%,*} $t"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'TESCLIP="$2,'"$how"',$3" mono "$0" "$1" 3 0.5 2 hud > /dev/null 2> "$1.log"' tesmock.exe
for s in "$@"; do names+=("tt-${s%%=*}"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

#!/bin/bash
# The Nodachi's rework acted out in the 3D view (ShotNodMock.cs, Docs/NodachiRework.md), several clips at once, as videos and sheets.
#   Tools/Preview/nodmock.sh <every> <name>=<move>[+<move>...][,<tail s>] ...   -> out/nd-<name>.mp4 (60 a second) and .png (a sheet)
# Moves (NodMocks in ShotNodMock.cs): today's t00-t04 (Arashi), t10-t14 (Mamori); new drag kesa gale split, flick flash; the switches ebb-in ebb-out root-in root-out iai-in iai-out
# plain-in plain-out; wait:<s>. Each goes on at the moment the next press would count; the last one plays out. Env: NODZOOM (3.3), NODSAY=1 (the move's name on it), NODBUILD=0 (keep the last
# build), CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/ndsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 KNIGHT=1 NOHUD=1
if [ "$NODBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1NodMockFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/step = step >= 8 ? 5 : Mathf.Min(step, 4);/step = step >= 8 ? NodMocks.On ? Mathf.Min(step - 3, 9) : 5 : Mathf.Min(step, 4);/' $M/NinjaMoves.cs > $S/NinjaMoves.cs
  sed 's/^\( *\)WpDraw(w, at, x, w.Px \/ mU);/\1NodMockSee(p, w, at, x); WpDraw(w, at, x, w.Px \/ mU);/' $M/WeaponBlender.cs > $S/WeaponBlender.cs
  sed '/void DrawNodTrail(/{n;s/{/{ if (NodMocks.On) return;/};/void DrawNodPips(/{n;s/{/{ if (NodMocks.On) return;/};/void DrawNodStepFx(Effect fx)/{n;s/{/{ if (NodMocks.On \&\& !(Mathf.RoundToInt(fx.Radius) % 100 == 3)) return;/}' $R/Game/NodachiLook.cs > $S/NodachiLook.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ NodMockFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed 's/if (StageClip(name)/if (NodMockClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q NodMockFx $S/KatanaMoves.cs && grep -q NodMocks $S/NinjaMoves.cs && grep -q NodMockSee $S/WeaponBlender.cs && [ "$(grep -c NodMocks $S/NodachiLook.cs)" = 3 ] && grep -q NodMockFloor $S/MeleeLooks.cs && grep -q NodMockClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/nodmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/NinjaMoves.cs$\|/WeaponBlender.cs$\|/NodachiLook.cs$\|/MeleeLooks.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do n="nd-${s%%=*}"; names+=("$n"); rm -f "$n"-[0-9]*.gpu; v="${s#*=}"; t="${v#*,}"; [ "$t" = "$v" ] && t=0; echo "$n ${v%%,*} $t"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'NODCLIP="$2,'"$how"',$3" mono "$0" "$1" 3 0.5 1 hud > /dev/null 2> "$1.log"' nodmock.exe
for s in "$@"; do names+=("nd-${s%%=*}"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

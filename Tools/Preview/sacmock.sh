#!/bin/bash
# Sacrificial Ritual's new look acted out in the 3D view (ShotSacMock.cs, Docs/SacrificialRitualRework.md), as videos and sheets.
#   Tools/Preview/sacmock.sh <every>[,<from>,<to>] <clip> ...   -> out/sm-<clip>.mp4 (at the real speed) and .png (a sheet)
# Clips: today (the look in the game), and fiend, the mockup that wasn't picked. Its model first: QUICK=1 Tools/Blender/.venv/bin/python Tools/Blender/rite_looks.py Tools/Preview/out/rite/Assets/Resources/Models
# Env: SACWEAPON=<WeaponId> (BloodBlast), SACFOLLOW (0.62 of the way after the spirit; 0: the body), SACFX=0 (visual effects off), SACZOOM (3), SACLABEL=1 (the time on the sheet), SMBUILD=0 (keep the last build), CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/smsrc; mkdir -p $S out/rite; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS="${CLIPFPS:-$((60 / ${how%%,*}))}"
if [ "$SMBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)b\.K\.At = now - 0\.45f - .*$/&\n\1RqPose(p, b, v);/' $M/HemoMoves.cs > $S/HemoMoves.cs
  sed 's/^\( *\)OaDraw(glow);/\1RqDraw(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ RqFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed 's/^\( *\)DrawHelis(t);/\1RqSolids(t); DrawHelis(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed '/void DrawSacrificeUnder(/{n;s/{/{ if (RqOn) return;/}; /void DrawSacSpirit(/{n;s/{/{ if (RqSpirit(p, t)) return;/}; /void DrawSacScytheFx(/{n;s/{/{ if (RqOn) return;/}' $R/Game/SacrificialRitualLook.cs > $S/SacrificialRitualLook.cs
  sed 's/bool CrpMade => /&!RqOn \&\& /' $M/CrimsonReaper.cs > $S/CrimsonReaper.cs
  sed 's/if (StageClip(name)/if (SacClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in RqPose:HemoMoves RqDraw:KatanaMoves RqFloor:MeleeLooks RqSolids:WorldRenderer RqSpirit:SacrificialRitualLook RqOn:CrimsonReaper SacClip:ShotGpu; do
    grep -q "${h%:*}" "$S/${h#*:}.cs" || { echo "the game's code has moved: the hook ${h%:*} found no place in ${h#*:}.cs"; exit 1; }; done
  skip=$(ls $S/*.cs | xargs -n1 basename | grep -v ShotGpu | sed 's/^/\//; s/$/$/' | paste -sd'|')
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/sacmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/*.cs $R/Core/**/*.cs $(ls $R/Game/**/*.cs | grep -vE "$skip") > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out/rite; names=()
for s in "$@"; do rm -f "sm-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'SACCLIP="$1,'"$how"'" mono "$0" "sm-$1" 3 0.5 1 hud > /dev/null 2> "sm-$1.log"' ../sacmock.exe
for s in "$@"; do names+=("sm-$s"); done
python3 ../../katana.py "${CROP:-1120x620}" "${names[@]}"; mv -f sm-*.mp4 sm-*.png .. 2> /dev/null

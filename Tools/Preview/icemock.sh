#!/bin/bash
# MOCKUP: the Tank Elementalist's Frost Nova as an ice armour (ShotIceMock.cs, Docs/FrostNovaRework.md), both looks at once, as videos and sheets.
#   Tools/Preview/icemock.sh <every>[,<from>,<to>] plate hide   -> out/ia-<look>.mp4 (at the real speed) and .png (a sheet)
# Their models first: cd Tools/Blender; QUICK=1 .venv/bin/python ice_armour_looks.py ../Preview/out/ice
# Env: IAZOOM (4.3), IALABEL=1 (the time since the cast on the sheet), IABUILD=0 (keep the last build), CROP (1080x600), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4). Needs what gpu.py needs, and ffmpeg.
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/iasrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS="${CLIPFPS:-$((60 / ${how%%,*}))}"
if [ "$IABUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)MtMachine(p, chest);/\1IaWear(p, hips, chest, head);\n&/; s/^\( *\)\(BmRobe(g.Skirt, .*;\)\(.*\)/\1{ \2 IaSkirt(p); }\3/; s/^\( *\)BmDraw(bmM.Part("arm", bmLv), stretch \/ thick, 0f);/\1IaArm(s);\n&/' $M/HeroBlender.cs > $S/HeroBlender.cs
  sed 's/^\( *\)OaDraw(glow);/\1IaFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/if (ArmCheck(name, frame)/if (IceMockClip(name, frame) || ArmCheck(name, frame)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in IaWear:HeroBlender IaSkirt:HeroBlender IaArm:HeroBlender IaFx:KatanaMoves IceMockClip:ShotGpu; do grep -q "${h%:*}" "$S/${h#*:}.cs" || { echo "the game's code has moved: the hook ${h%:*} found no place in ${h#*:}.cs"; exit 1; }; done
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/icemock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/*.cs $R/Core/**/*.cs $(ls $R/Game/**/*.cs | grep -v '/HeroBlender.cs$\|/KatanaMoves.cs$') > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do rm -f "ia-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -I{} sh -c 'IACLIP="{},'"$how"'" mono icemock.exe "ia-{}" 3 0.5 1 hud > /dev/null 2> "ia-{}.log"; tail -1 "ia-{}.log"'
for s in "$@"; do names+=("ia-$s"); done
python3 ../katana.py "${CROP:-1080x600}" "${names[@]}"

#!/bin/bash
# The Blood Ravager's rework in the 3D view (ShotRavagerMock.cs, Docs/BloodRavagerRework.md): the whole ultimate, played by the game's rules, several looks at once, as videos and sheets.
#   Tools/Preview/ravagermock.sh <every>[,<from>,<to>] <look> ...   -> out/rm-<look>.mp4 (at the real speed) and .png (a sheet)
# Looks: today (the one in the game: the Blood Widow, which was picked) and the mockups widow and scythes. The scythes' model first: `python Tools/Blender/ravager_looks.py Tools/Preview/out/ravager` (the Python of Tools/Blender/build.sh's .venv).
# Env: RMZOOM (2.75), RMSTILL=1 (he stays put), RMLABEL=1 (the time since the cast on the sheet), RMBUILD=0 (keep the last build), CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (3).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/rmsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS="${CLIPFPS:-$((60 / ${how%%,*}))}"
if [ "$RMBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed '/void DrawRavagerUnder(/{n;s/{/{ if (RmUnder(p, t)) return;/}; /void DrawRavagerOver(/{n;s/{/{ if (RmLook != null) return;/}; /void DrawRavagerStains(/{n;s/{/{ if (RmFloor(t)) return;/}; /void DrawRavagerDrops(/{n;s/{/{ if (RmLook != null) return;/}' $R/Game/BloodRavagerLook.cs > $S/BloodRavagerLook.cs
  sed 's/bool RwOn => /&RmLook == null \&\& /' $R/Game/BloodWidowLook.cs > $S/BloodWidowLook.cs  # (the game's own, off while a mockup plays)
  sed 's/^\( *\)b\.K\.Stepped = true;/\1RmPose(p, b, v);\n&/' $M/HemoMoves.cs > $S/HemoMoves.cs
  sed 's/^\( *\)OaDraw(glow);/\1RmDraw(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/+ CfAloft(p)/+ CfAloft(p) + RmAloft(p)/' $R/Game/LeapSlamLook.cs > $S/LeapSlamLook.cs
  sed 's/if (!SacSpiritShown(p) \&\& /if (!RmRides(p) \&\& !SacSpiritShown(p) \&\& /' $R/Game/WorldPlayers.cs > $S/WorldPlayers.cs  # (his ring on the floor: under the spider)
  sed 's/float LiftOf(Enemy e) => /&RmHop(e, out float rh) ? rh : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/if (StageClip(name)/if (RavMockClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in RmUnder:BloodRavagerLook RmFloor:BloodRavagerLook RmPose:HemoMoves RmDraw:KatanaMoves RmAloft:LeapSlamLook RmLook:BloodWidowLook RmHop:LaunchLook RmRides:WorldPlayers RavMockClip:ShotGpu; do
    grep -q "${h%:*}" "$S/${h#*:}.cs" || { echo "the game's code has moved: the hook ${h%:*} found no place in ${h#*:}.cs"; exit 1; }; done
  skip=$(ls $S/*.cs | xargs -n1 basename | grep -v ShotGpu | sed 's/^/\//; s/$/$/' | paste -sd'|')
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/ravagermock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/*.cs $R/Core/**/*.cs $(ls $R/Game/**/*.cs | grep -vE "$skip") > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=()
for s in "$@"; do rm -f "rm-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-3}" -I{} sh -c 'RMCLIP="{},'"$how"'" mono ravagermock.exe "rm-{}" 3 0.5 1 hud > /dev/null 2> "rm-{}.log"; tail -1 "rm-{}.log"'
for s in "$@"; do names+=("rm-$s"); done
python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"

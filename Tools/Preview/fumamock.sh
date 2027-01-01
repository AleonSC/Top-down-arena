#!/bin/bash
# The Fuma Shuriken's two-stance rework acted out in the 3D view (ShotFumaMock.cs, Docs/FumaRework.md), several clips at once, as videos and sheets.
#   Tools/Preview/fumamock.sh <every>[,<from>,<to>] <clip> ...   -> out/fu-<clip>.mp4 (60 a second) and .png (a sheet)
# Clips: show (the Throw chain, the change, the Orbit chain, the change back), throw, orbit, sw-reel, sw-ride, a-pull (a normal Alt); c-<move>: a move of a chain cut out for the chain builder;
# or a move by itself: wind rip split grind pin carve | lash back wheel cyclone draw stone | reel fling ride flip.
# Env: LKZOOM, LKLABEL=1 (the move's own time on the sheet), LKBUILD=0 (keep the last build), CROP (1200x640), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The picked moves are in the game now (Core/FumaMotion.cs); this keeps the rest to look at: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/fusrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$LKBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1LkFx(glow); FuWake(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/^\( *\)\/\/ the pose$/\1FuBody(p, b, now);/' $M/NinjaMoves.cs > $S/NinjaMoves.cs
  sed 's/if (!FumaInHand(p, w, at))/if (!FuSee(p, w, at) \&\& !FumaInHand(p, w, at))/' $M/WeaponBlender.cs > $S/WeaponBlender.cs
  sed '/void DrawFumaWorld(float t)/{n;s/{/{ if (FuOn) { FuWorld(); return; }/}' $R/Game/FumaLook.cs > $S/FumaLook.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ LkFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/if (!p.Downed .. !KtHas(p))/if (!FuOn \&\& !p.Downed \&\& !KtHas(p))/' $R/Game/AirTrailLooks.cs > $S/AirTrailLooks.cs
  sed 's/if (StageClip(name)/if (FumaClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q FuWake $S/KatanaMoves.cs && grep -q FuBody $S/NinjaMoves.cs && grep -q FuSee $S/WeaponBlender.cs && grep -q FuWorld $S/FumaLook.cs && grep -q LkFloor $S/MeleeLooks.cs && grep -q LkLift $S/LaunchLook.cs && grep -q FuOn $S/AirTrailLooks.cs && grep -q FumaClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/fumamock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/NinjaMoves.cs$\|/WeaponBlender.cs$\|/FumaLook.cs$\|/MeleeLooks.cs$\|/LaunchLook.cs$\|/AirTrailLooks.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do rm -f "fu-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'FUMACLIP="$1,'"$how"'" mono "$0" "fu-$1" 3 0.5 1 hud > /dev/null 2> "fu-$1.log"' fumamock.exe
for s in "$@"; do names+=("fu-$s"); done
python3 ../katana.py "${CROP:-1200x640}" "${names[@]}"

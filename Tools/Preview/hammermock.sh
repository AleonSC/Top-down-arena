#!/bin/bash
# The Warhammer's rework acted out in the 3D view (ShotHammerMock.cs, Docs/WarhammerRework.md), several moves at once, as videos and sheets.
#   Tools/Preview/hammermock.sh <every>[,<from>,<to>] <move> ...   -> out/hm-<move>.mp4 (60 a second) and .png (a sheet)
# Moves: nail tremor wreck (Fire) batter quarry peg fly (Alt). Env: HMZOOM, HMLABEL=1 (the move's own time on the sheet), HMBUILD=0 (keep the last build), CROP (1080x560),
# SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4). The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/hmsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$HMBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1HkFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/static KmSet KmSetOf(Player p) => /&HkSets(p) ?? (/; /static KmSet KmSetOf/s/;\s*$/);/' $M/KnightMoves.cs > $S/KnightMoves.cs
  sed 's/case WeaponId.Warhammer: KmHammer/case WeaponId.Warhammer: if (!HkMove(ref o)) KmHammer/' $M/KnightClips.cs > $S/KnightClips.cs
  sed '/void DrawHammerIdle(Player p, float t)/{n;s/{/{ if (p.Weapon.Id == WeaponId.Warhammer \&\& !p.Downed \&\& HkHold(p)) return;/}; /void DrawHammerFloor()/{n;s/{/{ HkFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed 's/float LiftOf(Enemy e) => /&HkLift(e, out float hk) ? hk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/^\( *\)grWaves.RemoveAll(w => w.Age >= life);/&\n\1HkRipples(life);/' $R/Game/GroundRippleLook.cs > $S/GroundRippleLook.cs
  sed 's/if (StageClip(name)/if (HammerClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q 'HkFx' $S/KatanaMoves.cs && grep -q HkSets $S/KnightMoves.cs && grep -q HkMove $S/KnightClips.cs && grep -q HkHold $S/MeleeLooks.cs && grep -q HkFloor $S/MeleeLooks.cs && grep -q HkLift $S/LaunchLook.cs && grep -q HkRipples $S/GroundRippleLook.cs && grep -q HammerClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/hammermock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/ShotGpu.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/KnightMoves.cs$\|/KnightClips.cs$\|/MeleeLooks.cs$\|/LaunchLook.cs$\|/GroundRippleLook.cs$') $S/K*.cs $S/MeleeLooks.cs $S/LaunchLook.cs $S/GroundRippleLook.cs > $S/log 2>&1 || { grep error $S/log | head -20; exit 1; }
fi
cd out; names=()
for s in "$@"; do rm -f "hm-$s"-[0-9]*.gpu; names+=("hm-$s"); echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'HAMMERCLIP="$1,'"$how"'" mono "$0" "hm-$1" 3 0.5 1 hud > /dev/null 2> "hm-$1.log"' hammermock.exe
for s in "$@"; do names+=("hm-$s"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

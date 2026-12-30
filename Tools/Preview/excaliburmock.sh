#!/bin/bash
# Excalibur's rework acted out in the 3D view (ShotExcaliburMock.cs, Docs/ExcaliburRework.md), several moves at once, as videos and sheets.
#   Tools/Preview/excaliburmock.sh <every>[,<from>,<to>] <move> ...   -> out/ex-<move>.mp4 (60 a second) and .png (a sheet)
# Moves: stone lake (the draw) grow surf heavy (Fire) table give seal (the end), today today-end (the one in the game). Env: EXZOOM, EXLABEL=1 (the move's own time on the sheet), EXBUILD=0 (keep the last build), CROP (1080x560),
# SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4). The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/exsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$EXBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1XkFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/static KmSet KmSetOf(Player p) => /&XkSets(p) ?? (/; /static KmSet KmSetOf/s/;\s*$/);/; s/KmSample(p, b, set, KtAt(/XkSword(KtAt(v, p.Disp, p.Aim, u, to), KtAt(v, p.Disp, p.Aim, u, to + along * (tip + slide))); &/; s/if (moved \&\& end < 90f/if (!XkPierce \&\& moved \&\& end < 90f/; s/tail = Mathf.Max(tail, -at);/if (w.G.Name != "blade") &/' $M/KnightMoves.cs > $S/KnightMoves.cs
  sed 's/case WeaponId.Warhammer: KmHammer/case WeaponId.Warhammer: if (!XkMove(ref o)) KmHammer/' $M/KnightClips.cs > $S/KnightClips.cs
  sed '/void DrawHammerIdle(Player p, float t)/{n;s/{/{ if (p.Weapon.Id == WeaponId.Warhammer \&\& !p.Downed \&\& XkHold(p)) return;/}; /void DrawHammerFloor()/{n;s/{/{ XkFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed 's/float LiftOf(Enemy e) => /&XkLift(e, out float hk) ? hk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/^\( *\)grWaves.RemoveAll(w => w.Age >= life);/&\n\1XkRipples(life);/' $R/Game/GroundRippleLook.cs > $S/GroundRippleLook.cs
  sed 's/if (StageClip(name)/if (ExcalClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q 'XkFx' $S/KatanaMoves.cs && grep -q XkSets $S/KnightMoves.cs && grep -q XkMove $S/KnightClips.cs && grep -q XkHold $S/MeleeLooks.cs && grep -q XkFloor $S/MeleeLooks.cs && grep -q XkLift $S/LaunchLook.cs && grep -q XkRipples $S/GroundRippleLook.cs && grep -q ExcalClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/excaliburmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/ShotGpu.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/KnightMoves.cs$\|/KnightClips.cs$\|/MeleeLooks.cs$\|/LaunchLook.cs$\|/GroundRippleLook.cs$') $S/K*.cs $S/MeleeLooks.cs $S/LaunchLook.cs $S/GroundRippleLook.cs > $S/log 2>&1 || { grep error $S/log | head -20; exit 1; }
fi
cd out; names=()
for s in "$@"; do rm -f "ex-$s"-[0-9]*.gpu; names+=("ex-$s"); echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'EXCALCLIP="$1,'"$how"'" mono "$0" "ex-$1" 3 0.5 1 hud > /dev/null 2> "ex-$1.log"' excaliburmock.exe
for s in "$@"; do names+=("ex-$s"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

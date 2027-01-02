#!/bin/bash
# The Soldier's nine Calling weapons, reworks acted out in the 3D view (ShotCallMock.cs the stage, ShotCallMoves/Tank/Healer/Dps.cs the moves, Docs/CallingWeaponsRework.md), as videos and sheets:
#   Tools/Preview/callmock.sh <every> <weapon>-<look> ...   -> out/cw-<id>.mp4 (60 a second at every 1) and .png (a sheet)
# Weapons: siege slug flak defib nano tether spike pod mini. Looks: today (the game itself), a, b. No ids: all of them. Env: CWZOOM, CWCLOSE=1 (the camera stays on it), CWFROM, CWTO (s), CWLABEL=1 (the move's own time on the sheet), NOBUILD=1, CROP (1060x590), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first. Needs what gpu.py needs, and ffmpeg.
cd "$(dirname "$0")"; shopt -s globstar; S=out/cwsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- {siege,slug,flak,defib,nano,tether,spike,pod,mini}-{today,a,b}
if [ -z "$NOBUILD" ]; then
  M=$R/Game/Views/Models
  sed 's/KtBody KtPose(Player p) => /&XwOn(p) ? XwK(p) : /; s/^\( *\)OaDraw(glow);/\1XwFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/^\( *\)bool ammo = id == WeaponId.OutOfAmmo;/\1if (XwOn(p)) return XwSoldier(p, r, t, col);\n&/' $M/Soldier3D.cs > $S/Soldier3D.cs
  sed 's/if (p.Weapon.Id != WeaponId.Scattergun || p.ScatShells/if (XwOn(p) || p.Weapon.Id != WeaponId.Scattergun || p.ScatShells/' $R/Game/TankAltLook.cs > $S/TankAltLook.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ XwFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed 's/if (StageClip(name)/if (CallClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in KatanaMoves:XwK KatanaMoves:XwFx Soldier3D:XwSoldier TankAltLook:XwOn MeleeLooks:XwFloor ShotGpu:CallClip; do grep -q "${h#*:}" "$S/${h%%:*}.cs" || { echo "the game's code has moved: no place for the hook $h"; exit 1; }; done
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/callmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/**/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/Soldier3D.cs$\|/TankAltLook.cs$\|/MeleeLooks.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=(); for x in "$@"; do names+=("cw-$x"); rm -f "cw-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "CALLMOCK=@,$every mono callmock.exe cw-@ 3 0.5 3 hud > /dev/null 2> cw-@.log || tail -3 cw-@.log"
CLIPFPS="${CLIPFPS:-$((60 / every))}" python3 ../katana.py "${CROP:-1060x590}" "${names[@]}"

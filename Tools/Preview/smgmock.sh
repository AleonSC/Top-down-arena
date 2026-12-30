#!/bin/bash
# The Burst SMG rework's mockups (ShotSmgMock.cs, Docs/BurstSmgRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/smgmock.sh <every> [<look> ...]   -> out/sm-<look>.mp4 (60 a second) and .png (a sheet); no looks: all nine
# Looks: now (as it is) stitch boil round (Fire) flip slide dog swat dump (Alt). Env: SMGLABEL=1 (the time on the sheet), SMGZOOM, SMGBODY=1 (the camera on the body), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Needs what gpu.py needs, and ffmpeg. The game's code has nothing of it: copies of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/smsrc; mkdir -p $S; R=../../Assets/Scripts; V=$R/Game/Views/Models; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- now stitch boil round flip slide dog swat dump
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)DrawHelis(t);/\1DrawSmgMock(t); DrawHelis(t);/; s/^\( *\)DrawHealerAura(p, t);/\1{ }/; s/^\( *\)DrawHealingAura(p, t);/\1{ }/; s/if (p.Weapon.Id == WeaponId.BurstSmg)/if (p.Weapon.Id == WeaponId.BurstSmg \&\& zsLook == "now")/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/: ScClipOf(p, out when)/: ZsClipOf(p, out when)/; s/^\( *\)ScStand(p, scClip);/\1ZsStand(p, scClip);/; s/aimed = ScPose(p, clip, when)/aimed = ZsPose(p, clip, when)/' $V/SoldierPose3D.cs > $S/SoldierPose3D.cs
  sed 's/M3W(G(24f, 0f, 2.6f))/M3W(id == WeaponId.BurstSmg ? G(19f, 0f, 2.2f) : G(24f, 0f, 2.6f))/; s/ScHeld(p, lh \* SdK)/ZsHeld(p, lh * SdK)/' $V/Soldier3D.cs > $S/Soldier3D.cs
  sed 's/GnPut("BurstSmg"); GnPut("SmgBarrels".*$/ZsGun(t);/' $V/GunsBlender.cs > $S/GunsBlender.cs
  sed 's/if (StageClip(name)/if (SmgClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for x in WorldRenderer:DrawSmgMock SoldierPose3D:ZsClipOf SoldierPose3D:ZsStand SoldierPose3D:ZsPose Soldier3D:19f,.0f,.2.2f Soldier3D:ZsHeld GunsBlender:ZsGun ShotGpu:SmgClip; do grep -q "${x#*:}" $S/${x%:*}.cs || { echo "the game's code has moved: no place for $x"; exit 1; }; done
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/smgmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/SoldierPose3D.cs$\|/Soldier3D.cs$\|/GunsBlender.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head; exit 1; }
fi
cd out; names=(); for x in "$@"; do names+=("sm-$x"); rm -f "sm-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "SMGMOCK=@,$every mono smgmock.exe sm-@ 3 0.5 2 hud > /dev/null 2> sm-@.log || tail -3 sm-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

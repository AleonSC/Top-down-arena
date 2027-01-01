#!/bin/bash
# The Acupuncture Needles rework's mockups (ShotNeedleMock.cs, Docs/NeedlesRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/needlemock.sh <every> [<look> ...]   -> out/nm-<look>.mp4 (60 a second) and .png (a sheet); no looks: all ten
# Looks: today today-alt (the game itself, as it is now: needleclip.sh shows it better) pin stitch moxa (Fire) gates doll cup vein shadow (Alt). Env: NMLABEL=1 (the time on the sheet), NMZOOM, NMBODY=1 (the camera on the body), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Needs what gpu.py needs, and ffmpeg. The game's code has nothing of it: copies of a few files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/nmsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- today today-alt pin stitch moxa gates doll cup vein shadow
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)DrawHelis(t);/\1AnFx(t); DrawHelis(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/^\( *\)float act = 1f - NjActed(/\1AnPlay(p, b, now);\n&/' $R/Game/Views/Models/NinjaMoves.cs > $S/NinjaMoves.cs
  sed '/void DrawHealerAura(Player p, float t)/{n;s/{/{ if (AnOn) return;/}' $R/Game/HealerAuraLook.cs > $S/HealerAuraLook.cs
  sed '/void DrawHealingAura(Player p, float t)/{n;s/{/{ if (AnOn) return;/}' $R/Game/HealingAuraLook.cs > $S/HealingAuraLook.cs
  sed 's/if (StageClip(name)/if (NeedleClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q AnFx $S/WorldRenderer.cs && grep -q AnPlay $S/NinjaMoves.cs && grep -q AnOn $S/HealerAuraLook.cs && grep -q AnOn $S/HealingAuraLook.cs && grep -q NeedleClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/needlemock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/NinjaMoves.cs$\|/HealerAuraLook.cs$\|/HealingAuraLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head; exit 1; }
fi
cd out; names=(); for x in "$@"; do names+=("nm-$x"); rm -f "nm-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "NEEDLEMOCK=@,$every mono needlemock.exe nm-@ 3 0.5 2 hud > /dev/null 2> nm-@.log || tail -3 nm-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

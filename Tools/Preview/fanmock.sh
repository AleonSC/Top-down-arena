#!/bin/bash
# The Spirit Fan rework's mockups (ShotFanMock.cs, Docs/SpiritFanRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/fanmock.sh <every>[,<from>,<to>] [<look> ...]   -> out/fn-<look>.mp4 (60 a second) and .png (a sheet); no looks: all of them
# Looks: updraft weasel flock (Fire) great screen glide crane (Alt), and today, today-alt (the weapon as it is, played by the game). Env: FANLABEL=1 (the move's time on the sheet),
# FANZOOM, FANBODY=1 (the camera on the body), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Needs what gpu.py needs, and ffmpeg. The game's code has nothing of it: copies of a few files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/fnsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1; [ $# = 0 ] && set -- today today-alt updraft weasel flock great screen glide crane
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)DrawHelis(t);/\1DrawFanMock(); DrawHelis(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/^\( *\)var n = b.K.Now;/\1if (FnPlay(b, now)) kind = 0;\n&/' $R/Game/Views/Models/NinjaMoves.cs > $S/NinjaMoves.cs
  sed '/void DrawHealerAura(Player p, float t)/{n;s/{/{ if (fnStage) return;/}' $R/Game/HealerAuraLook.cs > $S/HealerAuraLook.cs
  sed 's/if (StageClip(name)/if (FanClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q DrawFanMock $S/WorldRenderer.cs && grep -q FnPlay $S/NinjaMoves.cs && grep -q fnStage $S/HealerAuraLook.cs && grep -q FanClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/fanmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/NinjaMoves.cs$\|/HealerAuraLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head; exit 1; }
fi
cd out; names=(); for x in "$@"; do names+=("fn-$x"); rm -f "fn-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "FANMOCK=@,$every mono fanmock.exe fn-@ 3 0.5 2 hud > fn-@.log 2>&1 || tail -3 fn-@.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

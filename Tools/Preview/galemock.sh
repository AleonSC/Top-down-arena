#!/bin/bash
# Gale Wall's rework mockups (ShotGaleMock.cs) in the 3D view, played through the real ability and drawn with the game's shaders:
#   Tools/Preview/galemock.sh <every> [<look> ...]   -> out/gm-<look>.mp4 (60 a second over <every>) and .png (a sheet); no looks: all
# Looks: now (the game's: Slipstream, picked Dec 30) twisters slipstream eye wings. Env: GMAT=<s>,<s>,... (only those moments), GMLABEL=1 (time and charge on the sheet), GMAIM (degrees), GMZOOM, GMAHEAD,
# <every> 0: only build it. GMTAG (added to the names), GMFROM, GMTO, GALECAP=1 (mastered), REDUCED=1, GMFEEL=1 (the blast's shake, in the .log), NOBUILD=1, CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# Needs what gpu.py needs, and ffmpeg. The game's code has nothing of it: a copy of GaleWallLook.cs is compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/gmsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-1}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS=$((60 / (every > 0 ? every : 1))); [ $# = 0 ] && set -- now twisters slipstream eye wings
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)if (p.GaleT <= 0f)$/\1if (GmWall(p, t) || p.GaleT <= 0f)/; s/^\( *\)float f = Mathf.Clamp01(fx.T \/ Mathf.Max(0.01f, fx.Dur)), ease/\1if (GmCatch(fx)) return; &/; s/^\( *\)float T = fx.T;/\1if (GmBlast(fx)) return; float T = fx.T;/' $R/Game/GaleWallLook.cs > $S/GaleWallLook.cs
  sed 's/if (StageClip(name)/if (GaleClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  grep -q GmWall $S/GaleWallLook.cs && grep -q GmCatch $S/GaleWallLook.cs && grep -q GmBlast $S/GaleWallLook.cs && grep -q GaleClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/galemock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/GaleWallLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -20; exit 1; }
fi
[ "$every" = 0 ] && exit 0
cd out; names=(); for x in "$@"; do names+=("gm-$x$GMTAG"); rm -f "gm-$x$GMTAG"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c "GALEMOCK=@,$every mono galemock.exe gm-@$GMTAG 3 0.5 1 hud > /dev/null 2> gm-@$GMTAG.log || tail -3 gm-@$GMTAG.log"
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"

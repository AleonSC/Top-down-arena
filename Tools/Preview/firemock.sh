#!/bin/bash
# Flame Wall in the 3D view, cast at enemies who walk and shoot (ShotFireMock.cs; Docs/FlameWallRework.md), as videos and sheets.
#   Tools/Preview/firemock.sh <every>[,<from>,<to>] <clip> ...   -> out/fw-<clip>.mp4 (at the real speed) and .png (a sheet)
# Clips: wall (the game's own), serpent (a mockup that wasn't picked). The serpent's model first: `python Tools/Blender/flamewall_looks.py Tools/Preview/out/fire` (the Python of Tools/Blender/build.sh's .venv).
# Env: FWZOOM, FWAIM (rad), FWCAM (px along the aim), FWLABEL=1 (s since the cast on the sheet), FWBUILD=0 (keep the last build), CROP (1120x640), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of two of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/fwsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS="${CLIPFPS:-$((60 / ${how%%,*}))}"
if [ "$FWBUILD" != 0 ]; then
  sed 's/^\( *\)DrawFlameRing(z, t);/\1if (!FwDraw(z, t)) DrawFlameRing(z, t);/' $R/Game/WorldEnemies.cs > $S/WorldEnemies.cs
  sed 's/^\( *\)if (z.Kind == ZoneKind.FlameWall)$/\1if (FwLight(z, t)) continue;\n&/' $R/Game/LightingLook.cs > $S/LightingLook.cs
  sed 's/if (ArmCheck(name, frame)/if (FireWallClip(name, frame) || ArmCheck(name, frame)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in WorldEnemies:FwDraw LightingLook:FwLight ShotGpu:FireWallClip; do f="${h%%:*}"; grep -q "${h#*:}" "$S/$f.cs" || { echo "the game's code has moved: no place for the hook $h"; exit 1; }; done
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/firemock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/**/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldEnemies.cs$\|/LightingLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=(); for s in "$@"; do rm -f "fw-$s"-[0-9]*.gpu; names+=("fw-$s"); done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I{} sh -c 'FWCLIP="{},'"$how"'" mono firemock.exe "fw-{}" 3 0.5 1 hud > /dev/null 2> "fw-{}.log"'
python3 ../katana.py "${CROP:-1120x640}" "${names[@]}"

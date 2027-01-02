#!/bin/bash
# The Flamethrower's new looks acted out in the 3D view (ShotFlameMock.cs, Docs/FlamethrowerRework.md), as videos and sheets.
#   Tools/Preview/flamemock.sh <every>[,<from>,<to>] <look>:<clip> ...   -> out/fm-<look>-<clip>.mp4 (at the real speed) and .png (a sheet)
# Looks: drake (the Forge Drake), sun (the Sunspiral), today (the game's); with -water or -gale, its variants': the Water Gun, the Gale Gun (drake-water:show). Clips: show (all of it, 8 s), stream, ball, tap, hold (close on what it holds).
# Their models first: QUICK=1 Tools/Blender/.venv/bin/python Tools/Blender/flame_looks.py Tools/Preview/out/fm/Assets/Resources/Models
# Env: FLZOOM, FLLABEL=1 (the time on the sheet), FMBUILD=0 (keep the last build), CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/fmsrc; mkdir -p $S out/fm; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS="${CLIPFPS:-$((60 / ${how%%,*}))}"
if [ "$FMBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)case WeaponId\.\(Flamethrower\|WaterGun\|GaleGun\):$/&\n\1    if (FmHeld(p, t)) break;/' $M/HeldWeaponsBlender.cs > $S/HeldWeaponsBlender.cs
  sed 's/^\( *\)WpDraw(drawn, at, x, drawn\.Px \/ mU);/\1{ WpDraw(drawn, at, x, drawn.Px \/ mU); FmSee(w, at, x, drawn.Px \/ mU); }/; s/^\( *\)WpBeside(at, z, WpReachOf(g) \* px);/\1if (!FmApart) WpBeside(at, z, WpReachOf(g) * px);/' $M/WeaponBlender.cs > $S/WeaponBlender.cs
  sed 's/CmPlay(b, CmMove\.GunKick);/CmPlay(b, CmMove.GunKick, 0f, FmSwap(b));/' $M/SpellMoves.cs > $S/SpellMoves.cs
  sed '/void DrawFlameStreams(/{n;s/{/{ if (FmDraw(t)) return;/}; /void DrawFlameStreamGlow(/{n;s/{/{ if (FmGlow()) return;/}; /void DrawFtWave(/{n;s/{/{ if (FmOn) return;/}' $R/Game/FlameStreamLook.cs > $S/FlameStreamLook.cs
  sed 's/^\( *\)foreach (var p in game\.Props\.Values)  \/\/ a chest/\1FmLights(t);\n&/' $R/Game/LightingLook.cs > $S/LightingLook.cs
  sed 's/PvShotAt(b\.Pos, b\.Radius, Teammate/PvShotAt(b.Pos, FmOn \&\& Game.IsFtWave(b.Kind) ? 8f : b.Radius, Teammate/' $R/Game/Views/Projection/Projection.cs > $S/Projection.cs  # (no great round shadow under a gust)
  sed 's/if (ArmCheck(name, frame)/if (FlameClip(name, frame) || ArmCheck(name, frame)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in FmHeld:HeldWeaponsBlender FmSee:WeaponBlender FmApart:WeaponBlender FmSwap:SpellMoves FmDraw:FlameStreamLook FmGlow:FlameStreamLook 'FmOn:FlameStreamLook' FmLights:LightingLook FmOn:Projection FlameClip:ShotGpu; do
    grep -q "${h%:*}" "$S/${h#*:}.cs" || { echo "the game's code has moved: the hook ${h%:*} found no place in ${h#*:}.cs"; exit 1; }; done
  skip=$(ls $S/*.cs | xargs -n1 basename | grep -v ShotGpu | sed 's/^/\//; s/$/$/' | paste -sd'|')
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/flamemock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/*.cs $R/Core/**/*.cs $(ls $R/Game/**/*.cs | grep -vE "$skip") > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out/fm; names=()
for s in "$@"; do n="fm-${s//:/-}"; names+=("$n"); rm -f "$n"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -I{} sh -c 'n="fm-$(echo {} | tr : -)"; FLCLIP="{},'"$how"'" mono ../flamemock.exe "$n" 3 0.5 1 hud > /dev/null 2> "$n.log"'
for s in "$@"; do names+=("fm-${s//:/-}"); done
python3 ../../katana.py "${CROP:-1120x620}" "${names[@]}"; mv -f fm-*.mp4 fm-*.png .. 2> /dev/null; true

#!/bin/bash
# The Blood Golem's two reworks as mockups (ShotGolemMock.cs, Docs/BloodGolemRework.md) in the 3D view, through the game's shaders:
#   Tools/Preview/golemmock.sh <every> [giant] [brute]   -> out/gm-<id>.mp4 (at the real speed) and .png (a sheet)
# Env: GMLABEL=1 (the move's own time on the sheet), GMFROM, GMTO (s), GMZOOM, NOBUILD=1, CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1. Needs what gpu.py needs, and ffmpeg.
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first. The models: Tools/Blender/golem_mock.py.
cd "$(dirname "$0")"; shopt -s globstar; S=out/gmsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-1}"; shift; export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS="${CLIPFPS:-$((60 / every))}"; [ $# = 0 ] && set -- giant brute
if [ -z "$NOBUILD" ]; then
  sed 's/^\( *\)OaDraw(glow);/\1GqFx(glow); OaDraw(glow);/' $R/Game/Views/Models/KatanaMoves.cs > $S/KatanaMoves.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ GqFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed '/void DrawBloodGolem(Player p/{n;s/{/{ if (GqLive) { GqBody(p, alpha); return; }/}' $R/Game/BloodGolemLook.cs > $S/BloodGolemLook.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/^\( *\)DrawHelis(t);/\1GqSolids(); DrawHelis(t);/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/if (StageClip(name)/if (GolemMockClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  sed 's/^\( *\)RoleGlow(p.Disp, r, role);/\1if (!GqLive) RoleGlow(p.Disp, r, role);/; s/if (!SacSpiritShown(p))  /if (!GqLive \&\& !SacSpiritShown(p))  /' $R/Game/WorldPlayers.cs > $S/WorldPlayers.cs
  for h in WorldPlayers:GqLive KatanaMoves:GqFx MeleeLooks:GqFloor BloodGolemLook:GqBody LaunchLook:LkLift WorldRenderer:GqSolids ShotGpu:GolemMockClip; do grep -q "${h#*:}" "$S/${h%%:*}.cs" || { echo "the game's code has moved: no place for the hook $h"; exit 1; }; done
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/golemmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/**/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/MeleeLooks.cs$\|/BloodGolemLook.cs$\|/LaunchLook.cs$\|/WorldRenderer.cs$\|/WorldPlayers.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=(); for x in "$@"; do names+=("gm-$x"); rm -f "gm-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P 2 -I@ sh -c "GOLEMMOCK=@,$every mono golemmock.exe gm-@ 3 0.5 1 hud > /dev/null 2> gm-@.log || tail -3 gm-@.log"
[ -n "$NODRAW" ] || python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"

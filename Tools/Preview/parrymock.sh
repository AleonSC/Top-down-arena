#!/bin/bash
# MOCKUPS of a new look for the parry shield in the 3D view (ShotParryMock.cs), as looping videos, through the real parry and the game's shaders:
#   Tools/Preview/parrymock.sh <look> ...   -> out/pm-<look>.mp4 (60 a second)
# Looks: now (the game's) hex fan buckler deflect; one for each class (ShotParryClass.cs): soldier elementalist summoner knight ninja hemomancer engineer arcanist. Env: EVERY (1), FROM and TO (frames), SHEET=<columns> (a sheet of the frames instead, out/pm-<look>.png, SHEETK its scale), CROP (900x560), PMWHO=<WeaponId>, PMAIM=<deg>, PMZOOM, PMFRAMES=<n>,<n>,... (only those), PMTAG (added to the name), JOBS (4), NOBUILD=1.
# Needs what gpu.py needs, and ffmpeg (HANDOFF.md, section 3).
here="$(cd "$(dirname "$0")" && pwd)"; export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1
cd "$here"; shopt -s globstar; S=out/pmsrc; mkdir -p $S; R=../../Assets/Scripts
if [ -z "$NOBUILD" ]; then
  sed 's/if (p.ParryActive && Game.InMaelstrom(p))/if (PkShield(p, t)) { }\n            else if (p.ParryActive \&\& Game.InMaelstrom(p))/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/(fx, f, t) => DrawShatterFx(fx, f);/(fx, f, t) => { if (pkLook == null) DrawShatterFx(fx, f); };/; s/(fx, f, t) => DrawPerfectParryFx(fx);/(fx, f, t) => { if (pkLook == null) DrawPerfectParryFx(fx); };/' $R/Game/WorldEffects.cs > $S/WorldEffects.cs
  sed 's/^\( *\)b.Clock = now;/\1b.Clock = now;\n\1if (PkBody(p, b, now)) return b;/' $R/Game/Views/Models/SharedCasts.cs > $S/SharedCasts.cs
  # (a burst sent back: the first shot's light only, the others a spark of it)
  sed 's/|| fx.T > 0.3f)/|| fx.T > 0.3f || pkLook != null \&\& fx.Color.A < 0.9f)/' $R/Game/ParryLook.cs > $S/ParryLook.cs
  sed 's/AddLight(fx.Pos, 170f, 0.5f \* k2, ParryLight);/if (pkLook == null || fx.Color.A > 0.9f) AddLight(fx.Pos, 170f, 0.5f * k2, ParryLight);/' $R/Game/LightingLook.cs > $S/LightingLook.cs
  sed 's/^\( *\)SmShown(p, b, kit, t, b.K.Now);/&\n\1PcSummonerBody(p, b.K.Now);/' $R/Game/Views/Models/SummonerMoves.cs > $S/SummonerMoves.cs
  sed 's/^\( *\)b.Cast = cast ?? b.Cast;/&\n\1PcSoldierBody(p, b);/' $R/Game/Views/Models/SoldierPose3D.cs > $S/SoldierPose3D.cs
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/parrymock.exe Stubs.cs Shot*.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/WorldEffects.cs$\|/SharedCasts.cs$\|/ParryLook.cs$\|/LightingLook.cs$\|/SummonerMoves.cs$\|/SoldierPose3D.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -20; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd $S; T="$PMTAG"; names=()
for x in "$@"; do names+=("pm$T-$x"); rm -f "pm$T-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | T="$T" xargs -P "${JOBS:-4}" -I{} sh -c 'PARRYMOCK="{},'"${EVERY:-1}${FROM:+,$FROM,$TO}"'" mono ../parrymock.exe "pm$T-{}" 3 0.5 1 hud > /dev/null 2> "pm$T-{}.log"'
[ -n "$SHEET" ] && export ONLYSHEET=1 || export SHEET=0
python3 ../../katana.py "${CROP:-900x560}" "${names[@]}" && for n in "${names[@]}"; do [ -n "$ONLYSHEET" ] && mv $n.png .. || mv $n.mp4 ..; done

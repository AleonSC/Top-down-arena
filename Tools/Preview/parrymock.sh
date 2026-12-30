#!/bin/bash
# MOCKUPS of a new look for the parry shield in the 3D view (ShotParryMock.cs), as looping videos, through the real parry and the game's shaders:
#   Tools/Preview/parrymock.sh <look> ...   -> out/pm-<look>.mp4 (60 a second)
# Looks: hex fan buckler deflect (mockups); soldier elementalist summoner knight ninja hemomancer engineer arcanist (the game's own for that class, ParryShields.cs); tatami ink blades seals warfan (options for the Ninja, ShotParryNinja.cs). Env: EVERY (1), FROM and TO (frames), SHEET=<columns> (a sheet of the frames instead, out/pm-<look>.png, SHEETK its scale), CROP (900x560), PMWHO=<WeaponId>, PMAIM=<deg>, PMZOOM, PMFRAMES=<n>,<n>,... (only those), PMTAG (added to the name), JOBS (4), NOBUILD=1.
# Needs what gpu.py needs, and ffmpeg (HANDOFF.md, section 3).
here="$(cd "$(dirname "$0")" && pwd)"; export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1
cd "$here"; shopt -s globstar; S=out/pmsrc; mkdir -p $S; R=../../Assets/Scripts
if [ -z "$NOBUILD" ]; then rm -f $S/*.cs
  sed 's/if (p.ParryActive && Game.InMaelstrom(p))/if (PkShield(p, t)) { }\n            else if (p.ParryActive \&\& Game.InMaelstrom(p))/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/if (!CshBroke(fx)) DrawShatterFx/if (pkLook == null \&\& !CshBroke(fx)) DrawShatterFx/; s/(fx, f, t) => DrawPerfectParryFx(fx);/(fx, f, t) => { if (pkLook == null) DrawPerfectParryFx(fx); };/' $R/Game/WorldEffects.cs > $S/WorldEffects.cs
  sed 's/^\( *\)b.Clock = now;/\1b.Clock = now;\n\1if (PkBody(p, b, now)) return b;/' $R/Game/Views/Models/SharedCasts.cs > $S/SharedCasts.cs
  # (the Ninja's options stand in the game's own class shields)
  sed 's/=> In3D \&\& fxOn \&\& p != null \&\& game != null \&\& p.Kit != Kit.Ninja/=> In3D \&\& fxOn \&\& p != null \&\& game != null \&\& pkLook == null \&\& (p.Kit != Kit.Ninja || pnLook != null)/; s/^\( *\)default: s.Spark = CshRune;/\1case Kit.Ninja: s.Spark = PnSpark(); PnShield(s); break;\n&/; s/^\( *\)default: return new CshPose/\1case Kit.Ninja: return new CshPose { X = 15f, Y = -1f, Z = 23f, Twist = 40f, Lean = 7f, Crouch = 9f };\n&/' $R/Game/ParryShields.cs > $S/ParryShields.cs
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/parrymock.exe Stubs.cs Shot*.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/WorldRenderer.cs$\|/WorldEffects.cs$\|/SharedCasts.cs$\|/ParryShields.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -20; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd $S; T="$PMTAG"; names=()
for x in "$@"; do names+=("pm$T-$x"); rm -f "pm$T-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | T="$T" xargs -P "${JOBS:-4}" -I{} sh -c 'PARRYMOCK="{},'"${EVERY:-1}${FROM:+,$FROM,$TO}"'" mono ../parrymock.exe "pm$T-{}" 3 0.5 1 hud > /dev/null 2> "pm$T-{}.log"'
[ -n "$SHEET" ] && export ONLYSHEET=1 || export SHEET=0
python3 ../../katana.py "${CROP:-900x560}" "${names[@]}" && for n in "${names[@]}"; do [ -n "$ONLYSHEET" ] && mv $n.png .. || mv $n.mp4 ..; done

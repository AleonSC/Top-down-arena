#!/bin/bash
# Flood's other new look, Groundswell (ShotFloodMock.cs, Docs/FloodRework.md), and the game's own, Wellspring, cast in the real game at a crowd all round (ShotCast.cs) in the 3D view, as videos and sheets.
#   Tools/Preview/floodmock.sh <every> [swell] [today]   -> out/fl-<look>.mp4 (at the real speed) and .png (a sheet); <look>-close: the cast near by
# Env: CASTTO, CASTZOOM, CASTAROUND (enemies, 12), REDUCED=1 (ShotCast.cs), NOBUILD=1, CROP (1120x640), SHEET (columns), SHEETK, ONLYSHEET=1, SS=1 (a draft), JOBS (4).
# The game's code has nothing of it: copies of three of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/flsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-2}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CASTFREE=1 CASTAROUND="${CASTAROUND:-12}" CASTFOE="${CASTFOE:-Rioter}" CASTWEAPON="${CASTWEAPON:-WindClash}" CASTEVERY="$every" CLIPFPS="${CLIPFPS:-$((60 / every))}"; [ $# = 0 ] && set -- swell today
if [ -z "$NOBUILD" ]; then
  sed 's/static float FloodReach(Zone z) => /&FmOn ? FmReach(z) : /; /void CastFlood(/{n;s/{/{ if (FmOn) { FmCast(p, cap, pw); return; }/}; /void TickFlood(Zone z)/{n;s/{/{ if (FmOn) FmTick(z);/}; /void FloodSurge(Zone z)/{n;s/{/{ if (FmOn) return;/}' $R/Core/Abilities/Elementalist/Flood.cs > $S/Flood.cs
  sed '/void DrawFlood(Zone z, float t)/{n;s/{/{ if (Game.FmOn) { FmPool(z, t); return; }/}' $R/Game/FloodLook.cs > $S/FloodLook.cs
  sed 's/CmCasts.TryGetValue((AbilityId)Mathf.RoundToInt(call.Pos2.Y), out var spell))/&\n                if (Game.FmOn) CmPlay(b, new KtClip(CmBoth(FmSwellCast)), spell.El, CmMove.None, call.T, true); else/' $R/Game/Views/Models/SpellMoves.cs > $S/SpellMoves.cs
  for h in Flood:FmReach Flood:FmCast Flood:FmTick 'Flood:if (FmOn) return' FloodLook:FmPool SpellMoves:FmSwellCast; do
    f="${h%%:*}"; grep -q "${h#*:}" "$S/$f.cs" || { echo "the game's code has moved: no place for the hook $h"; exit 1; }
  done
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/floodmock.exe Stubs.cs Shot*.cs $(ls $R/Core/**/*.cs | grep -v '/Elementalist/Flood.cs$') $(ls $R/Game/**/*.cs | grep -v '/FloodLook.cs$\|/SpellMoves.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=(); for x in "$@"; do names+=("fl-$x"); rm -f "fl-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c 'case @ in *-close) z=4.4 to=1.9;; *) z=2.45 to=8.3;; esac; FLOODLOOK=@ CASTCLIP=a:Flood CASTZOOM=${CASTZOOM:-$z} CASTTO=${CASTTO:-$to} mono floodmock.exe fl-@ 3 0.1 1 hud > /dev/null 2> fl-@.log; tail -3 fl-@.log'
[ -n "$LABEL" ] || for n in "${names[@]}"; do sed -i 's/.*//' "$n.steps"; done
python3 ../katana.py "${CROP:-1120x640}" "${names[@]}"

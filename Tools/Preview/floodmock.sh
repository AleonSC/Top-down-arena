#!/bin/bash
# Flood's new looks (ShotFloodMock.cs, Docs/FloodRework.md) cast in the real game at a crowd all round (ShotCast.cs) in the 3D view, as videos and sheets.
#   Tools/Preview/floodmock.sh <every> [swell] [spring] [today]   -> out/fl-<look>.mp4 (at the real speed) and .png (a sheet); <look>-close: the cast near by
# Env: CASTTO, CASTZOOM, CASTAROUND (enemies, 12), REDUCED=1 (ShotCast.cs), NOBUILD=1, CROP (1120x640), SHEET (columns), SHEETK, ONLYSHEET=1, SS=1 (a draft), JOBS (4).
# The game's code has nothing of them: copies of four of its files are compiled here, changed to ask the mockup first (and the Blood Blast's blood, whose solids it borrows, turned to water).
cd "$(dirname "$0")"; shopt -s globstar; S=out/flsrc; mkdir -p $S; R=../../Assets/Scripts; every="${1:-2}"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CASTFREE=1 CASTAROUND="${CASTAROUND:-12}" CASTFOE="${CASTFOE:-Rioter}" CASTWEAPON="${CASTWEAPON:-WindClash}" CASTEVERY="$every" CLIPFPS="${CLIPFPS:-$((60 / every))}"; [ $# = 0 ] && set -- swell spring today
if [ -z "$NOBUILD" ]; then
  sed 's/, FloodDrain = 0.8f;/; public static float FloodDrain => FmOn ? 1.2f : 0.8f;/; /static float FloodReach(Zone z)/{n;s/{/{ if (FmOn) return FmReach(z);/}; /void CastFlood(/{n;s/{/{ if (FmOn) { FmCast(p, cap, pw); return; }/}; /void TickFlood(Zone z)/{n;s/{/{ if (FmOn) FmTick(z);/}' $R/Core/Abilities/Elementalist/Flood.cs > $S/Flood.cs
  sed '/void DrawFlood(Zone z, float t)/{n;s/{/{ if (Game.FmOn) { FmPool(z, t); return; }/}' $R/Game/FloodLook.cs > $S/FloodLook.cs
  sed 's/CmCasts.TryGetValue((AbilityId)Mathf.RoundToInt(call.Pos2.Y), out var spell))/&\n                if (Game.FmOn) CmPlay(b, new KtClip(CmBoth(Game.FmSwell ? FmSwellCast : FmSpringCast)), spell.El, CmMove.None, call.T, true); else/' $R/Game/Views/Models/SpellMoves.cs > $S/SpellMoves.cs
  sed 's/VbDeep = new Rgba([^)]*)/VbDeep = new Rgba(0.01f, 0.12f, 0.21f)/; s/VbMid = new Rgba([^)]*)/VbMid = new Rgba(0.2f, 0.68f, 0.84f)/; s/VbHot = new Rgba([^)]*)/VbHot = new Rgba(0.38f, 0.86f, 0.96f)/; s/VbPale = new Rgba([^)]*)/VbPale = new Rgba(0.93f, 1f, 1f)/; s/VbFloorC = new Rgba([^)]*)/VbFloorC = new Rgba(0.02f, 0.17f, 0.27f)/; s/VbGlowC = new Rgba([^)]*)/VbGlowC = new Rgba(0.25f, 0.75f, 1f)/' $R/Game/BloodBlastForge.cs > $S/BloodBlastForge.cs
  for h in Flood:FmReach Flood:FmCast Flood:FmTick 'Flood:FloodDrain => FmOn' FloodLook:FmPool SpellMoves:FmSwellCast 'BloodBlastForge:0.84f' 'BloodBlastForge:0.27f'; do
    f="${h%%:*}"; grep -q "${h#*:}" "$S/$f.cs" || { echo "the game's code has moved: no place for the hook $h"; exit 1; }
  done
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/floodmock.exe Stubs.cs Shot*.cs $(ls $R/Core/**/*.cs | grep -v '/Elementalist/Flood.cs$') $(ls $R/Game/**/*.cs | grep -v '/FloodLook.cs$\|/SpellMoves.cs$\|/BloodBlastForge.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=(); for x in "$@"; do names+=("fl-$x"); rm -f "fl-$x"-[0-9]*.gpu; done
printf '%s\n' "$@" | xargs -P "${JOBS:-4}" -I@ sh -c 'case @ in *-close) z=4.4 to=1.9;; *) z=2.45 to=8.3;; esac; FLOODLOOK=@ CASTCLIP=a:Flood CASTZOOM=${CASTZOOM:-$z} CASTTO=${CASTTO:-$to} mono floodmock.exe fl-@ 3 0.1 1 hud > /dev/null 2> fl-@.log; tail -3 fl-@.log'
[ -n "$LABEL" ] || for n in "${names[@]}"; do sed -i 's/.*//' "$n.steps"; done
python3 ../katana.py "${CROP:-1120x640}" "${names[@]}"

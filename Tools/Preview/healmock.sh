#!/bin/bash
# The Healer Soldier's four abilities reworked, acted out in the 3D view (ShotHealMock.cs, Docs/HealerSoldierRework.md), several at once, as videos and sheets.
#   Tools/Preview/healmock.sh <every>[,<from>,<to>] <id> ...   -> out/hq-<id>.mp4 (at the real speed) and .png (a sheet)
# Ids: Mend Pulse: paddles vitals wraps; Adrenaline Shot: needle highfive redline; Deployable Medkit: crab pills volley; Decoy Dummy: tubeman swell surprise. The second round: boosters heartbeat mainline (Adrenaline Shot), popup siren wobbler (Decoy Dummy).
# The abilities found as cards (ShotCard*.cs, Docs/CardAbilityRework.md): livewire doors redhot sidearms quake thunderclap pinwheel pocketstar suitcase gundog taser cuffs sting swarm moon pair fists haul encore curtain ribcage grip javelins strikes maw belly blacksun nightcloak.
# Env: HQZOOM, HQLABEL=1 (the move's own time on the sheet), HQBUILD=0 (keep the last build), CROP (1080x600), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4). Needs what gpu.py needs, and ffmpeg.
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/hqsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1 CLIPFPS="${CLIPFPS:-$((60 / ${how%%,*}))}"
if [ "$HQBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/KtBody KtPose(Player p) => /&HqIs(p) ? HqK(p) : /; s/^\( *\)OaDraw(glow);/\1LkFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/^\( *\)bool ammo = id == WeaponId.OutOfAmmo;/\1if (HqIs(p)) return HqSoldier(p, r, t, col);\n&/' $M/Soldier3D.cs > $S/Soldier3D.cs
  sed 's/^\( *\)DrawHelis(t);/\1HqSolids(); DrawHelis(t);/; s/DrawRevolverPips(game.Me, t);/{ if (HqNow == null) DrawRevolverPips(game.Me, t); }/' $R/Game/WorldRenderer.cs > $S/WorldRenderer.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed '/void DrawHealerAura(Player p, float t)/{n;s/{/{ if (HqNow != null) return;/}' $R/Game/HealerAuraLook.cs > $S/HealerAuraLook.cs
  sed '/void DrawHealingAura(Player p, float t)/{n;s/{/{ if (HqNow != null) return;/}' $R/Game/HealingAuraLook.cs > $S/HealingAuraLook.cs
  sed 's/if (StageClip(name)/if (HealClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  sed 's/^\( *\)RoleGlow(p.Disp, r, role);/\1if (HqNow == null) RoleGlow(p.Disp, r, role);/' $R/Game/WorldPlayers.cs > $S/WorldPlayers.cs
  grep -q HqK $S/KatanaMoves.cs && grep -q LkFx $S/KatanaMoves.cs && grep -q HqSoldier $S/Soldier3D.cs && grep -q HqSolids $S/WorldRenderer.cs && grep -q LkLift $S/LaunchLook.cs && grep -q HqNow $S/HealerAuraLook.cs && grep -q HqNow $S/HealingAuraLook.cs && grep -q HqNow $S/WorldPlayers.cs && grep -q HealClip $S/ShotGpu.cs || { echo "the game's code has moved: a hook found no place"; exit 1; }
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/healmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/**/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/Soldier3D.cs$\|/WorldRenderer.cs$\|/LaunchLook.cs$\|/WorldPlayers.cs$\|/HealerAuraLook.cs$\|/HealingAuraLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -20; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do rm -f "hq-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'HEALMOCK="$1,'"$how"'" mono "$0" "hq-$1" 3 0.5 3 hud > /dev/null 2> "hq-$1.log"' healmock.exe
for s in "$@"; do names+=("hq-$s"); done
python3 ../katana.py "${CROP:-1080x600}" "${names[@]}"

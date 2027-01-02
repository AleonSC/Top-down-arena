#!/bin/bash
# Usage: Tools/Blender/build.sh <model>   (basic, warden, colossus, devourer, duelist, eclipse, herald, lich, queen, reapers, singularity, hive, cult, infall, court, quarry, larder, squall, zombies)
#        Tools/Blender/build.sh wardenmoves                (the Warden's animations and his coat's cloth: WardenMoves.bytes, 20 s; BLEND=<file.blend> saves the scene too)
#        Tools/Blender/build.sh queenmoves                 (the Hive Queen's animations and her egg sac's soft body: QueenMoves.bytes, 50 s)
#        Tools/Blender/build.sh reapermoves                (the Twin Reapers' animations, their robes' cloth: ReaperMoves.bytes, 1 minute)
#        Tools/Blender/build.sh singularitymoves           (the Singularity's animations, its disc's cloth: SingularityMoves.bytes, 10 s)
#        Tools/Blender/build.sh colossusmoves              (the Colossus's animations, the rubble it throws up as rigid bodies: ColossusMoves.bytes, 10 s)
#        Tools/Blender/build.sh duelistmoves               (the Duelist's animations, his cape's and coat tails' cloth: DuelistMoves.bytes, 40 s)
#        Tools/Blender/build.sh lichmoves                  (the Lich's animations, his robe's, mantle's and the Wraith's shroud's cloth: LichMoves.bytes, 1 minute)
#        Tools/Blender/build.sh heraldmoves                (the Storm Herald's animations, his robe's and cape's cloth in the wind: HeraldMoves.bytes, 1 minute)
#        Tools/Blender/build.sh devourermoves              (the Devourer's animations, its flesh as a soft body, the floor it breaks: DevourerMoves.bytes, 1 minute)
#        Tools/Blender/build.sh eclipsemoves               (the Eclipse's animations, its flames' cloth: EclipseMoves.bytes, 1 minute)
#        Tools/Blender/build.sh hive [Worker Soldier ...]   (the Hive faction and the Queen's HiveDrone, HiveDroneGold, HiveBomber, HiveEgg: those, or all twelve)
#        Tools/Blender/build.sh cult [Wisp Acolyte ...]     (the Twin Reapers' cult: those, or all eight)
#        Tools/Blender/build.sh penumbral [Ember Nova ...] (the Eclipse's faction, the Penumbral Court: those, or all eight)
#        Tools/Blender/build.sh infall [Debris Lens ...]   (the Singularity's faction: those, or all nine)
#        Tools/Blender/build.sh heroes [Knight Ninja ...]  (the players' figures, a file a class: those, or all eight)
#        Tools/Blender/build.sh weapons [Knight Ninja ...] (what each class holds: those, or all eight)
#        Tools/Blender/build.sh court [Fencer Parrier ...] (the Duelist's faction, the Masked Court: those, or all eight)
#        Tools/Blender/build.sh quarry [Rubble Stomper ...]  (the Colossus's faction: those, or all eight)
#        Tools/Blender/build.sh larder [Gnawling Butcher ...] (the Devourer's faction: those, or all nine)
#        Tools/Blender/build.sh squall [DustDevil ...]     (the Storm Herald's faction: those, or all eight)
#        Tools/Blender/build.sh basic [Grunt Sniper ...]   (the basic faction: those, or all eight)
#        Tools/Blender/build.sh zombies [Shambler Runner ...]   (the Lich's horde: those, or all eight)
#        Tools/Blender/build.sh beasts|herd|wilds [Wolf ...]  (what the abilities call in, those or all of them: the Summoner's beasts; the great ones; the Hydra, the Phoenix, the small)
#        Tools/Blender/build.sh stones|relics|engines|spirits [<Model> ...]  (the same: stone and blood; the Knight's works; the Soldier's and Engineer's kit; the Ninja's and the dead)
#        Tools/Blender/build.sh rite                       (Sacrificial Ritual's spirit, the Crimson Reaper: RiteReaper.bytes, its candles and thorns)
#        Tools/Blender/build.sh rescue_hound               (the robot dog of Rescue Hounds: RescueHound.bytes)
#        Tools/Blender/build.sh ice_armor                  (Ice Armor's ice, worn on the body: IceArmor.bytes)
#        Tools/Blender/build.sh thunderrod                 (Lightning Rod's copper rod: ThunderRod.bytes)
#        Tools/Blender/build.sh creatures|bots|familiars [<Model> ...]  (what weapons, Callings and cards call in: the Demon, the Wyvern, the Treant; the robots and the Bone Colossus; the orbs, blades and spirits)
#        Tools/Blender/build.sh traps [SpikePlate ...]     (the room traps: the spike plate, the slow field, the set laser)
#        Tools/Blender/build.sh cellblock                  (the Warden's arena in the 3D view, ArenaKit/: Assets/Resources/Arena/Cellblock.bytes, 5 minutes)
#        Tools/Blender/build.sh comb                       (the Hive Queen's: Comb.bytes, 5 minutes)
#        Tools/Blender/build.sh cathedral                  (the Twin Reapers': Cathedral.bytes, 5 minutes)
#        Tools/Blender/build.sh opera                      (the Duelist's: Opera.bytes, 5 minutes)
#        Tools/Blender/build.sh sunmoon                    (the Eclipse's: SunMoon.bytes, 5 minutes)
#        Tools/Blender/build.sh basalt                     (the Colossus's: Basalt.bytes, 5 minutes)
#        Tools/Blender/build.sh horizon                    (the Singularity's: Horizon.bytes, 20 seconds)
#        Tools/Blender/build.sh graveyard                  (the Lich's: Graveyard.bytes, 5 minutes)
#        Tools/Blender/build.sh stormcoast                 (the Storm Herald's: StormCoast.bytes, 8 minutes)
#        Tools/Blender/build.sh throat                     (the Devourer's: Throat.bytes, 18 minutes)
#        Tools/Blender/build.sh bossblends [Warden Lich ...]  (only the bosses' <Boss>Moves.blend again, those or all ten, 2 minutes: after a boss's model or moves it's done by itself)
#        BLENDONLY=1 Tools/Blender/build.sh <arena>       (only that arena's .blend again, nothing baked: 10 s)
# Each one's .blend is saved too, to Tools/Blender/Models and Arenas (blend_file.py, blend_moves.py; the moves' need mono): commit it with the .bytes. Hand edits in one are replaced.
# QUICK=1: the finest level only, to look at a model while you work on it.
# Runs Tools/Blender/<model>.py in Blender (the bpy package, no window) and writes Assets/Resources/Models/<Model>.bytes: about 10 s (the
# reapers' three figures: 40 s).
#        Tools/Blender/build.sh mystery_door             (the mystery door: MysteryVault)
# The first run installs Blender into Tools/Blender/.venv (1 GB, not in git; BVENV=<folder> elsewhere). Blender 5.3 needs Python 3.13.
set -e -o pipefail
cd "$(dirname "$0")"
V="${BVENV:-$PWD/.venv}"
if [ ! -x "$V/bin/python" ]; then
  "${PYTHON:-python3.13}" -m venv "$V"
  "$V/bin/pip" install -q bpy==5.3.1 numpy
fi
out=../../Assets/Resources/Models
bossblends() {  # [Warden Lich ...]: their moves' .blend, from the game's own drawing (blend_moves.py)
  command -v mcs >/dev/null || { echo "No mono: $* keeps its old Moves.blend, and CI will say so. Install it (Docs/Workflow.md, Tests), then: Tools/Blender/build.sh bossblends $*"; return 1; }
  local rec ok=0; rec=$(mktemp -d)
  ../Preview/record.sh "$rec" "$@" && ls "$rec"/*.rec | OMP_NUM_THREADS=1 OPENBLAS_NUM_THREADS=1 xargs -P "$(nproc)" -n1 "$V/bin/python" -W ignore blend_moves.py | { grep -v ^Info || true; } || ok=$?
  rm -rf "$rec"; return $ok
}
case "$1" in
  bossblends) bossblends "${@:2}" ;;
  reapers) "$V/bin/python" reapers.py "$out" ;;  # (ReaperOfDusk, ReaperOfDawn, DualReaper)
  hive) "$V/bin/python" hive.py "$out" "${@:2}" ;;
  penumbral) "$V/bin/python" penumbral.py "$out" "${@:2}" ;;
  cult) "$V/bin/python" cult.py "$out" "${@:2}" ;;
  infall) "$V/bin/python" infall.py "$out" "${@:2}" ;;
  heroes) "$V/bin/python" heroes.py "$out" "${@:2}" ;;
  weapons) "$V/bin/python" weapons.py "$out" "${@:2}" ;;
  squall) "$V/bin/python" squall.py "$out" "${@:2}" ;;
  basic) "$V/bin/python" basic.py "$out" "${@:2}" ;;
  court) "$V/bin/python" court.py "$out" "${@:2}" ;;
  quarry) "$V/bin/python" quarry.py "$out" "${@:2}" ;;
  larder) "$V/bin/python" larder.py "$out" "${@:2}" ;;
  beasts|herd|wilds|stones|rite|relics|engines|spirits|creatures|bots|familiars|traps|thunderrod|mystery_door|ice_armor|rescue_hound) "$V/bin/python" "$1.py" "$out" "${@:2}" ;;  # (ability_kit.py)
  zombies) "$V/bin/pip" install -q scikit-image scipy; "$V/bin/python" zombies.py "$out" "${@:2}" ;;
  cellblock|comb|cathedral|opera|sunmoon|basalt|graveyard|horizon|stormcoast|throat) "$V/bin/pip" install -q pillow scikit-image scipy OpenEXR; "$V/bin/python" "ArenaKit/$1.py" ;;
  queen) "$V/bin/python" queen.py "$out/HiveQueen.bytes" ;;
  herald) "$V/bin/python" herald.py "$out/StormHerald.bytes" ;;
  wardenmoves) "$V/bin/python" warden_moves.py "$out/WardenMoves.bytes" ;;
  queenmoves) "$V/bin/python" queen_moves.py "$out/QueenMoves.bytes" ;;
  reapermoves) "$V/bin/python" reaper_moves.py "$out/ReaperMoves.bytes" ;;
  singularitymoves) "$V/bin/python" singularity_moves.py "$out/SingularityMoves.bytes" ;;
  colossusmoves) "$V/bin/python" colossus_moves.py "$out/ColossusMoves.bytes" ;;
  duelistmoves) "$V/bin/python" duelist_moves.py "$out/DuelistMoves.bytes" ;;
  lichmoves) "$V/bin/python" lich_moves.py "$out/LichMoves.bytes" ;;
  heraldmoves) "$V/bin/python" herald_moves.py "$out/HeraldMoves.bytes" ;;
  devourermoves) "$V/bin/python" devourer_moves.py "$out/DevourerMoves.bytes" ;;
  eclipsemoves) "$V/bin/python" eclipse_moves.py "$out/EclipseMoves.bytes" ;;
  *) "$V/bin/python" "$1.py" "$out/${1^}.bytes" ;;
esac
if [ -z "$QUICK" ]; then
  case "$1" in  # (a boss's moves show its model too)
    wardenmoves|warden) bossblends Warden ;;
    queenmoves|queen) bossblends Queen ;;
    reapermoves|reapers) bossblends Reaper ;;
    singularitymoves|singularity) bossblends Singularity ;;
    colossusmoves) bossblends Colossus ;;
    colossus) bossblends Colossus Devourer ;;  # (the floor the Devourer breaks is his rubble)
    duelistmoves|duelist) bossblends Duelist ;;
    lichmoves|lich) bossblends Lich ;;
    heraldmoves|herald) bossblends Herald ;;
    devourermoves|devourer) bossblends Devourer ;;
    eclipsemoves|eclipse) bossblends Eclipse ;;
  esac
fi

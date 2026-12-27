# The test team: bots play the tests

Status: **steps 1-2 built** (Dec 1, 2026): the team, its setup test, the boss report, and the tests that let the players
play now use it. Steps 3-5 to do.

## The idea

Tests that don't need something else are played by a team of three smart bots instead of a script that puts the
players where it wants. When a test needs a mechanic pushed (stand in the tether, get netted), the bot gets that
behaviour (a test order it obeys, or a real read it should have anyway) instead of the test scripting the fight.

## Decisions (owner, Dec 2026)

- **The team** (`StartTeam`, `Tools/SimTest/Tests/Team.cs`), Good smart bots, all Soldier:

  | Seat | Player | Weapon | 1st ability | Ultimate |
  |---|---|---|---|---|
  | `s[0]` host | 1, Tank | Scattergun | Barrier | Fortress |
  | `s[1]` | 2, DPS | Twin Pistols | Poison Dart | Attack Helicopter |
  | `s[2]` | 3, Healer | Mender's Bow | Adrenaline Shot | Lifeline |

- **Plain**: no perks, no buffs (the old 20× Fortitude, 10× Regeneration), no difficulty changes. God mode only when a
  test asks for it (`StartTeam(..., god: true)`).
- **Cards**: they take level-up cards as they play; a run started at a later wave first gets the cards a team
  typically has by then (`BossLab.TypicalPicks`, rolled on a fixed seed). No legendaries or weapon mods.
- **Domes stay**: Fortress is part of the Tank's play, so the test loop's dome clearing skips team runs.
- **Scope**: every test, converted step by step.

## Steps

1. **The team** (built): `StartTeam`/`EndTeam`, suite `team` (loadouts on every game, no perks, they play a wave:
   everyone casts, cards taken), report `teambosses` (`run.sh 1 1 teambosses`: the team against every boss).
2. **The default players** (built): the 18 tests that let the players play use `StartTeam` (enemy mix, late waves and
   bosses, pause, Barrier, legendaries, offers, weapon mods, wave ready, run stats, timed waves, ...). The 74 that place
   players or turn the bots off call the old two-player helper under its new name, `StartScripted`: that list is steps
   3-4. A test that needs fights to end fast asks for Hollow Points (`StartTeam(..., damage: n)`; the late bosses: 20).
   What the team turned up:
   - **Maelstrom desync (fixed)**: the host bent enemy shots toward a Maelstrom but never sent the new course, so
     clients kept them on the old one (ghost shots). `BendToMaelstroms` now marks them `Pulled` (sent with `SendSteer`).
   - The wave recipe draws Swarmers as packs of 4 outside squads from wave 13; the melee test allows them now.
   - The wave summary has a line per player, and the Healer follows the client in the ready test.
3. **Boss tests as team fights** (`Bosses`, `BossesLate`, `BossMechanics`, `BossStages`, `Duelist`, `HoldingCell`, ...):
   the team fights the boss and the test checks what it sees (every turn came, the mechanic hit or was answered). A
   check that needs a player somewhere becomes a test order the bot obeys (e.g. "stand on the tether"), in
   `BotBrain`, not a scripted position.
4. **Enemies, weapons, upgrades, loot**: the same for the rest of `StartScripted`'s callers. The late-waves test's
   god-mode notes still speak of the old simple bots; look at them again with the team.
5. **Tidy**: drop the old simple test bot (`BotSkill.Off`) from tests where the team now plays; note what stays scripted
   and why.

## First numbers (step 1, `teambosses`, one fight each, 300 s limit)

All ten bosses: no downs. The Warden, Hive Queen, Twin Reapers and Singularity fall in 70-190 s; the Colossus and
Duelist end the 300 s with 3-9% left; the Lich, Storm Herald, Devourer and Eclipse with 37-70% left (boss health
scales with the team's build, `Game.ScaleBosses`). Step 3's fights need a longer limit for the late bosses.

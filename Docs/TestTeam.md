# The test team: bots play the tests

Status: **step 1 built** (Dec 1, 2026): the team, its setup test and the boss report. Steps 2-5 to do.

## The idea

Tests that don't need something else are played by a team of three smart bots instead of a script that puts the
players where it wants. When a test needs a mechanic pushed (stand in the tether, get netted), the bot gets that
behaviour (a test order it obeys, or a real read it should have anyway) instead of the test scripting the fight.

## Decisions (owner, Dec 2026)

- **The team** (`StartTeam`, `Tools/SimTest/Tests/Team.cs`), Good smart bots, all Soldier:

  | Seat | Player | Weapon | 1st ability | Ultimate |
  |---|---|---|---|---|
  | `s[0]` host | 1, Tank | Scattergun | Barrier | Fortress |
  | `s[1]` | 2, DPS | Burst SMG | Poison Dart | Attack Helicopter |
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
2. **The default players**: `StartBuffed`'s callers move to `StartTeam`; tests that turned the bots off to place
   players keep doing so on all three seats until their step converts them. `StartBuffed` goes when nothing uses it.
3. **Boss tests as team fights** (`Bosses`, `BossesLate`, `BossMechanics`, `BossStages`, `Duelist`, `HoldingCell`, ...):
   the team fights the boss and the test checks what it sees (every turn came, the mechanic hit or was answered). A
   check that needs a player somewhere becomes a test order the bot obeys (e.g. "stand on the tether"), in
   `BotBrain`, not a scripted position.
4. **Enemies, weapons, upgrades, loot**: the same for the rest of `StartBuffed`'s old callers.
5. **Tidy**: drop the old simple test bot (`BotSkill.Off`) from tests where the team now plays; note what stays scripted
   and why.

## First numbers (step 1, `teambosses`, one fight each, 300 s limit)

All ten bosses: no downs. The Warden, Hive Queen, Twin Reapers and Singularity fall in 70-190 s; the Colossus and
Duelist end the 300 s with 3-9% left; the Lich, Storm Herald, Devourer and Eclipse with 37-70% left (boss health
scales with the team's build, `Game.ScaleBosses`). Step 3's fights need a longer limit for the late bosses.

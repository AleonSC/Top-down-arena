# Unlocks (design)

Status: **design, owner decisions Dec 3 2026; no code yet.** Plan: lock classes, the Wildcard role, weapons, abilities,
ultimates, game modes and cosmetics behind play, so a new player starts with a small, clear kit and the rest arrives over
time. Build it one step at a time (Steps, below) when the owner says "start on step N".

## Decisions (owner, Dec 3)

| Question | Decision |
|---|---|
| How things unlock | **Challenges**: each unlock has a gameplay goal ("win a run as a Knight", "beat the Warden"). Not rank levels or a currency. |
| Co-op | **Per player, plus the host's modes**: your loadout uses only your unlocks; modes (and difficulties) the host has unlocked are open to everyone in their lobby. |

Unchanged: **Rank** still unlocks cosmetics, **expertise** still unlocks weapon skins, **Cores** still buy weapon variants.

## What exists already

- `Unlocks.All` / `Profile.IsUnlocked(id)` (Profile.cs): unlocks earned by a condition on the profile, checked after every run
  and boss, with the "Unlocked" toast and Profile > Unlocks. Used today by the Engineer (win a run; open to all for now) and
  the Boss Hunts (beat that boss).
- The Wildcard's lock: a win as a Tank, a Healer and a DPS (`Profile.WildcardUnlocked`).
- Stats a challenge can read already: runs won/lost, best wave, wins and runs per class + role (`WinsAs`, `RunsAs`), bosses
  beaten, modifier wins, challenge rooms, hunts (and Hard hunts), kills, revives, damage, healing, Quick Play records,
  expertise XP per class.
- `Profile.DevAllUnlocked`: everything open (the owner's testing switch; keep it).

## Proposed ladder (to confirm)

**First run** (nothing to earn): the three roles; **Soldier, Knight, Elementalist** (the easiest to read); for each
class + role, its **first weapon, first ability and first ultimate**; **Quick Play, Campaign and Training**. Room
building is in from the first run: it's the hook, so it is never locked.

| Unlock | Challenge (draft) | Why |
|---|---|---|
| Summoner | Reach wave 10 in any run | an early win, still in the first hour |
| Ninja | Beat any boss without going down | teaches dodging |
| Hemomancer | Finish 5 waves under 25% health | teaches playing on the edge |
| Arcanist | Win a run as an Elementalist | grows out of a class you know |
| Engineer | Win a run (as today) | |
| Wildcard role | Win as a Tank, a Healer and a DPS (as today) | |
| A combination's 2nd weapon | Reach wave 10 as that class + role | one rule for all 95 weapons, no per-weapon design |
| Its 3rd weapon | Beat a boss as that class + role | |
| Its 4th weapon | Win a run as that class + role | |
| A combination's 2nd / 3rd 1st ability | Reach mastery 5 on its previous ability | rewards learning one well first |
| Ultimate key 1 / 2 / 3 | Beat a boss / win / win on Hard as that class + role | |
| Survival | Reach wave 20 in the Campaign | |
| Boss Hunts | Beat that boss in a run (as today) | |
| Hard / Nightmare | Win a run on the step below | |
| Cosmetics | Rank and expertise (as today), plus a badge or trail for some feats (a win on Nightmare, every boss beaten) | |

**Pacing target:** 3-4 unlocks in the first hour (Summoner, a 2nd weapon, an ability), every class in about 15-20
hours, every weapon in about 40-60.

## How it looks

- **Locked key** (lobby class, weapon, ability, ultimate, role and mode keys): the dark `DkKey` look with a padlock;
  hover shows the challenge and a **progress bar** ("Reach wave 10 as Knight Tank · 7/10"). Clicking it previews the
  item, so players can see what they're working toward.
- **Results**: under the rank strip, what this run unlocked (UNLOCKED! cards) and the **nearest next unlock** with its bar.
- **Profile > Unlocks**: grouped by Classes, Weapons, Abilities, Ultimates, Modes, Cosmetics, with counts ("Weapons 12/95").

## Co-op rules

- Your class, role, weapons and abilities: only your own unlocks. A friend who just bought the game picks from their
  starter kit and plays with you at once.
- Modes and difficulty: the host's. A guest can play Survival or Nightmare in a host's lobby before they have it.
- Challenge progress counts in co-op (a co-op win is a win), as wins already do for the Wildcard.
- Bots use anything (they don't have a profile).
- Saved runs keep their seats' loadouts even if a seat's player no longer has one unlocked.

## Old profiles

Profiles from before unlocks keep everything they have used: anything in `RunsAs` (and its first weapons) counts as
unlocked, so nobody loses a class they already play. (To confirm.)

## Steps

1. **Data**: unlock categories on `UnlockDef` (Class, Role, Weapon, Ability, Ultimate, Mode, Difficulty, Cosmetic),
   a `Progress(Profile)` for the bars, the rule-based defs for weapons, abilities and ultimates, any stat missing
   (waves under 25% health, a boss with no downs, best wave per class + role). Tests.
2. **Lobby locks**: padlocked keys, hover challenge + bar, preview on click; the server refuses a locked pick.
3. **Modes and difficulty**: locked mode rows and difficulty steps; the host's unlocks open them for the lobby.
4. **Results and toasts**: the UNLOCKED! cards and the next-unlock bar.
5. **Profile > Unlocks**: the grouped list with counts.
6. **Tuning**: adjust challenges after play-testing the first hours.

## Open questions

- Starting classes: Soldier, Knight, Elementalist? (Or two?)
- Weapons unlocked per class + role (as above), or per class (fewer, bigger unlocks)?
- Lock Hard and Nightmare, or leave difficulty open?
- Old profiles: keep what they've used, or start everyone fresh?

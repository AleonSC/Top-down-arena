# Long hunt: a 20-step Boss Hunt with a save at 10 (design)

Status: **all four steps built** (Nov 2026; step 3: the step-10 checkpoint save and Continue, `RunSave.IsHunt`, `HuntMapGame.TickHuntCheckpoint`/`ResumeHuntMap`, suite `huntsave`; step 4: the 20-step records, `Profile.HuntEnded(..., longHunt)`, tuning; protocol 366). Owner, Nov 2026: **20 steps is the only option** (the switch is gone; `Session.HuntLong` defaults true and stays for tests). Earlier: steps 1-2 built (step 1: length plumbing, `Game.HuntLength`, `Session.HuntLong`, protocol 363; step 2: the lobby's Long hunt switch, 20-row scrolling map, `Hunts.StrengthWave`, the Miniboss node, the hunt map is the only hunt); steps 3-4 left (Nov 2026). Builds on [`HuntMap.md`](HuntMap.md) and [`BossHuntsAndPerks.md`](BossHuntsAndPerks.md).

## Decisions (owner)

| Question | Decision |
|---|---|
| Quick Play | **Unchanged**: it stays the quick 10 waves + random boss ([`QuickPlay.md`](QuickPlay.md)) |
| Hunt length | The hunt gets a **length switch: 10 or 20 steps** (the lobby's Boss Hunt tab, host only; 10 stays the default) |
| Save | **A checkpoint at step 10** of a 20-step hunt: clearing it writes a resumable save (hunts aren't saved today) |
| Hunt map | **Always on** (owner, Nov 2026): the checkbox is gone; the plain ten waves are only reachable by tests (`Session.HuntMapMode = false`) |
| Strength | A long hunt's step counts half a wave for enemy health and damage (`Game.StrengthWave`), so 20 steps are as tough per fight as 10; `huntbal long` (4 maps, Good bots: 3/4 won, a Miniboss costs ~40% of max health) |
| Step 10 | The **faction's miniboss** (owner, Nov 2026): a fixed boss-like fight at step 10, so the halves read as two acts; the checkpoint is written when it falls. Which enemy it is per faction is open |
| Clues | Up to **5**, each a random health or damage clue (built, protocol 363) |

## What changes

- `Hunts.Length` (const 10) becomes the short length; the run's length is `Game.HuntLength` (10 or 20), sent in the start
  message. `HuntMap.Steps` stops being a const (rows are sized per map). About 25 places read them: `Hunts.cs`
  (`LastWave`), `BossSchedule.cs` (`HuntBosses`), `Waves.cs`, `RunSaves.cs`, `HuntMap*.cs`, `HuntMapUi.cs`, `HuntUi.cs`, `Hud*.cs`,
  `ApproachUi.cs`, `RunStatsUi.cs`.
- **Strength:** `Hunts.Step` (1-4 over waves 1-7) stretches so a 20-step hunt reaches step 4 around wave 14; the set piece
  waves move to 10 and 19. The 20-step boss fight is the same boss at the same strength (Boss Lab data holds).
- **Power:** more waves means more XP and picks, so `BossPowerScale` pushes the boss harder; re-run `huntbal` (plain, safe,
  elite, random routes) at 20 and trim clue value (`HuntMap.ClueHpCut`, cap) if elites are too common: 3 clues is easy at 20 steps.
- **Map:** 20 rows, three lanes, same link rules. The screen scrolls vertically to the current row. Rest/Shop spacing
  (never two in a row, one before the boss) and "an Elite at the middle" (row 10) stay.
- **Save:** a hunt save at the step-10 checkpoint: map seed + path, clues, gold, build (as `RunSaves.cs` keeps a run), the
  hunt boss and length. **Continue** on the lobby resumes at the map's step 11. Co-op: host's save, as runs.
- **Records:** 20-step hunts keep their own best time / wins (a `long` flag beside the boss) so 10-step records stay clean.
- **Protocol:** bump (start message length, snapshot map size, save format); line in `ProtocolHistory.md`.
- **Tests:** `huntmap` and `hunts` suites run at both lengths; a save/resume test at step 10; `huntbal` at 20.

## Build order

1. Length as a setting (`Game.HuntLength`), 10 default, everything reading the old consts; no behavior change at 10.
2. 20-step map generation + scrolling screen + strength curve + step-10 Elite.
3. The step-10 save and Continue.
4. Records flag, README, tuning with `huntbal`.

## Open

- Built: the Warden's miniboss is an existing enemy, the **Riot Shield** (owner: "the riot guard guy") as an elite with 4x health and 1.5x size (`HuntMinibossHp`, `HuntMinibossSize`); its escort is the node's wave (an Elite-style wave with the set piece). Other factions pick theirs when they get a hunt.
- Built (Dec 2026): every boss has a hunt, with its faction's wall as the miniboss (`HuntDef.Miniboss`: Comb Shield, Gravedigger,
  Collapsar, Slab Bearer, Parrier, Bloater, Grounder, Carcass Bearer, Moonward) and the boss at the hunt's strength (`Game.HuntBossHp`).

## Every boss (Dec 2026)

`HUNTBOSS=<boss> run.sh 1 1 huntbal 6 1 2 random` (6 maps each, a duo of Good bots; boss health `Game.HuntBossHp`: Quick Play's rule x0.85):

| Hunt | Won | Boss fight (won) | Avg level |
|---|---|---|---|
| Warden | 6/6 | 62 s (was 59 s) | 16.2 |
| Hive Queen | 6/6 | 51 s | 15.8 |
| Twin Reapers | 6/6 | 63 s | 15.3 |
| Singularity | 6/6 | 90 s | 15.2 |
| Colossus | 6/6 | 83 s | 16.8 |
| Duelist | 4/6 | 74 s | 14.5 |
| Lich | 6/6 | 110 s | 16.7 |
| Storm Herald | 5/6 | 84 s | 15.3 |
| Devourer | 6/6 | 91 s | 17.3 |
| Eclipse | 6/6 | 110 s | 14.7 |

Both Duelist losses came at steps 13-14 (its Masked Court waves), not at the boss; the Storm Herald's one loss was the boss.

## Tuning (step 4, Nov 2026)

`run.sh 1 1 huntbal 40 1 2` (40 maps, a duo of Good bots; every route is the 20-step map, `plain` is the old ten waves for comparison):

| Route | Won | Avg time | Avg level at the boss | Elites |
|---|---|---|---|---|
| safe | 30/40 | 455 s | 12.4 | 0.6 |
| elite | 34/40 | 514 s | 14.5 | 4.3 |
| random | 32/40 | 550 s | 13.6 | 2.3 |
| plain (10 waves) | 37/40 | 338 s | 7.9 | 0 |

The spread between routes is inside the noise (about 8 points with 40 maps): harder routes win a little more (clues and levels), the safe route a little less, and nothing dominates. A Miniboss costs about 40% of max health (42 s, 9 downs in 107), an Elite 23% (28 s), a Skirmish 7%. The elite route reaches the 5-clue cap on average, so the cap is not far above what a keen player gets: leave it, and re-measure with 100+ maps if clue values change. Left alone: the miniboss's reward (a clue and a rare+ card).

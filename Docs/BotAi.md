# Bot AI overhaul

Status: **steps 0-2 built** (Nov 29, 2026): the benchmark, boss reads, the last weapons' Alt rules. Tonight's scope
(owner) ended there; steps 3-14 are picked and waiting, in the order below (the handoff list). Code: `Core/BotBrain.cs`
and the `Bot*.cs` files next to it (CODEMAP "Bots, Boss Lab, lobby bots").

## The benchmark

`Tools/SimTest/run.sh 1 1 botbench [runs] [wave] [skill 1-3] [trio | mix | seats...] [only=<boss>]`
(`Tools/SimTest/Tests/BotBench.cs`): smart bots fight every boss in Quick Play fights (after `wave`, with the typical
build for it) on fixed seeds, one row a boss and a `SCORE` line. Defaults: 4 runs, wave 20, Good, the trio T/S/0 D/S/0
H/M/1 (about 20 minutes). `mix` gives every run a different class in each seat; `only=Lich` runs one boss. Compare a
change against the line before it, same arguments. Fights are noisy (threads, timing): **2 runs a boss can't tell a
small change from luck**; use the default 4, and 6+ for one boss. To compare with main, run the same line in a
`git worktree` of `origin/main` at the same time.

| Date | Change | SCORE (defaults: 4 runs) |
| --- | --- | --- |
| Nov 29 | main before steps 1-2 | won 16/40 (40%), boss HP left 28.8%, downs/fight 1.48, taken/fight 1146, fight 237s |
| Nov 29 | steps 1-2 | won 15/40 (38%), boss HP left 29.0%, **downs/fight 0.83**, **taken/fight 860**, fight 243s |

What the numbers say:
- **The bots fire almost all the time** (75-95% of the fight, mostly at the boss: the `fire` and `@boss` columns), so
  the fights that time out are **damage-bound**, not aim-bound: Quick Play's boss health is sized for a 120 s fight with a
  typical build, and the team does about 450-650 damage a second at wave 20 (the Colossus has 170k health: about 1400
  would be needed). The Eclipse (600k health, five phases) can't finish in 300 s at all. A balance question, not a bot one.
- Steps 1-2 cut downs by 44% and damage taken by 25%. By boss: Reaper of Dusk 4.8 downs -> 0 (lasers, the blast, the
  hole), Duelist taken 1576 -> 882, Lich 1923 -> 1239, Singularity 1.3 downs -> 0.5.
- **Still bad: the Colossus** (4-5 downs a fight, 70% of it its red aimed volley of three 30-damage shots). Tried and
  dropped (no better over 6 runs): weighting shots by damage in the danger map, and ranking the bot's attention by it.
  Next idea: its slabs and pillars are cover (`colCover`): stand behind one between volleys.

## Steps (owner's picks, Nov 29)

0. ✅ **Benchmark** (above).
1. ✅ **Boss reads** (`Core/BotBosses.cs`, suite `botbosses`). The Warden, Colossus, Singularity, Storm Herald,
   Devourer and Eclipse already had reads in `BotBrain.cs`; added: the Duelist (lunge and crossing lines, the dueling
   circle, its guard: circle round it, hold fire into it), the Lich (soul sweep where it will be, soul beams, bone
   prisons, diving spirits), the Reapers (the Dual Reaper's lasers and blast, its pillars as targets, the chased bot
   leads it over a hole; Sundered's reaps), the Eclipse's moon (no shots into it, stand where it isn't in the way).
   Hive Queen: nothing needed (won 4/4).
2. ✅ **Alt rules for every weapon with an Alt** (`run.sh 1 1 botalts` lists the weapons with none; most have no Alt):
   Wolf Whistle (an alpha for a boss or heavy), Blood Blast (Crimson Tide at two or more ahead or the boss), Spirit
   Chalk (ignite a loop holding enemies), Nodachi and Vowguard (stance by incoming shots and crowd: a hail of four or more takes the guard stance), Orbit Shards
   (Shard Guard held under a spray), Dancing Blades (recall when in danger). The Glyph Stylus already swaps by itself
   (`TickGlyphs`); the Shuriken's Great Star needs a drawn route. The ultimates' Alts (Living Bolt, Blood Ravager,
   Blood Golem, Iron Armadillo) belong to step 4. Known gap: bots don't draw Spirit Chalk loops, so Ignite seldom fires.
3. Combo and stance weapons played like `BotKatana.cs` (Nodachi, Nunchaku, Twin Blades, Censer, Blood Brawler, ...).
4. Smarter ultimate timing: keep them for bosses, crowds and phase changes; don't stack with a teammate's. Includes
   the ultimates' Alts above.
5. Roles: Tanks in front drawing fire, Healers healing in order of need, DPS focus-firing one target.
6. Smarter revives: clear or shield first; never run into a death trap.
7. Callouts in the run chat (`ChatBox.cs`): "need heal", "boss charging", "reviving you", "ult ready".
8. Playing around humans: follow their lead, stay out of their line of fire, leave them their pickups.
9. Shops and dealers: the Shop, Black Market, Arms Dealer and the boss card pick (`BotPicks.cs`, `Shop.cs` `BotShop`).
10. Gadgets and deployables placed where they help (cover, mines, turrets).
11. Room navigation: paths through Grid and Expanding rooms, doors, one-way doors, pits, fogged rooms.
12. Using the terrain: cover from shooters, kiting round walls, shoving enemies into pits (and the Colossus's cover).
13. Survival played properly (the owner's add; `survbal` measures it).
14. Personalities: aggressive, cautious and support styles on top of the skill levels.

How to pick one up: read this file, then the step's code (CODEMAP); run `botbench` on main first for the "before"
line, build, run it again, add both lines to the table; a new rule gets a check in `botweapon` or `botbosses`.

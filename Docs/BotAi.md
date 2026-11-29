# Bot AI overhaul

Status: **in progress** (Nov 29, 2026). Done: the benchmark (step 0). Tonight's scope (owner): steps 0-2, then stop;
steps 3-14 are picked and waiting (the handoff list below). Code: `Core/BotBrain.cs` and the `Bot*.cs` files next to it
(CODEMAP "Bots, Boss Lab, lobby bots").

## The benchmark

`Tools/SimTest/run.sh 1 1 botbench [runs] [wave] [skill 1-3] [trio | mix | seats...]` (`Tools/SimTest/Tests/BotBench.cs`):
smart bots fight every boss in Quick Play fights (after `wave`, with the typical build for it) on fixed seeds, one
row a boss and a `SCORE` line. Defaults: 2 runs, wave 20, Good, the trio T/S/0 D/S/0 H/M/1 (about 11 minutes).
`mix` gives every run a different class in each seat. Compare a change against the line before it, same arguments.

| Date | Change | SCORE (defaults) |
| --- | --- | --- |
| Nov 29 | baseline | won 9/20 (45%), boss HP left 22.6%, downs/fight 1.90, taken/fight 1173, fight 246s |

Baseline by boss (won/2, HP left): Colossus 0 (16%, 9 downs: its aimed shots and stomps), Devourer 1 (11%),
Duelist 0 (37%), Eclipse 0 (70%, no downs: the bots barely hurt it), Hive Queen 2, Lich 0 (49%), Reaper of Dusk 1
(the Dual Reaper's laser and blast), Singularity 2, Storm Herald 1 (22%), Warden 2.

## Steps (owner's picks, Nov 29)

0. ✅ **Benchmark** (above).
1. **Boss reads for every boss:** each boss's warning signs and safe spots in the bot's danger map (today: the Warden's
   gates, stomp rings, and `AddArenaBossDanger` / `AddLateBossDanger`). Worst first: Eclipse, Colossus, Lich, Duelist.
2. **Weapon Alt rules for every weapon with an Alt:** a `<Weapon>BotAlt` beside each weapon (`WeaponDef.BotAlt`).
3. Combo and stance weapons played like `BotKatana.cs` (Nodachi, Nunchaku, Twin Blades, Censer, Blood Brawler, ...).
4. Smarter ultimate timing: keep them for bosses, crowds and phase changes; don't stack with a teammate's.
5. Roles: Tanks in front drawing fire, Healers healing in order of need, DPS focus-firing one target.
6. Smarter revives: clear or shield first; never run into a death trap.
7. Callouts in the run chat (`ChatBox.cs`): "need heal", "boss charging", "reviving you", "ult ready".
8. Playing around humans: follow their lead, stay out of their line of fire, leave them their pickups.
9. Shops and dealers: the Shop, Black Market, Arms Dealer and the boss card pick (`BotPicks.cs`, `Shop.cs` `BotShop`).
10. Gadgets and deployables placed where they help (cover, mines, turrets).
11. Room navigation: paths through Grid and Expanding rooms, doors, one-way doors, pits, fogged rooms.
12. Using the terrain: cover from shooters, kiting round walls, shoving enemies into pits.
13. Survival played properly (the owner's add; `survbal` measures it).
14. Personalities: aggressive, cautious and support styles on top of the skill levels.

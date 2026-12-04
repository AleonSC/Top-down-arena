# Clean slate: rooms built from the ground up

Status: **built** (owner Dec 4, 2026: steps 1-6). Builds on Docs/CellContentSets.md and Docs/CellDesigner.md.

## Goal

Retire every hand-made layout, and turn the Cell Editor into a place-exactly-what-you-want tool: no rolled slots, no middle
chest. The owner then builds every cell, room, hub, core and arena again.

## Decisions (owner Dec 4)

| Question | Decision |
|---|---|
| What retires | Cell layouts (22, with their sets), hand-made rooms, hub plans, grid core plans (10) and boss arenas. Kept as text in `Retired/` (outside `Assets/`, so not built). Hubs, hand-made rooms and boss arenas are already empty in the code; the cells and the core plans are what move. |
| Before you've built any | **Bare open cells**: a piece or mystery room is its outer walls and doors on empty floor; a bare core and bare boss arenas. Your cells join the roll as you make them. |
| Middle chest | **Gone.** Only chests you place exist: the 30% room chest roll is gone; a Loot card's chest (the card's kind) stands at the first placed chest spot (a Loot set's, else the cell's), and a piece with no chest spot gets none. |
| Round dots | **Deleted**: sleeper spots, trap slots, wall slots and loot slots, with the code they drive (rolled trap themes and patterns, sleeping groups from sleeper spots, bonus loot stashes, the trapdoor roll, the tier scaling of slots). Enemies, traps and chests come only from the tools you place: ENEMY, SPIKES, SLOW, TRAPDOOR, TURRET, LASER, PIT, CHEST, TRAP ODDS. |
| TRAP ODDS | A floor square only: its odds are **SPIKES / SLOW / PIT** (the rest empty). Turrets are placed by hand. |
| UI | Clean up the Cell Editor: text fits every key, no clipped labels, tidy tool grid. |

## Steps

1. **Retire the layouts**: write the 22 cell layouts (`CellLayoutEdits.Line`) and the 10 core plans to `Retired/*.txt`;
   `CellLayouts.All` starts empty (a bare cell when no layout fits), the core plans keep their ids with no pieces. The tests
   that leaned on built-in layouts make their own. README / HANDOFF / CODEMAP.
2. **No middle chest**: drop `CellLayout.Chest` (MIDDLE picker, the "chest in the middle" problem, `CellMiddles` chests), the
   room chest roll; a Loot card's chest at a placed chest spot or none. Save line and fold keep reading old lines.
3. **No slots**: drop `Sleepers`, `Traps`, `Loot` (fields, tools, draw, problems, save line, fold, sets) and the systems they
   drive: rolled traps, dormant groups from slots (a Combat piece plants its ENEMY spots), bonus loot, the trapdoor roll, slot
   tier scaling. Pit variants (`CellVariants`) go too (they were made for the retired layouts).
4. **TRAP ODDS: spikes / slow / pit**: the odds square rolls a spike plate, a slow field or a pit (whole squares), never a turret.
5. **Cell Editor UI cleanup**: text fitting, the tool grid without the slot tools, previews before / after.
6. **Cell Editor artifact**: the same tools and line format.

## Built

- **Step 1** (Dec 4): `Retired/CellLayouts.txt` (22 lines, CellLayoutEdits format, sets included), `Retired/CoreLayouts.txt` (a CoreLayoutEdits.txt)
  and `Retired/CoreBlurbs.txt`. `CellLayouts.All` is empty: a cell with no layout in the roll gets none (`CellLayouts.Any`, bare floor);
  the role picks (dead end, corridor, corner, junction) look their layouts up by name. Core plans keep their ids, no pieces. The Cell
  Editor opens a blank starter cell when there are none. SimTest loads the retired ones as test data (`RetiredFixtures.cs`);
  suite `cleanslate` checks the game as it ships.
- **Step 2** (Dec 4): `CellLayout.Chest` and `CellSet.Chest` are gone (the MIDDLE picker, the canvas's middle CHEST box, the two "chest in the
  middle" problems, the whole room's per-slot middle chests); the 30% room chest roll and the 25% Gadget chest roll are gone.
  `Game.PlaceSetChests` puts the chests a room's cells place; a Loot card's kind and a tier III mystery room's sure chest take the first
  placed spot (`PlaceRoomChest`), none without one. An old save line's chest field (and a set's) is read past.
- **Step 3** (Dec 4): `CellLayout`/`CellSet` `Sleepers`, `Traps` and `Loot` are gone (the SLEEPER / TRAP / WALL TRAP / LOOT tools, their
  drawing, selection and drag, the SLOTS layer chip, CLEAR's resets, the slot problems and the shifting wall's slot sweep check,
  `CellGen`'s slot stamps; an old draft's `s t T $` read as floor). The save line keeps its fields: 2-4 (and a set's 2-4) are written
  empty and read past, so `Retired/CellLayouts.txt` still loads. Gone with them: rolled traps (themes, patterns, mirror groups),
  the dormant groups rolled at sleeper slots, bonus loot (`BonusLoot.cs`), the trapdoor roll, slot tier scaling and the pit variants
  (`CellVariants.cs`, Docs/CellVariants.md retired). Every built piece plants exactly its cells' ENEMY spots, asleep
  (`Game.PlantSetSpawns`); a **Combat** piece's modifier now only picks COMBAT content sets, and a cell with no ENEMY spot holds no
  enemies. A mystery **Enemies** room holds only its placed enemies too; **tier III** keeps it simple: two of those placed enemies
  are elites and the sure chest stands at the first chest spot (no extra groups); tier I no longer leaves a sure stash. The Core
  Editor's own sleeper and loot pieces still work (`DormantGroups.DormantPool`, `CoreLayouts.DropStash`; both retired later, below). No wire change.
- **Step 4** (Dec 4): a TRAP ODDS square's third chance is a **pit** (`RoomTraps.RollOdds`: spike plate / slow field / pit / empty, never a
  turret). A pit roll is built with the cell's pits (`RoomTraps.OddsPits`, from `CellLayouts.AddPits` in rooms that hold traps), off the
  same seeded roll as the traps (`RoomTraps.OddsRng`), so a square is one thing on every machine. The editor's odds rows read SPIKES / SLOW / PIT.
- **Step 6** (Dec 4): the Cell Editor artifact has the same tools (BUILD; TRAPS: spikes, slow, trapdoor, trap odds, turret, laser; ROOM:
  chest, enemy), no slots or middle chest, odds as spike / slow / pit, and no built-in layouts (a blank starter cell). Its save line keeps the
  field positions, the retired fields written empty.
- **Step 5** (Dec 4): Cell Editor tidy-up after the slots went: the tool grid is BUILD plus two PLACE rows of four; THIS LAYOUT is
  NAME / SET / ROLL with no gap where MIDDLE was (THIS ROOM is its name alone); the problem key reads "! n PROBLEMS" and the note
  under THIS LAYOUT names which one is shown ((i/n) and its text), so the bar's text fits.
- **Core and arena pieces** (owner Dec 4, after step 6): the Grid Core and Boss Arenas tabs' SLEEPER and LOOT pieces are gone too (the
  tools, their drawing, the groups and stashes they planted, `DormantPool`, `DropStash`). Kinds 4 and 5 stay reserved
  (`CoreLayouts.RetiredSleeper` / `RetiredLoot`); an old core plan's or arena's are dropped as it loads (`CoreLayouts.Kept`).
- **Asleep spawns** (owner Dec 4): `DormantGroups.GroupSize` is gone (`Spot` stays: it lays out a spawn's count). An ENEMY spot can be set
  **ASLEEP** with a wake radius (the ENEMY tool's and the selected spot's ASLEEP row: OFF, then 50-600 design px by 50; a gold ring on the
  canvas). An asleep spot's enemies ignore the room being seen; they wake, the whole spot together, when one is hit (owner Dec 4, `WakeHit`) or a player who is up
  stands within the radius (`SetSpawn.Wake` → `Enemy.WakeReach`/`WakeGroup`, host only, `TickDormant`). Saved as `Name:x,y,count,wake`
  (a plain spot keeps three numbers), folded as `S(..., wake)`. Suite `roomfog` (AsleepSpawns.cs). No wire change.
- **Core and arena enemies** (owner Dec 4): the Grid Core and Boss Arenas tabs have an **ENEMY** tool with the Cell Editor's KIND / COUNT /
  ASLEEP rows (a click on a placed one with ENEMY picks it up and its rows edit it). Piece `{12, x, y, who, count, wake}` (`CoreLayouts.Enemy`):
  who is a faction role, or `EnemyCode0` + a stable code of the enemy's name (new ids don't move it); wake an ASLEEP radius in the plan's
  units (twice the Cell Editor's px). They are planted asleep as the plan's crates go down (`Game.PlantPlanEnemies`, every boss cycle like the
  old sleepers); OFF wakes them once the core is seen (at once), ASLEEP as a cell's. Suite `corelayouts`. No wire change.
- **Your core plans** (owner Dec 4): the ten retired core plan names are gone; `CoreLayouts.All` starts empty and grows with the GRID
  CORE tab's **NEW** (a blank plan, a free name "Core", "Core 2"...; NAME renames a new one; DELETE takes a new one away; < > pages
  past six). A run picks one of yours each map (all before a repeat, at most 30); with none the core is bare floor (`CoreLayoutId.None`,
  no random cover). A plan of yours saves in CoreLayoutEdits.txt by name and SAVE folds it into CoreLayouts.cs as a new entry. Tests load
  the ten old plans from `Retired/` as test data. Suite `corelayouts`. No wire change.
- **Hunt hub plans** (Dec 4): the six (Pillar Ring, Twin Lanes, Cross, Islands, Funnels, Bunker) are retired to `Retired/HubLayouts.txt`
  (name, edge gates, spawn sides, hold point, blurb, then a HubLayoutEdits line). `LayoutId` is `Open, Default`: one bare **Default** hub, the
  plan every run off the grid uses when no other is there (`PickLayoutFor` picks Default only with no other plan); an id a build lacks reads
  as Default. Tests load the six after Default (`LoadRetired`, `HubPillarRing`...); `BareSlate`/`BareHubs` check the game as it ships. No wire change.

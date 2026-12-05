# Cell content sets

Status: **all four steps built** (owner Dec 4, 2026; protocol 608: `ExpansionRoom.Sets` on the wire). Suite `cellsets`, report `cellsets-report`.
Builds on the Cell Editor (Docs/CellDesigner.md), mystery door tiers (Docs/MysteryDoors.md "Tiers") and piece modifiers
(Docs/PieceMods.md).

## Goal

Every room shares the same cell **walls**. What's inside a cell (traps, enemies, loot) is saved apart from the walls as
**content sets**, and the room's job picks the set:

- **Mystery rooms** roll a tier (I / II / III, as now), and the tier picks one of the cell's saved sets of that tier.
- **Placed pieces** keep no tiers. Their modifiers (Combat, Loot, floors such as Sanctuary, One-way) pick a set.

## Decisions (owner Dec 4)

| Question | Decision |
|---|---|
| Walls | One wall layout per cell, shared by mystery rooms and placed pieces. Pits and pit variants go with the walls. |
| Mystery rooms | The door's tier roll picks a set tagged with that tier. |
| Placed pieces | No tier. A set is picked by the piece's modifiers (sets tagged **Plain / Combat / Loot**). |
| Sets per tag | **Several, weighted**: one rolls by weight. Trap-odds squares still roll inside a set. |
| No set for a tag yet | **Auto-scaled old roll**: today's rolled sleepers, traps and loot slots, scaled for the tier as mystery rooms do now (`Tiered`, `MakeElites`, the sure chest). |
| Supply Cache, Garden Court, Kill Box, Lane Gauntlet | **Join the shared pool**: their walls become normal layouts, and what's inside them becomes their tier I or tier III set. `CellLayout.Tier` is retired. |

## What a set holds

A **set** is everything in a cell except the walls: set traps (incl. trap-odds squares and lasers), set enemies (`Spawns`),
sleeper and trap slots, loot slots, set chests and the middle chest. It also has a **tag** (Plain, Combat, Loot, I, II,
III) and a **weight**. The cell's own contents stay as its **base**, used when no set fits, so nothing changes until sets
are added.

How a placed piece picks (built as proposed; the owner can change it):

- **Combat** modifier: a Combat set's enemies and traps.
- **Loot** modifier: a Loot set's chests (the card's chest kind still decides what kind).
- **Both**: enemies and traps from Combat, chests from Loot.
- Otherwise (plain, floor-only, One-way): a Plain set.

The pick is seeded from the cell's place on the lattice, like the layout pick. Traps are built on every machine, so a placed
room carries its Combat / Loot bits (`ExpansionRoom.Sets`, **protocol 608**). A set picked keeps its cell plain (no pit variant).
A tiered mystery room's cells lean to layouts that hold a set of its tier (`TierChance`, 70%), as the tier layouts did.

## Built (Dec 4)

- **Step 1, core**: `Core/CellSets.cs` (`SetTag`, `CellSet`, `CellLayouts.PickSets`, `TierPlan`, `CellSets.Apply` from `LayoutOf`),
  `CellPlan.Set`/`LootSet`, `ExpansionRoom.Sets` (set by `CombatMod`/`LootMod.ApplyRoom`; saved, on the wire), `Game.PlaceLootPieceChest`;
  the four tier layouts' contents are their sets; save line field 16, after the moving floors (`CellLayoutEdits.JoinSets`/`SplitSets`; an old line's tier
  comes in as a set of that tier, `FromLine`) and the fold (`LayoutFold.SetsCode`).
- **Step 2, in-game Cell Editor**: one SET row in THIS LAYOUT (`DrawCedSetRow`; since the Dec 5 audit a chip per set plus BASE and +, with TAGS, WEIGHT and DELETE on the rows under it): < > base or set, the tag (click), W weight,
  + and -; the canvas edits the shown set (`CellSets.Show` swaps it in, `Canonical` swaps back for every save); TEST builds the set
  shown; a list tag per cell with sets; WHOLE ROOM keeps a redrawn cell's sets. Preview `CELLED=20 CEDACTIVE=0 shot.sh x celled`.
- **Step 3, Cell Editor artifact**: the same SET row (picker, tag, weight, + / -), the same line format, built-ins refreshed.
- **Step 4, report**: `run.sh 1 1 cellsets-report`. First run (Dec 4): only the four old tier layouts have sets, so tier I and III
  rooms take one in 74% of cells and nothing else does; tier II and every piece keep the base contents. No auto-scaling change:
  the tier scaling in MysteryDoors.cs still covers cells without a set.
- **Combat and Loot sets** (owner Dec 4, "add combat and loot sets to the other layouts"): each of the 18 layouts without sets got
  a COMBAT set (its own contents, one more sleeper spot as far from the others as fits, one more trap slot) and a LOOT set (one more
  loot slot, a chest at the most sheltered spot off the middle: the Loot card's chest stands there). Spots picked by a one-off
  generator on the 10 px grid (clear of walls, pits, door lanes and the middle), each set passing the Cell Editor's problem check;
  tune them in the editor.

- **Mixed sets** (owner Dec 4, "sets to have mixed options so you can get a combat loot"; multi-tag chosen): `SetTag` is a
  flags enum, a set carries several tags (saved `Combat+Loot`, folded `SetTag.Combat | SetTag.Loot`). A Loot piece first takes a set
  tagged Loot with its Combat / Plain need as its whole contents (`CellSets.FitsPiece`); else the old pair (a Combat / Plain set without
  Loot, chests from a set tagged Loot alone). A mystery tier takes any set carrying it. Editor: the TAGS chip row (in ROLL's place while
  a set is shown); the artifact has the same chips.

## Steps (as planned)

1. **Core**: `CellSet` (tag, weight, contents) and `CellLayout.Sets`; the set pick for mystery rooms (by tier) and pieces
   (by modifiers) with the auto-scaled fallback; the four tier layouts' contents moved into sets, with `Tier` retired;
   saves and `LayoutFold` read and write sets (old saves load as one Plain set). Suites `celllayouts`, `mysterydoor`,
   `gridrooms`.
2. **In-game Cell Editor**: a SETS strip in the inspector (tag chips PLAIN COMBAT LOOT | I II III, the set list with
   weights, NEW SET copies the current one, DELETE). Wall tools edit the shared walls; trap, enemy and chest tools edit the
   picked set. TEST builds the cell with the picked set. Previews of the strip before and after.
3. **Cell Editor artifact**: the same SETS strip, saved in its db and exported in the game's text format to fold in.
4. **Balance**: a report of enemies, traps and chests per tier and per modifier across a bot run; tune the auto-scaling.

## Open

- Should floor modifiers (e.g. Sanctuary) get their own set tags later?
- Hand-made rooms (`RoomDesigns`, SLOTS / SETS) pick cells; their cells' content sets follow the same rules.

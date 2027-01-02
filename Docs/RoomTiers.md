# Hand-made rooms everywhere, with tiers

**Jan 2, 2027 (owner): mystery doors have no tiers now. A room's tier I and II versions turn up behind any door, its tier III ones behind a red door ([`OneCellRooms.md`](OneCellRooms.md)).**

Status: **built, all four steps** (owner Dec 4, 2026; no protocol bump: a room's tier was already on the wire, the rest is seeded).
Suite `roomtiers` (`Tools/SimTest/Tests/RoomTiers.cs`); preview `CEDTAB=1 CEDSHAPE=0 CEDROOM=1 CEDTIER=1 CEDTIERDEMO=1 [CEDWHOLETIER=1] shot.sh x celled`. Builds on hand-made rooms (Docs/CellDesigner.md), whole rooms
(`RoomWhole.cs`), content sets (Docs/CellContentSets.md) and mystery door tiers (Docs/MysteryDoors.md "Tiers").

## Goal

Every room on the grid is one of the owner's hand-made rooms. A room has a **BASE** version plus **tier I / II / III**
versions the owner edits one at a time, for variations of loot, enemies and traps.

**Contents (owner Dec 30):** every ready-made room of 2+ cells has two tier II and two tier III variants (guards, chests, some traps); the one-cell rooms have the
owner's own.

## Decisions (owner Dec 4)

- **Which rooms are hand-made:** placed pieces, **mystery rooms** (every tier) and **surprise rooms** (the boss gift room, breach Stashes,
  the Engineer's Breach). They roll from the hand-made rooms of their piece shape (`PieceShapeOfSurprise`: Ring / Chamfer = Square,
  Cross / T-hall = T, L-hall = L, long hall = Line of 4, Stash / tiny = Single). The Grid core keeps its own editor (CoreLayouts);
  mini-boss rooms are not part of this.
- **The old roll is retired:** no more random cells per slot and no YOURS % sliders. Every room rolls one of your LIVE rooms
  of its shape, by weight. A shape with no LIVE room is bare floor inside its walls (as now) until you make one.
  ROLL: YES / ROOMS ONLY on cells goes too (every cell is for rooms).
- **A tier version changes contents only:** the same walls and pits as BASE; its own chests, loot, enemies, set traps (turrets,
  lasers, spikes, slow fields, trap odds). Stored as content sets on the room's cells (`CellSet`), so the existing set code applies it.
- **Several variants per tier, weighted:** tier tabs **BASE / I / II / III** on the room; each tier holds any number of variants
  (**+** adds one copied from BASE), each with a weight. A room rolled at a tier picks one of that tier's variants for the whole room
  (all its cells together). A tier with no variants uses BASE (plus the tier's usual elites and tier-III chest).

## How it works

- **Rolling** (`CellLayouts.Plans`): `Designed` admits surprise / mystery rooms (not the core or mini-boss rooms: `RoomKind.Gatekeeper`);
  `RoomDesigns.Roll(cells, tier, roomSets)` runs for every tier; `NotOutOfRoll` / `InRoll` / `TierPlan` are gone. The old per-cell roll
  survives as `CellLayouts.OldRoll`, off in the game and on in the test suites that load the retired cells. A room's tier comes from
  `ExpansionRoom.Tier` (already on the wire).
- **A tier variant** is a `CellSet` on each of the room's cells, tagged with the tier and owned by the room (room name + variant
  number), so a cell can hold variants for several rooms. When the room rolls at tier *t*, one variant number is picked by weight and
  every cell takes its set with that number.
- **SLOTS rooms** (a pool per slot): a variant is drawn on the room as shown (the cells currently in its slots) and saved onto those
  cells; a slot that rolls a different cell has no set for that variant and keeps its BASE contents. **SETS rooms**: a variant
  belongs to one of the room's sets.
- **Cell sets the pieces use** (PLAIN / COMBAT / LOOT, from piece modifiers) stay as they are. A cell's own I / II / III sets stay as a
  fallback for a tiered room whose room has no variant on that cell.
- **Editing** (`Game/RoomTiersUi.cs`): the ROOMS tab's TIER row (BASE / I / II / III, then the tier's variants and **+**), EDIT
  / + NEW / DUPLICATE open the whole-room canvas in tier mode (`RoomWholeUi.cs`: SAVE TO ROOM refuses changed walls, pits or shifting walls),
  the variant's WEIGHT and DELETE under THIS ROOM, and COPY CODE (`LayoutFold.RoomCopyText`: the room's line, then its cells).
  A room renamed carries its variants along; a room deleted takes them off its cells. ROOMS tab SAVE saves the cells too when a
  variant changed them.
- **Editor audit** (owner Dec 5): ROOMS tab UNDO covers variant edits (`RdSnap`: the rooms plus the cells as they were); the
  whole-room canvas on a variant locks WALL / PIT / STAMP and wall, pit and shifting-wall picks, and puts BASE's walls and pits back
  if a group move or paste changes them (`CedKeepBaseShape`); SHOW BASE draws BASE's contents faint; THIS ROOM there is a tier and
  variant switcher (+, DUPLICATE, WEIGHT; switching keeps the drawing in the room, `CedWholeKeep`); the ROOMS tab draws chests and
  enemies, the variant keys show their share and a red ! (`RoomDesigns.VariantProblems`: contents in BASE's walls or pits), NEXT
  ROLLS rolls by weight (`RdRollTier`), DUPLICATE (`RoomDesigns.CopyVariant`), and the variant box shows its cover
  (`VariantCover`) with SPREAD (`SpreadVariant`: each slot's contents onto the slot's other cells or sets, fitted to their walls by
  `CellSets.FitInto`: a thing that would sit in a wall or pit, or over another trap, moves to the nearest free spot within 200 px). The whole canvas lights
  the ROOMS tab and BACK returns to the tab it came from.

## Steps (all built Dec 4)

1. **All rooms hand-made** (Core + editor): retire the old roll, the YOURS shares and ROOMS ONLY; mystery and surprise rooms roll
   your rooms; a shape with none is bare floor. Tests in `roomdesigns` / `gridrooms`; README and CellDesigner.md updated.
2. **Tier variants in data** (Core): variants on the room (tier, weight, the cells' sets), saved in RoomDesigns text and the
   generated code, the roll by tier; retire the cell-level tier tags and `TierPlan`. Tests: a tier I mystery room gets a tier I
   variant, every cell the same variant, no variant = BASE.
3. **Tier editing** (editor): tier tabs BASE / I / II / III on the ROOMS tab and the whole-room canvas, the variant list (+ from BASE,
   weight, delete), walls and pits locked on a tier tab, NEXT ROLLS showing the picked tier; previews.
4. **COPY CODE for rooms**: the ROOMS tab copies a room as its exact code (its line plus its cells and their sets), to paste here
   like the cell codes.

## Open

- Should PLAIN / COMBAT / LOOT (piece modifiers) also move to room-level variants later?

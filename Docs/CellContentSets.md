# Cell content sets

Status: **planned** (owner Dec 4, 2026). Nothing built yet; build one step at a time on "start on step N".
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
III) and a **weight**. The cell's own content today becomes its first **Plain** set, so nothing changes until sets are
added.

How a placed piece picks (my default, to confirm when building step 1):

- **Combat** modifier: a Combat set's enemies and traps.
- **Loot** modifier: a Loot set's chests (the card's chest kind still decides what kind).
- **Both**: enemies and traps from Combat, chests from Loot.
- Otherwise (plain, floor-only, One-way): a Plain set.

The pick is seeded from the cell's place on the lattice, like the layout pick, so the wire doesn't change (**no protocol
bump expected**).

## Steps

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

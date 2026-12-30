# Grid rooms: build the Expanding arena on a grid of door spots

**Nov 18: the size palette (Room, Gauntlet, Hall, Arena) and its code are gone; rooms are Grid pieces from your hand ([`GridPieces.md`](GridPieces.md)).**

Status: **built** (protocol 402; one lattice and a 3 x 2 cell core since Nov 30; 900 px cells and a 2 x 1 cell core since Dec 1; a square 2 x 2 cell core Dec 25 to 30; **2 x 1 again since Dec 30**): the lobby's **Building: Grid** switch, door spots, four sizes, host rule, bots, nodes and room chests on cells, preview `GRID=`, suite `gridrooms`. Decided with the owner on Nov 18, 2026 after a mockup
(free place / uniform grid / grid + big rooms): "the grid, with unique rooms bigger", as a new lobby switch beside Room cards, Free draw and Team vote.

## Why

- Free building gets chaotic (slivers, odd gaps, dead ends); the grid keeps every room joined to a wall on a known spot.
- A room is a spot and a size: nothing for the host to guess, and the map is easy to read and to plan on.

## Rules

| Question | Decision |
|---|---|
| The core | **Owner Dec 30: 2 x 1 cells again (1800 x 900)**, picked so a team can't camp a big hub until the boss: the 1600 x 900 hub with a 100 px free room each side, 6 door spots (2 top, 2 bottom, 1 each side), the lattice from `GridY0` 0. The core has three plans of sparse cover (owner Dec 30: Four Posts, Low Walls, Offset); the ten drawn for the square one are in `Retired/CoreLayouts2x2.txt`, and an edit file marked "2 x 2 cells" is left out, a copy kept beside it (`CoreLayoutEdits.2x2.txt`). A run saved on the 2 x 2 core starts its map again, its cost paid back (`Expansion.OldCore`). Waves are the same size however much is built (`Game.CrowdAt`). Before (Dec 25 to 30): 2 x 2 cells (1800 x 1800), "2x as tall so its more of a square". Before (owner Dec 1): 2 x 1 cells (1800 x 900), the hub with a 100 px free room each side and 6 door spots (2 top, 2 bottom, 1 each side); the ten core floor plans redrawn for it (Dec 1). Its floor is its cells' (owner Dec 2): each cell 12 x 12 squares of 72 px from 18 px in off the lattice lines, a half-square gutter between them, so it lines up with every cell (`CoreLayouts.ToWorld` puts the frame's halves in the two cells); cell floors run on over the gutters (`DrawCellFloors`); the ten plans are drawn on it in a 2400 x 1200 frame of 100-unit squares (`CoreLayouts.Sq`, `ToWorld`), redrawn Dec 1. Before: the start room grown to **3 x 2 cells (1800 x 1200)**: four free rooms round it (`Expansion.GridCore`, seeded by `TickGridCore` on a bare map, again after a map reset) with the walls between them and the start room opened (`GridCoreCuts`). They cost nothing and don't count towards the 24-room cap. Owner Nov 18: "make the core room bigger to compensate", to match the mockup; owner Nov 30: "only a 3x3 design, 9 cells total", then "make it 2x3 instead ... so the players cant just stay in the hub because of how much room they have" (the ten core floor plans redrawn for 1800 x 1200 on Nov 30, 40+ pieces each, outer node tier from 30 to 25 tiles so prize nodes stay as many rooms out). |
| Where a room goes | **One lattice** of 9-tile (900 px; 600 until Dec 1, owner: "more space in a 1 wide hallway") cells from the core's corner (`GridX0`, `GridY0`). A cell layout is drawn in a 600 frame of 50 px squares and scaled in (`CellLayouts.ToWorld`: x1.44, 18 px in from each lattice line; owner Dec 2: the walls are 36 px thick (half a square) and fill that gutter), so the walls sit in a 24 px gutter between cells and each cell has its own floor grid of 73 px squares (`Game.FloorGridAt`, `DrawRoomFloor`). Node tiers are 1800 / 3600 px out. Every cell along the outside of a wall on a lattice line is a **door spot**; a room hangs off it flush with the wall, in the first alignment that fits (a big room can sit a cell to either side). The core has 6 spots (2 top, 2 bottom, 1 each side). |
| Sizes | **Room** 6 x 6, **Gauntlet** 12 x 6, **Hall** 6 x 12, **Arena** 12 x 12 (tiles). Same rules as any room (no overlap, a door's worth of shared wall, caps). |
| Cost and build | The new wall in vectors (`Expansion.Cost`), built at once like free building; no team vote. |
| Switch | `DiffKnob.GridRooms` (flavour, **the default since Nov 18**; Docs/GridPieces.md). Room cards win over it; the lobby's row keeps the four options exclusive. |
| Off in this mode | Drawn outlines, themes, wall push, room cards. Open wall, teleporter, gate and trap still work. |
| Nodes | `Expansion.GridNodeFor`: the middle of a cell two or three rooms out (the first ring one side each); `GridChestFor`: a chest at the middle of a free cell against the new room. Claiming a node puts its chest or relic at the middle of the room ([`Nodes.md`](Nodes.md), `Expansion.NodeSpotIn`). |

## Where it lives

- `Core/GridRooms.cs`: `GridShape`, `GridOption`, `Expansion.GridCore` / `GridCoreCuts` / `GridOptions` / `GridLegal` / `GridNodeFor` / `GridChestFor`, `Game.GridRoomsOn`, `TickGridCore`, `BotGridBuild`.
- `HostExpandDraw` refuses any box that is not a `GridOptions` spot (the client UI sends the same `Msg.ExpandDraw`); `HostExpandOutline` and wall push are off.
- `Game/GridRoomsUi.cs`: the palette, door-spot marks, the ghost under the mouse (`DrawExpansionDraw`'s grid mode, like cards mode).
- Preview: `EXPANDVOTE=0 EXPANDDRAW=0,0,0,0 GRID=room|gauntlet|hall|arena [MOUSE=x,y] [EXPANDBUILT=x,y,w,h;...] Tools/Preview/shot.sh x hud`. Suite: `gridrooms`.

## Ideas for later

- Service and unique rooms (shop, Black Market, mini-boss) as grid footprints; themed rooms on the grid; an L or T footprint.

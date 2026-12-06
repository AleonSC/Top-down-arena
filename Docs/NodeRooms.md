# Node rooms: shrines and relics wait in one-cell rooms you build up to

Status: **design** (owner Dec 6, 2026). Nothing built yet. Builds on [`Nodes.md`](Nodes.md), [`RelicNodes.md`](RelicNodes.md),
the mini-boss room in [`GridPieces.md`](GridPieces.md) (`GridMiniFor`, `PlaceGridMini`) and [`CleanSlate.md`](CleanSlate.md).

## Why

Since Clean Slate, every cell's inside is placed by hand. A node is still a bare point on the grid, and when a room is built
round it, `Expansion.NodeSpotIn` moves it to the middle of its cell. That middle can be a wall, a pit or a turret in your layout.

## Decisions (owner Dec 6)

| Question | Decision |
|---|---|
| What a node is | **A sealed one-cell room** waiting on the grid, one cell out from the map, like the mini-boss room. The shrine or relic stands inside it. |
| How many wait | **One of each**: at most one shrine room and one relic room wait at a time. The next one appears once that one has joined. |
| Inside | **Your layouts + a NODE spot**: a NODE tool and a "node room" tag in the Cell Editor. The game rolls from your tagged layouts and puts the node on the NODE spot. With none tagged, the room is a bare cell with the node in the middle. |
| Joining | **Any side opens**: each side that touches a built room gets a door, so a node room can become a crossroads. |

## Steps

1. **Node rooms on the grid**: `GridNodeRoomFor` (like `GridMiniFor`): a sealed one-cell room (`RoomKind` Node, `Floating`) with
   its `MapNode` in the middle. `PlaceFloatingRooms` places one shrine room and one relic room if none is waiting (this replaces
   the ring of shrines and the 1-3 relics a cycle; the relic rolls from the cycle's faction). Ghost look on the build map and minimap. Suite `noderooms`.
2. **Joining from any side**: a piece next to a node room opens a door on every shared side. Later pieces next to it open more.
3. **NODE spot + node room tag** in the Cell Editor (tool, inspector, save line, problems check: a node room needs exactly one NODE
   spot on clear floor). A node stands on its room's NODE spot. Drop `NodeSpotIn`'s move to the middle of the cell.
4. **Old saves, README, CODEMAP, previews**: an old save's loose nodes stay where they are. Before/after renders.

## Open (first guesses)

- Placement: the closest free cell to the map that isn't next to the waiting mini-boss room.
- A layout's ENEMY spots in a node room stay asleep (no guards) unless asked.

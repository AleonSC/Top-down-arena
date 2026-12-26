# Node rooms: shrines and relics wait in one-cell rooms you build up to

**Dec 26 (owner): relic and shrine rooms are cards you place ([`BuffRooms.md`](BuffRooms.md)); none wait on the map. Their jobs and NODE spots stay, and buff rooms use them too.**

Status: **built** (owner Dec 6, 2026: steps 1-4; no protocol change: `RoomKind.Node` is a new value of a byte already sent). Suite `noderooms`. Builds on [`Nodes.md`](Nodes.md), [`RelicNodes.md`](RelicNodes.md),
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

## Built

- **Step 1**: `Expansion.GridNodeRoomFor` (GridPieces.cs; `WaitingRoomFor` is shared with the mini-boss room) places a sealed
  one-cell `RoomKind.Node` room one cell out from the map, touching nothing of it, its `MapNode` in the middle. `Game.PlaceNodeRoom`
  (ExpansionGame.cs), from `PlaceFloatingRooms` each new boss cycle, places a shrine room and a relic room unless one of that kind waits
  (`NodeRoomsWaiting`); the relic is `Relics.NextOfFaction`. The first cycle's ring of shrines and the 1-3 relics a cycle are gone.
  Look: the room's tint is `NodeRoomInk` (shrine green), no floating mark (the node is the mark); named "Shrine room" / "Relic room".
- **Step 2**: a floating room already takes a door to every room touching it. `Expansion.OpenNodeRooms` (host, from
  `BroadcastExpansion`) turns a node room a piece has reached into a plain built one (`Floating` off): its node is claimed and its
  other sides take door spots. Bots build toward it (`BotCardGoal`: any sealed room but a mini-boss's). Its cells take set traps (`RoomTraps.Eligible`).
- **Step 3**: `CellLayout.Node` (x, y; save line field 17, the code fold, turns, mirrors, STAMP / ROLL, whole rooms), the Cell Editor's
  NODE tool (N, BUILD row; base-only on a tier variant), its problem (in a wall, a pit or within 50 px of the edge). `RoomDesign.Node`
  (`node`, `relic` or `shrine` at the end of its line; the ROOMS tab's JOB: PIECE / NODE / RELIC / SHRINE row, one-cell rooms only; RELIC and SHRINE, owner Dec 13: `RoomDesign.NodeFor`, a waiting node room keeps its node's kind in `ExpansionRoom.Mini`): a node room's problems (one cell,
  a NODE spot), `RoomDesigns.Roll(..., node)`: pieces never roll one, node rooms only those. `Expansion.NodeSpotIn` stands a shrine or
  relic on its cell's NODE spot (`CellLayouts.NodeSpot`), waiting or joined.
- **Step 4**: README, CODEMAP, Docs/Nodes.md, Docs/RelicNodes.md; an old save's loose nodes keep working as before.

## Open (first guesses)

- Placement: the closest free cell to the map that isn't next to the waiting mini-boss room.
- A node room's cell plants no ENEMY spots and holds no CHEST spots (the node is its prize); say if it should have guards.

# Room building, part 2: breaches, portals and fittings

Status: **steps 1-2 built** (breach spawns, no protocol change; buyable portals, protocol 261); step 3: the shutter gate built (protocol 274); the other fittings on hold. Owner picked these three on Nov 10, 2026. Builds on [`VectorBuilding.md`](VectorBuilding.md) and
[`FloatingRooms.md`](FloatingRooms.md) (all built).

## Why

- Bots die around wave 14-21 in Expanding vs 26+ in Classic, and most of it is the **map's shape** (long hallways, dead ends, enemies spread out), not the head count.
- Rooms are plain boxes plus random cover: drawing one is a size choice, not a tactical one.
- At ~0.85 rooms a round the map fills by wave ~25 of 50; after that vectors have nothing to buy.

## 1. Breach spawns

**Since Jan 2 2027 a wave has only one breach** (`Breaches.Count`, owner), however big the map: where this says several, read one. Its 3x enemies
(`Breaches.Flood`) keep to the usual alive cap (it was 1.5x that): they come in steadier, and the frame rate holds.

- Enemies spawn at **breaches**: glowing cracks on outer walls (not random spots). A few open each wave, weighted to long outer walls and dead ends.
- Compact builds and loops have less outer wall, so fewer breaches: the shape you draw decides where fights happen.
- Breaches telegraph 1.5 s before spawning (readability, Docs/EnemyReadability.md).
- Ties to the existing cost rule (new wall length): outer wall is both what you pay for and where the danger comes from.

### Built (step 1)

- `Core/Breaches.cs`: every 100 px of outer wall (a wall with a connected Combat or Floor room on one side only, 70 px off its ends) is a spot;
  weight 1, +1.5 in a dead end (one door). `CountFor`: 2 + 1 per 3 built rooms, max 6, 400 px apart. Seeded from the wave and the map's
  boxes, so every machine works out the same breaches: **no wire change**.
- Spawns: `SpawnEnemy` and `SpawnSquadAt` use `BreachSpot` (a breach 350 px from every player when there is one, else the farthest;
  45-85 px inside it). Squads face into the map and a Pincer comes in together. Designed waves keep their own spawn points.
- The first spawn waits `Breaches.Telegraph` (1.5 s) while the barriers flicker up (`BreachAge`, every game).
- Look (`Game/BreachLook.cs`, owner: "a holographic red barrier indicating you can't pass it"): the wall torn dark with glowing jagged
  ends, a red field that scans out from the middle and flickers while it opens, scrolling scanlines, bright edges, emitter posts, a glitch
  now and then, a halo, a ripple and flare as you walk up, three chevrons on the floor pointing in; a red dash on the minimap.
- Not done: a sound for a breach opening; balance against the bot report (`vecbal`) is in the PR notes.

## 2. Buyable portals

- A new draw-screen mode, **Link**: click two rooms to propose a portal pair. Voted like a room; cost ~ 8 vectors + 1 per 2 tiles of walking distance saved.
- Reuses the Wings portals (`Rooms.Portals`, `PortalHop` corner-graph links, cooldown, look); players and bots use them, enemies don't (steering for enemies uses a graph without the portal links).
- Fixes "too linear" on big maps and gives a late-game vector sink. Cap: 3 pairs.

### Built (step 2, protocol 261)

- `PortalLink` (two grid spots) in `Game.Links`, synced after the openings in `Msg.ExpandState`; proposed with `Msg.ExpandLink` as a
  `RoomKind.Link` proposal (X, Y = one end; W, H = to the other), built at once from the proposer's stash (no vectors); `Msg.ExpandUnlink` dismantles a pair in a build round and returns the teleporter to the dismantler's stash.
- `Expansion.LinkFits` (the old vector price is gone): refused unless the pair saves
  6+ tiles, each end is in a connected room 90 px off its walls, clear of cover, 150 px from doors and 250 px from other portals; 3 pairs max.
- `Expansion.Build(rooms, cuts, links)` turns links into `World.Portals` (each end faces its room's middle), so the Rooms arena's portal
  code does the rest: you and bots step through (`RoomsPortal`), steering routes through them, `DrawPortal` and the minimap draw them.
- Draw screen: a **PORTAL** key (`expLinkMode`), built pairs and proposals as rings with a dashed line; proposal cards say "PORTAL PAIR"
  and the tiles saved. `BestLink` (one clear spot per room, the pair saving the most walking) is used by previews and tests.
- Previews: `EXPANDVOTE=6 EXPANDDRAW=0,0,0,0 EXPANDLINK=1` (draw screen), `EXPANDMAP=6 EXPANDPORTAL=1` (in the arena).
- **Wall portals (Nov 18, protocol 400)**: like the classic arena's edge gates, each end now goes on a room's **outer wall** (grid spot,
  `Expansion.OuterWall`/`WallSpot`) and turns `LinkHalf` (100 px) either side of it into the portal: `WorldPortal.Half`/`Wall`, touching it
  (`World.PortalExitFor(at, r)`, `WallHop`) sends you out of the partner wall, your place along it turned with the walls. Enemies steer to its
  mouth (`MouthA`/`MouthB`, 50 px in) and then walk into the wall (`LayoutDef.Mouths`, `SteerDir`). Breaches skip a portal's wall. Look:
  `DrawWallPortals` (RoomsLook.cs, after the walls); draw screen and minimap: a bar along the wall. Older saves' floor pairs stay floor portals.
- Fixed with it (step 1): a squad coming through a breach formed up with its back row in the wall or past a corner (a wave got stuck);
  it now forms 80 px further in and stays inside the room.

## 3. Room fittings

- Spend vectors to fit one feature into a built room (one per room, proposal + vote):
  - **Turret nest**: a weak auto-turret on a pedestal (enemies can break it; rebuilt next round).
  - **Healing well**: slow regen while standing in it, shuts off while you shoot.
  - **Trap floor**: a strip that slows and burns enemies.
  - **Shutter gate**: a door the team can close for 8 s (cooldown 30 s) to split a crowd.
- Gives late-game use for vectors and turns rooms into planned defensive spots.

### Built (step 3, protocol 274): the shutter gate only

- Owner, Nov 11: "only do the door for now", the **Laser grid** look (B in `Docs/Mockups/room-fittings.html`). Turret, well and trap
  are on hold: none of the mockup's looks fit, so they need new directions first.
- `Core/Gates.cs`: a `RoomKind.Gate` proposal (`Msg.ExpandGate`, X, Y = the door, W = 1 for a vertical wall), 8 vectors, voted like a room;
  plain doors only, one each, 6 at most. `GateFits` sync after the portal pairs in `Msg.ExpandState`.
- Using it: G (the Take item key) within 150 px: `Msg.GateUse`; the host shuts it for 8 s with a 30 s cooldown and sends `Msg.GateState`;
  every game runs the clocks down. Shut, it's a wall to everyone (`PushOutOfGates` in `PushOutOfSolids`, back out the side you came from);
  shots pass. Steering routes round a shut gate (`SteerLayout`: the active plan plus a wall per shut gate, one copy per set of shut
  gates, its corner graph built once), so enemies and bots take another door; with no other way they wait at it.
- Look (`Game/GateLook.cs`): emitter posts at the door's ends, seven red beams filling the doorway in 0.4 s, a red field, a timer bar
  that empties, flicker in the last 1.5 s, a recharge arc on the posts; the hint pill by it; Gate mode on the draw screen (gold squares on
  the doors that can take one), its card and a red bar on the minimap.

## Build steps

1. Breach spawns (spawn rule, telegraph look, steering from breaches, `expand` tests, bot balance report `vecbal`).
2. Buyable portals (`RoomKind.Link` proposal, sync, portal build into `World`, look on map and minimap). Protocol bump.
3. Room fittings (kinds, proposal, host logic, looks, mockups to pick from first). Protocol bump.

## Open questions (defaults in bold)

- Breaches on boss waves? **No: fixed boss arena.**
- Can enemies break fittings? **Turret yes; the rest no.**
- Do portals count toward the room cap? **No: their own cap of 3.**

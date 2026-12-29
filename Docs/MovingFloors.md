# Moving floors

Status: **built** (steps 1-5) (Dec 4, 2026; owner picked the scope the same day). Code: `Core/MovingFloors.cs`, hooks in
`Core/Pits.cs`; suite `movingfloors`. A floor's pose comes from `Game.TrapClock`, like a shifting wall's; only a crumble is sent
(`Msg.FloorCrumble`, protocol 607).

## Owner's decisions (Dec 4)

- All three kinds: **platforms** over pits (ride them), **retracting floors** (slide or shrink away, opening the void),
  **crumbling floors** (drop away a moment after you step on them, then come back).
- Floors and pits are **customizable** in the editors (shape, size, motion, kind).
- Enemies cross them all (Dec 29; until then they never walked onto one): a floor that stands still is ground to them, a crumbling one
  they run over, one that moves they ride.

## How it works

- A **moving floor** is a `ShiftWall` shape and motion (base shape RECT / OCTAGON / DIAMOND; SLIDE / SPIN / MORPH on one beat)
  plus a `FloorKind`, in `World.Floors`. Where it covers a pit there is ground.
- **The void** is a pit no floor covers now (`Game.VoidAt`). Falling asks it (players `PitLocal`, enemies `PitEnemy`).
- **Riding**: a PLATFORM carries a body whose middle is on it over a pit, slid, turned and stretched with it (`CarryOnFloors`;
  your own game moves you, the host its enemies). A RETRACTING floor carries no one: it moves out from under you.
- **Bridges** (`Core/Bridges.cs`, suite `bridges`): a floor that stands still is ground to walk on, a crumbling one too. Steering
  sees the pits with every bridge cut out (`Game.RoutePits`), with a steering spot off each of its ends (`Bridges.Spots`), so enemies
  and bots find their way over; a pack crowding over one never pushes its own off the edge (`CrowdStep`, Pits.cs).
- **Crumbling bridges**: nobody steps onto one that shakes or is gone (`Game.WalkPits`): they wait at its edge until it's back. An
  enemy runs over it (at least `BridgeRun`, 240 px/s) and makes it; one slowed or held up falls with it (`StandPits`: it can still walk off
  while it shakes).
- **Riding** (`Core/Ferries.cs`, suite `ferries`): where a floor that moves comes to rest against the ground is a DOCK: a steering spot, and a
  `Ferry` between any two of a floor's docks, taken where that beats walking round (`GoalCosts`; a wait and the ride count as walking time).
  Enemies wait at the dock, walk onto a PLATFORM once it's in, wait at the side they get off at, and walk off when it's in there. A
  RETRACTING floor carries no one: they run over it, only setting off while it rests long enough. A floor that never comes against
  ground has no docks, so nobody walks onto it.
- **Bots** (Dec 29, `Game.BotSteer`, suite `botferries`): the same docks and ways, fighting or walking between waves. They stand still while
  they wait unless there's something to dodge, count a floor under them as ground (`PitDanger`), and always ride on to get off, unless
  their target rides too. They run over a retracting floor at their own speed (`BotFerryPace`), so one that's too quick for them isn't
  on their route.
- **Walking**: otherwise an enemy (and a bot) on the ground treats the rest of every pit as a wall; one
  already on a floor that moves keeps to it (only the void counts, `HolesFrom`).
- **Safe ground** (where a fallen player lands) is always real ground, never a floor.

## Steps

1. **Core** (built): `MovingFloor`, `VoidAt`, carrying, walking rules; suite `movingfloors`.
2. **Crumbling floors** (built): the host starts a crumble when anyone stands on one (a player up, an enemy that doesn't hover):
   it shakes `CrumbleShake` (0.7 s, still ground), is gone `CrumbleGone` (2.5 s, void), then comes back and can go again
   (`TickCrumbles`, `crumbleAt`, `FloorShaking`/`FloorGone`); `Msg.FloorCrumble` sends the clock it began at, so every machine
   drops it together; a map reset brings them all back. Bots never step onto one that shakes.
3. **Look** (built, `Game/MovingFloorLook.cs`; owner picked HOLOGRAM on Dec 4 over STONE SLAB and FLOOR TILE): the walls' Slate
   hologram laid flat with drifting scanlines and a cyan rim, its shadow on the pit's bottom (parallax), the GHOST of the next pose;
   in the 3D view a slab with sides over the pit's real shaft (`Views/ThreeD/ThreeDFloors.cs`);
   RETRACTING a red dashed edge; CRUMBLING cracks, a shake that grows, a sink away down the shaft, then a faint outline until it's back.
   Preview `FLOORCELL=1 [FLOORAT=<s>] ZOOM=1.6 EXPANDMAP=0 GRIDCORE=1 NOOFFER=1 shot.sh x hud 1 0 1`.
4. **Cell Editor** (built): `CellLayout.Floors`, each a kind then a shifting wall's row (`FloorRows`); the PIT tool's DRAW PIT /
   MOVING FLOOR; a selected floor's inspector: SPOT, KIND (PLATFORM / RETRACTING / CRUMBLING) and the shifting walls' motion panel;
   on the canvas dashed in its kind's colour, playing its motion, dragged or its slide handle dragged; right click removes it. Saved as
   the CellLayoutEdits.txt line's 15th field and COPY CODE (`Floor(...)`), turned and mirrored with the cell, carried by pick / turn /
   flip / paste / stamps and whole rooms (SAVE TO ROOM cuts each into the cell holding its middle); built into `World.Floors`
   (`FloorRows.AddCell`). Problems: not over a pit, or moving out of the cell. Preview `CELLED=0 CEDFLOOR=1 [CEDSEL=Floor CEDSELIDX=0]
   shot.sh x celled`.
5. **Boss arenas and the Grid core** (built Dec 4): core piece kind 11 (`CoreLayouts.Floor`: {11, floor row...}, the row as a cell's)
   drawn with the FLOOR tool in the Grid Core and Boss Arenas tabs (KIND key, then the shifting walls' motion panel under the plan; the
   selected floor's kind key by its name). Built into `BossArenaPlan.Floors` (`ActiveFloors` while the arena is up) and the core's
   `World.Floors` (`FloorRows.AddCore`). Problems: not over one of the plan's pits (`FloorRows.PieceProblem`), or its sweep leaving the
   box. A crumble's state is forgotten when the floors in play change (`CrumbleSync`). Previews `CEDTAB=4 ARENADEMO=1 ARENAFLOOR=1
   CORETOOL=13 shot.sh x celled`, `BOSSARENA=0 ARENADEMO=1 ARENAFLOOR=1 ARENAZOOM=1.4 CAMAT=875,260 shot.sh x hud`.
   The hub's floor plans have no pits, so no floors there.

# Shifting walls

Status: **built** (Dec 3, 2026; owner picked the scope and rules from the mockup the same day, all five steps built the same
day). Code: `Core/ShiftingWalls.cs` (poses, push-out, hooks, pinned rule, bot danger), `Game/ShiftingWallLook.cs` (slab and
GHOST), `Game/ShiftWallPanel.cs` (the motion panel and canvas drawing); suite `shiftwalls`. The minimap and build map draw them at their pose (`DrawMinimapShifts`, RoomsLook.cs). Gaps closed (Dec 4): **boss arenas** (a SHIFT WALL drawn in an arena stands while it is up: `BossArenaPlan.Shifts`, `Game.PlanShiftsNow`;
the tab's motion panel; `BossArenas.Problems` counts the whole sweep), **whole rooms** (SAVE TO ROOM cuts each into the cell holding
its base box's middle, cell-local; opening the set brings them back: `RoomWhole.Split`/`Compose`) and the **Hunt Hub** tab (a hub plan's
own list, `LayoutDef.Shifters`, the HubLayoutEdits.txt line's fifth field, folded and COPY CODE; built while that plan is the hub's).
Still: the Grid Core's and boss arenas' problem checks use the box round a wall's whole sweep (a spinning bar can be flagged near a lane
it never touches). Previews (gaps): `CEDTAB=4 ARENASHIFT=1 CORETOOL=12 shot.sh x celled`, `CEDTAB=2 HUBID=1 HUBSHIFT=1 shot.sh x celled`. Previews: `SHIFTCELL=1 [SHIFTAT=<s>] EXPANDMAP=0 GRIDCORE=1 NOOFFER=1 shot.sh x hud 1 0 1`, `CEDSHIFT=1 CEDSEL=Shifter CEDSELIDX=0
[CEDSHIFTAT=<s>] shot.sh x celled`, `CEDTAB=3 COREDEMO=1 CORETOOL=13 shot.sh x celled`. Mockup: `Docs/Mockups/shifting-walls.html` (approximate HTML, not the real draw code;
live copy https://claude.ai/artifact/53DbD5QjSbTgTRDSokfgAx).

## What it is

A **shifting wall** is a wall you draw in an editor that has **motion properties**. A wall has a **base shape**, plus any mix of
three switches:

| Property | Settings | Each beat |
|---|---|---|
| **SLIDE** | DIR (↔ across / ↕ up-down), DISTANCE | moves to the other end of its track |
| **SPIN** | STEP (45 / 90 / 180 / 360°) | turns one STEP about its middle |
| **MORPH** | up to 4 more stops, each a shape + W × H | changes into the next stop (then back to the base) |

- **Base shape**: RECT, OCTAGON or DIAMOND, W × H. All three are one 8-corner shape (a box with cut corners), so any shape
  morphs into any other.
- **One beat per wall**: MOVE (s), PAUSE (s), EASE (LINEAR / SMOOTH / SNAP), OFFSET (s). Each beat is PAUSE, then MOVE, with
  every switched-on property taking one step together. OFFSET staggers walls that share a timing.
- A wall with no property switched on is a still wall. A still OCTAGON or DIAMOND is still a shifting wall in the data, because
  the old walls are boxes only.

## Owner decisions (Dec 3)

- **Scope: all three properties** in the first build (SLIDE, SPIN, MORPH, with the OCTAGON and DIAMOND shapes).
- **Pinned: hurt + pop.** A moving wall that pins a player against another wall deals 15 damage and pops the player to the
  nearest free spot. Enemies get the same rule.
- **Cue: GHOST only.** A dashed gold outline of the wall's next pose shows for the last 0.6 s of each pause. There's no floor
  track (RAILS) and no special colouring (TRIM): moving walls look like the other walls.
- **Editors**: the motion panel goes in the Cell Editor's wall inspector, and in the other wall editors (Grid Core, Boss Arenas and
  Hunt Hub tabs). The ROOMS tab shows the cells' walls moving.

## How it fits the code

- **Kept apart from `Solid`.** The static walls (`LayoutDef.Solids`, `SolidGrid`, the steering corner graph) stay boxes and
  discs, untouched. Shifting walls are their own list, built from the rooms like `RoomTrapList` (`RoomTraps.cs`): the same on
  every machine and rebuilt when the rooms change.
- **Pose from `TrapClock`**, the clock the cell lasers and spike plates already share, so every player sees the same pose with
  no per-frame message. Cells are code, so **no protocol bump** is expected. The `IdsHash` covers nothing new.
- **Hooks** (each one asks the shifting walls after the static walls):
  - walking: `PushOutOfSolids` (players and enemies), then the pinned check (host);
  - shots: `SolidStops` (the 8-corner test, sparks on the wall);
  - sight: `RoomFog.Blocked` (fog, turret sight, `TurretLaserEnd`);
  - steering: enemies don't plan round them (the corner graph is static). They're pushed like players, and
    `SegBlocked` ignores them.
- **Data**: a new `CellLayout.Shifters` (`int[][]`, each a wall: x, y, w, h, shape, move, pause, ease, offset (ms), slide
  dir + distance, spin step, then the morph stops as shape, w, h triples). It goes in the CellLayoutEdits.txt line and in
  `LayoutFold` / fold.py. Core and hub plans get the same list.

## Steps

1. **Core**: `Core/ShiftingWalls.cs` (`ShiftWall`: the base shape and properties, `PoseAt(clock)`, the 8-corner `PushOut`,
   `Inside`, `SegBlocks`); `CellLayout.Shifters` plus its text and fold; the list built from the rooms; the walking, shot and
   sight hooks; the pinned rule (15 damage, pop to free floor, players and enemies); test suite `shiftwalls`.
2. **Look**: draw them with the wall look (`RoomsLook.cs` style) at their pose, plus the GHOST outline; the minimap and build
   map draw the current pose; a `Tools/Preview` shot.
3. **Cell Editor**: the wall inspector gets SHAPE (base, W, H), MOTION (SLIDE / SPIN / MORPH switches with their settings, MORPH
   stops) and BEAT; the canvas plays the motion with ghosts and a drag handle for the slide's end; the problem check flags
   a wall that sweeps over a door lane, the chest spot or a slot.
4. **Rooms, Grid Core, Hunt Hub**: the same panel in the core and hub wall tools; the ROOMS tab's room view and TEST LAYOUT
   play the motion; README section.
5. **Bots** (optional, built: `ShiftDanger` in BotBrain's step scoring): a bot keeps out of a wall's sweep while it moves (`BotTerrain.cs` danger), so bots don't get pinned.

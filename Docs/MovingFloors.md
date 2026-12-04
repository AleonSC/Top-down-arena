# Moving floors

Status: **step 1 of 4 built** (Dec 4, 2026; owner picked the scope the same day). Code: `Core/MovingFloors.cs`, hooks in
`Core/Pits.cs`; suite `movingfloors`. No wire change: a floor's pose comes from `Game.TrapClock`, like a shifting wall's.

## Owner's decisions (Dec 4)

- All three kinds: **platforms** over pits (ride them), **retracting floors** (slide or shrink away, opening the void),
  **crumbling floors** (drop away a moment after you step on them, then come back).
- Floors and pits are **customizable** in the editors (shape, size, motion, kind).
- Enemies never walk onto a moving floor; one shoved onto it stands there and rides it.

## How it works

- A **moving floor** is a `ShiftWall` shape and motion (base shape RECT / OCTAGON / DIAMOND; SLIDE / SPIN / MORPH on one beat)
  plus a `FloorKind`, in `World.Floors`. Where it covers a pit there is ground.
- **The void** is a pit no floor covers now (`Game.VoidAt`). Falling asks it (players `PitLocal`, enemies `PitEnemy`).
- **Riding**: a PLATFORM carries a body whose middle is on it over a pit, slid, turned and stretched with it (`CarryOnFloors`;
  your own game moves you, the host its enemies). A RETRACTING floor carries no one: it moves out from under you.
- **Walking**: an enemy (and a bot) on the ground treats every pit as a wall, so it never walks onto a floor; one already on a floor
  keeps to it (only the void counts, `WalkHole`) and can walk off where the floor touches ground. Steering routes round pits.
- **Safe ground** (where a fallen player lands) is always real ground, never a floor.

## Steps

1. **Core** (built): `MovingFloor`, `VoidAt`, carrying, walking rules; suite `movingfloors`.
2. **Crumbling floors**: the host starts a crumble when someone stands on one (shake, drop, back after a while), sent to clients
   (a protocol bump); bots keep off a shaking floor.
3. **Look**: a stone slab over the pit depths with its shadow below (parallax), the GHOST of the next pose, crumble shake and
   fall; picked from `Tools/Preview` renders.
4. **Editors**: a FLOOR tool in the Cell Editor (and boss arenas, Hunt Hub) with KIND PLATFORM / RETRACTING / CRUMBLING and the
   shifting walls' motion panel; floors saved with the cell, turned and mirrored with it; boss arena floors (`ActiveFloors`).

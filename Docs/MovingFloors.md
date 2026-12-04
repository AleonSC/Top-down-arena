# Moving floors

Status: **steps 1-3 of 4 built** (Dec 4, 2026; owner picked the scope the same day). Code: `Core/MovingFloors.cs`, hooks in
`Core/Pits.cs`; suite `movingfloors`. A floor's pose comes from `Game.TrapClock`, like a shifting wall's; only a crumble is sent
(`Msg.FloorCrumble`, protocol 607).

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
2. **Crumbling floors** (built): the host starts a crumble when anyone stands on one (a player up, an enemy that doesn't hover):
   it shakes `CrumbleShake` (0.7 s, still ground), is gone `CrumbleGone` (2.5 s, void), then comes back and can go again
   (`TickCrumbles`, `crumbleAt`, `FloorShaking`/`FloorGone`); `Msg.FloorCrumble` sends the clock it began at, so every machine
   drops it together; a map reset brings them all back. Bots never step onto any moving floor (they walk round pits).
3. **Look** (built, `Game/MovingFloorLook.cs`; owner picked HOLOGRAM on Dec 4 over STONE SLAB and FLOOR TILE): the walls' Slate
   hologram laid flat with drifting scanlines and a cyan rim, its shadow on the pit's bottom (parallax), the GHOST of the next pose;
   RETRACTING a red dashed edge; CRUMBLING cracks, a shake that grows, a sink away down the shaft, then a faint outline until it's back.
   Preview `FLOORCELL=1 [FLOORAT=<s>] ZOOM=1.6 EXPANDMAP=0 GRIDCORE=1 NOOFFER=1 shot.sh x hud 1 0 1`.
4. **Editors**: a FLOOR tool in the Cell Editor (and boss arenas, Hunt Hub) with KIND PLATFORM / RETRACTING / CRUMBLING and the
   shifting walls' motion panel; floors saved with the cell, turned and mirrored with it; boss arena floors (`ActiveFloors`).

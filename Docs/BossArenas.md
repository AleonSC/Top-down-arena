# Boss arenas

Status: **built** (Dec 3, 2026: steps 1-4). Data and editor in `Core/BossArenas.cs`, `BossArenaEdits.cs`, `Game/BossArenaEditorUi.cs`; in game `Core/BossArenaGame.cs` and `BossBeam.cs` (protocol 606: the layout byte's 0x40 bit); boss patterns read `BossLo`/`BossHi`; test `bossarenas`. Dec 4: the last gaps closed (see "Gaps closed"). Every arena is still plain: draw them in the Cell Editor.

## What the owner asked

- **Each boss gets its own arena.** The boss wave's beam-in (`BossBeam.cs`) takes the team to that boss's arena, not to the hub.
- **Editable in the Cell Editor**, in a **BOSS ARENAS** section next to GRID CORE: one plan per boss, with the same tools as the
  Grid Core tab (walls, pillars, crates, pits, set traps, chests; the loot and sleeper pieces retired Dec 4) and COPY CODE.
- **Plain rooms to start.** Every arena starts as an empty box; the owner draws them.
- **Size in any direction.** Each arena's box can grow (or shrink) on each side: left, right, top and bottom, each on its own.

## The bosses (12)

Colossus, Devourer, Dual Reaper, Duelist, Eclipse, Hive Queen, Lich, Reaper of Dawn, Reaper of Dusk, Singularity, Storm Herald,
Warden. Reaper of Dawn and Reaper of Dusk fight together as the Twin Reapers, so they share one arena.

## How it fits the code

- **Where the fight is now.** A boss wave plays in the hub: the 1600 x 900 box (`Game.Width`, `Game.Height`) with the boss cycle's
  floor plan (`ActiveLayout`). On a Grid run the rooms come down and the core's plan stands in the hub.
- **An arena is a box round the hub.** Each arena has four margins (left, right, top, bottom) added to the hub's 1600 x 900, so its
  box is `(-left, -top)` to `(1600 + right, 900 + bottom)`. All margins at 0 gives today's hub. The arena keeps the hub's middle as its
  anchor, so bosses that aim for `Width / 2, Height / 2` still fight near its middle.
- **The arena's plan** takes the place of `ActiveLayout` while its boss is up: its walls, crates, pits and traps.
  `ArenaMin` / `ArenaMax` give the arena's box, so clamps, spawns, `RandomInArena` and the edge walls follow it.
- **Risk.** About 90 places use the fixed `Width` / `Height` straight (bosses' patterns, edges, camera limits). A big margin on
  one side can leave a boss pattern off-centre or put a spawn outside. Step 3 sweeps them and moves the ones that mean "the arena" to
  `ArenaMin` / `ArenaMax`.
- **Data.** `BossArenas.cs`: one `BossArena` per boss (the boss, the four margins, `Pieces` in the Grid Core's piece kinds and units:
  100 a square). There's a BossArenaEdits.txt file plus a `LayoutFold` entry (SAVE in the Unity editor writes it into the code),
  and COPY CODE.
- **Network.** The arena follows from the boss on the wave, which every machine knows. It needs no new message unless the margins
  are sent; they're code, so the `IdsHash` covers them. Expect no protocol bump.

## Steps

1. **Data + editor**: `BossArena` (12 plain boxes), the BOSS ARENAS tab (boss list, the four margin steppers with drag handles on
   the canvas edges, the Grid Core tools, COPY CODE, SAVE, TEST); suite `bossarenas`.
2. **In game**: the beam-in lands the team in the boss's arena; its plan and box are the arena while the boss is up; back to the
   map after the boss falls.
3. **Sweep**: move the boss code that means "the arena" from `Width` / `Height` to `ArenaMin` / `ArenaMax`, so a stretched arena
   plays right; camera limits, minimap.
4. **README** and previews.

## Owner decisions (Dec 3)

- **Every mode**: Quick Play, Campaign, Grid runs and Boss Hunts all fight each boss in its own arena.
- **After the boss**: each player beams back to the spot they left.
- **Size cap**: 800 px a side at most (up to 3200 x 2500).
- **Twin Reapers share one arena**: 11 arenas in all.

## Gaps closed (Dec 4)

The boss things still on the hub's fixed box now follow the arena's (`BossLo`/`BossHi`); with no arena up (or all margins 0) they
are exactly as before (RenderCheck IDENTICAL).

- **Warden**: the riot doors sit on the arena's walls, spread along them as in the hub (`RiotDoorAt`, `RiotDoorInward`; the hub's
  `RiotDoors` scaled into the box by `InBossBox`, LateGame.cs); the riot's rioters, the guards, the searchlight's Riot Shields and
  Taser Guards come in through them; the doors' look, the gas barrage's patterns and the searchlight's start (110 px under the
  arena's top) follow; the last stand's dark covers the arena.
- **Eclipse**: the Umbra's dark covers the arena; its three sunspots are spread over it.
- **Storm Herald, Devourer, a phase change**: the Supercell's sky, rain and wind streaks (as much to the square), the Ravenous tint
  and the stage-shift pulse cover the arena's box (the camera never shows past its walls).
- **Hive Queen**: the Honeycomb's floor covers the arena's box (`HiveCells`, on the hub's grid; every machine knows the box, so the
  cells sent by index match).
- **Others**: the Dual Reaper's pillars stand in the arena's corners; the Duelist's teleport spot (`FarFromPlayers`) is picked in
  its box; the Colossus's rings are drawn out to its box.
- **Left on the hub's middle** (owner's call): bosses' hover goals and the Warden's cross-dash plants.
- Preview: `BOSSARENA=<i> ARENADEMO=1 ARENAZOOM=0.55 CAMAT=700,450 ARENABOSS=<phase> shot.sh x hud 5 1 2` (Warden 10 2, Queen 5 1,
  Eclipse 4 2).

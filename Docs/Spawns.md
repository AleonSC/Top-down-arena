# Spawns: gates, portals and surges

**Status: built** (protocol 303; singles through scattered gates since Dec 12, below; flank portals, unused since then, deleted Dec 30). Code: `Core/SpawnGates.cs`, `Core/SpawnPortals.cs`, `Core/TimedWaves.cs`, `Game/SpawnPortalLook.cs`; test suite `portals`; preview `PORTALS=1 Tools/Preview/shot.sh portals hud 8`.

Before this, each single enemy picked its own random edge spot, so a wave felt like a steady drip from everywhere.

## The owner's picks

1. **Directional bursts**: singles come in groups from one spot instead of one by one.
2. **Flank spawns**: now and then a burst comes from behind the party (gone since the scattered singles).
3. **Shootable portals**: each burst comes through a portal; shoot it closed to cancel the rest.
4. **Surge rhythm**: the wave's arrivals come in three surges with lulls between them.

Decisions: a sealed portal cancels its cargo **and pays out** (coins in the Expanding arena, score everywhere);
surges are **felt only** (no banner or sound).

## How it works

- `TickTimedSpawn` works out how many enemies are due (`TimedWaves.Share`) and how many fit under the alive cap, then
  `TickPortalSpawn` opens a portal once a whole burst is due (or after 4 s with nothing open). Squads, Nests and
  bosses skip portals. Not on breach waves (the breaches are the way in) or any wave that isn't timed.
- A portal (`EnemyType.SpawnPortal`) is an enemy with no AI: it appears (0.3 s), opens (1 s), lets one enemy
  out every 0.35 s, then closes (0.45 s) and is removed with no reward. Frozen, caged or held, it pauses.
- Spots come from `SpawnSpot` (the same rules regular spawns use), at least 160 px from players, and `SpawnPortals.Clearance` (60 px) clear of walls, pillars, props and the edge (`ClearOfWalls`, `PortalFits`: a gap too narrow is skipped).
- The surge curve: the old ramp/plateau/taper times a pulse that is 1 at each surge (20%, 48%, 76% of the window,
  ±8%) and 0.4 between them. More portals may be open during a surge (3 vs 2).
- Look (`SpawnPortalLook.cs`): a digital "loading" gate; in a surge its `Winding` is on (set in `TickPortals`) and the ring chases faster; shot closed it sends `FxKind.PortalSeal` (a white flash, the ring blown apart; protocol 334).
  A squad's in the 3D view is the **Breach Hatch** (`FloorShaftLook.cs`, owner's pick, Dec 30): steel petals over a lit shaft; shot closed, the petals blow off.
  A member stands where it will land (`SquadLanding`, up to 100 px out) and spawns in over `SquadHop` (1.1 s) while its look hovers out of the hatch to there (`HopBegin`); the hatch stays open `SquadLinger` (0.6 s) after the last.
- Wire: no new fields. `Phase` (0 opening, 1 emitting, 4 closing, 5/6 a squad's) and `Facing` ride the enemy snapshot;
  clients time the opening and closing from when they saw the phase change.

## Spawn audit (built)

The audit's findings and the owner's picks (all built; code `Core/SpawnRules.cs`, `Game/SquadWarnLook.cs`, suite `spawnrules`):

1. **Safe distance**: squads and edge/gate singles had no distance from players (portals 160 px, Rooms 350 px). Now 300 px
   for every regular spawn (`SafeSpot`, 8 tries then the farthest), squads 300 + 30 px a member; downed players count too.
2. **Squad warning**: squads (70% of waves 1-12) came in with only the 0.9 s ghost. Now a `FxKind.SquadWarn` marker and a
   1.5 s spawn-in, with a double orange arrow at the screen's edge when it forms up out of view (Line, Pincer, Around, Riot Line; the rings and squares that close round a player keep 0.9 s).
3. **Catch-up**: direct timed spawns (breach waves) came one per tick (60 a second) once the alive cap freed up. Now at most
   one unit every 0.25 s (a squad waits its size x that, up to 1 s).
4. **Fronts**: each surge rolls one side (two from wave 10); its portals and squads take the spot most on that side.
5. **Flanks**: 20 candidate spots instead of 12 (flanks are gone since).
6. **Alive cap**: +15% per player past the first.
7. **Squad size**: +1 commonest member every 6 waves and per extra player, up to 1.6x (most 10); 2-3 grow to 4. Not the forms
   laid out by count (Accretion, Honour, Storm Front, Last Light) nor squads with paired or boss members. The growth comes on top
   of the wave's count (it is counted at the squads' own sizes), so a bigger party or a later wave meets bigger squads. Through a breach a line squeezes
   to 42 px spacing.

8. **Squad portals**: on a portal wave a Line squad opens its own portal at its base spot (`OpenSquadPortal`, phases
   `SquadOpening`/`SquadEmitting` = 5/6 on the wire's existing Phase byte): 1.3x, orange, opens over `SquadSpawnIn`, a member
   out every 0.2 s with its SquadId and slot (`portalSquad`); sealed, the rest never come. A Pincer squad opens two
   (`OpenPincerPortals`): one at its base spot, one across the party (`OppositeSpot`), members 0, 2, 4... and 1, 3, 5...
   (slots kept apart by a step of 2). Other forms spawn as before.

## Scattered singles (built, owner Dec 12)

The owner's picks: singles come in **one at a time**, each through its **own small gate that can't be cancelled**, at a spot
**anywhere on the open floor, spread out**; squads keep their way in (Line and Pincer portals, the rest as they were) and the
surge pacing stays, but singles **ignore the attack fronts**. Bursts and flank portals no longer happen for singles.

- `SpawnNextThroughGate` (from `TickPortalSpawn`): the next single when the arrival curve says one is due and the alive cap
  has room, at most one every `SpawnGates.Gap` (0.3 s; `SurgeGap` 0.15 s in a surge).
- `SpawnGateSpot`: 14 candidates on the open floor (`RandomInRooms` in the walled worlds, else the arena box), pushed off
  walls and kept off props (`OnProp`); dropped if within `SafeDist` (300 px) of a player or, in the walled worlds, past
  `Rooms.SpawnReach`. The winner is the one farthest from the last 6 gates (capped at 900 px) plus up to 160 px of luck.
- A gate is only `FxKind.SpawnGate` (Pos2 the way it faces, Radius its size, Color the enemy's) and a host timer
  (`PendingSpawnGate`); it isn't an enemy, so nothing can hit, target or cancel it. Its enemy steps out after
  `SpawnGates.OpenTime` (0.7 s) with the usual 0.3 s emerge. Pending gates count in `PendingEnemies` and the alive cap.
- Look: `Game/SpawnGateLook.cs`; preview `SPAWNGATES=1 Tools/Preview/shot.sh x hud 8`; test suite `portals`.
- Wire: a new Fx kind only (no layout change, no protocol bump).

## Ideas not built

Drop-ins on marked circles near players; a reinforcement caller enemy; an escort convoy with a loot carrier.

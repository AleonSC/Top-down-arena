# Mystery doors: sealed doors on the outer walls you pay vectors to open

**Jan 2, 2027 (owner): the tiers and the rooms of 2-4 cells are switched off; every door costs 20 and opens onto one cell, and a few are red ([`OneCellRooms.md`](OneCellRooms.md)).** How a door is rolled, paid, saved and revealed is still as below.

Status: **all four steps built**; **tiers: all four steps built** (Dec 3, protocol 601; see [Tiers](#tiers-owner-dec-3)) (protocol 385 for the wire; the rooms rework and step 4 changed nothing on the wire). Balance numbers below are a first look. Decided with the owner on Nov 17, 2026. Expanding arena only. Builds on
[`SurpriseRooms.md`](SurpriseRooms.md) (shapes, placement), [`BreachRooms.md`](BreachRooms.md) (Stash, a door lined up with a
wall spot), [`Nodes.md`](Nodes.md) (tiny shop / Black Market rooms) and [`FactionMinis.md`](FactionMinis.md). **Drawing rooms stays
exactly as it is**: doors are a second, cheaper way to grow the map.

## Decisions (owner)

| Question | Decision |
|---|---|
| Replace drawing? | **No, alongside it.** |
| How many | **2-3 new doors each cleared wave** (was 1-2; owner Dec 3), **cap 3** on the map; each rolls within 600 px of a standing player when a spot there fits (`Mystery.NearTeam`, owner Nov 30), so it can be reached in the build break. |
| Behind a door | ~~Combat room, loot, shop / Black Market, risk~~ **Changed Nov 17 (owner):** only **small or medium squares / rectangles** and **long hallways**. Square rooms usually hold enemies, sometimes nothing (rarer); a small room can be a **shop** or a **Black Market**; a hallway has a **chest at the very end**.  **Changed Nov 19 (owner):** a small room is never empty: a grouped pack of 25 of the current faction's basic enemy (even round a boss), services 4% each. |
| Price | **~60% of drawing** a room of the same size (you don't pick shape or spot). |
| When | **Any time**, mid-wave too; the room joins the fight at once. |
| Show the room? | **No**: nothing tells you what is behind a door. |
| Expiry | Unopened doors **expire at the end of the round** (when the next wave is cleared) **unless a player saves one**: **one save per player**. A saved door stays until opened. |
| Breaches | A door **never acts as a breach**, but a risk room's enemies can **swarm out** once it's opened (step 2). |

## How it plays

- A **sealed door** is a lit shutter in an outer wall with its price over it. The room behind is already rolled (seeded, same on
  every machine) but hidden: only the door and a "? price" tag show.
- Any player stands at it and presses **G** to pay from their own vectors (no vote). Not enough vectors: the price shows red.
- On paying, the shutter lifts with the reveal (the gold build-in of surprise rooms) and the room is added like any built room.
- The room's kind is **never shown**: it's a full gamble.
- **B** saves (one door per player; B on another moves the save, B on your own lets it go).

## What's behind (first-guess weights)

| Kind | Weight | Room |
|---|---|---|
| Combat | 50 | a surprise shape (Ring, Cross, L, T, Chamfer), placed by `SurpriseOptions` behind the door's wall |
| Loot | 20 | a Stash (vector cache) or a small room round a chest |
| Shop / Black Market | 15 | the tiny 4 x 4 shop or Black Market room, already open |
| Risk | 15 | the faction mini-boss room (`MiniBossNow`), or an **ambush**: a squad spawns in the room as it opens |

Risk is never rolled before wave 5 or on the wave after a boss. A door whose room no longer fits (a drawn room took its space) is
re-rolled to a spot that does, or removed.

## Price

`Door price = round(0.6 * Expansion.Cost(room))`, minimum 1. Loot and shop doors are priced as their small room (cheap); risk
doors at the combat price of a mid shape so they don't stand out.

## Steps

1. **Core**: `MysteryDoor` (wall spot, shape + placement, price), the roll (seeded from map + wave, 1-2 per build
   round, cap 3), `Game.MysteryDoors`, `Msg.MysteryDoor` (player -> host) and the doors in `Msg.ExpandState`; opening adds the room to
   `Expanded` and rebuilds the world; mid-wave opening. Suite `mysterydoor`. Protocol bump.
2. **Contents**: loot / shop / risk rooms (Stash cache, chest, tiny shop / Black Market, mini-boss, ambush squad).
3. **Look**: the sealed shutter, price tag, "?" on the minimap and build map, the reveal; previews.
4. **Bots and balance**: bots open doors when they can afford them; measure vectors spent per wave and survival vs drawing only.

## Built (step 1)

- `Core/MysteryDoors.cs`: the roll at a cleared wave (unsaved doors expire first, then 1-2 new up to the cap), each a surprise shape set
  against the map (`SurpriseOptions`, seeded among the 8 best spots, kept 400 px and a tile apart from other doors' rooms), the door at
  the first plain door the planned room would share with the map. When the map changes the plan is checked again (`TickMysteryDoors`):
  re-planned behind the same spot or dropped. Opening builds the rooms as a bought room (the payer's, price on it, not a gift). Mid-wave
  opening needs the rooms up (the first room raises them between waves).
- Not saved with the run (`RunSaves`): a loaded run starts with no doors; the next cleared wave rolls new ones.
- `Game/MysteryDoorLook.cs`: a first look (amber shutter, price tags, key hint); step 3 replaces it.

## Built (step 2)

- `MysteryKind` (host only, never sent) rolled per door by `Mystery.KindFor` with the weights above; no risk before wave 5, round a boss,
  or without a faction mini-boss. Shapes (`Mystery.ShapeOf`): combat and ambush one of the five surprise shapes, Stash its 5 x 3, chest,
  shop and Black Market the new `SurpriseShape.Tiny` (4 x 4), mini-boss the new `SurpriseShape.Duel` (8 x 6). A loot, shop or mini-boss door
  that loses its spot is only re-planned in its own shape.
- Opening: a Stash keeps its Stash mark (`TickStashClaims` pays its cache); a chest room gets a chest node at its middle (`TickNodes`
  puts the chest in); shop / Black Market rooms are `RoomKind.Shop` / `Vendor` (connected, so gold drops and the room shop start); the mini-boss
  room is `RoomKind.Gatekeeper` with `Mini` = `MiniBossNow()` (the duel as in `GatekeeperRoom.cs`); an ambush springs
  `Mystery.AmbushCount` enemies of `WavePool(Wave)` in the room (`SpringAmbush`), or as the next wave starts if opened between waves
  (`ambushPending`, `SpringPendingAmbushes` in `Waves.cs`).
- Tests: `MysteryContentsTest` (suite `mysterydoor`).

## Built (step 3)

- The owner picked the **Hologram** look (of Shutter, Hologram, Vault) and asked for it to stand out from the cyan walls: a dark plate
  hides the wall, a bright magenta-violet field with drifting scan lines over it, corner brackets that reach past the wall, a halo and a
  white "?"; lime once saved (`DrawMysteryDoor`). The reveal (owner, Dec 2 2026, artifact "Mystery Room Reveal": walls first, then
  the inside; picks door 2 and inside B), 2.7 s (`Game.RevealTime`): the **Slats** door (0-0.6 s: the brackets clamp in and fade with
  the "?" and the halo, the plate splits into six slats that fold flat into the wall line, middle first) and a ring out
  (`MysteryOpened`, `NoteOpenedDoors` on every game: a door gone with a doorway where it stood; `DrawMysteryReveal`).
  Then the **Twin Trace** (artifact "Mystery Room Openings" option A): two violet sparks run round the new
  rooms' outline from the doorway (0.35-1.25 s), meet in a flash at the far point, and the line cools to the wall colour as the new rooms'
  own walls fade in (1.25-1.55 s; held back till then by `MysteryWallHides` in LayoutLook.cs). `MysteryReveal` records the rooms the door
  added (`RoomsFrom`/`RoomsTo`). Then the **Tile build** (1.35-2.35 s, `DrawTileBuild`): until then the inside (floor, fog, layout,
  props) is under dark unbuilt 100 px tiles, which flip on in a ripple out from the door, a few bits at a time with a violet outline
  flash. Last the room's enemies **warp in** (2.25-2.6 s, `MysteryWarp`: a red ring closes on each, a pop and a flash). All of it is
  drawn by `DrawMysteryInside` (WorldRenderer.cs, after the props, under the bodies). Opening a door or building a
  piece no longer resets `LayoutAge` (host, or client in `ReadExpandState`), so the rest of the map's walls don't rise again; only the
  world first going up, a map reset or a new core layout raises them (bug fix).
- **3D view** (Dec 9, `Game/Views/Models/MysteryDoorModel.cs`): the door stands in its doorway as a dark hologram block the wall's
  height (the wall cut round it, `PvMysteryDoorCut`): the flat look on its lid, on the face toward the camera an outline, rising scan
  lines, an upright "?" and the tier's pips, corner brackets standing off both faces; the Slats sink into the floor as it opens.
  Preview `VIEW=3d` with the ones below (`MYSTERYAT=<n>`: by the nth door).
- The hint pill sits over you (it hid the door), with *NEED n MORE* when you can't pay; tags are red when unaffordable.
- Minimap: a violet (lime) mark (`DrawMysteryOnMap`); build map: a bar and diamond on the doorway (`DrawHoloMystery`) and *MYSTERY DOOR* in
  the map key.
- Previews: `EXPANDMAP=6 MYSTERY=1 MYSTERYAT=1 ZOOM=2.2 shot.sh x hud 8 3`, `MYSTERYSAVED=1`, `MYSTERYOPEN=<s>` (the reveal),
  `EXPANDVOTE=4 MYSTERY=1 EXPANDDRAW=0,0,0,0` (build map).

## Rooms rework (owner, Nov 17)

Replaces step 2's contents (no Stash, no mini-boss room, no surprise shapes behind a door).

| Room | Shapes | Weight | What's in it |
|---|---|---|---|
| Small | 4 x 4 (`Tiny`), 5 x 4 (`SmallRect`) | 35 | **changed Nov 19 (owner): never empty**: enemies 84 (a grouped pack of 25 of the current faction's basic enemy, `Mystery.SmallPack`, round a boss too), shop 4, Black Market 4, Arms Dealer 4, Medic 4 |
| Medium | 6 x 6 (`Medium`), 7 x 6 (`Box`) | 35 | enemies 78, empty 22 |
| Hallway | 12 x 3 (`LongHall`) | 30 | a chest node at the far end, 70 px in (`Mystery.FarEnd`) |

- `MysteryRoom` + `MysteryKind` (host only), `Mystery.RoomFor`/`KindFor`/`ShapesOf`/`RoomOfShape`. Enemies: `AmbushCount(wave, room)`,
  4 + wave / 5 up to 10 in a medium room, 2 fewer (at least 3) in a small one; none round a boss (the room comes empty).
- A hallway only goes where its door is on a short end and nothing else touches it (`Mystery.HallFits`), also when re-planned.
- Tests: `MysteryContentsTest` (suite `mysterydoor`); preview `MYSTERYHALL=1` (an opened hallway).

## Built (step 4)

- `BotMysteryDoor` (each game's own bot, from `Game.cs` beside `BotGate`): between waves, not while a pick waits or the boss gate is
  up, a bot walks (`SteerDir`) to just inside the nearest door it can pay for while keeping `Mystery.BotReserve` (10) vectors back,
  and presses G. It skips a door someone else saved.
- Host counters `MysteryDoorsOpened` / `MysteryVectorsSpent` (a run's; a map reset keeps them).
- Test `MysteryBotsTest` (suite `mysterydoor`): a bot inside its reserve leaves doors shut, with vectors it opens one; a 2-bot run.
- First numbers (2 god-mode bots, waves 1-10, seed of the run): 3 doors opened for 40 vectors, 21 rooms on the map in all, 2 doors
  waiting at wave 10. Doors are a small share of the map's growth; the price share (60%) and the 1-2 doors a wave look fine for now.
  Dec 3 ("do both"): 2-3 doors a wave and bots buy from the build map in the build round (no walk): 20 doors opened by wave 10
  (tiers I/II/III 9/6/5) for 440 vectors, up from 4.

## Removed (Relic Gauntlet, owner Nov 21; removed Dec 9)

**Removed Dec 9 (owner):** the hard-coded hallway is gone; a tier III hallway is now a normal tier III room (placed enemies, 2 elites, a sure chest), and the set lasers' timing lives in `Core/Lasers.cs`. What it was: a hallway behind a door was a **Relic Gauntlet** 40% of the time (`Mystery.GauntletChance`), else the chest hallway. Mockups: `Docs/Mockups/mystery-hallway.html`, `laser-patterns.html`.

- A line of **3 cells** (`MysteryKind.Gauntlet`, always `TriI`, door on a short end), marked `Surprise == 1 + SurpriseShape.Gauntlet` (`RelicGauntlet.Mark`): bare floor, no layout walls, no enemies.
- **Middle cell**: a faction relic on its pedestal (`RelicGauntlet.RelicFor`, any of the 20; a relic `MapNode`), safe floor. **Far end**: a chest node, the greedy prize.
- **Near cell**: 4 void pits and two sweep lasers in anti-phase (`SweepPeriod` 4.4 s). **Far cell**: 4 void pits and a two armed spinning laser (`SpinPeriod` 7 s). 4 wall turrets in all (the normal room turrets, `RoomTraps.For`).
- Each laser group goes off for `LaserOff` 2 s every `LaserCycle` 7 s (rails and spinner half a cycle apart; the last `LaserWarm` 0.7 s a harmless flicker) and tapers to a point at both ends (`Taper`, `Touches`: the hurt follows the shape).
- A laser hurts `LaserDamage(wave)` (10 + 0.6 a wave), at most every 0.7 s a player (host, `TickRelicGauntlets`). Pits fall as usual (`Pits.cs`).
- The beams are a pure function of a clock: the host's, sent at the end of `Msg.ExpandState` (protocol 460), kept on a client as an offset (`RelicGauntletClock`).
- Files: `Core/RelicGauntlet.cs`, `Game/RelicGauntletLook.cs`; test `MysteryContentsTest` (suite `mysterydoor`); preview `GAUNTLET=<clock s> GRIDCORE=1 EXPANDMAP=0 [GAUNTLETAT=<u>] ZOOM=0.45` (`clip.sh ... GAUNTLET=0:7:0.1` for the animation).
- Only one entrance (a mystery hallway has one door); the far end stays a wall. Open: more laser patterns (the six in `laser-patterns.html`), a pick-up banner, bots skipping gauntlets.

## Tiers (owner Dec 3)

Goal: players can tell roughly what they're getting into. Every door shows a **tier I / II / III**; danger and reward rise together.

| Question | Decision |
|---|---|
| What sets the tier | **Its own seeded roll** (not room size); the room and its contents are then picked from that tier's pool. Price follows the tier. |
| Layouts | **Content sets** (Dec 4, Docs/CellContentSets.md; was tagged layout pools, Dec 3): every room shares the walls; a mystery room's tier picks a set of that tier in its cells (`CellSets.cs`). Tier I: open, cover, few traps, extra loot slots. Tier III: tight lanes, pits, lasers / set traps, more sleeper spots, a set chest. A TIER chip in the Cell Editor inspector tags layouts. |
| What the door reveals | **The risk band only**: pips on the hologram door, price tag, minimap and build map. Shape and kind (chest, vendor) stay hidden until it opens. |

First-guess numbers (tune after bots measure them):

| Tier | Weight | Price | Behind it |
|---|---|---|---|
| I (Steel) | 35 | 8 | small room: a pack of 15 basic enemies (88%), or a shop / Arms Dealer / Medic (4% each); always a bonus loot stash |
| II (Gold) | 40 | 20 | medium room 70: 19 to 31 guards round 3 chests (Upgrade, 2 Vector), or the chests unguarded (22%); hallway 30: the same guards and chests |
| III (Danger) | 25 | 34 | medium room 65: 24 to 38 guards, 2 of them elites (`TierThreeElites`), turrets, lasers or plates, 4 chests: a **sure one** (Upgrade 8 : Relic 3), a Gadget, 2 Vector; hallway 35: the same (the Relic Gauntlet was removed Dec 9) |

Round a boss (no enemies), tiers II and III still roll; their rooms and hallways hold only their chests.

**Stocked (owner Dec 30: "Fill mystery rooms"):** until then the ready-made rooms of 2+ cells had walls only, so most tier II doors led to nothing.
Each of the eight now has two tier II and two tier III variants (`CellSet`s on their cells, Docs/RoomTiers.md), open to edit in the Cell Editor's ROOMS tab. Test:
`StockedRoomsTest` (suite `mysterydoor`).

Steps:
1. **Core + wire** (built, protocol 601): `MysteryTier` on `MysteryDoor` (rolled in `RollMysteryDoors`, sent in `Msg.ExpandState`: **protocol bump**),
   `Mystery.TierFor`, the tier pools replacing `RoomFor`/`KindFor` weights, `PriceForTier`; suite `mysterydoor`.
2. **Layouts** (built: Supply Cache and Garden Court for I, Kill Box and Lane Gauntlet for III; no set chests, the tier's sure chest covers it): `CellLayout.Tier`, the tier filter in the mystery room's layout pick, 2-3 new tier I and tier III layouts, the Cell Editor TIER chip; suite `celllayouts`. Dec 4: the tier layouts' contents became tier sets and their walls joined the shared pool (Docs/CellContentSets.md).
3. **Look** (built: I `CrtStyle.Steel`, II `Gold`, III `HudDanger`, fixed so the build map's gold accent can't swallow tier I; preview `MYSTERYTIERS=0,1,2`): tier pips on `DrawMysteryDoor`, `DrawMysteryHint`, `DrawMysteryOnMap`, `DrawHoloMystery`; previews per tier.
4. **Balance** (built: `Mystery.BotDares` (I always, II at 40% health, III at 70% with 2+ standing), `BotReserveFor` (III: 20), `Game.MysteryOpenedByTier`; first bot run, 2 bots, waves 1-10: 4 doors opened, all tier I, for 35 vectors, the bots holding 440 / 560 vectors at the end: they open few doors and hoard, so prices and the tier weights have room to move; owner Dec 3: weights 45 / 35 / 20 -> 35 / 40 / 25, prices 8 / 16 / 26 -> 8 / 20 / 34, and a bot with `Mystery.BotRich` (40) to spare goes for the highest tier it dares): bots weigh tier against vectors held; measure clear rate and vectors gained per tier.

## 3D model (built, Dec 27)

Status: **built** (owner: "do holo vault"). In the 3D view a mystery door is a bank's vault in light: `Game/Views/Models/MysteryVault.cs` poses the model
`MysteryVault`, made by `Tools/Blender/mystery_door.py`. Top-down keeps the flat hologram.

- **Its look** is the one the arena begins in (`ArenaGlitch.cs`; owner: "make it look like the holographic base arena design or at least reference it"): dark
  glass, lit edges, scan lines running up, a rolling bar, rows torn out in cyan and pink. It stays violet (lime once saved), so it belongs to those
  walls and still stands out from them and from every boss's.
- **Its tier** is on lamps in the tier's color, one to three lit: on both posts, and along the lid beside a "?" for doors seen from the side.
- **Opening** (0.7 s, as the slats): the wheel spins, the bolts pull back, the lock goes in, the leaves slide into the wall and the frame sinks into the floor.
- **Reduced effects**: it holds still.

The looks that weren't picked stay in the preview tools (`Docs/PreviewTools.md`, "Mystery door looks"): `vault` (the same in steel), `chained` (old planks, a gold
padlock), `blocks` (a wall of shifting cubes), `keeper` (a stone face whose eyes follow you), and in light `signal` (a piece of the arena's wall not coming
through), `hblocks`, `hkeeper`.

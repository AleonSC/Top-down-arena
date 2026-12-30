# Buff rooms: every room card is a strong, named room

Status: **built, steps 1-6 (owner Dec 26, 2026; protocol 632).** The card dealing it replaced is deleted ("Clean-up", below). Campaign and Quick Play (Expanding arena). Replaces the shape
cards of [`GridPieces.md`](GridPieces.md) and [`PieceMods.md`](PieceMods.md); keeps the lattice, door spots, arriving rooms,
[`MysteryDoors.md`](MysteryDoors.md), [`NodeRooms.md`](NodeRooms.md) and [`MapReset.md`](MapReset.md).

## Why

Building cost more than it gave:

- **The first room makes every enemy hit 1.3x as hard** (`Rooms.EnemyDamageMult`).
- **Each cell brings about 28% more enemies** on waves 1-20 (2.4x at about 5 cells), about 15% later (1.4x at about 2 cells). They do pay more XP and vectors.
- **The rooms are empty**: none of the shipped rooms of 2+ cells holds a chest or an enemy, so a Loot card on one gives nothing.
- **The map goes after each boss**, so nothing you build lasts.
- **The size limit is loose**: 24 pieces of up to 4 cells. A player gets about 4 or 5 cards a map, so three players can place 30+ cells.

## Decisions (owner, Dec 26)

| Question | Decision |
|---|---|
| What players place | **Only named rooms**: buff rooms, loot rooms (Loot Room, Mini-boss Room, Relic Room, Shrine Room) and the vendors (Shop, Arms Dealer, Medic). Always strong. |
| Size | **One cell each; the Mini-boss Room is two.** One setting per room (`RoomCardDef.Shape`), so any room can become bigger. |
| Mini-boss, relic and shrine rooms | **Cards, like the rest.** Nothing sealed waits on the map to build toward. |
| Finding them | **Each map offers each once for sure**: the first pick of a map has a Mini-boss Room, the start pick and every boss pick have a Relic Room. More by luck. |
| Designs | **Each placed room has its own** (the Cell Editor's JOB), used nowhere else. |
| Random shapes | **Only behind mystery doors.** |
| Who gets the buff | **The whole team, everywhere** (boss fight included), until the map resets. |
| What makes it a choice | **Every buff has a downside** for the team. No limit on buff rooms besides the map's cells. |
| Stacking | **Copies of the same room stack**, and the base numbers are set so that stacking is a real plan (owner, Dec 26). |
| When it turns on | **After its fight**: the room opens as the next wave starts with guards inside; clear them and it's on. |
| Map size | **12 cells a map** (one full ring round the 2 x 2 core). Every room you place counts. |
| Spare cards | Can be **scrapped for vectors**. |
| 1.3x enemy damage | **Removed.** |
| A sure chest with no chest spot | **Stands on a clear spot** (off walls, pits and doors). Placed chest spots still come first. |

## The rooms

Every copy counts in full: no diminishing returns and no limit per room. One copy:

| Room | Gives | Downside |
|---|---|---|
| **Foundry** | +20% damage | You take 8% more damage |
| **Server Room** | Abilities recharge 20% faster | Weapons fire 5% slower |
| **Bunker** | +20% toughness | You move 2% slower |
| **Infirmary** | Each cleared wave heals 20% of your max health, your wound first | Health orbs heal less (÷1.25) |
| **Mint** | +25% vectors from every source | One extra elite each wave |
| **Academy** | +25% XP | Enemies have 6% more health |
| **Treasury** | A free chest after every second cleared wave | Waves are 10% bigger |
| **Loot Room** | Three chests, one always an Upgrade chest; pays once | Its fight is the hard one (two elites) |
| **Mini-boss Room** | Beat its mini-boss: a prize pick for everyone; pays once | It locks you in with it; two cells |
| **Relic Room** | A relic for whoever takes it | Guards stand over it |
| **Shrine Room** | A shrine that heals each of you once | Nothing lasting |

Stacked:

| Copies | Foundry: damage / damage taken | Server Room: cooldowns / fire rate | Bunker: damage taken / speed | Academy: XP / enemy health |
|---|---|---|---|---|
| 1 | 1.2x / 1.08x | 83% / 95% | 83% / 98% | 1.25x / 1.06x |
| 3 | 1.6x / 1.24x | 63% / 87% | 63% / 94% | 1.75x / 1.18x |
| 5 | 2x / 1.4x | 50% / 80% | 50% / 91% | 2.25x / 1.3x |

How the numbers stay safe to stack:

- **Copies add up; they never multiply each other.** Three Foundries are +60%.
- **Reductions divide**: toughness, recharge and every "slower" or "less" are 1 / (1 + share x copies), so no stack reaches zero.
- **Each copy gives more than it costs**, at any count, and no downside is all or nothing (a second "no health orbs" would be free).
- **Rooms cover each other's downsides**: a Bunker makes up for a Foundry's extra damage taken.
- **Boss health ignores buff rooms**: it grows with strong builds (`BuildPower.cs`), which would cancel out part of a Foundry.

The owner picked the rooms, what they give, that each has a downside and that they stack; the numbers are ours (`BuffRooms.cs`).

## Balance: a room must beat its own crowd

Each cell also brings more enemies, and that alone used to eat the buff: +27.5% a cell on waves 1-10 (at most 2.4x), +15% later. Now it's
**+8% a cell on waves 1-10** (`Game.CellCrowdEarly`, 2.1x with all 12) **and +4% later** (`CellCrowd`, at most 1.4x). Foundry's damage over how much bigger the wave got:

| Copies | Waves 1-10: before | Now | After wave 10: before | Now |
|---|---|---|---|---|
| 1 | 0.97x | **1.12x** | 1.05x | **1.16x** |
| 3 | 0.93x | **1.32x** | 1.23x | **1.44x** |
| 5 | 0.95x | **1.48x** | 1.54x | **1.69x** |
| 12 | 1.61x | **1.84x** | 2.61x | **2.61x** |

**Bunker** slows you 2% a copy, not 3%, because slower players get hit more. A duo of bots with six of them on wave 7 (health lost a minute, as a share
of max health; six seeds, so rough): six plain rooms 98%, Bunkers at 3% slower 90%, **at 2% 59%**, at 1.5% 44%, with no slowdown 49%.

Enemies pay XP and vectors too, so a bigger wave isn't all bad. Check it with `Tools/SimTest/run.sh 1 1 buffbal` (the table) or
`... buffbal <wave> <seeds> Foundry:3,Plain:3` (a duo of bots with those rooms on; "Plain" is as many ordinary rooms).

## How it plays

1. You get a card, and it shows both lines: what it gives (white) and what it costs (red), and what your stack becomes (x2 to x3).
2. In the break you place it on a door spot. It goes up sealed, like any arriving room.
3. The wave starts, the doors burst open and the guards come out: 15 of the faction's basic enemy, as in a tier I mystery room.
4. The last guard falls: the machine in the middle starts up, and the buff **and** its downside turn on together.
5. The HUD's **ROOMS** row shows an icon for each room that's on, with its count. The build screen shows the map's cells (**7 / 12**).
6. The boss falls and the map resets. A **kept** buff room (KEEP ONE ROOM) stays on, with no new fight.

## Rules

- **What uses cells**: every placed room (a Mini-boss Room two), vendors, mystery rooms and the kept room. A mystery door never offers a room bigger than the cells left.
- **Free rooms** (breach Stashes, surprise rooms, the Engineer's Breach) use no cells, but a map gets at most 3 Stashes.
- **The break before a boss**: a placed room opens at once, so its fight can be won before the boss.
- **Quick Play** keeps its map after a boss, so its limit grows by 4 cells for each boss beaten.
- **Vendors, Mini-boss Rooms and Shrine Rooms** open at once, with no guards. A mini-boss wakes when you walk in.
- **A Relic Room's** relic can be taken once its guards have fallen.
- **Saved runs** keep the shape cards they hold and can still place them.

## Where cards come from

The sources stay (starting pick, a pick every 5 waves, Room chests, the shop room, the boss pick) but the 1 in 4 wave drops, removed Dec 30 (owner: cards
aren't abundant, mystery rooms are the easy way to grow the map); each now rolls a named room
instead of a shape (`RoomCards.Roll`): each buff room 9%, Loot Room 7%, Relic Room 5%, Mini-boss Room 4%, Shrine Room 3%, each vendor 6%. A pick
never shows the same room twice. Shop price: 45 vectors. Scrapping a card pays half of that.

**So you can find the copies**: once a buff room is on, one card in every pick and one of the shop's four is a copy of a room on your
map (after the sure card, if the pick has one): stack it, or take something new.

## Your own designs

The Cell Editor's ROOMS tab has a **JOB** row. **BUFF** opens a row of icons: ANY (every buff room) or one room. RELIC and SHRINE are for those rooms,
and a two-cell room can be the **MINI-BOSS** room. A design with a job is used only by that room. One cell, with a NODE spot where the machine
stands (the mini-boss room needs none). With no design of its own a buff room uses one of your ordinary one-cell rooms, its machine on clear floor.

## Steps

1. **Map rules** (built): the 12-cell limit and its counter, no 1.3x damage, the clear chest spot.
2. **Buff room cards** (built): the cards, every source rolls them, scrapping, saves, bots. Shapes only from mystery doors.
3. **The fight and the switch** (built): guards, turning on, the buffs and downsides, a kept room staying on.
4. **The look** (built): an icon, a floor colour and a 3D machine per room, the turn-on card, the HUD's ROOMS row, the build screen, the maps.
5. **Your own insides** (built): a job per room on the Cell Editor's ROOMS tab.
6. **Balance** (built): the crowd a cell brings, the `buffbal` report.

## Clean-up

The code that dealt shape cards is deleted (owner, Dec 30). Nothing in a new run uses these either, but they stay: old saves can still place the shape cards they hold.

- Card modifiers being rolled: `PieceMods.Roll` and its chances (`PieceMods.cs`; the dev window's RANDOM key still uses it).
- Rooms that waited on the map: `PlaceFloatingRooms`, `GridMiniFor`, `GridNodeRoomFor`.

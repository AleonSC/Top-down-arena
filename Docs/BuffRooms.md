# Buff rooms: every room card is a strong, named room

Status: **direction decided with the owner (Dec 26, 2026); nothing built yet.** The downsides, the numbers and "Rules to settle" are proposals. Campaign and Quick Play (Expanding arena). Replaces the shape
cards of [`GridPieces.md`](GridPieces.md) and [`PieceMods.md`](PieceMods.md); keeps the lattice, door spots, arriving rooms,
[`MysteryDoors.md`](MysteryDoors.md), [`NodeRooms.md`](NodeRooms.md) and [`MapReset.md`](MapReset.md).

## Why

Building costs more than it gives today:

- **The first room makes every enemy hit 1.3x as hard** (`Rooms.EnemyDamageMult`).
- **Each cell brings about 28% more enemies** on waves 1-20 (2.4x at about 5 cells), about 15% later (1.4x at about 2 cells). They do pay more XP and vectors.
- **The rooms are empty**: none of the shipped rooms of 2+ cells holds a chest or an enemy, so a Loot card on one gives nothing.
- **The map goes after each boss**, so nothing you build lasts.
- **The size limit is loose**: 24 pieces of up to 4 cells. A player gets about 4 or 5 cards a map, so three players can place 30+ cells.

## Decisions (owner, Dec 26)

| Question | Decision |
|---|---|
| What players place | **Only named one-cell rooms**: buff rooms, a Loot Room and the vendors (Shop, Arms Dealer, Medic). Always strong. |
| Random shapes | **Only behind mystery doors.** |
| Who gets the buff | **The whole team, everywhere** (boss fight included), until the map resets. |
| What makes it a choice | **Every buff has a downside** for the team. No limit on buff rooms besides the map's cells. |
| When it turns on | **After its fight**: the room opens as the next wave starts with guards inside; clear them and it's on. |
| Map size | **12 cells a map** (one full ring round the 2 x 2 core). Shrine, relic and mini-boss rooms don't count. |
| Spare cards | Can be **scrapped for vectors**. |
| 1.3x enemy damage | **Removed.** |
| A sure chest with no chest spot | **Stands on a clear spot** (off walls, pits and doors). Placed chest spots still come first. |

## The rooms (first guesses)

| Room | Gives | Downside |
|---|---|---|
| **Foundry** | +30% damage | You take 15% more damage |
| **Server Room** | Ability cooldowns 30% shorter | Weapons fire 10% slower |
| **Bunker** | You take 25% less damage | You move 10% slower |
| **Infirmary** | Each cleared wave heals your wound and 30% of your health | No health orbs drop |
| **Mint** | +50% vectors from every source | Elites come twice as often |
| **Academy** | +40% XP | Enemies have 15% more health |
| **Treasury** | A free chest after every second cleared wave | One extra squad each wave |
| **Loot Room** | Three chests, one always an Upgrade chest; pays once | Its fight is the hard one (two elites) |

The owner picked the rooms, what they give and the rule that each has a downside; the downsides themselves are proposals.

## How it plays

1. You get a card, and it shows both lines: what it gives (cyan) and what it costs (red).
2. In the break you place it on a door spot. It goes up sealed, like any arriving room.
3. The wave starts, the doors burst open and the guards come out: 15 of the faction's basic enemy, as in a tier I mystery room.
4. The last guard falls: the machine in the middle starts up, and the buff **and** its downside turn on together.
5. A row of chips on the HUD shows what's on. The build map shows cells used (**7 / 12**).
6. The boss falls and the map resets. A **kept** buff room (KEEP ONE ROOM) stays on, with no new fight.

## Rules to settle (used unless the owner says otherwise)

- **Two of the same room**: the second copy gives 80% of the buff, the third 67% (the upgrade cards' diminishing returns), each with its full downside.
- **What uses cells**: placed rooms, vendors, mystery rooms and the kept room. A mystery door never offers a room bigger than the cells left.
- **Free rooms** (breach Stashes, surprise rooms, the Engineer's Breach) use no cells, but a map gets at most 3 Stashes.
- **The break before a boss**: a placed room opens at once, so its fight can be won before the boss.
- **Quick Play** keeps its map after a boss, so its limit grows by 4 cells for each boss beaten.
- **Vendors** open at once with no fight and no downside, as now.
- **Saved runs** keep the shape cards they hold and can still place them.

## Where cards come from

The sources stay (starting pick, a pick every 5 waves, wave drops, Piece chests, the shop room, the boss pick); each now rolls a named room
instead of a shape: buff rooms 65%, vendors 20%, Loot Room 15%. A pick never shows the same room twice. Shop price: 45 vectors.

## Steps

1. **Map rules**: the 12-cell limit and its counter, no 1.3x damage, the clear chest spot (tier III mystery rooms use it now, the Loot Room later).
2. **Buff room cards**: the eight cards and `RoomKind`s, every source rolls them, scrapping, saves, bots. Shapes only from mystery doors. Protocol bump.
3. **The fight and the switch**: guards, turning on, the buffs and downsides, a kept room staying on.
4. **The look**: a machine per room, card art with both lines, HUD chips, the turn-on moment. Options on a pick page first.
5. **Your own insides**: a **BUFF** job on the Cell Editor's ROOMS tab, as NODE has. Until then a buff room is a bare cell with its machine.
6. **Balance and clean-up**: the bot report with and without each room; then a list of the unused shape-card and modifier code for the owner to approve deleting.

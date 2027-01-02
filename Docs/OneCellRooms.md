# One-cell rooms, one kind of mystery door

Status: **steps 1 and 2 built** (owner Jan 2, 2027; steps 1 and 2 need no protocol bump, the rolls do: 684). Step 3 waits for the owner. Replaces the sizes and tiers of
[`MysteryDoors.md`](MysteryDoors.md) and the shapes of [`SurpriseRooms.md`](SurpriseRooms.md). Builds on [`BuffRooms.md`](BuffRooms.md).

## Why

Most rooms were one cell already. Mystery doors had three tiers, each with its own price, sizes, look and contents, for what is one choice: pay and see.
One size and one door is less to learn, less to draw, and a map's 12 cells read as 12 rooms.

## Decisions (owner)

| Question | Decision |
|---|---|
| Room size | **One cell, every room**, but the **Mini-boss Room** (two: one is tight for a duel). |
| Door tiers | **None.** One kind of door, one price: **20 vectors**, rising with the waves as before. |
| Behind a door | **Pay, fight, take the chest.** Now and then a shop, an Arms Dealer or a Medic. Each room's own contents are the surprise. |
| A hard room | Rare, and it warns you: a **red door** (its **?** is red), the same price: two elites and a relic chest. |
| Old code | Stays, switched off, until the owner says to delete it. |

## Steps

1. **One-cell rooms, one door** (built, below).
2. Eight one-cell rooms, each with its own contents (**built**, below; the owner took all eight mockups).
3. Play it, then delete what's switched off: the door tiers, the 2-4 cell gift rooms, and the Cell Editor's TIER tabs, whole-room canvas and bigger shapes.

## Built (step 1)

- `Mystery.Tiers` (off) and `Expansion.BigGifts` (off) bring the old doors and gift rooms back; their tests turn them on (`WithDoorTiers`, `WithBigGifts`).
- **Doors** (`MysteryDoors.cs`): `Mystery.Price` 20; `RedOdds` 12% are red (`MysteryDoor.Red`: carried as tier III, any other door as tier I, so the message is the
  same); always one cell (`RoomFor`); 88% enemies, 4% each a shop, an Arms Dealer or a Medic, a red door always enemies (`KindFor`). Never empty, round a boss too.
- **Contents** (`Mystery.ContentsOf`): a room drawn with tier versions still uses them all: a red door takes the tier III ones, any other door the tier I
  or II ones. A room with none takes its own contents.
- **Chests**: a door always pays: a room drawn with no chest gets a Generic one on a clear spot by the middle. A red door's best chest is a **Relic** chest.
- **Gift rooms** (`PieceShapeOfSurprise`): a boss's surprise room, the gold breach's and the Engineer's Breach are one cell.
- **Look**: no tier lamps, pips or tags. A red door: red **?** on the door and its tag, *RED DOOR · ELITES GUARD A RELIC* by it, red on the minimap and build map.
- **Bots** open any door but a red one, which needs 70% health and a teammate standing (`BotDares`, as tier III did).
- Suite `onecell` (`Tools/SimTest/Tests/OneCellRooms.cs`). Preview `EXPANDMAP=2 MYSTERY=1 MYSTERYTIERS=0,1,2 MYSTERYAT=3 ZOOM=2.2 VIEW=3d shot.sh x hud 8 3` (2 is a red door).

## Built (step 2): the eight rooms

In the code as the Cell Editor's SAVE writes them (`CellLayouts.All`, `RoomDesigns.Generated.cs`), so edit them there. Each room's cell has its name (but `Barracks A` and `Crossfire A`: retired layouts the tests use have those names). Enemies are the run's faction, by role.

| Room | Idea | Enemies | Chests |
|---|---|---|---|
| **Crossfire** | Four turrets cover the chest; low walls to hide behind | 12 | Upgrade |
| **Lighthouse** | A spinning laser over slow floor | 10 | Generic, Vector |
| **Moat** | An island in the void: two moving platforms, two crumbling bridges | 12 | Upgrade |
| **Crusher** | Two walls slam up and down beside the chest | 14 | Buildable |
| **Checkerboard** | Spikes swap between two sets of squares | 12 | Gadget |
| **Barracks** | No traps: four sleeping packs, two guards | 30 | Generic, Vector |
| **Strongroom** | A walled vault, its gap shut by a laser that blinks off | 11 | Upgrade, Vector |
| **Mortar Nest** | Lobbers in four corners, slow floor in the middle | 10 | Generic, Vector |

- With Cell and Single 1 A that makes **ten** rooms in the roll, all at the same weight. Card rooms with no design of their own take them too, as before.
- **A vendor's room** never rolls one with moving walls or floors (`RoomDesigns.Moves`): Moat and Crusher. It has no traps either.
- **Every run rolls its own rooms** (owner Jan 2: "fix it"). A room gets a roll from the run's seed as it's built (`ExpansionRoom.Roll`, `Game.RollRooms`; protocol 684), sent and saved with it, so everyone sees
  the same room and one kept for the next map stays as it was. Before, the roll came from the room's place alone: a spot held the same room in every run. A room with no roll (an old save) still does.
- Preview one: `ROOMPIECE=Moat ROOMSTAND=300,540 NOHUD=1 NOOFFER=1 EXPANDMAP=2 VIEW=3d,28 ZOOM=0.72 shot.sh x hud 3`. A draft not in the code yet: `ROOMDRAFTS=<file>` (lines as
  the editor saves them) before it; its floor plan: `Tools/CellEdits/sheet.sh <file>`.

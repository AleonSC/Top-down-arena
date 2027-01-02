# One-cell rooms, one kind of mystery door

Status: **step 1 built** (owner Jan 2, 2027; no protocol bump: nothing new on the wire). Step 2 is mocked up; step 3 waits for the owner. Replaces the sizes and tiers of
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
2. 6-8 one-cell rooms, each with its own contents. **Mocked up, waiting for the owner's picks** (Jan 2): eight drafts in `Docs/CellDrafts/one-cell-rooms.txt`, not in the game:
   Crossfire, Lighthouse, Moat, Crusher, Checkerboard, Barracks, Strongroom, Mortar Nest. Preview one: `ROOMDRAFTS=<that file, full path> ROOMPIECE=Moat ROOMSTAND=300,540
   NOHUD=1 NOOFFER=1 EXPANDMAP=2 VIEW=3d,28 ZOOM=0.72 shot.sh x hud 3`; their floor plans: `Tools/CellEdits/sheet.sh <file>`.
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

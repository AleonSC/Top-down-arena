# Acupuncture Needles rework

**Status: built.** The owner picked Pincushion (Fire) and the Straw Doll (Alt) on the [pick page](https://claude.ai/artifact/3Qk3GgahVfWd8JhaNMQ2Sf). Mockups: `Tools/Preview/needlemock.sh` (`ShotNeedleMock.cs`); the game itself: `Tools/Preview/needleclip.sh`.

## In the game

- Rules: `Core/AcupunctureNeedles.cs` (the chain, needles in a body, the palm thrust) and `Core/StrawDoll.cs`. Look, body and feel: `Game/Views/Models/NeedleMoves.cs`. Sounds: `Game/NeedleSoundBank.cs`. Test suite: `needles`.
- Numbers as in the tables below; a chain takes 1.7 s, 46 DPS measured on one. Needles fly 600 px and the palm reaches as far.
- The leap shares its needles out between the enemies and hurt allies ahead, nearest the cursor first.
- The Straw Doll binds up to 8 enemies within 120 px of the cursor, or the nearest one to it; with nobody there nothing is spent. Fire waits for it, walking doesn't. A parry drops it.
- **Potent Dose** now: all its healing 30% more, and the palm 30% harder. Meridian, Bloodletting, its pressure point and Needles Return are gone.
- **Bots** fire at enemies and aim at a hurt ally in reach; they use the doll on two enemies together, or a heavy one.
- No network change: needles in bodies were already sent, the rest are effects.

## Before

- Fire: a needle every 0.18 s. It flies through enemies and does nothing to them; in a hurt teammate it heals 3 a second (up to 5 needles, 4 s), and the fifth opens the meridian for 15. Alone, or with nobody hurt, Fire does nothing. Two flicks of the wrist, nothing builds up on an enemy.
- Alt, Bloodletting (0.9 s): three needles of 10 and a bleed of 3 a second; the fifth in one enemy bursts for 25 (15 on a boss). Needles Return: a dying enemy's needles heal 4 each.

Every Fire below hurts enemies and heals allies, so it works alone too. The numbers are first guesses.

## Fire (one)

| Look | What | Numbers |
|---|---|---|
| `pin` Pincushion | a needle from each hand, a spinning leap that throws five, then a palm thrust drives every needle out through their backs | 8, 8, 5 × 6, then 6 a needle (up to 30): about 43 DPS on one; needles in an ally heal 3 a second, 20 on the palm |
| `stitch` Running Stitch | two needles on thread sew enemies and allies in and out of the floor; the third press hauls the thread and yanks the enemies into a knot | 14, 14, then 30 in 74 px: about 41 DPS; heals 12 a pass, 18 on the haul |
| `moxa` Moxa | needles with smouldering herb in enemies, and in the floor round an ally; then you breathe fire and every one in an enemy flares | 10, 10, then 35 and a burn of 8 a second; the smoke heals 12 a second |

## Alt (any; in place of Bloodletting)

| Look | What | Numbers |
|---|---|---|
| `gates` Five Gates | dash to an enemy, press five points up its body, turn your back and snap your fingers | 5 × 12, then 45 in 100 px, heals 25, up to 300 px, 7 s |
| `doll` Straw Doll | bind the enemies near your cursor to a straw doll; each needle you stab into it drops a giant one on all of them | 3 × 16, then 40 and thrown up, stunned, heals 25, 9 s |
| `cup` Fire Cup | a giant cupping glass slams down over a crowd, sucks them together, then pops off and throws them | 60 in 110 px, held 0.8 s, heals 25, 8 s |
| `vein` Dragon Vein | leap and drive a body-long gold needle into the floor; jade veins race out and burst under enemies | 50 and thrown up, 280 px, heals 35, 9 s |
| `shadow` Shadow Stitch | pin enemies to the floor by their shadows, then rip the needles out and the shadows bite | 12, held 1 s, then 30, heals 20, 7 s |

Heavies and bosses take the damage but aren't moved or held.

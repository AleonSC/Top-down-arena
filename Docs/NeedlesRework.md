# Acupuncture Needles rework

**Status: mockup, waiting for the owner's picks** on the [pick page](https://claude.ai/artifact/3Qk3GgahVfWd8JhaNMQ2Sf). Nothing of it is in the game. Clips: `Tools/Preview/needlemock.sh` (`ShotNeedleMock.cs`).

## Today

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

## Open until the picks

- The Potent Dose card and Needles Return: both need a new meaning if Bloodletting goes.
- Bots: when they use the Alt, and whom they aim Fire at.

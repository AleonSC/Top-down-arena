# Twin Pistols rework

**Status: built** (protocol 657): **Juggler** (Fire) and **Downpour** (Alt), the owner's picks from https://claude.ai/artifact/TT5292PrWLWPP76e8Zz29r. The other options below are kept as offered, not built.

## Built

- Rules: `Core/TwinPistols.cs`, `Core/Downpour.cs`. Moves and effects (3D view): `Game/Views/Models/PistolMoves.cs`; Juggler plays through the Soldier's own pose, so it walks, casts and dodges as before.
- **Juggler:** as offered. A turn is 0.92 s: six rounds of 10 from the hand, one from each gun after the catch, then the other gun goes up. The gun in the air fires its 10 rounds of 8 only when someone is within 130 px and in sight. Letting go of Fire stops the hand, not the toss. Measured: 87 DPS on one enemy at range.
- **Downpour:** as offered: 24 rounds of 9 in 66 px, shared out to whoever has had the fewest; 262 px whatever the cursor's distance; light enemies are thrown up. The Juggler's gun in the air is caught first.
- Extra Projectile: +1 round a shot, 5 more from the air, 7 more in Downpour.
- Gone: Laser Sights.
- Test: `twinpistols`.

## Before

- Fire: the guns take turns, 14 a round every 0.13 s. About 105 DPS on one enemy.
- Alt: Laser Sights, 4 s of both guns together down two beams that meet at the cursor, 19.6 a round, a pair every 0.22 s, walking at 85%; 12 s cooldown.
- One stance from start to end, enemies hardly react, and the Alt is Fire with more damage.

Kept in every option: no drawn muzzle flash (light, smoke and brass only). Heavies and bosses take the damage but aren't moved. All numbers are first guesses.

## Fire (one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `kata` | Gun Kata | four stances: punched out left and right, arms crossed for either side, a turn on the heel, both together | 4 x 14 ahead, 5 x 14 to the sides, 14 x 10 all round, then 2 x 35 (throws them back); 2 s a string; about 100 DPS on one if the side shots turn to it, best on crowds |
| `juggle` | Juggler | one gun keeps shooting while the other is tossed up, spins, and shoots by itself all round; then the other way round | 10 a round from the hand, 10 rounds of 8 from the air in 130 px; about 85 DPS on one, about 150 in a crowd |
| `hang` | Hang Time | both scoop one up, shots by turns keep it in the air, both bat it into the rest | 2 x 14, 10 x 13 (a quarter more in the air), 2 x 35; those it hits take 25; 2.2 s a string; about 115 DPS on one |

## Alt (any; in place of Laser Sights)

| Id | Name | What | Numbers |
|---|---|---|---|
| `downpour` | Downpour | a leap over them, upside down and spinning, both guns straight down | 24 rounds of 9 in about 60 px under you, 260 px far, can't be hit in the air; 8 s |
| `deadeye` | Dead Eye | both lasers run over them and mark six; six quick shots; they fall when the guns are put away | 45 a mark, 280 px; one enemy can take all six; 10 s |
| `coin` | Coin Toss | a coin flicked up and shot; the round goes on from one to the next | 50, then 10 more a jump, six enemies; the last is thrown; 7 s |
| `wheel` | Cartwheel | over sideways with no hands, both guns on them all the way; whoever is in the way is kicked | 170 px, 16 rounds of 8, then 2 x 25; kick 30; can't be hit in the air; 6 s |
| `shears` | Shears | arms flung wide, the lasers turned up, swept shut like scissors: everyone is dragged to the middle | 40 on the way, 60 where they meet; 260 px, 150 degrees; 9 s |

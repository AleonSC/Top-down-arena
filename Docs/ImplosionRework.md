# Implosion rework

**Status: built. The owner picked `moons` (Blood Moons, Fire) and `weight` (Dead Weight, Alt)** on the [pick page](https://claude.ai/artifact/V4qsBh9krMneqZ943BFRCB). Rules: `Core/Implosion.cs`, `Core/DeadWeight.cs`; look: `Game/ImplosionLook.cs`, `Game/ImplosionBlood.cs`, `Game/DeadWeightLook.cs`; clips of the real thing: `Tools/Preview/implodeclip.sh`. The others stay mockups: `Tools/Preview/implodemock.sh` (`ShotImplodeMock.cs`).

## Before

- Implosion (DPS Hemomancer): five clicks on one enemy within 480 px. The first four are Collapse stages (12, 18, 26, 36), the fifth holds it 0.45 s, pulls what's within 200 px and goes off: 110 to it, 50 in 140 px. About 109 a second.
- Alt, Hemorrhage (2 charges; each Fire click gives one back): thorns out of the enemy, 160 px, 25 to it and 30 to each crossed, and bleed.
- The stages are small rings round the enemy, and the blast is flat rings on the floor. The body hardly moves.

## In every option

- The enemy is swallowed for a moment and thrown back out of the blast, in a splash of blood that stands up like a crown and leaves a puddle.
- Light enemies are lifted, dragged and thrown. Heavies and bosses take the damage but aren't moved.
- Event Horizon (pull 30% farther, blast 40% harder) and Extra Projectile (one more enemy, 60%) stay, for the Fire as today.
- All numbers are first guesses, each Fire set near today's 109 a second.

## Fire (one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `cage` | Ribcage | four ribs of clotted blood rip out of the floor round it, four more close over them, and you grind your hands together until the cage is crushed | 30, 40, then 130 to it and 65 in 140 px; pulls 200 px; about 1.8 s |
| `moons` | Blood Moons | each press hooks a saw-edged moon of blood out of it that circles and cuts its neighbours; the last one brings all three down into it | 22 a moon, 12 to each enemy it cuts; 18 a moon as it falls, then 90 to it and 55 in 135 px; about 1.9 s |
| `wring` | Wring | you hold it by a cord of its own blood and wring it like a towel: each twist winds a twister tighter and higher, then you haul it down | 25, 35, 45, then 100 to it and 55 in 140 px; it hangs in the air meanwhile; about 1.85 s |

## Alt (one, in place of Hemorrhage)

| Id | Name | What | Numbers |
|---|---|---|---|
| `sun` | Black Sun | you tear a ball of black blood out of your chest and hurl it: it opens into a black hole that swallows everyone near, and your fist closes it | up to 400 px away; pulls 200 px for 0.7 s; 140 in 140 px; 9 s |
| `gem` | Blood Diamond | you draw blood out of every enemy near, press it into a ruby and throw it like a spear; each one it goes through grows ruby spikes and bursts | 20 from each of up to 5 in 300 px; 70 (+15 an enemy drained) along 500 px; 45 in 55 px each; 7 s |
| `clash` | Collision | your arms fling half of them each way into two bundles, and you clap them together | 260 px wide; 40 as they meet, then 110 (+10 an enemy) in 135 px; 8 s |
| `weight` | Dead Weight | everything in a circle floats up, you too; then your fists bring all of it down | 100 px round; 0.8 s in the air; 90, then 40; 9 s |
| `maw` | Swallow | held: a black hole before your palms eats enemy shots and drags enemies in; let go and it all comes back as a beam, each shot flying home | up to 1 s held; beam 60 (+12 a shot eaten, 10 at most); 20 a shot sent home; 8 s |

## As built

- **Blood Moons:** the numbers above; the weapon's Damage is a moon (22) and the rest are shares of it. A moon comes out 0.14 s after its press and cuts each other enemy once. After the
  fourth press the next hook waits 0.78 s, so a whole chain is 2.04 s: 104 DPS in the simulation (109 before).
- The moons stay 1.5 s after the last press, then go one every 0.4 s. They wait while you hang in a Dead Weight.
- **Dead Weight:** up from 0.18 s, down at 1.1 s (90) and 1.32 s (40), no Fire till 1.35 s. Who walks in goes up too. In the air every player's hits do +25%; the slam itself doesn't.
- Heavies, bosses and what never moves take all of the damage and stay on the floor.
- **Cards:** Event Horizon: the falling moons and the blast +40%, pull and blast 30% wider. Extra Projectile: one more enemy takes the blast at 80% (at 60% it added too little to a crowd). Area: the blast and Dead Weight's circle.
- Hemorrhage and the Collapse stages are gone.

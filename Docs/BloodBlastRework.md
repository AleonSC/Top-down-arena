# Blood Blast rework (design)

Status: **mockup** (Jan 1): nothing is in the game. Waiting for the owner's picks. What the weapon is today: `Docs/BloodBlast.md`.

## The owner's ask (Jan 1)
- Mockups of a reworked Blood Blast, **with an Alt attack**.

## Mockup: the pick page
<https://claude.ai/artifact/AxeHTPX51iTAhVEhseX3WG>. Picks are in its db (`picks`): `chain-fire` (the chain built), and `alt-wyrm`, `alt-letting`, `alt-maw` or `alt-tide`.
Clips: `Tools/Preview/blastmock.sh 1 <clip> ...`; `today` is played by the game, the rest is acted out.

One chain, no stances. His blood forges another weapon every step; each hit still adds a blood stack.
First guesses, aimed at today's 53-60 damage a second (the proposed chain: 292 on one enemy in 5.2 s, 56 a second).

| Clip | The chain | What | Time | First guess |
|---|---|---|---|---|
| `c-scythe` | Reaper's Hook | a scythe swung right round, hauls them in | 0.8 s | 36, pull 34 px |
| `c-talons` | Red Talons | two rakes leave six wounds in the air, which burst | 0.8 s | 16 + 16 + 24 |
| `c-saws` | Bonesaws | two toothed wheels weave through the crowd, burst at the end | 1.0 s | 14 x 3 + 24 |
| `c-thorns` | Briar Patch | fists into the floor, ranks of thorns run out and lift them | 1.06 s | 50, thrown up |
| `c-moon` | Blood Moon (finisher) | a somersault with a crescent as tall as he is, splits the floor | 1.56 s | 84, thrown up, stun 0.6 s |
| `c-cyclone` | *Red Cyclone* (spare) | four turns with two blades, drags them round him | 1.14 s | 14 a turn |
| `c-volley` | *Spear Gallery* (spare) | seven spears over him, one each, then they burst | 1.04 s | 30 + 24 |

| Clip | The Alt (one of them) | What | First guess |
|---|---|---|---|
| `a-wyrm` | Crimson Wyrm | a blood serpent rears up behind him and crashes through the crowd | 110 in 120 px, stun 0.7 s, heals 4% each |
| `a-letting` | Heartrend | rips their stacks into a beating heart, crushes it, thorns burst out of each | 30 + 12 a stack, heals 1.5% a stack |
| `a-maw` | The Red Maw | a mouth opens under them, drags them in, bites twice | 45 + 75 in 95 px, stun 0.6 s, heals 3.5% each |
| `a-tide` | Crimson Tide, ridden | today's wave, ridden 200 px with everyone swept along | 40 + 65, stun 0.6 s, heals 3.5% each |

Every Alt: 12% max health, 8 s cooldown (as today's Crimson Tide: 60 damage, no heal).

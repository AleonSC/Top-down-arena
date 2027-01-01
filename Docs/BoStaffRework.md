# Bo Staff rework (design)

Status: **built** (Jan 1): option A, two stances, in the game (`BoStaffMotion.cs` holds every number).

## The owner's ask
- Mockups of a reworked Bo Staff, the Alt too.
- Two ways to go, since stances were built for the Lance and the Nodachi, and turned down for other weapons:
  **A** two stances, a tap of Alt doing a move and changing stance; **B** one chain and a strong Alt.

## Mockup
Pick page: <https://claude.ai/artifact/MUggesdNP7sY62CDjQZwzL>. Picks are in its db (`picks`): `way-a`, `way-b` or `way-today`; for A `chain-river`, `chain-mountain`, `perch` or `kick`,
`gate` or `fly`; for B `chain-one` and `b-<move>`. Clips: `Tools/Preview/bomock.sh 1 <name>=<move>[+<move>...] ...`.

## The owner's picks
Option A. River: Twin Tap, Ankle Reap, Water Wheel, Whirlpool. Mountain: Ram, Long Sweep, Double Fall, Heaven Pillar. Alt: **Pole Kick**
into Mountain, **Floodgate** into River. Not built: Rising Tail, Lever, Perch and Fall, Flying Mill, and option B (one chain).

## As built

| River | What | Damage, reach |
|---|---|---|
| Twin Tap `tap` | one end across, then the other | 13 + 13, 122 px |
| Ankle Reap `reap` | low, all the way round; trips | 22, 128 px, stun 0.35 s |
| Water Wheel `mill` | spun in front; bats small shots back | 4 x 9, 126 px |
| Whirlpool `pool` | finisher: drags them in, then strikes the ring | 52, 148 px, 62 px back, stun 0.6 s |

| Mountain | What | Damage, reach |
|---|---|---|
| Ram `ram` | the end driven through the line | 22, 196 px line, 46 px back |
| Long Sweep `long` | right round at full length | 30, 172 px, 34 px back |
| Double Fall `falls` | brought down twice | 22 + 30, 150 and 158 px line, stun 0.7 s |
| Heaven Pillar `pillar` | finisher: it grows and falls on the whole line | 70, 330 px line, launch, stun 1 s |

| Alt (5 s each; still cooling, it only changes stance) | What | Damage, reach |
|---|---|---|
| Pole Kick `kick` (into Mountain) | swings round the planted staff, both feet out, can't be hit | 30, 126 px, 64 px back, stun 0.4 s |
| Floodgate `gate` (into River) | runs 110 px carrying all but the heavies; stops small shots | 16 + 10, 58 px back |

- No timer: each stance keeps its place; a step broken off by Alt or the parry never lands what's left of it.
- Damage is above the mockup's first guesses so that it keeps the old staff's damage a second (47 measured; the old one 48).
- Extra projectile: +15% damage and +20 px reach a copy. Iron Bo: stance changes push 40% farther, both finishers hit 30% harder.
- The old one: slash 16, jab 22, spin 30; Alt a shove of 6 that pushed 70 px.
- Tests: the `bostaff` suite.

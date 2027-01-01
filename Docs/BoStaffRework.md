# Bo Staff rework (design)

Status: **mockup** (Jan 1): nothing is in the game. Waiting for the owner's picks.

## The owner's ask
- Mockups of a reworked Bo Staff, the Alt too.
- Two ways to go, since stances were built for the Lance and the Nodachi, and turned down for other weapons:
  **A** two stances, a tap of Alt doing a move and changing stance; **B** one chain and a strong Alt.

## Mockup
Pick page: <https://claude.ai/artifact/MUggesdNP7sY62CDjQZwzL>. Picks are in its db (`picks`): `way-a`, `way-b` or `way-today`; for A `chain-river`, `chain-mountain`, `perch` or `kick`,
`gate` or `fly`; for B `chain-one` and `b-<move>`. Clips: `Tools/Preview/bomock.sh 1 <name>=<move>[+<move>...] ...`; `today` is played by the
game, the rest is acted out. **Damage and times are first guesses.**

| River (held in the middle: quick, all round) | What | First guess |
|---|---|---|
| Twin Tap `tap` | one end across, then the other | 9 + 9, 122 px |
| Ankle Reap `reap` | low, all the way round; trips | 12, 128 px, stun 0.35 s |
| Water Wheel `mill` | spun in front; bats small shots back | 4 x 6, 126 px |
| Whirlpool `pool` | finisher: drags them in, then strikes the ring | 30, 148 px, stun 0.6 s |
| *Rising Tail* `tail` (spare) | the low end comes up and launches | 18, 118 px |

| Mountain (held by its end: long, heavy) | What | First guess |
|---|---|---|
| Ram `ram` | the end driven through the line, 46 px back | 18, 178 px line |
| Long Sweep `long` | right round at full length | 24, 172 px |
| Double Fall `falls` | brought down twice | 18 + 24, 155 px line, stun 0.7 s |
| Heaven Pillar `pillar` | finisher: it grows and falls on the whole line | 56, 330 px line, launch, stun 1 s |
| *Lever* `lever` (spare) | pries up a slab with them on it | 28, 66 px circle 128 px out, launch |

| Alt (A: each way; B: any one of them, or Heaven Pillar) | What | First guess |
|---|---|---|
| Perch and Fall `perch` (into Mountain) | up on the planted staff, shots pass under; then down with it | 24, 130 px ring, stun 1 s |
| Pole Kick `kick` (into Mountain) | swings round the planted staff, both feet out | 24, 126 px, throws 64 px |
| Floodgate `gate` (into River) | today's shove grown: runs them back 110 px | 14 + 8 |
| Flying Mill `fly` (into River) | thrown out spinning and back to the hand | 14 each way, 250 px out |

Today: slash 16, jab 22, spin 30; Alt a shove of 6 that pushes 70 px.

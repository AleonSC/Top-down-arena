# Nunchaku rework (design)

Status: **mockup** (Jan 1): nothing is in the game. Today's weapon: `Docs/Nunchaku.md`.

## The owner's ask (Jan 1)
- Mock up a rework with the **stance change like the recent reworks** (`Docs/LanceRework.md`, `Docs/NodachiRework.md`):
  one **tap** of Alt does a move and leaves you in the other stance, with its own chain. Nothing is held.

Today's Alt already changes stance, but it does nothing on the way and the Twin Windmill has a single attack.

| Stance | Look | For |
|---|---|---|
| **Storm** | crimson, both chucks loose | up close and fast: many hits, then one that throws them |
| **Windmill** | pale wind, both chucks spinning as wheels between blows | holding ground: swats shots, and each swat loads the finisher |

## Mockup: the pick page
<https://claude.ai/artifact/LZ9xj7c3QbAgmr7vUWUgpy>: the whole flow on top with today's beside it, the Storm chain (edit it), the switch (pick one), the Windmill
chain (edit it). Picks are in the page's db, collection `picks`: `chain-storm`, `chain-windmill`, and `whirl`, `noose`, `rotor` or `normal`.
Clips: `Tools/Preview/nunmock.sh 1 <name>=<move>[+<move>...] ...`; the whole flow is
`flow=snap+coil+drum+clap+whirl-in+saw+gate+cross+link+burst-out`. Numbers are first guesses.

| Id | Storm | What |
|---|---|---|
| `snap` | Double Snap | right, left, cracked straight out: 2 x 14, 118 px |
| `coil` | Coil | wrapped round the body and unwound: 26 all round, 128 px, shoves |
| `drum` | Drumroll | six overhand beats walking 46 px: 5 x 8 + 16, 105 px |
| `clap` | Thunderclap (finisher) | both brought together from the sides: 60 in a 175 px cone, launches, stuns 0.8 s |

| Id | Windmill | What |
|---|---|---|
| `saw` | Buzzsaw | one wheel leaned into them: 3 x 7 + 10, 112 px |
| `gate` | Gate | the wheels meet and burst apart: 16, 122 px wide arc, shoves 92 px, bats shots back |
| `cross` | Crosswind | two flat turns, the wind drags them in: 2 x 8 + 10, 145 px round you |
| `link` | Long Link (finisher) | hooked end to end and brought down: 30 + 6 a swat, 262 px line, stuns 0.8 s |
| `rise` | Updraft (spare) | both wheels up through them: 18, launches 0.55 s |

Today's steps (`t1`-`t5`) can be put back into either chain on the page.

| Ids | Switch | Into Windmill | Into Storm |
|---|---|---|---|
| `whirl-in`, `burst-out` | Whirl Back & Break Through (in the flow) | a 92 px hop back: 16, shoves, bats shots back | a 150 px dash through them: 2 x 6 + 18, launches |
| `noose-in`, `throw-out` | Noose & Hammer Throw | hauls one in from 184 px: 12 + 10, stuns | swings the nearest round and lets go: 10, then 26 where it lands |
| `rotor-in`, `fall-out` | Rotor & Hammerfall | flies 112 px over them: 18 where it lands | straight up and down: 32, 122 px round, stuns 0.6 s |
| `normal` | no stances | Alt is one big move on a cooldown (shown with Crosswind) | |

## Open until built
- The switch move's cooldown: 5 s each way like the Nodachi's; in between, Alt only changes stance.
- The Windmill's wheels keep today's touch damage, swats and 75% walking speed; Iron Links keeps working on both.
- Hit and sound of each new move; the bots' choice of stance.

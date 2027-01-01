# Wind Clash rework (design)

Status: **built** (Jan 1): both chains as they came and Tailwind and Thunderclap as the switch (the owner's pick); the spares, Undertow and Backdraft are only in the
mockup. The rules: `Core/WindClash.cs`; each move's numbers: `Core/WindClashMotion.cs`; its poses: `Game/Views/Models/WindClashMoves.cs`.

## As built
- Damage and sizes are the tables' below. One target: about 50 damage a second in Gust, as before the rework (Gust's hits went up by about 28% over the mockup's for it); Whirl does less: it trades that for throws, stuns and hits on whole crowds.
- The next step counts once the last has played; a chain starts over 0.9 s after its last step. Alt cuts a step short, and the new stance starts at its first step.
- Each switch has its own 4 s limit; until it's ready Alt changes the stance without the move.
- The Twister's four hits do 25% more, as all hits on someone in the air do. Heavies and bosses are hurt but never moved.
- Gale Force (+20% reach, +30% shove), Homing Rounds and extra projectiles count for every move.
- Bots: Tailwind into two or more ahead; back to Gust when one at most is left near, or by Thunderclap under fire.
- The old combo and the Tempest are gone.

## The idea
- Two stances, and one **tap** of Alt does a move of its own and leaves you in the other one: from **close-range attacks**
  to **medium areas** (owner, Jan 1). Nothing is held down.
- **Fallback:** if the owner doesn't like it, one chain and a normal Alt (the old Tempest, or both switch moves as one Alt).

| Stance | Look | For |
|---|---|---|
| **Gust** (close) | tall, side on, one palm out ahead | quick blows at whoever is within arm's reach (105 to 150 px) |
| **Whirl** (area) | low and wide, a ball of air turning between the hands | a crowd: areas 110 to 170 px round you |

## Mockup: the pick page
<https://claude.ai/artifact/GRwP4SabvxHTKY7KqyfbH8>: both stances and both switches as one take beside today's combo, then a chain builder for each stance, the switch moves and the normal Alts.
Picks are in the page's db, collection `picks` (`stances` or `normal`, `chain-gust`, `chain-whirl`, `sw-tail` or `sw-under`, `today-alt` or `a-both`).
Clips: `Tools/Preview/windmock.sh 1 <id> ...`, `show` for the whole take; `game` is the built weapon played by the game. Damage numbers are first guesses.

| Id | Gust stance (close) | What |
|---|---|---|
| `palms` | Twin Palms | two balls of packed air, 13 each, 105 px ahead |
| `scythe` | Scythe Kick | spinning kick with a flat blade of wind, 23, 112 px across the front |
| `updraft` | Updraft | a spout under everyone right before you, 26, launches them |
| `ram` | Point Blank (finisher) | both palms at once, 50, 150 px ahead, throws back, stun |
| `flurry` | Palm Flurry (spare) | six fast palms, 6 each, 100 px |
| `cross` | Cross Cut (spare) | two crossed blades, 18, 112 px |
| `crescent` | Crescent (spare) | the old combo's, 18 |

| Id | Whirl stance (area) | What |
|---|---|---|
| `drag` | Drag Wind | 14, pulls in everyone within 170 px |
| `wheel` | Wind Wheel | two turns, 9 each, 135 px round you |
| `twister` | Twister | 80 px ahead, 112 px round: they spin in it off their feet, 4 hits of 5 |
| `down` | Downburst (finisher) | ride up, slam down, 32, 158 px, flattens and stuns |
| `lap` | Slipstream Lap (spare) | a run round them that bunches them up, 14 |
| `ring` | Clash Ring (spare) | the old combo's, 22, 112 px |

| Id | Alt tap | What |
|---|---|---|
| `tail` | Tailwind, into Whirl | a 96 px dash into the middle of them, 14, leaves them all round you |
| `clap` | Thunderclap, into Gust | 26, 145 px ahead, claps everyone round you into a stunned knot before you, pops small shots |
| `undertow` | Undertow, into Whirl | 14, drags in everyone within 260 px, pops small shots |
| `draft` | Backdraft, into Gust | a 64 px leap back that drags everyone within 200 px after you, 18, pops small shots |


# Lance rework (design)

Status: **mockup** (Jan 1): waiting for the owner's picks. Nothing is in the game.

## The idea
- A trial of **stance changes for every melee weapon**: one **tap** of Alt does a move, and you're in the other stance
  with its own moves. Nothing is held down (owner, Jan 1).
- **Fallback:** if the owner doesn't like it, the Lance keeps one chain and gets a normal Alt.

| Stance | Look | For |
|---|---|---|
| **Shield** | blue light, shield up, the lance in one hand over its rim | standing your ground: keeps them off you |
| **Rush** | amber light, shield on the back, both hands on the lance | going through them: every step covers ground |

## Mockup: the pick page
<https://claude.ai/artifact/UToHicpwEdVupYYzgrWCBs>: both stances and both switches as one take beside today's Lance, then a chain builder.
Picks are in the page's db, collection `picks` (`stances` or `normal`, and `chain-lance`).
Clips: `Tools/Preview/lancemock.sh 1 <id> ...`, `loop` for the whole take. Numbers are first guesses.

| Id | Shield stance | What |
|---|---|---|
| `jab` | Rim Jab | thrust over the shield's rim, 14 |
| `bash` | Shield Bash | 12, punches one foe 80 px back into the others (Impact) |
| `sweep` | Wide Sweep | today's, 16 |
| `breach` | Breaching Thrust (finisher) | today's, 40 down 205 px, throws back 160 px, stun 1 s |
| `low` | Low Jab (in Rim Jab's place) | 14 under the shield, slows |

| Id | Rush stance | What |
|---|---|---|
| `run` | Running Thrust | 16, 60 px forward |
| `hoist` | Hoist | 20, lifts one foe on the point and throws it into the rest (Impact 10) |
| `ride` | Ride Through | 24, a 186 px dash that throws them to both sides |
| `timber` | Timber (finisher) | 44 along a 240 px line, launches |
| `whirl` | Pennant Whirl (in Hoist's place) | 18 all around |

| Id | Alt tap | What |
|---|---|---|
| `vault` | Pole Vault, into Rush | 200 px leap over them, 22 where it lands |
| `follow` | Follow the Lance, into Rush | 24 thrown, runs after it, 12 when it's pulled free |
| `hook` | Hook & Haul, into Shield | today's Alt (260 px) ending in a shield bash, 20 and a stun; the next step is the Breaching Thrust |
| `drop` | Shield Drop, into Shield | 18 in a 120 px ring, shoves |

## Open
- The limit on switching (a cooldown each way, or a full chain first).
- Bots: when they tap Alt, and which melee weapon is next.

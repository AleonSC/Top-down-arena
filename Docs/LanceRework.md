# Lance rework (design)

Status: **built** (Jan 1, protocol 661): both stances and both switches, the chains as shown on the pick page.
Left out, mockups only: Low Jab, Pennant Whirl, Brace, Follow the Lance, Shield Drop.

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
The mockups' code is gone (git history has it). Numbers are first guesses.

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

## In the game
- Shield: Rim Jab, Shield Bash, Wide Sweep, Breaching Thrust. Alt: Pole Vault, into Rush.
- Rush: Running Thrust, Hoist, Ride Through, Timber. Alt: Hook & Haul, into Shield; the next press is the Breaching Thrust. A heavy or a boss hauls the knight to it instead (`LocalHookFly`).
- Switching: **4 s cooldown each way**, each its own, so you can go straight back.
- Changed from the clips: the Shield stance plays 15% faster and the Rush stance 25% (`LanceMotion.ShieldPace`, `RushPace`), and the Shield Bash
  reaches 130 px, so held Fire doesn't miss with it at lance range.
- Bots vault onto someone just out of reach while healthy, and hook their way back to the shield when hurt, shot at or with one at range.
- Code: `Core/Lance.cs`, `Core/LanceMotion.cs`, `Game/Views/Models/LanceMoves.cs`, `Game/LanceFxLook.cs`. One move:
  `LANCESTEP=1..10 Tools/Preview/shot.sh`; the whole loop: `NJKIT=Knight NJKEYS="fire 5-84;alt 92-94;fire 134-255;alt 268-270" Tools/Preview/ninja.sh 6,0,360 x=fire:Lance`.

## Open
- Which melee weapon is next.

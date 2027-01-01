# Rapier rework (design)

Status: **mockup** (Jan 1): waiting for the owner's picks. Nothing is in the game.

## The idea
- The owner's ask: a stance change like the other melee weapons. One **tap** of Alt does a move of its own and leaves you in the other stance.
- If stances don't please, the Rapier keeps one chain and a normal Alt.

| Stance | Look | For |
|---|---|---|
| **Point** | violet light, blade level at the foe | one foe or a boss: every move goes down one line |
| **Edge** | rose light, blade back over the shoulder | a crowd: cuts all around, on the move |

Today: 130 px thrusts for 18, Tempo (to 20) takes the wait from 0.48 s to 0.16 s, and Alt is the Riposte guard.

## Mockup: the pick page
<https://claude.ai/artifact/Pu76j7VGYNNGjcVnKw1pcy>: both stances and both changes as one take beside today's Rapier, then a chain builder.
Picks are in the page's db, collection `picks` (`stances` or `normal`, and `chain-rapier`).
Clips: `Tools/Preview/rapmock.sh 1 <clip> ...`, `loop` for the whole take. **Damage and times are first guesses**; none of them is in the clips.

| Id | Point | What | First guess |
|---|---|---|---|
| `thrust` | Thrust | a quick stab down the line | 18 |
| `double` | High and Low | a stab at the head, then one at the legs | 10 + 12 |
| `envelop` | Envelop | circles the foe's guard, then flicks it up | 18, stun 1 s |
| `heart` | Heartseeker (finisher) | a held breath, then a lunge through the line | 44 along 180 px |
| `flurry` | Hundred Points (in High and Low's place) | six stabs, the last one hardest | 5 x 4 + 10 |
| `over` | Over the Top (in Envelop's place) | a leap that stabs down over the guard | 24, stun 0.8 s |

| Id | Edge | What | First guess |
|---|---|---|---|
| `cut` | Crossing Cut | a wide cut across the front | 14 |
| `moulinet` | Moulinet | cuts back, rolls overhead, cuts again | 10 + 14 |
| `pirouette` | Pirouette | two turns, all around | 10 + 14 |
| `flourish` | Flourish (finisher) | four flying crescents, then a big one, and a bow | 4 x 7 + 26, to 300 px |
| `hem` | Hem Cut (in Moulinet's place) | a low spin that trips everyone round you | 20, stun 0.8 s |
| `rose` | Rose (in Flourish's place) | five petals of light that burst as it lands | 14 + 30 in 148 px |

| Id | Alt tap | What | First guess |
|---|---|---|---|
| `passata` | Passata, into Edge | spins through them (118 px); every cut opens at once a beat later | 24 |
| `riposte` | Riposte, into Point | the blade wheels and sends shots back, then a lunge | 30 |
| `kick` | Kick-Off, into Edge (in Passata's place) | stab, boot, backflip, and a crescent as it lands | 10 + 8 + 16 |
| `fleche` | Fleche, into Point (in Riposte's place) | a flying lunge that runs past them | 32 over 100 px |

## Open
- The limit on switching: the Lance's and the Nodachi's cooldowns are the model.
- **Tempo:** the clips build it across both stances (+1 a swing that hits). Keep it that way, or only in Point?
- Whether the Riposte's wheel replaces today's held guard (proposed: yes, as it is one tap).
- Bots: when they tap Alt.

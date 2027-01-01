# Rapier rework (design)

Status: **built** (Jan 1): the two chains, Passata and Riposte, as the mockup shows them (owner: "build the rapier stances as is in the preview"); the six spares
are only in the mockup. The rules: `Core/Rapier.cs`; each move's poses, numbers and feel: `Core/RapierMotion.cs`.

## As built
- Damage and times are the tables' below. One target: about 84 damage a second on Point (85 before the rework).
- **Tempo** builds in both stances, a stack a blow that hits (not one an enemy), and plays the chains up to 2.3 times as quick. The switches keep their own pace.
- **Switching:** 5 s each way; until then Alt changes stance without the move. Alt cuts a step short, and the new stance starts at its first step.
- The Riposte's wheel replaces the held guard, its charge and the long lunge; the old Flourish on Alt is gone.
- Small steps carry you only while you stand still and stop short of an enemy; the lunges always go. Passata goes straight through.
- Extra projectiles: one more enemy a stab, +10% damage on every other move.
- Bots tap Alt into Edge with three or more enemies near, and back to Point for the last one or when shots come in.

## The idea
- The owner's ask: a stance change like the other melee weapons. One **tap** of Alt does a move of its own and leaves you in the other stance.
- If stances don't please, the Rapier keeps one chain and a normal Alt.

| Stance | Look | For |
|---|---|---|
| **Point** | violet light, blade level at the foe | one foe or a boss: every move goes down one line |
| **Edge** | rose light, blade back over the shoulder | a crowd: cuts all around, on the move |

Before: 130 px thrusts for 18, Tempo (to 20) takes the wait from 0.48 s to 0.16 s, and Alt was the Riposte guard.

## Mockup: the pick page
<https://claude.ai/artifact/Pu76j7VGYNNGjcVnKw1pcy>: both stances and both changes as one take beside today's Rapier, then a chain builder.
Picks are in the page's db, collection `picks` (`stances` or `normal`, and `chain-rapier`).
Clips: `Tools/Preview/rapmock.sh 1 <clip> ...`, `loop` for the whole take. `game` is the built Rapier played by the game, the rest is acted out.

| Id | Point | What | Damage |
|---|---|---|---|
| `thrust` | Thrust | a quick stab down the line | 18 |
| `double` | High and Low | a stab at the head, then one at the legs | 10 + 12 |
| `envelop` | Envelop | circles the foe's guard, then flicks it up | 18, stun 1 s |
| `heart` | Heartseeker (finisher) | a held breath, then a lunge through the line | 44 along 180 px |
| `flurry` | Hundred Points (in High and Low's place) | six stabs, the last one hardest | 5 x 4 + 10 |
| `over` | Over the Top (in Envelop's place) | a leap that stabs down over the guard | 24, stun 0.8 s |

| Id | Edge | What | Damage |
|---|---|---|---|
| `cut` | Crossing Cut | a wide cut across the front | 14 |
| `moulinet` | Moulinet | cuts back, rolls overhead, cuts again | 10 + 14 |
| `pirouette` | Pirouette | two turns, all around | 10 + 14 |
| `flourish` | Flourish (finisher) | four flying crescents, then a big one, and a bow | 4 x 7 + 26, to 300 px |
| `hem` | Hem Cut (in Moulinet's place) | a low spin that trips everyone round you | 20, stun 0.8 s |
| `rose` | Rose (in Flourish's place) | five petals of light that burst as it lands | 14 + 30 in 148 px |

| Id | Alt tap | What | Damage |
|---|---|---|---|
| `passata` | Passata, into Edge | spins through them (118 px); every cut opens at once a beat later | 24 |
| `riposte` | Riposte, into Point | the blade wheels and sends shots back, then a lunge | 30 |
| `kick` | Kick-Off, into Edge (in Passata's place) | stab, boot, backflip, and a crescent as it lands | 10 + 8 + 16 |
| `fleche` | Fleche, into Point (in Riposte's place) | a flying lunge that runs past them | 32 over 100 px |

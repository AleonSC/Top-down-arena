# Halberd rework (design)

Status: **mockup** (Jan 1): nothing is in the game. A trial of a stance change for every melee weapon, on the Halberd first.

## The owner's ask
- Alt changes stance, and **the change is a move of its own** each way.
- Shown in order: the first stance's chain, the stance change move, the second stance's chain.
- If stances don't please, the Halberd gets a normal Alt instead.

## Mockup
Pick page: <https://claude.ai/artifact/W6UE7PrNRsR3ynXUmxzjRH>. Picks are in its db (`picks`): `chain-reaper` and `chain-pike` (the chains built), `sw-...` (the switch), `alt-...`
(a normal Alt, so no stances). Clips: `Tools/Preview/halmock.sh 1 <clip> ...`; `today-rend` is played by the game, the rest is
acted out. **Damage and times are first guesses**; none of them is in the clips.

| Stance 1: Reaper (wide, for a crowd) | What | First guess |
|---|---|---|
| Sweep | wide cut across the front | 30 |
| Return Sweep | the same back | 24 |
| Low Reap | low spin that trips | 24, stun 0.9 s |
| Reaping Wheel | two turns, the second throws out 35 px | 12 + 28 |
| *Overhead Chop* (spare) | straight down in a line | 44, stun 0.8 s |
| *Rising Hew* (spare) | rips up, launches a cone | 30 |

| Stance 2: Pike (one line, for a row or a boss) | What | First guess |
|---|---|---|
| Thrust | 232 px line | 20 |
| Second Thrust | 240 px line | 24 |
| Butt Stroke | uppercut with the other end | 18, stun 1.1 s |
| Ground Rend | today's Alt as the finisher: a crack to 372 px that erupts and launches | 44 |
| *Flurry* (spare) | four quick stabs and a big one | 4 x 7 + 20 |
| *Lunge* (spare) | charge through the line (96 px) and back | 30 |

| Switch | Into Pike | Into Reaper | Limit |
|---|---|---|---|
| Hook and Whirl | hooks the crowd and hauls it into a line ahead, 14 | spin that bats everyone to the blade's edge and pops small shots, 18 | 6 s each |
| Vault and Retreating Reap | pole-vault (96 px), spike-first landing, 24, stun 0.5 s | leap back 84 px while sweeping, 20 | 6 s each |

Normal Alt instead: Ground Rend as today, Hook, or Vault.

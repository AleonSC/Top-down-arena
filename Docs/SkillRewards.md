# Skill rewards: timing, counters, Flow and grades

Status: **built** (Dec 2026, protocol 617). Numbers are first guesses to tune by play.

## Why

An audit asked where good play pays off. Bots playing Survival as a solo DPS Soldier (14 seeds a row, before this) showed
that dodging is worth a lot, and that aiming at a good moment, parrying and grazing are worth little:

| Bot | Survives (min) | Against the expert, same seeds |
|---|---|---|
| Casual | 4.0 | -3.0 ± 0.6 |
| Good | 5.3 | -2.0 ± 0.8 |
| Expert | 7.0 | |
| Expert, never dodges | 5.7 | -1.7 ± 0.8 |
| Expert, never parries | 6.7 | -0.6 ± 0.5 |
| Expert, grazes give nothing | 7.5 | +0.2 ± 0.3 (nothing measurable) |

## Decisions (owner)

| Question | Decision |
|---|---|
| Which to build? | All four: timing payoffs; fewer, deadlier bullets; counter hits; the Flow bar with boss grades. |
| What should playing well give? | Both, kept apart: good timing gives **short bonuses in the fight**; Flow and grades only raise **score and rank XP**, so strong players don't snowball. |
| Parry | Changes `PowerStacking.md`'s "parry stays as it is": a perfect parry now also opens the attacker. |

## The rules

**Perfect dodge** (`Core/PerfectDodge.cs`). A hit that would have landed in the first **0.12 s** of a dodge: the dodge comes
straight back and the ultimate comes **2 s** sooner. It counts a hit on you or on the spot you just left (0.12 s of a dash is
already most of a body away). Shots, leaps, charges, sword and fist strikes count. The dodge it gives back can't be perfect
again, so a wall of bullets doesn't chain. Phase Shift and Grapple (move swaps) have none.

**Open** (same file). A perfect parry leaves the attacker open: **1.5x damage from everyone for 2 s**, under a broken gold ring.
A boss can be opened once every 6 s. It never stacks with an enemy's own 1.5x window (the Warden exposed, a Hook Thrower
after a miss, ...).

**Counter hit** (`Core/CounterHits.cs`). The first hit on an enemy that is winding up (a shooter's glow, a lunger's coil, a raised
sword, fist or foot) cancels the attack, dazes the enemy and deals **20% of its max health** on top (10% for elites and heavies). Weapons
and abilities both do it; minions, burns and bleeds don't. It has to be a *fresh* hit: an enemy a player hit in the last
0.5 s can't be countered, so holding fire isn't timing. Once every 3 s per enemy. Bosses and mini-bosses never.

**Flow** (`Core/Flow.cs`). 0 to 100 each, over the enemies left on the HUD. Kill +0.5, graze +1, elite +4, counter +4,
perfect dodge or parry +6, boss +20. **A hit halves it**, a tick of burning or bleeding doesn't, going down empties it. It
doesn't drain with time. It multiplies the score of your own kills, up to **4x**, and your average over the run adds up to
**+50% of the wave XP** to your rank.

**Boss grades** (`Core/BossGrades.cs`). Each player's own, by the health they lost in the fight as a share of their max:

| Grade | Health lost | Rank XP |
|---|---|---|
| Flawless | none | 80 |
| S | up to 25% | 50 |
| A | up to 75% | 25 |
| B | up to 150% | 10 |
| C | more | 0 |

Going down caps it at B. Healing doesn't undo a loss. It shows on BOSS CLEARED, in the wave report and in the rank report;
the profile keeps the best against each boss (Records > Bosses).

**Fewer, deadlier bullets** (options A and D of `LateGamePressure.md`). Enemy fire rate tops out at **1.5x** (was 2x), the bullet
budget at **65** (was 85), and enemy damage grows **0.5 points a step more** on every difficulty (Normal 3.5%, was 3%).

## What the bots say

The same solo Survival runs, 14 seeds a row. A bot doesn't try for any of this: it dodges early and never waits for a wind-up, so
this shows the balance holds, not what the rules are worth to a player who goes for them.

| Bot | Survives before | Now | Perfect dodges, parries, counters a minute | Average Flow (score) |
|---|---|---|---|---|
| Casual | 4.0 min | 4.1 | 0.1, 0.4, 2.1 | 29% (x1.9) |
| Expert | 7.0 min | 6.7 | 0.4, 2.2, 4.9 | 60% (x2.8) |

- **Balance:** no skill level's survival moved beyond the noise (casual +0.1 ± 0.2 min, good -0.3 ± 0.8, expert -0.3 ± 0.6).
- **The rewards alone** (new bullets on both sides) are worth +0.3 ± 0.6 min to the expert and +0.4 ± 0.3 to the casual bot: no snowball.
- **Flow** first gave +1 a kill; casual bots then averaged x2.4 against the expert's x3.2, so a kill is worth half that (these two Flow figures: 8 seeds).

**Bursts and trails** ask the bullet budget too (the owner's call, Dec 24): a Mortar bomb, a Volatile elite and a Death Throes burst throw
what there's room for, at least a quarter, and an Ember drops no spark on a full screen. At internal wave 21 with two players
(budget 78) they used to put 128-153 shots up in 3 of 12 seeds; the most is now 92. The other nine seeds didn't change.

## Where it shows

`Game/SkillLook.cs` (effects, the words over your own, the Flow bar, grade stamps), `Game/SkillSoundBank.cs` (two sounds), a **Timing** row
in the results and the Tab screen. Previews: `SKILL=dodge,0.12|counter,0.07|open`, `FLOW=<0-100>[,<seen>]`,
`WAVECLEARED=beaten GRADE=<grade>` (`Tools/Preview/ShotSkill.cs`). Tests: `perfectdodge`, `parryopen`, `counterhit`, `flow`, `bossgrades`.

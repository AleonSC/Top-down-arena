# Treant Rod rework (design)

Status: **built** (Jan 1): Fire is Root Lash, Bramble Sweep, Treant's Fist; the Alt is Uproot. Rules `Core/TreantRod.cs`, look `Game/Views/Models/TreantRodMoves.cs`.
The other moves below are only in the mockup.

## As built
- **Fire**: 15, 16, 40 at 0.5, 0.5, 0.9 s: about 37 damage a second. The lash and the sweep heal the allies they touch 10. The fist comes up at the cursor, 50 to 250 px away.
  The chain is the same in both stances (owner).
- **Uproot, out** (tap): 12 in 60 px. It walks to the nearest enemy within 360 px of you and punches, 22 and 22, then a 1 s breath: about 22 a second.
- **Uproot, planted** (tap again): a leap of up to 350 px; 30 in 110 px, roots 1.5 s, heals allies within 200 px 20 (not you).
- **The price of walking** (owner): no healing root and no seeds. Its body still blocks bullets.
- 4 s between changes, as on the Lance. A new Treant comes up planted.
- **Cards**: Deep Roots covers the lash, the sweep's reach and all its healing. +1 projectile grows the Treant, and its fist 15%.
- **Bots** send it walking when an enemy is in its reach and nobody is hurt, and plant it on two or more enemies, or when a teammate is under 60% health.

## The idea
- **You and the Treant fight as a pair.** Today Fire is one whip on repeat and the Treant only stands there.
- **Fire becomes a chain of three**, and the Treant joins in on the big steps.
- **Roots are solid wood in 3D** (bark, thorns, leaves), the one tying you to the Treant too.
- **Stances:** the rod isn't a melee weapon, so the stance change tried on the Lance (`LanceRework.md`) goes to the Treant: **Uproot** takes it from
  planted to walking and back, each change a move of its own. The mockup shows both changes; your Fire chain is the same in both.

## Mockup: the pick page
<https://claude.ai/artifact/CEzYUWtqSaAxkjgQzY2sjs>: the Fire chain builder, one Alt to pick, and the rod of today to compare.
Picks are in the page's db, collection `picks` (`chain-fire`, and an Alt's id). Clips: `Tools/Preview/treantmock.sh 1 <id> ...`. Numbers are first guesses.

| Id | Fire | What | Numbers |
|---|---|---|---|
| `lash` | Root Lash | today's whip, as a root that snakes up off the floor | 15, 250 px, heals 10 |
| `sweep` | Bramble Sweep | the root dragged across everything in front | 16, 176 px, shoves 30 px, heals 10 |
| `rise` | Rising Roots (finisher) | rod into the floor; six roots burst up along the line and flower | 34, 260 px, launches, heals 15 near it |
| `fork` | Forked Root (in Root Lash's place) | the lash splits in three | 12 a branch, 240 px |
| `reel` | Snare & Smash (in Bramble Sweep's place) | catches the farthest enemy, hauls it to the Treant, which flattens it | 10, then 30 in 62 px |
| `fist` | Treant's Fist (finisher, in Rising Roots' place) | the Treant punches into the floor and its fist comes up under them | 40 in 74 px, launches |

Proposed chain: `lash`, `sweep`, `rise`: about 34 damage a second (today 27), plus the Treant's seeds (7.5).
Picked chain: `lash`, `sweep`, `fist`: about 37, plus the seeds.

| Id | Alt (in place of Replant) | What | Numbers |
|---|---|---|---|
| `uproot` | Uproot | the Treant tears loose and fights on foot; tap again and it leaps and plants itself | punches 22; landing 30 in 110 px, roots them 1.5 s, heals 20 |
| `swing` | Root Swing | the root grabs the Treant and flings you to it, feet first | 360 px reach, 25 in 92 px, heals 15 |
| `fruit` | Windfall | the Treant throws a fruit to each ally and a spiked one at the enemy | heals 35 each, 30 in 72 px |

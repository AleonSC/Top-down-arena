# Treant Rod rework (design)

Status: **picked** (Jan 1), not built: Fire is Root Lash, Bramble Sweep, Treant's Fist; the Alt is Uproot. Nothing is in the game.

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

## Open
- Uproot: if picked, should Fire get its own steps while the Treant walks? And while it walks there is no healing root and no bullet blocking; is that the price?
- The `Deep Roots` card and +1 projectile (a bigger Treant) on a chain.
- Bots: when they tap the new Alt.

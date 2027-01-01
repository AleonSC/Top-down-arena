# Shuriken rework (design)

Status: **mockup** (Jan 1, 2027), waiting for the owner's picks: one Fire, one Alt. Nothing is in the game.
The DPS Ninja's Shuriken only, not the Tank's Fuma Shuriken. Today's Great Star stance: [`GreatStar.md`](GreatStar.md).

Pick page: <https://claude.ai/artifact/L2oauDzf9iKQANntGxTov7>
Clips: `Tools/Preview/starmock.sh 1 <id> ...` (`today` and `today-alt` are the game's own). Numbers are first guesses; today is
3 x 9 every 0.35 s plus the returns, about 111 DPS on one enemy.

| Id | Fire | What | Numbers |
|---|---|---|---|
| `crosscut` | Crosscut | a fan of three that stick; a star from each hand bows out, crosses in the crowd and is caught; a leap flinging five | 3 x 10 / 2 x 14 cutting / 5 x 12, ~1.5 s, ~107 DPS |
| `skip` | Skipping Stars | one heavy star skips from enemy to enemy; the third throw is two that come back to the hand | 24, then 12 a skip, 3 skips (third throw 5), ~111 DPS |
| `buzzsaw` | Buzzsaw | stars keep sawing in the enemy; the third in the same one bursts them all out into those around | 12, saw 3 every 0.25 s, burst 90, shards 14, ~105 DPS |

| Id | Alt (in place of the Great Star stance) | What | Numbers |
|---|---|---|---|
| `reel` | Reel In | every stuck star tears loose, drags its enemy closer, whirls once round you and is caught | 12 each, pulls 40 px, ~4 s |
| `grind` | Grindstone | the Great Star grinds at the cursor, drawing enemies in, then flies home | ~1 s, pulls from 120 px, ~8 s |
| `rider` | Star Rider | jump on the Great Star, steer it through them, tap again to flip off | 300 px, up to 1.5 s, throws enemies aside |
| `wire` | Wire Bind | three stars on steel wire, one haul into a heap | 3 targets, stun 1 s, ~8 s |

Recommended: **Crosscut + Reel In**; the stars Crosscut leaves in enemies are what Reel In pulls back.

## Open questions
1. Reel In needs stuck stars, so with Skipping Stars it would pull only what the last throws left. Buzzsaw gives it plenty.
2. Does the Great Star go if neither Grindstone nor Star Rider is picked?

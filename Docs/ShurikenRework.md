# Shuriken rework (design)

Status: **mockup** (Jan 1, 2027), the owner picked **Skipping Stars** (Fire); the Alt is still open. Nothing is in the game.
The DPS Ninja's Shuriken only, not the Tank's Fuma Shuriken. Today's Great Star stance: [`GreatStar.md`](GreatStar.md).

Pick page: <https://claude.ai/artifact/L2oauDzf9iKQANntGxTov7>
Clips: `Tools/Preview/starmock.sh 1 <id> ...` (`today` and `today-alt` are the game's own). Numbers are first guesses; today is
3 x 9 every 0.35 s plus the returns, about 111 DPS on one enemy.

| Id | Fire | What | Numbers |
|---|---|---|---|
| `crosscut` | Crosscut | a fan of three that stick; a star from each hand bows out, crosses in the crowd and is caught; a leap flinging five | 3 x 10 / 2 x 14 cutting / 5 x 12, ~1.5 s, ~107 DPS |
| `skip` | Skipping Stars | one heavy star skips from enemy to enemy; the third throw is two that come back to the hand | 24, then 12 a skip, 3 skips (third throw 5), ~111 DPS |
| `buzzsaw` | Buzzsaw | stars keep sawing in the enemy; the third in the same one bursts them all out into those around | 12, saw 3 every 0.25 s, burst 90, shards 14, ~105 DPS |

The Alt keeps today's rule (owner, Jan 1: "the same where you draw the path"): tap Alt for the Great Star, hold Fire to draw a route
(900 px of ink), let go. The options differ in what the star does with the route.

| Id | Alt | What | Numbers |
|---|---|---|---|
| `star` | Great Star | today's rule as it is, new moves: taken out with a whirl overhead, the route drawn with the free hand, a discus throw, caught with a skid | 60 out, 30 home (as today) |
| `ink` | Ink Cut | the line stays on the floor; once the star is caught, the line itself cuts and launches everyone on it | 45 out, 20 home, line 45 |
| `pool` | Whirlpool | the first page's Grindstone (the owner's pick there) with the route: the star stops where the route ends and grinds there, drawing enemies in, then flies home | 45 along it, 8 a hit for 0.8 s, pulls from 120 px |
| `ride` | Ride the Route | jump on; the star carries you along the route and home, throwing enemies aside | 60 out, 30 home, 470 px/s |

Recommended: **Skipping Stars + Whirlpool**, the owner's two first picks with the path kept.

## Open questions
1. Ride the Route: can shots hit you while you ride, and does a wall on the route end it?

# Shuriken rework (design)

Status: **built** (Jan 1, 2027): the owner's picks, **Skipping Stars** (Fire, `skip`) and **Ride the Route** (Alt, `ride`).
The DPS Ninja's Shuriken only, not the Tank's Fuma Shuriken. Code: `Core/SkipStars.cs`, `Core/GreatStar.cs`, `Game/Views/Models/StarMoves.cs`; the
Alt's rules: [`GreatStar.md`](GreatStar.md). Test: `Tools/SimTest/run.sh 1 30 shuriken`. Preview: `Tools/Preview/ninja.sh 1 x=fire:Shuriken y=ride:Shuriken`.

As built, where the table below left it open:
- A star goes for the nearest enemy within 220 px it hasn't hit yet, then for one it has (never the same one twice running). The third throw's two stars
  spend the skips they have left on the way home, so a lone enemy still takes about 118 DPS. A pause of 1.2 s starts the three throws over.
- An extra projectile: 2 more skips and +25% damage a star. Barbed Stars: 1 more skip, skips +40%.
- Ride: one boss takes 90 a ride (60 out, 30 home), so the Alt is for getting about and clearing crowds; Fire is the single-target damage.

Pick page: <https://claude.ai/artifact/L2oauDzf9iKQANntGxTov7>
Mockup clips: `Tools/Preview/starmock.sh 1 <id> ...`. Numbers were first guesses; the weapon before was 3 x 9 every 0.35 s plus
the returns, about 111 DPS on one enemy.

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

## Answered
1. Ride the Route: shots can hit you while you ride (only the touch of ordinary enemies doesn't), and a wall or crate on the route ends it.

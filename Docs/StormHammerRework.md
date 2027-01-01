# Storm Hammer rework (design)

Status: **built** (Jan 1). The owner picked **Charged Slam** for the Alt and the chain as proposed: **Hurl, Crescent, Ricochet, Skyfall** (Storm Tether left out).

## As built
Rules `Core/StormHammer.cs`, times and poses `Core/StormHammerMotion.cs`, moves `Game/Views/Models/StormMoves.cs`, effects `Game/StormFxLook.cs`. Weapon damage 46 (58 a second measured; 60 before).

| Move | Time | Damage | Also |
|---|---|---|---|
| Hurl | 0.74 s | 46, one enemy | stun 0.4 s, arcs to 3 |
| Crescent | 0.98 s | 25 out, 25 back | a 240 px loop |
| Ricochet | 1.14 s | 23 a bounce, 5 bounces | 3 at most on one enemy, 260 px between them |
| Skyfall | 1.6 s | 92 in 112 px | at the cursor (90-380 px), stun 0.9 s, thrown up |
| Charged Slam (Alt) | 1.62 s, lands at 0.78 s | 80 in 280 px, then a 58 bolt on each | stun 1.3 s, thrown up, 9 s cooldown |

- The chain starts over 0.9 s after a throw ends, or when the parry is raised.
- Extra projectiles: +15% damage, 1 more arc, 1 more bounce. Forked Thunder: 1 more arc and bounce.

## The owner's ask (Jan 1)
- New moves for the Storm Hammer, shown as mockups.
- **No stances on this one: one chain and a strong Alt.**

## Mockup: the pick page
<https://claude.ai/artifact/FiJWVQig3yjakiLn18ZFMU>. Picks are in its db (`picks`): `alt-god`, `alt-storm`, `alt-slam`, `alt-bolt` or `today` (the Alt), `chain-throws` (the chain built).
Clips: `Tools/Preview/stormmock.sh 1 <clip> ...`; `today` plays the built one in the game, the rest is acted out.
Damage and times below were first guesses. Before the rework: a throw 40 every 0.7 s; Alt, Thunder Slam, 40 in 280 px every 6 s.

| Clip | The chain | What | First guess |
|---|---|---|---|
| `c-hurl` | Hurl | straight throw, a bolt where it lands, arcs to 3 | 40 |
| `c-crescent` | Crescent | flat and wide, cuts going out and coming back | 22 x 2 |
| `c-ricochet` | Ricochet | bounces between five enemies on lightning | 20 a bounce |
| `c-skyfall` | Skyfall (finisher) | thrown up into the clouds, falls on the crowd | 80, stun |
| `c-tether` | *Storm Tether* (spare) | whirled round you on a rope of lightning | 14 a turn, slow |

| Clip | The Alt (one of them) | What | First guess |
|---|---|---|---|
| `a-god` | Godhammer | he swings, and a giant hammer falls out of the storm on the crowd | 140 in 170 px, stun 1.5 s, 10 s |
| `a-storm` | Whirlstorm | pulls everyone round him for two turns, then hurls them off with the hammer | 30 + 90, stun 0.6 s, 9 s |
| `a-slam` | Charged Slam | three bolts charge the hammer, then today's slam with a bolt on each enemy | 70 + 50 in 280 px, stun 1.3 s, 9 s |
| `a-bolt` | Skybolt | turns into lightning, lands 124 px ahead among them, a bolt on each | 60 + 50 in 200 px, stun 1.2 s, 9 s |

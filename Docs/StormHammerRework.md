# Storm Hammer rework (design)

Status: **mockup** (Jan 1): waiting for the owner's picks. Nothing is in the game.

## The owner's ask (Jan 1)
- New moves for the Storm Hammer, shown as mockups.
- **No stances on this one: one chain and a strong Alt.**

## Mockup: the pick page
<https://claude.ai/artifact/FiJWVQig3yjakiLn18ZFMU>. Picks are in its db (`picks`): `alt-god`, `alt-storm`, `alt-slam`, `alt-bolt` or `today` (the Alt), `chain-throws` (the chain built).
Clips: `Tools/Preview/stormmock.sh 1 <clip> ...`; `today` is played by the game, the rest is acted out.
**Damage and times are first guesses**; none of them is in the clips. Today: a throw 40 every 0.7 s; Alt, Thunder Slam, 40 in 280 px every 6 s.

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

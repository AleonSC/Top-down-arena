# Nunchaku rework (design)

Status: **built** (Jan 1, protocol 667). How it plays: `Docs/Nunchaku.md`. This page: the mockup's options and what was picked.

## The owner's picks (Jan 1)
- The switch: **Rotor & Hammerfall** (`rotor`). The counted shots: **the volley** (`volley`); Long Link doesn't spend them.
- Both chains as shown: Double Snap, Coil, Drumroll, Thunderclap; Buzzsaw, Gate, Crosswind, Long Link.
- Set while building: 5 s between switch moves each way; Storm's damage raised to keep the old combo's 95 a second (the first guesses below gave about 70); a volley bolt 10.
- Not picked, so only on the page: Updraft, Whirl Back & Break Through, Noose & Hammer Throw, `finisher`. Their poses and effects: `Tools/Preview/ShotNunMock.cs` at commit 93e70dbc4.

## The owner's ask (Jan 1)
- Mock up a rework with the **stance change like the recent reworks** (`Docs/LanceRework.md`, `Docs/NodachiRework.md`):
  one **tap** of Alt does a move and leaves you in the other stance, with its own chain. Nothing is held.

- **Keep the bullet deflection of today's stance** (Jan 1, after the first page): it's what the Windmill is for now.

Before, Alt already changed stance, but did nothing on the way, and the Twin Windmill had a single attack, which dropped the guard.

| Stance | Look | For |
|---|---|---|
| **Storm** | crimson, both chucks loose | up close and fast: many hits, then one that throws them |
| **Windmill** | pale wind, both chucks spinning as wheels | **deflection**: every small enemy shot that meets a wheel goes back at an enemy |

## Windmill: the deflection
- Standing still or walking, the two wheels deflect, as the Twin Windmill does today (same size, 6 damage a shot, up to 8 counted).
- **The guard stays up while attacking**, each blow with its own reach: Buzzsaw in front of the grinding wheel (the other keeps its side),
  Gate across its whole arc, Crosswind and the wind-up of Long Link all round you, Updraft in front.
- The one opening is Long Link's slam (about 0.45 s).
- The wheels' rims get brighter with each shot turned round, and flash as they turn one.

| Id | What the counted shots do | |
|---|---|---|
| `finisher` | load Long Link | +6 damage each, as the Twin Counter today |
| `volley` | load the way out | Alt back into Storm throws them all back at once, a bolt for each |

## Mockup: the pick page
<https://claude.ai/artifact/LZ9xj7c3QbAgmr7vUWUgpy>: the whole flow on top with today's beside it, the deflection (pick what the counted shots do), the Storm chain
(edit it), the switch (pick one), the Windmill chain (edit it). Picks are in the page's db, collection `picks`: `chain-storm`, `chain-windmill`, `finisher` or `volley`, and `whirl`, `noose`, `rotor` or `normal`.
Clips of the built moves: `Tools/Preview/nunmock.sh 1 flow=snap+coil+drum+clap+rotor+hold:0.8+saw+gate+cross+link+fall`. The numbers below are the mockup's first guesses.

| Id | Storm | What |
|---|---|---|
| `snap` | Double Snap | right, left, cracked straight out: 2 x 14, 118 px |
| `coil` | Coil | wrapped round the body and unwound: 26 all round, 128 px, shoves |
| `drum` | Drumroll | six overhand beats walking 46 px: 5 x 8 + 16, 105 px |
| `clap` | Thunderclap (finisher) | both brought together from the sides: 60 in a 175 px cone, launches, stuns 0.8 s |

| Id | Windmill | What |
|---|---|---|
| `saw` | Buzzsaw | one wheel leaned into them: 3 x 7 + 10, 112 px |
| `gate` | Gate | the wheels meet and burst apart: 16, 122 px wide arc, shoves 92 px, bats shots back |
| `cross` | Crosswind | two flat turns, the wind drags them in: 2 x 8 + 10, 145 px round you |
| `link` | Long Link (finisher) | hooked end to end and brought down: 30 + 6 a swat, 262 px line, stuns 0.8 s |
| `rise` | Updraft (spare) | both wheels up through them: 18, launches 0.55 s |

| Ids | Switch | Into Windmill | Into Storm |
|---|---|---|---|
| `whirl-in`, `burst-out` | Whirl Back & Break Through (in the flow) | a 92 px hop back: 16, shoves, deflects | a 150 px dash through them: 2 x 6 + 18, launches |
| `noose-in`, `throw-out` | Noose & Hammer Throw | hauls one in from 184 px: 12 + 10, stuns | swings the nearest round and lets go: 10, then 26 where it lands |
| `rotor-in`, `fall-out` | Rotor & Hammerfall | flies 112 px over them: 18 where it lands | straight up and down: 32, 122 px round, stuns 0.6 s |
| `normal` | no stances | Alt is one big move on a cooldown (shown with Crosswind) | |

# Twin Blades: a new chain for the 3D view (mockup)

Status: **mockup, waiting for the owner's pick** (Dec 2026). Nothing in the game uses it; the Twin Blades play as they did.
Clips: `Tools/Preview/twin.sh <out>` (`ShotTwin.cs`). Poses: `Game/Views/Models/TwinMoves.cs`. The numbers below are proposals.

**Why:** today's five steps are flat poses made for the view from above. In 3D the whole body can cut, leap and turn.

## The moves (the owner builds a chain of up to six)

| Move | Damage | Next after | Reach and effect |
|---|---|---|---|
| Cross Draw | 2 x 10 | 0.20 s | front |
| Rise and Fall | 2 x 16 | 0.36 s | front |
| Needle Rush | 2 x 14 | 0.32 s | dashes 96 px through enemies |
| Low Reaper | 22 | 0.36 s | all round, trips (0.4 s in the air) |
| Scissor | 26 | 0.28 s | front, pulls in 26 px |
| Rising Spiral | 2 x 14 | 0.46 s | all round, launches (0.7 s) |
| Butterfly | 2 x 14 | 0.48 s | all round, 40 px forward |
| Saw Wheel | 3 x 10 | 0.48 s | a line, 120 px forward |
| Crescent Shear | 44, wave 30 | 0.52 s | wide front |
| Moonfall | 60 | 0.68 s | 100 px circle, launches (0.5 s) |
| Thousand Cuts | 8 x 8, 24 | 0.88 s | front |
| Tempest | 6 x 9, 20 | 0.78 s | all round, pulls in |

Today's chain: 156 damage in 1.5 s (103 a second).

## Twin Fang (alt fire)

It stays as it is (owner), but spins faster for more damage: the same 12 a cut, more often. Today a cut every 0.2 s (60 a second);
options 0.13 s (90) and 0.1 s (120).

## Once picked

Build the chain in `Core/TwinBlades.cs` and `TwinBladesMotion.cs`, drive the picked poses from its steps, drop the other moves, set
`FangRehit` (a constant again) and `FangSpinRate`, and update the README, the bot's reach and the `twinblades` suite.

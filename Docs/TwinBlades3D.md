# Twin Blades: the Crescent Waltz in 3D

Status: **built** (Dec 2026). The owner picked the chain and the spin from twelve moves and three speeds on a pick page.
Rules: `Core/TwinBlades.cs`; timing: `Core/TwinBladesMotion.cs`; 3D poses: `Game/Views/Models/TwinMoves.cs`. Clips: `Tools/Preview/twin.sh <out>`.

**Why:** the old five steps were flat poses made for the view from above. In 3D the whole body can cut, leap and turn.

## The chain

| Step | Damage | Next after | Reach and effect |
|---|---|---|---|
| 1 Cross Draw | 2 x 12 | 0.20 s | 92 px front |
| 2 Rise and Fall | 2 x 18 | 0.36 s | 92 px front |
| 3 Low Reaper | 25 | 0.36 s | 96 px all round, trips (0.4 s in the air) |
| 4 Rising Spiral | 2 x 16 | 0.46 s | 92 px all round, launches (0.85 s: still up when the Moonfall lands) |
| 5 Moonfall | 69 | 0.68 s | 62 px leap, 100 px circle, launches (0.5 s) |

186 damage in 2.06 s (90 a second; raised 15% from the picked numbers, owner Dec 27; hits on enemies in the air do 25% more). The old chain: 156 in 1.5 s (103).

- A launched enemy normally can't go up again until 1.5 s after it lands. The Spiral and the Moonfall ignore that, or the Low Reaper's
  trip would use up their launches. The Low Reaper obeys it.
- The +1 upgrade: a crescent (30) off the Spiral and the Moonfall each. (The old chain's Shear had one for free.)

## Twin Fang (alt fire)

As it was, spinning twice as fast: 12 a cut every 0.1 s, 120 a second (it was 60).

## Not picked

Needle Rush, Scissor, Butterfly, Saw Wheel, Crescent Shear, Thousand Cuts, Tempest: their poses are in git (commit e66df6bc, `TwinMoves.cs`).

# Blood Ravager rework (DPS Hemomancer, second ultimate)

Status: **built. The owner picked `widow`, the Blood Widow** (Jan 2). Rules: `Core/Abilities/Hemomancer/BloodRavager.cs`; look: `Game/BloodWidowLook.cs`; model: `BloodWidow` (`Tools/Blender/stones.py`).

Kept: 9 s (12 s mastered), 1.8 times your speed, the trample, a lash a click (20, 140 px, 3 at once, landing 0.08 s after the click). Only how it looks and how it walks is new.

| Id | Name | What you see | A lash |
|---|---|---|---|
| (before) | Blood Ravager | eight thin legs of blood round a hero who still walks | a leg goes out and back |
| `widow` | Blood Widow | a giant spider of blood and bone heaves up out of a pool, you in it to the waist; it bites what it runs over; at the end it curls up and bursts | a leg rears up and runs the enemy through |
| `scythes` | Scythe Seraph | eight scythe limbs tear out of your spine, spread like wings, then stab down and lift you 70 px; at the end they fold round you and the blades fly apart | a wide slash, then a stab from above, in turn |

Pick page: https://claude.ai/artifact/MTu3YQz6pmiRBnbgPG3N34 (picks in its `db`, collection `picks`)

Clips: `Tools/Preview/ravagermock.sh 2 today widow scythes` (`ShotRavagerMock.cs`; preview only). `today` is the one in the game. The scythes' model: `Tools/Blender/ravager_looks.py`.

## As built

- **Strides** (`RavagerGait`): four legs at a time, 0.13 s a step, feet 84 px out (66 before). About 30 feet a second come down at a run (50 before), so a stomp does 12 (7 before) and shoves 10 px (6 before): the same a second.
- The legs climb out from 0.14 s and stand by 0.66 s, each with a stomp as it lands.
- The spider's leg takes 0.36 s to swing back, but it can lash again after 0.2 s, as before.
- The one who rides is drawn 36 px up; they are hit where they stand on the floor, as before.
- What it strikes or bites hops up 15 px (heavy enemies 4, bosses not at all): looks only.
- Visual effects off: the eight thin legs of before (model `RavagerLeg`), on the new walk.
- The flat look (`BloodRavagerLook.cs`) keeps its thin legs, on the new walk.

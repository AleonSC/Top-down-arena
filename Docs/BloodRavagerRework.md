# Blood Ravager rework (DPS Hemomancer, second ultimate)

Status: **mockups: two looks, waiting for the owner's pick** (Jan 2). Nothing of them is in the game. The rules (`Core/Abilities/Hemomancer/BloodRavager.cs`) and today's look (`Game/BloodRavagerLook.cs`) are unchanged.

Kept: 9 s (12 s mastered), 1.8 times your speed, the trample, a lash a click (20, 140 px, 3 at once). Only how it looks and how the body moves is new.

| Id | Name | What you see | A lash |
|---|---|---|---|
| (today) | Blood Ravager | eight thin legs of blood round a hero who still walks | a leg goes out and back |
| `widow` | Blood Widow | a giant spider of blood and bone heaves up out of a pool, you in it to the waist; it bites what it runs over; at the end it curls up and bursts | a leg rears up and runs the enemy through |
| `scythes` | Scythe Seraph | eight scythe limbs tear out of your spine, spread like wings, then stab down and lift you 70 px; at the end they fold round you and the blades fly apart | a wide slash, then a stab from above, in turn |

Pick page: https://claude.ai/artifact/MTu3YQz6pmiRBnbgPG3N34 (picks in its `db`, collection `picks`)

Clips: `Tools/Preview/ravagermock.sh 2 widow scythes today` (`ShotRavagerMock.cs`; preview only), played by the game's rules: the cast, the hits and their times are real. Models: `Tools/Blender/ravager_looks.py`.

## To settle when one is built

- **Strides.** The mockups walk in longer strides than the game (a step in 0.13 s or 0.17 s, not 0.07 s). Stomps land where the feet do, so there would be fewer of them, each stronger: the same damage a second.
- A lash still hits 0.08 s after the click; the leg takes 0.36 s to come back instead of 0.2 s.
- Visual effects off needs a plain version.

# Exsanguinate rework (Tank Hemomancer)

Status: **built. The owner picked `gallows`** (Jan 2). Rules: `Core/Abilities/Hemomancer/Exsanguinate.cs`; look: `Game/ExsanguinateLook.cs`.

Kept: its one job (yank every nearby enemy in, stunned, and drain them) and today's numbers: 220 px, 10% of max health, 8 s cooldown, 20 drained from each, stunned until they land.
Heavy enemies and bosses stay where they are and are still drained. Only how it looks and how the body moves is new.

| Id | Name | What you see | Drained at |
|---|---|---|---|
| (before) | Barbed Lash | barbed whips hook everyone, braid with their veins and yank them in | 0.88 s |
| `whirlpool` | Red Whirlpool | you spin up off the floor and blood floods out; it turns into a whirlpool that sweeps everyone round and in, their blood winding into you; then all of it stands up round you and goes into your chest | 1.16 s |
| `gallows` | Gallows | nine limbs of blood burst out of your back, string everyone up by the ankles over your head and wring them out on you; then you slam them down round you | 0.9 s, slammed at 1.29 s |

Pick page: https://claude.ai/artifact/CfADKDNBdyXf14xnRr1aPX (picks in its `db`, collection `picks`)

Clips: `Tools/Preview/exsmock.sh 1 whirlpool gallows today` (`ShotExsMock.cs`; preview only). `today` is the one in the game.

## As built

- Out at 0.3 s, heaved up from 0.48 s, all up at 0.78 s, drained at 0.9 s, slammed down at 1.29 s, then 0.45 s stunned on the floor. They hang 112 px up and go where the caster goes.
- While they're up they count as in the air (`Docs/Height.md`): no pits or floors, and +25% from every hit but the drain itself.
- They come down evenly spread, each near the side it came from, touching the caster (further out when there are too many for that).
- What can't be lifted stays put and is drained all the same. Nobody in reach: the limbs strike out, find nothing and draw back. The caster goes down: all are dropped, undrained if it was before 0.9 s.

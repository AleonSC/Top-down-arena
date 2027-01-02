# Exsanguinate rework (Tank Hemomancer)

Status: **mockups, waiting for the owner's pick** (Jan 2). Nothing is in the game.

Kept in both options: its one job (yank every nearby enemy in, stunned, and drain them) and today's numbers: 220 px, 10% of max health, 8 s cooldown, 20 drained from each, stunned until they land.
Heavy enemies and bosses stay where they are and are still drained. Only how it looks and how the body moves is new; the time to the drain is a first guess.

| Id | Name | What you see | Drained at |
|---|---|---|---|
| `today` | Barbed Lash | barbed whips hook everyone, braid with their veins and yank them in | 0.88 s |
| `whirlpool` | Red Whirlpool | you spin up off the floor and blood floods out; it turns into a whirlpool that sweeps everyone round and in, their blood winding into you; then all of it stands up round you and goes into your chest | 1.16 s |
| `gallows` | Gallows | nine limbs of blood burst out of your back, string everyone up by the ankles over your head and wring them out on you; then you slam them down round you | 0.9 s, slammed at 1.29 s |

Pick page: https://claude.ai/artifact/CfADKDNBdyXf14xnRr1aPX (picks in its `db`, collection `picks`)

Clips: `Tools/Preview/exsmock.sh 1 whirlpool gallows today` (`ShotExsMock.cs`; preview only).

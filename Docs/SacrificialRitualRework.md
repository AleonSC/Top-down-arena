# Sacrificial Ritual rework (Tank Hemomancer's ultimate): looks only

Status: **two mockups made, waiting for the owner's pick.** Nothing of it is in the game. Rules: `Core/Abilities/Hemomancer/SacrificialRitual.cs`; today's look: `Game/SacrificialRitualLook.cs`.

Kept: everything it does (the owner likes how it plays): the 1 s rite, 10 s as a spirit, the claws, a tenth of his health for each kill, and the return to his body. Only how it looks is new.

| Id | Name | The rite | The spirit | A kill | The return |
|---|---|---|---|---|---|
| `today` | (in the game) | a red ring | a floating heart | drops run to the ring | he stands up |
| `reaper` | Crimson Reaper | a star is cut in the floor, ten candles rise round it, and thorns impale him in the air | a hooded skeleton with a bone scythe, cutting from side to side | its blood lights a candle and a blade of the reaper's halo | the thorns shatter in a crown of blood |
| `fiend` | The Heartless | he tears out his own heart and holds it up; it bursts into a column of blood | a horned, winged fiend that rakes with each claw in turn and scars the floor | an artery pumps its blood into the heart over his body, which grows, and lights a root | the heart slams home and wings of blood open on his back |

In both, the outer ring burns down with the time left, and a thread of blood ties the spirit to the body.

Pick page: https://claude.ai/artifact/UWzoiMxwrUySuXWGx3H55G (picks in its `db`, collection `picks`)

Clips: `Tools/Preview/sacmock.sh 2 today reaper fiend` (`ShotSacMock.cs`; preview only), with the spirit's ten seconds cut to four. The spirits' models: `Tools/Blender/rite_looks.py` (finest level only, not in the game).

# Lightning Rod rework (Tank Elementalist's ultimate): looks only

Status: **two mockups, waiting for the owner's pick** (Jan 2 2027). Nothing is in the game yet. Rules: `Core/Abilities/Elementalist/LightningRod.cs`; today's look: `Game/LightningRodLook.cs`.

Kept: everything it does: 6 s charged (8 s mastered), 80% less damage, every enemy aims at you, each hit calls a bolt onto its shooter and two arcs on from there. Only how it looks is new.

| Id | Name | The cast | While it's up | A hit | The end |
|---|---|---|---|---|---|
| `today` | (before) | a blue ring | a glow at your feet, thin sparks on you | one thin bolt | it stops |
| `cloud` | Thunderhead | both fists go down and haul three copper rods out of the floor; the sky strikes you | the rods circle you under a turning thundercloud, which grows with each bolt | its light runs up the nearest rod into the cloud, and the cloud strikes back | the rods sink, the cloud tears apart |
| `drums` | Raijin | arms wide and two claps; a golden bolt | the thunder god rises behind you in a ring of eight drums | he beats the drum on the shooter's side, and a golden bolt leaps off its skin | a drum roll, and he fades into cloud |

Both are told by what's sent already (`Player.RodT`, `FxKind.RodBolt`, `FxKind.RodArc`), so neither needs a new message.

Pick page: https://claude.ai/artifact/PhwXXjL32Qm8Vm6sLx7r6P (picks in its `db`, collection `picks`)

Clips: `Tools/Preview/rodmock.sh 2 cloud drums today` (`ShotRodMock.cs`; `today` is the game's), the models first: `cd Tools/Blender; QUICK=1 .venv/bin/python rod_looks.py ../Preview/out/rod/Assets/Resources/Models`.

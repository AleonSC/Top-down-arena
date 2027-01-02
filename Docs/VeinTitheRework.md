# Vein Tithe rework

Status: **built** (Jan 2, no protocol change). The owner picked **Open Heart** over Bloodroot.

Pick page: <https://claude.ai/artifact/AarZuESHDx1Z4geN2xyFBE>.

## As built

Rules and numbers `Core/Abilities/Hemomancer/VeinTithe.cs`, 3D look `Game/Views/Models/OpenHeartMoves.cs`, body `HemoClips.cs` (`HmMove.Tithe`, `HmHold.Tithe`/`TitheBare`, `HmMove.TitheCrush`), sounds
`HemomancerAbilitySoundBank.cs` (`VeinTithe*`). Tests: `Tools/SimTest/run.sh 1 1 tithe`. Preview: HANDOFF §3, "The Vein Tithe's rework mockups".

- **Cast:** he tears his chest open (0.44 s) and his heart rises over him, huge (0.72 s).
- **Held:** a barbed artery out of the heart into every enemy within 380 px, the nearest first (0.74 to 1.1 s after the cast; they are held from then on, not from the cast as before), for 15 s (mastered 20 s). The heart
  beats every 0.7 s: a pulse runs out along the arteries and they are jerked towards him (only what's seen; they stay where they are).
- **Price** (as before): 0.4% of max health a second for each (a boss four times that, mastered 25% less), 40% less damage, 65% speed.
- **Ending** (new): he pulls the heart down and crushes it (0.55 s, free of charge). The burst runs out along the arteries: 120 damage, a 0.6 s stun, thrown 52 px out and up (Heavies pushed 14 px; bosses not moved). It comes when
  the time is up, at the blood floor, or when the key is pressed again (from 1.2 s after the cast on).
- **Going down** lets them go without the ending.

## Options (one)

| Id | Name | What you see |
|---|---|---|
| `bloodroot` | Bloodroot | he leaps and drives both fists into the floor; veins race through it, and roots of blood break up under each enemy, wind round it and hoist it off its feet. At the end he hauls them all higher and smashes them down |
| `openheart` | Open Heart (**picked**) | he tears his chest open and his own heart rises over him, huge; barbed arteries shoot out of it through each enemy and jerk it in on every beat. At the end he pulls the heart down and crushes it, and they burst |

Clips of both mockups: `Tools/Preview/tithemock.sh 2 bloodroot openheart` (`ShotTitheMock.cs`, preview only).

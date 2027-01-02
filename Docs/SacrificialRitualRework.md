# Sacrificial Ritual rework (Tank Hemomancer's ultimate): looks only

Status: **built. The owner picked the Crimson Reaper** (Jan 2 2027). Rules: `Core/Abilities/Hemomancer/SacrificialRitual.cs`; the look: `Game/Views/Models/CrimsonReaper.cs`; from above, the old one: `Game/SacrificialRitualLook.cs`.

Kept: everything it does (the owner likes how it plays): the 1 s rite, 10 s as a spirit, the claws, a tenth of his health for each kill, and the return to his body. Only how it looks is new.

| Id | Name | The rite | The spirit | A kill | The return |
|---|---|---|---|---|---|
| (before) | | a red ring | a floating heart | drops run to the ring | he stands up |
| `today` | **Crimson Reaper** (picked) | a star is cut in the floor, ten candles rise round it, and thorns impale him in the air | a hooded skeleton with a bone scythe, cutting from side to side | its blood lights a candle and a blade of the reaper's halo | the thorns shatter in a crown of blood |
| `fiend` | The Heartless | he tears out his own heart and holds it up; it bursts into a column of blood | a horned, winged fiend that rakes with each claw in turn and scars the floor | an artery pumps its blood into the heart over his body, which grows, and lights a root | the heart slams home and wings of blood open on his back |

In both, the outer ring burns down with the time left, and a thread of blood ties the spirit to the body.

## As built

- **Model**: `Tools/Blender/build.sh rite` (`rite.py`) writes `RiteReaper`: the reaper in pieces, its scythe, a blade of its halo, a thorn, a candle.
- **State**: `CrpOf(p)` keeps each player's rite from what was sent already (`SacT`, `SacAge`, `SacBody`, `SacKills`, the scythe's and the Drain's effects), so no message changed.
- **Candles and halo**: one for each tenth of your health stored; a mastered kill (15%) lights one or two, a boss five. Gold once lit.
- **The time's ring**: gold for its last 30%.
- **The body**: the player's own model, its weapon put away, turned to face the camera (`CrpFront`) with the tall thorns behind it. It starts at each kill's blood and its colour comes back as the candles fill.
- **Poses**: `HmMove.Rite`, `HmMove.RiteBack`, `HmHold.Rite` (`HemoClips.cs`).
- **Visual effects off**: the star, ring, candles, body and reaper stay; thorns, blood and flames go. Reduced effects: weaker flashes, no shake.

Pick page: https://claude.ai/artifact/UWzoiMxwrUySuXWGx3H55G (picks in its `db`, collection `picks`)

Clips: `Tools/Preview/sacmock.sh 2 today fiend` (`ShotSacMock.cs`; `today` is the game's), with the spirit's ten seconds cut to four. The Heartless's model: `Tools/Blender/rite_looks.py` (not in the game).

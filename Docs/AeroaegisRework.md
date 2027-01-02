# Aeroaegis rework

**Status: built** (Jan 2, 2027): Hurricane, the owner's pick of two (the other, Sky Serpent, was a dragon of wind coiled round you). The mockups are deleted
(`git show 60ee651:Tools/Preview/ShotAeroMock.cs`; pick page https://claude.ai/artifact/WZe4ngigLyTa2GYuEAsYpH). Rules and numbers are as they were.

The Tank Elementalist's Aeroaegis (1st ability, 11 s): 3 s (4.5 s mastered) round the player nearest the cursor, 56 px. Every shot goes straight back (mastered:
twice as hard), and enemies are held at the rim and swept round it. A boss's shots wear it down; 300 damage breaks it.

| Moment | What you see (3D view) |
|---|---|
| The cast | one arm stirs the sky round, then both haul it down; a funnel lands on whoever it's for and is open by 0.3 s (the ring on the floor shows its real size at once) |
| While it stands | a wall of storm cloud round its calm eye, arms of it trailing over the floor, torn-up slabs going round; a thin ring outside shows the time left |
| A shot sent back | the cloud flashes and whips it round; it flies home wound up in wind, thicker the harder it hits |
| An enemy at the rim | the air piles up between them |
| The end | it tightens, lifts off into the sky and drops the slabs; broken early, the same at once |
| Mastered | lightning runs in the cloud |

The side toward the camera is lower and thinner, so who is inside shows. Reduced effects: a coarser wall, fewer wisps and slabs, steady light, no shake.
From above, and with Visual effects off: the old gust shell (`AeroaegisLook.cs`).

Code: `Game/AeroaegisFxLook.cs` (the look, from `FxKind.AeroaegisCast`, `AeroaegisTurn` and `Player.AegisT`), `SpellClips.cs` (the move), `Core/Abilities/Elementalist/Aeroaegis.cs`
(`AegisTurns`, `TickAegis`), `ElementalistAbilitySoundBank.cs` (`AeroaegisCast`, `Whirl` while it stands, `Turn` a shot, `Lift` the end). Test: `aegis`. See it: `Tools/Preview/aeroclip.sh 2`.

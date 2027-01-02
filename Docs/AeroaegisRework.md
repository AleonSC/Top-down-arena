# Aeroaegis rework

**Status: waiting for the owner's pick.** Two looks mocked up; nothing is in the game yet.

The Tank Elementalist's Aeroaegis (1st ability, 11 s) keeps its one job and its numbers in both: 3 s (4.5 s mastered) round the player nearest
the cursor, 56 px, every shot goes straight back, and enemies are held at the rim and swept round it.

What's wrong with today's: a pale ring and a faint dome that barely react to the shots they send back or the enemies they hold, and that end by just stopping.

| Option | The cast | While it stands | A shot sent back | The end |
|---|---|---|---|---|
| `serpent` Sky Serpent | you scoop the air up off the floor with a spin; a dragon of wind bursts out | it lies coiled round you, mane blowing, its head turning after the shots that come | the head snaps at it, or the coil kicks out and bats it back | it roars and spirals off into the sky |
| `hurricane` Hurricane | one arm stirs the sky, then both haul it down; a funnel lands and opens | a wall of storm cloud with you in its calm eye, arms of it trailing over the floor, torn-up slabs going round | the cloud flashes and whips it round and out | it tightens, lifts off, and drops the slabs |

In both, a shot flies home wound up in wind, the air piles up against each enemy at the rim, a thin ring outside shows the time left, and the side
nearest the camera stays low or see-through. On a teammate: the dragon rises at the caster's feet and leaps across; the funnel comes down on them.

Not done until one is picked: the mastered 4.5 s and its double reflect, sounds, the glow with reduced effects, `Tools/Preview/arms.sh` on the cast.

See them: `Tools/Preview/aeromock.sh 2 serpent hurricane today serpent-ally hurricane-ally` (`Tools/Preview/ShotAeroMock.cs`; preview only). `today` is the game's own look on the same stage.

Pick page: https://claude.ai/artifact/WZe4ngigLyTa2GYuEAsYpH

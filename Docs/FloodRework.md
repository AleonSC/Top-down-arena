# Flood rework (Tank Elementalist)

Status: **mockups, waiting for the owner's pick** (January 2, 2027). Nothing of them is in the game.

The job stays one plain thing: throw enemies back, slow them, soak them. What's new is how the water comes, looks and goes.

What's wrong with today's: a flat teal disc with thin rings, no water to see come or go, and nothing that shows why enemies fly back.

| Option | The cast | The throw | The pool | The drain |
|---|---|---|---|---|
| (today) | a raised hand | a ring | a flat disc | it shrinks |
| `swell` **Groundswell** | water runs in from all round and lifts you on a swell; you slam it down (0.5 s) | a curling, white-lipped wave rolls out and carries everyone to the edge on its front | a sea with rollers | a whirlpool down a hole in the middle |
| `spring` **Wellspring** | a leap, both fists into the floor (0.3 s); cracks run out | jets burst up through the cracks and throw everyone up (0.6 s) and 60 px back | a pool fed by five springs | back into the cracks, which shut |

In both the water is 8 px deep: enemies and players wade in it.

## Numbers (proposed)

| | Today | `swell` | `spring` |
|---|---|---|---|
| Before the water hits | 0 s | 0.5 s | 0.3 s |
| Throw | 60 px, within 90 px | to the edge, the whole flood | 60 px, the whole flood |
| Drain | 0.8 s | 1.2 s | 1.2 s |

Unchanged: 16 s cooldown, 190 px (247 mastered), 6 s (9), 10 damage, 40% slow (20% on heavies), wet for 3 s after. Heavies aren't carried or thrown, only rocked.
The longer throw is a real buff: balance it when one is built.

## See them

`Tools/Preview/floodmock.sh 2 swell spring today swell-close spring-close` (`ShotFloodMock.cs`), cast in the real game.

Pick page: <https://claude.ai/artifact/HTrkkEcf3tjD3D6XUd2kTA>

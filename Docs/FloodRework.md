# Flood rework (Tank Elementalist)

Status: **built** (January 2, 2027): the owner picked **Wellspring** (`spring`). Groundswell (`swell`) stays a mockup.

The job stays one plain thing: throw enemies back, slow them, soak them. What's new is how the water comes, looks and goes.

What was wrong with the old one: a flat teal disc with thin rings, no water to see come or go, and nothing that shows why enemies fly back.

| Option | The cast | The throw | The pool | The drain |
|---|---|---|---|---|
| `spring` **Wellspring** (built) | a leap, both fists into the floor (0.3 s); cracks run out | jets burst up through the cracks and throw everyone up (0.6 s) and 60 px back | a pool fed by five springs | back into the cracks, which shut |
| `swell` **Groundswell** | water runs in from all round and lifts you on a swell; you slam it down (0.5 s) | a curling, white-lipped wave rolls out and carries everyone to the edge on its front | a sea with rollers | a whirlpool down a hole in the middle |

In both the water is 8 px deep: enemies and players wade in it.

## As built

- Rules: `Core/Abilities/Elementalist/Flood.cs`. The zone is made at the press and stays at your feet till the fists land (`FloodLead`), so nothing new is sent.
- Look: `Game/FloodSpringLook.cs`; outside the 3D view the old look stays (`Game/FloodLook.cs`). The cast: `SpellClips.cs`. Sounds: `Game/FloodSoundBank.cs`.
- The jets that would stand between you and the camera stay low. With more than 6 enemies thrown, or reduced effects, the jets are plainer.
- It draws with the Blood Blast's solids, turned to water (`VbDye`).

## Numbers

| | Before | Built |
|---|---|---|
| Before the water hits | 0 s | 0.3 s |
| Throw | 60 px, within 90 px | 60 px and 0.6 s in the air, the whole flood, each enemy once as the front reaches it |
| Drain | 0.8 s | 1.2 s |

Unchanged: 16 s cooldown, 190 px (247 mastered), 6 s (9), 10 damage, 40% slow (20% on heavies), wet for 3 s after. Heavies and bosses are hurt and only rock. Whoever walks in after the blow isn't thrown.

**Balance:** the wider throw is a buff, and the cooldown stays at 16 s. It is still the lightest stop of the Tank's crowd abilities: Frost Nova holds everyone within 220 px for 3 s and does 40 damage every 12 s;
Roar stuns for 1.5 s and does 20. The 0.3 s before it lands is the price.

## See them

`Tools/Preview/floodmock.sh 2 today swell today-close swell-close` (`ShotFloodMock.cs`), cast in the real game.

Pick page: <https://claude.ai/artifact/HTrkkEcf3tjD3D6XUd2kTA>

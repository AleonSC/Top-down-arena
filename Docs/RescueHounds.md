# Rescue Hounds

**Status: built (Jan 2, 2027).** The Healer Soldier's ultimate on key 3, in Hazard Foam's place. Hazard Foam's code is deleted.

## Why

The owner found Hazard Foam lackluster as an ultimate: it hurt, held and healed nobody, and it blocked your own team. They chose this over more foam
(a cannon, a bunker) and over a war ambulance, a giant syringe, a medic mech, a medevac dropship and a bio-beam cannon.

## The rules (`Core/Abilities/Soldier/RescueHounds.cs`)

- 100 s cooldown. Six dogs for 12 s; mastered, eight for 15 s. Nothing hurts them, and they go on if you go down.
- An enemy: each dog goes for its own, near it and you (within 720 px). The leap deals 20, then a bite of 11 every 0.42 s (× your damage).
- A regular enemy is pinned while a dog is on it: no moving or attacking, and what it was winding up is lost. One as big as a Brute (radius 19 or more, or heavy) takes two dogs.
- Bosses, mini-bosses and what stands rooted are bitten, never pinned.
- A teammate under 65% health, you too: the nearest free dog gives two shots of 25. One dog a player; each is ready to again after 4 s.
- A downed teammate: a dog drags them about 25 px toward you (or whoever stands) and gets them up at half health.
- The end: they gather round you, howl, and race off. It comes early when the wave is over, but not with somebody still on the floor.

## The look (`Game/Views/Models/RescueHoundsLook.cs`, model `Tools/Blender/rescue_hound.py`)

| Part | What you see |
|---|---|
| The call | two fingers to the lips, a whistle that rings out over the floor, then the arm thrown out |
| The pack | armoured robot dogs with medic packs come tearing in past you, trailing green light |
| An enemy | a dog leaps on it, knocks it flat on its back, bites and shakes it; two together bring a Brute down |
| A hurt teammate | the nearest dog breaks off, skids in beside them and gives them a shot from the injector on its back |
| A downed teammate | a dog takes them by the collar, drags them toward you and heaves them onto their feet |
| The end | they gather round you, howl together and race off |

Visual effects off: no waves, trails or sparks; the dogs and the pinned enemies stay. Sounds: `Hound*` in `SoldierAbilitySoundBank.cs`.

See it: `RHOUNDS=<s since the cast> GPU=1 VIEW=3d ZOOM=2 Tools/Preview/shot.sh x hud 3 6 1`. The mockup's pick page: https://claude.ai/artifact/7Jz4wZFEcpFXEkuQP7Cpbf

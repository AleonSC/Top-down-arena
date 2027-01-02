# Blood Totem rework (design)

Status: **built: Heartgrip** (Jan 2, no protocol change).

## The pick (Jan 2)
"Go with heartgrip", no notes.

## As built
Rules `Core/Abilities/Hemomancer/BloodTotem.cs`, look `Game/HeartgripLook.cs`, body `HmMove.TotemPlant` (`Views/Models/HemoClips.cs`), model `BloodTotem` (`Tools/Blender/stones.py`), sounds `HemomancerAbilitySoundBank.cs`; suite `bloodtotem`; clip `Tools/Preview/totemmock.sh 1 today` (`TOTEMENDS=1`: the burst and the end).

- **Rules:** it holds everyone within 180 px (was the nearest 5). Cost, cooldown, throw, reach, life, 3 totems, the slow, the mastery's drain and Bloodroot are unchanged.
- **Cast:** the fist is in the floor at 0.12 s, his blood runs to the spot, the giant hand breaks out at 0.22 s and holds from 0.25 s.
- **Standing:** it crushes the heart at 0.56 s and every 0.9 s after (look only). 2 hands a normal enemy (1 once more than 14 are held), 3 a heavy, 4 a boss; 12 loose ones a totem, where there's floor. A ring at its foot shows the time left.
- **Ending:** it sinks in its last second; a 4th totem bursts the oldest in a splash of blood.

## Before

6% max health, 2 s cooldown. A totem at the cursor (up to 420 px away) for 14 s, up to 3 at once. It grips at most 5 enemies within 180 px with veins on the floor: slowed 60% (bosses 30%). Mastered: the veins also drain 6 health/s.

What was weak: the totem was a small red stub, the veins thin lines on the floor, the Hemomancer hardly moved, and nothing happened after it was up.

## The options

Both kept its one job: it holds enemies where it stands. Cost, cooldown, throw, reach, life, 3 totems, the slow and the mastery stay as they are.

| Option | What you see | Change of rule (first guesses) |
|---|---|---|
| `idol` Gorehook | you plunge both hands into the floor and heave up a horned idol of bone with a beating heart in its ribs; it roars, harpoons them on chains of spine and hauls them in | each heartbeat (0.9 s) pulls everyone on a chain about 30 px closer; not heavies or bosses |
| `hands` Heartgrip | you drive a fist into the floor and a giant hand of blood comes up with a heart in its palm; it crushes the heart, and hands climb out of the floor and grab every enemy in reach | it holds everyone in reach, not only 5 |

## See them

Pick page: https://claude.ai/artifact/NsoAMTc8oydmBAm9fknSyx

`Tools/Preview/totemmock.sh 1 totem-idol totem-hands today` (`ShotTotemMock.cs`; `today` is the one in the game, played by the game). The idol's model: `Tools/Blender/totem_looks.py`.

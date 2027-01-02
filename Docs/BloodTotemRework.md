# Blood Totem rework (design)

Status: **two mockups, waiting for the owner's pick.** Nothing of them is in the game yet.

The Tank Hemomancer's 4th choice, as it is today: `Core/Abilities/Hemomancer/BloodTotem.cs`, `Game/BloodTotemLook.cs`.

## Today

6% max health, 2 s cooldown. A totem at the cursor (up to 420 px away) for 14 s, up to 3 at once. It grips at most 5 enemies within 180 px with veins on the floor: slowed 60% (bosses 30%). Mastered: the veins also drain 6 health/s.

What's weak: the totem is a small red stub, the veins are thin lines on the floor, the Hemomancer hardly moves, and nothing happens after it's up.

## The options

Both keep its one job: it holds enemies where it stands. Cost, cooldown, throw, reach, life, 3 totems, the slow and the mastery stay as they are.

| Option | What you see | Change of rule (first guesses) |
|---|---|---|
| `idol` Gorehook | you plunge both hands into the floor and heave up a horned idol of bone with a beating heart in its ribs; it roars, harpoons them on chains of spine and hauls them in | each heartbeat (0.9 s) pulls everyone on a chain about 30 px closer; not heavies or bosses |
| `hands` Heartgrip | you drive a fist into the floor and a giant hand of blood comes up with a heart in its palm; it crushes the heart, and hands climb out of the floor and grab every enemy in reach | it holds everyone in reach, not only 5 |

## See them

Pick page: https://claude.ai/artifact/NsoAMTc8oydmBAm9fknSyx

`Tools/Preview/totemmock.sh 1 totem-idol totem-hands today` (`ShotTotemMock.cs`; `today` is the one in the game, played by the game). Their models: `Tools/Blender/totem_looks.py`.

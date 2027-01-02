# Vein Tithe rework

Status: **mockups, waiting for the owner's pick** (Jan 2). Nothing is in the game yet.

Pick page: <https://claude.ai/artifact/AarZuESHDx1Z4geN2xyFBE>.

Clips: `Tools/Preview/tithemock.sh 2 bloodroot openheart` (`ShotTitheMock.cs`, preview only); today's through the real game with `cast.sh` (`a:VeinTithe`).

## Today

The Tank Hemomancer's default ultimate (`VeinTithe.cs`, look `VeinTitheLook.cs`), 75 s: holds every enemy within 380 px for 15 s (mastered 20 s), and any that walks in. It costs 0.4% of max health a second for each
(a boss four times that), down to the blood floor. Meanwhile you deal 40% less and walk at 65%.

- The arteries are plain lines off his middle, and he stands in his usual stance while they hold.
- The held enemies just stop, with a ring round them.
- It has no ending: the lines pull back and that's all.

## In both options

The same one job: hold them all, and pay for it in blood. Reach, time, cost, slow and cooldown stay as they are. New, as first guesses:

- **An ending:** when it runs out, everyone still held takes 120 and is stunned for 0.6 s.
- **The key again** ends it early, with the same ending, so you choose when to stop paying.
- Going down lets them go without the ending.
- Heavies are barely lifted or thrown, bosses not at all; they are held and hit as the rest.

## Options (one)

| Id | Name | What you see |
|---|---|---|
| `bloodroot` | Bloodroot | he leaps and drives both fists into the floor; veins race through it, and roots of blood break up under each enemy, wind round it and hoist it off its feet. At the end he hauls them all higher and smashes them down |
| `openheart` | Open Heart | he tears his chest open and his own heart rises over him, huge; barbed arteries shoot out of it through each enemy and jerk it in on every beat. At the end he pulls the heart down and crushes it, and they burst |

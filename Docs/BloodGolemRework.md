# Blood Golem rework

Status: **built** (Jan 2). The owner picked `giant`, the Giant from the Pool, on the pick page: <https://claude.ai/artifact/SawaemZ6RHUejVzfn9wHZT>.
Rules: `Core/Abilities/Hemomancer/BloodGolem.cs`. Look: `Game/Views/Models/BloodGolemMoves.cs` (from above and with Visual effects off: `Game/BloodGolemLook.cs`). Model: `BloodGolem` in `Tools/Blender/stones.py`.
Clips: `Tools/Preview/golemclip.sh 1 pack`. The mockups' code is gone (git history has it).

## As built

- Time, damage, reach, coats and pace are the same as before. A fist now lands 0.16 s after it starts and the Slam 0.28 s, the way you aim by then, so the blow is where the fist is.
- The body keeps one clock: a punch, a throw or the rise starts from the pose it has, so nothing waits for anything.
- Its health bar stands over its horns, its time under its pool. The Hemomancer's hands, ring and core dot don't show through it.

## Before

- 80 s. Gather 2 s: taunts, tears bleed stacks off enemies within 300 px as coats (to 12), the rest paid from health at 2.5% each. Then a golem for 10 s (13 mastered), each coat 8% of max health as armour, 75% speed.
- Fire: left punch, right punch (45 in 100°, 120 px, 0.42 s apart), Slam (70 in 120 px, stuns 0.5 s). Alt: Hurl Clot (2 s, up to 400 px, 60 in 80 px, a pool for 4 s). A kill gives a coat back. The end: 20 a coat (30 mastered) in 180 px, and heals.
- It looks like a smooth red pillar; its punches are flat cones and rings, the clot and the burst flat shapes. The Hemomancer's hands and whip show through it while you fire.

## The two mockups

The ability keeps its one job: put on a body of blood and brawl. Its rules, times and damage stay; the golem, every move, the gather and the end are new. The hands and whip showing through go with either.

| | `giant` Giant from the Pool | `brute` Scab Brute |
|---|---|---|
| Gather | enemies' blood streams into a whirlpool under you | blood hardens round you into a spiked cocoon, and it bursts |
| Body | a horned, skull-faced, ribbed giant, risen to the waist out of the pool, which goes where you go | a hunched, crowned brute in plates of dried blood: one arm a cleaver, the other a spiked maul |
| Fire 1, 2 | a hook and a backhand, each dragging a sheet of blood and a row of geysers | a cleaver sweep; a maul uppercut with a lane of thorns, which throws them up |
| Slam | both fists down: the pool rolls out as a wave | a leap, the cleaver driven down, three rings of thorns |
| Alt | throws its own fist; it bursts into a crown and a pool, and the arm pours back out | throws the spinning cleaver, which sticks in the floor in a ring of thorns; a new one grows |
| Coats | 12 drops circling the pool's rim; a hit takes one | 12 plates on its body; a hit knocks one off |
| The end | it lets go of itself and falls as a flood | light through the cracks, then it shatters |

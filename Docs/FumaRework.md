# Fuma Shuriken: Throw and Orbit stances (design)

Status: the **second rework is built** (Jan 1, the section "As built"): two chains, and a move each way between them. The first one (Nov 2026, protocol 264) chose concept **C, Orbit**, below; of it the circle, the parry and Stolen Stars are left. Its mockup: [`Docs/Mockups/fuma-shuriken-rework.html`](Mockups/fuma-shuriken-rework.html)
(https://claude.ai/artifact/H5RR9Yhr9XyDDhQpC2iGC4), version 1. Concepts A (Recall & Buzzsaw) and B (Twin Halves) are in the
same mockup and were not picked.

> The weapon-action key swaps between the Throw stance (today's oval loop) and a Blade stance where the star circles you.
> The parry adds a combo in each stance. Numbers are first guesses to tune in the sim.

## As built (Jan 1)
The owner picked **Reel In / Fling Off** and both chains as proposed.
- `Core/FumaMotion.cs`: a move is two lines of poses, one for the body (the figure plays it) and one for the star (every screen draws it, the host cuts with it), with its passes and blows.
- `Core/FumaOrbit.cs`: `FireFuma` and `HostFumaSwitch` start a move (`FumaPlay`), `FumaRun` cuts along the star's path in 6 ms steps, `FumaPose` says where the star is from the replicated clock. Each change is every 5 s; before that the key changes stance without the move.
- The star goes back to wherever you are, comes into a move from wherever it was, and a parry or a change cuts a move off.
- `Game/FumaLook.cs`, `Game/Views/Models/FumaMoves.cs`: the star, its wake, the wire and what the moves throw up.
- Kept from the first rework: the circle between Orbit moves, cutting small shots, Reversal, the catch and Star Thief.
- Extra projectiles: fanned out 18° apart in Throw; in Orbit on the same circle, +25% damage to its moves each. Long Loop: both reaches.
- Bots: Orbit up close or under fire, Throw at range (`FumaShurikenBotAlt`).
- Preview: `Tools/Preview/ninja.sh 2 x=fire:FumaShuriken` (`NJKEYS="fire 4-180;alt 196-198;fire 262-420"`), or `NINJA=2 FUMA=<a FumaMove> FUMAT=<s>` with `shot.sh`.

# The first rework (Nov 2026)

## Throw stance
- Fire: today's loop, 380 px out and back, 30 damage, cuts both ways (`FumaTurn`, `Ninja.cs`).
- Parry while the star flies: it is caught straight into orbit (Blade stance).

## Blade stance (Left Alt)
- The star leaves your hand and circles you at 80 px, one lap in 0.75 s, 8 damage a pass (0.3 s per-enemy cooldown).
- Fire: **Lash**, the star whips out 190 px across your aim and back (24), alternating sides.
- Third Fire: **Cyclone**, one wide lap out to 160 px (20). Then back to Lash.

## Parry in Blade stance
- Parry: **Reversal**, the orbit flips direction, every enemy in its ring (55 to 130 px) takes 30, and it spins 1.5x faster for 2 s.
- Perfect parry: **Stolen Stars**, each blocked shot becomes a small star circling you at 46 px; after 1.3 s they fly back at
  whoever fired them (25 each).

## How it's built
- `Core/FumaOrbit.cs`: the star isn't a bullet. Its place is `Game.FumaPose`, a function of the stance's clock and an anchor
  (angle, clock, turn rate) that the host replicates; Reversal and the end of its speed-up re-anchor it where it is.
- `Game/FumaLook.cs`: each screen runs its own copy of the clock every frame, eased toward the host's, so the star and its trail
  (the same circle sampled a moment back) move smoothly whatever the snapshot rate.
- Extra projectiles: more stars evenly round the circle (up to 4); the Lash moves the first, the Cyclone all of them.
- Tests: `Tools/SimTest/Tests/FumaOrbit.cs` (in the `ninja` suite). Preview: `NINJA=2 FUMA=orbit|lash|cyclone|steal Tools/Preview/shot.sh`.
- The circling stars (and the Lash and Cyclone) cut small enemy bullets like a sword swing (`CutBulletsInCircle`).
- Not done: bots stay in the Throw stance.

## Second rework (the mockup, Jan 1)
What was offered. Like the Lance and the Halberd: each stance gets a chain of its own, and one **tap** of Alt does a
move that leaves you in the other stance. Pick page: <https://claude.ai/artifact/UdazwjwRYLoZU5a8SZ8jdg> (its db, collection `picks`: `reel`, `ride` or `normal`; `chain-throw`, `chain-orbit`).
Clips: `Tools/Preview/fumamock.sh 1 <id> ...`, `show` for both chains with both changes. Damage is a first guess, set near today's 109 a second.

| Id | Throw stance (violet) | What |
|---|---|---|
| `wind` | Windmill Throw | 34 out and 34 back, flat loop, 304 px |
| `rip` | Floor Ripsaw | 36 out and 36 back, rolls 312 px along the floor, launches |
| `split` | Split Stars | two halves loop round both sides, 34 each, 296 px |
| `grind` | Buzzsaw Drop (finisher) | drops 190 px ahead, drags them in (10 x6), bursts for 70, flies back |
| `pin` | Pinball (in Split Stars' place) | 30 a bounce, foe to foe |
| `carve` | Catch and Carve (in Windmill Throw's place) | 60, a 74 px dash with the star in hand, hop back |

| Id | Orbit stance (gold) | What |
|---|---|---|
| `lash` | Lash | 40 across the front, 206 px; the star and its wire both cut |
| `back` | Backlash | 40, the other way, 216 px |
| `wheel` | Falling Wheel | 70, over the head and down ahead, launches |
| `cyclone` | Cyclone (finisher) | 25 a lap x4, widens to 200 px, throws everyone out |
| `draw` | Drawstring (in Backlash's place) | 45, a wide ring snaps shut and pulls them in |
| `stone` | Grindstone (in Falling Wheel's place) | 16 x5 + 20 on one foe |

| Id | Alt tap | What |
|---|---|---|
| `reel` / `fling` | Reel In, into Orbit / Fling Off, into Throw (proposed) | 40, the wire hauls them all to you / 60, kicks the star out and blasts them away |
| `ride` / `flip` | Star Ride, into Orbit / Moon Flip, into Throw | 45, surf the star 165 px through them / 45, backflip 165 px clear |
| `normal` | No stances | one chain, Alt is Pull and Blast, 100 on a cooldown |

Only the picked moves are in the game.

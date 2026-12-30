# Warhammer rework

**Status: built.** The owner picked `nail` and `batter`. The mockups' code is gone (git history has it).

## Built

- **Fire, Hammer and Nail:** Sweep 18 (170°, trips) · Upswing 22 (110°, launches 0.75 s) · Slam 60 (a leap, 80 px, drives whoever is in the air straight down, stun 0.6 s). About 60 DPS on one enemy.
- **Alt, Batter Up:** the nearest one takes 60 and flies 300 px; each one it goes through takes 40 and is thrown aside. 6 s cooldown.
- **Gone:** the charged slam, and the Swing stance (Hook, Backhand, Millstone) with its Alt.
- Quake Hammer and the extra-projectile aftershock are on the Slam.
- Code: `Core/Warhammer.cs`, `Game/Views/Models/HammerMoves.cs`, `KmHammer` in `KnightClips.cs`; test suite `warhammer`.

The rest of this page is the options as offered.

## Before

- Fire: hold 0.9 s, let go, one slam (20-80 in 160 px, stun, a full charge launches). About 64 DPS, and always the same swing.
- Alt: swaps Fire to the Swing stance (Hook 24, Backhand 24, Millstone 40). It isn't a move of its own, so it goes in every option.

## Fire (one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `nail` | Hammer and Nail | legs swept · swung up into the air · a leap that drives them back into the floor | 18 · 22 · 60 (80 px, stun), about 60 DPS |
| `tremor` | Rolling Thunder | three slams, each bouncing into the next and further on; the last a front flip that splits the floor | 26 (50 px) · 32 (62 px) · 50 (70 px, and a 150 px split), about 60 DPS |
| `wreck` | Wrecking Ball | held: spinning faster and faster, walking; let go: the last turn goes over the top | 16 a turn, growing · slam 40-80 (90 px), about 60 DPS |

## Alt (any)

| Id | Name | What | Numbers |
|---|---|---|---|
| `batter` | Batter Up | the nearest one knocked like a ball through the rest | 60 to it, 40 to each it hits, 300 px, 6 s cooldown |
| `quarry` | Quarry | a wall knocked up out of the floor stops shots; again: smashed, the rubble goes through them | 3 s, 120 px wide; rubble 45, 260 px cone, 8 s cooldown |
| `peg` | Tent Pegs | three knocks and they're in the floor to the neck | 15 + 15 + 30 in 70 px, stuck 3 s, 30% more damage taken, 9 s cooldown |
| `fly` | Don't Let Go | one spin, then the hammer takes off with the knight holding on, into a crater | 230 px, 30 to each on the way, crater 60 (72 px), untouchable, 7 s cooldown |

Heavies and bosses take the damage but aren't moved.

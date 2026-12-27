# Arc Knuckles: new movesets for the 3D view

Status: the owner picked **A Sky Breaker** and the **Chain Fist** (Dec 2026): **built**, rules in [`ArcKnuckles.md`](ArcKnuckles.md). The others were mockups; their drawing is deleted (git history has it).

## Fire: the three combos

| Combo | Moves | About |
|---|---|---|
| **A Sky Breaker** | Jab, Cross, Hook, Rising Uppercut (launches the group, you go up with it), Air Flurry (five punches in mid-air), Meteor Hammer (front flip, both fists, gold shockwave) | 2.3 s: juggle |
| **B Short Circuit** | Body Hook, Body Hook, Spinning Backfist (sweeps everyone close), Superman Punch (leaps 42 px in), Short Circuit (both fists down, a 190 px lightning cone throws them back) | 2.5 s: fast, crowds |
| **C Fault Line** | Overhand, Ripper (a fist dragged up through the floor, launches), Thunderclap (stuns 120 px ahead), Fault Line (leap, punch the floor: slabs erupt along 215 px) | 2.8 s: slow, heavy |

## Alt: the four

| Alt | What it does | For |
|---|---|---|
| **Meteor Drop** | rocket up, come down fist first at the cursor with a bolt: 135 px gold shockwave | getting in, area |
| **Chain Fist** | the right gauntlet flies off on its chain (150 px), shocks who's beside them, reels them in; Fire then throws them back through the rest | a pull |
| **Rocket Slam** | grab one by the neck, rocket up spinning, slam them into the floor: 112 px shockwave | one target |
| **Call the Storm** | fist up, a bolt charges the gauntlets: the next punches chain between enemies, the last lets go a gold cone | a power-up |

`Game/Views/Models/KnuckleMoves.cs` plays them (poses in time, as the Katana's: `KatanaMoves3D.md`) from `Player.KnuckleMove` and `KnuckleCount`; `Tools/Preview/knuckles.sh` films them.

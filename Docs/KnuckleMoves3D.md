# Arc Knuckles: new movesets for the 3D view

Status: **mockups** (Dec 2026), waiting for the owner's pick: one combo, and any of the Alts. Nothing in the game plays them yet; what it plays today is in
[`ArcKnuckles.md`](ArcKnuckles.md) (two stances). The Blood Brawler already jabs and grabs from range, so these are close in, with the whole body.

## Fire: pick one combo

| Combo | Moves | About |
|---|---|---|
| **A Sky Breaker** | Jab, Cross, Rising Uppercut (launches the group, you go up with it), Air Flurry (five punches in mid-air), Meteor Hammer (front flip, both fists, gold shockwave) | 2.0 s: juggle |
| **B Short Circuit** | Body Hook, Body Hook, Spinning Backfist (hits everyone round you), Superman Punch (leaps 42 px in), Short Circuit (both fists down, a 190 px lightning cone throws them back) | 2.2 s: fast, crowds |
| **C Fault Line** | Overhand, Ripper (a fist dragged up through the floor, launches), Thunderclap (stuns 120 px ahead), Fault Line (leap, punch the floor: slabs erupt along 215 px) | 2.6 s: slow, heavy |

## Alt: pick any, each works with any combo

| Alt | What it does | For |
|---|---|---|
| **Meteor Drop** | rocket up, come down fist first at the cursor with a bolt: 135 px gold shockwave | getting in, area |
| **Chain Fist** | the right gauntlet flies off on its chain (150 px), shocks who's beside them, reels them in; Fire then throws them back through the rest | a pull |
| **Rocket Slam** | grab one by the neck, rocket up spinning, slam them into the floor: 112 px shockwave | one target |
| **Call the Storm** | fist up, a bolt charges the gauntlets: the next punches chain between enemies, the last lets go a gold cone | a power-up |

Open: heavies and bosses can't be lifted (the launch rule, `Core/Launch.cs`), so Rocket Slam would only hit them and Chain Fist could pull you to them instead.
Distances and times are the mockups', not balanced yet.

`Game/Views/Models/KnuckleMoves.cs` draws them (poses in time, as the Katana's: `KatanaMoves3D.md`); `Tools/Preview/knuckles.sh` films them.

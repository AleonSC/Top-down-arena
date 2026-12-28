# Ninja: its body moves in the 3D view

Status: **built** (Dec 2026), as the owner picked on [Ninja body animations](https://claude.ai/artifact/PBtnsKV7dpYJzhtbYpB4TL).
The Katana keeps its own moves ([`KatanaMoves3D.md`](KatanaMoves3D.md)); a Ninja with one dodges with the old flip, and casts as with any other weapon.

| | DPS | Healer | Tank |
|---|---|---|---|
| Stand | low crouch | crane on one leg | iron gate: a low bow stance |
| Run | flat out, arms streaming back | light bounds | low stalk |
| Dodge | swallow corkscrew | crane leap: a turning split | knee slide |

- **Weapons:** the other 11 each have their own set, one move per step of the combo. The Fuma Shuriken has more for its Orbit stance.
- **Acupuncture Needles** (the owner's note: "make the arms swing back and then snap forward and put needles in both hands"): needles in both
  hands (from above too); both arms swing back and snap forward. They fly every 0.18 s, so the throws between two full swings are flicks.
- **Casts:** the 12 abilities, Death Lotus, Blossom Storm and Thousand Clones, most with hand signs; the weapon goes on the back meanwhile.
- **With the Katana** the same casts are laid over the sword's pose: it waits in its scabbard, and a swing begun meanwhile takes it out again.
- **The other nine ultimates**, as picked on [Ninja ultimate animations](https://claude.ai/artifact/13fYjHqhbumUzSKwqRwwd2):

  | | |
  |---|---|
  | Hundred Paper Cranes | folds at the chest, lifts them on both palms with a turn, points: go |
  | Oni Mask | drags the mask down over its face, then roars, arms wide |
  | Forbidden Path | a hand sign, a hop, down on all fours |
  | Dragon's Dogma | both palms thrust out as the jaws, braced till the tail is out |
  | Spirit Avatar | hauls the giant up, then swings an unseen brush in time with its |
  | Five Shadow Gong | winds the mallet over its shoulder, a step, and strikes: it really holds it |
  | Astral Projection | afloat, legs crossed, till the spirit is back (it still runs if it can) |
  | Pressure Point Press | a needle in from the right, the left, then both, press by press; a hand sign to end on |
  | Shadow Clone Medics | three quick seals, then both arms show the clone out |
- **The Oni Mask** sits on the head wherever the pose puts it (the Katana's poses too).

## How it plays

- Every Ninja on every screen, from what each screen sees anyway: a shot leaving the hand, a combo's effect, the chain going out, an
  ability's name. No message was added.
- A wind-up starts before its throw while Fire is held, timed by the last gap between two throws.
- A lone figure in a menu only stands.
- `Game/Views/Models/NinjaUltimates.cs` has the nine ultimates' (`NjUlts`, `NjKeeps`, `NjPress`).
- `Game/Views/Models/NinjaKatana.cs` lays the casts over the Katana's pose (`NjLay`).
- `Game/Views/Models/NinjaMoves.cs`: `NjStand`, `NjRun`, `NjDodge`, `NjFire`, `NjCasts`, each a line of poses in time in the Katana's pose
  language. `Tools/Preview/ninja.sh` makes the clips.

## Not built

- Moves for the weapons' Alts.
- The ultimates' looks not picked (B on that page) are in commit `3efd5bc`; the others are in commit `caa42fc`: DPS side-on stance, blade run, side wheel; Healer floating monk, glide, backflip; Tank
  horse stance, shoulder charge, cartwheel.

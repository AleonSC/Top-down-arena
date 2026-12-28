# Ninja: its body moves in the 3D view

Status: **built** (Dec 2026), as the owner picked on [Ninja body animations](https://claude.ai/artifact/PBtnsKV7dpYJzhtbYpB4TL).
The Katana keeps its own moves ([`KatanaMoves3D.md`](KatanaMoves3D.md)); a Ninja with one dodges with the old flip.

| | DPS | Healer | Tank |
|---|---|---|---|
| Stand | low crouch | crane on one leg | iron gate: a low bow stance |
| Run | flat out, arms streaming back | light bounds | low stalk |
| Dodge | swallow corkscrew | crane leap: a turning split | knee slide |

- **Weapons:** the other 11 each have their own set, one move per step of the combo. The Fuma Shuriken has more for its Orbit stance.
- **Acupuncture Needles** (the owner's note: "make the arms swing back and then snap forward and put needles in both hands"): needles in both
  hands (from above too); both arms swing back and snap forward. They fly every 0.18 s, so the throws between two full swings are flicks.
- **Casts:** the 12 abilities, Death Lotus, Blossom Storm and Thousand Clones, most with hand signs; the weapon goes on the back meanwhile.
- **The Oni Mask** sits on the head wherever the pose puts it (the Katana's poses too).

## How it plays

- Every Ninja on every screen, from what each screen sees anyway: a shot leaving the hand, a combo's effect, the chain going out, an
  ability's name. No message was added.
- A wind-up starts before its throw while Fire is held, timed by the last gap between two throws.
- A lone figure in a menu only stands.
- `Game/Views/Models/NinjaMoves.cs`: `NjStand`, `NjRun`, `NjDodge`, `NjFire`, `NjCasts`, each a line of poses in time in the Katana's pose
  language. `Tools/Preview/ninja.sh` makes the clips.

## Not built

- **The other nine ultimates: a mock-up**, two looks each, waiting for the owner's picks on
  [Ninja ultimate animations](https://claude.ai/artifact/13fYjHqhbumUzSKwqRwwd2). It's off in the game: `NjUltLook` in
  `Game/Views/Models/NinjaUltimates.cs` is null; `Tools/Preview/ninja.sh 1 x=cast:OniMask@A` (or `@B`) shows one.

  | | A | B |
  |---|---|---|
  | Hundred Paper Cranes | fold and fling | crane wings |
  | Oni Mask | pull it down, roar | kneel to it, burst up |
  | Forbidden Path | fall on all fours | torn open |
  | Dragon's Dogma | dragon's breath: both palms | rising dragon: a spinning uppercut |
  | Spirit Avatar | puppeteer, swinging with the giant | vessel, afloat inside it |
  | Five Shadow Gong | big wind-up | whirl; both really hold the mallet |
  | Astral Projection | lotus, afloat | empty shell, on its knees |
  | Pressure Point Press | needles | open palm |
  | Shadow Clone Medics | three seals | smoke pellets |
- Moves for the weapons' Alts.
- The looks not picked are in commit `caa42fc`: DPS side-on stance, blade run, side wheel; Healer floating monk, glide, backflip; Tank
  horse stance, shoulder charge, cartwheel.

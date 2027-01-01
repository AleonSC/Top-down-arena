# Ninja: its body moves in the 3D view

Status: **built** (Dec 2026), as the owner picked on [Ninja body animations](https://claude.ai/artifact/PBtnsKV7dpYJzhtbYpB4TL).
The Katana keeps its own moves ([`KatanaMoves3D.md`](KatanaMoves3D.md)); a Ninja with one dodges with the old flip, and casts as with any other weapon.

| | DPS | Healer | Tank |
|---|---|---|---|
| Stand | low crouch | crane on one leg | iron gate: a low bow stance |
| Run | flat out, arms streaming back | light bounds | low stalk |
| Dodge | swallow corkscrew | crane leap: a turning split | knee slide |

- **Weapons:** the other 11 each have their own set, one move per step of the combo. The Fuma Shuriken has more for its Orbit stance.
- **Acupuncture Needles:** reworked since (`Docs/NeedlesRework.md`, `NeedleMoves.cs`): a throw from each hand, a spinning leap, a palm thrust.
- **Casts:** the 12 abilities, Death Lotus, Blossom Storm and Thousand Clones, most with hand signs; the weapon goes on the back meanwhile.
- **With the Katana** the same casts are laid over the sword's pose: it waits in its scabbard, and a swing begun meanwhile takes it out again.
- **The other nine ultimates**, as picked on [Ninja ultimate animations](https://claude.ai/artifact/13fYjHqhbumUzSKwqRwwd2):

  | | |
  |---|---|
  | Hundred Paper Cranes | folds at the chest, lifts them on both palms, turning the way they circle, points: go |
  | Oni Mask | drags the mask down over its face, then roars, arms wide |
  | Forbidden Path | a hand sign, a hop, down on all fours |
  | Dragon's Dogma | both palms thrust out as the jaws, braced till the tail is out |
  | Spirit Avatar | hauls the giant up, then swings an unseen brush in time with its |
  | Five Shadow Gong | winds the mallet over its shoulder, a step, and strikes: it really holds it |
  | Astral Projection | afloat, legs crossed, till the spirit is back (it still runs if it can) |
  | Pressure Point Press | a needle in from the right, the left, then both, press by press; a hand sign to end on |
  | Shadow Clone Medics | three quick seals, then both arms show the clone out |
- **The weapons' Alts**, as picked on [Ninja Alt animations](https://claude.ai/artifact/UFALUKKMrZSZVh4nPMdaAe) (the Katana's dash has its own move):

  | | |
  |---|---|
  | Kusarigama | Dragnet: both arms flung wide, then sat right back on the chain (`KusariMoves.cs`) |
  | Bo Staff | the stance changes: Pole Kick plants the staff and swings round it, both feet out; Floodgate runs ahead behind it held across (`BoStaffPose.cs`, every move's keys) |
  | Fuma Shuriken | flings the star up off a turn, leads it round with a hand, snatches it back |
  | Nodachi | Ebb and Surge (`NjFire`); while they cool down: flicks the blade clean and raises it by the ear, side on; swings it overhead on the way out |
  | Acupuncture Needles | a straw doll held up and stabbed three times, slammed down and nailed (`NeedleMoves.cs`) |
  | Spirit Fan | Great Fan: the fan grows huge over its shoulder, then both arms sweep it right across (`FanMoves.cs`) |
  | Ofuda | pours the Paper Serpent out and leads it about with both hands; slaps a charm to the floor and calls the Torii Gate up |
  | Twin Tessen | Swallow Dance: low and gone, one dash and one cut after another (`TwinTessenPose.cs`), home with its back to them, and the fans shut |
  | Shuriken | draws the Great Star over its shoulder and rests it there; slings it back after |
  | Dragon Fang Kunai | falls out of the air onto the mark, kunai first |
  | Nunchaku | bounces from foot to foot behind the wheels; Rotor and Hammerfall are in the air (`Docs/NunchakuRework.md`) |
- **The Oni Mask** sits on the head wherever the pose puts it (the Katana's poses too).

## How it plays

- Every Ninja on every screen, from what each screen sees anyway: a shot leaving the hand, a combo's effect, the chain going out, an
  ability's name. No message was added.
- A wind-up starts before its throw while Fire is held, timed by the last gap between two throws.
- A lone figure in a menu only stands.
- `Game/Views/Models/NinjaAlts.cs` has the Alts' (`NjAlts`).
- `Game/Views/Models/NinjaUltimates.cs` has the nine ultimates' (`NjUlts`, `NjKeeps`, `NjPress`).
- `Game/Views/Models/NinjaKatana.cs` lays the casts over the Katana's pose (`NjLay`).
- `Game/Views/Models/NinjaMoves.cs`: `NjStand`, `NjRun`, `NjDodge`, `NjFire`, `NjCasts`, each a line of poses in time in the Katana's pose
  language. `Tools/Preview/ninja.sh` makes the clips.

## Not built

- The Alts' looks not picked are in commit `e0ed91449`.
- The ultimates' looks not picked (B on that page) are in commit `3efd5bc`; the others are in commit `caa42fc`: DPS side-on stance, blade run, side wheel; Healer floating monk, glide, backflip; Tank
  horse stance, shoulder charge, cartwheel.

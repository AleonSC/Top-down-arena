# Knight: its body moves in the 3D view

Status: **built** (Dec 2026). Drawing only: hits, reach, timing and damage are what they were. The Katana's pose language
([`KatanaMoves3D.md`](KatanaMoves3D.md)) with the weapon's own look under it.

## The audit

| What | Before | Now |
|---|---|---|
| 9 of the 12 weapons | swung flat at waist height, the body hardly moving | a whole-body move for every step and Alt (about 60 clips) |
| Halberd | the Overhead Chop never went over the head; the pole ran through the body; the Reaping Wheel turned round a still body | hauled up off both feet and brought down; the whole body turns with the Wheel; the Rend rips out of the floor (moves since replaced: `Docs/HalberdRework.md`) |
| Lance | the jabs and the Breaching Thrust looked the same | two stances with clips of their own, lance and shield too (`LanceMoves.cs`, `Docs/LanceRework.md`) |
| Bulwark | the shield slid round a still body, hands not on it | both hands on it, driven off the back leg; the Bash runs head down (moves since replaced: `Docs/BulwarkRework.md`) |
| Quarterstaff, Lightbringer | the third step had no real overhead | leapt, both hands, down |
| Censer | the Benediction hardly turned the body | whirled over the head, down to a knee |
| Vowguard | every step was the sword pointing another way | 18 steps from two guards, the shield with moves of its own |
| Rapier | every thrust was the same arm | en garde, a lunge, a low thrust, one over the top, the Riposte laid out flat |
| Warhammer | a good raise, then a still body for the slam | Hammer and Nail and Batter Up, a clip each (`Docs/WarhammerRework.md`) |
| Their trails | flat on the floor | the path of the weapon as drawn |
| Twin Blades, Greatsword, Arc Knuckles | had moves, but the body was the mirror image of them: each weapon held by the wrong arm across the chest, the twist and the feet the wrong way | the body on the weapons' side |
| 24 abilities and ultimates | the body did nothing (only Leap Slam rose) | a gesture each: a standard thrown overarm, a horn blown, a bell struck, a portcullis hauled, ... |
| Excalibur | floated beside the hands | moves of its own in place of the weapon's (`ExcaliburMoves.cs`): taken from the lake, heaved, spun and chopped, driven in |

## How it plays

- Every Knight on every screen, from what each screen sees anyway: the look's own effect for a swing, an ability's name for a cast. No message was added.
- A swing under way keeps the weapon, the feet and half of the body from a cast. Walking keeps most of a swing's twist and lean, and takes the feet back.
- With effects off, and in Top-down, it is all as it was.

## The code

- `Game/Views/Models/KnightMoves.cs`: the engine. A clip is laid over the look's pose (`KmShape`, from `WpFlush`); one that starts with `!` has the hands and
  the way the weapon points to itself. The body goes to `BmHero`; the wake is `KmTrails`.
- `Game/Views/Models/KnightClips.cs`: the nine weapons' clips, and which is playing (`KmMoveOf`).
- `Game/Views/Models/KnightCasts.cs`: the casts (`KcCasts`), laid over whatever pose the weapon gave (`KcLay`); Excalibur has its own set (`ExcaliburMoves.cs`).
- `KtAxes` (`KatanaMoves.cs`): the frame every pose is in, y to the figure's right, for the weapon, the arms, the feet and the trail alike.
- Clips: `NJKIT=Knight Tools/Preview/ninja.sh 5,2,95 a=fire:Halberd b=alt:Lance c=cast:SiegeBell/Warhammer`.

## Not built

- A stand, run and dodge of each role's own, as the Ninja has.

# Hemomancer: its body moves in the 3D view

Status: **built** (Dec 2026).

The audit behind it: the Hemomancer's effects were rich, but the figure casting them stood still. Only the Blood Lash and the Heart Flail
moved an arm, no ability or ultimate moved anything, and the blood came out of a point in front of the body, not out of a hand.

## What moves now

- **Weapons:** a whole-body move for each step or shot, and a stance of its own for each weapon.

| | Weapon | Moves |
|---|---|---|
| Tank | Blood Blast | (Reworked: `Docs/BloodBlastRework.md`) a scythe swung round, two rakes, two saws sent out, fists into the floor, a somersault with a crescent; the Alt ridden |
| | Blood Lash | Its five moves and Alt, whip and all (`LashMoves.cs`) |
| | Gore Mortar | Crams the first shell in, tears out a rib for the second and his heart for the third, his fist closing as it beats; blasts off, turns over and comes down feet first for the Red Leap |
| | Leech Tendrils | Thresher: lashes out, heaves one over its head and down left, one right, whirls them together and brings them down out of a jump. Swallow Whole: winds both hands together, thrusts out, hauls in, leans back, heaves forward |
| Healer | Transfusion Darts | Its own chain and Alt (`DartMoves.cs`, `Docs/TransfusionDartsRework.md`) |
| | Vein Tether | Heartline: throws the vein out, then one hand holds it while the other squeezes a heart in time with the beats; a jerk as it bursts, torn out with a spin as it is let go. Lamprey: blood winds up both arms, thrust out, bucking at each gulp, reared back and hurled down |
| | Sanguine Orb | An overarm serve, a spinning smack, a leaping spike; the Crimson Maw: slams it down with both hands, then bites along with the jaws |
| | Heart Flail | Turns and leans with the swing |
| DPS | Needle Swarm | Leads the flock like a conductor; Alt: shuts the Iron Maiden by main force, wrings it and throws it open |
| | Implosion | Hooks a moon out with its right, its left, then a whole turn; leaps and brings all three down with both fists. Dead Weight: floats, arms rising, and brings it all down |
| | Blood Brawler | A punch for each of its seven steps; the Puppet Flail (it spins with the puppet, `HmSpin`) and its two-blow hammering |
| | Embolus Spears | Casts with each arm and hauls both back; hurls both up and closes his fist; spins them on their cords; Alt: holds the Great one overhead and hurls it |

- **Alts, the 12 abilities and the 12 ultimates:** each has a cast. What lasts has a pose it holds: Blood Shell, Blood Wall, Arterial Spray,
  the Crimson Harvest ball (carried overhead, then thrown), Blood Boil, Blood Ravager, Vein Tithe, Bloodbath, Heart of the Swarm.
- **Blood at the hands:** it trails off a fast hand, gathers in a hand that's charging, and drips from it.
- **Out of the hand:** the Vein Tether's beam, the tendrils, the blood an Implosion hooks out, the Brawler's strings, the spears' recall, the mortar's clot and
  the Arterial Spray leave the hand that casts them. The Spray also falls toward the floor instead of lying on it.
- **Blood Brawler:** its left fist was a second right hand, and the two strings crossed. Both are fixed.

## How it plays

- Every Hemomancer on every screen, from what each screen sees anyway: an effect, a shot, a cast's name, a replicated state. No message was added.
- A cast isn't cut short by the weapon; the next swing waits for the part that needs the hands.
- `Game/Views/Models/HemoMoves.cs` runs it (`HmTick`: stance, then what it holds on to, then the move). `HemoClips.cs` has the poses, a line each
  in the Katana's pose language ([`KatanaMoves3D.md`](KatanaMoves3D.md)).
- `HmFrom(p, side, flat, out z)`: where a hand is, for a look that draws out of it.
- Preview: `STAGENEAR=30 STAGETURN=180 Tools/Preview/stage.sh <out> BloodBlast SanguineOrb:ult2 ...` (seen from the front).

# Shared casts in the 3D view

Status: **built** (owner picked "Missing gestures" from the second animation audit, Dec 28).

Abilities that any class can hold (boss loot, shared picks), and the Arcanist's and Engineer's own, had no body move: the name came up and the figure stood
still. `Game/Views/Models/SharedCasts.cs` (prefix `Cg`) lays a short move over whatever pose the class has.

- **When:** the ability's callout begins it (`CalloutOf`), once, on every screen; nothing is sent over the network.
- **What moves:** the whole upper body turns round the hips (`bmRoot` in `BmHero`), the weapon and both hands go with it (`WpFlush`), the left hand lets go
  and makes the gesture unless it holds a weapon of its own, the feet step if it stands still.
- **The moves:** `CgMoves`, a `KtClip` string an ability (`KatanaMoves.cs` has the letters): `l` the left hand's place, `w` turn, `n` lean, `s` side, `c`
  crouch, `u` up, `R`/`L` the feet. Shared by every class; the Soldier plays the same table through its own engine (`SoldierCasts.cs`). The Summoner keeps
  its any-cast move (`SmAnyCast`).
- **Check:** each move takes the left hand or the shoulders at least 6 units from rest, with no one-frame jump over 7, on every class.

The abilities: ScytheThrow, RodCage, Overdrive, RoyalDive, Starburst, Blink, Totality, Shockwave, StunGun, Salute, Turret, BonePrison, Swallow, MeteorCall
(shared); GrandSigil, KineticGrasp, MyDomain, PhaseStep, RunicArray, SanctumSigil, ArcaneTether, SigilOfRuin, TelekineticCrush (Arcanist); Bastion,
DragPylon, MedPylon, SafeRoom, Breach, VectorWall (Engineer). Possess has none: your body is a statue from the first frame.

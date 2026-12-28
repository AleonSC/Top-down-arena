# Ninja: its body moves in the 3D view

Status: **mock-up, waiting for the owner's picks** (Dec 2026). Nothing plays in the game yet: `NjLook` is null there.
Pick page: [Ninja body animations](https://claude.ai/artifact/PBtnsKV7dpYJzhtbYpB4TL). The Katana keeps its own moves ([`KatanaMoves3D.md`](KatanaMoves3D.md)).

## Audit: what the body does today

- **Stand, run, dodge:** the same upright stand and run as every class, and one front flip for all three roles.
- **Weapons:** the Katana has whole-body moves. Shuriken, Fuma Shuriken, Needles, Spirit Fan and Ofuda leave the body frozen; the Kunai
  moves one arm; the Tessen, Kusarigama, Bo, Nodachi and Nunchaku swing flat at chest height on a still body.
- **Abilities and ultimates:** none of the 16 filmed (the 12 abilities, Death Lotus, Blossom Storm, Thousand Clones, Hundred Paper Cranes) moves
  the body, only effects play. The other 8 ultimates were not filmed.

## The mock-up

| | DPS | Healer | Tank |
|---|---|---|---|
| Stand and run **A** | low crouch, arms streaming back | crane on one leg, light bounds | horse stance, shoulder charge |
| Stand and run **B** | side-on behind a hand sign, blade run | floating monk, glide | iron gate bow stance, low stalk |
| Dodge **A** | flat corkscrew | turning split leap | knee slide |
| Dodge **B** | no-hands side wheel | stretched backflip | cartwheel over both hands |

Every weapon but the Katana has its own set of moves, one per step of its combo. Twelve abilities and three ultimates (Death Lotus, Blossom Storm,
Thousand Clones) have a cast, most with hand signs; the other ultimates have none yet.

## To build after the picks

1. Keep the picked looks, take the others and the `NjLook` switch out.
2. Start a move for everyone: the mock-up reads `FireCd`, which only the host has. Teammates' moves should start from the newest bullet of
   each owner (as `OnKunaiThrow` does) and the steps already sent (`BoStep`, `KusariStep`, the step effects). No protocol change.
3. The other ultimates' casts.

`Game/Views/Models/NinjaMoves.cs`: `NjStand`, `NjRun`, `NjDodge`, `NjFire`, `NjCasts`, each a line of poses in time in the Katana's pose language.
`Tools/Preview/ninja.sh` makes the clips.

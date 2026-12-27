# Arc Knuckles: the Knight DPS's fourth weapon

Status: **built** (Dec 2026, protocol 635; the Hook, the hang and the grab refund: 638): the Sky Breaker combo and the Chain Fist, picked by the owner from the mockups in [`KnuckleMoves3D.md`](KnuckleMoves3D.md).
They replace the two stances (Brawl with its click wheel, Rocket), which are deleted; `git log -- Docs/ArcKnuckles.md` has that design and the one before it.
Players' numbers: `README.md`, the Arc Knuckles' row. About 87 damage a second, with the other DPS Knight weapons.

## Fire: Sky Breaker

Jab → Cross → Hook → Rising Uppercut (launches the group, and you go up) → Air Flurry (five punches up there) → Meteor Hammer (both fists into the floor). A click a move; held Fire goes on.

- **Being in the air** (`Player.KnuckleAir`) is no safety: you're hit as ever, and you hang over the one spot (`KnuckleHangs`: no walking, sprinting or Dodge). Raising the parry brings you down, and the Chain Fist still pulls you to a heavy one. You come down `KnuckleHang` after your last move, and then the combo starts over.
- The Flurry keeps up an enemy that's already coming down (`FlurryFalling`), so the Hammer catches the group; heavies and bosses aren't launched, only hurt.
- The Fire Rate cards speed up the whole combo (`KnucklePace`).

## Alt: Chain Fist

At any point in the combo, in the air too. The combo keeps its place, and a punch it cut off before it landed is still the next one.

- **Most enemies** are reeled in, up to you if you're in the air. **Heavies, bosses and those that never move** stay, and you're pulled to them, untouchable on the way.
- The next click is then the **Haymaker**: it throws the enemy through the others. Heavies and bosses take more damage instead.
- What it caught dying before you let go of it (the fist, the Haymaker, its flight, a teammate) takes half the cooldown off (`KnuckleGrabKill`, `KnuckleGrabRefund`); one its lightning kills doesn't.
- A click during the flight waits for the catch.

## Counter Hammer

A card (`Docs/MoveSwaps.md`): a perfect parry arms it, the next click is the gold slam. Raising the parry lets go of the chain and starts the combo over.

# Nodachi (Tank Ninja, 4th weapon)

Status: built; reworked Jan 1 (four-step chains, a move on the stance change: `Docs/NodachiRework.md`).

## The owner's decisions

- Alt is a **stance change**: Arashi (Storm) is long sweeping AoE, Mamori (Guard) is quick defensive moves. The change does a move of its own (Jan 1).
- Each stance has its own combo, and **switching keeps both places**.
- The combo **never goes down** on its own (no idle timer); **raising the parry resets** both.
- Finishers (◆) don't end the combo; they're just a step in it.
- The moves must flow together smoothly in game.

## The chains

| Stance | 1 | 2 | 3 | 4 | The change into it |
|---|---|---|---|---|---|
| Arashi | Hikizuri | Kesagiri | Tatsumaki | Kabuto-wari ◆ | Surge |
| Mamori | Kasumi-zuki | Suriage | Tsuka-ate | Issen ◆ | Ebb |

Ebb and Surge each have a 5 s cooldown (`Game.NodChangeCd`); in between, Alt only changes stance.
Numbers are in README.md (Ninja weapons table) and `Core/NodachiMotion.cs`.

## How it flows

Each step's first wind-up eases from wherever the blade was, its strikes play from key poses, and the recovery eases into the
stance's ready pose (Arashi low and trailing behind, Mamori's point at their eyes). The Storm chain is ordered so each step starts
near where the last ended: Hikizuri rips up to the left where Kesagiri starts, Kesagiri ends right where Tatsumaki winds back, and
Kabuto-wari lifts off out of its last turn. Ebb ends with the point up in Mamori, Surge with the blade where Arashi's next step takes it.
In the 3D view the blade leaves its own wake (`Game/NodachiFxLook.cs`), and each step has its own body pose (`NjFire`, NinjaMoves.cs). The blade's line is moved off the
player's middle there (`NodFrom`, NodachiLook.cs), so the hilt and the hands go round the body and not through it; the hits stay where they are.

## Sounds

`Game/NodachiSoundBank.cs`: one sound per step, sent at the press and timed from the motion; Ebb and Surge have their own;
a cut landing, a block, and a shing for a switch with no move (low and heavy into Arashi, crisp into Mamori).

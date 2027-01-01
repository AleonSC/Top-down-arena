# Wisp Lantern rework

**Status: built. The owner picked a chain of five from two looks (Fire) and `cage` (Lock-Up, Alt, in place of Nova)** on the [pick page](https://claude.ai/artifact/BrCWjpnXFpDySwJDgpLxx1). Rules: `Core/WispLantern.cs`, `Core/LockUp.cs`; look: `Game/Views/Models/WispMoves.cs`; clips of the real thing: `Tools/Preview/wispclip.sh`. The others stay mockups: `Tools/Preview/wispmock.sh` (`ShotWispMock.cs`).

## As built

| Step | From | What | Numbers |
|---|---|---|---|
| Flick | `lights` 1 | one wisp through two enemies and back | 30 each, 0.6 s |
| Cross | `lights` 2 | two from both sides, crossing | 26 each, 0.5 s |
| Haunt | `haunt` 1 | one into an enemy, burning it from inside for up to 3 s | 12, then 20 a second, 0.6 s |
| Haunt | `haunt` 2 | two more, into fresh enemies first | the same, 0.53 s |
| Tear out | `haunt` 3 | all torn out at once, hauling them 34 px toward you | 70 in 46 px, +10 a further wisp in the same one, 1 s |

- One enemy on its own: 80 DPS measured (84 before). With no wisp in anyone, Tear out is passed over.
- A dead enemy's wisp goes on to another within 180 px. Wisps over three join the steps, half of them in each Haunt.
- Lock-Up: 9 s; 60 over 0.9 s in 78 px, then 50 in 115 px; each wisp over three burns a third more.

## Before

- Fire: three wisps circle you and go one at a time to the enemy you aim at: 22 damage each, 4 a second, up to 420 px (about 84 DPS). One pose, every press the same.
- Alt, Nova (6 s): a ring runs out to 420 px, 22 damage.

## Fire (one; three presses each)

| Look | 1 | 2 | 3 | Numbers |
|---|---|---|---|---|
| `lights` Three Lights | flick one wisp through two enemies and back | two sweep wide from both sides and cross | all three wind up over the lantern and go as one comet | 30, 2 × 26, then 60 in 85 px: about 89 DPS |
| `lamp` Lamp on a Chain | swing the lantern out on its chain; it throws a crescent of ghost fire | back across | whirl it overhead and slam it; the wisps run on along the floor as three lines of fire | 35, 35, then 70 in 70 px: about 87 DPS; lantern 150 px, fire to about 290 px, slam lines to 355 px |
| `haunt` Haunt | a wisp goes into an enemy and burns it from inside | two more | hold the lantern out and tear all three back out, hauling the enemies toward you | 12 a wisp, 20 a second while inside, 80 torn out in 46 px: about 85 DPS |

## Alt (any; in place of Nova)

| Look | What | Numbers |
|---|---|---|
| `gulp` Big Gulp | the wisps merge into one giant that charges, swallows everyone in its way, swells and bursts | 90 in 110 px, 250 px charge, 8 s |
| `out` Lights Out | pinch the flame out: it goes dark, you can't be hit for 1 s and the wisps cut everyone; relight it and every cut goes off | 18 a cut (up to 15), then 40, and 40 in 90 px round you, 9 s |
| `away` Spirited Away | the wisps lift you over enemies, leave a trail of ghost fire and drop you with a blast | up to 285 px, 20 a second for 3 s, 50 in 90 px, 8 s |
| `cage` Lock-Up | throw the lantern: it grows, drops on a crowd as a cage, holds it with the wisps inside, then blows open | 60 over 0.9 s in 78 px, then 50 in 115 px, 9 s |

Heavies and bosses take the damage but aren't moved, swallowed or held.

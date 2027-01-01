# Wisp Lantern rework

**Status: mockups, waiting for the owner's picks** on the [pick page](https://claude.ai/artifact/BrCWjpnXFpDySwJDgpLxx1). Nothing of it is in the game. Clips: `Tools/Preview/wispmock.sh` (`ShotWispMock.cs`): the real figure, wisps and enemies drawn by the game's 3D code, acting a script; damage numbers are proposals.

## Today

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

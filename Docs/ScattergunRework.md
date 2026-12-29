# Scattergun rework

**Status: built** (protocol 648): **Slamfire** (Fire) and **Skeet** (Alt), the owner's picks from https://claude.ai/artifact/Sn4XyfAtQerRFNu1vo2jwd. The other options below are kept as offered, not built.

## Built

- Rules: `Core/Scattergun.cs`. Moves and effects (3D view): `Game/Views/Models/ScatterMoves.cs`, played through the Soldier's own pose, so it walks, casts and dodges as before.
- **Slamfire:** pellets of 6; five blasts of 5, then one of 11. Gaps 0.38, 0.32, 0.25, 0.2, 0.42 s, reload 1.13 s (all shorter with fire rate). The sixth throws light enemies up to 90 px (half at the end of its range, stopped by walls) and stuns them 0.8 s. Not firing loses a blast of pace every 0.4 s, so letting go never skips the reload.
- **Skeet:** as offered; the shot comes 0.6 s after the press, and the gun fires again 0.2 s after that.
- Kept: double damage within 120 px, no drawn muzzle flash, Point Blank (its shove counts for the sixth blast too).
- Tests: `slamfire`, `tankalts`, `scatterflak`.

## Before

- Fire: 5 pellets of 7 every 0.45 s, 260 px; double damage and a shove within 120 px. About 78 DPS, 154 at point blank.
- Alt: Shock Grenade, 30 in 110 px, stun 1.8 s; 3 of them, one back every 5 s.
- The same shot each time from a still body, enemies hardly react, and the body hardly moves for the Alt.

Kept in every option: double damage at point blank, no drawn muzzle flash (light, shock ring, smoke and blue darts only). Heavies and bosses take the damage but aren't moved. All numbers are first guesses.

## Fire (one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `breach` | Breach and Clear | Blast 35 · Butt Stroke 22 (stuns, steps in) · Blast 35 (short stun) · Contact Shot 60 (muzzle in the gut, lifts one enemy and fires it 150 px into those behind) | blasts double at point blank; best on one enemy |
| `slamfire` | Slamfire | hold Fire and walk in: six blasts, each sooner than the last, the sixth the big one with a shove; then two shells thumbed in | 30 a blast; about 80 DPS at range, 160 close |
| `spincock` | Spin Cock | one-handed, spun round the hand to load: Right Sweep 35 (about 100°) · Left Sweep 35 · Floor Blast 45 (95 px, throws up, stun 0.5 s) | about 77 DPS; best on crowds |

## Alt (any)

| Id | Name | What | Numbers |
|---|---|---|---|
| `skeet` | Skeet | the shock grenade tossed up and shot out of the air, lightning on everyone below | 40, 150 px, stun 1.8 s; 3 grenades, one back every 5 s |
| `dragon` | Dragon's Breath | a red shell: a roar of fire swept across them, then the floor burns | 60 over 0.7 s, 200 px; floor 15 a second for 3 s; 9 s cooldown |
| `overpump` | Overpump | hold Alt to rack up to four shells into one shot, let go | 60 to 220, 250 px cone; slides you back 40 to 85 px |
| `blastjump` | Blast Jump | fire at the floor to go over their heads, one blast down in the air, land on them | about 235 px; landing 50 in 90 px; can't be hit in the air |
| `sender` | Return to Sender | a blast of pressure turns enemy shots back and shoves everyone | 110°, 240 px; 30, shoves 70 to 90 px; 6 s cooldown |

# Burst SMG rework

**Status: built (Dec 30): Stitch and Mag Dump**, the owner's picks. Rules: `Core/BurstSmg.cs`, `Core/MagDump.cs`; look: `Game/Views/Models/SmgMoves.cs`. The other options stay here as ideas; their clips are on the pick page: <https://claude.ai/artifact/NF6zFURvRXKAKKgjxyR9tm>.

## Before

- Fire: 5.5 a round, automatic (one every 0.095 s) or bursts of five; about 55 DPS. 8% of hits knock a tiny health orb loose (6 health).
- Alt: switches between the two.
- One pose for both modes, nothing builds up or lands, and the healing is luck.

## Built

- **Stitch**: as in the table. The third burst lifts light enemies with every hit, the last round shoves them 40 px and stuns 0.6 s. One orb a string, also when the third burst kills first. The steps in (12 and 18 px) only happen while you stand still. Hits on an airborne enemy do the usual 25% more.
- **Mag Dump**: as in the table, with a 50 px lunge. A miss sends the magazine ahead as plain rounds and costs 3 s instead of 7. Whoever is held can't act, and dies at the boot at the earliest.
  **On a boss or a heavy** (Jan 1): you ride it instead of lifting it, and flip backward off it with the boot, untouchable. The boot does 60: the 30 of the throw that can't happen is made up, no more.
- **Redline** (Rare card): 2 more rounds a burst, the string 20% faster.

## The options

In every option below the mode switch goes. Orbs are the usual 15-health ones, not the tiny 6. All numbers are first guesses. Heavies and bosses take the damage but aren't moved.

## Fire (one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `stitch` | Stitch | three bursts: from the hip, from the shoulder, then the muzzle climbs and sews a seam up one enemy, who is lifted and drops a health orb every time | 5 rounds of 5, 5 of 6, 8 of 7 over 1.9 s: about 58 DPS on one |
| `boil` | Boil Over | hold: the barrels turn faster and glow while the boots slide back; let go (or fill it) and they vent healing steam | 8 to 22 rounds a second, 6 a round: about 54 DPS with the 0.9 s vent; heals 5 to 30 in 115 px, by heat, and shoves 26 px |
| `round` | Roundabout | one-handed: sweep left, sweep right, then a full spin on the heel | 7, 7 and 20 rounds of 8; about 35 DPS on one, 140 on four; the spin reaches 210 px and throws light enemies 44 px |

## Alt (any; in place of the mode switch)

| Id | Name | What | Numbers |
|---|---|---|---|
| `flip` | Flip Side | two magazines taped together, flipped to the green end: rounds pass through allies and heal them | 20 rounds of 5.5 over 1.2 s; heals 2 a round to everyone in line; 8 s |
| `slide` | Knee Slide | on the knees between them, shooting up at each side; whoever is passed is thrown up and drops an orb that you scoop up | 235 px, 30 each, can't be hit; 7 s |
| `dog` | Walk the Dog | the gun thrown out on its strap, where it spins like a yo-yo, firing all round, then yanked back | 30 rounds of 6 in 125 px, up to 200 px away, 1 s, no gun meanwhile; 8 s |
| `swat` | Swat | the barrels shoot enemy shots out of the air; each one becomes a drop of health for whoever needs it | 1.2 s, 120 degrees, 190 px; up to 20 shots, 3 health each; 9 s |
| `dump` | Mag Dump | grab one, muzzle in the gut, the whole magazine, then a boot into the ones behind | 14 rounds of 5, boot 30, 30 to those it hits; 3 orbs; 7 s |

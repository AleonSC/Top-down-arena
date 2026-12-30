# Grenade Launcher rework

**Status: built** (protocol 655): **Skipping Stones** (Fire) and **Don't Look Back** (Alt), the owner's picks from https://claude.ai/artifact/1gqq59cA7vMgNbwxhQs1HC. The Alt is only the volley ("no turn away and walk, just the move itself"), so in the game it's called **Danger Close**. The other options below are kept as offered, not built.

## Built

- Rules: `Core/GrenadeLauncher.cs`. Moves and effects (3D view): `Game/Views/Models/NadeMoves.cs`, played through the Soldier's own pose, so it walks, casts and dodges as before.
- **Skipping Stones:** as offered, toward the cursor (150 to 380 px): touches at 41%, 71% and 100% of the way, 42, 42 and 58 px. One enemy takes only the best of a grenade's touches: with all three, it did 94 DPS on one enemy instead of about 55. Measured: 59.
- **Danger Close:** as offered: 45 each in 48 px, the last in 78 px. The gun fires again 0.95 s after the press; the drum isn't touched.
- Extra Projectile: +1 skipping grenade, fanned out. Heavy Drum: +2 grenades a drum, Danger Close 20% wider.
- Gone: the smoke canister. The Smoke Bomb gadget keeps its cloud.
- Test: `grenadelauncher`.

## Before

- Fire: 6 grenades of 44 (72 px), one every 0.42 s, 60 to 380 px away, then a 1.5 s reload. About 66 DPS on one enemy.
- Alt: a smoke canister, a 105 px cloud for 6 s: regular enemies slowed 45% and jammed, bosses slowed 30%. 3 canisters, one back every 6 s.
- The same lob each time from a still body, nothing to do point blank, and the smoke has no payoff.

Kept in every option: no drawn muzzle flash (light, dust and smoke only). Heavies and bosses take the damage but aren't moved. All numbers are first guesses.

## Fire (one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `skip` | Skipping Stones | swung low from the hip; the grenade skips along the floor and goes off at every touch | 26, 26, 40 (throws up); a shot every 0.5 s, 6 rounds; about 55 DPS on one, 125 down a line |
| `daisy` | Daisy Chain | hold Fire to plant up to six blinking grenades on enemies or the floor, let go and a clacker sets them off in turn, each bigger | 20, 26, 32, 38, 44, 50; about 72 DPS with all on one |
| `mortar` | Walk It In | a lob near, a lob further, then down on a knee: a fat shell dropped down the barrel like a mortar's | 34, 34, then 80 in 84 px (throws up); 2.1 s a round, no reload; about 70 DPS |

## Alt (any)

| Id | Name | What | Numbers |
|---|---|---|---|
| `flash` | Light It Up | today's smoke; Alt again fires a burning round into it and the whole cloud goes up | 90 to everyone in the cloud; canisters as today |
| `roll` | Strike | the whole drum ripped out and bowled down the lane, going off all the way; a fresh drum slapped in | 6 blasts of 35 over 260 px, then a big one; reloads the gun; 8 s cooldown |
| `rain` | Don't Look Back | all six straight up, gun on the shoulder, back turned, walking away as they land | 6 blasts of 45 in 130 px, about 1.2 s later; 9 s cooldown |
| `deliver` | Special Delivery | a grenade stuck in an enemy's belly at point blank, and a boot back into their friends | 30, then 110 in 110 px; 7 s cooldown |
| `swing` | Home Run | the gun flipped and held by the barrel, a grenade tossed up and hit with the stock | 60 to each one it goes through, 90 where it bursts, up to 420 px; 8 s cooldown |

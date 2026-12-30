# Grenade Launcher rework

**Status: proposed.** Nothing is built. The owner picks one Fire and any Alts on the pick page: https://claude.ai/artifact/1gqq59cA7vMgNbwxhQs1HC. The clips come from `Tools/Preview/nademock.sh`.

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

To settle when building: what the extra-grenade upgrade does for the pick.

# Twin Rifle rework

**Status: options, nothing built.** Eight moves mocked up for the owner to pick from: one Fire, any number of Alts. Numbers are first guesses. This is the base Twin Rifle; its variants (Twin Rifle Auto, Out of Ammo) stay as they are.

Clips: `Tools/Preview/twinmock.sh 1 <id>` (the real figure, rifles and arena, no game rules behind them; its rounds fly at 1300 px/s, today's at 820). Pick page: https://claude.ai/artifact/A9EbyZCksmKxpaWbBXRErD

## Before

- Fire: two streams that meet on the first enemy in line, 6 a round, a volley every 0.13 s; 32 volleys, then a 0.9 s reload. About 76 DPS.
- Alt: a grenade from the tube under a rifle, 60 in 110 px and 8 shards; 60 hits load one, two at most.
- The body stands still behind both: the two rifles never do anything one couldn't, and the Alt looks like Fire.

## Fire (one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `onetwo` | One-Two | the rifles punch in turn, a burst each, the body behind them; both at once to finish; two magazines tossed up and caught in the rifles | 8 bursts of 3, then 12; 6 a round, about 76 DPS |
| `redline` | Redline | both drawn in over the shoulders, faster the longer it's held, boots sliding, barrels glowing; then a vent of steam | 7 to 28 rounds a second, 6 a round: 40 to 165 DPS, about 75 with the 0.6 s vent |
| `scissors` | Scissors | the streams sweep in from 30° either side, cross and open again; the rifles reach over the shoulders to the pack to load | 5 a round, double where they cross: about 60 DPS on one, up to 150 on a crowd |

## Alt (any)

Each use spends one charge, loaded by hits as grenades are today. Heavies and bosses take the damage but aren't moved.

| Id | Name | What | Numbers |
|---|---|---|---|
| `skeet` | Skeet | a grenade thrown by hand, shot out of the air over them | 90 in 110 px, tossed up |
| `blowback` | Blowback | both tubes into the floor: a backward flip, still shooting | 80 in 90 px, stun 0.5 s; back 200 px; 14 rounds |
| `flank` | Flank | the rifle arms stretch out down either side of a crowd and rake it | 28 rounds of 8, 230 px reach, 1.2 s standing still |
| `biggun` | Big Gun | the rifles lock side by side, a knee goes down, one shot down a line | 130 to all in 550 px, 0.55 s charge, back 60 px |
| `dive` | Dive | sideways through the air, both rifles firing, a roll, up on a knee | 220 px, 18 rounds, can't be hit in the air, both rifles reloaded |

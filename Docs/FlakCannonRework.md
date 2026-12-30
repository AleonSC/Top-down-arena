# Flak Cannon rework

**Status: mockups, waiting for the owner's picks.** Nothing is built. Pick page: https://claude.ai/artifact/YUfc71PVc7az66oTR1T3BU (picks in its `db`, collection `picks`)

Clips: `Tools/Preview/flakmock.sh 1 <id> ...` (`ShotFlakMock.cs`; preview only, the game's code has nothing of it).

## Before

- Fire: a shell every 0.8 s that bursts at the cursor, 39 in 80 px. About 47 DPS on each enemy in it.
- Alt: Proximity Shell, 45 in 95 px; arms in 0.55 s, goes off within 40 px, lies 15 s; one every 5 s, 3 on the floor at most.
- The same shot each time from a still body, enemies hardly react, and the Alt is fired like any other shot.

Kept in every option: bursts destroy enemy shots, no drawn muzzle flash (light, smoke and the shell only). Heavies and bosses take the damage but aren't moved. All numbers are first guesses.

## Fire (one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `ackack` | Ack-Ack | Floor shot 20 (throws up) · Airburst 30 · Big airburst 40 (slams down) | half again on anyone in the air; 50 to 65 DPS; best on crowds |
| `curtain` | Flak Curtain | four bursts walked left to right; the black smoke hangs and stops enemy shots | 28 each, 60 px; smoke 1.5 s; about 50 DPS; best for covering the team |
| `skip` | Skip Shot | side-arm, one-handed: the shell skims the floor and bursts at each of 3 skips; then the same backhand | 26 a burst (the last bigger), about 70 px apart; about 50 DPS; best on a line |

## Alt (any)

| Id | Name | What | Numbers |
|---|---|---|---|
| `betty` | Bouncing Betty | today's shell stamped into the floor; springs up and bursts at head height | 55, 100 px, throws up; 3 at most, one every 5 s |
| `mortar` | Fire for Effect | the gun stood on its butt, three shells dropped down the barrel, landing a second later | 3 x 50, 66 to 84 px; 9 s cooldown |
| `skies` | Clear Skies | one straight up: every enemy shot near blows up where it is and hurts whoever's beside it | about 220 px; 12 a shot; 8 s cooldown |
| `cookoff` | Cook-Off | the spare drum lit and bowled in: its shells go off every way, then the lot | about 15 pops of 10, then 50 in 105 px; 10 s cooldown |
| `circle` | Full Circle | one spin with the gun at arm's length, eight shells in a ring | 40, about 150 px, shoves up to 90 px; 8 s cooldown |

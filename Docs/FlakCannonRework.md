# Flak Cannon rework

**Status: built** (protocol 653): **Skip Shot** (Fire) and **Fire for Effect** (Alt), the owner's picks from https://claude.ai/artifact/YUfc71PVc7az66oTR1T3BU. The other options below are kept as offered, not built.

## Built

- Rules: `Core/FlakCannon.cs`. Moves and effects (3D view): `Game/Views/Models/FlakMoves.cs`.
- **Skip Shot:** every 0.8 s, side-arm and backhand in turn. Three bursts of 26: the first 98 px out (or on whoever stands nearer), then every 66 px; 50 px wide, the last 60. Each throws light enemies up and 13 px out, 26 px backhand. A wall ends it with a burst. An extra projectile is one more skip, closer together, all bursts 10% wider.
- **Fire for Effect:** 9 s from the press. Shells go up at 0.68, 1.04 and 1.4 s, each at the cursor as it is then (420 px at most), and land 1.27, 1.11 and 0.95 s later: 50 in 66 px, the last in 84 px, stun 0.8 s. You walk at 45% meanwhile. A stun, a parry, going down or changing weapon stops it; shells already up still land.
- Damage a second in the lobby's table: 96 (47 before): the bursts overlap on a big target.
- The old Proximity Shell lives on only as the Land Mine gadget; its Wide Burst card now widens the skips and brings Fire for Effect back 1 s sooner.
- Tests: `scatterflak`, `tankalts`.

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

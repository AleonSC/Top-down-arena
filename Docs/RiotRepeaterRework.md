# Riot Repeater rework

**Status: built.** The owner picked `lever` and `beanbag`. The mockups' code is gone (git history has it). Pick page: https://claude.ai/artifact/9W5DQ5mTxcq8tECdkP3xJD

## Built

- **Fire, Lever Action:** 36 a ball, one every 0.6 s, then 22 to each of 2 more (never the same enemy twice). A hit suppresses 25%, to the same caps as before. Crowd Control: 1 more bounce a stack, suppression builds 50% faster. An extra projectile: 1 more ball right behind the first, then a longer pause.
- **Alt, Beanbag:** 0.6 s to load (0.8 in the clip), then 110 and a 200 px flight that bowls the others over for 30 each; back 40 px; 8 s. One it kills dies where it comes down.
- Gone: Tear Gas (`ZoneKind.TearGas`). The Gas Grenade gadget and the Warden's gas are their own.
- Code: `Core/RiotRepeater.cs`, `Game/Views/Models/RiotMoves.cs`, `Game/RiotSoundBank.cs`; test suites `missilesriot`, `tankalts`.

The rest of this page is the options as offered.

## Before

- Fire: 11 a round, one every 0.18 s, about 60 DPS. Each hit suppresses: 8% slower shooting, up to 50% (bosses 25%), fading 25% a second.
- Alt: Tear Gas, 9 s. A canister that bursts after 0.5 s into a 100 px cloud for 5.5 s: suppressed to the cap, 30% slower.
- The body stands still behind both, suppression barely shows, and nothing about it says riot.

## Fire (one)

All three still suppress whoever they hit.

| Id | Name | What | Numbers |
|---|---|---|---|
| `lever` | Lever Action | one fat rubber ball at a time that bounces between enemies; the gun whirls round its lever to load | 36, then 22 to each of 2 more; a shot every 0.6 s (0.72 in the clip): about 60 DPS on one |
| `drill` | Riot Drill | a stamp and a burst, three times, walking them down; then the butt of the gun | 9 rounds of 11, then 40 and a 100 px shove into those behind; 22 px a step; about 62 DPS |
| `shield` | Behind the Shield | a riot shield on the left arm, the gun beside it; creeps forward, shots from the front stop on it | soaks 120, grows back in 4 s; about 45 DPS. Close to the Knight's Bulwark Barrier |

## Alt (any)

On a cooldown. Heavies and bosses take the damage but aren't moved.

| Id | Name | What | Numbers |
|---|---|---|---|
| `punt` | Gas Punt | the canister dropped and booted through the crowd, leaking gas, then today's cloud | 20 and a trip to those it hits; a trail 45 px wide for 4 s; 9 s |
| `sting` | Sting Ball | slammed into the floor, hops up, bursts into rubber balls that ricochet between them | 24 balls of 8 in 140 px, suppressed to the cap; 8 s |
| `dump` | Mag Dump | feet wide, gun on the hip, the whole magazine swept across and back; then a new one slapped in | 44 rounds in 1.4 s over 112°; they cower, no shooting for 1.5 s; 9 s |
| `kettle` | Kettle | one shell over their heads; four riot barriers slam down round them and slide shut | 40; boxed in for 3 s, can't move or shoot out, the team's shots go in; 12 s |
| `beanbag` | Beanbag | a fat shell loaded by hand; whoever it hits flies into the rest | 110, 200 px; 30 to each one bowled over; slides you back 40 px; 8 s |

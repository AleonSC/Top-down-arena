# Out of Ammo rework

**Status: built.** The owner picked `pin` and `mincer`. The mockups' code is gone (git history has it). Pick page: https://claude.ai/artifact/YBnaQJ1M7piRdcuJAuDW3g

## Built

- **Fire, Pin and Carve:** Cross Cut 12 · Rifle Jab 14 · Pincer 10 (lifts the nearest) · Carve 7 × 4 (everyone in front) · Boot 26 (170 px, 13 to each it bowls over). 90 in 1.75 s, 50 DPS measured. Once someone is held the string finishes by itself.
- **Alt, Mincer:** 14 every 0.2 s for 1.2 s within 96 px, then 30 and a 150 px shove; every shot in reach batted away; 6 s cooldown.
- The rifles' own bashes and the clap are gone; each still swats a shot by itself.
- Code: `Core/OutOfAmmo.cs`, `Game/Views/Models/AmmoMoves.cs` (`Game/OutOfAmmoLook.cs` is the retired view from above); test suite `outofammo`.

The rest of this page is the options as offered.

## Before

- Fire: knife 12 · 12 · 20. The rifle arms bash by themselves: 10 · 10 · 10 · clap 35. About 52 DPS.
- Alt: a 1.2 s spin, 14 every 0.2 s in 88 px, swats every shot; 6 s cooldown.
- The knife, the rifles and the body each do their own thing: nothing lands together, and the legs hardly work.

In every option the bashes move into the string, so a press moves the body and the rifles as one. Each rifle still swats a shot by itself (72 px, 0.5 s recovery). Heavies and bosses take the damage but aren't moved.

## Fire string (one)

| Id | Name | Presses | Total |
|---|---|---|---|
| `clubs` | Clubs | rifles twirled round and held by the barrels: Right Club 14 (150°) · Left Club 14 · Windmill 18 (full turn, 100 px) · Hammerdown 40 (leap, both overhead, 75 px crater, stun 0.5 s) | 86 in 1.65 s, 52 DPS |
| `pin` | Pin and Carve | Cross Cut 12 · Rifle Jab 14 · Pincer 10 (both rifles shut on one enemy and lift it) · Carve 7 × 4 · Boot 26 (kicks it 170 px, bowling over those behind) | 90 in 1.75 s, 51 DPS |
| `stilts` | Stilts | Lunge 14 (step in) · Scoop 16 (both rifles toss them up) · Vault 22 (over the planted rifles, both boots, 120 px line) · Drop 44 (hoisted up on the rifles, down with the knife, 75 px crater) | 96 in 1.8 s, 53 DPS |

## Alt (any)

| Id | Name | What | Numbers |
|---|---|---|---|
| `mincer` | Mincer | today's spin with the whole body in it, walking into them, every shot batted away; ends with the arms flung open | 14 every 0.2 s for 1.2 s, 96 px; last beat 30, shoves 150 px; 6 s cooldown |
| `homerun` | Home Run | both rifles as one bat: wind-up, step, swing | 60, 150°, 110 px; enemies fly 260 px, shots go back; 7 s cooldown |
| `lastround` | Last Round | knife tossed up, a shell slapped into each rifle, both barrels fired, knife caught | 100 point blank to 45 at 200 px; slides you back 80 px; 9 s cooldown |
| `longlegs` | Long Legs | the rifle arms stretch into legs and walk over the crowd, a stomp with every step | 320 px; five stomps of 20 (45 px), last slam 40 (75 px); can't be hit; 10 s cooldown |
| `cymbals` | Cymbals | both arms shoot out either side of a crowd and clap everyone together in front | 230 px; 40, stun 0.8 s; 8 s cooldown |

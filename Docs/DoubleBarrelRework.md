# Double Barrel rework

**Status: built.** The owner picked `snap` and `both`. The mockups' code is gone (git history has it). Pick page: https://claude.ai/artifact/BNcuvg3n55QfqETR3HeQyi

## Built

- **Fire, Snap Shut:** 9 pellets of 7 a barrel, 0.32 s apart, then a 1 s reload that shuts at 0.74 s. Fire pressed from 0.1 s before that to 0.16 s after loads it at once with two dragon's breath shells: 15 a second for 2.5 s. A miss costs only the chance. 88 DPS with Fire held (`weapondps`); point blank in the test, 94 held against 128 with every reload snapped. Quick Loader and fire rate shorten the reload, and the window never drops under 0.07 s before and 0.13 s after.
- **Alt, Both Barrels:** 0.2 s planted, then 140 up close to 50 at 300 px; light enemies thrown and stunned for 0.5 s; back 92 px; 5 s. Its own two shells, a fresh reload after.
- Fixed on the way: a Barrage copy no longer spends a shell.
- Bots time 6 reloads in 10.
- Code: `Core/DoubleBarrel.cs`, `Core/BothBarrels.cs`, `Game/Views/Models/DoubleBarrelMoves.cs`; test suite `doublebarrel`. The Tank's Scattergun stays as it was.

The rest of this page is the options as offered.

## Before

- Fire: 9 pellets of 7 a barrel, full damage to 140 px, down to 35% at 400; 0.32 s between barrels, then a 0.86 s reload. 101 DPS on a boss-sized dummy (`weapondps`).
- Alt: both barrels at once. The same 126 damage, only sooner: pressing nothing but Alt does 139 DPS, so there's no reason to use Fire up close.
- Both barrels look the same, and nothing helps the gun get close, where it does its damage.

## Fire (one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `popup` | Up and Out | the left barrel goes in low and tosses them up; the right catches them in the air and throws them into those behind | 9 pellets of 6, half again on anyone in the air; a 1.3 s cycle, about 104 DPS |
| `snap` | Snap Shut | two barrels, two shells in, flicked shut with one hand; Fire right on the snap and the next two are dragon's breath | burns; about 90 DPS, about 125 if you keep the beat |
| `stock` | Stock and Barrel | barrel, the butt, barrel, the boot; the kick jerks the gun open to reload | 54, 22, 54, 16; a 1.45 s cycle, about 100 DPS |

## Alt (any)

Each brings its own two shells, so it works in the middle of a reload, and ends in a fresh reload. A cooldown on each, so that it can't replace Fire. Heavies and bosses take the damage but aren't moved.

| Id | Name | What | Numbers |
|---|---|---|---|
| `both` | Both Barrels | feet planted, both from the hip: throws everyone in front, slides you back | 140 up close, down to 50 at 300 px; back 90 px; 5 s |
| `backfire` | Backfire | over the shoulder without looking; the recoil throws you boots first at whoever's ahead | 110 behind, boots 70; forward 170 px; 6 s |
| `circle` | Full Circle | two turns on the heel, a barrel each, everyone around blown outward | 80 to all in 150 px; 6 s |
| `grapnel` | Grapnel | a hook and chain from under the barrels reels you in; both barrels point blank | 320 px reach, 130; 7 s |
| `hoist` | Hoist | the barrels under one enemy, heaved overhead, both fired | 170 to it, 60 in 90 px where it lands; 8 s |

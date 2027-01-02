# Leech Tendrils rework

**Status: built. The owner picked `thresh` (Thresher, Fire) and `swallow` (Swallow Whole, Alt)** on the [pick page](https://claude.ai/artifact/Xpyu6z8gNu7QFSAGhZ1pCQ). Rules: `Core/LeechTendrils.cs`, `Core/SwallowWhole.cs`; look: `Game/Views/Models/LeechMoves.cs`; clips of the real thing: `Tools/Preview/leechclip.sh`. The mockups' code is gone (git history has it).

## Before

- Fire: held, tendrils reach 160 px across a 70° arc and hold the nearest 3 enemies, stunned. Blood builds for 5 s, then bursts for 80 a tendril (a lone enemy takes all three, 240); let go early and it bursts for the share built. It costs 2% of your max health a second and heals nothing; 1 s rest after. About 59 DPS.
- Alt, Reel (6 s): yanks what it holds to you, 10 damage and 20 a second held (up to 40).
- In the hand it is one long wait: nothing moves between the grab and the burst, and the Alt needs the Fire first.

Every look below works alone and heals you. The numbers were first guesses; the built ones are at the end.

## Fire (one)

| Look | What | Numbers |
|---|---|---|
| `thresh` Thresher | the tendrils seize three enemies and use them as flails: one slammed down left, one right, then all three cracked together overhead and driven into the floor | 18, 18, then 36 in 95 px; 160 px reach; heals 12 |
| `frenzy` Feeding Frenzy | three leech mouths strike like snakes, faster and faster, each bite gulped back to you; then all three bite one enemy at once and tear a chunk out | 8 a bite (11 bites), then 34; each bite heals 1, the last 8; 170 px |
| `under` Undergrowth | the tendrils dive into the floor, run under it, burst up round each enemy and squeeze; clench your fist and they pop | 10, a squeeze of 6 × 4, then 32 in 64 px; holds 3 for 0.8 s; heals 14; 230 px |

## Alt (any; in place of Reel)

| Look | What | Numbers |
|---|---|---|
| `swallow` Swallow Whole | the tendrils wind into one giant leech that swallows a crowd, the lumps run down its throat to you, and it spits them out as a cannonball | 20, then 55 in 80 px where they land; 5 swallowed; heals 10 each; 9 s |
| `stride` Blood Stride | four great tendrils tear out of your back and carry you over the crowd, each step a stab; then a leap and a slam | 25 a step, then 50 in 100 px; out of reach of the floor for 1.2 s; heals 25; 10 s |
| `kraken` Kraken | your hand in the floor, a pool of blood opens under a crowd; six colossal tendrils rise round it and come down one after another, then all together | 4 × 15, then 50 in 110 px; enemies in it can't leave; heals 30; 11 s |
| `shield` Meat Shield (held) | snatch three enemies and hold them in front of you: they take their friends' shots; let go and hurl them into the shooters | each shot taken hurts them for 15; thrown 50 in 84 px; up to 2 s; 8 s |
| `brood` Let Them Loose | tear the three tendrils off and throw them: giant leeches that crawl to an enemy each, drink till they're bloated, burst it, and hop home into your hand as health | 5 bites of 6, then 40 in 58 px; each leech home heals 12; 9 s |

Heavies and bosses take the damage but aren't moved, held or swallowed.

## As built

- **Thresher** (1.72 s a go, held or pressed): seizes the nearest 3 in a 100° arc, 160 px from your edge, half a slam's damage each. A slam left and one right (19 in 60 px), then the drive at the cursor (38 in 95 px), which flings them apart and throws them up. Heals 12. About 59 DPS, as before.
- A lone enemy does both slams; with nobody there the tendrils slam all the same. Heavies and bosses are latched onto, every slam comes down on them, and they rock back from it.
- The way each held enemy goes is worked out alike by host and screens (`ThreshAt`), so nothing is sent while it swings.
- **Swallow Whole** (9 s): lunges to the cursor (up to 214 px), bites 20 in 66 px, swallows 5, heals 10 for each bitten, spits them where the cursor is then (up to 290 px): 55 in 80 px, thrown up. Nobody light in its throat: it stays latched on a heavy or a boss, drinks 3 mouthfuls and rips itself off for the 55.
- Cards: Barrage adds a tendril, 20 px and 15% damage; Hungry Tendrils heals 30% more and hits 15% harder; Homing Rounds widens every hit (it's an area weapon now).

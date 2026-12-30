# Guard nightstick rework

**Status: options offered, not built.** Clips and picks: https://claude.ai/artifact/Hce3GH24pXs915g3gLsXvG. Clips are made by `Tools/Preview/guardmock.sh`.

## Before

- One swing: 0.36 s wind-up, 120 degrees, 80 px, 7 damage, again every 0.72 s. Missing costs him nothing.
- Rally: Rioters within 150 px always run 25% faster, so there's nothing to answer.
- 90 HP, speed 125. The Sergeant is the same Guard, bigger, with 1.5x the HP.

Kept in every option: the look, the HP and the parry. All numbers are first guesses.

## Swings (one)

| Id | Name | What | Numbers | How you beat it | Sergeant |
|---|---|---|---|---|---|
| `drill` | One, two, down | forehand, backhand, then an overhead smash that cracks the floor | 8, 8, then 20 in a narrow wedge | the stick is stuck for 0.9 s | the crack runs on another 80 px |
| `twirl` | Twirl | walks at you spinning the stick, stopping shots from the front, then lunges | 16 down a 138 px lane | go round him, or bait the lunge: winded for 1 s | lunges twice |
| `hook` | Hook and shove | catches you with the stick's handle, drags you in, shoves you off | 4 down a 104 px lane, then 14 and 90 px back | a miss leaves him reeling for 1 s | shoves you 150 px |

## Specials (any)

| Id | Name | What | Numbers | How you beat it | Sergeant |
|---|---|---|---|---|---|
| `throw` | Flying nightstick | the stick thrown out and back; only his fists until then | 10 each way, 260 px; 7 s | parry it: he has to fetch it | throws it in a curve |
| `bat` | Move along | bats the nearest Rioter at you | 12 and a shove, 228 px; 6 s | dodge: the Rioter is dazed for 1 s | bats two |
| `whistle` | Whistle | Rioters near him sprint; replaces the rally | 60% faster for 3 s, 200 px; 12 s | hit him while he blows: it stops and they're dazed | calls in two more Rioters |
| `pair` | Partners | two Guards take either side and swing by turns | 7 a swing | a counter hit on one staggers both | leads three Guards |

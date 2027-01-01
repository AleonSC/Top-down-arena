# Honeybee Staff rework

Status: **built** (Jan 1). The owner picked Dipped in Gold (`gild`), with its bees as the Fire: "i want this but i also want the primary attack to be like the bees in this one specifically. clicking anywhere sends the bees out from that location, but clicking on the honey makes them bounce off of it".

## As built
Rules `Core/HoneybeeStaff.cs`, looks `Game/Views/Models/HoneyBeeMoves.cs` and `Game/HoneybeeLook.cs`, body `SummonerMoves.cs`, sounds `ThrowWeaponSoundBank.cs`. Clips: `Tools/Preview/beeclip.sh 1`. About 75 a second on one enemy without honey (77 before), about half as much again off it.

| What | Numbers |
|---|---|
| A click | 2 bees at the cursor (to 380 px), out after 0.1 s, each stings the nearest enemy in 320 px for 15; 10 out at most |
| Clicked on your honey | they drop into it and bounce off golden (0.24 s); one flying over honey skips off it the same |
| A golden sting | 22.5, thrown up 0.4 s (not heavies or bosses), 14 to the rest in 60 px, a 30 px puddle for 1.5 s |
| Alt | the honey spray, as it was |
| A kill in honey | 2 free bees, as it was; they come out golden |

- Swarm (three stings in a row, +40%) is gone: with two bees a click it would always be on.
- Extra projectiles: +1 bee a click. Bigger Hive: one more harvest bee, puddles and golden splashes 20% wider.

## The owner's ask (Jan 1)
"i like the idea of clicking to summon bees", "and i like the spray honey alt": so every option was clicked, and the honey spray stays as the Alt.

## Before

- Click: a bee hatches at the cursor (to 380 px), waits 0.45 s, stings once for 22; 8 at most. Three stings on one enemy within 0.5 s: +40% (Swarm). About 77 DPS.
- Alt: sprays honey puddles that slow by 40% for 3 s; a kill in honey gives two free bees.

## Mockup: the pick page
<https://claude.ai/artifact/KTU4EaezH5Fd1AUxexAWMh> (db collection `picks`). The mockups' code is gone (git history has it).

All numbers below were first guesses, set to about 80 DPS on one enemy; the free bees for a kill in honey stay in every option.

### Fire

| Id | Name | What | Numbers |
|---|---|---|---|
| `squad` | Stinger Squadron | three clicks: a V of three bees rakes through the cursor; a second V crosses back; then all of them wind into a drill that bores in, drags enemies together and bursts | 24, 24, then 5 x 8 and a 50 burst in 110 px |
| `giant` | The Big Bee | each click's swarm climbs into one giant bee built of bees; the last click it dives stinger first and breaks back into bees that sting whoever's left | 16 a click, dive 60 in 120 px, then 2 x 8 |
| `comb` | Honeycomb | each click raises a wax cell under the cursor, a bee bursting up through whoever's on it; seven cells lock into a comb that erupts | 24 a cell, eruption 90 in 115 px |
| `lift` | Airlift | each click two bees hook an enemy on honey lines; eight haul it up, carry it to your cursor and drop it on the rest, then dive | 8 a bee, drop 70 in 90 px, dives 8; too heavy to lift: they drop a honey ball on it instead |

### Bees and your honey

| Id | Name | What | Numbers |
|---|---|---|---|
| `gild` | Dipped in Gold | bees that fly through a puddle come out gilded: their sting bursts into a honey splash and leaves a new puddle | +50% sting, 14 in 60 px, puddle 1.5 s |
| `wax` | Sealed in Wax | stings on an enemy in honey wall it up in wax, cell by cell; the next sting shatters it and the shards hit the rest | 6 stings in 2 s seal it for 1 s; shatter 60, shards 20; bosses take +25% instead |
| `boil` | Boil Over | click one of your puddles: it swells, throws everyone on it into the air, and twelve bees rise from it and dive on them | uses the puddle up; 50, then 12 x 10 shared |

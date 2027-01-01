# Honeybee Staff rework

**Status: mockups, waiting for the owner's pick** (Jan 1). Nothing is in the game yet. Owner: "i like the idea of clicking to summon bees", "and i like the spray honey alt": so every option is clicked, and the honey spray stays as the Alt.

- Clips: `Tools/Preview/beemock.sh 1 [look ...]` (`ShotBeeMock.cs`, `ShotBeeHoney.cs`).
- Pick page: <https://claude.ai/artifact/KTU4EaezH5Fd1AUxexAWMh> (db collection `picks`).

## Before (today)

- Click: a bee hatches at the cursor (to 380 px), waits 0.45 s, stings once for 22; 8 at most. Three stings on one enemy within 0.5 s: +40% (Swarm). About 77 DPS.
- Alt: sprays honey puddles that slow by 40% for 3 s; a kill in honey gives two free bees.

All numbers below are first guesses, set to about 80 DPS on one enemy; the free bees for a kill in honey stay in every option.

## Fire (pick one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `squad` | Stinger Squadron | three clicks: a V of three bees rakes through the cursor; a second V crosses back; then all of them wind into a drill that bores in, drags enemies together and bursts | 24, 24, then 5 x 8 and a 50 burst in 110 px |
| `giant` | The Big Bee | each click's swarm climbs into one giant bee built of bees; the last click it dives stinger first and breaks back into bees that sting whoever's left | 16 a click, dive 60 in 120 px, then 2 x 8 |
| `comb` | Honeycomb | each click raises a wax cell under the cursor, a bee bursting up through whoever's on it; seven cells lock into a comb that erupts | 24 a cell, eruption 90 in 115 px |
| `lift` | Airlift | each click two bees hook an enemy on honey lines; eight haul it up, carry it to your cursor and drop it on the rest, then dive | 8 a bee, drop 70 in 90 px, dives 8; too heavy to lift: they drop a honey ball on it instead |

## Bees and your honey (pick any)

| Id | Name | What | Numbers |
|---|---|---|---|
| `gild` | Dipped in Gold | bees that fly through a puddle come out gilded: their sting bursts into a honey splash and leaves a new puddle | +50% sting, 14 in 60 px, puddle 1.5 s |
| `wax` | Sealed in Wax | stings on an enemy in honey wall it up in wax, cell by cell; the next sting shatters it and the shards hit the rest | 6 stings in 2 s seal it for 1 s; shatter 60, shards 20; bosses take +25% instead |
| `boil` | Boil Over | click one of your puddles: it swells, throws everyone on it into the air, and twelve bees rise from it and dive on them | uses the puddle up; 50, then 12 x 10 shared |

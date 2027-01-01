# Deployable Cover rework

**Status: built: `rampart`, Rampart.** Rules `Core/DeployableCover.cs`, look `Game/Views/Models/RampartMoves.cs` and `Game/DeployableCoverLook.cs`, suite `cover`; the other options aren't in the game. Pick page: https://claude.ai/artifact/K2sLfjRkWanwytDtnWQ3yv (picks in its `db`, collection `picks`)

The mockups' code is gone (git history has it).

## As built

- One press, no placing: seven plates in a curved row 300 px wide, its middle 92 px ahead along your aim. The fist lands at 0.13 s, the middle plate is up at 0.15 s, the outer ones at 0.3 s.
- Each plate hits whoever is from 84 px behind it to 46 px ahead for 40, once a rise, and throws them to about 78 px past it (0.62 s in the air, stunned). Heavies and bosses only take the damage.
- Press again within 200 px of a row: it marches 84 px on and does it again, twice in all, for nothing, 0.45 s apart at the soonest (a press too soon waits). With no marches left, or too far off: a new row, for a charge.
- Each plate has 120 health of its own (mastered 180; Reinforced Plating +40%), and keeps its wear as it marches. Two rows at most (+1 a Reinforced Plating).
- **Walls:** each plate checks its own spot. One that would come up in a wall, a crate or a pit, off the floor or behind a wall doesn't; on a march those are left behind for good. No room for any: the key does nothing, nothing is spent; a row with nowhere to go stays and keeps its march.
- A plate coming up where another row stands takes that plate's place.
- Shots wear it; enemies pushing against it don't.

## Before

- The Tank Soldier's 4th choice: two charges of 12 s; a "[" of steel plate placed on a 41 px grid, 400 health, up to three standing.
- It stops enemy shots and bodies; your team's shots pass.
- Nothing to do with it once it stands: no second press, no damage, nothing for the team but the wall.

Kept in every option: the steel, its wear and its break, two charges, your team's shots pass. Pressing again is for the cover you're nearest to. Heavies and bosses take the damage but aren't moved. All numbers are first guesses.

## Options (one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `kick` | Breach Kick | pressed again beside it, you boot it: it skids across the room ploughing everyone in front along, slams down and throws them, and stands there as cover | 260 px in 0.6 s; 35 a hit, 60 at the slam; keeps its health left; closest to today's |
| `rampart` | Rampart | fist to the floor: seven plates burst up in a curved row, throwing whoever stands there; each press, the row marches on and bursts up further out | 300 px wide, 90 px ahead; marches twice, 85 px each; 40 a burst; each plate 120 health |
| `nest` | Firing Line | a wide wall with a lit rail: your team's shots from behind it go through and come out as heavy burning bolts that pierce; the more go through, the hotter it gets | twice as wide, 500 health; shots through it +35% damage, pierce 2; one wall at a time |
| `timber` | Timber | three times as tall: they crowd up against it; pressed again, you charge it with your shoulder and it comes down on them | 124 px wide, falls 92 px; 140 under it, thrown out sideways; a wave shoves the rest; the wall is used up |
| `flail` | Mine Flail | the wall is on tracks with a drum of chains in front: it rolls on by itself at walking pace, beating up what it meets, your team walking behind; pressed again (or out of time) it revs up and lunges | rolls 5 s at 62 px/s; 20 a beat, 0.3 s apart; lunge 118 px, 70; then it stands as cover; one at a time |

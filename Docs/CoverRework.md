# Deployable Cover rework

**Status: mockups to pick from** (preview only; nothing is in the game). Pick page: https://claude.ai/artifact/K2sLfjRkWanwytDtnWQ3yv (picks in its `db`, collection `picks`)

Clips: `Tools/Preview/barriermock.sh 1 <id> ...` (`ShotCoverMock.cs`, played by `ShotBarrierMock.cs`; `CROP=1080x608`).

## Today

- The Tank Soldier's 4th choice: two charges of 12 s; a "[" of steel plate placed on a 41 px grid, 400 health, up to three standing.
- It stops enemy shots and bodies; your team's shots pass.
- Nothing to do with it once it stands: no second press, no damage, nothing for the team but the wall.

Kept in every option: the steel, its wear and its break, two charges, your team's shots pass. Placing stays as it is (ghost, turn, click) except Rampart. Pressing again is for the cover you're nearest to. Heavies and bosses take the damage but aren't moved. All numbers are first guesses.

## Options (one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `kick` | Breach Kick | pressed again beside it, you boot it: it skids across the room ploughing everyone in front along, slams down and throws them, and stands there as cover | 260 px in 0.6 s; 35 a hit, 60 at the slam; keeps its health left; closest to today's |
| `rampart` | Rampart | fist to the floor: seven plates burst up in a curved row, throwing whoever stands there; each press, the row marches on and bursts up further out | 300 px wide, 90 px ahead; marches twice, 85 px each; 40 a burst; each plate 120 health |
| `nest` | Firing Line | a wide wall with a lit rail: your team's shots from behind it go through and come out as heavy burning bolts that pierce; the more go through, the hotter it gets | twice as wide, 500 health; shots through it +35% damage, pierce 2; one wall at a time |
| `timber` | Timber | three times as tall: they crowd up against it; pressed again, you charge it with your shoulder and it comes down on them | 124 px wide, falls 92 px; 140 under it, thrown out sideways; a wave shoves the rest; the wall is used up |
| `flail` | Mine Flail | the wall is on tracks with a drum of chains in front: it rolls on by itself at walking pace, beating up what it meets, your team walking behind; pressed again (or out of time) it revs up and lunges | rolls 5 s at 62 px/s; 20 a beat, 0.3 s apart; lunge 118 px, 70; then it stands as cover; one at a time |

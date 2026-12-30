# Thug rework

**Status: mockups, waiting for the owner's pick.** Nothing is in the game. Pick page: https://claude.ai/artifact/NyHk9gAKcSvchaaRFiuNBt (picks in its `db`, collection `picks`)

Clips: `Tools/Preview/thugmock.sh 1 <id> ...` (`ShotThugMock.cs`, extra moves from `Tools/Blender/thug_mock.py`; preview only).

## Today

- 175 health, speed 62. Aims for 1.85 s, then rushes 400 px for 28 damage, every 15 s (`Core/ThugPunch.cs`); between rushes it walks at you.
- Up close it has one punch: 18 damage, 0.6 s wind-up, every 1.4 s.

## Options (one or more: they change different things)

All numbers are first guesses. Kept in every option: its health, and a floor marking before each attack.

| Id | Name | What | Numbers |
|---|---|---|---|
| `throw` | Rioter Toss | grabs the nearest Rioter and throws him at you; he gets up and fights on; hit the Thug while it holds him and it drops him | ring 58 px, 20 damage, about every 5 s; dropped: both dazed 2 s; with no Rioter near it just punches |
| `combo` | Haymakers | left hook, right hook, both fists into the floor, stepping after you each time; then winded | hooks reach 78 px, slam 92 px; winded 1.8 s, +50% damage taken |
| `rush` | Bull Rush | rushes sooner and bowls over its own prisoners; a miss turns and goes again; into a wall its plates break | locks in 0.8 s, 400 px, second after 0.75 s; wall: dazed 2.5 s, +50% damage taken; closest to today's |
| `break` | Breaking Point | slow and armoured until half health; then a roar, the plates burst off and it swings fast strings of three | roar shoves 120 px; hooks 66 px; prisoners near it 40% faster; out of breath after each string |

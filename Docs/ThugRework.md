# Thug rework

**Status: built** (Dec 30): `throw` and `rush`, which the owner picked together, and a ramp they added. `combo` and `break` stay mockups. Pick page: https://claude.ai/artifact/NyHk9gAKcSvchaaRFiuNBt

Rules: `Core/ThugPunch.cs`, `Core/ThugToss.cs`, `Core/BruteEnrage.cs`. Look: `Game/Views/Models/ThugMoves.cs`. Clips: `Tools/Preview/thugclip.sh 1 toss rush` (the game), `Tools/Preview/thugmock.sh 1 <id> ...` (the mockups).

## What it does now

- **Which move:** the punch up close; a throw if a Rioter is near (90-340 px from you, every 5 s at most); else the Bull Rush (90-260 px, every 15 s).
- **Rioter Toss:** drops him after 10% of its health in damage, a counter hit, or any stun. He can't be hurt in its hands; in the air he can.
- **Bull Rush:** a wall, a crate or the arena's edge counts as a wall; a pit's lip is only a miss. Its plates don't come back.
- **Ramp** (owner: "make their tankiness and speed go up by double the current values by the time they die"): speed x1 to x2 and damage taken x1 to x0.5 as its health runs out. That makes its 175 health worth about 260. The Brute and the other heavies keep their +80% speed and no toughness.

## Before

- 175 health, speed 62. Aimed for 1.85 s, then rushed 400 px for 28 damage, every 15 s; between rushes it walked at you.
- Up close it has one punch: 18 damage, 0.6 s wind-up, every 1.4 s (unchanged).

## The options

| Id | Name | What | Numbers |
|---|---|---|---|
| `throw` | Rioter Toss (**built**) | grabs the nearest Rioter and throws him at you; he gets up and fights on; hurt the Thug while it holds him and it drops him | ring 58 px, 20 damage, about every 5 s; dropped: both dazed 2 s |
| `combo` | Haymakers | left hook, right hook, both fists into the floor, stepping after you each time; then winded | hooks reach 78 px, slam 92 px; winded 1.8 s, +50% damage taken |
| `rush` | Bull Rush (**built**) | rushes sooner and bowls over its own prisoners; a miss turns and goes again; into a wall its plates break | locks in 0.8 s, 400 px, second after 0.75 s; wall: dazed 2.5 s, +50% damage taken |
| `break` | Breaking Point | slow and armoured until half health; then a roar, the plates burst off and it swings fast strings of three | roar shoves 120 px; hooks 66 px; prisoners near it 40% faster; out of breath after each string |

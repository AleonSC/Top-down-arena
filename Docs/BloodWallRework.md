# Blood Wall rework

**Status: two mockups, waiting for the owner's pick.** Nothing is in the game yet. Pick page: https://claude.ai/artifact/MJpTT4DqGPTn1X7w7qyhkJ (picks in its `db`, collection `picks`)

Clips: `Tools/Preview/blastmock.sh 1 w-fall w-thorns` (`ShotWallMock.cs`; preview only). Today's: `CASTFREE=1 CASTWALK=1 CASTAIM=0 CASTTO=5 CASTEVERY=2 Tools/Preview/cast.sh today a:BloodWall`.

## Before

- Blood Wall (Tank Hemomancer, 1st ability, 8 s from when it ends): a toggle. A wall is laid behind you as you walk, each stretch stands 6 s; it stops every enemy shot and keeps enemies off. Your team walks and shoots through it.
- 12 damage a second to whoever is against it. It drains 1% of max health a second, doubling every 4 s, down to the blood floor.
- It's a low, thin braid right at your back: enemies just stop at it, and standing still makes no wall.

Kept in both options: the one job (a wall that stops shots and enemies, and hurts who touches it), your team passes, the 8 s cooldown, each stretch stands 6 s. Heavies and bosses are kept off and take the damage, but aren't thrown. All numbers are first guesses.

## Options (one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `fall` | Bloodfall | one press: you claw the floor open in front of you and heave; blood rushes up out of the wound as a tall curved wall. Shots sink in and ring through it, hands come out and throw off whoever gets close; then it all crashes down | 310 px wide, 104 px ahead, up in 0.5 s; costs 10% health once, no drain; a hand: 20 damage, thrown 50 px, once a second an enemy |
| `thorns` | Bramble Run | today's toggle: you run dragging a claw through the floor, and thorns taller than you burst up behind you, veins winding through them. Whoever touches it is run through and thrown back. Press again: you slam it shut and it hardens | laid as you walk; drains a steady 3% health a second in place of the doubling; a thorn: 20 damage, thrown 50 px, once a second an enemy |

Blood Oath and the mastery carry over to either: stands 2 s longer a card; enemies it throws take double and are slowed 40%.

# Blood Wall rework

**Status: built.** The owner picked **Bloodfall** (`fall`): `Core/Abilities/Hemomancer/BloodWall.cs`, `Game/BloodWallLook.cs`, `Game/Views/Models/BloodWallCurtain.cs`. Bramble Run stays a mockup.

Clips: `Tools/Preview/blastmock.sh 1 w-fall w-thorns` (`ShotWallMock.cs`; the mockups). The game's: `CASTFREE=1 CASTFOE=Crawler CASTTO=7.6 CASTEVERY=2 CASTZOOM=2.4 CASTCAM=90 Tools/Preview/cast.sh wall a:BloodWall`.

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

## As built

- **One zone a cast** (`ZoneKind.BloodWall`: where it was cast from and the way you faced). Its shape and times are functions of that (`WallAt`, `WallGap`, `WallStands`), so the rules, every screen and the tests have the same wall. It goes with you until the floor tears (0.24 s).
- **The rise** (0.5 s, the ends 0.2 s later) puts whoever it comes up under on the far side. Nothing stops in it before it's up.
- **The hands:** one goes for whoever is within 9 px of it, has them 0.14 s later, and throws them; then a second's rest for that enemy.
- **It doesn't stand** where there's a wall, a pillar or no floor.
- **The look:** the curtain thins where it hides you or an enemy from the camera. The hand is a Blender model (`Tools/Blender/stones.py`, `BloodWall`), its arm wet blood. Top-down draws it flat.
- **In PvP** another player's wall keeps you off and throws you too.

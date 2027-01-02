# Flame Wall rework

**Status: built.** The owner picked **Firebreak** (`curtain`): `Core/Abilities/Elementalist/FlameWall.cs`, `Game/FlameWallLook.cs`. Fire Serpent stays a mockup.

Pick page: https://claude.ai/artifact/7y3SeZ9QPYu1PdyBaWDkPj. Clips: `Tools/Preview/firemock.sh 2 wall` (the game's), `... 2 serpent` (the mockup, `ShotFireMock.cs`; its model first: `Tools/Blender/flamewall_looks.py`).

## Before

- Flame Wall (Tank Elementalist, 1st ability, 3rd choice, 14 s cooldown): a ring of fire at the cursor, up to 420 px out, 90 px in radius, for 5 s.
- 30 damage a second to whoever stands in it, and a 2 s burn at 40% of that. The fire soaks up 300 damage of enemy shots.
- It's a low ring of small flames that enemies stroll through, the cast barely shows, and it isn't a wall.

Kept in both options: the one job (fire that stops shots and burns whoever comes through), 5 s, the 14 s cooldown, your team passes. All numbers are first guesses.

## Options (one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `curtain` | Firebreak | you drag a palm low across your front and the floor tears open along it; you heave, and a tall curtain of fire roars up, bowed round you. Shots burn up in it and make it flare; whoever crosses comes out burning | 310 px wide, 150 px ahead, 112 px tall, up 0.46 s after the press; stops every shot; crossing it: 45 damage, then 15 a second for 3 s |
| `serpent` | Fire Serpent | you drive a fist into the floor and a serpent of magma bursts up at the cursor, coils round the spot and roars. Its body stops shots, and it strikes at whoever comes near; then it dives back into the floor | today's ring, damage and 300 damage of shots; a bite: 40 damage, thrown 60 px, one every 0.75 s |

The mastery and Inferno carry over to either: 40% slow on whoever it burns; 2 s longer and 50% hotter a card.

## As built

- **One zone a cast** (`ZoneKind.FlameWall`: where it was cast from and the way you faced), no aim ghost. Its shape and times are functions of that (`FlameAt`, `FlameGap`, `FlameStands`), so the rules, every screen and the tests have the same wall. It goes with you until the floor tears (0.15 s).
- **Times:** the tear runs its length by 0.35 s; it stands from 0.46 s to 5 s after the press, goes out from its ends in and is gone by 6.1 s.
- **Shots:** every enemy shot that comes in burns up, however many. One fired from inside it gets out, so parking it on a boss doesn't silence the boss.
- **Enemies** walk through: 45 damage on touching it, again after 1.5 s if they're still in it, and a burn of 15 a second for 3 s. With PvP on, other players too.
- **Mastered:** whoever it sets on fire is slowed 40% for 3 s. **Inferno:** 2 s longer and 50% hotter a card.
- **It doesn't stand** where there's a wall, a pillar or no floor.
- **The look** thins where it hides you or an enemy from the camera.
- **Burning ground** (`ZoneKind.BurningGround`, `BurningGround.cs`) is its own zone now: Meteor's embers, the Incendiary and Hellfire used to be Flame Wall zones. Same damage and low ring of fire as before.

# Flame Wall rework

**Status: two mockups, preview only.** The owner hasn't picked yet; the game still has today's ring.

Pick page: https://claude.ai/artifact/7y3SeZ9QPYu1PdyBaWDkPj. Clips: `Tools/Preview/firemock.sh 2 curtain serpent today` (`ShotFireMock.cs`; the serpent's model first: `Tools/Blender/flamewall_looks.py`).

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

# Spirit Chalk rework (design)

Status: **mockup** (Jan 1): waiting for the owner's picks. Nothing is in the game.

## Today
- Fire: hold and drag a line of ink: 26 a second to whatever stands on it, heals 10 a second. One held pose, nothing builds up, nothing lands.
- Close a loop and it traps for 3.5 s. Alt, Ignite: sealed loops burn for 40 a second over 3 s.

## Mockup: the pick page
<https://claude.ai/artifact/7dFtypQw9Dk6Pe23W2dy9k>
Picks are in the page's db, collection `picks`. Clips: `Tools/Preview/chalkmock.sh 1 <id> ...`; `today` and `today-alt` are played by the game,
the rest is acted out. **Numbers are first guesses.**

| Id | Fire (one) | What | First guess |
|---|---|---|---|
| `draw` | Living Drawings | three presses, three drawings that get up off the floor: a crane that flies through them and round to an ally, a fox that bounds from foe to foe, a tiger that pounces | 14 through all, heals 12; 14 a bite, 3 bites; 40 in 110 px, launches. About 46 a second on one |
| `snap` | Snap Line | three presses: a chalk string pulled tight across them and let go, a second across it, a ring round both that goes up | 18, 18, then 44 in 128 px, launches; lines heal 10 a second. About 46 a second |
| `rise` | Rising Line | hold and draw as today; let go and the line comes up off the floor end to end, a closed loop as a column | 26 a second on the line, then 40, or 70 in a loop; launches. About 40 a second, 55 with a loop |

| Id | Alt (any; in place of Ignite) | What | First guess |
|---|---|---|---|
| `whale` | Breach | a circle of floor becomes deep water; a chalk whale leaps out with them on its back and comes down on them; its spray rains healing | 70 in 130 px, launches, heals 12 a second for 3 s; 10 s |
| `door` | Chalk Door | draw a door, step through, kick the far one off its hinges; allies can follow | up to 300 px, 30 and a shove, heals 15; open 4 s; 8 s |
| `dust` | Dust Clap | sweep up all your ink and clap it out as a cloud | 25, and 5 more for each 100 px of ink, 236 px cone, stun 1.2 s, heals 20; 8 s |

- Living Drawings drops loops and trapping; Snap Line and Rising Line keep them (the ring, the loop).
- The card Warding Ink (ink stops bullets) needs a new effect with Living Drawings: the drawings eat the bullets they meet.

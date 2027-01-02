# Transfusion Darts rework

**Status: built.** The owner picked Thirsty Darts (Fire) and Full Draw (Alt) on the [pick page](https://claude.ai/artifact/P8nB89eq1RJ81VyTReA9hk). Clips of the real thing: `Tools/Preview/dartclip.sh`. The mockups' code is gone (git history has it).

## In the game

- Rules: `Core/TransfusionDarts.cs` (the chain, darts in a body, the tear and the dive) and `Core/FullDraw.cs`. Look, body and feel: `Game/Views/Models/DartMoves.cs`. Sounds: `Game/DartSoundBank.cs`. Test suite: `thirstydarts`.
- Numbers as in the tables below; 51 DPS measured on one enemy with nobody hurt (all nine darts dive into it), about 40 when a third go to somebody hurt.
- The darts that hit a hurt ally still give 20 health for 3% of yours, and an enemy hit still gives you back 0.5. Everything drawn is from effects: no message or snapshot changed.
- Full Draw needs an enemy within 300 px. A dodge once the needle is in lets you go early and the rest still comes; a parry drops it.
- Blood Bond is gone: its rules, look and tests were deleted (owner OK).

## Before the rework

- Fire: a dart every 0.2 s, 7 damage (about 37 DPS). In an ally it heals 20 for 3% of your max health; an enemy it hits gives you back 0.5. Every shot is the same flick.
- Alt, Blood Bond (12 s): ties you to an ally. It doesn't attack, and does nothing when you're alone.

Every look below hurts enemies and heals allies, and works alone too. None has stances. The numbers are first guesses.

## Fire (one)

| Look | What | Numbers |
|---|---|---|
| `line` Transfusion Line | a line into an enemy, its other end into an ally; two squeezes pump the blood across, then both lines are torn out and lashed round | 10, 14, 14, then 44 in an arc of 236 px: about 41 DPS; heals 8 a squeeze, 10 on the lash |
| `thirst` Thirsty Darts | empty glass darts stick in and fill with what they drink; torn out, they ring overhead and dive into allies and enemies | 9 darts of 5, 2 more each when torn out, then 4 each for the 6 that dive into enemies: about 40 DPS on one; the 3 that dive into an ally heal 8 each |
| `cross` Cross-Match | a red fan from the right, a gold one from the left, then a leap throws both through each other | 3 × 6, 3 × 6, then 50 in 96 px: about 42 DPS; the gold heals 10, the ring 15 |

## Alt (any; in place of Blood Bond)

| Look | What | Numbers |
|---|---|---|
| `draw` Full Draw | dash in with a syringe as long as you, haul the plunger back to drain the enemy and those round it, kick off, spin it, and ram it all out in a cone | 20, 20 drunk from each, then 55 in a 205 px cone, heals 30, 9 s |
| `bag` Blood Bag | a blood bag over a crowd bites down, lifts them and drinks in three gulps, feeding an ally; your dart pops it and it rains | 3 × 12, then 45 in 104 px, heals 12 a gulp and 15, 10 s |
| `maiden` Iron Maiden | 44 darts rise in a dome round a crowd; you close your fists and they slam in, then you tear them all out | 35, then 40 in 98 px, held 0.8 s, heals 25, 9 s |
| `stream` Bloodstream | a harpoon dart through a row of enemies; you turn to blood, race down its line through them, and tear the line up behind you | 10, 20, then 40 along 280 px, can't be hit on the way, heals 25, 8 s |

Heavies and bosses take the damage but aren't moved, lifted or held.

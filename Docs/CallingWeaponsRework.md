# Calling weapons rework

**Status: built, all nine** (picks made on https://claude.ai/artifact/46rzU2r4c554Sbb8ML63QR).

The nine weapons a Soldier gets from a Calling card (`Docs/Callings.md`): two whole reworks for each, beside today's. A replacing or second-slot weapon gets a Fire and an Alt; a shoulder mount works by itself and has no Alt.

- The moves are acted out, not played by rules: `Tools/Preview/callmock.sh <every> <weapon>-<a|b|today> ...` (`ShotCallMock.cs` the stage, `ShotCallMoves.cs`, `ShotCallTank.cs`, `ShotCallHealer.cs`, `ShotCallDps.cs` the moves).
- Kept in every option: which Soldier gets it, its slot, and its Calling cards (reworded where the rework changes what they act on). Heavies and bosses take the damage but aren't thrown, pinned or dragged.
- All numbers are first guesses; seconds after an Alt are its cooldown.
- One rework's Fire can go with the other's Alt: the page's notes ask for it.

## Picked

| # | Weapon | Rework | Built |
|---|---|---|---|
| 1 | Siege Cannon | `siege-a` Kickback | Yes: `Core/SiegeCannon.cs`, `SiegeMoves.cs` |
| 2 | Slug Breacher | `slug-b` Return to Sender | Yes: `Core/SlugBreacher.cs`, `SlugMoves.cs` |
| 3 | Flak Mount | `flak-b` Catcher's Mitt | Yes: `Core/FlakMount.cs`, `MountMoves.cs`, `MittMoves.cs` |
| 4 | Defib Cannon | `defib-a` Heartbeat | Yes: `Core/DefibCannon.cs`, `BeatMoves.cs` |
| 5 | Nano Sprayer | `nano-a` Locusts | Yes: `Core/NanoSprayer.cs`, `LocustMoves.cs` |
| 6 | Lifeline Tether | `tether-a` Live Wire | Yes: `Core/LifelineTether.cs`, `WireMoves.cs` |
| 7 | Railspike | `spike-a` Nailed Down | Yes: `Core/Railspike.cs`, `NailMoves.cs` (50 quick, so that charging pays) |
| 8 | Rocket Pod | `pod-a` Missile Circus | Yes: `Core/RocketPod.cs`, `CircusMoves.cs` |
| 9 | Shoulder Minigun | `mini-b` Scorpion | Yes: `Core/ShoulderMinigun.cs`, `ScorpionMoves.cs` |

## The options

| Id | Name | What | Numbers |
|---|---|---|---|
| **Siege Cannon** | Today | A shell every 1.25 s, 55 in 84 px. You walk 12% slower. No Alt. | |
| `siege-a` | Kickback | Fire: the shell bursts in the crowd, and its kick swings the barrel right round you, batting away whoever stands close. Alt, Human Cannonball: climb in, fire yourself and land as the shell. | Fire 55, 84 px; bat 20; Alt 90, 110 px; 9 s. Best up close. |
| `siege-b` | Wrecking Ball | Fire: an iron ball rolls the lane like a bowling ball and scatters the pack. Alt, Chain Shot: two balls on a chain wrap the crowd, reel it in and blow it up. | Fire 45 to everyone in line; Alt 70, 90 px; 9 s. Best on a line, and to gather. |
| **Slug Breacher** | Today | A slug every 0.85 s, 38 through 3 enemies, 0.35 s stun. No Alt. | |
| `slug-a` | Door Buster | Fire: the slug rams the first enemy back into the next, and the next, then bursts. Alt, Knock Knock: step in, stick a charge on one; it blows a door of light down the lane. | Fire 38 + 20 burst; Alt 60, sweeps 200 px; 8 s. Best for pushing a crowd back. |
| `slug-b` | Return to Sender | Fire: the slug bounces from enemy to enemy and back to you; bat it with the stock and it goes out again, golden, and explodes. Alt, Both Boots: jump and fire both barrels point blank. | Fire 30 a bounce, batted 55; Alt 8 x 12, shoves; 7 s. Best for timing. |
| **Flak Mount** | Today | Shoots down the nearest enemy bullet within 170 px every 0.6 s. | |
| `flak-a` | Umbrella | Shoots bullets down in bursts that also hurt who's near. Every 12 shot down, it sends up a star shell that rains fire on the crowd that shot at you. | 170 px, one every 0.15 to 0.6 s; Star shell 14 x 12. Best against many bullets. |
| `flak-b` | Catcher's Mitt | Catches bullets instead of shooting them. They pile up in a spinning ball of light, and when it's full it throws them all back, homing. | 170 px, holds 10; Throws back 10 x 14. Best for payback. |
| **Defib Cannon** | Today | A shock every 0.9 s, 26 through 2 enemies, heals allies 10. Every 5th is a full charge that revives. | |
| `defib-a` | Heartbeat | Fire: a heartbeat line runs across the floor and spikes at every body it meets: hurts enemies, heals allies. Alt, CLEAR!: both paddles into the floor; a dome of lightning throws enemies out, and heals or revives allies inside. | Fire 26, heals 10; Alt 50, 150 px, heals 30; 10 s. Best with the team close. |
| `defib-b` | Jumper Cables | Fire: the red clamp bites one enemy, the black one another; current cooks everyone between them, then snaps them together. Alt, Thunderheart: a beating heart of lightning drifts out; each beat shocks enemies and heals allies. | Fire 9 x 6 in the circuit; Alt 4 beats of 22, heal 8; 10 s. Best on a crowd. |
| **Nano Sprayer** | Today | A 170 px mist cone: heals allies about 13 a second, hurts enemies about 18. | |
| `nano-a` | Locusts | Fire: the mist is a swarm of tiny machines that hunt enemies and cling to them. Alt, Statue: raise a fist and they set into crystal; close it and the crystal shatters, its shards flying to an ally as healing and a shield. | Fire 18 a second, 200 px; Alt 1.2 s freeze, 45; heals 25; 9 s. Best for single targets. |
| `nano-b` | Nanoweave | Fire: paints the floor with living hexagons: allies on them heal, enemies burn. Alt, The Hand: the whole carpet lifts off the floor, builds a giant hand, grabs the crowd and slams it. | Carpet 4 s, heals 12 a second, hurts 16; Alt 60 on who it grabs; 11 s. Best for holding ground. |
| **Lifeline Tether** | Today | A beam heals the most hurt ally within 320 px, 6 a second. | |
| `tether-a` | Live Wire | The tether is a real cable. Enemies it's dragged through get shocked. When your ally has full health it turns into a jump rope that trips the crowd. | Heals 6 a second; Wire 10, rope 18 a turn. Best with an ally who moves. |
| `tether-b` | Lifeguard | A drone flies the line from ally to ally and back, healing each. When it closes the loop, the whole triangle flashes and shocks everyone in it. With one ally, the line is a wall. | Heals 6 a second each; Triangle 45; every 6 s. Best with 3 players. |
| **Railspike** | Today | Hold to charge (1.1 s): a spike of 50 to 180 through everything. | |
| `spike-a` | Nailed Down | Fire: every spike stays in the enemy it hits. Alt, Magnet: switch the coils on and every spike rips out and flies home, dragging enemies through each other. | Fire 60 quick, 140 charged; Alt 35 a spike and through; 6 s. Best for setting up. |
| `spike-b` | Night Express | Fire: one charged spike skewers a whole line and pins it where it ends. Alt, Night Express: hammer a golden spike, rails of light roll out, and a ghost train runs down the lane. | Fire 50 to 180, pins 1 s; Alt 120 down the lane; 12 s. Best on a line. |
| **Rocket Pod** | Today | 6 homing rockets every 1.8 s, 14 each, 38 px bursts. No Alt. | |
| `pod-a` | Missile Circus | Fire: six rockets fly in a tight plait, then split at the crowd. Alt, Missile Circus: sweep a laser to mark targets; a dozen rockets climb, loop over and land one on each mark. | Fire 6 x 14; Alt 12 x 16; 10 s. Best on a spread crowd. |
| `pod-b` | Conga Line | Fire: rockets dance nose to tail along a winding path; the last one peels off at each enemy they pass. Alt, Catherine Wheel: throw the whole pod; it hovers, spins and fires out every tube, then bursts. | Fire 6 x 14; Alt 16 x 9, then 50; 10 s. Best thrown into the middle. |
| **Shoulder Minigun** | Today | Spins up and sprays the nearest enemy within 420 px: 4 a round, 11 a second. | |
| `mini-a` | Hot Barrel | Sweeps the crowd, and the barrels glow hotter the longer it fires: hotter bullets go through. White hot, it throws the barrels like a boomerang and fits new ones. | 4 to 7 a round, 11 a second; Barrels 30, every 8 s. Best on crowds. |
| `mini-b` | Scorpion | The gun rides a long arm like a scorpion's tail: it shoots ahead, swings round for who's behind you, and stings whoever gets close, drilling in and flinging them away. | 4 a round, 11 a second, all round; Sting 50, every 5 s. Best when surrounded. |

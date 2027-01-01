# Living Bolt rework

Status: **built** (Jan 1): Ball Lightning, the owner's pick. Rules `Core/LivingBolt.cs`, look `Game/Views/Models/BallLightning.cs`, clips `Tools/Preview/boltclip.sh` (the real game). The
mockups' code is gone (`git log -- Tools/Preview/ShotBoltMock.cs`).

Pick page: <https://claude.ai/artifact/G9spY7eixSTAdVCFtzHwnz>.

## Before

The DPS Elementalist's ultimate on key 1 (`LivingBolt.cs`, look `LivingBoltLook.cs`): 0.5 s channel, then 10 s (mastered 13 s) in which each click dashes up to 260 px in 0.09 s (0.12 s
between dashes), untouchable on the way: 40 and a 0.3 s stun within 30 px of the line, residue at 12/s for 3 s (mastered 5 s), and 60 within 130 px when it runs out. 80 s cooldown.

- Every dash is the same thin line, and the body stands still between them in its usual stance.
- The ending is one gold ring: the weakest moment of the ult is its last.
- The Fireballs keep circling you, though your weapon is put away while it lasts.

## Options (one)

Kept in every one: the 0.5 s channel, 10 s, a click sends you to the cursor, untouchable on the way, 80 s. Each ends in a real finisher, and the Fireballs are gone while it lasts.

| Look | What | First guess |
|---|---|---|
| `raiju` Raiju | The sky hits you and you are a horned, three-tailed thunder beast. Each click is a pounce that ends in claw cuts; at the end it leaps up and comes down as one huge bolt | Pounce 55 in 70 px, 0.3 s stun, one every 0.4 s; end 150 in 140 px |
| `skyfall` Thunderhead | You ride the bolt up into a thundercloud. Each click drops you on the cursor as a thunderbolt, bigger every time; at the end six bolts walk in and the cloud comes down | Strike 60 in 76 px, +10 and +10 px each (5 times), one every 0.4 s; end 200 in 158 px |
| `circuit` Closed Circuit | Each dash leaves a live wire. Cross your own wire and the loop closes, fills with lightning, and you haul it shut: everyone inside is dragged to one spot, where it bursts | Dash 40; wire 20/s for 4 s; loop 120 in 150 px |
| `doubles` Lightning Doubles | Each dash leaves a lightning double, mid-blow, shocking whoever is near. Then you call them: all rush through the middle at once and meet in one blast | Dash 40; double 15/s in 90 px, up to 5; rush 20 a double, then 120 in 150 px |
| `ball` Ball Lightning | You curl up into ball lightning that ricochets between the enemies near your cursor, growing with each hit; it rises, sucks them in, slams down and breaks into seven small balls | Hit 30, a new target every 0.14 s; end 100, +5 a hit (to 200) in 148 px; small balls 25 each |

Heavies and bosses take the damage but aren't dragged, lifted or thrown.

## As built

- **Fire held** ricochets; a click with nobody at the cursor zips to it, as the old dash did.
- **One enemy alone:** off the floor beside it and back, a hit every 0.2 s: 150 damage a second before the slam.
- **The end** is the last 0.6 s of the 10. The ultimate's key again brings it on early.
- **Mastered:** 13 s, and twelve small balls instead of seven.
- **Gone:** the static residue (`ZoneKind.StaticResidue`) and the 60-damage discharge.
- The camera follows the ball at its own, slower pace, so ricocheting doesn't shake the screen.

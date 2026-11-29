# Blood Brawler: the Puppet Fists

**Status: built (protocol 573).** Code `Assets/Scripts/Core/BloodBrawler.cs`, look `Assets/Scripts/Game/BloodBrawlerLook.cs`
(preview `BONESPEAR=<s> BSAIM=-12 ZOOM=2.2 Tools/Preview/shot.sh x hud`), tests `Tools/SimTest/run.sh 1 30 bloodbrawler`.
Mockup `Docs/Mockups/puppet-fists.html`. Second rework of the DPS Hemomancer's third weapon (it was the Bone Spear, then the
Marionette string of Pulse, Reel, Heart Lift and Marrow Burst with Sympathy; the owner found that one weird to play).

## Owner's decisions

- A mid-range "puppet" weapon: two phantom blood fists on strings from your hand perform a melee combo.
- Fire string, in this order: **Left Jab > Right Cross > Uppercut > Double Rise > Flurry > Grab & Reel > Heart Rip**
  (picked from the mockup's 18 moves).
- Alt is **Grip & Pound**, on a plain Alt press: pull the enemies in close, stun them, click to punch them in each side
  until the stun wears off, then push them away.
- The defensive guard stance (a 10-move Alt string) was dropped. Its picks, kept for later: Brace > Cross Guard > Orbit
  Ward > Clot Shell > Blood Tithe > Bulwark Wall > Parry Slap > Counter Jab > Palm Push > Riposte Slam.

## Fire: the string

- Fire needs an enemy within 60 px of the cursor and in reach (320 px). It is marked, and the string sticks to it while
  it's in reach, wherever the cursor drifts; a press with the cursor on another enemy starts over on that one.
- A press within 0.9 s of a move ending lands the next move; after the Heart Rip, or a wait, it starts over at the Left
  Jab. If the marked enemy dies, the string carries on to the next enemy you press on.
- 1% of your max health a move; hits heal the usual Hemomancer share. Holding Fire runs the whole string.

| Step | Move | Damage | Time | Effect |
|---|---|---|---|---|
| 1 | Left Jab | 15 | 0.22 s | A quick left poke |
| 2 | Right Cross | 20 | 0.28 s | Shoves it 24 px |
| 3 | Uppercut | 25 | 0.36 s | Airborne and stunned 0.6 s; hits on it airborne +25% |
| 4 | Double Rise | 2 × 15 | 0.42 s | An uppercut per fist: juggled 0.8 s |
| 5 | Flurry | 6 × 6 | 0.5 s | Every other jab adds a bleed stack |
| 6 | Grab & Reel | 18 | 0.44 s | The fists drag it 80 px toward you (never into you) |
| 7 | Heart Rip | 2 × 25 | 0.6 s | Bleeds; the second hit heals you 2% of your max health |

A full string is 194 damage (more with the airborne bonus) in 2.82 s. Each extra projectile lands every move on one
more enemy near the mark at 50%.

## Alt: Grip & Pound

- Press Alt (4% of your max health, 10 s cooldown): the fists grab the enemy near the cursor and up to 2 more within
  90 px of it, yank them about 70 px in front of you (the others one on each side) and stun them 2.5 s. Heavies and
  bosses are stunned and punched but not moved.
- While they're held, each Fire press punches, left and right in turn: 8 to the held enemy and to the gripped one on
  that side, a bleed stack every 4th punch. Clicking punches up to about 12 a second; holding Fire, 4.
- When the stun runs out the fists wind back and shove them all 220 px away for 20 + 3 a punch landed (a full grip of
  25 punches: 95 each).
- Puppeteer (Rare card, 2 stacks): the stun lasts 0.5 s longer and the fists grip 1 more enemy.

## Look

- The fists hover by you, fly out to hover by the mark while the string is going, and play each move's keyframes (taken
  from the mockup) relative to it, blending out of wherever they were, so moves flow into each other. They streak when
  they move fast and rise off their shadows for the uppercuts.
- Strings sag when slack and pull taut at range, with beads of blood running to the fists.
- Every hit: a white flash, sparks and blood thrown out the far side; your own hits shake the screen a little and the
  big ones (uppercuts, Heart Rip, the shove) hold the picture for a moment.
- The grip: the fists hold the enemy by its sides and punch in from each side, a teal ring empties as the stun runs
  out, a bead appears for each punch, threads tie the others to it; then the shove's shock ring.

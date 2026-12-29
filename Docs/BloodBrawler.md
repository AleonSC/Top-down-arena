# Blood Brawler: the Puppet Fists

**Status: built (protocol 573); a rework is proposed at the end (mockups only).** Code `Assets/Scripts/Core/BloodBrawler.cs`, look `Assets/Scripts/Game/BloodBrawlerLook.cs`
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

## Rework (proposal, nothing built)

Mockups for the owner to pick from; the game is unchanged. `Tools/Preview/brawlermock.sh <show> ...` renders each as a video from the
real draw code (`Tools/Preview/ShotBrawlerMock.cs`; the new hands and the boxer are `Tools/Blender/weapon_brawler_looks.py`). The numbers
are first guesses, to tune when one is built.

**What's wrong today:** the fists are one clenched model that never opens, turns or winds up; the Uppercut looks like a jab; every
hit is the same pink bloom over the action; the strings are hairlines; Grip & Pound is 2.5 s of two fists shaking in place. And a bug:
the shove knocks its victims away at once, but the fists only reach them 0.23 s later (`BfPushFx` × 0.42), so they fly off untouched.

**The string's animations** (same moves, damage and timing):

| Show | Look |
|---|---|
| `heavy` | **Heavy Fists**: hands that open, claw, twist and swell on impact. The Cross corkscrews from behind your shoulder, the Uppercut ploughs the floor and rises past its victim, the Flurry leaves a storm of ghost fists, Grab & Reel clamps two claws on, Heart Rip digs out a beating heart and crushes it. Twisted vein cords that pulse with each punch |
| `boxer` | **Blood Boxer**: the same hands on a horned phantom that fights for you: he lunges, twists and leans with each punch, your cords in his back |

**The Alt** (one replaces, or stays as, Grip & Pound; 4% health and 10 s cooldown unless said):

| Show | Alt | Proposed numbers |
|---|---|---|
| `grip` | **Grip & Pound, redone**: claws scoop them into one bunch hung in a noose, wide hooks from each side, then both hands lock and swing them away; they leave when hit | As today: up to 3, stunned 2.5 s, 8 a punch, 20 + 3 a punch landed, 220 px |
| `flail` | **Puppet Flail**: grab one, swing it twice round you, slam it where you aim | 30 to each it hits (about 110 px round you), 90 and an 80 px crater; a heavy or boss is hit twice where it stands |
| `barrage` | **Crimson Barrage**: hold; eight fists hammer a cone, let go for one giant straight | 25 hits a second at 6, 2% health a second, up to 2 s; the straight 45 and 130 px; cooldown 8 s |
| `falling` | **Falling Fist**: both hands fuse over the cursor into one huge fist and drop | 95 px, lands after 0.95 s, 85, thrown up; cooldown 9 s |
| `clap` | **Blood Clap**: two giant palms sweep the crowd together and crush it | 125 × 200 px, lands after 0.66 s, 55, stunned 1 s and left bunched up for the string |

Whichever is picked, the shove's timing gets fixed. Heavies and bosses take the hits but aren't moved.

# Blood Brawler: the Puppet Fists

**Status: built (protocol 643).** Rules `Assets/Scripts/Core/Weapons/Hemomancer/BloodBrawler.cs` (the string) and `BloodBrawlerPuppet.cs` (the Alt); look
`Assets/Scripts/Game/BloodBoxer3D.cs` (preview `NJKIT=Hemomancer Tools/Preview/ninja.sh 1,0,240 bb=fire:BloodBrawler`) and `BloodBrawlerLook.cs` (from
above); tests `Tools/SimTest/run.sh 1 30 bloodbrawler`.
Mockup `Docs/Mockups/puppet-fists.html`. Second rework of the DPS Hemomancer's third weapon (it was the Bone Spear, then the
Marionette string of Pulse, Reel, Heart Lift and Marrow Burst with Sympathy; the owner found that one weird to play).

## Owner's decisions

- A mid-range "puppet" weapon: two phantom blood fists on strings from your hand perform a melee combo.
- Fire string, in this order: **Left Jab > Right Cross > Uppercut > Double Rise > Flurry > Grab & Reel > Heart Rip**
  (picked from the mockup's 18 moves).
- December 2026 rework, picked from clips: the string is thrown by a **Blood Boxer** (same moves, damage and timing), and the Alt is the
  **Puppet Flail**, in place of Grip & Pound (pull in, stun, punch, shove), whose code is deleted.
- Puppeteer (Rare card, 2 stacks): one more round before the slam.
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

## Alt: Puppet Flail

- Press Alt (4% of your max health, 10 s cooldown): the claws grab the enemy near the cursor (320 px), yank it in and swing it twice round
  you, 112 px out. It's harmless and airborne meanwhile. You can walk and aim, not fire.
- Each enemy in its way is hit once a round: 30, and 12 to the puppet. The first round knocks them along, so the next can hit them again; the last
  throws them up and out.
- Then it goes over your head and down where you aim, 60 to 200 px away (short of a wall): 90 to it and to everything within 80 px of there;
  it's stunned 1 s, the others thrown up. From the press to the slam: 1.62 s, +0.49 s a round of Puppeteer.
- If it dies on the way, the fists finish the swing and the slam without it.
- Heavies, bosses and what never moves aren't lifted: both fists hammer them where they stand, 45 at 0.42 s, then 90 and the crater at 0.86 s.
- A stun, going down or putting the weapon away drops it.

## Look (the 3D view)

- While the string is going a horned phantom of blood stands before your target, your twisted vein cords in his back, a beat of blood running down
  the cord with each punch. He turns, leans and lunges after his leading hand; about a second after the last move he sinks away and the
  two hands hover by you.
- The hands open, claw and swell on impact: the Cross corkscrews from behind the shoulder, the Uppercut ploughs the floor, the Flurry leaves
  ghost fists, Grab & Reel clamps two claws on, the Heart Rip digs out a beating heart and crushes it.
- Every hit: hoops across the way it went and the blood out of the far side; your own shake the screen, the big ones hold the picture.
- The flail: claws and cords only, a crescent behind the puppet, a ring where it will land (only on your own screen), a cracked crater.
- Your own body throws each punch too, spins with the puppet and heaves it over its head.

## Not picked

Kept as ideas for later. The mockups' code is gone (git history has it).

| Show | What |
|---|---|
| `heavy` | **Heavy Fists**: the same hands without the boxer |
| `grip` | **Grip & Pound, redone**: claws scoop up to 3 into a noose, wide hooks from each side, then both hands swing them away |
| `barrage` | **Crimson Barrage**: hold; eight fists hammer a cone, let go for one giant straight |
| `falling` | **Falling Fist**: both hands fuse over the cursor into one huge fist and drop |
| `clap` | **Blood Clap**: two giant palms sweep the crowd together and crush it |

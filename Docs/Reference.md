# Reference tables

Status: **generated**, always current. Made from `Defs`, `Upgrades` and `Classes` by `Tools/SimTest/run.sh 1 1 refdocwrite`; don't edit by hand (the `refdoc` test fails when it is stale).
Numbers are before upgrades. Player-facing prose is in [README.md](../README.md).

## Roles

| Role | Health | Speed | Fire interval | Ability | Cooldown |
|---|---|---|---|---|---|
| Tank | 170 | 185 | 0.45 s | Barrier | 12 s |
| Healer | 140 | 215 | 0.25 s | Mend Pulse | 10 s |
| DPS | 110 | 240 | 0.1 s | Dash | 3.5 s |
| Wildcard | 125 | 225 | 0.1 s | Any DPS ability | 3.5 s |

## Classes

| Class | Health | Speed | About |
|---|---|---|---|
| Soldier | x1 | x1 | Guns and gear. Straightforward firearms with an Alt trick each (a point-blank shell, a proximity mine, a grenade volley) and field kit for abilities. Field Training: every level-up offer shows 1 more card, and each wave gives a free reroll (up to 3 held). Full health and normal speed: the steady pick. |
| Elementalist | x0.85 | x1 | Spells of fire, frost, lightning, water, wind, earth and light. Elements combine: soaked enemies conduct lightning, earth cracks enemies so they take more damage (and frozen ones shatter), light dazzles them so their shots go wide. Big area damage, at 85% health. |
| Summoner | x0.9 | x1 | Fights through minions. Your weapon brings its own creatures (wolves, wisps, imps, bees) that hunt, bite and soak hits, and they stay with you between waves. Point them at what matters. 90% health. |
| Knight | x1.05 | x1 | Melee. Holding fire swings instead of shooting, hitting every enemy in the arc and cutting small bullets out of the air in front of you (big orbs, mines and red aimed shots still get through). Armoured for the thick of it: 105% health plus Chainmail, a 15-point shield that takes half of every hit and refills 3 s after the last one (on a Tank it adds to Ironhide). A bigger parry shield: 30% wider and reaching further out. |
| Ninja | x0.85 | x1.12 | Thrown blades and quick melee with tricks and misdirection: stars that come back, stances, smoke and shadow clones. Fast (+12% move speed), with a quicker Dodge (30% shorter cooldown) and a faster, longer sprint (+70% for 3.1 s), but lightly protected (85% health): hit, slip away, hit again. |
| Hemomancer | x1 | x1 | Blood magic: health is your resource. Every 1st ability costs a share of your health (never below 20%: what you can't pay lengthens the cooldown), your kills drop health orbs only you can drink, you deal 15% more damage and hit harder still the lower your health (up to +40% more), and you never take wounds. Shorter cooldowns make up for it. Full health and normal speed: live on the edge. |
| Engineer | x1 | x0.95 | A builder who works in vectors: robots, walls, pylons and breaches drawn in cyan ink. Draftsman: +25% vectors. One robot weapon, ability and ultimate per role for now (the DPS also has the Bumble Remote). Full health, a little slower (95%). |
| Arcanist | x0.9 | x1 | A mage of telekinesis, runes and enchantments: shards and blades that fly at your will, enemies lifted and thrown, sigils on the floor. Kinetic Field: enemy shots slow down near you. One weapon, ability and ultimate per role for now. 90% health. |

## Weapons

### Soldier

| Weapon | Role | Interval | Damage | Speed x life | Reach | Sim DPS | What it does |
|---|---|---|---|---|---|---|---|
| Scattergun | Tank | 0.45 s | 4.5 | 520 x 0.5 s | - | 111 | Primary Fire: Slamfire. Hold it: each blast comes sooner than the last, and the sixth throws them back. Brutal up close.  Alternative Fire: Skeet. Toss up a shock grenade and shoot it over their heads: lightning stuns everyone under it. |
| Siege Cannon | Tank | 1.25 s | 55 | 480 x 1.1 s | - | 0 | Primary Fire: Kickback. A huge shell that bursts and knocks enemies back, and its kick swings the barrel round you, batting away whoever is close. You move 12% slower carrying it.  Alternative Fire: Human Cannonball. Climb into the cannon and fire yourself at the cursor: you land as the shell. |
| Slug Breacher | Tank | 0.85 s | 30 | 900 x 0.55 s | - | 0 | Primary Fire: Return to Sender. One heavy slug bounces from enemy to enemy, stunning them, and comes back to you. Press Fire as it reaches you to bat it out again, golden: it bursts on what it hits.  Alternative Fire: Both Boots. Jump at the cursor and fire both barrels point blank; the kick throws you back. |
| Flak Cannon | Tank | 0.8 s | 26 | 508 x 0.13 s | - | 96 | Primary Fire: Skip Shot. The shell skims the floor and bursts at every skip, destroying enemy bullets.  Alternative Fire: Fire for Effect. Stand the gun up and drop three shells down it: they land at your cursor a second later. |
| Riot Repeater | Tank | 0.6 s | 36 | 640 x 0.75 s | - | 61 | Primary Fire: Rubber balls that bounce to two more enemies. Whoever they hit shoots slower.  Alternative Fire: Load a beanbag that sends an enemy flying into the others. |
| Grenade Launcher | Tank | 0.5 s | 40 | 900 x 0.42 s | - | 59 | Primary Fire: Skip a grenade along the floor. It goes off at every touch; the last one throws them up.  Alternative Fire: Danger Close. Fire six straight up; they land on your cursor. |
| Air Cannon | Healer | 0.7 s | 9 | - | 240 | 18 | Primary Fire: Tap to blast enemies away in a cone and knock health orbs loose. Hold to charge a harder blast, let go to fire.  Alternative Fire: Hold to pull enemies in. |
| Defib Cannon | Healer | 0.9 s | 26 | 900 x 0.6 s | - | 0 | Primary Fire: Heartbeat. A beat runs through everyone in line: it hurts and stuns enemies and heals allies. Every 5th is a full charge: twice as hard, and it stands up a downed ally it reaches.  Alternative Fire: CLEAR! Both paddles into the floor: a dome of lightning throws enemies out, heals everyone in it and stands up the downed. |
| Nano Sprayer | Healer | 0.12 s | 2.2 | - | 200 | 0 | Primary Fire: Locusts. A swarm of tiny machines that heals allies and hunts enemies: it clings to them and keeps biting after you turn away.  Alternative Fire: Statue. Raise a fist and the swarm sets into crystal round everyone it's on; close it and the crystal shatters, its shards flying to allies as healing and a shield. |
| Revolver | Healer | 0.5 s | 50 | 700 x 1.1 s | - | 100 | Primary Fire: Click to fire a hard, aimed shot, click again to pull the hammer back: it shoots as fast as you click. Hold to load Fan the Hammer one round at a time (up to 6), let go to fan them all in a cone (harder on stunned enemies).  Alternative Fire: Pistol Whip: swing the gun across the arc in front of you, stunning everything it hits for 1 s and cutting small shots (2 s cooldown). |
| Mender's Bow | Healer | 0.9 s | 0 | - | - | 35 | Primary Fire: Hold to draw, release to fire a piercing arrow that heals allies it passes.  Alternative Fire: Loose five small arrows in a fan that heal allies they pass. |
| Burst SMG | Healer | 0.11 s | 8 | 760 x 0.8 s | - | 77 | Primary Fire: Hold for three bursts. The third sews one enemy up into the air and pops a health orb out.  Alternative Fire: Grab an enemy, empty the magazine into it and boot it into the rest, for three orbs. |
| Railspike | Dps | 0.6 s | 140 | 1800 x 0.8 s | - | 0 | Primary Fire: Nailed Down. Hold to charge a steel spike that stays in the enemy it hits; a full charge pins them where they stand.  Alternative Fire: Magnet. Every spike tears out and flies back to you, dragging enemies through each other, then they all go out again in a fan. |
| Rocket Pod | Dps | 1.8 s | 25 | 440 x 1.5 s | - | 0 | Primary Fire: Plait. The salvo flies out wound together, then comes undone at the crowd, each rocket after an enemy of its own.  Alternative Fire: Missile Circus. Sweep a laser over the enemies near the cursor; a dozen rockets climb, loop over and come down on their marks. |
| Twin Rifle | Dps | 0.07 s | 10 | 820 x 0.7 s | - | 122 | Primary Fire: Hold to punch out bursts, right rifle, left rifle. After eight, both empty together and reload.  Alternative Fire: Blast the floor and flip backward, still firing. Every 60 hits load one, two at most. |
| Railgun | Dps | 0.7 s | 120 | 1600 x 0.7 s | - | 116 | Primary Fire: Hold to charge a beam that ricochets once off a wall.  Alternative Fire: Dump the gun's heat as a cone of fire. |
| Twin Pistols | Dps | 0.12 s | 14 | 780 x 0.8 s | - | 122 | Primary Fire: Juggler. One gun shoots while the other spins in the air, shooting whoever is close.  Alternative Fire: Downpour. Leap over them, both guns straight down. |
| Double Barrel | Dps | 0.32 s | 10 | 900 x 0.5 s | - | 126 | Primary Fire: A two-shell shotgun, strongest up close. Press again right as it snaps shut to load two shells that burn.  Alternative Fire: Fire both barrels at once. Everyone in front is thrown back and you slide away. |
| Twin Rifle Auto (variant) | Dps | 0.13 s | 7 | 820 x 0.5 s | - | 105 | Primary Fire: Two rifles that aim and fire on their own at the nearest enemies.  Alternative Fire: Lock both onto the enemy nearest your cursor. |
| Out of Ammo (variant) | Dps | 0.5 s | 12 | - | 80 | 50 | Primary Fire: Cut, pin an enemy between your empty rifles, carve it and kick it into the rest. Each rifle swats bullets by itself.  Alternative Fire: Spin through them, swatting every bullet, and throw them out. |

### Elementalist

| Weapon | Role | Interval | Damage | Speed x life | Reach | Sim DPS | What it does |
|---|---|---|---|---|---|---|---|
| Flamethrower | Tank | 0.06 s | 3 | 480 x 0.4 s | 240 | 104 | Primary Fire: Hold for a stream of fire that reaches your cursor and burns everything it touches; drag it all the way round you. Tap to send a burst of fire.  Alternative Fire: The stream breaks off into a fireball you drag round with your cursor while you hold Fire; let go and it bursts. |
| Frost Lance | Tank | 0.4 s | 18 | - | 178 | 48 | Primary Fire: A four-step lance combo that chills and freezes enemies and plants ice crystals; the last step bursts every crystal, shattering what's frozen.  Alternative Fire: Winterfall: hurl the lance to your cursor, where it freezes everything around it; press again to shatter them and call it back (10 s cooldown). |
| Storm Hammer | Tank | 0.74 s | 46 | 460 x 1.1 s | - | 58 | Primary Fire: A chain of four throws, and the hammer always comes back: Hurl smashes one enemy and arcs lightning to its neighbours, Crescent cuts out and back, Ricochet bounces between enemies, and Skyfall drops out of the clouds at your cursor, stunning.  Alternative Fire: Charged Slam: three bolts charge the hammer, then a shockwave stuns everyone round you and a bolt falls on each of them (9 s cooldown). |
| Wind Clash | Tank | 0.34 s | 18 | - | 150 | 50 | Primary Fire: Hold for a chain of four by stance. Gust strikes whoever is within arm's reach, throws them up, then back. Whirl pulls in and spins the crowd round you, then flattens it.  Alternative Fire: Change stance with a move. Tailwind dashes through enemies and leaves them round you, Thunderclap claps them into a stunned knot in front of you (4 s each). |
| Radiant Orb | Healer | 0.55 s | 14 | - | 520 | 46 | Primary Fire: A ball of light played in three hits: a serve and a backhand, each off two enemies and back through a hurt ally, then a leaping spike that bursts at your cursor and heals allies there.  Alternative Fire: Supernova: the ball hangs at your cursor, drags enemies within 130 px in and goes off for 70 damage, healing allies there for 25 (8 s cooldown). |
| Chain Light | Healer | 0.2 s | 10 | - | - | 50 | Primary Fire: Live Chain: hold to lock a chain of light on an enemy; it grows link by link, up to 5, through enemies and hurt allies, burning harder the longer it is and healing allies on it. Let go and each link goes off.  Alternative Fire: Chain Wheel: swing the chain round you three times, breaking shots, shoving enemies out and healing allies inside, then crack it down (9 s cooldown). |
| Nimbus | Healer | 0.6 s | 16 | - | 380 | 33 | Primary Fire: A storm cloud over your cursor: click to call lightning, and its rain heals allies and soaks enemies.  Alternative Fire: The cloud becomes a hurricane that drags enemies in and heals allies. |
| Static Shock | Healer | 0.1 s | 24 | - | 200 | 23 | Primary Fire: Hold for a short cone of static that wires enemies into one circuit and shocks them, harder the longer they stay. Teammates it touches get Overcharge: faster movement and shots for 10 s.  Alternative Fire: Arc Cannon: a giant ball of lightning rolls through everyone to your cursor and bursts into a stunning shock. |
| Fireball | Dps | 0.2 s | 13 | 560 x 0.85 s | - | 93 | Primary Fire: Tap to spam small fireballs; hold to grow a big, slow one that rolls through enemies, sets them burning and bursts at the end.  Alternative Fire: Hold to aim a throw with your cursor, farther the longer you hold; let go to lob a fireball that bursts there and sets everything burning. |
| Arc Lightning | Dps | 0.25 s | 22 | - | - | 75 | Primary Fire: Hold to tag up to 10 enemies, let go to chain lightning through them and stun.  Alternative Fire: Three forked bolts at the enemies nearest your cursor. |
| Ice Shards | Dps | 0.3 s | 10.5 | 520 x 1 s | - | 105 | Primary Fire: Ice shards orbit you, then launch homing at nearby enemies.  Alternative Fire: Hold to spin the shards very fast round you, cutting and chilling every enemy they touch. |
| Stonespear | Dps | 0.18 s | 34 | 900 x 0.6 s | - | 102 | Primary Fire: Slam the ground, then throw the earth spears that rise from it, one per click.  Alternative Fire: Hurl every spear at once. |
| Water Gun (variant) | Tank | 0.07 s | 5 | 640 x 0.55 s | 370 | 71 | Primary Fire: Hold for a long jet of water to your cursor that tapers into a splash: wet enemies are slowed. Tap to send a wave that splashes.  Alternative Fire: The jet breaks off into a water orb you drag round while you hold Fire; let go and it splashes. |
| Gale Gun (variant) | Tank | 0.06 s | 2.5 | 560 x 0.4 s | 260 | 91 | Primary Fire: Hold for a wide fan of cutting wind to your cursor: it slices enemies (they bleed) and slows them. Tap to send a wide gust.  Alternative Fire: The wind breaks off into a whirlwind you drag round while you hold Fire: it pulls enemies in, and throws them out when you let go. |
| Waterball (variant) | Dps | 0.2 s | 13 | 540 x 0.85 s | - | 101 | Primary Fire: Tap to spam small water balls; hold to grow a big one that soaks everything it rolls through (wet enemies are slowed) and splashes at the end.  Alternative Fire: Hold to aim a throw with your cursor, farther the longer you hold; let go to lob a water ball that bursts there, shoving everything out and soaking it. |
| Earthball (variant) | Dps | 0.2 s | 15 | 480 x 0.85 s | - | 112 | Primary Fire: Tap to spam small rocks; hold to grow a heavy one. It stuns the first enemy it hits, longer the bigger it is, then shatters into rubble.  Alternative Fire: Hold to aim a throw with your cursor, farther the longer you hold; let go to lob a rock that bursts there and stuns everything it hits. |

### Summoner

| Weapon | Role | Interval | Damage | Speed x life | Reach | Sim DPS | What it does |
|---|---|---|---|---|---|---|---|
| Golem Staff | Tank | 0.5 s | 40 | - | - | 83 | Primary Fire: Hold to heave a boulder that crushes where it lands; a stone Golem fights beside you.  Alternative Fire: Rally, your Golem leaps to your cursor and slams, taunting enemies round it. |
| Bone Guard | Tank | 0.32 s | 12 | - | 60 | 97 | Primary Fire: A femur club: sweep, backhand, then a crushing shove. Hits mark enemies for your skeletons; every 6 hits raise a Skeleton Guard (up to 3).  Alternative Fire: Fuse your skeletons into a Bone Colossus, or feed it new ones. |
| Bear Totem | Tank | 0.45 s | 11 | - | 85 | 101 | Primary Fire: two heavy swats, then a Maul: you and your Bear slam down together and pop enemies into the air. Every hit bleeds. The Bear mauls nearby enemies.  Alternative Fire: Bear Rush, a charge on all fours beside your Bear that drives enemies along, then throws them up. |
| Wyvern Staff | Tank | 0.1 s | 78 | - | - | 32 | Primary Fire: A Wyvern slows and shoves enemies under it; hold to make it breathe fire.  Alternative Fire: Wyrm Slam: a stunning dive. |
| Sprite Staff | Healer | 0.5 s | 7 | 540 x 1.25 s | - | 14 | Primary Fire: A sprite flutters to an enemy like a butterfly, seeds it and hops on; sprites heal whoever is hurt.  Alternative Fire: Bloom, every seeded enemy pops at once, each freeing a healing sprite. |
| Treant Rod | Healer | 0.55 s | 15 | - | 250 | 44 | Primary Fire: A chain of three: a root lash, a wide sweep, then your Treant's fist comes up at your cursor. Your Treant blocks bullets and heals along its root.  Alternative Fire: Uproot, your Treant tears loose and fights on foot. Again: it leaps to your cursor and plants itself, rooting enemies and healing allies. |
| Spirit Chalk | Healer | 0.56 s | 14 | - | 450 | 44 | Primary Fire: Three drawings that get up off the floor. A crane flies through your enemies and round to heal whoever is most hurt, a fox bounds from enemy to enemy, then a tiger pounces on your cursor and throws them up.  Alternative Fire: Whale Breach, the floor at your cursor turns to water and a whale leaps out under your enemies, then lands on them. Its spray falls as healing rain. |
| Hive Censer | Healer | 0.1 s | 18 | - | 420 | 83 | Primary Fire: Hold to pour insects from your cursor. They gather into swarms that wrap enemies (damage and slow) and shell allies in chitin, a barrier that wears off and is topped up near a swarm.  Alternative Fire: Hive Call: every swarm rushes to your cursor. |
| Wolf Whistle | Dps | 0.55 s | 61 | - | - | 110 | Primary Fire: Hold and sweep your whistle over enemies to mark them (up to 5, or all on one), let go and your wolves leap at every mark. Kills grow the pack.  Alternative Fire: Moon Howl, everyone close is stunned and the pack hunts by itself for 5 s, biting 50% harder. |
| Wisp Lantern | Dps | 0.6 s | 30 | - | - | 80 | Primary Fire: Five steps: a wisp through two enemies, two crossing, then one and two more that go into enemies and burn them, and all torn out at once, hauling them toward you.  Alternative Fire: Lock-Up, the lantern drops on a crowd as a cage, burns it with the wisps inside, then blows open. |
| Imp Caller | Dps | 0.35 s | 0 | - | - | 99 | Primary Fire: Clingers. Tap to throw an imp on an enemy's back: it bites and sends them staggering. Hold to snap your fingers: every clinging imp explodes, harder the more share an enemy.  Alternative Fire: Ring Dance. Hold: your waiting imps dance around you and bat shots away. Let go: each flies at an enemy and explodes. |
| Honeybee Staff | Dps | 0.4 s | 21 | - | - | 105 | Primary Fire: Click to send out two bees from your cursor; each stings the nearest enemy. Click on your honey and they bounce off it golden: they sting harder, splash everyone near and leave more honey.  Alternative Fire: Spray slowing honey; enemies that die in it burst into bees. |

### Knight

| Weapon | Role | Interval | Damage | Speed x life | Reach | Sim DPS | What it does |
|---|---|---|---|---|---|---|---|
| Warhammer | Tank | 0.52 s | 60 | - | 110 | 60 | Primary Fire: Sweep their legs, swing them up into the air, then leap and drive them back into the floor.  Alternative Fire: Batter Up: knock the nearest enemy like a ball, through everyone behind it (6 s cooldown). |
| Lance | Tank | 0.24 s | 14 | - | 178 | 57 | Primary Fire: A four-step combo for each stance: the Shield stance keeps them off you, the Rush stance drives through them.  Alternative Fire: Change stance with a move: vault over them into Rush, hook one onto your shield to go back (a boss hauls you in instead). |
| Halberd | Tank | 0.6 s | 30 | - | 200 | 47 | Primary Fire: A chain of four by stance. Reaper sweeps the crowd in front and all round you. Pike thrusts down a line and splits the ground.  Alternative Fire: Change stance with a move. Hook hauls the crowd into a line, Whirl bats it back out. |
| Bulwark Barrier | Tank | 0.3 s | 12 | - | 80 | 50 | Primary Fire: A shield that stops every shot at your front. Two stabs, spike it into the floor, vault over it into them, then throw it: it bounces between enemies and comes back.  Alternative Fire: Hold to brace and catch shots, let go to send them all back in one blast. |
| Quarterstaff | Healer | 0.5 s | 12 | - | 145 | 36 | Primary Fire: Sweep, Return Sweep, a Halo all round you, then a Lantern Slam that throws enemies in the air. Swings bat bullets back and heal you and allies.  Alternative Fire: With full Radiance, Gathering Light: drains every enemy near you to heal you and allies, then bursts. |
| Lightbringer | Healer | 0.5 s | 16 | - | 80 | 49 | Primary Fire: A four-step sword combo that drops healing shafts of sunlight, spins out a healing ring and ends in a column of sun.  Alternative Fire: Searing Dawn, a sunburst that burns and stuns foes, pops shots and heals allies near you. |
| Censer | Healer | 0.26 s | 18 | - | 104 | 34 | Primary Fire: A four-step censer chain that heals allies, throws enemies in the air and leaves incense that makes enemy shots stray.  Alternative Fire: Lifeline: haul an ally to your side through the crowd, heal them and send out a shockwave. |
| Vowguard | Healer | 0.3 s | 16 | - | 115 | 71 | Primary Fire: A sword and shield with two stances and chains you build in the lobby.  Alternative Fire: Switch stance, with a Slam into Sanctuary or a Snap back to Valor. |
| Twin Blades | Dps | 0.18 s | 16 | - | 90 | 86 | Primary Fire: A five-step sabre combo that carries you forward, throws enemies in the air and ends in a leap down on them.  Alternative Fire: Hurl both sabres, spinning, to follow your cursor and fly back. |
| Greatsword | Dps | 0.5 s | 40 | - | 155 | 89 | Primary Fire: An eight-step flurry with a sword too heavy to stop. It drags you along, throws enemies in the air and ends in a crater.  Alternative Fire: Skewer up to five enemies on the blade and hurl them at your cursor. In a boss or a heavy it sticks fast: you wrench it out and leap off. |
| Rapier | Dps | 0.36 s | 18 | - | 130 | 84 | Primary Fire: A chain of four by stance. Point stabs down one line, Edge cuts all round you. Every hit builds Tempo, which speeds you up.  Alternative Fire: Change stance with a move. Passata spins straight through the crowd, Riposte sends shots back and lunges. |
| Arc Knuckles | Dps | 0.24 s | 22 | - | 80 | 87 | Primary Fire: Sky Breaker: jab, cross, hook, an uppercut that takes the group up in the air with you, a flurry up there, then both fists down like a meteor.  Alternative Fire: Chain Fist, any time, even in mid-air: your gauntlet flies out on its chain and reels an enemy in (or you, to a heavy one). Your next punch throws it through the others. Kill what you caught and half the cooldown comes back. |

### Ninja

| Weapon | Role | Interval | Damage | Speed x life | Reach | Sim DPS | What it does |
|---|---|---|---|---|---|---|---|
| Kusarigama | Tank | 0.55 s | 26 | - | 200 | 38 | Primary Fire: Two cuts, the sickle thrown out, the weight slammed down, then a leaping chop.  Alternative Fire: Dragnet: haul everyone in front of you to your feet. |
| Bo Staff | Tank | 0.47 s | 16 | - | 122 | 47 | Primary Fire: A staff with two four-step combo stances: quick strikes all round you, or long heavy ones down a line.  Alternative Fire: Switch stance with a strike: swing round the planted staff with both feet, or run them back behind it (5 s cooldown each way; in between, it only switches). |
| Fuma Shuriken | Tank | 0.7 s | 39 | - | - | 104 | Primary Fire: A giant star thrown in a chain of four, cutting everything out and back.  Alternative Fire: Change stance with a move: Reel In hauls them to your feet and puts the star on a wire round you; Fling Off throws them back out. |
| Nodachi | Tank | 0.3 s | 20 | - | 150 | 53 | Primary Fire: A tall katana with two four-step combo stances: wide sweeps, or quick moves that block.  Alternative Fire: Switch stance with a cut: hop back into guard, or dash through them into the storm (5 s cooldown each way; in between, it only switches). |
| Acupuncture Needles | Healer | 0.43 s | 13 | 1300 x 0.46 s | - | 63 | Primary Fire: Two needles and a leap that throws five more. They stick in enemies, and in hurt teammates to heal them. Then a palm thrust drives them all out: 6 damage each, or a 20 HP heal.  Alternative Fire: Straw Doll: bind the enemies near your cursor to a doll and stab it. Giant needles drop on all of them: 3 x 16 damage, then 40 that throws them up. Heals the most hurt player for 25 (9 s cooldown). |
| Spirit Fan | Healer | 0.58 s | 18 | - | 250 | 54 | Primary Fire: Updraft, a chain of three: draw every enemy ahead of you into one clump, throw it up in a whirlwind, then leap and bring the fan down on it, a blast that heals allies in it.  Alternative Fire: Great Fan: your fan grows huge and sweeps everything in front of you: enemies are thrown back, their bullets turn into your own darts, and allies heal 10 (8 s cooldown). |
| Ofuda | Healer | 0.25 s | 11 | 380 x 0 s | - | 44 | Primary Fire: Paper Serpent: hold to pour out a ribbon of charms that follows your cursor. It cuts every enemy along it, heals the allies it coils round, and stops small bullets at the cost of a charm each.  Alternative Fire: Torii Gate: a gate rises ahead for 4 s. Enemy bullets burn on it, your side's shots (and the serpent) come through 40% stronger, and allies who walk through heal and speed up (9 s cooldown). |
| Twin Tessen | Healer | 0.8 s | 10 | - | 168 | 38 | Primary Fire: The Paper Crane, a chain of five: a giant fan opens across everything ahead, silks draw it in close, a lotus throws it up, ten paper cranes come down on it, and a great crane goes through it all. It heals the allies it reaches, and petals fly to the most hurt.  Alternative Fire: Swallow Dance: dash past up to four enemies, untouchable, and back. Your fans shut, and everyone near is cut at once; petals heal the most hurt player for 40 (6 s cooldown). |
| Shuriken | Dps | 0.35 s | 24 | 780 x 0.7 s | - | 118 | Primary Fire: A heavy star that skips from enemy to enemy. Every third throw is two that fly back to you.  Alternative Fire: Switch to a huge star: draw a route and ride it there and back, cutting and throwing enemies aside. |
| Katana | Dps | 0.22 s | 20 | - | 100 | 67 | Primary Fire: Five quick slashes, a full-moon spin, then a ground slam that stuns and scatters caltrops. Parry to start the quick slashes again.  Alternative Fire: A cutting dash, ready again almost at once. |
| Dragon Fang Kunai | Dps | 0.3 s | 38 | 950 x 0.8 s | - | 125 | Primary Fire: Huge kunai, two out at once, each with a fire dragon behind it. Dragon's Hunger cards let it bite up to 12 enemies in turn, 10% harder each bite, bouncing off walls to bite again; the 12th bite bursts.  Alternative Fire: Blink to where it bit last, and your next hit lands double. |
| Nunchaku | Dps | 0.3 s | 20 | - | 95 | 100 | Primary Fire: A four-step combo for each stance. Storm hits fast and hard up close. Windmill spins both chucks as wheels that send shots back while you stand and while you attack.  Alternative Fire: Change stance with a leap. Going back to Storm throws every shot you deflected out again. |

### Hemomancer

| Weapon | Role | Interval | Damage | Speed x life | Reach | Sim DPS | What it does |
|---|---|---|---|---|---|---|---|
| Blood Lash | Tank | 0.62 s | 52 | - | 185 | 110 | Primary Fire: A five-step blood whip. Every hit hooks blood links; the last step rips them out for damage and Clot.  Alternative Fire: Thousand Lashes, ten lashes ahead, then one that throws them (9 s cooldown). |
| Gore Mortar | Tank | 0.82 s | 27 | - | - | 58 | Primary Fire: Three Shells, lobbed at your cursor for 3% health each: a glob that leaves a slowing pool, a bone that rains spikes and pins, a heart that pulls them in, then bursts and throws them.  Alternative Fire: Red Leap, blast off the floor, shell your landing spot, then crash down on them: throws and taunts (9 s cooldown). |
| Leech Tendrils | Tank | 1.72 s | 19 | - | 160 | 59 | Primary Fire: Thresher, tendrils seize 3 enemies and use them as flails: one slammed down left, one right, then all of them cracked together overhead and driven into the floor at your cursor, healing you.  Alternative Fire: Swallow Whole, a giant leech swallows up to 5 enemies at your cursor, heals you for each, and spits them out as a cannonball (9 s cooldown). It latches on to a boss or a heavy, drinks, and rips itself off. |
| Blood Blast | Tank | 0.8 s | 36 | - | 152 | 72 | Primary Fire: Your blood takes another shape every click: a scythe that hauls them in, claws, bonesaws, a patch of thorns and a falling blood moon. Every click marks the enemies it hits, and their deaths heal you.  Alternative Fire: Crimson Tide: spend health to ride a wave of blood that sweeps enemies along, breaks over them and brings their blood home to you. |
| Transfusion Darts | Healer | 0.5 s | 9 | 1500 x 0.45 s | - | 72 | Primary Fire: Two pairs of empty darts, then five at a run. They stick in enemies and drink, or heal a hurt ally for more than they cost you. Then you tear them all out: they ring overhead and dive back down, a third of them into the most hurt player (8 HP each), the rest into the enemies.  Alternative Fire: Full Draw: dash in and drive a giant syringe into the enemy near your cursor for 20, drink 20 from it and from everyone close by, then kick off it and ram it all out in a cone: 55 damage that throws them up, and a 30 HP heal for the most hurt player (9 s cooldown). |
| Sanguine Orb | Healer | 0.5 s | 14 | - | 360 | 62 | Primary Fire: Blood Volley, a growing orb that bounces through 3 enemies, is smacked back through 3 more, then spiked at your cursor in a blast that throws them. Its blood heals hurt allies.  Alternative Fire: Crimson Maw, jaws rise at your cursor, drag enemies in and bite three times, then spit your heal reserve at hurt allies (8 s cooldown). |
| Vein Tether | Healer | 0.08 s | 3.2 | - | 350 | 77 | Primary Fire: Heartline, a draining beam that swells with every heartbeat you keep it on the same enemy, then bursts when you move off or let go. Its damage heals you and the nearest ally.  Alternative Fire: Lamprey, a giant lamprey swallows everyone on a line, drinks from them three times, then pours the blood over your most hurt ally, healing everyone there (9 s cooldown). |
| Heart Flail | Healer | 0.45 s | 26 | - | 105 | 18 | Primary Fire: Click to swing a living heart that makes enemies bleed and sprays healing blood; every third click smashes down over shields. Its chain catches enemies too close for the heart: click to yank them in. Hold to spin it, healing allies near you with every heartbeat. Hits quicken the beat: at 180 the next beat is a Cardiac Burst.  Alternative Fire: Open Heart: throw the heart to your cursor, harder out of a spin; it roots and heals every ally near it through its veins. Press again to Rupture it: it bursts, bleeding enemies round it, and comes home. |
| Needle Swarm | Dps | 0.35 s | 30 | - | 420 | 130 | A swarm of blood needles circles you, blocking shots. Lost needles are siphoned from your health.  Primary Fire: Hold to send the swarm after your cursor as one flock that cuts everything on each pass.  Alternative Fire: Iron Maiden: shut a cage of needles round a crowd, run them through, then tear the needles back out through them. |
| Implosion | Dps | 0.42 s | 22 | - | 480 | 104 | Primary Fire: Blood Moons, a chain of four on one enemy: three presses each hook a moon of blood out of it that circles and cuts the enemies round it, and the fourth brings all three down: it implodes, pulling enemies in and blasting them away.  Alternative Fire: Dead Weight: everything in a circle at your cursor floats up, you too, then your fists bring it all crashing down (9 s cooldown). |
| Blood Brawler | Dps | 0.22 s | 15 | - | 320 | 108 | Primary Fire: A phantom boxer of blood on your strings beats an enemy at mid range with a seven-move string.  Alternative Fire: Puppet Flail: grab an enemy, swing it round you into the others, then slam it down where you aim. One too heavy to lift is hammered instead. |
| Embolus Spears | Dps | 1.33 s | 42 | 3373.33 x 0 s | - | 107 | Primary Fire: a chain of three. Crosscast: a spear from each hand, crossing at your cursor, then both torn back through everyone. Clot Rain: 16 spears fall at your cursor, then burst. Pinwheel: both swing round you on cords of blood. What you catch, and each enemy a burst hits, gives back the health you paid.  Alternative Fire: Great Embolus: the two become one giant spear; hurled at your cursor, it drags the enemies in front along and blows up (10 s cooldown). |

### Engineer

| Weapon | Role | Interval | Damage | Speed x life | Reach | Sim DPS | What it does |
|---|---|---|---|---|---|---|---|
| Iron Fist | Tank | 0.7 s | 10 | - | 95 | 53 | Primary Fire: Summon a heavy Tank Bot that draws enemies and shoots nails. With the bot out, shove enemies away with a robotic fist.  Alternative Fire: Ram, the Tank Bot charges to your cursor, hitting and shoving aside every enemy in its path, then taunts the enemies round it for 3 s (8 s cooldown). |
| Iron Fist | Tank | 0.7 s | 10 | - | 95 | 53 | Primary Fire: Summon a heavy Tank Bot that draws enemies and shoots nails. With the bot out, shove enemies away with a robotic fist.  Alternative Fire: Ram, the Tank Bot charges to your cursor, hitting and shoving aside every enemy in its path, then taunts the enemies round it for 3 s (8 s cooldown). |
| Iron Fist | Tank | 0.7 s | 10 | - | 95 | 53 | Primary Fire: Summon a heavy Tank Bot that draws enemies and shoots nails. With the bot out, shove enemies away with a robotic fist.  Alternative Fire: Ram, the Tank Bot charges to your cursor, hitting and shoving aside every enemy in its path, then taunts the enemies round it for 3 s (8 s cooldown). |
| Stasis Gun | Healer | 0.1 s | 14 | - | 300 | 37 | Primary Fire: Summon a Medic Bot that shoots rivets and heals nearby allies. With the bot out, hold to freeze enemies in place at your cursor.  Alternative Fire: Triage, the Medic Bot dashes to the most hurt ally near it, you included, and heals them 40 at once (8 s cooldown). |
| Stasis Gun | Healer | 0.1 s | 14 | - | 300 | 37 | Primary Fire: Summon a Medic Bot that shoots rivets and heals nearby allies. With the bot out, hold to freeze enemies in place at your cursor.  Alternative Fire: Triage, the Medic Bot dashes to the most hurt ally near it, you included, and heals them 40 at once (8 s cooldown). |
| Stasis Gun | Healer | 0.1 s | 14 | - | 300 | 37 | Primary Fire: Summon a Medic Bot that shoots rivets and heals nearby allies. With the bot out, hold to freeze enemies in place at your cursor.  Alternative Fire: Triage, the Medic Bot dashes to the most hurt ally near it, you included, and heals them 40 at once (8 s cooldown). |
| Vector Blade | Dps | 0.4 s | 24 | - | 88 | 107 | Primary Fire: Summon a fast Assault Bot with a rapid rivet gun. With the bot out, swipe a cyan blade in front of you.  Alternative Fire: Overdrive, the Assault Bot fires twice as fast for 3 s (10 s cooldown). |
| Vector Blade | Dps | 0.4 s | 24 | - | 88 | 107 | Primary Fire: Summon a fast Assault Bot with a rapid rivet gun. With the bot out, swipe a cyan blade in front of you.  Alternative Fire: Overdrive, the Assault Bot fires twice as fast for 3 s (10 s cooldown). |
| Bumble Remote | Dps | 0.24 s | 7 | - | - | 105 | You can't attack: a giant robot bee follows your cursor and fights for you. Enemies still go for you.  Primary Fire: Hold to double its stinger rate.  Alternative Fire: Swarm Burst: it dives to your cursor, blasts enemies away and releases a swarm of bees. |
| Rivet Gun | Dps | 0.16 s | 9 | 900 x 0.55 s | - | 54 | Primary Fire: Drive a steady stream of rivets.  Alternative Fire: Rivet Fan: fire 7 rivets in a wide fan at once (5 s cooldown). |

### Arcanist

| Weapon | Role | Interval | Damage | Speed x life | Reach | Sim DPS | What it does |
|---|---|---|---|---|---|---|---|
| Orbit Shards | Tank | 0.3 s | 18 | 800 x 0.45 s | - | 122 | Primary Fire: Fling one of four orbiting shards that cuts everything it passes, out and back.  Alternative Fire: Hold to pull the shards in tight and catch every bullet, but you move slower; let go to fire the caught bullets back. Tap to drive the shards forward as one piercing lance. |
| Orbit Shards | Tank | 0.3 s | 18 | 800 x 0.45 s | - | 122 | Primary Fire: Fling one of four orbiting shards that cuts everything it passes, out and back.  Alternative Fire: Hold to pull the shards in tight and catch every bullet, but you move slower; let go to fire the caught bullets back. Tap to drive the shards forward as one piercing lance. |
| Orbit Shards | Tank | 0.3 s | 18 | 800 x 0.45 s | - | 122 | Primary Fire: Fling one of four orbiting shards that cuts everything it passes, out and back.  Alternative Fire: Hold to pull the shards in tight and catch every bullet, but you move slower; let go to fire the caught bullets back. Tap to drive the shards forward as one piercing lance. |
| Glyph Stylus | Healer | 0.22 s | 6 | 520 x 0.81 s | - | 7 | Primary Fire: Send one of the glyphs circling you at your cursor. Harm glyphs stick to an enemy and burn it, then seal in a burst; Mend glyphs stick to an ally and heal them.  Alternative Fire: Switch between the Harm and Mend glyphs. Each set has its own five glyphs and only reloads while it is put away. |
| Glyph Stylus | Healer | 0.22 s | 6 | 520 x 0.81 s | - | 7 | Primary Fire: Send one of the glyphs circling you at your cursor. Harm glyphs stick to an enemy and burn it, then seal in a burst; Mend glyphs stick to an ally and heal them.  Alternative Fire: Switch between the Harm and Mend glyphs. Each set has its own five glyphs and only reloads while it is put away. |
| Glyph Stylus | Healer | 0.22 s | 6 | 520 x 0.81 s | - | 7 | Primary Fire: Send one of the glyphs circling you at your cursor. Harm glyphs stick to an enemy and burn it, then seal in a burst; Mend glyphs stick to an ally and heal them.  Alternative Fire: Switch between the Harm and Mend glyphs. Each set has its own five glyphs and only reloads while it is put away. |
| Dancing Blades | Dps | 0.3 s | 10 | 950 x 0.4 s | - | 117 | Primary Fire: Launch a floating sword that cuts, dances on the enemy, then returns.  Alternative Fire: Call every sword home at once, cutting on the way. |
| Rift Orb | Dps | 0.8 s | 20 | 420 x 0.9 s | - | 95 | Primary Fire: Lob an orb that opens a rift where it lands, pulling enemies in and grinding them for 4 s. Two can be out at once.  Alternative Fire: Collapse every orb at once, harder for each enemy caught inside. |
| Grimoire | Dps | 0.25 s | 40 | 820 x 0.55 s | - | 93 | Primary Fire: Cast the open page of your spellbook, then turn to the next: a piercing Bolt, a Chain arc that jumps between enemies, then a Nova round you.  Alternative Fire: Hold the open page so every cast repeats it, at 60% damage; again to let go. |

## Abilities

### Soldier

| Ability | Role | Slot | Cooldown | Cost | Mastery (level 5) | What it does |
|---|---|---|---|---|---|---|
| Barrier | Tank | 1st, choice 1 | 12 s | - | Bullets that hit the barrier are reflected back as your own. | A ring of plates that stops bullets and keeps enemies out. Press again to blow it outward: the more it stopped, the harder it hits. |
| Roar | Tank | 1st, choice 2 | 14 s | - | Also knocks enemies within 250 px back and slows them for 2 s. | Every enemy targets you, and you take less damage. Then a lion of hot iron roars at your cursor: it burns up shots, blows enemies back and stuns them. |
| Bulldoze | Tank | 1st, choice 3 | 10 s | - | Erases enemy bullets along each charge. | Charge through them with your shoulder. Press again for a clothesline, and again for a dropkick that shakes the floor. |
| Fortress | Tank | ultimate | 70 s | - | Lasts 14 s. | A dome only players and their bullets can cross. |
| Juggernaut Suit | Tank | ultimate | 75 s | - | 450 armour, and each shard does 18. | Heavy armour draws every enemy and throws flak back at shooters. |
| A Literal Tank | Tank | ultimate | 80 s | - | 550 armour, and the shells blast 30% wider. | Drive an actual tank for 15 s: heavy armour, big explosive shells, and it runs enemies over. |
| Armor Drop | Tank | ultimate | 80 s | - | The crate holds a 4th vest. | Call in a crate that hits enemies where it lands, then opens: 3 ballistic vests, 50 armor each. Armor never regenerates. |
| Deployable Cover | Tank | 1st, choice 5 | 12 s (+1 charges) | - | Each plate takes 180 damage, and each charge comes back 25% sooner. | Punch the floor: a row of steel plates bursts up, throws enemies and stops their bullets. Press again to march it on, twice. |
| Blink | Tank | card | 7 s | - | Erases enemy bullets where you leave and where you land. | Strike down at your cursor as lightning. |
| Bone Prison | Tank | card | 14 s | - | Lasts 6 s, and the bones hit 50% harder. | A ring of bones at your cursor: enemies inside are held and stabbed. |
| Meteor Call | Tank | card | 16 s | - | Five fists. | Punch the floor: three stone fists punch up at your cursor and stay, blocking bullets. |
| Overdrive | Tank | card | 18 s | - | +1 extra projectile while it lasts. | Your weapon goes red hot: double fire rate for a few seconds. |
| Rod Cage | Tank | card | 5 s (+2 charges) | - | Rods also zap enemies within 80 px of them. | Plant a lightning rod; your rods arc to each other, hurting what's between. |
| Royal Dive | Tank | card | 12 s | - | A wider honey pool (150 px) that lasts 6 s. | Leap and crash down at your cursor, leaving a honey pool. |
| Salute | Tank | card | 10 s | - | +50% damage, and half the cooldown back when it kills. | Five doubles strike the enemy under your cursor, then you dash through it (150 in all). |
| Scythe Throw | Tank | card | 9 s | - | Catching them takes 60% off, and they cut 50% harder. | Throw two giant scythes on loops that cross; catch them to cool down faster. |
| Shockwave | Tank | card | 14 s | - | The wave runs out 300 px. | Leap and punch the floor: the shockwave erases bullets and shoves enemies back. |
| Starburst | Tank | card | 9 s | - | Fires 48 shots instead of 24. | Spin, throwing heavy stars all round you. |
| Stun Gun | Tank | card | 14 s | - | Nine shots instead of six. | Your next shots wire up who they hit; then the switch stuns them all at once. |
| Swallow | Tank | card | 14 s | - | 18 damage per bullet eaten. | Eat the enemy bullets ahead of you, then spit them back as one bile ball. |
| Totality | Tank | card | 25 s | - | It lasts 6 s. | The dark falls round you: enemies lose you, and your hits deal +50%. |
| Turret | Tank | card | 20 s | - | Two turrets, one each side. | A turret on four legs keeps at your side and shoots for a while. |
| Mend Pulse | Healer | 1st, choice 1 | 10 s | - | As it closes, it also erases enemy bullets inside. | A heartbeat line runs round you: each beat heals an ally or hits an enemy. When it closes, it heals everyone inside and revives the downed. |
| Adrenaline Shot | Healer | 1st, choice 2 | 14 s | - | Reaches allies within 400 px, and lasts 2 s longer. | A shot for you and a dart for every ally near: you all run faster, shoot faster and take less damage. |
| Deployable Medkit | Healer | 1st, choice 3 | 14 s | - | Fires 5 pills before the giant one. | The case opens into a mortar. It fires pills that heal allies, pick up the downed or hit enemies, then a giant one at your cursor. |
| Lifeline | Healer | ultimate | 90 s | - | Everyone also gets 4 s of Overdrive. | Revive and fully heal the whole party, with brief invulnerability. |
| Field Hospital | Healer | ultimate | 150 s | - | 8 orbs, one back every 3 s. | Open a hospital cell behind a door: a shrine, healing orbs and a laser gate for a minute. |
| Supply Drop | Healer | ultimate | 110 s | - | The zone lasts 18 s and packs heal 40. | Call in a crate that hits enemies where it lands, then opens: faster cooldowns, shooting and movement inside, and health packs. |
| Hazard Foam | Healer | ultimate | 100 s | - | A 130 tank, and the foam lasts 90 s. | Strap on a foam sprayer for 12 s. Hold Fire to spray foam that sets into solid lumps: they block everyone's movement and shots for 60 s. |
| Decoy Dummy | Healer | 1st, choice 5 | 8 s (+2 charges) | - | Dummies have 50% more health and hit back twice as hard. | Put down an inflatable soldier. Enemies near it run over and beat it up, and it swings back at them. |
| Poison Dart | Dps | 1st, choice 1 | 8 s | - | Spreads to 5 enemies at a time, at full strength. | Poison the nearest enemy; the poison spreads when it dies. |
| Airstrike | Dps | 1st, choice 2 | 16 s | - | A second wall lands 160 px further out, half a second later. | Call a jet to carpet a line with bombs. |
| Claymore | Dps | 1st, choice 3 | 5 s (+1 charges) | - | Each claymore re-arms once after its first blast: it goes off twice. | Plant a mine at your cursor; the first enemy to step into the cone in front of it sets off a wide blast. |
| Deployable Turret | Dps | ultimate | 60 s | - | Fires 26 s, rounds pierce 4, and the blast does double. | Climb into a heavy turret that spools up to a fast piercing fire. |
| Attack Helicopter | Dps | ultimate | 70 s | - | A second gun on the wing: two targets at once. | A gunship locks enemies one at a time and can't be hit. |
| Orbital Laser | Dps | ultimate | 90 s | - | The circle is 340 px wide instead of 260, and the beam ploughs 200 px on while it fires. | Call a laser down from orbit on your cursor: after a 1.9 s lock-on it kills every enemy in a huge circle (bosses lose 20%) and leaves the arena there corrupted and burning. |
| Rocket Drop | Dps | ultimate | 80 s | - | 13 s, and each blast throws 3 bomblets. | Call in a pod with a rocket launcher, infinite ammo, for 10 s. Each rocket's blast is huge and leaves the ground burning. |
| Tactical Vest | Dps | 1st, choice 5 | 20 s | - | Pops 4 gadgets, and they stay on the floor until you grab them. | Pop 3 random gadgets off your vest onto the floor to grab and use. |

### Elementalist

| Ability | Role | Slot | Cooldown | Cost | Mastery (level 5) | What it does |
|---|---|---|---|---|---|---|
| Aeroaegis | Tank | 1st, choice 1 | 11 s | - | Lasts 4.5 s and reflects bullets for double damage. | A wind vortex wraps a player: enemies can't enter and bullets reflect back. |
| Ice Armor | Tank | 1st, choice 2 | 12 s | - | Ends in a burst of icicles that hurts and chills enemies. | Grow ice that soaks damage and chills whoever hits you up close. |
| Flame Wall | Tank | 1st, choice 3 | 14 s | - | Enemies it sets on fire are slowed 40%. | Raise a tall wall of fire in front of you that burns up bullets and sets enemies who cross it on fire. |
| Glacial Tomb | Tank | ultimate | 75 s | - | Enemies stay frozen for 6 s and bosses take 500. | Erase every enemy bullet and freeze every enemy. |
| Lightning Rod | Tank | ultimate | 70 s | - | Lasts 8 s and each bolt arcs to 3 enemies. | You draw every enemy while taking much less damage, and lightning strikes whoever hits you. |
| Stone Colossus | Tank | ultimate | 80 s | - | Lasts 18 s and slams reach 25% wider. | Become a huge earth golem: stomp what you walk over and slam the ground with both fists. |
| Vortex | Tank | ultimate | 80 s | - | 300 px across instead of 240, and 55 damage a second. | A huge whirlwind round you drags enemies with it, shreds them and sweeps their shots away, then flings them out. |
| Flood | Tank | 1st, choice 5 | 16 s | - | Deluge: the flood is 30% wider and lasts 9 s. | Flood the ground around you: it throws enemies up and back, slows them and soaks them. |
| Healing Rain | Healer | 1st, choice 1 | 16 s | - | Lasts 10 s, and downed allies inside revive twice as fast. | A rain at your cursor that heals allies, and slows and soaks enemies. |
| Gust Gate | Healer | 1st, choice 2 | 14 s | - | The ring is 40% wider and pushes enemies twice as hard. | A wind ring that gives anyone passing through a speed boost. |
| Lumen Ward | Healer | 1st, choice 3 | 20 s | - | Also freezes enemies outside the light for as long as it lasts (not bosses). | A cone of light that heals allies and burns away enemy bullets. |
| Sanctum | Healer | ultimate | 80 s | - | The dome is half again as wide (300 px). | A dome of light that blocks bullets, keeps allies up and heals them. |
| Static Bubble | Healer | ultimate | 80 s | - | The burst reaches 240 px, and Static Rush lasts 8 s. | A bubble of static round you shoves enemies out, eats their shots and shields allies inside. What it touches feeds it until it bursts: Static Rush for everyone in the blast. |
| Eye of Calm | Healer | ultimate | 85 s | - | The wall reaches 335 px instead of 280, and the final gust hits for 80. | A hurricane round you for 10 s: its wall grinds enemies and sweeps their shots away, and allies in its calm eye heal 12 a second, safe from bullets. It ends in a gust that flings them out. |
| Conduit Web | Healer | ultimate | 80 s | - | The field reaches 420 px and lasts 6 s. | A 330 px field of static round you for 4 s: three conduits from your hand chain through every enemy in it, holding them stunned and shocking them harder the longer they're wired. Teammates in it heal 5 every half second. |
| Water Ward | Healer | 1st, choice 5 | 3 s | - | Splashes and bursts reach 40% farther. | Water drops orbit you and splash enemies and eat shots. |
| Meteor | Dps | 1st, choice 1 | 12 s | - | A full-grown one leaves burning ground for 3 s. | Hold: a meteor grows over your cursor and drags enemies in. Let go to drop it. |
| Blizzard | Dps | 1st, choice 2 | 14 s | - | Blows 2 s longer. | A wall of snow down your aim. Its wind hurts, slows and freezes enemies and blows them back. |
| Tsunami | Dps | 1st, choice 3 | 16 s | - | Wet lasts 14 s, and the wave rolls back to you, wetting what it missed. | A wave that soaks enemies, so lightning arcs to every one. |
| Bullet Rain | Dps | ultimate | 70 s | - | Lasts 9 s. | A downpour of needles that hurts and soaks everything in a big square. |
| Living Bolt | Dps | ultimate | 80 s | - | Lasts 13 s and breaks into 12 small balls, not 7. | Become ball lightning for 10 s: hold Fire to ricochet between enemies at your cursor, click to zip there. You grow with every hit, then slam down and break apart. Press again to slam early. |
| Flash Fire | Dps | ultimate | 80 s | - | The fire burns 11 s. | A ring of fire rolls out around you and the ground burns for 8 s, hurting and slowing enemies; when it goes out they're left burning. |
| Rock Gloves | Dps | ultimate | 80 s | - | Lasts 13 s and the Haymaker hits 25% wider. | Earth builds two giant floating fists for 10 s: hold Fire for rapid punches, and every 8th is a both-fisted Haymaker. |
| Gale Wall | Dps | 1st, choice 5 | 18 s | - | The wall is 40% wider and holds up to 60 charges. | A wind wall that traps enemy shots, then unleashes them as a blast. |

### Summoner

| Ability | Role | Slot | Cooldown | Cost | Mastery (level 5) | What it does |
|---|---|---|---|---|---|---|
| Golem Wall | Tank | 1st, choice 1 | 13 s | - | Raises five golems. | Raise three golems that block every enemy bullet. |
| Earthquake | Tank | 1st, choice 2 | 10 s | - | Also freezes everything it hurts for 1 s (not bosses). | Slam the ground, then a Burrower tunnels through enemies. |
| Force Pact | Tank | 1st, choice 3 | 12 s | - | A second thrall: the pact keeps the last two types you chose. | Make a regular enemy fight for you. |
| Titan | Tank | ultimate | 80 s | - | The titan is 30% bigger and stays for 27 s. | Summon a huge stone titan that stomps enemies and blocks bullets. |
| Bone Phalanx | Tank | ultimate | 75 s | - | 10 skeletons with 180 health each. | Skeletons with tower shields march ahead, blocking shots and spearing enemies. |
| Iron Armadillo | Tank | ultimate | 75 s | - | Rolls 13 s and the uncurl slam hits for 130. | Curl into a giant armoured ball for 10 s: roll over enemies, bounce their shots back, slam down as you uncurl. |
| Tidal Tusker | Tank | ultimate | 75 s | - | Stays 16 s, and sprays two streams at once. | A spirit elephant rises beside you and follows you for 12 s. Enemies near it go for it instead of you, and its trunk hoses them with a steady stream that soaks and pushes them back. It ends with a splashing stomp. |
| Stampede | Tank | 1st, choice 5 | 14 s | - | 9 beasts, and the herd turns and charges back. | A line of spirit beasts tramples everything ahead. |
| Mending Web | Healer | 1st, choice 1 | 8 s (+1 charges) | - | Webs heal and poison 40% more. | Click a wall, then another: a spirit spider strings a web between them. Allies in it heal, enemies are slowed and poisoned. |
| Phoenix | Healer | 1st, choice 2 | 22 s | - | Revives at full health, and the phoenix keeps fighting. | A phoenix follows your cursor, shooting and healing, and revives anyone who goes down. |
| Soul Lantern | Healer | 1st, choice 3 | 18 s | - | Lasts 9 s, and the linked player can't go down. | A lantern links to an ally, healing them and burning nearby enemies. |
| World Tree | Healer | ultimate | 80 s | - | Lasts 16 s with 8 sprites. | Grow a tree that heals and slows around it and sends healing butterflies. |
| Honey Raid | Healer | ultimate | 80 s | - | The pool is 25% wider. | A giant bee flies over your cursor and dumps its honey: a big pool that slows and hurts enemies and heals allies. |
| Tortoise Oracle | Healer | ultimate | 90 s | - | The circle is 25% wider. | An old tortoise slows time in a big circle at your cursor: enemies and their shots at half speed, allies inside heal, shoot and recharge twice as fast. |
| Sleepy Cat | Healer | ultimate | 85 s | - | Five meows, and each reaches 25% wider. | A cat chases your cursor for 5 s: click to meow and mark enemies. Then it naps, and every marked enemy sleeps for 10 s while it purrs, healing allies. |
| Octopus Familiar | Healer | 1st, choice 5 | 40 s | - | The octopus has 380 health and slaps for 22. | Click a player: a spirit octopus guards them for 60 s, slapping up to 8 enemies near them at once and healing them a little each slap. |
| Bat Swarm | Dps | 1st, choice 1 | 12 s | - | Releases 14 bats. | Release bats that hunt enemies. |
| Hydra | Dps | 1st, choice 2 | 18 s | - | A fourth head. | A three-headed hydra spits venom at enemies. |
| Alpha Call | Dps | 1st, choice 3 | 14 s | - | Also summons 3 wolves for 6 s. | Your minions bite faster, then lunge for triple damage. |
| Legion | Dps | ultimate | 70 s | - | Summons 7 wolves and 7 bats. | A blood moon: wolves and bats circle you, you run faster and your minions frenzy. |
| Rodent Minigun | Dps | ultimate | 70 s | - | Fires 2 s longer. | A portal opens in front of you and spins up into a minigun of mice, rats and hamsters, following your aim. |
| Mammoth Fall | Dps | ultimate | 75 s | - | Rampages 1.5 s longer. | Summon a woolly mammoth in the sky, aim it, and it slams down, stunning everything around, then rampages through enemies. |
| Brood Queen | Dps | ultimate | 75 s | - | She stays 13 s. | Drop a giant spider at your cursor. She bites and webs the pack and sends broodlings after other enemies. |
| Land Shark | Dps | 1st, choice 5 | 14 s | - | A 30% wider puddle, and the bite hits for 160. | A puddle opens at your cursor and a shark leaps out, biting everything in it. |

### Knight

| Ability | Role | Slot | Cooldown | Cost | Mastery (level 5) | What it does |
|---|---|---|---|---|---|---|
| Shield Wall | Tank | 1st, choice 1 | 12 s | - | Bullets that hit the shield are reflected back as your own. | Raise a wall of steel plates that blocks bullets at your front. |
| Leap Slam | Tank | 1st, choice 2 | 9 s | - | The landing also erases enemy bullets within 160 px. | Leap to your cursor untouchable, then slam and stun. |
| Cavalry Call | Tank | 1st, choice 3 | 18 s | - | Two more lancers ride outside the first pair, and the guard lasts 5 s. | Two lancers charge across the map, shoving and slowing enemies. |
| Last Stand | Tank | ultimate | 70 s | - | You take 5% of the damage instead of 10%. | Plant yourself behind a wall of steel plates that blocks every bullet in front. |
| Trojan Horse | Tank | ultimate | 75 s | - | 40% more health, and the arrows pierce one more enemy. | A wooden horse rolls out to the arena's edge. Players press Interact to climb in: safe inside, they shoot arrows out of it. When everyone's in, enemies go for the horse. |
| Drawbridge | Tank | ultimate | 75 s | - | The bridge stands for 8 s. | A drawbridge crushes the lane ahead, then blocks enemies and shots. |
| Aegis Standard | Tank | ultimate | 75 s | - | A 120-point shield that starts regenerating after 0.75 s. | Plant a standard for 60 s: allies inside wear an 80-point shield that regenerates. Press again to lift it. |
| Siege Bell | Tank | 1st, choice 5 | 22 s | - | The stun lasts 3.5 s and the shockwave erases enemy bullets. | Ring a ghostly bell three times; the last toll's shockwave stuns enemies around it. |
| Consecrate | Healer | 1st, choice 1 | 14 s | - | Two more crosses fly out at 22 degrees either side (each target is hit once). | Throw a Holy Cross that heals and speeds allies and hurts enemies. |
| Guardian's Oath | Healer | 1st, choice 2 | 15 s | - | Charges up to 800 px. The ward is wider, follows you, and stands a downed ally back up at 25% health. | Haul an ally to safety and protect everyone in a ward of light. |
| Lay on Hands | Healer | 1st, choice 3 | 18 s | - | Also heals everyone else near them for half as much. | Heal the most hurt ally, or revive a downed one. |
| Hallowed Blade | Healer | ultimate | 80 s | - | Three swords fall: one at your cursor and one either side. | A giant holy sword lands, healing allies and burning enemies for a while. |
| Pilgrim's Standard | Healer | ultimate | 80 s | - | Allies inside heal 5% a second. | Plant a standard for 60 s: allies inside heal 4% of their max health a second. Press again to lift it. |
| Holy Lance Rain | Healer | ultimate | 80 s | - | 32 spears instead of 24, and the glows last 6 s. | Spears of light rain down all around you for 3 s: each hurts the enemies where it lands and leaves a small healing glow. |
| Chalice of Life | Healer | ultimate | 90 s | - | The shield is 60 and lasts 6 s. | Summon a chalice for 12 s. Each player drinks from it once: a full heal that clears wounds, 20 health past max and a 40 shield for 4 s. |
| Sanctum Glass | Healer | 1st, choice 5 | 16 s | - | The pane is 40% wider and its motes heal 50% more. | Raise a pane of stained glass ahead that turns enemy shots passing through into healing. |
| Bladed Dive | Dps | 1st, choice 1 | 10 s | - | Each kill heals you 5% of your health. | Rush forward untouchable with a spinning blade; a kill resets the cooldown. |
| The Gauntlet | Dps | 1st, choice 2 | 9 s | - | The Challenge lasts 8 s, and the charge's impact stuns for 1 s. | Challenge an enemy and charge it; kill it in time to reset the cooldown. |
| Caltrop Run | Dps | 1st, choice 3 | 12 s | - | Caltrops last 9 s and each catches 3 enemies. | Sprint and scatter caltrops behind you that cut, bleed and slow enemies. |
| Warhorn Volley | Dps | ultimate | 70 s | - | The volley is 40% wider and the fire burns for 8 s. | A volley of fire arrows sweeps the field, burning and pinning enemies. |
| Ballista | Dps | ultimate | 75 s | - | 10 bolts, and each one pins what it hits. | A giant ballista drops in front of you. Anyone can mount it (Interact) and fire 8 giant bolts that go through everything. |
| War Standard | Dps | ultimate | 70 s | - | +55% attack speed and +35% damage. | Plant a standard for 60 s: allies inside attack 40% faster and hit 25% harder. Press again to lift it. |
| Excalibur | Dps | ultimate | 70 s | - | Lasts 13 s, and the chop's crater and split are 30% bigger. | The Lady of the Lake hands you a sword too heavy to swing. For 10 s Fire heaves it round, spins you and chops the floor open. Twelve more join in at the end. |
| Cannon Call | Dps | 1st, choice 5 | 12 s | - | Two smaller balls land either side of the mark along your aim. | Flare a spot and a cannonball slams into it, blasting and stunning the pack; 3 kills give back half the cooldown. |

### Ninja

| Ability | Role | Slot | Cooldown | Cost | Mastery (level 5) | What it does |
|---|---|---|---|---|---|---|
| Shadow Clone | Tank | 1st, choice 1 | 14 s | - | Every clone has double the health. | A wall of clones that every enemy attacks. |
| Smoke Bomb | Tank | 1st, choice 2 | 14 s | - | Enemies inside the smoke are also slowed by 40%. | A smoke cloud that slows enemy bullets and shields allies. |
| Ceremonial Armor | Tank | 1st, choice 3 | 2.5 s | - | A plate that breaks bursts for 30 damage to enemies within 60 px. | Armour plates circle you, blocking bullets and shoving enemies. |
| Thousand Clones | Tank | ultimate | 70 s | - | Twenty clones. | Twelve clones appear all over the map and draw every enemy. |
| Dragon's Dogma | Tank | ultimate | 70 s | - | Hunts for 7 s, and every enemy it devours heals you 3%. | A spirit dragon hunts across the arena, devouring enemies and their shots. |
| Spirit Avatar | Tank | ultimate | 70 s | - | Lasts 15 s and the cleave reaches 20% further. | A giant ink spirit wraps you: Fire paints a slow, wide Moon Cleave that throws enemies back. |
| Five Shadow Gong | Tank | ultimate | 70 s | - | Each shadow cuts 4 enemies. | Strike a summoned gong: enemies near you freeze, five shadow ninjas each cut 3 of them, and the cuts land at once. The shadows leave slowing smoke. |
| Bamboo Grove | Tank | 1st, choice 5 | 14 s | - | The bamboo fence lasts 6 s. | Bamboo bursts from the ground around you, stunning enemies, then bleeding them. |
| Healing Dash | Healer | 1st, choice 1 | 15 s | - | The sprint lasts 4.5 s. | Sprint, leaving footprints that heal you and allies. |
| Substitution | Healer | 1st, choice 2 | 12 s | - | You and your ally are both invulnerable for 1 s after the swap. | Swap places with an ally and shield them. |
| Spirit Ward | Healer | 1st, choice 3 | 18 s | - | The ward follows you. | Plant a talisman that absorbs damage for allies, then heals them. |
| Blossom Storm | Healer | ultimate | 80 s | - | Lasts 8 s. | Petals heal the whole party and erase enemy bullets. |
| Astral Projection | Healer | ultimate | 70 s | - | Lasts 10 s and heals 40% more. | Leave your body safe and ignored for 8 s; your spirit rides a teammate, shoots astral bolts, and heals them and speeds them up. Right click: switch teammate. |
| Pressure Point Press | Healer | ultimate | 70 s | - | Marks up to 12 enemies. | Mark up to 8 enemies near you, then blink to each: it's stunned 2 s and poisoned, and each press heals your most hurt teammate. |
| Shadow Clone Medics | Healer | ultimate | 80 s | - | Lasts 12 s and clones have 40% more health. | A shadow clone medic follows every player for 10 s, you included: it heals them and steps into the shots aimed at them. |
| Chakra Reserves | Healer | 1st, choice 5 | 28 s | - | A second thread reaches the next ally: half the heal and the full Surge. | Pour chakra into an ally: it heals them, speeds up their moving and attacks, and refreshes their cooldowns. |
| Shadow Step | Dps | 1st, choice 1 | 7 s | - | +1 charge. | Teleport behind an enemy and strike it hard. |
| Vanish | Dps | 1st, choice 2 | 16 s | - | Erases enemy bullets around you when you vanish. | Enemies lose track of you and your next hit deals double. |
| Blade Fan | Dps | 1st, choice 3 | 12 s | - | Throws twice as many kunai. | Spinning kunai cut enemies around you, then fly out in a ring. |
| Death Lotus | Dps | ultimate | 65 s | - | Strikes up to 14 enemies. | A flurry of cuts on up to 8 enemies near your cursor. |
| Forbidden Path | Dps | ultimate | 75 s | - | The beast lasts 11 s. | Become a shadow beast for 8 s: it locks onto the strongest enemy near and Fire tears through a five-part area combo. Drains your health. |
| Hundred Paper Cranes | Dps | ultimate | 75 s | - | 130 cranes. | 100 paper cranes swirl round you, then peel off one by one over 3 s and home in on enemies, the healthiest first: 10 each. |
| Oni Mask | Dps | ultimate | 75 s | - | 0.75 s a kill, up to 30 s. | Put on a demon mask for 10 s: 30% faster, 40% more damage and 50% more max health. Each kill adds 0.5 s (a heavy 2 s), up to 25 s. |
| Senbon Seekers | Dps | 1st, choice 5 | 6 s | - | Holds up to 12 needles. | Three poisoned needles circle you and fly at enemies that come close. Stacks to 9. |

### Hemomancer

| Ability | Role | Slot | Cooldown | Cost | Mastery (level 5) | What it does |
|---|---|---|---|---|---|---|
| Blood Shell | Tank | 1st, choice 1 | 9 s | - | The burst also erases enemy bullets within 160 px. | Raise a whirling wall of blood round you and allies that swallows bullets. Press again to drop it. |
| Blood Wall | Tank | 1st, choice 2 | 8 s | 10% of max health | Enemies it throws back take double and are slowed 40%. | Raise a wall of blood in front of you that stops bullets and throws back enemies that get close. |
| Exsanguinate | Tank | 1st, choice 3 | 8 s | 10% of max health | Also slows the enemies it drains by 50% for 2 s. | String up every nearby enemy over your head, wring them out into you, then slam them down round you. |
| Vein Tithe | Tank | ultimate | 75 s | - | Lasts 20 s and costs 25% less. | Your heart binds every enemy on screen at the cost of your health. Press again to crush it: they all burst. |
| Bloodbath | Tank | ultimate | 75 s | - | The pool spreads to 220 px and gives back 35% of the bleed. | Flood the floor with blood that slows and bleeds enemies and heals you. |
| Blood Golem | Tank | ultimate | 80 s | - | Lasts 13 s and each coat left bursts for 30. | Tear the blood off enemies and your own veins into coats, then fight as a giant made of them, risen out of your own pool. |
| Sacrificial Ritual | Tank | ultimate | 90 s | - | The spirit lasts 12 s and each kill gives back 15%. | Kill yourself on a blood sigil and hunt for 10 s as a spirit enemies can't see. Each kill gives back 10% health when you return to your body; no kills, 1 HP. |
| Blood Totem | Tank | 1st, choice 5 | 2 s | 6% of max health | The hands also drain 6 health a second. | Raise a giant hand of blood at your cursor; smaller hands grab and slow every enemy near it. Up to 3 at once. |
| Blood Gift | Healer | 1st, choice 1 | 8 s | 25% of current health | Also heals everyone else within 200 px of them for half as much. | Pay health to heal the most hurt ally twice as much. |
| Blood Freeze | Healer | 1st, choice 2 | 14 s | 25% of max health | Frozen enemies take 25% more damage. | Freeze every enemy near you at a cost of health; enemies that die frozen heal you. |
| Martyr | Healer | 1st, choice 3 | 16 s | 40% of max health | You're invulnerable for 2 s after the sacrifice. | Pay health to revive a downed ally, or ward the most hurt one. |
| Sanguine Rain | Healer | ultimate | 80 s | - | Lasts 14 s and heals 4% a tick. | Rain healing circles that follow your allies. |
| Heartbeat | Healer | ultimate | 80 s | - | The waves hit 40% harder. | Your heart beats three times, each beat costing 8% of your health: a wave of blood bursts 320 px out of you, hitting for 45. Every enemy it kills drops a blood orb. |
| Heart of the Swarm | Healer | ultimate | 80 s | - | Each beat heals 11%. | A giant heart beats at your cursor six times, once every 1.5 s: each beat heals allies within 300 px of it 8% of their health and pulls enemies in. |
| Blood Garden | Healer | ultimate | 80 s | 30% of current health | Fling 16 seeds. | Pay 30% of your health to fling 12 blood seeds around you. Their saplings slow and siphon nearby enemies, then burst into healing orbs. |
| Clot Crystals | Healer | 1st, choice 5 | 18 s | 15% of max health | A 4th crystal. | Grow three blood crystals round you that jerk at enemy bullets and eat them. |
| Arterial Spray | Dps | 1st, choice 1 | 8 s | - | The spray also washes away enemy bullets it touches. | Open a vein: a jet of blood hurts and bleeds everything in front of you. |
| Blood Debt | Dps | 1st, choice 2 | 16 s | - | Kills repay 50% more. | Borrow health to heal on hit, and pay it back with kills. |
| Vein Rush | Dps | 1st, choice 3 | 6 s | 10% of max health | The trail bursts after 1 s for 20 to everything on it. | Press to draw a line of blood, press again to rush along it untouchable, bleeding enemies on the way. |
| Crimson Harvest | Dps | ultimate | 65 s | - | Hold 8 s, and 25% more blood. | Rip blood from every enemy into a ball, then throw it as a huge blast. |
| Blood Ravager | Dps | ultimate | 70 s | - | Lasts 12 s. | Ride a giant spider of blood for 9 s: run fast and trample, and every click drives a leg through an enemy nearby. |
| Blood Boil | Dps | ultimate | 70 s | - | Up to +90% damage at full boil. | Your health drains for 10 s; the lower it gets, the faster you move and fire and the harder you hit. Press again to end it. |
| Blood Ritual | Dps | ultimate | 80 s | - | The portal stays open 10 s and pours out 50 imps. | Bleed a pentagram onto the floor that tears open and floods out blood imps to claw and taunt enemies. |
| Thorn Bloom | Dps | 1st, choice 5 | 8 s | 12% of max health | Tendrils jump 5 times. | Burst blood needles all round that chain between enemies; each needle that hits heals you. |

### Engineer

| Ability | Role | Slot | Cooldown | Cost | Mastery (level 5) | What it does |
|---|---|---|---|---|---|---|
| Vector Wall | Tank | 1st, choice 1 | 10 s | - | Seven tiles, and it lasts 12 s. | Draw a wall that stops enemy shots. |
| Bastion | Tank | ultimate | 75 s | - | No gaps for the first 3 s, and it lasts 14 s. | Raise a ring of walls around you with gaps to shoot through. |
| Med Pylon | Healer | 1st, choice 1 | 6 s | - | Its laser heals 50% more. | Plant a pylon that holds a heal laser on a hurt teammate it can see. |
| Safe Room | Healer | ultimate | 80 s | - | It cuts damage taken by 45%. | Open a safe room behind a door for a minute: it heals and protects everyone inside, with 3 Medkits on the floor. |
| Drag Pylon | Dps | 1st, choice 1 | 6 s | - | Its field is 40% wider. | Plant a pylon whose field slows enemies. |
| Breach | Dps | ultimate | 70 s | - | The blast is twice as wide. | Smash a wall to open a random room with loot or an ambush. |

### Arcanist

| Ability | Role | Slot | Cooldown | Cost | Mastery (level 5) | What it does |
|---|---|---|---|---|---|---|
| Kinetic Grasp | Tank | 1st, choice 1 | 12 s | - | Lifts 5, and the burst reaches 90 px. | Lift up to 4 enemies at your cursor into a knot that shields you until they die or you throw it; it bursts where it lands. |
| Grand Sigil | Tank | ultimate | 75 s | - | It lasts 12 s. | A rune circle around you slows enemies, binds each one inside in a rune glyph for 2.5 s (no moving or shooting) and freezes their bullets, then fires them back. |
| My Domain | Tank | ultimate | 90 s | - | It lasts 8 s, and stored hits land 50% harder. | Stop time in a huge circle around you for 6 s: enemies and their bullets freeze. Hits on frozen enemies are stored and land 25% harder when time starts again; the frozen bullets crumble. |
| Arcane Tether | Healer | 1st, choice 1 | 12 s | - | It heals twice as much. | Pull the ally nearest your cursor to your side, safe and healed. |
| Possess | Healer | 1st, choice 2 | 14 s | - | It lasts 7 s. | Take over the regular enemy nearest your cursor for 5 s and fight with its attack; half its damage heals your most-hurt ally. Your body is left behind as a statue, and enemies ignore you both. |
| Sanctum Sigil | Healer | ultimate | 80 s | - | It lasts 12 s. | A healing circle follows you and its runes burst on enemies. |
| Telekinetic Crush | Dps | 1st, choice 1 | 8.5 s | - | The grip is 40% wider. | Toggle a grip at your cursor that lifts enemies and drags them round, on a force meter. Let go to slam them together, or fling them into walls. |
| Sigil of Ruin | Dps | 1st, choice 2 | 14 s | - | It stores 55%. | Mark the enemy nearest your cursor for 5 s. It stores 40% of the damage it takes, then bursts for that much, and half to the enemies around it. |
| Phase Step | Dps | 1st, choice 3 | 8 s (+1 charges) | - | A 3rd charge. | Blink toward your cursor, untouchable on the way. A rune left where you stood blows up a moment later. |
| Runic Array | Dps | ultimate | 65 s | - | It lasts 9 s. | Open a rune rift behind you that pours homing blades at enemies near your cursor. |

## Enemies

| Enemy | Group | Health | Speed | Radius | Contact | Score | XP | Notes | What it does |
|---|---|---|---|---|---|---|---|---|---|
| Acolyte | Melee | 90 | 120 | 13 | 8 | 14 | 12 | melee | A hooded chaser. Stops just short, raises its sickle over a pale cone, then one wide swing. Step back out of the cone. |
| Ball Lightning | Hidden | 70 | 0 | 15 | 20 | 3 | 2 | melee | The Storm Herald's orbs: they drift at you on the wind, arc to each other and pop into 8 shots. |
| Bile Spitter | Ranged | 50 | 75 | 14 | - | 8 | 9 |  | Lobs a glob of bile where you're heading. Walk out of the ring: it leaves a pool of acid for a few seconds. |
| Blade Dancer | Melee | 70 | 105 | 13 | 14 | 8 | 14 | melee | Shows a long warning line, then lunges down it and leaves blades hanging on the path. Each fires one shot out of each side: never stand beside the line. |
| Bloater | Melee | 90 | 50 | 18 | 20 | 10 | 14 | melee | Zombie: swollen and slow; it bursts into a slowing spore cloud. Pop it at range. |
| Bound Wraith | Melee | 60 | 95 | 12 | 8 | 10 | 9 | melee | Comes as a pair circling near you, joined by a tether that hurts. Kill one and the other brings it back in 3 s, unless you kill both. |
| Brute | Melee | 200 | 62 | 19 | 24 | 15 | 14 | melee | Slow, tough melee bruiser that hits hard (24) when it reaches you. |
| Bumble | Melee | 175 | 62 | 19 | 25 | 10 | 10 | melee | A huge, furry bumblebee. Slow and tough, hits hard when it reaches you. |
| Butcher | Melee | 90 | 125 | 13 | 14 | 6 | 15 | melee | A hooded butcher with a bone mask. Close in, it raises its cleaver and chops a half-circle in front: step out of it. |
| Cage Well | Hidden | 40 | 0 | 11 | - | 5 | 2 | melee | The Singularity's small wells: they ring a player in a shrinking cage. |
| Carcass Bearer | Melee | 60 | 120 | 16 | 8 | 10 | 10 | melee | Carries a side of meat that stops shots and bashes you back. Break it and it drops as a morsel: shoot it or walk over it before a Gnawling eats it. |
| Cell Door | Hidden | 90 | 0 | 16 | - | 4 | 5 | melee, heavy | A Turnkey's cell door, built into the arena's outer wall: its red beacon spins faster as a Rioter is due, then the gate slides open to let it out. It jams shut when its Turnkey dies. |
| Cinder Priest | Ranged | 70 | 80 | 13 | - | 9 | 11 |  | Charges a molten core, then fires one magma bolt straight at you. Wherever it stops, it leaves a pool of lava. Strafe across the line, or parry it. |
| Collapsar | Melee | 220 | 58 | 22 | 20 | 12 | 16 | melee | A slow, dense star that shrinks as it's shot. Killed, it collapses: a short pull, then a ring of 12 shots. Kill it at range. |
| The Colossus | Boss | 6800 | 35 | 54 | - | 600 | 260 | boss | Boss (wave 25): huge stomp rings with one gap, and thrown rocks. |
| Comb Shield | Melee | 60 | 120 | 16 | 8 | 10 | 10 | melee | A bee behind a plate of wax cells that stops shots and bashes you back. Break the cells, or go round it. |
| Corona Priest | Ranged | 45 | 85 | 13 | - | 7 | 10 |  | A sun-cultist. Its halo flares, then bursts into a ring of slow shots: one at you, and a gap beside it. |
| Crawler | Melee | 55 | 95 | 11 | 6 | 8 | 8 | melee | Zombie: scuttles low and grabs you, rooting you in place. Shoot it to break free. |
| Debris | Melee | 22 | 125 | 10 | 9 | 3 | 6 | melee | Tumbling rubble that falls at you on a curving inward spiral, so it's hard to line up. |
| The Duelist | Hidden | 70 | 0 | 30 | - | 0 | 0 |  |  |
| The Devourer | Boss | 6500 | 40 | 50 | - | 900 | 340 | boss | Boss (wave 45), three phases: hungry for morsels (your shots heal it), then swallowing players, then a mouth that heals it from the front. |
| Driller | Melee | 45 | 115 | 12 | 18 | 9 | 9 | melee | Circles in close with a jackhammer, shows a lane, then drills along it. The crack it leaves erupts a moment later: get off the line. |
| The Dual Reaper | Hidden | 5200 | 150 | 58 | - | 500 | 200 | boss | The Twin Reapers fused into one: corner pillars, holes that can trap it, armored to a third of the damage. |
| The Duelist | Boss | 6000 | 80 | 30 | - | 650 | 280 | boss | Boss (wave 30): teleports and leaves decoys that burst unless killed. |
| Dusk Lobber | Ranged | 50 | 80 | 13 | - | 8 | 9 |  | Lobs a ball of night that bursts into a pool of the Umbra's dark: you can barely see inside, and it drains you. Stay in the light. |
| Dust Devil | Melee | 22 | 135 | 10 | 8 | 3 | 6 | melee | A small whirlwind that weaves in at you. Its touch shoves you hard, into whatever is behind you. |
| The Eclipse | Boss | 9000 | 30 | 52 | - | 2000 | 500 | boss | Final boss (wave 50), five phases and Totality: a sun and its moon. Hide in the moon's shadow from the flash, stay in the light, and kill it before the nova. |
| Ember | Melee | 16 | 135 | 9 | 8 | 3 | 6 | melee | A scrap of solar flare that weaves in at you, dropping sparks that hang in the air behind it. |
| Fencer | Melee | 32 | 115 | 11 | 10 | 4 | 7 | melee | A masked foil-fencer that runs in crowds. Close up it shows a short red line, then hops down it: step off the line. |
| Floor Mine | Hidden | 1 | 0 | 8 | - | 0 | 0 | melee, heavy | A Turnkey's mine: arms, then beeps and blows when you step close. Shoot it to blow it on enemies. |
| Gallant | Ranged | 80 | 90 | 14 | 20 | 10 | 12 |  | Salutes with its sword raised, then lunges at you. Parry it perfectly as it arrives and it reels, open to 50% more damage; dodge it and it rakes the spot. |
| Gas Grenadier | Ranged | 50 | 75 | 14 | - | 8 | 9 |  | An officer in olive drab and a gas mask, lobbing tear-gas canisters at you. Step out of the cloud. |
| The Gatekeeper | Hidden | 3000 | 55 | 34 | 25 | 150 | 80 | mini-boss, heavy | Challenge room mini-boss: a ring of shots with a gap, three aimed fans, and a charge along a shown line that ends in a burst. |
| Geomancer | Ranged | 70 | 80 | 13 | - | 9 | 11 |  | Keeps its distance, plants its crystal staff and sends a crack racing at you. It glows, then erupts: step off the line. |
| Gnawling | Melee | 40 | 110 | 11 | 15 | 3 | 7 | melee | A mouth on legs, the Devourer in miniature. Weaves at you in pairs. |
| Gnomon | Melee | 240 | 55 | 22 | 20 | 14 | 20 | melee, heavy | A walking sundial with a sun lantern at its back. The lantern swells, then flashes: the only safe place is the slab's shadow, just to the side of you. |
| Grave Caller | Ranged | 60 | 60 | 14 | - | 12 | 16 |  | Zombie: hangs back and cracks three graves open round you; a Shambler claws out of each. Step out of the ring, then kill it: its risen crumble. |
| Gravedigger | Melee | 140 | 62 | 19 | 20 | 10 | 10 | melee | A cultist brute with a shovel. Slow and tough, hits hard when it reaches you. |
| Graviton | Ranged | 50 | 80 | 14 | - | 8 | 10 |  | Lobs a small gravity well by you every 6 s. For 4 s it drags you in and swallows shots near it. Get clear, or shoot the well. |
| Gravity Well | Hidden | 260 | 160 | 15 | - | 40 | 15 |  | The Singularity's corner wells: they pull your shots into themselves. |
| Grounder | Ranged | 90 | 70 | 15 | - | 9 | 12 |  | A copper shield grounds your shots. Twelve charge it, and it claps a ring back with two gaps. Flank it. |
| Grunt | Ranged | 60 | 85 | 14 | - | 10 | 10 |  | Fires aimed 3-shot spreads. |
| Guard | Hidden | 90 | 125 | 13 | 14 | 6 | 15 | melee | A corrections officer in khaki with a peaked cap and a nightstick. Up close: two swings, then a smash that leaves its stick stuck. From further off it bats Rioters at you. |
| Gulper | Melee | 180 | 58 | 22 | 25 | 12 | 25 | melee | A swollen gut. Its cheeks swell, then it breathes in and pulls you toward its mouth: step out of the cone sideways. |
| Gutworm | Melee | 70 | 110 | 13 | 12 | 9 | 12 | melee | Dives, and a ripple chases you underground. It stops, marks the ground, then erupts with a bite and a ring of shots: get out of the mark. |
| Harlequin | Melee | 240 | 60 | 20 | 25 | 14 | 22 | melee | A heavy two-sworded jester. It marks a line through you and dashes it, vaults to the other arm and dashes across: an X of blades that fire out sideways. Stand in a gap of the X. |
| Heliograph | Ranged | 70 | 75 | 13 | - | 9 | 12 |  | Tilts a sun mirror at you: a line flickers for a second, then becomes a lane of fire. Step off the line. |
| Hive Bomber | Hidden | 30 | 330 | 10 | - | 2 | 0 | melee | The Hive Queen's explosive drones: they fly straight at where you were and blow up. |
| Hive Egg | Hidden | 60 | 0 | 15 | - | 4 | 3 | melee | The Hive Queen's eggs: break them before they hatch into drones. |
| Hive Queen | Boss | 3000 | 40 | 44 | - | 400 | 180 | boss | Boss (wave 10): a hive in three phases — drones and bombers, sealing cells and honey, then a frenzied swarm. |
| Honey Lobber | Ranged | 50 | 75 | 14 | - | 8 | 9 |  | Lobs honey at you. A ring marks the spot; the puddle slows whoever stands in it. |
| Hook Thrower | Melee | 55 | 80 | 14 | - | 9 | 10 | melee | Shows a line, then throws a meat hook down it. A hit hurts and reels you in: sidestep the line, or shoot the chain. |
| Hornet | Melee | 45 | 115 | 12 | 18 | 9 | 9 | melee | Circles in close, flashes a red lane, then darts along it. |
| Implosion | Hidden | 1000000 | 0 | 10 | - | 0 | 0 | melee | What a Collapsar leaves when killed: it pulls players in, then bursts into a ring of shots. |
| Iron Ball | Hidden | 45 | 0 | 17 | - | 0 | 0 | melee, heavy | The Warden drops one beside each player as every phase starts. Its shackle snaps onto you and you drag it, slowed, until it's shot apart. |
| Lamplighter | Ranged | 55 | 70 | 13 | - | 10 | 10 |  | Plants its feet, its lantern flares and gold lines show the volley: three lines at you, then a four-way cross. |
| Lens | Melee | 90 | 70 | 14 | 12 | 9 | 11 | melee | Carries a gravity lens in front of it. Shots into its face curve round it and away; it turns slowly, so hit it from the side. |
| The Lich | Boss | 5000 | 45 | 36 | - | 700 | 300 | boss | Boss (wave 35): immune while its phylactery stands; raises skeletons. |
| Lineman | Ranged | 60 | 85 | 13 | - | 8 | 11 |  | Hooks a player with a charge. When it runs out it jumps to every ally nearby. The marked player walks away from the team. |
| Lunger | Melee | 45 | 95 | 12 | 18 | 12 | 12 | melee | Circles in close, flashes a pink line, then leaps along it. |
| Marshal | Ranged | 55 | 75 | 14 | - | 8 | 9 |  | The duel's referee: raises its baton and draws a gold circle round you. For 4 s you can't leave it, and leaning on the edge hurts: fight in the middle. |
| Maw Priest | Ranged | 90 | 80 | 14 | - | 10 | 12 |  | Wears the Devourer's jaw: shots into its maw heal it, shots in its back do more. It turns slowly: circle it. |
| Mender | Ranged | 50 | 65 | 12 | - | 10 | 14 |  | Zombie: heals the horde round it and makes the dead rise faster. Kill it first. |
| Moonward | Melee | 100 | 70 | 14 | 12 | 9 | 11 | melee | A pale knight with a small moon circling it. The moon swallows any shot it touches: fire when it swings round the back. |
| Morsel | Hidden | 60 | 0 | 14 | - | 0 | 0 |  | Food the Devourer spits out and crawls over to eat: shoot it or step on it first. |
| Mortar | Ranged | 80 | 40 | 16 | - | 20 | 18 |  | Lobs bombs at where you stand; they burst into a ring on landing. |
| Mourner | Ranged | 80 | 60 | 15 | - | 12 | 12 |  | Stands still and weeps a twin spiral, one arm each way, then rests. Push in while it rests. |
| Mummer | Melee | 40 | 150 | 11 | 14 | 9 | 10 | melee | A masked player that blinks and becomes three. They circle you and all fire, but only the real one's shots are solid; the copies' are hollow rings. Find the real one. |
| Mummer | Hidden | 1 | 0 | 11 | - | 0 | 0 | melee | One of a Mummer's two copies: its shots are hollow rings that pass through you. It vanishes when its time is up. |
| Needler | Ranged | 70 | 70 | 15 | - | 9 | 9 |  | Hovers and strafes, locks on, then fires one white needle at a time: seven shots, then a long reload. |
| Nova | Melee | 40 | 230 | 9 | 10 | 8 | 10 | melee | A small unstable star. Close in it lights a 3 s fuse, then goes nova. While lit it takes 50% more damage: burst it or back off. |
| Orbiter | Ranged | 60 | 95 | 12 | - | 8 | 11 |  | Circles you with three orbs turning round it. One flares, then it slings that orb straight at you, fast. |
| Parrier | Melee | 60 | 110 | 15 | 8 | 10 | 10 | melee | On guard behind a main-gauche: shots into its front are parried straight back at you, and it bashes you away. It turns slowly: get behind it. |
| Phylactery | Hidden | 600 | 0 | 18 | - | 50 | 0 | heavy | The Lich's soul jar: the Lich can't be hurt while it stands, so break it first. |
| Pulsar | Ranged | 70 | 75 | 13 | - | 9 | 12 |  | A spinning neutron star. Its two beams flicker for a second, then switch on and sweep a quarter turn. Walk with the sweep. |
| Pylon | Ranged | 55 | 110 | 12 | - | 5 | 7 |  | Comes in pairs that plant either side of you. The arc between them flickers, then fires. Step off the line, or kill one. |
| Quarryman | Melee | 90 | 125 | 13 | 14 | 6 | 15 | melee | A quarry worker with a hard hat, a headlamp and a pickaxe. Walks straight at you. |
| Reaper of Dawn | Hidden | 2600 | 95 | 34 | - | 250 | 100 | boss | The Twin Reapers' second half: fights alongside the Reaper of Dusk, then fuses with it into the Dual Reaper. |
| Reaper of Dusk | Boss | 2600 | 95 | 34 | - | 250 | 100 | boss | Boss pair (wave 15): a tether sweep, then they fuse into the Dual Reaper (pillars, holes), then split for a finale. |
| Reaper Pillar | Hidden | 120 | 0 | 24 | - | 5 | 4 | melee | The Dual Reaper's corner pillars: each one killed leaves a hole that can trap it. |
| Riot Captain | Hidden | 3000 | 70 | 30 | 20 | 150 | 80 | mini-boss, heavy | The Warden's mini-boss: a tower shield blocks the front. Bait its shield charge into a wall to daze it; it also fires buckshot, lobs tear gas and whistles for Taser Guards. |
| Rioter | Hidden | 40 | 110 | 12 | 15 | 3 | 7 | melee | A prisoner in an orange jumpsuit throwing cuffed punches. Some drag a ball and chain and run slower. |
| Riot Shield | Melee | 60 | 120 | 16 | 8 | 10 | 10 | melee | An officer in steel-blue riot gear behind a tall shield that bashes you back. Go round it, or break the shield: then it falls fast. |
| Rock Hurler | Ranged | 50 | 75 | 14 | - | 8 | 9 |  | Lobs a boulder where you're heading. Walk out of the ring: it lands hard, bursts into shards and leaves a rubble pile that stops shots. |
| Room Turret | Hidden | 40 | 0 | 26 | - | 0 | 0 | melee, heavy | A turret set into a room's wall (its hidden stand-in, so every weapon can hit it). Shoots the nearest player it sees; wreck it for a few coins. |
| Rubble | Melee | 40 | 110 | 12 | 15 | 3 | 7 | melee | A fist-sized chunk of the Colossus that rolls at you, weaving, in pairs. |
| Runner | Melee | 28 | 175 | 10 | 10 | 5 | 5 | melee | Zombie: frail but faster than you walk, in packs of three. Turn and shoot. |
| Scythe Wraith | Melee | 75 | 85 | 14 | 18 | 12 | 11 | melee | Marks a long line through you, then dashes along it and reaps both sides of its path. Leave the line sideways. |
| Second | Ranged | 45 | 70 | 13 | - | 9 | 9 |  | Hangs back, glints gold, then throws an aimed fan of five daggers. Slip between them. |
| Security Camera | Hidden | 6 | 0 | 15 | - | 10 | 8 | melee, heavy | A dome camera in a room's corner sweeping a light. Caught in it for a moment, you set off the alarm and it calls enemies in; shoot it down (six hits) and it still calls a couple. |
| Security Guard | Ranged | 45 | 70 | 15 | - | 9 | 9 |  | An officer in navy with a service pistol. Strafes, locks on and fires one tracer round at a time: seven shots, then a long reload. Sidestep the lane, or rush it while it reloads. |
| Shackle Trap | Hidden | 1 | 0 | 9 | - | 0 | 0 | melee, heavy | A Turnkey's shackle: arms, then snaps shut on the first player over it and holds them a moment. Shoot it to break it. |
| Shade | Late | 90 | 90 | 13 | - | 25 | 22 |  | A shrouded wraith: fades to smoke, shows a ring where it will land, appears and fires. |
| Shadow | Hidden | 1800 | 190 | 16 | - | 60 | 40 |  | Mirror Match: a dark copy of a player, with their class and their way of fighting. It sidesteps every few seconds. |
| Shambler | Melee | 70 | 70 | 14 | 18 | 8 | 10 | melee | Zombie: a wide, slow lurcher that hits hard. Don't get cornered. |
| Shard | Ranged | 25 | 130 | 8 | - | 5 | 4 |  | Tiny and fast. Comes from the Hive Queen and Splitting elites. |
| Shielder | Ranged | 140 | 60 | 17 | - | 25 | 22 |  | A front shield blocks shots and swings. It turns slowly: flank it. |
| Shiv | Melee | 45 | 115 | 12 | 18 | 9 | 9 | melee | A prisoner with a taped shank: hooded, or shirtless with one in each hand. Circles in close, flashes a line, then lunges along it. |
| Shrieker | Ranged | 40 | 80 | 11 | - | 10 | 12 |  | Zombie: hangs back and screams, sending the horde round it into a frenzy. Silence it. |
| Sickle | Ranged | 60 | 90 | 13 | - | 9 | 11 |  | Throws a crescent blade that loops out through you and comes back round to it. Dodge it twice. |
| The Singularity | Boss | 3600 | 0 | 40 | - | 500 | 220 | boss | Boss (wave 20): corner gravity wells, pull, lasers and shrinking cages. |
| Singularity Shard | Hidden | 1000000 | 0 | 20 | - | 0 | 0 | melee | The Singularity's Split: shards that orbit and fire; damage to them goes to the core. |
| Slab Bearer | Melee | 60 | 120 | 16 | 8 | 10 | 10 | melee | Carries a quarried slab that stops shots and bashes you back. Break the slab and it drops it as cover for a few seconds; then the bearer falls fast. |
| Small Well | Hidden | 30 | 0 | 11 | - | 1 | 3 | melee | Lobbed by a Graviton: for a few seconds it drags you toward it and bends your shots into it. |
| Sniper | Ranged | 50 | 95 | 12 | - | 15 | 14 |  | Fast, accurate shots from far away. |
| Soldier | Melee | 90 | 125 | 13 | 14 | 6 | 15 | melee | An armoured bee that rushes straight at you, jaws snapping. |
| Spawn Portal | Hidden | 200 | 0 | 30 | - | 30 | 20 | melee, heavy | A burst of the wave comes through it. Shoot it closed before it empties to cancel the rest; it drops vectors for each one it held. |
| Spinner | Ranged | 150 | 35 | 18 | - | 25 | 22 |  | Wanders and sprays spirals in bursts; it spins up while bursting. |
| Spitter | Ranged | 45 | 60 | 12 | - | 8 | 9 |  | Zombie: hangs back and lobs globs that leave burning, slowing acid. Keep moving. |
| Squall Gunner | Ranged | 45 | 85 | 13 | - | 7 | 10 |  | Carries its own gust: it aims three shots upwind of you, and they curve back onto you. Dodge against the curve. |
| Stinger | Ranged | 105 | 80 | 13 | - | 9 | 11 |  | Keeps its distance, charges a venom lance and fires one barbed dart that stuns you. Strafe across the line, or parry it. |
| Stomper | Melee | 180 | 58 | 21 | 25 | 12 | 20 | melee | A slab-shouldered stone brute. Every few seconds it lifts a foot and stomps out a small ring of push blocks with one green gap: step into the gap. |
| Stormcaller | Ranged | 50 | 80 | 13 | - | 8 | 11 |  | Raises its staff and calls lightning on you: a ring fills under you, then the strike. Step out of the ring. |
| Storm Herald | Boss | 6000 | 55 | 40 | - | 800 | 320 | boss | Boss (wave 40), three phases: a gathering storm (strikes, lightning rods), a gale that pushes you and bends bullets, then a supercell that marks one player at a time. |
| Swarmer | Melee | 14 | 115 | 9 | 6 | 3 | 3 | melee | The simplest melee rusher: a white chomper with no eyes that walks straight at you. Weak alone, and it comes in packs. |
| Taser Guard | Ranged | 70 | 80 | 13 | - | 9 | 11 |  | An officer in slate with a hi-vis band. Keeps its distance, charges its taser and fires a white Fork Bolt that stuns you. Dodge the bolt, or parry it. |
| Thug | Melee | 175 | 62 | 19 | 25 | 10 | 10 | melee | A hunched prisoner brute with giant taped fists. Slow and tough, hits hard when it reaches you. From mid range it braces and charges, twice if it misses: bait it into a wall. It throws Rioters at you too: hurt it and it drops them. The closer it is to death, the faster and tougher it gets. |
| Thunderhead | Melee | 220 | 55 | 24 | 20 | 12 | 20 | melee, heavy | A slow, heavy storm cloud. As it rolls at you it drops a row of strikes ahead of it. Sidestep the row. |
| Turnkey | Ranged | 70 | 160 | 13 | 6 | 12 | 16 | melee | A prison janitor with a ring of keys. Runs from you, stops to plant mines, shackle traps and wet floors, and builds Cell Doors that let Rioters out. Corner it while it works. |
| Void Acolyte | Ranged | 45 | 85 | 13 | - | 7 | 10 |  | A void cultist. Fires three slow orbs: the outer two bend in and meet where you stand. Step forward or back, not sideways. |
| The Warden | Boss | 2400 | 45 | 46 | - | 300 | 150 | boss | Boss (wave 5): a prison riot in three phases — searchlight, gates and gas, then rioters. |
| White Dwarf | Melee | 40 | 230 | 9 | 10 | 8 | 10 | melee | A small hot star that darts in, flashes white, then shoves you back and turns your shots near it round at you. Stop shooting when it flashes. |
| Wisp | Melee | 14 | 120 | 9 | 6 | 3 | 3 | melee | A soul flame that drifts straight at you in a loose pack and burns on touch. Thin them before they reach you. |
| Worker | Melee | 40 | 110 | 12 | 15 | 3 | 7 | melee | A small, quick worker bee that weaves at you, in loose pairs. |

# Card abilities rework

**Status: built.** The owner's picks are in the game; the other option of each stays a mockup.

Picked: `livewire`, `redhot`, `quake`, `pinwheel`, `gundog`, `taser`, `sting`, `pair`, `fists`, `encore`, `ribcage`, `javelins`, `maw`, `blacksun`. For `quake` the owner asked for the digital ripple of the other slams in place of the heaving slabs.

- **Rules:** `Core/CardMoves.cs` (the one effect kind for their looks, the Stun Gun's wires) and each ability's own file.
- **Looks, sounds and feel (3D view):** `Game/Views/Models/CardPlainMoves.cs` (the five very rare cards), `CardBossMoves.cs` (the nine boss cards), `CardFx.cs` (shared pieces of light and stone). Flat, or with effects off, they look as they did.
- **The body's moves:** `CgMoves` (`SharedCasts.cs`), for every class; Red Hot's strikes (by weapon) and Stone Fists' punches are `CfClipOf`.

See them: `soldier.sh "<name>|Dps/BurstSmg|press:<AbilityId>|aim=0,zoom=2.8,foes=90,reach=140,total=130"` (the real key press). The mockups: `Tools/Preview/healmock.sh 1 <id> ...` (`ShotCardMock.cs` and the three files beside it; preview only).

## What's in

The 14 abilities a player gets only from an upgrade card. The class 1st abilities that also turn up as cards are left out: they are reworked with their class.

Every option keeps the ability's one job, its key and its cooldown. The numbers are today's unless the table says otherwise; changed ones are first guesses. What's new is how it looks and how the body moves. Heavies and bosses take the damage but aren't thrown, carried or pinned.

## Very rare cards

| Ability | Today | Option | What you see |
|---|---|---|---|
| Blink | 7 s; teleport up to 300 px to the cursor | `livewire` Live Wire | you turn into lightning, race through them and are struck down behind them |
| | | `doors` Two Doors | you kick a door open in the air, go in one and come out of the other; both slam to splinters |
| Overdrive | 18 s; double fire rate for 5 s | `redhot` Red Hot | you rack the gun three times until it glows; every shot leaves red hot, and it smokes after |
| | | `sidearms` Side Arms | two arms of light with guns of their own fire along with you; their shots are the doubled rate |
| Shockwave | 14 s; shoves everyone near 120 px, erases bullets | `quake` Quake | you leap and punch the floor: its slabs heave up in a ring that rolls out |
| | | `thunderclap` Thunderclap | you breathe the air in and clap: the clap rolls out and pops every bullet |
| Starburst | 9 s; a ring of 24 shots, 22 damage each | `pinwheel` Pinwheel | you spin in the air and stars fly off both hands |
| | | `pocketstar` Pocket Star | you toss up a little star; it swells and bursts into the 24 |
| Turret | 20 s; a turret for 10 s | `suitcase` Suitcase | you throw down a suitcase and boot it: it folds out into the turret |
| | | `gundog` Gun Dog | you whistle, and a turret on four legs runs up, keeps beside you and shoots (the only change of rule: it follows you) |

## Boss cards

| Ability (boss) | Today | Option | What you see |
|---|---|---|---|
| Stun Gun (Warden) | 14 s; 6 shots, 15 damage, 1.5 s stun | `taser` Taser | six barbs on wires, then you throw the switch and all six light up at once |
| | | `cuffs` Cuffs | six electric cuffs snap shut round them and chain them to the floor |
| Royal Dive (Hive Queen) | 12 s; 120 damage in 110 px, honey for 4 s | `sting` Queen's Sting | her wings lift you, her sting grows under you and you drive it into the floor; honey splashes up |
| | | `swarm` Carried | a swarm picks you up, carries you over and throws you down |
| Scythe Throw (the Reapers) | 9 s; out and back through everyone | `moon` Harvest Moon | one golden scythe, far bigger than you, out and home again |
| | | `pair` Dusk and Dawn | both Reapers' scythes at once, on two loops that cross |
| Meteor Call (Colossus) | 16 s; 3 hits of 70 in 70 px, pillars for 6 s | `fists` Stone Fists | you punch the floor and a stone fist punches up out of it under them, three times; the fists are the pillars |
| | | `haul` Haul | you hook three meteors with chains and drag them down; they stay as the pillars |
| Salute (Duelist) | 10 s; a lunge of 150, 40 to those beside | `encore` Encore | five violet doubles salute and lunge through from every side, and you last; the damage is shared out over the six |
| | | `curtain` Curtain Call | one step through them, a bow, and then every cut lands at once in rose petals |
| Bone Prison (Lich) | 14 s; 110 px for 4 s, 15 every 0.5 s | `ribcage` Ribcage | giant ribs rise round them, shut and squeeze |
| | | `grip` The Grip | a giant skeleton hand closes on them as your own fist does |
| Rod Cage (Storm Herald) | 3 charges, 5 s each; 25 every 0.4 s inside, 12 s | `javelins` Javelins | you throw each rod in like a javelin; the third turns the fence live |
| | | `strikes` Called Down | each rod is struck into the floor by lightning; the sides are curtains of it |
| Swallow (Devourer) | 14 s; eats bullets for 0.8 s, spits back 12 a bullet | `maw` Maw | the Devourer's own mouth opens in front of you, breathes every shot in and spits them out as bile |
| | | `belly` Bellyful | you swallow them yourself: your belly swells, and the spit knocks you back |
| Totality (Eclipse) | 25 s; 4 s unseen, +50% damage | `blacksun` Black Sun | a black sun opens over you; nobody can tell where you are, and your shots burn red |
| | | `nightcloak` Night Cloak | you put the dark on as a cloak, walk straight past them, and open fire from behind |

## What changed in the rules

Cooldowns, damage and reach are as they were, unless it says so here.

| Ability | Now |
|---|---|
| Shockwave | lands 0.3 s after the press, where you are by then; nothing touches you from the press to 0.1 s after it |
| Starburst | the 24 (48) leave over 0.6 s, from where you are as each goes |
| Turret | drops in beside you, follows at your heel once up (Brood Mother's turrets still stand); it shoots from 0.5 s on |
| Stun Gun | the stun comes when you stop shooting (0.9 s; 0.45 s after the last barb), for everyone wired at once |
| Scythe Throw | two scythes, each cutting an enemy once (45), where one cut out (45) and back (45) |
| Meteor Call | the fists come 0.62 s after the press, then every 0.45 s (mastered 0.3 s); the meteors came after 1 s, every 0.25 s |
| Salute | five strikes of 15 from 0.05 s on, then your own 75 as you dash 0.34 s after the press; 150 in all, as before |

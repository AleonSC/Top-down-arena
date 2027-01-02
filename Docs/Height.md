# Height: launching and low cover

Status: **built**: launching (`Core/Launch.cs`, protocol 630, suite `launch`) and low cover, in the game **low walls** (`Core/LowWalls.cs`, protocol 631, suite `lowwalls`). The looks they build on are: bodies rise in the 3D view (`PvAloft`), get thrown
and hit walls (`Bodies.cs`), and dodge with a move of their own (`DodgeLook.cs`).

**No jump button, and no shots at different heights.** From this camera you can't judge either, and dodging bullets has to stay readable. The game stays
flat underneath: "in the air" is a state an enemy is in for a moment, "low" is a property a wall has.

## Launching

A heavy finisher throws enemies in the air. While one is up, **any** teammate's hit does more. Today only the Blood Brawler can, and only for itself.

| Rule | As built |
|---|---|
| Who launches | One move each: **Warhammer** the Upswing (the Slam then drives them back down) · **Greatsword** Skyrip (the Cartwheel and the Crater then catch them in the air: about 10% more damage over the whole chain) · **Quarterstaff** Lantern Slam · **Arc Knuckles** the Rising Uppercut (you go up with them) · **Implosion** the fourth press's blast, and its Alt, Dead Weight (they hang till it falls, and its slam has no +25%) · **Spirit Fan** the Lift (its Downburst catches them in the air) and the Great Fan · **Sanguine Orb** the Spike and the Crimson Maw's throw · **Gore Mortar** the Heart's burst and the Red Leap's landing · **Leech Tendrils** the Thresher (whoever it holds is up, and the drive throws them) and Swallow Whole's landing · **Exsanguinate** whoever it strings up (the drain itself has no +25%) · **Vein Tether** a full Heartline's burst, and whoever the Lamprey lets go · **Blood Brawler** Uppercut and Double Rise, as now · the Tank Soldier's **Deployable Cover** (each plate coming up; a march may catch them again) |
| Time in the air | **0.7 s** (Skyrip 1 s, so the Crater reaches them), stunned (it can't move, shoot or hurt you by touch) |
| Follow-up | **+25% damage** from anyone (the Blood Brawler's number now). A small "airborne" mark over it, and one clear sound |
| Can't be launched | Heavies, bosses and what never moves (eggs, wells, portals): they take the hit and stay down |
| No endless juggling | Once it lands, 1.5 s before it can go up again. Two launchers can't chain one enemy; a string that launches twice (Blood Brawler) still does, and the Spirit Fan's Lift throws them up every chain |
| In the air | Floor fire and pits don't reach it (shoved over a pit, it falls in as it lands), and a shove carries it over a low wall |
| Bots | Shoot a launched enemy first if it's in range |

Later, if it's fun: a card that slams a launched enemy down in a blast, and explosions (barrels, grenades) that launch.

The time left in the air is in the enemy snapshot, so every screen draws the same rise.

**Walls (owner, Dec 26):** shoving an enemy into a wall inside the arena hurts it as the arena's edge does (6 + 0.12 per px of push left, 40 at most; `KnockWall`,
`Core/Knock.cs`). One that only grazes the wall slides on along it.

## Low walls

Waist-high walls. You see over them, fight across them and vault them.

| Rule | As built |
|---|---|
| Shots | Stops straight shots, both ways. **Shoot from right behind it (60 px) and yours go over**; the same for enemies, who come up to it to shoot. Rail beams bounce off it like a wall |
| Over it | Lobbed shots (grenades, boulders, mortars, medkits), melee swings, blasts and the other beams, leaps, launched enemies, minions that fly |
| Sight | Doesn't hide anything: no fog behind it, and auto-aim sees over it |
| Walking | Blocks everyone |
| **Vault** | Dodge into it and you go over it and land on the far side. No wall kick off it. Bots vault too |
| Enemies | Regular ones climb over after 0.4 s. Heavies, mini-bosses and bosses smash through, and the piece is gone until the next wave. Shoved into one, an enemy is hurt as by a wall |
| Size | Half a floor square thick (25 cell units, 36 px in the world) and 1 to 4 squares long, so a Dodge (95 px) always clears it |
| Where | The **LOW WALL** tool in the Cell Editor (3), next to WALL. Only you place them; no built room has one |

**Not the same as:** a crate (stops enemy shots only, and breaks), Deployable Cover (yours, breaks), a wall (stops everything).

Which pieces are smashed goes to every player with the layout.

## Steps

1. **Launching**: the shared rule and its snapshot field, Warhammer and Greatsword, the mark and sound. **Done.**
2. The other launchers, and bots. **Done.**
3. **Low walls**: the piece, shots and walking, the look in both views, the Cell Editor tool. **Done.**
4. Vaulting, enemies climbing and smashing, bots. **Done.**


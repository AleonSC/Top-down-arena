# Height: launching and low cover

Status: **plan, waiting for the owner's OK** (nothing here is built). The looks it builds on are: bodies rise in the 3D view (`PvAloft`), get thrown
and hit walls (`Bodies.cs`), and dodge with a move of their own (`DodgeLook.cs`).

**No jump button, and no shots at different heights.** From this camera you can't judge either, and dodging bullets has to stay readable. The game stays
flat underneath: "in the air" is a state an enemy is in for a moment, "low" is a property a wall has.

## Launching

A heavy finisher throws enemies in the air. While one is up, **any** teammate's hit does more. Today only the Blood Brawler can, and only for itself.

| Rule | Proposal |
|---|---|
| Who launches | One move each: **Warhammer** full-charge slam · **Greatsword** Full Moon (Eclipse then catches them in the air) · **Quarterstaff** Lantern Slam · **Arc Knuckles** the last blow of a chain · **Blood Brawler** Uppercut and Double Rise, as now |
| Time in the air | **0.7 s**, stunned (it can't move, shoot or hurt you by touch) |
| Follow-up | **+25% damage** from anyone (the Blood Brawler's number now). A small "airborne" mark over it, and one clear sound |
| Can't be launched | Heavies and bosses: they take the hit and stay down (as now) |
| No endless juggling | Once it lands, 1.5 s before it can go up again. Two launchers can't chain one enemy; a string that launches twice (Blood Brawler) still does |
| In the air | Floor hazards don't touch it, and a shove carries it over low cover |
| Bots | Shoot a launched enemy first if it's in range |

Later, if it's fun: a card that slams a launched enemy down in a blast, and explosions (barrels, grenades) that launch.

**Cost:** the time left in the air goes in the enemy snapshot, so every screen draws the same rise (now it's guessed from the Blood Brawler's effect).
**One protocol bump.** Suites: a new `launch`, plus `core`.

## Low cover

Waist-high walls. You see over them, fight across them and vault them.

| Rule | Proposal |
|---|---|
| Shots | Stops straight shots, both ways. **Shoot from right behind it (60 px) and yours go over**; the same for enemies, so walk round it or lob |
| Over it | Lobbed shots (grenades, boulders, mortars, medkits), melee swings, leaps, launched enemies, minions that fly |
| Sight | Doesn't hide anything: no fog behind it, and auto-aim sees over it |
| Walking | Blocks everyone |
| **Vault** | Dodge into it and you go over it and land on the far side, still untouchable for the dodge. No wall kick off it |
| Enemies | Small ones climb over after 0.4 s. Heavies and bosses smash through, and the piece is gone for the wave |
| Size | Half a floor square thick (25 px) and 1 to 4 squares long, so a Dodge (95 px) always clears it |
| Where | A **Low wall** tool in the Cell Editor, next to WALL. Only you place them; no built room changes |

**Not the same as:** a crate (stops enemy shots only, and breaks), Deployable Cover (yours, breaks), a wall (stops everything).

**Cost:** which pieces are smashed goes to every player. **One protocol bump** (shared with launching if they're built together). Touches
`LayoutRules.SolidStops`, steering, `Dodge.cs`, the Cell Editor and both views. Suites: a new `lowcover`, plus `core`.

## Steps

1. **Launching**: the shared rule and its snapshot field, Warhammer and Greatsword, the mark and sound.
2. The other launchers, and bots.
3. **Low cover**: the piece, shots and walking, the look in both views, the Cell Editor tool.
4. Vaulting, enemies climbing and smashing, bots.

Launching first: it's smaller, needs no new rooms, and most of its look is already in.

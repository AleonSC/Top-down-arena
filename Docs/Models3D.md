# Detailed 3D models (design)

**Models are made in Blender now (since Dec 24): `Docs/BlenderModels.md`.** This page is the kit that draws them, and the older figures built in code.

Status: **all steps built (Dec 23)**: the kit, the Neon finish (the owner's pick: "use neon for all, fix the speed
first"), the speed, every regular enemy (91), every boss, the players, every minion (54), the map's turrets, props, pickups, fixtures,
weapons, zones and deployables. The 3D view only at first; since the visual audit (Dec 24) enemies, minions, props and fixtures stand as these figures in first person too (`MsFigures`). Top-down stays as it is.

## Goal

The 3D view's models more detailed and refined, and every enemy a real figure instead of its top-down drawing raised.

## The kit (`Game/Views/Models/Sculpt.cs`)

- Round, jointed and draped solids lit corner by corner, drawn with the older boxes and cylinders (Solids.cs).
- Finish (`msFinish`): 0 Facet, 1 Smooth, 2 Neon (Smooth with a lit edge in the enemy's own colour). **Neon is the owner's pick (Dec 23).**
- Figures walk, wind up and strike from the same state as the top-down look; a weapon reaches exactly as far as its hit.
- Curves get fewer sides and specks are left out the smaller a figure is on screen.
- The edge is a thin ribbon out from each solid's outline, under the whole figure.
- Speed: a small figure is built every 2 to 6 frames, the more of them the fewer, and drawn from its kept triangles in between
  (`MsAgain`; a new phase, a hit flash or a turn builds it at once), and drops the triangles nearer ones cover (`MsHidden`).
  In the mono preview (`DRAWPERF`) Neon went from +13 to +23 ms a frame over the raised drawings with 24 enemies to about
  +5 ms, and +9 ms with 64 (measured before the walk).
- On a graphics card (the usual way) the card poses, lights and hides instead, for every model drawn with the kit: Docs/ViewGpu.md, "A new model".
- A figure walks by the ground it covers (`MsStep`), so its feet don't slide. Its warnings lie flat on the floor under it
  (`MsLook.Tells`); winding up, all of it goes white-hot.

## Made in Blender (`Tools/Blender`)

The whole Warden's faction (the Thug, the Riot Captain, the Riot Shield, the Guard with its Sergeant, the Rioter with its Ball and Chain and both kinds of Shiv, Dec 24;
the Security Guard, the Taser Guard, the Gas Grenadier and the Turnkey, Dec 25; the owner's asks) is modelled, rigged and animated in Blender; the game draws their meshes with the kit's light, edge and kept triangles
(`FigureMesh.cs`), and each one's `...Model.cs` picks the clip and colours the materials.

- **To change it:** open `Tools/Blender/Thug.blend`, edit, save, then `blender -b Tools/Blender/Thug.blend -P Tools/Blender/export.py`
  (or `pip install bpy numpy pillow` and `python Tools/Blender/export.py Tools/Blender/Thug.blend`). `thug.py` built the file: running it again overwrites edits.
- **In the file:** one armature (two bones a vertex at most); collections `... LOD0/1/2` (close up, mid-size, far off: about 7,750, 3,250
  and 950 triangles for the Thug, 11,050, 5,050 and 1,800 for the Riot Captain, 8,950, 3,700 and 850 for the Riot Shield; the last two are switched off in the view); materials by name, coloured by the game (`N00`-`N16`: the bars of the
  inmate number); a `Shade` colour with the soft shadows; clips on one timeline between markers (`Walk loop` ... `Walk end`).
- **Which level is drawn** (its height on the screen; `FigureDraw`): posed on the graphics card LOD0 from 80 px and LOD1 under that; without it LOD0 from 240 px, LOD1 from 80, one in between from 45, LOD2 under that. At 1080p and the usual
  zoom a mob is 40 to 80 px tall and the Riot Captain about 120. `export.py` makes the in-between one from LOD1 (`lighter`: big pieces cut to 42% of their triangles, small ones to
  70%, a shield and a ball kept whole), but takes a piece from the file's `... LOD1.5` collection where there is one: 1,341 triangles for the Guard, 2,073 Rioter, 949 Shiv, 1,077 Twin Shanks, 1,555 Thug, 2,038 Riot Shield, 2,693 Riot Captain, 1,524 Security Guard, 1,863 Taser Guard, 1,385 Gas Grenadier, 1,429 Turnkey.
- **What they cost** (preview's CPU, 1080p, usual zoom, Dec 24): a fight with 40 of the Warden's faction draws in 29 ms, 38 before the in-between level and the rest of that change, 24 with the old
  figures built in code. A small figure keeps its pose 2 to 6 frames (`MsAgain`), and a mob turning at once takes turns to be made anew. Building and sorting triangles costs most, so watch LOD1 (under about 3,000).
- **Sizes:** 1 game unit is 4 cm, so it stands about 2 m; it faces -Y.
- **Another figure:** a .blend laid out the same way (`figure.py` has the shared arms, posing, rig and clips; `riot_captain.py` is the fuller example: a coat, a prop in each hand, a shield on its own bone), `export.py`, and an `Ms...` method like `MsThug` in the enemy's `MsAdd` line.
- **From the lineup:** `Tools/Blender/WardenLineup` has the whole Warden's faction as detailed models (Dec 24), one pose each. `guard.py`, `rioter.py`, `shiv.py`, `security_guard.py`, `taser_guard.py`, `gas_grenadier.py` and `turnkey.py` take
  theirs from it: `prisonfolk.py` stands its sculpted parts at rest with the arms out, cuts away what the next piece covers, brings each down to a set number of triangles, and
  has the skeleton, the poses (`stand`: where the hands and feet go) and the run they share. Triangles close up, mid-size and far off: about 7,700, 2,300 and
  540 (Guard), 7,200, 2,400 and 470 (Rioter), 5,500, 1,750 and 510 (Shiv), 6,600, 1,950 and 530 (Twin Shanks), 8,100, 2,550 and 600 (Security Guard), 8,400, 2,650 and 740 (Taser Guard), 7,650, 2,350 and 600 (Gas Grenadier),
  8,150, 2,650 and 720 (Turnkey).
- **Limbs that bend clean with few triangles** (the Rioter, Dec 24): cut down to 500 triangles, a one-piece jumpsuit webbed from elbow to hip like a cape. His trunk, sleeves and legs are
  pieces of their own with round tops sunk in the body, and further off each limb is `Wrap`'s rings of corners round its bone (`prisonfolk.py`), with a ring at every joint.
- **A run that doesn't look like a shuffle:** the ground a cycle covers sets the pace of the legs (`STRIDE` 98 for the Rioter's sprint, at about 211 units a second: 2.2 cycles; it was 77 and 2.8). Each foot has a keyed
  round (`FOOT`: down for 23% of it, heel kicked up, knee driven through), and `RioterModel.cs` steps through the clip by the ground covered (`RioterStride`: change both together).
  The Guard runs the same way (`STRIDE` 102, `GuardStride`), his stick drawn back at his side and his tie (two bones, `fly` and `flap` in `guard.py`) over his shoulder; drawing back for a blow he goes at a walk (`GuardWalk`), which a sprint in slow motion can't pass for.
  The Thug's walk too, a heavy swagger (`STRIDE` 50 in `thug.py`, `ThugCycle`): his bulk drops onto each foot and his fists swing a beat late. All of them ease at 34 a second on the move (`FigureEase`): slower, the steps trail behind the floor.
- **Loose ends** (`dangling`, `rioter.py`): his cuffs' broken chains have a bone each, and swing as a weight on a string would from how the wrists move in each clip.
- Variants are materials the game leaves out when they aren't there (`Chevron`, `Glass`, `Iron`, ...). `PRISONOLD=1` in the preview shows the old ones.
- **A clip on part of the body:** `FigurePose(m, clip, at, k, "spine")` moves only that bone and what hangs on it, so it can swing or throw while its legs run on.
- **Officers** (`officers.py`): one uniform, cap, belt and hard-edged gear (`block`) for the Security Guard, the Taser Guard and the Gas Grenadier; the Turnkey borrows its cut. A gun is held by the
  lineup's own grips (`Held`, `prisonfolk.py`): where it is and points places both hands.
- **Feet stay where they land**: a foot on the floor goes back exactly as fast as the body goes on. Players: `WalkMotion` (Core), drawn by `BmHero`. An enemy with a leg code of its own: take `MsFoot`'s
  place and height for each foot after `MsWalk`, never a sine of the walk (it slid two thirds of the way). Look at it with `WALKTILT=78 WALKZOOM=6 Tools/Preview/walk.sh <out> <EnemyType>`.
- **Walking one way, facing another** (`FigureGait`, `SecurityGuardModel.cs`): the hips and legs turn toward where it goes and step backward when it backs off, while the chest, head and gun stay on you.
- **Things that come and go** have a material of their own, left out when it isn't there: the Security Guard's magazine in the reload, the Gas Grenadier's canister once thrown (it's a model of its own in the air:
  `MsFlyingCanister`), the Turnkey's trap and peg.
- The lineup's Thug, Riot Captain and Warden follow the looks already in the game;
  its Riot Shield is older than the game's, and its hooded Shiv has a tall pale hood where the game's is round and grey.

## Steps

1. The kit and one sample a body type: Grunt (trooper), Brute (hulk), Acolyte (robe), Fencer (duelist), Hornet (insect),
   Quarryman (worker), Shambler (zombie). **Built.**
2. The owner's pick of finish: Neon; the speed. **Built.**
3. The rest of the enemies, a faction at a time: basic, zombies (with the Grave Caller), the Hive Queen's, the Colossus's quarry,
   the Duelist's court, the Reapers' cult, the Devourer's larder, the Storm Herald's, the Singularity's, the Eclipse's, the
   Warden's officers and prisoners with the Riot Captain. **Built.** Fixtures (Security Camera, Cell Door, traps, eggs, wells) go
   with step 5.
4. The bosses, posed for every move and phase: SculptedBeasts.cs (Colossus, Hive Queen, Devourer), SculptedRulers.cs (Warden, Storm
   Herald, Twin Reapers, Dual Reaper), SculptedOmens.cs (Lich, Duelist, Singularity, Eclipse, Gatekeeper); with them the Decoy,
   the Phylactery, the Singularity's shards and its Gravity and Cage Wells. **Built.**
5. The rest, refined with the same kit:
   - Players: SculptedPlayers.cs, all eight classes by role, their arms on the weapon's own pose; the Soldier's guns and the rivet gun
     recast (`msCast`: the solids of Solids.cs bevelled, smooth, with an edge). **Built.** (Other weapons: step 6.)
     Since Dec 24 the players and their weapons are made in Blender (Docs/BlenderModels.md "The heroes"); these are drawn with that switched off (F1, World).
   - Minions: SculptedMinions.cs (beasts, insects, winged ones), SculptedSummons.cs (golems, bones, robots, spirits, doubles) and
     SculptedFamiliars.cs (the Sentry, walls, the Nimbus, blades, glyphs, orbs). Each look calls `MsMinion` in place of its flat body; its
     rings and links lie on the floor under every figure, its bars over it (`PvOverMinion`). **Built.**
   - Props, pickups and fixtures: SculptedFixtures.cs (crates, barrels and chests keep their top-down look on the lid); the map's
     turrets are recast (`msCast`). **Built.**
6. Weapons, zones and deployables:
   - Every weapon in every pose, and the zones with no model of their own: Turned.cs. The drawing still says what is where; each of its
     shapes is sculpted as a round rod, a ball or drum, a ridged blade or a bevelled slab, smooth-shaded, under one neon edge. **Built.**
   - The ones whose look from above says too little: SculptedDeployables.cs (things) and SculptedHerd.cs (creatures and skeletons). Each look
     calls its model in place of the part that stands (`if (MsThings)`); rings, washes and tells stay on the floor. **Built.**
     Since Dec 26 what the abilities call in is made in Blender (`Docs/AbilityModels.md`); these are drawn with that switched off (F1, World).

Preview (players: `MODELSHEET=players:Knight/Tank,Ninja/Dps/2`): `SCULPT=<-1 off, 0-2 finish> MODELCLEAN=1 VIEW=3d NINJA=0 MODELSHEET=enemies:Grunt,Brute MODELTURN=0.5 ZOOM=6 CAMAT=640,360
Tools/Preview/shot.sh x hud -50 9 1`; `MODELPOSE=walk` or `wind,p1` catches them walking or winding up (`v1`: a variant); `enemies:Lich~Stage=Undeath,Warden~Turn=Fan~TurnT=0.7` sets fields of a boss's own state;
`zones:Stampede~age=1.2~Radius=80~Marched=60,BonePhalanx~age=3~bones=5` catches a zone some seconds in, with its own fields.

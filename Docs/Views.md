# Views: top-down, 3D and first person (design)

**First person is retired** (the owner, Dec 24): out of F8's cycle and Settings, its code kept in `Views/FirstPerson/`, nothing new built for it. Steps 5 and 6 below are history.

**Top-down (the 2D game) is retired for now** (the owner, Dec 29), to come back later: the new combos are built round body moves and
height it can't show. `Flat2D` in `Game/Views/ViewMode.cs` is the one switch: false hides F8's Top-down and the main menu's 3D DESK switch to the
flat machine (`Docs/DeskMenu3D.md`), and Profile > Look > Reactive floor design, which only shows in Top-down; true brings them all back with each player's old choices. Nothing new is built for it. Its drawing stays in
use: the 3D view lays it on the floor, and it shows with you off the field. To do when it comes back: a flat look for what was only made in 3D
since (the body moves, being up in the air).

Status: **step 5 first pass built** (Nov 30): the seam (`Game/Views/ViewMode.cs`), the projection, first person and the 3D
view in their folders, `Tools/Views/hooks.sh`, the 3D view's polish, the first real models (the Engineer; every class as a
figure), and first person's first playability fixes; the Soldier as a full 3D model with its twelve guns (Dec 9, `Models/Soldier3D.cs`,
the sample for every class and weapon); the Holo player model for every class behind Settings → Gameplay → Holo models, a test (Dec 9, `Models/Holo3D.cs`, picked from the digital mockups in `Tools/Preview/ShotDigitalMock.cs`). Dec 12 audit fixes built (see step 5). Next: enemy and boss models (the owner picked both, from preview sheets), the other classes' models, step 6.

**The 3D view is the default** (the owner, Dec 25), and the menus' previews stand up with it (step 5, "Menu previews").

How the 3D view is drawn on the graphics card: `Docs/ViewGpu.md`.

The arena's own look for a boss (the Warden's Cellblock, the Hive Queen's Wild comb, the Twin Reapers' Cathedral, the Duelist's Opera stage, Dec 24; the Eclipse's Sun and moon temple, the Colossus's Basalt deep, the Lich's Graveyard, the Singularity's Event horizon, the Storm Herald's Storm coast and the Devourer's Throat, Dec 25): "Arena looks" below. The 3D view's camera turns freely (Dec 24): `CameraRotate.cs`; by the middle button by default (Dec 25, Ping moved to G). **Auto camera** (Dec 25, a setting, off by default): it zooms and frames a boss by itself, `Core/AutoCamera.cs`.

## Goal

- Play the **whole game** in three views and switch between them at any time, to decide which one to keep:
  **Top-down** (today), **3D** (the same game seen from a tilted camera, with height), **First person** (fully playable).
- First person can also be **asked for by an ability** for a while (e.g. an ult seen through your eyes), decided later.
- Each view is **cleanly separate**: retiring one means deleting its folder and its lines at the seam, nothing else.

## Owner's decisions

| Question | Decision |
|---|---|
| How 3D is built | **Hybrid**: re-project the existing drawing (like first person) so everything works on day one, then swap in real 3D models one thing at a time (like the 3D Engineer) |
| 3D camera | **Tilted overhead**: today's framing with the camera tipped ~45–55°, same controls and aim |
| First person as a mechanic | **Local hook**: an ability can ask for a view for N seconds on your screen only; no rules, network or protocol change |
| Separation | **Folder + one seam**; the view code's `Fp` prefix (clashes with Forbidden Path's `Game.Fp*` in Core) becomes `Pv` (shared projection) and `Fpv` (first person only) |

## Shape

Views are drawing and input only: Core, the network and snapshots never know which view you're in (no protocol bump, ever).

```
Assets/Scripts/Game/Views/
  ViewMode.cs          the seam: ViewMode { TopDown, ThreeD, FirstPerson }, the chosen view (PlayerPrefs "view_choice"; 3D by default),
                       F8 cycles; RequestView(mode, seconds) for abilities; viewNow this frame; the hooks below
  Projection/          shared by 3D and first person (Pv*): a camera (eye, forward, fov), Px/Vtx collected and drawn far
                       to near, near-plane cut, bodies stood up as cards (PvStand/PvFloor/PvStandShot/...), walls and props
                       raised, ToUi and MouseArena through the camera
  Models/              real 3D models: solids (Solids.cs: M3Box, M3Beam, M3Cyl) a look builds in its body's frame; Top-down
                       draws them oblique, the camera views at their real height in place of the card (PvModelBegin);
                       one file per model (Engineer3D.cs, ClassFigure.cs so far)
  ThreeD/              the tilted camera: follows today's camera and zoom, tilt setting, aim = mouse ray to the floor
  FirstPerson/         today's FirstPerson*.cs: mouse look, W walks where you look, view-model weapon, threat chevrons, figures
Assets/Resources/Views/<View>/   any textures/materials a view needs (none yet)
```

- **The seam**: the hook lines in `WorldRenderer.cs`, `Juice.cs`, `PropsLook.cs`, `LightingLook.cs`, `CameraLean.cs`,
  `ArenaApp.cs`, `LaunchBlur.cs`, `WardenLook.cs`, `PickupSlateLook.cs`, `EnemyPresenceLook.cs` call only `Pv*` (projection) or
  `View*` members (ViewMode.cs), each a no-op in Top-down; only the preview
  (`Tools/Preview/Shot.cs`) names first person's `Fpv*` directly. CODEMAP's "Views" group lists the files.
- **Retiring**: drop `FirstPerson/` → remove its `ViewMode` value and cases, and the lines `Tools/Views/hooks.sh Fpv`
  lists. Drop `ThreeD/` → same. Drop both → delete `Views/` and every line `Tools/Views/hooks.sh` lists.
- **Prefixes**: `View*` the seam, `Pv*`/`pv*` the projection, `Fpv*`/`fpv*` first person (Forbidden Path keeps `Fp*`).
- **Checks**: Top-down must stay pixel-identical (`Tools/RenderCheck/check.sh` IDENTICAL after each step);
  previews `VIEW=3d[,<tilt>]` and today's `FPV=` render each view with `shot.sh`.

## Steps

1. **Seam and move** (no visible change) — **built**: `Views/` folders, `ViewMode` (F8 cycles Top-down → First person for now),
   split `FirstPerson.cs` into `Projection/` (shared) and `FirstPerson/`, rename `Fp*` → `Pv*`/`Fpv*`, move `Engineer3D`'s
   `M3*` into `Models/`, `RequestView` with no caller yet. RenderCheck IDENTICAL; FPV previews unchanged.
2. **3D camera** — **built** (tilt 50°, the camera at the flat view's scale in the middle of the screen; wall lids; the
   aim line on the floor; Settings → Gameplay → 3D view): `ThreeD/` camera over today's follow and zoom, tilt 50° (setting 35–70°), cards leaning back with the
   camera, walls `PvWallH` high, mouse ray aim, ToUi labels, culling by the camera's floor footprint. F8 cycles all three.
   Before/after previews.
3. **3D polish** — **built**: in 3D, cards lean back to face the camera (`pvCardUp`), the screen shake moves the
   projected picture (`pvShakeX/Y`), the walls along the bottom of the screen turn see-through (to 40%) so the HUD and
   the fight behind them read (`pvWallFadeFrom/To`); shots already stand at chest height (`PvShotLift`), floor zones and
   telegraphs lie flat, labels and off-screen arrows go through `PvToUi`. Light from shots and blasts
   on the walls: built Dec 9 (`PvWallLight`).
4. **First models** — **built** (the models' solids in `Models/Solids.cs` go straight into the projection, skipping
   the card; the 3D Engineer with the rivet gun is the first; the owner picked player classes next: every class and role
   stands as a figure (`Models/ClassFigure.cs`: solid body in its colours and build, its own arms, weapon and head drawing
   laid flat at chest and head height); then props and pickups (`Models/PropModels.cs`: holo or wooden crates, barrels,
   chests with a lid that opens, pots; coins, vector pickups and orbs as turning solids)): the `Models/` registry, the 3D Engineer as its first entry in both views, then the owner picks
   which things get models next (a sheet of previews per batch).
5. **First person, fully playable**: audit and fix what doesn't work yet (ground-targeted abilities and their reticles,
   dashes and leaps, melee reach, interact prompts, map and minimap, downed/spectating, teammates' markers, menus and the
   cursor lock); a test per fix where it touches input. **First pass built** (the owner's picks from the audit): the ping,
   gadget and emote wheels free the pointer while open (they were stuck on the locked mouse); teammates out of view get a chevron and name on the crosshair
   ring (red when downed); hover names pick the standing body under the crosshair; Settings: field of view (60–100°) and
   invert mouse Y. No tests: these are all in the Unity front end, which the SimTest suites don't build. Still to audit:
   ground-targeted reticles at long range, dashes and leaps, interact prompts, downed. **Second pass built**: a ring on
   the floor where you aim (where a ground-targeted ability or leap lands; brighter when the aim is held at its nearest or
   furthest); your own labels (DOWNED with its revive bar, LEVEL UP, your name) below the crosshair (they sat inside your
   body, behind the camera); the eye sinks to the floor while you're downed and the weapon is put away. Checked and
   already fine: dodges and dashes go where you look (the move keys turn with it), leaps and ground targets use the aim
   point, interact and revive prompts follow the camera (ToUi).
   **3D audit (Dec 8)**, the owner's picks: walls and props in front of you turn see-through and anyone a wall hides is
   outlined over it (you gold, teammates cyan, enemies red; walls were 72 high, hiding 86 units of floor behind them at
   50°, ~200 at 70°); crates and barrels over the HUD fade like the near walls; the camera frames the flat view's floor to
   fill the screen at any tilt (a lens shift, at most 1.5x nearer; 70° had ~40% of the screen empty); the pointer on an
   enemy's body aims at that enemy (the floor under its upper half was behind it). **Follow-up**: the see-through is a soft
   round hole that follows you (faded per corner, the wall cut finer near you) and the HUD fade runs smoothly up the
   screen (both were whole 48-unit pieces switching at once); the framing may come 2x nearer (70° fills the screen);
   outlines at least 8 px across; shots, blasts, fire and muzzles light the walls facing them (`PvWallLight`). Then (Dec 9):
   walls block that light (`PvLightBlocked`), and wall lids, prop tops and prop sides catch it (`PvLidLight`, `PvPropLight`).
   **Wider view** (Dec 9, the owner's picks: the view felt limiting; at 50° the fill framing showed 71% of Top-down's width
   at your feet, 53% at the bottom edge): the fill zoom dropped (Top-down's width again), a long near-isometric lens (34° → 12°:
   the bottom edge 89% of the middle's width), and the camera leans toward your aim (35% of the way, at most a third of the screen).
   **Closer again** (Dec 25, the owner's ask): the 3D view's normal zoom is 1.35x (`TdCloser`; the wheel goes from Top-down's width to 4x),
   1.8x in a Holding Cell (`TdCellZoom`).
   **Map turrets** (the owner's pick of the three turrets): free-standing and wall turrets as models (`Models/TurretModels.cs`), made in Blender since
   Dec 26 (`Tools/Blender/traps.py`, `FloorTurret` and `WallTurret`).
   **3D audit (Dec 12)**, the owner's picks: a hidden enemy shows through a wall as its own drawing tinted red (`PvDrawGhost`;
   it was one red capsule each, ~20 alike in a crowd); the pointer on a wall's face or lid aims at that wall (`TdPointerOnWall`:
   the floor behind the face was up to 86 units off at 50°, past Mending Web's 44 snap), the build cursor and Cell Editor take
   the floor under it (`MouseFloor`, not the enemy under it); the wall cut round the see-through hole only splits triangles
   that reach it (`PvNearHole`: the busiest frames 103k → 75k vertices, pixel-identical); crates over the HUD fade to 6%
   (was 20%). The 36 KB/frame of garbage first measured was the lists growing once, not every frame (~900 B, as Top-down).
   **Models (Dec 12)**: the Warden as a model (`Models/WardenModel.cs`: the owner's first boss; arms and held things are the
   pose's own at chest height); the basic enemies' model styles built for the pick (`Models/EnemyModels.cs`: Prism, Gem,
   Sentry; off until picked, artifact "3D Enemy Model Styles"); the Warden's faction as figures (`Models/OfficerModels.cs`:
   officers in caps, helmet or gas hood, the Turnkey, Thugs and Shivs in jumpsuits; the Riot Shield's shield stands up).
   **Everything else (Dec 22)**, the owner's ask after a list of what was still flat in the 3D view ("build them all"): the
   relief engine (`Models/Relief.cs`) raises a thing's own drawing into solids, so a look needs no second model and later
   changes to it show in both views. Every shape drawn in one colour becomes a solid with lit sides, a bevel and a lid,
   standing on what's drawn under it; see-through shapes and open rings stay flat. On it: every enemy, boss and minion without
   a model (the basic faction is on Prism), players' arms, heads and held weapons, and (`Models/ReliefThings.cs`)
   deployables, fixtures, big summons, set pieces, doors and gates. First person keeps its cards.
   **Shots and chest cards (Dec 22)** (`Models/ReliefShots.cs`): a round shot is a lit ball, its halo and core facing the camera;
   any other shape is a solid as thick as it is wide, at chest height over its shadow; lobbed shots really climb their arc.
   Your item out of a chest is an upright slab turning on its axis.
   **Detailed models (Dec 23)**: sculpted figures with a neon edge in place of the raised drawings, enemies first (Docs/Models3D.md).
   **Visual audit (Dec 24)**, the owner's pick of all 11 fixes: the walls gave 62% of the picture's light, so lids, edges and seams are
   quieter (`PvLidK`, `PvFaceEdgeA`; first person keeps its bright lines) and the figures brighter (`MsLight`), a hidden enemy's ghost keeps
   its own colours; the floor is still tiles instead of near black, with cast shadows from walls and bodies, and the grid runs
   on past the arena's edge (`ThreeDFloor.cs`, `CastShadows.cs`). Enemies, minions, props and fixtures stand as sculpted figures
   in first person too (`MsFigures`); players and deployables there keep theirs.
   **Calmer light (Dec 25)**, the owner's pick "B: Calm" of three: bloom, brighter figures, wider outlines and halos all came with the visual audit, and
   together washed out about 20% of the picture in a boss fight (bloom 40% of the added light, outlines 16%, shots' floor light 16%); a boss under fire is
   mid hit flash a third of the time, which bloom blew out to white. The 3D view now has its own, lower numbers (`ThreeD/ThreeDLight.cs`, `MsLight` and
   `MsEdgeA` in Sculpt.cs): 3-4% washed out. The previews had no bloom, so looks were judged darker than the game: use `gpu.py`'s `<name>-bloom.png`.
   **Juice (Dec 27)**: shots, blasts and beams light the figures (`Models/FigureLight.cs`), and the camera pushes in on finishing blows (`ThreeD/FinisherCam.cs`).
   **Menu previews (Dec 25)**, with 3D made the default: every live figure in a menu follows the chosen view (`PwOn`), so nothing is drawn flat that a run shows
   standing. `ThreeD/PreviewPane.cs` gives a preview its own 3D camera (`PwShot`: what it looks at, tilt, zoom) and draws the scene with the arena's own code into a
   picture on the graphics card (OnPostRender, before the world), which OnGUI lays on the menu (`Pane.shader`); the preview tools have no card and draw it straight
   into the menu, cut to its box. `ThreeD/PreviewFigures.cs` has the figures: players face you, enemies and minions are measured once and fitted to their box.
   A lone figure is seen at 66°, the loadout's stage at 54°, Practice at the player's own tilt (its mouse aims through the same camera: `PwToFloor`).
   Each stands on a slow turntable (Dec 26, `ThreeD/PreviewTurn.cs`): the camera goes round, not the figure, so the light keeps to its side and nothing is
   sculpted again; one switch for all, and the middle button turns one by hand. Practice and the lists' small pictures keep still.
   Lists' small portraits are drawn again every fourth frame, a boss you haven't met is one picture laid five times in the scope's colours. Still flat: the
   ability loops under the loadout's stage (schematics) and the Reactive floor design (the 3D floor doesn't move).
6. **First person as a mechanic**: the owner picks abilities or ults that call `RequestView(FirstPerson, s)`, with a
   short camera swoop in and out.

## Arena looks

**Built for the Warden, the Hive Queen, the Twin Reapers, the Duelist** (Dec 24)**, the Eclipse, the Colossus, the Lich, the Singularity, the Storm Herald and the Devourer** (Dec 25): the owner picked Cellblock, Wild comb, Cathedral,
Opera stage, Sun and moon temple, Basalt deep, Graveyard, Event horizon, Storm coast and Throat from looks mocked up in Blender (`Tools/Blender/ArenaMockup/`). The other bosses get theirs later and keep the plain walls until then.

- **When:** 3D view only, while the walls would wear that boss's colour (his approach waves and his fight). Not in Survival, a pocket arena or the Cell Editor.
- **How:** one picture of baked pieces a theme (`Tools/Blender/ArenaKit/`, `Assets/Resources/Arena/<Kit>.bytes`), laid by rule along the walls the map
  has (`Game/Views/Arena/ArenaLay.cs`), so every room gets it, the ones drawn in the Cell Editor too: 72 px panels, doors on long walls, lamps on the
  joints, wire where there's no floor behind a wall, slabs on the floor's own squares. It's drawing only: the same walls stop the same shots.
- **Wild comb has no joints:** each place where two panels meet is given a kind of cell (capped, open, honey), and each of the nine panels goes from one
  kind to another, so any wall reads as one comb. The floor and the wall tops are one picture each that carries on into itself. The lip, honey, queen
  cells, lamps and the branch are cut-outs standing off the walls. No honey on the floor (a puddle slows you) and no yellow there, so her shots stand out.
- **Cathedral has two sides:** west of the middle of the arena (of the room a run began in, on a map with rooms) is Dusk's, in rose under the moon, east of it
  Dawn's, in blue under the sun: glass, banners, signs on the floor, chests. The glass and the candles are cut-outs lit by themselves over the wall
  they're in; each pair of windows also throws its colour on the floor. The foot, cornice and half columns stand off the wall, mitred at corners.
- **Opera stage is dark where you fight:** the floor is black-brown boards with no light in them but one warm follow spot, on a chalk ring as near the middle as
  there's room, so the Duelist's red, steel, gold and white shots stand out. Nothing round and glowing hangs anywhere (it reads as a shot). A panel bears
  footlights (every 216 px or so; their glow lies on the velvet over them), a box, the two masks or bare velvet. The masks watching from a box are a cut-out
  lit by itself; its parapet is one flat picture bent round.
- **Sun and moon temple has two halves:** north of the middle is the sun's (limestone, gold, fire), south of it the moon's (basalt, silver, pale fire); nearly
  every piece is baked twice, `_sun` and `_moon`. On every sign the moon stands over the sun as far as the place is from the middle (`SunMoonTheme.Off`):
  clear of it at the side walls, over it at the hub, so a wall tells you where you are. The dial goes as near the middle as it fits; its hours stop at walls.
- **Graveyard is green only where there's light:** his zombies are green, so the stone, paving and turf stay grey, dark and brown, and the soul fire in tombs and lanterns
  is all the green there is. No graves, bones or hands on the floor. Headstones lean on the walls, a third of the panels bear ivy; the railings along the rim are dark and thin,
  and the dead trees behind it show only at your far side, never over a floor.
- **Basalt deep** is darker than the Colossus and its Rubble (pale sandstone and gold), its magma redder than its crew's bolts, and nothing on its floor
  glows, lies loose or makes a ring: those are its attacks. A wall's columns part at both ends and in the middle of every panel, so any panel stands beside any
  other; about every third has columns broken off. The magma is a picture of its own lit by itself over the wall, with what it throws on the rock beside it.
  The columns' tops are laid over the wall's edge panel by panel, corners get a column of their own, and the taller ones are real eight-sided solids.
- **Event horizon is all light:** the walls are black; what you see is the light along their edges, added to the frame (`ArQuad.Glow`) and running slowly
  round each wall (`Flow`; it holds still with Reduced effects). It's mitred at outer corners, goes round inner ones, and is as wide as the wall on the arena's outer
  walls. The floor gives the edges back faintly (the same strip as far under the floor as it stands over it). Past the walls the disc goes once round
  everything, under it all (`arOutside`). No lamps, so nothing is lit by them. Its pictures are painted by a script, not modelled (`horizon.py`).
- **Storm coast has weather:** rain, waves breaking over the outer walls with their spray blowing in, lightning, torn cloud and the lighthouse's light are drawn anew each frame
  from the clock (`StormCoastWeather.cs`, `ArTheme.Live`); water off the tops and out of the drains, foam and the sea are pictures that slide (`Flow`). His strikes are amber and pale
  blue rings, so the floor has nothing round on it, lightning keeps to the wall tops, and the rain is thin enough to read shots through. Reduced effects: no rain, cloud or
  lightning, and the waves stand still. What stands out from a wall was baked looking down 40 degrees, as the game's camera does, so it matches the mockup at the default tilt.
- **Throat keeps its floor dark:** the Devourer's bites and pulls are drawn red on the floor, its acid is green, its Jaws are rows of teeth and its morsels lie there as meat,
  so the floor is wine-dark lining with none of those on it, and no lamp is green. The walls have no joints you can see: every panel's folds and marbling
  end alike, and a rib lies over the place. The lip is two cut-outs, its front and its top, so the wall's edge is lumpy from any side. The fangs are pictures
  that turn to the camera round their feet and still lean into the arena (`ArWire.Stands`).
- **As the mockups look** (Dec 25): the lit pictures go through a contrast curve like Blender's film look (`ArTheme.Deep`, `Gain`; in `View.shader`), and every theme's light was
  fitted to its mockup by comparing the same frame, surface by surface. A piece's own share of the light, where the mockup's differs: `ArTheme.Tints`. Event horizon and Storm coast go without the curve:
  their pictures were made to look right as they are.
- **Light:** each side's own, plus every lamp a wall doesn't hide (a lamp can have its own colour and reach), worked out at the pieces' corners the first time they're seen and kept until a wall
  near them changes. Every picture has its bumps with it, so the lamps light each brick's edge on its own and the joints go dark (Docs/ViewGpu.md "Pictures").
- **Shadows** (Dec 25; `ArenaShade.cs`): what hangs or stands on a wall throws its own shape on it, a cornice a dark line under it, a wall that stands out its edge down the next one (not in Event horizon, whose walls are light), crates one on the
  floor. All fall the way the walls' own do on the floor, and are darker than on the plain arena (`ArThrown`). Shadows on the walls are laid with the pieces, so they cost nothing to work out each frame.
- **Cost:** a frame costs the processor what the plain walls do. A changed wall costs 25-40 ms once, on the frame it changes (the preview tool, an Expanding arena).
- **Without the graphics card's version** (Docs/ViewGpu.md) the pieces are drawn in their middle colours, without the pictures.
- **Another boss:** a bake script, a class like `CombTheme`, `SunMoonTheme`, `BasaltTheme`, `ThroatTheme`, `HorizonTheme` or `StormCoastTheme` (which piece goes where, its light; what they share is in `ArenaParts.cs`), its boss in `ArThemeOf` (`ArenaKit.cs`).

## Effects

**Built** (Dec 25), 3D view: swings, blasts, bolts, sparks, ice and what a player turns into stand in the arena instead of lying on its floor. Top-down draws exactly what it did.

- **On its own:** an effect's look draws as ever (`Line`, `Arc`, `Circle`, `GlowDisc`, ...) and between `EfBegin` and `EfEnd` it stands: strokes at hand height, whole rings as
  waves, big soft discs as domes, small ones as balls. `DrawEffect` does this for every `FxKind`; `EfShapeOf` (`EffectShapes.cs`) says which stand differently. Zones and auras use `EfZone`:
  their rings and pools stay on the floor, the rest stands.
- **Still on the floor, on purpose:** warnings, lanes, runes and sigils, cracks, scorches, puddles, shadows. In an effect: `EfDown()` before, `EfUp()` after.
- **Meters, charges and marks** (Dec 27): everything a weapon shows round you or where it will land stands too, from the kit in `Models/Indicators.cs`. Use it for a new weapon:
  `IndRing` (a ring filling: a charge, a cooldown), `IndGauge` (a meter behind you), `IndGem` (a pip) and `IndOver` (a row of them over the health bar), `IndWall` (round where it lands), `IndCone`,
  `IndHold` (brackets on a target), `IndLob` (the way a lob flies), `IndAim` (the aim line, from the gun's end to the pointer). `IndRing`, `IndOver` and `IndHold` draw the flat ones in Top-down themselves; the
  others do nothing there or are only for the 3D view. Every padlock `MsPadlock` (`Models/Padlock.cs`).
  `python3 Tools/Preview/fxaudit.py indicators.txt` draws them all: add a line for a new one.
- **Time left** (Dec 27): an ability's, zone's, summon's or gadget's clock ring stands as well: `IndClock` (running out from the top), `IndRing` when it has a track, `IndSpan` for a timer along a short arc
  (the buff timers under a player, `DrawBuffTimers`). All three draw the flat one in Top-down themselves; use them instead of an `Arc` with a `MathX.Tau * left` sweep.
  Enemies' and bosses' clocks (a boss open or stunned, a reload, a fuse, a lob's wind-up, a dueling circle) are the same rings: `python3 Tools/Preview/fxaudit.py enemyclocks.txt` draws them
  all (its `foe` lines hold any enemy or boss in a state: `ShotFxAudit.cs`). A sculpted figure's go in its `Tells` (`MsAdd`, `Models/SculptedEnemies.cs`), or the 3D view has none.
- **Other rings** (Dec 27): a Holding Cell's clock, a downed player's revive ring, a Data Gate's pips and rim, a challenge's zones, its crystal's health and the altar, the Orbital Laser's circle, closing ring and countdown, a bot being built,
  and the Trojan Horse's time (round its cart, not by its health bar as in Top-down), boarding ring and Sally Forth, an Overdriven bot's heat, a perfect dodge's, a counter hit's and a perfect parry's rings, the Maelstrom's,
  Phase Shift's and the Bubble's stand as well (the Bubble's ripples run down its dome).
  **Every ring does since:** `Arc` itself stands a thin one drawn on the floor, or flat on top of something, as a low rim (`ArcStands`, `Indicators.cs`), so a new effect needs nothing
  for it. A wide or faint one (a glow, a scorch) and a small one (a dot) stay flat; `arcFlat = true` round a sign painted on the floor keeps its rings flat too. The rule can't see
  a ring drawn on a body's card or while a body is being raised: use `IndRim` there. `python3 Tools/Preview/fxaudit.py rings.txt` draws them all.
  An enemy left Open has its broken ring and a crack down its front from `ElOpened` (`EffectsStatus.cs`). `IndRim` is a plain
  rim or a dash of one; `IndPost` a pip across a ring. A downed player's disc and marker lie on the floor inside the ring: what a player stands in goes between `FootBegin` and `FootEnd` (`WorldPlayers.cs`).
- **With a shape of its own:** the solids in `EffectSolids.cs` (`EfCrystal`, `EfSweep`, `EfWave`, `EfDome`, `EfFlame`, `EfBolt`, `EfPlate`, `EfPillar`, `EfHoop`, ...): each does nothing, or is false, in Top-down.
- **Top-down's "up":** a look that moves something up the screen (`-y`) to say it is high needs a real height in the 3D view: leave the `-y` out when `Ef3D` and use `EfUp(z)`.
- **A body off the floor** (a leap, an uppercut): `PvAloft(z)` before its stand (`PvStandEnemy`, `PvStandPlayer`), `PvAloft(0f)` after. Its model, card, lids and
  effects rise together, its floor ring stays and its shadow slips out from under it. A body turned over in the air is `LeanAbout` (`DodgeLook.cs`).
- **What a player turns into** (golems, the tank, the beast, the ball, the ink giant) is a figure from the kit: `SculptedForms.cs`.
- **The Air Cannon's blast** (Dec 28): `DrawRepulseBlast3D` (`AirCannonLook.cs`), a lens of air from the gun's bell with its foot on the cone's own floor. `FXAIM=<degrees>` turns your aim in `fxaudit.py`.
- **The Air Cannon's suction** (Dec 30): `DrawUndertow3D` (`UndertowModel.cs`), a whirl of air in the Undertow's cone, falling into the gun's bell, which opens its vanes and runs a fan. See it: `VIEW=3d NINJA=0 NOOFFER=1 UNDERTOW=80,0.6 ZOOM=2 CAMAT=600,430 shot.sh x hud 3 0.1 1`.
- **Static Shock** (Dec 29): `StaticShock3D.cs`, called from its glow pass: bolts from between the palms (`WpFlush` marks them, `MarkGunTip`) to chests, the Arc Cannon's ball rolling at its own height, its burst a dome. `Shk3Bolt` is a forked bolt between any two points in the air; Conduit Web is built from the same (`ConduitWeb3D.cs`).
- **Gale Wall** (Dec 30): `GaleWall3D.cs` (Slipstream): nine lanes of streaks round a standing belt, each stream drawn from points laid in `galePts` (`GaleWind`: halo, body, bright thread). The blast starts from the wall this screen last saw (`GaleBelt`).
- **See them all:** `python3 Tools/Preview/fxaudit.py cast` (or `fire`, `alt`, `fx`, `all`): labelled sheets, and how much of each effect still lies on the floor.
- **Elemental statuses** (Dec 27, the owner's pick "Living"): the element stands on the enemy's body, and bleeding, venom and Mark for Death the same way (`EffectsStatus.cs`), drawn after the enemies like the ice; Top-down keeps its flat marks. `ELEMROW=1` previews them.

## The sector crashes

**Built** (Dec 24), 3D view, every boss: the arena is a program an old computer runs. The owner picked the hologram **Bad signal** and the render-in **Sweep**.

- **A run begins** as the hologram. As wave 1 starts, the first boss's look renders in from the middle of the hub: grey shapes with their mesh, then pictures, then lamps.
- **A wave clears:** a ripple runs out from the hub, then a panel of wall slips to the hologram now and then, more of them the nearer the boss (`ArNearBoss`,
  at most 80% of what the previews showed: `ArSlipsMost`). The floor never slips, but for round the boss gate.
- **The boss gate** corrupts the arena round it in the same look (`Views/Arena/GateCorrupt.cs`): hologram inside, an edge of lit, grey and torn pieces, slips
  just past it. Its edge creeps from 245 px to 420 in 20 s, 90 further with the team in; each hum (2.4 s) sends a front out that pushes it. Taking them crashes
  the whole hub; with no beam it renders back in from the gate out. Reduced effects: a small, still patch.
- **An Orbital Laser** (Dec 28) takes the whole circle it hits down to it, floor, walls and crates, in a slam's smaller squares and the walls' colour
  (`Views/Arena/OrbitalCorrupt.cs`): hot lines while it burns (4 s), then it mends block by block from the rim in over 6 s. Reduced effects: still, it fades.
- **The boss dies:** a shockwave from where it stood takes everything down to the hologram, which glitches on until the next wave starts and the next boss's
  look renders in.
- **Pits** (owner, Dec 26) show what's under it at any time: real shafts, their walls the arena's own at the top, breaking up block by block into the
  hologram as they go down (`Views/ThreeD/ThreeDPits.cs`, `Views/Arena/ArenaPits.cs`). Reduced effects: the blocks hold still. What falls in: `ThreeDFalls.cs`. An open
  trapdoor is the same shaft, its leaves hanging in it with the floor still on them (`TrapModels.cs`).
- **Crates** go through the same stages as the walls and floor round them (`ArPutCrate`): torn, hologram, grey, picture, lit.
- **Bosses without a look of their own** get all of it too: their plain neon walls are laid in pieces for as long as something is going on (`ArPlainTheme`;
  with nothing slipping they match the plain walls pixel for pixel), and render in with their neon last.
- **Drawing only:** walls stand and stop shots all along. Each screen reads it from the run's state (`ArTick`), so nothing is sent.
- **Reduced effects** (or Visual effects off): no ripple, no slips; the arena fades to a still hologram and back.
- **Not in** Survival, a pocket arena, the Cell Editor, a drill or the Hangout.
- **Code:** `Views/Arena/ArenaCrash.cs` (when, and the plain walls in pieces), `Views/Arena/ArenaGlitch.cs` (how a piece looks at each stage).
  Previews: `ARGLITCH=` in `Tools/Preview/ShotGlitch.cs` (`run:5`, `run:50` and `start` play the run's own state).

### Round you

**Built** (Dec 24), 3D view, every arena, only on your own screen.

- **Floor:** a small glow in your role's colour under you (`RoleGlow`, `WorldPlayers.cs`). The owner tried a wireframe circle here first and took it out.
- **Walls:** one in front of you loses its picture to its wireframe, so you see yourself through it, in place of your gold outline. Teammates keep theirs.
  `PvGlitch` in `Resources/Shaders/View.cginc`, per pixel, so any arena's walls do it. Still with Reduced effects.
- **Without the graphics card's version** (Docs/ViewGpu.md) the walls keep the soft hole and your outline.
- **Preview:** `ARGLITCH=walk` in `Tools/Preview/ShotGlitch.cs`.

## Open questions (for later steps)

- 3D: does the tilt follow your aim (slight lean) or stay fixed? (step 2 previews both)
- First person: keep the top-down minimap in a corner? (step 5)

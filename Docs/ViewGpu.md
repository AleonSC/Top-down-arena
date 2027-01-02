# The 3D view on the graphics card (design)

Status: **steps 1, 2 and 4 built** (Dec 24, Jan 2). Step 1: the camera, the fades and the haze are a shader, and models stay on the card as triangles. Step 2: the card
poses and lights the models itself, every one that goes through the kit, now and later. Light at each corner, as before (the owner's pick, Dec 24, over light at each pixel).

The 3D view was drawn on the processor: every triangle of every frame through the camera, cut, hazed and sent to the graphics card again.
That was most of what a fight cost, for every faction, not only the Warden's.

## Measured

One frame's drawing code in the preview tools (mono, 1080p, zoom 1.5): good for comparing the two, not for reading off frame times in the game.

| Scene | Before | Step 1 | Step 2 | Draw calls (1, 2) |
|---|---|---|---|---|
| Empty hub | 10-16 ms | 7 ms | 7 ms | 7, 11 |
| 40 of the Warden's faction | 27-35 ms | 16 ms | 11 ms | 97, 178 |
| The Warden alone | 13-17 ms | 12 ms | 9 ms | 9, 17 |
| 40 of the Hive | | 13 ms | 11 ms | 99, 258 |
| 40 of the Infall | 22-30 ms | 18 ms | 18 ms | 101, 264 |
| 40 built in code | | 13 ms | 11 ms | 98, 205 |

Steps 1 and 2 were timed in turns on the same day (best of six), "before" on another. Step 2 also draws the finest model from 80 px up (before: 240) and poses it
every frame (before: every 2 to 6 for a small one). The Infall's gain is spent on that: its cloth and shards are built in code.

## Steps

1. **The camera on the card** (built; looks the same). `ProjectionGpu.cs` and `Assets/Resources/Shaders/View.shader`:
   - The frame is still collected and sorted far to near (`pvRuns`), then goes up once as one mesh with one list of corners in that order.
   - A figure (`MsKept`) has a mesh of its own, sent only when it's built anew; drawing it is one call with its place as the matrix.
   - Triangles share their corners (`pvT`, Jan 2; the same to the pixel): `PvVtx` uses a corner again if it's one of the last few, and a quad or a fan shares its own, so about half as many go up.
   - Solid and light parts share one blend (colour times opacity; light covers nothing), so only figures split the drawing.
   - Haze, the fade over the HUD and the hole round you are worked out per pixel: no walls cut into small triangles any more.
   - Nothing small is left out any more: thin edges the processor's version skipped to save time are drawn.
2. **Posing on the card** (built). `Views/Models/GpuModels.cs` and `Figures.shader` (`View.cginc`: the camera, shared with `View.shader`):
   - A Blender model's corners go up once; each frame sends only its pose: where each group or bone is, its bend and its colours (`_GmPose`, one texture a frame).
   - The kit's calls are the same. Between `MsBegin` and `MsEnd`, `BmDraw` and `FigureDraw` note a pose, `MsSkin`, `MsFlat` and `MsSheet` give the card their corners.
   - **The kit's own solids are shapes there** (`GpuSolids.cs` and `Solid` in the shader, Jan 2): `MsBlob`, `MsLimb`, `MsSpike`, `MsBox`, `MsHoop2` and `MsBand` send six texels each, and one mesh that
     stays on the card is drawn for all of a figure's. Small balls and rods are a little rounder than they were. Corners still: `MsLathe`, `MsSheet` and flat-faced ones (`msFlat`). A change to a shape goes in both.
   - A shape bent by code (`bmWarp`) goes as corners too, but not
     the bends the shader knows (`GpuBends.cs`, Jan 2): cloth hung with `BmCloth` (capes, tails), a robe pushed out by the legs, heroes' ribbons and scarves, the Devourer's body and maw, the Hive Queen's sac, and Blender's simulated cloth: the Storm Herald's, the Reapers' and the Lich's robes and capes, the Warden's coat, the Eclipse's fire and face, the Singularity's disc, the Duelist's cape and tails, the Mourner's ribbons, the Maw Priest's mouths, the Gutworm, the octopus's arms, paper cranes' wings, a drawn bow, the blue dragon and a gun broken open (kinds 13 to 21). Each is a group like
     any other, with a kind in its last number and a table of texels (the robe's net, the worm's spine and skin, the sac's rings); `Cloth`, `Robe`, `Worm`, `Maw`, `Sac`, `Hung`, `Fire`, `Face`, `Stream`, `Disc` and `Sheet` in the shader bend it as `BmClothAt`,
     `RobeAt`, `DvWormAt`, `DvMawAt`, `QnSacAt`, `BmHungAt`, `WbCoat`, `EcFireAt`, `EcFaceAt`, `BmStreamAt`, `SgDiscAt` and `DlClothAt` do, and a change goes in both. Faces turned away are left out by which way round each was before it was bent (`rest`, `was`).
   - A depth buffer hides what's behind, so nothing is sorted: the altar's pillar, the riot shield's stripes and the Colossus's stones lose the wrong patches they had.
     Each model has a slice of it, so models still cover one another in the order they stood in. Solid ones are drawn first, near to far.
   - A player's body and weapon (with the arms) are two models that share one slice (`pvJoin`), or one of them would cover all of the other. So does a thrown weapon near its player (`WpBeside`). The weapon is never sorted
     further back than the body, or what's drawn between them (the glow on the floor) would cover the body; `Tools/RenderCheck/juice.sh held` checks it.
   - A slice reaches as far as its model does (`MsKept.Reach`; `pvJoinSpan` for those that share one), and there are no more slices than models: the finer
     the depth, the closer two surfaces may lie before they flicker.
   - Faces turned away from the camera are left out of solids and cloth built in code: a solid there is ordered by its middle, so its far side would fight with its near one.
   - The lit edge is the model once more, a little bigger, behind it. Faces without an edge (`ink=False` in `warden_kit.py`) keep none.
     It's in the same mesh as a second copy of those corners (`GmInk`), so a solid model is **one draw call**, edge and all (Jan 2; the same to the pixel). Each see-through layer
     adds 2 to 3. Apart still: a mesh over `GmInkMost` (a boss's), over 400 corners built in code, and a faint model (a ghost).
   - See-through parts come last; a faint model (a ghost, an echo) shows only its nearest faces, so its inside doesn't show through.
   - A model with more than 400 corners built in code (`GmHeavy`) is built every few frames, as before; the rest, and every player's body (or its
     arms and weapon would move without it), are posed every frame.
3. **More of the solids built in code** kept on the card, where it pays: the Infall and the players.
4. **Round things and lights on the card** (built, Jan 2; looks the same, with rounder rims). `Views/Projection/CardDiscs.cs` and `Round` in `View.shader`:
   - A disc on the floor or facing the camera (`Circle`, `GlowDisc`, `EfPuff`, a shot's shadow, halo, ball and core) goes up as one square; its rim and its shading are worked out
     for each pixel. It was 24 to 72 corners. A light's fan is one triangle a ray, all its bands worked out by the pixel, so a busy frame keeps them all.
   - Each corner's place in its disc and how that fades share the stream the arena's pictures use, marked by 8 more in `look.w` (`PvDiscLook`).
   - **A whole enemy shot is one square** (`PvShotCard`; a boss's straight from `PvBossShot`): `Shot` in `View.shader` works out its glow, a boss's spinning spikes (solid boxes met by the
     pixel's line), its ball and its heart. 6 corners, not about 110. So is an orb of the Colossus's rings (`PvOrbCard`, `Orb`). One that's faint or tinted is drawn in parts, as ever.
   - A light with nothing in its way is one square too (`LightFan.Shadowed`).
   - A puff of dust is one square (`DustDisc`, Juice.cs; it was 126 corners, and a shove off a crowd throws up over a hundred). Thin strokes and the light round a bolt are one piece
     shaded across, not two halves (`EfStroke`, `EfThin`).
   - So are a whole flat ring (`PvBand`), a body's shadow (`PvBodyOval`), a frost cell of the Glacial Tomb (`PvHex`) and a disc on a standing card (`PvCardDisc`).
   - And a whole puff (`PvPuff`), a solid ball (`PvBall`), Poison Dart's skull (`PvSkull`), a disc fading to another colour (`PvFade`, the flames) and a small ring facing the camera (`PvBand`).
   - In a crowd the standing rings round enemies sink flat, from 30 to 45 enemies on screen (`arcLow`, `CrowdTol`): a flat one is 6 corners, a standing one hundreds.
   - Where a hole in the floor cuts them, or without the card, they are triangles as ever (`PvRounds`). A new kind of round shape: `PvDisc` where it would draw its fan.

   | Preview ms, drawing (Jan 2) | Before | After |
   |---|---|---|
   | One Eclipse, 200 shots up | 15 | 8 |
   | One Eclipse, 120 shots up, each on one square | 5 | 3.3 |
   | 24 Shades (with step 2's cloth) | 20 | 8 |
   | 24 Grave Callers (the same) | 19 | 9 |
   | 24 Blade Dancers (the same) | 17 | 7 |
   | 8 enemies, Twin Rifle / Grenade Launcher / Storm Hammer | 4.4 / 5.1 / 9.9 | 2.9 / 2.9 / 5.1 |
   | Storm Hammer's Charged Slam into 24 enemies, the second after it lands (idle: 4) | 17 (75k corners at most) | 12 (46k) |
5. **The arena's walls kept on the card** (built, Jan 2; looks the same). `Views/Arena/ArenaStill.cs` and `VertStill` (the second pass of `View.shader`), for the bosses' own arenas (Docs/Views.md "Arena looks"):
   - A piece of wall goes up once, where it stands in the arena, after its lamps are worked out; a frame sends the order of the pieces it draws and twelve numbers for each (`ArStNumbers`, after the poses in `_GmPose`):
     how it fades, its level in the depth buffer, and this frame's light on it. They were sent corner by corner: about a third of the frame's.
   - The shader leaves out the quads that turn their backs, turns strips and halos to the camera, runs moving pictures along and brings the lights up, as `ArPutPiece`, `ArPutWire`, `ArPut` and `ArHalo` do. A change goes in both.
   - Walls and what's sorted between them are two meshes, so each change from one to the other costs a draw. A piece that touches nothing drawn since the last stretch of walls on the screen goes with that one
     (`ArStillUnder`, `ArStillClear`): 3 stretches in most arenas where there were 17 to 25 (the storm coast: 15 for 46).
   - The old way draws only the pieces that glitch, load in or fall apart right now (`ArWhole`: the rest stay on the card, or every break between waves would send the whole map each frame), a new piece's first frames, and all of them without the card. Crates and pits still go up each frame.
   - **The floor too** (slabs and paint; looks the same): all of it shares one piece number, and a frame sends only which triangles it draws (`ArFloorRun`, `ArFloorPart`). Drawn the old way only while it loads in, glitches or falls apart (`ArFloorFx`).
   - **A changed map is laid again only near the change** (`ArenaKeep.cs`; looks the same): a stretch of wall, a top, a pillar or a slab with nothing changed within 160 px keeps its pieces, and its light where no changed wall's or lamp's reaches. What a theme lays must go by no more than that; the rest belongs in its `DressFloor`. `Tools/Preview/relay.sh` checks it. A breach's room opening took one frame of 120 to 190 ms in the tools, and now under 30 (the enemies' steering spots, `Layouts.MakeWaypoints`, were 30 of them).
   - **And laid over frames** (`ArLayBegin`, `ArLayOn`): about 400 new pieces a frame (`ArLayPieces`), into lists of its own, while the arena is drawn as it was; then the new one takes its place whole, 4 or 5 frames after the change. If the map changes again meanwhile, that laying is dropped and the next done at once. A theme lays into `arPieces` and the rest as ever.
   - **A new area's light is spread over frames** (`ArLitNow`): 400 quads a frame (`ArLightQuads`); a piece that waits is drawn with the light it had, or without lamps, and isn't on the card yet. A whole laying lights all at once, and so do the preview tools' stills (`LIGHTQUADS=<n>` overrides). Standing in a brand-new area, the frame of the change went from 60 to 100 ms to 10 to 40 in the tools, with this and the laying spread.
   - **Lit ahead** (`ArLightAhead`): while rooms you placed wait for the wave, the pieces round them are lit a few each frame behind the build map and sent in one go, so the arrival tour's camera finds them ready. The doorway of a room that waits is cut as it's placed (`PvDoorway`), not as its door slams, so the arena is laid once. Measure it with `PERFBUILD` (HANDOFF.md §3): the tour's worst frame went from 67 to about 14 ms there, its average from 22 to 9.

   | Preview ms, drawing (Jan 2, steps 2 and 5) | Before | After |
   |---|---|---|
   | The Devourer and a hero | 13.8 | 2.0 |
   | The Hive Queen and a hero | 6.0 | 1.8 |
   | 3 players, 14 enemies, the Warden's arena | 13.1 | 10.7 |

## Light from shots, blasts and beams (Dec 27)

Each figure's pose starts with the three lights that reach it best (`FlPut`, `Views/Models/FigureLight.cs`), two texels each: from its feet to the light and one over
its reach; its colour times its strength. `Lamps` in `Figures.shader` adds them at each corner, with a rim where the figure turns from the camera, so a blast behind it shows.
The lights are the ones on the floor and walls (`LightingLook.cs`: walls block them, the Glow setting dims them), and beams (`FlBegin`). Models posed on the processor don't have it,
so `gpu.py`'s two versions differ there (`FIGLIGHT=0` to compare them without), nor does `GPULIGHT=pixel`.

## A new model

It is posed on the card without a line of its own if it's drawn between `MsBegin` and `MsEnd` (or `MsAgain`) with the kit: `BmDraw`, `FigureDraw`, `MsBlob`, `MsLimb`, `MsBox`,
... `Tools/Models/check.py` (CI) fails on model code that goes around it: triangles or meshes of its own, or `M3Begin` and `M3Flush` (first person's plain solids).
A new kind of shape for the kit needs a line in both ways: beside `if (gmOn)` in `Sculpt.cs`, and in `GpuModels.cs`. A change to the light goes in `MsShade` and in `Figures.shader`'s `Shade`.
A model partly under the floor (`m3Rise` below 0: a boss climbing out of it) is cut off there: `MsKept.Cut`, in `GmPlace` for `Figures.shader`, and `MsCut` for the way without it.
One falling down a pit (`MsKept.Hole`, drawn between `PvFallBegin` and `PvFallEnd`, `Views/Projection/Holes.cs`) shows whole over the floor, and under it only through the opening: `GmDrawKept` puts the hole's boxes
after the pose in `_GmPose`, the same slot of `GmPlace` says where (2 and up), and the shader's `Pit` looks along each pixel's way from the eye; `PvCutKept` for the way without it.
Not models, so drawn by step 1 with the arena: the Mystery Door's plain blocks (only without its model, `MysteryVault.cs`), weapons and shots drawn as reliefs (`Relief.cs`, `Turned.cs`).

**Colours of a solid part are fully solid** (alpha 1). One even 5% see-through has the whole figure drawn again with its see-through parts: 5 draw calls, not 1 (the inmate number did that to every Rioter, Thug and Shiv).

**Flicker** (two surfaces in one place, each on top by turns): keep a layer 0.1 or more clear of what it lies on (`grip(..., over=<the pole's radius>)` in `weapon_kit.py`), or give it a
bias (`on(m, bias)`, `m3Bias`). `Tools/Preview/flicker.sh [Weapon ...]` finds it on every held weapon and its player: a number a pose, and a picture with the fights in magenta.

## Pictures

The arena's own looks (Docs/Views.md "Arena looks") are the only textured part: one sheet a frame (`_PvArt`), laid on corners marked by 4 more in `look.w`
(`PvArtLook`; under that its level in the depth buffer), their place on it as a second stream. The shader has a version with it (`PV_ART`) that's only switched on when a frame has such corners.
A place left of 0 is paint (the picture is how much of it there is, in the corner's colour); under 0 a cut-out: how much of it there is lies `_PvArtCut.x` further down the sheet (its y and z: the pictures' contrast, put on once they're lit).

Each sheet has a second one for its **relief** (`_PvArtBumps`, half as big, the same places): which way each pixel faces, and how bright a hard moon leaves it against the soft light the
sheet was baked in. A corner's colour is then the arena's own light only; the lamps' light and the way it comes from travel beside its place on the sheet, three numbers to a float
(`ArPack`, `PvThree`), and the shader lights every pixel with them. So a brick's edge catches the lamp next to it, at one more texture read a pixel. 0 for the way: no relief, all the light is in the corner's colour.

   | A fight of 24 s, 3 players, about 19 enemies (Jan 2, shared corners, solids and bends) | Corners a frame | Preview ms, drawing |
   |---|---|---|
   | The Warden's arena | 21.9k, now 12.6k | 6.3, now 5.9 |
   | The Hive Queen's | 18.7k, now 11.0k | 5.4, now 4.8 |
   | The Reaper of Dusk's | 20.9k, now 11.6k | 6.2, now 6.0 |

   What's still sent is many small effects, each with its own code: standing rings, streaks, smears, flames. No one of them is much of a frame.

## When it isn't used

Models as triangles (step 1): F1, World, "Models posed on the graphics card" off (PlayerPrefs `view_pose`), after an error while posing, or with no depth buffer.

The processor's version stays (`PvDrawRuns`) and draws when there's no shader (the preview tools), with GL immediate mode (`gl_batch` 0), after an error in the
new one, or with F1, World, "3D view on the graphics card" off (PlayerPrefs `view_gpu`). A change to how the view looks goes in both: `PvOut` and `View.shader`.

## Checking it without Unity

`GPU=1 VIEW=3d Tools/Preview/shot.sh <name> hud ...` writes the frame down as it goes to the card (and the arena's sheet, `<name>.sheet`), and the processor's version of it; `python3 Tools/Preview/gpu.py <name>`
draws both with OpenGL, the first with the real `View.shader` and `Figures.shader`, and says how many pixels are apart. The recorder's line names any model that still goes
as triangles. `<name>-bloom.png` has the game's bloom over it (the real `Bloom.shader`). `GPU=2`: step 1 (0-8 of 921,600 pixels off by more than 8 of 255). `GPULIGHT=pixel`: light at each pixel. `GPUFINE=0`: the processor's version as coarse as in the game.
Step 2 differs along edges by a pixel (no triangle order), and where it's more right than the old way.

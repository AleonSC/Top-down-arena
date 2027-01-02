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
   - Solid and light parts share one blend (colour times opacity; light covers nothing), so only figures split the drawing.
   - Haze, the fade over the HUD and the hole round you are worked out per pixel: no walls cut into small triangles any more.
   - Nothing small is left out any more: thin edges the processor's version skipped to save time are drawn.
2. **Posing on the card** (built). `Views/Models/GpuModels.cs` and `Figures.shader` (`View.cginc`: the camera, shared with `View.shader`):
   - A Blender model's corners go up once; each frame sends only its pose: where each group or bone is, its bend and its colours (`_GmPose`, one texture a frame).
   - The kit's calls are the same. Between `MsBegin` and `MsEnd`, `BmDraw` and `FigureDraw` note a pose, `MsSkin`, `MsFlat` and `MsSheet` (all the solids built in
     code) give the card their corners. A shape bent by code (`bmWarp`) goes as corners too, but not cloth
     hung with `BmCloth` (capes, robes, tails): that is a group like any other, with eight more texels for how it hangs (`GmClothSet`), and `Cloth` in the shader bends it as `BmClothAt` does (Jan 2).
     Its faces turned away are left out by which way round each was before it was bent (`rest`). A change to how cloth hangs goes in both.
   - A depth buffer hides what's behind, so nothing is sorted: the altar's pillar, the riot shield's stripes and the Colossus's stones lose the wrong patches they had.
     Each model has a slice of it, so models still cover one another in the order they stood in. Solid ones are drawn first, near to far.
   - A player's body and weapon (with the arms) are two models that share one slice (`pvJoin`), or one of them would cover all of the other. The weapon is never sorted
     further back than the body, or what's drawn between them (the glow on the floor) would cover the body; `Tools/RenderCheck/juice.sh held` checks it.
   - A slice reaches as far as its model does (`MsKept.Reach`; `pvJoinReach` for the two that share one), and there are no more slices than models: the finer
     the depth, the closer two surfaces may lie before they flicker.
   - Faces turned away from the camera are left out of solids and cloth built in code: a solid there is ordered by its middle, so its far side would fight with its near one.
   - The lit edge is the model once more, a little bigger, behind it. Faces without an edge (`ink=False` in `warden_kit.py`) keep none.
   - See-through parts come last; a faint model (a ghost, an echo) shows only its nearest faces, so its inside doesn't show through.
   - A model with more than 400 corners built in code (`GmHeavy`) is built every few frames, as before; the rest, and every player's body (or its
     arms and weapon would move without it), are posed every frame.
3. **More of the solids built in code** kept on the card, where it pays: the Infall and the players.
4. **Round things and lights on the card** (built, Jan 2; looks the same, with rounder rims). `Views/Projection/CardDiscs.cs` and `Round` in `View.shader`:
   - A disc on the floor or facing the camera (`Circle`, `GlowDisc`, `EfPuff`, a shot's shadow, halo, ball and core) goes up as one square; its rim and its shading are worked out
     for each pixel. It was 24 to 72 corners. A light's fan is one triangle a ray, all its bands worked out by the pixel, so a busy frame keeps them all.
   - Each corner's place in its disc and how that fades share the stream the arena's pictures use, marked by 8 more in `look.w` (`PvDiscLook`).
   - A boss shot's spinning spikes are kept as they were drawn for that size, colour and turn (`PvStamp`, to 3 degrees) and put back where the next one is.
   - Where a hole in the floor cuts them, or without the card, they are triangles as ever (`PvRounds`). A new kind of round shape: `PvDisc` where it would draw its fan.

   | Preview ms, drawing (Jan 2) | Before | After |
   |---|---|---|
   | One Eclipse, 200 shots up | 15 | 8 |
   | 24 Shades (with step 2's cloth) | 20 | 8 |
   | 24 Grave Callers (the same) | 19 | 9 |
   | 24 Blade Dancers (the same) | 17 | 7 |
   | 8 enemies, Twin Rifle / Grenade Launcher / Storm Hammer | 4.4 / 5.1 / 9.9 | 2.9 / 2.9 / 5.1 |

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

**Flicker** (two surfaces in one place, each on top by turns): keep a layer 0.1 or more clear of what it lies on (`grip(..., over=<the pole's radius>)` in `weapon_kit.py`), or give it a
bias (`on(m, bias)`, `m3Bias`). `Tools/Preview/flicker.sh [Weapon ...]` finds it on every held weapon and its player: a number a pose, and a picture with the fights in magenta.

## Pictures

The arena's own looks (Docs/Views.md "Arena looks") are the only textured part: one sheet a frame (`_PvArt`), laid on corners marked by 4 more in `look.w`
(`PvArtLook`; under that its level in the depth buffer), their place on it as a second stream. The shader has a version with it (`PV_ART`) that's only switched on when a frame has such corners.
A place left of 0 is paint (the picture is how much of it there is, in the corner's colour); under 0 a cut-out: how much of it there is lies `_PvArtCut.x` further down the sheet (its y and z: the pictures' contrast, put on once they're lit).

Each sheet has a second one for its **relief** (`_PvArtBumps`, half as big, the same places): which way each pixel faces, and how bright a hard moon leaves it against the soft light the
sheet was baked in. A corner's colour is then the arena's own light only; the lamps' light and the way it comes from travel beside its place on the sheet, three numbers to a float
(`ArPack`, `PvThree`), and the shader lights every pixel with them. So a brick's edge catches the lamp next to it, at one more texture read a pixel. 0 for the way: no relief, all the light is in the corner's colour.

## When it isn't used

Models as triangles (step 1): F1, World, "Models posed on the graphics card" off (PlayerPrefs `view_pose`), after an error while posing, or with no depth buffer.

The processor's version stays (`PvDrawRuns`) and draws when there's no shader (the preview tools), with GL immediate mode (`gl_batch` 0), after an error in the
new one, or with F1, World, "3D view on the graphics card" off (PlayerPrefs `view_gpu`). A change to how the view looks goes in both: `PvOut` and `View.shader`.

## Checking it without Unity

`GPU=1 VIEW=3d Tools/Preview/shot.sh <name> hud ...` writes the frame down as it goes to the card (and the arena's sheet, `<name>.sheet`), and the processor's version of it; `python3 Tools/Preview/gpu.py <name>`
draws both with OpenGL, the first with the real `View.shader` and `Figures.shader`, and says how many pixels are apart. The recorder's line names any model that still goes
as triangles. `<name>-bloom.png` has the game's bloom over it (the real `Bloom.shader`). `GPU=2`: step 1 (0-8 of 921,600 pixels off by more than 8 of 255). `GPULIGHT=pixel`: light at each pixel. `GPUFINE=0`: the processor's version as coarse as in the game.
Step 2 differs along edges by a pixel (no triangle order), and where it's more right than the old way.

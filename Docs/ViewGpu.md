# The 3D view on the graphics card (design)

Status: **step 1 built** (Dec 24): the camera, the fades and the haze are a shader, and figures stay on the card. Step 2 is next, on the owner's go.

The 3D view was drawn on the processor: every triangle of every frame through the camera, cut, hazed and sent to the graphics card again.
That was most of what a fight cost, for every faction, not only the Warden's.

## Measured

One frame's drawing code in the preview tools (mono, 1080p, zoom 1.5): good for comparing the two, not for reading off frame times in the game.

| Scene | Before | Step 1 | Draw calls |
|---|---|---|---|
| Empty hub | 10-16 ms | 8 ms | |
| 40 of the Warden's faction | 27-35 ms | 16 ms | 99 |
| 40 of the Infall | 22-30 ms | 12-16 ms | 99 |
| The Warden alone | 13-17 ms | 10-15 ms | 9 |
| A wave 12 fight, 2 players | | | 341 -> 130 |

## Steps

1. **The camera on the card** (built; looks the same). `ProjectionGpu.cs` and `Assets/Resources/Shaders/View.shader`:
   - The frame is still collected and sorted far to near (`pvRuns`), then goes up once as one mesh with one list of corners in that order.
   - A figure (`MsKept`) has a mesh of its own, sent only when it's built anew; drawing it is one call with its place as the matrix.
   - Solid and light parts share one blend (colour times opacity; light covers nothing), so only figures split the drawing.
   - Haze, the fade over the HUD and the hole round you are worked out per pixel: no walls cut into small triangles any more.
   - Nothing small is left out any more: thin edges the processor's version skipped to save time are drawn.
2. **Posing on the card** (needs the owner's look decision): the Blender models go up once, bones and colours each frame; light in the shader, the lit
   edge as a slightly larger shell behind the figure, a depth buffer. Full detail and a fresh pose every frame. Expected: another 3-5 ms in a 40 fight.
   Cloth and other bends done in code need a second way.
3. **The figures sculpted in code**, where it still pays.

## Pictures

The arena's own looks (Docs/Views.md "Arena looks") are the only textured part: one sheet a frame (`_PvArt`), laid on corners marked by `look.w` = 2
(`PvArtLook`), their place on it as a second stream. The shader has a version with it (`PV_ART`) that's only switched on when a frame has such corners.

## When it isn't used

The processor's version stays (`PvDrawRuns`) and draws when there's no shader (the preview tools), with GL immediate mode (`gl_batch` 0), after an error in the
new one, or with F1, World, "3D view on the graphics card" off (PlayerPrefs `view_gpu`). A change to how the view looks goes in both: `PvOut` and `View.shader`.

## Checking it without Unity

`GPU=1 VIEW=3d Tools/Preview/shot.sh <name> hud ...` writes the frame down as it goes to the card (and the arena's sheet, `<name>.sheet`), and the processor's version of it; `python3 Tools/Preview/gpu.py <name>`
draws both with OpenGL, the first with the real `View.shader`, and says how many pixels are apart (step 1: 0-27 of 921,600 off by more than 8 of 255 in real fights, all on thin lines or at the screen's edge).

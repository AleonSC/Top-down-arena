# The Warden in Blender (trial)

Status: **trial built (Dec 24)**: the Warden, in the 3D view. On by default; F1, World, "Blender Warden (3D view)" switches back to
the figure built in code. Waiting for the owner's pick. Top-down is unchanged.

The Thug came the same day from another session by another road (Docs/Models3D.md, "Made in Blender"): a .blend with a skeleton and clips.
The Warden is a script whose parts his pose code places, so his hands keep the exact reach of his attacks. One road for both is an open question.

## Why

The sculpted figures (Docs/Models3D.md) are built from blobs, limbs and boxes in C#. Blender gives cloth laid on a body, bevels, creases,
real hands and faces, and soft shadows baked into the folds, which code solids can't.

## How it works

1. `Tools/Blender/<model>.py` builds the model with `warden_kit.py` (Blender's Python package: no window, no `.blend` file; the script is the source).
2. `Tools/Blender/build.sh warden` (about 10 s; the first run installs Blender) writes `Assets/Resources/Models/Warden.bytes`.
3. `BlenderModel.cs` loads it, places its groups by pose, and lights, sorts and edges it with the Sculpt kit: same light, neon edge,
   hit flash and tints as every other figure.
4. `WardenBlender.cs` has his poses: the same hands and reach as before, plus a lean and turn from the waist, elbows in one piece, a coat that streams.

## Rules for a model

- Frame as in `Sculpt.cs`: x ahead, z up, about 50 tall. Groups are what the game moves by itself (body, head, arm, fist, baton...).
- Three finenesses (`Q.k`): 240 px and up, 80 px and up, smaller. The Warden standing: 16,000 / 9,600 / 5,900 triangles, half of them shown.
- No depth buffer: faces are sorted by their middles. Long faces are cut (`longest`), things lying on others get a `bias`, and trim takes
  no part in the outline (`on(...)`: `ink=False`).
- `save` prints `INSIDE OUT` for a closed shape whose faces look inward.

## Cost

Drawing the Warden with `DRAWPERF=80 VIEW=3d` in the cloud container (Mono; compare only with each other), over the same scene without him:

| Zoom | Built in code | Blender |
|---|---|---|
| 1.3 | 1.8 ms | 3.8 ms |
| 2 | 3.1 ms | 4.5 ms |
| 3 | 5.5 ms | 8.6 ms |

Fine for one boss at a time; a crowd of enemies would need a much lighter third fineness.

## Previews

`VIEW=3d NINJA=0 MODELCLEAN=1 MODELSHEET=enemies:Warden MODELTURN=0.5 ZOOM=4 CAMAT=600,300 Tools/Preview/shot.sh x hud 1 -50 1`; add
`WARDENOLD=1` for the figure built in code.

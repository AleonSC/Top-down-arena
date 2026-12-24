# The 3D desk menu in Blender (mockup)

Status: **mockup only (Dec 24)**, waiting for the owner's pick; the game doesn't use any of it. Who's playing?'s desk (`Game/DeskScene.cs`,
Docs/DeskMenu3D.md) as modelled parts instead of boxes, with the game's own camera, places and sizes, so clicks, the disk's flight and the
zoom into the glass would still fit.

| `LOOK` | What it is |
|---|---|
| `today` | the game's boxes, colours and lights, rebuilt from the code's numbers (brightness approximate) |
| `graphite` | today's colours: rounded case, sculpted keycaps, a lit drive slot, brushed trim |
| `cream` | a 1989 office PC: warm plastic, two-tone keys, printed legends |
| `clear` | a see-through shell over circuit boards and two lit fans, keys with glowing skirts |

`SHOT`: `main` (the game's camera), `carousel` (the disks out), `menu` (on the way into the glass; `ZOOM=0-1`), `close` (a close-up the game
never shows). `W` width, `SPP` samples, `HUE` the LEDs' hue (0-1; default .535).

| File | What's in it |
|---|---|
| `textures.py` | key legends, desk traces, phone, disk labels and the glass, from the game's fonts and `Tools/Preview` pictures |
| `kit.py` | the desk's frame turned to Blender's, materials, solids (rounded boxes, plates with holes, lofts, tubes) |
| `desk.py` | the scene: room, stand, monitor, drive, keyboard, rack, light bar, phone, lights, camera |
| `post.py` | haze, bloom, vignette, Blender's AgX look (`PLAIN=1`: none, as `today`) |
| `uiglow.py` | the beam and halos the game draws on its UI, over a `today` picture |

```bash
MENUT=8.42 DESK=standby Tools/Preview/shot.sh m_standby menu; Tools/Preview/shot.sh m_menu menu
DESK=0 Tools/Preview/shot.sh m_who2d who; DESK=backdrop,4 Tools/Preview/shot.sh m_server menu   # copy to <tex> as standby, menu, who2d, server .png
V=Tools/Blender/.venv/bin/python                       # made by Tools/Blender/build.sh; also: $V -m pip install pillow OpenEXR
$V Tools/Blender/DeskMockup/textures.py <tex> <tex>
LOOK=graphite SHOT=main W=960 SPP=16 $V Tools/Blender/DeskMockup/desk.py <tex> out.exr   # 20 s
$V Tools/Blender/DeskMockup/post.py out.exr out.png
```

## If it's built

Meshes exported per part (the monitor, drive, keys and disks stay separate objects, as now), light baked in two layers: the lamp, and the LEDs
in grey so the phone's hue can tint them. Blender only, to be faked or dropped in the built-in pipeline: bloom, the soft background, the floor's
mirror, the haze.

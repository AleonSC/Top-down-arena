# The 3D desk menu in Blender

Status: **the cream one is in the game (Dec 24)**, with a mouse in place of the trackpad (`Game/DeskCream.cs`, `Game/DeskMouse.cs`); the other looks
are mockups that weren't picked. Who's playing?'s desk (`Game/DeskScene.cs`,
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
| `bake.py` | the cream desk's light for the game: a picture a layer from the game's camera, the lamps' and the LEDs' apart |
| `shapes.py` | its meshes (backs the camera never sees left out), the mouse's lead's bend, where the servers' lights are |
| `layers.py` | the bloom, haze and dark corners put into each layer; the film look as `Desk.shader` computes it |
| `pack.py` | both into `Assets/Resources/Desk/CreamDesk.bytes` (the format is described in it) |

```bash
MENUT=8.42 DESK=standby Tools/Preview/shot.sh m_standby menu; Tools/Preview/shot.sh m_menu menu
DESK=0 Tools/Preview/shot.sh m_who2d who; DESK=backdrop,4 Tools/Preview/shot.sh m_server menu   # copy to <tex> as standby, menu, who2d, server .png
V=Tools/Blender/.venv/bin/python                       # made by Tools/Blender/build.sh; also: $V -m pip install pillow OpenEXR
$V Tools/Blender/Desk/textures.py <tex> <tex>
LOOK=graphite SHOT=main W=960 SPP=16 $V Tools/Blender/Desk/desk.py <tex> out.exr   # 20 s
$V Tools/Blender/Desk/post.py out.exr out.png
```

## Into the game

After a change to the cream desk (`<work>` is any empty folder; `SCALE=.25 SPP=24` for a quick try, `ONLY=keys,kb` for some layers):

```bash
for p in lamp led; do PART=$p SPP=48 $V Tools/Blender/Desk/bake.py <tex> <work> & done; wait   # 40 minutes on 4 cores
$V Tools/Blender/Desk/shapes.py <tex> <work>
$V Tools/Blender/Desk/pack.py <work>
Tools/Preview/desk3d.sh cream                                                                   # the game's scene and shaders, as a PNG
```

The glass, disks, phone screen and lights that blink are the game's own (`bake.py` leaves them out or dims them): keep the places in
`desk.py` equal to `DeskScene.cs`'s, or clicks and the zoom miss.

# The 3D view's arena in Blender (mockup)

Status: **mockup only (Dec 24)**, waiting for the owner's pick; the game doesn't use any of it. The 3D view (F8) as modelled walls, floor, crates
and light instead of flat boxes. Map, sizes, camera, figures and shots are the game's own, exported from a running fight, so sight lines and
cover are today's.

| `LOOK` | What it is |
|---|---|
| `steel` | today's colours: armoured panels, vents, hazard ends, lit seams in a wet steel deck |
| `cellblock` | the Warden's prison: painted concrete, cell doors, bulkhead lamps, razor wire, wooden crates |
| `circuit` | a circuit board: the walls are chips on pins, the crates capacitors, the floor copper traces |
| `glass` | today's outlines as real glass blocks with lit edges on a black mirror floor |

`SHOT`: `play` (the game's camera, zoom 1.5), `wide` (zoom 1), `close` (a low angle the game never shows). `W` width, `SPP` samples,
`BLEND=<file>` saves the scene to open in Blender (4-8 MB), `ONLYBUILD=1` skips the render, `BORDER=x0,x1,y0,y1` renders a part.

| File | What's in it |
|---|---|
| `scene.py` | builds the preview tool in a patched copy of the source and writes one frame down: walls, props, turrets, shots, camera, whole figures |
| `MockDump.cs.txt`, `ShotArenaMock.cs.txt` | what it adds to that copy: the writer, and the fight (three players against the Warden's faction) |
| `solids.py` | wall outlines from the game's boxes, places along a wall face, bevelled solids |
| `stage.py` | what the looks share: materials, figures, shots, lights, camera, the deck outside |
| `looks.py` | the four looks |
| `arena.py` | builds one look and renders it; `../DeskMockup/post.py` finishes it |

```bash
V=Tools/Blender/.venv/bin/python; A=Tools/Blender/ArenaMockup      # made by Tools/Blender/build.sh; also: $V -m pip install pillow OpenEXR
export MOCKFIGHT=1 NINJA=0 HUDMODE=2 MAPVIEW=2,2,1
ZOOM=1.5 CAMAT=800,440 $V $A/scene.py <work> play; ZOOM=1 $V $A/scene.py <work> wide     # PICTURE=1: the game's own picture instead
LOOK=steel SHOT=play W=960 SPP=12 $V $A/arena.py <work> out.exr            # 15-20 s
HAZE=.05 BLOOM=.7 $V Tools/Blender/DeskMockup/post.py out.exr out.png
```

## If it's built

Wall pieces per 36-unit cell (straight, corner, end, door, vent) and floor plates as meshes, light baked per map. Blender only, to be faked or
dropped in the built-in pipeline: the floor's mirror, shots lighting the floor, see-through glass over glass (`glass` costs the most), bloom, haze.

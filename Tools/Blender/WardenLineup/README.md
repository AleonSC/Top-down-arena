# The Warden's lineup in 3D

Status: **models only (Dec 24)**. Sixteen Blender figures of the Warden's faction, sculpted by these scripts in the look of the 3D view's
own figures (`Game/Views/Models/SculptedPrison.cs`, `ThugModel.cs`, `RiotCaptainModel.cs`, `WardenBlender.cs`): same proportions, colours,
weapons and neon edge. They have one pose each and no rig, so the game doesn't draw these; its officers, Turnkey, Rioter and Shiv are light, rigged ones made
from the same parts (`../prisonfolk.py`), so a change to `parts.py` or `lineup.py` reaches them the next time they're built. The other Blender models
it draws (Thug, Riot Captain, Riot Shield, Warden) are the other scripts in `Tools/Blender` (Docs/Models3D.md "Made in Blender", Docs/BlenderModels.md).

| File | What's in it |
|---|---|
| `lineup.py` | The figures, one function each (`@figure(name, edge colour, size)`), and where they stand together (`PLACES`) |
| `parts.py` | What they share: heads, hands, boots, clothes, caps, belts, weapons |
| `clay.py` | The sculpting kit: distance fields blended, creased and cut, then meshed |
| `stage.py` | Blender's side: meshes, materials, lights, floor, camera |
| `glow.py` | The neon edge, drawn onto a finished picture |
| `make.py` | Builds, pictures and exports |

## Running it

Blender's Python module does the work; no Blender window needed. `python3 -m venv v && v/bin/pip install bpy numpy pillow scipy scikit-image`
(the Python version your `bpy` asks for; made with bpy 5.3 on Python 3.13), then, with output in `Tools/Blender/WardenLineup/out/` (`OUT=<folder>` to change it):

```bash
v/bin/python make.py build Guard,Thug            # Guard.blend, Thug.blend: full detail, 1-3 million triangles, 1-2 minutes each
DRAFT=1.6 v/bin/python make.py shot Guard        # builds a coarser Guard fast and takes its portrait
FRESH=0 YAW=2.6 v/bin/python make.py shot Guard 900 1000 24   # one already built, from behind (PITCH, ZOOM, AT=x,y,z)
v/bin/python make.py export Guard                # Guard.glb: about 60,000 triangles (shield bearers 100,000), colours and shade in the vertices
v/bin/python make.py group 2400 900 32           # everyone built so far, together
```

## Frame

A figure is modelled in the game's own frame and units (`SculptedPrison.cs`): x ahead, y toward the viewer's right as it faces you, z up,
about 52 units tall. `stage.to_blender` turns that to Blender's (it faces -Y, 0.04 m a unit). The Riot Captain and the Warden are larger by
the third argument of `@figure`; in the game the size comes from the enemy's radius.

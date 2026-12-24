# Arena kits: a boss's own look for the 3D view

Status: **in the game** (Dec 24): `cellblock.py`, the Warden's. The other bosses keep the plain walls until they get a theme (Docs/Views.md "Arena looks").

A kit is one picture with every piece on it, baked flat in Blender from the mockup's materials (`../ArenaMockup/materials.py`): wall panels, doors,
slabs, wall tops, crate boards, lettering. The game lays the pieces by rule along whatever walls a map has (`Assets/Scripts/Game/Views/Arena/`), so a
room drawn in the Cell Editor gets the look with nothing to set up.

```bash
Tools/Blender/build.sh cellblock                   # writes Assets/Resources/Arena/Cellblock.bytes, about 3 minutes
cd Tools/Blender/ArenaKit; V=../.venv/bin/python
ONLY=door0,slab1 SHEET=look.png $V cellblock.py    # just those pieces, to look at while you work on one
```

To see it in the game's own drawing: `GPU=1 VIEW=3d WALLBOSS=Warden MOCKFIGHT=1 NINJA=0 HUDMODE=2 MAPVIEW=2,2,1 ZOOM=1.5 CAMAT=800,440 [CAMROTANG=<deg>]
Tools/Preview/shot.sh x hud 1 1 3`, then `python3 Tools/Preview/gpu.py x`.

A new theme: a script like this one, a class like `CellblockTheme` (which piece goes where, its light), and its boss in `ArThemeOf` (`ArenaKit.cs`).

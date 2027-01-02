# Arena kits: a boss's own look for the 3D view

Status: **in the game** (Dec 24): `cellblock.py`, the Warden's, `comb.py`, the Hive Queen's, `cathedral.py`, the Twin Reapers', `opera.py`, the Duelist's, and (Dec 25) `sunmoon.py`,
the Eclipse's, `basalt.py`, the Colossus's, `graveyard.py`, the Lich's, `horizon.py`, the Singularity's, `stormcoast.py`, the Storm Herald's, and `throat.py`, the Devourer's. The other bosses keep the plain walls until they get a theme (Docs/Views.md "Arena looks").

A kit is one picture with every piece on it, baked flat in Blender from the mockup's materials (`../ArenaMockup/materials.py`, `wax.py`, `chapel.py`, `theatre.py`, `temple.py`, `columns.py`, `churchyard.py`, `harbour.py`, `tissue.py`): wall panels,
floor, wall tops, crates, what hangs on the walls. The game lays the pieces by rule along whatever walls a map has
(`Assets/Scripts/Game/Views/Arena/`), so a room drawn in the Cell Editor gets the look with nothing to set up.

Every kit is also saved as `Tools/Blender/Arenas/<Name>.blend`, its pieces modelled and set out in rows, to open in Blender (Docs/BlenderModels.md "The .blend files"): commit it with the kit.

```bash
Tools/Blender/build.sh comb                        # writes Assets/Resources/Arena/Comb.bytes, about 5 minutes; or cellblock, cathedral, opera, sunmoon, basalt, graveyard, stormcoast (8 minutes), throat (18 minutes); horizon, 20 seconds
cd Tools/Blender/ArenaKit; V=../.venv/bin/python
ONLY=door0,slab1 SHEET=look.png $V cellblock.py    # just those pieces, to look at while you work on one; SPP=10: rough and quick
FROM=../../../Assets/Resources/Arena/Cellblock.bytes ONLY=door0,slab1 $V cellblock.py    # bakes only those anew, the rest as in that kit, and writes the whole kit
```

| A piece is | |
|---|---|
| `PICTURE` | a square of wall or floor, all of it |
| `PAINT` | how much of it there is, in any colour (lettering, wire) |
| `CUT` | cut out, in its own colours (honey, leaves, lamps, stained glass, masks): how much there is lies under it on the sheet |
| `LIT` | only what shines in it (magma), and what that throws on the rest: a cut-out, there as far as it shines; laid lit by itself over the same piece as a `PICTURE` |

Beside each picture goes its **relief**, half as big, baked at the same time: which way every place on it faces, and how dark a hard moon would leave it. The game lights the picture with it
(Docs/ViewGpu.md "Pictures"), so build real depth into a piece (joints, bevels, tilted stones), not just its colour. Metal is as bright as the way it faces says (a moon alone
leaves it nothing to mirror). Flat for `PAINT` and `LIT`; a kit that paints its pictures itself (`horizon.py`) has none. `SHEET=look.png` writes `look-relief.png` too.

`bake.py` takes the pieces (four at once) and writes the sheet; a kit's script says how each is built. Pieces that carry on into each other with no
joint, and pictures that repeat with no seam: `rounded` (`../ArenaMockup/materials.py`). A wall seen a little from above and drawn pulled up again: `basalt.py` and `throat.py`, `slant`.

`horizon.py` models nothing: each piece is painted by numpy and given to `bake.py` as it is, its 8 px margin included. Its strips of light repeat every 504 units and go on for
36 more, so the game can slide them along without a joint (`ArQuad.Flow`).

`stormcoast.py` does both: the harbour is modelled, its water painted (falling water, foam, sea: strips that repeat; spray, lightning: single pictures). What stands out from a wall is
taken looking down 40 degrees (`leaning`), as the game's camera does, and drawn upright at its full height, turned to the camera or flat on the wall. `wave<which><moment>`: a breaking wave at six moments.

To see it in the game's own drawing: `GPU=1 VIEW=3d WALLBOSS=Warden MOCKFIGHT=1 NINJA=0 HUDMODE=2 MAPVIEW=2,2,1 ZOOM=1.5 CAMAT=800,440 [CAMROTANG=<deg>]
Tools/Preview/shot.sh x hud 1 1 3`, then `python3 Tools/Preview/gpu.py x` (the Hive Queen's: `WALLBOSS=HiveQueen MOCKFIGHT=hive`, or `=queen`; the Twin Reapers':
`WALLBOSS=ReaperOfDusk MOCKFIGHT=cult`, or `=twins`; the Duelist's: `WALLBOSS=Duelist MOCKFIGHT=court`, or `=duel`;
the Eclipse's: `WALLBOSS=Eclipse MOCKFIGHT=penumbral`, or `=eclipse`; the Colossus's: `WALLBOSS=Colossus MOCKFIGHT=quarry`, or `=colossus`; the Lich's: `WALLBOSS=Lich MOCKFIGHT=horde`, or `=lich`;
the Devourer's: `WALLBOSS=Devourer MOCKFIGHT=larder`, or `=devourer`;
the Singularity's: `WALLBOSS=Singularity MOCKFIGHT=infall`, or `=hole`; the Storm Herald's: `WALLBOSS=StormHerald MOCKFIGHT=squall`, or `=herald`, `MOCKTIME=<s>` for another moment of his storm). `MOCKHEAVY=1`: every other crate a heavy one.

The game puts a contrast curve on the lit pictures (`ArTheme.Deep`, `Gain`), so bake paler and less saturated than you want to see it: what is 0.7 of white here comes out as white.

A new theme: a script like these, a class like `CombTheme`, `SunMoonTheme`, `BasaltTheme`, `ThroatTheme`, `HorizonTheme` or `StormCoastTheme` (which piece goes where, its light; what they share is in `ArenaParts.cs`), and its boss in `ArThemeOf` (`ArenaKit.cs`).

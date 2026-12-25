# The 3D view's arena in Blender (mockup)

Status: **`cellblock` picked for the Warden and in the game (Dec 24)**, built as a kit laid by rule (`../ArenaKit/`); the other three are ideas for the
other bosses, mockup only. **`comb` picked for the Hive Queen and in the game (Dec 24)**, the same way; `apiary` and `royal`, her other two, are mockup only.
**`cathedral` picked for the Twin Reapers and in the game (Dec 24)**; `harvest` and `chains`, their other two, are mockup only.
**The Singularity's second round, `horizon` and `moon`, waits for the owner's pick**; the first three (`orrery`, `torn`, `collider`) were turned down (Dec 25). The 3D view (F8) as
modelled walls, floor, crates and light instead of flat boxes. Map, sizes, camera, figures and shots are the game's own, exported from a running fight, so sight lines and
cover are today's.

| `LOOK` | What it is |
|---|---|
| `steel` | today's colours: armoured panels, vents, hazard ends, lit seams in a wet steel deck |
| `cellblock` | the Warden's prison: painted concrete, cell doors, bulkhead lamps, razor wire, wooden crates |
| `circuit` | a circuit board: the walls are chips on pins, the crates capacitors, the floor copper traces |
| `glass` | today's outlines as real glass blocks with lit edges on a black mirror floor |
| `comb` | Hive Queen, wild comb: wax walls of cells (open, honey, capped, grubs), honey run over the tops, queen cells, a branch along the rim, a dark comb floor |
| `apiary` | Hive Queen, a beekeeper's yard at dusk: stacked painted hives with lit entrances and panes, tin lids, lanterns, honey-jar crates, flagstones, lavender |
| `royal` | Hive Queen, her hall: black lacquer in a gold honeycomb, amber panes, gilt bees, honey in glass pipes, stingers along the rim, aubergine marble |
| `cathedral` | Twin Reapers, their chapel at twilight: dressed stone, stained-glass lancets lit from behind, niches of candles, banners, iron cresting, slate ledgers with a brass moon and sun in the middle, reliquary chests |
| `harvest` | Twin Reapers, the barn they reap from: old boards on fieldstone, thatch, crossed scythes, wheat in sheaves and wreaths and along the rim, rose and blue lanterns, hay bales, furrowed earth |
| `chains` | Twin Reapers, black glass bound in iron and chain, cracked where a soul pushes at it, their tether wound down the wall tops, crystals in cages, hooked blades along the rim, strongboxes, cut slate |
| `orrery` | Singularity, the observatory whose great orrery caught it: violet enamel bound in brass, portholes onto deep space, clockwork, dials, panels ripped open, gears down the wall tops, broken hoops of its cage along the rim, a brass dial in the floor, instrument cases |
| `torn` | Singularity, the world it pulls apart: layered rock bursting open with light, turf and roots over it, the grass, bent trees and splinters all leaning to the middle, sods lifting off, cracked basalt, blocks held by a band of force |
| `collider` | Singularity, the machine that made it: a violet beam running round every wall through copper coils, magnets seen end on, pale casings, copper bars down the tops, a grid in the floor that bends into the middle, capacitors |
| `horizon` | Singularity, inside the hole: walls as black as its shadow, each edged in bent light that sinks down its face, stars and thin cloud under a dark glass floor, rings where space bends round the middle, black blocks with star trails turning in their tops, its disc burning all round outside |
| `moon` | Singularity, a piece of a moon it has broken, adrift: grey rock and pale dust in hard sunlight, craters, a few splits with violet light in them, crags along the rim, a lander's cargo in gold foil, black sky |

For the bees: their shots are yellow, amber and lime (drawn in the game's own colours), so the floors stay dark or cool; no honey on a floor (a
honey puddle slows you in the game) and no bee drawn on one (it reads as an enemy).

For the Reapers: west of the middle is Dusk's (rose, a crescent), east of it Dawn's (blue, a sun), the sides the two take in their fight; in `chains`
the two alternate instead, panel by panel. No gravestones (the Lich's) and no stars or orbits (the Eclipse's). Floors stay dark and neutral: their
shots are rose, blue and gold.

For the Singularity: its shots are pink, violet and yellow and its wells are small black holes, so floors stay dark and nothing on one looks like a well;
a black hole is only ever seen through a porthole. The first three were too busy (assumed; the owner only said no): the second round keeps the floors and wall tops
plain, so the boss is the brightest and most detailed thing there. No sun or moon (the Eclipse's), and nothing round and lit on a wall top (its disc's orbs).

`SHOT`: `play` (the game's camera, zoom 1.5), `wide` (zoom 1), `close` (a low angle the game never shows). `W` width, `SPP` samples,
`BLEND=<file>` saves the scene to open in Blender (4-8 MB), `ONLYBUILD=1` skips the render, `BORDER=x0,x1,y0,y1` renders a part.

| File | What's in it |
|---|---|
| `scene.py` | builds the preview tool in a patched copy of the source and writes one frame down: walls, props, turrets, shots, camera, whole figures |
| `MockDump.cs.txt` | what it adds to that copy: the writer (the fight, three players against the Warden's faction, is the preview tool's own: `MOCKFIGHT=1`, `Tools/Preview/ShotArenaMock.cs`; `=hive` the Hive Queen's faction, `=queen` herself with her eggs and drones, `=cult` the Twin Reapers' faction, `=twins` the two of them, `=infall` the Singularity's faction, `=hole` itself with two of its wells) |
| `solids.py` | wall outlines from the game's boxes, places along a wall face, bevelled solids |
| `materials.py` | paint, concrete, stencils, wood and lettering, shared with the game's kit (`../ArenaKit/`) |
| `stage.py` | what the looks share: figures, shots, lights, camera, the deck outside |
| `looks.py` | the four looks |
| `hive_looks.py` | the Hive Queen's three |
| `wax.py` | the hexagons, honey and wax they're made of, shared with her kit |
| `reaper_looks.py` | the Twin Reapers' three: the chapel, scythes, chains, thatch |
| `chapel.py` | the chapel's stone, stained glass, candles, banners and chests, and the two signs, shared with their kit |
| `hole_looks.py` | the Singularity's three: portholes, gears and hoops; broken stone, grass and trees; coils and magnets |
| `void_looks.py` | the Singularity's second two: walls and floors as one mesh with the light and colour painted on its corners; broken rock, craters, the sky |
| `arena.py` | builds one look and renders it; `../Desk/post.py` finishes it |

```bash
V=Tools/Blender/.venv/bin/python; A=Tools/Blender/ArenaMockup      # made by Tools/Blender/build.sh; also: $V -m pip install pillow OpenEXR
export MOCKFIGHT=1 NINJA=0 HUDMODE=2 MAPVIEW=2,2,1
ZOOM=1.5 CAMAT=800,440 $V $A/scene.py <work> play; ZOOM=1 $V $A/scene.py <work> wide     # PICTURE=1: the game's own picture instead
LOOK=steel SHOT=play W=960 SPP=12 $V $A/arena.py <work> out.exr            # 15-20 s; the Hive Queen's: MOCKFIGHT=hive WALLBOSS=HiveQueen above, the Reapers' cult and ReaperOfDusk, the Singularity's infall and Singularity
HAZE=.05 BLOOM=.7 $V Tools/Blender/Desk/post.py out.exr out.png
```

## Building another one

As `cellblock`, `comb` and `cathedral` were: `../ArenaKit/README.md`. Blender only, to be faked or dropped: the floor's mirror, shots lighting the floor, see-through glass over
glass (`glass` costs the most), bloom, haze.

"""The Twin Reapers' cathedral kit for the game's 3D view (Assets/Scripts/Game/Views/Arena/CathedralArena.cs): dressed stone, stained glass and
niches of candles, banners, half columns, slate wall tops and floor, the rim's iron cresting, the brass moon and sun, reliquary chests and stone
tombs for crates, each baked in Blender from the mockup's own chapel (../ArenaMockup/chapel.py), all on one picture (bake.py).
Usage: ../.venv/bin/python cathedral.py [out file]     (../build.sh cathedral runs it; about 3 minutes)

What takes a side is baked twice: ..._moon is Dusk's, ..._sun Dawn's. What gives light (glass, candles) is a cut-out of its own, laid over the wall it
belongs to, so the game can keep it bright where the wall is dark."""
import math
from types import SimpleNamespace
from bake import B, CUT, M, PAINT, above, file, front, kit, light, look
from chapel import (banner, candles, chapel, chest, column, courses, cut, dish, lancet_line, ledger, niche, pierced, ringed, roundel, sign, slab, spike,
                    surround, votives, window)
from kit import Mat
from materials import mix, ramp, stencil
from mathutils import Vector
from solids import Edge, W
from wax import around, on_face, on_top

X, Y = 800., 450.                    # where everything is built: Blender's own middle
SIDE = dict(moon=0., sun=1600.)      # a place's x that is Dusk's, one that is Dawn's


def flat(name, color, light=1.):
    """Lit from behind: its colour as it is."""
    m = Mat(name, (0, 0, 0), .4, 0., spec=.2)
    return m.set('Emission Color', (*[v ** 2.2 for v in color], 1)).set('Emission Strength', light).m


def flame(name, middle, rim, light):
    """White hot in the middle, its own colour at the rim."""
    m = Mat(name, (0, 0, 0), .3)
    f = m.n('ShaderNodeLayerWeight')
    f.inputs[0].default_value = .5
    m.link(mix(m, ramp(m, f.outputs['Facing'], .25, .95, 0, 1), middle, rim), 'Emission Color')
    m.set('Emission Strength', light)
    return m.m


m = chapel()
m.flame = flame('Candle flame', (1., .97, .80), (1., .62, .18), 1.)
paint = Mat('Paint', (0, 0, 0), 1.)
paint.set('Emission Color', (1, 1, 1, 1)).set('Emission Strength', 1.)
worn = stencil('Worn carving', (.30, .285, .335), .8)


def wall_of(k=0):
    """Three panels' length of wall; the middle one is the piece, from s = M. `k`: a place of its own, so no two share their dirt."""
    y = Y + k * 200.
    return Edge(Vector((X - M, -y)), Vector((X + 2 * M, -y)))


def band(mat, e, s0, s1, profile):
    """A moulding along the wall, from s0 to s1: profile [(out, up)], bottom to top."""
    for (d0, z0), (d1, z1) in zip(profile, profile[1:]):
        B.put(mat, [e.at(s0, d0, z0), e.at(s1, d0, z0), e.at(s1, d1, z1), e.at(s0, d1, z1)], [(0, 1, 2, 3)])


FOOT = [(2.6, -10), (2.6, 4.4), (1.8, 5.4), (1.8, 7.), (.4, 8.4), (-4.6, 8.4)]
CORNICE = [(-4.6, 58.6), (.2, 58.6), (.9, 59.6), (1.3, 61.4), (2.8, 63.2), (3.2, 64.6), (3.2, 69.6), (2.4, 71.2), (1.2, 72.), (-6, 72.)]


def shell(e, joints=36., up=True):
    """The foot and the cornice along it, in lengths of stone. `up`: carried on past its top, so no sky shows at the picture's edge."""
    B.on(m.dark, e, 0, 3 * M, -9, -4.5, -2, 72)
    if up:
        B.on(m.pale, e, 0, 3 * M, -2, 1.2, 72, 80)
    s = 0.
    while s < 3 * M - 1:
        band(m.dark, e, s + .15, s + joints - .15, FOOT)
        band(m.pale, e, s + .15, s + joints - .15, CORNICE)
        s += joints


# --- the walls --------------------------------------------------------------------------------------------------------------------------------

def brick(k):
    e = wall_of(k)
    shell(e)
    for q in range(3):
        courses(m, e, q * M, M, *e.world((q + .5) * M))
    return lambda: front(e, 1.5 * M, M / 2, M, M)


def openings(k):
    """A pair of lancets' stone: the glass is another piece."""
    e = wall_of(k)
    shell(e)
    for q in range(3):
        mid = (q + .5) * M
        pierced(m.stones[1], e, q * M, (q + 1) * M, 8, 59, [(mid - 15, 20, 15, 36.5), (mid + 15, 20, 15, 36.5)])
        for c in (mid - 15, mid + 15):
            line = lancet_line(20, 15, 36.5)
            B.put(m.lead, [on_face(e, c)(u, v, -3.9) for u, v in line], [tuple(range(len(line)))])
            surround(m, e, c)
    return lambda: front(e, 1.5 * M, M / 2, M, M)


def recess(k):
    e = wall_of(k)
    shell(e)
    for q in range(3):
        niche(m, e, q * M, M, m.stones[1])
    return lambda: front(e, 1.5 * M, M / 2, M, M)


def foot():
    e = wall_of(5)
    shell(e)
    courses(m, e, 0, 3 * M, X, Y)
    return lambda: front(e, 1.5 * M, 4.2, M, 8.4)


def cornice():
    e = wall_of(6)
    shell(e)
    courses(m, e, 0, 3 * M, X, Y)
    return lambda: front(e, 1.5 * M, 65.5, M, 13)


def cope():
    """The cornice from above: from its edge, 3 out, to 5 in."""
    e = wall_of(7)
    shell(e, up=False)
    B.on(m.joint, e, 0, 3 * M, -8, 2.4, 60, 71)

    def aim():
        look(W(X + M / 2, Y + 7 * 200. - 1., 160), (0, 0, -1), (0, 1, 0))
        light((.5, .35, -1.1))
    return aim


# --- what's on them ---------------------------------------------------------------------------------------------------------------------------

GLASS = {True: ((.86, .13, .27), (.60, .05, .20), (1., .36, .42), (.43, .07, .34), (1., .56, .30)), False: ((.16, .29, .92), (.08, .15, .66), (.33, .55, 1.), (.24, .15, .64), (.52, .78, 1.))}


def glazing(sort, k):
    m.glass = {side: [flat('Pane %d%d' % (side, i), c) for i, c in enumerate(cs)] for side, cs in GLASS.items()}
    m.bright = flat('Sign pane', (1., .82, .48))
    e = wall_of()
    window(m, e, 1.5 * M, SIDE[sort] + k * 37, Y + k * 113, k)
    return lambda: front(e, 1.5 * M, 34.5, 22, 41)


def shrine(sort):
    """A niche's inside with its candles lit."""
    import bpy
    e = wall_of()
    line = lancet_line(26, 16, 33)
    B.put(Mat('Recess', (.235, .165, .150), .9).m, [on_face(e, 1.5 * M)(u, v, -4.3) for u, v in line], [tuple(range(len(line)))])
    votives(m, e, 1.5 * M, SIDE[sort], Y)
    for u, power in ((-7, 30.), (0, 38.), (7, 30.)):
        d = bpy.data.lights.new('Flames', 'POINT')
        d.energy, d.color, d.shadow_soft_size = power, (1., .47, .13), .12
        o = bpy.data.objects.new('Flames', d)
        o.location = e.at(1.5 * M + u, 4.5, 33)
        bpy.context.scene.collection.objects.link(o)
    return lambda: front(e, 1.5 * M, 36, 28, 42)


def hung(sort):
    e = wall_of()
    banner(m, e, 1.5 * M, SIDE[sort])
    return lambda: front(e, 1.5 * M, 38, 30, 46)


def pillar():
    e = wall_of()
    column(m, e, 1.5 * M)
    return lambda: front(e, 1.5 * M, 33.5, 11, 53)


def taper(k):
    """A bracket's candle in its dish."""
    e = wall_of()
    dish(m, e, 1.5 * M, 11 + k * 7)
    return lambda: front(e, 1.5 * M, 48, 8, 22)


def cluster(k):
    """Candles left on a wall's top."""
    for q, (u, v) in enumerate(((-7.6, 1), (-3.2, -3.4), (.6, 3.2), (4.4, -2.6), (8.2, .8))):
        candles(m.tallow, m.flame, X + u, Y + v, 0, 1, 3 + k * 5 + q)
    e = wall_of()
    return lambda: front(e, M, 10, 28, 22)


# --- tops, rim, floor -------------------------------------------------------------------------------------------------------------------------

def lid(k):
    """A slab of a wall's top, 36 a side."""
    x, y = X + k * 160., Y
    B.box(m.dark, x - 60, y - 60, -4, x + 100, y + 100, -1.4)
    for j in (-1, 0, 1):
        for i in (-1, 0, 1):
            B.box(m.lid[k % 2], x + i * 36 + .3, y + j * 36 + .3, -3, x + i * 36 + 35.7, y + j * 36 + 35.7, 0, .5)
    return lambda: above(x + 18, y + 18, 36, 36)


def crest():
    """The rim's cresting, a panel long; a pinnacle of the game's own stands at each end of it."""
    e = wall_of()
    for k in range(-8, 17):
        if k % 8:
            spike(SimpleNamespace(iron=paint.m), Vector((X + 9 * k, Y)))
    for z, r in ((75, .6), (81, .5)):
        B.tube(paint.m, [W(X - M, Y, z), W(X + 2 * M, Y, z)], r, 6)
    return lambda: front(e, 1.5 * M, 80.5, M, 17)


CUTS = (.2, .2, .2, .2, .5, .5, .5, .8, .8, .8)      # (chapel.py, ledger: whole, side by side, one behind the other)
SEED = (0, 3, 5, 8, 1, 2, 4, 6, 7, 9)


def slate(k, sort=None):
    x, y = X + SEED[k % 10] * 72. * 5, Y + 72. * 4 * k
    B.box(m.joint, x - 80, y - 80, -4, x + 152, y + 152, -.5)
    for j in (-1, 0, 1):
        for i in (-1, 0, 1):
            ledger(m, worn, x + i * 72, y + j * 72, 72, CUTS[k % 10] if sort is None else .2, sort is not None)
    if sort:
        sign(worn, on_top(x + 36, y + 36, 0), SIDE[sort], 17, 0, .07)
    return lambda: above(x + 36, y + 36, M, M)


def brasses():
    b = stencil('Worn brass', (0, 0, 0), .55)
    n = next(n for n in b.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    n.inputs['Emission Color'].default_value, n.inputs['Emission Strength'].default_value = (1, 1, 1, 1), 1.
    roundel(b, on_top(X, Y, 0))
    return lambda: above(X, Y, 216, 216)


# --- crates -----------------------------------------------------------------------------------------------------------------------------------

CHEST, TOMB, HIGH, DEEP = 22., 24., 33., 34.


def shut(sort):
    return chest(m, X, Y, CHEST - .2, HIGH - .5, SIDE[sort])


def lid_of(sort):
    shut(sort)
    B.box(m.iron, X - 30, Y - 30, 0, X + 30, Y + 30, 20)
    return lambda: above(X, Y, 2 * CHEST, 2 * CHEST)


def side_of(sort):
    e = next(e for e in shut(sort) if e.faces_you)
    B.on(m.iron, e, -8, e.len + 8, -8, -5, -3, 40)
    return lambda: front(e, e.len / 2, HIGH / 2, 2 * CHEST, HIGH)


def tombed(sort):
    """A heavy crate's: a stone tomb, its lid bound in iron."""
    h, x = TOMB - 1.6, SIDE[sort]
    pts, sides = around(X, Y, h)
    B.box(m.stones[0], X - h + 1.4, Y - h + 1.4, 0, X + h - 1.4, Y + h - 1.4, 27, .3)
    B.sweep(m.pale, pts, [(1.4, -2), (1.4, 3.4), (.6, 4.6), (-1.6, 5.6)])
    B.sweep(m.pale, pts, [(-1.6, 23.6), (-.4, 24.4), (.2, 26.4), (1.4, 27.4), (1.4, 32.4), (.4, 33.6), (-4., 34.)])
    B.box(m.pale, X - h + 3.9, Y - h + 3.9, 20, X + h - 3.9, Y + h - 3.9, 34.)
    for e in sides:
        put = on_face(e, h)
        for c in (-13.5, 0, 13.5):  # a blind arcade
            line = lancet_line(10.6, 6.6, 14.4)
            B.put(m.dark, [put(c + u, v, -1.2) for u, v in line], [tuple(range(len(line)))])
            B.tube(m.pale, [put(c + u, v, -1.) for u, v in line + line[:1]], .8, 6)
        sign(m.gold, on_face(e, h, 15.2), x, 3.8, -1.2, -.4)
    top = on_top(X, Y, 34)
    ringed(m.dark, top, 12.6, 14.2, .12, 40)
    for a in range(4):  # iron straps, bolted at the middle ring
        c, s = math.cos(a * math.pi / 2), math.sin(a * math.pi / 2)
        B.hexa(m.iron, lambda u, v, z: top(u * c - v * s, u * s + v * c, z), (14.4, -2.1, -.6), (h + 1.2, 2.1, .9), .3)
        B.lathe(m.iron, top(18.4 * c, 18.4 * s, .8), (0, 0, 1), [(1.4, 0), (1., .7), (.01, .9)], 10)
    sign(m.gold, top, x, 9.6, 0, .8)
    return sides


def tomb_lid(sort):
    tombed(sort)
    B.box(m.pale, X - 32, Y - 32, 0, X + 32, Y + 32, 20)
    return lambda: above(X, Y, 2 * TOMB, 2 * TOMB)


def tomb_side(sort):
    e = next(e for e in tombed(sort) if e.faces_you)
    B.on(m.pale, e, -8, e.len + 8, -8, -5, -3, 42)
    return lambda: front(e, e.len / 2, DEEP / 2, 2 * TOMB, DEEP)


# name: how it's built, its size in units, pixels a unit, its kind (0: a picture)
PIECES = {'openings': (lambda: openings(3), M, M, 4, 0), 'recess': (lambda: recess(4), M, M, 4, 0),
          'foot': (foot, M, 8.4, 5, 0), 'cornice': (cornice, M, 13, 5, 0), 'cope': (cope, M, 8, 5, 0),
          'column': (pillar, 11, 53, 6, CUT), 'crest': (crest, M, 17, 7, PAINT), 'roundel': (brasses, 216, 216, 3, PAINT)}
for i in range(3):
    PIECES['brick%d' % i] = (lambda i=i: brick(i), M, M, 4, 0)
    PIECES['taper%d' % i] = (lambda i=i: taper(i), 8, 22, 9, CUT)
    PIECES['cluster%d' % i] = (lambda i=i: cluster(i), 28, 22, 7, CUT)
for i in range(4):
    PIECES['lid%d' % i] = (lambda i=i: lid(i), 36, 36, 5, 0)
for i in range(10):
    PIECES['slate%d' % i] = (lambda i=i: slate(i), M, M, 4, 0)
for i, n in enumerate(SIDE):
    PIECES['slate_' + n] = (lambda i=i, n=n: slate(10 + i, n), M, M, 4, 0)
    for k in (0, 1):
        PIECES['glass%d_%s' % (k, n)] = (lambda n=n, k=k: glazing(n, k), 22, 41, 7, CUT)
    PIECES['shrine_' + n] = (lambda n=n: shrine(n), 28, 42, 6, CUT)
    PIECES['banner_' + n] = (lambda n=n: hung(n), 30, 46, 5, CUT)
    PIECES['chesttop_' + n] = (lambda n=n: lid_of(n), 2 * CHEST, 2 * CHEST, 6, 0)
    PIECES['chestside_' + n] = (lambda n=n: side_of(n), 2 * CHEST, HIGH, 6, 0)
    PIECES['tombtop_' + n] = (lambda n=n: tomb_lid(n), 2 * TOMB, 2 * TOMB, 6, 0)
    PIECES['tombside_' + n] = (lambda n=n: tomb_side(n), 2 * TOMB, DEEP, 6, 0)

kit(PIECES, file('Cathedral'))

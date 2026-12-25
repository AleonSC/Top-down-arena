"""The Eclipse's temple kit for the game's 3D view (Assets/Scripts/Game/Views/Arena/SunMoonArena.cs): carved panels, half columns, bowls of fire, wall
tops, obelisks, dark flags with a dial let into them, sundials and altars for crates, each baked in Blender from the mockup's own temple
(../ArenaMockup/temple.py), all on one picture (bake.py).
Usage: ../.venv/bin/python sunmoon.py [out file]     (../build.sh sunmoon runs it; about 3 minutes)

Nearly everything is baked twice: ..._sun is the temple's north half, limestone and gold, ..._moon its south half, basalt and silver. The sign (a sun and
the moon over it) is a cut-out of its own, one for each step the moon takes off it, so the game can say how far it stands from place to place."""
import math
from bake import B, CUT, M, PAINT, above, file, front, kit, light, look
import temple as T
from kit import Mat
from materials import mix, ramp
from mathutils import Vector
from solids import Edge, U, W, dice
from wax import around, on_face, on_top, string

X, Y = 800., 450.                    # where everything is built: Blender's own middle
HALF = dict(sun=True, moon=False)


def flat(name, color, light=1.):
    """Lit from behind: its colour as it is."""
    m = Mat(name, (0, 0, 0), .4, 0., spec=.2)
    return m.set('Emission Color', (*[v ** 2.2 for v in color], 1)).set('Emission Strength', light).m


def flame(name, middle, rim):
    """White hot in the middle, its own colour at the rim."""
    m = Mat(name, (0, 0, 0), .3)
    f = m.n('ShaderNodeLayerWeight')
    f.inputs[0].default_value = .5
    m.link(mix(m, ramp(m, f.outputs['Facing'], .2, .9, 0, 1), middle, rim), 'Emission Color')
    return m.set('Emission Strength', 1.).m


m = T.palette()
m.face = {True: flat('Sun', (1., .80, .54)), False: flat('Moonlight', (.68, .80, 1.))}
m.hot = {True: flame('Fire heart', (1., .97, .88), (1., .74, .46)), False: flame('Pale fire heart', (.95, .98, 1.), (.62, .78, 1.))}
m.warm = {True: flame('Fire', (1., .66, .36), (.96, .34, .12)), False: flame('Pale fire', (.60, .78, 1.), (.20, .40, .96))}
paint = flat('Paint', (1, 1, 1))
joint = Mat('Joint', (.050, .046, .050), .9).m


def worn():
    """Gilt worn away in patches, white: how much of it there is."""
    from materials import noise
    p = Mat('Worn gilt', (0, 0, 0), 1.)
    p.set('Emission Color', (1, 1, 1, 1)).link(ramp(p, noise(p, 5.5, 8., .72), .44, .62, 1., .30), 'Emission Strength')
    return p.m


def wall_of(k=0):
    """Three panels' length of wall; the middle one is the piece, from s = M. `k`: a place of its own, so no two share their dirt."""
    y = Y + k * 200.
    return Edge(Vector((X - M, -y)), Vector((X + 2 * M, -y)))


def band(mat, e, s0, s1, profile):
    """A moulding along the wall, from s0 to s1: profile [(out, up)], bottom to top."""
    for (d0, z0), (d1, z1) in zip(profile, profile[1:]):
        B.put(mat, [e.at(s0, d0, z0), e.at(s1, d0, z0), e.at(s1, d1, z1), e.at(s0, d1, z1)], [(0, 1, 2, 3)])


def shell(q, e, up=True):
    """The foot and the cornice along it, in lengths of stone. `up`: carried on past its top, so no sky shows at the picture's edge."""
    B.on(m.foot[q], e, 0, 3 * M, -9, -4.5, -2, 72)
    if up:
        B.on(m.trim[q], e, 0, 3 * M, -2, 3., 71.9, 80)
    for k in range(6):
        s0, s1 = k * 36 + .15, k * 36 + 35.85
        for mat, profile in ((m.foot[q], T.FOOT), (m.trim[q], T.ROLL), (m.stone[q][1], T.HOLLOW), (m.leaf[q], T.FILLET), (m.trim[q], T.CAP)):
            band(mat, e, s0, s1, profile)
        for j in range(6):
            T.leaves(m, q, e, k * 36 + 6 * j + 3)


# --- the walls --------------------------------------------------------------------------------------------------------------------------------

def panel(q, k, what):
    """what(e, s, x, y) builds a panel's face from s on; its neighbours are the same, so what's cast on it is right."""
    e = wall_of(k)
    shell(q, e)
    for i in range(3):
        what(e, i * M, *e.world((i + .5) * M))
    return lambda: front(e, 1.5 * M, M / 2, M, M)


def strip(q, k, z, high):
    e = wall_of(k)
    shell(q, e)
    T.blocks(m, q, e, 0, 3 * M, X, Y + 9 * k)
    return lambda: front(e, 1.5 * M, z, M, high)


def cope(q, k):
    """The cornice from above: from its edge, 5 out, to 3 in."""
    e = wall_of(k)
    shell(q, e, up=False)
    B.on(m.foot[q], e, 0, 3 * M, -9, 4.3, 60, 71.2)
    B.on(m.leaf[q], e, 0, 3 * M, 4.3, 9, 60, 69)

    def aim():
        look(W(X + M / 2, Y + k * 200. + 1., 160), (0, 0, -1), (0, 1, 0))
        light((.5, .35, -1.1))
    return aim


# --- what's on them ---------------------------------------------------------------------------------------------------------------------------

STEPS = (0., .38, .68, 1., 1.35)     # how far the moon stands from the sun: gone behind it, ... clear of it (SunMoonArena.cs, Steps)
SUN_R = 12.2


def sign_wide(d):
    return 13.6 + d * SUN_R + 13.   # from the sun's own edge to the moon's


def sign(q, d):
    e = wall_of()
    T.disc(m, q, on_face(e, 1.5 * M, 33), d, SUN_R)
    w = sign_wide(d)
    return lambda: front(e, 1.5 * M - 13.6 + w / 2, 33, w, 27.2)


def pillar(q):
    e = wall_of()
    T.reeds(m, q, e, 1.5 * M)
    return lambda: front(e, 1.5 * M, 31.5, 11, 49)


TILT = math.radians(32)              # a bowl is seen from above, its fire standing in it


def tongues(q, p, seed):
    """A fire: a ring of flames round a tall one, each a drop drawn out to a point and swaying."""
    for k in range(9):
        a, tall = 2 * math.pi * k / 7 + seed, k > 6
        d = dice(seed, k, 5)
        f, l, w = (1.4 * (k - 7), 16.5 - 5 * (k - 7), 2.5 - .5 * (k - 7)) if tall else (3.4, 6.5 + 6.5 * d, 1.75)
        way, side = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
        ts = [i / 14 for i in range(15)]
        pts = [p + (way * f * (1 + .25 * t) + side * 2.2 * math.sin(4.2 * t + 6 * d) * t + Vector((0, 0, l * t))) * U for t in ts]
        string(m.hot[q] if tall else m.warm[q], pts, [w * (1 - t) ** .7 * (.75 + 1.1 * t) + .02 for t in ts], 14)


def bowl(q, seed):
    import bpy
    e = wall_of()
    c = e.at(1.5 * M, 10, 33)
    B.lathe(m.leaf[q], c, (0, 0, 1), [(1.4, -3), (2.8, -2.4), (4.6, -1.2), (6., .4), (7., 2.4), (7.4, 4.4), (6.8, 4.7), (6., 3.4), (4.6, 2.5), (.01, 2.2)], 40)
    tongues(q, c + Vector((0, 0, 2.6 * U)), seed)
    d = bpy.data.lights.new('Fire', 'POINT')
    d.energy, d.color, d.shadow_soft_size = 26., (1., .55, .20) if q else (.45, .62, 1.), .1
    o = bpy.data.objects.new('Fire', d)
    o.location = c + Vector((0, 0, 9 * U))
    bpy.context.scene.collection.objects.link(o)

    def aim():
        way = Vector((-e.n.x * math.cos(TILT), -e.n.y * math.cos(TILT), -math.sin(TILT)))
        mid = c + Vector((0, 0, 9.5 * U))
        look(mid - way * 60 * U, way, (0, 0, 1))
        light((.3, 1., -.5))
    return aim


# --- tops, rim, floor -------------------------------------------------------------------------------------------------------------------------

def lid(q, k):
    """A slab of a wall's top, 36 a side."""
    x, y = X + k * 160., Y
    B.box(m.foot[q], x - 60, y - 60, -4, x + 100, y + 100, -1.4)
    for j in (-1, 0, 1):
        for i in (-1, 0, 1):
            B.box(m.stone[q][k % 3], x + i * 36 + .3, y + j * 36 + .3, -3, x + i * 36 + 35.7, y + j * 36 + 35.7, 0, .6)
    return lambda: above(x + 18, y + 18, 36, 36)


def rail(q):
    B.box(m.leaf[q], X - 60, Y - 6, -1, X + 60, Y + 6, 0)
    B.box(m.leaf[q], X - 60, Y - .8, 0, X + 60, Y + .8, .8, .4)
    return lambda: above(X, Y, M, 2)


SHAFT, SHAFT_W = 32., 5.4            # an obelisk's side, up to its cap, and half its foot


def shaft(q):
    """An obelisk's side as if it didn't narrow: the game does that. A column of the Court's writing down it."""
    e = Edge(Vector((X - 20, -Y)), Vector((X + 20, -Y)))
    B.on(m.stone[q][1], e, 0, 40, -4, 0, -10, SHAFT + 10)
    for k in range(4):
        for c, w in ((-SHAFT_W, .7), (SHAFT_W - .7, .7)):
            B.on(m.trim[q], e, 20 + c, 20 + c + w, -.2, .3, -10, SHAFT + 10)
        put = on_face(e, 20, 5 + 7.2 * k)
        small = lambda u, v, h, put=put: put(u * .72, v * .72, h * .8)
        if k % 2:
            T.star(m.leaf[q], small, 0, 0, 4.4, 0, .7)
        else:
            T.crescent_sun(m.leaf[q], small, 3.6, .7 if k else 1.2, 0, .7, 14)
    return lambda: front(e, 20, SHAFT / 2, 2 * SHAFT_W, SHAFT)


SEED = (0, 3, 5, 8, 1, 2, 4, 6, 7, 9)
CUTS = (.2, .2, .2, .2, .2, .6, .6, .6, .9, .9)      # (temple.py, flag: whole, one behind the other, side by side)


def flags(k):
    x, y = X + SEED[k] * 72. * 5, Y + 72. * 4 * k
    B.box(joint, x - 80, y - 80, -4, x + 152, y + 152, -.5)
    for j in (-1, 0, 1):
        for i in (-1, 0, 1):
            T.flag(m, x + i * 72, y + j * 72, 72, CUTS[k])
    return lambda: above(x + 36, y + 36, M, M)


DIAL = 124.


def dial():
    T.dial(worn(), on_top(X, Y, 0))
    return lambda: above(X, Y, 2 * DIAL, 2 * DIAL)


def hour():
    """A line of the dial's, 2 wide."""
    B.box(worn(), X - 60, Y - 1, 0, X + 60, Y + 1, .1)
    return lambda: above(X, Y, M, 4)


def wane(k):
    """The sun on its way round the dial, bitten from the right: k of 12 steps from total to whole."""
    f = (k + .5) / 12
    T.crescent_sun(worn(), on_top(X, Y, 0), 7.6, max(.17, f * 1.6), 0, .07, 24)
    return lambda: above(X, Y, 18, 18)


# --- crates -----------------------------------------------------------------------------------------------------------------------------------

CHEST, ALTAR, HIGH, DEEP = 22., 24., 32., 34.


def stand_top(q):
    T.sundial(m, q, X, Y, CHEST - .2, None, pointer=False)
    B.box(m.trim[q], X - 30, Y - 30, 0, X + 30, Y + 30, 20)
    return lambda: above(X, Y, 2 * CHEST, 2 * CHEST)


def stand_side(q):
    e = next(e for e in T.sundial(m, q, X, Y, CHEST - .2, None, pointer=False) if e.faces_you)
    B.on(m.foot[q], e, -8, e.len + 8, -8, -5, -3, 40)
    return lambda: front(e, e.len / 2, HIGH / 2, 2 * CHEST, HIGH)


def altar(q):
    """A heavy crate's: an altar, its sides written on and bound in leaf, a great sun on its top."""
    h = ALTAR - .2
    pts, sides = around(X, Y, h)
    B.box(m.stone[q][0], X - h + 2.4, Y - h + 2.4, 0, X + h - 2.4, Y + h - 2.4, 27, .3)
    B.sweep(m.foot[q], pts, [(0, -2), (0, 3.6), (-.8, 4.8), (-2.4, 5.4)])
    B.sweep(m.trim[q], pts, [(-2.4, 22.4), (-1.6, 22.8), (-1.4, 23.8), (-2.2, 24.6)])
    B.sweep(m.stone[q][1], pts, [(-2.2, 24.6), (-1.8, 26.4), (-.2, 28.6)])
    B.sweep(m.leaf[q], pts, [(-.2, 28.6), (0, 28.8), (0, 30.2), (-.2, 30.4)])
    B.sweep(m.trim[q], pts, [(-.2, 30.4), (-.2, 33.4), (-.8, 34.), (-4.4, 34.)])
    B.box(m.trim[q], X - h + 4.2, Y - h + 4.2, 20, X + h - 4.2, Y + h - 4.2, 34.)
    for e in sides:
        put = on_face(e, h, 13.8)
        low = lambda u, v, z, put=put: put(u * .6, v * .6, z - 2.4)
        T.glyphs(m.leaf[q], low, X, Y, 26, 13)
        for a, b in ((1.4, 4.4), (2 * h - 4.4, 2 * h - 1.4)):  # bound at the corners
            B.on(m.leaf[q], e, a, b, -2.6, -1.2, 5, 22.6, .5)
    top = on_top(X, Y, 34)
    T.ringed(m.leaf[q], top, 21.2, 22.2, .15, 4)
    B.lathe(m.leaf[q], W(X, Y, 34), (0, 0, 1), [(11.6, 0), (11.4, .8), (10.4, 1.), (10., .4), (.01, .4)], 40)
    T.rays(m.leaf[q], top, 12.4, [6.4 if k % 2 else 4. for k in range(24)], 1.2, .3)
    for a in (45, 135, 225, 315):
        c, s = math.cos(math.radians(a)) * 24.6, math.sin(math.radians(a)) * 24.6
        T.star(m.leaf[q], top, c, s, 3.6, 0, .5, math.pi / 4)
    return sides


def altar_top(q):
    altar(q)
    B.box(m.trim[q], X - 32, Y - 32, 0, X + 32, Y + 32, 20)
    return lambda: above(X, Y, 2 * ALTAR, 2 * ALTAR)


def altar_side(q):
    e = next(e for e in altar(q) if e.faces_you)
    B.on(m.foot[q], e, -8, e.len + 8, -8, -5, -3, 42)
    return lambda: front(e, e.len / 2, DEEP / 2, 2 * ALTAR, DEEP)


# name: how it's built, its size in units, pixels a unit, its kind (0: a picture)
PIECES = {'dial': (dial, 2 * DIAL, 2 * DIAL, 3, PAINT), 'hour': (hour, M, 4, 7, PAINT)}
for i in range(10):
    PIECES['flag%d' % i] = (lambda i=i: flags(i), M, M, 4, 0)
for i in range(12):
    PIECES['wane%d' % i] = (lambda i=i: wane(i), 18, 18, 6, PAINT)
for n, q in HALF.items():
    o = 0 if q else 20               # (a place of its own for each half)
    put = lambda name, *piece: PIECES.__setitem__(name + '_' + n, piece)
    for i in range(3):
        put('block%d' % i, lambda q=q, k=o + i: panel(q, k, lambda e, s, x, y: T.blocks(m, q, e, s, M, x, y)), M, M, 4, 0)
        put('lid%d' % i, lambda q=q, i=i: lid(q, i), 36, 36, 5, 0)
    for i in range(2):
        put('written%d' % i, lambda q=q, k=o + 3 + i, i=i: panel(q, k, lambda e, s, x, y: T.written(m, q, e, s, M, x + 31 * i, y)), M, M, 4, 0)
        put('bowl%d' % i, lambda q=q, i=i: bowl(q, 3 + 4 * i), 20, 27, 8, CUT)
    put('bezel', lambda q=q, k=o + 6: panel(q, k, lambda e, s, x, y: T.bezel(m, q, e, s, M)), M, M, 4, 0)
    put('wings', lambda q=q, k=o + 7: panel(q, k, lambda e, s, x, y: T.wings_panel(m, q, e, s, M)), M, M, 4, 0)
    put('foot', lambda q=q, k=o + 8: strip(q, k, 3.8, 7.6), M, 7.6, 5, 0)
    put('cornice', lambda q=q, k=o + 9: strip(q, k, 63.6, 16.8), M, 16.8, 5, 0)
    put('cope', lambda q=q, k=o + 10: cope(q, k), M, 8, 5, 0)
    put('reeds', lambda q=q: pillar(q), 11, 49, 6, CUT)
    for i, d in enumerate(STEPS):
        put('sign%d' % i, lambda q=q, d=d: sign(q, d), sign_wide(d), 27.2, 6, CUT)
    put('rail', lambda q=q: rail(q), M, 2, 6, 0)
    put('shaft', lambda q=q: shaft(q), 2 * SHAFT_W, SHAFT, 6, 0)
    put('standtop', lambda q=q: stand_top(q), 2 * CHEST, 2 * CHEST, 6, 0)
    put('standside', lambda q=q: stand_side(q), 2 * CHEST, HIGH, 6, 0)
    put('altartop', lambda q=q: altar_top(q), 2 * ALTAR, 2 * ALTAR, 6, 0)
    put('altarside', lambda q=q: altar_side(q), 2 * ALTAR, DEEP, 6, 0)

kit(PIECES, file('SunMoon'))

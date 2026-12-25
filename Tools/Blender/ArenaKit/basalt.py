"""The Colossus's basalt kit for the game's 3D view (Assets/Scripts/Game/Views/Arena/BasaltArena.cs): walls of packed black columns, magma behind the
broken ones and in the joints, amber crystals, a floor of the same columns worn flat and geodes for crates, each baked in Blender from the mockup's
own rock (../ArenaMockup/columns.py), all on one picture (bake.py).
Usage: ../.venv/bin/python basalt.py [out file]     (../build.sh basalt runs it; about 3 minutes)

Every panel's columns part at its two ends and in its middle, so any half panel fits beside any other. Three pictures of each: wall<n>, as daylight
shows it, its magma dark; lit<n>, only the magma and what it throws on the rock beside it; head<n>, its columns' tops from above. The walls are looked
down on a little (DOWN) and drawn pulled up to their full height again, so a broken column shows its top, as it does from the game's camera."""
import math
from types import SimpleNamespace
from bake import B, CUT, LIT, M, above, file, kit, light, look
from columns import black_rock, crystals, magma, shares, stone, trimmed, worn
from kit import Mat
from materials import painted, rounded
from mathutils import Vector
from solids import Edge, U, W, dice
from wax import around, on_top

X, Y = 800., 450.              # where everything is built: Blender's own middle, so a place there is a place on the piece
GROUND, CRUST = 4 * M, 2 * M   # how far the floor's and the tops' pictures reach before they repeat
DOWN = math.radians(28)
SQUAT = math.cos(DOWN)
IN, OUT = 12., 4.              # how far a head's picture goes in over the wall and out over its face
LOW = 5.                       # how far under its foot a standing cluster's picture begins

tones = (.146, .146, .168), (.206, .204, .230), (.106, .107, .126), (.188, .172, .184)  # (further apart than the mockup's: seen small)
rock, gems = [black_rock('Column %d' % k, c) for k, c in enumerate(tones)], SimpleNamespace(crystal=[Mat('Pale amber %d' % k, c, .14, 0., spec=.6, coat=.8).set('Emission Color', (*[v ** 2.2 for v in c], 1)).set('Emission Strength', .5).m
                                                                                                   for k, c in enumerate(((1., .70, .36), (1., .56, .24)))])  # (paler than the mockup's: it's seen by its own light alone)
dark, joint = Mat('Dark', (.022, .017, .018), .95).m, Mat('Joint', (.034, .034, .043), .9).m
deep, vein = magma('Magma', (1., .33, .02), (.88, .07, .004), 1.7, .56, 1.6), magma('Magma in the joints', (1., .36, .03), (.95, .14, .01), 1.7, .62, .8)


# --- the walls --------------------------------------------------------------------------------------------------------------------------------

def wall_of():
    """Three panels' length of wall; the middle one is the piece, from s = M."""
    return Edge(Vector((X - M, -Y)), Vector((X + 2 * M, -Y)))


def slant(e, s, z, way=(.55, 1., -.8)):
    """On a face from in front and above it."""
    to = -e.n.to_3d() * math.cos(DOWN) + Vector((0, 0, -math.sin(DOWN)))
    look(e.at(s, 0, z) - to * 70 * U, to, (0, 0, 1))
    light(way)


# where its columns part; which are broken off {column: (its stump's top, where what still hangs over it begins)}; which joints glow
WALLS = (((0, 13.5, 25, 36, 52, 72), {}, (25, 52)),
         ((0, 17, 36, 47.5, 60, 72), {}, (17, 60)),
         ((0, 11, 22.5, 36, 48.5, 61, 72), {}, (11, 48.5)),
         ((0, 15.5, 36, 50, 72), {}, (50,)),
         ((0, 12, 24.5, 36, 54, 72), {}, (24.5, 54)),
         ((0, 10, 22, 36, 50, 61.5, 72), {2: (13, 60), 3: (29, 61)}, (61.5,)),
         ((0, 11, 21, 36, 47, 62, 72), {1: (34, 59), 3: (9, 61)}, (62,)),
         ((0, 14, 25, 36, 47.5, 58, 72), {1: (41, 60), 2: (22, 61), 3: (8, 60), 4: (30, 59)}, ()))


def column(e, s0, s1, seed, k, gaps, z0=-10., top=72., back=10., less=0., mat=None):
    """One column of a wall: its front out by its own much, two cut corners or a ridge."""
    d = lambda q: dice(round(s0 * 4), seed * 31 + k, q)
    out, turn = 2.4 * d(61) - .3 - less, 1.5 * (d(62) - .5)
    a, b, c = s0 + gaps[0], s1 - gaps[1], min(3.2, (s1 - s0) * .24)
    face = [(a, out - c * .85 - turn), (a + c, out - turn), (b - c, out + turn), (b, out - c * .85 + turn)]
    if d(63) < .4 and s1 - s0 > 12:
        face[2:2] = [((a + b) / 2 + (s1 - s0) * .3 * (d(64) - .5), out + 1.2)]
    poly = [(a, -back - 2.4 * d(65))] + face + [(b, -back - 2.4 * d(66)), ((a + b) / 2, -back - 1.4 - 2.6 * d(67))]
    g, rings = .0, []
    if z0 < 0:
        rings, z = [(g, z0)], 9 + 24 * d(68)
    else:
        rings, z = [(1.6, z0 - 2.), (g, z0 + .8)], z0 + 99
    while z < top - 7:  # the joints across it
        rings += [(g, z - .8), (g + .8, z), (g, z + .8)]
        z += 19 + 24 * dice(z, seed + k, 69)
    stone(mat or rock[int(d(70) * 4)], lambda u, v, h: e.at(u, v, h), poly, rings + [(g, top - 2.2), (g + .5, top - .8), (g + 1.5, top)])


def packed(n, hot, bare=False):
    """The nth wall three panels long; hot: with its magma alight."""
    e = wall_of()
    parts, broken, glowing = WALLS[n]
    if not bare:
        B.on(dark, e, 0, 3 * M, -11, -9.5, -12, 90)
    for p in range(3):
        for k, (s0, s1) in enumerate(zip(parts, parts[1:])):
            gaps = [.8 if s in glowing else .34 for s in (s0, s1)]
            a, b = p * M + s0, p * M + s1
            top = 71.2 + .8 * dice(k, n, 71)
            if k in broken:
                stump, hang = broken[k]
                if not bare:
                    column(e, a, b, n, k, gaps, top=stump, back=5.)
                    B.on(deep if hot else dark, e, a - .1, b + .1, -9, -7.5, -12, 90)
                column(e, a, b, n, k + 9, gaps, z0=hang, top=top, less=1.6, back=6. if not bare else 10.)
            else:
                column(e, a, b, n, k, gaps, top=top, back=6. if not bare else 10.)
        if not bare:
            for s in glowing:
                B.on(vein if hot else dark, e, p * M + s - 1.6, p * M + s + 1.6, -6, -3.4, -12, 69)
    return e


def panel(n, hot):
    e = packed(n, hot)
    B.on(joint, e, 0, 3 * M, 0, 40, -6, -.1)  # (the floor: it darkens their feet)
    return lambda: slant(e, 1.5 * M, M / 2)


def over(x, y):
    """Straight down on a wall's top."""
    look(W(x, y, 160), (0, 0, -1), (0, 1, 0))
    light((.5, .35, -1.1))


def heads(n):
    """The same columns from above, over the wall's edge."""
    packed(n, False, True)
    return lambda: over(X + M / 2, Y - (IN - OUT) / 2)


CORNER, HALF, CUT_OFF = 5.6, 7.6, 4.4  # the column on a wall's corner: how far in its middle is, half its width, its own corners


def eight(h, c):
    return [(-h + c, -h), (h - c, -h), (h, -h + c), (h, h - c), (h - c, h), (-h + c, h), (-h, h - c), (-h, -h + c)]


def corner(k, top=71.9):
    """An eight-sided column by itself."""
    rings, z = [(0, -10)], 12 + 9 * k
    while z < top - 8:
        rings += [(0, z - .5), (.6, z), (0, z + .5)]
        z += 21 + 13 * dice(z, k, 91)
    stone(rock[(1, 3)[k]], on_top(X, Y, 0), eight(HALF, CUT_OFF), rings + [(0, top - 1.7), (1.2, top)])


def post(k):
    corner(k)
    e = Edge(Vector((X - 40, -Y - HALF)), Vector((X + 40, -Y - HALF)))
    B.on(joint, e, 0, 80, 0, 40, -6, -.1)
    B.on(rock[2], e, 0, 80, -30, -HALF * 2 + 2, -10, 90)
    return lambda: slant(e, 40, M / 2)


def knob(k):
    corner(k)
    return lambda: over(X, Y)


# --- amber ------------------------------------------------------------------------------------------------------------------------------------

def socket(put, n, r, seed, tall=3.4):
    """Broken ends of columns round a cluster's foot."""
    for k in range(n):
        a, q = 2 * math.pi * (k + .6 * dice(seed, k, 31)) / n, r * (.72 + .4 * dice(seed, k, 32))
        h = 2.2 + 1.7 * dice(seed, k, 33)
        u, v = q * math.cos(a), q * math.sin(a)
        stone(rock[int(dice(seed, k, 34) * 4)], lambda x, y, z, u=u, v=v: put(u + x, v + y, z), trimmed([(h * math.cos(b), h * math.sin(b)) for b in (2 * math.pi * i / 6 + seed for i in range(6))], .8),
              [(0, -4), (0, tall * (.45 + .7 * dice(seed, k, 35)) - .8), (.7, tall * (.45 + .7 * dice(seed, k, 35)))])


def amber_wall(k):
    """A cluster grown out of a wall, low down."""
    e = wall_of()
    put = lambda a, b, h: e.at(1.5 * M + a * 1.2, .6 + b * .3 + h * .34, 9 + b * .4 + h)
    crystals(gems, put, (7, 6, 8)[k], (8.6, 7.2, 9.2)[k], 5 + 11 * k, .22)
    socket(lambda a, b, h: e.at(1.5 * M + a * 1.35, .4 + h * .8, 8.6 + b * .62), 7, 7.4, 3 + k, 3.8)
    return lambda: slant(e, 1.5 * M, 15)


def amber_top(k):
    """One standing on a wall."""
    crystals(gems, on_top(X, Y, 0), (6, 7, 5)[k], (7.6, 8.4, 6.6)[k], 4 + 7 * k, .4)
    socket(on_top(X, Y, 0), 8, 7.6, 2 + k)
    e = Edge(Vector((X - 40, -Y)), Vector((X + 40, -Y)))
    return lambda: slant(e, 40, 13 - LOW)


def amber_geode():
    """What stands up out of an open crate."""
    crystals(gems, on_top(X, Y, 0), 12, 8.4, 9, .30)
    e = Edge(Vector((X - 40, -Y)), Vector((X + 40, -Y)))
    return lambda: slant(e, 40, 13 - LOW)


# --- floor and tops -------------------------------------------------------------------------------------------------------------------------

def packing(size, nx, ny, shake, seed):
    """Columns' ends over a square `size` a side, those at one edge the same as those at the other: [(place in the pattern, outline)]."""
    w, h = size / nx, size / ny
    d = lambda i, j, q: dice(i % nx, j % ny, q + seed) - .5
    at = [(i, j) for j in range(-3, ny + 3) for i in range(-3, nx + 3)]
    seeds = [((i + .5 + .5 * (j % 2) + shake * d(i, j, 41)) * w, (j + .5 + shake * d(i, j, 42)) * h) for i, j in at]
    for k, p in shares(seeds, lambda s: [(s[0] - w * 1.4, s[1] - h * 1.4), (s[0] + w * 1.4, s[1] - h * 1.4), (s[0] + w * 1.4, s[1] + h * 1.4), (s[0] - w * 1.4, s[1] + h * 1.4)], near=18):
        yield at[k][0] % nx, at[k][1] % ny, p


def ground():
    """The columns worn flat; their joints black."""
    mats = [rounded(m, GROUND, True) for m in worn()]
    B.box(joint, X - 60, Y - 60, -4, X + GROUND + 60, Y + GROUND + 60, -.7)
    for i, j, p in packing(GROUND, 11, 12, .40, 0):
        z = -.3 * dice(i, j, 88)
        stone(mats[int(dice(i, j, 87) * 4)], on_top(X, Y + GROUND, 0), p, [(.4, -3), (.4, z - .9), (.95, z)])
    return lambda: above(X + GROUND / 2, Y + GROUND / 2, GROUND, GROUND)


def crust():
    """The walls' tops: columns packed side by side, no two as high."""
    mats = [rounded(black_rock('Top %d' % k, c), CRUST, True) for k, c in enumerate(tones)]
    B.box(dark, X - 40, Y - 40, -9, X + CRUST + 40, Y + CRUST + 40, -4)
    for i, j, p in packing(CRUST, 7, 9, .56, 5):
        z = 3.2 * (dice(i, j, 81) - .6)
        stone(mats[int(dice(i, j, 82) * 4)], on_top(X, Y + CRUST, 0), trimmed(p, 2.6), [(.1, -8), (.1, z - 2.8), (.6, z - 1.2), (1.9, z)])
    return lambda: above(X + CRUST / 2, Y + CRUST / 2, CRUST, CRUST)


# --- crates -----------------------------------------------------------------------------------------------------------------------------------

BLOCK, HIGH = 23., 30.


def block(k, heavy):
    """A geode: a block of basalt split open on its amber. A heavy one is still shut, bound in iron."""
    x, y, h, z = X + 7 * k, Y + 5 * k, BLOCK, HIGH
    put, stuff = on_top(x, y, 0), rock[(1, 3, 0)[k]]
    q = h - (2.6 if heavy else .8)
    B.box(rock[2], x - q, y - q, -2, x + q, y + q, z - 2.6, 1.)
    if heavy:
        for q, (u, v) in enumerate(((-1, -1), (1, -1), (-1, 1), (1, 1))):  # four columns side by side
            stone(rock[(1, 0, 3, 1)[q]], lambda a, b, c, u=u, v=v: put(u * h / 2 + a, v * h / 2 + b, c), eight(h / 2 - .8, 3.6), [(0, 0), (0, z - 1.8 - q % 3 * .4), (1.6, z - q % 3 * .4)])
        crystals(gems, on_top(x, y, z - 5), 8, 4.6, 7, .3)  # (it breaks out where they meet)
        for z0 in (4.6, 19.4):
            stone(iron, put, eight(h + .9, 4.2), [(.0, z0), (-.5, z0 + .5), (-.5, z0 + 4.9), (.0, z0 + 5.4)])
    else:
        ring = eight(h, .3 * h)
        stone(stuff, put, ring, [(0, 0), (0, 8), (.7, 8.6), (0, 9.2), (0, 19), (.7, 19.6), (0, 20.2), (0, z - 1.6), (1.6, z), (5., z), (6.6, z - 5)])
        crystals(gems, on_top(x, y, z - 6), 14, 9.2, 4 + 9 * k, .34)
    sides = around(x, y, h)[1]
    for i, e in enumerate(sides):
        if heavy:
            for u in (.0, 1., 2.):
                B.on(iron, e, u * h - 2.4 + (2.6 if u == 0 else -2.6 if u == 2 else 0), u * h + 2.4 + (2.6 if u == 0 else -2.6 if u == 2 else 0), -1, 2.2, 2.2, 27.4, .7)
                for z0 in (7.2, 22.2):
                    B.lathe(iron, e.at(u * h + (2.6 if u == 0 else -2.6 if u == 2 else 0), 2., z0), e.n.to_3d(), [(1.3, 0), (1.2, .5), (.6, 1.)], 10)
        else:
            u = h * (.62 + .76 * dice(k + i, 5, 9))
            crystals(gems, lambda a, b, d, e=e, u=u: e.at(u + a, b * .3 + d * .3, 11 + b * .4 + d), 5, 4.2, 3 + k + i, .2)
    return x, y, next(e for e in sides if e.faces_you)


def block_top(k, heavy=False):
    x, y, _ = block(k, heavy)
    B.box(dark, x - 40, y - 40, -4, x + 40, y + 40, 20)
    return lambda: above(x, y, 2 * BLOCK, 2 * BLOCK)


def block_side(k, heavy=False):
    x, y, e = block(k, heavy)
    B.on(joint, e, -40, e.len + 40, 0, 40, -6, -.1)
    B.on(dark, e, -40, e.len + 40, -20, -6, -6, 60)
    return lambda: slant(e, e.len / 2, HIGH / 2)


iron = painted('Black iron', (.115, .105, .115), .42, .6, .10, (.33, .26, .22))

# name: how it's built, its size in units, pixels a unit, its kind (0: a picture)
PIECES = {}
for i in range(len(WALLS)):
    PIECES['wall%d' % i] = (lambda i=i: panel(i, False), M, M * SQUAT, 5, 0)
    PIECES['lit%d' % i] = (lambda i=i: panel(i, True), M, M * SQUAT, 3.5, LIT)
    PIECES['head%d' % i] = (lambda i=i: heads(i), M, IN + OUT, 5, CUT)
PIECES['ground'] = (ground, GROUND, GROUND, 3.5, 0)
PIECES['crust'] = (crust, CRUST, CRUST, 3.5, 0)
for i in range(2):
    PIECES['post%d' % i] = (lambda i=i: post(i), 2 * HALF, M * SQUAT, 5, 0)
    PIECES['knob%d' % i] = (lambda i=i: knob(i), 17, 17, 6, CUT)
    PIECES['geodetop%d' % i] = (lambda i=i: block_top(i), 2 * BLOCK, 2 * BLOCK, 6, 0)
    PIECES['geodeside%d' % i] = (lambda i=i: block_side(i), 2 * BLOCK, HIGH * SQUAT, 6, 0)
for i in range(3):
    PIECES['amberwall%d' % i] = (lambda i=i: amber_wall(i), 34, 30 * SQUAT, 6, CUT)
    PIECES['ambertop%d' % i] = (lambda i=i: amber_top(i), 32, 26 * SQUAT, 6, CUT)
PIECES['ambergeode'] = (amber_geode, 40, 26 * SQUAT, 6, CUT)
PIECES['shuttop'] = (lambda: block_top(2, True), 2 * BLOCK, 2 * BLOCK, 6, 0)
PIECES['shutside'] = (lambda: block_side(2, True), 2 * BLOCK, HIGH * SQUAT, 6, 0)

kit(PIECES, file('Basalt'))

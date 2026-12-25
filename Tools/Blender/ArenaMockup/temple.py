"""What the Eclipse's temple is made of: the sign (a sun and the moon over it), the Penumbral Court's limestone and gold, basalt and silver, its carved
panels, reeds, bowls of fire, obelisks, sundials and the dial on the floor. Used by the mockup's looks (eclipse_looks.py) and by its kit in the game
(../ArenaKit/sunmoon.py). `q` is a piece's half: True the sun's, False the moon's; `d` how far the moon stands from the sun, in the sun's radii."""
from types import SimpleNamespace
import math
from chapel import cut, pane, ringed, slab
from kit import Mat, glow
from materials import concrete, painted
from mathutils import Vector
from solids import B, U, W, dice
from wax import around, blob, on_face, on_top, string


# --- the sign -----------------------------------------------------------------------------------------------------------------------------

def crescent_sun(mat, put, r, d, h0, h1, n=22):
    """What the moon leaves of the sun: a crescent, or the thin ring round it."""
    a, f = abs(d), 1 if d > 0 else -1
    if a < .16:
        ringed(mat, put, r * .94, r * 1.10, h1, 48)
        return
    a0 = math.acos(a / 2)
    pts = [(math.cos(b), math.sin(b)) for b in (a0 + (2 * math.pi - 2 * a0) * k / n for k in range(n + 1))]
    pts += [(a + math.cos(b), math.sin(b)) for b in (math.pi + a0 - 2 * a0 * k / n for k in range(1, n))]
    pts = [(f * u * r, v * r) for u, v in pts]
    cut(mat, put, pts if f > 0 else pts[::-1], h0, h1)


def rays(mat, put, r0, longs, wide, h, turn=0.):
    """Points of light round a disc, one for each length."""
    for k, l in enumerate(longs):
        a = 2 * math.pi * k / len(longs) + turn
        c, s = math.cos(a), math.sin(a)
        B.put(mat, [put(c * r0 + s * wide, s * r0 - c * wide, h), put(c * (r0 + l), s * (r0 + l), h), put(c * r0 - s * wide, s * r0 + c * wide, h)], [(0, 1, 2)])


def moon(rock, pit, put, u, r, h, high=.34):
    """The moon: a low dome with its craters."""
    blob(rock, put, (u, 0, h), (r, r, r * high), n=30, m=7, low=0)
    for a, f, q in ((2.2, .42, .20), (.5, .55, .15), (4.1, .34, .26), (5.4, .62, .12), (3.2, .70, .11), (1.3, .20, .10)):
        cu, cv, cr = u + r * f * math.cos(a), r * f * math.sin(a), r * q
        z = h + r * high * math.sqrt(max(0, 1 - f * f))
        lean = high * f / math.sqrt(1 - f * f)                     # (the dome falls away under it)
        on = lambda p, q_, o, z=z, a=a, cu=cu, cv=cv, lean=lean: put(cu + p, cv + q_, z + o - lean * (p * math.cos(a) + q_ * math.sin(a)))
        n = 14
        vs = [on(cr * w * math.cos(2 * math.pi * k / n), cr * w * math.sin(2 * math.pi * k / n), o) for w, o in ((1.25, -.12), (1., .34), (.78, .06)) for k in range(n)]
        B.put(rock, vs, [(j * n + k, j * n + (k + 1) % n, (j + 1) * n + (k + 1) % n, (j + 1) * n + k) for j in (0, 1) for k in range(n)])
        B.put(pit, vs[2 * n:], [tuple(range(n))])


def moon_map(mat, put, r):
    """The moon in outline on the floor (not filled in black: that's a pit in this game)."""
    for a, f, q in ((2.2, .42, .20), (.5, .58, .15), (4.1, .38, .26), (5.4, .66, .13), (3.2, .74, .11), (1.3, .16, .10), (1.4, .72, .12), (5.9, .30, .08)):
        c, d = r * f * math.cos(a), r * f * math.sin(a)
        ringed(mat, lambda u, v, h: put(u + c, v + d, h), r * q - 1.1, r * q, .09, 28)
        ringed(mat, lambda u, v, h: put(u + c, v + d, h), 0.01, r * q * .16, .09, 10)


def star(mat, put, u, v, r, h0, h1, turn=0., points=4):
    cut(mat, put, [(u + r * f * math.cos(a), v + r * f * math.sin(a)) for f, a in ((1. if k % 2 == 0 else .26, turn + math.pi * k / points) for k in range(2 * points))], h0, h1)


# --- the temple's ---------------------------------------------------------------------------------------------------------------------------

FOOT = [(3.4, -10), (3.4, 5.6), (2.2, 7.4), (-2.6, 7.4)]  # its mouldings: [(out, up)], bottom to top
ROLL = [(-2.6, 55.4), (1.3, 55.6), (1.9, 56.6), (1.3, 57.6), (.2, 57.8)]
HOLLOW = [(.2, 57.8), (.3, 61), (1., 64), (2.4, 66.4), (4.6, 68)]
FILLET = [(4.6, 68), (5., 68.2), (5., 69.6), (4.6, 69.8)]
CAP = [(4.6, 69.8), (4.6, 71.4), (4., 72.), (-2, 72.), (-2.2, 71)]


def palette():
    """Everything twice: [True] the sun's, [False] the moon's."""
    lime = [concrete('Limestone %d' % k, c, stain=.42, rough=.85) for k, c in enumerate(((.545, .440, .325), (.600, .490, .365), (.490, .390, .290)))]
    basalt = [concrete('Basalt %d' % k, c, stain=.42, rough=.7) for k, c in enumerate(((.205, .215, .285), (.240, .250, .325), (.175, .185, .250)))]
    return SimpleNamespace(
        stone={True: lime, False: basalt},
        trim={True: concrete('Pale limestone', (.70, .585, .44), stain=.35, rough=.75), False: concrete('Pale basalt', (.315, .33, .41), stain=.35, rough=.6)},
        foot={True: concrete('Limestone foot', (.30, .235, .18), stain=.4), False: concrete('Basalt foot', (.115, .12, .165), stain=.4)},
        leaf={True: painted('Gold leaf', (.92, .64, .24), .26, .8, .06, (.50, .33, .18)), False: painted('Silver leaf', (.70, .75, .86), .26, .85, .05, (.35, .36, .44))},
        face={True: pane('Gilt sun', (1., .70, .26), 2.4), False: pane('Moonstone', (.62, .76, 1.), 2.)},
        rock=concrete('Black moon', (.130, .128, .155), stain=.5, rough=.6), pit=concrete('Crater', (.075, .074, .095), stain=.4),
        hot={True: glow('Fire heart', (1., .86, .52), 26.), False: glow('Pale fire heart', (.80, .90, 1.), 24.)},
        warm={True: glow('Fire', (1., .48, .12), 11.), False: glow('Pale fire', (.34, .54, 1.), 11.)},
        flags=[concrete('Flag %d' % k, c, 0., .45, .62) for k, c in enumerate(((.168, .158, .170), (.192, .180, .192), (.145, .137, .150)))])


def leaves(m, q, e, s, half=2.1):
    """A leaf carved in the hollow cornice."""
    B.put(m.trim[q], [e.at(s - half + .2, .75, 58.6), e.at(s + half - .2, .75, 58.6), e.at(s + half, 1.7, 64), e.at(s, 3.5, 66.9), e.at(s - half, 1.7, 64)], [(0, 1, 2, 3, 4)])


def bezel(m, q, e, s, l):
    """A sign's panel: its frame and its rays. The sign itself: disc()."""
    put = on_face(e, s + l / 2, 33)
    slab(m.stone[q][0], e, s, s + l, 7, 56, 2.6)
    B.lathe(m.trim[q], put(0, 0, -.2), e.n.to_3d(), [(15.6, 0), (15.6, 1.), (14.4, 1.4), (13.4, .8), (13.4, 0)], 40)
    rays(m.leaf[q], put, 16.4, [6.6 if k % 2 else 4. for k in range(28)], 1.35, .5)
    for k in range(28):  # (each a little ridge)
        a, l2 = 2 * math.pi * k / 28, 6.6 if k % 2 else 4.
        c, z = math.cos(a), math.sin(a)
        B.put(m.leaf[q], [put(c * 16.4 + z * 1.35, z * 16.4 - c * 1.35, .1), put(c * (16.4 + l2), z * (16.4 + l2), .1), put(c * 16.4 - z * 1.35, z * 16.4 + c * 1.35, .1), put(c * 16.8, z * 16.8, 1.7)], [(0, 1, 3), (1, 2, 3)])


def disc(m, q, put, d, r=12.2):
    """The sun, or the moon's half's, and the black moon over it."""
    crescent_sun(m.face[q], put, r, d, 0, 1.1)
    moon(m.rock, m.pit, put, d * r, r - .4, 1.2)


def wings_panel(m, q, e, s, l):
    slab(m.stone[q][1], e, s, s + l, 7, 56, 2.6)
    wings(m.leaf[q], on_face(e, s + l / 2, 36))
    B.on(m.trim[q], e, s + l / 2 - 27, s + l / 2 + 27, 0, 1.2, 12, 15, .5)


def written(m, q, e, s, l, x, y):
    slab(m.stone[q][2], e, s, s + l, 7, 56, 2.6)
    for a, b, c, w in ((s + 8, s + l - 8, 11.4, 12.8), (s + 8, s + l - 8, 53., 54.4), (s + 8, s + 9.4, 11.4, 54.4), (s + l - 9.4, s + l - 8, 11.4, 54.4)):
        B.on(m.trim[q], e, a, b, -.4, .7, c, w, .4)
    glyphs(m.leaf[q] if dice(x, y, 6) < .5 else m.trim[q], on_face(e, s + l / 2, 33), x, y, 26, 18)


def blocks(m, q, e, s, l, x, y):
    """Great blocks in three courses."""
    for k in range(3):
        z0, z1 = 7.2 + k * 16.2, 7.2 + (k + 1) * 16.2
        n = max(1, round(l / 36))
        ends = [s] + [s + (i + (.5 if k % 2 else 0)) * l / n for i in range(1 - k % 2, n)] + [s + l]
        for a, b in zip(ends, ends[1:]):
            B.on(m.stone[q][int(dice(a + x, k + y, 11) * 3)], e, a + .25, b - .25, -2.6, -.3 + .6 * dice(b + x, k + y, 12), z0 + .25, z1 - .25, .8)


def reeds(m, q, e, s):
    """A half column: reeds bound under a bud."""
    B.lathe(m.trim[q], e.at(s, 0, 0), (0, 0, 1), [(4.8, 7), (4.8, 9.6), (3.4, 10.4), (3.9, 14), (3.4, 40), (3., 43)], 14, e.n.to_3d())
    for z in (41, 43, 45):
        B.lathe(m.leaf[q], e.at(s, 0, 0), (0, 0, 1), [(3., z), (3.7, z + .4), (3.7, z + 1.2), (3., z + 1.6)], 14, e.n.to_3d())
    B.lathe(m.trim[q], e.at(s, 0, 0), (0, 0, 1), [(3., 46.4), (4.8, 49), (4.6, 52), (3.6, 54), (4.9, 54.2), (4.9, 56)], 14, e.n.to_3d())


def bowl(m, q, c, seed):
    """A bowl of fire, its middle at c."""
    B.lathe(m.leaf[q], c, (0, 0, 1), [(1.4, -3), (4.4, -1.4), (6.6, 1.6), (7.4, 4.4), (6.8, 4.6), (5.6, 2.6), (.01, 2.2)], 18)
    fire(m.hot[q], m.warm[q], c + Vector((0, 0, 3 * U)), 5.4, seed)


def glyphs(mat, put, x, y, w, h):
    """Rows of the Court's writing: discs, crescents, rays, waves, eyes, steps."""
    cols, rows = int(w / 5.2), 3
    for c in range(cols):
        for r in range(rows):
            u, v, k, q = (c - (cols - 1) / 2) * 10.4, (r - 1) * 2 * h / 3, int(dice(x + c, y + r, 81) * 7), 3.6
            o = lambda a, b, z, u=u, v=v: put(u + a, v + b, z)
            if k == 0:
                cut(mat, o, [(q * math.cos(2 * math.pi * i / 16), q * math.sin(2 * math.pi * i / 16)) for i in range(16)], 0, .7)
            elif k == 1:
                crescent_sun(mat, o, q, .7, 0, .7, 10)
            elif k == 2:
                for i in (-1, 0, 1):
                    cut(mat, o, [(-4, i * 2.8 - .7), (4, i * 2.8 - .7), (4, i * 2.8 + .7), (-4, i * 2.8 + .7)], 0, .7)
            elif k == 3:
                star(mat, o, 0, 0, 4.6, 0, .7, 0, 4)
            elif k == 4:  # an eye
                cut(mat, o, [(-4.6, 0), (-2, -2), (2, -2), (4.6, 0), (2, 2), (-2, 2)], 0, .5)
                cut(mat, o, [(1.3 * math.cos(2 * math.pi * i / 10), 1.3 * math.sin(2 * math.pi * i / 10)) for i in range(10)], .5, 1.1)
            elif k == 5:  # a sun on the horizon
                cut(mat, o, [(q * math.cos(math.pi * i / 10), q * math.sin(math.pi * i / 10) - 1) for i in range(11)], 0, .7)
                cut(mat, o, [(-4.6, -3.6), (4.6, -3.6), (4.6, -2.3), (-4.6, -2.3)], 0, .7)
            else:
                cut(mat, o, [(-4, -3.6), (4, -3.6), (0, 4)], 0, .7)


def wings(gold, put):
    for f in (-1, 1):
        for row, (n, long, h) in enumerate(((9, 23, .5), (7, 15, 1.1), (5, 9, 1.7))):
            for k in range(n):
                a = math.radians(12 - k * (62 / n))
                r0, l, w = 7, long * (1 - .055 * k), 1.75
                c, s = math.cos(a), math.sin(a)
                base = (r0, 5.5 - k * .5 - row * .2)
                pts = [(base[0] - s * -w, base[1] + c * -w), (base[0] + c * l + s * w, base[1] + s * l - c * w), (base[0] + c * (l + 2), base[1] + s * (l + 2)), (base[0] + c * l - s * w, base[1] + s * l + c * w), (base[0] - s * w, base[1] + c * w)]
                pts = [(f * u, v) for u, v in pts]
                cut(gold, put, pts if f > 0 else pts[::-1], h - .5, h + .25 + .04 * k)


def obelisk(stone, cap, x, y, z, high, wide):
    for h0, h1, w0, w1 in ((0, 4, wide + 2.4, wide + 2.4), (4, high - wide * 1.5, wide, wide * .70)):
        q = [W(x + sx * w, y + sy * w, z + h) for h, w in ((h0, w0), (h1, w1)) for sx, sy in ((-1, 1), (1, 1), (1, -1), (-1, -1))]
        B.put(stone, q, [(k, (k + 1) % 4, 4 + (k + 1) % 4, 4 + k) for k in range(4)] + [(4, 5, 6, 7)])
    h, w = high - wide * 1.5, wide * .74
    q = [W(x + sx * w, y + sy * w, z + h) for sx, sy in ((-1, 1), (1, 1), (1, -1), (-1, -1))] + [W(x, y, z + high)]
    B.put(cap, q, [(k, (k + 1) % 4, 4) for k in range(4)])


def fire(hot, warm, p, r, seed):
    """Tongues of flame in a bowl."""
    for k in range(7):
        a, f = 2 * math.pi * k / 6, .58 if k < 6 else 0
        c = p + Vector((math.cos(a), math.sin(a), 0)) * r * f * U
        l, w = r * (1.3 + .9 * dice(seed, k, 5)) * (1.5 if k == 6 else 1), r * .34
        lean = Vector((math.cos(a + 1), math.sin(a + 1), 0)) * .16 * r * U
        string(hot if k == 6 else warm, [c, c + Vector((0, 0, .35 * l * U)) + lean, c + Vector((0, 0, .7 * l * U)) - lean * .4, c + Vector((0, 0, l * U)) + lean * .6], [w * .8, w, w * .55, .06], 8)


# --- floor and crates ---------------------------------------------------------------------------------------------------------------------

def flag(m, x, y, w, r):
    """A square of the floor: one flag or two."""
    parts = [(0, 0, w, 72)] if r < .5 else [(0, 0, w, 36), (0, 36, w, 72)] if r < .75 or w == 36 else [(0, 0, 36, 72), (36, 0, 72, 72)]
    for k, (a, b, c, d) in enumerate(parts):
        B.box(m.flags[int(dice(x + k, y, 3) * 3)], x + a + .6, y + b + .6, -4, x + c - .6, y + d - .6, 0, .8)


def dial(mat, put):
    """The dial in the floor's middle: the moon's face in the sun."""
    for r0, r1 in ((118, 122), (111, 112.2), (52, 54)):
        ringed(mat, put, r0, r1, .09, 96)
    for k in range(16):
        a, l = 2 * math.pi * k / 16, 106 if k % 2 == 0 else 84
        cut(mat, put, [(q * math.cos(a + o), q * math.sin(a + o)) for q, o in ((58, -.10), (l, 0), (58, .10))], 0, .09)
    moon_map(mat, put, 52)


def sundial(m, q, x, y, h, d, pointer=True):
    """A crate: a stone stand with a sundial on it. d None: the sign left off."""
    pts, sides = around(x, y, h)
    B.box(m.foot[q], x - h, y - h, 0, x + h, y + h, 5, .8)
    B.box(m.stone[q][int(dice(x, y, 3) * 3)], x - h + 2, y - h + 2, 4, x + h - 2, y + h - 2, 24, .8)
    for e in sides:
        o = on_face(e, h, 14.6)
        star(m.leaf[q], lambda u, v, z, o=o: o(u, v, z - 2), 0, 0, 7.4, 0, .9, 0, 6)
        B.put(m.trim[q], [e.at(2, -2, 23), e.at(2 * h - 2, -2, 23), e.at(2 * h, 0, 28), e.at(0, 0, 28)], [(0, 1, 2, 3)])
    B.box(m.trim[q], x - h, y - h, 28, x + h, y + h, 32, .8)
    put = on_top(x, y, 32)
    B.lathe(m.leaf[q], W(x, y, 32), (0, 0, 1), [(h * .86, 0), (h * .86, .8), (h * .80, 1.2), (h * .78, .7), (.01, .7)], 40)
    for k in range(12):
        a = 2 * math.pi * k / 12
        cut(m.rock, put, [(f * h * math.cos(a) - o * math.sin(a), f * h * math.sin(a) + o * math.cos(a)) for f, o in ((.52, -.5), (.72, -.5), (.72, .5), (.52, .5))], .7, .95)
    if d is not None:
        crescent_sun(m.face[q], put, h * .30, d, .7, 1.1, 14)
    if pointer:
        for o in (-.8, .8):
            B.put(m.rock, [W(x + o, y + h * .56, 32.8), W(x + o, y - h * .60, 32.8), W(x + o, y - h * .60, 44)], [(0, 1, 2) if o > 0 else (0, 2, 1)])
        B.put(m.leaf[q], [W(x - .8, y + h * .56, 32.8), W(x + .8, y + h * .56, 32.8), W(x + .8, y - h * .60, 44), W(x - .8, y - h * .60, 44)], [(0, 1, 2, 3)])
        B.put(m.rock, [W(x + .8, y - h * .60, 32.8), W(x - .8, y - h * .60, 32.8), W(x - .8, y - h * .60, 44), W(x + .8, y - h * .60, 44)], [(0, 1, 2, 3)])
    return sides

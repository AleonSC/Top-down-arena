"""The Devourer's throat kit for the game's 3D view (Assets/Scripts/Game/Views/Arena/ThroatArena.cs): walls of wet hide with muscle, gills, blisters and
mouths in it, ribs, the lip it rolls over the wall's edge in, fangs and a spine for the tops, a stomach's lining for a floor and back teeth for crates,
each baked in Blender from the mockup's own flesh (../ArenaMockup/tissue.py), all on one picture (bake.py).
Usage: ../.venv/bin/python throat.py [out file]     (../build.sh throat runs it; about 18 minutes)

Every panel is alike at its two ends, its folds and its marbling both, so any fits beside any other; a rib lies over each joint. lit<name>: only what glows
in that panel, and what it throws on the flesh round it. The walls are looked down on a little (DOWN) and drawn pulled up to their full height again."""
import math
import bpy
import numpy as np
from bake import B, CUT, LIT, M, above, file, kit, light, look
from chapel import pane
from kit import Mat
from materials import FACES, painted, rounded
from mathutils import Vector
from solids import Edge, MID, U, W, dice
from tissue import BACK, HIDE, LINING, UP, block, blisters, fang, folds, gills, grid, lining, meat, molar, mouth, muscle, puckered, ridge, round_gills, sac, swell, tissues, torn
from wax import around, blob, on_face, on_top, string

X, Y = 800., 450.              # where everything is built: Blender's own middle, so a place there is a place on the piece
GROUND, CRUST = 4 * M, 2 * M   # how far the floor's and the tops' pictures reach before they repeat
DOWN = math.radians(28)
SQUAT = math.cos(DOWN)

m = tissues()
m.raw = meat('Raw muscle, near', (.64, .110, .105), fats=.25, fibre=(9., 9., .8), wet=.2)
m.ember, m.gill = Mat('Belly', (.10, .012, .010), .9).m, pane('Gill light, low', (1., .44, .10), 1.7)  # (in daylight; lit<name> has them bright)
m.slime = Mat('Slime, solid', (.86, .70, .64), .08, 0., coat=1.).m  # (the game lets you see through it)
m.deep = Mat('Gullet, dark', (.075, .010, .026), .95, spec=.05).m  # (from this near it'd mirror the sky)
hide, back, floor = rounded(meat(**HIDE), M, False), rounded(meat(**BACK), CRUST, True), rounded(meat(**{**LINING, 'coat': 0., 'spec': .10}), GROUND, True)
iron = painted('Black iron', (.135, .120, .125), .42, .6, .10, (.36, .28, .24))


# --- from where ---------------------------------------------------------------------------------------------------------------------------

def wall_of():
    """Three panels' length of wall; the middle one is the piece, from s = M."""
    return Edge(Vector((X - M, -Y)), Vector((X + 2 * M, -Y)))


def slant(e, s, z, down=DOWN):
    """On a face from in front and above it."""
    to = -e.n.to_3d() * math.cos(down) + Vector((0, 0, -math.sin(down)))
    look(e.at(s, 0, z) - to * 70 * U, to, (0, 0, 1))
    light((.55, 1., -.8))


def over(x, y):
    """Straight down on a wall's top."""
    look(W(x, y, 160), (0, 0, -1), (0, 1, 0))
    light((.5, .35, -1.1))


def sheet(mat, e, s, d, z, o, nd=None, nz=None):
    """A sheet over the wall: arrays of places along it, off it and up it, each pushed out by o (its way out: nd, nz)."""
    d, z = d + (o if nd is None else o * nd), z if nz is None else z + o * nz
    a = e.at(0, 0, 0)
    t, n = (e.at(1, 0, 0) - a), (e.at(0, 1, 0) - a)
    vs = np.array(a) + s[..., None] * np.array(t) + d[..., None] * np.array(n) + z[..., None] * np.array(UP * U)
    k, c = s.shape
    B.put(mat, vs.reshape(-1, 3).tolist(), [(i * c + j, i * c + j + 1, (i + 1) * c + j + 1, (i + 1) * c + j) for i in range(k - 1) for j in range(c - 1)])


# --- the walls ----------------------------------------------------------------------------------------------------------------------------

def common(u, y, z, seed, free=17.):
    """A panel's folds: its own in the middle, and at its ends those every panel has there (u: along it from its start; y: another way through them)."""
    def field(x, y):
        return 1.7 * swell(x, y, z, 44) + 5.4 * folds(x * .62, y * .62, z + 36 * (u / M) * (1 - u / M), 14., soft=.06) - 3.6 + .5 * swell(x, y, z, 8)
    near = np.minimum(u, M - u)
    k = np.clip((near - 5) / free, 0, 1)
    k = k * k * (3 - 2 * k)
    return field(np.where(u < M / 2, u, u - M), y) * (1 - k) + field(u + 311. * seed, y + 97. * seed) * k


def panel(kind, seed, hot=False):
    for i, f in enumerate(FACES):
        f.default_value = seed * 1.7
    e = wall_of()
    u, z = np.meshgrid(np.linspace(-8, M + 8, 177), np.linspace(-6, 77, 167))
    o = common(np.mod(u, M), 0. * u, z, seed)
    a, b, v = 2.3 * seed, 4.1 * seed + 1, u - M / 2
    o = {'gills': round_gills, 'mouth': puckered}[kind](o, v, z) if kind in ('gills', 'mouth') else torn(o, v, z, a, b) if kind == 'raw' else o
    if kind == 'gills':
        o = o - 1.7 * np.clip((31 - np.abs(v)) / 5, 0, 1) * np.clip((13 - np.abs(z - 34)) / 5, 0, 1)  # (their light stands clear of it)
    near = np.minimum(np.mod(u, M), M - np.mod(u, M))   # (how far from a joint: it's drawn in under the rib, and rolls up on both sides of it)
    k, open_ = ridge(near, 9), np.clip((z - 5) / 6, 0, 1) * np.clip((62 - z) / 6, 0, 1)
    o = o * (1 - .7 * k) + open_ * (2.8 * ridge(near - 8.4, 2.6) - 3. * ridge(near, 5.)) + (1 - open_) * 4. * ridge(near, 6.4)
    sheet(hide, e, u + M, 0. * u, z, o)
    at = 1.5 * M
    if kind == 'gills':
        gills(m, e, at, 3.2)
    elif kind == 'blisters':
        blisters(m, e, at, seed)
    elif kind == 'raw':
        muscle(m, on_face(e, at, 33), a, b)
    elif kind == 'mouth':
        mouth(m, e, at, 33, 21.4, seed, lips=False)
        d = bpy.data.lights.new('Belly', 'POINT')  # (what burns far down in it, out of sight)
        d.color, d.energy, d.shadow_soft_size = (1., .34, .08), 9., .06
        o = bpy.data.objects.new('Belly', d)
        o.location = e.at(at, -8.4, 35)
        bpy.context.scene.collection.objects.link(o)
    B.box(m.deep, X - 40, Y - 30, -6, X + M + 40, Y - 19, 80)
    B.box(m.lining, X - 40, Y - 4, -8, X + M + 40, Y + 60, -.6)  # (the floor: it darkens their feet)
    return lambda: slant(e, at, M / 2)


def lips():
    """A mouth's own lips and its first row of teeth, to stand out from the wall."""
    e = wall_of()
    mouth(m, e, 1.5 * M, 33, 21.4, 3, throat=False)
    return lambda: slant(e, 1.5 * M, 33)


RIB = [(1., 0), (1.4, 10), (1.6, 20), (1.6, 30), (1.8, 40), (2.8, 49), (4., 58), (4., 66)]


def rib(k):
    """One lying over a joint, flesh grown over its two ends, and over some of them on the way."""
    e = wall_of()
    s = 1.5 * M
    string(m.rib, [e.at(s + 1.3 * math.sin(z * .07 + 2 * k), d, z) for d, z in RIB], [v * (1 + .07 * k) for v in (3.8, 4.4, 4.5, 4.2, 4.2, 4.5, 4.3, 3.6)], 20)
    put = on_face(e, s)
    for z, wide, tall in [(50.5, 8.2, 6.)] + ([(26, 6.6, 4.6)] if k == 1 else [(43, 7., 4.4), (17, 5.8, 3.2)] if k == 2 else []):
        for q, (a, b, c, turn) in enumerate(((0, 0, 1., 6), (-.42, .34, .62, 24), (.46, -.28, .66, 18), (.1, .62, .5, -10))):
            blob(m.hide if z > 50 else m.gum, put, (wide * a, z + tall * b, .8), (wide * (.52 + .48 * c), tall * .62 * c, 5.8 * (.7 + .3 * c)), turn * (1 if (q + k) % 2 else -1), 28, 10, -.2)
    return lambda: slant(e, s, 32)


# the lip: up out of the face, over the edge, down on the top: (out, up)
LIP = [(-3, 49), (.5, 50.4), (3.4, 53.5), (5.4, 58), (6.4, 63), (6.2, 68), (4.4, 71.8), (1.2, 73.8), (-3, 74.4), (-7, 73.6), (-10, 71.8), (-12, 69.5)]


def rolled(e, seed):
    """The hide rolled over the wall's edge, in fat uneven folds."""
    path = [Vector(q) for q in LIP]
    far = np.cumsum([0] + [(b - a).length for a, b in zip(path, path[1:])])
    t = np.linspace(0, far[-1], int(far[-1]))
    d, z = np.interp(t, far, [q.x for q in path]), np.interp(t, far, [q.y for q in path])
    for _ in range(4):
        d[1:-1], z[1:-1] = (d[:-2] + 2 * d[1:-1] + d[2:]) / 4, (z[:-2] + 2 * z[1:-1] + z[2:]) / 4
    dd, dz = np.gradient(d), np.gradient(z)
    q = np.hypot(dd, dz)
    u = np.linspace(-12, M + 12, 121)
    w = 2 * math.pi / M
    s, d_, z_ = u[:, None] + 0 * d, d + 0 * u[:, None], z + 0 * u[:, None]
    # (round a ring as long as a panel, so it carries on into itself)
    x, y = 11.5 * np.sin(w * s), 11.5 * np.cos(w * s)
    o = 1.6 * swell(x + 60 * seed, y, z_ * .8 + d_, 20) + 4.6 * folds(x * .9 + 40 * seed, y * .9, (z_ - d_) * .5, 8.6, .6, .07) - 2.6 + .4 * swell(s * 0 + x, y, z_ + d_, 6)
    edge = 2.6 * np.sin(2 * w * s + seed) + 1.7 * np.sin(5 * w * s + 2 * seed) + 1.2 * np.sin(9 * w * s)  # (where it begins and ends isn't straight)
    low, high = np.clip(1 - (t - t[0]) / 14, 0, 1), np.clip(1 - (t[-1] - t) / 14, 0, 1)
    sheet(hide, e, s + M, d_ - high * edge * .9, z_ + low * edge, o * np.clip(np.minimum(t - t[0], t[-1] - t) / 5, 0, 1) ** .5, dz / q, -dd / q)


def lip(k):
    e = wall_of()
    rolled(e, k)
    return lambda: slant(e, 1.5 * M, 62)


def brim(k):
    """The same lip from above."""
    e = wall_of()
    rolled(e, k)
    return lambda: over(X + M / 2, Y - (BRIM_IN - BRIM_OUT) / 2)


BRIM_OUT, BRIM_IN = 9., 15.
POST = 8.6  # half the flesh on a wall's corner


def trunk(k, top=73.):
    """What stands on a wall's corner: the hide in fat folds round it."""
    n = 96
    a, z = np.meshgrid(np.linspace(0, 2 * math.pi, n + 1), np.linspace(-4, top, 110))
    x, y = np.cos(a), np.sin(a)
    r = POST - 1.5 + 4. * folds(x * 6.5 + 50 * k, y * 6.5, z * .72, 10.5, .5, .06) - 2.2 + .9 * swell(x * 9 + 50 * k, y * 9, z, 24) + 1.2 * ridge(z - top + 6, 6) + 1.8 * ridge(z, 6)
    r = np.where(z > top - 3, r * np.sqrt(np.clip(1 - ((z - top + 3) / 3.2) ** 2, 0, 1)), r)
    vs = np.stack(((X + r * x - MID[0]) * U, (MID[1] - Y + r * y) * U, z * U), -1).reshape(-1, 3).tolist()
    B.put(m.hide, vs, [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i) for j in range(109) for i in range(n)])


def post(k):
    """One side of it: its left half goes on to the corner's other side, its right edge lies on the wall."""
    trunk(k)
    e = Edge(Vector((X - 40, -Y - POST)), Vector((X + 40, -Y - POST)))
    B.box(m.hide, X - 40, Y - 30, -8, X, Y - 2, 90)
    return lambda: slant(e, 40, M / 2)


SKIRT = [(9.6, -2.5), (8.4, .6), (6.2, 3.6), (4.0, 6.8), (2.2, 9.6), (0., 12), (-3., 13.2)]


def foot(k):
    """The hide spread over the floor at the wall's foot."""
    e = wall_of()
    path = [Vector(q) for q in SKIRT]
    far = np.cumsum([0] + [(b - a).length for a, b in zip(path, path[1:])])
    t = np.linspace(0, far[-1], 44)
    d, z = np.interp(t, far, [q.x for q in path]), np.interp(t, far, [q.y for q in path])
    s = np.linspace(-12, M + 12, 161)[:, None] + 0 * d
    w = 2 * math.pi / M
    x, y = 11.5 * np.sin(w * s), 11.5 * np.cos(w * s)
    d_, z_ = d + 0 * s, z + 0 * s
    out = 1.5 * np.sin(2 * w * s + 2 * k) + 1.1 * np.sin(5 * w * s + k) + .7 * np.sin(9 * w * s + 3 * k)  # (its edges aren't straight)
    o = 1.2 * swell(x + 50 * k, y, z_ + d_, 18) + 3.8 * folds(x * .9 + 30 * k, y * .9, (z_ - d_) * .5, 9., .6, .08) - 2.4
    low, high = np.clip(1 - t / 9, 0, 1), np.clip(1 - (t[-1] - t) / 9, 0, 1)
    sheet(hide, e, s + M, d_ + (o + out) * (.35 + .65 * low), z_ + .7 * o + 1.3 * high * out, 0 * s)
    return lambda: slant(e, 1.5 * M, 5)


def knob(k):
    """Over a corner of the tops: the lip's folds drawn together."""
    a, f = np.meshgrid(np.linspace(0, 2 * math.pi, 97), np.linspace(.001, 1, 40))
    x, y = np.cos(a), np.sin(a)
    r = f * (12.4 + 1.1 * np.sin(3 * a + k) + .8 * np.sin(5 * a + 2 * k) + .6 * np.sin(8 * a))
    h = 5.4 * np.sqrt(1 - .98 * f ** 2) + (3.4 * folds(r * x * .8 + 60 * k, r * y * .8, 0 * x, 9.6, .55, .12) - 2.2) * (1 - f ** 6)
    vs = np.stack(((X + r * x - MID[0]) * U, (MID[1] - Y + r * y) * U, h * U), -1).reshape(-1, 3).tolist()
    B.put(m.hide, vs, [(j * 97 + i, j * 97 + i + 1, (j + 1) * 97 + i + 1, (j + 1) * 97 + i) for j in range(39) for i in range(96)])
    return lambda: over(X, Y)


def drool(k):
    """Spit run down from the lip."""
    e = wall_of()
    s, long = 1.5 * M, (10, 17, 25)[k]
    string(m.slime, [e.at(s, 6.6, 67), e.at(s, 7.4, 62), e.at(s, 6.8, 60 - long * .4), e.at(s, 6.4, 60 - long * .85), e.at(s, 6.3, 60 - long), e.at(s, 6.3, 58.6 - long)], [2.2, 1.4, .55, .62, 1.2, .2], 14)
    return lambda: slant(e, s, 52)


def lamp():
    e = wall_of()
    sac(m, e, 1.5 * M)
    return lambda: slant(e, 1.5 * M, 50)


# --- on top -------------------------------------------------------------------------------------------------------------------------------

TALL = 24, 27, 42
LOW = 4.  # how far under its foot a standing thing's picture begins


def standing():
    return Edge(Vector((X - 40, -Y)), Vector((X + 40, -Y)))


def tooth(k):
    """A fang in its gum, seen from the front: it bows toward you."""
    foot, r, tall = W(X, Y, 0), (4.3, 4.1, 6.2)[k], TALL[k]
    B.lathe(m.gum, foot, (0, 0, 1), [(r * 1.7, -4), (r * 1.56, 1.2), (r * 1.3, 3.4), (r * 1.0, 4.6), (r * .8, 4.)], 26)
    fang(m.tooth, foot - UP * U, UP, Vector(((.2, -.16, .1)[k], -.1, 0)), tall, r * 1.02, 20, .5)
    e = standing()
    return lambda: slant(e, 40, tall / 2 - LOW / 2 + 1)


def papillae(k):
    """Small soft points standing on the hide."""
    for q in range(9 + 2 * k):
        a, r = q * 2.4 + 3 * k, 3.1 * math.sqrt(q)
        x, y = X + r * 1.35 * math.cos(a), Y + r * .8 * math.sin(a)
        tall = (9 - .55 * r) * (.7 + .6 * dice(q, k, 5))
        out = Vector((math.cos(a), -math.sin(a), 0)) * .16
        string(m.lip, [W(x, y, -1) + (UP + out * f) * tall * f * U for f in (0, .2, .5, .8, .95, 1.03)], [2.5, 2.3, 1.7, 1.15, .7, .1], 12)
    e = standing()
    return lambda: slant(e, 40, 5)


def spine():
    """A length of backbone sunk in the hide: six to a panel."""
    long = 12.
    for k in range(-1, 8):
        put = on_top(X + (k + .5) * long, Y, 0)
        blob(m.gum, put, (0, 0, -1.6), (7.2, 9.6, 4.4), n=26, m=9, low=-.3)
        blob(m.rib, put, (0, 0, .8), (5., 4.2, 3.8), n=22, m=9, low=-.6)
        fang(m.rib, W(X + (k + .5) * long, Y, 2.6), UP, Vector((-1, 0, 0)), 9.5, 2.4, 12, .7)
        for o in (-1, 1):
            fang(m.rib, W(X + (k + .5) * long, Y + 3 * o, 1.8), Vector((0, -o, .25)), Vector((-.5, 0, -.35)), 10., 1.9, 10, .5)
    e = Edge(Vector((X - M, -Y)), Vector((X + 2 * M, -Y)))
    return lambda: slant(e, 1.5 * M, 1.5, math.radians(56))


def gland(k):
    """A puckered pore on a wide top, from above."""
    put = on_top(X, Y, 0)
    n = 11 + 2 * k
    for q in range(n):
        a = 2 * math.pi * q / n
        path = [put(r * math.cos(a + .02 * r), r * math.sin(a + .02 * r), h) for r, h in ((2., -2.4), (4., .8), (7., 2.), (10.5, 1.6), (14., -.4), (15.5, -2.))]
        string(m.hide, path, [.7, 1.3, 2.1, 2.7, 2.2, .8], 12)
    B.lathe(m.deep, W(X, Y, -1.4), (0, 0, 1), [(5., 0), (.01, -.5)], 20)
    return lambda: over(X, Y)


def ground():
    lining(floor, X - 9, Y - 9, X + GROUND + 9, Y + GROUND + 9, 1.6, .10)
    return lambda: above(X + GROUND / 2, Y + GROUND / 2, GROUND, GROUND)


def crust():
    """The hide on the walls' tops: folds that carry on into themselves."""
    waves = [(i, j, dice(i, j, 57) * 6.283) for i, j in ((3, 1), (2, 4), (4, 3), (5, -1), (1, -4), (3, -4), (0, 5), (4, -3), (2, 2), (5, 2))]
    xs = np.arange(-9, CRUST + 10, 1.)
    x, y = np.meshgrid(xs, xs)
    k = 2 * math.pi / CRUST
    warp = 4 * np.sin(k * x + 1.4 * np.sin(k * y)) + 2.4 * np.sin(3 * k * x - 2 * k * y)
    t = sum(np.cos(k * (i * (x + warp) + j * (y - warp)) + o) for i, j, o in waves) / 3
    h = -5 + 5 * np.minimum(1, np.sqrt(t * t + .016) * 1.7) ** .6 + .3 * np.sin(9 * k * x + 2 * np.sin(4 * k * y)) * np.sin(8 * k * y)
    n = len(xs)
    vs = np.stack(((X + x - MID[0]) * U, (MID[1] - Y - y) * U, h * U), -1).reshape(-1, 3).tolist()
    B.put(back, vs, [(j * n + i, (j + 1) * n + i, (j + 1) * n + i + 1, j * n + i + 1) for j in range(n - 1) for i in range(n - 1)])
    return lambda: above(X + CRUST / 2, Y + CRUST / 2, CRUST, CRUST)


# --- crates: back teeth -------------------------------------------------------------------------------------------------------------------

BLOCK, HIGH = 23., 31.


def crate(k, heavy):
    x, y = X + 7 * k, Y + 5 * k
    molar(m, x, y, BLOCK - .4, square=9.)
    if heavy:  # an iron crown, strapped on
        block(iron, x, y, [(BLOCK + .1, 17), (BLOCK + .4, 17.6), (BLOCK + .4, 28.4), (BLOCK - .6, 30.4), (BLOCK - 3.4, 31), (BLOCK - 4.4, 30.4), (BLOCK - 4.6, 24)], 64, 9.)
        for w, l, z in ((3.4, BLOCK - .4, 34.1), (BLOCK - .4, 3.4, 34.4)):
            B.box(iron, x - w, y - l, 20, x + w, y + l, z, .8)
        for u, v in [(a, b) for a in (-1, 0, 1) for b in (-1, 0, 1)]:
            B.lathe(iron, W(x + u * 15 * (1 if v == 0 else .0) + (u * 20.6 if v else 0), y + v * 15 * (1 if u == 0 else 0) + (v * 20.6 if u else 0), 30.6 if u and v else 34.2), (0, 0, 1), [(1.7, 0), (1.5, .7), (.8, 1.3), (.01, 1.4)], 14)
    return x, y, next(e for e in around(x, y, BLOCK)[1] if e.faces_you)


def crate_top(k, heavy=False):
    x, y, _ = crate(k, heavy)
    B.box(m.gum, x - 40, y - 40, -4, x + 40, y + 40, 14)
    return lambda: above(x, y, 2 * BLOCK, 2 * BLOCK)


def crate_side(k, heavy=False):
    x, y, e = crate(k, heavy)
    B.on(m.lining, e, -40, e.len + 40, 0, 40, -6, -.1)
    B.on(iron if heavy else m.enamel, e, -40, e.len + 40, -14, -5, -6, 60)
    return lambda: slant(e, e.len / 2, HIGH / 2)


def cuff():
    """The gum round a tooth's foot, one side of it."""
    x, y = X, Y
    molar(m, x, y, BLOCK - .4, square=9., crown=False)
    e = next(e for e in around(x, y, BLOCK)[1] if e.faces_you)
    return lambda: slant(e, e.len / 2, 6)


# name: how it's built, its size in units, pixels a unit, its kind (0: a picture)
PIECES = {}
for i in range(5):
    PIECES['hide%d' % i] = (lambda i=i: panel('hide', 1 + i), M, M * SQUAT, 5, 0)
for i in range(3):
    PIECES['raw%d' % i] = (lambda i=i: panel('raw', 11 + i), M, M * SQUAT, 5, 0)
    PIECES['rib%d' % i] = (lambda i=i: rib(i), 18, 48 * SQUAT, 6, CUT)
    PIECES['lip%d' % i] = (lambda i=i: lip(i), M, 28 * SQUAT, 5, CUT)
    PIECES['brim%d' % i] = (lambda i=i: brim(i), M, BRIM_IN + BRIM_OUT, 5, CUT)
    PIECES['foot%d' % i] = (lambda i=i: foot(i), M, 26 * SQUAT, 5, CUT)
    PIECES['drool%d' % i] = (lambda i=i: drool(i), 8, 36 * SQUAT, 6, CUT)
    PIECES['fang%d' % i] = (lambda i=i: tooth(i), 24, (TALL[i] + LOW + 2) * SQUAT, 6, CUT)
for i, n in enumerate(('gills', 'blisters', 'mouth')):
    PIECES[n] = (lambda i=i, n=n: panel(n, 21 + i), M, M * SQUAT, 5, 0)
    if n == 'blisters':
        continue
    PIECES['lit' + n] = (lambda i=i, n=n: panel(n, 21 + i, True), M, M * SQUAT, 3.5, LIT)
PIECES['lips'] = (lips, 60, 60 * SQUAT, 5, CUT)
PIECES['ground'] = (ground, GROUND, GROUND, 3.5, 0)
PIECES['crust'] = (crust, CRUST, CRUST, 4, 0)
for i in range(2):
    PIECES['post%d' % i] = (lambda i=i: post(i), 2 * POST, M * SQUAT, 5, CUT)
    PIECES['knob%d' % i] = (lambda i=i: knob(i), 34, 34, 5, CUT)
    PIECES['papillae%d' % i] = (lambda i=i: papillae(i), 34, 18 * SQUAT, 6, CUT)
    PIECES['gland%d' % i] = (lambda i=i: gland(i), 38, 38, 5, CUT)
    PIECES['molartop%d' % i] = (lambda i=i: crate_top(i), 2 * BLOCK, 2 * BLOCK, 6, 0)
    PIECES['molarside%d' % i] = (lambda i=i: crate_side(i), 2 * BLOCK, HIGH * SQUAT, 6, 0)
PIECES['spine'] = (spine, M, 32, 5, CUT)
PIECES['lamp'] = (lamp, 30, 40 * SQUAT, 6, CUT)
PIECES['crowntop'] = (lambda: crate_top(2, True), 2 * BLOCK, 2 * BLOCK, 6, 0)
PIECES['crownside'] = (lambda: crate_side(2, True), 2 * BLOCK, HIGH * SQUAT, 6, 0)
PIECES['cuff'] = (cuff, 60, 18 * SQUAT, 6, CUT)

if __name__ == '__main__':
    kit(PIECES, file('Throat'))

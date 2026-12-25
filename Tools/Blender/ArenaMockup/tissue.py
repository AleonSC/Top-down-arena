"""What the Devourer's throat is made of: wet tissue, its folds, muscle under torn hide, gills, mouths, blisters, back teeth and a stomach's lining. Used by
the mockup's looks (devourer_looks.py) and by its kit in the game (../ArenaKit/throat.py)."""
import math
from types import SimpleNamespace
import numpy as np
from chapel import pane
from kit import Mat, glow, lin
from materials import bump, mix, noise, ramp
from mathutils import Vector
from solids import B, MID, U, W, dice
from wax import blob, on_face, string

UP = Vector((0, 0, 1))


# --- shapes -----------------------------------------------------------------------------------------------------------------------------

def torus(mat, p, axis, R, r, n=30, m=8, lump=0.):
    """A ring round `axis`; `lump`: how uneven its thickness is."""
    axis = Vector(axis).normalized()
    u = axis.orthogonal().normalized()
    v, vs = axis.cross(u), []
    for i in range(n):
        a = 2 * math.pi * i / n
        out, q = u * math.cos(a) + v * math.sin(a), r * (1 + lump * (math.sin(3 * a + R) * .5 + math.sin(7 * a + 2 * R) * .5))
        vs += [Vector(p) + (out * (R + q * math.cos(b)) + axis * q * math.sin(b)) * U for b in (2 * math.pi * j / m for j in range(m))]
    B.put(mat, vs, [(i * m + j, (i + 1) % n * m + j, (i + 1) % n * m + (j + 1) % m, i * m + (j + 1) % m) for i in range(n) for j in range(m)])


def fang(mat, p, up, lean, long, r, n=8, bow=.45):
    """A tooth or a claw: from p along `up`, bowed over toward `lean`."""
    up, lean = Vector(up).normalized(), Vector(lean)
    t = [k / 7 for k in range(8)]
    string(mat, [p + (up * long * (a - .12 * a * a) + lean * long * bow * a * a) * U for a in t], [max(.12, r * (1 - a ** 1.35) ** .8) for a in t], n)


def grid(mat, put, f, u0, u1, v0, v1, n, m):
    """A sheet: put(u, v, f(u, v))."""
    vs = [put(u0 + (u1 - u0) * i / n, v0 + (v1 - v0) * j / m, f(u0 + (u1 - u0) * i / n, v0 + (v1 - v0) * j / m)) for j in range(m + 1) for i in range(n + 1)]
    B.put(mat, vs, [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i) for j in range(m) for i in range(n)])


def squarish(a, k=4.):
    """How far out a rounded square's edge is, at the angle a."""
    return (abs(math.cos(a)) ** k + abs(math.sin(a)) ** k) ** (-1 / k)


def block(mat, x, y, rings, n=40, k=4., shape=None):
    """A lump standing on the floor: rings [(half width, height)] bottom to top, closed at the top. shape(place, from the middle) moves its points."""
    vs = []
    for h, z in rings:
        for i in range(n):
            a = 2 * math.pi * i / n
            q = Vector((h * squarish(a, k) * math.cos(a), h * squarish(a, k) * math.sin(a), z))
            q = shape(q) if shape else q
            vs.append(W(x + q.x, y - q.y, q.z))
    B.put(mat, vs, [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(len(rings) - 1) for i in range(n)] + [tuple(range((len(rings) - 1) * n, len(rings) * n))])


# --- materials --------------------------------------------------------------------------------------------------------------------------

def flesh(name, color, wet=.30, vein=(.20, .03, .10), lumps=.6):
    """Wet muscle: blotched, veined, dark down in its folds."""
    m = Mat(name, color, wet, 0., spec=.5, coat=.55)
    m.set('Coat Roughness', .22)
    big, mid, fine = noise(m, .55, 4., .6, .8), noise(m, 2.6, 6., .66, 1.2), noise(m, 16., 3.)
    c = mix(m, ramp(m, big, .32, .68, 0, 1), tuple(v * .62 for v in color), tuple(min(1, v * 1.25) for v in color))
    c = mix(m, ramp(m, mid, .52, .66, 0, .55), c, vein)
    m.link(c, 'Base Color')
    m.link(ramp(m, mid, .3, .7, wet * .7, wet * 1.7), 'Roughness')
    bump(m, (big, .4 * lumps, .06), (mid, .45 * lumps, .025), (fine, .12, .004))
    m.dirt((.055, .010, .028), .30, .85)
    return m.m


def bone(name, color, dark=(.24, .15, .11), rough=.48):
    m = Mat(name, color, rough, 0., spec=.4)
    big, mid = noise(m, .9, 5., .6, .6), noise(m, 6., 6., .7)
    c = mix(m, ramp(m, big, .3, .7, 0, 1), tuple(v * .74 for v in color), tuple(min(1, v * 1.1) for v in color))
    m.link(mix(m, ramp(m, mid, .56, .74, 0, .5), c, dark), 'Base Color')
    bump(m, (mid, .3, .012))
    m.dirt(dark, .16, .8)
    return m.m


def line(m, src, mid, wide):
    """1 where a socket is `mid`, gone `wide` away from it: a noise's contour, drawn as a vein."""
    a = m.n('ShaderNodeMath', operation='SUBTRACT')
    m.link(src, a.inputs[0])
    a.inputs[1].default_value = mid
    b = m.n('ShaderNodeMath', operation='ABSOLUTE')
    m.link(a.outputs[0], b.inputs[0])
    return ramp(m, b.outputs[0], 0, wide, 1, 0)


def meat(name, color, fat=(.80, .52, .42), fats=.75, bruise=(.23, .045, .15), vein=(.16, .03, .13), wet=.20, fibre=None, under=.30, coat=.85, spec=.5, veins=.012):
    """Raw tissue: the light goes into it, fat marbles it, veins run under it, and it's wet. fibre: its grain, a stretch on (x, y, z)."""
    m = Mat(name, color, wet, 0., spec=spec, coat=coat)
    m.set('Coat Roughness', .10).set('Subsurface Weight', under).set('Subsurface Radius', (1., .30, .18)).set('Subsurface Scale', .10)
    big, mid, fine = noise(m, .62, 4., .55, .9), noise(m, 1.7, 3., .5, .9), noise(m, 21., 3., .6)
    marble, run = noise(m, .8, 2., .45, 1.1), noise(m, .7, 2., .45, .8)
    c = mix(m, ramp(m, mid, .34, .66, 0, 1), tuple(v * .66 for v in color), tuple(min(1, v * 1.22) for v in color))
    c = mix(m, ramp(m, big, .54, .72, 0, .75), c, bruise)
    grain = None
    if fibre:
        at_ = m.n('ShaderNodeMapping')
        at_.inputs['Scale'].default_value = fibre
        m.link(m.coords(), at_.inputs[0])
        grain = m.n('ShaderNodeTexNoise', Scale=1., Detail=3., Roughness=.6, Distortion=.4)
        m.link(at_.outputs[0], grain.inputs['Vector'])
        grain = grain.outputs[0]
        c = mix(m, ramp(m, grain, .50, .70, 0, .75), c, fat)
        c = mix(m, ramp(m, grain, .30, .44, .8, 0), c, tuple(v * .35 for v in color))
    streak = m.n('ShaderNodeMath', operation='MULTIPLY')  # fat, in soft seams that come and go
    m.link(line(m, marble, .5, .045), streak.inputs[0])
    m.link(ramp(m, noise(m, .5, 2.), .44, .60, 0, 1), streak.inputs[1])
    streak = streak.outputs[0]
    c = mix(m, ramp(m, streak, 0, 1, 0, fats), c, fat)
    blue = line(m, run, .47, veins)
    c = mix(m, ramp(m, blue, 0, 1, 0, .8), c, vein)
    m.link(c, 'Base Color')
    m.link(ramp(m, mid, .3, .7, wet * .6, wet * 1.5), 'Roughness')
    bump(m, (mid, .25, .03), (streak, .35, .012), (blue, .6, .016), (grain or fine, .5 if grain else .16, .012 if grain else .005))
    m.dirt((.075, .008, .022), .22, .85)
    return m.m


SWELLS = [(dice(k, 1, 77) * 2 - 1, dice(k, 2, 77) * 2 - 1, dice(k, 3, 77) * 2 - 1, dice(k, 4, 77) * 6.283) for k in range(11)]


HIDE = dict(name='Hide', color=(.52, .150, .170), fats=.75, bruise=(.36, .060, .13), wet=.27, coat=.42, spec=.4, under=.4)
BACK = dict(name='Back', color=(.36, .095, .125), fat=(.58, .30, .28), fats=.5, bruise=(.22, .050, .125), vein=(.12, .02, .09), wet=.42, coat=.14, spec=.3, under=.35)
LINING = dict(name='Lining', color=(.200, .058, .098), fat=(.27, .11, .145), fats=.3, bruise=(.130, .042, .095), vein=(.33, .115, .175), wet=.55, under=.12, coat=.05, spec=.16, veins=.022)


def tissues():
    """What it's all of: hide on the walls, back on their tops, lining on the floor, what's inside and what shows through."""
    return SimpleNamespace(
        hide=meat(**HIDE), back=meat(**BACK), lining=meat(**LINING), raw=meat('Raw muscle', (.52, .075, .085), fats=.2, fibre=(9., 9., .8), wet=.18), sinew=meat('Sinew', (.74, .46, .40), fats=.5, wet=.2),
        gum=meat('Gum', (.60, .16, .19), fats=.35, wet=.16, under=.35), lip=meat('Inner lip', (.66, .22, .24), fats=.3, wet=.16, under=.35), deep=flesh('Gullet', (.12, .016, .040), .34),
        tooth=bone('Tooth', (.80, .73, .58), (.42, .16, .12), .30), enamel=bone('Enamel', (.70, .63, .50), (.36, .17, .12), .28), rib=bone('Rib', (.70, .58, .46), (.45, .10, .09), .34),
        ember=glow('Belly fire', (1., .36, .10), 5.), gill=pane('Gill light', (1., .46, .12), 8.), sac=glow('Sac', (1., .60, .26), 11.),
        slime=Mat('Slime', (.86, .74, .66), .06, 0., coat=1.).set('Alpha', .55).m,
        blister=Mat('Blister', (.72, .26, .19), .10, 0., coat=1.).set('Subsurface Weight', .5).set('Subsurface Scale', .1).set('Emission Color', (*lin((1., .36, .17)), 1)).set('Emission Strength', .22).m)


# --- how the hide swells ------------------------------------------------------------------------------------------------------------------

def swell(x, y, z, size):
    """Smooth, unrepeating, about -1..1 over space (arrays): lumps about `size` across."""
    t = 0.
    for a, b, c, o in SWELLS:
        k = math.pi / size / math.sqrt(a * a + b * b + c * c)
        t = t + np.cos(k * (a * x + b * y + c * z) + o)
    return t / 3.3


def folds(x, y, z, size, tight=.5, soft=0.):
    """Plump lobes 0..1 with tight creases between them, one field over the walls, their corners and their tops."""
    return np.minimum(1, np.sqrt(swell(x + 5 * swell(y, z, x, size * 1.7), y, z, size) ** 2 + soft ** 2) * 1.5) ** tight


def ridge(t, wide):
    return np.exp(-(t / wide) ** 2)


def round_gills(o, u, z):
    """The hide's swell o where a panel has gills (u from its middle): flatter round them."""
    k = np.clip((34 - np.abs(u)) / 7, 0, 1) * np.clip((17 - np.abs(z - 34)) / 6, 0, 1)
    return o + (-.6 + .25 * o - o) * k


def torn(o, u, z, a, b):
    """Torn open: the hide's edge rolls back from the muscle under it. a, b: which tear."""
    an = np.arctan2(z - 33, u)
    q = 19 * (np.hypot(u / 25, (z - 33) / 17) - 1 - .10 * np.sin(5 * an + a) - .07 * np.sin(8 * an + b))
    return np.where(q < 0, -9, np.where(q < 3, -9 + 12.4 * np.clip(q / 3, 0, 1) ** .5, o + (3.4 - o) * np.clip(1 - (q - 3) / 7, 0, 1)))


def puckered(o, u, z):
    """Drawn together round a mouth."""
    q, an = np.hypot(u, z - 33) - 22, np.arctan2(z - 33, u)
    k = np.clip(1 - q / 13, 0, 1)
    return np.where(q < .5, -18, o * (1 - k) + (1.6 + 2.0 * np.abs(np.sin(an * 11 + .4 * np.sin(q))) ** .6 - 1) * k)


# --- what's in it -------------------------------------------------------------------------------------------------------------------------

def muscle(m, put, x, y):
    """Bundles of it, slanting, under torn hide; sinews still hold it shut."""
    grid(m.raw, put, lambda u, v: -2.2 + 3.4 * abs(math.sin(math.pi * (u + v * .22 + 1.6 * math.sin(v * .09 + x)) / 7.5)) ** .6 - .0032 * (u * u * .5 + v * v), -29, 29, -20, 20, 58, 20)
    for q in range(3):
        u, h = -15 + 14 * q + 6 * dice(x, q, 2), 4 + 3 * dice(y, q, 2)
        string(m.sinew, [put(u + 3 * math.sin(q * 2 + x), 20, 2.4), put(u + 1, 12, h * .7), put(u, 0, h), put(u - 2, -12, h * .7), put(u - 3 * math.sin(q + x), -20, 2.4)], [2.4, .9, .55, .9, 2.4], 7)


def blisters(m, e, mid, x):
    for q in range(15):
        a, f = q * 2.4, 5. * math.sqrt(q)
        g = 6.2 * (1 - f / 26) * (.7 + .6 * dice(x, q, 8))
        blob(m.blister, on_face(e, mid + f * 1.4 * math.cos(a), 35 + f * math.sin(a)), (0, 0, 1.4), (g, g, g * .85), n=14, m=7, low=-.4)


def sac(m, e, s):
    """A lamp: a sac of glowing bile, hung in tendrils."""
    for a in (-1, 0, 1):
        string(m.gum, [e.at(s + a * 3.4, 4, 65), e.at(s + a * 6.6, 8.5 + (a == 0) * 5, 58), e.at(s + a * 6.6, 9 + (a == 0) * 5.6, 50), e.at(s + a * 4.4, 9 + (a == 0) * 4, 42), e.at(s + a * 1.6, 9 + (a == 0) * 1.5, 38)], [3.4, 2.0, 1.25, 1., .4], 8)
    B.lathe(m.gum, e.at(s, 8.5, 63), (0, 0, -1), [(.01, -3), (5.4, 0), (4.4, 3), (4.6, 6), (3.2, 8)], 16)
    B.lathe(m.sac, e.at(s, 8.5, 57), (0, 0, -1), [(3., 0), (4.6, 3), (5.5, 7), (5.2, 11), (3.4, 14.6), (.01, 16)], 16)


def mouth(m, e, s, z, R, x, lips=True, throat=True):
    """A round mouth in the wall: swollen lips, rings of teeth, a glow far down. lips, throat: its lips and first teeth, what's behind them."""
    axis = e.n.to_3d()
    if throat:
        B.lathe(m.gum, e.at(s, 0, z), axis, [(R + 1, .6), (R - 1.4, -.6), (R * .80, -3.6)], 30)
        B.lathe(m.deep, e.at(s, 0, z), axis, [(R * .80, -3.6), (R * .56, -7.4), (R * .34, -11), (R * .20, -13)], 30)
        B.lathe(m.ember, e.at(s, 0, z), axis, [(R * .20, -13), (.01, -13.2)], 16)
    n = 44  # the lip: lumps of it, pinched between one another
    for r, d, fat, many, o in ((R + 1.6, 1.2, 4.6, 13, x), (R * .80, -3.4, 2.3, 11, x + 1), (R * .54, -7.4, 1.7, 9, x + 2)):
        if not (lips if r > R else throat):
            continue
        path = []
        for k in range(n + 1):
            a = 2 * math.pi * k / n
            path.append(e.at(s + (r + .8 * math.sin(3 * a + o)) * math.cos(a), d + .5 * math.sin(2 * a + o), z + (r + .8 * math.sin(3 * a + o)) * math.sin(a)))
        string(m.gum if r > R else m.lip, path, [fat * (.70 + .36 * abs(math.sin(math.pi * k * many / n + o)) ** .6) for k in range(n)] + [fat * (.70 + .36 * abs(math.sin(o)) ** .6)], 9)
    for n, r, d, long, fat, turn in ((11, R - .6, .8, 10.5, 2.7, .25), (9, R * .76, -3.6, 7., 2., .0), (7, R * .50, -7.4, 4.4, 1.4, .3)):
        for k in range(n if (lips if n == 11 else throat) else 0):
            a = 2 * math.pi * (k + turn) / n
            out = e.t.to_3d() * math.cos(a) + UP * math.sin(a)
            p = e.at(s + r * math.cos(a), d, z + r * math.sin(a))
            fang(m.tooth, p, -out + axis * .75, -axis, long * (.78 + .44 * dice(k, x, n)), fat, 8, .42)
    for k in range(3 if lips else 0):  # spit strung across it
        a, b = 1.1 + .5 * k + dice(x, k, 4) * .5, -1.2 - .45 * k - dice(x, k, 5) * .5
        p, q = ((s + (R - 2) * math.cos(v) * (1 if k % 2 else -1), z + (R - 2) * math.sin(v)) for v in (a, b))
        string(m.slime, [e.at(p[0] + (q[0] - p[0]) * t, 3.4 + .8 * math.sin(math.pi * t), p[1] + (q[1] - p[1]) * t) for t in (0, .15, .4, .6, .85, 1)], [1.1, .5, .26, .24, .5, 1.1], 6)


def gill(m, e, s, z, tall, wide):
    """A gill: a slit held open by its lip, lit from inside, as the beast's own are."""
    put, n = on_face(e, s, z), 20
    ring = [(wide * math.cos(2 * math.pi * k / n) + .35 * math.sin(4 * math.pi * k / n + s), tall * math.sin(2 * math.pi * k / n)) for k in range(n)]
    B.put(m.gill, [put(u * .8, v * .9, .1) for u, v in ring] + [put(0, 0, -.8)], [(k, (k + 1) % n, n) for k in range(n)])
    string(m.lip, [put(u, v, .7) for u, v in ring + ring[:1]], [2.0 + .55 * math.sin(k * 1.9 + s) for k in range(n)] + [2.0 + .55 * math.sin(s)], 8)


def gills(m, e, mid, wide=2.5):
    for q in range(5):
        gill(m, e, mid - 25 + q * 12.5, 36 - 2.4 * abs(q - 2), 10.5 - abs(q - 2), wide)


def molar(m, x, y, h, square=4.6, crown=True):
    """A back tooth in its gum, in a crate's place (crown: the tooth itself; square: how square its corners are)."""
    turn = dice(x, y, 9) * .5
    def top(q):
        u, v = abs(q.x), abs(q.y)
        cusp = 5.6 * math.exp(-((u - h * .50) ** 2 + (v - h * .50) ** 2) / 52) - 3.4 * math.exp(-min(u, v) ** 2 / 5.) * (1 if max(u, v) < h * .82 else .5)
        return Vector((q.x, q.y, q.z + cusp * (1 if q.z > 27 else 0)))
    if crown:
        block(m.enamel, x, y, [(h * .84, 0), (h * .90, 7), (h * .99, 15), (h, 21), (h * .97, 25.6), (h * .92, 28.6)] + [(h * f, 29.6 + turn) for f in (.86, .76, .66, .56, .46, .36, .27, .18, .09, .02)], 48, square, top)

    def swollen(q):  # the gum climbs between the roots, in lumps
        a = math.atan2(q.y, q.x)
        k = 1 + .045 * math.sin(7 * a + x) + .03 * math.sin(11 * a + y)
        return Vector((q.x * k, q.y * k, q.z * (1 + .34 * math.sin(a * 4 + math.pi) + .12 * math.sin(9 * a + x)) if q.z > 1 else q.z))
    block(m.gum, x, y, [(h * 1.20, -2.4), (h * 1.17, 1.5), (h * 1.12, 5), (h * 1.05, 8.4), (h * .97, 10.4), (h * .86, 10.6)], 56, min(square, 5.4) - .4, swollen)


def lining(mat, x0, y0, x1, y1, step=3., soft=0.):
    """The floor: a stomach's lining, low soft folds running down the gullet. It repeats every 288, so slabs can lay it."""
    waves = [(i, j, dice(i, j, 55) * 6.283) for i, j in ((1, 3), (2, 3), (1, 4), (3, 2), (1, -3), (2, -4), (3, -3), (0, 4), (2, -2), (3, 4))]
    xs, ys = np.arange(x0, x1 + step, step), np.arange(y0, y1 + step, step)
    x, y = np.meshgrid(xs, ys)
    k = 2 * math.pi / 288
    warp = 7 * np.sin(2 * k * x + 1.4 * np.sin(k * y)) + 4 * np.sin(5 * k * x + 3 * k * y)
    t = sum(np.cos(k * (i * x + j * (y + warp)) + o) for i, j, o in waves) / 3
    h = -5.2 + 4.9 * np.minimum(1, np.sqrt(t * t + soft * soft) * 2.) ** .42 + .25 * np.sin(9 * k * x + 2 * np.sin(6 * k * y)) * np.sin(8 * k * y)
    h = np.minimum(h, -.25)
    n = len(xs)
    vs = np.stack(((x - MID[0]) * U, (MID[1] - y) * U, h * U), -1).reshape(-1, 3).tolist()
    B.put(mat, vs, [(j * n + i, (j + 1) * n + i, (j + 1) * n + i + 1, j * n + i + 1) for j in range(len(ys) - 1) for i in range(n - 1)])



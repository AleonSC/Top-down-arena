"""What the Colossus's basalt look is made of: columns of black rock of any outline, magma, amber crystals. Used by the mockup's looks
(colossus_looks.py) and by its kit in the game (../ArenaKit/basalt.py)."""
import math
from kit import Mat, lin
from materials import bump, mix, noise, ramp
from mathutils.kdtree import KDTree
from solids import B, dice

AMBER, MAGMA = (1., .66, .22), (1., .40, .12)


# --- shapes -----------------------------------------------------------------------------------------------------------------------------

def clip(poly, m, n):
    """What of a convex shape lies behind the line through m that faces n."""
    out = []
    for p, q in zip(poly, poly[1:] + poly[:1]):
        a, b = (p[0] - m[0]) * n[0] + (p[1] - m[1]) * n[1], (q[0] - m[0]) * n[0] + (q[1] - m[1]) * n[1]
        if a <= 0:
            out.append(p)
        if a * b < 0:
            t = a / (a - b)
            out.append((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t))
    return out


def shares(seeds, start, want=None, near=14):
    """A surface split among its seeds, each place to the nearest one: [(which seed, its outline)], cut out of start(seed); only the first `want`."""
    tree = KDTree(len(seeds))
    for i, (x, y) in enumerate(seeds):
        tree.insert((x, y, 0), i)
    tree.balance()
    for i, (x, y) in enumerate(seeds[:want]):
        p = start((x, y))
        for co, j, _ in tree.find_n((x, y, 0), near + 1):
            if j != i and len(p) > 2:
                p = clip(p, ((co[0] + x) / 2, (co[1] + y) / 2), (co[0] - x, co[1] - y))
        if len(p) > 2:
            yield i, p


def stone(mat, put, poly, rings):
    """A block of any convex outline, counter-clockwise: rings [(how far in from its edge, height)], the last one its face."""
    n = len(poly)
    cu, cv = sum(p[0] for p in poly) / n, sum(p[1] for p in poly) / n
    r = min(abs((q[0] - p[0]) * (p[1] - cv) - (p[0] - cu) * (q[1] - p[1])) / max(1e-6, math.hypot(q[0] - p[0], q[1] - p[1])) for p, q in zip(poly, poly[1:] + poly[:1]) if math.dist(p, q) > .02)
    vs = []
    for d, h in rings:
        f = max(.15, 1 - d / max(r, .1))
        vs += [put(cu + (u - cu) * f, cv + (v - cv) * f, h) for u, v in poly]
    m = len(rings)
    B.put(mat, vs, [(k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i) for k in range(m - 1) for i in range(n)] + [tuple(range((m - 1) * n, m * n))])


def trimmed(poly, size):
    """An outline with its corners cut off."""
    out = []
    for a, b, c in zip(poly[-1:] + poly[:-1], poly, poly[1:] + poly[:1]):
        for q in (a, c):
            l = math.dist(b, q)
            f = min(size, l * .32) / max(l, 1e-6)
            out.append((b[0] + (q[0] - b[0]) * f, b[1] + (q[1] - b[1]) * f))
    return out


def crystals(m, put, n, size, seed, lean=.5):
    """A cluster of amber crystals growing out of `put` along h."""
    for k in range(n):
        a, r = 2.4 * k + seed, (0 if k == 0 else .35 + .5 * dice(seed, k, 71)) * size
        long, fat = size * (2.3 if k == 0 else .9 + 1.1 * dice(seed, k, 72)), size * (.40 if k == 0 else .26 + .12 * dice(seed, k, 73))
        o = put(r * math.cos(a), r * math.sin(a), -1)
        tip = put(r * math.cos(a) * (1 + lean * 1.6), r * math.sin(a) * (1 + lean * 1.6), long) - o
        B.lathe(m.crystal[k % 2], o, tip, [(fat * .8, 0), (fat, long * .66), (fat * .97, long * .74), (fat * .12, long), (.01, long)], 6)


# --- materials --------------------------------------------------------------------------------------------------------------------------

def magma(name, hot, cold, power, crust=.5, size=1.3):
    """Molten rock, a black crust over more or less of it."""
    m = Mat(name, (.03, .02, .02), .8, 0., spec=.2)
    f, g = noise(m, size, 5., .62, .9), noise(m, size * 3.1, 4., .6)
    heat = m.n('ShaderNodeMath', operation='MULTIPLY_ADD')
    m.link(f, heat.inputs[0])
    m.link(g, heat.inputs[2])
    heat.inputs[1].default_value = 1.6
    k = ramp(m, heat.outputs[0], .95 + crust * .5, 1.35 + crust * .5, 0, 1)
    m.link(mix(m, k, cold, hot), 'Emission Color')
    m.link(ramp(m, heat.outputs[0], .80 + crust * .5, 1.45 + crust * .5, 0, power), 'Emission Strength')
    return m.m


def black_rock(name, color, rough=.55):
    """Basalt: near black, a dull shine where it's worn."""
    m = Mat(name, color, rough, 0., spec=.5)
    big, fine = noise(m, 1.1, 5., .6), noise(m, 9., 6., .7)
    m.link(mix(m, ramp(m, big, .3, .7, 0, 1), tuple(v * .66 for v in color), tuple(min(1, v * 1.3) for v in color)), 'Base Color')
    m.link(ramp(m, fine, .3, .72, rough - .18, rough + .22), 'Roughness')
    bump(m, (big, .2, .03), (fine, .22, .008))
    return m.m


def basalts():
    """Four tones of it, for a wall's columns."""
    return [black_rock('Basalt %d' % k, c) for k, c in enumerate(((.150, .150, .172), (.178, .176, .198), (.124, .125, .146), (.165, .155, .170)))]


def worn():
    """The floor's: darker, walked smooth."""
    return [black_rock('Worn basalt %d' % k, c, .46) for k, c in enumerate(((.094, .096, .114), (.108, .110, .128), (.083, .085, .102), (.101, .099, .114)))]


def amber(light=1., pale=1.):
    """The crystals' two, lit from inside; pale: less of it, a deeper orange."""
    return [Mat('Amber %d' % k, (c[0], c[1] * pale, c[2] * pale), .10, 0., spec=.8, coat=1.).set('Emission Color', (*lin((c[0], c[1] * pale, c[2] * pale)), 1)).set('Emission Strength', f * light).m for k, (c, f) in enumerate((((1., .76, .26), .55), ((1., .62, .15), .42)))]

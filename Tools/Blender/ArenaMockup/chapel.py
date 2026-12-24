"""What the Twin Reapers' looks are made of: their signs (Dusk's crescent, Dawn's sun), dressed stone, stained glass, niches of candles, banners,
the brass on the floor and reliquary chests. Used by the mockup's looks (reaper_looks.py) and by their kit in the game (../ArenaKit/cathedral.py).
A piece that takes a side is given a place's x: west of 800 is Dusk's."""
import math
from types import SimpleNamespace
from kit import Mat, glow
from materials import bump, concrete, mix, noise, painted, ramp
from solids import B, W, dice
from wax import around, on_face, on_top

ROSE, BLUE, FLAME = (1., .30, .50), (.34, .48, 1.), (1., .70, .30)


def dusk(x):
    return x < 800


# --- shapes -----------------------------------------------------------------------------------------------------------------------------

def cut(mat, put, pts, h0, h1):
    """A flat shape (u, v), counter-clockwise, standing from h0 to h1."""
    n = len(pts)
    B.put(mat, [put(u, v, h1) for u, v in pts] + [put(u, v, h0) for u, v in pts], [tuple(range(n))] + [(k, k + n, (k + 1) % n + n, (k + 1) % n) for k in range(n)])


def crescent(mat, put, r, h0, h1, u=0., v=0., turn=0.):
    a0, c = math.radians(55), .42
    r2, a1 = math.hypot(math.cos(a0) - c, math.sin(a0)), math.atan2(math.sin(a0), math.cos(a0) - c)
    pts = [(math.cos(a), math.sin(a)) for a in (a0 + (2 * math.pi - 2 * a0) * k / 20 for k in range(21))]
    pts += [(c + r2 * math.cos(a), r2 * math.sin(a)) for a in (-a1 - (2 * math.pi - 2 * a1) * k / 16 for k in range(1, 16))]
    co, si = math.cos(math.radians(turn)), math.sin(math.radians(turn))
    cut(mat, put, [(u + r * (x * co - y * si), v + r * (x * si + y * co)) for x, y in pts], h0, h1)


def sunburst(mat, put, r, h0, h1, u=0., v=0.):
    at_ = lambda f, a: (u + r * f * math.cos(a), v + r * f * math.sin(a))
    cut(mat, put, [at_(.46, 2 * math.pi * k / 20) for k in range(20)], h0, h1)
    for k in range(12):
        a = 2 * math.pi * k / 12
        cut(mat, put, [at_(.56, a - .16), at_(1. if k % 2 == 0 else .80, a), at_(.56, a + .16)], h0, h1)


def ringed(mat, put, r0, r1, h, n=64):
    vs = [put(r * math.cos(2 * math.pi * k / n), r * math.sin(2 * math.pi * k / n), h) for r in (r0, r1) for k in range(n)]
    B.put(mat, vs, [(k, n + k, n + (k + 1) % n, (k + 1) % n) for k in range(n)])


def sign(mat, put, x, r, h0, h1, u=0., v=0.):
    """The sign of the side a place is on: Dusk's crescent or Dawn's sun."""
    crescent(mat, put, r, h0, h1, u, v) if dusk(x) else sunburst(mat, put, r, h0, h1, u, v)


def candles(wax_, flame, x, y, z, n, seed, spread=7.):
    for k in range(n):
        a, r = dice(seed, k, 5) * 6.28, spread * (dice(seed, k, 6) if n > 1 else 0)
        h, f = 5 + 9 * dice(seed, k, 7), 1.5 + .8 * dice(seed, k, 8)
        p = W(x + r * math.cos(a), y + r * math.sin(a), z)
        B.lathe(wax_, p, (0, 0, 1), [(f * 1.7, 0), (f * 1.35, .5), (f, 1.4), (f * .96, h - .6), (f * .8, h), (f * .5, h - .5), (.01, h - .6)], 12)
        B.lathe(flame, p, (0, 0, 1), [(.01, h + .1), (.62, h + 1.), (.70, h + 1.7), (.4, h + 3.1), (.01, h + 4.6)], 8)


def slab(mat, e, s0, s1, z0, z1, deep=4.4):
    """Flat stone on a face. At the face's ends it stops a hair short, or it would share a plane with the next face's."""
    B.on(mat, e, max(s0, .15), min(s1, e.len - .15), -deep, 0, z0, z1)


def lancet_line(w, sill, spring, n=8):
    """A pointed arch (u, v), counter-clockwise from its bottom left."""
    right = [(-w / 2 + w * math.cos(a), spring + w * math.sin(a)) for a in (math.pi / 3 * k / n for k in range(n + 1))]
    return [(-w / 2, sill), (w / 2, sill)] + right + [(-u, v) for u, v in right[-2::-1]]


def clipped(poly, by):
    """The part of a convex shape inside another."""
    for a, b in zip(by, by[1:] + by[:1]):
        side = lambda p: (b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0])
        out = []
        for p, q in zip(poly, poly[1:] + poly[:1]):
            sp, sq = side(p), side(q)
            if sp >= 0:
                out.append(p)
            if sp * sq < 0:
                t = sp / (sp - sq)
                out.append((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t))
        poly = out
        if len(poly) < 3:
            return []
    return poly


def pierced(mat, e, s0, s1, z0, z1, holes, deep=4.4):
    """A slab of wall with pointed openings: holes [(middle, width, sill, spring)]."""
    u = s0
    for c, w, sill, spring in sorted(holes):
        slab(mat, e, u, c - w / 2, z0, z1, deep)
        slab(mat, e, c - w / 2, c + w / 2, z0, sill, deep)
        top = lancet_line(w, sill, spring)[2:][::-1]
        for (a, za), (b, zb) in zip(top, top[1:]):
            B.put(mat, [e.at(c + a, 0, za), e.at(c + b, 0, zb), e.at(c + b, 0, z1), e.at(c + a, 0, z1)], [(0, 1, 2, 3)])
            B.put(mat, [e.at(c + a, -deep, za), e.at(c + b, -deep, zb), e.at(c + b, 0, zb), e.at(c + a, 0, za)], [(0, 1, 2, 3)])
        u = c + w / 2
    slab(mat, e, u, s1, z0, z1, deep)


# --- materials --------------------------------------------------------------------------------------------------------------------------

def timber(name, color, way='z', dark=.5, rough=.8):
    """Old boards, the grain running along `way`."""
    m = Mat(name, color, rough, 0., spec=.25)
    p = m.n('ShaderNodeMapping')
    p.inputs['Scale'].default_value = tuple(1.4 if a == way else 13. for a in 'xyz')
    m.link(m.coords(), p.inputs[0])
    f = m.n('ShaderNodeTexNoise', Scale=1.5, Detail=8., Roughness=.72, Distortion=.9)
    m.link(p.outputs[0], f.inputs['Vector'])
    c = mix(m, ramp(m, f.outputs[0], .3, .7, 0, 1), tuple(v * dark for v in color), color)
    m.link(mix(m, ramp(m, noise(m, .7, 4.), .35, .7, 0, .6), c, tuple(v * .72 for v in color)), 'Base Color')
    bump(m, (f.outputs[0], .35, .012))
    return m.m


def cloth(name, color):
    m = Mat(name, color, .92, 0., spec=.15)
    m.link(mix(m, ramp(m, noise(m, 1.6, 5.), .3, .7, 0, 1), tuple(v * .62 for v in color), color), 'Base Color')
    return m.m


def pane(name, color, power):
    """Old glass with a light behind it: uneven, a little seedy."""
    m = Mat(name, color, .22, 0., spec=.6)
    f = noise(m, 3.2, 4., .6)
    m.link(mix(m, ramp(m, f, .3, .7, 0, 1), tuple(v * .72 for v in color), color), 'Emission Color')
    m.link(ramp(m, f, .25, .75, power * .55, power * 1.25), 'Emission Strength')
    return m.m


def chapel():
    """What the chapel is built of."""
    m = SimpleNamespace()
    m.stones = [concrete('Chapel stone %d' % k, c, stain=.45, rough=.8) for k, c in enumerate(((.325, .300, .350), (.365, .338, .385), (.290, .268, .318)))]
    m.pale, m.dark = concrete('Chapel moulding', (.47, .435, .475), stain=.4, rough=.7), concrete('Chapel plinth', (.185, .172, .215), stain=.4, rough=.7)
    m.lid = [concrete('Chapel top %d' % k, c, stain=.5, rough=.85) for k, c in enumerate(((.215, .200, .245), (.245, .228, .275)))]
    m.lead, m.iron = Mat('Lead', (.045, .042, .052), .55, .4).m, painted('Black iron', (.075, .070, .085), .42, .7, .08, (.25, .22, .24))
    m.gold, m.brass = painted('Gilt', (.74, .53, .22), .34, .7, .05), painted('Worn brass', (.36, .29, .19), .45, .6, .12, (.18, .16, .16))
    m.tallow, m.flame = Mat('Tallow', (.80, .72, .58), .45).m, glow('Candle flame', FLAME, 22.)
    m.glass = {True: [pane('Dusk pane %d' % k, c, p) for k, (c, p) in enumerate((((.90, .10, .26), 1.5), ((.66, .04, .22), 1.3), ((1., .27, .36), 1.8), ((.46, .05, .36), 1.3), ((1., .50, .22), 1.7)))],
               False: [pane('Dawn pane %d' % k, c, p) for k, (c, p) in enumerate((((.10, .22, .92), 1.7), ((.05, .11, .68), 1.5), ((.24, .46, 1.), 1.8), ((.22, .10, .66), 1.4), ((.42, .72, 1.), 1.7)))]}
    m.bright = pane('Sign pane', (1., .70, .30), 1.9)
    m.drape = {True: cloth('Dusk banner', (.40, .055, .15)), False: cloth('Dawn banner', (.075, .115, .42))}
    m.ledgers = [concrete('Ledger %d' % k, c, .10, .4, .62) for k, c in enumerate(((.150, .142, .178), (.176, .166, .205), (.128, .122, .156)))]
    m.joint = Mat('Joint', (.050, .046, .060), .9).m
    m.oak, m.plank = timber('Black oak', (.235, .165, .150), 'x'), timber('Black oak, upright', (.255, .180, .160), 'z')
    return m


# --- the walls --------------------------------------------------------------------------------------------------------------------------------

def courses(m, e, s, l, x, y):
    """Dressed stone in four rows."""
    for k in range(4):
        z0, z1 = 8.2 + k * 12.7, 8.2 + (k + 1) * 12.7
        n = max(1, round(l / 24))
        ends = [s] + [s + (i + (.5 if k % 2 else 0)) * l / n for i in range(1 - k % 2, n)] + [s + l]
        for a, b in zip(ends, ends[1:]):
            c = dice(a + x, k + y, 11)
            B.on(m.stones[int(c * 3)], e, a + .2, b - .2, -4.4, -.3 + .5 * dice(b + x, k + y, 12), z0 + .2, z1 - .2, .55)


def window(m, e, c, x, y, q):
    """The glass of a lancet round c, its side's sign in the head: diamond panes in lead, the q'th of its pair."""
    side = dusk(x)
    line = lancet_line(20, 15, 36.5)
    put = on_face(e, c)
    B.put(m.lead, [put(u, v, -3.9) for u, v in line], [tuple(range(len(line)))])
    for j in range(-1, 9):
        for i in range(-3, 4):
            cu, cv = (i + .5 * (j % 2)) * 7.2, 15 + j * 5.
            p = clipped([(cu - 3.6, cv), (cu, cv - 5.), (cu + 3.6, cv), (cu, cv + 5.)], line)
            if len(p) < 3 or math.hypot(cu, cv - 38) < 5.4:
                continue
            mu, mv = sum(v[0] for v in p) / len(p), sum(v[1] for v in p) / len(p)
            p = [(mu + (u - mu) * .87, mv + (v - mv) * .87) for u, v in p]
            a = dice(x + i * 3, y + j * 5, 31 + q)
            cut(m.glass[side][0 if a < .34 else 1 if a < .58 else 2 if a < .76 else 3 if a < .92 else 4], put, p, -3.9, -3.3)
    ringed(m.lead, on_face(e, c, 39), 6.2, 7.4, -3.0, 28)
    ringed(m.glass[side][1], on_face(e, c, 39), 0.01, 6.2, -3.4, 28)
    sign(m.bright, on_face(e, c, 39), x, 4.9, -3.4, -2.8)


def surround(m, e, c):
    """A lancet's moulding and sill."""
    put, line = on_face(e, c), lancet_line(20, 15, 36.5)
    B.tube(m.pale, [put(u, v, .5) for u, v in line[1:] + line[:1]], 1.25, 8)
    B.on(m.pale, e, c - 12.6, c + 12.6, -1, 3.2, 12.4, 15, .6)


def niche(m, e, s, l, stone):
    """An arched recess with a shelf, for candles."""
    mid = s + l / 2
    pierced(stone, e, s, s + l, 8, 59, [(mid, 26, 16, 33)], 4.4)
    line = lancet_line(26, 16, 33)
    put = on_face(e, mid)
    B.put(m.dark, [put(u, v, -4.3) for u, v in line], [tuple(range(len(line)))])
    B.tube(m.pale, [put(u, v, .5) for u, v in line[1:] + line[:1]], 1.4, 8)
    B.on(m.pale, e, mid - 16, mid + 16, -4, 5.4, 13, 16, .7)


def votives(m, e, mid, x, y):
    """The niche's candles, its side's sign over them."""
    sign(m.gold, on_face(e, mid, 41), x, 6.4, -4.2, -3.2)
    for q in range(6):
        a, b = e.world(mid - 11 + q * 4.4, 1.4 + 1.6 * dice(x, q, 2))
        candles(m.tallow, m.flame, a, b, 16, 1, int(x * 3 + y + q))


def banner(m, e, mid, x):
    """A banner in the side's colour."""
    n, put = 12, on_face(e, mid)
    wave = lambda u, v: 2.2 + .7 * math.sin(u * .42 + x) * (1 - (v - 12) / 60)
    vs = [put(-11 + 22 * i / n, 58 - 41 * j / 10 - (5 * (1 - abs(i / n * 2 - 1)) if j == 10 else 0) * -1, wave(-11 + 22 * i / n, 58 - 41 * j / 10)) for j in range(11) for i in range(n + 1)]
    B.put(m.drape[dusk(x)], vs, [(j * (n + 1) + i, (j + 1) * (n + 1) + i, (j + 1) * (n + 1) + i + 1, j * (n + 1) + i + 1) for j in range(10) for i in range(n)])
    for u in (-9.6, 9.6):
        B.on(m.gold, e, mid + u - .5, mid + u + .5, 2.6, 3.3, 18, 58)
    B.tube(m.gold, [e.at(mid - 13, 3, 58.4), e.at(mid + 13, 3, 58.4)], .9, 8)
    sign(m.gold, on_face(e, mid, 38), x, 6.6, 2.4, 3.5)


def column(m, e, s):
    """A half column."""
    B.lathe(m.pale, e.at(s, 0, 0), (0, 0, 1), [(4.2, 8), (4.2, 10), (3.2, 11), (2.4, 12.4), (2.3, 50), (2.9, 51), (2.5, 52), (3.4, 55), (4.6, 57.6), (4.6, 59)], 14, e.n.to_3d())


def dish(m, e, s, seed):
    """One candle of a bracket, in its iron dish."""
    B.lathe(m.iron, e.at(s, 8, 39), (0, 0, 1), [(.6, -.6), (2.7, .8), (2.8, 1.3), (.01, 1.3)], 12)
    a, b = e.world(s, 8)
    candles(m.tallow, m.flame, a, b, 40.2, 1, int(a * 7 + b) if seed is None else seed)


# --- the rim, the floor, the crates --------------------------------------------------------------------------------------------------------

def spike(m, c):
    """One upright of the rim's iron cresting."""
    B.lathe(m.iron, W(c.x, c.y, 72), (0, 0, 1), [(.7, 0), (.6, 9), (1.5, 10.4), (.7, 12), (.01, 16.)], 6)


def ledger(m, worn, x, y, w, r, plain):
    """A slab of slate at x, y, whole or in two, now and then with a carved border: `r` says how it's cut. How many parts it's in."""
    parts = [(0, 0, w, 72)] if r < .42 or plain else [(0, 0, w / 2, 72), (w / 2, 0, w, 72)] if r < .72 and w == 72 else [(0, 0, w, 36), (0, 36, w, 72)]
    for k, (a, b, c, d) in enumerate(parts):
        B.box(m.ledgers[int(dice(x + k, y, 3) * 3)], x + a + .5, y + b + .5, -4, x + c - .5, y + d - .5, 0, .7)
        if min(c - a, d - b) > 30 and dice(x + k, y, 4) < .5 and not plain:
            for u0, v0, u1, v1 in ((5, 5, c - a - 5, 6), (5, d - b - 6, c - a - 5, d - b - 5), (5, 5, 6, d - b - 5), (c - a - 6, 5, c - a - 5, d - b - 5)):
                B.box(worn, x + a + u0, y + b + v0, 0, x + a + u1, y + b + v1, .06)
    return len(parts)


def roundel(brass, mid):
    """The moon and the sun in brass, a ring of rays round them."""
    for r0, r1 in ((104, 107), (97, 98.2), (62, 63.4)):
        ringed(brass, mid, r0, r1, .09, 96)
    for k in range(24):
        a = 2 * math.pi * k / 24
        cut(brass, mid, [(r * math.cos(a + o), r * math.sin(a + o)) for r, o in ((66, 0), (80, -.045), (94, 0), (80, .045))], 0, .09)
    crescent(brass, mid, 40, 0, .09, -6)
    sunburst(brass, mid, 22, 0, .10, 15)


def chest(m, x, y, h, z=33, side=None):
    """A reliquary chest, its side's sign on the lid and in an arch on each side (`side`: a place's x, if not its own)."""
    where = x if side is None else side
    pts, sides = around(x, y, h)
    B.box(m.plank, x - h + 1.6, y - h + 1.6, .5, x + h - 1.6, y + h - 1.6, z - 4, .4)
    for e in sides:
        for s in (0, 2 * h - 3.6):
            B.on(m.iron, e, s, s + 3.6, -2, 0, 0, z - 3, .5)
        for z0, z1 in ((0, 3.6), (z - 7.4, z - 4)):
            B.on(m.iron, e, 0, 2 * h, -2, .2, z0, z1, .5)
        put = on_face(e, h)
        line = lancet_line(13, 5.4, 13)
        B.put(m.lead, [put(u, v, -1.3) for u, v in line], [tuple(range(len(line)))])
        B.tube(m.gold, [put(u, v, -1.) for u, v in line + line[:1]], .6, 6)
        sign(m.gold, on_face(e, h, 14.4), where, 4.6, -1.3, -.6)
    B.box(m.oak, x - h, y - h, z - 4, x + h, y + h, z, 1.4)
    for u in (-h * .62, h * .62):
        B.box(m.iron, x + u - 1.8, y - h - .3, z - 4.2, x + u + 1.8, y + h + .3, z + .5, .4)
    sign(m.gold, on_top(x, y, z), where, 7.4, 0, .7)
    return sides

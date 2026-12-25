"""The arena mockup's looks for the Eclipse: observatory (night-blue enamel and brass, orreries and star charts), temple (the Penumbral Court's: the
sun's half in limestone and gold, the moon's in basalt and silver) and totality (the dead moon itself, the sun's fire behind every wall). In all three
the moon stands over the sun as far as the place is from the arena's middle: clear at the ends, total at the hub, as in a string of photographs of
one eclipse. All of them pieces a rule can lay: panels 72 along a wall, tops 36 a side, slabs of 72 on the floor."""
from types import SimpleNamespace
from stage import *
from chapel import cut, pane, ringed, slab
from looks import LAMPS, SEAMS, cell, key, lamped, tops
from reaper_looks import SHORT, cracked, lit, pads
from solids import Build
from wax import around, blob, moulding, on_face, on_top, string

SUN, PALE, EMBER = (1., .76, .36), (.62, .74, 1.), (1., .42, .10)
ROCKS = Build()  # broken rock, kept apart: every facet of it keeps its edge
FLOOR = TILES + [(782, y) for y in range(18, 882, 72)]


# --- the sign: a sun, and the moon as far over it as the place is from the middle ----------------------------------------------------------

def off(x, most=1.35):
    """How far the moon's middle stands from the sun's, in the sun's radii: before totality on one side of it, after on the other."""
    return max(-most, min(most, (800 - x) / 900 * 1.5))


def along(e):
    """A face's own left and right as the arena's: the moon crosses the same way on both sides of a wall."""
    return -1 if e.t.x < -.5 or e.t.y < -.5 else 1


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


def orbit(mat, r, wide, h=.07, n=220):
    """A circle let into the floor round the middle, only where there's a floor."""
    for k in range(n):
        a, b = 2 * math.pi * k / n, 2 * math.pi * (k + 1) / n
        if all(-80 < 800 + r * math.cos(t) < 1680 and 20 < 450 + r * math.sin(t) < 880 for t in (a, b)):
            B.put(mat, [at(800 + q * math.cos(t), 450 - q * math.sin(t), h) for q, t in ((r, a), (r + wide, a), (r + wide, b), (r, b))], [(0, 1, 2, 3)])


def moon_map(mat, put, r):
    """The moon in outline on the floor (not filled in black: that's a pit in this game)."""
    for a, f, q in ((2.2, .42, .20), (.5, .58, .15), (4.1, .38, .26), (5.4, .66, .13), (3.2, .74, .11), (1.3, .16, .10), (1.4, .72, .12), (5.9, .30, .08)):
        c, d = r * f * math.cos(a), r * f * math.sin(a)
        ringed(mat, lambda u, v, h: put(u + c, v + d, h), r * q - 1.1, r * q, .09, 28)
        ringed(mat, lambda u, v, h: put(u + c, v + d, h), 0.01, r * q * .16, .09, 10)


def star(mat, put, u, v, r, h0, h1, turn=0., points=4):
    cut(mat, put, [(u + r * f * math.cos(a), v + r * f * math.sin(a)) for f, a in ((1. if k % 2 == 0 else .26, turn + math.pi * k / points) for k in range(2 * points))], h0, h1)


def burn(power):
    """The Eclipse's own light on the arena, where it stands in the fight."""
    for b in D['bodies']:
        if b['what'] == 'Eclipse':
            lit(at(*b['pos'], 66), (1., .72, .40), power, .6)


def rim_spots(every):
    """Places along the arena's rim, `every` apart from the middle of each side: (place, along, out of the arena, which)."""
    for p, q, d, n, rim in tops():
        if not rim:
            continue
        mid, half = (p + q) / 2, (q - p).length / 2
        out = n if n.dot(mid - Vector((800, 450))) > 0 else -n
        k = int(half // every)
        for i in range(-k, k + 1):
            yield mid + d * i * every, d, out, i


# --- observatory: brass and night-blue enamel ----------------------------------------------------------------------------------------------

def constellation(m, put, x, y, w, h):
    """A star chart: studs of brass joined by a hair of it, a meridian or two behind them."""
    for c, r in ((-40, 52), (44, 58)):
        arc = [(c + r * math.cos(a), r * math.sin(a)) for a in (math.radians(v) for v in range(-60, 241, 5))]
        arc = [p for p in arc if abs(p[0]) < w and abs(p[1]) < h]
        for a, b in zip(arc, arc[1:]):
            if math.hypot(a[0] - b[0], a[1] - b[1]) < 9:
                B.tube(m.dull, [put(*a, .1), put(*b, .1)], .28, 4, False)
    n = 5 + int(dice(x, y, 41) * 3)
    pts = [(-w * .86 + 1.72 * w * (k + .3 + .4 * dice(x, k, 42)) / n, (dice(x + k, y, 43) - .5) * 1.6 * h) for k in range(n)]
    for a, b in zip(pts, pts[1:]):
        B.tube(m.brass, [put(*a, .3), put(*b, .3)], .34, 4, False)
    a, b = pts[n // 2], (pts[n // 2][0] + 6, -h * .8 if pts[n // 2][1] > 0 else h * .8)
    B.tube(m.brass, [put(*a, .3), put(*b, .3)], .34, 4, False)
    for k, (u, v) in enumerate(pts + [b]):
        star(m.star if k % 3 == 0 else m.brass, put, u, v, 4.6 if k % 3 == 0 else 2.9, 0, .8, math.pi / 4 * (k % 2))
    for k in range(16):
        u, v = (dice(x, k, 44) - .5) * 2 * w, (dice(y, k, 45) - .5) * 2 * h
        star(m.brass, put, u, v, .9 + .7 * dice(x, k, 46), 0, .35)


def astrolabe(m, put, x):
    """Rings within rings, a rule across them."""
    for r0, r1, h in ((20.5, 23, 1.6), (14.4, 15.6, 1.2), (7.6, 9, 1.4)):
        ringed(m.brass, put, r0, r1, h, 48)
        for f in (r0, r1):
            B.tube(m.brass, [put(f * math.cos(a), f * math.sin(a), h) for a in (2 * math.pi * k / 40 for k in range(41))], .45, 5, False)
    for k in range(36):
        a, l = 2 * math.pi * k / 36, 4.2 if k % 3 == 0 else 2.2
        B.tube(m.dull, [put(20 * math.cos(a), 20 * math.sin(a), .8), put((20 - l) * math.cos(a), (20 - l) * math.sin(a), .8)], .3, 4, False)
    e = 5.5 * math.cos(x)
    ringed(m.brass, lambda u, v, h: put(u + e, v + 3, h), 10.4, 11.4, 2., 36)  # (the ecliptic, off its middle)
    t = 6.28 * dice(x, 3, 47)
    c, s = math.cos(t), math.sin(t)
    cut(m.ivory, put, [(22 * c, 22 * s), (-1.7 * s, 1.7 * c), (-22 * c, -22 * s), (1.7 * s, -1.7 * c)], 2.2, 2.9)
    B.lathe(m.brass, put(0, 0, 2.6), put(0, 0, 1) - put(0, 0, 0), [(2.6, 0), (2.4, 1), (1, 1.8), (.01, 1.9)], 12)


def phases(m, put, w=29):
    """Five little moons, new to full and back."""
    B.tube(m.brass, [put(-w, 0, .6), put(w, 0, .6)], .5, 5)
    for k, f in enumerate((-.45, -.95, 0, .95, .45)):
        c = (k - 2) * w / 2.35
        o, r = (lambda u, v, h, c=c: put(u + c, v, h)), 5.6 if k != 2 else 7.4
        B.lathe(m.brass, o(0, 0, 0), o(0, 0, 1) - o(0, 0, 0), [(r + 1.2, 0), (r + 1.2, 1.4), (r, 1.8), (r, 1.)], 24)
        B.put(m.night, [o(r * math.cos(2 * math.pi * i / 24), r * math.sin(2 * math.pi * i / 24), 1.) for i in range(24)], [tuple(range(24))])
        if k == 2:
            B.put(m.pearl, [o(r * math.cos(2 * math.pi * i / 24), r * math.sin(2 * math.pi * i / 24), 1.2) for i in range(24)], [tuple(range(24))])
        else:
            crescent_sun(m.pearl, o, r * .97, f, 1., 1.3, 14)


def armillary(m, p, r, seed, foot=8.):
    """A globe of hoops on its foot."""
    up = Vector((0, 0, 1))
    B.lathe(m.brass, p, up, [(5.6, 0), (5.2, 1.4), (2., 3.), (1.3, foot - 1), (2.2, foot), (.01, foot + .4)], 12)
    c = p + up * (foot + r) * U
    for k, (tilt, turn, f, w) in enumerate(((90, 0, 1., .9), (90, 90, .97, .7), (0, 0, 1.02, .9), (23, 40 + 80 * dice(seed, 1), .90, 1.1), (-40, 200 * dice(seed, 2), .80, .6))):
        M = Matrix.Rotation(math.radians(turn), 3, 'Z') @ Matrix.Rotation(math.radians(tilt), 3, 'X')
        B.tube(m.brass if k != 3 else m.ivory, [c + M @ Vector((math.cos(a), math.sin(a), 0)) * r * f * U for a in (2 * math.pi * i / 36 for i in range(37))], w * r / 13, 6, False)
    B.lathe(m.sun, c, up, [(r * .24 * math.sin(math.pi * k / 8) + .001, -r * .24 * math.cos(math.pi * k / 8)) for k in range(9)], 14)
    axis = Vector((.4, 0, .92))
    B.tube(m.brass, [c - axis * r * 1.12 * U, c + axis * r * 1.12 * U], .4 * r / 13, 5)


def telescope(m, p, out, long=34.):
    """A brass telescope on its post, looking out and up."""
    up = Vector((0, 0, 1))
    B.lathe(m.brass, p, up, [(5, 0), (4.6, 1.6), (1.8, 3.4), (1.5, 10), (2.6, 11.4), (.01, 12)], 12)
    way = (Vector((out.x, -out.y, 0)) + up * .75).normalized()
    c = p + up * 14 * U - way * long * .42 * U
    B.lathe(m.enamel[1], c, way, [(2.5, 8), (2.7, 20), (3.4, 20.2), (3.6, long)], 16)
    B.lathe(m.brass, c, way, [(.01, -.6), (1.6, -.6), (1.5, 1.4), (1.9, 1.6), (1.9, 7.6), (2.9, 8), (2.9, 9.6), (2.5, 9.8)], 16)
    for a in (19.2, long - 2.4):
        B.lathe(m.brass, c, way, [(3., a), (4.1, a + .2), (4.1, a + 2.2), (3., a + 2.4)], 16)
    B.lathe(m.lens, c, way, [(3.4, long - .3), (1.8, long + .3), (.01, long + .5)], 16)


def observatory():
    m = SimpleNamespace()
    m.enamel = [painted('Night enamel %d' % k, c, .30, .25, .05, (.30, .32, .42)) for k, c in enumerate(((.115, .150, .330), (.140, .185, .390), (.095, .125, .285)))]
    m.brass, m.dull = painted('Brass', (.80, .58, .27), .30, .72, .05, (.45, .32, .18)), painted('Dull brass', (.44, .36, .22), .45, .6, .10, (.20, .18, .18))
    m.copper = [painted('Old copper %d' % k, c, .62, .25, .14, (.36, .24, .17)) for k, c in enumerate(((.215, .345, .345), (.245, .385, .375), (.190, .305, .315)))]
    m.stone, m.night = concrete('Plinth', (.165, .170, .220), stain=.4, rough=.6), Mat('Night', (.018, .022, .055), .25, .1).m
    m.ivory, m.pearl, m.star = Mat('Ivory', (.84, .77, .62), .4).m, pane('Pearl', (.90, .92, 1.), 1.2), pane('Star stud', (1., .90, .66), 1.8)
    m.sun, m.glass, m.lens = glow('Orrery sun', SUN, 9.), pane('Sun glass', (1., .72, .28), 3.4), pane('Lens', (.40, .60, 1.), 1.5)
    m.rock, m.pit = concrete('Moon', (.285, .285, .330), stain=.5, rough=.7), concrete('Crater', (.165, .165, .205), stain=.4)
    worn, red = painted('Inlaid brass', (.42, .35, .23), .5, .15, .10, (.16, .16, .20)), glow('Red', RED, 14.)
    worlds = [painted('Lapis', (.12, .22, .55), .25, .1, .02), painted('Jasper', (.52, .20, .13), .3, .1, .02), m.ivory, painted('Jade', (.22, .44, .36), .3, .1, .02), painted('Amethyst', (.33, .22, .50), .25, .1, .02)]

    for pts, hole in LOOPS:
        B.sweep(m.stone, pts, [(2.4, -10), (2.4, 5.6), (1.4, 7.), (-2.6, 7.)])
        B.sweep(m.enamel[2], pts, [(-2.6, 6), (-2.6, 64)])
        B.sweep(m.brass, pts, [(-1, 7.), (1.5, 7.2), (1.7, 8.2), (1.5, 9.2), (-1, 9.4)])
        B.sweep(m.brass, pts, [(-1, 58.4), (.9, 58.6), (1.7, 59.6), (1.7, 61.), (.6, 61.4)])
        B.sweep(m.enamel[1], pts, [(.6, 61.4), (.9, 63), (2.4, 66.4), (3.2, 67.)])
        B.sweep(m.brass, pts, [(3.2, 67.), (3.9, 67.4), (3.9, 70.4), (3.2, 71.4), (1.6, 72.), (-1.6, 72.), (-1.8, 71.2)])
    B.fill(m.copper[2], LOOPS, -1.8, 71.2)
    for e in SHORT:
        slab(m.enamel[0], e, 0, e.len, 9, 59, 2.6)
    for e in SEAMS:
        for a, b in pads(e):
            slab(m.enamel[0], e, a, b, 9, 59, 2.6)
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid = dice(x, y, 3), s + l / 2
            free, put = l > 60 and not lamped(e, s, l), on_face(e, mid, 34)
            B.on(m.enamel[int(dice(x, y, 4) * 2)], e, max(s + .2, .15), min(s + l - .2, e.len - .15), -2.6, -.6, 9, 59)
            for a, b, c, d in ((s + 5, s + l - 5, 12.4, 13.4), (s + 5, s + l - 5, 54.6, 55.6), (s + 5, s + 6, 12.4, 55.6), (s + l - 6, s + l - 5, 12.4, 55.6)):
                B.on(m.brass, e, a, b, -.8, .3, c, d, .3)
            low = lambda u, v, h: put(u, v, h - .6)
            if free and r < .44:  # the sun in its bezel, the moon on its arm
                d, q = off(x) * along(e), 13.6
                B.lathe(m.brass, put(0, 0, -1), e.n.to_3d(), [(20.6, 0), (20.6, 2.2), (19.4, 3.2), (17.6, 3.2), (17., 2.), (17., .6)], 40)
                B.put(m.night, [put(17.2 * math.cos(2 * math.pi * k / 40), 17.2 * math.sin(2 * math.pi * k / 40), -.3) for k in range(40)], [tuple(range(40))])
                for k in range(24):
                    a = 2 * math.pi * k / 24
                    B.lathe(m.dull, put(19 * math.cos(a), 19 * math.sin(a), 2.2), e.n.to_3d(), [(.8, 0), (.7, .5), (.01, .7)], 6)
                crescent_sun(m.glass, put, q, d, 0, .8)
                if abs(d) < .5:
                    rays(m.star, put, q * 1.12 if abs(d) < .16 else q * 1.04, [2.4 if k % 2 else 3.2 for k in range(24)], .8, .5)
                B.tube(m.brass, [put(0, -21, 3.4), put(d * q * .55, -8, 4.2), put(d * q, 0, 2.6)], .8, 7)
                B.lathe(m.brass, put(0, -21, 1.6), e.n.to_3d(), [(2.6, 0), (2.6, 2.2), (1.8, 3.2), (.01, 3.4)], 12)
                moon(m.rock, m.pit, put, d * q, q * .97, 1.8)
                p = e.at(mid, 8, 40)
                spot(p, p + e.n.to_3d() + Vector((0, 0, -1.05)), (1., .74, .38), 60 + 90 * min(1, abs(d)), 130, .35, 1.)
            elif free and r < .62:
                constellation(m, low, x, y, 27, 17)
            elif free and r < .76:
                astrolabe(m, low, x)
            elif free and r < .90:
                phases(m, low)
            else:
                star(m.brass, low, 0, 0, 7, 0, .8, 0, 8)
                for f in (-1, 1):
                    star(m.brass, low, f * min(22, l / 2 - 12), 0, 3, 0, .6)
        for s in sorted({round(v, 1) for s, l in e.modules(72.) for v in (s, s + l) if 3 < v < e.len - 3}):
            B.lathe(m.brass, e.at(s, -.8, 0), (0, 0, 1), [(3.6, 7), (3.6, 10), (2.4, 11.4), (2., 13), (2., 52), (2.4, 53), (3.4, 56), (4., 57), (4., 59)], 12, e.n.to_3d())
    for e, s in LAMPS:  # a lit globe on a bracket, a black moon before it
        x, _ = e.world(s)
        B.tube(m.brass, [e.at(s, .6, 30), e.at(s, 5, 28), e.at(s, 9.6, 31), e.at(s, 9.6, 35)], .8, 7)
        B.on(m.brass, e, s - 2.4, s + 2.4, -1, .8, 25, 35, .6)
        c = e.at(s, 9.6, 41)
        B.lathe(m.brass, c, (0, 0, 1), [(2.4, -6.6), (3.6, -5.6), (3.2, -4.8)], 12)
        B.lathe(m.sun, c, (0, 0, 1), [(5.4 * math.sin(math.pi * k / 10) + .001, -5.4 * math.cos(math.pi * k / 10)) for k in range(11)], 18)
        B.tube(m.brass, [c + (e.t.to_3d() * math.cos(a) + Vector((0, 0, math.sin(a)))) * 8 * U for a in (2 * math.pi * k / 24 for k in range(25))], .5, 5, False)
        blob(m.rock, lambda u, v, h: c + (e.t.to_3d() * (u + off(x) * along(e) * 5.5) + Vector((0, 0, v)) + e.n.to_3d() * (6.4 + h)) * U, (0, 0, 0), (4.4, 4.4, 1.3), n=18, m=5, low=0)
        q = e.at(s, 16, 52)
        spot(q, q + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (1., .74, .42), 190, 150, .2, 1.)

    # the tops: old copper in sheets, their seams stood up; an orrery's rail down the inner walls; the rim's armillaries and telescopes
    have = set(WALLCELLS)
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        B.box(m.copper[int(dice(x0, y0, 21) * 3)], x0 + .2, y0 + .2, 69, x1 - .2, y1 - .2, 71.7 + .3 * dice(x0, y0, 22), .3)
        if (i + 1, j) in have:
            B.box(m.copper[1], x1 - .8, y0 + 4, 71, x1 + .8, y1 - 4, 73.6, .5)
        if (i, j + 1) in have:
            B.box(m.copper[1], x0 + 4, y1 - .8, 71, x1 - 4, y1 + .8, 73.6, .5)
    for w, (p, q, d, n, rim) in enumerate(tops()):
        long = (q - p).length
        if rim:
            for o in (-12, 12):
                B.tube(m.brass, [at(*(p + n * o), 80), at(*(q + n * o), 80)], .6, 6)
                for k in range(int(long / 18) + 1):
                    c = p + n * o + d * k * 18
                    B.lathe(m.brass, at(c.x, c.y, 71.4), (0, 0, 1), [(1.4, 0), (.7, 1.4), (.6, 7), (1.3, 8.4), (.9, 9.8), (.01, 10.6)], 7)
            continue
        a, b = p + d * 6, q - d * 6
        run = (b - a).length
        B.tube(m.brass, [at(*a, 78), at(*b, 78)], .75, 7)
        for k in range(int(run / 36) + 1):
            c = a + d * min(k * 36, run)
            B.lathe(m.brass, at(c.x, c.y, 71.4), (0, 0, 1), [(2.6, 0), (2.2, 1), (.8, 2.2), (.7, 6.8)], 10)
        for k in range(int(run / 26)):
            c, r = a + d * (k + .5) * 26, 2.6 + 3.6 * dice(w, k, 51)
            if dice(w, k, 52) < .24:
                continue
            body = worlds[int(dice(w, k, 53) * 5)]
            B.lathe(body, at(c.x, c.y, 78), (0, 0, 1), [(r * math.sin(math.pi * v / 10) + .001, -r * math.cos(math.pi * v / 10)) for v in range(11)], 18)
            if r > 4.8:
                tilt = Matrix.Rotation(.5, 3, 'X') @ Matrix.Rotation(k, 3, 'Z')
                ringed(m.brass, lambda u, v, h, c=c: at(c.x, c.y, 78) + tilt @ Vector((u, v, h)) * U, r * 1.3, r * 1.75, 0, 30)
    for c, d, out, k in rim_spots(144):
        B.lathe(m.stone, at(c.x, c.y, 71), (0, 0, 1), [(11, 0), (11, 5), (9, 6.4), (.01, 6.4)], 8)
        if k % 2:
            telescope(m, at(c.x, c.y, 77), out)
        else:
            armillary(m, at(c.x, c.y, 77), 13, int(c.x + c.y))

    # the floor: blue-black slate, the planets' paths let into it round the middle, a scatter of stars
    slate = [concrete('Night slate %d' % k, c, 0., .4, .55) for k, c in enumerate(((.118, .130, .178), (.140, .154, .206), (.100, .111, .154)))]
    B.box(Mat('Joint', (.040, .044, .062), .9).m, -120, -20, -4, 1720, 920, -.5)
    for x, y in FLOOR:
        w = 36 if x == 782 else 72
        B.box(slate[int(dice(x, y, 3) * 3)], x + .5, y + .5, -4, x + w - .5, y + 71.5, 0, .7)
        for k in range(3):
            if dice(x + k, y, 61) < .38:
                star(worn, on_top(x, y, 0), 6 + (w - 12) * dice(x, y + k, 62), -6 - 60 * dice(x + k, y, 63), 2. + 3.4 * dice(x, y - k, 64) ** 2, 0, .07, .4 * k)
    for r, k in ((196, 0), (284, 1), (392, 2), (524, 3), (668, 4), (812, 5)):
        orbit(worn, r, 1.7)
        for f in range(1 + k % 2 + (k > 3)):
            a = 6.28 * dice(r, f, 65)
            x, y = 800 + r * math.cos(a), 450 + r * math.sin(a)
            if -60 < x < 1660 and 40 < y < 860:
                put = on_top(x, y, 0)
                ringed(worn, put, 8.4, 10, .09, 32)
                cut(slate[2], put, [(8.4 * math.cos(2 * math.pi * i / 24), 8.4 * math.sin(2 * math.pi * i / 24)) for i in range(24)], 0, .08)
                star(worn, put, 0, 0, 5, .08, .10)
    put = on_top(800, 450, 0)
    for r0, r1 in ((104, 107), (97, 98.2), (47, 50), (41.6, 42.4)):
        ringed(worn, put, r0, r1, .09, 96)
    for k in range(72):
        a, l = 2 * math.pi * k / 72, 9 if k % 6 == 0 else 5
        cut(worn, put, [(q * math.cos(a) - o * math.sin(a), q * math.sin(a) + o * math.cos(a)) for q, o in ((97 - l, -.6), (97, -.6), (97, .6), (97 - l, .6))], 0, .09)
    for k in range(16):
        a, l = 2 * math.pi * k / 16, 84 if k % 2 == 0 else 68
        cut(worn, put, [(q * math.cos(a + o), q * math.sin(a + o)) for q, o in ((52, -.075), (l, 0), (52, .075))], 0, .09)
    moon_map(worn, put, 41.6)

    # celestial globes in square stands, and instrument chests, in the crates' places
    for p in D['props']:
        x, y = p['pos']
        h, globe = p['hw'] - .8, dice(*p['pos'], 71) < .55
        z = 17 if globe else 32
        B.box(m.enamel[0], x - h + 1.4, y - h + 1.4, .5, x + h - 1.4, y + h - 1.4, z - 1, .5)
        pts, sides = around(x, y, h)
        for e in sides:
            for s in (0, 2 * h - 3.4):
                B.on(m.brass, e, s, s + 3.4, -2.4, 0, 0, z, .6)
            for a, b in ((0, 3.4), (z - 3.2, z)):
                B.on(m.brass, e, 0, 2 * h, -2.4, .2, a, b, .6)
            star(m.brass, on_face(e, h, z / 2), 0, 0, 5, -1.4, -.4)
        if globe:
            r = h * .80
            B.box(m.enamel[2], x - h + 2, y - h + 2, z - 3, x + h - 2, y + h - 2, z - .6)
            c = at(x, y, 19)
            B.lathe(worlds[0] if dice(x, y, 72) < .6 else m.enamel[1], c, (0, 0, 1), [(r * math.cos(a), r * math.sin(a)) for a in (math.pi / 2 * k / 10 - .3 for k in range(11))] + [(.01, r)], 32)
            ringed(m.brass, on_top(x, y, 0), r + .4, r + 3.4, 20.5, 40)
            for a in (r + .4, r + 3.4):
                B.tube(m.brass, [c + Vector((math.cos(t) * a, math.sin(t) * a, 1.4)) * U for t in (2 * math.pi * k / 36 for k in range(37))], .55, 5, False)
            for t in (.5, .5 + math.pi / 2, .5 + math.pi / 4, .5 + 3 * math.pi / 4):
                B.tube(m.brass if t < 1 else m.dull, [c + Vector((math.cos(t) * math.cos(a), math.sin(t) * math.cos(a), math.sin(a))) * (r + .15) * U for a in (math.pi * k / 24 for k in range(25))], .75 if t < 1 else .32, 5, False)
            for k in range(26):
                a, b = 6.28 * dice(x, k, 73), .15 + 1.3 * dice(y, k, 74)
                v = Vector((math.cos(a) * math.cos(b), math.sin(a) * math.cos(b), math.sin(b)))
                B.lathe(m.star, c + v * r * U, v, [(.9, 0), (.6, .4), (.01, .5)], 5)
        else:
            B.box(m.enamel[1], x - h + .6, y - h + .6, z - 1.4, x + h - .6, y + h - .6, z + .6, .8)
            put, d = on_top(x, y, z + .6), off(x)
            ringed(m.brass, put, 13.4, 15, .25, 40)
            B.tube(m.brass, [put(15 * math.cos(t), 15 * math.sin(t), .2) for t in (2 * math.pi * k / 36 for k in range(37))], .6, 5, False)
            crescent_sun(m.glass, put, 9.4, d, 0, .4)
            moon(m.rock, m.pit, put, d * 9.4 * .7, 9., .3, .22)
    turret_mounts(m.enamel[2], m.brass, red)
    beyond((.014, .018, .034), (.4, .55, 1.), bright=.0)
    world((.40, .48, .78), .72)
    key((1., .92, .80), 4.2, 3.0)
    burn(900)
    return .45


# --- temple: the Penumbral Court's, half the sun's, half the moon's --------------------------------------------------------------------------

def day(y):
    return y < 450


def bands(pick, profile):
    """A moulding round every wall as Build.sweep's, of the sun's stone or the moon's: pick(day). A face that crosses the middle is cut there."""
    for pts, _ in LOOPS:
        rings = [grown(pts, d) for d, _ in profile]
        n = len(pts)
        for i in range(n):
            j = (i + 1) % n
            a, b = pts[i], pts[j]
            t = (b - a).normalized()
            out = Vector((t.y, -t.x))
            cuts = [0, 1]
            if (a.y + 450) * (b.y + 450) < 0:
                cuts = [0, (-450 - a.y) / (b.y - a.y), 1]
            for f, g in zip(cuts, cuts[1:]):
                here = lambda k, w: rings[k][i] if w == 0 else rings[k][j] if w == 1 else a + (b - a) * w + out * profile[k][0]
                mat = pick(day(-(a + (b - a) * (f + g) / 2).y))
                for k in range(len(profile) - 1):
                    q = [(here(k, f), profile[k][1]), (here(k, g), profile[k][1]), (here(k + 1, g), profile[k + 1][1]), (here(k + 1, f), profile[k + 1][1])]
                    B.put(mat, [at(p.x, -p.y, z) for p, z in q], [(0, 1, 2, 3)])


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


def winged(gold, sun, rock, pit, put, d):
    """The sun's disc between two wings."""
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
    crescent_sun(sun, put, 8.6, d, 1., 2.6)
    moon(rock, pit, put, d * 8.6, 8.2, 2.4)


def obelisk(stone, cap, x, y, z, high, wide):
    for h0, h1, w0, w1 in ((0, 4, wide + 2.4, wide + 2.4), (4, high - wide * 1.5, wide, wide * .70)):
        q = [at(x + sx * w, y + sy * w, z + h) for h, w in ((h0, w0), (h1, w1)) for sx, sy in ((-1, 1), (1, 1), (1, -1), (-1, -1))]
        B.put(stone, q, [(k, (k + 1) % 4, 4 + (k + 1) % 4, 4 + k) for k in range(4)] + [(4, 5, 6, 7)])
    h, w = high - wide * 1.5, wide * .74
    q = [at(x + sx * w, y + sy * w, z + h) for sx, sy in ((-1, 1), (1, 1), (1, -1), (-1, -1))] + [at(x, y, z + high)]
    B.put(cap, q, [(k, (k + 1) % 4, 4) for k in range(4)])


def fire(hot, warm, p, r, seed):
    """Tongues of flame in a bowl."""
    for k in range(7):
        a, f = 2 * math.pi * k / 6, .58 if k < 6 else 0
        c = p + Vector((math.cos(a), math.sin(a), 0)) * r * f * U
        l, w = r * (1.3 + .9 * dice(seed, k, 5)) * (1.5 if k == 6 else 1), r * .34
        lean = Vector((math.cos(a + 1), math.sin(a + 1), 0)) * .16 * r * U
        string(hot if k == 6 else warm, [c, c + Vector((0, 0, .35 * l * U)) + lean, c + Vector((0, 0, .7 * l * U)) - lean * .4, c + Vector((0, 0, l * U)) + lean * .6], [w * .8, w, w * .55, .06], 8)


def temple():
    lime = [concrete('Limestone %d' % k, c, stain=.42, rough=.85) for k, c in enumerate(((.545, .440, .325), (.600, .490, .365), (.490, .390, .290)))]
    basalt = [concrete('Basalt %d' % k, c, stain=.42, rough=.7) for k, c in enumerate(((.205, .215, .285), (.240, .250, .325), (.175, .185, .250)))]
    stone = {True: lime, False: basalt}
    trim = {True: concrete('Pale limestone', (.70, .585, .44), stain=.35, rough=.75), False: concrete('Pale basalt', (.315, .33, .41), stain=.35, rough=.6)}
    foot = {True: concrete('Limestone foot', (.30, .235, .18), stain=.4), False: concrete('Basalt foot', (.115, .12, .165), stain=.4)}
    gold, silver = painted('Gold leaf', (.92, .64, .24), .26, .8, .06, (.50, .33, .18)), painted('Silver leaf', (.70, .75, .86), .26, .85, .05, (.35, .36, .44))
    leaf = {True: gold, False: silver}
    sun, pearl = pane('Gilt sun', (1., .70, .26), 2.4), pane('Moonstone', (.62, .76, 1.), 2.)
    face = {True: sun, False: pearl}
    rock, pit = concrete('Black moon', (.130, .128, .155), stain=.5, rough=.6), concrete('Crater', (.075, .074, .095), stain=.4)
    hot = {True: glow('Fire heart', (1., .86, .52), 26.), False: glow('Pale fire heart', (.80, .90, 1.), 24.)}
    warm = {True: glow('Fire', (1., .48, .12), 11.), False: glow('Pale fire', (.34, .54, 1.), 11.)}
    shine, red = {True: (1., .66, .32), False: (.46, .62, 1.)}, glow('Red', RED, 14.)

    bands(lambda q: foot[q], [(3.4, -10), (3.4, 5.6), (2.2, 7.4), (-2.6, 7.4)])
    bands(lambda q: stone[q][2], [(-2.6, 6), (-2.6, 62)])
    bands(lambda q: trim[q], [(-2.6, 55.4), (1.3, 55.6), (1.9, 56.6), (1.3, 57.6), (.2, 57.8)])  # a roll, then the hollow cornice
    bands(lambda q: stone[q][1], [(.2, 57.8), (.3, 61), (1., 64), (2.4, 66.4), (4.6, 68)])
    bands(lambda q: leaf[q], [(4.6, 68), (5., 68.2), (5., 69.6), (4.6, 69.8)])
    bands(lambda q: trim[q], [(4.6, 69.8), (4.6, 71.4), (4., 72.), (-2, 72.), (-2.2, 71)])
    B.fill(foot[False], LOOPS, -2.2, 71)
    for e in EDGES:  # leaves carved in the cornice
        n = max(1, round(e.len / 6))
        for k in range(n):
            s = (k + .5) * e.len / n
            q = day(e.world(s)[1])
            B.put(trim[q], [e.at(s - 1.9, .75, 58.6), e.at(s + 1.9, .75, 58.6), e.at(s + 2.1, 1.7, 64), e.at(s, 3.5, 66.9), e.at(s - 2.1, 1.7, 64)], [(0, 1, 2, 3, 4)])
    for e in SHORT:
        slab(stone[day(e.world(0)[1])][0], e, 0, e.len, 7, 56, 2.6)
    for e in SEAMS:
        for a, b in pads(e):
            slab(stone[day(e.world(a)[1])][0], e, a, b, 7, 56, 2.6)
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            q, r, mid = day(y), dice(x, y, 3), s + l / 2
            free, put, d = l > 60 and not lamped(e, s, l), on_face(e, mid, 33), off(x) * along(e)
            if free and r < .34:  # the sun and its rays, or the moon's, the black moon over it
                slab(stone[q][0], e, s, s + l, 7, 56, 2.6)
                B.lathe(trim[q], put(0, 0, -.2), e.n.to_3d(), [(15.6, 0), (15.6, 1.), (14.4, 1.4), (13.4, .8), (13.4, 0)], 40)
                rays(leaf[q], put, 16.4, [6.6 if k % 2 else 4. for k in range(28)], 1.35, .5)
                for k in range(28):  # (each a little ridge)
                    a, l2 = 2 * math.pi * k / 28, 6.6 if k % 2 else 4.
                    c, z = math.cos(a), math.sin(a)
                    B.put(leaf[q], [put(c * 16.4 + z * 1.35, z * 16.4 - c * 1.35, .1), put(c * (16.4 + l2), z * (16.4 + l2), .1), put(c * 16.4 - z * 1.35, z * 16.4 + c * 1.35, .1), put(c * 16.8, z * 16.8, 1.7)], [(0, 1, 3), (1, 2, 3)])
                crescent_sun(face[q], put, 12.2, d, 0, 1.1)
                moon(rock, pit, put, d * 12.2, 11.8, 1.2)
                p = e.at(mid, 8, 40)
                spot(p, p + e.n.to_3d() + Vector((0, 0, -1.05)), shine[q], 40 + 80 * min(1, abs(d)), 130, .35, 1.)
            elif free and r < .50:
                slab(stone[q][1], e, s, s + l, 7, 56, 2.6)
                winged(leaf[q], face[q], rock, pit, lambda u, v, h: put(u, v + 3, h), d)
                B.on(trim[q], e, mid - 27, mid + 27, 0, 1.2, 12, 15, .5)
            elif free and r < .70:
                slab(stone[q][2], e, s, s + l, 7, 56, 2.6)
                for a, b, c, w in ((s + 8, s + l - 8, 11.4, 12.8), (s + 8, s + l - 8, 53., 54.4), (s + 8, s + 9.4, 11.4, 54.4), (s + l - 9.4, s + l - 8, 11.4, 54.4)):
                    B.on(trim[q], e, a, b, -.4, .7, c, w, .4)
                glyphs(leaf[q] if dice(x, y, 6) < .5 else trim[q], put, x, y, 26, 18)
            else:
                for k in range(3):  # great blocks
                    z0, z1 = 7.2 + k * 16.2, 7.2 + (k + 1) * 16.2
                    n = max(1, round(l / 36))
                    ends = [s] + [s + (i + (.5 if k % 2 else 0)) * l / n for i in range(1 - k % 2, n)] + [s + l]
                    for a, b in zip(ends, ends[1:]):
                        B.on(stone[q][int(dice(a + x, k + y, 11) * 3)], e, a + .25, b - .25, -2.6, -.3 + .6 * dice(b + x, k + y, 12), z0 + .25, z1 - .25, .8)
        for s in sorted({round(v, 1) for s, l in e.modules(72.) for v in (s, s + l) if 3 < v < e.len - 3}):  # reeds bound under a bud
            q = day(e.world(s)[1])
            B.lathe(trim[q], e.at(s, 0, 0), (0, 0, 1), [(4.8, 7), (4.8, 9.6), (3.4, 10.4), (3.9, 14), (3.4, 40), (3., 43)], 14, e.n.to_3d())
            for z in (41, 43, 45):
                B.lathe(leaf[q], e.at(s, 0, 0), (0, 0, 1), [(3., z), (3.7, z + .4), (3.7, z + 1.2), (3., z + 1.6)], 14, e.n.to_3d())
            B.lathe(trim[q], e.at(s, 0, 0), (0, 0, 1), [(3., 46.4), (4.8, 49), (4.6, 52), (3.6, 54), (4.9, 54.2), (4.9, 56)], 14, e.n.to_3d())
    for k, (e, s) in enumerate(LAMPS):  # a bowl of fire on a bracket
        q = day(e.world(s)[1])
        c = e.at(s, 10, 33)
        B.on(trim[q], e, s - 5, s + 5, -1, 1.4, 20, 38, .7)
        B.tube(leaf[q], [e.at(s, 1, 24), e.at(s, 7, 25), e.at(s, 10, 30)], 1.5, 8)
        B.lathe(leaf[q], c, (0, 0, 1), [(1.4, -3), (4.4, -1.4), (6.6, 1.6), (7.4, 4.4), (6.8, 4.6), (5.6, 2.6), (.01, 2.2)], 18)
        fire(hot[q], warm[q], c + Vector((0, 0, 3 * U)), 5.4, k)
        o = e.at(s, 17, 54)
        spot(o, o + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), shine[q], 240, 150, .2, 1.)

    # the tops: slabs, a gilded channel down the long runs; obelisks and stepped blocks along the rim
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        B.box(stone[day((y0 + y1) / 2)][int(dice(x0, y0, 21) * 3)], x0 + .3, y0 + .3, 69, x1 - .3, y1 - .3, 71.8 + .4 * dice(x0, y0, 22), .6)
    for p, q, d, n, rim in tops():
        if rim:
            continue
        a, b = p + d * 8, q - d * 8
        for o in (-9, 9):
            u, v = a + n * o, b + n * o
            cuts = [0, 1] if (u.y - 450) * (v.y - 450) >= 0 else [0, (450 - u.y) / (v.y - u.y), 1]
            for f, g in zip(cuts, cuts[1:]):
                w, z = u.lerp(v, f), u.lerp(v, g)
                x0, x1, y0, y1 = min(w.x, z.x), max(w.x, z.x), min(w.y, z.y), max(w.y, z.y)
                B.box(leaf[day((w.y + z.y) / 2)], x0 - .8, y0 - .8, 71, x1 + .8, y1 + .8, 72.8, .4)
        for k in range(1, int((b - a).length / 72) + 1):
            c = a + d * (k * 72 - 36)
            t = on_top(c.x, c.y, 72.1)
            u = off(c.x)
            crescent_sun(leaf[day(c.y)], t, 6, u, 0, .7, 14)
            blob(rock, t, (u * 6, 0, 0), (5.8, 5.8, 1.4), n=20, m=5, low=0)
    for c, d, out, k in rim_spots(36):
        q = day(c.y)
        if k % 4 == 0:
            B.box(trim[q], c.x - 9, c.y - 9, 71, c.x + 9, c.y + 9, 77, .8)
            obelisk(stone[q][1], leaf[q], c.x, c.y, 77, 40, 5.4)
        else:
            for w, h in ((13, 77), (8.6, 82), (4.4, 87)):
                a, b = (w, 7) if abs(d.x) > .5 else (7, w)
                B.box(stone[q][int(dice(c.x, h, 23) * 3)], c.x - a, c.y - b, h - 7, c.x + a, c.y + b, h, .6)

    # the floor: dark flags, a sundial's hours running out from the middle
    flags = [concrete('Flag %d' % k, c, 0., .45, .62) for k, c in enumerate(((.168, .158, .170), (.192, .180, .192), (.145, .137, .150)))]
    worn = painted('Worn gilt', (.40, .315, .19), .5, .15, .14, (.17, .16, .17))
    B.box(Mat('Joint', (.050, .046, .050), .9).m, -120, -20, -4, 1720, 920, -.5)
    for x, y in FLOOR:
        w, r = 36 if x == 782 else 72, dice(x, y)
        parts = [(0, 0, w, 72)] if r < .5 else [(0, 0, w, 36), (0, 36, w, 72)] if r < .75 or w == 36 else [(0, 0, 36, 72), (36, 0, 72, 72)]
        for k, (a, b, c, d) in enumerate(parts):
            B.box(flags[int(dice(x + k, y, 3) * 3)], x + a + .6, y + b + .6, -4, x + c - .6, y + d - .6, 0, .8)
    put = on_top(800, 450, 0)
    for k in range(48):  # the hours and their halves, broken by a ring of marks
        a = 2 * math.pi * k / 48
        c, s = math.cos(a), -math.sin(a)
        far = min((780 / abs(c)) if abs(c) > 1e-6 else 9999, (425 / abs(s)) if abs(s) > 1e-6 else 9999)
        for f, g in (((132, 236), (268, far)) if k % 2 == 0 else ((210, 236),)):
            w = 1. if k % 4 == 0 else .6
            cut(worn, put, [(q * math.cos(a) - o * math.sin(a), q * math.sin(a) + o * math.cos(a)) for q, o in ((f, -w), (g, -w), (g, w), (f, w))], 0, .07)
    for r, w in ((236, 1.6), (266, 1.6)):
        orbit(worn, r, w)
    for k in range(24):  # the sun's way round the dial: whole, bitten, gone, and back
        a = 2 * math.pi * (k + .5) / 24
        x, y = 800 + 251.8 * math.cos(a), 450 + 251.8 * math.sin(a)
        f = (k + .5) / 12 - 1
        crescent_sun(worn, on_top(x, y, 0), 7.6, math.copysign(max(.17, abs(f) * 1.6), f), 0, .07, 12)
    for r0, r1 in ((118, 122), (111, 112.2), (52, 54)):
        ringed(worn, put, r0, r1, .09, 96)
    for k in range(16):
        a, l = 2 * math.pi * k / 16, 106 if k % 2 == 0 else 84
        cut(worn, put, [(q * math.cos(a + o), q * math.sin(a + o)) for q, o in ((58, -.10), (l, 0), (58, .10))], 0, .09)
    moon_map(worn, put, 52)

    # sundials in the crates' places
    for p in D['props']:
        x, y = p['pos']
        h, q = p['hw'] - .8, day(y)
        pts, sides = around(x, y, h)
        B.box(foot[q], x - h, y - h, 0, x + h, y + h, 5, .8)
        B.box(stone[q][int(dice(x, y, 3) * 3)], x - h + 2, y - h + 2, 4, x + h - 2, y + h - 2, 24, .8)
        for e in sides:
            o = on_face(e, h, 14.6)
            low = lambda u, v, z, o=o: o(u, v, z - 2)
            star(leaf[q], low, 0, 0, 7.4, 0, .9, 0, 6)
            B.put(trim[q], [e.at(2, -2, 23), e.at(2 * h - 2, -2, 23), e.at(2 * h, 0, 28), e.at(0, 0, 28)], [(0, 1, 2, 3)])
        B.box(trim[q], x - h, y - h, 28, x + h, y + h, 32, .8)
        put = on_top(x, y, 32)
        B.lathe(leaf[q], at(x, y, 32), (0, 0, 1), [(h * .86, 0), (h * .86, .8), (h * .80, 1.2), (h * .78, .7), (.01, .7)], 40)
        for k in range(12):
            a = 2 * math.pi * k / 12
            cut(rock, put, [(f * h * math.cos(a) - o * math.sin(a), f * h * math.sin(a) + o * math.cos(a)) for f, o in ((.52, -.5), (.72, -.5), (.72, .5), (.52, .5))], .7, .95)
        crescent_sun(face[q], put, h * .30, off(x), .7, 1.1, 14)
        for o in (-.8, .8):  # its pointer
            B.put(rock, [at(x + o, y + h * .56, 32.8), at(x + o, y - h * .60, 32.8), at(x + o, y - h * .60, 44)], [(0, 1, 2) if o > 0 else (0, 2, 1)])
        B.put(leaf[q], [at(x - .8, y + h * .56, 32.8), at(x + .8, y + h * .56, 32.8), at(x + .8, y - h * .60, 44), at(x - .8, y - h * .60, 44)], [(0, 1, 2, 3)])
        B.put(rock, [at(x + .8, y - h * .60, 32.8), at(x - .8, y - h * .60, 32.8), at(x - .8, y - h * .60, 44), at(x + .8, y - h * .60, 44)], [(0, 1, 2, 3)])
    turret_mounts(foot[False], gold, red)
    beyond((.024, .020, .026), (1., .7, .4), bright=.0)
    world((.50, .48, .66), .66)
    key((1., .88, .70), 4.4, 2.8)
    burn(900)
    return .35


# --- totality: on the dead moon, the sun behind it -----------------------------------------------------------------------------------------

def dust(name, color):
    """The moon's ground: fine grey dust, pocked at every size."""
    m = Mat(name, color, .95, 0., spec=.12)
    big, mid = noise(m, .5, 5., .62, .3), noise(m, 3., 6., .7)
    m.link(mix(m, ramp(m, mid, .35, .7, 0, .7), mix(m, ramp(m, big, .32, .68, 0, 1), tuple(v * .72 for v in color), tuple(min(1, v * 1.18) for v in color)), tuple(v * .62 for v in color)), 'Base Color')
    layers = [(mid, .30, .025)]
    for s, k, deep in ((1.7, .55, .06), (5.5, .45, .02)):
        v = m.n('ShaderNodeTexVoronoi', Scale=s)
        m.link(m.coords(), v.inputs['Vector'])
        layers.append((ramp(m, v.outputs[0], .10, .34, 0, 1), k, deep))
    bump(m, *layers)
    return m.m


def crater(m, x, y, r, high=1., floor_=None):
    """A crater on the flat of the floor: its lip stands up a little, its bowl is a shade darker."""
    n = 30 if r < 60 else 72
    rows = ((1.42, .02), (1.16, .5 * high), (1., 1.5 * high), (.90, 1.1 * high), (.76, .30 * high), (.55, .10), (.01, .08))
    vs = []
    for f, z in rows:
        for k in range(n):
            a = 2 * math.pi * k / n
            w = r * f * (1 + .05 * math.sin(3 * a + x) + .035 * math.sin(5 * a + y) + .02 * math.sin(9 * a + x + y))
            vs.append(at(x + w * math.cos(a), y - w * math.sin(a), z))
    quads = [(j * n + k, j * n + (k + 1) % n, (j + 1) * n + (k + 1) % n, (j + 1) * n + k) for j in range(len(rows) - 1) for k in range(n)]
    B.put(m.lip, vs, quads[:3 * n])
    B.put(floor_ or m.bowl, vs, quads[3 * n:])


def blade(mat, edge, put, long, wide, h=0., fat=1.6):
    """One of its crown's blades: a long kite with a ridge."""
    a, b = [(0, -long * .16), (wide, long * .20), (0, long), (-wide, long * .20)], (0, long * .20)
    top = put(b[0], b[1], h + fat)
    for i in range(4):
        B.put(mat if i in (0, 1) else edge, [put(*a[i], h), put(*a[(i + 1) % 4], h), top], [(0, 1, 2)])
    B.put(mat, [put(u, v, h) for u, v in a[::-1]], [(0, 1, 2, 3)])


def tongue(mat, core, foot, up, side, long, wide, seed):
    """A flame: a curl of fire with a brighter heart."""
    for m, f in ((mat, 1.), (core, .5)):
        pts, rs = [], []
        for k in range(9):
            t = k / 8
            sway = math.sin(t * 4.4 + seed * 6.28) * t * wide * 1.1
            pts.append(foot + (up * long * (f ** .5) * t + side * sway) * U)
            rs.append(max(.05, wide * f * (1 - t) ** .75 * (.75 + .6 * math.sin(math.pi * min(1, t * 1.6 + .15)))))
        string(m, pts, rs, 8)


def crust(mat, e, s0, s1, z0, z1, x, k, deep=2.6):
    """Broken moon rock on a face: a block, its front knocked into facets."""
    n, m = max(2, round((s1 - s0) / 11)), max(2, round((z1 - z0) / 11))
    g = lambda i, j: .4 + 5.6 * dice(x + i * 7, k * 31 + j * 5, 91) * (0 < i < n) * (.35 + .65 * (0 < j < m))
    vs = [e.at(s0 + (s1 - s0) * min(1, max(0, (i + (.6 * dice(x + i, j + k, 92) - .3) * (0 < i < n)) / n)), g(i, j) - .4, z0 + (z1 - z0) * (j + (.6 * dice(x + j, i + k, 93) - .3) * (0 < j < m)) / m) for j in range(m + 1) for i in range(n + 1)]
    for j in range(m):
        for i in range(n):
            a, b, c, d = j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i
            for t in ((a, b, c), (a, c, d)) if dice(i + x, j + k, 94) < .5 else ((a, b, d), (b, c, d)):
                ROCKS.put(mat, [vs[q] for q in t], [(0, 1, 2)])


def heavens():
    """Outside the arena: nothing but stars."""
    m = Mat('Heavens', (.004, .004, .008), 1.)
    v = m.n('ShaderNodeTexVoronoi', Scale=1.15)
    m.link(m.coords(), v.inputs['Vector'])
    w = m.n('ShaderNodeTexWhiteNoise')
    m.link(v.outputs['Color'], w.inputs[0])
    k = m.n('ShaderNodeMath', operation='MULTIPLY')
    m.link(ramp(m, v.outputs[0], .035, .075, 1, 0), k.inputs[0])
    m.link(ramp(m, w.outputs[0], .55, 1., 0, 7.), k.inputs[1])
    m.set('Emission Color', (.80, .88, 1., 1))
    m.link(k.outputs[0], 'Emission Strength')
    B.box(m.m, -4000, -3000, -14, 5600, 3900, -10)


def totality():
    m = SimpleNamespace()
    m.rock = [concrete('Moon rock %d' % k, c, stain=.5, rough=.82) for k, c in enumerate(((.255, .250, .285), (.295, .290, .325), (.215, .210, .245)))]
    m.black, m.pit = concrete('New moon', (.060, .058, .075), stain=.5, rough=.55), concrete('Crater', (.032, .031, .042), stain=.4)
    m.lip, m.bowl = dust('Crater lip', (.225, .220, .245)), dust('Crater bowl', (.158, .154, .174))
    m.ground = dust('Dust', (.180, .176, .198))
    molten, vein = cracked('Molten cracks', (.150, .140, .160), (1., .34, .06), 7.), cracked('Cooling cracks', (.205, .198, .225), (1., .30, .05), 2.6)
    corona, fire_, white = pane('Corona', (1., .80, .48), 5.5), pane('Fire', (1., .40, .035), 4.2), glow('Diamond', (1., .97, .88), 60.)
    streamer = pane('Streamer', (1., .62, .26), 1.7)
    gilt, gilt2, red = painted('Crown gold', (.86, .58, .22), .36, .45, .06, (.50, .30, .14)), painted('Crown gold, shaded', (.58, .35, .13), .40, .45, .06, (.32, .20, .11)), glow('Red', RED, 14.)
    seam = pane('Molten seam', (1., .30, .05), 2.6)

    for pts, hole in LOOPS:
        B.sweep(m.rock[2], pts, [(3.4, -10), (3.4, 2.4), (2., 4.6), (-1.4, 5.)])
        B.sweep(seam, pts, [(-1.4, 5.), (-1.4, 7.4)])
        B.sweep(m.black, pts, [(-3, 7.4), (-3, 62)])
        moulding(m.rock[0], pts, [(-3, 58.6), (1.4, 58.8), (3., 61.), (3.6, 65), (3., 69.4), (1.2, 71.8), (-2.4, 72.2), (-3, 71)], 1.8, 8.)
    B.fill(m.black, LOOPS, -3, 71)
    for e in SHORT:
        crust(m.rock[0], e, 0, e.len, 7.4, 59, e.world(0)[0], 1)
    for e in SEAMS:
        for a, b in pads(e):
            crust(m.rock[1], e, a, b, 7.4, 59, e.world(a)[0], 2)
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid = dice(x, y, 3), s + l / 2
            free, put, d = l > 60 and not lamped(e, s, l), on_face(e, mid, 33.5), off(x) * along(e)
            if free and r < .42:  # the sun behind the moon: its ring, its streamers, the diamond where it breaks through
                B.on(m.black, e, s + .3, s + l - .3, -3, -1.4, 7.4, 59)
                q, near = 16.4, 1 - min(1, abs(d) / 1.35)
                for n, long, wide, h, mat in ((22, 13, 2.1, -1., streamer), (30, 7, 1.5, -.7, corona)):
                    rays(mat, put, q * .96, [min(long * (.35 + .9 * dice(x + k, n, 95)) * (.7 + .5 * near), (24.6 / max(.02, abs(math.sin(2 * math.pi * k / n)))) - q) for k in range(n)], wide, h)
                crescent_sun(corona, put, q, d, -.6, 0)
                moon(m.black, m.pit, put, d * q * .62, q * .985, .2, .30)
                a = math.pi if d > 0 else 0
                w = q * (1.02 if abs(d) < .3 else .99)
                B.lathe(white, put(w * math.cos(a + .5), w * math.sin(a + .5), 1.6), e.n.to_3d(), [(.01, -1.6), (1.7, -.6), (1.7, .6), (.01, 1.6)], 10)
                for k, t in ((9, .0), (9, math.pi / 2), (5, math.pi / 4), (5, -math.pi / 4)):
                    c, z = math.cos(t), math.sin(t)
                    o = (w * math.cos(a + .5), w * math.sin(a + .5))
                    B.put(white, [put(o[0] + c * k, o[1] + z * k, 1.8), put(o[0] - z * .45, o[1] + c * .45, 1.8), put(o[0] - c * k, o[1] - z * k, 1.8), put(o[0] + z * .45, o[1] - c * .45, 1.8)], [(0, 1, 2, 3)])
                for f in (-1, 1):  # rock left standing at its sides
                    crust(m.rock[int(dice(x, f, 5) * 3)], e, *((s, s + 9) if f < 0 else (s + l - 9, s + l)), 7.4, 59, x + f, 3)
                p = e.at(mid, 9, 42)
                spot(p, p + e.n.to_3d() + Vector((0, 0, -1.05)), (1., .66, .30), 170, 130, .35, 1.)
            elif free and r < .60:  # the crust split, fire looping out of it
                crust(molten, e, s, s + l, 7.4, 59, x, 4)
                for k in range(2 + int(dice(x, y, 6) * 2)):
                    c, w, h = mid - 20 + k * 17 + 6 * dice(x, k, 7), 6 + 5 * dice(y, k, 8), 9 + 9 * dice(x + k, y, 9)
                    z = 16 + 18 * dice(k, x, 10)
                    loop = [e.at(c + w * math.cos(t), 1.4 + 3.4 * math.sin(t), z + h * 1.3 * math.sin(t)) for t in (math.pi * i / 14 for i in range(15))]
                    string(fire_, loop, [1.5 - .5 * math.sin(math.pi * i / 14) for i in range(15)], 7)
                    string(corona, [p + Vector((0, 0, .02)) for p in loop[2:-2]], [.5] * 11, 5)
                lit(e.at(mid, 10, 30), EMBER, 34)
            else:
                crust(vein if r > .86 else m.rock[int(dice(x, y, 5) * 3)], e, s, s + l, 7.4, 59, x, 5)
        for s in sorted({round(v, 1) for s, l in e.modules(72.) for v in (s, s + l) if 3 < v < e.len - 3}):
            blade(gilt, gilt2, lambda u, v, h: e.at(s + u, h, 17 + v), 38, 3.6, 2.6, 2.4)
    for e, s in LAMPS:  # a little sun behind a black disc
        x, _ = e.world(s)
        put = on_face(e, s, 40)
        B.tube(gilt, [e.at(s, 1, 40), e.at(s, 8, 40)], 1.3, 8)
        rays(gilt, put, 7, [5 if k % 2 else 3 for k in range(12)], 1.7, 4.6)
        B.lathe(corona, put(0, 0, 5), e.n.to_3d(), [(7.6, 0), (7.6, 1.6), (6, 2.2)], 28)
        B.lathe(white, put(0, 0, 6.6), e.n.to_3d(), [(6.9, 0), (7.1, .5), (6.9, 1.)], 28)
        blob(m.black, put, (0, 0, 7.4), (6.6, 6.6, 1.8), n=22, m=5, low=0)
        q = e.at(s, 16, 52)
        spot(q, q + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (1., .66, .34), 230, 150, .2, 1.)

    # the tops: plates of crust, fire in the gaps of some; its crown of blades and flames along the rim
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        r, z = dice(x0, y0, 21), 71.6 + 1.6 * dice(x0, y0, 22)
        mat = molten if r < .13 else vein if r < .30 else m.rock[int(dice(x0, y0, 24) * 3)]
        cx, cy = x0 + 18 + 8 * (dice(x0, y0, 25) - .5), y0 + 18 + 8 * (dice(x0, y0, 26) - .5)
        ring = [(x0 + .5, y0 + .5), (cx - 3, y0 + .5), (x1 - .5, y0 + .5), (x1 - .5, cy), (x1 - .5, y1 - .5), (cx + 3, y1 - .5), (x0 + .5, y1 - .5), (x0 + .5, cy)]
        vs = [at(u, v, z - 1 + 1.6 * dice(u, v, 27)) for u, v in ring] + [at(cx, cy, z + 1.8 * dice(x0, y0, 28))] + [at(u, v, 69) for u, v in ring]
        for k in range(8):
            n = (k + 1) % 8
            ROCKS.put(mat, [vs[k], vs[8], vs[n]], [(0, 1, 2)])
            ROCKS.put(mat, [vs[k], vs[n], vs[9 + n], vs[9 + k]], [(0, 1, 2, 3)])
        if .30 < r < .52:
            c = SimpleNamespace(lip=m.rock[1], bowl=m.rock[2])
            n0 = {k: len(B.v[k]) for k in (c.lip, c.bowl)}
            crater(c, x0 + 18, y0 + 18, 8 + 5 * dice(x0, y0, 29), 1.5)
            for k, o in n0.items():
                B.v[k][o:] = [(p[0], p[1], p[2] + (z + 1.) * U) for p in B.v[k][o:]]
    up = Vector((0, 0, 1))
    for c, d, out, k in rim_spots(36):
        flat, o = Vector((d.x, -d.y, 0)), Vector((out.x, -out.y, 0))
        lean = (up + o * .22).normalized()
        tall = 44 if k % 4 == 0 else 30 if k % 2 == 0 else 22
        foot = at(c.x, c.y, 73)
        face = lean.cross(flat) if lean.cross(flat).y < 0 or abs(d.y) > .5 else -lean.cross(flat)
        side = lean.cross(face)
        blade(gilt, gilt2, lambda u, v, h: foot + (side * u + lean * v + face * h) * U, tall, 6.4 if k % 4 == 0 else 4.8, 0, 2.2)
        f = at(c.x + d.x * 18, c.y + d.y * 18, 71)
        tongue(fire_, corona, f, lean, flat, 22 + 14 * dice(c.x, c.y, 31), 2.9, dice(c.x, c.y, 32))
        if k % 4 == 2:
            lit(f + up * 14 * U, EMBER, 22)

    # the floor: the moon's own ground, its craters no deeper than a boot
    B.box(m.ground, -120, -20, -4, 1720, 920, 0)
    pale = dust('Ray', (.245, .240, .262))
    for k in range(13):  # the great crater in the middle, and what it threw out
        a, l, w = 2 * math.pi * k / 13 + .5 * dice(k, 1, 33), 190 + 170 * dice(k, 2, 34), .030 + .035 * dice(k, 3, 35)
        cut(pale, on_top(800, 450, 0), [(q * math.cos(a + o), q * math.sin(a + o)) for q, o in ((112, -w), (l * .7, -w * .7), (l, 0), (l * .74, w * .6), (112, w))], 0, .05)
    crater(m, 800, 450, 100, .3)
    crater(m, 800, 450, 26, .25)
    for x, y in TILES:
        for k in range(4):
            r = (5 + 24 * dice(x + k, y, 36) ** 3) * (1 if k == 0 else .5)
            u, v = x + 36 + (dice(x, y + k, 37) - .5) * (68 - 2 * r), y + 36 + (dice(x - k, y, 38) - .5) * (68 - 2 * r)
            if math.hypot(u - 800, v - 450) > 150 + r and dice(x, y - k, 39) < .8 and not solid(u, v):
                crater(m, u, v, r, .5 + r / 26)

    # lumps of the sun's crust, still hot, in the crates' places
    for p in D['props']:
        x, y = p['pos']
        h, z = p['hw'] - 1.4, 32
        pts, sides = around(x, y, h - 2.2)
        B.box(m.black, x - h + 3, y - h + 3, 0, x + h - 3, y + h - 3, z - 2)
        for k, e in enumerate(sides):
            crust(molten if dice(x + k, y, 41) < .62 else m.rock[0], e, 0, e.len, 0, z - 1, x + k * 13 + y, 6)
            # claws of its crown up the corners
            blade(gilt, gilt2, lambda u, v, o: e.at(0, 0, 0) + ((e.t.to_3d() * -1 + e.n.to_3d()).normalized() * (o + .4) + (e.t.to_3d() + e.n.to_3d()).normalized() * u + up * (v + 4)) * U, 32, 4.4, 0, 1.6)
        n = 3
        g = [[at(x - h + 2.2 + (2 * h - 4.4) * i / n + 3 * (dice(x + i, y + j, 42) - .5) * (0 < i < n), y - h + 2.2 + (2 * h - 4.4) * j / n + 3 * (dice(x + j, y + i, 43) - .5) * (0 < j < n), z - 1 + 4 * dice(x + i, y - j, 44) * (0 < i < n and 0 < j < n)) for j in range(n + 1)] for i in range(n + 1)]
        for i in range(n):
            for j in range(n):
                for t in ((g[i][j], g[i + 1][j + 1], g[i + 1][j]), (g[i][j], g[i][j + 1], g[i + 1][j + 1])):
                    ROCKS.put(molten, list(t), [(0, 1, 2)])
    ROCKS.done('Broken rock', 6.)
    turret_mounts(m.black, gilt, red)
    heavens()
    world((.46, .46, .70), .62)
    key((.94, .93, 1.), 4.4, 3.4)
    burn(1200)
    return .45

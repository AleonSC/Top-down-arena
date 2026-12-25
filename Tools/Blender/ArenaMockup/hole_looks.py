"""The arena mockup's looks for the Singularity: orrery (the observatory whose great orrery caught it: the wreck of that cage still turns round it),
torn (the world it pulls apart: broken rock, light in the cracks, all of it leaning to the middle) and collider (the machine that made it: a beam
running round every wall through copper magnets). All of them pieces a rule can lay: panels 72 along a wall, tops 36 a side, slabs of 72 on the floor."""
from stage import *
from chapel import cut, ringed, slab
from looks import LAMPS, SEAMS, cell, hazard, key, lamped, tops
from reaper_looks import SHORT, lit, pads
from wax import around, blob, moulding, on_face, on_top, string
import bmesh

VIOLET, HOT, COOL = (.60, .40, 1.), (1., .80, .66), (.74, .84, 1.)
HEAT = [(0, (1., .95, .86)), (.12, (1., .84, .62)), (.30, (1., .50, .60)), (.55, (.70, .28, .95)), (.80, (.36, .16, .82)), (1., (.17, .08, .48))]  # (the boss's own disc, singularity.py)


def heat(k):
    return tuple(float(np.interp(k, [a for a, _ in HEAT], [c[i] for _, c in HEAT])) for i in range(3))


def circle(r, n=40, u=0., v=0.):
    return [(u + r * math.cos(2 * math.pi * k / n), v + r * math.sin(2 * math.pi * k / n)) for k in range(n)]


def turned(put, deg, u0=0., v0=0., flat=1.):
    """The frame `put` turned in its plane about (u0, v0), squashed across by `flat` first."""
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    return lambda u, v, h: put(u0 + u * c - v * flat * s, v0 + u * s + v * flat * c, h)


def free_of(e, s, l):
    return l > 60 and not lamped(e, s, l)


def joints(e):
    return sorted({round(v, 1) for s, l in e.modules(72.) for v in (s, s + l) if 4 < v < e.len - 4})


# --- orrery: the observatory that caught it ---------------------------------------------------------------------------------------------

def deep_sky(name, power=1.7):
    """Night through a window: a violet cloud and stars."""
    m = Mat(name, (.01, .008, .02), .25, 0., spec=.6)
    cloud = mix(m, ramp(m, noise(m, .75, 5., .62, .8), .48, .80, 0, 1), (.030, .022, .085), (.42, .17, .58))
    v = m.n('ShaderNodeTexVoronoi', Scale=5.6)
    m.link(m.coords(), v.inputs['Vector'])
    sep = m.n('ShaderNodeSeparateColor')
    m.link(v.outputs['Color'], sep.inputs[0])
    k = m.n('ShaderNodeMath', operation='MULTIPLY')
    m.link(ramp(m, v.outputs[0], .05, .16, 1, 0), k.inputs[0])
    m.link(ramp(m, sep.outputs[0], .35, 1., 0, 1), k.inputs[1])
    m.link(mix(m, k.outputs[0], cloud, (.96, .92, 1.)), 'Emission Color')
    m.set('Emission Strength', power)
    return m.m


def holed(mat, e, s0, s1, z0, z1, c, zc, ring, deep=4.4):
    """A panel with an opening in it: ring [(u, v)] about (c, zc), counter-clockwise, star-shaped round its middle."""
    put, vs, n = on_face(e, c, zc), [], len(ring)
    edge = []
    for u, v in ring:  # where the ray through each point leaves the panel
        k = min([q for q in ((s1 - c) / u if u > 1e-6 else (s0 - c) / u if u < -1e-6 else 1e9, (z1 - zc) / v if v > 1e-6 else (z0 - zc) / v if v < -1e-6 else 1e9)])
        edge.append((u * k, v * k))
    for (u, v), (a, b) in zip(ring, edge):
        vs += [put(u, v, 0), put(a, b, 0), put(u, v, -deep)]
    B.put(mat, vs, [f for k in range(n) for f in ((3 * k, 3 * k + 1, 3 * ((k + 1) % n) + 1, 3 * ((k + 1) % n)), (3 * k + 2, 3 * k, 3 * ((k + 1) % n), 3 * ((k + 1) % n) + 2))])
    for u, v in ((s0 - c, z0 - zc), (s1 - c, z0 - zc), (s1 - c, z1 - zc), (s0 - c, z1 - zc)):  # the corners the rays miss
        a = math.atan2(v, u)
        j = min(range(n), key=lambda q: -math.cos(math.atan2(ring[q][1], ring[q][0]) - a) + (0 if (math.atan2(ring[q][1], ring[q][0]) - a) % (2 * math.pi) > math.pi else 9))
        (p, q), (r, t) = edge[j], edge[(j + 1) % n]
        B.put(mat, [put(p, q, 0), put(u, v, 0), put(r, t, 0)], [(0, 1, 2)])


def gear(m, put, r, teeth, h0, h1, u=0., v=0., turn=0., mat=None, spokes=5):
    pts = []
    for k in range(teeth):
        for f, w in ((.89, -.30), (1., -.17), (1., .17), (.89, .30)):
            a = 2 * math.pi * (k + w) / teeth + math.radians(turn)
            pts.append((u + r * f * math.cos(a), v + r * f * math.sin(a)))
    cut(mat or m.brass, put, pts, h0, h1)
    for k in range(spokes):  # what's cut away between the spokes, faked by dark insets
        a0, a1 = 2 * math.pi * (k + .13) / spokes + math.radians(turn), 2 * math.pi * (k + .87) / spokes + math.radians(turn)
        arc = lambda f, a, b: [(u + r * f * math.cos(a + (b - a) * q / 6), v + r * f * math.sin(a + (b - a) * q / 6)) for q in range(7)]
        cut(m.dark, put, arc(.74, a0, a1) + arc(.30, a1 - .10, a0 + .10), h1, h1 + .05)
    cut(m.gilt, put, circle(r * .13, 14, u, v), h1, h1 + .8)


def dial(m, e, u, z, r, turn):
    p, put = e.at(u, 0, z), on_face(e, u, z)
    cut(m.face, put, circle(r * .92, 32), .2, .5)
    B.lathe(m.brass, p, e.n.to_3d(), [(r * .86, .6), (r * .92, 1.6), (r * 1.08, 1.6), (r * 1.16, .8), (r * 1.18, 0)], 32)
    for k in range(11):
        t = turned(put, 210 - 24 * k)
        cut(m.dark, t, [(r * .62, -.25), (r * .82, -.25), (r * .82, .25), (r * .62, .25)], .5, .6)
    t = turned(put, turn)
    cut(m.dark, t, [(-r * .22, -.55), (r * .7, 0), (-r * .22, .55)], .6, .9)
    cut(m.brass, put, circle(r * .13, 12), .6, 1.3)


def lens_disc(m, put, r, tilt=14., flat=.26):
    """The black hole, small and far off: a black ball ringed in light, its disc crossing in front."""
    t = turned(put, tilt, 0, 0, flat)
    n = len(m.bands)
    for k, mat in enumerate(m.bands):
        ringed(mat, t, r * (1.18 + 1.5 * k / n), r * (1.18 + 1.5 * (k + 1) / n), .1, 48)
    ringed(m.bands[1], put, r * 1.0, r * 1.34, .2, 40)
    ringed(m.bands[2], put, r * 1.34, r * 1.55, .15, 40)
    cut(m.void, put, circle(r, 40), .2, .3)
    ringed(m.hot, put, r * .98, r * 1.10, .35, 40)
    for k, mat in enumerate(m.bands):  # the near half, over the ball
        a, b = r * (1.18 + 1.5 * k / n), r * (1.18 + 1.5 * (k + 1) / n)
        vs = [t(q * math.cos(w), q * math.sin(w), .45) for q in (a, b) for w in (math.pi + math.pi * i / 24 for i in range(25))]
        B.put(mat, vs, [(i, 25 + i, 26 + i, i + 1) for i in range(24)])


def drawn_out(m, put):
    """A world pulled into a thread, round and down to a point of light."""
    n, pts, wide = 30, [], []
    for k in range(n + 1):
        f = k / n
        a, r = math.radians(28) - 3.9 * f, 13.5 * (1 - f) ** .8 + 1.0
        pts.append((r * math.cos(a) * 1.05, r * math.sin(a)))
        wide.append(3.4 * (1 - f) ** 1.7 + .5)
    for k in range(n):
        (a, b), (c, d) = pts[k], pts[k + 1]
        l = math.hypot(c - a, d - b) or 1
        p, q = -(d - b) / l, (c - a) / l
        w0, w1 = wide[k], wide[k + 1]
        B.put(m.bands[max(0, min(len(m.bands) - 1, int((1 - k / n) * len(m.bands) * .9)))], [put(a - p * w0, b - q * w0, .1), put(a + p * w0, b + q * w0, .1), put(c + p * w1, d + q * w1, .1), put(c - p * w1, d - q * w1, .1)], [(0, 3, 2, 1)])
    x, y = pts[0]
    blob(m.world, put, (x + 1.5, y + 1.2, .1), (5.6, 5.6, 2.6), n=22, m=7, low=0)
    cut(m.hot, put, circle(1.5, 16, *pts[-1]), .1, .3)


def porthole(m, e, c, z, r, kind, mat, s0, s1):
    holed(mat, e, s0, s1, 9, 59, c, z, circle(r, 48))
    p, put, sky = e.at(c, 0, z), on_face(e, c, z), on_face(e, c, z)
    cut(m.sky, put, circle(r + .5, 40), -4.4, -4.0)
    deep = lambda u, v, h: sky(u, v, h - 4.)
    if kind == 0:
        lens_disc(m, deep, r * .33, 10 + 12 * dice(*e.world(c), 41))
    elif kind == 1:
        drawn_out(m, deep)
    B.lathe(m.brass, p, e.n.to_3d(), [(r - 1.6, -3.6), (r - 1.4, .8), (r - .4, 2.2), (r + 1.2, 2.6), (r + 3., 2.2), (r + 3.6, 1.), (r + 3.8, 0)], 56)
    for k in range(10):
        a = 2 * math.pi * (k + .5) / 10
        B.lathe(m.gilt, put((r + 1.4) * math.cos(a), (r + 1.4) * math.sin(a), 2.4), e.n.to_3d(), [(.95, 0), (.8, .6), (.01, .8)], 8)


def ripped(m, e, c, z, mat, s0, s1, seed):
    """A panel the hole has pulled open, night behind it."""
    n = 11
    turn = [2 * math.pi * (k + .55 * (dice(seed, k, 6) - .5)) / n for k in range(n)]
    ring = [((13 + 9 * dice(seed, k, 1)) * 1.15 * math.cos(a), (11 + 8 * dice(seed, k, 1)) * math.sin(a)) for k, a in enumerate(turn)]
    holed(mat, e, s0, s1, 9, 59, c, z, ring)
    put = on_face(e, c, z)
    B.on(m.sky, e, c - 24, c + 24, -4.4, -4.1, 10, 58)
    for k in range(n):  # its edge, peeled out
        a, b = ring[k], ring[(k + 1) % n]
        B.tube(m.hem, [put(*a, .2), put(*b, .2)], .3, 4)
        if dice(seed, k, 7) < .36:
            continue
        f, h = .50 + .34 * dice(seed, k, 2), 3.4 + 3.6 * dice(seed, k, 3)
        tip = ((a[0] + b[0]) / 2 * (1.52 - f * .5), (a[1] + b[1]) / 2 * (1.52 - f * .5))
        B.put(m.torn, [put(*a, 0), put(*b, 0), put(*tip, h)], [(0, 1, 2), (0, 2, 1)])
        B.tube(m.hem, [put(*a, .2), put(*tip, h), put(*b, .2)], .28, 4)


def hoop(m, c, d, r, a0, a1, yaw, tilt=0.):
    """A stretch of the great cage standing on a wall: dark metal bound in gold, its broken ends still hot. c in Blender, d along the wall."""
    d = Vector((d.x, -d.y, 0)).normalized()
    side = Vector((-d.y, d.x, 0))
    f = d * math.cos(yaw) + side * math.sin(yaw)
    g = f.cross(Vector((0, 0, 1)))
    up = Vector((0, 0, 1)) * math.cos(tilt) + g * math.sin(tilt)
    n = max(6, int((a1 - a0) / .12))
    way = lambda q, k, o: c + (f * math.cos(q) + up * math.sin(q)) * (r + k) * U + g * o * U
    ang = [a0 + (a1 - a0) * k / n for k in range(n + 1)]
    vs = [way(q, k, o) for q in ang for k, o in ((-1.5, -2.6), (-1.5, 2.6), (1.3, 2.6), (1.3, -2.6))]
    B.put(m.metal, vs, [(4 * k + j, 4 * k + (j + 1) % 4, 4 * k + 4 + (j + 1) % 4, 4 * k + 4 + j) for k in range(n) for j in range(4)] + [(3, 2, 1, 0), tuple(range(4 * n, 4 * n + 4))])
    for o in (-2.7, 2.7):
        B.tube(m.gilt, [way(q, 1.4, o) for q in ang], .75, 6)
    for q, end in ((ang[0], a0 > .05), (ang[-1], a1 < math.pi - .05)):
        if end:
            blob(m.ember, lambda u, v, h, q=q: way(q + v * .012, u, h), (0, 0, 0), (1.7, 2.2, 2.8), n=10, m=6, low=-1)


def orrery():
    from types import SimpleNamespace
    m = SimpleNamespace()
    walls = [painted('Enamel %d' % k, c, .34, .25, .06, (.40, .34, .52)) for k, c in enumerate(((.200, .172, .335), (.235, .205, .385), (.170, .146, .290)))]
    m.dark, m.metal = painted('Night iron', (.070, .062, .105), .42, .6, .06, (.24, .21, .32)), painted('Cage metal', (.185, .160, .285), .34, .8, .08, (.42, .38, .56))
    lid = [painted('Lead roof %d' % k, c, .52, .35, .08, (.32, .29, .42)) for k, c in enumerate(((.165, .148, .255), (.190, .170, .290)))]
    m.brass, m.gilt = painted('Brass', (.60, .425, .215), .32, .8, .08, (.32, .24, .17)), painted('Gilt', (.80, .60, .30), .28, .85, .03)
    m.old = painted('Brass inlay', (.40, .305, .205), .40, .65, .14, (.17, .15, .18))
    m.sky, m.void = deep_sky('Deep sky'), Mat('Void', (.002, .001, .004), .4).m
    m.bands = [glow('Disc %d' % k, heat(.06 + .15 * k), (3.6, 2.7, 1.9, 1.3, .8)[k]) for k in range(5)]
    m.hot, m.ember = glow('Ring of light', (1., .94, .84), 7.), glow('Hot metal', (1., .52, .42), 7.)
    m.world, m.face = Mat('Lost world', (.42, .50, .72), .8).m, Mat('Dial face', (.86, .78, .64), .5).set('Emission Color', (*lin((1., .82, .60)), 1)).set('Emission Strength', .55).m
    m.torn, m.hem = painted('Torn enamel', (.150, .128, .245), .42, .5, .1, (.32, .28, .42)), Mat('Torn edge', (.46, .38, .56), .35, .9).m
    bulb, red = glow('Lamp globe', (1., .80, .60), 20.), glow('Red', RED, 14.)

    for pts, hole in LOOPS:
        B.sweep(m.dark, pts, [(-4.6, -10), (-4.6, 64)])
        B.sweep(m.dark, pts, [(2.6, -10), (2.6, 5.), (1.8, 6.4), (-4.6, 6.4)])
        B.sweep(m.brass, pts, [(-4.6, 6.4), (.9, 6.4), (1.5, 7.2), (.9, 8.2), (-4.6, 8.6)])
        B.sweep(m.brass, pts, [(-4.6, 58.8), (1.2, 58.8), (2., 59.8), (1.2, 60.8)])
        B.sweep(m.metal, pts, [(1.2, 60.8), (2.6, 62.4), (2.6, 69.6), (1.4, 71.4)])
        B.sweep(m.gilt, pts, [(2.6, 65.2), (3.1, 65.2), (3.1, 66.4), (2.6, 66.4)])
        B.sweep(m.brass, pts, [(1.4, 71.4), (.6, 72.2), (-1.4, 72.2), (-2., 71.2)])
    B.fill(m.dark, LOOPS, -2., 71.)
    for e in SHORT:
        slab(walls[2], e, 0, e.len, 8, 59)
    count = 0
    for e in SEAMS:
        for a, b in pads(e):
            slab(walls[2], e, a, b, 8, 59)
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid, seed = dice(x, y, 3), s + l / 2, int(x * 3 + y)
            wall = walls[int(dice(x, y, 4) * 3)]
            free = free_of(e, s, l)
            count += 1
            if free and r < .46:
                porthole(m, e, mid, 34, 19.5, 0 if r < .22 else 1 if r < .36 else 2, wall, s, s + l)
                p = e.at(mid, 6, 36)
                spot(p, p + e.n.to_3d() + Vector((0, 0, -1.05)), VIOLET, 120, 130, .35, 1.)
                for u in (-31, 31):  # its latches
                    B.on(m.brass, e, mid + u - 1.6, mid + u + 1.6, 0, 1.4, 26, 42, .5)
            elif free and r < .56:
                ripped(m, e, mid, 34, wall, s, s + l, seed)
                p = e.at(mid, 6, 36)
                spot(p, p + e.n.to_3d() + Vector((0, 0, -1.05)), VIOLET, 90, 130, .35, 1.)
            elif free and r < .74:  # clockwork, open to see
                B.on(m.dark, e, s, s + l, -4.4, -3.6, 9, 59)
                for a, b, c, d in ((s, s + 5, 9, 59), (s + l - 5, s + l, 9, 59), (s + 5, s + l - 5, 9, 13), (s + 5, s + l - 5, 55, 59)):
                    B.on(wall, e, a, b, -4.4, 0, c, d, .3)
                put = on_face(e, mid, 34)
                gear(m, put, 18.5, 22, -3., -1.4, -9, -1, 4, m.brass, 6)
                gear(m, put, 11., 13, -2.6, -.6, 17.3, 8.5, 9, m.gilt, 4)
                gear(m, put, 8.6, 10, -3.2, -1.8, 19.5, -11.4, 2, m.old, 4)
            else:
                slab(wall, e, s, s + l, 8, 59)
                for a, b, c, d in ((s + 5, s + l - 5, 13, 13.8), (s + 5, s + l - 5, 54.2, 55), (s + 5, s + 5.8, 13, 55), (s + l - 5.8, s + l - 5, 13, 55)):
                    B.on(m.old, e, a, b, 0, .5, c, d)
                if free and r > .86:  # three dials
                    for q, (u, z, w) in enumerate(((-17, 34, 7.6), (3, 34, 10.4), (22, 34, 6.4))):
                        dial(m, e, mid + u, z, w, 200 - 230 * dice(x + q, y, 9))
        for s in joints(e):  # ribs on the joints
            B.on(m.metal, e, s - 3.2, s + 3.2, -1, 2., 8, 59, .6)
            B.on(m.gilt, e, s - .5, s + .5, 1.9, 2.6, 11, 56)
            for z in (12.5, 54.5):
                B.lathe(m.gilt, e.at(s, 2., z), e.n.to_3d(), [(1.7, 0), (1.5, .8), (.01, 1.1)], 10)
    for e, s in LAMPS:  # a lit globe in two brass hoops
        B.on(m.brass, e, s - 2.4, s + 2.4, 0, 2.9, 28, 44, .7)
        B.tube(m.brass, [e.at(s, 1.4, 31), e.at(s, 5, 28.6), e.at(s, 9.4, 30), e.at(s, 10, 33.6)], .8, 7)
        p = e.at(s, 10, 41)
        B.lathe(bulb, p, (0, 0, 1), [(4.1 * math.sin(math.pi * k / 10), -4.1 * math.cos(math.pi * k / 10)) for k in range(11)], 18)
        for t in ((.5, .2, 1), (-.75, .1, .7), (.05, 1, .25)):
            axis = Vector(t).normalized()
            B.lathe(m.gilt, p, axis, [(6.4, -.6), (7.2, -.6), (7.2, .6), (6.4, .6), (6.4, -.6)], 28)
        q = e.at(s, 16, 52)
        spot(q, q + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (1., .74, .52), 170, 150, .2, 1.)

    # the tops: lead plates; gears lying in a brass rack down the long walls; what's left of the cage along the rim
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        B.box(lid[int(dice(x0, y0, 21) * 2)], x0 + 2.4, y0 + 2.4, 69, x1 - 2.4, y1 - 2.4, 71.9 + .3 * dice(x0, y0, 22), .6)
    k0 = 0
    for p, q, d, n, rim in tops():
        long = (q - p).length
        if rim:
            for k in range(int(long / 108) + 1):
                c = p + d * min(k * 108 + 18, long)
                r, base = dice(c.x, c.y, 31), at(c.x, c.y, 70)
                if k % 2:
                    hoop(m, base, d, 32, .0, 1.75 + .5 * r, .22)
                    hoop(m, base, d, 23, .55, math.pi, -.55, .25)
                else:
                    hoop(m, base, d, 28, 1.25 - .3 * r, math.pi, -.3)
                for f in (-25, 25):
                    B.box(m.dark, c.x + d.x * f - 5, c.y + d.y * f - 5, 71, c.x + d.x * f + 5, c.y + d.y * f + 5, 74.4, .8, m.brass)
            for o in (-9, 9):
                u, v = p + n * o, q + n * o
                B.tube(m.brass, [at(u.x, u.y, 73), at(v.x, v.y, 73)], .8, 6)
            continue
        a, b = p + d * 12, q - d * 12
        run = (b - a).length
        u, v = a - n * 8.4, b - n * 8.4
        B.box(m.brass, min(u.x, v.x) - 1.2, min(u.y, v.y) - 1.2, 71.6, max(u.x, v.x) + 1.2, max(u.y, v.y) + 1.2, 73., .3)
        for k in range(int(run / 4.4)):  # the rack's teeth
            c = u + d * (k * 4.4 + 2) + n * 2.
            B.box(m.brass, c.x - 1., c.y - 1., 71.6, c.x + 1., c.y + 1., 72.9)
        for k in range(int(run / 54) + 1):
            c = a + d * min(k * 54 + 6, run)
            k0 += 1
            big = k % 2 == 0
            c = c + n * (2.6 if big else 1.)
            gear(m, on_top(c.x, c.y, 72), 9.6 if big else 6.4, 14 if big else 10, 0, 1.7 if big else 1.2, 0, 0, 40 * dice(c.x, c.y, 5), m.gilt if big else m.brass, 5 if big else 4)

    # the floor: dark plates; the great dial in brass in the middle
    plates = [concrete('Night slate %d' % k, c, .12, .35, .6) for k, c in enumerate(((.142, .134, .184), (.165, .156, .210), (.122, .115, .160)))]
    joint = Mat('Joint', (.048, .043, .066), .9).m
    B.box(joint, -120, -20, -4, 1720, 920, -.5)
    for x, y in TILES + [(782, y) for y in range(18, 882, 72)]:
        w, r = 36 if x == 782 else 72, dice(x, y)
        near = math.hypot(x + w / 2 - 800, y + 36 - 450) < 130
        for a, b, c, f in ([(0, 0, w, 72)] if r < .62 or near or w < 72 else [(0, 0, 36, 72), (36, 0, 72, 72)] if r < .8 else [(0, 0, 72, 36), (0, 36, 72, 72)]):
            B.box(plates[int(dice(x + a, y + b, 3) * 3)], x + a + .5, y + b + .5, -4, x + c - .5, y + f - .5, 0, .7)
        if w == 72 and not near and dice(x, y, 5) < .20:  # a compass circle, worn
            put = on_top(x + 36, y + 36, 0)
            ringed(m.old, put, 22, 22.7, .07, 56)
            ringed(m.old, put, 14, 14.5, .07, 40)
            for k in range(24):
                t = turned(put, 15 * k)
                cut(m.old, t, [(22.7, -.25), (25.6 if k % 6 else 29, -.25), (25.6 if k % 6 else 29, .25), (22.7, .25)], 0, .07)
    mid = on_top(800, 450, 0)
    for r0, r1 in ((104, 107), (92, 93), (60, 61.4), (24, 25.6)):
        ringed(m.old, mid, r0, r1, .09, 110)
    for k in range(72):
        t = turned(mid, 5 * k)
        a = 95.5 if k % 6 else 93
        cut(m.old, t, [(a, -.4), (104, -.4), (104, .4), (a, .4)], 0, .09)
    for k in range(3):  # three arms falling in
        for w, r0, r1 in ((.34, 60, 26), (.10, 92, 60)):
            n = 20
            pts = [(r0 + (r1 - r0) * i / n, 2 * math.pi * k / 3 + 1.9 * (i / n) + (.0 if r0 == 60 else -1.2)) for i in range(n + 1)]
            wide = lambda i: w * math.sin(math.pi * (i / n) ** .8) + .012
            line = [(r * math.cos(a + wide(i)), r * math.sin(a + wide(i))) for i, (r, a) in enumerate(pts)] + [(r * math.cos(a - wide(i)), r * math.sin(a - wide(i))) for i, (r, a) in reversed(list(enumerate(pts)))]
            cut(m.old, mid, line, 0, .09)

    for p in D['props']:  # instrument cases
        x, y = p['pos']
        h, z = p['hw'] - .8, 34
        pts, sides = around(x, y, h)
        B.box(walls[2], x - h + 1.4, y - h + 1.4, .5, x + h - 1.4, y + h - 1.4, z - 1.2, .8)
        for e in sides:
            for s in (0, 2 * h - 4):
                B.on(m.brass, e, s, s + 4, -2.6, 0, 0, z, .6)
            for z0, z1 in ((0, 3.6), (z - 3.6, z)):
                B.on(m.brass, e, 0, 2 * h, -2.6, 0, z0, z1, .6)
            if e.faces_you:
                dial(m, Edge(e.a - e.n * 1.4, e.a + e.t * e.len - e.n * 1.4), h, z / 2, 7.4, 200 - 230 * dice(x, y, 9))
        put = on_top(x, y, z - 1.2)
        ringed(m.gilt, put, 15, 16.6, .3, 44)
        for q in (20, 80, 140):
            ringed(m.brass, turned(put, q, 0, 0, .36), 13.4, 15, .4, 44)
        cut(m.gilt, put, circle(3.6, 20), 0, 1.)
    turret_mounts(m.dark, m.brass, red)
    beyond((.018, .015, .030), (.6, .4, 1.), bright=.0)
    world((.46, .42, .74), .72)
    key((1., .90, .90), 3.7, 3.)
    return .45


# --- torn: a world coming apart ----------------------------------------------------------------------------------------------------------

def parted(poly, p, a):
    """A convex shape cut in two by the line through p at angle a."""
    dx, dy = math.cos(a), math.sin(a)
    side = lambda q: dx * (q[1] - p[1]) - dy * (q[0] - p[0])
    out = []
    for f in (1, -1):
        part = []
        for q, r in zip(poly, poly[1:] + poly[:1]):
            s, t = side(q) * f, side(r) * f
            if s >= 0:
                part.append(q)
            if s * t < 0:
                k = s / (s - t)
                part.append((q[0] + (r[0] - q[0]) * k, q[1] + (r[1] - q[1]) * k))
        out.append(part)
    return [q for q in out if len(q) > 2]


def area(poly):
    return .5 * sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(poly, poly[1:] + poly[:1]))


def shards(poly, n, seed):
    """A convex shape broken into n, the biggest piece breaking each time, across its length."""
    out = [poly]
    for k in range(n - 1):
        out.sort(key=area)
        q = out.pop()
        cu, cv = sum(p[0] for p in q) / len(q), sum(p[1] for p in q) / len(q)
        w, h = (max(p[i] for p in q) - min(p[i] for p in q) for i in (0, 1))
        f = .34 * (dice(seed, k, 51) - .5)
        way = (math.pi / 2 if w > h else 0.) + 1.15 * (dice(seed, k, 52) - .5)
        out += parted(q, (cu + (w * f if w > h else 0), cv + (0 if w > h else h * f)), way)
    return out


def inset(poly, g):
    for (a, b), (c, d) in list(zip(poly, poly[1:] + poly[:1])):
        l = math.hypot(c - a, d - b)
        if l < 1e-6:
            continue
        nx, ny = -(d - b) / l, (c - a) / l
        part = []
        side = lambda q: (q[0] - a) * nx + (q[1] - b) * ny - g
        for q, r in zip(poly, poly[1:] + poly[:1]):
            s, t = side(q), side(r)
            if s >= 0:
                part.append(q)
            if s * t < 0:
                k = s / (s - t)
                part.append((q[0] + (r[0] - q[0]) * k, q[1] + (r[1] - q[1]) * k))
        poly = part
        if len(poly) < 3:
            return []
    return poly


def rock(mat, edge, put, poly, h0, h1, gap=.7, bevel=1.2, tip=(0., 0.)):
    """One piece of broken stone: its face at h1, tipped by `tip` a unit, its edges chipped."""
    rim = inset(poly, gap)
    if len(rim) < 3 or area(rim) < 3:
        return
    top = inset(rim, bevel)
    if len(top) != len(rim) or area(top) < 1:
        c = (sum(p[0] for p in rim) / len(rim), sum(p[1] for p in rim) / len(rim))
        top = [(p[0] + (c[0] - p[0]) * .22, p[1] + (c[1] - p[1]) * .22) for p in rim]
    mu, mv, n = sum(p[0] for p in rim) / len(rim), sum(p[1] for p in rim) / len(rim), len(rim)
    lift = lambda u, v: (u - mu) * tip[0] + (v - mv) * tip[1]
    vs = [put(u, v, h0) for u, v in rim] + [put(u, v, h1 - bevel * .8 + lift(u, v)) for u, v in rim]
    B.put(mat, vs, [(k, (k + 1) % n, n + (k + 1) % n, n + k) for k in range(n)])
    vs = [put(u, v, h1 - bevel * .8 + lift(u, v)) for u, v in rim] + [put(u, v, h1 + lift(u, v)) for u, v in top]
    B.put(edge, vs, [(k, (k + 1) % n, n + (k + 1) % n, n + k) for k in range(n)])
    B.put(mat, vs[n:], [tuple(range(n))])


HULLS = {}


def boulder(mat, p, size, seed, stretch=(1., 1., 1.), turn=0.):
    """A loose rock round p (Blender)."""
    k = seed % 9
    if k not in HULLS:
        bm = bmesh.new()
        for i in range(17):
            z = 1 - 2 * (i + .5) / 17
            a, r = i * 2.399 + dice(k, i, 1), math.sqrt(1 - z * z)
            f = .74 + .40 * dice(k, i, 2)
            bm.verts.new((r * math.cos(a) * f, r * math.sin(a) * f, z * f))
        bmesh.ops.convex_hull(bm, input=bm.verts)
        bm.verts.ensure_lookup_table()
        bm.verts.index_update()
        HULLS[k] = [v.co.copy() for v in bm.verts], [tuple(v.index for v in f.verts) for f in bm.faces]
        bm.free()
    vs, fs = HULLS[k]
    M = Matrix.Rotation(turn, 3, 'Z') @ Matrix.Diagonal(Vector(stretch)) @ Matrix.Rotation(6.28 * dice(seed, 3, 3), 3, Vector((dice(seed, 4, 4) - .5, dice(seed, 5, 4) - .5, .3)).normalized())
    B.put(mat, [p + (M @ v) * size * U for v in vs], fs)


def spire(mat, edge, x, y, z, high, wide, lean, seed):
    """A tall splinter of the ground, leaning along x by `lean`; gives its tip (Blender)."""
    n = 6
    ring = lambda f, h, s: [at(x + lean * h / high + wide * f * math.cos(2 * math.pi * (k + dice(seed, k, 8) * .5) / n) * (.8 + .5 * dice(seed, k, 9)), y + .62 * wide * f * math.sin(2 * math.pi * (k + dice(seed, k, 8) * .5) / n), z + h + s * (dice(seed, k, 7) - .5) * high * .16) for k in range(n)]
    a, b, c = ring(1., 0, 0), ring(.80, high * .5, 1), ring(.34, high * .86, 1)
    tip = at(x + lean * 1.04, y, z + high)
    vs = a + b + c + [tip]
    B.put(mat, vs, [(k, (k + 1) % n, n + (k + 1) % n, n + k) for k in range(n)])
    B.put(edge, vs, [(n + k, n + (k + 1) % n, 2 * n + (k + 1) % n, 2 * n + k) for k in range(n)] + [(2 * n + k, 2 * n + (k + 1) % n, 3 * n) for k in range(n)])
    return tip


def strata(name, dark, mid, pale):
    """Rock laid down in layers."""
    m = Mat(name, mid, .84, 0., spec=.3)
    p = m.n('ShaderNodeMapping')
    p.inputs['Scale'].default_value = (.35, .35, 3.4)
    m.link(m.coords(), p.inputs[0])
    f = m.n('ShaderNodeTexNoise', Scale=1.5, Detail=5., Roughness=.62, Distortion=.35)
    m.link(p.outputs[0], f.inputs['Vector'])
    c = mix(m, ramp(m, f.outputs[0], .34, .50, 0, 1), dark, mid)
    c = mix(m, ramp(m, f.outputs[0], .52, .66, 0, 1), c, pale)
    fine = noise(m, 7., 6., .7)
    m.link(mix(m, ramp(m, fine, .55, .78, 0, .5), c, dark), 'Base Color')
    bump(m, (f.outputs[0], .45, .03), (fine, .40, .02), (noise(m, 1.9, 4.), .30, .05))
    return m.m


def rift(name, k0, k1, power, low=.18):
    """The light down a crack, uneven along it."""
    m = Mat(name, (.02, .01, .03), .9)
    f = noise(m, 1.1, 3.)
    m.link(mix(m, ramp(m, f, .36, .64, 0, 1), heat(k0), heat(k1)), 'Emission Color')
    m.link(ramp(m, f, .30, .64, power, power * low), 'Emission Strength')
    return m.m


def pull(x, y):
    """Which way the middle lies, and how near it is (1 there, 0 at the rim)."""
    d = Vector((800 - x, 450 - y))
    return d.normalized() if d.length > 1 else Vector((0, 0)), max(0., 1 - math.hypot(d.x / 900, d.y / 520))


def blades(mats, x, y, z, n, w, h, seed, long=(4., 8.)):
    """Grass on a patch w by h round (x, y), all of it blown to the middle."""
    to, near = pull(x, y)
    for k in range(n):
        a, b = x + w * (dice(seed, k, 101) - .5), y + h * (dice(seed, k, 102) - .5)
        l = long[0] + (long[1] - long[0]) * dice(seed, k, 103)
        lean = l * (.45 + .5 * near + .3 * (dice(seed, k, 104) - .5))
        u, v = to.x * lean + 1.6 * (dice(seed, k, 105) - .5), to.y * lean + 1.6 * (dice(seed, k, 106) - .5)
        q = Vector((-v, u)).normalized() * .55 if abs(u) + abs(v) > 1e-6 else Vector((.55, 0))
        m = mats[int(dice(seed, k, 107) * len(mats))]
        B.put(m, [at(a - q.x, b - q.y, z), at(a + q.x, b + q.y, z), at(a + u * .45 + q.x * .8, b + v * .45 + q.y * .8, z + l * .62), at(a + u * .45 - q.x * .8, b + v * .45 - q.y * .8, z + l * .62), at(a + u, b + v, z + l * .86)], [(0, 1, 2, 3), (3, 2, 4)])


def tree(bark, x, y, z, high, seed):
    """A bare tree, bent to the middle and streaming from its tips."""
    to, near = pull(x, y)
    rnd = lambda k, q: dice(seed, k, q) - .5

    def limb(p, d, long, fat, depth, k):
        path, wide = [p], [fat]
        for i in range(5):
            d = (d + Vector((to.x, -to.y, 0)) * (.20 + .10 * depth) + Vector((rnd(k + i, 111), rnd(k + i, 112), rnd(k + i, 113))) * .30).normalized()
            path.append(path[-1] + d * long / 5 * U)
            wide.append(fat * (1 - .15 * (i + 1)))
        string(bark, path, wide, 7 if depth == 0 else 5)
        if depth < 2:
            for q in range(4 if depth == 0 else 3):
                i = 2 + q % 4 if depth == 0 else 2 + q
                a = 6.28 * dice(seed, k * 7 + q, 114)
                limb(path[min(i, 5)], (d + Vector((math.cos(a), math.sin(a), .5)) * .75).normalized(), long * (.62 - .06 * q), wide[min(i, 5)] * .62, depth + 1, k * 5 + q + 3)
    limb(at(x, y, z), Vector((0, 0, 1)), high, 3., 0, 1)
    for k in range(5):
        a = 2 * math.pi * k / 5 + rnd(k, 115)
        string(bark, [at(x, y, z + 3), at(x + 4 * math.cos(a), y + 4 * math.sin(a), z + .8), at(x + 8 * math.cos(a), y + 8 * math.sin(a), z - .6)], [1.5, 1., .3], 5)


def torn():
    stone = [strata('Rock %d' % k, *c) for k, c in enumerate((((.200, .165, .260), (.330, .280, .400), (.480, .420, .545)), ((.215, .180, .270), (.375, .320, .440), (.520, .455, .575)), ((.165, .138, .225), (.280, .238, .350), (.415, .360, .480))))]
    chip = concrete('Broken edge', (.430, .375, .490), stain=.4, rough=.8)
    soil, soil2 = concrete('Soil', (.130, .098, .128), stain=.6, rough=.95), concrete('Soil, paler', (.180, .138, .165), stain=.6, rough=.95)
    turf = [concrete('Turf %d' % k, c, stain=.55, rough=.95) for k, c in enumerate(((.150, .275, .275), (.165, .305, .292), (.135, .245, .258)))]
    grass = [Mat('Grass %d' % k, c, .8, spec=.2).m for k, c in enumerate(((.195, .385, .355), (.155, .320, .315), (.270, .455, .400), (.350, .440, .440)))]
    near, mid_, far = rift('Rift, near', .02, .30, 7.5, .45), rift('Rift', .14, .44, 6., .40), rift('Rift, far', .28, .58, 5., .40)
    faint, dead = rift('Rift, faint', .42, .74, .62, .1), Mat('Crack', (.030, .024, .044), .95).m
    shard_, band = pane_like('Violet crystal', (.46, .27, .95), .62), glow('Band of force', (.62, .36, 1.), 1.5)
    red, iron = glow('Red', RED, 14.), painted('Black iron', (.075, .070, .095), .42, .7, .08, (.25, .22, .28))
    bark = concrete('Dead bark', (.470, .415, .480), stain=.6, rough=.9)

    def light_at(x, y):
        k = pull(x, y)[1]
        return near if k > .62 else mid_ if k > .32 else far

    for pts, hole in LOOPS:
        B.sweep(dead, pts, [(-6.4, -10), (-6.4, 64)])
        B.sweep(soil, pts, [(3., -10), (2.6, 2.), (1., 4.4), (-6.4, 5.6)])
        moulding(soil, pts, [(-6.4, 55), (-.6, 56.2), (1.2, 59), (1.8, 64), (1., 68)], 2.6, 6.)
        moulding(turf[0], pts, [(.6, 63.6), (3.2, 62.4), (4.4, 64.6), (3.8, 68.2), (1.6, 70.8), (-5., 71.6)], 3.4, 5.)
    B.fill(turf[1], LOOPS, -4., 71.2)

    def wall(e, a, b, n, seed):
        for k, q in enumerate(shards([(a, 3.6), (b, 3.6), (b, 57.5), (a, 57.5)], n, seed)):
            rock(stone[int(dice(seed, k, 2) * 3)], chip, lambda u, v, h: e.at(u, h, v), q, -6, -.8 + 4.6 * dice(seed, k, 3), .45, 1.5, (.13 * (dice(seed, k, 4) - .5), .13 * (dice(seed, k, 5) - .5)))
    for e in SHORT:
        wall(e, 0, e.len, 3, int(e.world(0)[0] * 7 + e.world(0)[1]))
    for e in SEAMS:
        for a, b in pads(e):
            if b - a > 3:
                wall(e, a, b, 2, int(e.world(a)[0] * 5 + e.world(a)[1]))
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid, seed = dice(x, y, 3), s + l / 2, int(x * 7 + y * 3)
            if free_of(e, s, l) and r < .40:  # burst open, its pieces hanging in the light
                B.on(light_at(x, y), e, s + 2, s + l - 2, -6.3, -5.8, 5, 57)
                for k, q in enumerate(shards([(s, 3.6), (s + l, 3.6), (s + l, 57.5), (s, 57.5)], 12, seed)):
                    cu, cv = sum(p[0] for p in q) / len(q) - mid, sum(p[1] for p in q) / len(q) - 31
                    f = max(0., 1 - math.hypot(cu / 33, cv / 27)) ** .8
                    out = 1.8 * f
                    rock(stone[int(dice(seed, k, 2) * 3)], chip, lambda u, v, h: e.at(u, h, v), [(u + cu * .05 * out, v + cv * .05 * out) for u, v in q], -6 + 5.4 * f, .2 + 6.4 * f + 1.4 * dice(seed, k, 3), .7 + 3.1 * f, 1.4,
                         (.16 * (dice(seed, k, 4) - .5) * (1 + 3 * f), .16 * (dice(seed, k, 5) - .5) * (1 + 3 * f)))
                p = e.at(mid, 8, 34)
                spot(p, p + e.n.to_3d() + Vector((0, 0, -1.05)), heat(.22 + .5 * (1 - pull(x, y)[1])), 210, 140, .35, 1.)
            else:
                wall(e, s, s + l, 6 if l > 60 else 4, seed)
            if e.faces_you:  # roots hanging out of the soil
                for q in range(int(l / 7)):
                    u, z, long = s + l * dice(seed, q, 91), 58 + 5 * dice(seed, q, 92), 5 + 12 * dice(seed, q, 93)
                    w = 5 * (dice(seed, q, 94) - .5)
                    string(bark, [e.at(u, 1., z), e.at(u + w * .4, 3.4, z - long * .4), e.at(u + w, 2.6 + 2 * dice(seed, q, 95), z - long)], [.62, .45, .14], 4)
        n = int(e.len / 1.5)
        for k in range(n):  # grass over the edge
            u, seed = e.len * (k + .5) / n, int(e.a.x * 3 + e.a.y * 5 + k)
            f, w = 4 + 5.5 * dice(seed, 1, 96), 2.6 * (dice(seed, 2, 97) - .5)
            B.put(grass[int(dice(seed, 3, 98) * 4)], [e.at(u - .7, 3.6, 67.5), e.at(u + .7, 3.6, 67.5), e.at(u + w + .3, 5.4, 67 - f * .5), e.at(u + w * 1.5, 5. , 67 - f)], [(0, 3, 2, 1), (0, 1, 2, 3)])
    for k, (e, s) in enumerate(LAMPS):  # crystals grown out of a crack
        x, y = e.world(s)
        for q in range(7):
            a = (-.9 + .30 * q) + .5 * (dice(x, q, 2) - .5)
            size = 11 + 21 * dice(y + x * 2, q, 3) * (1 - .10 * abs(q - 3))
            d = (e.t.to_3d() * math.sin(a) + Vector((0, 0, 1)) * math.cos(a) + e.n.to_3d() * .36).normalized()
            B.lathe(shard_, e.at(s + 3. * (q - 3), .4, 21), d, [(1.7 + size * .05, -3), (2.1 + size * .07, size * .70), (.01, size)], 6)
        for q in range(5):
            boulder(stone[q % 3], e.at(s - 11 + 5.5 * q, 1.6, 18 + 2.4 * dice(x, q, 6)), 3.8 + 1.8 * dice(y, q, 7), int(x + q * 5))
        q = e.at(s, 15, 50)
        spot(q, q + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (.66, .52, 1.), 230, 150, .2, 1.)

    # the tops: what was the ground, its grass blown to the middle, pieces of it lifting off; along the rim, bent trees and splinters
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        cx, cy, seed = (x0 + x1) / 2, (y0 + y1) / 2, i * 41 + j * 7
        blob(turf[seed % 3], on_top(cx, cy, 70), (4 * (dice(seed, 1, 21) - .5), 4 * (dice(seed, 2, 21) - .5), 0), (19, 18, 2.2 + 1.6 * dice(seed, 3, 21)), 40 * dice(seed, 4, 21), 14, 5, 0)
        r = dice(i, j, 24)
        blades(grass, cx, cy, 71.4, 70 if r > .3 else 40, 36, 36, seed)
        if r < .30:  # a bare patch and stones
            blob(soil2, on_top(cx, cy, 71), (0, 0, 0), (12, 9, 2.4), 90 * r, 14, 4, 0)
            for k in range(3):
                boulder(stone[k], at(cx + 14 * (dice(seed, k, 25) - .5), cy + 12 * (dice(seed, k, 26) - .5), 73.6), 2.2 + 2.4 * dice(seed, k, 27), seed + k, (1.2, 1., .75))
        elif r > .87:  # a sod torn off, crumbling as it goes
            to, k_ = pull(cx, cy)
            p = at(cx, cy, 85)
            boulder(soil2, p, 9., seed, (1.2, 1., .75))
            blob(turf[1], on_top(cx, cy, 87.6), (0, 0, 0), (10.4, 9., 2.6), 0, 12, 4, 0)
            blades(grass, cx, cy, 89, 30, 15, 13, seed + 5, (3, 6))
            for k in range(5):
                boulder(soil if k % 2 else stone[1], at(cx + to.x * (13 + 6 * k) + 5 * (dice(seed, k, 28) - .5), cy + to.y * (13 + 6 * k) + 5 * (dice(seed, k, 29) - .5), 86 + 2. * k), (3.6, 2.9, 2.2, 1.6, 1.)[k], seed * 3 + k)
    for p, q, d, n, rim in tops():
        if not rim:
            continue
        long = (q - p).length
        for k in range(int(long / 48) + 1):
            c = p + d * (k * 48 + 14 * (dice(k, p.y, 71) - .5))
            seed = int(k * 13 + p.x + p.y * 3)
            to, _ = pull(c.x, c.y)
            if k % 3 == 1:
                tree(bark, c.x, c.y, 71, 34 + 8 * dice(seed, 1, 72), seed)
                continue
            for w in range(3):
                high = (40, 22, 13)[w] * (.8 + .5 * dice(seed, w, 72))
                tip = spire(stone[(seed + w) % 3], chip, c.x + (0, 11, -10)[w], c.y + (0, 3, 2)[w], 69, high, (8.5, 6, 5)[w], to.x * high * .62, seed + w)
                if w == 0:
                    for g in range(4):  # what has come off its tip
                        boulder(stone[(seed + g) % 3], tip + Vector((to.x * (6 + 6.4 * g), 4 * (dice(seed, g, 74) - .5), 2.6 + 2.4 * g)) * U, (3.1, 2.3, 1.6, 1.)[g], seed + g)

    # the floor: slabs cracked across, the cracks dark; round the middle they run in, a little light left in them
    base = Mat('Under the floor', (.030, .026, .042), .95).m
    slabs = [concrete('Basalt %d' % k, c, .06, .45, .74) for k, c in enumerate(((.150, .142, .180), (.174, .165, .206), (.128, .120, .156)))]
    worn = concrete('Basalt edge', (.215, .204, .250), 0., .4, .7)
    B.box(base, -120, -20, -4, 1720, 920, -1.6)
    for x, y in TILES + [(782, y) for y in range(18, 882, 72)]:
        w, seed = 36 if x == 782 else 72, int(x * 5 + y * 11)
        put = on_top(x + w / 2, y + 36, 0)
        for k, q in enumerate(shards([(-w / 2, -36), (w / 2, -36), (w / 2, 36), (-w / 2, 36)], (1 if w < 72 else 2) + int(dice(x, y, 81) * 3), seed)):
            rock(slabs[int(dice(seed, k, 2) * 3)], worn, put, q, -3, -.35 * dice(seed, k, 3), .45, .5)
    mid = on_top(800, 450, 0)
    ringed(faint, mid, .01, 106, .06, 90)
    twist = lambda r: 1.25 * (1 - r / 106) ** 1.5
    for r0, r1, n in ((71, 105, 15), (41, 70, 11), (15, 40, 7), (0, 14, 1)):
        for k in range(n):
            a0, a1 = 2 * math.pi * k / n + r0, 2 * math.pi * (k + 1) / n + r0
            if n == 1:
                line = circle(r1, 24)
            else:
                g, h_ = 1.1 / r1, 1.1 / r0
                line = [(r1 * math.cos(a0 + g + (a1 - a0 - 2 * g) * i / 8 + twist(r1)), r1 * math.sin(a0 + g + (a1 - a0 - 2 * g) * i / 8 + twist(r1))) for i in range(9)]
                line += [(r0 * math.cos(a1 - h_ - (a1 - a0 - 2 * h_) * i / 8 + twist(r0)), r0 * math.sin(a1 - h_ - (a1 - a0 - 2 * h_) * i / 8 + twist(r0))) for i in range(9)]
            cut(slabs[int(dice(k, r1, 82) * 3)], mid, line, .05, .55)

    for p in D['props']:  # blocks cut loose, a band of force round each
        x, y = p['pos']
        h, z, seed = p['hw'] - 1.4, 34, int(x * 3 + y)
        pts, sides = around(x, y, h)
        B.box(dead, x - h + 4.6, y - h + 4.6, 1, x + h - 4.6, y + h - 4.6, z - 4)
        for i, e in enumerate(sides):
            for k, q in enumerate(shards([(0, 0), (2 * h, 0), (2 * h, z), (0, z)], 4, seed + i)):
                rock(stone[int(dice(seed + i, k, 2) * 3)], chip, lambda u, v, w: e.at(u, w, v), q, -4.8, -.2 - 1.2 * dice(seed + i, k, 3), .5, 1.5)
            B.on(band, e, 0, 2 * h, 0, .7, 15.4, 17.2)
        for k, q in enumerate(shards([(-h, -h), (h, -h), (h, h), (-h, h)], 4, seed + 9)):
            rock(stone[1 if k % 2 else 0], chip, on_top(x, y, 0), q, z - 5, z - 1. + 1.4 * dice(seed, k, 3), .7, 1.4)
    turret_mounts(iron, chip, red)
    beyond((.016, .013, .026), (.6, .4, 1.), bright=.0)
    world((.46, .42, .70), .74)
    key((1., .88, .88), 4.4, 3.4)
    return .45


def pane_like(name, color, power):
    m = Mat(name, color, .18, 0., spec=.7)
    f = noise(m, 2.2, 3.)
    m.link(mix(m, ramp(m, f, .3, .7, 0, 1), tuple(v * .6 for v in color), tuple(min(1, v * 1.35) for v in color)), 'Emission Color')
    m.set('Emission Strength', power)
    return m.m


# --- collider: the machine that made it ----------------------------------------------------------------------------------------------------

def winding(mat, p, axis, r0, r1, long, turns):
    """Copper wire wound round an axis, from `long`/2 before p to as far after it."""
    step, prof = long / turns, [(r0, -long / 2)]
    for k in range(turns):
        for f in (.12, .30, .50, .70, .88):
            prof.append((r1 - (step * .5) * (1 - math.sin(math.pi * f)), -long / 2 + step * (k + f)))
    B.lathe(mat, p, axis, prof + [(r0, long / 2)], 26)


def eye(m, e, c, z):
    """A magnet seen end on: a white yoke, eight copper poles, the beam coming at you."""
    p, n, put = e.at(c, 0, z), e.n.to_3d(), on_face(e, c, z)
    cut(m.black, put, circle(24, 48), -4.4, -.4)
    B.lathe(m.white, p, n, [(19.4, -.4), (19.4, 3.), (20.4, 4.), (24.4, 4.), (25.6, 2.8), (25.6, -1)], 56)
    for k in range(8):
        t = turned(put, 45 * k + 22.5)
        cut(m.steel, t, [(8.4, -2.0), (19.6, -4.6), (19.6, 4.6), (8.4, 2.0)], -.4, 1.4)
        for q in range(5):
            u = 10. + 2. * q
            w = 2.9 + (u - 8.4) * .235
            B.tube(m.copper, [t(u, -w, .6), t(u, -w * .8, 2.8), t(u, w * .8, 2.8), t(u, w, .6)], .95, 6)
        s = turned(put, 45 * k)
        B.lathe(m.steel, s(22.4, 0, 4.), n, [(1.2, 0), (1.2, .7), (.01, .8)], 6)
    B.lathe(m.steel, p, n, [(5.4, 0), (5.4, 3.4), (6.4, 4.), (7.6, 3.4), (7.6, 0)], 28)
    cut(m.sheath, put, circle(5.5, 24), 0, 2.2)
    cut(m.beam, put, circle(3.2, 20), 2.2, 2.6)


def collider():
    from types import SimpleNamespace
    m = SimpleNamespace()
    m.white, m.pale = painted('White casing', (.60, .60, .67), .36, .15, .07, (.30, .30, .35)), painted('Casing', (.49, .49, .565), .40, .15, .08, (.27, .27, .32))
    m.steel, m.black = painted('Dark steel', (.135, .135, .170), .40, .7, .08, (.36, .36, .42)), Mat('Rubber', (.030, .029, .038), .7).m
    m.copper = painted('Copper wire', (.80, .40, .235), .27, .95, .04, (.42, .24, .17))
    m.sheath, m.beam = glow('Beam sheath', (.58, .28, 1.), 3.6), glow('Beam', (1., .80, .96), 15.)
    tube, red = clear('Beam pipe', (.90, .86, 1.), .04, .95, .4), glow('Red', RED, 14.)
    bar, led, amber = glow('Work light', (.86, .92, 1.), 13.), glow('Status light', (.35, 1., .78), 4.), glow('Amber', (1., .58, .16), 4.)
    yellow, dark_ = stencil('Hazard yellow', (.90, .64, .14), .3), Mat('Hazard black', (.035, .034, .04), .6).m
    ink = stencil('Casing print', (.16, .15, .22), .25)

    for pts, hole in LOOPS:
        B.sweep(m.black, pts, [(-4.8, -10), (-4.8, 64)])
        B.sweep(m.steel, pts, [(2.4, -10), (2.4, 5.6), (1.4, 7.), (-4.8, 7.)])
        B.sweep(m.white, pts, [(-4.8, 60.), (1.2, 60.), (2.4, 61.2), (2.4, 69.6), (1., 71.4), (-3., 71.4), (-3.4, 70.4)])
        B.sweep(m.steel, pts, [(2.4, 64.), (2.7, 64.), (2.7, 65.4), (2.4, 65.4)])
    B.fill(m.pale, LOOPS, -3.4, 70.4)
    for e in SHORT:
        slab(m.white, e, 0, e.len, 7, 60)
    for e in SEAMS:
        for a, b in pads(e):
            slab(m.pale, e, a, b, 7, 60)
        ends = e.modules(72.)
        if not ends or e.len < 60:
            slab(m.white, e, 0, e.len, 7, 60)
            hazard(e, 20, 28, .7, yellow, dark_)
            continue
        a, b = ends[0][0], ends[-1][0] + ends[-1][1]
        axis = e.t.to_3d()
        B.tube(tube, [e.at(a + 3, -.6, 33.5), e.at(b - 3, -.6, 33.5)], 5.8, 16, False)
        n = int((b - a - 6) / 5)
        wave = lambda q, f: .55 * math.sin(q * .9 + f) + .35 * math.sin(q * 2.1 + 2 * f)
        B.tube(m.sheath, [e.at(a + 3 + (b - a - 6) * q / n, -.6 + wave(q, 1), 33.5 + wave(q, 2.4)) for q in range(n + 1)], 2.4, 8, False)
        B.tube(m.beam, [e.at(a + 3 + (b - a - 6) * q / n, 1.0 + wave(q, 1), 33.9 + wave(q, 2.4)) for q in range(n + 1)], 1.15, 6, False)
        for s, l in ends:
            x, y = e.world(s + l / 2)
            r, mid = dice(x, y, 3), s + l / 2
            free = free_of(e, s, l)
            B.on(m.white, e, s + .5, s + l - .5, -4.4, 0, 7.4, 22, .7)
            B.on(m.white, e, s + .5, s + l - .5, -4.4, 0, 45, 59.6, .7)
            if free and r < .30:
                eye(m, e, mid, 33.5)
                hazard(Edge(e.a + e.t * (s + 6), e.a + e.t * (s + l - 6)), 9, 12.6, .6, yellow, dark_, 6.)
                p = e.at(mid, 9, 36)
                spot(p, p + e.n.to_3d() + Vector((0, 0, -1.05)), VIOLET, 150, 135, .35, 1.)
            else:
                B.lathe(m.steel, e.at(mid, -.6, 33.5), axis, [(5.8, -2.4), (7.2, -2.4), (7.6, -1.4), (7.6, 1.4), (7.2, 2.4), (5.8, 2.4)], 24)
                if free and r < .50:  # a cooling grille over a run of pipe
                    for q in range(9):
                        B.on(m.steel, e, s + 10 + q * 6, s + 13.4 + q * 6, -.6, .3, 10, 19.4, .3)
                    for q in range(3):
                        B.on(led if q else amber, e, s + 12 + q * 5, s + 15 + q * 5, 0, .5, 51, 53)
                elif free and r < .66:  # bolted covers
                    for u in (s + 6, s + l - 6):
                        for z in (11, 18.4, 48.6, 56):
                            B.lathe(m.steel, e.at(u, 0, z), e.n.to_3d(), [(1.2, 0), (1.2, .5), (.01, .7)], 6)
                    if e.faces_you:
                        text('SECTOR %02d' % (1 + int(dice(x, y, 5) * 24)), 8.6, ink, e.frame(mid, .15, 52.4))
                elif r < .84:
                    for q in range(3):
                        B.on(led, e, s + l - 24 + q * 5, s + l - 21 + q * 5, 0, .5, 51, 53)
                if l > 60 and r > .5:  # copper leads up into the beam's casing
                    for u in (-15, 15):
                        B.tube(m.copper, [e.at(mid + u, 1.4, 45), e.at(mid + u, 3.4, 49), e.at(mid + u, 3.4, 60), e.at(mid + u, 1, 63)], 1.1, 7)
                p = e.at(mid, 9, 34)
                if l > 60:
                    lit(p, (.62, .36, 1.), 12, .3)
        for s in [a + 7.4] + joints(e) + [b - 7.4]:  # a coil on every joint
            p = e.at(s, -.6, 33.5)
            winding(m.copper, p, axis, 6., 8.8, 9.6, 5)
            for f in (-5.6, 5.6):
                B.lathe(m.white, p + axis * f * U, axis, [(6., -.9), (9.4, -.9), (9.8, -.4), (9.8, .4), (9.4, .9), (6., .9)], 28)
            B.on(m.steel, e, s - 3.2, s + 3.2, -1, 1.4, 7.4, 24, .5)
            B.on(m.steel, e, s - 3.2, s + 3.2, -1, 1.4, 43, 59.6, .5)
    for e, s in LAMPS:  # a work light under the edge
        B.on(m.steel, e, s - 13, s + 13, 0, 4.6, 54, 59, .7)
        B.on(bar, e, s - 11.6, s + 11.6, 1.4, 4.9, 52.8, 54.4, .3)
        q = e.at(s, 14, 52)
        spot(q, q + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), COOL, 190, 150, .25, 1.)

    # the tops: plates; copper bars and cable down the long walls; magnets standing along the rim
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        r = dice(x0, y0, 21)
        B.box(m.white if r < .4 else m.pale, x0 + 1.6, y0 + 1.6, 69, x1 - 1.6, y1 - 1.6, 71.5 + .3 * r, .8)
    for p, q, d, n, rim in tops():
        long = (q - p).length
        way = Vector((d.x, -d.y, 0))
        if rim:
            for k in range(int(long / 72) + 1):
                c = p + d * min(k * 72 + 18, long)
                for f in (-15, 15):
                    u = c + d * f
                    B.box(m.white, u.x - 4.2, u.y - 4.2, 70, u.x + 4.2, u.y + 4.2, 92, 1.)
                    B.box(m.steel, u.x - 5.4, u.y - 5.4, 70, u.x + 5.4, u.y + 5.4, 74, .8)
                a, b = c - d * 19, c + d * 19
                B.box(m.white, min(a.x, b.x) - 4.4 * abs(d.y), min(a.y, b.y) - 4.4 * abs(d.x), 86, max(a.x, b.x) + 4.4 * abs(d.y), max(a.y, b.y) + 4.4 * abs(d.x), 95, 1.2)
                winding(m.copper, at(c.x, c.y, 90.5), way, 5, 7.8, 19, 8)
                B.lathe(m.sheath, at(c.x, c.y, 76), way, [(.01, -10), (1.5, -9.4), (1.5, 9.4), (.01, 10)], 10)
            for o in (-7, 7):
                u, v = p + n * o, q + n * o
                B.tube(m.black, [at(u.x, u.y, 73.4), at(v.x, v.y, 73.4)], 1.7, 8)
            continue
        a, b = p + d * 14, q - d * 14
        for o in (-6.6, -2.2, 2.2):
            u, v = a + n * o, b + n * o
            B.box(m.copper, min(u.x, v.x) - 1.4 * abs(d.y), min(u.y, v.y) - 1.4 * abs(d.x), 72.6, max(u.x, v.x) + 1.4 * abs(d.y), max(u.y, v.y) + 1.4 * abs(d.x), 75.2, .4)
        u, v = a + n * 8, b + n * 8
        B.tube(m.black, [at(u.x, u.y, 70), at(u.x, u.y, 74), at(v.x, v.y, 74), at(v.x, v.y, 70)], 2., 8)
        for k in range(int((b - a).length / 36) + 1):  # what holds them down
            c = a + d * min(k * 36 + 2, (b - a).length)
            w = (2.6, 11.5) if abs(d.x) > .5 else (11.5, 2.6)
            B.box(m.steel, c.x - w[0], c.y - w[1], 71, c.x + w[0], c.y + w[1], 76.4, .7)

    # the floor: dark plates; round the middle the field's lines, bent into it
    plates = [painted('Deck %d' % k, c, .38, .35, .05, (.27, .27, .33)) for k, c in enumerate(((.128, .128, .160), (.150, .150, .186), (.108, .108, .137)))]
    seam = Mat('Deck seam', (.035, .034, .046), .9).m
    line, paint = stencil('Field line', (.52, .47, .70), .22), stencil('Deck paint', (.46, .45, .54), .7)
    B.box(seam, -120, -20, -4, 1720, 920, -.7)
    for x, y in TILES + [(782, y) for y in range(18, 882, 72)]:
        w, r = 36 if x == 782 else 72, dice(x, y)
        near = math.hypot(x + w / 2 - 800, y + 36 - 450) < 130
        for a, b, c, f in ([(0, 0, w, 72)] if r < .74 or near or w < 72 else [(i, j, i + 36, j + 36) for i in (0, 36) for j in (0, 36)]):
            B.box(plates[int(dice(x + a, y + b, 3) * 3)], x + a + .6, y + b + .6, -4, x + c - .6, y + f - .6, 0, .7)
        if r > .5 and w == 72 and not near:
            for u in (x + 6, x + 66):
                for v in (y + 6, y + 66):
                    B.lathe(m.steel, at(u, v, 0), (0, 0, 1), [(1.5, 0), (1.5, .25), (.01, .3)], 8)
    mid, R = on_top(800, 450, 0), 100.

    def fall(u, v):
        r = math.hypot(u, v)
        if r < 1e-6:
            return 0., 0.
        k = (r / R) ** .95 if r < R else 1.
        a = .85 * (1 - min(1, r / R)) ** 2
        return k * (u * math.cos(a) - v * math.sin(a)), k * (u * math.sin(a) + v * math.cos(a))
    for flip in (0, 1):
        for i in range(-5, 6):
            c = i * 18.
            if abs(c) >= R:
                continue
            half = math.sqrt(R * R - c * c)
            pts = [fall(*((t, c) if flip else (c, t))) for t in np.linspace(-half, half, 61)]
            for (a, b), (e_, f) in zip(pts, pts[1:]):
                l = math.hypot(e_ - a, f - b) or 1e-6
                w = .52
                p, q = -(f - b) / l * w, (e_ - a) / l * w
                B.put(line, [mid(a - p, b - q, .08), mid(e_ - p, f - q, .08), mid(e_ + p, f + q, .08), mid(a + p, b + q, .08)], [(0, 1, 2, 3)])
    ringed(line, mid, 100, 101.4, .09, 110)
    ringed(paint, mid, 105, 107, .09, 110)
    for k in range(36):
        t = turned(mid, 10 * k)
        cut(paint, t, [(101.4, -.5), (105, -.5), (105, .5), (101.4, .5)], 0, .09)
    for x0, y0, x1, y1 in crate_bays():
        for a in ((x0, y0, x1, y0 + 2.6), (x0, y1 - 2.6, x1, y1), (x0, y0, x0 + 2.6, y1), (x1 - 2.6, y0, x1, y1)):
            B.box(yellow, a[0], a[1], .02, a[2], a[3], .06)
    for s, x, y, z in (('A', 430, 450, 46), ('B', 1170, 450, 46), ('01', 350, 700, 26), ('02', 1250, 200, 26)):
        text(s, z, paint, floor(x, y))

    for p in D['props']:  # the capacitors that feed it
        x, y = p['pos']
        h, z = p['hw'] - .8, 34
        pts, sides = around(x, y, h)
        B.box(m.steel, x - h + 2.2, y - h + 2.2, .5, x + h - 2.2, y + h - 2.2, z - 1.6, .8)
        for e in sides:
            for s in (0, 2 * h - 6):
                B.on(m.white, e, s, s + 6, -6, 0, 0, z, 1.)
            B.on(m.white, e, 0, 2 * h, -4, -.2, 0, 5, .8)
            B.on(m.white, e, 0, 2 * h, -4, -.2, z - 5, z, .8)
            for q in range(4):
                B.on(m.copper, e, 7, 2 * h - 7, -2.4, -.8, 7.2 + q * 5.6, 11. + q * 5.6, .5)
        put = on_top(x, y, z - 1.6)
        for q in range(4):
            B.lathe(m.copper, at(x, y, z - 1.), (0, 0, 1), [(8.4 + 3. * q + 1.3 * math.cos(w), 1.3 * math.sin(w)) for w in (2 * math.pi * i / 8 for i in range(9))], 36)
        B.lathe(m.white, at(x, y, z - 1.6), (0, 0, 1), [(6.6, 0), (6.6, 1.8), (5.8, 2.4), (4., 2.4), (4., 1.)], 28)
        cut(m.sheath, put, circle(4.1, 20), .2, 1.2)
    turret_mounts(m.steel, m.white, red)
    beyond((.018, .017, .026), (.6, .4, 1.), bright=.0)
    world((.48, .50, .74), .62)
    key((.94, .94, 1.), 3.6, 2.8)
    return .3

"""The arena mockup's looks for the Twin Reapers: cathedral (a chapel at twilight, stained glass and candles), harvest (the barn they reap from) and
chains (black glass bound by chains, souls in them). West of the arena's middle is Dusk's, in rose; east of it Dawn's, in blue: the sides the two
take in their fight. All of them pieces a rule can lay: panels 72 along a wall, tops 36 a side, slabs of 72 on the floor."""
from stage import *
from chapel import (BLUE, FLAME, ROSE, banner, candles, chapel, chest, cloth, column, courses, cut, dish, dusk, ledger, niche, pane, pierced, ringed, roundel, sign,
                    slab, spike, surround, timber, votives, window)
from looks import LAMPS, SEAMS, cell, key, lamped, tops
from wax import around, blob, moulding, on_face, on_top, string


# --- shapes -----------------------------------------------------------------------------------------------------------------------------

def scythe(haft, blade, put, long, h=1.5, flip=1):
    """A scythe in the frame `put`, its haft along v, its blade off to one side at the top."""
    k = long / 60
    path = [(-2.4, -30), (-.6, -18), (1.4, -4), (.8, 12), (-1.2, 24), (-.4, 30)]
    string(haft, [put(flip * u * k, v * k, h) for u, v in path], [1.25 * k, 1.2 * k, 1.1 * k, 1.05 * k, 1.1 * k, 1.2 * k], 8)
    for v, s in ((-2, -1), (-17, 1)):  # the two grips
        string(haft, [put(flip * .8 * k, v * k, h), put(flip * (.8 + 5 * s) * k, (v + 1.5) * k, h + .8)], [.8 * k, .9 * k], 6)
    back = [(-2 + 31 * t, 30.5 + 6.5 * math.sin(math.pi * min(1, t * 1.02) * .62) - 15 * t ** 2.6) for t in (i / 12 for i in range(13))]
    edge = [(u - .8 * t, v - 6.4 * (1 - t) ** .55) for (u, v), t in zip(back, (i / 12 for i in range(13)))]
    pts = [(flip * u * k, v * k) for u, v in edge + back[::-1][1:]]
    cut(blade, put, pts if flip > 0 else pts[::-1], h - .35, h + .35)


def link(mat, c, d, up, long, wide, fat, n=16, m=7):
    """A chain's link round `c`, lying along `d`, its flat side to `up` (Blender's directions)."""
    d = d.normalized()
    side = up.cross(d).normalized()
    up = d.cross(side)
    vs, r = [], wide / 2
    for k in range(n):
        a = 2 * math.pi * k / n
        o = d * (r * math.cos(a) + (long / 2 - r) * (1 if math.cos(a) > 0 else -1)) + side * r * math.sin(a)
        out = d * math.cos(a) + side * math.sin(a)
        for j in range(m):
            b = 2 * math.pi * j / m
            vs.append(c + (o + (out * math.cos(b) + up * math.sin(b)) * fat) * U)
    B.put(mat, vs, [(k * m + j, (k + 1) % n * m + j, (k + 1) % n * m + (j + 1) % m, k * m + (j + 1) % m) for k in range(n) for j in range(m)])


def chain(mat, a, b, sag, size=6.4, fat=.95):
    """A chain hung from a to b (Blender), `sag` units low in its middle."""
    n = max(2, int(((b - a).length / U + sag * .9) / (size * .72)))
    p = [a.lerp(b, k / n) - Vector((0, 0, 4 * sag * U * (k / n) * (1 - k / n))) for k in range(n + 1)]
    flat = (b - a).cross(Vector((0, 0, 1))).normalized() if abs((b - a).normalized().z) < .95 else Vector((1, 0, 0))
    for k in range(n):
        d = p[k + 1] - p[k]
        link(mat, (p[k] + p[k + 1]) / 2, d, flat if k % 2 else d.cross(flat), size, size * .62, fat)


def lit(p, color, power, size=.15):
    L = bpy.data.lights.new('Flame', 'POINT')
    L.energy, L.color, L.shadow_soft_size = power, lin(color), size
    o = bpy.data.objects.new('Flame', L)
    o.location = p
    o.visible_camera = False
    S.collection.objects.link(o)


def pads(e):
    """What the 72 panels leave over at each end of a face: [(from, to)]."""
    q = e.modules(72.)
    return [(a, b) for a, b in ((0, q[0][0]), (q[-1][0] + q[-1][1], e.len)) if b - a > .5] if q else [(0, e.len)]


SHORT = [e for e in EDGES if e.len <= 30]


# --- materials --------------------------------------------------------------------------------------------------------------------------


def black_glass(name, color, rough=.24):
    m = Mat(name, color, rough, 0., spec=.75)
    big = noise(m, .6, 5., .6, 1.6)
    m.link(mix(m, ramp(m, big, .35, .7, 0, 1), tuple(v * .55 for v in color), tuple(min(1, v * 1.5) for v in color)), 'Base Color')
    m.link(ramp(m, noise(m, 5., 6., .7), .3, .75, rough * .6, rough * 2.2), 'Roughness')
    bump(m, (noise(m, 2.2, 4.), .10, .03))
    return m.m


# --- cathedral: their chapel at twilight ---------------------------------------------------------------------------------------------------


def cathedral():
    m, red, worn = chapel(), glow('Red', RED, 14.), stencil('Worn carving', (.30, .285, .335), .8)
    for pts, hole in LOOPS:
        B.sweep(m.dark, pts, [(-4.6, -10), (-4.6, 64)])
        B.sweep(m.dark, pts, [(2.6, -10), (2.6, 4.4), (1.8, 5.4), (1.8, 7.), (.4, 8.4), (-4.6, 8.4)])
        B.sweep(m.pale, pts, [(-4.6, 58.6), (.2, 58.6), (.9, 59.6), (1.3, 61.4), (2.8, 63.2), (3.2, 64.6), (3.2, 69.6), (2.4, 71.2), (1.2, 72.)])
        B.sweep(m.lid[0], pts, [(1.2, 72.), (.4, 71.4), (-3.4, 71.4)])
    B.fill(m.dark, LOOPS, -3.4, 70.6)
    for e in SHORT:
        slab(m.stones[0], e, 0, e.len, 8, 59)
    for e in SEAMS:
        for a, b in pads(e):
            slab(m.stones[1], e, a, b, 8, 59)
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid = dice(x, y, 3), s + l / 2
            free = l > 60 and not lamped(e, s, l)
            if free and r < .50:  # two lancets lit from behind
                pierced(m.stones[int(r * 6) % 3], e, s, s + l, 8, 59, [(mid - 15, 20, 15, 36.5), (mid + 15, 20, 15, 36.5)])
                for q, c in enumerate((mid - 15, mid + 15)):
                    window(m, e, c, x, y, q)
                    surround(m, e, c)
                    p = e.at(c, 6, 34)
                    spot(p, p + e.n.to_3d() + Vector((0, 0, -1.05)), ROSE if dusk(x) else BLUE, 130, 130, .35, 1.)
            elif free and r < .66:
                niche(m, e, s, l, m.stones[int(r * 9) % 3])
                votives(m, e, mid, x, y)
                lit(e.at(mid, 7, 31), FLAME, 26)
            else:
                courses(m, e, s, l, x, y)
                if free and r > .78:
                    banner(m, e, mid, x)
        for s in sorted({round(v, 1) for s, l in e.modules(72.) for v in (s, s + l) if 3 < v < e.len - 3}):  # on the joints
            column(m, e, s)
    for e, s in LAMPS:  # an iron bracket of three candles
        B.on(m.iron, e, s - 2, s + 2, -1, .9, 34, 46, .5)
        B.tube(m.iron, [e.at(s, .6, 37), e.at(s, 4, 34.4), e.at(s, 7.4, 36), e.at(s, 8, 39)], .6, 7)
        B.tube(m.iron, [e.at(s - 8, 8, 39.4), e.at(s + 8, 8, 39.4)], .6, 7)
        for u in (-8, 0, 8):
            dish(m, e, s + u, None)
        q = e.at(s, 14, 52)
        spot(q, q + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (1., .70, .40), 150, 150, .2, 1.)

    # the tops: slabs, candles left on them; the arena's rim in iron cresting between pinnacles
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        B.box(m.lid[int(dice(x0, y0, 21) * 2)], x0 + .3, y0 + .3, 69, x1 - .3, y1 - .3, 71.9 + .3 * dice(x0, y0, 22), .5)
        if dice(x0, y0, 23) < .085:
            candles(m.tallow, m.flame, (x0 + x1) / 2, (y0 + y1) / 2, 72, 5, i * 37 + j, 8.)
            lit(at((x0 + x1) / 2, (y0 + y1) / 2, 92), FLAME, 9)
    for p, q, d, n, rim in tops():
        if not rim:
            continue
        long = (q - p).length
        B.tube(m.iron, [at(*p, 75), at(*q, 75)], .6, 6)
        B.tube(m.iron, [at(*p, 81), at(*q, 81)], .5, 6)
        for k in range(int(long / 9) + 1):
            c = p + d * k * 9
            if k % 8 == 0:
                B.box(m.pale, c.x - 5, c.y - 5, 71, c.x + 5, c.y + 5, 79, .7)
                B.box(m.pale, c.x - 6, c.y - 6, 79, c.x + 6, c.y + 6, 81, .5)
                B.lathe(m.pale, at(c.x, c.y, 81), (0, 0, 1), [(6., 0), (3.6, 5), (1.7, 13), (1.2, 14), (1.9, 15.4), (.01, 18)], 4)
            else:
                spike(m, c)

    # the floor: slate ledgers, some with a sign worn into them, theirs in brass in the middle
    B.box(m.joint, -120, -20, -4, 1720, 920, -.5)
    for x, y in TILES + [(782, y) for y in range(18, 882, 72)]:
        w = 36 if x == 782 else 72
        near = math.hypot(x + w / 2 - 800, y + 36 - 450) < 130
        if ledger(m, worn, x, y, w, dice(x, y), near) == 1 and w == 72 and dice(x, y, 5) < .30 and not near:
            sign(worn, on_top(x + 36, y + 36, 0), x, 17, 0, .07)
    roundel(m.brass, on_top(800, 450, 0))
    for p in D['props']:
        chest(m, *p['pos'], p['hw'] - .8)
    turret_mounts(m.iron, m.brass, red)
    beyond((.022, .018, .030), (.8, .4, 1.), bright=.0)
    world((.50, .42, .70), .62)
    key((1., .86, .88), 3.3, 2.6)
    return .45


# --- harvest: the barn they reap from -----------------------------------------------------------------------------------------------------

def straws(mats, rng, n, place, long=(9, 18), wide=.5, lift=1.2):
    """Loose straws: place() gives (x, y, z, the way it lies in degrees)."""
    vs, fs = [[] for _ in mats], [[] for _ in mats]
    for k in range(n):
        x, y, z, turn = place(k)
        a, l = math.radians(turn), rng.uniform(*long) / 2
        dx, dy, m = math.cos(a) * l, math.sin(a) * l, int(rng.integers(len(mats)))
        px, py = -math.sin(a) * wide / 2, math.cos(a) * wide / 2
        z0, z1, zm, i = z + rng.uniform(0, lift), z + rng.uniform(0, lift), z + lift * rng.uniform(.5, 1.3), len(vs[m])
        vs[m] += [at(x - dx - px, y - dy - py, z0), at(x - dx + px, y - dy + py, z0), at(x - px, y - py, zm), at(x + px, y + py, zm), at(x + dx - px, y + dy - py, z1), at(x + dx + px, y + dy + py, z1)]
        fs[m] += [(i, i + 2, i + 3, i + 1), (i + 2, i + 4, i + 5, i + 3)]
    for m, v, f in zip(mats, vs, fs):
        B.put(m, v, f)


def sheaf(ears, tie, e, s, long, lean, rng):
    """A sheaf of wheat stood against the wall."""
    for k in range(34):
        a, r = rng.uniform(0, 6.28), 3.8 * math.sqrt(rng.random())
        u, w = r * math.cos(a), r * math.sin(a)
        d0, d1, d2 = 9 + w * 1.5, 6 + w * .55, 3.4 + max(-2.6, w * 2.) + lean
        path = [e.at(s + u * 1.6, d0, 0), e.at(s + u * .6, d1, long * .46), e.at(s + u * 2.4, d2, long * rng.uniform(.86, 1.04))]
        m = ears[k % len(ears)]
        string(m, path, [.42, .42, .34], 4)
        way = (path[2] - path[1]).normalized()
        string(m, [path[2], path[2] + way * 3 * U, path[2] + way * 8 * U], [.5, 1.15, .2], 5)
    B.lathe(tie, e.at(s, 6, long * .42), e.at(s, 5.4, long) - e.at(s, 6.4, 0), [(3.2, -1.6), (3.6, 0), (3.2, 1.6)], 12)


def harvest():
    boards = [timber('Barn board %d' % k, c) for k, c in enumerate(((.47, .385, .375), (.53, .43, .40), (.41, .335, .345), (.50, .42, .43)))]
    beam = {w: timber('Barn beam ' + w, (.265, .190, .175), w) for w in 'xyz'}
    haft, steel = timber('Scythe haft', (.46, .33, .22)), painted('Blade', (.74, .76, .84), .34, .55, .05, (.42, .40, .45))
    stones = [concrete('Fieldstone %d' % k, c, stain=.4) for k, c in enumerate(((.37, .35, .395), (.44, .41, .44), (.30, .285, .34)))]
    joint, iron = Mat('Joint', (.050, .042, .052), .9).m, painted('Black iron', (.075, .070, .085), .42, .7, .08, (.25, .22, .24))
    thatch = timber('Thatch', (.30, .245, .225), 'z', .5, .95)
    straw = [Mat('Straw %d' % k, c, .85, spec=.2).m for k, c in enumerate(((.385, .315, .270), (.325, .265, .240), (.445, .365, .300), (.275, .225, .215)))]
    bale, hay = timber('Hay', (.43, .34, .235), 'x', .5, .95), [Mat('Hay %d' % k, c, .85, spec=.2).m for k, c in enumerate(((.56, .45, .30), (.47, .37, .25), (.65, .53, .36)))]
    ears = [Mat('Wheat %d' % k, c, .8, spec=.2).m for k, c in enumerate(((.74, .56, .30), (.64, .47, .25), (.82, .65, .38)))]
    ribbon = {True: cloth('Dusk ribbon', (.72, .10, .28)), False: cloth('Dawn ribbon', (.14, .22, .78))}
    lamp = {True: pane('Dusk lantern', (1., .24, .42), 11.), False: pane('Dawn lantern', (.24, .42, 1.), 13.)}
    red, rng = glow('Red', RED, 14.), np.random.default_rng(6)

    way = lambda e: 'x' if abs(e.t.x) > .5 else 'y'
    for pts, hole in LOOPS:
        B.sweep(joint, pts, [(-2, -10), (-2, 66)])
        moulding(thatch, pts, [(-3, 60.6), (1.4, 58.6), (3.2, 60), (3.9, 63), (3.2, 67), (1.2, 71), (-3.4, 73.6), (-6.5, 74)], 1.3)
    B.fill(thatch, LOOPS, -6.5, 74)
    for e in EDGES:
        for z0, z1, seed in ((-2, 5.6, 1), (4.6, 10.6, 2)):  # the footing: two rows of fieldstones
            s = 0.
            while s < e.len - 1:
                x, y = e.world(s)
                l = min(8 + 9 * dice(x, y, seed), e.len - s)
                if e.len - s - l < 5:
                    l = e.len - s
                blob(stones[int(dice(x, y, seed + 9) * 3)], lambda u, v, h, s=s, l=l, z0=z0, z1=z1: e.at(s + l / 2 + u, h, (z0 + z1) / 2 + v), (0, 0, -1.4), (l * .58, (z1 - z0) * .66, 4.2 + 1.2 * dice(x, y, 5)), n=10, m=5, low=0)
                s += l
        s, k = 0., 0
        while s < e.len - .5:  # upright boards
            x, y = e.world(s)
            w = min(7 + 5 * dice(x, y, 13), e.len - s)
            if e.len - s - w < 4:
                w = e.len - s
            B.on(boards[int(dice(x, y, 14) * 4)], e, s + .25, s + w - .25, -2, -.5 + .9 * dice(x, y, 15), 9, 61, .35)
            s += w
        B.on(beam[way(e)], e, 0, e.len, -1.5, 2., 10, 14, .6)
        for s in (0, e.len):
            B.on(beam['z'], e, *((0, 5) if s == 0 else (e.len - 5, e.len)), -1.5, 2.8, 9, 57, .6)
    for e in SEAMS:
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid, side = dice(x, y, 3), s + l / 2, dusk(x)
            for u in (s, s + l):
                if 6 < u < e.len - 6:
                    B.on(beam['z'], e, u - 2.6, u + 2.6, -1.5, 2.6, 9, 57, .6)
            free = l > 60 and not lamped(e, s, l)
            if not free:
                continue
            put = on_face(e, mid, 34)
            if r < .22:  # two scythes crossed on their pegs, a ribbon where they meet
                for f in (1, -1):
                    t = math.radians(38) * f
                    tilt = lambda u, v, h, t=t: put(u * math.cos(t) + v * math.sin(t), -u * math.sin(t) + v * math.cos(t) - 2, h)
                    scythe(haft, steel, tilt, 49, 3.4 + (f > 0) * 1.8, -f)
                blob(ribbon[side], put, (0, -3, 6.2), (2.4, 2.4, 1.4), n=12, m=5)
                for u, t in ((-3, -14), (2.6, 12)):
                    cut(ribbon[side], put, [(u - 1.4, -5), (u + t * .18 - 1.8, -19), (u + t * .18, -17), (u + t * .18 + 1.8, -19), (u + 1.4, -5)], 5., 5.4)
            elif r < .38:  # a wreath of wheat round the side's sign
                for k in range(150):
                    a = 2 * math.pi * k / 150
                    q = 13.5 + rng.normal(0, 1.3)
                    a2 = a + rng.uniform(.25, .5)
                    q2 = q + rng.uniform(-1, 4.6)
                    string(ears[k % 3], [put(q * math.cos(a), q * math.sin(a), 2.2 + rng.uniform(0, 2)), put(q2 * math.cos(a2), q2 * math.sin(a2), 2.6 + rng.uniform(0, 2.4))], [.65, .5], 4)
                sign(steel, put, x, 8.6, 1.4, 2.6)
                blob(ribbon[side], put, (0, -14, 4.6), (4, 2.6, 1.6), n=12, m=5)
            elif r < .56:  # sheaves left against the wall
                for q in range(2 + int(dice(x, y, 5) * 2)):
                    sheaf(ears, ribbon[side], e, mid - 16 + q * 15 + 4 * dice(x, q, 6), 34 + 9 * dice(x + q, y, 7), 0, rng)
            elif r < .76:  # a barn door
                B.on(beam['z'], e, mid - 24, mid - 20, .4, 2.6, 9, 55, .5)
                B.on(beam['z'], e, mid + 20, mid + 24, .4, 2.6, 9, 55, .5)
                for z in (16, 50):
                    B.on(beam[way(e)], e, mid - 20, mid + 20, .4, 2.2, z - 2, z + 2, .4)
                for f in (1, -1):
                    B.put(beam['z'], [put(f * (u - .0) * 1., v, h) for u, v, h in ((-20, -15.4, 1.9), (-16.6, -15.4, 1.9), (20, 13.4, 1.9), (16.6, 13.4, 1.9))], [(0, 1, 2, 3)])
                for z in (20, 46):
                    B.on(iron, e, mid - 22, mid - 6, 1.4, 2.9, z - 1.1, z + 1.1, .3)
                    B.on(iron, e, mid + 6, mid + 22, 1.4, 2.9, z - 1.1, z + 1.1, .3)
    for e, s in LAMPS:  # a lantern in the side's colour on an iron crook
        x, y = e.world(s)
        side = dusk(x)
        B.tube(iron, [e.at(s, .4, 40), e.at(s, 1.6, 50), e.at(s, 6, 53.4), e.at(s, 9.6, 51), e.at(s, 9.6, 48.6)], .75, 7)
        p = e.at(s, 9.6, 32)
        B.lathe(iron, p, (0, 0, 1), [(.01, -1.4), (5.4, -1.2), (6., 0), (5.2, 1.2)], 6)
        B.lathe(lamp[side], p, (0, 0, 1), [(3.7, 1), (5.2, 3), (5.2, 11), (4.2, 13.4)], 6)
        B.lathe(iron, p, (0, 0, 1), [(6., 13), (5.2, 14.2), (1.8, 16.2), (1.2, 17.6), (.01, 17.8)], 6)
        for k in range(6):
            a = 2 * math.pi * k / 6
            c = Vector((math.cos(a), math.sin(a), 0)) * 5.5 * U
            B.tube(iron, [p + c, p + c + Vector((0, 0, 13.4 * U))], .42, 5)
        q = e.at(s, 16, 48)
        spot(q, q + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (1., .42, .50) if side else (.42, .56, 1.), 230, 150, .2, 1.)

    # the thatch: straws laid across each run, hazel rods crossed along its ridge; wheat and blades along the rim
    have = set(WALLCELLS)
    lies = {}
    for i, j in WALLCELLS:
        lies[i, j] = 90 if (i - 1, j) in have or (i + 1, j) in have else 0
    spots = list(WALLCELLS)

    def on_thatch(k):
        i, j = spots[k % len(spots)]
        x0, y0, x1, y1 = cell(i, j)
        return rng.uniform(x0 - 1, x1 + 1), rng.uniform(y0 - 1, y1 + 1), 73.6, lies[i, j] + rng.normal(0, 13)
    straws(straw, rng, len(spots) * 95, on_thatch, (9, 19), .62)
    for e in EDGES:  # the fringe over the eaves
        for k in range(int(e.len / 1.1)):
            s, m = k * 1.1 + rng.uniform(-.5, .5), straw[int(rng.integers(4))]
            z = rng.uniform(55, 59)
            a, b, c = e.at(s, 4. + rng.uniform(-.5, .6), 64), e.at(s + rng.normal(0, .8), 3.2 + rng.uniform(-.8, .8), z), e.t.to_3d() * .36 * U
            c = e.at(s + .36, 0, 0) - e.at(s, 0, 0)
            B.put(m, [a - c, a + c, b + c, b - c], [(0, 1, 2, 3)])
    for p, q, d, n, rim in tops():
        long = (q - p).length
        if not rim:
            for o in (-7, 7):
                B.tube(haft, [at(*(p + n * o), 75.6), at(*(q + n * o), 75.6)], .8, 6)
            for k in range(int(long / 14)):
                a, b = p + d * (k * 14 + 2), p + d * (k * 14 + 14)
                for f in (1, -1):
                    u, v = a + n * 7 * f, b - n * 7 * f
                    B.tube(haft, [at(u.x, u.y, 76.2 + .4 * f), at(v.x, v.y, 76.2 + .4 * f)], .6, 5)
            continue
        for k in range(int(long / 2.2)):  # wheat, left standing
            c = p + d * (k * 2.2 + rng.uniform(-1, 1)) + n * rng.uniform(-10, 10)
            high, tip = rng.uniform(13, 21), c + Vector((rng.normal(0, 2.4), rng.normal(0, 2.4)))
            foot, top, m = at(c.x, c.y, 72), at(tip.x, tip.y, 72 + high), ears[k % 3]
            string(m, [foot, top], [.42, .34], 4)
            w = (top - foot).normalized()
            string(m, [top, top + w * 3 * U, top + w * 8 * U], [.5, 1.2, .2], 5)
        for k in range(1, int(long / 144) + 1):
            c = p + d * (k * 144 - 60)
            f = 1 if k % 2 else -1
            scythe(haft, steel, lambda u, v, h, c=c: at(c.x + d.x * u + n.x * h, c.y + d.y * u + n.y * h, 90 + v), 46, 0, f)

    # the floor: trodden earth, mown in swathes, stubble and loose straw
    earth = concrete('Earth', (.215, .165, .158), .10, .75, .92)
    B.box(earth, -120, -20, -4, 1720, 920, -.9)
    sods = [concrete('Sod %d' % k, c, .10, .7, .92) for k, c in enumerate(((.225, .172, .162), (.205, .158, .154), (.240, .186, .170)))]
    for x, y in TILES + [(782, y) for y in range(18, 882, 72)]:  # shallow furrows, 24 apart, turning every other swathe
        w, along = 36 if x == 782 else 72, dice(x // 144, y // 144, 6) < .5
        for k in range(3 if along else round(w / 24)):
            for q in range(3 if along and w == 72 else 1 if along else 3):
                a, b, c, f = (x + q * 24, y + k * 24, x + q * 24 + 24, y + k * 24 + 24) if along else (x + k * 24, y + q * 24, x + k * 24 + 24, y + q * 24 + 24)
                m = sods[int(dice(a, b, 3) * 3)]
                prof = [(0, -1.1), (3, -.5), (8, -.12), (12, 0), (16, -.12), (21, -.5), (24, -1.1)]
                vs = []
                for u, z in prof:
                    vs += [at(a, b + u, z), at(c, b + u, z)] if along else [at(a + u, b, z), at(a + u, f, z)]
                B.put(m, vs, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(len(prof) - 1)])
    dull = [Mat('Trodden straw %d' % k, c, .9, spec=.1).m for k, c in enumerate(((.40, .32, .255), (.32, .255, .215), (.47, .38, .29)))]
    straws(dull, rng, 9000, lambda k: (rng.uniform(-80, 1680), rng.uniform(20, 880), .1, rng.uniform(0, 180)), (6, 15), .5, .5)
    for e in EDGES:  # drifts of it at the walls' feet
        for k in range(int(e.len * .9)):
            x, y = e.world(rng.uniform(0, e.len), 4 + abs(rng.normal(0, 7)))
            straws(straw[1:2] + dull, rng, 1, lambda _: (x, y, .2, rng.uniform(0, 180)), (6, 14), .5, 1.4)

    # hay bales in the crates' places, bound in the side's ribbon
    for p in D['props']:
        x, y = p['pos']
        h, z = p['hw'] - 2.4, 31
        B.box(bale, x - h, y - h, 0, x + h, y + h, z, 2.6)
        pts, sides = around(x, y, h)
        straws(hay, rng, 420, lambda k: (x + rng.uniform(-h, h), y + rng.uniform(-h, h), z - .3, rng.normal(0, 16)), (7, 16), .6, 1.2)
        for e in sides:
            for k in range(170):
                s, zz, l, t = rng.uniform(1, 2 * h - 1), rng.uniform(1.5, z - 1.5), rng.uniform(3, 7), rng.normal(0, .3)
                a, b = e.at(s - l, rng.uniform(.1, .9), zz - l * t), e.at(s + l, rng.uniform(.3, 1.6), zz + l * t)
                w = Vector((0, 0, .32 * U))
                B.put(hay[int(rng.integers(3))], [a - w, b - w, b + w, a + w], [(0, 1, 2, 3)])
        for u in (-h * .5, h * .5):
            B.tube(ribbon[dusk(x)], [at(x + u, y + h + 1.5, 0), at(x + u, y + h + 1.5, z + .6), at(x + u, y + h - 1, z + 1.7), at(x + u, y - h + 1, z + 1.7), at(x + u, y - h - 1.5, z + .6), at(x + u, y - h - 1.5, 0)], 1.1, 7)
    turret_mounts(iron, beam['z'], red)
    beyond((.024, .018, .026), (.9, .5, .8), bright=.0)
    world((.56, .46, .66), .82)
    key((1., .84, .78), 4.2, 2.8)
    return .45


# --- chains: black glass, and the souls bound in it ---------------------------------------------------------------------------------------

def faceted(mat, e, s0, s1, z0, z1, rise, u, v):
    """A block of black glass, its face cut to a point off its middle."""
    B.on(mat, e, s0, s1, -4.4, -.2, z0, z1)
    c = [e.at(s0, -.2, z0), e.at(s1, -.2, z0), e.at(s1, -.2, z1), e.at(s0, -.2, z1), e.at(s0 + (s1 - s0) * u, rise, z0 + (z1 - z0) * v)]
    B.put(mat, c, [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)])


def cracked(name, color, light, power):
    """Black glass, light coming through its cracks."""
    m = Mat(name, color, .16, 0., spec=.75)
    warp = m.n('ShaderNodeTexNoise', Scale=.9, Detail=3.)
    m.link(m.coords(), warp.inputs['Vector'])
    add = m.n('ShaderNodeMixRGB', blend_type='ADD')
    add.inputs[0].default_value = .55
    m.link(m.coords(), add.inputs[1])
    m.link(warp.outputs[1], add.inputs[2])
    v = m.n('ShaderNodeTexVoronoi', feature='DISTANCE_TO_EDGE', Scale=.62)
    m.link(add.outputs[0], v.inputs['Vector'])
    thin, soft_ = ramp(m, v.outputs[0], .003, .016, 1, 0), ramp(m, v.outputs[0], .0, .16, .045, 0)
    k = m.n('ShaderNodeMath', operation='MAXIMUM')
    m.link(thin, k.inputs[0])
    m.link(soft_, k.inputs[1])
    q = m.n('ShaderNodeMath', operation='MULTIPLY')
    m.link(k.outputs[0], q.inputs[0])
    m.link(ramp(m, noise(m, .7, 3.), .42, .62, 0, power), q.inputs[1])
    m.set('Emission Color', (*lin(light), 1))
    m.link(q.outputs[0], 'Emission Strength')
    return m.m


def crystal(mat, p, size):
    """A six-sided crystal, blunt at both ends."""
    B.lathe(mat, p, (0, 0, 1), [(.01, -1.5 * size), (size * .5, -1.36 * size), (size, -.7 * size), (size, .8 * size), (size * .42, 1.5 * size), (.01, 1.56 * size)], 6)


def chains():
    glass_ = [black_glass('Black glass %d' % k, c) for k, c in enumerate(((.235, .210, .300), (.285, .255, .355), (.195, .175, .255)))]
    iron, steel = painted('Forged iron', (.135, .128, .155), .42, .8, .10, (.34, .32, .36)), painted('Chain', (.40, .385, .43), .30, .92, .06, (.22, .20, .24))
    edge, silver = painted('Blade', (.58, .60, .70), .22, .9, .04), painted('Silver hairline', (.34, .335, .40), .35, .8, .05)
    top, red = concrete('Slate top', (.150, .142, .180), .1, .4, .55), glow('Red', RED, 14.)
    soul = {True: pane('Dusk crystal', (1., .22, .42), 7.), False: pane('Dawn crystal', (.24, .42, 1.), 8.)}
    held = {True: cracked('Dusk cracks', (.225, .150, .215), (1., .16, .36), 4.2), False: cracked('Dawn cracks', (.155, .160, .275), (.16, .34, 1.), 5.)}
    strand = {True: pane('Dusk strand', (.88, .08, .27), 1.5), False: pane('Dawn strand', (.08, .22, .88), 1.8)}

    for pts, hole in LOOPS:
        B.sweep(iron, pts, [(-4.6, -10), (-4.6, 64)])
        B.sweep(iron, pts, [(2.2, -10), (2.2, 5.6), (1.2, 7.), (-4.6, 7.)])
        B.sweep(iron, pts, [(-4.6, 59.6), (1.6, 59.6), (2.4, 60.6), (2.4, 71.), (1.6, 72.), (-3.6, 72.), (-3.8, 71.2)])
    B.fill(top, LOOPS, -3.8, 71.2)
    for e in SHORT:
        faceted(glass_[0], e, .3, e.len - .3, 7.4, 59.4, 1.6, .4, .6)
    count = 0
    for e in SEAMS:
        for a, b in pads(e):
            faceted(glass_[1], e, a + .3, b - .3, 7.4, 59.4, 1.4, .5, .6)
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid = dice(x, y, 3), s + l / 2
            count += 1
            side = count % 2 == 0
            free = l > 60 and not lamped(e, s, l)
            for k in range(2):  # two courses of cut glass
                z0, z1 = (7.4, 33.2) if k == 0 else (33.6, 59.4)
                n = max(1, round(l / 36))
                ends = [s] + [s + (i + (.5 if k else 0)) * l / n for i in range(0 if k else 1, n)] + [s + l]
                for a, b in zip(ends, ends[1:]):
                    q = dice(a + x, k + y, 11)
                    inside_ = l > 60 and .30 <= r < .46 or r < .30 and free
                    faceted(held[side] if inside_ else glass_[int(q * 3) % 3], e, a + .3, b - .3, z0, z1, 2.2 + 3. * dice(b + x, y + k, 12), .3 + .4 * dice(a + x, y, 13), .3 + .4 * dice(b + x, y, 14))
            for u in (s, s + l):  # iron straps and their rings on the joints
                if 4 < u < e.len - 4:
                    B.on(iron, e, u - 2.2, u + 2.2, -1, 2.6, 6, 60, .5)
                    for z in (12, 33.4, 55):
                        B.lathe(steel, e.at(u, 2.4, z), e.n.to_3d(), [(1.5, 0), (1.3, .8), (.6, 1.3), (.01, 1.4)], 8)
            if l > 60 and e.faces_you:
                a, b = e.at(s + 1, 4.6, 53), e.at(s + l - 1, 4.6, 53)
                if free and r < .30:  # the glass has cracked: chains crossed over it, a lock bearing the side's sign
                    q = on_face(e, mid, 32)
                    for f in (1, -1):
                        chain(steel, e.at(s + 2, 5 + f * .5, 33 + f * 21), e.at(s + l - 2, 5 + f * .5, 33 - f * 21), 0, 7.4, 1.15)
                    cut(iron, q, [(9.6 * math.cos(math.pi * k / 10), 9.6 * math.sin(math.pi * k / 10)) for k in range(20)], 3, 8)
                    ringed(steel, q, 8, 9.6, 8.1, 24)
                    sign(soul[side], q, 700 if side else 900, 6.2, 8, 8.8)
                    p = e.at(mid, 15, 34)
                    spot(p, p + e.n.to_3d() + Vector((0, 0, -1.1)), ROSE if side else BLUE, 90, 150, .3, 1.)
                elif r < .74:
                    chain(steel, a, b, 15 + 7 * dice(x, y, 5), 6.8, 1.05)
                    if r > .52:
                        chain(steel, a, b, 28 + 6 * dice(x, y, 6), 6., .85)
                elif free:  # a scythe, chained up
                    t = math.radians(62)
                    put = on_face(e, mid, 31)
                    scythe(iron, edge, lambda u, v, h: put(u * math.cos(t) + v * math.sin(t), -u * math.sin(t) + v * math.cos(t), h), 46, 3.6, -1)
                    for u in (-15, 13):
                        chain(steel, e.at(mid + u, 5.8, 58), e.at(mid + u, 5.8, 22), 0, 5.4, .8)
    for k, (e, s) in enumerate(LAMPS):  # a soul in an iron cage, rose and blue in turn
        side = k % 2 == 0
        B.tube(iron, [e.at(s, 0, 55), e.at(s, 5, 57), e.at(s, 9.4, 55.4)], .9, 7)
        chain(steel, e.at(s, 9.4, 56), e.at(s, 9.4, 49), 0, 4.2, .6)
        p = e.at(s, 9.4, 37)
        crystal(soul[side], p, 4.6)
        for z, w in ((-4.6, 5.6), (4.8, 5.6)):
            B.lathe(iron, p + Vector((0, 0, z * U)), (0, 0, 1), [(w, -.7), (w + .7, 0), (w, .7), (w - .7, 0), (w, -.7)], 6)
        for a in range(6):
            c = Vector((math.cos(a * math.pi / 3 + .52), math.sin(a * math.pi / 3 + .52), 0)) * U
            B.tube(iron, [p + c * f + Vector((0, 0, z * U)) for f, z in ((.6, -9.4), (5.4, -5.), (5.4, 5.), (.8, 11.4))], .5, 5)
        q = e.at(s, 16, 50)
        spot(q, q + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (1., .40, .54) if side else (.42, .56, 1.), 230, 150, .2, 1.)

    # the tops: the tether, rose and blue wound together down a groove in every long wall; hooked blades along the rim
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        B.box(top, x0 + .4, y0 + .4, 70, x1 - .4, y1 - .4, 71.8 + .3 * dice(x0, y0, 22), .6)
    for p, q, d, n, rim in tops():
        long = (q - p).length
        if rim:
            for k in range(int(long / 36) + 1):
                c, f = p + d * k * 36, 1 if k % 2 else -1
                B.lathe(iron, at(c.x, c.y, 71), (0, 0, 1), [(5, 0), (5, 2), (2.6, 4), (1.7, 5.4), (1.5, 12)], 10)
                t = [i / 12 for i in range(13)]
                back = [(-2 + 24 * a ** 1.9, 11 + 27 * math.sin(1.45 * a)) for a in t]
                belly = [(u + 8.5 * (1 - a) ** .6, v - 1.5 - 9 * a * (1 - a)) for (u, v), a in zip(back, t)]
                shape = [(f * u, v) for u, v in belly + back[::-1][1:]]
                cut(edge, lambda u, v, h, c=c: at(c.x + d.x * u + n.x * h, c.y + d.y * u + n.y * h, 71 + v), shape if f > 0 else shape[::-1], -.5, .5)
                if k:
                    b = p + d * (k - 1) * 36
                    chain(iron, at(b.x, b.y, 78), at(c.x, c.y, 78), 3, 6., .85)
            continue
        a, b = p + d * 10, q - d * 10
        run = (b - a).length
        for o in (-6.4, 6.4):
            u, v = a + n * o, b + n * o
            B.tube(iron, [at(u.x, u.y, 72.4), at(v.x, v.y, 72.4)], 1.1, 6)
        for f in (0, math.pi):
            path = []
            for k in range(int(run / 3) + 1):
                c, w = a + d * min(k * 3, run), k * 3 / 36 * 2 * math.pi + f
                path.append(at(c.x + n.x * 3. * math.cos(w), c.y + n.y * 3. * math.cos(w), 75.4 + 1.7 * math.sin(w)))
            B.tube(strand[f == 0], path, 1.05, 7)
        for k in range(int(run / 72) + 2):
            c = a + d * min(k * 72, run)
            B.lathe(iron, at(c.x - d.x * 2.4, c.y - d.y * 2.4, 74.6), Vector((d.x, -d.y, 0)), [(5.4, 0), (6.2, .8), (6.2, 4), (5.4, 4.8), (4.6, 4.8), (4.6, 0), (5.4, 0)], 18)

    # the floor: black slate with its corners cut, silver hairlines, an iron ring here and there
    slabs = [concrete('Black slate %d' % k, c, .10, .35, .55) for k, c in enumerate(((.112, .106, .138), (.130, .123, .160), (.097, .092, .122)))]
    B.box(silver, -120, -20, -4, 1720, 920, -.35)
    for x, y in TILES + [(782, y) for y in range(18, 882, 72)]:
        w, r = 36 if x == 782 else 72, dice(x, y)
        k = 9.
        ring = [(x + k, y + .6), (x + .6, y + k), (x + .6, y + 72 - k), (x + k, y + 71.4), (x + w - k, y + 71.4), (x + w - .6, y + 72 - k), (x + w - .6, y + k), (x + w - k, y + .6)]
        cut(slabs[int(r * 3)], lambda u, v, h: at(u, -v, h), [(u, -v) for u, v in ring], -3, 0)
        if w == 72 and dice(x, y, 5) < .16:
            ringed(silver, on_top(x + 36, y + 36, 0), 17, 18, .06, 40)
            B.lathe(iron, at(x + 36, y + 36, 0), (0, 0, 1), [(4.4, 0), (4, .7), (1.4, 1.), (.01, 1.)], 14)
            link(steel, at(x + 36, y + 42, 1.), Vector((0, 1, 0)), Vector((0, 0, 1)), 13, 13, 1., 22)
    for x in sorted({t[0] for t in TILES} | {782, 818 + 864}):
        for y in range(18, 890, 72):
            c = [(x + 7.6, y), (x, y + 7.6), (x - 7.6, y), (x, y - 7.6)]
            cut(glass_[1], lambda u, v, h: at(u, -v, h), [(u, -v) for u, v in c], -3, .05)

    # strongboxes in the crates' places, chained shut
    for p in D['props']:
        x, y = p['pos']
        h, z = p['hw'] - 1.6, 32
        pts, sides = around(x, y, h)
        B.box(glass_[1], x - h + 1.6, y - h + 1.6, .5, x + h - 1.6, y + h - 1.6, z - 1.4, 1.2)
        for e in sides:
            for s in (0, 2 * h - 4):
                B.on(iron, e, s, s + 4, -2.4, 0, 0, z, .7)
            for z0, z1 in ((0, 4), (z - 4, z)):
                B.on(iron, e, 0, 2 * h, -2.4, 0, z0, z1, .7)
        for a, b in (((-h, 0), (h, 0)), ((0, -h), (0, h))):
            c, q = at(x + a[0], y + a[1], z + .4), at(x + b[0], y + b[1], z + .4)
            chain(steel, c, q, -.5, 6.2, .9)
            for f in (c, q):
                out = (f - at(x, y, z + .4)).normalized() * 1.3 * U
                chain(steel, f + out, f + out - Vector((0, 0, z * U)), 0, 6.2, .9)
        B.box(steel, x - 6, y - 6, z - 1, x + 6, y + 6, z + 2.6, 1.)
        sign(soul[dusk(x)], on_top(x, y, z + 2.6), x, 4.6, 0, .5)
    turret_mounts(iron, steel, red)
    beyond((.018, .016, .028), (.7, .4, 1.), bright=.0)
    world((.50, .46, .74), 1.05)
    key((1., .90, .95), 5.2, 4.2)
    return .5

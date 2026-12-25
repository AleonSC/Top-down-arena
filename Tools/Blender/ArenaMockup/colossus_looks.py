"""The arena mockup's looks for the Colossus: colossus_temple (the red stone temple it guarded, half buried in sand), quarry (the pit where the crew dug it
up) and basalt (the deep it was cut from: black columns, magma behind them). It is pale sandstone and gold, and so are its Rubble, so the walls
are redder, greyer or blacker than it and the floors dark. Nothing on a floor that means something in its fight: no lava, no glowing crack, no
rubble, no loose slab, no ring. All of them pieces a rule can lay: panels 72 along a wall, tops 36 a side, slabs of 72 on the floor."""
from types import SimpleNamespace
from mathutils.kdtree import KDTree
from stage import *
from chapel import cut, timber
from looks import LAMPS, SEAMS, cell, key, lamped, tops
from reaper_looks import SHORT, lit, pads
from wax import around, blob, on_face, on_top, soft, string

AMBER, MAGMA = (1., .66, .22), (1., .40, .12)
SIGNS = ([[(-1, -2), (-1, 2), (1, 1)], [(-1, 0), (1, -1)]], [[(0, 2.2), (1.4, 0), (0, -2.2), (-1.4, 0), (0, 2.2)], [(0, .5), (0, -.5)]],
         [[(-1.3, 2), (1.3, 2), (0, 0), (1.3, -2), (-1.3, -2)]], [[(0, -2.2), (0, 2.2)], [(-1.3, 1), (0, 0), (1.3, 1)], [(-1.3, -1), (1.3, -1)]])  # (cut in its own slabs: ../colossus.py, runes)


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


def masonry(mats, e, a, b, z0, z1, size=17., out=1.7, wild=.62, seed=0):
    """A stretch of wall in fitted stones, no two alike."""
    nx, nz = max(1, round((b - a) / size)), max(1, round((z1 - z0) / (size * .74)))
    w, h, x0, y0 = (b - a) / nx, (z1 - z0) / nz, *e.world(a)
    d = lambda i, j, k: dice(x0 + i * 7, y0 + j * 11, k + seed) - .5
    seeds = [(a + (i + .5 + (.22 if j % 2 else -.22) * (nx > 1) + wild * d(i, j, 41)) * w, z0 + (j + .5 + wild * .7 * d(i, j, 42)) * h) for j in range(nz) for i in range(nx)]
    for k, p in shares(seeds, lambda s: [(a, z0), (b, z0), (b, z1), (a, z1)]):
        f = .1 + out * (d(k, 3, 43) + .5)
        stone(mats[int((d(k, 5, 44) + .5) * len(mats))], on_face(e), p, [(.22, -4), (.22, f - 1.3), (.7, f - .4), (1.9, f)])


def trimmed(poly, size):
    """An outline with its corners cut off."""
    out = []
    for a, b, c in zip(poly[-1:] + poly[:-1], poly, poly[1:] + poly[:1]):
        for q in (a, c):
            l = math.dist(b, q)
            f = min(size, l * .32) / max(l, 1e-6)
            out.append((b[0] + (q[0] - b[0]) * f, b[1] + (q[1] - b[1]) * f))
    return out


def brick(mat, put, u0, v0, h0, u1, v1, h1, bevel=.8, edge=None):
    B.hexa(mat, put, (u0, v0, h0), (u1, v1, h1), bevel, edge)


def rune(mat, put, kind, size, h0, h1, wide, u=0., v=0.):
    """One of the four signs, each stroke `wide` and a hair higher than the last, so none shares a face with another where they cross."""
    for line in SIGNS[kind % 4]:
        for a, b in zip(line, line[1:]):
            h1 += .012
            (x0, y0), (x1, y1) = (u + a[0] * size, v + a[1] * size), (u + b[0] * size, v + b[1] * size)
            l = math.hypot(x1 - x0, y1 - y0)
            dx, dy = (x1 - x0) / l * wide / 2, (y1 - y0) / l * wide / 2
            cut(mat, put, [(x0 - dx + dy, y0 - dy - dx), (x1 + dx + dy, y1 + dy - dx), (x1 + dx - dy, y1 + dy + dx), (x0 - dx - dy, y0 - dy + dx)], h0, h1)


def bar(mat, a, b, wide, z0, z1):
    """A strip lying along x or y from a to b, places in the arena (along y a hair higher, so two don't share a face at a corner)."""
    w, z1 = wide / 2, z1 + (.012 if abs(a[1] - b[1]) > abs(a[0] - b[0]) else 0)
    B.box(mat, min(a[0], b[0]) - w, min(a[1], b[1]) - w, z0, max(a[0], b[0]) + w, max(a[1], b[1]) + w, z1)


def guardian(m, put, eyes=True, gold=True):
    """Its own face, cut in blocks: 44 wide and 46 high round the middle of `put`."""
    for s in (-1, 1):
        brick(m.stone, put, s * 16.4, -9, -1, s * 21.5, 9, 3.2, 1.1)                             # ears
        brick(m.pale, put, s * 6.6, -10, 1, s * 16, -1.6, 5.2, 1.3)                              # cheeks
        brick(m.dark, put, s * 3.8, -1.6, 0, s * 15.4, 4.6, 1.6, .2)                             # sockets
        if eyes:
            q = [(4.6 * s, -.7), (13.4 * s, .9), (13.8 * s, 3.4), (5.2 * s, 1.5)]
            cut(m.eye, put, q if s > 0 else q[::-1], 1.6, 2.2)
        brick(m.pale, put, s * .5, 4.4, 1, s * 17, 10, 7.4, 1.4)                                 # brow
    brick(m.stone, put, -16.4, -14.4, -3, 16.4, 14, 1.2, 1.4)
    brick(m.pale, put, -3.5, -8.4, 1, 3.5, 6.4, 8.6, 1.5)                                        # nose
    brick(m.dark, put, -9, -13.2, 1, 9, -10.8, 2.2, .2)                                          # mouth
    for k in range(5):  # a beard of cut stone
        a = abs(k - 2)
        brick(m.pale if k % 2 == 0 else m.stone, put, (k - 2.5) * 6.2 + .3, -23 + 2.6 * a, 0, (k - 1.5) * 6.2 - .3, -13.6, 6.4 - a, 1.1)
    brick(m.gold if gold else m.stone, put, -17.4, 10.4, 0, 17.4, 14.6, 5.4, .8)                 # headband, a stone in it
    if gold:
        cut(m.eye, put, [(-3.2, 12.5), (0, 9.6), (3.2, 12.5), (0, 15.4)], 4, 6.8)
    for k in (-1, 0, 1):  # crest
        brick(m.stone if k else m.pale, put, k * 9.6 - 4.4, 14.8, 0, k * 9.6 + 4.4, 20.6 + (2.6 if k == 0 else 0), 3.6, 1.1)


def drift(mat, e, seed, least=.46, wide=1.):
    """Sand or grit blown against a wall's foot, in patches."""
    for k in range(int(e.len / 5)):
        s = (k + .5) * 5
        x, y = e.world(s)
        f = soft(x, y, 74, seed) - least
        if f <= 0:
            continue
        a, b = e.world(s + 3 * (dice(x, y, 51) - .5), -1.)
        turn = math.degrees(math.atan2(e.t.y, e.t.x))
        blob(mat, on_top(a, b, -.4), (0, 0, 0), (10 + 8 * dice(x, y, 52), (4 + 26 * f) * wide, .8 + 9 * f), turn + 14 * (dice(x, y, 53) - .5), 16, 5, 0)


def free(e, s, l):
    return l > 60 and not lamped(e, s, l)


# --- materials --------------------------------------------------------------------------------------------------------------------------

def strata(name, a, b, c, rough=.9):
    """Bedded rock: bands of two colours, stained with a third."""
    m = Mat(name, a, rough, 0., spec=.25)
    p = m.n('ShaderNodeMapping')
    p.inputs['Scale'].default_value = (.16, .16, 2.3)
    m.link(m.coords(), p.inputs[0])
    f = m.n('ShaderNodeTexNoise', Scale=1.5, Detail=5., Roughness=.62, Distortion=.35)
    m.link(p.outputs[0], f.inputs['Vector'])
    mid, fine = noise(m, 2.4, 6., .68), noise(m, 26., 3.)
    col = mix(m, ramp(m, f.outputs[0], .42, .56, 0, 1), a, b)
    col = mix(m, ramp(m, mid, .48, .72, 0, .55), col, c)
    m.link(col, 'Base Color')
    bump(m, (f.outputs[0], .6, .05), (mid, .4, .03), (fine, .18, .008))
    return m.m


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


# --- colossus_temple: what it guarded --------------------------------------------------------------------------------------------------------------

def tablet(m, e, mid, kind):
    """A slab bolted to the wall like the ones on its shoulders: gold edge, four bolts, a lit sign."""
    put, k = on_face(e, mid, 33), 3.4
    B.on(m.dark, e, mid - 21, mid + 21, -2, .8, 11.6, 54.4, .8)
    stone(m.slab, put, [(-19.6 + k, -20), (19.6 - k, -20), (19.6, -20 + k), (19.6, 20 - k), (19.6 - k, 20), (-19.6 + k, 20), (-19.6, 20 - k), (-19.6, -20 + k)], [(0, 0), (0, 2.8), (1.3, 4.)])
    for u0, v0, u1, v1 in ((-15.4, -16, 15.4, -14.6), (-15.4, 14.6, 15.4, 16), (-15.4, -16, -14, 16), (14, -16, 15.4, 16)):
        brick(m.gold, put, u0, v0, 3.6, u1, v1, 4.9, .3)
    for u in (-14.7, 14.7):
        for v in (-15.3, 15.3):
            B.lathe(m.bronze, put(u, v, 4), e.n.to_3d(), [(2.5, 0), (2.5, 1.4), (1.6, 2.3), (.01, 2.4)], 8)
    rune(m.bronze, put, kind, 5., 3.8, 4.5, 3.4)
    rune(m.light, put, kind, 5., 4.4, 4.9, 1.9)


def heart(m, e, s, z=45):
    """The light in its breast, as a lamp: a gold ring, an amber stone."""
    p, n = e.at(s, 1.6, z), e.n.to_3d()
    B.on(m.pale, e, s - 10.4, s + 10.4, -2, 1.8, z - 11, z + 11, 1.4)
    B.lathe(m.gold, p, n, [(8.6, 0), (8.8, 1.5), (7.6, 2.8), (5.8, 2.6), (5.2, .6)], 24)
    B.lathe(m.lamp, p, n, [(5.2, 1.), (4.2, 3.4), (2.2, 4.9), (.01, 5.3)], 8)
    for k in range(8):
        a = 2 * math.pi * (k + .5) / 8
        B.lathe(m.bronze, on_face(e, s, z)(7.3 * math.cos(a), 7.3 * math.sin(a), 4.2), n, [(.9, 0), (.8, .8), (.01, 1.1)], 7)


def fret(mat, p, q, d, n, z):
    """A stepped key run down the middle of a wall's top."""
    at_ = lambda t, o: tuple(p + d * t + n * o)
    long = (q - p).length
    k = max(1, round((long - 8) / 26))
    w = (long - 8) / k
    bar(mat, at_(4, -8), at_(long - 4, -8), 1.3, z, z + .5)
    bar(mat, at_(4, 8), at_(long - 4, 8), 1.3, z, z + .5)
    for i in range(k):
        t = 4 + i * w + w * .12
        path = [(0, -4.6), (0, 4.6), (.62, 4.6), (.62, -1.6), (.28, -1.6), (.28, 1.4)]
        for (a, b), (c, f) in zip(path, path[1:]):
            bar(mat, at_(t + a * w, b), at_(t + c * w, f), 1.3, z, z + .5)


def colossus_temple():
    m = SimpleNamespace()
    m.reds = [concrete('Red stone %d' % k, c, stain=.5, rough=.85) for k, c in enumerate(((.335, .190, .150), (.375, .222, .172), (.295, .165, .135), (.350, .212, .178)))]
    m.stone, m.pale, m.dark = m.reds[1], concrete('Red stone, dressed', (.455, .285, .215), stain=.4, rough=.75), concrete('Red stone, shadowed', (.150, .088, .080), stain=.4)
    m.inlay, m.carved = painted('Worn inlay', (.56, .41, .235), .5, .25, .14, (.24, .21, .20)), concrete('Carved stone', (.60, .405, .300), stain=.35, rough=.7)
    m.slab, m.joint = concrete('Tablet', (.290, .170, .145), stain=.35, rough=.7), concrete('Sand in the joints', (.27, .195, .140), stain=.3, rough=.95)
    m.gold, m.bronze = painted('Temple gold', (.80, .55, .20), .30, .85, .06, (.42, .26, .12)), painted('Dull bronze', (.33, .235, .150), .42, .7, .10, (.17, .16, .14))
    m.light, m.dim, m.eye, m.lamp = glow('Sign light', AMBER, 5.), glow('Lid light', AMBER, 1.5), glow('Eye light', AMBER, 5.), glow('Heart light', (1., .72, .32), 26.)
    m.sand, red = concrete('Sand', (.47, .345, .235), stain=.25, rough=.96), glow('Red', RED, 14.)
    m.lid = [concrete('Temple top %d' % k, c, stain=.5, rough=.88) for k, c in enumerate(((.255, .150, .125), (.285, .172, .140), (.230, .135, .115)))]

    for pts, hole in LOOPS:
        B.sweep(m.dark, pts, [(-3.8, -10), (-3.8, 64)])
        B.sweep(m.reds[2], pts, [(3.4, -10), (3.4, 4.4), (2.6, 5.2), (2., 5.2), (2., 8.4), (1.2, 9.2), (-3.8, 9.2)])
        B.sweep(m.gold, pts, [(-3.8, 57.2), (.9, 57.2), (1.1, 57.5), (1.1, 59.), (.9, 59.2), (-3.8, 59.2)])
        B.sweep(m.pale, pts, [(-3.8, 59.2), (1.5, 59.2), (1.8, 59.6), (1.8, 63.4), (3.4, 63.4), (3.8, 64), (3.8, 70.8), (2.8, 72), (.6, 72)])
        B.sweep(m.lid[0], pts, [(.6, 72.), (-.2, 71.3), (-3.6, 71.3)])
    B.fill(m.dark, LOOPS, -3.6, 70.8)
    for e in SHORT:
        masonry(m.reds, e, .15, e.len - .15, 9, 57.4)
    for e in SEAMS:
        for a, b in pads(e):
            masonry(m.reds, e, max(a, .15), min(b, e.len - .15), 9, 57.4)
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid, a, b = dice(x, y, 3), s + l / 2, max(s, .15), min(s + l, e.len - .15)
            if free(e, s, l) and r < .30:  # its face, watching
                masonry(m.reds, e, a, mid - 23, 9, 57.4)
                masonry(m.reds, e, mid + 23, b, 9, 57.4)
                B.on(m.dark, e, mid - 23, mid + 23, -3.8, -2.4, 9, 57.4)
                guardian(SimpleNamespace(**{**vars(m), 'pale': m.carved, 'stone': m.pale}), on_face(e, mid, 33))
                p = e.at(mid, 15, 60)
                spot(p, e.at(mid, 1, 30), AMBER, 55, 100, .2, 1.)
            elif free(e, s, l) and r < .66:
                masonry(m.reds, e, a, b, 9, 57.4)
                tablet(m, e, mid, int(dice(x, y, 5) * 4))
                p = e.at(mid, 9, 36)
                spot(p, p + e.n.to_3d() + Vector((0, 0, -1.05)), AMBER, 70, 130, .3, 1.)
            else:
                masonry(m.reds, e, a, b, 9, 57.4)
        for s in sorted({round(v, 1) for s, l in e.modules(72.) for v in (s, s + l) if 5 < v < e.len - 5}):  # buttresses on the joints, banded like its arms
            if any(q is e and abs(t - s) < 12 for q, t in LAMPS):
                continue
            for z0, z1, w, d in ((9, 24.4, 6., 4.2), (28.2, 42.4, 5.4, 3.5), (42.8, 57.3, 4.9, 2.9)):
                B.on(m.pale if z0 > 25 else m.stone, e, s - w, s + w, -2, d, z0, z1, .9)
            B.on(m.gold, e, s - 6.5, s + 6.5, -2, 4.7, 24.6, 28., .6)
            for u in (-4, 4):
                B.lathe(m.bronze, e.at(s + u, 4.6, 26.3), e.n.to_3d(), [(1., 0), (.9, .7), (.01, 1.)], 7)
    for e, s in LAMPS:
        heart(m, e, s)
        q = e.at(s, 13, 50)
        spot(q, q + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (1., .68, .34), 185, 150, .2, 1.)

    # the tops: flags, a bronze key down the long walls; the rim in stepped battlements, a gold-tipped needle at every fifth
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        B.box(m.lid[int(dice(x0, y0, 21) * 3)], x0 + .3, y0 + .3, 69, x1 - .3, y1 - .3, 71.9 + .3 * dice(x0, y0, 22), .6)
    for p, q, d, n, rim in tops():
        if not rim:
            fret(m.inlay, p, q, d, n, 72.1)
            continue
        for k in range(int((q - p).length / 36) + 1):
            c = p + d * k * 36
            hx, hy = lambda w: abs(d.x) * w + abs(n.x) * 8, lambda w: abs(d.y) * w + abs(n.y) * 8
            if k % 5 == 2:
                B.box(m.pale, c.x - 9, c.y - 9, 71, c.x + 9, c.y + 9, 77, 1.)
                B.lathe(m.stone, at(c.x, c.y, 77), Vector((0, 0, 1)), [(8.4, 0), (6., 21)], 4, None)
                B.lathe(m.gold, at(c.x, c.y, 98), Vector((0, 0, 1)), [(6.4, 0), (6.2, .8), (.01, 7.5)], 4)
                continue
            for w, z0, z1 in ((13.5, 71, 77.4), (9, 77.4, 82.6), (4.4, 82.6, 87.4)):
                B.box(m.pale if z0 > 80 else m.stone, c.x - hx(w), c.y - hy(w), z0, c.x + hx(w), c.y + hy(w), z1, .9)

    # the floor: dark flags, sand in their joints, a sign worn into one here and there, the temple's square in bronze in the middle
    flags = [concrete('Dark flag %d' % k, c, .08, .45, .62) for k, c in enumerate(((.150, .143, .155), (.172, .163, .174), (.130, .125, .138)))]
    worn = stencil('Worn sign', (.27, .235, .225), .7)
    B.box(m.joint, -120, -20, -4, 1720, 920, -.6)
    for x, y in TILES + [(782, y) for y in range(18, 882, 72)]:
        w, r = 36 if x == 782 else 72, dice(x, y)
        parts = [(0, 0, w, 72)] if r < .36 else [(0, 0, w, 36), (0, 36, w, 72)] if r < .56 or w == 36 else [(0, 0, 36, 72), (36, 0, 72, 72)] if r < .74 else [(0, 0, 44, 40), (44, 0, 72, 40), (0, 40, 28, 72), (28, 40, 72, 72)]
        for k, (a, b, c, d) in enumerate(parts):
            B.box(flags[int(dice(x + k, y, 3) * 3)], x + a + .55, y + b + .55, -4, x + c - .55, y + d - .55, -.12 * dice(x, y + k, 9), .8)
        if len(parts) == 1 and w == 72 and dice(x, y, 5) < .34 and max(abs(x + 36 - 800), abs(y + 36 - 450)) > 130:
            rune(worn, on_top(x + 36, y + 36, 0), int(dice(x, y, 6) * 4), 9., 0, .06, 3.)
    mid = on_top(800, 450, 0)
    for r, w in ((112, 2.6), (104, 1.1)):  # a square with stepped corners
        k = 22
        ring = [(r - k, r), (r - k, r - k / 2), (r - k / 2, r - k / 2), (r - k / 2, r - k), (r, r - k)]
        path = [q for t in range(4) for q in ([(-b, a) for a, b in ring][::-1] if t == 1 else [(-a, -b) for a, b in ring] if t == 2 else [(b, -a) for a, b in ring][::-1] if t == 3 else ring)]
        path = sorted_ring(path)
        for a, b in zip(path, path[1:] + path[:1]):
            bar(m.inlay, (800 + a[0], 450 - a[1]), (800 + b[0], 450 - b[1]), w, 0, .09)
    for k, (u, v) in enumerate(((-52, 52), (52, 52), (-52, -52), (52, -52))):
        rune(m.inlay, mid, k, 13., 0, .09, 3.6, u, v)
    for r, w in ((26, 2.4), (15, 1.4)):
        for a in range(4):
            u, v = [(r, 0), (0, r), (-r, 0), (0, -r)][a], [(r, 0), (0, r), (-r, 0), (0, -r)][(a + 1) % 4]
            l = math.dist(u, v)
            nx, ny = (v[1] - u[1]) / l * w / 2, (u[0] - v[0]) / l * w / 2
            cut(m.inlay, mid, [(u[0] + nx, u[1] + ny), (v[0] + nx, v[1] + ny), (v[0] - nx, v[1] - ny), (u[0] - nx, u[1] - ny)], 0, .09 + a % 2 * .012)
    for e in EDGES:
        drift(m.sand, e, 3, .40, 1.15)

    for p in D['props']:  # offering stones, banded in gold, a sign on the lid
        x, y = p['pos']
        h, z = p['hw'] - 1.2, 33
        B.box(m.slab, x - h + 1.4, y - h + 1.4, 0, x + h - 1.4, y + h - 1.4, z - 3, 1.2)
        pts, sides = around(x, y, h)
        for z0, z1 in ((4, 8), (z - 11, z - 7)):
            B.sweep(m.gold, pts, [(-1.6, z0), (.1, z0), (.5, z0 + .5), (.5, z1 - .5), (.1, z1), (-1.6, z1)])
        for e in sides:
            for s in (h * .35, h, h * 1.65):
                for q in (6, z - 9):
                    B.lathe(m.bronze, e.at(s, .5, q), e.n.to_3d(), [(1.1, 0), (.9, .6), (.01, .8)], 7)
        B.box(m.pale, x - h, y - h, z - 5, x + h, y + h, z, 1.6)
        for a, b in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))):
            bar(m.gold, (x + a[0] * h * .72, y + a[1] * h * .72), (x + b[0] * h * .72, y + b[1] * h * .72), 1.5, z - .2, z + .7)
        rune(m.dim, on_top(x, y, z), int(dice(x, y, 7) * 4), 4.4, 0, .5, 1.9)
    turret_mounts(m.bronze, m.gold, red)
    beyond((.030, .022, .020), (1., .7, .4), bright=.0)
    world((.50, .46, .62), .62)
    key((1., .87, .74), 3.5, 2.6)
    return .5


def sorted_ring(path):
    """Corners round the origin, in order: by side, then along it."""
    return sorted(path, key=lambda q: math.atan2(q[1], q[0]))


# --- quarry: where it was dug up -----------------------------------------------------------------------------------------------------------

def drilled(mat, e, a, b, z0, z1, d, every=17., r=1.1):
    """A face split off along a row of drill holes: half of each is left in it."""
    n = max(1, round((b - a) / every))
    line = [(a, -4), (a, d)]
    for k in range(n):
        c = a + (k + .5) * (b - a) / n
        line += [(c - r * math.cos(math.pi * t / 6), d - r * math.sin(math.pi * t / 6)) for t in range(7)]
    line += [(b, d), (b, -4)]
    B.put(mat, [e.at(s, q, z) for z in (z0, z1) for s, q in line], [(i, i + 1, i + 1 + len(line), i + len(line)) for i in range(len(line) - 1)] + [tuple(range(len(line), 2 * len(line)))])


def ladder(mat, e, s, high, wide=9., foot=9.):
    for u in (-wide / 2, wide / 2):
        B.tube(mat, [e.at(s + u, foot, 0), e.at(s + u, 2.6, high)], .9, 7)
    for k in range(1, int(high / 7)):
        t = k * 7 / high
        B.tube(mat, [e.at(s - wide / 2, foot + (2.6 - foot) * t, k * 7), e.at(s + wide / 2, foot + (2.6 - foot) * t, k * 7)], .65, 6)


def pick(haft, steel, put, long=30.):
    """A pickaxe in the frame `put`, its haft along v."""
    string(haft, [put(0, -long / 2, 1.6), put(.4, 0, 1.8), put(0, long / 2, 1.6)], [1.1, .9, 1.2], 8)
    arc = [(12.5 * t, long / 2 - 1.5 - 4.6 * t * t) for t in (k / 8 for k in range(-8, 9))]
    cut(steel, put, [(u, v - 1.5 * (1 - abs(u) / 14)) for u, v in arc] + [(u, v + 1.5 * (1 - abs(u) / 14)) for u, v in arc[::-1]], .8, 2.8)


def cart(m, p, d, n):
    """An ore cart on a wall's track, heaped with stone."""
    f = lambda u, v, h: at(p.x + d.x * u + n.x * v, p.y + d.y * u + n.y * v, 72 + h)
    for u in (-9, 9):
        for v in (-6.5, 6.5):
            B.lathe(m.iron, f(u, v - .8 * (1 if v > 0 else -1), 4.6), Vector((n.x, -n.y, 0)), [(.01, -.7), (3.2, -.7), (3.2, .7), (.01, .7)], 14)
    lo, hi = [(-13, -7.6), (13, -7.6), (13, 7.6), (-13, 7.6)], [(-16.5, -10.4), (16.5, -10.4), (16.5, 10.4), (-16.5, 10.4)]
    vs = [f(*q, 5) for q in lo] + [f(*q, 18) for q in hi] + [f(u * .93, v * .90, 18) for u, v in hi] + [f(u * .9, v * .86, 14) for u, v in hi]
    B.put(m.machine, vs, [(3, 2, 1, 0)] + [(k * 4 + i, k * 4 + (i + 1) % 4, k * 4 + 4 + (i + 1) % 4, k * 4 + 4 + i) for k in range(3) for i in range(4)])
    for k in range(9):
        a, b = dice(p.x + k, p.y, 61) - .5, dice(p.x, p.y + k, 62) - .5
        lump(m.cut[k % 2], f(a * 22, b * 12, 15.5 + 2 * dice(k, p.x, 63)), 4.6 + 2 * dice(k, p.y, 64), k + int(p.x))


def lump(mat, p, r, seed):
    """A knocked-off piece of stone."""
    import bmesh
    bm = bmesh.new()
    for k in range(16):
        a, z = 2.399 * k + seed, 1 - 2 * (k + .5) / 16
        q = r * (.82 + .3 * dice(seed, k, 65)) * U
        bm.verts.new(Vector(p) + Vector((math.sqrt(1 - z * z) * math.cos(a), math.sqrt(1 - z * z) * math.sin(a), z * .82)) * q)
    bmesh.ops.convex_hull(bm, input=bm.verts)
    bm.verts.index_update()
    B.put(mat, [v.co.copy() for v in bm.verts], [tuple(v.index for v in f.verts) for f in bm.faces])
    bm.free()


def quarry():
    m = SimpleNamespace()
    m.rock = [strata('Bedded rock %d' % k, *c) for k, c in enumerate((((.300, .262, .245), (.375, .285, .225), (.200, .170, .165)), ((.330, .290, .268), (.300, .235, .200), (.215, .185, .178)), ((.270, .240, .230), (.350, .272, .222), (.185, .160, .158))))]
    m.cut = [concrete('Cut stone %d' % k, c, stain=.4, rough=.85) for k, c in enumerate(((.455, .405, .355), (.415, .370, .330), (.49, .44, .385)))]
    m.split = [strata('Split rock %d' % k, *c) for k, c in enumerate((((.365, .335, .310), (.400, .350, .305), (.265, .240, .228)), ((.325, .298, .280), (.365, .315, .275), (.240, .218, .208)), ((.410, .375, .345), (.375, .330, .295), (.295, .265, .250))))]
    m.stone, m.pale, m.dark = m.cut[1], m.cut[2], concrete('Rock in shadow', (.095, .080, .080), stain=.4)
    m.beam = {w: timber('Pit prop ' + w, (.40, .275, .175), w) for w in 'xyz'}
    m.iron, m.steel = painted('Pit iron', (.115, .110, .115), .5, .7, .18, (.36, .22, .14)), painted('Rail', (.42, .41, .42), .30, .9, .14, (.32, .20, .14))
    m.machine, m.orange = painted('Machine yellow', (.80, .50, .07), .45, .3, .16, (.28, .24, .22)), Mat('Safety orange', (1., .33, .05), .6).set('Emission Color', (*lin((1., .33, .05)), 1)).set('Emission Strength', .25).m
    m.rope, chalk = timber('Rope', (.60, .48, .32), 'x', .6), stencil('Chalk', (.85, .83, .78), .45)
    m.board, ink = painted('Notice', (.90, .62, .10), .55, 0., .10, (.35, .30, .26)), Mat('Notice ink', (.045, .04, .04), .7).m
    m.flood, m.bulb, red = glow('Floodlight', (1., .93, .80), 45.), glow('Bulb', (1., .74, .40), 24.), glow('Red', RED, 14.)
    way = lambda e: 'x' if abs(e.t.x) > .5 else 'y'

    for pts, hole in LOOPS:
        B.sweep(m.dark, pts, [(-3.8, -10), (-3.8, 66)])
        B.sweep(m.cut[1], pts, [(-3.8, 61), (1.6, 61), (2.4, 61.8), (2.4, 70.4), (1.4, 71.6), (-3, 71.6)])
    B.fill(m.cut[1], LOOPS, -3, 71.)
    for e in SHORT:
        masonry(m.rock, e, .15, e.len - .15, -3, 61, 24, 3.4)
    for e in SEAMS:
        for a, b in pads(e):
            masonry(m.rock, e, max(a, .15), min(b, e.len - .15), -3, 61, 24, 3.4)
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid, a, b, yes = dice(x, y, 3), s + l / 2, max(s, .15), min(s + l, e.len - .15), free(e, s, l)
            rough = lambda u, v: masonry(m.rock, e, u, v, -3, 61, 24, 3.4)
            if yes and r < .24:  # one of them, half dug out, scaffolding round it
                rough(a, mid - 21)
                rough(mid + 21, b)
                B.on(m.dark, e, mid - 21, mid + 21, -3.8, -2.6, -3, 61)
                put = on_face(e, mid, 31)
                guardian(m, lambda u, v, h: put(u * math.cos(.09) - v * math.sin(.09), u * math.sin(.09) + v * math.cos(.09), h + .4), False, False)
                for u in (-27, 27):
                    B.tube(m.beam['z'], [e.at(mid + u, 9.4, -1), e.at(mid + u, 9.4, 63)], 1.35, 8)
                for z in (14, 53):
                    B.tube(m.beam[way(e)], [e.at(mid - 31, 10.4, z), e.at(mid + 31, 10.4, z)], 1.1, 7)
                    for u in (-27, 27):
                        B.on(m.rope, e, mid + u - 1.9, mid + u + 1.9, 7.6, 11.9, z - 1.8, z + 1.8, .8)
            elif yes and r < .42 and e.faces_you:  # a working driven into the rock, boarded up
                rough(a, mid - 20)
                rough(mid + 20, b)
                masonry(m.rock, e, mid - 20, mid + 20, 50, 61, 20, 2.6)
                B.on(m.dark, e, mid - 20, mid + 20, -4.4, -3.6, -3, 51)
                for u in (-1, 1):
                    B.on(m.beam['z'], e, mid + u * 15, mid + u * 20.5, -3.6, 3.4, -2, 45, .7)
                B.on(m.beam[way(e)], e, mid - 24, mid + 24, -3.6, 4.4, 44.4, 51, .8)
                q = on_face(e, mid, 0)
                for v, t in ((14, .10), (29, -.13)):
                    brick(m.beam[way(e)], lambda u, w, h, v=v, t=t: q(u * math.cos(t) - w * math.sin(t), v + u * math.sin(t) + w * math.cos(t), h), -21, -2.8, 1.6, 21, 2.8, 3., .4)
                B.on(m.board, e, mid - 13, mid + 13, 3, 3.8, 18, 26.6, .4)
                text('KEEP OUT', 5.6, ink, e.frame(mid, 3.95, 22.2))
                lit(e.at(mid, -1.4, 40), (1., .70, .36), 10)
            elif yes and r < .72 or l > 60 and r > .86:  # split off along the drill holes
                q = a + (b - a) * (.42 + .2 * dice(x, y, 12))
                for u, v, c in ((a + .3, q - .5, 0), (q + .5, b - .3, 1)):
                    z = 22 + 18 * dice(x, y + c, 13)
                    drilled(m.split[c], e, u, v, -3, z - .5, .8 + 3.4 * dice(x + c, y, 14))
                    drilled(m.split[(c + 1) % 3], e, u, v, z + .5, 61, -.6 + 3. * dice(x + c, y, 15))
                if yes and r < .54:
                    ladder(m.beam['z'], e, mid + 14, 66)
                    if e.faces_you:
                        text('%d' % (1 + int(dice(x, y, 5) * 48)), 13, chalk, e.frame(mid - 12, 2.8, 44))
                elif yes:
                    for u, t in ((-12, .22), (9, -.18)):
                        q = on_face(e, mid + u, 33)
                        pick(m.beam['z'], m.steel, lambda a, b, h, q=q, t=t: q(a * math.cos(t) - b * math.sin(t), a * math.sin(t) + b * math.cos(t), h + 2.4))
            else:
                rough(a, b)
        for s in sorted({round(v, 1) for s, l in e.modules(72.) for v in (s, s + l) if 5 < v < e.len - 5}):  # pit props on the joints
            if not any(q is e and abs(t - s) < 12 for q, t in LAMPS) and dice(*e.world(s), 16) < .7:
                B.on(m.beam['z'], e, s - 3.6, s + 3.6, -2, 5., -2, 56, .9)
                B.on(m.beam[way(e)], e, s - 11, s + 11, -2, 5.6, 56, 61, .9)
    for e, s in LAMPS:  # a floodlight on an arm
        B.on(m.iron, e, s - 3, s + 3, -1, 4.4, 44, 58, .6)
        B.tube(m.iron, [e.at(s, 3.6, 51), e.at(s, 9, 54.4)], 1.1, 8)
        put = lambda u, v, h: e.at(s + u, 11 + h * math.cos(.7) - v * math.sin(.7), 53 - h * math.sin(.7) - v * math.cos(.7))
        brick(m.machine, put, -8, -5, -3, 8, 5, 2, .9)
        brick(m.flood, put, -6.6, -3.7, 1.9, 6.6, 3.7, 2.4, 0)
        for u in (-8, 8):
            brick(m.iron, put, u - .5, -5.6, 1.2, u + .5, 5.6, 3.4, .2)
        q = e.at(s, 16, 48)
        spot(q, q + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (1., .90, .74), 215, 150, .2, 1.)

    # the tops: sawn stone, the crew's track on the long walls and a cart left on it; an orange net and a string of bulbs round the rim
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        B.box(m.cut[int(dice(x0, y0, 21) * 2)], x0 + .4, y0 + .4, 69, x1 - .4, y1 - .4, 71.6 + .5 * dice(x0, y0, 22), .7)
    for t, (p, q, d, n, rim) in enumerate(tops()):
        long = (q - p).length
        if not rim:
            for k in range(int(long / 11) + 1):
                c = p + d * (k * 11)
                bar(m.beam['y' if abs(d.x) > .5 else 'x'], tuple(c - n * 9.6), tuple(c + n * 9.6), 4.2, 71.9, 73.2)
            for o in (-6.5, 6.5):
                bar(m.steel, tuple(p + n * o), tuple(q + n * o), 1.4, 73, 75)
            if long > 200:
                cart(m, p + d * (long * (.25 + .5 * dice(p.x, p.y, 24))), d, n)
            continue
        tip = [p + d * min(long, k * 36) for k in range(int(long / 36) + 1)]
        for c in tip:
            B.lathe(m.iron, at(c.x, c.y, 71), (0, 0, 1), [(1.1, 0), (1.1, 25), (.01, 25.6)], 8)
        for a, b in zip(tip, tip[1:]):
            net = lambda f, z: at(a.x + (b.x - a.x) * f, a.y + (b.y - a.y) * f, 72 + z)
            for z in (3, 18):
                B.tube(m.orange, [net(0, z), net(1, z)], .5, 5)
            for k in range(-3, 8):
                for u in (1, -1):
                    f0, f1 = k / 8, (k + 3.4) / 8
                    lo, hi = max(0., f0), min(1., f1)
                    if hi - lo > .02:
                        z0, z1 = 3 + 15 * (lo - f0) / (f1 - f0), 3 + 15 * (hi - f0) / (f1 - f0)
                        B.tube(m.orange, [net(lo if u > 0 else 1 - lo, z0), net(hi if u > 0 else 1 - hi, z1)], .3, 4)
            sag = [net(k / 6, 24.4 - 5 * 4 * (k / 6) * (1 - k / 6)) for k in range(7)]
            B.tube(m.iron, sag, .3, 5)
            for k in (1, 3, 5):
                B.lathe(m.bulb, sag[k] - Vector((0, 0, 2.6 * U)), (0, 0, 1), [(.01, -1.3), (1.1, -.6), (1.1, .6), (.4, 1.7)], 8)

    # the floor: rolled grit, wheel ruts of old, the crew's track down the middle flush with it, paint
    grit = concrete('Rolled grit', (.200, .182, .172), .18, .7, .92)
    B.box(grit, -120, -20, -4, 1720, 920, 0)
    plates = [painted('Road plate', (.165, .165, .172), .45, .7, .16, (.30, .20, .15)), painted('Road plate, darker', (.135, .135, .145), .45, .7, .16, (.28, .19, .15))]
    for x, y in TILES:
        if dice(x, y, 5) < .13:
            B.box(plates[int(dice(x, y, 6) * 2)], x + 2, y + 2, -1, x + 70, y + 70, .3, .5)
            for u in range(5):
                for v in range(5):
                    w = (3.2, .7) if (u + v) % 2 else (.7, 3.2)
                    B.box(plates[0], x + 12 + u * 12 - w[0], y + 12 + v * 12 - w[1], .3, x + 12 + u * 12 + w[0], y + 12 + v * 12 + w[1], .55, .2)
    old = timber('Trodden sleeper', (.215, .165, .130), 'y', .6, .9)
    for x in range(214, 1390, 16):
        B.box(old, x, 498, -1, x + 7, 534, .12, .3)
    for y in (505.5, 526.5):
        B.box(m.iron, 206, y - 2.2, -1, 1394, y + 2.2, .16)
        B.box(m.steel, 206, y - .8, -1, 1394, y + .8, .4, .2)
    paint = stencil('Pit paint', (.60, .36, .17), .85)
    for x0, y0, x1, y1 in crate_bays():
        for a in ((x0, y0, x1, y0 + 2.6), (x0, y1 - 2.6, x1, y1), (x0, y0, x0 + 2.6, y1), (x1 - 2.6, y0, x1, y1)):
            B.box(paint, a[0], a[1], .02, a[2], a[3], .06)
    for s, x, y, z in (('LEVEL 5', 420, 420, 34), ('FACE C', 1180, 420, 34)):
        text(s, z, paint, floor(x, y))
    fines = concrete('Fines', (.300, .262, .235), stain=.3, rough=.96)
    for e in EDGES:
        drift(fines, e, 5, .50, .8)

    for p in D['props']:  # a sawn block on a pallet, strapped, its number chalked on
        x, y = p['pos']
        h, z = p['hw'] - .8, 34
        for k in range(3):
            B.box(m.beam['x'], x - h, y - h + k * (h - 3), 0, x + h, y - h + k * (h - 3) + 6, 3, .4)
        for k in range(5):
            B.box(m.beam['y'], x - h + k * (h - 3.4) / 2 * 1., y - h, 3, x - h + k * (h - 3.4) / 2 + 6.8, y + h, 5, .4)
        g = m.cut[2] if dice(x, y, 8) < .5 else m.cut[0]
        B.box(g, x - h + 2, y - h + 2, 5, x + h - 2, y + h - 2, z, 1.6)
        for u in (-h * .56, h * .56):
            B.tube(m.orange, [at(x + u, y + h - 1.6, 4), at(x + u, y + h - 1.6, z - .6), at(x + u, y + h - 3, z + .5), at(x + u, y - h + 3, z + .5), at(x + u, y - h + 1.6, z - .6), at(x + u, y - h + 1.6, 4)], .9, 6)
        text('C%d' % (10 + int(dice(x, y, 4) * 80)), 9, ink, floor(x, y, z + .05, 8 * (dice(x, y, 9) - .5)))
    turret_mounts(m.iron, m.steel, red)
    beyond((.030, .027, .026), (1., .7, .4), bright=.0)
    world((.46, .54, .68), .72)
    key((1., .93, .84), 3.9, 2.9)
    return .4


# --- basalt: the deep it was cut from -------------------------------------------------------------------------------------------------------

def crystals(m, put, n, size, seed, lean=.5):
    """A cluster of amber crystals growing out of `put` along h."""
    for k in range(n):
        a, r = 2.4 * k + seed, (0 if k == 0 else .35 + .5 * dice(seed, k, 71)) * size
        long, fat = size * (2.3 if k == 0 else .9 + 1.1 * dice(seed, k, 72)), size * (.40 if k == 0 else .26 + .12 * dice(seed, k, 73))
        o = put(r * math.cos(a), r * math.sin(a), -1)
        tip = put(r * math.cos(a) * (1 + lean * 1.6), r * math.sin(a) * (1 + lean * 1.6), long) - o
        B.lathe(m.crystal[k % 2], o, tip, [(fat * .8, 0), (fat, long * .66), (fat * .97, long * .74), (fat * .12, long), (.01, long)], 6)


def basalt():
    m = SimpleNamespace()
    m.rock = [black_rock('Basalt %d' % k, c) for k, c in enumerate(((.150, .150, .172), (.178, .176, .198), (.124, .125, .146), (.165, .155, .170)))]
    m.crystal = [Mat('Amber %d' % k, c, .10, 0., spec=.8, coat=1.).set('Emission Color', (*lin(c), 1)).set('Emission Strength', f).m for k, (c, f) in enumerate((((1., .76, .26), .55), ((1., .62, .15), .42)))]
    deep, vein, red = magma('Magma', (1., .46, .03), (.95, .12, .005), 2.3, .50, 1.7), magma('Magma in the cracks', (1., .52, .07), (.95, .22, .02), 2.8, .66, .8), glow('Red', RED, 14.)
    iron = painted('Black iron', (.085, .080, .090), .42, .7, .08, (.25, .20, .20))

    for pts, hole in LOOPS:
        B.sweep(deep, pts, [(-7.5, -10), (-7.5, 60)])
        B.sweep(m.rock[2], pts, [(1.6, -10), (1.6, 1.4), (.6, 2.4), (-6, 2.4)])
    B.fill(vein, LOOPS, -4, 64)

    # columns packed into the walls: seeds a hair inside every face, mirrored in it, so the split between them falls on the face itself
    rng = np.random.default_rng(8)
    seeds, ghosts, side = [], [], []
    near = lambda x, y: [(e, (Vector((x, -y)) - e.a)) for e in EDGES]
    for j in range(-3, 76):
        for i in range(-10, 136):
            x, y = -118 + 14.4 * (i + .5 * (j % 2)) + rng.uniform(-3.4, 3.4), -18 + 12.6 * j + rng.uniform(-3., 3.)
            if not solid(x, y):
                continue
            hit = []
            for e, v in near(x, y):
                s, d = v.dot(e.t), v.dot(e.n)
                if -17 < d <= 0 and -3 < s < e.len + 3:
                    hit.append((e, s, -d))
            if any(d < 4.6 for _, _, d in hit):
                continue
            seeds.append((x, y))
            side.append(min(hit, key=lambda h: h[2]) if hit else None)
            for e, s, d in hit:
                ghosts.append(e.world(s, d))
    vents = [(e, s) for e, s in LAMPS]
    tall = {}
    for k, p in shares(seeds + ghosts, lambda s: [(s[0] - 15, s[1] - 15), (s[0] + 15, s[1] - 15), (s[0] + 15, s[1] + 15), (s[0] - 15, s[1] + 15)], len(seeds), 16):
        x, y = seeds[k]
        front, rim = side[k], x < -84 or x > 1684 or y < 16 or y > 884
        top, gap, push = 71.4 + 2.4 * (dice(x, y, 81) - .4), .26, Vector((0, 0))
        if rim:
            top += 26 * dice(x, y, 82) ** 2.2
        if front and front[2] < 10:
            e, s, d = front
            wx, wy = e.world(s)
            hole = min([abs(s - t) for q, t in vents if q is e] or [99])
            if hole < 15:  # broken off: the magma behind it shows
                top = 9 + 2. * hole + 17 * dice(x, y, 83)
                if hole > 6 and dice(x, y, 89) < .3:
                    top = 71.4
            elif e.len > 60 and soft(wx, wy, 60, 7) > .78:
                top = 38 + 22 * dice(x, y, 83)
            else:
                push = e.n * (2.6 * dice(x, y, 84))
        q = [(u + push.x, -v + push.y) for u, v in p][::-1]
        if front:
            q = trimmed(q, 3.4)
        rings, z = [(gap, -10)], 10 + 26 * dice(x, y, 85)
        while z < top - 6:  # the joints across it
            rings += [(gap, z - .5), (gap + .55, z), (gap, z + .5)]
            z += 22 + 24 * dice(x, z, 86)
        stone(m.rock[int(dice(x, y, 87) * 4)], lambda u, v, h: at(u, -v, h), q, rings + [(gap, top - 1.3), (gap + .8, top)])
    for e, s in LAMPS:
        p = e.at(s, 6, 40)
        spot(p, p + e.n.to_3d() * .9 + Vector((0, 0, -1.2)), (1., .42, .16), 260, 155, .3, 1.)
        lit(e.at(s, -3.4, 46), MAGMA, 26, .1)
    for e in SEAMS:  # amber growing out of the rock
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            if free(e, s, l) and dice(x, y, 3) < .40:
                u, z = s + l / 2 + 24 * (dice(x, y, 5) - .5), 12 + 20 * dice(x, y, 6)
                crystals(m, lambda a, b, h: e.at(u + a * 1.2, 1 + b * .3 + h * .34, z + b * .4 + h), 7, 9., int(x + y), .22)
                p = e.at(u, 13, z + 10)
                spot(p, p + e.n.to_3d() + Vector((0, 0, -1.2)), AMBER, 80, 150, .3, 1.)
    for p, q, d, n, rim in tops():
        for k in range(int((q - p).length / 90)):
            c = p + d * (k * 90 + 30 + 40 * dice(p.x + k, p.y, 74)) + n * 10 * (dice(p.x, p.y + k, 75) - .5)
            if dice(c.x, c.y, 76) < (.8 if rim else .34):
                crystals(m, on_top(c.x, c.y, 72), 6, 10. if rim else 6.4, int(c.x + c.y))

    # the floor: the same columns worn flat, black, no light in their joints
    ground = [black_rock('Worn basalt %d' % k, c, .46) for k, c in enumerate(((.094, .096, .114), (.108, .110, .128), (.083, .085, .102), (.101, .099, .114)))]
    B.box(Mat('Joint', (.030, .030, .038), .9).m, -120, -20, -4, 1720, 920, -.7)
    spots = [(-112 + 27 * (i + .5 * (j % 2)) + rng.uniform(-5, 5), -14 + 23.4 * j + rng.uniform(-4.5, 4.5)) for j in range(41) for i in range(70)]
    for k, p in shares(spots, lambda s: [(s[0] - 24, s[1] - 24), (s[0] + 24, s[1] - 24), (s[0] + 24, s[1] + 24), (s[0] - 24, s[1] + 24)]):
        x, y = spots[k]
        if all(solid(x + a, y + b) for a in (-14, 14) for b in (-14, 14)):
            continue
        z = -.3 * dice(x, y, 88)
        stone(ground[int(dice(x, y, 87) * 4)], lambda u, v, h: at(u, -v, h), [(u, -v) for u, v in p][::-1], [(.4, -3), (.4, z - .9), (.95, z)])

    for p in D['props']:  # geodes: a block of basalt split open on its amber
        x, y = p['pos']
        h, z = p['hw'] - 1.4, 30
        c = .3 * h
        ring = [(-h + c, -h), (h - c, -h), (h, -h + c), (h, h - c), (h - c, h), (-h + c, h), (-h, h - c), (-h, -h + c)]
        put = on_top(x, y, 0)
        n = m.rock[int(dice(x, y, 8) * 2)]
        stone(n, put, ring, [(0, 0), (0, 8), (.7, 8.6), (0, 9.2), (0, 19), (.7, 19.6), (0, 20.2), (0, z - 1.6), (1.6, z), (5.4, z), (7, z - 4)])
        crystals(m, on_top(x, y, z - 5), 12, 9.6, int(x * 3 + y), .30)
        for e in around(x, y, h)[1]:
            u = h * (.6 + .8 * dice(x, y + e.t.x * 9, 9))
            crystals(m, lambda a, b, d, e=e, u=u: e.at(u + a, b * .3 + d * .3, 11 + b * .4 + d), 4, 3.8, int(x + e.t.x * 5), .2)
    turret_mounts(iron, m.rock[1], red)
    beyond((.018, .016, .020), (1., .5, .3), bright=.0)
    world((.42, .46, .66), .80)
    key((.86, .90, 1.), 4.0, 3.6)
    return .5

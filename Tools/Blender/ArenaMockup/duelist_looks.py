"""The arena mockup's looks for the Duelist: ballroom (the masked ball: midnight panelling, gilt, mirrors, masks), opera (the stage he fights on:
velvet, footlights, boxes with a masked audience) and maze (the palace garden by night: clipped hedges, roses, lanterns). All of them pieces
a rule can lay: panels 72 along a wall, tops 36 a side, slabs of 72 on the floor. Floors stay dark and plain: his shots are red, steel, gold and white."""
from stage import *
from types import SimpleNamespace
from chapel import FLAME, candles, clipped, cloth as cloth_, cut, pane as pane_, ringed, timber
from hive_looks import marble
from looks import LAMPS, SEAMS, cell, key, lamped, tops
from reaper_looks import SHORT, lit, pads
from wax import around, blob, on_face, on_top, soft, string


def within(e, s):
    """This lamp hangs inside the arena (outside, its light only pools on the dark deck below the last wall)."""
    x, y = e.world(s, 4)
    return -118 < x < 1718 and -18 < y < 918


# --- shapes -----------------------------------------------------------------------------------------------------------------------------

def turned(put, deg, u0=0., v0=0.):
    """The frame `put` turned in its plane, its middle moved to (u0, v0)."""
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    return lambda u, v, h: put(u0 + u * c - v * s, v0 + u * s + v * c, h)


def arch(w, sill, spring, n=14):
    """A round arch (u, v), counter-clockwise from its bottom left."""
    return [(-w / 2, sill), (w / 2, sill)] + [(w / 2 * math.cos(math.pi * k / n), spring + w / 2 * math.sin(math.pi * k / n)) for k in range(n + 1)]


def oval(a, b, n=36):
    return [(a * math.cos(2 * math.pi * k / n), b * math.sin(2 * math.pi * k / n)) for k in range(n)]


def edged(mat, put, pts, r, h=.6, n=7):
    """A round moulding along a closed shape."""
    B.tube(mat, [put(u, v, h) for u, v in pts + pts[:2]], r, n, False)


def framed(mat, e, s0, s1, z0, z1, w=1.2, d=1.):
    """A square moulding on a face."""
    for a, b, c, f in ((s0, s1, z0, z0 + w), (s0, s1, z1 - w, z1), (s0, s0 + w, z0 + w, z1 - w), (s1 - w, s1, z0 + w, z1 - w)):
        B.on(mat, e, a, b, -.5, d, c, f, .35)


def line(mat, put, a, b, w, h):
    """A flat stripe from a to b."""
    d = math.hypot(b[0] - a[0], b[1] - a[1])
    x, y = -(b[1] - a[1]) / d * w / 2, (b[0] - a[0]) / d * w / 2
    B.put(mat, [put(a[0] - x, a[1] - y, h), put(b[0] - x, b[1] - y, h), put(b[0] + x, b[1] + y, h), put(a[0] + x, a[1] + y, h)], [(0, 1, 2, 3)])


def grid(mat, rows):
    """A sheet through rows of places."""
    n = len(rows[0])
    B.put(mat, [p for r in rows for p in r], [(j * n + i, (j + 1) * n + i, (j + 1) * n + i + 1, j * n + i + 1) for j in range(len(rows) - 1) for i in range(n - 1)])


def mask(m, put, r, kind='face', h=1., face=None):
    """A mask 2r high in the frame `put`: the whole 'face', the long 'nose', or a 'half' one with wings over the eyes."""
    face = face or m.porcelain

    def high(u, v):
        if kind == 'half':
            z = .34 * math.sqrt(max(0, 1 - (u / 1.02) ** 2))
        else:
            wide = .74 * math.sqrt(max(1e-6, 1 - abs(v) ** 2.4)) * (1 - .2 * max(0, -v))
            z = .46 * math.sqrt(max(0, 1 - min(1, abs(u) / wide) ** 2.2)) * (1 - .35 * abs(v) ** 3)
        long = {'face': .20, 'nose': .78, 'half': .20}[kind]
        fall = max(0, min(1, (.34 - v) / .50)) if v > -.16 else max(0, 1 - (-.16 - v) / .07)
        z += long * fall ** 1.3 * math.exp(-(u / .115) ** 2)
        return z - .11 * math.exp(-((abs(u) - .29) / .17) ** 2 - ((v - .2) / .12) ** 2)
    at_ = lambda u, v, up=0.: put(r * u, r * v, h + r * (high(u, v) + up))
    rows = []
    for j in range(23):
        t, row = 1 - 2 * j / 22, []
        for i in range(19):
            x = -1 + 2 * i / 18
            if kind == 'half':
                lo, hi = -.16 - .10 * math.sin(math.pi * abs(x)) + .16 * math.exp(-(x / .16) ** 2), .46 + .42 * abs(x) ** 2.2
                u, v = x * 1.02, lo + (hi - lo) * (t + 1) / 2
            else:
                v = math.sin(t * math.pi / 2)
                u = x * .74 * math.sqrt(max(0, 1 - abs(v) ** 2.4)) * (1 - .2 * max(0, -v))
            row.append(at_(u, v))
        rows.append(row)
    grid(face, rows)
    rim_ = [p for p in rows[0]] + [q[-1] for q in rows[1:]] + rows[-1][::-1][1:] + [q[0] for q in rows[::-1][1:]]
    if kind == 'half':
        B.tube(m.gold, rim_, r * .055, 5, False)
    for s in (-1, 1):  # the eyes, dark, and a gold brow over each
        eye = [(s * .29 + .185 * math.cos(a), .20 + .085 * math.sin(a) + .05 * s * math.cos(a)) for a in (2 * math.pi * k / 12 for k in range(12))]
        B.put(m.void, [at_(u, v, .035) for u, v in eye] + [at_(s * .29, .20, .035)], [(k, (k + 1) % 12, 12) for k in range(12)])
        B.tube(m.gold, [at_(s * u, v, .02) for u, v in ((.08, .34), (.20, .43), (.36, .45), (.52, .36))], r * .045, 5)
    if kind != 'half':
        lips = [(.17 * math.cos(a), -.55 + (.055 if math.sin(a) < 0 else .045) * math.sin(a)) for a in (2 * math.pi * k / 10 for k in range(10))]
        B.put(m.rouge, [at_(u, v, .03) for u, v in lips] + [at_(0, -.55, .06)], [(k, (k + 1) % 10, 10) for k in range(10)])
        B.put(m.gold, [at_(u, v, .03) for u, v in ((0, .56), (.07, .70), (0, .86), (-.07, .70))], [(0, 1, 2, 3)])


def plume(mats, put, r, n, h):
    """Feathers fanned out behind a mask."""
    for k in range(n):
        a = math.radians(-58 + 116 * k / (n - 1))
        out = lambda t, bend: put(r * (math.sin(a) * t + bend * math.cos(a)), r * (.35 + math.cos(a) * t - abs(bend) * .3), h)
        long, b = 1.35 + .25 * math.cos(a), .16 * (1 if a > 0 else -1)
        string(mats[k % len(mats)], [out(.2, 0), out(long * .5, 0), out(long * .85, b * .5), out(long, b * 1.6)], [r * .05, r * .13, r * .12, r * .03], 6)


def rapier(m, put, long, h=1.5):
    """A swept-hilt rapier in the frame `put`, its point up along v."""
    k = long / 60
    p = lambda u, v, w=0.: put(u * k, v * k, h + w * k)
    cut(m.steel, lambda u, v, w: put(u * k, v * k, w), [(-1.25, -13), (1.25, -13), (.8, 26), (0, 32), (-.8, 26)], h - .3, h + .35)
    string(m.void, [p(0, -26), p(0, -14)], [1.4 * k, 1.2 * k], 7)
    blob(m.gold, put, (0, -28 * k, h), (2.3 * k, 2.3 * k, 2. * k), 0, 10, 6, -1)
    blob(m.gold, put, (0, -12.6 * k, h), (5.2 * k, 2.6 * k, 2.8 * k), 0, 12, 6, -1)
    for path, r in (([(-10, -16), (-5, -14.4), (0, -14.4), (5, -14.4), (10, -12.6)], 1.), ([(.6, -27.6), (6, -25), (7, -19), (3, -14)], .75), ([(-1, -14), (-5.4, -11), (-4.6, -7), (0, -8.6)], .7)):
        string(m.gold, [p(u, v, .4) for u, v in path], [r * k] * len(path), 6)


def crossed(m, put, long, h=1.6, shield=True):
    """Two rapiers crossed, a buckler where they meet."""
    for f in (1, -1):
        rapier(m, turned(put, 34 * f), long, h + (f > 0) * .9)
    if shield:
        k = long / 60
        blob(m.steel, put, (0, 0, h), (10.5 * k, 10.5 * k, 3.6 * k), 0, 24, 6, 0)
        ringed(m.gold, put, 8.6 * k, 10.8 * k, h + 2.3 * k, 28)
        blob(m.gold, put, (0, 0, h + 2.6 * k), (3. * k, 3. * k, 2.4 * k), 0, 14, 5, 0)


def tassel(mat, put, u, v, h, k=1.):
    string(mat, [put(u, v, h), put(u, v - 1.4 * k, h), put(u, v - 2.6 * k, h), put(u, v - 3.4 * k, h), put(u, v - 8.4 * k, h)], [.5 * k, 1.5 * k, 1.3 * k, .8 * k, 1.8 * k], 8)


def swag(mat, hem, put, u0, u1, v, drop, d=2.2, n=16, rows=9):
    """Cloth hung between two points, its folds in curves, a gold hem."""
    sheet_ = []
    for j in range(rows + 1):
        t = j / rows
        sheet_.append([])
        for i in range(n + 1):
            x = i / n
            s = 4 * x * (1 - x)
            sheet_[-1].append(put(u0 + (u1 - u0) * x, v - 2.6 * t * (1 - s) - drop * (.10 + .90 * t) * s ** .8, d + (1.5 * math.sin(math.pi * t) + .75 * math.cos(t * 8 * math.pi)) * s ** .6))
    grid(mat, sheet_)
    B.tube(hem, sheet_[-1], .65, 6)


def tail(mat, hem, put, u, v, w, long, side, d=2.4):
    """The end of a swag, hanging in folds, longer on its outer side."""
    rows = []
    for j in range(7):
        t = j / 6
        rows.append([put(u + side * w * x * (.45 + .55 * t), v - (long * (.5 + .5 * x) + 1.4 * math.cos(x * 5 * math.pi)) * t, d + 1. * math.cos(x * 5 * math.pi) * (.4 + .6 * t)) for x in (i / 15 for i in range(16))])
    grid(mat, rows if side > 0 else [r[::-1] for r in rows])
    B.tube(hem, rows[-1], .6, 5)


# --- materials --------------------------------------------------------------------------------------------------------------------------

def sums(m):
    """Arithmetic on a material's sockets."""
    def op(kind, *vals):
        q = m.n('ShaderNodeMath', operation=kind)
        for i, v in enumerate(vals):
            if isinstance(v, (int, float)):
                q.inputs[i].default_value = v
            else:
                m.link(v, q.inputs[i])
        return q.outputs[0]
    return op


def damask(name, color, motif, size=(12., 18.)):
    """Silk on a wall, woven in rows of nested ogees."""
    m = Mat(name, color, .62, 0., spec=.3)
    sep, op = m.n('ShaderNodeSeparateXYZ'), sums(m)
    m.link(m.coords(), sep.inputs[0])
    wave = lambda s, w: op('COSINE', op('MULTIPLY', s, 2 * math.pi / (w * U)))
    k = op('ABSOLUTE', op('ADD', wave(op('ADD', sep.outputs[0], sep.outputs[1]), size[0]), wave(sep.outputs[2], size[1])))
    ring = ramp(m, op('PINGPONG', k, .42), .17, .24, 0, 1)
    c = mix(m, ring, color, motif)
    m.link(mix(m, ramp(m, noise(m, .8, 4.), .35, .7, 0, .5), c, tuple(v * .6 for v in color)), 'Base Color')
    m.link(ramp(m, ring, 0, 1, .74, .42), 'Roughness')
    return m.m


def velvet(name, color):
    m = Mat(name, color, .8, 0., spec=.12)
    f = m.n('ShaderNodeLayerWeight')
    f.inputs[0].default_value = .4
    c = mix(m, ramp(m, f.outputs['Facing'], .05, .85, 0, 1), tuple(v * .72 for v in color), tuple(min(1, v * 1.5 + .02) for v in color))
    m.link(mix(m, ramp(m, noise(m, 1.3, 4.), .35, .7, 0, .45), c, tuple(v * .55 for v in color)), 'Base Color')
    return m.m


def board(name, color, deg, rough=.46, dark=.62):
    """A floorboard, its grain at `deg` across the arena."""
    m = Mat(name, color, rough, 0., spec=.4)
    a, b = m.n('ShaderNodeMapping'), m.n('ShaderNodeMapping')
    a.inputs['Rotation'].default_value = (0, 0, -math.radians(deg))
    b.inputs['Scale'].default_value = (1.3, 15., 15.)
    m.link(m.coords(), a.inputs[0])
    m.link(a.outputs[0], b.inputs[0])
    f = m.n('ShaderNodeTexNoise', Scale=1.4, Detail=7., Roughness=.68, Distortion=.7)
    m.link(b.outputs[0], f.inputs['Vector'])
    c = mix(m, ramp(m, f.outputs[0], .3, .7, 0, 1), tuple(v * dark for v in color), color)
    m.link(mix(m, ramp(m, noise(m, .5, 4.), .35, .7, 0, .5), c, tuple(v * .7 for v in color)), 'Base Color')
    m.link(ramp(m, noise(m, 2.4, 5.), .3, .7, rough - .1, rough + .16), 'Roughness')
    return m.m


def mirror(name, color):
    """Old silvered glass, a slanting gleam across it: from above a true mirror would only show the floor."""
    m = Mat(name, color, .16, .55)
    sep, op = m.n('ShaderNodeSeparateXYZ'), sums(m)
    m.link(m.coords(), sep.inputs[0])
    slant = op('ADD', op('ADD', sep.outputs[0], sep.outputs[1]), op('MULTIPLY', sep.outputs[2], .8))
    gleam = op('POWER', op('PINGPONG', op('MULTIPLY', slant, 1.25), 1.), 3.)
    m.set('Emission Color', (*lin((.62, .70, 1.)), 1))
    m.link(op('ADD', op('MULTIPLY', gleam, .34), .05), 'Emission Strength')
    m.link(mix(m, ramp(m, noise(m, 1.6, 6., .7), .55, .75, 0, .7), color, tuple(v * .45 for v in color)), 'Base Color')
    return m.m


def finery():
    """What the three looks share: gilt, porcelain, steel, crimson."""
    return SimpleNamespace(gold=painted('Gilt', (.82, .58, .22), .30, .70, .04, (.42, .27, .12)), brass=painted('Dull brass', (.40, .31, .19), .44, .6, .10, (.18, .15, .14)),
                           porcelain=Mat('Porcelain', (.84, .82, .82), .20, 0., coat=.6).m, void=Mat('Void', (.022, .018, .030), .6).m, rouge=Mat('Rouge', (.62, .05, .11), .35).m,
                           steel=painted('Rapier steel', (.70, .74, .84), .24, .85, .04), crimson=velvet('Crimson velvet', (.46, .035, .085)), wine=velvet('Wine velvet', (.25, .020, .062)),
                           violet=velvet('Violet velvet', (.27, .17, .50)), iron=painted('Black iron', (.075, .070, .090), .42, .7, .06, (.25, .22, .24)),
                           tallow=Mat('Tallow', (.84, .78, .66), .45).m, flame=glow('Candle flame', FLAME, 24.), red=glow('Red', RED, 14.))


# --- ballroom: the masked ball ----------------------------------------------------------------------------------------------------------------

def measure(mat, put, r):
    """The fencing masters' circle, laid in brass: a ring, the squares and chords in it that a duel's steps are measured by."""
    for a, b in ((r, r + 2.6), (r - 7, r - 6), (r * .44, r * .44 + 1.2)):
        ringed(mat, put, a, b, .09, 96)
    p = lambda k, q=r: (q * math.cos(math.pi * k / 4), q * math.sin(math.pi * k / 4))
    for k in range(4):
        line(mat, put, p(2 * k), p(2 * k + 2), 1., .08)
        line(mat, put, p(2 * k + 1), p(2 * k + 3), 1., .08)
        line(mat, put, p(k), p(k, r * .46), .8, .08)
        line(mat, put, p(k + 4), p(k + 4, r * .46), .8, .08)
    for k in range(48):
        a = 2 * math.pi * k / 48
        q = lambda f: (f * math.cos(a), f * math.sin(a))
        line(mat, put, q(r - 6), q(r - (.5 if k % 6 else -7)), .9 if k % 6 else 1.8, .08)


def flat_rapiers(mat, put, long):
    """Two rapiers crossed, inlaid in a floor."""
    k = long / 60
    for f in (1, -1):
        q = turned(put, 45 * f)
        for pts in ([(-1.4, -14), (1.4, -14), (.8, 28), (0, 34), (-.8, 28)], [(-9, -16.6), (9, -16.6), (9, -14.4), (-9, -14.4)], [(-1.3, -27), (1.3, -27), (1.3, -16), (-1.3, -16)], [(2.6 * math.cos(a), -29 + 2.6 * math.sin(a)) for a in (math.pi * i / 5 for i in range(10))]):
            cut(mat, q, [(u * k, v * k) for u, v in pts], -.1, .09 + .01 * (f > 0))


def versailles(m, x, y):
    """A parquet panel 72 a side: a border round boards woven on the slant."""
    put = lambda u, v, h: at(x + u, y + 72 - v, h)
    shade = lambda k, *q: m.boards[k][int(dice(x + q[0], y + q[1], 7 + q[2]) * 3)]
    for q, (pts, way) in enumerate((([(0, 0), (72, 0), (66, 6), (6, 6)], 0), ([(72, 72), (0, 72), (6, 66), (66, 66)], 0), ([(72, 0), (72, 72), (66, 66), (66, 6)], 2), ([(0, 72), (0, 0), (6, 6), (6, 66)], 2))):
        cx, cy = sum(p[0] for p in pts) / 4, sum(p[1] for p in pts) / 4
        cut(shade(way, q, 0, 0), put, [(cx + (u - cx) * .994, cy + (v - cy) * (.994 if way else .95)) if not way else (cx + (u - cx) * .95, cy + (v - cy) * .994) for u, v in pts], -2, 0)
    inner, c, r2 = [(6.3, 6.3), (65.7, 6.3), (65.7, 65.7), (6.3, 65.7)], 60 / math.sqrt(2) / 2, math.sqrt(.5)
    for i in range(-2, 2):
        for j in range(-2, 2):
            for k in range(3):
                a0, a1, b0, b1 = i * c + .2, (i + 1) * c - .2, j * c + k * c / 3 + .2, j * c + (k + 1) * c / 3 - .2
                along = (i + j) % 2 == 0
                box = [(a0, b0), (a1, b0), (a1, b1), (a0, b1)] if along else [(i * c + k * c / 3 + .2, j * c + .2), (i * c + (k + 1) * c / 3 - .2, j * c + .2), (i * c + (k + 1) * c / 3 - .2, (j + 1) * c - .2), (i * c + k * c / 3 + .2, (j + 1) * c - .2)]
                p = clipped([(36 + (a - b) * r2, 36 + (a + b) * r2) for a, b in box], inner)
                if len(p) > 2:
                    cut(shade(1 if along else 3, i * 5 + k, j * 7, k), put, p, -2, 0)


def ballroom():
    m = finery()
    m.boards = [[board('Parquet %d %d' % (d, k), c, d) for k, c in enumerate(((.200, .135, .115), (.235, .160, .132), (.170, .115, .102)))] for d in (0, 45, 90, 135)]
    panel, dado = painted('Midnight panel', (.105, .118, .235), .34, .05, 0.), painted('Midnight dado', (.075, .084, .175), .34, .05, 0.)
    silk = damask('Midnight damask', (.110, .125, .265), (.185, .205, .400))
    ivory, black = painted('Ivory paint', (.56, .53, .53), .44, 0., .04, (.36, .32, .30)), marble('Black marble', (.075, .072, .098), (.26, .25, .33), .28)
    top = marble('Top marble', (.120, .122, .185), (.25, .25, .35), .42)
    glass_ = mirror('Old mirror', (.40, .46, .66))
    crystal = Mat('Crystal', (.80, .84, 1.), .06, 0., spec=.9).set('Emission Color', (1., .80, .55, 1)).set('Emission Strength', .5).m
    kinds = ('face', 'nose', 'half')

    for pts, hole in LOOPS:
        B.sweep(silk, pts, [(0, 20), (0, 62)])
        B.sweep(black, pts, [(2.4, -10), (2.4, 5.4), (1.6, 6.8), (.8, 7.4)])
        B.sweep(m.gold, pts, [(.8, 7.4), (1.3, 7.8), (1.3, 8.5), (.6, 8.9), (.2, 8.9)])
        B.sweep(dado, pts, [(.2, 8.9), (.2, 20)])
        B.sweep(m.gold, pts, [(.2, 20), (1.7, 20.3), (2., 21.1), (1.7, 21.9), (0, 22.2)])
        B.sweep(m.gold, pts, [(0, 58), (1., 58.2), (1.3, 59), (.9, 59.8)])
        B.sweep(ivory, pts, [(.9, 59.8), (1.5, 61.8), (3., 63.8), (3.4, 64.6), (3.4, 68.6)])
        B.sweep(m.gold, pts, [(3.4, 68.6), (3.9, 69), (3.9, 70.4), (3.2, 71.4), (1.6, 72)])
        B.sweep(top, pts, [(1.6, 72), (1.2, 71.6), (-4.4, 71.6)])
    B.fill(top, LOOPS, -4.4, 71.6)
    for e in EDGES:  # the teeth under the cornice
        n = max(1, round(e.len / 6))
        for k in range(n):
            s = (k + .5) * e.len / n
            B.on(ivory, e, s - 1.5, s + 1.5, .6, 2.6, 60.2, 62.6, .3)
    for e in SEAMS:
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid = dice(x, y, 3), s + l / 2
            free, put = l > 60 and not lamped(e, s, l), on_face(e, s + l / 2)
            if l > 60:
                for a, b in ((s + 7, mid - 2), (mid + 2, s + l - 7)):
                    framed(m.gold, e, a, b, 10.6, 18.4, .6, .7)
            if free and r < .36:  # a mirror in a gilt arch
                pts = arch(34, 11, 38.5)
                cut(glass_, put, pts, -.2, .8)
                edged(m.gold, put, pts, 1.5, 1.)
                edged(m.gold, put, arch(38.6, 9.4, 38.5), .7, .7)
                B.tube(m.gold, [put(-17, 38.5, 1.), put(17, 38.5, 1.)], .5, 5)
                B.on(m.gold, e, mid - 20.4, mid + 20.4, -.5, 2.6, 8.6, 11.4, .7)
                for u, k in ((0, 1.), (-4.4, .7), (4.4, .7)):  # a shell for its keystone
                    blob(m.gold, put, (u, 57.2 - abs(u) * .35, .8), (3.4 * k, 4.6 * k, 2.4 * k), -u * 7, 12, 5, 0)
            elif free and r < .62 and e.faces_you:  # a mask of the Court on crimson, in an oval frame
                q = on_face(e, mid, 40)
                cut(m.wine, q, oval(16.5, 18.4), -.2, .5)
                edged(m.gold, q, oval(16.8, 18.7), 1.6, 1.)
                for a in range(4):
                    u, v = (0, 18.9) if a == 0 else (0, -18.9) if a == 1 else (16.9, 0) if a == 2 else (-16.9, 0)
                    blob(m.gold, q, (u, v, 1.2), (3.2, 2.2, 2.) if a < 2 else (2.2, 3.2, 2.), 0, 12, 5, 0)
                kind = kinds[int(dice(x, y, 9) * 3)]
                if kind == 'half':
                    plume((m.crimson, m.violet), turned(q, 0, 0, -4), 11, 7, 1.6)
                for f in (1, -1):
                    tail(m.violet if kind == 'half' else m.crimson, m.gold, q, f * 9, 1, 5, 17, f, 1.6)
                mask(m, turned(q, 0, 0, 0 if kind != 'half' else -3), 13.4 if kind != 'half' else 14, kind, 1.4, m.porcelain)
            elif free and r < .82:  # velvet, looped up over the silk
                a, b = s + 9, s + l - 9
                B.tube(m.gold, [e.at(a - 3, 3, 57.6), e.at(b + 3, 3, 57.6)], 1.05, 8)
                q = on_face(e, 0, 0)
                for u0, u1 in ((a, mid), (mid, b)):
                    swag(m.crimson, m.gold, q, u0, u1, 57.4, 13.5)
                tail(m.crimson, m.gold, q, a + 2.4, 57.4, 7, 33, -1)
                tail(m.crimson, m.gold, q, b - 2.4, 57.4, 7, 33, 1)
                for u in (a + .6, mid, b - .6):
                    blob(m.gold, q, (u, 57.4, 3.4), (2.3, 2.3, 1.8), 0, 12, 5, 0)
                tassel(m.gold, q, mid, 55, 4.4, 1.25)
                framed(m.gold, e, s + 14, s + l - 14, 24.4, 40, .7, .7)
            elif l > 60:
                framed(m.gold, e, s + 6.4, s + l - 6.4, 24.4, 56.4, 1.1, 1.)
                framed(m.gold, e, s + 9.4, s + l - 9.4, 27.4, 53.4, .5, .6)
                if free:
                    crossed(m, on_face(e, mid, 39.4), 36)
        for s in sorted({round(v, 1) for s, l in e.modules(72.) for v in (s, s + l) if 4 < v < e.len - 4}):  # fluted pilasters on the joints
            B.on(ivory, e, s - 4.2, s + 4.2, -1, 2.6, -2, 9.4, .5)
            B.on(ivory, e, s - 3.4, s + 3.4, -1, 1.5, 9.4, 54, .3)
            for u in (-2.1, 0, 2.1):
                B.on(ivory, e, s + u - .62, s + u + .62, 1.2, 2.3, 11.4, 51, .3)
            B.on(m.gold, e, s - 4., s + 4., -1, 2.4, 9.2, 10.8, .4)
            B.on(m.gold, e, s - 4., s + 4., -1, 2.6, 52, 53.6, .4)
            for u in (-2.8, 0, 2.8):
                blob(m.gold, on_face(e, s + u, 55.4), (0, 0, 1.6), (1.7, 2.4, 1.6), 0, 8, 4, 0)
            B.on(m.gold, e, s - 4.6, s + 4.6, -1, 3.4, 57.4, 59.4, .4)
    for e, s in LAMPS:  # a gilt sconce: a mask for its plate, three candles, crystal drops
        q = on_face(e, s, 42)
        cut(m.gold, q, oval(5.4, 8.6, 20), -.2, 1.3)
        for u, d in ((-9.4, 7.4), (0, 9.6), (9.4, 7.4)):
            string(m.gold, [e.at(s, 1, 37), e.at(s + u * .45, d * .7, 33.4), e.at(s + u * .9, d, 34.6), e.at(s + u, d, 38)], [.9, .75, .65, .7], 6)
            p = e.at(s + u, d, 38)
            B.lathe(m.gold, p, (0, 0, 1), [(.7, -.4), (2.7, .8), (2.9, 1.4), (.01, 1.4)], 12)
            a, b = e.world(s + u, d)
            candles(m.tallow, m.flame, a, b, 39.4, 1, int(a * 7 + b))
            for f in (-1.9, 1.9):
                B.lathe(crystal, e.at(s + u + f, d, 38), (0, 0, -1), [(.01, 0), (.35, 1), (.9, 3.4), (.01, 5)], 5)
        c = e.at(s, 15, 53)
        if within(e, s):
            spot(c, c + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (1., .72, .42), 210, 150, .2, 1.)

    # the tops: a crimson runner down every long wall; a gilt balustrade round the arena
    for p, q, d, n, rim in tops():
        long = (q - p).length
        if not rim:
            a, b = p - d * 11, q + d * 11
            for o0, o1, mat, z in ((-10.5, 10.5, m.gold, 72.2), (-9.3, 9.3, m.wine, 72.7), (-7.4, -6.7, m.gold, 73.), (6.7, 7.4, m.gold, 73.)):
                u, v = a + n * o0, b + n * o1
                B.box(mat, min(u.x, v.x), min(u.y, v.y), 71, max(u.x, v.x), max(u.y, v.y), z)
            continue
        f = d * 0 + Vector((abs(n.x), abs(n.y))) * 3.4 + Vector((abs(d.x), abs(d.y))) * 0
        for z0, z1, w in ((71, 73.6, 1.), (84.4, 87.4, 1.15)):
            B.box(ivory, min(p.x, q.x) - f.x * w, min(p.y, q.y) - f.y * w, z0, max(p.x, q.x) + f.x * w, max(p.y, q.y) + f.y * w, z1, .6)
        for k in range(int(long / 9) + 1):
            c = p + d * k * 9
            if k % 8 == 0:
                B.box(ivory, c.x - 5.4, c.y - 5.4, 71, c.x + 5.4, c.y + 5.4, 88.4, .7)
                B.lathe(m.gold, at(c.x, c.y, 88.4), (0, 0, 1), [(4.4, 0), (4.4, .8), (1.8, 1.8), (1.6, 3), (4.4, 5.6), (4.8, 7.4), (3.2, 9.6), (1.4, 10.4), (2., 11.6), (.01, 15.4)], 14)
            else:
                B.lathe(m.gold if k % 2 else ivory, at(c.x, c.y, 73.4), (0, 0, 1), [(1.7, 0), (1.7, .8), (1., 1.6), (2.2, 4.2), (1.9, 6), (.9, 8.6), (1.7, 10), (1.7, 11)], 9)

    # the floor: parquet, and the fencing masters' circle in the middle
    B.box(Mat('Joint', (.040, .030, .032), .9).m, -120, -20, -4, 1720, 920, -.35)
    for x, y in TILES:
        versailles(m, x, y)
    for y in range(18, 882, 72):  # the seam between the two halves
        for k in range(4):
            B.box(m.boards[2][int(dice(k, y, 5) * 3)], 782 + 9 * k + .2, y + .2, -2, 791 + 9 * k - .2, y + 71.8, 0)
    measure(m.brass, on_top(800, 450, 0), 104)
    flat_rapiers(m.brass, on_top(800, 450, 0), 62)

    # dress-up chests in the crates' places: lacquer, gilt corners, a buttoned cushion (no masks left on them: from above they'd read as the Court)
    for p in D['props']:
        x, y = p['pos']
        h, z = p['hw'] - 1., 27
        B.box(panel, x - h + 1.2, y - h + 1.2, 2, x + h - 1.2, y + h - 1.2, z, .8)
        pts, sides = around(x, y, h)
        for e in sides:
            for s in (0, 2 * h - 3.4):
                B.on(m.gold, e, s, s + 3.4, -2, 0, 0, z, .5)
            for z0, z1 in ((2.4, 4.8), (z - 2.6, z)):
                B.on(m.gold, e, 0, 2 * h, -2, .2, z0, z1, .5)
            q = on_face(e, h, 14.4)
            edged(m.gold, q, oval(8., 6.6, 20), .55, -.9)
            blob(m.gold, q, (0, 0, -1.2), (2.2, 2.2, 1.6), 0, 10, 5, 0)
        n = 13  # (the cushion)
        puff = lambda u, v: z + 7.2 * ((1 - abs(u) ** 5) * (1 - abs(v) ** 5)) ** .45 - 1.5 * sum(math.exp(-((u - a) ** 2 + (v - b) ** 2) / .012) for a, b in ((0, 0), (.5, .5), (-.5, .5), (.5, -.5), (-.5, -.5)))
        grid(m.wine, [[at(x + (h - .6) * (2 * i / n - 1), y + (h - .6) * (2 * j / n - 1), puff(2 * i / n - 1, 2 * j / n - 1)) for i in range(n + 1)] for j in range(n + 1)])
        for u, v in ((0, 0), (.5, .5), (-.5, .5), (.5, -.5), (-.5, -.5)):
            blob(m.gold, on_top(x, y, puff(u, v)), (u * h, -v * h, .2), (1.2, 1.2, .9), 0, 8, 4, 0)
        for u in (-1, 1):
            for v in (-1, 1):
                blob(m.gold, on_top(x, y, z), (u * (h - .6), v * (h - .6), 1.4), (2.2, 2.2, 2.2), 0, 10, 6, -1)
    turret_mounts(panel, m.gold, m.red)
    beyond((.016, .017, .032), (.6, .5, 1.), bright=.0)
    world((.46, .46, .76), .85)
    key((1., .89, .82), 3.9, 2.8)
    return .5


# --- opera: the stage he fights on ------------------------------------------------------------------------------------------------------------

def fold(x, y, s, z):
    """How far a curtain's face stands out at s along a wall, z up it: folds gathered at the top, wider at the hem."""
    t = max(0, min(1, (62 - z) / 54))
    k = 2 * math.pi * (s / 8. + .5 * soft(x + y, 40, 30, 3))
    return .4 + (1.1 + 1.2 * t) * math.cos(k) + .5 * t * math.cos(k * .5 + 1.3)


def curtain(m, e, s0, s1, z0=7.6, z1=63.):
    """Velvet hung along a face in deep folds, a gold fringe at its hem."""
    n = max(4, int((s1 - s0) / .9))
    at_ = lambda s, z, out=0.: e.at(s, fold(*e.world(0), s, z) + out, z)
    ss = [s0 + (s1 - s0) * i / n for i in range(n + 1)]
    grid(m.crimson, [[at_(s, z) for s in ss] for z in (z1, 50, 36, 22, z0 + 4)])
    grid(m.fringe, [[at_(s, z, o) for s in ss] for z, o in ((z0 + 5, .3), (z0 + 4.4, .7), (z0, .5))])


def holed(mat, e, s0, s1, z0, z1, mid, w, sill, spring, deep=3.):
    """A slab of wall with a round-headed opening."""
    B.on(mat, e, s0, mid - w / 2, -4, 0, z0, z1)
    B.on(mat, e, mid + w / 2, s1, -4, 0, z0, z1)
    B.on(mat, e, mid - w / 2, mid + w / 2, -4, 0, z0, sill)
    top = arch(w, sill, spring)[2:]
    for (a, za), (b, zb) in zip(top, top[1:]):
        B.put(mat, [e.at(mid + a, 0, za), e.at(mid + a, 0, z1), e.at(mid + b, 0, z1), e.at(mid + b, 0, zb)], [(0, 1, 2, 3)])
        B.put(mat, [e.at(mid + a, -deep, za), e.at(mid + a, 0, za), e.at(mid + b, 0, zb), e.at(mid + b, -deep, zb)], [(0, 1, 2, 3)])


def opera_box(m, e, s, l, x, y):
    """A box in the house: a gilt arch, its own curtains, a rounded parapet, and two of the Court watching from the dark."""
    mid = s + l / 2
    q = on_face(e, mid)
    holed(m.cream, e, s, s + l, 7, 60, mid, 42, 20, 34)
    pts = arch(42, 20, 34)
    B.put(m.gloom, [q(u, v, -3.4) for u, v in pts], [tuple(range(len(pts)))])
    edged(m.gold, q, pts, 1.7, .6)
    edged(m.gold, q, arch(47.6, 17.4, 34), .6, .4)
    for f in (-1, 1):
        rows = []
        for j in range(8):  # drawn aside
            t = j / 7
            v = 54 - 32 * t
            w = 17 * (1 - t) ** 1.4 + 4.4 + 2.4 * max(0, t - .7)
            top = 34 + math.sqrt(max(0, 21 ** 2 - max(0, 21 - w) ** 2))
            rows.append([q(f * (21 - w * i / 10), min(v, top if i == 10 else 34 + math.sqrt(max(0, 21 ** 2 - (21 - w * i / 10) ** 2))), -1.9 + .7 * math.cos(i * 1.9)) for i in range(11)])
        grid(m.crimson, rows if f < 0 else [r[::-1] for r in rows])
    for k, (u, v, r) in enumerate(((-7.4, 34.6, 6.6), (7.6, 33.4, 6.4))):
        blob(m.shade, q, (u, v - 11, -2.9), (8, 9, 1.3), 0, 14, 5, 0)
        mask(m, turned(q, 10 * (dice(x + k, y, 5) - .5), u, v), r, ('face', 'nose', 'half')[int(dice(x + k, y, 6) * 3)], -2., m.pale)
    prof = [(20., 14.6), (22.4, 15.6), (23., 17.4), (22.4, 19), (21.4, 20.4), (22.2, 24.6), (24.2, 27), (24.6, 28.4), (23.6, 29.2), (20., 29.2)]  # the parapet, bowed out
    rows = [[e.at(mid + r * math.cos(a), max(-.2, (r - 13) * math.sin(a) * .74), z) for a in (math.pi * i / 24 for i in range(25))] for r, z in prof]
    for k, mat in ((0, m.gold), (1, m.gold), (2, m.gold), (3, m.gold), (4, m.cream), (5, m.cream), (6, m.gold), (7, m.gold), (8, m.wine)):
        grid(mat, [rows[k + 1], rows[k]])
    for i in range(1, 8):  # gilt beads along it
        a = math.pi * i / 8
        blob(m.gold, lambda u, v, h, a=a: e.at(mid + 21.8 * math.cos(a) + u, 8.8 * math.sin(a) * .74 + h, 22.6 + v), (0, 0, 0), (1.9, 2.3, 1.2), 0, 8, 4, 0)
    p = e.at(mid, -1., 46)
    lit(p, (1., .62, .34), 16, .1)


def grimace(m, put, r, laughs):
    """The theatre's own two masks in gilt, one laughing, one weeping."""
    blob(m.gold, put, (0, 0, 0), (r * .8, r, r * .5), 0, 22, 7, 0)
    f = 1 if laughs else -1
    for s in (-1, 1):
        B.put(m.void, [put(s * r * .34 + r * .19 * math.cos(a), r * .24 + r * (.10 * math.sin(a) + f * .06 * math.cos(2 * a)), r * .52) for a in (2 * math.pi * k / 12 for k in range(12))], [tuple(range(12))])
    up = [(-.42 + .84 * k / 8, -.40 - f * .20 * (1 - (k / 4 - 1) ** 2)) for k in range(9)]
    lo = [(u, v - (.05 if laughs else -.02) - .24 * (1 - (k / 4 - 1) ** 2) * f - (0 if laughs else -.10 * f)) for k, (u, v) in enumerate(up)]
    ring_ = up + lo[::-1]
    B.put(m.void, [put(u * r, v * r, r * .52) for u, v in ring_], [(k, k + 1, 16 - k, 17 - k) for k in range(8)])
    for s in (-1, 1):
        tail(m.crimson, m.gold, put, s * r * .7, r * .3, 4, r * 1.7, s, .5)


def opera():
    m = finery()
    m.cream, m.fringe = painted('Cream paint', (.50, .44, .40), .5, 0., .06, (.30, .25, .22)), timber('Gold fringe', (.70, .47, .17), 'z', .45, .6)
    m.gloom = Mat('Box gloom', (.060, .024, .034), .9).set('Emission Color', (.30, .05, .03, 1)).set('Emission Strength', .12).m
    m.pale = Mat('Porcelain in the dark', (.80, .76, .74), .3).set('Emission Color', (1., .78, .62, 1)).set('Emission Strength', .16).m
    m.shade = Mat('Someone in the dark', (.045, .040, .085), .8).m
    boards = [board('Stage board %d' % k, c, 0, .55) for k, c in enumerate(((.185, .148, .138), (.215, .172, .158), (.158, .126, .120), (.200, .156, .140)))]
    fly = {w: [timber('Fly board %s %d' % (w, k), c, w, .55) for k, c in enumerate(((.225, .165, .145), (.260, .192, .165)))] for w in 'xy'}
    dark, rope = Mat('Joint', (.034, .028, .030), .9).m, timber('Rope', (.52, .43, .32), 'x', .6, .9)
    canvas, bulb = cloth_('Sandbag', (.40, .35, .31)), glow('Footlight', (1., .74, .40), 9.)
    lens = glow('Lamp lens', (1., .78, .50), 3.)  # (one dim warm colour: bright gels in red and blue read as shots)
    worn = stencil('Spike tape', (.46, .43, .40), .7)

    for pts, hole in LOOPS:
        B.sweep(m.wine, pts, [(-4.2, 4), (-4.2, 66)])
        B.sweep(dark, pts, [(2.2, -10), (2.2, 4.4)])
        B.sweep(m.gold, pts, [(2.2, 4.4), (2.7, 4.8), (2.7, 6.4), (2.1, 7.), (-4.2, 7.)])
        B.sweep(m.gold, pts, [(-4.2, 63.6), (2.6, 63.6), (3.4, 64.6), (3.4, 65.8), (2.6, 66.8)])
        B.sweep(m.cream, pts, [(2.6, 66.8), (3.2, 68), (4.2, 69)])
        B.sweep(m.gold, pts, [(4.2, 69), (4.6, 69.6), (4.6, 71), (3.8, 72), (1.6, 72), (1.4, 71.2), (-6, 71.2)])
    B.fill(dark, LOOPS, -4, 70.4)
    for e in SHORT:
        curtain(m, e, 0, e.len)
    for e in SEAMS:
        for a, b in pads(e):
            curtain(m, e, a, b)
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid = dice(x, y, 3), s + l / 2
            box = l > 60 and not lamped(e, s, l) and e.faces_you and r < .42
            if box:
                opera_box(m, e, s, l, x, y)
            else:
                curtain(m, e, s, s + l)
            q, n = on_face(e, 0, 0), max(1, round(l / 36))
            if not box:  # the pelmet: velvet looped along the top, a tassel between two loops
                for k in range(n):
                    a, b = s + k * l / n, s + (k + 1) * l / n
                    swag(m.wine, m.gold, q, a, b, 63.6, 10., 3.6, 12, 6)
                for k in range(1, n):
                    tassel(m.gold, q, s + k * l / n, 63, 5.4, 1.15)
            if l > 60 and not box and e.faces_you and not lamped(e, s, l) and r > .74:
                for f in (-1, 1):
                    grimace(m, turned(q, -9 * f, mid + 12 * f, 36 - 3 * f), 9.6, f < 0)
        for s in sorted({round(v, 1) for s, l in e.modules(72.) for v in (s, s + l) if 4 < v < e.len - 4}):  # gilt columns on the joints, wound with a garland
            p = e.at(s, 1.6, 0)
            B.lathe(m.gold, p, (0, 0, 1), [(4.4, -2), (4.4, 6), (3.4, 7), (3.9, 8.4), (2.6, 10), (2.4, 34), (2.2, 52), (3., 53.4), (2.4, 54.6), (3.6, 58), (4.8, 61), (4.8, 63.6)], 14, e.n.to_3d())
            path = [p + (e.t.to_3d() * math.cos(a) * 2.7 + e.n.to_3d() * math.sin(a) * 2.7) * U + Vector((0, 0, z * U)) for a, z in ((k * .45, 11 + k * .72) for k in range(56))]
            B.tube(m.cream, path, .7, 5)
    for e, s in LAMPS:  # footlights: five brass shells at the wall's foot, throwing their light up the velvet
        for u in (-22, -11, 0, 11, 22):
            p = e.at(s + u, 6.4, 0)
            B.lathe(m.gold, p, (0, 0, 1), [(4., -.2), (4.4, 1.6), (4.3, 4.), (3.4, 6.6), (1.8, 8.4), (.01, 9.)], 10, e.n.to_3d())
            B.lathe(m.brass, p, (0, 0, 1), [(4.6, -.2), (4.6, .9), (.01, 1.)], 14)
            B.lathe(bulb, p - e.n.to_3d() * .6 * U, (0, 0, 1), [(1.1, .8), (1.9, 2.8), (1.6, 4.6), (.01, 5.8)], 9)
        for u in (-15, 15):
            p = e.at(s + u, 8.5, 3)
            spot(p, e.at(s + u, -1, 40), (1., .70, .40), 120, 140, .12, 1.)
        if within(e, s):
            lit(e.at(s, 15, 9), (1., .70, .42), 22, .2)

    # the tops: the fly floor, boards and ropes, sandbags; stage lamps round the rim
    have = set(WALLCELLS)
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        along = 'x' if (i - 1, j) in have or (i + 1, j) in have else 'y'
        for k in range(4):
            a, b = k * 9 + .3, k * 9 + 8.7
            z, mat = 72 + .3 * dice(x0 + k, y0, 22), fly[along][int(dice(x0 + k, y0, 23) * 2)]
            B.box(mat, *((x0, y0 + a, 69, x1, y0 + b, z) if along == 'x' else (x0 + a, y0, 69, x0 + b, y1, z)), .4)
    for p, q, d, n, rim in tops():
        long = (q - p).length
        if not rim:
            for o in (-9, -5.6):
                u, v = p + n * o - d * 8, q + n * o + d * 8
                B.tube(rope, [at(u.x, u.y, 73.2), at(v.x, v.y, 73.2)], .85, 7)
            for k in range(1, int(long / 72) + 1):
                c, r = p + d * (k * 72 - 36) + n * 5, dice(p.x + k, p.y, 31)
                if r < .45:  # a coil of rope
                    B.tube(rope, [at(c.x + (3. + .30 * t) * math.cos(t * .5), c.y + (3. + .30 * t) * math.sin(t * .5), 73.1 + .012 * t) for t in range(15)] + [at(c.x + (7.4 - .012 * t) * math.cos(t * .5), c.y + (7.4 - .012 * t) * math.sin(t * .5), 73.2 + .06 * t) for t in range(44)], .95, 6)
                else:  # sandbags
                    for f in (-1, 1):
                        w = c + d * f * 6.4
                        blob(canvas, on_top(w.x, w.y, 74.6), (0, 0, 0), (5.6, 7.4, 3.4) if abs(d.x) > .5 else (7.4, 5.6, 3.4), 14 * f, 14, 7, -.8)
                        B.tube(m.iron, [at(w.x, w.y, 77.8), at(w.x, w.y, 80)], .8, 6)
            continue
        inward = Vector((800 - p.x, 450 - p.y))
        inward = n if n.dot(inward) > 0 else -n
        for z in (78, 86):
            B.tube(m.iron, [at(*p, z), at(*q, z)], .9, 7)
        for k in range(int(long / 36) + 1):
            c = p + d * k * 36
            if k % 2 == 0:
                B.tube(m.iron, [at(c.x, c.y, 71), at(c.x, c.y, 87.4)], 1.2, 7)
                continue
            way = Vector((inward.x, -inward.y, -.72)).normalized()
            o = at(c.x, c.y, 84)
            B.lathe(m.iron, o - way * 6 * U, way, [(.01, -1), (3., -.6), (4.4, 1), (4.6, 10), (5.4, 12), (5.4, 14), (4.8, 14), (4.6, 12.6)], 14)
            B.lathe(lens, o + way * 6.4 * U, way, [(4.6, 0), (3., .5), (.01, .8)], 14)
            for f in (-1, 1):
                B.tube(m.iron, [at(c.x + d.x * 5.6 * f, c.y + d.y * 5.6 * f, 84), at(c.x + d.x * 5.6 * f, c.y + d.y * 5.6 * f, 90), at(c.x, c.y, 91.4)], .6, 5)

    # the floor: a black-brown stage, traps in it, tape where someone once had to stand; one follow spot on the middle
    B.box(dark, -120, -20, -4, 1720, 920, -.4)
    for x, y in TILES + [(782, y) for y in range(18, 882, 72)]:
        w, near = 36 if x == 782 else 72, math.hypot(x + 36 - 800, y + 36 - 450) < 130
        trap = w == 72 and not near and dice(x, y, 5) < .085
        for k in range(8):
            cut_ = 72 if w == 36 else 12 + 48 * dice(x + k * 3, y, 6)
            for a, b in ((0, min(w, cut_)), (cut_, w)):
                if b - a > 1:
                    B.box(boards[int(dice(x + k + a, y + k, 3) * 4)], x + a + .2, y + k * 9 + .22, -3, x + b - .2, y + k * 9 + 8.78, .06 * dice(x + a, y + k, 4))
        if trap:
            for a, b, c, f in ((9, 9, 63, 11), (9, 61, 63, 63), (9, 11, 11, 61), (61, 11, 63, 61), (35.4, 11, 36.6, 61)):
                B.box(m.brass if (a, c) != (35.4, 36.6) else dark, x + a, y + b, -1, x + c, y + f, .16)
            for u in (28, 44):
                ringed(m.brass, on_top(x + u, y + 36, 0), 2.2, 3.2, .3, 18)
        elif w == 72 and not near and dice(x, y, 7) < .16:
            cx, cy = x + 20 + 32 * dice(x, y, 8), y + 20 + 32 * dice(x, y, 9)
            B.box(worn, cx - 6, cy - 1.3, 0, cx + 6, cy + 1.3, .14)
            B.box(worn, cx - 1.3, cy + 1.3, 0, cx + 1.3, cy + 8, .14)
    ringed(worn, on_top(800, 450, 0), 104, 106.4, .15, 96)
    spot(at(800, 450, 700), at(800, 450, 0), (1., .88, .70), 60000, 2 * math.degrees(math.atan(104 / 700)), .06, .10)

    # costume trunks in the crates' places
    skins = [painted('Trunk %d' % k, c, .55, 0., .10, (.34, .26, .20)) for k, c in enumerate(((.200, .105, .085), (.105, .110, .190), (.165, .075, .100)))]
    slat = timber('Trunk slat', (.46, .33, .22), 'x')
    slat_y = timber('Trunk slat, across', (.46, .33, .22), 'y')
    for p in D['props']:
        x, y = p['pos']
        h, z, skin = p['hw'] - 1.2, 31, skins[int(dice(x, y, 4) * 3)]
        B.box(skin, x - h + 1, y - h + 1, 1, x + h - 1, y + h - 1, z - 8, 1.)
        B.box(skin, x - h + 1, y - h + 1, z - 7.4, x + h - 1, y + h - 1, z, 2.6)
        pts, sides = around(x, y, h)
        for e in sides:
            for u in (h * .52, h * 1.48):
                B.on(slat, e, u - 2.2, u + 2.2, -2, .3, 1, z - 1.4, .5)
            B.on(m.brass, e, 0, 2 * h, -2, -.4, z - 8.6, z - 6.6, .3)
            B.on(m.gold, e, h - 3, h + 3, -2, .8, z - 11.6, z - 4.6, .6)
            for u in (0, 2 * h - 5):
                for a, b in ((0, 5.4), (z - 5.4, z - .4)):
                    B.on(m.gold, e, u, u + 5, -2.4, .1, a, b, .7)
        for u in (-h * .48, h * .48):
            B.box(slat_y, x + u - 2.2, y - h + .4, z - 1, x + u + 2.2, y + h - .4, z + 1.1, .5)
        if dice(x, y, 6) < .5:  # a label from the last house they played
            B.box(m.cream, x - 5 + 3 * dice(x, y, 7), y - 6, z - .5, x + 5 + 3 * dice(x, y, 7), y + 7, z + .16)
    turret_mounts(m.iron, m.brass, m.red)
    beyond((.020, .012, .016), (1., .5, .5), bright=.0)
    world((.52, .42, .60), .70)
    key((1., .86, .78), 3.2, 2.4)
    return .5


# --- maze: the palace garden by night ---------------------------------------------------------------------------------------------------------

def leafage(mats, places, ways, size, rng, loose=.55):
    """A leaf at each place (Blender's metres), facing about its way out: one mesh a colour, straight from arrays."""
    n = len(places)
    unit = lambda v: v / np.linalg.norm(v, axis=1, keepdims=True)
    a = unit(ways + rng.normal(0, loose, (n, 3)))
    t = unit(np.cross(a, rng.normal(0, 1, (n, 3))))
    b = np.cross(a, t)
    long = (size * U * rng.uniform(.7, 1.3, n) / 2)[:, None]
    quads = np.stack([places - t * long, places + b * long * .56 + a * long * .18, places + t * long, places - b * long * .56 + a * long * .18], 1)
    which = rng.integers(len(mats), size=n)
    for k, mat in enumerate(mats):
        q = quads[which == k]
        me = bpy.data.meshes.new('Leaves ' + mat.name)
        me.vertices.add(4 * len(q))
        me.vertices.foreach_set('co', q.astype(np.float32).ravel())
        me.loops.add(4 * len(q))
        me.loops.foreach_set('vertex_index', np.arange(4 * len(q)))
        me.polygons.add(len(q))
        me.polygons.foreach_set('loop_start', np.arange(0, 4 * len(q), 4))
        me.update(calc_edges=True)
        me.materials.append(mat)
        S.collection.objects.link(bpy.data.objects.new(me.name, me))


def rose(petal, heart, p, way, r):
    """A rose at p (Blender), open towards `way`."""
    B.lathe(petal, p, way, [(r * .5, -.2 * r), (r * 1.05, .1 * r), (r * 1.1, .45 * r), (r * .82, .62 * r), (r * .74, .40 * r), (r * .70, .85 * r), (r * .48, .92 * r), (r * .42, .62 * r)], 7)
    B.lathe(heart, p, way, [(r * .42, .62 * r), (r * .38, 1.0 * r), (.01, .92 * r)], 6)


def garden_lantern(m, light, p, r):
    """A tall six-sided iron lantern, its middle at p. (Not a round paper one: from above that reads as a shot.)"""
    B.lathe(m.iron, p, (0, 0, 1), [(.01, -r * 1.9), (r * .5, -r * 1.8), (r * .95, -r * 1.3), (r * .95, -r * 1.1), (.01, -r * 1.1)], 6)
    B.lathe(light, p, (0, 0, 1), [(r * .62, -r * 1.1), (r * .86, r * .9), (.01, r * .9)], 6)
    B.lathe(m.iron, p, (0, 0, 1), [(r * 1.25, r * .9), (r * 1.2, r * 1.1), (r * .5, r * 1.75), (r * .3, r * 2.2), (r * .42, r * 2.4), (.01, r * 2.6)], 6)
    for k in range(6):
        c = Vector((math.cos(k * math.pi / 3), math.sin(k * math.pi / 3), 0)) * r * U
        B.tube(m.iron, [p + c * .70 + Vector((0, 0, -r * 1.1 * U)), p + c * .94 + Vector((0, 0, r * .9 * U))], r * .10, 5)


def lattice(mat, put, w, z0, z1, step, r=.62):
    """Laths crossed on the slant inside a rectangle."""
    h = z1 - z0
    for f in (1, -1):
        c = -h
        while c < w:
            a, b = max(0, -c), min(h, w - c)
            if b - a > 1:
                B.tube(mat, [put(f * (c + a - w / 2), z0 + a, 1.6 + .5 * f), put(f * (c + b - w / 2), z0 + b, 1.6 + .5 * f)], r, 5)
            c += step


def bust(m, e, s, x, y):
    """A marble bust in the hedge, a mask tied on it."""
    q = on_face(e, s)
    pts = arch(29, 9, 40)
    cut(m.pale_stone, q, arch(37, 6, 40), -.4, 2.)
    cut(m.shade, q, pts, 1., 2.15)
    edged(m.pale_stone, q, pts, 1.5, 2.2)
    B.on(m.pale_stone, e, s - 20, s + 20, -1, 8.4, 5.4, 9.4, .8)
    blob(m.pale_stone, q, (0, 59.6, 2.), (4., 4.6, 2.4), 0, 12, 5, 0)
    p = e.at(s, 4.4, 9.4)
    B.lathe(m.marble, p, (0, 0, 1), [(4.6, 0), (4.6, 1.4), (2.8, 2.8), (2.4, 5), (3.6, 6.4)], 16)
    blob(m.marble, q, (0, 19.4, 4.2), (10., 6.2, 4.6), 0, 18, 8, -1)
    B.lathe(m.marble, e.at(s, 4.4, 23), (0, 0, 1), [(3.4, 0), (2.7, 3), (2.8, 7)], 12)
    blob(m.marble, q, (0, 35.4, 4.), (6.2, 8., 5.4), 0, 18, 9, -1)
    mask(m, turned(q, 0, 0, 34.8), 8.2, ('face', 'nose', 'half')[int(dice(x, y, 9) * 3)], 6.6)
    for f in (-1, 1):
        tail(m.crimson, m.crimson, q, f * 5.6, 36, 3, 15, f, 5.6)


def maze():
    m, rng = finery(), np.random.default_rng(8)
    m.pale_stone, m.marble = concrete('Garden stone', (.40, .40, .44), stain=.6, rough=.8), Mat('Bust marble', (.36, .37, .45), .42).m
    m.shade = Mat('Niche', (.055, .065, .085), .8).m
    leaf = [Mat('Leaf %d' % k, c, .52, 0., spec=.35).m for k, c in enumerate(((.100, .205, .150), (.130, .250, .170), (.075, .160, .130), (.160, .290, .185)))]
    sunlit = [Mat('Leaf on top %d' % k, c, .52, 0., spec=.35).m for k, c in enumerate(((.205, .375, .255), (.245, .425, .275), (.170, .320, .230), (.285, .470, .300)))]
    core = Mat('Hedge core', (.030, .060, .048), .95).m
    petals = [Mat('White rose', (.84, .80, .82), .6).m, Mat('Crimson rose', (.60, .045, .115), .6).m]
    hearts = [Mat('White heart', (.66, .52, .50), .6).m, Mat('Crimson heart', (.32, .015, .06), .6).m]
    lath = painted('White lath', (.60, .60, .64), .55, 0., .16, (.32, .30, .28))
    lamp = pane_('Lantern glass', (1., .62, .28), 5.)
    flags = [concrete('Flagstone %d' % k, c, .10, .55, .74) for k, c in enumerate(((.168, .176, .222), (.196, .202, .250), (.146, .154, .198)))]
    moss, setts = concrete('Moss', (.052, .080, .060), stain=.6, rough=.95), [concrete('Sett %d' % k, c, 0., .5, .72) for k, c in enumerate(((.215, .215, .262), (.150, .156, .205)))]
    spots, outs, over, roses = [], [], [], []   # leaves: where, which way, those on the tops; roses: where, which way, colour, size
    clear_ = []                       # what the hedge leaves open: (edge, from, to)

    for pts, hole in LOOPS:
        B.sweep(core, pts, [(-1.6, 4), (-1.6, 70)])
        B.sweep(m.pale_stone, pts, [(2.8, -10), (2.8, 5.4), (2., 6.6), (-1.6, 6.8)])
    B.fill(core, LOOPS, -1.6, 70)
    for e in SEAMS:
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid = dice(x, y, 3), s + l / 2
            free, n3 = l > 60 and not lamped(e, s, l), np.array(e.n.to_3d())
            if free and e.faces_you and r < .24:
                bust(m, e, mid, x, y)
                clear_.append((e, mid - 19, mid + 19))
            elif free and .24 <= r < .50:  # a trellis, roses climbing it
                put = on_face(e, mid)
                for u in (-23, 23):
                    B.on(lath, e, mid + u - 1.3, mid + u + 1.3, 0, 3.4, 5, 62, .5)
                    blob(lath, put, (u, 63.6, 2.), (2.1, 2.1, 2.1), 0, 10, 6, -1)
                for z in (9, 59):
                    B.on(lath, e, mid - 24, mid + 24, 0.4, 3., z - 1., z + 1., .4)
                lattice(lath, put, 44, 10, 58, 12)
                side = int(dice(x, y, 4) < .5)
                for k in range(24):
                    a, b = rng.uniform(-23, 23), rng.uniform(0, 1) ** .7
                    roses.append((e.at(mid + a, rng.uniform(2.4, 4.4), 12 + 48 * b * (1 - .3 * (1 - abs(a) / 23))), e.n.to_3d() + Vector((*rng.normal(0, .35, 2), .35)), side, rng.uniform(1.7, 2.7)))
            elif l > 30 and r > .64:  # roses in the hedge
                for g in range(1 + int(dice(x, y, 5) * 2)):
                    cs, cz, side = s + rng.uniform(.15, .85) * l, rng.uniform(26, 58), int(dice(x + g, y, 6) < .5)
                    for k in range(int(rng.integers(8, 17))):
                        a, z = cs + rng.normal(0, 7.5), cz + rng.normal(0, 6)
                        if s < a < s + l and 12 < z < 66:
                            roses.append((e.at(a, rng.uniform(.8, 2.2), z), e.n.to_3d() + Vector((*rng.normal(0, .3, 2), .3)), side, rng.uniform(1.6, 2.6)))
    lump = lambda a, b: 1.1 * np.sin(a * .13 + 1.7 * np.sin(b * .09)) * np.sin(b * .16 + 1.3) + .5 * np.sin(a * .41 + b * .23)
    for e in EDGES:  # the clipped faces
        n = int(e.len * 64 * .27)
        s, z = rng.uniform(-.8, e.len + .8, n), rng.uniform(5.5, 72.5, n)
        d = .1 + lump(s, z) - np.clip(z - 68.5, 0, 9) ** 1.4 * .5 + rng.normal(0, .35, n)
        ok = np.ones(n, bool)
        for q, a, b in clear_:
            if q is e:
                ok &= ~((s > a) & (s < b) & (z < 59 - .16 * np.maximum(0, np.abs(s - (a + b) / 2) - 8) ** 2 * .3))
        s, z, d = s[ok], z[ok], d[ok]
        o, t, nn = np.array(e.at(0, 0, 0)), np.array(e.t.to_3d()) * U, np.array(e.n.to_3d()) * U
        spots.append(o + s[:, None] * t + d[:, None] * nn + z[:, None] * np.array([[0, 0, U]]))
        outs.append(np.repeat(np.array([e.n.to_3d()]) + (0, 0, .25), len(s), 0))
    for i, j in WALLCELLS:  # and their tops
        x0, y0, x1, y1 = cell(i, j)
        n = int((x1 - x0) * (y1 - y0) * .27)
        x, y = rng.uniform(x0, x1, n), rng.uniform(y0, y1, n)
        over.append(np.stack([(x - MID[0]) * U, (MID[1] - y) * U, (72 + lump(x, y) * .8 + rng.normal(0, .3, n)) * U], 1))
        if dice(x0, y0, 21) < .16:
            side = int(dice(x0, y0, 22) < .5)
            for k in range(int(rng.integers(3, 9))):
                roses.append((at((x0 + x1) / 2 + rng.normal(0, 7), (y0 + y1) / 2 + rng.normal(0, 7), 72.6), Vector((*rng.normal(0, .3, 2), 1)), side, rng.uniform(1.8, 2.7)))

    def ball(c, r, tall=1.):  # a clipped ball, or a cone when tall
        n = int(4 * math.pi * r * r * .32 * tall)
        v = rng.normal(0, 1, (n, 3))
        v /= np.linalg.norm(v, axis=1, keepdims=True)
        spots.append(np.array(c) + v * (r * U + rng.normal(0, .25 * U, (n, 1))))
        outs.append(v)
        blob(core, lambda a, b, h: Vector(c) + Vector((a, b, h)) * U, (0, 0, 0), (r * .9,) * 3, 0, 12, 8, -1)

    def cone(x, y, z, r, high):
        n = int(math.pi * r * high * .36)
        t, a = 1 - np.sqrt(rng.uniform(0, 1, n)), rng.uniform(0, 2 * math.pi, n)
        q = r * (1 - t) * (1 + .10 * np.sin(t * 26))
        o = np.array(at(x, y, z))
        spots.append(o + np.stack([q * np.cos(a), q * np.sin(a), t * high], 1) * U)
        outs.append(np.stack([np.cos(a), np.sin(a), np.full(n, .4)], 1))
        B.lathe(core, at(x, y, z), (0, 0, 1), [(r * .88, 0), (.01, high * .93)], 12)

    for e, s in LAMPS:  # a lantern on an iron crook, standing out of the hedge
        B.on(m.pale_stone, e, s - 4.4, s + 4.4, -1, 4.4, -2, 9, .8)
        B.tube(m.iron, [e.at(s, 2.4, 8), e.at(s, 2.4, 54), e.at(s, 3.6, 59.6), e.at(s, 7, 61.6), e.at(s, 10, 60), e.at(s, 10.6, 56)], .95, 7)
        garden_lantern(m, lamp, e.at(s, 10.6, 44), 4.8)
        c = e.at(s, 19, 52)
        if within(e, s):
            spot(c, c + e.n.to_3d() * .8 + Vector((0, 0, -1.4)), (1., .70, .38), 420, 150, .25, 1.)
        lit(e.at(s, 18, 42), (1., .70, .38), 24, .25)
    for p, q, d, n, rim in tops():  # the rim: balls and cones on stone feet, in turn
        if rim:
            for k in range(int((q - p).length / 72) + 1):
                c = p + d * (k * 72)
                B.box(m.pale_stone, c.x - 8, c.y - 8, 70, c.x + 8, c.y + 8, 77, .8)
                B.box(m.pale_stone, c.x - 9, c.y - 9, 77, c.x + 9, c.y + 9, 79, .6)
                if k % 2:
                    cone(c.x, c.y, 79, 8.6, 27)
                else:
                    ball(at(c.x, c.y, 88), 9.4)

    # the floor: flagstones with moss between them, petals blown about; rings of setts in the middle
    B.box(moss, -120, -20, -4, 1720, 920, -.5)
    for x, y in TILES + [(782, y) for y in range(18, 882, 72)]:
        w, r = 36 if x == 782 else 72, dice(x, y)
        parts = [(0, 0, 36, 36), (0, 36, 36, 72)] if w == 36 else [(0, 0, 48, 36), (48, 0, 72, 36), (0, 36, 24, 72), (24, 36, 72, 72)] if r < .4 else [(0, 0, 36, 48), (36, 0, 72, 24), (36, 24, 72, 72), (0, 48, 36, 72)] if r < .75 else [(0, 0, 72, 36), (0, 36, 36, 72), (36, 36, 72, 72)]
        for k, (a, b, c, d) in enumerate(parts):
            g = .7 + .5 * dice(x + k, y, 5)
            B.box(flags[int(dice(x + k, y, 3) * 3)], x + a + g, y + b + g, -4, x + c - g, y + d - g, .12 * dice(x, y + k, 4), .8)
    ringed(moss, on_top(800, 450, 0), .01, 108.5, .16, 96)
    for i, (r0, r1) in enumerate(((22, 33), (34, 45), (46, 57), (58, 69), (70, 81), (82, 93), (94, 107))):
        n = round(2 * math.pi * r1 / 17)
        for k in range(n):
            a0, a1 = 2 * math.pi * (k + .04) / n, 2 * math.pi * (k + .96) / n
            am = (a0 + a1) / 2
            cut(setts[1 if i in (2, 6) else 0], on_top(800, 450, 0), [(r0 * math.cos(a0), r0 * math.sin(a0)), (r1 * math.cos(a0), r1 * math.sin(a0)), (r1 * math.cos(am), r1 * math.sin(am)), (r1 * math.cos(a1), r1 * math.sin(a1)), (r0 * math.cos(a1), r0 * math.sin(a1)), (r0 * math.cos(am), r0 * math.sin(am))], 0, .34 + .1 * dice(k, i, 3))
    cut(setts[0], on_top(800, 450, 0), oval(21, 21), 0, .4)
    flat_rapiers(m.brass, on_top(800, 450, .42), 34)
    where = [e.world(rng.uniform(0, e.len), 5 + abs(rng.normal(0, 13))) for e in EDGES for _ in range(int(e.len * .11))]
    where = np.array([w for w in where if not solid(*w)])
    leafage([Mat('Blown petal %d' % k, c, .7).m for k, c in enumerate(((.60, .56, .60), (.34, .06, .11), (.50, .46, .52)))],
            np.stack([(where[:, 0] - MID[0]) * U, (MID[1] - where[:, 1]) * U, np.full(len(where), .5 * U)], 1), np.tile((0., 0., 1.), (len(where), 1)), 3., rng, .2)

    # the orangery's white tubs in the crates' places, a clipped ball in each, roses in some
    for p in D['props']:
        x, y = p['pos']
        h, z = p['hw'] - 1.6, 25
        B.box(lath, x - h + 1.4, y - h + 1.4, 2.4, x + h - 1.4, y + h - 1.4, z - 1, .5)
        B.box(core, x - h + 2, y - h + 2, z - 2, x + h - 2, y + h - 2, z - .6)
        pts, sides = around(x, y, h)
        for e in sides:
            for s in (0, 2 * h - 4):
                B.on(lath, e, s, s + 4, -2.2, 0, 0, z + 1.6, .6)
            for z0, z1 in ((3, 6.4), (z - 4, z)):
                B.on(lath, e, 0, 2 * h, -2.2, -.2, z0, z1, .5)
            for f in (0, 1):
                B.tube(m.iron, [e.at(4 if f else 2 * h - 4, -.6, 7), e.at(2 * h - 4 if f else 4, -.6, z - 5)], .55, 5)
        for u in (-1, 1):
            for v in (-1, 1):
                blob(m.gold, on_top(x + u * (h - 2), y + v * (h - 2), z + 3.2), (0, 0, 0), (2.3, 2.3, 2.3), 0, 10, 6, -1)
        c = at(x, y, z + 6.5)
        ball(c, 16.4)
        if dice(x, y, 4) < .5:
            side = int(dice(x, y, 5) < .5)
            for k in range(16):
                a, b = rng.uniform(0, 2 * math.pi), rng.uniform(.15, 1)
                w = Vector((math.cos(a) * math.sqrt(1 - b * b), math.sin(a) * math.sqrt(1 - b * b), b))
                roses.append((c + w * 16.6 * U, w, side, rng.uniform(2., 2.9)))
    for p, way, side, r in roses:
        rose(petals[side], hearts[side], p, way, r)
    places, ways = np.concatenate(spots), np.concatenate(outs)
    print(len(places), 'leaves,', len(roses), 'roses', flush=True)
    leafage(leaf, places, ways, 5.2, rng)
    over = np.concatenate(over)
    leafage(sunlit, over, np.tile((0., 0., 1.), (len(over), 1)), 5.2, rng, .4)
    turret_mounts(m.iron, m.brass, m.red)
    beyond((.014, .020, .028), (.5, .7, 1.), bright=.0)
    world((.38, .48, .82), 1.0)
    key((.80, .88, 1.), 3.6, 2.6)
    return .5

"""What the Duelist's looks are made of: his Court's masks, tassels and looped velvet, gilt, and the theatre he fights in: curtains, boxes with a masked
audience, footlights, stage boards, the fly floor's gear and costume trunks. Used by the mockup's looks (duelist_looks.py) and by his kit in the game
(../ArenaKit/opera.py)."""
import math
from types import SimpleNamespace
from chapel import FLAME, cloth, ringed, timber
from kit import Mat, glow
from materials import mix, noise, painted, ramp, stencil
from mathutils import Vector
from solids import B, U, W, dice
from wax import around, blob, on_face, on_top, soft, string

RED = (1., .16, .18)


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


def finery():
    """What the three looks share: gilt, porcelain, steel, crimson."""
    return SimpleNamespace(gold=painted('Gilt', (.82, .58, .22), .30, .70, .04, (.42, .27, .12)), brass=painted('Dull brass', (.40, .31, .19), .44, .6, .10, (.18, .15, .14)),
                           porcelain=Mat('Porcelain', (.84, .82, .82), .20, 0., coat=.6).m, void=Mat('Void', (.022, .018, .030), .6).m, rouge=Mat('Rouge', (.62, .05, .11), .35).m,
                           steel=painted('Rapier steel', (.70, .74, .84), .24, .85, .04), crimson=velvet('Crimson velvet', (.46, .035, .085)), wine=velvet('Wine velvet', (.25, .020, .062)),
                           violet=velvet('Violet velvet', (.27, .17, .50)), iron=painted('Black iron', (.075, .070, .090), .42, .7, .06, (.25, .22, .24)),
                           tallow=Mat('Tallow', (.84, .78, .66), .45).m, flame=glow('Candle flame', FLAME, 24.), red=glow('Red', RED, 14.))


# --- the house ------------------------------------------------------------------------------------------------------------------------------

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


def box_wall(m, e, s0, s1, mid, z1=60):
    """The wall of a box in the house, a gilt arch in it."""
    holed(m.cream, e, s0, s1, 7, z1, mid, 42, 20, 34)
    q = on_face(e, mid)
    edged(m.gold, q, arch(42, 20, 34), 1.7, .6)
    edged(m.gold, q, arch(47.6, 17.4, 34), .6, .4)


def audience(m, e, mid, x, y):
    """What's in a box: its own curtains drawn aside, and two of the Court watching from the dark."""
    q = on_face(e, mid)
    pts = arch(42, 20, 34)
    B.put(m.gloom, [q(u, v, -3.4) for u, v in pts], [tuple(range(len(pts)))])
    for f in (-1, 1):
        rows = []
        for j in range(8):
            t = j / 7
            v = 54 - 32 * t
            w = 17 * (1 - t) ** 1.4 + 4.4 + 2.4 * max(0, t - .7)
            rows.append([q(f * (21 - w * i / 10), min(v, 34 + math.sqrt(max(0, 21 ** 2 - (21 - w * i / 10) ** 2))), -1.9 + .7 * math.cos(i * 1.9)) for i in range(11)])
        grid(m.crimson, rows if f < 0 else [r[::-1] for r in rows])
    for k, (u, v, r) in enumerate(((-7.4, 34.6, 6.6), (7.6, 33.4, 6.4))):
        blob(m.shade, q, (u, v - 11, -2.9), (8, 9, 1.3), 0, 14, 5, 0)
        mask(m, turned(q, 10 * (dice(x + k, y, 5) - .5), u, v), r, ('face', 'nose', 'half')[int(dice(x + k, y, 6) * 3)], -2., m.pale)


PARAPET = ((20., 14.6), (22.4, 15.6), (23., 17.4), (22.4, 19), (21.4, 20.4), (22.2, 24.6), (24.2, 27), (24.6, 28.4), (23.6, 29.2), (20., 29.2))  # (how far round, how high)


def parapet(m, e, mid):
    """A box's parapet, bowed out, gilt beads along it, velvet on its rail."""
    rows = [[e.at(mid + r * math.cos(a), max(-.2, (r - 13) * math.sin(a) * .74), z) for a in (math.pi * i / 24 for i in range(25))] for r, z in PARAPET]
    for k, mat in enumerate((m.gold,) * 4 + (m.cream,) * 2 + (m.gold,) * 2 + (m.wine,)):
        grid(mat, [rows[k + 1], rows[k]])
    for i in range(1, 8):
        a = math.pi * i / 8
        blob(m.gold, lambda u, v, h, a=a: e.at(mid + 21.8 * math.cos(a) + u, 8.8 * math.sin(a) * .74 + h, 22.6 + v), (0, 0, 0), (1.9, 2.3, 1.2), 0, 8, 4, 0)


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


def pelmet(m, q, s0, s1):
    """Velvet looped along a wall's top, a loop every 36 or so, a tassel between two."""
    n = max(1, round((s1 - s0) / 36))
    for k in range(n):
        swag(m.wine, m.gold, q, s0 + k * (s1 - s0) / n, s0 + (k + 1) * (s1 - s0) / n, 63.6, 10., 3.6, 12, 6)
    for k in range(1, n):
        tassel(m.gold, q, s0 + k * (s1 - s0) / n, 63, 5.4, 1.15)


def pillar(m, e, s):
    """A gilt half column, a garland wound round it."""
    p = e.at(s, 1.6, 0)
    B.lathe(m.gold, p, (0, 0, 1), [(4.4, -2), (4.4, 6), (3.4, 7), (3.9, 8.4), (2.6, 10), (2.4, 34), (2.2, 52), (3., 53.4), (2.4, 54.6), (3.6, 58), (4.8, 61), (4.8, 63.6)], 14, e.n.to_3d())
    path = [p + (e.t.to_3d() * math.cos(a) * 2.7 + e.n.to_3d() * math.sin(a) * 2.7) * U + Vector((0, 0, z * U)) for a, z in ((k * .45, 11 + k * .72) for k in range(56))]
    B.tube(m.cream, path, .7, 5)


def footlight(m, e, s):
    """A brass scallop at a wall's foot, open to the wall, its bulb behind it."""
    p, n = e.at(s, 6.4, 0), 42
    rows = []
    for v in (0, .12, .3, .5, .7, .86, 1.):
        row = []
        for i in range(n + 1):
            a = math.pi * i / n
            rib = 1 + .09 * v * math.cos(a * 14)
            r, z = (2.2 + 2.9 * v ** .7) * rib, (3.4 + 5.2 * math.sin(a) ** .7 + .5 * math.cos(a * 14)) * v
            row.append(p + (e.t.to_3d() * math.cos(a) * r + e.n.to_3d() * math.sin(a) * r * .62 + Vector((0, 0, z))) * U)
        rows.append(row)
    grid(m.gold, rows)
    grid(m.brass, [[q - e.n.to_3d() * .35 * U for q in row][::-1] for row in rows])
    B.lathe(m.brass, p, (0, 0, 1), [(4., -.2), (4., .7), (.01, .8)], 18)
    B.lathe(m.bulb, p - e.n.to_3d() * .4 * U, (0, 0, 1), [(1.1, .8), (1.9, 2.8), (1.6, 5.2), (.01, 6.6)], 12)


# --- the fly floor on the walls' tops, the stage, the trunks ------------------------------------------------------------------------------------

def planks(mats, x0, y0, x1, y1, along):
    """A square of the fly floor: boards 9 wide."""
    for k in range(4):
        a, b = k * 9 + .3, k * 9 + 8.7
        z, mat = 72 + .3 * dice(x0 + k, y0, 22), mats[int(dice(x0 + k, y0, 23) * 2)]
        B.box(mat, *((x0, y0 + a, 69, x1, y0 + b, z) if along == 'x' else (x0 + a, y0, 69, x0 + b, y1, z)), .4)


def coil(rope, x, y):
    """A coil of rope on the fly floor."""
    turn = lambda r, t, z: W(x + r * math.cos(t * .5), y + r * math.sin(t * .5), z)
    B.tube(rope, [turn(3. + .30 * t, t, 73.1 + .012 * t) for t in range(15)] + [turn(7.4 - .012 * t, t, 73.2 + .06 * t) for t in range(44)], .95, 6)


def sandbags(m, x, y, along):
    """Two sandbags side by side along a wall."""
    for f in (-1, 1):
        a, b = (x + 6.4 * f, y) if along == 'x' else (x, y + 6.4 * f)
        blob(m.canvas, on_top(a, b, 74.6), (0, 0, 0), (5.6, 7.4, 3.4) if along == 'x' else (7.4, 5.6, 3.4), 14 * f, 14, 7, -.8)
        B.tube(m.iron, [W(a, b, 77.8), W(a, b, 80)], .8, 6)


def stage(m, x, y, w=72):
    """A slab's worth of the stage: boards 9 wide, each cut somewhere."""
    for k in range(8):
        cut_ = 72 if w == 36 else 12 + 48 * dice(x + k * 3, y, 6)
        for a, b in ((0, min(w, cut_)), (cut_, w)):
            if b - a > 1:
                B.box(m.boards[int(dice(x + k + a, y + k, 3) * 4)], x + a + .2, y + k * 9 + .22, -3, x + b - .2, y + k * 9 + 8.78, .06 * dice(x + a, y + k, 4))


def trap(m, x, y):
    """A trapdoor's brass edge, its join and its two rings."""
    for a, b, c, f in ((9, 9, 63, 11), (9, 61, 63, 63), (9, 11, 11, 61), (61, 11, 63, 61), (35.4, 11, 36.6, 61)):
        B.box(m.brass if a != 35.4 else m.dark, x + a, y + b, -1, x + c, y + f, .16)
    for u in (28, 44):
        ringed(m.brass, on_top(x + u, y + 36, 0), 2.2, 3.2, .3, 18)


def tape(mat, x, y):
    """Where someone once had to stand."""
    B.box(mat, x - 6, y - 1.3, 0, x + 6, y + 1.3, .14)
    B.box(mat, x - 1.3, y + 1.3, 0, x + 1.3, y + 8, .14)


def trunk(m, x, y, h, k, label=None):
    """A costume trunk in its k'th leather, a label on it from the last house they played (how far along, 0-1)."""
    z = 31
    B.box(m.skins[k], x - h + 1, y - h + 1, 1, x + h - 1, y + h - 1, z - 8, 1.)
    B.box(m.skins[k], x - h + 1, y - h + 1, z - 7.4, x + h - 1, y + h - 1, z, 2.6)
    pts, sides = around(x, y, h)
    for e in sides:
        for u in (h * .52, h * 1.48):
            B.on(m.slat, e, u - 2.2, u + 2.2, -2, .3, 1, z - 1.4, .5)
        B.on(m.brass, e, 0, 2 * h, -2, -.4, z - 8.6, z - 6.6, .3)
        B.on(m.gold, e, h - 3, h + 3, -2, .8, z - 11.6, z - 4.6, .6)
        for u in (0, 2 * h - 5):
            for a, b in ((0, 5.4), (z - 5.4, z - .4)):
                B.on(m.gold, e, u, u + 5, -2.4, .1, a, b, .7)
    for u in (-h * .48, h * .48):
        B.box(m.slat_y, x + u - 2.2, y - h + .4, z - 1, x + u + 2.2, y + h - .4, z + 1.1, .5)
    if label is not None:
        B.box(m.cream, x - 5 + 3 * label, y - 6, z - .5, x + 5 + 3 * label, y + 7, z + .16)
    return sides


def house():
    """What the theatre is built of."""
    m = finery()
    m.cream, m.fringe = painted('Cream paint', (.50, .44, .40), .5, 0., .06, (.30, .25, .22)), timber('Gold fringe', (.70, .47, .17), 'z', .45, .6)
    m.gloom = Mat('Box gloom', (.060, .024, .034), .9).set('Emission Color', (.30, .05, .03, 1)).set('Emission Strength', .12).m
    m.pale = Mat('Porcelain in the dark', (.80, .76, .74), .3).set('Emission Color', (1., .78, .62, 1)).set('Emission Strength', .16).m
    m.shade = Mat('Someone in the dark', (.045, .040, .085), .8).m
    m.boards = [board('Stage board %d' % k, c, 0, .55) for k, c in enumerate(((.185, .148, .138), (.215, .172, .158), (.158, .126, .120), (.200, .156, .140)))]
    m.fly = {w: [timber('Fly board %s %d' % (w, k), c, w, .55) for k, c in enumerate(((.225, .165, .145), (.260, .192, .165)))] for w in 'xy'}
    m.dark, m.rope = Mat('Joint', (.034, .028, .030), .9).m, timber('Rope', (.52, .43, .32), 'x', .6, .9)
    m.canvas, m.bulb = cloth('Sandbag', (.40, .35, .31)), glow('Footlight', (1., .74, .40), 9.)
    m.worn = stencil('Spike tape', (.46, .43, .40), .7)
    m.skins = [painted('Trunk %d' % k, c, .55, 0., .10, (.34, .26, .20)) for k, c in enumerate(((.200, .105, .085), (.105, .110, .190), (.165, .075, .100)))]
    m.slat, m.slat_y = timber('Trunk slat', (.46, .33, .22), 'x'), timber('Trunk slat, across', (.46, .33, .22), 'y')
    return m

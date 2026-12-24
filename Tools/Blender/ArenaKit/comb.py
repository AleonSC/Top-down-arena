"""The Hive Queen's wild comb kit for the game's 3D view (Assets/Scripts/Game/Views/Arena/CombArena.cs): walls of honeycomb under a lumpy wax lip,
a floor of old dark comb, honey, queen cells, lit drops of honey, blocks of comb for crates and the branch the nest hangs from, each baked in Blender
from the mockup's own wax (../ArenaMockup/wax.py), all on one picture (bake.py).
Usage: ../.venv/bin/python comb.py [out file]     (../build.sh comb runs it; about 3 minutes)

The walls and the floor have no joints, so their pictures carry on into each other. comb_<l><r>: a panel whose cells go from one kind at its left end
to another at its right (c capped, o open, h honey), so any panel fits beside one that begins as it ends. ground and crust: one picture over 4 slabs
by 4 and 2 panels by 2, its far edge the same as its near one."""
import math
from types import SimpleNamespace
import numpy as np
from bake import B, CUT, M, above, file, front, kit, light, look
from kit import Mat
from materials import mix, noise, ramp, wood
from mathutils import Vector
from solids import Edge, U, W, dice
from wax import SIX, around, blob, comb_cell, comb_face, drip, hexa, honey, moulding, on_face, on_top, shake, soft, spill, string, wax

X, Y = 800., 450.              # where everything is built: Blender's own middle, so a place there is a place on the piece
GROUND, CRUST = 4 * M, 2 * M   # how far the floor's and the tops' pictures reach before they repeat
FACES = []                     # each wall material's dial: turned a little for another panel (its ends stay the same)


# --- materials that repeat ------------------------------------------------------------------------------------------------------------------

def rounded(m, period, flat):
    """Makes a material's noises repeat every `period` units: looked up round a circle that long instead of along a line. On a wall (not `flat`)
    only along it, each circle through the same place, so all panels are alike at their ends; on the floor both ways (in four dimensions)."""
    t = m.node_tree
    r = period * U / (2 * math.pi)

    def do(op, a, b=None):
        n = t.nodes.new('ShaderNodeMath')
        n.operation = op
        for i, v in enumerate((a, b)):
            if isinstance(v, (int, float)):
                n.inputs[i].default_value = v
            elif v is not None:
                t.links.new(v, n.inputs[i])
        return n.outputs[0]
    xyz, join = t.nodes.new('ShaderNodeSeparateXYZ'), t.nodes.new('ShaderNodeCombineXYZ')
    where = next(n for n in t.nodes if n.type == 'TEX_COORD')
    t.links.new(where.outputs['Object'], xyz.inputs[0])
    a = do('DIVIDE', xyz.outputs[0], r)
    w = None
    if flat:
        b = do('DIVIDE', xyz.outputs[1], r)
        parts = [do('MULTIPLY', do('SINE', a), r), do('MULTIPLY', do('COSINE', a), r), do('MULTIPLY', do('SINE', b), r)]
        w = do('MULTIPLY', do('COSINE', b), r)
    else:
        dial = t.nodes.new('ShaderNodeValue')
        FACES.append(dial.outputs[0])
        a1, a0 = do('ADD', a, dial.outputs[0]), dial.outputs[0]
        parts = [do('MULTIPLY', do('SUBTRACT', do('SINE', a1), do('SINE', a0)), r), do('MULTIPLY', do('SUBTRACT', do('COSINE', a1), do('COSINE', a0)), r), do('ADD', xyz.outputs[2], xyz.outputs[1])]
    for i, v in enumerate(parts):
        t.links.new(v, join.inputs[i])
    for n in [n for n in t.nodes if n.type == 'TEX_NOISE']:
        if w is not None:
            n.noise_dimensions = '4D'
            t.links.new(w, n.inputs['W'])
        t.links.new(join.outputs[0], n.inputs['Vector'])
    return m


def amber(name, light, thin, thick):
    """Honey in a cell: deeper in some places than others."""
    m = Mat(name, thin, .16, 0., coat=.6)
    k = mix(m, ramp(m, noise(m, 1.6, 3., .6), .30, .70, 0, 1), thin, thick)
    m.link(k, 'Base Color')
    m.link(k, 'Emission Color')
    m.set('Emission Strength', light)
    return m.m


def flame(name, middle, rim, light):
    """Lit from inside: white hot in the middle, its own colour at the rim."""
    m = Mat(name, (0, 0, 0), .3)
    f = m.n('ShaderNodeLayerWeight')
    f.inputs[0].default_value = .5
    m.link(mix(m, ramp(m, f.outputs['Facing'], .18, .80, 0, 1), middle, rim), 'Emission Color')
    m.set('Emission Strength', light)
    return m.m


def cells(make):
    """The cells' materials."""
    return SimpleNamespace(wax=make(wax('Wax', (.62, .375, .115), .40, .55, .05)), cap=make(wax('Capped cell', (.66, .43, .17), .46, .35, .02)),
                           deep=Mat('Deep cell', (.175, .085, .030), .95, spec=.1).m, honey=make(amber('Honey cell', .14, (.94, .630, .070), (.82, .455, .025))), grub=Mat('Grub', (.86, .80, .66), .35).m)


on_wall = lambda m: rounded(m, M, False)
CRUSTY, LIPPY, GLUEY = ('Nest crust', (.345, .212, .108), .50, .75, 0., 1.2), ('Wall lip', (.58, .365, .130), .44, .6, .0, 1.2), ('Propolis', (.150, .082, .045), .42, .6, 0., 1.)
wall, loose = cells(on_wall), cells(lambda m: m)
lip, lip_, glue, glue_ = on_wall(wax(*LIPPY)), wax(*LIPPY), on_wall(wax(*GLUEY)), wax(*GLUEY)
crust = rounded(wax(*CRUSTY), CRUST, True)
run, lamp = honey('Honey', .09, (.90, .555, .025), (.58, .27, .008)), flame('Honey lamp', (1., .95, .70), (1., .56, .10), 1.)
tones = [rounded(wax('Old comb %d' % k, c, .50, .5, 0., .7), GROUND, True) for k, c in enumerate(((.155, .098, .066), (.190, .120, .078), (.125, .080, .056), (.215, .138, .088)))]
seam = rounded(wax('Old comb rim', (.255, .165, .095), .5, .4, 0., .5), GROUND, True)
bark, leaves = wood('Bark', (.40, .305, .235)), [Mat('Leaf %d' % k, c, .55).m for k, c in enumerate(((.27, .47, .12), (.38, .60, .15), (.19, .36, .12)))]


def over(x, y):
    """Straight down on a wall's top."""
    look(W(x, y, 160), (0, 0, -1), (0, 1, 0))
    light((.5, .35, -1.1))


# --- the walls --------------------------------------------------------------------------------------------------------------------------------

def wall_of():
    """Three panels' length of wall; the middle one is the piece, from s = M."""
    return Edge(Vector((X - M, -Y)), Vector((X + 2 * M, -Y)))


def lumps(s, seed):
    """-1..1 along a wall, the same again every panel."""
    return sum(math.sin(2 * math.pi * (n * s / M + dice(n, seed, 77))) / n ** .6 for n in (1, 2, 3, 5, 7)) / 2.2


def strip(mat, e, profile, lump, seed):
    """A moulding along the wall, uneven: profile [(out, up)], bottom to top."""
    n = 97
    vs = []
    for d, z in profile:
        for i in range(n):
            s = i * e.len / (n - 1)
            k = lumps(s, seed) * lump * .5
            vs.append(e.at(s, d + (k if d > -1 else 0), z + (k * .5 if z < 71 else 0)))
    B.put(mat, vs, [(j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i) for j in range(len(profile) - 1) for i in range(n - 1)])


def lipped(e):
    strip(lip, e, [(-4.6, 59.6), (-.4, 59.8), (1.7, 61.2), (2.9, 64.2), (2.9, 67.6), (1.9, 70.4), (-.6, 71.8), (-4.8, 72.2), (-6.5, 72.2)], 2.2, 3)


STORE = dict(c=.29, o=.50, h=.76)  # how full: under .4 capped, over .6 honey


def panel(l, r, seed):
    for i, f in enumerate(FACES):
        f.default_value = seed * 1.7
    e = wall_of()
    B.on(wall.deep, e, 0, 3 * M, -6, -4.6, -2, 72)
    strip(glue, e, [(3.4, -10), (3.4, 1), (2.9, 4), (1.4, 6.6), (-.6, 7.6), (-4.6, 7.8)], 1.6, 8)
    lipped(e)
    w = 12.
    R = w / math.sqrt(3)
    for j in range(6):
        z = 6 + j * 1.5 * R
        for i in range(-2, 9):
            u = (i + .5 * (1 - j % 2)) * w
            rim = []
            for c, s in SIX:  # (the corners at one end of the panel shaken as those at the other)
                p, q = u + R * c, z + R * s
                a, b = shake(round(p % M, 3) % M, q, .9)
                rim.append((p + a - round(p % M, 3) % M, b))
            t = min(max(u / M, 0), 1)
            t = t * t * (3 - 2 * t)
            inside = min(1, max(0, min(u, M - u) / 16))
            store = STORE[l] * (1 - t) + STORE[r] * t + (soft(u + seed * 211, z * 1.2, 27, seed) - .5) * .62 * inside
            q = dice(u * 3 * (inside > 0), z * 3, 17 + seed * (inside > 0))
            kind = 'honey' if store > .57 + .1 * q else 'cap' if store < .40 - .1 * q else 'grub' if q > .94 and inside else 'open'
            comb_cell(on_face(e, M), rim, wall, kind, (u, z), R)
    return lambda: front(e, 1.5 * M, M / 2, M, M)


def lip_front():
    e = wall_of()
    lipped(e)
    return lambda: front(e, 1.5 * M, 65, M, 16)


def lip_top():
    e = wall_of()
    lipped(e)
    return lambda: over(X + M / 2, Y - 2)


def post():
    """The wax on a wall's corner, unrolled."""
    e = wall_of()
    B.on(lip_, e, M - 20, 2 * M - 20, -9, -6, -4, 80)
    zs = range(-8, 84, 4)
    string(lip_, [e.at(M + 12, -14, z) for z in zs], [15.4 + 2.2 * soft(z, 3, 13) + 2. * abs(z - 34) / 34 for z in zs], 48)
    for k, (s, end, fat) in enumerate(((2, 26, 3.6), (7.5, 47, 2.8), (12.5, 12, 3.9), (17, 38, 3.), (22, 20, 3.6))):  # runs down it, a drop at the end of each
        path = [76 - (76 - end) * i / 12 for i in range(13)]
        string(lip_, [e.at(M + s + .7 * math.sin(z * .13 + k * 2), -math.sqrt(max(0., 1 - ((s - 12) / 17) ** 2)) * -16 - 15.6, z) for z in path], [fat * (.72 + .34 * soft(z, k * 9, 9)) for z in path[:-2]] + [fat * 1.15, fat * .6], 18)
    return lambda: front(e, M + 12, M / 2, 24, M)


def knob():
    put = on_top(X, Y, 0)
    blob(lip_, put, (0, 0, -1), (6.4, 6.2, 3.), 20, 26, 8, -.2)
    blob(lip_, put, (1.2, .8, .2), (3.6, 3.1, 2.7), 50, 20, 8, 0.)
    return lambda: above(X, Y, 14, 14)


# --- what hangs on them ---------------------------------------------------------------------------------------------------------------------

DRIPS = ((5, 1.8, 20), (12, 2.3, 28), (20, 2.7, 36), (31, 2.4, 46))  # how long, how fat, the picture's height


def dripping(k):
    e = wall_of()
    drip(run, e, 1.5 * M, DRIPS[k][0], DRIPS[k][1], 2.6, 72.2)
    return e


def drip_front(k):
    e, h = dripping(k), DRIPS[k][2]
    return lambda: front(e, 1.5 * M, 74 - h / 2, 12, h)


def drip_top(k):
    dripping(k)
    return lambda: over(X + M / 2, Y - 2)


def queen(k):
    """A queen's cell: a ringed wax cup hanging mouth down."""
    e, long = wall_of(), (1.02, 1.3)[k]
    p = e.at(1.5 * M, 0, 40 + 14 * long)
    B.lathe(lip_, p, (0, 0, -1), [(.01, -1), (2.4, -.6), (3.2, 0), (4.4, 3 * long), (6.2, 9 * long), (6.4, 14 * long), (5.1, 20 * long), (4.1, 25 * long), (3.4, 27 * long), (2.6, 26.6 * long), (2.2, 24 * long)], 30)
    for a in range(5):
        B.lathe(loose.wax, p + Vector((0, 0, -(5 + a * 4.4) * long * U)), (0, 0, -1), [(5.2 + 1.2 * math.sin(.55 + a * .62), 0), (5.9 + 1.2 * math.sin(.65 + a * .62), .9), (5.2 + 1.2 * math.sin(.75 + a * .62), 1.8)], 30)
    return lambda: front(e, 1.5 * M, 40, 16, 38)


def lampdrop():
    """A lit drop of honey in a wax cup."""
    e = wall_of()
    p = e.at(1.5 * M, 0, 48)
    B.lathe(lip_, p, (0, 0, -1), [(.01, -6), (1.2, -5), (3.4, -3), (5.6, 0), (6., 2.4), (5., 3)], 30)
    B.lathe(lamp, p, (0, 0, -1), [(4.9, 2), (5.4, 5), (5.1, 8.4), (3.7, 12), (1.8, 15), (.5, 17.4), (.01, 18.2)], 30)
    return lambda: front(e, 1.5 * M, 42, 14, 28)


def branch(k):
    """The branch the nest hangs from: two strands twisted, twigs and leaves; the same at both ends of its 144."""
    e, long, n = Edge(Vector((X - 144, -Y)), Vector((X + 288, -Y))), 144., 24
    rng = np.random.default_rng(9 + k)
    for turn, fat in ((0., 5.4), (2.6, 3.4)):
        path, wide = [], []
        for i in range(-n, 2 * n + 1):
            a = 4 * math.pi * i / n + turn
            path.append(e.at(144 + i * long / n, 6.5 * math.sin(a), 40 + 5 * math.cos(a) + (2 if turn else 0)))
            wide.append(fat * (.86 + .34 * dice(i % n, 3, 5 + int(turn))) * (.8 + .3 * math.sin(a * 1. + 1)))
        string(bark, path, wide, 14)
        for i in range(3, n - 4, 2):
            way = Vector((rng.uniform(-.9, .9), rng.uniform(-1, .1), rng.uniform(-.1, 1.1))).normalized()
            size, root = rng.uniform(14, 24) * U, path[n + i]
            mid, tip = root + way * size * .55 + Vector((0, 0, .05)), root + way * size
            string(bark, [root, mid, tip], [wide[n + i] * .34, 1.1, .5], 8)
            for w in range(6):
                at = mid.lerp(tip, w / 5)
                out = (way + Vector((rng.normal(0, .8), rng.normal(0, .6), rng.normal(.1, .5)))).normalized()
                side, leaf = out.cross(Vector((0, .6, 1))).normalized() * rng.uniform(2.6, 3.8) * U, rng.uniform(7.5, 11.5) * U
                B.put(leaves[int(rng.integers(3))], [at, at + out * leaf * .45 + side, at + out * leaf - Vector((0, 0, .05)), at + out * leaf * .45 - side, at + out * leaf * .5 - Vector((0, 0, .03))], [(0, 4, 1), (1, 4, 2), (2, 4, 3), (3, 4, 0)])

    def aim():
        look(e.at(144 + long / 2, 0, 42) + Vector((0, -2, 1.6)), (0, 1, -.8), (0, 0, 1))
        light((.55, 1., -1.2))
    return aim


# --- floor and tops -------------------------------------------------------------------------------------------------------------------------

def ground():
    """Old dark comb trodden flat: hexagons 36 across, a row every 36."""
    B.box(seam, X - 60, Y - 60, -4, X + GROUND + 60, Y + GROUND + 60, -.55)
    for j in range(-1, 9):
        for i in range(-1, 9):
            r = dice(i % 8, j % 8)
            t = tones[0 if r < .42 else 1 if r < .68 else 2 if r < .90 else 3]
            rim = [(18 * (c > .1) - 18 * (c < -.1), 24 * s if abs(c) < .1 else 24 * s) for c, s in SIX]
            hexa(on_top(X + 18 + 36 * i + 18 * (j % 2), Y + 18 + 36 * j, 0), rim, [(.955, -.8, t), (.90, -.12, t), (.55, .12, t)], t, .1)
    return lambda: above(X + GROUND / 2, Y + GROUND / 2, GROUND, GROUND)


def crusted():
    B.box(crust, X - 60, Y - 60, -4, X + CRUST + 60, Y + CRUST + 60, 0)
    return lambda: above(X + CRUST / 2, Y + CRUST / 2, CRUST, CRUST)


def burr(k):
    """Comb the bees put wherever there's room."""
    for v in range(-2, 3):
        for u in range(-2, 3):
            cx, cy = (u + .5 * (v % 2)) * 9, v * 7.8
            if math.hypot(cx, cy) > 15.5 + 3 * dice(u, v, k + 3):
                continue
            rim = [shake(cx + 5.2 * c, cy + 5.2 * s, .7, k) for c, s in SIX]
            h, full = 3.4 - .010 * (cx * cx + cy * cy), dice(u + k * 5, v + k, 23) < .62
            hexa(on_top(X, Y, 0), rim, [(1.12, 0, lip_), (1, h, loose.wax), (.84, h - .1, loose.wax)] + ([(.78, h - 1., loose.honey)] if full else [(.76, .4, loose.deep)]), loose.honey if full else loose.deep, .4 if full else 0.)
    return lambda: above(X, Y, 44, 44)


def pool(k):
    spill(run, X, Y, (9, 11.5, 13)[k], 0, k * 2.4 + 1)
    return lambda: above(X, Y, 38, 38)


# --- blocks of comb in the crates' places ---------------------------------------------------------------------------------------------------

def block(k, heavy):
    """A block of comb; a heavy one sealed: every cell capped, bound in propolis."""
    h, x, y = 24. if heavy else 22., X + k * 7, Y + k * 5
    m = SimpleNamespace(**{**vars(loose), 'wax': loose.wax})
    frame = wax('Propolis, thick', (.225, .125, .060), .36, .6, 0., 1.) if heavy else lip_
    h -= 1.2
    pts, sides = around(x, y, h)
    B.box(m.deep, x - h + 4.4, y - h + 4.4, 0, x + h - 4.4, y + h - 4.4, 30)
    for e in sides:
        comb_face(e, m, 5, 31, 10.4, 'cap' if heavy else None, seed=int(x + y))
        B.lathe(frame, e.at(0, -1.8, 0), (0, 0, 1), [(4., 0), (3.3, 6), (3.1, 20), (3.6, 31), (2.4, 34.6), (.01, 35.2)] if not heavy else [(4.8, 0), (4.2, 6), (4.2, 28), (4.8, 32), (3.4, 35), (.01, 35.6)], 16)
        if heavy:
            string(frame, [e.at(s, .2, 17.5 + math.sin(s * .3)) for s in range(0, int(2 * h) + 1, 3)], [2.6 + 1.1 * dice(s, k, 4) for s in range(0, int(2 * h) + 1, 3)], 12)
    moulding(glue_, pts, [(1.6, 0), (1.5, 2), (.4, 4), (-2, 4.6)], .8, 6)
    moulding(frame, pts, [(-3, 28.4), (.4, 28.8), (1.4, 31), (.9, 33.8), (-1.4, 35), (-4, 35)], 1.2, 6)
    B.box(frame, x - h + 3, y - h + 3, 30, x + h - 3, y + h - 3, 33.8)
    for v in range(-2, 3):
        for u in range(-2, 3):
            cx, cy = (u + .5 * (v % 2)) * 8.6 - (2 if v % 2 else 0), v * 7.5
            if max(abs(cx), abs(cy)) > h - 3.4:
                continue
            rim = [shake(cx + 5. * c, cy + 5. * s, .6, k) for c, s in SIX]
            if heavy:
                hexa(on_top(x, y, 33.6), rim, [(1.05, -1, frame), (1, 1.2, m.wax), (.93, 1., m.wax), (.86, 1.2, m.cap), (.6, 2., m.cap)], m.cap, .25)
                continue
            full = dice(u + k * 9, v + k, 24) < .8
            hexa(on_top(x, y, 33.6), rim, [(1.05, -1, lip_), (1, 1.6, m.wax), (.84, 1.5, m.wax), (.78, .5, m.honey if full else m.deep)], m.honey if full else m.deep, .3)
    if heavy:
        for a, b in (((-h, 0), (h, 0)), ((0, -h), (0, h))):
            string(frame, [W(x + a[0] + (b[0] - a[0]) * q / 12, y + a[1] + (b[1] - a[1]) * q / 12, 35) for q in range(13)], [2.6 + 1.1 * dice(q, k, 9) for q in range(13)], 12)
    else:
        for e in sides:
            for q in range(3):
                at = k * 13 + q * 7 + sides.index(e) * 29
                drip(run, e, 5 + (2 * h - 10) * (q + .15 + .7 * dice(at, 2, 6)) / 3, 2 + 12 * dice(at, 3, 7), 1.2 + .8 * dice(at, 5, 9), 1.2, 35)
    return x, y, h + 1.2, next(e for e in sides if e.faces_you)


def block_top(k, heavy=False):
    x, y, h, _ = block(k, heavy)
    B.box(glue_ if heavy else lip_, x - h - 3, y - h - 3, 10, x + h + 3, y + h + 3, 27)
    return lambda: above(x, y, 2 * h, 2 * h)


def block_side(k, heavy=False):
    x, y, h, e = block(k, heavy)
    B.on(glue_ if heavy else lip_, e, -5, e.len + 5, -8, -5, -3, 40)
    B.on(glue_, e, -5, e.len + 5, -5, 1.4, -4, .4)
    return lambda: front(e, e.len / 2, 17.5, 2 * h, 35)


# name: how it's built, its size in units, pixels a unit, its kind (0: a picture)
PIECES = {}
for i, l in enumerate('coh'):
    for j, r in enumerate('coh'):
        PIECES['comb_' + l + r] = (lambda l=l, r=r, k=i * 3 + j: panel(l, r, k), M, M, 4, 0)
PIECES['ground'] = (ground, GROUND, GROUND, 3.5, 0)
PIECES['crust'] = (crusted, CRUST, CRUST, 3, 0)
PIECES['post'] = (post, 24, M, 5, 0)
PIECES['lip'] = (lip_front, M, 16, 6, CUT)
PIECES['liptop'] = (lip_top, M, 12, 6, CUT)
PIECES['knob'] = (knob, 14, 14, 7, CUT)
for i, d in enumerate(DRIPS):
    PIECES['drip%d' % i] = (lambda i=i: drip_front(i), 12, d[2], 7, CUT)
    PIECES['driptop%d' % i] = (lambda i=i: drip_top(i), 12, 16, 7, CUT)
for i in range(2):
    PIECES['queen%d' % i] = (lambda i=i: queen(i), 16, 38, 7, CUT)
    PIECES['branch%d' % i] = (lambda i=i: branch(i), 144, 52, 5, CUT)
    PIECES['blocktop%d' % i] = (lambda i=i: block_top(i), 44, 44, 6, 0)
    PIECES['blockside%d' % i] = (lambda i=i: block_side(i), 44, 35, 6, 0)
PIECES['lamp'] = (lampdrop, 14, 28, 8, CUT)
for i in range(3):
    PIECES['burr%d' % i] = (lambda i=i: burr(i), 44, 44, 5, CUT)
    PIECES['pool%d' % i] = (lambda i=i: pool(i), 38, 38, 5, CUT)
PIECES['sealedtop'] = (lambda: block_top(5, True), 48, 48, 6, 0)
PIECES['sealedside'] = (lambda: block_side(5, True), 48, 35, 6, 0)

kit(PIECES, file('Comb'))

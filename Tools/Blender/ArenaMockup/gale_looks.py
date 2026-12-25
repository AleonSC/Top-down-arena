"""The arena mockup's looks for the Storm Herald, second round: the owner found the first three (storm_looks.py) "not stormy enough", so here the
weather comes first (weather.py) and blows through the arena itself. stormpalace (walls of thundercloud between marble columns, high in the
sky), galleon (the deck of a flying ship in a gale), stormcoast (a harbour the sea is breaking over) and cyclone (bare stone in the eye of a storm that turns
all round it). Pieces a rule can lay, as before: panels 72 along a wall, tops 36 a side. His strikes are amber and pale blue rings on the floor, so
floors stay dark, with no light and no rings in them, and lightning keeps to the walls, the rim and the sky."""
from stage import *
from types import SimpleNamespace
from chapel import cloth, cut, timber
from looks import LAMPS, SEAMS, cell, key, lamped, tops
from reaper_looks import pads
from storm_looks import arc, clouds, ring_of, zag
from wax import around, blob, moulding, on_face, on_top, soft, string
from weather import *


def joints(e):
    """Where two panels meet, and a panel and what's left at a face's end."""
    return sorted({round(v, 1) for s, l in e.modules(72.) for v in (s, s + l) if 3 < v < e.len - 3})


def panels():
    """Every panel 72 long without a lamp on it: (face, its middle, 0-1, 0-1)."""
    for e in SEAMS:
        for s, l in e.modules(72.):
            if l > 60 and not lamped(e, s, l):
                x, y = e.world(s + l / 2)
                yield e, s + l / 2, dice(x, y, 3), dice(x, y, 6)


def glow_on(e, s, z, color, power, out=9., angle=140):
    q = e.at(s, out, z)
    spot(q, q + e.n.to_3d() + Vector((0, 0, -1.1)), color, power, angle, .4, 1.)


def lids(mats, z=72., gap=.45, up=.9, bevel=.6):
    """A wall's top in slabs of 36."""
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        B.box(mats[int(dice(i, j, 71) * len(mats))], x0 + gap, y0 + gap, z - 3, x1 - gap, y1 - gap, z + up - .5 * dice(i, j, 72), bevel)


def flags(mats, joint, gap=.7, cuts=(.30, .5, .72)):
    """A floor of slabs in squares of 72, some of them cut in two or three."""
    B.box(joint, -120, -20, -90, 1720, 920, -.9)
    for x, y in TILES + [(782, y) for y in range(18, 882, 72)]:
        r, w = dice(x, y), 36 if x == 782 else 72
        parts = [(0, 0, w, 72)] if r < cuts[0] else [(0, 0, w, 30), (0, 30, w, 72)] if r < cuts[1] else [(0, 0, w * .56, 72), (w * .56, 0, w, 72)] if r < cuts[2] else [(0, 0, w * .5, 40), (w * .5, 0, w, 40), (0, 40, w, 72)]
        for k, (a, b, c, d) in enumerate(parts):
            B.box(mats[int(dice(x + k, y, 3) * len(mats))], x + a + gap, y + b + gap, -4, x + c - gap, y + d - gap, -.25 * dice(x, y + k, 4), .9)


def rim_posts(every=108.):
    """Places along the rim's top: (x, y, along it, 'n' | 's' | 'side')."""
    for p, q, d, n, rim in tops():
        if rim:
            long, count = (q - p).length, max(1, round((q - p).length / every))
            for i in range(count + 1):
                c = p + d * long * i / count
                yield c.x, c.y, d, 'n' if c.y < 20 and abs(d.x) > .5 else 's' if c.y > 880 and abs(d.x) > .5 else 'side'


# --- materials --------------------------------------------------------------------------------------------------------------------------

def marble(name, color, vein, rough=.30, wet=False):
    m = Mat(name, color, rough, 0., coat=.35 if wet else .1)
    f = noise(m, .85, 7., .62, 1.7)
    a = m.n('ShaderNodeMath', operation='SUBTRACT')
    a.inputs[1].default_value = .5
    m.link(f, a.inputs[0])
    b = m.n('ShaderNodeMath', operation='ABSOLUTE')
    m.link(a.outputs[0], b.inputs[0])
    c = mix(m, ramp(m, noise(m, .5, 5.), .3, .7, 0, 1), tuple(v * .78 for v in color), tuple(min(1, v * 1.12) for v in color))
    m.link(mix(m, ramp(m, b.outputs[0], .0, .035, .8, 0), c, vein), 'Base Color')
    m.link(ramp(m, noise(m, 1.1, 4.), .35, .65, rough * .45 if wet else rough * .8, rough * 1.4), 'Roughness')
    bump(m, (noise(m, 9., 4.), .05, .01))
    return m.m


def soaked(name, color, way='x', rough=.5):
    """Boards the rain stands on."""
    m = Mat(name, color, rough, 0., spec=.55)
    p = m.n('ShaderNodeMapping')
    p.inputs['Scale'].default_value = tuple(1.1 if a == way else 12. for a in 'xyz')
    m.link(m.coords(), p.inputs[0])
    f = m.n('ShaderNodeTexNoise', Scale=1.4, Detail=8., Roughness=.7, Distortion=.8)
    m.link(p.outputs[0], f.inputs['Vector'])
    pool = ramp(m, noise(m, .42, 4., .55, .5), .42, .60, 0, 1)
    c = mix(m, ramp(m, f.outputs[0], .3, .7, 0, 1), tuple(v * .55 for v in color), color)
    m.link(mix(m, pool, c, tuple(v * .84 for v in color)), 'Base Color')
    m.link(ramp(m, pool, 0, 1, rough, .20), 'Roughness')
    dry = ramp(m, pool, 0, 1, 1, .1)
    q = m.n('ShaderNodeMath', operation='MULTIPLY')
    m.link(f.outputs[0], q.inputs[0])
    m.link(dry, q.inputs[1])
    bump(m, (q.outputs[0], .35, .012))
    return m.m


def water(name, much=.8, lo=.46, hi=.66, foot=None, fine=9.):
    """Water in the air or down a wall: streaks of it, see-through between them. foot: (z, z) it thins out between, units."""
    m = Mat(name, (.74, .84, .90), .16, 0., spec=.6)
    p = m.n('ShaderNodeMapping')
    p.inputs['Scale'].default_value = (fine, fine, .75)
    m.link(m.coords(), p.inputs[0])
    f = m.n('ShaderNodeTexNoise', Scale=1., Detail=4., Roughness=.6, Distortion=.35)
    m.link(p.outputs[0], f.inputs['Vector'])
    k = ramp(m, f.outputs[0], lo, hi, 0, much)
    if foot:
        sep, q = m.n('ShaderNodeSeparateXYZ'), m.n('ShaderNodeMath', operation='MULTIPLY')
        m.link(m.coords(), sep.inputs[0])
        m.link(k, q.inputs[0])
        m.link(ramp(m, sep.outputs[2], foot[0] * U, foot[1] * U, .25, 1), q.inputs[1])
        k = q.outputs[0]
    m.link(k, 'Alpha')
    m.set('Emission Color', (*lin((.55, .72, .86)), 1)).set('Emission Strength', .16)
    return m.m


# --- stormpalace: walls of cloud ----------------------------------------------------------------------------------------------------------

def column(m, p, r, z0, z1):
    """A fluted column with a gold foot and head; p is the middle of its foot at z = 0 (Blender)."""
    n = 40
    ring = lambda z, k: [p + Vector((math.cos(a), math.sin(a), 0)) * r * k * (1 - .075 * abs(math.sin(5 * a)) ** .6) * U + UP * z * U for a in (2 * math.pi * i / n for i in range(n))]
    vs = ring(z0 + 5, 1.) + ring((z0 + z1) / 2, .97) + ring(z1 - 7, .88)
    B.put(m.marble, vs, [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(2) for i in range(n)])
    f, h = p + UP * z0 * U, p + UP * (z1 - 7) * U
    B.lathe(m.marble, f, UP, [(r * 1.42, 0), (r * 1.42, 2), (r * 1.30, 2.3), (r * 1.34, 3.3), (r * 1.12, 4.2)], 28)
    B.lathe(m.gold, f, UP, [(r * 1.08, 4.), (r * 1.18, 4.6), (r * 1.08, 5.4), (r * .95, 5.6)], 28)
    B.lathe(m.gold, h, UP, [(r * .86, -1.2), (r * 1.0, -.6), (r * .92, 0), (r * 1.02, 1.6), (r * 1.34, 4.2), (r * 1.46, 5.), (r * 1.46, 7.2)], 28)


def stormpalace():
    m, rng = SimpleNamespace(), np.random.default_rng(15)
    m.marble, m.marble2 = marble('Marble', (.52, .54, .60), (.25, .28, .38), .30, True), marble('Marble, greyer', (.42, .445, .515), (.21, .24, .33), .30, True)
    m.gold = painted('Gold', (.88, .62, .26), .26, .9, .03, (.55, .36, .16))
    m.storm = cloud('Storm wall', (.026, .033, .066), (.29, .325, .43), (.36, .52, 1.), 1.5, .26, .57, .74, .42)
    m.spill = cloud('Cloud over the tops', (.030, .037, .070), (.250, .280, .375), (.40, .56, 1.), 1.3, .42, .60, .74, .6)
    crawl = glow('Crawling lightning', (.80, .89, 1.), 15., sample=False), glow('Crawling lightning, forks', (.40, .58, 1.), 6., sample=False)
    rune, red, bolts = glow('Rune', (.62, .80, 1.), 9.), glow('Red', RED, 14.), bolt_lights()
    m.breath = vapour('Mist round a cloud', (.36, .42, .58), .62, .92, (1.0, 1.7), .26, .62)
    layers = ((30, 5.6), (15, 3.7), (7.5, 1.8), (3.8, .7))

    for pts, hole in LOOPS:
        B.sweep(m.storm, pts, [(-5., -90), (-5., 64)])
        B.sweep(m.marble2, pts, [(5.4, -90), (5.4, 2.4), (4.6, 3.4), (-4, 3.4)])
        B.sweep(m.marble, pts, [(-3, 57.), (4.6, 57.), (5.6, 58.4), (5.6, 61.4), (7., 63.4), (7., 65.6)])
        B.sweep(m.gold, pts, [(7., 65.2), (8., 65.8), (8.4, 67.2), (8., 69.4), (6.6, 70.8), (4.4, 71.2), (-.4, 70.)])
    B.fill(m.marble2, LOOPS, -.4, 70.)
    lids((m.marble, m.marble2, m.marble), 71.2)
    for e in EDGES:
        cloud_face(m.storm, e, layers, 3., 59., -6., 1.6)
    for e in SEAMS:
        for s in joints(e):
            column(m, e.at(s, 4.4, 0), 5.2, 3.2, 58)
    for e, mid, r, q in panels():
        if r < .34:  # lightning crawling over the cloud
            f = 1 if q < .5 else -1
            a, b = e.at(mid - f * 27, 8.6, 20 + 10 * q), e.at(mid + f * 27, 8.6, 32 + 14 * q)
            pts = jagged(a, b, rng, .10, 4)
            string(crawl[0], pts, [.75 - .3 * k / len(pts) for k in range(len(pts))], 6)
            for k in (4, 7, 11):
                z = pts[k]
                pt = jagged(z, z + (e.t.to_3d() * f * rng.uniform(4, 14) + UP * rng.choice((-1, 1)) * rng.uniform(8, 16) + e.n.to_3d()) * U, rng, .14, 3)
                string(crawl[1], pt, [.5 * (1 - .8 * i / len(pt)) for i in range(len(pt))], 5)
            glow_on(e, mid, 38, (.36, .54, 1.), 150)
        elif r < .80 and e.faces_you:  # cloud pouring over the top and down the wall
            for k in range(4):
                a, w = mid - 25 + 16 * k + 9 * dice(mid, k, 5), (10, 17, 14, 8)[(k + int(4 * q)) % 4] * (.85 + .4 * dice(mid, k, 6))
                for g in range(4):
                    puff(m.spill, e.at(a + rng.uniform(-6, 6), (-9, 1, 6, 6)[g], (72, 69, 58, 46)[g] - 6 * dice(mid, k, 7)), w * (.95, 1., .75, .46)[g], rng, .66)
                foot_mist(m.breath, e, a + rng.uniform(-8, 8), w * 5.2, w * 3.2, rng, 14, 66 - 16 * (k % 2))
    for e, s in LAMPS:  # his sign in a gold ring
        put, n3 = lambda u, v, h, e=e, s=s: e.at(s + u, 10.5 + h, 35 + v), e.n.to_3d()
        ring_of(m.gold, put(0, 0, 0), n3, 12.5, 1.5, 44, 8)
        zag(rune, put, 4.3, -.8, .8)
        for a in (.5, 2.64):
            B.tube(m.gold, [put(12.5 * math.cos(a), 12.5 * math.sin(a), 0), put(17 * math.cos(a), 17 * math.sin(a), -9)], .8, 7)
        glow_on(e, s, 42, (.46, .64, 1.), 230, 15)

    # the rim: gold bolts standing on it, lightning between them and out of the sky
    heads = {}
    for x, y, d, side in rim_posts():
        B.box(m.marble, x - 8, y - 8, 72, x + 8, y + 8, 76, 1.)
        B.box(m.gold, x - 5, y - 5, 76, x + 5, y + 5, 78, .6)
        dx = Vector((d.x, -d.y, 0))
        put = lambda u, v, h: at(x, y, 90 + v) + (dx * u + dx.cross(UP) * h) * U
        zag(m.gold, put, 5.6, -1.1, 1.1)
        heads.setdefault((side, round(y) if abs(d.x) > .5 else round(x)), []).append(at(x, y, 101))
    for (side, _), row in heads.items():
        for a, b in zip(row, row[1:]):
            if rng.random() < (.5 if side != 's' else .34):
                arc(bolts, a, b, rng, .62, .10, 10, 3, .06)
    for k in (2, 7, 13):
        row = [p for (side, _), r in heads.items() if side == 'n' for p in r]
        b = row[k % len(row)]
        bolt(bolts, b + Vector((rng.uniform(-60, 60), 40, 330)) * U, b, rng, 2.4)

    # the floor: dark wet marble, his sign let into it
    slate = [marble('Wet slate %d' % k, c, v, .34, True) for k, (c, v) in enumerate((((.092, .108, .152), (.165, .19, .25)), ((.110, .128, .176), (.18, .205, .265)), ((.078, .092, .132), (.15, .175, .235))))]
    flags(slate, Mat('Joint', (.025, .030, .045), .5).m)
    zag(marble('Inlay', (.20, .23, .30), (.27, .30, .38), .4), on_top(800, 450, .02), 21., 0, .1)

    # storms kept in gold and glass, in the crates' places
    jar, glass = cloud('Kept storm', (.05, .07, .16), (.33, .38, .54), (.42, .60, 1.), 2.6, .8, .46, .64), clear('Jar', (.82, .90, 1.), .05, .94, .35)
    for p in D['props']:
        x, y = p['pos']
        h, z = p['hw'] - .6, 34
        B.box(m.marble, x - h, y - h, 0, x + h, y + h, 5, .8)
        for k in range(9):
            a, r = 2.4 * k, 3.6 * math.sqrt(k)
            blob(jar, on_top(x, y, 0), (r * math.cos(a), r * math.sin(a), 15 + 9 * dice(x + k, y, 5)), (8, 8, 7.5), 0, 16, 10, -1.)
        B.box(glass, x - h + 2, y - h + 2, 5, x + h - 2, y + h - 2, z - 1)
        for u in (-1, 1):
            for v in (-1, 1):
                B.lathe(m.gold, at(x + u * (h - 2.4), y + v * (h - 2.4), 4), UP, [(2.2, 0), (2.5, 1), (1.5, 2.4), (1.5, z - 10), (2.5, z - 8), (2.2, z - 6)], 14)
        for u in (-1, 1):
            B.box(m.gold, x - h, y + u * h, z - 3, x + h, y + u * (h - 4.6), z + .6, .9)
            B.box(m.gold, x + u * h, y - h + 4.6, z - 3, x + u * (h - 4.6), y + h - 4.6, z + .6, .9)
        zag(m.gold, on_top(x, y, z - 1.2), 3.6, 0, 1.6)
    turret_mounts(m.marble2, m.gold, red)

    clouds()
    strike_tops(bolts, ((470, 170), (1180, 160)), rng, r=2.2)
    for x, y, s in ((-20, -330, 120), (240, -420, 165), (560, -350, 110), (860, -440, 180), (1190, -350, 125), (1480, -410, 160), (1760, -300, 130)):
        thunderhead(m.storm, x, y, -90, s, rng)
    for x in (380, 1010, 1330):
        a = at(x, -300, 260)
        bolt(bolts, a, a + Vector((rng.uniform(-50, 50), 0, -300)) * U, rng, 2.2, 5, .13, 0)
    scud(vapour('Torn cloud', (.46, .54, .74), .55, .66, (.13, .60)), int(20 * MANY), (78, 145))
    ground_mist(vapour('Cloud running off the walls', (.50, .59, .82), .52, .62, (.30, .85), .36, .66, True), 40)
    rain(3000, much=.34, slant=.8, long=(28, 70))
    splashes(2000)
    air()
    world((.34, .45, .76), .74)
    key((.82, .90, 1.), 3.4, 5.4)
    return .5


# --- galleon: a flying ship in a gale --------------------------------------------------------------------------------------------------------

def rope_coil(mat, p, n3, t3, r, long, fat=.75, loops=4):
    """A coil of rope hung from p."""
    for k in range(loops):
        w, h = r * (.72 + .12 * k), long * (.80 + .07 * k)
        pts = [p + (t3 * w * math.sin(a) + UP * h * (math.cos(a) - 1) / 2 + n3 * (.4 + .5 * k + .5 * math.cos(a * 2))) * U for a in (2 * math.pi * i / 20 for i in range(21))]
        string(mat, pts, [fat] * 21, 6)


def anchor(mat, put, k=1.):
    string(mat, [put(0, 19 * k, 2), put(0, -15 * k, 2)], [1.7 * k, 2.2 * k], 9)
    string(mat, [put(-9 * k, 13 * k, 2), put(9 * k, 13 * k, 2)], [1.2 * k, 1.2 * k], 8)
    arm = [(-15, -3), (-13.6, -9), (-8, -14.4), (0, -16.4), (8, -14.4), (13.6, -9), (15, -3)]
    string(mat, [put(u * k, v * k, 2) for u, v in arm], [.7 * k, 1.6 * k, 2.1 * k, 2.5 * k, 2.1 * k, 1.6 * k, .7 * k], 9)
    for f in (-1, 1):
        cut(mat, put, [(f * u * k, v * k) for u, v in (((15.6, .5), (10, -5.4), (17.4, -7.6)) if f < 0 else ((17.4, -7.6), (10, -5.4), (15.6, .5))[::1])][::1], .8, 3.2)


def lantern(m, e, s, z=50., k=1.):
    """A storm lantern swung out by the wind."""
    top = e.at(s, 9, z)
    B.tube(m.iron, [e.at(s, -1, z - 6), e.at(s, 5, z - 1), top], .9, 7)
    lean = (Vector((.42, 0, -1))).normalized()
    p = top + lean * 5 * U
    B.tube(m.rope, [top, p], .35, 5)
    B.lathe(m.brass, p, lean, [(.01, -1.6), (1.6, -1.2), (4.4 * k, 1.6), (4.6 * k, 2.4), (3.4 * k, 2.6)], 14)
    B.lathe(m.lamp, p, lean, [(3. * k, 2.6), (3.5 * k, 5), (3.5 * k, 9), (3. * k, 11.4)], 14)
    for a in range(6):
        c = lean.orthogonal().normalized()
        c = Matrix.Rotation(a * math.pi / 3, 3, lean) @ c
        B.tube(m.brass, [p + (lean * 2.4 + c * 3.8 * k) * U, p + (lean * 11.6 + c * 3.8 * k) * U], .4, 5)
    B.lathe(m.brass, p, lean, [(3.4 * k, 11.2), (4.6 * k, 11.6), (4.4 * k, 13), (.01, 13.4)], 14)
    q = p + (lean * 7 + e.n.to_3d() * 7) * U
    spot(q, q + e.n.to_3d() * .8 + Vector((.2, 0, -1.3)), (1., .66, .34), 190, 150, .3, 1.)


def galleon():
    m, rng = SimpleNamespace(), np.random.default_rng(21)
    tones = ((.330, .225, .150), (.280, .190, .130), (.380, .262, .176))
    m.hull = {w: [timber('Hull %s %d' % (w, k), c, w, .5, .5) for k, c in enumerate(tones)] for w in 'xyz'}
    m.cap = {w: [soaked('Rail %s %d' % (w, k), tuple(v * 1.12 for v in c), w, .46) for k, c in enumerate(tones)] for w in 'xy'}
    m.blue, m.tar = painted('Ship blue', (.075, .165, .345), .42, .05, .10, (.24, .20, .17)), painted('Tarred oak', (.060, .050, .046), .42, .0, .06, (.14, .11, .09))
    m.brass, m.iron = painted('Brass', (.72, .50, .21), .30, .85, .06, (.34, .24, .13)), painted('Wet iron', (.075, .080, .090), .34, .75, .08, (.26, .16, .11))
    m.rope, m.canvas, m.dark = cloth('Rope', (.50, .40, .27)), cloth('Wet canvas', (.56, .55, .52)), Mat('Below', (.012, .012, .016), .9).m
    m.flag = [cloth('Pennant %d' % k, c) for k, c in enumerate(((.085, .21, .56), (.70, .73, .78), (.62, .25, .10)))]
    m.lamp, m.pane, red, bolts = glow('Lantern', (1., .68, .34), 11.), glow('Cabin light', (1., .60, .26), 2.1), glow('Red', RED, 14.), bolt_lights()

    for pts, hole in LOOPS:
        B.sweep(m.dark, pts, [(-3.4, -90), (-3.4, 64)])
        B.sweep(m.tar, pts, [(3.8, -90), (3.8, 5), (2.8, 6.4), (-3.4, 6.4)])
        B.sweep(m.brass, pts, [(-3, 57.6), (3.1, 57.6), (3.6, 58.2), (3.6, 59.4), (3., 60.)])
        B.sweep(m.tar, pts, [(3., 60.), (4.6, 61.2), (4.6, 68.4), (3.4, 70), (-3, 70)])
    B.fill(m.tar, LOOPS, -3, 70)
    for e in EDGES:
        w = 'x' if abs(e.t.x) > .5 else 'y'
        x0, y0 = e.world(0)
        for k in range(6):
            z0, z1 = 6.4 + 8.55 * k, 6.4 + 8.55 * (k + 1)
            s, i = -72 * dice(x0 + k, y0, 21), 0
            while s < e.len:
                l = 62 + 46 * dice(x0 + i, y0 + k, 22)
                a, b = max(.2, s + .25), min(e.len - .2, s + l - .25)
                if b - a > 1:
                    mat = m.blue if k == 5 else m.hull[w][int(dice(x0 + i, y0 + k, 23) * 3)]
                    B.on(mat, e, a, b, -3, (.4 if k != 5 else 1.5) + .8 * dice(i, k + x0, 24), z0 + .2, z1 - .2, .7)
                s, i = s + l, i + 1
    for e in SEAMS:
        for s in joints(e):  # a rib over the joint
            B.on(m.hull['z'][0], e, s - 3.4, s + 3.4, -1, 4., 5, 58, 1.)
            for z in (13, 30, 50):
                B.lathe(m.iron, e.at(s, 4., z), e.n.to_3d(), [(1.5, 0), (1.2, .7), (.01, .9)], 9)
    for e, mid, r, q in panels():
        n3, t3, put = e.n.to_3d(), e.t.to_3d(), on_face(e, mid, 31)
        if r < .24:  # a porthole
            p = e.at(mid, 1.4, 31)
            B.lathe(m.brass, p, n3, [(17, -1), (17, 1.2), (16, 2.6), (13, 3), (11.6, 1.8), (11.4, .2)], 40)
            B.lathe(m.pane, p, n3, [(11.6, .3), (.01, .3)], 32)
            for a in (0, math.pi / 2):
                B.tube(m.brass, [put(-11.6 * math.cos(a), -11.6 * math.sin(a), 2.2), put(11.6 * math.cos(a), 11.6 * math.sin(a), 2.2)], .75, 6)
            for k in range(8):
                a = math.pi / 8 + math.pi / 4 * k
                B.lathe(m.iron, put(14.8 * math.cos(a), 14.8 * math.sin(a), 4.1), n3, [(1.2, 0), (.9, .6), (.01, .8)], 8)
            glow_on(e, mid, 34, (1., .60, .28), 75)
        elif r < .42:  # rope on a pin rail
            B.on(m.cap['x' if abs(e.t.x) > .5 else 'y'][1], e, mid - 29, mid + 29, 0, 6.4, 43, 47, .9)
            for k in range(4):
                p = e.at(mid - 21 + 14 * k, 4.4, 50)
                B.lathe(m.brass, p + UP * -9 * U, UP, [(.01, 0), (.9, .6), (.9, 5), (1.5, 8), (1.1, 11), (1.4, 13), (.01, 14)], 9)
                if dice(mid, k, 31) < .8:
                    rope_coil(m.rope, e.at(mid - 21 + 14 * k, 5.4, 46), n3, t3, 5.4, 25 + 9 * dice(mid, k, 32))
        elif r < .66:  # canvas lashed down, one corner loose
            B.tube(m.rope, [e.at(mid - 30, 3.6, 55), e.at(mid + 30, 3.6, 55)], .7, 6)
            wind = e.t.x
            sheet(m.canvas, e.at(mid - 27, 4., 54), e.at(mid + 25, 4., 54), (0, 0, -40), t3 * wind * 15 + n3 * 9 + UP * 9 * abs(wind), mid + q, 22, 16, .34, 1.1)
            for k in range(6):
                ring_of(m.brass, e.at(mid - 26 + 10.2 * k, 4.4, 53.6), n3, 1.1, .35, 10, 5)
        elif r < .84:
            anchor(m.iron, put, 1.12)
            string(m.rope, [put(0, 21, 2.4), put(5, 17, 5), put(3, 8, 5), put(-6, 2, 4.8), put(-3, -7, 5), put(8, -10, 4.6), put(17, -21, 3)], [.8] * 7, 7)
    for e, s in LAMPS:
        lantern(m, e, s, 51, 1.25)

    # the tops: a deck's boards, a line made fast along them; pennants on the rim, masts and torn sails on its far side
    have = set(WALLCELLS)
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        along = (i - 1, j) in have or (i + 1, j) in have
        for k in range(3):
            c = m.cap['y' if along else 'x'][int(dice(i * 3 + k, j, 25) * 3)]
            a = (x0 + 12 * k + .3, y0 + 1.2, x0 + 12 * k + 11.7, y1 - 1.2) if along else (x0 + 1.2, y0 + 12 * k + .3, x1 - 1.2, y0 + 12 * k + 11.7)
            B.box(c, a[0], a[1], 69, a[2], a[3], 72.6 - .5 * dice(i + k, j, 26), .6)
    for p, q, d, n, rim in tops():
        long = (q - p).length
        if not rim:
            for f in (-1, 1):
                pts = [p + d * long * k / 40 + n * f * (11 + 1.6 * math.sin(k * .9 + p.x)) for k in range(41)]
                string(m.rope, [at(c.x, c.y, 73.4 + .3 * math.sin(k)) for k, c in enumerate(pts)], [.85] * 41, 6)
            for k in range(int(long / 144) + 1):
                c = p + d * min(long - 14, 40 + 144 * k)
                B.lathe(m.iron, at(c.x, c.y, 72), UP, [(5, 0), (5, 1), (2.6, 2), (2.4, 6), (4.6, 8), (4.2, 9.4), (.01, 9.8)], 16)  # (a bollard)
    for k, (x, y, d, side) in enumerate(rim_posts(108)):
        B.lathe(m.tar, at(x, y, 72), UP, [(3.4, 0), (3.4, 2), (1.5, 3), (1.1, 34), (.01, 35)], 9)
        a = at(x, y, 104)
        sheet(m.flag[k % 3], a, a - UP * 17 * U, (46, 5 * math.sin(k), -3), (14, 4 * math.sin(2 * k), 3), k, 6, 22, .30, 2.4)
        if side == 'n' and k % 4 == 1:
            B.lathe(m.hull['z'][2], at(x, y - 26, -40), UP, [(9, 0), (7.6, 160), (5, 300), (.01, 304)], 16)
            for z, w, hang in ((128, 118, 0), (236, 92, 92)):
                a, b = at(x - w, y - 30, z), at(x + w, y - 34, z + 6)
                B.tube(m.hull['x'][1], [a, b], 3.4, 10)
                if hang:
                    sheet(m.canvas, a, b, (0, 0, -hang), (26, 60, 6), k, 34, 26, .55, 3., 26)
                else:
                    sheet(m.canvas, a, b, (0, 0, -56), (30, 8, 5), k + 7, 34, 18, .62, 3., 14)
            for f in (-1, 1):
                for g in (0, 1, 2):
                    B.tube(m.tar, [at(x, y - 26, 250), at(x + f * (56 + 16 * g), y - 4, 72)], .7, 5)
    for x in (300, 1120):
        b = at(x, -26, 262)
        bolt(bolts, b + Vector((40, 60, 190)) * U, b, rng, 2.4)

    # the deck: long wet boards, a grating in the middle
    deck = [soaked('Deck %d' % k, c, 'x', .5) for k, c in enumerate(((.158, .124, .104), (.134, .106, .092), (.180, .142, .118)))]
    B.box(m.dark, -120, -20, -90, 1720, 920, -.8)
    for k in range(78):
        y, x, i = -18 + 12 * k, -118 - 150 * dice(k, 1, 33), 0
        while x < 1720:
            l = 150 + 90 * dice(k, i, 34)
            B.box(deck[int(dice(i, k, 35) * 3)], max(-120, x + .3), y + .35, -4, min(1720, x + l - .3), y + 11.65, -.3 * dice(i, k, 36), .5)
            for u in (3, l - 3):
                if -100 < x + u < 1700:
                    for v in (3, 9):
                        B.lathe(m.iron, at(x + u, y + v, -.1), UP, [(.75, 0), (.01, .15)], 6)
            x, i = x + l, i + 1
    B.box(m.tar, 740, 408, -1, 860, 492, .5, .3)
    for k in range(13):
        B.box(deck[2], 744, 411 + 6.3 * k, 0, 856, 413.4 + 6.3 * k, 1.1, .3)
    for k in range(18):
        B.box(deck[2], 744.6 + 6.3 * k, 411, 0, 747 + 6.3 * k, 489, 1., .3)

    # cargo under ropes
    for p in D['props']:
        x, y = p['pos']
        h, z = p['hw'] - 1.4, 33
        B.box(m.dark, x - h + 1.5, y - h + 1.5, 0, x + h - 1.5, y + h - 1.5, z - 1.5)
        for k in range(4):
            a = -h + 2 * h * k / 4
            B.box(m.cap['x'][int(dice(x, y + k, 41) * 3)], x - h, y + a + .3, z - 3, x + h, y + a + h / 2 - .3, z, .6)
            for f in (-1, 1):
                B.box(m.hull['x'][int(dice(x + k, y + f, 42) * 3)], x - h, y + f * h, 1 + 7.4 * k, x + h, y + f * (h - 2), 8 + 7.4 * k, .5)
                B.box(m.hull['y'][int(dice(x + k, y + f, 43) * 3)], x + f * h, y - h, 1 + 7.4 * k, x + f * (h - 2), y + h, 8 + 7.4 * k, .5)
        for u in (-1, 1):
            for v in (-1, 1):
                B.box(m.iron, x + u * (h + .6), y + v * (h + .6), .5, x + u * (h - 4), y + v * (h - 4), z + .6, .6)
        for f in (-.42, .42):
            o, g = h + 1.2, z + .9
            string(m.rope, [at(x + f * h, y - o, 1), at(x + f * h, y - o, g), at(x + f * h, y, g + .5), at(x + f * h, y + o, g), at(x + f * h, y + o, 1)], [.95] * 5, 7)
            string(m.rope, [at(x - o, y + f * h, 1), at(x - o, y + f * h, g), at(x, y + f * h, g + 1.2), at(x + o, y + f * h, g), at(x + o, y + f * h, 1)], [.95] * 5, 7)
        blob(m.rope, on_top(x + .42 * h, y - .42 * h, z), (0, 0, 1.6), (2.4, 2.4, 2.), 0, 10, 6)
    turret_mounts(m.tar, m.brass, red)

    clouds()
    strike_tops(bolts, ((1240, 150),), rng, r=2.2)
    head = cloud('Thunderhead', (.035, .042, .075), (.215, .245, .330), (.40, .52, 1.), 1.1, .12, .56, .72)
    for x, y, s in ((60, -460, 150), (470, -520, 190), (930, -500, 170), (1390, -540, 200), (1770, -440, 150)):
        thunderhead(head, x, y, -110, s, rng)
    scud(vapour('Flying cloud', (.50, .57, .72), .55, .55, (.13, .60)), int(17 * MANY), (78, 140))
    rain(3600, much=.36, slant=.85, long=(30, 74))
    splashes(2600)
    air()
    world((.40, .50, .74), .80)
    key((.84, .90, 1.), 3.7, 4.6)
    return .55


# --- stormcoast: the sea breaking over a harbour ---------------------------------------------------------------------------------------------

def burst(m, p, k, rng, lean=(0, 0), n=30):
    """A wave thrown up against the wall: sheets of water falling apart into drops, spray hanging round it. p: its foot (Blender), k: its size."""
    for i in range(n):
        a, r = rng.uniform(0, 6.28), rng.uniform(.05, 1.) ** .6
        out = Vector((math.cos(a) * 34 + lean[0] * rng.uniform(.3, 1.2), math.sin(a) * 10 + lean[1] * rng.uniform(.3, 1.2), 0)) * r
        high, pts = 66 * (1.15 - .65 * r) * rng.uniform(.6, 1.15), []
        for j in range(8):
            t = j / 7
            pts.append(p + (out * t * 1.1 + UP * high * (1.9 * t - 1.05 * t * t) + Vector(rng.normal(0, 1.4, 3)) * t) * k * U)
        w = rng.uniform(1.6, 5.2) * k
        string(m.spray, pts, [w * (1.2 - 1.12 * (j / 7) ** 1.4) for j in range(8)], 8)
        for _ in range(16):
            q = pts[int(rng.integers(3, 8))] + Vector(rng.normal(0, 7.5, 3)) * k * U
            s = rng.uniform(.25, 1.) ** 2 * 1.6 * k
            B.lathe(m.drops, q, UP, [(.01, -s), (s * .8, -s * .5), (s, 0), (s * .7, s * .7), (.01, s * 1.5)], 6)
    _, up, to = eye()
    for f in range(3):
        M = Matrix((Vector((1, 0, 0)), up, to)).transposed().to_4x4()
        card(m.hang, Matrix.Translation(p + Vector((rng.uniform(-14, 14), 0, rng.uniform(-22, 0))) * k * U + to * (6 * f - 4) * U) @ M, rng.uniform(110, 150) * k, rng.uniform(80, 105) * k)


def fall(mat, e, s0, s1, rng, top=70.6, lip=5.6, foot=0., out=2.2):
    """A sheet of water off a wall's top, down its face."""
    n = max(2, round((s1 - s0) / 5))
    rows = ((-9, top + 2.2), (-1, top + 2.3), (lip - .6, top + 1.4), (lip + .7, top - 3), (lip + out, top * .62), (lip + out + .8, foot))
    wob = [rng.uniform(-.7, .7) for _ in range(n + 1)]
    grid(mat, [e.at(s0 + (s1 - s0) * i / n, d + (wob[i] if k > 2 else 0), z) for k, (d, z) in enumerate(rows) for i in range(n + 1)], n, len(rows) - 1)


def foot_mist(mat, e, s, w, h, rng, d=11., z=1.):
    """Mist or spray hanging before a face, at (s, z)."""
    _, up, to = eye()
    M = Matrix((Vector((1, 0, 0)), up, to)).transposed().to_4x4()
    x, y = e.world(s, d)
    card(mat, Matrix.Translation(at(x, y, z) - up * h * .32 * U + to * 3 * U) @ M, w, h)


def sea(mat, z=-46., high=40.):
    """A heavy sea all round, rolling in at the arena."""
    nx, ny = 330, 250
    gx, gy = np.meshgrid(np.linspace(-900, 2500, nx + 1), np.linspace(-800, 1650, ny + 1))
    h, rng = np.zeros_like(gx), np.random.default_rng(4)
    wx, wy = gx + 46 * np.sin(gy / 170 + 1) + 24 * np.sin(gx / 97 + gy / 71), gy + 52 * np.sin(gx / 210) + 26 * np.sin(gx / 88 - gy / 120 + 2)
    for w, k in ((230, 1.), (150, .55), (84, .34), (47, .17), (28, .08)):
        a = 1.45 + rng.uniform(-.6, .6)
        f = (wx * math.cos(a) + wy * math.sin(a)) / w + rng.uniform(0, 9)
        h += k * (1 - np.sqrt(np.sin(f * math.pi) ** 2 + .012)) * (.65 + .35 * np.sin((wx * math.sin(a) - wy * math.cos(a)) / w * 1.7 + rng.uniform(0, 6)))
    h = z + high * h
    grid(mat, [at(a, b, c) for a, b, c in zip(gx.ravel(), gy.ravel(), h.ravel())], nx, ny, skip=lambda i, j: -90 < gx[j, i] < 1690 and 20 < gy[j, i] < 880)


def lighthouse(m, x, y, z, g=.6):
    put = lambda h, r=0, a=0: at(x + r * g * math.cos(a), y + r * g * math.sin(a), z + h * g)
    turned = lambda mat, h, pts, n=32: B.lathe(mat, put(h), UP, [(max(.01, r * g), v * g) for r, v in pts], n)
    turned(m.rock[0], 0, [(120, -60), (100, 14), (72, 40), (42, 52), (.01, 52)], 11)
    for k in range(4):
        turned((m.white, m.red)[k % 2], 50, [(34 - 3.5 * k, 40 * k), (30.5 - 3.5 * k, 40 * k + 40)])
    turned(m.iron, 210, [(20, 0), (28, 3), (28, 6), (14, 6)])
    for k in range(16):
        a = 2 * math.pi * k / 16
        B.tube(m.iron, [put(216, 27, a), put(226, 27, a)], .5, 5)
    ring_of(m.iron, put(226), UP, 27 * g, .6, 32, 6)
    turned(m.beam, 216, [(12, 0), (12, 22)], 20)
    turned(m.red, 238, [(17, 0), (16, 3), (8, 15), (2, 19), (.01, 26)], 24)
    head = put(227)
    for way, far in (((-1., .12), 1200), ((1., .08), 900)):  # (out to sea: over the arena it was a tan haze)
        d = Vector((way[0], way[1], -.02)).normalized()
        for k in range(5):
            side = UP * (.012 + .012 * k) * far
            AIR.put(m.ray, [head + UP * 5 * U, head - UP * 5 * U, head + (d * far - side) * U, head + (d * far + side) * U], [(0, 1, 2, 3)])


def stormcoast():
    m, rng = SimpleNamespace(), np.random.default_rng(33)
    m.rock = [concrete('Harbour stone %d' % k, c, .3, .55, .48) for k, c in enumerate(((.175, .222, .232), (.210, .258, .268), (.140, .182, .194)))]
    m.lid = [concrete('Harbour top %d' % k, c, 1., .5, .46) for k, c in enumerate(((.290, .345, .352), (.330, .388, .392), (.255, .305, .315)))]
    m.weed = [Mat('Weed %d' % k, c, .34, 0., spec=.6).m for k, c in enumerate(((.070, .165, .085), (.125, .190, .060), (.140, .115, .050)))]
    m.shell = Mat('Barnacle', (.52, .52, .48), .8).m
    m.pile = timber('Pile', (.170, .135, .115), 'z', .5, .5)
    m.iron, m.rope = painted('Wet iron', (.105, .100, .100), .36, .7, .16, (.34, .17, .09)), cloth('Rope', (.46, .39, .28))
    m.red, m.white, m.brass = painted('Red paint', (.56, .085, .060), .34, .05, .10, (.42, .36, .32)), painted('White paint', (.70, .71, .70), .38, .02, .10, (.40, .33, .27)), painted('Horn', (.68, .47, .20), .30, .85, .08, (.24, .30, .26))
    m.lamp, m.beam, red, bolts = glow('Harbour lamp', (1., .84, .56), 12.), glow('Lighthouse lamp', (1., .96, .82), 60.), glow('Red', RED, 14.), bolt_lights()
    m.ray = film('Lighthouse beam', (1., .95, .80), .85, .055)
    m.spray, m.drops = water('Spray', .92, .34, .60, fine=5.), Mat('Drops', (.80, .88, .94), .2, 0., spec=.7).set('Emission Color', (*lin((.7, .82, .95)), 1)).set('Emission Strength', .22).m
    m.hang, m.mist = vapour('Hanging spray', (.80, .90, .96), .80, .72, (1.1, 1.1), .36, .66), vapour('Spray at a foot', (.80, .90, .96), .74, .80, (2.2, 2.2), .28, .62)
    m.run, m.jet, m.hole = water('Running water', .62, .50, .70, (-4, 46), 11.), water('Drain water', .80, .44, .66, None, 8.), Mat('Drain', (.01, .012, .015), .9).m

    for pts, hole in LOOPS:
        B.sweep(m.rock[2], pts, [(-4.6, -90), (-4.6, 64)])
        moulding(m.rock[2], pts, [(8, -3), (6.4, 1.6), (4., 4.4), (1.2, 7), (-4, 8)], 2.6, 9.)
        B.sweep(m.rock[1], pts, [(-4, 59.6), (2.8, 59.6), (4.8, 61.2), (4.8, 69.), (3.6, 70.4), (-1, 70.4)])
    B.fill(m.rock[1], LOOPS, -1, 70.4)
    lids(m.lid, 71.4, .5)
    for e in EDGES:  # big rough blocks
        x, y = e.world(0)
        for k in range(3):
            z0, z1 = 6 + 18 * k, 6 + 18 * (k + 1)
            n = max(1, round(e.len / 40))
            ends = [0] + [(i + (.5 if k % 2 else 0)) * e.len / n for i in range(1 - k % 2, n)] + [e.len]
            for a, b in zip(ends, ends[1:]):
                if b - a > 1:
                    B.on(m.rock[int(dice(a + x, k + y, 11) * 3)], e, a + .4, b - .4, -4.4, -.6 + 2.2 * dice(b + x, k + y, 12), z0 + .4, z1 - .4, 1.7)
    for e in SEAMS:  # weed and barnacles up to the high-water mark
        for k in range(int(e.len / 3.2)):
            s, long = 1.5 + 3.2 * k + rng.uniform(-1, 1), 7 + 15 * soft(e.world(3.2 * k)[0], e.world(3.2 * k)[1], 34, 6) + rng.uniform(-3, 4)
            w = 1.6 * rng.normal(0, 1)
            string(m.weed[int(rng.integers(3))], [e.at(s, 2.6, long), e.at(s + w * .4, 4.2, long * .66), e.at(s + w, 4.8 + rng.uniform(0, 2), long * .3), e.at(s + w * 1.3, 6.4 + rng.uniform(0, 2.4), .4)], [.4, 1.5, 1.7, .5], 5)
        for k in range(int(e.len / 7)):
            s, z = rng.uniform(2, e.len - 2), rng.uniform(8, 30)
            B.lathe(m.shell, e.at(s, 1., z), e.n.to_3d(), [(1.5, 0), (.9, 1.3), (.5, 1.2), (.4, .4)], 7)
        for s in joints(e):  # a fender pile, banded and roped
            p = e.at(s, 4.6, -6)
            B.lathe(m.pile, p, UP, [(5.6, 0), (5.3, 40), (5.1, 80), (4.2, 82.4), (.01, 82.8)], 18)
            for z in (24, 62):
                B.lathe(m.iron, p, UP, [(5.4, z), (6., z + .3), (6., z + 3), (5.3, z + 3.3)], 18)
            for k in range(4):
                ring_of(m.rope, p + UP * (44 + 1.7 * k) * U, UP, 5.7, .9, 16, 6)
    for e, mid, r, q in panels():
        n3, t3, put = e.n.to_3d(), e.t.to_3d(), on_face(e, mid, 34)
        if r < .24:  # a mooring ring, a line blown out from it
            B.on(m.iron, e, mid - 6, mid + 6, 0, 2.8, 36, 48, .8)
            ring_of(m.iron, put(0, .5, 4), (n3 + UP * .3), 8.6, 1.35, 26, 8)
            f = 1 if e.t.x >= 0 else -1
            string(m.rope, [put(0, -8, 5), put(2 * f, -13, 6.4), put(8 * f, -18, 8), put(15 * f, -21, 9), put(23 * f, -20, 11), put(29 * f, -23, 12)], [1.25] * 6, 8)
        elif r < .42:  # a drain pouring out
            B.lathe(m.rock[1], e.at(mid, 1, 37), n3, [(16, -1), (16, 2), (14.4, 3.4), (11, 3), (10.4, -2)], 28)
            B.lathe(m.hole, e.at(mid, 1, 37), n3, [(10.6, 1.2), (.01, 1.2)], 24)
            for k in range(9):
                u, w = 1.7 * (k - 4), rng.uniform(-1.4, 1.4)
                string(m.jet, [put(u, -5 + .06 * u * u, 0), put(u * .95, -4.8 + .06 * u * u, 6), put(u * .72, -10 - abs(w), 12), put(u * .62 + w * .6, -21, 16.5 + w), put(u * .9 + w * 1.6, -34, 19 + w)], [1.9, 1.9, 1.5, 1.3, .7], 7)
            foot_mist(m.mist, e, mid, 58, 40, rng, 20)
            foot_mist(m.mist, e, mid, 34, 30, rng, 21)
            for k in range(44):
                a, w = rng.uniform(0, 6.28), abs(rng.normal(0, 9))
                blob(m.drops, on_top(*e.world(mid + w * 1.5 * math.cos(a), max(4, 20 + w * math.sin(a))), 0), (0, 0, rng.uniform(0, 7)), (rng.uniform(.4, 1.1),) * 3, 0, 7, 4)
        elif r < .66:  # a ladder
            for f in (-7, 7):
                B.tube(m.iron, [e.at(mid + f, 5.4, 2), e.at(mid + f, 5.4, 66), e.at(mid + f, 2, 74)], 1.1, 8)
            for k in range(8):
                B.tube(m.iron, [e.at(mid - 7, 5.4, 8 + 7.6 * k), e.at(mid + 7, 5.4, 8 + 7.6 * k)], .8, 6)
        elif r < .80:  # a foghorn
            B.on(m.red, e, mid - 10, mid + 10, 0, 4, 28, 46, 1.2)
            way = (n3 + Vector((0, 0, -.25)) + t3 * .1).normalized()
            B.lathe(m.brass, e.at(mid, 3, 38), way, [(3, 0), (2.4, 3), (2.8, 6), (4.6, 10), (8.4, 13), (12, 14.4), (12.4, 15.2), (11.4, 15), (5, 11), (.01, 9)], 26)
    for e, s in LAMPS:  # a caged lamp under a hood
        B.on(m.iron, e, s - 4, s + 4, -1, 3, 38, 52, .8)
        B.tube(m.iron, [e.at(s, 2, 48), e.at(s, 7, 51), e.at(s, 10, 48)], 1.2, 8)
        p = e.at(s, 10, 48)
        B.lathe(m.red, p, UP, [(.01, 2.4), (3, 1.6), (8, -2.4), (8.2, -3.4), (3, -1)], 20)
        B.lathe(m.lamp, p, UP, [(3.2, -2), (3.8, -6), (3., -10), (.01, -11.4)], 14)
        for k in range(6):
            a = math.pi / 3 * k
            c = Vector((math.cos(a), math.sin(a), 0))
            B.tube(m.iron, [p + (c * 5 - UP * 2.4) * U, p + (c * 5.4 - UP * 8) * U, p + (c * 2 - UP * 12.6) * U], .4, 5)
        glow_on(e, s, 40, (1., .80, .50), 230, 14)
    for e in SEAMS:  # the last wave running off the tops
        s = rng.uniform(0, 40)
        while s < e.len - 14:
            l = min(e.len - 2 - s, rng.uniform(14, 46))
            fall(m.run, e, s + 1, s + l, rng)
            if e.faces_you:
                foot_mist(m.mist, e, s + l / 2, l * 1.7 + 14, 24, rng)
            s += l + rng.uniform(26, 96)

    # the rim: waves breaking over it
    for x, y, d, side in rim_posts(72):
        k = {'n': 1.5, 's': 1.05, 'side': 1.1}[side] * rng.uniform(.6, 1.2)
        if rng.random() < {'n': .7, 's': .62, 'side': .5}[side] and not (side == 'n' and abs(x - 1270) < 80):  # (the lighthouse)
            into = (0, -14) if side == 'n' else (0, 10) if side == 's' else (22 if x < 800 else -22, 0)
            burst(m, at(x + rng.uniform(-20, 20), y + (-14 if side == 'n' else 14 if side == 's' else 0), 60 if side != 's' else 66), k, rng, (into[0] + 16, into[1]))
    for x, y, d, side in rim_posts(144):
        B.lathe(m.iron, at(x, y, 72), UP, [(7, 0), (7, 1.4), (4, 2.6), (3.6, 9), (6.6, 12), (6., 14), (.01, 14.6)], 18)

    # the quay: big wet slabs, the rain standing on them
    quay = [concrete('Quay %d' % k, c, 1., .5, .42) for k, c in enumerate(((.112, .146, .160), (.134, .170, .184), (.094, .125, .140)))]
    flags(quay, Mat('Joint', (.028, .034, .042), .4).m, .9, (.42, .62, .84))

    # lobster pots in the crates' places
    net, slat = Mat('Net', (.10, .20, .21), .8).m, [timber('Slat %s' % w, (.34, .265, .195), w, .5, .55) for w in 'xy']
    float_ = [painted('Float %d' % k, c, .34, 0., .08, (.5, .5, .48)) for k, c in enumerate(((.68, .17, .07), (.72, .71, .66), (.10, .26, .44)))]
    for p in D['props']:
        x, y = p['pos']
        h, z = p['hw'] - 1.4, 34
        B.box(net, x - h + 2, y - h + 2, 1, x + h - 2, y + h - 2, z - 3, 1.)
        for k in range(6):
            a = -h + (2 * h - 3) * k / 5
            B.box(slat[0], x - h, y + a, z - 2.6, x + h, y + a + 3.4, z, .5)
        for k in range(4):
            for f in (-1, 1):
                B.box(slat[0], x - h, y + f * h, 2 + 8 * k, x + h, y + f * (h - 1.8), 6 + 8 * k, .4)
                B.box(slat[1], x + f * h, y - h, 2 + 8 * k, x + f * (h - 1.8), y + h, 6 + 8 * k, .4)
        for u in (-1, 1):
            for v in (-1, 1):
                B.box(slat[1], x + u * (h + .5), y + v * (h + .5), 0, x + u * (h - 3.4), y + v * (h - 3.4), z + .5, .5)
        for k in range(2):
            u, v = (dice(x, y + k, 51) - .5) * 22, (dice(x, y + k, 52) - .5) * 22
            blob(float_[int(dice(x, y + k, 53) * 3)], on_top(x, y, z), (u, v, 3), (4.6, 4.6, 4.2), 0, 16, 9, -.8)
        pts = [(math.cos(a) * (9 + 2 * math.sin(3 * a)), math.sin(a) * (8 + 2 * math.cos(2 * a))) for a in (.44 * k for k in range(26))]
        string(m.rope, [at(x + a + 3 * math.sin(k * .3), y + b, z + .9 + .05 * k) for k, (a, b) in enumerate(pts)], [.85] * 26, 6)
    turret_mounts(m.rock[2], m.iron, red)

    deep = Mat('Sea', (.018, .050, .072), .4, 0., spec=.45)
    sep = deep.n('ShaderNodeSeparateXYZ')
    deep.link(deep.coords(), sep.inputs[0])
    lace = noise(deep, .55, 7., .68, 1.4)
    crest = ramp(deep, sep.outputs[2], -20 * U, 34 * U, -.16, .34)
    k, k2 = deep.n('ShaderNodeMath', operation='ADD'), deep.n('ShaderNodeMath', operation='MULTIPLY')
    deep.link(lace, k.inputs[0])
    deep.link(crest, k.inputs[1])
    deep.link(ramp(deep, k.outputs[0], .62, 1.0, 0, 1), k2.inputs[0])
    deep.link(ramp(deep, noise(deep, 5.5, 5., .7, 1.8), .40, .62, .12, 1), k2.inputs[1])  # (torn into lace)
    foam = k2.outputs[0]
    deep.link(mix(deep, foam, mix(deep, ramp(deep, sep.outputs[2], -46 * U, 40 * U, 0, 1), (.018, .046, .072), (.075, .190, .215)), (.72, .80, .85)), 'Base Color')
    deep.link(ramp(deep, foam, 0, 1, .40, .8), 'Roughness')
    bump(deep, (noise(deep, 1.8, 6., .6), .5, .08))
    sea(deep.m)
    lighthouse(m, 1270, -62, -34)
    strike_tops(bolts, ((330, 160),), rng, r=2.2)
    for x in (260, 760):
        a = at(x, -420, 330)
        bolt(bolts, a, a + Vector((rng.uniform(-60, 60), 0, -390)) * U, rng, 2.4, 6, .13, 0)
    scud(vapour('Spray blown off the sea', (.62, .72, .82), .60, .50, (.14, .75)), int(13 * MANY), (74, 120))
    ground_mist(vapour('Foam at the walls', (.70, .80, .86), .62, .70, (.9, 1.3), .44, .56, True), 26, 1.2)
    rain(3800, much=.38, slant=.95, long=(30, 78))
    splashes(3000)
    air()
    world((.38, .53, .62), .85)
    key((.84, .95, .98), 3.6, 4.2)
    return .5


# --- cyclone: in the eye of the storm --------------------------------------------------------------------------------------------------------

def swirl(mat, put, r, turns=2.2, fat=1.6, flip=1, h=0., arms=2):
    """The wind's sign: arms winding in to the middle."""
    for a0 in (2 * math.pi * k / arms for k in range(arms)):
        pts, n = [], 34
        for k in range(n + 1):
            t = k / n
            a, q = a0 + flip * turns * 2 * math.pi / arms * t * 1.3, r * (1 - .90 * t ** .85)
            pts.append(put(q * math.cos(a), q * math.sin(a), h))
        string(mat, pts, [fat * (.25 + .75 * math.sin(math.pi * min(1, .12 + .95 * k / n))) for k in range(n + 1)], 7)


def ellipse(t, a, squash=.60):
    return 800 + a * math.cos(t), 450 + a * squash * math.sin(t)


def stone(mat, x, y, z, k, rng):
    """A lump broken off, tumbling."""
    R = Matrix.Rotation(rng.uniform(0, 6.28), 3, Vector(rng.normal(0, 1, 3)).normalized())
    size = [k * rng.uniform(.55, 1.2) for _ in range(3)]
    B.hexa(mat, lambda a, b, c: at(x, y, z) + R @ Vector((a, b, c)) * U, [-s for s in size], size, k * .34)


def cyclone():
    m, rng = SimpleNamespace(), np.random.default_rng(44)
    m.wall = concrete('Scoured stone', (.330, .335, .365), stain=.55, rough=.82)
    m.top = [concrete('Scoured top %d' % k, c, 0., .5, .84) for k, c in enumerate(((.350, .358, .392), (.385, .392, .425), (.315, .325, .360)))]
    m.foot = concrete('Bedrock', (.150, .158, .185), stain=.5, rough=.85)
    rune, red, bolts = glow('Wind sign', (.60, .82, 1.), 7.5), glow('Red', RED, 14.), bolt_lights()

    # walls the wind has cut into layers, nothing else on them
    cuts, z = [], -20.
    while z < 100:
        cuts.append((z, 3.4 * dice(z, 3, 61) ** 1.5 - 3.6 * (dice(z, 5, 62) < .30)))
        z += 1.6 + 5.4 * dice(z, 7, 63) ** 2
    zs, ds = zip(*cuts)
    for pts, hole in LOOPS:
        moulding(m.foot, pts, [(5.4, -90), (5.4, -1), (4.2, 2.4), (2.4, 4.4), (-4, 5.)], 2.4, 8.)
        B.sweep(m.foot, pts, [(-5, 0), (-5, 70)])
        moulding(m.top[2], pts, [(-4.6, 65.4), (2.6, 66.4), (3.8, 68.2), (3.4, 70.4), (.8, 71.8), (-3, 72.)], 2.2, 7.)
    for e in EDGES:
        n, k = max(2, round(e.len / 3)), 46
        u, v = np.meshgrid(np.linspace(0, e.len, n + 1), np.linspace(3, 67, k + 1))
        (x0, y0), (x1, y1) = e.world(0), e.world(e.len)
        x, y = x0 + (x1 - x0) * u / e.len, y0 + (y1 - y0) * u / e.len
        warp = 5 * np.sin(x / 61 + y / 47) + 3 * np.sin(x / 23 - y / 31 + 2) + 1.2 * np.sin(x / 9.1 + y / 8.3)
        d = np.interp(v + warp, zs, ds) + .7 * np.sin(x / 13 + y / 17 + v / 11)
        for col, end, way in ((0, 0, -1), (n, e.len, 1)):  # (the layers turn the corner: out round one that juts, in at one that doesn't)
            u[:, col] += d[:, col] * way * (-1 if solid(*e.world(end + 3 * way, 3)) else 1)
        grid(m.wall, [e.at(a, b, c) for a, b, c in zip(u.ravel(), d.ravel(), v.ravel())], n, k)
    B.fill(m.top[0], LOOPS, -3, 72.)
    lids(m.top, 72.2, .28, .7, .9)
    for e, s in LAMPS:  # the wind's sign, cut deep and lit
        put = lambda u, v, h, e=e, s=s: e.at(s + u, 3.2 + h, 37 + v)
        B.lathe(m.foot, e.at(s, 2.2, 37), e.n.to_3d(), [(15.5, -2), (15.5, .2), (14.4, 1.), (13.4, .4), (.01, .2)], 36)
        swirl(rune, put, 11.6, 1.7, 1.35)
        glow_on(e, s, 40, (.46, .72, 1.), 210, 12)

    # bits of the walls the wind has torn off and holds in the air: over the walls and outside, never over the floor
    for x, y, d, side in rim_posts(54):
        if side != 's' and rng.random() < .8:
            stone(m.wall if rng.random() < .6 else m.top[1], x + rng.uniform(-18, 18), y + rng.uniform(-24, 6), rng.uniform(86, 128), rng.uniform(4, 12), rng)
        elif side == 's' and rng.random() < .5:
            stone(m.wall, x + rng.uniform(-18, 18), y + rng.uniform(0, 22), rng.uniform(80, 90), rng.uniform(3, 6.5), rng)
    for i, j in WALLCELLS:
        if rng.random() < .10:
            x0, y0, x1, y1 = cell(i, j)
            for k in range(int(rng.integers(1, 4))):
                stone(m.top[1], rng.uniform(x0, x1), rng.uniform(y0, y1), rng.uniform(80, 104), rng.uniform(1.4, 4.4), rng)
    for k in range(70):
        t, a = rng.uniform(0, 6.28), rng.uniform(1120, 1500)
        x, y = ellipse(t, a, .66)
        if y < 960:
            stone(m.wall, x, y, rng.uniform(-20, 170), rng.uniform(8, 34), rng)

    # the floor: great plain slabs, scoured along the wind
    slabs = [concrete('Scoured slab %d' % k, c, .35, .45, .62) for k, c in enumerate(((.128, .136, .162), (.146, .154, .182), (.112, .120, .145)))]
    flags(slabs, Mat('Joint', (.030, .034, .044), .8).m, .6, (.60, .74, .90))
    scour = [stencil('Scour %d' % k, c, .75) for k, c in enumerate(((.205, .215, .245), (.080, .087, .108)))]
    for k in range(230):
        t, a, long, w = rng.uniform(0, 6.28), rng.uniform(150, 1000), rng.uniform(.10, .34), rng.uniform(.4, 1.5)
        n, vs = 16, []
        for i in range(n + 1):
            q = i / n
            x, y = ellipse(t + long * q, a * (1 - .05 * q))
            x2, y2 = ellipse(t + long * q, a * (1 - .05 * q) + w * 1.6 * math.sin(math.pi * q))
            vs += [at(x, y, .12), at(x2, y2, .12)]
        B.put(scour[k % 2], vs, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(n)])

    # blocks of the same stone, held off the floor by the wind, in the crates' places
    gust = film('Gust', (.66, .80, 1.), .8, .30)
    for p in D['props']:
        x, y = p['pos']
        h, z0, z = p['hw'] - 1.4, 5.5, 35
        pts, _ = around(x, y, h)
        moulding(m.wall, pts, [(-3.4, z0 - 1.6), (-.8, z0), (.3, z0 + 5), (-1.2, z0 + 9), (.4, z0 + 13), (-.4, z0 + 19), (.6, z - 4), (0, z - 1.4), (-2.6, z - .2)], 1.2, 7.)
        B.box(m.top[int(dice(x, y, 81) * 3)], x - h + 2.2, y - h + 2.2, z - 3, x + h - 2.2, y + h - 2.2, z, .8)
        swirl(m.foot, on_top(x, y, z), 13, 1.7, 1.2, 1, .1)
        for k in range(3):
            a0, r = 6.28 * dice(x, y + k, 82), h * (1.0 + .10 * k)
            arc_ = [(a0 + 2.6 * i / 14, r) for i in range(15)]
            vs = [at(x + q * math.cos(a), y + q * math.sin(a), 2.2 + 1.1 * k + v * math.sin(math.pi * i / 14)) for i, (a, q) in enumerate(arc_) for v in (0, 1.7)]
            AIR.put(gust, vs, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(14)])
    turret_mounts(m.foot, m.wall, red)

    # the storm turning all round
    na, nr = 340, 78
    a, t = np.meshgrid(np.linspace(0, 2 * math.pi, na + 1), np.linspace(0, 1, nr + 1))
    r = 1. + 1.9 * t ** 1.25
    edge = (np.abs(np.cos(a) / 945) ** 6 + np.abs(np.sin(a) / 482) ** 6) ** (-1 / 6)
    edge = edge * (1 - np.minimum(1, t * 1.6)) + np.minimum(1, t * 1.6) * (np.abs(np.cos(a) / 1060) ** 2 + np.abs(np.sin(a) / 700) ** 2) ** -.5
    x, y = 800 + edge * r * np.cos(a), 450 + edge * r * np.sin(a)
    wind = a - 1.5 * np.log(r)  # (bands trail behind the turn)
    k = 6.283185 / 14
    h = heap((np.mod(wind, 2 * math.pi)) / k * 100, r * 420, ((230, 62), (110, 34), (52, 15)), 9) + 26 * np.sin(wind * 5 + 4 * r)
    seam = np.minimum(1, np.minimum(np.mod(wind, 2 * math.pi), 2 * math.pi - np.mod(wind, 2 * math.pi)) / .12)
    z = -112 + 370 * t ** 1.1 + h * (.35 + .65 * seam)
    grid(cloud('Cyclone', (.040, .050, .085), (.270, .305, .400), (.42, .58, 1.), 1.3, .10, .57, .72), [at(p, q, s) for p, q, s in zip(x.ravel(), y.ravel(), z.ravel())], na, nr)
    B.box(Mat('Under', (.055, .070, .120), 1.).m, -3000, -2400, -260, 4600, 3300, -250)
    for t0, a0 in ((4.1, 1350), (4.9, 1300), (5.6, 1420)):
        x, y = ellipse(t0, a0, .70)
        b = at(x, y, -30)
        bolt(bolts, b + Vector((rng.uniform(-90, 90), 0, 330)) * U, b, rng, 2.6, 6, .13, 0)
    def round_(t0, a0, long, w, z0, z1, thin=.07):
        def path(q):
            a = a0 * (1 - thin * q)
            return [at(*ellipse(t0 + long * q, a + f * w), z0 + (z1 - z0) * q + (12 if f > 0 else 0)) for f in (-1, 1)]
        return path
    wall_ = [vapour('Storm wall, dark', (.095, .122, .205), .80, .78, (4.5, 1.8), .20, .54, bent=True), vapour('Storm wall, pale', (.50, .58, .76), .60, .88, (5., 2.6), .38, .62, bent=True),
             vapour('Wind', (.70, .81, .98), .72, .85, (3.2, 3.4), .40, .64, bent=True)]
    for k in range(63):  # the storm's inner wall, turning over the arena's edge: thin at the eye, thick further out
        q, far = dice(k, 1, 91), (k % 9) / 8
        band(wall_[1 if k % 9 in (0, 3) else 0], round_(2.39996 * k, 640 + 440 * far + 50 * dice(k, 2, 91), 1. + .9 * q, 40 + 90 * far * (.6 + .6 * dice(k, 3, 91)), 92 + 60 * q, 82 + 60 * dice(k, 4, 91), .10))
    for k in range(40):  # and the wind in the eye
        q = dice(k, 1, 92)
        band(wall_[2], round_(6.283 * k / 40 + q, 440 + 420 * dice(k, 2, 92), .6 + .9 * q, 4 + 13 * dice(k, 3, 92) ** 2, 80 + 40 * q, 80 + 50 * dice(k, 4, 92), .16))
    for k in range(110):
        (x, y), far = ellipse(rng.uniform(0, 6.28), rng.uniform(610, 1050)), rng.random()
        stone(m.wall if k % 3 else m.top[1], x, y, 84 + 60 * far, rng.uniform(1.5, 4.5) if k % 5 else rng.uniform(5, 10), rng)
    strike_tops(bolts, ((330, 170), (1180, 160)), rng, r=2.3)
    away = lambda x, y: ((x - 800) / 540) ** 2 + ((y - 450) / 320) ** 2 > 1.
    scud(vapour('Edge of the storm', (.20, .24, .35), .60, .80, (.13, .60)), int(20 * MANY), (80, 150), keep=away, tilt=10)
    ground_mist(vapour('Dust along the walls', (.56, .62, .74), .50, .50, (.28, 1.1), .40, .68, True), 32)
    rain(5200, much=.42, slant=1.1, long=(34, 90), keep=away)
    splashes(1500)
    air()
    world((.34, .43, .70), .70)
    sun((1., .945, .84), 5.0, (.42, .62, -1.), 2.2)
    sun((.52, .68, 1.), 2.8, (.42, -.55, -.90), 5.)
    return .5

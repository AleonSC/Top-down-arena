"""The arena mockup's looks for the Hive Queen: comb (a wild nest of wax), apiary (a beekeeper's yard at dusk) and royal (her hall, black and gold).
All of them pieces a rule can lay: panels 72 along a wall, tops 36 a side, hexagons that repeat every 72 on the floor. No honey lies on a floor:
in the game a honey puddle slows you."""
from stage import *
from types import SimpleNamespace
from looks import SEAMS, cell, key, long_runs

SIX = [(math.cos(math.radians(30 + 60 * k)), math.sin(math.radians(30 + 60 * k))) for k in range(6)]  # (a corner up)


# --- hexagons, blobs, honey -------------------------------------------------------------------------------------------------------------

def soft(x, y, size, seed=0):
    """A smooth 0-1 over the arena, blotches about `size` across."""
    x, y = x / size + 400, y / size + 400
    i, j = int(x), int(y)
    u, v = x - i, y - j
    u, v = u * u * (3 - 2 * u), v * v * (3 - 2 * v)
    d = lambda a, b: dice(i + a, j + b, 91 + seed)
    return (d(0, 0) * (1 - u) + d(1, 0) * u) * (1 - v) + (d(0, 1) * (1 - u) + d(1, 1) * u) * v


def shake(p, q, amount, seed=0):
    """A comb's corner a little out of true, the same for every cell that shares it."""
    a, b = round(p * 2), round(q * 2)
    return p + (dice(a, b, 31 + seed) - .5) * amount, q + (dice(a, b, 32 + seed) - .5) * amount


def hexa(put, rim, rings, floor_=None, mid=0., wide=1.):
    """One cell: `rim` its six corners (u, v), `rings` [(how far out, height, material of the strip going in)], and the bottom's material.
    `put(u, v, h)` is a place; u, v, h right-handed."""
    cu, cv = sum(p[0] for p in rim) / 6, sum(p[1] for p in rim) / 6
    ring = lambda f, h: [put(cu + (u - cu) * f, cv + (v - cv) * f, h) for u, v in rim]
    for (f0, h0, m), (f1, h1, _) in zip(rings, rings[1:]):
        B.put(m, ring(f0, h0) + ring(f1, h1), [(k, (k + 1) % 6, 6 + (k + 1) % 6, 6 + k) for k in range(6)])
    if floor_:
        f, h, _ = rings[-1]
        B.put(floor_, ring(f, h) + [put(cu, cv, h + mid)], [(k, (k + 1) % 6, 6) for k in range(6)])


def blob(mat, put, mid, size, turn=0., n=14, m=8, low=-.5):
    """An egg in the frame `put`, turned in its plane (degrees); from `low` (-1 the bottom, 0 the middle) up."""
    c, s = math.cos(math.radians(turn)), math.sin(math.radians(turn))
    vs = []
    for j in range(m + 1):
        a = math.asin(low) + (math.pi / 2 - math.asin(low)) * j / m
        for i in range(n):
            b = 2 * math.pi * i / n
            u, v = size[0] * math.cos(a) * math.cos(b), size[1] * math.cos(a) * math.sin(b)
            vs.append(put(mid[0] + u * c - v * s, mid[1] + u * s + v * c, mid[2] + size[2] * math.sin(a)))
    B.put(mat, vs, [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(m) for i in range(n)])


def on_face(e, s=0., z=0.):
    return lambda u, v, h: e.at(s + u, h, z + v)


def on_top(x, y, z):
    return lambda u, v, h: at(x + u, y - v, z + h)


def string(mat, pts, radii, n=10):
    """A tube whose thickness changes along it."""
    pts, rings, up = [Vector(p) for p in pts], [], None
    for k, p in enumerate(pts):
        d = (pts[min(k + 1, len(pts) - 1)] - pts[max(k - 1, 0)]).normalized()
        up = d.orthogonal().normalized() if up is None else (up - d * up.dot(d)).normalized()
        side = d.cross(up)
        rings += [p + radii[k] * U * (math.cos(a) * up + math.sin(a) * side) for a in (2 * math.pi * i / n for i in range(n))]
    m = len(pts)
    B.put(mat, rings, [(k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i) for k in range(m - 1) for i in range(n)]
          + [tuple(range(n))[::-1], tuple(range((m - 1) * n, m * n))])


def drip(mat, e, s, long, fat, lip, top):
    """Honey run over a wall's edge and down its face, a drop at its end."""
    path = [(-9, top + .1), (-3, top + .5), (lip * .7, top - .4), (lip + .4, top - 3), (lip + .5, top - 8)]
    end = top - 8 - long
    path += [(max(1.1, lip + .5 - 2.6 * q), top - 8 - long * q) for q in (.25, .5, .75, .9, 1.)] + [(1.4, end - fat * 1.1)]
    wide = [fat * .5, fat * 1.05, fat * 1.1, fat, fat * .86, fat * .72, fat * .62, fat * .62, fat * .86, fat * .95, fat * .30]
    string(mat, [e.at(s + .5 * math.sin(q * 1.3 + s), d, z) for q, (d, z) in enumerate(path)], wide)


def spill(mat, x, y, r, z, seed=0):
    """A shallow pool on a wall's top, its edge uneven."""
    n, vs = 26, []
    for f, h in ((1., 0.), (.93, .55), (.75, .8)):
        for k in range(n):
            a = 2 * math.pi * k / n
            q = r * f * (1 + .22 * math.sin(2 * a + seed) + .13 * math.sin(3 * a + 2.3 * seed) + .07 * math.sin(5 * a + seed * 4.1))
            vs.append(at(x + q * math.cos(a), y - q * math.sin(a), z + h))
    B.put(mat, vs, [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in (0, 1) for i in range(n)] + [tuple(range(2 * n, 3 * n))])


def moulding(mat, pts, profile, lump=0., step=9.):
    """A moulding round an outline as Build.sweep's, but uneven: its thickness swells by `lump` along the way."""
    ring, m = [], len(pts)
    for k in range(m):
        a, b, z = pts[k], pts[(k + 1) % m], pts[k - 1]
        t, back = (b - a).normalized(), (a - z).normalized()
        n0, n1 = Vector((back.y, -back.x)), Vector((t.y, -t.x))
        ring.append((a, n0 + n1))
        cuts = max(1, round((b - a).length / step)) if lump else 1
        ring += [(a + (b - a) * q / cuts, n1) for q in range(1, cuts)]
    rows = []
    for d, z in profile:
        rows.append([])
        for p, n in ring:
            k = (soft(p.x, p.y, 23, 5) - .5) * lump
            q = p + n * (d + (k if d > -1 else 0))
            rows[-1].append(Vector(((q.x - MID[0]) * U, (q.y + MID[1]) * U, (z + (k * .5 if z < 71 else 0)) * U)))
    n = len(ring)
    B.put(mat, [v for r in rows for v in r], [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(len(rows) - 1) for i in range(n)])


def around(x, y, h):
    """A crate's four sides."""
    pts = outline([(x - h, y - h, x + h, y + h)])[0][0]
    return pts, [Edge(pts[k - 1], pts[k]) for k in range(4)]


def hex_floor(draw):
    """The floor's hexagons, 36 across and a row every 36, so two rows by two fill a slab 72 a side: draw(x, y, corners)."""
    for j in range(26):
        for i in range(51):
            x, y = -100 + 36 * i + 18 * (j % 2), 36 * j
            draw(x, y, [(18 * (c > 0) - 18 * (c < 0) if abs(c) > .1 else 0, 24 * (1 if s > .9 else -1 if s < -.9 else .5 * (1 if s > 0 else -1))) for c, s in SIX])


def lamp_places(every=216):
    for e in SEAMS:
        if e.len < 100:
            continue
        n = max(1, round(e.len / every))
        for k in range(n):
            yield e, round((k + .5) * e.len / n / 36) * 36


LAMPS = list(lamp_places())


def lamped(e, s, l):
    """A lamp hangs in the middle of this panel (so nothing worth seeing goes behind it)."""
    return any(q is e and s + 6 < t < s + l - 6 for q, t in LAMPS)


def outer(p, along):
    return along and (p.y < 10 or p.y > 890) or not along and (p.x < -90 or p.x > 1690)


def tops():
    """The long stretches of wall top: (from, to, direction, across, is the arena's rim)."""
    for run, along in long_runs(6):
        a, b = cell(*run[0]), cell(*run[-1])
        p, q = Vector(((a[0] + a[2]) / 2, (a[1] + a[3]) / 2)), Vector(((b[0] + b[2]) / 2, (b[1] + b[3]) / 2))
        d = (q - p).normalized()
        yield p, q, d, Vector((-d.y, d.x)), outer(p, along)


# --- materials --------------------------------------------------------------------------------------------------------------------------

def wax(name, color, rough=.42, stain=.6, shine=.0, lumps=.5):
    """Beeswax: cloudy, darker where the bees have walked, a little light in it."""
    m = Mat(name, color, rough, 0., spec=.45)
    big, mid, fine = noise(m, .7, 4., .6, .6), noise(m, 3.4, 5., .62), noise(m, 22., 3.)
    dark, light = (color[0] * (1 - .42 * stain), color[1] * (1 - .56 * stain), color[2] * (1 - .62 * stain)), tuple(min(1, v * 1.2) for v in color)
    c = mix(m, ramp(m, big, .32, .68, 0, 1), dark, light)
    c = mix(m, ramp(m, mid, .55, .75, 0, .55 * stain), c, dark)
    m.link(c, 'Base Color')
    if shine:
        m.link(c, 'Emission Color')
        m.set('Emission Strength', shine)
    m.link(ramp(m, mid, .3, .7, rough - .12, rough + .14), 'Roughness')
    bump(m, (big, .5 * lumps, .08), (mid, .4 * lumps, .025), (fine, .08, .004))
    return m.m


def honey(name, light, thin=(.80, .47, .008), thick=(.44, .185, .003), shine=(1., .74, .02)):
    """Honey: wet, amber where thin, brown where it turns away from you; `light` how much it glows, a yellower amber."""
    m = Mat(name, thin, .07, 0., coat=1.)
    f = m.n('ShaderNodeLayerWeight')
    f.inputs[0].default_value = .45
    m.link(mix(m, f.outputs['Facing'], thin, thick), 'Base Color')
    m.set('Emission Color', (*lin(shine), 1)).set('Emission Strength', light)
    return m.m


def paint_on_wood(name, color, wear=.35):
    """A hive box: brushed paint gone chalky, flaked to grey wood along the grain."""
    m = Mat(name, color, .74, 0., spec=.3)
    p = m.n('ShaderNodeMapping')
    p.inputs['Scale'].default_value = (1.1, 1.1, 9.)
    m.link(m.coords(), p.inputs[0])
    g = m.n('ShaderNodeTexNoise', Scale=2.4, Detail=8., Roughness=.72, Distortion=.6)
    m.link(p.outputs[0], g.inputs['Vector'])
    big = noise(m, .8, 4.)
    c = mix(m, ramp(m, big, .3, .7, 0, 1), tuple(v * .74 for v in color), tuple(min(1, v * 1.08) for v in color))
    flake = ramp(m, g.outputs[0], .70 - .22 * wear, .72 - .18 * wear, 0, 1)
    m.link(mix(m, flake, c, (.30, .235, .17)), 'Base Color')
    bump(m, (g.outputs[0], .25, .012), (flake, -.3, .006))
    return m.m


def tinned(name, color):
    """Galvanised tin, evenly dull, rust starting in a few places."""
    m = Mat(name, color, .5, .4)
    big, fine = noise(m, .5, 3.), noise(m, 7., 7., .75)
    c = mix(m, ramp(m, big, .3, .7, 0, 1), tuple(v * .88 for v in color), tuple(v * 1.06 for v in color))
    m.link(mix(m, ramp(m, fine, .66, .74, 0, .7), c, (.33, .22, .14)), 'Base Color')
    m.link(ramp(m, fine, .3, .7, .38, .62), 'Roughness')
    return m.m


def marble(name, color, vein, rough=.16):
    m = Mat(name, color, rough, 0., spec=.6)
    f = noise(m, .22, 7., .58, 1.4)
    v = m.n('ShaderNodeMath', operation='PINGPONG')
    m.link(f, v.inputs[0])
    v.inputs[1].default_value = .5
    k = ramp(m, v.outputs[0], .478, .5, 0, .5)
    big = noise(m, .35, 3.)
    c = mix(m, ramp(m, big, .3, .7, 0, 1), tuple(x * .82 for x in color), tuple(min(1, x * 1.16) for x in color))
    m.link(mix(m, k, c, vein), 'Base Color')
    m.link(ramp(m, noise(m, 5., 5.), .3, .7, rough * .7, rough * 1.7), 'Roughness')
    return m.m


# --- comb: a wild nest, every wall of it built by the bees --------------------------------------------------------------------------------

def comb_face(e, m, z0, z1, wide=12., full=None, seed=0, deep=4.4):
    """A wall face of cells: open, brimming with honey, capped with wax or holding a grub, in patches as bees keep them."""
    n = max(1, round(e.len / wide))
    w = e.len / n
    R = w / math.sqrt(3)
    j = 0
    while True:
        zc = z0 + j * 1.5 * R
        if zc > z1:
            break
        for i in range(n + j % 2):
            sc = (i + .5 * (1 - j % 2)) * w
            rim = [shake(sc + R * c, zc + R * s, .9 * w / 12, seed) for c, s in SIX]
            rim = [(min(max(u, 0), e.len), v) for u, v in rim]
            put = on_face(e)
            x, y = e.world(sc)
            store, r = soft(x + y * .4, zc * 1.3, 62, 1 + seed), dice(sc * 3, zc * 3, 17 + seed)
            if j % 2 and i in (0, n):  # half a cell, at the wall's end: solid
                hexa(put, rim, [(1, 0, m.wax), (.7, .2, m.wax)], m.wax)
            elif full if full is not None else store > .57 + .1 * r:
                hexa(put, rim, [(1, 0, m.wax), (.9, -.15, m.wax), (.80, -1.1, m.wax), (.79, -1.6, m.honey)], m.honey, .9)
            elif store < .40 - .1 * r:
                hexa(put, rim, [(1, 0, m.wax), (.93, -.35, m.wax), (.86, -.1, m.cap), (.6, .75, m.cap)], m.cap, .25)
            else:
                hexa(put, rim, [(1, 0, m.wax), (.9, -.15, m.wax), (.80, -1.1, m.wax), (.76, -2.6, m.deep), (.72, -deep, m.deep)], m.deep)
                if r > .90:
                    blob(m.grub, put, (sc, zc - R * .1, -3.4), (R * .5, R * .34, 1.8), 40, 10, 5)
        j += 1


def comb():
    m = SimpleNamespace(wax=wax('Wax', (.62, .375, .115), .40, .55, .05),
                        cap=wax('Capped cell', (.66, .43, .17), .46, .35, .02),
                        deep=Mat('Deep cell', (.105, .050, .014), .6).m,
                        honey=honey('Honey cell', .30),
                        grub=Mat('Grub', (.86, .80, .66), .35).m)
    crust = wax('Nest crust', (.40, .245, .095), .50, .75, 0., 1.2)
    lip = wax('Wall lip', (.52, .325, .115), .44, .6, .0, 1.2)
    glue = wax('Propolis', (.115, .062, .034), .38, .6, 0., 1.)
    run, lamp, red = honey('Honey', .05, (.72, .43, .007), (.40, .17, .003)), glow('Honey lamp', (1., .66, .20), 16.), glow('Red', RED, 14.)

    for i, (pts, hole) in enumerate(LOOPS):
        B.sweep(m.deep, pts, [(-4.6, -10), (-4.6, 66)])
        moulding(glue, pts, [(3.4, -10), (3.4, 1), (2.9, 4), (1.4, 6.6), (-.6, 7.6), (-4.6, 7.8)], 1.6)
        moulding(lip, pts, [(-4.6, 59.6), (-.4, 59.8), (1.7, 61.2), (2.9, 64.2), (2.9, 67.6), (1.9, 70.4), (-.6, 71.8), (-4.8, 72.2), (-6.5, 72.2)], 2.2)
    B.fill(crust, LOOPS, -6.5, 72.2)
    for e in EDGES:
        comb_face(e, m, 6, 64)
        if e.len >= 30:  # the corners' own thickening
            for s in (0, e.len):
                p = e.at(s, 0, 0) - (e.n + (e.t if s else -e.t)).to_3d() * 2.2 * U
                string(lip, [p + Vector((0, 0, z * U)) for z in range(3, 66, 4)], [3. + 1.5 * dice(z, p.x * 9, 61) + 1.4 * abs(z - 34) / 34 for z in range(3, 66, 4)], 12)
    # queen cells and honey, hanging from the lip
    for e in SEAMS:
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r = dice(x, y, 3)
            if e.faces_you and l > 60 and r < .24:
                for q in range(1 + int(dice(x, y, 4) * 3)):
                    u, long = s + l * (.30 + .2 * q), 1 + .35 * dice(x + q, y, 5)
                    p = e.at(u, 4.6, 63)
                    B.lathe(lip, p, (0, 0, -1), [(3.2, 0), (4.4, 3 * long), (6.2, 9 * long), (6.4, 14 * long), (5.1, 20 * long), (4.1, 25 * long), (3.4, 27 * long), (2.6, 26.6 * long), (2.2, 24 * long)], 16)
                    for a in range(5):  # its dimples, as raised rings
                        B.lathe(m.wax, p + Vector((0, 0, -(5 + a * 4.4) * long * U)), (0, 0, -1), [(5.2 + 1.2 * math.sin(.55 + a * .62), 0), (5.9 + 1.2 * math.sin(.65 + a * .62), .9), (5.2 + 1.2 * math.sin(.75 + a * .62), 1.8)], 16)
            elif r > .50:
                for q in range(1 + int(dice(x, y, 6) * 4)):
                    drip(run, e, s + 8 + (l - 16) * dice(x, y + q, 7), 4 + 30 * dice(x + q, y, 8) ** 1.6, 1.5 + 1.5 * dice(x, y - q, 9), 2.6, 72.2)
    for e, s in LAMPS:  # a lit drop of honey in a wax cup
        p = e.at(s, 7.5, 61)
        B.lathe(lip, p, (0, 0, -1), [(1.2, -5), (3.4, -3), (5.6, 0), (6., 2.4), (5., 3)], 16)
        B.lathe(lamp, p, (0, 0, -1), [(4.9, 2), (5.4, 5), (5.1, 8.4), (3.7, 12), (1.8, 15), (.5, 17.4), (.01, 18.2)], 16)
        q = e.at(s, 13, 50)
        spot(q, q + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (1., .70, .32), 170, 150, .18, 1.)

    # the tops: honey pooled where it runs over, and burr comb the bees put wherever there's room
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        x, y, r = (x0 + x1) / 2, (y0 + y1) / 2, dice(x0, y0, 21)
        if r < .26:
            for v in range(-2, 3):
                for u in range(-2, 3):
                    cx, cy = (u + .5 * (v % 2)) * 9, v * 7.8
                    if math.hypot(cx, cy) > 15.5 + 3 * dice(u, v, i):
                        continue
                    rim = [shake(cx + 5.2 * c, cy + 5.2 * s, .7, i * 7 + j) for c, s in SIX]
                    h = 3.4 - .010 * (cx * cx + cy * cy)
                    if dice(u + i, v + j, 23) < .62:
                        hexa(on_top(x, y, 72), rim, [(1.12, 0, lip), (1, h, m.wax), (.84, h - .1, m.wax), (.78, h - 1., m.honey)], m.honey, .4)
                    else:
                        hexa(on_top(x, y, 72), rim, [(1.12, 0, lip), (1, h, m.wax), (.84, h - .1, m.wax), (.76, .4, m.deep)], m.deep)
        elif r > .80:
            spill(run, x, y, 9 + 5 * dice(x0, y0, 22), 72.2, r * 40)
    bark, leaves = wood('Bark', (.215, .150, .105)), [Mat('Leaf %d' % k, c, .55).m for k, c in enumerate(((.12, .22, .07), (.17, .28, .08), (.085, .165, .065)))]
    rng = np.random.default_rng(9)
    for p, q, d, n, rim in tops():  # the branch the nest hangs from, along the rim
        if not rim:
            continue
        long = (q - p).length + 24
        for turn, fat in ((0., 7.4), (2.4, 4.6)):
            path, wide = [], []
            for k in range(int(long / 14) + 1):
                c = p + d * (k * 14 - 12) + n * (5.5 * math.sin(k * .52 + turn) + rng.uniform(-1, 1))
                path.append(at(c.x, c.y, 76 + 4 * math.cos(k * .52 + turn) + (2 if turn else 0)))
                wide.append(fat * (.86 + .34 * rng.random()) * (.8 + .3 * math.sin(k * .21)))
            string(bark, path, wide, 12)
            for k in range(2, len(path) - 2, 3):  # twigs, and their leaves
                way = Vector((d.x * rng.uniform(.3, 1) + n.x * rng.uniform(-.9, .9), -(d.y * rng.uniform(.3, 1) + n.y * rng.uniform(-.9, .9)), rng.uniform(.25, .8))).normalized()
                size = rng.uniform(16, 30) * U
                mid, tip = path[k] + way * size * .55 + Vector((0, 0, .05)), path[k] + way * size
                string(bark, [path[k], mid, tip], [wide[k] * .34, 1.1, .5], 6)
                for w in range(5):
                    root = mid.lerp(tip, w / 4)
                    out = (way + Vector((rng.normal(0, .8), rng.normal(0, .8), rng.normal(.1, .4)))).normalized()
                    side, leaf = out.cross(Vector((0, 0, 1))).normalized() * rng.uniform(2.2, 3.4) * U, rng.uniform(7, 11) * U
                    B.put(leaves[int(rng.integers(3))], [root, root + out * leaf * .45 + side, root + out * leaf - Vector((0, 0, .05)), root + out * leaf * .45 - side, root + out * leaf * .5 - Vector((0, 0, .03))],
                          [(0, 4, 1), (1, 4, 2), (2, 4, 3), (3, 4, 0)])

    # the floor: old dark comb, trodden flat
    tones = [wax('Old comb %d' % k, c, .50, .5, 0., .7) for k, c in enumerate(((.155, .098, .066), (.190, .120, .078), (.125, .080, .056), (.215, .138, .088)))]
    seam = wax('Old comb rim', (.255, .165, .095), .5, .4, 0., .5)
    B.box(seam, -120, -20, -4, 1720, 920, -.55)

    def tile(x, y, rim):
        r = dice(x, y)
        t = tones[0 if r < .42 else 1 if r < .68 else 2 if r < .90 else 3]
        hexa(on_top(x, y, 0), rim, [(.955, -.8, t), (.90, -.05, t), (.55, .0, t)], t)
    hex_floor(tile)

    # blocks of comb in the crates' places
    for p in D['props']:
        x, y = p['pos']
        h = p['hw'] - 1.2
        pts, sides = around(x, y, h)
        B.box(m.deep, x - h + 4.4, y - h + 4.4, 0, x + h - 4.4, y + h - 4.4, 30)
        for k, e in enumerate(sides):
            comb_face(e, m, 5, 31, 10.4, seed=int(x + y))
            B.lathe(lip, e.at(0, -1.8, 0), (0, 0, 1), [(4., 0), (3.3, 6), (3.1, 20), (3.6, 31), (2.4, 34.6), (.01, 35.2)], 12)
        moulding(glue, pts, [(1.6, 0), (1.5, 2), (.4, 4), (-2, 4.6)], .8, 6)
        moulding(lip, pts, [(-3, 28.4), (.4, 28.8), (1.4, 31), (.9, 33.8), (-1.4, 35), (-4, 35)], 1.2, 6)
        for v in range(-2, 3):
            for u in range(-2, 3):
                cx, cy = (u + .5 * (v % 2)) * 8.6 - (2 if v % 2 else 0), v * 7.5
                if max(abs(cx), abs(cy)) > h - 3.4:
                    continue
                rim = [shake(cx + 5. * c, cy + 5. * s, .6, int(x)) for c, s in SIX]
                hexa(on_top(x, y, 33.6), rim, [(1.05, -1, lip), (1, 1.6, m.wax), (.84, 1.5, m.wax), (.78, .5, m.honey if dice(u + x, v + y, 24) < .8 else m.deep)],
                     m.honey if dice(u + x, v + y, 24) < .8 else m.deep, .3)
        B.box(lip, x - h + 3, y - h + 3, 30, x + h - 3, y + h - 3, 33.8)
        e = sides[max(range(4), key=lambda k: sides[k].faces_you)]
        for q in range(2 + int(dice(x, y, 5) * 2)):
            drip(run, e, 6 + (2 * h - 12) * dice(x, y + q, 6), 3 + 11 * dice(x + q, y, 7), 1.3 + .9 * dice(x, y, q), 1.2, 35)
    turret_mounts(glue, lip, red)
    beyond((.026, .017, .012), (1., .6, .2), bright=.0)
    world((.40, .42, .60), .55)
    key((1., .86, .70), 3.2, 2.2)
    return .45


# --- apiary: a beekeeper's yard at dusk, the walls stacked hives --------------------------------------------------------------------------

def apiary():
    glass = SimpleNamespace(wax=wax('Comb', (.70, .42, .12), .4, .4, .25),
                            cap=wax('Capped comb', (.80, .58, .28), .45, .3, .25),
                            deep=Mat('Comb deep', (.20, .09, .02), .6).m,
                            honey=honey('Comb honey', .8),
                            grub=Mat('Comb grub', (.86, .80, .66), .35).m)
    paints = [paint_on_wood('Hive white', (.62, .61, .56)), paint_on_wood('Hive mint', (.33, .50, .43)), paint_on_wood('Hive blue', (.27, .42, .53)),
              paint_on_wood('Hive cream', (.60, .53, .40)), paint_on_wood('Hive rust', (.50, .235, .16))]
    pine, board, grey = wood('Bare pine', (.52, .36, .21)), wood('Board', (.40, .29, .18)), wood('Old board', (.30, .265, .22))
    tin, tin2 = tinned('Tin lid', (.46, .475, .475)), painted('Tin edge', (.52, .55, .57), .36, .8, .10, (.4, .27, .18))
    joint, brass = Mat('Joint', (.045, .040, .034), .9).m, painted('Brass', (.50, .35, .12), .34, .9, .08, (.3, .2, .1))
    stone = concrete('Brick', (.42, .20, .135), stain=.5)
    ink, white = stencil('Hive number', (.10, .095, .085), .4), stencil('Yard white', (.62, .62, .55), .7)
    slot, lamp, red = glow('Entrance light', (1., .58, .16), 5.), glow('Lantern', (1., .70, .32), 42.), glow('Red', RED, 14.)

    for pts, hole in LOOPS:
        B.sweep(joint, pts, [(-1.4, -10), (-1.4, 66)])
        B.sweep(grey, pts, [(1.4, -10), (1.4, 4.4), (.8, 5), (-1.4, 5)])
        B.sweep(tin2, pts, [(-1.4, 65.4), (2.2, 65.4), (2.4, 65.9), (2.4, 71.2), (1.8, 72), (.9, 72)])
        B.sweep(tin, pts, [(.9, 72), (.2, 71.4), (-3, 71.4)])
    B.fill(tin, LOOPS, -3, 71.4)
    for e in SEAMS:
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, wide = dice(x, y, 3), l > 60
            hue = int(dice(x, y, 4) * 4.99)
            top = hue if dice(x, y, 5) < .55 else int(dice(x, y, 6) * 4.99)
            window = wide and e.faces_you and .26 < r < .46 and not lamped(e, s, l)
            for k, (z0, z1, c) in enumerate(((5.4, 35.2, hue), (35.9, 65.2, top))):
                if k == 1 and window:  # a pane let into the box, the comb behind it
                    for a in ((s + .5, s + 10, z0, z1), (s + l - 10, s + l - .5, z0, z1), (s + 10, s + l - 10, z0, z0 + 4), (s + 10, s + l - 10, z1 - 4.4, z1)):
                        B.on(paints[c], e, a[0], a[1], -1.4, 0, a[2], a[3], .4)
                    for a in ((s + 9, s + 11.4, z0 + 3, z1 - 3.4), (s + l - 11.4, s + l - 9, z0 + 3, z1 - 3.4), (s + 9, s + l - 9, z0 + 3, z0 + 5.2), (s + 9, s + l - 9, z1 - 5.6, z1 - 3.4)):
                        B.on(pine, e, a[0], a[1], 0, 1.1, a[2], a[3], .3)
                    part = Edge(e.a + e.t * (s + 11.4) - e.n * 1.2, e.a + e.t * (s + l - 11.4) - e.n * 1.2)
                    comb_face(part, glass, z0 + 7, z1 - 6, 8.2, seed=int(x), deep=2.6)
                    p = e.at(s + l / 2, 10, z0 + 10)
                    spot(p, p + e.n.to_3d() + Vector((0, 0, -1.2)), (1., .60, .20), 60, 150, .3, 1.)
                else:
                    B.on(paints[c], e, s + .5, s + l - .5, -1.4, 0, z0, z1, .5)
                    if wide:  # the handhold: a cleat over its shadow
                        mid = s + l / 2
                        B.on(joint, e, mid - 11, mid + 11, 0, .12, z0 + 17.4, z0 + 19.6)
                        B.on(paints[c], e, mid - 12, mid + 12, 0, 1.7, z0 + 19.4, z0 + 23, .5)
                for q in range(5):  # finger joints
                    for u in (s + .5, s + l - 3.7):
                        B.on(pine, e, u, u + 3.2, -.2, .1, z0 + .3 + q * 5.9, z0 + 3.2 + q * 5.9, .2)
            if wide and e.faces_you and r < .26:  # the way in: a lit slot over a landing board
                mid = s + l / 2
                B.on(joint, e, mid - 17, mid + 17, 0, .5, 7, 14, .3)
                B.on(slot, e, mid - 15, mid + 15, .4, .7, 8.4, 12)
                B.on(board, e, mid - 20, mid + 20, 0, 8, 4.6, 6.2, .5)
                for u in (mid - 16, mid + 14):
                    B.on(board, e, u, u + 2, 0, 6, 0, 4.6, .3)
                p = e.at(mid, 9, 12)
                spot(p, p + e.n.to_3d() + Vector((0, 0, -1.)), (1., .55, .16), 40, 150, .3, 1.)
            if wide and e.faces_you and not window and r > .62:
                text(('HIVE ' if r > .8 else 'No ') + '%d' % (1 + int(dice(x, y, 7) * 60)), 9, ink, e.frame(s + l / 2, .16, 45))
    for e, s in LAMPS:  # a storm lantern on a hook
        B.on(brass, e, s - .9, s + .9, 0, 7.4, 60.4, 62, .3)
        p = e.at(s, 6.6, 45)
        B.lathe(brass, p, (0, 0, 1), [(.01, -1), (4.2, -1), (4.4, 0), (4.1, 2), (2.8, 2.6)], 16)
        B.lathe(lamp, p, (0, 0, 1), [(2.6, 2.6), (3.6, 4.6), (3.7, 7.2), (2.6, 10.4)], 16)
        B.lathe(brass, p, (0, 0, 1), [(2.6, 10.2), (3.6, 10.8), (2.2, 13), (1.2, 14.4), (.01, 14.4)], 16)
        for a in range(4):
            c = Vector((math.cos(a * math.pi / 2 + .78), math.sin(a * math.pi / 2 + .78), 0)) * 4.3 * U
            B.tube(brass, [p + c + Vector((0, 0, .5 * U)), p + c + Vector((0, 0, 11 * U))], .32, 6)
        q = e.at(s, 14, 50)
        spot(q, q + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (1., .64, .30), 175, 150, .18, 1.)

    # the lids: seams, bricks to hold them down, and here and there a box open to its frames
    have = set(WALLCELLS)
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        x, y, r = (x0 + x1) / 2, (y0 + y1) / 2, dice(x0, y0, 21)
        if i % 2 == 0 and (i - 1, j) in have:
            B.box(tin2, x0 - .8, y0, 71, x0 + .8, y1, 72.3, .3)
        if j % 2 == 0 and (i, j - 1) in have and (i - 1, j) not in have and (i + 1, j) not in have:
            B.box(tin2, x0, y0 - .8, 71, x1, y0 + .8, 72.3, .3)
        if r < .20:
            B.box(pine, x0 + 4, y0 + 4, 70, x1 - 4, y1 - 4, 73.4, .6)
            B.box(glass.honey, x0 + 6.4, y0 + 6.4, 72, x1 - 6.4, y1 - 6.4, 73.7)
            for q in range(6):
                B.box(board if q % 3 else pine, x0 + 6 + q * 4.2, y0 + 5.4, 73, x0 + 8.9 + q * 4.2, y1 - 5.4, 74.8, .4)
        elif r > .90:
            B.box(stone, x - 9, y - 4.6, 71.4, x + 9, y + 4.6, 77, .9)
    rng = np.random.default_rng(4)
    leaf = [Mat('Stem %d' % k, c, .8).m for k, c in enumerate(((.17, .29, .09), (.23, .36, .11), (.12, .22, .08)))]
    bloom = [Mat('Lavender %d' % k, c, .7).m for k, c in enumerate(((.50, .36, .82), (.62, .47, .92), (.40, .28, .72)))]
    for p, q, d, n, rim in tops():
        if not rim:
            continue
        a, b = p - d * 12, q + d * 12  # a trough of lavender along the rim
        lo, hi = (min(a.x, b.x) - abs(n.x) * 9, min(a.y, b.y) - abs(n.y) * 9), (max(a.x, b.x) + abs(n.x) * 9, max(a.y, b.y) + abs(n.y) * 9)
        B.box(board, *lo, 71, *hi, 78, .8)
        B.box(joint, lo[0] + 2, lo[1] + 2, 77, hi[0] - 2, hi[1] - 2, 78.3)
        for k in range(int((b - a).length / 1.5)):
            c = a + d * (k * 1.5 + rng.uniform(-1, 1)) + n * rng.uniform(-6.5, 6.5)
            high, lean = rng.uniform(9, 17), Vector((rng.normal(0, 2.6), rng.normal(0, 2.6)))
            top = c + lean
            foot, tip = at(c.x, c.y, 77), at(top.x, top.y, 77 + high)
            string(leaf[k % 3], [foot, tip], [.45, .3], 4)
            string(bloom[int(rng.integers(3))], [tip, tip + (tip - foot).normalized() * 2.5 * U, tip + (tip - foot).normalized() * 6.5 * U], [.6, 1.25, .25], 6)

    # the yard: flagstones, moss between them, clover along the walls
    flags = [concrete('Flagstone %d' % k, c, .15, .4, .82) for k, c in enumerate(((.245, .262, .240), (.290, .300, .270), (.212, .230, .218)))]
    moss = concrete('Moss', (.135, .215, .070), stain=.5, rough=.95)
    B.box(moss, -120, -20, -4, 1720, 920, -.6)
    for x, y in TILES + [(782, y) for y in range(18, 882, 72)]:
        r, w = dice(x, y), 36 if x == 782 else 72
        cut = (.5 if r < .25 else .36 if r < .5 else .66 if r < .75 else 1.) if w == 72 else 1.
        parts = [(0, 0, 1, 1)] if cut == 1. else [(0, 0, cut, 1), (cut, 0, 1, 1)] if dice(x, y, 2) < .5 else [(0, 0, 1, cut), (0, cut, 1, 1)]
        for k, (a, b, c, d2) in enumerate(parts):
            B.box(flags[int(dice(x + k, y, 3) * 3)], x + a * w + 2., y + b * 72 + 2., -4, x + c * w - 2., y + d2 * 72 - 2., 0, 1.6)
    clover = Mat('Clover', (.70, .68, .62), .8).m
    for e in EDGES:
        for k in range(int(e.len / .8)):
            s, out = rng.uniform(0, e.len), 2 + abs(rng.normal(0, 4.))
            x, y = e.world(s, out)
            if soft(x, y, 40, 8) < .42 or not (0 < y < 900 and -100 < x < 1700):
                continue
            foot, high = e.at(s, out, 0), rng.uniform(3, 8.)
            tip = foot + Vector((rng.normal(0, 1.6), rng.normal(0, 1.6), high)) * U
            string(leaf[k % 3], [foot, tip], [.8, .1], 4)
            if rng.random() < .09:
                B.lathe(clover if rng.random() < .7 else bloom[1], tip, (0, 0, 1), [(.01, -.8), (1.5, 0), (1.2, 1.2), (.01, 1.8)], 7)
    for s, x, y, z in (('APIARY', 390, 432, 34), ('MIND THE BEES', 1170, 432, 24)):
        text(s, z, white, floor(x, y))

    # crates of honey jars
    jar, lid, label = honey('Jar', .22), painted('Jar lid', (.62, .50, .26), .32, .85, .06), Mat('Label', (.72, .69, .60), .8).m
    for p in D['props']:
        x, y = p['pos']
        h, z = p['hw'] - .4, 30
        B.box(joint, x - h + 2, y - h + 2, .3, x + h - 2, y + h - 2, 9)
        pts, sides = around(x, y, h)
        for e in sides:
            for q in range(3):
                B.on(pine if dice(x + q, y, 8) < .6 else board, e, .4, 2 * h - .4, -1.6, 0, 1 + q * 9.7, 9.4 + q * 9.7, .5)
            for s in (0, 2 * h - 5):
                B.on(board, e, s, s + 5, 0, .8, 0, z, .4)
            if e.faces_you:
                text('HONEY', 7, ink, e.frame(h, .14, 15.5))
        for u in (-12.4, 0, 12.4):
            for v in (-12.4, 0, 12.4):
                c = at(x + u, y + v, 6)
                B.lathe(jar, c, (0, 0, 1), [(5.4, 0), (5.7, 2), (5.7, 20), (4.6, 22.6), (4.2, 23.4)], 16)
                B.lathe(lid, c, (0, 0, 1), [(4.9, 22.8), (4.9, 26.4), (4.4, 27), (.01, 27.1)], 16)
    turret_mounts(tin, tin2, red)
    beyond((.030, .040, .026), (1., .7, .4), bright=.0)
    world((.36, .46, .70), .75)
    key((1., .82, .64), 3.6, 2.4)
    return .50


# --- royal: the Queen's hall, black and gold ----------------------------------------------------------------------------------------------

def bee(mat, put, z, k=1.):
    """Her bee on a wall, head up; about 26 high at k = 1. (Never on a floor: it reads as an enemy.)"""
    for a, s in ((38, -1), (-38, 1)):
        blob(mat, put, (s * 8.6 * k, 4.2 * k, z), (8.6 * k, 3.7 * k, .9), -a * 1. if s < 0 else -a, 16, 4, 0.)
        blob(mat, put, (s * 6.6 * k, -2.2 * k, z), (5.6 * k, 2.7 * k, .8), 28 * -s, 14, 4, 0.)
    blob(mat, put, (0, 9.2 * k, z), (2.7 * k, 2.3 * k, 1.6), 0, 14, 5, 0.)
    blob(mat, put, (0, 3.6 * k, z), (3.7 * k, 3.6 * k, 2.2), 0, 14, 5, 0.)
    for q, (v, w) in enumerate(((-2.2, 3.8), (-5.4, 3.6), (-8.4, 2.9), (-11., 1.8))):
        blob(mat, put, (0, v * k, z), (w * k, 1.35 * k, 1.8), 0, 14, 5, 0.)
    for s in (-1, 1):
        blob(mat, put, (s * 1.9 * k, 12.6 * k, z), (.5 * k, 2.1 * k, .7), -24 * s, 8, 4, 0.)


def royal():
    lacquer = painted('Black lacquer', (.040, .030, .036), .20, .1, 0.)
    tile1, tile2 = painted('Lacquer tile', (.095, .050, .066), .20, .1, 0.), painted('Lacquer tile, warmer', (.150, .062, .070), .20, .1, 0.)
    stone = marble('Black marble', (.085, .068, .082), (.40, .29, .13), .26)
    gold, old = painted('Gold', (.86, .58, .20), .30, .62, 0.), painted('Old gold', (.62, .40, .13), .34, .7, .05, (.30, .19, .08))
    pane, lamp, vein, red = honey('Amber pane', .40), glow('Amber lamp', (1., .56, .16), 26.), honey('Honey pipe', .22), glow('Red', RED, 14.)

    for pts, hole in LOOPS:
        B.sweep(old, pts, [(-2.2, -10), (-2.2, 64)])
        B.sweep(stone, pts, [(1.8, -10), (1.8, 5.6), (1.2, 6.6), (.2, 7.2), (-2.2, 7.2)])
        B.sweep(gold, pts, [(.5, 7.2), (.9, 7.6), (.9, 8.4), (.5, 8.8), (-2.2, 8.8)])
        B.sweep(gold, pts, [(-2.2, 59.8), (.5, 59.8), (1., 60.4), (1., 61.6), (.4, 62.2)])
        B.sweep(stone, pts, [(.4, 62.2), (1.6, 64.4), (2.8, 65.4), (2.8, 70.2)])
        B.sweep(gold, pts, [(2.8, 70.2), (3., 70.4), (3., 71.4), (2.4, 72.), (1.2, 72.)])
        B.sweep(stone, pts, [(1.2, 72.), (1., 71.7), (-4.2, 71.7)])
        B.sweep(gold, pts, [(-4.2, 71.7), (-4.3, 72.), (-5.5, 72.), (-5.6, 71.7)])
    B.fill(stone, LOOPS, -5.6, 71.7)
    for e in SEAMS:
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, wide = dice(x, y, 3), l > 60
            crest = wide and e.faces_you and r < .24 and not lamped(e, s, l)
            n = round(l / 24)
            w = l / n
            R, put = w / math.sqrt(3), on_face(e)
            for j in range(4):  # lacquered hexagons in gold, now and then an amber one lit from behind
                zc = 34. + (j - 1.5) * 1.5 * R
                for i in range(n + j % 2):
                    sc = s + (i + .5 * (1 - j % 2)) * w
                    rim = [(min(max(sc + R * c, s), s + l), min(max(zc + R * q, 8.6), 59.9)) for c, q in SIX]
                    half = j % 2 and i in (0, n)
                    if crest and abs(sc - s - l / 2) < 22 and 0 < j < 3:
                        continue
                    a, b = e.world(sc)
                    lit = not half and 0 < j < 3 and dice(a, b, 41 + j) < .13
                    t = pane if lit else tile2 if dice(a, b, 51 + j) < .3 else tile1
                    hexa(put, rim, [(1, .1, gold), (.915, .1, gold), (.905, -.9, t), (.78, 0. if not lit else -.5, t)], t, .15 if not lit else .5)
            if crest:  # her bee in a gold hexagon
                rim = [(s + l / 2 + 25.4 * c, 34.2 + 25.4 * q) for c, q in SIX]
                hexa(put, rim, [(1, -1.6, gold), (1, .8, gold), (.93, .8, gold), (.92, -.6, lacquer)], lacquer)
                bee(gold, on_face(e, s + l / 2, 34), -.4, 1.2)
    # gilt pilasters with an amber lamp, where the cellblock has its caged ones
    for e, s in LAMPS:
        B.on(lacquer, e, s - 6.4, s + 6.4, -1, 2.2, 6, 62, .5, gold)
        for u in (-3.6, 0, 3.6):
            B.on(gold, e, s + u - .8, s + u + .8, 2., 2.9, 10, 40, .4)
        B.on(gold, e, s - 7.4, s + 7.4, -1, 3., 57.6, 61.6, .7)
        B.on(gold, e, s - 7.4, s + 7.4, -1, 3., 5.6, 9.2, .7)
        p = e.at(s, 6.2, 42)
        B.lathe(gold, p, (0, 0, 1), [(.01, -3.4), (1.2, -3), (3.6, -.8), (4.4, .6), (3.6, 1.)], 6)
        B.lathe(lamp, p, (0, 0, 1), [(3.7, 1.), (4.6, 4), (4.3, 8), (2.6, 11.4)], 6)
        B.lathe(gold, p, (0, 0, 1), [(2.7, 11.2), (3.3, 11.8), (1.4, 13.6), (.4, 16), (.01, 16)], 6)
        q = e.at(s, 14, 50)
        spot(q, q + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (1., .62, .26), 185, 150, .18, 1.)

    # the tops: stings along the rim, honey in glass down the long runs
    for p, q, d, n, rim in tops():
        long = (q - p).length
        if rim:
            for k in range(int(long / 18) + 1):
                c = p + d * k * 18
                high = 17 if k % 4 == 0 else 10.5
                B.lathe(gold if k % 4 == 0 else old, at(c.x, c.y, 71.5), (0, 0, 1), [(3.2, 0), (3.2, 1), (1.5, 1.8), (2.5, 4.4), (2.1, high * .5), (.9, high * .8), (.01, high)], 10)
            B.tube(gold, [at(*(p + d * 0), 75), at(*q, 75)], .55, 6)
        elif dice(p.x, p.y, 2) < .7:
            u, v = p + d * 22, q - d * 22
            B.tube(vein, [at(u.x, u.y, 75.4), at(v.x, v.y, 75.4)], 2.9, 14)
            for k in range(int((v - u).length / 72) + 2):
                c = u + d * min(k * 72, (v - u).length)
                B.lathe(gold, at(c.x - d.x * 3, c.y - d.y * 3, 75.4), Vector((d.x, -d.y, 0)), [(.01, 0), (4., 0), (4.4, .6), (4.4, 5.4), (4., 6), (.01, 6)], 16)
                B.box(gold, c.x - 3, c.y - 3, 71.6, c.x + 3, c.y + 3, 74, .5)

    # the floor: aubergine marble, gold run in the joints
    floors = [marble('Floor marble %d' % k, c, v, .20) for k, (c, v) in enumerate((((.125, .074, .108), (.22, .15, .16)), ((.155, .092, .128), (.26, .18, .18)), ((.098, .060, .090), (.20, .13, .15))))]
    line = painted('Floor gold', (.40, .26, .11), .42, .6, .12, (.16, .11, .08))
    B.box(line, -120, -20, -4, 1720, 920, -.28)

    def tile(x, y, rim):
        r = dice(x, y)
        t = floors[0 if r < .5 else 1 if r < .74 else 2]
        hexa(on_top(x, y, 0), rim, [(.957, -.4, t), (.94, 0, t)], t)
    hex_floor(tile)

    # her coffers, amber lids
    for p in D['props']:
        x, y = p['pos']
        h, z = p['hw'] - .6, 34
        B.box(lacquer, x - h + 1.4, y - h + 1.4, .5, x + h - 1.4, y + h - 1.4, z - 2, .8)
        pts, sides = around(x, y, h)
        for e in sides:
            for z0, z1 in ((0, 3.4), (z - 4.4, z)):
                B.on(gold, e, 0, 2 * h, -2.4, 0, z0, z1, .6)
            for s in (0, 2 * h - 3.4):
                B.on(gold, e, s, s + 3.4, -2.4, 0, 0, z, .6)
            rim = [(h + 9.4 * c, 16.6 + 9.4 * q) for c, q in SIX]
            hexa(on_face(e), rim, [(1, -1.6, gold), (1, 0, gold), (.86, 0, gold), (.84, -1, pane)], pane, .6)
        B.box(gold, x - h + 2, y - h + 2, z - 3, x + h - 2, y + h - 2, z - .9)
        for v in range(-1, 2):
            for u in range(-1, 2):
                cx, cy = (u + .5 * (v % 2)) * 12.4 - (3.1 if v % 2 else 0), v * 10.8
                if abs(cx) > h - 6:
                    continue
                rim = [(cx + 7. * c, cy + 7. * s) for c, s in SIX]
                hexa(on_top(x, y, z), rim, [(.95, -1, gold), (.93, .5, gold), (.80, .5, gold), (.78, 0, pane)], pane, .5)
    turret_mounts(lacquer, gold, red)
    beyond((.022, .017, .026), (1., .7, .3), bright=.0)
    world((.56, .44, .62), .8)
    key((1., .90, .86), 4.4, 2.8)
    return .5

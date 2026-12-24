"""What the Hive Queen's looks are made of: hexagon cells, blobs, strings and pools of honey, lumpy mouldings, beeswax and honey. Used by the
mockup's looks (hive_looks.py) and by her kit in the game (../ArenaKit/comb.py)."""
import math
from kit import Mat, lin
from materials import bump, mix, noise, ramp
from mathutils import Vector
from solids import B, Edge, MID, U, W, dice, outline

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
    return lambda u, v, h: W(x + u, y - v, z + h)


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
            vs.append(W(x + q * math.cos(a), y - q * math.sin(a), z + h))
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


# --- materials ------------------------------------------------------------------------------------------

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


# --- a wall of comb -------------------------------------------------------------------------------------

def comb_cell(put, rim, m, kind, mid, R, deep=4.4):
    """One cell: 'open', brimming with 'honey', 'cap' (sealed with wax), 'grub' (one lies in it) or 'solid' wax."""
    if kind == 'solid':
        hexa(put, rim, [(1, 0, m.wax), (.7, .2, m.wax)], m.wax)
    elif kind == 'honey':
        hexa(put, rim, [(1, 0, m.wax), (.9, -.15, m.wax), (.80, -1.1, m.wax), (.79, -1.6, m.honey)], m.honey, .9)
    elif kind == 'cap':
        hexa(put, rim, [(1, 0, m.wax), (.93, -.35, m.wax), (.86, -.1, m.cap), (.6, .75, m.cap)], m.cap, .25)
    else:
        hexa(put, rim, [(1, 0, m.wax), (.9, -.15, m.wax), (.80, -1.1, m.wax), (.76, -2.6, m.deep), (.72, -deep, m.deep)], m.deep)
        if kind == 'grub':
            blob(m.grub, put, (mid[0], mid[1] - R * .1, -3.4), (R * .5, R * .34, 1.8), 40, 10, 5)


def comb_face(e, m, z0, z1, wide=12., only=None, seed=0, deep=4.4):
    """A wall face of cells: open, brimming with honey, capped with wax or holding a grub, in patches as bees keep them (or `only` one kind)."""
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
            if j % 2 and i in (0, n):  # half a cell, at the wall's end
                kind = 'solid'
            elif only or store > .57 + .1 * r:
                kind = only or 'honey'
            else:
                kind = 'cap' if store < .40 - .1 * r else 'grub' if r > .90 else 'open'
            comb_cell(put, rim, m, kind, (sc, zc), R, deep)
        j += 1

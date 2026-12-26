"""The Knight: full plate over mail, a great helm with a crest and a plume, a cape with a device on it. Tank: heavy shoulders, bone horns, a fur
collar; Healer: gold crown and wings, a white tabard; DPS: a pointed visor, swept shoulders, throwing knives on a strap."""
from hero_kit import *

PLATE = hx(0x8290a8, 0.9); PALE = hx(0xbcc8db, 1.0); SHADE = hx(0x5c6980, 0.85); MAIL = hx(0x4a5566, 0.7); MAILDK = hx(0x333b49, 0.6); DARK = hx(0x2a303b, 0.4)
GILT = Mat(0.95, 0.76, 0.34, 0.9); GILTDK = Mat(0.66, 0.46, 0.17, 0.8); HORN = Mat(0.90, 0.85, 0.74, 0.35); HORNDK = Mat(0.55, 0.45, 0.33, 0.3)
CAPES = (hx(0x2c4f99), hx(0xf1efe6), hx(0xa8222e)); CAPEIN = (hx(0x17294f), hx(0xb9ab7c), hx(0x4f0f18)); CREST = (hx(0x6f9bff), hx(0xfffbe8), hx(0xff4d5b)); CRESTDK = (hx(0x3a5cc0), hx(0xe0cf98), hx(0xb01c30))


def mail(prof, n=34):
    """Rings of mail: small faces, one light, one dark."""
    q = loft(prof, MAIL, n, False, False); k = sides(n)
    for i in range(len(q.f)): q.m[i] = MAIL if (i // k + i % k) % 2 else MAILDK
    return q


def lames(rows, m, edge, n=30, p=2.3, a0=None):
    """Plates that overlap downward: rows of (z of its top, its foot, half depth and width at the top, at the foot)."""
    q = Part()
    for i, (z1, z0, rx1, ry1, rx0, ry0) in enumerate(rows):
        k = lambda z, x, y: oval(0, 0, z, x, y, sides(n, 14), p); w = skin([k(z0, rx0 - 0.8, ry0 - 0.8), k(z0 - 0.1, rx0 + 0.1, ry0 + 0.1), k(z0 + 0.45, rx0 + 0.25, ry0 + 0.25), k(z0 + 0.8, rx0, ry0), k(z1, rx1, ry1)], m, False, False)
        c = sides(n, 14)
        for j in range(c, 2 * c): w.m[j] = edge
        q.add(w)
    return q


def body():
    q = Part(); mid = [(9.6, 0, 7.4, 8.8), (10.6, 0, 7.2, 8.7), (11.6, 0, 7.0, 8.5), (12.6, 0, 6.8, 8.3), (13.6, 0, 6.6, 8.1), (15.5, 0, 6.4, 7.9)]
    w = mail(mid, 40); k = sides(40); w.v[:k, 2] -= np.where(np.arange(k) % 2 == 0, 0.7, 0.0); q.add(w)
    # the breastplate: a keel down its middle, waisted, a rolled edge at the neck and arms
    prof = [(18.2, 0, 6.3, 7.5, 2.2), (20.0, 0.3, 6.7, 7.8, 2.2), (22.6, 0.9, 7.6, 8.9, 2.2), (26.0, 1.3, 8.2, 9.9, 2.3), (29.0, 1.0, 7.9, 10.0, 2.4), (31.4, 0.3, 6.6, 9.4, 2.4), (33.0, 0.1, 5.4, 7.6, 2.2), (34.2, 0.1, 4.5, 5.4, 2.0)]
    def keel(x, y, z):
        a = math.atan2(y, x); g = 0.75 * math.exp(-(a / 0.14) ** 2) * ss(18, 23, z) * (1 - ss(28.5, 33, z)) - 0.5 * math.exp(-((abs(a) - pi) / 0.12) ** 2) - 0.35 * math.exp(-((abs(a) - 1.62) / 0.05) ** 2); return x + g * math.cos(a), y + g * math.sin(a), z
    b = loft(prof, PLATE, 44, False, False).warp(keel); q.add(b); T = On(b)
    for s in (-1, 1):  # flutes fanning up from the waist, buckles where front and back meet
        for a0, a1, z in ((0.30, 0.42, 28.6), (0.52, 0.80, 28.8)):
            if fine(): q.add(T.line([(s * a0, 20.4), (s * (a0 + a1) / 2, 24.0), (s * a1, z)], 0.2, on(PALE, 0.8), 0.05, 9, 4))
        for z in (22.4, 27.0): q.add(T.lay([[(s * a, zz) for a in np.linspace(1.42, 1.82, 5)] for zz in (z - 0.6, z + 0.6)], 0.25, 0.4, on(LEATHER, 0.9)), T.put(buckle(0.55, 0.75, GILT, bias=1.6), s * 1.56, z, 0.4))
        q.add(T.line([(s * 0.42, 33.6), (s * 0.95, 31.9), (s * 1.36, 29.2), (s * 1.52, 26.5)], 0.34, on(PALE, 0.8), 0.1, 11, 5))
        q.add(T.studs([(s * 0.62, 31.6), (s * 1.02, 30.2), (s * 1.24, 27.6)], 0.4, SHADE, 1.2, h=0.7))
    # the faulds over the hips, the belt
    q.add(lames([(19.4, 17.0, 6.5, 7.7, 7.1, 8.5), (17.2, 14.9, 6.9, 8.3, 7.6, 9.2), (15.1, 12.6, 7.4, 9.0, 8.2, 10.0)], PLATE, PALE, 32))
    if fine():
        for z, r, y in ((15.6, 7.45, 9.0), (13.4, 7.98, 9.65)):
            for a in ang(10) + 0.3: c, s = math.cos(a), math.sin(a); q.add(stud((r * math.copysign(abs(c) ** (2 / 2.3), c), y * math.copysign(abs(s) ** (2 / 2.3), s), z), (c, s, 0.15), 0.34, SHADE, 1.0, h=0.6))
    belt = On(loft([(17.6, 0, 6.9, 8.1, 2.2), (20.6, 0, 6.9, 8.1, 2.2)], PLATE, 30)); q.add(belt.round(18.3, 20.2, 0.35, on(LEATHER, 1.0), 26, 2, thick=0.7))
    q.add(Part().add(box((0, 0, 0), (0.45, 1.9, 1.5), on(GILT, 2.0), 0.35), box((0.4, 0, 0), (0.3, 1.2, 0.85), on(GILTDK, 2.3), 0.2), stud((0.7, 0, 0), (1, 0, 0), 0.5, PALE, 2.6)).move(7.4, 0, 19.2))
    q.add(belt.put(pouch(1.5, 0.95, 1.5, LEATHER), 1.45, 18.0, 0.4), belt.put(pouch(1.3, 0.8, 1.3, LEATHERDK), -1.45, 18.2, 0.4))
    # tassets over the thighs: ridged plates on two straps
    for s in (-1, 1):
        t = plate([(-2.9, 2.6), (-3.1, -1.4), (-1.5, -4.2), (0, -4.9), (1.5, -4.2), (3.1, -1.4), (2.9, 2.6)], 0.8, PLATE, 0.3).warp(lambda x, y, z: (x - 0.16 * y * y + (0.5 if abs(y) < 0.4 else 0), y, z)); t.add(box((0.25, 0, -1.0), (0.35, 0.28, 3.0), on(PALE, 0.6)))
        for y in (-1.7, 1.7): t.add(box((0.0, y, 2.9), (0.4, 0.5, 1.2), on(LEATHER, 0.8)), stud((0.15, y, 1.9), (1, 0, 0), 0.4, GILT, 1.4))
        q.add(t.turn('y', -0.24).turn('z', s * 0.42).move(7.2, s * 5.4, 12.4))
    return q, T


def gorget(m):
    q = Part(); k = lambda z, x, y, c=0.1: oval(c, 0, z, x, y, sides(26, 12))
    for z0, z1, x0, x1, y0, y1 in ((32.4, 34.6, 6.2, 4.9, 7.8, 5.9), (34.2, 37.0, 5.2, 4.9, 6.1, 5.5)): q.add(skin([k(z0, x0 - 0.8, y0 - 0.8), k(z0, x0, y0), k(z0 + 0.5, x0 + 0.1, y0 + 0.1), k(z1 - 0.3, x1, y1), k(z1, x1 + 0.3, y1 + 0.3), k(z1 + 0.2, x1 - 0.2, y1 - 0.2), k(z1 - 0.4, x1 - 0.9, y1 - 0.9)], m, False, False))
    return q


def gear(r, base):
    """What a role wears over the plate, and what of it is in the role's colour."""
    T = On(base, WD[r]); q, c = Part(), Part(); q.add(gorget(PLATE).scale(1, 0.5 + 0.5 * WD[r], 1))
    B = On(loft([(17.6, 0, 7.4, 8.5 * WD[r], 2.2), (21.0, 0, 7.2, 8.3 * WD[r], 2.2)], PLATE, 30))
    if r == 0:  # a second plate over the belly, a round boss with a tower on it, chains to the shoulders
        q.add(T.lay([[(a, z) for a in np.linspace(-0.95, 0.95, R(13, 7))] for z in (20.6, 22.0, 23.6, 24.6)], lambda u, v: 0.55 + 0.5 * math.sin(pi * v), 0.7, on(SHADE, 0.9)))
        c.add(T.line([(-0.95, 24.7), (-0.5, 25.6), (0, 26.6), (0.5, 25.6), (0.95, 24.7)], 0.42, on(TRIM, 1.6), 0.55, 13, 5))
        s = Part().add(plate([(0, -2.6), (1.7, -1.3), (2.0, 1.2), (1.7, 2.1), (-1.7, 2.1), (-2.0, 1.2), (-1.7, -1.3)], 0.7, on(TRIM, 2.0), 0.25).move(0.7)); q.add(T.put(plate([(0, -3.2), (2.2, -1.5), (2.5, 1.4), (2.1, 2.7), (-2.1, 2.7), (-2.5, 1.4), (-2.2, -1.5)], 0.6, on(GILT, 1.8), 0.25).move(0.4), 0, 28.6, 0.35))
        c.add(T.put(s, 0, 28.6, 0.35)); q.add(T.put(Part().add(box((1.0, 0, -0.3), (0.3, 0.75, 1.2), on(PALE, 2.6)), *[box((1.0, y, 1.1), (0.3, 0.26, 0.4), on(PALE, 2.6)) for y in (-0.72, 0, 0.72)]), 0, 28.6, 0.35))
        for s in (-1, 1):
            for k in range(R(5)): u = k / 4; p, o = T.at(s * (0.30 + 0.55 * u), 28.6 + 3.2 * u - 1.6 * math.sin(pi * u) * 0.6, 0.45); q.add(tube([p + np.array([0, 0.55 * math.cos(a), 0.42 * math.sin(a)]) for a in ang(sides(7, 5))], 0.17, on(GILT, 1.6), 4, closed=True, up=(1, 0, 0)))
        ring = []  # a wolf's fur round the neck, over the cape
        for a in np.linspace(0.75, tau - 0.75, R(26, 12)): ring.append(((-0.6 + 6.4 * math.cos(a), 8.4 * math.sin(a), 34.6 - 0.9 * abs(math.sin(a))), (math.cos(a), math.sin(a), 0.35)))
        q.add(fur(ring, 1.05, 3.6, hx(0x9fa7b5, 0.05), hx(0x6d7484, 0.05), 40), fur([((p[0] * 0.8, p[1] * 0.8, p[2] + 0.9), (o[0], o[1], 0.8)) for p, o in ring], 0.95, 2.8, hx(0xc3cad6, 0.05), hx(0x868e9e, 0.05), 28, seed=9))
    elif r == 1:  # a white tabard edged in gold, its cross; a sun on the chest
        for s in (-1, 1): q.add(T.strap([(s * 0.98, 33.2), (s * 0.66, 30.6), (s * 0.48, 26.0), (s * 0.40, 21.0)], 3.0, 0.42, on(WHITE, 1.0), edge=on(GILT, 1.3), n=9))
        g = [[(7.75 + 0.9 * u + 0.35 * math.cos(v * 9), v * (2.7 + 0.5 * u), 18.6 - 11.4 * u - 0.8 * (1 - abs(v)) * (u > 0.95)) for v in np.linspace(-1, 1, R(9, 5))] for u in np.linspace(0, 1, R(6, 4))]
        t = surf(g, on(WHITE, 1.2), 0.4, hx(0xb9ab7c), mid=(0, 0, 12), wall=GILT, walls='bs'); G = np.array(g); q.add(t, tube(np.vstack([G[:, 0], G[-1, 1:-1], G[::-1, -1]]), 0.27, on(GILT, 1.7), 4)); c.add(cross(1.9, 0.35, on(TRIM, 2.2), 0.36).move(8.75, 0, 12.4))
        q.add(T.put(Part().add(star(3.2, 1.7, 12, 0.45, on(GILT, 1.8), bev=0.1), lathe([(0.3, 1.7), (0.75, 1.55), (1.0, 0.9)], on(PALE, 2.2), 14, False, True)), 0, 28.4, 0.5)); c.add(T.put(cross(0.95, 0.3, on(TRIM, 2.8), 0.36).move(0.9), 0, 28.4, 0.5))
    else:  # a strap of throwing knives, a sash end at the hip
        path = [(-0.92, 32.6), (-0.5, 29.4), (0.1, 25.4), (0.72, 21.4)]; q.add(T.strap(path, 2.5, 0.35, on(LEATHER, 1.0), n=11, edge=on(LEATHERDK, 1.0)))
        c.add(T.strap([(a + 0.02, z) for a, z in path], 0.8, 0.75, on(TRIM, 1.5), n=11)); q.add(T.strap([(-1.3, 33), (-2.0, 31.5), (-2.9, 27), (-3.9, 21.4)], 2.2, 0.3, on(LEATHER, 0.8), n=9))
        for u in (0.18, 0.42, 0.66) if fine() else ():
            a, z = -0.86 + 1.5 * u, 32.0 - 10.2 * u; k = Part().add(plate([(-0.42, 0), (-0.32, -2.0), (0, -3.0), (0.32, -2.0), (0.42, 0)], 0.3, on(PALE, 2.4)), box((-0.1, 0, 0.2), (0.3, 0.8, 0.2), on(GILT, 2.6)), box((-0.1, 0, 1.2), (0.25, 0.3, 0.9), on(LEATHERDK, 2.4)), stud((0, 0, 2.2), (0, 0, 1), 0.38, GILT, 2.6, up=(1, 0, 0))); q.add(T.put(k.turn('x', -0.62).move(0.4), a, z, 0.75))
        for i, (y, l) in enumerate(((-3.3, 9.5), (-5.2, 7.6))): c.add(streamer([(7.4, y * 0.9, 19.0), (8.1, y, 14.5), (8.6, y - 0.6, 18.8 - l)], 2.0, on(TRIM if i == 0 else TRIMDK, 1.2 - 0.2 * i), 6, 0.7, up=(0, 1, 0)))
        c.add(lathe([(-0.9, 0.7), (-0.4, 1.4), (0.5, 1.4), (1.0, 0.7)], on(TRIM, 1.8), 9).turn('y', pi / 2).move(7.9, -4.0, 19.1))
    return q, c


def helm(r):
    """A great helm: flat sided, an eye slit under a brow, a cross of brass down its face, holes to breathe; a ridge over its top."""
    s = lambda k: k; pr = [(-6.6, 0.2, 5.3, 5.0, 2.2), (-5.4, 0.3, 5.9, 5.5, 2.3), (-2.0, 0.5, 6.7, 6.2, 2.4), (1.4, 0.5, 6.9, 6.4, 2.4), (3.4, 0.3, 6.8, 6.3, 2.3), (5.4, 0.0, 6.0, 5.6, 2.2), (6.9, -0.2, 4.6, 4.3, 2.1), (7.8, -0.3, 2.7, 2.5, 2.0), (8.1, -0.3, 0.9, 0.9)]
    def f(x, y, z):  # (a keel down its front)
        a = math.atan2(y, x); return x + 0.75 * math.exp(-(a / 0.22) ** 2) * (1 - ss(4.0, 7.0, z)), y, z
    b = loft(pr, PLATE, 40, False, True).warp(f); T = On(b); q = Part().add(b); c = Part(); eye = CREST[r].mix(Mat(1, 1, 1), 0.35, glow=True, ink=False)
    q.add(T.lay([[(a, z) for a in np.linspace(-0.98, 0.98, R(17, 9))] for z in (0.35, 1.0, 1.75)], 0.05, 0.05, VOID.but(bias=0.8, ink=False)))
    for y in (-1, 1): q.add(T.lay([[(y * a, z) for a in np.linspace(0.24, 0.62, 4)] for z in (0.75, 1.4)], 0.12, 0.1, eye.but(bias=1.4)), T.lay([[(y * a, z) for a in np.linspace(0.18, 0.72, 5)] for z in (0.5, 1.65)], 0.09, 0.1, eye.but(bias=1.2, alpha=0.4)))
    q.add(T.lay([[(a, z) for a in np.linspace(-1.12, 1.12, R(17, 9))] for z in (1.85, 2.3, 2.9)], lambda u, v: 0.75 - 0.35 * u, 0.7, on(PALE, 1.2)), T.lay([[(a, z) for a in np.linspace(-1.05, 1.05, R(17, 9))] for z in (-0.5, 0.25)], 0.3, 0.4, on(PALE, 1.0)))
    brass = on(GILT if r != 2 else SHADE, 1.3)
    if r != 2: q.add(T.lay([[(a, z) for a in (-0.13, 0, 0.13)] for z in np.linspace(-5.8, -0.5, R(5, 3))], 0.28, 0.4, brass), T.lay([[(a, z) for a in (-0.16, 0, 0.16)] for z in np.linspace(2.9, 5.6, R(4, 3))], 0.28, 0.4, brass))
    q.add(T.round(-6.3, -5.3, 0.3, on(SHADE, 0.8), 30, 2, thick=0.5))
    if fine():
        for y in (-1, 1):
            for i, (a, z) in enumerate(((0.36, -1.9), (0.56, -1.9), (0.76, -1.9), (0.46, -3.0), (0.66, -3.0), (0.56, -4.1))): q.add(stud(*T.at(y * a, z, 0.02), r=0.33, m=VOID.but(ink=False), bias=1.0, h=0.12))
            q.add(T.studs([(y * a, 3.6) for a in (0.5, 1.0, 1.55, 2.1, 2.65)], 0.34, SHADE, 1.0, h=0.6))
    if r == 1:  # a crown of gold leaves, a wing on each side
        q.add(T.round(2.9, 4.4, 0.45, on(GILT, 1.6), 30, 2, thick=0.6)); c.add(T.put(lathe([(0, 1.0), (0.5, 0.9), (0.9, 0.4)], on(TRIM, 2.6), 8), 0, 3.7, 0.5))
        for i in range(9): a = (i - 4) * 0.46; q.add(T.put(plate([(0.75, 0), (0.95, 1.1), (0, 2.8 if i % 2 == 0 else 2.0), (-0.95, 1.1), (-0.75, 0)], 0.35, on(GILT, 1.7), 0.1).move(0.2), a, 4.2, 0.35))
        for y in (-1, 1):
            for i, (l, zz, up) in enumerate(((9.0, 3.4, 0.62), (8.2, 2.5, 0.36), (7.0, 1.6, 0.10), (5.4, 0.8, -0.14))):
                d = np.array([-0.86 * math.cos(up), y * 0.42, math.sin(up) + 0.25]); p = np.array([0.6 - 0.3 * i, y * (6.8 + 0.25 * i), zz]); q.add(sweep([p, p + d * l * 0.5 + np.array([0, y * 0.9, 0.35]), p + d * l], [1.15, 1.2, 0.25], [0.32, 0.3, 0.1], (WHITE if i % 2 == 0 else hx(0xf4e6b8)).but(gloss=0.3, bias=1.2 - 0.1 * i), 7, steps=6, up=(0, y, 0)))
            q.add(T.put(lathe([(0, 1.9), (0.7, 1.7), (1.2, 0.8)], on(GILT, 2.0), 12), y * 1.5, 1.6, 0.2))
    elif r == 0:  # horns in iron sockets, a tall ridge
        for y in (-1, 1):
            q.add(lathe([(-0.6, 2.3), (0.6, 2.5), (1.6, 2.2), (1.7, 1.6)], on(SHADE, 1.0), 12).aim((0.2, y * 5.6, 3.6), (0.1, y, 0.42)))
            h = [(0.2, y * 6.2, 3.8), (0.4, y * 10.4, 5.0), (1.6, y * 13.2, 8.4), (3.4, y * 13.6, 13.0)]; k = R(11, 6); P = smooth_path(h, k); u = np.linspace(0, 1, k)
            horn = tube(P, 2.0 * np.maximum(0.06, (1 - u) ** 0.75) + 0.12 * np.where(np.arange(k) % 2, 1, 0) * (1 - u), HORN, 9, up=(1, 0, 0)).paint(lambda p, m: HORN.mix(HORNDK, max(0.0, 1 - (abs(p[1]) - 6) / 4) * 0.9) if abs(p[1]) < 10 else HORN); q.add(horn)
            q.add(T.lay([[(y * a, z) for a in np.linspace(1.25, 1.95, 5)] for z in (-5.0, -2.5, 0.2)], 0.4, 0.6, on(SHADE, 0.8)), T.studs([(y * 1.6, -3.8), (y * 1.6, -1.2)], 0.42, GILT, 1.6, 0.4))
        c.add(tube(smooth_path([(6.9, 0, 3.6), (5.6, 0, 6.6), (2.0, 0, 8.8), (-3.0, 0, 8.4), (-6.4, 0, 5.0)], R(11, 6)), np.interp(np.linspace(0, 1, R(11, 6)), [0, 0.4, 1], [0.6, 1.0, 0.6]), on(TRIM, 1.4), 6, up=(0, 1, 0)))
    else:  # a hound's snout, cheeks swept back
        n = R(22, 12); rows = []
        for x, ry, zt, zb in ((5.2, 5.2, -0.4, -5.8), (7.6, 3.6, -0.7, -5.3), (9.6, 2.0, -1.3, -4.7), (11.4, 0.5, -2.4, -3.7)): t = np.linspace(-pi / 2, 3 * pi / 2, n, endpoint=False); m2, h = (zt + zb) / 2, (zt - zb) / 2; rows.append(np.stack([np.full(n, x) - 0.3 * np.abs(np.cos(t)), ry * np.cos(t), m2 + h * np.sin(t)], 1))
        v = orient(skin(rows, PLATE.but(bias=0.8), False, True), lambda p: (0.4, p[1], p[2] + 3)); q.add(v)
        for y in (-1, 1):
            for i in range(4 if fine() else 0): q.add(box((0, 0, 0), (0.12, 0.16, 0.55), VOID.but(bias=1.8, ink=False)).aim((7.0 + 0.85 * i, y * (4.1 - 0.62 * i), -2.6 - 0.15 * i), (0.55, y, 0.1)))
            q.add(plate([(0, 0.9), (-3.2, 1.8), (-6.6, 3.6), (-4.0, -0.4), (0, -1.6)], 0.4, on(SHADE, 1.2), 0.12).turn('z', y * pi / 2).warp(lambda x, yy, z: (x, yy, z)).move(1.4, y * 6.9, 0.6) if y < 0 else plate([(0, 0.9), (-3.2, 1.8), (-6.6, 3.6), (-4.0, -0.4), (0, -1.6)], 0.4, on(SHADE, 1.2), 0.12).turn('z', -pi / 2).mirror().move(1.4, 6.9, 0.6))
            c.add(T.put(lathe([(0, 1.5), (0.7, 1.4), (1.1, 0.7)], on(TRIM, 2.0), 10), y * 1.45, 1.0, 0.3))
        c.add(tube(smooth_path([(6.4, 0, 3.2), (4.6, 0, 6.8), (0.5, 0, 8.7), (-4.0, 0, 7.6)], R(9, 5)), 0.55, on(TRIM, 1.3), 6, up=(0, 1, 0)))
    q.add(lathe([(-0.3, 1.5), (0.6, 1.6), (1.4, 1.1)], on(GILT if r != 2 else SHADE, 1.4), 10).turn('y', -pi / 2).move(-1.8, 0, 8.0))
    return q.move(0.6, 0, 40.8), c.move(0.6, 0, 40.8)


def plume(r):
    q = Part(); n = 9 if fine() else 5
    for i in range(n):
        s = (i / (n - 1) - 0.5) * 2; l = 1 - 0.25 * abs(s); low = i % 2 * 0.45; hi = 4.8 * (1 - 0.35 * abs(s)) * (1.15 if r == 1 else 1) - low  # (the dark feathers a little lower: side by side at one height, the two would fight)
        q.add(tube(smooth_path([(-1.6, s * 0.6, 8.9), (-3.6, s * 1.9, 9.8 + hi), (-9.6 * l, s * 3.2, 10.6 + hi * 0.8 - low * 0.2), (-15.0 * l, s * 2.9, 6.2 - low), (-17.6 * l, s * 1.7, 0.6 - low)], R(9, 6)), (1.3 if i % 2 else 1.4) * np.interp(np.linspace(0, 1, R(9, 6)), [0, 0.25, 0.7, 1], [0.6, 1.0, 0.8, 0.08]), CREST[r] if i % 2 == 0 else CRESTDK[r], 5, up=(0, 1, 0)))
    return q.move(0.6, 0, 40.8)


def pad(r):
    """A shoulder: plates that overlap down the arm."""
    q, c = Part(), Part(); big = (1.3, 1.0, 0.95)[r]; edge = PALE if r != 1 else GILT
    q.add(shell(4.9 * big, 4.3 * big, 3.6 * big, PLATE, edge)); lam = 3 if r == 0 else 2
    for i in range(lam): q.add(shell(4.6 * big - 0.35 * i, 3.9 * big - 0.3 * i, 3.0, PLATE if i % 2 else SHADE, edge, -2.1 * (i + 1), 0.7 * (i + 1), 0.05).drop(lambda p, i=i: p[2] > -2.1 * (i + 1) + 2.2 and p[1] < 2))
    if r == 0:  # a tall guard against the neck, a rim in the role's colour, spikes
        g = [[(6.0 * math.sin(a) * 0.92, -3.4 - 0.9 * math.cos(a) + 0.5 * u, 1.4 + 5.2 * u * (0.45 + 0.55 * math.cos(a))) for a in np.linspace(-1.2, 1.2, R(11, 6))] for u in (0, 0.5, 1)]; w = surf(g, PLATE, 0.6, SHADE, mid=(0, 9, 3), wall=PALE, walls='bs'); q.add(w); G = np.array(g); c.add(tube(G[-1], 0.42, on(TRIM, 1.0), 5))
        c.add(tube(oval(0, 0, -0.75, 6.55, 5.8, sides(24, 12), 2.2), 0.5, on(TRIM, 1.0), 5, closed=True))
        for a in (-0.7, 0.0, 0.7): q.add(claw([(math.sin(a) * 3.6, 2.6 + 1.6 * math.cos(a), 2.6), (math.sin(a) * 4.6, 4.2 + 2.0 * math.cos(a), 4.0), (math.sin(a) * 5.4, 5.6 + 2.6 * math.cos(a), 6.2)], 1.0, on(PALE, 0.8), n=7, steps=5))
    elif r == 1: c.add(cross(1.7, 0.4, on(TRIM, 1.4), 0.36).aim((0, 1.2, 3.55), (0, 0.32, 0.95), (1, 0, 0))); q.add(tube(oval(0, 0, 0.9, 4.75, 4.15, sides(24, 12), 2.2), 0.25, on(GILT, 0.8), 4, closed=True))
    else:  # drawn out behind into a point
        q.add(claw([(1.0, 0.8, 2.6), (-3.6, 1.4, 4.2), (-9.0, 2.6, 5.4)], 2.1, on(PLATE, 0.6), n=8, steps=7)); c.add(claw([(2.4, 0.8, 3.0), (-2.4, 1.2, 5.6), (-8.0, 2.3, 7.4)], 0.95, on(TRIM, 1.4), n=6, steps=6))
    if fine(): q.add(*[stud((4.4 * big * math.cos(a), 3.9 * big * math.sin(a), 1.2 * big), (math.cos(a), math.sin(a), 0.6), 0.42, GILT if r == 1 else SHADE, 1.2, h=0.7) for a in np.linspace(-1.4, 1.4, 5) + pi / 2])
    a = {0: 0.34, 1: 0.36, 2: 0.42}[r]; at = (0, 11.2 * WD[r], 32.4 if r else 32.8)
    return q.turn('x', -a).move(*at), c.turn('x', -a).move(*at)


def limbs():
    a = lathe([(-3.0, 1.6), (-2.2, 2.8), (0, 3.2), (4, 3.1), (9, 2.8), (12, 2.7), (15, 2.6), (17, 2.4)], MAIL, 14, True, False); k = sides(14)
    for i in range(len(a.f)): a.m[i] = MAIL if (i // k + i % k) % 2 else MAILDK
    a.add(lathe([(3.4, 2.8), (3.4, 3.6), (3.9, 3.8), (6.4, 3.6), (8.6, 3.45), (9.0, 3.6), (9.2, 3.1)], PLATE, 16, False, False))
    e = lathe([(-2.4, 2.9), (-2.2, 3.4), (-0.8, 3.75), (0.8, 3.75), (2.2, 3.4), (2.4, 2.9)], PLATE, 16, False, False).move(12); e.add(plate([(2.3 * math.sin(t) * (1.15 if abs(math.sin(t)) > 0.8 else 1), 2.3 * math.cos(t)) for t in -ang(9)], 0.5, on(PALE, 0.8), 0.15).turn('y', -pi / 2).move(12, 0, 3.9), stud((12, 0, 3.9), (0, 0, 1), 0.9, SHADE, 1.2, up=(1, 0, 0), h=1.4)); a.add(e)
    a.add(lathe([(14.6, 2.4), (14.6, 3.2), (15.1, 3.45), (18.0, 3.25), (20.2, 3.0), (20.6, 3.3), (22.4, 3.9), (22.8, 4.0), (22.7, 3.2), (20.8, 2.4)], PLATE, 18, False, False), tube([(22.75, 3.95 * math.cos(t), 3.95 * math.sin(t)) for t in ang(sides(18, 9))], 0.27, on(PALE, 0.6), 4, closed=True, up=(1, 0, 0)))
    if fine():
        for t in (-0.5, 0.5): a.add(tube([(15.4, 3.4 * math.sin(t), 3.4 * math.cos(t)), (20.0, 3.05 * math.sin(t), 3.05 * math.cos(t))], 0.17, on(PALE, 0.5), 4, up=(0, 1, 0)))
    th = lathe([(-2.8, 2.6), (-1.2, 3.8), (1.6, 4.0), (4.4, 3.6), (7.0, 3.1), (8.4, 2.4)], MAILDK, 14); th.add(lathe([(0.2, 3.7), (0.2, 4.35), (0.8, 4.5), (3.8, 4.1), (6.0, 3.75), (6.3, 3.9), (6.4, 3.2)], PLATE, 16, False, False))
    sh = lathe([(-1.8, 2.6), (-0.4, 3.0), (2.0, 2.9), (8.2, 2.5)], MAILDK, 12); sh.add(lathe([(1.6, 2.8), (1.6, 3.5), (2.2, 3.75), (4.2, 3.65), (6.6, 3.05), (7.4, 3.1), (8.0, 3.5), (8.1, 2.8)], PLATE, 16, False, False))
    sh.add(ball((0, 0, -0.9), (2.5, 3.0, 3.1), PLATE.but(bias=0.5), 14, 8), plate([(1.9 * math.sin(t), 1.9 * math.cos(t)) for t in -ang(8)], 0.4, on(PALE, 0.8), 0.1).turn('y', pi / 2).move(0, 0, -4.2) if fine() else Part(), box((4.6, 0, -3.6), (2.6, 0.24, 0.35), on(PALE, 0.8)))
    f = shoe(PLATE, SHADE, [(-3.4, 1.4, 2.6), (-3.0, 2.1, 4.0), (-1.4, 2.4, 4.8), (0.2, 2.45, 4.5), (0.4, 2.65, 4.4), (1.9, 2.6, 3.4), (2.1, 2.8, 3.4), (3.6, 2.6, 2.6), (3.8, 2.75, 2.6), (5.4, 2.3, 1.9), (5.6, 2.4, 1.9), (7.4, 1.4, 1.2), (8.6, 0.3, 0.6)])
    if fine(): f.add(lathe([(0, 0.9), (0.3, 0.9)], on(GILT, 0.6), 8).turn('z', pi / 2).move(-2.4, 2.4, -0.6))
    return dict(arm=(a, bent(1.6)), fist=fist(hx(0x4a5566, 0.5), PALE, PLATE), thigh=th, shin=sh, foot=f)


def parts():
    b, T = body(); d = dict(body=(b, up_from(19, 27)), **limbs())
    for r in range(3):
        g, c = gear(r, T.part); h, hc = helm(r); p, pc = pad(r); around = b.copy().scale(1, WD[r], 1)
        d['gear%d' % r] = (g, up_from(19, 27), around); d['trim%d' % r] = (c, up_from(19, 27), around); d['head%d' % r] = h; d['headT%d' % r] = (hc, None, h); d['pad%d' % r] = p; d['padT%d' % r] = (pc, None, p)
        k = cape(CAPES[r], GILT if r == 1 else CAPES[r].mix(WHITE, 0.45), w0=8.4 * WD[r], w1=13.4 * WD[r], inner=CAPEIN[r], tear=0.0 if r else 0.10, teeth=8)
        d['cape%d' % r] = (k, hang(34.6, 4.0)); s = k.sheet
        if r == 0: o = [(0, -3.4), (2.6, -1.4), (3.0, 1.8), (2.6, 3.2), (-2.6, 3.2), (-3.0, 1.8), (-2.6, -1.4)]; dv = on_sheet(s, o, on(TRIM, 0.9), 0.42, size=1.25).add(on_sheet(s, [(y * 0.6, z * 0.6) for y, z in o], on(CAPES[0].mix(WHITE, 0.1), 1.4), 0.42, size=1.25, off=0.6))
        elif r == 1: w = 0.34; dv = on_sheet(s, [(y * 4.2, z * 4.6 - (1.2 if z < -0.5 else 0)) for y, z in [(w, w), (w, 1), (-w, 1), (-w, w), (-1, w), (-1, -w), (-w, -w), (-w, -1), (w, -1), (w, -w), (1, -w), (1, w)]], on(TRIM, 0.9), 0.40, size=1.0)
        else: dv = Part().add(*[on_sheet(s, [(0, -1.8), (3.6, 1.4), (3.6, 3.4), (0, 0.4), (-3.6, 3.4), (-3.6, 1.4)], on(TRIM, 0.9), 0.30 + 0.17 * i, size=1.0 - 0.14 * i) for i in range(3)])
        d['capeT%d' % r] = (dv, hang(34.6, 4.0)); d['stream%d' % r] = (plume(r), far_along((-2, 0, 50), (-16, 0, 44)))
    return d

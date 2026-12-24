"""The Summoner: a forest robe under a mantle of leaves, a deep hood with lit green eyes, vines round the arms and the belt, a seed that glows on the
chest. Tank: antlers, bark on the shoulders; Healer: blossoms, gold leaf ears, a white stole; DPS: thorns, leaf ears, a bandolier of seeds."""
from hero_kit import *

ROBE = hx(0x33714a, 0.08); COWLM = hx(0x1f5a3a, 0.08); DEEP = hx(0x143f28, 0.08); MOSS = hx(0x5e9a4a, 0.08); LIN = hx(0x0f2e1e, 0.05); BARK = hx(0x6b4b2f, 0.15); BARKDK = hx(0x46301d, 0.15); VINE = hx(0x3c6a2c, 0.1); BONEC = hx(0xe6dcc2, 0.3); BONEDK = hx(0xa8977a, 0.25)
LEAVES = (hx(0x4fa552, 0.12), hx(0x3a8a48, 0.12), hx(0x79c25c, 0.12)); PINK = hx(0xff9fc4, 0.1); GILT = Mat(0.96, 0.82, 0.45, 0.7); EYE = lit(0.66, 1.0, 0.70); SEED = lit(0.60, 1.0, 0.62); THORN = hx(0x7c2f4a, 0.3)


def vine(path, r=0.4, leaves=5, l=2.6, seed=1, m=None, bias=0.8, steps=14):
    """A vine along a path, leaves to both its sides."""
    k = R(steps, 6); P = smooth_path(path, k); q = tube(P, r, on(m or VINE, bias), 5, up=(0.31, 0.2, 0.93)); d = np.gradient(P, axis=0)
    for i in range(leaves if fine() else 0):
        j = int((i + 0.7) / leaves * (k - 1)); t = unit(d[j]); o = unit(P[j] * (1, 1, 0) + (0, 0, 0.001)); s = np.cross(o, t) * (1 if i % 2 else -1); q.add(leaf(l * (0.8 + 0.4 * rnd(i, seed)), l * 0.3, LEAVES[(i + seed) % 3], None, 0.12, bias + 0.5).aim(P[j] + o * r, unit(s + 0.35 * t + 0.25 * o), o))
    return q


def blossom(at, out, r=1.6, m=PINK, core=GILT, bias=2.0):
    q = Part()
    for a in ang(5): q.add(leaf(r, r * 0.42, m, None, -0.25, bias, 0.15).aim((0, 0, 0), (math.cos(a), math.sin(a), 0.1), (0, 0, 1)))
    q.add(ball((0, 0, 0.25), (0.42 * r, 0.42 * r, 0.3 * r), on(core, bias + 0.6), 7, 5)); return q.turn('y', pi / 2).aim(at, out)


def body():
    base = robe(ROBE); T = On(base); q = base.copy()
    q.add(T.lay([[(a * k, z) for a in np.linspace(-1, 1, R(9, 6))] for z, k in ((19.6, 0.30), (24, 0.32), (28, 0.40), (31.6, 0.7))], 0.35, 0.5, on(DEEP, 0.6)))
    for s in (-1, 1): q.add(T.line([(s * 0.30, 19.6), (s * 0.32, 24), (s * 0.40, 28), (s * 0.7, 31.6)], 0.3, on(MOSS, 1.2), 0.6, 11, 5))
    # the belt: two plaited ropes, a carved clasp, pouches, a horn
    for i in range(2): q.add(tube([T.at(a, 18.9 + 0.55 * math.sin(a * 9 + i * pi) * fine(), 0.8 + 0.3 * math.cos(a * 9 + i * pi))[0] for a in ang(R(46, 16))], 0.52, on(ROPE if i else ROPE.mix(BARK, 0.35), 1.4), 5, closed=True))
    q.add(T.put(Part().add(lathe([(0, 2.0), (0.6, 1.9), (0.9, 1.4)], on(BARK, 2.2), 12), hoop((0.8, 0, 0), (1, 0, 0), 1.45, 0.25, on(BONEC, 2.5), 14, 4), leaf(2.4, 0.7, LEAVES[2], VINE, 0, 2.6).turn('y', -pi / 2).turn('x', 0).move(1.1, 0, -1.2)), 0, 18.9, 1.0))
    q.add(T.put(pouch(1.8, 1.25, 2.0, BARK, MOSS, BONEC), 0.95, 16.6, 1.0), T.put(pouch(1.4, 1.0, 1.6, LEATHER, LEATHERDK, BONEC), 1.45, 16.8, 1.0)); h = tube(smooth_path([(0, 0, 0), (0.6, 0.6, -2.6), (0.4, 2.0, -5.0), (-0.4, 3.8, -6.2)], R(8, 5)), np.linspace(1.35, 0.3, R(8, 5)), on(BONEC, 2.0), 9, up=(1, 0, 0)); q.add(T.put(h.move(1.6), -1.05, 18.0, 1.0), T.put(hoop((1.6, 0, -0.1), (0, 0, 1), 1.4, 0.25, on(GILT, 2.4), 12, 4), -1.05, 18.0, 1.0))
    return q, T


def leaves(rows, wd, r, seed=0):
    """A mantle of leaves: rows of (how many, height, half depth, half width, length, how far they hang)."""
    q = Part()
    for i, (n, z, rx, ry, l, down) in enumerate(rows):
        n = n if best() else max(7, n * 2 // 3)
        for j in range(n):
            a = tau * (j + 0.5 * (i % 2)) / n; o = np.array([math.cos(a), math.sin(a), 0]); p = np.array([rx * o[0], ry * wd * o[1], z - 0.8 * o[0]]); d = unit(o * (1, 1.1, 0) - np.array([0, 0, down])); k = 0.85 + 0.35 * rnd(j, i + seed)
            q.add(leaf(l * k, l * 0.33, LEAVES[(j + 2 * i + int(9 * rnd(j, i + 3.0))) % 3] if r != 1 or rnd(j, i + 5) > 0.2 else GILT, VINE, 0.22, 0.6 + 0.25 * (len(rows) - i), 0.25).aim(p, d, unit(o + np.array([0, 0, 0.9]))))
    return q


def gear(r, base):
    T = On(base, WD[r]); wd = WD[r]; q, c = Part(), Part()
    w = mantle(DEEP, None, wd, 35.0, 29.6, out=(8.0, 12.0), n=30, rows=5); q.add(w); q.add(leaves(((20, 30.8, 7.0, 10.6, 5.6, 1.0), (17, 32.8, 5.8, 8.4, 5.2, 0.8), (13, 34.6, 4.6, 5.8, 4.4, 0.55)), wd, r))
    c.add(tube([(5.0 * math.cos(a), 5.6 * math.sin(a), 35.4 - 0.7 * math.cos(a) + 0.3 * math.sin(6 * a)) for a in ang(R(26, 12))], 0.6, on(TRIM, 1.4), 6, closed=True)); q.add(cabochon((6.6, 0, 33.0), (1, 0, 0.5), 1.35, SEED, BARK, 3.0, 0.8), ball((7.4, 0, 33.4), (1.4, 2.7, 2.7), SEED.but(alpha=0.2, bias=3.2), 11, 7))
    if r == 0:
        q.add(*[plate([(-2.0, 2.4), (-2.5, -0.6), (-1.0, -3.2), (0.4, -2.4), (1.4, -3.6), (2.5, -0.4), (2.0, 2.4)], 0.9, on(BARK if i % 2 else BARKDK.mix(BARK, 0.5), 1.4), 0.3).warp(lambda x, y, z: (x - 0.09 * y * y + 0.18 * math.sin(3 * y), y, z)).turn('y', -0.12).turn('z', a * 0.75).move(*(T.at(a, 25.0, 1.3)[0])) for i, a in enumerate((-0.62, 0, 0.62))])
        q.add(T.strap([(-1.1, 25.6), (0, 26.4), (1.1, 25.6)], 0.8, 2.5, on(VINE, 2.6), n=9))
    elif r == 1:
        s, x = stole(T, WHITE, on(MOSS, 1.9), z1=29.0, foot=19.6, off=0.9, a=(0.7, 0.62, 0.50, 0.46)); q.add(s); c.add(x); q.add(*[blossom(np.array([7.9 * math.cos(a), 11.3 * wd * math.sin(a), 31.8 - 0.8 * math.cos(a)]), (math.cos(a), math.sin(a), 0.9), 1.7, PINK if i % 2 else WHITE) for i, a in enumerate((0.55, -0.6, 1.25, -1.3, 2.4, -2.3, 3.3))])
    else:
        path = [(0.9, 29.4), (0.45, 26.8), (-0.1, 23.8), (-0.65, 20.8)]; c.add(T.strap(path, 1.7, 1.0, on(TRIM, 1.8), n=10)); q.add(*[T.put(Part().add(ball((0.8, 0, 0), (0.8, 0.85, 1.05), on(SEED if i % 2 else BARK, 2.6), 9, 6), lathe([(0, 0.9), (0.9, 0.55), (1.1, 0.1)], on(BARKDK, 2.8), 7).turn('y', -pi / 2).move(0.8, 0, 0.5)), a, z, 1.1) for i, (a, z) in enumerate(((0.62, 27.7), (0.30, 26.0), (-0.02, 24.2), (-0.34, 22.5)))])
    # vines trailing down its back
    q.add(vine([(-6.4, 3.0 * wd, 33.0), (-8.4, 3.4 * wd, 28.0), (-7.4, 1.4, 23.6), (-7.2, -1.8, 20.6)], 0.42, 6, 2.6, 2 + r, bias=1.6), vine([(-6.4, -3.6 * wd, 33.0), (-8.6, -4.4 * wd, 27.6), (-7.8, -3.4, 23.0)], 0.38, 4, 2.4, 5 + r, bias=1.6)); return q, c


def robes(r):
    wd = WD[r]; q = skirt(ROBE, None, wd, seed=2.0, inner=LIN, tear=0.16, teeth=13, folds=13, fold=0.075); g = q.sheet; c = Part(); n = g.shape[1]
    for i in range((g.shape[0] - 2) * n, (g.shape[0] - 1) * n): q.m[i] = DEEP
    q.add(panel(g, 0, (0.24, 0.32), 0.0, 0.96, on(DEEP, 0.6), 0.45, on(MOSS, 0.9))); p = panel(g, 1, 0.1, 0.2, 0.4, ROBE).at
    for i in range((g.shape[0] - 3) * n, (g.shape[0] - 2) * n): q.m[i] = ROBE.mix(DEEP, 0.5)
    # a branch grows up the front panel, its leaves in the role's colour; leaves round the hem
    if fine():
        P = [p(u, 0.10 * math.sin(u * 9)) * (1.075, 1, 1) + np.array([0.35, 0, 0]) for u in np.linspace(0.12, 0.9, 9)]; q.add(tube(P, 0.2, on(MOSS, 1.6), 4, up=(1, 0, 0)))
        for i in range(1, 8): s = 1 if i % 2 else -1; c.add(leaf(2.0, 0.62, TRIM, None, 0.1, 2.0).aim(P[i], (0.1, s, 0.7), (1, 0, 0.1)))
        for i in range(12):
            a = 0.55 + (i + 0.5) / 12 * (tau - 1.1); k = p(0.84, a); o = unit(k * (1, 1, 0)); q.add(leaf(2.6, 0.8, LEAVES[i % 3], None, 0.1, 1.0).aim(k + o * 0.4, np.array([0, 0, -1]) + o * 0.45 + np.cross((0, 0, 1), o) * (0.5 if i % 2 else -0.5), o + np.array([0, 0, 0.4])))
    if r == 1:
        for s in (-1, 1): w = panel(g, s * 0.46, (0.17, 0.15), 0.0, 0.60, on(WHITE, 1.2), 0.8, on(MOSS, 1.4), 6); q.add(w); k = w.sheet[int(len(w.sheet) * 0.72)].mean(0); c.add(cross(1.2, 0.25, on(TRIM, 2.4), 0.34).aim(k + unit((k[0], k[1], 0)) * 0.25, (k[0], k[1], 2.0)))
    return q, c


def antler(s):
    q = Part(); a = smooth_path([(-1.0, s * 4.4, 6.4), (-2.6, s * 7.4, 9.4), (-3.4, s * 10.6, 13.6), (-1.6, s * 11.8, 18.6), (0.8, s * 11.0, 22.4)], R(13, 7)); q.add(tube(a, np.interp(np.linspace(0, 1, len(a)), [0, 0.08, 0.5, 1], [1.7, 1.3, 1.05, 0.12]), BONEC, 8, up=(1, 0, 0)), hoop(a[0] * 0.98, a[1] - a[0], 1.45, 0.45, BONEDK, 10, 5))
    for u, e, k in ((0.24, (4.6, 6.6, 12.8), 0.85), (0.5, (3.4, 13.6, 15.4), 0.8), (0.72, (-5.4, 14.4, 20.6), 0.75)): b = a[int(u * (len(a) - 1))]; e = np.array([e[0], s * e[1], e[2]]); q.add(claw([b, (b + e) / 2 + np.array([0.3, s * 0.6, -0.6]), e], k, BONEC, n=6, steps=5))
    return q.add(vine([a[0] + (0.9, 0, 0), a[2] + (0.4, 0, 1.1), a[4] + (-1.1, 0, 0), a[6 if len(a) > 8 else 5] + (0.8, 0, 0.5)], 0.25, 3, 2.0, 3, bias=0.6, steps=8))


def head(r):
    q, c = Part(), Part(); h, rim = cowl(COWLM, hx(0x0c1a12), MOSS, seam=MOSS, fold=0.05); q.add(h, face(hx(0x35604a), 0.95, dark=hx(0x0c1a12)).move(-1.2, 0, -0.8), eyes(EYE, 2.2, -0.4, 5.4, 1.75, 0.9, 0.3)); c.add(tube(rim, 0.6, on(TRIM, 1.0), 6, closed=True, up=(1, 0, 0)))
    if fine(): q.add(*[leaf(2.7, 0.85, LEAVES[i % 3], VINE, 0.2, 1.8).aim(rim[int(a / tau * len(rim))] + np.array([-0.3, 0, 0]), (-0.55, math.cos(a), math.sin(a) + 0.1), (1, 0, 0.3)) for i, a in enumerate((0.35, 0.8, 1.2, pi - 0.35, pi - 0.8, pi - 1.2, 1.57))])
    q.add(vine([(4.6, 6.9, 3.4), (1.0, 7.4, 5.0), (-3.6, 6.2, 6.0), (-6.4, 0.6, 7.9), (-4.4, -5.8, 6.2), (1.0, -7.4, 5.0), (4.6, -6.9, 3.4)], 0.4, 8, 2.6, 4, bias=1.0, steps=18))
    if r == 0:
        for s in (-1, 1): q.add(antler(s))
        q.add(rock((7.0, 0, 8.6), (1.0, 2.4, 1.4), on(BARK, 1.8), 4, 16), ball((7.9, 0, 8.7), (0.5, 0.9, 0.9), on(SEED, 2.4), 8, 5))
    else:
        for s in (-1, 1):
            ears = [((-1.0, s * 6.2, 4.4), (-0.55, s * 0.95, 0.75), 8.4, 2.1, 0), ((-2.2, s * 5.4, 6.0), (-0.75, s * 0.7, 1.0), 6.0, 1.6, 1)]
            for at, d, l, w, k in ears: (c if k == 0 else q).add(leaf(l, w, TRIM if k == 0 else (GILT if r == 1 else LEAVES[2]), VINE if k else None, 0.15, 1.2, 0.35).aim(at, d, (0.7, 0, 0.7)))
        if r == 1: q.add(*[blossom((6.6 - 0.5 * abs(i), i * 2.6, 9.4 - 0.45 * i * i), (0.8, i * 0.25, 0.9), 1.75 - 0.15 * abs(i), WHITE if i % 2 else PINK, bias=2.4) for i in (-2, -1, 0, 1, 2)])
        else: q.add(*[claw([(4.0 - 3.0 * i, 0, 9.4 + 0.3 * i), (3.4 - 3.4 * i, 0, 11.4 + 0.5 * i), (1.0 - 3.8 * i, 0, 13.4 - 0.2 * i)], 0.9, on(THORN, 1.0), n=6, steps=5) for i in range(3)])
    return q.move(0.8, 0, 40.4), c.move(0.8, 0, 40.4)


def pad(r):
    q, c = Part(), Part(); at = (0, 10.9 * WD[r], 32.6)
    if r == 0:
        q.add(rock((0, 0.4, 0.8), (6.0, 5.2, 4.4), BARK, 7, 60, 0.12, 0.25, BARKDK, 24, 2.3, 0.06)); c.add(tube([(6.2 * math.cos(a), 0.4 + 5.4 * math.sin(a), 0.2 + 0.7 * math.sin(5 * a)) for a in ang(R(24, 12))], 0.55, on(TRIM, 0.8), 6, closed=True)); q.add(*[ball((x, y, z), (k * 1.5, k * 1.5, k), LEAVES[i % 3].but(bias=0.8), 9, 6) for i, (x, y, z, k) in enumerate(((1.8, -0.6, 4.6, 1.3), (-2.0, 0.2, 4.6, 1.2), (0.2, 1.8, 4.6, 1.0)))])
        for x, y, h in ((3.4, 2.6, 2.6), (-0.2, 3.9, 3.0), (-3.4, 2.4, 2.4)): q.add(rod((x, y, 3.0), (x * 1.1, y * 1.15, 3.0 + h), 0.42, BONEC, 6), lathe([(0, 1.5), (0.4, 1.7), (1.0, 1.2), (1.4, 0.3)], hx(0xd0603a, 0.4), 10).turn('y', -pi / 2).move(x * 1.1, y * 1.15, 2.6 + h))
    else:
        for i, (n, z, l, k) in enumerate(((9, 0.2, 5.2, 2.6), (7, 1.7, 4.6, 1.6), (4, 3.0, 3.6, 0.6))):
            for j in range(n if best() else n - 2): a = tau * (j + 0.5 * (i % 2)) / n; o = np.array([math.cos(a), math.sin(a), 0]); q.add(leaf(l, l * 0.36, (GILT if r == 1 and (i + j) % 4 == 0 else LEAVES[(i + j) % 3]), VINE, 0.25, 0.6 + 0.2 * i, 0.3).aim(np.array([k * o[0], k * o[1], z + 1.0]), o * 1.0 + np.array([0, 0.1, -0.25]), o * 0.3 + np.array([0, 0, 1])))
        if r == 1: q.add(blossom((0, 0.6, 4.6), (0, 0.4, 1), 2.2, WHITE, GILT, 1.6)); c.add(cross(1.3, 0.35, on(TRIM, 2.4), 0.34).aim((0, 2.4, 3.6), (0, 0.6, 0.8), (1, 0, 0)))
        else: q.add(*[claw([(2.0 - 2.0 * i, 0.6, 2.8), (0.6 - 2.2 * i, 1.8, 5.2), (-1.8 - 2.6 * i, 3.0, 7.2 - 0.6 * i)], 1.0, on(THORN, 1.0), n=6, steps=5) for i in range(3)]); c.add(tube([(3.4 * math.cos(a), 0.4 + 3.2 * math.sin(a), 2.6) for a in ang(R(18, 10))], 0.45, on(TRIM, 1.4), 5, closed=True))
    a = (0.34, 0.36, 0.42)[r]; return q.turn('x', -a).move(*at), c.turn('x', -a).move(*at)


def limbs():
    a = robe_arm(ROBE, DEEP, LIN, BARK.mix(DEEP, 0.4), 5.2, tear=0.5, seed=3.0, cord=MOSS); a.add(tube([(17.0 + 5.6 * u, 2.75 * math.cos(u * 15), 2.75 * math.sin(u * 15)) for u in np.linspace(0, 1, R(20, 9))], 0.36, on(VINE, 0.6), 5, up=(1, 0, 0)))
    if fine(): a.add(*[leaf(1.9, 0.6, LEAVES[i % 3], None, 0.1, 1.0).aim((17.6 + 1.6 * i, 2.8 * math.cos(4.3 * i), 2.8 * math.sin(4.3 * i)), (0.6, math.cos(4.3 * i + 1), math.sin(4.3 * i + 1)), (0, math.cos(4.3 * i), math.sin(4.3 * i))) for i in range(4)])
    sh = lathe([(-1.8, 2.6), (2.0, 3.0), (5.0, 2.9), (8.6, 2.6)], DEEP, 11); sh.add(wraps(4.8, 8.4, 2.8, 2.5, 3, ROPE, BARK)); f = shoe(BARK, BARKDK); return dict(arm=(a, bent()), fist=fist(hx(0x7a5a3a, 0.15), LEAVES[1], None), thigh=sh.copy(), shin=sh, foot=f)


def parts():
    b, T = body(); d = dict(body=(b, up_from()), **limbs())
    for r in range(3):
        g, c = gear(r, T.part); h, hc = head(r); p, pc = pad(r); around = b.copy().scale(1, WD[r], 1); s, sc = robes(r)
        d['gear%d' % r] = (g, up_from(), around); d['trim%d' % r] = (c, up_from(), around); d['head%d' % r] = h; d['headT%d' % r] = (hc, None, h); d['pad%d' % r] = p; d['padT%d' % r] = (pc, None, p); d['skirt%d' % r] = (s, hang(20.0, 2.6)); d['skirtT%d' % r] = (sc, hang(20.0, 2.6))
    return d

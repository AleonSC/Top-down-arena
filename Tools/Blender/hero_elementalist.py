"""The Elementalist: a violet robe with runes at its hem, a wide pointed hat over a face lost in shadow, a caped collar, bottles of the elements at the
belt. Tank: stone and embers on the shoulders and hat; Healer: a white stole, sunlight; DPS: ice crystals, a lightning strap."""
from hero_kit import *

ROBE = hx(0x6343b8, 0.08); DEEP = hx(0x35216f, 0.1); PALE = hx(0x8f72e0, 0.1); LIN = hx(0x24164f, 0.05); BLACK = hx(0x100c1c, 0.1); GILT = Mat(0.95, 0.76, 0.34, 0.9); GILTDK = Mat(0.66, 0.46, 0.17, 0.8)
FIRE = lit(1.0, 0.54, 0.22); SUN = lit(1.0, 0.92, 0.62); ICE = lit(0.74, 0.92, 1.0); GEMS = (FIRE, SUN, ICE); BOLT = lit(1.0, 0.93, 0.45); ROCK = hx(0x5d5568, 0.2)


def rune(k, s, m):
    """A mark of an element, facing x: fire, water, earth, air."""
    t = [(0, 1), (-0.9, -0.6), (0.9, -0.6)]; t = t if k % 2 == 0 else [(-y, -z) for y, z in t]; q = tube([(0, y * s, z * s) for y, z in t], 0.13 * s + 0.06, m, 4, closed=True, up=(1, 0, 0))
    if k > 1: q.add(box((0, 0, 0), (0.08, 0.62 * s, 0.11 * s), m))
    return q


def body():
    base = robe(ROBE); T = On(base); q = base.copy()
    # a bodice edged in gold, laced; the collar of the robe
    q.add(T.lay([[(a * k, z) for a in np.linspace(-1, 1, R(9, 6))] for z, k in ((19.6, 0.30), (23, 0.34), (27, 0.44), (30.6, 0.62), (33.2, 1.0))], lambda u, v: 0.35 + 0.25 * math.sin(pi * v), 0.6, on(DEEP, 0.6)))
    for s in (-1, 1): q.add(T.line([(s * 0.30, 19.6), (s * 0.34, 23), (s * 0.44, 27), (s * 0.62, 30.6), (s * 1.0, 33.2)], 0.3, on(GILT, 1.2), 0.65, 13, 5))
    if fine():
        for i in range(4): z = 21.4 + 2.2 * i; q.add(T.line([(-0.25, z), (0.0, z + 1.0), (0.25, z + 2.0)], 0.16, on(GILTDK, 1.6), 0.8, 5, 4), T.line([(0.25, z), (0.0, z + 1.0), (-0.25, z + 2.0)], 0.16, on(GILTDK, 1.7), 0.8, 5, 4))
    q.add(loft([(33.6, 0.1, 4.8, 5.6), (35.2, 0.1, 4.2, 4.6), (37.4, -0.2, 5.4, 5.8), (37.2, -0.2, 4.6, 5.0), (35.2, 0, 3.4, 3.8)], DEEP, 22, False, False))
    # the belt: leather, a round buckle, bottles, a pouch
    q.add(T.round(17.9, 20.3, 1.0, on(LEATHER, 2.0), 28, 2, thick=0.9), T.line([(a, 20.2) for a in np.linspace(0, tau, 20)], 0.2, on(GILT, 2.6), 1.2, 26, 4), T.line([(a, 18.0) for a in np.linspace(0, tau, 20)], 0.2, on(GILT, 2.6), 1.2, 26, 4))
    q.add(T.put(Part().add(lathe([(0, 1.9), (0.5, 1.8), (0.6, 1.3)], on(GILT, 3.0), 14), lathe([(0.5, 1.2), (1.0, 0.7), (1.1, 0.02)], lit(0.78, 0.62, 1.0, bias=3.4), 10, False, True)), 0, 19.1, 1.2))
    for i, (a, m) in enumerate(((-0.62, FIRE), (-0.95, ICE), (-1.28, BOLT))): q.add(T.put(vial(on(m, 2.0), 3.6, 0.95, LEATHERDK), a, 17.6, 2.0), T.put(hoop((0, 0, 0.1), (0, 0, 1), 0.75, 0.18, on(GILT, 2.2), 9, 4), a, 17.6, 2.0))
    q.add(T.put(pouch(1.7, 1.2, 1.9, LEATHER, LEATHERDK, GILT), 0.92, 17.0, 0.9)); return q, T


def gear(r, base):
    T = On(base, WD[r]); wd = WD[r]; q, c = Part(), Part(); g = GEMS[r]
    # the caped collar: points between scallops, its clasp the element's stone
    k = 9; w = mantle(ROBE.mix(DEEP, 0.35), None, wd, 35.0, 28.8, out=(8.6, 12.9), n=45, hem_at=lambda a: 1.9 * abs(math.cos(a * k / 2)) ** 1.5 - 0.6, fold=0.02); q.add(w); m = w.sheet; rim = np.array([p + (0.15 * p / np.linalg.norm(p)) for p in m[-1]])
    c.add(tube(rim, 0.42, on(TRIM, 0.7), 5, closed=True)); q.add(tube(m[-2] * (1.012, 1.012, 1) + np.array([0, 0, 0.2]), 0.2, on(GILT, 0.8), 4, closed=True))
    if fine():
        for i in range(k):
            a = 2 * i * pi / k; j = int(round(a / tau * m.shape[1])) % m.shape[1]; p = m[-1][j]; q.add(ball(p - np.array([0, 0, 0.7]), 0.55, on(GILT, 1.4), 7, 5))
    q.add(gem((5.7, 0, 33.2), (1, 0, 0.45), 1.5, 1.9, g, 2.6, GILT))
    if r == 0: q.add(T.strap([(-0.95, 27.2), (0, 23.2), (0.95, 27.2)], 1.5, 1.0, on(LEATHER, 1.6), n=9)); q.add(*[rock((0, 0, 0), (0.9, 1.0, 1.1), on(ROCK, 2.4), i, 14).move(*T.at(a, z, 1.7)[0]) for i, (a, z) in enumerate(((-0.62, 25.2), (0.62, 25.2)))], T.put(ball((0.6, 0, 0), (0.5, 0.7, 0.8), on(FIRE, 3.0), 7, 5), 0, 23.4, 1.2))
    elif r == 1: s, x = stole(T, WHITE, on(GILT, 1.9), z1=30.0, foot=19.4, off=1.0, a=(0.72, 0.62, 0.50, 0.46)); q.add(s); c.add(x)
    else: c.add(T.strap([(0.85, 30.0), (0.40, 27.2), (-0.12, 23.8), (-0.62, 20.6)], 1.7, 1.0, on(TRIM, 1.9), n=10)); q.add(*[T.put(claw([(0.4, 0, -1.2), (0.6, 0, 0.6), (0.5, 0, 2.2)], 0.75, on(ICE, 2.8), n=5, steps=4), a, z, 1.2) for a, z in ((0.48, 27.6), (0.12, 25.2), (-0.26, 22.9))])
    return q, c


def robes(r):
    """The robe from the belt down: open in front over a paler gown, runes above its hem."""
    wd = WD[r]; q = skirt(ROBE, DEEP, wd, seed=1.0, inner=LIN, cord=GILT); g = q.sheet; c = Part()
    q.add(panel(g, 0, (0.26, 0.34), 0.0, 0.985, on(PALE, 0.6), 0.45, on(GILT, 0.9)))
    if r == 1:
        for s in (-1, 1): w = panel(g, s * 0.46, (0.17, 0.15), 0.0, 0.62, on(WHITE, 1.2), 0.8, on(GILT, 1.4), 6); q.add(w); p = w.sheet[int(len(w.sheet) * 0.72)].mean(0); c.add(cross(1.2, 0.25, on(TRIM, 2.4), 0.34).aim(p + unit((p[0], p[1], 0)) * 0.25, (p[0], p[1], 2.0)))
    n = 10; at = panel(g, 1, 0.1, 0.2, 0.4, ROBE).at
    for i in range(n if fine() else 0):
        a = (i + 0.5) / n * (tau - 1.0) + 0.5; p, p1 = at(0.93, a), at(0.8, a); o = np.cross(p1 - p, np.cross((0, 0, 1), p * (1, 1, 0))); o = o if o @ (p * (1, 1, 0)) > 0 else -o; c.add(rune(i % 4, 0.95, on(TRIM, 1.2)).aim(p + unit(o) * 0.35, o))
    return q, c


def hat(r):
    q, c = Part(), Part(); g = GEMS[r]; br = (14.4, 13.4, 13.4)[r]
    # the shadow under it, a scarf over the mouth, the eyes
    q.add(ball((0, 0, -1.4), (5.9, 5.7, 6.3), BLACK, 18, 11), loft([(-8.2, 0.3, 4.6, 5.2), (-6.0, 0.8, 5.9, 5.9), (-4.0, 0.9, 6.1, 6.0), (-3.0, 0.8, 5.7, 5.7)], DEEP, 22, False, False).warp(lambda x, y, z: (x, y, z + 0.5 * math.sin(3 * math.atan2(y, x)))), eyes(g, 2.3, -1.5, 6.0, 1.8, 0.95, 0.28)); q, face_ = Part(), q
    # the brim: its edge waves, a hem in the role's colour; the cone, dented, folded over behind
    n = R(40, 18); rows = []
    for u in np.linspace(0, 1, R(6, 4)): rows.append([((6.4 + (br - 6.4) * u * (1 - 0.34 * max(0, math.cos(a)) ** 2)) * math.cos(a) * 1.02, (6.2 + (br - 6.2) * u) * math.sin(a), 3.0 - 1.5 * u + u ** 2 * (1.0 * math.sin(2 * a + 0.6) + 0.6 * math.sin(3 * a + 1.4) + 0.35 * math.sin(7 * a))) for a in ang(n)])
    b = surf(rows, ROBE, 0.7, LIN, True, mid=(0, 0, -30), wall=DEEP); q.add(b); c.add(tube(np.array(rows[-1]), 0.5, on(TRIM, 0.6), 6, closed=True)); q.add(tube(np.array(rows[-2]) + np.array([0, 0, 0.25]), 0.2, on(GILT, 0.8), 4, closed=True))
    st = R(16, 8); P = smooth_path([(0, 0, 2.6), (-0.3, 0, 7.4), (-1.6, 0.3, 12.0), (-4.4, 0.8, 16.0), (-8.6, 1.2, 17.6), (-12.2, 1.4, 15.8)], st); u = np.linspace(0, 1, st); rad = np.interp(u, [0, 0.16, 0.36, 0.56, 0.78, 1], [7.4, 6.5, 5.0, 3.5, 2.0, 0.3]) * (1 + 0.075 * np.sin(u * 27) * (1 - u) ** 0.4 * fine()); q.add(tube(P, rad, ROBE, 22, up=(0, 1, 0)))
    q.add(tube(P[-1] + np.array([(0, 0, 0.2), (-0.5, 0, -1.2), (-0.7, 0, -2.4)]), 0.16, on(GILT, 0.6), 4, up=(0, 1, 0)), ball(P[-1] + np.array([-0.7, 0, -3.3]), 1.05, on(g, 0.8), 9, 7), hoop(P[-1] + np.array([-0.7, 0, -3.3]), (0, 1, 0), 1.25, 0.18, on(GILT, 1.0), 12, 4), hoop(P[-1] + np.array([-0.7, 0, -3.3]), (1, 0, 0), 1.25, 0.18, on(GILT, 1.0), 12, 4))
    H = On(tube(P[:R(7, 4)], rad[:R(7, 4)], ROBE, 26, up=(0, 1, 0))); c.add(H.lay([[(a, z) for a in np.linspace(0, tau, R(30, 15))] for z in (3.3, 4.6, 6.0)], lambda w, v: 0.3 + 0.2 * math.sin(pi * w), 0.6, on(TRIM, 1.0)))
    for z in (3.2, 6.1): q.add(H.line([(a, z) for a in np.linspace(0, tau, 22)], 0.24, on(GILT, 1.6), 0.45, 28, 4))
    p, o = H.at(0, 4.7, 0.7); q.add(gem(p, (1, 0, 0.12), 1.8, 2.3, g, 2.6, GILT)); q.add(*[H.put(star(0.9, 0.38, 5, 0.18, on(GILT, 0.9)), a, z, 0.06, False) for a, z in ((1.3, 8.6), (-0.9, 9.6), (2.4, 9.2), (-2.2, 7.8), (0.35, 10.4))])
    if r == 0: q.add(*[rock((-2.0 + 0.4 * i, s * (6.6 + 1.3 * i), 4.2 + 0.4 * (i % 2)), (1.5, 1.4, 1.5), on(ROCK, 0.8), 3 * i + s + 2, 14) for s in (-1, 1) for i in range(3)], *[ball((-1.5, s * 8.2, 5.2), (0.7, 0.8, 0.9), on(FIRE, 1.6), 7, 5) for s in (-1, 1)])
    elif r == 1:
        for s in (-1, 1): q.add(*[H.put(leaf(4.6 - 0.8 * i, 0.95, GILT, None, -0.1, 1.8, 0.1).turn('y', -0.5 - 0.35 * i).turn('z', s * 0.9), s * 0.42, 4.4 + 0.5 * i, 0.5) for i in range(3)])
    else: q.add(*[claw([(2.4 - 1.5 * i, s * (5.8 - 0.3 * i), 4.6), (1.6 - 1.9 * i, s * (7.4 - 0.2 * i), 7.2 + i), (0.4 - 2.4 * i, s * (8.2 + 0.2 * i), 10.4 + 1.2 * i)], 0.95, on(ICE if i % 2 else ICE.mix(Mat(0.35, 0.6, 0.95), 0.4, glow=True), 1.0), n=5, steps=4) for s in (-1, 1) for i in range(3)])
    for k in (q, c): k.turn('y', -0.30).move(-1.0, 0, 0.4)  # (tipped back off its eyes)
    return q.add(face_).move(0.6, 0, 40.5), c.move(0.6, 0, 40.5)


def pad(r):
    q, c = Part(), Part(); at = (0, 10.9 * WD[r], 32.6)
    if r == 0:
        q.add(shell(5.8, 5.0, 4.2, ROCK.mix(DEEP, 0.3), GILT, 0, 0, -0.1, 18, 2.4)); q.add(*[rock((4.0 * math.cos(a) * k, 1.0 + 3.4 * math.sin(a) * k, 3.0 + 1.2 * (1 - k) * 2), (1.9, 1.8, 1.7), on(ROCK, 0.7), i, 16) for i, (a, k) in enumerate(((0.3, 1), (1.5, 1.05), (2.8, 1), (4.4, 0.7), (1.5, 0.25)))]); q.add(*[flame((x, 1.4 + y, 4.2), h, 0.95, on(FIRE, 1.4), lit(1, 0.9, 0.5), (-1.2, 0.4), 7, i, 2) for i, (x, y, h) in enumerate(((0.2, 0, 4.2), (-2.6, 0.8, 3.0), (2.4, 0.9, 2.8)))]); c.add(tube(oval(0, 0, -0.7, 6.1, 5.3, sides(22, 12), 2.4), 0.45, on(TRIM, 0.6), 5, closed=True))
    elif r == 1: q.add(shell(4.7, 4.1, 3.5, WHITE, GILT, 0, 0, -0.1, 18, 2.2)); c.add(cross(1.8, 0.4, on(TRIM, 1.6), 0.34).aim((0, 1.4, 3.75), (0, 0.36, 0.93), (1, 0, 0)))
    else: q.add(shell(4.5, 3.9, 3.3, DEEP, GILT, 0, 0, -0.1, 16, 2.2), *[claw([(1.8 - 2.0 * i, 0.8, 2.4), (0.9 - 2.4 * i, 2.0, 4.4), (-1.0 - 2.8 * i, 3.4 + 0.4 * i, 7.2 - 0.9 * i)], 1.05, on(ICE if i % 2 else ICE.mix(Mat(0.35, 0.6, 0.95), 0.4, glow=True), 0.9), n=5, steps=4) for i in range(3)]); c.add(tube(oval(0, 0, -0.6, 4.75, 4.15, sides(20, 12), 2.2), 0.36, on(TRIM, 0.6), 5, closed=True))
    a = (0.34, 0.36, 0.42)[r]; return q.turn('x', -a).move(*at), c.turn('x', -a).move(*at)


def limbs():
    a = robe_arm(ROBE, DEEP, LIN, DEEP.mix(PALE, 0.25), 5.4, cord=GILT); a.add(wraps(17.6, 23.0, 2.5, 2.2, 4, on(LEATHER, 0.2), LEATHERDK))
    sh = lathe([(-1.8, 2.6), (2.0, 3.0), (5.0, 2.9), (8.6, 2.6)], DEEP, 11); f = shoe(LEATHER, LEATHERDK, [(-3.4, 1.2, 2.6), (-3.1, 1.8, 3.9), (-1.8, 2.1, 4.6), (0.0, 2.2, 4.6), (1.8, 2.3, 3.3), (3.8, 2.3, 2.5), (5.8, 1.8, 2.1), (7.4, 1.1, 2.1), (8.4, 0.5, 2.7)]); f.add(box((1.6, 0, 1.1), (0.4, 1.2, 0.9), on(GILT, 1.0), 0.2).turn('y', 0.6))
    return dict(arm=(a, bent()), fist=fist(hx(0x3b2a6e, 0.2), GILTDK, None), palm=palm(hx(0x3b2a6e, 0.2), GILTDK), thigh=sh.copy(), shin=sh, foot=f)


def parts():
    b, T = body(); d = dict(body=(b, up_from()), **limbs())
    for r in range(3):
        g, c = gear(r, T.part); h, hc = hat(r); p, pc = pad(r); around = b.copy().scale(1, WD[r], 1); s, sc = robes(r)
        d['gear%d' % r] = (g, up_from(), around); d['trim%d' % r] = (c, up_from(), around); d['head%d' % r] = h; d['headT%d' % r] = (hc, None, h); d['pad%d' % r] = p; d['padT%d' % r] = (pc, None, p); d['skirt%d' % r] = (s, hang(20.0, 2.6)); d['skirtT%d' % r] = (sc, hang(20.0, 2.6))
    return d

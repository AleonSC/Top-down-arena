"""The Arcanist: an indigo robe sown with stars, gold hems, a high collar, a circlet with a stone over a hood, a great book on the belt, scrolls. Tank:
gold plates and a crown of spikes; Healer: a white stole, a sun behind the head; DPS: swept gold wings, a strap of crystals."""
from hero_kit import *

ROBE = hx(0x3a3a9c, 0.1); DEEP = hx(0x1e1c57, 0.12); PALE = hx(0x6d63d6, 0.12); LIN = hx(0x120f33, 0.05); GILT = Mat(0.98, 0.78, 0.33, 0.95); GILTDK = Mat(0.68, 0.47, 0.17, 0.8); VIO = lit(0.78, 0.56, 1.0); PAPER = Mat(0.93, 0.88, 0.72, 0.05); BLACK = hx(0x0f0c24, 0.1)
STAR = Mat(1.0, 0.90, 0.58, 0.6)


def eye(s, m, bias=2.0):
    """An open eye with rays: the order's mark, facing x."""
    q = Part().add(tube([(0, y * s, z * s) for y, z in ((-1.5, 0), (-0.7, 0.62), (0, 0.8), (0.7, 0.62), (1.5, 0), (0.7, -0.62), (0, -0.8), (-0.7, -0.62))], 0.17 * s, on(m, bias), 4, closed=True, up=(1, 0, 0)), ball((0, 0, 0), (0.3 * s, 0.45 * s, 0.45 * s), on(VIO, bias + 0.4), 8, 5))
    if fine(): q.add(*[box((0, 0, 1.45 * s), (0.08, 0.10 * s, 0.32 * s), on(m, bias)).turn('x', a) for a in (-0.7, -0.35, 0, 0.35, 0.7)])
    return q


def body():
    base = robe(ROBE); T = On(base); q = base.copy()
    # the front: a deep panel, crossed gold bands, the order's eye
    q.add(T.lay([[(a * k, z) for a in np.linspace(-1, 1, R(9, 6))] for z, k in ((19.4, 0.40), (23, 0.38), (27, 0.46), (31, 0.62), (33.2, 0.9))], 0.35, 0.5, on(DEEP, 0.6)))
    for s in (-1, 1): q.add(T.strap([(s * 0.40, 19.4), (s * 0.38, 23), (s * 0.46, 27), (s * 0.62, 31), (s * 0.9, 33.2)], 0.9, 0.6, on(GILT, 1.3), n=11, thick=0.5)); q.add(*[T.put(star(0.55, 0.25, 4, 0.15, on(STAR, 0.8)), s * a, z, 0.05) for a, z in ((1.0, 27.4), (1.5, 24.0), (0.86, 22.6), (2.3, 27.0), (2.7, 23.4))])
    q.add(T.put(eye(1.15, GILT, 1.8), 0, 24.6, 0.9))
    # the belt: gold links, a great book at the left, scrolls at the right, a key
    q.add(T.round(17.9, 20.2, 1.0, on(DEEP, 2.0), 28, 2, thick=0.9)); q.add(*[T.line([(a, z) for a in np.linspace(0, tau, 22)], 0.24, on(GILT, 2.6), 1.2, 28, 4) for z in (17.9, 20.2)]); q.add(*[T.put(plate([(0, 0.8), (-0.6, 0), (0, -0.8), (0.6, 0)], 0.3, on(GILT, 2.8)), a, 19.05, 1.25) for a in np.linspace(0.5, tau - 0.5, 13)]); q.add(T.put(cabochon((0, 0, 0), (1, 0, 0), 1.35, VIO, GILT, 3.0), 0, 19.05, 1.2))
    k = book(2.5, 3.2, 1.0, on(hx(0x7a2440, 0.3), 1.8)); k.add(eye(0.85, GILT, 2.6).move(1.15), box((0, 2.55, 0), (0.9, 0.25, 0.55), on(GILT, 2.6))); q.add(T.put(k.move(1.4), -1.12, 14.6, 1.2)); q.add(*[T.strap([(-1.12 + d, 19.6), (-1.12 + d, 17.0)], 0.6, 1.4, on(LEATHER, 2.4), n=4) for d in (-0.16, 0.16)])
    for i, (a, t) in enumerate(((0.86, 0.12), (1.08, -0.05), (1.30, -0.2))): q.add(T.put(Part().add(lathe([(-2.8, 0.75), (2.8, 0.75)], on(PAPER, 2.0), 9), *[lathe([(x - 0.3, 0.95), (x + 0.3, 0.95)], on((GILT, hx(0xb02840), GILT)[i], 2.3), 9) for x in (-2.6, 0, 2.6)]).turn('y', -pi / 2).turn('x', t).move(1.0), a, 16.0 - 0.4 * i, 1.2))
    return q, T


def gear(r, base):
    T = On(base, WD[r]); wd = WD[r]; q, c = Part(), Part()
    w = mantle(DEEP, None, wd, 35.2, 28.4, out=(8.6, 13.0), n=42, hem_at=lambda a: 1.4 * abs(math.sin(a * 4)) ** 0.7, fold=0.015); m = w.sheet; q.add(w); c.add(tube(m[-1] * (1.01, 1.01, 1), 0.46, on(TRIM, 0.8), 5, closed=True)); q.add(tube(m[-2] * (1.012, 1.012, 1) + np.array([0, 0, 0.15]), 0.26, on(GILT, 0.9), 4, closed=True))
    M = On(w); q.add(*[star(0.85 if i % 2 else 0.6, 0.32, 4 + (i % 2), 0.15, on(STAR, 1.4)).aim(p + o * 0.12, o) for i, (p, o) in enumerate(M.at(a, z) for a, z in ((0.55, 31.4), (-0.7, 31.0), (1.1, 32.4), (-1.3, 32.2), (2.0, 31.6), (-2.1, 31.2), (2.7, 32.4), (-2.75, 32.0), (3.1, 30.6))) if p is not None])
    # the high collar behind the head, gold at its edge
    n = R(24, 12); g = [[((4.7 + 3.4 * u) * math.cos(x), (5.2 + 3.6 * u) * math.sin(x), 34.4 + u * 6.4 * ss(0.5, 1.7, abs(x) if x < pi else tau - x)) for x in np.linspace(0.6, tau - 0.6, n)] for u in (0, 0.35, 0.7, 1)]; q.add(surf(g, ROBE, 0.5, PALE, mid=(0, 0, 38), wall=GILT, walls='bs'), tube(np.array(g[-1]), 0.34, on(GILT, 0.6), 5)); q.add(cabochon((6.3, 0, 32.8), (1, 0, 0.5), 1.25, VIO, GILT, 3.0, 0.8))
    if r == 0:
        q.add(T.lay([[(a, z) for a in np.linspace(-0.98, 0.98, R(13, 7))] for z in (23.0, 25.4, 28.4)], 2.2, 0.9, on(GILT, 2.2)), T.lay([[(a, z) for a in np.linspace(-0.80, 0.80, R(11, 6))] for z in (24.0, 25.4, 28.4)], 2.6, 0.5, on(DEEP, 2.6)), T.put(eye(1.15, GILT, 3.4), 0, 25.6, 3.0), T.studs([(s * 0.9, z) for s in (-1, 1) for z in (24.2, 26.8)], 0.5, VIO, 3.0, 2.9)); c.add(T.line([(a, 22.9) for a in np.linspace(-0.98, 0.98, 9)], 0.36, on(TRIM, 2.8), 2.7, 12, 5))
    elif r == 1: s, x = stole(T, WHITE, on(GILT, 1.9), z1=29.6, foot=19.4, off=1.0, a=(0.84, 0.76, 0.66, 0.58)); q.add(s); c.add(x)
    else: c.add(T.strap([(0.92, 29.6), (0.50, 26.8), (0.0, 23.4), (-0.55, 20.6)], 1.7, 1.3, on(TRIM, 2.0), n=10)); q.add(*[T.put(gem((0, 0, 0), (1, 0, 0), 0.6, 1.0, VIO, 2.8, GILT), a, z, 1.6) for a, z in ((0.60, 27.5), (0.26, 25.2), (-0.10, 22.9))])
    return q, c


def robes(r):
    wd = WD[r]; q = skirt(ROBE, DEEP, wd, seed=4.0, inner=LIN, cord=GILT, folds=10); g = q.sheet; c = Part(); w = panel(g, 0, (0.27, 0.36), 0.0, 0.985, on(DEEP, 0.6), 0.45, on(GILT, 0.9)); q.add(w); at = w.at
    lay = lambda part, u, a, off=0.3: (lambda p, d: part.aim(p + unit(d) * off, d))(at(u, a), (lambda t, p: (lambda o: o if o @ (p * (1, 1, 0)) > 0 else -o)(np.cross(t, np.cross((0, 0, 1), p * (1, 1, 0)))))(at(max(0, u - 0.1), a) - at(min(1, u + 0.05), a), at(u, a)))
    c.add(lay(eye(1.5, TRIM, 1.8), 0.58, 0.0, 0.95))
    if fine():
        for i in range(17): a = 0.5 + (i + 0.5) / 17 * (tau - 1.0); u = 0.34 + 0.42 * rnd(i, 3.0); q.add(lay(star(0.95 if i % 3 == 0 else 0.55, 0.36 if i % 3 == 0 else 0.22, 4, 0.12, on(STAR, 0.9)), u, a))
        for i in range(12): a = 0.5 + (i + 0.5) / 12 * (tau - 1.0); k = [(0.75 * math.cos(x), 0.75 * math.sin(x)) for x in np.linspace(0.6, tau - 0.6, 9)] + [(0.45 * math.cos(x) + 0.28, 0.45 * math.sin(x)) for x in np.linspace(tau - 0.9, 0.9, 7)]; c.add(lay(plate(k, 0.12, on(TRIM, 1.2)) if i % 2 else disc(0.42, 0.12, on(TRIM, 1.2), 8), 0.93, a, 0.25))
    if r == 1:
        for s in (-1, 1): y = panel(g, s * 0.50, (0.17, 0.15), 0.0, 0.62, on(WHITE, 1.2), 0.8, on(GILT, 1.4), 6); q.add(y); p = y.sheet[int(len(y.sheet) * 0.72)].mean(0); c.add(cross(1.2, 0.25, on(TRIM, 2.4), 0.34).aim(p + unit((p[0], p[1], 0)) * 0.25, (p[0], p[1], 2.0)))
    return q, c


def head(r):
    q, c = Part(), Part(); h, rim = cowl(ROBE, BLACK, GILT, seam=GILT, fold=0.03); q.add(h, tube(rim, 0.6, on(GILT, 1.0), 6, closed=True, up=(1, 0, 0))); q.add(face(hx(0x3b2f66), 0.95, dark=BLACK).move(-1.2, 0, -0.8), eyes(VIO, 2.2, -0.3, 5.4, 1.75, 0.9, 0.32)); H = On(h, mid=(-1.0, 0))
    q.add(tube([H.at(a, 5.3 + 0.8 * math.cos(a), 0.3)[0] for a in ang(R(30, 14))], 0.62, on(GILT, 1.6), 6, closed=True), gem((7.6, 0, 8.0), (1, 0, 0.55), 1.7, 2.4, VIO, 2.8, GILT)); q.add(*[H.put(star(0.8, 0.32, 4, 0.14, on(STAR, 1.0)), a, z, 0.1, False) for a, z in ((1.25, 2.4), (-1.35, 1.6), (2.2, 3.0), (-2.3, 2.2), (2.8, 0.2), (-1.9, -1.6), (1.8, -1.4))])
    if r == 0:
        for i in range(7): a = (i - 3) * 0.44; l = 7.4 - 0.9 * abs(i - 3) ; p, o = H.at(a, 6.4, 0.2) if abs(i - 3) > 0 else (np.array([6.4, 0, 9.2]), np.array([1, 0, 0])); d = unit(o * (1, 1, 0)); q.add(plate([(-1.0, -0.6), (1.0, -0.6), (0.7, l * 0.35), (0, l), (-0.7, l * 0.35)], 0.7, on(GILT, 1.4), 0.25).aim(p + d * 0.2, d + np.array([0, 0, -0.18])))
        c.add(tube([H.at(a, 4.2 + 0.8 * math.cos(a), 0.3)[0] for a in ang(R(30, 14))], 0.4, on(TRIM, 1.5), 5, closed=True))
    elif r == 1:
        s = Part().add(hoop((0, 0, 0), (1, 0, 0), 7.4, 0.55, GILT, 30, 6), hoop((0, 0, 0), (1, 0, 0), 8.8, 0.25, GILT, 30, 4)); s.add(*[plate([(-0.75, 8.8), (0.75, 8.8), (0, 12.8 if i % 2 == 0 else 11.0)], 0.4, GILT).turn('x', i * tau / 14) for i in range(14)]); q.add(s.drop(lambda p: p[2] < -4.0).move(-8.6, 0, 3.4)); c.add(tube([H.at(a, 4.2 + 0.8 * math.cos(a), 0.3)[0] for a in ang(R(30, 14))], 0.42, on(TRIM, 1.5), 5, closed=True))
    else:
        for s in (-1, 1):
            for i in range(3): l = 9.4 - 2.2 * i; q.add(claw([(3.0 - 0.8 * i, s * 7.2, 4.8 - 1.7 * i), (-1.0 - 0.8 * i, s * (8.6 + 0.2 * i), 6.2 - 1.6 * i), (-l, s * (8.9 + 0.3 * i), 8.8 - 2.2 * i)], 1.0, on(GILT, 1.2), n=6, steps=6))
        c.add(tube([H.at(a, 4.2 + 0.8 * math.cos(a), 0.3)[0] for a in ang(R(30, 14))], 0.42, on(TRIM, 1.5), 5, closed=True))
    return q.move(0.8, 0, 40.4), c.move(0.8, 0, 40.4)


def pad(r):
    q, c = Part(), Part(); at = (0, 10.9 * WD[r], 32.6)
    if r == 0:
        for i, (k, z, y) in enumerate(((1.0, 0, 0), (0.93, -2.6, 1.2), (0.85, -5.0, 2.1))): q.add(shell(6.1 * k, 5.3 * k, 4.4 * k, ROBE if i % 2 == 0 else DEEP, GILT, z, y, -0.1, 20, 2.4).drop(lambda p, i=i: i and p[1] < 1.5))
        q.add(cabochon((0, 2.4, 4.1), (0, 0.5, 0.86), 1.5, VIO, GILT, 1.6, 0.8), *[claw([(x, 0.4, 3.2), (x * 1.3, 0.4, 5.6), (x * 1.6, 1.0, 9.0)], 1.0, on(GILT, 0.6), n=6, steps=5) for x in (-3.4, 3.4)]); c.add(tube(oval(0, 0, -0.8, 6.4, 5.6, sides(22, 12), 2.4), 0.48, on(TRIM, 0.6), 5, closed=True))
    elif r == 1: q.add(shell(4.8, 4.2, 3.5, WHITE, GILT, 0, 0, -0.1, 18, 2.2)); c.add(cross(1.8, 0.4, on(TRIM, 1.6), 0.34).aim((0, 1.4, 3.75), (0, 0.36, 0.93), (1, 0, 0)))
    else: q.add(shell(4.7, 4.1, 3.4, DEEP, GILT, 0, 0, -0.1, 18, 2.2), *[claw([(2.2 - 2.2 * i, 0.6, 2.4), (0.8 - 2.6 * i, 2.0, 4.4), (-2.6 - 2.8 * i, 3.4, 6.4 - 1.0 * i)], 1.15, on(GILT, 0.9), n=6, steps=6) for i in range(3)]); c.add(tube(oval(0, 0, -0.6, 4.95, 4.35, sides(20, 12), 2.2), 0.38, on(TRIM, 0.6), 5, closed=True))
    a = (0.34, 0.36, 0.42)[r]; return q.turn('x', -a).move(*at), c.turn('x', -a).move(*at)


def limbs():
    a = robe_arm(ROBE, DEEP, LIN, DEEP, 5.6, cord=GILT); a.add(*[hoop((x, 0, 0), (1, 0, 0), 2.45, 0.3, on(GILT, 0.6), 14, 5) for x in (18.6, 20.2, 21.8)]); a.add(lathe([(7.0, 3.25), (7.0, 3.7), (8.4, 3.7), (8.4, 3.25)], on(GILT, 0.4), 14, False, False))
    sh = lathe([(-1.8, 2.6), (2.0, 3.0), (5.0, 2.9), (8.6, 2.6)], DEEP, 11); f = shoe(DEEP, GILTDK, [(-3.4, 1.2, 2.6), (-3.1, 1.8, 3.9), (-1.8, 2.1, 4.6), (0.0, 2.2, 4.6), (1.8, 2.3, 3.3), (3.8, 2.3, 2.5), (5.8, 1.7, 2.0), (7.6, 0.8, 1.6)])
    return dict(arm=(a, bent()), fist=fist(hx(0x2b2762, 0.2), GILT, None), thigh=sh.copy(), shin=sh, foot=f)


def parts():
    b, T = body(); d = dict(body=(b, up_from()), **limbs())
    for r in range(3):
        g, c = gear(r, T.part); h, hc = head(r); p, pc = pad(r); around = b.copy().scale(1, WD[r], 1); s, sc = robes(r)
        d['gear%d' % r] = (g, up_from(), around); d['trim%d' % r] = (c, up_from(), around); d['head%d' % r] = h; d['headT%d' % r] = (hc, None, h); d['pad%d' % r] = p; d['padT%d' % r] = (pc, None, p); d['skirt%d' % r] = (s, hang(20.0, 2.6)); d['skirtT%d' % r] = (sc, hang(20.0, 2.6))
    return d

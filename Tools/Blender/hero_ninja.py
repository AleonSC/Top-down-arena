"""The Ninja: a crossed jacket over mail, a broad sash, wound forearms and shins, split-toed boots, a wrapped head with only the eyes showing, a scarf
in the role's colour. Tank: lacquered plates laced together, a crescent on the brow; Healer: prayer beads and paper charms; DPS: a topknot, a fang
mask, throwing stars."""
from hero_kit import *

CLOTH = hx(0x3a3a50, 0.08); LIT = hx(0x55556f, 0.08); DEEP = hx(0x20202c, 0.1); WRAP = hx(0x6a6880, 0.06); WRAPDK = hx(0x4b4a60, 0.06); LACQ = hx(0x2b2f45, 0.95); LACQLT = hx(0x515a7d, 0.95); IRON = hx(0x8c97ad, 0.95); BLACK = hx(0x16161e, 0.3)
PAPER = Mat(0.95, 0.91, 0.78, 0.05); EYE = lit(1.0, 0.98, 0.92); INK = Mat(0.55, 0.10, 0.12, 0.1)


def body():
    base = torso(CLOTH, [(13.0, 0, 5.4, 6.8), (15.5, 0, 5.8, 7.3, 2.2), (18.5, 0, 5.3, 6.6, 2.2), (21.0, 0.2, 5.5, 7.0, 2.3), (24.4, 0.5, 6.3, 8.6, 2.4), (28.0, 0.7, 6.7, 9.6, 2.5), (31.2, 0.2, 5.8, 9.4, 2.4), (33.2, 0, 4.6, 7.0, 2.2), (34.8, 0.1, 3.4, 4.2, 2.0), (36.6, 0.3, 2.9, 3.1, 2.0)], fold=0.4); T = On(base); q = base.copy()
    # fine mail at the throat, the jacket's two sides crossed over it, their edges
    m = T.lay([[(a * k, z) for a in np.linspace(-1, 1, R(9, 5))] for z, k in ((27.6, 0.04), (29.4, 0.22), (31.2, 0.44), (33.0, 0.8), (34.4, 1.0))], 0.15, 0.3, on(IRON, 0.5)); c = R(9, 5) - 1; m.m = [on(IRON.mix(DEEP, 0.75), 0.5) if (i // c + i % c) % 2 and i < 4 * c else x for i, x in enumerate(m.m)]; q.add(m)
    for s, b in ((-1, 0.0), (1, 0.7)):
        pts = [(s * 0.95, 33.4), (s * 0.55, 30.6), (s * 0.05, 26.6), (-s * 0.55, 22.4), (-s * 0.95, 19.2)]
        q.add(T.strap(pts, 2.5, 0.55 + 0.35 * b, on(LIT if s > 0 else CLOTH.mix(LIT, 0.5), 0.9 + b), n=13, thick=0.7), T.line([(a - s * 0.13, z - 0.4) for a, z in pts], 0.2, on(DEEP, 1.4 + b), 0.8 + 0.3 * b, 13, 4))
    q.add(T.line([(2.2, 32.6), (2.6, 30.8), (pi, 30.0), (tau - 2.6, 30.8), (tau - 2.2, 32.6)], 0.25, on(LIT, 0.8), 0.15, 13, 4))
    for s in (-1, 1): q.add(T.line([(pi - s * 0.05, 30.0), (pi - s * 0.05, 21)], 0.16, on(DEEP, 0.6), 0.1, 7, 4))
    # the jacket's skirts under the sash
    n = R(26, 14); rows = [[((x + 0.35 * math.cos(a * 8)) * math.cos(a) * k, (y + 0.35 * math.cos(a * 8)) * math.sin(a) * k, z) for a in np.linspace(0.12, tau - 0.12, n)] for z, x, y, k in ((18.4, 6.0, 7.4, 1.0), (15.5, 7.0, 8.4, 1.0), (12.4, 7.7, 9.2, 1.0))]; q.add(surf(rows, CLOTH, 0.5, DEEP, mid=(0, 0, 15), wall=LIT, walls='bs'))
    # a rope over the sash's place: pouches, smoke pellets, a scroll on the small of its back
    q.add(T.put(pouch(1.4, 1.0, 1.8, DEEP, LIT, IRON), 1.25, 15.6, 1.4), *[T.put(ball((1.0, 0, 0), 0.95, on(m, 1.8), 10, 7), -1.05 - 0.28 * i, 15.6 - 0.2 * i, 1.4) for i, m in enumerate((INK, IRON, INK))])
    k = Part().add(lathe([(-5.2, 1.7), (5.2, 1.7)], PAPER, 13)); [k.add(lathe([(s * 5.0, 1.75), (s * 5.0, 2.05), (s * 6.0, 2.05), (s * 6.1, 1.2), (s * 7.2, 1.1), (s * 7.4, 0.5)][::s], hx(0x7a2f2a, 0.6), 13, True, True)) for s in (-1, 1)]; k.add(*[lathe([(x - 0.4, 1.95), (x + 0.4, 1.95)], on(GOLD, 0.4), 13, False, False) for x in (-2.0, 2.0)])
    q.add(k.turn('z', pi / 2).turn('x', 0.16).move(-8.4, 0, 21.2)); return q, T


def sash(r, T):
    """The sash and its knot, all in the role's colour: wound in folds, two ends down the front."""
    q = Part(); wd = WD[r]
    for i, (z, o) in enumerate(((16.4, 0.75), (17.8, 1.05), (19.2, 1.0), (20.5, 0.65))): q.add(T.lay([[(a, z + dz + 0.25 * math.sin(a * 2 + i)) for a in np.linspace(0, tau, R(26, 14))] for dz in (-0.8, 0, 0.8)], lambda u, v, o=o: o + 0.3 * math.sin(pi * u), 0.8, on(TRIM if i % 2 else TRIMDK.mix(TRIM, 0.6), 1.2)))
    p, o = T.at(0.42, 18.4, 1.5); q.add(ball(p + o * 0.5, (1.4, 1.7, 1.5), on(TRIM, 2.2), 12, 8), *[ball(p + o * 0.3 + np.array([0, s * 1.8, 0.5 * s]), (0.8, 1.5, 1.0), on(TRIMDK.mix(TRIM, 0.4), 2.0), 10, 6) for s in (-1, 1)])
    for dy, l in ((-0.9, 11.0), (1.0, 8.6)): q.add(loose([p + (0.6, dy * 0.5, -0.8), p + (1.0, dy, -4.0), p + (1.4, dy * 1.7, -l)], 2.5, on(TRIM if dy < 0 else TRIMDK.mix(TRIM, 0.5), 1.8), rows=6, notch=-1.0, tip=1.15))
    return q


def gear(r, base):
    T = On(base, WD[r]); q, c = Part(), sash(r, T)
    if r == 0:  # rows of small lacquered plates laced in the role's colour, a skirt of them, front and back
        for mid, w in ((0, 0.92), (pi, 1.0)):
            for i, z in enumerate((30.4, 28.2, 26.0, 23.8)):
                k = R(9, 5); ww = w * (0.78 if i == 0 else 1.0)
                for j in range(k): a = mid + ww * (2 * (j + 0.5) / k - 1); h = ww / k * 0.92; q.add(T.lay([[(a + d * h, zz) for d in (-1, 0, 1)] for zz in (z - 1.35, z, z + 1.1)], lambda u, v, i=i: 1.9 - 0.15 * i + 0.3 * u, 0.7, on(LACQ if (i + j) % 2 else LACQLT, 1.6)))
                c.add(T.lay([[(mid + a, zz) for a in np.linspace(-ww * 0.98, ww * 0.98, R(11, 6))] for zz in (z + 0.55, z + 1.0)], 2.1 - 0.15 * i, 0.3, on(TRIM, 2.2)))
        for a in (-1.15, -0.55, 0.62, 1.2, 2.2, -2.2):
            for i in range(3): o = np.array([math.cos(a), math.sin(a), 0]); q.add(plate([(-1.75, -1.2), (1.75, -1.2), (1.6, 1.1), (-1.6, 1.1)], 0.45, on(LACQ if i % 2 else LACQLT, 1.0 - 0.2 * i), 0.15).aim(np.array([(6.9 + 0.45 * i) * o[0], (8.7 + 0.5 * i) * o[1] * 1.05, 14.6 - 2.1 * i]) + o * 0.5, o + np.array([0, 0, 0.2])))
    elif r == 1:  # great wooden beads round the neck, charms of paper at the belt
        st, cr = stole(T, WHITE, on(GOLD, 1.8), w=2.8, foot=20.8, off=1.0); q.add(st); c.add(cr); n = R(19, 11)
        for i in range(n): u = i / (n - 1); a = (u - 0.5) * 2; p, o = T.at(a * 1.0, 33.0 - 6.6 * math.cos(a * pi / 2) ** 1.2, 1.5); q.add(ball(p + o * 0.4, 0.95 if i % 5 else 1.25, on(hx(0x7d4a2a, 0.6) if i % 5 else GOLD, 3.0), 9, 6))
        p, o = T.at(0, 26.0, 2.2); c.add(tube([p + (0, 0, 0), p + (0.4, 0, -1.6), p + (0.4, 0, -3.6)], [0.5, 0.75, 0.9], on(TRIM, 3.0), 7, up=(1, 0, 0)))
        for a in (-0.95, 1.7): q.add(T.put(plate([(-1.0, 1.8), (-1.0, -2.6), (1.0, -2.6), (1.0, 1.8)], 0.18, on(PAPER, 2.0)).move(1.6), a, 14.6, 0.6), *[T.put(box((1.68, y, z), (0.06, w, 0.2), on(INK, 2.4)), a, 14.6, 0.6) for y, z, w in ((0, 0.9, 0.6), (0, -0.2, 0.75), (0, -1.3, 0.5))])
    else:  # a strap of throwing stars
        path = [(0.95, 32.8), (0.52, 29.4), (-0.1, 25.4), (-0.72, 21.6)]; c.add(T.strap(path, 1.9, 1.15, on(TRIM, 2.0), n=11)); q.add(T.strap([(pi - 0.95, 32.8), (pi - 0.1, 28), (pi + 0.8, 21.6)], 1.8, 0.6, on(LEATHERDK, 0.9), n=11))
        for a, z in ((0.62, 30.2), (0.18, 27.2), (-0.32, 24.0)): q.add(T.put(Part().add(star(1.75, 0.6, 4, 0.35, on(IRON, 2.6), 0.4), disc(0.5, 0.2, on(BLACK, 3.0), 8).move(0.35)), a, z, 1.7))
    return q, c


def pad(r):
    q, c = Part(), Part(); at = (0, 10.7 * WD[r], 32.0)
    if r == 0:  # a great plate of laced rows down the arm
        q.add(shell(5.4, 4.6, 3.8, LACQLT, LACQ, 0, 0, -0.1, 18, 2.6))
        for i in range(4):
            o = np.array([0, 0.80 - 0.10 * i, 0.60 - 0.16 * i]); g = [[(5.6 * v, 3.0 + 1.15 * i + 0.55 * (1 - v * v) + 0.5 * u, 3.2 - 2.35 * i - 2.3 * u) for v in np.linspace(-1, 1, R(9, 5))] for u in (0, 0.5, 1)]; q.add(surf(g, on(LACQ if i % 2 else LACQLT, 1.0), 0.5, BLACK, mid=(0, -4, -3), wall=IRON, walls='bs')); c.add(tube([np.array(p) + (0, 0.35, 0.1) for p in g[0]], 0.3, on(TRIM, 1.6), 5))
    elif r == 1: q.add(shell(4.5, 4.0, 3.4, CLOTH, LIT, 0, 0, -0.2, 16, 2.3), shell(3.6, 3.2, 3.1, on(WHITE, 0.4), GOLD, 0.6, 0.2, 0.05, 16, 2.2)); c.add(cross(1.7, 0.4, on(TRIM, 1.6), 0.34).aim((0, 1.3, 3.55), (0, 0.36, 0.93), (1, 0, 0)))
    else: q.add(shell(4.5, 3.9, 3.4, LACQ, IRON, 0, 0, -0.1, 16, 2.3), claw([(2.6, 0.8, 2.9), (-2.6, 1.6, 4.6), (-7.0, 3.0, 5.0)], 1.5, on(IRON, 0.8), n=7, steps=6)); c.add(sweep([(0, -2.8, 2.7), (0, 0.4, 3.75), (0, 3.0, 2.4), (0, 4.1, 0.2)], 0.9, 0.25, on(TRIM, 1.0), 6, steps=7, up=(1, 0, 0)))
    a = (0.34, 0.36, 0.42)[r]; return q.turn('x', -a).move(*at), c.turn('x', -a).move(*at)


def head(r):
    q, c = Part(), Part(); d = loft([(-7.0, 0.2, 3.6, 3.4), (-5.4, 0.6, 5.2, 4.7), (-2.6, 0.5, 6.3, 5.9), (0.6, 0.2, 6.9, 6.5), (3.8, -0.1, 6.7, 6.3), (6.2, -0.3, 5.0, 4.8), (7.4, -0.4, 2.8, 2.7), (7.8, -0.4, 0.8, 0.8)], CLOTH, 32, True, True)
    H = On(d); q.add(d)
    # the slit: skin in shadow, brows, the eyes
    q.add(H.lay([[(a, z) for a in np.linspace(-0.78, 0.78, R(13, 7))] for z in (-0.7, 0.4, 1.6)], 0.05, 0.1, on(SKIN.mix(Mat(0.25, 0.15, 0.2), 0.35), 0.6)))
    for s in (-1, 1):
        e = [(-1.35, 0.15), (-0.6, -0.55), (0.7, -0.45), (1.35, 0.25), (0.2, 0.55)]; o = [(s * y, z) for y, z in e]; p, w = H.at(s * 0.36, 0.45, 0.16); q.add(plate(o if s > 0 else o[::-1], 0.2, EYE.but(bias=1.8)).move(0.2).aim(p, (w[0], w[1], 0)), ball(p + w * 0.15 + np.array([0, -s * 0.15, 0]), (0.3, 0.42, 0.42), on(BLACK, 2.4), 8, 5))
        q.add(H.line([(s * 0.12, 1.05), (s * 0.36, 1.3), (s * 0.66, 1.85)], 0.32, on(DEEP, 1.6), 0.25, 6, 5))
    # cloth wound round it: over the nose, the jaw, the crown, each band crossing the last
    for i, (z, t, m) in enumerate(((-1.9, 0.5, LIT), (-3.3, -0.4, CLOTH), (-4.7, 0.3, LIT), (5.2, 0.35, LIT), (6.3, -0.3, CLOTH))): q.add(H.lay([[(a, z + dz + t * math.sin(a + 0.6 * i)) for a in np.linspace(0, tau, R(28, 14))] for dz in (-0.85, 0, 0.8)], lambda u, v: 0.3 + 0.28 * math.sin(pi * u), 0.6, on(m, 0.8 + 0.1 * (i % 2))))
    c.add(H.lay([[(a, z + 0.35 * math.sin(a * 2)) for a in np.linspace(0, tau, R(30, 15))] for z in (2.0, 3.0, 4.1)], lambda u, v: 0.6 + 0.3 * math.sin(pi * u), 0.8, on(TRIM, 1.2)), ball((-7.3, 0, 3.0), (1.2, 1.7, 1.4), on(TRIM, 1.4), 11, 7))
    if r == 0:  # a brow plate with a crescent, a lacquered half mask with its teeth
        q.add(H.lay([[(a, z) for a in np.linspace(-0.62, 0.62, 9)] for z in (1.9, 3.2, 4.6)], lambda u, v: 1.2 + 0.2 * math.sin(pi * u), 0.7, on(IRON, 1.8)), H.studs([(s * 0.5, z) for s in (-1, 1) for z in (2.5, 4.0)], 0.35, LACQ, 2.4, 1.3)); n = R(13, 7); t = np.linspace(-1.25, 1.25, n); q.add(tube([(7.9 + 0.4 * abs(a), 6.4 * math.sin(a), 11.0 - 6.6 * math.cos(a) + 0.4) for a in t], 0.85 * np.cos(t * 0.95) + 0.08, on(GOLD, 2.0), 7, up=(1, 0, 0), flat=0.5))
        g = H.lay([[(a, z) for a in np.linspace(-0.98, 0.98, R(13, 8))] for z in (-6.0, -4.6, -2.8, -1.2)], lambda u, v: 0.9 + 0.7 * math.exp(-((v - 0.5) / 0.16) ** 2) * u, 0.6, on(LACQ, 1.5)); q.add(g, H.lay([[(a, z) for a in np.linspace(-0.45, 0.45, 7)] for z in (-4.7, -3.7)], 1.35, 0.2, on(BLACK, 2.0)), *[H.put(claw([(0, 0, -0.4 * k), (0.15, 0, 0.5 * k)], 0.28, on(WHITE, 2.8), n=5, steps=3), a, -4.2 + 0.1 * k, 1.5) for a, k in ((-0.32, 1), (-0.12, -1), (0.12, -1), (0.32, 1))])
    elif r == 1: q.add(H.lay([[(a, z) for a in np.linspace(-0.46, 0.46, 7)] for z in (2.0, 3.1, 4.3)], lambda u, v: 1.2 + 0.2 * math.sin(pi * u), 0.6, on(hx(0xf3dfa6, 0.95), 1.8))); c.add(H.put(cross(1.0, 0.25, on(TRIM, 2.6), 0.34), 0, 3.15, 1.35))
    else:
        q.add(H.lay([[(a, z) for a in np.linspace(-0.4, 0.4, 7)] for z in (2.2, 3.1, 4.0)], 1.15, 0.5, on(LACQ, 1.8)), H.put(star(0.95, 0.35, 4, 0.2, on(IRON, 2.4), 0.4), 0, 3.1, 1.2)); g = H.lay([[(a, z) for a in np.linspace(-0.92, 0.92, R(13, 8))] for z in (-5.8, -4.2, -2.4, -1.2)], lambda u, v: 0.75 + 0.35 * u, 0.5, on(DEEP, 1.4)); q.add(g)
        for s in (-1, 1): q.add(*[H.put(plate([(0, 0.9), (-0.42, -0.5), (0, -0.9), (0.42, -0.5)] if k else [(0, -1.1), (0.42, 0.3), (0, 0.8), (-0.42, 0.3)], 0.15, on(IRON, 2.2)), s * a, -3.5, 1.0) for a, k in ((0.13, 1), (0.36, 0), (0.58, 1))])
        c.add(lathe([(-0.8, 1.5), (0, 1.9), (0.8, 1.5)], on(TRIM, 0.8), 10).turn('y', -pi / 2 - 0.5).move(-3.0, 0, 7.9))
    return q.move(0.9, 0, 40.6), c.move(0.9, 0, 40.6)


def streams(r):
    """The headband's tails (with the topknot of the DPS), the scarf: a wound collar and two long ends."""
    t = Part().add(*[streamer([(-7.6, s * 0.5, 3.2), (-11.6, s * 1.6, 2.6), (-16.0, s * 2.8, 0.4), (-20.0, s * 3.6, -3.6)], 2.3, TRIM if s > 0 else TRIMDK.mix(TRIM, 0.4), 9, 0.4, notch=1.4) for s in (-1, 1)]).move(0.9, 0, 40.6)
    k = Part()
    if r == 2: k = Part().add(*[tube(smooth_path([(-3.4, s * 0.3, 8.4), (-6.6, s * 0.9, 11.4), (-11.4, s * 1.5, 10.6), (-15.6 + 1.4 * abs(s), s * 1.9, 5.4)], R(8, 5)), 1.15 * np.interp(np.linspace(0, 1, R(8, 5)), [0, 0.3, 0.75, 1], [0.8, 1.15, 0.8, 0.06]), DEEP if i % 2 else BLACK.mix(LIT, 0.35), 6, up=(0, 1, 0)) for i, s in enumerate((-1, -0.35, 0.35, 1, 0))]).move(0.9, 0, 40.6)
    w = Part(); y1 = 0.94 * WD[r] + 0.06
    for i, (z, x, y, th) in enumerate(((32.9, 6.0, 7.6, 1.35), (34.5, 6.2, 7.0, 1.45), (36.0, 5.9, 6.4, 1.2))): w.add(tube([(0.2 + (x + 0.4 * math.sin(3 * a + i)) * math.cos(a), y * y1 * math.sin(a), z + 0.45 * math.sin(2 * a + 1.7 * i) - 0.7 * math.cos(a)) for a in ang(R(20, 11))], th, TRIM if i % 2 else TRIMDK.mix(TRIM, 0.6), 7, closed=True, flat=0.9))
    w.add(*[streamer([(-5.6, s * 2.0, 34.6), (-10.5, s * 3.4, 33.0), (-16.5, s * 4.8, 28.8), (-23.5 - 3 * (s < 0), s * 5.6, 22.0)], 4.4 if s > 0 else 3.8, TRIM if s > 0 else TRIMDK.mix(TRIM, 0.45), 11, 0.55, notch=2.0) for s in (-1, 1)]); return t, k, w


def limbs():
    a = arm(CLOTH, fold=0.3); a.add(wraps(14.4, 23.4, 2.75, 2.2, 7, WRAP, WRAPDK)); p = plate([(-1.35, 3.4), (-1.6, 0), (-1.1, -3.4), (1.1, -3.4), (1.6, 0), (1.35, 3.4)], 0.5, on(LACQLT, 0.8), 0.2).warp(lambda x, y, z: (x - 0.14 * y * y, y, z)); a.add(p.turn('y', -pi / 2).move(18.4, 0, 3.3), *[box((x, 0, 3.4), (0.22, 1.2, 0.2), on(IRON, 1.2)) for x in (16.6, 18.4, 20.2)])
    a.add(tube(smooth_path([(7.0, 2.7, 1.2), (7.0, 0, 3.4), (7.0, -2.7, 1.2), (7.0, 0, -3.1)], R(9, 7))[:-1], 0.35, on(WRAPDK, 0.4), 5, closed=True, up=(1, 0, 0)))
    th = lathe([(-2.8, 2.6), (-1.2, 4.0), (1.8, 4.5), (4.8, 4.5), (7.0, 3.9), (8.4, 2.6)], CLOTH, 14).warp(lambda x, y, z: (x, y * (1 + 0.05 * math.sin(3 * math.atan2(z, y) + x)), z * (1 + 0.05 * math.sin(3 * math.atan2(z, y) + x))))
    sh = lathe([(-1.8, 2.8), (-0.4, 3.9), (1.6, 3.8), (3.0, 3.2), (3.6, 2.6)], CLOTH, 13); sh.add(wraps(2.6, 8.4, 2.75, 2.2, 5, WRAP, WRAPDK), plate([(-1.2, 2.2), (-1.4, 0), (-0.8, -2.8), (0.8, -2.8), (1.4, 0), (1.2, 2.2)], 0.45, on(LACQLT, 0.8), 0.2).warp(lambda x, y, z: (x - 0.15 * y * y, y, z)).turn('y', pi / 2).move(4.9, 0, -3.1))
    f = shoe(DEEP, BLACK, [(-3.4, 1.2, 2.6), (-3.1, 1.8, 3.9), (-1.8, 2.05, 4.6), (0.0, 2.1, 4.6), (1.6, 2.2, 3.2), (3.4, 2.35, 2.2), (5.0, 2.2, 1.7), (6.4, 1.6, 1.3), (7.0, 0.8, 0.8)], welt=0.1); f.add(box((5.6, -0.55, -1.5), (1.6, 0.14, 0.7), on(BLACK, 1.0)), wraps(-0.6, 1.0, 2.35, 2.35, 1, WRAP).turn('y', -pi / 2).move(-0.8, 0, 1.0))
    return dict(arm=(a, bent()), fist=fist(DEEP, LACQLT, WRAPDK), thigh=th, shin=sh, foot=f)


def parts():
    b, T = body(); d = dict(body=(b, up_from()), **limbs())
    for r in range(3):
        g, c = gear(r, T.part); h, hc = head(r); p, pc = pad(r); around = b.copy().scale(1, WD[r], 1); t, k, w = streams(r)
        d['gear%d' % r] = (g, up_from(), around); d['trim%d' % r] = (c, up_from(), around); d['head%d' % r] = h; d['headT%d' % r] = (hc, None, h); d['pad%d' % r] = p; d['padT%d' % r] = (pc, None, p)
        d['streamT%d' % r] = (t, far_along((-6, 0, 44), (-19, 0, 37))); d['stream%d' % r] = (k, far_along((-3, 0, 49), (-15, 0, 46))); d['scarfT%d' % r] = (w, far_along((-6, 0, 34.6), (-24, 0, 24)))
    return d

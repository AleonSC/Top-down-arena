"""The Engineer: navy coveralls, a hi-vis vest with silver tape, a yellow hard hat with a lamp, goggles, a great beard, a belt of tools and a pack
with a spool of lit cable. Tank: striped steel shoulders, gas bottles, a welding mask pushed up; Healer: a white repair kit; DPS: blueprints, a drill."""
from hero_kit import *

NAVY = hx(0x36496b, 0.08); NAVYDK = hx(0x1d2a45, 0.1); NAVYLT = hx(0x4a6189, 0.08); VEST = hx(0xf77320, 0.12); VESTDK = hx(0xc2530f, 0.12); TAPE = hx(0xdfe6ee, 0.8); HAT = hx(0xf2c230, 0.75); HATDK = hx(0xa77f12, 0.6)
GLOVE = hx(0xd98a2b, 0.25); GLOVEDK = hx(0x9a5a17, 0.25); BEARD = hx(0x5a3a24, 0.12); BEARDLT = hx(0x7d5434, 0.14); IRON = hx(0x4a5361, 0.85); EST = hx(0x8a96a8, 0.95); BOOT = hx(0x8a6238, 0.25); BLACK = hx(0x1b1e24, 0.45)
CYAN = lit(0.36, 0.88, 1.0); LAMP = lit(1.0, 0.95, 0.76); HAZARD = hx(0x23262c, 0.5); BATT = lit(0.45, 1.0, 0.55)


def spanner(l=5.0, m=EST, bias=1.6):
    q = Part().add(box((0, 0, 0), (0.32, 0.5, l * 0.5), on(m, bias), 0.15)); q.add(plate([(-0.5, -0.4), (0.5, -0.4), (1.2, 0.5), (1.1, 1.8), (0.45, 2.1), (0.4, 0.9), (-0.4, 0.9), (-0.45, 2.1), (-1.1, 1.8), (-1.2, 0.5)], 0.7, on(m, bias + 0.2), 0.1).move(0.35, 0, l * 0.5), hoop((0, 0, -l * 0.5 - 0.6), (1, 0, 0), 0.75, 0.32, on(m, bias + 0.1), 10)); return q


def hammer():
    q = lathe([(-4.4, 0.62), (-1.0, 0.7), (-0.6, 0.45), (2.6, 0.4)], on(LEATHER, 1.6), 7).turn('y', -pi / 2); q.add(box((0, 0, 3.0), (0.65, 1.0, 0.7), on(IRON, 1.8), 0.2), lathe([(1.0, 0.6), (1.4, 0.85), (2.2, 0.85), (2.3, 0.6)], on(EST, 1.8), 9).turn('z', pi / 2).move(0, 0, 3.0), claw([(0, -0.9, 3.1), (0, -2.0, 3.0), (0, -2.8, 2.2)], 0.6, on(IRON, 1.8), n=5, steps=5)); return q


def body():
    base = torso(NAVY, fold=0.45); T = On(base); q = base.copy()
    q.add(loft([(33.2, 0.1, 4.7, 6.0), (34.6, 0.3, 4.3, 4.8), (36.4, 0.4, 4.6, 5.2), (36.3, 0.4, 3.7, 4.2), (35.0, 0.3, 3.4, 3.7)], NAVYLT, 22, False, False))
    q.add(T.lay([[(a, z) for a in (-0.05, 0, 0.05)] for z in np.linspace(19, 32.6, R(8, 4))], 0.25, 0.4, on(EST, 0.9)))
    # the vest: open in front, its edges piped, tape round it and over the shoulders
    for s in (-1, 1): q.add(T.lay([[(s * a, z) for a in np.linspace(0.26 - 0.06 * k, pi, R(15, 9))] for z, k in ((18.9, 0), (20.6, 0), (23.5, 0), (27, 0.4), (30.0, 1.0), (32.0, 1.6), (33.4, 2.4))], lambda u, v: 0.75 + 0.18 * math.sin(v * 17) * (1 - u), 0.8, on(VEST, 0.7)))
    q.add(T.line([(-0.26, 19.0), (-0.24, 26), (-0.14, 32.0)], 0.32, on(VESTDK, 1.2), 0.8, 9, 5), T.line([(0.26, 19.0), (0.24, 26), (0.14, 32.0)], 0.32, on(VESTDK, 1.2), 0.8, 9, 5))
    for z in (20.6, 24.2): q.add(T.lay([[(a, zz) for a in np.linspace(0.25, tau - 0.25, R(30, 16))] for zz in (z - 0.72, z + 0.72)], 1.0, 0.35, on(TAPE, 1.2)))
    for s in (-1, 1):
        q.add(T.strap([(s * 0.52, 24.8), (s * 0.56, 28.0), (s * 0.78, 32.2)], 1.45, 1.0, on(TAPE, 1.3), n=7), T.strap([(pi - s * 0.52, 24.8), (pi - s * 0.56, 28.0), (pi - s * 0.78, 32.2)], 1.45, 1.0, on(TAPE, 1.3), n=7))
        p = [T.at(s * 0.80, 32.2, 0.9)[0], np.array([1.6, s * 5.6, 34.6]), np.array([-1.6, s * 5.6, 34.6]), T.at(pi - s * 0.80, 32.2, 0.9)[0]]; q.add(sweep(p, 2.5, 0.4, on(VEST, 0.8), 7, steps=7), sweep([a + np.array([0, 0, 0.25]) for a in p], 0.75, 0.35, on(TAPE, 1.3), 6, steps=7))
    q.add(T.put(pouch(1.6, 0.6, 1.6, VESTDK, VEST, EST), 0.80, 27.6, 0.9)); q.add(*[T.put(rod((0.9, y, 1.2), (0.9, y, 3.2), 0.22, on(m, 2.6), 5), 0.80, 27.6, 0.9) for y, m in ((-0.8, EST), (0.0, hx(0xd23a32)), (0.7, hx(0x3a7bd2)))])
    q.add(T.put(Part().add(box((0.6, 0, 0), (0.7, 1.2, 1.9), on(BLACK, 2.0), 0.3), box((1.3, 0, 0.7), (0.1, 0.8, 0.5), CYAN.but(bias=2.6)), rod((0.6, -0.8, 1.8), (0.6, -0.8, 5.0), 0.2, on(BLACK, 2.0), 5)), -0.80, 27.4, 0.9))
    # the belt and its tools
    q.add(T.round(15.8, 18.3, 0.75, on(LEATHER, 1.0), 28, 2, thick=0.9)); q.add(Part().add(box((0, 0, 0), (0.4, 1.7, 1.3), on(EST, 1.9), 0.25), box((0.35, 0, 0), (0.2, 1.1, 0.75), on(LEATHERDK, 2.1), 0.1)).move(7.3, 0, 17.0))
    q.add(T.put(pouch(2.1, 1.35, 2.4, LEATHER, button=EST), 1.02, 14.6, 1.0), T.put(pouch(1.9, 1.3, 2.2, LEATHER, button=EST), -1.0, 14.8, 1.0))
    q.add(*[T.put(Part().add(rod((1.3, y, 0.8), (1.3, y, 3.0), 0.2, on(EST, 2.4), 5), lathe([(0, 0.45), (0.3, 0.6), (1.8, 0.6), (2.0, 0.3)], on(m, 2.6), 6).turn('y', -pi / 2).move(1.3, y, 2.8)), -1.0, 15.4, 1.0) for y, m in ((-0.8, hx(0xd23a32)), (0.1, HAT), (0.9, hx(0x3a9ad2)))])
    q.add(T.put(hammer(), 1.62, 13.6, 1.5), T.put(spanner(5.4), -1.62, 13.8, 1.3)); q.add(T.put(Part().add(lathe([(-0.7, 1.4), (-0.4, 1.8), (0.4, 1.8), (0.7, 1.4)], on(HAT, 1.6), 12), lathe([(0.7, 1.0), (0.85, 1.0)], on(BLACK, 1.9), 10)).move(0.8), 2.15, 15.8, 0.8))
    return q, T


def pack(r):
    """A frame, a case, the spool of cable turning on its axle."""
    q = Part().add(box((-3.4, 0, 0), (3.2, 5.6, 6.2), IRON.mix(NAVYDK, 0.4), 0.9), box((-3.4, 0, 6.6), (2.6, 4.8, 0.7), on(EST, 0.4), 0.3))
    for s in (-1, 1): q.add(tube(smooth_path([(-1.0, s * 6.1, -6.4), (-1.0, s * 6.1, 6.4), (-2.6, s * 5.0, 8.4), (-4.6, s * 5.0, 8.4)], R(9, 5)), 0.5, EST, 7, up=(0, 1, 0)))
    q.add(lathe([(-0.6, 5.0), (-0.6, 5.7), (0, 5.8), (0.3, 5.0), (0.4, 3.0)], IRON, 22).turn('z', pi).move(-6.8, 0, -0.2)); q.add(*[hoop((-7.7 - 0.95 * i, 0, -0.2), (1, 0, 0), 4.2 + (0.25 if i % 2 else 0), 0.62, CYAN if i % 2 == 0 else CYAN.mix(NAVY, 0.45, glow=True), 22, 6) for i in range(3)], lathe([(0, 3.9), (3.2, 3.9)], hx(0x145a72), 16, False, False).turn('z', pi).move(-7.0, 0, -0.2))
    w = Part()
    for i in range(6 if fine() else 4): a = i * tau / (6 if fine() else 4); w.add(box((0, 0, 3.6), (0.35, 0.65, 1.9), on(EST, 0.6), 0.15).turn('x', a))
    w.add(hoop((0, 0, 0), (1, 0, 0), 5.4, 0.45, on(IRON, 0.5), 22, 5), lathe([(-0.4, 1.6), (0.5, 1.6), (0.9, 0.9), (1.4, 0.7)], on(HAT, 0.9), 10).turn('z', pi)); q.add(w.move(-10.6, 0, -0.2))
    q.add(*[box((-2.4 - 1.1 * i, 0, 7.45), (0.4, 1.6, 0.2), BATT.but(bias=1.0)) for i in range(3)]); return q.move(-6.0, 0, 25.4)


def gear(r, base):
    T = On(base, WD[r]); q, c = Part(), Part(); q.add(pack(r)); B = -6.0
    if r == 0:
        for s in (-1, 1): q.add(lathe([(-5.6, 1.4), (-5.0, 2.2), (4.0, 2.2), (5.2, 1.3), (5.6, 0.7), (6.6, 0.7), (6.7, 1.2), (7.4, 1.1)], hx(0xc23b30, 0.6) if s > 0 else hx(0x3a7f55, 0.6), 13).turn('y', -pi / 2).move(-10.4, s * 7.4, 25.6)); q.add(*[lathe([(z, 2.35), (z + 0.7, 2.35)], on(EST, 0.4), 13, False, False).turn('y', -pi / 2).move(-10.4, s * 7.4, 25.6) for z in (-3.0, 2.0)])
        c.add(T.lay([[(a, z) for a in np.linspace(-0.62, 0.62, 7)] for z in (28.9, 30.2)], 1.15, 0.4, on(TRIM, 1.6))); a = T.lay([[(x, z) for x in np.linspace(-0.68, 0.68, 7)] for z in (19.4, 21.6, 24.4, 28.6)], 1.45, 0.7, on(LEATHER, 1.6)); q.add(a, T.line([(-0.68, 28.6), (-0.68, 24), (-0.68, 19.4), (0, 19.2), (0.68, 19.4), (0.68, 24), (0.68, 28.6)], 0.24, on(LEATHERDK, 2.0), 1.5, 15, 4), T.studs([(s * 0.56, z) for s in (-1, 1) for z in (20.6, 24.4, 27.6)], 0.42, EST, 2.4, 1.4))
    elif r == 1:
        q.add(box((-10.0, 0, 35.4), (3.0, 4.6, 2.2), WHITE, 0.7), box((-10.0, 0, 37.7), (0.7, 1.9, 0.4), on(IRON, 0.8), 0.2)); c.add(cross(1.7, 0.35, on(TRIM, 1.4), 0.34).turn('z', pi).move(-13.0, 0, 35.4), *[cross(1.4, 0.35, on(TRIM, 1.4), 0.34).turn('z', s * pi / 2).move(-10.0, s * 4.6, 35.4) for s in (-1, 1)])
        q.add(T.put(Part().add(box((0.3, 0, 0), (0.3, 1.9, 1.9), on(WHITE, 1.9), 0.2)), 0.42, 21.8, 1.2)); c.add(T.put(cross(1.3, 0.3, on(TRIM, 2.3), 0.34).move(0.6), 0.42, 21.8, 1.2)); q.add(*[T.put(vial(on(lit(0.45, 1.0, 0.62), 2.4), 3.2, 0.72, IRON), -0.30 - 0.24 * i, 23.4, 1.7) for i in range(3)])
    else:
        for i, (y, m) in enumerate(((-3.4, hx(0x5b8fd0)), (-1.2, WHITE), (3.0, hx(0x5b8fd0)))): q.add(lathe([(0, 0.95), (9.5, 0.95), (9.4, 0.6), (8.6, 0.55)], m, 10, True, False).turn('y', -pi / 2).turn('x', -0.10 * (i - 1)).move(-9.2 - 0.6 * i, y, 32.0)); c.add(lathe([(5.0, 1.08), (6.0, 1.08)], on(TRIM, 0.6), 10, False, False).turn('y', -pi / 2).turn('x', -0.10 * (i - 1)).move(-9.2 - 0.6 * i, y, 32.0))
        c.add(T.strap([(-0.95, 32.0), (-0.5, 28.6), (0.1, 24.6), (0.7, 21.0)], 1.9, 1.35, on(TRIM, 1.8), n=10)); q.add(T.strap([(-0.95, 32.0), (-0.5, 28.6), (0.1, 24.6), (0.7, 21.0)], 0.5, 1.7, on(LEATHERDK, 2.2), n=10)); d = Part().add(box((0, 0, 0), (0.9, 0.9, 2.0), on(HAT, 1.9), 0.4), lathe([(0, 0.8), (1.4, 0.8), (1.8, 0.4), (4.4, 0.22)], on(EST, 2.0), 8).turn('y', pi / 2).move(0, 0, -1.9), box((0.2, 0, 1.6), (1.8, 0.65, 0.7), on(BLACK, 2.0), 0.3)); q.add(T.put(d, 0.34, 21.2, 2.4))
    return q, c


def pad(r):
    q, c = Part(), Part(); at = (0, 10.9 * WD[r], 32.2)
    if r == 0:
        s = shell(6.4, 5.6, 4.8, HAT, HAZARD, 0, 0, -0.1, 26, 2.8); s.paint(lambda p, m: HAZARD if m is HAT and math.floor((p[0] + p[1] * 0.6 + 20) / 2.0) % 2 else m); q.add(s, shell(6.0, 5.2, 4.0, IRON, EST, -2.9, 1.2, 0.0, 18, 2.8).drop(lambda p: p[1] < 1.5), shell(5.5, 4.7, 3.6, EST, IRON, -5.4, 2.2, 0.0, 18, 2.8).drop(lambda p: p[1] < 2)); c.add(tube(oval(0, 0, -0.6, 6.7, 5.9, sides(22, 12), 2.8), 0.5, on(TRIM, 0.6), 5, closed=True)); q.add(*[stud((5.0 * math.cos(a), 4.4 * math.sin(a), 2.2), (math.cos(a), math.sin(a), 0.9), 0.55, EST, 1.2) for a in np.linspace(0, pi, 5)])
    elif r == 1:
        q.add(shell(5.0, 4.5, 3.8, NAVYLT, NAVYDK, 0, 0, -0.2, 18, 2.6), shell(4.0, 3.6, 3.4, on(WHITE, 0.5), VESTDK, 0.7, 0.2, 0.05, 16, 2.4)); c.add(cross(1.9, 0.4, on(TRIM, 1.6), 0.34).aim((0, 1.4, 4.0), (0, 0.36, 0.93), (1, 0, 0)))
    else:
        q.add(shell(4.8, 4.2, 3.7, LEATHER, LEATHERDK, 0, 0, -0.1, 18, 2.6), *[stud((3.6 * math.cos(a), 3.1 * math.sin(a), 2.0), (math.cos(a), math.sin(a), 0.9), 0.45, EST, 1.0) for a in np.linspace(0.2, pi - 0.2, 4)]); c.add(sweep([(0, -3.0, 3.1), (0, 0.4, 4.1), (0, 3.2, 2.7), (0, 4.4, 0.2)], 1.1, 0.25, on(TRIM, 1.0), 6, steps=7, up=(1, 0, 0)))
    a = (0.34, 0.36, 0.42)[r]; return q.turn('x', -a).move(*at), c.turn('x', -a).move(*at)


def head(r):
    f = lambda n: n / Q.k; q, c = Part(), Part()
    face = loft([(-6.6, 0.4, 3.0, 3.0), (-5.0, 0.9, 4.8, 4.4), (-2.6, 0.7, 5.6, 5.2), (0.6, 0.3, 5.9, 5.5), (3.6, 0.1, 5.8, 5.5), (6.0, 0, 4.6, 4.4)], SKIN, f(22)); parts_ = [ball((6.4, 0, -1.7), (1.5, 1.25, 1.35), SKIN, f(12), f(8)), tube([(5.6, 0, 1.4), (6.2, 0, 0), (6.6, 0, -1.4)], [0.7, 0.8, 1.0], SKIN, f(8))]
    for s in (-1, 1): parts_ += [ball((4.6, s * 2.9, -1.9), (1.6, 1.6, 1.3), SKIN, f(12), f(8)), ball((-0.2, s * 5.7, -0.8), (1.2, 0.8, 1.7), SKIN, f(10), f(8))]
    face.add(*parts_); face.mod(('REMESH', dict(mode='VOXEL', voxel_size=0.45)), ('SMOOTH', dict(factor=0.6, iterations=3)), ('DECIMATE', dict(ratio=0.09 * Q.k ** 1.3))); face.paint(lambda p, m: SKIN.mix(Mat(0.9, 0.35, 0.3), 0.32) if p[0] > 6.4 and p[2] < -0.6 else m); q.add(face)
    # the beard: locks off the cheeks and chin, a moustache over them
    locks = []; n = R(13, 8)
    for row, (z0, l, x0, w) in enumerate(((-3.4, 4.8, 4.9, 1.3), (-4.6, 3.8, 5.2, 1.25))):
        for i in range(n):
            a = (i / (n - 1) - 0.5) * 2 * (1.45 if row == 0 else 1.0); p = np.array([0.4 + x0 * math.cos(a), 4.9 * math.sin(a), z0 + 1.6 * abs(a) ** 1.5 * (row == 0)]); o = np.array([math.cos(a), math.sin(a), 0]); ll = l * (0.78 + 0.45 * rnd(i, row + 1.0)) * (1 - 0.35 * abs(a) / 1.45)
            locks.append(tube(smooth_path([p - o * 0.4 + (0, 0, 0.8), p + o * 1.0 - (0, 0, ll * 0.45), p + o * 0.5 - (0, 0, ll)], R(5, 4)), w * np.interp(np.linspace(0, 1, R(5, 4)), [0, 0.4, 1], [0.8, 1.0, 0.12]), (BEARD if (i + row) % 2 else BEARDLT).but(bias=0.5), 6, up=(o[1], -o[0], 0.01)))
    q.add(ball((1.4, 0, -4.8), (4.6, 4.7, 2.7), BEARD.but(bias=0.2), 16, 9), *locks)
    for s in (-1, 1): q.add(tube(smooth_path([(6.4, s * 0.2, -3.0), (6.4, s * 1.9, -3.5), (5.2, s * 3.7, -4.4), (4.4, s * 4.8, -3.9)], R(7, 5)), np.interp(np.linspace(0, 1, R(7, 5)), [0, 0.4, 1], [0.7, 1.05, 0.15]), on(BEARDLT, 1.2), 7))
    # the goggles
    F = On(face); q.add(F.lay([[(a, z) for a in np.linspace(0, tau, R(26, 13))] for z in (-0.2, 1.2)], 0.3, 0.4, on(BLACK, 0.9)))
    for s in (-1, 1): q.add(lathe([(-1.2, 2.2), (-0.8, 2.45), (0.9, 2.35), (1.3, 2.05), (1.2, 1.7), (0.7, 1.65)], on(LEATHER if s else EST, 1.6), 16, True, False).turn('z', s * 0.32).move(5.4, s * 2.35, 0.6), hoop((0, 0, 0), (1, 0, 0), 2.1, 0.28, on(EST, 1.9), 16, 5).turn('z', s * 0.32).move(6.5, s * 2.7, 0.6), lathe([(0.75, 1.75), (1.15, 1.2), (1.3, 0.02)], CYAN.but(bias=2.2), 14, False, False).turn('z', s * 0.32).move(5.4, s * 2.35, 0.6), ball((7.0, s * 2.35 + 0.6, 1.4), (0.15, 0.35, 0.45), lit(1, 1, 1, bias=3.0), 7, 5))
    # the hat: a dome with ribs, a peak, a lamp on a strap; ear defenders
    d = shell(7.4, 7.0, 7.4, HAT, HATDK, 2.4, 0, 0.0, 34, 2.05, 0.9, 9); H = On(d); q.add(d); n = R(34, 16); br = [np.array([(0.5 + (7.2 + (2.6 * max(0, math.cos(a)) ** 1.6 + 0.8) * k) * math.cos(a), (6.9 + 0.9 * k) * math.sin(a), 2.5 - 0.7 * k * (0.4 + 0.6 * max(0, math.cos(a)))) for a in ang(n)]) for k in (0, 0.55, 1)]
    q.add(surf(br, HAT, 0.5, HATDK, True, mid=(0, 0, -20), wall=HATDK))
    for y in (0, -2.4, 2.4): h = 1 - abs(y) * 0.03; q.add(tube(smooth_path([(6.8 * h, y * 1.15, 4.4), (4.4 * h, y, 8.6), (0, y * 0.95, 10.2 - abs(y) * 0.22), (-4.4 * h, y, 8.6), (-6.8 * h, y * 1.15, 4.4)], R(11, 6)), 0.62 if y == 0 else 0.45, HAT.mix(WHITE, 0.15).but(bias=0.8), 6, up=(0, 1, 0)))
    q.add(H.lay([[(a, z) for a in np.linspace(0, tau, R(30, 15))] for z in (3.1, 4.4)], 0.25, 0.4, on(BLACK, 1.0))); L = Part().add(box((0, 0, 0), (0.8, 2.1, 1.7), on(BLACK, 1.8), 0.4), lathe([(0.6, 1.5), (1.6, 1.7), (1.9, 1.55), (1.6, 1.35)], on(EST, 2.0), 14, False, False), lathe([(1.3, 1.45), (1.75, 1.0), (1.9, 0.02)], LAMP.but(bias=2.8), 12, False, False), ball((2.2, 0, 0), (1.0, 2.6, 2.6), LAMP.but(alpha=0.22, bias=3.0), 12, 7)); q.add(L.turn('y', -0.12).move(8.0, 0, 5.0))
    for s in (-1, 1): q.add(lathe([(-0.5, 2.5), (0.3, 2.8), (1.4, 2.6), (1.7, 1.9)], on(BLACK, 0.5), 14).turn('z', s * pi / 2).move(-0.4, s * 5.9, -0.6), tube(smooth_path([(-0.4, s * 7.2, 1.6), (-0.6, s * 7.8, 5.0), (-0.6, s * 6.6, 8.4)], R(6, 4)), 0.4, on(EST, 0.9), 5, up=(1, 0, 0))); c.add(lathe([(1.5, 1.9), (2.0, 1.7), (2.1, 0.6)], on(TRIM, 0.9), 12).turn('z', s * pi / 2).move(-0.4, s * 5.9, -0.6))
    if r == 0:  # a welding mask, pushed up over the hat
        m = plate([(-4.0, 2.8), (-4.2, -1.8), (-2.4, -4.2), (2.4, -4.2), (4.2, -1.8), (4.0, 2.8)], 0.8, on(IRON, 1.4), 0.35).warp(lambda x, y, z: (x - 0.13 * y * y, y, z)); m.add(box((0.2, 0, 0.6), (0.35, 2.6, 1.1), on(BLACK, 2.0), 0.15), box((0.5, 0, 0.6), (0.1, 2.2, 0.75), on(hx(0x2f6a4c, 1.0), 2.4))); q.add(m.turn('y', -1.05).move(4.6, 0, 10.6)); c.add(H.lay([[(a, z) for a in np.linspace(1.0, tau - 1.0, R(20, 11))] for z in (5.0, 6.2)], 0.2, 0.3, on(TRIM, 1.2)))
    elif r == 1: q.add(H.put(disc(2.1, 0.3, on(WHITE, 1.4), 14), 2.0, 6.0, 0, False), H.put(disc(2.1, 0.3, on(WHITE, 1.4), 14), -2.0, 6.0, 0, False)); c.add(*[H.put(cross(1.5, 0.3, on(TRIM, 2.0), 0.34).move(0.25), s * 2.0, 6.0, 0, False) for s in (-1, 1)], H.lay([[(a, z) for a in np.linspace(0, tau, R(30, 15))] for z in (4.7, 5.4)], 0.2, 0.3, on(TRIM, 1.0)))
    else: c.add(H.lay([[(a, z) for a in np.linspace(0.5, tau - 0.5, R(26, 13))] for z in (4.7, 6.4)], 0.2, 0.3, on(TRIM, 1.0))); q.add(rod((-0.5, 6.5, 2.4), (4.2, 6.9, 3.2), 0.32, on(hx(0xe3b23a), 1.4), 6), rod((4.2, 6.9, 3.2), (4.9, 6.95, 3.3), 0.3, on(BLACK, 1.6), 6, 0.05))
    return q.move(0.9, 0, 40.8), c.move(0.9, 0, 40.8)


def limbs():
    a = lathe([(-3.6, 1.4), (-2.9, 2.9), (-1.2, 3.7), (1.0, 3.8), (3.6, 3.4), (6.4, 3.2), (8.8, 3.2)], NAVY, 14, True, False); a.add(lathe([(8.2, 2.9), (8.0, 3.6), (8.8, 3.95), (10.2, 3.95), (11.0, 3.6), (10.8, 2.9)], NAVYLT, 14, False, False), lathe([(4.6, 3.3), (4.6, 3.65), (6.0, 3.6), (6.0, 3.2)], on(TAPE, 0.5), 14, False, False))
    a.add(lathe([(9.6, 2.7), (11.4, 2.9), (13.0, 2.8), (15.0, 2.75), (18.0, 2.4)], SKIN, 12, False, False), lathe([(16.4, 2.4), (16.2, 3.5), (16.8, 3.7), (17.4, 3.5), (19.8, 2.95), (22.0, 2.6), (23.6, 2.5)], GLOVE, 14, False, False), lathe([(20.2, 2.7), (20.2, 3.05), (21.0, 3.0), (21.0, 2.6)], on(GLOVEDK, 0.4), 12, False, False), box((20.6, 0, 3.0), (0.6, 0.9, 0.3), on(EST, 0.9), 0.1))
    th = lathe([(-2.8, 2.6), (-1.2, 3.9), (1.6, 4.1), (4.4, 3.8), (7.0, 3.3), (8.4, 2.5)], NAVY, 14); th.add(box((2.6, 3.7, 0), (2.2, 0.55, 1.9), on(NAVYLT, 0.6), 0.35))
    sh = lathe([(-1.8, 2.5), (-0.4, 3.4), (2.4, 3.4), (4.6, 3.4), (5.4, 3.6), (5.8, 2.8)], NAVY, 13); sh.add(lathe([(2.4, 3.2), (2.4, 3.62), (3.8, 3.62), (3.8, 3.2)], on(TAPE, 0.5), 13, False, False), lathe([(4.8, 2.4), (4.9, 3.1), (5.6, 3.15), (6.2, 2.8), (8.6, 2.6)], BOOT, 13, False, True)); sh.add(shell(2.9, 2.6, 1.6, on(LEATHER, 0.7), LEATHERDK, 2.4, 0, 0.0, 14, 2.6).turn('y', -pi / 2).move(-0.1, 0, 0))
    f = shoe(BOOT, BLACK, [(-3.6, 1.4, 2.6), (-3.3, 2.1, 4.0), (-2.0, 2.5, 5.0), (0.0, 2.55, 5.0), (1.6, 2.6, 3.9), (3.4, 2.8, 3.2), (3.6, 2.95, 3.3), (5.2, 2.9, 2.9), (6.8, 2.3, 2.3), (7.6, 1.2, 1.5)]); f.paint(lambda p, m: IRON if m is BOOT and p[0] > 3.5 and p[2] > -2.6 else m)
    if fine(): f.add(*[box((0.2 + 0.95 * i, 0, 2.2 - 0.75 * i), (0.2, 1.35, 0.18), on(HAT, 0.9)) for i in range(4)])
    return dict(arm=(a, bent()), fist=fist(GLOVE, GLOVEDK, None), thigh=th, shin=sh, foot=f)


def parts():
    b, T = body(); d = dict(body=(b, up_from()), **limbs())
    for r in range(3):
        g, c = gear(r, T.part); h, hc = head(r); p, pc = pad(r); around = b.copy().scale(1, WD[r], 1)
        d['gear%d' % r] = (g, up_from(), around); d['trim%d' % r] = (c, up_from(), around); d['head%d' % r] = h; d['headT%d' % r] = (hc, None, h); d['pad%d' % r] = p; d['padT%d' % r] = (pc, None, p)
    return d

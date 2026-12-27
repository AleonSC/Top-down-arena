"""The Soldier: camouflaged fatigues, a plate carrier with its webbing and pouches, a helmet with a lit visor, a headset, a pack. Tank: a throat
guard, slabs on the shoulders, a belt of shells, a bedroll; Healer: a medic's white panels, crosses and vials; DPS: night vision, a scarf,
grenades, ribbons. `quiver` goes on for the Mender's Bow."""
from hero_kit import *

OLIVE = hx(0x66775b, 0.08); LIGHT = hx(0x87936c, 0.08); MOSS = hx(0x414f39, 0.08); DARK = hx(0x2d3829, 0.12); TAN = hx(0x9a8558, 0.12); TANDK = hx(0x6d5c3b, 0.12); BLACK = hx(0x1d2025, 0.4); GUN = hx(0x2b3038, 0.8)
TONES = (LIGHT, OLIVE, MOSS); VISOR = lit(0.48, 0.82, 1.0); BRASS = Mat(0.86, 0.62, 0.26, 0.9); RED = Mat(0.72, 0.16, 0.14, 0.3)


def body():
    base = torso(OLIVE, fold=0.4); T = On(base); q = camo(base.copy(), TONES)
    # the carrier: a panel in front and behind, a band round its sides, webbing sewn across, straps over the shoulders
    for mid, w in ((0, 0.98), (pi, 1.02)):
        q.add(T.lay([[(mid + a, z) for a in np.linspace(-w * k, w * k, R(11, 7))] for z, k in ((19.9, 0.94), (21, 1), (25, 1), (28.6, 0.92), (31.2, 0.66))], lambda u, v: 1.15 + 0.35 * math.sin(pi * v) * math.sin(pi * u), 1.2, on(DARK, 0.7)))
        for i, z in enumerate((21.6, 23.4, 25.2, 27.0) if fine() else (22.5, 26.0)): q.add(T.lay([[(mid + a, zz) for a in np.linspace(-w * 0.92, w * 0.92, R(11, 6))] for zz in (z - 0.36, z + 0.36)], 1.62, 0.3, on(TANDK, 1.2)))
        if best():
            for z in (21.6, 23.4, 25.2, 27.0):
                for a in np.linspace(-0.78, 0.78, 7): q.add(T.lay([[(mid + a + d, zz) for d in (-0.02, 0.02)] for zz in (z - 0.4, z + 0.4)], 1.68, 0.2, on(DARK, 1.4)))
    for s in (-1, 1):
        q.add(T.lay([[(s * a, z) for a in np.linspace(0.92, 2.2, R(8, 5))] for z in (20.6, 22.0, 24.6)], 0.75, 0.8, on(MOSS, 0.9))); q.add(T.lay([[(s * a, z) for a in (1.2, 1.32)] for z in (20.8, 24.4)], 1.05, 0.4, on(TAN, 1.3)))
        p = [T.at(s * 0.62, 30.4, 1.0)[0], np.array([3.6, s * 5.3, 33.6]), np.array([0.0, s * 5.5, 34.5]), np.array([-3.6, s * 5.3, 33.5]), T.at(pi - s * 0.62, 30.4, 1.0)[0]]
        q.add(sweep(p, 1.45, 0.5, on(DARK, 0.9), 8, steps=9), box((0.2, s * 5.5, 35.0), (1.5, 1.25, 0.25), on(TAN, 1.4), 0.15))
        if fine(): q.add(T.put(buckle(1.0, 0.7, TAN, bias=1.8), s * 0.64, 29.6, 1.3))
    # collar, belt, holster, canteen, a knife
    q.add(loft([(33.0, 0.1, 4.6, 5.8), (34.4, 0.2, 4.0, 4.4), (36.6, 0.3, 3.9, 4.2), (36.7, 0.3, 3.2, 3.5), (35.0, 0.3, 3.1, 3.4)], MOSS, 22, False, False))
    q.add(T.round(16.7, 18.7, 0.7, on(TANDK, 1.0), 28, 2, thick=0.8)); q.add(Part().add(box((0, 0, 0), (0.4, 1.5, 1.15), on(BLACK, 1.8), 0.25), box((0.35, 0.2, 0), (0.25, 0.7, 0.7), on(GUN, 2.0), 0.15)).move(7.2, 0, 17.7))
    q.add(T.put(pouch(1.5, 0.9, 1.7, TAN, button=BLACK), 1.05, 16.9, 0.9), T.put(pouch(1.5, 0.9, 1.7, TAN, button=BLACK), -1.05, 16.9, 0.9), T.put(pouch(2.2, 1.2, 2.0, TANDK, button=BLACK), 2.45, 16.6, 0.8))
    h = Part().add(box((0, 0, 0), (1.5, 0.95, 2.8), on(BLACK, 1.2), 0.5), box((-0.5, 0, 3.0), (0.8, 0.6, 1.2), on(GUN, 1.4), 0.3), box((0.6, 0, 2.3), (1.6, 0.7, 0.7), on(GUN, 1.4), 0.25)); q.add(h.turn('y', 0.12).move(0.4, 9.2, 13.4))
    c = lathe([(-2.3, 1.2), (-2.0, 1.9), (1.6, 1.9), (2.2, 1.2), (2.4, 0.7), (3.2, 0.7), (3.3, 0.4)], on(MOSS, 1.1), 12).turn('y', -pi / 2).scale(0.75, 1, 1); q.add(T.put(c, -2.35, 16.0, 1.6), T.put(box((1.4, 0, 0), (0.15, 1.6, 0.4), on(TAN, 1.8)), -2.35, 16.0, 1.6))
    k = Part().add(box((0, 0, 1.4), (0.45, 0.62, 1.9), on(BLACK, 2.0), 0.25), box((0, 0, -1.2), (0.5, 0.75, 0.3), on(GUN, 2.2), 0.1), lathe([(0, 0.45), (2.0, 0.5), (2.4, 0.3)], on(TANDK, 2.1), 7).turn('y', pi / 2).move(0, 0, -1.4)); q.add(T.put(k, -0.78, 26.2, 2.0))
    return q, T


def pack(m, k, r):
    """The pack: its body, a lid, side pouches, straps, webbing."""
    q = Part().add(box((-3.6, 0, 0), (3.4 * k, 6.4 * k, 6.8 * k), m, 1.2, 2), box((-3.8, 0, 6.3 * k), (3.5 * k, 6.6 * k, 1.4), on(m.mix(LIGHT, 0.4), 0.3), 0.8), box((-3.6 - 3.5 * k, 0, -2.0 * k), (1.1, 4.4 * k, 3.4 * k), on(m.mix(MOSS, 0.6), 0.4), 0.7))
    for s in (-1, 1):
        q.add(box((-3.4, s * 6.9 * k, -1.4 * k), (2.0 * k, 1.2, 3.6 * k), on(m.mix(MOSS, 0.6), 0.3), 0.7), box((-3.7 - 3.45 * k, s * 2.9 * k, 3.2 * k), (0.3, 0.45, 3.4 * k), on(TAN, 0.9)), box((-3.9 - 3.45 * k, s * 2.9 * k, 2.0 * k), (0.4, 0.75, 0.6), on(BLACK, 1.2), 0.15))
    return q.move(-6.6, 0, 26.0)


def gear(r, base):
    T = On(base, WD[r]); q, c = Part(), Part(); wd = WD[r]
    if r == 0:
        # a thick plate, a throat guard open in front, a belt of shells over the shoulder
        q.add(T.lay([[(a, z) for a in np.linspace(-0.74, 0.74, 9)] for z in (25.2, 26.4, 29.4, 30.8)], lambda u, v: 2.5 + 0.4 * math.sin(pi * v), 1.3, on(DARK.mix(LIGHT, 0.15), 1.5))); c.add(T.lay([[(a, z) for a in np.linspace(-0.70, 0.70, 9)] for z in (29.2, 30.4)], lambda u, v: 2.9 + 0.4 * math.sin(pi * v), 0.4, on(TRIM, 2.0)))
        n = R(20, 10); rows = [[(0.1 + (x + 0.5 * math.cos(a)) * math.cos(a), y * math.sin(a), z + 0.8 * (1 - math.cos(a)) * h) for a in np.linspace(0.6, tau - 0.6, n)] for z, x, y, h in ((32.6, 6.6, 8.6, 0), (34.6, 6.2, 7.6, 0.4), (37.6, 6.8, 7.6, 1.0))]; q.add(surf(rows, DARK, 0.8, BLACK, mid=(0, 0, 35), wall=TANDK, walls='bs')); c.add(tube(np.array(rows[-1]) - np.array([0, 0, 0.3]), 0.36, on(TRIM, 0.8), 5))
        path = [(-1.02, 32.4), (-0.62, 29.4), (-0.1, 25.8), (0.5, 22.2), (0.95, 19.4)]; q.add(T.strap(path, 1.7, 2.1, on(TANDK, 1.9), n=11)); line = smooth_path([(a * 9, z, 0) for a, z in path], R(13, 7))
        for i, p in enumerate(line):
            t = line[min(i + 1, len(line) - 1)] - line[max(i - 1, 0)]; w = math.atan2(t[1], t[0]); s = lathe([(-1.5, 0.52), (0.7, 0.52), (0.85, 0.42), (1.6, 0.36), (2.1, 0.12)], on(BRASS, 2.6), 7).paint(lambda k, m: on(RED if k[0] > 0.8 else BRASS, 2.6)).turn('y', -pi / 2).turn('x', w + pi / 2 - pi); q.add(T.put(s, p[0] / 9, p[1], 2.7))
        k = pack(DARK.mix(OLIVE, 0.3), 1.12, r); q.add(k); q.add(lathe([(-6.8, 1.6), (-6.6, 2.6), (6.6, 2.6), (6.8, 1.6)], MOSS.mix(OLIVE, 0.5), 12).turn('z', pi / 2).move(-10.0, 0, 37.6)); c.add(*[lathe([(-0.6, 2.75), (0.6, 2.75)], on(TRIM, 0.6), 12, False, False).turn('z', pi / 2).move(-10.0, y, 37.6) for y in (-4, 4)])
        q.add(rod((-14.6, 5.0, 18.6), (-14.4, 5.0, 31), 0.45, LEATHER), plate([(-1.5, 0.4), (-1.6, -2.4), (0, -4.0), (1.6, -2.4), (1.5, 0.4)], 0.4, GUN).turn('z', pi).move(-14.9, 5.0, 20.0))
    elif r == 1:
        # the medic: white panels with a cross, scissors, a row of glowing vials, a white pack
        q.add(T.lay([[(a, z) for a in np.linspace(-0.44, 0.44, 7)] for z in (25.4, 27.6, 30.2)], lambda u, v: 1.95, 0.6, on(WHITE, 1.5))); c.add(T.put(cross(1.9, 0.4, on(TRIM, 2.2), 0.34), 0, 27.8, 1.95))
        for i in range(4): a = -0.45 + 0.3 * i; q.add(T.put(vial(on(lit(0.45, 1.0, 0.62), 2.4), 3.4, 0.72, BLACK), a, 24.8, 2.4))
        q.add(T.strap([(-0.62, 24.0), (0, 23.8), (0.62, 24.0)], 0.8, 2.6, on(TANDK, 2.8), n=7))
        q.add(T.put(Part().add(hoop((0, -0.6, 1.4), (1, 0, 0), 0.6, 0.17, on(STEEL, 2.4), 9), hoop((0, 0.6, 1.4), (1, 0, 0), 0.6, 0.17, on(STEEL, 2.4), 9), rod((0, -0.5, 0.8), (0, 0.35, -1.8), 0.16, on(STEEL, 2.4), 4), rod((0, 0.5, 0.8), (0, -0.35, -1.8), 0.16, on(STEEL, 2.4), 4)), 0.74, 27.6, 1.8))
        k = pack(WHITE.mix(TAN, 0.12), 0.98, r); q.add(k); c.add(cross(3.4, 0.5, on(TRIM, 1.2), 0.32).turn('z', pi).move(-14.5, 0, 25.4), cross(1.8, 0.4, on(TRIM, 1.0), 0.34).turn('y', -pi / 2).move(-10.4, 0, 33.6)); q.add(lathe([(-4.4, 1.0), (-4.2, 1.7), (4.2, 1.7), (4.4, 1.0)], WHITE, 10).turn('z', pi / 2).move(-10.4, 0, 18.0))
    else:
        # light and quick: a scarf, grenades, a small pack with a rope and a stripe
        for i, y in enumerate((-0.42, 0.0, 0.42)): q.add(T.put(Part().add(pouch(1.65, 0.95, 2.0, TAN, button=BLACK), box((2.4, 0, 1.5), (0.3, 0.45, 0.7), on(BLACK, 2.6), 0.15)), y, 22.4, 1.3))
        for a in (-0.74, 0.70):
            g = lathe([(-1.5, 0.7), (-1.1, 1.15), (0.6, 1.15), (1.0, 0.75), (1.5, 0.6), (1.6, 0.3)], on(MOSS, 2.2), 9).turn('y', -pi / 2); g.add(box((0.55, 0, 0.7), (0.2, 0.3, 1.2), on(STEEL, 2.6)), hoop((0, 0.9, 1.7), (1, 0, 0), 0.45, 0.13, on(STEEL, 2.6), 8)); q.add(T.put(g, a, 25.0 if a < 0 else 21.6, 2.2))
        k = pack(OLIVE.mix(MOSS, 0.3), 0.8, r).move(0.6, 0, 0.4); q.add(k); c.add(box((-13.5, 0, 28.0), (0.3, 1.0, 3.2), on(TRIM, 1.4), 0.1)); q.add(coil((-9.6, 0, 19.4), (0, 1, 0), 1.9, 0.5, ROPE, 5, 12, 0.95))
        w = Part()
        for i, (z, x, y, th) in enumerate(((33.6, 6.4, 7.6, 1.15), (34.8, 6.2, 6.9, 1.2), (36.0, 5.9, 6.2, 1.05))): w.add(tube([(0.4 + (x + 0.35 * math.sin(3 * a + i)) * math.cos(a), y * math.sin(a), z + 0.45 * math.sin(2 * a + 1.7 * i) - 0.8 * math.cos(a)) for a in ang(R(18, 10))], th, TRIM if i % 2 else TRIMDK.mix(TRIM, 0.6), 7, closed=True, flat=0.9))
        c.add(w, loose([(6.8, -2.6, 33.2), (8.4, -3.2, 30.6), (8.6, -3.4, 27.0)], 3.4, on(TRIM, 2.0), rows=5, notch=1.0, tip=0.7))
    return q, c


def quiver():
    """The Mender's Bow's: an olive tube with white panels and lit crosses, like the bow (weapon_soldier.py)."""
    shell_, od, gun, green = hx(0xe9eef0, 0.4), hx(0x59603f, 0.25), hx(0x2a3038, 0.6), lit(0.30, 1.0, 0.55)
    q = lathe([(0, 1.4), (0.4, 2.2), (15.5, 2.8), (16.2, 3.0), (16.4, 2.5), (15.0, 2.2)], od, 13, True, False); q.add(*[lathe([(x, 2.45 + 0.03 * x), (x + 0.2, 2.75 + 0.03 * x), (x + 1.0, 2.8 + 0.03 * x), (x + 1.2, 2.45 + 0.03 * x)], gun, 13, False, False) for x in (1.4, 13.6)])
    q.add(lathe([(4.6, 2.5), (4.8, 2.85), (11.4, 3.05), (11.6, 2.7)], shell_, 13, False, False)); q.add(*[cross(1.5, 0.3, green, 0.34).aim((8.1, 3.0 * math.cos(a), 3.0 * math.sin(a)), (0, math.cos(a), math.sin(a)), (1, 0, 0)) for a in ang(4)])
    for i, (y, z) in enumerate(((-1.0, 0.5), (0.9, 0.9), (0.2, -1.1), (-1.3, -0.8), (1.4, -0.5))):
        m = green.but(glow=False) if i % 2 == 0 else shell_; q.add(rod((9, y * 0.8, z * 0.8), (20.5 + 0.5 * i, y * 1.25, z * 1.25), 0.22, gun, 5))
        for a in (0, tau / 3, 2 * tau / 3): d = np.array([0, math.cos(a), math.sin(a)]); p = np.array([17.2 + 0.5 * i, y * 1.15, z * 1.15]); s = Part([p, p + d * 0.95 + (0.8, 0, 0), p + d * 0.95 + (3.0, 0, 0), p + (3.6, 0, 0)], [(0, 1, 2, 3), (3, 2, 1, 0)], m); q.add(s)
    return q.aim((-14.4, 3.6, 17.4), (-0.10, 0.24, 1.0), (1, 0, 0))


def pad(r):
    q, c = Part(), Part(); at = (0, 10.9 * WD[r], 32.0)
    if r == 0:
        for i, (k, z, y) in enumerate(((1.0, 0, 0), (0.94, -2.7, 1.2), (0.86, -5.2, 2.1))): q.add(shell(6.2 * k, 5.4 * k, 4.6 * k, DARK if i % 2 == 0 else MOSS, TANDK, z, y, -0.1, 18, 3.2).drop(lambda p, z=z, i=i: i and p[1] < 1.5))
        q.add(plate([(-3.6, -2.2), (3.6, -2.2), (3.2, 2.4), (-3.2, 2.4)], 0.8, on(DARK.mix(LIGHT, 0.25), 0.8), 0.4).warp(lambda x, y, z: (x - 0.05 * y * y, y, z)).turn('z', pi / 2).turn('x', 0.75).move(0, 4.9, 2.9)); c.add(tube(oval(0, 0, -0.55, 6.5, 5.7, sides(22, 12), 3.2), 0.45, on(TRIM, 0.6), 5, closed=True))
        for y in (-1, 1): q.add(stud((y * 2.4, 4.9 + 0.35, 2.9 + 0.35), (0, 0.72, 0.68), 0.5, STEEL, 1.6, up=(1, 0, 0)))
    elif r == 1:
        q.add(shell(5.0, 4.5, 3.8, OLIVE, MOSS, 0, 0, -0.2, 18, 2.6)); q.add(shell(3.9, 3.5, 3.4, on(WHITE, 0.5), TANDK, 0.7, 0.2, 0.05, 16, 2.4)); c.add(cross(1.9, 0.4, on(TRIM, 1.6), 0.34).aim((0, 1.4, 4.0), (0, 0.36, 0.93), (1, 0, 0)))
    else:
        q.add(shell(4.8, 4.2, 3.7, DARK, TANDK, 0, 0, -0.1, 18, 2.8)); c.add(sweep([(0, -3.0, 3.0), (0, 0.4, 4.0), (0, 3.2, 2.6), (0, 4.4, 0.2)], 0.95, 0.25, on(TRIM, 1.0), 6, steps=7, up=(1, 0, 0))); q.add(*[stud((x, 1.2, 3.3), (x * 0.1, 0.2, 1), 0.42, GUN, 1.0, up=(1, 0, 0)) for x in (-2.6, 2.6)])
    a = (0.34, 0.36, 0.42)[r]; return q.turn('x', -a).move(*at), c.turn('x', -a).move(*at)


def helmet(r):
    q, c = Part(), Part(); q.add(ball((0.2, 0, -1.8), (5.9, 5.5, 6.0), BLACK, 18, 11), ball((3.6, 0, -4.6), (2.9, 3.5, 2.2), on(DARK, 0.3), 14, 8))  # (a dark balaclava, its chin)
    for i in range(3 if fine() else 0): q.add(box((6.35 - 0.1 * i, 0, -4.0 - 0.75 * i), (0.25, 1.9 - 0.3 * i, 0.2), on(BLACK, 1.2)))
    # the shell: cut high over the ears, a brim, a cover sewn in panels, a rail and a bracket
    def cut(x, y, z): a = abs(math.atan2(y, x)); low = ss(0.7, 1.2, a) * (1 - ss(2.0, 2.5, a)) * 1.6 - ss(2.2, 2.9, a) * 2.0; k = 1 - ss(0.0, 5.0, z + 0.6); return x + (0.9 * k * math.cos(a) * (abs(a) < 0.9)), y, z + low * k
    d = shell(7.3, 6.9, 8.3, OLIVE, DARK, 0.4, 0, -0.10, 34, 2.1, 0.9, 9).warp(cut); H = On(d); q.add(camo(d.copy(), TONES, 3.0, 2.0) if fine() else d)
    q.add(H.line([(-2.9, 5.2), (-2.0, 5.6), (-1.0, 5.8), (0, 5.9), (1.0, 5.8), (2.0, 5.6), (2.9, 5.2)], 0.22, on(MOSS, 0.6), 0.05, 22, 4))
    q.add(Part().add(box((0, 0, 0), (0.6, 1.5, 1.7), on(GUN, 1.4), 0.25), box((0.6, 0, 0.2), (0.35, 0.75, 0.9), on(BLACK, 1.8), 0.15)).turn('y', -0.35).move(7.4, 0, 4.0))
    for s in (-1, 1):
        q.add(H.strap([(s * 1.0, 3.2), (s * 1.6, 3.7), (s * 2.2, 3.2)], 1.1, 0.35, on(GUN, 1.2), n=7)); cup = lathe([(-0.4, 2.6), (0.2, 2.9), (1.2, 2.8), (1.9, 2.1), (2.0, 1.2)], (GUN if r else DARK), 14).turn('z', s * pi / 2).move(-0.4, s * 5.6, -2.2); q.add(cup)
        c.add(lathe([(1.9, 1.7), (2.25, 1.5), (2.3, 0.8)], on(TRIM, 0.6), 12).turn('z', s * pi / 2).move(-0.4, s * 5.6, -2.2)); q.add(tube(smooth_path([(4.6, s * 4.8, -5.4), (1.6, s * 5.6, -2.6), (1.0, s * 6.4, 0.6)], R(6, 4)), 0.35, on(TANDK, 0.6), 5))
    q.add(tube(smooth_path([(0.6, 7.4, -3.4), (4.0, 7.0, -5.4), (6.8, 4.0, -5.8)], R(7, 4)), 0.26, on(BLACK, 1.0), 5), ball((7.0, 3.6, -5.8), (0.7, 0.9, 0.55), on(BLACK, 1.2), 8, 5))
    F = On(ball((0.4, 0, -1.4), (6.4, 6.0, 5.0), BLACK, 24, 14))
    if r < 2:  # the visor: dark glass in a frame, a bright line across
        q.add(F.lay([[(a, z) for a in np.linspace(-1.0, 1.0, R(15, 8))] for z in (-3.0, -1.4, 0.4)], lambda u, v: 0.55 + 0.45 * math.sin(pi * u), 0.7, hx(0x10161c, 1.0, bias=1.0))); q.add(F.lay([[(a, z) for a in np.linspace(-0.74, 0.74, R(13, 7))] for z in (-1.55, -0.95)], 1.05, 0.1, VISOR.but(bias=2.0)), F.lay([[(a, z) for a in np.linspace(-0.86, 0.86, R(13, 7))] for z in (-1.95, -0.55)], 1.02, 0.1, VISOR.but(bias=1.7, alpha=0.32)))
        e = [(a, -3.2) for a in np.linspace(-1.04, 1.04, 11)]; q.add(F.line(e, 0.36, on(GUN, 1.6), 0.75, 13, 5), F.line([(a, 0.55) for a, _ in e], 0.36, on(GUN, 1.6), 0.85, 13, 5))
    if r == 0:  # a ridge, plates over the ears and jaw
        c.add(tube(smooth_path([(7.4, 0, 5.4), (4.6, 0, 8.4), (0, 0, 9.5), (-4.6, 0, 8.2), (-7.2, 0, 4.6)], R(11, 6)), 0.85, on(TRIM, 1.2), 6, up=(0, 1, 0)))
        for s in (-1, 1): q.add(plate([(-3.0, 2.4), (-3.4, -1.0), (-1.4, -4.2), (2.8, -4.6), (4.2, -2.2), (3.0, 1.8)], 0.8, on(DARK.mix(LIGHT, 0.12), 0.8), 0.3).warp(lambda x, y, z: (x - 0.05 * y * y, y, z)).turn('z', pi / 2).move(0.4, 8.0, -1.6) if s > 0 else plate([(-3.0, 2.4), (-3.4, -1.0), (-1.4, -4.2), (2.8, -4.6), (4.2, -2.2), (3.0, 1.8)], 0.8, on(DARK.mix(LIGHT, 0.12), 0.8), 0.3).warp(lambda x, y, z: (x - 0.05 * y * y, y, z)).turn('z', pi / 2).move(0.4, 8.0, -1.6).mirror())
        g = Part().add(plate([(-3.0, 1.0), (-2.2, -2.0), (0, -2.8), (2.2, -2.0), (3.0, 1.0)], 0.8, on(DARK, 1.0), 0.3).warp(lambda x, y, z: (x - 0.13 * y * y, y, z)).move(7.4, 0, -4.4)); q.add(g, *[box((7.5, y, -4.8), (0.15, 0.22, 0.8), on(BLACK, 1.8)) for y in (-1.2, 0, 1.2)])
    elif r == 1:  # the medic's white cap with a cross on each face
        for a, z in ((0, 3.6), (pi, 3.4), (1.57, 5.6), (-1.57, 5.6)):
            if a: q.add(H.put(disc(1.9, 0.25, on(WHITE, 1.4), 14), a, z, 0.05, False)); c.add(H.put(cross(1.35, 0.25, on(TRIM, 1.9), 0.34), a, z, 0.25, False))
        q.add(H.lay([[(a, z) for a in np.linspace(0, tau, R(28, 14))] for z in (1.5, 2.6)], 0.25, 0.4, on(WHITE, 0.7))); c.add(cross(2.0, 0.35, on(TRIM, 1.6), 0.34).turn('y', -pi / 2).move(-0.2, 0, 8.7))
    else:  # night vision: a bar on the bracket, two long lenses
        q.add(box((7.6, 0, 2.2), (0.9, 1.0, 1.4), on(GUN, 1.6), 0.3), box((8.2, 0, 0.6), (0.7, 3.2, 0.6), on(BLACK, 1.7), 0.25))
        for s in (-1, 1): q.add(lathe([(-2.0, 1.5), (-1.7, 1.75), (0.6, 1.75), (0.8, 1.5), (2.4, 1.55), (2.6, 1.95), (3.5, 1.95), (3.6, 1.5), (3.2, 1.45)], on(GUN, 1.8), 14, True, False).move(6.4, s * 2.35, -1.2), lathe([(3.3, 1.5), (3.62, 1.0), (3.75, 0.02)], VISOR.but(bias=2.6), 12, False, False).move(6.4, s * 2.35, -1.2), hoop((8.3, s * 2.35, -1.2), (1, 0, 0), 1.7, 0.2, on(TANDK, 2.2), 12, 4))
        q.add(H.lay([[(a, z) for a in np.linspace(0, tau, R(28, 14))] for z in (1.6, 2.7)], 0.25, 0.4, on(TANDK, 0.7)))
    return q.move(0.9, 0, 40.6), c.move(0.9, 0, 40.6)


def limbs():
    a = camo(arm(OLIVE, fold=0.3), TONES, 3.0, 4.0); a.add(lathe([(-2.7, 2.2), (-2.6, 3.0), (-1.6, 3.4), (0, 3.5), (1.6, 3.35), (2.6, 2.9), (2.7, 2.3)], on(DARK, 0.4), 12, False, False).drop(lambda p: p[2] < -0.6).move(12), box((12, 0, 3.7), (1.5, 1.7, 0.5), on(BLACK, 0.8), 0.4))
    for x in (9.9, 14.1): a.add(lathe([(x - 0.35, 2.7), (x - 0.35, 3.25), (x + 0.35, 3.25), (x + 0.35, 2.7)], on(TANDK, 0.6), 12, False, False))
    a.add(cuff(20.4, 23.0, 2.85, 2.7, BLACK), lathe([(19.0, 2.5), (19.0, 3.0), (19.8, 3.0), (19.8, 2.5)], on(TANDK, 0.4), 12, False, False), box((19.4, 2.7, 0.8), (0.75, 0.5, 0.9), on(GUN, 0.9), 0.2), box((19.4, 3.2, 0.8), (0.5, 0.1, 0.6), VISOR.but(bias=1.4)))
    th = camo(lathe([(-2.8, 2.6), (-1.2, 3.9), (1.6, 4.1), (4.4, 3.7), (7.0, 3.2), (8.4, 2.4)], OLIVE, 14), TONES, 3.0, 5.0); th.add(box((2.8, 3.7, 0.2), (2.3, 0.75, 2.0), on(OLIVE.mix(MOSS, 0.5), 0.6), 0.4), box((1.2, 4.0, 0.2), (0.7, 0.7, 2.15), on(MOSS, 0.8), 0.3))
    sh = camo(lathe([(-1.8, 2.5), (-0.4, 3.3), (2.4, 3.3), (4.4, 3.2), (5.2, 3.5), (5.7, 2.8)], OLIVE, 13), TONES, 3.0, 6.0); sh.add(lathe([(4.6, 2.4), (4.7, 2.95), (6.6, 2.75), (8.6, 2.6)], hx(0x2e2a24, 0.35), 13, False, True))
    sh.add(shell(3.0, 2.7, 1.9, on(DARK, 0.7), BLACK, 2.4, 0, 0.0, 14, 2.8).turn('y', -pi / 2).move(-0.2, 0, 0), *[lathe([(x - 0.3, 2.9), (x - 0.3, 3.55), (x + 0.3, 3.55), (x + 0.3, 2.9)], on(TANDK, 0.4), 12, False, False) for x in (-1.6, 1.9)])
    f = shoe(hx(0x37322a, 0.35), BLACK, [(-3.6, 1.3, 2.6), (-3.3, 2.0, 4.0), (-2.0, 2.4, 5.0), (0.0, 2.45, 5.0), (1.6, 2.5, 3.8), (3.4, 2.65, 2.9), (5.2, 2.6, 2.5), (6.7, 2.0, 2.0), (7.4, 1.0, 1.3)])
    if fine(): f.add(*[box((0.4 + 1.0 * i, 0, 2.1 - 0.85 * i), (0.2, 1.3, 0.18), on(TAN, 0.9)).turn('y', 0) for i in range(4)])
    return dict(arm=(a, bent()), fist=fist(BLACK, TAN, TANDK), thigh=th, shin=sh, foot=f)


def parts():
    b, T = body(); d = dict(body=(b, up_from()), quiver=(quiver(), up_from()), **limbs())
    for r in range(3):
        g, c = gear(r, T.part); h, hc = helmet(r); p, pc = pad(r); around = b.copy().scale(1, WD[r], 1)
        d['gear%d' % r] = (g, up_from(), around); d['trim%d' % r] = (c, up_from(), around); d['head%d' % r] = h; d['headT%d' % r] = (hc, None, h); d['pad%d' % r] = p; d['padT%d' % r] = (pc, None, p)
    rb = Part().add(*[streamer([(-7.0, s * 2.2, 4.2), (-11.5, s * 3.4, 2.4), (-16.5, s * 4.6, -1.0), (-21.0, s * 5.2, -6.0)], 2.2, TRIM if s > 0 else TRIMDK.mix(TRIM, 0.5), 9, 0.5, notch=1.2) for s in (-1, 1)], ball((-7.3, 0, 4.0), (0.9, 2.4, 1.0), TRIM, 9, 6)); d['streamT2'] = (rb.move(0.9, 0, 40.6), far_along((-6, 0, 44.6), (-20, 0, 35)))
    return d

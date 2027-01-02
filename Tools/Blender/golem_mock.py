"""The Blood Golem's two reworks to pick from (mockups: Tools/Preview/golemmock.sh): the giant that stands up out of its own pool, and the brute in plates of dried blood.
`Tools/Blender/.venv/bin/python golem_mock.py ../../Assets/Resources/Models [GolemGiant GolemBrute]`

  GolemGiant   body (from the pool up), head, heart (round its middle): where they stand; upper, fore (17 long each), fist (from the wrist): along x; drop
  GolemBrute   body, head, heart: where they stand; upper, fore (15 each), thigh, shin (11 each): along x; foot (ankle 4 up); cleaver, maul (from the wrist); plate (on its skin, z out); shard"""
from stones import *

M = rgb(0.50, 0.022, 0.06); DK = rgb(0.12, 0.004, 0.02); HI = rgb(0.72, 0.07, 0.11); CLOT = rgb(0.26, 0.022, 0.055, 0.45); GLOW = lit(1.0, 0.42, 0.40); HOT = lit(1.0, 0.80, 0.74)
BONE = rgb(0.93, 0.87, 0.74, 0.35); BONEDK = rgb(0.50, 0.30, 0.25, 0.3)


def heart__(s):
    lo, h = heart_(lighter(M, 0.16), DK, rgb(1.0, 0.72, 0.76), DK, s); return lo.add(h).move(0, 0, -14 * s).add(ball((0, 0, 0), (12.6 * s, 15.6 * s, 17 * s), on(lit(1.0, 0.40, 0.42, 0.22), 0.2), 12, 7))


def giant():
    """Waist up out of a whirl of blood: a barrel of a chest with bare ribs over its heart, a horned skull for a face, arms as thick as a man."""
    prims = [((0, 0, 0), (0, 0, 9), 19, 12.5), ((0, 0, 9), (0, 0, 20), 12.5, 12), ((0, 0, 29), (12.5, 18.5, 11.5)), ((4.5, 8.4, 33), (8, 9.4, 7)), ((4.5, -8.4, 33), (8, 9.4, 7)), ((-5, 9, 37), (8, 9.4, 7)), ((-5, -9, 37), (8, 9.4, 7)), ((-1, 20.5, 35.5), (9.4, 8.6, 8.8)), ((-1, -20.5, 35.5), (9.4, 8.6, 8.8)), ((-1, 0, 40), (7.5, 9.5, 5.6)), ((4, 4.4, 21), (6.4, 5, 3.6)), ((4, -4.4, 21), (6.4, 5, 3.6))]
    whirl = []
    for i in range(7):  # the pool dragged up into its waist
        a = i * tau / 7; P = [np.array([r * math.cos(a + k), r * math.sin(a + k), z]) for k, r, z in ((0, 27, 0.6), (0.55, 20, 3.0), (1.1, 15, 8.0), (1.7, 12.6, 14.5), (2.2, 11.4, 20))]; whirl += [(P[j], P[j + 1], (3.4, 3.4, 2.9, 2.0)[j], (3.4, 2.9, 2.0, 0.9)[j]) for j in range(4)]
    drips = [((x, y, z), (x * 1.03, y * 1.03, z - l), r, r * 0.5) for x, y, z, l, r in ((9, 13, 28, 9, 1.5), (9.5, -14, 29, 11, 1.6), (0, 27, 33, 9, 1.5), (0, -27.5, 33, 8, 1.5), (-10, 9, 31, 11, 1.7), (-10, -8, 30, 9, 1.6))]
    b = goo(prims + whirl + (drips if not far() else []), wet(M, DK, HI, 0, 47), 1.9, 1.5, run=0.5); b = b.warp(lambda x, y, z: (x, y, max(0.0, z))).drop(lambda c: c[2] < 0.03)
    T = b.tree(); p, n = touch(T, (120, 0, 30.5), (0, 0, 30.5))
    b.add(ball(p + np.array([-2.2, 0, 0]), (4.0, 8.0, 8.4), on(rgb(0.07, 0.0, 0.01, 0.4), 0.6), 16, 9))
    for s in (-1, 1):  # its ribs, and the bone they hang on
        for i, (z, l, w) in enumerate(((38.0, 11.5, 1.55), (33.8, 13, 1.7), (29.4, 12.6, 1.65), (25.2, 10.6, 1.45))):
            a, _ = touch(T, (90, s * l * 1.05, z + 1.5), (0, s * l * 0.9, z + 1.5)); m, _ = touch(T, (120, s * l * 0.55, z + 0.4), (0, s * l * 0.5, z + 0.4)); b.add(horn([a - (1.6, 0, 0), a + (1.0, 0, 0.4), m + (2.6, 0, 0), (p[0] + 2.6, s * 1.9, z - 1.2)], w, BONE, lighter(BONE, 0.2), 8, 9))
    if not far():
        for i in range(6):  # a spine standing out of its back
            z = 17 + i * 5.0; h, k = touch(T, (-120, 0, z), (0, 0, z)); b.add(horn([h + (2, 0, 0), h + np.array([-3.4, 0, 1.6]), h + np.array([-6.4 - 2.2 * math.sin(i * 0.62), 0, 5.4 + 1.6 * math.sin(i * 0.62)])], 2.2, BONEDK.mix(BONE, 0.6), BONE, 7, 7))
        for s in (-1, 1):  # bones of whoever it was, grown out of its shoulders
            for i, (y, x, l, lean) in enumerate(((24, 2, 11, 0.5), (21, -4, 14, 0.15), (16, -7, 10, -0.1))): h, k = touch(T, (x, s * y, 120), (x, s * y, 20)); b.add(horn([h - (0, 0, 2), h + np.array([-0.5, s * lean * l * 0.5, l * 0.45]), h + np.array([1.4, s * lean * l * 0.9, l])], 2.1, BONEDK.mix(BONE, 0.45), BONE, 7, 7))
        for i, (a0, l) in enumerate(((0.7, 12), (2.4, 12), (3.7, 9), (5.6, 9))): c, s = math.cos(a0), math.sin(a0); b.add(trace(T, [(0, c * 9, 30.5 + s * 9), (0, c * (9 + l * 0.5) + s, 30.5 + s * (9 + l * 0.5) - c), (0, c * (9 + l), 30.5 + s * (9 + l))], GLOW, 0.6, (1, 0, 0), 10, 1.0, 0.14))
    hd = goo([((4.0, 0, 46.5), (6.6, 7.0, 6.4)), ((-0.5, 0, 44.0), (6, 7.4, 5.6)), ((8, 0, 41), (4, 5, 3))], wet(M, DK, HI, 38, 54), 1.3, 1.0)
    hd.add(ball((8.2, 0, 47.6), (5.2, 6.0, 5.8), BONE, 16, 10).warp(lambda x, y, z: (x, y * (1 - 0.06 * max(0, 46 - z)), z)), ball((11.2, 0, 42.6), (3.0, 3.9, 3.0), BONE, 12, 7), ball((13.4, 0, 44.9), (1.0, 0.95, 1.3), on(BLACK, 0.8), 7, 5))
    for s in (-1, 1):
        hd.add(ball((12.2, s * 2.7, 47.6), (1.7, 1.95, 1.7), on(rgb(0.07, 0.0, 0.01), 0.7), 10, 7), ball((13.1, s * 2.7, 47.5), (1.0, 1.25, 1.05), shine(rgb(1.0, 0.30, 0.26), 1, 1.8), 9, 6), horn([(5.0, s * 5.0, 50.5), (3.4, s * 10.5, 53.5), (5.2, s * 13.6, 59.0), (10.0, s * 12.8, 63.0)], 2.5, BONEDK.mix(BONE, 0.35), BONE, 9, 11, 4, BONEDK))
        if fine(): hd.add(horn([(10.6, s * 4.9, 50.4), (13.0, s * 3.0, 50.2), (13.9, s * 0.9, 49.0)], 0.9, BONE, None, 6, 6))
    if fine(): hd.add(*[claw([(13.2, y, 41.6), (13.9, y, 40.2), (13.4, y, 38.6)], 0.62, lighter(BONE, 0.25), n=5, steps=4) for y in (-2.7, -1.4, 0, 1.4, 2.7)])
    U = wet(M, DK, HI, -9, 9)
    up = goo([((0, 0, 0), (9, 0, 0.8), 7.6, 6.4), ((9, 0, 0.8), (17, 0, 0), 6.4, 6.0), ((6, 2.6, 2.6), 5.6)] + ([((9, 0, -4), (9, 0, -11), 1.5, 0.8), ((9, 0, -11.4), 1.5)] if not far() else []), U, 1.6, 1.5, run=0.45)
    fo = goo([((0, 0, 0), (9, 0, 0.4), 6.2, 8.0), ((9, 0, 0.4), (17, 0, 0), 8.0, 7.2), ((6, -2, 3.4), 5.8)] + ([((7, 1, -5), (7, 1, -12), 1.6, 0.8), ((7, 1, -12.4), 1.6), ((14, -1, -5), (14, -1, -11), 1.3, 0.7)] if not far() else []), U, 1.6, 1.5, run=0.45)
    if not far(): fo.add(*[horn([(x, 0, 5.6), (x - 1.0, 0, 9.4), (x - 4.2, 0, 12.6)], 1.9, BONEDK.mix(BONE, 0.45), BONE, 7, 7) for x in (4.0, 9.0, 14.0)])
    fi = goo([((4.0, 0, 0), (8.8, 9.2, 8.2)), ((10.0, -5.8, 2.4), (4.4, 3.2, 4.1)), ((10.9, -0.2, 2.9), (4.5, 3.2, 4.2)), ((10.0, 5.4, 2.4), (4.4, 3.2, 4.1)), ((9.0, -5.2, -4.2), (3.9, 3.0, 3.3)), ((9.6, 0, -4.4), (4.0, 3.0, 3.3)), ((9.0, 5.0, -4.2), (3.9, 3.0, 3.3)), ((4.0, 9.0, -2.0), (4.8, 3.2, 3.4))], U, 1.5, 0.7)
    fi.add(*[horn([(11.4, y, 5.2), (13.8, y * 1.04, 7.6), (17.4, y * 1.08, 8.0)], 1.8, BONEDK.mix(BONE, 0.55), BONE, 7, 6) for y in (-5.6, -0.2, 5.2)])
    return dict(body=b, head=hd, heart=heart__(0.46), upper=up, fore=fo, fist=fi, drop=goo([((0, 0, 0), 1.8), ((0, 0, 0.6), (0, 0, 4.2), 1.2, 0.15)], wet(M, DK, HI, -3, 3), 0.7, 0.4))


def brute():
    """Lean wet muscle hunched under plates of blood dried to glass: a cleaver grown out of one arm, a spiked maul out of the other."""
    gar = rgb(0.34, 0.018, 0.05, 0.75); mid = rgb(0.52, 0.03, 0.075, 0.75); edge = rgb(0.98, 0.34, 0.36, 0.7); flesh = lambda z0, z1: wet(rgb(0.36, 0.02, 0.05), rgb(0.10, 0.004, 0.015), rgb(0.62, 0.06, 0.10), z0, z1)
    b = goo([((2, 0, 31), (10.5, 13.5, 9.5)), ((-1, 0, 20), (7, 8.4, 7)), ((5, 7, 34), (7, 7.6, 6)), ((5, -7, 34), (7, 7.6, 6)), ((-4, 7.5, 37), (7.6, 8, 6.4)), ((-4, -7.5, 37), (7.6, 8, 6.4)), ((0, 17, 36), (7.2, 7, 7)), ((0, -17, 36), (7.2, 7, 7)), ((-1, 7.5, 16), 6), ((-1, -7.5, 16), 6)], flesh(12, 44), 1.7, 1.5, run=0.55)
    T = b.tree(); p, _ = touch(T, (120, 0, 31), (0, 0, 31)); b.add(ball(p + np.array([-1.8, 0, 0]), (3.4, 6.0, 6.6), on(rgb(0.07, 0, 0.01, 0.4), 0.6), 14, 8), hoop(p + np.array([0.2, 0, 0]), (1, 0, 0), 6.2, 1.1, on(mid, 0.8), 18, 5, ry=6.8))
    if not far():
        for i, (a0, l) in enumerate(((0.35, 11), (1.25, 7), (1.9, 7), (2.8, 11), (3.8, 9), (4.7, 10), (5.6, 9))): c, s = math.cos(a0), math.sin(a0); b.add(trace(T, [(0, c * 7, 31 + s * 7.4), (0, c * (7 + l * 0.5) + 1.4 * s, 31 + s * (7.4 + l * 0.5) - 1.4 * c), (0, c * (7 + l), 31 + s * (7.4 + l))], GLOW, 0.62, (1, 0, 0), 10, 1.0, 0.14))
        for i in range(5):  # spikes down its back
            z = 24 + i * 4.2; h, k = touch(T, (-120, 0, z), (0, 0, z)); b.add(spire(h, k + np.array([-0.3, 0, 0.8]), 8 + 4 * math.sin(i * 0.75), 2.6, gar, edge, 60 + i))
    hd = goo([((8.5, 0, 42), (5.4, 5.6, 5.0)), ((4, 0, 39), (6, 6.6, 5))], flesh(34, 48), 1.3, 1.0)
    hd.add(edged(rock((9.6, 0, 44.6), (6.0, 6.2, 4.4), gar, 5, 30, 0.10, 0.22, mid, p=2.4), 0.3, edge, 30), *[edged(rock((9.4, s * 4.2, 39.2), (4.6, 2.2, 3.4), gar, 8 + s, 20, 0.10, 0.2, mid, p=2.2), 0.24, edge, 30) for s in (-1, 1)])
    for s in (-1, 1): hd.add(ball((13.6, s * 2.5, 41.9), (1.5, 2.2, 1.0), on(BLACK, 0.8), 9, 6), ball((14.3, s * 2.5, 41.9), (0.9, 1.7, 0.62), shine(rgb(1.0, 0.62, 0.50), 1, 1.8), 9, 6))
    for i, (y, l, o) in enumerate(((-5.2, 9, -0.75), (-2.8, 12, -0.3), (0, 15, 0), (2.8, 12, 0.3), (5.2, 9, 0.75))): hd.add(spire((7.0 - abs(y) * 0.35, y, 47.2 - abs(y) * 0.3), (-0.45, o, 1.0), l, 2.2, gar, edge, 30 + i))  # its crown
    lb = lambda a, b_, r0, r1, r2: goo([((0, 0, 0), (a, 0, 0.5), r0, r1), ((a, 0, 0.5), (b_, 0, 0), r1, r2)], flesh(-7, 7), 1.5, 1.2, run=0.45)
    up, fo, th, sh = lb(8, 15, 5.4, 5.0, 4.4), lb(7, 15, 4.6, 5.8, 4.6), lb(5, 11, 6.2, 5.6, 4.6), lb(4, 11, 4.6, 5.0, 3.6)
    def shell(q, at): q.add(*[edged(rock(c, r, gar, sd, 24, 0.12, 0.22, mid, p=2.6), 0.28, edge, 30) for c, r, sd in at]); return q
    shell(up, [((6, 0, 3.6), (6.0, 4.6, 2.8), 11)]); shell(fo, [((5, 0, 4.0), (5.4, 5.0, 2.8), 13), ((11.4, 0, 4.0), (4.0, 4.4, 2.4), 14)]); shell(th, [((5, 0, 4.4), (5.0, 4.8, 2.6), 15)]); shell(sh, [((1.0, 0, 3.6), (3.4, 3.6, 2.6), 16), ((6.6, 0, 3.4), (4.2, 3.6, 2.2), 17)])
    ft = goo([((2.0, 0, 2.2), (6.4, 4.8, 3.2)), ((0, 0, 3.6), 3.8)], flesh(-3, 8), 1.4, 1.0).warp(lambda x, y, z: (x, y, max(0.0, z))).drop(lambda c: c[2] < 0.02); ft.add(*[spire((6.6, y, 1.6), (1, y * 0.06, -0.14), 5.6, 1.9, gar, edge, 70 + int(y)) for y in (-3, 0, 3)])
    # the cleaver: a slab of dried blood, ground to a lit edge on -z (down the way it swings), its back toothed
    st = [(0, 2.0, -2.4), (6, 4.6, -6.0), (14, 6.2, -9.6), (26, 7.4, -12.4), (38, 6.6, -12.0), (46, 1.5, -8.8), (50, -4.6, -5.6)]; rows = [np.array([(x, 0, a), (x, 2.3 * k, a * 0.5), (x, 2.5 * k, b_ * 0.35), (x, 0.12, b_), (x, -0.12, b_), (x, -2.5 * k, b_ * 0.35), (x, -2.3 * k, a * 0.5)], float) for (x, a, b_), k in zip(st, (1.1, 1.15, 1.1, 1.0, 0.85, 0.55, 0.1))]
    cl = solid_out(skin(rows, mid)); cl.m = [lit(1.0, 0.46, 0.42) if i % 7 in (3,) else (gar if i % 7 in (0, 1, 5, 6) else mid) for i in range(len(cl.f))]; cl.add(goo([((0, 0, 0), 5.0), ((3, 0, -1), (5.0, 4.0, 4.6)), ((7, 0, -1), (4.4, 2.8, 4.2))], flesh(-7, 7), 1.4, 1.0), *[spire((x, 0, h - 0.6), (-0.55, 0, 1.0), l, 1.7, gar, edge, 40 + i) for i, (x, h, l) in enumerate(((9, 5.0, 5), (17, 6.4, 6.5), (26, 7.2, 7), (35, 6.6, 5.5)))])
    cl.add(*[tube([(8, s * 2.72, -2.6), (18, s * 2.70, -3.6), (29, s * 2.5, -4.4), (40, s * 1.9, -4.6)], [0.3, 0.8, 0.7, 0.15], on(GLOW, 1.2), 4, up=(0, 1, 0), flat=0.5) for s in (-1, 1)])
    ml = edged(rock((9, 0, 0), (10.5, 9.4, 9.0), gar, 21, 34, 0.10, 0.26, mid, p=2.4), 0.34, edge, 28); MT = ml.tree(); ml.add(goo([((0, 0, 0), 4.8)], flesh(-6, 6), 1.4, 0.8))
    for i, d in enumerate(((1, 0, 0), (0.75, 0.72, 0.1), (0.75, -0.72, 0.1), (0.6, 0, 0.85), (0.6, 0.1, -0.85), (0, 0.92, 0.5), (0, -0.92, 0.5), (0, 0.8, -0.65), (0, -0.8, -0.65), (-0.1, 0, 1))): h, k = touch(MT, np.array([9, 0, 0]) + unit(d) * 60, (9, 0, 0)); ml.add(spire(h - unit(d) * 0.6, d, 7.5, 2.5, mid, edge, 50 + i))
    pl = edged(rock((0, 0, 0.6), (5.2, 6.0, 2.3), gar, 33, 28, 0.12, 0.24, mid, p=2.7), 0.34, edge, 28); pl.add(spire((-1.6, 0, 2.2), (-0.7, 0, 1.0), 6.4, 1.9, mid, edge, 35))
    sd = edged(rock((0, 0, 0), (4.6, 2.8, 1.5), gar, 37, 16, 0.2, 0.2, mid, p=2.0), 0.26, edge, 26)
    return dict(body=b, head=hd, heart=heart__(0.34), upper=up, fore=fo, thigh=th, shin=sh, foot=ft, cleaver=cl, maul=ml, plate=pl, shard=sd)


W2 = lambda g: (lambda out, name: write_model(out, name, g, free=PIECES + ('cleaver', 'maul', 'plate', 'heart')))
if __name__ == '__main__': main(dict(GolemGiant=W2(giant), GolemBrute=W2(brute)))

"""MOCKUP: the spirit of Sacrificial Ritual's new look that wasn't picked (Docs/SacrificialRitualRework.md), for Tools/Preview/ShotSacMock.cs; not in the game.

  python rite_looks.py <folder>      QUICK=1: only the finest level
RiteFiend:  body, head (where they stand, afloat: its tail's tip at the floor); upper, fore (15 and 16 along x, z the way it bends), claw (a left hand, palm down, along x);
            wingA, wingB (AbWing, 46 long)"""
from rite import *
from beasts import skinwing

PIECES = ('upper', 'fore', 'claw', 'wingA', 'wingB')


def fiend():
    SK = rgb(0.30, 0.010, 0.034, 0.75); SKDK = rgb(0.055, 0.001, 0.010, 0.6); SKHI = rgb(0.70, 0.045, 0.08, 0.85); sk = lambda a, b: wet(SK, SKDK, SKHI, a, b, 0.75)
    prims = [((2.0, 0, 33), (7.0, 10.0, 7.4)), ((4.6, 5.0, 34.6), (4.8, 5.8, 4.6)), ((4.6, -5.0, 34.6), (4.8, 5.8, 4.6)), ((1.0, 10.8, 37.6), (5.2, 4.8, 4.8)), ((1.0, -10.8, 37.6), (5.2, 4.8, 4.8)), ((-2.0, 0, 38.4), (4.4, 7.0, 4.0)), ((2.0, 0, 28), (-0.6, 0, 20), 5.6, 4.6), ((-0.6, 0, 20), (-5.0, 0, 11), 4.6, 3.2), ((-5.0, 0, 11), (-13.0, 2.0, 5.0), 3.2, 1.9), ((-13.0, 2.0, 5.0), (-21.0, -2.0, 4.0), 1.9, 0.5),
             ((3.4, 2.6, 25.4), (2.6, 2.6, 2.2)), ((3.4, -2.6, 25.4), (2.6, 2.6, 2.2)), ((2.6, 2.4, 21.6), (2.4, 2.4, 2.0)), ((2.6, -2.4, 21.6), (2.4, 2.4, 2.0)), ((3.4, 0, 39), (7.6, 0, 43.5), 3.2, 2.8)]
    for i, (a, l, r) in enumerate(((1.9, 11, 1.7), (-1.9, 13, 1.6), (2.6, 15, 1.9), (-2.7, 12, 1.8), (0.9, 8, 1.3), (-0.9, 9, 1.3))): p = np.array([-2.0 + 4.0 * math.cos(a), 4.0 * math.sin(a), 19.0]); prims += [(p, p + np.array([-4.0, 1.6 * math.sin(a), -l * 0.55]), r, r * 0.8), (p + np.array([-4.0, 1.6 * math.sin(a), -l * 0.55]), p + np.array([-10.5, 2.6 * math.sin(a), -l]), r * 0.8, 0.25)]
    b = goo(prims, sk(2, 46), 1.25, 1.2, run=0.28); T = b.tree()
    for way in (1, -1):  # where its heart was: torn clean through
        p, n = touch(T, (60 * way, 0, 33.4), (0, 0, 33.4)); p = np.asarray(p); b.add(ball(p - (1.5 * way, 0, 0), (2.9, 4.4, 5.0), on(rgb(0.03, 0.0, 0.004, 0.3), 0.7), 15, 9), ball(p - (2.4 * way, 0, 0), (2.7, 2.2, 2.7), lit(1.0, 0.24, 0.16, bias=1.6), 10, 7))
        if not far():
            for i in range(9 if way > 0 else 6): a = i * tau / (9 if way > 0 else 6) + 0.3; e = np.array([0, math.cos(a), math.sin(a)]); h, _ = touch(T, (60 * way, e[1] * 5.0, 33.4 + e[2] * 5.6), (0, e[1] * 5.0, 33.4 + e[2] * 5.6)); b.add(horn([np.asarray(h) - (0.8 * way, 0, 0), np.asarray(h) + np.array([2.6 * way, e[1] * 0.6, e[2] * 0.6]), np.asarray(h) + np.array([(4.6 + 1.4 * (i % 2)) * way, -e[1] * 1.2, -e[2] * 1.2])], 1.0, SKHI, IVORY, 6, 7))
    if not far():
        for s in (-1, 1):  # what still glows in it
            for pts in ([(4, 31), (7.5, 29), (9.5, 32)], [(4.4, 36), (8.0, 38.6), (12.4, 37.4)], [(2.6, 28), (3.2, 24.5), (1.4, 20.5)], [(0.8, 27.6), (1.0, 23), (0.4, 17)]): b.add(trace(T, [(0, s * y, z) for y, z in pts], lit(1.0, 0.25, 0.16), 0.42, (1, 0, 0), 12, 1.0, 0.14))
        for i in range(7): z = 16 + 3.6 * i; h, k = touch(T, (-60, 0, z), (0, 0, z)); h = np.asarray(h); b.add(horn([h + (1.4, 0, 0), h + np.array([-2.8, 0, 1.4]), h + np.array([-5.0 - 2.0 * math.sin(i * 0.5), 0, 4.6])], 1.5, SKDK.mix(IVORY, 0.35), IVORY, 6, 7))
    hd = goo([((8.0, 0, 46.4), (5.4, 4.6, 4.6)), ((11.6, 0, 44.6), (3.6, 3.0, 2.8)), ((9.4, 0, 42.2), (3.6, 2.6, 2.0)), ((9.5, 3.0, 47.6), (2.6, 1.8, 1.6)), ((9.5, -3.0, 47.6), (2.6, 1.8, 1.6))], sk(40, 51), 0.95, 0.7)
    for s in (-1, 1):
        hd.add(horn([(6.6, s * 3.2, 49.0), (3.0, s * 7.4, 54.5), (-5.0, s * 10.5, 58.5), (-13.0, s * 8.5, 64.0)], 2.3, SKDK.mix(IVORY, 0.12), IVORY, 9, 13, 7, SKDK), horn([(8.5, s * 2.2, 50.2), (8.0, s * 3.8, 54.0), (4.4, s * 4.8, 57.5)], 1.3, SKDK.mix(IVORY, 0.2), IVORY, 7, 8), shapes.claw([(7.0, s * 4.2, 44.0), (3.4, s * 7.6, 45.4), (-1.6, s * 10.2, 47.6)], 1.5, SKHI, n=7))
        hd.add(tube([(13.6, s * 0.9, 45.9), (12.9, s * 2.3, 46.7), (11.2, s * 3.7, 47.7)], [0.35, 0.85, 0.25], on(lit(1.0, 0.46, 0.30), 1.8), 6))
        if fine(): hd.add(*[claw([(13.9 - 0.9 * i, s * (0.7 + 0.75 * i), 43.4), (14.3 - 0.9 * i, s * (0.75 + 0.8 * i), 42.2), (14.0 - 0.9 * i, s * (0.7 + 0.75 * i), 40.8 + 0.5 * i)], 0.42, IVORY, n=5, steps=4) for i in range(3)])
    lim = lambda a, b_: wet(SK, SKDK, SKHI, a, b_, 0.75)
    up = goo([((0, 0, 0), (7, 0, 0.6), 4.3, 3.9), ((7, 0, 0.6), (15, 0, 0), 3.9, 2.9), ((4.5, 1.4, 1.6), 3.6)], lim(-5, 6), 1.1, 0.9, run=0.2)
    fo = goo([((0, 0, 0), (5, 0, 0.4), 3.0, 3.7), ((5, 0, 0.4), (16, 0, 0), 3.7, 2.1)], lim(-4, 5), 1.0, 0.8, run=0.2).add(*[horn([(x, 0, 2.4), (x - 1.6, 0, 6.0), (x - 6.0, 0, 9.0 - 0.14 * x)], 1.5, SKDK.mix(IVORY, 0.3), IVORY, 6, 7) for x in ((3.0, 8.0) if far() else (1.5, 6.0, 10.5))])
    cl = goo([((2.4, 0, 0), (3.6, 3.2, 1.9))], lim(-2, 3), 0.8, 0.6)
    for i, y in enumerate((-2.4, -0.8, 0.9, 2.5)):
        L = (13.5, 16.5, 16.0, 13.0)[i]; p = [(4.4, y, 0.5), (4.4 + L * 0.34, y * 1.9, 1.7), (4.4 + L * 0.72, y * 2.5, -1.0), (4.4 + L, y * 2.5, -6.2)]; cl.add(horn(p, 1.45, SK, HOTLINE, 7, 10))
    cl.add(horn([(1.4, -2.8, -0.4), (4.4, -6.4, -0.8), (8.4, -7.8, -3.4)], 1.3, SK, HOTLINE, 7, 8))
    A, B = skinwing(46.0, rgb(0.66, 0.02, 0.055, 0.7), SKDK.mix(SK, 0.5), IVORY, 0.62, fold=0.42); return dict(body=b, head=hd, upper=up, fore=fo, claw=cl, wingA=A, wingB=B)


W3 = lambda g: (lambda out, name: write_model(out, name, g, free=PIECES))
if __name__ == '__main__': main(dict(RiteFiend=W3(fiend)))

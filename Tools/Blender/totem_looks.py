"""MOCKUP: the look for the Blood Totem's rework that wasn't picked (Docs/BloodTotemRework.md), for Tools/Preview/ShotTotemMock.cs; not in the game. The one that was: stones.py's.

  python totem_looks.py <folder>      QUICK=1: only the finest level
Groups of TotemIdol: body (a spine, its ribs, blood wound round it), roots (the foot), heart (round its middle), skull and jaw (from their hinge, x ahead), link (a bone of
the chain, 9 along x), hook (the chain's end, its point at 16 along x)"""
from stones import *

PIECES = ('heart', 'skull', 'jaw', 'link', 'hook')


def bony(z0, z1): return wet(BONE_, OLD, lighter(BONE_, 0.45), z0, z1, 0.35)


def idol():
    def body():
        P = smooth_path([(-3, 0, -3), (-9, 0, 20), (-10, 0, 44), (-5, 0, 68), (2, 0, 92)], 14); q = Part()
        for i, p in enumerate(P):
            d = unit(P[min(13, i + 1)] - P[max(0, i - 1)]); k = 1.35 - 0.03 * i; b = np.array([-d[2], 0, d[0]]); q.add(ball(p, (5.2 * k, 5.2 * k, 3.6 * k), BONE_.mix(OLD, 0.15 + 0.3 * (i % 2)), 11, 7), claw([p + b * 3, p + b * 9 * k + (0, 0, 1.5), p + b * 14.5 * k + (0, 0, 6.5)], 2.6 * k, BONE_, n=7, steps=6))
            if not far(): q.add(*[claw([p + (0, s * 3, 0), p + (-1, s * 9 * k, 1.6), p + (-3, s * 12 * k, 4.6)], 2.0 * k, OLD.mix(BONE_, 0.4), n=6, steps=5) for s in (-1, 1)])
        for s in (-1, 1):
            for i in range(5):
                z = 72 - 9.0 * i; o = (14, 17.5, 18.5, 17, 13.5)[i]; x0 = (-6, -8, -9, -9.5, -9.5)[i]; reach = (13, 16, 16, 13, 8)[i]; K = R(13, 6)
                q.add(tube(smooth_path([(x0, s * 2, z), (x0 - 3, s * o * 0.62, z + 2.6), (x0 + 8, s * o, z - 1.5), (x0 + 8 + reach * 0.7, s * o * 0.74, z - 6), (x0 + 9 + reach, s * (3.4 + i), z - 8.5)], K), np.interp(np.linspace(0, 1, K), [0, 0.5, 0.85, 1], [2.6, 2.3, 1.6, 0.35]), (BONE_, BONE_.mix(OLD, 0.25))[i % 2], 8, up=(0, 0, 1)))
        for j in range(3):  # blood wound up the spine
            K = R(40, 14); u = np.linspace(0, 1, K); pts = np.array([np.interp(u, np.linspace(0, 1, 14), P[:, c]) for c in range(3)]).T; g = 11.0 * u + j * tau / 3; rr = 8.6 - 3.2 * u; pts = pts + np.stack([rr * np.cos(g), rr * np.sin(g), 0 * u], 1); q.add(tube(pts, np.interp(u, [0, 0.3, 1], [3.8, 2.3, 1.0]), wet(RED, DEEP, HI, 0, 95), 8))
        if fine():
            for i in range(9): a = 2.4 * i; z = 36 + 4 * i; q.add(lathe([(-7.5 - 3 * rnd(i, 1), 0.15), (-3, 0.55), (-1.1, 1.3), (0, 1.0), (0.7, 0.1)], on(RED, 0.4), 7).aim((-2 + 12 * math.cos(a), 13 * math.sin(a), z - 6), (0, 0, -1), (1, 0, 0)))
        return q
    def skull_():
        prims = [((-1, 0, 7), (10.5, 9.5, 9.0)), ((6, 0, 6), (27, 0, -2.5), 8.0, 4.6), ((28, 0, -2.4), (4.4, 5.4, 3.6))]
        for s in (-1, 1): prims += [((7.5, s * 6.0, 11.0), (5.2, 3.6, 2.6)), ((0, s * 8.2, 1.0), (15, s * 6.0, -2.2), 2.6, 2.4), ((-2, s * 8.0, 11.0), 4.6)]
        q = goo(prims, bony(-6, 17), 1.5, 1.3)
        for s in (-1, 1):
            q.add(ball((11.2, s * 6.3, 6.2), (4.2, 2.9, 3.3), PIT_, 13, 8), ball((11.6, s * 7.9, 6.4), (1.9, 1.5, 1.7), EYE_, 9, 6), ball((30.6, s * 2.3, -0.4), (2.2, 1.3, 1.5), PIT_, 9, 6))
            q.add(horn([(-3, s * 7, 12), (-9, s * 17, 17), (-9, s * 29, 25), (2, s * 36, 37), (16, s * 34, 47), (25, s * 28, 51)], 5.4, OLD.mix(BONE_, 0.25), lighter(BONE_, 0.3), 11, 18, 11, OLD), horn([(-6, s * 5, 13), (-15, s * 10, 21), (-17, s * 14, 32)], 2.8, OLD.mix(BONE_, 0.4), BONE_, 8, 9))
            for i in range(6): x = 11 + 3.2 * i; l = (4.4, 3.4, 4.0, 3.2, 8.6, 4.0)[i]; y = s * (5.9 - 0.42 * i); q.add(claw([(x, y, -2.0 - 0.45 * i), (x + 0.8, y * 1.04, -2.4 - 0.45 * i - l * 0.6), (x + 0.2, y * 0.98, -2.4 - 0.45 * i - l)], 1.25 if l < 6 else 1.9, lighter(BONE_, 0.35), n=6, steps=5))
        b = wet(RED, DEEP, HI, -4, 19); rn = [((-2, 0, 15.2), (7.4, 7.6, 2.0)), ((4, 1.5, 14.0), (20, 2.4, 5.2), 2.0, 1.3), ((20, 2.4, 5.2), (28, 3.4, 1.8), 1.2, 1.6), ((3, -3.5, 14.2), (13, -5.0, 9.6), 1.9, 1.3), ((13, -5.0, 9.6), (17, -6.6, 0.0), 1.2, 1.5), ((-6, 7.0, 13.0), (-7, 9.6, 3.0), 1.8, 1.5), ((-6, -7.0, 13.0), (-5, -9.8, 1.0), 1.8, 1.6)]
        q.add(goo(rn, b, 1.1, 0.9)); return q
    def jaw():
        q = goo([((-1, s * 7.2, 0), (9, s * 6.2, -7.5), 2.9, 2.5) for s in (-1, 1)] + [((9, s * 6.2, -7.5), (25, s * 2.6, -7.5), 2.5, 2.3) for s in (-1, 1)] + [((26, 0, -7.4), (3.2, 4.2, 2.4))], bony(-11, 2), 1.3, 1.0)
        for s in (-1, 1): q.add(*[claw([(11 + 3.6 * i, s * (5.8 - 0.75 * i), -6.0), (11.6 + 3.6 * i, s * (5.9 - 0.75 * i), -3.4), (11.2 + 3.6 * i, s * (5.7 - 0.75 * i), -1.6 + (2.8 if i == 4 else 0))], 1.2, lighter(BONE_, 0.35), n=6, steps=5) for i in range(5)])
        q.add(horn([(4, 0, -6), (15, 0, -5), (24, 0, -3.4), (31, 0, -6), (34, 0, -11)], 3.6, RED, HI, 9, 11)); return q  # (its tongue)
    def link(): q = ball((4.5, 0, 0), (4.6, 2.6, 2.6), BONE_, 9, 6); return q.add(*[claw([(5, 0, 0), (2.5, 4.2 * math.cos(a), 4.2 * math.sin(a)), (-1.5, 6.4 * math.cos(a), 6.4 * math.sin(a))], 1.5, BONE_.mix(OLD, 0.2), n=5, steps=4) for a in (0.5, 2.6, 4.7)])
    def hook(): return horn([(-4, 0, 0), (6, 0, 0.6), (16, 0, 0)], 3.4, BONE_, lighter(BONE_, 0.5), 8, 8).add(*[horn([(9, 1.5 * math.cos(a), 1.5 * math.sin(a)), (3, 6.5 * math.cos(a), 6.5 * math.sin(a)), (-5, 9.0 * math.cos(a), 9.0 * math.sin(a))], 2.0, BONE_, lighter(BONE_, 0.5), 7, 7) for a in (0.5, 2.6, 4.7)], hoop((1, 0, 0), (1, 0, 0), 3.0, 1.1, RED, 12, 5))
    return dict(body=body(), roots=totem_roots(9, 36, 5.0), heart=totem_heart(0.66), skull=skull_(), jaw=jaw(), link=link(), hook=hook())


W2 = lambda g: (lambda out, name: write_model(out, name, g, free=PIECES))
if __name__ == '__main__': main(dict(TotemIdol=W2(idol)))

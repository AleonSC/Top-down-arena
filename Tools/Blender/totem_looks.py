"""MOCKUP: two looks for the Blood Totem's rework (Docs/BloodTotemRework.md), for Tools/Preview/ShotTotemMock.cs; the game has neither.

  python totem_looks.py <folder> [TotemIdol TotemHand]      QUICK=1: only the finest level
Groups:
  TotemIdol   body (a spine, its ribs, blood wound round it), roots (the foot), heart (round its middle), skull and jaw (from their hinge, x ahead), link (a bone of
              the chain, 9 along x), hook (the chain's end, its point at 16 along x)
  TotemHand   arm (out of the floor, its wrist 60 up), roots, palm (from the wrist, x along the hand, z the way it closes), seg0..2 (a finger's bones from their
              joints: 16, 13 and 12 long), heart (round its middle), grab and clench (a small hand from its wrist, open and shut, palm down)"""
from stones import *
import weapon_brawler

PIECES = ('heart', 'skull', 'jaw', 'link', 'hook', 'palm', 'seg0', 'seg1', 'seg2', 'grab', 'clench')
BONE_ = Mat(0.86, 0.79, 0.66, 0.35); OLD = Mat(0.52, 0.42, 0.34, 0.2); RED = rgb(0.72, 0.05, 0.11, 0.7); DEEP = rgb(0.24, 0.012, 0.04, 0.6); HI = rgb(1.0, 0.25, 0.30, 0.8); PIT_ = on(Mat(0.05, 0.005, 0.012, 0.2), 0.4); EYE_ = lit(1.0, 0.16, 0.18, bias=1.4)


def bony(z0, z1): return wet(BONE_, OLD, lighter(BONE_, 0.45), z0, z1, 0.35)
def heart(k): lo, h = heart_(rgb(1.0, 0.20, 0.28), rgb(0.55, 0.04, 0.09), rgb(1.0, 0.66, 0.66), rgb(0.30, 0.01, 0.05), k); return lo.add(h).move(0, 0, -14.5).scale(k)


def roots(n, far_, r):
    q = Part()
    for i in range(n):
        a = i * tau / n + 0.3; l = far_ * (0.75 + 0.45 * rnd(i, 2)); w = 0.5 * (rnd(i, 4) - 0.5); f = lambda d, z, k=0.0: (d * math.cos(a + k * w), d * math.sin(a + k * w), z)
        q.add(horn([f(5, 15), f(l * 0.34, 8.0), f(l * 0.7, 2.4, 0.7), f(l, 0.3, 1.6)], r, RED.mix(DEEP, 0.35), RED, 8, 9))
        if not far(): a2 = a + 0.5 * tau / n; d = np.array([math.cos(a2), math.sin(a2), 0]); q.add(block(d * (far_ * 0.56) + (0, 0, 1.6), (6.5, 5.0, 1.5), Mat(0.20, 0.22, 0.27, 0.1), 7 + i, 0.5).warp(lambda x, y, z: (x, y, z + 0.34 * (x * d[0] + y * d[1] - far_ * 0.45))))
    return q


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
    return dict(body=body(), roots=roots(9, 36, 5.0), heart=heart(0.66), skull=skull_(), jaw=jaw(), link=link(), hook=hook())


def hand():
    W_ = lambda a, b: wet(RED, DEEP, HI, a, b, 0.75)
    def arm():
        dr = [((x, y, z), (x * 1.05, y * 1.05, z - l), 1.5, 0.9) for x, y, z, l in ((11, 5, 44, 12), (9, -8, 50, 14), (-10, 6, 46, 12), (3, 12, 38, 11), (-4, -12, 42, 13))] + [((x, y, z), 1.9) for x, y, z in ((11.5, 5.2, 31), (9.4, -8.4, 35), (-10.5, 6.3, 33), (3.1, 12.6, 26), (-4.2, -12.6, 28))]
        q = goo([((0, 0, -6), (0, 0, 14), 17, 12.5), ((0, 0, 14), (1, 0, 36), 12.5, 13.4), ((1, 0, 36), (0, 0, 60), 13.0, 7.6), ((5, 7, 30), (4, 5, 52), 6.0, 3.6), ((5, -7, 28), (4, -5, 50), 6.4, 3.6), ((-7, 0, 30), (-4, 0, 54), 6.6, 3.8)] + (dr if not far() else []), W_(-2, 66), 1.8, 1.5, run=0.5)
        for j in range(5): K = R(30, 10); u = np.linspace(0, 1, K); g = j * tau / 5 + 3.4 * u; rr = np.interp(u, [0, 0.25, 0.6, 1], [18.5, 13.6, 14.4, 8.6]); q.add(tube(np.stack([rr * np.cos(g), rr * np.sin(g), -2 + 62 * u], 1), np.interp(u, [0, 0.5, 1], [2.7, 1.7, 0.9]), (RED, DEEP.mix(RED, 0.3))[j % 2], 7))
        if fine(): q.add(*[horn([(12 * math.cos(a), 12 * math.sin(a), z), (17 * math.cos(a), 17 * math.sin(a), z + 3), (19 * math.cos(a), 19 * math.sin(a), z + 9)], 2.2, DEEP.mix(RED, 0.5), BONE_, 7, 7) for a, z in ((0.5, 20), (1.9, 33), (3.0, 22), (4.2, 36), (5.3, 24))])
        return q
    def palm():
        q = goo([((-3, 0, 0), (6, 0, 0), 7.4, 8.0), ((12, 7.0, -0.5), (8.5, 6.4, 5.2)), ((12, -7.0, -0.5), (8.5, 6.4, 5.2)), ((12, 0, -1), (9, 8, 5.4)), ((3, -8, 2.5), (8, -13, 4.5), 5.6, 4.6)], W_(-9, 9), 1.5, 1.4, run=0.25)
        q.add(*[ball((19.5, y, -2.4), (3.6, 3.6, 3.0), BONE_.mix(RED, 0.15), 10, 7) for y in (-10.5, -3.5, 3.5, 10.5)], *[tube(smooth_path([(-2, y * 0.3, -7.4), (9, y * 0.8, -6.4), (18, y, -4.6)], R(9, 5)), 1.2, HI.mix(RED, 0.5), 6) for y in (-10.5, -3.5, 3.5, 10.5)]); return q
    def seg(l, r0, r1, nail=False):
        if nail: return horn([(-1, 0, 0), (l * 0.45, 0, -0.8), (l * 1.0, 0, 1.0), (l * 1.35, 0, 4.2)], r0, RED, BONE_, 10, 10).add(ball((0, 0, 0), r0 * 1.02, RED, 10, 7))
        q = goo([((0, 0, 0), (l, 0, 0), r0, r1), ((l * 0.45, 0, 0.9), (l * 0.36, r0 * 0.96, r0 * 0.9))], W_(-r0, r0), 1.1, 0.8); return q.add(ball((l, 0, -r1 * 0.5), (r1 * 0.85, r1 * 0.8, r1 * 0.72), BONE_.mix(RED, 0.2), 9, 6))
    weapon_brawler.wrist = lambda: Part()
    small = lambda c, s, t, l: weapon_brawler.hand(c, s, t, l).move(15, 0, 0).scale(0.62)
    return dict(arm=arm(), roots=roots(10, 42, 5.6), palm=palm(), seg0=seg(16, 5.0, 4.5), seg1=seg(13, 4.5, 3.9), seg2=seg(12, 4.0, 1, True), heart=heart(0.92), grab=small(0.30, 0.20, 0.95, -0.05), clench=small(0.98, 0.06, 0.55, 0.25))


W2 = lambda g: (lambda out, name: write_model(out, name, g, free=PIECES))
if __name__ == '__main__': main(dict(TotemIdol=W2(idol), TotemHand=W2(hand)))

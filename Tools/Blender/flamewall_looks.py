"""MOCKUP: the fire serpent for Flame Wall's rework (Docs/FlameWallRework.md), for Tools/Preview/ShotFireMock.cs; not in the game.

  python flamewall_looks.py <folder>      QUICK=1: only the finest level
Groups of FireSerpent: seg (a length of body, 36 along x and 10 round: the pose lays them end to end), head and jaw (from 0, looking along x), fin (the crest's, from its root along x)."""
from spirits import *

ROCK = Mat(0.13, 0.065, 0.055, 0.55); EDGE = Mat(0.34, 0.13, 0.07, 0.5); HOTC = lit(1.0, 0.42, 0.07); GOLDC = lit(1.0, 0.74, 0.26); PALE = lit(1.0, 0.95, 0.72)


def burning(a, b, axis, lo, hi):
    """Its own light, from `a` to `b` along an axis."""
    c = a.but(); p, q = np.array(a.rgb), np.array(b.rgb); c.ramp = lambda *v: tuple(p + (q - p) * ss(lo, hi, v[axis])); return c


def scute(x, a, r, l, w, h, tip=1.0):
    """One plate of cooled rock lying on the fire, its back edge lifted."""
    m = ROCK.but(); m.ramp = lambda X, Y, Z: tuple(np.array(ROCK.rgb) + (np.array(EDGE.rgb) - np.array(ROCK.rgb)) * ss(0.1, 1.0, -X / l))
    q = ball((0, 0, 0), (l, w, h), m, 9, 5); q.turn('y', 0.14 * tip); q.move(0, 0, r); q.turn('x', a); return q.move(x)


def serpent():
    def seg():
        n = sides(18, 8); k = 6 if fine() else 3; a = np.arange(n) * tau / n; rows = [np.stack([np.full(n, 36 * i / k), -9.0 * np.cos(a), 8.6 * np.sin(a)], 1) for i in range(k + 1)]
        q = solid_out(skin(rows, burning(GOLDC, HOTC, 2, -8, 4), False, False)); m = 3 if fine(0.4) else 2; L = 36 / m
        for i in range(m):
            for j in range(-3, 4):
                if abs(j) == 3 and not fine(0.4): continue
                q.add(scute(L * (i + 0.5 + (0.5 if j % 2 else 0)), 0.56 * j, 8.9, L * 0.56, 2.75, 2.3))
            q.add(claw([(L * (i + 0.5) + 2, 0, 9), (L * (i + 0.5) + 6.5, 0, 14.5), (L * (i + 0.5) + 14.0, 0, 18.0)], 2.4, EDGE, n=5, steps=5))
            if fine(): q.add(tube([(L * (i + 0.2), -7.2, -5.6), (L * (i + 0.2) + 1.0, 0, -9.0), (L * (i + 0.2), 7.2, -5.6)], [0.5, 1.0, 0.5], on(EDGE, 0.3), 5))
        return q
    def head():
        h = Trunk([(37, 0, 2.0), (33, 0, 3.4), (25, 0, 4.6), (15, 0, 6.4), (4, 0, 7.0), (-7, 0, 4.4), (-16, 0, 0.6), (-22, 0, 0)], (2.0, 5.0, 6.8, 9.6, 13.0, 13.2, 11.0, 9.6), (1.6, 3.6, 4.8, 6.6, 7.8, 8.6, 9.4, 9.0))
        c = ROCK.but(gloss=0.6); c.ramp = lambda x, y, z: tuple(np.array(ROCK.rgb) + (np.array(EDGE.rgb) - np.array(ROCK.rgb)) * max(0.8 * ss(20, 37, x), ss(0.0, -0.9, -h.rel(x, z)) * 0.0)); q = h.body(c, 20, 18)
        q.add(ball((16, 0, -0.8), (17.5, 7.0, 1.6), on(HOTC, 0.3), 14, 5))  # the roof of its mouth, alight
        for s in (-1, 1):
            p, d = h.at(0.47, s * 0.95); q.add(lamp(p + np.array([1.6, 1.0 * s, 0.4]), (2.3, 4.2, 2.6), PALE, np.array(d) + np.array([0.6, 0, 0.1]), ROCK, Mat(0.25, 0.02, 0.0), tilt=-0.45 * s))
            q.add(tube(smooth_path([(27, s * 5.4, 8.4), (18, s * 9.4, 12.2), (8, s * 12.6, 14.2), (-2, s * 15, 16)], R(9, 5)), 2.7 * np.interp(np.linspace(0, 1, R(9, 5)), [0, 0.4, 1], [0.35, 1, 0.3]), ROCK, 7))  # the brow
            q.add(horn([(2, s * 8.5, 12.5), (-9, s * 14.5, 20.5), (-24, s * 18, 24), (-40, s * 15.5, 33)], 3.5, ROCK, Mat(1.0, 0.5, 0.12), 8, 11, 5), horn([(0, s * 12, 7), (-12, s * 20.5, 9.5), (-27, s * 23.5, 15)], 2.7, ROCK, Mat(1.0, 0.45, 0.1), 7, 8), horn([(1, s * 12.5, 1), (-10, s * 18.5, -1), (-21, s * 20, 2.5)], 2.1, ROCK, Mat(1.0, 0.4, 0.08), 6, 7))
            q.add(ball((34.4, s * 3.7, 5.6), (1.9, 1.1, 0.95), on(GOLDC, 0.8), 8, 5))
            q.add(claw([(32, s * 5.0, 1.4), (33.5, s * 5.7, -4.5), (31.0, s * 5.2, -11.0)], 1.8, PALE, n=6, steps=6), teeth([(28, s * 6.4, 0.8), (18, s * 9.0, 0.2), (7, s * 11.5, 0.2)], 4.2, GOLDC, 6, 1.1, (0, 0.05 * s, -1)))
            if fine():
                for u, w in ((0.3, 0.55), (0.42, 0.5), (0.62, 0.7), (0.74, 0.8)): p, d = h.at(u, s * w); q.add(ball((0, 0, 0), (4.6, 2.6, 1.1), EDGE, 8, 5).aim(p, (-1, 0.25 * s, 0.1), d))
        for i, u in enumerate((0.34, 0.47, 0.6, 0.73, 0.86)): p = h.at(u, 0)[0]; q.add(claw([p, p + np.array([-5, 0, 6.5 + i]), p + np.array([-14 - i, 0, 9.5 + 1.5 * i])], 2.3, EDGE, n=5, steps=6))
        return q
    def jaw():
        j = Trunk([(32, 0, -5.0), (28, 0, -6.2), (19, 0, -7.2), (8, 0, -7.0), (-3, 0, -4.6), (-9, 0, -2.4)], (2.2, 5.0, 7.0, 10.0, 11.6, 9.6), (1.1, 2.1, 2.7, 3.3, 4.2, 4.0)); q = j.body(ROCK, 14, 11)
        q.add(ball((15, 0, -4.6), (14.5, 6.0, 1.4), on(GOLDC, 0.3), 12, 5))
        for s in (-1, 1): q.add(claw([(29, s * 4.2, -5.0), (30.5, s * 4.9, 0.0), (29, s * 4.5, 4.8)], 1.5, PALE, n=6, steps=6), teeth([(25, s * 5.4, -5.0), (15, s * 7.8, -5.0), (6, s * 9.8, -4.4)], 3.4, GOLDC, 5, 0.95), horn([(4, s * 9.5, -6.5), (-7, s * 14, -9.5), (-17, s * 15.5, -8)], 1.9, ROCK, Mat(1.0, 0.45, 0.1), 6, 7))
        return q
    return dict(seg=seg(), head=head(), jaw=jaw())


W3 = lambda g: (lambda out, name: write_model(out, name, g, free=('seg',)))
if __name__ == '__main__': main(dict(FireSerpent=W3(serpent)))

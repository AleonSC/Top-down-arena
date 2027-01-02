"""MOCKUP: the two looks for the Blood Ravager's rework (Docs/BloodRavagerRework.md), for Tools/Preview/ShotRavagerMock.cs; not in the game.

  python ravager_looks.py <folder>      QUICK=1: only the finest level
1 unit = 1 px, x ahead, z up. Limbs run along x from their joint, z the way they bend.
  BloodWidow    body (round its middle, he stands in the hole on its back), fang (from its joint, one side), abd (from its joint, back along -x), fem 46, tib 44, tar 42 (to its point)
  BloodScythes  back (round the wound on his back), upper 62, elbow (round the joint), blade 100 (to its point; its edge on -z)"""
from stones import *

PIECES = ('body', 'abd', 'fang', 'fem', 'tib', 'tar', 'back', 'upper', 'elbow', 'blade')
M = rgb(0.52, 0.022, 0.06); DK = rgb(0.12, 0.004, 0.02); HOT = rgb(0.78, 0.07, 0.11); GLOW = lit(1.0, 0.34, 0.32); BONE = rgb(0.93, 0.87, 0.74, 0.35); BONEDK = rgb(0.50, 0.30, 0.25, 0.3); OLDB = BONEDK.mix(BONE, 0.55); PITCH = on(rgb(0.06, 0.0, 0.01, 0.3), 0.5)


def cords(L, prof, twist, k=3, n=18):
    """A limb of twisted cords."""
    u = np.linspace(0, 1, R(20, 7)); n = sides(n, 8); t = np.arange(n) * tau / n; r = np.interp(u, *zip(*prof)); rows = [np.stack([np.full(n, L * a), b * (1 + 0.17 * np.cos(k * t + twist * a)) * np.cos(t), b * (1 + 0.17 * np.cos(k * t + twist * a)) * np.sin(t)], 1) for a, b in zip(u, r)]; q = skin(rows, M.but(gloss=0.6))
    def fn(x, y, z): a = min(1.0, max(0.0, x / L)); b = np.interp(a, u, r); c = (math.hypot(y, z) / max(0.1, b) - 0.83) / 0.34; w = 0.34 + 0.72 * c + 0.20 * (z / max(0.1, b)); return w, w * 0.9, w * 0.95
    return q.tone(fn)


def down(T, x, y, top=90): h, k = touch(T, (x, y, top), (x, y, -top)); return h, k


def widow():
    def body():
        hips = [(15, 13.5), (6, 16), (-4, 16), (-13, 13)]
        prims = [((3, 0, 0), (19, 15.5, 10.5)), ((23, 0, 1.5), (12, 11, 8.5)), ((-15, 0, 0.5), (9, 8, 7))] + [((x, s * y, -0.5), (6.6, 6.2, 6.0)) for x, y in hips for s in (-1, 1)]
        prims += [((11.5 * math.cos(a), 10.8 * math.sin(a), 8.8), 3.9 + 0.6 * math.sin(a * 3)) for a in np.arange(9) * tau / 9]
        if not far(): prims += [((x, s * y, -5), (x * 1.04, s * y * 1.05, -5 - l), 1.7, 0.6) for x, y, l, s in ((9, 12, 8, 1), (-2, 13, 10, -1), (-9, 12, 7, 1), (18, 9, 8, -1))]
        q = goo(prims, wet(M, DK, HOT, -11, 13), 1.5, 1.5, run=0.5); T = q.tree(); q.add(ball((0, 0, 9.5), (8.4, 7.8, 2.2), PITCH, 16, 5))
        for i in range(3):  # blood turning in the hole he stands in
            a = np.linspace(0, 1, R(14, 6)); g = i * tau / 3 + 2.6 * a; q.add(tube(np.stack([(9.6 - 5 * a) * np.cos(g), (9 - 5 * a) * np.sin(g), 11.9 - 0.6 * a], 1), 1.3 * np.sin(pi * (0.1 + 0.85 * a)), on(HOT, 0.8), 6, flat=0.6))
        for s in (-1, 1):
            for i, (x0, x1, y1) in enumerate(((17.5, 19, 12.5), (12, 11, 16.5), (-11.5, -4, 17.5), (-15.5, -13, 14))):  # ribs laid over its back
                a, _ = down(T, x0, s * 3.0 if x0 > 14 or x0 < -14 else s * 9); b, _ = down(T, (x0 + x1) / 2, s * (y1 * 0.66 + 2)); c, _ = down(T, x1, s * y1 * 0.98); q.add(horn([a + (0, 0, 0.5), b + (0, 0, 2.0), c + (0, s * 1.2, 1.2), c + (2.4, s * 5.5, -3.5)], 2.0, OLDB, BONE, 8, 10))
            q.add(horn([(27, s * 6.0, 8.0), (30, s * 9.6, 12.5), (36.5, s * 10.5, 14.0), (43, s * 7.0, 12.0)], 2.6, OLDB, BONE, 9, 11, 4, BONEDK))  # a horned brow
            for x, y, r in ((33.0, 3.1, 2.3), (30.6, 6.9, 1.7), (28.4, 2.4, 1.4), (26.4, 6.1, 1.2)): h, k = down(T, x, s * y); q.add(ball(h, (r * 1.4, r * 1.35, r * 0.9), PITCH, 9, 5), ball(h + k * 0.55, r * 0.95, shine(rgb(1.0, 0.30, 0.24), 1, 1.8), 10, 7))
            q.add(horn([(31, s * 8.0, -1), (39, s * 11.5, 1.5), (45, s * 9.0, -4), (45, s * 7.5, -11)], 2.2, M, BONE, 7, 9))  # feelers
        if fine():
            for i, x in enumerate((20, 24.5)): h, k = down(T, x, 0); q.add(horn([h - (0, 0, 1), h + (-1.5, 0, 3.6), h + (-5, 0, 6.5 - i)], 2.1, OLDB, BONE, 7, 7))
        return q
    def abd():
        prims = [((-4, 0, 0), (-12, 0, 4), 5.0, 9.0), ((-33, 0, 9), (27, 23.5, 20)), ((-56, 0, 6), (-66, 0, 1), 9.5, 4.5)]
        for s in (-1, 1): prims += [((-24, s * 14, 2), (13, 10, 12)), ((-43, s * 13, 2), (13, 10, 11))]
        if not far(): prims += [((x, y, -6), (x, y * 1.03, -7 - l), 2.4, 0.8) for x, y, l in ((-20, 15, 9), (-37, -18, 12), (-46, 12, 9), (-29, -9, 10))]
        q = goo(prims, wet(M, DK, HOT, -16, 32), 2.1, 2.0, run=0.8); T = q.tree()
        rows = []
        for u in np.linspace(0, 1, R(15, 7)):  # the hourglass: where his heart beats
            x = -20 - 27 * u; w = 1.5 + 9.0 * abs(2 * u - 1) ** 1.15; rows.append([down(T, x, w * j)[0] + (0, 0, 0.55) for j in np.linspace(-1, 1, R(7, 4))])
        q.add(web(rows, GLOW.but(bias=1.2), 0.3))
        for s in (-1, 1): q.add(trace(T, [(-18, s * 13.5, 20), (-27, s * 8.5, 25), (-33.5, s * 3.6, 28), (-40, s * 8.5, 25), (-49, s * 13.5, 20)], on(DK, 1), 1.5, (0, 0, 1), 22, 1.4, 0.35, 0.6))
        for s in (-1, 1):
            for i, x in enumerate((-15, -25, -42, -52)):  # ribs that hold it
                y = (15, 21, 21, 15)[i]; a, _ = down(T, x, s * y * 0.60); h1, _ = touch(T, (x, s * 70, 20 - i), (x, 0, 9)); c, _ = touch(T, (x, s * 70, 4), (x, 0, 4)); q.add(horn([a + (0, 0, 0.4), h1 + (0, s * 1.0, 1.0), c + (0.5, s * 1.6, 0), c + (3.0, s * 1.2, -9)], 2.3, OLDB, BONE, 8, 11))
            for i, (x, y, l) in enumerate(((-12, 7, 7), (-22, 15.5, 9), (-45, 15.5, 10), (-55, 8.5, 8))): h, k = down(T, x, s * y); q.add(horn([h - k, h + k * l * 0.5 + (-1, 0, 0), h + k * l * 0.8 + (-l * 0.55, 0, l * 0.35)], 2.5, OLDB, BONE, 7, 7))
            q.add(horn([(-62, s * 2.8, 2), (-70, s * 5.5, 4), (-77, s * 4.5, 10)], 2.5, OLDB, BONE, 7, 8))
        if fine():
            for a0, (x, y) in enumerate(((-17, 10), (-50, -11), (-36, 17), (-31, -17))): p, _ = down(T, x, y); q.add(trace(T, [(x, y, 20), (x + 3 * math.sin(a0), y * 1.25, 20), (x - 3, y * 1.55, 18)], GLOW, 0.5, (0, 0, 1), 9, 1.0, 0.14))
        return q
    def fang(): return goo([((0, 0, 0), (8, 0, -2.5), 4.4, 5.0), ((8, 0, -2.5), (11, 0, -4.5), 5.0, 3.8)], wet(M, DK, HOT, -9, 6), 1.1, 1.0).add(horn([(9, 0, -3), (15, 0, -8), (15.5, 0.5, -15), (11.5, 1.2, -22)], 3.5, OLDB, lighter(BONE, 0.2), 9, 11), *([horn([(5, 0, 3), (7, 0, 6), (11, 0, 7)], 1.5, OLDB, BONE, 6, 6)] if fine() else []))
    def plate_(x0, x1, h0, h1, w):  # a shell of bone down the top of a limb
        u = np.linspace(0, 1, R(9, 5)); return tube(np.stack([x0 + (x1 - x0) * u, 0 * u, h0 + (h1 - h0) * u + 0.8 * np.sin(pi * u)], 1), w * (0.25 + 0.85 * np.sin(pi * (0.08 + 0.80 * u))), OLDB, 9, up=(0, 0, 1), flat=0.42)
    def spurs(st, m=OLDB): return [horn([(x, 0, h * 0.6), (x + 1.4, 0, h + l * 0.45), (x + 5.5, 0, h + l)], w, m, BONE, 7, 6) for x, h, l, w in st]
    def fem(): q = cords(46, ((0, 6.0), (0.12, 7.8), (0.4, 7.2), (0.85, 5.0), (1, 5.2)), 6.0); return q.add(goo([((45.5, 0, 0.2), (6.6, 6.0, 6.2))], wet(M, DK, HOT, -6, 7), 1.2, 0.8), plate_(6, 41, 6.2, 4.4, 4.6), *(spurs(((13, 7.0, 8, 2.3), (24, 6.8, 9, 2.4), (34, 5.6, 7, 2.1))) if not far() else []))
    def tib(): q = cords(44, ((0, 5.0), (0.15, 5.8), (0.5, 4.8), (1, 3.6)), 6.5); return q.add(goo([((43.6, 0, 0), (4.8, 4.4, 4.6))], wet(M, DK, HOT, -5, 5), 1.1, 0.7), horn([(-3, 0, 2), (-1, 0, 10), (5, 0, 17)], 3.3, OLDB, BONE, 8, 8), plate_(5, 38, 4.8, 3.2, 3.5), *(spurs(((18, 4.8, 6, 1.7), (30, 4.0, 5.5, 1.5))) if not far() else []))
    def tar():
        q = cords(20, ((0, 3.9), (0.3, 4.2), (1, 2.2)), 4.0); k = R(13, 6); P = smooth_path([(7, 0, 0.6), (20, 0, 1.9), (32, 0, 1.0), (42, 0, -1.2)], k); u = np.linspace(0, 1, k); b = tube(P, 4.3 * np.maximum(0.04, np.interp(u, [0, 0.25, 1], [0.85, 1, 0.03])), BONE, 10, up=(0, 1, 0), flat=0.46)
        b.tone(lambda x, y, z: (lambda w: (1, 1 - 0.65 * w, 1 - 0.62 * w))(1 - ss(9, 24, x))); q.add(b, horn([(3, 0, 3), (5, 0, 8), (10, 0, 11)], 1.9, OLDB, BONE, 7, 6))
        if fine(): q.add(tube([(10, 0, 3.9), (20, 0, 4.9), (31, 0, 3.3)], [0.3, 0.75, 0.15], GLOW.but(bias=1.2), 5))
        return q
    return dict(body=body(), abd=abd(), fang=fang(), fem=fem(), tib=tib(), tar=tar())


def scythes():
    def back():  # his spine, out of his back, and the ribs of the wound folded open
        q = goo([((0, 0, 0), (7, 11, 12)), ((-3, 0, 9), (5, 6, 6)), ((-2, 0, -10), (5, 5, 7))], wet(M, DK, HOT, -14, 15), 1.3, 1.2, run=0.4)
        for i in range(7): z = -15 + 5 * i; x = -7.2 + 0.05 * (z - 1) ** 2 * 0.28; q.add(ball((x, 0, z), (3.1, 3.5, 2.2), OLDB, 10, 6), horn([(x - 1, 0, z), (x - 5, 0, z + 1.2), (x - 9.5 + abs(i - 3), 0, z + 5)], 1.9, OLDB, BONE, 7, 7))
        for s in (-1, 1):
            for i, z in enumerate((9, 2, -5)): q.add(horn([(-5, s * 2, z), (-10, s * 9, z + 3), (-8, s * 16 - s * i, z + 7), (-2, s * 18 - s * 2 * i, z + 10)], 2.0, OLDB, BONE, 8, 10))
        return q
    def upper():
        q = cords(62, ((0, 6.6), (0.14, 6.6), (0.5, 4.9), (0.9, 4.0), (1, 4.4)), 9.0)
        for i in range(1 if far() else 7): x = 8 + 7.6 * i; h = 6.4 - 0.34 * i; q.add(ball((x, 0, h * 0.82), (3.6, 2.9, 2.5), OLDB, 9, 6), horn([(x, 0, h + 0.6), (x - 2.0, 0, h + 4.4), (x - 5.5, 0, h + 7.5 - 0.4 * i)], 1.7, OLDB, BONE, 6, 6))
        if fine(): q.add(tube([(4, 4.8, 1), (20, 4.6, 2.2), (38, 3.6, 1.8), (56, 3.4, 0.6)], [0.3, 0.8, 0.8, 0.2], GLOW, 5), tube([(4, -4.8, 1), (20, -4.6, 2.2), (38, -3.6, 1.8), (56, -3.4, 0.6)], [0.3, 0.8, 0.8, 0.2], GLOW, 5))
        return q
    def elbow(): return goo([((0, 0, 0), (6.4, 5.6, 6.2)), ((-1, 0, 2), (-5, 0, 7), 4.4, 2.4)], wet(M, DK, HOT, -6, 8), 1.2, 0.8).add(horn([(-2, 0, 3), (-8, 0, 12), (-7, 0, 22), (-1, 0, 30)], 3.8, OLDB, BONE, 9, 12, 4, BONEDK))
    def blade():
        k = R(30, 10); u = np.linspace(0, 1, k); X = 100 * u; mid = 7.5 * np.sin(pi * u) * (1 - 0.35 * u); back_ = mid + np.interp(u, [0, 0.10, 0.24, 1], [3.6, 3.8, 3.4, 0.15]); edge = mid - np.interp(u, [0, 0.10, 0.22, 0.45, 1], [3.6, 4.4, 9.2, 7.0, 0.15]); th = np.interp(u, [0, 0.12, 0.25, 1], [3.4, 3.0, 2.0, 0.12])
        rings = [np.array([(x, 0, b), (x, t, b - 0.32 * (b - e)), (x, t * 0.72, b - 0.62 * (b - e)), (x, 0, e), (x, -t * 0.72, b - 0.62 * (b - e)), (x, -t, b - 0.32 * (b - e))]) for x, b, e, t in zip(X, back_, edge, th)]; q = solid_out(skin(rings, BONE)); mb = M.but(gloss=0.6)
        def tint(c, m): x = c[0] / 100; b, e = np.interp(x, u, back_), np.interp(x, u, edge); f = (b - c[2]) / max(0.2, b - e); return mb if x < 0.13 or f < 0.36 - 0.30 * max(0, x - 0.55) / 0.45 else (BONE if f < 0.70 else lighter(BONE, 0.45))
        q.paint(tint); q.add(goo([((0, 0, 0), (17, 0, 1.0), 5.0, 3.4), ((9, 0, 2), (30, 0, 7.0), 3.0, 1.2)], wet(M, DK, HOT, -5, 9), 1.2, 0.8))
        if not far():
            for i, x in enumerate((26, 38, 50)): z = float(np.interp(x / 100, u, back_)); q.add(horn([(x, 0, z - 0.8), (x - 1, 0, z + 3), (x - 5, 0, z + 6.5 - i)], 1.7, OLDB, BONE, 6, 6))
        if fine():
            for s in (-1, 1): a = np.linspace(0.14, 0.86, 16); q.add(tube(np.stack([100 * a, s * (np.interp(a, u, th) * 0.97 + 0.15), np.interp(a, u, back_) - 0.34 * (np.interp(a, u, back_) - np.interp(a, u, edge))], 1), 0.75 * np.sin(pi * np.linspace(0.06, 0.97, 16)), GLOW.but(bias=1.0), 5))
        return q
    return dict(back=back(), upper=upper(), elbow=elbow(), blade=blade())


W2 = lambda g: (lambda out, name: write_model(out, name, g, free=PIECES))
if __name__ == '__main__': main(dict(BloodWidow=W2(widow), BloodScythes=W2(scythes)))

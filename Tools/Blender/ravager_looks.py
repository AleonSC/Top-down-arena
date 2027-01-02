"""MOCKUP: the look for the Blood Ravager's rework that wasn't picked (Docs/BloodRavagerRework.md), for Tools/Preview/ShotRavagerMock.cs; not in the game.

  python ravager_looks.py <folder>      QUICK=1: only the finest level
1 unit = 1 px, x ahead, z up. Limbs run along x from their joint, z the way they bend.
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
if __name__ == '__main__': main(dict(BloodScythes=W2(scythes)))

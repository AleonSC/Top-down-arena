"""The Singularity in Blender: a black sun in a ring of fire, the wreck of the great orrery that caught it still turning round it, and
the rocks it has pulled off a world. Modelled as you see it: x toward you, z up the screen. `Tools/Blender/build.sh singularity` writes
Assets/Resources/Models/Singularity.bytes."""
from shapes import *

BLACK = Mat(0.012, 0.006, 0.026, glow=True); HOT = lit(1.0, 0.95, 0.86); VIOLET = lit(0.62, 0.34, 1.0); ROCK = Mat(0.235, 0.165, 0.36, 0.12); ROCKLT = Mat(0.42, 0.30, 0.62, 0.15); ROCKDK = Mat(0.10, 0.065, 0.17, 0.1); METAL = Mat(0.17, 0.145, 0.27, 0.85); METALLT = Mat(0.34, 0.29, 0.52, 0.9)
BR = 19.0


def heat(k):
    """The disc's colours from its inner edge (0) out."""
    c = [(0, (1.0, 0.97, 0.90)), (0.12, (1.0, 0.86, 0.66)), (0.30, (1.0, 0.52, 0.62)), (0.55, (0.72, 0.28, 0.95)), (0.80, (0.36, 0.14, 0.80)), (1.0, (0.16, 0.06, 0.46))]
    return tuple(float(np.interp(k, [a for a, _ in c], [b[i] for _, b in c])) for i in range(3))


def disc(tilt, r0, r1, half, bias=0.0):
    """The burning disc as seen: bands of light spiralling in, brighter on the side coming at you; half: which half (1 the near one)."""
    q = Part(); n = R(64, 30); rows = R(9, 6); t0, t1 = (-pi / 2, pi / 2) if half > 0 else (pi / 2, 1.5 * pi); T = np.linspace(t0, t1, n); U = np.linspace(0, 1, rows)
    for i in range(rows - 1):
        for side in (0,):
            v, f, m = [], [], []
            for j, t in enumerate(T):
                for u in (U[i], U[i + 1]): r = r0 + (r1 - r0) * u; v.append((r * math.cos(t), r * math.sin(t), 0.5 * math.sin(2 * t + 5 * u) * u))
            for j in range(n - 1):
                t = (T[j] + T[j + 1]) / 2; u = (U[i] + U[i + 1]) / 2; streak = 0.5 + 0.5 * math.sin(5 * t - 11 * u + 2.0 * math.sin(3 * t)); b = (0.92 + 0.20 * math.sin(t) * -1) * (0.80 + 0.36 * streak); c = heat(min(1, u + 0.10 * (1 - streak))); al = min(1.0, (1.75 - 1.45 * u) * (0.78 + 0.35 * streak)); al = round(max(0.12, al) * 12) / 12
                f.append((j * 2, j * 2 + 1, j * 2 + 3, j * 2 + 2)); m.append(lit(*[min(1, x * b) for x in c], alpha=al, bias=bias))
            q.add(Part(v, f, m), Part(np.array(v) - (0, 0, 0.05), [k[::-1] for k in f], m))
    return q.turn('y', tilt).turn('x', 0.20)


def hole():
    q = Part(); q.add(ball((0, 0, 0), BR, BLACK, 40, 22))
    # the ring of light round it and the far half of the disc bent up over it
    q.add(hoop((0.5, 0, 0), (1, 0, 0), BR + 0.7, 0.95, on(HOT, 3.0), 56, 6), hoop((-1, 0, 0), (1, 0, 0), BR + 2.4, 0.6, on(lit(1.0, 0.70, 0.55), 1.0), 52, 5))
    n = R(72, 30); v, f, m = [], [], []; bands = ((BR + 1.2, 0.0), (BR + 3.4, 0.14), (BR + 6.0, 0.34), (BR + 9.2, 0.62), (BR + 12.5, 1.0))
    for j in range(n + 1):
        a = -0.42 + (pi + 0.84) * j / n; s = max(0, math.sin(a)) ** 0.6 if math.sin(a) > 0 else 0
        for r, u in bands: rr = BR + 0.8 + (r - BR - 0.8) * (0.28 + 0.72 * s); v.append((-3.0 - 3 * u, rr * math.cos(a), rr * math.sin(a)))
    k = len(bands)
    for j in range(n):
        a = -0.42 + (pi + 0.84) * (j + 0.5) / n
        for i in range(k - 1): u = (bands[i][1] + bands[i + 1][1]) / 2; st = 0.5 + 0.5 * math.sin(7 * a + 9 * u); f.append((j * k + i, j * k + i + 1, (j + 1) * k + i + 1, (j + 1) * k + i)); m.append(lit(*[min(1, x * (0.80 + 0.28 * st)) for x in heat(u)], alpha=round((0.95 - 0.72 * u) * (0.75 + 0.25 * st) * 12) / 12, bias=-1.0))
    q.add(orient(Part(v, f, m), lambda c: (1, 0, 0))); q.add(halo(-8, BR + 17, VIOLET, 0.10), halo(-7, BR + 11, VIOLET, 0.12)); return q


def orrery():
    """What is left of its cage: two broken hoops of dark metal, gold-bound, their ends torn and glowing, held by clamps."""
    q = Part()
    def arc(axis_tilt, spin, r, a0, a1, w, seed):
        g = Part(); n = R(int(18 * (a1 - a0) / 1.2) + 6, 7); T = np.linspace(a0, a1, n); c = lambda t, k, x: np.array([x, (r + k) * math.cos(t), (r + k) * math.sin(t)]); jag = lambda t: 1.0
        rows = [[c(t, -1.5, -w), c(t, -1.9, 0), c(t, -1.5, w), c(t, 1.2, w), c(t, 1.8, 0), c(t, 1.2, -w)] for t in T]; g.add(skin(rows, METAL, True, True))
        for x in (-w, w): g.add(tube([c(t, 1.35, x) for t in T], 0.55, on(GOLD, 0.8), 5, up=(1, 0, 0)), tube([c(t, -1.6, x) for t in T], 0.42, on(GOLDDK, 0.8), 5, up=(1, 0, 0)))
        for t in np.arange(a0 + 0.12, a1 - 0.05, 0.24): d = np.array([0, math.cos(t), math.sin(t)]); g.add(stud(c(t, 1.75, 0), d, 0.85, METALLT, 1.0, up=(1, 0, 0)))
        for t in np.arange(a0 + 0.24, a1 - 0.10, 0.24): g.add(plate([(-0.9, -0.5), (0.9, -0.5), (0.9, 0.5), (-0.9, 0.5)], 0.3, on(VIOLET, 1.8)).aim(c(t, 1.0, w + 0.05) * (1, 1, 1), (1, 0, 0), (0, math.cos(t), math.sin(t))))
        for t, s in ((a0, -1), (a1, 1)):  # torn ends
            e = np.array([0, -math.sin(t), math.cos(t)]) * s
            for i in range(4): p = c(t, -1.2 + 0.9 * i, (rnd(i, seed) - 0.5) * 1.6 * w); g.add(claw([p - e * 1.0, p + e * 1.4, p + e * (2.6 + 2.6 * rnd(i, seed + 1))], 0.95, METALLT, n=5, steps=4))
            g.add(ball(c(t, 0, 0) + e * 0.6, 1.5, on(lit(1.0, 0.55, 0.75), 0.6), 9, 6), glow(c(t, 0, 0) + e * 1.0, 3.6, VIOLET, 0.28))
        return g.turn('y', axis_tilt).turn('x', spin)
    q.add(arc(0.55, 0.25, BR + 13.5, 0.35, 2.15, 2.1, 1), arc(0.55, 0.25, BR + 13.5, 3.30, 4.55, 2.1, 2), arc(-0.80, -0.50, BR + 19.5, 2.75, 3.75, 1.7, 3), arc(-0.80, -0.50, BR + 19.5, -0.55, 0.55, 1.7, 4)); return q


def rocks():
    q = Part(); crackc = lit(0.80, 0.50, 1.0)
    for i, (a, r, s, x) in enumerate(((0.75, 38, 4.4, 5), (1.95, 40, 3.2, -6), (2.72, 35, 5.2, 8), (3.95, 39, 4.0, 4), (4.95, 33, 3.4, 12), (5.70, 38, 5.6, 6), (6.15, 45, 2.4, -3), (3.40, 46, 2.2, -4), (1.35, 45, 2.4, 2), (4.45, 45, 2.0, 5))):
        c = np.array([x, r * math.cos(a), r * math.sin(a) * 0.92]); k = rock((0, 0, 0), (s * 1.1, s * 1.3, s * 1.05), ROCK if i % 3 else ROCKDK.mix(ROCK, 0.6), 60 + i, 15, 0.45, 0.16, ROCK.mix(ROCKLT, 0.6), 26); T = k.tree(); q.add(Part().add(k).move(*c))
        if s > 3: q.add(crack(T, [(60, -s * 0.8, s * 0.5), (60, -s * 0.1, 0.1 * s), (60, s * 0.2, -s * 0.5)], on(crackc, 0), 0.5, 1.4, (60, 0, 0), 0.5, i).move(*c), rock(c + np.array([1, s * 1.5, s * 1.1]), s * 0.28, ROCKLT, 80 + i, 10, 0.2, 0.1))
        # a tail of dust drawn in toward the hole
        d = -c / np.linalg.norm(c); t = np.array([0, -math.sin(a), math.cos(a)]); q.add(tube(smooth_path([c - t * s * 0.6 + (-1, 0, 0), c - t * s * 1.9 + d * s * 0.5 + (-1, 0, 0), c - t * s * 3.4 + d * s * 1.7 + (-1, 0, 0)], R(6, 4)), np.linspace(s * 0.5, 0.1, R(6, 4)), VIOLET.but(alpha=0.30), 6, up=(1, 0, 0)))
    return q


def parts():
    return {'hole': hole(), 'ringfar': disc(0.30, BR + 1.6, BR + 22, -1, -2.0), 'ringnear': disc(0.30, BR + 1.6, BR + 22, 1, 2.0), 'orrery': orrery(), 'rocks': rocks()}


if __name__ == '__main__': build(sys.argv[1], parts, near=lambda n: [])

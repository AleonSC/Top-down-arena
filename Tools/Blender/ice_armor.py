"""Ice Armor in Blender (the Tank Elementalist's: Docs/IceArmor.md): `Tools/Blender/build.sh ice_armor` writes Assets/Resources/Models/IceArmor.bytes;
worn by Game/Views/Models/IceArmorLook.cs.

In the heroes' frame (hero_kit.py; the tank's build), so each piece hangs on the bone it is worn on: crust, hump (chest), skirt (hips; it hangs as his robe
does), mask (head: a beard of icicles, rime on the hat's brim), claw (forearm, from the shoulder along x), quill (an icicle 10 long, along x from its root)"""
from weapon_kit import *
from ability_kit import write_model, main
from hero_kit import ang, hang, unit

ICE = hx(0x52a6d6, 0.8); LT = hx(0xa8dcf4, 0.9); DP = hx(0x163f78, 0.7); RIME = hx(0x8fc2de, 0.25); RIMEDK = hx(0x3f83b4, 0.45)


def grown(n, u, seed):
    """A facet's colour: rime on what looks up, deep ice under it."""
    w = ss(0.30, 0.95, 0.5 + 0.5 * unit(n)[2] + 0.22 * (rnd(seed, 3.1) - 0.5) + 0.1 * u); return RIMEDK.mix(ICE, ss(0, 0.45, w)).mix(RIME, ss(0.35, 0.9, w))


def tint(q, seed, only=None):
    lo, hi = q.v[:, 2].min(), q.v[:, 2].max()
    for k, t in enumerate(q.f):
        if only is not None and q.m[k] is not only: continue
        v = q.v[list(t)]; q.m[k] = grown(np.cross(v[1] - v[0], v[2] - v[0]), (v[:, 2].mean() - lo) / max(0.1, hi - lo), k * 1.7 + seed)
    return q


def slab(G, out, thick, seed, edge=LT):
    """A slab of it: G[i][j] its outer corners (top down, across), each facet in a shade of its own; `out(p)`: which way is out at p."""
    G = np.asarray(G, float); r, c, _ = G.shape; N = np.array([[unit(out(p)) for p in row] for row in G]); I = G - N * thick; at = lambda i, j, k=0: k * r * c + i * c + j
    f, m = [], []; face = ICE.but()
    for i in range(r - 1):
        for j in range(c - 1):
            a, b, d, e = at(i, j), at(i, j + 1), at(i + 1, j + 1), at(i + 1, j); tri = ((a, b, d), (a, d, e)) if (i + j) % 2 else ((a, b, e), (b, d, e))
            for t in tri: f.append(t); m.append(face)
            f.append((at(i, j, 1), at(i + 1, j, 1), at(i + 1, j + 1, 1), at(i, j + 1, 1))); m.append(DP)
    rim = [(i, 0) for i in range(r)] + [(r - 1, j) for j in range(1, c)] + [(i, c - 1) for i in range(r - 2, -1, -1)] + [(0, j) for j in range(c - 2, 0, -1)]
    for a, b in zip(rim, rim[1:] + rim[:1]): f.append((at(*a), at(*b), at(*b, 1), at(*a, 1))); m.append(edge)
    q = Part(np.vstack([G.reshape(-1, 3), I.reshape(-1, 3)]), f, m); mid = np.vstack([G.reshape(-1, 3), I.reshape(-1, 3)]).mean(0)
    for k, t in enumerate(q.f):
        v = q.v[list(t)]; nrm = np.cross(v[1] - v[0], v[2] - v[0]); w = out(v.mean(0)) if q.m[k] is not edge else v.mean(0) - mid
        if (q.m[k] is DP) == (nrm @ np.asarray(w, float) > 0) and q.m[k] is not edge or q.m[k] is edge and nrm @ w < 0: q.f[k] = t[::-1]
    return tint(q, seed, face)


def round_(a0, a1, rows, cols, seed, thick=1.1, jag=0.7):
    """A plate round the body from angle a0 to a1 (0: ahead): rows of (z, ahead, aside[, how much narrower]), its lower edge in points."""
    A = np.linspace(-1, 1, cols); mid, half = (a0 + a1) / 2, (a1 - a0) / 2; G = []
    for i, row in enumerate(rows):
        z, rx, ry = row[:3]; k = row[3] if len(row) > 3 else 1.0; line = []
        for j, u in enumerate(A):
            a = mid + half * u * k; big = 1 + 0.07 * (rnd(i + seed, j * 2.3) - 0.5); low = jag * (2.2 * (j % 2) - 0.6) if i == len(rows) - 1 else 0
            line.append((rx * big * math.cos(a), ry * big * math.sin(a), z - low))
        G.append(line)
    return slab(G, lambda p: (p[0], p[1] * 0.7, 1.2), thick, seed)


def spike(at, d, l, r, seed=0, m=ICE, lt=LT, n=6, sh=0.42): return facet(-0.12 * l, l, r, m, lt, n, 0.7, sh, at, d, seed * 0.9)


def lump(at, r, seed, n=8):
    """A boulder of rime: an uneven faceted ball."""
    rows = []; k = R(5, 4); n = R(n, 6)
    for i in range(k + 1): t = pi * (0.03 + 0.94 * i / k); rows.append(np.array([(at[0] + r[0] * math.sin(t) * math.cos(a) * (0.86 + 0.3 * rnd(i + seed, j)), at[1] + r[1] * math.sin(t) * math.sin(a) * (0.86 + 0.3 * rnd(j + seed, i)), at[2] - r[2] * math.cos(t) * (0.92 + 0.16 * rnd(seed, i * 3 + j))) for j, a in enumerate(ang(n))]))
    q = solid_out(skin(rows, ICE)); return tint(q, seed)


def ice_armor():
    def crust():
        q = Part()
        q.add(round_(-1.5, 1.5, [(33.0, 8.8, 14.0, 0.7), (29.0, 12.4, 17.0), (24.0, 12.0, 16.0), (19.0, 11.6, 14.8), (15.4, 11.6, 14.6, 0.9)], R(9, 7), 61, 1.5, 1.6))
        q.add(*[lump((9.5 * math.cos(a), 13.6 * math.sin(a), z), (3.6, 3.8, 3.2), 70 + i) for i, (a, z) in enumerate(((0.5, 30), (-0.6, 27), (1.1, 23), (-1.15, 31.5), (0.05, 21), (-0.9, 20)))])
        for i, (a, l) in enumerate(((-0.9, 5.5), (-0.45, 8), (0.0, 6), (0.4, 9), (0.85, 6.5))): q.add(spike((11.4 * math.cos(a), 14.4 * math.sin(a), 16.6), (0.12 * math.cos(a), 0.12 * math.sin(a), -1), l, 1.5, i, RIMEDK, LT))  # (icicles off its hem)
        return q
    def hump():
        q = Part(); q.add(lump((-7.0, 0, 33.0), (9.0, 13.5, 8.0), 81, n=10), lump((-9.5, 7.5, 26.0), (6.0, 7.0, 7.0), 83), lump((-9.5, -7.0, 25.0), (6.0, 7.0, 7.5), 84), lump((-9.0, 0, 19.0), (5.5, 8.0, 5.5), 85))
        q.add(lump((-1.0, 17.0, 34.5), (7.6, 7.4, 6.6), 86, n=9), lump((-1.0, -16.6, 33.6), (6.6, 6.6, 5.8), 87, n=9)); return q
    def skirt():
        q = round_(0, tau, [(17.5, 11.6, 13.2), (12.0, 13.8, 14.8), (7.0, 15.6, 16.4), (3.4, 17.0, 17.8)], R(17, 11), 91, 1.4, 1.0); q.add(*[lump((16.4 * math.cos(a), 17.0 * math.sin(a), 3.0), (3.8, 3.8, 3.4), 95 + i) for i, a in enumerate(np.arange(9) * tau / 9 + 0.2)]); return q
    def mask():  # a beard of icicles under his eyes, rime heaped on the brim, more hanging off it
        q = Part(); brim = lambda a, r: (r * 0.82 * math.cos(a) if math.cos(a) > 0 else r * math.cos(a), r * math.sin(a), 43.0 + 0.27 * r * math.cos(a))
        for i, a in enumerate(np.linspace(-1.15, 1.15, 9)): l = 8.0 - 2.6 * abs(a) + (1.8 if i % 2 else 0); q.add(spike((6.9 * math.cos(a) + 0.6, 7.0 * math.sin(a), 36.2), (0.25 * math.cos(a), 0.2 * math.sin(a), -1), l, 1.35, i, ICE, RIME))
        for i, a in enumerate(np.arange(9) * tau / 9 + 0.35):
            x, y, z = brim(a, 13.0); q.add(lump((x, y, z + 1.2), (3.3, 3.5, 2.0), 105 + i, n=7)); x, y, z = brim(a + 0.25, 13.8); q.add(spike((x, y, z), (0.1 * math.cos(a), 0.1 * math.sin(a), -1), 3.2 + 2.8 * rnd(i, 4), 0.95, i, ICE, RIME))
        return q
    def claw():
        q = Part(); q.add(lump((15.0, 0, 1.5), (5.2, 6.2, 6.2), 121), lump((20.0, 0, 0.6), (5.4, 6.8, 6.8), 122)); return q
    W = lambda x, y, z: 1.0
    return dict(crust=crust(), hump=hump(), skirt=(skirt(), hang(20.0, 2.6)), mask=mask(), claw=(claw(), W), quill=facet(-1.0, 10, 1.15, ICE, RIME, 5, 0.7, 0.34))


if __name__ == '__main__': main(dict(IceArmor=lambda o, n: write_model(o, n, ice_armor, free=('claw', 'quill'))))

"""MOCKUP: the two looks of the Tank Elementalist's ice armour (Docs/FrostNovaRework.md), for Tools/Preview/ShotIceMock.cs; not in the game.

  python ice_armour_looks.py <folder>      QUICK=1: only the finest level
In the heroes' frame (hero_kit.py; the tank's build), so each piece hangs on the bone it is worn on:
  IcePlate  breast back (chest), pad (chest, his right), vam (forearm, from the shoulder along x), tass0-5 (hips, ahead and on round him; they hang as his robe does), crown (head)
  IceHide   crust (chest), hump (chest), skirt (hips), mask (head), claw (forearm), quill 10 (along x from its root)"""
from weapon_kit import *
from ability_kit import write_model, main
from hero_kit import ang, hang, unit

WDT = 1.2
ICE = hx(0x52a6d6, 0.8); LT = hx(0xa8dcf4, 0.9); DK = hx(0x2568a4, 0.8); DP = hx(0x163f78, 0.7); GL = lit(0.50, 0.90, 1.0); RIME = hx(0x8fc2de, 0.25); RIMEDK = hx(0x3f83b4, 0.45)
CUT = ('cut',); GROWN = ('grown',)


def shade(n, u, seed, grown=False):
    """A facet's colour: the way it looks (a cut stone: each face one tone), paler toward its top; `grown`: rime on what looks up, deep ice under it."""
    n = unit(n); w = 0.5 + 0.5 * float(n @ unit((0.45, -0.5, 0.75))) + 0.16 * (rnd(seed, seed * 1.3) - 0.5)
    if grown: w = ss(0.30, 0.95, 0.5 + 0.5 * n[2] + 0.22 * (rnd(seed, 3.1) - 0.5) + 0.1 * u); return RIMEDK.mix(ICE, ss(0, 0.45, w)).mix(RIME, ss(0.35, 0.9, w))
    w = ss(0.1, 1.0, 0.72 * w + 0.28 * u); return DP.mix(DK, ss(0, 0.35, w)).mix(ICE, ss(0.25, 0.65, w)).mix(LT, ss(0.62, 1.0, w))


def tint(q, seed, grown=False, only=None):
    lo, hi = q.v[:, 2].min(), q.v[:, 2].max()
    for k, t in enumerate(q.f):
        if only is not None and q.m[k] is not only: continue
        v = q.v[list(t)]; q.m[k] = shade(np.cross(v[1] - v[0], v[2] - v[0]), (v[:, 2].mean() - lo) / max(0.1, hi - lo), k * 1.7 + seed, grown)
    return q



def slab(G, out, thick, seed, cols=CUT, edge=LT):
    """A plate cut from ice: G[i][j] its outer corners (top down, across), each face in a shade of its own; `out(p)`: which way is out at p."""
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
    return tint(q, seed, cols is GROWN, face)


def round_(a0, a1, rows, cols, seed, thick=1.1, keel=0.0, jag=0.7, side=1.0, colset=CUT):
    """A plate round the body from angle a0 to a1 (0: ahead): rows of (z, ahead, aside[, how much narrower]), a keel down its middle, its lower edge in points."""
    A = np.linspace(-1, 1, cols); mid, half = (a0 + a1) / 2, (a1 - a0) / 2; G = []
    for i, row in enumerate(rows):
        z, rx, ry = row[:3]; k = row[3] if len(row) > 3 else 1.0; line = []
        for j, u in enumerate(A):
            a = mid + half * u * k; big = 1 + (0.07 if colset is GROWN else 0.018) * (rnd(i + seed, j * 2.3) - 0.5) + keel * (1 - abs(u)) ** 1.5; low = jag * (2.2 * (j % 2) - 0.6) if i == len(rows) - 1 else 0
            line.append((rx * big * math.cos(a), ry * big * math.sin(a) * side, z - low))
        G.append(line)
    return slab(G, lambda p: (p[0], p[1] * 0.7, 0.12 * 10), thick, seed, colset)


def spike(at, d, l, r, seed=0, m=ICE, lt=LT, n=6, sh=0.42): return facet(-0.12 * l, l, r, m, lt, n, 0.7, sh, at, d, seed * 0.9)
def vein(p, r=0.3): return tube(p, r, on(GL, 1.4), 4)


# --- Glacier Plate: cut like armour -----------------------------------------------------------------------------------------

def plate_():
    def breast():
        q = round_(-1.28, 1.28, [(33.6, 8.4, 14.2, 0.62), (30.4, 12.0, 17.0, 0.9), (26.0, 13.0, 16.6), (21.6, 11.0, 14.6, 0.92), (17.6, 10.6, 14.0, 0.7)], 7, 3, 1.3, 0.14, 1.0)
        q.add(spike((12.6, 0, 27.4), (0.95, 0, 0.5), 6.4, 2.5, 1, LT, LT), *[spike((11.2, s * 5.6, 28.6), (0.8, s * 0.35, 0.8), 4.6, 1.7, 2 + s) for s in (-1, 1)])
        for s in (-1, 1): q.add(vein([(14.3, s * 0.6, 25.4), (13.0, s * 4.6, 22.6), (10.8, s * 8.4, 24.6)]), vein([(12.6, s * 0.5, 22.0), (11.4, s * 3.8, 19.4)], 0.24))
        return q
    def back():
        q = round_(pi - 1.2, pi + 1.2, [(33.8, 9.0, 13.6, 0.7), (30.0, 12.0, 16.4, 0.95), (25.0, 12.0, 16.0), (20.6, 10.6, 14.2, 0.9), (17.2, 10.6, 13.6, 0.7)], 7, 11, 1.3, 0.1, 1.0)
        for i, (y, z, l) in enumerate(((0, 30.5, 13), (-4.4, 28.6, 10), (4.4, 28.6, 10), (-8.2, 30.4, 8), (8.2, 30.4, 8), (0, 24.6, 8.5))): q.add(spike((-11.4, y, z), (-0.8, y * 0.05, 0.85), l, 1.9 if i else 2.5, i))
        return q
    def pad():
        q = Part()
        for i, (dy, z, rx, ry, h) in enumerate(((0, 35.2, 8.2, 7.4, 4.4), (1.8, 32.6, 9.2, 8.4, 4.4), (3.0, 29.6, 9.0, 8.4, 4.0))):  # (three lames, the top one over the next)
            A = np.linspace(-1.15, 1.15, 7); G = []
            for k, (e, out) in enumerate(((0.0, 0.25), (0.45, 0.72), (1.0, 1.0))):
                G.append([(rx * math.sin(a) * (0.55 + 0.45 * out) * (1 + 0.05 * (rnd(i, k + j) - 0.5)), 12.9 + dy + (ry + 0.8) * out * math.cos(a) * (1.06 if j == 3 else 1), z + 3.6 - h * 1.25 * e - (1.0 * (j % 2) if k == 2 else 0) + (1.2 * (1 - abs(a)) if k == 0 else 0)) for j, a in enumerate(A)])
            q.add(slab(G, lambda p: (p[0], p[1] - 9, 7.0), 1.2, 21 + i))
        for i, (x, y, z, d, l, r) in enumerate(((0, 16.5, 38.0, (-0.1, 0.55, 1), 14.5, 2.9), (5.0, 16.8, 36.4, (0.35, 0.6, 0.9), 9.0, 2.1), (-5.0, 16.4, 36.6, (-0.6, 0.55, 0.85), 10.0, 2.1), (1.5, 21.4, 31.8, (0.2, 1, 0.45), 7.0, 1.8))): q.add(spike((x, y, z), d, l, r, i))
        return q
    def vam():
        q = Part(); n = 6
        rows = [(13.6, 5.0), (16.0, 6.4), (20.0, 6.0), (23.0, 6.8), (24.6, 5.2)]; rings = [np.array([(x + 0.5 * (rnd(j, i) - 0.5), r * (1 + 0.1 * (rnd(i, j) - 0.5)) * math.cos(a + 0.3 * (i % 2)), r * (1 + 0.1 * (rnd(j, i) - 0.5)) * math.sin(a + 0.3 * (i % 2))) for j, a in enumerate(ang(n))]) for i, (x, r) in enumerate(rows)]
        q.add(tint(solid_out(skin(rings, ICE)), 31))
        q.add(spike((15.0, 0, 5.4), (-0.75, 0, 0.8), 10.0, 2.2, 1), spike((19.5, 0, 5.2), (-0.6, 0, 0.9), 7.0, 1.8, 2), vein([(15, 5.9, 1.5), (18, 6.3, 0), (23, 6.6, 1.0)]), vein([(15, -5.9, 1.5), (18, -6.3, 0), (23, -6.6, 1.0)])); return q
    def tass():
        q = round_(-0.47, 0.47, [(20.2, 11.4, 11.4, 0.85), (15.2, 13.6, 13.6), (10.0, 15.6, 15.6), (5.6, 16.8, 16.8, 0.72)], 5, 41, 1.2, 0.07, 1.4); q.add(spike((14.6, 0, 14.0), (0.9, 0, 0.35), 3.8, 1.9, 2, LT), vein([(15.2, -2.6, 12.0), (16.9, 0, 9.0), (15.2, 2.6, 12.0)], 0.26)); return q
    def crown():  # on the brim of his hat (tipped back: its front is higher), tallest ahead
        q = Part(); n = 13; brim = lambda a, r: (r * 0.80 * math.cos(a) if math.cos(a) > 0 else r * math.cos(a), r * math.sin(a), 43.0 + 0.30 * r * 0.9 * math.cos(a))
        for i in range(n):
            a = tau * i / n; f = 0.5 + 0.5 * math.cos(a); l = 7.0 + 8.0 * f ** 2 + (3.0 if i % 2 == 0 else 0); q.add(spike(brim(a, 12.8), (0.34 * math.cos(a) - 0.1, 0.42 * math.sin(a), 1), l, 1.9 + 0.8 * f, i, ICE if i % 2 else DK.mix(ICE, 0.5)))
        A = ang(20); G = [[np.array(brim(a, 12.4 + w)) + (0, 0, h) for a in np.append(A, 0)] for w, h in ((-0.6, 2.4), (1.9, 1.0), (1.6, -1.2))]; q.add(slab(G, lambda p: (p[0], p[1], 3), 1.0, 51)); q.add(gem((11.9, 0, 45.8), (1, 0, 0.3), 2.1, 2.7, GL, 2.2, LT)); return q
    W = lambda x, y, z: 1.0
    return dict(breast=breast(), back=back(), pad=pad(), vam=(vam(), W), crown=crown(), **{'tass%d' % i: (tass().turn('z', i * tau / 6), hang(20.0, 2.6)) for i in range(6)})


# --- Icicle Hide: grown, not made --------------------------------------------------------------------------------------------

def lump(at, r, seed, cols=None, n=8):
    """A boulder of rime: an uneven faceted ball."""
    rows = []; k = 5
    for i in range(k + 1): t = pi * (0.03 + 0.94 * i / k); rows.append(np.array([(at[0] + r[0] * math.sin(t) * math.cos(a) * (0.86 + 0.3 * rnd(i + seed, j)), at[1] + r[1] * math.sin(t) * math.sin(a) * (0.86 + 0.3 * rnd(j + seed, i)), at[2] - r[2] * math.cos(t) * (0.92 + 0.16 * rnd(seed, i * 3 + j))) for j, a in enumerate(ang(n))]))
    q = solid_out(skin(rows, ICE)); return tint(q, seed, True)


def hide():
    def crust():
        q = Part()
        q.add(round_(-1.5, 1.5, [(33.0, 8.8, 14.0, 0.7), (29.0, 12.4, 17.0), (24.0, 12.0, 16.0), (19.0, 11.6, 14.8), (15.4, 11.6, 14.6, 0.9)], 9, 61, 1.5, 0.03, 1.6, colset=GROWN))
        q.add(*[lump((9.5 * math.cos(a), 13.6 * math.sin(a), z), (3.6, 3.8, 3.2), 70 + i) for i, (a, z) in enumerate(((0.5, 30), (-0.6, 27), (1.1, 23), (-1.15, 31.5), (0.05, 21), (-0.9, 20)))])
        for i, (a, l) in enumerate(((-0.9, 5.5), (-0.45, 8), (0.0, 6), (0.4, 9), (0.85, 6.5))): q.add(spike((11.4 * math.cos(a), 14.4 * math.sin(a), 16.6), (0.12 * math.cos(a), 0.12 * math.sin(a), -1), l, 1.5, i, RIMEDK, LT))  # (icicles off its hem)
        return q
    def hump():
        q = Part(); q.add(lump((-7.0, 0, 33.0), (9.0, 13.5, 8.0), 81, n=10), lump((-9.5, 7.5, 26.0), (6.0, 7.0, 7.0), 83), lump((-9.5, -7.0, 25.0), (6.0, 7.0, 7.5), 84), lump((-9.0, 0, 19.0), (5.5, 8.0, 5.5), 85))
        q.add(lump((-1.0, 17.0, 34.5), (7.6, 7.4, 6.6), 86, n=9), lump((-1.0, -16.6, 33.6), (6.6, 6.6, 5.8), 87, n=9)); return q
    def skirt():
        q = round_(0, tau, [(17.5, 11.6, 13.2), (12.0, 13.8, 14.8), (7.0, 15.6, 16.4), (3.4, 17.0, 17.8)], 17, 91, 1.4, 0.0, 1.0, colset=GROWN); q.add(*[lump((16.4 * math.cos(a), 17.0 * math.sin(a), 3.0), (3.8, 3.8, 3.4), 95 + i) for i, a in enumerate(np.arange(9) * tau / 9 + 0.2)]); return q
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


if __name__ == '__main__': main(dict(IcePlate=lambda o, n: write_model(o, n, plate_, free=('vam',) + tuple('tass%d' % i for i in range(6))), IceHide=lambda o, n: write_model(o, n, hide, free=('claw', 'quill'))))

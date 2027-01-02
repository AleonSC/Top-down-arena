"""The Eclipse's faction, the Penumbral Court, in Blender: sun cultists in umber and gold, a knight of the moon and the two who serve the dark
between them, a walking sundial, two small stars.
`Tools/Blender/build.sh penumbral [Ember ...]` writes Assets/Resources/Models/<Name>.bytes; posed by Game/Views/Models/PenumbralBlender.cs.

Groups (the pose code places them, round their own middle or joint unless said):
  Ember         flame, heart, core, halo (their weight: how far up), mask (its face, where it is on the flame), ember
  Nova          star, spike (along x, its foot on the star), eyes, mouth (where they are on it)
  CoronaPriest, Heliograph, DuskLobber, Sickle   robe (its weight: how far down it hangs), chest, hood: where they stand; sleeve (24 long
                along x), hand (a right one: open, palm up, or shut round a rod along y)
    CoronaPriest  crown (its ring, seen along x), blade, wave (its rays: along x, out from the ring), orb (the small sun in a hand)
    Heliograph    mirror, glass (seen along x)
    DuskLobber    night, ring (round z)
    Sickle        crescent (the grip at 0 along z, its edge toward x)
  Moonward      hips, chest, helm, cape, skirt: where they stand; pad; thigh, shin, upper, fore along x from the joint, z the way it bends;
                boot, fist; moon (10 across its half)
  Gnomon        slab (round the middle of its dial's height), hand (seen along x), foot, lamp, sun (made for a sun 7 across its half)"""
from shapes import *
from hive import best, far, claw, unit, orient_out, dome, curve
from infall import section, hooped, onring, sleeve_, spread, closed

CLOTH = Mat(0.36, 0.235, 0.14, 0.08); CLOTHLT = Mat(0.55, 0.36, 0.20, 0.1); CLOTHDK = Mat(0.155, 0.10, 0.07, 0.08); IVORY = Mat(0.93, 0.85, 0.68, 0.12); SKIN = Mat(0.80, 0.67, 0.54, 0.2); NAIL = Mat(0.93, 0.68, 0.25, 0.75)
GOLDLT = Mat(1.0, 0.85, 0.47, 0.8); BRONZE = Mat(0.42, 0.265, 0.12, 0.65); LEATHER = Mat(0.30, 0.18, 0.105, 0.3)
SUN = lit(1.0, 0.95, 0.80); FLARE = lit(1.0, 0.76, 0.30); FIRE = lit(1.0, 0.52, 0.20)
MOON = Mat(0.78, 0.81, 0.89, 0.1); MOONLIT = lit(0.88, 0.90, 1.0); STEEL = Mat(0.54, 0.575, 0.70, 0.95); STEELLT = Mat(0.88, 0.91, 1.0, 1.0); STEELDK = Mat(0.27, 0.285, 0.40, 0.75); SILVER = Mat(0.86, 0.88, 0.97, 0.7)
DUSK = Mat(0.40, 0.30, 0.68, 0.1); DUSKLT = Mat(0.61, 0.48, 1.0, 0.15); DUSKDK = Mat(0.17, 0.12, 0.31, 0.08); LILAC = Mat(0.76, 0.66, 1.0, 0.3)


# --- Signs ----------------------------------------------------------------------------------------------------------------

def spar(x0, x1, w, h, m, dark=None, wave=0.0, k=9, back=True, foot=0.7, at=0.22):
    """A ray along x: four-sided, a ridge down it (toward z), `w` wide and `h` high at its widest (`at` of its way), drawn out to a point; `wave`:
    how far it winds like a flame."""
    n = R(k, 5) if wave else 3 if far() else 4; u = np.linspace(0, 1, n); rr = np.interp(u, [0, at, 1], [foot, 1, 0.03]) if not wave else np.interp(u, [0, at, 0.6, 1], [foot, 1, 0.72, 0.03])
    P = np.stack([x0 + (x1 - x0) * u, wave * np.sin(2.1 * pi * u) * (0.35 + 0.65 * u), 0 * u], 1); d = np.gradient(P, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; rings = []
    for i in range(n): s = np.array([-d[i][1], d[i][0], 0]); rings.append(np.array([P[i] + s * w * rr[i], P[i] + np.array([0, 0, h * rr[i]]), P[i] - s * w * rr[i], P[i] - np.array([0, 0, h * rr[i] * (1 if back else 0.05)])]))
    q = skin(rings, m, True, False)
    if dark is not None: q.m = [dark if i % 4 in (1, 2) and i < 4 * (n - 1) else k for i, k in enumerate(q.m)]
    return q


def upright(q, a, r=0.0, x=0.0):
    """A ray made along x, standing out at the angle `a` round x (its ridge toward +x)."""
    return q.aim((x, r * math.cos(a), r * math.sin(a)), (0, math.cos(a), math.sin(a)), (1, 0, 0))


def sun(r, m=GOLD, core=None, n=8, bias=0.0, high=0.5):
    """A rayed sun seen along x, `r` to the tips of its longer rays."""
    m = on(m, bias); q = Part(); r0 = r * 0.46
    if far(): return q.add(lathe([(0, r0 * 1.5), (high, 0.01)], m, 8 / Q.k, False, False))
    q.add(lathe([(0, r0), (high * 0.8, r0 * 0.93), (high, r0 * 0.70), (high * 0.7, r0 * 0.62)], m, 16, False, False), lathe([(high * 0.7, r0 * 0.62), (high * 1.25, r0 * 0.40), (high * 1.4, 0.01)], on(core or m, bias + 0.3), 12, False, False))
    for i in range(n): q.add(upright(spar(r0 * 0.98, r if i % 2 == 0 else r * 0.78, r * 0.17, high * 0.7, m, back=False, foot=1.0, at=0.05), i * tau / n + pi / 2))
    return q


def moonlet(r, m=SILVER, bias=0.0, deep=0.55, turn=0.0, high=0.5):
    """A crescent seen along x, its horns to +z turned by `turn`, a ridge along it."""
    n = R(15, 7); a = np.linspace(-2.45, 2.45, n); w = 2 * r * (1 - deep) * np.sin(np.linspace(0.02, pi - 0.02, n)) ** 0.85 * 0.62; m = on(m, bias); f = lambda rr, x: np.array([(x if np.isscalar(x) else x[i], rr[i] * math.cos(a[i] - pi / 2 + turn), rr[i] * math.sin(a[i] - pi / 2 + turn)) for i in range(n)])
    A, B, C = f(np.full(n, r), 0.0), f(r - 0.45 * w, high * np.sin(np.linspace(0.02, pi - 0.02, n)) ** 0.5), f(r - w, 0.0); q = Part()
    for X, Y in ((A, B), (B, C)): q.add(orient(Part(np.vstack([X, Y]), [(i, i + 1, n + i + 1, n + i) for i in range(n - 1)], m), lambda c: (1, 0, 0)))
    return q


def star4(r, m, bias=0.0, high=0.3, thin_=0.24):
    """A four-pointed star seen along x."""
    v = [(0, r * (1 if i % 2 == 0 else thin_) * math.cos(i * pi / 4 + pi / 2), r * (1 if i % 2 == 0 else thin_) * math.sin(i * pi / 4 + pi / 2)) for i in range(8)] + [(high, 0, 0)]
    return orient(Part(v, [(i, (i + 1) % 8, 8) for i in range(8)], on(m, bias)), lambda c: (1, 0, 0))


# --- Cloth ----------------------------------------------------------------------------------------------------------------

def sheet(prof, n, rows, fold=0.06, folds=9, seed=1.0, cut=None, zig=None, tear=None):
    """Cloth hung round the body: prof [(down 0..1, z, half depth, half width, how far ahead)], a row at each of `rows` down it. `cut(a)`: how
    much of its fall is cut away at the angle a from ahead; `zig` (row, by): that row up and down by turns, a hem of rays below it."""
    K = [p[0] for p in prof]; F = [curve(K, [p[j] for p in prof]) for j in (1, 2, 3, 4)]; G = []
    for i, u0 in enumerate(rows):
        row = []
        for j in range(n):
            a = tau * j / n; u = u0 + (zig[1] * (1 if j % 2 else -1) if zig and zig[0] in (i, i - len(rows)) else 0.0); z, rx, ry, cx = (f(u) for f in F); h = (cut(a) if cut else 0.0) * ss(0.25, 1, u) + (tear * tatter(j, n, 1.0, seed, folds) * ss(0.4, 1, u) * ss(0.3, 0.9, abs(math.atan2(math.sin(a), math.cos(a)))) if tear else 0.0)
            f = 1 + (fold * math.sin(folds * a + seed + 1.3 * u) + 0.35 * fold * math.sin(4 * a + 2.4 * u + seed)) * ss(0.08, 1, u); row.append((cx + rx * f * math.cos(a), ry * f * math.sin(a), prof[0][1] + (z - prof[0][1]) * (1 - h)))
        G.append(row)
    return np.array(G)


def laid(g, m, inner, trim=None, cord=0.42, thick=0.6, rows=1, cord_m=None):
    """The sheet as cloth: its last `rows` dyed `trim`, a cord along its hem."""
    r, n = g.shape[:2]; q = surf(g, m, thick, None if far() else inner, True, middle(g), wall=trim or m)
    if trim is not None:
        for i in range(n * (r - 1 - rows), n * (r - 1)): q.m[i] = trim
        if fine() and cord: q.add(tube(np.array(g[-1]), cord, on(cord_m or trim, 0.7), 5, closed=True))
    q.g = g; return q


def points(n, deep, a0=0.0):
    """A hem cut in `n` rays, one of them ahead."""
    return lambda a: deep * abs(((a - a0) / tau * n + 0.5) % 1.0 - 0.5) * 2


def down(k): return [*np.linspace(0, 0.86, k - 1), 1.0]


BODY = [(0, 31.5, 5.6, 7.6, 0), (0.22, 25, 6.3, 7.6, 0.1), (0.42, 19, 7.0, 8.2, 0.0), (0.72, 9, 10.6, 11.4, -1.0), (1, 0.6, 14.0, 14.6, -2.4)]

def robe(m, inner, trim, prof=BODY, folds=9, fold=0.055, seed=1.0, rays=True, tear=None):
    """To the floor, its hem a band of rays in `trim`."""
    n = 13 if far() else 2 * R(23, 11); r = [0, 0.4, 0.75, 1.0] if far() else [*np.linspace(0, 0.74, R(9, 4)), 0.85, 1.0]
    q = laid(sheet(prof, n, r, fold, folds, seed, zig=(-2, 0.055) if rays and not far() else None, tear=tear), m, inner, trim, 0.46); q.tree0 = Part(q.g.reshape(-1, 3), [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(len(r) - 1) for j in range(n)], m).tree(); return q


def stole(T, half, z0, z1, m, edge, spread_=0.0, off=0.75, point=2.6, bias=1.0, a0=0.0):
    """A long strip down the front, bright-edged, its foot cut to a point."""
    w = (-1, -0.78, 0, 0.78, 1) if not far() else (-1, 0, 1); c = [[(a0 + half * (1 + spread_ * v) * k, z0 + (z1 - z0) * v - point * (1 - abs(k)) * (v > 0.99)) for k in w] for v in np.linspace(0, 1, R(9, 4))]; q = cloth(T, c, off, 0.6, on(m, bias))
    if not far():
        for i in range(len(c) - 1): q.m[i * 4] = q.m[i * 4 + 3] = on(edge, bias + 0.4)
    return q


def put(T, q, a, z, off=0.9):
    """A sign on cloth at the angle a and the height z."""
    at, out = spot(T, a, z, off); return q.aim(at, out)


def cowl(m, void, trim, tip, wide=1.0, trim_r=0.8, brow=2.4, folds=0.045, inner=None):
    """A deep hood looking along x, the face's middle at 0, its peak along `tip` behind; its rim rolled in `trim`."""
    n, st = R(30, 9), R(17, 6); path = [(7.0, 0, -0.4), (4.6, 0, 0.4), (0.4, 0, 1.0), (-3.6, 0, 2.6)] + list(tip); k = np.linspace(0, 1, len(path)); u = np.linspace(0, 1, st)
    W = [6.3, 7.4, 8.0, 7.0] + list(np.linspace(5.0, 0.3, len(tip))); H = [7.4, 8.4, 8.8, 7.8] + list(np.linspace(5.4, 0.3, len(tip))); P = smooth_path(path, st); W = np.interp(u, k, W) * wide; H = np.interp(u, k, H); d = np.gradient(P, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; y = np.array([0, 1.0, 0]); g = []
    for i in range(st):
        up = np.cross(d[i], y); up = up if up @ (0.5, 0, 1) > 0 else -up; row = []
        for j in range(n):
            a = tau * j / n + pi / 2; c, q = math.cos(a), math.sin(a); f = 1 + folds * math.sin(a * 5 + 7 * u[i]) * ss(0.08, 0.35, u[i]) * fine(); lean = (brow * max(0, q) ** 2 - 1.9 * max(0, -q) ** 1.5) * (1 - ss(0, 0.28, u[i]))
            row.append(P[i] + y * W[i] * c * f + up * H[i] * q * f * (1 + 0.15 * max(0, q) ** 6) + np.array([lean, 0, 0]))
        g.append(row)
    g = np.array(g); q = surf(g, m, closed=True, mid=P); lip = g[0]; mid = lip.mean(0)
    A, B, C = mid + (lip - mid) * 0.90 + (0.1, 0, 0), mid + (lip - mid) * 0.80 + (-1.8, 0, 0), mid + (lip - mid) * 0.62 + (-4.6, 0, 0); into = lambda c: (1.0, *(-(c - mid)[1:] * 0.3))
    if not far(): q.add(orient(skin([A, B], inner or trim.mix(VOID, 0.72, glow=False), False, False), into), orient(skin([B, C], void, False, False), into))
    else: q.add(orient(skin([A, C], void, False, False), into))
    q.add(orient(Part(np.vstack([C, C.mean(0)[None]]), [(j, (j + 1) % n, n) for j in range(n)], void), lambda c: (1, 0, 0))); q.add(tube(lip + (0.1, 0, 0), trim_r, on(trim, 1.0), 7, closed=True, up=(1, 0, 0), least=3)); q.lip = g; return q


def gaze(m, y=2.7, z=0.2, x=5.4, w=1.55, h=1.0, tilt=0.30, halo_m=None):
    """Two eyes lit in the dark of a hood: long ovals leaning in."""
    q = Part()
    for s in (-1, 1):
        n = 10 if not far() else 5; o = [(w * math.cos(t) * math.cos(tilt) - h * math.sin(t) * math.sin(tilt) * 1.0, w * math.cos(t) * math.sin(tilt) + h * math.sin(t) * math.cos(tilt)) for t in np.arange(n) * tau / n]; o = [(s * a, b) for a, b in o][::s]
        q.add(plate(o, 0.25, on(m, 2.4)).drop(lambda c: c[0] < -0.2).move(x, s * y, z))
        if halo_m is not None and fine(): q.add(ball((x - 0.4, s * y, z), (0.5, w * 1.7, h * 1.9), on(halo_m.but(alpha=0.30), 2.0), 10, 5))
    return q


HEAD = lambda q, up=0.42: q.scale(0.95).turn('y', -up).move(1.2, 0, 40.8)  # (a head's own frame to where it stands: looking up a little, at you)
PEAK = ((-6.6, 0, 6.4), (-9.8, 0, 10.8), (-13.8, 0, 12.0), (-17.4, 0, 8.8))  # standing up behind, its tip fallen over
hangs = lambda x, y, z: min(1.0, max(0.0, (27.0 - z) / 27.0))


def trunk(m, wide=1.0): return loft([(21, 0, 6.4, 7.7 * wide), (26, 0.2, 7.0, 9.4 * wide), (31, 0.2, 7.0, 10.4 * wide), (33.6, -0.4, 5.2, 7.4 * wide), (35.6, -1.2, 3.6, 4.6)], m, 18, False, True)


def cape(m, inner, trim, cut=None, n=48, low=25.0, wide=14.6, fold=0.03, folds=8, seed=2.0, rows=6, tear=None, cord=0.46, deep=10.6, dip=3.4, front=0.0, neck=36.6):
    """Over the shoulders: a mantle, its collar `dip` lower under the chin; `front`: how much shorter it falls over the arms."""
    prof = [(0, neck, 4.2, 5.2, -1.2), (0.30, neck - 2.0, 7.4, 10.0, -0.3), (0.64, neck - 5.4, 9.4, wide * 0.92, -0.2), (1, low, deep, wide, -0.6)]; k = down(R(rows, 3)); less = lambda a: (cut(a) if cut else 0.0) + front * max(0, math.cos(a) + 0.35) / 1.35
    g = sheet(prof, n, k, fold, folds, seed, less, tear=tear)
    for i, u in enumerate(k):
        for j in range(n): c = max(0, math.cos(tau * j / n)); g[i][j] += np.array([0.9 * c, 0, -dip * c ** 1.5]) * (1 - ss(0, 0.62, u))
    return laid(g, m, inner, trim, cord)


def rays(T, k, w, z0, z1, m, a0=0.0, off=0.35, bias=0.9):
    """A sunburst let into a mantle: `k` rays round it from the neck down to its hem, but for the front, where it falls short."""
    q = Part()
    for i in range(k):
        a = a0 + i * tau / k; low = (1 - 0.45 * max(0, math.cos(a)))
        if math.cos(a) < 0.5: q.add(cloth(T, [[(a + w * (1 - v) * s, z0 - 2.2 * max(0, math.cos(a)) + (z1 - z0) * v * low) for s in (-1, 0, 1)] for v in (0, 0.5, 0.97)], off, 0.3, on(m, bias)))
    return q


# --- The stars ------------------------------------------------------------------------------------------------------------

def tongue(p, r, m0, m1, m2=None, flat=0.55, n=8, k=11, up=None, full=0.30):
    """A lick of flame along a path: full low down, drawn out to a curling point; from `m0` at its foot to `m1`."""
    P = smooth_path(p, R(k, 5)); u = np.linspace(0, 1, len(P)); w = r * np.where(u < full, np.sqrt(np.maximum(0.05, 1 - (1 - u / full) ** 2 * 0.80)), np.maximum(0.02, (1 - (u - full) / (1 - full)) ** 0.95 * (1 + 0.55 * (u - full) / (1 - full))))
    out = up if up is not None else unit(P[len(P) // 2] * np.array([1, 1, 0]) + 1e-3); q = tube(P, w, m0, n, up=out, flat=flat, least=5); k = sides(n, 5); q.m = [m0.mix(m1, ss(0.12, 0.92, min(i // k, len(P) - 2) / (len(P) - 2))) for i in range(len(q.f))]; return q


def ember():
    """A living flame: petals of fire folded up round a small pale face, the tallest swept back off its brow; the mark of the sun on it."""
    HOT = Mat(1.0, 0.83, 0.42, 0.25); MID = Mat(1.0, 0.62, 0.22, 0.25); TIP = Mat(0.93, 0.31, 0.10, 0.25); lick = lambda x, y, z: ss(-6, 30, z); q, h = Part(), Part()
    L = [(1.02, 22, 6.4, 0.8), (-1.02, 22, 6.4, 0.8), (1.82, 27, 7.4, 1.5), (-1.82, 27, 7.4, 1.5), (2.55, 24, 7.4, 2.4), (-2.55, 24, 7.4, 2.4), (pi, 30, 8.0, 3.4)] if not far() else [(1.3, 22, 7.4, 1.0), (-1.3, 22, 7.4, 1.0), (2.4, 25, 8.4, 2.4), (-2.4, 25, 8.4, 2.4)]
    for i, (a, l, r, b) in enumerate(L):  # the outer petals: rooted under it, bellied out, their tips flicked out
        d = np.array([math.cos(a), math.sin(a), 0]); s = 0.96 if i % 2 else 1.04
        q.add(tongue([d * 3.0 + (0, 0, -14.0), d * 11.0 + (0, 0, -10.0), d * 14.8 + (-b * 0.4, 0, -1.0), d * 13.6 + (-b, 0, (l - 14) * 0.62 * s), d * 14.8 + (-b * 2.0, 0, (l - 14 + 6) * s)], r, MID, TIP, flat=0.46, n=9))
    for a, l, r, b in ((0.62, 27, 4.6, 5.0), (-0.62, 27, 4.6, 5.0), (1.5, 36, 6.2, 6.0), (-1.5, 36, 6.2, 6.0), (2.4, 34, 6.4, 8.0), (-2.4, 34, 6.4, 8.0)) if not far() else ((1.2, 32, 7.0, 5.0), (-1.2, 32, 7.0, 5.0)):  # the inner ones, over its brow
        d = np.array([math.cos(a), math.sin(a), 0]); h.add(tongue([d * 10.2 + (0, 0, -2.0), d * 11.6 + (0, 0, 5.0), d * 8.4 + (-b * 0.5, 0, 12.0), d * 5.0 + (-b * 1.1, 0, l * 0.62), d * 6.4 + (-b * 1.7, 0, l - 9)], r, HOT, MID.mix(TIP, 0.35), flat=0.5, n=9))
    for p, r in (([(0.6, 0, 1.0), (4.4, 0, 8.6), (1.2, 0, 17.0), (-6.6, 0, 25.0), (-10.6, 0, 36.0)], 8.6), ([(0, 4.4, 1.0), (3.8, 6.0, 7.6), (0.6, 6.6, 14.6), (-5.6, 5.4, 20.4), (-8.4, 8.0, 28.4)], 6.4), ([(0, -4.4, 1.0), (3.8, -6.0, 7.6), (0.4, -7.0, 13.6), (-5.0, -7.0, 18.6), (-9.6, -8.6, 25.4)], 6.4), ([(6.4, 1.6, 4.0), (10.0, 0.4, 8.6), (8.6, -2.2, 13.4), (3.6, -3.4, 17.4), (3.0, -1.4, 22.0)], 3.8)) if not far() else (([(0.6, 0, 1.0), (4.4, 0, 8.6), (1.2, 0, 17.0), (-10.6, 0, 36.0)], 10.0),):
        h.add(tongue(p, r, HOT, MID.mix(TIP, 0.45), flat=0.86, n=13, k=15, up=(1, 0, 0.2), full=0.34))  # the tall ones, swept back
    core = ball((0, 0, -3.0), (12.0, 12.0, 11.6), HOT.mix(MID, 0.5), 20, 12)
    mask = Part(); FACE = Mat(1.0, 0.93, 0.77, 0.06); SOOT = lit(0.17, 0.05, 0.04)
    mask.add(ball((0, 0, 0), (12.6, 12.2, 11.0), FACE, 26, 15).warp(lambda x, y, z: (x, y * (1 - 0.010 * z), z)).drop(lambda c: c[0] < 1.0))
    at = lambda y, z, o=0.0: (12.6 * math.sqrt(max(0.0, 1 - (y / 12.2) ** 2 - (z / 11.0) ** 2)) + o, y, z)
    for s in (-1, 1):
        o = [(2.05 * math.cos(t), 3.1 * math.sin(t) * (1 + 0.10 * math.sin(t))) for t in np.arange(R(16, 7)) * tau / R(16, 7)]; p = np.array(at(s * 4.7, 0.6)); mask.add(plate(o, 0.4, on(SOOT, 2.0)).aim(p + unit(p) * 0.35, (1, s * 0.42, 0.04)))
        if not far(): mask.add(ball(np.array(at(s * 4.7 + 0.8, 2.0, 0.75)), (0.4, 0.75, 0.95), on(SUN, 3.0), 8, 5), ball(np.array(at(s * 4.7 - 0.7, -0.9, 0.6)), (0.3, 0.35, 0.42), on(FIRE, 3.0), 6, 4))
        if fine(): c = np.array(at(s * 7.9, -2.9)); mask.add(lathe([(0.12, 1.7), (0.3, 1.1), (0.36, 0.01)], on(lit(1.0, 0.50, 0.24, alpha=0.45), 1.4), 12, False, False).aim(c, unit(c), (0, 0, 1)))
    if fine(): mask.add(tube([at(y, -3.7 - 0.55 * math.cos(y * 1.1), 0.12) for y in np.linspace(-1.5, 1.5, R(7, 4))], [0.12, 0.3, 0.36, 0.38, 0.36, 0.3, 0.12][:R(7, 4)] if best() else 0.3, on(SOOT, 2.0), 4, up=(1, 0, 0)))
    mask.turn('y', -0.30).move(1.6, 0, -2.6)
    mask.add(sun(3.4, GOLD, SUN, 8, 3.0, 0.8).turn('y', -0.95).move(12.0, 0, 7.6)) if not far() else None
    halo_ = fire_shell(50, 18.8, (-11, 0), lit(1.0, 0.55, 0.22, alpha=0.17))
    e = tongue([(0, 0, -3.4), (0.4, 0, -0.6), (-0.3, 0, 2.6), (-1.6, 0, 7.0)], 2.6, HOT.but(glow=True), FIRE, flat=0.9, n=6, k=6, up=(1, 0, 0))
    return dict(flame=q, heart=h, core=core, halo=halo_, mask=mask, ember=e), dict(flame=lick, heart=lick, halo=lambda x, y, z: ss(-8, 36, z))


def fire_shell(h, r, lean, m):
    """The light round a flame: a drop of it drawn out to a point."""
    n = sides(14, 6); g = []
    for v in np.linspace(0, 1, R(10, 5)) ** 1.1:
        t = max(0, (v - 0.30) / 0.70); w = max(0.03, r * (math.sqrt(max(0.02, 1 - (1 - v / 0.30) ** 2)) if v < 0.30 else (1 - t) ** 1.15 * (1 + 0.8 * t))); g.append(np.array([(lean[0] * v ** 1.8 + w * math.cos(a), lean[1] * v ** 1.8 + w * math.sin(a), -18.5 + h * v) for a in np.arange(n) * tau / n]))
    return skin(g, m, True, False)


def nova():
    """A small angry star about to go off: a gold sun with a scowl beaten into it, flares streaming round it, spikes of hot metal."""
    r = 14.5; BODY_ = Mat(0.99, 0.74, 0.26, 0.55); LT = Mat(1.0, 0.90, 0.58, 0.6); ORANGE = Mat(1.0, 0.52, 0.20, 0.45); RUST = Mat(0.74, 0.28, 0.08, 0.35); SOOT = lit(0.20, 0.05, 0.03)
    def star():
        f = lambda v: v / Q.k; b = ball((0, 0, 0), r, BODY_, 34, 20)
        if fine():  # brows, cheeks and chin raised out of it
            lump = [tube(smooth_path([(13.2, s * 1.0, 3.2), (13.6, s * 4.4, 5.8), (11.4, s * 8.6, 8.6)], 7), [1.5, 2.0, 2.2, 2.2, 1.9, 1.5, 0.9], BODY_, f(11)) for s in (-1, 1)] + [ball((11.4, s * 7.0, -3.2), (2.8, 3.4, 2.6), BODY_, f(14), f(9)) for s in (-1, 1)] + [ball((11.2, 0, -9.0), (2.6, 4.0, 2.4), BODY_, f(14), f(9))]
            b.add(*lump); b.mod(('REMESH', dict(mode='VOXEL', voxel_size=0.62)), ('SMOOTH', dict(factor=0.6, iterations=4)), ('DECIMATE', dict(ratio=0.16 * Q.k ** 1.6)))
        T = b.tree(); b.paint(lambda c, w: BODY_.mix(LT, 0.45) if np.linalg.norm(c) > r + 0.55 else w); q = Part().add(b)
        for i in range(5 if fine() else 0):  # flares winding round it, clear of its face
            a0, z0, l, w = ((1.25, 6.5, 1.9, 1.05), (1.35, -5.5, 2.1, 0.9), (3.3, 9.0, 1.6, 0.9), (3.5, -8.2, 1.7, 1.0), (2.9, 0.8, 2.3, 1.1))[i]; n = R(17, 8); U = np.linspace(0, 1, n); P = []
            for u in U: a = a0 + l * u; z = z0 + 2.2 * math.sin(4.2 * u + i); h = math.sqrt(max(1, r * r - z * z)); P.append(np.array([h * math.cos(a), h * math.sin(a), z]) * 1.012)
            q.add(tube(P, w * np.sin(pi * np.clip(0.04 + 0.95 * U ** 0.8, 0, 1)) + 0.04, on(LT if i % 2 else ORANGE, 0.6), 5, up=(0.01, 0, 1), flat=0.55))
        if best(): q.add(*[tube([touch(T, (40, s * y, z), (0, s * y * 0.8, z))[0] + (0.05, 0, 0) for y, z in ((9.4, 1.6), (9.9, -0.6), (9.1, -3.2))], [0.08, 0.34, 0.08], on(RUST, 1.2), 4) for s in (-1, 1)])
        q.skin = T; return q
    s0 = star(); T = s0.skin; at = lambda y, z, o=0.2: touch(T, (60, y, z), (0, y, z))[0] + np.array([o, 0, 0])
    def spike():
        q = Part(); q.add(spar(-2.6, 8.0, 3.9, 3.7, ORANGE.mix(LT, 0.35), ORANGE.mix(RUST, 0.2), at=0.24, foot=0.96))
        if not far(): q.add(lathe([(-2.4, 5.0), (-0.8, 4.9), (0.1, 4.0), (-0.2, 2.8)], GOLDDK.mix(RUST, 0.3), 14, False, False))
        if fine(): q.add(tube([(0.0, 0, 3.4), (4.0, 0, 2.0), (7.4, 0, 0.35)], [0.42, 0.34, 0.08], on(LT, 0.8), 4, up=(0, 0, 1)))
        return q
    def eyes_():
        q = Part()
        for s in (-1, 1):
            o = [(-3.0, -0.4), (-1.5, -2.2), (1.2, -2.3), (3.1, -0.4), (3.4, 2.6), (0.4, 1.35), (-2.0, 0.55)]; c = np.array([s * 4.9, 1.5]); O = [(s * a, b) for a, b in o][::s]; g = lambda k, dx, m, bias: orient(Part([at(c[0] + a * k, c[1] + b * k + (0.25 if k < 0.8 else 0), dx) for a, b in O] + [at(c[0], c[1], dx + 0.15)], [(i, (i + 1) % 7, 7) for i in range(7)], on(m, bias)), lambda p: (1, 0, 0))
            q.add(g(1.0, 0.30, SOOT, 2.4), g(0.56, 0.62, lit(1.0, 0.48, 0.12), 3.0), g(0.28, 0.80, SUN, 3.4) if not far() else Part())
        return q
    def mouth():  # snarling, made 1 high for the pose to open: flat round its middle
        q = Part(); y = np.linspace(-1, 1, R(13, 7)); top = [(4.6 * k, 1.0 - 0.55 * k * k + 0.42 * k ** 4) for k in y]; low = [(4.6 * k, -1.0 + 1.5 * k * k) for k in y[1:-1]]; o = top[::-1] + low; k = len(o); c = (0.0, 0.0)
        f = lambda s, dx, m, bias: orient(Part([(at(c[0] + a * s, -6.0 + b * s * 1.7, dx)[0], a * s, b * s * 1.7) for a, b in o] + [(at(0, -6.0, dx)[0] + 0.1, 0, 0)], [(i, (i + 1) % k, k) for i in range(k)], on(m, bias)), lambda p: (1, 0, 0)); q.add(f(1.0, 0.25, SOOT, 2.4), f(0.66, 0.5, lit(1.0, 0.42, 0.10), 2.8))
        if fine():
            for i in range(5): t = (i - 2) / 2 * 0.70; x = at(4.6 * t, -5.0, 0.55)[0]; q.add(orient(Part([(x, 4.6 * t - 0.75, 1.62 - 0.7 * t * t), (x, 4.6 * t + 0.75, 1.62 - 0.7 * t * t), (x, 4.6 * t, 0.25)], [(0, 1, 2)], on(LT, 3.4)), lambda p: (1, 0, 0)))
        return q
    return dict(star=s0, spike=spike(), eyes=eyes_(), mouth=mouth()), {}


# --- The sun's own --------------------------------------------------------------------------------------------------------

def coronapriest():
    """The Court's priest: umber and gold, an ivory stole of suns, a mantle cut like the sun's rays, a diadem on its cowl; behind its head a halo
    of beaten gold whose rays, long blades and short flames by turns, lengthen as it calls the light into its open hands."""
    def gown():
        q = robe(CLOTH, CLOTHDK, GOLD); T = q.tree0; q.add(stole(T, 0.44, 25.5, 5.0, IVORY, GOLD, -0.18))
        for z, k in ((15.4, 2.7), (9.6, 2.1)) if not far() else ((13.6, 3.0),): q.add(put(T, sun(k, GOLD, FLARE, 8, 2.2, 0.35), 0, z, 1.0))
        if best(): q.add(*[put(T, moonlet(0.85, GOLD, 2.2, 0.5, pi / 2 * s, 0.2), 0, z, 1.0) for z, s in ((18.9, 1), (12.4, -1), (6.7, 1))])
        return q
    def chest():
        q = trunk(CLOTHDK); n = {True: 48, False: 32}[best()] if not far() else 16; c = cape(CLOTHLT, CLOTHDK, GOLD, points(16 if not far() else 8, 0.30), n, 23.2, 15.4, 0.012, 4, 2.0, front=0.30); T = c.tree(); q.add(c)
        if not far(): q.add(rays(T, 12, 0.115, 33.4, 26.4, GOLD, pi / 12), cape(IVORY, CLOTHDK, GOLD, None, 36 if best() else 24, 31.4, 9.6, 0.0, 4, 1.0, 4, cord=0.44, deep=7.4, neck=37.2), band(20.8, 6.6, 7.9, 1.3, 0.7, GOLDDK.but(bias=0.6), 2.1, 26))
        q.add(sun(5.6 if not far() else 4.6, GOLD, SUN, 12, 2.6, 1.2).aim((9.4, 0, 30.6), (1, 0, 0.42)))  # its breast's sun
        if fine():
            q.add(*[tube(smooth_path([(8.8, s * 2.6, 32.0), (8.2, s * 5.6, 33.0), (5.0, s * 7.6, 34.6), (0.6, s * 7.4, 36.2)], 10), [0.34, 0.5] * 5, on(GOLD, 2.4), 5) for s in (-1, 1)])
            q.add(*[tube([(-6.4, s * 3.2, 30.0), (-10.2, s * 4.4, 32.4), (-9.6, s * 6.4, 36.0)], [0.9, 1.0, 0.8], BRONZE, 6, up=(0, 1, 0)) for s in (-1, 1)])  # the arms that hold the halo
        return q
    def head():
        q = cowl(CLOTH, VOID, GOLD, ((-6.6, 0, 5.4), (-9.8, 0, 9.0), (-13.8, 0, 9.6), (-17.0, 0, 6.4)), 0.98, 0.78); q.add(gaze(SUN, halo_m=FLARE))
        if not far():
            for i, a in enumerate((0, 0.52, -0.52, 1.02, -1.02)): q.add(spar(0.4, (6.4, 4.8, 4.8, 3.4, 3.4)[i], 1.1, 0.6, on(GOLD, 1.6), at=0.12, foot=0.8).aim((8.7 - 1.0 * abs(math.sin(a)), 6.6 * math.sin(a), 7.9 * math.cos(a) - 0.2), (0.30, math.sin(a) * 0.9, math.cos(a)), (1, 0, 0)))
            q.add(sun(1.9, GOLDLT, SUN, 8, 2.4, 0.6).move(10.2, 0, 7.6))
        if best(): q.add(tube(smooth_path([(6.6, 0, 9.4), (1.0, 0, 10.6), (-4.4, 0, 11.2), (-9.4, 0, 12.0)], 12), 0.34, on(GOLD, 1.0), 4, up=(0, 1, 0)))
        return HEAD(q)
    def crown():
        q = hooped(11.7, section(0.9, 1.35, 0.45), lambda j: GOLDLT if j in (4, 6) else GOLD if j in (3, 5) else GOLDDK, 48, least=14)
        if not far(): q.add(hooped(8.9, section(0.45, 0.42, 0.15), GOLD, 40, least=12))
        if fine(): q.add(*[hoop((s * 0.92, 0, 0), (1, 0, 0), 11.7, 0.32, on(FLARE, 1.0), 44, 4) for s in (-1, 1)])
        for i in range(12 if fine() else 0): a = (i + 0.5) * tau / 12; q.add(tube([(0, 8.9 * math.cos(a), 8.9 * math.sin(a)), (0, 10.6 * math.cos(a), 10.6 * math.sin(a))], 0.36, GOLDDK, 5, up=(1, 0, 0)), onring(ball((0, 0, 0), (1.25, 0.95, 0.95), on(GOLDLT, 0.8), 8, 5), a, 11.7))
        return q
    ray = spar(-0.6, 10.0, 1.95, 1.2, GOLDLT, GOLD, at=0.16, foot=0.7); wave = spar(-0.6, 6.0, 1.55, 1.0, GOLD, GOLDDK.mix(GOLD, 0.5), 0.75, 9, foot=0.8, at=0.2)
    if fine(): ray.add(tube([(1.4, 0, 1.15), (5.4, 0, 0.72), (8.6, 0, 0.28)], [0.30, 0.26, 0.06], on(SUN, 1.0), 4, up=(0, 0, 1)), stud((0.2, 0, 0.6), (0, 0, 1), 1.0, GOLDDK, 0.8, up=(1, 0, 0)))
    orb = ball((0, 0, 0), 2.4, SUN, 16, 9)
    if not far(): orb.add(hoop((0, 0, 0), (0, 0, 1), 2.5, 0.26, on(FLARE, 0.6), 20, 4), *[spar(2.2, 4.4 - 0.8 * (i % 2), 0.85, 0.7, FLARE, GOLD, back=False).turn('z', i * tau / 8) for i in range(8)])
    return dict(robe=gown(), chest=chest(), hood=head(), sleeve=sleeve_(3.8, 5.8, CLOTH, Mat(0.44, 0.235, 0.09, 0.1), GOLD), hand=spread(SKIN, NAIL), crown=crown(), blade=ray, wave=wave, orb=orb), dict(robe=hangs, sleeve=past_elbow())


def heliograph():
    """The mirror-bearer: a harness of leather over its robe, sun-goggles under its cowl, and before it in both fists a great polished mirror in a
    frame of rays."""
    ORANGE = Mat(1.0, 0.66, 0.30, 0.35); GLOVE = Mat(0.42, 0.26, 0.15, 0.3)
    def gown():
        q = robe(CLOTH, CLOTHDK, ORANGE, seed=2.2, folds=8); T = q.tree0; q.add(stole(T, 0.52, 25.0, 6.4, LEATHER, GOLDDK, 0.0, 0.9))
        if not far(): q.add(put(T, sun(2.8, ORANGE, None, 8, 2.2, 0.3), 0, 12.0, 1.1))
        if best(): q.add(*[put(T, stud((0, 0, 0), (1, 0, 0), 0.5, GOLD, 2.4), s * 0.40, z, 1.1) for z in (20.0, 16.6, 13.2, 9.8) for s in (-1, 1)])
        return q
    def chest():
        q = trunk(CLOTHDK); q.add(cape(LEATHER.mix(CLOTHLT, 0.35), CLOTHDK, ORANGE, None if far() else (lambda a: 0.16 * abs(math.sin(4 * a))), 40 if best() else 24 if not far() else 12, 25.4, 14.6, 0.02, 4, 2.0, front=0.15))
        if not far():
            q.add(band(20.8, 6.6, 7.9, 1.7, 0.8, LEATHER.but(bias=0.6), 2.1, 26), sun(3.2, GOLD, FLARE, 8, 2.2, 0.8).move(7.3, 0, 20.8)); T = q.tree()
            for s in (-1, 1): q.add(cloth(T, [[(s * (0.30 + 0.36 * v) + k * 0.13, 35.0 - 13.0 * v) for k in (-1, 1)] for v in np.linspace(0, 1, R(7, 4))], 0.6, 0.6, LEATHER.but(bias=1.2)))  # the harness
        if fine(): q.add(*[put(T, box((0, 0, 0), (0.5, 1.5, 1.3), on(GOLD, 2.2), 0.3), s * 0.42, 31.4, 1.0) for s in (-1, 1)], lathe([(0, 2.6), (1.2, 2.5), (1.6, 1.7), (1.0, 1.3)], on(GOLD, 2.2), 16, False, False).aim((8.6, 0, 33.4), (1, 0, 0.6)), ball((9.3, 0, 33.9), (0.8, 1.3, 1.3), on(FLARE, 2.6), 9, 5))
        return q
    def head():
        q = cowl(CLOTH, VOID, ORANGE, PEAK, 0.98, 0.9)
        for s in (-1, 1):  # its goggles
            if not far(): q.add(lathe([(2.0, 2.9), (6.0, 2.9), (6.9, 2.6), (7.0, 2.0)], on(GOLD, 1.6), 14, False, False).turn('z', s * 0.12).move(0, s * 2.5, 0.2), ball((6.4, s * 3.25, 0.2), (0.7, 1.95, 1.95), on(SUN, 2.4), 11, 5))
            else: q.add(ball((6.0, s * 2.8, 0.2), (1.0, 2.2, 2.0), on(SUN, 2.2), 5, 3))
        if fine(): q.add(box((6.6, 0, 0.3), (0.5, 1.0, 0.6), on(GOLDDK, 2.0), 0.2), *[tube(smooth_path([(5.6, s * 5.4, 0.3), (3.6, s * 7.6, 0.6), (0.0, s * 8.7, 1.4)], 7), 0.55, on(LEATHER, 1.6), 5) for s in (-1, 1)])
        if best(): q.add(sun(2.2, GOLD, SUN, 8, 2.4, 0.6).aim((9.7, 0, 7.8), (1, 0, 0.35)), tube(smooth_path([(6.6, 0, 9.6), (1.0, 0, 11.0), (-4.4, 0, 12.6), (-9.0, 0, 15.2)], 12), 0.34, on(ORANGE, 1.0), 4, up=(0, 1, 0)))
        return HEAD(q)
    def mirror():
        q = lathe([(-1.6, 13.0), (-1.4, 15.0), (0.4, 15.6), (1.8, 14.9), (2.4, 13.7), (1.7, 12.7), (1.3, 11.8)], GOLD, 44, False, False, 14); q.paint(lambda c, m: GOLDDK if c[0] < -0.4 or c[0] > 1.2 and math.hypot(c[1], c[2]) < 12.6 else GOLDLT if c[0] > 1.8 and math.hypot(c[1], c[2]) < 14.2 else m)
        q.add(lathe([(-2.6, 0.01), (-2.5, 6.0), (-1.9, 11.0), (-1.6, 13.0)], BRONZE, 30, False, False, 12))  # its back
        for i in range(12): a = i * tau / 12 + pi / 2; q.add(upright(spar(14.6, 20.2 if i % 2 == 0 else 18.8, 2.1, 1.3, GOLD, GOLDDK.mix(GOLD, 0.55), at=0.14, foot=0.9), a, 0, 0.2) if i % 2 == 0 or far() else upright(spar(14.6, 19.0, 1.7, 1.1, GOLDLT, GOLD, 0.6, 7, at=0.18, foot=0.9), a, 0, 0.2))
        if fine(): q.add(*[onring(stud((0, 0, 0), (1, 0, 0), 0.62, GOLDLT, 1.4, up=(0, 1, 0)).move(2.0, 0, 0), (i + 0.5) * tau / 24, 13.7) for i in range(24)], *[upright(spar(1.0, 11.4, 1.0, 0.5, GOLDDK, at=0.1), i * tau / 8, 0, -2.6) for i in range(8)])
        q.add(*[tube([(-1.6, s * 13.2, 1.0), (-4.6, s * 12.2, -1.6), (-5.0, s * 11.4, -5.0), (-4.6, s * 10.6, -8.2), (-1.8, s * 9.4, -10.0)], 0.95, BRONZE if fine() else GOLDDK, 7, up=(0, 1, 0)) for s in (-1, 1)] if not far() else [])  # its handles
        return q
    def glass():
        k = sides(40, 12); U = (0.0, 0.5, 0.84, 1.0) if not far() else (0.0, 0.7, 1.0); X = lambda u: 1.4 + 1.9 * (1 - u * u); M = (SUN, lit(1.0, 0.90, 0.66), lit(1.0, 0.80, 0.46)) if not far() else (SUN, lit(1.0, 0.85, 0.56)); v = [(X(u), 11.9 * u * math.cos(tau * j / k), 11.9 * u * math.sin(tau * j / k)) for u in U[1:] for j in range(k)] + [(X(0), 0, 0)]; c = len(v) - 1; q = Part()
        f = [(j, (j + 1) % k, c) for j in range(k)] + [(i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j) for i in range(len(U) - 2) for j in range(k)]; q.add(orient(Part(v, f, [on(M[0], 1.0)] * k + [on(M[i + 1], 1.0) for i in range(len(U) - 2) for _ in range(k)]), lambda c: (1, 0, 0)))
        def streak(u, t0, t1, w): n = R(13, 5); T = np.linspace(t0, t1, n); return tube([(X(u) + 0.2, 11.9 * u * math.cos(t), 11.9 * u * math.sin(t)) for t in T], w * np.sin(np.linspace(0.12, pi - 0.12, n)) ** 0.8 + 0.04, on(lit(1, 1, 1), 2.0), 4, least=3, up=(1, 0, 0), flat=0.6)
        q.add(streak(0.70, 2.0, 3.1, 0.85), streak(0.70, 5.35, 5.95, 0.6)); q.add(streak(0.46, 2.2, 2.85, 0.5)) if fine() else None
        if best(): q.add(*[tube([(X(0.92) + 0.1, 11.9 * 0.9 * math.cos(t), 11.9 * 0.9 * math.sin(t)), (X(0.98) + 0.1, 11.9 * 0.985 * math.cos(t), 11.9 * 0.985 * math.sin(t))], 0.16, on(FIRE, 1.6), 3, least=3, up=(1, 0, 0)) for t in np.arange(36) * tau / 36])
        return q
    return dict(robe=gown(), chest=chest(), hood=head(), sleeve=sleeve_(3.8, 5.0, CLOTH, CLOTHDK, ORANGE), hand=closed(GLOVE, GOLDDK), mirror=mirror(), glass=glass()), dict(robe=hangs, sleeve=past_elbow())


# --- The night's ----------------------------------------------------------------------------------------------------------

def dusklobber():
    """A thrower of nights: a violet robe sewn with constellations, a cape hemmed in half moons, small nights corked at its belt, a tall hood with a
    star hung from its tip; over its palm a ball of night, stars in it, a broken ring of moonlight going round."""
    NIGHT = Mat(0.27, 0.20, 0.48, 0.10); STAR = lit(0.93, 0.92, 1.0); HANDS = Mat(0.68, 0.61, 0.86, 0.2)
    def gown():
        q = robe(NIGHT, DUSKDK, DUSKLT, seed=3.1, folds=8, fold=0.06); T = q.tree0; q.add(stole(T, 0.40, 25.5, 5.4, DUSKDK, DUSKLT, -0.1))
        if not far():
            q.add(put(T, moonlet(2.5, SILVER, 2.2, 0.5, 0.6, 0.4), 0, 14.6, 1.1), put(T, star4(1.1, STAR, 2.4), 0.03, 15.2, 1.2), put(T, star4(1.2, SILVER, 2.2), 0, 9.6, 1.1))
            for i in range(26 if best() else 12): a = 0.62 + (tau - 1.24) * rnd(i, 1.7); z = 6 + 17 * rnd(i, 4.4) ** 0.8; q.add(put(T, star4(0.55 + 0.75 * rnd(i, 8.1), STAR, 0.9, 0.15), a, z, 0.15))
        if fine():  # two constellations sewn on it
            for L in ([(0.72, 18), (0.95, 15.6), (0.86, 12.2), (1.18, 9.6), (1.42, 11.8), (0.95, 15.6)], [(-0.74, 9.4), (-0.95, 12.0), (-0.84, 15.4), (-1.16, 17.6), (-1.36, 14.6)], [(2.6, 9), (2.9, 13), (3.3, 12), (3.6, 16.4)]):
                P = [spot(T, a, z, 0.2) for a, z in L]; q.add(*[put(T, star4(1.45, STAR, 1.6, 0.25), a, z, 0.3) for a, z in L], *[tube([a[0], (a[0] + b[0]) / 2 + (a[1] + b[1]) * 0.12, b[0]], 0.13, on(LILAC.but(glow=True), 1.0), 3, least=3, up=(0, 0, 1) if abs((b[0] - a[0])[2]) < 0.8 * np.linalg.norm(b[0] - a[0]) else (1, 0, 0)) for a, b in zip(P, P[1:])])
        return q
    def chest():
        q = trunk(DUSKDK); arcs = lambda k, d, a0=0.0: (lambda a: d * (1 - abs(math.cos((a - a0) * k / 2)) ** 0.6)); q.add(cape(DUSK, DUSKDK, DUSKLT, None if far() else arcs(10, 0.26), 50 if best() else 30 if not far() else 12, 23.6, 15.2, 0.015, 5, 1.0, front=0.26)); T = q.tree()
        if fine(): q.add(*[put(T, star4(0.7 + 0.8 * rnd(i, 3.3), STAR, 1.0, 0.2), 0.5 + (tau - 1.0) * (i + 0.5) / 15, 27.4 + 3.4 * rnd(i, 6.1), 0.25) for i in range(15)])
        if not far(): q.add(cape(NIGHT, DUSKDK, LILAC, None, 36 if best() else 24, 31.6, 9.6, 0.0, 4, 1.0, 4, cord=0.40, deep=7.4, neck=37.2), band(20.8, 6.6, 7.9, 1.2, 0.7, DUSKDK.mix(SILVER, 0.25).but(bias=0.6), 2.1, 26))
        q.add(moonlet(3.5 if not far() else 4.0, SILVER, 2.8, 0.45, 0.0, 0.9).aim((9.5, 0, 31.6), (1, 0, 0.42)))
        if not far(): q.add(ball((9.9, 0, 32.2), (0.8, 1.15, 1.15), on(STAR, 3.0), 9, 5))
        if fine():
            for a in (0.72, 1.12, -0.82): at = np.array([8.3 * math.cos(a), 9.4 * math.sin(a), 16.8]); q.add(ball(at, (2.0, 2.0, 2.1), Mat(0.10, 0.07, 0.22, 0.95).but(bias=1.6), 11, 7), lathe([(1.6, 0.9), (2.9, 0.8), (3.1, 1.15), (3.7, 1.1), (3.8, 0.3)], on(SILVER, 1.8), 8, False, False).aim(at, (0, 0, 1), (1, 0, 0)), star4(0.9, STAR, 2.6).aim(at + unit((math.cos(a), math.sin(a), 0.2)) * 2.05, (math.cos(a), math.sin(a), 0.2)), tube([at + (0, 0, 3.4), at * (0.92, 0.92, 1) + (0, 0, 4.6)], 0.3, on(SILVER, 1.4), 4, up=(0, 1, 0)))
        return q
    def head():
        q = cowl(NIGHT, VOID, LILAC, ((-6.6, 0, 7.6), (-9.6, 0, 13.0), (-14.0, 0, 15.6), (-18.0, 0, 12.6)), 1.0, 0.85); q.add(gaze(MOONLIT, halo_m=lit(0.62, 0.50, 1.0)))
        if not far(): q.add(star4(2.3, STAR, 1.0, 0.7, 0.30).move(-18.6, 0, 8.6), star4(2.3, STAR, 1.0, 0.7, 0.30).turn('z', pi).move(-18.6, 0, 8.6), tube([(-18.0, 0, 12.6), (-18.6, 0, 10.4)], 0.26, SILVER, 4, up=(0, 1, 0)), moonlet(1.9, SILVER, 2.4, 0.45, 0.0, 0.6).aim((9.8, 0, 7.9), (1, 0, 0.35)))
        if fine(): T = Part(q.lip.reshape(-1, 3), [(i * q.lip.shape[1] + j, i * q.lip.shape[1] + (j + 1) % q.lip.shape[1], (i + 1) * q.lip.shape[1] + (j + 1) % q.lip.shape[1], (i + 1) * q.lip.shape[1] + j) for i in range(q.lip.shape[0] - 1) for j in range(q.lip.shape[1])], NIGHT).tree(); q.add(*[star4(k, STAR, 1.0, 0.2).aim(p + o * 0.2, o) for p, o, k in ((*touch(T, (x, y, 40), (x * 0.8, 0, 6)), k) for x, y, k in ((2, 6, 1.0), (0, -5, 1.3), (-4, 3, 0.9), (-6, -4, 1.1), (4, -9, 0.8), (-2, 12, 0.8)))])
        return HEAD(q)
    def night():
        r = 7.0; q = ball((0, 0, 0), r, Mat(0.075, 0.05, 0.17, 0.9), 24, 14); SW = lit(0.40, 0.26, 0.86)
        if not far():
            for i in range(3): n = R(15, 6); U = np.linspace(0, 1, n); q.add(orient_out(tube([1.01 * r * np.array([math.cos(i * tau / 3 + 2.8 * u) * math.cos(1.25 * (u - 0.35)), math.sin(i * tau / 3 + 2.8 * u) * math.cos(1.25 * (u - 0.35)), math.sin(1.25 * (u - 0.35))]) for u in U], 0.9 * np.sin(pi * np.clip(0.03 + 0.95 * U, 0, 1)) + 0.03, on(SW.but(alpha=0.6), 0.8), 4, up=(0, 0, 1), flat=0.2), (0, 0, 0)))
        for i in range(22 if best() else 9 if not far() else 4): z = 1 - 2 * (i + 0.5) / (22 if best() else 9 if not far() else 4); a = i * 2.4; d = np.array([math.cos(a) * math.sqrt(1 - z * z), math.sin(a) * math.sqrt(1 - z * z), z]); q.add(star4(0.5 + 0.9 * rnd(i, 2.2) if not far() else 1.6, STAR, 1.6, 0.15).aim(d * r * 1.01, d, (0, 0, 1) if abs(z) < 0.9 else (1, 0, 0)))
        return q
    def ring():  # broken: thick in its middle, thin at both ends, a bead of light leading it
        q = hooped(9.4, section(0.32, 0.95, 0.2), MOONLIT, 48, (0.0, 4.4), 10, taper=lambda u: 0.12 + 0.88 * math.sin(pi * u) ** 0.7)
        if not far(): q.add(ball((0, 9.4 * math.cos(4.62), 9.4 * math.sin(4.62)), 0.95, on(STAR, 0.6), 8, 5))
        q.turn('y', pi / 2)
        return q
    return dict(robe=gown(), chest=chest(), hood=head(), sleeve=sleeve_(3.8, 5.6, NIGHT, DUSKDK, DUSKLT), hand=spread(HANDS, DUSKDK), night=night(), ring=ring()), dict(robe=hangs, sleeve=past_elbow())


def sickle():
    """A reaper of moonlight: slate wool and silver, one shoulder under a ragged half-cape, forearms bound in cloth, and in its fist a crescent of
    moon-steel as tall as it is, the moon's faces let into the blade."""
    WOOL = Mat(0.34, 0.355, 0.47, 0.08); WOOLLT = Mat(0.45, 0.47, 0.62, 0.1); WOOLDK = Mat(0.135, 0.14, 0.205, 0.08); WRAP = Mat(0.80, 0.78, 0.80, 0.1); HANDS = Mat(0.80, 0.70, 0.62, 0.2)
    def gown():
        q = robe(WOOL, WOOLDK, SILVER, seed=0.4, folds=10, fold=0.065, rays=False, tear=0.12); T = q.tree0; q.add(stole(T, 0.36, 25.5, 6.0, WOOLDK, SILVER, 0.1, a0=0.10))
        if not far(): q.add(*[put(T, moonlet(k, SILVER, 2.2, d, 0.5, 0.3), 0.10, z, 1.1) for z, k, d in ((16.8, 1.9, 0.75), (12.4, 1.9, 0.5), (8.4, 1.7, 0.25))])
        return q
    def chest():
        q = trunk(WOOLDK); lop = lambda a: 0.30 * max(0, math.sin(a)) ** 0.7 - 0.10 * max(0, -math.sin(a))  # (longer on its left, cut short over the arm that throws)
        q.add(cape(WOOLLT, WOOLDK, SILVER, lop, 44 if best() else 26 if not far() else 12, 22.0, 15.0, 0.04, 9, 1.0, tear=0.30, front=0.12))
        if not far():
            q.add(band(20.8, 6.6, 7.9, 1.9, 0.8, DUSK.mix(WOOLDK, 0.4).but(bias=0.6), 2.1, 26), tube([(-0.9 + 6.9 * math.cos(t), 7.6 * math.sin(t), 34.6 - 1.9 * math.cos(t) + 0.4 * math.sin(3 * t)) for t in np.arange(R(26, 12)) * tau / R(26, 12)], [1.9 + 0.25 * math.sin(5 * t) for t in np.arange(R(26, 12)) * tau / R(26, 12)], WOOLLT.mix(SILVER, 0.15), 8, closed=True))  # a sash; a scarf rolled round its neck
            q.add(*[surf([[(6.6 + 1.6 * v + 0.3 * k, -4.4 + 1.6 * k - (0.4 + i) * v, 20.4 - (9.5 - 2.5 * i) * v) for k in (-1, 0, 1)] for v in np.linspace(0, 1, R(6, 3))], DUSK.mix(WOOLDK, 0.4 - 0.2 * i).but(bias=1.6 + 0.3 * i), 0.4, WOOLDK, False, (0, -4, 15), walls='bs') for i in range(2)])
        q.add(moonlet(3.7, SILVER, 2.8, 0.42, 0.55, 0.9).aim((9.2, -3.6, 31.8), (1, -0.38, 0.45)))
        if fine(): q.add(tube([(8.4, -5.8, 33.6), (9.8, -3.4, 31.6), (9.4, -0.6, 30.0)], 0.32, on(GOLDDK.mix(SILVER, 0.6), 3.2), 5, up=(0, 1, 0)), tube(smooth_path([(8.8, -5.6, 33.4), (9.8, -1.0, 34.6), (8.4, 4.4, 34.4), (4.6, 8.0, 34.6)], 12), [0.30, 0.44] * 6, on(SILVER, 2.4), 5))
        return q
    def head():
        q = cowl(WOOL.mix(WOOLDK, 0.25), VOID, SILVER, ((-6.4, 0, 4.0), (-9.8, 0, 5.8), (-13.4, 0, 4.2), (-15.6, 0, -0.6)), 0.98, 0.7, 3.4); q.add(gaze(lit(1, 1, 1), 2.7, 0.0, 5.4, 1.7, 0.8, 0.42, MOONLIT))
        if not far(): q.add(moonlet(2.5, SILVER, 2.6, 0.45, 0.0, 0.7).aim((10.2, 0, 8.0), (1, 0, 0.35)))
        if best(): q.add(tube(smooth_path([(6.8, 0, 9.8), (1.0, 0, 10.6), (-4.4, 0, 10.4), (-9.0, 0, 9.4)], 12), 0.34, on(SILVER, 1.0), 4, up=(0, 1, 0)))
        return HEAD(q)
    def bound():  # the sleeve, its lower half bound tight in strips
        if far(): return sleeve_(3.6, 3.0, WOOL, WOOLDK, WRAP)
        st = R(13, 7); u = np.linspace(0, 1, st); r = np.interp(u, [0, 0.12, 0.40, 0.52, 0.56, 1], [3.0, 3.7, 4.0, 4.4, 2.7, 2.2]); q = tube([(24 * v, 0, 0) for v in u], r, WOOL, 12, up=(0, 0, 1)); q.paint(lambda c, m: WRAP if c[0] > 13.0 else m); q.add(hoop((12.6, 0, 0), (1, 0, 0), 4.1, 0.5, on(SILVER, 0.8), 14, 5))
        if fine(): q.add(*[hoop((14.4 + 1.55 * i, 0, 0), (1, 0.22 * (-1) ** i, 0.1), 2.65 - 0.06 * i, 0.55, on(WRAP.mix(WOOL, 0.18 * (i % 2)), 0.5), 11, 4, flat=1.6) for i in range(6)])
        return q
    def crescent():
        n = 41 if best() else 23 if fine() else 11; a = np.linspace(-2.2, 2.2, n); u = np.linspace(0, 1, n); s = np.sin(pi * u); r1 = 17.0; w = 5.2 * np.maximum(s, 0) ** 0.62 + 0.05; c = np.array([-8.05, 0, 0]); d = np.stack([np.cos(a), 0 * a, np.sin(a)], 1); th = 0.95 * np.maximum(s, 0) ** 0.5 + 0.03; Y = np.array([0, 1.0, 0]); BACK = STEELDK.mix(DUSK, 0.35, gloss=0.9)
        ring_ = lambda i: [c + d[i] * (r1 - w[i]) + Y * th[i] * 0.55, c + d[i] * (r1 - w[i] * 0.62) + Y * th[i], c + d[i] * r1, c + d[i] * (r1 - w[i] * 0.62) - Y * th[i], c + d[i] * (r1 - w[i]) - Y * th[i] * 0.55]
        P = [p for i in range(n) for p in ring_(i)]; f, m = [], []
        for i in range(n - 1):
            for j in range(5): f.append((i * 5 + j, i * 5 + (j + 1) % 5, (i + 1) * 5 + (j + 1) % 5, (i + 1) * 5 + j)); m.append((BACK, STEELLT, STEELLT, BACK, STEELDK)[j])
        mid = c + d * (r1 - w * 0.55)[:, None]; q = orient(Part(P, f, m), lambda p: p - mid[np.argmin(((mid - p) ** 2).sum(1))]); q.add(tube(c + d * (r1 - 0.05), 0.26 * s ** 0.4 + 0.04, on(MOONLIT, 0.8), 4, up=Y, least=3)) if not far() else None
        if fine():
            for y in (-1, 1): q.add(tube((c + d * (r1 - w * 0.62)[:, None] + Y * y * (th + 0.04)[:, None])[2:-2], 0.13, on(SILVER, 0.8), 3, up=Y, least=3))
            for i, k in enumerate((-1.05, -0.55, 0.0, 0.55, 1.05)):  # the moon's faces: a sliver, a half, whole, and back
                at = c + np.array([math.cos(k), 0, math.sin(k)]) * (r1 - 5.2 * math.cos(k * 0.714) ** 0.62 * 0.80); g = 1.05 if i == 2 else 0.85
                for y in (-1, 1): q.add((lathe([(0, g), (0.25, g * 0.9), (0.3, 0.01)], on(MOONLIT, 1.8), 12, False, False) if i == 2 else moonlet(g, MOONLIT, 1.8, 0.45 if i in (1, 3) else 0.72, (pi / 2 if i < 2 else -pi / 2) * y, 0.2)).aim(at + Y * y * 0.78, (0, y, 0), (0, 0, 1)))
        q.add(tube([(0, 0, z) for z in np.linspace(-7.9, 7.9, R(9, 3))], 0.95, LEATHER.mix(WOOLDK, 0.5), 8, up=(1, 0, 0)))
        if not far(): q.add(*[lathe([(-0.9, 1.1), (-0.6, 1.7), (0.6, 1.7), (0.9, 1.1)], on(SILVER, 0.6), 10).aim((0, 0, s * 6.9), (0, 0, 1), (1, 0, 0)) for s in (-1, 1)])
        if fine(): q.add(*[hoop((0, 0, z), (0.18, 0, 1), 1.05, 0.34, on(WRAP, 0.5), 9, 4) for z in np.arange(-5.0, 5.4, 1.5)], *[ball(c + d[i] * (r1 - w[i] * 0.5) + (0, 0, 0), (0.55, 0.55, 0.55), on(MOONLIT, 0.8), 6, 4) for i in (0, -1)])
        return q
    return dict(robe=gown(), chest=chest(), hood=head(), sleeve=bound(), hand=closed(HANDS), palm=spread(HANDS, HANDS.mix(WRAP, 0.5)), crescent=crescent()), dict(robe=hangs, sleeve=past_elbow())


# --- The moon's -----------------------------------------------------------------------------------------------------------

def limb(long, r0, r1, m, guard=None, knee=None, trim=None, n=12):
    """A bone's length of an armed limb along x, z the way it bends: dark mail, a plate over it, a cop at its joint."""
    q = lathe([(-0.5, r0 * 0.78), (long * 0.25, r0), (long * 0.7, r1 * 1.05), (long + 0.4, r1 * 0.85)], m, n, not far(), not far(), 5)
    if guard is not None and far(): q.paint(lambda c, w: guard)
    elif guard is not None:
        A = np.linspace(-2.1, 2.1, R(11, 5)); X = np.array([0.16, 0.26, 0.55, 0.86, 0.95]) * long; K = [1.10, 1.20, 1.16, 1.18, 1.34]; g = np.array([[(x, k * (r0 + (r1 - r0) * x / long) * math.sin(a), k * (r0 + (r1 - r0) * x / long) * math.cos(a) * (1.10 if abs(a) < 0.2 else 1.0)) for a in A] for x, k in zip(X, K)]); q.add(surf(g, guard, 0.4, m, False, [(x, 0, 0) for x in X], walls='tbs'))
        if trim is not None and fine(): q.add(*[tube(g[i], 0.32, on(trim, 0.7), 5, up=(1, 0, 0)) for i in (0, -1)])
    if knee is not None:
        q.add(ball((0, 0, r0 * 0.45), (r0 * 1.02, r0 * 1.05, r0 * 0.92), knee, 12 if not far() else 7, 7 if not far() else 4))
        if fine(): q.add(*[plate([(2.3 * math.cos(t) * r0 / 3, 2.0 * math.sin(t) * r0 / 3) for t in np.arange(9) * tau / 9], 0.5, on(knee, 0.5), 0.15).aim((0.2, s * r0 * 1.12, r0 * 0.35), (0, s, 0.1)) for s in (-1, 1)], *([hoop((0, 0, r0 * 0.45), (1, 0, 0.2), r0 * 1.05, 0.28, on(trim, 0.8), 16, 4)] if trim is not None else []))
    return q


def lunar(r=10.0):
    """The moon: seas, craters with worn bright rims, rays of dust thrown out of the youngest."""
    SEA = Mat(0.66, 0.70, 0.82, 0.08); FLOOR = Mat(0.56, 0.60, 0.72, 0.08); RIM = Mat(1.0, 1.0, 1.0, 0.1); g = np.random.RandomState(11); C = []
    if far():
        q = ball((0, 0, 0), r, MOON, 12 / Q.k, 8 / Q.k); return q.add(*[lathe([(0.25, k), (0.3, 0.01)], on(FLOOR, 0.6), 7 / Q.k, False, False).aim(np.array(unit(d)) * r * 0.97, d, (0, 0, 1)) for d, k in (((1, 0.2, 0.5), 3.0), ((-0.4, 1, 0.5), 2.4), ((-0.3, -1, 0.3), 2.8), ((0.5, -0.6, 0.9), 1.9), ((-1, 0.1, 0.5), 2.6))])
    for i in range(18):
        for _ in range(80):
            d = unit(g.randn(3)); w = r * (0.27 - 0.0115 * i) * (0.8 + 0.35 * g.rand())
            if all(np.linalg.norm(d - e) * r > 1.18 * (w + x) for e, x in C): C.append((d, w)); break
    def dig(x, y, z):
        p = np.array([x, y, z]); k = 0.0
        for d, s in C: l = np.linalg.norm(p - d * r) / s; k += -0.15 * s * (1 - (l / 0.8) ** 2) if l < 0.8 else 0.10 * s * math.exp(-((l - 1.0) / 0.20) ** 2)
        return tuple(p * (1 + k / r))
    q = ball((0, 0, 0), r, MOON, 46, 28).warp(dig)
    def blot(d, w, m, wave, seed, off, bias):  # a patch laid on it, its edge wandering
        d = unit(d); u = unit(np.cross(d, (0, 0, 1) if abs(d[2]) < 0.9 else (1, 0, 0))); v = np.cross(d, u); n = R(26, 10); f = lambda k, t: k * w * (1 + wave * (math.sin(2 * t + seed) + 0.7 * math.sin(3 * t + 2 * seed) + 0.4 * math.sin(5 * t + 3 * seed)))
        g = [[np.array(dig(*(unit(d + (f(k, t) * math.cos(t) * u + f(k, t) * math.sin(t) * v) / r) * r))) * off for t in np.arange(n) * tau / n] for k in (1.0, 0.7, 0.35)]; p = [np.array(dig(*(d * r))) * off]
        V = np.vstack([*[np.array(a) for a in g], p]); F = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(2) for j in range(n)] + [(2 * n + j, 2 * n + (j + 1) % n, 3 * n) for j in range(n)]; return orient(Part(V, F, on(m, bias)), lambda c: c)
    for d, w, s in (((1, 0.55, 0.5), 5.4, 1.0), ((0.9, -0.5, 0.75), 4.2, 2.0), ((0.1, -1, 0.35), 5.0, 3.1), ((-1, 0.2, 0.6), 5.6, 4.4), ((-0.1, 0.9, -0.4), 4.8, 5.0), ((-0.7, -0.6, -0.3), 4.4, 0.4)): q.add(blot(d, w, SEA, 0.13, s, 1.004, 0.3))
    for i, (d, s) in enumerate(C): u = (0, 0, 1) if abs(d[2]) < 0.9 else (0, 1, 0); q.add(blot(d, s * 0.78, FLOOR, 0.02, i, 1.006, 0.6), hoop(d * (r + 0.02 * s), d, s, 0.10 * s + 0.09, on(RIM, 0.8), 20, 5))
    return q


def moonward():
    """The Court's knight: pale plate over dark mail, a moon's crescent for a crest and another on its breast, violet at its back and its waist, and
    the moon itself for a flail, going round and round it."""
    MAIL = Mat(0.20, 0.205, 0.31, 0.45); PLATE = STEEL; TRIM = LILAC
    def hips():
        q = loft([(12.6, 0, 4.0, 5.6), (14.6, 0, 6.0, 8.0), (18.5, 0, 6.4, 8.0), (22.0, 0, 5.8, 7.2)], MAIL, 18, True, False); L = ((20.4, 6.7, 8.4), (18.4, 7.7, 9.5), (16.2, 8.7, 10.6)) if not far() else ((17.6, 8.6, 10.4),)
        for i, (z, rx, ry) in enumerate(L):  # the faulds, one lame under the other
            n = sides(30, 9); q.add(skin([oval(-0.2, 0, z - 1.5, rx - 0.6, ry - 0.6, n), oval(-0.2, 0, z - 1.3, rx, ry, n), oval(-0.2, 0, z + 1.5, rx - 1.1, ry - 1.1, n)] if not far() else [oval(-0.2, 0, z - 2.8, rx, ry, n), oval(-0.2, 0, z + 3.0, rx - 2.6, ry - 2.6, n)], PLATE if i % 2 == 0 else PLATE.mix(STEELDK, 0.25), False, False))
            if fine(): q.add(tube([(-0.2 + rx * math.cos(t), ry * math.sin(t), z - 1.35) for t in np.arange(n) * tau / n], 0.34, on(STEELLT, 0.6), 5, closed=True))
        for s in (-1, 1) if not far() else ():  # the tassets over its thighs
            g = np.array([[(6.8 + 2.6 * v + 1.3 * (1 - k * k) - 1.2 * abs(k), s * (6.2 + 0.8 * v) + 3.6 * k * (1 - 0.18 * v), 16.0 - 8.4 * v - 1.6 * v * (1 - abs(k))) for k in (-1, -0.5, 0, 0.5, 1)] for v in np.linspace(0, 1, R(6, 3))]); q.add(surf(g, PLATE, 0.7, MAIL, False, (0, s * 6, 12), walls='bs'))
            if fine(): q.add(tube(np.vstack([g[:, 0], g[-1][1:-1], g[::-1, -1]]), 0.36, on(TRIM, 0.7), 5), moonlet(1.7, SILVER, 1.4, 0.45, 0.4 * s, 0.4).aim((10.3, s * 6.7, 11.6), (1, s * 0.12, 0.25)))
        if not far(): q.add(band(22.0, 6.0, 7.5, 1.0, 0.7, STEELDK.but(bias=0.5), 2.1, 26), lathe([(0, 2.5), (0.8, 2.4), (1.1, 1.8), (0.9, 1.5)], on(SILVER, 1.6), 16, False, False).move(6.6, 0, 21.6), moonlet(1.45, MOONLIT, 2.0, 0.42, 0.0, 0.4).move(7.5, 0, 21.6))
        return q
    def skirt():  # a strip of violet before it and behind, hung from the belt
        q = Part()
        for s, w0, w1, z1 in ((1, 3.1, 3.9, 4.4), (-1, 5.6, 8.0, 5.4)):
            k = (-1, -0.8, 0, 0.8, 1) if not far() else (-1, 0, 1); V = np.linspace(0, 1, R(8, 3)); g = np.array([[(s * (7.6 + 2.0 * v + 0.35 * math.sin(3 * c + 2 * v)), c * (w0 + (w1 - w0) * v), 19.0 + (z1 - 19.0) * v - 2.4 * (1 - abs(c)) * (v > 0.99)) for c in k] for v in V]); p = surf(g, DUSK, 0.5, DUSKDK, False, (0, 0, 12), walls='bs')
            if not far():
                for i in range(len(V) - 1): p.m[i * 4] = p.m[i * 4 + 3] = TRIM
                if s > 0: p.add(moonlet(2.2, SILVER, 1.8, 0.45, 0.0, 0.4).aim((9.7, 0, 9.4), (1, 0, 0.12)), star4(1.1, MOONLIT, 2.0).aim((9.8, 0, 9.9), (1, 0, 0.12)))
            q.add(p)
        return q
    def chest():
        q = loft([(20.5, 0, 5.8, 7.2), (22.5, 0.2, 6.8, 8.6), (25.0, 0.6, 8.2, 10.4), (28.4, 0.9, 9.0, 11.8), (31.6, 0.5, 8.4, 11.4), (34.4, -0.3, 6.0, 8.4), (36.4, -0.5, 4.6, 5.6)], PLATE, 30, False, True)
        q.warp(lambda x, y, z: (x + (0.9 * math.exp(-(y / 1.5) ** 2) * ss(20, 26, z) * (1 - ss(32, 35, z)) if x > 0 else 0), y, z)); T = q.tree()
        if not far():
            g = [[(k * 0.95 * (1 - 0.30 * v), 21.4 + 5.6 * v - 2.6 * abs(k) ** 1.4 * v) for k in np.linspace(-1, 1, R(13, 7))] for v in (0, 0.5, 1.0)]; q.add(cloth(T, g, 0.75, 0.6, PLATE.mix(STEELLT, 0.35).but(bias=0.5)))  # the lower plate, over the breast's
            if fine(): q.add(tube([spot(T, a, z, 0.85)[0] for a, z in g[-1]], 0.34, on(TRIM, 1.2), 5), *[tube([spot(T, s * a, z, 0.15)[0] for a, z in ((0.30, 33.6), (0.62, 32.4), (0.96, 30.0), (1.16, 26.4), (1.18, 23.6))], 0.34, on(TRIM, 0.8), 5) for s in (-1, 1)])
            n = sides(26, 10); q.add(skin([oval(-0.4, 0, 34.2, 6.8, 8.6, n), oval(-0.4, 0, 35.8, 5.8, 7.0, n), oval(-0.4, 0, 38.0, 5.6, 6.6, n), oval(-0.4, 0, 38.8, 6.4, 7.4, n), oval(-0.4, 0, 38.6, 5.6, 6.6, n), oval(-0.4, 0, 36.0, 4.6, 5.6, n)], STEELDK.mix(PLATE, 0.5), False, False), tube([(-0.4 + 6.4 * math.cos(t), 7.4 * math.sin(t), 38.7) for t in np.arange(n) * tau / n], 0.42, on(STEELLT, 0.8), 5, closed=True))  # the gorget
        q.add(moonlet(4.9, SILVER, 2.0, 0.42, 0.0, 1.0).aim((10.5, 0, 28.9), (1, 0, 0.06)))  # its breast's crescent, a cold light in it
        if not far(): q.add(ball((10.9, 0, 30.0), (0.9, 1.5, 1.5), on(MOONLIT, 2.4), 11, 6))
        if fine(): q.add(*[hoop((10.7, 0, 30.0), (1, 0, 0.06), 1.8, 0.28, on(SILVER, 2.4), 16, 4)], *[stud((3.4, s * 8.6, 34.9), (0.3, s * 0.5, 1), 1.3, SILVER, 2.0) for s in (-1, 1)])
        return q
    def cape_():
        n = R(36, 12); r = R(13, 5); G = []
        for u in np.linspace(0, 1, r):
            row = []
            for w in np.linspace(-1, 1, n): a = pi + w * (1.42 - 0.30 * u); f = 1 + 0.085 * math.sin(w * 11 + 1.6 * u + 0.5) * ss(0.05, 0.7, u); row.append((-0.8 + (6.6 + 6.6 * u) * math.cos(a) * f - 2.2 * u, (10.6 + 4.6 * u) * math.sin(a) * -1 * f, 36.0 - (32.6 - 4.6 * abs(math.sin(w * pi * 2)) ** 0.8 * u) * u - 1.4 * (1 - u) * abs(w)))
            G.append(row)
        G = np.array(G); q = surf(G, DUSK, 0.6, DUSKDK if far() else DUSKDK.mix(DUSK, 0.25), False, [(1, 0, g[:, 2].mean()) for g in G], wall=TRIM, walls='sb')
        for i in range((r - 2) * (n - 1), (r - 1) * (n - 1)): q.m[i] = TRIM
        if fine():
            q.add(hem(G, 0.42, on(SILVER, 0.7), out=0.1), *[tube(G[:, e], 0.42, on(SILVER, 0.7), 5) for e in (0, -1)]); T = q.tree(); at = lambda y, z: touch(T, (-60, y, z), (0, y, z)); p, o = at(0, 22); q.add(moonlet(5.0, SILVER, 1.2, 0.42, 0.0, 0.5).aim(p + o * 0.4, (o[0], 0, o[2])))
            q.add(*[star4(k, SILVER, 1.2, 0.3).aim(p + o * 0.4, o) for (p, o), k in ((at(y, z), k) for y, z, k in ((0, 23.4, 1.5), (-5.5, 27, 0.9), (5.8, 26, 1.1), (-7.4, 17, 1.2), (6.8, 14.6, 0.9), (-3.0, 11.6, 0.9), (2.6, 9.0, 1.3), (-8.0, 8.6, 0.8)))])
        return q
    def helm():
        q = ball((-0.4, 0, 0.6), (7.0, 6.5, 7.6), PLATE, 24, 14).warp(lambda x, y, z: (x, y, z + 0.9 * math.exp(-(y * y + x * x) / 9) * (z > 0))); v = Part()
        lon, lat = np.linspace(-1.30, 1.30, R(17, 7)), np.linspace(0.40, -0.92, R(9, 4)); f = lambda a, b: np.array([(7.7 + 3.4 * math.exp(-(a / 0.42) ** 2) * ss(0.35, -0.35, b) * (1 - 0.45 * ss(-0.35, -0.95, b))) * math.cos(a) * math.cos(b * 0.85) - 0.2, 7.1 * math.sin(a) * math.cos(b * 0.8), 8.0 * math.sin(b) + 0.4])  # its visor, drawn out to a beak
        g = np.array([[f(a, b) for a in lon] for b in lat]); v.add(surf(g, PLATE.mix(STEELLT, 0.55), 0.7, STEELDK, False, (0, 0, 0), walls='tbs').paint(lambda c, w: w.but(bias=0.7))); T = v.tree(); q.add(v)
        for s in (-1, 1):  # the slits it sees through, cold light in them
            o = [(1.0, 0.2), (3.2, 0.5), (5.6, 1.7), (5.7, 3.0), (3.0, 1.9), (1.0, 1.4)]; at = lambda y, z, k: touch(T, (60, s * y, z), (0, s * y * 0.7, z))[0] + (k, 0, 0); m0 = (3.2, 1.45)
            for k, j, dx, m, b in ((1.12, 1.5, 0.12, VOID, 1.6), (0.80, 0.60, 0.30, lit(0.80, 0.70, 1.0), 2.2)): P = [at(m0[0] + (y - m0[0]) * k, m0[1] + (z - m0[1]) * j, dx) for y, z in o]; q.add(orient(Part(P + [at(*m0, dx + 0.1)], [(i, (i + 1) % 6, 6) for i in range(6)], on(m, b)), lambda c: (1, 0, 0)))
            if fine(): q.add(*[tube([touch(T, (60, s * y, z), (0, s * y * 0.6, z))[0] + (0.08, 0, 0) for z in (-1.4 - 0.2 * i, -3.4 - 0.1 * i)], 0.30, on(VOID, 1.5), 4, up=(1, 0, 0)) for i, y in enumerate((1.5, 2.7, 3.9))], lathe([(-0.4, 1.9), (0.5, 1.9), (0.9, 1.3), (1.0, 0.2)], on(SILVER, 1.0), 12, False, False).aim((-0.2, s * 6.9, 1.0), (0, s, 0)))
        if fine(): q.add(tube(g[0], 0.42, on(TRIM, 1.2), 5), tube(g[:, len(lon) // 2] + (0.15, 0, 0), 0.34, on(STEELLT, 1.3), 5, up=(0, 1, 0)))
        # its crest: the moon's crescent, horns up
        n = 27 if best() else 17 if fine() else 9; a = np.linspace(-2.32, 2.32, n); u = np.linspace(0, 1, n); s = np.sin(pi * np.clip(u, 0.004, 0.996)); c = np.array([0.4, 0, 9.6]); d = np.stack([0 * a, np.sin(a), -np.cos(a)], 1); r1 = 11.2; w = 5.0 * s ** 0.8 + 0.06; X = np.array([1.0, 0, 0]); th = 1.35 * s ** 0.6 + 0.04
        ring_ = lambda i: [c + d[i] * r1, c + d[i] * (r1 - w[i] * 0.5) + X * th[i], c + d[i] * (r1 - w[i]), c + d[i] * (r1 - w[i] * 0.5) - X * th[i]]; P = [p for i in range(n) for p in ring_(i)]; mid = c + d * (r1 - w * 0.5)[:, None]
        cr = orient(Part(P, [(i * 4 + j, i * 4 + (j + 1) % 4, (i + 1) * 4 + (j + 1) % 4, (i + 1) * 4 + j) for i in range(n - 1) for j in range(4)], MOON.but(gloss=0.75)), lambda p: p - mid[np.argmin(((mid - p) ** 2).sum(1))]); q.add(cr)
        if fine(): q.add(tube((c + d * (r1 - w)[:, None])[1:-1], 0.24, on(MOONLIT, 0.8), 4, up=X))
        # a plume falling behind
        for i, (y, m, k) in enumerate(((0, DUSKLT, 1.0), (1.5, DUSK, 0.9), (-1.5, DUSK, 0.92), (0.8, DUSKLT, 0.74), (-0.9, DUSK.mix(DUSKLT, 0.5), 0.78)) if not far() else ((0, DUSKLT, 1.2),)):
            P = smooth_path([(-1.6, y * 0.4, 7.6), (-4.6, y * 0.8, 11.6 * (0.8 + 0.2 * k)), (-9.6, y * 1.3, 11.0 * k), (-13.0, y * 1.6, 4.6 * k), (-13.6, y * 1.9, -4.6 * k)], R(12, 5)); q.add(tube(P, np.interp(np.linspace(0, 1, len(P)), [0, 0.35, 0.7, 1], [0.9, 2.2 * k, 1.9 * k, 0.1]), m, 8, up=(0, 1, 0), flat=1.25, least=4))
        return q.turn('y', -0.16).move(0.6, 0, 42.6)
    def pad():  # the left shoulder's: a round plate with a rolled rim, two lames under it
        q = Part(); P = PLATE.mix(STEELLT, 0.25)
        for i, (k, z, y) in enumerate(((1.0, 0.0, 0.0), (0.96, -2.8, 1.1), (0.86, -5.2, 1.7)) if not far() else ((1.05, -1.0, 0.0),)): q.add(dome((0, y, z), (7.1 * k, 6.6 * k, 5.8 * k), P if i == 0 else PLATE.mix(STEELDK, 0.18 * i), (-pi + 0.01, pi - 0.01), (-0.10, 1.45) if i == 0 else (-0.12, 0.72), 20, 7 if i == 0 else 4, 1.0, MAIL))
        if not far(): q.add(hoop((0, 0, -0.6), (0, 0, 1), 7.15, 0.62, on(STEELLT, 0.8), 30, 6, ry=6.65), hoop((0, 0, 2.7), (0, 0, 1), 6.15, 0.30, on(TRIM, 0.9), 26, 4, ry=5.7))
        if fine(): q.add(hoop((0, 1.1, -3.4), (0, 0, 1), 6.85, 0.34, on(TRIM, 0.7), 26, 4, ry=6.35), moonlet(2.5, SILVER, 1.6, 0.42, 0.0, 0.6).aim((3.6, 2.6, 4.2), (0.55, 0.42, 0.72), (0, 0, 1)))
        return q.turn('x', -0.30)
    def boot():  # from the ankle, 4 over the floor: a sabaton of lames, long in the toe
        q = lathe([(-3.0, 3.6), (0.8, 3.0), (2.6, 3.6)], PLATE, 12, True, False, 5).turn('y', -pi / 2); n = sides(18, 8)
        q.add(skin([np.array([(1.6 + (rx + (1.6 if math.cos(t) > 0 else 0) * max(0, math.cos(t)) ** 3) * math.cos(t), ry * math.sin(t) * (1 - 0.18 * max(0, math.cos(t))), z) for t in np.arange(n) * tau / n]) for z, rx, ry in ((-4.0, 5.9, 3.9), (-2.8, 6.1, 4.0), (-1.2, 5.2, 3.6), (1.2, 3.0, 2.7))], PLATE, False, True).paint(lambda c, w: STEELDK if c[2] < -2.9 else w))
        if fine(): q.add(*[tube([(x, 3.9 * math.cos(t) * k, -3.6 + 3.4 * math.sin(t) * h) for t in np.linspace(0.1, pi - 0.1, 9)], 0.34, on(STEELLT, 0.8), 4, up=(1, 0, 0)) for x, k, h in ((3.2, 0.98, 1.0), (5.2, 0.88, 0.80), (7.0, 0.66, 0.56))], hoop((0, 0, 2.2), (0, 0, 1), 3.55, 0.42, on(TRIM, 0.8), 16, 4))
        return q
    drape = lambda x, y, z: min(1.0, max(0.0, (34.0 - z) / 33.0))
    return dict(hips=hips(), skirt=skirt(), chest=chest(), cape=cape_(), helm=helm(), pad=pad(), thigh=limb(7.6, 4.4, 3.7, MAIL, PLATE), shin=limb(7.6, 3.6, 3.0, MAIL, PLATE, PLATE.mix(STEELLT, 0.4), TRIM), boot=boot(), upper=limb(8.8, 3.3, 2.9, MAIL, PLATE), fore=limb(8.4, 3.0, 3.1, MAIL, PLATE, PLATE.mix(STEELLT, 0.4), TRIM), fist=closed(MAIL.mix(STEEL, 0.45), PLATE.mix(STEELLT, 0.4), 1.15), moon=lunar()), dict(cape=drape, skirt=lambda x, y, z: min(1.0, max(0.0, (18.5 - z) / 17.0)))


# --- The dial -------------------------------------------------------------------------------------------------------------

def gnomon():
    """A sundial that walks: a chipped slab on lion's feet, its dial ringed in gold, a sun beaten into its middle with the fin that casts the hour;
    light in its cracks, and on a crook of bronze behind it a sun shut in a cage."""
    STONE = Mat(0.47, 0.405, 0.36, 0.06); PALE = Mat(0.66, 0.585, 0.50, 0.08); EDGE = Mat(0.80, 0.72, 0.61, 0.1); DARK_ = Mat(0.27, 0.23, 0.21, 0.05); LEAK = lit(1.0, 0.62, 0.22); HOUR = lit(1.0, 0.80, 0.36)
    def outline(k=0.0, n=9):
        n = R(n, 3); top = [(16.2 * math.cos(t), 14.8 + 3.0 * math.sin(t)) for t in np.linspace(0, pi, n)]; o = [(-19.6, -14.4), (19.6, -14.4), (19.6, 11.6), (18.6, 14.0)] + top + [(-18.6, 14.0), (-19.6, 11.6)]
        if not k: return o
        c = np.array([0, 0.6]); s = (1 - k / 19.6, 1 - k / 16.6); return [((y - c[0]) * s[0] + c[0], (z - c[1]) * s[1] + c[1]) for y, z in o]
    def chipped(q, seed, n, deep=1.0):
        """Corners and edges knocked off it."""
        me = q.to_mesh(); mats = q._mats + [PALE.mix(STONE, 0.35)]; bm = bmesh.new(); bm.from_mesh(me); g = np.random.RandomState(seed)
        for _ in range(n):
            s = np.array([g.choice((-1, 1)) * (0.5 + g.rand()), g.choice((-1, 1)) * (0.35 + 0.8 * g.rand()), g.choice((-1, 1)) * (0.2 + 0.8 * g.rand())]); s = unit(s); far_ = max(np.array(v.co[:]) @ s for v in bm.verts); r = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=s * (far_ - deep * (0.7 + 1.1 * g.rand())), plane_no=s, clear_outer=True)
            for f in bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary])['faces']: f.material_index = len(mats) - 1
        bm.verts.index_update(); p = Part([v.co[:] for v in bm.verts], [tuple(v.index for v in f.verts) for f in bm.faces], [mats[min(f.material_index, len(mats) - 1)] for f in bm.faces]); bm.free(); return p
    def slab():
        b = plate(outline(), 11.8, STONE).move(5.4, 0, 0); q = Part(); b = chipped(b, 5, 9, 1.5) if not far() else b
        if fine(): b.bevel(0.55, 1, 30)
        T = b.tree(); q.add(b)
        if not far():
            o0, o1, o2, o3 = ([(x, y, z) for y, z in outline(k)] for x, k in ((5.2, 0.9), (6.5, 1.3), (6.5, 3.4), (5.2, 3.9))); fr = skin([np.array(o) for o in (o0, o1, o2, o3)], PALE, False, False); mid = np.array([5.2, 0, 0.6]); orient(fr, lambda c: (1.0, 0, 0) if c[0] > 6.4 else (0.2, *((c - mid)[1:] * (1 if max(abs(c[1]) / 17.4, abs(c[2] - 0.6) / 14.6) > 0.965 else -1)))); q.add(chipped(fr, 3, 0).paint(lambda c, w: w.but(bias=0.5)))
        # its dial
        D = np.array([5.4, 0, 0.8]); dial = Part()
        dial.add(lathe([(0, 13.6), (1.3, 13.6), (1.9, 13.0), (1.9, 12.4), (1.1, 11.9)], on(GOLD, 0.9), 44, False, False, 12), lathe([(1.1, 11.9), (1.1, 7.4), (0.7, 7.1), (0.7, 6.8), (1.2, 6.5), (1.2, 3.0)], on(PALE, 1.0), 40, False, False, 12) if not far() else lathe([(1.2, 11.9), (1.2, 0.1)], on(PALE, 1.0), 40, False, False, 12))
        if fine(): dial.add(hoop((1.9, 0, 0), (1, 0, 0), 12.7, 0.22, on(GOLDLT, 1.8), 44, 4), hoop((1.0, 0, 0), (1, 0, 0), 6.95, 0.25, on(GOLDDK, 1.4), 36, 4))
        for i in range(12):  # the hours, light let into the stone
            a = i * tau / 12 + pi / 2; big = i % 3 == 0; r0, r1, w = (8.0, 11.3, 0.62) if big else (9.0, 11.2, 0.42)
            if far(): w = 0.8
            p = plate([(-w, r0), (w, r0), (w * 0.55, r1), (-w * 0.55, r1)], 0.35, on(HOUR, 2.0)); dial.add((p.drop(lambda c: c[0] < -0.3) if far() else p).move(1.45, 0, 0).turn('x', a - pi / 2))
            if best(): dial.add(onring(ball((0, 0, 0), (0.42, 0.3, 0.42), on(GOLD, 1.8), 6, 4), a + tau / 24, 10.6, 1.2))
        dial.add(sun(5.6, GOLD, GOLDLT, 12 if fine() else 8, 1.8, 0.9).move(1.1, 0, 0)); q.add(dial.move(*D))
        fin = Part([(6.4, y, z) for y in (-0.6, 0.6) for z in (-0.9, 9.0)] + [(15.6, y * 0.4, 0.4) for y in (-0.6, 0.6)] + [(11.0, y * 1.0, -0.9) for y in (-0.6, 0.6)], [(0, 1, 4, 6), (2, 7, 5, 3), (1, 3, 5, 4), (0, 6, 7, 2), (6, 4, 5, 7)], on(GOLD, 2.6)); orient(fin, lambda c: c - (9.8, 0, 2.0)); q.add(fin)  # the fin that casts the shadow
        if fine(): q.add(tube([(6.6, 0, 9.2), (11.0, 0, 5.0), (15.8, 0, 0.5)], [0.45, 0.42, 0.2], on(GOLDLT, 3.0), 5, up=(0, 1, 0)))
        if not far():
            q.add(sun(2.7, GOLD, None, 8, 1.4, 0.5).move(5.5, 14.2, 11.0), moonlet(2.2, SILVER, 1.4, 0.45, 0.5, 0.5).move(5.5, -14.2, 11.0), star4(2.2, GOLD, 1.4, 0.5).move(5.5, 14.4, -10.2), star4(2.2, GOLD, 1.4, 0.5).move(5.5, -14.4, -10.2))
            for l, s in (([(19.4, 6.0), (17.0, 3.0), (17.8, -1.6), (15.4, -5.4)], 1), ([(-9.0, -14.0), (-11.8, -11.6), (-15.2, -7.0), (-17.4, -4.0), (-19.2, -4.8)], 2), ([(4.0, 17.4), (6.2, 15.2), (9.6, 14.2)], 3)): q.add(crack(q.tree(), l, LEAK, 0.42, 2.2, (60, 0, 0), 0.5, s, 0.05))
        # the plinth
        n = sides(40, 12); L = ((-19.4, 7.2, 21.2), (-18.7, 8.0, 22.0), (-16.2, 8.0, 22.0), (-15.4, 7.3, 21.3), (-14.3, 7.0, 20.9), (-13.4, 6.3, 20.0)) if not far() else ((-19.4, 8.0, 22.0), (-15.4, 8.0, 22.0), (-13.8, 6.3, 20.0)); q.add(skin([oval(-0.5, 0, z, hx, hy, n, 9.0) for z, hx, hy in L], PALE, True, False))
        if fine(): q.add(band(-17.4, 8.0, 22.0, 0.5, 0.35, on(GOLD, 0.7), 9.0, 44, 0.15, (-0.5, 0)), *[spar(-1.2, 1.6, 0.9, 0.4, on(GOLD, 0.9), foot=1.0, at=0.05).aim((6.5, y, -14.9), (0.15, 0, 1), (1, 0, 0)) for y in np.linspace(-17.5, 17.5, 11)])
        # its back: a bracket, the crook that carries the lantern
        q.add(tube(smooth_path([(-5.6, 0, -5.6), (-11.0, 0, -7.4), (-18.0, 0, -4.4), (-22.4, 0, 3.0), (-25.4, 0, 14.6)], R(15, 6)), np.linspace(2.1, 1.5, R(15, 6)), BRONZE, 9, up=(0, 1, 0), least=4))
        if not far():
            q.add(plate([(3.6 * math.cos(t), 6.4 * math.sin(t) - 4.0) for t in np.arange(12) * tau / 12], 1.6, BRONZE, 0.4).turn('z', pi).move(-6.2, 0, 0), sun(9.0, PALE, STONE, 12, 0.6, 1.0).turn('z', pi).move(-6.3, 0, 7.4))
            q.add(*[ferrule_((-5.9, 0, -5.6), (-1, 0, -0.35), 2.2, 1.6), ferrule_((-19.6, 0, -2.2), (-0.7, 0, 1.0), 1.9, 1.3), ferrule_((-25.1, 0, 13.4), (-0.24, 0, 1), 1.6, 1.4)])
        if fine(): q.add(tube(smooth_path([(-9.6, 0, -7.2), (-13.6, 0, -1.6), (-11.6, 0, 2.2), (-9.2, 0, 0.2), (-10.8, 0, -1.6)], 14), np.linspace(1.0, 0.45, 14), on(BRONZE.mix(GOLD, 0.35), 0.4), 6, up=(0, 1, 0)))  # a scroll in its bend
        return q
    def hand():  # along y from its pin: the sun at its point, the moon at its tail
        q = Part().add(spar(1.2, 9.6, 1.0, 0.55, GOLD, GOLDDK.mix(GOLD, 0.5), at=0.2, foot=0.6).turn('z', pi / 2).turn('y', pi / 2))
        if not far(): q.add(lathe([(-0.5, 1.6), (0.4, 1.5), (0.8, 0.8), (0.9, 0.05)], on(GOLDLT, 0.5), 12, False, False), sun(1.9, GOLD, FLARE, 8, 0.6, 0.5).move(0.3, 7.0, 0), tube([(0, 0, 0), (0, -3.0, 0)], 0.5, GOLD, 5, up=(1, 0, 0)), moonlet(1.7, SILVER, 0.6, 0.45, pi / 2, 0.4).move(0.2, -4.2, 0))
        return q
    def foot():  # a lion's, from the ankle, 5 over the floor
        q = Part(); D2 = STONE.mix(DARK_, 0.35)
        if far(): return q.add(block((2.0, 0, -1.6), (7.0, 5.6, 3.4), D2, 3, 0, 2, 0.1, EDGE, (0.7, 0.8)), *[tube([(8.0, y, -2.6), (11.8, y, -4.6)], [1.7, 0.4], GOLD, 4, True, False, least=3) for y in (-2.9, 2.9)])
        q.add(block((0.0, 0, 3.0), (4.4, 4.8, 4.6), D2, 4, 0.5, 2, 0.06, EDGE.mix(STONE, 0.4), (1.05, 1.05)), block((2.6, 0, -1.7), (5.6, 5.6, 3.3), D2, 7, 0.6, 3, 0.08, EDGE.mix(STONE, 0.3), (0.62, 0.78)))
        for i, y in enumerate((-3.7, 0, 3.7)): x = 8.0 + (0.9 if i == 1 else 0); q.add(block((x, y, -2.8), (2.7, 1.72, 2.2), D2.mix(PALE, 0.25), 11 + i, 0.5, 1, 0.05, EDGE, (0.72, 0.85)), claw([(x + 2.0, y, -2.3), (x + 3.9, y, -2.6), (x + 4.7, y, -4.9)], 1.05, GOLD, n=7, steps=6))
        return q
    def lamp():  # the cage, for a sun 7 across its half
        q = Part(); n = 6 if not far() else 4
        for i in range(n): a = (i + 0.5) * tau / n; q.add(tube([(8.4 * math.cos(b) * math.cos(a) * (1.0 + 0.05 * math.sin(2 * b)), 8.4 * math.cos(b) * math.sin(a), 8.6 * math.sin(b)) for b in np.linspace(-1.32, 1.32, R(13, 5))], 0.62 if not far() else 0.8, GOLD, 6, up=(math.sin(a), -math.cos(a), 0), least=3))
        q.add(hoop((0, 0, 0), (0, 0, 1), 8.5, 0.55, on(GOLDLT, 0.4), 36, 5) if not far() else Part(), lathe([(-11.2, 0.8), (-10.2, 1.7), (-9.4, 1.6), (-8.4, 3.6), (-7.2, 4.4), (-6.6, 4.2)], GOLDDK.mix(GOLD, 0.5), 18, True, False, 6).turn('y', -pi / 2), lathe([(6.8, 4.0), (7.6, 4.2), (9.4, 2.6), (10.2, 1.2), (10.8, 1.5), (11.4, 1.3), (12.2, 0.9), (16.6, 0.05)], GOLDDK.mix(GOLD, 0.6), 16, False, False, 6).turn('y', -pi / 2))
        if fine():
            for i in range(n): a = (i + 0.5) * tau / n; q.add(stud((8.8 * math.cos(a), 8.8 * math.sin(a), 0), (math.cos(a), math.sin(a), 0), 1.0, GOLDLT, 0.8)); q.add(claw([(4.0 * math.cos(a), 4.0 * math.sin(a), 7.6), (6.4 * math.cos(a), 6.4 * math.sin(a), 9.0), (7.0 * math.cos(a), 7.0 * math.sin(a), 11.4)], 0.9, GOLD, n=6, steps=5))
            q.add(*[hoop((0, 0, s * 5.0), (0, 0, 1), 7.15, 0.30, on(GOLD, 0.4), 30, 4) for s in (-1, 1)])
        return q
    def sun_():
        q = ball((0, 0, 0), 6.6, SUN, 20, 12)
        for i in range(4 if not far() else 0): n = R(15, 7); U = np.linspace(0, 1, n); b = lambda u: 1.7 * (u - 0.5) * (1 if i % 2 else -1); q.add(tube([6.7 * np.array([math.cos(i * tau / 4 + 2.2 * u) * math.cos(b(u)), math.sin(i * tau / 4 + 2.2 * u) * math.cos(b(u)), math.sin(b(u))]) for u in U], 0.9 * np.sin(pi * np.clip(0.03 + 0.95 * U, 0, 1)) + 0.03, on(FLARE, 0.5), 4, up=(0, 0, 1), flat=0.3))
        return q
    return dict(slab=slab(), hand=hand(), foot=foot(), lamp=lamp(), sun=sun_()), {}


def ferrule_(at, d, r, long, m=GOLD): return lathe([(-long, r), (-long * 0.6, r * 1.3), (long * 0.6, r * 1.3), (long, r)], on(m, 0.6), 12, True, True, 5).aim(at, d, (0, 1, 0))


KIN = dict(Ember=ember, CoronaPriest=coronapriest, Heliograph=heliograph, Moonward=moonward, Gnomon=gnomon, DuskLobber=dusklobber, Sickle=sickle, Nova=nova)
ROBED = ('robe', 'chest', 'hood')
STANDS = dict(CoronaPriest=ROBED, Heliograph=ROBED, DuskLobber=ROBED, Sickle=ROBED, Moonward=('hips', 'chest', 'helm', 'skirt', 'cape'))  # what stands as it was modelled: these shade one another


def write(out, name):
    """Its groups at each fineness, and how far each corner of one follows its bend."""
    m = Model(); stands = STANDS.get(name, ())
    for li, k in enumerate(Model.LODS):
        Q.k = k; parts, weights = KIN[name]()
        for g, p in parts.items(): m.put(li, g, p, weights.get(g))
    m.save(out, near=lambda n: [o for o in stands if o != n] if n in stands else [], against=lambda n: [], longest=(6.0, 9.0, 24.0), rays=48, reach=8.0, dark=0.58, free=[g for g in m.groups if g not in stands])


if __name__ == '__main__':
    Model.LODS = Model.LODS if len(Model.LODS) == 1 else (1.0, 0.58, 0.30)
    if os.environ.get('LEVEL'): Model.LODS = (float(os.environ['LEVEL']),)
    for name in sys.argv[2:] or KIN: write('%s/%s.bytes' % (sys.argv[1], name), name)

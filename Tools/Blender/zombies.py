"""The Lich's horde in Blender: Zombie Infection's seven and his Grave Caller, rotten flesh, torn cloth, bone and lit sores.
`Tools/Blender/build.sh zombies [Shambler ...]` writes Assets/Resources/Models/<Name>.bytes; posed by Game/Views/Models/ZombieBlender.cs.

Flesh and cloth are sculpted: solids melted together as distance fields (WardenLineup/clay.py), meshed once and thinned by Blender to so
many triangles a fineness (`clay`). What is cut to a shape (teeth, nails, ribs, buckles) is built with the kit.

Groups (the pose code places them):
  torso       upright from the waist at 0, the neck at (2, 0, 20)
  hips        where they stand
  head, jaw   round the head's middle, looking along x; the jaw hinged at HINGE
  arm..., leg...   along x from the shoulder or the hip, z the elbow's or the knee's outer side, the weight past the bend (BmSleeve)
  hand        a left hand from its wrist along x, palm down
  foot, boot  from the ankle, its toes along x"""
import functools
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from shapes import *
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'WardenLineup'))
import clay as C
import cult as K
from clay import ell, cap, sph, smin, smax, chain, noise, step

HINGE = (0.4, 0, -2.2)
TOOTH = Mat(0.93, 0.88, 0.66, 0.35); NAIL = Mat(0.17, 0.15, 0.10, 0.45); RIB = Mat(0.88, 0.84, 0.68, 0.3); GUT = Mat(0.27, 0.07, 0.12, 0.45); MAW = Mat(0.13, 0.035, 0.06, 0.3)
LAMP = lit(0.92, 1.0, 0.45)  # their eyes and spores (a called one's go cyan: bmHot)


def best(): return Q.k > 0.8
def far(): return Q.k < 0.4
def lod(*n): return n[0 if best() else 1 if fine() else 2]
def unit(v): v = np.asarray(v, float); return v / max(1e-9, np.linalg.norm(v))
def A(*v): return np.array(v, float)


# --- Clay -----------------------------------------------------------------------------------------------------------------

@functools.lru_cache(None)
def meshed(name, h):
    """The solid's surface, without the crumbs a jagged edge leaves loose (they can't be thinned)."""
    f, lo, hi = SOLIDS[name]; m = C.mesh(f, h, (lo, hi)); T = m.T; n = len(m.P); k, own = connected_components(coo_matrix((np.ones(3 * len(T)), (T.ravel(), T[:, (1, 2, 0)].ravel())), (n, n)), False)
    T = T[np.bincount(own[T[:, 0]], minlength=k)[own[T[:, 0]]] > 0.012 * len(T)]; used, at = np.unique(T, return_inverse=True); return m.P[used].astype(float), at.reshape(-1, 3)
SOLIDS = {}

def clay(name, f, lo, hi, n, m, h=0.3):
    """The solid `f` (points -> how far outside) between lo and hi, thinned to n triangles (one a fineness)."""
    SOLIDS[name] = f, lo, hi; P, T = meshed(name, h); q = Part(P, T, m)
    return q.mod(('DECIMATE', dict(ratio=min(1.0, lod(*n) / len(T)), use_collapse_triangulate=True)))


def both(P): S = P.copy(); S[:, 1] = np.abs(S[:, 1]); return S  # (the same on either side)
def lumps(P, s, seed=0): return np.asarray(noise(np.asarray(P, np.float32), s, seed), float)
def jag(a, teeth, seed): t = a * teeth; k = np.floor(t); f = t - k; h = np.abs(np.sin(k * 12.9898 + seed * 78.233) * 43758.5453) % 1; return (1 - np.abs(2 * f - 1)) * (0.35 + 0.65 * h)  # (torn edges: 0 .. 1)


# --- Colours that shade into one another ------------------------------------------------------------------------------------

def blend(c, to, k): k = np.clip(k, 0, 1)[:, None]; return c + (np.asarray(to, float) - c) * k

def flesh(col, dark, pale, seed=1, spots=(), gloss=0.22, soft=75, lump=5.0, more=None):
    """Rotten skin: patches gone dark, others pale; `spots`: (place, how far, colour, how much) round which it goes to another colour."""
    def tone(v, rgb):
        c = np.tile(rgb, (len(v), 1)); n = lumps(v, lump, seed); f = lumps(v, lump * 0.4, seed + 5)
        c = blend(c, dark, 0.34 * step(0.1, 1.0, n) + 0.20 * step(0.5, 1.1, f)); c = blend(c, pale, 0.38 * step(0.25, 1.1, -n))
        for at, r, to, k in spots: c = blend(c, to, k * (1 - step(0.45, 1.0, np.linalg.norm((v - A(*at)) / np.broadcast_to(np.asarray(r, float), 3), axis=1))))
        return c if more is None else more(v, c)
    return Mat(*col, gloss, tone=tone, soft=soft)


def cloth_of(col, seed=1, dirt=(0.12, 0.10, 0.08), edge=None, gloss=0.08, soft=50, grime=0.45, low=None, stains=()):
    """Old cloth: dirt in patches, more of it down at `low` (z, over how far); `edge(places)`: how far from its torn edge, frayed paler."""
    def tone(v, rgb):
        c = np.tile(rgb, (len(v), 1)); c = blend(c, dirt, grime * step(0.0, 1.2, lumps(v, 6.0, seed)))
        if low: c = blend(c, dirt, 0.5 * (1 - step(low[0], low[0] + low[1], v[:, 2])))
        for at, r, to, k in stains: c = blend(c, to, k * (1 - step(0.5, 1.0, np.linalg.norm((v - A(*at)) / np.broadcast_to(np.asarray(r, float), 3), axis=1) + 0.18 * lumps(v, 2.5, seed + 3))))
        if edge is not None: c = blend(c, np.minimum(1, rgb * 1.35 + 0.10), 0.75 * (1 - step(0.15, 0.9, np.abs(edge(v.astype(np.float32))))))
        return c
    return Mat(*col, gloss, tone=tone, soft=soft)


# --- What they share --------------------------------------------------------------------------------------------------------

def head_solid(gaunt=0.0, brow=1.0, ears=(1, 1), neck=(3.0, 2.8), nose=1.0, mouth=1.0, skull=(6.0, 5.2, 5.3), sockets=(1.6, 1.35)):
    """A dead head without its jaw, looking along x."""
    def f(P):
        S = both(P); d = ell(S, (-0.9, 0, 1.7), skull); d = smin(d, ell(S, (2.0, 0, -0.8), (4.0, 4.3 - 0.4 * gaunt, 4.4)), 1.5)
        d = smin(d, chain(S, [(5.2, 0, 2.2), (4.6, 2.2, 2.75), (2.7, 4.3, 1.9)], [0.95 * brow, 1.1 * brow, 0.8], 0.5), 0.8)
        d = smin(d, ell(S, (3.4, 3.6, -1.2), (1.9, 1.25, 1.0)), 0.8); d = smin(d, ell(S, (3.8, 0, -3.0), (2.4, 2.9, 1.5)), 1.0)
        d = smin(d, cap(S, (5.4, 0, 1.3), (6.2, 0, -0.7), 0.65, 0.95 * nose + 0.05), 0.6)
        for s, k in ((1, ears[0]), (-1, ears[1])):
            if k: d = smin(d, ell(P, (-0.5, s * 5.1, 0.0), (1.35 * k, 0.75, 2.0 * k), C.Fr(yaw=s * 0.35).R), 0.4); d = smax(d, -ell(P, (0.1, s * 5.75, 0.2), (0.75 * k, 0.5, 1.15 * k)), 0.25)
        if neck: d = smin(d, cap(S, (-1.8, 0, -2.6), (-4.2, 0, -9.0), neck[0], neck[1]), 1.6)
        d = smax(d, -ell(S, (5.6, 2.2, 0.7), (2.1, sockets[0], sockets[1])), 0.45)
        d = smax(d, -ell(S, (6.9, 0.55, -1.25), (0.8, 0.42, 0.6)), 0.2)
        d = smax(d, -ell(S, (2.4, 5.3 - 0.4 * gaunt, -3.8), (3.0, 1.3 + 0.8 * gaunt, 1.7)), 1.0)
        return smax(d, -ell(S, (4.0, 0, -5.2), (3.6, 2.9 * mouth, 2.2)), 0.35)  # (the roof of its mouth)
    return f


def jaw_solid(P):
    S = both(P); d = chain(S, [(0.6, 4.2, -2.6), (1.5, 3.9, -5.2), (4.0, 2.5, -6.6), (5.3, 0, -6.9)], [0.85, 1.2, 1.2, 1.35], 0.7)
    return smin(d, ell(S, (2.6, 0, -6.5), (3.4, 3.2, 1.0)), 0.7)


def jaw(skin, teeth=7, tongue=True, n=(420, 170, 40), crooked=1.0, name='jaw', f=jaw_solid, tooth=TOOTH):
    q = clay(name, f, (-2, -7, -10), (8, 7, 0), n, skin, 0.28)
    if fine():
        q.add(ball((2.6, 0, -5.75), (2.9, 2.6, 0.5), on(MAW, 0.4), 10, 5))
        if tongue: q.add(ball((3.4, 0.3, -5.3), (2.4, 1.3, 0.55), on(Mat(0.50, 0.16, 0.22, 0.5), 0.8), 9, 5))
        for i in range(teeth):
            k = (i - (teeth - 1) / 2) / ((teeth - 1) / 2); a = k * 1.25; at = A(2.2 + 3.35 * math.cos(a), 3.3 * math.sin(a), -5.9)
            if rnd(i, teeth, 4.0) < 0.16 * crooked: continue
            h = 1.35 + 0.7 * rnd(i, 3.0); q.add(peg(at, at + (0.25 * math.cos(a), 0.2 * math.sin(a) + 0.25 * crooked * (rnd(i, 9.0) - 0.5), h), 0.52, tooth))
    return q


def peg(a, b, r, m, bias=0.6, n=6):
    """A tooth: a blunt peg."""
    a, b = A(*a), A(*b); return tube([a, a + (b - a) * 0.6, b], [r, r * 0.86, r * 0.34], on(m, bias), n if best() else 4, up=(1, 0, 0) if abs(unit(b - a)[2]) > 0.8 else (0, 0, 1))


def upper_teeth(teeth=8, seed=2, long=1.0, m=TOOTH):
    q = Part()
    for i in range(teeth if fine() else 0):
        k = (i - (teeth - 1) / 2) / ((teeth - 1) / 2); a = k * 1.2; at = A(2.3 + 3.25 * math.cos(a), 2.95 * math.sin(a), -3.4)
        if rnd(i, seed) < 0.14: continue
        q.add(peg(at, at + (0.15 * math.cos(a), 0.1 * math.sin(a), -(1.25 + 0.8 * rnd(i, seed, 2.0)) * long), 0.5, m))
    return q


def dead_eyes(m=LAMP, r=(1.25, 1.05), y=2.2, x=5.0, z=0.7):
    """Lit eyes sunk in their sockets, one wider than the other, a white-hot middle."""
    q = Part()
    for s, k in ((1, r[0]), (-1, r[1])):
        q.add(ball((x, s * y, z), (k * 0.8, k, k), on(m, 0.8), lod(12, 9, 5), lod(8, 6, 3)))
        if fine(): q.add(ball((x + 0.42 * k, s * y * 0.98, z), (k * 0.55, k * 0.45, k * 0.45), lit(1, 1, 0.92, bias=1.4), 8, 5), ball((x + 0.3, s * y, z), (k * 0.9, k * 1.6, k * 1.5), on(m.but(alpha=0.28), 0.4), 9, 6))
    return q


def hand(skin, nail=NAIL, grip=0.35, s=1.0, thin_=1.0, long=1.0, n=(520, 210, 44), name='hand', spread=1.0, nails=1.0):
    """A left hand from the wrist along x, palm down: big knuckles, broken nails; `grip` how far its fingers curl."""
    B = []
    for i, y in enumerate((-1.95, -0.65, 0.65, 1.85)):
        L = A(2.5, 2.1, 1.6) * (0.92, 1.08, 1.04, 0.84)[i] * long; at = A(3.6, y * 1.05, 0.25); a = 0.05 + 0.55 * grip; P = [A(1.4, y * 0.75, 0.1), at]
        for j in range(3): d = unit((math.cos(a), y * 0.13 * spread, -math.sin(a))); at = at + d * L[j]; P.append(at); a += (0.45 + 0.75 * grip) * (1, 0.8, 0)[j]
        B.append(P)
    t = [A(0.8, 1.5, -0.2), A(2.0, 3.0, -0.7), A(3.6, 3.9 - 0.8 * grip, -1.5 - 0.5 * grip), A(5.2, 3.9 - 1.6 * grip, -2.3 - 1.1 * grip)]
    def f(P):
        d = ell(P, (1.9, 0, 0), (2.7, 2.6 * (0.5 + 0.5 * thin_), 1.25)); d = smin(d, cap(P, (-2.6, 0, 0), (0.8, 0, 0), 1.45 * thin_, 1.5 * thin_), 0.9)
        for p in B:
            r = A(0.7, 0.86, 0.66, 0.62, 0.42) * thin_; e = chain(P, p, r, 0.25)
            for j in (1, 2): e = smin(e, sph(P, p[j + 0], 0.92 * thin_ if j == 1 else 0.78 * thin_), 0.3)
            d = smin(d, e, 0.45)
        return smin(d, chain(P, t, A(0.85, 0.82, 0.72, 0.45) * thin_, 0.3), 0.6)
    q = clay(name, f, (-5, -6, -7), (13, 7, 3), n, skin, 0.24)
    if fine():
        for p in B + [t]: d = unit(p[-1] - p[-2]); q.add(claw([p[-1] - d * 0.6 + (0, 0, 0.22), p[-1] + d * 0.7 * nails + (0, 0, 0.15), p[-1] + d * 2.0 * nails - (0, 0, 0.55 * nails)], 0.52, on(nail, 0.3), n=5, steps=4))
    return q.scale(s)


def foot(skin, nail=NAIL, n=(300, 120, 30), s=1.0, name='foot'):
    """A bare foot from its ankle, its toes along x."""
    def f(P):
        d = ell(P, (-0.9, 0, -2.2), (1.9, 1.6, 1.7)); d = smin(d, cap(P, (0, 0, 1.4), (0.2, 0, -1.4), 1.5, 1.6), 0.8); d = smin(d, chain(P, [(0.4, 0, -1.4), (2.6, 0.1, -2.4), (4.6, 0.1, -3.0)], [1.6, 1.6, 1.15], 0.6), 0.6)
        d = smin(d, ell(P, (4.4, 0.05, -3.05), (1.7, 2.2, 0.95)), 0.6)
        for i, (y, r, x) in enumerate(((-1.75, 0.85, 7.2), (-0.65, 0.66, 7.3), (0.25, 0.62, 7.0), (1.1, 0.58, 6.6), (1.85, 0.54, 6.0))): d = smin(d, cap(P, (4.6, y, -3.0), (x, y * 1.12, -3.25), r, r * 0.9), 0.25)
        return smax(d, -(P[:, 2] + 3.95), 0.25)
    q = clay(name, f, (-4, -4, -5), (10, 4, 4), n, skin, 0.26)
    if best():
        for y, r, x in ((-1.75, 0.6, 7.7), (-0.65, 0.46, 7.7), (0.25, 0.42, 7.4), (1.1, 0.4, 6.95), (1.85, 0.38, 6.3)): q.add(ball((x, y * 1.12, -2.85), (0.62, r, 0.36), on(nail, 0.4), 7, 4))
    return q.scale(s)


def boot(leather, sole, lace=None, n=(330, 130, 34), name='boot'):
    """A worn boot from the ankle, its toe scuffed."""
    def f(P):
        d = cap(P, (-0.3, 0, 2.6), (-0.1, 0, -0.8), 2.2, 2.15); d = smin(d, chain(P, [(-0.8, 0, -1.8), (2.4, 0, -2.0), (5.2, 0, -2.4)], [2.1, 2.0, 1.75], 0.8), 0.8)
        d = smin(d, C.tor(P, (-0.3, 0, 3.1), (0.12, 0, 1), 2.05, 0.55), 0.3); d = smax(d, -cap(P, (-0.3, 0, 2.6), (-0.3, 0, 6), 1.6, 1.7), 0.2)
        return smax(d, -(P[:, 2] + 3.5), 0.2)
    q = clay(name, f, (-5, -4, -5), (10, 4, 5), n, leather, 0.28)
    q.add(loft([(-4.0, 1.9, 5.3, 2.35, 2.6), (-3.0, 1.9, 5.45, 2.5, 2.6), (-2.7, 1.9, 5.2, 2.3, 2.6)][:None if fine() else 2], sole, lod(14, 14, 7)))
    if best() and lace: q.add(*[tube([(x, -1.4, z - 0.35), (x + 0.65, 0, z + 0.25), (x, 1.4, z - 0.35)], 0.26, on(lace, 0.5), 4) for x, z in ((1.9, 0.6), (2.6, -0.1), (3.5, -0.55))])
    return q


def rag_edge(x0, teeth, deep, seed):
    """Where a sleeve or a trouser leg is torn off: x0 less long rags, round it."""
    def f(P): a = np.arctan2(P[:, 2], P[:, 1]) / tau + 0.5; return P[:, 0] - (x0 - deep + deep * 1.6 * jag(a, teeth, seed))
    return f


def limb(name, skin, bones, cloth=None, sleeve=None, edge=None, n=(420, 170, 40), nc=(330, 130, 34), extra=None, cuts=(), long=22.0, h=0.28, wrinkle=0.35):
    """An arm or a leg, straight along x: flesh along `bones` [(x, y, z, r)], in a `sleeve` [(x, r)] as far as `edge` (rag_edge). A part and its weight."""
    pts = [A(b[0], b[1], b[2]) for b in bones]; rs = [b[3] for b in bones]
    def f(P):
        d = chain(P, pts, rs, 0.8)
        if extra is not None: d = extra(P, d)
        for at, r in cuts: d = smax(d, -ell(P, at, r), 0.3)
        return d
    q = clay(name, f, (-6, -6, -6), (long + 4, 6, 6), n, skin, h)
    if sleeve:
        sx, sr = [a for a, _ in sleeve], [b for _, b in sleeve]; mid = long / 2
        def g(P):
            r = np.hypot(P[:, 1], P[:, 2]); a = np.arctan2(P[:, 2], P[:, 1]); want = np.interp(P[:, 0], sx, sr)
            fold = wrinkle * np.sin(P[:, 0] * 2.1 + 1.6 * np.sin(a * 2 + 0.7) + 0.6 * a) * np.exp(-((P[:, 0] - mid) / 5.0) ** 2) + 0.6 * wrinkle * np.sin(a * 5 + P[:, 0] * 0.35)
            d = (r - want - fold) * 0.9; d = smax(d, sx[0] - P[:, 0], 0.8); d = smin(d, sph(P, (sx[0] + sr[0] * 0.7, 0, 0), sr[0]), 0.6)
            return smax(d, edge(P) * 0.55, 0.12) if edge else d
        q.add(clay(name + ' cloth', g, (-6, -8, -8), (long + 4, 8, 8), nc, cloth, h))
    return q, None, past_elbow(long)


def wrap(name, x0, x1, r, m, turns=5, n=(260, 110, 0), seed=1.0, h=0.24):
    """A bandage wound round a limb from x0 to x1, its radius r(x), each turn lapped over the last."""
    if far(): return Part()
    pitch = (x1 - x0) / turns; q = lambda P: (P[:, 0] - x0) / pitch - np.arctan2(P[:, 2], P[:, 1]) / tau
    def f(P):
        u = q(P) + 0.12 * np.sin(P[:, 1] * 1.3 + seed); t = u - np.floor(u); d = np.hypot(P[:, 1], P[:, 2]) - np.interp(P[:, 0], [x0, x1], r) - 0.45 * t
        return smax(d * 0.8, np.abs(P[:, 0] - (x0 + x1) / 2) - (x1 - x0) / 2, 0.15)
    return clay(name, f, (x0 - 1, -5, -5), (x1 + 1, 5, 5), n, m, h)


def cap_of_hair(name, m, line, r=(6.45, 5.75, 5.8), at=(-1.2, 0, 2.1), grooves=13, deep=0.45, n=(620, 230, 50), seed=1.0, teeth=9, rag=2.6, locks=()):
    """Matted hair on a head: combed back from the crown in clumps; `line(cos of the angle from ahead)`: how low it reaches there."""
    def f(P):
        q = P - np.asarray(at, np.float32); a = np.arctan2(q[:, 1], q[:, 0]); u = a / tau + 0.5; up = q[:, 2]
        d = ell(P, at, r) - deep * np.sin(a * grooves + 1.7 * np.sin(up * 0.7 + seed)) * step(5.6, 2.5, up) - 0.25 * lumps(P, 2.2, int(seed * 7))
        d = smax(d, (line(np.cos(a)) - rag * jag(u, teeth, seed) - q[:, 2]) * 0.75, 0.25)
        for p, rr in locks: d = smin(d, chain(P, p, rr, 0.4), 0.5)
        return d
    return clay(name, f, (-14, -9, -10), (8, 9, 10), n, m, 0.3)


def mushroom(at, up, r, h, cap_m, stem_m, gill_m, spots=5, seed=1, lamp=LAMP):
    """A spore cap on its stem: a domed top over ribbed gills, lit spots on it."""
    q = tube([(0, 0, -1.2), (0.15 * r, 0, h * 0.5), (0, 0, h)], [r * 0.34, r * 0.25, r * 0.3], stem_m, lod(8, 8, 4), up=(1, 0, 0)); g = np.random.RandomState(seed); n = sides(20, 7)
    top = [(h - 0.25 * r, 0.96), (h - 0.08 * r, 1.03), (h + 0.18 * r, 0.93), (h + 0.42 * r, 0.68), (h + 0.56 * r, 0.36), (h + 0.60 * r, 0.03)]; top = top if fine() else [top[1], top[3], top[5]]
    wob = 1 + 0.05 * np.sin(np.arange(n) * tau / n * 3 + seed)
    q.add(skin([oval(0, 0, z, r * k, r * k, n) * np.c_[wob, wob, np.ones(n)] for z, k in top], cap_m, False, True))
    under = skin([oval(0, 0, h - 0.02 * r, r * 0.26, r * 0.26, n), oval(0, 0, h - 0.25 * r, r * 0.96, r * 0.96, n) * np.c_[wob, wob, np.ones(n)]], gill_m, False, False); under.f = [t[::-1] for t in under.f]
    if best(): under.m = [gill_m if i % 2 else gill_m.mix(Mat(0, 0, 0), 0.35) for i in range(len(under.m))]
    q.add(under)
    for i in range(spots if fine() else min(2, spots)):
        a, k = tau * (i + 0.5 * g.rand()) / spots, 0.30 + 0.45 * g.rand(); z = np.interp(k, [0.03, 0.36, 0.68, 0.93], [h + 0.60 * r, h + 0.56 * r, h + 0.42 * r, h + 0.18 * r]); s = r * (0.13 + 0.09 * g.rand())
        q.add(ball((k * r * math.cos(a), k * r * math.sin(a), z), (s, s, s * 0.6), on(lamp, 0.8), lod(8, 8, 5), lod(5, 5, 3)))
    up = unit(up); return q.aim(A(*at), np.cross((0, 1, 0), up), up)


# --- The eight ----------------------------------------------------------------------------------------------------------------

SOCKET = lambda y, k=0.95: [((5.2, y, 0.7), (2.7, 2.6, 2.4), (0.04, 0.08, 0.06), k), ((5.2, -y, 0.7), (2.7, 2.6, 2.4), (0.04, 0.08, 0.06), k)]
MOUTH = ((4.2, 0, -4.4), (3.4, 3.4, 2.0), MAW.rgb, 1.0)
FLOOR = ((2.6, 0, -5.4), (3.2, 3.0, 1.3), MAW.rgb, 1.0)


def dead_man(G, GD, GP):
    """Its skin, any patch of it: `spots` as flesh() has them."""
    return lambda seed=1, **kw: flesh(G, GD, GP, seed, **kw)


def shambler():
    """One of the infected: a torn shirt over a wound with bared ribs, ripped jeans, one boot lost, spore caps grown out of its back."""
    GD = (0.10, 0.26, 0.13); skin_ = dead_man((0.36, 0.60, 0.26), GD, (0.60, 0.80, 0.38))
    SHIRT, JEANS = (0.43, 0.35, 0.44), (0.20, 0.27, 0.42); wound = A(1.2, -6.8, 8.6)
    body = [(-1.0, 0, 0, 5.2, 6.8), (4.0, 0.2, 0, 5.0, 6.6), (8.5, 0.5, 0, 5.6, 7.8), (12.5, 0.4, 0, 6.2, 9.0, 2.3), (15.6, -0.4, 0, 5.4, 8.6, 2.2), (18.0, -0.8, 0, 3.8, 5.6), (20.5, 0.4, 0, 2.6, 2.9)]
    def bulk(P): S = both(P); return smin(C.loft(P, body, 0.6), ell(S, (-0.4, 8.0, 14.6), (3.6, 3.0, 3.2)), 1.2)
    def hole(P): return ell(P, wound, (4.6, 5.0, 4.4)) + 0.6 * lumps(P, 2.4, 3)
    def mask(P):
        a = np.arctan2(P[:, 1], P[:, 0]); z = P[:, 2]
        vee = z - (12.6 + 6.4 * step(0.02, 0.95, np.abs(a - 0.1) / 0.95) + 5.5 * step(0.9, 1.5, np.abs(a)))
        return smax(smax((-2.2 + 3.6 * jag(a / tau + 0.5, 9, 2.0) - z) * 0.6, vee * 0.6, 0.2), -hole(P) * 0.9, 0.15)
    def shirt(P):
        a = np.arctan2(P[:, 1], P[:, 0]); w = 0.32 * np.sin(P[:, 2] * 1.25 + 2.2 * np.sin(a * 2 + 0.6)) * step(12, 3, P[:, 2]) + 0.22 * np.sin(a * 7 + P[:, 2] * 0.3)
        return smax(bulk(P) - 0.95 - w - 0.9 * step(4, -2, P[:, 2]), mask(P), 0.12)
    def meat(P): return smax(bulk(P), -ell(P, wound + (0.2, -1.6, 0), (3.6, 2.9, 3.7)), 0.5)
    t = clay('shambler meat', meat, (-9, -13, -2), (9, 13, 23), (760, 300, 70), skin_(2, spots=[(wound, (5.4, 5.4, 5.2), GUT.rgb, 1.0)]), 0.34)
    t.add(clay('shambler shirt', shirt, (-10, -14, -5), (10, 14, 23), (1500, 520, 110), cloth_of(SHIRT, 4, edge=mask, stains=[(wound, (6.6, 6.4, 6.4), (0.22, 0.07, 0.11), 0.8)]), 0.34))
    if fine():  # its ribs, and what is left between them
        for i, z in enumerate((5.6, 7.9, 10.2, 12.3)): k = R(8, 5); t.add(tube(smooth_path([(4.9, -4.4, z - 0.5), (3.3, -7.2, z - 0.2), (0.6, -8.0 - 0.2 * i, z + 0.3), (-2.2, -7.0, z + 0.9), (-3.6, -5.4, z + 1.2)], k), np.interp(np.linspace(0, 1, k), [0, 0.3, 0.8, 1], [0.5, 0.78, 0.74, 0.5]), RIB.but(bias=0.8), 6))
    capm = Mat(0.27, 0.50, 0.30, 0.35, tone=lambda v, c: blend(np.tile(c, (len(v), 1)), (0.62, 0.80, 0.40), 0.55 * step(-0.2, 1.0, lumps(v, 3.0, 2)))); stem = Mat(0.80, 0.80, 0.60, 0.15); gill = Mat(0.62, 0.64, 0.36, 0.1); pale = capm.mix(Mat(0.62, 0.80, 0.42), 0.45)
    t.add(mushroom((-5.6, -2.6, 14.4), (-0.62, -0.18, 0.8), 5.8, 4.6, capm, stem, gill, 6, 3), mushroom((-5.4, 4.6, 12.4), (-0.75, 0.42, 0.6), 4.3, 3.6, pale, stem, gill, 4, 5))
    if fine(): t.add(mushroom((-6.0, 1.2, 9.4), (-0.95, 0.1, 0.35), 2.6, 2.8, pale, stem, gill, 3, 8), mushroom((-3.4, -7.2, 16.0), (-0.3, -0.55, 0.8), 2.4, 2.6, capm, stem, gill, 2, 9))
    h = clay('shambler head', head_solid(0.35, ears=(1, 0.8)), (-9, -8, -13), (9, 8, 9), (1250, 460, 90), skin_(5, spots=[*SOCKET(2.2), MOUTH, ((-1, 3.6, 5.6), (3.2, 2.4, 2.4), GUT.rgb, 0.7)]), 0.3)
    h.add(dead_eyes(), upper_teeth())
    h.add(cap_of_hair('shambler hair', cloth_of((0.20, 0.17, 0.14), 6, (0.08, 0.07, 0.06), gloss=0.3, soft=45), lambda c: 2.6 * step(-0.2, 0.9, c) - 3.4 * step(0.1, -0.8, c), seed=1.4))
    # arms: one sleeve torn short; the right forearm eaten to the bone
    arms = [(0, 0, 0, 2.7), (5, 0, 0.2, 2.5), (10.2, 0, 0.5, 2.0), (11.4, 0, 0.7, 1.95), (14.5, 0, 0, 2.2), (19, 0, 0, 1.55), (22.5, 0, 0, 1.3)]
    e1, e2 = rag_edge(9.6, 7, 2.6, 3.0), rag_edge(6.4, 6, 2.2, 5.0)
    a1 = limb('shambler arm', skin_(11), arms, cloth_of(SHIRT, 9, edge=e1), [(-0.5, 3.3), (4, 3.45), (12, 3.7)], e1)
    a2 = limb('shambler arm eaten', skin_(12, spots=[((15.8, 0, 1.4), (4.6, 3.2, 2.6), GUT.rgb, 1.0)]), arms, cloth_of(SHIRT, 10, edge=e2), [(-0.5, 3.3), (4, 3.5), (12, 3.8)], e2, cuts=[((15.8, 0.2, 1.7), (3.8, 2.6, 2.1))])
    if fine(): a2[0].add(bone((12.2, -0.55, 0.55), (19.6, -0.55, 0.45), 0.6, RIB.but(bias=0.5), 6, 1.3), bone((12.4, 0.75, 0.45), (19.4, 0.75, 0.35), 0.52, RIB.but(bias=0.5), 6, 1.3))
    # legs: one torn at the knee
    legs = [(0, 0, 0, 3.0), (7, 0, 0.3, 2.3), (8.2, 0, 0.6, 2.1), (11, 0, -0.2, 2.0), (15.5, 0, 0, 1.5)]
    f1, f2 = rag_edge(13.6, 8, 2.2, 7.0), rag_edge(11.4, 7, 2.6, 8.0); knee = lambda P: smax(f2(P), -(ell(P, (7.6, 0.2, 3.6), (2.5, 2.3, 2.2)) + 0.4 * lumps(P, 1.8, 4)) * 1.6, 0.1)
    l1 = limb('shambler leg', skin_(13), legs, cloth_of(JEANS, 14, edge=f1), [(-1.5, 3.7), (4, 3.6), (8, 3.1), (15, 3.5)], f1, (240, 100, 26), (520, 200, 40), long=15.0)
    l2 = limb('shambler leg torn', skin_(15), legs, cloth_of(JEANS, 16, edge=knee), [(-1.5, 3.7), (4, 3.6), (8, 3.1), (15, 3.6)], knee, (300, 110, 26), (560, 210, 40), long=15.0)
    hp = pelvis('shambler hips', [(12.6, -1.0, 0, 3.6, 5.6), (15.5, -1.0, 0, 5.0, 6.9), (18.5, -1.0, 0, 5.4, 7.0), (21.0, -0.8, 0, 5.0, 6.6)], cloth_of(JEANS, 17)); belt(hp, 18.85, 5.35, 6.95, -0.95)
    return dict(torso=t, head=h, jaw=jaw(skin_(7, spots=[FLOOR])), hips=hp, arm=a1, armEaten=a2, hand=hand(skin_(21, spots=[((8, 0, -1.5), (4.5, 5, 4), GD, 0.45)]), s=0.88), leg=l1, legTorn=l2,
                foot=foot(skin_(22)), boot=boot(cloth_of((0.30, 0.20, 0.14), 23, gloss=0.35), Mat(0.10, 0.09, 0.09, 0.2), Mat(0.66, 0.60, 0.48)))


def pelvis(name, prof, m, n=(420, 170, 30), pleat=6):
    return clay(name, lambda P: smin(C.loft(P, prof, 0.8), 9, 0.1) + 0.12 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * pleat), (-12, -14, prof[0][0] - 2), (12, 14, prof[-1][0] + 2), n, m, 0.34)


def belt(q, z, rx, ry, cx, leather=Mat(0.34, 0.21, 0.13, 0.35), metal=Mat(0.70, 0.66, 0.52, 0.8), end=True):
    """A belt round the hips with its buckle, its end hanging."""
    q.add(skin([oval(cx, 0, z + dz, rx + k, ry + k, sides(26, 10)) for dz, k in ((-0.85, 0.1), (-0.75, 0.6), (0.75, 0.6), (0.85, 0.1))], leather, False, False)); x = cx + rx + 0.55
    if fine(): q.add(hoop((x, 0.6, z), (1, 0, 0), 1.35, 0.34, on(metal, 0.8), 4, 4))
    if fine() and end: q.add(tube([(x - 0.4, 2.0, z - 0.4), (x - 0.1, 3.0, z - 2.2), (x - 0.5, 3.4, z - 3.9)], [0.7, 0.62, 0.45], on(leather, 0.7), 5, up=(1, 0, 0), flat=0.4))
    return q


def runner():
    """Starved and quick: a hood in rags with a tail streaming off it, its backbone and ribs standing out, bandaged shins, long claws."""
    GD = (0.27, 0.36, 0.12); skin_ = dead_man((0.60, 0.74, 0.28), GD, (0.84, 0.93, 0.50)); RAG = (0.25, 0.30, 0.30); WRAP = cloth_of((0.72, 0.68, 0.54), 3, (0.36, 0.33, 0.20), grime=0.7)
    body = [(-1.0, 0, 0, 3.8, 5.0), (3.5, 0.2, 0, 3.0, 4.1), (8.0, 0.6, 0, 4.4, 5.8), (12.0, 0.6, 0, 5.0, 6.8, 2.2), (15.0, -0.3, 0, 4.0, 6.4), (17.2, -0.4, 0, 2.8, 4.0), (19.4, 0.8, 0, 1.9, 2.1)]
    def bulk(P):
        S = both(P); d = smin(C.loft(P, body, 0.6), ell(S, (-0.2, 6.2, 14.2), (2.6, 2.3, 2.5)), 0.9); z = P[:, 2]; a = np.abs(np.arctan2(P[:, 1], P[:, 0]))
        rib = np.maximum(0, np.sin((z - 0.9 * a + 0.5) * tau / 2.35)) * step(4.2, 6.0, z) * step(14.2, 12.4, z) * step(0.12, 0.35, a) * step(2.95, 2.6, a)
        return smin(d - 0.45 * rib, chain(P, [(-3.0, 0, 1.0), (-3.9, 0, 8.0), (-4.6, 0, 13.0), (-2.6, 0, 18.0)], [0.9, 1.0, 1.1, 0.9], 0.4), 0.7)
    def mask(P):
        a = np.arctan2(P[:, 1], P[:, 0]); z = P[:, 2]; u = a / tau + 0.5; back = np.pi - np.abs(a)
        return smax(smax((8.6 + 5.2 * jag(u, 8, 4.0) - 1.8 * step(0.8, 2.0, np.abs(a)) - z) * 0.55, (0.62 - back) * 3.4 * step(18, 15, z) - 0.6 * step(15, 18, z), 0.2), z - 18.6, 0.2)
    def rag(P): a = np.arctan2(P[:, 1], P[:, 0]); return smax(bulk(P) - 0.8 - 0.2 * np.sin(a * 6 + P[:, 2] * 0.8) - 0.6 * step(12, 8, P[:, 2]), mask(P), 0.12)
    t = clay('runner meat', bulk, (-8, -10, -2), (8, 10, 21), (1300, 460, 90), skin_(2, more=lambda v, c: blend(c, GD, 0.55 * step(4.0, 6.0, v[:, 2]) * step(14, 12, v[:, 2]) * np.maximum(0, -np.sin((v[:, 2] - 0.9 * np.abs(np.arctan2(v[:, 1], v[:, 0])) + 0.5) * tau / 2.35)) * step(0.12, 0.35, np.abs(np.arctan2(v[:, 1], v[:, 0]))))), 0.3)
    t.add(clay('runner rag', rag, (-9, -11, 3), (9, 11, 21), (820, 320, 70), cloth_of(RAG, 4, edge=mask), 0.3 if fine() else 0.9))
    for q in range(lod(6, 4, 4)): u = q / (lod(6, 4, 4) - 1); z = 2.4 + 13.6 * u; x = np.interp(z, [1, 8, 13, 18], [-3.6, -4.5, -5.3, -3.2]); k = 0.75 + 0.45 * math.sin(pi * (0.15 + 0.8 * u)); t.add(claw([(x + 0.8, 0, z), (x - 1.6 * k, 0, z + 0.6), (x - 3.6 * k, 0, z + 2.0 * k)], 1.05 * k, RIB.but(bias=0.5), n=6, steps=5))
    # head: a hood ripped off a coat
    h = clay('runner head', head_solid(0.9, ears=(0, 0), nose=0.4, neck=(2.2, 2.0)), (-9, -8, -13), (9, 8, 9), (980, 380, 80), skin_(5, spots=[*SOCKET(2.2), MOUTH]), 0.3); h.add(dead_eyes(), upper_teeth(8, 5, 1.25))
    def cowl(P):
        a = np.arctan2(P[:, 2] - 1, np.abs(P[:, 1])); out = smin(smin(ell(P, (-1.2, 0, 1.6), (7.3, 6.7, 7.1)), chain(P, [(-4.0, 0, 3.6), (-7.6, 0, 4.8), (-10.6, 0, 3.6)], [4.6, 2.7, 1.1], 1.0), 1.5), C.loft(P, [(-9.6, -1.2, 0, 7.4, 8.2), (-5.0, -0.8, 0, 5.8, 6.6), (-2, -0.6, 0, 6.0, 6.4)], 0.4), 1.2) - 0.16 * np.sin(P[:, 0] * 1.4 + 2 * a)
        d = smax(out, -np.minimum(ell(P, (-0.8, 0, 1.0), (6.5, 5.9, 6.3)), C.loft(P, [(-11, -1.2, 0, 6.8, 7.6), (-5.0, -0.8, 0, 5.1, 5.9), (-1, -0.6, 0, 5.4, 5.8)], 0.4)), 0.15)
        d = smax(d, (P[:, 0] - (3.6 + 1.2 * step(2, 7, P[:, 2]) - 1.5 * jag(a / pi + 0.5, 6, 3.0))) * 0.8, 0.15); return smax(d, (-9.0 + 3.2 * jag(np.arctan2(P[:, 1], P[:, 0]) / tau + 0.5, 9, 6.0) - P[:, 2]) * 0.6, 0.12)
    h.add(clay('runner hood', cowl, (-13, -10, -11), (8, 10, 10), (1150, 420, 90), cloth_of(RAG, 6, edge=lambda P: P[:, 0] - (3.4 - 0.8 * jag(np.arctan2(P[:, 2] - 1, np.abs(P[:, 1])) / pi + 0.5, 6, 3.0))), 0.32))
    tail = Part()  # two strips off its peak
    for y, l, w, sd in ((-0.9, 16.0, 2.3, 1), (1.3, 11.5, 1.9, 2)):
        k = R(9, 4); G = [[(l * u, y + (1 - 0.65 * u) * w * v + 0.8 * math.sin(3 * u + sd), 0.35 * math.sin(5 * u + sd) + 0.25 * abs(v)) for v in (-1, 0, 1)] for u in np.linspace(0, 1, k)]; G[-1] = [np.array(G[-1][1]) + (0.8, 0.1 * v, 0) for v in (-1, 0, 1)]; tail.add(surf(G, Mat(*RAG, 0.08, soft=60), 0.3, Mat(*RAG, 0.08).mix(Mat(0, 0, 0), 0.3), False, (l / 2, 0, -30), walls='s'))
    # limbs
    arms = [(0, 0, 0, 2.0), (4, 0, 0.2, 1.75), (9.6, 0, 0.4, 1.3), (10.8, 0, 0.7, 1.45), (13.5, 0, 0, 1.65), (18, 0, 0, 1.1), (21.5, 0, 0, 1.0)]; e1 = rag_edge(4.6, 6, 2.4, 3.0)
    a1 = limb('runner arm', skin_(11), arms, cloth_of(RAG, 9, edge=e1), [(-0.5, 2.6), (4, 2.7), (8, 2.9)], e1, (420, 170, 36), (240, 100, 26), long=21.0); a1[0].add(wrap('runner wrap', 13.0, 20.2, [1.75, 1.25], WRAP, 5))
    legs = [(0, 0, 0, 2.4), (4.5, 0, 0.5, 2.2), (7.6, 0, 0.5, 1.6), (8.8, 0, 0.6, 1.6), (11.5, 0, -0.7, 1.55), (16.5, 0, 0, 1.05)]; f1 = rag_edge(8.6, 7, 2.6, 7.0)
    l1 = limb('runner leg', skin_(13), legs, cloth_of((0.25, 0.20, 0.28), 14, edge=f1), [(-1.5, 3.0), (4, 3.05), (9, 3.2)], f1, (340, 140, 30), (300, 120, 30), long=16.0); l1[0].add(wrap('runner shin', 11.2, 15.6, [1.5, 1.15], WRAP, 4, (170, 70, 0)))
    hp = pelvis('runner hips', [(14.4, -1.0, 0, 3.2, 4.6), (17.0, -1.0, 0, 4.2, 5.4), (20.0, -0.9, 0, 4.2, 5.2), (21.6, -0.8, 0, 3.7, 4.7)], cloth_of((0.25, 0.20, 0.28), 17), (320, 130, 40))
    if fine(): hp.add(hoop((-0.9, 0, 19.9), (0, 0, 1), 4.45, 0.5, on(Mat(0.66, 0.56, 0.36, 0.1), 0.6), 18, 5, ry=5.55), tube([(3.4, 0.6, 19.8), (3.9, 1.1, 17.6), (3.6, 1.8, 15.4)], [0.5, 0.42, 0.3], on(Mat(0.66, 0.56, 0.36, 0.1), 0.8), 5, up=(1, 0, 0)))
    return dict(torso=t, head=h, jaw=jaw(skin_(7, spots=[FLOOR]), 8), hips=hp, tail=(tail, None, lambda x, y, z: ss(0, 11, x)), arm=a1, hand=hand(skin_(21, spots=[((8, 0, -1.5), (4.5, 5, 4), GD, 0.45)]), s=0.84, thin_=0.82, long=1.18, grip=0.5), leg=l1, foot=foot(skin_(22), s=0.86))


def spitter():
    """Hunched over a throat sac of lit acid, its jaw split to the sides; webbed fins of bone, a vest its own spit has eaten through."""
    GD = (0.06, 0.25, 0.24); skin_ = dead_man((0.22, 0.60, 0.45), GD, (0.52, 0.85, 0.65)); VEST, PANTS = (0.30, 0.33, 0.45), (0.19, 0.21, 0.31); ACID = (0.72, 1.0, 0.48)
    body = [(-1.0, 0, 0, 5.4, 7.0), (6.0, 0, 0, 5.8, 7.8), (12.5, -0.4, 0, 7.4, 10.0, 2.2), (16.5, -1.0, 0, 6.9, 10.0, 2.1), (19.5, -0.8, 0, 5.0, 7.0), (22.0, 0.6, 0, 3.3, 3.8)]
    def bulk(P): S = both(P); return smin(C.loft(P, body, 0.7), ell(S, (-0.4, 9.0, 15.4), (3.8, 3.1, 3.3)), 1.4)
    holes = [((-6.8, 5.2, 13.0), 2.7), ((-4.6, -7.6, 9.4), 2.9), ((3.6, 6.8, 6.0), 2.4), ((-7.0, -3.4, 16.4), 1.7), ((-1.5, 8.6, 9.0), 1.6), ((5.4, -4.6, 9.8), 2.2)]
    def eaten(P): return np.minimum.reduce([sph(P, c, r) for c, r in holes]) + 0.35 * lumps(P, 2.0, 3)
    def mask(P):
        a = np.arctan2(P[:, 1], P[:, 0]); z = P[:, 2]; return smax(smax((-1.6 + 3.0 * jag(a / tau + 0.5, 9, 5.0) - z) * 0.6, -eaten(P), 0.15), smax(z - (13.5 + 6.5 * step(0.1, 1.1, np.abs(a))), np.minimum((1.1 + 0.6 * jag(z / 20, 5, 2.0) - np.abs(P[:, 1])) * 0.8, -P[:, 0]), 0.1), 0.15)
    def vest(P): a = np.arctan2(P[:, 1], P[:, 0]); return smax(bulk(P) - 0.9 - 0.28 * np.sin(P[:, 2] * 1.1 + 2 * np.sin(a * 2)) * step(12, 4, P[:, 2]) - 0.7 * step(4, -2, P[:, 2]), mask(P), 0.12)
    def acid_rim(v, c): return blend(c, ACID, 0.9 * (1 - step(0.1, 0.85, np.abs(eaten(v.astype(np.float32))))))
    base = cloth_of(VEST, 4); vm = Mat(*VEST, 0.1, tone=lambda v, c: acid_rim(v, base.tone(v, c)), soft=50)
    t = clay('spitter meat', bulk, (-10, -14, -2), (10, 14, 24), (900, 340, 80), skin_(2, more=lambda v, c: blend(c, ACID, 0.35 * (1 - step(-1.5, 0.6, eaten(v.astype(np.float32)))))), 0.34); t.add(clay('spitter vest', vest, (-11, -14, -4), (11, 14, 24), (1500, 520, 110), vm, 0.34))
    base_ = [A(-5.4, 0, 3.6), A(-7.0, 0, 8.4), A(-7.7, 0, 13.2), A(-7.0, 0, 17.6), A(-4.6, 0, 20.6)]; tip = [A(-10.6, 0, 5.0), A(-14.4, 0, 11.4), A(-15.6, 0, 18.2), A(-13.2, 0, 23.8), A(-7.6, 0, 25.6)]
    WEB = Mat(0.42, 0.86, 0.62, 0.45, tone=lambda v, c: blend(np.tile(c, (len(v), 1)), (0.10, 0.34, 0.30), step(3.0, 9.5, 12.0 + v[:, 0] * 0 - np.hypot(v[:, 0] + 14, v[:, 2] - 15)))); G = []
    for i in range(4):
        for u in ((0, 0.5) if fine() else (0,)): G.append([(base_[i] * (1 - u) + base_[i + 1] * u) * (1 - v) + (tip[i] * (1 - u) + tip[i + 1] * u) * v * (1 - 0.30 * (u > 0) * v) + (base_[i] * (1 - u) + base_[i + 1] * u) * 0.30 * (u > 0) * v * v + A(0, 0.5 * (1 if u else -1) * v, 0) for v in np.linspace(0, 1, R(5, 3))])
    G.append([base_[4] * (1 - v) + tip[4] * v for v in np.linspace(0, 1, R(5, 3))]); t.add(surf(G, WEB, 0.35, WEB, False, (0, -40, 12), walls='tbs'))
    for i in range(5): t.add(claw([base_[i] + unit(base_[i] - tip[i]) * 1.2, (base_[i] + tip[i]) / 2 + (0, 0, 0.5), tip[i] + unit(tip[i] - base_[i]) * 1.4], 1.05, TOOTH.mix(Mat(*ACID), 0.25, bias=0.5), n=6, steps=6))
    # head: broad and flat, its lower jaw in two halves
    def skull_(P): S = both(P); d = head_solid(0, 1.2, (0, 0), None, 0.1, 1.2, (6.6, 6.3, 4.7), (1.5, 1.3))(P); d = smin(d, chain(S, [(2.0, 4.6, -1.0), (0.2, 5.2, -2.6)], [1.6, 1.7], 0.5), 0.8); return smin(d, cap(P, (-2.0, 0, -1.6), (-4.4, 0, -7.4), 4.4, 4.2), 1.6)
    h = clay('spitter head', skull_, (-11, -9, -13), (9, 9, 9), (1100, 420, 90), skin_(5, spots=[*SOCKET(2.3), MOUTH, ((3.0, 0, -4.8), (4.5, 4.4, 2.2), MAW.rgb, 0.9)]), 0.32); h.add(dead_eyes(LAMP, (1.15, 1.15), 2.3), upper_teeth(9, 7, 1.3))
    if fine():
        for s in (-1, 1): h.add(claw([(-0.6, s * 4.6, 4.2), (-3.4, s * 6.6, 6.4), (-6.8, s * 7.4, 7.0)], 0.85, TOOTH.mix(Mat(*ACID), 0.25), n=6, steps=5), claw([(-3.4, s * 3.6, 4.8), (-6.4, s * 5.0, 6.8), (-9.2, s * 5.6, 7.0)], 0.65, TOOTH.mix(Mat(*ACID), 0.25), n=5, steps=4))
    jw = clay('spitter jaw', lambda P: smin(chain(P, [(0.2, 4.5, -2.6), (3.6, 5.7, -4.2), (7.2, 4.6, -4.6), (10.2, 2.0, -4.0)], [1.5, 1.45, 1.15, 0.5], 0.7), ell(P, (3.0, 4.2, -4.6), (3.2, 1.6, 1.3)), 0.6), (-3, 0, -8), (13, 9, 1), (300, 120, 30), skin_(7, spots=[((4.5, 3.0, -4.0), (4.0, 1.6, 1.6), MAW.rgb, 0.9)]), 0.28)
    if fine(): jw.add(*[peg(p, A(*p) + d, 0.55, TOOTH) for p, d in (((3.2, 5.0, -3.2), (0.3, -0.7, 1.9)), ((5.2, 4.9, -3.6), (0.5, -0.9, 2.1)), ((7.0, 4.2, -3.8), (0.6, -1.1, 1.9)), ((8.6, 3.2, -3.8), (0.7, -1.0, 1.5)))], claw([(9.6, 2.5, -4.0), (11.2, 1.1, -3.6), (11.8, -0.6, -2.8)], 0.7, TOOTH.but(bias=0.5), n=6, steps=5))
    # the sac, round its own middle
    sac = Part().add(ball((0, 0, 0), (4.7, 5.0, 4.4), lit(0.80, 1.0, 0.42), lod(18, 12, 8), lod(12, 8, 5)))
    if fine():
        g = np.random.RandomState(4)
        for i in range(lod(11, 6, 0)): d = unit(g.randn(3) + (0.9, 0, 0)); r = 0.5 + 0.7 * g.rand(); sac.add(ball(d * (4.9, 5.2, 4.6), (r, r, r), lit(0.97, 1.0, 0.80, bias=0.5), 8, 5))
        for i in range(lod(6, 4, 0)): a = 1.0 + (tau - 2.0) * i / (lod(6, 4, 1) - 1); sac.add(tube(smooth_path([(6.1 * math.sin(u) * math.cos(a + 0.35 * math.sin(4 * u + i)) - 0.2, 6.6 * math.sin(u) * math.sin(a + 0.35 * math.sin(4 * u + i)), 5.7 * math.cos(u)) for u in (0.25, 0.7, 1.15, 1.6, 2.0)], R(10, 6)), np.linspace(0.5, 0.16, R(10, 6)), Mat(0.12, 0.42, 0.32, 0.5, bias=1.2), 5, up=(0.3, 0.5, 0.8)))
    sac.add(ball((0, 0, 0), (6.3, 6.9, 5.9), Mat(0.62, 0.95, 0.46, 0.9, alpha=0.42, bias=1.0), lod(24, 16, 9), lod(15, 10, 6)))
    glob = Part().add(ball((0, 0, -0.35), (4.0, 3.6, 3.6), lit(*[c * 0.72 for c in ACID], ink=True), 14, 9), ball((0.15, 0, 0.55), (3.5, 3.15, 3.15), lit(*ACID, bias=0.6), 14, 9), ball((0.9, 0.5, 2.3), (1.5, 1.4, 1.5), lit(0.96, 1, 0.8, bias=1.2), 9, 6), ball((1.6, -1.7, 2.4), 0.6, lit(0.96, 1, 0.8, bias=1.4), 7, 5), ball((0, 0, 0), (5.6, 5.2, 5.2), lit(*ACID, alpha=0.25, bias=0.4), 12, 8))
    if fine(): glob.add(*[ball(c, r, lit(*ACID), 7, 5) for c, r in (((-4.6, 1.2, 0.6), 1.2), ((-6.4, -0.8, -0.4), 0.8), ((-3.6, -2.6, -1.0), 0.9), ((2.6, 3.2, 1.4), 0.7))])
    drip = tube([(0, 0, 2.0), (0, 0, 0.9), (0, 0, 0), (0, 0, -0.8), (0, 0, -1.3)], [0.10, 0.42, 0.85, 0.75, 0.2], lit(*ACID), 8, up=(1, 0, 0))
    arms = [(0, 0, 0, 3.0), (5, 0, 0.2, 2.6), (10.6, 0, 0.6, 2.05), (12.0, 0, 0.8, 2.1), (15.5, 0, 0, 2.5), (20, 0, 0, 1.65), (23.5, 0, 0, 1.4)]; e1 = rag_edge(5.2, 7, 2.6, 3.0)
    a1 = limb('spitter arm', skin_(11), arms, cloth_of(VEST, 9, edge=e1), [(-0.5, 3.6), (4, 3.75), (9, 4.0)], e1, (460, 180, 40), (270, 110, 30), long=23.0)
    if fine(): a1[0].add(*[claw([(x, 0.2, 1.4), (x - 0.6, 0.2, 3.3 * k), (x - 2.4, 0.2, 4.6 * k)], 0.75 * k, TOOTH.mix(Mat(*ACID), 0.25), n=5, steps=4) for x, k in ((12.2, 1.0), (14.8, 0.85))])
    legs = [(0, 0, 0, 3.1), (6.4, 0, 0.4, 2.4), (7.8, 0, 0.6, 2.1), (10.5, 0, -0.2, 2.0), (14.5, 0, 0, 1.5)]; f1 = rag_edge(10.6, 8, 2.8, 7.0)
    l1 = limb('spitter leg', skin_(13), legs, cloth_of(PANTS, 14, edge=f1), [(-1.5, 3.8), (4, 3.8), (8, 3.3), (13, 3.7)], f1, (300, 120, 28), (480, 180, 38), long=14.0)
    hp = pelvis('spitter hips', [(11.6, -2.0, 0, 3.8, 6.0), (14.5, -2.0, 0, 5.2, 7.2), (17.5, -2.0, 0, 5.6, 7.4), (20.0, -1.8, 0, 5.2, 7.0)], cloth_of(PANTS, 17)); belt(hp, 17.8, 5.5, 7.35, -1.95, Mat(0.16, 0.13, 0.14, 0.35))
    return dict(torso=t, head=h, jaw=jw, hips=hp, sac=sac, glob=glob, drip=drip, arm=a1, hand=hand(skin_(21, spots=[((8, 0, -1.5), (4.5, 5, 4), GD, 0.45)]), s=0.98), leg=l1, foot=foot(skin_(22), s=1.05))


def leaf(at, d, up, r, m):
    """A leaf folded along its middle."""
    q = Part([(0, 0, 0), (0.28, 0.34, 0.12), (0.66, 0.28, 0.10), (1.08, 0, -0.06), (0.66, -0.28, 0.10), (0.28, -0.34, 0.12), (0.45, 0, 0.0)], [(0, 6, 1), (1, 6, 2), (2, 6, 3), (3, 6, 4), (4, 6, 5), (5, 6, 0)], m); q.v = q.v * r; return orient(q, lambda c: (0, 0, 1)).aim(at, d, up)


def root(m, seed, long=24.0, r=2.3, n=9, bud=LAMP, thorns=5):
    """A root along x, thick to thin, crooked, with thorns, a side shoot and a lit bud."""
    k = R(14, 6); u = np.linspace(0, 1, k); P = np.stack([long * u, 1.5 * np.sin(5.2 * u + seed) * u ** 0.6, 0.7 * np.sin(7.5 * u + 2 * seed) * u], 1); q = tube(P, r * (1 - u) ** 0.75 * (1 + 0.10 * np.sin(17 * u + seed)) + 0.12, m, n, up=(0, 0, 1)); at = lambda v: A(*[np.interp(v, u, P[:, j]) for j in range(3)])
    if fine():
        for i in range(lod(thorns, 3, 0)): v = 0.12 + 0.72 * i / thorns; a = i * 2.4 + seed; o = A(0.1, math.cos(a), abs(math.sin(a)) + 0.25); w = r * (1 - v) ** 0.75; q.add(claw([at(v) + o * w * 0.6, at(v) + o * (w + 0.8), at(v) + o * (w + 1.3) + (0.9, 0, 0)], 0.5, TOOTH.mix(m, 0.45), n=5, steps=4))
        for v, s, l in ((0.34, 1, 7.0), (0.58, -1, 5.5)): b = at(v); q.add(tube(smooth_path([b, b + (l * 0.45, s * l * 0.4, 0.5), b + (l, s * l * 0.55, -0.2)], 5), [0.8, 0.62, 0.45, 0.3, 0.12], m, 6), ball(b + (l, s * l * 0.55, 0.1), (0.75, 0.7, 0.7), on(bud, 0.5), 8, 5))
    return q


def crawler():
    """Half a body hauling itself along: its shirt ripped off a back laid open to the spine, thorned roots growing where its legs were."""
    GD = (0.05, 0.19, 0.12); skin_ = dead_man((0.20, 0.48, 0.25), GD, (0.44, 0.70, 0.40)); SHIRT = (0.36, 0.27, 0.22)
    body = [(-2.2, 0, 0, 3.4, 5.0), (2.5, 0, 0, 4.9, 6.9), (8.0, 0, 0, 5.4, 7.6), (13.0, 0.2, 0, 6.3, 9.6, 2.2), (16.5, -0.2, 0, 5.6, 9.2, 2.2), (19.4, -0.2, 0, 3.9, 6.2), (22.2, 0.8, 0, 2.8, 3.1)]
    def bulk(P): S = both(P); return smin(C.loft(P, body, 0.6), ell(S, (-0.2, 8.6, 15.2), (3.8, 3.2, 3.5)), 1.3)
    def open_(P): return ell(P, (-7.4, 0.4, 9.6), (5.4, 4.7, 8.6)) + 0.9 * lumps(P, 3.0, 4)
    def meat(P): return smax(bulk(P), -(ell(P, (-7.8, 0.4, 9.6), (4.4, 4.0, 7.8)) + 0.3 * lumps(P, 2.4, 6)), 0.5)
    def mask(P):
        a = np.arctan2(P[:, 1], P[:, 0]); z = P[:, 2]; return smax(smax((-1.0 + 3.6 * jag(a / tau + 0.5, 9, 6.0) - z) * 0.6, z - (14.0 + 6.0 * step(0.1, 1.1, np.abs(a))), 0.2), -open_(P) * 0.9, 0.15)
    def shirt(P): a = np.arctan2(P[:, 1], P[:, 0]); return smax(bulk(P) - 0.95 - 0.3 * np.sin(P[:, 2] * 1.2 + 2 * np.sin(a * 2 + 1)) * step(13, 5, P[:, 2]) - 0.6 * step(4, -1, P[:, 2]), mask(P), 0.12)
    t = clay('crawler meat', meat, (-9, -14, -4), (9, 14, 24), (900, 340, 80), skin_(2, spots=[((-7.4, 0.4, 9.6), (6.0, 5.6, 9.6), GUT.rgb, 1.0), ((0, 0, -3.0), (6, 8, 3.4), GUT.rgb, 0.9)]), 0.34)
    t.add(clay('crawler shirt', shirt, (-10, -14, -4), (10, 14, 24), (1350, 480, 100), cloth_of(SHIRT, 4, edge=mask, stains=[((-7.4, 0.4, 9.6), (7.0, 7.0, 11.0), (0.17, 0.05, 0.08), 0.8)]), 0.34))
    k = lod(9, 6, 4)
    for i in range(k):  # the spine
        u = i / (k - 1); z = 0.4 + 18.6 * u; x = np.interp(z, [0, 6, 13, 19], [-4.0, -4.9, -5.3, -3.6]); w = 1.0 + 0.25 * math.sin(pi * u)
        t.add(ball((x, 0.1, z), (1.25 * w, 1.45 * w, 0.95 * w), RIB.but(bias=0.5), 8, 5) if fine() else Part(), claw([(x - 0.4, 0.1, z), (x - 2.4 * w, 0.1, z + 0.5), (x - 4.0 * w, 0.1, z + 1.7)], 0.95 * w, RIB.but(bias=0.6), n=6, steps=5))
    if fine():
        for i, z in enumerate((4.6, 7.4, 10.2, 13.0)):
            for y in (-1, 1): n = R(7, 4); t.add(tube(smooth_path([(-4.9, y * 0.8, z), (-6.1, y * 2.9, z + 0.5), (-5.2, y * 5.3, z - 0.1), (-3.0, y * 7.2, z - 1.0)], n), np.linspace(0.78, 0.55, n), RIB.but(bias=0.6), 6))
    MOSS = Mat(0.36, 0.60, 0.20, 0.1, soft=60); T = t.tree()
    vine = [spot(T, a, z, 0.45) for a, z in ((0.9, 5.0), (1.25, 8.0), (1.55, 11.0), (1.75, 14.0), (2.05, 16.6), (2.7, 18.0), (3.5, 18.2))]
    if fine():
        t.add(tube(smooth_path([p for p, _ in vine], R(16, 8)), 0.42, Mat(0.24, 0.36, 0.15, 0.1), 5)); g = np.random.RandomState(3)
        for i, (p, o) in enumerate(vine):
            for y in ((-1, 1) if best() else (1,)): t.add(leaf(p + o * 0.3, unit(np.cross(o, (0.2, 0.1, 1)) * y + A(0, 0, 0.5) + 0.4 * g.randn(3)), o, 2.4 + 0.8 * g.rand(), on(MOSS.mix(Mat(0.62, 0.85, 0.35), 0.5 * g.rand()), 0.8)))
    h = clay('crawler head', head_solid(0.6, ears=(1, 0), nose=0.7), (-9, -8, -13), (9, 8, 9), (1150, 440, 90), skin_(5, spots=[*SOCKET(2.2), MOUTH]), 0.3); h.add(dead_eyes(LAMP, (1.05, 1.3)), upper_teeth(8, 3, 1.1))
    lk = [([(-2.0, s * 4.6, 3.0), (-1.6, s * 6.0, -1.6), (-1.0, s * 6.2, -6.4 - s)], (1.5, 1.3, 0.35)) for s in (-1, 1)] + [([(-5.0, y, 3.0), (-7.6, y * 1.3, -1.0), (-8.6, y * 1.6, -5.6)], (2.0, 1.5, 0.35)) for y in (-2.4, 1.0, 3.2)] + [([(3.0, 1.2, 6.4), (5.6, 2.6, 4.0), (6.0, 3.4, 0.4)], (1.2, 0.9, 0.25))]
    h.add(cap_of_hair('crawler hair', cloth_of((0.13, 0.17, 0.10), 6, (0.20, 0.30, 0.10), gloss=0.25, soft=45), lambda c: 3.0 * step(-0.2, 0.9, c) - 4.0 * step(0.1, -0.8, c), seed=2.6, locks=lk, n=(900, 330, 60)))
    arms = [(0, 0, 0, 3.0), (5, 0, 0.3, 2.9), (11.4, 0, 0.6, 2.2), (13.0, 0, 0.9, 2.25), (17, 0, 0, 2.6), (22, 0, 0, 1.8), (25.5, 0, 0, 1.55)]; e1 = rag_edge(6.6, 7, 2.8, 3.0)
    a1 = limb('crawler arm', skin_(11), arms, cloth_of(SHIRT, 9, edge=e1), [(-0.5, 3.6), (4, 3.85), (10, 4.1)], e1, (520, 200, 40), (300, 120, 30), long=25.0)
    bark = lambda sd: Mat(0.22, 0.31, 0.15, 0.12, tone=lambda v, c: blend(blend(np.tile(c, (len(v), 1)), (0.40, 0.58, 0.24), step(9, 24, v[:, 0])), (0.10, 0.15, 0.08), 0.5 * step(0.0, 1.0, lumps(v, 2.6, sd))), soft=70)
    return dict(torso=t, head=h, jaw=jaw(skin_(7, spots=[FLOOR])), arm=a1, hand=hand(skin_(21, spots=[((8, 0, -1.5), (4.5, 5, 4), GD, 0.45)]), s=1.08, nails=1.25), root=(root(bark(3), 0.6), None, lambda x, y, z: ss(2, 20, x)), rootThin=(root(bark(4), 2.1, r=1.8, thorns=4), None, lambda x, y, z: ss(2, 20, x)))


def bloater():
    """A belly blown up tight round a scar that barely holds, boils lit from inside, the shirt burst off it, small limbs, a head sunk in its chins."""
    GD = (0.30, 0.36, 0.09); skin_ = dead_man((0.56, 0.66, 0.20), GD, (0.80, 0.86, 0.42)); SHIRT, PANTS = (0.40, 0.34, 0.43), (0.22, 0.20, 0.29); BOIL = (0.90, 1.0, 0.34)
    def whale(P): d = smin(ell(P, (0, 0, 0), (16.0, 17.4, 15.0)), ell(P, (2.6, 0, -3.6), (14.6, 15.6, 11.6)), 3.0); d = smin(d, ell(P, (3.4, 0, 11.4), (9.0, 11.0, 5.6)), 3.0); S = both(P); return smin(d, ell(S, (1.0, 12.4, 8.6), (5.0, 5.0, 5.0)), 2.6)
    g = np.random.RandomState(8); spots_ = []  # (angle, height, size): in front and round its sides, where the shirt has burst
    for a, z, r in ((0.62, 5.4, 2.7), (-0.42, 1.6, 2.2), (0.95, -2.6, 3.1), (-0.95, 6.2, 1.9), (-1.15, -3.2, 2.9), (0.30, -8.2, 2.0), (-0.62, -8.8, 2.4), (1.45, 3.0, 1.8), (-1.65, 2.2, 2.2), (1.35, -7.6, 1.9), (-0.10, 8.6, 1.5), (2.9, -8.6, 2.6), (2.3, -5.2, 1.9), (-2.45, -6.2, 2.2)): spots_.append((a, z, r))
    f0 = lambda P: whale(P); at = []
    for a, z, r in spots_: d = A(math.cos(a), math.sin(a), 0); p = C.cast(whale, np.array([A(0, 0, z) + d * 34], np.float32), -d, k=0.8)[0]; nrm = unit(C.grad(whale, p[None].astype(np.float32), 0.3)[0]); at.append((p.astype(float), nrm, r))
    def bulk(P):
        d = whale(P)
        for p, o, r in at: d = smin(d, ell(P, p - o * 0.2 * r, (1.35 * r,) * 3), 1.3 * r * 0.6)
        for p, o, r in at: d = smax(d, -sph(P, p + o * 1.05 * r, 0.92 * r), 0.35)
        a = np.arctan2(P[:, 1], P[:, 0] + 1e-6); seam = np.exp(-((a - 0.10 * np.sin(P[:, 2] * 0.35)) / 0.045) ** 2) * step(-13, -9, P[:, 2]) * step(9.0, 6.0, P[:, 2]) * (P[:, 0] > 0); return d + 0.75 * seam - 0.5 * np.exp(-((np.abs(a - 0.10 * np.sin(P[:, 2] * 0.35)) - 0.11) / 0.06) ** 2) * step(-13, -9, P[:, 2]) * step(9.0, 6.0, P[:, 2]) * (P[:, 0] > 0)
    def sores(v, c):
        for p, o, r in at: k = np.linalg.norm(v - p, axis=1) / r; c = blend(c, (0.52, 0.24, 0.16), 0.75 * (1 - step(1.0, 1.9, k))); c = blend(c, BOIL, 0.8 * (1 - step(0.75, 1.15, k)))
        a = np.arctan2(v[:, 1], v[:, 0]); return blend(c, (0.42, 0.16, 0.16), 0.85 * np.exp(-((a - 0.10 * np.sin(v[:, 2] * 0.35)) / 0.10) ** 2) * step(-13, -9, v[:, 2]) * step(9.0, 6.0, v[:, 2]) * (v[:, 0] > 0))
    def mask(P):
        a = np.abs(np.arctan2(P[:, 1], P[:, 0])); z = P[:, 2]; u = np.arctan2(P[:, 1], P[:, 0]) / tau + 0.5; low = 9.0 - 11.0 * step(0.9, 2.3, a) + 4.0 * jag(u, 11, 4.0) - z; return smax(low * 0.6, z - 13.6 - 3.0 * step(0.5, 1.6, a), 0.2)
    rips = [((-15.6, -4.6, 2.0), (4, 1.3, 4.6)), ((-14.6, 6.8, 6.4), (4, 3.0, 1.2)), ((-13.0, 9.0, -1.5), (4, 1.6, 3.6))]
    def torn(P): return smax(mask(P), -np.minimum.reduce([ell(P, c_, r_) for c_, r_ in rips]) - 0.25 * lumps(P, 2.0, 5), 0.15)
    def shirt(P): a = np.arctan2(P[:, 1], P[:, 0]); return smax(whale(P) - 1.0 - 0.42 * np.sin(a * 9 + 0.5 * P[:, 2]) * step(13, 3, P[:, 2]) - 0.35 * np.exp(-((np.pi - np.abs(a)) / 0.05) ** 2), torn(P), 0.15)
    b = clay('bloater belly', bulk, (-19, -21, -18), (20, 21, 20), (2700, 980, 170), Mat(*(0.56, 0.66, 0.20), 0.42, tone=(lambda base: lambda v, c: sores(v, base(v, c)))(skin_(2, lump=9.0).tone), soft=80), 0.5)
    b.add(clay('bloater shirt', shirt, (-19, -21, -8), (20, 21, 20), (1500, 520, 170), cloth_of(SHIRT, 4, edge=torn, grime=0.6), 0.42)); T = b.tree()
    if fine():
        sx = lambda z: 0.10 * math.sin(z * 0.35)
        for i, z in enumerate(np.linspace(-10.0, 6.6, lod(9, 6, 0))): p, o = spot(T, sx(z), z, 0.1); w = 1.75 + 0.35 * (i % 2); tz = 0.5 * (1 if i % 2 else -1); b.add(tube(smooth_path([p + (-0.9, -w, -tz), p + (0.35, -w * 0.5, -tz * 0.4), p + (0.35, w * 0.5, tz * 0.4), p + (-0.9, w, tz)], R(6, 4)), 0.36, Mat(0.13, 0.09, 0.10, 0.3, bias=1.0), 5))
        VEIN = Mat(0.36, 0.44, 0.17, 0.35, bias=0.4)
        for w, *pts in ((0.40, (0.36, 1.6), (0.50, -1.4), (0.46, -4.4), (0.64, -6.8)), (0.27, (0.50, -1.4), (0.62, -0.4), (0.80, 0.4)), (0.26, (0.46, -4.4), (0.30, -5.4), (0.20, -6.0)), (0.40, (-0.14, -1.0), (-0.40, -2.9), (-0.68, -3.0), (-0.80, -0.6), (-0.74, 2.6)), (0.27, (-0.40, -2.9), (-0.42, -5.0), (-0.30, -6.6)), (0.34, (1.75, -0.6), (1.86, -4.0), (1.78, -8.0), (1.9, -11.0)), (0.32, (-1.75, -2.0), (-1.90, -6.0), (-1.72, -10.0))) if best() else ():
            k = 5 * len(pts); b.add(tube(smooth_path([spot(T, a, z, 0.06)[0] for a, z in pts], k), w * (1 - 0.72 * np.linspace(0, 1, k)), VEIN, 5))
        for z in (11.4,): b.add(cloth(T, [[(a, z + dz) for a in np.linspace(-0.75, 0.75, R(9, 5))] for dz in (1.5, 0, -1.5)], 1.2, 0.5, cloth_of(SHIRT, 5).but(bias=0.5)), stud(*spot(T, -0.34, z - 0.2, 1.15), 1.0, Mat(0.86, 0.82, 0.66, 0.5), 2.0))  # (the one button that still holds)
    boils = Part()
    for i, (p, o, r) in enumerate(at if fine() else at[:8]): c = p + o * 0.30 * r; boils.add(ball(c, r * 0.94, lit(*BOIL), lod(12, 9, 6), lod(8, 6, 4))); boils.add(ball(c + o * 0.55 * r + (0, 0, 0.25 * r), r * 0.34, lit(1, 1, 0.9, bias=1.0), 7, 5) if best() else Part())
    # a small fat head, chin on chin
    def fat(P):
        S = both(P); d = head_solid(-0.3, 1.0, (0.9, 0.9), None, 1.2, 1.0, (5.7, 5.2, 5.0))(P); d = smin(d, ell(S, (3.0, 3.5, -2.0), (2.6, 2.3, 2.2)), 0.7); d = smin(d, ell(P, (-0.4, 0, -6.4), (6.4, 6.9, 2.5)), 0.6); return smin(d, ell(P, (-0.8, 0, -9.4), (7.6, 8.4, 2.8)), 0.6)
    h = clay('bloater head', fat, (-10, -10, -14), (9, 10, 8), (1250, 460, 90), skin_(5, spots=[*SOCKET(2.2), MOUTH, ((-0.4, 0, -7.9), (8.5, 9.5, 0.9), GD, 0.7)]), 0.32); h.add(dead_eyes(LAMP, (1.0, 1.0)), upper_teeth(7, 6))
    if fine(): h.add(*[claw([(-1.0, y * 0.6, 6.2), (-0.6, y, 7.6), (0.6 + 0.3 * y, y * 2.0, 8.2 - 0.3 * abs(y)), (2.0, y * 2.7, 7.0)], 0.42, Mat(0.17, 0.14, 0.10, 0.3), n=5, steps=5) for y in (-1.6, -0.5, 0.7, 1.7)], ball((-4.8, 2.9, 3.0), 1.3, on(lit(*BOIL), 0.2), 9, 6))
    j = jaw(skin_(7, spots=[FLOOR]), 6, tongue=False, n=(420, 170, 80), f=lambda P: smin(jaw_solid(P), ell(both(P), (2.0, 2.6, -7.0), (3.6, 2.6, 1.7)), 0.8), name='bloater jaw')
    if fine(): j.add(sweep([(1.6, 0.6, -5.2), (4.6, 0.8, -4.9), (6.9, 1.0, -6.0), (7.4, 1.3, -8.6), (6.9, 1.6, -10.4)], [1.3, 1.6, 1.6, 1.4, 0.5], [0.5, 0.6, 0.6, 0.55, 0.3], Mat(0.62, 0.22, 0.30, 0.55, bias=1.0, soft=70), 8, up=(0.3, 0, 1), steps=R(9, 5)))
    arms = [(0, 0, 0, 4.0), (5, 0, 0.3, 3.7), (9.6, 0, 0.5, 2.7), (11.0, 0, 0.7, 2.7), (14.5, 0, 0, 3.1), (18.4, 0, 0, 2.2), (21.5, 0, 0, 1.9)]; e1 = rag_edge(6.2, 7, 2.8, 3.0)
    a1 = limb('bloater arm', skin_(11), arms, cloth_of(SHIRT, 9, edge=e1), [(-0.5, 4.7), (4, 4.75), (10, 4.7)], e1, (420, 170, 40), (300, 120, 30), long=21.0)
    if fine():
        for x, y, z, r in ((8.6, 2.2, 1.6, 1.0), (13.8, -2.0, 1.9, 1.25), (16.6, 1.6, 1.3, 0.85)): a1[0].add(ball((x, y, z), r * 1.25, skin_(3).mix(Mat(0.52, 0.24, 0.16), 0.5), 8, 5), ball((x, y * 1.12, z * 1.18), r, on(lit(*BOIL), 0.4), 8, 5))
    legs = [(0, 0, 0, 4.2), (4.6, 0, 0.3, 3.7), (6.0, 0, 0.4, 3.3), (10.5, 0, 0, 2.7)]; f1 = rag_edge(7.8, 8, 2.4, 7.0)
    l1 = limb('bloater leg', skin_(13), legs, cloth_of(PANTS, 14, edge=f1), [(-1.5, 5.0), (3, 5.0), (6, 4.5), (9, 4.8)], f1, (240, 100, 26), (380, 150, 34), long=10.0)
    hp = pelvis('bloater hips', [(7.6, -0.5, 0, 6.0, 9.0), (11.0, -0.5, 0, 9.6, 12.4), (14.5, -0.5, 0, 12.0, 14.0), (17.5, -0.5, 0, 12.4, 14.2)], cloth_of(PANTS, 17), (460, 180, 50))
    if fine(): hp.add(hoop((-0.4, 0, 15.6), (0.10, 0, 1), 12.6, 0.8, on(Mat(0.62, 0.52, 0.33, 0.1), 0.6), 30, 5, ry=14.4))
    return dict(belly=b, boils=boils, head=h, jaw=j, hips=hp, arm=a1, hand=hand(skin_(21), s=1.02, thin_=1.18, long=0.86, grip=0.2), leg=l1, foot=foot(skin_(22), s=1.3))


def flower(at, out, r, m, eye):
    q = Part()
    for i in range(5): a = tau * i / 5; q.add(ball((0.15, math.cos(a) * r * 0.62, math.sin(a) * r * 0.62), (r * 0.30, r * 0.46, r * 0.46), m, 7, 4))
    q.add(ball((0.35 * r, 0, 0), r * 0.30, on(eye, 0.4), 6, 4)); return q.aim(A(*at), out, (0, 0, 1) if abs(unit(out)[2]) < 0.9 else (1, 0, 0))


def sheet(prof, us, n, tear, seed, teeth, fold, m, inner, **kw):
    """A skirt's sheet (cult.drape), its underside darker."""
    g = K.drape(prof, us, n, tear, seed, teeth, fold, **kw); return surf(g, m, 0.45, None if far() else inner, True, middle(g), wall=m), g


def shrieker():
    """A wasted girl in the gown they buried her in: black hair to her waist, a dead wreath, black tears, a jaw that drops far too wide."""
    GD = (0.36, 0.42, 0.30); G = (0.62, 0.73, 0.50); skin_ = dead_man(G, GD, (0.84, 0.92, 0.72)); GOWN, HAIR = (0.69, 0.71, 0.60), (0.075, 0.085, 0.095); lace = Mat(0.86, 0.88, 0.76, 0.12)
    low = cloth_of(GOWN, 3, (0.28, 0.30, 0.20), low=(1.0, 13.0), grime=0.35); under = low.mix(Mat(0.30, 0.34, 0.26), 0.45); dim = Mat(0.30, 0.33, 0.25, 0.05); n = R(40, 12)
    q, g1 = sheet([(0, 21.0, 3.6, 4.4, 0.2), (0.4, 12.0, 5.8, 6.9, -0.4), (0.75, 4.4, 8.2, 9.2, -1.6), (1, -0.5, 9.4, 10.4, -3.0)], K.rows(10), n, 0.55, 2.2, 9, 0.09, under, dim, whole=(0.0, 0.3), at=0.3); g_, g2 = sheet([(0, 24.0, 4.3, 5.3, 0.2), (0.25, 20.0, 5.6, 6.8, 0.1), (0.6, 13.0, 7.9, 9.0, -0.6), (1, 6.4, 9.8, 10.8, -1.6)], K.rows(9), n, 0.42, 2.2, 9, 0.09, low, dim, whole=(0.1, 0.6), at=0.4); q.add(g_)
    if best(): q.add(hem(np.concatenate([g2, g2[:, :1]], 1), 0.42, on(lace, 0.5), out=0.1))
    trunk = [(19.0, 0, 0, 4.0, 5.2), (23.0, 0, 0, 3.9, 4.8), (28.0, 0.4, 0, 4.6, 6.2), (31.5, 0, 0, 4.0, 6.4), (34.0, -0.2, 0, 2.8, 4.4), (37.0, 0.6, 0, 1.75, 1.95)]
    def bulk(P): S = both(P); d = smin(C.loft(P, trunk, 0.5), ell(S, (0, 5.8, 31.4), (2.3, 2.1, 2.3)), 0.8); return smin(d, cap(S, (3.0, 0.8, 33.4), (1.2, 5.4, 33.2), 0.5, 0.6), 0.5)
    def mask(P): a = np.abs(np.arctan2(P[:, 1], P[:, 0])); return smax(P[:, 2] - (29.6 + 3.2 * step(0.35, 1.5, a)), 18.4 - P[:, 2], 0.1)
    c = clay('shrieker chest', bulk, (-7, -10, 17), (8, 10, 39), (620, 250, 60), skin_(2, more=lambda v, k: blend(k, GD, 0.6 * step(28, 30, v[:, 2]) * step(34, 32, v[:, 2]) * step(0.2, 1.0, np.sin(v[:, 2] * 3.2)) * (v[:, 0] > 1.5))), 0.3)
    c.add(clay('shrieker bodice', lambda P: smax(bulk(P) - 0.7 - 0.2 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 11) * step(28, 22, P[:, 2]), mask(P), 0.12), (-7, -10, 17), (8, 10, 39), (760, 280, 60), cloth_of(GOWN, 5, edge=mask), 0.3)); T = c.tree()
    if fine():
        a_ = np.linspace(0, tau, R(26, 12), endpoint=False); c.add(tube([spot(T, a, 29.4 + 3.2 * ss(0.35, 1.5, abs(math.atan2(math.sin(a), math.cos(a)))), 0.5)[0] + (0, 0, 0.35 * (-1) ** i) for i, a in enumerate(a_)], 0.62, on(lace, 0.6), 5, closed=True))  # a frill round the neck
        SASH = Mat(0.36, 0.17, 0.24, 0.3, soft=60); c.add(skin([oval(0.1, 0, 23.0 + z, 4.7 + k, 5.6 + k, sides(24, 10)) for z, k in ((-1.4, 0.1), (-1.2, 0.5), (1.2, 0.4), (1.4, 0.1))], on(SASH, 0.6), False, False))
        for y, l, w in ((-1, 5.0, 1.5), (1, 4.4, 1.4)): c.add(ball((5.5, y * 1.7, 23.2), (0.6, 1.7, 1.1), on(SASH, 1.0), 9, 5))
        c.add(ball((5.9, 0, 23.1), (0.7, 0.8, 0.9), on(SASH, 1.2), 8, 5)); q.add(*[surf([[(5.6 + 2.0 * v + 0.4 * math.sin(4 * v), y * (0.8 + 2.4 * v) + 0.75 * k, 22.6 - l * v) for k in (-1, 1)] for v in np.linspace(0, 1, R(7, 4))], SASH.but(bias=1.2), 0.2, SASH, False, (0, 0, 18), walls='bs') for y, l in ((-1, 12.5), (1, 9.0))])
    # head
    tears = [((5.6, s * 2.3, -1.9), (1.5, 0.95, 3.0), (0.06, 0.07, 0.06), 0.95) for s in (-1, 1)]
    def face(P): d = head_solid(0.9, 0.7, (0, 0), (1.9, 1.7), 0.6, 1.05, (5.6, 4.9, 5.3), (1.75, 1.6))(P); return smax(d, -ell(P, (4.6, 0, -5.4), (3.6, 2.8, 3.0)), 0.3)
    h = clay('shrieker head', face, (-9, -8, -13), (9, 8, 9), (1150, 430, 90), skin_(5, spots=[*[((5.2, s * 2.2, 0.7), (2.8, 3.0, 2.8), (0.05, 0.05, 0.05), 1.0) for s in (-1, 1)], *tears, MOUTH]), 0.3); h.add(dead_eyes(LAMP, (1.1, 1.1)), upper_teeth(8, 11, 1.1))
    if fine(): h.add(*[tube([(4.4, s * 2.9, -2.8), (4.4, s * 3.2, -4.8), (3.8, s * 3.1, -6.8)], [0.62, 0.34, 0.5], skin_(4), 5, up=(1, 0, 0)) for s in (-1, 1)])
    hm = cloth_of(HAIR, 6, (0.03, 0.035, 0.05), gloss=0.5, soft=45); part = [([(3.4, s * 1.2, 6.9), (4.4, s * 4.2, 4.2), (3.4, s * 5.6, -1.4), (3.0, s * 5.4, -7.0)], (0.9, 1.5, 1.5, 0.9)) for s in (-1, 1)]
    h.add(cap_of_hair('shrieker hair', hm, lambda c: 4.2 * step(0.3, 0.95, c) - 8.5 * step(0.55, -0.4, c), r=(6.5, 6.0, 5.9), at=(-1.1, 0, 2.1), seed=3.3, rag=1.4, teeth=11, grooves=15, locks=part, n=(1100, 380, 70)))
    ring = [A(-0.8 + 6.6 * math.cos(a), 6.2 * math.sin(a), 5.0 + 1.3 * -math.cos(a) + 0.35 * math.sin(5 * a)) for a in np.arange(R(26, 12)) * tau / R(26, 12)]; TW = Mat(0.34, 0.27, 0.17, 0.1); h.add(tube(ring, 0.55, on(TW, 0.3), 5, closed=True))
    if fine():
        for i in range(9): a = tau * (i + 0.5) / 9; p = A(-0.8 + 6.8 * math.cos(a), 6.4 * math.sin(a), 5.2 - 1.3 * math.cos(a)); o = unit((math.cos(a), math.sin(a), 0.7)); h.add(flower(p, o, 1.75, Mat(0.50, 0.20, 0.27, 0.15, soft=60).mix(Mat(0.60, 0.50, 0.34), 0.7 * rnd(i, 2.0)), Mat(0.72, 0.62, 0.30)) if i % 3 != 1 else claw([p, p + o * 1.2 + (0, 0, 0.6), p + o * 2.2 + (0, 0, 2.0)], 0.4, TW, n=5, steps=4))
    locks = Part()  # her hair down her back, tress by tress
    for i in range(lod(7, 7, 5)):
        k = lod(7, 7, 5); v = (i - (k - 1) / 2) / ((k - 1) / 2); a = pi - v * 1.45; m_ = R(11, 4); u = np.linspace(0, 1, m_); L = 25.0 - 5.0 * abs(v) + 2.5 * rnd(i, 7.0); y0 = 5.4 * math.sin(a); x0 = -1.2 + 5.6 * math.cos(a)
        P = [A(x0 * (1 + 0.42 * math.sin(pi * 0.5 * min(1, w * 2.2))) - 1.4 * w, y0 * (1 + 0.45 * w) + 0.8 * math.sin(6 * w + i * 2.0) * w, 3.2 - L * w) for w in u]; locks.add(sweep(P, 2.1 * np.interp(u, [0, 0.3, 0.75, 1], [0.8, 1.15, 0.8, 0.06]), 1.0 * np.interp(u, [0, 0.3, 0.75, 1], [0.7, 1, 0.8, 0.10]), hm, lod(8, 8, 4), up=(x0 + 1.2, y0, 0.01), shape=lambda w, q: 1 + 0.12 * math.cos(3 * q + 9 * w)))
    j = jaw(skin_(7, spots=[FLOOR]), 7, tongue=True, f=lambda P: smin(chain(both(P), [(0.6, 3.9, -2.6), (1.6, 3.6, -5.8), (4.0, 2.2, -7.6), (5.2, 0, -8.0)], [0.75, 1.0, 1.0, 1.15], 0.7), ell(P, (2.8, 0, -7.2), (3.0, 2.8, 1.0)), 0.8), name='shrieker jaw')
    throat = Part().add(ball((3.4, 0, -5.6), (2.2, 2.3, 3.2), lit(0.62, 0.95, 0.32, ink=False), 12, 8), ball((4.4, 0, -5.4), (1.6, 1.5, 2.2), lit(0.93, 1.0, 0.72, bias=1.0), 10, 7))
    arms = [(0, 0, 0, 1.95), (5, 0, 0.2, 1.6), (11.2, 0, 0.4, 1.2), (12.4, 0, 0.6, 1.25), (15.5, 0, 0, 1.4), (20.5, 0, 0, 0.95), (24.5, 0, 0, 0.9)]; e1 = rag_edge(14.2, 8, 3.6, 3.0)
    a1 = limb('shrieker arm', skin_(11), arms, cloth_of(GOWN, 9, edge=e1), [(-0.5, 2.7), (4, 2.75), (9, 3.4), (14.5, 5.2)], e1, (360, 140, 34), (420, 160, 34), long=24.0, wrinkle=0.5)
    return {'gown': (q, None, lambda x, y, z: (23.0 - z) / 23.0), 'chest': c, 'head': h, 'jaw': j, 'locks': (locks, None, lambda x, y, z: (2.0 - z) / 24.0), 'throat': throat, 'arm': a1, 'hand': hand(skin_(21, spots=[((8, 0, -1.5), (4.5, 5, 4), GD, 0.5)]), nail=Mat(0.09, 0.08, 0.09, 0.6), s=0.80, thin_=0.76, long=1.28, nails=2.0, grip=0.28)}


def cross(r, w, t, m, bias=2.0): return Part().add(box((0, 0, 0), (t, w, r), on(m, bias), w * 0.25), box((0, 0, 0), (t, r, w), on(m, bias), w * 0.25))


def mender():
    """A dead nurse still on her rounds: a white dress and apron, a lit cross on her chest and her cap, a stitched face, a satchel of vials."""
    GD = (0.05, 0.25, 0.18); skin_ = dead_man((0.17, 0.56, 0.36), GD, (0.48, 0.80, 0.58)); WHITE = (0.70, 0.77, 0.73); LIT = lit(0.40, 1.0, 0.60, ink=True); LEATHER = Mat(0.34, 0.22, 0.15, 0.35); HAIR = (0.33, 0.20, 0.13); BLUSH = (0.30, 0.42, 0.34)
    dress = cloth_of(WHITE, 3, (0.42, 0.50, 0.42), low=(8.0, 9.0), grime=0.30, stains=[((7.5, -3.0, 13.0), (3, 3.0, 3.6), (0.16, 0.42, 0.28), 0.75), ((-6.0, 5.0, 12.0), (4, 3.4, 3.4), (0.20, 0.44, 0.30), 0.6)]); dim = Mat(0.34, 0.42, 0.40, 0.05); hemc = Mat(0.30, 0.62, 0.46, 0.15); n = R(40, 12)
    g = K.drape([(0, 22.6, 5.3, 6.5, 0.1), (0.25, 18.6, 6.6, 7.9, 0.1), (0.7, 11.6, 8.3, 9.7, -0.2), (1, 6.8, 9.3, 10.6, -0.4)], K.rows(9), n, 0.20, 3.2, 10, 0.075, whole=(0.0, 0.5), at=0.5); q = K.skirted(g, dress, hemc, dim, 0.36); T0 = q.tree()
    ap = cloth(T0, [[(a * (1 + 0.10 * v), 22.4 - 12.6 * v + 1.2 * abs(a) ** 2) for a in np.linspace(-0.85, 0.85, R(11, 5))] for v in np.linspace(0, 1, R(9, 4))], 0.65, 0.5, cloth_of((0.80, 0.87, 0.83), 8, (0.50, 0.58, 0.50), grime=0.25, stains=[((8.5, 2.5, 12.6), (3, 2.6, 2.6), (0.16, 0.45, 0.30), 0.8)]).but(bias=0.8)); q.add(ap)
    if fine(): q.add(tube(np.array(ap.front[-1]), 0.34, on(hemc, 1.4), 5), *[box(tuple(spot(T0, a, 16.4, 1.1)[0]), (0.4, 1.5, 1.3), on(Mat(*WHITE, 0.1), 1.4), 0.2).move(0, 0, 0) for a in (0.42,)])
    trunk = [(18.6, 0, 0, 5.0, 6.2), (21.5, 0, 0, 5.0, 6.2), (25.0, 0.5, 0, 5.8, 7.4), (29.0, 0.8, 0, 6.2, 8.4, 2.2), (32.4, 0, 0, 5.0, 8.0, 2.1), (34.6, -0.3, 0, 3.4, 5.0), (37.4, 0.8, 0, 2.2, 2.5)]
    def bulk(P): S = both(P); d = smin(C.loft(P, trunk, 0.5), ell(S, (0, 7.8, 31.4), (3.0, 2.6, 2.9)), 1.0); return smin(d, ell(S, (3.6, 3.2, 28.2), (3.2, 3.2, 3.0)), 1.2)
    def mask(P): a = np.abs(np.arctan2(P[:, 1], P[:, 0])); return smax(P[:, 2] - (32.2 + 2.6 * step(0.15, 0.9, a)), 18.2 - P[:, 2], 0.1)
    c = clay('mender chest', bulk, (-8, -12, 17), (9, 12, 39), (420, 170, 50), skin_(2), 0.32); c.add(clay('mender bodice', lambda P: smax(bulk(P) - 0.75 - 0.16 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 9) * step(26, 21, P[:, 2]), mask(P), 0.12), (-8, -12, 17), (9, 12, 39), (860, 320, 70), cloth_of(WHITE, 5, (0.42, 0.50, 0.42), grime=0.25), 0.32)); T = c.tree()
    c.add(cloth(T, [[(a * (0.62 + 0.38 * v), 31.6 - 9.4 * v) for a in np.linspace(-0.62, 0.62, R(9, 5))] for v in np.linspace(0, 1, R(7, 4))], 0.5, 0.45, cloth_of((0.80, 0.87, 0.83), 9, (0.50, 0.58, 0.50), grime=0.2).but(bias=0.7)))
    at, o = spot(T, 0, 28.0, 0.7); c.add(cross(3.5, 1.15, 0.7, LIT).aim(at, o)); c.add(ball(at + o * 0.3, (0.6, 5.0, 5.0), lit(0.40, 1.0, 0.60, 0.20, bias=1.6), 14, 8) if fine() else Part())
    c.add(skin([oval(0, 0, 21.4 + z, 5.75 + k, 6.95 + k, sides(26, 10)) for z, k in ((-1.2, 0.1), (-1.1, 0.7), (1.1, 0.7), (1.2, 0.1))], LEATHER, False, False))
    if fine():
        c.add(hoop((6.5, 0, 21.4), (1, 0, 0), 1.5, 0.36, on(Mat(0.85, 0.88, 0.86, 0.9), 0.8), 4, 4))
        for s in (-1, 1): c.add(orient(Part([spot(T, s * 0.10, 32.0, 0.9)[0], spot(T, s * 0.62, 30.0, 0.95)[0], spot(T, s * 1.15, 33.4, 0.9)[0], spot(T, s * 0.75, 34.4, 0.8)[0]], [(0, 1, 2, 3)], on(Mat(0.84, 0.90, 0.87, 0.1), 1.2)), lambda p: (1, 0, 0.6)).solid(0.35, 1.0))
        c.add(*[ball(spot(T, 0.02, z, 1.1)[0], 0.48, on(hemc, 1.8), 6, 4) for z in (32.4,)])
        strap = [spot(T, a, z, 0.95)[0] for a, z in ((1.9, 34.2), (1.30, 33.2), (1.02, 30.4), (0.78, 26.6), (0.10, 23.2), (-0.8, 21.2))] + [A(1.0, -9.2, 19.6)]; c.add(tube(smooth_path(strap, R(18, 9)), 0.95, on(LEATHER, 1.6), 6, up=(1, 0, 0.2), flat=0.4)); back = [spot(T, a, z, 0.8)[0] for a, z in ((1.9, 34.2), (2.6, 31.0), (3.3, 26.4), (4.1, 22.6), (4.9, 21.0))] + [A(0.6, -9.2, 19.6)]; c.add(tube(smooth_path(back, R(16, 8)), 0.95, on(LEATHER, 1.2), 6, up=(1, 0, 0.2), flat=0.4))
    # the satchel at its right hip
    bag = Part().add(box((0, 0, 0), (4.8, 2.4, 4.0), LEATHER, 0.9, 2), box((0, -0.5, 1.7), (5.1, 2.4, 2.6), LEATHER.mix(Mat(0.55, 0.38, 0.24), 0.45, bias=0.4), 0.8, 2)); bag.add(cross(1.6, 0.55, 0.3, LIT).turn('z', -pi / 2).move(0, -3.05, 1.5))
    if fine():
        for x, k in ((-3.2, 1.0), (-1.1, 0.8)): bag.add(lathe([(-1.0, 0.85), (1.4, 0.85), (2.0, 0.5), (2.6, 0.5)], lit(0.45 + 0.4 * (1 - k), 1.0, 0.62, ink=True), 8).aim((x, 0.6, 4.2), (0.05, 0, 1), (1, 0, 0)), lathe([(2.4, 0.62), (3.3, 0.62)], Mat(0.62, 0.45, 0.28), 7).aim((x, 0.6, 4.2), (0.05, 0, 1), (1, 0, 0)))
        bag.add(lathe([(-1.9, 1.5), (-1.7, 1.75), (1.7, 1.75), (1.9, 1.5)], Mat(0.93, 0.93, 0.86, 0.1), 12).aim((2.4, 0.2, 5.0), (0.2, 1, 0.1)), lathe([(-2.0, 0.6), (2.0, 0.6)], Mat(0.55, 0.60, 0.55), 8).aim((2.4, 0.2, 5.0), (0.2, 1, 0.1)))
    c.add(bag.move(0.6, -11.6, 15.6))
    # head: her hair up under a cap, a cheek sewn shut
    h = clay('mender head', head_solid(0.2, 0.8, (0.8, 0.8), (2.2, 2.0), 0.7), (-9, -8, -13), (9, 8, 9), (1150, 430, 90), skin_(5, spots=[*SOCKET(2.2), MOUTH, ((4.6, -2.6, -2.6), (2.6, 2.0, 1.6), GUT.rgb, 0.55)]), 0.3); h.add(dead_eyes(LAMP, (1.15, 1.15)), upper_teeth(8, 14))
    if fine():
        TH = Mat(0.10, 0.09, 0.09, 0.3, bias=1.2); hT = h.tree(); cut_ = [A(5.0, -2.4, -2.2), A(4.2, -3.4, -1.9), A(3.0, -4.3, -1.3), A(1.4, -4.9, -0.6)]; line = [touch(hT, p * (2.4, 2.4, 1), p * (0.2, 0.2, 1))[0] for p in cut_]; h.add(tube(smooth_path(line, 8), 0.17, TH, 4)); h.add(*[tube([p + (0.05, 0, 0.75), p + (0.25, -0.22, 0), p + (0.05, 0, -0.75)], 0.17, TH, 4, up=(1, 0, 0)) for p in smooth_path(line, lod(5, 4, 0))])
    hm = cloth_of(HAIR, 6, (0.17, 0.10, 0.07), gloss=0.4, soft=45); h.add(cap_of_hair('mender hair', hm, lambda c: 3.4 * step(-0.1, 0.9, c) - 4.0 * step(0.1, -0.8, c), seed=0.7, rag=0.9, grooves=17, deep=0.32, locks=[([(-5.4, 0, 3.6), (-7.6, 0, 4.4), (-7.6, 0, 4.5)], (2.4, 3.0, 3.0)), ([(3.4, 3.4, 4.2), (4.2, 4.9, 0.6), (3.6, 5.0, -3.4)], (0.9, 0.7, 0.2)), ([(-5.4, -2.6, -1.0), (-6.4, -3.4, -4.6), (-6.0, -3.6, -7.4)], (1.1, 0.8, 0.2))], n=(820, 300, 60)))
    CAP = cloth_of((0.80, 0.87, 0.84), 7, (0.5, 0.58, 0.5), grime=0.15, soft=30); w = R(9, 5); tb = np.linspace(-1.25, 1.25, w); band = lambda z, r, f: [(-0.8 + (r + f) * math.cos(a), (r - 0.4) * math.sin(a) * 1.02, z + 0.9 * math.cos(a) - 0.3) for a in tb]
    cp = surf([band(10.6, 6.0, 1.0), band(9.6, 6.6, 0.9), band(5.6, 6.7, 0.25), band(5.0, 6.7, 0.2)], CAP.but(bias=0.5), 0.6, CAP, False, (-1.0, 0, 6), walls='tbs'); cp.add(surf([band(10.4, 5.6, 0.8), [(-2.4 + 3.0 * math.cos(a), 4.6 * math.sin(a), 9.4) for a in tb], [(-5.6, 3.4 * math.sin(a), 7.0) for a in tb]], CAP.but(bias=0.3), 0.5, CAP, False, (-1.0, 0, 4), walls='bs')); cp.add(cross(1.75, 0.62, 0.4, LIT).turn('y', -0.12).move(6.55, 0, 8.3))
    if fine(): cp.add(tube(np.array(band(5.7, 6.95, 0.35)), 0.3, on(hemc, 1.0), 5))
    h.add(cp)
    arms = [(0, 0, 0, 2.6), (5, 0, 0.2, 2.2), (10.6, 0, 0.5, 1.7), (11.9, 0, 0.7, 1.75), (15, 0, 0, 1.95), (19.6, 0, 0, 1.4), (23.5, 0, 0, 1.25)]; e1 = lambda P: P[:, 0] - 6.6; WR = cloth_of((0.90, 0.93, 0.86), 3, (0.50, 0.56, 0.46), grime=0.5)
    a1 = limb('mender arm', skin_(11), arms, cloth_of(WHITE, 9, (0.42, 0.50, 0.42), grime=0.25), [(-0.5, 3.6), (2.5, 4.3), (5.2, 3.9), (6.6, 3.1)], e1, (420, 160, 36), (300, 120, 30), long=23.0); a1[0].add(lathe([(5.9, 3.0), (6.0, 3.5), (7.4, 3.5), (7.5, 3.0)], on(hemc, 0.4), 14, False, False), wrap('mender wrap', 14.2, 19.0, [2.05, 1.5], WR, 4, (180, 80, 0)))
    legs = [(0, 0, 0, 2.7), (6.4, 0, 0.3, 2.2), (7.8, 0, 0.5, 1.95), (10.5, 0, -0.5, 2.05), (14.5, 0, 0, 1.35)]; f1 = rag_edge(12.6, 6, 3.0, 7.0); run = lambda P: smax(f1(P), -(ell(P, (8.4, 0.8, 2.6), (2.6, 1.5, 1.8)) + 0.3 * lumps(P, 1.5, 4)) * 1.6, 0.1)
    l1 = limb('mender leg', skin_(13), legs, cloth_of((0.86, 0.90, 0.84), 14, (0.40, 0.48, 0.38), edge=run), [(-1.5, 3.0), (6.4, 2.55), (8, 2.35), (10.5, 2.35), (14, 1.75)], run, (240, 100, 26), (380, 150, 32), long=14.0, wrinkle=0.15)
    return {'gown': (q, None, lambda x, y, z: 0.8 * (21.0 - z) / 14.0), 'chest': c, 'head': h, 'jaw': jaw(skin_(7, spots=[FLOOR])), 'arm': a1, 'hand': hand(skin_(21, spots=[((8, 0, -1.5), (4.5, 5, 4), GD, 0.45)]), s=0.84, thin_=0.9, grip=0.25), 'leg': l1, 'foot': boot(cloth_of((0.84, 0.88, 0.84), 23, (0.36, 0.40, 0.32), gloss=0.3), Mat(0.22, 0.24, 0.24, 0.2), hemc, name='shoe'),
            'glow': Part().add(ball((0, 0, 0), (4.9, 4.9, 4.9), lit(0.40, 1.0, 0.60, 0.30, bias=0.6), 14, 9), cross(3.6, 1.25, 0.9, lit(0.40, 1.0, 0.60, ink=True), 0.9), cross(2.9, 0.62, 1.15, lit(0.94, 1.0, 0.96), 1.4), *[ball((4.0 * math.cos(a), 4.0 * math.sin(a), 2.6 * math.sin(2.3 * a)), 0.5, lit(0.75, 1.0, 0.85, bias=1.0), 6, 4) for a in (0.6, 2.2, 3.9, 5.3)]) if fine() else ball((0, 0, 0), (3.2, 3.2, 3.2), lit(0.70, 1.0, 0.80), 6, 4)}


def links(path, a=2.9, b=1.7, r=0.62, m=K.IRON, bias=1.6, m2=None, up=(0, 0, 1)):
    """A chain end to end along a line, each link a quarter turned."""
    if far(): return tube(smooth_path(path, 6), r * 1.7, on(m, bias), 3, least=3, up=up)
    P = smooth_path(path, 80); n = max(2, int(round(np.linalg.norm(np.diff(P, axis=0), axis=1).sum() / (a * 1.62)))); S = smooth_path(path, n + 1); q = Part(); t = np.arange(lod(10, 6, 6)) * tau / lod(10, 6, 6)
    for i in range(n): d = S[i + 1] - S[i]; z = A(*up); q.add(tube(np.stack([a * np.cos(t), b * np.sin(t), 0 * t], 1), r, on(m2 if m2 and i % 2 else m, bias, soft=60), 5, closed=True, least=4).aim((S[i] + S[i + 1]) / 2, d, z if i % 2 else unit(np.cross(z, d))))
    return q


def grave_caller():
    """The Lich's own gravedigger priest: a torn robe and mantle, a mossy grave cross chained to its back, a collar of finger bones, a soul lantern."""
    RC, RL, RD = (0.11, 0.31, 0.42), (0.15, 0.42, 0.56), Mat(0.05, 0.13, 0.19, 0.06); PALE = Mat(0.62, 0.92, 1.0, 0.2); SOUL = lit(0.37, 0.85, 1.0); INNER = Mat(0.06, 0.22, 0.30, glow=True); BONE_ = Mat(0.88, 0.85, 0.72, 0.3); EYE = lit(0.84, 0.96, 1.0)
    robe = cloth_of(RC, 3, (0.05, 0.10, 0.14), low=(1.0, 12.0), grime=0.4); mant = cloth_of(RL, 5, (0.06, 0.20, 0.28), low=(24.0, 7.0), grime=0.35)
    gr = K.drape([(0, 32.0, 4.8, 6.8, 0.0), (0.12, 28.4, 6.0, 8.8, 0.1), (0.36, 20.6, 6.2, 7.4, 0.0), (0.62, 12.0, 9.0, 9.8, -0.5), (0.85, 4.6, 11.4, 12.2, -1.2), (1, 0.7, 12.6, 13.4, -1.8)], K.rows(11), R(40, 12), 0.34, 2.9, 10, 0.075, (0.15, 0.6), 0.45); q = K.skirted(gr, robe, PALE, INNER); T = q.tree()
    q.add(K.panel(T, 0.46, 29.0, 5.8, RD, PALE, 0.55, 2.4), K.rope(20.4, 6.3, 7.5))
    if fine():
        q.add(K.rope_ends((7.4, 3.2, 20.2), 10.0)); at, o = spot(T, -1.05, 19.0, 1.4); s_ = K.mini_skull(0.46, SOUL); q.add(s_.paint(lambda c, k: k.but(bias=k.bias + 1.6)).aim(at + (0, 0, -3.4), o))
        for z, w in ((9.4, 1.0), (12.6, 0.85), (15.8, 0.7)): at, o = spot(T, 0, z, 0.95); rune = Part().add(tube([(0, -1.3 * w, 1.0 * w), (0, 0, -1.1 * w), (0, 1.3 * w, 1.0 * w)], 0.24, on(SOUL, 2.0), 4), tube([(0, 0, -1.6 * w), (0, 0, 1.5 * w)], 0.24, on(SOUL, 2.0), 4, up=(1, 0, 0))); q.add(rune.aim(at, o))  # (lit runes down its stole)
    m = K.mantled([(0, 36.6, 3.2, 4.5, -0.4), (0.28, 35.2, 6.9, 9.9, -0.1), (0.62, 31.4, 9.2, 13.6, -0.4), (1, 24.0, 10.8, 15.6, -1.4)], mant, PALE, 0.5, 6.1, 9, 0.05, 2, RD); C_ = Part().add(q.copy(), m).tree()
    # its collar: finger bones on a cord
    co = Part(); k = lod(11, 9, 5); a_ = np.linspace(-1.35, 1.35, k); top = [spot(C_, a, 34.6 - 0.9 * math.cos(a), 0.7)[0] for a in a_]; co.add(tube(smooth_path(top, R(18, 8)), 0.5, on(K.ROPE, 1.4), 5) if fine() else Part())
    for i, (a, p) in enumerate(zip(a_, top)):  # (each a finger: knuckle, bone, knuckle, bone, tip)
        l = 5.8 + 1.4 * math.cos(a) + 0.8 * rnd(i, 4.0); e = spot(C_, a * 1.06, p[2] - l, 0.9)[0]; L_ = np.linalg.norm(e - p); co.add(lathe([(u * L_, w) for u, w in (((0, 0.5), (0.06, 1.0), (0.16, 0.62), (0.36, 0.58), (0.44, 0.92), (0.54, 0.54), (0.68, 0.5), (0.75, 0.76), (0.84, 0.46), (1.0, 0.05)) if fine() else ((0, 0.9), (0.45, 0.8), (1.0, 0.1)))], on(BONE_, 1.6), 6, True, False, 4).aim(p, e - p, (1, 0, 0)))
    # the cross it carries, a grave's: a ring round its arms, moss, a crack with light in it
    STONE = Mat(0.50, 0.53, 0.56, 0.1, tone=lambda v, c: blend(blend(np.tile(c, (len(v), 1)), (0.28, 0.42, 0.22), 0.75 * step(0.75, 1.15, lumps(v, 6.0, 3) + 0.03 * (v[:, 2] - 4))), (0.30, 0.32, 0.36), 0.5 * step(0.0, 1.0, lumps(v, 4.0, 9)))); WORN = Mat(0.72, 0.75, 0.77, 0.12)
    x = Part().add(block((0, 0, 0), (2.1, 3.3, 19.0), STONE, 3, 0.7, 5, 0.05, WORN, (1, 0.9)), block((0, 0, 7.0), (2.0, 11.0, 3.1), STONE, 8, 0.7, 5, 0.06, WORN)); k = R(32, 12); t = np.arange(k) * tau / k; prof = ((-1.3, 6.3), (1.3, 6.3), (1.3, 8.3), (-1.3, 8.3)); x.add(orient(skin([np.array([(p[0], p[1] * math.cos(b), 7.0 + p[1] * math.sin(b)) for p in prof]) for b in np.r_[t, 0]], STONE.but(soft=30), False, False), lambda p: p - A(0, *(7.3 * unit((p[1], p[2] - 7.0)))) - (0, 0, 7.0))); X = x.tree()
    if fine():
        for face in (-1, 1): x.add(crack(X, [(-0.6, 13.2), (1.2, 9.6), (-0.4, 6.8), (1.0, 3.0), (-0.2, -1.6)], SOUL, 0.34, 0.8, (60 * face, 0, 7), 0.7, 5), crack(X, [(-9.0, 7.6), (-5.6, 6.2), (-2.0, 7.4)], SOUL, 0.26, 0.8, (60 * face, 0, 7), 0.7, 7))
        g = np.random.RandomState(6); MOSS = Mat(0.34, 0.52, 0.24, 0.05, soft=70)
        for p, r in (((0, -9.6, 10.0), (1.7, 1.8, 0.7)), ((0.2, 1.6, 18.8), (1.8, 2.0, 0.7)), ((0, 7.6, 10.0), (1.7, 2.6, 0.6)), ((-0.4, 5.0, 14.0), (1.2, 1.6, 0.8))): x.add(ball(p, r, MOSS, 9, 5))
    x.turn('y', -0.12).move(-14.2, 0, 36.0)
    ch = Part(); IR = Mat(0.40, 0.44, 0.52, 0.85); IR2 = Mat(0.24, 0.27, 0.34, 0.8)
    for s in (-1, 1): ch.add(links([A(-13.0, s * 3.4, 40.0), A(-8.0, s * 8.6, 37.8), spot(C_, s * 1.15, 34.4, 1.3)[0], spot(C_, s * 0.70, 31.4, 1.6)[0], spot(C_, s * 0.32, 28.0, 1.8)[0], spot(C_, 0, 25.2, 1.8)[0]], 2.9, 1.7, 0.62, IR, 1.8, IR2, up=(0.4, 0, 1))); ch.add(links([A(-13.4, s * 3.4, 30.0), spot(C_, s * 2.2, 27.0, 1.2)[0], spot(C_, s * 1.5, 24.4, 1.4)[0], spot(C_, s * 0.9, 22.8, 1.6)[0], spot(C_, s * 0.3, 23.6, 1.8)[0], spot(C_, 0, 25.0, 1.8)[0]], 2.9, 1.7, 0.62, IR, 1.8, IR2, up=(0.4, 0, 1)))
    at, o = spot(C_, 0, 25.0, 2.0); ch.add(K.mini_skull(0.5, SOUL).paint(lambda c, w: w.but(bias=w.bias + 2.4)).aim(at, o))
    if fine(): ch.add(*[hoop((-14.2 - 0.12 * dz, 0, 36 + dz), (0, 0.2 * s, 1), 3.4, 0.62, on(IR, 0.8), 14, 5, ry=4.6) for dz, s in ((4.0, 1), (-6.0, -1), (-7.6, 1))])
    hood_ = K.cowl(mant.but(tone=None), PALE, 0.94, tip=K.LOW, eyes_m=EYE, eye=dict(w=1.7, h=1.0, tilt=0.30), look=-0.44, at=(2.0, 0, 42.0), rag=0.7, halo_m=lit(0.0, 0.62, 1.0))
    # the lantern, hung from 0
    IRO = Mat(0.20, 0.23, 0.29, 0.8); la = Part(); n6 = 6; hexa = lambda z, r: [(r * math.cos(tau * i / n6), r * math.sin(tau * i / n6), z) for i in range(n6)]
    la.add(skin([np.array(hexa(z, r)) for z, r in ((-15.4, 1.6), (-15.0, 3.0), (-14.0, 3.1), (-13.7, 2.3))], IRO), skin([np.array(hexa(z, r)) for z, r in ((-7.0, 2.2), (-6.8, 3.3), (-6.0, 3.1), (-4.7, 1.3), (-4.1, 1.1))], IRO))
    if fine(): la.add(*[tube(smooth_path([A(p[0], p[1], 0) * q_ + (0, 0, z) for q_, z in ((2.6, -13.9), (3.9, -12.2), (4.1, -10.3), (3.7, -8.4), (2.6, -6.8))], R(7, 4)), 0.34, on(IRO, 1.4), 4) for p in hexa(0, 1.0)], hoop((0, 0, -10.3), (0, 0, 1), 4.05, 0.30, on(IRO, 1.4), R(18, 10), 4), hoop((0, 0, -3.2), (0, 1, 0), 1.0, 0.3, IRO, 10, 4), links([A(0, 0, 0.6), A(0, 0, -2.6)], 0.9, 0.62, 0.26, IR, 0.4, up=(1, 0, 0)), ball((0, 0, -10.3), (3.3, 3.3, 3.6), lit(0.30, 0.74, 0.92), 14, 9), ball((0.5, 0, -10.0), (2.7, 2.7, 2.9), lit(0.80, 0.97, 1.0, bias=1.2), 12, 8), ball((0, 0, -10.3), (6.4, 6.4, 6.4), lit(0.37, 0.85, 1.0, 0.20), 14, 8))
    else: la.add(ball((0, 0, -10.3), (3.2, 3.2, 3.6), SOUL, 6, 4), tube([(0, 0, 0), (0, 0, -4.4)], 0.5, IRO, 3, up=(1, 0, 0), least=3))
    soul = flame((0, 0, 0), 9.0, 2.7, SOUL.but(alpha=0.85, ink=True), lit(0.95, 1.0, 1.0), seed=4, tongues=4).add(ball((0, 0, 3.0), (5.0, 5.0, 6.2), lit(0.37, 0.85, 1.0, 0.20), 14, 9)) if not far() else ball((0, 0, 3.0), (2.6, 2.6, 4.2), SOUL, 6, 4)
    return {'robe': (q, None, K.hang(27.0, 1.0)), 'mantle': (m, None, K.hang(33.0, 22.0)), 'collar': co, 'cross': x, 'chains': ch, 'hood': hood_, 'sleeve': (K.arm(robe, PALE, 4.0, 4.9, RD, 4.2), None, past_elbow()), 'grip': K.hand(1.0, BONE_), 'open': K.hand(0.15, BONE_, 1.05, claws=0.6), 'lantern': la, 'soul': soul}


ALL = {'Shambler': shambler, 'Runner': runner, 'Spitter': spitter, 'Crawler': crawler, 'Bloater': bloater, 'Shrieker': shrieker, 'Mender': mender, 'GraveCaller': grave_caller}


def write(out, make):
    m = Model(); meshed.cache_clear()  # (kept by a part's name, and two of them may call a part the same)
    for li, k in enumerate(Model.LODS):
        Q.k = k; parts = make()
        for name, p in parts.items():
            p = p if isinstance(p, tuple) else (p,)
            if k < 0.4: p[0].paint(lambda c, w: w.but(ink=False) if w.bias > 0.9 else w)  # (small: only its outside is edged)
            m.put(li, name, p[0], p[2] if len(p) > 2 else None, p[1] if len(p) > 1 else None)
    m.save(out, near=lambda n: [], free=list(m.groups), longest=(6.0, 9.0, 26.0), rays=48, reach=9.0, dark=0.6)


if __name__ == '__main__':
    for name in sys.argv[2:] or ALL: write('%s/%s.bytes' % (sys.argv[1], name), ALL[name])

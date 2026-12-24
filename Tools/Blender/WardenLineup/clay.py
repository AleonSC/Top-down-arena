"""Clay: solids as distance fields (numpy), melted together and meshed, plus cloth sheets, tubes and turned parts.

The frame is the game's own figure frame (Assets/Scripts/Game/Views/Models/Sculpt.cs): x along the facing, y across (the viewer's right, as it
faces them: its weapon hand), z up, in the same units (an officer is about 52 tall), so a hand, a hip or a weapon's reach is the number the game already uses.
A distance function takes points (N, 3) and gives N distances, negative inside.
"""
import numpy as np
from skimage.measure import marching_cubes

F = np.float32
REGION = ((-60, -60, -4), (90, 60, 90))


def V(*a):
    return np.array(a, F)


def unit(v):
    v = np.asarray(v, F)
    return v / max(1e-9, float(np.linalg.norm(v)))


def lerp(a, b, t):
    return a + (b - a) * t


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


# ---------------------------------------------------------------- frames

class Fr:
    """A part's own frame: `o` its middle, the columns of R its axes. yaw turns right, pitch leans forward, roll tips to the right."""

    def __init__(self, o=(0, 0, 0), yaw=0., pitch=0., roll=0., R=None, s=1.):
        self.o = np.asarray(o, F)
        self.s = s
        if R is None:
            cy, sy, cp, sp, cr, sr = np.cos(yaw), np.sin(yaw), np.cos(pitch), np.sin(pitch), np.cos(roll), np.sin(roll)
            A = np.array([[cy, -sy, 0], [sy, cy, 0], [0, 0, 1]])
            B = np.array([[cp, 0, sp], [0, 1, 0], [-sp, 0, cp]])
            C = np.array([[1, 0, 0], [0, cr, sr], [0, -sr, cr]])
            R = A @ B @ C
        self.R = np.asarray(R, F)

    def __call__(self, P):
        return (P - self.o) @ self.R / self.s

    def w(self, *p):
        p = np.asarray(p if len(p) > 1 else p[0], F)
        return self.o + (p * self.s) @ self.R.T

    def d(self, *v):
        v = np.asarray(v if len(v) > 1 else v[0], F)
        return v @ self.R.T

    def sub(self, o=(0, 0, 0), yaw=0., pitch=0., roll=0., s=1.):
        c = Fr((0, 0, 0), yaw, pitch, roll)
        return Fr(self.w(*o), R=self.R @ c.R, s=self.s * s)


def aim(o, z, x=(1, 0, 0), s=1.):
    """A frame at `o` with its z along `z` and its x as near `x` as it can be."""
    z = unit(z)
    x = np.asarray(x, F)
    x = x - z * float(x @ z)
    if np.linalg.norm(x) < 1e-4:
        x = np.asarray((0, 0, 1), F) - z * float(z[2])
        if np.linalg.norm(x) < 1e-4:
            x = np.asarray((0, 1, 0), F)
    x = unit(x)
    return Fr(o, R=np.stack([x, np.cross(z, x), z], 1), s=s)


# ---------------------------------------------------------------- solids

def norm(q):
    return np.sqrt(np.einsum('ij,ij->i', q, q))


def ell(P, c, r, R=None):
    q = P - np.asarray(c, F)
    if R is not None:
        q = q @ (R.R if isinstance(R, Fr) else R)
    r = np.asarray(r, F)
    a = q / r
    k0 = norm(a)
    k1 = norm(a / r)
    return k0 * (k0 - 1) / np.maximum(k1, 1e-6)


def sph(P, c, r):
    return norm(P - np.asarray(c, F)) - r


def cap(P, a, b, ra, rb=None):
    a = np.asarray(a, F)
    b = np.asarray(b, F)
    rb = ra if rb is None else rb
    ab = b - a
    q = P - a
    t = np.clip(q @ ab / max(1e-9, float(ab @ ab)), 0, 1)
    return norm(q - t[:, None] * ab) - (ra + (rb - ra) * t)


def box(P, c, h, r=0.3, R=None):
    q = P - np.asarray(c, F)
    if R is not None:
        q = q @ (R.R if isinstance(R, Fr) else R)
    q = np.abs(q) - (np.asarray(h, F) - r)
    return norm(np.maximum(q, 0)) + np.minimum(q.max(1), 0) - r


def cyl(P, a, b, r, e=0.2, rb=None):
    """A flat-ended rod, its rims rounded by `e`."""
    a = np.asarray(a, F)
    b = np.asarray(b, F)
    ab = b - a
    L = float(np.linalg.norm(ab))
    u = ab / L
    q = P - a
    t = q @ u
    rr = r if rb is None else r + (rb - r) * np.clip(t / L, 0, 1)
    rad = norm(q - t[:, None] * u) - rr + e
    ax = np.abs(t - L / 2) - L / 2 + e
    return np.sqrt(np.maximum(rad, 0) ** 2 + np.maximum(ax, 0) ** 2) + np.minimum(np.maximum(rad, ax), 0) - e


def tor(P, c, axis, R, r):
    q = P - np.asarray(c, F)
    u = unit(axis)
    t = q @ u
    rad = norm(q - t[:, None] * u) - R
    return np.sqrt(rad * rad + t * t) - r


def half(P, c, n):
    """The far side of a plane is inside: positive ahead of `n`."""
    return (P - np.asarray(c, F)) @ unit(n)


def loft(P, rings, e=1.0):
    """A body of stacked ovals, smooth between them: rows of (z, middle x, middle y, radius x, radius y[, squareness 2 round .. 4 boxy])."""
    r = np.array([list(q) + [2.] * (6 - len(q)) for q in rings], F)
    z = P[:, 2]
    zz = r[:, 0]
    from scipy.interpolate import PchipInterpolator
    t = np.clip(z, zz[0], zz[-1])
    v = PchipInterpolator(zz, r[:, 1:])(t).astype(F)
    x = (P[:, 0] - v[:, 0]) / v[:, 2]
    y = (P[:, 1] - v[:, 1]) / v[:, 3]
    n = v[:, 4]
    k = np.power(np.power(np.abs(x) + 1e-6, n) + np.power(np.abs(y) + 1e-6, n), 1 / n)
    # the way out of a round oval, scaled to true distance
    g = np.sqrt((x / v[:, 2]) ** 2 + (y / v[:, 3]) ** 2) / np.maximum(np.sqrt(x * x + y * y), 1e-5)
    d = (k - 1) / np.maximum(g, 1e-5)
    return smax(d, np.maximum(z - zz[-1], zz[0] - z), e)


def poly(q2, pts):
    """The distance to a polygon in the plane (N, 2)."""
    p = np.asarray(pts, F)
    n = len(p)
    d = np.full(len(q2), 1e9, F)
    s = np.ones(len(q2), F)
    for i in range(n):
        a, b = p[i], p[i - 1]
        e = b - a
        w = q2 - a
        t = np.clip(w @ e / max(1e-9, float(e @ e)), 0, 1)
        c = w - t[:, None] * e
        d = np.minimum(d, np.einsum('ij,ij->i', c, c))
        c1 = q2[:, 1] >= a[1]
        c2 = q2[:, 1] < b[1]
        c3 = e[0] * w[:, 1] > e[1] * w[:, 0]
        s = np.where((c1 & c2 & c3) | (~c1 & ~c2 & ~c3), -s, s)
    return s * np.sqrt(d)


def slab(q, pts, h, r=0.2, ax=(0, 2, 1)):
    """A polygon cut out of a slab: drawn on local axes ax[0], ax[1], half-thickness h along ax[2], edges rounded by r."""
    d2 = poly(q[:, [ax[0], ax[1]]], pts) + r
    dz = np.abs(q[:, ax[2]]) - h + r
    return np.sqrt(np.maximum(d2, 0) ** 2 + np.maximum(dz, 0) ** 2) + np.minimum(np.maximum(d2, dz), 0) - r


# ---------------------------------------------------------------- melting

def smin(a, b, k):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1)
    return b + (a - b) * h - k * h * (1 - h)


def smax(a, b, k):
    return -smin(-a, -b, k)


def cut(a, b, k=0.2):
    """a less b."""
    return smax(a, -b, k)


def any_(*d):
    return np.minimum.reduce(d)


def melt(k, *d):
    r = d[0]
    for q in d[1:]:
        r = smin(r, q, k)
    return r


def chain(P, pts, rs, k=0.6):
    d = None
    for i in range(len(pts) - 1):
        c = cap(P, pts[i], pts[i + 1], rs[i], rs[i + 1])
        d = c if d is None else smin(d, c, k)
    return d


def noise(P, s, seed=0):
    """Soft lumpy noise, about -1 to 1, lumps about `s` across."""
    r = np.random.RandomState(seed)
    out = 0
    for i in range(5):
        k = unit(r.randn(3)) * 6.283 / s * r.uniform(0.6, 1.3)
        out = out + np.sin(P @ k + r.uniform(0, 6.28) + 1.3 * np.sin(P @ (unit(r.randn(3)) * 3.7 / s) + r.uniform(0, 6)))
    return (out / 3).astype(F)


# ---------------------------------------------------------------- cloth

class Limb:
    """A sleeve or trouser leg from joint to joint, creased where it bends. `inner` is the side it folds toward."""

    def __init__(self, a, b, c, ra, rb, rc, seed=0, amp=0.45, bag=0.0, end=0.0, k=1.4):
        self.a, self.b, self.c = (np.asarray(q, F) for q in (a, b, c))
        self.r = ra, rb, rc
        self.k = k
        r = np.random.RandomState(seed)
        L1, L2 = np.linalg.norm(self.b - self.a), np.linalg.norm(self.c - self.b)
        inn = unit((self.a + self.c) / 2 - self.b + 1e-4)
        self.inn = inn
        self.seg = []
        for (p, q, L, first) in ((self.a, self.b, L1, True), (self.b, self.c, L2, False)):
            u = unit(q - p)
            e1 = inn - u * float(inn @ u)
            e1 = unit(e1) if np.linalg.norm(e1) > 1e-3 else unit(np.cross(u, (0.3, 0.9, 0.2)))
            e2 = np.cross(u, e1)
            rid = []
            for i in range(4):   # packed creases inside the bend
                off = 0.9 + 1.45 * i + r.uniform(-.2, .2)
                rid.append((L - off if first else off, r.uniform(-.5, .5), r.uniform(-.5, .5), amp * (1.15 - .2 * i), r.uniform(.42, .6), 1.4))
            for i in range(4):   # long slack ones round the outside
                rid.append((r.uniform(.12, .9) * L, r.uniform(-1.6, 1.6), r.uniform(0, 6.28), amp * r.uniform(.3, .6), r.uniform(.6, 1.0), 1.0))
            if end and not first:
                for i in range(3):   # stacked at the cuff
                    rid.append((L - 1.1 - 1.5 * i, r.uniform(-.7, .7), r.uniform(0, 6.28), end * (1 - .2 * i), .62, .6))
            self.seg.append((p, u, e1, e2, rid, L))
        self.bag = bag

    def __call__(self, P):
        ds = []
        for i, (p, u, e1, e2, rid, L) in enumerate(self.seg):
            q = P - p
            t = q @ u
            th = np.arctan2(q @ e2, q @ e1)
            h = 0
            for (ti, tilt, t0, amp, w, pw) in rid:
                c = np.cos(th - t0)
                h = h + amp * np.exp(-((t - ti - tilt * c) / w) ** 2) * np.power(0.5 + 0.5 * c, pw)
            if self.bag and i == 1:
                h = h + self.bag * np.exp(-((t - L * .82) / (L * .16)) ** 2)
            a, b = (self.a, self.b) if i == 0 else (self.b, self.c)
            d = cap(P, a, b, self.r[i], self.r[i + 1])
            ds.append(d - h * np.clip(1.5 - np.abs(d) / 3, 0, 1))
        return smin(ds[0], ds[1], self.k)


def ik(a, c, bend, length):
    """The elbow or knee between a and c, out toward `bend`, for a limb `length` long (as MsArm does it)."""
    a, c, bend = (np.asarray(q, F) for q in (a, c, bend))
    d = c - a
    L = float(np.linalg.norm(d))
    h = np.sqrt(max(0.4, (length / 2) ** 2 - (L / 2) ** 2)) if L < length else 0.6
    b = bend - d * float(bend @ d) / max(1e-6, L * L)
    return (a + c) / 2 + unit(b) * h


# ---------------------------------------------------------------- meshes

class Mesh:
    def __init__(self, P, T, N=None, C=None):
        self.P = np.asarray(P, F)
        self.T = np.asarray(T, np.int64)
        self.N = N
        self.C = C


def grad(f, P, e):
    g = np.empty_like(P)
    for i in range(3):
        o = np.zeros(3, F)
        o[i] = e
        g[:, i] = f(P + o) - f(P - o)
    return g


def grid_eval(f, P, chunk=300000):
    if len(P) <= chunk:
        return f(P).astype(F)
    return np.concatenate([f(P[i:i + chunk]).astype(F) for i in range(0, len(P), chunk)])


def mesh(f, h, region=REGION, B=8):
    """The surface of f at a grain of `h`: only blocks near it are looked at."""
    lo = np.asarray(region[0], F)
    hi = np.asarray(region[1], F)
    S = B * B * h
    n = np.maximum(1, np.ceil((hi - lo) / S).astype(int))
    ix = np.stack(np.meshgrid(*[np.arange(k) for k in n], indexing='ij'), -1).reshape(-1, 3)
    d = grid_eval(f, lo + (ix + .5) * S)
    ix = ix[np.abs(d) < S * 1.35 + 1.5]
    if not len(ix):
        raise ValueError('nothing there')
    sub = np.stack(np.meshgrid(*[np.arange(B)] * 3, indexing='ij'), -1).reshape(-1, 3)
    bl = (ix[:, None] * B + sub[None]).reshape(-1, 3)
    s = B * h
    d = grid_eval(f, lo + ((bl + .5) * s))
    bl, d = bl[np.abs(d) < s * 1.5 + .25], None
    b0, b1 = bl.min(0) - 1, bl.max(0) + 2
    # what is far from the surface only needs its sign: from the blocks' middles
    g = np.stack(np.meshgrid(*[np.arange(b0[i], b1[i]) for i in range(3)], indexing='ij'), -1).reshape(-1, 3)
    sg = np.where(grid_eval(f, lo + (g + .5) * s) < 0, -1., 1.).astype(F) * 4 * h
    vol = np.repeat(np.repeat(np.repeat(sg.reshape(b1 - b0), B, 0), B, 1), B, 2)
    nodes = (bl[:, None] * B + sub[None]).reshape(-1, 3)
    val = grid_eval(f, lo + nodes * h)
    k = nodes - b0 * B
    vol[k[:, 0], k[:, 1], k[:, 2]] = val
    P, T, _, _ = marching_cubes(vol, 0)
    P = (lo + (P + b0 * B) * h).astype(F)
    # draw the corners onto the true surface, and take its normals from the field
    N = None
    for it in range(2):
        g = grad(lambda q: grid_eval(f, q), P, h * .6)
        m = np.maximum(np.sqrt((g * g).sum(1)), 1e-6)
        N = g / m[:, None]
        if it == 0:
            P = P - N * np.clip(grid_eval(f, P) / np.maximum(m / (1.2 * h), .3), -h * .6, h * .6)[:, None]
    fn = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]])
    if (fn * N[T[:, 0]]).sum() < 0:
        T = T[:, ::-1]
    return Mesh(P, T, N)


def shade(m, f, col, cav=1., lit=1., paint=None):
    """The colours of a mesh's corners: its colour, darker in its creases, lighter on its edges, then `paint(P, N, C)` over it (colours as in the game, 0-1)."""
    C = np.tile(np.asarray(col, F)[:3], (len(m.P), 1))
    if paint is not None:
        C = paint(m.P, m.N, C)
    if f is not None and (cav or lit):
        occ = 0
        for s, w in ((.5, .4), (1.3, .35), (3., .25)):
            occ = occ + w * np.clip(1 - grid_eval(f, m.P + m.N * s) / s, 0, 1)
        e = np.clip(1 + grid_eval(f, m.P - m.N * .4) / .4, 0, 1)
        occ = np.clip(occ * cav, 0, 1)[:, None]
        cool = C * np.array((.42, .4, .52), F)
        C = C + (cool - C) * occ * .85
        C = C + (np.minimum(1, C * 1.25 + .06) - C) * np.clip(e * lit * 1.1, 0, .8)[:, None]
    m.C = np.clip(C, 0, 1)
    return m


def cast(f, p, d, far=40., k=.8, n=70):
    """Where rays from p along d first meet f."""
    p = np.asarray(p, F).reshape(-1, 3)
    d = np.broadcast_to(unit(d), p.shape)
    t = np.zeros(len(p), F)
    for _ in range(n):
        t = np.minimum(t + f(p + d * t[:, None]) * k, far)
    return p + d * t[:, None]


def settle(f, p, n=10):
    """Points drawn onto f's surface, and its normals there."""
    p = np.asarray(p, F).reshape(-1, 3).copy()
    for _ in range(n):
        g = grad(f, p, .08)
        m = np.maximum(np.sqrt((g * g).sum(1)), 1e-6)
        N = g / m[:, None]
        p = p - N * (f(p) / np.maximum(m / .16, .4))[:, None] * .9
    g = grad(f, p, .25)
    return p, g / np.maximum(np.sqrt((g * g).sum(1)), 1e-6)[:, None]


def quads(nu, nv, wrap_u=False, wrap_v=False):
    u = np.arange(nu if wrap_u else nu - 1)
    v = np.arange(nv if wrap_v else nv - 1)
    U, W = np.meshgrid(u, v, indexing='ij')
    a = U * nv + W
    b = (U + 1) % nu * nv + W
    c = (U + 1) % nu * nv + (W + 1) % nv
    d = U * nv + (W + 1) % nv
    return np.concatenate([np.stack([a, b, c], -1).reshape(-1, 3), np.stack([a, c, d], -1).reshape(-1, 3)])


def outward(m, mid=None):
    """Its faces turned to look out (from the middle, or from `mid`)."""
    fn = np.cross(m.P[m.T[:, 1]] - m.P[m.T[:, 0]], m.P[m.T[:, 2]] - m.P[m.T[:, 0]])
    vol = np.einsum('ij,ij->i', m.P[m.T[:, 0]] - (m.P.mean(0) if mid is None else mid), fn).sum()
    if vol < 0:
        m.T = m.T[:, ::-1]
    return m


def shell(P, N, nu, nv, th, lift=0., round_=.9, wrap=False):
    """A sheet (nu x nv points, their normals) given a thickness and soft edges, `lift` off the surface it lies on."""
    v = np.linspace(-1, 1, nv)
    e = np.sqrt(np.clip(1 - np.abs(v) ** 8 * round_, 0, 1))
    if not wrap:
        u = np.linspace(-1, 1, nu)
        E = e[None] * np.sqrt(np.clip(1 - np.abs(u) ** 24 * round_, 0, 1))[:, None]
    else:
        E = np.tile(e[None], (nu, 1))
    E = E.reshape(-1, 1)
    top = P + N * (lift + th * E)
    bot = P + N * (lift - .0 * E - .12)
    k = nu * nv
    T1 = quads(nu, nv, wrap)
    T2 = quads(nu, nv, wrap)[:, ::-1] + k
    ring = []
    for i in range(nu if wrap else nu - 1):
        j = (i + 1) % nu
        ring += [(i * nv, i * nv + k, j * nv + k), (i * nv, j * nv + k, j * nv)]
        a, b = i * nv + nv - 1, j * nv + nv - 1
        ring += [(a, b + k, a + k), (a, b, b + k)]
    if not wrap:
        for i in range(nv - 1):
            ring += [(i, i + 1 + k, i + k), (i, i + 1, i + 1 + k)]
            a, b = (nu - 1) * nv + i, (nu - 1) * nv + i + 1
            ring += [(a, a + k, b + k), (a, b + k, b)]
    m = Mesh(np.concatenate([top, bot]), np.concatenate([T1, T2, np.array(ring)]))
    fn = np.cross(m.P[T1[:, 1]] - m.P[T1[:, 0]], m.P[T1[:, 2]] - m.P[T1[:, 0]])
    if (fn * N[T1[:, 0]]).sum() < 0:
        m.T = m.T[:, ::-1]
    return m


def curve(pts, n, closed=False):
    """n points along a smooth curve through pts (Catmull-Rom), evenly spaced."""
    p = np.asarray(pts, F)
    if len(p) == 2 and not closed:
        return p[0] + (p[1] - p[0]) * np.linspace(0, 1, n)[:, None]
    q = np.concatenate([p[-1:], p, p[:2]]) if closed else np.concatenate([2 * p[:1] - p[1:2], p, 2 * p[-1:] - p[-2:-1]])
    out = []
    for i in range(1, len(q) - 2):
        t = np.linspace(0, 1, 24, endpoint=False)[:, None]
        a, b, c, d = q[i - 1], q[i], q[i + 1], q[i + 2]
        out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    out = np.concatenate(out + ([] if closed else [q[-2:-1]]))
    if closed:
        out = np.concatenate([out, out[:1]])
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(out, axis=0), axis=1))])
    t = np.linspace(0, s[-1], n, endpoint=not closed)
    return np.stack([np.interp(t, s, out[:, i]) for i in range(3)], 1).astype(F)


def tube(pts, r, n=None, sides=10, closed=False, smooth=True):
    """A cord or a wire along a curve; r one radius or one a point of the finished curve (a function of 0-1)."""
    n = n or max(8, len(pts) * 8)
    p = curve(pts, n, closed) if smooth else np.asarray(pts, F)
    n = len(p)
    t = np.roll(p, -1, 0) - np.roll(p, 1, 0) if closed else np.gradient(p, axis=0)
    t = t / np.maximum(np.linalg.norm(t, axis=1), 1e-9)[:, None]
    u = np.cross(t[0], (0.13, 0.37, 0.91))
    u /= np.linalg.norm(u)
    U = []
    for i in range(n):
        u = u - t[i] * (u @ t[i])
        u = u / np.linalg.norm(u)
        U.append(u)
    U = np.array(U)
    W = np.cross(t, U)
    rr = np.array([r(i / (n - 1)) for i in range(n)]) if callable(r) else np.full(n, r)
    a = np.linspace(0, 2 * np.pi, sides, endpoint=False)
    P = p[:, None] + (U[:, None] * np.cos(a)[None, :, None] + W[:, None] * np.sin(a)[None, :, None]) * rr[:, None, None]
    T = quads(n, sides, closed, True)
    P = P.reshape(-1, 3)
    if not closed:
        k = len(P)
        P = np.concatenate([P, p[:1] - t[:1] * rr[0] * .5, p[-1:] + t[-1:] * rr[-1] * .5])
        j = np.arange(sides)
        T = np.concatenate([T, np.stack([np.full(sides, k), (j + 1) % sides, j], 1), np.stack([np.full(sides, k + 1), (n - 1) * sides + j, (n - 1) * sides + (j + 1) % sides], 1)])
    m = Mesh(P, T)
    fn = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]])
    o = P[T[:, 0]] - p[np.minimum(T[:, 0] // sides, n - 1)]
    if (fn * o).sum() < 0:
        m.T = T[:, ::-1]
    return m


def turned(prof, fr, sides=32):
    """A turned part: a profile of (radius, height) spun round fr's z."""
    p = np.asarray(prof, F)
    a = np.linspace(0, 2 * np.pi, sides, endpoint=False)
    q = np.stack([p[:, 0, None] * np.cos(a), p[:, 0, None] * np.sin(a), np.repeat(p[:, 1, None], sides, 1)], -1).reshape(-1, 3)
    m = Mesh(fr.o + (q * fr.s) @ fr.R.T, quads(len(p), sides, False, True))
    return outward(m, fr.o + fr.R[:, 2] * fr.s * float(p[:, 1].mean()))


def join(ms):
    P, T, C, N, k = [], [], [], [], 0
    for m in ms:
        P.append(m.P)
        T.append(m.T + k)
        if m.C is not None:
            C.append(m.C)
        if m.N is not None:
            N.append(m.N)
        k += len(m.P)
    return Mesh(np.concatenate(P), np.concatenate(T), np.concatenate(N) if len(N) == len(ms) else None, np.concatenate(C) if len(C) == len(ms) else None)

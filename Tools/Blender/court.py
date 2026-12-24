"""The Masked Court in Blender, the Duelist's faction: eight courtiers in midnight coats piped in their colour, porcelain masks over their
faces, told apart by hat, cape and what they hold. `Tools/Blender/build.sh court [Fencer ...]` writes Assets/Resources/Models/<Name>.bytes;
posed by Game/Views/Models/CourtBlender.cs, whose joints and bones' lengths are the ones here. A Mummer Copy is the Mummer's own model.

Groups (an R after a name: his sword's side, -y, where his two sides differ):
  hips, body, pad, head          where they stand (pad: his left's, mirrored for the right)
  tails, cape, mantle, plume     cloth, where it stands; its weight is how far it hangs from what it hangs on
  upper, fore, thigh, shin       along x from their joint, z the elbow's outer side or ahead of the knee
  fist, palm, foot               at the grip (his right hand, mirrored for the left), the palm's middle, the ankle
  blade, dagger, fan, baton, buckler, crack1-3   what he holds, along x from the grip (the buckler faces +x)"""
from shapes import *
import duelist as D
import warden as W

NAVY = Mat(0.150, 0.172, 0.305, 0.16); NAVYLT = Mat(0.235, 0.265, 0.45, 0.2); NAVYDK = Mat(0.072, 0.082, 0.155, 0.12)
LINEN = Mat(0.88, 0.87, 0.86, 0.12); HOSE = Mat(0.72, 0.74, 0.84, 0.16); GLOVE = Mat(0.86, 0.85, 0.86, 0.2)
PORCELAIN = Mat(0.90, 0.88, 0.865, 0.55); HAIR = Mat(0.085, 0.080, 0.115, 0.5); BOOT = Mat(0.080, 0.075, 0.105, 0.9); BLACK = Mat(0.030, 0.026, 0.048, 0.0)
SILVER = Mat(0.74, 0.79, 0.95, 0.85); STEEL = Mat(0.66, 0.71, 0.84, 1.0); STEELDK = Mat(0.36, 0.40, 0.53, 0.9); EDGE = lit(0.96, 0.98, 1.0)
CRIMSON = Mat(0.82, 0.12, 0.21, 0.16); CRIMSONDK = Mat(0.36, 0.035, 0.085, 0.1); MULBERRY = Mat(0.44, 0.07, 0.17, 0.14); MULBERRYDK = Mat(0.22, 0.03, 0.085, 0.1)
VIOLET = Mat(0.52, 0.41, 0.86, 0.16); VIOLETDK = Mat(0.20, 0.145, 0.36, 0.1); LILAC = Mat(0.76, 0.68, 1.0, 0.3); RUBY = lit(1.0, 0.25, 0.33); LEATHER = Mat(0.34, 0.20, 0.13, 0.3)
UPPER, FORE, THIGH, SHIN = 9.0, 8.2, 9.2, 8.4  # (the bones; the hand's middle is 3.8 past the wrist)
UNIT = 23.0                                    # (one of its radii: a blade's length is given in them, MsBladeLen)


def best(): return Q.k > 0.8
def far(): return Q.k < 0.4  # (what a crowd is drawn at)
def hang(top, foot): return lambda x, y, z: (top - z) / (top - foot)
def wrap(a): return math.atan2(math.sin(a), math.cos(a))
def limb(P, r, m, n=12, k=9): k = 3 if far() else R(k, 5); return tube(smooth_path(P, k), np.interp(np.linspace(0, 1, k), np.linspace(0, 1, len(r)), r), m, n, up=(0.3, 1, 0.1))
def shell(q):
    """Small, only what looks away from the body's middle (what lies on the coat has a back nobody sees)."""
    if not far(): return q
    k = [i for i, f in enumerate(q.f) if np.dot(np.cross(q.v[f[1]] - q.v[f[0]], q.v[f[2]] - q.v[f[0]]), q.v[list(f)].mean(0) * (1, 1, 0)) > 0]; q.f = [q.f[i] for i in k]; q.m = [q.m[i] for i in k]; return q


def back(T, trim):
    """The seams down a coat's back, two buttons at the waist."""
    if far(): return Part()
    return Part().add(*[tube([spot(T, pi + s * a, z, 0.12)[0] for a, z in ((0.95, 33.4), (0.62, 30.6), (0.42, 27.0), (0.30, 23.0), (0.26, 20.4))], 0.22, on(trim, 1.0), 4) for s in (-1, 1)], buttons(T, [(pi - 0.34, 19.6), (pi + 0.34, 19.6)], 0.8, trim, 0.9))


def pip(at, out, r, m, bias=2.4):
    """A small stud."""
    return lathe([(-0.15, r), (0.5 * r, r * 0.8)], on(m, bias), 7, False, True, 4).aim(at, out, (0, 0, 1) if abs(out[2]) < 0.95 else (1, 0, 0))


# --- The coat -------------------------------------------------------------------------------------------------------------

def trunk(m=NAVY, w=1.0, d=1.0):
    p = [(16.4, 0.0, 5.6 * d, 6.7 * w, 2.2), (19.4, 0.0, 4.9 * d, 5.7 * w, 2.2), (22.8, 0.3, 5.4 * d, 6.6 * w, 2.3), (27.2, 0.8, 6.6 * d, 8.5 * w, 2.4), (30.8, 0.5, 6.5 * d, 9.5 * w, 2.5), (33.2, 0.0, 5.5 * d, 8.3 * w, 2.3), (35.0, -0.3, 4.2 * d, 5.3 * w, 2.1), (36.4, -0.3, 3.2, 3.7)]
    return loft([p[i] for i in (0, 1, 3, 4, 5, 7)] if far() else p, m, 30, False, True)


def plastron(T, m, trim, lo=0.34, hi=0.78, z0=18.6, z1=33.6, off=0.45, bias=1.0, edge=True):
    """The front of the waistcoat between the coat's edges, wider toward the shoulders."""
    if far(): return shell(cloth(T, [[(w * (lo + (hi - lo) * t), z0 + (z1 - z0) * t) for w in (-1, 0, 1)] for t in (0, 0.5, 1)], off, 0.4, on(m, bias)))
    w = (-1, -0.84, -0.42, 0, 0.42, 0.84, 1); rows = R(9, 5); g = [[(k * (lo + (hi - lo) * t ** 1.3), z0 + (z1 - z0) * t) for k in w] for t in np.linspace(0, 1, rows)]; p = cloth(T, g, off, 0.5, on(m, bias))
    for i in range(rows - 1 if edge else 0): p.m[i * 6] = p.m[i * 6 + 5] = on(trim, bias + 0.4)
    return p


def lapels(T, m, trim, lo=0.34, hi=0.80, wide=0.36, z0=19.4, z1=34.0, off=0.75, bias=1.6):
    """The coat's edges turned back over the chest, narrow at the waist, with a point below the collar."""
    q = Part()
    for s in (-1, 1):
        rows = 2 if far() else R(9, 5); us = (0, 0.4, 1) if best() else (0, 1); g = []
        for t in np.linspace(0, 1, rows):
            a = lo + (hi - lo) * t ** 1.3; b = a + wide * (0.18 + 0.82 * math.sin(pi * min(1, 0.06 + 0.72 * t)) ** 1.2); g.append([(s * (a + (b - a) * u), z0 + (z1 - z0) * t + 1.3 * u * t) for u in us])
        c = shell(cloth(T, g, off, 0.45, on(m, bias))); q.add(c)
        if best(): q.add(tube(c.front[:, -1], 0.24, on(trim, bias + 0.5), 4))
    return q


def buttons(T, places, r=0.72, m=GOLD, off=0.5, bias=2.6):
    q = Part()
    if far(): return q
    for a, z in places: at, out = spot(T, a, z, off); q.add(pip(at, out, r, m, bias))
    return q


def braid(T, zs, half, m=GOLD, off=0.7, r=0.27, bias=2.0, sag=0.5):
    """Cords across the chest, a button at each end and one in the middle."""
    q = Part()
    if not fine(): return q
    for z in zs:
        w = half(z); q.add(tube([spot(T, b, z - sag * (1 - (b / w) ** 2), off)[0] for b in np.linspace(-w, w, R(9, 5))], r, on(m, bias), 5)); q.add(buttons(T, [(-w, z), (0, z - sag), (w, z)], 0.66, m, off - 0.1, bias + 0.6))
    return q


def fall(at, half, long, m, bias):
    """One fall of lace: gathered at its top, its hem in waves."""
    n = R(13, 7); G = [[(at[0] + (0.3 + 1.1 * u) * math.cos(1.2 * k) + 0.34 * u * math.sin(k * 8.5), at[1] + half * k * (0.45 + 0.55 * u), at[2] + 0.5 - long * u * (1 - 0.18 * k * k) + 0.18 * u * math.cos(k * 8.5)) for k in np.linspace(-1, 1, n)] for u in (0, 0.5, 1)]
    return surf(G, on(m, bias), 0.2, None, False, (at[0] - 9, 0, at[2]))


def jabot(m=LINEN, x=6.2, z=33.6, s=1.0, pin=None, trim=GOLD):
    """Lace in three falls at the throat, a jewel pinned to it."""
    q = Part()
    if far(): return q.add(ball((x + 0.2, 0, z - 1.2), (1.4 * s, 2.7 * s, 2.6 * s), on(m, 2.4), 6, 3))
    for i in range(3): q.add(fall((x + 0.45 * (i > 0) - 0.1 * i, 0, z - 1.55 * i * s), (2.7 - 0.45 * i) * s, 2.3 * s, m.mix(Mat(0.62, 0.64, 0.78), 0.12 * i), 2.4 + 0.25 * i))
    if pin: q.add(lathe([(-0.4, 1.15), (0.4, 1.0)], on(trim, 3.2), 8, False, True).aim((x + 1.3, 0, z + 0.3), (1, 0, 0.35)), ball((x + 1.75, 0, z + 0.45), (0.55, 0.68, 0.68), on(pin, 3.6), 8, 5))
    return q


def collar(m=NAVY, inner=NAVYDK, trim=GOLD, h=4.2, r=4.6, flare=1.6, gap=0.62, z=34.4):
    """A high collar, open at the throat."""
    n = R(20, 7); A = np.linspace(gap, tau - gap, n); G = [[(-0.4 + (r + flare * u) * math.cos(a), (r + 0.3 + flare * u) * math.sin(a), z + (h * (0.72 - 0.28 * math.cos(a))) * u - 0.7 * (1 - u) * abs(math.sin(a))) for a in A] for u in ((0, 1) if not best() else (0, 0.5, 1))]
    q = surf(G, m.but(bias=0.5), 0.5, inner, False, (0, 0, z + 2), wall=trim, walls='st')
    return q.add(tube(np.array(G[-1]), 0.32, on(trim, 1.0), 5)) if fine() else q


def belt(m, w=1.0, d=1.0, z=19.2, h=1.3, buckle=GOLD, gem=None, bias=1.3):
    q = Part().add(loft([(z - h, 0, 5.2 * d + 0.35, 6.05 * w + 0.35, 2.2), (z - h * 0.6, 0, 5.2 * d + 0.7, 6.05 * w + 0.7, 2.2), (z + h * 0.6, 0, 5.2 * d + 0.55, 6.05 * w + 0.55, 2.2), (z + h, 0, 5.2 * d, 6.05 * w, 2.2)] if not far() else [(z - h, 0, 5.2 * d + 0.7, 6.05 * w + 0.7), (z + h, 0, 5.2 * d + 0.5, 6.05 * w + 0.5)], m.but(bias=bias), 26, False, False))
    if fine() and buckle: at, out = spot(q.tree(), 0, z); q.add(plate([(-1.5, -1.5), (1.5, -1.5), (1.5, 1.5), (-1.5, 1.5)], 0.6, on(buckle, bias + 1.0), 0.3).aim(at + out * 0.75, out), plate([(-0.85, -0.85), (0.85, -0.85), (0.85, 0.85), (-0.85, 0.85)], 0.3, on(gem or m.mix(BLACK, 0.4), bias + 1.3)).aim(at + out * 0.95, out))
    return q


def tails(m=NAVY, lining=NAVYDK, trim=GOLD, w=1.0, front=4.5, back=15.5, vent=8.0, flare=4.8, open_=1.12):
    """The coat's skirts: cut away in front, long behind, slit up the back."""
    n = 8 if far() else R(27, 14); r = 2 if far() else R(6, 4); A = np.linspace(open_, tau - open_, n); G = []
    for u in np.linspace(0, 1, r):
        row = []
        for a in A:
            b = abs(a - pi); L = front + (back - front) * ss(2.55, 1.0, b) - (vent * math.exp(-(b / 0.12) ** 2) if not far() else 0); f = 1 + 0.055 * math.sin(a * 9) * u * fine()
            row.append(((5.7 + (flare + 1.2) * u * (0.4 + 0.6 * ss(2.2, 0.8, b))) * f * math.cos(a) - 1.8 * u * u, (6.8 * w + flare * u) * f * math.sin(a), 17.9 - L * u))
        G.append(row)
    G = np.array(G); q = surf(G, m, 0.55, lining, False, (0, 0, 14), wall=on(trim, 0.6), walls='sb')
    if far(): return q
    c = n - 1; last = c * (r - 2)
    q.add(hem(G, 0.3, on(trim, 0.8), out=0.1))
    if best(): q.add(*[tube(G[:, e], 0.3, on(trim, 0.8), 5) for e in (0, -1)])
    return q


def seat(m=HOSE, w=1.0): return loft([(11.6, 0.0, 3.6, 5.6 * w, 2.2), (13.8, 0.0, 4.8, 6.5 * w, 2.2), (16.2, 0, 5.1, 6.3 * w, 2.2), (17.6, 0, 4.6, 5.6 * w, 2.2)][(1 if far() else 0):], m.but(bias=-1.0), 22)


def cape(m, lining, trim, a0=pi - 1.32, a1=pi + 1.32, w=1.0, long=29.0, spread=7.0, blow=(-3.0, 4.0), folds=2.7, seed=0.6, top=35.9, hem_=0.5, deep=1.35):
    """From the shoulders down his back, blown a little to his left; a broad hem."""
    n = 7 if far() else R(22, 12); r = 4 if far() else R(9, 6); G = []
    for u in ([*np.linspace(0, 0.91, r - 1), 1.0] if not far() else np.linspace(0, 1, r)):
        row = []
        for s in np.linspace(0, 1, n):
            a = a0 + (a1 - a0) * s; k = 2 * s - 1; fold = (deep if not far() else 0.8) * math.sin(s * folds * tau + 2.2 * u + seed) * ss(0.05, 0.8, u); drop = u ** 1.04
            row.append((-1.0 + (5.1 + 6.6 * u + fold) * math.cos(a) * (1 + 0.5 * u) + blow[0] * u * u, (9.3 * w + spread * u + 0.5 * fold) * math.sin(a) + blow[1] * u * u, top - long * drop + 0.9 * math.sin(k * 6 + 1) * u - 1.7 * (1 - u) * abs(k) ** 1.6 + 1.6 * u * u * max(0, -k)))
        G.append(row)
    G = np.array(G); q = surf(G, m, 0.6, lining, False, (4, 0, 24), wall=on(trim, 0.4), walls='sb')
    if not far():
        c = n - 1
        for i in range(c * (r - 2), c * (r - 1)): q.m[i] = trim
        q.add(hem(G, hem_, on(trim, 0.8), out=0.1), *[tube(G[:, e], 0.38, on(trim, 0.8), 5) for e in (0, -1)])
    return q


def cord(T, pts, m=GOLD, r=0.42, off=0.9, bias=3.0):
    """A twisted cord laid over the chest through (angle, z) places."""
    if far(): return Part()
    n = R(19, 9); p = smooth_path([spot(T, a, z, off)[0] for a, z in pts], n); return tube(p, [r * (1 + 0.3 * (i % 2)) for i in range(n)], on(m, bias), 5)


def epaulette(m=GOLD, dk=GOLDDK, gem=None, fringe=True, y=9.0, z=33.2, s=1.0):
    """His left's, with a fringe."""
    e = Part()
    if far(): return e.add(ball((0, 0, 0), (4.1 * s, 3.9 * s, 2.2 * s), m, 7, 4)).turn('x', -0.24).move(-0.2, y, z)
    e.add(ball((0, 0, 0), (4.3 * s, 4.0 * s, 2.1 * s), m, 15, 8).warp(lambda x, y, z: (x, y, max(z, -0.5))), band(-0.5, 4.1 * s, 3.8 * s, 0.5, 0.5, on(dk, 0.8), 2, 18), stud((0, 0, 2.0 * s), (0, 0, 1), 0.95, gem or m, 1.6))
    if fringe:
        n = R(13, 8)
        for i in range(n): a = pi / 2 + (i / (n - 1) - 0.5) * 3.7; d = np.array([math.cos(a), math.sin(a), 0]) * s; e.add(tube([d * 4.0 + (0, 0, -0.6), d * 4.6 + (0, 0, -2.0), d * 4.5 + (0, 0, -3.7)], [0.55, 0.60, 0.46], m if i % 2 else dk.mix(m, 0.4), 5, up=(1, 0, 0.01)))
    return e.turn('x', -0.24).move(-0.2, y, z)


# --- Arms and legs --------------------------------------------------------------------------------------------------------

def ruffle(x0, x1, r0, r1, m=LINEN, waves=7, bias=0.8):
    """Lace gathered at a wrist: along x, its edge in waves."""
    if far(): return Part()
    n = waves * (4 if best() else 2); G = [[(x0 + (x1 - x0) * u + 0.25 * u * math.cos(waves * a), (r0 + (r1 - r0) * u) * (1 + 0.10 * u * math.sin(waves * a)) * math.cos(a), (r0 + (r1 - r0) * u) * (1 + 0.10 * u * math.sin(waves * a)) * math.sin(a)) for a in np.arange(n) * tau / n] for u in (0, 1)]
    return surf(G, on(m, bias), 0.25, on(m.mix(Mat(0.5, 0.52, 0.66), 0.35), bias), True, ((x0 + x1) / 2, 0, 0))


def upper(m=NAVY, trim=None, puff=1.0):
    q = limb([(-1.1, 0, 0), (1.6, 0, 0.2), (UPPER / 2, 0, 0.3), (UPPER, 0, 0), (UPPER + 1.4, 0, -0.4)], [2.9 * puff, 3.6 * puff, 3.3, 2.9, 1.7], m)
    if trim and fine(): q.add(hoop((0.5, 0, 0), (1, 0, 0), 3.65 * puff, 0.32, on(trim, 0.8), 14, 4))
    return q


def fore(m=NAVY, cuff=NAVYLT, trim=GOLD, lace=LINEN, big=1.0):
    q = limb([(-1.2, 0, -0.2), (0.6, 0, 0.1), (FORE / 2, 0, 0.1), (FORE - 0.4, 0, 0)], [2.2, 2.95, 2.7, 2.3], m); d = (1, 0, 0); w = (FORE, 0, 0)
    if far(): return q.add(lathe([(-4.4, 3.8 * big), (-0.6, 3.3 * big)], cuff.but(bias=0.8), 14, True, True, 5).aim(w, d))
    q.add(lathe([(-4.9, 2.7), (-4.6, 3.85 * big), (-4.0, 4.0 * big), (-0.7, 3.3 * big), (-0.5, 2.5)], cuff.but(bias=0.8), 14, False, False).aim(w, d), hoop((FORE - 4.6, 0, 0), d, 3.95 * big, 0.32, on(trim, 1.4), 16, 5))
    if best(): q.add(*[stud((FORE - 1.6 - 1.3 * i, 0, 3.55 * big + 0.12 * i), (0.1, 0, 1), 0.52, trim, 2.0, (1, 0, 0)) for i in range(2)])
    return q.add(ruffle(FORE - 0.6, FORE + 1.7, 2.4, 3.5, lace)) if lace else q


def glove(q, m): return q.paint(lambda c, w: m.mix(Mat(0.62, 0.62, 0.74), 0.35) if w.rgb == W.HIDE2.rgb else m)
def fist(m=GLOVE): return ball((0.3, 0, 0), (2.4, 2.2, 2.6), m, 14, 8) if far() else glove(W.fist().mirror().scale(0.84), m)  # (his right)
def palm(m=GLOVE): return ball((0.8, 0, 0), (3.4, 2.2, 1.2), m, 14, 8) if far() else glove(W.palm().mirror().scale(0.78), m)  # (his left)


def thigh(m=HOSE, trim=None):
    q = limb([(-1.0, 0, 0), (THIGH / 2, 0, 0.4), (THIGH, 0, 0), (THIGH + 2.2, 0, -0.2)], [3.6, 4.0, 3.35, 1.7], m, 12, 7)
    return q.add(hoop((THIGH - 0.6, 0, 0.1), (1, 0, 0), 3.5, 0.42, on(trim, 0.8), 14, 5)) if trim and fine() else q


def boot(trim=GOLD, m=BOOT, turn=None):
    """A tall boot's leg, its top turned over."""
    q = limb([(1.0, 0, 0), (2.4, 0, 0), (SHIN / 2 + 1, 0, -0.4), (SHIN + 0.4, 0, 0)], [3.0, 3.15, 3.05, 2.2], m, 12, 6); t = turn or m.mix(NAVYLT, 0.55)
    if far(): return q.add(lathe([(0.7, 3.9), (3.0, 3.6)], t.but(bias=0.6), 14, True, True, 5))
    q.add(lathe([(1.2, 3.1), (0.8, 3.72), (3.2, 3.62), (3.7, 3.0)], t.but(bias=0.6), 14, False, False), hoop((0.9, 0, 0), (1, 0, 0), 3.72, 0.27, on(trim, 1.2), 16, 5))
    return q.add(stud((1.9, 0, 3.8), (-0.1, 0, 1), 0.72, trim, 1.8, (1, 0, 0))) if best() else q


def stocking(m=LINEN, garter=GOLD):
    """A stockinged calf, a ribbon tied below the knee."""
    q = limb([(-0.4, 0, 0), (2.6, 0, -0.6), (SHIN / 2 + 1, 0, -0.5), (SHIN + 0.4, 0, 0)], [2.9, 3.05, 2.6, 1.75], m, 12, 6)
    if fine(): q.add(hoop((0.4, 0, 0), (1, 0, 0), 3.2, 0.5, on(garter, 0.9), 14, 5)); q.add(*[ball((0.6 + 0.4 * abs(k), 2.3 + 0.2 * k, 2.4 - k), (0.5, 0.8, 0.8), on(garter, 1.4), 7, 4) for k in (-0.8, 0.8)])
    return q


def shoe(m=BOOT, buckle=GOLD, ankle=None, sole=Mat(0.17, 0.12, 0.12, 0.3), curl=False, heel=CRIMSON):
    """At the ankle: a pointed shoe with a heel; `curl`: its toe rolled up."""
    p = [(-3.5, 1.5, 4.8, 2.1), (-2.8, 1.6, 5.0, 2.3), (-1.6, 1.1, 4.3, 2.15), (-0.3, 0.1, 3.0, 1.95), (1.2, -0.7, 2.1, 1.85), (3.0, -0.7, 1.95, 1.8)]
    if far(): return loft([(-4.0, *p[0][1:]), (-2.0, *p[2][1:]), (2.6, *p[5][1:])], m, 15, True, True)
    q = loft([(z, x, a, b, 2.3) for z, x, a, b in p], m, 15, False, True).warp(lambda x, y, z: (x, y * (1 - 0.055 * max(0, x - 2)), z)); q.add(loft([(-4.1, 1.5, 4.9, 2.15, 2.3), (-3.4, 1.5, 5.0, 2.3, 2.3)], sole, 15, True, False).warp(lambda x, y, z: (x, y * (1 - 0.055 * max(0, x - 2)), z)))
    if ankle: q.paint(lambda c, w: ankle.but(bias=-5.0) if c[2] > 0.4 and w is m else w)
    else: q.paint(lambda c, w: w.but(bias=-5.0) if c[2] > 0.4 and w is m else w)
    if curl: q.add(tube(smooth_path([(4.6, 0, -2.9), (7.0, 0, -2.5), (8.4, 0, -0.9), (7.6, 0, 0.7), (6.5, 0, 0.1)], R(9, 5)), np.linspace(1.35, 0.55, R(9, 5)), m, 8, up=(0, 1, 0)), ball((6.4, 0, -0.1), 0.95, on(GOLD, 0.6), 8, 5))
    else: q.add(box((-2.1, 0, -3.5), (1.3, 1.75, 0.65), heel, 0.2))
    if buckle and fine(): q.add(hoop((2.3, 0, -0.75), (0.55, 0, 1), 1.0, 0.27, on(buckle, 1.4), 4, 4), box((2.0, 0, -0.95), (0.7, 1.9, 0.3), on(m.mix(NAVYLT, 0.4), 0.8)).turn('y', 0))
    return q


# --- Heads ----------------------------------------------------------------------------------------------------------------

NECK = (0.9, 0, 41.0)
def set_head(q, look=-0.34, s=1.0, at=NECK): return q.scale(s).turn('y', look).move(*at)


class Visage:
    """A mask looking along x, its middle at the eyes' height: its porcelain (as far up as `top`: a hat sits there), and a place on it."""
    def __init__(s, m=PORCELAIN, beak=1.6, chin=1.0, cheek=1.0, brow=1.0, bias=0.6, top=3.5):
        s.m = m; b = beak; f = lambda v: v / Q.k
        if far():
            q = ball((0.9, 0, -0.2), (4.7, 4.3, 5.7), m.but(bias=bias), 24, 14); keep = [i for i, k in enumerate(q.f) if q.v[list(k)][:, 0].mean() > 0.6 and q.v[list(k)][:, 2].mean() < top]; q.f = [q.f[i] for i in keep]; q.m = [q.m[i] for i in keep]
            s.tree = q.tree(); s.q = q.add(lathe([(0, 1.3), (3.0 + b, 0.05)], m.but(bias=bias + 0.6), 11, False, True, 4).aim((4.6, 0, 0.6), (1, 0, -0.42))); return
        q = ball((0.9, 0, -0.2), (4.7, 4.3, 5.7), m, f(24), f(14)); q.warp(lambda x, y, z: (x, y * (1 - 0.055 * max(0, -0.8 - z)), z))
        parts = [tube(smooth_path([(4.9, 0, 2.1), (6.2 + 0.30 * b, 0, 0.6), (7.0 + 0.72 * b, 0, -0.9 - 0.30 * b), (7.1 + b, 0, -1.9 - 0.62 * b)], 9), np.interp(np.linspace(0, 1, 9), [0, 0.35, 0.7, 1], [0.6, 1.0, 0.85, 0.32]), m, f(9)), ball((4.5, 0, -4.4), (1.2, 1.5 * chin, 1.15 * chin), m, f(12), f(8))]
        for k in (-1, 1): parts += [ball((4.4, k * 2.5, -1.7), (1.3 * cheek, 1.6, 1.25), m, f(12), f(8)), tube([(5.4, k * 0.6, 2.3), (5.0, k * 2.1, 2.9), (3.6, k * 3.6, 2.5)], 0.68 * brow, m, f(8))]
        q.add(*parts); q.mod(('REMESH', dict(mode='VOXEL', voxel_size=0.36)), ('SMOOTH', dict(factor=0.6, iterations=3)), ('DECIMATE', dict(ratio=0.075 * Q.k ** 1.3)))
        keep = [i for i, k in enumerate(q.f) if q.v[list(k)][:, 0].mean() > 1.0 and q.v[list(k)][:, 2].mean() < top]; q.f = [q.f[i] for i in keep]; q.m = [m.but(bias=bias)] * len(keep); s.tree = q.tree(); s.q = Part().add(q)
    def at(s, y, z, o=0.1): return touch(s.tree, (40, y, z), (0, y * 0.9, z))[0] + np.array([o, 0, 0])
    def line(s, pts, r, m, o=0.12, n=5, bias=2.0, sides_=(-1, 1)):
        """A line drawn on it through (y, z) places, on both its sides."""
        if fine():
            for k in sides_: s.q.add(tube([s.at(k * y, z, o) for y, z in pts], r, on(m, bias), n))
        return s
    def eyes(s, m=BLACK, light=None, y=2.0, z=0.75, w=1.0, h=1.0, rim=None, e=((-1.55, -0.15), (-0.4, -0.78), (0.9, -0.55), (1.75, 0.55), (0.3, 0.75), (-0.9, 0.5))):
        """Two hollow eyes slanting up; `light`: a light in them."""
        for k in (-1, 1):
            o = [(k * a * w, b * h) for a, b in e]; o = o if k > 0 else o[::-1]; p, out = touch(s.tree, (40, k * y, z), (0, k * y * 0.9, z)); out = (out[0], out[1] * 0.7, 0)
            if far(): s.q.add(plate([(a * 1.25, b * 1.35) for a, b in o], 0.3, on(m.mix(light, 0.25) if light else m, 2.4)).drop(lambda c: c[0] < -0.05).aim(p + (0.3, 0, 0), out)); continue
            s.q.add(plate([(a * 1.12, b * 1.2) for a, b in o], 0.3, on(m, 1.7)).aim(p + (0.15, 0, 0), out))
            if light: s.q.add(plate([(a * 0.52, b * 0.34) for a, b in o], 0.3, on(light, 2.3)).aim(p + (0.4, 0, 0), out))
            if rim and best(): P = np.array([(0, a * 1.2, b * 1.32) for a, b in o]); s.q.add(tube(np.array(Part(P, [], []).aim(p + (0.22, 0, 0), out).v), 0.17, on(rim, 2.1), 4, closed=True, up=out))
        return s
    def edge(s, m, r=0.34):
        """A rim round it."""
        if fine(): s.q.add(tube([(1.15, 4.42 * math.cos(t) * (1 - 0.05 * max(0, -math.sin(t) * 5.6 - 0.8)), 5.75 * math.sin(t) - 0.2) for t in np.linspace(-pi - 0.68, 0.68, R(20, 10))], r, on(m, 0.9), 5, up=(1, 0, 0)))
        return s


def hair(m=HAIR, ribbon=None, queue=True, lt=NAVYLT):
    """Dark hair, tied behind with a ribbon."""
    q = Part().add(ball((-0.7, 0, 0.3), (5.0, 4.75, 5.7), m, 18, 11)).drop(lambda c: c[2] > 4.0)
    if far() or not queue: return q
    k = R(8, 5); q.add(tube(smooth_path([(-4.6, 0, -1.2), (-7.4, 0, -1.8), (-8.8, 0.4, -5.6), (-9.6, 0.8, -9.6)], k), np.interp(np.linspace(0, 1, k), [0, 0.3, 0.65, 1], [1.1, 1.65, 1.35, 0.12]), m.mix(lt, 0.3), 8))
    for s in (-1, 1): q.add(limb([(1.6, s * 4.6, 1.4), (0.8, s * 5.2, -1.2), (-0.6, s * 4.9, -3.6)], [0.5, 1.15, 0.35], m.mix(lt, 0.35), 7, 6))  # (a lock by each ear)
    if ribbon:
        q.add(ball((-6.2, 0, -1.4), (1.0, 1.3, 1.3), on(ribbon, 0.6), 8, 5))
        for s in (-1, 1): q.add(plate([(s * a, b) for a, b in ((0.3, 0.4), (3.0, 1.9), (3.5, -0.3), (0.3, -0.4))][::-s], 0.5, ribbon).move(-6.4, 0, -1.2))
    return q


def wide_hat(m=NAVY, band_=SILVER, trim=SILVER, r=11.6, tall=6.0, pin=None, front=0.15, under=NAVYDK, bias=0.0):
    """A cavalier's hat on the crown of the head; `pin`: its brim turned up against the crown at an angle, how wide, how far."""
    n = 10 if far() else sides(34, 10); A = np.arange(n) * tau / n
    def ring(rad, z, w, t=0.0):
        p = []
        for a in A:
            c = max(0, math.cos(a)); k = 0 if pin is None else pin[2] * w * math.exp(-(wrap(a - pin[0]) / pin[1]) ** 2); rr = rad * (1 - front * c * w); rr = rr * (1 - k) + (6.4 + 0.06 * rad) * k
            up = z + w * (2.6 * c * c + 0.9 * math.cos(2 * a + 0.7) + 0.5 * math.sin(3 * a)) + k * (rad - 5.6) * 0.92; p.append((-0.25 + (rr - t * k) * math.cos(a), (rr - t * k) * math.sin(a), up + t * (1 - k)))
        return np.array(p)
    lo = [ring(5.3, 2.5, 0, -0.3), ring(r * 0.78, 2.3, 0.6, -0.3), ring(r, 2.2, 1, -0.3)]; hi = [ring(r, 2.2, 1, 0.3), ring(r * 0.78, 2.4, 0.6, 0.35)]
    top = [ring(5.75, 3.2, 0), ring(5.45, 2.6 + tall * 0.55, 0), ring(4.9, 2.6 + tall * 0.92, 0), ring(3.9, 2.9 + tall, 0), ring(1.6, 2.4 + tall, 0)]
    if far(): lo, hi, top = [lo[0], lo[2]], [hi[0]], [top[0], top[2], top[4]]
    q = skin(lo + hi + top, m.but(bias=bias), False, True); k = n * (len(lo) - 1)
    for i in range(k): q.m[i] = under.but(bias=bias)
    if far(): return q.add(skin([ring(6.1, 3.1, 0), ring(5.9, 5.0, 0)], on(band_, 0.8), False, False))
    q.add(tube((lo[-1] + hi[0]) / 2, 0.42, on(trim, 0.7), 5, closed=True), skin([ring(5.9, 3.0, 0), ring(6.1, 3.5, 0), ring(6.0, 4.9, 0), ring(5.7, 5.3, 0)], on(band_, 0.8), False, False)); return q


def feather(path, wide, m, light=None, n=10, curl=1.0, thick=0.35):
    """An ostrich plume along a path: a soft vane with curled fronds either side of its quill, the tip rolled over."""
    k = R(9, 5); P = smooth_path(path, 60); L = np.linalg.norm(np.diff(P, axis=0), axis=1).sum(); light = light or m.mix(Mat(1, 1, 1), 0.35)
    def frame(u):
        i = min(58, int(u * 59)); d = P[i + 1] - P[i]; d /= np.linalg.norm(d); s = np.cross((0, 0, 1), d); s /= max(1e-6, np.linalg.norm(s)); return P[i], d, s, np.cross(d, s)
    W_ = lambda u: wide * math.sin(pi * min(1, 0.10 + 0.86 * u ** 0.85)) ** 0.75; us = np.linspace(0, 1, 5 if far() else k); G = []
    q = sweep(smooth_path(path, len(us)), [max(0.12, W_(u) * (0.74 if not far() else 0.9)) for u in us], [max(0.1, W_(u) * thick) for u in us], m, 9 if not far() else 11, up=(0, 0, 1))
    if far(): return q
    N = R(n, 6)
    for i in range(N):
        u = 0.06 + 0.90 * i / (N - 1); p, d, s, w = frame(u); a = W_(u)
        for e in (-1, 1):
            o = s * e; tip = p + o * a * 1.15 + d * a * 0.85 - np.array([0, 0, 0.42 * a * curl]); q.add(thin_leaf([p + w * 0.15, p + o * a * 0.70 + d * a * 0.25 + w * a * 0.20, tip], a * 0.62, m if (i + (e > 0)) % 2 else m.mix(light, 0.5)))
    return q.add(tube([frame(u)[0] + frame(u)[3] * W_(u) * thick * 0.95 for u in np.linspace(0, 0.96, k)], np.linspace(0.32, 0.10, k), on(light, 1.0), 4))


def thin_leaf(path, r, m):
    k = 5 if best() else 4; P = smooth_path(path, k); return tube(P, r * np.array([0.5, 1.0, 0.95, 0.62, 0.06] if k == 5 else [0.6, 1.0, 0.75, 0.06]), m, 5 if best() else 4, flat=0.42, up=(0.01, 0.01, 1), least=4)


def cloth_from(base, tip):
    """How far along from `base` to `tip` a corner is: a plume's or a horn's own weight."""
    b, t = np.asarray(base, float), np.asarray(tip, float); L = np.linalg.norm(t - b); return lambda x, y, z: min(1.0, np.linalg.norm(np.array([x, y, z]) - b) / L)


def placed(p, how): return how(Part([p], [], [])).v[0]


# --- Swords ---------------------------------------------------------------------------------------------------------------

def edged(X, wide, m=STEEL, thick=0.42, bend=None, light=EDGE, ridge=True):
    """A blade along x: diamond-shaped, `wide` its half width at each X, `bend(x)` how far it curves up; a bright line down its ridge."""
    b = bend or (lambda x: 0.0); q = skin([np.array([(x, 0, b(x) + k), (x, -k * thick, b(x)), (x, 0, b(x) - k), (x, k * thick, b(x))]) for x, k in zip(X, wide)], m, True, True)
    if ridge and fine():
        for s in (-1, 1): q.add(tube([(x, s * (thick * k + 0.04), b(x)) for x, k in zip(X, wide)], 0.13, on(light, 0.9), 4))
    return q


def hilt(m=GOLD, dk=GOLDDK, grip=BOOT, long=1.0, gem=None):
    """A grip and its pommel."""
    if far(): return Part().add(lathe([(-4.6 * long, 1.3), (2.6, 0.9)], m, 11, True, True, 4))
    q = Part().add(lathe([(-5.3 * long, 0.8), (-4.8 * long, 1.35), (-3.8 * long, 1.35), (-3.3 * long, 0.75)], m, 10), tube([(x, 0, 0) for x in np.linspace(-3.4 * long, 3.0, 5)], 0.8, grip, 7))
    return q.add(ball((-5.3 * long, 0, 0), 0.7, on(gem, 0.8), 7, 5)) if gem else q


def bow(m, y=0, z=-1, r=0.38, far_=3.9):
    """A knuckle bow from the guard to the pommel."""
    if far(): return Part()
    return tube(smooth_path([(3.0, y * 1.6, z * 2.6), (0.8, y * 2.4, z * far_), (-2.4, y * 1.6, z * (far_ - 0.6)), (-4.5, 0, z * 0.9)], R(9, 5)), r, m, 6, up=(0, 1, 0) if y == 0 else (0, 0, 1))


def tassel(at, m, long=5.0, trim=GOLD):
    if far(): return Part()
    at = np.asarray(at, float); return Part().add(tube([at, at + (-0.6, 0.6, -1.8), at + (-0.9, 1.2, -3.0)], 0.24, on(trim, 0.6), 4, up=(1, 0, 0)), lathe([(0, 0.5), (0.5, 0.95), (1.0, 0.75), (long, 1.25), (long + 0.2, 0.4)], m, 8).aim(at + (-0.9, 1.2, -3.0), (-0.12, 0.10, -1), (1, 0, 0)))


def foil(long):
    """The Fencer's: a cup guard, a needle of a blade, a button on its point."""
    X = np.array([4.0, long * 0.5, long * 0.86, long - 1.2]); q = edged(X, [0.85, 0.66, 0.46, 0.30], STEEL, 0.55); q.add(hilt(), ball((long - 0.6, 0, 0), 0.72, on(SILVER, 0.4), 8, 5))
    if far(): return q.add(lathe([(2.4, 3.3), (4.2, 1.2)], GOLD, 14, True, True, 6))
    q.add(lathe([(2.0, 3.5), (2.7, 3.45), (3.6, 2.4), (4.1, 0.8)], on(GOLD, 0.6), 16, False, True), lathe([(3.3, 1.2), (2.8, 2.5), (2.0, 3.5)], GOLDDK, 16, False, False), hoop((2.0, 0, 0), (1, 0, 0), 3.5, 0.32, on(GOLD, 0.9), 18, 5), bow(GOLD))
    return q.add(tube([(2.2, -5.0, 0), (2.5, -2.6, 0), (2.5, 2.6, 0), (2.2, 5.0, 0)], [0.42, 0.5, 0.5, 0.42], on(GOLD, 0.5), 6), *[ball((2.2, y, 0), 0.78, GOLD, 8, 5) for y in (-5.1, 5.1)])


# --- What only one of them has ----------------------------------------------------------------------------------------------

def sabre(long):
    """The Blade Dancer's: a slim curved blade, a shell and a bow, a tassel."""
    bend = lambda x: 0.0016 * max(0, x - 4) ** 2; X = np.array([3.4, 14, 26, 36, long * 0.93, long]) if not far() else np.array([3.4, 24, long]); q = edged(X, np.interp(X, [3, 30, long * 0.93, long], [1.15, 1.35, 0.95, 0.05]), STEEL, 0.34, bend); q.add(hilt(gem=RUBY))
    if far(): return q.add(lathe([(2.2, 2.8), (3.6, 1.2)], GOLD, 14, True, True, 5))
    q.add(lathe([(2.2, 2.7), (2.8, 2.9), (3.5, 1.6), (3.9, 0.7)], on(GOLD, 0.6), 14, False, True), lathe([(3.1, 1.2), (2.4, 2.0), (2.2, 2.7)], GOLDDK, 14, False, False), bow(GOLD), tube([(2.8, 0, 2.0), (2.6, 0, 3.6), (3.4, 0, 4.6)], [0.55, 0.5, 0.6], on(GOLD, 0.5), 6, up=(0, 1, 0)))
    return q.add(tassel((-5.4, 0, -0.2), CRIMSON))


def longsword(long):
    """The Gallant's: a broad bright blade with a fuller, a cross of gold, a ruby in the pommel."""
    X = np.array([3.6, long * 0.45, long * 0.86, long]); q = edged(X, [1.75, 1.6, 1.3, 0.05], STEEL, 0.32, ridge=False); q.add(hilt(long=1.12, gem=RUBY))
    if far(): return q.add(box((3.0, 0, 0), (0.8, 0.8, 4.6), GOLD))
    for s in (-1, 1): q.add(tube([(4, s * 0.52, 0), (long * 0.66, s * 0.46, 0)], [0.30, 0.16], on(STEELDK, 0.7), 4, flat=0.5, up=(0, 1, 0)))
    for e in (-1, 1): q.add(tube([(4, 0, e * 1.72), (long * 0.45, 0, e * 1.58), (long * 0.86, 0, e * 1.28), (long - 0.4, 0, 0)], 0.14, on(EDGE, 0.9), 4, up=(0, 1, 0)))
    q.add(tube([(2.0, 0, -5.4), (3.0, 0, -4.4), (3.1, 0, 0), (3.0, 0, 4.4), (2.0, 0, 5.4)], [0.55, 0.72, 0.95, 0.72, 0.55], on(GOLD, 0.6), 7, up=(0, 1, 0)), *[ball((1.8, 0, z), 0.95, GOLD, 8, 5) for z in (-5.7, 5.7)], hoop((3.0, 0, 0), (0, 1, 0), 1.7, 0.36, on(GOLD, 0.8), 14, 5))
    return q.add(*[stud((3.1, s * 0.8, 0), (0, s, 0), 0.7, RUBY, 1.4) for s in (-1, 1)])


def main_gauche(long):
    """The Parrier's: a parrying dagger, its long guard and a three-cornered sail over the hand."""
    X = np.array([3.4, long * 0.55, long]); q = edged(X, [1.35, 1.05, 0.05], STEEL, 0.36); q.add(hilt())
    if far(): return q.add(box((2.8, 0, 0), (0.6, 4.6, 0.6), GOLD))
    q.add(tube([(3.8, -6.0, 0), (2.9, -3.4, 0), (2.8, 0, 0), (2.9, 3.4, 0), (3.8, 6.0, 0)], [0.45, 0.55, 0.75, 0.55, 0.45], on(GOLD, 0.6), 6), *[ball((4.0, y, 0), 0.8, GOLD, 8, 5) for y in (-6.2, 6.2)])
    G = [[(2.6 - 7.4 * u, k * 4.4 * (1 - u) ** 0.8, 1.5 + 1.9 * math.sin(pi * min(1, 0.25 + 0.72 * u)) - 1.0 * k * k * (1 - u)) for k in (-1, -0.5, 0, 0.5, 1)] for u in np.linspace(0, 1, 6)]
    return q.add(surf(G, on(GOLD, 0.8), 0.4, GOLDDK, False, (-1, 0, -3), wall=GOLD, walls='sb'), *[pip(np.array(G[i][2]) + (0, 0, 0.1), (-0.1, 0, 1), 0.55, RUBY if i == 1 else GOLDDK, 2.0) for i in (1, 3)])


def falchion(long):
    """The Harlequin's two: short, broad toward the point, an S of a guard, a ribbon."""
    X = np.array([3.4, long * 0.5, long * 0.78, long]); q = edged(X, [1.35, 1.75, 2.05, 0.05], STEEL, 0.26, lambda x: 0.0030 * max(0, x - 6) ** 2); q.add(hilt(gem=RUBY))
    if far(): return q.add(box((2.8, 0, 0), (0.7, 0.8, 4.0), GOLD))
    q.add(tube(smooth_path([(5.6, 0, 4.4), (3.6, 0, 4.8), (2.8, 0, 2.4), (2.8, 0, -2.4), (1.6, 0, -4.8), (-0.4, 0, -4.4)], R(13, 7)), 0.55, on(GOLD, 0.6), 7, up=(0, 1, 0)), lathe([(2.0, 2.1), (3.0, 2.2), (3.7, 1.2)], on(GOLD, 0.7), 11, True, True), *[ball(p, 0.95, GOLD, 8, 5) for p in ((6.0, 0, 4.1), (-0.8, 0, -4.1))])
    return q.add(tassel((-5.4, 0, -0.2), CRIMSON, 4.0))


def smallsword(long):
    """The Mummer's: a short blade, a dark hilt."""
    X = np.array([3.4, long * 0.6, long]); q = edged(X, [1.15, 0.85, 0.05], STEEL, 0.45); q.add(hilt(gem=lit(0.80, 0.66, 1.0)))
    if far(): return q.add(lathe([(2.0, 2.8), (3.6, 1.2)], GOLD, 14, True, True, 5))
    return q.add(lathe([(2.0, 2.6), (2.6, 2.9), (3.2, 2.5), (3.8, 0.8)], on(GOLD, 0.6), 13, True, True), bow(GOLD), tube([(2.0, -3.9, 0), (2.6, 0, 0), (2.0, 3.9, 0)], [0.4, 0.55, 0.4], on(GOLD, 0.5), 5))


def knife(long):
    """A throwing dagger, its grip in the hand."""
    BRIGHT = STEEL.mix(Mat(0.95, 0.97, 1.0), 0.45)
    if far(): return edged([-2.0, long * 0.45, long], [0.8, 1.35, 0.05], BRIGHT, 0.5, ridge=False)
    q = edged(np.array([2.6, long * 0.45, long * 0.72, long]), [0.85, 1.55, 1.10, 0.05], BRIGHT, 0.34)
    return q.add(lathe([(1.7, 0.8), (2.3, 1.5), (3.0, 1.35), (3.5, 0.7)], on(GOLD, 0.5), 9), tube([(-3.4, 0, 0), (1.0, 0, 0)], 0.62, BOOT, 6), hoop((-4.2, 0, 0), (0, 1, 0), 0.85, 0.28, GOLD, 9, 4))


def splayed(long, spread=0.45):
    """Three of them fanned out from between his fingers."""
    q = Part()
    for i in (-1, 0, 1): q.add(knife(long).turn('z', i * spread).move(0, i * 0.9, 0.5 * i))
    return q


def rod():
    """The Marshal's baton: ivory wound with a gold thread, a knob at its head, a crown on the knob."""
    IV = Mat(0.85, 0.75, 0.56, 0.45); q = Part()
    if far(): return q.add(lathe([(-4.6, 1.3), (21, 1.3)], IV, 14, True, True, 5), ball((22, 0, 0), 2.8, GOLD, 16, 8))
    q.add(lathe([(-4.2, 1.15), (0, 1.25), (20.0, 1.25)], IV, 11, True, True), ball((-5.0, 0, 0), 1.8, GOLD, 11, 7), ball((22.0, 0, 0), 2.7, GOLD, 15, 9))
    if best(): u = np.linspace(0, 1, 60); q.add(tube([(3.6 + 14.6 * k, 1.38 * math.cos(k * 5 * tau), 1.38 * math.sin(k * 5 * tau)) for k in u], 0.28, on(GOLD, 0.9), 4, up=(1, 0, 0)))
    for x, r in ((-3.2, 1.6), (2.9, 1.55), (18.6, 1.6)): q.add(hoop((x, 0, 0), (1, 0, 0), r, 0.42, on(GOLD, 0.7), 12, 5))
    return q.add(hoop((22.0, 0, 0), (1, 0, 0), 2.72, 0.32, on(GOLDDK, 0.8), 16, 5), stud((24.4, 0, 0), (1, 0, 0), 0.95, RUBY, 1.0), *[pip((22.0 + 1.9, 1.9 * math.cos(a), 1.9 * math.sin(a)), (0.7, 0.7 * math.cos(a), 0.7 * math.sin(a)), 0.45, GOLDDK, 1.0) for a in np.arange(6) * tau / 6])


def buckler(r=7.5):
    """Facing +x, its grip at 0: a dished round of gilt bronze, a sun embossed on it, studs round the rim. And the three cracks across it."""
    BR = Mat(0.72, 0.50, 0.17, 0.75)
    if far(): q = lathe([(1.0, r), (1.6, r), (3.4, r * 0.5), (5.0, 0.6)], GOLD, 26, True, True); return q, [plate([(-0.5, -r * 0.8), (0.5, -r * 0.8), (0.8, 0), (0.4, r * 0.8), (-0.6, r * 0.8), (-0.3, 0)], 0.3, on(BLACK, 3.0 + i)).turn('x', 0.5 + 1.1 * i).move(3.6 + 0.2 * i) for i in range(3)]
    q = lathe([(0.9, r - 0.5), (0.8, r), (1.6, r + 0.2), (2.0, r - 0.3), (1.9, r - 1.0), (2.7, r * 0.62), (3.2, r * 0.36), (3.5, r * 0.33), (4.7, r * 0.22), (5.2, r * 0.07)], BR, 26, False, True); q.add(lathe([(2.4, r * 0.4), (1.5, r * 0.75), (0.9, r - 0.5)], LEATHER, 26, True, False)); T = q.tree(); n = 12
    q.paint(lambda c, w: GOLD if math.hypot(c[1], c[2]) > r - 0.95 or math.hypot(c[1], c[2]) < r * 0.34 else w)
    P = lambda a, k, o=0.0: touch(T, (40, k * math.cos(a), k * math.sin(a)), (0, k * math.cos(a), k * math.sin(a)))[0] + np.array([o, 0, 0])
    for i in range(n):  # the sun's rays, straight ones and waved ones
        a = tau * i / n; l = r * (0.84 if i % 2 == 0 else 0.68); w = 0.150 if i % 2 == 0 else 0.115; k0 = r * 0.38; v = [P(a - w, k0, 0.05), P(a, l, 0.10), P(a + w, k0, 0.05), P(a, (k0 + l) / 2, 0.75)]
        q.add(orient(Part(v, [(0, 1, 3), (1, 2, 3)], on(GOLD, 0.9)), lambda c: (1, 0, 0)))
    if best(): q.add(*[pip(P(tau * (i + 0.5) / 16, r - 0.35, 0.1), (1, 0, 0), 0.42, GOLDDK, 1.2) for i in range(16)])
    q.add(hoop((3.3, 0, 0), (1, 0, 0), r * 0.36, 0.3, on(GOLDDK, 1.0), 16, 5), ball((5.0, 0, 0), (0.7, 0.9, 0.9), on(RUBY, 1.0), 9, 5))
    cr = []
    for pts in ([(0.2, 1.0), (0.45, 0.72), (0.2, 0.52), (0.5, 0.30)], [(2.5, 1.0), (2.2, 0.74), (2.6, 0.55), (2.1, 0.34)], [(4.4, 1.0), (4.75, 0.72), (4.4, 0.50), (4.9, 0.12), (1.2, 0.25), (1.0, 0.6), (1.35, 0.98)]):
        L = np.array([P(a, k * r, 0.35) for a, k in pts]); L[:, 0] += 0.25; c = tube(L, 0.42 * np.interp(np.linspace(0, 1, len(L)), [0, 0.5, 1], [1.3, 1, 0.3]), on(BLACK, 3.2), 4, up=(1, 0, 0), flat=0.5)
        for a, k in pts[1:-1]: c.add(tube([P(a, k * r, 0.5), P(a + 0.28, k * r * 1.14, 0.5)], [0.3, 0.05], on(BLACK, 3.2), 4, up=(1, 0, 0), flat=0.5))
        cr.append(c)
    return q, cr


def pauldron(m, trim, y=10.4, z=33.6, s=1.0, plates=3):
    """His left's: lames of plate over the shoulder, each edged."""
    q = Part()
    if far(): return q.add(ball((0, 0, 0), (4.6 * s, 4.3 * s, 3.0 * s), m, 7, 4)).turn('x', -0.35).move(-0.2, y, z)
    for i in range(plates):
        a = (4.9 - 0.1 * i) * s; G = [[(a * math.cos(t) * (0.35 + 0.65 * math.sin(u)), (1.35 * i + 4.2 * math.sin(u) * max(0, math.sin(t)) ** 0.8 * 0.9) * s - 0.6, (3.1 * math.cos(u) - 1.55 * i) * s) for t in np.linspace(-0.15, pi + 0.15, R(13, 7))] for u in np.linspace(0.35, 1.45, 4)]
        q.add(surf(G, m.but(bias=-0.4 * i), 0.5, None, False, (0, -3, -4), wall=trim), tube(np.array(G[-1]), 0.34, on(trim, 0.8 - 0.4 * i), 5))
    return q.add(stud((0, -0.4, 3.0 * s), (0, 0.1, 1), 1.0, trim, 1.2)).turn('x', -0.30).move(-0.2, y, z)


def cocked(m, trim, corners, reach, high, low=0.0, r=5.8, z=2.4, wide=0.62, inner=NAVYDK, crown=7.0, lean=0.9, p=1.0):
    """A hat with its brim cocked up between its `corners` (angles), each reaching out `reach`."""
    n = 14 if far() else sides(48, 20); A = np.arange(n) * tau / n; c = np.array([max(math.exp(-(abs(wrap(a - k)) / wide) ** 2) for k in corners) for a in A]); us = (0, 1) if far() else (0, 0.35, 0.7, 1); G = []
    for u in us: G.append([(-0.1 + (r + u * (lean + reach * k ** 1.3)) * math.cos(a), (r + u * (lean + reach * k ** 1.3)) * math.sin(a), z + u ** p * high * (1 - k) + low * u * k) for a, k in zip(A, c)])
    q = Part().add(loft([(z - 0.6, -0.5, r - 0.6, r - 0.6), (z + crown * 0.5, -0.6, r * 0.90, r * 0.90), (z + crown * 0.86, -0.7, r * 0.72, r * 0.72), (z + crown, -0.7, r * 0.36, r * 0.36)] if not far() else [(z, -0.5, r - 0.4, r - 0.4), (z + crown, -0.7, r * 0.5, r * 0.5)], m.mix(inner, 0.35), 18, True, True))
    q.add(surf(G, m, 0.5, inner, True, [(-0.5, 0, z + 1.0 * u) for u in us], wall=trim))
    if far():
        return q
    q.add(tube(np.array(G[-1]), 0.46, on(trim, 0.7), 5, closed=True)); q.rim = np.array(G[-1]); q.G = np.array(G); q.A = A
    return q


def cockade(at, out, m, trim=GOLD, r=1.7):
    if far(): return ball(at, r * 0.8, on(m, 1.6), 9, 5)
    q = Part().add(lathe([(-0.2, r), (0.3, r * 0.92), (0.45, r * 0.55), (0.25, r * 0.3)], on(m, 1.8), 14, False, True).aim(at, out), stud(np.asarray(at) + np.asarray(out) * 0.25, out, r * 0.36, trim, 2.4))
    return q


def wig(m=Mat(0.60, 0.60, 0.72, 0.15), ribbon=BOOT):
    """A powdered wig: two rolls over each ear, a black bow behind."""
    q = Part().add(ball((-0.7, 0, 0.5), (5.05, 4.8, 5.7), m, 18, 11)).drop(lambda c: c[2] > 4.0); dk = m.mix(NAVYLT, 0.35)
    if far(): return q
    for s in (-1, 1):
        for i in range(2): q.add(tube([(-3.4, s * (4.9 + 0.2 * i), -0.6 - 2.3 * i), (2.0 - 0.6 * i, s * (4.9 + 0.2 * i), -0.4 - 2.3 * i)], 1.15, m, 9), hoop((2.0 - 0.6 * i, s * (4.9 + 0.2 * i), -0.4 - 2.3 * i), (1, 0, 0), 0.62, 0.22, on(dk, 0.6), 9, 4))
    k = R(7, 5); q.add(tube(smooth_path([(-4.6, 0, -1.6), (-7.2, 0, -2.6), (-8.4, 0, -6.4), (-8.8, 0, -9.6)], k), np.interp(np.linspace(0, 1, k), [0, 0.3, 0.8, 1], [1.2, 1.7, 1.5, 0.3]), m, 8), ball((-6.6, 0, -2.0), (1.1, 1.3, 1.3), on(ribbon, 0.6), 8, 5))
    for s in (-1, 1): q.add(plate([(s * a, b) for a, b in ((0.3, 0.4), (3.2, 1.9), (3.6, -0.6), (0.3, -0.5))][::-s], 0.5, ribbon).move(-6.8, 0, -1.8))
    return q


def moustache(v, m, w=3.4, up=1.0, goatee=True):
    """Waxed and curled up at its ends; a pointed beard."""
    if far(): return v
    for s in (-1, 1): v.q.add(tube(smooth_path([v.at(s * 0.25, -2.55, 0.35), v.at(s * 1.5, -2.95, 0.55), v.at(s * w * 0.88, -2.5, 0.6), v.at(s * w * 1.02, -1.2 * up, 0.55)], R(8, 5)), np.interp(np.linspace(0, 1, R(8, 5)), [0, 0.35, 0.8, 1], [0.35, 0.72, 0.36, 0.08]), on(m, 2.2), 6))
    if goatee: v.q.add(tube([v.at(0, -4.2, 0.2), v.at(0, -5.0, 0.5) + (0.1, 0, -0.4), v.at(0, -5.2, 0.4) + (0.2, 0, -2.2)], [0.5, 0.75, 0.08], on(m, 1.6), 6, up=(1, 0, 0)))
    return v


# --- The courtiers --------------------------------------------------------------------------------------------------------

def hatted(h, hat, pl, root, tip, more=-0.06):
    """The head with its hat on, a little back, and the plume on the hat with its weight."""
    tilt = lambda p: set_head(p.turn('y', more)); set_head(h); h.add(tilt(hat)); return h, (tilt(pl), None, cloth_from(placed(root, tilt), placed(tip, tilt)))


def fencer():
    """The Fencer: a page of the fencing school. A wide hat pinned up at one side under a white plume, a half cape off his left shoulder, a
    silver plastron, the foil."""
    b = trunk(); T = b.tree(); q = Part().add(b); QUILT = Mat(0.66, 0.70, 0.84, 0.35)
    q.add(plastron(T, QUILT, SILVER), lapels(T, NAVYLT, SILVER), jabot(), collar(NAVY, SILVER.mix(NAVYDK, 0.5), SILVER), belt(LEATHER.mix(BOOT, 0.4), buckle=SILVER))
    if best(): q.add(*[tube([spot(T, a, z, 0.85)[0] for a, z in ((-w, 21.4 + 2.7 * i), (-w / 2, 20.6 + 2.7 * i), (0, 20.0 + 2.7 * i), (w / 2, 20.6 + 2.7 * i), (w, 21.4 + 2.7 * i))], 0.17, on(NAVYLT, 1.9), 4) for i, w in enumerate((0.36, 0.42, 0.50, 0.58))])
    q.add(buttons(T, [(0, z) for z in (20.4, 23.1, 25.8, 28.5)], 0.62, GOLD, 0.75, 2.8))
    q.add(cord(T, [(0.95, 33.6), (0.45, 32.4), (-0.1, 29.6), (-0.8, 25.4), (-1.5, 23.0), (-2.2, 23.6)], GOLD))
    v = Visage().eyes(light=lit(0.55, 0.72, 1.0)).edge(SILVER); v.line([(0.7, 2.2), (1.9, 3.0), (3.2, 3.2), (4.0, 2.6)], [0.22, 0.42, 0.34, 0.1], SILVER, 0.25, 5, 2.4).line([(1.5, -1.0), (2.1, -2.2), (3.0, -2.6), (3.2, -1.6)], [0.1, 0.22, 0.22, 0.08], SILVER).line([(0, -3.55), (1.0, -3.4), (1.9, -2.9)], [0.22, 0.2, 0.06], BLACK)
    hat = wide_hat(pin=(1.45, 0.85, 0.80)); root = (-1.2, 6.3, 4.8); path = [root, (-4.4, 7.4, 8.6), (-9.6, 7.0, 10.6), (-15.0, 5.4, 8.6), (-17.6, 4.4, 4.8)]; pl = feather(path, 3.1, Mat(0.93, 0.95, 1.0, 0.12), Mat(1, 1, 1))
    hat.add(cockade((-0.8, 7.0, 5.2), (0, 1, 0.2), MULBERRY)); h, plume = hatted(Part().add(hair(ribbon=MULBERRY), v.q), hat, pl, root, path[-1])
    cp = cape(MULBERRY, MULBERRYDK, GOLD, 1.62, 3.80, 1.02, 25.0, 4.0, (-3.4, 2.6), 1.9, 0.4)
    if fine(): cp.add(ball((2.2, 7.2, 34.4), (1.2, 1.3, 1.1), on(GOLD, 2.4), 9, 6))
    return dict(hips=seat(), body=q, tails=(tails(NAVY, SILVER.mix(NAVYDK, 0.62), SILVER), None, hang(17.8, 1.0)), cape=(cp, None, hang(35.4, 9.0)), head=h, plume=plume,
                upper=upper(NAVY, SILVER), fore=fore(NAVY, NAVYLT, SILVER), fist=fist(), palm=palm(), thigh=thigh(), shin=boot(SILVER), foot=shoe(BOOT, None), blade=foil(1.6 * UNIT))


def blade_dancer():
    """The Blade Dancer: a crimson scarf over her hair, hung with coins, its tails flying; a crimson cape, slashed sleeves, a sash of coins,
    a sabre."""
    b = trunk(NAVY, 0.96); T = b.tree(); q = Part().add(b); SASH = CRIMSON.mix(CRIMSONDK, 0.15)
    q.add(plastron(T, CRIMSON, GOLD, 0.30, 0.66), lapels(T, NAVYLT, GOLD, 0.30, 0.68), jabot(s=0.9, pin=RUBY), collar(NAVY, CRIMSON, GOLD), buttons(T, [(s * (0.17 + 0.02 * i), 21.6 + 2.6 * i) for i in range(4) for s in (-1, 1)], 0.5, GOLD, 0.55))
    q.add(loft([(17.0, 0, 5.6, 6.7, 2.2), (17.5, 0, 6.3, 7.3, 2.2), (19.2, 0, 5.9, 6.7, 2.2), (21.2, 0.1, 5.7, 6.4, 2.2), (21.6, 0.1, 5.0, 5.8, 2.2)] if not far() else [(17.2, 0, 6.2, 7.2), (21.4, 0.1, 5.6, 6.3)], SASH.but(bias=1.2), 26, False, False)); S = q.tree()
    if fine():
        q.add(tube([(6.5 * math.cos(a), 7.45 * math.sin(a), 17.7) for a in np.arange(sides(26)) * tau / sides(26)], 0.34, on(GOLD, 2.0), 4, closed=True)); n = R(18, 11)
        for i in range(n): a = tau * (i + 0.5) / n; at = np.array([6.6 * math.cos(a), 7.6 * math.sin(a), 16.5]); q.add(lathe([(-0.15, 0.95), (0.18, 0.8)], on(GOLD if i % 2 else GOLD.mix(GOLDDK, 0.3), 2.2), 8, True, True, 5).aim(at, (math.cos(a), math.sin(a), 0.12)))
    q.add(cord(T, [(1.15, 33.4), (0.6, 31.6), (0, 30.9), (-0.6, 31.6), (-1.15, 33.4)], GOLD, 0.38)); q.add(buttons(T, [(1.05, 33.2), (-1.05, 33.2)], 1.3, GOLD, 0.9, 3.4))
    t = tails(NAVY, CRIMSON, GOLD, 0.98)
    if not far():  # the sash's ends, at her left
        for k, (dx, l) in enumerate(((1.2, 9.6), (-1.8, 7.6))): G = [[(-0.6 + dx * v + (w - 0.5) * (1.7 + 1.9 * v), 7.6 + 2.6 * math.sin(v * 1.7 + 0.3 * k), 18.8 - l * v) for w in (0, 0.5, 1)] for v in np.linspace(0, 1, R(5, 3))]; t.add(surf(G, SASH.but(bias=1.6), 0.4, CRIMSONDK, False, (0, 0, 14), walls='bs'), tube(np.array(G[-1]) - (0, 0, 0.2), 0.45, on(GOLD, 2.0), 5))
    v = Visage(beak=1.0, chin=0.9, brow=0.8).eyes(light=lit(1.0, 0.36, 0.44), h=1.1).edge(GOLD); v.line([(0.8, 2.3), (2.0, 3.2), (3.4, 3.3), (4.1, 2.4)], [0.12, 0.3, 0.24, 0.08], CRIMSON, 0.22, 5, 2.4).line([(2.6, -0.4), (2.3, -1.5), (2.6, -2.6)], [0.08, 0.42, 0.08], CRIMSON, 0.12, 5, 2.2)
    if fine(): v.q.add(ball(v.at(0, -3.35, 0.05), (0.45, 1.05, 0.55), on(CRIMSON, 2.2), 9, 5))
    # the scarf: tied behind, a band of coins over the brow
    hs = Part().add(ball((-0.8, 0, 0.9), (5.75, 5.5, 5.9), CRIMSON, 20, 11).warp(lambda x, y, z: (x, y, z + 0.18 * math.sin(3.2 * x + 1.4 * y)))); hs.drop(lambda c: c[2] < 1.7 + 0.25 * min(0, c[0]) and c[0] > -5.0 or c[2] < -1.2)
    if fine():
        n = R(22, 12); A = np.linspace(-pi, pi, n, endpoint=False); bandp = [(-0.8 + 5.9 * math.cos(a), 5.65 * math.sin(a), 2.5 + 0.9 * math.cos(a) ** 2 * (math.cos(a) > 0) - 0.9 * (math.cos(a) < 0) * math.cos(a) ** 2) for a in A]; hs.add(tube(bandp, 0.62, on(GOLD, 1.2), 6, closed=True, flat=1.5))
        for a in np.linspace(-1.15, 1.15, 9 if best() else 5): p = np.array([-0.8 + 6.25 * math.cos(a), 5.95 * math.sin(a), 1.7 + 0.9 * math.cos(a) ** 2]); hs.add(lathe([(-0.15, 0.78), (0.18, 0.62)], on(GOLD, 2.6), 8, True, True, 5).aim(p, (math.cos(a), math.sin(a), 0.2)))
        hs.add(stud((5.3, 0, 4.1), (1, 0, 0.5), 1.05, RUBY, 2.8), ball((-5.4, 2.6, 0.2), (1.5, 1.6, 1.5), CRIMSON, 9, 6), hoop((0.2, -5.3, -3.4), (0.3, 1, 0), 1.15, 0.24, on(GOLD, 1.0), 12, 4), hoop((0.2, 5.3, -3.4), (0.3, 1, 0), 1.15, 0.24, on(GOLD, 1.0), 12, 4))
    else: hs.add(tube([(5.0, y, 2.9 - 0.02 * y * y) for y in (-4.4, 0, 4.4)], 0.8, on(GOLD, 1.0), 5))
    root = (-5.6, 2.6, 0.2); pl = Part()
    for k, (dy, dz, l) in enumerate(((3.0, 1.8, 16.0), (-1.4, -1.0, 13.5))): G = [[(root[0] - l * v, root[1] + dy * v + 0.8 * math.sin(3.4 * v + k), root[2] + dz * math.sin(2.6 * v) - 3.2 * v * v + w * (0.7 + 1.5 * math.sin(pi * min(1, 0.15 + 0.75 * v)))) for w in (-1, 0, 1)] for v in np.linspace(0, 1, 4 if far() else R(9, 5))]; pl.add(surf(G, CRIMSON, 0.3, CRIMSON.mix(CRIMSONDK, 0.35) if not far() else CRIMSON, False, (-10, -30, 0), wall=GOLD, walls='b')); pl.add(tube(np.array(G[-1]), 0.42, on(GOLD, 0.8), 5) if fine() else Part())
    h, plume = hatted(Part().add(hair(queue=False), v.q), hs, pl, root, (root[0] - 13, 4, -2), 0.0)
    up = upper(NAVY, GOLD, 1.12); up.paint(lambda c, w: CRIMSON if w is NAVY and 0.6 < c[0] < 7.2 and math.sin(5 * math.atan2(c[2], c[1])) > 0.25 else w)
    return dict(hips=seat(), body=q, tails=(t, None, hang(17.8, 1.0)), cape=(cape(CRIMSON, CRIMSONDK, GOLD, long=28.0), None, hang(35.4, 7.0)), head=h, plume=plume, upper=up, fore=fore(NAVY, CRIMSON, GOLD), fist=fist(), palm=palm(),
                thigh=thigh(HOSE), shin=boot(GOLD, turn=CRIMSON.mix(CRIMSONDK, 0.3)), foot=shoe(BOOT, None), blade=sabre(1.9 * UNIT))


def parrier():
    """The Parrier: a broad guardsman in a studded brigandine and a gilt gorget, a wide hat with a gold band and no plume, a waxed gold
    moustache; a buckler with a sun on it, a main-gauche."""
    W_ = 1.17; BRIG = Mat(0.20, 0.225, 0.385, 0.35); OCHRE = Mat(0.55, 0.38, 0.14, 0.2); b = trunk(NAVY, W_, 1.10); T = b.tree(); q = Part().add(b)
    q.add(plastron(T, BRIG, GOLD, 0.86, 1.10, 18.8, 33.0, 0.75, 0.8))
    q.add(buttons(T, [(a, z) for z, half in ((21.6, 0.74), (24.6, 0.80), (27.6, 0.86), (30.6, 0.90)) for a in np.linspace(-half, half, 5 if best() else 3)], 0.52, GOLD, 0.95, 2.0))
    if fine():  # the gorget: a gilt crescent at the throat, its sun
        GA = R(15, 9); G = [[spot(T, a, 33.9 - 2.4 * math.cos(a) ** 2 - u * (0.5 + 3.0 * math.cos(a * 1.12) ** 2), 1.25)[0] for a in np.linspace(-1.25, 1.25, GA)] for u in (0, 0.5, 1)]; g = surf(G, GOLD.mix(GOLDDK, 0.35, bias=2.2), 0.5, None, False, (-3, 0, 32)); q.add(g, tube(np.array(G[-1]), 0.34, on(GOLD, 3.0), 5), tube(np.array(G[0]), 0.28, on(GOLD, 3.0), 5), stud(np.array(G[1][GA // 2]) + (0.2, 0, 0), (1, 0, 0.3), 1.0, GOLD, 3.4))
    else: q.add(ball((5.6, 0, 30.6), (1.9, 4.2, 1.5), on(GOLD, 2.0), 7, 3))
    q.add(jabot(z=34.6, s=0.9), collar(NAVY, OCHRE, GOLD, 3.8, 4.9, 1.6), belt(LEATHER, W_, 1.10, 19.0, 1.7))
    if best(): q.add(box((4.6, -5.8, 17.0), (1.0, 1.6, 1.7), on(LEATHER.mix(BOOT, 0.3), 2.0), 0.3).turn('z', 0.0), pip((5.7, -5.8, 17.4), (1, 0, 0), 0.5, GOLD, 3.0))
    v = Visage(beak=1.3, chin=1.25, brow=1.5, cheek=1.15).eyes(light=lit(1.0, 0.80, 0.34), h=0.9).edge(GOLD, 0.4); v.line([(0.6, 2.1), (2.0, 3.0), (3.4, 3.2), (4.2, 2.2)], [0.35, 0.62, 0.5, 0.12], GOLD, 0.3, 6, 2.4); moustache(v, GOLD)
    if not far(): v.line([(1.6, 4.0), (0.8, 3.4), (0, 3.2)], [0.08, 0.22, 0.26], GOLD, 0.15, 4, 2.0)
    q.add(back(T, GOLD)); hat = wide_hat(NAVY, GOLD, GOLD, 12.2, 5.4, None, 0.20)
    if fine(): hat.add(*[tube(smooth_path([(-4.4, s * 4.6, 4.4), (-6.2, s * 7.0, 5.0), (-8.2, s * 8.4, 4.4)], 5), 0.34, on(GOLD, 1.4), 5) for s in (-1, 1)]); [hat.add(plate([(k * math.cos(a), k * math.sin(a)) for a, k in ((tau * i / 16, 2.2 if i % 2 == 0 else 1.25) for i in range(16))], 0.4, on(GOLD, 1.8)).aim((4.9, 1.6, 5.6), (1, 0.3, 0.25)), stud((5.1, 1.65, 5.65), (1, 0.3, 0.25), 0.85, RUBY, 2.6)) for _ in (0,)]
    h = Part().add(hair(ribbon=GOLD), v.q); set_head(h, s=1.04); h.add(set_head(hat.turn('y', -0.10), s=1.04)); bu, cr = buckler(); pd = pauldron(BRIG, GOLD, 9.4, 33.4, 1.02)
    return dict(hips=seat(HOSE, 1.10), body=q, pad=pd, tails=(tails(NAVY, OCHRE, GOLD, 1.13), None, hang(17.8, 1.0)), head=h, upper=upper(NAVY, None, 1.12), fore=fore(NAVY, LEATHER, GOLD, None, 1.06), fist=fist(LEATHER.mix(LINEN, 0.35)),
                thigh=thigh(HOSE), shin=boot(GOLD, turn=LEATHER), foot=shoe(BOOT, GOLD), blade=main_gauche(1.1 * UNIT), buckler=bu, crack1=cr[0], crack2=cr[1], crack3=cr[2])


def second():
    """The Second: the duel's official, long beak under a tricorne laced with gold, a powdered wig; daggers in his bandolier and fanned in his
    hand."""
    b = trunk(NAVY, 1.0); T = b.tree(); q = Part().add(b); VEST = Mat(0.60, 0.47, 0.24, 0.25)
    q.add(plastron(T, VEST, GOLD, 0.32, 0.62, 18.4), lapels(T, NAVY.mix(NAVYLT, 0.5), GOLD, 0.32, 0.64, 0.30), jabot(), collar(NAVY, VEST, GOLD), belt(NAVYDK, h=1.0), buttons(T, [(0, z) for z in (21.6, 23.8, 26.0, 28.2)], 0.55, GOLD, 0.6))
    # the bandolier: from his left shoulder to his right hip, daggers standing in it
    line = [(1.25, 33.2), (0.85, 31.0), (0.45, 28.6), (0.02, 26.0), (-0.45, 23.6), (-0.95, 21.6), (-1.5, 20.4)]; n = 4 if far() else R(13, 7); mid = smooth_path([spot(T, a, z, 0.0)[0] for a, z in line], n); G = []
    for i, p in enumerate(mid): a = math.atan2(p[1], p[0]); out = np.array([math.cos(a), math.sin(a), 0]); d = mid[min(n - 1, i + 1)] - mid[max(0, i - 1)]; s = np.cross(out, d); s /= np.linalg.norm(s); G.append([p + out * 1.05 + s * k for k in (-1.25, 1.25)])
    q.add(surf(G, on(LEATHER, 2.2), 0.5, None, False, (0, 0, 27)))
    if fine():
        for e in (0, 1): q.add(tube(np.array(G)[:, e], 0.22, on(GOLD, 2.8), 4))
        for u in ((0.20, 0.37, 0.54, 0.71) if best() else (0.25, 0.55)):  # (their hilts up, gold)
            i = u * (n - 1); p = np.array([np.interp(i, range(n), mid[:, k]) for k in range(3)]); a = math.atan2(p[1], p[0]); out = np.array([math.cos(a), math.sin(a), 0]); q.add(lathe([(-2.6, 0.75), (-0.2, 0.95)], on(BOOT, 3.0), 6).aim(p + out * 1.5, (0.1 * out[0], 0.25, 1), out), lathe([(-0.2, 1.25), (0.3, 1.2), (0.5, 0.55), (2.2, 0.55), (2.4, 0.95), (3.2, 0.7)], on(GOLD, 3.3), 7).aim(p + out * 1.5, (0.1 * out[0], 0.25, 1), out))
    v = Visage(beak=4.4, chin=0.9).eyes(light=lit(1.0, 0.82, 0.38)).edge(GOLD); v.line([(0.7, 2.2), (1.9, 3.1), (3.3, 3.2), (4.1, 2.4)], [0.2, 0.4, 0.34, 0.1], GOLD, 0.25, 5, 2.4).line([(0, -3.55), (1.1, -3.5), (2.0, -3.1)], [0.2, 0.18, 0.06], BLACK).line([(3.3, -0.2), (2.4, -1.5), (1.2, -1.2)], [0.08, 0.2, 0.06], GOLD)
    q.add(back(T, GOLD)); hat = cocked(NAVY, GOLD, (0.0, 2.15, -2.15), 6.2, 4.6, 0.8, crown=6.4)
    if not far(): hat.add(cockade((1.2, 6.9, 5.0), (0.35, 1, 0.15), BOOT, GOLD, 1.9))
    if best(): hat.add(tube(smooth_path([(0.6, 6.7, 6.6), (0.4, 6.8, 4.6), (0.6, 6.4, 3.0)], 5), 0.3, on(GOLD, 1.8), 4, up=(0, 1, 0)))
    h = Part().add(wig(), v.q); set_head(h); h.add(set_head(hat.turn('y', -0.10)))
    return dict(hips=seat(), body=q, tails=(tails(NAVY, VEST, GOLD, 1.02, 7.5, 15.0, 7.0, 5.0, 0.95), None, hang(17.8, 1.0)), head=h, upper=upper(NAVY), fore=fore(NAVY, NAVY.mix(NAVYLT, 0.6), GOLD, big=1.08), fist=fist(), thigh=thigh(HOSE), shin=stocking(LINEN, GOLD), foot=shoe(BOOT, GOLD, LINEN), fan=splayed(13.0, 0.42), dagger=knife(12.0))


def marshal():
    """The Marshal: an old officer in a bicorne edged with white plumes, gold cape, sash, star and epaulettes, white whiskers on his mask; his
    baton draws the circle."""
    b = trunk(NAVY, 1.04, 1.04); T = b.tree(); q = Part().add(b); CREAM = Mat(0.80, 0.76, 0.66, 0.16); SATIN = Mat(0.76, 0.55, 0.20, 0.35); WHITE = Mat(0.84, 0.84, 0.90, 0.12)
    q.add(plastron(T, CREAM, GOLD, 0.44, 0.74), jabot(z=34.0, s=0.95, pin=RUBY), collar(CRIMSON.mix(CRIMSONDK, 0.25), CRIMSONDK, GOLD, 4.4), buttons(T, [(s * (0.33 + 0.03 * i), 21.4 + 2.8 * i) for i in range(4) for s in (-1, 1)], 0.62, GOLD, 0.6))
    line = [(-1.30, 32.4), (-0.95, 30.9), (-0.5, 28.6), (0.0, 25.6), (0.5, 22.6), (1.05, 20.2), (1.5, 19.0)]; n = 4 if far() else R(12, 7); mid = smooth_path([spot(T, a, z, 0.0)[0] for a, z in line], n); G = []  # the sash, off his right shoulder
    for i, p in enumerate(mid): a = math.atan2(p[1], p[0]); out = np.array([math.cos(a), math.sin(a), 0]); d = mid[min(n - 1, i + 1)] - mid[max(0, i - 1)]; s = np.cross(out, d); s /= np.linalg.norm(s); G.append([p + out * (1.35 + 0.25 * (abs(k) < 1)) + s * k for k in ((-1.7, -0.5, 0.5, 1.7) if fine() else (-1.6, 1.6))])
    sa = surf(G, on(SATIN, 2.2), 0.5, None, False, (0, 0, 27)); q.add(sa, belt(SATIN, 1.04, 1.04, 19.0, 1.5, buckle=GOLD, gem=RUBY))
    if fine():
        for e in (0, -1): q.add(tube(np.array(G)[:, e], 0.24, on(CRIMSON, 2.8), 4))
        at, out = spot(T, 0.86, 29.4, 0.9); q.add(plate([(k * math.cos(a), k * math.sin(a)) for a, k in ((tau * i / 16 + 0.2, 2.1 if i % 2 == 0 else 1.0) for i in range(16))], 0.4, on(SILVER, 3.0)).aim(at + out * 0.5, out), stud(at + out * 0.5, out, 0.85, RUBY, 3.6))  # (his star)
    if best(): q.add(*[tube(smooth_path([spot(T, a, z, 1.0)[0] + np.array([0.3 * math.sin(pi * k / 3), 0, 0]) for k, (a, z) in enumerate(((-1.5, 33.4), (-1.05, 29.6 - i), (-0.70, 28.6 - 0.8 * i), (-0.52, 31.0)))], 10), [0.32 + 0.09 * (j % 2) for j in range(10)], on(GOLD, 2.0 + 0.2 * i), 4) for i in range(2)])
    v = Visage(beak=1.4, chin=1.1, brow=1.4).eyes(light=lit(1.0, 0.84, 0.50), h=0.85).edge(GOLD); v.line([(0.7, 2.3), (1.9, 3.0), (3.2, 3.3), (4.2, 2.5)], [0.45, 0.72, 0.62, 0.15], WHITE, 0.3, 6, 2.4); moustache(v, WHITE, 3.6, 1.0)
    hat = cocked(NAVY, GOLD, (pi / 2, -pi / 2), 7.2, 7.6, -1.2, wide=0.70, crown=5.4, lean=0.5)
    if not far():
        hat.add(cockade((6.2, 0.0, 6.6), (1, 0, -0.05), CRIMSON, GOLD, 2.0), tube(smooth_path([(5.9, 0, 9.6), (6.5, 0, 7.6), (6.2, 0, 4.0)], 6), 0.34, on(GOLD, 1.4), 5, up=(0, 1, 0)))
        if fine():  # white plumes laid along the brim's edge
            rim = hat.rim; m_ = len(rim)
            for i in range(0, m_, 2): p = rim[i]; d = rim[(i + 1) % m_] - rim[i - 1]; d = d / np.linalg.norm(d); ins = np.array([-math.copysign(1.0, p[0]), 0, 0.2]) if abs(p[1]) < 11 else np.array([-math.copysign(0.6, p[0]), -math.copysign(0.5, p[1]), 0.4]); hat.add(thin_leaf([p, p + ins * 1.0 + (0, 0, 0.8) + d * 0.9, p + ins * 2.0 + (0, 0, 0.1) + d * 2.2], 1.0, WHITE if i % 4 else WHITE.mix(NAVYLT, 0.12)))
        for s in (-1, 1): hat.add(tassel((-0.5, s * 12.6, 1.8), GOLD, 2.6))
    h = Part().add(wig(), v.q); set_head(h, s=1.02); h.add(set_head(hat.turn('y', -0.10), s=1.02))
    return dict(hips=seat(LINEN), body=q, pad=epaulette(gem=RUBY, y=9.2), tails=(tails(NAVY, SATIN.mix(GOLDDK, 0.4), GOLD, 1.06), None, hang(17.8, 1.0)), cape=(cape(SATIN, NAVYDK, GOLD.mix(Mat(1, 0.92, 0.7), 0.35), w=1.04, long=28.5, spread=7.5), None, hang(35.4, 7.0)), head=h,
                upper=upper(NAVY), fore=fore(NAVY, CRIMSON.mix(CRIMSONDK, 0.25), GOLD, big=1.05), fist=fist(), palm=palm(), thigh=thigh(LINEN), shin=boot(GOLD), foot=shoe(BOOT, GOLD), baton=rod())


def gallant():
    """The Gallant: the court's champion, in a bright steel cuirass and gorget, a steel-blue cape, plumes standing high on his hat, gold
    epaulettes, a longsword."""
    b = trunk(NAVY, 1.05, 1.06); T = b.tree(); q = Part().add(b); PLATE = Mat(0.60, 0.66, 0.82, 1.0); SILK = Mat(0.50, 0.58, 0.86, 0.3)
    n = 5 if far() else R(17, 9); rows = 3 if far() else R(9, 5); g = [[(w * (0.92 + 0.20 * t), 19.0 + 14.0 * t + 0.9 * abs(w) * (1 - t)) for w in np.linspace(-1, 1, n)] for t in np.linspace(0, 1, rows)]
    c = cloth(T, g, (lambda i, j: 0.7 + 0.9 * math.exp(-((j - 0.5) / 0.10) ** 2) * math.sin(pi * (0.15 + 0.7 * i)) + 0.5 * math.exp(-((abs(j - 0.5) - 0.24) / 0.13) ** 2) * math.exp(-((i - 0.62) / 0.25) ** 2)) if fine() else 1.7, 0.7, PLATE.but(bias=0.8 if fine() else 1.6)); q.add(c)  # (a ridge down its middle)
    if fine():
        for e in (0, -1): q.add(tube(c.front[e], 0.42, on(GOLD, 1.6), 5), tube(c.front[:, e], 0.36, on(GOLD, 1.5), 5))
        F = c.front; mid = n // 2; M = lambda u, v: np.array([np.interp(v * (n - 1), range(n), [np.interp(u * (rows - 1), range(rows), F[:, jj, k]) for jj in range(n)]) for k in range(3)]) + (0.15, 0, 0); at = M(0.56, 0.5)
        for sg in (-1, 1): q.add(tube([M(u, 0.5 + sg * v) for u, v in ((0.52, 0.045), (0.60, 0.13), (0.72, 0.21), (0.84, 0.23), (0.86, 0.16), (0.78, 0.14))][: 6 if best() else 4], [0.12, 0.30, 0.32, 0.28, 0.22, 0.10][: 6 if best() else 4], on(GOLD, 1.8), 4), tube([M(u, 0.5 + sg * v) for u, v in ((0.46, 0.04), (0.34, 0.09), (0.20, 0.10))], [0.28, 0.24, 0.08], on(GOLD, 1.8), 4))
        q.add(stud(at, (1, 0, 0.15), 1.25, GOLD, 2.0), stud(at + (0.6, 0, 0.1), (1, 0, 0.15), 0.75, RUBY, 2.6))
        q.add(jabot(z=34.6, x=5.6, s=0.8))
    q.add(collar(NAVY, SILK, SILVER, 4.4), belt(NAVYDK, 1.05, 1.06, 18.8, 1.2, SILVER, RUBY))
    q.add(cord(T, [(1.25, 33.6), (0.75, 32.6), (0, 32.2), (-0.75, 32.6), (-1.25, 33.6)], GOLD, 0.42, 1.8, 3.4))
    v = Visage(beak=1.7, chin=1.0).eyes(light=lit(0.62, 0.78, 1.0)).edge(GOLD, 0.38); v.line([(0.7, 2.2), (1.9, 3.1), (3.3, 3.3), (4.1, 2.4)], [0.25, 0.5, 0.42, 0.1], GOLD, 0.28, 6, 2.4).line([(1.4, -0.9), (2.0, -2.3), (3.1, -2.8), (3.4, -1.6), (2.7, -1.4)], [0.1, 0.24, 0.26, 0.2, 0.08], SILVER).line([(0, -3.55), (1.0, -3.4), (1.9, -2.9)], [0.22, 0.2, 0.06], BLACK)
    hat = wide_hat(NAVY, PLATE, SILVER, 12.0, 6.4, (1.45, 0.85, 0.85)); root = (-1.2, 6.2, 5.0); WH = Mat(0.90, 0.93, 1.0, 0.12); tip = (-12.0, 6.6, 16.0)
    pl = feather([root, (-2.6, 7.2, 12.0), (-6.4, 7.4, 17.4), (-11.4, 6.8, 17.6), (-14.4, 6.0, 13.6)], 3.2, WH, Mat(1, 1, 1)).add(feather([root, (-4.0, 8.6, 9.0), (-9.0, 9.6, 12.4), (-14.8, 8.8, 10.4), (-17.6, 7.6, 6.2)], 2.8, SILK, WH, 9))
    if best(): pl.add(feather([root, (-3.6, 5.2, 9.4), (-8.8, 4.2, 11.0), (-13.6, 3.4, 8.4)], 2.3, SILK.mix(NAVYLT, 0.35), SILK, 7))
    hat.add(cockade((-0.8, 7.0, 5.4), (0, 1, 0.2), CRIMSON, GOLD, 1.8)); h, plume = hatted(Part().add(hair(ribbon=SILK), v.q), hat, pl, root, tip)
    return dict(hips=seat(HOSE, 1.03), body=q, pad=epaulette(gem=RUBY, y=9.4), tails=(tails(NAVY, SILK.mix(NAVYDK, 0.3), SILVER, 1.06), None, hang(17.8, 1.0)), cape=(cape(SILK, NAVY, SILVER, w=1.05, long=30.5, spread=8.0), None, hang(35.4, 5.0)), head=h, plume=plume,
                upper=upper(NAVY, None, 1.05), fore=fore(NAVY, PLATE, GOLD, big=1.04), fist=fist(), palm=palm(), thigh=thigh(HOSE), shin=boot(GOLD, turn=PLATE), foot=shoe(BOOT, GOLD), blade=longsword(2.0 * UNIT))


# --- The Harlequin --------------------------------------------------------------------------------------------------------

RED = Mat(0.80, 0.105, 0.20, 0.2); DARK = Mat(0.115, 0.115, 0.185, 0.25); CREAM = Mat(0.90, 0.84, 0.72, 0.14)


def lozenged(S, a0, a1, z0, z1, n, rows, mats, line=GOLD, studs=None, closed=True, cut=None):
    """A body clad in lozenges: S(angle, height) its skin, `n` of them round it, `rows` half ones up it, in `mats` a row; gold along the seams."""
    q = Part(); st = (a1 - a0) / n; hz = (z1 - z0) / rows; c = 2 if best() else 1; P = lambda i, j, o=0.0: S(a0 + (j + 0.5 * (i % 2)) * st, z0 + i * hz, o)
    def tile(cs, m):  # its four corners in (angle, height), cut finer to follow the skin
        g = [[np.array(cs[0]) * (1 - u) * (1 - v) + np.array(cs[1]) * u * (1 - v) + np.array(cs[2]) * u * v + np.array(cs[3]) * (1 - u) * v for u in np.linspace(0, 1, c + 1)] for v in np.linspace(0, 1, c + 1)]
        k = Part([S(a, min(z1, max(z0, z))) for r_ in g for a, z in r_], [(i * (c + 1) + j, i * (c + 1) + j + 1, (i + 1) * (c + 1) + j + 1, (i + 1) * (c + 1) + j) for i in range(c) for j in range(c)], m); q.add(k)
    for i in range(-1, rows):
        for j in range(n if closed else n - (i % 2 == 0)):
            am = a0 + (j + (0.0 if (i % 2) == 0 else 0.5)) * st + (0 if i % 2 == 0 else 0); lo, hi = z0 + i * hz, z0 + (i + 2) * hz; md = z0 + (i + 1) * hz
            if i % 2 == 0: cs = [(am, lo), (am + st / 2, md), (am, hi), (am - st / 2, md)]
            else: cs = [(am, lo), (am + st / 2, md), (am, hi), (am - st / 2, md)]
            tile(cs, mats[(i + 1) % len(mats)])
    q.v = np.round(q.v, 5)
    if line and fine():
        w = 0.17
        for i in range(rows):
            for j in range(n):
                a = a0 + (j + 0.5 * (i % 2)) * st; p = S(a, z0 + i * hz, 0.10)
                for s in (-1, 1): e = S(a + s * st / 2, z0 + (i + 1) * hz, 0.10); d = e - p; o = S(a + s * st / 4, z0 + (i + 0.5) * hz, 1.0) - S(a + s * st / 4, z0 + (i + 0.5) * hz, 0.0); k = np.cross(o, d); k = k / np.linalg.norm(k) * w; q.add(orient(Part([p - k, p + k, e + k, e - k], [(0, 1, 2, 3)], on(line, 0.7)), lambda c_, o=o: o))
                if studs and best() and i > 0 and s > 0 and math.cos(a) > -0.2: o = S(a, z0 + i * hz, 1.0) - S(a, z0 + i * hz, 0.0); q.add(pip(p, o, studs, line, 1.6))
    return q


def bell(at, r=1.7, m=GOLD):
    if far(): return ball(at, r * 1.05, m, 11, 6)
    at = np.asarray(at, float); return Part().add(ball(at, r, m, 11, 7), hoop(at, (0, 0, 1), r * 1.0, 0.2, on(GOLDDK, 0.6), 12, 4), box(at + (r * 0.92, 0, -r * 0.45), (0.2, r * 0.16, r * 0.5), on(BLACK, 0.8)))


def harlequin():
    """The Harlequin: broad, in crimson and midnight lozenges with gold seams, a pleated ruff, a black mask with gold eyes, nose and grin; a
    three-horned cap with bells; one arm and one leg of each colour; a falchion in each hand."""
    pr = np.array([(16.4, 0.0, 6.2, 7.7), (19.4, 0.0, 5.7, 6.9), (22.8, 0.5, 6.6, 8.0), (27.2, 1.0, 7.4, 10.0), (30.8, 0.6, 7.2, 10.9), (33.4, 0.0, 6.1, 9.4), (35.4, -0.2, 4.6, 6.0)])
    def S(a, z, o=0.0): cx, rx, ry = (float(np.interp(z, pr[:, 0], pr[:, k])) for k in (1, 2, 3)); c, s = math.cos(a), math.sin(a); f = (abs(c) ** 2.3 + abs(s) ** 2.3) ** (-1 / 2.3); return np.array([cx + (rx + o) * c * f, (ry + o) * s * f, z])
    q = lozenged(S, 0, tau, 16.4, 35.4, 8 if far() else 12, 4 if far() else 7, (RED, DARK), GOLD, 0.62); q.add(orient(Part(np.vstack([[S(a, 35.4) for a in np.arange(12) * tau / 12], [(-0.2, 0, 36.0)]]), [(j, (j + 1) % 12, 12) for j in range(12)], DARK), lambda c: (0, 0, 1)))
    # the ruff: a figure of eight pleated all round, edged in gold
    if far(): q.add(lathe([(-0.9, 6.6), (0.9, 7.4)], CREAM, 22, True, True).turn('y', -pi / 2).move(0.2, 0, 36.6))
    else:
        w = 15; n = w * (6 if best() else 4); ring = lambda rad, k, h: [(0.3 + (rad * 0.94) * math.cos(a), rad * math.sin(a), 36.4 + h + k * math.sin(w * a) + 0.7 * math.cos(a)) for a in np.arange(n) * tau / n]; G = [ring(4.4, 0.25, -0.3), ring(6.6, 0.75, 0.1), ring(8.9, 1.15, 0.0)]
        ru = surf(G, CREAM.but(bias=0.6), 0.45, CREAM.mix(NAVYLT, 0.35, bias=0.4), True, [(0.3, 0, 30), (0.3, 0, 30), (0.3, 0, 30)], wall=GOLD); q.add(ru, tube(np.array(G[-1]), 0.26, on(GOLD, 1.0), 4, closed=True))
    q.add(belt(DARK, 1.18, 1.16, 18.6, 1.1, GOLD, RUBY))
    # a peplum of points, a bell on each
    teeth = 9; n = teeth * (2 if not best() else 4) + 1; A = np.linspace(0.35, tau - 0.35, n); r = 2 if far() else R(5, 3); G = []; col = []
    for u in np.linspace(0, 1, r): G.append([((6.2 + 5.0 * u) * math.cos(a), (7.6 + 4.6 * u) * math.sin(a), 18.0 - u * (2.4 + (4.6 + 4.6 * ss(0.5, -0.7, math.cos(a))) * (1 - abs(2 * ((i * teeth / (n - 1)) % 1.0) - 1)))) for i, a in enumerate(A)])
    t = surf(G, RED, 0.5, CRIMSONDK if not far() else None, False, (0, 0, 14), wall=GOLD, walls='b'); nf = (n - 1) * (r - 1); per = (n - 1) // teeth
    for i in range(nf): t.m[i] = (RED, DARK)[((i % (n - 1)) // per) % 2]
    E = np.array(G[-1])
    if fine(): t.add(tube(E, 0.3, on(GOLD, 0.8), 4)); t.add(*[ball(E[per * k + per // 2] - (0, 0, 0.9), 0.95, GOLD, 8, 5) for k in range(teeth)])
    # head
    LACQ = Mat(0.075, 0.068, 0.10, 0.9); v = Visage(LACQ, beak=2.8, chin=1.3, cheek=1.4, brow=1.6).eyes(m=GOLDDK.but(gloss=0.2), light=lit(1.0, 0.90, 0.42), w=1.15, h=1.25, y=2.1).edge(GOLD, 0.42)
    v.q.paint(lambda c, w: GOLD.but(bias=0.6) if w.rgb == LACQ.rgb and c[0] > 6.3 else w)  # (the nose)
    v.line([(0.5, 1.7), (1.7, 2.6), (3.1, 3.0), (4.0, 2.3)], [0.3, 0.62, 0.5, 0.1], GOLD, 0.3, 6, 2.6).line([(0, -3.7), (1.4, -3.5), (2.7, -2.5), (3.3, -1.3)], [0.42, 0.44, 0.34, 0.08], GOLD, 0.2, 6, 2.4).line([(2.9, -0.2), (3.5, -0.9), (2.9, -1.6)], [0.06, 0.3, 0.06], RED, 0.15, 5, 2.2)
    if best(): v.q.add(*[tube([v.at(y, -3.72 + 0.10 * y * y - 0.35, 0.3), v.at(y, -3.72 + 0.10 * y * y + 0.35, 0.3)], 0.10, on(BLACK, 3.0), 4, up=(0, 1, 0)) for y in np.linspace(-2.2, 2.2, 7)])
    cp = Part().add(ball((-0.8, 0, 1.2), (5.7, 5.5, 5.8), DARK, 18, 11)); cp.drop(lambda c: c[2] < 2.3 and c[0] > 0.5 or c[2] < -3.0)
    cp.add(tube([(-0.8 + 5.95 * math.cos(a), 5.75 * math.sin(a), 3.0 + 0.5 * math.cos(a)) for a in np.linspace(-1.9, 1.9, R(15, 5))], 0.62, on(GOLD, 1.4), 6)); cp.add(stud((5.6, 0, 3.6), (1, 0, 0.3), 1.0, RUBY, 2.4) if fine() else Part())
    pl = Part(); k = 4 if far() else R(10, 6)
    for path, m, l in (([(-0.6, 2.2, 3.6), (-0.9, 6.6, 9.4), (-0.4, 12.2, 9.6), (0.4, 15.6, 4.6)], RED, 0), ([(-0.6, -2.2, 3.6), (-0.9, -6.6, 9.4), (-0.4, -12.2, 9.6), (0.4, -15.6, 4.6)], DARK.mix(NAVYLT, 0.35), 0), ([(-2.4, 0, 4.2), (-6.6, 0, 11.0), (-12.6, 0, 10.6), (-16.0, 0, 5.0)], DARK.mix(NAVYLT, 0.15), 1)):
        P = smooth_path(path, k); w = np.interp(np.linspace(0, 1, k), [0, 0.25, 0.7, 1], [4.0, 3.7, 2.1, 0.85]); up = (1, 0, 0) if l == 0 else (0, 1, 0); hn = tube(P, w, m, 11 if not far() else 13, up=up)
        if best(): d = np.gradient(P, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; side = np.cross(d, up); side = side * np.sign((side @ np.array([0, 0, 1.0]))[:, None] + 1e-6); hn.add(tube(P + side * (w * 1.02)[:, None], 0.26, on(GOLD, 0.8), 4, up=up))
        pl.add(hn, bell(P[-1] + (P[-1] - P[-2]) / np.linalg.norm(P[-1] - P[-2]) * 1.4, 1.75))
    H = lambda p: set_head(p, -0.30, 1.06, (1.2, 0, 41.8)); h = H(Part().add(v.q, cp)); plw = H(pl); B = placed((-0.6, 0, 3.6), H)
    # limbs, one of each colour
    def leg(a, b): th = limb([(-1.0, 0, 0), (THIGH / 2, 0, 0.4), (THIGH, 0, 0), (THIGH + 2.2, 0, -0.2)], [4.2, 4.5, 3.6, 1.8], a, 12, 7); return th
    calf = lambda m: limb([(-0.4, 0, 0), (2.6, 0, -0.6), (SHIN / 2 + 1, 0, -0.5), (SHIN + 0.4, 0, 0)], [3.2, 3.4, 2.9, 2.0], m, 12, 6)
    def arm_(m): u = limb([(-1.1, 0, 0), (1.6, 0, 0.2), (UPPER / 2, 0, 0.3), (UPPER, 0, 0), (UPPER + 1.4, 0, -0.4)], [3.4, 4.7, 4.4, 3.0, 1.8], m); return u.add(*[hoop((x, 0, 0.1), (1, 0, 0), r_, 0.3, on(GOLD, 0.8), 14, 4) for x, r_ in ((2.0, 4.75), (5.0, 4.4))]) if best() else u
    def cuffed(m, c): f_ = limb([(-1.2, 0, -0.2), (0.6, 0, 0.1), (FORE / 2, 0, 0.1), (FORE - 0.4, 0, 0)], [2.3, 3.1, 2.9, 2.4], m); return f_.add(lathe([(-3.6, 2.7), (-3.2, 3.6), (-0.6, 4.1), (-0.4, 2.6)] if not far() else [(-3.2, 3.6), (-0.6, 4.0)], c.but(bias=0.8), 14, far(), far(), 5).aim((FORE, 0, 0), (1, 0, 0))).add(hoop((FORE - 0.6, 0, 0), (1, 0, 0), 4.05, 0.34, on(GOLD, 1.4), 16, 5) if fine() else Part())
    LT = DARK.mix(NAVYLT, 0.25)
    return dict(hips=seat(DARK, 1.16), body=q, tails=(t, None, hang(17.8, 4.0)), head=h, plume=(plw, None, lambda x, y, z: ss(3, 17, np.linalg.norm(np.array([x, y, z]) - B))), upper=arm_(RED), upperR=arm_(LT), fore=cuffed(RED, LT), foreR=cuffed(LT, RED), fist=fist(),
                thigh=leg(LT, RED), thighR=leg(RED, LT), shin=calf(RED), shinR=calf(LT), foot=shoe(LT, None, RED, curl=True), footR=shoe(RED, None, LT, curl=True), blade=falchion(1.3 * UNIT))


# --- The Mummer -----------------------------------------------------------------------------------------------------------

def mummer():
    """The Mummer: a pale mask weeping one violet tear, deep in a violet hood; a mantle and cape of the same, two more masks at his belt, a
    short sword. (His copies are this model too.)"""
    COAT = Mat(0.185, 0.140, 0.285, 0.14); CLT = Mat(0.30, 0.235, 0.46, 0.18); CLOAK = VIOLET.mix(VIOLETDK, 0.15); b = trunk(COAT, 0.97); T = b.tree(); q = Part().add(b)
    q.add(plastron(T, CLT, LILAC, 0.24, 0.50), lapels(T, COAT.mix(CLT, 0.5), LILAC, 0.24, 0.55, 0.32), jabot(s=0.95, z=33.2), belt(VIOLETDK, 0.97, 1.0, 19.0, 1.3, LILAC), buttons(T, [(0, z) for z in (21.8, 24.2, 26.6, 29.0)], 0.6, LILAC, 0.6))
    hp = seat(HOSE)
    # two more faces hung at his right hip, one laughing, one not
    if not far():
        for i, (y, z, a, m_) in enumerate(((-7.6, 15.6, -1.05, PORCELAIN), (-8.4, 14.0, -1.75, LILAC))):
            f = ball((0, 0, 0), (1.3, 2.0, 2.6), m_, 11, 7); f.drop(lambda c: c[0] < -0.15); f.paint(lambda c, w: w.but(bias=2.0)); k = 1 if i == 0 else -1
            if fine():
                for s in (-1, 1): f.add(tube([(1.15, s * 0.45, 0.5), (1.1, s * 0.95, 0.75 if i == 0 else 0.4), (0.8, s * 1.4, 0.45)], [0.12, 0.28, 0.1], on(BLACK, 3.0), 4))
                f.add(tube([(1.0, -0.95, -1.0 + 0.3 * k), (1.12, 0, -1.0 - 0.35 * k), (1.0, 0.95, -1.0 + 0.3 * k)], [0.1, 0.26, 0.1], on(BLACK, 3.0), 4))
            hp.add(f.turn('z', a).move(4.6 * math.cos(a) + 0.6, y, z)); hp.add(tube([(4.4 * math.cos(a) + 0.8, y * 0.93, z + 2.4), (4.0 * math.cos(a) + 0.8, y * 0.86, 18.4)], 0.26, on(LILAC, 1.6), 4, up=(1, 0, 0)))
    v = Visage(beak=0.9, chin=0.9, brow=0.9).eyes(light=lit(0.72, 0.56, 1.0), h=1.05).edge(LILAC, 0.3); v.line([(0.8, 2.3), (1.9, 3.1), (3.1, 3.0), (3.8, 2.1)], [0.1, 0.26, 0.2, 0.06], VIOLETDK, 0.2, 5, 2.4).line([(0, -3.3), (0.9, -3.45), (1.7, -3.9)], [0.24, 0.2, 0.06], VIOLETDK, 0.15, 5, 2.2)
    TEAR = lit(0.60, 0.40, 1.0)
    if far(): v.q.add(box((5.0, 2.1, -1.9), (0.3, 0.65, 1.5), on(TEAR, 3.0)))
    else: v.q.add(tube([v.at(2.1, -0.3, 0.15), v.at(2.25, -1.4, 0.3), v.at(2.3, -2.5, 0.35), v.at(2.3, -3.2, 0.2)], [0.08, 0.36, 0.62, 0.2], on(TEAR, 2.6), 7))
    # the hood: close round the mask, its peak fallen back
    st, n = (5, 9) if far() else (R(13, 8), R(24, 13)); path = [(3.0, 0, 0.0), (1.4, 0, 0.5), (-1.6, 0, 1.0), (-4.6, 0, 2.6), (-7.6, 0, 6.2), (-11.0, 0, 7.8), (-14.6, 0, 6.6)]; ks = np.linspace(0, 1, 7); u = np.linspace(0, 1, st); P = smooth_path(path, st); Wd = np.interp(u, ks, [5.1, 5.9, 6.2, 5.6, 4.0, 2.2, 0.25]); Ht = np.interp(u, ks, [6.5, 7.2, 7.4, 6.6, 4.4, 2.3, 0.25]); d = np.gradient(P, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; G = []
    for i in range(st):
        up = np.cross((0, 1.0, 0), d[i]); up = -up if up[2] < 0 and u[i] < 0.6 else up
        G.append([P[i] + np.array([(1.7 * max(0, math.sin(a)) ** 2 - 1.0 * max(0, -math.sin(a))) * (1 - ss(0, 0.25, u[i])), Wd[i] * math.cos(a) * (1 + 0.035 * math.sin(5 * a + 9 * u[i]) * fine()), 0]) + up * Ht[i] * math.sin(a) * (1 + 0.12 * max(0, math.sin(a)) ** 6) for a in (np.arange(n) * tau / n + (pi / 2 if far() else 0))])
    G = np.array(G); hd = surf(G, CLOAK, 0.6, None if far() else VIOLETDK, True, P, wall=LILAC, walls='t')
    if not far(): hd.add(tube(G[0] + (0.1, 0, 0), 0.52, on(LILAC, 0.9), 6, closed=True, up=(1, 0, 0)))
    h = set_head(Part().add(hair(VIOLETDK, queue=False), v.q, hd))
    # the mantle over his shoulders, clasped at the throat, and the cape under it
    n = 9 if far() else R(26, 13); r = 2 if far() else R(5, 3); A = np.linspace(0.42, tau - 0.42, n); G = []
    for w in np.linspace(0, 1, r): G.append([(-0.6 + (4.6 + 5.4 * w ** 0.8 + 0.35 * math.sin(a * 9) * w) * math.cos(a), (5.4 + 8.6 * w ** 0.8 + 0.35 * math.sin(a * 9) * w) * math.sin(a), 36.8 - 6.6 * w ** 1.5 - 1.2 * w * max(0, -math.cos(a)) - 0.8 * w * abs(math.cos(a * 4.5 + 0.2)) * fine()) for a in A])
    mt = surf(G, CLOAK.but(bias=1.0), 0.5, VIOLETDK if not far() else None, False, (0, 0, 28), wall=LILAC, walls='sb')
    if fine(): mt.add(hem(np.array(G), 0.36, on(LILAC, 1.8), out=0.1), *[tube(np.array(G)[:, e], 0.32, on(LILAC, 1.8), 5) for e in (0, -1)], stud((5.6, 0, 34.8), (1, 0, 0.4), 1.25, GOLD, 3.2), stud((6.1, 0, 35.0), (1, 0, 0.4), 0.7, lit(0.72, 0.54, 1.0), 3.8), tube([(4.6, -2.6, 35.2), (5.5, 0, 34.7), (4.6, 2.6, 35.2)], 0.4, on(GOLD, 2.8), 5))
    return dict(hips=hp, body=q, tails=(tails(COAT, VIOLET.mix(VIOLETDK, 0.4), LILAC, 0.98), None, hang(17.8, 1.0)), cape=(cape(CLOAK, VIOLETDK, LILAC, long=29.0), None, hang(35.4, 6.0)), mantle=(mt, None, hang(36.0, 22.0)), head=h,
                upper=upper(CLOAK.mix(VIOLETDK, 0.35), puff=0.92), fore=fore(COAT, CLT, LILAC), fist=fist(), palm=palm(), thigh=thigh(HOSE), shin=boot(LILAC, turn=CLT), foot=shoe(BOOT, None, heel=VIOLET), blade=smallsword(1.4 * UNIT))


ALL = {'Fencer': fencer, 'BladeDancer': blade_dancer, 'Parrier': parrier, 'Second': second, 'Marshal': marshal, 'Gallant': gallant, 'Harlequin': harlequin, 'Mummer': mummer}
NEAR = {'hips': ['tails', 'body'], 'body': ['tails', 'cape', 'head', 'pad', 'mantle'], 'pad': ['body', 'cape'], 'tails': ['body', 'hips'], 'cape': ['body', 'pad'], 'head': ['body', 'mantle'], 'plume': ['head'], 'mantle': ['body', 'head']}


def write(out, make):
    m = Model()
    for li, k in enumerate(Model.LODS):
        Q.k = k; parts = make()
        for name, p in parts.items():
            p = p if isinstance(p, tuple) else (p,)
            if k < 0.4: p[0].paint(lambda c, w: w.but(ink=False) if w.bias > 0.9 else w)  # (small: only its outside is edged)
            m.put(li, name, p[0], p[2] if len(p) > 2 else None, p[1] if len(p) > 1 else None)
    m.save(out, near=lambda n: [o for o in NEAR.get(n, []) if o in m.groups], against=lambda n: [], free=list(m.groups), longest=(5.0, 9.0, 26.0), rays=48, reach=9.0, dark=0.6)


if __name__ == '__main__':
    for name in sys.argv[2:] or ALL: write('%s/%s.bytes' % (sys.argv[1], name), ALL[name])

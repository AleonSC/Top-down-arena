"""The Soldier's and the Engineer's machines (Assets/Scripts/Game/Views/Models/AbilityEngines.cs poses them): the turrets, the gunship and the jet, the
drop pod and the crates, the cover, the claymore, the tank, the pylons, the wall's blocks, the storm rod, the vest's gadgets.

  python engines.py <folder> [Name ...]      QUICK=1: only the finest level, to look at while shaping
Every size is the look's own in the arena's units: a muzzle, a foot, an edge is where the flat drawing has it. What turns, slides or folds is a piece (PIECES):
modelled about its own hinge or axle at 0, x out along it. LIVE is a light the pose colours (bmHot)."""
from ability_kit import *

LIVE = lambda b=0.6, a=1.0: Mat(1.0, 0.80, 0.30, glow=True, bias=b, ink=False, alpha=a)
SOOT = Mat(0.06, 0.06, 0.065, 0.1); RUBBER = Mat(0.085, 0.088, 0.10, 0.15); CHROME = Mat(0.66, 0.70, 0.77, 1.0); WHITE = Mat(0.93, 0.94, 0.95, 0.4)


def ang(n, a0=0.0): return a0 + np.arange(n) * tau / n


# --- Cut metal: every edge knocked off and worn bright --------------------------------------------------------------------

def inset(o, d):
    """An outline (anticlockwise) drawn in by d."""
    o = np.asarray(o, float); a = np.roll(o, 1, 0); b = np.roll(o, -1, 0); u = o - a; v = b - o
    u /= np.maximum(1e-9, np.linalg.norm(u, axis=1))[:, None]; v /= np.maximum(1e-9, np.linalg.norm(v, axis=1))[:, None]
    n0 = np.c_[-u[:, 1], u[:, 0]]; n1 = np.c_[-v[:, 1], v[:, 0]]; k = np.maximum(0.35, 1 + (n0 * n1).sum(1)); return o + (n0 + n1) * d / k[:, None]


def ccw(o):
    o = np.asarray(o, float); return o if np.sum(o[:, 0] * np.roll(o[:, 1], -1) - np.roll(o[:, 0], -1) * o[:, 1]) > 0 else o[::-1]


def rect(x, y, c=0.0, cx=0.0, cy=0.0):
    """A rectangle by its halves, its corners cut by c."""
    o = [(x, -y), (x, y), (-x, y), (-x, -y)] if c <= 0 else [(x, -y + c), (x, y - c), (x - c, y), (-x + c, y), (-x, y - c), (-x, -y + c), (-x + c, -y), (x - c, -y)]
    return np.array(o, float) + np.array([cx, cy])


def ngon(r, n, a0=0.0, r2=None):
    return np.array([((r if k % 2 == 0 or r2 is None else r2) * math.cos(a0 + k * tau / n), (r if k % 2 == 0 or r2 is None else r2) * math.sin(a0 + k * tau / n)) for k in range(n)])


def stack(layers):
    """Outlines of the same corners one over another: (z, outline, the colour from here up). Its foot in the first's, its top in the last's."""
    rings = [np.c_[o, np.full(len(o), float(z))] for z, o, *_ in layers]; q = skin(rings, layers[0][2]); n = len(rings[0]); i = 0; m = layers[0][2]
    for l in layers[:-1]:
        m = l[2] if len(l) > 2 else m
        for _ in range(n): q.m[i] = m; i += 1
    q.m[-1] = layers[-1][2] if len(layers[-1]) > 2 else m; return q


def prism(o, z0, z1, m, edge=None, bev=0.5, low=True, top=None):
    """A shape cut from sheet, lying: its outline (x, y) from z0 to z1, its edges worn."""
    o = ccw(o); edge = edge or lighter(m, 0.24); top = top or m; bev = min(bev, (z1 - z0) * 0.45)
    if Q.k < 0.45 or bev <= 0: return stack([(z0, o, m), (z1, o, top)])
    if low and Q.k > 0.8: return stack([(z0, inset(o, bev), edge), (z0 + bev, o, m), (z1 - bev, o, edge), (z1, inset(o, bev), top)])
    return stack([(z0, o, m), (z1 - bev, o, edge), (z1, inset(o, bev), top)])


def case(c, h, m, edge=None, bev=0.6, cut=None, top=None, low=True):
    """A box, its edges worn."""
    x, y, z = h; cut = (bev if best() else 0) if cut is None else cut * (Q.k > 0.45); q = prism(rect(x, y, cut), -z, z, m, edge, bev, low, top)
    if cut > 0 and Q.k > 0.8:
        e = edge or lighter(m, 0.24); n = 8; rows = (len(q.f) - 2) // n
        for r in range(rows):
            for j in range(1, 8, 2): q.m[r * n + j] = e
    return q.move(*c)


def side_(o, t, m, edge=None, bev=0.5, y=0.0, low=True):
    """The same standing along x: its outline (x, z), `t` thick across."""
    return prism(o, -t / 2, t / 2, m, edge, bev, low).turn('x', pi / 2).move(0, y, 0)


def front(o, x0, x1, m, edge=None, bev=0.5, low=False):
    """The same facing ahead: its outline (y, z), from x0 to its face at x1."""
    q = prism(o, x0, x1, m, edge, bev, low); q.v = q.v[:, [2, 0, 1]]; return q


def rod(a, b, r, m, n=8, bev=0.0, edge=None, cap=True):
    """A round bar from a to b."""
    a = np.asarray(a, float); b = np.asarray(b, float); l = float(np.linalg.norm(b - a)); d = (b - a) / l; up = (0, 0, 1) if abs(d[2]) < 0.95 else (1, 0, 0); r0, r1 = r if isinstance(r, tuple) else (r, r)
    if bev > 0 and Q.k > 0.45: e = edge or lighter(m, 0.24); return turned([(0, r0 - bev, e), (bev, r0, m), (l - bev, r1, e), (l, r1 - bev, m)], n, cap0=cap, cap1=cap).aim(a, d, up)
    return lathe([(0, r0), (l, r1)], m, n, cap, cap, 5).aim(a, d, up)


def decal(o, z, m, bias=0.5):
    """Paint lying on a face at z, seen from over it."""
    o = ccw(o); return Part(np.c_[o, np.full(len(o), float(z))], [tuple(range(len(o)))], on(m, bias))


def put(q, at, x, z): return q.aim(at, x, z)


def cross(a, w): return np.array([(w, -w), (a, -w), (a, w), (w, w), (w, a), (-w, a), (-w, w), (-a, w), (-a, -w), (-w, -w), (-w, -a), (w, -a)], float)


def rivets(ps, m, r=0.7, out=(0, 0, 1), bias=0.5): return Part().add(*[stud(p, out, r, m, bias) for p in ps]) if fine() else Part()


def hazard(x0, x1, y0, y1, z, m1, m2, w=2.0, lean=1.0, bias=0.5):
    """Slanted stripes across a strip lying at z."""
    q = Part(); l = (y1 - y0) * lean; q.add(decal([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], z, m1, bias))
    if not fine(): return q
    x = x0 - l
    while x < x1:
        p = [(x, y0), (x + w, y0), (x + w + l, y1), (x + l, y1)]; p = clip(p, x0, x1)
        if len(p) > 2: q.add(decal(p, z + 0.06, m2, bias + 0.2))
        x += 2 * w
    return q


def clip(p, x0, x1):
    for s, e in ((1, x0), (-1, -x1)):
        out = []
        for i in range(len(p)):
            a, b = p[i - 1], p[i]; da, db = s * a[0] - e, s * b[0] - e
            if (da >= 0) != (db >= 0): t = da / (da - db); out.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
            if db >= 0: out.append(b)
        p = out
        if not p: return p
    return p


def grime(m, z0=0.0, z1=10.0, k=0.35, dirt=None):
    """The material, dirtier toward the ground."""
    q = m.but(); a = np.array(m.rgb); d = np.array((dirt or Mat(0.16, 0.14, 0.11)).rgb)
    q.ramp = lambda x, y, z: tuple(a + (d - a) * k * (1 - ss(z0, z1, z))); return q


def vents(x0, x1, y0, y1, z, n, m, bias=0.5):
    """Dark slots across a face at z."""
    q = Part(); w = (x1 - x0) / n
    for i in range(n if fine() else 0): q.add(decal(rect(w * 0.27, (y1 - y0) / 2, 0, x0 + (i + 0.5) * w, (y0 + y1) / 2), z, m, bias))
    return q


def star5(r, a0=pi / 2, k=0.42): return ngon(r, 10, a0, r * k)


def flash_(r, long, m=None, core=None):
    """A gun's fire at 0 along x."""
    m = m or Mat(1.0, 0.72, 0.25); core = core or Mat(1.0, 0.97, 0.86); q = Part()
    for i in range(6): a = i * tau / 6; d = np.array([0.45, math.cos(a), math.sin(a)]); q.add(solid_out(lathe([(0, r * 0.34), (r * 1.15, 0.03)], shine(m, 0.9), 4, True, False, 3).aim((0, 0, 0), d, (1, 0, 0))))
    q.add(lathe([(-r * 0.2, r * 0.3), (long * 0.22, r * 0.62), (long, 0.04)], shine(m, 0.95), 8, True, False), lathe([(0, r * 0.2), (long * 0.2, r * 0.36), (long * 0.72, 0.03)], shine(core, 1.0, 2.2), 6, True, False)); return q


# --- The Deployable Turret --------------------------------------------------------------------------------------------------

DT = dict(st=look('DtSteel', 0.8), pl=look('DtPlate', 0.55), hi=look('DtPlateHi', 0.7), dk=look('DtDark', 0.4), gold=look('DtGold', 0.7), brass=look('DtBrass', 0.95))


def deploy_turret():
    st, pl, hi, dk, gold, brass = (DT[k] for k in ('st', 'pl', 'hi', 'dk', 'gold', 'brass')); pl = lighter(pl, 0.10); mid = pl.mix(hi, 0.45); goldd = darker(gold, 0.35)
    def crate():  # the drop crate, shut: what the four sides stand up to and a lid
        q = case((0, 0, 14), (22, 22, 13.4), dk, mid, 1.0, 3); q.add(case((0, 0, 28.6), (24, 24, 1.8), pl, hi, 0.8, 3.4), decal(cross(20, 3.0), 30.4, gold), decal(ngon(8.5, 8, pi / 8), 30.5, dk, 0.8), decal(ngon(6.6, 8, pi / 8), 30.58, gold, 1.0))
        for a in ang(4, pi / 4): q.add(case((0, 0, 0), (3.4, 2.4, 14.4), mid, hi, 0.7).turn('z', a).move(31 * math.cos(a) * 0.98, 31 * math.sin(a) * 0.98, 14.6))
        for a in ang(4): c, s = math.cos(a), math.sin(a); q.add(hoop((24.5 * c, 24.5 * s, 31), (-s, c, 0), 2.2, 0.55, st, 10, 4))
        return q
    def wall():  # one of the crate's sides, hinged at its foot: up along z, out along x
        q = case((0.8, 0, 13.6), (1.1, 19, 12.8), pl, hi, 0.7, 2); f = lambda o, m, b: put(decal(o, 0, m, b), (1.92, 0, 13.6), (0, 1, 0), (1, 0, 0)); g = lambda o, m, b: put(decal(o, 0, m, b), (-0.32, 0, 13.6), (0, -1, 0), (-1, 0, 0))
        q.add(f(rect(16, 1.6), gold, 0.5), f(rect(1.6, 10.4), gold, 0.5), g(rect(15.5, 9.6, 2), dk, 0.4), g(rect(14, 1.0, 0, 0, 5), mid, 0.7), g(rect(14, 1.0, 0, 0, -5), mid, 0.7))
        if fine():  # its inside, up once it has fallen open: a hazard strip along its lip, a clip of spare rounds, a latch each side
            q.add(*[g(ccw([(y, 9.9), (y + 2.2, 9.9), (y + 4.2, 12.2), (y + 2.0, 12.2)]), gold, 0.9) for y in np.arange(-17.0, 13.0, 4.4)])
            q.add(case((-1.0, 0, 13.6), (0.9, 9.6, 1.0), st, hi, 0.3)); q.add(*[rod((-1.9, y, 9.6), (-1.9, y, 16.6), 0.95, brass, 7) for y in np.arange(-7.6, 7.7, 2.54)], *[rod((-1.9, y, 16.6), (-1.9, y, 19.2), (0.8, 0.12), CHROME, 7) for y in np.arange(-7.6, 7.7, 2.54)])
            q.add(*[case((-1.0, y, 13.6), (1.1, 1.3, 3.2), dk, hi, 0.4) for y in (-14.2, 14.2)])
        q.add(*[rod((0.2, s * 13, 0.2), (0.2, s * 17, 0.2), 1.0, st, 7) for s in (-1, 1)], rivets([(1.95, y, z) for y in (-16.4, 16.4) for z in (3.4, 23.8)], st, 0.8, (1, 0, 0))); return q
    def leg():  # an outrigger from its hinge (r 17, z 8.6) to its pad (r 48, the ground)
        q = side_([(-2.6, -2.4), (0.4, 3.0), (7.5, 4.2), (21.5, 0.6), (30.6, -3.4), (31.6, -6.4), (27.5, -6.6), (17, -3.6), (5, -2.6)], 6.6, mid, hi, 0.8)
        q.add(side_([(3.0, 3.6), (7.5, 5.2), (21.2, 1.6), (26.0, -0.4), (25.2, -1.6), (7.2, 3.0)], 3.0, gold, lighter(gold, 0.35), 0.4))
        q.add(rod((-1.0, -4.8, 0), (-1.0, 4.8, 0), 2.1, st, 10, 0.4), rod((29.6, -4.6, -5.0), (29.6, 4.6, -5.0), 1.5, st, 8, 0.3))
        q.add(prism(ngon(7.0, 8, pi / 8) + [31, 0], -8.6, -6.6, dk, mid, 0.6), prism(ngon(4.6, 8, pi / 8) + [31, 0], -6.6, -5.6, pl, hi, 0.5))
        q.add(*[side_([(28.6, -3.6), (33.2, -6.8), (28.6, -6.8)], 1.0, hi, None, 0.2, s * 2.8) for s in (-1, 1)])
        if fine(): q.add(rod((2.0, 0, -3.6), (13.5, 0, -4.4), 1.35, dk, 7), rod((13.0, 0, -4.4), (23.5, 0, -4.6), 0.8, CHROME, 6), rivets([(9.5, s * 2.5, 3.75) for s in (-1, 1)] + [(18, s * 2.5, 1.55) for s in (-1, 1)], st, 0.6))
        return q
    def base():
        q = prism(ngon(27, 8, pi / 8), 3.4, 9.4, mid, hi, 1.2); q.add(prism(ngon(20, 8, pi / 8), 0.4, 3.6, dk, mid, 0.4, False)); q.add(prism(ngon(22.6, 8, pi / 8), 9.4, 10.8, pl, hi, 0.6, False))
        for a in ang(8, 0): c, s = math.cos(a), math.sin(a); q.add(put(decal(rect(7.0, 0.8), 0, gold), (24.97 * c, 24.97 * s, 6.4), (-s, c, 0), (c, s, 0)))
        for a in ang(4, pi / 4): q.add(case((0, 0, 0), (4.2, 5.4, 2.8), dk, mid, 0.6).turn('z', a).move(19.6 * math.cos(a), 19.6 * math.sin(a), 8.8))
        q.add(rivets([(24.6 * math.cos(a), 24.6 * math.sin(a), 9.4) for a in ang(8, pi / 8)], st, 1.0)); q.add(hoop((0, 0, 10.8), (0, 0, 1), 19.0, 1.7, dk, 32, 4, 0.5)); q.add(prism(ngon(15.6, 20), 10.6, 12.4, st.mix(dk, 0.4), st, 0.5, False)); return q
    def ring(): return hoop((0, 0, 11.5), (0, 0, 1), 19.0, 0.85, LIVE(1.0), 32, 4, 0.6)
    def gun():  # turns about 0; its bores at z 25, 8 to each side
        q = prism(ngon(13.6, 16), 12.4, 14.6, pl, hi, 0.6, False); q.add(case((-3, 0, 16.4), (9.5, 11.5, 2.2), mid, hi, 0.8, 2.2))
        for s in (-1, 1):
            q.add(side_([(-9, 14.4), (6.6, 14.4), (4.4, 22), (2.4, 28.6), (-3.4, 28.6), (-6.4, 22)], 2.2, mid, hi, 0.6, s * 2.9), rod((-0.4, s * 1.4, 25), (-0.4, s * 13.8, 25), 2.5, st, 10, 0.5))
            q.add(case((-1.6, s * 8, 25), (9.8, 4.1, 4.0), pl, hi, 0.9, 1.2), case((-4.2, s * 8, 29.6), (5.0, 3.0, 0.9), mid, hi, 0.5), rod((-13.2, s * 8, 25), (-11.2, s * 8, 25), 3.1, st, 10, 0.5)); q.add(vents(0.6, 7.6, s * 8 - 2.4, s * 8 + 2.4, 29.05, 4, VOID))
            q.add(rod((8.2, s * 8, 25), (13.6, s * 8, 25), 4.4, dk, 12, 0.6)); q.add(put(decal(rect(6.4, 0.7), 0, gold), (-1.6, s * 12.12, 25), (-s, 0, 0), (0, s, 0)))
            # the shield's wing: one plate of steel swept back, a notch over the bore
            G = [(3.0, 15.2), (18.6, 14.2), (22.6, 18.0), (22.6, 31.0), (18.4, 36.6), (12.6, 36.6), (10.8, 31.4), (5.2, 31.4), (3.0, 34.4)]
            w = front(G, 0.0, 2.0, mid, hi, 0.7, True); w.add(front(inset(ccw([(16.2, 17.2), (20.8, 19.2), (20.8, 30.2), (17.4, 34.4), (14.4, 34.4), (14.4, 18.2)]), 0.4), 1.9, 2.5, pl, hi, 0.4)); w.add(front([(18.6, 14.9), (22.0, 18.2), (22.0, 20.4), (16.4, 14.8)], 2.0, 2.3, gold, None, 0.1), rivets([(2.02, 12.6, 16.4), (2.02, 13.2, 34.6), (2.02, 4.4, 17.2), (2.02, 4.4, 30.2)], st, 0.75, (1, 0, 0)))
            w.v[:, 0] += 13.4 - 0.36 * np.maximum(0, w.v[:, 1] - 3.0); q.add(w if s > 0 else w.mirror())
            q.add(rod((10.6, s * 14.4, 22), (3.2, s * 9.8, 21.4), 0.9, st, 6))
            # the belt: brass from the box over to the breech
            B = smooth_path([(-15.0, s * 6.0, 26.6), (-11.0, s * 5.0, 31.0), (-6.4, s * 4.2, 31.4), (-3.0, s * 5.2, 28.8)], R(9, 4))
            for i, p in enumerate(B): q.add(rod(p + np.array([0.1, -2.3, 0]), p + np.array([0.1, 1.2, 0]), 0.82, brass, 6), rod(p + np.array([0.1, 1.2, 0]), p + np.array([0.1, 2.7, 0]), (0.7, 0.12), CHROME if i % 4 else gold, 6))
        q.add(case((-21.5, 0, 20.4), (6.6, 11.4, 6.6), darker(gold, 0.72), goldd, 0.9, 1.6), case((-21.5, 0, 27.6), (7.2, 12.0, 1.0), pl, hi, 0.6, 1.8), side_([(-15.2, 13), (-9, 13), (-13, 17.4), (-15.2, 17.4)], 9, mid, hi, 0.5), decal(rect(4.6, 1.3, 0, -21.5, 6.4), 28.62, gold), decal(rect(4.6, 1.3, 0, -21.5, -6.4), 28.62, gold), put(decal(star5(4.6), 0, gold), (-28.12, 0, 20.6), (0, -1, 0), (-1, 0, 0)))
        for s in (-1, 1):  # the gunner's spade grips (his hands: DtGrip, DeployTurretGunner.cs)
            q.add(rod((-27.6, s * 6, 25.0), (-33.0, s * 6, 28.6), 1.1, st, 8, 0.3), rod((-33.0, s * 6, 28.0), (-33.0, s * 6, 36.6), 1.35, RUBBER, 9, 0.4, mid), ball((-33.0, s * 6, 37.0), (1.6, 1.6, 1.2), gold, 8, 5))
            q.add(side_([(-12, 12.7), (-38, 10.6), (-38, 12.4), (-12, 14.2)], 1.8, mid, hi, 0.4, s * 7.4), rod((-54.4, s * 9.4, 11.0), (-56.4, s * 9.4, 27.0), 0.9, st, 8, 0.2))
            q.add(rod((-37.0, s * 10.6, 11.2), (-54.0, s * 10.6, 11.2), 0.9, gold, 7))
        q.add(rod((-33.0, -6, 30.0), (-33.0, 6, 30.0), 0.9, st, 8), rod((-56.4, -9.4, 27.0), (-56.4, 9.4, 27.0), 1.3, gold, 8, 0.4))
        q.add(case((-45.5, 0, 10.8), (9.4, 10.6, 1.2), mid, hi, 0.6, 2.0), decal(rect(7.8, 8.8, 1.4, -45.5), 12.06, dk, 0.6))  # the step he stands on
        if fine(): q.add(*[decal(rect(0.5, 7.6, 0, x), 12.14, hi, 0.8) for x in np.arange(-51.5, -39.0, 3.0)])
        for s in (-1, 1):  # cooling fins on the breeches (the glow between them: fins)
            q.add(*[case((x, s * 8, 31.6), (0.55, 3.6, 1.9), mid, hi, 0.2, 0) for x in np.arange(-7.6, 5.2, 2.1)])
        q.add(case((1.4, 0, 30.4), (3.8, 2.6, 2.6), dk, mid, 0.6), rod((4.6, 0, 30.9), (7.4, 0, 30.9), 1.9, dk, 10, 0.4, mid), put(ball((0, 0, 0), (0.7, 1.3, 1.3), shine(Mat(0.45, 0.95, 1.0)), 9, 5), (7.4, 0, 30.9), (1, 0, 0), (0, 0, 1)))
        return q
    def tubes():  # one gun's barrel, its breech at x 0: a slotted jacket round a core that glows with its heat (LIVE), the muzzle 45 on
        q = barrel(-1, 43.5, 2.15, st, n=10, bore=0.6, lip=0.0); q.add(turned([(1.0, 3.5, hi), (1.6, 3.9, mid), (5.0, 3.9, hi), (5.6, 3.5, mid)], 12)); q.add(turned([(36.6, 3.1, hi), (37.2, 3.5, dk), (43.6, 3.5, mid), (44.2, 3.1, dk), (44.2, 1.7, VOID), (41.0, 1.6)], 12, cap1=False))
        for a in ang(R(6, 4), pi / 6):
            c, s = math.cos(a), math.sin(a); q.add(case((0, 0, 0), (15.8, 0.95, 0.42), mid, hi, 0.25, 0).turn('x', a - pi / 2).move(20.8, 3.35 * c, 3.35 * s))
        q.add(*[turned([(x - 0.7, 3.4, hi), (x - 0.5, 3.75, mid), (x + 0.5, 3.75, hi), (x + 0.7, 3.4, mid)], 12) for x in ((12, 20.8, 29.6) if fine() else (20.8,))])
        q.add(turned([(38.4, 3.6, hi), (39.0, 4.6, mid), (45.4, 4.6, hi), (46.2, 4.0, dk), (46.25, 2.2, VOID)], 14, cap0=False))  # its brake, slotted
        for a in ang(6, pi / 6): c, s = math.cos(a), math.sin(a); q.add(case((0, 0, 0), (1.9, 0.9, 0.3), VOID, VOID, 0, 0).turn('x', a - pi / 2).move(42.0, 4.5 * c, 4.5 * s))
        return q
    def heat():  # what glows with its heat: the core, and the lips of its muzzle
        q = turned([(5.4, 2.62, LIVE(0.2)), (36.8, 2.62)], 8, cap0=False, cap1=False); q.add(hoop((46.6, 0, 0), (1, 0, 0), 3.3, 0.75, LIVE(0.8), 14, 4), hoop((38.4, 0, 0), (1, 0, 0), 4.5, 0.5, LIVE(0.8), 14, 4)); return q
    def fins():  # the glow between the breeches' cooling fins, with the gun
        q = Part(); q.add(*[case((-1.3, s * 8, 31.0), (6.6, 3.1, 1.2), LIVE(0.3), LIVE(0.3), 0.1, 0) for s in (-1, 1)]); return q
    return lambda: dict(crate=crate(), wall=wall(), leg=leg(), base=base(), ring=ring(), gun=gun(), fins=fins(), barrel=tubes(), heat=heat())


# --- The Turret card's sentry -----------------------------------------------------------------------------------------------

def sentry():
    s0, s1, s2 = look('SnSteel0', 0.7), look('SnSteel1', 0.7), look('SnSteel2', 0.8); dk = s0.mix(s1, 0.5); pl = lighter(s2, 0.22); cy = shine(look('SentryColor')); wh = lighter(pl, 0.5, gloss=0.6)
    def ball_():  # folded up, as it is thrown
        q = ball((0, 0, 15), (12, 12, 12), s1, 18, 12); q.add(hoop((0, 0, 15), (0, 0, 1), 12.0, 1.5, dk, 26, 5, 0.9), hoop((0, 0, 15), (0, 0, 1), 12.6, 0.75, cy, 26, 4))
        for a in ang(3): c, s = math.cos(a), math.sin(a); q.add(rod((8.4 * c, 8.4 * s, 20), (12.4 * c, 12.4 * s, 26), (2.4, 0.6), pl, 6, 0.0), case((0, 0, 0), (3.6, 3.0, 0.9), pl, wh, 0.4, 1).turn('y', 0.9).turn('z', a).move(9.4 * c, 9.4 * s, 23.2))
        q.add(lathe([(0, 5.0), (1.2, 4.6), (1.6, 3.0)], pl, 12).turn('y', -pi / 2).move(0, 0, 26.2)); return q
    def legU():
        q = side_([(-2.2, -2.2), (0, 2.6), (8.4, 2.4), (10.4, 0), (8.2, -2.2)], 3.6, pl, wh, 0.6); q.add(rod((0, -2.6, 0), (0, 2.6, 0), 2.2, dk, 9, 0.4, pl)); return q
    def legL():
        q = side_([(-1.6, -1.6), (-1.2, 2.4), (5.4, 2.6), (15.6, 1.0), (19.4, 0.0), (15.6, -1.0), (5.0, -1.9)], 3.0, s2, wh, 0.6); q.add(side_([(1.6, 2.4), (5.4, 3.6), (14.0, 1.9), (5.2, 1.2)], 4.4, pl, wh, 0.5)); q.add(rod((0, -2.7, 0), (0, 2.7, 0), 2.5, dk, 10, 0.5, pl)); q.add(*[put(ball((0, 0, 0), (0.5, 1.2, 1.2), cy, 8, 5), (0, s * 2.8, 0), (0, s, 0), (0, 0, 1)) for s in (-1, 1)]); return q
    def foot(): q = prism(ngon(3.8, 6), 0, 1.1, dk, pl, 0.4); q.add(prism(ngon(2.4, 6), 1.1, 2.4, s1, pl, 0.4, False)); return q
    def base():  # its middle, the top of it (where the head turns) at z 0
        q = Part(); q.add(*[skin([oval(0, 0, z, r, r, sides(18)) for z, r in ((-8.4, 4.6), (-6.0, 8.6), (-5.4, 9.2), (-3.2, 9.2), (-2.2, 8.4), (-1.0, 6.0), (0, 5.2))], s1)]); q.add(hoop((0, 0, -4.3), (0, 0, 1), 9.2, 0.75, cy, 26, 4), hoop((0, 0, -2.0), (0, 0, 1), 7.6, 0.6, pl, 20, 4))
        for a in ang(3): c, s = math.cos(a), math.sin(a); q.add(case((0, 0, 0), (2.8, 3.0, 2.6), dk, pl, 0.5).turn('z', a).move(6.6 * c, 6.6 * s, -4.4))
        return q
    def head():  # turns and nods about 0, its bores at z -2, 4.4 to each side
        q = side_([(-10.4, -3.0), (-8.0, -5.8), (3.6, -5.8), (6.4, -3.8), (7.4, 2.2), (3.2, 6.2), (-6.6, 6.4), (-10.0, 3.0)], 13.0, pl, wh, 1.4)
        q.add(side_([(-12.8, -2.6), (-8.0, -3.6), (-7.6, 3.8), (-12.0, 2.8)], 9.4, dk, s2, 0.7), vents(-6.0, -1.0, -3.6, 3.6, 6.45, 4, SOOT)); q.add(front([(-5.4, -1.6), (5.4, -1.6), (5.0, 4.4), (-5.0, 4.4)], 5.0, 7.9, dk, s2, 0.6, True))
        for s in (-1, 1):
            q.add(side_([(-8.4, -4.4), (5.2, -4.4), (6.6, -1.4), (3.4, 3.4), (-7.4, 3.8), (-9.2, 0)], 1.8, s2, wh, 0.6, s * 7.2), put(decal([(-7.4, -0.55), (4.6, -0.55), (4.0, 0.55), (-7.0, 0.55)], 0, look('SentryColor').but(glow=True)), (0, s * 8.14, 1.0), (1, 0, 0) if s < 0 else (-1, 0, 0), (0, s, 0))); q.add(rod((0.6, s * 4.4, -2.6), (7.2, s * 4.4, -2.2), 2.9, dk, 10, 0.5, s2))
        q.add(rod((-6.6, -4.4, 6.0), (-7.6, -5.0, 13.6), (0.5, 0.25), dk, 5), rod((-6.6, -4.4, 6.0), (-6.7, -4.5, 7.6), 1.0, s1, 7)); return q
    def eye(): q = ball((8.0, 0, 1.6), (1.0, 3.0, 1.9), LIVE(1.2), 12, 7); q.add(ball((-7.7, -5.0, 14.0), 0.95, LIVE(0.8), 7, 5)); return q
    def tubes(): q = barrel(0, 16.4, 1.5, s1, n=9, bore=0.55); q.add(turned([(-2, 2.1, dk), (4.6, 2.1, s2), (5.2, 1.6, dk)], 9), turned([(11.6, 1.6, pl), (12.0, 2.3, s0), (16.6, 2.3, pl), (17.0, 1.9, s0), (17.0, 1.1, VOID), (15.0, 1.0)], 10, cap1=False)); q.add(turned([(7.4, 1.72, cy), (8.6, 1.72, cy)], 9, cap0=False, cap1=False)); return q
    return lambda: dict(ball=ball_(), legU=legU(), legL=legL(), foot=foot(), base=base(), head=head(), eye=eye(), barrel=tubes(), flash=flash_(3.6, 10.0, look('SentryColor'), look('SnHot')))


# --- Vector Wall and Bastion: a block -----------------------------------------------------------------------------------------

def vector_block():
    ink = look('EngInk'); pl = look('EngPlate', 0.8).mix(ink, 0.17); dk = pl.mix(ink, 0.10); lt = pl.mix(ink, 0.34, gloss=0.9); ed = pl.mix(ink, 0.55, gloss=1.0)
    def body():
        q = case((0, 0, 15), (5.4, 16.0, 14.4), dk, ed, 0.9, 1.4); q.add(case((0, 0, 1.8), (7.4, 16.8, 1.8), pl, ed, 0.7), case((0, 0, 28.6), (6.6, 16.8, 1.5), pl, ed, 0.6))
        for s in (-1, 1):
            q.add(case((0, s * 15.0, 15), (6.8, 1.9, 13.6), pl, ed, 0.7))
            for z in (6.4, 23.6): q.add(front([(s * 8.4, z - 2.6), (s * 13.4, z - 2.6), (s * 13.4, z + 2.6), (s * 10.6, z + 2.6)] if (z > 15) else [(s * 10.6, z - 2.6), (s * 13.4, z - 2.6), (s * 13.4, z + 2.6), (s * 8.4, z + 2.6)], -6.1, 6.1, lt, ed, 0.35, True))
            f = lambda o, m, b, d=5.45: put(decal(o, 0, m, b), (s * d, 0, 15), (0, s, 0), (s, 0, 0)); q.add(f(inset(rect(12.6, 11.4, 3), 0.0), lt, 0.3), f(rect(11.4, 10.2, 2.6), pl.mix(ink, 0.18, gloss=1.0), 0.5))
        return q
    def ink_():
        L = LIVE(1.0); q = Part(); e = 0.42
        for s in (-1, 1):
            q.add(*[rod((s * 6.9, a, 3.4), (s * 6.9, a, 27.2), e, L, 4) for a in (-16.7, 16.7)], *[rod((s * x, -16.4, z), (s * x, 16.4, z), e, L, 4) for x, z in ((7.5, 2.4), (6.7, 29.4))])
            f = lambda o, d=5.7: put(decal(o, 0, L, 1.2), (s * d, 0, 15), (0, s, 0), (s, 0, 0)); q.add(f([(-7.2, -5.4), (0, 1.6), (7.2, -5.4), (7.2, -2.4), (0, 4.6), (-7.2, -2.4)]), f([(-4.4, -8.6), (0, -4.2), (4.4, -8.6), (4.4, -6.4), (0, -2.0), (-4.4, -6.4)]))
        q.add(*[rod((-6.4, s * 16.7, 30.0), (6.4, s * 16.7, 30.0), e, L, 4) for s in (-1, 1)]); return q
    return lambda: dict(body=body(), ink=ink_())


# --- Rod Cage and the Lightning Rod: the rod -----------------------------------------------------------------------------------

def storm_rod():
    st = Mat(0.40, 0.47, 0.59, 0.95); dk = Mat(0.18, 0.22, 0.30, 0.7); cu = Mat(0.72, 0.44, 0.24, 0.95); bl, wh = look('StormBlue'), look('StormWhite'); cer = Mat(0.86, 0.84, 0.78, 0.7)
    def body():
        q = prism(ngon(7.4, 8, pi / 8), 1.0, 4.2, dk, st, 0.7); q.add(prism(ngon(5.0, 8, pi / 8), 4.2, 6.2, st, lighter(st, 0.3), 0.5, False))
        for a in ang(4, pi / 4): c, s = math.cos(a), math.sin(a); q.add(side_([(3.5, 1.4), (4.5, 4.8), (9.0, 3.2), (12.6, 0.0), (9.4, 0.0)], 2.2, dk, st, 0.4).turn('z', a), rod((10.8 * c, 10.8 * s, -0.2), (10.8 * c, 10.8 * s, 2.8), 1.5, st, 7, 0.3))
        q.add(turned([(6, 2.9, dk), (8, 2.5, st), (30, 1.4, lighter(st, 0.3)), (31, 1.9, st), (32.4, 1.6)], 10).turn('y', -pi / 2))
        for i, z in enumerate((11, 16, 21, 26)):
            r = 5.0 - 0.62 * i; q.add(turned([(z - 1.5, r * 0.62, dk), (z - 1.1, r * 0.74, cer), (z + 1.1, r * 0.74, dk), (z + 1.5, r * 0.62, dk)], 14).turn('y', -pi / 2)); q.add(hoop((0, 0, z), (0, 0, 1), r, 0.85, cu, 18, 5))
            if best(): q.add(hoop((0, 0, z + 1.3), (0, 0, 1), r * 0.93, 0.5, darker(cu, 0.2), 16, 4), hoop((0, 0, z - 1.3), (0, 0, 1), r * 0.93, 0.5, darker(cu, 0.2), 16, 4))
        q.add(*[claw([(1.2 * math.cos(a), 1.2 * math.sin(a), 30.6), (5.4 * math.cos(a), 5.4 * math.sin(a), 32.6), (6.4 * math.cos(a), 6.4 * math.sin(a), 37.6), (3.6 * math.cos(a), 3.6 * math.sin(a), 43.4)], 1.05, lighter(st, 0.25), n=6, steps=8) for a in ang(3)])
        P = smooth_path([(4.4, 0.6, 6.0), (6.4, 1.3, 11), (6.0, 1.3, 17), (4.4, 0.8, 22), (3.4, 0.2, 25.6)], R(14, 5)); q.add(tube(P, 0.55, RUBBER, 5) if fine() else Part()); return q
    def orb(): q = ball((0, 0, 0), 3.4, shine(bl, 1.0, 0.6), 14, 9); q.add(ball((0, 0, 0), 2.2, shine(wh, 1.0, 2.6), 10, 7), glow((0, 0, 0), 5.2, bl, 0.24, 14)); return q
    def arc(): return tube([(0, 0, 0), (0.22, 0.10, 0.05), (0.42, -0.09, -0.06), (0.64, 0.10, 0.08), (0.82, -0.05, -0.04), (1, 0, 0)], [0.03, 0.034, 0.03, 0.03, 0.024, 0.01], shine(wh, 1.0, 1.4), 4)
    return lambda: dict(body=body(), orb=orb(), arc=arc())


# --- The Claymore ---------------------------------------------------------------------------------------------------------------

def claymore():
    pl, ed, lg = look('ClayPlate', 0.3), look('ClayEdge', 0.4), look('ClayLeg', 0.6); dk = darker(pl, 0.45); cream = Mat(0.92, 0.88, 0.66, 0.2)
    def arc(r, a, n): return [(r * math.cos(t) - 12.0, r * math.sin(t)) for t in np.linspace(-a, a, n)]
    def body():
        q = Part(); n = R(13, 7); a = 0.88; q.add(prism(np.vstack([arc(17.0, a, n), arc(12.8, a * 1.04, n)[::-1]]), 4.2, 16.4, pl, ed, 0.8)); q.add(prism(np.vstack([arc(17.5, a * 0.92, n), arc(16.4, a * 0.92, n)[::-1]]), 6.0, 14.6, lighter(pl, 0.12), ed, 0.35))
        for u in ([-0.62, -0.31, 0, 0.31, 0.62] if fine() else []): c, s = math.cos(u), math.sin(u); p = (17.56 * c - 12, 17.56 * s, 10.3); q.add(put(decal(rect(0.35, 3.6), 0, dk, 0.6), p, (-s, c, 0), (c, s, 0)))
        for s in (-1, 1):
            q.add(rod((1.0, s * 7.4, 5.2), (5.2, s * 9.6, 0.2), 0.8, lg, 6), rod((1.0, s * 7.4, 5.2), (-6.2, s * 8.6, 0.2), 0.8, lg, 6), ball((1.0, s * 7.4, 5.0), 1.3, lg, 7, 5), prism(ngon(1.5, 6) + [5.3, s * 9.6], 0, 0.7, dk, None, 0.2), prism(ngon(1.5, 6) + [-6.3, s * 8.6], 0, 0.7, dk, None, 0.2))
        q.add(case((1.6, 0, 17.6), (1.7, 2.6, 1.5), dk, ed, 0.4), *[case((1.6, s * 1.6, 19.7), (1.5, 0.45, 0.9), lg, ed, 0.2) for s in (-1, 1)]); q.add(rod((1.8, 7.4, 16.0), (1.8, 7.4, 18.8), 1.3, lg, 8, 0.3), rod((1.8, -7.4, 16.0), (1.8, -7.4, 18.8), 1.3, lg, 8, 0.3))
        if fine(): q.add(tube(smooth_path([(1.8, 7.4, 18.8), (-0.6, 7.8, 20.4), (-4.6, 6.6, 15.0), (-5.6, 3.0, 9.0)], R(10, 5)), 0.35, RUBBER, 4), case((-5.0, 2.4, 8.2), (1.1, 1.9, 2.4), dk, ed, 0.3)); q.add(*[put(decal(rect(3.4, 0.55, 0, 0, z), 0, cream, 0.7), (5.62, 0, 10.4), (0, 1, 0), (1, 0, 0)) for z in (1.6, -1.6)])
        return q
    def lamp_(): q = ball((1.6, 0, 21.4), 1.5, LIVE(0.8), 9, 6); q.add(glow((1.6, 0, 21.4), 3.4, LIVE(), 0.25, 10)); return q
    def spare(): q = Part(); q.add(*[ball((1.8, s * 7.4, 19.6), 1.15, LIVE(0.8), 8, 5) for s in (-1, 1)]); return q
    return lambda: dict(body=body(), lamp=lamp_(), spare=spare())



# --- The pylons -----------------------------------------------------------------------------------------------------------------

def pylon(med):
    pl, hi, dk, st = lighter(look('PyPlate', 0.55), 0.08), look('PyPlateHi', 0.7), look('PyDark', 0.4), look('PySteel', 0.85); mid = pl.mix(hi, 0.45); role = look('PyHeal') if med else look('EngSlow'); lit_ = shine(role); hot = look('PyHealHot') if med else lighter(role, 0.65)
    def leg():  # from its hinge (r 13, z 6) to its pad (r 28, the ground)
        q = side_([(-2.2, -2.0), (0, 2.6), (5, 3.0), (13.4, -1.6), (15.2, -4.4), (12.4, -4.4), (4.4, -1.8)], 4.4, mid, hi, 0.6); q.add(side_([(1.6, 2.5), (5.2, 3.9), (11.6, 0.4), (4.8, 1.6)], 2.0, role, lighter(role, 0.3), 0.3), rod((-0.4, -3.3, 0), (-0.4, 3.3, 0), 1.7, st, 9, 0.4), prism(ngon(5.5, 6) + [15, 0], -6, -4.4, dk, mid, 0.5), prism(ngon(3.4, 6) + [15, 0], -4.4, -3.4, pl, hi, 0.4)); return q
    def base():
        q = prism(ngon(20.4, 6, pi / 6), 3.0, 7.2, mid, hi, 0.9); q.add(prism(ngon(15, 6, pi / 6), 0.6, 3.2, dk, mid, 0.4, False), prism(ngon(16.4, 6, pi / 6), 7.2, 8.4, pl, hi, 0.5, False))
        q.add(rivets([(17.8 * math.cos(a), 17.8 * math.sin(a), 7.2) for a in ang(6, pi / 6)], st, 0.9))
        q.add(hoop((0, 0, 8.4), (0, 0, 1), 13.0, 1.3, dk, 26, 4, 0.5)); q.add(turned([(8, 9.6, pl), (9.2, 9.0, hi), (9.8, 7.4, dk), (14.4, 5.4, st), (15.0, 4.6)], 16).turn('y', -pi / 2))
        for a in ang(3, -pi / 2): c, s_ = math.cos(a), math.sin(a); q.add(case((0, 0, 0), (2.0, 4.0, 1.0), dk, hi, 0.4).turn('z', a).move(16.3 * c, 16.3 * s_, 7.8), side_([(5.0, 9), (9.4, 9), (5.6, 13.6)], 1.6, mid, hi, 0.4).turn('z', a))
        return q
    def ring(): return hoop((0, 0, 9.1), (0, 0, 1), 13.0, 0.75, shine(role, 1.0, 0.8), 26, 4, 0.6)
    def lamp_(): return ball((0, 0, 0), (1.3, 1.3, 0.9), LIVE(1.0), 8, 5)
    def head_med():  # turns to its patient about 0; its lens 27 out at z 21
        q = Part(); q.add(stack([(14.6, ngon(7.6, 12), dk), (16.0, ngon(9.6, 12), WHITE), (22.6, ngon(9.6, 12), lighter(WHITE, 0.5)), (25.0, ngon(7.4, 12), WHITE)]), hoop((0, 0, 16.6), (0, 0, 1), 9.7, 0.7, pl, 20, 4)); q.add(prism(cross(5.8, 1.9), 25.0, 26.0, role, lighter(role, 0.4), 0.35, False))
        q.add(rod((5.0, 0, 21), (12.6, 0, 21), 4.0, pl, 12, 0.7, hi), rod((12.0, 0, 21), (22.0, 0, 21), 2.7, WHITE, 12, 0.4), *[rod((x, 0, 21), (x + 1.2, 0, 21), 3.3, mid, 12, 0.3, hi) for x in (14.2, 17.4)], turned([(20.6, 2.9, dk), (22, 4.0, hi), (25.6, 4.4, pl), (26.4, 4.1, dk), (26.4, 2.9, VOID), (25.4, 2.6)], 12, (0, 0, 21), cap1=False), ball((25.8, 0, 21), (1.0, 2.5, 2.5), shine(hot), 10, 6))
        for y in (-1, 1): q.add(rod((1.0, y * 8.2, 20), (14, y * 3.0, 21), 0.9, st, 6), case((-5.6, y * 7.4, 19.4), (3.0, 1.6, 2.6), mid, hi, 0.5), put(decal(cross(2.2, 0.75), 0, role), (0.4, y * 9.36, 19.4), (1, 0, 0), (0, y, 0)))
        q.add(rod((-8.6, 0, 17), (-8.6, 0, 24), 2.6, pl, 10, 0.5, hi), rod((-8.6, 0, 18.4), (-8.6, 0, 22.4), 2.75, lit_, 10)); return q
    def head_drag():  # a dish of three coils round a caged spark: it spins about 0
        q = turned([(14.4, 6.0, dk), (15.4, 10.0, mid), (17.4, 10.8, hi), (18.0, 10.0, dk), (16.6, 5.0, pl), (17.4, 2.0)], 18, cap1=False).turn('y', -pi / 2)
        for i, a in enumerate(ang(3)):
            c, s_ = math.cos(a), math.sin(a); u = lambda x, y, z: (x * c - y * s_, x * s_ + y * c, z); A = [(8.6 * math.cos(a + t), 8.6 * math.sin(a + t), 18.6) for t in np.linspace(-0.62, 0.62, R(9, 4))]
            q.add(tube(A, 1.7, Mat(0.70, 0.43, 0.24, 0.9), 7)); q.add(*[hoop(A[k], np.subtract(A[min(k + 1, len(A) - 1)], A[max(k - 1, 0)]), 1.85, 0.35, lighter(Mat(0.70, 0.43, 0.24), 0.3, gloss=0.9), 9, 3) for k in range(1, len(A) - 1, 1)] if best() else [])
            q.add(tube(smooth_path([u(9.8, 6.6, 17.0), u(9.4, 7.0, 22), u(5.6, 4.0, 27.4), u(2.0, 1.4, 28.2)], R(8, 4)), [1.5, 1.4, 1.3, 1.1, 1.0, 0.8, 0.6, 0.45][:R(8, 4)] if R(8, 4) == 8 else 1.0, mid.mix(st, 0.4), 6))
        q.add(ball((0, 0, 28.4), 1.9, st, 9, 6)); return q
    def spark(): q = ball((0, 0, 0), (3.2, 3.2, 3.2), shine(role, 1.0, 0.6), 12, 8); q.add(ball((0, 0, 0), 2.0, shine(hot, 1.0, 2.4), 9, 6), glow((0, 0, 0), 5.0, role, 0.26, 12)); return q
    return lambda: dict(leg=leg(), base=base(), ring=ring(), lamp=lamp_(), head=head_med() if med else head_drag(), **({} if med else dict(spark=spark())))


# --- Deployable Cover -------------------------------------------------------------------------------------------------------------

def cover():
    top, worn, sd, ink, hz = look('CoverTop', 0.6), look('CoverWorn', 0.2), look('CoverSide', 0.5), look('CoverInk', 0.4), look('CoverHazard', 0.4); hi = lighter(top, 0.3); BLK = Mat(0.09, 0.095, 0.11, 0.2)
    P = [(5.0, 0.4), (6.6, 2.4), (6.6, 10.0), (4.4, 23.0), (3.4, 29.0), (1.6, 30.6), (-3.0, 30.6), (-4.4, 28.8), (-4.4, 0.4)]
    def face(z):  # how far out the front is there, and its slope
        return float(np.interp(z, [2.4, 10, 23, 29], [6.6, 6.6, 4.4, 3.4]))
    def on_face(o, z0, d, m, b):  # paint on the front: (y, up from z0)
        o = ccw(o); return Part(np.array([(face(z0 + v) + d, u, z0 + v) for u, v in o]), [tuple(range(len(o)))], on(m, b))
    def panel(bent):
        w = 10.0; m = worn if bent else top; e = lighter(worn, 0.22) if bent else hi; f = [(x, z) for x, z in P]; s0 = side_(f, 2 * w - 0.5, m, e, 0.7); q = Part()
        if bent:  # its corner shot away, its top beaten back and down
            def beat(x, y, z): k = ss(10, 30, z); d = math.exp(-((y - 3) ** 2 + (z - 17) ** 2) / 26); return (x - 2.6 * k - (2.2 * d if x > 0 else 0), y + 0.9 * k * math.sin(z * 0.3), z - k * (2.4 + 2.6 * ss(-2, 9, y)))
            G = [[(np.interp(z, [0.4, 2.4, 10, 23, 29.6], [5, 6.6, 6.6, 4.4, 3.2]), y, z) for y in np.linspace(-w + 0.3, w - 0.3, R(9, 4))] for z in np.linspace(0.4, 29.6, R(11, 5))]; s0 = side_([(x - 0.7 if x > 0 else x, z) for x, z in f], 2 * w - 0.5, darker(m, 0.45), e, 0.7).warp(beat); q.add(surf(G, m, 0.6, m, False, (-20, 0, 15), walls='tbs').warp(beat))
        q.add(s0); B = (lambda t: t.warp(beat)) if bent else (lambda t: t)
        q.add(B(case((-0.7, 0, 31.0), (4.6, w - 0.3, 1.1), ink if bent else sd, sd if bent else lighter(sd, 0.3), 0.5)))
        q.add(B(front([(-w + 1.0, 1.6), (w - 1.0, 1.6), (w - 1.0, 9.4), (-w + 1.0, 9.4)], 6.3, 7.5, sd, lighter(sd, 0.25), 0.5)))
        for x0 in (-7.6, -2.6, 2.4): o = [(x0, 2.8), (x0 + 2.6, 2.8), (x0 + 5.2, 8.2), (x0 + 2.6, 8.2)]; q.add(B(Part(np.array([(7.6, u, v) for u, v in ccw(o)]), [(0, 1, 2, 3)], on(hz if not bent else hz.mix(worn, 0.55), 0.6))))
        q.add(B(on_face(rect(w - 2.6, 5.4, 1.6, 0, 5.8), 11.4, 0.12, lighter(m, 0.10), 0.4)), B(on_face(rect(w - 3.4, 4.6, 1.4, 0, 5.8), 11.4, 0.2, m, 0.6)))
        q.add(rivets([B(Part(np.array([[face(z) + 0.1, y, z]]))).v[0] for y in (-w + 1.6, w - 1.6) for z in (12.4, 19, 26.6)], hi, 0.75, (1, 0, 0.15)))
        q.add(B(side_([(-4.2, 3), (-7.2, 3), (-7.2, 4.4), (-4.6, 26), (-4.2, 26)], 1.8, sd, lighter(sd, 0.25), 0.4)))
        if bent and fine():  # holes and the bright metal round them, a crack
            for y, z, r in ((-4.2, 21, 1.5), (3.4, 16.2, 2.1), (-2.0, 13.2, 1.1), (6.2, 22.6, 1.2)): p = Part(np.array([[face(z) + 0.1, y, z]])).warp(beat).v[0]; q.add(put(decal(star5(r * 1.7, 0.3 * y, 0.72), 0, hi.mix(worn, 0.35), 0.8), p + np.array([0.25, 0, 0]), (0, 1, 0), (1, 0, 0.16)), put(decal(ngon(r, 7, y), 0, SOOT, 1.2), p + np.array([0.35, 0, 0]), (0, 1, 0), (1, 0, 0.16)))
        return q
    def post():
        q = turned([(0, 4.4, sd), (1.4, 4.4, lighter(sd, 0.3)), (2.0, 3.2, sd), (30.6, 2.8, lighter(sd, 0.3)), (31.2, 3.7, hz), (33.4, 3.7, lighter(hz, 0.4)), (34.2, 2.8, hz), (34.6, 0.8)], 10).turn('y', -pi / 2)
        if fine(): q.add(*[turned([(z, 3.45, BLK), (z + 1.6, 3.45)], 10, cap0=False, cap1=False).turn('y', -pi / 2) for z in (8, 14, 20)])
        return q
    def arm():  # a side wall, back from its post along -x: 31 long as modelled
        q = side_([(-1, 0.4), (-28.6, 0.4), (-31, 3), (-31, 17), (-27, 24.6), (-1, 28.6)], 5.6, top, hi, 0.8); q.add(side_([(-3, 3), (-27.4, 3), (-28.6, 4.4), (-28.6, 9), (-3, 9)], 6.8, sd, lighter(sd, 0.25), 0.4), side_([(-1, 28.4), (-27.2, 24.4), (-31.2, 16.8), (-31.8, 17.6), (-27.8, 26.4), (-1, 30.6)], 7.2, sd, lighter(sd, 0.3), 0.4))
        for s in (-1, 1): q.add(rivets([(x, s * 2.85, z) for x in (-5, -15, -25) for z in (12, 20)], hi, 0.75, (0, s, 0))); q.add(*[put(decal([(x, -2.4), (x + 2.6, -2.4), (x + 5.4, 2.4), (x + 2.8, 2.4)], 0, hz), (-28 if s < 0 else -3, s * 3.46, 6), (1, 0, 0) if s < 0 else (-1, 0, 0), (0, s, 0)) for x in ((1, 7, 13, 19) if fine() else ())])
        q.add(prism(rect(4.6, 4.6, 1.4) + [-27.6, 0], 0, 1.4, sd, lighter(sd, 0.3), 0.4), rod((-27.6, 0, 1), (-27.6, 0, 3.4), 2.0, hi, 6, 0.4)); return q
    def strut(): q = rod((-4, 0, 21), (-15.5, 0, 1.2), 1.25, sd, 7); q.add(rod((-9, 0, 12.4), (-15.5, 0, 1.2), 1.75, sd, 8, 0.3), prism(rect(3.4, 2.6, 0.8) + [-15.8, 0], 0, 1.2, sd, lighter(sd, 0.3), 0.3), case((-4.6, 0, 21.4), (1.2, 2.2, 2.0), sd, lighter(sd, 0.3), 0.4)); return q
    def led(): q = case((-5.3, 0, 23.4), (0.6, 27, 0.75), LIVE(0.8), LIVE(0.8), 0); return q
    def crack():  # down the front of a panel
        q = Part()
        for L in ([(-3, 25), (0.8, 20.6), (-1.6, 17.2), (2.2, 12.6)], [(0.8, 20.6), (4.4, 18.4), (5.4, 15.4)], [(-1.6, 17.2), (-5.4, 14.6)]): q.add(tube([(face(z) + 0.16, y, z) for y, z in L], np.linspace(0.55, 0.12, len(L)), on(BLK, 0.9), 4, flat=1.0))
        return q
    return lambda: dict(panel=panel(False), bent=panel(True), post=post(), arm=arm(), strut=strut(), led=led(), crack=crack())


# --- What drops from the sky: the crates, the chute, the rocket pod -------------------------------------------------------------------

def chute(m1, m2, r=30.0, foot=(20, 16, 25), top=70.0, mark=None, line=CREAM):
    """Over a crate that stands on 0: ten gores, their hem scalloped, a cord from each corner."""
    n = 10; k = 4 if best() else 2; cols = n * k; q = Part(); rows = R(9, 4); G = []
    for i in range(rows):
        u = i / (rows - 1); a = 0.08 + (pi * 0.52) * u; row = []
        for j in range(cols): t = tau * j / cols; puff = abs(math.sin(n * t / 2)); rr = r * math.sin(a) * (0.93 + 0.09 * puff); z = top + r * 0.66 * math.cos(a) - (0 if u < 0.99 else 2.4 * (1 - puff)) + 1.4 * u * puff; row.append((rr * math.cos(t), rr * math.sin(t), z))
        G.append(row)
    q = surf(G, m1, 0.5, darker(m1, 0.35), True, (0, 0, top - 20)); f = (rows - 1) * cols
    for i in range(rows - 1):
        for j in range(cols):
            if (j // k) % 2:
                q.m[i * cols + j] = m2; q.m[f + i * cols + j] = darker(m2, 0.35)
    q.add(turned([(0, 2.4, darker(m1, 0.3)), (0.8, 2.0)], 10).turn('y', -pi / 2).move(0, 0, top + r * 0.66 - 0.2))
    if mark is not None: q.add(*[Part(np.array([(x, y, top + r * 0.66 * math.sqrt(max(0, 1 - (x * x + y * y) / (r * r * 1.02))) + 0.75) for x, y in o]), [tuple(range(len(o)))], on(mark, 0.8)) for o in ([(3, -3), (3, 3), (-3, 3), (-3, -3)], [(3, -3), (10, -3), (10, 3), (3, 3)], [(-10, -3), (-3, -3), (-3, 3), (-10, 3)], [(-3, 3), (3, 3), (3, 10), (-3, 10)], [(-3, -10), (3, -10), (3, -3), (-3, -3)])])
    if fine():
        for j in range(n): t = tau * j / n; c, s = math.cos(t), math.sin(t); q.add(tube([(r * 0.93 * c, r * 0.93 * s, top - 3), (foot[0] * (0.85 if c > 0 else -0.85) * 0.6 + c * 3, foot[1] * (1 if s > 0 else -1) * 0.5 + s * 3, foot[2] + 12)], 0.24, line, 3, False, False))
    else: q.add(*[tube([(r * 0.9 * math.cos(t), r * 0.9 * math.sin(t), top - 3), (4 * math.cos(t), 4 * math.sin(t), foot[2] + 12)], 0.3, line, 3, False, False) for t in ang(4, pi / 4)])
    q.add(*[tube([(sx * foot[0] * 0.9, sy * foot[1] * 0.9, foot[2]), (sx * 1.6, sy * 1.6, foot[2] + 13)], 0.4, line, 4, False, False) for sx in (-1, 1) for sy in (-1, 1)], ball((0, 0, foot[2] + 13), 2.0, CHROME, 8, 5)); return q


def crate_sides(w, h, t, m, md, strap, st, stripe=None, sign=None):
    """A crate `w` by `h` (halves) and `t` tall as four walls hinged at their feet, each with its share of the lid hinged at its top: {name: piece}. Up along z, out along x."""
    e = lighter(m, 0.26); out = {}
    def wall(y):
        q = case((-0.9, 0, t / 2), (0.9, y - 0.4, t / 2 - 0.2), m, e, 0.4, 0); o = 0.7
        q.add(*[case((0.3, 0, z), (0.9, y - 0.1, 1.9), md, lighter(md, 0.3), 0.45) for z in (2.0, t - 2.0)], *[case((0.3, s * (y - 2.0), t / 2), (0.95, 2.0, t / 2 - 0.1), md, lighter(md, 0.3), 0.45) for s in (-1, 1)])
        q.add(case((0.75, 0, t / 2), (0.75, 2.3, t / 2 + 0.2), strap, lighter(strap, 0.2), 0.3), case((1.5, 0, t * 0.62), (0.7, 2.9, 2.0), st, lighter(st, 0.4), 0.4), case((2.1, 0, t * 0.62), (0.3, 1.5, 0.9), strap, None, 0.2))
        q.add(put(decal(rect(y - 4.6, t / 2 - 4.6, 1.5), 0, darker(m, 0.18), 0.4), (-1.86, 0, t / 2), (0, -1, 0), (-1, 0, 0)))
        if fine(): q.add(rivets([(1.2, s * (y - 2.0), z) for s in (-1, 1) for z in (2.0, t - 2.0)], st, 0.8, (1, 0, 0)), *[rod((0.2, s * (y - 7.4), 0.3), (0.2, s * (y - 3.8), 0.3), 0.95, st, 7) for s in (-1, 1)])
        if sign and fine(): q.add(*[put(decal(o_, 0, c_, 0.6), (0.14, s * (y * 0.5 + 0.2), t / 2), (0, 1, 0), (1, 0, 0)) for s in (-1, 1) for o_, c_ in sign])
        return q
    def lid(y, d, y2):  # out from its hinge toward the middle: along -x, the crate's middle at -d
        a = [(-0.2, -y + 0.3), (-0.2, y - 0.3), (-d + 0.1, y2), (-d + 0.1, -y2)] if y2 > 0.5 else [(-0.2, -y + 0.3), (-0.2, y - 0.3), (-d + 0.15, 0)]; q = prism(a, 0, 1.7, m, e, 0.45); a = np.array(a)
        q.add(prism([(-0.4, -y + 1), (-0.4, y - 1), (-4.2, y - 4.6 * y / d), (-4.2, -y + 4.6 * y / d)], 1.6, 2.4, md, lighter(md, 0.3), 0.3, False)); q.add(prism([(0.4, -2.3), (0.4, 2.3), (-d + 0.4 + (2.3 * d / y if y2 <= 0.5 else 0), 2.3), (-d + 0.4 + (2.3 * d / y if y2 <= 0.5 else 0), -2.3)], 1.6, 2.9, strap, lighter(strap, 0.2), 0.3, False))
        if stripe is not None: q.add(*[decal([(-6.0, s * 4.6), (-6.0, s * (y - 7.4 * y / d - 1.2)), (-9.0, s * (y - 10.4 * y / d - 1.2)), (-9.0, s * 4.6)], 1.76, stripe) for s in (-1, 1) if y - 10.4 * y / d > 6])
        return q
    out['sideX'] = wall(h); out['sideY'] = wall(w); out['lidX'] = lid(h, w, 0.0); out['lidY'] = lid(w, h, w - h) if w - h > 0.5 else lid(w, h, 0.0); return out


def kit_case(l, w, h, body, sign, trim=None):
    """A first-aid case lying shut, its foot at 0: a cross on its lid."""
    trim = trim or Mat(0.62, 0.66, 0.70, 0.5); e = lighter(body, 0.6); q = case((0, 0, h * 0.30), (l, w, h * 0.30), body, e, 0.55, 1.5); q.add(case((0, 0, h * 0.80), (l, w, h * 0.22), body, e, 0.6, 1.5), case((0, 0, h * 0.6), (l * 0.985, w * 0.985, h * 0.05), trim, None, 0, 1.4))
    q.add(prism(cross(w * 0.60, w * 0.20), h * 1.02, h * 1.02 + 0.45, sign, lighter(sign, 0.3), 0.2, False)); q.add(*[case((s * l * 0.55, -w - 0.1, h * 0.60), (l * 0.09, 0.5, h * 0.14), CHROME, None, 0.15) for s in (-1, 1)])
    q.add(tube(smooth_path([(-l * 0.34, -w, h * 0.55), (-l * 0.32, -w - 2.3, h * 0.60), (l * 0.32, -w - 2.3, h * 0.60), (l * 0.34, -w, h * 0.55)], R(9, 5)), 0.62, Mat(0.17, 0.18, 0.21, 0.4), 6)); q.add(*[case((sx * (l - 1.1), sy * (w - 1.1), h * 0.5), (1.5, 1.5, h * 0.42), trim, lighter(trim, 0.3), 0.4) for sx in (-1, 1) for sy in (-1, 1)] if best() else []); return q


def supply_crate():
    m, md, sp = look('SupplyOlive', 0.25), look('SupplyOliveDark', 0.25), look('SupplyStrap', 0.15); gr = Mat(0.16, 0.62, 0.34, 0.4); st = Mat(0.55, 0.58, 0.60, 0.9); wh = Mat(0.90, 0.92, 0.88, 0.3); lin = Mat(0.86, 0.82, 0.70, 0.05)
    def floor():
        q = case((0, 0, 1.2), (20.6, 16.6, 1.2), md, m, 0.5, 1); q.add(*[case((0, y, 2.6), (19.6, 1.6, 0.5), sp, None, 0.2) for y in (-13, 0, 13)] if fine() else [])
        for s in (-1, 1): q.add(kit_case(8.2, 6.0, 8.6, WHITE, gr).turn('z', s * 0.10 + pi * (s > 0)).move(s * 9.8, 2.4 * s, 3.0))
        q.add(kit_case(6.4, 4.8, 6.4, wh, gr).turn('z', 0.5).move(-8.6, 6.0, 12.2) if best() else Part()); q.add(*[rod((x, y - 2.6, z), (x, y + 2.6, z), 2.5, lin, 10, 0.4, lighter(lin, 0.3)) for x, y, z in ((3.4, 12.0, 5.4), (8.8, 12.4, 5.4), (6.2, 12.2, 9.7))], *[rod((x, -12.6, 3), (x, -12.6, 10.4), 2.0, Mat(0.30, 0.78, 0.48, 0.9), 9, 0.4) for x in (-3.4, 1.4)], *[rod((x, -12.6, 10.2), (x, -12.6, 12.4), 1.2, WHITE, 8, 0.2) for x in (-3.4, 1.4)]); return q
    sign = [(rect(5.4, 5.4, 1.4), wh), (cross(3.9, 1.35), gr)]
    return lambda: dict(floor=floor(), chute=chute(Mat(0.86, 0.90, 0.95, 0.15), Mat(0.36, 0.60, 0.46, 0.15), mark=gr), **crate_sides(22, 18, 24, m, md, sp, st, wh, sign))


def armor_crate():
    m, md, sp, steel = look('VestMetal', 0.7), look('VestMetalDark', 0.6), look('VestStrap', 0.2), look('VestSteel', 0.8); m = lighter(m, 0.06); st = Mat(0.62, 0.67, 0.74, 0.95); foam = Mat(0.12, 0.13, 0.15, 0.03)
    shield = [(-4.6, 4.6), (0, 6.4), (4.6, 4.6), (4.4, -1.4), (0, -6.4), (-4.4, -1.4)]; chev = [(-3.2, -0.4), (0, 2.2), (3.2, -0.4), (3.2, 1.8), (0, 4.4), (-3.2, 1.8)]
    def floor():
        q = case((0, 0, 1.3), (24.6, 20.6, 1.3), md, m, 0.5, 1); q.add(case((0, 0, 4.0), (22.6, 18.6, 1.6), foam, lighter(foam, 0.12), 0.8, 2)); q.add(prism(np.array([(9, -11), (12, -4), (12, 4), (9, 11), (-3, 12.6), (-12, 11), (-12, -11), (-3, -12.6)]), 5.6, 5.8, SOOT, None, 0), *[case((16.6, y, 5.9), (3.0, 4.6, 0.5), steel, lighter(steel, 0.4), 0.3) for y in (-9, 9)], *[case((-17, y, 5.9), (2.6, 3.4, 0.5), m, st, 0.3) for y in (-10, 0, 10)]); return q
    def vest():  # standing on 0, its front to x: 24 across, 26 high
        cl, pt = look('VestCloth', 0.06), look('VestPlate', 0.45); cl = lighter(cl, 0.05); tr = steel; q = Part()
        S = [(1.2, 11.6, 6.0), (5, 11.8, 6.4), (11, 11.0, 6.6), (16, 10.4, 6.4), (19.4, 10.0, 5.6), (21.4, 8.8, 4.2)]; n = R(30, 10); q.add(skin([oval(0, 0, z, d, w, n, 2.8) for z, w, d in S], cl))
        q.add(skin([oval(0, 0, z, d, w, n, 2.8) for z, w, d in ((0.6, 11.8, 6.2), (1.0, 12.1, 6.5), (2.2, 12.2, 6.6), (2.6, 11.9, 6.3))], tr))
        for s in (-1, 1): q.add(tube(smooth_path([(4.6, s * 6.6, 18.6), (3.8, s * 6.4, 24.0), (0, s * 6.2, 26.2), (-3.8, s * 6.4, 24.0), (-4.6, s * 6.6, 18.6)], R(9, 5)), 2.3, cl, 7, up=(0, 1, 0), flat=0.9), case((5.4, s * 6.5, 18.6), (0.9, 2.1, 1.3), st, None, 0.3))
        o = [(-6.8, 5.6), (-5.6, 4.6), (5.6, 4.6), (6.8, 5.6), (6.6, 14.4), (4.2, 17.6), (-4.2, 17.6), (-6.6, 14.4)]
        q.add(front(o, 5.6, 8.2, pt, lighter(pt, 0.4), 0.7), front(ccw(o) * [0.94, 0.94] + [0, 0.4], -8.0, -5.6, pt, lighter(pt, 0.3), 0.5, True), front(np.array(chev) * 0.95 + [0, 9.8], 8.1, 8.6, tr, lighter(tr, 0.5), 0.2)); q.add(*[case((6.6, y, 3.4), (1.7, 1.9, 2.4), lighter(cl, 0.10), None, 0.5) for y in (-8.4, -4.0, 4.0, 8.4)]); q.add(*[case((0, s * 11.6, z), (4.6, 0.9, 1.2), sp, lighter(sp, 0.2), 0.3) for s in (-1, 1) for z in (7, 12)]); return q
    return lambda: dict(floor=floor(), vest=vest(), chute=chute(Mat(0.34, 0.39, 0.46, 0.15), steel.but(gloss=0.15), 32.0, (24, 20, 27), 76.0, None, Mat(0.75, 0.80, 0.86)), **crate_sides(26, 22, 26, m, md, sp, st, None, [(shield, steel), (chev, md)]))


def rocket_pod():
    st, sd, ol, old, oll, org = look('RdSteel', 0.7), look('RdSteelDark', 0.5), look('RdOlive', 0.35), look('RdOliveDark', 0.3), look('RdOliveLight', 0.3), look('RocketOrange', 0.4); hi = lighter(st, 0.35)
    # a petal's middle line from its hinge (r 15.6, z 4) as it stands shut: out, up, half as wide
    PT = [(0, 0, 15.0), (2.4, 5, 15.8), (3.0, 11, 15.4), (1.8, 17, 13.6), (-1.6, 22.4, 10.4), (-7.0, 26.4, 5.8), (-13.2, 28.4, 0.8)]
    def petal():
        k = R(13, 6); u = np.linspace(0, 1, len(PT)); v = np.linspace(0, 1, k); A = np.array([[np.interp(t, u, [p[j] for p in PT]) for j in range(3)] for t in v]); cols = R(9, 4)
        bow = lambda f, w: 0.16 * w * (1 - f * f); G = [[(a[0] + bow(f, a[2]) - 0.0, f * a[2], a[1]) for f in np.linspace(-1, 1, cols)] for a in A]; q = surf(G, st, 1.5, sd, False, (-16, 0, 10), walls='tbs')
        def strip(f0, f1, i0, i1, d, m, b): H = [[(A[i][0] + bow(f, A[i][2]) + d, f * A[i][2], A[i][1] + d * 0.4) for f in np.linspace(f0, f1, 3)] for i in range(i0, i1 + 1)]; return surf(H, on(m, b), 0.1, None, False, (-16, 0, 10))
        for f in (-1, 1): q.add(tube([(a[0] + 0.1, f * a[2], a[1]) for a in A], 0.95, hi, 5))
        q.add(tube([(a[0] + bow(0, a[2]) + 0.4, 0, a[1] + 0.2) for a in A[:-1]], [1.3] * (k - 2) + [0.5], hi, 5)); a, b = int(k * 0.42), int(k * 0.62); q.add(strip(-0.94, -0.10, a, b, 0.14, org, 0.6), strip(0.10, 0.94, a, b, 0.14, org, 0.6))
        q.add(rod((-0.2, -13.6, 0), (-0.2, 13.6, 0), 1.6, sd, 8, 0.3, hi), *[case((-1.6, y, 9), (0.8, 1.3, 6.4), sd.mix(st, 0.4), hi, 0.3) for y in ((-6.5, 6.5) if fine() else ())]); q.add(rivets([(A[2][0] + bow(f, A[2][2]) + 0.1, f * A[2][2], A[2][1]) for f in (-0.8, -0.4, 0.4, 0.8)], hi, 0.8, (1, 0, 0.1))); return q
    def core():
        q = prism(ngon(21, 8, pi / 8), 0.4, 4.4, sd, st, 0.9); q.add(prism(ngon(15.4, 8, pi / 8), 4.4, 6.2, st.mix(sd, 0.5), hi, 0.6, False), hoop((0, 0, 6.2), (0, 0, 1), 11.4, 0.7, shine(org, 1.0, 0.5), 22, 4, 0.5))
        for a in ang(4): c, s = math.cos(a), math.sin(a); q.add(case((0, 0, 0), (2.4, 3.4, 2.8), sd, st, 0.6).turn('z', a).move(19 * c, 19 * s, 4.8), turned([(0, 1.7, st), (3.4, 2.4, sd), (3.5, 1.8, VOID), (1.4, 1.2)], 9, cap1=False).turn('y', pi / 2).turn('z', a).move(18.4 * c, 18.4 * s, 4.0))
        return q
    def rack():  # rises out of the core: two cradles on a post, their hollows at z 0
        q = rod((0, 0, -22), (0, 0, -7), 2.6, CHROME, 9); q.add(case((3.4, 0, -7.0), (17, 2.6, 1.4), sd, st, 0.5)); q.add(*[front([(-7.6, -7.6), (7.6, -7.6), (9.0, 1.6), (6.6, 1.6), (4.8, -4.4), (-4.8, -4.4), (-6.6, 1.6), (-9.0, 1.6)], x - 1.6, x + 1.6, sd.mix(st, 0.35), hi, 0.4, True) for x in (-9.5, 16.5)]); return q
    def launcher():  # along x, its grip under 0: the muzzle ring ends at 45, the flare at -37
        q = turned([(-37, 9.4, old), (-36, 9.6, ol), (-30, 6.6, old), (-29, 6.5, ol), (-19, 6.5, org), (-16, 6.5, ol), (27, 6.5, org), (31.5, 6.5, ol), (39, 6.5, sd), (40, 7.6, st), (44, 7.6, sd), (45, 7.0, sd), (45, 5.4, VOID), (36, 5.2)], 16, cap0=False, cap1=False); q.add(turned([(-31, 4.4, VOID), (-37, 8.6)], 16, cap0=True, cap1=False)); q.add(*[turned([(x - 0.9, 6.5, old), (x - 0.6, 7.1, oll), (x + 0.6, 7.1, old), (x + 0.9, 6.5)], 16, cap0=False, cap1=False) for x in (-24.6, -8, 12, 24)])
        q.add(case((0, -7.8, 4.6), (6.4, 2.2, 2.4), sd, st, 0.6), rod((6.0, -8.2, 5.0), (8.8, -8.2, 5.0), 2.4, sd, 10, 0.4, st), put(ball((0, 0, 0), (0.6, 1.7, 1.7), shine(RD_LENS), 8, 5), (8.8, -8.2, 5.0), (1, 0, 0), (0, 0, 1)), rod((0, -6.0, 3.6), (0, -7.4, 4.4), 1.4, sd, 6))
        q.add(side_([(-1.8, -6), (1.8, -6), (0.6, -13.4), (-3.0, -13.4)], 3.2, sd, st, 0.5), side_([(12, -6), (15, -6), (14.6, -12.4), (11.6, -12.4)], 3.0, sd, st, 0.5), tube(smooth_path([(3.2, 0, -6.4), (3.8, 0, -9.0), (1.2, 0, -10.2)], R(6, 3)), 0.5, st, 5), case((-8, 0, 7.6), (9, 1.4, 1.2), old, oll, 0.4)); q.add(*[put(decal(rect(5.4, 0.8), 0, oll), (3, s * 6.62, 0.6), (-s, 0, 0), (0, s, 0)) for s in (-1, 1)] if best() else []); return q
    def warhead(): return turned([(38, 4.6, sd), (43, 4.6, org), (45.6, 5.2, lighter(org, 0.25)), (48, 5.0, org), (52.5, 2.6, hi), (55, 0.6, hi)], 12, cap0=False)
    def burn():  # its fire, streaming up off it
        f = lambda r, h, m, n: solid_out(lathe([(r * 0.10, r * 0.55), (r * 0.45, r * 0.95), (h * 0.22, r), (h * 0.45, r * 0.72), (h * 0.72, r * 0.34), (h, 0.03)], m, n, True, False)).turn('y', -pi / 2)
        q = f(13.0, 46.0, shine(org, 0.42, 0.3), 14); q.add(f(9.4, 32.0, shine(org.mix(look('RdHot'), 0.45), 0.6, 0.9), 12), f(5.4, 19.0, shine(look('RdHot'), 0.95, 1.6), 10)); return q
    def rocket():  # in flight, along x, about its middle: the same warhead on a finned body, its nozzle at -19
        q = turned([(-19, 3.4, sd), (-15.5, 2.6, st), (-15, 4.2, old), (-14, 4.9, ol), (-5, 4.9, org), (-2.6, 4.9, ol), (7, 4.9, oll), (8.2, 5.3, sd), (9.6, 5.3, org), (11, 5.9, lighter(org, 0.25)), (14, 5.6, org), (20, 2.8, hi), (23, 0.6, hi)], 14, cap0=False)
        q.add(turned([(-15.6, 1.4, VOID), (-19, 2.9)], 14, cap0=True, cap1=False))
        for a in ang(4, pi / 4): q.add(side_([(-16.6, 4.2), (-7.0, 4.4), (-13.4, 11.2), (-18.6, 11.2)], 0.9, old, oll, 0.25).turn('x', a), side_([(1.6, 4.6), (6.4, 4.6), (2.6, 7.6), (0.8, 7.6)], 0.7, sd, st, 0.2).turn('x', a))
        return q
    return lambda: dict(petal=petal(), core=core(), rack=rack(), launcher=launcher(), warhead=warhead(), burn=burn(), rocket=rocket())


RD_LENS = Mat(1.0, 0.45, 0.25)



# --- The Attack Helicopter ----------------------------------------------------------------------------------------------------------

def camo(q, dark, at=0.52, size=11.0, seed=3.0, only=None):
    """Patches of a second colour, a face at a time."""
    def patch(c, m):
        if only is not None and m is not only: return m
        x, y, z = c / size; n = math.sin(x * 2.1 + seed) * math.cos(y * 1.7 + seed * 1.3) + 0.6 * math.sin(x * 3.7 - y * 2.9 + z * 2.0 + seed) + 0.35 * math.sin(z * 5.1 + x * 1.3)
        return dark if n > at else m
    return q.paint(patch)


def helicopter():
    """The mast at 0, its belly 20 under it: hung in the air by the pose, nose to x."""
    bd, dk, gl, bl = look('HeliBody', 0.35), look('HeliDark', 0.3), look('HeliGlass', 1.0), look('HeliBlade', 0.4); lt = lighter(bd, 0.16); ed = lighter(bd, 0.34); mt = Mat(0.24, 0.26, 0.25, 0.8); mk = Mat(0.11, 0.12, 0.11, 0.5); warn = Mat(0.86, 0.66, 0.20, 0.3)
    def body():
        S = [(-20, 5.0, 4.6, 5.0), (-14, 4.0, 8.4, 8.6), (-4, 2.4, 12.6, 11.8), (8, 0.8, 14.6, 13.2), (20, -0.6, 14.4, 12.6), (32, -2.4, 12.2, 10.6), (42, -4.4, 9.2, 8.2), (50, -6.2, 5.6, 5.2), (54, -7.0, 2.2, 2.2)]
        n = sides(20); U = np.linspace(0, 1, R(17, 7)); X = [np.interp(U, np.linspace(0, 1, len(S)), [q[j] for q in S]) for j in range(4)]; t = np.arange(n) * tau / n; c, s_ = np.cos(t), np.sin(t); pw = 0.74; c, s_ = np.sign(c) * np.abs(c) ** pw, np.sign(s_) * np.abs(s_) ** pw
        q = camo(skin([np.c_[np.full(n, X[0][i]), X[2][i] * c, X[1][i] + X[3][i] * s_] for i in range(len(U))], bd), dk, 0.50)
        q.add(camo(sweep([(-14, 0, 4.4), (-40, 0, 5.4), (-70, 0, 7.4), (-97, 0, 9.4)], [7.6, 5.6, 4.0, 2.8], [8.0, 5.6, 4.0, 3.0], bd, 12, p=2.6, steps=R(10, 5)), dk, 0.5))
        # the fins
        q.add(camo(side_([(-86, 9), (-98, 34), (-107, 34), (-105, 20), (-101, 7)], 2.0, bd, ed, 0.6), dk, 0.6)); q.add(prism([(-91, -16), (-88, 0), (-91, 16), (-102, 16), (-104, 0), (-102, -16)], 10.0, 11.4, bd, ed, 0.45), *[side_([(-90, 6.6), (-91.5, 16), (-102.5, 16), (-102, 6.6)], 1.0, dk, ed, 0.3, s * 16) for s in (-1, 1)], side_([(-93, 7), (-100, 7), (-102, -1), (-98, -1)], 1.4, dk, ed, 0.3)); q.add(side_([(-99.5, 28), (-101, 34.6), (-107.4, 34.6), (-106.4, 28)], 2.2, warn, lighter(warn, 0.4), 0.3)); q.add(rod((-98, 0.4, 22), (-98, 4.6, 22), 1.7, mt, 9, 0.3))
        # stub wings and what they carry
        for s in (-1, 1):
            q.add(front([(s * 11, -1.0), (s * 11, 2.2), (s * 44, 0.2), (s * 44, -1.4)], -3.6, 13.0, bd, ed, 0.6, True).warp(lambda x, y, z: (x - 0.10 * max(0, abs(y) - 11), y, z)))
            for y, r, l, m2 in ((36.5, 5.0, 13.0, mk), (22.0, 3.6, 12.0, mt)):
                q.add(side_([(-4, -6), (10, -6), (8, 0.6), (-2, 0.6)], 1.8, dk, ed, 0.3, s * y)); P = turned([(-l - 2.4, r * 0.55, mk), (-l, r * 0.9, dk), (-l + 1.6, r, bd), (l - 3, r, warn), (l - 1.8, r, bd), (l, r, ed), (l + 0.6, r * 0.9, mk), (l + 0.2, r * 0.86)], 14, (5, s * y, -9.6)); q.add(P)
                if fine(): q.add(*[put(decal(ngon(r * 0.23, 6), 0, VOID, 0.9), (5 + l + 0.35, s * y + r * 0.52 * math.cos(a) * k, -9.6 + r * 0.52 * math.sin(a) * k), (0, 1, 0), (1, 0, 0)) for k, a in [(0, 0)] + [(1, b) for b in ang(6)]])
            q.add(ball((3.6, s * 44.4, -0.5), (3.0, 1.4, 1.4), shine(Mat(0.24, 1.0, 0.42) if s > 0 else Mat(1.0, 0.23, 0.18), 1.0, 0.6), 9, 6))
        # the engines each side of the mast
        for s in (-1, 1):
            q.add(camo(turned([(-25, 3.0, mk), (-23, 4.3, dk), (-20, 5.0, bd), (-4, 5.6, bd), (5, 5.4, ed), (6.4, 4.7, mk), (6.4, 3.6, VOID), (3.0, 3.2)], 14, (0, s * 9.2, 12.0), cap1=False), dk, 0.55, only=bd)); q.add(turned([(-31.5, 3.7, mt), (-24, 3.2, mk)], 12, (0, 0, 0), cap0=False).turn('z', s * -0.22).move(0.6, s * 3.4, 12.4), vents(-14, -4, s * 9.2 - 2.6, s * 9.2 + 2.6, 17.7, 5, VOID)) if best() else q.add(rod((-31, s * 11, 12.4), (-24, s * 9.6, 12.4), 3.4, mt, 9))
        q.add(stack([(9, ngon(9.5, 10) * [1.5, 0.8], bd), (15.5, ngon(6.0, 10) * [1.6, 0.8], ed), (17.4, ngon(3.8, 10) * [1.4, 0.9], dk)])); q.add(rod((0, 0, 15), (0, 0, 22), 1.9, mt, 9))
        # the canopy: two stepped cockpits in one frame
        C = [(3.5, 8.0, 2.4, 1.2), (7.0, 10.6, 6.4, 5.4), (13, 11.6, 7.4, 6.4), (19, 10.6, 7.6, 6.4), (22.4, 7.0, 7.8, 6.2), (28, 6.2, 7.8, 6.4), (34, 4.6, 7.2, 6.0), (40, 1.4, 5.6, 4.8), (45, -2.2, 2.8, 2.4)]
        g = gl.but(); sky = np.array([0.42, 0.62, 0.70]); g0 = np.array(gl.rgb); g.ramp = lambda x, y, z: tuple(g0 + (sky - g0) * ss(8, 17, z + 0.25 * x) * 0.55)
        n2 = sides(16); t2 = np.arange(n2) * tau / n2; c2, s2 = np.cos(t2), np.sin(t2); c2, s2 = np.sign(c2) * np.abs(c2) ** 0.8, np.sign(s2) * np.abs(s2) ** 0.8; ring = lambda x, z, a, b: np.c_[np.full(n2, x), a * c2, z + b * s2]
        q.add(skin([ring(*k) for k in C], g)); arch = lambda x, z, a, b, r: tube([(x, (a + 0.05) * (math.copysign(abs(math.cos(u)) ** 0.8, math.cos(u))), z + (b + 0.05) * abs(math.sin(u)) ** 0.8) for u in np.linspace(-0.05, pi + 0.05, R(13, 6))], r, bd, 5, up=(1, 0, 0))
        q.add(*[arch(*k, r) for k, r in ((C[1], 0.8), (C[3], 0.7), (C[4], 0.9), (C[6], 0.7), ((10, 11.2, 7.0, 6.0), 0.5), ((31, 5.5, 7.6, 6.2), 0.5))]); q.add(*[tube([(x, s * a, z + b * 0.92) for x, z, a, b in (C[1:4] if k == 0 else C[4:8]) for a in (a * 0.5,)], 0.55, bd, 4) for k in (0, 1) for s in (-1, 1)], *[tube([(x, s * (a + 0.1), z) for x, z, a, b in C[1:8]], 0.9, ed, 5) for s in (-1, 1)])
        # its chin, its skids, its odds and ends
        q.add(ball((46, 0, -9.6), (4.6, 4.6, 3.4), mk, 12, 7), rod((50, 0, -3), (56, 0, -4.4), (2.2, 1.6), mk, 9, 0.0), put(ball((0, 0, 0), (0.7, 1.4, 1.4), shine(Mat(0.35, 0.85, 1.0)), 8, 5), (56, 0, -4.4), (1, 0, -0.1), (0, 0, 1)))
        for s in (-1, 1):
            q.add(tube(smooth_path([(-20, s * 13, -19.4), (-14, s * 13, -20.6), (28, s * 13, -20.6), (34, s * 13, -19.6), (37.5, s * 13, -16.4)], R(12, 6)), 1.25, mk, 7), *[tube(smooth_path([(x, s * 7, -9), (x - 1, s * 11.6, -14), (x - 1, s * 13, -20)], R(6, 3)), 1.0, dk, 6) for x in (-6, 24)])
            q.add(put(decal(star5(4.4), 0, WHITE, 0.7), (-2.0, s * 13.2, 1.8), (-s, 0, 0), (-0.13, s, 0.05)) if fine() else Part(), front([(s * 13.2, -6), (s * 14.6, -5.4), (s * 14.6, 4.8), (s * 13.2, 5.6)], 13, 25, bd, ed, 0.3, True) if best() else Part())
        if best(): q.add(rivets([(x, s * 5.2 * (1 + (x + 40) * 0.004), 8.6) for x in (-30, -45, -60, -75) for s in (-1, 1)], lt, 0.6), tube(smooth_path([(-22, 0, 10.6), (-26, 0, 17), (-30, 0, 18.6)], 5), [0.5, 0.45, 0.4, 0.3, 0.2], mk, 4), rod((-40, 0, 10), (-40, 0, 12.6), 1.4, mk, 8, 0.3))
        return q
    def rotor():
        q = turned([(20.4, 3.4, mt), (22.0, 5.0, mk), (24.6, 5.0, mt), (26.2, 2.2, mk), (27.0, 1.0)], 12).turn('y', -pi / 2)
        for a in ang(4):
            b = case((9.6, 0, 23.0), (5.4, 1.7, 1.1), mt, lighter(mt, 0.3), 0.4, 0); n = R(9, 4); X = np.linspace(14, 74, n); G = [[(x, w * 2.7 * (0.72 if x > 73 else 1.0), 23.2 - 0.0016 * (x - 14) ** 2 * 0.6 + (0.5 if w == 0 else 0.1 if abs(w) > 0.9 else 0.4)) for w in (-1, -0.4, 0.3, 1)] for x in X]; m = bl.but(); base = np.array(bl.rgb); m.ramp = lambda x, y, z: tuple(base)
            u = surf(G, m, 0.8, darker(m, 0.2), False, (44, 0, 0), walls='tbs'); u.paint(lambda c, k: warn.but(gloss=0.3) if 66 < c[0] < 71.5 else k); q.add(b.turn('z', a), u.turn('z', a))
        return q
    def blur():  # the disc the blades sweep
        n = sides(32, 14); t = np.arange(n) * tau / n; c, s_ = np.cos(t), np.sin(t); m = Mat(0.75, 0.76, 0.70, alpha=0.085, glow=True, ink=False); m2 = m.but(alpha=0.17); rr = [(10, 23.6), (40, 23.4), (66, 22.4), (75, 21.8)]; q = Part()
        for (r0, z0), (r1, z1), k in ((rr[0], rr[1], m), (rr[1], rr[2], m), (rr[2], rr[3], m2)): v = np.vstack([np.c_[r0 * c, r0 * s_, np.full(n, z0)], np.c_[r1 * c, r1 * s_, np.full(n, z1)]]); f = [(j, j + n, (j + 1) % n + n, (j + 1) % n) for j in range(n)]; q.add(Part(v, f, k), Part(v - [0, 0, 0.05], [x[::-1] for x in f], k))
        return q
    def tail():  # the tail rotor about 0, turning on y
        q = rod((0, -0.6, 0), (0, 1.8, 0), 1.9, mt, 9, 0.4)
        for a in ang(3): q.add(case((6.8, 1.2, 0), (5.2, 0.35, 1.15), bl, None, 0.2, 0).turn('y', a), case((11.2, 1.2, 0), (0.8, 0.4, 1.18), warn, None, 0).turn('y', a))
        return q
    def mount(): q = ball((0, 0, 0), (6.0, 6.0, 4.6), mk, 12, 7); q.add(case((3.4, 0, -0.6), (4.6, 3.6, 2.8), dk, ed, 0.6), case((-2.6, 4.6, 0), (3.4, 1.6, 2.4), mk, mt, 0.4)); return q
    def guns():  # three barrels on a spindle, turning on x, the muzzles at 24
        q = rod((5, 0, 0), (21, 0, 0), 1.1, mk, 7); q.add(*[barrel(4.0, 24, 1.15, mt, 2.3 * math.cos(a), 2.3 * math.sin(a), 8, 0.6) for a in ang(3)], *[rod((x, 0, 0), (x + 1.6, 0, 0), 4.0, mk, 12, 0.4, mt) for x in (6.2, 19.4)]); return q
    def strobe(): return ball((-40, 0, 13.4), (1.5, 1.5, 1.3), shine(WHITE), 8, 5)
    return lambda: dict(body=body(), rotor=rotor(), blur=blur(), tail=tail(), mount=mount(), guns=guns(), strobe=strobe(), flash=flash_(6.4, 22.0))


# --- The Airstrike's jet and its bombs ------------------------------------------------------------------------------------------------

def jet():
    """Its middle at 0, 140 long, nose to x."""
    m, lt, gl = look('AirJet', 0.6), look('AirJetLight', 0.6), look('AirCockpit', 1.0); dk = darker(m, 0.45); ed = lighter(m, 0.45); mk = Mat(0.13, 0.14, 0.16, 0.5); red = Mat(0.80, 0.20, 0.16, 0.4)
    def body():
        S = [(-54, 0.6, 5.6, 5.2), (-46, 0.6, 8.2, 6.8), (-26, 0.4, 9.6, 7.6), (0, 0.2, 10.4, 7.8), (18, 0.0, 9.6, 7.4), (36, -0.2, 7.4, 6.2), (52, -0.9, 4.6, 4.2), (64, -1.6, 1.9, 1.8), (70, -1.9, 0.25, 0.25)]
        n = sides(18); U = np.linspace(0, 1, R(19, 8)); X = [np.interp(U, np.linspace(0, 1, len(S)), [q[j] for q in S]) for j in range(4)]; t = np.arange(n) * tau / n; c, s_ = np.cos(t), np.sin(t); c, s_ = np.sign(c) * np.abs(c) ** 0.8, np.sign(s_) * np.abs(s_) ** 0.8
        q = skin([np.c_[np.full(n, X[0][i]), X[2][i] * c, X[1][i] + X[3][i] * s_] for i in range(len(U))], m).paint(lambda c, k: mk if c[0] > 60 else lt if c[2] < -2.5 else k)
        for s in (-1, 1):
            y = lambda o: [(a, s * b) for a, b in o]
            q.add(prism(y([(30, 6), (12, 18), (-4, 60), (-15, 60), (-19, 9), (6, 7)]), -1.0, 1.6, m, ed, 0.75)); q.add(decal(y([(-9, 57.6), (-14, 57.6), (-15.6, 34), (-9.4, 34)]), 1.72, dk, 0.4), decal(y([(-10, 32), (-15.8, 32), (-17.8, 13), (-10.6, 13)]), 1.72, dk, 0.4), decal(y([(-0.6, 50), (-4.6, 50), (-7.6, 42), (-0.2, 42)]), 1.72, red, 0.5))
            q.add(prism(y([(-38, 7), (-51, 30), (-61, 30), (-57, 7)]), 0.0, 1.5, m, ed, 0.55)); q.add(side_([(-26, 5.6), (-44, 26), (-56, 27), (-51, 5.6)], 1.8, m, ed, 0.5).turn('x', -s * 0.28).move(0, s * 5.0, 0.4), side_([(-45, 23.2), (-46.4, 26.2), (-56.0, 27.2), (-55.2, 23.8)], 2.0, red, lighter(red, 0.3), 0.3).turn('x', -s * 0.28).move(0, s * 5.0, 0.4))
            q.add(case((14, s * 10.6, -1.6), (12, 3.0, 4.4), m, ed, 0.9, 1.2), front([(s * 8.4, -5.0), (s * 13.0, -5.0), (s * 13.0, 1.8), (s * 8.4, 1.8)], 25.4, 26.15, VOID, dk, 0.0))
            q.add(turned([(-14, 0.8, mk), (-12, 1.5, WHITE), (12, 1.5, red), (13.5, 1.5, mk), (17.5, 0.1)], 9, (-2, s * 60.6, 0.4)), *[case((-14, s * 60.6, 0.4), (2.4, 4.0, 0.2) if k else (2.4, 0.2, 4.0), WHITE, None, 0) for k in (0, 1)])
            for yy in (24, 40): q.add(side_([(-4, -5), (6, -5), (4, -0.6), (-2, -0.6)], 1.2, dk, m, 0.2, s * yy), turned([(-12, 1.0, OL), (-9, 2.6, OL), (6, 2.9, YB), (7.6, 2.9, OL), (12, 1.6), (13.6, 0.2)], 10, (1, s * yy, -7.2)))
            if fine(): q.add(put(decal(star5(6.0), 0, WHITE, 0.7), (-3.5, s * 28, 1.74), (0, -s, 0), (0, 0, 1)), put(decal(ngon(7.4, 14), 0, Mat(0.16, 0.24, 0.42, 0.3), 0.5), (-3.5, s * 28, 1.68), (0, 1, 0), (0, 0, 1)))
        # canopy
        C = [(22, 6.2, 1.0, 0.8), (26, 7.0, 3.6, 3.0), (33, 6.6, 4.4, 4.4), (41, 5.0, 4.0, 4.0), (48, 3.2, 2.8, 2.4), (53, 1.6, 0.9, 0.8)]; g = gl.but(); g0 = np.array(gl.rgb); sky = np.array([0.55, 0.72, 0.82]); g.ramp = lambda x, yy, z: tuple(g0 + (sky - g0) * ss(6, 12, z) * 0.6)
        k = sides(14); tt = np.arange(k) * tau / k; q.add(skin([np.c_[np.full(k, x), a * np.cos(tt), z + b * np.sin(tt)] for x, z, a, b in C], g)); q.add(*[tube([(x, (a + 0.05) * math.cos(u), z + (b + 0.05) * math.sin(u)) for u in np.linspace(0, pi, R(9, 5))], 0.5, m, 4, up=(1, 0, 0)) for x, z, a, b in (C[1], C[3])])
        q.add(sweep([(22, 0, 6.6), (6, 0, 8.2), (-20, 0, 8.0), (-42, 0, 6.6)], [2.6, 3.0, 2.8, 1.4], [2.0, 2.0, 1.8, 1.0], m, 9, steps=R(7, 4)))
        q.add(turned([(-63, 5.0, mk), (-62.4, 5.6, Mat(0.42, 0.36, 0.34, 0.9)), (-55, 6.2, mk), (-53, 6.0)], 14, cap0=False, cap1=False), turned([(-57, 0.2, VOID), (-63, 5.0, VOID)], 14, cap0=False, cap1=False).paint(lambda c, k: k)); q.add(rod((69, 0, -1.9), (78, 0, -2.1), (0.5, 0.15), mk, 5))
        return q
    def burn(): q = Part(); q.add(solid_out(lathe([(0, 4.6), (-7, 4.9), (-20, 3.0), (-38, 0.05)], shine(look('AirEngine'), 0.8, 0.4), 12, True, False)), solid_out(lathe([(0, 3.0), (-6, 3.2), (-15, 1.8), (-24, 0.05)], shine(Mat(1.0, 0.95, 0.80), 1.0, 1.4), 10, True, False))); return q
    def bomb():  # its middle at 0, its nose to x
        q = turned([(-6.5, 1.4, OL), (-3.5, 3.6, OL), (1.0, 4.6, YB), (2.6, 4.6, OL), (5.6, 3.8), (8.4, 1.8, mk), (9.6, 0.5)], 12); q.add(turned([(-10.6, 4.3, dk), (-7.0, 4.3)], 12, cap0=False, cap1=False), turned([(-7.0, 4.1, mk), (-10.6, 4.1)], 12, cap0=False, cap1=False)); q.add(*[case((-7.4, 0, 0), (3.2, 4.2, 0.25), OL, None, 0).turn('x', a) for a in (pi / 4, -pi / 4)]); return q
    return lambda: dict(body=body(), burn=burn(), bomb=bomb())


OL = Mat(0.27, 0.32, 0.22, 0.4); YB = Mat(0.93, 0.75, 0.20, 0.4)


# --- A Literal Tank --------------------------------------------------------------------------------------------------------------------

def literal_tank():
    c = {k: look('LTk' + k, g) for k, g in dict(Rim=0.4, Hull=0.25, Top=0.25, Deck=0.2, Tread=0.2, Cleat=0.5, Turret=0.25, TurretTop=0.25, Barrel=0.4, Dark=0.3, Star=0.2, Light=0.3).items()}
    H, T, D, Rm, Dk, TU, TT, B = c['Hull'], c['Top'], c['Deck'], c['Rim'], c['Dark'], c['Turret'], c['TurretTop'], c['Barrel']; he, te, ue = lighter(H, 0.30), lighter(T, 0.30), lighter(TU, 0.30); wood = Mat(0.50, 0.34, 0.18, 0.2); st = Mat(0.45, 0.47, 0.46, 0.8)
    def track(s):
        y = s * 31; q = Part(); n = R(9, 4); O = [(41 + 9.3 * math.cos(a), 10.3 + 9.3 * math.sin(a)) for a in np.linspace(-pi / 2, pi / 2, n)] + [(-41 + 9.3 * math.cos(a), 10.3 + 9.3 * math.sin(a)) for a in np.linspace(pi / 2, 3 * pi / 2, n)]
        q.add(side_(O, 15.6, c['Tread'], lighter(c['Tread'], 0.18), 0.7, y)); I = [(x * 0.94, 10.3 + (z - 10.3) * 0.70) for x, z in O]; q.add(side_(I, 16.4, SOOT, None, 0, y))
        for k in range(6):  # the road wheels, the sprocket ahead and the idler behind
            x = -39 + k * 15.7; end = k in (0, 5); r = 6.9 if end else 6.5; z = 10.3 if end else 7.9; W_ = rod((x, y + s * 6.6, z), (x, y + s * 9.4, z), r, RUBBER if not end else Rm, 14, 0.5); q.add(W_, rod((x, y + s * 9.0, z), (x, y + s * 10.0, z), r * 0.74, H, 12, 0.5, he), rod((x, y + s * 9.8, z), (x, y + s * 11.0, z), r * 0.30, Rm, 8, 0.4, he))
            if best(): q.add(rivets([(x + r * 0.52 * math.cos(a), y + s * 10.0, z + r * 0.52 * math.sin(a)) for a in ang(5, 0.3 * k)], Rm, 0.6, (0, s, 0)))
        if fine(): q.add(*[rod((x, y + s * 7.4, 17.0), (x, y + s * 9.0, 17.0), 1.8, Rm, 8) for x in (-22, 0, 22)])
        # the mudguard over it and what's stowed there
        q.add(side_([(-51, 17.4), (-49, 20.6), (43, 20.6), (51, 15.6), (51.6, 16.9), (43.6, 22.2), (-49.6, 22.2), (-52.4, 18.0)], 18.4, H, he, 0.5, y + s * 0.8)); q.add(side_([(-44, 16.6), (40, 16.6), (42, 20.8), (-46, 20.8)], 1.2, D, he, 0.35, y + s * 9.6)); q.add(rivets([(x, y + s * 10.3, 19.2) for x in range(-40, 41, 16)], he, 0.7, (0, s, 0)))
        if s > 0: q.add(case((8, y + 1, 25.0), (12, 5.4, 2.9), D, he, 0.6), *[case((x, y + 6.6, 25.6), (0.9, 0.4, 1.3), st, None, 0.1) for x in (1, 15)], case((-22, y + 1.6, 24.6), (9, 4.6, 2.3), T, te, 0.6), rod((-36, y - 3, 23.6), (-34, y - 3, 23.6), 1.2, D, 6))
        else:
            q.add(rod((-34, y - 3.2, 23.6), (12, y - 3.2, 23.6), 0.8, wood, 6), side_([(12, 22.6), (19, 22.6), (20.6, 23.6), (19, 24.6), (12, 24.6)], 5.4, st, None, 0.3, y - 3.2), rod((-30, y + 2.4, 23.4), (6, y + 2.4, 23.4), 0.7, wood, 6), case((8, y + 2.4, 23.4), (2.2, 3.2, 0.8), st, None, 0.3), case((-40, y, 24.6), (4.6, 5.6, 2.4), D, he, 0.6)); q.add(*[case((x, y, 24.0), (0.8, 7.0, 0.5), Dk, None, 0.1) for x in (-26, 0)])
        return q
    def hull():
        q = side_([(-48, 8), (-46, 24.4), (28, 24.4), (50.6, 15.6), (46, 6.4), (-42, 6.0)], 44, H, he, 1.2); q.add(track(1), track(-1)); q.add(prism(rect(37, 21, 3, -8), 24.0, 27.0, T, te, 0.9, False))
        gl = lambda o, d, m, b: put(decal(o, 0, m, b), (39.3 + 0.364 * d, 0, 20.0 + 0.931 * d), (0, 1, 0), (0.364, 0, 0.931)); q.add(*[case((0, 0, 0), (2.6, 4.4, 0.9), c['Tread'], c['Cleat'], 0.4).turn('y', 0.373).move(40.4, yy, 20.7) for yy in (-14.4, -4.8, 4.8, 14.4)], case((0, 0, 0), (0.7, 20.6, 1.1), H, he, 0.3).turn('y', 0.373).move(33.0, 0, 23.4))
        q.add(case((49.0, 0, 10), (1.0, 8, 2.6), D, he, 0.5), *[hoop((49.6, s * 15.4, 9.4), (0, 1, 0), 2.2, 0.75, st, 10, 5) for s in (-1, 1)])
        for s in (-1, 1): q.add(rod((44.6, s * 19.2, 21.6), (48.6, s * 19.2, 21.6), 3.4, Rm, 12, 0.5, he), put(ball((0, 0, 0), (0.9, 2.6, 2.6), shine(c['Light'], 1.0, 0.8), 10, 5), (48.6, s * 19.2, 21.6), (1, 0, 0), (0, 0, 1)), tube(smooth_path([(47.0, s * 19.2 - 4.4, 19), (50.6, s * 19.2 - 4.4, 22), (50.6, s * 19.2, 26.2), (50.6, s * 19.2 + 4.4, 22), (47.0, s * 19.2 + 4.4, 19)], R(9, 5)), 0.45, Rm, 4), rod((-43, s * 14, 20.4), (-53, s * 14, 22.0), 3.3, Dk, 10, 0.4, st), rod((-53, s * 14, 22.0), (-55, s * 14, 24.4), 2.6, Dk, 9, 0.3), rod((-53.2, s * 14, 22.4), (-55.05, s * 14, 24.5), 1.9, VOID, 8))
        q.add(case((-35, 0, 27.4), (9.4, 16.4, 0.7), D, he, 0.4, 1)); q.add(*[case((-43 + 2.7 * k, 0, 28.3), (0.75, 15.0, 0.5), Dk, st, 0.15) for k in range(R(7, 3))]); q.add(*[prism(ngon(4.4, 12) + [22, yy], 26.8, 28.4, H, he, 0.5, False) for yy in (-10.6, 10.6)], *[case((26.8, yy, 28.0), (1.2, 2.8, 1.4), Dk, st, 0.3) for yy in (-10.6, 10.6)])
        q.add(tube(smooth_path([(-24, 19.4, 27.4), (-4, 19.8, 27.6), (18, 19.2, 27.4), (26, 16.8, 27.2)], R(12, 5)), 0.75, st, 5) if fine() else Part(), rivets([(x, s * 18.4, 27.0) for x in (-24, -8, 8, 24) for s in (-1, 1)], te, 0.8)); return q
    def cleat():  # the top run's treads, eight apart, from x -40 to 40: the pose rolls them on by up to eight
        q = Part(); q.add(*[case((-40 + 8 * k, 0, 20.0), (2.6, 8.3, 0.75), c['Cleat'], lighter(c['Cleat'], 0.25), 0.35, 0) for k in range(10)]); return q
    def sprocket():  # an end of the track about its axle: eight treads round it, eight apart
        q = Part(); q.add(*[case((9.75, 0, 0), (0.75, 8.3, 2.6), c['Cleat'], lighter(c['Cleat'], 0.25), 0.35, 0).turn('y', a) for a in ang(8)]); return q
    def turret():  # about 0, its foot at z 0; the gun's bore at z 8.4
        q = prism(ngon(18.6, 18), -1.0, 1.6, Dk, st, 0.4, False); O = np.array([(20, -10), (20, 10), (9, 20), (-14, 20), (-24, 12), (-24, -12), (-14, -20), (9, -20)], float)
        q.add(stack([(1.4, inset(O, 2.4), TU), (4.0, O, ue), (4.9, inset(O, 0.3), TU), (12.6, inset(O, 3.0), ue), (14.4, inset(O, 4.8), TT)])); q.add(rod((15, -8.6, 8.2), (15, 8.6, 8.2), 5.4, B, 12, 0.8, lighter(B, 0.3)), front([(-9.4, 3.2), (9.4, 3.2), (10.4, 8.2), (9.4, 13.2), (-9.4, 13.2), (-10.4, 8.2)], 14.0, 21.4, TU, ue, 1.2))
        q.add(case((-27.0, 0, 8.0), (4.4, 12.4, 4.4), D, he, 0.8, 1.4), *[case((-32.4, y, 8.6), (1.4, 3.2, 4.2), T, te, 0.6) for y in (-7.4, 0, 7.4)], case((-32.0, 0, 7.4), (2.2, 11.4, 0.5), st, None, 0.1))
        q.add(rod((-7, 8.4, 13.8), (-7, 8.4, 18.6), (7.6, 6.9), TU, 14, 0.7, ue), rod((-7, 8.4, 18.4), (-7, 8.4, 19.9), 5.4, H, 14, 0.5, he), case((-11.6, 8.4, 19.6), (1.0, 2.0, 0.8), Dk, None, 0.2)); q.add(*[case((0, 0, 0), (0.6, 1.7, 0.9), Mat(0.12, 0.20, 0.24, 1.0), None, 0).turn('z', a).move(-7 + 7.3 * math.cos(a), 8.4 + 7.3 * math.sin(a), 16.4) for a in ang(R(6, 3))])
        q.add(rod((3.6, 8.4, 15.6), (3.6, 8.4, 20.0), 0.9, Dk, 6), rod((-3, 8.4, 20.4), (16, 8.4, 21.4), 0.9, Dk, 7), case((0.4, 8.4, 20.4), (4.4, 1.2, 1.4), Dk, st, 0.3), case((1.4, 11.4, 19.8), (1.8, 1.6, 1.8), D, he, 0.3))
        q.add(prism(rect(4.8, 4.8, 1.2, -9.6, -8.4), 14.0, 15.6, H, he, 0.5, False), case((-13.8, -8.4, 15.6), (0.7, 3.2, 0.7), Dk, None, 0.1), case((8.6, 8.8, 15.4), (1.6, 2.8, 1.5), Dk, st, 0.4)); q.add(rivets([(x, s * 14.2, 14.0) for x in (-12, -4, 4) for s in (-1, 1)], ue, 0.7)); q.add(rod((-17.6, -13, 13.0), (-17.6, -13, 16.2), 1.5, Dk, 8, 0.3))
        q.add(put(decal(star5(5.4), 0, c['Star'], 0.8), (4.6, -7.4, 14.55), (1, 0, 0), (0, 0, 1))); q.add(*[put(decal(star5(3.7), 0, c['Star'], 0.8), (-3.6, s * 18.9, 8.6), (-s, 0, 0), (0, s * 0.95, 0.33)) for s in (-1, 1)]); q.add(*[rod((8.0 + 2.4 * k, s * (19.0 - 2.2 * k), 9.2), (11.4 + 2.4 * k, s * (22.0 - 2.2 * k), 11.2), 1.15, Dk, 7, 0.2) for s in (-1, 1) for k in range(3)] if fine() else []); return q
    def gun():  # from inside the mantlet: its muzzle 74 out
        return turned([(17, 4.6, B), (24, 4.3, lighter(B, 0.2)), (25, 3.6, B), (39, 3.5, lighter(B, 0.2)), (40, 5.0, B), (49.4, 5.0, lighter(B, 0.2)), (50.4, 3.5, B), (62, 3.2, Rm), (62.6, 5.4, lighter(Rm, 0.25)), (63.4, 5.9, Rm), (65.4, 5.9, SOOT), (65.5, 4.4), (67.4, 4.4, Rm), (67.5, 5.9, Rm), (69.4, 5.9, SOOT), (69.5, 4.4), (71.0, 4.4, Rm), (71.1, 5.9, lighter(Rm, 0.25)), (73.6, 5.5, Rm), (74.2, 5.0), (74.2, 3.2, VOID), (66, 3.0)], 14, cap1=False)
    def whip(): return tube([(0, 0, 0), (-1.6, 0, 9), (-3.6, 0, 18), (-6.4, 0, 28)], [0.55, 0.5, 0.4, 0.25], Dk, 5)
    return lambda: dict(hull=hull(), cleat=cleat(), sprocket=sprocket(), turret=turret(), barrel=gun(), whip=whip())


# --- The Juggernaut Suit: a plate -------------------------------------------------------------------------------------------------------

def jugg_plate():
    """Of the six round the body, at a body of radius 13: its back at x 0, out along x, 14 wide, 17 tall about 0."""
    m, hi, ed = look('JuggPlate', 0.8), look('JuggPlateHi', 0.95), look('JuggEdge', 0.5); mid = m.mix(ed, 0.35); lamp_ = shine(Mat(1.0, 0.74, 0.30)); bend = lambda k=0.026: (lambda x, y, z: (x - k * y * y - 0.006 * z * z, y, z))
    def plate_():
        O = [(-7.2, 5.4), (-7.6, -1.6), (-4.6, -7.6), (4.6, -7.6), (7.6, -1.6), (7.2, 5.4), (4.8, 8.2), (-4.8, 8.2)]; I = inset(ccw(O), 1.5); q = front(ccw(O), 0, 1.7, mid, hi, 0.55, True); q.add(front(I, 1.6, 3.0, m, hi, 0.7), front([(-1.25, -6.6), (1.25, -6.6), (1.6, 5.0), (0.9, 7.6), (-0.9, 7.6), (-1.6, 5.0)], 2.9, 4.2, m.mix(hi, 0.4), lighter(hi, 0.3), 0.6), front([(-4.6, 6.6), (4.6, 6.6), (4.2, 8.8), (-4.2, 8.8)], 0.8, 3.3, ed, m, 0.4))
        q.add(*[put(turned([(0, 1.35, ed), (0.7, 1.35, hi), (1.2, 0.95, m)], 6), (2.9, s * y, z), (1, 0, 0), (0, 0, 1)) for s in (-1, 1) for y, z in ((4.7, 3.8), (4.4, -4.0))]); q.add(front([(-5.4, -0.55), (-2.4, -0.55), (-2.4, 0.55), (-5.4, 0.55)], 2.9, 3.2, lamp_, lamp_, 0), front([(2.4, -0.55), (5.4, -0.55), (5.4, 0.55), (2.4, 0.55)], 2.9, 3.2, lamp_, lamp_, 0))
        if fine(): q.add(*[put(decal([(a, b), (a + 1.7, b + 0.5), (a + 1.6, b + 0.75), (a + 0.1, b + 0.25)], 0, lighter(hi, 0.5), 0.7), (3.06, 0, 0), (0, 1, 0), (1, 0, 0)) for a, b in ((-5.0, 1.6), (2.6, -2.4), (3.0, 5.6))])
        pad = ed.but(gloss=0.05); q.add(front(inset(ccw(O), 0.9), -1.1, 0.1, pad, None, 0.4)); q.paint(lambda c, k: pad if c[0] < 0.25 else k)
        return q.warp(bend())
    def link():  # a strap from one plate round to the next, its middle at 0
        q = case((0.4, 0, 3.0), (0.55, 3.9, 0.95), ed, m, 0.3); q.add(case((0.4, 0, -3.0), (0.55, 3.9, 0.95), ed, m, 0.3), case((1.0, 0, 3.0), (0.4, 1.1, 1.5), hi, None, 0.3), case((1.0, 0, -3.0), (0.4, 1.1, 1.5), hi, None, 0.3)); return q.warp(bend(0.03))
    return lambda: dict(plate=plate_(), link=link())


# --- What the Tactical Vest hands out, and the medkits -------------------------------------------------------------------------------------

def gadgets():
    """Each about its own middle, 8.5 its radius (GadgetLook.cs): on the floor, in the air, thrown."""
    steel = look('MagSteel', 0.95); can = look('CanDark', 0.5)
    def grenade():
        m, d = look('NadeKhaki', 0.35), look('NadeDark', 0.3); n = 8 if fine() else 6; q = ball((0, 0, 0), (6.7, 6.7, 7.4), d, 14, 9); rows = (-0.95, -0.42, 0.10, 0.62) if fine() else (-0.6, 0.25)
        for i, a in enumerate(rows):
            for t in ang(n, 0): k = tau / n * 0.40; dz = 0.23 if fine() else 0.36; at = lambda u, v, r: (r * math.cos(v) * math.cos(u), r * math.cos(v) * math.sin(u), r * 1.08 * math.sin(v)); c4 = [(t - k, a - dz), (t + k, a - dz), (t + k, a + dz), (t - k, a + dz)]; A = [at(u, v, 6.5) for u, v in c4]; B_ = [at(t + (u - t) * 0.72, a + (v - a) * 0.72, 7.9) for u, v in c4]; p = Part(np.array(A + B_), [(4, 5, 6, 7)] + [(j, (j + 1) % 4, (j + 1) % 4 + 4, j + 4) for j in range(4)], m); p.m[1:] = [m, m, lighter(m, 0.3), m]; q.add(p)
        q.add(rod((0, 0, 6.4), (0, 0, 9.0), 3.2, steel, 10, 0.4), rod((0, 0, 9.0), (0, 0, 11.4), 2.2, darker(steel, 0.3), 9, 0.4)); q.add(tube(smooth_path([(0, 0.4, 11.6), (3.4, 0.4, 11.4), (7.2, 0.4, 7.6), (9.0, 0.4, 1.6), (8.8, 0.4, -2.0)], R(9, 5)), 1.25, steel, 6, up=(0, 1, 0), flat=0.45)); q.add(hoop((-3.6, 0, 11.6), (0, 1, 0), 2.5, 0.42, CHROME, 14, 5), rod((-2.4, 0, 10.6), (2.8, 0, 10.6), 0.45, CHROME, 5)); return q.move(0, 0, -1.6)
    def canister(body, band, holes):
        def f():
            r = 5.0; q = turned([(-8.8, r - 0.5, can), (-8.4, r + 0.35, can), (-7.0, r + 0.35, darker(body, 0.2)), (-6.8, r, body), (-1.1, r, band), (1.1, r, body), (4.8, r, darker(body, 0.2)), (5.0, r + 0.35, can.mix(body, 0.3)), (7.6, r + 0.35, lighter(can, 0.3)), (8.4, r - 0.6, can.mix(body, 0.3))], 14).turn('y', -pi / 2); q.add(rod((0, 0, 8.2), (0, 0, 11.6), 1.9, steel, 9, 0.4), tube(smooth_path([(0, 0, 11.4), (3.6, 0, 11.0), (6.4, 0, 7.4), (6.7, 0, 0.6)], R(8, 4)), 1.05, steel, 6, up=(0, 1, 0), flat=0.45), hoop((-3.0, 0, 11.4), (0, 1, 0), 2.1, 0.38, CHROME, 12, 4))
            for t in ang(4, 0.4): c, s = math.cos(t), math.sin(t); q.add(put(decal(ngon(0.85, 7), 0, VOID, 0.7), ((r + 0.42) * c, (r + 0.42) * s, 6.3), (-s, c, 0), (c, s, 0)))
            for t in ang(2, pi / 2):  # its sign
                c, s = math.cos(t), math.sin(t); w = lambda o, m, d: Part(np.array([((r + d) * math.cos(t + u / r), (r + d) * math.sin(t + u / r), v - 3.8) for u, v in ccw(o)]), [tuple(range(len(o)))], on(m, 0.7)); q.add(w(ngon(2.0, 3, pi / 2) if holes else ngon(1.9, 10), band, 0.12))
            return q
        return f
    def bottle_():
        g = look('BottleBrown', 1.0); g = g.but(); g0 = np.array(g.rgb); g.ramp = lambda x, y, z: tuple(g0 * (0.75 if z < -1 else 1.25)); rag = Mat(0.88, 0.84, 0.74, 0.03); fl, fy = look('BurnOrange'), look('BurnYellow')
        q = turned([(-8.6, 5.2, g), (-8.0, 6.0), (0.6, 6.0), (3.4, 4.6), (5.4, 2.4), (8.8, 2.2), (9.2, 2.7), (10.4, 2.7), (10.6, 2.0)], 14).turn('y', -pi / 2); q.add(turned([(-5.4, 6.12, Mat(0.86, 0.80, 0.62, 0.1)), (-0.4, 6.12)], 14, cap0=False, cap1=False).turn('y', -pi / 2)); q.add(put(decal(ngon(1.9, 4, pi / 2), 0, Mat(0.80, 0.22, 0.10), 0.7), (6.3, 0, -2.9), (0, 1, 0), (1, 0, 0)))
        q.add(tube(smooth_path([(0, 0, 9.6), (0.2, 0, 12.4), (2.4, 0.4, 13.6), (4.4, 0.8, 11.0), (4.9, 0.9, 8.4)], R(8, 4)), [1.6, 1.7, 1.6, 1.5, 1.4, 1.3, 1.2, 0.6][:R(8, 4)] if R(8, 4) == 8 else 1.3, rag, 6)); q.add(flame((0.6, 0, 12.6), 10.5, 3.6, shine(fl, 0.92), shine(fy, 1.0, 1.4), n=8, tongues=3)); return q.move(0, 0, -1.0)
    def mine():
        m = look('MineBody', 0.35); d = Mat(0.18, 0.20, 0.17, 0.3); e = lighter(m, 0.3); q = turned([(-3.6, 8.0, d), (-3.0, 8.9, m), (-0.4, 8.9, e), (0.6, 8.0, m), (0.9, 6.6, d), (0.5, 5.6), (0.5, 4.6, m), (2.2, 4.4, e), (2.8, 3.8, m.mix(steel, 0.3))], 18).turn('y', -pi / 2)
        for a in ang(6): c, s = math.cos(a), math.sin(a); q.add(case((0, 0, 0), (1.5, 0.75, 1.5), d, e, 0.3).turn('z', a).move(8.6 * c, 8.6 * s, -1.7), case((0, 0, 0), (1.0, 0.5, 0.4), d, None, 0.1).turn('z', a).move(6.8 * c, 6.8 * s, 1.0))
        for a in ang(4, pi / 4): q.add(decal(rect(1.5, 0.35), 2.86, d, 0.4).turn('z', a).move(2.4 * math.cos(a), 2.4 * math.sin(a), 0) if fine() else Part())
        return q
    def mine_lamp(): q = ball((0, 0, 3.0), (1.7, 1.7, 1.1), LIVE(1.0), 10, 5); return q
    def emp():
        d = Mat(0.17, 0.21, 0.28, 0.7); b = Mat(0.34, 0.40, 0.50, 0.9); cu = Mat(0.85, 0.60, 0.30, 0.95); ic = look('EmpIce'); q = turned([(-3.4, 7.4, d), (-2.8, 8.4, b), (-1.6, 8.4, d), (-1.4, 7.6), (1.2, 7.6, b), (1.4, 8.4), (2.4, 8.4, lighter(b, 0.35)), (3.0, 7.6, d), (2.2, 6.6), (2.2, 2.6)], 18, cap1=False).turn('y', -pi / 2); q.add(*[hoop((0, 0, 2.5), (0, 0, 1), r, 0.62, cu, 20, 5) for r in ((5.8, 4.5) if fine() else (5.2,))])
        q.add(*[case((0, 0, 0), (0.9, 1.3, 2.7), b, lighter(b, 0.4), 0.3).turn('z', a).move(8.2 * math.cos(a), 8.2 * math.sin(a), 0) for a in ang(4, pi / 4)], *[hoop((0, 0, -0.1), (0, 0, 1), 7.9, 0.5, cu, 20, 4)], turned([(2.0, 3.2, b), (3.4, 2.8, d)], 12).turn('y', -pi / 2), ball((0, 0, 3.6), (2.3, 2.3, 2.6), shine(ic, 1.0, 0.8), 11, 7), ball((0, 0, 4.4), (1.2, 1.2, 1.5), shine(WHITE, 1.0, 2.0), 8, 5), glow((0, 0, 3.8), 4.4, ic, 0.2, 12)); return q
    def medkit(): return kit_case(9.8, 6.9, 8.4, look('MedkitWhite', 0.5), look('MedkitRed', 0.4)).move(0, 0, -4.2)
    return lambda: dict(grenade=grenade(), smoke=canister(look('SmokeGrey', 0.5), look('SmokeTeal', 0.5), False)(), gas=canister(look('GasPurple', 0.45), look('BurnYellow', 0.4), True)(), bottle=bottle_(), mine=mine(), minelamp=mine_lamp(), emp=emp(), medkit=medkit())


# --- The Field Hospital's shrine ----------------------------------------------------------------------------------------------------------

def shrine():
    s0 = look('ShrineStone', 0.35); s0 = lighter(s0, 0.10); lt = lighter(s0, 0.18); ed = lighter(s0, 0.36); dk = darker(s0, 0.4)
    def stone():
        q = prism(ngon(40, 8, pi / 8), 0, 6.0, s0, ed, 1.2, False); q.add(prism(ngon(33, 8, pi / 8), 6.0, 11.0, lt, ed, 1.0, False), prism(ngon(22, 8, pi / 8), 11.0, 13.4, s0, ed, 0.8, False)); q.add(rod((0, 0, 13.2), (0, 0, 16.4), (9.0, 6.4), dk, 16, 0.6, ed))
        for a in ang(8, 0): c, s = math.cos(a), math.sin(a); q.add(put(decal(rect(9.6, 1.5), 0, dk, 0.4), (36.98 * c, 36.98 * s, 3.0), (-s, c, 0), (c, s, 0)))
        for a in ang(8, pi / 8): q.add(side_([(23.4, 11.0), (30.0, 11.0), (30.0, 11.7), (23.4, 11.7)], 1.6, dk, None, 0).turn('z', a))
        for a in ang(4, pi / 4):
            c, s = math.cos(a), math.sin(a); p = prism(rect(7.0, 7.0, 1.6), 0, 4.4, s0, ed, 0.9, False); p.add(stack([(4.2, rect(4.8, 4.8, 1.2), lt), (18.0, rect(4.0, 4.0, 1.0), lt)]), prism(rect(5.8, 5.8, 1.5), 17.6, 20.6, s0, ed, 0.8), prism(rect(3.8, 3.8, 1.0), 20.6, 22.0, dk, ed, 0.4, False)); q.add(p.move(50 * c, 50 * s, 0), side_([(40, 0), (46, 0), (46, 3.0), (39, 4.2)], 6.0, s0, ed, 0.6).turn('z', a))
        return q
    def ink():
        L = LIVE(0.8); q = tube([(35.0 * math.cos(a), 35.0 * math.sin(a), 6.3) for a in ang(8, pi / 8)], 0.85, L, 4, closed=True); q.add(tube([(23.0 * math.cos(a), 23.0 * math.sin(a), 11.3) for a in ang(8, pi / 8)], 0.6, L, 4, closed=True), hoop((0, 0, 16.4), (0, 0, 1), 5.2, 0.7, L, 16, 4))
        for a in ang(4, pi / 4):
            c, s = 50 * math.cos(a), 50 * math.sin(a); q.add(stack([(22.0, rect(2.6, 2.6, 0.8), L), (24.6, rect(2.6, 2.6, 0.8), L), (26.4, rect(1.2, 1.2, 0.4), L)]).move(c, s, 0)); q.add(*[put(decal(rect(0.7, 4.6), 0, L, 0.8), (c + 4.52 * x, s + 4.52 * y, 11), (-y, x, 0), (x, y, 0.06)) for x, y in ((1, 0), (-1, 0), (0, 1), (0, -1))])
        return q
    def cross_():  # about 0, facing x
        L = LIVE(0.4); w = shine(Mat(0.94, 1.0, 0.96), 1.0, 1.4); o = cross(15, 5.4); q = front(o, -3.2, 3.2, L, LIVE(0.6), 1.2, True); q.add(front(cross(12.2, 1.9), 3.1, 3.9, w, w, 0.3), front(cross(12.2, 1.9), -3.9, -3.1, w, w, 0.3, True)); return q
    return lambda: dict(stone=stone(), ink=ink(), cross=cross_())


W = lambda g, **kw: (lambda out, name: write_model(out, name, g, free=PIECES, **kw))
BIG = dict(longest=(12.0, 18.0, 30.0))  # (big and stiff: nothing on it bends)
PIECES = ('fins', 'leg', 'legU', 'legL', 'foot', 'wall', 'barrel', 'heat', 'flash', 'arc', 'crate', 'ball', 'orb', 'lamp', 'spark', 'panel', 'bent', 'post', 'arm', 'strut', 'led', 'crack',
    'chute', 'sideX', 'sideY', 'lidX', 'lidY', 'vest', 'petal', 'rack', 'launcher', 'warhead', 'burn', 'rocket', 'rotor', 'blur', 'tail', 'mount',
    'guns', 'strobe', 'bomb', 'cleat', 'sprocket', 'turret', 'whip', 'plate', 'link', 'grenade', 'smoke', 'gas', 'bottle', 'mine', 'minelamp', 'emp', 'medkit', 'cross')
ENGINES = dict(DeployTurret=W(deploy_turret()), Sentry=W(sentry()), VectorBlock=W(vector_block()), StormRod=W(storm_rod()), Claymore=W(claymore()),
    DragPylon=W(pylon(False)), MedPylon=W(pylon(True)), Cover=W(cover()), SupplyCrate=W(supply_crate()), ArmorCrate=W(armor_crate()), RocketPod=W(rocket_pod()),
    Helicopter=W(helicopter(), **BIG), Jet=W(jet(), **BIG), LiteralTank=W(literal_tank(), **BIG), JuggPlate=W(jugg_plate()), Gadgets=W(gadgets()), Shrine=W(shrine()))

if __name__ == '__main__': main(ENGINES)

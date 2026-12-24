"""The Storm Herald's faction, the Squall, in Blender: storm crews in oilskin, steel blue and copper, and weather that walks.
`Tools/Blender/build.sh squall [DustDevil ...]` writes Assets/Resources/Models/<Name>.bytes; posed by Game/Views/Models/SquallBlender.cs.

Groups (the pose code places them; what stands is where it was modelled, the rest round its own joint; one side's parts are the +y side's, mirrored
for the other):
  hips, chest, helm or head   where they stand; skirt: a coat's, its weight how far down it hangs
  thigh, shin                 along x from the joint, z the way it bends; boot: from the ankle, 4 over the floor
  sleeve                      24 long along x, its weight past the elbow (BmSleeve); glove: from the wrist along x, shut round a rod along y
  pad                         a shoulder's, round its middle
  SquallGunner   cannon (along x, held at 0), fan (round x), vane (round z, its head toward -x), cups (round z)
  Grounder       shield (where it stands), cell (one lit cell of its charge, x out of the shield)
  Lineman        prod (along x, held at 0)
  Pylon          tower, coils (its windings alight) where they stand; upper, lower (a leg, 10.5 and 10.5 long along x), foot, claw (from its root along z,
                 opening toward x), globe, plasma (round its middle)
  DustDevil      whorl0..5 (round z, each at its own height), funnel, throat (at the top whorl's height), dust, face (where it stands), grit, wisp (round z)
  Thunderhead    cloud, crown, eyes, veins: round its middle; bolt0..2 (hung down -z from 0)
  Stormcaller    robe, mantle (weight: how far down it hangs), hood: where they stand; hand, open (from the wrist along x); staff (along z, held at 0), light, cloud
  BallLightning  core, shell, arcs0..2 (bolts crawling round it), spike (one out along x from the middle)"""
from shapes import *
from hive import best, far, unit, orient_out, dome
from cult import drape, rows, opened, hang, skirted, rope, rope_ends, hand, arm, thin
from infall import hooped, section, closed, shard
import infall, shapes

SLICK = Mat(0.125, 0.185, 0.285, 0.30); SLICKLT = Mat(0.235, 0.330, 0.465, 0.30); SLICKDK = Mat(0.050, 0.075, 0.125, 0.2)  # oilskin
SKY = Mat(0.39, 0.57, 0.76, 0.75); SKYLT = Mat(0.68, 0.85, 0.98, 0.9); SKYDK = Mat(0.200, 0.300, 0.425, 0.7)                # painted steel
COPPER = Mat(0.88, 0.52, 0.27, 0.85); COPPERLT = Mat(1.0, 0.76, 0.50, 1.0); COPPERDK = Mat(0.50, 0.25, 0.13, 0.7); PATINA = Mat(0.34, 0.64, 0.58, 0.3)
GUN = Mat(0.165, 0.190, 0.250, 0.75); GUNDK = Mat(0.075, 0.085, 0.120, 0.6); RUBBER = Mat(0.095, 0.105, 0.145, 0.35); LEATHER = Mat(0.36, 0.215, 0.125, 0.25)
GLASS = Mat(0.80, 0.90, 0.97, 1.0)  # an insulator's porcelain
ARC = lit(0.56, 0.82, 1.0); HOT = lit(0.94, 0.985, 1.0); AMBER = lit(1.0, 0.76, 0.28); WIND = Mat(0.62, 0.91, 0.85, 0.25)


# --- What the crews are made of ---------------------------------------------------------------------------------------------

def hoop(at, axis, r, thick, m, n=24, seg=5, flat=1.0, ry=None):
    """A ring round `axis`; in a crowd a flat band of it."""
    if not far(): return shapes.hoop(at, axis, r, thick, m, n, seg, flat, ry)
    x = unit(axis); u = unit(np.cross(x, (0, 0, 1) if abs(x[2]) < 0.9 else (1, 0, 0))); w = np.cross(x, u); T = -np.arange(sides(n, 6)) * tau / sides(n, 6); at = np.asarray(at, float); c = r + thick * 0.8, (ry or r) + thick * 0.8
    return orient_out(skin([[at + x * s * thick * 0.8 + c[0] * math.cos(t) * u + c[1] * math.sin(t) * w for t in T] for s in (-1, 1)], m, False, False), at)


def hooped(r, prof, m, n=40, least=10):
    """A machined ring round x; in a crowd a flat band of it."""
    if not far(): return infall.hooped(r, prof, m, n, least=least)
    x, o = [p[0] for p in prof], max(p[1] for p in prof); return lathe([(min(x), r + o), (max(x), r + o)], m, n, False, False, least=min(least, 7))


def band(z, rx, ry, h, out, m, p=2.1, n=26):
    """A belt; in a crowd without its rims."""
    return shapes.band(z, rx, ry, h, out, m, p, n) if not far() else skin([oval(0, 0, z + s * h, rx + out, ry + out, 8, p) for s in (-1, 1)], m, False, False)


def laid(T, shape, m, off=0.9, thick=1.1, n=9, k=6, bulge=0.0, keel=0.0, rim=None, rim_r=0.42, wall=None, bias=0.0, mid=None):
    """A plate laid on a body: `shape` [(z, from angle, to angle)] top to bottom; it stands off by `off`, more in its middle (`bulge`), most on
    its middle line (`keel`); a cord round its edge."""
    n, k = R(n, 3), R(k, 3); u = np.linspace(0, 1, len(shape)); g = [[(np.interp(v, u, [s[1] for s in shape]) * (1 - w) + np.interp(v, u, [s[2] for s in shape]) * w, np.interp(v, u, [s[0] for s in shape])) for w in np.linspace(0, 1, n)] for v in np.linspace(0, 1, k)]
    q = cloth(T, g, lambda v, w: off + bulge * (math.sin(pi * v) * math.sin(pi * w)) ** 0.6 + keel * max(0, 1 - abs(2 * w - 1) * 3) * math.sin(pi * v) ** 0.5, thick, m.but(bias=bias), wall and wall.but(bias=bias), mid); F = q.front
    if rim is not None and not far(): q.add(tube(np.vstack([F[0], F[1:, -1], F[-1][::-1][1:], F[1:-1, 0][::-1]]), rim_r, on(rim, bias + 0.8), 5 if fine() else 3, closed=True, up=unit(F.reshape(-1, 3).mean(0) * (1, 1, 0)), least=3))
    return q


def strap(T, pts, w, m, off=0.45, n=16, bias=1.0, edge=None):
    """A strap laid on a body through (angle, z) places, `w` half across."""
    n = R(n, 4); s = np.linspace(0, 1, len(pts)); P, N = zip(*[spot(T, np.interp(u, s, [p[0] for p in pts]), np.interp(u, s, [p[1] for p in pts]), off) for u in np.linspace(0, 1, n)]); P, N = np.array(P), np.array(N); d = np.gradient(P, axis=0)
    C = (-1, -0.72, 0.72, 1) if edge is not None and fine() else (-1, 1); G = np.array([[P[i] + unit(np.cross(N[i], d[i])) * w * c for c in C] for i in range(n)]); q = surf(G, on(m, bias), 0.4, None, False, P.mean(0) * (0, 0, 1))
    if len(C) == 4: q.m = [on(edge, bias) if j % 3 != 1 else w_ for j, w_ in enumerate(q.m)]
    return q


def rivets(T, places, r=0.6, m=COPPER, bias=2.0, off=0.0): return Part().add(*[stud(*(lambda p: (p[0] + p[1] * off, p[1]))(spot(T, a, z)), r, m, bias) for a, z in places]) if best() else Part()


def windings(r0, r1, z0, z1, turns, thick, m, least=8):
    """Wire wound round z from z0 to z1; coarser: rings."""
    if best(): k = int(turns * 14); return tube([((r0 + (r1 - r0) * v) * math.cos(tau * turns * v), (r0 + (r1 - r0) * v) * math.sin(tau * turns * v), z0 + (z1 - z0) * v) for v in np.linspace(0, 1, k)], thick, m, 5)
    if far(): return skin([oval(0, 0, z, r + thick, r + thick, 6) for z, r in ((z0, r0), (z1, r1))], m, False, False)
    k = max(2, int(turns * 0.62)); prof = []
    for i in range(k): a, b = z0 + (z1 - z0) * i / k, z0 + (z1 - z0) * (i + 1) / k; r = r0 + (r1 - r0) * (i + 0.5) / k; prof += [(a, r - thick * 0.4), ((a + b) / 2, r + thick)]
    return upright(prof + [(z1, r1 - thick * 0.4)], m, 24, False, False)


def shell(r, m, low=-0.2, n=20, k=7, top=1.42):
    """The top of an egg, shut: a pauldron, a cap."""
    r = np.asarray(r, float); return skin([oval(0, 0, r[2] * math.sin(b), r[0] * math.cos(b), r[1] * math.cos(b), sides(n, 6)) for b in np.linspace(low, top, R(k, 3))], m, False, True)


def pauldron(m, low, trim, r=(5.7, 5.3, 4.9), tip=0.32):
    """A shoulder's plate over a second, a rolled edge on each, a ridge from its neck down to its arm; made for the +y side."""
    r = np.array(r); q = shell(r, m, top=pi / 2 - 0.02)
    if far(): return q.turn('x', -tip)
    q.add(shell(r * (0.99, 1.0, 0.95), low, -0.42, 20, 4, 0.1).move(0, 0.9, -1.9), hoop((0, 0, -0.95), (0, 0, 1), r[0] * 1.0, 0.52, on(trim, 0.8), 26, 5, ry=r[1] * 1.0))
    T = np.linspace(-0.05, 2.5, R(12, 5)); ring = lambda t: [(x, k * r[1] * math.cos(t), k * r[2] * math.sin(t)) for x, k in ((-1.25, 0.97), (-1.05, 1.10), (1.05, 1.10), (1.25, 0.97))]; q.add(orient_out(skin([ring(t) for t in T], on(trim, 0.7), True, True), (0, 0, 0)))
    if fine(): q.add(hoop((0, 0.9, -3.8), (0, 0, 1), r[0] * 0.94, 0.42, on(trim, 0.6), 24, 4, ry=r[1] * 0.94))
    if best(): q.add(*[ball((s * r[0] * 0.80 * math.cos(a), r[1] * 0.80 * math.sin(a), r[2] * 0.56), 0.5, on(trim, 1.2), 7, 5) for a in (0.15, 0.95) for s in (-1, 1)])
    return q.turn('x', -tip)


def fade(m, stops, at=lambda x, y, z: z):
    """`m` with its colour fading through `stops` [(where, material)], by default up its height."""
    k = [a for a, _ in stops]; c = np.array([w.rgb for _, w in stops]); return m.but(ramp=lambda x, y, z: [float(np.interp(at(x, y, z), k, c[:, i])) for i in range(3)])


def upright(prof, m, n=16, cap0=True, cap1=True, least=6): return skin([oval(0, 0, z, r, r, sides(n, least)) for z, r in prof], m, cap0, cap1)  # turned on z: (height, radius)


def insulator(at, way, r, n=2, gap=1.7, m=GLASS, core=GUN):
    """Porcelain discs on a pin."""
    q = Part()
    for i in range(n if not far() else 1): x = gap * i; q.add(lathe([(x - 0.15 * gap, r * 0.45), (x + 0.10 * gap, r * (1 - 0.08 * i)), (x + 0.38 * gap, r * (0.96 - 0.08 * i)), (x + 0.75 * gap, r * 0.42)], m, 12, i == 0, i == n - 1, 5))
    return q.aim(at, way, (0, 0, 1) if abs(unit(way)[2]) < 0.9 else (1, 0, 0))


def volt(s, m=None, bias=2.6):
    """The storm's sign: a lightning stroke, x out."""
    return plate([(-0.2 * s, 2.0 * s), (-1.1 * s, -0.25 * s), (-0.15 * s, -0.1 * s), (-0.55 * s, -2.2 * s), (1.1 * s, 0.45 * s), (0.1 * s, 0.3 * s), (0.85 * s, 2.0 * s)], 0.4, on(m or HOT, bias))


def trouser(long, r0, r1, m, knee=None):
    """The upper half of a leg: from the hip along x, full at the top, creased at the knee."""
    q = lathe([(-1.6, r0 * 0.75), (0.4, r0), (long * 0.5, (r0 + r1) * 0.52), (long * 0.85, r1 * 1.02), (long + 1.0, r1 * 0.8)], m, 12, not far(), not far(), 5)
    if best(): q.warp(lambda x, y, z: (x, y * (1 + 0.05 * math.sin(x * 2.1 + 2 * math.atan2(z, y))), z * (1 + 0.05 * math.sin(x * 2.1 + 2 * math.atan2(z, y)))))
    if knee is not None and not far(): q.add(ball((long, 0, r1 * 0.45), (r1 * 0.85, r1 * 0.95, r1 * 0.80), knee, 11, 7))
    return q


def bootleg(long, r0, r1, m, cuff):
    """A tall rubber boot's shaft: from the knee along x, its top turned over in a cuff."""
    q = lathe([(0.2, r0 * 0.94), (long * 0.5, (r0 + r1) * 0.49), (long + 0.6, r1)], m, 13, False, not far(), 5)
    if far(): return q.paint(lambda c, w: cuff if c[0] < long * 0.4 else w)
    return q.add(lathe([(-1.0, r0 * 0.80), (-0.9, r0 * 1.10), (-0.4, r0 * 1.22), (1.6, r0 * 1.20), (1.9, r0 * 0.98)], cuff, 14, True, False))


def boot(m=RUBBER, sole=GUNDK, trim=None, s=1.0):
    """A rubber boot from the ankle, 4 over the floor: a round toe, a ribbed sole."""
    prof = [(-4.0, 1.9, 6.5, 3.9, 2.5), (-3.0, 1.9, 6.8, 4.1, 2.5), (-2.9, 1.9, 6.3, 3.8, 2.4), (-1.0, 1.5, 5.9, 3.7, 2.2), (0.8, 0.4, 4.4, 3.4, 2.0), (2.6, -0.1, 3.5, 3.2)] if not far() else [(-4.0, 1.9, 6.6, 4.0), (-0.8, 1.4, 5.6, 3.6), (2.6, -0.1, 3.4, 3.2)]
    q = loft([(z * s, x * s, a * s, b * s, *p) for z, x, a, b, *p in prof], m, 18, not far(), not far())
    q.paint(lambda c, w: sole if c[2] < -2.95 * s else w)
    if trim is not None and fine(): q.add(dome((3.6 * s, 0, -2.7 * s), (5.0 * s, 4.0 * s, 3.2 * s), trim, (-1.1, 1.1), (0.05, 0.75), 9, 4, 0.4).paint(lambda c, w: w.but(bias=0.7)))  # a toe cap
    return q


def glove(m, cuff, s=1.0, plate_=None, long=3.6):
    """A rubber gauntlet shut round a rod, its cuff flaring over the sleeve."""
    q = closed(m, plate_, s)
    if far(): return q
    return q.add(lathe([(-long, 3.0 * s), (-long + 0.3, 3.25 * s), (-0.8, 2.3 * s), (0.2, 1.9 * s)], cuff, 13, False, False), *([hoop((-long + 0.1, 0, 0), (1, 0, 0), 3.1 * s, 0.36, on(m.mix(HOT, 0.25, glow=False), 0.6), 14, 4)] if best() else []))


def sleeve(m, trim, r0=3.9, r1=3.1, padded=0):
    """An oilskin sleeve, 24 long, full at the shoulder, creased at the elbow; `padded`: quilted in so many rings."""
    st = R(12, 5) if not padded or far() else R(padded * 3 + 1, 8); U = np.linspace(0, 1, st); n = sides(12, 5); r = np.interp(U, [0, 0.10, 0.42, 0.54, 0.75, 1], [r0 * 0.72, r0, r0 * 0.92, r0 * 0.86, (r0 + r1) * 0.47, r1])
    if padded and fine(): r = r * (0.92 + 0.13 * np.abs(np.sin(pi * padded * U)) ** 0.7)
    q = skin([np.stack([np.full(n, u * 24.0), k * (1 + 0.05 * fine() * np.sin(3 * np.arange(n) * tau / n + 13 * u)) * np.cos(np.arange(n) * tau / n), k * (1 + 0.05 * fine() * np.sin(3 * np.arange(n) * tau / n + 13 * u)) * np.sin(np.arange(n) * tau / n)], 1) for u, k in zip(U, r)], m, not far(), not far())
    if fine(): q.add(*[hoop((x, 0, 0), (1, 0, 0), k, 0.42, on(trim, 0.6), 13, 4) for x, k in ((19.0, r1 * 1.10), (20.6, r1 * 1.07))])
    return q


def crest(r, m, a=(0.35, 2.85), w=1.15, high=1.5, n=14):
    """A ridge over a round helmet, from its brow to its nape."""
    T = np.linspace(a[0], a[1], R(n, 5)); u = np.sin(np.linspace(0.12, pi - 0.12, len(T))) ** 0.6; ring = lambda t, h: [(k * math.cos(t), y, k * math.sin(t)) for k, y in ((r - 0.6, -w), (r + 0.6 * h, -w), (r + high * h, -w * 0.4), (r + high * h, w * 0.4), (r + 0.6 * h, w), (r - 0.6, w))]
    return orient_out(skin([ring(t, h) for t, h in zip(T, u)], m, True, True), (0, 0, 0))


def crewhelm(m, trim, visor, flap=None, r=(7.2, 6.9, 7.3), low=SKYDK, ears=None):
    """A round helmet looking along x, its middle at 0: a visor lit across it, a ridge over the top, a grilled chin guard, a disc at each ear; `flap`: an
    oilskin's tail down the neck."""
    r = np.array(r); q = ball((0, 0, 0), r, m, 22, 13)
    q.add(crest(r[2] * 0.985, trim))
    for k, lon, lat, w, b in ((1.045, 1.16, (-0.20, 0.40), GUNDK, 1.0), (1.075, 1.02, (-0.08, 0.28), visor, 1.8)): q.add(dome((0, 0, 0), r * k, w, (-lon, lon), lat, 12, 4 if b < 1.5 else 3, 0.4).paint(lambda c, w, b=b: w.but(bias=b, ink=False)))
    if far(): return q
    q.add(dome((0, 0, 0), r * 1.09, trim, (-1.2, 1.2), (0.38, 0.50), 12, 2, 0.7).paint(lambda c, w: w.but(bias=1.4)))  # the brow over it
    guard = r * (1.10, 1.05, 1.05); q.add(dome((0.3, 0, -0.2), guard, low, (-1.25, 1.25), (-1.05, -0.20), 12, 5, 0.9).paint(lambda c, w: w.but(bias=0.8)))  # the chin guard, its rolled edge
    q.add(tube([(0.3 + guard[0] * math.cos(a) * 0.98, guard[1] * math.sin(a) * 0.98, -0.2 - guard[2] * 0.2) for a in np.linspace(-1.2, 1.2, R(13, 5))], 0.42, on(trim, 1.6), 5))
    if fine(): q.add(*[tube([(0.3 + guard[0] * math.cos(b) * math.cos(a) * 1.02, guard[1] * math.cos(b) * math.sin(a) * 1.02, -0.2 + guard[2] * math.sin(b) * 1.02) for b in (-0.74, -0.40)], 0.40, on(GUNDK, 2.2), 4, up=(1, 0, 0)) for a in (-0.42, -0.14, 0.14, 0.42)])
    for s in (-1, 1):
        if ears is not None: q.add(insulator((0, s * 6.0, 0), (0, s, 0), 3.4, 2, 1.6, ears)); continue
        q.add(lathe([(5.6, 2.9), (7.3, 2.9), (7.9, 2.2), (7.9, 0.1)], low, 14, False, False, 6).turn('z', s * pi / 2))
        if fine(): q.add(hoop((0, s * 7.4, 0), (0, 1, 0), 2.75, 0.42, on(trim, 0.9), 16, 4), ball((0, s * 7.9, 0), (0.9, 0.5, 0.9), on(trim, 1.2), 8, 4))
    if flap is not None:
        n, k = R(15, 6), R(6, 3); A = np.linspace(1.25, tau - 1.25, n); g = np.array([[((r[0] * (0.98 + 0.50 * v ** 1.3) + 0.35 * v * math.sin(6 * a)) * math.cos(a), (r[1] * (0.98 + 0.42 * v ** 1.3) + 0.35 * v * math.sin(6 * a)) * math.sin(a), 0.6 - 9.4 * v - 1.2 * v * abs(math.sin(a)) * 0.5) for a in A] for v in np.linspace(0, 1, k)])
        q.add(surf(g, flap, 0.6, SLICKDK, False, (0, 0, -4), wall=trim, walls='bs'), *([tube(g[-1], 0.42, on(trim, 0.7), 5)] if fine() else []))
    return q


# --- The Squall Gunner --------------------------------------------------------------------------------------------------------

def squallgunner():
    """A trooper in a belted oilskin, a wind cannon in both hands: a horn of painted steel with a turbine in its throat, a corrugated hose to the
    tank on its back, where a weather vane leans to the side its shots curve from."""
    def hips():
        q = loft([(12.0, 0, 5.0, 7.2), (14.5, 0, 6.6, 8.6), (18.5, 0, 6.9, 8.8), (21, 0, 6.6, 8.6)], SLICKDK, 20, True, False); return q
    def skirt():
        g = drape([(0, 20.0, 7.2, 9.0, 0.0), (0.4, 15.6, 8.4, 10.4, -0.2), (1, 8.6, 10.6, 12.6, -0.8)], rows(6, 2), R(36, 10), 0.0, 2.3, 9, 0.055); return opened(g, SLICK, SKY, 3 if best() else 2 if fine() else 1, SLICKDK, 0.42)
    def chest():
        q = loft([(16.4, 0, 6.8, 8.7), (19, 0, 7.0, 8.9), (23, 0.3, 7.8, 10.0), (27.5, 0.5, 8.3, 11.2), (31.5, 0.1, 7.2, 10.8), (34.4, -0.4, 5.2, 7.4), (36.0, -0.5, 4.3, 5.6)], SLICK, 26, False, True); T = q.tree()
        q.add(band(19.4, 7.0, 8.9, 1.45, 0.85, LEATHER.but(bias=0.6), 2.1, 26))
        q.add(laid(T, [(33.0, -0.62, 0.62), (30.0, -0.98, 0.98), (26.0, -0.92, 0.92), (22.4, -0.52, 0.52)], SKY, 0.9, 1.3, 11, 7, 0.7, 0.9, SKYLT, 0.40, SKYDK))
        if far(): return q.add(box((-10.4, 0, 27), (2.8, 5.4, 6.2), GUN), tube([(-11.4, 0, 34), (-11.4, 0, 42), (-11.4, 0, 50.6)], 0.9, COPPER, 5, up=(1, 0, 0), least=3))
        q.add(lathe([(-0.4, 2.3), (0.6, 2.3), (1.1, 1.6), (0.7, 1.3), (0.7, 0.1)], on(COPPER, 1.6), 16, False, False).aim((8.0, 0, 19.4), (1, 0, 0)))
        P = q.tree(); q.add(rivets(P, [(s * a, z) for s in (-1, 1) for a, z in ((0.80, 29.8), (0.78, 26.4), (0.46, 23.4), (0.52, 32.0))], 0.55))
        q.add(volt(1.5, ARC, 2.4).aim(*(lambda p: (p[0] + p[1] * 0.4, p[1]))(spot(P, 0.0, 28.4))))
        for s in (-1, 1):  # straps to the tank
            q.add(strap(T, [(s * 0.62, 36.0), (s * 0.98, 30.0), (s * 1.45, 24.6), (s * 2.1, 22.0)], 1.05, LEATHER, 0.8, 16, 1.4))
            for a in (0.62, 1.9): at, out = spot(q.tree(), s * a, 19.4); q.add(box((0, 0, 0), (1.2, 1.9, 1.9), LEATHER.mix(SLICKDK, 0.25), 0.5).aim(at + out * 0.6, (out[0], out[1], 0)), box((0, 0, 0), (0.35, 1.95, 0.7), LEATHER, 0.2).aim(at + out * 1.7 + (0, 0, 1.0), (out[0], out[1], 0)), stud(at + out * 1.9 + (0, 0, 0.6), out, 0.5, COPPER, 1.6))
        n = R(26, 12); A = np.linspace(0.42, tau - 0.42, n); g = np.array([[((4.6 + 1.5 * v) * math.cos(a) - 0.6, (5.8 + 1.9 * v) * math.sin(a), 34.4 + 4.6 * v - 1.0 * v * math.cos(a)) for a in A] for v in (0, 0.5, 1)]); q.add(surf(g, SLICKLT, 0.7, SLICKDK, False, (0, 0, 36), wall=SKY, walls='ts'), tube(g[-1], 0.42, on(SKY, 0.7), 5) if fine() else Part())  # its collar, turned up
        # the tank: a drum across the back in copper bands, a gauge, the vane's post
        q.add(lathe([(-7.0, 1.2), (-6.6, 3.6), (-5.6, 4.6), (5.6, 4.6), (6.6, 3.6), (7.0, 1.2)], GUN, 20).turn('z', pi / 2).move(-11.4, 0, 27.0), box((-8.0, 0, 27.0), (1.6, 4.6, 6.0), GUNDK, 0.5))
        for y in (-4.2, 0, 4.2): q.add(hoop((-11.4, y, 27.0), (0, 1, 0), 4.7, 0.62, on(COPPER, 0.7), 22, 5))
        q.add(lathe([(4.2, 1.5), (5.8, 1.5), (6.2, 1.0)], COPPER, 12, False, True).turn('y', -pi / 2).move(-11.4, 0, 27.0), tube([(-11.4, 0, 31), (-11.4, 0, 51.4)], [1.0, 0.72], COPPER, 9, up=(1, 0, 0)))
        if fine(): q.add(upright([(33.6, 0.9), (34.2, 1.7), (35.0, 1.7), (35.6, 0.9)], COPPERDK.but(bias=0.5), 10, False, False).move(-11.4, 0, 0), hoop((-11.4, 0, 38.8), (0, 0, 1), 1.0, 0.34, on(COPPERDK, 0.6), 10, 4))
        if best():
            at = np.array([-15.6, 2.1, 28.4]); q.add(lathe([(-0.4, 1.9), (0.5, 1.9), (0.7, 1.5)], on(COPPER, 1.6), 14, False, False).aim(at, (-1, 0, 0.35)), ball(at + (-0.5, 0, 0.2), (0.4, 1.4, 1.4), on(HOT, 2.0), 10, 4))
            q.add(*[box((-12.6 - 0.2 * i, 0, 22.2 - 1.1 * i), (1.6, 2.8 - 0.3 * i, 0.35), on(GUN, 0.8)) for i in range(2)])
        return q
    def helm(): return crewhelm(SKY.mix(SKYDK, 0.12), COPPER, ARC.mix(HOT, 0.35), SLICK).turn('y', -0.22).move(1.0, 0, 41.8)
    def cannon():
        k = sides(26, 8); th = np.arange(k) * tau / k; flute = lambda a, r, d: np.stack([np.full(k, a), r * (1 + d * np.cos(8 * th)) * np.cos(th), r * (1 + d * np.cos(8 * th)) * np.sin(th)], 1); d = 0.028 if fine() else 0.0
        q = lathe([(-9.4, 1.6), (-9.0, 3.0), (-7.4, 3.9), (-2, 4.1), (3.4, 4.1), (8.6, 4.1), (11.4, 3.8)], GUN, 18, True, False, 6)
        q.add(skin([flute(a, r, d * c) for a, r, c in ((10.6, 3.7, 0), (13.0, 4.0, 0.4), (16.0, 4.6, 0.8), (19.0, 5.6, 1), (21.4, 6.8, 1), (23.2, 7.9, 0.4))] if fine() else [flute(a, r, 0) for a, r in ((10.6, 3.7), (17.5, 5.0), (23.2, 7.9))], SKY, False, False), hoop((23.2, 0, 0), (1, 0, 0), 7.75, 0.85, COPPER.but(bias=0.5), 28, 6))
        q.add(lathe([(23.4, 7.4), (21.4, 6.2), (19.0, 5.0), (16.4, 4.2)], SKYDK.but(bias=-0.4), 22, False, False), lathe([(16.4, 4.4), (16.4, 0.01)], on(GUNDK, -0.8), 14, False, False))
        for i, x in enumerate((-4.6, 0.8, 6.2, 11.2) if not far() else (-2.0, 6.2)): q.add(hooped(4.05, section(0.95, 0.62, 0.3), COPPER.but(bias=0.5), 22, least=8).move(x, 0, 0))
        if far(): return q.add(box((-2, 0, 5.6), (5.0, 1.1, 1.6), GUN))
        q.add(box((-1.5, 0, 5.4), (6.6, 1.05, 1.0), GUN, 0.35), box((-1.5, 0, 6.7), (4.6, 0.8, 0.5), SKYDK, 0.25), hoop((6.4, 0, 7.6), (1, 0, 0), 1.5, 0.36, COPPER, 14, 4), ball((6.4, 0, 7.6), (0.3, 0.45, 0.45), on(ARC, 1.4), 6, 4))
        q.add(tube([(-4.4, 0, -3.4), (-5.4, 0, -8.6)], [1.35, 1.2], LEATHER, 8, up=(0, 1, 0)), tube([(9.0, 0, -3.4), (9.0, 0, -8.0)], [1.25, 1.35], LEATHER, 8, up=(0, 1, 0)))  # its grips
        if fine(): q.add(*[tube([(x, y * r, z * r) for x, r in ((12.4, 4.4), (17.6, 5.6), (21.6, 7.4))], 0.36, on(SKYLT, 0.9), 4, up=(0, -z, y)) for y, z in ((math.cos(a), math.sin(a)) for a in np.arange(8) * tau / 8 + tau / 16)])
        if best():
            at = np.array([2.6, -3.3, 3.0]); q.add(lathe([(-0.6, 1.9), (0.7, 1.9), (0.9, 1.45)], on(COPPER, 1.4), 14, False, False).aim(at, (0, -0.72, 0.72)), ball((0, 0, 0), (0.4, 1.4, 1.4), on(HOT, 2.0), 10, 4).aim(at + (0, -0.55, 0.55), (0, -0.72, 0.72)), tube([at + (0, -0.95, 0.75), at + (0.7, -0.2, 1.6)], 0.2, on(COPPERDK, 2.6), 4))
        k = R(30, 10); P = smooth_path([(-8.6, 0.4, 0), (-12.0, 2.6, -2.6), (-16.4, 6.4, -4.2), (-21.0, 6.8, -1.6), (-23.6, 4.2, 2.0)], k); q.add(tube(P, 1.5 + (0.34 * np.cos(np.arange(k) * pi) if best() else 0), RUBBER, 8))
        return q
    def fan():
        q = lathe([(-1.6, 1.3), (0.4, 1.5), (1.8, 0.9), (2.6, 0.1)], COPPER.but(bias=0.8), 10, False, False)
        for i in range(6 if not far() else 3):
            g = np.array([[(0.95 * w * math.cos(0.75 - 0.2 * v), 0, 0) for w in (-1, 0, 1)] for v in np.linspace(0, 1, R(4, 2))]); rr = np.linspace(1.0, 4.7, len(g)); L = [[(rr[a] * 0.42 * w * 0.8, rr[a] * 0.42 * w * 0.9, rr[a]) for w in (-1, 0, 1)] for a in range(len(g))]; b = surf(np.array(L), on(SKYLT, 0.5), 0.2); q.add(orient(b, lambda c: (1, 0, 0)).turn('x', i * tau / (6 if not far() else 3)))
        return q
    def vane():  # its arrow to -x, its tail to +x, leaning to the wind's side
        q = tube([(-8.5, 0, 0), (9.0, 0, 0)], 0.75, COPPER, 8, up=(0, 0, 1)); q.add(orient_out(Part([(-14.6, 0, 0), (-7.0, 0, 3.1), (-8.2, 0, 0), (-7.0, 0, -3.1), (-8.6, 0.85, 0), (-8.6, -0.85, 0)], [(0, 4, 1), (1, 4, 2), (2, 4, 3), (3, 4, 0), (0, 1, 5), (1, 2, 5), (2, 3, 5), (3, 0, 5)], COPPERLT), (-9.0, 0, 0)))
        for s in (-1, 1):  # two feathers of teal enamel, copper ribs in them
            o = [(6.0, 0.6), (9.4, 6.0), (17.4, 7.0), (14.0, 0.6)]; v = [(x, -0.38, s * z) for x, z in o] + [(x, 0.38, s * z) for x, z in o]; f = [(0, 1, 2, 3), (7, 6, 5, 4)] + [(i, i + 4, (i + 1) % 4 + 4, (i + 1) % 4) for i in range(4)]; q.add(orient_out(Part(v, f, WIND), np.mean(v, 0)))
            if best(): q.add(*[tube([(a, y, s * 1.0), (a + 3.0, y, s * 6.0)], 0.24, on(COPPER, 0.9), 3, least=3, up=(0, 1, 0)) for a in (8.6, 11.0) for y in (-0.45, 0.45)])
        if fine(): q.add(lathe([(-1.6, 0.9), (-1.0, 1.5), (1.0, 1.5), (1.6, 0.9)], COPPERDK.but(bias=0.5), 10, False, False), upright([(0.6, 0.7), (1.6, 0.7), (3.4, 0.05)], COPPERLT, 8, False, False))
        return q
    def cups():
        q = upright([(-0.8, 0.9), (0.8, 0.9)], COPPERDK, 8)
        for i in range(3):
            a = i * tau / 3; c = Part().add(tube([(1.1, 0, 0), (2.4, 0, 0), (3.8, 0, 0)], 0.30 if not far() else 0.42, COPPER, 4, least=3), ball((5.4, 0.4, 0), 1.6, SKYLT, 5, 3) if far() else surf(np.array([[(5.4 + 1.5 * math.sin(b) * math.cos(j), 1.5 * math.cos(b), 1.5 * math.sin(b) * math.sin(j)) for j in np.arange(sides(8, 5)) * tau / sides(8, 5)] for b in (1.5, 0.9, 0.2)]), SKYLT, 0.3, SKYDK, True, (5.4, 0.4, 0), walls='t')); q.add(c.turn('z', a))
        return q
    drop = hang(19.0, 8.6)
    return dict(hips=hips(), skirt=skirt(), chest=chest(), helm=helm(), pad=pauldron(SKY, SKYDK, COPPER), thigh=trouser(7.5, 4.1, 3.5, SLICKDK), shin=bootleg(7.5, 3.5, 3.1, RUBBER, SKYDK), boot=boot(trim=SKYDK), sleeve=sleeve(SLICK, SKY), glove=glove(RUBBER, SKYDK), cannon=cannon(), fan=fan(), vane=vane(), cups=cups()), dict(skirt=drop, sleeve=past_elbow())


# --- The Grounder -------------------------------------------------------------------------------------------------------------

SUIT = Mat(0.185, 0.200, 0.275, 0.18); SUITDK = Mat(0.085, 0.092, 0.135, 0.15); STEEL = Mat(0.40, 0.48, 0.60, 0.85); STEELDK = Mat(0.22, 0.27, 0.36, 0.8)

def grounder():
    """A heavy in a quilted rubber suit behind a curved copper shield: three lightning rods on its rim run down it to spikes at its foot, twelve glass
    cells across it light one by one with what they drink; a drum of copper wire on its back."""
    cx, arc = -8.05, 1.15; rz = lambda z: 36.65 - 3.0 * (z - 7) / 31
    at = lambda a, z, off=0.0: np.array([cx + (rz(z) + off) * math.cos(a), (rz(z) + off) * math.sin(a), z]); out = lambda a: unit((math.cos(a), math.sin(a), 0.097))
    def hips():
        q = loft([(11.0, 0, 5.4, 7.6), (13.4, 0, 7.4, 9.4), (17.4, 0, 7.8, 9.8), (20.6, 0, 7.4, 9.6)], SUITDK, 20, True, False); q.add(band(18.6, 7.5, 9.6, 1.7, 0.95, LEATHER.but(bias=0.6), 2.1, 26))
        for a in (0.95, -0.95, 1.9, -1.9, pi) if not far() else (1.4, -1.4):  # rubber aprons from the belt
            d = np.array([math.cos(a), math.sin(a), 0]); w = np.array([-math.sin(a), math.cos(a), 0]); b = np.array([7.8 * d[0], 9.8 * d[1], 17.4]); g = np.array([[b + d * (0.9 + 2.0 * v) + w * u * (3.6 - 0.4 * v) - (0, 0, 8.2 * v) + d * 0.7 * (1 - u * u) for u in (-1, 0, 1)] for v in ((0, 0.5, 1) if not far() else (0, 1))]); q.add(surf(g, SUIT, 0.8, SUITDK, False, (0, 0, 14), wall=COPPER, walls='bs' if fine() else ''))
            if fine(): q.add(tube(g[-1], 0.44, on(COPPER, 0.8), 4))
        return q
    def chest():
        q = loft([(17.0, 0, 7.2, 9.2), (20, 0, 7.6, 9.8), (24, 0.3, 8.5, 11.4), (28.5, 0.5, 9.2, 12.8), (32.5, 0.1, 8.2, 12.4), (35.6, -0.4, 6.0, 8.2), (37.4, -0.5, 5.0, 6.2)], SUIT, 26, False, True); T = q.tree()
        q.add(laid(T, [(34.0, -0.66, 0.66), (30.6, -1.02, 1.02), (26.0, -0.96, 0.96), (22.0, -0.55, 0.55)], STEEL, 0.9, 1.4, 11, 7, 0.9, 0.7, COPPER, 0.46, STEELDK))
        q.add(tube([(6.6 * math.cos(t) - 0.5, 8.4 * math.sin(t), 36.4 + 0.7 * math.cos(t)) for t in np.arange(sides(26, 8)) * tau / sides(26, 8)], 1.7, STEEL if not far() else COPPER, 7, closed=True, least=4))  # a collar like a diver's
        if far(): return q.add(lathe([(-5.5, 5.8), (5.5, 5.8)], COPPER, 9, True, True, 7).turn('z', pi / 2).move(-13.0, 0, 26.0))
        q.add(*[stud((8.0 * math.cos(a) - 0.5, 9.9 * math.sin(a), 36.6 + 0.7 * math.cos(a)), (math.cos(a), math.sin(a), 0.4), 0.7, COPPER, 1.4) for a in np.arange(8) * tau / 8 + 0.4] if best() else [])
        # the drum: a reel of wire between two flanges, its axle's caps, the loose end down to the floor behind it
        for s in (-1, 1): q.add(lathe([(5.0, 2.0), (5.0, 6.9), (5.5, 7.3), (6.3, 7.3), (6.8, 6.9), (6.8, 2.6), (7.9, 2.4), (8.3, 1.6), (8.3, 0.1)], GUN, 24, False, False, 8).turn('z', s * pi / 2).move(-13.6, 0, 26.4), hoop((-13.6, s * 5.95, 26.4), (0, 1, 0), 7.25, 0.42, on(COPPER, 0.7), 26, 4))
        n = 11 if best() else 4; prof = []; [prof.extend([(-5.2 + 10.4 * i / n, 5.2), (-5.2 + 10.4 * (i + 0.5) / n, 6.0)]) for i in range(n)]
        q.add(lathe(prof + [(5.2, 5.2)], COPPER, 22, False, False, 9).turn('z', pi / 2).move(-13.6, 0, 26.4), box((-8.6, 0, 26.0), (1.8, 4.4, 5.6), GUNDK, 0.5))
        q.add(tube(smooth_path([(-19.4, -2.4, 25.6), (-20.6, -2.6, 19.0), (-19.6, -2.0, 11.0), (-22.6, -0.6, 3.0), (-27.0, 1.6, 0.8), (-29.6, 1.2, 0.8)], R(18, 7)), 0.75, COPPER, 6, up=(0, 1, 0), least=3))
        if fine(): q.add(claw([(-29.4, 1.2, 0.8), (-31.0, 2.4, 0.9), (-33.0, 2.2, 0.8)], 0.9, COPPERDK, n=5), claw([(-29.4, 1.2, 0.8), (-31.0, 0.0, 0.9), (-33.0, 0.2, 0.8)], 0.9, COPPERDK, n=5))
        return q
    def shield():
        n, k = R(34, 9) if not far() else 9, R(9, 3) if not far() else 2; A, Z = np.linspace(-arc, arc, n), np.linspace(38, 7, k); E = A[::1 if not far() else 2]; g = np.array([[at(a, z, 0.55 * rnd(i, j, 2.0) * (0 < i < k - 1) * fine()) for j, a in enumerate(A)] for i, z in enumerate(Z)])
        q = surf(g, COPPER.mix(COPPERDK, 0.16) if not far() else COPPER.mix(COPPERLT, 0.35), 1.5, COPPERDK.mix(SUITDK, 0.35), False, (cx, 0, 22))
        if fine():  # greened where the rain runs off it
            f = (k - 1) * (n - 1)
            for i in range(f): z = i // (n - 1) / (k - 1); u = rnd(i % (n - 1), 3.0); q.m[i] = q.m[i].mix(PATINA, max(0, 0.75 * ss(0.45, 1.0, z) * u + 0.35 * ss(0.8, 1, rnd(i, 5.0)) - 0.12))
        q.add(tube([at(a, 38, -0.6) for a in E] + [at(arc, z, -0.6) for z in Z[1:-1]] + [at(a, 7, -0.6) for a in E[::-1]] + [at(-arc, z, -0.6) for z in Z[::-1][1:-1]], 1.5 if not far() else 1.7, COPPERDK.mix(COPPER, 0.3), 7, closed=True, up=(1, 0, 0), least=3))  # its rolled edge
        for a in (-0.7, 0.0, 0.7):  # a rod: down the shield in brackets to a spike, up from its rim on porcelain to a ball
            d = out(a); q.add(tube([at(a, 5.4, 0.9), at(a, 22, 0.9), at(a, 37.6, 0.9)], 1.35, COPPERLT.but(bias=0.8), 8, up=d, least=4))
            top = at(a, 38.2, -0.6); w = unit((3 * math.cos(a), 3 * math.sin(a), 15.0)); q.add(claw([at(a, 6.6, 0.9), at(a, 3.4, 1.5), at(a, 0.6, 2.2)], 1.8, COPPERDK, n=6, steps=4))
            if not far(): q.add(insulator(top + w * 0.6, w, 3.0, 2, 2.1))
            q.add(tube([top + w * (4.0 if not far() else 0.5), top + w * 7.0, top + w * 12.4], 0.95, COPPERLT, 7, up=(1, 0, 0) if a == 0 else (0, 0, 1), least=3), ball(top + w * 13.8, 1.75, COPPERLT, 10, 7))
            if fine():
                q.add(*[block((0, 0, 0), (0.9, 2.6, 1.0), STEELDK.but(bias=1.2), 3, 0.3, 0, 0.0, STEEL).aim(at(a, z, 1.0), d) for z in (10.4, 33.6)], *[stud(at(a + s * 0.052, z, 1.7), d, 0.55, COPPERLT, 2.4) for z in (10.4, 33.6) for s in (-1, 1)], hoop(top + w * 10.2, w, 1.1, 0.42, on(COPPERDK, 0.6), 10, 4))
        for a in CELLS:  # the cells, dark
            d = out(a); q.add(box((0, 0, 0), (0.7, 2.55, 4.5), GUN.but(bias=0.2), 0.45 * best()).aim(at(a, 22.6, 0.5), d) if not far() else plate([(-2.3, -4.2), (2.3, -4.2), (2.3, 4.2), (-2.3, 4.2)], 0.2, on(GUNDK, 0.4)).drop(lambda c: c[0] < -0.05).aim(at(a, 22.6, 0.9), d))
            if fine(): q.add(box((0, 0, 0), (0.35, 1.75, 3.6), on(Mat(0.10, 0.16, 0.26, 1.0), 0.3), 0.3 * best()).aim(at(a, 22.6, 1.0), d))
        if fine():
            for a in (-0.35, 0.35): q.add(volt(1.9, on(COPPERLT, 2.0), 2.0).aim(at(a, 32.0, 0.8), out(a)))
            q.add(*[stud(at(a, z, 0.3), out(a), 0.7, COPPERLT, 1.6) for a in np.linspace(-1.04, 1.04, 10 if best() else 6) for z in (10.2, 35.0) if min(abs(a - b) for b in (-0.7, 0, 0.7)) > 0.09])
        for y in (-11.0, 11.0): q.add(tube(smooth_path([(25.4 if not far() else 24.5, y, 30.4), (19.6, y, 29.0), (19.0, y, 24.6), (19.6, y, 20.4), (25.4, y, 19.0)], R(9, 4)), 1.15, GUN, 7, up=(0, 1, 0), least=3))  # its handles
        return q
    def cell():
        if far(): return plate([(-2.0, -3.9), (2.0, -3.9), (2.0, 3.9), (-2.0, 3.9)], 0.2, on(ARC, 1.0)).drop(lambda c: c[0] < -0.05).move(0.6)
        return Part().add(box((0, 0, 0), (0.6, 1.75, 3.6), on(ARC, 0.8), 0.4), box((0.45, 0, 0), (0.4, 0.8, 2.6), on(HOT, 1.1), 0.3))
    def helm(): return crewhelm(STEEL, COPPER, ARC.mix(HOT, 0.3), SUIT, (7.4, 7.3, 6.9), STEELDK, GLASS).turn('y', -0.18).move(0.8, 0, 42.6)
    return dict(hips=hips(), chest=chest(), helm=helm(), pad=pauldron(STEEL, STEELDK, COPPER, (6.9, 6.3, 5.6), 0.30), thigh=trouser(7.5, 5.0, 4.3, SUIT, STEEL), shin=bootleg(7.5, 4.3, 3.8, RUBBER, STEELDK), boot=boot(trim=STEELDK, s=1.12).move(0, 0, 0.48), sleeve=sleeve(SUIT, COPPER, 4.6, 3.7, 9), glove=glove(RUBBER, STEELDK, 1.12), shield=shield(), cell=cell()), dict(sleeve=past_elbow())


CELLS = [s * a for a in (0.115, 0.275, 0.435, 0.585, 0.815, 1.0) for s in (-1, 1)]  # (SquallBlender.cs lights them from one end to the other)


# --- The Lineman --------------------------------------------------------------------------------------------------------------

def lineman():
    """A worker on the storm's lines: a pale hard hat with a lamp, lit goggles, bright stripes on blue canvas, tools at its belt, a pack with two
    coils humming on its back and a long insulated prod with a copper fork."""
    CANVAS = Mat(0.215, 0.310, 0.455, 0.10); CANVASDK = Mat(0.095, 0.140, 0.215, 0.1); STRIPE = lit(0.66, 0.88, 1.0); HAT = Mat(0.70, 0.86, 1.0, 0.7); SKIN = Mat(0.76, 0.55, 0.42, 0.15); HIDE = Mat(0.44, 0.27, 0.15, 0.25); HIDEDK = Mat(0.26, 0.155, 0.09, 0.25)
    def hips(): return loft([(12.0, 0, 5.0, 7.2), (14.5, 0, 6.6, 8.6), (18.5, 0, 6.9, 8.8), (21, 0, 6.6, 8.6)], CANVASDK, 20, True, False)
    def skirt():
        g = drape([(0, 20.0, 7.1, 8.9, 0.0), (0.5, 16.4, 7.9, 9.9, -0.1), (1, 11.6, 8.9, 10.9, -0.4)], rows(5, 2), R(34, 10), 0.0, 1.3, 7, 0.035); return opened(g, CANVAS, STRIPE.mix(CANVAS, 0.25, glow=False), 2 if fine() else 1, CANVASDK, 0.40)
    def chest():
        q = loft([(16.4, 0, 6.8, 8.7), (19, 0, 7.0, 8.9), (23, 0.3, 7.9, 10.2), (27.5, 0.5, 8.4, 11.4), (31.5, 0.1, 7.3, 11.2), (34.4, -0.4, 5.2, 7.6), (36.0, -0.5, 4.2, 5.4)], CANVAS, 26, False, True); T = q.tree()
        stripe = lambda z, a0, a1, w: strap(T, [(a0, z), (a1, z)], w, STRIPE, 0.35, 22, 1.0)
        q.add(stripe(25.4, -1.75, 1.75, 1.0)); q.add(band(19.4, 7.0, 8.9, 1.55, 0.9, HIDE.but(bias=0.6), 2.1, 26))
        if far(): return q.add(box((-11.0, 0, 28), (3.0, 7.0, 7.6), GUN), *[upright([(21, 3.6), (40, 3.4)], COPPER, 6, False, True).move(-11.6, s * 4.4, 0) for s in (-1, 1)])
        P = q.tree()
        for s in (-1, 1): q.add(strap(P, [(s * 0.55, 35.0), (s * 0.80, 30.0), (s * 0.92, 25.0), (s * 1.0, 20.6)], 1.15, STRIPE, 0.55, 16, 1.4), strap(P, [(s * 0.80, 35.0), (s * 1.12, 30.0), (s * 1.6, 25.6), (s * 2.3, 23.4)], 0.95, HIDE, 0.75, 16, 1.8))
        q.add(box((8.7, 0, 19.4), (0.7, 2.2, 1.7), on(COPPER, 1.8), 0.4), volt(1.2, ARC, 2.6).move(9.7, 0, 19.4))
        B = q.tree()
        for a, h in ((0.85, 2.2), (1.75, 2.6), (-1.75, 2.4)):  # its pouches, a spanner and a driver standing in them
            p, o = spot(B, a, 17.6); d = np.array([o[0], o[1], 0.0]); q.add(box((0, 0, 0), (1.5, 2.1, h), HIDE.mix(HIDEDK, 0.3), 0.5).aim(p + d * 0.9, d), box((0.4, 0, h * 0.55), (1.4, 2.2, h * 0.35), HIDE, 0.35).aim(p + d * 1.0, d))
        if fine():
            p, o = spot(B, 1.75, 21.0, 2.0); q.add(tube([p, p + (0, 0, 4.2)], 0.5, STEEL, 6, up=(1, 0, 0)), hoop(p + (0, 0, 5.4), (o[0], o[1], 0), 1.25, 0.5, STEEL, 9, 4))
            q.add(*[hoop((-1.0 + 0.35 * i, -10.6 - 0.5 * i, 14.6), (0.15, 1, 0.1), 3.9 - 0.28 * i, 0.46, on(COPPER if i % 2 else COPPERDK, 1.0), 22, 4) for i in range(3)])  # a coil of wire at its hip
            q.add(surf(np.array([[((4.8 + 1.2 * v) * math.cos(a) - 0.6, (6.0 + 1.5 * v) * math.sin(a), 34.4 + 3.0 * v - 0.8 * v * math.cos(a)) for a in np.linspace(0.5, tau - 0.5, R(24, 12))] for v in (0, 0.5, 1)]), CANVAS, 0.7, CANVASDK, False, (0, 0, 36), walls='ts'))
        # the pack: a riveted case, two coils on porcelain, a ball on each
        q.add(box((-10.6, 0, 26.6), (3.2, 7.6, 8.2), GUN, 0.9), box((-13.9, 0, 24.0), (0.5, 4.6, 3.6), GUNDK, 0.3))
        if best(): q.add(*[box((-14.3, 0, 22.2 + 1.25 * i), (0.35, 3.9, 0.32), on(GUN, 0.8)) for i in range(4)], *[stud((-13.7, s * 6.4, z), (-1, 0, 0), 0.6, COPPER, 1.0) for s in (-1, 1) for z in (20.0, 26.6, 33.0)], volt(1.6, ARC, 1.6).turn('z', pi).move(-13.9, 0, 31.0))
        for s in (-1, 1):
            c = np.array([-11.0, s * 4.4, 0]); q.add(upright([(33.0, 3.2), (34.6, 3.2), (34.8, 2.0)], GLASS, 12, False, False).move(*c), upright([(20.0, 2.2), (40.4, 2.0)], GUN, 10, False, False).move(*c), windings(3.1, 2.9, 35.2, 40.4, 5, 0.62, COPPER).move(*c), windings(3.9, 3.9, 19.6, 32.4, 9, 0.72, COPPER).move(*c + (0, s * 2.2, 0)), upright([(40.2, 2.8), (40.8, 2.8), (41.0, 1.0)], COPPERDK, 12, False, False).move(*c), ball(c + (0, 0, 42.4), 2.0, COPPERLT, 11, 7))
        return q
    def head():
        q = Part().add(ball((0.0, 0, 0.0), (5.6, 5.5, 6.2), SKIN, 16, 10), loft([(-6.2, 1.8, 2.2, 2.6, 2.6), (-5.0, 1.6, 3.8, 3.9, 2.6), (-1.6, 1.0, 4.8, 5.0, 2.3)], SKIN, 16))
        if not far(): q.add(claw([(5.2, 0, 0.6), (6.6, 0, -0.9), (6.2, 0, -2.0)], 1.0, SKIN.mix(HIDE, 0.12), n=7, steps=5), tube([(5.5, y, -3.7 - 0.05 * y * y) for y in (-1.5, 0, 1.5)], 0.32, on(HIDEDK, 0.8), 4), tube([(5.8 * math.cos(a) - 0.2, 5.75 * math.sin(a), 0.9) for a in np.arange(sides(22, 8)) * tau / sides(22, 8)], 0.75, on(RUBBER, 0.5), 5, closed=True, flat=1.6))
        for s in (-1, 1):
            if not far(): q.add(lathe([(3.6, 2.35), (6.0, 2.35), (6.7, 1.9)], on(RUBBER, 1.0), 13, False, False, 6).turn('z', s * 0.16).move(0, s * 1.75, 0.8))
            q.add(ball((0, 0, 0), (0.55, 1.75, 1.75), on(ARC.mix(HOT, 0.45), 2.0), 12, 6).move(6.5, 0, 0).turn('z', s * 0.16).move(0, s * 1.75, 0.8))
            if fine(): q.add(tube([(1.0, s * 5.6, 2.4), (1.2, s * 5.5, -2.4), (2.6, s * 3.6, -6.2)], 0.42, on(HIDEDK, 0.8), 4), ball((-0.6, s * 5.6, -0.4), (2.0, 1.2, 2.3), GUN.but(bias=0.8), 10, 6))
        n = sides(26, 9); T = np.arange(n) * tau / n; brim = lambda k, z: [((7.4 + 2.6 * max(0, math.cos(t)) ** 1.5) * k * math.cos(t) + 0.2, 7.5 * k * math.sin(t), z - 0.5 * max(0, math.cos(t)) ** 2) for t in T]; o = lambda z, r: [(r * math.cos(t), r * 0.97 * math.sin(t), z) for t in T]
        q.add(skin([o(2.6, 6.2), brim(1.0, 3.0), brim(1.03, 3.6), brim(0.98, 4.1), o(4.5, 6.9), o(6.6, 6.7), o(8.6, 5.8), o(10.2, 3.9), o(10.9, 1.6)] if not far() else [brim(1.0, 3.2), o(4.4, 6.9), o(8.8, 5.6), o(10.8, 1.6)], HAT, True, True))
        if far(): return q.turn('y', -0.34).move(1.7, 0, 40.8)
        for y, h in ((0, 1.0), (-2.6, 0.7), (2.6, 0.7)):  # ribs over the crown
            a = np.linspace(0.32, 2.82, R(11, 5)); q.add(tube([(6.85 * math.cos(t) * math.sqrt(1 - (y / 7.2) ** 2), y, 4.1 + 6.75 * math.sin(t) * math.sqrt(1 - (y / 7.6) ** 2)) for t in a], 0.85 * h, on(HAT.mix(SKY, 0.35), 0.8), 5, up=(0, 1, 0)))
        q.add(lathe([(5.6, 2.0), (7.9, 2.3), (8.6, 2.2), (8.6, 1.7)], on(COPPER, 1.6), 14, False, False).move(0, 0, 6.4), ball((8.3, 0, 6.4), (0.7, 1.75, 1.75), on(HOT, 2.2), 11, 6))  # its lamp
        return q.turn('y', -0.34).move(1.7, 0, 40.8)
    def pad():  # quilted canvas, a bright band round it
        q = shell((5.0, 4.7, 4.0), CANVAS, -0.35, 18, 6, pi / 2 - 0.02)
        if far(): return q.turn('x', -0.3)
        q.add(hoop((0, 0, -1.4), (0, 0, 1), 4.85, 0.55, on(HIDE, 0.7), 24, 5, ry=4.55), skin([oval(0, 0, 4.0 * math.sin(b), 5.0 * math.cos(b) + 0.22, 4.7 * math.cos(b) + 0.22, sides(24, 8)) for b in (0.12, 0.42)], on(STRIPE, 1.0), False, False)); return q.turn('x', -0.3)
    def prod():
        q = tube([(-9.0, 0, 0), (0, 0, 0), (12, 0, 0), (16.6, 0, 0), (25.5, 0, 0), (30.5, 0, 0), (34.6, 0, 0)], [1.35, 1.3, 1.3, 1.3, 1.25, 1.2, 1.15], STEEL, 9, up=(0, 0, 1)); q.add(lathe([(-10.4, 0.8), (-10.0, 1.9), (-8.4, 1.9), (-8.0, 1.3)], RUBBER, 11, True, False))
        q.add(*[lathe([(a, 1.75), (a + 6.6, 1.75)], RUBBER, 10, True, True) for a in (-3.4, 6.9)] if not far() else [])
        q.add(hooped(1.2, section(1.9, 1.15, 0.4), COPPER, 16, least=6).move(16.6, 0, 0), insulator((19.4, 0, 0), (1, 0, 0), 3.3, 3, 2.1), hooped(1.1, section(1.5, 1.35, 0.4), COPPER, 14, least=6).move(33.2, 0, 0))
        if fine(): q.add(windings(1.7, 1.6, 0, 4.6, 5, 0.42, COPPER).turn('y', pi / 2).move(26.8, 0, 0), tube(smooth_path([(-9.6, 0, 0), (-13.0, -0.6, -2.4), (-17.0, -2.6, -3.0), (-20.6, -4.6, 0.2)], 9), 0.62, RUBBER, 5), tube(smooth_path([(14.6, 0, -1.6), (19.8, 0, -4.2), (26.0, 0, -3.6), (32.6, 0, -1.8)], 11), 0.42, RUBBER, 5, up=(0, 1, 0)))
        for s in (-1, 1): q.add(tube(smooth_path([(33.6, 0, 0), (35.4, s * 2.6, 0), (38.0, s * 3.5, 0), (42.0, s * 2.3, 0)], R(9, 4)), np.linspace(1.15, 0.7, R(9, 4)), COPPER, 7, least=4), ball((42.2, s * 2.3, 0), 1.15, COPPERLT, 9, 6))
        return q
    return dict(hips=hips(), skirt=skirt(), chest=chest(), head=head(), pad=pad(), thigh=trouser(7.5, 4.2, 3.6, CANVASDK, HIDE), shin=bootleg(7.5, 3.6, 3.2, HIDE, HIDEDK), boot=boot(HIDE, HIDEDK, HIDEDK), sleeve=sleeve(CANVAS, STRIPE.mix(CANVAS, 0.1, glow=False), 4.0, 3.1), glove=glove(HIDE, HIDEDK), prod=prod()), dict(skirt=hang(19.0, 11.0), sleeve=past_elbow())


# --- The Pylon ----------------------------------------------------------------------------------------------------------------

def pylon():
    """A walking coil: a riveted housing on three piston legs with clawed feet, copper wound up it between porcelain, a globe of plasma in three claws."""
    hexa = lambda z, r, n=6: oval(0, 0, z, r, r, n, 2.0, pi / 6)
    def tower():
        q = skin([hexa(10.4, 5.0), hexa(12.0, 7.6), hexa(15.0, 10.2), hexa(18.6, 10.2), hexa(20.4, 8.8)], STEEL, True, True)
        if fine(): q.bevel(0.45)
        q.add(upright([(20.2, 7.4), (30.5, 6.4), (41.6, 5.2)], GUNDK, 14, False, False))
        for i, z in enumerate((21.8, 30.4, 39.0) if not far() else (30.4,)): r = 11.0 - 1.7 * i; q.add(upright([(z - 1.2, r * 0.62), (z - 0.5, r), (z + 0.2, r * 0.98), (z + 1.3, r * 0.60)], GLASS, 20, False, False, 7))
        for z0, z1, r0, r1 in ((23.4, 29.0, 8.2, 7.4), (32.0, 37.6, 7.0, 6.1)): q.add(windings(r0, r1, z0, z1, 6, 0.78, COPPER))
        q.add(skin([hexa(41.0, 5.4), hexa(42.4, 7.2), hexa(46.0, 7.2), hexa(47.4, 5.6)], STEEL, False, True), hoop((0, 0, 44.2), (0, 0, 1), 7.6, 1.5, COPPER, 26, 8))  # its cap, a fat ring of copper round it
        if far(): return q
        for i in range(6):  # the housing's bolted panels
            a = i * pi / 3 + pi / 3; d = np.array([math.cos(a), math.sin(a), 0]); q.add(box((0, 0, 0), (0.5, 3.0, 1.5), (SKYDK if i % 2 else SKY).but(bias=0.6), 0.35).aim(d * 8.95 + (0, 0, 16.8), d))
            if fine(): q.add(*[stud(d * 9.4 + np.cross((0, 0, 1), d) * s * 2.3 + (0, 0, 16.8), d, 0.55, COPPER, 1.4) for s in (-1, 1)])
        for i in range(3):  # a hip for each leg
            a = i * tau / 3; d = np.array([math.cos(a), math.sin(a), 0]); w = np.cross((0, 0, 1), d); q.add(*[box((0, 0, 0), (2.8, 0.8, 2.5), GUN, 0.5).aim(d * 9.2 + w * s * 2.5 + (0, 0, 14.6), d) for s in (-1, 1)], tube([d * 9.8 + w * s + (0, 0, 14.6) for s in (-3.7, 3.7)], 1.15, COPPER, 9))
        return q
    def coils():  # what glows between the windings when it is about to fire
        q = Part()
        for z0, z1, r0, r1, n in ((23.4, 29.0, 8.2, 7.4, 4), (32.0, 37.6, 7.0, 6.1, 4)): q.add(*[hoop((0, 0, z0 + (z1 - z0) * (i + 0.5) / n), (0, 0, 1), r0 + (r1 - r0) * (i + 0.5) / n + 0.55, 0.62, on(ARC, 2.0), 22, 4) for i in range(n if not far() else 2)])
        return q
    def upper():
        q = Part().add(box((5.2, 0, 0), (5.6, 1.7, 1.9), STEEL, 0.6), lathe([(-1.9, 2.2), (1.9, 2.2)], GUN, 12, True, True).turn('z', pi / 2).move(10.5, 0, 0))
        if far(): return q
        q.add(box((4.8, 0, 1.9), (3.8, 1.2, 0.5), SKY.but(bias=0.5), 0.3), tube([(-0.6, 0, -2.6), (5.0, 0, -3.0)], 1.1, GUN, 8, up=(0, 1, 0)), tube([(4.6, 0, -3.0), (10.0, 0, -1.4)], 0.62, COPPERLT, 7, up=(0, 1, 0)))
        if fine(): q.add(*[lathe([(1.7, 1.6), (2.5, 1.4), (2.7, 0.1)], on(COPPER, 0.6), 11, False, False).turn('z', s * pi / 2).move(10.5, 0, 0) for s in (-1, 1)])
        return q
    def lower():
        q = Part().add(loft([(0, 0, 1.9, 1.7, 3), (3.0, 0, 2.2, 2.0, 3), (7.6, 0, 1.5, 1.4, 3), (10.8, 0, 1.0, 1.0, 3)], STEELDK, 12, True, True).turn('y', pi / 2))
        if not far(): q.add(hoop((8.6, 0, 0), (1, 0, 0), 1.45, 0.55, COPPER, 12, 5), box((3.4, 0, 2.0), (2.4, 1.1, 0.45), SKY.but(bias=0.5), 0.3))
        return q
    def foot():  # x outward, the floor 2.4 under it
        if far(): return Part().add(*[tube([d * 0.4 + (0, 0, 1.4), d * 3.6 + (0, 0, 0.7), d * 6.4 + (0, 0, -2.2)], [2.0, 1.5, 0.1], STEELDK, 4, least=4, up=np.cross((0, 0, 1), d)) for d in (np.array([math.cos(a), math.sin(a), 0]) for a in (0, 2.1, -2.1))])
        q = Part().add(ball((0, 0, 0.2), (2.6, 2.6, 2.1), GUN, 12, 7))
        for a in (0, 2.1, -2.1): d = np.array([math.cos(a), math.sin(a), 0]); q.add(claw([d * 1.2 + (0, 0, 0.6), d * 4.0 + (0, 0, 0.3), d * 6.4 + (0, 0, -2.2)], 1.6, STEELDK, n=6, steps=5))
        if fine(): q.add(hoop((0, 0, 0.9), (0, 0, 1), 2.4, 0.42, on(COPPER, 0.6), 14, 4))
        return q
    def claw_():
        q = claw([(0, 0, -1.2), (3.6, 0, 2.6), (4.6, 0, 8.0), (1.6, 0, 13.6)], 1.75, STEEL, n=7, steps=9)
        if fine(): q.add(hoop((3.3, 0, 2.2), (0.6, 0, 0.7), 1.65, 0.5, on(COPPER, 0.6), 11, 4), tube([(4.3, 0, 3.0), (5.6, 0, 8.0), (2.7, 0, 13.0)], [0.30, 0.36, 0.1], on(ARC, 1.0), 4, up=(0, 1, 0)))
        return q
    def globe():
        g = ball((0, 0, 0), 6.4, fade(lit(0.40, 0.70, 1.0, ink=True), [(-5.0, lit(0.27, 0.55, 0.95)), (1.0, lit(0.45, 0.75, 1.0)), (6.0, lit(0.84, 0.96, 1.0))]), 22, 13); return g.add(ball((0, 0, 0), 7.3, lit(0.56, 0.82, 1.0, alpha=0.22, bias=0.5), 18, 10))
    def plasma():  # crawling under its glass
        q = Part(); at = lambda a, b: 6.35 * np.array([math.cos(b) * math.cos(a), math.cos(b) * math.sin(a), math.sin(b)])
        for i in range(6 if best() else 5 if fine() else 2):
            g = np.random.RandomState(40 + i); a, b, h, P = i * 1.3, (g.rand() - 0.5) * 1.8, g.rand() * tau, []
            for _ in range(R(9, 5)): P.append(at(a, b)); h += (g.rand() - 0.5) * 1.9; a += 0.30 * math.cos(h) / max(0.4, math.cos(b)); b = max(-1.3, min(1.3, b + 0.30 * math.sin(h)))
            P = np.array(P); q.add(tube(P, 0.62 * np.sin(np.linspace(0.3, pi - 0.1, len(P))), on(HOT, 1.0), 4, least=3, up=np.eye(3)[int(np.argmin(np.abs(P[-1] - P[0])))]))
        return q
    return dict(tower=tower(), coils=coils(), upper=upper(), lower=lower(), foot=foot(), claw=claw_(), globe=globe(), plasma=plasma()), {}


# --- The Dust Devil -----------------------------------------------------------------------------------------------------------

WHORLS = ((2.6, 3.4, 5.2), (8.2, 5.2, 6.2), (14.8, 7.4, 6.8), (22.0, 10.0, 7.4), (29.8, 13.0, 8.2), (38.0, 16.2, 8.6))  # its height, how far out, how tall

def dustdevil():
    """A whirl of wind: six whorls stacked up a funnel, each three blades that climb as they wind and flick off to a point; its open throat streaming
    down into the dark, the dust it walks on, stones caught up in it, two slanted eyes."""
    DEEPW = Mat(0.090, 0.245, 0.262, 0.1); MIDW = Mat(0.52, 0.84, 0.79, 0.25); PALEW = Mat(0.80, 0.98, 0.95, 0.3); SAND = Mat(0.40, 0.375, 0.33, 0.05, ink=False); SANDLT = Mat(0.60, 0.56, 0.49, 0.05, ink=False)
    def whorl(i):
        z, r, h = WHORLS[i]; q = Part(); n = R(18 + i, 6) if not far() else 6; C = np.linspace(0, 1, 6 if best() else 4 if fine() else 2)
        for b in range(3):
            G = []
            for u in np.linspace(0, 1, n):
                a = b * tau / 3 + 2.45 * u; w = max(0.05, math.sin(pi * min(1, 0.06 + 0.94 * u ** 0.85))) ** 0.7; flick = ss(0.50, 1.0, u) ** 1.4; row = []
                for c in C:  # up the blade: leaning out, its lip curled over
                    k = (c - 0.45) * h * w; lean = 0.34 * k + 1.7 * ss(0.62, 1.0, c) * w; d = r * (0.86 + 0.12 * u + 0.34 * flick) + lean; row.append((d * math.cos(a), d * math.sin(a), k + h * 0.42 * (u - 0.45) + flick * 1.6 - 1.2 * ss(0.80, 1.0, c) * w))
                G.append(row)
            G = np.array(G).transpose(1, 0, 2)[::-1]; tone = PALEW if b == 0 else MIDW.mix(PALEW, 0.42) if b == 1 else MIDW; lo, hi = -0.5 * h, 0.55 * h; m = fade(MIDW, [(lo, MIDW.mix(DEEPW, 0.30)), (lo + 0.45 * (hi - lo), tone.mix(MIDW, 0.4)), (hi, tone.mix(PALEW, 0.5))])
            p = surf(G, m, 0.5, None if far() else DEEPW.mix(MIDW, 0.35), False, (0, 0, 0), walls='')
            if far() and i > 3: p.add(Part(p.v, [f[::-1] for f in p.f], DEEPW))  # (lower down its inside is out of sight)
            q.add(p)
            if fine(): q.add(tube(G[0], 0.46 * np.sin(np.linspace(0.05, pi - 0.05, n)) + 0.06, on(PALEW.mix(HOT, 0.4, glow=False), 0.5), 4, least=3 if not best() else 4))
        return q
    def funnel(): return upright([(z - h * 0.35, r * 0.74) for z, r, h in WHORLS[::1 if not far() else 2]] + [(40.6, 12.6)], DEEPW.but(ink=False), 18, not far(), False, 6)
    def throat():  # its inside from the lip down: dark, streams of wind winding into it; its middle at the top whorl's height
        P = [(14.4, 5.2), (12.6, 3.2), (10.2, 0.4), (7.2, -3.6), (4.0, -8.6), (0.6, -13.0)] if not far() else [(14.4, 5.2), (8.6, -2.0), (0.6, -13.0)]; n = sides(26, 9); T = np.arange(n) * tau / n
        q = orient(skin([np.stack([r * np.cos(T), r * np.sin(T), np.full(n, z)], 1) for r, z in P], DEEPW.but(ink=False), False, False), lambda c: (-c[0], -c[1], 12.0)); k = R(15, 6); s = np.linspace(0, 1, len(P))
        for b in range(5 if not far() else 3):
            G = []
            for u in np.linspace(0, 0.94, k):
                r, z = (float(np.interp(u, s, [p[j] for p in P])) for j in (0, 1)); a = b * tau / (5 if not far() else 3) + 3.0 * u ** 0.8; w = 0.24 * (1 - 0.55 * u) * min(1, 4 * u + 0.15); G.append([((r - 0.35) * math.cos(a + e * w), (r - 0.35) * math.sin(a + e * w), z + 0.45) for e in (-1, 1)])
            q.add(orient(surf(np.array(G), on(fade(MIDW, [(-11, DEEPW.mix(MIDW, 0.5)), (4, PALEW if b % 2 else MIDW.mix(PALEW, 0.45))]), 0.8), 0.1), lambda c: (-c[0], -c[1], 12.0)))
        return q
    def dust():
        q = Part(); N = 19 if best() else 12 if fine() else 4
        for i in range(N): a = i * tau / N + 0.35 * rnd(i, 1); r = 5.6 + 5.6 * rnd(i, 2); k = 1.5 + 1.5 * rnd(i, 3) ** 1.5 + far(); q.add(ball((r * math.cos(a), r * math.sin(a), k * 0.42), (k * 1.35, k * 1.35, k * 0.80), fade(SAND, [(0, SAND.mix(DEEPW, 0.45)), (3.4, SANDLT if i % 2 else SAND)]), 9, 6).turn('z', 0.0))
        return q
    def face():
        q = Part(); leaf = lambda p: p.drop(lambda c: far() and c[0] < -0.05)
        for s in (-1, 1):
            o = [(-3.4, -1.5), (-1.2, -2.9), (1.8, -2.3), (3.3, 0.2), (2.4, 2.9), (-0.6, 2.2), (-3.0, 0.6)]; e = [(-2.3, -0.9), (-0.8, -1.7), (1.3, -1.3), (2.3, 0.2), (1.7, 1.7), (-0.4, 1.1)]; tilt = 0.30
            place = lambda pts, k: [(s * k * (a * math.cos(tilt) - b * math.sin(tilt)), k * (a * math.sin(tilt) + b * math.cos(tilt))) for a, b in pts][::s]
            q.add(leaf(plate(place(o, 1.30), 0.5, on(Mat(0.030, 0.095, 0.110, 0.2), 6.0))).turn('y', -0.25).turn('z', s * 0.34).move(14.4, s * 5.4, 30.0), leaf(plate(place(e, 1.32), 0.4, on(HOT, 7.0))).turn('y', -0.25).turn('z', s * 0.34).move(14.8, s * 5.5, 30.0))
        return q
    def grit(): return shard((2.2, 1.8, 1.7), 7, 11, (), 0.28, SAND, SANDLT, cut=SAND)
    def wisp():  # a line of wind round it, thinning at both ends
        n = R(22, 7); u = np.linspace(0, 1, n); return tube([(1.0 * math.cos(2.6 * v) * (1 + 0.10 * v), 1.0 * math.sin(2.6 * v) * (1 + 0.10 * v), 0.16 * (v - 0.5)) for v in u], 0.030 * np.sin(np.linspace(0.06, pi - 0.06, n)) + 0.002, lit(0.86, 1.0, 0.97, alpha=0.6), 4, least=3)
    return dict(**{'whorl%d' % i: whorl(i) for i in range(6)}, funnel=funnel(), throat=throat(), dust=dust(), face=face(), grit=grit(), wisp=wisp()), {}


# --- The Thunderhead ----------------------------------------------------------------------------------------------------------

STORM = Mat(0.120, 0.145, 0.215, 0.05); STORMMID = Mat(0.225, 0.270, 0.370, 0.05); STORMLT = Mat(0.38, 0.45, 0.58, 0.05); STORMTOP = Mat(0.54, 0.63, 0.78, 0.05)

def cumulus(lumps, lo, hi, flat=None, n=15, k=9):
    """Balls of cloud piled into each other, dark below, pale on top; `flat`: its underside pressed flat there."""
    q = Part(); m = fade(STORM, [(lo, STORM), (lo + 0.35 * (hi - lo), STORMMID), (lo + 0.72 * (hi - lo), STORMLT), (hi, STORMTOP)]); big = max(max(r) for _, r in lumps)
    for c, r in lumps: u = max(0.62, (max(r) / big) ** 0.5) * (1 if best() else 1.25 if fine() else 1.55); q.add(ball(c, r, m, n * u, k * u))
    return q if flat is None else q.warp(lambda x, y, z: (x, y, z if z > flat else flat + (z - flat) * 0.30))


def thunderhead():
    """A storm cloud with a temper: a dark shelf of a belly under towers piled up pale, a brow like an anvil over two burning eyes, veins of lightning
    that crawl over it while its row of strikes is coming."""
    def cloud():  # a shelf of cloud, small puffs tucked under its rim, its brow drawn down over its eyes
        L = [((0, 0, -2.0), (16.0, 18.5, 7.0))]
        for i in range(9): a = i * tau / 9 + 0.35; r = 7.0 + 2.2 * rnd(i, 4); L.append(((14.6 * math.cos(a), 17.0 * math.sin(a), -1.6 + 2.4 * rnd(i, 5)), (r, r * 1.06, r * 0.86)))
        for i in range(12 if fine() else 0): a = i * tau / 12 + 0.1; r = 3.6 + 1.7 * rnd(i, 14); L.append(((19.6 * math.cos(a), 22.4 * math.sin(a), -4.2 + 6.5 * rnd(i, 15)), (r, r * 1.05, r * 0.88)))
        for s in (-1, 1): L += [((19.6, s * 3.6, 6.4), (4.4, 4.6, 3.0)), ((18.6, s * 9.2, 8.8), (4.6, 4.6, 3.6)), ((14.6, s * 14.4, 9.4), (5.0, 5.0, 4.4))]
        return cumulus(L, -9.0, 19.0, -6.4)
    def crown():
        L = [((-2, 0, 7), (12.0, 13.5, 7.0))]
        for a, d, z, r in ((0.55, 8.4, 10.2, 8.4), (1.75, 9.6, 9.6, 8.0), (2.9, 8.2, 11.0, 8.8), (4.1, 9.8, 9.4, 7.8), (5.35, 8.8, 10.0, 8.2), (0.3, 2.6, 15.6, 8.6), (2.6, 5.4, 17.4, 7.4), (4.7, 5.6, 15.6, 7.0)) + (((1.15, 12.6, 9.0, 4.8), (2.35, 12.0, 11.4, 4.4), (3.5, 12.6, 9.6, 4.8), (4.75, 13.0, 9.0, 4.6), (5.95, 12.2, 8.6, 4.4), (1.5, 7.2, 16.4, 4.6), (3.7, 8.6, 15.6, 4.4), (5.7, 7.6, 15.0, 4.2)) if fine() else ()): L.append(((d * math.cos(a) - 1.5, d * 1.12 * math.sin(a), z), (r, r * 1.05, r * 0.90)))
        return cumulus(L, 2.0, 24.0, n=17, k=10)
    def eyes_():
        q = Part()
        for s in (-1, 1):
            o = [(-3.7, -1.9), (-1.2, -2.5), (2.2, -1.9), (4.2, 0.6), (4.0, 2.4), (-0.2, 1.3), (-3.5, -0.2)]; e = [(-2.9, -1.4), (-1.0, -1.8), (1.8, -1.3), (3.4, 0.7), (3.2, 1.6), (-0.2, 0.7)]
            place = lambda pts, k: [(s * k * a, k * b) for a, b in pts][::s]
            q.add(plate(place(o, 1.0), 0.6, on(Mat(0.035, 0.050, 0.090, 0.2), 3.0)).turn('y', -0.10).turn('z', s * 0.20).move(22.4, s * 5.4, 2.4), plate(place(e, 0.98), 0.4, on(ARC.mix(HOT, 0.35), 4.0)).turn('y', -0.10).turn('z', s * 0.20).move(22.9, s * 5.4, 2.4))
        return q
    def veins(T):
        q = Part(); g = np.random.RandomState(5)
        for i in range(7 if best() else 5 if fine() else 3):
            a, z = 0.75 + (tau - 1.5) * i / (6 if best() else 4 if fine() else 2), 4.0; P = []
            for j in range(R(8, 4)): h, o = spot(T, a, z, 0.4); P.append(h); a += (g.rand() - 0.5) * 0.36; z += (g.rand() - 0.62) * 3.4
            q.add(tube(P, 0.62 * np.interp(np.linspace(0, 1, len(P)), [0, 0.5, 1], [0.5, 1, 0.15]), on(HOT, 2.4), 4, least=3, up=(0, 0, 1) if abs(P[-1][2] - P[0][2]) < 5 else (1, 0, 0)))
        return q
    def strike(i):  # 22 long
        g = np.random.RandomState(30 + i); n = 6; P = np.array([[(g.rand() - 0.5) * 6.5 * min(1, k / 1.5), (g.rand() - 0.5) * 6.5 * min(1, k / 1.5), -22.0 * k / n] for k in range(n + 1)]); w = np.linspace(1.35, 0.12, n + 1)
        q = tube(P, w, ARC.but(ink=True), 5, up=(1, 0, 0), least=3); q.add(tube(P, w * 0.5, on(HOT, 2.0), 4, up=(1, 0, 0), least=3) if fine() else Part())
        for k in (2, 4) if not far() else (): d = unit([g.rand() - 0.5, g.rand() - 0.5, -0.5]); q.add(tube([P[k], P[k] + d * 3.0 + (0.5, 0.4, 0), P[k] + d * 6.4], [0.62, 0.45, 0.06], ARC.but(ink=True), 4, up=(1, 0, 0), least=3))
        return q
    c, t = cloud(), crown(); return dict(cloud=c, crown=t, eyes=eyes_(), veins=veins(Part().add(c, t).tree()), bolt0=strike(0), bolt1=strike(1), bolt2=strike(2)), {}


# --- The Stormcaller ----------------------------------------------------------------------------------------------------------

def stormcaller():
    """A caller in slate wool: a mantle cut like the edge of a cloud and scrolled in gold, a tall cowl with amber eyes in it, a crooked staff with a copper
    fork that holds a spark of amber lightning; the storm it calls gathers over it."""
    SLATE = Mat(0.245, 0.268, 0.335, 0.08); SLATELT = Mat(0.385, 0.420, 0.500, 0.10); SLATEDK = Mat(0.075, 0.088, 0.138, 0.08); BRASS = Mat(0.95, 0.70, 0.27, 0.7); PALE_ = Mat(0.62, 0.64, 0.73, 0.15); NAILS = Mat(0.30, 0.32, 0.42, 0.5); GLOWA = AMBER.mix(HOT, 0.35)
    WOOD = Mat(0.44, 0.33, 0.21, 0.2); WOODDK = Mat(0.27, 0.19, 0.125, 0.2)
    ROBE = [(0, 32.0, 4.6, 6.4, 0.0), (0.12, 28.4, 6.0, 8.6, 0.1), (0.36, 20.6, 6.0, 7.2, 0.0), (0.62, 12.0, 8.8, 9.6, -0.5), (0.85, 4.6, 11.4, 12.0, -1.2), (1, 0.7, 13.0, 13.6, -2.0)]
    def robe():
        g = drape(ROBE, rows(11), R(42, 12), 0.17, 2.6, 13, 0.07, (0.3, 0.9), 0.45); q = skirted(g, SLATE, BRASS, SLATEDK, 0.40); T = q.tree(); n = R(9, 3); w = (-1, -0.8, 0, 0.8, 1) if fine() else (-1, 0, 1)
        c = [[(0.43 * (1 - 0.18 * v) * k, 29.0 - 23.4 * v - 2.4 * (1 - abs(k)) * (v == 1)) for k in w] for v in np.linspace(0, 1, n)]; p = cloth(T, c, 0.6, 0.6, on(SLATEDK, 1.2))
        if fine():
            for i in range(n - 1): p.m[i * 4] = p.m[i * 4 + 3] = on(BRASS, 1.6)
        q.add(p); P = q.tree(); q.add(*[volt(k, GLOWA, 2.6).aim(*spot(P, 0, z, 0.35)) for z, k in ((13.4, 2.3), (7.4, 1.25))] if not far() else [])
        q.add(rope(20.6, 6.1, 7.3, m=BRASS.mix(LEATHER, 0.35)))
        if fine(): q.add(rope_ends((7.0, 3.6, 20.4), 9.5, BRASS.mix(LEATHER, 0.35)))
        return q
    def mantle():
        n, k = R(66, 14), rows(6, 2, 0.86); prof = [(0, 37.8, 3.6, 4.4, 0.0), (0.28, 35.4, 6.9, 9.8, -0.1), (0.62, 31.6, 9.2, 13.2, -0.3), (1, 24.6, 10.8, 15.0, -0.8)]; d = [p[0] for p in prof]; g = []
        for u in k:
            zz, rx, ry, cx = (float(np.interp(u, d, [p[j] for p in prof])) for j in (1, 2, 3, 4)); row = []
            for j in range(n): a = tau * j / n; s = abs(math.sin(5.5 * a)) ** 0.55 if fine() else 0.7; f = 1 + 0.030 * ss(0.3, 1, u) * s; row.append((cx + rx * f * math.cos(a), ry * f * math.sin(a), zz + 3.0 * (1 - s) * ss(0.45, 1, u)))  # its hem in round lobes
            g.append(row)
        g = np.array(g); q = surf(g, SLATELT, 0.6, None if far() else SLATEDK, True, middle(g), wall=BRASS)
        if far():
            for i in range(n * (len(k) - 2), n * (len(k) - 1)): q.m[i] = SLATELT.mix(BRASS, 0.45)
            return q
        q.add(hem(np.concatenate([g, g[:, :1]], 1), 0.46, on(BRASS, 0.7), out=0.15)); T = surf(g, SLATELT, closed=True, mid=middle(g)).tree()
        for i in range(11 if best() else 5):  # a scroll of cloud in each lobe
            a0 = (i + 0.5) * tau / 11 * (1 if best() else 2.2); s = 1 if math.sin(a0) >= 0 else -1; m = 13 if best() else 8; P = []
            for v in np.linspace(0, 1, m): r = 2.3 * (1 - 0.80 * v); b = -0.4 + 5.2 * v; P.append(spot(T, a0 + s * r * math.cos(b) / 12.5, 28.9 + r * math.sin(b) * 0.95, 0.25)[0])
            q.add(tube(P, 0.36 * np.linspace(1.0, 0.7, m), on(BRASS, 1.4), 4, least=3))
        q.add(lathe([(-0.6, 2.5), (0.5, 2.5), (1.0, 1.9)], on(COPPER, 1.6), 16, False, False).aim((7.0, 0, 34.0), (1, 0, 0.75)), ball((0, 0, 0), (0.7, 1.8, 1.8), on(GLOWA, 2.2), 11, 6).aim((7.6, 0, 34.5), (1, 0, 0.75)))  # its clasp
        return q
    def head():
        import cult; q = cult.cowl(SLATE, BRASS, 0.94, tip=((-5.4, 0, 5.0), (-8.0, 0, 10.6), (-10.6, 0, 15.4), (-14.4, 0, 17.0)), wide=0.97, eyes_m=AMBER.mix(HOT, 0.45), look=-0.42, at=(1.6, 0, 41.8), eye=dict(w=1.85, h=1.0, tilt=0.30, y=2.5), halo_m=AMBER)
        if fine(): q.add(cult.on_brow(volt(1.35, GLOWA, 2.2).turn('y', -0.62).move(7.0, 0, 9.0), 0.94, -0.42, (1.6, 0, 41.8)))
        return q
    def staff():
        k = R(17, 5); z = np.linspace(-24.4, 26.0, k); P = np.stack([0.55 * np.sin(z * 0.21), 0.5 * np.sin(z * 0.17 + 1), z], 1); q = tube(P, np.interp(z, [-24.4, -10, 14, 26], [1.05, 1.25, 1.3, 1.6]) * (1 + 0.10 * fine() * np.sin(np.arange(k) * 2.3)), WOOD, 8, up=(1, 0, 0), least=4); top = np.array([0, 0, 27.2])
        for h in (-22.6, 11.0, 24.6) if not far() else (24.6,): q.add(upright([(h - 1.3, 1.5), (h - 0.9, 2.05), (h + 0.9, 2.05), (h + 1.3, 1.5)], COPPER.but(bias=0.6), 11, False, False, 5).move(np.interp(h, z, P[:, 0]), np.interp(h, z, P[:, 1]), 0))
        for s in (-1, 1):  # the fork: up, out and in again, its tines hooked over
            q.add(tube(smooth_path([(0, 0, 25.4), (0, s * 3.4, 27.8), (0, s * 5.2, 32.0), (0, s * 3.9, 36.6), (0, s * 2.2, 38.6)], R(13, 5)), np.linspace(1.45, 0.42, R(13, 5)), COPPER, 7, up=(1, 0, 0), least=4))
            if fine(): q.add(claw([(0, s * 4.6, 29.6), (0, s * 7.2, 30.6), (0, s * 8.8, 33.4)], 0.95, COPPER, n=6, steps=5), ball((0, s * 2.1, 38.7), 0.8, COPPERLT, 8, 5))
        if fine():
            q.add(windings(1.55, 1.55, -4.6, 4.6, 8, 0.36, LEATHER).move(0.2, 0.4, 0), claw([(P[0][0], P[0][1], -23.8), (P[0][0], P[0][1], -26.2), (P[0][0], P[0][1], -28.2)], 1.2, COPPERDK, n=6, steps=4))
            for y, l, x in ((-1.0, 5.2, 0.4), (0.2, 6.6, -0.2), (1.3, 4.4, 0.5)): q.add(tube([(2.0 + 0.3 * x, y, 21.4), (3.0 + x, y * 1.5, 19.4)], 0.18, BRASS, 3, least=3, up=(0, 1, 0)), upright([(19.4 - l, 0.62), (19.4, 0.62)], COPPERLT if y else COPPER, 7).move(3.0 + x, y * 1.5, 0))  # chimes
            for y, l in ((-1.6, 8.5), (0.6, 6.5)): q.add(surf([[(-1.6 - 1.4 * w, y + 0.8 * j + 0.9 * math.sin(3 * w + y), 22.6 - l * w) for j in (-1, 1)] for w in np.linspace(0, 1, 6)], on(SLATELT, 0.4), 0.15, on(SLATEDK, 0.4), False, (8, 0, 18)))
        return q
    def light():
        q = Part().add(ball((0, 0, 0), 1.0, AMBER, 12, 8), ball((0, 0, 0), 0.62, on(HOT, 1.6), 9, 6))
        for i in range(7 if best() else 5 if fine() else 2): d = unit([rnd(i, 4) - 0.5, 1.5 * (rnd(i, 5) - 0.5), rnd(i, 6) - 0.4]); q.add(bolt(d * 0.7, d * (1.6 + 0.8 * rnd(i, 7)), 0.13, AMBER.mix(HOT, 0.3), 90 + i, 4, 0.16, 0, False))
        return q
    def cloud():
        L = [((0, 0, 0), (7.6, 7.6, 3.8))]
        for i in range(6): a = i * tau / 6 + 0.3; r = 4.0 + 1.6 * rnd(i, 8); L.append(((6.4 * math.cos(a), 6.4 * math.sin(a), 0.4 + 1.6 * rnd(i, 9)), (r, r, r * 0.82)))
        L += [((-1.0, 1.4, 4.4), (5.4, 5.4, 4.6)), ((1.8, -2.4, 3.8), (4.4, 4.4, 3.8))]; return cumulus(L, -4.4, 9.4, -2.6, 13, 8)
    return dict(robe=robe(), mantle=mantle(), hood=head(), sleeve=arm(SLATE, BRASS, 3.9, 5.2, SLATEDK, 3.6), hand=hand(1.0, PALE_, 1.05, NAILS, 0.2), open=hand(0.12, PALE_, 1.08, NAILS, 0.9), staff=staff(), light=light(), cloud=cloud()), dict(robe=hang(27.0, 1.0), mantle=hang(33.0, 23.0), sleeve=past_elbow())


# --- Ball Lightning -----------------------------------------------------------------------------------------------------------

def balllightning():
    """A knot of lightning: a white-hot heart wound in bands of light, a thin blue shell, bolts crawling over it."""
    def onball(r, a, b): return r * np.array([math.cos(b) * math.cos(a), math.cos(b) * math.sin(a), math.sin(b)])
    def swirl(r, a0, turns, w, m, n):  # a line of light wound round a ball from pole to pole
        u = np.linspace(0.04, 0.96, R(n, 9)); return tube([onball(r, a0 + turns * tau * v, pi * (v - 0.5)) for v in u], w * np.sin(np.linspace(0.1, pi - 0.1, len(u))), m, 4, least=3)
    def core():
        q = ball((0, 0, 0), 8.8, HOT, 24 if not far() else 34, 14 if not far() else 20)
        if not far(): q.add(*[swirl(8.75, a, 1.5, 0.62, on(lit(0.50, 0.78, 1.0), 0.6), 34) for a in (0.0, tau / 3, 2 * tau / 3)])
        return q
    def shell_():
        q = ball((0, 0, 0), 14.0, lit(0.56, 0.82, 1.0, alpha=0.22), 26 if not far() else 36, 15)
        if not far(): q.add(*[swirl(14.0, a, 0.8, 0.55, lit(0.80, 0.94, 1.0, alpha=0.75, bias=0.5), 26) for a in (0.4, 2.5, 4.6)])
        return q
    def arcs(i):  # two or three bolts over a ball about 20 out, forked
        g = np.random.RandomState(60 + i); q = Part()
        for j in range(3 if not far() else 2):
            a, b = j * tau / 3 + g.rand(), (g.rand() - 0.5) * 1.6; h = g.rand() * tau; P = []; n = R(9, 5)
            for k in range(n): P.append(onball(17.0 + 5.5 * math.sin(pi * k / (n - 1)) + 2.0 * g.rand(), a, b)); h += (g.rand() - 0.5) * 1.5; a += 0.26 * math.cos(h) / max(0.35, math.cos(b)); b = max(-1.3, min(1.3, b + 0.26 * math.sin(h)))
            P = np.array(P); w = 0.95 * np.sin(np.linspace(0.25, pi - 0.12, n)); up = np.eye(3)[int(np.argmin(np.abs(P[-1] - P[0])))]
            q.add(tube(P, w, ARC.but(ink=True) if not far() else HOT, 5, least=3, up=up), tube(P, w * 0.5, on(HOT, 2.0), 4, least=3, up=up) if fine() else Part())
            if fine():
                for k in (n // 3, 2 * n // 3): d = unit(P[k]) * 0.8 + unit(P[k] - P[k - 1]) * 0.5 + (g.rand(3) - 0.5); d = unit(d); q.add(tube([P[k], P[k] + d * 3.0 + (g.rand(3) - 0.5) * 2, P[k] + d * 6.0], [0.6, 0.42, 0.05], ARC.but(ink=True), 4, least=3, up=np.eye(3)[int(np.argmin(np.abs(d)))]))
        return q
    def spike(): return tube([(7.5, 0, 0), (12.0, 0.9, 0.5), (15.6, -0.7, -0.4), (21.0, 0.3, 0.2)], [1.0, 0.75, 0.5, 0.04], HOT, 5, least=3, up=(0, 0, 1))
    return dict(core=core(), shell=shell_(), arcs0=arcs(0), arcs1=arcs(1), arcs2=arcs(2), spike=spike()), {}


KIN = dict(DustDevil=dustdevil, SquallGunner=squallgunner, Stormcaller=stormcaller, Grounder=grounder, Pylon=pylon, Lineman=lineman, Thunderhead=thunderhead, BallLightning=balllightning)
STANDS = dict(SquallGunner=('hips', 'skirt', 'chest', 'helm'), Grounder=('hips', 'chest', 'helm'), Lineman=('hips', 'skirt', 'chest', 'head'), Stormcaller=('robe', 'mantle', 'hood'), Thunderhead=('cloud', 'crown'))  # what stands as it was modelled: groups that shade themselves, and lose what can't be seen from above
CLOTHS = ('skirt', 'robe', 'mantle')  # (seen from under as they swing)


def write(out, name):
    """Its groups at each fineness, and how far each corner of one follows its bend."""
    m = Model(); stands = STANDS.get(name, ())
    for li, k in enumerate(Model.LODS):
        Q.k = k; parts, weights = KIN[name]()
        for g, p in parts.items():
            if far(): p.paint(lambda c, w: w.but(ink=False) if w.bias > 0.9 else w)  # (small: only its outside is edged)
            m.put(li, g, p, weights.get(g))
    m.save(out, near=lambda n: [o for o in stands if o != n] if n in stands else [], against=lambda n: [], longest=(6.0, 9.0, 26.0), rays=48, reach=8.0, dark=0.58, free=[g for g in m.groups if g not in stands or g in CLOTHS])


if __name__ == '__main__':
    Model.LODS = Model.LODS if len(Model.LODS) == 1 else (1.0, 0.58, 0.30)
    if os.environ.get('LEVEL'): Model.LODS = (float(os.environ['LEVEL']),)
    for name in sys.argv[2:] or KIN: write('%s/%s.bytes' % (sys.argv[1], name), name)

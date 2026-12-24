"""The Hive Queen's faction in Blender: eight bees in her gold, wax and dark plate, each dressed for its part; and her own Drone, Bomber and Egg.
`Tools/Blender/build.sh hive [Worker ...]` writes Assets/Resources/Models/<Name>.bytes; posed by Game/Views/Models/HiveBlender.cs (hers: QueenKinBlender.cs).

Groups (the pose code places them; its BeeRig table says where on the thorax). Only right-hand parts: the game mirrors them.
  body         round the middle of the thorax, the abdomen behind it (its weight: how far along it, so it curls)
  head         round the neck, looking along x
  wing, hind   along x from the root, leading edge at +y, flat
  legs         the right three, hanging from the thorax (weight: how far down), or `leg`: one 24 long along x, for those that stand
  jaw, plate, visor, lance, needle, sac, arm, fist, cell, cracked, crest, bomb, scarf: what single bees move
The Egg stands on the floor: cup, grub, shell, crown round its upright middle; crack: one of its cracks, on its side along x."""
from shapes import *
from queen import DARK, DARKLT, GOLDEN, HONEY, WAX, WAXDK

BLACK = Mat(0.085, 0.060, 0.070, 0.7); AMBER = Mat(0.98, 0.60, 0.10, 0.35); YELLOW = Mat(0.93, 0.62, 0.11, 0.35); FUR = Mat(0.94, 0.74, 0.34, 0.05); FURDK = Mat(0.62, 0.38, 0.10, 0.05)
ORANGE = Mat(0.95, 0.40, 0.08, 0.6); RUST = Mat(0.55, 0.19, 0.05, 0.5); IVORY = Mat(0.93, 0.88, 0.70, 0.45); BONEW = Mat(0.98, 0.95, 0.86, 0.9); RED = Mat(0.86, 0.16, 0.09, 0.65); REDDK = Mat(0.42, 0.06, 0.05, 0.6)
LIME = lit(0.74, 1.0, 0.20); LIMEDK = Mat(0.42, 0.66, 0.10, 0.5); HONEYLIT = lit(1.0, 0.70, 0.20); LEATHER = Mat(0.40, 0.22, 0.10, 0.25); LEATHDK = Mat(0.22, 0.12, 0.07, 0.25); BRASS = Mat(0.80, 0.56, 0.20, 0.85); GLASS = Mat(1.0, 0.66, 0.16, 1.0, alpha=0.45)
EYE = Mat(0.10, 0.045, 0.05, 1.0); WHITE = lit(1.0, 0.98, 0.92); CROWNCAP = Mat(0.62, 0.10, 0.12, 0.6)

def best(): return Q.k > 0.8
def far(): return Q.k < 0.4  # (the level a swarm is drawn at: about 550 triangles a bee)
def claw(path, r, m, n=7, steps=7, claw=claw): return claw(path, r, m, n=n, steps=steps) if not far() else tube(smooth_path(path, 3), r * np.array([1.0, 0.65, 0.05]), m, 3, True, False, up=np.eye(3)[int(np.argmin(np.abs(np.subtract(path[-1], path[0]))))], least=3)
def orient_out(q, c): return orient(q, lambda p: p - np.asarray(c, float))
def unit(v): v = np.asarray(v, float); return v / max(1e-9, np.linalg.norm(v))
def curve(k, y):
    """A smooth line through (k, y), as a function."""
    p = smooth_path([(a * 10, b, 0) for a, b in zip(k, y)], 60); return lambda u: float(np.interp(u * 10, p[:, 0], p[:, 1]))


# --- What every bee is made of --------------------------------------------------------------------------------------------

def tufts(root, out, back, long, m, seed=0, wild=0.25, m2=None, closed=True, lift=0.34):
    """A row of pointed tufts of fur: from the places `root` (two a tuft), out along `out` (`lift` of their length) and lying back along `back`."""
    root, out = np.asarray(root, float), np.asarray(out, float); n = len(root); back = np.broadcast_to(np.asarray(back, float), (n, 3)); tip = root.copy(); inn = root.copy()
    for j in range(n):
        d = unit(back[j]); l = long * (1 - wild / 2 + wild * rnd(j, seed))
        tip[j] = root[j] + (d * l + out[j] * l * lift if j % 2 else d * l * 0.34 + out[j] * 0.12 * l); inn[j] = root[j] - out[j] * 0.5 + d * l * 0.2
        if j % 2: root[j] = root[j] + out[j] * long * 0.10
    q = skin([root, tip] if far() else [root, tip, inn], m, False, False, closed); k = n if closed else n - 1; mid = root.mean(0); c = (root + tip) / 2
    if (np.cross(root[1] - root[0], tip[0] - root[0]) @ out[0]) < 0: q.f = [f[::-1] for f in q.f]
    if m2 is not None: q.m = [m2 if (i % k) // 2 % 2 else w for i, w in enumerate(q.m)]
    if far(): q.paint(lambda c, w: w.but(ink=False))
    return q


def mane(r, mats, k=15, long=4.5, a0=0.5, a1=2.5, c=(0, 0, 0), seed=1, lie=0.75, lift=0.34, dim=0.10, wild=0.25):
    """Rows of tufts over an egg of radii `r`, from its front (angle a0 from +x) to its back, one row a material."""
    q = Part(); r = np.asarray(r, float); k = max(6, R(k))
    for i, m in enumerate(mats):
        a = a0 + (a1 - a0) * (i / max(1, len(mats) - 1)); ring, out, back = [], [], []
        for j in range(2 * k):
            b = (j + (i % 2)) * pi / k; d = np.array([math.cos(a), math.sin(a) * math.sin(b), math.sin(a) * math.cos(b)]); t = np.array([-math.sin(a), math.cos(a) * math.sin(b), math.cos(a) * math.cos(b)])
            ring.append(d * r + np.array(c, float)); out.append(unit(d / r)); back.append(t * lie + unit(d / r) * (1 - lie))
        q.add(tufts(ring, out, back, long, m, seed + i, m2=m.mix(DARK, dim), lift=lift, wild=wild))
    return q


class Belly:
    """An abdomen along a curve: `at(u, a, off)` is the place on its skin, u along it, a round it from the top to its right."""
    def __init__(self, spine, wide, tall):
        k = np.linspace(0, 1, len(spine)); self.P = smooth_path(spine, 81); self.D = np.gradient(self.P, axis=0); self.w, self.h = curve(k, wide), curve(k, tall)
    def mid(self, u): return np.array([np.interp(u, np.linspace(0, 1, 81), self.P[:, k]) for k in range(3)])
    def way(self, u): return unit([np.interp(u, np.linspace(0, 1, 81), self.D[:, k]) for k in range(3)])
    def at(self, u, a, off=0.0):
        d = self.way(u); y = np.array([0, 1.0, 0]); z = np.cross(y, d); z = z if z[2] > 0 else -z; w, h = max(0.05, self.w(u)), max(0.05, self.h(u)); out = unit(y * math.sin(a) / w + z * math.cos(a) / h)
        return self.mid(u) + y * w * math.sin(a) + z * h * math.cos(a) + out * off, out
    def ring(self, u, n, off=0.0): return np.array([self.at(u, tau * j / n, off)[0] for j in range(n)])
    def shell(self, u0, u1, m, n=22, lip=0.7, over=0.045, under=None, tuck=0.8, trim=None):
        """One plate all the way round: tucked under the one before, swelling to a lip laid over the next."""
        if far(): return skin([self.ring(u, 7, lip * 0.6) for u in (u0, u1)], m, False, False)
        n = sides(n, 7); S = [(u0, -tuck), (u0 + (u1 - u0) * 0.35, 0.15), (u0 + (u1 - u0) * 0.75, lip * 0.75), (min(1, u1 + over * 0.6), lip), (min(1, u1 + over), lip * 0.35), (min(1, u1 + over * 0.7), -tuck)]
        S = S if best() else [S[0], S[2], S[3], S[5]] if fine() else [S[0], S[3], S[5]]
        q = skin([self.ring(u, n, o) for u, o in S], m, False, False)
        if under is not None: q.paint(lambda c, w: under if (c - self.mid(min(1, (u0 + u1) / 2)))[2] < -0.45 * self.h((u0 + u1) / 2) else w)
        if trim is not None and fine(): q.add(tube(self.ring(min(1, u1 + over * 0.6), sides(20, 8), lip), 0.34, on(trim, 0.6), 4, closed=True, up=self.way(u1)))
        return q
    def tuft(self, u, long, m, k=13, seed=0, off=0.0, m2=None, lift=0.34, wild=0.25):
        """A band of fur round it, lying back."""
        k = max(6, R(k)); A = [-(j) * pi / k for j in range(2 * k)]; v = min(1.0, u + 0.06); p = [self.at(u, a, off) for a in A]; return tufts([a for a, _ in p], [b for _, b in p], [unit(self.at(v, a, off)[0] - c + self.way(u) * 0.3) for a, (c, _) in zip(A, p)], long, m, seed, wild, m2, lift=lift)


def stripes(b, N, mats, under=None, trim=None, u0=0.05, u1=0.97, **kw):
    """The abdomen's plates, front to back."""
    q = Part()
    for i in range(N): q.add(b.shell(u0 + (u1 - u0) * i / N, u0 + (u1 - u0) * (i + 1) / N, mats[i % len(mats)], under=under, trim=trim, **kw))
    p, d = b.mid(1.0), b.way(1.0); q.add(ball(p - d * 0.6, (1.6, max(1.0, b.w(1.0) * 1.05), max(1.0, b.h(1.0) * 1.05)), mats[(N - 1) % len(mats)], 10, 6)); return q


def sting(b, long, r, m=BONEW, bend=0.35, n=7):
    p, d = b.mid(1.0), b.way(1.0); u = unit(np.cross((0, 1.0, 0), d)); u = u if u[2] < 0 else -u; return claw([p, p + d * long * 0.55 + u * long * bend * 0.25, p + d * long + u * long * bend], r, m, n=n)


def wing(L, W, vein, pane=(0.99, 0.93, 0.78), root=(1.0, 0.74, 0.30), tip=0.62, rag=0, seed=1, thick=0.75, alpha=0.34):
    """Flat, along x, its leading edge at +y: clear panes, honey-dark at the root, netted with veins."""
    n = R(11, 4); U = np.linspace(0, 1, n); lead = curve((0, 0.15, 0.5, 0.8, 1), (0.10, 0.20, 0.32, 0.30, 0.02)); back = curve((0, 0.2, 0.55, 0.85, 1), (-0.10, -0.32, -0.66, -0.52, -0.02)); C = np.linspace(0, 1, 6 if best() else 4 if fine() else 2)
    def cut(u, c): return 1 - (rag * (rnd(int(u * 9), seed) > 0.45) * 0.45 * (1 - c) if rag else 0)
    G = np.array([[(L * u, W * (lead(u) * c + back(u) * (1 - c)) * cut(u, c), 0) for c in C] for u in U]); q = surf(G, Mat(*pane, 0.85, alpha=alpha), 0.14, Mat(*pane, 0.85, alpha=alpha), False, (L / 2, 0, -9), walls='')
    q.paint(lambda c, m: Mat(*[a + (b - a) * ss(0.0, tip, c[0] / L) for a, b in zip(root, pane)], 0.85, alpha=round(alpha + 0.30 * (1 - ss(0.0, 0.5, c[0] / L)), 2)))
    e = np.array([(L * u, W * lead(u), 0) for u in U]); q.add(tube(e, thick * np.interp(U, [0, 0.3, 1], [1.5, 1.0, 0.45]), vein.but(bias=0.8), 6, not far(), not far(), least=3))
    if fine():
        q.add(tube(np.array([(L * u, W * back(u) * cut(u, 0), 0) for u in U]), thick * 0.42, on(vein, 0.6), 4, least=3))
        for c, a, b in ((0.66, 0.02, 0.93), (0.30, 0.05, 0.80)) if best() else ((0.5, 0.03, 0.9),):
            q.add(tube(np.array([(L * u, W * (lead(u) * c + back(u) * (1 - c)), 0) for u in np.linspace(a, b, R(10, 4))]), thick * 0.42, on(vein, 0.6), 4, least=3))
    if best():
        for u, c0, c1 in ((0.34, 1, 0.66), (0.46, 0.66, 0.30), (0.62, 1, 0.66), (0.60, 0.30, 0.0), (0.74, 0.66, 0.30), (0.30, 0.30, 0.0)): f = lambda u, c: (L * u, W * (lead(u) * c + back(u) * (1 - c)), 0); q.add(tube([f(u, c0), f(u + 0.05, c1)], thick * 0.34, on(vein, 0.6), 4, least=3))
        q.add(ball((L * 0.70, W * lead(0.70) * 0.86, 0), (L * 0.05, W * 0.035, 0.5), on(vein, 0.9), 7, 4))
    return q


def leg(p, r, m, m2=None, claws=BLACK, bristle=None, pads=None):
    """From the hip p[0] over the knee p[1] to the ankle p[2] and the toe p[3]."""
    p = [np.asarray(a, float) for a in p]; m2 = m2 or m; q = Part()
    if not fine(): return q.add(tube([p[0], p[1]], [r * 0.95, r * 1.05], m, 3, least=3, up=(1, 0, 0.2)), tube([p[1], p[2], p[3]], [r * 1.1, r * 0.8, r * 0.12], m2, 3, True, False, least=3, up=(1, 0, 0.2)))
    up = (1, 0, 0.3); A = [p[0] + (p[1] - p[0]) * k for k in (0, 0.3, 0.7, 1)]; B = [p[1] + (p[2] - p[1]) * k for k in (0, 0.35, 0.75, 1)]
    q.add(tube(A, np.array([0.8, 1.2, 1.15, 0.75]) * r, m, 8, up=up), ball(p[1], r * 0.95, m2, 7, 5), tube(B, np.array([0.7, 1.05, 0.9, 0.55]) * r, m2, 7, up=up), claw([p[2] - (p[2] - p[1]) * 0.04, (p[2] + p[3]) / 2 + (0.2, 0, 0.1), p[3]], r * 0.62, claws, n=6, steps=5))
    if bristle is not None and best():
        d = p[2] - p[1]; s = unit(np.cross(d, (1.0, 0.2, 0.1)))
        for i in range(4): b = p[1] + d * (0.18 + 0.19 * i); q.add(claw([b, b + s * r * 0.9 + unit(d) * r * 0.6, b + s * r * 1.5 + unit(d) * r * 1.7], r * 0.34, bristle, n=4, steps=3))
    return q


def three(hips, r, m, m2=None, **kw):
    """The right three legs, hanging: hips = [(hip, knee, ankle, toe)] front to back."""
    q = Part()
    for p in hips: q.add(leg(p, r, m, m2, **kw))
    return q


def eye(c, r, m=EYE, tilt=0.0, yaw=0.0, glint=WHITE, rim=None, n=15):
    """The right eye, a glossy dome with a spark in it."""
    q = Part().add(ball((0, 0, 0), r, m if not far() else m.but(ink=False), n, 9)); r = np.asarray(r, float)
    if rim is not None and fine(): q.add(tube([(r[0] * 0.35, r[1] * 1.02 * math.cos(t), r[2] * 1.02 * math.sin(t)) for t in np.arange(sides(16, 8)) * tau / sides(16, 8)], 0.42, on(rim, 0.6), 5, closed=True, up=(1, 0, 0)))
    if glint is not None and fine(): q.add(ball((r[0] * 0.62, r[1] * 0.42, r[2] * 0.58), (r[0] * 0.20, r[1] * 0.24, r[2] * 0.20), on(glint, 1.4), 6, 4))
    if glint is not None and best(): q.add(ball((r[0] * 0.80, r[1] * 0.05, -r[2] * 0.35), (r[0] * 0.10, r[1] * 0.14, r[2] * 0.12), on(glint, 1.4), 5, 3))
    return q.turn('x', tilt).turn('z', yaw).move(*c)


def lid(c, r, m, cut=0.25, slant=0.5, n=14):
    """A brow over the right eye, low at the nose: what makes a bee cross."""
    r = np.asarray(r, float) * 1.12; q = ball((0, 0, 0), r, m if not far() else m.but(ink=False), n, 9); return q.drop(lambda p: p[2] < r[2] * (cut + slant * p[1] / r[1])).move(*c)


def pair(*parts):
    """Right-hand parts and their left-hand twins."""
    q = Part()
    for p in parts: q.add(p, p.mirror())
    return q


def feeler(path, r, m, tip=None, steps=11):
    k = R(steps, 3 if far() else 4); P = smooth_path(path, k); q = tube(P, np.interp(np.linspace(0, 1, k), [0, 0.35, 0.4, 1], [1.1, 0.8, 1.0, 0.75]) * r, m, 6, not far(), least=3 if far() else 4)
    return q.add(ball(P[-1], r * 1.45, tip or m, 7, 5)) if fine() else q


def write(out, bee):
    """`bee()`: its groups, and how far each corner of one follows its bend."""
    m = Model()
    for li, k in enumerate(Model.LODS):
        Q.k = k; parts, weights = bee()
        for name, p in parts.items(): m.put(li, name, p, weights.get(name))
    for name in {'body', 'head'} & set(m.groups):  # (small, only their outsides are edged: one line round a bee, not one round each of its plates)
        for li, (p, w) in enumerate(m.groups[name]):
            if Model.LODS[li] < 0.4: p.paint(lambda c, k: k.but(ink=False) if k.bias > 0 else k)
    m.save(out, near=lambda n: [n] if n in ('body', 'head', 'cup', 'bomb') else [], longest=(6.0, 9.0, 24.0), rays=48, reach=8.0, dark=0.58)


def curl(x0, x1): return lambda x, y, z: ss(0, 1, (x0 - x) / (x0 - x1)) if x < x0 else 0.0  # (the abdomen's weight)
def hang(z0, z1): return lambda x, y, z: min(1.0, max(0.0, (z0 - z) / (z0 - z1)))                # (the legs')


# --- The bees ---------------------------------------------------------------------------------------------------------------

def worker():
    """Small and plain, fluffed at the neck: a tool strap across its back with a jar of honey, pollen on its hind legs."""
    b = Belly([(-5, 0, 1.0), (-10, 0, 2.6), (-17, 0, 2.4), (-25, 0, -0.6), (-32, 0, -6.4)], (3.6, 8.2, 10.4, 8.8, 1.6), (3.4, 7.6, 9.4, 8.0, 1.5))
    def body():
        q = Part(); q.add(stripes(b, 5, (YELLOW, BLACK), under=HONEY), sting(b, 5.5, 1.3))
        q.add(b.tuft(0.14, 5.0, FUR, 12, 3, 0.4)); q.add(b.tuft(0.36, 4.0, FUR, 13, 5, 0.6)) if fine() else None
        q.add(ball((0, 0, 0), (7.6, 7.4, 7.4), YELLOW, 16, 9), mane((7.4, 7.3, 7.2), (WAX, FUR, FUR) if fine() else (WAX, FUR), 13, 5.0, 0.55, 2.2))
        q.add(ball((-1.6, 0, 4.6), (5.0, 4.4, 3.9), BLACK.but(bias=2.0), 14, 7))
        if fine():  # the strap, its buckle, the jar
            s = hoop((-0.8, 0, 0.4), (0.62, 0.55, 0.0), 8.9, 0.85, LEATHER.but(bias=2.6), 24, 5, ry=9.0, flat=1.9); q.add(s, box((3.4, -5.2, 6.4), (0.8, 1.1, 1.1), on(BRASS, 3.4), 0.3).turn('z', 0))
        j = Part().add(lathe([(-2.8, 0.4), (-2.8, 2.5), (-2.2, 3.0), (1.6, 3.0), (2.3, 2.2)], Mat(1.0, 0.62, 0.10, 0.9), 10), lathe([(2.2, 2.4), (2.4, 2.75), (3.6, 2.75), (3.8, 2.3)], LEATHDK, 10)) if fine() else ball((0, 0, 0), (3.2, 3.0, 3.0), Mat(1.0, 0.62, 0.10, 0.9), 7, 4)
        if best(): j.add(hoop((0, 0, 0), (1, 0, 0), 3.05, 0.4, on(BRASS, 0.6), 14, 4), ball((0.4, 1.6, 2.4), (1.2, 0.5, 0.5), on(WHITE, 0.8), 5, 3))
        q.add(j.paint(lambda c, m: m.but(bias=3.0)).turn('z', 0.9).move(-4.4, 0.6, 9.4)); return q
    def head():
        q = Part(); q.add(ball((5.6, 0, 0), (5.8, 6.8, 6.4), YELLOW, 16, 10).warp(lambda x, y, z: (x, y * (1 + 0.035 * z), z)), ball((9.4, 0, -2.4), (2.6, 3.4, 3.0), WAX.but(bias=0.8), 10, 6))
        r = (3.6, 2.9, 4.6); q.add(pair(eye((6.6, 5.0, 1.0), r, tilt=0.25, yaw=0.35), lid((6.5, 5.1, 1.1), r, YELLOW.but(bias=0.8), 0.30, 0.45), claw([(9.4, 2.4, -4.4), (12.2, 2.9, -5.4), (13.6, 0.5, -5.8)], 1.15, BLACK, n=6, steps=5)))
        q.add(pair(feeler([(8.6, 2.0, 4.6), (11.0, 4.4, 9.0), (15.0, 6.4, 9.4), (17.6, 7.4, 7.2)], 0.72, BLACK)))
        for i, y in enumerate((-1.7, 0, 1.7) if fine() else (0,)): q.add(claw([(7.0, y, 5.2), (8.4, y * 1.5, 8.0), (7.0, y * 2.1, 10.4 - abs(y) * 0.6)], 1.25, FUR.but(bias=1.0), n=5, steps=4))
        return q
    def legs():
        q = three([((3.6, 4.4, -4.6), (7.6, 9.4, -6.6), (7.4, 9.0, -13.0), (9.6, 8.4, -16.4)), ((0.0, 5.0, -5.2), (0.6, 11.4, -7.6), (-1.6, 11.4, -15.2), (-0.4, 11.0, -19.0)), ((-3.6, 4.6, -4.8), (-7.0, 10.6, -7.8), (-11.0, 10.4, -15.4), (-10.6, 10.0, -20.0))], 1.45, BLACK, DARKLT, bristle=FURDK)
        return q.add(ball((-9.0, 11.4, -11.6), (2.5, 2.0, 3.3), AMBER.but(bias=0.8), 9, 6))
    return dict(body=body(), head=head(), legs=legs(), wing=wing(27, 13, HONEY), hind=wing(18, 10, HONEY)), dict(body=curl(-5, -34), legs=hang(-4, -20))


def dome(c, r, m, lon, lat, n=9, k=6, thick=0.9, inner=None, rim=None, rim_r=0.55):
    """A bowed plate cut from an egg: `lon` round z from ahead toward its right, `lat` up from level."""
    r = np.asarray(r, float); n, k = R(n, 3), R(k, 3); G = np.array([[(r[0] * math.cos(a) * math.cos(b), r[1] * math.sin(a) * math.cos(b), r[2] * math.sin(b)) for a in np.linspace(lon[0], lon[1], n)] for b in np.linspace(lat[1], lat[0], k)])
    if far(): return surf(G, m, thick, None, False, (0, 0, 0)).move(*c)
    q = surf(G, m, thick, inner or m.mix(DARK, 0.5), False, (0, 0, 0), walls='tbs')
    if rim is not None: e = np.vstack([G[0], G[1:, -1], G[-1][::-1][1:], G[1:-1, 0][::-1]]); q.add(tube(e, rim_r, on(rim, 0.8), 5 if fine() else 3, closed=True, up=unit(G.reshape(-1, 3).mean(0)), least=3))
    return q.move(*c)


def hexagon(r, n=6, a0=0.0): return [(r * math.sin(a0 + k * tau / n), r * math.cos(a0 + k * tau / n)) for k in range(n)][::-1]  # (its points up and down, anticlockwise seen from ahead)


def badge(p, out, r, m, core, up=(1, 0, 0), bias=2.0):
    """A cell of light set in a gold rim."""
    if far(): return Part().add(skin([np.array([(x, y * k, z * k) for y, z in hexagon(r)]) for x, k in ((-0.4, 1.1), (0.5, 1.0), (0.5, 0.7))], on(m, bias), False, True).paint(lambda c, w: on(core, bias) if math.hypot(c[1], c[2]) < r * 0.6 else w)).aim(p, out, up)
    q = Part().add(tube([(0.3, y, z) for y, z in hexagon(r)], r * 0.17, on(m, bias + 0.3), 5, closed=True, up=(1, 0, 0), least=3), plate([(y * 0.92, z * 0.92) for y, z in hexagon(r)], 0.5, on(core, bias)).move(0.35)); return q.aim(p, out, up)


def soldier():
    """Plated in burnt orange and gold, a crest on its helm, jaws like sabres. `plate` and `visor` close as it charges."""
    b = Belly([(-5, 0, 0.6), (-11, 0, 2.8), (-19, 0, 2.6), (-28, 0, -1.2), (-36, 0, -8.6)], (4.4, 9.6, 11.6, 9.6, 1.8), (4.2, 8.8, 10.6, 8.8, 1.7))
    def body():
        q = Part(); q.add(stripes(b, 5, (ORANGE, DARK), under=RUST, trim=GOLD, lip=1.0), sting(b, 8.5, 1.9))
        for i in range(5):  # a spike on each plate
            u = 0.05 + 0.92 * (i + 0.8) / 5; p, o = b.at(u, 0, 0.6); w = b.way(u); l = (3.6, 5.0, 5.4, 4.6, 3.4)[i]; q.add(claw([p - o * 0.6 - w, p + o * l * 0.6 + w * l * 0.3, p + o * l * 0.8 + w * l * 1.1], 1.5 if i < 4 else 1.1, on(BONEW, 1.0) if not fine() else BONEW.but(bias=1.0), n=6, steps=5))
        q.add(ball((0, 0, 0), (8.0, 7.8, 7.4), DARK, 14, 8), dome((-0.6, 0, 0.4), (9.0, 8.6, 8.4), ORANGE.but(bias=1.4), (-pi, pi - 0.001), (0.50, 1.45), 22, 5, 0.8, rim=None))
        q.add(hoop((-0.6, 0, 4.6), (0, 0, 1), 7.7, 0.7, on(GOLD, 2.2), 22, 5, ry=7.4)) if fine() else None
        q.add(badge((-1.2, 0, 8.5), (0, 0, 1), 3.5, GOLD, HONEYLIT, bias=3.0))
        q.add(hoop((5.0, 0, 0.2), (1, 0, 0.05), 6.9, 1.35, GOLD.but(bias=0.6), 20, 6)) if not far() else None  # the gorget
        if best():
            for a in (-0.75, 0.75, 2.3, -2.3): q.add(stud((-0.6 + 7.6 * math.cos(a), 7.3 * math.sin(a), 6.0), (math.cos(a) * 0.7, math.sin(a) * 0.7, 0.8), 0.75, GOLD, 2.6))
        return q
    def head():
        q = Part(); q.add(ball((5.6, 0, -0.4), (6.0, 6.4, 6.0), DARK, 14, 9), dome((5.0, 0, 0.2), (7.2, 7.4, 7.0), ORANGE.but(bias=1.0), (-pi, pi - 0.001), (0.30, 1.50), 20, 5, 0.8))
        q.add(dome((5.0, 0, 0.2), (7.7, 7.9, 7.2), GOLD.but(bias=1.6), (-1.45, 1.45), (0.24, 0.48), 13, 3, 0.7))  # the brow
        q.add(pair(plate([(-2.4, 0.5), (-1.0, -1.1), (2.0, -0.7), (2.4, 0.9)], 0.8, on(HONEYLIT, 2.2)).turn('z', 0.55).move(10.9, 3.4, -0.4)))
        k = 6 if fine() else 4 if not far() else 3  # the crest: a comb of stiff bristles down the middle
        for i in range(k):
            a = 0.35 + 1.75 * i / (k - 1); d = np.array([math.cos(a), 0, math.sin(a)]); p = np.array([5.0, 0, 0.2]) + d * 6.8; l = 5.0 + 3.4 * math.sin(pi * (i + 0.7) / k); q.add(claw([p - d, p + d * l * 0.6 + (-l * 0.25, 0, 0), p + d * l + (-l * 0.75, 0, 0)], 2.0, RED.but(bias=0.8)) if far() else sweep([p - d, p + d * l * 0.6 + (-l * 0.25, 0, 0), p + d * l + (-l * 0.75, 0, 0)], [1.0, 0.9, 0.1], [2.1, 1.9, 0.2], (RED if i % 2 == 0 else RUST).but(bias=0.8), 5, up=(0, 1, 0), steps=R(5, 3)))
        q.add(pair(feeler([(9.2, 3.2, 4.6), (13.0, 6.2, 8.4), (17.0, 8.6, 6.4)], 0.8, DARKLT, GOLD))); return q
    def visor():
        q = dome((0, 0, 0), (8.1, 7.9, 7.6), ORANGE.but(bias=2.6), (-1.05, 1.05), (-0.62, -0.02), 11, 4, 0.7, rim=GOLD if fine() else None, rim_r=0.45)
        if best(): q.add(pair(*[box((8.0 * math.cos(a), 7.9 * math.sin(a), -2.6), (0.35, 0.35, 1.2), on(DARK, 3.4), 0.1).turn('z', 0) for a in (0.18, 0.5)]))
        return q
    def jaw():
        q = Part(); P = smooth_path([(-1.0, 0, 0), (4.4, 4.6, 0), (10.6, 4.6, -0.4), (15.6, -1.6, -0.8)], R(12, 5)); u = np.linspace(0, 1, len(P)); q.add(tube(P, np.interp(u, [0, 0.3, 0.75, 1], [2.2, 2.3, 1.5, 0.12]), DARK, 8, up=(0, 0, 1), flat=0.72).paint(lambda c, m: BONEW if c[0] > 9.2 else m))
        for i, k in enumerate((0.36, 0.52, 0.66) if fine() else (0.5,)): p = P[int(k * (len(P) - 1))]; q.add(claw([p + (0, -0.6, 0), p + (1.0, -2.8, -0.1), p + (2.4, -4.2 + i * 0.6, -0.2)], 1.25, BONEW, n=5, steps=4))
        if fine(): q.add(tube([P[int(0.2 * (len(P) - 1))] + (2.1 * math.cos(t) * 0.75, 2.1 * math.cos(t) * -0.7, 1.7 * math.sin(t)) for t in np.arange(10) * tau / 10], 0.45, on(GOLD, 0.8), 4, closed=True, up=(0.7, 0.7, 0)))
        return q
    def plate_():
        q = dome((0, -3.0, 0), (9.6, 6.4, 8.2), ORANGE.but(bias=1.0), (pi / 2 - 1.15, pi / 2 + 1.15), (-0.75, 0.95), 11, 7, 1.0, rim=GOLD, rim_r=0.62)
        q.add(dome((-1.5, -3.0, 1.0), (10.4, 7.2, 8.8), RUST.but(bias=1.6), (pi / 2 - 0.75, pi / 2 + 1.0), (0.30, 1.05), 9, 4, 0.8, rim=GOLD, rim_r=0.5)) if fine() else None
        if best(): q.add(stud((1.0, 3.45, -1.6), (0.1, 1, -0.2), 1.0, GOLD, 2.2), stud((-3.6, 3.0, -1.6), (-0.3, 1, -0.2), 0.8, GOLD, 2.2))
        return q
    def legs(): return three([((3.8, 4.8, -4.6), (8.4, 10.2, -6.4), (8.6, 9.8, -13.6), (11.4, 9.0, -17.4)), ((0.0, 5.4, -5.2), (0.6, 12.6, -7.4), (-1.6, 12.4, -15.8), (-0.4, 11.8, -20.0)), ((-3.8, 5.0, -4.8), (-7.6, 11.6, -7.6), (-12.2, 11.2, -16.0), (-12.0, 10.8, -21.0))], 1.75, DARK, ORANGE, claws=BONEW, bristle=BONEW)
    return dict(body=body(), head=head(), visor=visor(), jaw=jaw(), plate=plate_(), legs=legs(), wing=wing(29, 13, RUST, root=(1.0, 0.50, 0.16)), hind=wing(19, 10, RUST, root=(1.0, 0.50, 0.16))), dict(body=curl(-5, -38), legs=hang(-4, -21))


def comb():
    """A stout wax-builder under a cap of poured wax, both arms in the grips of a shield of seven honey cells (`cell`; `crest` its middle one;
    `cracked`: the next to go)."""
    PALE = WAX.mix(YELLOW, 0.30); b = Belly([(-5, 0, 0.6), (-10, 0, 2.2), (-17, 0, 2.0), (-25, 0, -1.2), (-32, 0, -7.0)], (4.2, 9.4, 11.6, 9.6, 1.8), (4.0, 8.6, 10.4, 8.8, 1.7)); RAD = 11.2
    def body():
        q = Part(); q.add(stripes(b, 5, (PALE, DARKLT), under=HONEY, lip=0.8), sting(b, 5, 1.4), b.tuft(0.14, 5.0, WAX, 12, 3, 0.4)); q.add(b.tuft(0.36, 4.0, WAX, 13, 5, 0.6)) if fine() else None
        q.add(ball((0, 0, 0), (8.2, 8.4, 7.8), PALE, 14, 9), mane((8.0, 8.2, 7.6), (WAX, FUR, WAX) if fine() else (WAX, FUR), 13, 5.0, 0.55, 2.1))
        # a harness: two straps over the back, a brass ring where they cross, wax blocks at its flanks
        q.add(ball((-1.4, 0, 4.4), (5.6, 5.4, 4.6), LEATHER.but(bias=2.0), 12, 7), badge((-1.6, 0, 9.0), (0, 0, 1), 2.9, BRASS, HONEY.but(gloss=0.9), bias=3.0))
        if fine(): q.add(pair(tube([(3.6, 2.6, 7.4), (4.4, 6.0, 4.6), (3.6, 8.4, 0.0), (1.6, 7.6, -4.0)], 0.95, on(LEATHER, 2.4), 5, flat=0.6), box((-2.4, 8.4, 0.4), (2.2, 1.3, 2.0), on(WAX, 2.4), 0.5)))
        return q
    def head():
        q = Part(); q.add(ball((5.4, 0, -0.6), (5.8, 6.8, 6.0), PALE, 16, 9), ball((9.2, 0, -3.0), (2.5, 3.2, 2.8), WAXDK.but(bias=0.8), 9, 6)); r = (3.4, 2.6, 4.0); q.add(pair(eye((6.8, 5.0, -0.2), r, tilt=0.25, yaw=0.35), claw([(9.2, 2.4, -4.8), (12.0, 2.9, -5.8), (13.2, 0.5, -6.2)], 1.2, DARK, n=6, steps=5)))
        # the cap: poured wax in six sides, its rim run into drips, a gold cell on its brow
        cap = [(1.4, 8.3), (3.2, 8.5), (6.4, 6.9), (8.6, 3.6), (9.2, 0.6)]; c = skin([np.array([(5.0 + r2 * math.cos(a) * 0.98, r2 * math.sin(a), z) for a in np.arange(6) * tau / 6 + pi / 6]) for z, r2 in cap], WAX.but(bias=1.2), False, True)
        if fine(): c.bevel(0.6); c.add(skin([np.array([(5.0 + (r2 + 0.1) * math.cos(a) * 0.98, (r2 + 0.1) * math.sin(a), z) for a in np.arange(24) * tau / 24 + pi / 6 for r2 in [8.6 * math.cos(pi / 6) / math.cos((a - pi / 6) % (pi / 3) - pi / 6) * k]]) for z, k in ((0.9, 0.95), (0.9, 1.03), (2.6, 1.05), (3.0, 0.97))], GOLD.but(bias=1.8), False, False))
        q.add(c.turn('y', -0.10)); q.add(badge((12.1, 0, 4.6), (1, 0, 0.35), 1.9, GOLD, HONEYLIT, up=(0, 0, 1), bias=3.0)) if fine() else None
        if best():
            for a, l in ((0.9, 2.6), (1.7, 1.6), (2.5, 3.0), (-1.2, 2.0), (-2.2, 2.4), (3.3, 1.4)): p = np.array([5.0 + 8.2 * math.cos(a), 8.2 * math.sin(a), 1.8]); q.add(tube([p, p - (0, 0, l * 0.6), p - (0, 0, l)], [0.9, 0.7, 0.85], on(WAX, 1.4), 6, up=(1, 0, 0)))
        q.add(pair(feeler([(10.4, 3.4, 3.4), (13.4, 6.2, 6.6), (16.6, 8.0, 5.0)], 0.75, DARK))); return q
    def cell(kind=0):
        q = Part(); r = RAD; hx = lambda x, k: np.array([(x, y, z) for y, z in hexagon(r * k)]); wax = (WAX.mix(FUR, 0.25)).but(gloss=0.35); dk = WAXDK.but(gloss=0.3)
        rows = [(-3.6, 0.72), (-2.2, 0.97), (1.6, 0.985), (2.6, 0.90), (2.4, 0.76), (0.4, 0.70)] if fine() else [(-2.6, 0.95), (2.0, 0.97), (2.2, 0.74), (0.6, 0.70)] if not far() else [(-2.6, 0.95), (2.1, 0.97), (0.9, 0.72)]
        q.add(skin([hx(x, k) for x, k in rows], wax, True, False).paint(lambda c, m: dk if math.hypot(c[1], c[2]) < r * 0.70 and c[0] > 0 else m))
        full = Mat(1.0, 0.56, 0.07, 1.0) if kind != 1 else Mat(0.55, 0.26, 0.05, 0.9); top = 1.7 if kind != 1 else 0.2
        dm = [(0.5, 0.71), (1.0, 0.58), (top, 0.30)] if fine() else [(0.7, 0.71)]
        q.add(skin([hx(x, k) for x, k in dm], full.but(ink=False), False, True))
        if kind == 0 and fine(): q.add(plate([(a * 0.62 + 0.4, c * 0.62 - 0.6) for a, c in hexagon(r * 0.52)], 0.2, on(lit(1.0, 0.76, 0.26), 0.8)).move(1.75), ball((1.9, -r * 0.24, r * 0.36), (0.3, r * 0.13, r * 0.06), on(WHITE, 1.6), 7, 4).turn('x', 0))
        if kind == 0 and best(): q.add(ball((1.7, r * 0.26, -r * 0.30), (0.4, 0.7, 0.7), on(lit(1.0, 0.86, 0.5), 1.4), 6, 4), ball((1.7, r * 0.10, -r * 0.44), (0.4, 0.45, 0.45), on(lit(1.0, 0.86, 0.5), 1.4), 6, 4))
        if kind == 1:  # crazed, a corner gone, honey running out
            g = np.random.RandomState(4)
            for a in (0.3, 1.5, 2.5, 3.9, 5.2) if fine() else (0.6, 2.7, 4.6): P = [np.array([2.4, 0.6, 0.4])] + [np.array([2.7 if k > 0.6 else 1.5, math.sin(a + 0.35 * (g.rand() - 0.5)) * r * k, math.cos(a + 0.35 * (g.rand() - 0.5)) * r * k]) for k in (0.34, 0.66, 0.96)]; q.add(tube(P, [0.3, 0.55, 0.5, 0.4], on(DARK, 1.8), 4, up=(1, 0, 0), least=3))
            q.add(tube([(2.4, 1.0, -r * 0.55), (3.2, 1.2, -r * 0.9), (2.8, 1.3, -r * 1.25)], [1.3, 1.1, 1.5], on(Mat(1.0, 0.58, 0.08, 1.0), 1.4), 6, up=(1, 0, 0)))
        if kind == 2:  # the Queen's crown in gold
            m = on(GOLD, 1.8); s = r * 0.050; q.add(plate([(y * s, z * s) for y, z in ((-8, -6), (8, -6), (9.5, 5.5), (4.4, 0.5), (0, 8.5), (-4.4, 0.5), (-9.5, 5.5))], 1.0, m, 0.15).move(2.6)); q.add(*[ball((2.6, y * s, z * s), 0.75, on(HONEYLIT if y == 0 else GOLD, 2.4), 7, 5) for y, z in ((0, 9.6), (9.8, 6.6), (-9.8, 6.6))]) if fine() else None
        return q
    def arm():
        q = Part(); q.add(tube([(-0.4, 0, 0), (3, 0, 0), (8, 0, 0), (11, 0, 0), (12.5, 0, 0), (16, 0, 0), (21, 0, 0), (24, 0, 0)] if fine() else [(0, 0, 0), (12, 0, 0), (24, 0, 0)], [1.5, 2.2, 2.0, 1.4, 1.6, 2.1, 1.5, 1.3] if fine() else [1.8, 1.7, 1.3], DARK, 8, least=4).paint(lambda c, m: DARKLT if c[0] > 12 else m)); q.add(ball((24, 0, 0), (2.0, 1.8, 1.8), BLACK, 8, 5)); return q
    def legs(): return three([((0.0, 5.2, -5.2), (0.6, 12.0, -7.6), (-1.6, 12.0, -15.2), (-0.4, 11.4, -19.0)), ((-3.6, 4.8, -4.8), (-7.0, 11.0, -7.8), (-11.0, 10.8, -15.4), (-10.6, 10.4, -20.0))], 1.6, DARK, DARKLT, bristle=WAXDK)
    return dict(body=body(), head=head(), legs=legs(), arm=arm(), cell=cell(0), cracked=cell(1), crest=cell(2), wing=wing(26, 12.5, HONEY), hind=wing(17, 9.5, HONEY)), dict(body=curl(-5, -34), legs=hang(-4, -20), arm=lambda x, y, z: ss(9.0, 14.6, x))


def lobber():
    """A honeypot ant's cousin on six planted legs: goggles, a bandolier of jars, and the belly a glass pot of honey with a brass spout (`sac`)."""
    def body():
        q = Part(); q.add(ball((0, 0, 0), (7.2, 7.0, 6.6), GOLDEN, 14, 9), mane((7.0, 6.8, 6.4), (FUR, FURDK), 12, 4.6, 0.6, 1.5), ball((-6.4, 0, 1.6), (4.0, 3.6, 3.6), DARK, 10, 6), ball((-1.4, 0, 3.6), (5.0, 4.6, 4.0), DARK.but(bias=1.6), 12, 7))
        if fine():  # the bandolier and its jars
            H = [(math.cos(a), math.sin(a)) for a in np.arange(26) * tau / 26]; x, u, w = unit((0.45, 0.72, 0.30)), None, None; u = unit(np.cross(x, (0, 0, 1))); w = np.cross(x, u)
            q.add(tube([np.array([0.4, 0, 0.2]) + 8.0 * c * u + 7.8 * s * w for c, s in H], 1.0, LEATHER.but(bias=2.2), 5, closed=True, up=x, flat=1.0))
            for a in ((-2.35, -1.75, -1.15, -0.55) if best() else (-2.1, -1.2)):
                p = np.array([0.4, 0, 0.2]) + 8.8 * math.cos(a) * u + 8.6 * math.sin(a) * w; o = unit(p); o2 = o if o[2] > -0.2 else -o; q.add(lathe([(-0.6, 1.5), (1.8, 1.6), (2.1, 1.1), (2.9, 1.1)], AMBER.but(bias=3.0, gloss=0.9), 8).paint(lambda c, m: on(LEATHDK, 3.2) if (c - p) @ o > 2.0 else m).aim(p, o, x))
        return q
    def head():
        q = Part(); q.add(ball((5.0, 0, 0), (5.4, 6.2, 5.6), GOLDEN, 14, 9), dome((4.6, 0, 0.3), (6.2, 6.8, 6.3), LEATHER.but(bias=1.0), (-pi, pi - 0.001), (0.42, 1.5), 18, 5, 0.6))  # a leather cap
        q.add(pair(lathe([(-1.6, 2.7), (0.6, 3.2), (1.5, 3.2), (1.7, 2.5)], BRASS.but(bias=1.4), 12, False, False).aim((8.0, 3.1, 1.7), (1, 0.42, 0.16)), ball((8.9, 3.4, 1.9), (1.2, 2.5, 2.5), Mat(0.98, 0.52, 0.06, 1.0, bias=1.8, ink=False), 10, 6).turn('z', 0)))
        q.add(pair(ball((10.0, 4.2, 3.2), (0.4, 0.8, 0.7), on(WHITE, 2.6), 6, 4))) if fine() else None
        q.add(hoop((4.6, 0, 1.7), (0, 0.12, 1), 6.7, 0.85, on(LEATHDK, 1.6), 18, 5, ry=7.0, flat=1.5)) if fine() else None
        q.add(lathe([(0, 2.6), (2.4, 2.2), (4.0, 1.5), (4.6, 1.8), (4.9, 1.2)], DARK, 9).aim((8.4, 0, -2.6), (1, 0, -0.35)), pair(claw([(8.6, 2.8, -4.0), (11.6, 3.6, -5.2), (13.2, 1.4, -5.8)], 1.1, BLACK, n=6, steps=5), feeler([(7.4, 2.0, 5.2), (9.6, 5.0, 9.0), (13.2, 7.4, 7.6)], 0.75, DARK, AMBER)))
        return q
    def sac():
        b = Belly([(-1, 0, 0), (-6, 0, 1.0), (-14, 0, 1.6), (-22, 0, 1.0), (-28, 0, 0.4)], (3.6, 11.0, 14.2, 11.4, 4.2), (3.4, 10.6, 13.6, 11.0, 4.0)); q = Part(); n = sides(22, 7); U = np.linspace(0, 1, R(12, 5)); M = np.array([b.mid(u) for u in U])
        q.add(surf([b.ring(u, n, 0) for u in U], GLASS, closed=True, mid=M), surf([b.ring(u, n, 0) * 0.80 + b.mid(u) * 0.20 for u in U], Mat(1.0, 0.56, 0.07, 0.6, bias=-2.0, ink=False), closed=True, mid=M), *([ball((-13, 0, -1), (7.2, 7.4, 7.0), on(HONEYLIT, 0.6), 14, 8)] if not far() else []))
        for i in range(9 if best() else 4 if fine() else 0): a = rnd(i, 2) * 2.4 - 1.2; q.add(ball(b.at(0.22 + 0.62 * rnd(i, 5), a * 1.3, -1.6)[0], 0.55 + 0.7 * rnd(i, 7), on(lit(1.0, 0.90, 0.55), 1.0), 7, 4))
        # two plates over its top, brass bands, the light on the glass
        A = np.linspace(-0.85, 0.85, R(11, 4))
        for u0, u1, m in ((0.05, 0.30, GOLDEN), (0.27, 0.50, DARK)): G = np.array([[b.at(u0 + (u1 - u0) * v - 0.03 * (a / 0.85) ** 2, a * (1 - 0.12 * v), 0.4 + 0.9 * v)[0] for a in A] for v in np.linspace(0, 1, R(5, 2))]); q.add(surf(G, m.but(bias=1.0), 0.8, DARKLT, False, (-13, 0, 0), walls='bs')); q.add(tube(G[-1], 0.5, on(GOLD, 1.6), 5)) if fine() else None
        for u in (0.56, 0.86) if not far() else (0.6,): q.add(tube(b.ring(u, sides(22, 7), 0.25), 0.8, BRASS.but(bias=0.9), 6, closed=True, up=b.way(u), least=3))
        if fine():
            q.add(pair(tube([b.at(u, 0.85, 0.35)[0] for u in np.linspace(0.05, 0.86, R(12, 6))], 0.6, on(BRASS, 1.0), 5)), tube([b.at(u, -0.95, 0.2)[0] for u in np.linspace(0.60, 0.78, 5)], [0.2, 0.7, 0.8, 0.6, 0.2], on(WHITE.but(alpha=0.8), 1.4), 5))
        p, d = b.mid(1.0), b.way(1.0); q.add(lathe([(-1.6, 4.6), (0.4, 4.4), (1.4, 2.6), (4.4, 2.2), (5.4, 3.4), (6.4, 3.6), (6.5, 2.4), (4.6, 1.4)], BRASS, 12, False, False).aim(p, d), ball(p + d * 5.8, (1.7, 2.2, 2.2), on(HONEYLIT, 0.8), 9, 6)) if not far() else q.add(lathe([(-0.6, 4.4), (2.4, 2.2), (6.4, 3.6)], BRASS, 6, False, True).aim(p, d)); return q
    def leg_():
        q = Part(); p = [(-0.6, 0, 0), (2.5, 0, 0), (7.5, 0, 0), (11, 0, 0), (12.6, 0, 0), (15, 0, 0), (20, 0, 0), (23, 0, 0), (24.4, 0, -0.4)]; r = [1.4, 2.3, 2.3, 1.4, 1.5, 2.0, 1.4, 1.0, 0.2]
        q.add(tube(p if fine() else [p[0], p[3], p[6], p[8]], r if fine() else [1.8, 1.8, 1.4, 0.2], GOLDEN, 8, least=4).paint(lambda c, m: DARK if c[0] > 11.4 or 4.6 < c[0] < 7.0 and fine() else m)); q.add(ball((12, 0, 0.2), 1.9, DARK, 8, 5)) if fine() else None
        if fine(): q.add(tube([(17.0, 1.9 * math.cos(t), 1.9 * math.sin(t)) for t in np.arange(10) * tau / 10], 0.4, on(BRASS, 0.6), 4, closed=True, up=(1, 0, 0)))
        if best(): q.add(*[claw([(x, 0, 1.2), (x + 0.9, 0, 2.8), (x + 2.2, 0, 3.6)], 0.55, WAX, n=4, steps=3) for x in (14.5, 18.4)])
        return q
    return dict(body=body(), head=head(), sac=sac(), leg=leg_(), wing=wing(19, 10, HONEY), hind=wing(13, 8, HONEY)), dict(leg=lambda x, y, z: 1.0 if x > 12.05 else 0.5 if x > 11.5 else 0.0)


def stinger():
    """Sleek and black, lit with venom: bands of it down its belly, two tanks on its back, a barbed lance that holds the charge."""
    INK = Mat(0.13, 0.125, 0.12, 0.85); b = Belly([(-4.6, 0, 0.6), (-9, 0, 1.4), (-17, 0, 1.6), (-26, 0, -1.0), (-34, 0, -7.4)], (2.2, 5.8, 8.2, 6.8, 1.2), (2.1, 5.6, 7.8, 6.4, 1.1)); PALE = Mat(0.90, 0.86, 0.52, 0.5)
    def body():
        q = Part(); q.add(stripes(b, 6, (INK, LIMEDK), lip=0.8, trim=None), sting(b, 8.0, 1.4, on(LIME, 0.2)))
        for i in range(6): 
            if i % 2 == 0 and fine(): q.add(tube(b.ring(0.05 + 0.92 * (i + 1.02) / 6, sides(18, 8), 0.75), 0.42, on(LIME, 0.7), 4, closed=True, up=b.way(0.5)))
        q.add(ball((0, 0, 0), (7.0, 6.2, 6.2), INK, 14, 9), mane((6.6, 5.9, 5.9), (PALE,), 12, 4.2, 0.55, 0.55), dome((0, 0, 0.2), (7.6, 6.8, 7.0), PALE.but(bias=1.0), (-pi, pi - 0.001), (0.95, 1.5), 14, 3, 0.6))
        for s in (-1, 1):  # the tanks and the hoses to its lance
            t = Part().add(ball((0, 0, 0), (4.8, 2.5, 2.5), on(LIME, 1.8), 11, 7), ball((0, 0, 0), (5.3, 3.0, 3.0), Mat(0.8, 1.0, 0.45, 1.0, alpha=0.35, bias=2.2), 11, 7), *[hoop((x, 0, 0), (1, 0, 0), 2.75, 0.55, on(INK, 2.6), 12, 5) for x in ((-2.2, 2.2) if fine() else ())]); q.add(t.turn('y', -0.25).turn('z', -s * 0.22).move(-2.6, s * 3.3, 7.2))
            if fine(): q.add(tube([(1.8, s * 3.0, 8.4), (5.0, s * 4.6, 8.4), (7.2, s * 4.2, 4.6)], 0.65, INK.but(bias=2.0), 6))
        return q
    def head():
        q = Part(); q.add(ball((4.8, 0, 0), (5.4, 5.2, 5.0), INK, 14, 9), ball((7.2, 0, -1.6), (3.4, 3.4, 3.0), PALE.but(bias=0.6), 10, 6)); q.add(pair(ball((5.8, 3.9, 1.2), (3.1, 2.1, 3.7), on(LIME.mix(LIMEDK.but(glow=True), 0.35), 0.6), 12, 7).turn('x', 0), lid((5.8, 3.9, 1.2), (3.1, 2.1, 3.7), INK.but(bias=1.2), 0.18, 0.55)))
        q.add(lathe([(-2, 3.0), (1.2, 2.7), (2.4, 3.1), (3.4, 3.1), (3.7, 2.2)], INK, 11, False, True).aim((8.6, 0, -2.0), (1, 0, 0)), pair(feeler([(7.4, 1.9, 4.0), (10.4, 5.4, 9.0), (15.6, 9.6, 9.6), (19.0, 12.0, 7.6)], 0.62, INK, on(LIME, 0.2)))); return q
    def lance():  # from the mouth to its tip: L long
        L = 45.0; q = Part(); q.add(lathe([(0, 2.4), (3, 2.7), (5, 1.9), (16, 1.55), (30, 1.15), (38, 0.9)] if fine() else [(0, 2.4), (4, 2.4), (38, 0.9)], INK, 8, True, False)); q.add(lathe([(37, 1.6), (39.5, 1.75), (L, 0.05)], on(LIME, 0.3, ), 7, True, False).paint(lambda c, m: m.but(ink=True)))
        for i, x in enumerate((9.0, 13.5, 18.0, 22.5, 27.0, 31.5) if best() else (12, 21, 30) if fine() else (20,)): q.add(hoop((x, 0, 0), (1, 0, 0), 1.75 - 0.020 * x, 0.6, on(LIME, 0.8), 9, 4))
        for a in np.arange(3 if fine() else 2) * tau / (3 if fine() else 2) + pi / 2:
            d = np.array([0, math.cos(a), math.sin(a)])
            for x, l in ((38.5, 4.6), (34.0, 3.6)) if fine() else ((38, 4.8),): q.add(claw([(x, d[1] * 0.8, d[2] * 0.8), (x - l * 0.5, d[1] * l * 0.55, d[2] * l * 0.55), (x - l * 1.2, d[1] * l * 0.75, d[2] * l * 0.75)], 0.95, BONEW, n=5, steps=4))
        return q
    def legs(): return three([((3.2, 3.8, -3.8), (7.0, 8.6, -5.4), (7.4, 8.4, -13.0), (10.0, 7.8, -17.4)), ((0.0, 4.4, -4.4), (0.4, 10.4, -6.4), (-2.6, 10.4, -15.6), (-1.6, 10.0, -20.6)), ((-3.2, 4.0, -4.0), (-7.0, 9.6, -6.6), (-13.4, 9.4, -15.8), (-13.6, 9.0, -21.4))], 1.15, INK, INK, claws=LIMEDK)
    return dict(body=body(), head=head(), lance=lance(), legs=legs(), wing=wing(30, 10.5, LIMEDK, pane=(0.90, 1.0, 0.72), root=(0.70, 1.0, 0.25)), hind=wing(20, 8, LIMEDK, pane=(0.90, 1.0, 0.72), root=(0.70, 1.0, 0.25))), dict(body=curl(-4, -36), legs=hang(-3, -21))


def needler():
    """A marksman: long, ivory and narrow, a brass scope over one eye, its needle a rifle's barrel, the seven rounds fanned on its back (`needle`)."""
    SOOT = Mat(0.17, 0.135, 0.15, 0.6); b = Belly([(-4.6, 0, 0.4), (-10, 0, 1.4), (-19, 0, 1.4), (-29, 0, -1.2), (-38, 0, -6.4)], (2.0, 5.4, 7.0, 5.8, 1.0), (1.9, 5.2, 6.8, 5.6, 0.9))
    def body():
        q = Part(); q.add(stripes(b, 6, (IVORY, SOOT), under=WAXDK, trim=BRASS, lip=0.75), sting(b, 6.0, 1.1))
        q.add(ball((0, 0, 0), (7.0, 6.0, 6.0), IVORY, 14, 9), mane((6.6, 5.7, 5.7), (BONEW.but(gloss=0.05), WAX) if fine() else (WAX,), 12, 4.4, 0.5, 1.1), ball((-1.6, 0, 3.0), (5.2, 4.2, 3.8), SOOT.but(bias=1.6), 12, 7))
        q.add(lathe([(-0.6, 3.4), (1.6, 3.4), (1.6, 2.4)], BRASS.but(bias=2.6), 10, True, True).aim((-3.4, 0, 5.6), (-0.55, 0, 1), (1, 0, 0)))  # what the rounds stand in
        if fine(): q.add(pair(tube([(4.6, 2.6, 5.0), (3.4, 5.4, 2.6), (1.4, 6.3, -1.6)], 0.8, on(LEATHER, 2.0), 5, flat=0.6)))
        return q
    def needle():
        q = Part(); q.add(lathe([(0, 0.95), (2.0, 0.95), (2.4, 0.75), (13.0, 0.05)], BONEW, 6, True, False, least=4).paint(lambda c, m: BRASS if c[0] < 2.2 else m)); return q
    def head():
        q = Part(); q.add(ball((4.8, 0, 0), (5.4, 4.9, 4.8), IVORY, 14, 9).warp(lambda x, y, z: (x, y * (1 - 0.04 * (x - 4.8)), z))); r = (3.0, 1.9, 3.4); q.add(eye((5.8, 3.7, 0.9), r, tilt=0.25, yaw=0.3).mirror(), lid((5.8, 3.7, 0.9), r, IVORY.but(bias=1.0), 0.15, 0.55).mirror())
        # the scope over its right eye
        q.add(lathe([(-3.4, 1.6), (-3.2, 2.1), (-0.8, 2.1), (-0.4, 1.7), (2.6, 1.9), (3.2, 2.9), (5.4, 3.0), (5.6, 2.4)], BRASS.but(bias=1.6), 12, True, False).aim((6.8, 4.0, 2.4), (1, -0.02, 0)), ball((11.8, 3.9, 2.4), (0.9, 2.4, 2.4), on(lit(1.0, 0.36, 0.20), 2.2), 10, 6)); q.add(hoop((5.0, 0, 1.4), (0.1, 0.0, 1), 5.7, 0.6, on(LEATHDK, 1.4), 16, 5, ry=5.2, flat=1.5), ball((12.4, 3.2, 3.4), (0.3, 0.6, 0.6), on(WHITE, 3.0), 5, 3)) if fine() else None
        q.add(lathe([(-2, 2.6), (1.0, 2.3), (2.0, 2.8), (3.2, 2.8), (3.5, 1.8)], BRASS, 11, False, True).aim((8.4, 0, -2.0), (1, 0, 0)), pair(feeler([(7.0, 1.7, 4.0), (9.6, 4.8, 8.8), (14.0, 8.0, 10.0), (17.0, 10.0, 8.6)], 0.58, SOOT, BRASS))); return q
    def lance():
        L = 53.0; q = Part(); q.add(lathe([(0, 1.9), (2.6, 1.9), (3.4, 1.4), (20, 1.15), (40, 0.75), (L, 0.05)] if fine() else [(0, 1.8), (20, 1.2), (L, 0.05)], BONEW, 8, True, False)); q.add(*[lathe([(x, 1.0), (x + 0.3, 2.0), (x + w - 0.3, 2.0), (x + w, 1.0)], BRASS.but(bias=0.8), 9, True, True) for x, w in (((4.0, 2.6), (12.0, 1.5), (20.0, 1.2)) if fine() else ((5, 3),))])
        if best(): q.add(*[hoop((x, 0, 0), (1, 0, 0), 1.22 - 0.012 * (x - 20), 0.26, on(WAXDK, 0.5), 8, 4) for x in (24, 26, 28, 30)])
        return q
    def legs(): return three([((3.2, 3.6, -3.8), (7.4, 8.4, -5.0), (8.0, 8.4, -13.2), (10.8, 7.8, -18.0)), ((0.0, 4.2, -4.4), (0.4, 10.4, -6.0), (-3.0, 10.4, -16.0), (-2.0, 10.0, -21.6)), ((-3.2, 3.8, -4.0), (-7.4, 9.6, -6.2), (-14.6, 9.4, -16.4), (-15.0, 9.0, -22.6))], 1.05, SOOT, WAXDK, claws=SOOT)
    return dict(body=body(), head=head(), lance=lance(), needle=needle(), legs=legs(), wing=wing(32, 10, WAXDK), hind=wing(21, 7.6, WAXDK)), dict(body=curl(-4, -40), legs=hang(-3, -22))


def bumble():
    """A great bruiser of a bumblebee, all fur: one feeler broken, a scar over its eye, its fists bound in strips of wax."""
    GOLDF = Mat(0.93, 0.58, 0.10, 0.05); COAL = Mat(0.13, 0.095, 0.09, 0.08); TAIL = Mat(0.95, 0.90, 0.78, 0.05); b = Belly([(-6, 0, 0.8), (-12, 0, 2.4), (-20, 0, 2.0), (-28, 0, -2.0), (-34, 0, -7.6)], (7.5, 14.0, 15.2, 12.0, 3.2), (7.0, 13.0, 14.0, 11.0, 3.0))
    def body():
        q = Part(); rows = ((0.10, GOLDF), (0.21, GOLDF), (0.33, COAL), (0.46, COAL), (0.58, GOLDF), (0.70, GOLDF), (0.81, TAIL), (0.91, TAIL)) if fine() else ((0.10, GOLDF), (0.36, COAL), (0.60, GOLDF), (0.82, TAIL))
        n = sides(20, 8); U = np.linspace(0.0, 1.0, R(13, 6)); q.add(surf([b.ring(u, n, -0.3) for u in U], COAL, closed=True, mid=np.array([b.mid(u) for u in U])).paint(lambda c, m: min(((abs(-6 - 28 * u - c[0]), i, w) for i, (u, w) in enumerate(rows)))[2]))
        for i, (u, m) in enumerate(rows): q.add(b.tuft(u, 5.6 - 1.0 * u, m, 27 if best() else 30, 3 + i, 0.2, m2=m.mix(DARK, 0.05), lift=0.12, wild=0.6))
        q.add(sting(b, 5.0, 1.7), ball((0, 0, 0), (11.0, 11.4, 10.6), COAL, 16, 10).paint(lambda c, m: GOLDF.mix(DARK, 0.22) if c[0] > -3.5 else m)); mats = (GOLDF, GOLDF, GOLDF, GOLDF, GOLDF, GOLDF, COAL, COAL) if best() else (GOLDF, GOLDF, GOLDF, COAL) if fine() else (GOLDF, GOLDF, COAL); q.add(mane((10.8, 11.2, 10.4), mats, 28 if best() else 30, 5.8, 0.5, 2.5, seed=4, lie=0.93, lift=0.10, dim=0.05, wild=0.65))
        q.add(ball((-2.6, 0, 7.4), (4.6, 4.2, 3.4), BLACK.but(bias=2.4), 12, 7)); return q
    def head():
        q = Part(); q.add(ball((6.4, 0, 0), (7.4, 9.2, 8.0), COAL, 18, 10), mane((6.8, 8.8, 7.6), (GOLDF,), 22, 4.4, 1.55, 1.55, c=(6.0, 0, 0), seed=9, lie=0.7, dim=0.07), ball((11.6, 0, -3.0), (3.6, 5.4, 4.4), GOLDF.mix(TAIL, 0.4).but(bias=0.8), 12, 7)); r = (3.4, 2.8, 3.8)
        q.add(pair(eye((9.6, 5.6, 1.4), r, Mat(0.42, 0.05, 0.04, 1.0), tilt=0.2, yaw=0.4, n=14), lid((9.6, 5.7, 1.5), np.array(r) * 1.06, COAL.but(bias=1.0, gloss=0.4), 0.02, 0.62), claw([(12.6, 3.6, -5.8), (16.6, 4.8, -6.8), (17.8, 3.4, -2.6)], 2.0, BONEW, n=7, steps=6)))
        for i, y in enumerate((-3.0, 0.0, 3.0) if fine() else (0.0,)): q.add(claw([(8.6, y, 6.4), (11.0, y * 1.3, 10.6), (9.0, y * 1.7, 13.6 - abs(y) * 0.5)], 2.1, GOLDF.but(bias=1.2), n=5, steps=4))
        q.add(feeler([(11.0, 3.0, 6.0), (15.0, 7.0, 10.0), (19.0, 9.6, 8.0)], 1.05, BLACK), feeler([(11.0, -3.0, 6.0), (13.6, -5.6, 9.4), (14.6, -6.8, 11.6)], 1.05, BLACK, BONEW))
        if fine(): q.add(tube([(13.0, 4.0, 5.8), (13.7, 5.6, 1.6), (12.8, 7.2, -2.6)], [0.2, 0.55, 0.2], on(Mat(0.95, 0.50, 0.42, 0.2), 2.6), 4, up=(1, 0.4, 0)), *[tube([(13.5 - k * 0.3, 4.2 + 1.1 * k, 3.4 - 2.0 * k), (13.3 - k * 0.3, 5.8 + 1.1 * k, 4.0 - 2.0 * k)], 0.25, on(Mat(0.95, 0.50, 0.42, 0.2), 2.8), 4) for k in (0, 1, 2)]) if best() else None
        return q
    def arm():
        X, r = ((-1, 2.6), (3, 4.0), (7, 3.9), (10, 3.2), (12, 3.0), (14, 3.2), (17.5, 4.0), (21, 3.5), (24, 2.6)) if fine() else ((0, 3.6), (9, 3.4), (12, 3.1), (15, 3.5), (24, 2.8)), 0
        q = Part().add(tube([(x, 0, 0) for x, _ in X], [w for _, w in X], COAL, 10, least=5)); K = 14 if best() else 16; A = np.arange(2 * R(K)) * pi / R(K)
        for x, m in ((1.6, GOLDF), (5.0, COAL), (13.6, COAL), (17.0, GOLDF)) if fine() else (): q.add(tufts([(x, 3.7 * math.cos(a), 3.7 * math.sin(a)) for a in A], [(0, math.cos(a), math.sin(a)) for a in A], (1, 0, 0), 4.2, m, int(x), m2=m.mix(DARK, 0.08), lift=0.2))
        return q
    def fist():
        q = Part(); q.add(ball((1.6, 0, 0), (5.0, 5.0, 4.8), WAX, 12, 8)); q.add(*[hoop((1.6 + x, 0, 0), (1, 0.12 * (-1) ** i, 0.2 * (-1) ** i), 4.95 * math.sqrt(max(0.05, 1 - (x / 5.2) ** 2)), 0.75, on(WAXDK if i % 2 else WAX, 0.6), 14, 4, flat=1.4) for i, x in enumerate((-3.2, -1.6, 0.0, 1.6))]) if fine() else None
        q.add(*[ball((5.6, y, 1.2), (1.7, 1.45, 1.6), BLACK.but(bias=0.6), 8, 5) for y in ((-3.2, -1.1, 1.1, 3.2) if fine() else (-2, 2))]); q.add(tube([(0.4, 2.0, -4.4), (-1.6, 2.6, -7.0), (-2.0, 1.6, -9.6)], [0.9, 0.8, 0.3], WAX, 5, up=(1, 0, 0), flat=0.4)) if best() else None
        return q
    def legs(): return three([((-1.0, 7.4, -6.8), (0.0, 14.8, -9.6), (-2.6, 14.6, -17.4), (-1.0, 14.0, -21.8)), ((-5.0, 6.8, -6.2), (-9.4, 13.6, -9.6), (-13.6, 13.2, -17.6), (-13.2, 12.8, -22.4))], 2.4, COAL, BLACK, claws=BONEW, bristle=GOLDF)
    return dict(body=body(), head=head(), arm=arm(), fist=fist(), legs=legs(), wing=wing(25, 14, FURDK, rag=1, thick=0.95), hind=wing(16, 10.5, FURDK, thick=0.95)), dict(body=curl(-6, -36), legs=hang(-6, -22), arm=lambda x, y, z: ss(9.0, 14.6, x))


def hornet():
    """A red knight on the wing: a waist like a thread, a wedge of a yellow mask, a white jousting lance under its arms (`lance`, from the grip)."""
    COAL = Mat(0.12, 0.075, 0.08, 0.75); MASK = Mat(0.98, 0.74, 0.18, 0.5); b = Belly([(-6.4, 0, 1.2), (-10, 0, 1.9), (-13, 0, 2.2), (-19, 0, 2.0), (-27, 0, -1.0), (-36, 0, -8.0)], (1.1, 1.2, 5.6, 9.0, 7.0, 0.9), (1.1, 1.2, 5.4, 8.6, 6.6, 0.8))
    def body():
        q = Part(); q.add(stripes(b, 5, (RED, COAL), under=REDDK, lip=1.0, trim=GOLD, u0=0.24), lathe([(0, 1.5), (4, 1.2), (8, 1.5)], COAL, 7).aim((-4.6, 0, 0.9), (-1, 0, 0.12)), sting(b, 10.5, 1.7, bend=0.25))
        q.add(ball((0, 0, 0), (7.8, 6.9, 6.8), COAL, 14, 9), dome((-0.4, 0, 0.3), (8.7, 7.7, 7.8), RED.but(bias=1.2), (-pi, pi - 0.001), (0.42, 1.5), 20, 5, 0.8)); q.add(hoop((-0.4, 0, 3.6), (0, 0, 1), 8.0, 0.6, on(GOLD, 2.0), 20, 5, ry=7.1)) if fine() else None
        for i, (x, z, l) in enumerate(((3.6, 6.6, 3.6), (-0.6, 7.8, 5.0), (-4.6, 6.8, 5.4))): q.add(claw([(x, 0, z - 0.6), (x - 1.0, 0, z + l * 0.6), (x - 0.5 * l - 1.8, 0, z + l)], 1.4, GOLD.but(bias=2.0), n=6, steps=5))
        q.add(pair(claw([(1.6, 6.4, 3.8), (0.8, 9.8, 6.0), (-2.4, 12.4, 6.6)], 1.7, RED.but(bias=1.4), n=6, steps=5))); q.add(hoop((5.0, 0, 0.0), (1, 0, 0.05), 5.8, 1.1, GOLD.but(bias=0.6), 18, 5)); return q
    def head():
        q = Part(); q.add(ball((6.0, 0, 0), (7.0, 6.0, 5.4), RED, 16, 9).warp(lambda x, y, z: (x, y * (1.0 - 0.055 * (x - 6)), z - 0.03 * max(0, x - 6) ** 2)))
        q.add(plate([(0, -4.6), (1.7, -2.6), (3.9, 1.4), (2.2, 2.6), (0, 1.4), (-2.2, 2.6), (-3.9, 1.4), (-1.7, -2.6)], 2.0, MASK.but(bias=1.4), 0.5).turn('y', 0.28).move(12.2, 0, 0.2))
        q.add(pair(ball((8.4, 4.4, 1.5), (3.6, 2.0, 2.4), on(lit(1.0, 0.80, 0.20), 1.0), 12, 7).turn('z', 0.0), lid((8.4, 4.4, 1.5), (3.6, 2.0, 2.4), COAL.but(bias=1.6), 0.0, 0.62), claw([(6.0, 4.4, 3.6), (3.0, 6.6, 7.0), (-2.0, 7.4, 8.8)], 1.3, GOLD.but(bias=0.6), n=6, steps=5)))
        if fine(): q.add(pair(ball((10.8, 5.0, 1.0), (0.6, 0.7, 0.8), on(COAL, 2.2), 6, 4)))
        q.add(pair(claw([(11.0, 2.6, -3.6), (15.2, 4.4, -4.8), (17.0, 0.9, -5.6)], 1.7, COAL, n=7, steps=6), feeler([(9.4, 1.9, 4.2), (12.6, 5.2, 9.4), (17.8, 9.4, 9.6), (21.4, 11.6, 7.2)], 0.72, COAL, RED))); return q
    def lance():  # x = 0 at the grip; the tip at 38
        L = 38.0; n = R(16, 4); X = np.linspace(4.6, L, n); q = Part(); rr = lambda x: 2.7 * (1 - (x - 4.6) / (L - 4.6)) ** 0.85 + 0.06
        if fine(): q.add(skin([np.array([(x, rr(x) * (1 + 0.16 * math.cos(3 * (a - x * 0.32))) * math.cos(a), rr(x) * (1 + 0.16 * math.cos(3 * (a - x * 0.32))) * math.sin(a)) for a in np.arange(sides(12, 9)) * tau / sides(12, 9)]) for x in X], BONEW, True, True))
        else: q.add(lathe([(4.6, 2.6), (20, 1.5), (L, 0.05)], BONEW, 6, True, False))
        q.add(lathe([(2.2, 1.6), (3.0, 5.4), (3.7, 5.6), (6.6, 2.7)], GOLD, 14, True, False), lathe([(-9, 1.3), (-8.4, 1.9), (-6.6, 1.9), (-6.0, 1.2), (2.6, 1.2)], REDDK, 8, True, False).paint(lambda c, m: GOLD if c[0] < -6.2 else m))
        if fine(): G = np.array([[(9.0 - 11 * v, 3.0 * 0 + 0.5 * math.sin(5 * v), -2.4 - (1 - 0.35 * v) * 5.4 * c + 0.8 * v) for c in (0, 0.5, 1)] for v in np.linspace(0, 1, R(7, 4))]); q.add(surf(G, RED.but(bias=0.4), 0.3, REDDK, False, (4, -9, -5), walls='tbs'), tube(G[:, 0], 0.4, on(GOLD, 0.8), 4))  # its pennon
        return q
    def arm():
        q = Part(); q.add(tube([(-0.4, 0, 0), (3, 0, 0), (8, 0, 0), (11, 0, 0), (12.5, 0, 0), (16, 0, 0), (21, 0, 0), (24, 0, 0)] if fine() else [(0, 0, 0), (12, 0, 0), (24, 0, 0)], [1.3, 2.0, 1.9, 1.2, 1.4, 1.9, 1.4, 1.2] if fine() else [1.7, 1.5, 1.2], RED, 8, least=4).paint(lambda c, m: COAL if c[0] > 12 else m), ball((24, 0, 0), (1.9, 1.8, 1.8), COAL, 8, 5)); q.add(claw([(11.5, 0, 0.8), (12.2, 0, 3.4), (10.4, 0, 6.0)], 1.0, GOLD, n=5, steps=4)) if fine() else None
        return q
    def legs(): return three([((0.0, 4.8, -4.8), (0.6, 11.4, -6.8), (-2.6, 11.4, -16.4), (-1.4, 10.8, -21.4)), ((-3.6, 4.4, -4.4), (-7.6, 10.8, -7.0), (-14.0, 10.4, -16.8), (-14.2, 10.0, -22.6))], 1.45, RED, COAL, claws=GOLD, bristle=GOLD)
    return dict(body=body(), head=head(), lance=lance(), arm=arm(), legs=legs(), wing=wing(31, 11.5, REDDK, pane=(1.0, 0.86, 0.70), root=(1.0, 0.36, 0.16)), hind=wing(21, 8.6, REDDK, pane=(1.0, 0.86, 0.70), root=(1.0, 0.36, 0.16))), dict(body=curl(-7, -38), legs=hang(-4, -22), arm=lambda x, y, z: ss(9.0, 14.6, x))


# --- The Queen's own ---------------------------------------------------------------------------------------------------------

JELLY = Mat(0.66, 0.86, 0.40, 0.6); JELLYDK = Mat(0.34, 0.50, 0.17, 0.5); JELLYLIT = lit(0.80, 1.0, 0.46); IRON = Mat(0.17, 0.175, 0.21, 0.85); STEEL = Mat(0.50, 0.52, 0.58, 0.9)


def coronet(r, h, n=5, gem=JELLYLIT, m=GOLD, flare=1.16, thick=0.5):
    """A small crown standing on z = 0, `n` points."""
    k = n * (4 if best() else 2); a = np.arange(k) * tau / k; top = np.array([h if j % (k // n) == 0 else h * (0.42 if j % (k // n) == k // n // 2 else 0.55) for j in range(k)])
    ring = lambda q, z: np.stack([r * q * np.cos(a), r * q * np.sin(a), z], 1); q = Part().add(surf([ring(flare, top), ring(1 + (flare - 1) * 0.3, top * 0 + h * 0.3), ring(1.0, top * 0)], m, thick, GOLDEN.mix(DARK, 0.3), True, (0, 0, h * 0.5), walls='tb'))
    if fine():
        q.add(tube(ring(1.03, top * 0 + 0.3), thick * 0.95, on(m, 0.8), 5, closed=True))
        for j in range(n): t = tau * j / n; q.add(ball((r * flare * math.cos(t), r * flare * math.sin(t), h + thick * 0.7), thick * 1.5, on(gem, 0.8), 7, 4))
    return q


def drone(JELLY=JELLY, JELLYDK=JELLYDK, JELLYLIT=JELLYLIT, tint=dict(pane=(0.93, 1.0, 0.78), root=(0.80, 0.96, 0.40)), e=Mat(0.13, 0.20, 0.07, 1.0)):
    """Her guard at court: no sting, eyes that meet over its brow, a coronet and a stiff gilt collar, a lamp of royal jelly in its tail."""
    b = Belly([(-5, 0, 0.6), (-10, 0, 2.2), (-17, 0, 2.4), (-24, 0, 0.6), (-29.5, 0, -2.6)], (4.4, 9.6, 11.8, 10.8, 6.6), (4.2, 8.8, 10.8, 9.8, 6.0))
    def body():
        q = Part(); q.add(stripes(b, 4, (DARK, JELLY), under=JELLYDK, trim=GOLD, lip=0.9))
        p, d = b.mid(1.0), b.way(1.0); q.add(ball(p + d * 1.6, (4.6, 5.8, 5.4), JELLYLIT, 13, 8))  # the lamp and its cage
        if not far(): q.add(tube(b.ring(0.985, sides(20, 8), 0.5), 0.8, on(GOLD, 0.8), 5, closed=True, up=d))
        if fine(): q.add(*[tube([p + (0, 5.6 * math.cos(a), 5.2 * math.sin(a)), p + d * 5.0 + (0, 4.6 * math.cos(a), 4.3 * math.sin(a)), p + d * 7.4], 0.45, on(GOLD, 1.2), 4) for a in np.arange(4) * tau / 4 + pi / 4], ball(p + d * 7.4, 1.1, on(GOLD, 1.4), 7, 5))
        q.add(ball((0, 0, 0), (7.8, 8.0, 7.6), DARK, 14, 9), mane((7.6, 7.8, 7.4), (WAX, FUR, WAX) if fine() else (WAX,), 14, 4.4, 0.5, 1.2))
        q.add(dome((-0.8, 0, 0.2), (8.6, 8.8, 8.7), JELLY.mix(DARK, 0.12).but(bias=1.4, gloss=0.9), (-pi, pi - 0.001), (0.55, 1.48), 20, 5, 0.7), badge((-1.8, 0, 8.7), (0, 0, 1), 3.2, GOLD, JELLYLIT, bias=3.0))
        # the collar: a fan of gilt leaves standing behind its head
        for i, a in enumerate(np.linspace(-1.15, 1.15, 7 if best() else 5 if fine() else 3)):
            d = np.array([-0.30, math.sin(a), math.cos(a)]); o = np.array([1.6, 0, 1.0]) + d * 6.4; l = 7.4 - 1.5 * abs(a); w = np.array([0, math.cos(a), -math.sin(a)]) * (2.3 if fine() else 3.6)
            leaf = np.array([[o - w * 0.7, o, o + w * 0.7], [o + d * l * 0.55 - w, o + d * l * 0.55 + (0.7, 0, 0), o + d * l * 0.55 + w], [o + d * l - w * 0.12, o + d * l, o + d * l + w * 0.12]])
            q.add(surf(leaf, JELLY.but(bias=1.0) if i % 2 else GOLD.but(bias=1.0), 0.5, GOLDEN.but(bias=1.0), False, (-30, 0, 0), walls='s'))
        return q
    def head():
        q = Part(); q.add(ball((5.2, 0, -0.8), (5.4, 5.8, 5.8), DARK, 14, 9), ball((9.4, 0, -3.0), (2.5, 3.0, 2.6), WAX.but(bias=0.8), 10, 6))
        q.add(pair(eye((6.0, 3.5, 1.5), (4.6, 4.1, 5.5), e, tilt=-0.42, yaw=0.30, n=16)))
        if fine(): q.add(pair(ball((8.9, 4.9, 4.0), (0.8, 1.5, 1.1), on(JELLYLIT, 1.8), 7, 4)))
        q.add(coronet(3.3, 4.2, 5).turn('y', -0.22).move(3.4, 0, 6.4), lathe([(-1.6, 1.7), (1.4, 1.5), (2.4, 2.2), (3.4, 2.4), (3.7, 1.5)], GOLD.but(bias=0.8), 11, False, True).aim((10.6, 0, -3.6), (1, 0, -0.06)))  # its spitter
        q.add(pair(feeler([(9.2, 1.7, 4.4), (12.4, 3.8, 7.0), (15.4, 5.6, 5.8)], 0.7, DARK, JELLYLIT))); return q
    def legs(): return three([((3.6, 4.8, -4.6), (7.8, 9.6, -6.4), (7.6, 9.2, -12.6), (9.8, 8.6, -16.2)), ((0.0, 5.4, -5.2), (0.6, 11.8, -7.4), (-1.6, 11.6, -14.8), (-0.4, 11.0, -18.6)), ((-3.6, 5.0, -4.8), (-7.0, 11.0, -7.4), (-11.0, 10.6, -14.8), (-10.6, 10.2, -19.2))], 1.5, DARK, GOLDEN, claws=DARK, bristle=JELLYDK)
    return dict(body=body(), head=head(), legs=legs(), wing=wing(31, 13.5, JELLYDK, **tint), hind=wing(20, 10, JELLYDK, **tint)), dict(body=curl(-5, -32), legs=hang(-4, -20))


def golddrone(): return drone(AMBER, FURDK, HONEYLIT, dict(pane=(1.0, 0.95, 0.80), root=(1.0, 0.74, 0.26)), EYE)  # (one that flies for you)


def bomber():
    """A flying bomb with a pilot: flight cap and goggles, sheepskin collar, a scarf, and for a belly an iron bomb in hazard stripes, fins, fuse and all."""
    RIND = Mat(0.92, 0.42, 0.08, 0.35); CAP = Mat(0.62, 0.15, 0.07, 0.35); SCARF = Mat(0.66, 0.57, 0.42, 0.05); HAZ = Mat(1.0, 0.70, 0.08, 0.7); LENS = lit(1.0, 0.72, 0.22)
    def body():
        q = Part(); q.add(ball((0, 0, 0), (7.8, 7.6, 7.4), RIND, 14, 9), mane((7.5, 7.3, 7.1), (IVORY, IVORY, FUR) if fine() else (IVORY,), 14, 4.8, 0.5, 1.15), ball((-1.6, 0, 3.6), (5.4, 5.0, 4.4), LEATHER.but(bias=1.6), 12, 7))
        q.add(lathe([(-9.6, 4.4), (-8.6, 5.2), (-6.0, 5.4), (-5.0, 4.4)], STEEL, 14, False, False))  # the ring its bomb hangs by
        if fine(): q.add(pair(tube([(4.0, 2.8, 6.4), (2.6, 6.2, 4.2), (-0.8, 7.9, -0.6), (-4.4, 6.0, -3.6)], 0.95, on(LEATHDK, 2.4), 5, flat=0.6), box((0.4, 7.8, 1.0), (1.0, 0.6, 1.2), on(BRASS, 3.0), 0.3)))
        if best(): q.add(pair(*[plate([(-1.8, 0), (0, -0.7), (1.8, 0), (0, 0.7)], 0.3, on(GOLD, 3.4)).turn('x', 0.7).move(1.0 - 1.9 * k, 4.4, 6.6 - 0.1 * k) for k in (0, 1)]))  # its flying badge
        return q
    def head():
        q = Part(); q.add(ball((5.2, 0, -0.6), (5.6, 6.4, 6.0), RIND, 14, 9), ball((9.4, 0, -3.0), (2.6, 3.5, 2.8), IVORY.but(bias=0.8), 10, 6))
        q.add(dome((4.6, 0, -0.2), (6.7, 7.2, 7.0), CAP.but(bias=1.0), (-pi, pi - 0.001), (0.30, 1.50), 18, 5, 0.7), pair(ball((3.8, 6.4, -1.8), (2.4, 1.3, 3.2), CAP.but(bias=0.8), 9, 6)))  # the cap and its ear flaps
        if fine(): q.add(sweep([(10.8, 0, 3.6), (8.6, 0, 5.9), (4.6, 0, 7.0), (0.4, 0, 5.6), (-1.8, 0, 2.4)], [1.1] * 5, [0.4] * 5, on(IVORY, 1.8), 6, up=(0, 0, 1), steps=R(9, 5)), hoop((4.6, 0, 1.0), (-0.16, 0, 1), 7.0, 0.75, on(LEATHDK, 1.6), 18, 5, ry=7.3, flat=1.6))
        # goggles: brass rims, lenses alight
        q.add(pair(lathe([(-1.4, 2.9), (0.8, 3.3), (1.6, 3.3), (1.8, 2.5)], BRASS.but(bias=1.6), 12, False, False).aim((8.2, 3.2, 1.4), (1, 0.46, 0.10)), ball((9.2, 3.6, 1.5), (1.0, 2.5, 2.6), on(LENS, 1.8), 10, 6).turn('z', 0)))
        if fine(): q.add(pair(ball((10.2, 4.2, 2.7), (0.4, 0.8, 0.7), on(WHITE, 2.8), 6, 4)), box((9.7, 0, 1.6), (0.6, 0.9, 0.6), on(BRASS, 2.0), 0.2))
        q.add(pair(claw([(9.4, 2.3, -4.6), (12.4, 2.9, -5.6), (13.8, 0.4, -6.0)], 1.25, DARK, n=6, steps=5), feeler([(7.6, 2.4, 6.0), (6.4, 5.2, 10.0), (2.6, 7.4, 11.6)], 0.75, DARK, RIND))); return q
    def bomb():  # from where it hangs, back along -x
        prof = [(0.4, 4.6), (-1.6, 7.4), (-5.2, 10.2), (-10.0, 11.4), (-14.8, 10.6), (-19.4, 8.0), (-23.6, 4.8), (-26.6, 3.4)]; prof = prof if best() else prof[::2] + prof[-1:] if fine() else [prof[0], prof[2], prof[4], prof[7]]
        n = sides(24, 8); pairs = n // 4 if best() else n / 2; twist = 0.0 if far() else 0.085; q = lathe(prof[::-1], IRON, 24, True, True, least=8)
        first = math.atan2(q.v[0][2], q.v[0][1]); q.warp(lambda x, y, z: (x, y * math.cos(twist * x) - z * math.sin(twist * x), z * math.cos(twist * x) + y * math.sin(twist * x)))  # (its rows of faces wound round it: slanting stripes)
        q.paint(lambda c, m: HAZ if -17.8 < c[0] < -3.4 and (far() or ((math.atan2(c[2], c[1]) - twist * c[0] - first) / tau * pairs) % 1 < 0.5) else m)
        if fine(): q.add(*[hoop((x, 0, 0), (1, 0, 0), rr, 0.65, on(STEEL, 0.9), 22, 5) for x, rr in ((-3.2, 8.95), (-18.0, 9.0))])
        if best(): q.add(*[stud((x, rr * math.cos(a), rr * math.sin(a)), (0, math.cos(a), math.sin(a)), 0.55, STEEL, 1.8) for x, rr in ((-1.9, 7.9), (-20.2, 7.8)) for a in np.arange(8) * tau / 8])
        for i in range(4):  # its fins, edged in orange
            a = pi / 4 + i * pi / 2; d = np.array([0, math.cos(a), math.sin(a)]); at = lambda x, h: np.array([x, 0, 0]) + d * h
            G = np.array([[at(-19.0, 6.6), at(-20.2, 5.6), at(-26.6, 3.0)], [at(-24.6, 9.8), at(-26.0, 9.8), at(-29.6, 9.8)], [at(-27.0, 12.6), at(-28.4, 12.6), at(-31.4, 12.6)]]); q.add(surf(G, STEEL, 0.7, STEEL.mix(IRON, 0.4), False, (-25, -9 * d[2], 9 * d[1]), walls='tbs').paint(lambda c, m: RIND if math.hypot(c[1], c[2]) > 10.6 else m))
        q.add(lathe([(-29.6, 1.3), (-29.0, 2.2), (-26.0, 2.5)], BRASS, 9, True, False))
        if fine(): q.add(tube([(-29.4, 0, 0), (-31.0, 0, 1.6), (-32.4, 0, 1.0), (-33.6, 0, 2.6)], 0.6, LEATHER, 5))
        return q
    def scarf():  # from the neck, back along -x: two tails
        q = Part(); n = R(9, 4); U = np.linspace(0, 1, n)
        for s, l in ((1, 21.0), (-1, 17.0)) if not far() else ((1, 21.0),): G = np.array([[(-l * u, s * (1.0 + 2.6 * u) + w * (1.5 + 1.1 * u), 0.5 * s * math.sin(5 * u + s) + 0.3 * w) for w in (-1, 0, 1)] for u in U]); q.add(surf(G, SCARF, 0.4, SCARF.mix(FUR, 0.5), False, (-l / 2, 0, -9), walls='tbs').paint(lambda c, m, l=l: CAP if fine() and (0.74 < -c[0] / l < 0.82 or 0.88 < -c[0] / l < 0.96) else m))
        return q.add(ball((0, 0, 0), (2.0, 2.2, 1.6), SCARF, 8, 5))
    def legs(): return three([((3.4, 4.6, -4.6), (6.6, 9.0, -7.0), (3.0, 9.0, -12.4), (1.6, 8.4, -15.8)), ((0.0, 5.2, -5.2), (-0.6, 11.0, -8.0), (-5.0, 11.0, -13.8), (-6.0, 10.4, -17.6))], 1.5, RIND, LEATHDK, claws=DARK, bristle=None)
    tint = dict(pane=(1.0, 0.92, 0.74), root=(1.0, 0.56, 0.18)); return dict(body=body(), head=head(), bomb=bomb(), scarf=scarf(), legs=legs(), wing=wing(27, 12, RUST, **tint), hind=wing(18, 9, RUST, **tint)), dict(legs=hang(-4, -18), scarf=lambda x, y, z: ss(0.0, 1.3, -x / 21.0))


def egg():
    """One of hers in a cup of comb: a clear waxen shell in gold bands with a coronet, the grub curled up alight in it."""
    SHELL = Mat(0.97, 0.93, 0.76, 1.0, alpha=0.46); GRUB = Mat(0.34, 0.60, 0.07, 0.35); GRUB2 = Mat(0.48, 0.74, 0.14, 0.4); wide = curve((0, 0.08, 0.3, 0.55, 0.8, 0.93, 1), (8.0, 13.0, 18.2, 18.2, 12.6, 6.6, 2.4)); Z = lambda u: 4.0 + 43.5 * u
    ring = lambda u, n, off=0.0: np.array([((wide(u) + off) * math.cos(a), (wide(u) + off) * math.sin(a), Z(u)) for a in np.arange(n) * tau / n])
    def cup():
        q = Part(); n = 6; hx = lambda k, z, t=0.0: np.array([(k * math.cos(a + t), k * math.sin(a + t), z) for a in np.arange(n) * tau / n]); q.add(skin([hx(19.0, 0.0), hx(21.5, 2.0), hx(19.5, 6.0), hx(14.0, 7.0)], WAXDK, True, True))
        for i in range(n):  # a cell a side, brim full
            a = (i + 0.5) * tau / n; c = np.array([18.0 * math.cos(a), 18.0 * math.sin(a), 6.6]); d = unit((math.cos(a), math.sin(a), 0.62)); u = np.array([-math.sin(a), math.cos(a), 0]); w = np.cross(d, u); cell = lambda k, o: np.array([c + d * o + (u * math.sin(t) + w * math.cos(t)) * k for t in np.arange(6) * tau / 6 + pi / 6])
            q.add(orient_out(skin([cell(6.6, -4.0), cell(7.6, 1.6), cell(6.2, 2.2), cell(5.4, 0.4)] if not far() else [cell(6.6, -4.0), cell(7.4, 1.8), cell(5.4, 0.8)], WAX.mix(FUR, 0.2), False, False), c - d * 8), orient_out(skin([cell(5.5, 0.6), cell(3.4, 1.5)] if fine() else [cell(5.5, 0.9)], HONEY.but(gloss=1.0, ink=False, bias=0.4), False, True), c - d * 8))
        return q
    def grub():  # curled up round (0, 0, 25), its back out, its head up at +x: the flat of the curl turned up to +y, where you see it from
        q = Part(); N = 9 if best() else 8 if fine() else 5; A = np.linspace(5.25, 1.15, N); c = lambda a: np.array([9.6 * math.cos(a), 0, 9.6 * math.sin(a)]); rad = lambda k: 2.6 + 3.9 * math.sin(pi * (0.12 + 0.70 * k))
        for i, a in enumerate(A): k = i / (N - 1); t = np.array([math.sin(a), 0, -math.cos(a)]); q.add(ball((0, 0, 0), (rad(k) * (0.80 if fine() else 1.15), rad(k) * 0.98, rad(k)), GRUB if i % 2 else GRUB2, 13, 8).aim(c(a), t, (0, 1, 0)))
        h = c(0.62); q.add(ball(h, (4.8, 4.8, 4.6), HONEYLIT.but(glow=False, gloss=0.8), 12, 8))
        if not far(): q.add(pair(ball(h + (1.9, 3.0, 2.2), (1.3, 1.3, 1.6), on(DARK, 2.0), 8, 5), claw([h + (1.6, 1.4, -3.4), h + (2.6, 2.2, -5.2), h + (1.4, 0.4, -6.4)], 0.9, on(DARK, 1.6), n=5, steps=4)))
        if fine(): q.add(pair(ball(h + (2.2, 3.9, 3.1), 0.5, on(WHITE, 3.0), 5, 3)))
        return q.turn('x', 0.62).move(0, 0, 25.0)
    def shell():
        n = sides(24, 8); U = np.linspace(0, 1, R(13, 5)); q = surf([ring(u, n) for u in U[::-1]], SHELL, closed=True, mid=np.array([(0, 0, Z(u)) for u in U[::-1]]))
        q.paint(lambda c, m: m.but(alpha=round(0.46 + 0.4 * (1 - ss(6.0, 18.0, c[2])) + 0.3 * ss(36.0, 46.0, c[2]), 2)))
        q.add(ball((0, 0, 4.8), (8.2, 8.2, 1.6), SHELL.but(alpha=0.86, ink=False), 16, 5).drop(lambda c: c[2] > 4.8))  # its foot, seen as it tumbles in
        q.add(*[tube(ring(u, sides(24, 8), 0.3), 0.75 if fine() else 0.95, on(GOLD, 0.8), 5, closed=True, least=3) for u in ((0.20, 0.72) if fine() else (0.72,))])
        if fine():  # gold ribs between the bands, a cell of light on each side
            for i in range(6): a = i * tau / 6; q.add(tube([((wide(u) + 0.35) * math.cos(a + 0.26 * math.sin(pi * (u - 0.2) / 0.52)), (wide(u) + 0.35) * math.sin(a + 0.26 * math.sin(pi * (u - 0.2) / 0.52)), Z(u)) for u in np.linspace(0.2, 0.72, R(9, 5))], 0.42, on(GOLD, 0.7), 4, up=(math.cos(a), math.sin(a), 0)))
            for i in range(4): a = i * tau / 4 + 0.6; q.add(ball((wide(0.80) * math.cos(a) * 0.96, wide(0.80) * math.sin(a) * 0.96, Z(0.80)), (1.5, 1.5, 1.9), on(WHITE.but(alpha=0.8), 1.2), 7, 4))
        return q
    def crown(): return Part().add(coronet(6.0, 7.4, 5), ball((0, 0, 1.6), (5.2, 5.2, 2.6), CROWNCAP, 10, 6)).move(0, 0, 43.0)
    def crack():  # down its side from the crown at +x, a chip lifting off
        P = [(0.86, 0.0), (0.76, 0.16), (0.68, -0.08), (0.56, 0.12), (0.46, -0.12), (0.34, 0.06)]; at = lambda u, a, off: np.array([(wide(u) + off) * math.cos(a), (wide(u) + off) * math.sin(a), Z(u)]); q = Part().add(tube([at(u, a, 0.35) for u, a in P], [0.4, 1.0, 1.1, 1.0, 0.8, 0.2], on(DARK, 2.0), 4, least=3, up=(1, 0, 0)))
        if fine(): q.add(tube([at(0.68, -0.08, 0.35), at(0.64, -0.24, 0.35), at(0.55, -0.32, 0.3)], [0.8, 0.6, 0.15], on(DARK, 2.0), 4, least=3, up=(1, 0, 0)), tube([at(0.56, 0.12, 0.35), at(0.50, 0.28, 0.35), at(0.42, 0.34, 0.3)], [0.8, 0.6, 0.15], on(DARK, 2.0), 4, least=3, up=(1, 0, 0)))
        if not far(): c = [at(0.74, 0.12, 1.2), at(0.68, -0.04, 1.4), at(0.60, 0.10, 2.8), at(0.66, 0.24, 2.6)]; q.add(orient_out(Part(np.array(c), [(0, 1, 2, 3)], IVORY.but(bias=2.6)), (0, 0, Z(0.66))))
        return q
    return dict(cup=cup(), grub=grub(), shell=shell(), crown=crown(), crack=crack()), dict(grub=lambda x, y, z: ss(-9.0, 12.0, x))


BEES = dict(HiveDrone=drone, HiveDroneGold=golddrone, HiveBomber=bomber, HiveEgg=egg, Worker=worker, Soldier=soldier, CombShield=comb, HoneyLobber=lobber, Stinger=stinger, Needler=needler, Bumble=bumble, Hornet=hornet)

if __name__ == '__main__':
    Model.LODS = Model.LODS if len(Model.LODS) == 1 else (1.0, 0.58, 0.30)
    if os.environ.get('LEVEL'): Model.LODS = (float(os.environ['LEVEL']),)
    for name in sys.argv[2:] or BEES:
        write('%s/%s.bytes' % (sys.argv[1], name), BEES[name])

"""The Devourer's faction, the Larder, in Blender: its eyeless brood, all mouth, and the butchers that feed it, in stained aprons and bone masks.
`Tools/Blender/build.sh larder [Gnawling ...]` writes Assets/Resources/Models/<Name>.bytes; posed by Game/Views/Models/LarderBlender.cs.

Groups (the pose code places them):
  head      a brood's: its jaws' hinge at 0, made REST radians open; a corner's weight is 0 on the upper jaw, 1 on the lower (bent round y)
  leg, foot  along x from the hip, LEG long; its foot, the ankle at 0
  belly, tail, cheek, sac    round their own middle or root; body (the Gutworm's): straight behind 0, for the game to lay along a wriggle
  robe, mantle, hood, sleeve, grip, open    a butcher's, as the cult's in cult.py: standing at its feet, but the sleeve (24 along x) and the left hands (wrist at 0)
  cleaver, hook, link        held at 0, along x
  meat, tear0-2              the Carcass Bearer's slab round its middle, across x, and its gashes on it; the Morsel's meat round its own
  maw, ruff                  the Maw Priest's, where they stand on it; a maw's corner weighs how far it parts (1 at its middle)"""
from shapes import *
from cult import best, far, unit, hang, thin, drape, rows, skirted, opened, chain_along, link, mini_skull, hand, ferrule, cowl, arm

BLOOD = Mat(0.67, 0.12, 0.18, 0.6); MAW = Mat(0.16, 0.03, 0.06, 0.5); GUM = Mat(0.74, 0.16, 0.25, 0.7); TOOTH = Mat(0.97, 0.92, 0.81, 0.45); TONGUE = Mat(0.86, 0.17, 0.25, 0.8); SPIT = Mat(1.0, 0.90, 0.92, 1.0, alpha=0.55)
BILE = Mat(0.60, 0.76, 0.22, 1.0); WHITE = Mat(1, 1, 1)
REST = 0.55; LEG = 11.0


def toward(m, c, k):
    """What takes `m`'s colour toward `c`'s, as a tone."""
    return np.array([1 + (b / max(0.02, a) - 1) * k for a, b in zip(m.rgb, c.rgb)])


def noise(x, y, z, s=1.0, seed=0.0):
    """Smooth blotches, 0 to 1, about `s` across."""
    x, y, z = x / s + 31.7, y / s + 17.3, z / s + 53.1; i, j, k = math.floor(x), math.floor(y), math.floor(z); f = [ss(0, 1, t - math.floor(t)) for t in (x, y, z)]; v = 0.0
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1): v += rnd(i + a, j + b, k + c, seed) * (f[0] if a else 1 - f[0]) * (f[1] if b else 1 - f[1]) * (f[2] if c else 1 - f[2])
    return v


# --- The brood -------------------------------------------------------------------------------------------------------------

def bent(q, a=REST):
    """What has a weight, turned round the hinge as far as it says (as the game bends it)."""
    w = q.own()[:, 3] * a; c, s = np.cos(w), np.sin(w); x, z = q.v[:, 0].copy(), q.v[:, 2].copy(); q.v[:, 0] = x * c + z * s; q.v[:, 2] = z * c - x * s; return q


def tooth(a, b, r, out, m=TOOTH, n=7, w=0.0, bow=0.10, flat=0.85, light=1.0):
    """From its root `a` to its point `b`, bowed toward `out`: dark at the root, white at the point."""
    a, b, out = np.asarray(a, float), np.asarray(b, float), unit(out); L = np.linalg.norm(b - a); k = 5 if fine() else 3 if not far() else 2; u = np.linspace(0, 1, k); P = a + (b - a) * u[:, None] + out * (np.sin(pi * u) * L * bow)[:, None]
    q = tube(P, r * np.maximum(0.06, (1 - u ** 1.5) ** 0.8), m, n, not fine(), True, up=out, flat=flat, least=3); d = unit(b - a)
    return q.tone(lambda x, y, z: light * (lambda h: toward(m, Mat(0.80, 0.56, 0.42), 0.55 * (1 - ss(0.0, 0.42, h))))(float((np.array([x, y, z]) - a) @ d) / L)).rig(w)


UPPER = ((0.13, 0.25, 0.075), (0.42, 0.44, 0.115), (0.72, 0.30, 0.09), (1.00, 0.36, 0.10), (1.27, 0.26, 0.08), (1.50, 0.17, 0.06))  # (round from the front, how long, how thick), both sides
LOWER = ((0.0, 0.24, 0.08), (0.28, 0.34, 0.095), (0.57, 0.27, 0.085), (0.86, 0.37, 0.10), (1.14, 0.25, 0.08), (1.39, 0.17, 0.06))


def head(R, skin, lip=None, corner=1.75, smile=0.12, upper=UPPER, lower=LOWER, warts=(), wide=1.0, folds=(), seed=1.0, tongue=None, tongue_w=None, tongue_m=TONGUE, spit=SPIT, strands=(0.95, -0.62), chin=0.03, inside=None, flare=0.10, belly=None):
    """A mouth on nothing else, R across its half: fat lips hinged at the back, fangs all round both, a tongue, blisters, no eyes. In R's from the hinge until the end."""
    lip = lip or skin.mix(BLOOD, 0.62, gloss=0.75); belly = belly or skin.mix(BLOOD, 0.40); n = sides(40, 14); n += n % 2; t = np.arange(n) * tau / n; P = np.array([a - 0.34 * math.sin(a) for a in t]); P = np.where(P > pi, P - tau, P); cx = 0.5
    front = lambda p: 1 - ss(corner - 0.30, corner + 0.12, abs(p)); lift = lambda p, z: smile * ss(0.5, corner, abs(p)) * (1 - ss(corner, corner + 0.9, abs(p))) * math.exp(-(z / 0.34) ** 2); half = lambda p, z: 0.5 * ss(corner - 0.55, corner, abs(p)) * (1 - ss(0.0, 0.5, abs(z)))
    neck = lambda z: 0.97 * math.sqrt(max(0, 1 - ((z - 0.09) / 0.87) ** 2)); U = [ss(corner + 0.02, corner + 0.3, abs(p)) * (1 - ss(corner + 0.3, corner + 0.75, abs(p))) for p in P]  # (a dimple behind each corner)
    def shell(up):
        """One jaw: (front's radius and height, the back's, what it is) from its pole to its lip, over it and in to the middle of its roof."""
        s = 1 if up else -1; F, B, K = [], [], []; k = R_(12, 4) if up else R_(8, 3)
        for v in np.linspace(0.10, 1, k):
            if up: a = v * 1.80; F.append((math.sin(a), 0.30 + 0.66 * math.cos(a))); b = v * 1.50; B.append((neck(0.09 + 0.87 * math.cos(b)), 0.09 + 0.87 * math.cos(b)))
            else: a = v * 1.83; F.append((0.93 * math.sin(a), -0.28 - 0.50 * math.cos(a))); b = v * 1.29; B.append((neck(0.09 - 0.87 * math.cos(b)), 0.09 - 0.87 * math.cos(b)))
            K.append('skin')
        F[-1] = (F[-1][0] - 0.03, s * 0.155)
        e = 0.0 if up else -0.035
        for r, z in (((0.965, 0.13), (0.995, 0.10), (1.005, 0.06), (0.985, 0.022), (0.93, 0.0)) if fine() else ((1.0, 0.08), (0.93, 0.0))): F.append((r + e, s * z)); B.append((neck(s * z), s * z)); K.append('lip')
        for r, z in (((0.85, 0.025), (0.79, 0.09), (0.70, 0.17), (0.46, 0.25), (0.15, 0.28)) if fine() else ((0.80, 0.06), (0.35, 0.24))): F.append((r + e, s * z)); B.append((r + 0.03, s * z * 0.9)); K.append('in')
        rings, W, T = [], [], []
        for i, ((r0, z0), (r1, z1), kind) in enumerate(zip(F, B, K)):
            row = []
            for j, p in enumerate(P):
                f = front(p); r, z = r1 + (r0 - r1) * f, z1 + (z0 - z1) * f
                if kind != 'in': r += 0.05 * U[j] * math.exp(-((z - 0.05) / 0.30) ** 2) + sum(d * math.exp(-((z - c) / 0.05) ** 2) * ss(1.2, 2.2, abs(p)) for c, d in folds)
                x = cx + r * math.cos(p) + (chin * ss(0.2, 1, math.cos(p)) if not up else 0); zz = z + lift(p, z); row.append((x, r * wide * math.sin(p), zz)); h = half(p, z); W.append(h if up else 1 - h); T.append((kind, p, z, f, x))
            rings.append(np.array(row))
        q = skin_(rings if not up else [g[::-1] for g in rings], skin, True, True); W = np.array(W).reshape(len(rings), n); W = (W if not up else W[:, ::-1]).ravel(); T = [T[i * n + (j if not up else n - 1 - j)] for i in range(len(rings)) for j in range(n)]
        q.rig(W); base = skin if up else belly; ms = []
        for i in range(len(rings) - 1): ms += [{'skin': base, 'lip': lip, 'in': GUM}[K[i + 1]]] * n
        q.m = ms + [base, GUM]; tt = q.own()
        for i, (kind, p, z, f, x) in enumerate(T):
            c = np.ones(3)
            if kind == 'skin':
                m = 0.8 * ss(0.48, 0.74, noise(*q.v[i], 0.36, seed)) + 0.45 * ss(0.55, 0.8, noise(*q.v[i], 0.14, seed + 3)); c = c + (toward(base, base.mix(BLOOD, 0.55), 1) - 1) * m * (0.45 + 0.4 * ss(0.9, 0.0, x))
                c = c * (1.06 if up else 1.0) * (1 + 0.05 * z); g = math.exp(-((abs(z) - 0.155) / 0.055) ** 2) * f; c = c * (1 + (toward(base, Mat(0.46, 0.08, 0.13), 1) - 1) * 0.62 * g)
                if up: c = c * (1 + (toward(base, belly, 1) - 1) * (1 - ss(0.12, 0.60, z)) * (1 - f))
                for wx, wy, wz, wr in warts if up else ():
                    d = np.linalg.norm(q.v[i] - (wx, wy, wz)) / wr; c = c * (1 + (toward(base, lip, 1) - 1) * 0.75 * (1 - ss(1.0, 2.1, d)))
            elif kind == 'lip': c = c * (1.0 + 0.10 * math.sin(p * 19 + seed) * f) * (1 + (toward(lip, belly, 1) - 1) * (1 - f))
            else: c = toward(GUM, MAW, ss(1.12, 0.45, x) if x < 1.12 else 0.0) * (1 - 0.18 * (abs(math.sin(x * 16)) > 0.8))
            tt[i, :3] *= c
        return q
    up, low = shell(True), shell(False); tree = up.tree(); q = Part()
    for wx, wy, wz, wr in warts if not far() else warts[:2]:
        at, nor = touch(tree, (wx * 1 + 0.0, wy * 2.2, wz * 2.2 + 0.4), (wx * 0.9 + 0.05, wy * 0.5, wz * 0.5)); pale = skin.mix(WHITE, 0.55, gloss=0.8)
        q.add(ball((0, 0, 0), (wr * 0.62, wr, wr), on(pale, 0.4 / R * 6), 11, 7).aim(at - nor * wr * 0.10, nor, (0.1, 0.9, 0.2)).tone(lambda x, y, z, at=at, nor=nor, wr=wr: toward(pale, skin.mix(BLOOD, 0.5), 0.8 * (1 - ss(0.0, 0.32, float((np.array([x, y, z]) - at) @ nor) / wr)))))
    if fine():
        for s in (-1, 1):  # nostrils
            at, nor = touch(tree, (2.4, s * 0.16, 1.1), (0.95, s * 0.13, 0.42)); q.add(ball((0, 0, 0), (0.018, 0.028, 0.085), on(MAW, 0.5), 8, 5).turn('x', s * 0.55).aim(at + nor * 0.006, nor))
    q.rig(0.0)
    def set_(row, s):
        for i, (p0, L, r) in enumerate(row):
            for side in ((-1, 1) if p0 > 0 else (1,)):
                if far() and (i % 2 == (1 if s > 0 else 0) and L < 0.3): continue
                g = rnd(i, side, seed); p = side * p0 + 0.05 * (g - 0.5); l = L * (0.88 + 0.24 * rnd(g, 2.0)); e = 0.0 if s > 0 else -0.035; rr = 0.90 + e; z0 = lift(p, 0) + s * 0.045; d = np.array([math.cos(p), wide * math.sin(p), 0])
                root = np.array([cx, 0, z0]) + d * rr + (0 if s > 0 else chin * ss(0.2, 1, math.cos(p)), 0, 0); tip = root + d * (flare if s > 0 else flare * 0.55) * l / 0.3 + np.array([0.02 * (g - 0.5), 0.10 * l * (rnd(g, 5) - 0.5), -s * (l + 0.045)])
                w = half(p, 0); w = w if s > 0 else 1 - w; q.add(tooth(root, tip, r * (1.35 if far() else 1), d, w=w, n=7, light=1.0 if s > 0 else 1.22))
                if best(): q.add(ball(root + (0, 0, -s * 0.004), (r * 1.15, r * 1.25, r * 0.5), GUM, 9, 5).rig(w))
    set_(upper, 1); set_(lower, -1)
    path = tongue or [(0.12, 0, -0.15), (0.55, 0, -0.07), (0.95, 0.01, -0.02), (1.25, 0.03, 0.04), (1.42, 0.05, 0.02)]; TW = tongue_w or (0.26, 0.36, 0.34, 0.27, 0.10); k = R_(13, 5); 
    if not far():
        a = np.interp(np.linspace(0, 1, k), np.linspace(0, 1, len(TW)), TW); a[-1] *= 0.5
        g = sweep(smooth_path(path, k), a, 0.06 + 0.16 * a, tongue_m, 14, True, True, shape=lambda u, v: 1 - 0.26 * math.exp(-((v - pi / 2) / 0.42) ** 2) * math.sin(pi * min(1, u * 1.05))); g.tone(lambda x, y, z: toward(tongue_m, MAW, ss(0.75, 0.15, x) if x < 0.75 else 0) * (1 + 0.16 * noise(x, y, z, 0.07, 4))); q.add(g.rig(1.0))
    else: q.add(sweep(smooth_path(path, 3), np.interp((0, 0.5, 1), np.linspace(0, 1, len(TW)), TW), 0.09, tongue_m, 5).rig(1.0))
    bent(q.add(up, low))
    if best():
        for p in strands:  # spit, from lip to lip
            a = np.array([cx + 0.92 * math.cos(p), 0.92 * wide * math.sin(p), lift(p, 0)]); d = np.array([math.cos(p), math.sin(p), 0]); w = (half(p, 0), 1 - half(p, 0)); e = [bent(Part([a], [], []).rig(k)).v[0] for k in w]; u = np.linspace(0, 1, 7)
            q.add(tube([e[0] + (e[1] - e[0]) * v + d * 0.05 * math.sin(pi * v) for v in u], np.interp(u, [0, 0.12, 0.5, 0.8, 1], [0.05, 0.018, 0.010, 0.020, 0.05]), on(spit, 0.2), 6, up=(1, 0, 0)).rig(np.repeat(w[0] + (w[1] - w[0]) * u, sides(6, 4))))
    return q.scale(R)


R_ = R; skin_ = skin  # (the kit's, where a shape has its own `R` or `skin`)


def leg(m, thick=3.4, bow=0.6):
    """A stub of a leg along x, z the way its knee goes: a fat thigh, a fold at the knee, a thin ankle."""
    if far(): return lathe([(-1.0, thick * 1.1), (LEG, thick * 0.8)], m, 5, False, False)
    k = [(-2.4, 0.95), (0.4, 1.28), (3.2, 1.22), (5.2, 0.98), (5.9, 0.90), (6.6, 1.00), (8.6, 0.92), (LEG + 0.6, 0.80)]; q = lathe([(x, r * thick) for x, r in k], m, 13, False, False)
    return q.warp(lambda x, y, z: (x, y, z + bow * math.sin(pi * max(0, x) / LEG) + 0.3 * thick * math.exp(-((x - 2.4) / 2.4) ** 2) * (z > 0))).tone(lambda x, y, z: (1 - 0.30 * math.exp(-((x - 5.9) / 0.55) ** 2)) * (1.08 - 0.16 * ss(2, LEG, x)) * (0.92 + 0.16 * noise(x, y, z, 2.2, 7)))


def foot(m, thick=3.4, claws=3, nail=TOOTH):
    """Flat on the floor under an ankle at 0 (3 up), its toes ahead."""
    t = thick
    if far(): return ball((1.2, 0, -1.0), (t * 1.5, t * 1.15, 1.9), m, 6, 3)
    q = ball((0.9, 0, -0.9), (t * 1.12, t * 0.98, 2.0), m, 14, 7).warp(lambda x, y, z: (x, y, max(z, -2.7)))
    for i in range(claws):
        a = (i - (claws - 1) / 2) * (0.62 if claws == 3 else 0.5); d = np.array([math.cos(a), math.sin(a), 0]); c = d * t * 1.18 + (0.6, 0, -1.55); q.add(ball(c, (t * 0.46, t * 0.40, 1.15), m, 9, 6).turn('z', 0.0))
        q.add(tooth(c + d * t * 0.16 + (0, 0, 0.35), c + d * t * 0.95 + (0, 0, -1.0), 0.62 * t / 3.4 + 0.12, (0, 0, 1), nail, 6, bow=0.16).paint(lambda p, w: w.but(bias=0.3)))
    return q.tone(lambda x, y, z: 1.04 - 0.20 * ss(-0.5, -2.6, z))


GNAW = Mat(0.91, 0.53, 0.60, 0.32)

def gnawling():
    """A mouth that runs at you on four stubs, its tongue out."""
    raw = GNAW.mix(BLOOD, 0.40)
    h = head(17.5, GNAW, warts=((0.75, 0.42, 0.78, 0.15), (1.05, -0.30, 0.76, 0.105), (0.42, -0.52, 0.72, 0.17), (0.62, 0.62, 0.62, 0.075), (0.62, -0.30, 0.90, 0.06), (0.30, 0.20, 0.93, 0.08)), folds=((0.62, -0.03), (0.44, -0.035)),
             tongue=[(0.12, 0, -0.15), (0.55, 0.02, -0.05), (0.98, 0.10, 0.02), (1.36, 0.24, 0.095), (1.60, 0.33, 0.0), (1.67, 0.37, -0.22), (1.60, 0.38, -0.40)], tongue_w=(0.26, 0.34, 0.31, 0.25, 0.22, 0.19, 0.08))
    k = R(8, 3); P = smooth_path([(1.5, 0, 0), (-3.2, 0, -0.4), (-7.0, 0, 1.6), (-9.2, 0, 5.4)], k); tail = tube(P, np.linspace(1, 0.06, k) ** 0.8 * 3.7 * (1 + 0.08 * np.sin(np.arange(k) * 3)), raw, 9, up=(0, 1, 0)).tone(lambda x, y, z: 1.05 - 0.02 * abs(x))
    return dict(head=h, leg=leg(raw), foot=foot(raw), tail=tail)


GULP = Mat(0.86, 0.50, 0.56, 0.30)

def rolls(rad, m, bands, n=30, k=22, seed=0.0, lean=0.0, dark=0.62):
    """A fat body round z behind a head, `rad` its half depth (flat before), width and height, with rolls at `bands` (how high -1 to 1, how thick, how far out), deepest behind."""
    n = sides(n, 9); k = R_(k, 6); g = []; T = []
    for i in range(1, k):
        z = -math.cos(pi * i / k); r = math.sin(pi * i / k) ** 0.9; row = []
        for a in np.arange(n) * tau / n:
            back = 0.35 + 0.65 * ss(-0.2, 0.9, -math.cos(a)); o = sum(h * max(0.0, 1 - ((z - c) / w) ** 2) ** 0.5 for c, w, h in bands) * back; row.append((rad[0] * (r + o) * math.cos(a) * (0.30 if math.cos(a) > 0 else 1) + lean * z, rad[1] * (r + o * 0.9) * math.sin(a), rad[2] * z)); T.append((z, back))
        g.append(np.array(row))
    q = skin_(g, m, True, True); t = q.own()
    for i, (z, back) in enumerate(T):
        edge = min(abs(abs(z - c) / w - 1) * w for c, w, h in bands) if bands else 1.0; x, y, h = q.v[i]
        t[i, :3] *= (1 - dark * 0.55 * back * math.exp(-(edge / 0.055) ** 2)) * (1.06 if z > 0 else 1.0) * (1 + (toward(m, m.mix(BLOOD, 0.55), 1) - 1) * 0.6 * ss(0.5, 0.78, noise(x, y, h, 5.5, seed)))
    return q


def veins(tree, lines, m, w=0.4, off=0.06, mid=(0, 0, 0), wander=0.10, seed=1.0):
    """Crooked lines on a round body, each through ways out from its middle."""
    q = Part(); mid = np.asarray(mid, float)
    for i, l in enumerate(lines):
        n = R_(len(l) * 3, 3); D = smooth_path([unit(d) for d in l], n); P = []
        for j, d in enumerate(D): d = unit(d + wander * (np.array([rnd(i, j, seed + c) for c in range(3)]) - 0.5)); at, nor = touch(tree, mid + d * 80, mid); P.append(at + nor * off)
        q.add(tube(P, w * np.interp(np.linspace(0, 1, n), [0, 0.7, 1], [1, 0.62, 0.15]), on(m, 0.5), 5, up=unit(D[n // 2])))
    return q


def gulper():
    """A great squat one: a mouth as wide as its body, a second and a third ring of teeth down its throat, cheeks that fill as it winds up."""
    raw = GULP.mix(BLOOD, 0.38); up = tuple((p, 0.20 + 0.10 * (i % 2) + (0.10 if i == 3 else 0), 0.062 + 0.012 * (i % 2)) for i, p in enumerate((0.10, 0.30, 0.51, 0.73, 0.95, 1.16, 1.37, 1.56)))
    low = ((0.0, 0.17, 0.06), (0.20, 0.20, 0.065), (0.42, 0.50, 0.125), (0.65, 0.20, 0.065), (0.85, 0.27, 0.075), (1.06, 0.19, 0.06), (1.27, 0.24, 0.065), (1.47, 0.15, 0.05))
    h = head(21, GULP, belly=raw, upper=up, lower=low, corner=1.86, smile=0.17, seed=5.0, chin=0.07, strands=(1.15, -0.95, 0.25), warts=((0.70, 0.40, 0.80, 0.14), (1.00, -0.34, 0.78, 0.10), (0.38, -0.50, 0.74, 0.16), (0.24, 0.60, 0.66, 0.10), (0.84, 0.10, 0.92, 0.055), (0.55, -0.12, 0.96, 0.075), (0.90, 0.62, 0.55, 0.06)),
             tongue=[(0.90, 0, -0.24), (0.98, 0, -0.15), (1.12, 0, -0.09), (1.28, 0, -0.03), (1.39, 0, 0.0)], tongue_w=(0.30, 0.36, 0.36, 0.28, 0.12))
    b = rolls((17.5, 19.5, 14.5), raw, ((0.52, 0.17, 0.13), (0.12, 0.19, 0.15), (-0.28, 0.18, 0.12)), 34, 26, 2.0, -1.5)
    if fine():
        T = b.tree()
        for a, z, r in ((2.4, 8.5, 1.9), (2.8, 1.6, 1.3), (-2.5, 3.0, 2.2), (-2.9, 9.0, 1.2), (-2.2, -3.4, 1.4), (2.2, -2.6, 1.6)): at, nor = spot(T, a, z, -0.3); b.add(ball((0, 0, 0), (r * 0.6, r, r), on(GULP.mix(WHITE, 0.45), 0.3), 10, 6).aim(at, nor))
    # its gullet, down the root of its tongue: rings of teeth round a hole that burns when it breathes in
    g = Part(); n = 20 if best() else 14; k = sides(24, 9); lay = lambda q: bent(q.aim((0.56, 0, 0.02), (0.80, 0, -0.60), (0.60, 0, 0.80)).rig(1.0)).scale(21)
    if not far():
        g.add(skin_([oval(0, 0, z, r * 0.9, r * 1.18, k) for z, r in ((-0.10, 0.52), (0.03, 0.47), (0.0, 0.385), (-0.09, 0.34), (-0.05, 0.30), (-0.10, 0.27), (-0.15, 0.25))], GUM, False, False).tone(lambda x, y, z: toward(GUM, MAW, 0.15 + 0.55 * ss(0.42, 0.18, math.hypot(x, y)))), orient(Part(oval(0, 0, -0.12, 0.25, 0.33, k), [tuple(range(k))], lit(0.42, 0.02, 0.07)), lambda c: (0, 0, 1)))
        for i in range(n):
            a = i * tau / n; d = np.array([0.9 * math.cos(a), 1.18 * math.sin(a), 0]); r0, l = (0.42, 0.17) if i % 2 else (0.31, 0.13); g.add(tooth(d * r0 + (0, 0, 0.0 if i % 2 else -0.05), d * (r0 - l) + (0, 0, 0.10 if i % 2 else 0.04), 0.038 if i % 2 else 0.030, (0, 0, 1), n=6, light=1.15))
        h.add(lay(g))
    else: h.add(lay(ball((0, 0, 0), (0.36, 0.48, 0.03), lit(0.42, 0.02, 0.07), 7, 4)))
    # a cheek, filled: the left one, its root at 0
    pale = GULP.mix(WHITE, 0.16, gloss=0.3); c = ball((0, 0, 0), (13.0, 13.6, 14.0), pale, 22, 13)
    if fine(): C = c.tree(); c.add(veins(C, [[(-0.9, 0.3, -0.7), (-0.4, 0.8, -0.4), (0.2, 1, 0.0), (0.7, 0.9, 0.3)], [(-0.9, 0.5, 0.3), (-0.3, 0.9, 0.5), (0.3, 0.8, 0.8)], [(-0.2, 0.9, -0.3), (0.3, 0.8, -0.6), (0.8, 0.6, -0.5)], [(-0.3, 0.9, 0.5), (0.0, 0.6, 0.85), (0.4, 0.3, 1.0)], [(0.2, 1, 0.0), (0.5, 0.95, -0.25), (0.9, 0.7, -0.1)]], BLOOD, 0.62))
    c.tone(lambda x, y, z: 1 + (toward(pale, raw, 1) - 1) * ss(5, -7, y))
    return dict(head=h, belly=b, cheek=c, leg=leg(raw, 4.8, 0.9), foot=foot(raw, 4.8, 4))


SPITS = Mat(0.84, 0.55, 0.55, 0.32); MEMBRANE = Mat(0.72, 0.88, 0.29, 1.0, alpha=0.52); ACID = lit(0.91, 1.0, 0.60)

def bilespitter():
    """A sac of bile on legs, what it last ate still in it; needle teeth, bile running from its lips."""
    raw = SPITS.mix(BLOOD, 0.40); up = ((0.10, 0.22, 0.05), (0.33, 0.40, 0.065), (0.55, 0.26, 0.05), (0.78, 0.36, 0.06), (1.02, 0.22, 0.05), (1.24, 0.30, 0.055), (1.46, 0.17, 0.045)); low = ((0.0, 0.32, 0.06), (0.22, 0.20, 0.045), (0.44, 0.34, 0.06), (0.67, 0.19, 0.045), (0.90, 0.30, 0.055), (1.13, 0.20, 0.045), (1.35, 0.24, 0.045))
    drool = lit(0.80, 0.98, 0.34, alpha=0.85)
    h = head(15.5, SPITS, upper=up, lower=low, seed=9.0, strands=(1.0, -0.80, 0.42, -0.2), spit=drool.but(alpha=0.7), tongue_m=Mat(0.66, 0.15, 0.27, 0.85), warts=((0.80, 0.40, 0.76, 0.13), (1.02, -0.28, 0.76, 0.09), (0.52, -0.46, 0.76, 0.12), (0.62, 0.05, 0.95, 0.07), (0.95, 0.12, 0.84, 0.05)))
    slime = Mat(0.66, 0.90, 0.22, 1.0, bias=0.2, ink=False)
    if fine():  # bile brimming over its lower lip
        for p, l in ((0.42, 0.42), (-0.2, 0.26), (1.0, 0.30), (-0.80, 0.36)):
            k = 11; u = np.linspace(0, 1, k); P = smooth_path([(0.5 + r * math.cos(p) + 0.03, r * math.sin(p), z) for r, z in ((0.84, -0.03), (0.94, 0.0), (0.995, -0.05), (0.985, -0.13), (0.95, -0.13 - l * 0.5), (0.93, -0.13 - l))], k)
            q = tube(P, np.interp(u, [0, 0.2, 0.45, 0.75, 0.9, 1], [0.05, 0.085, 0.070, 0.036, 0.052, 0.012]), slime, 8, up=(math.cos(p), math.sin(p), 0), flat=0.7).rig(1.0); h.add(bent(q).scale(15.5))
    b = rolls((14.5, 15.5, 12.5), raw, ((0.35, 0.22, 0.10), (-0.12, 0.22, 0.10)), 28, 20, 3.0)
    # the sac, round its middle, 13 across its half
    q = Part(); r = 13.0; fluid = Mat(0.70, 0.90, 0.22, 0.9)
    squash = lambda x, y, z: (x * (1 + 0.05 * (z < 0) * -z / r), y * 1.04, z * 0.98 + 0.5 * math.sin(3 * math.atan2(y, x)) * (1 - (z / r) ** 2)); core = ball((0, 0, 0), r * 0.86, fluid, 24, 14).warp(squash).warp(lambda x, y, z: (x, y, min(z, 7.2 + 0.05 * x))); core.tone(lambda x, y, z: toward(fluid, Mat(0.36, 0.52, 0.10), 0.85 * ss(4, -9, z)) * (0.9 + 0.2 * noise(x, y, z, 4.0, 2)))
    q.add(core)
    if not far(): q.add(ball((0, 0, 0), r, MEMBRANE, 26, 15).warp(squash).tone(lambda x, y, z: toward(MEMBRANE, raw, 0.85 * ss(-3.0, -10.5, z))))
    if fine():
        q.add(mini_skull(0.86, VOID).paint(lambda c, w: w.but(bias=0.0)).turn('y', -0.9).turn('z', 0.5).move(-3.4, 2.7, 5.9)); q.add(bone((-1.5, -7.8, 6.4), (6.6, -4.2, 8.4), 0.95, BONE), bone((-9.6, -4.0, 4.0), (-5.2, -8.0, 7.2), 0.75, BONE))  # what's left of it
        for a, z, s in ((0.3, 8.8, 1.9), (1.5, 9.4, 1.2), (2.7, 9.6, 1.5), (4.6, 9.2, 1.1), (5.4, 8.6, 1.6)): q.add(ball((math.cos(a) * 5.2, math.sin(a) * 5.2, z - 1.6), s, on(ACID.but(alpha=0.8), 0.3), 8, 5))
    M = ball((0, 0, 0), r, raw, 26, 15).warp(squash).tree(); skinm = raw.mix(BLOOD, 0.25)
    if not far(): q.add(veins(M, [[(math.cos(a), math.sin(a), -0.75), (math.cos(a + 0.25), math.sin(a + 0.25), -0.1), (0.7 * math.cos(a - 0.1), 0.7 * math.sin(a - 0.1), 0.55), (0.4 * math.cos(a + 0.4), 0.4 * math.sin(a + 0.4), 0.9)] for a in ((0.5, 1.7, 2.6, 3.6, 4.7, 5.7) if best() else (0.5, 2.6, 4.7))], Mat(0.62, 0.20, 0.16, 0.7), 0.42, 0.1))
    for a in (0.95, -0.95, 2.45, -2.45):  # the flesh that holds it
        l = 0.62 if abs(a) < 1.5 else 0.40; W = [(math.cos(a), math.sin(a), -1.1), (math.cos(a), math.sin(a), -0.45), (math.cos(a) * 1.0, math.sin(a) * 1.0, 0.08), (math.cos(a + 0.12) * 0.9, math.sin(a + 0.12) * 0.9, l)]; k = R_(12, 4); D = smooth_path(W, k); P = []
        for d in D: at, nor = touch(M, unit(d) * 60, (0, 0, 0)); P.append(at + nor * 0.5)
        q.add(tube(P, np.interp(np.linspace(0, 1, k), [0, 0.3, 0.75, 0.92, 1], [3.6, 2.9, 1.9, 1.7, 0.5]) * (1 + 0.07 * np.sin(np.arange(k) * 2.2)), skinm, 9, up=(math.cos(a), math.sin(a), 0.2), flat=0.8).tone(lambda x, y, z: 1.12 - 0.12 * ss(-6, 6, -z)))
    bub = ball((0, 0, 0), 1.0, on(ACID, 0.6), 9, 6)
    return dict(head=h, belly=b, sac=q, bubble=bub, leg=leg(raw, 4.0, 0.8), foot=foot(raw, 4.0, 3))


GUT = Mat(0.85, 0.54, 0.54, 0.30); SEG = 10.2  # (LarderSeg in LarderBlender.cs)

def gutr(k): return 15.0 - 1.85 * k if k < 6.2 else max(0.6, 3.5 - 2.6 * (k - 6.2))

def gutworm():
    """A mouth on a long ringed body, bone spurs down its back, soil still on it, a barbed sting. The body: straight behind it from 0, its middle on 0."""
    deep = GUT.mix(Mat(0.35, 0.12, 0.17), 0.30); band = GUT.mix(BLOOD, 0.50, gloss=0.6); soil = Mat(0.33, 0.22, 0.16, 0.05)
    up = ((0.12, 0.27, 0.075), (0.36, 0.33, 0.09), (0.62, 0.38, 0.10), (0.90, 0.33, 0.09), (1.17, 0.28, 0.08), (1.42, 0.20, 0.06)); low = ((0.0, 0.26, 0.08), (0.25, 0.28, 0.08), (0.50, 0.30, 0.085), (0.76, 0.32, 0.09), (1.04, 0.27, 0.08), (1.30, 0.20, 0.06))
    h = head(17, GUT, upper=up, lower=low, seed=13.0, flare=0.06, belly=band, strands=(1.05, -0.70), warts=((0.72, 0.42, 0.78, 0.13), (1.05, -0.28, 0.76, 0.10), (0.45, -0.50, 0.72, 0.15), (0.35, 0.30, 0.90, 0.08)))
    k = R_(6 * 7, 13); K = np.linspace(-0.35, 6.2, k); n = sides(22, 7); g, T = [], []
    for u in K:
        f = u % 1.0; ridge = max(0.0, 1 - ((f - 0.12) / 0.13) ** 2) ** 0.5 if 0 <= f < 0.25 else 0.0; swell = math.sin(pi * (f - 0.25) / 0.75) if f >= 0.25 else 0.0; r = gutr(max(0, u)) * ((0.84 + 0.13 * swell + 0.20 * ridge) if fine() else 0.95)
        row = [(-u * SEG, r * math.sin(a) * (1 + 0.02 * math.sin(6 * a)), r * math.cos(a)) for a in np.arange(n) * tau / n]; g.append(np.array(row)); T += [(u, ridge, swell, math.cos(a)) for a in np.arange(n) * tau / n]
    b = skin_(g, GUT, True, True); b.m = [band if fine() and (0.02 < (0.5 * (K[i] + K[i + 1])) % 1.0 < 0.22) else GUT for i in range(k - 1) for _ in range(n)] + [GUT, GUT]; t = b.own(); orient(b, lambda c: (0, c[1], c[2]) if -60 < c[0] < 3 else c)
    for i, (u, ridge, swell, top) in enumerate(T):
        x, y, z = b.v[i]; c = np.ones(3) * (0.70 + 0.30 * max(ridge, swell) if fine() else 1.0); c = c * (1 + (toward(GUT, deep, 1) - 1) * (0.85 if int(u) % 2 == 0 else 0.0)) * (1 + 0.10 * top); d = 0.75 * ss(0.50, 0.72, noise(x, y, z, 5.0, 3)) * ss(0.0, 0.7, u / 4 + 0.3 * top); t[i, :3] *= c * (1 + (toward(GUT, soil, 1) - 1) * d)
    for i in range(7 if not far() else 0):  # a spur of bone on each, bristles at its sides
        u = i + 0.62; r = gutr(u); x = -u * SEG
        if i: b.add(tooth((x + 0.12 * r, 0, r * 0.84), (x - 0.62 * r, 0, r * 1.62), 0.20 * r + 0.25, (1, 0, 0.4), bow=0.14, n=7))
        if best():
            for s in (-1, 1):
                d = np.array([0, s * math.sin(1.5), math.cos(1.5)]); b.add(tooth(d * r * 0.88 + (x, 0, 0), d * r * 1.22 + (x - 0.42 * r, 0, 0), 0.075 * r + 0.12, (1, 0, 0), bow=0.14, n=5))
    if fine():
        for u, a, r in ((1.55, 0.5, 1.4), (2.6, -0.7, 1.7), (3.5, 0.9, 1.1), (3.7, -0.4, 1.3), (4.6, 0.6, 1.1)): d = np.array([0, math.sin(a), math.cos(a)]); b.add(rock(d * gutr(u) * 0.97 + (-u * SEG, 0, 0), (r * 1.2, r, r * 0.7), soil, int(u * 10), 12, bev=0))
    e = np.array([-6.05 * SEG, 0, 0]); b.add(ball(e + (0.5, 0, 0.2), (4.6, 4.2, 4.2), band, 12, 8), tooth(e + (-2.4, 0, 0.5), e + (-13.5, 0, 6.0), 2.5, (-0.5, 0, -1), bow=0.24, n=8))
    if fine(): b.add(*[tooth(e + (-5.5, s * 0.8, 0.0), e + (-7.2, s * 4.6, 1.8), 1.0, (-1, 0, 0), bow=0.2, n=5) for s in (-1, 1)])
    return dict(head=h, body=b)


# --- The butchers -----------------------------------------------------------------------------------------------------------

COWL = Mat(0.23, 0.14, 0.13, 0.10); APRON = Mat(0.88, 0.83, 0.74, 0.15); PALM = Mat(0.75, 0.55, 0.48, 0.25); STEEL = Mat(0.72, 0.75, 0.78, 0.95); STEELLT = Mat(0.95, 0.97, 1.0, 1.0); STEELDK = Mat(0.36, 0.37, 0.41, 0.85)
HIDE = Mat(0.40, 0.25, 0.17, 0.3); THREAD = Mat(0.66, 0.50, 0.36, 0.1); DRIED = Mat(0.46, 0.07, 0.10, 0.3); RED = Mat(0.72, 0.09, 0.15, 0.9); DARK = Mat(0.10, 0.03, 0.045, 0.2); IVORY = Mat(0.95, 0.90, 0.81, 0.35); BLACK = Mat(0, 0, 0)
GOWN = [(0, 32.6, 4.9, 7.2, 0.0), (0.12, 28.8, 6.9, 9.6, 0.3), (0.36, 20.6, 7.9, 8.8, 0.6), (0.62, 12.0, 8.9, 9.9, -0.1), (0.85, 4.6, 10.8, 11.6, -1.0), (1, 0.7, 12.0, 13.0, -1.6)]
CAPE = [(0, 37.4, 3.7, 4.7, 0.0), (0.28, 35.3, 7.2, 10.2, 0.0), (0.62, 31.4, 9.6, 14.0, -0.3), (1, 25.0, 10.8, 15.6, -0.8)]


def ahead(tree, y, z, off=0.0):
    """Where a body's front is at (y, z), and which way is out."""
    at, nor = touch(tree, (70, y, z), (-20, y, z)); return at + nor * off, nor


def onto(tree, y, z, cy, cz, off):
    """The same, a place past the edge drawn in towards (cy, cz) until it's on."""
    for k in (1, 0.85, 0.7, 0.5, 0.3, 0.0):
        at, nor = ahead(tree, cy + (y - cy) * k, cz + (z - cz) * k, off)
        if at[0] > -12: break
    return at, nor


def gown(m, trim, prof=GOWN, tear=0.16, seed=2.1, teeth=11, fold=0.06):
    """A coarse robe to the floor, its hem dark with what it has stood in."""
    g = drape(prof, rows(12), R_(40, 12), tear, seed, teeth, fold, (0.35, 0.95), 0.45); q = skirted(g, m, trim, m.mix(BLACK, 0.62), 0.34); q.tree0 = q.tree()
    return q.tone(lambda x, y, z: (0.90 + 0.22 * noise(x, y, z, 3.2, seed)) * (1 + (toward(m, DRIED, 1) - 1) * 0.75 * ss(0, 1, (8.5 - z) / 8.0 + 0.9 * (noise(x, y, z, 3.4, seed + 5) - 0.5))))


def cape(m, trim, prof=CAPE, tear=0.26, seed=4.4, teeth=9, half=2):
    n = R_(38, 13); g = drape(prof, rows(6, 2, 0.88), n, tear, seed, teeth, 0.045, (0.2, 0.7), 0.4); q = opened(g, m, trim, max(1, R_(half, 1)), m.mix(BLACK, 0.5)); return q.tone(lambda x, y, z: 0.86 + 0.30 * noise(x, y, z, 2.6, seed))


def splat(tree, y, z, r, m=RED, seed=1.0, run=0.0, bias=1.3, off=0.14):
    """A stain on the front of a body, round with a ragged edge, run `run` down it."""
    n = R_(18, 6); P, N = [], []
    for k in ((0.55, 1.0) if fine() else (1.0,)):
        for i in range(n):
            a = i * tau / n; w = r * (0.70 + 0.50 * rnd(i, seed)) * k; dz = w * math.sin(a); dz -= run * (rnd(i, seed + 2) ** 2) * k if math.sin(a) < -0.35 and i % 2 else 0; at, nor = onto(tree, y + w * math.cos(a) * (0.55 if dz < -r else 1), z + dz, y * 0.9, z, off); P.append(at); N.append(nor)
    c, nor = ahead(tree, y, z, off); P.append(c); f = [(len(P) - 1, i, (i + 1) % n) for i in range(n)] + ([(i, i + n, (i + 1) % n + n, (i + 1) % n) for i in range(n)] if fine() else []); return orient(Part(P, f, on(m, bias, stain=True)), lambda c: (1, 0, 0))


def belt(tree, z, m=HIDE, tall=1.2, thick=0.5, buckle=STEEL, bias=1.7, dip=0.0):
    """Round a body, lying on what it wears; its buckle in front."""
    n = sides(30, 9); P = [spot(tree, a, z - dip * math.cos(a), 0.25)[0] for a in np.arange(n) * tau / n]; P = [(P[i - 1] + 2 * P[i] + P[(i + 1) % n]) / 4 for i in range(n)]; q = tube(P, thick, on(m, bias), 6, closed=True, flat=tall / thick)
    if fine() and buckle: at, nor = spot(tree, 0, z - dip, 1.0); q.add(plate([(-2.1, -1.8), (2.1, -1.8), (2.1, 1.8), (-2.1, 1.8)], 0.5, on(buckle, bias + 0.5), 0.25).aim(at + nor * 0.3, nor), plate([(-1.2, -1.0), (1.2, -1.0), (1.2, 1.0), (-1.2, 1.0)], 0.2, on(m.mix(BLACK, 0.5), bias + 0.8)).aim(at + nor * 0.4, nor), box((0, 0, 0), (0.25, 1.4, 0.22), on(STEELLT, bias + 1.0)).aim(at + nor * 0.55, nor))
    return q


def stitches(P, tree, m=THREAD, long=1.0, bias=1.6, r=0.17, eye=None):
    """Thread across a line of places, a stitch at each."""
    q = Part()
    for i in range(1, len(P) - 1):
        d = unit(P[i + 1] - P[i - 1]); n = unit(touch(tree, np.asarray(P[i]) + (eye if eye is not None else (30, 0, 12)), P[i])[1]); c = unit(np.cross(d, n)) * long * 0.5; q.add(tube([P[i] - c - n * 0.08, P[i] + n * 0.22 + d * 0.12, P[i] + c - n * 0.08], r, on(m, bias), 4, up=n))
    return q


def smock(T, stains=(), m=APRON, trim=HIDE, low=3.2, bib=0.47, wide=0.80, seed=1.0, off=0.55):
    """A butcher's apron down a robe's front: its bib, its skirt, straps, a hem of hide, and what has got on it: (y, z, how big, how far it ran, how old)."""
    k, w = R_(18, 6), R_(13, 3); w += 1 - w % 2; Z = np.linspace(34.2, low, k); half = lambda z: bib + (wide - bib) * ss(26.5, 21.5, z) - 0.06 * ss(18, 3, z)
    p = cloth(T, [[(half(z) * u, z - (0.9 * rnd(j, seed) + 0.8 * abs(u) if i == k - 1 else 0)) for j, u in enumerate(np.linspace(-1, 1, w))] for i, z in enumerate(Z)], off, 0.55, on(m, 0.9), on(trim, 0.9)); F = p.front
    p.tone(lambda x, y, z: (0.93 + 0.12 * noise(x, y, z, 3.0, seed)) * (1 + (toward(m, Mat(0.70, 0.36, 0.30), 1) - 1) * (0.55 * ss(0.52, 0.78, noise(x, y, z, 5.2, seed + 1)) + 0.65 * ss(9.0, 2.5, z))))
    A = Part().add(p).tree()
    if fine():
        for e in (F[:, 0], F[:, -1], F[0], F[-1]): p.add(tube(e, 0.34, on(trim, 1.3), 5))
        for s, j in ((-1, 0), (1, -1)): c = F[0, j]; p.add(tube([c + (0, 0, -0.6), spot(T, s * 0.75, 35.4, 0.6)[0], spot(T, s * 1.3, 36.0, 0.6)[0]], 0.75, on(trim, 1.4), 5, up=(1, 0, 0.3), flat=0.45), stud(c + (0.2, 0, -0.9), (1, 0, 0.2), 0.75, STEEL, 1.9))
    for i, (y, z, r, run, old) in enumerate(stains):
        if far() and r < 2: continue
        p.add(splat(A, y, z, r, RED.mix(DRIED, old), seed + i * 3.1, run))
        if best():
            for j in range(3): a = 6.28 * rnd(i, j, seed); d = r * (1.5 + 0.9 * rnd(i, j, seed + 1)); p.add(splat(A, float(np.clip(y + d * math.cos(a) * 0.8, -5.0, 5.0)), max(low + 2, z + d * math.sin(a)), r * (0.13 + 0.12 * rnd(i, j, 3)), RED.mix(DRIED, old), seed + i + j))
    p.skin0 = A; return p


def boneface(W=4.7, H=6.0, eye=(1.95, 0.75, 1.22, 1.42), tilt=0.30, grin=2.8, glint=None, m=IVORY, cracks=(), blood=0.0, brow=0.55, long=0.0, seed=1.0, thread=DARK):
    """A mask carved of bone, its middle at 0, looking along x: hollow eyes, a slit of a nose, a grin sewn shut."""
    q = Part()
    if far():
        put_ = lambda p, b: orient(Part(p, [tuple(range(len(p)))], b), lambda c: (1, 0, 0))  # (in front of its hood's flat dark)
        q.add(orient(Part([(0, W * 0.92 * math.cos(a), H * 0.95 * math.sin(a)) for a in np.arange(8) * tau / 8] + [(1.6, 0, 0)], [(i, (i + 1) % 8, 8) for i in range(8)], on(m, 1.4)), lambda c: (1, 0, 0)), *[put_([(1.75, k * eye[0] + 1.5 * math.cos(a), eye[1] + 1.7 * math.sin(a)) for a in np.arange(5) * tau / 5 + pi / 2], on(DARK, 2.6)) for k in (-1, 1)], put_([(1.75, -2.6, -2.7), (1.75, 2.6, -2.7), (1.75, 1.9, -4.0), (1.75, -1.9, -4.0)], on(DARK, 2.6)))
        if glint is not None: q.add(*[put_([(1.9, k * eye[0] + 0.8 * math.cos(a), eye[1] + 0.8 * math.sin(a)) for a in np.arange(4) * tau / 4], on(glint, 3.0)) for k in (-1, 1)])
        return q.turn('y', -0.22).move(3.0, 0, 0)
    n = R_(34, 12); G, D = [], []
    for v in np.linspace(1, -1, n):
        row = []
        for u in np.linspace(-1, 1, n):
            y, z = W * u * math.sqrt(1 - v * v / 2), H * v * math.sqrt(1 - u * u / 2); d2 = (y / W) ** 2 + (z / H) ** 2; y *= 1 + 0.030 * min(0, z); a = abs(y); x = 3.3 * math.sqrt(max(0, 1 - 0.93 * d2)); dark = 0.0
            x += brow * math.exp(-((z - eye[1] - 1.75 - 0.10 * a) / 0.75) ** 2) * ss(4.4, 2.6, a) + 0.40 * math.exp(-((a - 3.0) / 0.9) ** 2 - ((z + 1.6) / 0.9) ** 2) - 0.35 * math.exp(-((a - 3.0) / 1.2) ** 2 - ((z + 3.8) / 1.0) ** 2)  # its brow, cheekbones, hollow cheeks
            dy, dz = a - eye[0], z - eye[1]; dy, dz = dy * math.cos(tilt) + dz * math.sin(tilt), dz * math.cos(tilt) - dy * math.sin(tilt); e = (dy / eye[2]) ** 2 + (dz / eye[3]) ** 2
            if e < 1.25: x -= 1.7 * ss(1.2, 0.35, e); dark = max(dark, ss(1.15, 0.72, e))
            e = ((a - 0.42 - 0.12 * (-0.6 - z)) / 0.34) ** 2 + ((z + 1.35) / 0.85) ** 2
            if e < 1.3: x -= 0.5 * ss(1.2, 0.3, e); dark = max(dark, 0.95 * ss(1.25, 0.6, e))
            m0 = -3.55 + 0.115 * a * a; e = ((z - m0) / 0.42) ** 2 + max(0.0, a / grin) ** 6
            if e < 1.6: x -= 0.55 * ss(1.4, 0.3, e); dark = max(dark, ss(1.4, 0.7, e))
            row.append((x, y, z)); D.append(dark)
        G.append(row)
    g = surf(G, m, 0.7, m.mix(BLACK, 0.5), False, (-6, 0, 0), wall=m.mix(BONEDK, 0.5), walls='tbs'); t = g.own(); k = n * n
    for i in range(k):
        x, y, z = g.v[i]; c = np.ones(3) * (0.93 + 0.10 * noise(x, y, z, 1.7, seed)) * (1 + (toward(m, BONEDK, 1) - 1) * 0.55 * ss(0.72, 1.0, (y / W) ** 2 + (z / H) ** 2)); c = c * (1 + (toward(m, RED, 1) - 1) * blood * ss(0.52, 0.66, noise(x * 0.0, y, z, 2.6, seed + 9) + 0.20 * (z < 0))); t[i, :3] = c * (1 + (toward(m, DARK, 1) - 1) * D[i])
    q.add(g); T = g.tree()
    if best():
        for y in np.linspace(-0.82, 0.82, 7) * grin: z = -3.55 + 0.115 * y * y; P = [ahead(T, y + 0.08, z + 0.85, 0.05)[0], np.array([ahead(T, y, z + 0.8, 0.28)[0][0], y, z]), ahead(T, y - 0.08, z - 0.85, 0.05)[0]]; q.add(tube(P, 0.17, on(thread, 1.0), 5, up=(0, 1, 0)))
        for i, c in enumerate(cracks): P = np.array([ahead(T, y, z, 0.03)[0] for y, z in c]); q.add(tube(P, np.linspace(0.20, 0.06, len(P)), on(DARK, 0.8), 4, up=(1, 0, 0), flat=0.5))
    if glint is not None:
        for y in (-1, 1): q.add(ball((1.75, y * eye[0], eye[1] - 0.1), (0.4, 0.52, 0.52), on(glint, 1.4), 8, 5))
    return q


TALL = ((-5.0, 0, 5.2), (-7.0, 0, 10.4), (-9.6, 0, 15.2), (-12.8, 0, 18.4)); SET = dict(s=0.90, look=-0.38, at=(1.6, 0, 41.0))

def masked(m, trim, face, tip=TALL, wide=0.96, rag=0.0, sewn=True, inner=DARK, **kw):
    """A pointed hood with a bone mask in it, a seam sewn up over its crown."""
    place = {**SET, **kw}; q = cowl(m, trim, tip=tip, wide=wide, eyes_m=None, void=inner, extra=face.move(4.9, 0, -0.1), rag=rag, trim_r=0.55, folds=0.045, **place)
    if best() and sewn:
        h = cowl(m, trim, tip=tip, wide=wide, eyes_m=None, void=inner, rag=rag, trim_r=0.55, folds=0.045, **place).tree(); P = []
        for x in np.linspace(3.5, -8.4, 13): at, nor = touch(h, (x + 6, 0.4, 90), (x, 0.4, 40)); P.append(at + nor * 0.05)
        q.add(tube(P, 0.20, on(m.mix(BLACK, 0.4), 0.8), 4, up=(0, 1, 0)), stitches(P, h, eye=(6, 0, 60), long=1.5))
    return q


def limb(m, cuff, skin_=PALM, r0=4.2, r1=3.5, bracer=HIDE, wrap=None):
    """An arm 24 long: a sleeve rolled up past its elbow, a bare forearm in a bracer of hide, for BmSleeve."""
    if far():
        U = ((0, r0 * 0.9), (12, (r0 + r1) * 0.46), (16.5, r1), (16.6, 2.6), (24, 2.1)); q = lathe(U, m, 6, False, True); q.m = [m if i // sides(6, 6) < 2 else skin_ for i in range(len(q.f))]; return q
    q = straight_sleeve(r0, r1, m, m.mix(BLACK, 0.6), None, 13, 0.7, 11, 16.6).tone(lambda x, y, z: 0.90 + 0.22 * noise(x, y, z, 2.6, 3))
    roll = lambda x, r, w: hoop((x, 0, 0.25), (1, 0, 0.03), r, w, cuff, 16, 7); q.add(roll(16.3, r1 * 0.98, 0.95), roll(17.3, r1 * 0.84, 0.72))
    k = [(13.5, 2.5), (17, 2.85), (19, 2.75), (21.5, 2.25), (24.4, 1.75)]; fa = lathe(k, skin_, 13, False, True); fa.tone(lambda x, y, z: 1 + (toward(skin_, RED, 1) - 1) * 0.75 * ss(0.45, 0.62, noise(x, y, z, 1.9, 6) + 0.10 * ss(19, 24, x))); q.add(fa)
    if wrap is not None:  # linen, wound round it
        for i in range(5): x = 18.6 + 1.05 * i; q.add(hoop((x, 0, 0), (1, 0.12 * (-1) ** i, 0.10), float(np.interp(x, *zip(*k))) + 0.12, 0.62, on(wrap, 0.3), 14, 5, 0.5))
    elif bracer is not None:
        q.add(lathe([(18.3, 2.75), (18.5, 3.25), (22.4, 2.65), (22.7, 2.15)], on(bracer, 0.3), 14, False, False).tone(lambda x, y, z: 0.9 + 0.25 * noise(x, y, z, 1.4, 2)))
        for x, r in ((19.3, 3.15), (21.6, 2.80)): q.add(hoop((x, 0, 0), (1, 0, 0), r, 0.30, on(bracer.mix(BLACK, 0.45), 0.6), 14, 4)); q.add(stud((x, 0, r + 0.1), (0, 0, 1), 0.55, STEEL, 0.9, up=(1, 0, 0)))
    return q


def mitt(grip=1.0, m=PALM, s=1.0, nail=None):
    """A butcher's thick left hand from the wrist along x, palm down: closed round a rod along y (1) or half open."""
    if far(): return hand(grip, m, s * 1.15)
    q = Part().add(ball((1.5, 0, 0), (2.7, 2.6, 1.55), m, 12, 7), tube([(-3.6, 0, 0), (-0.4, 0, 0)], [1.7, 1.75], m, 9))
    for i, y in enumerate((-2.0, -0.68, 0.68, 1.95)):
        L = (1.9, 2.2, 2.1, 1.7)[i]; a = 0.10 + 0.75 * grip; at = np.array([3.0, y, 0.35]); P = [at]; sp = y * 0.07 * (1 - grip)
        for j in range(3): at = at + np.array([math.cos(a), sp, -math.sin(a)]) * L * (1, 0.8, 0.7)[j]; P.append(at); a += 0.30 + 1.0 * grip
        k = R_(9, 5); u = np.linspace(0, 1, k); q.add(tube(smooth_path(P, k), np.interp(u, [0, 0.33, 0.5, 0.66, 0.92, 1], [0.86, 0.90, 0.80, 0.84, 0.70, 0.35]), m, 7, up=(0, 1, 0)))
        if best(): d = unit(P[3] - P[2]); q.add(ball(P[3] - d * 0.25 + np.cross(d, (0, 1, 0)) * -0.62, (0.5, 0.42, 0.22), on(nail or m.mix(WHITE, 0.35), 0.5), 7, 4))
    t0 = np.array([0.6, 2.0, -0.3]); q.add(tube(smooth_path([t0, t0 + (1.6, 1.3 - 0.4 * grip, -0.8), t0 + (3.0, 0.9 - 1.1 * grip, -1.8 - 0.6 * grip)], 6), [1.0, 0.98, 0.92, 0.82, 0.70, 0.35], m, 7)); return q.scale(s)


def fists(m=PALM, s=1.08):
    """Both hands: closed round a rod, and open; not clean."""
    red = lambda q: q.tone(lambda x, y, z: 1 + (toward(m, RED, 1) - 1) * 0.6 * ss(0.52, 0.68, noise(x, y, z, 1.9, 8) + 0.10 * ss(2, 7, x))); return dict(grip=red(mitt(1.0, m, s)), open=red(mitt(0.30, m, s)))


def sausages(P, r=1.05, m=Mat(0.70, 0.27, 0.24, 0.8), bias=2.0):
    """A string of them along a line."""
    P = np.asarray(P, float); q = Part()
    for i in range(len(P) - 1):
        d = P[i + 1] - P[i]; L = np.linalg.norm(d); u = np.linspace(0, 1, R_(8, 4)); q.add(tube([P[i] + d * v - np.array([0, 0, 0.55 * math.sin(pi * v)]) for v in u], r * np.maximum(0.16, np.sin(pi * np.clip(u, 0.03, 0.97)) ** 0.45), on(m, bias), 7, up=(1, 0, 0.2)).tone(lambda x, y, z: 0.92 + 0.2 * noise(x, y, z, 0.8, 1)))
        if best(): q.add(ball(P[i + 1], 0.32, on(THREAD, bias), 6, 4))
    return q


def slab(X, top, bot, t, m, edge, grind=2.6, low=0.0):
    """A blade standing in xz, its flat across y: at each of X its back's height and its edge's; ground to a line."""
    P = []; n = len(X)
    for x, a, b in zip(X, top, bot): g = min(a - 0.2, b + grind); P += [(x, t, a - 0.3), (x, t, g), (x, low, b), (x, -t, g), (x, -t, a - 0.3), (x, 0, a)]
    f, mm = [], []
    for i in range(n - 1):
        for j in range(6): f.append((i * 6 + j, i * 6 + (j + 1) % 6, (i + 1) * 6 + (j + 1) % 6, (i + 1) * 6 + j)); mm.append(edge if j in (1, 2) else m)
    f += [tuple(range(6)), tuple((n - 1) * 6 + j for j in range(6))]; mm += [m, m]; q = Part(P, f, mm); mid = [np.array([x, 0, (a + b) / 2]) for x, a, b in zip(X, top, bot)]
    ends = f[-2:]; q.f, q.m = f[:-2], mm[:-2]; orient(q, lambda c: (0, c[1], 0.02 * (c[2] - np.interp(c[0], X, [k[2] for k in mid])) if abs(c[1]) > 0.02 else c[2] - np.interp(c[0], X, [k[2] for k in mid]))); caps = [orient(Part(q.v.copy(), [e], [m]), lambda c, s=s: (s, 0, 0)) for e, s in zip(ends, (-1, 1))]; return q.add(*caps)


def smear(x0, x1, z0, tall, side, t, seed, m=RED, bias=0.8):
    """Blood on a blade's flat, from its edge up."""
    n = R_(12, 5); u = np.linspace(0, 1, n); y = side * t; lo = [(x0 + (x1 - x0) * v, y, z0(x0 + (x1 - x0) * v)) for v in u]; hi = [(x, y, z + tall * (0.25 + 0.75 * rnd(i, seed)) * math.sin(pi * min(1, 0.12 + 0.9 * v)) ** 0.6) for i, (v, (x, y, z)) in enumerate(zip(u, lo))]
    return orient(Part(lo + hi, [(i, i + 1, n + i + 1, n + i) for i in range(n - 1)], on(m, bias, stain=True)), lambda c: (0, side, 0))


def cleaver():
    """Along x, held at 0, its edge to -z: a great nicked blade with a hole in its corner, bloody; a grip bound in hide, a tooth on a thong."""
    X = np.array([7.0, 8.2, 11.0, 14.0, 15.0, 15.8, 19.0, 22.0, 22.7, 23.5, 26.0, 27.6, 28.2]) if fine() else np.array([7.0, 16.0, 28.0]); top = np.interp(X, [7, 9, 25.5, 27.4, 28.2], [2.6, 3.7, 4.4, 3.2, 1.6]); base = lambda x: np.interp(x, [7, 8.2, 14, 20, 25, 28.2], [-9.0, -10.4, -11.4, -11.6, -11.1, -9.4]); bot = base(X)
    if fine(): bot[4] += 1.3; bot[8] += 0.9
    q = slab(X, top, bot, 0.85, STEEL, STEELLT); q.tone(lambda x, y, z: (0.88 + 0.22 * noise(x * 0.5, y, z * 2.0, 2.4, 4)) * (1 - 0.18 * ss(12, 7, x)))
    for sd in (-1, 1): q.add(smear(13.0, 28.0, lambda x: float(base(x)) + 0.7, 7.5, sd, 0.95 if fine() else 1.0, 3 + sd))
    if fine():
        for sd in (-1, 1): q.add(orient(Part([(24.6 + 1.25 * math.cos(a), sd * 0.9, 1.0 + 1.25 * math.sin(a)) for a in np.arange(12) * tau / 12], [tuple(range(12))], on(DARK, 0.8)), lambda c, sd=sd: (0, sd, 0)), hoop((24.6, sd * 0.85, 1.0), (0, 1, 0), 1.35, 0.22, on(STEELLT, 0.9), 14, 4))
        q.add(tube([(8.0, 0, 3.9), (25.3, 0, 4.7)], 0.62, STEELDK, 6), lathe([(4.6, 1.6), (5.2, 2.2), (6.9, 2.2), (7.6, 1.7)], STEELDK, 10).scale(1, 0.8, 1.2))
        for x in np.arange(-4.2, 4.4, 1.35): q.add(hoop((x, 0, 0), (1, 0, 0.16), 1.5, 0.55, on(HIDE, 0.3), 11, 5))
        q.add(bone((-9.2, 0, 0), (-4.6, 0, 0), 1.5, IVORY, 9, 1.35, (0, 1, 0)), tube([(-8.2, 0.6, 0), (-9.4, 1.6, -1.6), (-9.2, 1.2, -3.6)], 0.22, HIDE, 4, up=(0, 1, 0)), tooth((-9.2, 1.2, -3.4), (-8.4, 1.2, -6.8), 0.85, (-1, 0, 0), n=6))
    q.add(tube([(-5.5, 0, 0), (6.0, 0, 0)], 1.45, HIDE.mix(BLACK, 0.3), 8, up=(0, 1, 0)))
    return q


BUTCHER = Mat(0.43, 0.29, 0.24, 0.1); BEARER = Mat(0.37, 0.29, 0.25, 0.1); THROWER = Mat(0.35, 0.24, 0.23, 0.1); PRIEST = Mat(0.42, 0.16, 0.20, 0.12)
def hem_(m): return Mat(0.50, 0.07, 0.11).mix(m, 0.30, gloss=0.2)


def dressed(m, stains, seed=1.0, gear=None, prof=GOWN, **kw):
    """The robe with its apron and its belt, sharing how they hang."""
    q = gown(m, hem_(m), prof, seed=seed + 1.1); p = smock(q.tree0, stains, seed=seed, **kw); W = Part().add(q, p).tree(); q.add(p, belt(W, 20.8))
    if gear is not None and fine(): q.add(gear(W))
    return (q, hang(27.0, 1.0))


def butcher():
    """The Larder's knife hand: a string of sausages and two knives at its belt, a great cleaver."""
    def gear(W):
        q = Part(); P = [spot(W, a, z, 1.0)[0] for a, z in ((0.62, 20.0), (0.80, 16.0), (1.02, 13.2), (1.32, 13.0), (1.60, 15.8), (1.80, 19.8))]; q.add(sausages(P, 1.15))
        for a, l in ((-1.05, 7.0), (-1.32, 5.6)):  # knives in their sheaths
            at, nor = spot(W, a, 20.6, 1.1); d = np.array([0.10, 0, -1.0]); k = Part().add(lathe([(-3.6, 0.5), (-3.2, 0.95), (-0.4, 0.75)], on(HIDE.mix(BLACK, 0.35), 2.2), 7), box((0, 0, 0), (0.3, 1.2, 0.45), on(STEEL, 2.3)), plate([(-1.1, 0.1), (1.1, 0.1), (0.95, l * 0.75), (0, l)], 0.8, on(HIDE, 2.1), 0.2).turn('y', pi / 2)); q.add(k.aim(at, d, nor))
        return q
    r = dressed(BUTCHER, ((2.6, 13.0, 2.6, 4.0, 0.1), (-2.8, 7.2, 1.9, 2.0, 0.35), (-1.9, 25.4, 1.5, 3.0, 0.0), (1.4, 29.6, 0.8, 1.4, 0.2)), 1.0, gear)
    face = boneface(cracks=(((1.6, 5.0), (2.0, 3.9), (1.5, 3.2), (2.1, 2.4)),), blood=0.55, seed=2.0)
    return dict(robe=r, mantle=(cape(COWL.mix(WHITE, 0.05), HIDE), hang(33.0, 24.0)), hood=masked(COWL, HIDE, face), sleeve=(limb(BUTCHER, BUTCHER.mix(WHITE, 0.12)), past_elbow()), cleaver=cleaver(), **fists())


MEAT = Mat(0.76, 0.22, 0.29, 0.6); FAT = Mat(0.95, 0.78, 0.69, 0.35)

def carcass():
    """A side of meat, standing across x: the haunch to y, its shank bone past it; ribs across its face, the split spine along its top, twine round it."""
    prof = [(-27.5, 2.6, -1.0, 8.2), (-26.0, 3.9, -1.0, 10.6), (-22.0, 4.7, -0.9, 12.4), (-15.0, 4.9, -0.4, 13.2), (-8.0, 4.9, 0.0, 13.7), (-1.0, 5.2, 0.4, 14.6), (6.0, 6.0, 0.9, 15.6), (13.0, 6.7, 1.3, 15.2), (19.0, 6.3, 1.8, 12.8), (24.0, 5.0, 2.6, 9.4), (28.0, 3.8, 3.5, 6.0), (31.5, 3.0, 4.3, 4.2), (34.0, 2.6, 4.8, 3.5)]
    n = sides(34, 10); Y = np.linspace(prof[0][0], prof[-1][0], R_(34, 7)) if fine() else np.array([-27.5, -20, -8, 6, 14, 22, 29, 34]); at = lambda y, j: float(np.interp(y, [q[0] for q in prof], [q[j] for q in prof])); g = []
    for y in Y:
        t, m0, h = at(y, 1), at(y, 2), at(y, 3); row = []
        for a in np.arange(n) * tau / n: c, d = math.cos(a), math.sin(a); row.append((t * np.sign(c) * abs(c) ** 0.8 * (0.86 if c > 0 and y < 4 else 1), y, m0 + h * np.sign(d) * abs(d) ** 0.9))
        g.append(np.array(row))
    q = skin_(g, MEAT, True, True); orient(q, lambda c: (c[0], 0 if -27 < c[1] < 33.5 else c[1] * 9, c[2] - at(c[1], 2))); t = q.own(); ribs = [-23.0 + 4.6 * i for i in range(6)]
    if not far():
        for i, (x, y, z) in enumerate(q.v):
            h = (z - at(y, 2)) / at(y, 3); fat = max(ss(0.72, 0.94, h + 0.07 * math.sin(y * 0.8)), ss(-0.88, -0.99, h) * 0.8, (0.15 + 0.6 * ss(0.42, 0.62, noise(x, y, z, 6.5, 8))) * ss(0.0, -3.0, x)); streak = 0.45 * ss(0.50, 0.85, noise(x, y, z, 5.0, 3)) * (y > 2); hollow = (0.45 * ss(3.6, 1.6, min(abs(y - 0.13 * z - k - 2.3) for k in ribs)) if y < 3 and x > 0 and abs(h) < 0.72 else 0.0)
            t[i, :3] *= (1 + (toward(MEAT, FAT, 1) - 1) * max(fat, streak)) * (1 - hollow) * (0.92 + 0.14 * noise(x, y, z, 4.0, 5))
    else: q.paint(lambda c, w: FAT if c[2] > 11 else w)
    T = q.tree(); f = lambda y, z, o=0.0: ahead(T, y, z, o)[0]
    for i, y in enumerate(ribs if not far() else ribs[::2]):  # its ribs
        h = 10.4 - 0.55 * abs(i * (1 if not far() else 2) - 3); Z = np.linspace(h + 0.4, -h, R_(11, 4)); q.add(tube([f(y + 0.13 * z + 0.9 * (1 - (z / h) ** 2), z, 0.10 - 1.0 * (abs(z) > h - 0.01)) for z in Z], np.interp(np.linspace(0, 1, len(Z)), [0, 0.1, 0.85, 1], [0.7, 1.35, 1.15, 0.5]) * (1.5 if far() else 1), on(IVORY, 0.8), 7, up=(0, 1, 0), flat=0.9).tone(lambda x, y, z: 1.0 - 0.14 * ss(4, 11, abs(z))))
    if fine():
        fz = lambda y, k: at(y, 2) + at(y, 3) * k; u = np.linspace(0, 1, R_(22, 6)); q.add(*[tube([f(a + (b - a) * v, fz(a + (b - a) * v, k + 0.09 * math.sin(4.0 * v + 9 * k)), 0.12) for v in u], 0.62 * w * np.sin(np.clip(pi * u, 0.10, pi - 0.10)) ** 0.7, on(FAT.mix(MEAT, 0.12), 0.7, stain=True), 6, up=(1, 0, 0), flat=0.7) for a, b, k, w in ((4.6, 13.0, 0.46, 0.60), (6.4, 21.0, 0.20, 0.75), (4.4, 14.0, -0.04, 0.50), (10.5, 25.5, -0.18, 0.65), (4.4, 18.0, -0.42, 0.70), (17.0, 27.5, 0.36, 0.55), (8.0, 15.5, -0.70, 0.50), (19.5, 27.0, -0.50, 0.45))])  # marbling
        for i in range(8):  # the spine, sawn down its middle
            y = -25.0 + 4.1 * i; p = f(y, at(y, 2) + at(y, 3) * 0.86, 0.0); q.add(box((0, 0, 0), (1.5, 1.65, 1.35), on(IVORY, 0.9), 0.5).turn('y', -0.35).move(*p), ball(p + (1.2, 0, 0.5), (0.5, 0.75, 0.55), on(RED.mix(DARK, 0.3), 1.6), 8, 5))
        for y, a in ((9.5, 0.10), (15.5, -0.06), (21.5, 0.08)):  # twine
            P = []; m0, h, th = at(y, 2), at(y, 3), at(y, 1)
            for b in np.arange(sides(30, 12)) * tau / sides(30, 12): d = np.array([math.cos(b) * 0.55, a * math.sin(b), math.sin(b)]); hit, nor = touch(T, np.array([0, y, m0]) + unit(d) * 60, (0, y, m0)); P.append(hit + nor * 0.12)
            q.add(tube(P, 0.36, on(THREAD.mix(WHITE, 0.25), 1.1), 5, closed=True, up=(0, 1, 0)))
        kn = f(15.4, 3.0, 0.4); q.add(ball(kn, (0.7, 0.9, 0.8), on(THREAD.mix(WHITE, 0.25), 1.5), 8, 5), tube([kn, kn + (0.9, 0.9, -1.8), kn + (0.5, 1.3, -4.2)], 0.28, on(THREAD.mix(WHITE, 0.25), 1.5), 4, up=(1, 0, 0)), tube([kn, kn + (0.9, -0.8, -1.4), kn + (0.5, -1.5, -3.0)], 0.28, on(THREAD.mix(WHITE, 0.25), 1.5), 4, up=(1, 0, 0)))
        q.add(lathe([(0, 2.0), (0.6, 1.9), (0.65, 1.1), (0.2, 1.0)], on(IVORY, 0.5), 12, False, True).aim((0, -27.4, -1.0), (0, -1, 0)))  # a sawn bone in its cut end
    b = (0, 33.0, 4.7); e = (0, 41.0, 6.4)  # the shank: a joint of two knuckles
    q.add(tube([b, ((b[0] + e[0]) / 2, 36.5, 5.4), e], [2.2, 1.7, 2.0], IVORY, 9, up=(1, 0, 0)), *[ball(np.array(e) + (0.0, 1.0, 1.75 * k), (2.3, 2.3, 2.2), IVORY, 11, 7) for k in (-1, 1)]); q.add(tube([(0, -27, -2.0), (0, -33.5, -3.2)], [1.9, 1.5], IVORY, 8, up=(1, 0, 0)), ball((0, -34.0, -3.3), (2.0, 1.8, 2.2), IVORY, 9, 6))
    q.slab = T; return q


def tear(T, y0, seed):
    """A gash down the slab, its lips raw, bleeding."""
    n = R_(12, 4); u = np.linspace(0, 1, n); L, W = [], []; Z = 12.0 - 21.0 * u; c = [(y0 - 6.0 * v + 1.1 * (rnd(i, seed) - 0.5) * (0 < i < n - 1), z) for i, (v, z) in enumerate(zip(u, Z))]; w = 2.3 * np.sin(pi * np.clip(u, 0.02, 0.98)) ** 0.7 * np.array([0.75 + 0.5 * rnd(i, seed + 1) for i in range(n)])
    f = lambda y, z, o: ahead(T, y, float(np.clip(z, -10.5, 13)), o)[0]; A, B, C = [[f(y + k * e, z, o) for (y, z), e in zip(c, w)] for k, o in ((-1, 0.25), (0, 0.12), (1, 0.25))]
    q = orient(Part(A + B + C, [(j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i) for j in (0, 1) for i in range(n - 1)], on(DARK, 2.0)), lambda c: (1, 0, 0))
    if not far():
        q.add(*[tube(P, 0.55 * np.maximum(0.2, np.sin(pi * np.clip(u, 0, 1)) ** 0.5), on(RED, 2.3), 5, up=(1, 0, 0)) for P in (A, C)])
        for i in ((n // 3, 0.9), (2 * n // 3, -0.6)): p = np.array(C[i[0]] if i[1] > 0 else A[i[0]]); q.add(tube([p, p + (0.35, 0.1, -2.0), p + (0.2, 0, -4.2)], [0.5, 0.36, 0.55], on(RED, 2.4), 5, up=(1, 0, 0)))
    return q


def carcassbearer():
    """A porter behind a side of meat: broad, in a stained apron tied with rope, its mask split across; the gashes the slab takes as it wears."""
    def gear(W):
        q = Part(); at, nor = spot(W, -0.95, 20.4, 1.0); d = np.array([0.12, -0.05, -1.0])  # a steel to whet on
        return q.add(Part().add(tube([(0.4, 0, 0), (9.0, 0, 0)], [0.55, 0.42], on(STEEL, 2.2), 6), lathe([(-3.6, 0.7), (-3.0, 1.1), (0.2, 0.85), (0.5, 1.2), (0.8, 0.6)], on(HIDE, 2.2), 8)).aim(at, d, nor))
    prof = [(q[0], q[1], q[2] * 1.05, q[3] * 1.05, q[4]) for q in GOWN]; r = dressed(BEARER, ((-2.0, 27.0, 1.8, 3.4, 0.1), (3.0, 12.0, 2.4, 3.2, 0.2), (-3.4, 8.4, 1.5, 1.6, 0.4), (0.8, 6.4, 1.1, 0.8, 0.3)), 3.0, gear, prof)
    face = boneface(4.9, 5.9, brow=0.75, cracks=(((-3.6, 2.8), (-2.2, 1.6), (-0.8, 1.9), (0.4, 0.6), (1.6, -0.8), (2.6, -2.2)), ((3.4, 3.4), (2.6, 2.8), (2.2, 3.6))), blood=0.35, seed=5.0, grin=2.6)
    c = carcass(); q = dict(robe=r, mantle=(cape(COWL.mix(BEARER, 0.35), HIDE, [(a, b, x * 1.06, y * 1.06, o) for a, b, x, y, o in CAPE], seed=6.2), hang(33.0, 24.0)), hood=masked(COWL, HIDE.mix(BLACK, 0.2), face, ((-5.2, 0, 4.4), (-8.2, 0, 8.6), (-11.8, 0, 12.0), (-15.8, 0, 13.0))), sleeve=(limb(BEARER, BEARER.mix(WHITE, 0.12), r0=4.6, r1=3.8, wrap=Mat(0.80, 0.74, 0.64, 0.1)), past_elbow()), meat=c, **fists(s=1.14))
    for i in range(3): q['tear%d' % i] = tear(c.slab, 15.0 - 14.0 * i, 2.0 + i)
    return q


def meathook(bloody=True):
    """From its eye at 0: a shank along x, 7 long, then round to y and back to a ground point."""
    a = np.linspace(-pi / 2, 2.35, R_(17, 6)); P = np.vstack([[(1.6, 0, 0), (4.0, 0, 0)], np.stack([7.0 + 5.0 * np.cos(a), 5.0 + 5.0 * np.sin(a), 0 * a], 1)]); k = len(P); u = np.linspace(0, 1, k); q = tube(P, 1.55 * np.interp(u, [0, 0.55, 0.85, 1], [0.95, 1.05, 0.75, 0.04]), STEEL, 8, up=(0, 0, 1)).tone(lambda x, y, z: 0.88 + 0.2 * noise(x, y, z, 1.6, 4))
    if fine():
        q.add(hoop((0.2, 0, 0), (0, 0, 1), 1.9, 0.62, STEEL, 14, 6), tube(P[-R_(6, 3):] + (0, 0, 0), 1.62 * np.interp(np.linspace(0.72, 1, R_(6, 3)), [0.72, 0.85, 1], [0.93, 0.80, 0.05]), on(RED, 0.4), 8, up=(0, 0, 1)), ferrule((3.0, 0, 0), (1, 0, 0), 1.5, 1.0, STEELDK))
        if bloody: q.add(tube([(3.5, 9.6, 0), (3.2, 9.0, 0.2), (2.6, 9.9, -1.6), (2.7, 9.8, -3.4)], [0.5, 0.6, 0.4, 0.55], on(RED, 0.8), 5, up=(1, 0, 0)))
    return q


def hookthrower():
    """The fisher: a chain slung across it, spare hooks at its belt, one swinging."""
    def gear(W):
        q = Part(); S = W  # the spare chain, shoulder to hip
        q.add(chain_along([spot(S, a, z, 1.1)[0] for a, z in ((-1.15, 33.6), (-0.72, 31.4), (-0.36, 28.6), (0.02, 25.8), (0.45, 23.2), (0.9, 20.8), (1.35, 19.0))], 1.95, 1.3, 0.5, STEEL, 2.3, STEELDK, (1, 0, 0.1)))
        for a, sc in ((-0.72, 0.62), (-1.10, 0.55)): at, nor = spot(W, a, 19.6, 1.3); q.add(meathook(False).scale(sc).paint(lambda c, w: w.but(bias=w.bias + 2.2)).aim(at, (0.05, 0, -1), nor))
        return q
    r = dressed(THROWER, ((2.4, 10.4, 2.0, 3.0, 0.15), (-2.6, 14.6, 1.3, 2.4, 0.1), (-3.2, 6.2, 1.6, 1.0, 0.4)), 5.0, gear, wide=0.70)
    face = boneface(4.4, 6.2, tilt=0.42, eye=(1.9, 0.85, 1.15, 1.5), cracks=(((-0.6, 5.4), (-1.2, 4.2), (-1.0, 3.2), (-2.0, 2.4)), ((2.0, -1.4), (2.6, -2.6), (2.4, -4.0)), ((2.7, -1.3), (3.2, -2.4), (3.0, -3.6))), blood=0.25, seed=8.0)
    l = link(3.0, 1.95, 0.66, STEEL, 14) if not far() else tube([(-3.2, 0, 0), (3.2, 0, 0)], 1.0, STEEL, 4, least=3)
    return dict(robe=r, mantle=(cape(COWL.mix(THROWER, 0.3), HIDE, seed=8.1, tear=0.34, teeth=8), hang(33.0, 24.0)), hood=masked(COWL, HIDE.mix(STEELDK, 0.2), face, ((-5.0, 0, 5.4), (-6.8, 0, 11.0), (-8.6, 0, 16.4), (-10.4, 0, 20.6))), sleeve=(limb(THROWER, THROWER.mix(WHITE, 0.12), r0=4.0, r1=3.3), past_elbow()), link=l, hook=meathook(), **fists())


LIPS = Mat(0.86, 0.40, 0.46, 0.75); GLOW = lit(1.0, 0.35, 0.42)

def mawpriest():
    """The Devourer's own: a maw stands open in its robe, a ruff of great teeth round its neck, hands of bone."""
    deep = PRIEST.mix(BLACK, 0.42); g = gown(PRIEST, hem_(PRIEST), [(q[0], q[1], q[2], q[3], q[4]) for q in GOWN], 0.22, 7.0, 12, 0.07); T = g.tree0; q = Part()
    if fine():
        for s in (-1, 1):  # bands down its front, sewn with teeth
            P = [spot(T, s * a, z, 0.35)[0] for z, a in ((33.0, 0.50), (29.0, 0.66), (24.0, 0.86), (17.0, 0.95), (10.0, 0.84), (3.4, 0.74))]; P = smooth_path(P, R_(15, 7)); q.add(tube(P, 0.95, on(deep, 1.0), 6, up=(1, 0, 0), flat=0.45), tube(P + (0.35, 0, 0), 0.26, on(IVORY.mix(LIPS, 0.2), 1.4), 4))
            for p in P[2:-1:2] if best() else (): n_ = np.array([0.95, s * 0.25, 0.1]); q.add(tooth(p + n_ * 0.3 + (0, 0, 0.7), p + n_ * 0.9 + (0, 0, -1.5), 0.55, n_, n=5).paint(lambda c, w: w.but(bias=1.9, ink=False)))
    g.add(q)
    # the maw, half open: its weight how far its lips part, more to the middle
    W0, H0, zc = 3.3, 11.2, 16.0; m = Part(); w = lambda v: math.sqrt(max(0.0, 1 - v * v)); X = lambda y, z: ahead(T, y, z)[0][0]
    k = R_(19, 5); V = np.linspace(-1, 1, k)
    for s in (-1, 1):
        P = [np.array([X(s * (W0 * w(v) + 0.9), zc + v * H0) + 1.0 * w(v) + 0.2, s * (W0 * w(v) + 0.15 + 0.75 * w(v) ** 0.5), zc + v * H0]) for v in V]; wt = np.array([w(v) for v in V]); nn = sides(9, 5); m.add(tube(P, 0.95 + 1.2 * wt, on(LIPS, 1.6), 9, up=(1, 0, 0), least=5).rig(np.repeat(wt, nn)).tone(lambda x, y, z: 0.94 + 0.10 * math.sin(z * 2.3)))
        if fine(): P2 = [p + (0.9 * a, -s * 1.1 * a, 0) for p, a in zip(P, wt)]; m.add(tube(P2, 0.35 + 0.55 * wt, on(GUM, 1.9), 7, up=(1, 0, 0)).rig(np.repeat(wt, sides(7, 4))))
        A = [np.array([p[0] - 0.3, 0.0, p[2]]) for p in P]; f = orient(Part(A + P, [(i, i + 1, k + i + 1, k + i) for i in range(k - 1)], on(MAW, 1.2)), lambda c: (1, 0, 0)); f.rig(np.r_[np.zeros(k), wt]); m.add(f)
        for i, v in enumerate(np.linspace(-0.76, 0.76, 7 if fine() else 4)):  # its teeth, meeting
            v += 0.055 * s; y = W0 * w(v) + 0.5; z = zc + v * H0; x = X(s * y, z) + 1.6; l = (0.98 if (i + (s > 0)) % 2 else 0.72) * w(v); m.add(tooth((x, s * y, z), (x + 1.1, s * y * (1 - l), z - 0.5 * v), 0.92 * (1.4 if far() else 1), (1, 0, 0), IVORY, 6, w(v), 0.16).paint(lambda c, w: w.but(bias=2.6, ink=False)))
    if not far():  # its throat, that burns; a tongue, lolling
        x = X(0, zc)
        for a, b, c, l in ((0.55, 2.9, 9.4, (0.27, 0.02, 0.05)), (0.75, 1.9, 6.6, (0.42, 0.04, 0.08)), (0.95, 1.0, 3.9, (0.62, 0.10, 0.13))): m.add(orient(Part([(x + a, b * math.cos(t), zc + 0.6 + c * math.sin(t)) for t in np.arange(R_(24, 10)) * tau / R_(24, 10)], [tuple(range(R_(24, 10)))], lit(*l, bias=1.4 + a)), lambda c: (1, 0, 0)).rig(0.0))
        m.add(tube(smooth_path([(x + 0.4, 0, 9.0), (x + 1.5, 0.2, 10.6), (x + 2.9, 0.5, 9.6), (x + 3.7, 0.8, 7.2), (x + 3.6, 1.0, 4.9)], R_(15, 6)), 1.5 * np.interp(np.linspace(0, 1, R_(15, 6)), [0, 0.3, 0.8, 1], [0.8, 1.0, 0.85, 0.3]), on(TONGUE, 3.4), 9, up=(1, 0, 0.3), flat=0.5).tone(lambda x, y, z: 0.86 + 0.16 * ss(0.0, 0.5, abs(y - 0.6))).rig(0.0))
    # the ruff: a jaw's worth of teeth, gums and all, on its shoulders
    c = Part(); n = 9
    for i in range(n):
        a = 0.80 + i * (tau - 1.60) / (n - 1); d = np.array([math.cos(a), math.sin(a), 0]); L = 1.0 + 0.16 * math.cos(2 * a) + 0.10 * (i % 2); root = d * 6.6 + (-0.4, 0, 33.6); tip = d * (15.4 * (0.92 + 0.08 * L)) + (-0.6, 0, 42.4 + 2.8 * (L - 0.9) * 2); c.add(tooth(root, tip, 1.95, d, IVORY, 9, bow=0.16, light=1.05).tone(lambda x, y, z: 1 + (toward(IVORY, Mat(0.80, 0.62, 0.42), 1) - 1) * 0.8 * ss(37.5, 34.0, z)), ball(root + d * 0.9 + (0, 0, 1.1), (2.7, 2.7, 1.9), on(GUM, 0.4), 12, 7) if not far() else Part())
        if best() and i < n - 1: b = a + (tau - 1.60) / (n - 1) / 2; d = np.array([math.cos(b), math.sin(b), 0]); c.add(tooth(d * 7.6 + (-0.4, 0, 33.8), d * 12.0 + (-0.4, 0, 38.6), 1.15, d, IVORY, 6, bow=0.16))
    face = boneface(4.4, 6.5, tilt=0.55, eye=(1.95, 0.7, 1.35, 1.25), glint=GLOW, cracks=(((0, 6.0), (0.2, 4.6), (-0.1, 3.4)), ((-2.6, 4.6), (-2.2, 3.4)), ((2.6, 4.6), (2.2, 3.4))), blood=0.0, seed=11.0, thread=Mat(0.55, 0.08, 0.14))
    if best(): F = face.tree(); face.add(*[tube([ahead(F, y, z, 0.05)[0] for y, z in l], [0.42, 0.36, 0.12], on(RED, 1.2), 5, up=(1, 0, 0), flat=0.4) for l in (((-1.95, -0.9), (-2.05, -2.4), (-1.9, -4.2)), ((1.95, -0.9), (2.05, -2.0), (1.95, -3.4)), ((0, 5.2), (0, 3.6), (0, 2.0)))])  # weeping blood
    return dict(robe=(g, hang(27.0, 1.0)), maw=m, mantle=(cape(deep, LIPS.mix(PRIEST, 0.65), seed=9.3, tear=0.36), hang(33.0, 24.0)), ruff=c, hood=masked(PRIEST.mix(BLACK, 0.40), LIPS.mix(PRIEST, 0.55), face, ((-5.4, 0, 5.0), (-7.6, 0, 10.4), (-10.4, 0, 15.6), (-14.4, 0, 19.2))), sleeve=(gownsleeve(PRIEST, LIPS.mix(PRIEST, 0.6)), past_elbow()), open=hand(0.12, IVORY, 1.12, BONEDK, 1.1))


def gownsleeve(m, trim): return arm(m, trim, 3.9, 4.8, m.mix(BLACK, 0.7), 3.6).tone(lambda x, y, z: 0.90 + 0.2 * noise(x, y, z, 2.6, 3))


MORSEL = Mat(0.88, 0.50, 0.35, 0.45)

def morsel():
    """A joint of roast on its bone, round its middle, its bone to x: crisped brown, scored across, tied with twine, its fat run and set."""
    prof = [(-17.0, 3.0), (-15.6, 8.0), (-12.0, 11.8), (-6.0, 13.8), (1.0, 13.4), (7.0, 10.6), (11.5, 6.6), (14.0, 3.6)]; crisp = Mat(0.56, 0.24, 0.13); gold = Mat(0.96, 0.60, 0.38); u = np.linspace(0, 1, R_(24, 6)); w = np.linspace(0, 1, 8)
    q = lathe(list(zip(np.interp(u, w, [p[0] for p in prof]), np.interp(u, w, [p[1] for p in prof]))), MORSEL, 34, True, True).warp(lambda x, y, z: (x, y * 1.02 * (1 + 0.03 * math.sin(x * 0.9 + z * 0.3)), z * 0.94))
    q.tone(lambda x, y, z: (1 + (toward(MORSEL, gold, 1) - 1) * ss(3, 12, z)) * (1 + (toward(MORSEL, crisp, 1) - 1) * np.clip(0.75 * ss(3, -10, z + 3 * (noise(x, y, z, 5, 1) - 0.5)) + 0.6 * ss(8.5, 12.5, x) + 0.7 * ss(-12, -16, x) + 0.45 * ss(0.60, 0.80, noise(x, y, z, 4.0, 3)), 0, 1)))
    T = q.tree(); at = lambda x, b, o: (lambda h: h[0] + h[1] * o)(touch(T, np.array([x, math.cos(b) * 40, math.sin(b) * 40]), (x, 0, 0)))
    if fine():
        n = sides(40, 16)
        for x0 in (-10.6, -4.2, 2.6): q.add(tube([at(x0, b, 0.05) for b in np.arange(n) * tau / n], 0.46, on(THREAD.mix(WHITE, 0.3), 1.0), 6, closed=True, up=(1, 0, 0)))
        q.add(tube([at(x, pi / 2 + 0.04 * math.sin(x), 0.1) for x in np.linspace(-15, 8, R_(18, 8))], 0.40, on(THREAD.mix(WHITE, 0.3), 0.9), 6, up=(0, 0, 1)), *[ball(at(x0, pi / 2 + 0.04 * math.sin(x0), 0.4), (0.9, 0.9, 0.7), on(THREAD.mix(WHITE, 0.3), 1.4), 8, 5) for x0 in (-10.6, -4.2, 2.6)])
        for k in (-1, 1):  # scored, the cuts dark
            for x0 in (-13.0, -8.6, -4.2, 0.2): q.add(tube([at(x0 + 7.0 * v, pi / 2 + k * (0.18 + 0.95 * v), 0.0) for v in np.linspace(0, 1, R_(9, 5))], 0.42 * np.sin(np.linspace(0.12, pi - 0.12, R_(9, 5))), on(crisp.mix(BLACK, 0.35), 0.5), 5, up=(0, 0, 1)))
    q.add(tube([(9.0, 0, 0), (16.0, 0, 0.2), (24.0, 0, 0)], [2.9, 2.4, 2.7], IVORY, 12, up=(0, 1, 0)).tone(lambda x, y, z: 1 + (toward(IVORY, Mat(0.78, 0.55, 0.36), 1) - 1) * ss(17, 13, x)), *[ball((25.6, 2.7 * k, 0), (3.2, 3.1, 3.1), IVORY, 14, 9) for k in (-1, 1)])
    if fine(): q.add(hoop((13.2, 0, 0), (1, 0, 0), 3.1, 1.2, on(MORSEL.mix(crisp, 0.4), 0.2), 16, 7))
    return dict(meat=q)


ALL = dict(Gnawling=gnawling, Gulper=gulper, BileSpitter=bilespitter, Gutworm=gutworm, Butcher=butcher, CarcassBearer=carcassbearer, HookThrower=hookthrower, MawPriest=mawpriest, Morsel=morsel)
NEAR = dict(robe=['mantle'], mantle=['robe', 'hood'], hood=['mantle'])


def write(out, name):
    """Its groups at each fineness: a Part, or (a Part, its weight)."""
    m = Model()
    for li, k in enumerate(Model.LODS):
        Q.k = k
        for g, p in ALL[name]().items():
            p = p if isinstance(p, tuple) else (p, None)
            if k < 0.4: p[0].paint(lambda c, w: w.but(ink=False) if w.bias > 0.9 else w)  # (small: only its outside is edged)
            m.put(li, g, *p)
    m.save(out, near=lambda n: [o for o in NEAR.get(n, []) if o in m.groups], against=lambda n: [], free=list(m.groups), longest=(5.0, 9.0, 26.0), rays=48, reach=9.0, dark=0.6, angle=50)


if __name__ == '__main__':
    if os.environ.get('LEVEL'): Model.LODS = (float(os.environ['LEVEL']),)
    for name in sys.argv[2:] or ALL: write('%s/%s.bytes' % (sys.argv[1], name), name)

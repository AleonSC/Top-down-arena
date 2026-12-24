"""The Twin Reapers' cult in Blender, the Dusk and Dawn cult: eight figures in the Reapers' torn cloth, bone, gold and iron.
`Tools/Blender/build.sh cult [Acolyte ...]` writes Assets/Resources/Models/<Name>.bytes; posed by Game/Views/Models/CultBlender.cs.

All are made in Dusk's rose: the game turns a Dawn-sworn one's rose to blue (`BmModel.Dawn`), so keep every other colour off it (rose here:
more red than blue, more blue than green). Their sign is a group for each side, a crescent (`moon...`) and a rayed sun (`sun...`), drawn by oath.

Groups (the pose code places them):
  robe, mantle, shroud, tail, coat   cloth, where it stands; its weight is how far down it hangs (BmCloth)
  hood, head, chest ...              where they stand
  moon, sun; moonBrow, sunBrow       the sign on the chest; on the head
  sleeve                             along x from the shoulder, 24 long, its weight past the elbow (BmSleeve)
  grip, open                         left hands from the wrist along x: closed round a rod, or reaching
  what one of them holds             in its own frame, at its grip"""
from shapes import *
import reapers

ROSE = reapers.Twin(True)
CLOTH = Mat(0.50, 0.095, 0.27, 0.10); LIT = Mat(0.72, 0.17, 0.41, 0.12); DEEP = Mat(0.20, 0.035, 0.125, 0.08); PALE = Mat(1.0, 0.70, 0.84, 0.2); NEON = ROSE.neon; METAL = ROSE.metal; EDGE = ROSE.pale
INNER = NEON.mix(DEEP, 0.78, glow=True)  # the lit inside of their robes
WOOD = Mat(0.30, 0.19, 0.12, 0.25); WOODDK = Mat(0.17, 0.105, 0.08, 0.3); LEATHER = Mat(0.38, 0.235, 0.14, 0.25); ROPE = Mat(0.74, 0.60, 0.38, 0.1); WAX = Mat(0.95, 0.89, 0.74, 0.35)
CREAM = lit(1.0, 0.94, 0.76); AMBER = lit(1.0, 0.76, 0.30); STEEL = Mat(0.58, 0.63, 0.72, 0.95); SKIN = Mat(0.80, 0.74, 0.66, 0.15); EARTH = Mat(0.36, 0.27, 0.19, 0.05)

def best(): return Q.k > 0.8
def far(): return Q.k < 0.4  # (what a crowd is drawn at: about 600 triangles a figure)
def unit(v): v = np.asarray(v, float); return v / max(1e-9, np.linalg.norm(v))
def hang(top, foot): return lambda x, y, z: (top - z) / (top - foot)
def thin(path, r, m, n=6, steps=8, **kw):
    """A horn, claw or strand: to a point."""
    if far(): P = smooth_path(path, 3); return tube(P, r * np.array([1.0, 0.7, 0.05]), m, 3, True, False, up=np.eye(3)[int(np.argmin(np.abs(np.subtract(path[-1], path[0]))))], least=3)
    return claw(path, r, m, n=n, steps=steps)


# --- Cloth ----------------------------------------------------------------------------------------------------------------

def drape(prof, us, n, tear, seed, teeth, fold, whole=(0.3, 0.8), at=0.35, soft=5):
    """A sheet round the body: prof [(down 0..1, z, half depth, half width, how far ahead)], rows at `us` down it; torn except in front."""
    a = np.arange(n) * tau / n; k = [p[0] for p in prof]; folds = teeth if n > 2.2 * teeth else soft; fold = fold if n > 2.2 * teeth else fold * 0.8; g = []
    for u in us:
        zz, rx, ry, cx = (float(np.interp(u, k, [p[j] for p in prof])) for j in (1, 2, 3, 4)); row = []
        for j in range(n):
            b = abs(math.atan2(math.sin(a[j]), math.cos(a[j]))); h = tear * (tatter(j, n, 1.0, seed, teeth) if fine() else tatter(j, n, 0.8, seed, min(teeth, n // 2))) * ss(whole[0], whole[1], b)
            f = 1 + fold * math.sin(a[j] * folds + 1.3 * seed + 1.5 * u) * ss(0.1, 1, u) + 0.4 * fold * math.sin(a[j] * 4 + 2.4 * u + seed)
            row.append((cx + rx * f * math.cos(a[j]), ry * f * math.sin(a[j]), prof[0][1] + (zz - prof[0][1]) * (1 - h * ss(at, 1, u))))
        g.append(row)
    return np.array(g)


def rows(n, least=4, last=0.93):
    """Down a sheet: evenly, with one more close to its edge for the trim."""
    return [*np.linspace(0, last, R(n, least)), 1.0]


def skirted(g, m, trim, inner=INNER, cord=0.34, seams=None):
    """The sheet as cloth: its edge row dyed `trim`, a cord along it, its inside lit."""
    n = g.shape[1]; q = surf(g, m, 0.55, None if far() else inner, True, middle(g), wall=trim); k = n * (g.shape[0] - 2)
    for i in range(k, k + n): q.m[i] = trim
    if best() and cord: q.add(hem(np.concatenate([g, g[:, :1]], 1), cord, on(trim, 0.7), out=0.1))
    return q


def opened(g, m, trim, half=2, inner=DEEP, cord=0.4):
    """The same open in front, a cord round its edges."""
    n = g.shape[1]; j = [i % n for i in range(half, n - half + 1)]; g2 = g[:, j]; q = surf(g2, m, 0.6, None if far() else inner, False, middle(g), wall=trim, walls='sb')
    c = len(j) - 1; last = c * (g.shape[0] - 2)
    for i in range(last, last + c): q.m[i] = trim
    if fine() and cord:
        q.add(hem(g2, cord, on(trim, 0.8), out=0.12))
        for k in (0, -1): q.add(tube(g2[:, k], cord, on(trim, 0.8), 5))
    q.edge = g2; return q


def panel(tree, half, z0, z1, m, trim, off=0.6, point=2.2, mid=0.0, taper=0.0, bias=1.2, emb=None):
    """A band of cloth laid down a robe's front, edged, ending in a point."""
    n = R(9, 3); w = (-1, -0.8, 0, 0.8, 1) if fine() else (-1, 0, 1)
    g = [[mid + half * (1 - taper * v) * k, z0 + (z1 - z0) * v + point * abs(k) * (v == 1)] for v in np.linspace(0, 1, n) for k in w]; g = [g[i * len(w):(i + 1) * len(w)] for i in range(n)]
    p = cloth(tree, g, off, 0.5, on(m, bias))
    if fine():
        for i in range(n - 1): p.m[i * 4] = p.m[i * 4 + 3] = on(trim, bias + 0.3)
    return p


def rope(z, rx, ry, cx=0.0, r=0.75, m=ROPE, bias=1.4, turns=9):
    """A cord of two strands round the waist."""
    if far(): return skin([oval(cx, 0, z + h, rx + 0.7, ry + 0.7, 9) for h in (-0.9, 0.9)], on(m, bias), False, False)
    n = R(60, 24); t = np.arange(n) * tau / n; q = Part()
    for s in (0, pi): q.add(tube([(cx + (rx + 0.5 + r * 0.6 * math.cos(turns * a + s)) * math.cos(a), (ry + 0.5 + r * 0.6 * math.cos(turns * a + s)) * math.sin(a), z + r * 0.75 * math.sin(turns * a + s)) for a in t], r * 0.72, on(m, bias + (0.2 if s else 0)), 5, closed=True))
    return q


def rope_ends(at, long, m=ROPE, bias=1.8):
    """Its knot and two hanging ends, tasselled."""
    if far(): return Part()
    at = np.asarray(at, float); q = Part().add(ball(at, (1.4, 1.7, 1.5), on(m, bias), 8, 6))
    for y, l in ((-1.0, 1.0), (1.2, 0.78)):
        e = at + (0.9, y * 1.4, -long * l); q.add(tube([at, at + (0.7, y * 0.8, -long * l * 0.4), e], 0.5, on(m, bias), 5, up=(1, 0, 0)), lathe([(0, 0.55), (0.6, 0.95), (1.0, 0.7), (3.6, 1.15), (3.8, 0.4)], on(m.mix(WOOD, 0.25), bias), 7).aim(e, (0.05, 0, -1), (1, 0, 0)))
    return q


def burning(m, y, z, x, halo=NEON, **kw):
    """Two slanted eyes, each in a haze of its side's colour."""
    q = eyes(m, y=y, z=z, x=x, halo=0, **kw); w, h = kw['w'], kw['h']
    for k in (-1, 1): q.add(ball((x - 0.3, k * y, z), (0.5, w * 1.35, h * 2.3), on(halo.but(alpha=0.42), 1.8), 10, 6))
    return q


PEAK = ((-5.4, 0, 4.6), (-8.4, 0, 9.4), (-11.8, 0, 12.6), (-15.4, 0, 12.8))  # standing up behind, its tip drooping back
LOW = ((-5.8, 0, 3.8), (-9.0, 0, 6.6), (-12.0, 0, 7.0), (-14.2, 0, 4.4))     # fallen back

def cowl(cloth=CLOTH, trim=PALE, s=0.88, tip=PEAK, wide=0.95, eyes_m=CREAM, look=-0.36, at=(1.4, 0, 41.0), void=VOID, trim_r=0.62, eye=None, folds=0.035, extra=None, brow=1.0, rag=0.0, halo_m=NEON):
    """A deep hood on the neck, looking along x: an almond opening with a corded edge, lit eyes in the dark of it, a peak behind."""
    st, n = (6, 9) if far() else (R(17, 9), R(30, 14)); path = [(7.2, 0, -0.2), (5.2, 0, 0.4), (2.0, 0, 0.9), (-2.0, 0, 1.6), *tip]; k = np.linspace(0, 1, len(path)); u = np.linspace(0, 1, st)
    P = smooth_path(path, st); s0 = np.linspace(0, 1, st); W = np.interp(s0, k, [5.6, 6.9, 7.7, 7.5, 6.2, 4.0, 2.0, 0.25]) * wide; H = np.interp(s0, k, [6.9, 8.0, 8.6, 8.4, 6.6, 4.1, 2.0, 0.25]); d = np.gradient(P, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; g = []
    for i in range(st):
        up = np.cross((0, 1.0, 0), d[i]); row = []
        for j in range(n):
            a = tau * j / n + (pi / 2 if far() else 0); c, q = math.cos(a), math.sin(a); point = 1 + 0.13 * max(0, q) ** 6 - 0.10 * max(0, -q) ** 3; f = 1 + folds * math.sin(a * 5 + 9 * u[i]) * ss(0.05, 0.3, u[i])
            lean = (1.5 * brow * max(0, q) ** 2 - 1.7 * max(0, -q) ** 1.5) * (1 - ss(0, 0.25, u[i])) - rag * rnd(j, 3.0) * (i == 0)
            row.append(P[i] + np.array([lean, W[i] * c * f, 0]) + up * H[i] * q * f * point)
        g.append(row)
    g = np.array(g); q = surf(g, cloth, 0.6, None, True, P); f = g[0]; c = f.mean(0); In = c + (f - c) * (0.80 if far() else 0.86) + (0.1, 0, 0); deep = c + (f - c) * 0.72 - (2.6, 0, 0); r = lambda A, B, m: orient(Part(np.vstack([A, B]), [(j, (j + 1) % n, n + (j + 1) % n, n + j) for j in range(n)], m), lambda p: c + (3, 0, 0) - p)
    if far(): q.add(orient(r(f, In, on(trim, 0.8)), lambda p: (1, 0, 0)), orient(Part(In, [tuple(range(n))], on(void, 0.6)), lambda p: (1, 0, 0)))
    else: q.add(r(f, In, trim.but(bias=0.3)), r(In, deep, void.but(bias=-1.0)), orient(Part(np.vstack([deep, c[None] - (3.4, 0, 0)]), [(j, (j + 1) % n, n) for j in range(n)], void.but(bias=-2.0)), lambda p: (1, 0, 0)), tube(f + (0.1, 0, 0), trim_r, on(trim, 1.0), 6, closed=True, up=(1, 0, 0)))
    if eyes_m is not None and not far(): q.add(burning(eyes_m, **{**dict(y=2.35, z=0.4, x=5.4, w=1.55, h=0.72, tilt=0.34), **(eye or {})}, halo=halo_m))
    elif eyes_m is not None:
        for y in (-1, 1): q.add(plate([(y * 2.3 - 1.4, -0.5), (y * 2.3 + 1.4, -0.5), (y * 2.3 + 1.2, 1.1), (y * 2.3 - 1.2, 1.1)], 0.2, on(eyes_m, 2.4)).drop(lambda p: p[0] < -0.05).move(8.0, 0, 0.4))
    if extra is not None: q.add(extra)
    return q.scale(s).turn('y', look).move(*at)


def on_brow(q, s=0.88, look=-0.36, at=(1.4, 0, 41.0)): return q.scale(s).turn('y', look).move(*at)


def signs(r, place, bias=2.4, name=''):
    """Both sides' signs: the crescent, the rayed sun. `place(part)` lays one, made facing +x, where it goes."""
    out = {}
    for dusk, n in ((True, 'moon'), (False, 'sun')):
        t = reapers.Twin(True); t.dusk = dusk
        q = reapers.emblem(t, r, bias) if fine() else plate([(-r, 0), (0, -r), (r, 0), (0, r)], 0.3, on(GOLD, bias)).drop(lambda p: p[0] < -0.05)
        out[n + name] = place(q)
    return out


def arm(m=CLOTH, trim=PALE, r0=3.9, r1=4.3, inner=DEEP, droop=2.8, cuff=None, long=24.0):
    """A wide sleeve, its mouth hanging (BmSleeve)."""
    if far():
        n = 6; U = (0, 0.5, 0.86, 1.0); r = (r0 * 0.9, (r0 + r1) * 0.44, r1 * 0.95, r1); g = [[(u * long, k * math.cos(t), k * math.sin(t) + max(0, math.sin(t)) * droop * ss(0.5, 1, u)) for t in np.arange(n) * tau / n] for u, k in zip(U, r)]
        q = surf(g, m, 0.5, None, True, [(u * long, 0, 0) for u in U])
        for i in range(n * 2, n * 3): q.m[i] = trim
        e = np.array(g[-1]); return q.add(orient(Part(e, [tuple(range(n))], inner), lambda c: (1, 0, 0)))
    return straight_sleeve(r0, r1, m, inner, trim, n=12, droop=droop, steps=11, long=long)


def hand(grip=1.0, m=BONE, s=1.0, nail=None, claws=0.0):
    """A left hand from the wrist along x, palm down, four fingers and a thumb: closed round a rod along y (1) or reaching (0); `claws`: longer."""
    q = Part()
    if far(): return q.add(ball((1.8, 0, 0), (2.7, 2.1, 1.7), m, 6, 3), *([thin([(3.4, y, 0), (6.2, y * 1.4, -0.3), (8.2 + claws, y * 1.6, -2.4)], 0.8, nail or m) for y in (-1.6, 0, 1.6)] if grip < 0.5 else [])).scale(s)
    q.add(ball((1.2, 0, 0), (2.3, 2.1, 1.25), m, 10, 6), tube([(-4.0, 0, 0), (0.4, 0, 0)], [0.95, 1.15], m, 7))
    for i, y in enumerate((-1.75, -0.6, 0.6, 1.7)):
        L = (2.2, 2.6, 2.5, 1.9)[i]; a = 0.05 + 0.75 * grip; at = np.array([2.7, y, 0.35]); P = [at]; sp = y * 0.10 * (1 - grip)
        for j in range(3): at = at + np.array([math.cos(a), sp, -math.sin(a)]) * L * (1, 0.85, 0.8 + 0.25 * claws)[j]; P.append(at); a += 0.22 + 1.05 * grip
        k = R(9, 5); u = np.linspace(0, 1, k); q.add(tube(smooth_path(P, k), np.interp(u, [0, 0.33, 0.45, 0.66, 1], [0.62, 0.66, 0.5, 0.58, 0.40 if claws == 0 else 0.10]), m if nail is None else m, 6, up=(0, 1, 0)))
        if nail is not None: q.add(thin([P[2], (P[2] + P[3]) / 2 + (0, 0, 0.2), P[3] + unit(P[3] - P[2]) * claws], 0.62, on(nail, 0.4)))
    t0 = np.array([0.8, 1.6, -0.3]); q.add(tube(smooth_path([t0, t0 + (1.5, 1.2 - 0.4 * grip, -0.7), t0 + (3.0, 0.9 - 1.0 * grip, -1.6 - 0.6 * grip)], 5), [0.7, 0.68, 0.6, 0.5, 0.25], m, 6))
    return q.scale(s)


def crescent(spine, out, w, th, nrm, back=METAL, face=EDGE, glow_m=NEON, edge=0.26):
    """A blade: its dull back along `spine`, ground toward `out` (unit, a point), `w` wide, `th` thick across `nrm`, its edge lit."""
    n = len(spine); X = np.asarray(nrm, float); w = np.asarray(w, float); th = np.asarray(th, float); spine = np.asarray(spine, float); out = np.asarray(out, float)
    if far(): g = [[spine[i], spine[i] + out[i] * w[i]] for i in range(n)]; q = Part([p for r in g for p in r], [(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2) for i in range(n - 1)], face); up = orient(q.copy(), lambda c: X).move(*(X * 0.3)); return up.add(orient(q, lambda c: -X).move(*(-X * 0.3)))
    P = [p for i in range(n) for p in (spine[i] + X * th[i] * 0.5, spine[i] + out[i] * w[i] * 0.42 + X * th[i], spine[i] + out[i] * w[i], spine[i] + out[i] * w[i] * 0.42 - X * th[i], spine[i] - X * th[i] * 0.5)]; f, m = [], []
    for i in range(n - 1):
        for j in range(5): f.append((i * 5 + j, i * 5 + (j + 1) % 5, (i + 1) * 5 + (j + 1) % 5, (i + 1) * 5 + j)); m.append((back, face, face, back, back.mix(DEEP, 0.4))[j])
    q = Part(P, f, m); mid = spine + out * w[:, None] * 0.4; orient(q, lambda c: c - mid[np.argmin(((mid - c) ** 2).sum(1))]); q.f += [(0, 1, 2, 3, 4)]; q.m += [back]; q.f[-1:] = orient(Part(q.v, q.f[-1:], [back]), lambda c: spine[0] - spine[1]).f
    return q.add(tube(spine + out * w[:, None] * 0.98, edge, on(glow_m, 1.0), 4, up=X)) if edge else q


def ferrule(at, d, r, long, m=GOLD, bias=0.6, n=9):
    d = unit(d); up = (0, 0, 1) if abs(d[2]) < 0.9 else (1, 0, 0)
    return lathe([(-long, r), (-long * 0.6, r * 1.35), (long * 0.6, r * 1.35), (long, r)], on(m, bias), n, True, True, 5).aim(at, d, up) if fine() else lathe([(-long, r * 1.2), (long, r * 1.2)], on(m, bias), 5, False, False, 4).aim(at, d, up)


def mini_skull(s=0.4, eye=NEON):
    """A charm's skull: a dome, a jaw, two lit sockets."""
    if not fine(): return ball((0, 0, 0), (4.4, 4.2, 4.8), BONE, 6, 4).scale(s)
    q = Part().add(ball((-0.4, 0, 1.2), (5.2, 4.8, 4.8), BONE, 11, 7), loft([(-5.6, 2.2, 1.6, 2.0), (-4.2, 2.0, 2.3, 2.7), (-1.0, 1.6, 2.9, 3.4)], BONE, 10))
    for y in (-1, 1): q.add(ball((4.2, y * 1.9, 0.6), (0.9, 1.3, 1.3), on(VOID, 1.0), 8, 5), ball((4.8, y * 1.9, 0.6), (0.5, 0.7, 0.7), on(eye, 1.6), 6, 4))
    return q.add(plate([(-0.5, -1.8), (0.5, -1.8), (0, -0.6)], 0.3, on(VOID, 1.2)).move(4.7)).scale(s)


# --- The robed ones ---------------------------------------------------------------------------------------------------------

ROBE = [(0, 32.0, 4.6, 6.4, 0.0), (0.12, 28.4, 5.8, 8.4, 0.1), (0.36, 20.6, 5.6, 6.7, 0.0), (0.62, 12.0, 8.6, 9.2, -0.5), (0.85, 4.6, 11.0, 11.6, -1.2), (1, 0.7, 12.4, 13.0, -1.8)]
MANTLE = [(0, 37.4, 3.4, 4.2, 0.0), (0.28, 35.2, 6.6, 9.4, -0.1), (0.62, 31.6, 8.8, 12.8, -0.3), (1, 25.6, 10.2, 14.6, -0.8)]

def robed(prof=ROBE, m=CLOTH, trim=PALE, tear=0.2, seed=1.7, teeth=12, fold=0.07, whole=(0.3, 0.9)):
    g = drape(prof, rows(11), R(40, 12), tear, seed, teeth, fold, whole, 0.45); q = skirted(g, m, trim); q.tree0 = q.tree(); return q


def mantled(prof=MANTLE, m=LIT, trim=PALE, tear=0.34, seed=4.1, teeth=11, fold=0.04, half=2, inner=DEEP):
    n = R(38, 13); g = drape(prof, rows(6, 2, 0.88), n, tear, seed, teeth, fold, (0.2, 0.7), 0.4); q = opened(g, m, trim, max(1, R(half, 1)), inner)
    return q


def acolyte():
    """A sworn cultist: a rope belt, an embroidered stole, a sickle bound in cord. Its blade flies out on a haft of light as it swings."""
    q = robed(); T = q.tree0
    q.add(panel(T, 0.42, 29.0, 6.4, DEEP, PALE, 0.55, 2.0), rope(20.6, 5.7, 6.8))
    if fine():
        q.add(rope_ends((6.8, -3.2, 20.4), 10.5))
        for z in (11.2, 14.0, 16.8) if best() else (12.6,):  # (the stole's stitching)
            at, out = spot(T, 0, z, 0.9); q.add(plate([(-1.5, 0), (0, -0.9), (1.5, 0), (0, 0.9)], 0.2, on(PALE, 2.0)).aim(at, out))
        at, out = spot(T, 1.25, 20.0, 1.4); q.add(mini_skull(0.36).paint(lambda c, k: k.but(bias=k.bias + 1.6)).aim(at + (0, 0, -3.6), out), tube([at + (0, 0, 0.6), at + (0, 0, -2.2)], 0.3, on(IRON, 1.6), 5, up=(1, 0, 0)))
    m = mantled()
    if fine(): m.add(hoop((5.6, 0, 33.4), (1, 0, 0.55), 2.9, 0.36, on(GOLD, 1.4), 18, 5), tube([(4.4, -3.4, 35.4), (5.6, 0, 33.2), (4.4, 3.4, 35.4)], 0.42, on(ROPE, 1.2), 5))
    # the sickle: its short haft along x, the grip at 0
    haft = Part().add(tube([(-13, 0, 0), (-4, 0, 0.3), (8, 0, -0.2), (19, 0, 0)], [1.15, 1.0, 0.95, 1.05], WOOD, 7), ferrule((-13, 0, 0), (1, 0, 0), 1.2, 1.5), ferrule((18.6, 0, 0), (1, 0, 0), 1.15, 1.7))
    if fine():
        for x in np.arange(-6, 7, 1.7): haft.add(hoop((x, 0, 0.1), (1, 0.25, 0), 1.12, 0.42, on(LEATHER, 0.5), 9, 4))
        haft.add(thin([(-14, 0, 0), (-16, 0, -0.4), (-18.4, 0, 0.6)], 1.0, METAL))
        for y, l in ((0.7, 9), (-0.6, 7)): haft.add(surf([[(14.6 - 0.6 * v, y + 0.7 * k + 1.2 * math.sin(v * 5 + y), -1.0 - l * v) for k in (-1, 1)] for v in np.linspace(0, 1, 6)], on(LIT, 0.4), 0.15, on(DEEP, 0.4), False, (14, 9 * y, -4)))
    beam = Part().add(tube([(0, 0, 0), (10, 0, 0)], 0.55, lit(1.0, 0.86, 0.93, ink=False), 5, False, False), tube([(0, 0, 0), (10, 0, 0)], 1.25, on(NEON.but(alpha=0.45), 0.4), 6, False, False))
    n = R(26, 7); u = np.linspace(0, 1, n); r = 24.0; a = np.radians(-94 + 178 * u); sp = np.stack([r * np.cos(a), r + r * np.sin(a), 0 * a], 1) * np.array([1.0, 0.86, 1]); d = np.gradient(sp, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; out = np.stack([-d[:, 1], d[:, 0], 0 * u], 1)
    blade = crescent(sp, out, 6.6 * np.sin(pi * np.clip(0.20 + 0.79 * u, 0, 1)) ** 0.8 + 0.1, np.interp(u, [0, 0.8, 1], [1.0, 0.7, 0.1]), (0, 0, 1))
    blade.add(ball((0, 0, 0), (2.4, 2.4, 2.4), GOLD, 10, 6))
    if fine(): blade.add(thin([(-1.0, -1.2, 0), (0.4, -4.4, 0), (3.0, -6.2, 0)], 1.5, METAL), hoop((0, 0, 0), (0, 0, 1), 2.5, 0.5, on(NEON, 0.8), 12, 4))
    brow = lambda s: on_brow(s.turn('y', -0.55).move(7.3, 0, 8.7))
    return {'robe': (q, None, hang(27.0, 1.0)), 'mantle': (m, None, hang(33.0, 24.0)), 'hood': cowl(eyes_m=CREAM), 'sleeve': (arm(), None, past_elbow()), 'grip': hand(1.0), 'open': hand(0.25), 'haft': haft, 'beam': beam, 'blade': blade,
            **signs(2.3, lambda s: s.turn('y', -0.35).move(6.4, 0, 33.2)), **signs(1.7, brow, name='Brow')}


# --- The ghosts -------------------------------------------------------------------------------------------------------------

SHROUD = [(0, 32.6, 4.4, 6.2, 0.0), (0.14, 29.0, 5.8, 8.6, 0.1), (0.38, 21.6, 5.6, 7.2, -0.2), (0.7, 11.6, 7.4, 8.8, -2.2), (1, 1.6, 8.8, 9.8, -5.4)]

def shrouded(m=CLOTH, trim=NEON, tear=0.62, seed=2.3, teeth=9, fold=0.08, prof=SHROUD, inner=INNER):
    """A ghost's cloth: whole at the shoulders, long rags below, its torn edges lit."""
    n = R(44, 13); g = drape(prof, rows(12, 4, 0.94), n, tear, seed, teeth, fold, (0.0, 0.25), 0.25); q = surf(g, m, 0.5, None if far() else inner, True, middle(g), wall=trim)
    for i in range(n * (g.shape[0] - 2), n * (g.shape[0] - 1)): q.m[i] = trim if not far() else m.mix(trim, 0.35, glow=False)
    q.tree0 = q.tree(); return q


def wisp_tail(m=DEEP, tip=NEON, r=4.6, z=19.0, long=1.0):
    """What a ghost has for legs: its body wasting to a curl of light behind it."""
    path = [(-0.5, 0, z), (-2.0, 0.4, z * 0.62), (-5.5, -0.6, z * 0.30), (-10.5, 0.8, z * 0.12 + 0.6), (-15.5 * long, 0.2, z * 0.16 + 1.2)]; k = R(14, 5); P = smooth_path(path, k); u = np.linspace(0, 1, k)
    q = tube(P, r * np.interp(u, [0, 0.35, 0.8, 1], [1, 0.72, 0.28, 0.03]), m, 9, up=(0, 1, 0)); c0, c1 = P[int(k * 0.45)][0], P[-1][0]
    return q.paint(lambda c, w: m if c[0] > c0 else m.mix(tip, min(1, 0.25 + (c[0] - c0) / (c1 - c0)), glow=True))


def link(a=3.0, b=1.9, r=0.62, m=IRON, n=14):
    """A link of chain, flat in xy, long along x."""
    k = sides(n, 6); t = np.arange(k) * tau / k; return tube(np.stack([a * np.sign(np.cos(t)) * np.abs(np.cos(t)) ** 0.8, b * np.sin(t), 0 * t], 1), r, m, 6, closed=True, least=3)


def chain_along(path, a=2.3, b=1.45, r=0.5, m=IRON, bias=1.6, m2=None, up=(0, 0, 1), gap=1.62):
    """Links end to end along a line, each a quarter turned."""
    P = smooth_path(path, 80); L = np.linalg.norm(np.diff(P, axis=0), axis=1).sum(); n = max(2, int(round(L / (a * gap)))); S = smooth_path(path, n + 1); q = Part()
    if far(): return tube(smooth_path(path, 6), r * 1.7, on(m, bias), 3, least=3, up=up)
    for i in range(n):
        d = S[i + 1] - S[i]; z = np.asarray(up, float); y = np.cross(z, d); q.add(link(a, b, r, on(m2 if m2 and i % 2 else m, bias + 0.2 * (i % 2)), 12).aim((S[i] + S[i + 1]) / 2, d, z if i % 2 else unit(y)))
    return q


def bound_wraith():
    """One of a pair, chained: iron round its neck and wrists, its chains crossed on its chest under a lock that wears its sign."""
    q = shrouded(); T = q.tree0
    m = mantled([(0, 37.0, 3.6, 4.4, 0.0), (0.3, 34.6, 7.0, 10.2, -0.1), (0.65, 30.6, 9.0, 13.2, -0.6), (1, 23.0, 10.4, 14.4, -2.4)], LIT, NEON, 0.6, 3.3, 9, 0.05, 1); C = Part().add(q, m).tree()
    g = Part()  # what binds it
    for s in (-1, 1): g.add(chain_along([spot(C, s * a, z, 1.2)[0] for a, z in ((1.5, 33.4), (0.95, 31.2), (0.45, 28.6), (0.0, 26.0), (-0.5, 23.4), (-1.1, 20.6), (-1.7, 18.4))], m2=METAL, up=(1, 0, 0.1)))
    g.add(hoop((0, 0, 37.0), (0.12, 0, 1), 5.6, 1.15, on(IRON, 1.2), 22, 6, 1.0, 5.9))
    if fine():
        for i in range(8): a = i * tau / 8; g.add(stud((5.6 * math.cos(a) * 1.18, 5.9 * math.sin(a) * 1.18, 37.0 - 0.8 * math.cos(a)), (math.cos(a), math.sin(a), 0), 0.75, STEEL, 2.0))
    at = spot(C, 0, 26.0, 3.0)[0]; lock = Part().add(box((0, 0, 0), (1.5, 3.6, 3.2), on(IRON, 2.2), 0.7), tube([(0, 2.1, 2.8), (0, 2.1, 5.0), (0, 0, 6.6), (0, -2.1, 5.0), (0, -2.1, 2.8)], 0.7, on(STEEL, 2.0), 6, up=(1, 0, 0)), box((0.2, 0, 0), (1.5, 2.7, 2.3), on(IRONDK, 2.6), 0.4)); g.add(lock.turn('y', -0.25).move(*at))
    cuff = Part().add(lathe([(-2.0, 2.4), (-1.6, 2.9), (1.4, 2.9), (1.8, 2.4)], on(IRON, 0.6), 12, True, True), *([chain_along([(-0.6, 0, -2.8), (-1.4, 0.6, -5.4), (-1.0, 0.2, -8.6)], 1.7, 1.1, 0.42, IRON, 0.6, up=(1, 0, 0))] if fine() else []))
    ring = Part(); n = 14; R0 = 19.0  # the chain that turns round it
    if far(): ring.add(hoop((0, 0, 0), (0, 0, 1), R0, 0.95, METAL, 14, 3)); ring.m = [METAL if (i // 3) % 2 else IRON for i in range(len(ring.f))]
    else:
        for i in range(n * 2): a = i * tau / (n * 2); ring.add(link(2.95, 1.75, 0.6, METAL if i % 2 else IRON, 12).turn('x', pi / 2 * (i % 2) + 0.35).turn('z', a + pi / 2).move(R0 * math.cos(a), R0 * math.sin(a), 0))
    lay = lambda s: s.turn('y', -0.25).move(*(at + (1.9, 0, 0.3)))
    return {'shroud': (q, None, hang(27.0, 2.0)), 'tail': (wisp_tail(), None, hang(16.0, 2.0)), 'mantle': (m, None, hang(33.0, 23.0)), 'irons': g, 'hood': cowl(CLOTH, NEON, 0.94, tip=LOW, eyes_m=lit(1.0, 0.82, 0.92), eye=dict(w=1.6, h=0.95, tilt=0.12), rag=0.8, look=-0.52, at=(2.4, 0, 42.6)), 'sleeve': (arm(CLOTH, NEON, 3.7, 4.6, droop=4.6), None, past_elbow()),
            'open': hand(0.12, BONE, 1.08, BONEDK, 1.0), 'cuff': cuff, 'chain': ring, **signs(2.0, lay, 3.4)}


def war_scythe(L0=21.0, L1=25.0, shaft=WOODDK, bone_at=(0.2, 0.5, 0.8)):
    """Along z, held at 0, the blade at its head reaching along -y: a crooked shaft, knuckles of bone, a rag at its neck."""
    k = R(9, 4); u = np.linspace(0, 1, k); z = -L0 + (L0 + L1) * u; P = np.stack([0.5 * np.sin(4 * u), 1.0 * np.sin(4.4 * u + 0.5), z], 1); q = tube(P, 1.0, shaft, 7, up=(1, 0, 0)); top = P[-1]
    for b in bone_at: c = np.array([np.interp(b, u, P[:, j]) for j in range(3)]); q.add(ferrule(c, (0, 0, 1), 1.15, 1.5, BONE) if not far() else Part())
    q.add(thin([P[0], P[0] + (0, 0.3, -2.4), P[0] + (0, 0.1, -5.2)], 1.2, METAL))
    n = R(22, 7); v = np.linspace(0, 1, n); sp = np.stack([0 * v, 4.6 - 35.0 * v ** 0.94, 1.5 + 8.6 * np.sin(np.radians(np.interp(v, [0, 0.42, 1], [0, 90, 208]))) * np.interp(v, [0, 0.42, 1], [1, 1, 1.9])], 1); d = np.gradient(sp, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; out = np.stack([0 * v, d[:, 2], -d[:, 1]], 1); out *= np.sign(-out[n // 3, 2]) or 1
    q.add(crescent(sp + top, out, np.interp(v, [0, 0.12, 0.35, 0.7, 1], [4.2, 6.6, 6.8, 4.4, 0.15]), np.interp(v, [0, 0.8, 1], [1.0, 0.7, 0.1]), (1, 0, 0)), ball(top + (0, 0, 0.6), (2.0, 2.3, 2.6), GOLDDK, 9, 6))
    if fine():
        q.add(thin([top + (0, 1.0, 2.0), top + (0, 3.4, 4.0), top + (0, 7.2, 3.6)], 1.4, METAL)); s = mini_skull(0.44); q.add(s.move(*(top + (1.4, 0.4, 0.2))))
        for y, l in ((0.4, 11), (1.6, 8)): q.add(surf([[(0.6 * k + 0.8 * math.sin(3 * w), top[1] + y + 2.2 * w * y + 0.6 * k, top[2] - 2.0 - l * w) for k in (-1, 1)] for w in np.linspace(0, 1, 6)], on(LIT, 0.4), 0.15, on(DEEP, 0.4), False, (0, top[1] + 9, 0)))
    return q


def vertebrae(path, r0, r1, n, m=BONE):
    """A spine hanging out of a ghost, bone after bone."""
    n = R(n, 5); P = smooth_path(path, n + 1); q = Part()
    for i in range(n):
        d = P[i + 1] - P[i]; r = r0 + (r1 - r0) * i / (n - 1); c = (P[i] + P[i + 1]) / 2
        if far(): q.add(lathe([(-0.5 * np.linalg.norm(d), r), (0.45 * np.linalg.norm(d), r * 0.7)], m, 5, True, True, 4).aim(c, d, (0, 1, 0))); continue
        b = lathe([(-0.42, 0.62), (-0.34, 1.0), (0.24, 0.92), (0.36, 0.6)], m, 9).scale(np.linalg.norm(d), r, r)
        for y in (-1, 1): b.add(thin([(0, y * r * 0.7, 0), (0.1 * r, y * r * 1.7, 0.2 * r), (0.5 * r, y * r * 2.3, 0)], r * 0.42, m, 5, 4))
        q.add(b.add(thin([(0, 0, r * 0.7), (0.2 * r, 0, r * 1.6), (0.9 * r, 0, r * 2.1)], r * 0.45, m, 5, 4)).aim(c, d, (0, 1, 0)))
    return q


def scythe_wraith():
    """Death's own errand boy: a bare skull in a high torn hood, its ribs open to the night, a spine for legs, a great scythe."""
    prof = [(0, 33.6, 4.8, 6.8, -0.4), (0.14, 30.4, 6.4, 9.4, -0.6), (0.38, 22.6, 6.8, 8.6, -1.4), (0.7, 12.0, 8.4, 10.0, -4.0), (1, 2.0, 9.6, 11.0, -8.0)]
    n = R(44, 13); g = drape(prof, rows(12, 4, 0.94), n, 0.66, 5.1, 9, 0.08, (0.4, 1.0), 0.3); q = opened(g, CLOTH, NEON, R(5, 2), INNER, 0.0)
    c = Part().add(loft([(18.0, -0.6, 3.0, 3.6), (22.0, -0.2, 4.6, 5.8), (27.0, 0.2, 5.8, 7.8, 2.3), (32.0, 0.2, 5.6, 8.4, 2.3), (36.4, -0.2, 3.4, 4.8)], DEEP, 22, True, True)); C = c.tree(); k = R(8, 4)
    for i in range(5 if best() else 4 if fine() else 3):
        z = 22.6 + (2.5 if best() else 3.1 if fine() else 4.0) * i
        for s in (-1, 1): c.add(tube([spot(C, s * b, z + 1.6 * b, 0.3)[0] for b in np.linspace(0.12, 1.15, k)], np.linspace(0.75, 0.55, k), on(BONE, 0.8), 6, least=3))
    c.add(tube([spot(C, 0, z, 0.4)[0] for z in np.linspace(23, 34, 5)], 0.85, on(BONEDK, 1.0), 6, up=(0, 1, 0), least=3), ball((2.0, 0, 27.5), (2.2, 2.4, 2.8), lit(1.0, 0.42, 0.68, bias=0.2), 9, 6) if fine() else Part())
    m = mantled([(0, 38.0, 3.6, 4.6, -0.2), (0.28, 36.2, 7.4, 10.8, -0.5), (0.62, 32.4, 9.8, 14.6, -1.2), (1, 22.4, 12.6, 16.6, -4.6)], LIT, NEON, 0.62, 6.2, 10, 0.06, 3); 
    for s in (-1, 1):  # a horn of bone on each shoulder
        m.add(thin([(-1.2, s * 9.6, 34.4), (-1.6, s * 13.0, 38.6), (-4.0, s * 13.4, 44.0)], 1.8, BONE.but(bias=1.4)), thin([(1.8, s * 11.0, 33.0), (2.2, s * 14.6, 34.6), (1.0, s * 17.6, 38.4)], 1.4, BONE.but(bias=1.4)))
    sk = Part()
    if far(): sk.add(ball((1.6, 0, 0.6), (4.6, 4.3, 5.0), BONE, 7, 5), *[plate([(y * 1.9 - 1.1, -0.2), (y * 1.9 + 1.1, -0.2), (y * 1.9 + 0.9, 1.9), (y * 1.9 - 0.9, 1.9)], 0.2, on(NEON, 1.8)).drop(lambda p: p[0] < -0.05).move(6.4) for y in (-1, 1)])
    else: sk.add(skull(BONE, None, NEON, 0.35, 0.82, 0.085).move(1.6, 0, -0.6))
    h = cowl(CLOTH, NEON, 0.96, tip=((-5.6, 0, 5.4), (-8.2, 0, 11.4), (-12.6, 0, 16.4), (-18.6, 0, 16.0)), wide=0.94, eyes_m=None, look=-0.40, at=(1.6, 0, 42.4), rag=1.4)
    return {'shroud': (q, None, hang(28.0, 2.0)), 'chest': c, 'tail': (vertebrae([(-0.6, 0, 19.5), (-1.6, 0, 13.6), (-4.6, 0, 8.0), (-9.6, 0, 4.2), (-15.4, 0, 3.0), (-20.4, 0, 4.4)], 2.0, 0.7, 13), None, hang(17.0, 3.0)), 'mantle': (m, None, hang(34.0, 22.0)),
            'hood': h, 'skull': sk.scale(0.96).turn('y', -0.40).move(1.6, 0, 42.4), 'sleeve': (arm(CLOTH, NEON, 3.8, 4.6, droop=4.4), None, past_elbow()), 'grip': hand(1.0, BONE, 1.05), 'scythe': war_scythe(),
            **signs(1.9, lambda s: on_brow(s.turn('y', -0.55).move(7.3, 0, 8.9), 0.96, -0.40, (1.6, 0, 42.4)), name='Brow')}


SMOKE = Mat(0.30, 0.055, 0.19, 0.05)

def puff(at, r, m, a): return ball(at, r, on(m.but(alpha=a, glow=True), 0.0), 10, 6)

def shade():
    """Hardly there: a cowl and claws on a body of smoke that thins to nothing, curls of it rising off its back."""
    dark = Mat(0.225, 0.045, 0.145, 0.05); veil = Mat(0.42, 0.10, 0.27, 0.05); n = R(40, 13)
    g = drape([(0, 33.0, 4.6, 6.6, 0.0), (0.14, 29.4, 6.0, 9.0, 0.1), (0.4, 21.0, 6.4, 8.2, -0.4), (0.7, 12.0, 9.6, 11.4, -2.4), (1, 2.6, 13.0, 15.0, -5.4)], rows(12, 5, 0.95), n, 0.55, 7.7, 7, 0.10, (0, 0.2), 0.3); mid = middle(g); q = surf(g, dark, 0.5, None, True, mid)
    q.paint(lambda c, w: dark if c[2] > 20 else dark.mix(NEON, 0.10 + 0.42 * ss(20, 2, c[2]), glow=False, alpha=round(max(0.10, 1 - 0.88 * ss(19, 3, c[2])), 2)) if not far() else dark.mix(veil, ss(20, 4, c[2])))
    core = Part()  # (the thicker smoke inside)
    if not far():
        for i in range(R(9, 5)): a = i * 2.4; z = 15.0 - 1.35 * i * 9 / R(9, 5); core.add(puff((-1.4 - 0.3 * i + 3.4 * math.cos(a), 4.6 * math.sin(a), max(2.6, z)), (5.6, 5.8, 3.6), SMOKE.mix(NEON, 0.12), 0.34))
    m = mantled([(0, 37.4, 3.6, 4.4, 0.0), (0.3, 34.8, 7.2, 10.4, -0.2), (0.65, 30.2, 9.4, 13.8, -0.8), (1, 20.6, 11.6, 16.0, -3.4)], veil, NEON.mix(veil, 0.35), 0.72, 8.8, 8, 0.07, 1)
    s = Part()  # a curl of smoke, rising from 0, for its back
    k = R(12, 5); t = np.linspace(0, 1, k); P = np.stack([-7.0 * t - 1.2 * np.sin(5 * t), 2.6 * np.sin(6 * t), 17 * t], 1)
    s.add(tube(P, 2.8 * np.sin(pi * np.clip(0.14 + 0.86 * t, 0, 1)) ** 0.7 + 0.05, on(NEON.mix(SMOKE, 0.45, glow=True, alpha=0.30), 0.0), 7, up=(1, 0, 0)))
    if fine(): s.add(tube(P + (0.3, 0, 0), 1.3 * np.sin(pi * np.clip(0.14 + 0.86 * t, 0, 1)) + 0.04, on(NEON.mix(SMOKE, 0.2, glow=True, alpha=0.36), 0.4), 6, up=(1, 0, 0)))
    c = Mat(0.13, 0.05, 0.10, 0.6); nail = Mat(1.0, 0.72, 0.86, 0.9)
    return {'shroud': (q, None, hang(27.0, 2.0)), 'core': (core if core.f else tube([(0, 0, 18), (-3, 0, 6)], [4, 1], dark, 4), None, hang(20.0, 2.0)), 'mantle': (m, None, hang(33.0, 20.0)), 'hood': cowl(dark.mix(veil, 0.45), NEON.mix(veil, 0.3, glow=True), 0.96, eyes_m=lit(1.0, 0.72, 0.88), eye=dict(w=1.95, h=0.7, tilt=0.42, y=2.35, z=0.9), wide=0.94, rag=1.2, look=-0.56, at=(3.2, 0, 42.4), tip=((-5.4, 0, 4.6), (-9.2, 0, 8.2), (-14.6, 0, 9.0), (-20.0, 0, 13.0)), trim_r=0.42),
            'sleeve': (arm(dark, NEON.mix(veil, 0.35), 3.7, 4.4, droop=5.6), None, past_elbow()), 'open': hand(0.05, c, 1.25, nail, 3.4), 'smoke': s, **signs(1.6, lambda s: on_brow(s.turn('y', -0.55).move(7.2, 0, 8.7), 0.96, -0.56, (3.2, 0, 42.4)), name='Brow')}


# --- The others -------------------------------------------------------------------------------------------------------------

def fire_drop(h, r, lean, m, n=11, k=13, sway=0.10, up0=0.0, seed=0.0, tip=None):
    """A flame standing on 0: round at its foot, drawn out to a point that leans and curls; `tip`: its colour up there."""
    n = sides(n, 5); u = np.linspace(0, 1, R(k, 4 if r < 3 else 5)) ** 1.15; g = []
    for v in u:
        t = max(0, (v - 0.26) / 0.74); w = max(0.02, r * (math.sqrt(max(0.02, 1 - (1 - v / 0.26) ** 2)) if v < 0.26 else (1 - t) ** 1.25 * (1 + 0.85 * t))); x = lean[0] * v ** 1.8 + sway * r * math.sin(5.2 * v + seed) * v; y = lean[1] * v ** 1.8 + sway * r * math.cos(5.2 * v + seed) * v
        g.append(np.array([(x + w * math.cos(a), y + w * math.sin(a), up0 + h * v) for a in np.arange(n) * tau / n]))
    q = skin(g, m, True, False)
    return q.paint(lambda c, w: m.mix(tip, ss(0.45, 0.8, (c[2] - up0) / h))) if tip else q


def wisp():
    """A soul adrift: a flame three colours deep, tongues of it licking up round a dead child's mask."""
    f0 = lit(0.84, 0.12, 0.42, ink=True); f1 = lit(1.0, 0.38, 0.65); f2 = lit(1.0, 0.76, 0.88); q = Part(); q1 = Part()
    q.add(fire_drop(47, 14.4, (-12, 0), f0, 18, 15, 0.22, -14)); lay = [(2.45, 30, 6.6, 9.6), (-2.3, 33, 6.8, 9.4), (1.15, 25, 6.0, 10.2), (-1.2, 21, 6.0, 10.4), (3.2, 23, 6.6, 10.2)] if not far() else [(2.1, 28, 6.6, 9.4), (-2.1, 32, 6.6, 9.4)]
    for i, (a, h, r, o) in enumerate(lay):
        x, y = o * math.cos(a), o * math.sin(a); q.add(fire_drop(h, r, (-5 + 3 * math.cos(a), 5.5 * math.sin(a)), f0, 9, 10, 0.4, 0.0, i * 1.7).move(x, y, -9.5 + 1.6 * (i % 2)))
        if not far(): q1.add(fire_drop(h * 0.66, r * 0.58, (-4 + 2 * math.cos(a), 4.0 * math.sin(a)), f1, 7, 8, 0.4, 0.0, i * 1.7).move(x * 1.04, y * 1.04, -7.0 + 1.6 * (i % 2)))
    q1.add(fire_drop(36, 10.6, (-10, 0), f1, 14, 13, 0.26, -11.5)); q2 = fire_drop(27, 7.4, (-7.5, 0), f2, 12, 11, 0.3, -8.5); lick = lambda x, y, z: ss(-8, 32, z)
    halo_ = fire_drop(54, 18.6, (-14, 0), lit(1.0, 0.30, 0.60, alpha=0.20), 12, 9, 0.2, -18.5)
    mk = Part(); w = Mat(1.0, 0.95, 0.88, 0.35); dark = lit(0.16, 0.03, 0.09)  # its mask
    if far():
        mk.add(ball((0, 0, 0), (3.6, 7.4, 8.4), lit(1.0, 0.95, 0.90, bias=1.5), 8, 5).drop(lambda p: p[0] < 0.2)); [mk.add(plate([(y * 3.1 - 1.5, -1.2), (y * 3.1 + 1.5, -1.2), (y * 3.1 + 1.3, 2.4), (y * 3.1 - 1.3, 2.4)], 0.2, on(dark, 3.0)).drop(lambda p: p[0] < -0.05).move(3.9, 0, 0)) for y in (-1, 1)]
    else:
        mk.add(ball((0, 0, 0), (4.6, 7.4, 8.6), w.but(bias=1.5), 22, 14).warp(lambda x, y, z: (x + (0.8 * math.exp(-(y / 1.3) ** 2 - ((z + 0.8) / 2.6) ** 2) if x > 0 else 0), y * (1 + 0.024 * z), z)).drop(lambda p: p[0] < -0.6))
        for y in (-1, 1):
            e = [(y * 1.95 * math.cos(t) * (1 + 0.12 * math.sin(t)), 2.6 * math.sin(t) + 0.7 * math.cos(t)) for t in np.arange(12) * tau / 12][::y]
            mk.add(plate(e, 0.4, on(dark, 3.0)).turn('z', y * 0.42).turn('y', -0.05).move(4.35, y * 2.9, 0.9), ball((4.6, y * 2.7, 0.7), (0.4, 0.8, 1.0), on(NEON, 3.6), 7, 5))
            if fine(): mk.add(tube([(4.5, y * 3.2, -2.0), (4.2, y * 3.5, -4.2), (3.2, y * 3.4, -6.6)], [0.42, 0.55, 0.12], on(NEON, 2.6), 5))  # (a tear)
        mk.add(plate([(1.15 * math.cos(t), 1.6 * math.sin(t)) for t in np.arange(10) * tau / 10], 0.4, on(dark, 3.0)).turn('y', 0.22).move(4.35, 0, -4.4))
    mk.turn('y', -0.46).move(9.6, 0, 1.0)
    em = fire_drop(11, 3.0, (-2, 0), f1, 6, 7, 0.3, -3.5); lay = lambda s: s.turn('y', -0.90).move(10.7, 0, 8.9)
    return {'flame': (q, None, lick), 'heart': (q1, None, lick), 'core': (q2, None, lick), 'halo': (halo_, None, lambda x, y, z: ss(-8, 36, z)), 'mask': mk, 'ember': em, **signs(2.3, lay, 3.0, 'Brow')}


def candle(h, r=1.5, seed=1.0):
    """A stub of wax, melted down its side, lit."""
    q = Part(); n = sides(9, 5); q.add(skin([np.array([(r * k * (1 + 0.10 * math.sin(3 * t + seed)) * math.cos(t), r * k * (1 + 0.10 * math.sin(3 * t + seed)) * math.sin(t), z + (0.5 * math.sin(t + seed) if z > h * 0.8 else 0)) for t in np.arange(n) * tau / n]) for z, k in (((-0.6, 1.5), (0.6, 1.18), (h * 0.6, 1.0), (h, 0.98)) if not far() else ((-0.4, 1.3), (h, 1.0)))], WAX, False, True))
    if fine():
        for i in range(3): a = seed + i * 2.2; q.add(tube([(r * 1.02 * math.cos(a), r * 1.02 * math.sin(a), h), (r * 1.12 * math.cos(a), r * 1.12 * math.sin(a), h * (0.6 - 0.15 * i))], [0.45, 0.6], on(WAX.mix(Mat(1, 1, 0.95), 0.4), 0.4), 5, up=(1, 0, 0)))
    return q.add(fire_drop(4.4, 1.0, (-0.5, 0), lit(1.0, 0.58, 0.14, bias=1.0), 6, 7, 0.2, h + 0.1, seed, lit(1.0, 0.93, 0.66, bias=1.0)))


def lamplighter():
    """The cult's light-bearer: gold-hemmed, candles guttering on its shoulders, a caged flame swinging from its crook."""
    prof = [(0, 32.0, 4.6, 6.4, 0.0), (0.12, 28.4, 5.8, 8.2, 0.1), (0.36, 20.6, 5.4, 6.5, 0.0), (0.62, 12.0, 8.0, 8.6, -0.5), (0.85, 4.6, 10.2, 10.8, -1.2), (1, 0.7, 11.6, 12.2, -1.8)]
    q = robed(prof, CLOTH, GOLD, 0.10, 3.4, 10, 0.075); T = q.tree0; q.add(panel(T, 0.50, 29.5, 4.6, DEEP, GOLD, 0.55, 2.4), rope(20.6, 5.5, 6.6, m=GOLDDK, r=0.7))
    if fine():
        for i, z in enumerate((17.4, 13.6, 9.8) if best() else (14,)): at, out = spot(T, 0, z, 0.9); q.add(plate([(0.9 * math.cos(a) * (1 if j % 2 else 0.4) * 1.7, 0.9 * math.sin(a) * (1 if j % 2 else 0.4) * 1.7) for j, a in enumerate(np.arange(8) * tau / 8)], 0.2, on(AMBER, 2.0)).aim(at, out))
        for a in (0.95, 1.25, 1.55): at, out = spot(T, a, 20.2, 1.5); q.add(lathe([(-2.4, 0.75), (2.2, 0.8), (2.6, 0.3)], on(WAX, 1.8), 7).aim(at, (0.05, 0, 1), (1, 0, 0)))  # (spare candles in its belt)
    m = mantled([(0, 37.6, 3.4, 4.2, 0.0), (0.28, 35.4, 6.8, 9.6, -0.1), (0.62, 31.4, 9.0, 13.0, -0.3), (1, 24.4, 10.4, 14.8, -0.8)], LIT, GOLD, 0.16, 2.2, 9, 0.045)
    for y, x, h, sd in ((9.0, -1.0, 5.6, 1.0), (11.8, 0.8, 3.8, 2.0), (9.8, 3.6, 3.0, 3.1), (-9.0, -1.2, 4.6, 4.0), (-11.6, 1.2, 5.6, 5.2), (-9.2, 3.8, 3.2, 0.4)) if not far() else ((9.6, 0, 5.4, 1.0), (-9.8, 0, 5.0, 4.0)): m.add(candle(h, 1.5, sd).paint(lambda c, w: w.but(bias=w.bias + 1.0)).move(x, y, 33.6 - 0.34 * (abs(y) - 9)))
    # the crook, along z, held at 0
    k = R(24, 9); P = smooth_path([(0, 0, -27), (0.6, 0, -10), (-0.4, 0, 8), (0.2, 0, 22), (1.6, 0, 29), (6.0, 0, 33.4), (11.0, 0, 32.0), (12.6, 0, 28.0), (10.6, 0, 25.4)], k); staff = tube(P, np.interp(np.linspace(0, 1, k), [0, 0.7, 1], [1.15, 1.2, 0.7]), WOOD, 7, up=(0, 1, 0), least=3)
    staff.add(ferrule((0, 0, -26), (0, 0, 1), 1.2, 1.4), ferrule((0.2, 0, 21.5), (0, 0, 1), 1.25, 1.6))
    if fine():
        for z in np.arange(-3.4, 3.6, 1.6): staff.add(hoop((-0.1, 0, z), (0.2, 0, 1), 1.3, 0.42, on(LEATHER, 0.5), 9, 4))
        staff.add(ball((10.6, 0, 25.4), 1.0, GOLD, 8, 6), candle(3.2, 1.0, 0.7).move(3.4, 0, 31.4)); g = signs(2.4, lambda s: s)
    # the lantern, hanging from 0
    lan = Part(); n = 6; hx = lambda r, z, a0=pi / 6: np.array([(r * math.cos(a0 + i * tau / n), r * math.sin(a0 + i * tau / n), z) for i in range(n)])
    if not far(): lan.add(chain_along([(0, 0, 0.4), (0, 0, -5.4)], 1.4, 0.85, 0.32, GOLDDK, 0.5, up=(1, 0, 0)) if fine() else tube([(0, 0, 0), (0, 0, -5)], 0.35, GOLDDK, 4, up=(1, 0, 0)))
    lan.add(skin([hx(5.8, -10.2), hx(5.9, -9.4), hx(3.4, -7.4), hx(1.3, -5.6)], GOLDDK, True, True), skin([hx(4.6, -21.4), hx(5.4, -20.6), hx(5.4, -19.4), hx(4.4, -18.8)], GOLDDK, True, True), skin([hx(4.2, -19.2), hx(4.7, -14.4), hx(4.7, -10.0)], lit(1.0, 0.72, 0.24, alpha=0.55), False, False), fire_drop(9.0, 2.9, (0, 0), lit(1.0, 0.62, 0.16), 8, 8, 0.1, -18.8, 0.0, lit(1.0, 0.95, 0.72)))
    if fine():
        for i in range(n): a = pi / 6 + i * tau / n; lan.add(tube([(4.5 * math.cos(a), 4.5 * math.sin(a), -19.2), (4.9 * math.cos(a), 4.9 * math.sin(a), -14.4), (4.9 * math.cos(a), 4.9 * math.sin(a), -10.0)], 0.5, on(GOLD, 0.8), 5, up=(math.sin(a), -math.cos(a), 0)), stud((5.9 * math.cos(a), 5.9 * math.sin(a), -9.8), (math.cos(a), math.sin(a), 0.2), 0.7, GOLD, 1.2))
        lan.add(thin([(0, 0, -21.2), (0.1, 0, -23.0), (0, 0, -25.4)], 1.3, GOLD), hoop((0, 0, -14.6), (0, 0, 1), 5.1, 0.34, on(GOLD, 1.0), 6, 4))
    return {'robe': (q, None, hang(27.0, 1.0)), 'mantle': (m, None, hang(31.0, 23.0)), 'hood': cowl(CLOTH, GOLD, 0.88, eyes_m=lit(1.0, 0.92, 0.62), halo_m=AMBER, tip=((-5.6, 0, 4.0), (-9.2, 0, 7.4), (-13.0, 0, 7.4), (-16.0, 0, 3.6))), 'sleeve': (arm(CLOTH, GOLD, 3.8, 4.8, droop=3.8), None, past_elbow()), 'grip': hand(1.0), 'open': hand(0.2),
            'staff': staff, 'lantern': lan, 'taper': candle(8.0, 0.95, 2.0).move(0, 0, -2.0), **signs(2.4, lambda s: s.turn('y', -0.35).move(6.8, 0, 33.0)), **signs(1.8, lambda s: on_brow(s.turn('y', -0.55).move(7.3, 0, 8.7)), name='Brow')}


VEIL = Mat(0.93, 0.50, 0.70, 0.12); PORCELAIN = Mat(0.97, 0.93, 0.89, 0.55)

def mourner():
    """Our lady of sorrows: a porcelain face with lit tears, a long lace veil, a gilt halo of thorns, two veils adrift round her."""
    prof = [(0, 33.4, 3.8, 5.2, 0.0), (0.12, 29.8, 5.4, 6.9, 0.3), (0.30, 23.6, 4.3, 5.2, 0.0), (0.58, 14.0, 7.4, 7.9, -0.6), (0.84, 5.0, 11.6, 12.2, -2.4), (1, 0.6, 14.4, 14.6, -4.4)]
    q = robed(prof, CLOTH, VEIL, 0.10, 2.6, 14, 0.08, (0.6, 1.6)); T = q.tree0; q.add(panel(T, 0.42, 30.0, 3.4, DEEP, GOLD, 0.5, 1.8, taper=-0.35), rope(23.8, 4.4, 5.3, r=0.55, m=GOLD))
    if fine():
        for z in (26.0, 28.0): at, _ = spot(T, 0, z, 1.0); q.add(tube([spot(T, a, z + 1.0 * abs(a) * 3, 1.0)[0] for a in np.linspace(-0.36, 0.36, 5)], 0.3, on(GOLD, 2.0), 4))
        for i in range(7 if best() else 4): a = 0.62 * (i - (3 if best() else 1.5)) / 3; at, out = spot(T, a * 2.2, 8.6 + 1.2 * abs(i - 3), 0.7); q.add(ball(at, (0.55, 0.75, 1.1), on(EDGE, 1.6), 6, 5))  # (tears sewn along her skirt)
    # her veil: from the crown down her back, open over her face; lace along its edge
    n = R(36, 13); g = drape([(0, 51.6, 0.05, 0.05, 0.4), (0.07, 50.2, 5.0, 4.8, 0.2), (0.17, 45.8, 7.6, 6.9, -0.6), (0.36, 37.4, 7.9, 9.2, -1.8), (0.62, 25.4, 9.4, 12.8, -3.6), (1, 9.6, 12.4, 14.6, -7.6)], rows(15, 6, 0.95), n, 0.14, 1.3, 12, 0.055, (0.3, 1.2), 0.5)
    j = max(2, R(6, 2)); keep = [i % n for i in range(j, n - j + 1)]; g2 = g[:, keep]; top = g[:3] if not far() else g[:2]; v = surf(g2, VEIL, 0.5, None if far() else VEIL.mix(DEEP, 0.35), False, middle(g), wall=GOLD, walls='sb'); v.add(surf(top, VEIL.but(bias=0.2), 0.5, None, True, middle(top)))
    if fine():
        v.add(hem(g2, 0.42, on(EDGE, 0.8), out=0.1)); [v.add(tube(g2[2:, i], 0.36, on(EDGE, 0.9), 5)) for i in (0, -1)]
        if best():
            for i in range(1, len(keep) - 1, 2): p = g2[-2, i]; v.add(ball(p + unit(p - middle(g)[-2]) * 0.3, (0.55, 0.55, 0.8), on(EDGE, 1.0), 6, 4))
    # her face, looking up a little
    f = Part(); dark = Mat(0.20, 0.05, 0.12, 0.3)
    if far():
        f.add(ball((0, 0, 0), (4.8, 4.5, 5.8), PORCELAIN, 8, 5)); [f.add(plate([(y * 1.9 - 1.0, -4.2), (y * 1.9 + 0.4, -4.2), (y * 1.9 + 1.0, 0.9), (y * 1.9 - 1.0, 0.9)], 0.2, on(NEON, 2.0)).drop(lambda p: p[0] < -0.05).move(4.7)) for y in (-1, 1)]
    else:
        f.add(ball((0, 0, 0), (4.9, 4.5, 5.9), PORCELAIN, 24, 16).warp(lambda x, y, z: (x + (0.95 * math.exp(-(y / 0.75) ** 2 - ((z + 0.5) / 1.7) ** 2) - 0.55 * math.exp(-((abs(y) - 1.9) / 1.1) ** 2 - ((z - 0.7) / 0.9) ** 2) if x > 0 else 0), y * (1 + 0.026 * min(0, z)), z)))
        for y in (-1, 1):
            f.add(tube([(4.42, y * 0.95, 0.75), (4.35, y * 1.9, 0.30), (3.75, y * 2.95, 0.65)], [0.16, 0.36, 0.14], on(dark, 1.6), 5), tube([(4.55, y * 0.8, 2.3), (4.35, y * 1.9, 2.75), (3.6, y * 3.1, 1.9)], [0.1, 0.22, 0.08], on(dark, 1.4), 4))
            f.add(tube([(4.55, y * 1.85, -0.1), (4.75, y * 1.95, -1.8), (4.1, y * 1.9, -4.0)], [0.22, 0.38, 0.46], on(NEON, 2.0), 6), ball((3.85, y * 1.85, -4.6), (0.55, 0.6, 0.85), on(NEON, 2.2), 7, 5))
            if best(): f.add(*[claw([(4.25 - 0.1 * i, y * (1.4 + 0.65 * i), 0.36 + 0.04 * i * i), (4.7 - 0.1 * i, y * (1.5 + 0.75 * i), -0.35), (4.8 - 0.12 * i, y * (1.55 + 0.85 * i), -0.75)], 0.14, on(dark, 1.7), n=4, steps=3) for i in range(3)])  # (lashes)
        f.add(ball((4.55, 0, -2.75), (0.5, 0.95, 0.38), on(Mat(0.62, 0.14, 0.32, 0.4), 1.4), 9, 5), tube([(0, 0, -5), (-0.6, 0, -9)], [2.3, 2.6], PORCELAIN, 9, up=(1, 0, 0)))
    H = lambda p: p.turn('y', -0.42).move(1.8, 0, 43.4)
    # her halo: a gilt ring behind her head, its rays thorns
    ha = Part(); ha.add(hoop((0, 0, 0), (1, 0, 0), 11.0, 0.62, GOLD, 34, 6), hoop((0.1, 0, 0), (1, 0, 0), 9.4, 0.26, on(AMBER, 0.6), 30, 4) if not far() else Part())
    N = 15 if not far() else 7
    for i in range(N): a = pi / 2 + (i - N // 2) * (3.9 / (N - 1)); o = 17.4 if i % 2 == N // 2 % 2 else 14.6; ha.add(thin([(0, 11.0 * math.cos(a), 11.0 * math.sin(a)), (0, 13 * math.cos(a), 13 * math.sin(a)), (0, o * math.cos(a), o * math.sin(a))], 0.95, GOLD, 5, 4))
    if fine(): ha.add(ball((0, 0, 17.0), (0.8, 1.1, 1.1), on(NEON, 0.8), 8, 6))
    ha.turn('y', -0.50).move(-5.6, 0, 48.6)
    # a veil adrift: x along it, 0 to 10, z its height -1 to 1; the game lays it round her
    k = R(18, 7); u = np.linspace(0, 1, k); col = lambda a, b: lit(1.0, 0.46, 0.70, alpha=a, bias=b); rb = Part()
    for sg in (1, -1): rb.add(orient(Part([(10 * a, 0, z * math.sin(pi * (0.06 + 0.9 * a)) ** 0.7) for a in u for z in (-1, -0.72, 0.72, 1)], [(i * 4 + c, i * 4 + c + 1, i * 4 + c + 5, i * 4 + c + 4) for i in range(k - 1) for c in range(3)], [col(0.62, 0.0) if c == 1 else lit(1.0, 0.74, 0.87, alpha=0.95) for i in range(k - 1) for c in range(3)]), lambda c, sg=sg: (0, sg, 0)))
    return {'robe': (q, None, hang(27.0, 1.0)), 'veil': (v, None, hang(38.0, 10.0)), 'face': H(f), 'halo': ha, 'sleeve': (arm(CLOTH, VEIL, 3.2, 4.8, droop=5.4), None, past_elbow()), 'open': hand(0.3, PORCELAIN, 0.86), 'ribbon': rb,
            **signs(1.9, lambda s: s.turn('y', -0.3).move(5.9, 0, 31.4)), **signs(1.7, lambda s: H(s.turn('y', -0.2).move(5.3, 0, 3.9)), 1.6, 'Brow')}


def coffin(m=WOOD):
    """A small one, for its back: standing in yz, its lid to -x, 34 tall; iron straps, nails."""
    o = [(-3.6, -16), (3.6, -16), (7.0, 7.0), (4.0, 17), (-4.0, 17), (-7.0, 7.0)]; q = Part().add(plate(o, 7.0, m, 0.7))
    if far(): return q.move(0, 0, 0)
    q.add(plate([(a * 0.80, b * 0.86) for a, b in o], 0.8, on(WOODDK, 0.5), 0.3).move(-6.9)); q.paint(lambda c, w: w.mix(WOODDK, 0.28) if w.bias == 0 and int((c[1] + 20) / 2.6) % 2 else w)
    if fine():
        for z, h in ((-8.0, 5.1), (9.0, 6.6)): q.add(tube([(0.4, -h, z), (-7.4, -h, z), (-7.6, 0, z), (-7.4, h, z), (0.4, h, z)], 0.75, on(IRON, 1.0), 5, flat=0.5))
        for s in (-1, 1): q.add(*[stud((-7.8, s * y, z), (-1, 0, 0), 0.55, STEEL, 1.6) for y, z in ((3.0, -8.0), (4.4, 9.0))])
    return q


def gravedigger():
    """A stooped hulk of a sexton: a wide hat pulled low, a long caped coat caked with earth, a small coffin chained to its back, a lantern, a spade."""
    CO = Mat(0.42, 0.085, 0.24, 0.10); CD = Mat(0.235, 0.045, 0.145, 0.10); mud = lambda c, w: w.mix(EARTH, 0.55 * ss(12, 4, c[2] + 2 * math.sin(c[1] * 1.7 + c[0]))) if not w.glow else w
    n = R(42, 13); g = drape([(0, 23.0, 10.6, 12.4, 0.0), (0.4, 16.6, 11.6, 13.6, -0.6), (1, 4.2, 14.6, 17.0, -2.6)], rows(8, 3, 0.92), n, 0.16, 6.6, 9, 0.06, (0.0, 0.8), 0.4); coat = opened(g, CO, PALE, R(2, 1), DEEP).paint(mud)
    t = Part().add(loft([(18.0, 0, 9.8, 11.6, 2.2), (22.0, 0.2, 10.4, 12.4, 2.2), (27.0, 0.4, 10.4, 14.2, 2.4), (32.0, -0.6, 9.8, 14.6, 2.4), (36.4, -2.0, 7.6, 11.0, 2.2), (39.4, -2.2, 4.2, 6.0)], CO, 28)); t.add(ball((-5.4, 0, 31.0), (7.6, 11.4, 7.0), CO, 18, 10)); T = t.tree()
    if fine():  # its front: a leather apron, a row of buttons down one side
        t.add(panel(T, 0.62, 33.0, 19.2, LEATHER, LEATHER.mix(WAX, 0.35), 0.5, 0.0)); [t.add(stud(*(lambda p: (p[0], p[1]))(spot(T, 0.80, z, 0.3)), 0.85, GOLD, 1.8)) for z in (22.6, 26.0, 29.4)]
    t.add(band(20.6, 10.4, 12.3, 1.5, 0.8, LEATHER.but(bias=0.9), 2.1, 30))
    if fine(): at, out = spot(T, 0, 20.6, 0.9); t.add(hoop(at, out, 1.9, 0.5, on(GOLD, 1.8), 4, 4)); [t.add(chain_along([spot(T, s * a, z, 1.0)[0] for a, z in ((0.55, 21.6), (0.72, 26.0), (0.95, 30.4), (1.35, 34.0), (1.9, 35.2))], 1.9, 1.2, 0.42, IRON, 2.0, METAL, up=(0.3, 0, 1))) for s in (-1, 1)]
    cp = mantled([(0, 40.0, 4.6, 6.0, -1.8), (0.3, 37.6, 9.2, 13.2, -1.8), (0.65, 33.2, 11.4, 18.0, -1.6), (1, 27.4, 12.4, 19.4, -2.0)], CD, PALE, 0.22, 9.4, 9, 0.04, 4)
    if not far():  # a high collar
        a = np.linspace(0.75, tau - 0.75, R(16, 8)); cl = [[(-1.8 + r * 0.92 * math.cos(b), r * math.sin(b), z + 1.5 * -math.cos(b)) for b in a] for z, r in ((43.6, 8.8), (41.4, 7.6), (38.8, 6.6))]; cp.add(surf(cl, CO.but(bias=0.8), 0.7, DEEP, False, (-1.8, 0, 41), wall=PALE, walls='ts'))
    cp.add(coffin().turn('y', 0.20).move(-13.6, 0, 27.0).paint(lambda c, w: w.but(bias=w.bias + 0.8)))
    # its lantern, hung on its belt
    g_ = 1.7 if not far() else 2.4; la = Part().add(box((0, 0, 0), (g_, g_, 2.6), lit(1.0, 0.80, 0.36), 0.3), box((0, 0, 3.0), (2.3, 2.3, 0.6), IRON, 0.25), box((0, 0, -3.0), (2.3, 2.3, 0.6), IRON, 0.25))
    if not far(): la.add(*[tube([(x * 1.9, y * 1.9, -2.8), (x * 1.9, y * 1.9, 2.8)], 0.36, on(IRON, 0.5), 4, up=(1, 0, 0)) for x in (-1, 1) for y in (-1, 1)], hoop((0, 0, 4.6), (1, 0, 0), 1.3, 0.3, IRON, 10, 4), glow((0, 0, 0), (4.6, 4.6, 5.0), AMBER, 0.20))
    # head: a heavy pale jaw, eyes burning under the brim
    h = Part().add(ball((0.4, 0, 0.6), (5.6, 5.4, 6.2), SKIN, 16, 10)); h.add(ball((2.4, 0, -3.2), (4.6, 5.0, 3.2), SKIN.but(bias=0.3), 14, 8))
    if fine(): h.add(ball((5.8, 0, -0.4), (1.5, 1.2, 1.5), on(SKIN, 0.8), 8, 6), tube([(6.4, -1.9, -3.4), (6.9, 0, -3.0), (6.4, 1.9, -3.4)], [0.2, 0.36, 0.2], on(Mat(0.24, 0.10, 0.13), 1.4), 5), *[thin([(3.6 + 1.6 * math.cos(a), 4.2 * math.sin(a), -4.6), (4.4 + 1.8 * math.cos(a), 4.3 * math.sin(a), -6.6), (4.0 + 1.6 * math.cos(a), 3.6 * math.sin(a), -9.2 + 1.6 * abs(math.sin(a)))], 1.15, Mat(0.56, 0.50, 0.46, 0.05).but(bias=0.9), 5, 4) for a in np.linspace(-1.25, 1.25, 7)])  # (a grizzled beard)
    h.add(ball((2.3, 0, 1.9), (4.5, 5.0, 1.75), on(Mat(0.13, 0.07, 0.09), 1.2), 12, 6)); h.add(eyes(NEON.mix(lit(1, 1, 1), 0.3), y=2.3, z=1.5, x=6.4, w=1.75, h=1.0, tilt=0.34, halo=0))
    nb = sides(30, 11); tb = np.arange(nb) * tau / nb; brim = lambda r, z, w: np.array([(r * (1.0 - 0.17 * max(0, math.cos(a)) * min(1, w)) * math.cos(a), r * (1.0 + 0.04 * math.sin(3 * a + 1)) * math.sin(a), z + 2.4 * max(0, math.cos(a)) ** 2 * min(1, w) ** 2 + w * (0.9 * math.cos(2 * a + 0.4) + 0.5 * math.sin(3 * a))) for a in tb])
    ht = skin([brim(5.6, 4.0, 0), brim(10.0, 3.6, 0.7), brim(13.6, 3.0, 1.1), brim(13.9, 3.6, 1.1), brim(13.4, 4.0, 1.1), brim(9.6, 4.8, 0.6), brim(7.2, 5.4, 0.1), brim(6.9, 9.0, 0.1), brim(6.3, 12.6, 0.35), brim(4.6, 14.0, 0.4), brim(2.2, 13.2, 0.1)] if not far() else [brim(5.6, 4.0, 0), brim(13.9, 3.2, 1.1), brim(13.6, 4.0, 1.1), brim(7.2, 5.4, 0.1), brim(6.3, 12.6, 0.3), brim(3.4, 13.8, 0.2)], CO, False, True)
    ht.paint(lambda c, w: CD if c[2] < 3.6 and math.hypot(c[0], c[1]) < 13 else w); ht.add(skin([brim(7.55, 5.3, 0.1), brim(7.65, 5.9, 0.1), brim(7.35, 8.0, 0.1), brim(7.0, 8.4, 0.1)], on(PALE.mix(LIT, 0.35), 0.8), False, False))
    if fine(): ht.add(tube(brim(13.75, 3.55, 1.1), 0.36, on(PALE, 0.6), 5, closed=True), surf([[(-1.0 - 11.0 * v, 7.2 + 2.2 * v + k * 1.5 * math.sin(pi * (0.08 + 0.9 * v)), 7.0 + 8.0 * v - 4.5 * v * v + 0.4 * abs(k)) for k in (-1, 0, 1)] for v in np.linspace(0, 1, 8)], Mat(0.14, 0.13, 0.19, 0.6).but(bias=1.2), 0.15, Mat(0.14, 0.13, 0.19, 0.6).but(bias=1.2), False, (-6, 7, -20)), tube([(-1.0, 7.2, 7.0), (-6.4, 8.3, 9.9), (-11.6, 9.3, 10.5)], [0.4, 0.3, 0.1], on(BONE, 1.6), 5))  # (a crow's feather)
    h.add(ht.move(-0.6, 0, 0.9).turn('y', -0.16)); HD = lambda p: p.turn('y', -0.36).move(5.6, 0, 43.0)
    # the spade, along z, its grip at 0: a T-handle below, the blade above
    sh = Part().add(tube([(0, 0, -17), (0.3, 0, -4), (-0.2, 0, 12), (0, 0, 27)], [1.25, 1.2, 1.2, 1.35], WOOD, 8, up=(1, 0, 0)), tube([(0, -4.0, -17.4), (0, 0, -17.8), (0, 4.0, -17.4)], [1.1, 1.3, 1.1], WOODDK, 7, up=(1, 0, 0))); st = Mat(0.60, 0.62, 0.68, 0.9); w = R(9, 5) | 1
    G = [[(1.5 * (1 - (abs(k)) ** 2) * (1 - 0.55 * v) + 0.6 * v, k * hw, 26.0 + 21.0 * v + (0 if v > 0 else 1.6 * abs(k))) for k in np.linspace(-1, 1, w)] for v, hw in zip(np.linspace(0, 1, 7), (5.6, 6.6, 6.8, 6.7, 6.0, 4.2, 0.6))]; bl = surf(G, st, 0.9, st.mix(IRONDK, 0.45), False, (-9, 0, 36), wall=EDGE.mix(Mat(1, 1, 1), 0.5), walls='bs'); bl.paint(lambda c, m: m.mix(EARTH, 0.85) if c[2] > 40.5 else m); sh.add(bl)
    if fine(): sh.add(lathe([(-3.6, 1.35), (-2.8, 1.9), (3.0, 1.75), (4.6, 1.0)], on(IRON, 0.6), 9).aim((0, 0, 26.4), (0, 0, 1), (1, 0, 0)), *[hoop((0, 0, z), (0.2, 0, 1), 1.32, 0.42, on(LEATHER, 0.5), 9, 4) for z in np.arange(-3.4, 3.6, 1.6)], *[tube([(0.6, y * 5.6, 27.4), (1.0, y * 2.2, 26.4)], 0.7, on(IRON, 0.5), 5) for y in (-1, 1)])
    s1 = straight_sleeve(5.4, 4.8, CO, CD, PALE, n=12, droop=1.0) if not far() else arm(CO, PALE, 5.4, 4.8, CD, 1.0); wrap = Mat(0.72, 0.66, 0.56, 0.05); fist = hand(1.0, SKIN, 1.45)
    if fine(): fist.add(*[hoop((x, 0, 0), (1, 0.15, 0.1), 1.75, 0.55, on(wrap, -1.6), 10, 4) for x in (-3.2, -2.0)])
    b = Part().add(loft([(0.3, 2.2, 7.2, 4.0, 2.4), (1.6, 2.2, 7.4, 4.2, 2.4), (3.4, 1.6, 6.4, 4.0, 2.2), (6.0, -0.8, 4.2, 3.8), (12.0, -1.2, 4.0, 3.9)], LEATHER.mix(EARTH, 0.35), 14, True, True)).add(loft([(0.0, 2.2, 7.7, 4.4, 2.4), (0.9, 2.2, 7.8, 4.5, 2.4)], WOODDK, 14, True, False)) if not far() else loft([(0.2, 2.0, 7.4, 4.2), (3.4, 1.4, 6.0, 4.0), (12.0, -1.2, 4.0, 3.9)], LEATHER, 7)
    if fine(): b.add(hoop((-0.9, 0, 9.6), (0, 0, 1), 4.2, 0.6, on(WOODDK, 0.8), 14, 4))
    return {'coat': (coat, None, hang(20.0, 5.0)), 'torso': t, 'mantle': cp, 'head': HD(h), 'lamp': la, 'shovel': sh, 'sleeve': (s1, None, past_elbow()), 'grip': fist, 'boot': b,
            **signs(3.0, lambda s: s.turn('z', pi).move(-8.0, 0, 3.5).turn('y', 0.20).move(-13.6, 0, 27.0)), **signs(2.4, lambda s: HD(s.move(6.8, 0, 7.7).turn('y', -0.16)), 2.6, 'Brow')}


ALL = {'Wisp': wisp, 'Acolyte': acolyte, 'BoundWraith': bound_wraith, 'Lamplighter': lamplighter, 'Gravedigger': gravedigger, 'Mourner': mourner, 'ScytheWraith': scythe_wraith, 'Shade': shade}
NEAR = {'robe': ['mantle', 'veil'], 'veil': ['robe', 'face'], 'face': ['veil'], 'coat': ['torso'], 'torso': ['coat', 'mantle'], 'head': ['mantle'], 'mantle': ['robe', 'hood', 'torso', 'head'], 'hood': ['mantle'], 'shroud': ['mantle', 'tail', 'chest'], 'tail': ['shroud'], 'chest': ['shroud', 'mantle']}
FREE = ['sleeve', 'grip', 'open', 'cuff', 'irons', 'skull', 'tail', 'core', 'mask', 'flame', 'halo', 'head', 'torso', 'coat', 'veil', 'face', 'taper', 'haft', 'beam', 'blade', 'scythe', 'staff', 'lantern', 'shovel', 'link', 'chain', 'ribbon', 'boot', 'lamp', 'ember', 'tongue', 'smoke']


def write(out, make):
    m = Model()
    for li, k in enumerate(Model.LODS):
        Q.k = k; parts = make()
        for name, p in parts.items():
            p = p if isinstance(p, tuple) else (p,)
            if k < 0.4: p[0].paint(lambda c, w: w.but(ink=False) if w.bias > 0.9 else w)  # (small: only its outside is edged)
            m.put(li, name, p[0], p[2] if len(p) > 2 else None, p[1] if len(p) > 1 else None)
    m.save(out, near=lambda n: [o for o in NEAR.get(n, []) if o in m.groups], against=lambda n: [], free=[n for n in m.groups if n in FREE or n.startswith(('moon', 'sun', 'hood', 'mantle', 'robe', 'shroud'))], longest=(5.0, 9.0, 26.0), rays=48, reach=9.0, dark=0.6)


if __name__ == '__main__':
    for name in sys.argv[2:] or ALL: write('%s/%s.bytes' % (sys.argv[1], name), ALL[name])

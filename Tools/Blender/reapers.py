"""The Twin Reapers in Blender: Dusk (rose, a crescent moon) and Dawn (blue, a rising sun), and what the Dual Reaper has besides the two of
them back to back. `Tools/Blender/build.sh reapers` writes ReaperOfDusk, ReaperOfDawn and DualReaper.bytes;
Assets/Scripts/Game/Views/Models/ReaperBlender.cs poses them. A twin's groups:
  chest, padL/R, hood, skull, jaw    where they stand
  robe, cape      where they stand; their weight is how far down they hang
  sleeve          along x from the shoulder, 24 long, its weight past the elbow (BmSleeve)
  grip, open      hands from the wrist along x
  scythe, orb     the scythe along z, held at 0, its blade toward -y; the light over the open hand, at its middle
The Dual Reaper's: hoodDawn, hoodDusk (short, to stand back to back), seam, ring (round 0)."""
from shapes import *


class Twin:
    def __init__(self, dusk):
        self.dusk = dusk
        if dusk: self.cloth = Mat(0.42, 0.075, 0.225, 0.10); self.lit = Mat(0.66, 0.15, 0.37, 0.12); self.deep = Mat(0.17, 0.03, 0.11, 0.08); self.neon = lit(1.0, 0.42, 0.68); self.pale = Mat(0.98, 0.72, 0.84, 0.55); self.metal = Mat(0.80, 0.42, 0.56, 0.9)
        else: self.cloth = Mat(0.115, 0.17, 0.46, 0.10); self.lit = Mat(0.22, 0.32, 0.72, 0.12); self.deep = Mat(0.045, 0.06, 0.20, 0.08); self.neon = lit(0.50, 0.66, 1.0); self.pale = Mat(0.76, 0.86, 1.0, 0.55); self.metal = Mat(0.45, 0.56, 0.86, 0.9)


def emblem(t, r, bias=2.2):
    """Their sign, x out: a crescent moon with a star (Dusk), a rayed sun (Dawn)."""
    q = Part(); g = on(GOLD, bias); n = on(t.neon, bias + 0.7)
    if t.dusk:
        o = [(r * math.cos(a), r * math.sin(a)) for a in np.linspace(0.75, tau - 0.75, 15)]; i = [(0.42 * r + 0.76 * r * math.cos(a), 0.76 * r * math.sin(a)) for a in np.linspace(tau - 1.12, 1.12, 11)]
        q.add(plate([(-a, b) for a, b in (o + i)][::-1], 0.8, g)); st = [(-0.52 * r + (0.42 if k % 2 == 0 else 0.17) * r * math.sin(k * pi / 5), (0.42 if k % 2 == 0 else 0.17) * r * math.cos(k * pi / 5)) for k in range(10)]; q.add(plate(st[::-1], 0.9, n).move(0.1))
    else:
        q.add(plate([((r if k % 2 == 0 else 0.62 * r) * math.cos(k * pi / 10), (r if k % 2 == 0 else 0.62 * r) * math.sin(k * pi / 10)) for k in range(20)], 0.7, g), lathe([(0.2, 0.56 * r), (0.8, 0.5 * r), (1.0, 0.01)], n, 14, False, False))
    return q


def scythe(t, s=1.0, L=30.0):
    """Along z, held at 0: a bone and iron shaft, the blade at its head reaching along -y and curling down, the sign at its neck."""
    q = Part(); wood = Mat(0.20, 0.13, 0.13, 0.5); k = R(9, 5); z = np.linspace(-L * 0.72, L * 0.86, k); path = [(0.7 * math.sin(3.4 * u), 1.4 * math.sin(4.2 * u + 0.6), a) for u, a in zip(np.linspace(0, 1, k), z)]
    q.add(tube(path, 0.92, wood, 8, up=(1, 0, 0))); P = np.array(path); top = P[-1]
    for u in (0.12, 0.30, 0.52, 0.74, 0.92): i = u * (k - 1); a = int(i); c = P[a] + (P[min(k - 1, a + 1)] - P[a]) * (i - a); q.add(lathe([(-1.0, 1.0), (-0.7, 1.45), (0.7, 1.45), (1.0, 1.0)], on(t.metal if u != 0.92 else GOLD, 0.6), 8, False, False).aim(c, (0, 0, 1), (1, 0, 0)))
    q.add(claw([P[0], P[0] + (0, 0.3, -2.2), P[0] + (0, 0.2, -5.0)], 1.15, on(t.metal, 0.5), n=6))
    # the blade: a wide crescent, a dark back, a bright ground edge
    n = R(20, 9); u = np.linspace(0, 1, n); a = np.radians(np.interp(u, [0, 1], [104, -4])); spine = np.stack([np.zeros(n), 5.5 - 27.5 * u ** 0.92, 1.8 + 7.8 * np.sin(np.radians(np.interp(u, [0, 0.42, 1], [0, 90, 212]))) * np.interp(u, [0, 0.42, 1], [1, 1, 1.75])], 1)
    w = np.interp(u, [0, 0.12, 0.35, 0.7, 1], [4.6, 7.0, 7.4, 4.6, 0.2]); d = np.gradient(spine, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; inn = np.stack([np.zeros(n), d[:, 2], -d[:, 1]], 1); inn *= np.sign(-inn[n // 3, 2]) or 1
    th = np.interp(u, [0, 0.8, 1], [1.0, 0.7, 0.1]); X = np.array([1.0, 0, 0])
    rows = [[spine[i] + X * th[i] * 0.5, spine[i] + inn[i] * w[i] * 0.45 + X * th[i], spine[i] + inn[i] * w[i], spine[i] + inn[i] * w[i] * 0.45 - X * th[i], spine[i] - X * th[i] * 0.5] for i in range(n)]
    b = Part([p for r in rows for p in r], [], None); f, m = [], []
    for i in range(n - 1):
        for j in range(5): f.append((i * 5 + j, i * 5 + (j + 1) % 5, (i + 1) * 5 + (j + 1) % 5, (i + 1) * 5 + j)); m.append((t.metal, t.pale, t.pale, t.metal, t.metal.mix(t.deep, 0.5))[j])
    b.f, b.m = f, m; mid = spine + inn * w[:, None] * 0.4; orient(b, lambda c: c - mid[np.argmin(((mid - c) ** 2).sum(1))]); q.add(b.move(*(top + np.array([0, 0, -1.0]))))
    edge = np.array([spine[i] + inn[i] * w[i] * 0.98 for i in range(1, n)]) + top + np.array([0, 0, -1.0]); q.add(tube(edge, 0.26, on(t.neon, 1.0), 4, up=(1, 0, 0)))
    for x in (-1, 1): e = emblem(t, 3.6, 1.8); e = e if x > 0 else e.turn('z', pi); q.add(e.move(*(top + np.array([x * 1.2, 0.6, 0.4]))))
    q.add(lathe([(-2.4, 1.2), (-1.6, 2.2), (1.6, 2.2), (2.4, 1.2)], GOLDDK, 9, True, True).aim(top, (0, 0, 1), (1, 0, 0)), claw([top + (0, 0.6, 2.0), top + (0, 2.6, 4.4), top + (0, 6.2, 4.8)], 1.4, t.metal, n=6)); return q.scale(s)


def draped(t):
    """What lays out their cloth: grid(profile, tear, ...), n round, rows down."""
    n = R(44, 20); rows = R(13, 7); a = np.arange(n) * tau / n
    def grid(prof, tear, seed, teeth, fold, sway=0.0):
        g = []
        for i in range(rows):
            u = i / (rows - 1); row = []
            for j in range(n):
                zz = np.interp(u, *np.array([(p[0], p[1]) for p in prof]).T); hem = tear * (tatter(j, n, 1.0, seed, teeth) if fine() else tatter(j, n, 0.7, seed, teeth)); hem *= ss(0.12, 0.5, abs(math.atan2(math.sin(a[j]), math.cos(a[j])))); z0 = prof[0][1]; zz = z0 + (zz - z0) * (1 - hem * ss(0.35, 1, u) * 1.0)
                rx, ry, cx = (np.interp(u, [p[0] for p in prof], [p[k] for p in prof]) for k in (2, 3, 4)); f = 1 + fold * math.sin(a[j] * teeth + 1.3 * seed + 1.5 * u) * ss(0.1, 1, u) + 0.4 * fold * math.sin(a[j] * 5 + 2.4 * u)
                row.append((cx + rx * f * math.cos(a[j]), ry * f * math.sin(a[j]), zz))
            g.append(row)
        return np.array(g)
    return grid, n


def robe(t):
    """The cloak: a full skirt torn at its hem and lit from inside, gathered at the waist."""
    q = Part(); grid, n = draped(t); inner = t.neon.mix(t.deep, 0.75, glow=True)
    g = grid([(0, 30.0, 6.6, 7.6, -0.4), (0.2, 25, 6.4, 7.4, -0.3), (0.45, 18, 8.6, 9.8, -0.6), (0.75, 9, 11.4, 12.2, -1.6), (1, 0.6, 14.2, 14.4, -3.2)], 0.42, 1.7 if t.dusk else 2.9, 13, 0.075)
    q.add(surf(g, t.cloth, 0.7, inner, True, np.stack([g[:, :, 0].mean(1), 0 * g[:, 0, 0], g[:, :, 2].mean(1)], 1), wall=t.neon.but(ink=True))); T = q.tree()
    # a dark front panel, gold edges and the sign on it, hanging from the belt
    p = Part(); pn = R(8, 4); c = [[(0.9 * (0.30 - 0.05 * v) * w / 1.0, 24.0 - 17.5 * v + 2.4 * abs(w) * (v == 1)) for w in (-1, -0.82, 0, 0.82, 1)] for v in np.linspace(0, 1, pn)]; p = cloth(T, c, 0.7, 0.7, on(t.deep, 1.2)); gm = on(GOLD, 1.7)
    for i in range(pn - 1): p.m[i * 4] = p.m[i * 4 + 3] = gm
    q.add(p); at, out = spot(T, 0, 14.5, 1.0); q.add(emblem(t, 2.7, 2.6).aim(at, out)); return q


def chest(t):
    """The ribs of a dead chest under the open cloak, a belt with a skull clasp."""
    q = Part(); q.add(loft([(24.0, -0.2, 6.5, 7.7), (28, 0.2, 6.6, 8.6, 2.3), (33, 0.4, 7.2, 10.8, 2.4), (37, 0, 6.4, 10.4, 2.3), (40.5, -0.2, 4.2, 6.0)], t.deep, 26, False, True)); C = q.tree()
    for i in range(4 if fine() else 3):
        z = 27.6 + 2.5 * i
        for s in (-1, 1): q.add(tube([spot(C, s * b, z + 1.5 * b, 0.25)[0] for b in np.linspace(0.13, 1.15, R(7, 4))], [0.62] * R(7, 4), on(BONE, 0.8), 6))
    q.add(tube([spot(C, 0, z, 0.35)[0] for z in np.linspace(27, 37, 5)], 0.8, on(BONEDK, 1.0), 6, up=(0, 1, 0)))
    q.add(band(24.6, 6.4, 7.6, 1.35, 0.9, GOLDDK.but(bias=0.8), 2.1, 26)); q.add(skull(BONE, None, t.neon, 0, 0.42, 0.05, False).turn('y', -0.15).move(8.0, 0, 24.8))
    for s in (-1, 1): q.add(stud((4.6, s * 6.1, 24.6), (0.7, s, 0), 0.9, GOLD), stud((-2, s * 8.3, 24.6), (-0.1, s, 0), 0.9, GOLD))
    return q


def cape(t):
    """Over the shoulders, torn too, trimmed in gold, open down the front."""
    q = Part(); grid, n = draped(t); m = grid([(0, 42.4, 4.4, 5.4, -0.4), (0.25, 40.2, 8.4, 11.6, -0.6), (0.6, 35.4, 11.6, 16.4, -1.0), (1, 28.6, 13.0, 18.0, -1.8)], 0.5, 4.1 if t.dusk else 5.3, 15, 0.05)
    keep = [j % n for j in range(R(4, 2), n - R(4, 2) + 1)]; g2 = m[:, keep]; md = np.stack([m[:, :, 0].mean(1), 0 * m[:, 0, 0], m[:, :, 2].mean(1)], 1)
    q.add(surf(g2, t.lit, 0.8, t.deep, False, md, wall=on(GOLD, 0.6), walls='sb'), hem(g2, 0.42, on(GOLD, 0.9), out=0.15))
    for k in (0, -1): q.add(tube(g2[:, k], 0.42, on(GOLD, 0.9), 5))
    return q


def pauldron(s):
    """Bone wings over the shoulder: three overlapping plates, two horns."""
    q = Part()
    q.add(ball((0, 0, 0), (6.4, 5.4, 3.4), BONE, 16, 9).warp(lambda x, y, z: (x, y, z if z > -0.5 else -0.5)).turn('x', -s * 0.35).move(0, s * 0.6, 1.5))
    q.add(claw([(-1.5, s * 1.5, 3.4), (-2.0, s * 3.8, 8.0), (-4.2, s * 3.6, 13.0)], 2.0, BONE.but(bias=0.8), n=7), claw([(1.0, s * 4.4, 1.4), (1.6, s * 8.6, 4.2), (0.2, s * 11.0, 9.0)], 1.6, BONE.but(bias=0.8), n=7))
    q.add(band(-0.4, 6.4, 5.6, 0.55, 0.5, on(GOLD, 0.8), 2, 20).turn('x', -s * 0.35).move(0, s * 0.6, 1.5)); return q


HEAD = lambda q: q.turn('y', -0.52).move(2.0, 0, 47.4)  # (its jaw's hinge then: (3.9, 0, 45.3))


def cowl(t, tip=None): return HEAD(hood(t.cloth, VOID, GOLD, 0.98, wide=0.92, folds=0.03, **({'tip': tip} if tip else {})).add(emblem(t, 1.7, 3.0).turn('y', -0.5).move(7.4, 0, 8.6)))
def face(t): return [HEAD(q.move(1.5, 0, -0.6)) for q in skull(BONE.mix(t.pale, 0.35), None, t.neon, 0, 0.92, 0.10, apart=True)]
def orb(t): return Part().add(ball((0, 0, 0), 1.9, t.neon, 12, 8), ball((0, 0, 0), 3.6, on(t.neon.but(alpha=0.25), 0.6), 14, 9), hoop((0, 0, 0), (0.3, 0, 1), 4.4, 0.28, on(GOLD, 0.5), 20, 4))
def hand(grip, s=1.0): return bonehand(BONE, grip, s).add(bone((-6.5, 0, 0), (0.4, 0, 0), 0.8))


def twin(t):
    hang = lambda a, b: lambda x, y, z: (a - z) / (a - b); sk, jw = face(t)
    return {'robe': (robe(t), None, hang(28.0, 1.0)), 'chest': chest(t), 'cape': (cape(t), None, hang(36.0, 28.0)), 'padL': pauldron(1).move(-0.8, 11.4, 39.4), 'padR': pauldron(-1).move(-0.8, -11.4, 39.4), 'hood': cowl(t), 'skull': sk, 'jaw': jw,
            'sleeve': (straight_sleeve(4.6, 4.4, t.cloth, t.deep, GOLD, droop=3.2), None, past_elbow()), 'grip': hand(1.0).mirror(), 'open': hand(0.32, 1.12), 'scythe': scythe(t), 'orb': orb(t)}


def dual():
    """The short hoods, a seam of gold light where they join, a ring of thorns over their heads."""
    q = Part(); gold = lit(1.0, 0.80, 0.36); ring = Part(); k = R(34, 16)
    side = [(15.6, 1.5), (13.6, 13), (15.2, 23), (18.6, 29.5), (15.6, 36.5), (8, 42.4), (0, 43.6)]; path = smooth_path([(0, -y, z) for y, z in side] + [(0, y, z) for y, z in side[-2::-1]], k); jag = np.array([(0.9 * (-1) ** i, 0, 0) for i in range(k)])
    q.add(tube(path + jag, 0.75, on(gold, 1.2), 5, up=(1, 0, 0)), tube(path + jag, 1.7, on(gold.but(alpha=0.22), 1.0), 6, up=(1, 0, 0)))
    ring.add(hoop((0, 0, 0), (0, 0, 1), 10.5, 0.75, GOLD, 32, 6), hoop((0, 0, 0), (0, 0, 1), 8.6, 0.32, gold, 32, 4))
    for i in range(12): a = i * tau / 12; o = 14.5 if i % 3 == 0 else 12.8; ring.add(claw([(11.0 * math.cos(a), 11.0 * math.sin(a), 0), (o * math.cos(a), o * math.sin(a), 0)], 0.95, GOLD, n=5, steps=3))
    return {'hoodDawn': cowl(Twin(False), SHORT), 'hoodDusk': cowl(Twin(True), SHORT), 'seam': q, 'ring': ring}


NEAR = {'robe': ['chest', 'cape'], 'chest': ['robe', 'cape'], 'cape': ['padL', 'padR', 'hood', 'chest'], 'padL': ['cape'], 'padR': ['cape'], 'hood': ['cape', 'skull'], 'skull': ['hood', 'jaw'], 'jaw': ['skull', 'hood']}
AGAINST = {'chest': ['robe', 'cape'], 'robe': ['chest'], 'cape': ['chest'], 'padL': ['cape'], 'padR': ['cape'], 'hood': ['cape']}
FREE = ['padL', 'padR', 'hood', 'skull', 'jaw', 'sleeve', 'grip', 'open', 'scythe', 'orb']


if __name__ == '__main__':
    o = sys.argv[1]; which = sys.argv[2] if len(sys.argv) > 2 else 'all'
    if which in ('all', 'dusk'): build(o + '/ReaperOfDusk.bytes', lambda: twin(Twin(True)), near=lambda n: NEAR.get(n, []), against=lambda n: AGAINST.get(n, []), free=FREE)
    if which in ('all', 'dawn'): build(o + '/ReaperOfDawn.bytes', lambda: twin(Twin(False)), near=lambda n: NEAR.get(n, []), against=lambda n: AGAINST.get(n, []), free=FREE)
    if which in ('all', 'dual'): build(o + '/DualReaper.bytes', dual, near=lambda n: [], free=['hoodDawn', 'hoodDusk', 'ring'])

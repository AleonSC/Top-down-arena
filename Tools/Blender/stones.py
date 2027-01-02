"""The abilities' living stone and shaped blood in Blender: the golems (Golem, Titan, Golem Wall, the Stone Colossus, the Stone Sentinel), Rock Gloves, the rocks that
fall (Meteor, Meteor Call, Cave-In); the Blood Golem, the hearts, the Blood Totem, the Blood Widow and the ravager's plain legs, the garden's sapling, clots and the Blood Wall's hands.
`Tools/Blender/build.sh stones [RuneGolem ...]` writes Assets/Resources/Models/<Name>.bytes; posed by Game/Views/Models/AbilityStones.cs.

Groups (+y ones only where they come in pairs: the pose mirrors them):
  RuneGolem, StoneColossus, BasaltGolem, StoneSentinel   hips, chest, head: where they stand; upper, fore (its fist at the end), thigh, shin: along x from the joint, z the way
                it bends; foot from the ankle, 5 over the floor. BasaltGolem: crack0..3, on its chest
  RockGlove     fist (x along the arm, knuckles ahead, its middle at 0, the back of the hand up), stones (round its wrist, turning on x), shard (10 round 0)
  BloodGolem    body (from its pool up), head: where they stand; heart (round its middle); upper, fore (17 long each): along x; fist (from the wrist); drop
  BloodWidow    body (round its middle; he stands in the hole on its back), abd (from its joint, back along -x), fang (from its joint, one side), fem 46, tib 44, tar 42
                (to its point): a leg's bones, along x from the joint, z the way they bend
  RavagerLeg    legU (44 long), legL (62 long, to its claw's tip): along x, z their upper side
  BloodHeart    low, high: its ventricles, its atria and vessels, its front along x
  BloodTotem    arm (out of the floor, its wrist 60 up), roots, palm (from the wrist, x along the hand, z the way it shuts), seg0..2 (a finger's bones from their joints:
                16, 13 and 12 long), heart (round its middle); grab and clench (a small hand from its wrist, open and shut, palm down), limb (its arm, 20 long along x)
  BloodSapling  stem, bulb (from its cup up), blood (the same, 1 full), petal (from the cup's rim, x out)
  ClotCrystal   body, vein (its light), crack0..3: x ahead, round 0
  BloodWall     a hand of it, x the way it reaches, z the back of it: palm (its wrist at 0, its knuckles 15 ahead, the thumb's side +y), knuckle (10.5 long), joint (8.5), claw
  HarvestOrb    ball (20 round 0), drops (round it)
  CaveIn        drum0..2 (24 across the half, from the floor up), rubble, crack
  Meteor        rock (21 round 0), fire (behind it, along x)"""
from ability_kit import *
import quarry, colossus, weapon_brawler
from quarry import cracked, cells, vein, spire

PIECES = ('upper', 'fore', 'thigh', 'shin', 'foot', 'fist', 'legU', 'legL', 'knuckle', 'joint', 'claw', 'drop', 'petal', 'stones', 'fire', 'drops', 'vein', 'rubble', 'shard',
          'palm', 'seg0', 'seg1', 'seg2', 'grab', 'clench', 'limb')
WIDOW = ('body', 'abd', 'fang', 'fem', 'tib', 'tar')


# --- Shared ------------------------------------------------------------------------------------------------------------------

class Rockwork:
    """A kind of living stone: its faces, its worn edges, its light."""
    def __init__(self, base, lite, dark, glow, hot, ember, gloss=0.08):
        self.base, self.lite, self.dark = [Mat(*q, gloss) for q in (base, lite, dark)]; self.mid = self.base.mix(self.dark, 0.42); self.pale = self.base.mix(self.lite, 0.45); self.worn = self.lite.mix(Mat(1, 1, 1), 0.10)
        self.glow, self.hot, self.ember = lit(*glow), lit(*hot), lit(*ember)
    def use(self): quarry.LAVA, quarry.HOT, quarry.DARK = self.glow, self.hot, self.dark; colossus.DARK, colossus.LIGHT = self.dark, self.hot; return self
    def tones(self, seed): t = (self.pale, self.base, self.base.mix(self.mid, 0.5), self.base.mix(self.pale, 0.5)); return lambda a: (t[int(rnd(a, seed) * 4)], self.worn)


RUNIC = Rockwork((0.44, 0.50, 0.55), (0.66, 0.74, 0.79), (0.19, 0.235, 0.285), (0.30, 0.80, 1.0), (0.68, 0.96, 1.0), (0.10, 0.42, 0.62))
EARTH = Rockwork((0.47, 0.375, 0.285), (0.71, 0.59, 0.45), (0.19, 0.145, 0.115), (1.0, 0.47, 0.12), (1.0, 0.78, 0.36), (0.82, 0.24, 0.05))
BASALT = Rockwork((0.235, 0.225, 0.275), (0.42, 0.405, 0.47), (0.085, 0.085, 0.105), (1.0, 0.42, 0.10), (1.0, 0.74, 0.34), (0.78, 0.20, 0.04), 0.16)
SAND = Rockwork((0.60, 0.47, 0.32), (0.84, 0.70, 0.50), (0.27, 0.19, 0.14), (1.0, 0.56, 0.16), (1.0, 0.86, 0.50), (0.86, 0.32, 0.06))
MOSS = Mat(0.29, 0.40, 0.20, 0.03); MOSSLT = Mat(0.45, 0.56, 0.29, 0.03)


def goo(prims, m, cell=1.5, k=1.5, relax=2, run=0.0):
    """One wet skin over balls and limbs run together: (middle, radius or three) a ball, (a, b, r there, r there) a limb. `k`: how far they run; `run`: how deep
    the runnels down it are."""
    c = cell / math.sqrt(Q.k); lo = np.full(3, 1e9); hi = -lo
    for q in prims:
        for p, r in ((q[0], q[1]),) if len(q) == 2 else ((q[0], q[2]), (q[1], q[3])): lo = np.minimum(lo, np.asarray(p, float) - np.max(r)); hi = np.maximum(hi, np.asarray(p, float) + np.max(r))
    lo = lo - 2.5 * c - k; N = np.ceil((hi + 2.5 * c + k - lo) / c).astype(int) + 1
    def f(X):
        s = None
        for q in prims:
            a = np.asarray(q[0], float)
            if len(q) == 2: r = np.broadcast_to(np.asarray(q[1], float), 3); e = X - a; k0 = np.linalg.norm(e / r, axis=1); d = k0 * (k0 - 1) / np.maximum(1e-6, np.linalg.norm(e / r ** 2, axis=1))
            else: b = np.asarray(q[1], float) - a; h = np.clip((X - a) @ b / max(1e-9, b @ b), 0, 1); d = np.linalg.norm(X - a - h[:, None] * b, axis=1) - (q[2] + (q[3] - q[2]) * h)
            s = -d / k if s is None else np.logaddexp(s, -d / k)
        s = -k * s
        if run: x, y, z = X.T; w = 1.15 * x + 0.9 * y; v = 1.0 * y - 0.8 * x; s = s + run * (np.sin(w + 0.9 * np.sin(z * 0.33 + y * 0.2)) * np.sin(v + 0.8 * np.sin(z * 0.27)) + 0.6 * np.sin(0.62 * z + 0.5 * x - 0.4 * y) * np.sin(0.5 * y + 0.55 * x))
        return s
    ax = [lo[i] + c * np.arange(N[i]) for i in range(3)]; G = np.stack(np.meshgrid(*ax, indexing='ij'), -1); F = f(G.reshape(-1, 3)).reshape(N)
    C = [F[i:N[0] - 1 + i, j:N[1] - 1 + j, l:N[2] - 1 + l] for i in (0, 1) for j in (0, 1) for l in (0, 1)]; S = np.stack(C, -1); on_ = (S.min(-1) < 0) & (S.max(-1) >= 0); I = np.full(on_.shape, -1); I[on_] = np.arange(on_.sum()); at = np.argwhere(on_); S = S[on_]
    P = np.zeros((len(at), 3)); W_ = np.zeros(len(at)); O = np.array([(i, j, l) for i in (0, 1) for j in (0, 1) for l in (0, 1)], float)
    for a in range(8):
        for b in (a ^ 1, a ^ 2, a ^ 4):
            if b < a: continue
            x = (S[:, a] < 0) != (S[:, b] < 0); u = np.where(x, S[:, a] / np.where(x, S[:, a] - S[:, b], 1), 0)[:, None]; P += np.where(x[:, None], O[a] + (O[b] - O[a]) * u, 0); W_ += x
    v = lo + c * (at + P / W_[:, None]); faces = []
    for a in range(3):
        b, d = (a + 1) % 3, (a + 2) % 3; s0 = np.take(F, range(N[a] - 1), a) < 0; s1 = np.take(F, range(1, N[a]), a) < 0
        for w in np.argwhere(s0 != s1):
            if w[b] < 1 or w[d] < 1 or w[b] >= N[b] - 1 or w[d] >= N[d] - 1: continue
            q = []
            for i, j in ((-1, -1), (0, -1), (0, 0), (-1, 0)): e = w.copy(); e[b] += i; e[d] += j; q.append(I[tuple(e)])
            faces.append(tuple(q) if s0[tuple(w)] else tuple(q[::-1]))
    E = np.array([(q[i], q[(i + 1) % 4]) for q in faces for i in range(4)])
    for i in range(relax + 1):
        if i: n = np.zeros(len(v)); t = np.zeros_like(v); np.add.at(t, E[:, 0], v[E[:, 1]]); np.add.at(n, E[:, 0], 1); v = v * 0.4 + 0.6 * t / np.maximum(1, n)[:, None]
        h = 0.05; g = np.stack([(f(v + h * np.eye(3)[j]) - f(v - h * np.eye(3)[j])) / (2 * h) for j in range(3)], 1); v = v - np.clip(f(v), -c, c)[:, None] * g / np.maximum(0.2, (g ** 2).sum(1))[:, None]
    return Part(v, faces, m)


def trace(T, pts, m, w, way=(1, 0, 0), n=16, bias=1.0, depth=0.12, flat=0.5, seg=4, reach=60, taper=True):
    """A line laid on a body through 3D places, as seen along `way` from outside; what falls past its edge is left out."""
    way = unit(way); P = smooth_path(pts, R(n, 4)); L, N = [], []
    for p in P:
        o = p - way * ((p @ way)) + way * reach; h, k, _, _ = T.ray_cast(Vector(o), Vector(-way))
        if h is not None: k = np.array(k) * (1 if np.array(k) @ way > 0 else -1); L.append(np.array(h) + k * depth); N.append(k)
    if len(L) < 3: return Part()
    u = np.linspace(0, 1, len(L)); return tube(L, w * (np.interp(u, [0, 0.12, 0.88, 1], [0.35, 1, 1, 0.35]) if taper else 1), on(m, bias), seg, up=np.mean(N, 0), flat=flat)


def edged(q, w, m, angle=24):
    """Its sharp edges worn down, `m` on what is worn."""
    if far(): return q
    mats = []; [mats.append(k) for k in q.m if k not in mats]; bm = bmesh.new(); vs = [bm.verts.new(v) for v in q.v]
    for f, k in zip(q.f, q.m): b = bm.faces.new([vs[i] for i in f]); b.material_index = mats.index(k)
    bm.normal_update(); bmesh.ops.bevel(bm, geom=[e for e in bm.edges if (e.calc_face_angle(0) or 0) > math.radians(angle)], offset=w, offset_type='OFFSET', segments=1, profile=0.5, affect='EDGES', clamp_overlap=True, material=len(mats)); bm.verts.index_update(); mats.append(m)
    out = Part([v.co[:] for v in bm.verts], [tuple(v.index for v in f.verts) for f in bm.faces], [mats[f.material_index] for f in bm.faces]); bm.free(); return out


def wet(m, dark, hi, z0, z1, gloss=0.6):
    """Blood: darker toward its foot, brighter toward its top, thicker and thinner in between."""
    q = m.but(gloss=gloss); a, b, c = [np.array(k.rgb) for k in (dark, m, hi)]
    def ramp(x, y, z):
        u = (z - z0) / (z1 - z0) + 0.10 * math.sin(x * 0.43 + 1.7 * math.sin(y * 0.31)) + 0.08 * math.sin(y * 0.6 + z * 0.35); return tuple(a + (b - a) * ss(0.0, 0.5, u) + (c - b) * ss(0.55, 1.1, u))
    q.ramp = ramp; return q


def prism(at, way, long, r, m, edge, n=6, spin=0.0, tip=0.0, seed=1):
    """A column with `n` flat sides, its near end at `at`; `tip`: how far its end is cut to a point."""
    g = np.random.RandomState(seed); t = np.arange(n) * tau / n + spin; k = 1 + 0.12 * (g.rand(n) - 0.5); ring = lambda x, w: np.stack([np.full(n, x) if np.isscalar(x) else x, w * r * k * np.cos(t), w * r * k * np.sin(t)], 1)
    sl = 0.10 * r * np.cos(t + g.rand() * 6); q = skin([ring(0, 1), ring(long - r * 0.16 + sl, 1), ring(long + sl, 0.84)] if not tip else [ring(0, 1), ring(long * (1 - tip), 0.96), ring(long, 0.05)], m, True, True)
    if not tip: q.m = [edge if n <= i < 2 * n else m for i in range(len(q.f))]
    if fine() and tip: q.bevel(0.22, 1, 25)
    return q.aim(at, way, (1, 0, 0) if abs(unit(way)[2]) > 0.8 else (0, 0, 1))


# --- Golems ------------------------------------------------------------------------------------------------------------------

YWAYS = [(1.0, 0.62, 0.50), (1.0, -0.62, 0.42), (1.0, 0.05, -0.80)]


def crackle(T, pts, way, w, c, bias=1.8, n=13):
    """A crack that glows: a dark bed, a hot line down it."""
    q = trace(T, pts, on(Mat(*[k * 0.5 for k in c.dark.rgb], 0.05), 0), w * 1.9, way, n, bias, 0.05, 0.12); return q.add(trace(T, pts, c.glow, w, way, n, bias + 0.8, 0.10 + 0.25 * w, 0.4))


def sign(c, r, kind, bias=1.2):
    """A round sign cut in stone, x out: a dark bed, a ring of light, a rune in it."""
    q = Part().add(lathe([(-1.6, r * 1.10), (0.0, r * 1.12), (0.45, r * 0.98)], c.pale, 14, False, True), lathe([(0.0, r * 0.86), (0.50, r * 0.84)], on(c.dark, bias), 14, False, True), hoop((0.6, 0, 0), (1, 0, 0), r * 0.74, r * 0.075, on(c.glow, bias + 1.0), 20, 4))
    if fine():
        q.add(colossus.runes(kind, r * 0.215, bias + 1.0).move(0.62, 0, 0)); q.add(*[box((0.62, r * 0.98 * math.cos(a), r * 0.98 * math.sin(a)), (0.10, 0.34, 0.34), on(c.glow, bias + 1.0)).turn('x', 0) for a in np.arange(4) * tau / 4 + tau / 8])
    else: q.add(box((0.6, 0, 0), (0.15, r * 0.14, r * 0.46), on(c.hot, bias + 1.2)))
    return q


def gface(c, eyes=1, crest=False):
    """A golem's head, its neck's joint at 0, looking along x: a wedge of stone under a heavy brow, a lit slit or two eyes, a jaw of blocks."""
    if far(): return block((1.0, 0, 1.6), (5.4, 6.0, 5.2), c.base, 31, 0, 3, 0.1).add(box((6.3, 0, 2.2), (0.6, 4.2, 1.1), on(c.glow, 2.0)), block((4.2, 0, 5.0), (3.8, 6.6, 1.5), c.pale, 34, 0, 2, 0.1))
    q = Part().add(block((0.4, 0, 1.6), (5.4, 6.2, 5.4), c.base, 31, 0.8, 6, 0.10, c.worn, top=(0.86, 0.84)), rock((-3.0, 0, -2.6), (5.0, 6.4, 4.4), c.dark, 32, 16, 0.2, 0.28, c.mid), block((4.9, 0, 1.9), (1.4, 5.2, 2.3), on(Mat(*[k * 0.35 for k in c.dark.rgb], 0.05), 0.6), 33, 0, 0, 0))
    for s in (-1, 1) if eyes == 2 else (0,):
        w = 1.7 if eyes == 2 else 4.3; o = [(-w, -0.75), (-w * 0.3, -1.1), (w * 0.4, -1.05), (w, -0.6), (w * 0.95, 0.75), (0, 1.0), (-w * 0.95, 0.8)]
        e = Part().add(plate(o, 0.5, on(c.glow, 2.2)), plate([(a * 0.6, b * 0.42) for a, b in o], 0.4, on(c.hot.mix(lit(1, 1, 1), 0.6), 2.6)).move(0.25, 0, 0), ball((-0.1, 0, 0), (1.4, w * 1.35, 2.5), on(c.glow.but(alpha=0.28), 2.8), 12, 6)); q.add(e.turn('x', -s * 0.28).move(6.6, s * 2.7, 2.0))
    q.add(block((4.0, 0, 5.1), (3.7, 6.9, 1.75), c.pale, 34, 0.6, 6, 0.12, c.worn).paint(lambda p, m: m.but(bias=m.bias + 1.0)))
    if eyes == 2: q.add(block((5.6, 0, 2.6), (1.7, 1.15, 2.8), c.pale, 35, 0.4, 3, 0.1, c.worn, top=(0.8, 0.7)).paint(lambda p, m: m.but(bias=m.bias + 1.4)))
    q.add(block((4.4, 0, -2.9), (3.3, 5.0, 2.5), c.base, 36, 0.6, 5, 0.10, c.worn, top=(1.05, 1.12)), *[block((7.4, y, -1.7), (0.9, 0.95, 1.5), c.pale.but(bias=1.0), 37 + i, 0.3, 1, 0.12, c.worn) for i, y in enumerate((-3.3, -1.1, 1.2, 3.4))])
    for s in (-1, 1): q.add(block((0.8, s * 6.0, 0.8), (3.3, 1.4, 3.6), c.mid, 41 + s, 0.45, 3, 0.12, c.base))
    if crest: q.add(*[spire((-1.0 - 2.2 * i, y, 5.6), (-0.55, y * 0.10, 0.9), l, r, c.base if i else c.pale, c.worn, 44 + i) for i, (y, l, r) in enumerate(((0, 7.5, 2.2), (2.6, 5.4, 1.7), (-2.5, 5.0, 1.7)))])
    return q


def garm(c, kind, big=1.0):
    """Its two pieces, 13 long each, its shut fist at the end of the second; z the elbow's outer side, where the back of its hand is lit."""
    if far(): u = rock((4.6, 0, 0), (7.6, 5.4, 5.4), c.mid, 11, 12, 0.2, 0); f = block((5.0, 0, 0.2), (6.4, 5.4, 5.8), c.base, 21, 0, 2, 0.1).add(rock((13.0, 0, 0), (7.0, 6.6, 6.6), c.pale, 41, 12, 0.2, 0, p=3.0), box((13.0, 0, 6.6), (2.8, 0.7, 0.3), on(c.glow, 1.4))); return u.scale(1, big, big), f.scale(1, big, big)
    u = Part().add(rock((0.8, 0, 0), (6.0, 6.2, 6.2), c.base, 11, 20, 0.22, 0.3, c.worn), rock((8.6, 0, 0), (5.6, 4.7, 4.7), c.mid, 15, 16, 0.2, 0.28, c.base.mix(c.worn, 0.3)))
    f = Part().add(block((5.0, 0, 0.2), (6.0, 5.6, 5.8), c.base, 21, 0.75, 6, 0.08, c.worn))
    if kind == 'basalt': f.add(*[prism((-1.0 + 1.5 * abs(i - 1), (i - 1) * 3.3, 4.6), (1, 0, 0.10), 9.0 - 1.6 * abs(i - 1), 2.0, (c.base, c.pale, c.mid)[i], c.worn, spin=0.5, seed=61 + i) for i in range(3)])
    else: T = f.tree(); f.add(vein(T, [(1.0, 1.4, 5), (4.0, -1.6, 5), (7.0, 1.2, 5), (9.6, -1.4, 5)], (0, 0, 1), 0.6, 3, m=c.glow)); f.add(block((0.6, 0, 5.4), (3.2, 3.2, 1.9), c.pale, 26, 0.45, 3, 0.12, c.worn))
    h = Part().add(rock((-0.4, 0, 0), (6.2, 6.0, 6.0), c.base, 41, 20, 0.16, 0.3, c.worn, p=3.2))
    for i in range(4): y = (i - 1.5) * 3.1; h.add(block((4.8, y, 2.5), (2.5, 1.42, 2.3), c.pale, 50 + i, 0.45, 2, 0.12, c.worn), block((5.9, y, -1.9), (1.7, 1.36, 2.4), c.base, 60 + i, 0.4, 2, 0.12, c.worn), block((3.4, y * 0.95, -4.7), (2.2, 1.3, 1.3), c.mid, 70 + i, 0.3, 1, 0.1, c.base))
    h.add(block((2.6, 5.4, -1.8), (3.3, 1.7, 1.9), c.pale, 80, 0.5, 3, 0.1, c.worn))
    b = block((-2.0, 0, 5.9), (3.6, 4.3, 1.0), c.pale, 81, 0.5, 4, 0.08, c.worn); h.add(b, colossus.runes(1 if kind == 'rune' else 2, 1.05, 1.6).turn('y', -pi / 2).move(-2.0, 0, 7.0))
    return u.scale(1, big, big), f.add(h.move(13.0, 0, 0)).scale(1, big, big)


def gleg(c, kind):
    th = rock((3.8, 0, 0), (5.4, 5.0, 5.0), c.mid, 91, 18, 0.2, 0.28, c.base.mix(c.worn, 0.3)); sh = block((3.8, 0, 0), (4.6, 5.0, 5.0), c.base, 95, 0.6 if not far() else 0, 5, 0.10, c.worn)
    ft = block((1.2, 0, -1.0), (7.6, 6.4, 4.0), c.base, 75, 0.65 if not far() else 0, 5, 0.08, c.worn, top=(0.80, 0.82))
    if far(): return th, sh, ft.add(block((9.0, 0, -2.7), (2.4, 5.8, 2.2), c.pale, 104, 0, 1, 0.1))
    sh.add(block((1.2, 0, 4.4), (2.7, 3.3, 1.9), c.pale, 97, 0.45, 3, 0.12, c.worn)); ft.add(*[block((9.2 - 0.9 * abs(i - 1), (i - 1) * 4.4, -2.7), (2.9, 1.95, 2.3), c.pale, 104 + i, 0.5, 2, 0.12, c.worn) for i in range(3)])
    return th, sh, ft


def golem(c, kind):
    def groups():
        c.use(); q = Part().add(rock((-0.8, 0, 20), (9.6, 12.4, 6.4), c.dark, 5, 22, 0.18, 0.28, c.mid))
        if not far(): q.add(block((8.6, 0, 16.6), (2.0, 4.6, 4.6), c.pale, 14, 0.55, 5, 0.12, c.worn, top=(1, 0.9)), *[block((5.4, s * 9.0, 17.2), (2.8, 3.0, 4.0), c.base, 16 + s, 0.5, 4, 0.12, c.worn) for s in (-1, 1)])
        ways = YWAYS + ([(0.1, 1, 0.1), (0.1, -1, 0.0), (-1, 0.55, 0.3), (-1, -0.6, 0.2), (0, 0.25, 1), (-0.5, 0, -1)] if not far() else [(-0.3, 1, 0.1), (-0.3, -1, 0.1), (-1, 0, 0.4)])
        b = cracked((13.4, 17.4, 12.8), ways, dict(rune=7, earth=7, basalt=9, slab=8)[kind], 1.7, skins=c.tones(3), wall=c.ember, n=54, jit=0.22, p=2.5, heat=(1, 0, -0.1)).turn('y', 0.12).move(0, 0, 31)
        T = b.tree(); out = dict(hips=q)
        if kind == 'rune':  # its maker's sign on its chest, a standing stone on each shoulder, moss where the rain sat
            x = max(touch(T, (120, y, z), (0, y, z))[0][0] for y in (-4, 0, 4) for z in (29, 33, 36)); b.add(sign(c, 5.6, 3).aim((x + 0.2, 0, 32.6), (1, 0, 0.14)))
            for s in (-1, 1):
                k = block((0, 0, 0), (8.2, 7.2, 3.4), c.pale, 100 + s, 0.8 if not far() else 0, 7, 0.08, c.worn); m = block((-1.0, 0, 8.6), (3.2, 5.4, 8.6 + s), c.base, 110 + s, 0.8 if not far() else 0, 6, 0.10, c.worn, top=(0.72, 0.62))
                if fine(): m.add(colossus.runes(0 if s < 0 else 2, 1.55, 1.6).move(2.5, 0, 9.4)); k.add(rock((3.0, s * 2.6, 3.3), (3.6, 3.2, 1.3), MOSS, 131 + s, 14, 0.3, 0.2, MOSSLT), rock((-5.4, -s * 2.0, 3.2), (3.0, 3.4, 1.5), MOSS, 134 + s, 14, 0.3, 0.2, MOSSLT), rock((-1.2, 0, 17.4 + s * 0.6), (2.3, 3.0, 0.9), MOSS, 137 + s, 12, 0.3, 0.2, MOSSLT))
                elif not far(): m.add(box((2.4, 0, 9.0), (0.4, 0.7, 3.4), on(c.glow, 1.8)))
                b.add(k.add(m.turn('x', -s * 0.10).turn('y', -0.10)).turn('x', -s * 0.24).turn('y', 0.06).move(-1.0, s * 16.8, 40.6))
            if fine(): b.add(rock((-6.0, 2.0, 42.4), (4.6, 7.4, 1.6), MOSS, 141, 18, 0.3, 0.2, MOSSLT))
        elif kind == 'earth':  # great boulders for shoulders, splinters down its back, a ridge of them over its neck
            for s in (-1, 1):
                k = cracked((9.6, 8.2, 7.6), cells(6, 20 + s) if not far() else [(0, 0, 1), (0, s, -0.3)], 20 + s, 1.0, skins=c.tones(30 + s), wall=c.ember, n=40, jit=0.24, p=2.8, heat=(0.4, 0, 1)).move(-0.6, s * 17.4, 39.6)
                if not far(): k.add(spire((-1.8, s * 21.4, 42.0), (-0.25, s * 0.75, 0.9), 11.5, 3.2, c.base, c.worn, 150 + s), spire((3.6, s * 21.6, 41.0), (0.15, s * 0.9, 0.75), 7.4, 2.4, c.pale, c.worn, 153 + s), spire((-6.2, s * 17.0, 43.4), (-0.7, s * 0.4, 0.85), 8.6, 2.6, c.mid, c.worn, 156 + s))
                b.add(k)
            for i, (y, z, l, r) in enumerate(((-4.6, 40, 10.5, 3.2), (0.8, 41.5, 14.0, 3.9), (6.0, 39.5, 9.6, 3.0), (-1.5, 34, 10.0, 3.2)) if not far() else ((0.8, 41.0, 13.0, 4.2),)): b.add(spire((-7.6 - (i == 3) * 3.4, y, z), (-0.62 - 0.3 * (i == 3), 0.10 * (i - 1), 0.8), l, r, (c.base, c.mid, c.base, c.mid)[i], c.worn, 140 + i))
        elif kind == 'slab':  # the Colossus's own bolted slabs on its shoulders and its back, his sign on its chest
            x = max(touch(T, (120, y, z), (0, y, z))[0][0] for y in (-4, 0, 4) for z in (29, 33, 36)); b.add(sign(c, 5.4, 1).aim((x + 0.2, 0, 32.4), (1, 0, 0.14)))
            for s in (-1, 1):
                b.add(rock((-1.0, s * 16.6, 38.6), (7.4, 6.4, 5.6), c.mid, 101 + s, 18, 0.2, 0.3, c.base)); b.add((colossus.slab((8.6, 7.0, 2.2), 100 + s, 0 if s < 0 else 1, 1.7) if not far() else block((0, 0, 0), (8.6, 7.0, 2.2), c.dark, 100 + s, 0, 0, 0.05)).turn('x', -s * 0.42).turn('y', 0.10).move(-1.2, s * 18.6, 44.6))
                if not far(): b.add(colossus.slab((5.8, 5.6, 1.9), 110 + s, 3 if s < 0 else 2, 1.4).turn('y', -1.02).turn('z', s * -0.16).move(-11.6, s * 7.8, 38.6), *[spire((-3.0 - 3.0 * i, s * (22.4 - 1.6 * i), 41.0), (-0.3, s * 0.7, 0.75), 6.6 - i, 2.0, c.pale, c.worn, 160 + s + i) for i in range(2)])
        else:  # its shoulders and back the columns basalt breaks into
            for s in (-1, 1):
                for i, (x, y, l, r) in enumerate(((0.5, 0.0, 12.0, 4.4), (-6.0, 2.4, 9.0, 3.8), (4.8, 5.4, 7.6, 3.6), (-2.2, 7.0, 6.4, 3.8), (6.6, -2.6, 8.4, 3.2)) if not far() else ((0, 1.0, 11.0, 6.4),)): b.add(prism((x - 1.0, s * (14.0 + y), 36.0), (-0.04 + x * 0.02, s * (0.12 + y * 0.03), 1), l, r, (c.pale, c.base, c.base, c.mid, c.mid)[i], c.worn, spin=0.4 * i, seed=100 + i + 9 * s))
            for i, (y, z, l) in enumerate(((-5.4, 36, 12.0), (0.4, 38, 15.0), (6.0, 35, 11.0)) if not far() else ((0, 37, 14.0),)): b.add(prism((-6.0, y, z), (-0.62, 0.05 * (i - 1), 0.9), l, 3.5, (c.mid, c.base, c.mid)[i], c.worn, spin=0.3 * i, seed=120 + i))
            for i, l in enumerate(([(1, 8, 38), (1, 5.4, 33), (1, 9, 29), (1, 7, 24)], [(1, -12, 39), (1, -7, 35.5), (1, -10.4, 31), (1, -6, 27)], [(1, 1, 41), (1, -2, 37), (1, 2, 33), (1, 0, 28)], [(1, -3, 31), (1, 1.6, 28), (1, -1.6, 25), (1, 2.4, 22)])): out['crack%d' % i] = crackle(T, [(12, y + dy, z) for (_, y, z), dy in zip(l, (0.8, -0.8, 0.7, 0))], (1, 0, 0.05), 0.62, c)
        u, f = garm(c, kind); th, sh, ft = gleg(c, kind); out.update(chest=b, head=gface(c, 2 if kind == 'basalt' else 1, kind == 'earth'), upper=u, fore=f, thigh=th, shin=sh, foot=ft); return out
    return groups


def rockglove():
    """A fist of living stone as big as its wearer: plates over a molten middle, a sign on its back, a thumb folded in; lumps still turning round its wrist."""
    c = EARTH.use(); q = cracked((21, 21.5, 15.5), [(0.2, 0.5, 1), (0.1, -0.65, 0.9), (-1, 0.1, 0.5), (0.2, 1, -0.2), (0.2, -1, -0.3), (0.3, 0, -1), (-0.8, 0, -0.7)] if not far() else [(0, 0.4, 1), (0, -0.7, 0.8), (0, 0, -1)], 7, 2.1, skins=c.tones(5), wall=c.ember, n=60, jit=0.16, p=3.0, heat=(0.2, 0, 1)).move(-5, 0, 0)
    for i in range(4):
        y = -15 + i * 10; x = 15 - 1.6 * abs(i - 1.4)
        if far(): q.add(block((x + 1, y, 0), (8.6, 4.5, 11.5), c.pale, 50 + i, 0, 2, 0.1)); continue
        q.add(block((x, y, 6.6), (8.0, 4.55, 6.4), (c.pale, c.base, c.pale, c.base)[i], 50 + i, 1.1, 5, 0.12, c.worn, top=(0.86, 0.9)), block((x + 3.0, y, -4.2), (5.8, 4.4, 6.6), c.base, 60 + i, 1.0, 4, 0.12, c.worn), block((x - 5.4, y * 0.96, -12.0), (7.4, 4.2, 4.0), c.mid, 70 + i, 0.8, 3, 0.1, c.base))
        q.add(spire((x + 3.0, y, 9.8), (0.75, 0, 0.75), 6.2, 2.5, c.pale, c.worn, 85 + i))
    q.add(block((2.5, 21.0, -3.6), (10.0, 5.0, 5.6), c.pale, 80, 1.2 if not far() else 0, 5, 0.12, c.worn).turn('z', 0), block((13.0, 17.4, -7.4), (6.2, 5.0, 4.8), c.base, 81, 1.0 if not far() else 0, 3, 0.12, c.worn).turn('z', -0.5))
    w = rock((-24, 0, 0), (9.5, 13.6, 12.4), c.mid, 90, 22, 0.16, 0.5, c.worn, p=2.8); q.add(w)
    if not far():
        q.add(*[block((0, 0, 0), (6.6, 4.8, 2.7), (c.pale, c.base, c.mid)[i % 3], 92 + i, 0.8, 3, 0.12, c.worn).aim((-28.5 + 2.4 * (i % 2), 12.8 * math.cos(a), 11.8 * math.sin(a)), (1, 0, 0), (0, math.cos(a), math.sin(a))) for i, a in enumerate(np.arange(7) * tau / 7 + 0.3)])
        T = q.tree(); p, d = touch(T, (-6, 0, 120), (-6, 0, 0)); q.add(sign(c, 7.2, 1, 1.6).turn('x', pi / 2).aim(p + np.array([0, 0, -0.2]), (0.05, 0, 1), (1, 0, 0)))
    s = Part()
    for i in range(7 if not far() else 4): a = i * tau / 7 + 0.4 * rnd(i, 3); r = 19.5 + 4 * rnd(i, 5); k = 2.2 + 2.0 * rnd(i, 7); s.add(rock((-27 + 9 * (rnd(i, 9) - 0.5), r * math.cos(a), r * math.sin(a)), (k, k * 0.9, k * 1.05), (c.base, c.pale, c.mid)[i % 3], 200 + i, 13, 0.3, 0.3, c.worn))
    sh = rock((0, 0, 0), (10, 8.6, 9.2), c.base, 230, 20, 0.34, 0.6, c.worn); sh.add(vein(sh.tree(), [(-6, -3, 9), (-1, 2, 9), (5, -1, 9)], (0, 0, 1), 1.0, 9, m=c.glow)) if not far() else None
    return dict(fist=q, stones=s, shard=sh)


# --- What falls ---------------------------------------------------------------------------------------------------------------

CRUST = Rockwork((0.27, 0.135, 0.095), (0.56, 0.29, 0.17), (0.12, 0.055, 0.04), (1.0, 0.45, 0.10), (1.0, 0.86, 0.45), (0.92, 0.26, 0.04), 0.1)


def meteor():
    """A burning rock, more fire than crust; its fire streams off behind it."""
    c = CRUST.use(); t = c.tones(4); q = cracked((21, 20, 20.4), cells(11 if not far() else 7, 6), 6, 2.6, skins=t, wall=c.ember, n=64, jit=0.34, dent=0.18, p=2.0, heat=(-1, 0, 0.1), deep=0.80)
    if not far(): q.add(*[rock(np.array(d) * 18.5, (5.4, 4.8, 5.0), (c.base, c.mid, c.pale)[i % 3], 30 + i, 14, 0.3, 0.4, c.worn) for i, d in enumerate(((0.3, 0.8, 0.5), (0.5, -0.7, -0.5), (-0.2, 0.3, -0.93), (0.8, 0.1, 0.6)))])
    A = lit(0.98, 0.34, 0.06); B = lit(1.0, 0.62, 0.16); H = lit(1.0, 0.90, 0.58); f = Part(); n = 9 if not far() else 5
    for i in range(n):  # tongues off its rim, longer behind its middle
        a = i * tau / n + 0.3 * rnd(i, 2); l = 34 + 24 * rnd(i, 4); y, z = math.cos(a), math.sin(a); b = 0.5 * (rnd(i, 6) - 0.5)
        f.add(horn([(5, y * 13.6, z * 13.6), (l * 0.40, y * 15.5 - z * b * 6, z * 15.5 + y * b * 6), (l * 0.75, y * 11 - z * b * 14, z * 11 + y * b * 14), (l + 6, y * 8 - z * b * 8, z * 8 + y * b * 8)], 5.6, A, B, 8, 9))
    f.add(*[horn([(8, y * 7, z * 7), (32 * k, y * 9, z * 9), (62 * k, y * 4, z * 3)], 7.8, B, H, 8, 9) for y, z, k in ((0.2, 1, 1.0), (0.9, -0.4, 0.86), (-0.9, -0.5, 0.92))], horn([(8, 0, 0), (38, 1.5, 1), (74, -2, 0)], 8.6, H, None, 8, 8))
    return dict(rock=q, fire=f)


def cavein():
    """A pillar shaken down out of the roof, 24 across the half: three drums of stone that sit a little askew, their joints dusted with rubble; what it breaks into round its foot."""
    c = Rockwork((0.43, 0.35, 0.27), (0.66, 0.55, 0.42), (0.20, 0.155, 0.12), (1.0, 0.48, 0.16), (1.0, 0.76, 0.36), (0.8, 0.26, 0.06)).use(); out = {}
    def drum(z0, z1, r0, r1, seed, n=7):
        g = np.random.RandomState(seed); t = np.arange(n) * tau / n + g.rand(); k = 1 + 0.16 * (g.rand(n) - 0.5); j = lambda: (g.rand(n) - 0.5) * 2.0; o = lambda z, r, a: np.stack([r * k * np.cos(t), r * k * np.sin(t), np.full(n, z) + a], 1); h = z1 - z0
        q = skin([o(z0, r0 * 0.93, 0), o(z0 + h * 0.12, r0, j() * 0.4), o(z0 + h * 0.55, (r0 + r1) / 2 * 1.02, j()), o(z1 - h * 0.12, r1, j()), o(z1, r1 * 0.88, j() * 0.7)], c.base, True, True); T = c.tones(seed); q.m = [T(i % n + 3 * (i // n))[0] for i in range(len(q.f))]
        return edged(q.mod(('TRIANGULATE', {})), 0.6, c.worn, 20)
    a, b, d = drum(0, 20, 28, 24.5, 3), drum(19.4, 37, 25.5, 21.5, 8), drum(36.4, 53, 22, 15.5, 14)
    if not far():
        for i in range(9): w = i * 0.7 + rnd(i); a.add(rock((24.5 * math.cos(w), 24.5 * math.sin(w), 19.6), (3.6, 3.2, 2.2), c.pale if i % 2 else c.mid, 40 + i, 13, 0.3, 0.3, c.worn)) if i % 3 else b.add(rock((21.0 * math.cos(w), 21.0 * math.sin(w), 36.6), (3.4, 3.0, 2.2), c.pale, 50 + i, 13, 0.3, 0.3, c.worn))
        d.add(*[spire((x, y, 50.5), (x * 0.03, y * 0.03, 1), l, r, m, c.worn, 60 + i) for i, (x, y, l, r, m) in enumerate(((3, -4, 11, 4.6, c.pale), (-6, 3, 8.5, 4.4, c.base), (5, 7, 6.5, 3.8, c.mid)))])
    k = Part().add(a, b, d); T = k.tree(); cr = Part()
    for i, l in enumerate(([(3, 34), (-3, 28), (3, 22), (-3, 15), (1, 9), (-2, 4)], [(-11, 34), (-6, 28), (-13, 20), (-9, 12)], [(12, 30), (7, 24), (13, 17), (9, 8)])):
        for h in ((0,) if far() else (0.25, 2.3, 4.4)): w = np.array([math.cos(h), math.sin(h), 0.1]); cr.add(crackle(T, [np.array([-w[1], w[0], 0]) * (y * (0.45 + 0.4 * rnd(i, j)) + 1.2 * (rnd(j, i, 2) - 0.5)) + np.array([0, 0, z]) for j, (y, z) in enumerate(l)], w, 0.62, c, 1.4, 20))
    ru = Part()
    for i in range(16 if not far() else 7): w = i * 2.4; r = 29 + 6 * rnd(i, 3); s = 3.0 + 4.0 * rnd(i, 5) ** 2; ru.add(rock((r * math.cos(w), r * math.sin(w), s * 0.55), (s, s * 0.9, s * 0.8), (c.base, c.pale, c.mid)[i % 3], 80 + i, 13, 0.3, 0.35, c.worn))
    return {n: q.scale(0.84, 0.84, 1) for n, q in dict(drum0=a, drum1=b, drum2=d, crack=cr, rubble=ru).items()}


# --- Blood --------------------------------------------------------------------------------------------------------------------

def rgb(r, g, b, gloss=0.7): return Mat(r, g, b, gloss)


def heart_(m, dark, hi, vessel, big=1.0):
    """A heart 28 tall, its point down at 1, its front along x: (its ventricles, its atria and vessels)."""
    lo = goo([((0.4, 2.6, 13.4), (0.9, 0.2, 4.0), 7.6, 2.5), ((2.0, -4.6, 13.8), (1.6, -1.0, 6.4), 6.2, 3.0), ((-1.6, 0.5, 14.5), (6.4, 8.4, 5.6))], wet(m, dark, hi, 1, 29, 0.5), 1.25, 1.1)
    hi_ = goo([((-0.6, 6.4, 18.8), (4.9, 4.2, 4.3)), ((0.2, -6.4, 18.8), (5.2, 4.4, 4.6)), ((2.8, 7.4, 17.0), (2.8, 3.0, 2.4)), ((3.0, -7.2, 17.2), (3.0, 3.0, 2.6)), ((-1.4, 0, 18.0), (4.6, 5.4, 3.8))], wet(m.mix(dark, 0.30), dark, hi, 8, 33, 0.45), 1.2, 0.8)
    def pipe(path, r, mt, cut=True):
        P = smooth_path(path, R(10, 5)); d = P[-1] - P[-2]; up = np.eye(3)[int(np.argmin(np.abs(np.asarray(path[-1], float) - np.asarray(path[0], float))))]; q = tube(P, np.linspace(r * 1.08, r, len(P)), mt, 10, up=up)
        if fine(): q.add(*[hoop(P[i], P[min(i + 1, len(P) - 1)] - P[i - 1], r * 1.02, r * 0.13, on(mt.mix(hi, 0.18), 0.2), 12, 4) for i in range(2, len(P) - 1, 2)])
        if cut and not far(): q.add(hoop(P[-1], d, r * 0.86, r * 0.26, mt.mix(hi, 0.4), 12, 5), ball(P[-1] + unit(d) * 0.05, r * 0.72, on(Mat(*[k * 0.5 for k in vessel.rgb], 0.3), 0.6), 9, 5))
        return q
    a = m.mix(hi, 0.10, gloss=0.5); b = m.mix(vessel, 0.50, gloss=0.5)
    hi_.add(pipe([(0.6, 1.0, 17.5), (1.2, 1.6, 23.0), (-0.2, -1.6, 27.2), (-3.0, -5.6, 26.2), (-4.4, -7.0, 21.0)], 2.35, a, False), pipe([(3.6, -1.6, 17.0), (3.8, 1.8, 21.6), (1.8, 6.2, 24.6), (0.6, 9.0, 25.4)], 2.0, b), pipe([(-2.6, -5.4, 19.5), (-1.6, -6.8, 24.0), (-1.6, -7.4, 28.0)], 1.7, b))
    if not far(): hi_.add(pipe([(0.4, 0.4, 25.8), (0.8, 1.2, 28.4), (1.0, 2.0, 30.4)], 0.95, a), pipe([(-0.8, -2.0, 26.8), (-0.8, -2.2, 29.4), (-0.6, -2.4, 31.4)], 0.9, a), pipe([(-3.4, 6.0, 19.8), (-4.6, 9.2, 21.0), (-5.0, 11.4, 21.6)], 1.0, b))
    T = lo.tree()
    if not far():  # the vessels that feed it, down the groove between its halves and round
        F = lambda pts, w, mt=vessel, b_=1.0: lo.add(trace(T, [(0, y, z) for y, z in pts], mt, w, (1, 0, 0), 16, b_, 0.12, 0.6, 5))
        F([(-0.6, 19), (-1.6, 14.5), (-0.4, 10), (-1.0, 5.4), (-0.2, 2.6)], 0.62); F([(-1.4, 14.2), (2.0, 12.2), (4.4, 9.0)], 0.42); F([(-0.5, 10.6), (2.0, 8.0), (2.8, 5.6)], 0.36)
        if fine(): F([(-1.5, 15.0), (-5.0, 13.0), (-7.4, 9.6)], 0.42); F([(-0.8, 8.4), (-2.8, 6.4), (-3.2, 4.6)], 0.3); F([(3.0, 11.4), (6.4, 11.6), (8.2, 9.8)], 0.3); F([(-4.4, 13.4), (-4.6, 10.8), (-6.0, 8.0)], 0.28); F([(0.2, 18.6), (-0.7, 14.4), (0.5, 10), (-0.2, 5.8)], 0.26, m.mix(hi, 0.6, gloss=0.9), 1.4)
        if best(): lo.add(trace(T, [(0, 2, 18), (0, 0, 12), (0, 1, 5)], vessel, 0.5, (-1, 0, 0), 12, 1.0, 0.12, 0.6, 5), trace(T, [(0, 0, 13), (0, 4, 11), (0, 6, 8)], vessel, 0.36, (-1, 0, 0), 10, 1.0, 0.12, 0.6, 5))
    return lo.scale(big), hi_.scale(big)


def bloodheart():
    lo, h = heart_(look('HbBlood', 0.85), look('HbDark'), look('HbCrest'), look('HsVein', 0.6)); return dict(low=lo, high=h)


def bloodgolem():
    """The giant that rises out of its own pool (Docs/BloodGolemRework.md), waist up: a barrel of a chest with bare ribs over its heart, a horned skull for a face, arms as thick as a man."""
    M = rgb(0.50, 0.022, 0.06); DK = rgb(0.12, 0.004, 0.02); HI = rgb(0.72, 0.07, 0.11); GLOW = lit(1.0, 0.42, 0.40); BONE = rgb(0.93, 0.87, 0.74, 0.35); BONEDK = rgb(0.50, 0.30, 0.25, 0.3)
    prims = [((0, 0, 0), (0, 0, 9), 19, 12.5), ((0, 0, 9), (0, 0, 20), 12.5, 12), ((0, 0, 29), (12.5, 18.5, 11.5)), ((4.5, 8.4, 33), (8, 9.4, 7)), ((4.5, -8.4, 33), (8, 9.4, 7)), ((-5, 9, 37), (8, 9.4, 7)), ((-5, -9, 37), (8, 9.4, 7)), ((-1, 20.5, 35.5), (9.4, 8.6, 8.8)), ((-1, -20.5, 35.5), (9.4, 8.6, 8.8)), ((-1, 0, 40), (7.5, 9.5, 5.6)), ((4, 4.4, 21), (6.4, 5, 3.6)), ((4, -4.4, 21), (6.4, 5, 3.6))]
    whirl = []
    for i in range(7):  # the pool dragged up into its waist
        a = i * tau / 7; P = [np.array([r * math.cos(a + k), r * math.sin(a + k), z]) for k, r, z in ((0, 27, 0.6), (0.55, 20, 3.0), (1.1, 15, 8.0), (1.7, 12.6, 14.5), (2.2, 11.4, 20))]; whirl += [(P[j], P[j + 1], (3.4, 3.4, 2.9, 2.0)[j], (3.4, 2.9, 2.0, 0.9)[j]) for j in range(4)]
    drips = [((x, y, z), (x * 1.03, y * 1.03, z - l), r, r * 0.5) for x, y, z, l, r in ((9, 13, 28, 9, 1.5), (9.5, -14, 29, 11, 1.6), (0, 27, 33, 9, 1.5), (0, -27.5, 33, 8, 1.5), (-10, 9, 31, 11, 1.7), (-10, -8, 30, 9, 1.6))]
    b = goo(prims + whirl + (drips if not far() else []), wet(M, DK, HI, 0, 47), 1.9, 1.5, run=0.5); b = b.warp(lambda x, y, z: (x, y, max(0.0, z))).drop(lambda c: c[2] < 0.03)
    T = b.tree(); p, n = touch(T, (120, 0, 30.5), (0, 0, 30.5))
    b.add(ball(p + np.array([-2.2, 0, 0]), (4.0, 8.0, 8.4), on(rgb(0.07, 0.0, 0.01, 0.4), 0.6), 16, 9))
    for s in (-1, 1):  # its ribs, and the bone they hang on
        for i, (z, l, w) in enumerate(((38.0, 11.5, 1.55), (33.8, 13, 1.7), (29.4, 12.6, 1.65), (25.2, 10.6, 1.45))):
            a, _ = touch(T, (90, s * l * 1.05, z + 1.5), (0, s * l * 0.9, z + 1.5)); m, _ = touch(T, (120, s * l * 0.55, z + 0.4), (0, s * l * 0.5, z + 0.4)); b.add(horn([a - (1.6, 0, 0), a + (1.0, 0, 0.4), m + (2.6, 0, 0), (p[0] + 2.6, s * 1.9, z - 1.2)], w, BONE, lighter(BONE, 0.2), 8, 9))
    if not far():
        for i in range(6):  # a spine standing out of its back
            z = 17 + i * 5.0; h, k = touch(T, (-120, 0, z), (0, 0, z)); b.add(horn([h + (2, 0, 0), h + np.array([-3.4, 0, 1.6]), h + np.array([-6.4 - 2.2 * math.sin(i * 0.62), 0, 5.4 + 1.6 * math.sin(i * 0.62)])], 2.2, BONEDK.mix(BONE, 0.6), BONE, 7, 7))
        for s in (-1, 1):  # bones of whoever it was, grown out of its shoulders
            for i, (y, x, l, lean) in enumerate(((24, 2, 11, 0.5), (21, -4, 14, 0.15), (16, -7, 10, -0.1))): h, k = touch(T, (x, s * y, 120), (x, s * y, 20)); b.add(horn([h - (0, 0, 2), h + np.array([-0.5, s * lean * l * 0.5, l * 0.45]), h + np.array([1.4, s * lean * l * 0.9, l])], 2.1, BONEDK.mix(BONE, 0.45), BONE, 7, 7))
        for i, (a0, l) in enumerate(((0.7, 12), (2.4, 12), (3.7, 9), (5.6, 9))): c, s = math.cos(a0), math.sin(a0); b.add(trace(T, [(0, c * 9, 30.5 + s * 9), (0, c * (9 + l * 0.5) + s, 30.5 + s * (9 + l * 0.5) - c), (0, c * (9 + l), 30.5 + s * (9 + l))], GLOW, 0.6, (1, 0, 0), 10, 1.0, 0.14))
    hd = goo([((4.0, 0, 46.5), (6.6, 7.0, 6.4)), ((-0.5, 0, 44.0), (6, 7.4, 5.6)), ((8, 0, 41), (4, 5, 3))], wet(M, DK, HI, 38, 54), 1.3, 1.0)
    hd.add(ball((8.2, 0, 47.6), (5.2, 6.0, 5.8), BONE, 16, 10).warp(lambda x, y, z: (x, y * (1 - 0.06 * max(0, 46 - z)), z)), ball((11.2, 0, 42.6), (3.0, 3.9, 3.0), BONE, 12, 7), ball((13.4, 0, 44.9), (1.0, 0.95, 1.3), on(BLACK, 0.8), 7, 5))
    for s in (-1, 1):
        hd.add(ball((12.2, s * 2.7, 47.6), (1.7, 1.95, 1.7), on(rgb(0.07, 0.0, 0.01), 0.7), 10, 7), ball((13.1, s * 2.7, 47.5), (1.0, 1.25, 1.05), shine(rgb(1.0, 0.30, 0.26), 1, 1.8), 9, 6), horn([(5.0, s * 5.0, 50.5), (3.4, s * 10.5, 53.5), (5.2, s * 13.6, 59.0), (10.0, s * 12.8, 63.0)], 2.5, BONEDK.mix(BONE, 0.35), BONE, 9, 11, 4, BONEDK))
        if fine(): hd.add(horn([(10.6, s * 4.9, 50.4), (13.0, s * 3.0, 50.2), (13.9, s * 0.9, 49.0)], 0.9, BONE, None, 6, 6))
    if fine(): hd.add(*[claw([(13.2, y, 41.6), (13.9, y, 40.2), (13.4, y, 38.6)], 0.62, lighter(BONE, 0.25), n=5, steps=4) for y in (-2.7, -1.4, 0, 1.4, 2.7)])
    U = wet(M, DK, HI, -9, 9)
    up = goo([((0, 0, 0), (9, 0, 0.8), 7.6, 6.4), ((9, 0, 0.8), (17, 0, 0), 6.4, 6.0), ((6, 2.6, 2.6), 5.6)] + ([((9, 0, -4), (9, 0, -11), 1.5, 0.8), ((9, 0, -11.4), 1.5)] if not far() else []), U, 1.6, 1.5, run=0.45)
    fo = goo([((0, 0, 0), (9, 0, 0.4), 6.2, 8.0), ((9, 0, 0.4), (17, 0, 0), 8.0, 7.2), ((6, -2, 3.4), 5.8)] + ([((7, 1, -5), (7, 1, -12), 1.6, 0.8), ((7, 1, -12.4), 1.6), ((14, -1, -5), (14, -1, -11), 1.3, 0.7)] if not far() else []), U, 1.6, 1.5, run=0.45)
    if not far(): fo.add(*[horn([(x, 0, 5.6), (x - 1.0, 0, 9.4), (x - 4.2, 0, 12.6)], 1.9, BONEDK.mix(BONE, 0.45), BONE, 7, 7) for x in (4.0, 9.0, 14.0)])
    fi = goo([((4.0, 0, 0), (8.8, 9.2, 8.2)), ((10.0, -5.8, 2.4), (4.4, 3.2, 4.1)), ((10.9, -0.2, 2.9), (4.5, 3.2, 4.2)), ((10.0, 5.4, 2.4), (4.4, 3.2, 4.1)), ((9.0, -5.2, -4.2), (3.9, 3.0, 3.3)), ((9.6, 0, -4.4), (4.0, 3.0, 3.3)), ((9.0, 5.0, -4.2), (3.9, 3.0, 3.3)), ((4.0, 9.0, -2.0), (4.8, 3.2, 3.4))], U, 1.5, 0.7)
    fi.add(*[horn([(11.4, y, 5.2), (13.8, y * 1.04, 7.6), (17.4, y * 1.08, 8.0)], 1.8, BONEDK.mix(BONE, 0.55), BONE, 7, 6) for y in (-5.6, -0.2, 5.2)])
    lo, h = heart_(lighter(M, 0.16), DK, rgb(1.0, 0.72, 0.76), DK, 0.46); hrt = lo.add(h).move(0, 0, -6.44).add(ball((0, 0, 0), (5.8, 7.2, 7.8), on(lit(1.0, 0.40, 0.42, 0.22), 0.2), 12, 7))
    return dict(body=b, head=hd, heart=hrt, upper=up, fore=fo, fist=fi, drop=goo([((0, 0, 0), 1.8), ((0, 0, 0.6), (0, 0, 4.2), 1.2, 0.15)], wet(M, DK, HI, -3, 3), 0.7, 0.4))


def bloodwidow():
    """The Blood Widow: a spider of cords of blood, plated and clawed with bone, a heart beating in the hourglass on its back; he stands in the hole behind its head."""
    M = rgb(0.52, 0.022, 0.06); DK = rgb(0.12, 0.004, 0.02); HOT = rgb(0.78, 0.07, 0.11); GLOW = lit(1.0, 0.34, 0.32); BONE = rgb(0.93, 0.87, 0.74, 0.35)
    OLDB = rgb(0.50, 0.30, 0.25, 0.3).mix(BONE, 0.55); PITCH = on(rgb(0.06, 0.0, 0.01, 0.3), 0.5)
    def cords(L, prof, twist, k=3, n=18):
        """A limb of twisted cords."""
        u = np.linspace(0, 1, R(20, 7)); n = sides(n, 8); t = np.arange(n) * tau / n; r = np.interp(u, *zip(*prof)); rows = [np.stack([np.full(n, L * a), b * (1 + 0.17 * np.cos(k * t + twist * a)) * np.cos(t), b * (1 + 0.17 * np.cos(k * t + twist * a)) * np.sin(t)], 1) for a, b in zip(u, r)]; q = skin(rows, M.but(gloss=0.6))
        def fn(x, y, z): a = min(1.0, max(0.0, x / L)); b = np.interp(a, u, r); c = (math.hypot(y, z) / max(0.1, b) - 0.83) / 0.34; w = 0.34 + 0.72 * c + 0.20 * (z / max(0.1, b)); return w, w * 0.9, w * 0.95
        return q.tone(fn)
    def down(T, x, y, top=90): h, k = touch(T, (x, y, top), (x, y, -top)); return h, k
    def body():
        hips = [(15, 13.5), (6, 16), (-4, 16), (-13, 13)]
        prims = [((3, 0, 0), (19, 15.5, 10.5)), ((23, 0, 1.5), (12, 11, 8.5)), ((-15, 0, 0.5), (9, 8, 7))] + [((x, s * y, -0.5), (6.6, 6.2, 6.0)) for x, y in hips for s in (-1, 1)]
        prims += [((11.5 * math.cos(a), 10.8 * math.sin(a), 8.8), 3.9 + 0.6 * math.sin(a * 3)) for a in np.arange(9) * tau / 9]
        if not far(): prims += [((x, s * y, -5), (x * 1.04, s * y * 1.05, -5 - l), 1.7, 0.6) for x, y, l, s in ((9, 12, 8, 1), (-2, 13, 10, -1), (-9, 12, 7, 1), (18, 9, 8, -1))]
        q = goo(prims, wet(M, DK, HOT, -11, 13), 1.5, 1.5, run=0.5); T = q.tree(); q.add(ball((0, 0, 9.5), (8.4, 7.8, 2.2), PITCH, 16, 5))
        for i in range(3):  # blood turning in the hole he stands in
            a = np.linspace(0, 1, R(14, 6)); g = i * tau / 3 + 2.6 * a; q.add(tube(np.stack([(9.6 - 5 * a) * np.cos(g), (9 - 5 * a) * np.sin(g), 11.9 - 0.6 * a], 1), 1.3 * np.sin(pi * (0.1 + 0.85 * a)), on(HOT, 0.8), 6, flat=0.6))
        for s in (-1, 1):
            for i, (x0, x1, y1) in enumerate(((17.5, 19, 12.5), (12, 11, 16.5), (-11.5, -4, 17.5), (-15.5, -13, 14))):  # ribs laid over its back
                a, _ = down(T, x0, s * 3.0 if x0 > 14 or x0 < -14 else s * 9); b, _ = down(T, (x0 + x1) / 2, s * (y1 * 0.66 + 2)); c, _ = down(T, x1, s * y1 * 0.98); q.add(horn([a + (0, 0, 0.5), b + (0, 0, 2.0), c + (0, s * 1.2, 1.2), c + (2.4, s * 5.5, -3.5)], 2.0, OLDB, BONE, 8, 10))
            q.add(horn([(27, s * 6.0, 8.0), (30, s * 9.6, 12.5), (36.5, s * 10.5, 14.0), (43, s * 7.0, 12.0)], 2.6, OLDB, BONE, 9, 11, 4, BONEDK))  # a horned brow
            for x, y, r in ((33.0, 3.1, 2.3), (30.6, 6.9, 1.7), (28.4, 2.4, 1.4), (26.4, 6.1, 1.2)): h, k = down(T, x, s * y); q.add(ball(h, (r * 1.4, r * 1.35, r * 0.9), PITCH, 9, 5), ball(h + k * 0.55, r * 0.95, shine(rgb(1.0, 0.30, 0.24), 1, 1.8), 10, 7))
            q.add(horn([(31, s * 8.0, -1), (39, s * 11.5, 1.5), (45, s * 9.0, -4), (45, s * 7.5, -11)], 2.2, M, BONE, 7, 9))  # feelers
        if fine():
            for i, x in enumerate((20, 24.5)): h, k = down(T, x, 0); q.add(horn([h - (0, 0, 1), h + (-1.5, 0, 3.6), h + (-5, 0, 6.5 - i)], 2.1, OLDB, BONE, 7, 7))
        return q
    def abd():
        prims = [((-4, 0, 0), (-12, 0, 4), 5.0, 9.0), ((-33, 0, 9), (27, 23.5, 20)), ((-56, 0, 6), (-66, 0, 1), 9.5, 4.5)]
        for s in (-1, 1): prims += [((-24, s * 14, 2), (13, 10, 12)), ((-43, s * 13, 2), (13, 10, 11))]
        if not far(): prims += [((x, y, -6), (x, y * 1.03, -7 - l), 2.4, 0.8) for x, y, l in ((-20, 15, 9), (-37, -18, 12), (-46, 12, 9), (-29, -9, 10))]
        q = goo(prims, wet(M, DK, HOT, -16, 32), 2.1, 2.0, run=0.8); T = q.tree()
        rows = []
        for u in np.linspace(0, 1, R(15, 7)):  # the hourglass: where his heart beats
            x = -20 - 27 * u; w = 1.5 + 9.0 * abs(2 * u - 1) ** 1.15; rows.append([down(T, x, w * j)[0] + (0, 0, 0.55) for j in np.linspace(-1, 1, R(7, 4))])
        q.add(web(rows, GLOW.but(bias=1.2), 0.3))
        for s in (-1, 1): q.add(trace(T, [(-18, s * 13.5, 20), (-27, s * 8.5, 25), (-33.5, s * 3.6, 28), (-40, s * 8.5, 25), (-49, s * 13.5, 20)], on(DK, 1), 1.5, (0, 0, 1), 22, 1.4, 0.35, 0.6))
        for s in (-1, 1):
            for i, x in enumerate((-15, -25, -42, -52)):  # ribs that hold it
                y = (15, 21, 21, 15)[i]; a, _ = down(T, x, s * y * 0.60); h1, _ = touch(T, (x, s * 70, 20 - i), (x, 0, 9)); c, _ = touch(T, (x, s * 70, 4), (x, 0, 4)); q.add(horn([a + (0, 0, 0.4), h1 + (0, s * 1.0, 1.0), c + (0.5, s * 1.6, 0), c + (3.0, s * 1.2, -9)], 2.3, OLDB, BONE, 8, 11))
            for i, (x, y, l) in enumerate(((-12, 7, 7), (-22, 15.5, 9), (-45, 15.5, 10), (-55, 8.5, 8))): h, k = down(T, x, s * y); q.add(horn([h - k, h + k * l * 0.5 + (-1, 0, 0), h + k * l * 0.8 + (-l * 0.55, 0, l * 0.35)], 2.5, OLDB, BONE, 7, 7))
            q.add(horn([(-62, s * 2.8, 2), (-70, s * 5.5, 4), (-77, s * 4.5, 10)], 2.5, OLDB, BONE, 7, 8))
        if fine():
            for a0, (x, y) in enumerate(((-17, 10), (-50, -11), (-36, 17), (-31, -17))): p, _ = down(T, x, y); q.add(trace(T, [(x, y, 20), (x + 3 * math.sin(a0), y * 1.25, 20), (x - 3, y * 1.55, 18)], GLOW, 0.5, (0, 0, 1), 9, 1.0, 0.14))
        return q
    def fang(): return goo([((0, 0, 0), (8, 0, -2.5), 4.4, 5.0), ((8, 0, -2.5), (11, 0, -4.5), 5.0, 3.8)], wet(M, DK, HOT, -9, 6), 1.1, 1.0).add(horn([(9, 0, -3), (15, 0, -8), (15.5, 0.5, -15), (11.5, 1.2, -22)], 3.5, OLDB, lighter(BONE, 0.2), 9, 11), *([horn([(5, 0, 3), (7, 0, 6), (11, 0, 7)], 1.5, OLDB, BONE, 6, 6)] if fine() else []))
    def plate_(x0, x1, h0, h1, w):  # a shell of bone down the top of a limb
        u = np.linspace(0, 1, R(9, 5)); return tube(np.stack([x0 + (x1 - x0) * u, 0 * u, h0 + (h1 - h0) * u + 0.8 * np.sin(pi * u)], 1), w * (0.25 + 0.85 * np.sin(pi * (0.08 + 0.80 * u))), OLDB, 9, up=(0, 0, 1), flat=0.42)
    def spurs(st, m=OLDB): return [horn([(x, 0, h * 0.6), (x + 1.4, 0, h + l * 0.45), (x + 5.5, 0, h + l)], w, m, BONE, 7, 6) for x, h, l, w in st]
    def fem(): q = cords(46, ((0, 6.0), (0.12, 7.8), (0.4, 7.2), (0.85, 5.0), (1, 5.2)), 6.0); return q.add(goo([((45.5, 0, 0.2), (6.6, 6.0, 6.2))], wet(M, DK, HOT, -6, 7), 1.2, 0.8), plate_(6, 41, 6.2, 4.4, 4.6), *(spurs(((13, 7.0, 8, 2.3), (24, 6.8, 9, 2.4), (34, 5.6, 7, 2.1))) if not far() else []))
    def tib(): q = cords(44, ((0, 5.0), (0.15, 5.8), (0.5, 4.8), (1, 3.6)), 6.5); return q.add(goo([((43.6, 0, 0), (4.8, 4.4, 4.6))], wet(M, DK, HOT, -5, 5), 1.1, 0.7), horn([(-3, 0, 2), (-1, 0, 10), (5, 0, 17)], 3.3, OLDB, BONE, 8, 8), plate_(5, 38, 4.8, 3.2, 3.5), *(spurs(((18, 4.8, 6, 1.7), (30, 4.0, 5.5, 1.5))) if not far() else []))
    def tar():
        q = cords(20, ((0, 3.9), (0.3, 4.2), (1, 2.2)), 4.0); k = R(13, 6); P = smooth_path([(7, 0, 0.6), (20, 0, 1.9), (32, 0, 1.0), (42, 0, -1.2)], k); u = np.linspace(0, 1, k); b = tube(P, 4.3 * np.maximum(0.04, np.interp(u, [0, 0.25, 1], [0.85, 1, 0.03])), BONE, 10, up=(0, 1, 0), flat=0.46)
        b.tone(lambda x, y, z: (lambda w: (1, 1 - 0.65 * w, 1 - 0.62 * w))(1 - ss(9, 24, x))); q.add(b, horn([(3, 0, 3), (5, 0, 8), (10, 0, 11)], 1.9, OLDB, BONE, 7, 6))
        if fine(): q.add(tube([(10, 0, 3.9), (20, 0, 4.9), (31, 0, 3.3)], [0.3, 0.75, 0.15], GLOW.but(bias=1.2), 5))
        return q
    return dict(body=body(), abd=abd(), fang=fang(), fem=fem(), tib=tib(), tar=tar())


def ravagerleg():
    """A leg of blood drawn out hard: a thigh of twisted cords with barbs on its back, a spur at its knee, a shin that ends in a pale claw."""
    dk = look('RvBloodDk', 0.45); m = look('RvBlood', 0.5).mix(dk, 0.25, gloss=0.5); hi = look('RvBloodHi', 0.5); pale = look('RvClaw', 0.6)
    def cords(L, prof, twist, k=3):
        u = np.linspace(0, 1, R(16, 7)); n = sides(18, 9); t = np.arange(n) * tau / n; r = np.interp(u, *zip(*prof)); rows = [np.stack([np.full(n, L * a), b * (1 + 0.16 * np.cos(k * t + twist * a)) * np.cos(t), b * (1 + 0.16 * np.cos(k * t + twist * a)) * np.sin(t)], 1) for a, b in zip(u, r)]; q = skin(rows, m)
        def fn(x, y, z): a = min(1.0, max(0.0, x / L)); b = np.interp(a, u, r); c = (math.hypot(y, z) / max(0.1, b) - 0.84) / 0.32; w = 0.36 + 0.68 * c + 0.18 * (z / max(0.1, b)); return w, w * 0.9, w * 0.95
        return q.tone(fn)
    a = cords(44, ((0, 4.6), (0.10, 6.2), (0.30, 6.0), (0.62, 4.3), (0.90, 3.4), (1, 3.6)), 7.0)
    a.add(ball((0.5, 0, 0), (5.2, 5.6, 5.6), dk, 11, 7), goo([((43.6, 0, 0.4), (5.0, 4.6, 5.0)), ((42.6, 0, 3.2), (47.2, 0, 9.4), 2.6, 0.7)], wet(m, dk, hi, -5, 9), 1.2, 0.8))
    for i, (x, l, r) in enumerate(((9, 9.5, 2.3), (18, 12.6, 2.5), (27, 10.6, 2.1), (35, 8.0, 1.8))): h = float(np.interp(x / 44, (0.10, 0.30, 0.62, 0.90), (6.2, 6.0, 4.3, 3.4))); a.add(horn([(x, 0, h * 0.6), (x + 1.0, 0, h + l * 0.4), (x + 4.6, 0, h + l)], r, dk.mix(m, 0.35), hi, 6, 6)) if not far() or i % 2 else None
    b = cords(54, ((0, 3.4), (0.12, 4.4), (0.35, 3.6), (0.75, 2.2), (1, 1.6)), 8.0); b.add(horn([(50, 0, 0), (55, 0, 0.9), (59.5, 0, 0.4), (62, 0, -0.6)], 2.2, m, pale, 8, 7))
    for i, (x, l) in enumerate(((10, 6.4), (18, 5.4), (26, 4.4))): h = float(np.interp(x / 54, (0.12, 0.35, 0.75), (4.4, 3.6, 2.2))); a_ = 1 if i % 2 else -1; b.add(horn([(x, 0, -h * 0.5), (x + 1.2, a_ * 0.8, -h - l * 0.4), (x + 4.4, a_ * 1.2, -h - l)], 1.4, dk.mix(m, 0.35), hi, 6, 5)) if not far() else None
    if fine(): a.add(tube([(2, 1.5, 6.0), (14, 1.2, 6.6), (26, -0.6, 5.4), (40, 0.4, 4.2)], [0.2, 0.7, 0.6, 0.2], shine(hi, 0.5, 0.8), 5, up=(0, 0, 1), flat=0.5)); b.add(tube([(4, 0.8, 4.4), (16, -0.4, 4.0), (30, 0.3, 2.9)], [0.2, 0.55, 0.15], shine(hi, 0.45, 0.8), 5, up=(0, 0, 1), flat=0.5))
    return dict(legU=a.scale(1, 0.70, 0.76), legL=b.scale(1, 0.74, 0.80))


BONE_ = Mat(0.86, 0.79, 0.66, 0.35); OLD = Mat(0.52, 0.42, 0.34, 0.2); RED = rgb(0.72, 0.05, 0.11, 0.7); DEEP = rgb(0.24, 0.012, 0.04, 0.6); HI = rgb(1.0, 0.25, 0.30, 0.8); PIT_ = on(Mat(0.05, 0.005, 0.012, 0.2), 0.4); EYE_ = lit(1.0, 0.16, 0.18, bias=1.4)


def totem_heart(k): lo, h = heart_(rgb(1.0, 0.20, 0.28), rgb(0.55, 0.04, 0.09), rgb(1.0, 0.66, 0.66), rgb(0.30, 0.01, 0.05), k); return lo.add(h).move(0, 0, -14.5).scale(k)


def totem_roots(n, far_, r):
    q = Part()
    for i in range(n):
        a = i * tau / n + 0.3; l = far_ * (0.75 + 0.45 * rnd(i, 2)); w = 0.5 * (rnd(i, 4) - 0.5); f = lambda d, z, k=0.0: (d * math.cos(a + k * w), d * math.sin(a + k * w), z)
        q.add(horn([f(5, 15), f(l * 0.34, 8.0), f(l * 0.7, 2.4, 0.7), f(l, 0.3, 1.6)], r, RED.mix(DEEP, 0.35), RED, 8, 9))
        if not far(): a2 = a + 0.5 * tau / n; d = np.array([math.cos(a2), math.sin(a2), 0]); q.add(block(d * (far_ * 0.56) + (0, 0, 1.6), (6.5, 5.0, 1.5), Mat(0.20, 0.22, 0.27, 0.1), 7 + i, 0.5).warp(lambda x, y, z: (x, y, z + 0.34 * (x * d[0] + y * d[1] - far_ * 0.45))))
    return q


def bloodtotem():
    """Heartgrip: a giant arm of blood out of the floor, its wrist 60 up, the hand that shuts on a heart (palm, three bones a finger), and the small hands that come up
    under whoever it holds: open, shut, and the arm they are on."""
    W_ = lambda a, b: wet(RED, DEEP, HI, a, b, 0.75)
    def arm():
        dr = [((x, y, z), (x * 1.05, y * 1.05, z - l), 1.5, 0.9) for x, y, z, l in ((11, 5, 44, 12), (9, -8, 50, 14), (-10, 6, 46, 12), (3, 12, 38, 11), (-4, -12, 42, 13))] + [((x, y, z), 1.9) for x, y, z in ((11.5, 5.2, 31), (9.4, -8.4, 35), (-10.5, 6.3, 33), (3.1, 12.6, 26), (-4.2, -12.6, 28))]
        q = goo([((0, 0, -6), (0, 0, 14), 17, 12.5), ((0, 0, 14), (1, 0, 36), 12.5, 13.4), ((1, 0, 36), (0, 0, 60), 13.0, 7.6), ((5, 7, 30), (4, 5, 52), 6.0, 3.6), ((5, -7, 28), (4, -5, 50), 6.4, 3.6), ((-7, 0, 30), (-4, 0, 54), 6.6, 3.8)] + (dr if not far() else []), W_(-2, 66), 1.8, 1.5, run=0.5)
        for j in range(5): K = R(30, 10); u = np.linspace(0, 1, K); g = j * tau / 5 + 3.4 * u; rr = np.interp(u, [0, 0.25, 0.6, 1], [18.5, 13.6, 14.4, 8.6]); q.add(tube(np.stack([rr * np.cos(g), rr * np.sin(g), -2 + 62 * u], 1), np.interp(u, [0, 0.5, 1], [2.7, 1.7, 0.9]), (RED, DEEP.mix(RED, 0.3))[j % 2], 7))
        if fine(): q.add(*[horn([(12 * math.cos(a), 12 * math.sin(a), z), (17 * math.cos(a), 17 * math.sin(a), z + 3), (19 * math.cos(a), 19 * math.sin(a), z + 9)], 2.2, DEEP.mix(RED, 0.5), BONE_, 7, 7) for a, z in ((0.5, 20), (1.9, 33), (3.0, 22), (4.2, 36), (5.3, 24))])
        return q
    def palm():
        q = goo([((-3, 0, 0), (6, 0, 0), 7.4, 8.0), ((12, 7.0, -0.5), (8.5, 6.4, 5.2)), ((12, -7.0, -0.5), (8.5, 6.4, 5.2)), ((12, 0, -1), (9, 8, 5.4)), ((3, -8, 2.5), (8, -13, 4.5), 5.6, 4.6)], W_(-9, 9), 1.5, 1.4, run=0.25)
        q.add(*[ball((19.5, y, -2.4), (3.6, 3.6, 3.0), BONE_.mix(RED, 0.15), 10, 7) for y in (-10.5, -3.5, 3.5, 10.5)], *[tube(smooth_path([(-2, y * 0.3, -7.4), (9, y * 0.8, -6.4), (18, y, -4.6)], R(9, 5)), 1.2, HI.mix(RED, 0.5), 6) for y in (-10.5, -3.5, 3.5, 10.5)]); return q
    def seg(l, r0, r1, nail=False):
        if nail: return horn([(-1, 0, 0), (l * 0.45, 0, -0.8), (l * 1.0, 0, 1.0), (l * 1.35, 0, 4.2)], r0, RED, BONE_, 10, 10).add(ball((0, 0, 0), r0 * 1.02, RED, 10, 7))
        q = goo([((0, 0, 0), (l, 0, 0), r0, r1), ((l * 0.45, 0, 0.9), (l * 0.36, r0 * 0.96, r0 * 0.9))], W_(-r0, r0), 1.1, 0.8); return q.add(ball((l, 0, -r1 * 0.5), (r1 * 0.85, r1 * 0.8, r1 * 0.72), BONE_.mix(RED, 0.2), 9, 6))
    def limb():  # (a small one's arm, 20 long from the floor to its wrist)
        q = tube([(20 * u, 0, 0) for u in np.linspace(0, 1, R(9, 4))], np.interp(np.linspace(0, 1, R(9, 4)), [0, 0.3, 0.55, 1], [5.4, 3.9, 4.2, 3.0]), RED.mix(DEEP, 0.25), 11)
        for j in range(3): K = R(12, 5); u = np.linspace(0, 1, K); w = j * tau / 3 + 2.6 * u; r = np.interp(u, [0, 0.3, 0.55, 1], [5.5, 4.0, 4.3, 3.0]); q.add(tube(np.stack([20 * u, r * np.cos(w), r * np.sin(w)], 1), np.interp(u, [0, 1], [1.5, 0.7]), (RED, HI.mix(RED, 0.55))[j % 2], 6))
        return q
    kept = weapon_brawler.wrist; weapon_brawler.wrist = lambda: Part()  # (they have an arm of their own)
    small = lambda c, s, t, l: weapon_brawler.hand(c, s, t, l).move(15, 0, 0).scale(0.62)
    made = dict(arm=arm(), roots=totem_roots(10, 42, 5.6), palm=palm(), seg0=seg(16, 5.0, 4.5), seg1=seg(13, 4.5, 3.9), seg2=seg(12, 4.0, 1, True), heart=totem_heart(0.92), grab=small(0.30, 0.20, 0.95, -0.05), clench=small(0.98, 0.06, 0.55, 0.25), limb=limb())
    weapon_brawler.wrist = kept; return made


def sapling():
    """A thorned stem out of four roots; the cup on it holds a bulb of thin skin that fills with blood."""
    st = lighter(look('BgStem', 0.35), 0.04); lf = look('BgLeaf', 0.45); red = Mat(0.85, 0.16, 0.25, 0.9); wet_ = look('BgWet', 0.9); deep = look('BgDeep', 0.5)
    P = smooth_path([(0, 0, 0), (-1.4, 0.8, 4.4), (-2.4, 1.0, 9.4), (-1.2, 0.2, 14.0), (0, 0, 17.6)], R(14, 6)); w = np.linspace(0, 1, len(P)); q = tube(P, np.interp(w, [0, 0.12, 0.5, 0.9, 1], [2.6, 1.9, 1.45, 1.7, 2.6]), st, 9, up=(0, 1, 0))
    for i in range(5): a = i * tau / 5 + 0.5; l = 7.6 + 2.6 * rnd(i, 3); q.add(horn([(0, 0, 2.4), (math.cos(a) * l * 0.45, math.sin(a) * l * 0.45, 1.8), (math.cos(a + 0.2) * l * 0.8, math.sin(a + 0.2) * l * 0.8, 0.5), (math.cos(a + 0.35) * l, math.sin(a + 0.35) * l, 0.1)], 1.5, st, lf, 6, 7))
    if not far():
        q.add(tube([(-0.2 + 1.7 * math.cos(9 * k) - 2.0 * math.sin(pi * k) , 1.7 * math.sin(9 * k) + 0.7 * math.sin(pi * k), 1.5 + 15 * k) for k in np.linspace(0, 1, R(22, 10))], 0.42, on(lf.mix(red, 0.4), 0.3), 5))
        for i, (z, a) in enumerate(((4.5, 0.4), (7, 2.6), (9.6, 4.6), (12, 1.2), (13.6, 3.4))): k = int(np.argmin(np.abs(P[:, 2] - z))); d = np.array([math.cos(a), math.sin(a), 0.0]); q.add(horn([P[k] + d, P[k] + d * 2.8 + (0, 0, 0.5), P[k] + d * 3.8 + (0, 0, 1.6)], 0.62, st, wet_, 5, 5))
    def leaf(at, a, l, wd, m, droop=0.5):
        g = [[(l * u, (v - 0.5) * 2 * wd * math.sin(pi * min(1, 0.10 + 0.9 * u ** 0.75)) ** 0.9, 2.2 * math.sin(u * 2.4) - droop * l * u * u + 1.6 * abs(v - 0.5)) for v in np.linspace(0, 1, 5)] for u in np.linspace(0, 1, R(8, 4))]
        z = surf(np.array(g), m, 0.30, darker(m, 0.3), False, np.array([l / 2, 0, -30.0]), walls='tbs')
        if fine(): z.add(tube([(l * u, 0, 2.2 * math.sin(u * 2.4) - droop * l * u * u + 0.12) for u in np.linspace(0, 0.94, 7)], [0.3, 0.28, 0.25, 0.2, 0.16, 0.12, 0.05], on(wet_.mix(lf, 0.5), 0.8), 4))
        return z.turn('z', a).move(*at)
    q.add(leaf((-1.6, 0.8, 7.4), 1.9, 9.0, 2.7, lf), leaf((-1.8, 0.4, 10.4), -1.7, 8.2, 2.5, lf.mix(red, 0.2)), leaf((-1.4, 0.4, 12.4), 3.5, 7.0, 2.2, lf))
    q.add(lathe([(0, 2.4), (0.8, 3.9), (1.9, 4.6), (2.1, 3.8), (1.2, 0.4)], st.mix(lf, 0.3), 12, True, True).aim((0, 0, 16.8), (0, 0, 1), (1, 0, 0)))
    pt = leaf((0, 0, 0), 0, 9.4, 2.5, lf.mix(red, 0.15), 0.12).turn('y', -0.62)
    if fine(): pt.add(horn([(7.2, 0, 6.2), (8.8, 0, 8.6), (8.8, 0, 11.0)], 0.6, lf, wet_, 5, 5))
    drop_ = lambda k: [(0, 0.05), (0.5, 2.6 * k), (2.0, 5.2 * k), (4.6, 7.2 * k), (7.8, 7.9 * k), (11.0, 7.0 * k), (13.6, 4.6 * k), (15.4, 2.2 * k), (17.0, 0.9 * k), (18.8, 0.05)]
    sk = lathe(drop_(1.0), wet_.mix(red, 0.35).but(alpha=0.30, gloss=1.0, bias=0.6), 18, True, True).aim((0, 0, 0), (0, 0, 1), (1, 0, 0)); 
    if fine():  # veins up its skin, the glint on it
        sk.add(*[tube([(1.012 * k * math.cos(a + 0.05 * z), 1.012 * k * math.sin(a + 0.05 * z), z) for z, k in drop_(1.0)[1:-1]], [0.12, 0.34, 0.34, 0.28, 0.24, 0.22, 0.2, 0.1], on(lf.mix(red, 0.4), 1.0), 4) for a in np.arange(6) * tau / 6 + 0.3])
        sk.add(ball((0, 0, 0), (0.2, 0.9, 2.1), lit(1, 0.93, 0.94, 0.85, 1.8), 8, 6).turn('x', 0.35).aim((5.6, 4.6, 11.2), (0.8, 0.6, 0.35), (0, 0, 1)))
    bl = lathe([(a, r * 0.90) for a, r in [(0.4, 0.05), (0.8, 2.6), (2.1, 5.2), (4.6, 7.2), (7.8, 7.9), (11.0, 7.0), (13.4, 4.5), (15.0, 2.0), (15.8, 0.05)]], red.but(gloss=0.6), 18, True, True).aim((0, 0, 0), (0, 0, 1), (1, 0, 0)); bl.tone(lambda x, y, z: 0.62 + 0.42 * z / 12)
    return dict(stem=q, petal=pt, bulb=sk, blood=bl)


def clotcrystal():
    """A six-sided crystal of clot, 35 long, smaller ones grown out of its waist; the light in it; the cracks as it takes shots."""
    red, mid, li, pale, edge = [look(k, 0.5) for k in ('CryRed', 'CryMid', 'CryLit', 'CryPale', 'CryEdge')]
    def gem(a, b, r, seed, n=6, waist=0.12):
        """From -a to b along x."""
        g = np.random.RandomState(seed); t = np.arange(n) * tau / n + 0.26; k = 1 + 0.18 * (g.rand(n) - 0.5); o = lambda x, w, j: np.stack([x + j * (g.rand(n) - 0.5), w * r * k * np.cos(t), w * r * k * np.sin(t)], 1)
        q = skin([o(-a, 0.03, 0), o(-a * 0.48, 0.80, a * 0.18), o(0, 1.0, 1.0), o(b * 0.50, 0.90, b * 0.20), o(b, 0.03, 0)], red)
        q.m = [(mid, red, red.mix(li, 0.45), mid.mix(red, 0.3), mid.mix(red, 0.6), red.mix(li, 0.15))[(i % n + 2 * (i // n)) % 6] for i in range(len(q.f))]
        return edged(q, 0.22 * min(1, (r + 3) / 11), li.mix(pale, 0.25), 12)
    b = gem(17, 18, 8.6, 3)
    T = b.tree()
    for i, (x, a, l, r, back) in enumerate(((-3, 0.9, 11, 3.4, -0.5), (1, 2.5, 9, 3.0, 0.35), (-5, 3.9, 12, 3.6, -0.7), (3, 5.3, 8, 2.7, 0.5), (-7, 5.0, 8, 2.6, -1.0), (-6, 1.9, 7.5, 2.4, -0.9)) if not far() else ((-3, 0.9, 11, 3.6, -0.5), (-4, 3.6, 11, 3.6, -0.6))):
        d = np.array([back, math.cos(a), math.sin(a)]); b.add(gem(4, l, r, 20 + i).aim((x, 5.2 * math.cos(a), 5.2 * math.sin(a)), d, (1, 0, 0)))
    v = Part()
    for i, (a, w) in enumerate(((0.9, 1.0), (2.3, 0.8), (4.2, 0.8)) if not far() else ((1.2, 1.2),)):
        P = []
        for x in np.linspace(-12, 13.5, R(9, 5)): h = T.ray_cast(Vector((x, 60 * math.cos(a), 60 * math.sin(a))), Vector((0, -math.cos(a), -math.sin(a)))); P.append(np.array(h[0]) + 0.12 * np.array([0, math.cos(a), math.sin(a)]) + np.array([0, -math.sin(a), math.cos(a)]) * 0.8 * math.sin(x * 0.9 + i))
        v.add(tube(P, 0.62 * w * np.sin(np.linspace(0.12, pi - 0.12, len(P))), on(lit(*pale.rgb), 1.6), 4, up=(0, math.cos(a), math.sin(a)), flat=0.5))
    out = dict(body=b, vein=v)
    for i, (x, a, w) in enumerate(((6, 1.6, 1), (-6, 0.6, -1), (2, 2.7, 1), (10, 0.4, -1))):
        P = []
        for k in np.linspace(0, 1, R(8, 5)):
            aa = a + (k - 0.5) * 2.2 * w; h = T.ray_cast(Vector((x + 7 * (k - 0.5) + 2.0 * math.sin(k * 17 + i), 60 * math.cos(aa), 60 * math.sin(aa))), Vector((0, -math.cos(aa), -math.sin(aa))))
            if h[0] is not None: P.append(np.array(h[0]) + 0.14 * np.array([0, math.cos(aa), math.sin(aa)]))
        z = tube(P, 0.75 * np.sin(np.linspace(0.15, pi - 0.15, len(P))), on(edge, 1.8), 4, up=(0, math.cos(a), math.sin(a)), flat=0.4); out['crack%d' % i] = z.add(tube([p * (1, 1.004, 1.004) for p in P], 0.26 * np.sin(np.linspace(0.1, pi - 0.1, len(P))), on(lit(1, 0.9, 0.92), 2.4), 4, up=(0, math.cos(a), math.sin(a)), flat=0.4)) if fine() else z
    return out


def bloodwall():
    """A hand of the Blood Wall, clawed, running with the blood it's made of: the palm, the two bones of a finger and its claw (a finger bends at each)."""
    m, dk, hi = look('VbMid', 0.75), look('VbDeep', 0.6), look('VbHot', 0.8); pale = CREAM.mix(hi, 0.35); cell = 1.15
    k4 = [(15.0, y, 1.6 - 0.03 * y * y) for y in (-7.2, -2.5, 2.4, 7.0)]; prims = [((-9, 0, 0), (3, 0, 0.4), 5.6, 6.0), ((6, 0, 0.4), (6.6, 8.4, 4.6))] + [((4, y * 0.55, 1.0), (x, y, z), 3.4, 3.5) for x, y, z in k4] + [((1, 5.0, -0.6), (6.4, 9.6, -2.2), 4.2, 3.8)]
    prims += [((7, -3.0, -3), (6.2, -3.2, -10.5), 1.9, 0.7), ((1, 2.4, -3.6), (0.2, 2.6, -13.0), 2.1, 0.8), ((11, 3.6, -1.6), (10.6, 3.8, -7.4), 1.5, 0.6), ((-5, -1.6, -4), (-5.6, -1.6, -11.6), 1.7, 0.7)]  # (what runs off it)
    palm = goo(prims, wet(m, dk, hi, -7, 6.4), cell, 1.1, run=0.16)
    if not far():
        for x, y, z in k4:  # the cords over the back of it, to each knuckle
            palm.add(tube(smooth_path([(-7, y * 0.3, 5.4), (2, y * 0.5, 6.9), (9, y * 0.82, 6.1), (x + 0.6, y, z + 3.6)], R(12, 6)), [0.5, 0.8, 0.95, 1.0, 1.0, 1.0, 1.0, 0.95, 0.9, 0.8, 0.6, 0.3][:R(12, 6)] if R(12, 6) == 12 else 0.8, m.mix(hi, 0.3), 5))
    bone = lambda l, r0, r1, drip: goo([((0, 0, 0), r0 * 1.06), ((0, 0, 0), (l, 0, 0), r0, r1), ((l, 0, 0), r1 * 1.10), ((l * 0.45, 0, -r1 * 0.6), (l * 0.40, 0.3, -r1 - drip), 1.1, 0.5)], wet(m, dk, hi, -4, 3.4), cell, 0.7, run=0.10)
    claw = horn([(-1.0, 0, 0), (3.6, 0, 0.7), (8.2, 0, 0.2), (12.6, 0, -2.0), (15.4, 0, -5.2)], 2.9, m, pale, 9, 11, 0); claw.add(ball((0, 0, 0), 2.9, m, 10, 7))
    return dict(palm=palm, knuckle=bone(10.5, 3.5, 3.0, 4.2), joint=bone(8.5, 3.1, 2.6, 3.4), claw=claw)


def harvestorb():
    """All that blood drawn up into one ball, 20 round: currents winding round it, dark between them, loops of it thrown off and falling back."""
    core, mid, rim = look('HvCore', 0.55), look('HvMid', 0.55), look('HvRim', 0.6); ca, cb, cc = [np.array(k.rgb) for k in (core.mix(mid, 0.08), mid.mix(core, 0.42), rim.mix(mid, 0.35))]
    def flow(p): x, y, z = p; w = math.atan2(y, x) + 2.4 * z + 0.55 * math.sin(3.1 * z + 2 * x) + 0.4 * math.sin(4 * y + 1.3 * z); return 0.5 + 0.5 * math.sin(4 * w + 1.4 * math.sin(2.2 * x + 3 * y * z)), 0.5 + 0.5 * math.sin(9 * w + 2.5 * z)
    k = R(26, 11); n = sides(44, 18); b = ball((0, 0, 0), 1.0, mid, 44, 27)
    def bump(x, y, z): a, c = flow((x, y, z)); r = 19.3 + 1.3 * a + 0.35 * c * a; return x * r, y * r, z * r
    o = b.own()
    for i, p in enumerate(b.v): a, c = flow(p); s = ss(0.16, 0.86, a); col = ca + (cb - ca) * s + (cc - cb) * ss(0.86, 1.0, a) * c; o[i, :3] = col / np.array(mid.rgb)
    b.warp(bump); b.m = [mid] * len(b.f)
    if not far():
        for i in range(11):  # crests of it whipped off along the current
            z = 1.7 * (i + 0.5) / 11 - 0.85; a = i * 2.4; l = 0.42 + 0.25 * rnd(i, 7); h = 3.0 + 4.0 * rnd(i, 5); f = lambda k, r: np.array([math.sqrt(1 - z * z) * math.cos(a + k), math.sqrt(1 - z * z) * math.sin(a + k), z + 0.12 * k]) * r
            b.add(horn([f(0, 17.5), f(l * 0.35, 19.6 + h * 0.25), f(l * 0.75, 20.5 + h * 0.7), f(l * 1.1, 21 + h), f(l * 1.35, 20.4 + h * 0.8)], 2.7, mid.mix(core, 0.5), rim, 8, 11))
    dr = Part()
    for i in range(18 if not far() else 9):
        a = i * tau * 0.381966; z = 1.5 * rnd(i, 2) - 0.75; r = 25.5 + 5.5 * rnd(i, 4); s = 0.7 + 1.1 * rnd(i, 6) ** 2; c = math.sqrt(1 - z * z); p = np.array([r * c * math.cos(a), r * c * math.sin(a), r * z]); dr.add(lathe([(-s * 1.2, 0.05), (-s * 0.9, s * 0.6), (0, s), (s * 0.9, s * 0.72), (s * 2.2, s * 0.3), (s * 3.6, 0.05)], mid.mix(rim, 0.3 + 0.4 * rnd(i, 8)), 8, True, True, 5).aim(p, (math.sin(a), -math.cos(a), 0.15), (0, 0, 1)))
    return dict(ball=b, drops=dr)


W = lambda g: (lambda out, name: write_model(out, name, g, free=PIECES))
STONES = dict(RuneGolem=W(golem(RUNIC, 'rune')), StoneColossus=W(golem(EARTH, 'earth')), BasaltGolem=W(golem(BASALT, 'basalt')), StoneSentinel=W(golem(SAND, 'slab')), RockGlove=W(rockglove), Meteor=W(meteor), CaveIn=W(cavein),
    BloodGolem=W(bloodgolem), BloodWidow=lambda out, name: write_model(out, name, bloodwidow, free=WIDOW), RavagerLeg=W(ravagerleg), BloodHeart=W(bloodheart), BloodTotem=W(bloodtotem), BloodSapling=W(sapling), ClotCrystal=W(clotcrystal), BloodWall=W(bloodwall), HarvestOrb=W(harvestorb))

if __name__ == '__main__': main(STONES)

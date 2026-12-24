"""Models, rigs and animates both kinds of Shiv in Blender: writes Shiv.blend (hooded) and TwinShiv.blend (a shank in each hand), which export.py
turns into the game's meshes. One skeleton and one set of clips.
  python Tools/Blender/shiv.py [Shiv|TwinShiv]       then  python Tools/Blender/export.py Tools/Blender/Shiv.blend     (as guard.py)
The lineup's Shiv (WardenLineup), but its hood is round and a darker grey; and its Twin Shanks: wiry and shirtless, a red headband, tattoos, his
jumpsuit knotted at the waist."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from prisonfolk import *
import lineup

# --- the materials; the game gives them their colours of the moment (Game/Views/Models/ShivModel.cs) ---
SKIN = (0.78, 0.47, 0.29); COMMON = dict(Skin=SKIN, Boot=(0.03, 0.03, 0.035), Sole=(0.05, 0.05, 0.06), Tape=(0.75, 0.7, 0.58), Blade=(0.7, 0.75, 0.8))
MATS = dict(Hoodie=(0.27, 0.27, 0.27), Trim=(0.16, 0.16, 0.165), String=(0.75, 0.73, 0.66), Pants=(0.07, 0.07, 0.09), Shade=(0.006, 0.005, 0.008), Glow=(1.0, 1.0, 0.9), **COMMON)
TWIN = dict(Suit=(0.8, 0.22, 0.03), Dark=(0.5, 0.14, 0.03), Ink=(0.05, 0.1, 0.25), Band=(0.55, 0.02, 0.02), Buzz=(0.2, 0.12, 0.09), Stubble=(0.42, 0.25, 0.17), Brow=(0.045, 0.02, 0.012), Eye=(0.9, 0.88, 0.8), Pupil=(0.02, 0.015, 0.012), Mouth=(0.12, 0.03, 0.03), **COMMON)
SHINE = dict(Blade=(0.22, 1), Eye=(0.2, 0), Boot=(0.4, 0))

LEAN = 0.9  # the shank in his left hand, from square in the fist toward the knuckles; the other is held the other way up, square
BODY = Folk(15.0, broad=0.9, reach=21.8, hand=1.0, grip=1.0, foot=6.6, hem=5.0, gap=4.2, wide=0.92, lean=(LEAN, 0)); HIP = BODY.hip


def blade(f, long):
    """A length of steel ground to an edge and a point: along f's z, its edge toward x."""
    def at(l):
        rows = [(2.2, 1.4, -1.4, 0.6), (5, 2.2, -1.75, 0.7), (long * 0.38, 2.0, -1.7, 0.65), (long * 0.4, 1.95, -1.25, 0.65), (long * 0.62, 1.7, -1.2, 0.55), (long * 0.82, 1.1, -0.8, 0.4), (long + 3, 0.1, 0.0, 0.03)]; rows = [rows[i] for i in ((0, 1, 2, 3, 4, 5, 6), (0, 1, 4, 6), (0, 2, 6))[l]]
        P = np.array([f.w(*p) for z, x, y, th in rows for p in ((x, 0, z), ((x + y) / 2 - 0.2, th, z), (y, 0, z), ((x + y) / 2 - 0.2, -th, z))]); T = clay.quads(len(rows), 4, False, True); mid = P[T].mean(1); n = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); q = f(mid); out = np.stack([q[:, 0] - 0.1, q[:, 1] * 6, q[:, 2] * 0], 1) @ f.R.T
        return clay.Mesh(P, np.where((np.einsum('ij,ij->i', n, out) < 0)[:, None], T[:, ::-1], T))
    return Made(at)


def shanks(t, twin):
    """His blades' rows: the left one points ahead, the right one out of the bottom of his fist."""
    q = BODY.hold(1, LEAN); frames = [('L', clay.Fr(q.o, R=q.R), 22.5)]; w = BODY.hold(-1); rows = []
    if twin: frames.append(('R', clay.aim(w.o, -w.R[:, 2], AD * V(1, -1, 1)), 17.0))
    for s, f, long in frames: parts.shank(t, s, f, long); rows += [('Grip' + s, 'Tape', t.f[s + 'Grip'], (110, 36, 12), 'fist' + s, dict(h=0.2, apart=True)), ('Blade' + s, 'Blade', blade(f, long), (9, 9, 9), 'fist' + s, dict(apart=True))]
    return rows


def hooded():
    t = Take(); p = BODY.p; H = p.hip; R = BODY; front = V(-1, 0, 0); O = parts.INK; lin = np.linspace
    for k in (-1, 1): parts.boot(t, 'Boot' + 'RL'[k > 0], p.feet[k > 0], k, k=0.94, top=7.0, laces=False)
    legs = parts.trousers(t, p, O, (4.5, 3.8, 3.0), gap=4.2, wide=0.92, hem=5.0, bag=0.6, seed=71, end=0.5); shirt = parts.shirt(t, p, O, R.wrists(), broad=0.9, seed=72, name='Hoodie', cuff=O, r=(3.7, 3.2, 2.7), bend=((-1, -0.1, 0), (-1, 0.1, 0)), tuck=0.55, reach=21.8)
    mid = HIP - 0.4; trunk = lambda P: parts.any_(shirt.torso(P), legs(P)); cuffs = lambda P: np.minimum(t.f['HoodieCuffL'](P), t.f['HoodieCuffR'](P)); h = p.head(21.4, 0.98, 0.8)
    def rib(P): q = H(P); a = np.arctan2(q[:, 1], q[:, 0]); return parts.smax(trunk(P) - 0.75 - 0.1 * np.sin(a * 24), np.abs(q[:, 2] + 0.4) - 1.7, 0.35)
    def at(P): q = h(P); return q, np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1)
    def outer(P):  # a round hood, slumped behind, its hem on his shoulders
        q, Q = at(P); d = clay.ell(Q, (-0.8, 0, 1.1), (7.6, 7.0, 7.9)); d = clay.smin(d, clay.ell(Q, (-5.6, 0, -1.6), (4.2, 5.0, 5.0)), 2.6); return clay.smin(d, clay.loft(q, [(-9.6, -1.8, 0, 8.4, 9.6), (-7.4, -1.4, 0, 7.4, 8.0), (-4.4, -1.0, 0, 6.6, 6.6)], 0.8), 1.6)
    def hood(P):
        q, Q = at(P); d = outer(P); lip = clay.ell(Q, (6.4, 0, -0.6), (5.2, 4.7, 6.2)); d = clay.smin(d, np.sqrt(np.maximum(np.abs(lip) - 0.1, 0) ** 2 + np.maximum(np.abs(d) - 0.2, 0) ** 2) - 0.85, 0.5)
        return clay.cut(clay.cut(d, lip, 0.35), clay.ell(Q, (1.6, 0, -0.4), (5.6, 4.8, 6.0)), 0.3) - 0.24 * np.sin(q[:, 0] * 1.5 + 1.4 * np.sin(q[:, 2] * 0.6)) * clay.step(1, -2, q[:, 0]) * clay.step(-9, -5, q[:, 2])
    def dark(P): _, Q = at(P); return clay.smin(clay.ell(Q, (-0.4, 0, 0.4), (5.5, 4.75, 5.7)), clay.ell(Q, (1.4, 0, -3.2), (3.7, 3.5, 3.3)), 1.6)
    eyes = Laid(dark, front, lambda l: [disc(h.w(14, k * 1.95, 0.55), 1.0, (10, 6, 4)[l], V(0, k * 1.3, 0.55), V(0, -k * 0.2, 0.5)) for k in (-1, 1)], 0.15)
    pocket = Laid(shirt.torso, front, lambda l: [[[(30, y * (1 - 0.22 * u), HIP + 1.9 + 5.2 * u) for u in (0, 0.5, 1)] for y in lin(-5.4, 5.4, 7 if l == 0 else 3)]], 0.3); strings = Laid(shirt.body, front, lambda l: [bar([(30, k * (2.2 + 0.1 * z), HIP + 12.6 - z) for z in lin(0, 4.4 + k * 0.6, 4 if l == 0 else 2)], 0.34, (0, 1, 0)) for k in (-1, 1)], 0.5)
    return [('Top', 'Hoodie', shirt, (1300, 440, 170), R.top, dict(cuts=[(above(mid + 0.4), 0), (cuffs, 0.5), (hood, 0.5)])), ('Legs', 'Pants', legs, (760, 240, 76), R.legs, dict(cuts=[(below(mid), 0)], keep=lambda c: c[:, 2] > BODY.hem - 0.2)), ('Hem', 'Trim', rib, (260, 80, 28), 'pelvis', dict(h=0.24, cuts=[(shirt.torso, 0.5)])),
            ('Cuffs', 'Trim', cuffs, (200, 60, 0), R.cuffs, dict(h=0.2)), ('Pocket', 'Trim', pocket, (9, 9, 0), R.torso, {}), ('Strings', 'String', strings, (9, 9, 0), 'chest', {}),
            ('Hood', 'Hoodie', hood, (1100, 320, 86), R.neck, dict(h=0.24, cuts=[(shirt.torso, 0.5)])), ('Face', 'Shade', dark, (150, 50, 20), 'head', dict(h=0.3, keep=lambda c: h(c)[:, 0] > 1.0)), ('Eyes', 'Glow', eyes, (9, 9, 9), 'head', {}),
            ('HandL', 'Skin', R.fist(1), (400, 110, 22), R.fists, dict(h=0.16, cuts=[(cuffs, 0.3), (shirt, 0.3)])), ('HandR', 'Skin', R.palm(-1), (400, 120, 24), R.fists, dict(h=0.16, cuts=[(cuffs, 0.3), (shirt, 0.3)])), *shanks(t, False), *boot_rows(t, legs, R)]


def twinned():
    t = Take(); p = BODY.p; H, C = p.hip, p.chest; R = BODY; front = V(-1, 0, 0); O = parts.INK; A = R.arm; w = A.up + A.fore; smin, ell = clay.smin, clay.ell; lin = np.linspace
    for k in (-1, 1): parts.boot(t, 'Boot' + 'RL'[k > 0], p.feet[k > 0], k, k=0.94, top=7.2, laces=False)
    legs = parts.trousers(t, p, O, (4.6, 3.9, 3.1), gap=4.2, wide=0.92, hem=5.0, bag=0.7, seed=81, end=0.55)
    def torso(P):
        q = C(P); Q = np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1); d = clay.loft(q, [(-3, 0, 0, 5.4, 7.2), (1.0, 0.2, 0, 5.1, 6.7), (5, 0.3, 0, 5.3, 7.2), (9.4, 0.2, 0, 6.0, 9.0), (13.0, -0.4, 0, 5.0, 8.6), (16.0, -0.7, 0, 3.6, 4.8)], 0.9)
        d = smin(smin(d, ell(Q, (3.6, 3.5, 10.4), (2.7, 3.6, 2.5)), 0.8), ell(Q, (-3.0, 4.4, 9.6), (3.0, 4.0, 5.2)), 1.4); d = smin(smin(d, clay.cap(Q, (-0.4, 1.6, 17.6), (-0.8, 8.0, 14.6), 1.9, 1.9), 1.4), clay.cap(Q, (3.6, 0.8, 14.9), (1.2, 7.4, 15.1), 0.6, 0.5), 0.5)
        for z in (1.4, 3.6, 5.8): d = smin(d, ell(Q, (4.6, 1.4, z), (1.35, 1.3, 1.05)), 0.3)
        return d + 0.3 * np.exp(-(q[:, 1] / 0.5) ** 2) * (np.abs(q[:, 0]) > 2) * (q[:, 2] < 13)
    def skin(P):
        d = torso(P)
        for k in (-1, 1): d = smin(d, parts.muscle(P, A.at(0, k=k), A.at(A.up, k=k), A.at(w, k=k), 3.75, X), 1.0)
        return d
    lineup.waistband(t, H, lambda P: parts.any_(torso(P), legs(P)), O, 0.92); h = p.head(21.6, 0.95, 1.0); parts.head(t, h, O, brow=0.8, mouth='smirk', jaw=0.9, nose=1.1, neck=0.82, lids=0.25); face = t.f['Head']; roll = t.f['Rolled']; mid = HIP - 0.2
    def band(P): q = h(P); return clay.smax(ell(q, (-0.5, 0, 1.6), (6.35, 5.85, 5.95)) - 0.2, np.abs(q[:, 2] - 3.5 - 0.08 * q[:, 0]) - 1.15, 0.3)
    def rag(P):
        d = np.full(len(P), 99.0, np.float32)
        for k in (-1, 1): a = clay.aim(A.at(w - 2.4, k=k), AD * V(1, k, 1), X); q = a(P); d = np.minimum(d, clay.smax(skin(P) - 0.35 - 0.2 * np.abs(np.sin(q[:, 2] * 1.7)), np.maximum(np.abs(q[:, 2]) - 2.6, np.hypot(q[:, 0], q[:, 1]) - 4.5), 0.3))
        return d
    def tail(k): return Made(lambda l: ribbon([h.w(-6.6, 0.4, 3.2), h.w(-9.2, 0.4 + k * 1.1, 3.6), h.w(-12, 0.4 + k * 2.0, 2.6), h.w(-15 - k, 0.4 + k * 2.6, 2.6 - k * 0.8)][:: 1 if l == 0 else 3], (0.8, 1.0, 1.15, 1.3)[:: 1 if l == 0 else 3], V(0, 0.25, 1)))
    snake = Laid(torso, front, lambda l: [bar([(30, 1.2 * math.sin(z * 1.05) + (z - 8) * 0.55, HIP + z) for z in lin(4.2, 13.6, 12 if l == 0 else 6)], 0.5, (0, 1, 0))], 0.1)
    def rings(k): return Laid(skin, -AN * V(1, k, 1), lambda l: [bar([A.at(s, x, 6, k) for x in lin(-2.6, 2.6, 6 if l == 0 else 3)], g, AD * V(1, k, 1)) for s, g in ((A.up * 0.52, 0.55), (A.up * 0.72, 0.28))[: 2 if l == 0 else 1]], 0.1, 7)
    rows = [('Body', 'Skin', skin, (1500, 440, 124), R.top, dict(h=0.24, cuts=[(above(mid + 0.4), 0), (roll, 0.4), (rag, 0.25), (face, 0.4)])), ('Legs', 'Suit', legs, (760, 240, 76), R.legs, dict(cuts=[(below(mid), 0), (roll, 0.4)], keep=lambda c: c[:, 2] > BODY.hem - 0.2)),
            ('Rolled', 'Dark', roll, (300, 90, 26), 'pelvis', dict(h=0.24, cuts=[(torso, 0.4)])), ('Knot', 'Suit', t.f['Knot'], (110, 30, 0), 'pelvis', dict(h=0.2, cuts=[(roll, 0.2)])), *[('Tied' + s, 'Suit', t.f['Sleeve' + 'LR'[s == 'L']], (120, 36, 12), {'L': 'tiedL', 'R': 'tiedR'}[s], dict(h=0.24, cuts=[(t.f['Knot'], 0.2)])) for s in 'LR'],
            ('Snake', 'Ink', snake, (9, 9, 0), R.torso, {}), ('RingsL', 'Ink', rings(1), (9, 9, 0), R.top, {}), ('RingsR', 'Ink', rings(-1), (9, 9, 0), R.top, {}), ('Rags', 'Tape', rag, (240, 70, 20), R.cuffs, dict(h=0.2, cuts=[(skin, 0.3)])),
            *face_rows(t, h, R, mouth=None, cover=[band]), ('Band', 'Band', band, (170, 50, 18), 'head', dict(h=0.2, cuts=[(face, 0.3)])), ('BandKnot', 'Band', lambda P: ell(h(P), (-6.7, 0.4, 3.2), (1.2, 1.4, 1.2)), (40, 0, 0), 'head', dict(h=0.2)), ('TailL', 'Band', tail(1), (9, 9, 9), 'tail', {}), ('TailR', 'Band', tail(-1), (9, 9, 9), 'tail', {})]
    for k in (-1, 1): rows.append(('Hand' + 'RL'[k > 0], 'Skin', R.fist(k), (400, 110, 22), R.fists, dict(h=0.16, cuts=[(rag, 0.2), (skin, 0.3)])))
    return rows + shanks(t, True) + boot_rows(t, legs, R)


def ribbon(pts, half, up):
    """A strip seen from both sides."""
    pts = np.array(pts, float); n = len(pts); h = np.asarray(half, float)[:, None] * unit(up); P = np.stack([pts - h, pts + h], 1).reshape(-1, 3); T = clay.quads(n, 2); return clay.Mesh(np.concatenate([P, P]), np.concatenate([T, T[:, ::-1] + 2 * n]))


ROWS = {}
def build(kind):
    def fn(level):
        if kind not in ROWS: ROWS[kind] = twinned() if kind == 'TwinShiv' else hooded()
        return drawn(ROWS[kind], {m: material(m, c, *SHINE.get(m, (0.85, 0)), glow=4.0 if m == 'Glow' else 0) for m, c in (TWIN if kind == 'TwinShiv' else MATS).items()}, level)
    return fn


BONES = BODY.skeleton(tail=('head', V(-6.8, 0.4, HIP + 24.6), V(-12, 0.4, HIP + 24.6)), **{f'tied{s}': ('pelvis', V(8, k * 1.5, HIP), V(8.5, k * 3.5, HIP - 9)) for s, k in (('L', 1), ('R', -1))})


# --- the poses ---
def pose(tail=(0, 0), tied=(0, 0), **k):
    P = stand(BODY, BONES, **{'free': (False, True), **k}); P.set('tail', turn(tail[0], tail[1])); P.set('tiedL', turn(tied[0], 0, 0)); P.set('tiedR', turn(tied[1], 0, 0)); return P


STAND = dict(root=(0, 0, -1.7), hands=[(14, 13, 17.5), (20.5, -12.5, 22)], bars=[(0.93, -0.22, 0.28), (0.45, 0.85, 0.25)], elbows=[(-0.7, 0.9, -0.3), (-0.4, -1, -0.5)], feet=[(-2.8, 0.8, 0, 0.1), (3.4, -0.6, 0, 0)], lean=0.34, yaw=0.16, head=(0.02, 0.02, 0), hips=(0.08, 0.06, 0), tail=(0.25, 0))


def idle(u):
    """Low and never still: weight side to side, the blade weaving."""
    b, c = math.sin(math.tau * u), math.sin(math.tau * 2 * u); p = dict(STAND); p['root'] = (0.4 * c, 1.0 * b, -1.8 + 0.3 * c); p['lean'] = 0.34 + 0.03 * c; p['yaw'] = 0.16 + 0.1 * b; p['roll'] = 0.05 * b; p['head'] = (0.02, 0.02 + 0.08 * b, 0.07 * b)
    p['hands'] = [(14 + 1.4 * b, 13 - 1.2 * c, 17.5 + 1.0 * c), (20.5 - 1.2 * b, -12.5 + 0.8 * c, 22 - 0.8 * c)]; p['bars'] = [(0.93, -0.22 - 0.16 * c, 0.28 + 0.12 * b), (0.45, 0.85, 0.25 + 0.1 * c)]; p['tail'] = (0.25 + 0.06 * c, 0.14 * b); p['tied'] = (0.05 * c, -0.05 * c); return p


HALF, STANCE = 11.0, 0.3  # his run: a cycle covers 2 * HALF / STANCE = 73.3
def run(u):
    """A low, quick prowl, the blade held back, the other hand feeling ahead."""
    p = dict(STAND); a = math.tau * (u + 0.07); s = math.cos(a)  # (s 1: the left foot ahead)
    p['feet'] = [step(u + STANCE / 2, HALF, 5.5, 0.85, STANCE), step(u + 0.5 + STANCE / 2, HALF, 5.5, 0.85, STANCE)]; p['root'] = (0, 0.5 * math.sin(a), -2.2 - 0.9 * math.cos(2 * a)); p['hips'] = (0.18, -0.2 * s, -0.04 * math.sin(a))
    p['lean'] = 0.56 + 0.03 * math.cos(2 * a); p['yaw'] = 0.3 + 0.16 * s; p['roll'] = 0.04 * math.sin(a); p['head'] = (0.02, 0, 0); p['hands'] = [(3 - 4.5 * s, 16.5, 16 - 1.4 * s), (21.5 + 3.5 * s, -11.5 - s, 19 + 1.6 * s)]
    p['bars'] = [(0.95, -0.1, 0.22 + 0.08 * s), (0.4, 0.88, 0.2)]; p['elbows'] = [(-1, 0.6, 0.1), (-0.5, -1, -0.3)]; p['tail'] = (0.0 + 0.1 * math.cos(2 * a), 0.12 * math.sin(a)); p['tied'] = (0.35 * s - 0.2, -0.35 * s - 0.2); return p


def lunge(k, v):
    """Coiled `k`: down over his back foot, the blade drawn back level; then all of it into one thrust, `v`."""
    p = dict(STAND); g = lerp(V(14, 13, 17.5), V(-6, 16.5, 21), k); o = lerp(V(20.5, -12.5, 22), V(23, -7, 23), k); t = 1 - (1 - v) ** 3; back = k * (1 - t)
    p['hands'] = [tuple(lerp(g, V(36.5, 3.5, 22.5), t)), tuple(lerp(o, V(-9, -18, 19), t))]; p['bars'] = [tuple(lerp(lerp(V(0.93, -0.22, 0.28), V(0.98, -0.16, 0.12), k), V(1, -0.03, 0.05), t)), tuple(lerp(V(0.45, 0.85, 0.25), V(0.2, 0.9, 0.3), t))]
    p['elbows'] = [tuple(lerp(V(-0.7, 0.9, -0.3), V(-1, 0.5, 0.35), k)), (-0.6, -1, -0.2)]; p['yaw'] = 0.16 + 0.56 * back - 0.72 * t; p['hips'] = (0.08 + 0.1 * t, 0.06 + 0.3 * back - 0.42 * t, 0); p['lean'] = 0.34 + 0.16 * back + 0.34 * t; p['head'] = (0.04 + 0.04 * back, 0, -0.06 * back)
    p['root'] = (-3.4 * back + 5.0 * t, 0, -1.7 - 3.0 * back - 2.6 * t); p['feet'] = [tuple(lerp(V(-2.8 - 3.6 * k, 0.8, 0, 0.1 + 0.3 * k), V(12.5, 0, 0, 0), t)), tuple(lerp(V(3.4 + 2.6 * k, -0.6, 0, 0), V(-11.5, -0.4, 0.6, 0.95), t))]
    p['tail'] = (0.25 - 0.3 * t, 0); p['tied'] = (0.1 * back - 0.5 * t, 0.1 * back - 0.5 * t); return p


CLIPS = [('Idle', idle, 16, True), ('Run', run, 16, True), ('Wind', lambda u: lunge(u, 0), 8, False), ('Lunge', lambda u: lunge(1, u), 9, False)]  # name, pose(0-1), frames, loops

if __name__ == '__main__':
    for kind in [k for k in ('Shiv', 'TwinShiv') if k in sys.argv] or ['Shiv', 'TwinShiv']: make(kind, BONES, build(kind), CLIPS, pose)

"""Models, rigs and animates the Rioter in Blender: writes Rioter.blend, which export.py turns into the game's mesh.
  python Tools/Blender/rioter.py       then  python Tools/Blender/export.py Tools/Blender/Rioter.blend     (as guard.py)
The lineup's Rioter (WardenLineup): an orange jumpsuit with his number on it, a shaved head, shouting, a broken cuff on each wrist. Materials of
their own, shown only on those: the burning bottle some hold (a hand to hold it with), and the Ball and Chain's shackle, chain and iron ball."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from prisonfolk import *
import lineup

# --- the materials; the game gives them their colours of the moment (Game/Views/Models/RioterModel.cs) ---
MATS = dict(Suit=(0.8, 0.22, 0.03), Dark=(0.36, 0.1, 0.03), Vest=(0.8, 0.77, 0.68), Zip=(0.5, 0.52, 0.55), Patch=(0.8, 0.77, 0.68), Skin=(0.78, 0.47, 0.29), Buzz=(0.2, 0.12, 0.09), Stubble=(0.42, 0.25, 0.17), Brow=(0.045, 0.02, 0.012), Eye=(0.9, 0.88, 0.8),
            Pupil=(0.02, 0.015, 0.012), Mouth=(0.12, 0.015, 0.02), Teeth=(0.85, 0.8, 0.68), Cuff=(0.55, 0.57, 0.6), Boot=(0.03, 0.03, 0.035), Sole=(0.05, 0.05, 0.06), Fist=(0.78, 0.47, 0.29), Grip=(0.78, 0.47, 0.29),
            Glass=(0.1, 0.4, 0.08), Label=(0.7, 0.65, 0.45), Rag=(0.7, 0.62, 0.45), Chain=(0.4, 0.41, 0.44), Iron=(0.07, 0.075, 0.09), Mark=(0.7, 0.66, 0.55), **{f'N{d}{i}': (0.05, 0.03, 0.03) for d in range(2) for i in range(7)})
SHINE = dict(Zip=(0.3, 1), Cuff=(0.3, 1), Chain=(0.35, 1), Iron=(0.4, 0.8), Glass=(0.1, 0), Eye=(0.2, 0), Teeth=(0.3, 0), Boot=(0.4, 0))

BODY = Folk(19.8, broad=1.02, reach=20.4, hand=1.1, grip=0.45, foot=5.7, hem=4.8, gap=4.3); HIP = BODY.hip; BOTTLE = 2.1  # (its radius, in his left hand)
BALL, FAR, RADIUS = V(-46, 0, 11.7), V(-11, 0, 0), 11.6  # the iron ball behind him, at rest (the game's meshes end 64 out) and how much further it really is
ARM, UP, WRIST = BODY.arm, BODY.arm.up, BODY.arm.up + BODY.arm.fore; ROLL = UP + 2.7  # (along an arm: its elbow, its wrist, where his sleeves are shoved up to)


EYE = V(RADIUS + 2.2, 0, -7.2)  # (where the chain ends, on it)
def shackled(k): return V(-1.0, BODY.foot * k, 7.4)  # (round his boot)
def chain_rest(): a, b = shackled(1) + V(-4.6, 0, -0.6), BALL + FAR + EYE; return [lerp(a, b, i / 5) for i in range(6)]
SPAN = float(np.linalg.norm(chain_rest()[1] - chain_rest()[0]))
def link_top(k): return ARM.at(WRIST + 0.3, k=k) + V(0, 0, -2.6)  # (what's left of the cuffs' chain hangs here)


# --- his jumpsuit, in fields: the trunk, the seat, each leg and each sleeve on its own, their round tops sunk in the body like a doll's ---
def sided(P): return np.stack([P[:, 0], np.abs(P[:, 1]), P[:, 2] - HIP], 1)
FOLDS = [(1.7, 0.8, 0.4, 0.5, 0.7, 0.8), (1.3, -0.8, 2.4, 0.5, 0.6, 0.8), (3.0, 1.3, -1.9, 0.42, 0.7, 1.0), (4.4, 1.9, 2.0, 0.36, 0.7, 1.4), (4.6, 1.6, -2.3, 0.36, 0.7, 1.4), (6.2, 2.2, -1.2, 0.26, 0.7, 2.0), (6.0, 2.0, 1.4, 0.26, 0.7, 2.0)]
def trunk(P):
    """Narrow at the waist, broad across the shoulders, a thick neck's slopes up to the collar."""
    Q = sided(P); d = clay.loft(P - np.array((0, 0, HIP), clay.F), [(-3, 0, 0, 5.8, 7.5), (0.4, 0, 0, 5.8, 7.5), (3.6, 0.2, 0, 6.5, 8.3), (8.2, 0.6, 0, 7.3, 10.0), (11.8, 0.2, 0, 6.9, 10.2), (14.0, -0.4, 0, 5.3, 8.0), (16.4, -0.6, 0, 4.0, 4.6)], 0.8)
    d = clay.smin(d, clay.ell(Q, (3.6, 4.1, 9.6), (4.0, 4.5, 3.4)), 2.0); d = clay.smin(d, clay.ell(Q, (-3.1, 4.5, 10.6), (3.8, 4.7, 4.5)), 2.0); d = clay.smin(d, clay.cap(Q, (-1.2, 2.4, 15.6), (-0.8, 9.4, 13.0), 2.0, 2.6), 1.6)
    return d - parts.creases(P, BODY.p.chest, FOLDS)
def seat(P):
    Q = sided(P); d = clay.loft(P - np.array((0, 0, HIP), clay.F), [(-6.2, -0.2, 0, 3.0, 4.2), (-3.6, -0.1, 0, 5.6, 7.4), (-1.2, 0, 0, 6.1, 7.9), (1.8, 0, 0, 5.8, 7.6)], 0.9)
    return clay.smin(d, clay.ell(Q, (-2.7, 3.5, -2.4), (3.7, 3.9, 3.7)), 1.6) - parts.creases(P, BODY.p.hip, [(-2.6, 1.6, 0.6, 0.3, 0.6, 2.0), (-2.6, 1.6, -0.6, 0.3, 0.6, 2.0)])
def leg(k): m = V(1, k, 1); return clay.Limb(BODY.thigh * m, BODY.knee * m, BODY.ankle * m, 4.7, 3.7, 3.5, 40 + k, 0.45, 0.5, 0.45)
def sleeve(k):
    one = clay.Limb(ARM.at(0, k=k), ARM.at(UP, k=k), ARM.at(ROLL + 1, k=k), 4.0, 3.45, 3.3, 50 + k, 0.42); top = ARM.at(0.4, k=k); u = AD * V(1, k, 1)
    return lambda P: clay.smax(clay.smin(one(P), clay.ell(P, top, (4.3, 4.2, 4.3)), 1.4), (P - ARM.at(ROLL, k=k)) @ np.asarray(u, clay.F), 0.3)
def bare(k): q = lambda s, n=0.0: ARM.at(s, n=n, k=k); return lambda P: clay.chain(P, [q(UP), q(UP + 3.4, 0.25), q(WRIST - 2.4), q(WRIST + 1.5)], [3.0, 3.15, 2.3, 2.15], 0.8)  # (his forearm)



def sculpted():
    t = Take(); p = BODY.p; R = BODY; T = R.torso; back, front = V(1, 0, 0), V(-1, 0, 0); Z = V(0, 0, 1); lin = np.linspace; at = lambda l: 0 if l == 0 else 1 if l == 1 else 2 if l == 1.5 else 3
    for k in (-1, 1): parts.boot(t, 'Boot' + 'RL'[k > 0], p.feet[k > 0], k, top=6.9, laces=False)
    h = p.head(22.6, 1.02); parts.head(t, h, parts.INK, brow=0.8, mouth='shout', jaw=1.1, lids=0.1, neck=1.06); up = lambda z, x=0.0: V(x, 0, HIP + z)
    top = Wrap(trunk, lambda l: ((0, 14, 9, 7)[at(l)], [(up(z, x), Z, q) for z, x, q in ([(-0.6, 0, 0), (2.6, 0, 0), (6.2, 0, 0), (9.6, 0, 0), (12.0, 0, 0.1), (12.4, 0, 0.62), (15.9, -0.6, 0)], [(-0.6, 0, 0), (3.4, 0, 0), (9.4, 0, 0), (12.2, 0, 0.35), (15.9, -0.6, 0)], [(-0.6, 0, 0), (9.6, 0, 0), (12.6, 0, 0.45), (15.6, -0.6, 0)])[at(l) - 1]]), ends=(False, False))
    hips = Wrap(seat, lambda l: ((0, 12, 8, 6)[at(l)], [(up(z), Z, q) for z, q in ([(-3.4, -0.75), (-2.8, -0.2), (-0.4, 0), (1.6, 0)], [(-3.0, -0.5), (-0.8, 0), (1.6, 0)], [(-3.0, -0.4), (1.6, 0)])[at(l) - 1]]))
    def legged(k):
        a, b, c = (q * V(1, k, 1) for q in (BODY.thigh, BODY.knee, BODY.ankle)); u, w = unit(b - a), unit(c - b); v = unit(u + w); on = lambda f, q=0.0: (lerp(a, b, f), u, q); low = lambda f: (lerp(b, c, f), w, 0.0)
        return Wrap(leg(k), lambda l: ((0, 9, 7, 5)[at(l)], ([on(0.05, -0.6), on(0.15), on(0.6), on(0.82), (b, v, 0.0), low(0.25), low(0.8), low(1.06)], [on(0.05, -0.4), on(0.6), (b, v, 0.0), low(0.75), low(1.06)], [on(0.05, -0.3), (b, v, 0.0), low(1.0)])[at(l) - 1]))
    def sleeved(k):
        u = AD * V(1, k, 1); return Wrap(sleeve(k), lambda l: ((0, 9, 7, 5)[at(l)], [(ARM.at(s, k=k), u, q) for s, q in ([(0.4, -0.7), (0.6, -0.1), (UP - 4.6, 0), (UP - 2.2, 0), (UP, 0), (UP + 1.6, 0), (ROLL - 0.4, 0)], [(0.4, -0.75), (0.8, -0.1), (UP - 3.4, 0), (UP, 0), (ROLL - 0.4, 0)], [(0.4, -0.3), (UP, 0), (ROLL - 0.4, 0)])[at(l) - 1]]))
    def forearm(k):
        u = AD * V(1, k, 1); return Wrap(bare(k), lambda l: ((0, 8, 6, 4)[at(l)], [(ARM.at(s, k=k), u, 0.0) for s in ([ROLL - 1.4, UP + 4.6, WRIST - 2.2, WRIST + 1.4], [ROLL - 1.4, UP + 5, WRIST + 1.4], [ROLL - 1.4, WRIST + 1.6])[at(l) - 1]]), ends=(False, False))
    waist = lambda P: clay.smax(np.minimum(trunk(P), seat(P)) - 0.55 - 0.1 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 30), np.abs(P[:, 2] - HIP - 0.6) - 1.2, 0.3)
    neckline = lambda P: clay.smax(clay.smax(np.abs(clay.loft(P - np.array((0, 0, HIP), clay.F), [(13.4, -0.4, 0, 5.7, 6.9), (15.0, -0.6, 0, 5.0, 5.7), (17.4, -1.0, 0, 5.2, 5.8)], 0.3)) - 0.38, np.maximum(13.9 - P[:, 2] + HIP, P[:, 2] - HIP - 16.3 + 0.22 * P[:, 0]), 0.2), 1.5 + 0.6 * (P[:, 2] - HIP - 13.9) - np.abs(P[:, 1]) - 9 * (P[:, 0] < 0), 0.2)  # (his collar, standing open)
    # what lies on it: a vest in its open neck, the zip, his number on the chest and across the back
    V_ = lambda l: lin(8.6, 15.4, 5 if l == 0 else 3); half = lambda z: max(0.05, (z - 8.5) * 0.4)
    vest = Laid(trunk, front, lambda l: [bar([(30, 0, HIP + z) for z in V_(l)], [half(z) for z in V_(l)], (0, 1, 0))], 0.12); lapel = Laid(trunk, front, lambda l: [bar([(30, k * (half(z) + 0.55), HIP + z) for z in V_(l)], [0.25, 0.7, 0.8, 0.8, 0.7] if l == 0 else [0.3, 0.8, 0.75], (0, 1, 0)) for k in (-1, 1)], 0.35)
    placket = Laid(trunk, front, lambda l: [bar([(30, 0, HIP + z) for z in lin(8.8, 2.0, 5 if l == 0 else 3)], 0.75, (0, 1, 0))], 0.18); zip_ = Laid(trunk, front, lambda l: [bar([(30, 0, HIP + z) for z in lin(8.9, 2.0, 5)], 0.25, (0, 1, 0))], 0.32)
    tag, panel = (front, V(30, 5.4, HIP + 8.9)), (back, V(-30, 0, HIP + 9.4)); sheet = lambda way, at, w, z, n: Laid(trunk, way, lambda l: [[[at + V(0, y, q) for q in lin(-z, z, 5 if l == 0 else 3)] for y in lin(-w, w, n if l == 0 else 3)]], (0.32, 1.25))
    patch = both(sheet(*tag, 2.8, 1.75, 3), sheet(*panel, 6.4, 3.7, 9)); number = digits(trunk, [(front, tag[1], V(0, 1, 0), 0.76, 1.12), (back, panel[1], V(0, -1, 0), 1.75, 2.6)], thick=(0.46, 1.4))
    pocket = Laid(trunk, front, lambda l: [bar([(30, y, HIP + 10.3) for y in lin(-7.4, -3.2, 3)], 0.5, (0, 0, 1))], 0.25)
    cuff = Take(); rows = []
    for k in (-1, 1):
        s = 'RL'[k > 0]; A = ARM; u = AD * V(1, k, 1); parts.shackle(cuff, s, A.at(WRIST - 1.7, k=k), A.at(WRIST + 0.5, k=k), 2.15, w=1.15); o = link_top(k); r = 3.3; band = lambda n: [(r - 0.3, 0), (r + 0.55, 0.35), (r + 0.6, 1.9), (r - 0.5, 2.3)] if n < 2 else [(r - 0.3, 0), (r + 0.6, 1.1), (r - 0.5, 2.3)]
        sl, fa = sleeve(k), bare(k)
        rows += [('Hand' + s, 'Fist' if k > 0 else 'Skin', R.fist(k), (420, 130, 24), R.fists, dict(h=0.17, cuts=[(fa, 0.25)])), ('Forearm' + s, 'Skin', forearm(k), (120, 9, 9), R.cuffs, dict(cuts=[(sl, 0.5), (R.fist(k), 0.3)])),
                 ('Sleeve' + s, 'Suit', sleeved(k), (380, 9, 9), R.sleeved, dict(h=0.22)), ('Roll' + s, 'Dark', turned([band(l) for l in range(3)], clay.aim(A.at(ROLL - 1.5, k=k), u, X), (16, 9, 5)), (9, 9, 9), R.cuffs, {}),
                 ('Cuff' + s, 'Cuff', cuff.f[s], (170, 48, 0), 'farm' + s, dict(h=0.17, cuts=[(fa, 0.1)])), ('CuffChain' + s, 'Cuff', links([(o + V(0, 0, -0.9 - 2.1 * i), V(0, 0, -1), i * math.pi / 2) for i in range(3)], 1.6, 0.48, ((7, 3), (5, 3), (4, 3))), (9, 9, 0), 'link' + s, dict(apart=True)),
                 ('Leg' + s, 'Suit', legged(k), (390, 9, 9), R.legged, dict(h=0.24, keep=lambda c: c[:, 2] > BODY.hem - 0.6))]
    q = BODY.hold(1, 0, BOTTLE); f = clay.aim(q.o - X * 1.2, X, AD); b = BOTTLE + 0.15
    glass = turned(([(0, -4.4), (b * 0.86, -4.4), (b, -3.8), (b, 3.8), (b * 0.86, 5.2), (1.2, 7.2), (1.1, 9.4), (1.4, 9.6), (1.35, 10.6), (0, 10.6)], [(0, -4.4), (b, -4.2), (b, 4.2), (1.2, 7.2), (1.3, 10.4), (0, 10.6)], [(0, -4.4), (b, -4.2), (b, 4.2), (1.2, 10.4)]), f, (12, 7, 5))
    global RAG_END; RAG_END = f.w(-2.0, 0.9, 12.0)
    rag = Made(lambda l: clay.tube([f.w(0, 0, 9.6), f.w(0.1, 0.1, 11.6), f.w(-0.9, 0.5, 12.9), f.w(-2.0, 0.9, 12.0)], 0.95, (7, 4, 3)[l], (6, 4, 3)[l])); C_ = chain_rest(); d = unit(C_[1] - C_[0]); ring = BALL + unit(V(1, 0, -0.42)) * (RADIUS + 1.6)
    def sphere(l):
        a = np.linspace(-math.pi / 2, math.pi / 2, (11, 7, 5)[l]); return [(RADIUS * math.cos(x), RADIUS * math.sin(x)) for x in a[a < -0.12]] + [(RADIUS * 0.993, -1.4), (RADIUS * 1.05, -1.2), (RADIUS * 1.05, 1.2), (RADIUS * 0.993, 1.4)] * (l < 2) + [(RADIUS * math.cos(x), RADIUS * math.sin(x)) for x in a[a > (0.12 if l < 2 else -0.12)]]
    iron = turned([sphere(l) for l in range(3)], clay.aim(BALL, V(0, 1, 0), X), (18, 11, 8))
    ankle = Take(); parts.shackle(ankle, 'A', shackled(1) - V(0, 0, 1.2), shackled(1) + V(0, 0, 1.2), 3.7, w=1.4); u = unit(ring - BALL); legs = lambda P: np.minimum(leg(1)(P), leg(-1)(P)); face = t.f['Head']
    def cropped(P):
        """What's left of his hair: shaved close, high at the temples, a point over the brow."""
        q = h(P); y = np.abs(q[:, 1]); line = 3.75 - 0.55 * np.exp(-(y / 1.1) ** 2) + 0.75 * np.exp(-((y - 3.0) / 1.1) ** 2) - 1.5 * clay.step(3.9, 5.0, y); return np.maximum(np.maximum(face(P) - 0.24, np.where(q[:, 0] > 0.6, line, np.maximum(-3.4, line + 1.25 * (q[:, 0] - 0.6))) - q[:, 2]), y - 5.3)
    head = face_rows(t, h, R, buzz=False, tris=(840, 270, 66)); head[0][5]['cuts'].append((cropped, 0.1))
    rows += [
        ('Top', 'Suit', top, (820, 9, 9), R.torso, dict(cuts=[(above(HIP - 0.3), 0), (lambda P: np.minimum(sleeve(1)(P), sleeve(-1)(P)), 1.3)])), ('Hips', 'Suit', hips, (260, 9, 9), 'pelvis', dict(h=0.24, cuts=[(below(HIP + 1.4), 0)])), ('Waist', 'Dark', waist, (240, 80, 26), 'pelvis', dict(h=0.22, cuts=[(trunk, 0.5)])),
        ('Collar', 'Dark', neckline, (200, 64, 16), 'chest', dict(h=0.17, cuts=[(trunk, 0.2)])), ('Vest', 'Vest', vest, (9, 9, 9), 'chest', {}), ('Lapels', 'Dark', lapel, (9, 9, 0), 'chest', {}), ('Placket', 'Dark', placket, (9, 9, 0), T, {}), ('Zip', 'Zip', zip_, (9, 0, 0), T, {}), ('Pocket', 'Dark', pocket, (9, 0, 0), 'chest', {}),
        ('Patch', 'Patch', patch, (9, 9, 9), 'chest', {}), *[(n, n, g, (9, 9, 0), 'chest', {}) for n, g in number.items()], *head, ('Buzz', 'Buzz', cropped, (190, 64, 18), 'head', dict(h=0.2, cuts=[(face, 0.6)])),
        ('GripL', 'Grip', R.fist(1, BOTTLE), (420, 130, 24), R.fists, dict(h=0.17, cuts=[(bare(1), 0.25)])), ('Bottle', 'Glass', glass, (9, 9, 9), 'fistL', dict(apart=True)), ('Label', 'Label', Made(lambda l: clay.tube([f.w(0, 0, -1.9), f.w(0, 0, 1.9)], b + 0.06, 2, (12, 7)[l])), (9, 9, 0), 'fistL', dict(apart=True)), ('Rag', 'Rag', rag, (9, 9, 9), 'fistL', dict(apart=True)),
        ('Shackle', 'Chain', ankle.f['A'], (200, 50, 16), 'shinL', dict(h=0.2, cuts=[(legs, 0.1)], apart=True)), ('Ball', 'Iron', iron, (9, 9, 9), 'ball', dict(apart=True)),
        ('BallEye', 'Chain', both(links([(ring, u, 0)], 2.4, 0.75, ((8, 4), (5, 3), (4, 3))), Made(lambda l: clay.tube([BALL + u * 11, BALL + u * 12.6], 2.4, 2, (8, 5, 4)[l]))), (9, 9, 9), 'ball', dict(apart=True)),
        ('BallMark', 'Mark', digits(lambda P: clay.sph(P, BALL, RADIUS + 0.1), [(V(0, -k, 0), BALL + V(-0.5 * k, k * 24, 5.6), V(-k, 0, 0), 1.45, 2.1) for k in (1, -1)], n=3, thick=0.1, show=((2, 5), (0, 1, 2, 4, 5, 6), (0, 1, 2, 4, 5, 6))), (9, 9, 0), 'ball', dict(apart=True)),
        *[(f'Chain{i}', 'Chain', links([(lerp(C_[i], C_[i + 1], x), d, (j + 0.25) * math.pi / 2) for j, x in enumerate((0.25, 0.75))], SPAN * 0.36, 0.75, ((8, 4), (5, 3), (4, 3))), (9, 9, 9), f'chain{i}', dict(apart=True)) for i in range(5)],
    ]
    return rows + boot_rows(t, legs, R)


ROWS, MID = [], {}
def build(level):
    """1.5: only his body, its rings fewer (the rest: export.py), shaded by all of him at level 1."""
    if not ROWS: ROWS.extend(sculpted())
    out = drawn([r for r in ROWS if isinstance(r[2], Wrap)] if level == 1.5 else ROWS, {m: material(m, c, *SHINE.get(m, (0.8, 0))) for m, c in MATS.items()}, level, over=[o for n, o in MID.items() if n.startswith(('Head', 'Buzz', 'Hand', 'Boot', 'Collar'))] if level == 1.5 else ())
    if level == 1: MID.update(out)
    return out


BONES = BODY.skeleton(ball=(None, BALL, BALL + V(6, 0, 0)), **{f'chain{i}': (None, chain_rest()[i], chain_rest()[i + 1]) for i in range(5)}, **{'link' + t: ('farm' + t, link_top(k), link_top(k) - V(0, 0, 6)) for k, t in ((1, 'L'), (-1, 'R'))})


# --- the poses ---
def dragged(P, ball, wobble):
    """The ball at `ball` from its rest, and the chain from his ankle to it: as long as it is, lying on the floor where it's slack."""
    ball = np.asarray(ball) + FAR; P.set('ball', turn(wobble[0], wobble[1], wobble[2]), ball); a = P.spot('shinL', chain_rest()[0]); b = P.spot('ball', BALL + EYE); far = np.linalg.norm(b - a); most = SPAN * 5 * 0.985
    if far > most: move = (b - a) * (most / far - 1); P.set('ball', P.rot['ball'], ball + V(move[0], move[1], 0)); b = P.spot('ball', BALL + EYE)
    q = np.array([lerp(a, b, i / 5) for i in range(6)]); q[1:5, 2] -= 2; q[1:5, 1] += 0.4
    for _ in range(120):
        q[1:5, 2] = np.maximum(0.9, q[1:5, 2] - 0.12)
        for i in range(5):
            d = q[i + 1] - q[i]; n = np.linalg.norm(d); d = d / n * (n - SPAN); l, r = (0, 1) if i == 0 else (1, 0) if i == 4 else (0.5, 0.5); q[i] += d * l; q[i + 1] -= d * r
    rest = unit(chain_rest()[1] - chain_rest()[0])
    for i in range(5): P.set(f'chain{i}', frame(q[i + 1] - q[i], V(0, 1, 0)) @ frame(rest, V(0, 1, 0)).T, q[i] - chain_rest()[i])


def pose(ball=(0, 0, 0), wobble=(0, 0, 0), swing=((0, 0), (0, 0)), **k):
    """swing: how far the broken chain on his left and right wrist hangs from straight down, forward and to his left."""
    P = stand(BODY, BONES, **{'free': (True, True), **k}); dragged(P, ball, wobble)
    for t, (a, b) in zip('LR', swing): P.set('link' + t, turn(-a, 0, -b))
    return P


def wave(u, at): return math.cos(math.tau * (u - at))  # (1 at `at` of a cycle, -1 half a cycle later)
def eased(u, keys, loops=True):
    """A curve through keys (when, a number or several), round a cycle that starts over if it `loops`: smooth, and still where two neighbours are alike."""
    t = [k[0] for k in keys]; v = [np.asarray(k[1], float) for k in keys]; n = len(keys); u = u % 1.0 if loops else u; i = max([j for j in range(n) if t[j] <= u], default=n - 1); at = lambda j: t[j % n] + j // n
    if i == n - 1 and u < t[0]: u += 1
    a, b, c, d = (v[(i + j) % n] for j in (-1, 0, 1, 2)); ta, tb, tc, td = (at(i + j) for j in (-1, 0, 1, 2)); h = tc - tb; x = (u - tb) / h; slope = lambda p, q, r, tp, tq, tr: np.where((q - p) * (r - q) > 0, (r - p) / (tr - tp), 0.0)
    return b * (1 + 2 * x) * (1 - x) ** 2 + c * x * x * (3 - 2 * x) + h * (slope(a, b, c, ta, tb, tc) * x * (1 - x) ** 2 - slope(b, c, d, tb, tc, td) * x * x * (1 - x))
def sides(l, r): return [tuple(l), tuple(r * V(1, -1, 1))]  # (his left and right, both given as if they were his left)


STAND = dict(root=(0, 0, -1.7), hips=(0.05, -0.18, 0), hands=[(17.5, 8, 33.5), (10.5, -9.5, 31)], bars=[(0.1, -0.45, 0.88), (0.1, 0.45, 0.88)], elbows=[(-0.35, 0.55, -1), (-0.45, -0.7, -1)], feet=[(5.2, 0.2, 0, 0), (-5.4, -1.0, 0.0, 0.3)], lean=0.2, yaw=-0.26, head=(-0.04, -0.03, 0), shrug=((0.8, 0, 0.9), (0.4, 0, 0.9)))


def idle(u):
    """Squared up, left side first, bouncing on his toes: fists up and working, chin out."""
    b, c = math.sin(math.tau * u), math.cos(math.tau * 2 * u); d = math.sin(math.tau * 2 * u); p = dict(STAND); p['root'] = (0.9 * b, 0.5 * b, -1.9 - 0.7 * c); p['hips'] = (0.05, -0.18 + 0.05 * b, 0.03 * b); p['lean'] = 0.2 + 0.035 * c; p['yaw'] = -0.26 + 0.1 * b; p['roll'] = 0.05 * b; p['head'] = (-0.05 + 0.05 * c, -0.03 - 0.05 * b, 0.05 * b)
    p['hands'] = [(17.5 + 1.3 * b, 8 + 0.6 * d, 33.4 - 1.1 * c + 0.8 * b), (10.5 - 1.5 * b, -9.5 + 0.6 * d, 31 - 1.1 * c - 0.8 * b)]; p['shrug'] = ((0.8, 0, 0.9 - 0.5 * c), (0.4, 0, 0.9 - 0.5 * c)); p['feet'] = [(5.2, 0.2, 0, 0.1 + 0.1 * -c), (-5.4, -1.0, 0, 0.34 - 0.12 * c)]; return p


STRIDE, DOWN = 98.0, 0.23  # his run: the ground a cycle covers (RioterModel.cs), and how much of it each foot is down for
FOOT = [(0.0, (9.4, 0, -0.22)), (0.05, (9.4 - 0.05 * STRIDE, 0, 0)), (0.13, (9.4 - 0.13 * STRIDE, 0, 0.12)), (DOWN, (9.4 - DOWN * STRIDE, 0.4, 0.95)), (0.36, (-15.5, 8.6, 1.5)), (0.52, (-7.5, 14.0, 1.45)), (0.68, (5.5, 12.0, 0.6)), (0.82, (14.5, 7.2, -0.1)), (0.93, (13.6, 2.4, -0.3))]  # one foot's round: ahead, up, how far its toes point down
def footed(u, keys=FOOT, wide=0.0): x, z, q = eased(u, keys); return (float(x), wide, max(0.0, float(z)), float(q))
PUMP = [(0.0, (15.5, 8.8, 32.5)), (0.16, (19.0, 5.6, 37.0)), (0.34, (11.0, 12.0, 28.0)), (0.5, (0.0, 16.0, 19.0)), (0.64, (-3.0, 15.4, 19.5)), (0.82, (5.5, 14.4, 20.5))]  # one fist's: up past his chin, down and out behind his hip
def run(u):
    """Flat out: long bounding strides, his fists pumping from hip to chin, his shoulders turning against his hips, his chin up, shouting."""
    p = dict(STAND); s = wave(u, 0.43); down = wave(u, 0.12)  # (s 1: his left arm ahead; down 1: his weight on the left foot, -1 on the right)
    p['feet'] = [footed(u, wide=-1.6), footed(u + 0.5, wide=1.6)]; p['root'] = (0.6 * wave(2 * u, 0.6), 0.9 * down, -1.0 - 1.9 * wave(2 * u, 0.22)); p['hips'] = (0.2, 0.26 * s, -0.07 * down); p['lean'] = 0.4 + 0.05 * wave(2 * u, 0.3); p['yaw'] = -0.36 * s; p['roll'] = 0.09 * down
    p['head'] = (-0.02 + 0.05 * wave(2 * u, 0.35), -0.05 * s, 0.05 * down); f = [eased(u + 0.73 + h, PUMP) for h in (0, 0.5)]; p['hands'] = sides(*f); g = [smooth(-6, 15, q[0]) for q in f]; p['bars'] = sides(*[lerp(V(0.75, -0.2, 0.55), V(-0.15, -0.35, 0.92), q) for q in g]); p['elbows'] = sides(*[lerp(V(-1, 0.3, -0.6), V(-0.35, 0.6, -1), q) for q in g])
    p['shrug'] = sides(*[lerp(V(-1.0, 0, -0.3), V(1.9, -0.4, 0.4), q) for q in g]); return p


# a haymaker: its fist from his guard, cocked back past his ear, round in a wide arc through your jaw, across and back; the other covers his chin
HOOK = [(0.0, (11.0, 9.8, 31.5)), (0.1, (1.0, 16.5, 32.5)), (0.19, (-3.5, 18.2, 34.5)), (0.25, (13.5, 19.0, 36.5)), (0.3, (28.0, 4.5, 35.0)), (0.36, (22.0, -9.0, 30.0)), (0.46, (13.0, -3.0, 28.5)), (0.6, (12.0, 7.5, 32.0)), (0.8, (12.5, 7.0, 34.0))]
TURN = [(0.0, 0.25), (0.17, 0.62), (0.21, 0.58), (0.31, -0.66), (0.37, -0.72), (0.5, -0.25), (0.67, -0.62), (0.71, -0.58), (0.81, 0.66), (0.87, 0.72)]  # his shoulders through both, + as he winds up on his left
def brawl(u):
    """A haymaker from each side in turn, thrown from the hips: slow back, fast through."""
    p = dict(STAND); f = [eased(u + h, HOOK) for h in (0, 0.5)]; w = float(eased(u, TURN)); hit = [math.exp(-(((u + h + 0.5) % 1 - 0.5 - 0.31) / 0.055) ** 2) for h in (0, 0.5)]; most = max(hit); back = [math.exp(-(((u + h + 0.5) % 1 - 0.5 - 0.17) / 0.07) ** 2) for h in (0, 0.5)]; one = hit[0] - hit[1]
    p['hands'] = sides(*f); p['bars'] = sides(*[lerp(V(0.1, -0.5, 0.86), V(0.1, -0.85, 0.5), h) for h in hit]); p['elbows'] = sides(*[lerp(lerp(V(-0.35, 0.7, -0.9), V(-1, 0.75, 0.1), b), V(-0.2, 1, 0.25), h) for b, h in zip(back, hit)]); p['shrug'] = sides(*[V(-1.2, 0, 0.8) * b + V(2.6, -0.8, 1.2) * h + V(0.4, 0, 0.7) * (1 - max(b, h)) for b, h in zip(back, hit)])
    p['yaw'] = w; p['hips'] = (0.08 + 0.06 * most, 0.5 * w, 0.04 * one); p['lean'] = 0.2 + 0.2 * most - 0.06 * max(back); p['roll'] = -0.12 * one; p['head'] = (-0.02 + 0.08 * most, 0.16 * w, -0.08 * one); p['root'] = (-0.8 + 2.6 * most, -0.9 * w, -1.9 - 0.8 * most)
    p['feet'] = [(4.4, 0.4, 0, 0.1 + 0.6 * smooth(0.1, -0.5, w)), (-4.2 + 1.2 * most, -0.8, 0, 0.14 + 0.6 * smooth(-0.1, 0.5, w))]; return p


CARRY = V(13.5, 13.0, 33.5)
def hold(u): b = math.sin(math.tau * 2 * u); return with_(STAND, yaw=0.0, lean=0.3, hands=[tuple(CARRY + V(0.4 * b, 0, 0.9 * b)), STAND['hands'][1]], bars=[(0.2 - 0.06 * b, 0.16, 0.95), STAND['bars'][1]], elbows=[(-0.5, 0.75, -0.9), STAND['elbows'][1]], free=(False, True))  # (his left arm alone: the bottle carried upright, jolting with his steps)


COCKED, FLUNG = V(-10.5, 15.5, 44.5), [(0.0, (-10.5, 15.5, 44.5)), (0.22, (-3.0, 16.5, 51.0)), (0.42, (16.0, 9.0, 52.5)), (0.6, (29.0, -1.0, 37.0)), (0.8, (20.5, -11.5, 21.0)), (1.2, (13.0, -13.0, 17.5))]
def hurled(k, v):
    """The bottle drawn back `k` behind his ear, his weight on the back foot and his right arm out at his mark; then over the top and through `v`, his whole body after it."""
    p = dict(STAND); t = smooth(0.0, 0.5, v); on = smooth(0.35, 1, v); w = k * (1 - t); arc = lerp(CARRY, COCKED, k) + V(-3.0, 3.5, 4.0) * math.sin(math.pi * k) if v <= 0 else eased(v, FLUNG, False)
    aim = lerp(V(*STAND['hands'][1]), V(26, -7, 36), smooth(0.1, 0.9, k)); p['hands'] = [tuple(arc), tuple(lerp(aim, V(-3.5, -16, 24), smooth(0, 0.6, v)))]; p['bars'] = [tuple(lerp(lerp(V(0.2, 0.16, 0.95), V(-0.62, 0.1, 0.78), k), V(0.95, -0.2, -0.1), t)), tuple(lerp(V(0.1, 0.4, 0.9), V(0.6, 0.3, 0.6), t))]
    p['free'] = (v > 0, True); p['elbows'] = [tuple(lerp(lerp(V(-0.5, 0.75, -0.9), V(-0.5, 1, -0.05), k), V(0.35, 0.9, 0.35), t)), tuple(lerp(V(-0.2, -0.7, -0.9), V(-1, -0.6, 0.3), t))]; p['shrug'] = (tuple(lerp(V(0, 0, 0.4), lerp(V(-1.6, 0, 2.2), V(2.8, -1, 1.0), t), k)), (0.6 * w, 0, 0.6 * w))
    p['yaw'] = lerp(-0.1, 0.78, k) * (1 - t) - 0.72 * t; p['hips'] = (0.02 + 0.16 * on, 0.4 * w - 0.34 * t, 0); p['lean'] = 0.16 - 0.34 * w + 0.36 * on; p['roll'] = 0.14 * w - 0.14 * t; p['head'] = (-0.02 + 0.1 * on, 0.1 * w - 0.12 * t, 0.06 * w)
    p['root'] = (-3.6 * w + 3.8 * t, 0, -1.6 - 1.2 * w - 1.0 * on); lift = math.sin(math.pi * min(1, k * 1.0)) if v <= 0 else 0; p['feet'] = [(-6.6 + 0.6 * t, 0.4, 0, 0.08 * w + 0.75 * t), (6.4 + 1.8 * t, 0.2, 2.6 * lift + 0.9 * w, -0.22 * w)]; return p


def bent(p, c):
    """The Ball and Chain's stoop: bent under the drag of it, his arms hanging, his head up."""
    p = dict(p); p['lean'] = 0.66 + 0.05 * c; p['hips'] = (0.26, 0, 0); p['head'] = (-0.02, 0, 0); p['bars'] = [(0.9, -0.3, 0.3), (0.9, 0.3, 0.3)]; p['elbows'] = [(-1, 0.5, -0.45), (-1, -0.5, -0.45)]; p['shrug'] = ((1.2, 0, -0.6), (1.2, 0, -0.6)); return p


def haul_idle(u):
    """Getting his breath back, heaving."""
    b, c = math.sin(math.tau * u), math.sin(math.tau * 2 * u); p = bent(STAND, 1.5 * c); p['root'] = (-1.0, 0.5 * b, -2.3 + 0.5 * c); p['hands'] = [(11.5, 10.5, 17.5 + 1.3 * c), (12.5, -10.5, 17 + 1.3 * c)]; p['feet'] = [(-4.6, 0.6, 0, 0.12), (4.6, -0.8, 0, 0)]; p['yaw'] = 0.08 + 0.05 * b; p['roll'] = 0.05 * b; p['head'] = (0.08 - 0.08 * c, 0.14 * b, 0.04 * b)
    p['shrug'] = ((1.0, 0, 0.6 * c), (1.0, 0, 0.6 * c)); return p


LURCH = 72.0  # his haul: the ground a cycle covers
GOOD = [(0.0, (11.0, 0, -0.15)), (0.06, (11.0 - 0.06 * LURCH, 0, 0)), (0.2, (11.0 - 0.2 * LURCH, 0, 0.2)), (0.32, (11.0 - 0.32 * LURCH, 0.2, 0.95)), (0.46, (-12.5, 5.0, 1.2)), (0.64, (-1.0, 8.6, 0.6)), (0.82, (11.0, 6.0, -0.1)), (0.93, (13.6, 1.8, -0.25))]  # the free leg: a long lunge
HELD = [(0.0, (6.0, 0, 0)), (0.12, (6.0 - 0.12 * LURCH, 0, 0.1)), (0.26, (6.0 - 0.26 * LURCH, 0, 0.6)), (0.4, (-14.0, 1.4, 1.05)), (0.62, (-10.5, 1.0, 0.9)), (0.84, (4.0, 2.4, 0.15)), (0.94, (7.6, 0.8, -0.05))]  # the chained one: scraped up after it, barely off the floor
def haul(u):
    """Dragging it: he throws himself forward on the free leg, wrenches the chained one after him, and the ball comes in jerks."""
    good = u + 0.42; push = wave(u, 0.71); jerk = max(0.0, wave(u, 0.94)) ** 2; p = bent(STAND, wave(u, 0.7)); p['feet'] = [footed(u, HELD), footed(good, GOOD, 0.8)]; p['root'] = (1.4 * wave(u, 0.76), 1.2 * wave(u, 0.12), -2.6 - 1.7 * push - 0.6 * wave(2 * u, 0.2)); p['hips'] = (0.3, 0.24 * wave(u, 0.42), -0.1 * wave(u, 0.12)); p['yaw'] = -0.3 * wave(u, 0.42)
    p['roll'] = 0.16 * wave(u, 0.12); p['lean'] = 0.64 + 0.12 * push; s = wave(u, 0.42); p['hands'] = [(10.5 + 9.0 * s, 11.5 - 1.5 * s, 16.5 + 3.0 * s), (10.5 - 9.0 * s, -11.5 - 1.5 * s, 16.5 - 3.0 * s)]; p['shrug'] = ((1.2 + 1.5 * s, 0, -0.4), (1.2 - 1.5 * s, 0, -0.4)); p['head'] = (-0.02 + 0.1 * push, 0.05 * s, 0.08 * wave(u, 0.12))
    p['ball'] = (3.4 * wave(u, 0.02), 2.6 * wave(u, 0.2), 0.5 * jerk); p['wobble'] = (0.16 * wave(u, 0.05), 0.12 * wave(u, 0.25), 0.1 * wave(u, 0.3)); return p


# --- the broken chains on his wrists: they swing the way a weight on a string does ---
def dangling(fn, n, loops, secs, drop=5.4, gravity=245.0, drag=3.2):
    """The clip fn, its two chains' swing worked out from how its wrists move through its `secs` (round and round until it settles, if it loops)."""
    m = 6; tops = np.array([[P.spot('farm' + t, link_top(k)) for k, t in ((1, 'L'), (-1, 'R'))] for P in (stand(BODY, BONES, **{'free': (True, True), **{a: b for a, b in fn(i / n if loops else min(1.0, i / (n - 1))).items() if a not in ('ball', 'wobble')}}) for i in range(n))]); dt = secs / n / m; tips = tops[0] - V(0, 0, drop); old = tips.copy(); got = np.zeros((n, 2, 2))
    for i in range(n * (4 if loops else 1)):
        a, b = tops[i % n], tops[(i + 1) % n] if loops else tops[min(n - 1, i + 1)]; d = tips - a; got[i % n] = np.clip(np.stack([np.arctan2(d[:, 0], -d[:, 2]), np.arctan2(d[:, 1], np.hypot(d[:, 0], d[:, 2]))], 1), -1.9, 1.9)
        for j in range(m):
            new = tips + (tips - old) * (1 - drag * dt) - V(0, 0, gravity * dt * dt); old = tips; top = a + (b - a) * ((j + 1) / m); q = new - top; tips = top + q / np.maximum(1e-6, np.linalg.norm(q, axis=1))[:, None] * drop
    def out(u): x = u * n if loops else u * (n - 1); i = int(round(x)) % n; return {**fn(u), 'swing': got[i]}
    return out


CLIPS = [('Idle', idle, 24, True, 1.6), ('Run', run, 24, True, 0.46), ('Brawl', brawl, 32, True, 0.8), ('Hold', hold, 12, True, 0.46), ('Cock', lambda u: hurled(1 - (1 - u) ** 1.8, 0), 10, False, 0.6), ('Throw', lambda u: hurled(1, max(1e-6, u)), 12, False, 0.3), ('HaulIdle', haul_idle, 20, True, 2.6), ('Haul', haul, 24, True, 0.46)]  # name, pose(0-1), frames, loops, seconds as it is mostly played
CLIPS = [(name, dangling(fn, n, loops, secs), n, loops) for name, fn, n, loops, secs in CLIPS]

if __name__ == '__main__': make('Rioter', BONES, build, CLIPS, pose, levels=(0, 1, 1.5, 2)); print('the end of the rag, at rest (RioterModel.cs RioterRag):', RAG_END)

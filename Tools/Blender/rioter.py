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

BODY = Folk(17.4, broad=1.1, reach=24.1, hand=1.12, grip=0.45, foot=6.4, hem=5.0, gap=4.8); HIP = BODY.hip; BOTTLE = 2.1  # (its radius, in his left hand)
BALL, FAR, RADIUS = V(-46, 0, 11.7), V(-11, 0, 0), 11.6  # the iron ball behind him, at rest (the game's meshes end 64 out) and how much further it really is


EYE = V(RADIUS + 2.2, 0, -7.2)  # (where the chain ends, on it)
def shackled(k): return V(-1.0, BODY.foot * k, 7.4)  # (round his boot)
def chain_rest(): a, b = shackled(1) + V(-4.6, 0, -0.6), BALL + FAR + EYE; return [lerp(a, b, i / 5) for i in range(6)]
SPAN = float(np.linalg.norm(chain_rest()[1] - chain_rest()[0]))


def sculpted():
    t = Take(); p = BODY.p; R = BODY; T = R.torso; back, front = V(1, 0, 0), V(-1, 0, 0)
    for k in (-1, 1): parts.boot(t, 'Boot' + 'RL'[k > 0], p.feet[k > 0], k, top=7.6, laces=False)
    shirt, legs = lineup.jumpsuit(t, p, BODY.wrists(), number=None, bend=((-1, -0.1, 0), (-1, 0.1, 0)), seed=30); h = p.head(22.2, 1.06); parts.head(t, h, parts.INK, brow=0.8, mouth='shout', jaw=1.12, lids=0.1, neck=1.1)
    body = shirt.body; mid = HIP + 0.6; sleeves = lambda P: np.minimum(t.f['TopCuffL'](P), t.f['TopCuffR'](P)); lin = np.linspace; waist = t.f['Waist']
    vest = Laid(body, front, lambda l: [bar([(30, 0, HIP + z) for z in lin(11.3, 16.4, 4 if l == 0 else 2)], [max(0.05, (z - 11.2) * 0.56) for z in lin(11.3, 16.4, 4 if l == 0 else 2)], (0, 1, 0))], 0.12)
    placket = Laid(body, front, lambda l: [bar([(30, 0, HIP + z) for z in lin(11.4, 2.0, 5 if l == 0 else 3)], 0.8, (0, 1, 0))], 0.18); zip_ = Laid(body, front, lambda l: [bar([(30, 0, HIP + z) for z in lin(11.6, 2.0, 5)], 0.26, (0, 1, 0))], 0.32)
    tag, panel = (front, V(30, 5.3, HIP + 9.6)), (back, V(-30, 0, HIP + 9.6)); sheet = lambda way, at, w, z, n: Laid(body, way, lambda l: [[[at + V(0, y, q) for q in lin(-z, z, 3 if l == 0 else 2)] for y in lin(-w, w, n if l == 0 else 3)]], 0.18)
    patch = both(sheet(*tag, 2.9, 1.8, 3), sheet(*panel, 6.6, 3.6, 7)); number = digits(body, [(front, tag[1], V(0, 1, 0), 0.78, 1.15), (back, panel[1], V(0, -1, 0), 1.75, 2.5)], thick=0.3)
    cuff = Take(); rows = []
    for k in (-1, 1):
        s = 'RL'[k > 0]; A = BODY.arm; w = A.up + A.fore; parts.shackle(cuff, s, A.at(w - 0.6, k=k), A.at(w + 1.6, k=k), 2.75, w=1.15); o = A.at(w + 0.4, k=k) + V(0, 0, -3.4)
        rows += [('Hand' + s, 'Fist' if k > 0 else 'Skin', R.fist(k), (420, 110, 22), R.fists, dict(h=0.17, cuts=[(sleeves, 0.3), (shirt, 0.3)])), ('Cuff' + s, 'Cuff', cuff.f[s], (170, 44, 0), 'farm' + s, dict(h=0.17, cuts=[(shirt, 0.1), (sleeves, 0.1)])),
                 ('CuffChain' + s, 'Cuff', links([(o + V(0.3 * i, 0, -1.3 - 2.0 * i), V(0.1, 0, -1), i * math.pi / 2) for i in range(3)], 1.45, 0.42, ((7, 3), (5, 3), (4, 3))), (9, 9, 0), 'farm' + s, dict(apart=True))]
    q = BODY.hold(1, 0, BOTTLE); f = clay.aim(q.o - X * 1.2, X, AD); b = BOTTLE + 0.15
    glass = turned(([(0, -4.4), (b * 0.86, -4.4), (b, -3.8), (b, 3.8), (b * 0.86, 5.2), (1.2, 7.2), (1.1, 9.4), (1.4, 9.6), (1.35, 10.6), (0, 10.6)], [(0, -4.4), (b, -4.2), (b, 4.2), (1.2, 7.2), (1.3, 10.4), (0, 10.6)], [(0, -4.4), (b, -4.2), (b, 4.2), (1.2, 10.4)]), f, (12, 7, 5))
    rag = Made(lambda l: clay.tube([f.w(0, 0, 9.6), f.w(0.1, 0.1, 11.6), f.w(-0.9, 0.5, 12.9), f.w(-2.0, 0.9, 12.0)], 0.95, (7, 4, 3)[l], (6, 4, 3)[l])); C_ = chain_rest(); d = unit(C_[1] - C_[0]); ring = BALL + unit(V(1, 0, -0.42)) * (RADIUS + 1.6)
    def sphere(l):
        a = np.linspace(-math.pi / 2, math.pi / 2, (11, 7, 5)[l]); return [(RADIUS * math.cos(x), RADIUS * math.sin(x)) for x in a[a < -0.12]] + [(RADIUS * 0.993, -1.4), (RADIUS * 1.05, -1.2), (RADIUS * 1.05, 1.2), (RADIUS * 0.993, 1.4)] * (l < 2) + [(RADIUS * math.cos(x), RADIUS * math.sin(x)) for x in a[a > (0.12 if l < 2 else -0.12)]]
    iron = turned([sphere(l) for l in range(3)], clay.aim(BALL, V(0, 1, 0), X), (18, 11, 8))
    ankle = Take(); parts.shackle(ankle, 'A', shackled(1) - V(0, 0, 1.2), shackled(1) + V(0, 0, 1.2), 3.7, w=1.4); u = unit(ring - BALL)
    rows += [
        ('Top', 'Suit', shirt, (1400, 520, 230), R.top, dict(cuts=[(above(mid - 0.3), 0), (sleeves, 0.5)])), ('Legs', 'Suit', legs, (900, 280, 84), R.legs, dict(cuts=[(below(mid + 0.3), 0)], keep=lambda c: c[:, 2] > BODY.hem - 0.2)), ('Waist', 'Dark', waist, (240, 72, 0), 'pelvis', dict(h=0.22, cuts=[(shirt.torso, 0.5)])),
        ('Sleeves', 'Dark', sleeves, (200, 60, 0), R.cuffs, dict(h=0.2)), ('Collar', 'Dark', t.f['Collar'], (230, 70, 0), 'chest', dict(h=0.17, cuts=[(body, 0.2)])), ('Vest', 'Vest', vest, (9, 9, 9), 'chest', {}), ('Placket', 'Dark', placket, (9, 9, 0), T, {}), ('Zip', 'Zip', zip_, (9, 0, 0), T, {}),
        ('Patch', 'Patch', patch, (9, 9, 9), 'chest', {}), *[(n, n, g, (9, 9, 0), 'chest', {}) for n, g in number.items()], *face_rows(t, h, R),
        ('GripL', 'Grip', R.fist(1, BOTTLE), (420, 110, 22), R.fists, dict(h=0.17, cuts=[(sleeves, 0.3), (shirt, 0.3)])), ('Bottle', 'Glass', glass, (9, 9, 9), 'fistL', dict(apart=True)), ('Label', 'Label', Made(lambda l: clay.tube([f.w(0, 0, -1.9), f.w(0, 0, 1.9)], b + 0.06, 2, (12, 7)[l])), (9, 9, 0), 'fistL', dict(apart=True)), ('Rag', 'Rag', rag, (9, 9, 9), 'fistL', dict(apart=True)),
        ('Shackle', 'Chain', ankle.f['A'], (200, 50, 16), 'shinL', dict(h=0.2, cuts=[(legs, 0.1)], apart=True)), ('Ball', 'Iron', iron, (9, 9, 9), 'ball', dict(apart=True)),
        ('BallEye', 'Chain', both(links([(ring, u, 0)], 2.4, 0.75, ((8, 4), (5, 3), (4, 3))), Made(lambda l: clay.tube([BALL + u * 11, BALL + u * 12.6], 2.4, 2, (8, 5, 4)[l]))), (9, 9, 9), 'ball', dict(apart=True)),
        ('BallMark', 'Mark', digits(lambda P: clay.sph(P, BALL, RADIUS + 0.1), [(V(0, -k, 0), BALL + V(-0.5 * k, k * 24, 5.6), V(-k, 0, 0), 1.45, 2.1) for k in (1, -1)], n=3, thick=0.1, show=((2, 5), (0, 1, 2, 4, 5, 6), (0, 1, 2, 4, 5, 6))), (9, 9, 0), 'ball', dict(apart=True)),
        *[(f'Chain{i}', 'Chain', links([(lerp(C_[i], C_[i + 1], x), d, (j + 0.25) * math.pi / 2) for j, x in enumerate((0.25, 0.75))], SPAN * 0.36, 0.75, ((8, 4), (5, 3), (4, 3))), (9, 9, 9), f'chain{i}', dict(apart=True)) for i in range(5)],
    ]
    return rows + boot_rows(t, legs, R)


ROWS = []
def build(level):
    if not ROWS: ROWS.extend(sculpted())
    return drawn(ROWS, {m: material(m, c, *SHINE.get(m, (0.8, 0))) for m, c in MATS.items()}, level)


BONES = BODY.skeleton(ball=(None, BALL, BALL + V(6, 0, 0)), **{f'chain{i}': (None, chain_rest()[i], chain_rest()[i + 1]) for i in range(5)})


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


def pose(ball=(0, 0, 0), wobble=(0, 0, 0), **k): P = stand(BODY, BONES, **{'free': (True, True), **k}); dragged(P, ball, wobble); return P


STAND = dict(root=(0, 0, -0.9), hands=[(17, 14.5, 26), (15.5, -16, 23.5)], bars=[(0.1, -0.35, 0.9), (0.1, 0.35, 0.9)], elbows=[(-0.6, 0.55, -1), (-0.6, -0.55, -1)], feet=[(3.0, 0.7, 0, 0), (-3.0, -0.7, 0, 0.0)], lean=0.14, yaw=-0.12, head=(0.04, 0.05, 0))


def idle(u):
    """Squaring up: weight from foot to foot, fists working."""
    b, c = math.sin(math.tau * u), math.sin(math.tau * 2 * u); p = dict(STAND); p['root'] = (0, 0.7 * b, -1.0 + 0.35 * c); p['lean'] = 0.14 + 0.03 * c; p['yaw'] = -0.12 + 0.08 * b; p['head'] = (0.04 - 0.05 * c, 0.05 + 0.1 * b, 0.05 * b)
    p['hands'] = [(17 + 0.9 * b, 14.5, 26 + 1.2 * c), (15.5 - 0.9 * b, -16, 23.5 - 1.2 * c)]; return p


HALF, STANCE = 11.5, 0.3  # his run: a cycle covers 2 * HALF / STANCE = 76.7
def run(u):
    """Flat out, leaning into it, arms flung."""
    p = dict(STAND); a = math.tau * (u + 0.07); s = math.cos(a)  # (s 1: the left foot ahead)
    p['feet'] = [step(u + STANCE / 2, HALF, 7.5, 0.85, STANCE), step(u + 0.5 + STANCE / 2, HALF, 7.5, 0.85, STANCE)]; p['root'] = (0, 0.7 * math.sin(a), -1.3 - 1.2 * math.cos(2 * a)); p['hips'] = (0.14, -0.24 * s, -0.05 * math.sin(a))
    p['lean'] = 0.34 + 0.04 * math.cos(2 * a); p['yaw'] = 0.3 * s; p['roll'] = 0.05 * math.sin(a); p['head'] = (-0.02, 0.0, 0.05 * math.sin(a))
    p['hands'] = [(9 - 11 * s, 16 - 2.5 * s, 23.5 - 5.5 * s), (9 + 11 * s, -16 - 2.5 * s, 23.5 + 5.5 * s)]; p['bars'] = [(0.5, -0.3, 0.8), (0.5, 0.3, 0.8)]; p['elbows'] = [(-0.9, 0.8, -0.2), (-0.9, -0.8, -0.2)]; return p


def brawl(u):
    """A haymaker from each side in turn (from the chest up: his legs go on)."""
    s = math.sin(math.tau * u); p = dict(STAND); hands, elbows = [], []
    for k in (1, -1):
        v = smooth(-0.9, 0.95, s * k); hands.append((lerp(2, 30, v), k * (lerp(17.5, 1.5, v * v) + 5.5 * math.sin(math.pi * v)), lerp(25.5, 31.5, v))); elbows.append((-0.5, k, lerp(-0.7, 0.1, v)))
    p['hands'] = hands; p['bars'] = [(0.2, -0.5, 0.75), (0.2, 0.5, 0.75)]; p['elbows'] = elbows; p['yaw'] = -0.62 * s; p['lean'] = 0.24 + 0.08 * abs(s); p['hips'] = (0.08, -0.2 * s, 0); p['head'] = (0.02, 0.06 * s, 0.08 * s); p['root'] = (1.2 * abs(s), 0, -1.6); p['feet'] = [(3.6, 0.7, 0, 0), (-3.4, -0.7, 0, 0.2)]; return p


HOLD = dict(hands=[(15, 15, 26.5), STAND['hands'][1]], bars=[(0.26, 0.12, 0.95), STAND['bars'][1]], free=(False, True))
def hold(u): return with_(STAND, **HOLD)  # (his left arm alone: the bottle carried upright)


def hurled(k, v):
    """The bottle drawn back `k`, then over his head and through `v`."""
    p = dict(STAND); g = V(15, 15, 26.5); g = lerp(g, V(-8.5, 17.5, 44), smooth(0, 1, k)) if v <= 0 else None
    if v > 0:
        way = [V(-8.5, 17.5, 44), V(9, 13, 51), V(28, 3, 37), V(20, -9, 19)]; x = min(2.999, v * 3); i = int(x); f = x - i; q = [way[max(0, i - 1)], way[i], way[i + 1], way[min(3, i + 2)]]
        g = 0.5 * (2 * q[1] + (q[2] - q[0]) * f + (2 * q[0] - 5 * q[1] + 4 * q[2] - q[3]) * f * f + (3 * q[1] - q[0] - 3 * q[2] + q[3]) * f ** 3)
    t = smooth(0, 0.75, v); back = k * (1 - t); p['hands'] = [tuple(g), tuple(lerp(V(15.5, -16, 23.5), lerp(V(23, -9, 32), V(-4, -16, 22), t), k))]; p['bars'] = [tuple(lerp(lerp(V(0.26, 0.12, 0.95), V(-0.5, 0.05, 0.86), k), V(0.95, -0.1, -0.2), t)), (0.1, 0.3, 0.9)]
    p['free'] = (v > 0, True); p['elbows'] = [tuple(lerp(V(-0.4, 1, -0.7), lerp(V(-0.3, 1, 0.1), V(0.1, 1, 0.3), t), k)), (-0.4, -1, -0.6)]; p['yaw'] = -0.12 + 0.66 * back - 0.5 * t; p['lean'] = 0.14 - 0.3 * back + 0.34 * t; p['roll'] = -0.1 * back + 0.08 * t; p['hips'] = (0.02, 0.26 * back - 0.2 * t, 0)
    p['root'] = (-2.2 * back + 3.4 * t, 0, -1.0 - 0.8 * back - 0.9 * t); p['head'] = (0.02 - 0.08 * back + 0.12 * t, 0.06 * back, 0); p['feet'] = [(-4.2, 0.9, 0, 0.45 * t), (4.6, -0.8, 1.6 * back * k, -0.18 * back)]; return p


def bent(p, c):
    """The Ball and Chain's stoop: bent double, his arms hanging, his head up."""
    p = dict(p); p['lean'] = 0.62 + 0.04 * c; p['head'] = (0.02, 0, 0); p['bars'] = [(0.85, -0.3, 0.35), (0.85, 0.3, 0.35)]; p['elbows'] = [(-1, 0.7, 0.2), (-1, -0.7, 0.2)]; return p


def haul_idle(u):
    b, c = math.sin(math.tau * u), math.sin(math.tau * 2 * u); p = bent(STAND, 1.4 * c); p['root'] = (0.5, 0.4 * b, -1.6 + 0.4 * c); p['hands'] = [(11, 13.5, 13 + 1.1 * c), (12, -13, 12.5 + 1.1 * c)]; p['feet'] = [(-2.5, 0.8, 0, 0), (3.5, -0.8, 0, 0)]; p['yaw'] = 0.06; p['head'] = (0.06 - 0.06 * c, 0.12 * b, 0); return p


HAUL, HOLD_ = 11.0, 0.42  # his haul: a cycle covers 2 * HAUL / HOLD_ = 52.4
def haul(u):
    """Dragging it: the free leg drives, the chained one is wrenched after it, and the ball comes in jerks."""
    a = math.tau * (u + 0.04); s = math.cos(a); jerk = math.cos(a - 0.9); p = bent(STAND, math.cos(2 * a)); p['feet'] = [step(u + HOLD_ / 2, HAUL * 0.86, 3.4, 0.6, HOLD_), step(u + 0.5 + HOLD_ / 2, HAUL, 6, 0.75, HOLD_)]
    p['root'] = (0.8, 1.3 * math.sin(a), -2.0 - 1.1 * math.cos(2 * a)); p['hips'] = (0.2, -0.2 * s, -0.08 * math.sin(a)); p['yaw'] = 0.22 * s; p['roll'] = 0.09 * math.sin(a); p['hands'] = [(11 - 9 * s, 15, 14.5 - 1.5 * s), (11 + 9 * s, -15, 14.5 + 1.5 * s)]
    p['head'] = (0.04, 0, 0.06 * math.sin(a)); p['ball'] = (2.5 * jerk, 3.6 * math.sin(a - 0.5), 0.35 * max(0, jerk)); p['wobble'] = (0.1 * jerk, 0.1 * math.sin(a - 0.5), 0.12 * math.sin(a - 0.8)); return p


CLIPS = [('Idle', idle, 16, True), ('Run', run, 16, True), ('Brawl', brawl, 16, True), ('Hold', hold, 2, False), ('Cock', lambda u: hurled(1 - (1 - u) ** 2, 0), 8, False), ('Throw', lambda u: hurled(1, max(1e-6, u)), 8, False), ('HaulIdle', haul_idle, 16, True), ('Haul', haul, 16, True)]  # name, pose(0-1), frames, loops

if __name__ == '__main__': make('Rioter', BONES, build, CLIPS, pose)

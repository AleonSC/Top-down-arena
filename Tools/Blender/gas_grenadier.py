"""Models, rigs and animates the Gas Grenadier in Blender: writes GasGrenadier.blend, which export.py turns into the game's mesh.
  python Tools/Blender/gas_grenadier.py       then  python Tools/Blender/export.py Tools/Blender/GasGrenadier.blend     (as guard.py)
The lineup's Gas Grenadier (WardenLineup): olive drab, a bandolier of gas canisters, a rubber hood with two lit lenses, a filter and its hose; a canister
in his left hand, on a bone of its own. The game shows that one (materials of its own) only while he has it."""
from officers import *

# --- the materials; the game gives them their colours of the moment (Game/Views/Models/GrenadierModel.cs) ---
MATS = dict(Shirt=(0.17, 0.22, 0.09), Trim=(0.25, 0.3, 0.14), Strap=(0.1, 0.12, 0.05), Badge=(0.4, 0.8, 0.15), Leather=(0.1, 0.045, 0.02), Round=(0.35, 0.75, 0.15), RoundBand=(0.8, 1.0, 0.5), Can=(0.4, 0.8, 0.15), CanBand=(0.8, 1.0, 0.5), Fuze=(0.03, 0.035, 0.05),
            Hood=(0.09, 0.11, 0.09), Gun=(0.03, 0.035, 0.05), Lens=(0.5, 0.95, 0.2), Steel=(0.35, 0.4, 0.5), **{k: v for k, v in CLOTHES.items() if k not in ('Tie', 'Lamp')})

BODY = Folk(17.8, broad=1.04, reach=23.0, hand=1.08, grip=(3.5, 0.45), foot=6.8, hem=7.4); HIP = BODY.hip
Q = BODY.hold(1); SIZE = 1.2 * BODY.hand; CAN = clay.aim(Q.o - Q.R[:, 2] * 3.0 * SIZE, Q.R[:, 2], Q.R[:, 0], SIZE)  # the canister, standing in his fist


def canister():
    """The lineup's (parts.canister): rolled ribs, a stencilled band, a fuze with its lever and its ring."""
    body = [[(0, 0), (2.7, 0), (3.1, 0.4), (3.1, 1.2), (2.85, 1.4), (2.85, 1.7), (3.1, 1.9), (3.1, 6.5), (2.85, 6.7), (2.85, 7.1), (3.1, 7.3), (3.1, 8.3), (2.5, 9.0), (0, 9.0)], [(0, 0), (3.1, 0.2), (3.1, 8.3), (2.5, 9.0), (0, 9.0)], [(0, 0), (3.1, 0.2), (3.1, 8.8), (0, 9.0)]]
    lever = Made(lambda l: clay.tube([CAN.w(*q) for q in ((0.6, 0, 11.6), (2.0, 0, 11.5), (3.4, 0, 10.2), (3.75, 0, 6.4))], 0.5 * SIZE, (6, 4, 3)[l], (5, 3, 3)[l])); a = np.linspace(0, math.tau, 10, endpoint=False); ring = Made(lambda l: clay.tube([CAN.w(-2.5 - math.cos(q) * 1.5, math.sin(q) * 0.4, 10.6 + math.sin(q) * 1.5) for q in a], 0.3 * SIZE, 10, 4, True, False))
    own = dict(apart=True); return [('Can', 'Can', turned(body, CAN, (14, 9, 6)), (9, 9, 9), 'can', own), ('CanBand', 'CanBand', turned([[(3.1, 2.9), (3.22, 3.0), (3.22, 5.4), (3.1, 5.5)], [(3.3, 2.9), (3.3, 5.5)], [(3.4, 2.9), (3.4, 5.5)]], CAN, (14, 9, 6)), (9, 9, 9), 'can', own),
                              ('Fuze', 'Fuze', turned([[(1.3, 8.8), (1.3, 11.0), (0.9, 12.0), (0, 12.0)], [(1.3, 8.8), (1.2, 11.8), (0, 12.0)], [(1.4, 8.8), (0, 12.0)]], CAN, (8, 5, 4)), (9, 9, 9), 'can', own), ('Lever', 'Fuze', lever, (9, 9, 0), 'can', own), ('Pin', 'Steel', ring, (9, 0, 0), 'can', own)]


def sculpted():
    u = Uniform(BODY, 14, broad=1.04, top=9.6, bag=1.0, end=0.5, trigger=False); t, C, body = u.t, u.C, u.body; h = u.p.head(22.4, 1.05); lineup.gas_hood(t, h, C); hood = t.f['Hood']; lens = lambda P: np.minimum(t.f['LensL'](P), t.f['LensR'](P)); rims = lambda P: np.minimum(t.f['LensRimL'](P), t.f['LensRimR'](P))
    path, rear = [(-8.0, 15.4), (-4.6, 12.4), (-1.0, 9.4), (2.6, 6.4), (6.0, 3.4), (8.6, 1.2)], [(-8.0, 15.2), (-4.2, 11.6), (0, 8.0), (4.4, 4.4), (8.4, 1.4)]; slant = lambda p, i: unit(np.cross(V(1, 0, 0), V(0, *(np.subtract(p[min(len(p) - 1, i + 1)], p[max(0, i - 1)])))))
    def belted(p, x, l):  # (a strap's grid, its width square to the way it runs)
        i = range(len(p)) if l == 0 else range(0, len(p), 2) if len(p) % 2 else (0, 2, 3, len(p) - 1); return [[[V(x, p[j][0], HIP + p[j][1]) + slant(p, j) * w for w in (-1.6, 1.6)] for j in i]]
    band = both(Laid(body, FRONT, lambda l: belted(path, 30, l), (0.45, 0.6)), Laid(body, BACK, lambda l: belted(rear, -30, l), (0.45, 0.6)), Laid(u.shirt, V(0, 0, -1), lambda l: [bar([(x, -7.6, HIP + 40) for x in lin(-4.4, 4.6, 4 if l == 0 else 3)], 1.6, (0, 1, 0))], (0.45, 0.6)))
    line = clay.curve(np.array([(0, *q) for q in path], float), 60); rounds, tapes = [], []
    for k in (7, 19, 31, 43):
        spot = clay.cast(body, np.array([[30, line[k][1], HIP + line[k][2]]], np.float32), FRONT)[0]; o = parts.on(lambda P: body(P) - 0.5, spot, (0, 0, 1), 1.5); way = V(0, *(line[k + 1] - line[k - 1])[1:]); up_ = unit(np.cross(o.R[:, 0], way)); up_ = up_ if up_[2] > 0 else -up_; f = clay.aim(o.o - up_ * 3.0, up_, o.R[:, 0], 0.62)
        rounds.append(turned([[(0, 0), (2.8, 0), (3.1, 0.5), (3.1, 8.0), (2.4, 8.9), (0.9, 9.0), (0.9, 10.4), (0, 10.4)], [(0, 0), (3.1, 0.2), (3.1, 8.2), (0, 9.4)], [(3.1, 0), (3.1, 8.2), (0, 9.4)]], f, (9, 6, 4))); tapes.append(turned([[(3.24, 3.0), (3.24, 5.6)], [(3.35, 3.0), (3.35, 5.6)], [(3.4, 3), (3.4, 5.6)]], f, (9, 6, 4)))
    hose = [h.w(6.0, -2.2, -4.4), h.w(6.4, -5.6, -7.0), h.w(2.6, -8.2, -10.0), C.w(5.6, -8.4, 8.8)]; ribbed = Made(lambda l: clay.tube(hose, (lambda x: 1.12 + 0.16 * (round(x * 17) % 2)) if l == 0 else 1.15, (18, 7, 4)[l], (7, 5, 3)[l]))
    return [*u.rows(hands=(BODY.palm(-1, 0.5, 0.16), None)), *u.pockets(), *u.carried(('Leather', 1.3, 2.0, 2.3, (80, 24, 0)), ('Leather', 2.5, 2.2, 2.3, (80, 24, 0)), mic=False), ('Hood', 'Hood', hood, (940, 300, 76), BODY.neck, dict(h=0.24, cuts=[(u.shirt.torso, 0.5)])), ('Rims', 'Gun', rims, (190, 60, 0), 'head', dict(h=0.15, cuts=[(hood, 0.2)])), ('Lens', 'Lens', lens, (90, 28, 12), 'head', dict(h=0.15, cuts=[(hood, 0.2)])),
            ('Filter', 'Gun', t.f['Filter'], (170, 50, 14), 'head', dict(h=0.17, cuts=[(hood, 0.3)])), ('Hose', 'Gun', ribbed, (9, 9, 0), BODY.neck, dict(apart=True)), ('Bandolier', 'Leather', band, (9, 9, 9), BODY.torso, {}), ('Rounds', 'Round', both(*rounds), (9, 9, 9), BODY.torso, dict(apart=True)), ('RoundBands', 'RoundBand', both(*tapes), (9, 9, 0), BODY.torso, dict(apart=True)), *canister()]


ROWS = []
def build(level):
    if not ROWS: ROWS.extend(sculpted())
    return drawn(ROWS, painted(MATS, ('Lens', 'RoundBand', 'CanBand')), level)


BONES = BODY.skeleton(can=('fistL', Q.o, Q.o + X * 5))


# --- the poses ---
def pose(up=0.0, spin=0.0, **k):
    """up: how high the canister is over his hand; spin: how far it has turned over."""
    P = stand(BODY, BONES, **k); P.set('can', turn(spin) @ P.rot['fistL'], (0, 0, up)); return P


HOLD, HAND = V(16.0, 12.5, 21.5), V(12.0, -12.5, 24.0)  # the canister in his left hand, and the other one
SET = dict(root=(-0.4, 0, -1.2), hips=(0.03, 0.1, 0), feet=[(-4.4, 0.6, 0, 0), (4.4, -0.4, 0, 0)], toes=(0.42, -0.06), lean=0.08, yaw=0.12, head=(0.04, -0.06, 0), hands=[tuple(HOLD), tuple(HAND)], bars=[(0.2, -0.1, 1), (0.3, 0.5, 0.8)], elbows=[(-0.5, 0.8, -0.8), (-0.5, -0.9, -0.6)])


def idle(u):
    """He tosses the canister over and catches it, once in a while; his lenses follow it up and down."""
    b, c = math.sin(math.tau * u), math.sin(math.tau * 2 * u); f = min(1.0, max(0.0, (u - 0.46) / 0.2)); air = 4 * f * (1 - f); dip = float(eased(u, [(0.0, 0.0), (0.3, 0.0), (0.4, -2.6), (0.46, 2.6), (0.56, 1.0), (0.66, 0.4), (0.7, -2.4), (0.82, 0.0)])); look = float(eased(u, [(0.0, 0.0), (0.1, -0.36), (0.24, -0.34), (0.36, 0.3), (0.72, 0.32), (0.88, 0.0)]))
    return {**SET, 'hands': [tuple(HOLD + V(0.2 * c, 0, 0.5 * c + dip)), tuple(HAND + V(0.4 * c, 0, 0.7 * c))], 'up': 8.6 * air, 'spin': math.tau * f if f < 1 else 0.0, 'root': (-0.4, 0.8 * b, -1.2 - 0.15 * c + 0.1 * dip), 'hips': (0.03, 0.1 + 0.03 * b, 0.03 * b), 'lean': 0.08 + 0.018 * c, 'yaw': 0.12 + 0.1 * look, 'roll': 0.03 * b,
            'head': (0.06 - 0.16 * air + 0.1 * smooth(0.3, 0.4, u) * smooth(0.84, 0.74, u), look, 0), 'shrug': ((0, 0, 0.35 * c + 0.2 * dip), (0, 0, 0.35 * c))}


def walk(u):
    s, c = wave(u, 0.02), wave(2 * u, 0.12); p = {**SET, 'yaw': 0.0, 'hips': (0.03, 0, 0), 'head': (0.05, 0, 0), 'hands': [(13.0 - 4.0 * s, 14.2, 20.5 - 0.9 * s - 0.6 * c), (6.5 + 8.0 * s, -13.6 + 1.6 * s, 19.8 + 2.6 * s - 0.5 * c)], 'elbows': [(-0.6, 0.8, -0.8), (-0.8, -0.8, -0.3)]}; return walked(p, u, half=11.5, stance=0.46, lift=5.0)


COCKED, FLUNG = V(-10.5, 15.0, 42.5), [(0.0, (-10.5, 15.0, 42.5)), (0.3, (-4.0, 16.0, 49.0)), (0.62, (13.0, 10.5, 51.0)), (1.0, (27.5, 6.0, 40.5)), (1.25, (25.0, -3.0, 27.0)), (1.6, (15.0, -10.0, 17.0))]  # (at 1 it leaves his hand; the game's canister flies from there)
def lobbed(k, v):
    """The canister drawn back `k` behind his ear, his weight on the back foot, his other arm out at his mark; then over the top and through `v`."""
    p = dict(SET); t = smooth(0.0, 0.9, v); on = smooth(0.4, 1.2, v); w = k * (1 - t); arc = lerp(HOLD, COCKED, k) + V(-1.0, 5.0, 2.0) * math.sin(math.pi * k) if v <= 0 else eased(v, FLUNG, False); aim = lerp(HAND, V(25, -7, 34.5), smooth(0.05, 0.8, k)); p['hands'] = [tuple(arc), tuple(lerp(aim, V(-2.5, -16, 22), smooth(0, 1.1, v)))]
    p['bars'] = [tuple(lerp(lerp(V(0.2, -0.1, 1), V(-0.7, 0.05, 0.72), k), V(0.8, -0.2, 0.35), t)), tuple(lerp(V(0.1, 0.4, 0.9), V(0.6, 0.3, 0.6), t))]; p['free'] = (v > 0, True); p['elbows'] = [tuple(lerp(lerp(V(-0.5, 0.8, -0.8), V(-0.4, 1, -0.05), k), V(0.3, 0.9, 0.3), t)), tuple(lerp(V(-0.2, -0.7, -0.9), V(-1, -0.6, 0.3), t))]; p['shrug'] = (tuple(lerp(V(0, 0, 0.4), lerp(V(-1.6, 0, 2.2), V(2.8, -1, 1.0), t), k)), (0.6 * w, 0, 0.6 * w))
    p['yaw'] = lerp(0.12, 0.78, k) * (1 - t) - 0.55 * t; p['hips'] = (0.02 + 0.14 * on, lerp(0.1, 0.42, k) * (1 - t) - 0.28 * t, 0); p['lean'] = lerp(0.08, -0.16, k) * (1 - t) + 0.34 * on; p['roll'] = 0.12 * w - 0.12 * t; p['head'] = (0.02 + 0.08 * on, -0.02 * w - 0.08 * t, 0.05 * w); lift = math.sin(math.pi * min(1, k)) if v <= 0 else 0
    p['root'] = (-0.4 - 3.0 * w + 3.2 * t, 0, -1.2 - 1.3 * w - 0.9 * on); p['feet'] = [(-5.2 + 0.8 * t, 0.6, 0, 0.08 * w + 0.75 * t), (5.4 + 1.6 * t, -0.2, 2.4 * lift + 1.0 * w, -0.24 * w)]; p['toes'] = (0.42 * (1 - 0.7 * t), -0.06); return p


SLOT = V(12.0, -1.6, HIP + 11.0)  # where on the bandolier he takes the next one (at 0.55: GasLobLook.cs GasHand)
def reach(u):
    """Through with the throw, then to the bandolier for another, up out of its loop and into his hand (the flight's second)."""
    if u < 0.2: return lobbed(1, 1 + u * 3)
    a = lobbed(1, 1.6); k = smooth(0.2, 0.5, u); p = {q: lerp(a[q], SET[q], k) for q in ('root', 'hips', 'lean', 'yaw', 'head')}; p.update(roll=0.0, feet=[tuple(lerp(x, y, k)) for x, y in zip(a['feet'], SET['feet'])], toes=tuple(lerp(a['toes'], SET['toes'], k))); at = eased(u, [(0.2, a['hands'][0]), (0.34, (17.0, -6.0, 20.0)), (0.5, SLOT + V(1.5, 0, -1.0)), (0.56, SLOT), (0.68, SLOT + V(3.5, 3.0, 5.0)), (0.86, HOLD + V(0.5, 0, 1.0)), (1.0, HOLD)], False)
    chest = smooth(0.3, 0.5, u) * smooth(0.8, 0.6, u); p['hands'] = [tuple(at), tuple(eased(u, [(0.2, a['hands'][1]), (0.5, (10.5, -13.5, 22.0)), (1.0, HAND)], False))]; p['bars'] = [tuple(lerp(lerp(a['bars'][0], V(0.05, -0.35, 1), k), V(0.2, -0.1, 1), smooth(0.6, 0.86, u))), (0.3, 0.5, 0.8)]; p['elbows'] = [(-0.3, 1, -0.35), (-0.6, -0.9, -0.4)]; p['free'] = (u < 0.5, True)
    p['head'] = (float(p['head'][0]) + 0.3 * chest, -0.1 * chest - 0.06, 0); p['yaw'] = float(p['yaw']) - 0.1 * chest; p['lean'] = float(p['lean']) + 0.04 * chest; p['shrug'] = (tuple(V(1.6, -1.0, 0.4) * chest), (0, 0, 0)); return p


CLIPS = [('Idle', idle, 44, True), ('Walk', walk, 16, True), ('Wind', lambda u: lobbed(1 - (1 - u) ** 1.7, 0), 12, False), ('Throw', lambda u: lobbed(1, max(1e-6, u)), 9, False), ('Reach', reach, 24, False)]  # name, pose(0-1), frames, loops

if __name__ == '__main__': make('GasGrenadier', BONES, build, CLIPS, pose); print('at rest (GrenadierModel.cs): the top of the canister', CAN.w(0, 0, 12).round(2))

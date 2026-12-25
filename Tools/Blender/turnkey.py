"""Models, rigs and animates the Turnkey in Blender: writes Turnkey.blend, which export.py turns into the game's mesh.
  python Tools/Blender/turnkey.py       then  python Tools/Blender/export.py Tools/Blender/Turnkey.blend     (as guard.py)
The lineup's Turnkey (WardenLineup): the prison's janitor in mustard overalls, a beanie with a red bobble, a ring of brass keys at his hip (on a bone of
its own, it swings), a Floor Mine on his back and his hammer. The trap he sets and the peg he drives have materials of their own: the game shows them
only while he's at it."""
from officers import *

# --- the materials; the game gives them their colours of the moment (Game/Views/Models/TurnkeyModel.cs) ---
MATS = dict(Shirt=(0.11, 0.13, 0.21), Overalls=(0.48, 0.32, 0.07), Patch=(0.25, 0.17, 0.05), Strap=(0.22, 0.13, 0.03), Trim=(0.16, 0.19, 0.29), Glove=(0.1, 0.06, 0.03), Cuff=(0.18, 0.13, 0.08), Boot=(0.06, 0.03, 0.015), Sole=(0.05, 0.05, 0.06), Brass=(1.0, 0.62, 0.1), Red=(0.65, 0.05, 0.03), Steel=(0.35, 0.4, 0.5),
            Wood=(0.27, 0.13, 0.04), Iron=(0.1, 0.11, 0.15), Mine=(0.14, 0.18, 0.06), Light=(1.0, 0.1, 0.05), Knit=(0.035, 0.04, 0.055), Brim=(0.75, 0.5, 0.07), Skin=FACE['Skin'], Hair=(0.07, 0.04, 0.02), Brow=(0.07, 0.04, 0.02), Stubble=(0.42, 0.25, 0.17), Mouth=(0.12, 0.03, 0.03), Eye=FACE['Eye'], Pupil=FACE['Pupil'],
            Trap=(0.09, 0.11, 0.05), Plate=(0.35, 0.4, 0.26), TrapLight=(1.0, 0.1, 0.05), Peg=(0.35, 0.4, 0.5))
SHINE.update(Brass=(0.25, 1), Iron=(0.35, 1), Peg=(0.3, 1))

BODY = Folk(16.6, reach=23.0, hand=1.04, grip=(1.05, 0.6), foot=6.2, hem=4.6, gap=4.7, wide=1.05); HIP, S = BODY.hip, BODY.hand
Q = BODY.hold(1); HAM = clay.Fr(Q.o, R=Q.R, s=S); FACE_AT = V(5.9, 0, 16.0)  # his hammer: its handle along the hole in his fist, its face the way his knuckles go; FACE_AT: what it strikes with, in that frame
TRAP = V(12.5, 0, 0)  # where he sets a trap, ahead of him


def hammer():
    own = dict(apart=True); face = clay.aim(HAM.w(1.2, 0, 16), HAM.R[:, 0], HAM.R[:, 2], S); claw = [(-1.4, 1.1), (-4.2, 0.9), (-6.9, -1.2), (-6.5, -1.7), (-1.4, -1.0)]; up = lambda line: [(x, z + 16) for x, z in line]
    wood = [[(0, -4.6), (1.2, -4.4), (1.3, -3.4), (1.0, -1.0), (0.95, 5.0), (0.85, 11.0), (1.0, 17.8), (0, 17.9)], [(0, -4.6), (1.3, -4.0), (0.95, 4.0), (1.0, 17.8), (0, 17.9)], [(0, -4.6), (1.2, -4.0), (1.1, 17.0)]]
    return [('Handle', 'Wood', turned(wood, clay.Fr(HAM.o, R=HAM.R, s=S), (9, 6, 4)), (9, 9, 9), 'fistL', own), ('Cheek', 'Iron', block(HAM, (up([(-1.9, -1.4), (1.9, -1.4), (1.9, 1.4), (-1.9, 1.4)]), 1.6), *[(up(claw), q) for q in ((0.3, 1.2), (-1.2, -0.3))], soft=0.35, far=1), (9, 9, 9), 'fistL', own),
            ('Face', 'Iron', turned([[(1.2, 0), (1.2, 2.2), (2.0, 2.9), (2.15, 4.3), (1.8, 4.7), (0, 4.7)], [(1.2, 0), (2.05, 2.8), (2.05, 4.7), (0, 4.7)], [(1.3, 0), (2.2, 4.7), (0, 4.7)]], face, (12, 7, 4)), (9, 9, 9), 'fistL', own)]


def ring_of_keys(o):
    """A big ring hung at o, five keys fanned out from the bottom of it, each a bow, a shank and a bit."""
    f = clay.Fr(o, R=clay.Fr(yaw=0.25).R); R = 3.8; own = dict(apart=True); a = lin(0, math.tau, 18, endpoint=False); band = Made(lambda l: clay.tube([f.w(math.cos(q) * R, 0, math.sin(q) * R) for q in a[:: (1, 2, 3)[l]]], 0.46, (18, 9, 6)[l], (6, 4, 3)[l], True, False))
    def keys(l):
        ms = []
        for i in range(5)[:: 1 if l < 2 else 2]:
            b = (i - 2) * 0.36 - 0.1; k = 1.0 if i % 3 else 1.14; g = clay.Fr(f.w(math.sin(b) * R, (i % 2 - 0.5) * 0.9, -math.cos(b) * R + 0.5), R=f.R @ clay.Fr(pitch=-b).R @ clay.Fr(yaw=(-1) ** i * 0.5).R, s=k)
            c = [math.tau * (j + 0.5) / 6 for j in range(6)]; bow = [(1.35 * math.cos(q), -1.0 + 1.2 * math.sin(q)) for q in c]; ms.append(block(g, ([(-0.36, -8.2), (0.36, -8.2), (0.36, -1.8), (-0.36, -1.8)], 0.32), (bow, 0.32), ([(0.3, -8.1), (1.7, -8.1), (1.7, -6.1 - 0.5 * (i % 2)), (0.3, -6.1 - 0.5 * (i % 2))], 0.28), soft=0.0, far=1).at(l))
        return clay.join(ms)
    return [('Ring', 'Brass', band, (9, 9, 9), 'keys', own), ('Keys', 'Brass', Made(keys), (9, 9, 9), 'keys', own)]


def disc_mine(f, names, bone, k=1.0):
    """A Floor Mine in the frame f: its body, a pressure plate, a red light."""
    own = dict(apart=True); r = lambda *p: [(x * k, z * k) for x, z in p]
    return [(names[0], names[1], turned([r((0, 0), (5.4, 0), (5.8, 0.4), (5.8, 1.6), (5.2, 2.2), (3.4, 2.4)), r((0, 0), (5.7, 0.1), (5.7, 1.8), (3.4, 2.4)), r((5.8, 0), (5.6, 2.0), (3.4, 2.4))], f, (16, 9, 6)), (9, 9, 9), bone, own), (names[2], names[3], turned([r((3.5, 2.2), (3.3, 3.0), (2.6, 3.4), (0, 3.4)), r((3.5, 2.2), (3.0, 3.4), (0, 3.4)), r((3.5, 2.2), (0, 3.5))], f, (12, 7, 5)), (9, 9, 9), bone, own),
            (names[4], names[5], turned([r((1.0, 3.3), (0.9, 3.9), (0, 4.3)), r((1.1, 3.3), (0, 4.3)), r((1.2, 3.3), (0, 4.3))], f, (8, 5, 3)), (9, 9, 9), bone, own)]


def sculpted():
    u = Uniform(BODY, 91, top=7.4, bag=0.6, end=0.6, trigger=False, belly=1.7); t, H, C, shirt, legs = u.t, u.H, u.C, u.shirt, u.legs; h = u.p.head(22.2, 1.05); parts.head(t, h, O, brow=0.05, mouth='worry', nose=1.28, jaw=0.96, hair=O, ears=1.12, lids=0.0); lineup.beanie(t, h); trunk = lambda P: parts.any_(shirt.torso(P), legs(P)); own = dict(apart=True)
    def bib(P):  # (the lineup's: up over his belly, square and high in front, lower round the back)
        q = C(P); y = np.abs(q[:, 1]); top = np.where(q[:, 0] > 0, np.interp(y, [0, 5.0, 6.0, 7.6, 9.5, 11], [11.2, 11.2, 10.6, 6.4, 4.2, 3.8]), np.interp(y, [0, 3.4, 6.5, 11], [9.6, 8.6, 5.0, 3.8])); return clay.smax(clay.smax(trunk(P) - 0.6, q[:, 2] - top, 0.25), -1.4 - q[:, 2], 0.3)
    over = lambda P: parts.any_(shirt.body(P), bib(P)); hats = lambda P: np.minimum(t.f['Beanie'](P), t.f['Brim'](P)); strip = lambda at, half=1.2: bar(at, half, (0, 1, 0)); ends = lambda a, b, l, n=4: lin(a, b, n if l == 0 else 2)
    braces = both(Laid(over, FRONT, lambda l: [strip([(30, k * (4.4 + 0.18 * (z - 10)), HIP + z) for z in ends(9.4, 15.4, l)]) for k in (-1, 1)], 0.4), Laid(over, V(0, 0, -1), lambda l: [strip([(x, k * 5.7, HIP + 40) for x in ends(-3.6, 3.4, l)]) for k in (-1, 1)], 0.4), Laid(over, BACK, lambda l: [strip([(-30, k * (5.6 - 0.45 * (15 - z)), HIP + z) for z in ends(15.0, 8.0, l)]) for k in (-1, 1)], 0.4))
    spots = [parts.on(lambda P: over(P) - 0.5, clay.cast(over, np.array([[30, k * 4.4, HIP + 10.0]], np.float32), FRONT)[0], (0, 0, 1), 0.1) for k in (-1, 1)]; buckles = lambda P: np.minimum.reduce([clay.cut(clay.box(o(P), (0.1, 0, 0), (0.32, 1.6, 1.3), 0.22), clay.box(o(P), (0.2, 0, 0.1), (1, 0.95, 0.62), 0.15), 0.08) for o in spots])
    pocket = Laid(bib, FRONT, lambda l: [bar([(30, 0, HIP + z) for z in ends(5.4, 9.4, l, 3)], 3.3, (0, 1, 0))], 0.22); knee = Laid(legs, FRONT, lambda l: [bar([(30, BODY.foot - 1.2, BODY.knee[2] + z) for z in ends(-2.2, 2.6, l, 3)], 2.3, (0, 1, 0))], 0.2); seam = Laid(bib, FRONT, lambda l: [bar([(30, y, HIP + 10.7) for y in ends(-5.0, 5.0, l, 5)], 0.22, (0, 0, 1))], 0.2)
    peep = [clay.cast(bib, np.array([[30, y, HIP + 9.4]], np.float32), FRONT)[0] + V(0.5, 0, 0) for y in (-1.5, -0.2)]; tool = lambda o, tall: Made(lambda l: clay.tube([o - V(0, 0, 1), o + V(0.1, 0, tall)], 0.5, 2, 6 if l == 0 else 4))
    hk = parts.seat(trunk, H, -1.42, -0.6, 0.8); hook = lambda P: parts.any_(clay.box(hk(P), (-0.1, 0, 0), (0.6, 1.3, 0.8), 0.3), clay.tor(hk(P), (0.9, 0, -0.9), (0, 1, 0), 0.85, 0.32)); hang = hk.w(1.5, 0, -1.4)
    b = parts.seat(over, clay.Fr(C.w(0, 0, 7.8), R=clay.Fr(yaw=math.pi).R), 0, 0, 0.3); back = clay.Fr(b.o, R=np.stack([b.R[:, 2], -b.R[:, 1], b.R[:, 0]], 1)); p = clay.aim(BODY.hold(-1).o, BODY.hold(-1).R[:, 2], BODY.hold(-1).R[:, 0], S); floor = clay.Fr(TRAP)
    rows = [('Shirt', 'Shirt', shirt, (1250, 400, 116), BODY.top, dict(cuts=[(above(HIP + 1), 0), (u.cuffs, 0.5), (bib, 0.35)])), ('Overalls', 'Overalls', legs, (880, 290, 88), BODY.legs, dict(cuts=[(below(HIP - 0.6), 0)], keep=lambda c: c[:, 2] > BODY.hem - 0.7)), ('Bib', 'Overalls', bib, (460, 150, 50), BODY.torso, dict(h=0.24, cuts=[(shirt.torso, 0.3)])),
            ('Cuffs', 'Cuff', u.cuffs, (240, 76, 0), BODY.cuffs, dict(h=0.2)), ('Braces', 'Strap', braces, (9, 9, 9), 'chest', {}), ('Buckles', 'Brass', buckles, (110, 24, 0), 'chest', dict(h=0.12, cuts=[(over, 0.05)])), ('Pocket', 'Patch', pocket, (9, 9, 0), BODY.torso, {}), ('Hem', 'Patch', seam, (9, 0, 0), BODY.torso, {}), ('Knee', 'Patch', knee, (9, 9, 0), BODY.legs, {}),
            ('Pencil', 'Red', tool(peep[0], 1.8), (9, 0, 0), BODY.torso, {}), ('Driver', 'Steel', tool(peep[1], 2.5), (9, 0, 0), BODY.torso, {}), ('Hook', 'Brass', hook, (70, 0, 0), 'pelvis', dict(h=0.14, cuts=[(trunk, 0.1)])), *ring_of_keys(hang - V(0, 0, 3.4)),
            *disc_mine(back, ('Mine', 'Mine', 'MinePlate', 'Mine', 'MineLight', 'Light'), 'chest'), *disc_mine(floor, ('Trap', 'Trap', 'TrapPlate', 'Plate', 'TrapLight', 'TrapLight'), 'trap', 1.15), ('Peg', 'Peg', Made(lambda l: clay.join([clay.tube([p.w(0, 0, -6), p.w(0, 0, 5.4)], 0.62 * S, 2, 6 if l == 0 else 4), clay.tube([p.w(0, 0, 5.2), p.w(0, 0, 6.2)], 1.2 * S, 2, 8 if l == 0 else 4)])), (9, 9, 0), 'fistR', own),
            *face_rows(t, h, BODY, buzz=False, mouth='worry', cover=[hats, t.f['Hair']]), ('Hair', 'Hair', t.f['Hair'], (130, 40, 12), 'head', dict(h=0.2, cuts=[(hats, 0.25)])), ('Beanie', 'Knit', t.f['Beanie'], (400, 130, 40), 'head', dict(h=0.2, cuts=[(t.f['Brim'], 0.25)])), ('Brim', 'Brim', t.f['Brim'], (330, 100, 34), 'head', dict(h=0.2, cuts=[(t.f['Head'], 0.1)])), ('Bobble', 'Red', t.f['Bobble'], (150, 44, 14), 'head', dict(h=0.2, cuts=[(t.f['Beanie'], 0.3)]))]
    for k in (-1, 1): rows.append(('Hand' + 'RL'[k > 0], 'Glove', BODY.fist(k), (410, 114, 24), BODY.fists, dict(h=0.16, cuts=[(u.cuffs, 0.3), (shirt, 0.3)])))
    return rows + hammer() + boot_rows(t, legs, BODY)


ROWS = []
def build(level):
    if not ROWS: ROWS.extend(sculpted())
    return drawn(ROWS, painted(MATS, ('Light', 'TrapLight')), level)


BONES = BODY.skeleton(keys=('pelvis', V(1, -10.5, HIP - 1.6), V(1, -10.5, HIP - 8)), trap=(None, TRAP, TRAP + V(0, 0, 4)))


# --- the poses ---
def pose(keys=(0, 0), trap=(0, 0, 0), tilt=0.0, **k):
    """keys: how far the ring swings back and out; trap: how far the trap is from its place on the floor, `tilt`ed."""
    P = stand(BODY, BONES, **{'free': (False, True), **k}); P.set('keys', turn(keys[0], 0, 0.12 + keys[1])); P.set('trap', turn(tilt), trap); return P


def swung(at, bar_, face):
    """His hammer's face at `at`, the handle's far end the way bar_, its face looking `face`: where his fist is."""
    b = unit(V(*bar_)); f = V(*face); f = unit(f - b * np.dot(f, b)); return np.asarray(at, float) - (f * FACE_AT[0] + b * FACE_AT[2]) * S, b, f


SET = dict(root=(-0.4, 0, -1.4), hips=(0.04, 0, 0), feet=[(-3.4, 0.4, 0, 0), (3.6, -0.4, 0, 0)], toes=(0.2, -0.1), lean=0.2, yaw=-0.08, head=(0.04, 0.06, 0.03), hands=[(13.0, 12.6, 22.6), (13.0, -10.5, 18.0)], bars=[(-0.5, 0.2, 0.84), (0.3, 0.5, 0.8)], elbows=[(-0.4, 1, -0.8), (-0.5, -0.9, -0.6)])


def idle(u):
    """Hunched and jumpy: a look over one shoulder, then quick over the other, his hammer shifted on his shoulder; his keys never quite still."""
    c, d = math.sin(math.tau * 2 * u), math.sin(math.tau * 4 * u); look = float(eased(u, [(0.0, 0.06), (0.06, 0.7), (0.26, 0.74), (0.33, -0.62), (0.5, -0.7), (0.57, 0.06), (0.92, 0.0)])); start = smooth(0.29, 0.35, u) * smooth(0.5, 0.4, u); heft = smooth(0.6, 0.66, u) * smooth(0.8, 0.72, u); b = math.sin(math.tau * u)
    return {**SET, 'root': (-0.4 - 0.8 * start, 0.9 * b, -1.4 + 0.3 * c - 0.9 * start), 'hips': (0.04, 0.05 * b, 0.03 * b), 'lean': 0.2 + 0.02 * c + 0.05 * start, 'yaw': -0.08 + 0.24 * look, 'roll': 0.03 * b, 'head': (0.04 + 0.05 * start, look, 0.03 - 0.05 * look), 'hands': [tuple(V(13.0, 12.6, 22.6) + V(0.3 * c, 0, 0.5 * c + 2.6 * heft - 0.8 * start)), tuple(V(13.0, -10.5, 18.0) + V(0.4 * d * start, 0, 0.5 * c + 1.6 * start))],
            'bars': [(-0.5 + 0.3 * heft, 0.2, 0.84), (0.3, 0.5, 0.8)], 'shrug': ((0, 0, 0.3 * c + 1.0 * start), (0, 0, 0.3 * c + 1.0 * start)), 'keys': (0.1 * c + 0.16 * d * (start + heft), 0.05 * d)}


HALF, STANCE = 11.5, 0.22  # his run: a cycle covers 2 * HALF / STANCE = 104.5
def run(u):
    """Off he scurries, knees up, his hammer and his other fist pumping, the keys flying."""
    a = math.tau * (u + 0.06); s = math.cos(a); up = math.cos(2 * a)  # (s 1: the left foot ahead)
    return {**SET, 'feet': [step(u + STANCE / 2, HALF, 7.5, 0.95, STANCE), step(u + 0.5 + STANCE / 2, HALF, 7.5, 0.95, STANCE)], 'toes': (0.0, 0.0), 'root': (0, 0.4 * math.sin(a), -1.0 - 1.1 * up), 'hips': (0.16, -0.2 * s, -0.04 * math.sin(a)), 'lean': 0.4 + 0.03 * up, 'yaw': 0.16 * s, 'roll': 0.04 * math.sin(a), 'head': (0.02 - 0.04 * up, 0, 0),
            'hands': [(5.0 - 9.0 * s, 14.6 - 1.0 * s, 21.0 - 3.0 * s), (6.0 + 9.5 * s, -13.2 + 2.6 * s, 20.0 + 3.4 * s)], 'bars': [(0.55, -0.1, 0.84 - 0.2 * s), (0.4, 0.3, 0.86)], 'elbows': [(-1, 0.7, -0.1), (-1, -0.7, -0.1)], 'keys': (0.45 + 0.5 * up, 0.35 + 0.2 * s)}


KNEEL = dict(root=(-1.0, 0.6, -8.4), hips=(0.2, 0.1, 0), feet=[(7.0, 0.8, 0, 0), (-7.5, -0.4, 0, 1.0)], toes=(0.12, 0.0), lean=0.62, yaw=0.02, head=(0.5, 0, 0), elbows=[(-0.5, 1, 0.1), (-0.3, -1, 0.2)])
TAP = swung(TRAP + V(0, 0, 4.4), (0.28, -0.94, 0.04), (0, 0, -1)); COCK = swung(TRAP + V(1.0, 5.0, 17.5), (0.35, -0.62, 0.7), (0.3, -0.6, -0.7))
def plant(u):
    """Down on a knee with a trap from under his arm; he sets it on the floor, taps it home twice and is up again (his hammer lands at 0.52 and 0.76)."""
    d = smooth(0.0, 0.26, u) * smooth(1.0, 0.86, u); s = {q: lerp(SET[q], KNEEL[q], d) for q in ('root', 'hips', 'lean', 'yaw', 'head')}; k = float(eased(u, [(0.0, 0.0), (0.26, 0.0), (0.42, 0.05), (0.52, 1.0), (0.56, 0.95), (0.66, 0.25), (0.76, 1.0), (0.81, 0.95), (1.0, 0.6)], False)); set_ = smooth(0.04, 0.34, u); go = smooth(0.24, 0.42, u) * smooth(1.0, 0.88, u)
    at = lerp(COCK[0], TAP[0], k) + V(-1, 1.5, 1) * math.sin(math.pi * min(1, max(0, k))); b = lerp(COCK[1], TAP[1], k); f = lerp(COCK[2], TAP[2], k); trap = lerp(V(-1.5, -10.0, 15.0), V(0, 0, 0), set_) + V(1, 0, 4) * math.sin(math.pi * set_); held = TRAP + trap + V(0.5, -5.5, 3.6); off = smooth(0.82, 1.0, u)
    return {**s, 'feet': [tuple(lerp(V(*x), V(*y), d) + V(0, 0, 1.5 * math.sin(math.pi * d) * (i == 0), 0)) for i, (x, y) in enumerate(zip(SET['feet'], KNEEL['feet']))], 'toes': tuple(lerp(SET['toes'], KNEEL['toes'], d)), 'hands': [tuple(lerp(V(*SET['hands'][0]), at, go)), tuple(lerp(lerp(V(*SET['hands'][1]), held, smooth(0, 0.12, u)), V(*SET['hands'][1]), off))],
            'bars': [tuple(lerp(V(*SET['bars'][0]), b, go)), tuple(lerp(V(0.5, 0.75, 0.3), V(0.3, 0.5, 0.8), off))], 'point': (tuple(lerp(V(0.6, 0.0, 0.3), f, go)), None), 'elbows': [tuple(lerp(V(*x), V(*y), d)) for x, y in zip(SET['elbows'], KNEEL['elbows'])], 'trap': tuple(trap), 'tilt': 0.9 * (1 - set_), 'keys': (0.3 * d + 0.12 * math.sin(math.tau * 3 * u), 0.25 * d), 'shrug': ((1.0 * k * go, 0, 0), (1.4 * d, 0.8 * d, -0.6 * d))}


PEG = V(17.0, -4.5, 16.0)  # where his other fist holds the peg
HIT = swung(PEG + V(0, 0, 6.2 * S), (0.5, -0.86, 0.02), (0, 0, -1)); BACK_ = (V(4.0, 15.5, 36.0), unit(V(-0.45, 0.1, 0.88)), unit(V(0.85, -0.25, 0.4)))
def nail(u):
    """Three blows on a peg held low in his other hand, his weight in each (they land at 0.27, 0.57 and 0.87)."""
    k = float(eased(u, [(0.0, 0.3), (0.15, 0.0), (0.27, 1.0), (0.31, 0.94), (0.45, 0.0), (0.57, 1.0), (0.61, 0.94), (0.75, 0.0), (0.87, 1.0), (0.92, 0.95), (1.0, 0.7)], False)); arc = math.sin(math.pi * min(1, max(0, k)))
    return {**SET, 'root': (-0.6 + 1.2 * k, 0, -1.6 - 2.4 * k), 'hips': (0.06 + 0.08 * k, 0.12 - 0.12 * k, 0), 'feet': [(-4.4, 0.6, 0, 0.0), (5.2, -0.6, 0, 0)], 'lean': 0.2 + 0.24 * k, 'yaw': 0.36 - 0.44 * k, 'roll': 0.05 - 0.06 * k, 'head': (0.24 + 0.16 * k, -0.12, 0), 'hands': [tuple(lerp(BACK_[0], HIT[0], k) + V(4.5, 2.0, 2.0) * arc), tuple(PEG)], 'bars': [tuple(lerp(BACK_[1], HIT[1], k)), (0, 0, 1)], 'point': (tuple(lerp(BACK_[2], HIT[2], k)), None), 'free': (False, False),
            'elbows': [(-0.5, 1, -0.1), (-0.4, -0.9, -0.6)], 'shrug': ((1.8 * k - 0.8, 0, 1.4 * (1 - k)), (0.6, 0.4, 0)), 'keys': (0.3 * math.cos(math.tau * (u - 0.3) / 0.3), 0.1)}


CLIPS = [('Idle', idle, 40, True), ('Run', run, 16, True), ('Plant', plant, 24, False), ('Build', nail, 32, False)]  # name, pose(0-1), frames, loops

if __name__ == '__main__': make('Turnkey', BONES, build, CLIPS, pose); print('at rest (TurnkeyModel.cs): the top of the peg', clay.aim(BODY.hold(-1).o, BODY.hold(-1).R[:, 2], BODY.hold(-1).R[:, 0], S).w(0, 0, 6.2).round(2))

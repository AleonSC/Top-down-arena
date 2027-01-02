"""Models, rigs and animates the Guard (and its Sergeant) in Blender: writes Guard.blend, which export.py turns into the game's mesh.
  python Tools/Blender/guard.py        then  python Tools/Blender/export.py Tools/Blender/Guard.blend     (bpy, numpy and scikit-image)
Running it again overwrites Guard.blend: once that has been edited by hand, only export.py is needed.
The lineup's Guard (WardenLineup): khaki and a tie, a gold star, a peaked cap, a side-handled nightstick; the Sergeant's chevrons, gold band and
walrus moustache are materials of their own, shown on a Sergeant."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from prisonfolk import *

# --- the materials; the game gives them their colours of the moment (Game/Views/Models/GuardModel.cs) ---
MATS = dict(Shirt=(0.57, 0.42, 0.2), Trim=(0.68, 0.53, 0.3), Strap=(0.36, 0.28, 0.17), Slacks=(0.03, 0.04, 0.08), Stripe=(0.35, 0.26, 0.13), Tie=(0.02, 0.02, 0.025), Skin=(0.78, 0.47, 0.29), Hair=(0.045, 0.02, 0.012), Tash=(0.045, 0.02, 0.012),
            Walrus=(0.045, 0.02, 0.012), Eye=(0.9, 0.88, 0.8), Pupil=(0.02, 0.015, 0.012), Cap=(0.03, 0.045, 0.12), Band=(0.015, 0.015, 0.02), Peak=(0.012, 0.012, 0.015), Gold=(1.0, 0.62, 0.12), Belt=(0.015, 0.015, 0.02), Pouch=(0.1, 0.045, 0.02),
            Radio=(0.03, 0.035, 0.05), Lamp=(1.0, 0.1, 0.08), Boot=(0.015, 0.015, 0.02), Sole=(0.05, 0.05, 0.06), Stick=(0.03, 0.035, 0.075), Chevron=(1.0, 0.62, 0.12))
SHINE = dict(Peak=(0.15, 0), Gold=(0.25, 1), Chevron=(0.35, 1), Boot=(0.35, 0), Belt=(0.4, 0), Stick=(0.3, 0), Eye=(0.2, 0))

LEAN, LONG = 0.6, 36.0  # the stick: how far it leans from square in the fist toward the knuckles, how long ahead of it
BODY = Folk(18.0, reach=23.4, hand=1.08, grip=1.2, lean=(LEAN, 0)); HIP = BODY.hip
TIE = V(5.2, 0, HIP + 14.6), V(8.7, 0, HIP + 8.8), V(8.0, 0, HIP + 2.3)  # his tie, two bones: from the knot, its bend, its tip


def sculpted():
    """The pieces: name, material, field or mesh, triangles at each level, bones, how it is cut."""
    t = Take(); p = BODY.p; H, C = p.hip, p.chest; O = parts.INK
    for k in (-1, 1): parts.boot(t, 'Boot' + 'RL'[k > 0], p.feet[k > 0], k, laces=False)
    legs = parts.trousers(t, p, O, (4.9, 4.1, 3.5), hem=BODY.hem - 0.5, end=0.3, amp=0.35); shirt = parts.shirt(t, p, O, BODY.wrists(), seed=4, cuff=O, bend=((-1, -0.1, 0), (-1, 0.1, 0)), reach=23.4, r=(4.1, 3.4, 2.7), tuck=0.35)
    parts.collar(t, p, shirt.body, O, tie=O); both = lambda P: parts.any_(shirt.torso(P), legs(P)); belt = parts.belt(t, p, both, z=-0.6, w=1.7, off=0.75); h = p.head(22.2, 1.06)
    parts.head(t, h, O, brow=0.55, moustache=(O, 'tash'), hair=O, jaw=1.08); tash = t.f['Moustache']; w = Take(); parts.head(w, h, O, moustache=(O, 'walrus')); parts.cap_(t, h, O, O, O)
    q = BODY.hold(1, LEAN); parts.baton(t, clay.aim(q.o, AN, q.R[:, 2]), LONG, k=1.15); pch = Take(); parts.pouch(pch, 'A', belt, H, 0.95, -0.9, O); parts.pouch(pch, 'B', belt, H, 1.9, -1.1, O, 1.9, 2); parts.pouch(pch, 'C', belt, H, 2.7, -1.1, O, 2.2, 1.8); parts.radio(pch, belt, H, -1.75, -0.7, shirt, C)
    body = shirt.body; band = lambda P: np.minimum(t.f['CapBand'](P), t.f['CapCrown'](P)); mid = HIP - 0.6
    F_, out = V(-1, 0, 0), lambda k: V(0, -k, 0); A = BODY.arm; lin = lambda a, b, n: np.linspace(a, b, n)
    tie = Laid(body, F_, lambda l: [bar([(30, 0, HIP + z) for z in ((14.8, 12, 9, 6, 4, 2.4) if l == 0 else (14.8, 9, 4, 2.4))], (0.9, 1.1, 1.4, 1.7, 1.75, 0.1) if l == 0 else (0.9, 1.4, 1.75, 0.1), (0, 1, 0))])
    def tied(q): a, b = smooth(TIE[0][2] + 0.3, TIE[0][2] - 1.2, q[2]), smooth(TIE[1][2] + 1.2, TIE[1][2] - 1.2, q[2]); return dict(chest=1 - a, tieA=a) if b <= 0 else dict(tieA=1 - b, tieB=b)
    pocket = Laid(body, F_, lambda l: [bar([(30, k * 5.1, HIP + z) for z in lin(6.7, 11, 3)], 2.2, (0, 1, 0)) for k in (-1, 1)], 0.15)
    flap = Laid(body, F_, lambda l: [[[(30, k * 5.1 + y, HIP + z) for z in (9.9 - (0.7 if y == 0 else 0), 11.5)] for y in (-2.5, 0, 2.5)] for k in (-1, 1)], 0.4)
    board = Laid(shirt, V(0, 0, -1), lambda l: [bar([(-0.6, k * y, HIP + 40) for y in lin(5.2, 11.4, 4 if l == 0 else 2)], (2, 2, 1.9, 1.5) if l == 0 else 1.9, (1, 0, 0)) for k in (-1, 1)], 0.35)
    def star5(l): a = lin(0, math.tau, 11) + math.pi / 2; r = np.where(np.arange(11) % 2 == 0, 2.3, 1.05); m = V(30, 5.4, HIP + 13.1); return [[[m, m + V(0, math.cos(q) * w, math.sin(q) * w)] for q, w in zip(a, r)]]
    star = Laid(body, F_, star5, 0.6); shin = lambda l: lin(HIP - 2.4, BODY.hem + 0.6, 7 if l == 0 else 4)
    stripes = [Laid(legs, out(k), lambda l, k=k: [bar([(0.2, k * 30, z) for z in shin(l)], 0.75, (1, 0, 0))], 0.15) for k in (-1, 1)]
    def chevron(k):
        def rows(l):
            r = []
            for i in range(3 if l < 2 else 2):
                pts = [A.at(1.6 + i * 2.1 + 0.62 * abs(x) + (0.6 * i if l == 2 else 0), x, 5.5, k) for x in ((-2.5, -1.3, 0, 1.3, 2.5) if l == 0 else (-2.5, 0, 2.5))]; r.append(bar(pts, 0.62 if l < 2 else 0.9, AD * V(1, k, 1)))
            return r
        return Laid(shirt, -AN * V(1, k, 1), rows, 0.35, 4)
    face = t.f['Head']
    eye = lambda P: np.minimum(t.f['EyeL'](P), t.f['EyeR'](P)); pupils = Laid(eye, F_, lambda l: [disc(h.w(12, s * 2.0, 0.2), 0.66, 8 if l == 0 else 4) for s in (-1, 1)], 0.05)
    cuffs = lambda P: np.minimum(t.f['ShirtCuffL'](P), t.f['ShirtCuffR'](P)); R = BODY; T = R.torso
    rows = [
        ('Shirt', 'Shirt', shirt, (1500, 480, 130), R.top, dict(cuts=[(above(mid + 0.9), 0), (cuffs, 0.5)])),
        ('Slacks', 'Slacks', legs, (900, 300, 90), R.legs, dict(cuts=[(below(mid - 0.9), 0)], keep=lambda c: c[:, 2] > BODY.hem - 0.7)),
        ('Cuffs', 'Trim', cuffs, (220, 70, 0), R.cuffs, dict(h=0.2)),
        ('Collar', 'Trim', t.f['Collar'], (260, 80, 0), 'chest', dict(h=0.16, cuts=[(shirt.body, 0.2)])),
        ('Knot', 'Tie', t.f['TieKnot'], (50, 0, 0), 'chest', dict(h=0.2, cuts=[(shirt.body, 0.2)])),
        ('Tie', 'Tie', tie, (9, 9, 9), tied, {}), ('Pockets', 'Trim', pocket, (9, 0, 0), 'chest', {}), ('Flaps', 'Trim', flap, (9, 9, 0), 'chest', {}), ('Boards', 'Strap', board, (9, 9, 9), 'chest', {}), ('Star', 'Gold', star, (9, 9, 9), 'chest', {}),
        ('StripeR', 'Stripe', stripes[0], (9, 9, 0), R.legs, {}), ('StripeL', 'Stripe', stripes[1], (9, 9, 0), R.legs, {}), ('ChevronsR', 'Chevron', chevron(-1), (9, 9, 9), R.top, {}), ('ChevronsL', 'Chevron', chevron(1), (9, 9, 9), R.top, {}),
        ('Belt', 'Belt', belt, (260, 90, 30), 'pelvis', dict(h=0.24, cuts=[(shirt.torso, 0.6)])),
        ('Buckle', 'Gold', t.f['BeltBuckle'], (90, 20, 8), 'pelvis', dict(h=0.14, cuts=[(belt, 0.05)])),
        ('PouchA', 'Pouch', pch.f['A'], (70, 20, 0), 'pelvis', dict(h=0.2, cuts=[(belt, 0.1)])), ('PouchB', 'Belt', pch.f['B'], (70, 20, 0), 'pelvis', dict(h=0.2, cuts=[(belt, 0.1)])),
        ('PouchC', 'Belt', pch.f['C'], (70, 0, 0), 'pelvis', dict(h=0.2, cuts=[(belt, 0.1)])), ('Radio', 'Radio', pch.f['Radio'], (110, 26, 0), 'pelvis', dict(h=0.16, cuts=[(belt, 0.1)])),
        ('Mic', 'Radio', pch.f['Mic'], (60, 14, 0), 'chest', dict(h=0.16, cuts=[(shirt.body, 0.1)])), ('MicLight', 'Lamp', pch.m['MicLight'], (12, 0, 0), 'chest', {}),
        ('Head', 'Skin', face, (900, 230, 44), R.neck, dict(h=0.18, cuts=[(band, 0.3), (t.f['Hair'], 0.35), (above(HIP + 14.6), 0)])),
        ('Hair', 'Hair', t.f['Hair'], (150, 44, 14), 'head', dict(h=0.2, cuts=[(band, 0.2)])),
        ('Eyes', 'Eye', eye, (80, 16, 0), 'head', dict(h=0.14, cuts=[(face, -0.02)])), ('Pupils', 'Pupil', pupils, (9, 9, 0), 'head', {}),
        ('Brows', 'Hair', t.f['Brows'], (60, 16, 0), 'head', dict(h=0.14, cuts=[(face, 0.1)])),
        ('Tash', 'Tash', tash, (90, 24, 8), 'head', dict(h=0.14, cuts=[(face, 0.1)])), ('Walrus', 'Walrus', w.f['Moustache'], (110, 28, 10), 'head', dict(h=0.14, cuts=[(face, 0.1)])),
        ('Crown', 'Cap', t.f['CapCrown'], (460, 150, 50), 'head', dict(h=0.24, cuts=[(t.f['CapBand'], 0.2)])), ('Band', 'Band', t.f['CapBand'], (160, 50, 16), 'head', dict(h=0.2, keep=lambda c_: h(c_)[:, 2] > 3.3 - 0.1 * h(c_)[:, 0] - 0.35)),
        ('Peak', 'Peak', t.m['CapPeak'], (120, 40, 12), 'head', {}), ('CapBadge', 'Gold', t.f['CapBadge'], (90, 16, 6), 'head', dict(h=0.12)),
        ('Stick', 'Stick', t.f['Nightstick'], (330, 90, 28), 'fistL', dict(h=0.2, apart=True)),
    ]
    for k in (-1, 1):
        s = 'RL'[k > 0]; f = R.fist(k, None if k > 0 else 0.4)
        rows += [('Hand' + s, 'Skin', f, (420, 120, 24), R.fists, dict(h=0.16, cuts=[(cuffs, 0.3), (shirt, 0.3)]))]
    return rows + boot_rows(t, legs, R)


ROWS = []
def build(level):
    if not ROWS: ROWS.extend(sculpted())
    return drawn(ROWS, {m: material(m, c, *SHINE.get(m, (0.8, 0)), glow=2.0 if m == 'Lamp' else 0) for m, c in MATS.items()}, level)


BONES = BODY.skeleton(tieA=('chest', TIE[0], TIE[1]), tieB=('tieA', TIE[1], TIE[2]))


# --- the poses ---
def pose(fly=0.0, flap=(0.0, 0.0), **k):
    """fly: his tie off his chest and streaming back over his right shoulder (0: lying on his shirt); flap: how far each half of it is thrown up."""
    P = stand(BODY, BONES, **k)
    def worn(q): return sum(w * P.spot(b, q) for b, w in BODY.torso(q).items())
    for b, lies, ends, way, face, up in (('tieA', TIE[0], TIE[1], V(-0.5, -1.0, 0.58), V(0.4, 0.1, 0.9), flap[0]), ('tieB', TIE[1], TIE[2], V(-0.95, -0.25, -0.12), V(0.1, -0.1, 1), flap[1])):
        C = P.rot['chest']; flat_ = frame(worn(ends) - worn(lies), C @ X); out = frame(C @ (way + V(0, 0, up)), C @ face); d = lerp(flat_[:, 0], out[:, 0], fly); n = lerp(flat_[:, 1], out[:, 1], fly); P.set(b, frame(d, n) @ frame(ends - lies, X).T, unit(d) * (2.4 * fly if b == 'tieB' else 0))
    return P


STAND = dict(root=(0, 0, -0.5), hands=[(12, 15, 21), (6.4, -12.6, 17.6)], bars=[(0.62, 0.1, 0.78), (0.3, 0.3, 0.9)], elbows=[(-0.7, 0.9, -0.3), (-0.5, -1, 0)], feet=[(2.2, 0.4, 0, 0), (-2, -0.4, 0, 0)], lean=0.04, yaw=0.06, head=(0.02, -0.04, 0))


def idle(u):
    """At his post: a breath, the stick tapped in his hand, a look to each side."""
    b, c = math.sin(math.tau * u), math.sin(math.tau * 2 * u); p = dict(STAND); p['lean'] += 0.015 * c; p['root'] = (0, 0.3 * b, -0.5 + 0.15 * c); p['head'] = (0.02, 0.28 * b, 0)
    p['hands'] = [(12, 15 + 0.2 * b, 21 + 0.8 * c), (6.4, -12.6, 17.6 + 0.2 * c)]; p['bars'] = [(0.62 - 0.1 * c, 0.1, 0.78 + 0.1 * c), (0.3, 0.3, 0.9)]; return p


HALF, STANCE = 11.5, 0.36  # his walk, drawing back for a blow: a cycle covers 2 * HALF / STANCE = 64 (GuardModel.cs GuardWalk)
def walk(u):
    p = dict(STAND); a = math.tau * (u + 0.07); s = math.cos(a)  # (s 1: the left foot ahead)
    p['feet'] = [step(u + STANCE / 2, HALF, 6.5, 0.75, STANCE), step(u + 0.5 + STANCE / 2, HALF, 6.5, 0.75, STANCE)]; p['root'] = (0, 0.6 * math.sin(a), -1.2 - 1.0 * math.cos(2 * a)); p['hips'] = (0.12, -0.2 * s, -0.04 * math.sin(a))
    p['lean'] = 0.24 + 0.03 * math.cos(2 * a); p['yaw'] = 0.2 * s; p['roll'] = 0.04 * math.sin(a); p['head'] = (0.05, 0, 0)
    p['hands'] = [(12.5 - 4 * s, 15.5, 22.5 - 1.4 * s + 0.6 * math.cos(2 * a)), (6 + 9 * s, -13.6 + 2 * s, 21 + 3.4 * s)]; p['bars'] = [(0.75, 0.14, 0.62), (0.75, 0.15, 0.6)]; p['elbows'] = [(-0.8, 0.8, -0.2), (-0.9, -0.7, -0.1)]; return p


STRIDE, DOWN = 102.0, 0.24  # his run: the ground a cycle covers (GuardModel.cs GuardStride), and how much of it each foot is down for
FOOT = [(0.0, (10.4, 0, -0.26)), (0.05, (10.4 - 0.05 * STRIDE, 0, 0)), (0.14, (10.4 - 0.14 * STRIDE, 0, 0.1)), (DOWN, (10.4 - DOWN * STRIDE, 0.4, 0.95)), (0.36, (-15.5, 7.8, 1.5)), (0.52, (-7.5, 12.6, 1.4)), (0.68, (5.5, 11.6, 0.6)), (0.82, (14.5, 7.4, -0.1)), (0.93, (14.2, 2.4, -0.34))]  # one foot's round: ahead, up, how far its toes point down
PUMP = [(0.0, (15.0, 9.6, 29.5)), (0.16, (18.5, 6.8, 34.0)), (0.34, (10.5, 12.6, 26.0)), (0.5, (-1.0, 16.0, 18.5)), (0.64, (-4.0, 15.6, 18.5)), (0.82, (5.0, 14.6, 19.5))]  # his free fist's: up to his chin, down and out behind his hip
def footed(u, wide): x, z, q = eased(u, FOOT); return (float(x), wide, max(0.0, float(z)), float(q))
def run(u):
    """Charging you down: bent into it, long heavy strides, his free fist pumping, the stick drawn back low at his side, jolting as he lands, his tie over his shoulder."""
    p = dict(STAND); s = wave(u, 0.43); down = wave(u, 0.12); land = wave(2 * u, 0.1)  # (s 1: his left arm ahead; down 1: his weight on the left foot, -1 on the right; land 1: a boot coming down)
    p['feet'] = [footed(u, -1.2), footed(u + 0.5, 1.2)]; p['root'] = (0.7 * wave(2 * u, 0.6), 1.0 * down, -1.3 - 1.9 * wave(2 * u, 0.22)); p['hips'] = (0.22, 0.26 * s, -0.08 * down); p['lean'] = 0.46 + 0.05 * wave(2 * u, 0.3); p['yaw'] = 0.06 - 0.32 * s; p['roll'] = 0.09 * down; p['head'] = (0.03 + 0.05 * wave(2 * u, 0.35), -0.05 * s, 0.05 * down)
    f = eased(u + 0.23, PUMP); g = smooth(-6, 15, f[0]); p['hands'] = [(1.5 + 5.0 * s, 16.6 - 0.6 * s, 22.0 + 1.6 * s - 0.9 * wave(2 * u, 0.2)), tuple(f * V(1, -1, 1))]; p['bars'] = [(-0.62 + 0.16 * s, 0.34, 0.62 - 0.12 * land), tuple(lerp(V(0.75, 0.2, 0.55), V(-0.15, 0.35, 0.92), g))]
    p['elbows'] = [(-1, 0.55, -0.15), tuple(lerp(V(-1, -0.3, -0.6), V(-0.35, -0.6, -1), g))]; p['shrug'] = ((-0.6 + 0.9 * s, 0, 0.3), tuple(lerp(V(-1.0, 0, -0.3), V(1.8, 0.4, 0.4), g)))
    p['fly'] = 1.0; p['flap'] = (0.14 * wave(2 * u, 0.3), 0.08 + 0.3 * wave(2 * u, 0.48)); return p


def swung(side, a, up, reach, high, turned, drive=0.0):
    """The stick pointing `a` round from ahead (+: to his `side`), `up` over level, in the middle of its swing or drawn back for it."""
    y = side * a; p = dict(STAND); b = V(math.cos(y) * math.cos(up), math.sin(y) * math.cos(up), math.sin(up)); r = np.array([reach, reach * (0.82 if y > 0 else 0.62)])
    g = V(2 + r[0] * math.cos(y * 0.72), 4.5 + r[1] * math.sin(y * 0.72), high); p['hands'] = [tuple(g), (7 - 5 * drive * side, -14 - 2 * drive, 20 + 2 * drive)]; p['bars'] = [tuple(b), (0.5, 0.3, 0.8)]
    s = smooth(-1.4, 1.2, y); p['elbows'] = [(-0.95 + 0.6 * s, 0.1 + 0.8 * s, -0.75 + 0.35 * s), (-0.8, -0.8, 0)]; p['yaw'] = turned; p['hips'] = (0.06 + 0.06 * drive, turned * 0.4, 0); p['lean'] = 0.12 + 0.14 * drive; p['head'] = (0.03, turned * 0.12, 0); p['root'] = (-1 + 3.2 * drive, 0, -1.4 - 0.9 * drive)
    p['feet'] = [(4.5 if side < 0 else -3.2, 0.8, 0, 0.0 if side < 0 else 0.12 + 0.3 * drive), (-3.2 if side < 0 else 4.5, -0.8, 0, 0.12 + 0.3 * drive if side < 0 else 0)]; return p


FAR, BACK = math.pi / 3 + 0.35, math.pi / 3 + 0.35 + 0.55  # (Game/WardenLook.cs GuardBatonAngle: its swing's ends)
def wind(side):
    def f(u): k = 1 - (1 - u) ** 2; p = swung(side, 1.15 + k * (BACK - 1.15), 0.35 + 0.5 * k, 17 - 4 * k, 27 + 7 * k, side * (0.2 + 0.45 * k)); return p
    return f
def swing(side):
    def f(u): k = 1 - (1 - u) ** 2; a = BACK - k * (BACK + FAR); mid = math.sin(math.pi * min(1, k * 1.05)); return swung(side, a, 0.85 * (1 - k) ** 3 - 0.06 * mid, 13 + 6.5 * mid + 2 * k, 34 - 9.5 * smooth(0, 0.6, k), side * 0.65 * (1 - 2 * min(1, k * 1.1)), drive=smooth(0, 0.5, k))
    return f
def ready(side): return lambda u: swung(side, 1.15, 0.45, 17, 27, side * 0.2)


# --- One, two, down, and Move along (Core/GuardSwing.cs, Core/GuardBat.cs) ---
UP2 = [(-0.6, 0.9, -0.4), (-0.6, -0.9, -0.4)]
def P_(g, b, r=(6.4, -12.6, 18), rb=(0.4, 0.3, 0.85), e=UP2, lean=0.1, yaw=0.0, root=(0, 0, -1), feet=((3, 0.8, 0, 0), (-3, -0.8, 0, 0.1)), head=(0.02, 0, 0), hips=(0.04, 0, 0), roll=0.0):
    return dict(root=root, hands=[g, r], bars=[b, rb], elbows=list(e), feet=[tuple(f) for f in feet], lean=lean, yaw=yaw, head=head, hips=hips, roll=roll)
def two(g, b, gap=7.0, **k):
    """Both hands on the stick, the right one `gap` nearer its butt."""
    d = unit(V(*b)); r = V(*g) - d * gap; return P_(g, b, tuple(r), b, **k)
def flat(p):
    p = {**dict(hips=(0, 0, 0), yaw=0.0, roll=0.0, lean=0.0, head=(0, 0, 0)), **p}; return {k: ([list(map(float, x)) for x in v] if isinstance(v, (list, tuple)) and isinstance(v[0], (list, tuple)) else (list(map(float, v)) if isinstance(v, (list, tuple)) else float(v))) for k, v in p.items()}
def keys(*ks):
    """(when, pose[, how: 's' smooth, 'o' fast then slow, 'i' slow then fast]) in 0-1."""
    ks = [(k[0], flat(k[1]), k[2] if len(k) > 2 else 's') for k in ks]
    def f(u):
        for a, b in zip(ks, ks[1:]):
            if u <= b[0]:
                x = max(0.0, (u - a[0]) / (b[0] - a[0])); x = x * x * (3 - 2 * x) if b[2] == 's' else 1 - (1 - x) ** 3 if b[2] == 'o' else x * x * x; return blend(a[1], b[1], x)
        return ks[-1][1]
    return f

WIDE = ((7, 1.6, 0, 0), (-7, -1.2, 0, 0.35))
rest = ready(-1)(0)
# one, two, down
RAISED = two((-3, 3, 47), (-0.75, 0.1, 0.65), lean=-0.16, root=(-2.5, 0, 0.2), feet=((5, 1, 0, -0.1), (-5, -1, 0, 0.1)), head=(-0.06, 0, 0), e=[(0.2, 1, 0.2), (0.2, -1, 0.2)])
COCKED = two((-5, 3, 49), (-0.95, 0.1, 0.3), lean=-0.24, root=(-3.5, 0, 0.8), feet=((5, 1, 3, -0.2), (-5, -1, 0, 0.3)), head=(-0.08, 0, 0), e=[(0.2, 1, 0.2), (0.2, -1, 0.2)])
DOWN = two((23, 1, 12), (0.95, 0, -0.3), lean=0.72, root=(4, 0, -5), feet=WIDE, head=(0.25, 0, 0), hips=(0.3, 0, 0))
TUG = two((21, 1, 14), (0.95, 0, -0.26), lean=0.5, root=(0, 0, -5), feet=WIDE, head=(0.1, 0, 0), hips=(0.2, 0, 0))
OUT = two((10, 4, 30), (0.7, 0.1, 0.7), lean=-0.12, root=(-4, 0, -1), feet=((3, 1, 0, 0), (-5, -1, 0, 0)), head=(0, 0, 0))
# the batter
BAT0 = two((3, -9, 35), (-0.35, -0.25, 0.9), gap=6, lean=0.08, yaw=-0.75, root=(-3, 0, -2.4), feet=((3, 1, 0, 0), (-5, -1, 0, 0)), hips=(0.02, -0.35, 0), e=[(0.4, 0.8, 0.1), (-0.5, -1, 0.2)], head=(0.03, 0.05, 0))
BAT1 = two((0, -11, 37), (-0.7, -0.3, 0.65), gap=6, lean=0.02, yaw=-0.95, root=(-5, 0, -2), feet=((6, 1, 4, -0.1), (-5, -1, 0, 0)), hips=(0, -0.5, 0), e=[(0.4, 0.8, 0.1), (-0.5, -1, 0.2)], head=(0.03, 0.05, 0))
BATM = two((21, 0, 25), (0.95, 0.15, 0.02), gap=6, lean=0.3, yaw=0.1, root=(4, 0, -4), feet=((9, 1, 0, 0), (-7, -1, 0, 0.5)), hips=(0.1, 0.1, 0))
BATE = two((3, 13, 36), (-0.75, 0.45, 0.45), gap=6, lean=0.06, yaw=0.85, root=(3, 0, -2.6), feet=((9, 1, 0, 0), (-7, -1, 0, 0.7)), hips=(0.02, 0.4, 0))


CLIPS = [('Idle', idle, 16, True), ('Walk', walk, 16, True), ('Run', run, 24, True), ('ReadyA', ready(-1), 2, False), ('ReadyB', ready(1), 2, False), ('WindA', wind(-1), 8, False), ('SwingA', swing(-1), 9, False), ('WindB', wind(1), 8, False), ('SwingB', swing(1), 9, False),
    ('Raise', keys((0, rest), (0.6, RAISED), (1, COCKED)), 14, False), ('Smash', keys((0, COCKED), (1, DOWN, 'i')), 6, False),
    ('Stuck', keys((0, DOWN), (0.12, with_(DOWN, root=(3, 0, -4.4))), (0.3, TUG), (0.4, DOWN), (0.58, TUG), (0.68, DOWN), (0.88, TUG, 'o'), (1, OUT, 'o')), 30, False),
    ('BatWind', keys((0, rest), (0.45, BAT0), (0.8, BAT0), (1, BAT1)), 18, False), ('Bat', keys((0, BAT1), (0.4, BATM, 'i'), (1, BATE, 'o')), 10, False)]  # name, pose(0-1), frames, loops

if __name__ == '__main__': make('Guard', BONES, build, CLIPS, pose)

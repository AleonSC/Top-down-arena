"""Models, rigs and animates the Taser Guard in Blender: writes TaserGuard.blend, which export.py turns into the game's mesh.
  python Tools/Blender/taser_guard.py       then  python Tools/Blender/export.py Tools/Blender/TaserGuard.blend     (as guard.py)
The lineup's Taser Guard (WardenLineup): a slate shirt under a hi-vis vest with silver tape and OFFICER across its back, an electric-blue badge, both
hands on a pale taser with a yellow band and two long prongs. The game draws the sparks between them."""
from officers import *

# --- the materials; the game gives them their colours of the moment (Game/Views/Models/TaserGuardModel.cs) ---
MATS = dict(Shirt=(0.09, 0.12, 0.2), Trim=(0.15, 0.18, 0.28), Strap=(0.02, 0.02, 0.03), Badge=(0.5, 0.8, 1.0), Vest=(1.0, 0.7, 0.05), Tape=(0.65, 0.7, 0.75), Print=(0.02, 0.025, 0.05), Shell=(0.7, 0.75, 0.88), Mark=(1.0, 0.7, 0.05),
            Gun=(0.02, 0.022, 0.035), Steel=(0.35, 0.4, 0.5), Volt=(0.5, 0.85, 1.0), **CLOTHES, **FACE)

BODY = Folk(17.4, reach=23.4, hand=1.06, grip=(1.4, 2.5)); HIP = BODY.hip
GUN = Held(BODY, clay.aim((-0.2, 0, -3.0), (0.16, 0, 1), (1, 0, 0)), clay.aim((0.6, -0.8, -4.0), (0.2, 0.1, 1), (1, 0.2, 0))); G = GUN.rest()


def taser():
    """In the hand at rest: a pale shell with a yellow band round it, a dark grip and nose, a lit cell, its two prongs (the lineup's)."""
    line = lambda x0, x1, g=0.0: [(x0, -0.8 - g), (x1, -0.8 - g), (x1, 4.6 + g), (x0, 4.6 + g)]; at = lambda y, x: (x, y, 1.9); prong = lambda k: Made(lambda l: clay.tube([G.w(15.2, k * 1.3, 1.9), G.w(18.5, k * 1.5, 1.9), G.w(22.6, k * 2.6, 1.9)], lambda t: (0.72 - 0.34 * t) * G.s, (6, 3, 3)[l], (6, 4, 3)[l]))
    vents = Made(lambda l: clay.join([clay.Mesh(G.w(np.array([(x + dx + 0.5 * z, k * 2.36, 1.9 + z) for dx in (-0.35, 0.35) for z in (-1.3, 1.3)], float)), [(0, 1, 3), (0, 3, 2)] if k < 0 else [(0, 3, 1), (0, 2, 3)]) for k in (-1, 1) for x in (3.0, 4.6, 6.2)]))
    return [('Shell', 'Shell', block(G, ([(-2.7, -0.8), (13.0, -0.8), (14.3, 0.2), (14.3, 3.6), (12.6, 4.6), (1.4, 4.6), (-3.0, 3.4)], 2.3), soft=0.7), (9, 9, 9), 'fistL', dict(apart=True)), ('ShellBand', 'Mark', block(G, (line(9.0, 11.9, 0.3), 2.6), soft=0.6), (9, 9, 9), 'fistL', dict(apart=True)), ('Vents', 'Gun', vents, (9, 9, 0), 'fistL', dict(apart=True)),
            ('TaserGrip', 'Gun', block(G, ([(-2.0, 0.2), (2.8, 0.2), (1.2, -8.0), (-3.2, -8.0)], 1.6), ([(13.8, 0.0), (16.4, 0.3), (16.4, 3.5), (13.8, 3.9)], 2.05)), (9, 9, 9), 'fistL', dict(apart=True)), ('TriggerGuard', 'Gun', Made(lambda l: clay.tube([G.w(*q) for q in ((2.4, 0, -3.0), (6.4, 0, -3.0), (7.8, 0, -1.6), (7.9, 0, -0.6))], 0.45 * G.s, (7, 4, 4)[l], (5, 3, 3)[l])), (9, 9, 0), 'fistL', dict(apart=True)),
            ('Cell', 'Volt', block(G, ([(-3.7, 1.5), (-2.4, 1.0), (-2.4, 3.2), (-3.7, 3.2)], 1.15), soft=0.2), (9, 9, 0), 'fistL', dict(apart=True)), ('ProngL', 'Steel', prong(1), (9, 9, 9), 'fistL', dict(apart=True)), ('ProngR', 'Steel', prong(-1), (9, 9, 9), 'fistL', dict(apart=True)), ('Tips', 'Volt', both(bead(G.w(22.8, 2.6, 1.9), 1.15), bead(G.w(22.8, -2.6, 1.9), 1.15)), (9, 9, 9), 'fistL', dict(apart=True))]


def sculpted():
    u = Uniform(BODY, 9); t, C = u.t, u.C; h = u.p.head(22.2, 1.05); parts.head(t, h, O, brow=0.35, hair=O, jaw=0.98, nose=0.88, lids=0.2); lineup.vest(t, C, u.shirt, O); vest = t.f['Vest']
    over = lambda a, b, n: [(a + (b - a) * i / (n - 1)) for i in range(n)]; tape = both(Hoop(vest, lambda l: [(HIP + 4.0, 0.95, (18, 12, 8)[l])], 0.3), *[Laid(vest, way, lambda l, x=x: [bar([(x, k * 6.0, HIP + z) for z in over(5.0, 14.4, 5 if l == 0 else 3)], 0.95, (0, 1, 0)) for k in (-1, 1)], (0.3, 0.4)) for way, x in ((FRONT, 30), (BACK, -30))], Laid(vest, V(0, 0, -1), lambda l: [bar([(x, k * 6.2, HIP + 40) for x in over(-3.6, 3.6, 4 if l == 0 else 3)], 0.95, (0, 1, 0)) for k in (-1, 1)], (0.3, 0.4)))
    zip_ = Laid(vest, FRONT, lambda l: [bar([(30, 0, HIP + z) for z in over(1.6, 11.6, 5 if l == 0 else 3)], 0.26, (0, 1, 0))], (0.25, 0.4)); word = letters(vest, 'OFFICER', BACK, (-30, 0, HIP + 9.2), (0, -1, 0), 2.4, 0.95, 0.62, (0.3, 0.5), 0.25)
    parts.badge(t, 'Crest', parts.seat(lambda P: vest(P) - 0.1, C, 0.36, 8.8, 0.1, True), 1.5, O, 'metal', 'crest')
    return [*u.rows(over=(vest,)), *u.tied(), *u.carried(('Belt', 1.2, 1.7, 2.1, (70, 20, 0)), ('Mark', 1.92, 1.5, 1.8, (70, 20, 0)), ('Belt', 2.75, 2.0, 1.8, (70, 0, 0)), radio=(-2.1, -0.9), mic=vest), *u.capped(h, 'diamond'), ('Vest', 'Vest', vest, (560, 190, 64), BODY.torso, dict(h=0.24, cuts=[(lambda P: u.shirt.body(P) + 0.7, 0.0)])),
            ('Tape', 'Tape', tape, (9, 9, 9), BODY.torso, {}), ('Zip', 'Print', zip_, (9, 9, 0), BODY.torso, {}), ('Word', 'Print', word, (9, 9, 0), 'chest', {}), ('Crest', 'Badge', t.f['Crest'], (100, 22, 8), 'chest', dict(h=0.12, cuts=[(vest, 0.0)])), *taser()]


ROWS = []
def build(level):
    if not ROWS: ROWS.extend(sculpted())
    return drawn(ROWS, painted(MATS, ('Lamp', 'Volt')), level)


BONES = BODY.skeleton()


# --- the poses ---
def pose(**k): return stand(BODY, BONES, **k)


SET = dict(root=(-0.4, 0, -1.2), hips=(0.03, 0, 0), feet=[(3.4, 0.6, 0, 0), (-4.4, -0.8, 0, 0)], toes=(0.06, -0.36), lean=0.1, yaw=-0.04, elbows=[(-0.3, 1, -0.7), (-0.3, -1, -0.7)])
LOW, LEVEL = dict(o=(14.6, 1.6, 17.4), pitch=0.5), dict(o=(22.4, 0.4, 28.6), pitch=-0.03)  # his taser held at the belt, and levelled
def held(a, b, k, lift=(0, 0, 0), kick=0.0, roll=0.0, yaw=0.0): return GUN.at(lerp(a['o'], b['o'], k) + np.asarray(lift, float), lerp(a['pitch'], b['pitch'], k) - kick, yaw, roll)


def idle(u):
    """Restless: rocking from foot to foot; he tips it up to look at the prongs, gives it a shake and looks up again."""
    b, c = math.sin(math.tau * u), math.sin(math.tau * 2 * u); up = smooth(0.36, 0.46, u) * smooth(0.82, 0.7, u); jig = math.sin(math.tau * 14 * u) * smooth(0.5, 0.54, u) * smooth(0.68, 0.62, u); look = float(eased(u, [(0.0, 0.0), (0.1, 0.34), (0.24, 0.3), (0.38, -0.02), (0.76, 0.0), (0.86, -0.32), (0.94, -0.3)]))
    return {**SET, **held(LOW, LEVEL, 0.04 * c, (0.2 * c - 1.6 * up, 0.7 * b, 0.5 * c + 4.6 * up + 0.8 * jig), 0.62 * up, 0.35 * up + 0.16 * jig, -0.12 * up), 'root': (-0.4, 1.0 * b, -1.2 - 0.25 * math.cos(math.tau * 2 * u)), 'hips': (0.03, 0.04 * b, 0.04 * b), 'lean': 0.1 + 0.018 * c - 0.03 * up, 'yaw': -0.04 + 0.12 * look, 'roll': 0.03 * b, 'head': (0.04 + 0.2 * up, look, 0.05 * up), 'shrug': ((0, 0, 0.35 * c), (0, 0, 0.35 * c))}


def walk(u): c, s = wave(2 * u, 0.12), wave(u, 0.02); return walked({**SET, **held(LOW, LEVEL, 0.1, (0.3 * c, 0.6 * s, -0.6 * c)), 'head': (0.04, 0.0, 0)}, u, half=12.0, stance=0.44, lift=5.0, push=0.7)


def charge(u):
    """Up to level in the first third, then he plants himself behind it while it charges, and it shakes harder and harder in his hands."""
    a = float(eased(u, [(0, 0), (0.26, 1.04), (0.38, 1.0), (1, 1)], False)); k = smooth(0.28, 1, u); r = k * k; j = lambda f, p: math.sin(math.tau * (f * u + p)) * r
    return {**SET, **held(LOW, LEVEL, a, (-1.0 * k + 0.3 * j(9, 0.1), 0.5 * j(11, 0.4), 0.4 * j(13, 0)), 0.05 * j(10, 0.3), 0.08 * j(12, 0.2), 0.02 * j(9, 0.6)), 'lean': 0.1 + 0.05 * a + 0.09 * k, 'yaw': -0.04, 'head': (0.04 + 0.06 * a - 0.05 * k, 0.02, 0.05 * a), 'root': (-0.4 + 0.6 * a - 0.8 * k, 0.12 * j(9, 0), -1.2 - 0.4 * a - 1.2 * k), 'shrug': tuple((1.2 * a - 0.8 * k, -q * 0.3 * a, 0.8 * a + 0.9 * k) for q in (1, -1)), 'feet': [(3.4 + 1.2 * a, 0.8, 0, 0), (-4.4 - 1.0 * a, -1.0, 0, 0.1 * a)]}


def fire(u):
    """It goes off: thrown back and up with it, a step's give in his knees; then down to his belt again."""
    k = float(eased(u, [(0, 0.5), (0.08, 1.0), (0.24, 0.5), (0.42, 0.1), (0.55, 0.0), (1, 0.0)], False)); a = 1 - smooth(0.5, 1, u); b = (1 - smooth(0, 0.3, u))
    return {**SET, **held(LOW, LEVEL, a, (-4.0 * k - 1.0 * b, 0, 2.4 * k), 0.42 * k), 'lean': 0.1 + 0.05 * a + 0.09 * b - 0.2 * k, 'head': (0.05 - 0.08 * k, 0.02, 0.05 * a), 'root': (-0.4 + 0.6 * a - 0.8 * b - 1.6 * k, 0, -1.2 - 0.4 * a - 1.2 * b + 0.5 * k), 'shrug': tuple((1.2 * a - 0.8 * b - 1.8 * k, -q * 0.3 * a, 0.8 * a + 0.9 * b + 0.4 * k) for q in (1, -1)), 'feet': [(3.4 + 1.2 * a, 0.8, 0, -0.18 * k), (-4.4 - 1.0 * a, -1.0, 0, 0.1 * a)]}


CLIPS = [('Idle', idle, 40, True), ('Walk', walk, 16, True), ('Charge', charge, 22, False), ('Fire', fire, 14, False)]  # name, pose(0-1), frames, loops

if __name__ == '__main__': make('TaserGuard', BONES, build, CLIPS, pose); print('at rest (TaserGuardModel.cs): the ends of its prongs', G.w(23.4, 2.6, 1.9).round(2), G.w(23.4, -2.6, 1.9).round(2))

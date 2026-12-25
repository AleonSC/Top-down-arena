"""Models, rigs and animates the Security Guard in Blender: writes SecurityGuard.blend, which export.py turns into the game's mesh.
  python Tools/Blender/security_guard.py       then  python Tools/Blender/export.py Tools/Blender/SecurityGuard.blend     (as guard.py)
The lineup's Security Guard (WardenLineup): navy, a silver badge, dark glasses with an earpiece, SECURITY across his back; a silver pistol in both
hands, its slide and its magazine on bones of their own."""
from officers import *

# --- the materials; the game gives them their colours of the moment (Game/Views/Models/SecurityGuardModel.cs) ---
MATS = dict(Shirt=(0.05, 0.08, 0.2), Trim=(0.09, 0.13, 0.28), Strap=(0.02, 0.03, 0.08), Badge=(0.7, 0.75, 0.82), Sash=(0.88, 0.9, 0.92), Print=(0.01, 0.02, 0.06), Glass=(0.01, 0.012, 0.02), Wire=(0.7, 0.72, 0.76), Holster=(0.02, 0.02, 0.025),
            Gun=(0.02, 0.022, 0.035), Slide=(0.7, 0.75, 0.82), Mag=(0.35, 0.38, 0.42), Brass=(0.9, 0.6, 0.15), Sight=(1.0, 0.5, 0.05), **CLOTHES, **{k: v for k, v in FACE.items() if k not in ('Eye', 'Pupil')})

BODY = Folk(17.6, broad=1.04, reach=23.2, hand=1.06, grip=(1.35, 2.5)); HIP = BODY.hip
GUN = Held(BODY, clay.aim((-0.9, 0, -2.9), (0.26, 0, 1), (1, 0, 0)), clay.aim((-0.2, -0.9, -3.9), (0.3, 0.1, 1), (1, 0.2, 0))); G = GUN.rest(); WELL = V(-1.3, 0, -8.6)  # (his other hand is here when a magazine goes home)


def pistol():
    """Its frame, slide and magazine, in the hand at rest (the lineup's: parts.pistol)."""
    side = lambda x, z, w, h, y: bar([G.w(x, y, z - h), G.w(x, y, z + h)], w * G.s, G.d(1, 0, 0))
    cuts = Made(lambda l: clay.join([clay.Mesh(np.asarray(side(-1.8 + i * 1.5, 3.7, 0.36, 1.4, k * 2.08)).reshape(-1, 3), [(0, 1, 3), (0, 3, 2)] if k < 0 else [(0, 3, 1), (0, 2, 3)]) for k in (-1, 1) for i in range(3)] + [clay.Mesh(np.asarray(side(8.0, 4.4, 2.3, 0.75, 2.08)).reshape(-1, 3), [(0, 3, 1), (0, 2, 3)])]))
    guard = Made(lambda l: clay.tube([G.w(*q) for q in ((2.2, 0, -3.2), (6.6, 0, -3.3), (8.3, 0, -1.8), (8.4, 0, 0))], 0.42 * G.s, (7, 4, 4)[l], (5, 3, 3)[l]))
    muzzle = turned([[(1.3, 18.4), (1.3, 21.6), (0.75, 21.6), (0.7, 20.8), (0, 20.8)]] * 3, clay.Fr(G.w(0, 0, 3.7), R=np.stack([G.R[:, 1], G.R[:, 2], G.R[:, 0]], 1), s=G.s), (9, 5, 4))
    return [('Frame', 'Gun', block(G, ([(-2.8, -0.4), (17.6, -0.4), (17.6, 1.9), (-2.9, 1.9)], 1.75), ([(-2.1, 0.4), (2.6, 0.4), (0.8, -8.3), (-3.6, -8.3)], 1.55)), (9, 9, 9), 'fistL', dict(apart=True)), ('TriggerGuard', 'Gun', guard, (9, 9, 0), 'fistL', dict(apart=True)),
            ('Slide', 'Slide', block(G, ([(-3.5, 1.9), (19.4, 1.9), (19.4, 4.6), (18.5, 5.7), (-2.7, 5.7), (-3.6, 4.8)], 2.0), soft=0.5), (9, 9, 9), 'slide', dict(apart=True)), ('SlideCuts', 'Gun', cuts, (9, 9, 0), 'slide', dict(apart=True)), ('Muzzle', 'Gun', muzzle, (9, 9, 0), 'fistL', dict(apart=True)),
            ('Sights', 'Gun', block(G, ([(16.9, 5.6), (18.2, 5.6), (18.0, 6.8), (17.2, 6.8)], 0.4), ([(-2.2, 5.6), (-1.0, 5.6), (-1.1, 6.8), (-2.1, 6.8)], (-1.3, -0.5)), ([(-2.2, 5.6), (-1.0, 5.6), (-1.1, 6.8), (-2.1, 6.8)], (0.5, 1.3)), soft=0.0), (9, 9, 0), 'slide', dict(apart=True)), ('SightLight', 'Sight', bead(G.w(17.0, 0, 6.5), 0.55), (9, 9, 0), 'slide', dict(apart=True)),
            ('Mag', 'Mag', block(G, ([(-1.4, -0.6), (1.4, -0.6), (0.4, -8.4), (-3.1, -8.4)], 1.0), ([(-4.0, -9.4), (1.2, -9.4), (1.3, -8.3), (-3.8, -8.3)], 1.75), soft=0.25), (9, 9, 9), 'mag', dict(apart=True)), ('MagRound', 'Brass', rod(G, (-1.2, 0, -0.2), (2.0, 0, 0.1), 0.75, (6, 4, 3), 0.35), (9, 9, 0), 'mag', dict(apart=True))]


def sculpted():
    u = Uniform(BODY, 5, broad=1.04); t, R, C = u.t, BODY, u.C; h = u.p.head(22.2, 1.05); parts.head(t, h, O, brow=0.4, hair=O, jaw=1.18, nose=0.92); lineup.shades(t, h); glass = t.f['Shades']; rim = t.f['ShadesRim']
    parts.badge(t, 'Crest', parts.seat(lambda P: u.body(P) - 0.3, C, 0.54, 12.8, 0.1, True), 1.75, O, 'metal', 'crest'); hol = parts.seat(u.legs, u.H, 1.45, -3.4, 1.2)
    def holster(P): q = hol(P); return clay.cut(clay.slab(q, [(-2.1, 3.4), (2.3, 3.4), (2.0, -1.0), (1.3, -4.8), (-1.2, -4.8), (-1.7, -0.5)], 1.25, 0.55, (1, 2, 0)), clay.slab(q, [(-1.5, 4.4), (1.8, 4.4), (1.5, -1.0), (0.8, -4.2), (-0.7, -4.2)], 0.7, 0.3, (1, 2, 0)), 0.1)
    sash = Laid(u.body, BACK, lambda l: [[[(-30, y, HIP + z) for z in lin(9.2, 13.4, 3 if l == 0 else 2)] for y in lin(-8.4, 8.4, 9 if l == 0 else 5)]], (0.3, 0.45)); word = letters(u.body, 'SECURITY', BACK, (-30, 0, HIP + 11.3), (0, -1, 0), 2.3, 1.25, 0.72, (0.5, 0.75), 0.24)
    wire = Made(lambda l: clay.tube([h.w(-0.4, -6.1, -0.6), h.w(-1.6, -5.9, -3), h.w(-2.4, -5.2, -6), C.w(-3.4, -4.4, 16.6)], 0.34, (9, 5, 4)[l], (5, 3, 3)[l]))
    return [*u.rows(), *u.pockets(), *u.tied(), *u.carried(('Pouch', -0.72, 1.35, 2.3, (70, 22, 0)), ('Pouch', -1.14, 1.35, 2.3, (70, 22, 0)), ('Belt', 2.6, 2.0, 1.9, (70, 0, 0))), *u.capped(h, eyes=False, cover=(glass,)),
            ('Crest', 'Badge', t.f['Crest'], (110, 24, 9), 'chest', dict(h=0.12, cuts=[(u.body, 0.0)])), ('Sash', 'Sash', sash, (9, 9, 9), 'chest', {}), ('Word', 'Print', word, (9, 9, 0), 'chest', {}), ('Holster', 'Holster', holster, (120, 40, 0), 'pelvis', dict(h=0.2, cuts=[(u.legs, 0.1)])),
            ('Glasses', 'Glass', glass, (130, 40, 12), 'head', dict(h=0.13, cuts=[(t.f['Head'], 0.1)])), ('GlassRim', 'Wire', rim, (90, 24, 0), 'head', dict(h=0.13, cuts=[(t.f['Head'], 0.1)])), ('Earpiece', 'Wire', wire, (9, 9, 0), 'head', {}), *pistol()]


ROWS = []
def build(level):
    if not ROWS: ROWS.extend(sculpted())
    return drawn(ROWS, painted(MATS, ('Lamp', 'Sight')), level)


SEAT = G.w(0, 0, -4)
BONES = BODY.skeleton(slide=('fistL', G.w(8, 0, 3.8), G.w(14, 0, 3.8)), mag=('fistL', SEAT, G.w(0, 0, 1)))


# --- the poses ---
def pose(slide=0.0, mag=None, **k):
    """slide: how far back it is; mag: where the magazine is and how it's turned, as the gun's own frame would have it (None: in the gun)."""
    P = stand(BODY, BONES, **k); r = P.rot['fistL']; P.set('slide', r, r @ G.d(-slide, 0, 0)); P.set('mag', r)
    if mag is not None: at, turned_ = mag; q = turned_ @ G.R.T; P.set('mag', q, np.asarray(at, float) + q @ (SEAT - G.o) - P.at['mag'])
    return P


SET = dict(root=(-0.4, 0, -1.0), hips=(0.03, 0, 0), feet=[(3.8, 0.8, 0, 0), (-4.8, -1.0, 0, 0)], toes=(0.06, -0.42), lean=0.08, yaw=-0.05, elbows=[(-0.2, 1, -0.75), (-0.2, -1, -0.75)])
LOW, LEVEL = dict(o=(17.0, 1.0, 23.0), pitch=0.5), dict(o=(20.8, 1.2, 30.4), pitch=0.0)  # his pistol held low, and levelled
def held(a, b, k, lift=(0, 0, 0), kick=0.0): return GUN.at(lerp(a['o'], b['o'], k) + np.asarray(lift, float), lerp(a['pitch'], b['pitch'], k) - kick)


def idle(u):
    """At the low ready: breathing, shifting his weight, his glasses going slowly from side to side."""
    b, c = math.sin(math.tau * u), math.sin(math.tau * 2 * u); look = float(eased(u, [(0.0, 0.0), (0.12, 0.42), (0.36, 0.46), (0.5, 0.0), (0.62, -0.42), (0.86, -0.46)]))
    return {**SET, **held(LOW, LEVEL, 0.03 * c, (0.2 * c, 0.5 * b, 0.45 * c)), 'root': (-0.4, 0.7 * b, -1.0 - 0.15 * c), 'hips': (0.03, 0.03 * b, 0.02 * b), 'lean': 0.08 + 0.018 * c, 'yaw': -0.05 + 0.14 * look, 'roll': 0.02 * b, 'head': (0.05 - 0.02 * c, look, 0), 'shrug': ((0, 0, 0.35 * c), (0, 0, 0.35 * c))}


def walk(u): c, s = wave(2 * u, 0.12), wave(u, 0.02); return walked({**SET, **held(LOW, LEVEL, 0.12, (0.3 * c, 0.5 * s, -0.5 * c)), 'head': (0.04, 0.0, 0)}, u)


def aim(u, **k):
    """Up from low to level, a shade past it and back, his head down behind the sights."""
    a = float(eased(u, [(0, 0), (0.55, 1.05), (0.8, 0.99), (1, 1)], False)); return {**SET, **held(LOW, LEVEL, a), 'lean': 0.08 + 0.07 * a, 'yaw': -0.05 - 0.05 * a, 'head': (0.05 + 0.05 * a, 0.02 * a, 0.12 * a), 'root': (-0.4 + 0.9 * a, 0, -1.0 - 0.6 * a), 'shrug': ((1.0 * a, -0.4 * a, 1.0 * a), (1.0 * a, 0.4 * a, 1.0 * a)), **k}


KICK, RACK = [(0, 0.35), (0.07, 1.0), (0.2, 0.42), (0.36, 0.08), (0.5, 0.0), (1, 0.0)], [(0, 3.0), (0.05, 4.6), (0.14, 3.4), (0.2, 0.0), (1, 0.0)]
def fire(u):
    """The kick: the muzzle thrown up and back into his shoulders, the slide snapped open and shut; then he lowers it."""
    k = float(eased(u, KICK, False)); a = 1 - smooth(0.62, 1, u); p = aim(1, slide=max(0.0, float(eased(u, RACK, False)))); p.update(held(LOW, LEVEL, a, (-3.2 * k, 0, 2.1 * k), 0.34 * k)); p['lean'] = 0.08 + 0.07 * a - 0.11 * k; p['root'] = (-0.5 + a - 1.4 * k, 0, -1.6 + 0.6 * (1 - a) + 0.2 * k); p['head'] = (0.1 - 0.1 * k - 0.04 * (1 - a), 0.02, 0.12 * a)
    p['shrug'] = tuple((1.0 * a - 1.6 * k, s * 0.4 * a, 1.0 * a + 0.5 * k) for s in (-1, 1)); return p


# the reload, over its 2.2 s (Game.SecurityReload; when the magazine drops, is drawn and goes home: SecurityGuardModel.cs)
WORK = [(0.0, (17.0, 1.0, 23.0, 0.5, 0.0, 0.0)), (0.13, (13.6, 4.6, 27.6, -0.42, -0.25, 0.5)), (0.44, (13.4, 4.6, 27.2, -0.4, -0.25, 0.55)), (0.7, (13.8, 4.4, 27.4, -0.42, -0.22, 0.5)), (0.765, (13.8, 4.4, 28.9, -0.5, -0.2, 0.42)), (0.84, (14.0, 4.0, 27.2, -0.12, -0.3, 0.1)), (0.9, (15.2, 4.0, 27.0, -0.06, -0.3, 0.05)), (1.0, (17.0, 1.0, 23.0, 0.5, 0.0, 0.0))]  # the pistol: its place, pitch, yaw, roll
def worked(u): q = eased(u, WORK, False); return q[:3], turn(*(float(x) for x in q[3:]))
BELT = V(8.6, -8.6, 18.0)  # his magazine pouch
DROP = 0.15
def reload(u):
    """The empty one drops out, his hand goes to his belt for a full one and drives it home; he racks the slide."""
    o, R = worked(u); s = BODY.hand; spot = lambda q, o=o, R=R: o + R @ (np.asarray(q, float) * s); own = (spot(GUN.other.o), R @ GUN.other.R[:, 2], R @ GUN.other.R[:, 0]); z, x = R[:, 2], R[:, 0]; down = unit(V(0.35, 0.25, 0.9))
    keys = [(0.0, own), (0.1, own), (0.24, (V(13, -7.5, 19.5), V(0.1, 0.2, 1), V(1, 0.2, -0.3))), (0.36, (BELT + V(0.6, -0.6, 2.4), V(-0.3, -0.1, 1), V(0.5, 0.45, -0.8))), (0.46, (BELT, V(-0.3, -0.1, 1), V(0.5, 0.45, -0.8))), (0.56, (V(13.4, -7.0, 19.5), down, V(0.9, 0.3, -0.35))), (0.68, (spot(WELL + V(-0.4, -0.2, -6.5)), z, x)), (0.75, (spot(WELL), z, x)), (0.79, (spot(WELL + V(0, 0, -0.4)), z, x)), (0.845, (spot((-1.6, -1.2, 8.8)), R @ V(-0.25, -1, 0.1), R @ V(0.7, -0.1, -0.7))), (0.88, (spot((-1.2, -0.6, 7.6)), R @ V(-0.2, -1, 0.05), R @ V(0.7, -0.1, -0.7))), (0.93, (spot((-6.4, -0.8, 7.4)), R @ V(-0.2, -1, 0.05), R @ V(0.7, -0.1, -0.7))), (1.0, own)]
    q = eased(u, [(t, np.concatenate([a, unit(b), unit(c)])) for t, (a, b, c) in keys], False); at, bar_, point = q[:3], unit(q[3:6]), unit(q[6:]); mag = None
    if DROP < u < 0.45: v = (u - DROP) * 2.2; o0, R0 = worked(DROP); at0 = o0 + R0 @ V(0, 0, -4 * s) ; r = turn(-1.4 * v * 2, 0.3, 0.9 * v) @ R0; h = max(2.6, at0[2] - 10 * v - 190 * v * v); mag = (V(at0[0] + 9 * v, at0[1] + 4 * v, h) - r @ V(0, 0, -4 * s), r)
    elif 0.45 <= u < 0.75: y = unit(np.cross(bar_, point)); r = np.stack([np.cross(y, bar_), y, bar_], 1); mag = (at - r @ (WELL * s), r)
    slip = 4.4 * smooth(0.88, 0.93, u) * (1 - smooth(0.935, 0.95, u)); busy = smooth(0, 0.14, u) * (1 - smooth(0.86, 1, u)); look = float(eased(u, [(0, 0), (0.16, 0.5), (0.3, -0.1), (0.46, -0.35), (0.62, 0.35), (0.85, 0.3), (1, 0)], False)); home = math.exp(-((u - 0.765) / 0.03) ** 2)
    return {**SET, **GUN.at(o, hand=(at, bar_, point)), 'hands': [tuple(spot(GUN.main.o)), tuple(at)], 'bars': [tuple(R @ GUN.main.R[:, 2]), tuple(bar_)], 'point': (tuple(R @ GUN.main.R[:, 0]), tuple(point)), 'mag': mag, 'slide': slip, 'lean': 0.08 + 0.1 * busy, 'yaw': -0.05 - 0.16 * busy, 'roll': -0.03 * busy, 'head': (0.05 + 0.34 * busy, look * 0.7, 0.08 * busy), 'root': (-0.4, 0, -1.0 - 0.5 * busy - 0.3 * home), 'elbows': [(-0.4, 1, -0.6), (-0.5, -1, -0.45)]}


CLIPS = [('Idle', idle, 24, True), ('Walk', walk, 16, True), ('Aim', aim, 7, False), ('Fire', fire, 16, False), ('Reload', reload, 45, False)]  # name, pose(0-1), frames, loops

if __name__ == '__main__': make('SecurityGuard', BONES, build, CLIPS, pose); print('at rest (SecurityGuardModel.cs): the muzzle', G.w(21.6, 0, 3.7).round(2), 'its front sight', G.w(17.0, 0, 6.5).round(2))

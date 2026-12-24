"""The Lich in Blender: a dead king in a ragged green cloak, a crown of bone, a soul staff in his right hand (-y), a flame in his left; and
the Wraith left when he sheds the cloak: an open ribcage round his soul, a torn shroud, long clawed arms. `Tools/Blender/build.sh lich`
writes Assets/Resources/Models/Lich.bytes; Assets/Scripts/Game/Views/Models/LichBlender.cs poses it. Groups:
  chest, padL/R, hood, skull, jaw, crown, cage   where they stand
  robe, mantle, shroud    where they stand; their weight is how far down they hang
  sleeve                  along x from the shoulder, 24 long, its weight past the elbow (BmSleeve)
  grip, open, clawL/R     hands from the wrist along x; wupper, wfore: the Wraith's arms along x
  staff, flame, gem, soul at the grip, the palm, their middle; a soul flies along x"""
from shapes import *

CLOTH = Mat(0.055, 0.20, 0.145, 0.10); LIT = Mat(0.10, 0.33, 0.235, 0.12); DEEP = Mat(0.022, 0.07, 0.058, 0.08); LINE = Mat(0.30, 0.13, 0.36, 0.15); SOUL = lit(0.42, 1.0, 0.70); HOT = lit(0.88, 1.0, 0.94); WOOD = Mat(0.16, 0.115, 0.105, 0.35)
AGED = Mat(0.72, 0.56, 0.24, 0.7); AGEDK = Mat(0.42, 0.30, 0.12, 0.6)


def robe():
    q = Part(); n = R(48, 22); rows = R(13, 7)
    g = cloak([(0, 31, 7.4, 8.4, -0.4), (0.2, 26, 7.2, 8.4, -0.3), (0.5, 17, 9.8, 11.2, -0.8), (0.8, 7, 13.0, 14.0, -2.0), (1, 0.6, 16.2, 16.4, -3.6)], 0.40, 3.3, 14, 0.08, rows, n)
    q.add(surf(g, CLOTH, 0.7, SOUL.mix(DEEP, 0.8), True, middle(g), wall=SOUL.but(ink=True))); T = q.tree()
    # a long stole of violet with gold edges and runes of light, front and back
    for back in (0, 1):
        z0, z1 = (25.5, 4.0) if not back else (24.0, 5.0); c = [[((pi if back else 0) + (0.36 - 0.10 * v) * w, z0 + (z1 - z0) * v - 2.2 * (1 - abs(w)) * (v == 1)) for w in (-1, -0.80, 0, 0.80, 1)] for v in np.linspace(0, 1, R(9, 5))]; p = cloth(T, c, 0.8, 0.7, on(LINE, 1.2)); gm = on(AGED, 1.7)
        for i in range(len(c) - 1): p.m[i * 4] = p.m[i * 4 + 3] = gm
        q.add(p)
        for i, z in enumerate((21.0, 15.6, 10.4) if not back else (20, 14.6, 9.4)):
            at, out = spot(T, pi if back else 0, z, 1.1); s = 1.0; K = ([(0, 0, 1.6), (0, 1.2, 0), (0, 0, -1.6), (0, -1.2, 0), (0, 0, 1.6)], [(0, -1.1, 1.4), (0, 1.1, 1.4), (0, -1.1, -1.4), (0, 1.1, -1.4)], [(0, 0, -1.7), (0, 0, 1.7), (0, 1.2, 0.5), (0, 0, -0.2), (0, -1.2, 0.5)])[i]
            q.add(tube(K, 0.30, on(SOUL, 2.6), 4, up=(1, 0, 0)).aim(at, out))
    return q


def chest():
    """Ribs with the soul burning behind them, a belt of skulls."""
    q = Part(); q.add(loft([(25.0, -0.2, 7.0, 8.3), (29, 0.2, 7.1, 9.2, 2.3), (34, 0.4, 7.7, 11.6, 2.4), (38.5, 0, 6.6, 10.8, 2.3), (42, -0.2, 4.4, 6.4)], DEEP, 26, False, True)); C = q.tree()
    at, out = spot(C, 0, 33.4, 0.1); q.add(ball(at, (1.0, 3.6, 4.0), on(SOUL.but(alpha=0.55), 0.5), 12, 8), ball(at, (1.3, 1.7, 2.0), on(HOT, 0.7), 10, 7))
    for i in range(5 if fine() else 3):
        z = 27.8 + 2.4 * i
        for s in (-1, 1): q.add(tube([spot(C, s * b, z + 1.6 * b, 0.3)[0] for b in np.linspace(0.16, 1.2, R(7, 4))], [0.64] * R(7, 4), on(BONE, 1.4), 6))
    q.add(band(25.6, 7.0, 8.3, 1.5, 0.9, AGEDK.but(bias=0.8), 2.1, 26))
    for s in (-1, 0, 1): at, out = spot(q.tree(), s * 0.75, 25.6, 0.0); q.add(skull(BONE, None, SOUL, 0, 0.40 if s == 0 else 0.30, 0.05, False).aim(at, out))
    return q


def mantle():
    """Over the shoulders, torn, gold-hemmed, clasped with a gem; a high ragged collar of fur-grey bone."""
    q = Part(); n = R(48, 22); rows = R(13, 7)
    m = cloak([(0, 44.0, 4.8, 5.8, -0.4), (0.25, 41.6, 9.2, 12.6, -0.7), (0.6, 36.0, 12.8, 17.8, -1.4), (1, 27.5, 14.6, 19.6, -2.6)], 0.55, 6.1, 16, 0.05, rows, n, (0.25, 0.7)); k = R(4, 2); g2 = m[:, [j % n for j in range(k, n - k + 1)]]
    q.add(surf(g2, LIT, 0.8, DEEP, False, middle(m), wall=on(AGED, 0.6), walls='sb'), hem(g2, 0.42, on(AGED, 0.9), out=0.15))
    for e in (0, -1): q.add(tube(g2[:, e], 0.5, on(AGED, 0.9), 5))
    q.add(lathe([(-0.6, 3.1), (0.5, 3.1), (1.1, 2.5), (0.8, 2.0)], on(AGED, 2.0), 8, True, False).aim((9.4, 0, 38.8), (1, 0, 0.45)), rock((0, 0, 0), (1.3, 1.9, 2.1), on(SOUL, 2.8), 9, 14, 0.1, 0.0, HOT).aim((10.0, 0, 39.1), (1, 0, 0.45)))
    for i in range(9 if fine() else 7): a = pi + (i - (4 if fine() else 3)) * (0.44 if fine() else 0.58); d = np.array([math.cos(a), math.sin(a), 0]); b = np.array([-0.8, 0, 42.2]) + d * (6.4, 8.0, 0); q.add(claw([b, b + d * 2.0 + (0, 0, 4.6), b + d * 5.0 + (0, 0, 8.4 + 1.6 * math.cos(a - pi))], 1.35, BONEDK, n=6))
    return q


def pauldron(s):
    """A great skull-browed plate of bone, spikes along its ridge."""
    q = Part()
    q.add(ball((0, 0, 0), (6.6, 5.6, 4.0), BONE, 18, 10).warp(lambda x, y, z: (x, y, z if z > -0.6 else -0.6)).turn('x', -s * 0.4), ball((0, 0, 0), (5.7, 4.8, 3.0), BONEDK, 16, 8).warp(lambda x, y, z: (x, y, z if z > -0.5 else -0.5)).turn('x', -s * 0.85).move(0, s * 3.4, -2.8))
    q.add(band(-0.5, 6.6, 5.6, 0.55, 0.5, on(AGED, 0.8), 2, 22).turn('x', -s * 0.4))
    for i, (x, h) in enumerate(((3.6, 5.4), (0.6, 8.4), (-2.8, 6.4))): q.add(claw([(x, s * 1.2, 2.6), (x * 1.15, s * 3.2, 2.6 + h * 0.55), (x * 1.5 - 1.0, s * 3.4, 2.6 + h)], 1.55, BONE, n=7))
    for x, h in ((2.2, 5.5), (-2.0, 5.0)): q.add(claw([(x, s * 4.6, 0.4), (x * 1.2, s * 7.6, 1.8), (x * 1.4, s * 9.4, h)], 1.2, BONE, n=6))
    return q


HEAD = lambda q: q.turn('y', -0.42).move(2.4, 0, 49.4)  # (its jaw's hinge then: (4.2, 0, 47.1))


def cowl(): return HEAD(hood(CLOTH, VOID, AGED, 1.02, SHORT, wide=0.98, folds=0.03))
def face(): return [HEAD(q.move(1.7, 0, -0.4)) for q in skull(BONE, None, SOUL, 0, 1.0, 0.13, apart=True)]


def crown():
    """A gold ring round the cowl, tall spikes of bone, a gem of light in the front one."""
    c = Part(); c.add(band(0, 7.5, 7.3, 1.05, 0.8, AGED.but(bias=1.0), 2, 30)); N = 9
    for i in range(N): a = tau * i / N; d = np.array([math.cos(a), math.sin(a), 0]); h = 9.5 + 3.6 * max(0, math.cos(a)) + (1.6 if i % 2 == 0 else -1.6); b = d * 7.5; c.add(claw([b + (0, 0, -0.4), b + d * 1.2 + (0, 0, h * 0.5), b + d * 0.6 + (0, 0, h)], 1.55, BONE.but(bias=0.6), n=7), stud(b + d * 0.7, d, 0.8, SOUL, 2.6))
    c.add(rock((8.6, 0, 0.6), (0.9, 1.6, 2.0), on(SOUL, 2.8), 9, 14, 0.1, 0.0, HOT)); return HEAD(c.turn('y', -0.16).move(-0.8, 0, 7.4))


def staff():
    """Along z, held at 0: gnarled wood, a spine up it, a cage of bone claws round a soul."""
    q = Part(); k = R(11, 6); u = np.linspace(0, 1, k); P = np.array([(0.8 * math.sin(5.4 * v), 0.8 * math.sin(4.1 * v + 1), -26 + 55 * v) for v in u]); q.add(tube(P, 1.0 + 0.18 * np.sin(u * 19), WOOD, 8, up=(1, 0, 0)))
    for i in range(7 if fine() else 4): z = 9 + 2.6 * i * (1 if fine() else 1.7); v = (z + 26) / 55; c = np.array([0.8 * math.sin(5.4 * v), 0.8 * math.sin(4.1 * v + 1), z]); q.add(lathe([(-0.85, 1.0), (-0.4, 1.75), (0.4, 1.75), (0.85, 1.0)], BONE.but(bias=0.5), 7, False, False).aim(c, (0, 0, 1), (1, 0, 0)))
    for v, m in ((0.05, AGED), (0.42, AGED), (0.60, AGED)): z = -26 + 55 * v; c = (0.8 * math.sin(5.4 * v), 0.8 * math.sin(4.1 * v + 1), z); q.add(lathe([(-0.9, 1.1), (-0.6, 1.6), (0.6, 1.6), (0.9, 1.1)], on(m, 0.6), 8, False, False).aim(c, (0, 0, 1), (1, 0, 0)))
    top = P[-1]; q.add(skull(BONE, None, SOUL, 0.2, 0.62, 0.07).move(*(top + np.array([0.8, 0, 1.2])))); c = top + np.array([0, 0, 9.6])
    for i in range(5): a = tau * (i + 0.5) / 5; d = np.array([math.cos(a), math.sin(a), 0]); q.add(claw([top + d * 1.8 + (0, 0, 3.6), c + d * 5.4 + (0, 0, -1.5), c + d * 4.6 + (0, 0, 3.6), c + d * 1.6 + (0, 0, 7.4)], 1.15, BONE, n=7, steps=8))
    q.add(flame(c + (0, 0, -3.4), 9.0, 2.6, SOUL.but(alpha=0.6), HOT, (-0.6, 0)), glow(c, 5.6, SOUL, 0.18)); return q


def hand(grip, s=1.0): return bonehand(BONE, grip, s).add(bone((-6.5, 0, 0), (0.4, 0, 0), 0.85))
def fire(): return Part().add(flame((0, 0, 0), 13.0, 3.0, SOUL.but(alpha=0.6), HOT, (-1.5, 0.6), 10, 4, 4), glow((0, 0, 4.0), 6.4, SOUL, 0.18))
def soul(): return Part().add(skull(Mat(0.36, 0.80, 0.58, 0.2), VOID, HOT, 0.6, 0.56, 0.035, False), tube(smooth_path([(-2, 0, 0), (-7, -1.5, -1), (-12, -5, 1.5)], R(8, 5)), np.linspace(1.9, 0.1, R(8, 5)), SOUL.but(alpha=0.5), 6))


# --- The Wraith -----------------------------------------------------------------------------------------------------------

VEIL = SOUL.mix(DEEP, 0.45, alpha=0.50, glow=True); VEILDK = SOUL.mix(DEEP, 0.75, alpha=0.62, glow=True)


def cage():
    """A spine, ribs open round where the soul hangs, a collarbone from shoulder to shoulder."""
    q = Part(); P = smooth_path([(-1.0, 0, 9), (-3.6, 0, 16), (-4.6, 0, 25), (-3.4, 0, 35), (-0.6, 0, 42), (1.6, 0, 46.4)], 20); q.add(tube(P, 0.9, BONEDK, 6, up=(0, 1, 0)))
    for i in range(0, 20, 1 if fine() else 2):
        d = P[min(19, i + 1)] - P[max(0, i - 1)]; r = 1.35 + 0.5 * min(1, i / 8); q.add(lathe([(-0.75, r * 0.7), (-0.45, r), (0.45, r), (0.75, r * 0.7)], BONE, 7, True, True).aim(P[i], d, (1, 0, 0)), claw([P[i] - (r * 0.6, 0, 0), P[i] - (r + 1.6, 0, 0.6)], 0.62, BONE, n=5, steps=3))
    q.add(claw([(-1.0, 0, 9), (0.4, 0, 6), (0.2, 0, 1.5)], 1.2, BONEDK, n=6))
    for i in range(6 if fine() else 5):
        z = 37.0 - 3.5 * i * (1 if fine() else 1.2); w = 10.4 - 0.75 * i * (1 if fine() else 1.2); x = float(np.interp(z, P[:, 2], P[:, 0]))
        for s in (-1, 1): k = R(9, 5); q.add(tube(smooth_path([(x, s * 1.0, z + 0.6), (x + 0.6, s * w * 0.8, z + 1.0), (x + 5.0, s * w, z - 0.8), (x + 10.6, s * w * 0.72, z - 3.0), (x + 12.4, s * w * (0.34 + 0.05 * i), z - 4.2)], k), np.interp(np.linspace(0, 1, k), [0, 0.5, 0.85, 1], [0.95, 1.05, 0.85, 0.25]), BONE, 6))
    for s in (-1, 1): q.add(bone((4.4, s * 1.4, 38.4), (0.2, s * 13.0, 40.0), 1.05), ball((0, s * 13.5, 38.5), 2.5, BONE, 10, 7), plate([(-3.4, 3.2), (0.4, -4.6), (3.2, 3.0)], 1.0, BONE, 0.3).aim((-5.2, s * 9.4, 36.0), (-1, s * 0.35, 0)))
    return q


def shroud():
    """What is left of the cloak: a see-through veil from the shoulders, torn to strips, open in front."""
    n = R(40, 20); rows = R(11, 6); m = cloak([(0, 43.4, 5.0, 7.0, -2.2), (0.16, 40.6, 8.0, 14.4, -2.6), (0.45, 27, 10.6, 15.0, -3.4), (0.75, 12, 13.0, 16.0, -5.0), (1, -3.0, 15.0, 17.0, -8.0)], 0.46, 8.2, 13, 0.12, rows, n, (0.1, 0.5), 0.40); k = R(7, 4); g = m[:, [j % n for j in range(k, n - k + 1)]]
    q = surf(g, VEIL, 0.6, VEILDK, False, middle(m), wall=SOUL.but(ink=True, alpha=0.9), walls='sb')
    return q


def gem(): return Part().add(rock((0, 0, 0), (2.6, 3.0, 4.6), HOT, 5, 16, 0.12, 0.0), ball((0, 0, 0), (4.4, 4.6, 6.2), on(SOUL.but(alpha=0.45), -0.5), 12, 8), glow((0, 0, 0), 9.0, SOUL, 0.18))
def wfore(): return Part().add(bone((0, 0.6, 0), (14.5, 0.3, 0), 1.0), bone((0.6, -0.9, 0.3), (14.2, -0.8, 0), 0.7), ball((0, 0, 0), 1.9, BONE, 9, 6))


def parts():
    hang = lambda a, b: lambda x, y, z: (a - z) / (a - b); sk, jw = face(); nail = BONEDK.mix(VOID, 0.5)
    return {'robe': (robe(), None, hang(29.0, 1.0)), 'chest': chest(), 'mantle': (mantle(), None, hang(37.0, 27.5)), 'padL': pauldron(1).move(-0.8, 13.0, 42.6), 'padR': pauldron(-1).move(-0.8, -13.0, 42.6), 'hood': cowl(), 'skull': sk, 'jaw': jw, 'crown': crown(),
            'sleeve': (straight_sleeve(5.0, 5.0, CLOTH, DEEP, AGED, droop=4.0), None, past_elbow()), 'grip': hand(1.0, 1.1).mirror(), 'open': hand(0.22, 1.2), 'staff': staff(), 'flame': fire(), 'soul': soul(),
            'cage': cage(), 'shroud': (shroud(), None, hang(40.0, 0.0)), 'gem': gem(), 'wupper': bone((0, 0, 0), (13.0, 0, 0), 1.25), 'wfore': wfore(), 'clawL': bonehand(BONE, 0.30, 1.55, nail), 'clawR': bonehand(BONE, 0.30, 1.55, nail).mirror()}


NEAR = {'robe': ['chest', 'mantle'], 'chest': ['robe', 'mantle'], 'mantle': ['padL', 'padR', 'hood', 'chest'], 'padL': ['mantle'], 'padR': ['mantle'], 'hood': ['mantle', 'crown', 'skull'], 'skull': ['hood', 'crown', 'jaw'], 'jaw': ['skull', 'hood'], 'crown': ['hood']}
AGAINST = {'chest': ['robe', 'mantle'], 'robe': ['chest'], 'mantle': ['chest'], 'padL': ['mantle'], 'padR': ['mantle'], 'hood': ['mantle']}
if __name__ == '__main__': build(sys.argv[1], parts, near=lambda n: NEAR.get(n, []), against=lambda n: AGAINST.get(n, []), free=['padL', 'padR', 'hood', 'skull', 'jaw', 'crown', 'sleeve', 'grip', 'open', 'clawL', 'clawR', 'cage'])

"""The Storm Herald in Blender: a priest of the storm in an iron breastplate, coils on his shoulders arcing over his head, a cloud for
a collar, a forked staff. `Tools/Blender/build.sh herald` writes Assets/Resources/Models/StormHerald.bytes;
Assets/Scripts/Game/Views/Models/HeraldBlender.cs poses it. Groups:
  chest, belt, cloud, coilL/R, head    where they stand
  robe, cape         where they stand; their weight is how far down they hang
  sleeve             along x from the shoulder, 24 long, its weight past the elbow (BmSleeve)
  fist, palm         gauntlets from the wrist along x
  staff, spark       the staff along z, held at 0, its head's light at (0, 0, 27.6); a ball of lightning, at its middle"""
from shapes import *

CLOTH = Mat(0.115, 0.175, 0.265, 0.10); LIT = Mat(0.215, 0.305, 0.425, 0.12); DEEP = Mat(0.04, 0.06, 0.105, 0.08); CLOUD = Mat(0.215, 0.255, 0.34, 0.06); CLOUDLT = Mat(0.42, 0.49, 0.61, 0.06)
COPPER = Mat(0.74, 0.40, 0.20, 0.85); COPPERDK = Mat(0.42, 0.20, 0.10, 0.7); GLASS = Mat(0.62, 0.72, 0.84, 0.9); ARC = lit(0.62, 0.86, 1.0); HOT = lit(0.96, 0.99, 1.0); VOLT = lit(1.0, 0.90, 0.35)


def zag(s, w=1.0):
    """The storm's sign: a lightning stroke, x out."""
    return plate([(-0.2 * s, 2.0 * s), (-1.1 * s, -0.25 * s), (-0.15 * s, -0.1 * s), (-0.55 * s, -2.2 * s), (1.1 * s, 0.45 * s), (0.1 * s, 0.3 * s), (0.85 * s, 2.0 * s)], 0.5 * w, on(VOLT, 2.8))


def robe():
    q = Part(); n = R(46, 22); rows = R(13, 7)
    g = cloak([(0, 31, 7.6, 8.6, -0.2), (0.2, 26, 7.4, 8.6, -0.2), (0.5, 17, 10.0, 11.4, -0.8), (0.8, 7, 13.2, 14.4, -2.2), (1, 0.8, 16.4, 16.8, -4.0)], 0.36, 5.7, 12, 0.085, rows, n)
    q.add(surf(g, CLOTH, 0.7, ARC.mix(DEEP, 0.75), True, middle(g), wall=ARC.but(ink=True))); T = q.tree()
    c = [[((0.42 - 0.12 * v) * w, 25.5 - 21.0 * v - 2.4 * (1 - abs(w)) * (v == 1)) for w in (-1, -0.78, 0, 0.78, 1)] for v in np.linspace(0, 1, R(9, 5))]; p = cloth(T, c, 0.8, 0.7, on(LIT, 1.2)); gm = on(COPPER, 1.7)
    for i in range(len(c) - 1): p.m[i * 4] = p.m[i * 4 + 3] = gm
    q.add(p); at, out = spot(T, 0, 14.0, 1.1); q.add(zag(2.0).aim(at, out)); return q


def chest():
    """An iron breastplate, riveted, a coil of light burning in its middle."""
    q = Part(); chest = loft([(25.0, -0.2, 7.4, 8.8), (28.5, 0.5, 8.4, 10.6, 2.4), (33.0, 1.2, 9.4, 13.2, 2.5), (37.0, 0.6, 8.6, 13.0, 2.4), (40.0, -0.2, 6.4, 9.6, 2.2), (42.0, -0.4, 4.8, 6.4)], IRON, 34, False, True)
    chest.warp(lambda x, y, z: (x + (1.1 * math.exp(-(y / 1.6) ** 2) * math.exp(-((z - 32) / 6) ** 2) if x > 0 else 0), y, z)); C = chest.tree(); q.add(chest)
    for z0, w in ((27.4, 1.25), (39.0, 0.95)): q.add(tube([spot(C, b, z0 + 0.8 * abs(b), 0.15)[0] for b in np.linspace(-w, w, R(15, 7))], 0.5, on(COPPER, 1.0), 6))
    for s in (-1, 1):
        q.add(tube([spot(C, s * b, z, 0.12)[0] for b, z in ((0.18, 28.4), (0.62, 31.4), (0.92, 35.2), (0.95, 38.8))], 0.34, on(IRONDK, 1.0), 5))
        for b, z in ((0.34, 28.8), (0.80, 32.6), (1.06, 36.6), (0.45, 38.2)): at, out = spot(C, s * b, z); q.add(stud(at, out, 0.72, COPPER, 2.0))
    at, out = spot(C, 0, 33.6, 0.2); q.add(lathe([(-0.8, 4.6), (0.6, 4.5), (1.2, 3.8), (0.7, 3.0), (0.2, 2.9)], on(COPPER, 1.8), 16, False, False).aim(at, out), lathe([(0.25, 3.1), (0.35, 0.01)], on(DEEP, 2.0), 16, False, False).aim(at, out))
    for i, r in enumerate((2.35, 1.45)): q.add(hoop(at + out * (0.7 + 0.35 * i), out, r, 0.36, on(ARC, 2.6), 16, 5))
    q.add(ball(at + out * 1.1, (0.9, 0.95, 0.95), on(HOT, 3.0), 9, 6), glow(at + out * 1.0, (1.8, 4.4, 4.4), ARC, 0.25)); return q


def belt(skirt):
    """Copper, faulds under it, laid on the robe."""
    q = Part(); T = skirt.tree()
    q.add(band(25.4, 7.5, 8.8, 1.35, 0.9, COPPERDK.but(bias=0.8), 2.1, 26)); at, out = spot(q.tree(), 0, 25.4); q.add(lathe([(-0.4, 2.3), (0.5, 2.2), (0.9, 1.4)], on(COPPER, 2.4), 6, False, True).aim(at, out))
    for i in range(6):
        a = (i - 2.5) * 0.36 + (0.12 if i > 2 else -0.12); at, out = spot(T, a, 21.6, 0.5); q.add(block((0, 0, 0), (0.7, 2.0, 2.9), IRON.but(bias=1.4), 40 + i, 0.35, 0, 0.0, IRON.mix(HOT, 0.35)).aim(at, (out[0], out[1], 0.25)), stud(at + out * 0.8 + (0, 0, 1.6), out, 0.5, COPPER, 2.6))
    return q


def cape():
    """A torn half cape behind."""
    q = Part(); n = R(46, 22); rows = R(13, 7)
    m = cloak([(0, 43.6, 5.0, 6.0, -0.6), (0.25, 41.0, 9.4, 13.0, -1.2), (0.6, 34.0, 13.0, 18.0, -3.0), (1, 20.0, 15.6, 20.4, -6.0)], 0.5, 8.3, 14, 0.06, rows, n, (0.9, 1.5)); k = int(n * 0.17); g2 = m[:, [j % n for j in range(k, n - k + 1)]]
    q.add(surf(g2, LIT, 0.8, DEEP, False, middle(m), wall=on(COPPER, 0.6), walls='sb'))
    for e in (0, -1): q.add(tube(g2[:, e], 0.5, on(COPPER, 0.9), 5))
    return q


def cloud():
    """A collar of rolling cloud, lightning in it."""
    q = Part(); N = 17 if fine() else 9
    for i in range(N):
        a = 0.62 + (tau - 1.24) * i / (N - 1); r = 2.5 + 2.4 * rnd(i, 3); c = np.array([-0.6 + (8.0 + 2.2 * rnd(i, 8)) * math.cos(a), (10.6 + 2.4 * rnd(i, 8)) * math.sin(a), 41.6 + 2.4 * rnd(i, 5)]); q.add(ball(c, (r, r, r * 0.86), CLOUD, 11, 7), ball(c + (0.2 * math.cos(a), 0.2 * math.sin(a), 1.5), (r * 0.76, r * 0.76, r * 0.7), CLOUDLT, 10, 6))
    for i in range(4): a = 1.0 + i * 1.42; b = a + 0.75; q.add(bolt((-0.6 + 12.8 * math.cos(a), 15.2 * math.sin(a), 43.5), (-0.6 + 12.4 * math.cos(b), 15.0 * math.sin(b), 41.0), 0.42, ARC, 21 + i, 6, 0.10, 1))
    return q


def coil(s):
    """A shoulder coil: an iron pauldron, a copper winding, glass discs, a ball at its tip."""
    q = Part(); q.add(ball((0, 0, 0), (7.0, 6.2, 4.2), IRON, 18, 10).warp(lambda x, y, z: (x, y, z if z > -0.8 else -0.8)), band(-0.6, 7.0, 6.2, 0.7, 0.55, on(COPPER, 0.8), 2, 24))
    for i in range(6): a = i * tau / 6 + 0.3; q.add(stud((5.7 * math.cos(a), 5.0 * math.sin(a), 2.2), (math.cos(a), math.sin(a), 0.9), 0.75, COPPER, 1.6))
    rod = [(3.0, 3.6), (4.4, 3.4), (4.8, 2.5), (5.4, 2.5), (11.6, 2.1), (12.0, 2.9), (12.8, 2.9), (13.2, 1.3), (21.6, 1.1)]; q.add(lathe(rod, IRONDK, 12).aim((0, 0, 0), (0, 0, 1), (1, 0, 0)))
    k = R(46, 22); u = np.linspace(0, 1, k); q.add(tube([(2.75 * math.cos(v * tau * 6), 2.75 * math.sin(v * tau * 6), 5.6 + 5.9 * v) for v in u], 0.55, COPPER.but(bias=0.4), 5))
    for z, r in ((14.6, 3.7), (17.0, 3.2), (19.4, 2.7)): q.add(lathe([(-0.7, 1.2), (-0.35, r), (0.15, r), (0.8, 1.3)], GLASS, 14, False, False).aim((0, 0, z), (0, 0, 1), (1, 0, 0)))
    q.add(ball((0, 0, 24.2), 3.0, COPPER, 14, 9), hoop((0, 0, 24.2), (0, 0, 1), 3.05, 0.4, on(ARC, 0.8), 16, 4), glow((0, 0, 24.2), 5.6, ARC, 0.22)); return q.turn('x', -s * 0.24)


def head():
    q = hood(CLOTH, VOID, COPPER, 1.02, wide=0.96, folds=0.03, tip=((-6.6, 0, 7.8), (-11.0, 0, 8.6), (-14.0, 0, 6.4)))
    # an iron mask in the cowl: a slot of light for eyes, a ribbed mouth
    f = loft([(-6.6, 1.2, 2.6, 2.6), (-4.6, 1.8, 3.6, 3.9), (-1.6, 1.8, 4.2, 5.0), (1.6, 1.6, 4.4, 5.2), (4.4, 1.0, 4.2, 4.8), (6.2, 0.2, 3.2, 3.6)], IRON, 22); f.warp(lambda x, y, z: (x + 1.2 * math.exp(-(y / 1.3) ** 2) * (1 if x > 0 else 0), y, z)); F = f.tree(); q.add(f)
    q.add(eyes(ARC, 2.35, 1.0, 5.6, 1.9, 0.95, 0.34)); q.add(tube([spot(F, 0, z, 0.15)[0] for z in np.linspace(-5.6, 5.4, 7)], 0.45, on(COPPER, 1.8), 5, up=(0, 1, 0)))
    for i in range(-2, 3):
        if i: q.add(tube([spot(F, i * 0.24, z, 0.1)[0] for z in (-4.9, -3.6, -2.2)], 0.32, on(IRONDK, 1.6), 4, up=(0, 1, 0)))
    q.add(zag(1.5).turn('y', -0.5).move(7.6, 0, 9.6))
    for s in (-1, 1):  # two horns of a lightning fork on his brow
        q.add(tube([(3.2, s * 5.6, 5.4), (3.6, s * 8.4, 7.4), (2.4, s * 8.6, 9.6), (3.0, s * 11.2, 12.4), (1.4, s * 11.0, 17.0)], [1.0, 1.1, 0.9, 0.9, 0.1], COPPER.but(bias=0.6), 6, up=(1, 0, 0)))
    return q.turn('y', -0.42).move(2.6, 0, 49.6)


def staff():
    q = Part(); q.add(tube([(0, 0, z) for z in np.linspace(-26, 22, R(9, 5))], 1.0, IRON, 9, up=(1, 0, 0)))
    for z in (-24, -9, -3.4, 3.4, 9, 16): q.add(lathe([(-0.9, 1.05), (-0.6, 1.6), (0.6, 1.6), (0.9, 1.05)], on(COPPER, 0.6), 9, False, False).aim((0, 0, z), (0, 0, 1), (1, 0, 0)))
    k = R(24, 12); q.add(tube([(1.15 * math.cos(v * tau * 4), 1.15 * math.sin(v * tau * 4), -2.8 + 5.6 * v) for v in np.linspace(0, 1, k)], 0.34, COPPERDK.but(bias=0.5), 4)); q.add(lathe([(17.4, 1.0), (18.4, 3.0), (20.2, 3.0), (21.4, 1.6)], COPPER, 10).aim((0, 0, 0), (0, 0, 1), (1, 0, 0)), claw([(0, 0, -25), (0, 0, -29), (0, 0, -32)], 1.2, COPPER, n=6))
    for i in range(3):
        a = pi / 2 + i * tau / 3; d = np.array([math.cos(a), math.sin(a), 0]); z = lambda r, h: d * r + np.array([0, 0, h]); q.add(tube([z(1.6, 20), z(5.8, 23.5), z(4.6, 26.4), z(7.0, 29.4), z(4.2, 36.5)], [1.2, 1.25, 1.05, 1.0, 0.1], IRON.but(bias=0.3), 6, up=tuple(np.cross(d, (0, 0, 1)))), tube([z(6.4, 23.3), z(5.2, 26.5), z(7.6, 29.5), z(4.8, 36.0)], [0.4, 0.4, 0.4, 0.1], on(ARC, 1.2), 4, up=tuple(np.cross(d, (0, 0, 1)))))
    c = np.array([0, 0, 27.6]); q.add(ball(c, 2.5, ARC, 14, 9), ball(c, 1.7, on(HOT, 2.0), 10, 7), glow(c, 6.0, ARC, 0.2))
    for i in range(3): a = pi / 2 + i * tau / 3; q.add(bolt(c, (6.6 * math.cos(a), 6.6 * math.sin(a), 30.0), 0.34, HOT, 31 + i, 5, 0.14, 0))
    return q


def hand(grip, s):
    q = bonehand(IRON, grip, s, COPPER); q.add(lathe([(-5.2, 2.3), (-4.6, 3.2), (-1.2, 2.7), (-0.8, 2.2)], IRON.but(bias=0.5), 12).aim((0, 0, 0), (1, 0, 0)), hoop((-4.7, 0, 0), (1, 0, 0), 3.1, 0.42, on(COPPER, 1.0), 14, 5)); return q


def spark():
    q = Part(); q.add(ball((0, 0, 0), 2.2, ARC, 12, 8), ball((0, 0, 0), 1.4, on(HOT, 2.0), 9, 6), glow((0, 0, 0), 4.8, ARC, 0.2))
    for i in range(5): v = np.array([rnd(i, 1) - 0.5, rnd(i, 2) - 0.5, rnd(i, 3) - 0.3]); v /= np.linalg.norm(v); q.add(bolt((0, 0, 0), v * 7.5, 0.3, ARC, 50 + i, 5, 0.16, 0))
    return q


def parts():
    hang = lambda a, b: lambda x, y, z: (a - z) / (a - b); r = robe()
    return {'robe': (r, None, hang(29.0, 1.0)), 'chest': chest(), 'belt': belt(r), 'cape': (cape(), None, hang(39.0, 20.0)), 'cloud': cloud(), 'coilL': coil(1).move(-3.4, 17.2, 41.0), 'coilR': coil(-1).move(-3.4, -17.2, 41.0), 'head': head(),
            'sleeve': (straight_sleeve(5.0, 4.8, CLOTH, DEEP, COPPER, droop=3.4), None, past_elbow()), 'fist': hand(1.0, 1.15).mirror(), 'palm': hand(0.25, 1.2), 'staff': staff(), 'spark': spark()}


NEAR = {'robe': ['belt', 'chest', 'cape'], 'belt': ['robe', 'chest'], 'chest': ['belt', 'cloud', 'cape'], 'cape': ['cloud', 'coilL', 'coilR'], 'cloud': ['cape', 'chest', 'head'], 'coilL': ['cape', 'cloud'], 'coilR': ['cape', 'cloud'], 'head': ['cloud']}
AGAINST = {'robe': ['chest', 'belt'], 'belt': ['robe'], 'chest': ['robe', 'cape', 'cloud'], 'cape': ['chest', 'cloud'], 'cloud': ['cape'], 'coilL': ['cape'], 'coilR': ['cape'], 'head': ['cloud']}
if __name__ == '__main__': build(sys.argv[1], parts, near=lambda n: NEAR.get(n, []), against=lambda n: AGAINST.get(n, []), free=['coilL', 'coilR', 'head', 'sleeve', 'fist', 'palm', 'staff', 'spark'])

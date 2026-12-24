"""The Hive Queen in Blender: a crowned wasp queen, gold-plated, her eggs glowing through the honey-clear sides of a great belly.
`Tools/Blender/build.sh queen` writes Assets/Resources/Models/HiveQueen.bytes; Assets/Scripts/Game/Views/Models/QueenBlender.cs poses it.
Groups:
  belly            where it stands; its weight is how far back
  thorax           where it stands
  thigh, shin      along x from the joint, 20 and 27.5 long, z up and out (each leg stretches them to its own)
  wing, hindwing   along x from the root, y ahead
  head, crown      where they stand
  mandible, antenna    her left ones, in the head's own frame, from where they are rooted"""
from shapes import *

GOLDEN = Mat(0.80, 0.50, 0.10, 0.45); HONEY = Mat(0.74, 0.35, 0.05, 0.5); DARK = Mat(0.17, 0.085, 0.055, 0.6); DARKLT = Mat(0.32, 0.16, 0.07, 0.6); WAX = Mat(0.80, 0.72, 0.52, 0.12); WAXDK = Mat(0.58, 0.46, 0.28, 0.1)
CLEAR = Mat(0.95, 0.55, 0.10, 0.9, alpha=0.42); GLOW = lit(1.0, 0.70, 0.22); YOLK = lit(1.0, 0.56, 0.12); EGG = Mat(0.86, 0.80, 0.62, 0.35); EYE = Mat(0.30, 0.02, 0.05, 1.0); WING = Mat(0.95, 0.85, 0.60, 0.5, alpha=0.38)

SPINE = np.array([(12, 0, 21.5), (6, 0, 23), (-3, 0, 23.0), (-13, 0, 21.5), (-23, 0, 18.5), (-32, 0, 14.0), (-39, 0, 9.0), (-43, 0, 6.0)], float)
WIDE = np.array([5.0, 12.0, 17.5, 19.5, 17.5, 12.5, 6.0, 1.2]); TALL = np.array([5.0, 11.0, 15.5, 16.5, 14.5, 10.0, 5.0, 1.2])


def at(u):
    """Along the belly: its middle, half width, half height and which way it runs."""
    s = np.linspace(0, 1, len(SPINE)); P = smooth_path(SPINE, 81); p = np.array([np.interp(u, np.linspace(0, 1, 81), P[:, k]) for k in range(3)]); d = np.gradient(P, axis=0)[int(u * 80)]; d /= np.linalg.norm(d); return p, np.interp(u, s, WIDE), np.interp(u, s, TALL), d


def skinat(u, a, off=0.0):
    """On the belly's skin, `a` round it from the top toward her right, and which way is out."""
    p, w, h, d = at(u); y = np.array([0, 1.0, 0]); z = np.cross(d, y); z = z if z[2] > 0 else -z; out = y * math.sin(a) / w + z * math.cos(a) / h; out /= np.linalg.norm(out); return p + y * w * math.sin(a) + z * h * math.cos(a) + out * off, out


def belly():
    q = Part(); n = 34; k = R(23, 12); U = np.linspace(0, 1, k)
    # the honey-clear sac over a dark keel, the eggs inside
    rows = [[skinat(u, a, -0.9)[0] for a in np.arange(sides(n)) * tau / sides(n)] for u in U]; sac = surf(rows, CLEAR, closed=True, mid=np.array([at(u)[0] for u in U])); q.add(sac)
    inner = surf([[at(u)[0] + (skinat(u, a, 0)[0] - at(u)[0]) * 0.60 for a in np.arange(sides(20)) * tau / sides(20)] for u in U], lit(0.62, 0.26, 0.03, bias=-3.0), closed=True, mid=np.array([at(u)[0] for u in U])); q.add(inner)
    for i, u in enumerate((0.16, 0.28, 0.40, 0.52, 0.64) if fine() else (0.2, 0.36, 0.52)):
        for s in (-1, 1):
            for a, r in ((1.12, 3.9), (1.72, 3.7), (2.25, 2.8)):
                c, out = skinat(u + (0.05 if a > 1.5 else 0), s * a, -4.4); q.add(ball(c, (r * 1.15, r, r), EGG.but(bias=-0.5), 11, 8), ball(c + out * r * 0.55, (r * 0.62, r * 0.55, r * 0.6), on(YOLK, 0.3), 9, 6), ball(c + out * r * 0.95 + (0.5, 0, 0.6), 0.5, on(lit(1, 0.95, 0.8), 0.6), 6, 4))
    # overlapping plates over her back, striped, each with a gold lip
    N = 6
    for i in range(N):
        u0 = 0.075 + 0.142 * i; u1 = u0 + 0.165; m = GOLDEN if i % 2 == 0 else DARK; A = np.linspace(-0.98, 0.98, R(23, 11)); G = []
        for v in np.linspace(0, 1, R(6, 4)): u = u0 + (u1 - u0) * v; G.append([skinat(min(1, u - 0.03 * (abs(a) / 0.98) ** 2 * v), a * (1 - 0.14 * v), 0.35 + 1.25 * v)[0] for a in A])
        G = np.array(G); mid = np.array([at(min(1, u0 + (u1 - u0) * v))[0] for v in np.linspace(0, 1, len(G))]); q.add(surf(G, m, 1.0, DARKLT, False, mid, wall=GOLD, walls='sb'), tube(G[-1], 0.55, on(GOLD, 0.7), 5))
        # honeycomb set in the dark ones, a jewel on the gold ones
        if i % 2:
            for b in ((-0.62, -0.21, 0.21, 0.62) if i < 4 else (-0.34, 0.34)):
                p, out = skinat((u0 + u1) / 2 + 0.01, b, 1.35); r = 2.5 if i < 4 else 1.7; hexa = [(r * math.cos(t), r * math.sin(t)) for t in np.arange(6) * tau / 6]; q.add(tube([(0, y, z) for y, z in hexa], 0.42, on(GOLD, 1.6), 5, closed=True, up=(1, 0, 0)).aim(p, out, (1, 0, 0)), plate([(y * 0.86, z * 0.86) for y, z in hexa], 0.4, on(GLOW, 1.4)).aim(p, out, (1, 0, 0)))
        else:
            for b in (-0.78, -0.42, 0.42, 0.78) if i < 5 else (): p, out = skinat(u1 - 0.035, b, 1.7); q.add(stud(p, out, 0.8, GOLD, 1.6))
            p, out = skinat(u1 - 0.05, 0, 1.6); q.add(claw([p - out * 0.5, p + out * 2.0 + (-1.6, 0, 0), p + out * 2.8 + (-4.8, 0, 0)], 1.5 if i < 4 else 1.0, WAX, n=6))
    # the ribs of the sac at its sides, the sting
    for i in range(5): u = 0.21 + 0.13 * i; 
    for s in (-1, 1): q.add(tube([skinat(u, s * (1.04 + 0.05 * math.sin(9 * u)), 0.2)[0] for u in np.linspace(0.08, 0.90, R(17, 9))], 0.75, on(HONEY, 0.8), 6))
    p = SPINE[-1]; q.add(lathe([(-3.0, 3.6), (-1.0, 3.4), (0.6, 2.4), (2.0, 1.4)], DARK, 12, False, True).aim(p, (-1, 0, -0.35)), claw([p + (-1, 0, 0), p + (-5, 0, -0.6), p + (-9.5, 0, 1.6), p + (-12.5, 0, 6.0)], 1.7, GOLD, n=8), ball(p + (-12.6, 0, 6.2), 0.9, on(GLOW, 0.5), 8, 5)); return q


def thorax():
    q = Part(); q.add(ball((18.5, 0, 22.5), (8.0, 8.6, 7.6), DARK, 20, 12))
    # a ruff of wax-pale fur, two rows
    for r, (x, m, l, nn) in enumerate(((13.6, WAXDK, 6.6, 22), (17.0, WAX, 6.0, 20))):
        nn = nn if fine() else nn // 2
        for i in range(nn):
            a = (i + 0.5 * r) * tau / nn; d = np.array([0, math.sin(a), math.cos(a)]); ll = l * (0.85 + 0.3 * rnd(i, r)); b = np.array([x, 0, 22.8]) + d * (7.6 if d[2] > -0.3 else 6.4); q.add(claw([b, b + d * ll * 0.5 + (-1.2, 0, 0), b + d * ll * 0.75 + (-ll * 0.75, 0, 0)], 1.75, m if i % 3 else m.mix(WAXDK, 0.4), n=5, steps=5))
    # a gold gorget with a comb of light on her breast, plates at the wing roots
    q.add(ball((19.5, 0, 25.6), (6.4, 7.2, 5.8), GOLDEN.but(bias=0.4), 18, 10), hoop((22.6, 0, 24.6), (0.8, 0, 0.6), 6.0, 0.6, on(GOLD, 0.9), 22, 5))
    p, d = np.array([21.2, 0, 31.0]), np.array([0.35, 0, 1.0]); r = 2.3; hexa = [(r * math.cos(t), r * math.sin(t)) for t in np.arange(6) * tau / 6]
    return q


def wing(l, wd):
    """Clear, veined, gold-edged."""
    n = R(11, 6); G = []
    for u in np.linspace(0, 1, n): ww = wd * (math.sin(pi * min(1, 0.06 + 0.86 * u ** 0.8)) ** 0.75); G.append([(l * u, ww * c, 1.4 * math.sin(u * 3) - 0.8 * abs(c) + 0.4 * math.sin(c * 6)) for c in np.linspace(-0.62, 0.42, 5)])
    G = np.array(G); w = Part(); w.add(surf(G, WING, 0.16, WING, False, np.array([l * 0.5, 0, -9.0]), walls=''), tube(np.vstack([G[:, -1], G[-1][::-1][1:-1], G[::-1, 0]]), 0.42, on(GOLD, 0.6), 5))
    for c in (1, 2, 3): w.add(tube(G[: n - 1, c], 0.24, on(HONEY, 0.5), 4))
    return w


THIGH, SHIN = 20.0, 27.5


def thigh():
    L = THIGH; X, U = (1, 0, 0), (0, 0, 1); q = Part(); q.add(ball((0, 0, 0), 3.0, DARK, 10, 7), lathe([(0, 1.6), (L * 0.2, 2.5), (L * 0.6, 3.0), (L * 0.92, 2.1), (L, 1.4)], GOLDEN, 11).aim((0, 0, 0), X, U), lathe([(L * 0.30, 2.95), (L * 0.33, 3.25), (L * 0.46, 3.35), (L * 0.49, 3.1)], on(DARK, 0.6), 11, False, False).aim((0, 0, 0), X, U)); return q


def shin():
    M = SHIN; X, U = (1, 0, 0), (0, 0, 1); q = Part(); q.add(ball((0, 0, 0), 2.3, DARK, 10, 7), lathe([(0, 1.7), (M * 0.25, 2.2), (M * 0.6, 1.5), (M * 0.80, 1.1)], DARKLT, 10).aim((0, 0, 0), X, U), hoop((M * 0.12, 0, 0), X, 2.15, 0.45, on(GOLD, 0.8), 14, 5), hoop((M * 0.62, 0, 0), X, 1.5, 0.4, on(GOLD, 0.8), 12, 5))
    q.add(claw([(M * 0.78, 0, 0), (M * 0.9, 0, 0.3), (M, 0, 0)], 1.25, GOLD, n=7), claw([(-0.8, 0, 0.4), (-3.4, 0, 2.0), (-6.2, 0, 2.6)], 1.3, WAX, n=6))
    for j in range(3 if fine() else 0): p = np.array([M * (0.26 + 0.14 * j), 0, 0]); q.add(claw([p, p + (0.2, 0.4, 1.8), p + (1.2, 0.6, 3.6)], 0.62, WAX, n=5, steps=4))
    return q


def head():
    q = Part(); q.add(ball((0, 0, 0), (6.4, 6.6, 6.4), GOLDEN, 22, 13).warp(lambda x, y, z: (x, y * (1 + 0.05 * z), z)))
    q.add(plate([(0, -5.4), (2.0, -3.0), (2.6, 0.4), (1.5, 3.2), (0, 4.2), (-1.5, 3.2), (-2.6, 0.4), (-2.0, -3.0)], 2.4, DARK.but(bias=1.6), 0.6).turn('y', 0.10).move(6.0, 0, -0.6))
    for s in (-1, 1):
        q.add(ball((2.9, s * 4.7, 1.5), (3.5, 2.7, 4.4), EYE.but(bias=0.5), 18, 12).turn('x', 0), tube([(2.9 + 3.6 * math.cos(a) * 0.98, s * (5.5 - 1.4 * max(0, math.cos(a)) + 0.4), 1.5 + 4.6 * math.sin(a)) for a in np.arange(sides(20)) * tau / sides(20)], 0.5, on(GOLD, 0.9), 5, closed=True, up=(0, 1, 0)))
        q.add(ball((5.6, s * 5.7, 3.1), (0.7, 1.0, 1.5), on(lit(1, 0.62, 0.30), 1.4), 8, 5), ball((6.0, s * 5.0, 0.2), (0.35, 0.5, 0.6), on(lit(1, 0.86, 0.6), 1.5), 6, 4))
        q.add(ball((3.2, s * 3.6, -3.8), (2.4, 1.9, 1.9), DARK, 10, 7))  # (cheeks)
    return HEAD(q)


HEAD = lambda q: q.turn("y", -0.52).scale(1.12).move(31.5, 0, 24.5)


def mandible(): return Part().add(claw([(4.6, 3.0, -4.4), (8.6, 4.6, -6.0), (11.8, 3.0, -6.8), (12.4, 0.5, -6.6)], 1.7, HONEY, n=8, steps=9), claw([(9.6, 4.0, -6.3), (10.2, 2.4, -6.5), (10.0, 1.4, -6.5)], 0.8, WAX, n=5, steps=4)).move(-4.6, -3.0, 4.4).scale(1.12)


def antenna():
    """Curling to a glowing tip."""
    q = Part(); k = R(13, 7); P = smooth_path([(5.0, 1.8, 4.2), (9.5, 4.6, 8.8), (14.5, 8.0, 9.2), (18.0, 10.6, 5.6), (18.6, 11.6, 2.6)], k); q.add(tube(P, [0.95 - 0.4 * j / k + 0.16 * (j % 2) for j in range(k)], DARKLT, 7), ball(P[-1], 1.5, on(GLOW, 0.4), 9, 6), glow(P[-1], 2.6, GLOW, 0.25)); return q.move(-5.0, -1.8, -4.2).scale(1.12)


def crown():
    """A gold ring, nine points with jewels, red cloth inside it."""
    c = Part(); c.add(band(0, 5.6, 5.8, 1.2, 0.8, GOLD.but(bias=0.8), 2, 28), ball((0, 0, -0.2), (5.4, 5.6, 2.2), RUBY_CLOTH, 16, 8))
    for i in range(9):
        a = i * tau / 9; d = np.array([math.cos(a), math.sin(a), 0]); h = 8.2 + 2.6 * math.cos(a) if i % 1 == 0 else 5; h *= 1.0 if i % 2 == 0 else 0.74; t = np.cross((0, 0, 1), d); b = d * 6.0; o = [(1.75, 0.6), (0.9, h * 0.45), (1.25, h * 0.58), (0, h), (-1.25, h * 0.58), (-0.9, h * 0.45), (-1.75, 0.6)]
        c.add(plate(o, 0.9, GOLD.but(bias=0.5), 0.2).aim(b + d * 0.2, (d[0], d[1], -0.18), (0, 0, 1)), ball(b + d * 0.7 + (0, 0, h + 0.3) + d * 0.18 * h, 0.95, on(GLOW if i % 2 == 0 else GOLD, 1.0), 8, 5), stud(b + d * 0.9, d, 0.75, lit(1.0, 0.25, 0.25) if i % 2 else GLOW, 1.8))
    return HEAD(c.turn('y', -0.30).move(-2.0, 0, 6.0))


RUBY_CLOTH = Mat(0.46, 0.05, 0.09, 0.15)


def parts():
    return {'belly': (belly(), None, lambda x, y, z: min(1.0, max(0.0, (6.0 - x) / 49.0))), 'thorax': thorax(), 'thigh': thigh(), 'shin': shin(), 'wing': wing(24, 7.0), 'hindwing': wing(17, 5.4), 'head': head(), 'crown': crown(), 'mandible': mandible(), 'antenna': antenna()}


NEAR = {'belly': ['thorax'], 'thorax': ['belly', 'head'], 'head': ['crown', 'thorax'], 'crown': ['head']}
if __name__ == '__main__': build(sys.argv[1], parts, near=lambda n: NEAR.get(n, []), against=lambda n: {'crown': ['head']}.get(n, []), free=['thigh', 'shin', 'wing', 'hindwing', 'head', 'mandible', 'antenna'])

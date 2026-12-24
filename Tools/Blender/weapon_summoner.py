"""The Summoner's weapons (weapons.py): living wood, stone, bone and beasts carved on their heads. What glows takes its live colour in the game.
Frame: weapon_kit.py."""
from weapon_kit import *

BARK = hx(0x7a5334, 0.15); BARKDK = hx(0x4a3120, 0.12); BARKLT = hx(0xa87c4c, 0.2); LEAFM = (hx(0x4fa552, 0.12), hx(0x3a8a48, 0.12), hx(0x86cc60, 0.12)); VINE = hx(0x3c7a34, 0.12); SAP = lit(0.66, 1.0, 0.60); SAPHOT = lit(0.88, 1.0, 0.80); STONE = hx(0x8b8880, 0.12); STONEDK = hx(0x56544f, 0.1)
AMBERL = lit(1.0, 0.70, 0.24); BONEC = hx(0xeee4ca, 0.35); BONES = hx(0xbcae8e, 0.2); JADE = hx(0x2b8a7e, 0.7); JADELT = hx(0x66cdbb, 0.8); JADEDK = hx(0x145049, 0.5); GOLDC = hx(0xe6b548, 0.95); GOLDDK = hx(0x9c6f22, 0.8); WISP = lit(0.66, 0.94, 1.0); WISPHOT = lit(0.92, 1.0, 1.0)
CHALK = hx(0xe6eef6, 0.05); HONEY = hx(0xf0a01e, 1.0); HONEYG = lit(1.0, 0.78, 0.26); HONEYDK = hx(0x8a520c, 0.6); BEEDK = hx(0x2a1a08, 0.4); WINGM = hx(0xd8ecf6, 0.9); IMPRED = hx(0xb03326, 0.35); IMPDK = hx(0x5c1a18, 0.3); IMPLT = hx(0xe06a42, 0.35); EMBER = lit(1.0, 0.60, 0.20); FUR = hx(0x7e5533, 0.05); FURDK = hx(0x4a301c, 0.05); FURLT = hx(0xb08050, 0.05)
WOLF = hx(0x9aa3ae, 0.2); IRONB = hx(0x39424e, 0.85); IRONLT = hx(0x76828f, 0.95); HIDE = hx(0x5c3824, 0.2); HIDELT = hx(0x8e5f3c, 0.2)
X = (1, 0, 0); UP = (0, 0, 1)


def branch(pts, r, m=BARK, steps=14, n=8, r1=None, knots=4, seed=1):
    """A living branch: bent, thicker at its knots, a lighter strand of bark along it."""
    k = R(steps, 7); P = smooth_path(pts, k); u = np.linspace(0, 1, k); rr = np.array([(r + ((r1 or r) - r) * v) * (1 + 0.16 * math.sin(v * knots * tau + seed)) for v in u]); q = tube(P, rr, m, n)
    if fine(): q.add(*[tube([p + np.array([0, math.cos(a + 3.2 * v), math.sin(a + 3.2 * v)]) * g * 0.86 for p, v, g in zip(P, u, rr)], 0.26 * r, on(c, 0.4), 4) for a, c in ((1.2, BARKLT), (3.6, BARKDK), (5.2, BARKLT))])
    return q


def vines(pts, r=0.4, leaves=4, l=2.6, seed=1, m=VINE, steps=12):
    k = R(steps, 6); P = smooth_path(pts, k); q = tube(P, r, m, 5, up=(0.31, 0.2, 0.93)); d = np.gradient(P, axis=0)
    for i in range(leaves if fine() else leaves // 2): j = int((i + 0.7) / leaves * (k - 1)); s = 1 if i % 2 else -1; q.add(leaf(l * (0.8 + 0.4 * rnd(i, seed)), l * 0.32, LEAFM[(i + seed) % 3], None, 0.15, 0.5).aim(P[j], unit(d[j]) + np.array([0, s * 1.2, 0.5]), UP))
    return q


def twine(x0, x1, r, turns, a0=0.0, lean=1.0): return [(x0 + (x1 - x0) * v, r * math.cos(a0 + lean * turns * tau * v), r * math.sin(a0 + lean * turns * tau * v)) for v in np.linspace(0, 1, max(4, int(turns * 7)))]


def golem():
    q = branch([(-12, 0, 0), (-4, 0.5, 0.2), (8, -0.6, 0), (18, 0.6, 0.2), (24, 0, 0)], 1.8, r1=2.0, knots=5); q.add(facet(0, 5, 2.4, STONE, STONEDK, 6, 0.6, 0.4, (-11, 0, 0), (-1, 0, 0)), grip(-4, 5, 2.1, HIDE, HIDELT, 5), *[turned([(x - 1.0, 2.0, GOLDDK), (x - 0.7, 2.6, GOLDC), (x + 0.7, 2.6), (x + 1.0, 2.0, GOLDDK)], 10) for x in (7.5, 20)])
    for i, (a, o) in enumerate(((0.5, 1.0), (2.5, 1.0), (4.6, 0.92), (3.5, 0.66), (5.7, 0.7))):
        c, s = math.cos(a), math.sin(a); q.add(rock((25.4, 3.6 * c * o, 3.2 * s * o), (3.4, 2.5, 2.3), STONE, i + 3, 14, 0.25, 0.3, hx(0xb5b1a6, 0.15), 14), rock((31.0, 6.2 * c * o, 5.4 * s * o), (3.9, 2.3, 2.1), STONE, i + 11, 14, 0.25, 0.3, hx(0xb5b1a6, 0.15), 14), rock((36.0, 4.4 * c * o, 3.9 * s * o), (2.7, 1.5, 1.4), STONEDK, i + 21, 12, 0.25, 0.25, STONE, 12))
    q.add(vines(twine(9, 25, 2.3, 1.6), 0.45, 5, 2.8, 2)); c = facet(-4.0, 4.6, 3.2, AMBERL, lit(1.0, 0.92, 0.6), 7, 0.4, 0.45); c.add(ball((0, 0, 0), 2.3, lit(1.0, 0.95, 0.7), 9, 6)); h = rock((0, 0, 0), (1.6, 1.3, 1.1), STONE, 5, 12, 0.3, 0.25, hx(0xb5b1a6, 0.15), 10); h.add(box((0, 0, 1.1), (0.7, 0.16, 0.16), on(AMBERL, 0.5))); return dict(GolemStaff=q, GolemCore=c, GolemChip=h)


def femur():
    q = tube(smooth_path([(-4, 0, 0), (6, 0.7, 0), (18, 0.6, 0), (29, 0, 0)], R(12, 6)), np.interp(np.linspace(0, 1, R(12, 6)), [0, 0.12, 0.5, 0.85, 1], [2.2, 2.3, 2.1, 2.7, 3.4]), BONEC, 12); q.add(ball((-5.0, 0, 0), (2.2, 2.7, 2.4), BONES, 11, 7), grip(-3.4, 7, 2.55, HIDE, HIDELT, 6), *[ball((34, s * 3.3, 0.2), (4.2, 3.5, 3.6), BONEC, 14, 9) for s in (-1, 1)], ball((31, 0, 0), (3.4, 4.2, 3.2), BONEC, 12, 8), tube([(36.4, 0, 2.4), (37.6, 0, 0), (36.4, 0, -2.4)], 0.7, BONES, 5, up=(0, 1, 0)))
    q.add(*[claw([(x, 1.6 * y, 1.6 * z), (x + 1.4, 3.6 * y, 3.6 * z), (x + 4.2, 5.4 * y, 5.4 * z)], 1.25, BONEC) for x, y, z in ((21, 1, 0.2), (26, -1, 0.25), (16.5, -1, 0.1), (24, 0.15, 1), (29.6, 0.72, 0.72), (30.4, -0.7, 0.75))], tube([(17, -0.5, 2.0), (19, 0.6, 2.05), (20.6, -0.3, 2.15), (22.6, 0.5, 2.2)], 0.24, on(BARKDK, 0.4), 4), *[hoop((x, 0.65, 0), X, 2.45, 0.42, IRONLT, 14, 5) for x in (9.4, 11.4)])
    q.add(streamer([(-6, 0, -1.4), (-8, 0.8, -4), (-9, 0, -9)], 1.8, hx(0x2f6b5a, 0.1), 5, 0.3), claw([(-7.0, -1.2, -2), (-8, -1.4, -4.6), (-7.6, -1.2, -7)], 0.7, BONEC)); g = Part().add(*[box((x, 0.6, z), (0.95, 0.2, 0.14), on(SAP, 0.6)) for x, z in ((13.8, 2.12), (16, 2.14))], *[tube(p, 0.3, on(SAP, 0.6), 4) for p in ([(31.6, -1.6, 3.4), (33.6, 0, 3.0), (31.6, 1.6, 3.4)], [(34.4, 2.0, 3.6), (36.0, 3.4, 3.4), (36.8, 4.6, 2.4)], [(34.4, -2.0, 3.6), (36.0, -3.4, 3.4), (36.8, -4.6, 2.4)])]); return dict(FemurClub=q, FemurRunes=g)


def wyvern():
    q = turned([(-11.8, 0.05, GOLDDK), (-11.4, 1.8, GOLDC), (-10, 2.4), (-8.8, 1.6), (-8.6, 1.5, hx(0x4a2e1c, 0.35)), (17, 1.6)], 11); q.add(cabochon((-12.0, 0, 0), (-1, 0, 0), 1.2, JADELT, GOLDC, 0.6), grip(-6, 3, 1.75, HIDE, HIDELT, 5), *[turned([(x - 0.9, 1.7, GOLDDK), (x - 0.5, 2.3, GOLDC), (x + 0.5, 2.3), (x + 0.9, 1.7)], 11) for x in (3.8, 12)], *[tube(twine(4.8, 11, 1.75, 1.2, a), 0.32, GOLDC, 4) for a in (0, pi)])
    for s in (-1, 1):  # the wings folding back from the collar
        root = np.array([15.0, s * 1.8, 1.0]); tips = [np.array(p) * (1, s, 1) for p in ((10, 13.5, 4.6), (4.2, 9.4, 3.4), (1.6, 5.0, 2.0))]; el = np.array([15.6, s * 8.0, 4.0]); q.add(tube([root, el, tips[0]], [0.9, 0.7, 0.2], GOLDC, 6), *[tube([el * (0.3 + 0.2 * i) + root * (0.7 - 0.2 * i) if i else el, t], [0.45, 0.14], GOLDDK, 4) for i, t in enumerate(tips) if i])
        web = [[root + (0, 0, -0.2), el * 0.5 + root * 0.5, el, tips[0]], [root + (-1.4, 0, -0.3), (root + tips[1]) / 2 + (1.0, 0, 0.2), (el + tips[1]) / 2 + (0, 0, -0.3), (tips[0] + tips[1]) / 2 + np.array([1.6, -s * 1.0, -0.2])], [root + (-3.0, 0, -0.5), (root + tips[2]) / 2, (tips[1] + tips[2]) / 2 + np.array([2.2, 0, 0]), tips[1]], [root + (-5.0, 0, -0.6), (root + tips[2]) / 2 + (-2.0, 0, -0.2), tips[2], (tips[1] + tips[2]) / 2 + np.array([1.2, 0, 0])]]
        q.add(surf(web, on(JADE, 0.0), 0.3, JADEDK, mid=(8, 0, -40), walls='bs')); q.add(claw([(15.6, s * 8.0, 4.0), (17.2, s * 8.8, 4.8), (18.4, s * 8.6, 4.2)], 0.6, BONEC))
    # the head: neck scales, brow, jaws open round the gem
    q.add(turned([(14.6, 2.2, GOLDDK), (15.0, 3.4, GOLDC), (17.0, 3.5), (17.6, 2.6)], 14))
    up_ = lambda x0, prof, m, n=14: skin([np.array([(x0 + x, w * math.cos(a), c + h * math.sin(a) * (1.0 if math.sin(a) > 0 else k)) for a in ang(sides(n, 8))]) for x, w, h, c, k in prof], m)
    q.add(up_(17, [(0, 2.7, 2.6, 0.2, 1), (1.6, 3.8, 3.4, 0.4, 0.9), (4.6, 4.3, 3.8, 0.7, 0.7), (7.6, 3.6, 2.9, 1.5, 0.45), (11, 2.9, 2.1, 2.3, 0.4), (15, 2.5, 1.7, 2.9, 0.5), (17.6, 1.7, 1.2, 2.8, 0.7), (18.6, 0.6, 0.5, 2.4, 1)], JADE), up_(20, [(0, 2.8, 1.2, -1.6, 1), (3, 2.9, 1.0, -2.6, 1), (8, 2.3, 0.8, -3.6, 1), (12, 1.6, 0.8, -3.6, 1), (13.6, 0.5, 0.4, -3.0, 1)], JADEDK), up_(20.6, [(0, 2.0, 0.6, -0.8, 1), (4, 1.9, 0.5, -1.9, 1), (9, 1.4, 0.4, -2.9, 1)], hx(0x7c2430, 0.4), 10))
    for s in (-1, 1): q.add(tube(smooth_path([(20, s * 2.8, 2.8), (15.6, s * 4.6, 5.0), (11, s * 5.4, 5.4), (8.2, s * 4.4, 7.0)], R(8, 5)), np.linspace(1.3, 0.1, R(8, 5)), GOLDC, 7), tube([(20.4, s * 3.4, 3.2), (23.4, s * 3.5, 3.8), (26, s * 2.7, 3.2)], [0.5, 0.75, 0.2], JADELT, 5), ball((23.4, s * 3.5, 2.5), (1.0, 0.6, 0.75), lit(1.0, 0.9, 0.5), 8, 5), ball((34.4, s * 1.0, 4.1), 0.5, JADEDK, 6, 4), *[claw([(x, s * w, 1.6), (x + 0.2, s * w * 0.96, 0.4), (x + 0.5, s * w * 0.8, -0.8)], 0.42, BONEC) for x, w in ((27, 2.4), (29.4, 2.3), (31.6, 2.2), (33.6, 1.7))], *[claw([(x, s * w, -3.0), (x + 0.1, s * w, -2.0), (x + 0.4, s * w * 0.9, -1.2)], 0.36, BONEC) for x, w in ((26, 2.3), (28.6, 2.0), (31, 1.5))], claw([(19, s * 3.6, -1), (16.4, s * 5.6, -1.4), (13.6, s * 6.0, -0.6)], 0.8, GOLDC))
    q.add(*[claw([(18.4 + 2.1 * i, 0, 4.0 + 0.35 * min(i, 2) - 0.2 * max(0, i - 2)), (17.4 + 2.1 * i, 0, 5.8 - 0.3 * i), (16 + 2.1 * i, 0, 6.6 - 0.4 * i)], 0.75, JADELT) for i in range(4)]); g = facet(-3.6, 3.8, 2.5, lit(0.38, 0.92, 0.84), lit(0.8, 1.0, 0.96), 6, 0.1, 0.45); return dict(WyvernStaff=q, WyvernGem=g, WyvernFire=flame((0, 0, 0), 6.4, 1.3, EMBER, lit(1.0, 0.9, 0.5)).turn('y', pi / 2))


def sprite():
    q = branch([(-10, 0, 0), (-3, 0.6, 0), (8, -0.6, 0.3), (17, 0.4, 0), (22, 0, 0)], 1.45, r1=1.2, knots=5, seed=2); q.add(ball((-10.4, 0, 0), (2.0, 2.0, 1.9), BARKDK, 9, 6), grip(-4.4, 4.0, 1.75, VINE, LEAFM[2], 5))
    for s in (-1, 1): a = np.linspace(pi, pi * 0.08, R(11, 6)); q.add(tube([(28 + 6.0 * math.cos(v), s * 6.0 * math.sin(v), 0.5 * math.sin(3 * v)) for v in a], np.linspace(1.25, 0.35, len(a)), BARK, 7), vines([(28 + 6.4 * math.cos(v), s * 6.4 * math.sin(v), 0.9 * math.sin(6 * v)) for v in np.linspace(pi, pi * 0.12, 7)], 0.4, 5, 2.8, 2 + s))
    q.add(vines(twine(4, 22, 1.75, 1.8), 0.42, 6, 2.9, 4)); q.add(*[leaf(4.2, 1.4, LEAFM[i % 3], None, 0.25, 0.3).aim((21.4, 0, 0.4), (0.5, math.cos(a) * 1.2, math.sin(a)), UP) for i, a in enumerate(ang(5))])
    for i, a in enumerate((0.9, -0.9, 2.2)):
        f = Part().add(*[leaf(1.5, 0.62, WHITE, None, -0.25, 0.3, 0.1).aim((0, 0, 0), (math.cos(b), math.sin(b), 0.25), UP) for b in ang(5)]); f.add(ball((0, 0, 0.4), (0.5, 0.5, 0.35), GOLDC, 7, 5)); q.add(f.move(28 + 6.2 * math.cos(a), 6.2 * math.sin(a), 1.4))
    c = facet(-3.4, 3.4, 2.4, SAP, SAPHOT, 6, 0.2, 0.5); c.add(ball((0, 0, 0), 1.7, SAPHOT, 8, 6))
    p = ball((0, 0, 0), (1.2, 1.0, 1.0), SAPHOT, 9, 6); p.add(ball((1.2, 0, 0.4), 0.8, SAPHOT, 8, 5), claw([(-0.8, 0, 0), (-2.2, 0, -0.6), (-3.6, 0, -0.2)], 0.6, SAP), *[leaf(l, 0.95, lit(0.80, 1.0, 0.80, 0.75), None, 0.1, 0.0, 0.1).aim((0, s * 0.4, 0.5), (d, s * 1.0, 0.7), UP) for s in (-1, 1) for l, d in ((3.4, 0.1), (2.4, -0.9))]); return dict(SpriteStaff=q, SpriteCore=c, Sprite=p)


def treant():
    P = [(-8, 0, 0), (-4, 1.0, 0), (4, 1.6, 0.3), (10, -0.6, 0), (16, -1.8, 0.2), (23, 0.6, 0), (27, 0.4, 0)]; q = branch(P, 2.2, BARK, 18, 9, 1.4, 6, 3); q.add(ball((-8.4, 0, 0), (2.9, 2.7, 2.5), BARKDK, 10, 7), *[branch([(-7.6, 0, 0), (-9.8, s * 2.2, -0.8), (-11.4, s * 2.6, -2.8)], 0.95, BARKDK, 6, 6, 0.2, 1) for s in (-1, 1)], grip(-3.4, 4.4, 2.3, HIDE, HIDELT, 4).move(0, 1.2, 0.1))
    q.add(*[claw([(x, y, z), (x + 1.2, y * 2.4, z + 1.2), (x + 2.6, y * 3.4, z + 1.0)], 0.75, BONEC) for x, y, z in ((8, -1.6, 0.4), (13, 1.6, 0.6), (18, -1.9, 0.6), (21, 1.8, 0.4))], vines([(5, 2.6, 1.8), (9, 0.8, 2.4), (12, -2.4, 1.6), (16, -3.6, 0.4), (20, -0.8, 2.0), (25, 1.8, 1.2)], 0.45, 6, 3.0, 5))
    for i, a in enumerate(ang(3) + 0.5): c, s = math.cos(a), math.sin(a); q.add(branch([(24.6, 0.5 + 0.8 * c, 0.8 * s), (27.4, 4.0 * c, 3.6 * s), (31, 3.8 * c, 3.4 * s), (33.6, 1.8 * c, 1.6 * s)], 1.0, BARK, 8, 6, 0.25, 2, i))
    q.add(*[leaf(7.0 if i % 2 else 5.4, 2.3, LEAFM[i % 3], VINE, 0.2, 0.2).aim((25, 0.4, 0.4), (0.75, math.cos(a) * 1.1, 0.3 + math.sin(a) * 0.8), UP) for i, a in enumerate(ang(6))], *[ball((x, y, 2.2), (1.3, 1.1, 0.5), hx(0x7aa04a, 0.05), 7, 4) for x, y in ((2, 1.8), (7, 0.6))]); b = facet(-3.0, 4.2, 2.3, SAP, SAPHOT, 7, 0.4, 0.4); b.add(ball((0, 0, 0), 1.9, SAPHOT, 8, 6)); return dict(TreantRod=q, TreantBud=b)


def chalk():
    q = turned([(-5.4, 0.05, GOLDDK), (-5.0, 1.8, GOLDC), (-4.0, 2.2), (-3.2, 1.9, BARKDK), (1.6, 2.1), (2.0, 2.6, GOLDC), (3.0, 3.0), (6.4, 3.3), (6.8, 2.7, CHALK), (15.4, 2.6), (16.8, 2.2), (19.4, 1.1), (20.2, 0.5)], 14); q.add(*[tube([(2.6, 2.95 * math.cos(a), 2.95 * math.sin(a)), (6, 3.6 * math.cos(a), 3.6 * math.sin(a)), (9.6, 2.9 * math.cos(a), 2.9 * math.sin(a))], [0.6, 0.5, 0.2], GOLDC, 5) for a in ang(5)], grip(-3.0, 1.4, 2.1, HIDE, HIDELT, 3))
    q.add(tube(smooth_path(twine(8.6, 15.4, 2.65, 1.25), R(16, 8)), 0.34, on(WISP, 0.4), 4), cabochon((4.6, 0, 3.1), UP, 1.0, WISP, GOLDC, 0.8), streamer([(-5.2, 0, -0.6), (-7.4, 0.8, -3), (-8.4, 0.0, -7)], 1.4, hx(0x4d7fae, 0.1), 5, 0.3)); t = ball((0, 0, 0), 2.1, WISPHOT, 10, 7); t.add(facet(-2.6, 5.4, 1.5, WISP, WISPHOT, 6, 0.6, 0.3), *[tube([(-1, 2.4 * math.cos(a), 2.4 * math.sin(a)), (1.4, 3.0 * math.cos(a + 0.8), 3.0 * math.sin(a + 0.8)), (4.4, 1.6 * math.cos(a + 1.6), 1.6 * math.sin(a + 1.6))], [0.1, 0.45, 0.05], WISP, 4) for a in ang(3)]); m = facet(-1.3, 1.3, 0.8, WISPHOT, WISP, 4, 0.1, 0.5); return dict(SpiritChalk=q, ChalkTip=t, SpiritMote=m)


def whistle():
    q = turned([(-4.4, 0.05, GOLDC), (-4.2, 1.5), (-3.2, 1.7), (-3.0, 1.45, BONEC), (4, 1.6), (11, 1.9)], 12); q.add(*[turned([(x - 0.5, r, GOLDC), (x - 0.3, r + 0.42), (x + 0.3, r + 0.42), (x + 0.5, r)], 12) for x, r in ((-0.4, 1.5), (4.6, 1.62), (9.4, 1.85))], *[turned([(-0.1, 0.62, VOID), (0.1, 0.62)], 8).turn('y', -pi / 2).move(x, 0, 1.62) for x in (2.0, 7.0)], tube([(1.2, -1.2, 1.0), (3.4, -1.5, 0.5), (8.6, -1.6, 0.7)], 0.2, on(BARKDK, 0.4), 4))
    # the wolf's head, its muzzle the bell
    h = ball((13.4, 0, 0.6), (3.4, 3.2, 2.9), WOLF, 14, 9); h.add(ball((17.4, 0, -0.1), (3.6, 1.7, 1.45), hx(0xc8ced6, 0.2), 12, 7), ball((20.6, 0, 0.5), (0.8, 0.9, 0.7), INK, 7, 5), tube([(16, 0, -1.7), (19.6, 0, -1.9)], [1.2, 0.8], hx(0x7c8590, 0.2), 7), *[claw([(12.4, s * 1.8, 2.4), (11.6, s * 2.8, 5.0), (11.2, s * 2.6, 7.0)], 1.35, WOLF) for s in (-1, 1)], *[ball((15.6, s * 1.9, 1.5), (0.7, 0.45, 0.5), lit(1.0, 0.85, 0.4), 7, 5) for s in (-1, 1)], *[claw([(18.6, s * 1.2, -0.7), (18.8, s * 1.2, -1.5), (19.0, s * 1.0, -2.3)], 0.34, BONEC) for s in (-1, 1)])
    for i, a in enumerate(ang(11)): h.add(claw([(12.6, 2.7 * math.cos(a), 0.4 + 2.5 * math.sin(a)), (10.6, 3.9 * math.cos(a), 0.4 + 3.6 * math.sin(a)), (8.0, 4.2 * math.cos(a), 0.2 + 3.8 * math.sin(a))], 1.15, (WOLF, hx(0x7c8590, 0.1), hx(0xc8ced6, 0.1))[i % 3]))
    q.add(h, tube(smooth_path([(-4, 0, -0.8), (-6.4, 2.4, -3), (-5.6, 4.6, -5.6)], R(8, 5)), 0.32, HIDE, 4), ball((-5.6, 4.6, -6.0), 0.9, hx(0xb8322e, 0.4), 8, 5), claw([(-5.6, 4.6, -6.6), (-5.8, 4.8, -8.8), (-5.0, 4.8, -10.8)], 0.8, BONEC), leaf(6.4, 1.1, hx(0xd9dee6, 0.1), BARKDK, 0.2, 0.2).aim((-5.6, 5.0, -6.2), (-0.5, 0.4, -1), X), leaf(5.4, 0.95, hx(0xb8463a, 0.1), BARKDK, 0.2, 0.2).aim((-5.8, 4.0, -6.2), (-0.9, -0.2, -1), X)); return q


def wisp_lantern():
    q = branch([(-9, 0, 0), (-2, 0.4, 0), (6, -0.4, 0.4), (12, 0, 2.4), (16, 0, 3.6), (18.4, 0, 2.2)], 1.35, r1=0.8, knots=4); q.add(grip(-4.4, 3.6, 1.65, HIDE, HIDELT, 5), ball((-9.2, 0, 0), 1.9, BARKDK, 9, 6), hoop((15, 0, 2.0), (0, 1, 0), 0.9, 0.3, IRONLT, 10, 4), hoop((15, 0, 0.6), X, 0.9, 0.3, IRONLT, 10, 4))
    f = turned([(-14.6, 0.05, IRONLT), (-14.0, 1.0), (-13.4, 3.4, IRONB), (-12.6, 4.8), (-11.8, 4.8), (-11.7, 0.2)], 8).turn('y', -pi / 2); f.add(turned([(-4.0, 0.2, IRONB), (-3.9, 5.2), (-3.2, 5.6), (-1.6, 2.6, IRONLT), (-0.6, 1.4), (0.2, 0.7), (0.3, 0.05)], 8).turn('y', -pi / 2), *[tube([(4.2 * math.cos(a), 4.2 * math.sin(a), -12), (4.7 * math.cos(a), 4.7 * math.sin(a), -8), (4.4 * math.cos(a), 4.4 * math.sin(a), -3.8)], 0.42, IRONLT, 5, up=X) for a in ang(8)], hoop((0, 0, -8), UP, 4.7, 0.3, IRONLT, 24, 4), *[claw([(4.6 * math.cos(a), 4.6 * math.sin(a), -3.4), (6.2 * math.cos(a), 6.2 * math.sin(a), -2.8), (6.8 * math.cos(a), 6.8 * math.sin(a), -1.2)], 0.5, IRONLT) for a in ang(4) + pi / 4])
    q.add(f.move(15, 0, 0.4), vines(twine(3, 13, 1.7, 1.2), 0.38, 4, 2.4, 3)); g = flame((0, 0, -3.2), 7.0, 2.6, WISP, WISPHOT); w = flame((0, 0, 0), 4.2, 1.5, WISP, WISPHOT).turn('y', -1.3); w.add(*[ball((0.9, s * 0.55, 0.9), 0.28, INK, 5, 4) for s in (-1, 1)]); return dict(WispLantern=q, WispFlame=g, Wisp=w)


def bee():
    q = turned([(-2.6, 0.03, BEEDK), (-2.0, 0.5), (-1.7, 0.8, HONEY), (-1.1, 1.05), (-1.0, 1.05, BEEDK), (-0.5, 1.1), (-0.4, 1.1, HONEY), (0.2, 1.0), (0.4, 0.8, BEEDK), (0.8, 0.7)], 9); q.add(ball((1.2, 0, 0.1), 0.95, FURLT, 8, 5), ball((2.2, 0, 0), 0.7, BEEDK, 7, 5), *[leaf(2.8, 0.8, WINGM, None, 0.05, 0.0, 0.05).aim((0.9, s * 0.4, 0.8), (d, s * 1.0, 0.55), UP) for s in (-1, 1) for d in (0.1, -0.8)], *[tube([(2.6, s * 0.3, 0.3), (3.4, s * 0.7, 0.8)], 0.1, BEEDK, 3) for s in (-1, 1)]); return q


def hive():
    q = branch([(-8, 0, 0), (-2, 0.3, 0), (5, -0.4, 0.6), (10, 0, 2.6), (13.4, 0, 3.0), (15, 0, 1.2)], 1.3, r1=0.75, knots=4, seed=4); q.add(grip(-4.4, 3.4, 1.6, HIDE, HIDELT, 5), turned([(-9.8, 0.05, GOLDDK), (-9.4, 1.6, GOLDC), (-8.4, 2.0), (-7.6, 1.4)], 11)); h = Part()
    for z, r in ((-4.2, 1.9), (-5.8, 3.2), (-7.6, 4.1), (-9.6, 4.4), (-11.6, 3.9), (-13.2, 2.8)): h.add(hoop((0, 0, z), UP, r * 0.8, 1.15, hx(0xd9a040, 0.25) if int(z * 5) % 2 else hx(0xbf8230, 0.25), 22, 7))
    h.add(ball((0, 0, -9), (3.4, 3.4, 4.6), HONEYDK, 12, 8), ball((3.7, 0, -9.4), (1.0, 1.5, 1.3), on(HONEYG, 0.4), 9, 6), hoop((4.2, 0, -9.4), X, 1.5, 0.35, GOLDC, 14, 4), hoop((0, 0, -3.0), UP, 2.0, 0.5, GOLDC, 16, 5), hoop((0, 0, -14.0), UP, 2.0, 0.5, GOLDC, 16, 5), *[tube([(1.9 * math.cos(a), 1.9 * math.sin(a), -3), (0.4 * math.cos(a), 0.4 * math.sin(a), 0.8)], 0.24, GOLDC, 4, up=X) for a in ang(3)], *[tube([(2.2 * math.cos(a), 2.2 * math.sin(a), -3), (4.9 * math.cos(a), 4.9 * math.sin(a), -8.8), (2.2 * math.cos(a), 2.2 * math.sin(a), -14)], 0.36, GOLDC, 5, up=X) for a in ang(4) + pi / 4], facet(0, 3.4, 1.0, HONEY, HONEYG, 5, 0.7, 0.3, (0, 0, -14.2), (0, 0, -1)))
    q.add(h.move(15, 0, 0)); d = turned([(-1.4, 0.05, HONEYG), (-0.8, 0.7), (0, 0.85), (1.2, 0.4), (2.2, 0.03)], 7)
    s = branch([(-8, 0, 0), (-1, 0.3, 0), (7, -0.3, 0), (14, 0, 0)], 1.35, WOODLT, r1=1.2, knots=3, seed=2); s.add(ball((-8.4, 0, 0), 2.0, WOODDK, 10, 7), grip(-4.4, 3.6, 1.65, HIDE, HIDELT, 5), turned([(11.4, 1.3, GOLDDK), (11.8, 2.0, GOLDC), (13.0, 2.0), (13.4, 1.4)], 12), turned([(13.4, 1.2, HONEYDK)] + [p for x, r in ((14.4, 2.9), (16.4, 4.2), (18.4, 5.0), (20.4, 5.0), (22.4, 4.2), (24.4, 2.9)) for p in ((x - 0.7, r * 0.62, HONEYDK), (x - 0.6, r, WOODLT), (x + 0.6, r), (x + 0.7, r * 0.62, HONEYDK))] + [(25.6, 1.0, WOODDK), (26.2, 0.05)], 16))
    g = Part().add(*[tube(smooth_path([(15.4 + 1.9 * i, r * math.cos(a), r * math.sin(a)), (16 + 1.9 * i, (r + 0.5) * math.cos(a + 0.5), (r + 0.5) * math.sin(a + 0.5)), (15.6 + 1.9 * i, r * math.cos(a + 1.1), r * math.sin(a + 1.1))], R(7, 4)), [0.4] + [0.95] * (R(7, 4) - 2) + [0.4], HONEY, 6) for i, (r, a) in enumerate(((3.6, 0.6), (4.7, 1.4), (5.0, 0.2), (4.7, 2.0), (3.6, 1.0)))], *[turned([(-3.6, 0.8, HONEY), (-2.0, 0.4), (0, 0.8)], 7).turn('y', -pi / 2).move(x, y, -4.0) for x, y in ((18, 1.0), (21, -0.8))]); g.add(ball((19.4, 0.6, 4.5), (3.4, 2.4, 1.0), HONEY, 11, 6)); return dict(HiveCenser=q, HoneyDrop=d, HoneybeeStaff=s, StaffHoney=g, Bee=bee())


def imp():
    q = branch([(-8, 0, 0), (-1, 0.4, 0), (7, -0.4, 0), (15, 0, 0)], 1.4, hx(0x5e2a26, 0.2), r1=1.3, knots=4, seed=5); q.add(claw([(-7.4, 0, 0), (-10, 0.6, -0.6), (-12.6, 0, 0.6)], 1.5, IMPDK), grip(-4.4, 3.6, 1.7, INK, HIDE, 5), *[turned([(x - 0.6, 1.5, IRONB), (x - 0.4, 2.1), (x + 0.4, 2.1), (x + 0.6, 1.5)], 10) for x in (5, 12.6)], *[claw([(x, 1.3 * y, 1.3 * z), (x + 0.8, 2.6 * y, 2.6 * z), (x + 2.4, 3.0 * y, 3.0 * z)], 0.6, IMPDK) for x, y, z in ((6.8, 1, 0.3), (8.6, -1, 0.4), (10.4, 0.6, 0.9))])
    q.add(ball((18.6, 0, 0.6), (4.4, 4.0, 3.9), IMPRED, 16, 10), ball((22.0, 0, -0.6), (2.0, 2.6, 1.9), IMPRED, 12, 8), ball((23.8, 0, 0.6), (0.9, 0.8, 0.9), IMPLT, 8, 5), surf([[(23.5, -2.0, -0.7), (24.1, 0, -1.0), (23.5, 2.0, -0.7)], [(23.4, -1.6, -1.6), (24.0, 0, -2.2), (23.4, 1.6, -1.6)]], VOID, 0.3, VOID, mid=(18, 0, -1), walls='bs'))
    for s in (-1, 1): q.add(tube(smooth_path([(18.6, s * 2.4, 3.2), (17.8, s * 5.0, 5.8), (19.8, s * 6.0, 9.0), (22.4, s * 4.4, 10.4)], R(9, 5)), np.linspace(1.35, 0.1, R(9, 5)), hx(0x2c1a1e, 0.6), 8), claw([(17.4, s * 3.4, 0.8), (15.6, s * 6.6, 2.2), (12.8, s * 9.2, 2.6)], 1.5, IMPRED), claw([(17.6, s * 3.6, 1.0), (16.0, s * 6.0, 2.4), (14.2, s * 8.0, 2.7)], 0.9, IMPLT), tube([(20.8, s * 0.7, 2.6), (22.2, s * 2.0, 3.2), (21.4, s * 3.4, 3.4)], [0.5, 0.8, 0.3], IMPDK, 6), ball((22.0, s * 1.75, 1.7), (0.8, 0.85, 0.65), lit(1.0, 0.9, 0.35), 8, 5), *[claw([(23.9, s * y, -0.8), (24.2, s * y, -1.5), (24.2, s * y, -2.1)], 0.3, BONEC) for y in (0.5, 1.3)])
    q.add(claw([(22.4, 0, -2.2), (22.8, 0, -4.0), (21.4, 0, -5.2)], 0.9, IMPDK)); f = flame((0, 0, 0), 4.6, 1.5, EMBER, lit(1.0, 0.9, 0.5)); return dict(ImpCaller=q, ImpFlame=f)


def bear():
    p = ball((0, 0, 0), (5.2, 5.4, 4.4), FUR, 16, 10); p.add(turned([(-7.0, 3.6, HIDE), (-6.6, 4.4), (-3.6, 4.6), (-3.2, 4.0)], 14), *[hoop((x, 0, 0), X, 4.6, 0.36, HIDELT, 18, 4) for x in (-6.2, -4.2)], *[ball((4.2, y, 1.0), (2.1, 1.5, 2.0), FURLT, 9, 6) for y in (-3.2, 0, 3.2)])
    for i, a in enumerate(ang(R(15, 8))): p.add(claw([(-2.6, 4.0 * math.cos(a), 3.6 * math.sin(a)), (-4.8, 6.0 * math.cos(a), 5.4 * math.sin(a)), (-7.8, 6.4 * math.cos(a), 5.6 * math.sin(a))], 1.6, (FUR, FURDK, FURLT)[i % 3]))
    p.add(*[claw([(2.0 - i, 1.8 * s, 3.8), (0.2 - i, 2.2 * s, 5.0), (-2.6 - i, 2.0 * s, 4.8)], 1.3, (FURDK, FUR)[i % 2]) for i in range(2) for s in (-1, 1)]); c = claw([(-0.6, 0, 0.2), (4, 0, 1.6), (8, 0, 1.0), (10.4, 0, -0.8)], 1.6, BONEC, n=9, steps=9); c.add(turned([(-0.9, 1.4, FURDK), (-0.4, 2.0), (0.8, 1.9), (1.4, 1.5)], 10))
    m = ball((0, 0, 0), (3.4, 5.4, 5.2), FUR, 16, 10); m.add(ball((-3.2, 0, -1.2), (2.6, 2.7, 2.2), FURLT, 12, 8), ball((-5.4, 0, -0.4), (0.8, 1.2, 0.8), INK, 8, 5), *[ball((0.6, s * 4.4, 4.2), (1.3, 1.9, 1.9), FURDK, 10, 6) for s in (-1, 1)], *[ball((-0.4, s * 4.4, 4.2), (0.9, 1.1, 1.1), FURLT, 8, 5) for s in (-1, 1)], *[ball((-3.0, s * 2.3, 1.2), (0.6, 0.7, 0.7), AMBERL, 7, 5) for s in (-1, 1)], *[claw([(-4.6, s * 1.2, -2.2), (-5.2, s * 1.3, -3.4), (-4.8, s * 1.2, -4.8)], 0.55, BONEC) for s in (-1, 1)], hoop((1.2, 0, 0), X, 5.9, 0.7, WOODDK, 24, 6), *[stud((0.4, 5.9 * math.cos(a), 5.9 * math.sin(a)), (-1, 0, 0), 0.6, GOLDC, 0.4) for a in ang(8)])
    return dict(BearPaw=p, BearClaw=c, BearMask=m)


def parts(): return dict(WolfWhistle=whistle(), **golem(), **femur(), **wyvern(), **sprite(), **treant(), **chalk(), **wisp_lantern(), **hive(), **imp(), **bear())

"""The Hemomancer's weapons (weapons.py): blood that has set hard, veins, bone and black iron. What beats or glows takes its live colour in the
game. Frame: weapon_kit.py."""
from weapon_kit import *

BLOOD = hx(0xa3142a, 1.0); BLOODLT = hx(0xdb3a50, 1.0); BLOODDK = hx(0x4c0816, 0.8); BLOODG = lit(1.0, 0.30, 0.36); BLOODHOT = lit(1.0, 0.66, 0.66); FLESH = hx(0x8a2434, 0.45); FLESHLT = hx(0xc2525c, 0.45); FLESHDK = hx(0x57131f, 0.4)
VEIN = hx(0x5b1a4a, 0.6); BONEC = hx(0xe9dec6, 0.35); BONES = hx(0xb8a888, 0.25); IRONB = hx(0x3c3a46, 0.85); IRONLT = hx(0x7d7888, 0.95); HIDE = hx(0x2e0d14, 0.25); HIDELT = hx(0x6a2430, 0.3); GREEN = lit(0.42, 1.0, 0.60); GLASSB = hx(0xf0d8da, 1.0)
X = (1, 0, 0); UP = (0, 0, 1)


def veins(paths, r=0.3, m=VEIN, n=9): return Part().add(*[tube(smooth_path(p, R(n, 5)), np.linspace(r, r * 0.45, R(n, 5)), m, 5) for p in paths])
def drop(l, r, m, lt=None):
    q = turned([(-r, 0.05, m), (-0.75 * r, 0.66 * r), (0, r), (0.35 * l, 0.72 * r), (0.72 * l, 0.26 * r), (l, 0.03)], 9)
    if lt is not None: q.add(ball((-0.1 * r, -0.35 * r, 0.62 * r), (0.34 * r, 0.24 * r, 0.24 * r), lt, 7, 5))
    return q


def lash():
    g = grip(-5.2, 5.4, 1.75, HIDE, HIDELT, 6); g.add(turned([(-8.6, 0.05, IRONLT), (-8.2, 1.2), (-7.0, 2.1), (-5.8, 2.2), (-5.0, 1.8)], 12), turned([(5.0, 1.8, IRONLT), (5.4, 2.5), (6.6, 2.7), (7.6, 2.2, BONEC), (9.0, 1.7), (9.6, 1.2)], 12))
    g.add(*[claw([(6.0, 2.2 * math.cos(a), 2.2 * math.sin(a)), (8.6, 3.6 * math.cos(a), 3.6 * math.sin(a)), (11.4, 2.2 * math.cos(a), 2.2 * math.sin(a))], 0.7, BONEC) for a in ang(4) + pi / 4], cabochon((-7.0, 0, 2.1), UP, 0.9, BLOODG, IRONLT, 1.0))
    # a joint of the whip, 10 long: two strands set round each other, a barb of bone
    t = np.linspace(-0.6, 10.6, R(9, 5)); l = Part(); l.add(*[tube([(x, 0.62 * math.cos(x * 0.63 + p), 0.62 * math.sin(x * 0.63 + p)) for x in t], 1.05, m, 6) for p, m in ((0, BLOOD), (pi, BLOODDK))]); l.add(tube([(x, 0, 1.25 + 0.2 * math.sin(x)) for x in t[1:-1]], 0.3, on(BLOODG, 0.4), 4))
    l.add(*[claw([(5.0, s * 0.9, 0.2), (4.2, s * 2.4, 0.5), (2.6, s * 3.4, 0.4)], 0.6, BONEC) for s in (-1, 1)])
    e = claw([(-1, 0, 0), (5, 1.0, 0.2), (12, -0.6, 0)], 1.35, BLOODLT); e.add(*[claw([(2.4, s * 0.8, 0), (1.4, s * 2.8, 0.2), (-1.4, s * 3.8, 0)], 0.75, BONEC) for s in (-1, 1)]); return dict(LashGrip=g, LashLink=l, LashTip=e)


def heart():
    g = grip(-3.0, 6.0, 1.7, HIDE, HIDELT, 5); g.add(turned([(-5.4, 0.05, IRONLT), (-5.0, 1.6), (-3.8, 2.3), (-3.0, 1.8)], 12), turned([(5.8, 1.8, IRONB), (6.2, 2.4), (7.2, 2.4), (7.6, 1.4)], 12), hoop((9.4, 0, 0), (0, 1, 0), 1.9, 0.55, IRONLT, 14, 5), cabochon((-4.2, 0, 2.1), UP, 0.8, BLOODG, IRONLT, 1.0))
    # a link of the chain, 9 long: a knot of vein in an iron eye
    k = tube([(-0.4, 0, 0), (2, 0.7, 0.2), (4.5, 0, 0.3), (7, -0.7, 0.2), (9.4, 0, 0)], [0.8, 1.25, 1.0, 1.25, 0.8], FLESHDK, 7); k.add(tube([(0, 0.4, 0.8), (3, -0.3, 1.2), (6, 0.5, 1.2), (9, 0, 0.7)], 0.32, BLOODLT, 4), hoop((0, 0, 0), X, 1.35, 0.42, IRONLT, 10, 4))
    # the heart, 12 to its point: the lobes behind, its vessels, the arteries over it
    k2 = R(14, 8); u = np.linspace(0, 1, k2); prof = [(-8.4, 0.6), (-7.8, 4.6), (-6.0, 7.6), (-3.0, 9.2), (1.0, 8.6), (5.0, 6.4), (8.6, 3.8), (11.2, 1.7), (12.2, 0.3)]; xs = np.array([p[0] for p in prof]); rs = np.array([p[1] for p in prof]); rows = []
    for v in u:
        i = v * (len(prof) - 1); x = np.interp(i, range(len(prof)), xs); r = np.interp(i, range(len(prof)), rs); n = R(20, 9); th = ang(n); back = ss(2, -7, x)
        rows.append(np.array([(x - 2.4 * back * (abs(math.cos(a)) ** 1.6) * (r / 9), r * math.cos(a) * 1.02 + 0.8 * ss(0, 12, x), r * math.sin(a) * 0.82 * (1 - 0.24 * back * math.exp(-(math.cos(a) / 0.24) ** 2))) for a in th]))
    h = solid_out(skin(rows, BLOOD)); h.mod(('SMOOTH', dict(factor=0.4, iterations=1)));
    h.add(tube(smooth_path([(-5.6, 2.2, 1.0), (-9.6, 2.6, 2.4), (-12.4, 0.4, 2.8), (-12.8, -2.4, 1.4)], R(9, 6)), [2.4] * R(9, 6), FLESHLT, 10), tube([(-6, -3.0, 1.0), (-10.4, -4.0, 1.8), (-12.6, -5.4, 2.0)], [1.9, 1.6, 1.7], hx(0x5a2a66, 0.6), 9), tube([(-5.6, 0.2, 2.2), (-9.0, -0.6, 4.6), (-11.0, -0.2, 6.0)], [1.4, 1.2, 1.3], FLESHLT, 8))
    h.add(hoop((-12.9, -2.8, 1.1), (0, 1, 0.5), 1.9, 0.45, BLOODDK, 12, 4), hoop((-14.0, 0, 0), (0, 0, 1), 2.4, 0.7, IRONLT, 14, 5), tube([(-12.0, 0, 0), (-7.4, 0, 0)], 0.9, IRONB, 6))
    z = lambda x, y: 0.82 * math.sqrt(max(0.0, np.interp(x, xs, rs) ** 2 - (y - 0.8 * ss(0, 12, x)) ** 2)) + 0.12
    for s in (1, -1):
        P = lambda pts: [(x, y, s * z(x, y)) for x, y in pts]
        h.add(veins([P([(-6, 0.3), (-3, 0.0), (1, 0.8), (5, 0.6), (9, 1.1)]), P([(-3, 0), (-1, 2.6), (2, 4.6), (5, 5.0)]), P([(1, 0.8), (3, -1.6), (5.4, -3.2)]), P([(-4, 0), (-3, -3.0), (-1, -5.6)]), P([(3, 0.8), (5.6, 2.6), (8, 2.6)])], 0.5, VEIN), veins([P([(-5, 1.0), (-2, 1.0), (2, 1.6), (6, 1.4)]), P([(-2, 1.0), (0.4, 4.2), (3.4, 6.2)]), P([(0, -1.0), (3.4, -3.6), (6.4, -3.4)])], 0.42, BLOODLT))
        h.add(ball((-3.0, 4.4, s * 5.4), (2.2, 1.6, 0.8), BLOODLT, 9, 6))
    c = Part().add(*[tube(p, r, on(BLOODG, 0.6), 4) for p, r in (([(-4, -1.2, z(-4, -1.2) + 0.2), (0, -0.6, z(0, -0.6) + 0.2), (4, 0.0, z(4, 0) + 0.2), (8, 0.6, z(8, 0.6) + 0.2)], 0.42), ([(0, -0.6, z(0, -0.6) + 0.2), (1.6, -3.6, z(1.6, -3.6) + 0.2), (4, -5.0, z(4, -5) + 0.2)], 0.34), ([(-1.6, -0.8, z(-1.6, -0.8) + 0.2), (-2.4, -4.0, z(-2.4, -4) + 0.2), (-1.0, -6.6, z(-1, -6.6) + 0.2)], 0.34), ([(4, 0, z(4, 0) + 0.2), (5.4, 3.0, z(5.4, 3) + 0.2), (7.4, 3.4, z(7.4, 3.4) + 0.2)], 0.3))])
    return dict(HeartGrip=g, VeinLink=k, Heart=h, HeartGlow=c)


def gore_mortar():
    q = grip(-5.4, 3.0, 1.8, HIDE, HIDELT, 5); q.add(turned([(-7.4, 0.05, BONEC), (-7.0, 1.4), (-6.0, 2.0), (-5.2, 1.7)], 10), turned([(2.4, 1.8, IRONB), (3.2, 3.6), (4.0, 5.4, FLESHDK), (7.0, 6.6, FLESH), (11.0, 6.4), (15.0, 5.6), (17.4, 5.8, BONEC), (18.8, 6.6), (20.0, 6.4), (20.0, 5.0, FLESHDK), (16.0, 4.0, VOID), (13, 0.05)], 18, cap1=False))
    for a in ang(7) + 0.3: q.add(claw([(4.0, 5.0 * math.cos(a), 5.0 * math.sin(a)), (9.0, 7.6 * math.cos(a), 7.6 * math.sin(a)), (15.0, 6.8 * math.cos(a), 6.8 * math.sin(a)), (21.6, 7.6 * math.cos(a), 7.6 * math.sin(a)), (24.4, 6.2 * math.cos(a), 6.2 * math.sin(a))], 1.0, BONEC))
    q.add(tube([(8.0, 6.7 * math.cos(a), 6.7 * math.sin(a)) for a in ang(R(20, 10))], 0.5, BLOODLT, 5, closed=True, up=X), *[ball((x, 6.2 * math.cos(a), 6.2 * math.sin(a)), (1.4, 1.1, 1.1), FLESHLT, 8, 5) for x, a in ((6.4, 1.1), (10.4, 2.3), (12.4, 0.7), (9.0, 4.0), (13.4, 5.4))], hoop((3.6, 0, 0), X, 4.4, 0.6, IRONLT, 18, 5))
    q.add(skull(BONEC, hx(0x2a0a10), BLOODG, 0.0, 0.46, 0.10).turn('y', -0.2).move(6.0, 0, 7.6)); c = ball((0, 0, 0), (3.9, 4.1, 4.1), BLOOD, 12, 8); c.add(*[ball((1.4 * math.cos(i * 2.1) + 1.2, 2.9 * math.cos(i * 1.7), 2.9 * math.sin(i * 1.7)), 1.5 + 0.3 * (i % 2), BLOODLT if i % 2 else FLESHDK, 8, 5) for i in range(6)], ball((3.0, 0, 0.8), (1.1, 1.5, 1.2), BLOODG, 8, 5)); return dict(GoreMortar=q, GoreClot=c)


def leech():
    m = ball((1.6, 0, 0), (4.2, 3.9, 3.4), FLESHDK, 14, 9); m.add(hoop((4.2, 0, 0), X, 3.1, 0.9, FLESH, 18, 6), hoop((5.0, 0, 0), X, 2.2, 0.6, BLOODLT, 16, 5), veins([[(-2, 0.5, 1.8), (0.4, 1.6, 3.0), (3, 0.8, 3.3)], [(-2, -1.0, 1.6), (0.8, -1.8, 2.8), (3.2, -2.4, 2.2)]], 0.4, BLOODLT), *[claw([(4.8, 3.0 * math.cos(a), 3.0 * math.sin(a)), (6.6, 2.6 * math.cos(a), 2.6 * math.sin(a)), (7.4, 1.4 * math.cos(a), 1.4 * math.sin(a))], 0.5, BONEC) for a in ang(8)])
    s = turned([(-0.5, 0.9, BLOOD), (0.6, 1.25), (1.6, 1.0, BLOODDK), (2.2, 1.0, BLOOD), (3.2, 1.25), (4.4, 0.85), (5.4, 0.8)], 8); s.add(*[ball((x, 0, -0.95), (0.5, 0.45, 0.3), FLESHLT, 6, 4) for x in (0.8, 2.6, 4.2)], tube([(-0.4, 0, 1.1), (2.4, 0, 1.25), (5.2, 0, 0.9)], 0.24, on(BLOODG, 0.4), 4))
    h = turned([(-0.4, 0.8, BLOOD), (1.2, 1.4), (2.8, 2.0), (4.0, 1.9), (4.2, 1.2, BLOODG), (3.0, 0.05)], 10, cap1=False); h.add(*[claw([(3.8, 1.7 * math.cos(a), 1.7 * math.sin(a)), (5.2, 1.5 * math.cos(a), 1.5 * math.sin(a)), (5.8, 0.7 * math.cos(a), 0.7 * math.sin(a))], 0.36, BONEC) for a in ang(5)]); return dict(LeechMaw=m, LeechSeg=s, LeechHead=h)


def syringe():
    q = turned([(-1.4, 1.2, IRONLT), (-0.8, 3.6), (0.2, 3.6), (0.6, 2.9), (1.0, 2.6, GLASSB), (1.6, 2.6), (1.7, 2.5, BLOOD), (12.6, 2.5), (12.7, 2.6, GLASSB), (15.0, 2.6), (15.2, 3.0, IRONLT), (16.2, 3.0), (17.0, 1.6), (19.0, 1.2), (19.4, 0.62, STEEL), (27.0, 0.42), (28.6, 0.03)], 16)
    q.add(turned([(-8.4, 0.05, IRONLT), (-8.2, 2.4), (-7.4, 2.4), (-7.2, 0.7, STEEL), (-1.0, 0.7)], 12), *[hoop((-0.4, s * 5.0, 0), UP, 1.9, 0.5, IRONLT, 14, 5) for s in (-1, 1)], *[tube([(1.0, 2.75 * math.cos(a), 2.75 * math.sin(a)), (15.4, 2.75 * math.cos(a), 2.75 * math.sin(a))], 0.36, IRONLT, 5) for a in ang(3) + 0.52], *[box((x, -1.0, 2.32), (0.12, 0.7 if i % 2 else 1.1, 0.1), on(INK, 0.5)) for i, x in enumerate(np.arange(3, 13, 1.6))])
    q.add(*[box((8.4, 0.9, 2.55), h, on(GREEN, 0.8)) for h in ((1.4, 0.42, 0.14), (0.42, 1.4, 0.14))], tube(smooth_path([(16, 0, 2.6), (12, 1.0, 5.8), (4, 1.4, 6.2), (0, 1.0, 3.4)], R(12, 6)), 0.55, BLOODLT, 6), turned([(-0.6, 1.3, IRONLT), (0.6, 1.3)], 10, (0, 1.0, 3.4))); return dict(Transfuser=q)


def orbs():
    o = ball((0, 0, 0), 6.2, BLOOD, 20, 13); o.add(swirl(6.5, 0.8, BLOODLT, 0.75, 0.3, 4.4, tilt=0.5), swirl(6.5, 0.7, BLOODDK, 0.85, 2.4, -4.0, tilt=-0.4), swirl(6.6, 0.55, on(BLOODG, 0.4), 0.42, 4.2, 3.4, tilt=0.9), ball((-1.6, -2.6, 5.0), (1.9, 1.3, 0.7), BLOODHOT, 9, 6))
    o.add(*[drop(3.8, 1.2, BLOODLT).aim((5.6 * math.cos(a), 5.6 * math.sin(a), 1.0 * math.sin(a * 2)), (math.cos(a + 1.1), math.sin(a + 1.1), 0.2)) for a in ang(5)]); d = drop(4.4, 1.5, BLOOD, BLOODHOT)
    k = Part(); k.add(*[claw([(-3.4, s * 1.6, 0), (0.6, s * 9.4, 0.8), (8.6, s * 9.4, 1.0), (15.4, s * 3.0, 0.2)], 1.7, BONEC, n=8, steps=9) for s in (-1, 1)], *[claw([(x, s * y, 0.4), (x - 0.4, s * (y + 2.0), 1.4), (x - 2.4, s * (y + 3.2), 2.0)], 0.75, BONES) for s in (-1, 1) for x, y in ((0.6, 7.8), (6.0, 9.0), (10.6, 7.0))], ball((-3.4, 0, 0), (2.4, 2.6, 2.0), FLESHDK, 10, 7), tube([(-9, 0, 0), (-6, 0.6, 0.4), (-3, 0, 0)], [0.6, 1.0, 1.3], BLOOD, 7))
    k.add(*[tube(smooth_path([(-2.6, s * 1.4, 0.4), (1.2, s * 5.2, 1.8), (4.4, s * 3.0, 1.0)], R(8, 5)), np.linspace(0.6, 0.3, R(8, 5)), BLOODLT, 5) for s in (-1, 1)]); c = ball((0, 0, 0), (3.7, 3.3, 3.2), BLOOD, 14, 9); c.add(veins([[(-3, 0.3, 1.6), (0, 0.5, 3.35), (3, -0.4, 1.9)], [(0, 0.5, 3.35), (0.8, 2.3, 2.4), (0.4, 3.3, 0.6)], [(-1, 0.4, 3.2), (-1.0, -1.9, 2.7), (0.4, -3.2, 0.9)]], 0.42, on(BLOODG, 0.4)), ball((-1.0, -1.3, 2.7), (0.9, 0.7, 0.4), BLOODHOT, 7, 5))
    w = facet(-3.6, 3.6, 2.6, BLOODDK, BLOOD, 7, 0.4, 0.5); w.add(*[facet(0.6, 4.6, 1.0, BLOOD, BLOODLT, 5, 0.8, 0.4, (0, 0, 0), (math.cos(a), math.sin(a), 0.5 * (-1) ** i)) for i, a in enumerate(ang(6))], ball((0, 0, 0.6), 1.9, BLOODG, 9, 6)); n = facet(-5.0, 5.2, 1.0, BLOOD, BLOODLT, 5, 0.15, 0.4); n.add(tube([(-3.6, 0, 0.75), (3.4, 0, 0.5)], [0.16, 0.1], on(BLOODG, 0.6), 4))
    v = ball((0, 0, 0), 3.0, VOID, 14, 9); v.add(hoop((0, 0, 0), UP, 4.0, 0.7, BLOOD, 24, 6), hoop((0, 0, 0), (0.6, 0, 0.8), 4.9, 0.34, BLOODG, 24, 4), *[claw([(6.6 * math.cos(a), 6.6 * math.sin(a), 0), (5.4 * math.cos(a + 0.3), 5.4 * math.sin(a + 0.3), 0.3), (4.0 * math.cos(a + 0.8), 4.0 * math.sin(a + 0.8), 0)], 0.9, BLOODLT) for a in ang(6)])
    r = Part().add(*[tube([(10 * math.cos(a + u), 10 * math.sin(a + u), 0) for u in np.linspace(0, 0.9, R(7, 4))], np.linspace(0.75, 0.1, R(7, 4)), BLOODG, 5) for a in ang(5)]); return dict(BloodOrb=o, BloodDrop=d, TetherClaw=k, TetherCore=c, SwarmCore=w, SwarmNeedle=n, ImplodeCore=v, ImplodeRing=r)


def brawler():
    p = ball((3.4, 0, 0), (4.6, 4.7, 2.5), BLOOD, 16, 9); p.add(turned([(-3.6, 2.6, BLOODDK), (-3.0, 3.6), (-0.6, 3.5), (0.4, 3.0)], 14, flat=0.86), hoop((-2.2, 0, 0), X, 3.7, 0.5, IRONLT, 18, 5), veins([[(-2, 0.5, 3.0), (2, 1.0, 2.7), (6.4, 2.6, 1.6)], [(0, 0.2, 2.9), (3, -1.2, 2.6), (6.6, -2.2, 1.6)]], 0.5, BLOODLT), tube([(1.2, -2.4, 2.3), (3.6, 0.0, 2.75), (5.8, 2.4, 2.0)], [0.2, 0.8, 0.2], BLOODG, 5), *[ball((6.6, y, 0.8), (1.5, 1.05, 1.3), FLESHLT, 8, 5) for y in (-3.0, -1.0, 1.0, 3.0)])
    f = Part().add(tube([(-0.6, 0, 0.2), (2.0, 0, 0.9), (4.0, 0, 0.7)], [1.25, 1.1, 1.0], BLOOD, 8), ball((4.0, 0, 0.8), 1.15, FLESHLT, 8, 5), tube([(4.0, 0, 0.7), (6.4, 0, -0.1)], [1.0, 0.8], BLOOD, 7), claw([(6.0, 0, 0.2), (8.4, 0, 0.0), (10.8, 0, -2.0)], 0.85, BLOODLT), tube([(0, 0, 1.5), (3.8, 0, 2.0)], [0.3, 0.2], on(BLOODG, 0.5), 4)); return dict(BrawlPalm=p, BrawlFinger=f)


def phantom_fist():
    """A clenched fist of blood on its own, its knuckles bone, ahead along x, its wrist torn off in streamers."""
    q = loft([(-15, 0, 4.6, 5.2), (-12.4, 0, 5.6, 6.4), (-9, 0, 5.0, 5.6), (-4.6, 0, 6.2, 7.8), (1.4, 0, 6.8, 9.2), (4.6, 0, 6.0, 8.8), (5.6, 0, 4.6, 7.4)], BLOOD, 20, p=2.5); v = q.v; q.v = np.stack([v[:, 2], v[:, 1], -v[:, 0]], 1); q = solid_out(q)
    for i, y in enumerate((-6.9, -2.3, 2.3, 6.9)):
        r = 2.55 if i in (1, 2) else 2.3; f = 0.6 if i in (0, 3) else 0.0; q.add(tube([(2.4 - f, y * 0.95, 4.4), (8.6 - f, y, 3.6)], r, BLOOD, 9), tube([(9.0 - f, y, 3.4), (10.2 - f, y * 0.98, -1.0), (8.4 - f, y * 0.94, -3.6)], [r * 1.02, r * 0.96, r * 0.9], BLOODLT, 9), tube([(8.2 - f, y * 0.94, -4.0), (3.6, y * 0.9, -4.6)], [r * 0.92, r * 0.8], BLOODDK, 8))
        q.add(ball((9.2 - f, y, 4.4), (2.1, 1.9, 1.7), BONEC, 9, 6), claw([(8.8 - f, y, 5.0), (9.8 - f, y, 7.0), (12.6 - f, y, 8.0)], 1.0, BONEC), tube([(-2.0, y * 0.72, 6.3), (3.4 - f, y * 0.9, 6.7), (7.4 - f, y, 5.8)], [0.25, 0.7, 0.4], on(BLOODG, 0.4), 5))
    for s in (-1,): q.add(tube([(-3.4, s * 7.4, -1.4), (2.6, s * 10.2, -2.0), (7.4, s * 8.0, -3.6), (9.6, s * 3.6, -4.8)], [2.7, 2.5, 2.2, 1.7], BLOODLT, 9), ball((9.8, s * 2.8, -5.0), (1.5, 1.6, 1.3), BONES, 7, 5))
    q.add(hoop((-11.6, 0, 0), X, 6.3, 1.1, IRONLT, 24, 6), *[stud((-11.6, 6.6 * math.cos(a), 5.9 * math.sin(a)), (0, math.cos(a), math.sin(a)), 0.9, BONEC, 0.6) for a in ang(8)], *[claw([(-13.6, 4.6 * math.cos(a), 4.2 * math.sin(a)), (-18.4, 5.4 * math.cos(a + 0.3), 4.8 * math.sin(a + 0.3)), (-22.0 - 4.0 * rnd(i, 3), 4.2 * math.cos(a + 0.7), 4.0 * math.sin(a + 0.7))], 1.9, BLOODLT if i % 2 else BLOODDK) for i, a in enumerate(ang(8))]); return dict(PhantomFist=q)


def embolus():
    t = np.linspace(-8, 24, R(17, 8)); q = Part().add(*[tube([(x, 0.85 * math.cos(x * 0.42 + p), 0.85 * math.sin(x * 0.42 + p)) for x in t], np.interp(t, [-8, -3, 18, 24], [0.3, 1.25, 1.2, 0.7]), m, 6) for p, m in ((0, BLOOD), (tau / 3, BLOODDK), (2 * tau / 3, FLESH))])
    q.add(*[ball((x, 1.5 * math.cos(a), 1.5 * math.sin(a)), 0.95, BLOODLT, 7, 5) for x, a in ((-4, 1), (4, 2.6), (9.4, 0.4), (15, 4.2))], hoop((20.6, 0, 0), X, 1.9, 0.7, BONEC, 14, 5)); b = blade([(20.6, -1.8, 1.8, 1.2), (23.6, -4.4, 4.4, 1.3), (28.6, -3.0, 3.0, 1.1), (36.6, -0.05, 0.05, 0.05)], BLOOD, BLOODLT, 0.34); q.add(b)
    q.add(*[claw([(22.6, s * 3.4, 0), (20.4, s * 5.6, 0), (17.0, s * 6.0, 0)], 0.9, BLOODLT) for s in (-1, 1)], *[tube([(22, 0, s * 1.45), (28, 0, s * 1.3), (34, 0, s * 0.5)], [0.5, 0.42, 0.1], on(BLOODG, 0.6), 4) for s in (-1, 1)]); return dict(Embolus=q)


def parts(): return dict(GrabDrop=drop(2.6, 0.9, BLOODG), **lash(), **heart(), **gore_mortar(), **leech(), **syringe(), **orbs(), **brawler(), **phantom_fist(), **embolus())

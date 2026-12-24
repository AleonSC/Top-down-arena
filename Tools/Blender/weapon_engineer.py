"""The Engineer's rivet gun and its robot tools (weapons.py): hazard yellow, steel and cyan light. Frame: weapon_kit.py."""
from weapon_kit import *

YEL = hx(0xe0a52c, 0.45); YELDK = hx(0x9a6c1c, 0.4); STL = hx(0x76869a, 0.95); STLDK = hx(0x3b4554, 0.8); DARK = hx(0x1c2129, 0.45); CY = lit(0.36, 0.90, 1.0); AMB = lit(1.0, 0.72, 0.28); FROST = lit(0.62, 0.86, 1.0); RED = lit(1.0, 0.35, 0.28)
X = (1, 0, 0); UP = (0, 0, 1)


def stripes(x0, x1, z, h, y, m=DARK, n=4):
    """Hazard stripes on a side at y."""
    w = (x1 - x0) / n; return Part().add(*[side([(x0 + i * w, z), (x0 + (i + 0.5) * w, z), (x0 + (i + 1.0) * w, z + h), (x0 + (i + 0.5) * w, z + h)], 0.12, m, 0, y) for i in range(n)]) if fine() else Part()


def rivet_gun():
    q = pistol_grip(DARK, 5.6, 1.25, 0.2, -0.3, -0.2); q.add(side([(-4.8, 0.2), (-5.2, 2.4), (-3.8, 5.0), (11.6, 5.0), (12.8, 3.8), (12.8, 0.4), (11.4, -0.8), (-3.6, -0.8)], 5.2, YEL, 0.8), side([(-2.6, 0.6), (-2.6, 3.6), (10.4, 3.6), (10.4, 0.6)], 5.5, STLDK, 0.3))
    for s in (-1, 1):
        q.add(*[box((x, s * 2.85, 2.1), (0.45, 0.14, 1.25), CY) for x in (0.6, 2.4, 4.2)], stripes(5.6, 10.0, 0.9, 2.4, s * 2.82, YEL, 3), bolts([((x, s * 2.6, z), (0, s, 0)) for x, z in ((-3.8, 0.4), (-3.4, 4.0), (11.6, 0.2), (11.6, 4.0))]))
        q.add(tube(smooth_path([(-3.2, s * 2.2, 4.6), (2, s * 3.3, 5.8), (8, s * 3.0, 5.4), (12.6, s * 2.0, 3.6)], R(9, 5)), 0.4, RUBBER, 5))
    q.add(box((5.2, 0, 5.8), (4.6, 1.9, 1.0), DARK, 0.35)); q.add(*[turned([(-0.9, 0.62, STL), (0.5, 0.62), (0.6, 1.0), (1.1, 0.9), (1.4, 0.05)], 9).turn('y', -pi / 2).move(2.0 + 2.1 * i, 0, 6.8) for i in range(4)], tube([(1.0, 1.5, 6.6), (9.6, 1.5, 6.6)], 0.35, STLDK, 5), tube([(1.0, -1.5, 6.6), (9.6, -1.5, 6.6)], 0.35, STLDK, 5))
    q.add(turned([(12.2, 2.4, STLDK), (12.8, 3.0), (14.0, 3.0), (14.4, 2.3, STL), (16.0, 2.1), (16.4, 2.7, YELDK), (17.6, 2.7), (17.8, 2.2, DARK), (17.4, 1.7), (17.3, 0.05, CY)], 16, (0, 0, 2.0), cap1=False)); q.add(*[box((13.4, 0, 0), (0.7, 0.4, 0.25), DARK).move(0, 0, 3.0).turn('x', a).move(0, 0, 2.0) for a in ang(8)] if fine() else [])
    q.add(turned([(-8.6, 0.05, STLDK), (-8.6, 1.6), (-8.0, 2.0, STL), (-4.6, 2.0), (-4.2, 1.6)], 12, (0, 0, 2.0)), hoop((-6.4, 0, 2.0), X, 2.05, 0.3, YELDK, 14), tube([(-7.6, 0, 3.6), (-8.4, 0, 6.2), (-4.0, 0, 6.6), (-2.6, 0, 5.2)], 0.5, RUBBER, 6, up=(0, 1, 0))); return q


def iron_fist():
    # a great steel fist round 0, its knuckles ahead, its cuff back to -11
    q = lathe([(-11, 4.6), (-10.4, 5.6), (-5.4, 6.0), (-4.6, 5.2)], STLDK, 16, True, True); q.add(turned([(-10.0, 5.6, YEL), (-9.6, 6.3), (-7.8, 6.3), (-7.4, 5.7)], 16), hoop((-6.4, 0, 0), X, 6.1, 0.42, AMB, 18), box((-0.6, 0, 0.2), (4.6, 5.6, 4.8), STL, 1.8), box((-1.4, 0, 4.7), (3.0, 3.6, 0.8), YEL, 0.5), cabochon((-1.4, 0, 5.4), UP, 1.3, AMB, STLDK, 1.0))
    for i in range(4):
        y = -4.3 + 2.87 * i; q.add(box((4.6, y, 1.0), (2.0, 1.3, 2.6), STL, 0.7), turned([(5.8, 1.35, STLDK), (6.8, 1.35), (7.8, 0.8), (8.0, 0.05)], 8, (0, y, 1.6)), box((3.6, y, -2.6), (2.0, 1.2, 1.5), STLDK, 0.5))
    q.add(tube([(-2.0, -5.4, -0.6), (1.6, -7.0, -1.2), (4.6, -5.4, -2.0)], [1.7, 1.6, 1.3], STL, 8))
    for s in (-1, 1): q.add(tube([(-9.0, s * 5.0, 3.4), (-5.4, s * 5.8, 4.4), (-2.6, s * 4.6, 4.4)], 0.62, STLDK, 6), tube([(-8.6, s * 5.2, 3.6), (-6.0, s * 5.8, 4.3)], 0.85, YELDK, 7))
    return q


def stasis():
    # from the right hand's grip: the body from -5 to 15, three rings about the emitter at 16
    q = pistol_grip(DARK, 5.0, 1.15); q.add(side([(-5.6, -0.4), (-6.0, 2.6), (-4.6, 5.2), (11.6, 5.2), (13.4, 3.8), (13.4, 0.8), (11.6, -0.4)], 6.2, STLDK, 0.9), side([(-3.6, 0.8), (-3.6, 4.2), (10.6, 4.2), (10.6, 0.8)], 6.5, STL, 0.4), side([(5.6, -0.4), (9.4, -0.4), (8.8, -4.4), (6.2, -4.4)], 2.3, RUBBER, 0.4))
    q.add(bottle(2.6, 0, 6.6, 1.9, 7.6, WHITE, on(FROST, 0.1), STLDK), turned([(12.6, 2.6, DARK), (13.4, 3.2), (14.4, 3.2), (15.0, 2.2, STL), (17.0, 1.6)], 14, (0, 0, 2.4)))
    for s in (-1, 1): q.add(*[box((-1.6 + 2.4 * i, s * 3.3, 2.5), (0.75, 0.12, 1.1), FROST) for i in range(3)], bolts([((x, s * 3.1, z), (0, s, 0)) for x, z in ((-4.6, 0.6), (-4.4, 4.2), (12.4, 1.2), (12.4, 3.8))]))
    for a in ang(3) + pi / 2: d = np.array([0, math.cos(a), math.sin(a)]); q.add(tube([(13.6, 0, 2.4) + d * 2.8, (17.5, 0, 2.4) + d * 5.0, (22.6, 0, 2.4) + d * 6.6, (24.4, 0, 2.4) + d * 6.0], [0.9, 0.75, 0.6, 0.3], STL, 6))
    g = Part().add(ball((17.8, 0, 2.4), 1.8, FROST, 10, 7), *[hoop((x, 0, 2.4), X, r, 0.42, FROST, 22, 5) for x, r in ((17.4, 3.6), (20.2, 4.8), (22.8, 5.9))]); return dict(StasisGun=q, StasisGlow=g)


def remote():
    # held between the hands, its face up; the stick on a pivot, the aerial's lamp
    q = box((0, 0, 0), (4.6, 6.0, 1.5), DARK, 0.7); q.add(box((0, 0, 1.5), (3.8, 5.2, 0.35), STLDK, 0.25), box((1.4, 0.2, 1.9), (1.5, 2.0, 0.15), CY), box((1.4, 0.2, 2.05), (0.18, 1.5, 0.05), DARK), box((0, 0, -1.2), (4.9, 6.3, 0.4), YEL, 0.3))
    q.add(lathe([(1.7, 1.5), (2.3, 1.3), (2.6, 0.7)], RUBBER, 12).move(-1.0, -3.2, 0), tube([(-1.0, -3.2, 2.2), (-0.7, -3.2, 4.4)], 0.42, STL, 6, up=(0, 1, 0)), ball((-0.6, -3.2, 5.0), 1.1, YEL, 10, 6), cabochon((-1.0, 3.4, 1.8), UP, 1.2, CY, STL, 1.0), *[cabochon((-2.8, y, 1.8), UP, 0.45, m, STLDK, 1.0) for y, m in ((1.4, RED), (2.8, AMB), (4.2, CY))])
    q.add(tube([(3.6, -4.8, 1.2), (6.4, -5.9, 5.4), (8.6, -6.8, 8.6)], [0.5, 0.34, 0.26], STL, 5), ball((8.8, -6.9, 9.0), 0.9, STL, 8, 5)); return dict(BumbleRemote=q, BumbleLamp=ball((8.8, -6.9, 9.0), 1.1, AMB, 9, 6))


def vector_blade():
    q = grip(-3.6, 2.8, 1.5, DARK, STLDK, 4); q.add(turned([(-5.6, 0.05, YELDK), (-5.4, 1.6), (-4.0, 1.9, YEL), (-3.4, 1.5)], 10), box((4.0, 0, 0), (1.4, 3.8, 1.6), STLDK, 0.5), box((4.0, 0, 1.5), (0.9, 2.4, 0.4), YEL, 0.2), cabochon((4.0, 0, 1.8), UP, 0.9, CY, STL, 1.0), *[turned([(3.4, 0.9, STL), (6.6, 0.9), (7.0, 0.4)], 8, (0, s * 3.2, 0)) for s in (-1, 1)])
    q.add(blade([(5, -2.6, 2.4, 1.0), (9, -3.0, 2.4, 1.0), (24, -2.5, 2.0, 0.85), (29, -2.0, 1.8, 0.7), (34, 1.0, 1.1, 0.05)], hx(0x9aa8ba, 1.0), CY, 0.16, 0.0, back=STLDK)); q.add(*[box((x, 0.1, s * 0.98), (1.6, 0.35, 0.12), on(CY, 0.6)) for x in (11, 15.6, 20.2) for s in (-1, 1)]); return q


def parts(): return dict(RivetGun=rivet_gun(), IronFist=iron_fist(), VectorBlade=vector_blade(), **stasis(), **remote())

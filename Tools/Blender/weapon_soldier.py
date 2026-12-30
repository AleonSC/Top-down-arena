"""The Soldier's guns (weapons.py), and its Callings': wood, blued steel and olive drab, every one with its receiver, sights, bolts and magazine.
Frame: weapon_kit.py; the bore runs along x over the hand, at z 2 to 2.6. What slides, turns or glows is a group of its own round its own axis."""
from weapon_kit import *

OD = hx(0x59603f, 0.25); ODDK = hx(0x3c4229, 0.2); ODLT = hx(0x7a8258, 0.3); SAND = hx(0xa08f66, 0.2); HOT = lit(1.0, 0.62, 0.24); CYAN = lit(0.45, 0.85, 1.0); MINT = lit(0.60, 1.0, 0.80); RED = lit(1.0, 0.30, 0.28)
SHELL = hx(0xb8402a, 0.4); BLUEST = hx(0x2f3947, 1.0); BLUELT = hx(0x55657a, 1.0); TEALM = hx(0x39695b, 0.7); TEALDK = hx(0x24443b, 0.6); TEALLT = hx(0x5c9684, 0.8); CARD = hx(0x20262d, 0.35)
X = (1, 0, 0); UP = (0, 0, 1)
SHELLW = hx(0xe9eef0, 0.5); GREEN = lit(0.30, 1.0, 0.55)


def sight(x, z, m=GUNLT, dot=None):
    q = box((x, 0, z + 0.5), (0.35, 0.22, 0.75), m, 0.1)
    if dot is not None: q.add(ball((x, 0, z + 1.35), 0.38, dot, 6, 4))
    return q


def scope(x0, x1, z, r=1.0, m=GUNDK, glass=CYAN):
    """A scope on two rings."""
    l = x1 - x0; q = turned([(x0, r * 1.05, m), (x0 + 0.16 * l, r * 1.05), (x0 + 0.24 * l, r * 0.72), (x0 + 0.62 * l, r * 0.72), (x0 + 0.76 * l, r * 1.3), (x1, r * 1.3), (x1, r * 1.05, VOID), (x1 - 0.3, r * 1.0)], 12, (0, 0, z), cap1=False)
    q.add(turned([(x1 - 0.35, 0.01, on(glass, 0.6)), (x1 - 0.3, r * 1.02)], 12, (0, 0, z), cap1=False), turned([(x0 - 0.05, 0.01, VOID), (x0 - 0.05, r * 0.8)], 10, (0, 0, z), cap0=False))
    for x in (x0 + 0.32 * l, x0 + 0.55 * l): q.add(turned([(x - 0.35, r * 0.98, GUNLT), (x + 0.35, r * 0.98)], 10, (0, 0, z)), box((x, 0, z - r * 1.05), (0.4, 0.4, 0.55), GUNLT))
    return q.add(turned([(-0.35, 0.42, GUNLT), (0.35, 0.42)], 8).turn('z', pi / 2).move(x0 + 0.44 * l, r * 0.9, z), turned([(-0.35, 0.42, GUNLT), (0.35, 0.42)], 8).turn('y', pi / 2).move(x0 + 0.44 * l, 0, z + r * 0.9))


def ribs(x0, x1, y, z, w, h, m, n=5):
    """Shallow grooves across something."""
    return Part().add(*[box((x0 + (x1 - x0) * (i + 0.5) / n, y, z), ((x1 - x0) / n * 0.28, w, h), m) for i in range(n)]) if fine() else Part()


def scattergun():
    q = stock(WOOD, -13.0, -1.5, 3.6, 1.5, 5.0, 2.7, cheek=LEATHER); q.add(pistol_grip(WOODDK, 4.6, 1.1, 0.45))
    q.add(side([(-2.2, 0.0), (-2.2, 3.4), (-0.6, 4.7), (8.2, 4.7), (8.2, 0.2), (6.0, -0.3)], 3.7, BLUEST, 0.5), side([(1.6, 2.0), (1.6, 3.5), (6.4, 3.5), (6.4, 2.0)], 3.95, VOID, 0.0), side([(2.6, 2.15), (2.6, 3.3), (4.6, 3.3), (4.6, 2.15)], 4.0, BRASS, 0.0))
    for s in (-1, 1): q.add(barrel(7, 25.5, 1.18, BLUEST, s * 1.2, 2.75, 12, 0.7, 0.18, GUNLT))
    q.add(box((16.5, 0, 3.6), (8.5, 0.28, 0.32), BLUELT), sight(24.3, 3.7, BRASS, RED), barrel(8, 21.5, 0.95, GUNDK, 0, 0.75, 10, 0.4), box((21.2, 0, 1.9), (0.5, 2.2, 1.5), GUNLT, 0.3), box((8.6, 0, 2.2), (0.6, 2.5, 2.1), GUNLT, 0.3))
    for i in range(4 if fine() else 2): q.add(turned([(-1.9, 0.62, BRASS), (-1.2, 0.62, SHELL), (1.5, 0.58), (1.7, 0.4)], 8).turn('y', -pi / 2).move(-4.6 - 1.55 * i, 1.75, 2.0 - 0.25 * i))
    q.add(side([(-10.6, 0.4), (-10.4, 1.6), (-3.6, 2.9), (-3.6, 1.6)], 3.2, LEATHERDK, 0.2), bolts([((-0.6, s * 1.85, 1.3), (0, s, 0)) for s in (-1, 1)] + [((7.0, s * 1.85, 1.2), (0, s, 0)) for s in (-1, 1)], BRASS))
    p = turned([(-3.6, 1.5, WOODDK), (-3.2, 2.05, WOOD), (3.0, 2.15), (3.6, 1.6)], 12, (0, 0, 0.75)); p.add(*[turned([(x - 0.25, 2.2, WOODDK), (x + 0.25, 2.22)], 12, (0, 0, 0.75)) for x in np.linspace(-2.3, 2.1, 5)] if fine() else [])
    return dict(Scattergun=q, ScattergunPump=p)


def flak():
    q = pistol_grip(POLY, 5.0, 1.15); q.add(side([(-9.0, -0.8), (-9.0, 4.6), (-7.6, 5.4), (1.6, 5.6), (2.6, 4.8), (2.6, -0.6), (0, -1.0), (-6, -1.2)], 5.4, OD, 0.7), side([(-10.4, -1.6), (-10.4, 5.0), (-9.0, 5.0), (-9.0, -1.6)], 4.4, RUBBER, 0.4))
    q.add(barrel(2, 22, 4.3, GUN, 0, 2.4, 18, 0.72), turned([(20.4, 4.4, IRONDK), (21.0, 5.0), (22.5, 5.1, GUNLT), (25.4, 6.4), (26.4, 6.5), (26.4, 5.2, GUNDK), (22.2, 3.4, VOID), (22.0, 0.05)], 18, (0, 0, 2.4), cap1=False))
    for x in (5.6, 12.9, 19.2): q.add(turned([(x - 0.7, 4.4, IRONDK), (x - 0.5, 4.95), (x + 0.5, 4.95), (x + 0.7, 4.4)], 18, (0, 0, 2.4)))
    for a in ang(6): q.add(box((12.8, 0, 0), (6.4, 0.5, 0.35), on(IRON, 0.3), 0.1).move(0, 0, 4.55).turn('x', a + 0.52).move(0, 0, 2.4))
    q.add(turned([(-2.6, 0.05, ODDK), (-2.6, 3.0), (-2.2, 3.7), (2.2, 3.7, OD), (2.6, 3.0), (2.6, 0.05)], 16, (6, -6.2, -0.6)), box((5.0, -3.4, 0.8), (2.2, 1.6, 1.5), IRONDK, 0.4), hoop((8.7, -6.2, -0.6), X, 1.9, 0.4, IRON, 14)); q.add(*[stud((8.6, -6.2 + 2.9 * math.cos(a), -0.6 + 2.9 * math.sin(a)), X, 0.42, BRASS) for a in ang(6)] if fine() else [])
    q.add(tube([(8, 0, 7.0), (8, 0, 9.0), (15, 0, 9.0), (15, 0, 7.0)], 0.62, IRONDK, 6, up=(0, 1, 0)), box((11.5, 0, 9.0), (2.4, 0.85, 0.8), RUBBER, 0.3), rail(-7.5, 1.0, 5.7), sight(-6.4, 6.0), pistol_grip(POLY, 4.6, 1.0, 0.1, 10.0, -1.4))
    for s in (-1, 1): q.add(plate([(-0.5, -0.45), (0.5, -0.45), (0, 0.5)], 0.1, SAND).turn('z', s * pi / 2).move(-3, s * 2.72, 2.6)); q.add(box((-3.2, s * 2.75, 0.6), (3.6, 0.08, 0.25), on(HOT.but(glow=False), 0.4)))
    q.add(bolts([((x, s * 2.7, z), (0, s, 0)) for s in (-1, 1) for x, z in ((-8, 0.2), (-8, 4.2), (1.4, 0.2), (1.4, 4.4))]))
    b = turned([(-0.55, 4.45, HOT), (-0.4, 4.85), (0.4, 4.85), (0.55, 4.45)], 18, (0, 0, 2.4)); return dict(FlakCannon=q, FlakBand=b)


def riot():
    q = stock(WOOD, -11.5, -1.5, 3.4, 1.2, 4.4, 2.4); q.add(pistol_grip(POLY, 4.8, 1.0)); q.add(side([(-2, -0.3), (-2, 3.4), (-1, 4.2), (3.4, 4.2), (3.4, -0.3)], 3.4, BLUEST, 0.45))
    q.add(side([(3.0, -0.6), (3.0, 4.6), (4.2, 5.4), (14.6, 5.4), (16.2, 4.4), (16.2, 0.4), (14.6, -0.6)], 5.8, OD, 0.8), side([(4.6, 0.4), (4.6, 3.8), (14.2, 3.8), (14.2, 0.4)], 6.0, ODDK, 0.3))
    for s in (-1, 1):
        for i in range(4): q.add(box((5.9 + i * 2.35, s * 3.02, 2.1), (0.55, 0.12, 1.15), VOID, 0.0))
    for i in range(4): q.add(box((5.4 + i * 2.4, 0, 5.45), (0.62, 2.0, 0.2), GUNDK, 0.1))
    q.add(barrel(15.5, 25.6, 1.15, GUNLT, 0, 1.9, 12, 0.66), turned([(21.4, 1.2, GUNDK), (21.7, 1.85), (24.6, 1.85), (25.0, 1.2)], 12, (0, 0, 1.9))); q.add(*[box((23.1, 0, 0), (1.0, 0.22, 0.12), VOID).move(0, 0, 1.86).turn('x', a).move(0, 0, 1.9) for a in ang(6)] if fine() else [])
    q.add(barrel(15.5, 20.5, 0.75, GUNDK, 0, -0.1, 8, 0.5), sight(18.4, 3.0, GUNLT, RED), magazine(6.4, -0.6, 5.6, 1.15, GUNDK, 1.7, 0.3), box((0.6, 1.8, 2.6), (1.4, 0.2, 0.65), VOID), tube([(0.6, 1.9, 3.0), (0.6, 3.2, 3.2)], 0.4, GUNLT, 6), rail(-1.4, 3.0, 4.3), side([(9.5, -0.6), (14.0, -0.6), (13.4, -2.2), (10.2, -2.2)], 2.6, RUBBER, 0.4))
    q.add(bolts([((x, s * 2.9, z), (0, s, 0)) for s in (-1, 1) for x, z in ((3.8, 4.4), (15.2, 4.2), (3.8, 0.0), (15.0, 0.0))]))
    return dict(RiotRepeater=q, RiotRib=box((0, 0, 5.62), (0.5, 1.9, 0.16), CYAN, 0.08))


def launcher():
    q = stock(WOOD, -13.0, -2.0, 3.4, 1.4, 4.8, 2.7); q.add(pistol_grip(POLY, 4.8, 1.1)); q.add(side([(-2.4, -0.4), (-2.4, 3.8), (-0.8, 5.2), (3.4, 5.2), (3.4, -1.0)], 4.2, GUN, 0.6), side([(-2, 5.0), (3.4, 5.2), (12.4, 7.9), (12.4, 7.0), (4.0, 4.2)], 2.0, GUNDK, 0.3))
    q.add(turned([(3.0, 4.6, BRASS), (3.2, 5.2), (3.9, 5.2), (4.1, 4.6)], 16, (0, 0, 2.0)), barrel(11.4, 22.4, 2.45, GUN, 0, 2.6, 14, 0.76, 0.35, GUNLT), turned([(11.2, 2.6, BRASS), (11.5, 3.3), (12.6, 3.3), (13.0, 2.6)], 14, (0, 0, 2.6)))
    q.add(side([(11.0, 0.3), (16.8, 0.3), (15.4, -1.0), (14.9, -4.2), (12.2, -4.2), (11.8, -1.2)], 2.3, WOODDK, 0.45), box((14, 0, 0.6), (3.2, 0.7, 0.6), GUNDK, 0.15), rail(-1.8, 3.2, 5.3), tube([(1.6, 0, 5.6), (1.6, 0, 8.0)], 0.32, GUNLT, 5), hoop((1.6, 0, 8.6), X, 0.75, 0.16, GUNLT, 10, 4), sight(21, 5.0, GUNLT, RED))
    q.add(bolts([((x, s * 2.1, z), (0, s, 0)) for s in (-1, 1) for x, z in ((-1.4, 0.8), (-1.2, 3.4), (2.4, 0.4), (2.4, 4.2))], BRASS))
    d = turned([(-3.4, 4.2, GUNDK), (-3.0, 5.2), (3.0, 5.2), (3.4, 4.6), (3.45, 0.05)], 24)
    for a in ang(6):
        c = np.array([0, math.cos(a), math.sin(a)]) * 3.25; d.add(turned([(3.3, 1.35, BRASS), (3.8, 1.35, SHELL), (4.2, 1.1), (4.4, 0.05)], 10, c)); e = np.array([0, math.cos(a + pi / 6), math.sin(a + pi / 6)])
        d.add(tube([e * 5.15 + (-2.6, 0, 0), e * 5.3, e * 5.15 + (2.6, 0, 0)], 0.42, GUN, 5), stud(e * 4.5 + (3.4, 0, 0), X, 0.35, GUNLT))
    return dict(GrenadeLauncher=q, GrenadeDrum=d)


def air_cannon():
    q = pistol_grip(POLY, 4.8, 1.1); q.add(side([(-5.6, 0.0), (-6.4, 2.4), (-5.2, 4.8), (3.0, 5.2), (3.6, 4.0), (3.6, 0.2), (1, -0.5)], 4.6, TEALM, 0.7), box((-1.4, 0, 5.1), (2.2, 1.1, 0.5), GUNDK, 0.25))
    q.add(turned([(3.0, 2.6, GUNDK), (3.6, 3.3, TEALDK), (8.6, 3.6), (9.2, 3.2)], 16, (0, 0, 2.2))); prof = [(9.0, 3.3, TEALM), (11.0, 4.2), (13.6, 5.7), (16.0, 7.4), (18.0, 8.7), (18.6, 8.8, TEALLT), (18.6, 8.2, TEALDK), (16.2, 6.7, CARD), (13.0, 4.6), (10.0, 2.6), (9.6, 0.05, VOID)]; q.add(turned(prof, 26, (0, 0, 2.2), cap1=False))
    for a in ang(R(8, 5)): d = np.array([0, math.cos(a), math.sin(a)]); q.add(tube([d * (r + 0.1) + (x, 0, 2.2) for x, r in ((8.8, 3.4), (11.0, 4.2), (13.6, 5.7), (16.0, 7.4), (18.3, 8.8))], [0.5, 0.45, 0.45, 0.4, 0.35], TEALLT, 5))
    for s in (-1, 1): q.add(tube(smooth_path([(-3.6, s * 2.4, 3.6), (0.5, s * 3.7, 3.4), (4.5, s * 3.5, 2.8), (8.4, s * 3.6, 2.6)], R(9, 5)), 0.5, RUBBER, 6), cabochon((-3.0, s * 2.35, 2.2), (0, s, 0), 1.0, MINT, GUNLT, 0.6), box((0.6, s * 2.36, 2.2), (1.5, 0.12, 0.9), GUNDK, 0.1), *[box((-0.3 + 0.9 * i, s * 2.45, 2.2), (0.24, 0.1, 0.55), MINT) for i in range(3)])
    q.add(side([(5.0, -1.0), (8.6, -1.0), (8.2, -5.0), (6.2, -5.0)], 2.2, RUBBER, 0.4))
    g = Part().add(*[hoop((x, 0, 2.2), X, r, 0.34, MINT, 26, 5) for x, r in ((11.2, 3.5), (13.8, 5.1), (16.6, 7.05))], ball((10.6, 0, 2.2), (0.8, 1.7, 1.7), MINT, 10, 6)); 
    # Undertow, the suction (its Alt): a fan that comes up the bell, and eight vanes round its rim that flip from its outside to a wide mouth (GunsBlender.cs GnSuction). Both round their own axis.
    f = turned([(-1.6, 1.5, GUNDK), (0.4, 1.7, TEALLT), (1.6, 1.25), (2.6, 0.5, MINT), (2.9, 0.05)], 14)
    for a in ang(7):
        d = np.array([0, math.cos(a), math.sin(a)]); e = np.array([0, -math.sin(a), math.cos(a)]); n = R(6, 3); st = []
        for i in range(n + 1):  # (each blade twists flatter and sweeps back as it goes out)
            t = i / n; r = 1.2 + 5.2 * t; w = 1.0 + 1.15 * math.sin(pi * (0.18 + 0.72 * t)); q0 = 0.95 - 0.5 * t; sw = d * math.cos(0.5 * t * t) + e * math.sin(0.5 * t * t); al = np.array([math.sin(q0), 0, 0]) + np.cross((1, 0, 0), sw) * math.cos(q0); up = np.cross(sw, al)
            st.append(np.array([sw * r + al * w, sw * r + up * 0.17, sw * r - al * w, sw * r - up * 0.17]))
        f.add(skin(st, STEEL))
    f.add(hoop((0, 0, 0), X, 6.4, 0.3, on(MINT, 0.3), 26, 5))
    v = flat([(-0.3, -2.0), (-0.3, 2.0), (4.6, 1.55), (6.6, 0.75), (7.2, 0.0), (6.6, -0.75), (4.6, -1.55)], 0.55, TEALLT, 0.14); v.add(tube([(0, -2.3, 0), (0, 2.3, 0)], 0.5, GUNDK, 7), *[flat([(1.0, -0.42), (1.0, 0.42), (5.4, 0.2), (5.4, -0.2)], 0.16, on(MINT, 0.4), 0, z) for z in (-0.36, 0.36)], *[flat([(0.6, y - 0.16), (0.6, y + 0.16), (4.4, y * 0.78 + 0.16), (4.4, y * 0.78 - 0.16)], 0.2, TEALDK, 0, z) for y in (-1.25, 1.25) for z in (-0.34, 0.34)])
    return dict(AirCannon=q, AirCannonGlow=g, AirCannonFan=f, AirCannonVane=v)


def revolver():
    q = side([(-2.8, 1.6), (-1.0, 1.0), (1.2, 0.4), (0.6, -1.6), (-1.2, -5.4), (-3.4, -5.8), (-4.6, -4.6), (-3.2, -1.4)], 2.1, WOOD, 0.6); q.add(side([(-2.6, 1.8), (-1.6, 3.6), (0.2, 4.0), (2.2, 4.0), (2.2, -0.4), (0.8, -0.9), (-1.0, 0.2)], 1.9, BLUEST, 0.35), side([(2.0, 3.5), (2.0, 4.1), (6.8, 4.1), (6.8, 3.5)], 1.5, BLUEST, 0.1), side([(1.6, -0.9), (1.6, 0.0), (7.6, 0.2), (7.6, -0.9)], 1.7, BLUEST, 0.2), side([(6.5, -0.8), (6.5, 4.1), (7.6, 4.1), (8.0, 0.0)], 1.8, BLUEST, 0.2))
    q.add(barrel(7.2, 16.4, 1.12, BLUEST, 0, 2.55, 12, 0.6, 0.16, GUNLT), box((11.6, 0, 3.8), (4.4, 0.4, 0.3), BLUELT), side([(7.6, 0.4), (7.6, 1.7), (14.6, 1.7), (13.6, 0.8)], 1.2, BLUEST, 0.25), sight(15.4, 3.6, BRASS, RED)); q.add(ribs(8.6, 14.6, 0, 4.12, 0.5, 0.1, GUNDK, 6))
    q.add(claw([(-1.4, 0, 3.2), (-2.4, 0, 4.4), (-3.7, 0, 4.7)], 0.6, GUNLT, n=6, steps=4), tube([(0.9, 0, -0.8), (1.5, 0, -2.6), (3.8, 0, -2.6), (4.6, 0, -0.8)], 0.32, BLUEST, 5, up=(0, 1, 0)), tube([(2.6, 0, -0.8), (2.9, 0, -1.6), (2.5, 0, -2.2)], 0.28, BRASS, 4, up=(0, 1, 0)))
    for s in (-1, 1): q.add(cabochon((-1.9, s * 1.1, -2.6), (0, s, 0), 0.75, BRASS, BRASSDK, 0.6), tube([(0.2, s * 1.0, 2.9), (1.4, s * 1.02, 2.2), (0.4, s * 1.0, 1.4)], 0.13, BRASS, 4))
    c = turned([(-2.1, 1.9, BLUELT), (-1.8, 2.45), (1.6, 2.45), (2.1, 2.0)], 18)
    for a in ang(6): d = np.array([0, math.cos(a), math.sin(a)]); e = np.array([0, math.cos(a + pi / 6), math.sin(a + pi / 6)]); c.add(turned([(2.0, 0.62, BRASS), (2.25, 0.62), (2.3, 0.05)], 8, d * 1.5), tube([e * 2.42 + (-0.6, 0, 0), e * 2.45 + (1.9, 0, 0)], 0.42, GUNDK, 5))
    return dict(Revolver=q, RevolverCylinder=c)


def railgun():
    q = pistol_grip(POLY, 5.0, 1.1); q.add(side([(-10.8, -1.6), (-10.8, 4.6), (-9.6, 4.9), (-6.0, 4.0), (-1.4, 4.6), (-1.4, 0.0), (-5.0, 0.4), (-7.6, -1.2)], 3.0, CARD, 0.6), side([(-11.6, -1.9), (-11.6, 4.8), (-10.8, 4.8), (-10.8, -1.9)], 3.2, RUBBER, 0.3))
    q.add(side([(-1.8, -0.6), (-1.8, 4.4), (0.2, 5.6), (7.2, 5.6), (9.4, 4.6), (9.4, -0.2), (6.5, -1.2)], 4.6, GUN, 0.7), side([(0.4, 0.8), (0.4, 4.0), (6.6, 4.0), (6.6, 0.8)], 4.8, GUNDK, 0.3))
    for s in (-1, 1):
        q.add(side([(7.6, 0.9), (7.6, 4.1), (30.5, 3.9), (33.2, 2.8), (33.2, 1.9), (30.5, 1.0)], 1.3, BLUELT, 0.3, s * 2.55), box((20, s * 3.25, 2.45), (11.0, 0.12, 0.4), GUNDK)); q.add(*[box((x, s * 2.4, 2.4), (0.5, 1.2, 2.1), IRONDK, 0.25) for x in (13.6, 20.6, 28.0)])
        q.add(box((3.4, s * 2.42, 2.4), (2.2, 0.1, 0.5), CYAN), tube(smooth_path([(1, s * 2.4, 5.0), (5, s * 3.4, 5.6), (9.6, s * 3.3, 4.6)], R(7, 4)), 0.4, RUBBER, 5))
    q.add(scope(-1.0, 7.0, 7.2, 1.05), box((3, 0, 5.8), (3.0, 0.8, 0.3), GUNDK), side([(4.6, -1.0), (8.4, -0.8), (8.0, -4.4), (5.0, -4.6)], 2.6, GUNLT, 0.4), box((6.4, 0, -4.7), (1.4, 0.8, 0.2), CYAN), side([(14, 0.6), (17.6, 0.6), (16.6, -2.6), (14.6, -2.6)], 2.0, RUBBER, 0.4), side([(27, 0.8), (29, 0.8), (28.6, -1.2), (27.4, -1.2)], 1.4, GUNDK, 0.2))
    q.add(bolts([((x, s * 2.3, z), (0, s, 0)) for s in (-1, 1) for x, z in ((-1, 0.2), (-1, 4.0), (8.2, 0.4), (8.2, 4.4))]))
    core = turned([(-12.5, 0.3, CYAN), (-12, 0.45), (12, 0.45), (13, 0.05)], 8, (20, 0, 2.4)); c = turned([(-0.9, 3.6, CYAN), (-0.7, 4.1), (0.7, 4.1), (0.9, 3.6)], 18, (0, 0, 2.4)); c.add(turned([(-1.4, 3.5, IRONDK), (-1.1, 4.4), (-0.75, 4.4), (-0.7, 3.5)], 18, (0, 0, 2.4)), turned([(0.7, 3.5, IRONDK), (0.75, 4.4), (1.1, 4.4), (1.4, 3.5)], 18, (0, 0, 2.4)))
    return dict(Railgun=q, RailgunCore=core, RailgunCoil=c)


def smg():
    q = pistol_grip(POLY, 4.8, 1.0); q.add(side([(-1.8, -0.2), (-1.8, 4.2), (-0.6, 5.0), (7.8, 5.0), (9.4, 4.0), (9.4, 0.2), (8.0, -0.4)], 4.0, hx(0x4a5560, 0.8), 0.6), side([(0.6, 0.8), (0.6, 3.4), (7.4, 3.4), (7.4, 0.8)], 4.2, GUNDK, 0.3))
    q.add(tube([(-1.6, 1.2, 2.8), (-8.0, 1.2, 2.6), (-8.4, 1.2, 0.2)], 0.45, GUNLT, 6, up=(0, 1, 0)), tube([(-1.6, -1.2, 2.8), (-8.0, -1.2, 2.6), (-8.4, -1.2, 0.2)], 0.45, GUNLT, 6, up=(0, 1, 0)), box((-8.5, 0, 1.2), (0.55, 1.9, 2.2), RUBBER, 0.4), magazine(4.4, -0.2, 6.4, 1.15, GUNDK, 1.5, 0.12, base=BRASS), rail(-0.8, 7.6, 5.1), sight(-0.2, 5.5), sight(7.4, 5.5, GUNLT, RED))
    q.add(turned([(8.8, 2.6, GUNDK), (9.1, 2.9), (10.4, 2.9), (10.7, 2.5)], 16, (0, 0, 2.2)), side([(9.6, -0.6), (12.4, -0.6), (12.0, -4.0), (10.2, -4.0)], 1.9, RUBBER, 0.4))
    for s in (-1, 1): q.add(box((2.4, s * 2.12, 2.6), (1.0, 0.1, 0.6), BRASS), bolts([((x, s * 2.0, z), (0, s, 0)) for x, z in ((-1.0, 0.6), (8.4, 0.6), (8.4, 4.0))]))
    b = turned([(-4.8, 0.7, GUNDK), (4.6, 0.7)], 6)
    for a in ang(3): b.add(barrel(-5.0, 5.0, 0.86, GUNLT, 1.5 * math.cos(a), 1.5 * math.sin(a), 9, 0.6))
    for x in (-1.5, 3.0): b.add(turned([(x - 0.5, 2.2, GUNDK), (x - 0.4, 2.6), (x + 0.4, 2.6), (x + 0.5, 2.2)], 15))
    return dict(BurstSmg=q, SmgBarrels=b)


def double_barrel():
    q = stock(WOOD, -13.5, -1.5, 3.4, 1.8, 5.0, 2.7, BRASSDK, LEATHER); q.add(pistol_grip(WOOD, 4.0, 1.1, 0.7)); q.add(side([(-2.2, 0.2), (-2.2, 3.4), (-0.4, 4.6), (5.4, 4.4), (5.6, 0.0), (2.0, -0.6)], 4.0, hx(0x9aa4b0, 1.0), 0.5))
    for s in (-1, 1): q.add(barrel(5.0, 25.4, 1.42, BLUEST, s * 1.42, 2.5, 13, 0.76), tube([(-0.4, s * 0.9, 4.2), (-1.5, s * 1.0, 5.3), (-2.6, s * 1.0, 5.5)], [0.5, 0.42, 0.3], GUNLT, 6), box((1.6, s * 2.02, 2.2), (2.4, 0.1, 1.2), BRASS, 0.05), cabochon((1.6, s * 2.05, 2.2), (0, s, 0), 0.9, GUNLT, BRASSDK, 0.6))
    q.add(box((15.4, 0, 3.7), (9.8, 0.35, 0.3), BLUELT), ball((24.6, 0, 4.2), 0.42, BRASS, 7, 5), turned([(-0.5, 0.05, GILT), (-0.5, 1.0), (0.5, 1.0), (0.5, 0.05)], 6).scale(1, 3.0, 1.9).move(23.6, 0, 2.5), box((8.2, 0, 2.5), (0.5, 3.1, 1.75), GILT, 0.3))
    q.add(side([(7.2, 1.8), (7.2, 0.0), (9.0, -0.8), (15.0, -0.4), (17.2, 1.0), (17.2, 1.8)], 4.4, WOODDK, 0.6)); q.add(*[box((9.6 + 1.2 * i, s * 2.1, 0.5), (0.2, 0.25, 0.7), WOOD) for i in range(5) for s in (-1, 1)] if fine() else [])
    for i in range(3 if fine() else 2): q.add(turned([(-1.9, 0.66, BRASS), (-1.1, 0.66, SHELL), (1.5, 0.62), (1.7, 0.4)], 8).turn('y', -pi / 2).move(-5.2 - 1.7 * i, 1.8, 1.8 - 0.3 * i))
    q.add(tube([(-0.6, 0, 4.6), (-1.6, 0, 5.0), (-2.2, 0, 4.6)], 0.4, BRASS, 5)); return q


def twin_rifle():
    q = stock(WOOD, -11.0, -2.0, 3.2, 0.8, 3.6, 2.0); q.add(side([(-2.4, -0.4), (-2.4, 3.2), (-1.0, 4.0), (9.6, 3.8), (10.6, 3.0), (10.6, 0.2), (9.0, -0.4)], 3.0, GUN, 0.5), side([(3.4, 0.4), (3.4, 3.0), (10.2, 2.8), (10.2, 0.4)], 3.3, ODDK, 0.3), barrel(10, 21.4, 0.92, BLUEST, 0, 2.0, 11, 0.6), turned([(17.4, 1.0, GUNDK), (17.7, 1.5), (20.8, 1.5), (21.1, 1.0)], 11, (0, 0, 2.0)))
    q.add(magazine(2.4, -0.4, 4.4, 0.95, GUNDK, 1.3, 0.3), scope(-0.4, 7.4, 5.4, 0.85), rail(-1.6, 9.0, 4.0, step=1.3), barrel(10, 15.6, 0.5, GUNLT, 0, 0.5, 7, 0.5), sight(16.4, 2.8), side([(-1.4, -0.4), (1.6, -0.4), (1.2, -1.8), (-1.0, -1.8)], 2.2, IRONDK, 0.3))
    for s in (-1, 1): q.add(box((0.6, s * 1.55, 2.2), (1.2, 0.1, 0.5), BRASS)); q.add(*[box((4.9 + 1.5 * i, s * 1.7, 1.7), (0.4, 0.1, 0.8), VOID) for i in range(4)] if fine() else [])
    return q


def pistol():
    q = pistol_grip(POLY, 4.8, 1.0, 0.3); q.add(side([(-1.9, 0.2), (-1.9, 1.7), (7.6, 1.7), (7.8, 0.6), (4.6, 0.2)], 2.0, GUNDK, 0.25), side([(-2.4, 1.7), (-2.3, 3.5), (8.0, 3.5), (8.4, 2.9), (8.4, 1.7)], 2.2, GUNLT, 0.35), barrel(8.0, 9.4, 0.72, GUNDK, 0, 2.6, 9, 0.6), sight(-1.4, 3.2, GUNDK), sight(7.4, 3.2, GUNDK, RED))
    for s in (-1, 1): q.add(*[box((-1.6 + 0.55 * i, s * 1.1, 2.6), (0.15, 0.08, 0.7), GUNDK) for i in range(4)] if fine() else []); q.add(box((3.4, s * 1.1, 2.8), (1.3, 0.06, 0.45), VOID), bolts([((0.6, s * 1.0, 0.9), (0, s, 0)), ((6.0, s * 1.0, 0.9), (0, s, 0))], GUNLT, 0.3))
    q.add(box((5.6, 0, -0.2), (1.7, 0.75, 0.6), CARD, 0.25), ball((7.4, 0, -0.2), 0.42, RED, 7, 5)); return q


def post(prof, n=10): return turned(prof, n).turn('y', -pi / 2)


def crosses(s, x, z, off, m=GREEN): return Part().add(*[cross(s, 0.16, m).turn('z', k * pi / 2).move(x, k * off, z) for k in (-1, 1)])


def fletch(m, n=3, x=-20.0, h=1.6): return Part().add(*[flat([(x, 0.1), (x - 0.6, h), (x + 2.2, h), (x + 3.8, 0.1)], 0.12, m).turn('x', t) for t in ang(n)])


def bow():
    """The Mender's Bow: a field medic's compound bow, white and olive, with lit crosses, cams and a stabiliser. The grip upright at 0; a limb up from it, its tip 19 up
    and 5 back (its weight: how far up it), the string's nock at its end; an arrow, its head at 0. (Its other looks, the first one too: weapon_bow_looks.py.)"""
    q = post([(-4.2, 1.35, RUBBER), (-3.6, 1.6), (3.6, 1.6), (4.2, 1.35)]); q.add(ribs(0, 1, 0, 0, 0.01, 0.01, RUBBER, 1))
    for s in (-1, 1):
        q.add(side([(-1.2, s * 3.8), (1.6, s * 3.8), (4.8, s * 6.2), (4.4, s * 10.4), (0.9, s * 11.0), (1.0, s * 7.2), (-0.8, s * 5.2)], 2.8, SHELLW, 0.45), side([(-0.9, s * 4.0), (1.3, s * 4.0), (2.2, s * 4.9), (0.2, s * 5.3)], 3.1, OD, 0.15), side([(1.1, s * 9.4), (4.5, s * 9.2), (4.3, s * 10.5), (1.1, s * 11.0)], 3.1, OD, 0.15))
    q.add(crosses(1.5, 2.8, 7.3, 1.4), crosses(1.5, 2.8, -7.3, 1.4), bolts([((2.7, s * 1.55, z), (0, s, 0)) for s in (-1, 1) for z in (10.0, -10.0)]))
    q.add(barrel(1.0, 9.0, 0.5, GUNLT, 0, -4.6, 8, 0.3), turned([(8.4, 0.6, GUNDK), (8.7, 0.95), (10.0, 0.95), (10.2, 0.6, GREEN), (10.5, 0.05)], 12, (0, 0, -4.6)))
    q.add(hoop((3.4, 0, 4.6), X, 1.15, 0.22, GUNLT, 14, 4), ball((3.4, 0, 4.6), 0.34, GREEN, 6, 4))
    k = R(9, 5); path = [(2.2 - 6.8 * v ** 1.5, 0, 8.6 + 9.6 * v) for v in np.linspace(0, 1, k)]; l = Part()
    for s in (-1, 1): l.add(tube([(x, s * 0.95, z) for x, _, z in path], [1.15 - 0.35 * v for v in np.linspace(0, 1, k)], OD, 6, up=(0, 1, 0), flat=0.6), tube([(x + 0.7, s * 0.95, z) for x, _, z in path[1:-1]], 0.24, SHELLW, 4, up=(0, 1, 0)))
    l.add(box((2.0, 0, 9.0), (1.3, 1.9, 0.9), GUN, 0.3)); wheel = turned([(-0.55, 0.05, GUNLT), (-0.55, 2.0), (-0.2, 2.3, GUN), (0.2, 2.3), (0.55, 2.0, GUNLT), (0.55, 0.05)], 16).turn('z', pi / 2).move(-4.5, 0, 18.0)
    l.add(wheel, hoop((-4.5, 0, 18.0), (0, 1, 0), 1.35, 0.7, GREEN, 16, 4, flat=0.95))
    a = turned([(-20, 0.34, CARD), (-4.4, 0.34)], 7); a.add(turned([(-5.0, 0.3, GUNLT), (-4.8, 0.85), (-4.4, 0.85), (-4.4, 0.75, GREEN), (-2.2, 0.75), (-2.2, 0.85, GUNLT), (-1.8, 0.85), (-1.5, 0.35), (0.6, 0.05)], 9), fletch(SHELLW))
    return dict(BowGrip=q, BowLimb=(l, lambda x, y, z: min(1, max(0, (z - 4) / 15))), BowArrow=a, BowString=turned([(0, 0.2, WHITE), (10, 0.2)], 5))


def mech():
    # an arm segment from joint to joint, 10 long; the joint; the servo on the shoulder
    a = side([(0, -1.2), (0, 1.2), (3, 1.5), (8, 1.1), (10, 0.9), (10, -0.9), (8, -1.0), (3, -1.3)], 2.2, IRON, 0.4); a.add(tube([(1.2, 0, 2.0), (6.0, 0, 1.9)], 0.62, GUNLT, 7, up=(0, 1, 0)), tube([(5.8, 0, 1.9), (9.4, 0, 1.4)], 0.34, STEEL, 6, up=(0, 1, 0)), tube([(0.8, 1.2, -0.6), (5, 1.7, -0.9), (9.2, 1.0, -0.4)], 0.32, RUBBER, 5))
    for s in (-1, 1): a.add(box((4.6, s * 1.15, 0), (2.4, 0.1, 0.45), GUNDK)); a.add(bolts([((1.4, s * 1.1, 0.3), (0, s, 0)), ((8.4, s * 1.1, 0), (0, s, 0))]))
    j = turned([(-2.0, 1.2, GUNLT), (-1.8, 1.9), (-1.0, 2.0, IRONDK), (1.0, 2.0), (1.8, 1.9, GUNLT), (2.0, 1.2)], 14).turn('z', pi / 2)
    for s in (-1, 1): j.add(cabochon((0, s * 1.95, 0), (0, s, 0), 0.8, CYAN, GUNLT, 0.6))
    c = side([(-2.2, -1.2), (-2.2, 1.6), (2.4, 1.6), (2.4, -1.2)], 3.6, IRONDK, 0.4); c.add(box((0, 0, 1.7), (1.2, 1.2, 0.4), GUNLT, 0.2)); return dict(MechArm=a, MechJoint=j, MechMount=c)


def ammo_knife():
    """Out of Ammo's knife, lying flat as it cuts: a rubber grip, a steel guard, a clip-pointed blade with a sawn back (a group of its own: it lights up in a cut)."""
    q = grip(-5.0, 3.0, 1.3, RUBBER, POLY, 5); q.add(turned([(-6.4, 0.05, GUNDK), (-6.4, 1.3), (-5.8, 1.6, GUNLT), (-5.0, 1.5), (-4.9, 0.9)], 10, flat=0.8), box((3.5, 0, 0), (0.55, 3.0, 0.8), GUNLT, 0.25), *[ball((3.7, s * 3.0, 0), 0.75, GUNDK, 8, 5) for s in (-1, 1)], hoop((-6.6, 0, 0), UP, 0.8, 0.2, GUNLT, 10, 4))
    b = blade([(4.0, -1.55, 1.55, 0.55), (7.0, -1.7, 1.6, 0.55), (12.0, -1.7, 1.6, 0.5), (14.4, -0.75, 1.5, 0.42), (17.6, 0.75, 0.9, 0.05)], BLADE, EDGE, 0.34, 0.3, back=BLADEDK); b.add(*[facet(0, 0.7, 0.42, BLADEDK, BLADEDK, 4, 0.1, 0.5, (5.4 + 1.05 * i, -1.6, 0), (0, -1, 0)) for i in range(6)] if fine() else [])
    return dict(AmmoKnife=q, AmmoKnifeBlade=b)


def siege():
    q = pistol_grip(POLY, 5.4, 1.3); q.add(side([(-11, -3.2), (-12, 1.6), (-11, 6.6), (-8, 7.8), (3.0, 7.8), (4.6, 6.4), (4.6, -2.2), (2.6, -3.4)], 11.0, OD, 1.2), side([(-9, -1.4), (-9, 5.6), (1.6, 5.6), (1.6, -1.4)], 11.5, ODDK, 0.5))
    q.add(turned([(3.6, 6.6, IRONDK), (4.4, 7.3), (6.6, 7.3), (7.4, 6.4, GUN), (12, 6.6), (29, 7.2), (33, 8.0), (37, 9.7), (38.6, 10.2, GUNLT), (38.6, 8.2, HOT), (37.6, 7.4), (36, 6.6, VOID), (30, 5.6), (24, 0.05)], 26, (0, 0, 2.4), cap1=False))
    for x in (14.5, 26): q.add(turned([(x - 2.4, 6.8, IRONDK), (x - 2.0, 8.6), (x + 2.0, 8.8), (x + 2.4, 7.0)], 26, (0, 0, 2.4))); q.add(*[stud((x, 8.65 * math.cos(a), 2.4 + 8.65 * math.sin(a)), (0, math.cos(a), math.sin(a)), 0.7, BRASS) for a in ang(R(10, 6)) + 0.3])
    for a in ang(8): q.add(box((20.2, 0, 0), (3.4, 0.6, 0.5), on(IRON, 0.3), 0.15).move(0, 0, 7.0).turn('x', a + 0.4).move(0, 0, 2.4))
    q.add(turned([(-3.2, 0.05, IRONDK), (-3.2, 3.4), (-2.6, 4.2), (2.6, 4.2), (3.2, 3.4), (3.2, 0.05)], 18, (-4, -8.4, 2.0)), hoop((-0.7, -8.4, 2.0), X, 2.2, 0.45, BRASS, 16), tube(smooth_path([(-1.4, -8.4, 5.2), (3, -9.4, 7.4), (8, -7, 8.6), (10.6, -5, 7.4)], R(10, 6)), 0.8, RUBBER, 7))
    q.add(tube([(-7, 0, 7.6), (-7, 0, 11.0), (2, 0, 11.0), (2, 0, 7.6)], 0.85, IRON, 7, up=(0, 1, 0)), box((-2.5, 0, 11.0), (2.8, 1.2, 1.1), RUBBER, 0.4), tube([(-11.8, -3, 5), (-14.5, -3, 4.6), (-14.5, 3, 4.6), (-11.8, 3, 5)], 0.7, GUNLT, 6), side([(8, -4.4), (12, -4.8), (11.4, -9.6), (9.0, -9.6)], 2.8, RUBBER, 0.5), rail(-9.8, -7.6, 7.9), sight(30.5, 9.4, BRASS, RED))
    for s in (-1, 1):
        q.add(bolts([((x, s * 5.55, z), (0, s, 0)) for x, z in ((-10.2, -2), (-10.2, 6.2), (3.4, -1.8), (3.4, 6.2))], BRASS, 0.7)); q.add(*[side([(-8 + 3.2 * i, -0.2), (-6.4 + 3.2 * i, -0.2), (-4.8 + 3.2 * i, 1.6), (-6.4 + 3.2 * i, 1.6)], 0.12, hx(0xd99a2e, 0.3), 0, s * 5.8) for i in range(3)])
    return q


def breacher():
    q = stock(POLY, -10.5, -1.0, 4.4, 1.6, 5.4, 3.2); q.add(pistol_grip(POLY, 5.2, 1.2), side([(-1.6, -0.6), (-1.6, 4.6), (0.4, 6.0), (13, 6.0), (15, 4.8), (15, 0.6), (12, -0.6)], 6.4, GUN, 0.8), side([(1.6, 1.6), (1.6, 4.4), (8.6, 4.4), (8.6, 1.6)], 6.7, VOID, 0.2), side([(2.6, 1.9), (2.6, 4.1), (6.0, 4.1), (6.0, 1.9)], 6.8, BRASS, 0.2))
    q.add(barrel(14, 30.5, 2.5, BLUEST, 0, 3.2, 16, 0.78), turned([(26.4, 2.6, GUNDK), (26.8, 3.5), (32, 3.5), (33, 3.2), (33, 2.2, VOID), (30, 2.0)], 16, (0, 0, 3.2), cap1=False)); q.add(*[claw([(32.6, 3.0 * math.cos(a), 3.2 + 3.0 * math.sin(a)), (33.8, 3.0 * math.cos(a), 3.2 + 3.0 * math.sin(a)), (34.8, 2.8 * math.cos(a), 3.2 + 2.8 * math.sin(a))], 0.8, GUNLT, n=5, steps=3) for a in ang(8)])
    for x in (10.6, 17.4): q.add(turned([(x - 0.8, 3.5, CYAN), (x - 0.6, 3.75), (x + 0.6, 3.75), (x + 0.8, 3.5)], 14, (0, 0, 2.7)).scale(1, 1, 1.0))
    q.add(barrel(14, 27, 1.35, GUNDK, 0, -0.6, 10, 0.4), turned([(15.6, 1.6, RUBBER), (16.0, 2.4), (22.8, 2.4), (23.2, 1.6)], 12, (0, 0, -0.6)), *[turned([(x - 0.3, 2.5, GUNDK), (x + 0.3, 2.5)], 12, (0, 0, -0.6)) for x in np.linspace(17, 22, 5)], rail(0.8, 13, 6.1), sight(2.2, 6.6), sight(25, 5.6, GUNLT, RED), box((24.4, 0, 1.4), (0.7, 1.5, 3.2), IRONDK, 0.3))
    q.add(bolts([((x, s * 3.2, z), (0, s, 0)) for s in (-1, 1) for x, z in ((-0.6, 0.6), (-0.6, 4.4), (13.4, 0.8), (13.4, 4.8), (10, 0.2))])); return q


def defib():
    q = pistol_grip(POLY, 5.0, 1.2); q.add(side([(-7, -0.6), (-7.6, 2.6), (-6.4, 5.6), (3.6, 6.2), (4.6, 5.0), (4.6, -0.6)], 7.2, hx(0x49707a, 0.5), 0.9), side([(-5.6, 0.8), (-5.6, 4.4), (2.8, 4.4), (2.8, 0.8)], 7.5, CARD, 0.4))
    q.add(skin([np.array([(x, w * math.copysign(abs(math.cos(a)) ** 0.6, math.cos(a)), 2.6 + h * math.copysign(abs(math.sin(a)) ** 0.6, math.sin(a))) for a in ang(R(20, 10))]) for x, w, h in ((4, 4.6, 3.4), (5, 5.4, 4.0), (23, 5.4, 4.0), (27, 4.4, 3.2), (30, 3.0, 2.2))], hx(0x3f5f66, 0.5)))
    for s in (-1, 1):
        q.add(tube([(24, s * 4.4, 2.6), (28.4, s * 4.4, 2.6), (30.4, s * 4.2, 2.6)], [1.0, 1.0, 0.8], GUNLT, 9), turned([(-0.8, 0.05, GUNDK), (-0.8, 2.2, STEEL), (0.6, 2.4), (1.1, 1.8), (1.1, 0.05)], 14, (31.0, s * 4.2, 2.6)), tube(smooth_path([(1, s * 3.6, 5), (6, s * 5.8, 6.2), (16, s * 5.9, 6.0), (25, s * 4.6, 3.8)], R(12, 7)), 0.5, hx(0xb33a34, 0.4) if s > 0 else CARD, 6))
        q.add(plate([(-0.5, -1.6), (0.5, -1.6), (0.5, -0.5), (1.6, -0.5), (1.6, 0.5), (0.5, 0.5), (0.5, 1.6), (-0.5, 1.6), (-0.5, 0.5), (-1.6, 0.5), (-1.6, -0.5), (-0.5, -0.5)], 0.14, WHITE).turn('z', s * pi / 2).move(-1.4, s * 3.76, 2.6))
    q.add(box((-1.4, 0, 6.3), (3.4, 2.2, 0.6), GUNDK, 0.3), box((-1.4, 0, 6.95), (2.4, 1.4, 0.1), on(MINT, 0.5)), side([(14, -1.2), (18, -1.2), (17.2, -5.4), (14.8, -5.4)], 2.4, RUBBER, 0.4), tube([(-6.8, 2.2, 5), (-9.4, 2.2, 5.4), (-9.4, -2.2, 5.4), (-6.8, -2.2, 5)], 0.6, GUNLT, 6))
    c = skin([np.array([(x, w * math.copysign(abs(math.cos(a)) ** 0.6, math.cos(a)), 2.6 + h * math.copysign(abs(math.sin(a)) ** 0.6, math.sin(a))) for a in ang(R(20, 10))]) for x, w, h in ((-0.9, 5.4, 4.0), (-0.6, 5.95, 4.5), (0.6, 5.95, 4.5), (0.9, 5.4, 4.0))], CYAN); return dict(DefibCannon=q, DefibCoil=c)


def nano():
    q = pistol_grip(POLY, 4.8, 1.05); q.add(side([(-6.4, 0.2), (-6.8, 2.6), (-5.4, 4.8), (2.8, 4.8), (3.4, 0.0)], 4.8, hx(0x46564f, 0.5), 0.8), barrel(2.6, 22.6, 2.1, hx(0x56695f, 0.7), 0, 2.4, 14, 0.7), turned([(21.6, 2.2, GUNDK), (22.4, 2.7, hx(0x5f7a6e, 0.8)), (26, 4.3), (29.4, 6.0), (30.4, 6.2, GUNLT), (30.4, 5.3, CARD), (26, 3.2), (23.4, 0.05, on(MINT, 0.2))], 20, (0, 0, 2.4), cap1=False))
    q.add(turned([(-4.4, 0.05, GUNDK), (-4.4, 2.6), (-3.8, 3.3), (-3.0, 3.3, on(MINT, 0.2)), (3.0, 3.3, GUNDK), (3.8, 3.3), (4.4, 2.6), (4.4, 0.05)], 18, (4.2, -5.4, 2.0)), *[tube([(1.2, -5.4 + 3.5 * math.cos(a), 2 + 3.5 * math.sin(a)), (7.2, -5.4 + 3.5 * math.cos(a), 2 + 3.5 * math.sin(a))], 0.42, GUNLT, 5) for a in ang(5)], tube(smooth_path([(8.6, -5.4, 2.0), (12, -5.2, 2.4), (14, -3.4, 2.4), (15.4, -1.8, 2.4)], R(9, 5)), 0.75, RUBBER, 7))
    for x in (8, 12.5, 17): q.add(turned([(x - 0.8, 2.2, GUNDK), (x - 0.6, 2.75), (x + 0.6, 2.75), (x + 0.8, 2.2)], 14, (0, 0, 2.4)))
    for a in ang(R(8, 5)): d = np.array([0, math.cos(a), math.sin(a)]); q.add(tube([d * 2.7 + (22.6, 0, 2.4), d * 4.4 + (26, 0, 2.4), d * 6.15 + (29.8, 0, 2.4)], 0.32, GUNLT, 4))
    q.add(box((-1.6, 0, 5.0), (2.6, 1.0, 0.35), GUNDK, 0.15), cabochon((-2.8, 0, 5.3), UP, 0.8, MINT, GUNLT, 1.0), side([(11.6, 0.6), (15, 0.6), (14.4, -3.6), (12.2, -3.6)], 2.0, RUBBER, 0.4)); return q


def railspike():
    q = pistol_grip(POLY, 5.0, 1.15); q.add(side([(-11, -0.8), (-11.8, 2.4), (-10.4, 5.2), (1.8, 5.8), (3.0, 4.6), (3.0, -0.4)], 5.2, GUN, 0.8), side([(-9, 0.6), (-9, 4.0), (0.6, 4.0), (0.6, 0.6)], 5.5, GUNDK, 0.3))
    for s in (-1, 1):
        q.add(side([(0.6, 0.6), (0.6, 4.6), (30, 4.2), (36.6, 3.2), (39, 2.6), (36.6, 1.8), (30, 0.8)], 2.2, hx(0x6a7686, 1.0), 0.45, s * 3.7), box((18, s * 4.85, 2.5), (14, 0.14, 0.5), GUNDK)); q.add(*[box((x, s * 3.6, 2.5), (0.8, 1.7, 2.7), IRONDK, 0.3) for x in (6.5, 15, 23.5, 31)]); q.add(*[box((x + 4.2, s * 4.95, 2.5), (1.6, 0.1, 0.22), CYAN) for x in (6.5, 15, 23.5)])
    for x in (6.5, 15, 23.5, 31): q.add(tube([(x, -3.6, 4.6), (x, -1.8, 6.0), (x, 1.8, 6.0), (x, 3.6, 4.6)], 0.62, IRON, 6), tube([(x, -3.6, 0.2), (x, -1.8, -0.8), (x, 1.8, -0.8), (x, 3.6, 0.2)], 0.62, IRON, 6))
    q.add(tube([(-9.5, 0, 5.2), (-8.5, 0, 8.2), (-1.5, 0, 8.4), (0.5, 0, 5.6)], 0.7, IRON, 7, up=(0, 1, 0)), scope(-8, 0, 7.4, 0.95), side([(14, -0.6), (18, -0.6), (17, -4.8), (14.8, -4.8)], 2.4, RUBBER, 0.4), turned([(-13.8, 1.4, GUNLT), (-13.2, 2.0), (-11.4, 2.0)], 12, (0, 0, 2.4)), bolts([((x, s * 2.6, z), (0, s, 0)) for s in (-1, 1) for x, z in ((-10, 0.2), (-10, 4.4), (2, 0.4), (2, 4.6))]))
    s = turned([(-14, 1.5, GUNDK), (-13, 1.9), (-11, 1.9, STEEL), (-10.4, 1.15), (9, 1.15), (10.2, 1.7), (13.6, 0.05)], 8, (0, 0, 2.5)); s.add(*[turned([(x - 0.3, 1.2, GUNLT), (x, 1.55), (x + 0.3, 1.2)], 8, (0, 0, 2.5)) for x in np.linspace(-8, 6, R(6, 3))]); return dict(Railspike=q, RailspikeSpike=s)


def rocket_pod():
    q = pistol_grip(POLY, 5.2, 1.2, z=-2.6).move(0, 0, 0); q.add(side([(-7, -3.4), (-7.8, 0), (-7.8, 6), (-6.6, 8.4), (18.6, 8.4), (20.0, 7.4), (20.0, -2.4), (18.6, -3.4)], 16.4, OD, 1.3), side([(-5, -1.6), (-5, 6.6), (17, 6.6), (17, -1.6)], 16.9, ODDK, 0.5))
    for y in (-5.2, 0, 5.2):
        for z in (0.0, 5.0): q.add(turned([(19.6, 2.35, GUNLT), (20.6, 2.35), (20.6, 1.95, VOID), (19.0, 1.9)], 14, (0, y, z), cap1=False), turned([(17.6, 1.7, hx(0xb0402c, 0.4)), (19.4, 1.4), (20.4, 0.7), (20.9, 0.05)], 12, (0, y, z))); q.add(turned([(-8.6, 1.9, IRONDK), (-7.4, 1.6)], 12, (0, y, z)), turned([(-8.65, 0.05, VOID), (-8.62, 1.5)], 12, (0, y, z), cap0=False))
    for s in (-1, 1):
        q.add(box((6, s * 8.6, 7.4), (11.6, 0.14, 0.45), on(HOT.but(glow=False), 0.4)), *[side([(-4 + 3 * i, -0.8), (-2.6 + 3 * i, -0.8), (-1.2 + 3 * i, 0.8), (-2.6 + 3 * i, 0.8)], 0.14, hx(0xd99a2e, 0.3), 0, s * 8.55) for i in range(3)], bolts([((x, s * 8.25, z), (0, s, 0)) for x in (-6.4, 18.4) for z in (-2.2, 7.2)], BRASS, 0.6))
    for x in (1, 13): q.add(box((x, 0, 2.5), (0.9, 8.7, 6.3), IRONDK, 0.4))
    q.add(tube([(0, 0, 8.4), (0, 0, 11.4), (9, 0, 11.4), (9, 0, 8.4)], 0.75, IRON, 7, up=(0, 1, 0)), box((4.5, 0, 11.4), (2.8, 1.1, 1.0), RUBBER, 0.4), box((13, -4, 9.2), (2.2, 1.8, 0.9), GUNDK, 0.3), ball((15.4, -4, 9.2), (0.3, 1.1, 0.7), CYAN, 9, 5)); return q


def parts():
    r = dict(DoubleBarrel=double_barrel(), TwinRifle=twin_rifle(), Pistol=pistol(), SiegeCannon=siege(), SlugBreacher=breacher(), NanoSprayer=nano(), RocketPod=rocket_pod())
    for f in (scattergun, flak, riot, launcher, air_cannon, revolver, railgun, smg, bow, mech, ammo_knife, defib, railspike): r.update(f())
    return r

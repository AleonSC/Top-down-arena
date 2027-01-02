"""The Elementalist's weapons (weapons.py): engines of fire, water and wind in brass and violet leather, ice, storm and stone. What is lit takes its
live colour in the game. Frame: weapon_kit.py."""
from weapon_kit import *

VIO = hx(0x4a2f8f, 0.3); VIODK = hx(0x2a1a57, 0.25); COP = hx(0xa8613a, 0.9); COPDK = hx(0x6a3a22, 0.7); FIRE = lit(1.0, 0.56, 0.18); FIREHOT = lit(1.0, 0.88, 0.45); WATER = lit(0.25, 0.62, 1.0); WATERLT = lit(0.80, 0.95, 1.0); AQUA = lit(0.32, 0.84, 0.94)
ICE = hx(0x9fdcf2, 1.0); ICELT = hx(0xe9fbff, 1.0); ICEDK = hx(0x4c93bd, 0.9); ICEGL = lit(0.66, 0.92, 1.0); BOLT = lit(0.62, 0.88, 1.0); BOLTHOT = lit(0.95, 0.98, 1.0); GOLDL = lit(1.0, 0.86, 0.42); SUNHOT = lit(1.0, 0.97, 0.80); PALEW = hx(0xb9c7d2, 0.6); GREYW = hx(0x5a6470, 0.7)
ROCKM = hx(0x7d746a, 0.15); ROCKDK = hx(0x4a443e, 0.1); EARTH = hx(0xa87643, 0.15); EARTHDK = hx(0x5f452e, 0.1); AMBER = lit(1.0, 0.68, 0.28); CLOUD = hx(0x9aa8d0, 0.05); CLOUDLT = hx(0xcfd8f2, 0.05); CLOUDDK = hx(0x67749f, 0.05)
X = (1, 0, 0); UP = (0, 0, 1)


def flamethrower():
    q = pistol_grip(WOODDK, 5.0, 1.2); q.add(side([(-7, 0.0), (-7.4, 2.4), (-5.6, 4.8), (4.0, 4.8), (4.8, 3.6), (4.8, -0.2)], 5.2, GUN, 0.8), turned([(2.6, 2.4, BRASS), (3.2, 3.0), (4.8, 3.0), (5.4, 2.2, COP), (22, 2.2), (22.4, 2.6, BRASS), (23.4, 2.6)], 14, (0, 0, 2.4)))
    q.add(turned([(22.6, 2.4, COPDK), (24, 3.0, GUNDK), (26.2, 3.8), (28.2, 4.4, COP), (28.4, 3.6, VOID), (25.6, 2.2), (24.4, 0.05, on(FIRE, 0.2))], 16, (0, 0, 2.4), cap1=False), cage(6.4, 21, 3.1, BRASSDK, 8, 0.34).move(0, 0, 2.4)); q.add(*[hoop((x, 0, 2.4), X, 3.1, 0.4, BRASS, 16) for x in (6.4, 11.2, 16.0, 21.0)])
    q.add(turned([(-7.4, 0.05, BRASS), (-7.4, 2.0), (-6.6, 3.1, hx(0xb03a24, 0.6)), (6.4, 3.1), (7.2, 2.0, BRASS), (7.2, 1.0), (8.4, 1.0), (8.6, 0.05)], 16, (6.6, 7.0, 1.6)), *[hoop((x, 7.0, 1.6), X, 3.15, 0.36, BRASS, 16) for x in (2.6, 10.6)], box((6.6, 4.0, 1.8), (3.0, 1.6, 0.7), GUNDK, 0.3), tube(smooth_path([(15.0, 7.0, 1.6), (17.4, 6.6, 2.2), (17.6, 4.2, 2.8), (15.6, 2.2, 3.0)], R(9, 5)), 0.62, RUBBER, 6))
    q.add(cabochon((0.0, 0, 4.9), UP, 1.4, FIREHOT, BRASS, 1.0), turned([(-0.5, 0.05, BRASS), (-0.5, 1.5), (0.5, 1.5), (0.6, 1.2, WHITE), (0.6, 0.05)], 12).turn('y', -pi / 2).move(3.6, 0, 5.4), side([(12, 0.4), (16, 0.4), (15.4, -3.8), (12.8, -3.8)], 2.2, WOODDK, 0.45), tube([(25.4, 0, -1.2), (27.2, 0, -1.6), (28.8, 0, -0.2)], 0.45, BRASS, 6, up=(0, 1, 0)))
    q.add(bolts([((x, s * 2.6, z), (0, s, 0)) for s in (-1, 1) for x, z in ((-6, 0.8), (-5.6, 3.8), (3.6, 0.6))], BRASS))
    f = facet(0, 9, 1.7, FIRE, FIREHOT, 7, 0.4, 0.35); f.add(facet(0.4, 5.6, 1.0, FIREHOT, None, 6, 0.4, 0.35, (0, 0, 0.1))); return dict(Flamethrower=q, FlamePilot=f)


def water_gun():
    q = pistol_grip(VIO, 5.0, 1.2); q.add(side([(-6.8, 0.0), (-7.4, 2.6), (-5.4, 4.8), (3.4, 4.8), (4.4, 3.6), (4.4, -0.2)], 5.0, hx(0x23596f, 0.6), 0.8), turned([(3.4, 2.7, BRASS), (4.4, 2.7), (4.8, 2.2, hx(0x2a6f8a, 0.8)), (21, 2.0), (21.4, 2.5, BRASS), (22.6, 2.5), (23.2, 1.6), (26.0, 1.3), (26.4, 1.9), (28, 1.9), (28, 1.1, VOID), (25.6, 1.0)], 14, (0, 0, 2.4), cap1=False))
    q.add(bottle(6.6, 0, 8.0, 3.5, 11.0, WATERLT, on(AQUA, 0.05), BRASS), tube([(6.6, 0, 4.0), (6.6, 0, 5.2)], 1.3, BRASS, 8, up=(1, 0, 0)), turned([(-0.4, 0.05, BRASS), (-0.4, 1.0), (0.5, 1.0), (0.5, 0.05)], 10).turn('y', -pi / 2).move(6.6, 0, 11.8))
    q.add(turned([(9.6, 1.3, WOODDK), (10, 1.9, WOOD), (15.6, 1.9), (16, 1.3)], 12, (0, 0, -0.9)), *[turned([(x - 0.2, 1.95, WOODDK), (x + 0.2, 1.95)], 12, (0, 0, -0.9)) for x in (11.4, 12.8, 14.2)], tube([(4, 0, -0.9), (21, 0, -0.9)], 0.62, STEEL, 7), box((20.6, 0, 0.4), (0.7, 1.0, 1.6), BRASS, 0.3))
    for s in (-1, 1): q.add(tube(smooth_path([(-3.6, s * 2.5, 2.4), (0, s * 2.75, 3.4), (2.4, s * 2.7, 1.6), (4, s * 2.6, 2.6)], R(9, 5)), 0.35, BRASS, 5), *[leaf(3.4, 1.0, BRASS, None, 0.0, 0.4).turn('x', -s * pi / 2).turn('y', 0.5).move(-4.6, s * 2.6, 2.0)])
    return q


def gale_gun():
    q = pistol_grip(VIO, 5.0, 1.2); q.add(turned([(-2.0, 5.2, GREYW), (-1.6, 6.2), (1.6, 6.2), (2.0, 5.2), (2.0, 4.6, GUNDK), (0.6, 4.4), (0.6, 0.05, VOID)], 24, cap1=False).turn('y', -pi / 2).move(2, 0, 2.8), hoop((2, 0, 4.8), UP, 5.0, 0.55, BRASS, 24), side([(-8, 0.4), (-8.4, 2.6), (-6.6, 4.2), (-2, 4.2), (-2, 0.4)], 4.6, VIO, 0.7))
    q.add(turned([(7.0, 3.6, BRASS), (7.8, 3.6), (8.2, 2.6, PALEW), (24.6, 2.4), (25.0, 2.9, BRASS), (26, 3.0), (27, 3.4, GREYW), (29.4, 4.2), (29.4, 3.5, VOID), (25, 2.0), (24, 0.05)], 18, (0, 0, 2.6), cap1=False)); q.add(*[hoop((x, 0, 2.6), X, 2.6, 0.3, GREYW, 16, 4) for x in (11.5, 15.5, 19.5, 23.0)])
    for s in (-1, 1): q.add(tube(smooth_path([(8.4, s * 2.6, 3.8), (13, s * 3.6, 5.6), (17.4, s * 3.0, 6.4), (18.4, s * 2.2, 5.2), (16.6, s * 2.2, 5.0)], R(11, 6)), 0.38, BRASS, 5))
    q.add(side([(11, 0.6), (15, 0.6), (14.4, -3.8), (11.8, -3.8)], 2.2, WOODDK, 0.45), bolts([((2 + 5.7 * math.cos(a), 5.7 * math.sin(a), 4.9), UP) for a in ang(8)], BRASS, 0.5))
    f = ball((0, 0, 0), (1.3, 1.3, 0.9), BRASS, 10, 6)
    for a in ang(5): f.add(flat([(0.8, -0.7), (4.2, -1.6), (4.3, 0.9), (0.8, 0.7)], 0.22, PALEW).turn('x', 0.45).turn('z', a))
    f.add(*[tube([(-4.6 * math.cos(a), -4.6 * math.sin(a), 0.9), (4.6 * math.cos(a), 4.6 * math.sin(a), 0.9)], 0.2, BRASSDK, 4) for a in (0.0,)][:0]); return dict(GaleGun=q, GaleFan=f)


def frost_lance():
    q = shaft(0, 45, 1.75, hx(0x35527c, 0.7), (6, 21, 38), SILVER, 10); q.add(facet(0, 9, 2.7, ICE, ICELT, 6, 0.6, 0.6, (1.5, 0, 0), (-1, 0, 0)), grip(8, 19, 1.95, VIO, VIODK, 5, over=1.75), grip(24, 35, 1.95, VIO, VIODK, 5, over=1.75), turned([(41.0, 1.8, SILVER), (42.4, 3.4), (44.6, 3.8), (46.4, 2.6)], 12))
    for a in ang(6):
        d = np.array([0, math.cos(a), math.sin(a) * 0.55]); q.add(facet(0, 11 if abs(d[1]) > 0.9 else 7.0, 1.7 if abs(d[1]) > 0.9 else 1.2, ICE, ICELT, 5, 0.6, 0.45, (44.2, d[1] * 2.2, d[2] * 2.2), (0.55, d[1], d[2])))
    b = facet(0, 65, 5.4, ICE, ICELT, 6, 0.45, 0.45, (47, 0, 0)); b.v[:, 2] *= 0.6; b.add(facet(0, 26, 2.4, ICEDK, ICE, 5, 0.6, 0.5, (47, 3.2, 0.6), (1, 0.16, 0.03)), facet(0, 22, 2.2, ICEDK, ICE, 5, 0.6, 0.5, (47, -3.2, 0.5), (1, -0.18, 0.02)), facet(0, 15, 1.7, ICE, ICELT, 5, 0.6, 0.5, (48, 1.0, 2.0), (1, 0.05, 0.16)))
    for s in (-1, 1): b.add(tube([(50, 0, s * 2.6), (72, 0, s * 3.1), (92, 0, s * 1.7)], [0.6, 0.55, 0.15], ICEGL, 4))
    q.add(b); e = facet(0, 100, 4.2, ICE, ICELT, 6, 0.3, 0.5); e.v[:, 2] *= 0.6; return dict(FrostLance=q, FrostTip=e)


def storm_hammer():
    q = shaft(-20, 10, 1.35, WOOD, (-6.5, 1.5), BRASS, 10); q.add(grip(-18.4, -7.4, 1.4, hx(0x2c2118, 0.2), hx(0x5a4030, 0.2), 5, over=1.3), turned([(-24.5, 0.05, STEEL), (-23.6, 1.5), (-22, 2.1, BRASS), (-20.4, 2.1), (-19.6, 1.4)], 12), hoop((-25.6, 0, 0), (0, 1, 0), 1.4, 0.36, BRASS, 12, 4))  # (the handle as thick as a fist closes round: drawn 1.7 times this size)
    M = hx(0x66728a, 0.95); DK = hx(0x2f3848, 0.8); LTM = hx(0x9caac0, 1.0); q.add(box((16, 0, 0), (6.2, 10.4, 6.0), M, 1.0))
    for s in (-1, 1):
        q.add(box((16, s * 11.6, 0), (7.6, 1.6, 7.2), DK, 1.1), box((16, s * 13.4, 0), (6.4, 0.8, 6.0), LTM, 0.9), box((16, s * 8.2, 0), (6.9, 0.8, 6.7), BRASS, 0.4))
        q.add(*[stud((16 + x * 5.6, s * 11.6, z), (0, 0, k), 0.8, BRASS, 0.6) for x in (-1, 1) for k, z in ((1, 7.1), (-1, -7.1))], tube([(16, s * 13.9, 4.0), (17.8, s * 14.3, 1.0), (14.4, s * 14.3, 0.6), (16, s * 13.9, -4.0)], 0.4, BOLT, 4))
    q.add(turned([(8.6, 2.6, BRASS), (9.2, 3.4), (10.4, 3.4), (10.8, 2.6)], 12), turned([(21.6, 3.0, BRASS), (22.6, 3.0), (23.6, 1.6), (25.6, 0.05)], 10))
    g = box((16, 0, 0), (6.45, 2.2, 6.25), BOLT, 0.5)
    for k in (-1, 1): g.add(tube([(17.8, 0.4, 6.4 * k), (15.4, -0.9, 6.4 * k), (16.8, 0.9, 6.4 * k), (14.2, -0.4, 6.4 * k)], 0.5, BOLTHOT, 4), *[tube([(16 + 3 * x, s * 3.4, 6.1 * k), (16 + 3 * x, s * 6.6, 6.1 * k)], 0.34, BOLT, 4) for x in (-1, 0, 1) for s in (-1, 1)])
    return dict(StormHammer=q, StormRunes=g)


def orbs():
    sun = ball((0, 0, 0), 4.6, SUNHOT, 14, 9); sun.add(*[claw([d * 4.2, d * 6.0 + np.cross(d, UP) * 0.7, d * 8.2 + np.cross(d, UP) * 0.4], 1.25, GOLDL, n=5, steps=4) for d in [np.array([math.cos(a), math.sin(a), 0.0]) for a in ang(8)]])
    ring = hoop((0, 0, 0), UP, 9.4, 0.62, GILT, 30, 6); ring.add(*[ball((9.4 * math.cos(a), 9.4 * math.sin(a), 0), 1.1, GILT, 8, 5) for a in ang(4)], *[gem((9.4 * math.cos(a), 9.4 * math.sin(a), 0.7), UP, 0.8, 1.2, GOLDL, 0.8, GILTDK, X) for a in ang(4) + pi / 4])
    fire = ball((0, 0, 0), 4.3, FIREHOT, 12, 8)
    for i in range(R(11, 6)): f = (i + 0.5) / R(11, 6); z = 1 - 2 * f; a = i * 2.4; d = np.array([math.cos(a) * math.sqrt(1 - z * z), math.sin(a) * math.sqrt(1 - z * z), z]); fire.add(claw([d * 3.0, d * 5.6 + np.cross(d, UP) * 1.4, d * 7.6 + np.cross(d, UP) * 3.6 + (0, 0, 1.2)], 2.0, FIRE, n=6, steps=5))
    water = ball((0, 0, 0), 5.8, WATER, 16, 11); water.add(ball((1.9, -2.4, 3.6), (1.9, 1.2, 0.9), on(WATERLT, 0.6), 9, 6), *[swirl(7.4 + 0.5 * i, 0.42, WATERLT, 0.75, i * 1.57, 1.4 * (-1) ** i, tilt=0.25 * (-1) ** i) for i in range(4)], *[ball((8.6 * math.cos(a), 8.6 * math.sin(a), 1.5 * math.sin(3 * a)), 0.75, WATERLT, 7, 5) for a in (0.7, 2.9, 5.0)])
    earth = rock((0, 0, 0), 6.6, EARTH, 4, 26, edge=hx(0xd2a368, 0.15)); t = earth.tree(); q = Part()
    for pts in ([(-0.6, 0.3, 1), (0.1, 0.1, 1), (0.7, -0.3, 1), (1.3, 0.2, 0.7)], [(0.1, 0.1, 1), (0.0, 0.9, 0.8), (-0.4, 1.5, 0.4)], [(0.7, -0.3, 1), (0.5, -1.2, 0.6)]):
        q.add(tube([np.array((t.ray_cast(Vector(np.array(p) * 12), Vector(-np.array(p)))[0] or Vector(np.array(p) * 5))[:]) for p in pts], 0.55, on(AMBER, 0.8), 4))
    wind = ball((0, 0, 0), 2.4, WATERLT, 10, 7); wind.add(*[swirl(4.0 + 1.3 * i, 0.62, lit(0.76, 0.95, 1.0), 0.75, i * 2.1, 2.0, tilt=(0.5, -0.4, 0.15)[i]) for i in range(3)])
    spark = ball((0, 0, 0), 2.4, BOLTHOT, 9, 6)
    for i in range(7):
        z = 1 - 2 * (i + 0.5) / 7; a = i * 2.4; d = np.array([math.cos(a) * math.sqrt(1 - z * z), math.sin(a) * math.sqrt(1 - z * z), z]); n = unit(np.cross(d, (0.3, 0.2, 1))); spark.add(tube([d * 2, d * 4 + n * 1.5, d * 5.4 - n * 1.1, d * 7.4 + n * 0.9, d * 9.0], [0.5, 0.45, 0.4, 0.3, 0.05], BOLT if i % 2 else BOLTHOT, 4))
    return dict(OrbSun=sun, OrbRing=ring, OrbFire=fire, OrbWater=water, OrbEarth=earth, EarthCracks=q, EarthChip=rock((0, 0, 0), 1.5, EARTHDK, 7, 12), OrbWind=wind, OrbSpark=spark)


def lightning_rods():
    # the Chain Light's rod (its three prongs' balls at 18 to 20) and the Arc Lightning's fork (its tines' ends at 16, 4 to each side)
    q = grip(-6.4, 3.0, 1.4, VIO, VIODK, 5); q.add(turned([(-9, 0.05, BRASS), (-8.4, 1.4), (-7.2, 1.9), (-6.2, 1.4)], 10), turned([(2.8, 1.4, BRASS), (3.6, 2.2), (4.6, 2.2), (5.2, 1.5, STEEL), (7.4, 1.1)], 12), *[turned([(x - 0.35, 1.5, COP), (x + 0.35, 1.5)], 12) for x in (5.6, 6.4, 7.2)])
    for y, x, z in ((-5, 18, -0.5), (0, 20, 2.0), (5, 18, -0.5)): q.add(tube(smooth_path([(6.6, 0, 0), (9.6, y * 0.75, z * 0.8), (x - 1, y, z)], R(7, 4)), [0.85, 0.75, 0.6][0], STEEL, 6), ball((x, y, z), 1.5, BRASS, 10, 6), ball((x + 0.7, y, z + 0.5), 1.15, BOLTHOT, 8, 5))
    f = grip(-4.0, 3.2, 1.6, VIO, VIODK, 4); f.add(ball((-5.2, 0, 0), 1.9, BRASS, 10, 6), box((4.0, 0, 0), (1.3, 4.6, 1.5), BRASS, 0.5), cabochon((4.0, 0, 1.4), UP, 1.3, BOLT, BRASSDK, 1.0))
    for s in (-1, 1): f.add(tube([(4.6, s * 3.4, 0), (8, s * 4.6, 0), (12, s * 4.4, 0), (16, s * 4.0, 0)], [1.2, 1.0, 0.85, 0.5], STEEL, 7), *[turned([(x - 0.5, 1.35, COP), (x + 0.5, 1.35)], 10, (0, s * 4.55, 0)) for x in (7.0, 8.6, 10.2)], ball((16.4, s * 4.0, 0), 1.35, BOLTHOT, 9, 6))
    arc = tube([(16.4, -4, 0), (19.6, -2.2, 0.8), (16.8, -0.4, -0.6), (20.0, 1.2, 0.6), (16.4, 4, 0)], 0.55, BOLTHOT, 4); arc3 = tube([(18.6, -5, 0), (21.6, -2.4, 0.8), (20.6, 0, 2.2), (22, 2.4, 0.6), (18.6, 5, 0)], 0.5, BOLTHOT, 4); return dict(ChainRod=q, ArcFork=f, ForkArc=arc, RodArc=arc3)


def nimbus():
    q = tube(smooth_path([(-9, 0, 0), (-3, 0, 0.3), (5, 0, -0.2), (13.4, 0, 0.6)], R(10, 6)), np.linspace(1.35, 0.9, R(10, 6)), WOOD, 8); q.add(grip(-4, 3.4, 1.5, VIO, VIODK, 4, over=1.25), ball((-9.6, 0, 0), 1.5, GILT, 9, 6), turned([(11.6, 1.0, GILT), (12.4, 1.9), (13.6, 1.9), (14.6, 1.0)], 10), *[tube(smooth_path([(13.4, 0, 0.6), (15.6, s * 3.0, 0.4), (18.6, s * 3.6, -0.6)], R(6, 4)), 0.42, GILT, 5) for s in (-1, 1)])
    c = Part().add(*[ball((x, y, z), r, m, 12, 8) for x, y, z, r, m in ((-4.4, -2.4, 0, 4.6, CLOUD), (0.2, 2.6, -0.4, 5.0, CLOUDDK), (2.6, -3.0, 0.8, 4.4, CLOUDLT), (-0.8, -0.4, 2.8, 4.4, CLOUDLT), (5.0, 1.6, 0.2, 3.6, CLOUD), (-5.2, 2.6, 0, 3.4, CLOUDDK))]); c.v[:, 2] *= 0.8
    b = tube([(1, 3.6, -1.4), (-0.6, 5.2, -5.0), (2.0, 5.0, -5.6), (0.2, 6.6, -10.4)], [1.0, 0.9, 0.7, 0.05], GOLDL, 4); return dict(NimbusWand=q, NimbusCloud=c, NimbusBolt=b)


def stones():
    s = rock((0, 0, 0), (7.4, 5.4, 4.4), ROCKM, 11, 22, edge=hx(0xb3a798, 0.15)); s.add(rock((5.6, 0.4, 0.2), (5.4, 2.6, 2.2), ROCKDK, 5, 14)); t = s.tree()
    for pts in ([(-0.9, -0.2, 1), (-0.1, 0.3, 1), (0.6, -0.2, 1), (1.6, 0.1, 0.8)], [(-0.1, 0.3, 1), (-0.3, 1.2, 0.6)]): s.add(tube([np.array((t.ray_cast(Vector(np.array(p) * 14), Vector(-np.array(p)))[0] or Vector(np.array(p) * 4))[:]) for p in pts], 0.5, on(AMBER, 0.8), 4))
    return dict(StoneChunk=s, IceShard=facet(-4.0, 6.0, 2.1, ICE, ICELT, 6, 0.1, 0.35), IceRing=hoop((0, 0, 0), UP, 11, 0.24, ICEGL, 34, 4))


def parts():
    r = dict(WaterGun=water_gun())
    for f in (flamethrower, gale_gun, frost_lance, storm_hammer, orbs, lightning_rods, nimbus, stones): r.update(f())
    return r

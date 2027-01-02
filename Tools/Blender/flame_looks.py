"""MOCKUP: what the Flamethrower's two new looks hold and throw (Docs/FlamethrowerRework.md), for Tools/Preview/ShotFlameMock.cs; not in the game.

  python flame_looks.py <folder>      QUICK=1: only the finest level; writes WeaponsFlameMock.bytes
DrakeGun, DrakeJaw (its hinge at 0), DrakeLit (the fire seen in it: a live colour)    the Forge Drake, held: weapon_kit.py's frame, its mouth at x = 35
EmberDrake, EmberJaw (its hinge at 0)                                                 the ball it breathes: a head of fire under burnt plates, its middle at 0
SunRing, SunLit                                                                       the Sunspiral's ring, facing along x, 10 in radius; its runes
TideGun/Jaw/Head/HeadJaw, MoonRing                                                    the same for the Water Gun: a finned sea drake, a silver ring of curling waves
GustGun/Jaw/Head/HeadJaw, WindRing                                                    the same for the Gale Gun: a feathered wind drake, a jade ring of swept blades"""
import os, sys
from weapon_kit import *
from ability_kit import horn, teeth, lamp, shine, darker, lighter

FE = hx(0x3b3a42, 0.85); FEDK = hx(0x1d1c22, 0.6); FELT = hx(0x6a6670, 0.95); CU = hx(0xb5592c, 0.95); CUDK = hx(0x6d3018, 0.8); HOT = lit(1.0, 0.56, 0.16); HOTTER = lit(1.0, 0.88, 0.45); CHAR = hx(0x2a1a18, 0.35); CHARLT = hx(0x5c2a1c, 0.5); BONEY = hx(0xe6c894, 0.5)
SEA = hx(0x1f5f78, 0.9); SEADK = hx(0x12303f, 0.65); PEARL = hx(0xd8ecea, 0.9); CORAL = hx(0xe07a66, 0.6); AQUA = lit(0.35, 0.92, 1.0); AQUALT = lit(0.85, 1.0, 1.0); WATER = lit(0.10, 0.46, 0.80, ink=True); WATERDK = hx(0x0d3560, 0.5)
JADE = hx(0x4f9a84, 0.85); JADEDK = hx(0x24493f, 0.6); IVO = hx(0xeef0e2, 0.6); MINT = lit(0.66, 1.0, 0.84); MINTLT = lit(0.94, 1.0, 0.96); WIND = lit(0.50, 0.84, 0.72, ink=True); WINDLT = lit(0.86, 1.0, 0.94); SILVER = hx(0xc9d3e2, 1.0); SILVERDK = hx(0x6d7890, 0.9)
X = (1, 0, 0); UP = (0, 0, 1); MID = 3.6


def blade(pts, wide, thin, m, n=8):
    """A flat leaf along a path, widest a third of the way: a fin or a feather, standing up (`wide` in z)."""
    k = len(pts) - 1; w = [max(0.12, math.sin(math.pi * min(1.0, 0.18 + 0.82 * i / k))) for i in range(k + 1)]
    return sweep(pts, [thin] * (k + 1), [wide * x for x in w], m, n, steps=R(4 * k, 2 * k))


def crest(kind, m, tip):
    """What a skull wears in place of horns: a sea drake's fins or a wind drake's feathers."""
    q = Part()
    for w in (-1, 1):
        for i in range(4 if kind == 'fin' else 5):
            a = i / 3.0
            if kind == 'fin': q.add(blade([(2.5 - 0.6 * i, w * 4.2, 1.0 + 1.5 * i), (-1.8 - 0.8 * i, w * (6.8 - 0.5 * i), 1.2 + 2.9 * i), (-6.4 - 0.9 * i, w * (8.2 - 1.1 * i), 1.4 + 4.3 * i)], 1.9, 0.3, m if i % 2 else tip), horn([(2.6 - 0.6 * i, w * 4.3, 1.0 + 1.5 * i), (-2.0 - 0.8 * i, w * (7.0 - 0.5 * i), 1.3 + 2.9 * i), (-7.6 - 0.9 * i, w * (8.8 - 1.1 * i), 1.5 + 4.6 * i)], 0.42, tip, IVORY, 5, 8))
            else: q.add(blade([(3.4 - 0.7 * i, w * (4.3 - 0.3 * i), 1.6 + 1.3 * i), (-3.0 - 0.8 * i, w * (6.4 - 0.5 * i), 2.6 + 2.0 * i), (-10.5 - 1.4 * i, w * (6.8 - 0.9 * i), 3.4 + 2.9 * i)], 1.25, 0.34, tip if i % 2 else m))
    if kind == 'fin': return q.add(*[blade([(6.0 - 3.2 * i, 0, 6.3 + 0.3 * i), (4.0 - 3.2 * i, 0, 9.0 + 0.9 * i), (1.0 - 3.4 * i, 0, 10.8 + 1.2 * i)], 1.7, 0.3, tip if i % 2 else m) for i in range(3)])
    return q.add(*[blade([(5.0 - 2.0 * i, 0, 6.4 + 0.3 * i), (0.0 - 2.4 * i, 0, 9.4 + 0.8 * i), (-7.0 - 2.8 * i, 0, 10.6 + 1.9 * i)], 1.2, 0.36, tip if i % 2 else m) for i in range(3)])


def skull_top(m, edge, n=18, s=1.0, eye=None, wear=None, wears=None):
    """The drake's head above its mouth, x 0 (the back) to 17 (the snout), its mouth's roof at z 0."""
    st = [(0, 4.3, 4.4, 2.0), (3, 4.9, 4.9, 2.4), (6, 4.5, 4.2, 2.3), (9, 3.3, 2.9, 1.7), (13, 2.8, 2.2, 1.4), (16, 2.5, 2.0, 1.5), (17.4, 1.5, 1.2, 1.3)]
    q = sweep([(x, 0, z) for x, _, _, z in st], [a for _, a, _, _ in st], [b for _, _, b, _ in st], m, n, p=2.6, steps=R(16, 6)).warp(lambda x, y, z: (x, y, max(z, -0.5 - 0.05 * x)))
    for w in (-1, 1):
        if not wear: q.add(horn([(4.0, w * 3.2, 5.6), (0.0, w * 5.4, 8.6), (-6.0, w * 6.4, 10.4), (-12.5, w * 5.2, 13.6)], 1.7, edge, BONEY, 9, 12, 6, darker(edge, 0.4)), horn([(1.6, w * 4.5, 1.6), (-2.6, w * 7.0, 1.4), (-8.0, w * 7.8, 3.0)], 1.15, edge, BONEY, 7, 9), horn([(2.4, w * 4.4, 4.2), (-1.8, w * 6.6, 5.0), (-6.2, w * 7.2, 7.0)], 0.9, edge, BONEY, 7, 8))
        q.add(sweep([(3.0, w * 4.4, 5.3), (6.6, w * 3.9, 5.7), (10.2, w * 2.4, 4.0)], [1.0, 1.25, 0.4], [0.8, 0.9, 0.35], on(edge, 0.5), 8, steps=R(8, 4)))  # the brow
        q.add(ball((15.8, w * 1.35, 3.1), (1.2, 0.85, 0.7), on(edge, 0.5), 9, 6), ball((16.6, w * 1.4, 3.1), (0.6, 0.45, 0.4), on(VOID, 1.0), 7, 5))
        q.add(lamp((7.0, w * 3.55, 3.9), (1.25, 0.75, 0.85), eye or HOTTER, (0.35, w, 0.25), edge, VOID))
        q.add(horn([(15.4, w * 2.0, 0.5), (15.9, w * 2.2, -2.0), (15.1, w * 2.1, -4.0)], 0.75, BONEY, IVORY, 6, 6), *[horn([(x, w * y, 0.3), (x + 0.1, w * y, -l)], 0.5, BONEY, IVORY, 5, 4) for x, y, l in ((13.0, 2.6, 1.7), (11.0, 2.9, 2.2), (9.0, 3.1, 1.6), (7.0, 3.7, 1.5))])
    if wear: return q.add(crest(wear, *wears))
    return q.add(*[horn([(x, 0, z), (x - 1.0, 0, z + h * 0.7), (x - 2.8, 0, z + h)], 0.8, edge, BONEY, 6, 6) for x, z, h in ((5.0, 6.6, 3.0), (2.0, 7.1, 3.8), (-1.0, 6.4, 4.2))])


def skull_jaw(m, edge, n=16, tongue=None):
    """Its lower jaw from the hinge, x 0 to 15."""
    st = [(-1, 3.4, 1.7, -0.6), (3, 3.9, 1.8, -1.0), (7, 3.0, 1.5, -0.9), (11, 2.5, 1.2, -0.7), (14.4, 2.1, 1.1, -0.4), (15.4, 1.0, 0.6, -0.1)]
    q = sweep([(x, 0, z) for x, _, _, z in st], [a for _, a, _, _ in st], [b for _, _, b, _ in st], m, n, p=2.6, steps=R(13, 6)).warp(lambda x, y, z: (x, y, min(z, 0.15)))
    for w in (-1, 1): q.add(horn([(13.4, w * 1.6, 0.0), (13.9, w * 1.8, 1.7), (13.2, w * 1.7, 3.0)], 0.6, BONEY, IVORY, 6, 5), *[horn([(x, w * y, 0.0), (x, w * y, l)], 0.42, BONEY, IVORY, 5, 4) for x, y, l in ((11.4, 2.0, 1.4), (9.4, 2.3, 1.7), (7.4, 2.6, 1.3))], horn([(1.0, w * 3.4, -1.0), (-2.6, w * 5.0, -2.2), (-6.0, w * 5.2, -2.0)], 0.9, edge, BONEY, 6, 7))
    return q.add(horn([(12.0, 0, -1.4), (11.0, 0, -3.6), (8.6, 0, -4.8)], 0.8, edge, BONEY, 6, 6), sweep([(2, 0, 0.1), (7, 0, 0.5), (11.6, 0, 0.7)], [1.5, 1.4, 0.4], [0.4, 0.4, 0.2], on(tongue or HOT, 0.6), 8, steps=R(7, 4)))


def drake_gun(FE=FE, FEDK=FEDK, CU=CU, CUDK=CUDK, BRASS=BRASS, BRASSDK=BRASSDK, GRIP=WOODDK, eye=None, wear=None, wears=None):
    """In iron and copper, or a variant's own."""
    q = pistol_grip(GRIP, 5.2, 1.3)
    q.add(turned([(-11.0, 1.4, FEDK), (-10.4, 3.6), (-9.0, 4.6, FE), (-7.6, 5.0, BRASS), (-6.6, 5.0, FE), (4.4, 5.0, BRASS), (5.4, 5.0), (6.2, 4.2, FEDK), (7.4, 3.6)], 18, (0, 0, MID)))  # the firebox
    q.add(*[hoop((x, 0, MID), X, 5.05, 0.34, BRASSDK, 20) for x in (-3.0, 0.8)], bolts([((x, 5.0 * math.cos(a), MID + 5.0 * math.sin(a)), (0, math.cos(a), math.sin(a))) for x in (-7.1, 4.9) for a in np.arange(9) * tau / 9], FELT, 0.5))
    for i, x in enumerate((7.6, 10.4, 13.2, 15.8)):  # the neck: plates lapping over each other
        r = 4.3 - 0.22 * i; q.add(turned([(x - 0.4, r * 0.8, FEDK), (x, r, FE if i % 2 else CU), (x + 2.0, r * 0.94), (x + 3.0, r * 0.76, FEDK)], 16, (0, 0, MID)), horn([(x + 1.8, 0, MID + r - 0.4), (x + 0.4, 0, MID + r + 2.4), (x - 1.8, 0, MID + r + 3.6)], 0.95, BRASS, BONEY, 7, 7))
    q.add(skull_top(FE, CUDK, eye=eye, wear=wear, wears=wears).move(17.6, 0, MID + 0.6))
    q.add(turned([(-8.6, 0.05, BRASS), (-8.6, 1.3), (-8.0, 2.4), (-6.8, 3.4, CU), (4.2, 3.4), (5.6, 2.4, BRASS), (6.2, 1.2), (8.2, 1.2), (8.4, 0.05)], 18, (0, 8.0, 2.4)), *[hoop((x, 8.0, 2.4), X, 3.45, 0.4, BRASS, 18) for x in (-4.8, 2.4)], box((-4.8, 5.2, 2.6), (1.2, 1.2, 0.9), FEDK, 0.3), box((2.4, 5.2, 2.6), (1.2, 1.2, 0.9), FEDK, 0.3))  # the bottle on its right
    q.add(tube(smooth_path([(8.0, 8.0, 2.4), (11.6, 8.2, 1.6), (13.8, 6.4, 1.2), (13.6, 3.8, 2.4)], R(10, 5)), 0.75, RUBBER, 7), turned([(-0.5, 0.05, BRASS), (-0.5, 1.7), (0.5, 1.7), (0.6, 1.35, IVORY), (0.6, 0.05)], 12).turn('y', -pi / 2).move(-1.0, 8.0, 6.1))
    for y in (-2.0, 2.0): q.add(tube(smooth_path([(-6.4, y, MID + 4.2), (-8.4, y * 1.2, MID + 7.0), (-12.6, y * 1.6, MID + 8.6)], R(8, 4)), [1.15] * R(8, 4), CUDK, 9), hoop((-12.8, y * 1.62, MID + 8.7), (-4.2, 0.4 * y / 2, 1.6), 1.25, 0.34, BRASS, 12))  # two flues
    return q.add(side([(9.6, 0.6), (15.6, 0.6), (14.8, -3.6), (10.6, -3.6)], 2.6, GRIP, 0.5))


def drake_lit():
    """The grates in its sides, its flues, and its throat."""
    q = Part()
    for s in (-1, 1): q.add(*[box((x, s * 5.0, MID + z), (0.42, 0.34, 1.5 - 0.12 * abs(x + 1.1)), on(HOT, 1.2), 0.1) for z in (1.4,) for x in (-5.4, -4.2, -1.9, -0.5, 2.0, 3.2)])
    q.add(*[box((x, 0, MID + 5.0), (0.42, 1.7, 0.3), on(HOT, 1.2), 0.1) for x in (-5.4, -4.2, -1.9, -0.5, 2.0, 3.2)], *[ball((-12.9, y * 1.62, MID + 8.75), (0.5, 1.0, 1.0), on(HOT, 1.4), 9, 6) for y in (-2.0, 2.0)])
    return q.add(ball((21.0, 0, MID + 0.2), (4.0, 2.9, 1.5), on(HOTTER, 0.4), 12, 8))


def ember_drake(m=lit(1.0, 0.46, 0.10, ink=True), neck=lit(1.0, 0.36, 0.06), CHAR=CHAR, CHARLT=CHARLT, quill=lit(1.0, 0.5, 0.12), quills=lit(1.0, 0.9, 0.5), **kw):
    q = skull_top(m, CHAR, **kw)
    q.add(sweep([(-9, 0, 0.6), (-4, 0, 1.2), (1, 0, 1.6)], [2.4, 3.9, 4.2], [2.2, 3.5, 4.0], neck, 14, steps=R(8, 4)))
    q.add(sweep([(4.0, 0, 7.05), (8, 0, 4.9), (12, 0, 3.75), (15.6, 0, 3.55)], [2.6, 2.1, 1.7, 1.1], [0.45, 0.4, 0.4, 0.3], on(CHARLT, 0.9), 10, steps=R(10, 5)))  # the plate down its snout
    for w in (-1, 1): q.add(sweep([(1.0, w * 4.9, 2.2), (5.0, w * 4.5, 1.6), (9.0, w * 3.3, 1.1)], [0.5, 0.6, 0.25], [1.5, 1.2, 0.4], on(CHARLT, 0.9), 8, steps=R(8, 4)), *[horn([(-1.0 - 3 * i, w * (4.0 - 0.5 * i), 3.2), (-4.0 - 3 * i, w * (6.6 - 0.5 * i), 4.6), (-8.0 - 3 * i, w * (7.0 - 0.6 * i), 5.0)], 1.0, quill, quills, 6, 7) for i in range(3)])
    return q


def sun_ring():
    q = Part().add(hoop((0, 0, 0), X, 10.0, 0.62, GILT, 48, 7, 0.8), hoop((0, 0, 0), X, 7.2, 0.4, GILT, 40, 6), *[hoop((0, 0, 0), X, 8.6, 0.16, GILTDK, 40, 4)])
    for i in range(12):  # the sun's points, long and short
        a = i * tau / 12; d = np.array([0, math.cos(a), math.sin(a)]); t = np.array([0, -math.sin(a), math.cos(a)]); l = 5.4 if i % 2 == 0 else 3.0; w = 0.9 if i % 2 == 0 else 0.7
        q.add(horn([d * 10.2, d * (10.2 + l * 0.55) + t * (0.9 if i % 2 == 0 else 0.0), d * (10.2 + l)], w, GILT, lit(1.0, 0.93, 0.62) if i % 2 == 0 else GILT, 6, 7))
        if i % 3 == 0: q.add(tube([d * 7.2, d * 10.0], 0.34, GILT, 6), stud(d * 8.6 + np.array([0.3, 0, 0]), X, 0.9, hx(0xc23a2a, 1.0), 1.2), stud(d * 8.6 - np.array([0.3, 0, 0]), (-1, 0, 0), 0.9, hx(0xc23a2a, 1.0), 1.2))
    return q


def sun_lit():
    q = Part()
    for i in range(12):
        if i % 3 == 0: continue
        a = i * tau / 12; d = np.array([0, math.cos(a), math.sin(a)]); t = np.array([0, -math.sin(a), math.cos(a)])
        q.add(tube([d * 7.9 - t * 0.7, d * 9.4, d * 7.9 + t * 0.7], 0.24, on(HOTTER, 0.8), 5), tube([d * 7.8, d * 8.5], 0.24, on(HOTTER, 0.8), 5))
    return q


def moon_ring():
    """Silver, with waves curling off it all one way and a crescent in the middle of its top."""
    q = Part().add(hoop((0, 0, 0), X, 10.0, 0.62, SILVER, 48, 7, 0.8), hoop((0, 0, 0), X, 7.2, 0.4, SILVER, 40, 6), hoop((0, 0, 0), X, 8.6, 0.16, SILVERDK, 40, 4))
    for i in range(8):
        a = i * tau / 8; d = lambda b: np.array([0, math.cos(a + b), math.sin(a + b)])
        q.add(horn([d(-0.10) * 10.2, d(0.06) * 13.4, d(0.30) * 15.0, d(0.50) * 14.2, d(0.53) * 12.9], 1.05, SILVER, AQUALT, 7, 12), stud(d(0.0) * 8.6 + np.array([0.3, 0, 0]), X, 0.75, PEARL, 1.1), stud(d(0.0) * 8.6 - np.array([0.3, 0, 0]), (-1, 0, 0), 0.75, PEARL, 1.1))
    return q


def wind_ring():
    """Jade and ivory, its blades swept back like a pinwheel's."""
    q = Part().add(hoop((0, 0, 0), X, 10.0, 0.58, JADE, 48, 7, 0.8), hoop((0, 0, 0), X, 7.2, 0.36, IVO, 40, 6), hoop((0, 0, 0), X, 8.6, 0.16, JADEDK, 40, 4))
    for i in range(9):
        a = i * tau / 9; d = lambda b: np.array([0, math.cos(a + b), math.sin(a + b)])
        q.add(horn([d(0.0) * 10.1, d(0.20) * 12.4, d(0.48) * 14.6, d(0.84) * 16.4], 1.15, JADE if i % 3 else IVO, MINTLT, 7, 10))
        if i % 3 == 0: q.add(stud(d(0.0) * 8.6 + np.array([0.3, 0, 0]), X, 0.8, IVO, 1.1), stud(d(0.0) * 8.6 - np.array([0.3, 0, 0]), (-1, 0, 0), 0.8, IVO, 1.1))
    return q


def parts():
    sea = dict(eye=AQUALT, wear='fin'); gust = dict(eye=MINTLT, wear='feather')
    return dict(DrakeGun=drake_gun(), DrakeJaw=skull_jaw(FE, CUDK), DrakeLit=drake_lit(), EmberDrake=ember_drake(), EmberJaw=skull_jaw(lit(1.0, 0.42, 0.09, ink=True), CHAR), SunRing=sun_ring(), SunLit=sun_lit(),
                TideGun=drake_gun(SEA, SEADK, PEARL, SEADK, SILVER, SILVERDK, SEADK, wears=(SEA, CORAL), **sea), TideJaw=skull_jaw(SEA, SEADK, tongue=AQUA), TideHead=ember_drake(WATER, lit(0.08, 0.38, 0.74), WATERDK, hx(0x1b6a9a, 0.6), AQUA, AQUALT, wears=(lit(0.16, 0.62, 0.9), AQUALT), **sea), TideHeadJaw=skull_jaw(lit(0.10, 0.42, 0.76, ink=True), WATERDK, tongue=AQUALT), MoonRing=moon_ring(),
                GustGun=drake_gun(IVO, JADEDK, JADE, JADEDK, hx(0xd9c27a, 1.0), hx(0x8a7436, 0.9), JADEDK, wears=(JADE, IVO), **gust), GustJaw=skull_jaw(IVO, JADEDK, tongue=MINT), GustHead=ember_drake(WIND, lit(0.44, 0.78, 0.66), JADEDK, hx(0x5fae96, 0.5), MINT, MINTLT, wears=(WIND, WINDLT), **gust), GustHeadJaw=skull_jaw(lit(0.46, 0.8, 0.68, ink=True), JADEDK, tongue=MINTLT), WindRing=wind_ring())


if __name__ == '__main__':
    if os.environ.get('QUICK'): Model.LODS = (1.0,)
    write_weapons(sys.argv[1], 'FlameMock', parts)

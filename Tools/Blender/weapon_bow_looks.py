"""The Mender's Bow's other looks: the first one and three mockups (nothing in the game uses them; the one it has is weapon_soldier.py's bow()). `python weapon_bow_looks.py <folder>` writes
<folder>/<look>/Assets/Resources/Models/WeaponsSoldier.bytes for each, with only the bow in it; Tools/Preview/bowlooks.sh draws them.
Same groups and frame as weapon_soldier.py's bow(): the grip upright at 0, a limb up from it to its nock near (-5, 0, 19), an arrow with its head at 0,
a string 10 long. The game bends, mirrors and draws them, so any of these can take the old one's place."""
import os, sys
from weapon_soldier import *

SHELLG = hx(0xb4c0c6, 0.5); LIGHT = lit(0.55, 1.0, 0.82); CORE = lit(0.92, 1.0, 0.97)
BARK = hx(0x5a4029, 0.2); BARKDK = hx(0x3a2818, 0.15); SAP = lit(0.55, 1.0, 0.55); LEAF = hx(0x4f9a58, 0.3); LEAFLT = hx(0x9be08d, 0.35); PETAL = hx(0xffe3ee, 0.4)
SCALE = hx(0x2f8f6a, 0.8); SCALELT = hx(0x7fe0b4, 0.9)
bend = lambda x, y, z: min(1, max(0, (z - 4) / 15))


def limb_path(k, belly=1.2, back=6.4, flick=1.1): return [(belly * math.sin(pi * v * 0.9) - back * v * v + flick * max(0, v - 0.82) / 0.18, 0, 4 + 15 * v) for v in np.linspace(0, 1, k)]


def leaf_bow():
    """The first one: a wooden bow with gold and leaves."""
    # the grip upright at 0; a limb up from it, its tip 19 up and 5.5 back (its weight: how far up it), the string's nock at its end; an arrow, its head at 0
    q = turned([(-4.4, 0.9, WOODDK), (-3.6, 1.4, LEATHER), (3.6, 1.4), (4.4, 0.9, WOODDK)], 10).turn('y', -pi / 2); q.add(*[turned([(x - 0.3, 1.45, LEATHERDK), (x + 0.3, 1.45)], 10).turn('y', -pi / 2) for x in np.linspace(-3, 3, 5)] if fine() else [])
    for s in (-1, 1): q.add(turned([(-0.5, 1.4, GILT), (-0.3, 1.8), (0.3, 1.8), (0.5, 1.4)], 10).turn('y', -pi / 2).move(0, 0, s * 4.1), cabochon((1.3, 0, s * 2.0), X, 0.6, MINT, GILT, 0.8))
    q.add(box((1.2, 1.5, 0.6), (1.4, 0.5, 0.35), GILT, 0.15)); k = R(9, 5); u = np.linspace(0, 1, k); path = [(1.2 * math.sin(pi * v * 0.9) - 6.4 * v * v + (2.2 * max(0, v - 0.82) / 0.18 * 0.5), 0, 4 + 15 * v) for v in u]
    l = tube(path, [1.35 - 0.8 * v for v in u], WOOD, 8, up=(0, 1, 0), flat=0.72); l.add(tube([(x + 0.9 - 0.5 * v, 0, z) for (x, _, z), v in zip(path, u)], [0.4 - 0.2 * v for v in u], GILT, 5)); l.add(ball(path[-1], 0.75, GILT, 8, 5))
    for v in (0.25, 0.55): i = int(v * (k - 1)); l.add(turned([(-0.6, 1.2 - 0.6 * v, GILTDK), (0.6, 1.2 - 0.6 * v)], 8).turn('y', -pi / 2).move(*path[i]))
    l.add(leaf(6.0, 1.9, hx(0x4f8a5c, 0.3), hx(0x86c48a, 0.3)).aim((path[2][0], 0, path[2][2]), (-0.5, 0.35, 0.8), (1, 0, 0)), leaf(5.0, 1.6, hx(0x4f8a5c, 0.3), hx(0x86c48a, 0.3)).aim((path[2][0], 0, path[2][2] + 1), (-0.5, -0.35, 0.8), (1, 0, 0)))
    a = turned([(-20, 0.3, WOODLT), (-1.6, 0.3)], 6); a.add(turned([(-2.2, 0.35, GILT), (-1.8, 0.95), (0.8, 0.05)], 4), ball((-2.6, 0, 0), 0.6, MINT, 7, 5))
    for t in ang(3): a.add(flat([(-20.0, 0.1), (-20.6, 1.6), (-17.8, 1.6), (-16.2, 0.1)], 0.12, hx(0x9fe6c6, 0.2)).turn('x', t))
    return dict(BowGrip=q, BowLimb=(l, lambda x, y, z: min(1, max(0, (z - 4) / 15))), BowArrow=a, BowString=turned([(0, 0.2, WHITE), (10, 0.2)], 5))


def hardlight():
    """A white handle that throws its limbs, its string and its arrow out as solid light."""
    q = side([(-1.5, -4.0), (-1.5, 4.0), (-0.2, 6.6), (2.8, 7.4), (3.2, 5.6), (1.6, 3.4), (1.6, -3.4), (3.2, -5.6), (2.8, -7.4), (-0.2, -6.6)], 2.5, SHELLW, 0.5); q.add(side([(-1.7, -3.2), (-1.7, 3.2), (0.6, 3.2), (0.6, -3.2)], 2.8, RUBBER, 0.35))
    for s in (-1, 1): q.add(side([(-0.4, s * 5.6), (-0.4, s * 7.6), (0.8, s * 8.6), (3.4, s * 8.8), (3.6, s * 7.0), (1.2, s * 6.4)], 1.9, GUNDK, 0.25), box((1.7, 0, s * 8.8), (1.0, 0.6, 0.3), CORE), tube([(2.2, 0, 0), (2.4, 0, s * 3.2), (3.4, 0, s * 5.6)], 0.34, LIGHT, 5, up=(0, 1, 0)))
    q.add(cabochon((1.9, 0, 0), X, 1.2, GREEN, GUNLT, 0.9), crosses(0.95, 1.7, 5.4, 1.28), crosses(0.95, 1.7, -5.4, 1.28))
    l = Part(); path = np.array(limb_path(25, 1.6, 7.0, 1.6)); path[:, 0] += 1.4 * np.linspace(1, 0, 25)
    for i, (a0, a1) in enumerate(((8.9, 12.0), (12.5, 15.4), (15.9, 19.4))):  # three blades of light, a gap between each
        z = np.linspace(a0, min(a1, 19.0), 5); x = np.interp(z, path[:, 2], path[:, 0]); w = 2.7 - 0.55 * i
        l.add(side([(x[0] - 0.7 * w, z[0]), (x[2] - 0.85 * w, z[2]), (x[-1] - 0.35 * w, z[-1]), (x[-1] + 0.45 * w, z[-1] + 0.4), (x[2] + 0.95 * w, z[2] - 0.2), (x[0] + 0.8 * w, z[0] - 0.4)], 1.1 - 0.2 * i, lit(0.16, 0.86, 0.52), 0.1), tube([(xx + 0.15 * w, 0, zz) for xx, zz in zip(x, z)], 0.75 - 0.1 * i, CORE, 5, up=(0, 1, 0)))
    a = turned([(-19, 0.12, LIGHT), (-17, 0.4), (-3.0, 0.4, CORE)], 6); a.add(flat([(1.0, 0), (-3.6, 1.6), (-2.4, 0), (-3.6, -1.6)], 0.45, LIGHT), flat([(1.0, 0), (-3.6, 1.6), (-2.4, 0), (-3.6, -1.6)], 0.45, LIGHT).turn('x', pi / 2), fletch(LIGHT.but(alpha=0.7), 3, -19.4, 1.8))
    return dict(BowGrip=q, BowLimb=(l, bend), BowArrow=a, BowString=turned([(0, 0.26, LIGHT), (10, 0.26)], 5))


def caduceus():
    """The healer's staff bent into a bow: two snakes wound up gold limbs, wings at the grip."""
    q = post([(-4.6, 1.1, GILT), (-4.0, 1.8), (-3.4, 1.8), (-3.2, 1.35, SHELLW), (3.2, 1.35), (3.4, 1.8, GILT), (4.0, 1.8), (4.6, 1.1)], 12); q.add(cabochon((1.3, 0, 0), X, 1.1, GREEN, GILT, 0.9))
    for s in (-1, 1):  # a wing each side, swept ahead and up from the top of the grip
        for i in range(R(5, 3)):
            q.add(leaf(8.4 - 1.25 * i, 2.1 - 0.15 * i, SHELLW, SHELLG).aim((1.0, s * 0.7, 4.6 - 0.75 * i), (0.85, s * (0.62 + 0.05 * i), 0.62 - 0.27 * i), (0, 0, 1)))
        q.add(ball((1.0, s * 0.8, 4.2), (1.2, 0.8, 1.3), GILT, 8, 6))
    k = R(26, 9); u = np.linspace(0, 1, k); c = np.array(limb_path(k, 1.4, 6.6, 1.2)); l = tube(c, [0.85 - 0.35 * v for v in u], GILT, 7, up=(0, 1, 0))
    for h in (0, 1):  # the snakes
        m = (SCALE, SHELLW)[h]; r = 1.35 - 0.45 * u; p = np.array([c[i] + np.array([math.cos(h * pi + 2.25 * tau * v), math.sin(h * pi + 2.25 * tau * v), 0]) * r[i] for i, v in enumerate(u)][:int(k * (0.94 - 0.1 * h))])
        l.add(tube(p, [0.35 + 0.42 * min(1, 5 * v) for v in np.linspace(0, 1, len(p))], m, 6, up=(0, 1, 0))); e = p[-1]; d = unit(p[-1] - p[-3] + np.array([1.6, 0, 0.0]))
        l.add(ball((0, 0, 0), (1.5, 0.95, 0.75), m, 9, 6).aim(e + d * 0.8, d, (0, 1, 0)), *[ball(e + d * 1.3 + np.array([0.1, y, 0.3]), 0.26, GREEN, 5, 4) for y in (-0.7, 0.7)])
    l.add(ball(c[-1], 1.0, GILT, 9, 6))
    a = turned([(-20, 0.3, GILT), (-3, 0.3)], 6); a.add(turned([(-3.6, 0.3, GILT), (-3.0, 0.8), (-2.6, 0.45, GREEN), (-1.6, 1.0), (0.8, 0.05)], 4), fletch(SHELLW, 3, -20, 1.9))
    a.add(tube([(-16 + 12 * v, 0.62 * math.cos(3 * tau * v), 0.62 * math.sin(3 * tau * v)) for v in np.linspace(0, 1, R(24, 8))], 0.18, SCALELT, 4, up=(0, 0, 1)))
    return dict(BowGrip=q, BowLimb=(l, bend), BowArrow=a, BowString=turned([(0, 0.2, LIGHT), (10, 0.2)], 5))


def heartwood():
    """The bow as it is, grown: a thick living branch, lit sap in its cracks, leaves and blossom."""
    q = post([(-4.6, 1.7, BARK), (-3.4, 1.35, LEATHER), (3.4, 1.35), (4.6, 1.7, BARK)]); q.add(facet(-1.0, 3.2, 1.2, SAP, None, 6).move(0.8, 0, 5.0))
    for s in (-1, 1): q.add(ball((0.3, 0, s * 4.9), (1.9, 1.7, 1.5), BARK, 9, 6), claw([(0.6, s * 1.2, 4.0), (2.4, s * 1.7, 5.2), (2.6, s * 0.7, 7.0)], 0.6, BARKDK, n=5))
    k = R(16, 7); u = np.linspace(0, 1, k); g = np.array(limb_path(k, 2.4, 7.4, 1.4)); g[:, 0] += 0.55 * np.sin(9 * u) * (1 - u); g[:, 1] += 0.5 * np.sin(7 * u + 1) * (1 - u)
    l = tube(g, [(1.75 - 1.05 * v) * (1 + 0.14 * math.sin(17 * v)) for v in u], BARK, 8, up=(0, 1, 0)); l.add(tube([(g[i][0] + 1.35 * (1.25 - 0.8 * v) * math.cos(6 * v), g[i][1] + 1.35 * (1.25 - 0.8 * v) * math.sin(6 * v), g[i][2]) for i, v in enumerate(u)], [0.55 - 0.3 * v for v in u], BARKDK, 5, up=(0, 1, 0)))
    l.add(tube([(g[i][0] + (1.7 - 1.05 * v), g[i][1] + 0.3 * math.sin(20 * v), g[i][2]) for i, v in enumerate(u)][1:-1], 0.3, SAP, 5, up=(0, 1, 0)))
    at = lambda v: np.array([np.interp(v, u, g[:, j]) for j in range(3)])
    for v, s, n in ((0.2, 1, 6.2), (0.28, -1, 5.6), (0.5, 1, 5.0), (0.58, -1, 4.6), (0.82, 1, 3.8), (0.88, -1, 3.4)): l.add(leaf(n, n * 0.36, LEAF, LEAFLT).aim(at(v), (0.55, s * 0.8, 0.5), (0, 0, 1)))
    l.add(claw([at(0.4), at(0.4) + (2.0, 0.4, 1.4), at(0.4) + (3.0, 0.2, 4.0)], 0.6, BARK, n=5), claw([at(0.93), at(0.93) + (1.6, 0, 1.4), at(0.93) + (1.4, 0, 3.4)], 0.5, BARK, n=5))
    for o, r in ((at(0.4) + (3.0, 0.2, 4.0), 1.5), (at(0.68) + (1.0, 0.5, 0), 1.2)):
        for t in ang(5): l.add(ball(o + np.array([0.2, math.cos(t) * r * 0.6, math.sin(t) * r * 0.6]), (0.4, r * 0.48, r * 0.48), PETAL, 6, 4))
        l.add(ball(o + np.array([0.6, 0, 0]), r * 0.32, SAP, 6, 4))
    a = turned([(-20, 0.36, BARK), (-2.4, 0.32)], 6); a.add(facet(-3.4, 1.0, 1.0, SAP, None, 5), leaf(3.0, 1.1, LEAF, LEAFLT).aim((-3.2, 0, 0), (-0.6, 0.6, 0.3), (0, 0, 1)), leaf(3.0, 1.1, LEAF, LEAFLT).aim((-3.2, 0, 0), (-0.6, -0.6, 0.3), (0, 0, 1)), fletch(LEAFLT, 3, -20, 1.7))
    return dict(BowGrip=q, BowLimb=(l, bend), BowArrow=a, BowString=turned([(0, 0.2, SAP), (10, 0.2)], 5))


LOOKS = dict(leafwood=leaf_bow, hardlight=hardlight, caduceus=caduceus, heartwood=heartwood)

if __name__ == '__main__':
    for n in sys.argv[2:] or LOOKS:
        out = '%s/%s/Assets/Resources/Models' % (sys.argv[1], n); os.makedirs(out, exist_ok=True)
        write_weapons(out, 'Soldier', lambda: dict(LOOKS[n](), Scattergun=ball((0, 0, 0), 1, GUN, 5, 4)))  # (the game looks for the Scattergun to know the file is there)

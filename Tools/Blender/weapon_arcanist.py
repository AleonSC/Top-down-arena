"""The Arcanist's weapons (weapons.py): a small gold astrolabe that turns over the palm, the Glyph Stylus, a Rift Orb not yet thrown, and the
Grimoire's loose pages with the open spell's sign (the book itself floats at the shoulder). What glows takes its live colour in the game. Frame:
weapon_kit.py."""
from weapon_kit import *

GOLDC = Mat(0.98, 0.78, 0.33, 0.95); GOLDDK = Mat(0.64, 0.44, 0.16, 0.8); VIOD = hx(0x3a2a7a, 0.6); VIOLT = hx(0x7a66d8, 0.6); VIO = lit(0.78, 0.56, 1.0); PALE = lit(0.96, 0.92, 1.0); ENAMEL = hx(0x231b5a, 0.9)
X = (1, 0, 0); UP = (0, 0, 1)


def astrolabe():
    o = hoop((0, 0, 0), UP, 8.4, 0.62, GOLDC, 36, 6); o.add(hoop((0, 0, 0), UP, 7.5, 0.3, GOLDDK, 36, 4), *[facet(0, 2.6, 0.75, VIOLT, VIO, 4, 0.8, 0.3, (8.7 * math.cos(a), 8.7 * math.sin(a), 0), (math.cos(a), math.sin(a), 0)) for a in ang(4)], *[ball((8.4 * math.cos(a), 8.4 * math.sin(a), 0), 0.95, GOLDC, 8, 5) for a in ang(4) + pi / 4])
    o.add(*[box((8.4, 0, 0.55), (0.62, 0.16, 0.2), ENAMEL).turn('z', a) for a in ang(20)] if fine() else [])
    i = hoop((0, 0, 0), (0, 1, 0), 6.4, 0.42, GOLDC, 30, 5); i.add(hoop((0, 0, 0), (0.5, 0.0, 0.87), 5.4, 0.3, GOLDDK, 28, 4), *[ball((0, 0, s * 6.4), 0.8, GOLDC, 8, 5) for s in (-1, 1)], ball((5.4 * 0.87, 0, -5.4 * 0.5), 0.9, PALE, 8, 5))
    sq = lambda r, t, a0=0.0: tube([(r * math.cos(a + a0), r * math.sin(a + a0), 0) for a in ang(4)], t, VIO, 4, closed=True); g = sq(4.9, 0.36); g.add(sq(4.9, 0.36, pi / 4), facet(-2.6, 2.6, 1.8, VIO, PALE, 6, 0.1, 0.5, (0, 0, 0), UP), *[ball((4.9 * math.cos(a), 4.9 * math.sin(a), 0), 0.62, PALE, 6, 4) for a in ang(8)])
    m = facet(-1.7, 1.7, 0.85, VIO, PALE, 5, 0.1, 0.5); return dict(AstrolabeRing=o, AstrolabeTilt=i, ArcRune=g, ArcMote=m)


def stylus():
    q = turned([(-8.4, 0.05, GOLDDK), (-8.0, 1.0, GOLDC), (-7.0, 1.9), (-5.8, 1.3), (-5.4, 1.5, ENAMEL), (6, 1.75), (6.2, 2.4, GOLDC), (7.4, 2.4), (7.6, 1.8, VIOD), (14.0, 1.7), (14.4, 2.5, GOLDC), (15.6, 2.7), (16.6, 2.0), (18.2, 1.5), (18.6, 0.8)], 14); q.add(facet(0, 5.2, 1.6, VIOLT, VIO, 6, 0.6, 0.4, (-8.0, 0, 0), (-1, 0, 0)), *[claw([(-6.6, 1.6 * math.cos(a), 1.6 * math.sin(a)), (-9.4, 2.4 * math.cos(a), 2.4 * math.sin(a)), (-12.0, 1.2 * math.cos(a), 1.2 * math.sin(a))], 0.42, GOLDC) for a in ang(4)])
    t = np.linspace(0, 1, R(13, 7)); q.add(*[tube([(-5 + 10.6 * v, 1.72 * math.cos(p + 5.0 * v), 1.72 * math.sin(p + 5.0 * v)) for v in t], 0.24, GOLDC, 4) for p in (0, pi)], *[tube([(15, 2.4 * math.cos(a), 2.4 * math.sin(a)), (19, 3.6 * math.cos(a), 3.6 * math.sin(a)), (22.4, 2.0 * math.cos(a), 2.0 * math.sin(a))], [0.7, 0.5, 0.1], GOLDC, 5) for a in ang(3) + pi / 2], cabochon((10.8, 0, 1.75), UP, 1.2, VIO, GOLDC, 1.0), cabochon((10.8, 0, -1.75), (0, 0, -1), 1.2, VIO, GOLDC, 1.0))
    for s in (-1, 1): q.add(surf([[(7.0, s * 2.0, 0.2), (9.5, s * 3.0, 0.6), (11.0, s * 5.2, 1.2)], [(4.6, s * 1.8, 0.2), (5.6, s * 3.6, 0.7), (6.4, s * 6.4, 1.6)], [(2.6, s * 1.7, 0.2), (2.4, s * 3.2, 0.6), (1.2, s * 5.0, 1.1)]], GOLDC, 0.32, GOLDDK, mid=(6, 0, -40), walls='bs'))  # its feathers
    n = facet(18.0, 26.4, 1.5, VIO, PALE, 6, 0.7, 0.35); n.add(ball((25.0, 0, 0), 1.0, PALE, 8, 5)); r = Part().add(*[tube([(0, 4.6 * math.cos(a + u), 4.6 * math.sin(a + u)) for u in np.linspace(0, 1.5, R(8, 4))], np.linspace(0.5, 0.08, R(8, 4)), VIO, 4, up=X) for a in ang(3)]); return dict(GlyphStylus=q, StylusNib=n, StylusRing=r)


RIFT = hx(0x0c0717, 0.9); GOLDLT = lit(1.0, 0.84, 0.42); PAPER = hx(0xf0e6cc, 0.1); PAPERDK = hx(0xcdb98e, 0.1); INKV = hx(0x4a3590, 0.2)


def rift():
    """The orb as it is thrown: a black core in a bright rim, the gold ring round it with its motes, a rune."""
    c = ball((0, 0, 0), 4.6, RIFT, 22, 14); c.add(hoop((0, 0, 0), UP, 4.75, 0.34, VIO, 30, 5), *[tube([(4.68 * math.cos(p + 2.0 * v) * math.cos(1.25 * v), 4.68 * math.sin(p + 2.0 * v) * math.cos(1.25 * v), 4.68 * math.sin(1.25 * v)) for v in np.linspace(-1, 1, R(13, 7))], 0.2, VIO, 4) for p in ang(3)])
    r = hoop((0, 0, 0), UP, 8.6, 0.55, GOLDC, 36, 6); r.add(hoop((0, 0, 0), UP, 7.7, 0.26, GOLDDK, 36, 4), *[ball((8.6 * math.cos(a), 8.6 * math.sin(a), 0), 1.0, GOLDLT, 8, 5) for a in ang(6)])
    d = lambda k, t: tube([(k * math.cos(a), k * math.sin(a), 0) for a in ang(4)], t, GOLDLT, 4, closed=True); m = d(2.1, 0.3); m.add(tube([(-1.1, 0, 0), (1.1, 0, 0)], 0.26, PALE, 4)); return dict(RiftCore=c, RiftRing=r, RiftRune=m)


def pages():
    """A loose page upright (its writing toward x), and the three spells' signs in the same plane: Bolt, Chain arc, Nova."""
    k = R(7, 4); at = lambda u, v: (0.95 * u * u + 0.55 * (v + 0.4) ** 2 - 0.3, 3.3 * u, 4.5 * v); g = np.linspace(-1, 1, k); q = surf([[at(u, v) for u in g] for v in g], PAPER, 0.2, PAPERDK, mid=(-40, 0, 0), walls='bs')
    for i, v in enumerate((0.62, 0.34, -0.42, -0.68)): e = 0.72 if i % 3 else 0.5; q.add(tube([(at(u, v)[0] + 0.24, at(u, v)[1], at(u, v)[2]) for u in np.linspace(-0.72, e, R(6, 3))], 0.2, INKV, 4))
    q.add(tube([(at(0, 0)[0] + 0.3 + 0.1 * abs(math.cos(a)), 1.1 * math.cos(a), -0.15 + 1.1 * math.sin(a)) for a in ang(4)], 0.24, GOLDLT, 4, closed=True))
    b = tube([(0, 4.4, -1.6), (0, -2.0, 0.8)], 0.5, VIO, 5); b.add(facet(0, 3.6, 1.5, VIO, PALE, 5, 0.1, 0.5, (0, -1.6, 0.65), (0, -0.94, 0.35)), *[tube([(0, 4.0 - 0.6 * j, s * 1.6 - 1.4), (0, 1.6 - 0.6 * j, s * 1.6 - 0.5)], 0.26, VIO, 4) for j, s in enumerate((-1, 1))])
    k = ((0, 4.6, 2.2), (0, 1.2, -1.4), (0, -0.6, 1.8), (0, -4.4, -2.2)); c = tube(k, 0.48, VIO, 5); c.add(*[ball(p, 0.95, PALE, 8, 5) for p in k])
    n = hoop((0, 0, 0), X, 2.3, 0.42, VIO, 22, 5); n.add(ball((0, 0, 0), 0.9, PALE, 8, 5), *[tube([(0, 3.3 * math.cos(a), 3.3 * math.sin(a)), (0, 4.8 * math.cos(a), 4.8 * math.sin(a))], [0.42, 0.12], VIO, 4) for a in ang(8)])
    return dict(SpellPage=q, SpellBolt=b, SpellArc=c, SpellNova=n)


def parts(): return dict(**astrolabe(), **stylus(), **rift(), **pages())

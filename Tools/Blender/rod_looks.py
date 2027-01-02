"""MOCKUP: what stands in Lightning Rod's two new looks (Docs/LightningRodRework.md), for Tools/Preview/ShotRodMock.cs; not in the game.

  python rod_looks.py <folder> [ThunderRod Raijin]      QUICK=1: only the finest level
ThunderRod:  rod (78 tall, its point at 0, along z), orb (the light in its crown, at 0)
Raijin:      body (its waist at 0, its neck at 40), head (on the neck), upper, fore (19 and 19 along x, z the way they bend; the fist at 19), stick (along x from the fist, 17 long),
             drum (its skin at x 5, round x), mark (what lights up on the skin), ring (round (-9, 0, 32), 43 wide), scarf"""
from stones import *
from engines import ngon, prism, rod, lighter, darker
from weapon_kit import turned
from spirits import lock
import shapes

PIECES = ('rod', 'orb', 'upper', 'fore', 'stick', 'drum', 'mark')
IRON = rgb(0.20, 0.23, 0.31, 0.75); IRONHI = rgb(0.42, 0.47, 0.58, 0.95); COPPER = rgb(0.86, 0.45, 0.20, 0.95); COPPERDK = rgb(0.46, 0.20, 0.09, 0.8); GLASS = rgb(0.25, 0.68, 0.74, 0.95); GLASSDK = rgb(0.07, 0.30, 0.38, 0.9)
GOLD_ = rgb(0.94, 0.66, 0.22, 0.95); GOLDDK = rgb(0.55, 0.33, 0.09, 0.8); LAC = rgb(0.62, 0.06, 0.07, 0.8); LACDK = rgb(0.28, 0.02, 0.035, 0.7); HIDE = rgb(0.90, 0.83, 0.66, 0.2); INKY = rgb(0.10, 0.10, 0.24, 0.3); WOOD_ = rgb(0.42, 0.23, 0.11, 0.35)
SKIN = rgb(0.17, 0.25, 0.62, 0.55); SKINDK = rgb(0.045, 0.055, 0.21, 0.4); SKINHI = rgb(0.42, 0.62, 1.0, 0.7); HAIR = rgb(0.96, 0.95, 1.0, 0.4); HAIRTIP = rgb(1.0, 0.80, 0.30, 0.4); SPARK = lit(1.0, 0.90, 0.50); FANG = rgb(0.97, 0.93, 0.82, 0.5); SILK = rgb(0.80, 0.11, 0.10, 0.35); SILKHI = rgb(1.0, 0.55, 0.20, 0.4)


def along(m, tip, z0, z1):
    q = m.but(); a, b = np.array(m.rgb), np.array(tip.rgb); q.ramp = lambda x, y, z: tuple(a + (b - a) * ss(z0, z1, z)); return q


def thunder_rod():
    up = lambda prof, n=12: turned(prof, n).turn('y', -pi / 2)  # (turned on z)
    q = up([(0, 0.15, IRONHI), (7, 1.9, IRON), (9, 2.3, COPPER), (11, 2.3, IRON), (12, 1.7), (52, 1.25, COPPER), (53.5, 2.5, COPPERDK), (55.5, 2.5, IRON), (57, 1.5), (60, 1.2)])
    for z, r in ((20, 4.9), (25.5, 4.4), (31, 3.9)):  # glass bells, one over another
        q.add(up([(z - 2.4, r * 0.95, GLASSDK), (z - 1.7, r, GLASS), (z + 0.4, r * 0.62, GLASS), (z + 1.9, r * 0.42, GLASSDK), (z + 2.5, r * 0.34)], 15))
        if fine(): q.add(hoop((0, 0, z - 2.0), (0, 0, 1), r * 1.0, 0.42, on(COPPER, 0.8), 18, 4))
    n = R(70, 24); u = np.linspace(0, 1, n); a = u * tau * 6.5; r = 2.9 - 0.9 * u; q.add(tube(np.stack([r * np.cos(a), r * np.sin(a), 35 + 16.5 * u], 1), 0.62, COPPER, 5, up=(0, 0, 1)))
    for k in range(3):  # the crown: three hooked tines of copper round a light
        t = k * tau / 3; c, s = math.cos(t), math.sin(t); P = lambda x, z, w=0: (x * c - w * s, x * s + w * c, z)
        q.add(claw([P(1.0, 56), P(6.4, 58.5), P(7.6, 65), P(4.4, 72)], 1.35, COPPER, n=7, steps=10), claw([P(5.6, 58.2), P(9.6, 57.4), P(12.6, 60.6)], 0.9, COPPERDK.mix(COPPER, 0.5), n=6, steps=6))
    q.add(up([(58, 0.9, IRONHI), (70, 0.6), (78, 0.05)], 7))
    for k in range(4): t = k * tau / 4 + 0.4; q.add(claw([(1.4 * math.cos(t), 1.4 * math.sin(t), 13), (4.6 * math.cos(t), 4.6 * math.sin(t), 11.5), (5.8 * math.cos(t), 5.8 * math.sin(t), 7.5)], 0.9, IRONHI, n=6, steps=6))
    o = ball((0, 0, 0), 3.0, lit(0.62, 0.86, 1.0, bias=1.0), 12, 8).add(ball((0, 0, 0), 1.9, lit(0.97, 1.0, 1.0, bias=2.4), 10, 6)); return dict(rod=q, orb=o)


def raijin():
    sk = lambda a, b: wet(SKIN, SKINDK, SKINHI, a, b, 0.55); two = lambda f: [f(s) for s in (-1, 1)]
    P = [((-1.0, 0, 27.5), (8.4, 15.4, 8.6)), ((-0.6, 0, 16), (6.6, 10.6, 8.6)), ((-0.2, 0, 5), (6.4, 9.0, 7.6)), ((-1.0, 0, 35.5), (5.6, 12.5, 4.0)), ((0, 0, 36), (1.5, 0, 42), 5.4, 4.6)]
    for s in (-1, 1):
        P += [((5.4, s * 6.4, 28.6), (4.8, 7.0, 5.2)), ((-1.0, s * 18.2, 33.0), (6.6, 6.0, 6.4)), ((-4.0, s * 11.5, 22.0), (4.8, 5.4, 9.5)), ((-1.0, s * 8.0, 37.4), (-1.0, s * 17, 35.2), 3.6, 3.2)]
        P += [((5.6 - 0.5 * i, s * 2.9, 19.4 - 5.0 * i), (2.5, 2.9, 2.4)) for i in range(4)] + [((2.2, s * (8.4 - 0.4 * i), 19.0 - 4.2 * i), (3.2, 2.0, 2.2)) for i in range(3)]
    b = goo(P, sk(-2, 42), 1.25, 1.35); T = b.tree()
    for a in range(11):  # the gold collar, its drops
        t = -1.5 + 3.0 * a / 10; h, n = touch(T, (60 * math.cos(t), 60 * math.sin(t), 36.0 - 3.5 * math.cos(t)), (0, 0, 35.0 - 3.5 * math.cos(t))); h = np.asarray(h) + np.asarray(n) * 0.5; b.add(ball(h, 1.75 if a % 2 else 2.3, GOLD_ if a % 2 else LAC, 9, 6))
    if not far():  # what burns under its skin
        for s in (-1, 1):
            for pts in ([(1.0, 31), (4.4, 26.5), (8.2, 27.4), (11.6, 23.6)], [(5.0, 20.5), (7.0, 16.5), (5.4, 13.0), (7.2, 8.0)], [(12.0, 34.0), (16.0, 30.6), (18.6, 32.6)]): b.add(trace(T, [(0, s * y, z) for y, z in pts], SPARK, 0.42, (1, 0, 0), 12, 1.0, 0.14))
    ob = R(30, 14); belt = lambda z, r, m, k: tube([((6.9 + k) * math.cos(t), (9.6 + k) * math.sin(t), z + 0.4 * math.sin(3 * t)) for t in np.arange(ob) * tau / ob], r, m, 6, closed=True)
    b.add(belt(3.2, 2.0, SILK, 0.2), belt(0.2, 2.2, SILK.mix(INKY, 0.25), 0.5), belt(1.8, 0.8, GOLD_, 2.0), ball((8.6, 0, 1.6), (2.0, 3.6, 3.4), GOLD_, 12, 8), ball((10.0, 0, 1.6), (1.0, 1.9, 1.8), SPARK, 9, 6))
    for i in range(R(17, 9)):  # torn cloth and smoke under the belt
        t = i * tau / R(17, 9) + 0.1; l = 13 + 7 * rnd(i, 3); c, s = math.cos(t), math.sin(t); b.add(lock(l, 4.3, INKY.mix(SKIN, 0.35), SKINDK, 6, 8, 0.45, 0.2).aim((6.4 * c, 9.0 * s, 0.6), (0.42 * c, 0.42 * s, -1), (c, s, 0)))
    # the head: a demon's mask of a face, hair like a struck match
    hs = [((1.0, 0, 50.0), (7.0, 6.6, 7.4)), ((3.0, 0, 44.6), (5.6, 5.4, 4.2)), ((6.8, 0, 47.2), (2.6, 3.4, 2.6)), ((7.6, 0, 50.0), (1.9, 1.9, 1.8)), ((6.0, 3.0, 54.0), (2.6, 3.0, 1.5)), ((6.0, -3.0, 54.0), (2.6, 3.0, 1.5)), ((5.2, 4.2, 48.4), (2.2, 2.2, 1.9)), ((5.2, -4.2, 48.4), (2.2, 2.2, 1.9)), ((5.6, 0, 41.8), (2.6, 2.9, 1.9))]
    h = goo(hs, sk(38, 58), 0.85, 0.75)
    for s in (-1, 1):
        h.add(tube([(8.6, s * 1.5, 51.5), (7.9, s * 3.3, 52.2), (6.0, s * 5.2, 53.5)], [0.45, 1.05, 0.3], on(SPARK, 1.8), 6), tube([(8.9, s * 1.0, 53.0), (8.0, s * 3.6, 54.4), (5.0, s * 6.4, 57.4)], [0.8, 1.25, 0.3], on(HAIR, 1.0), 6))
        h.add(horn([(3.6, s * 3.6, 56.0), (5.0, s * 6.6, 60.5), (3.4, s * 8.4, 66.0), (-1.0, s * 7.6, 71.0)], 2.2, GOLDDK, GOLD_, 9, 12, 6, GOLD_), ear((0.2, s * 6.0, 49.6), (-3.4, s * 12.0, 54.6), 1.9, 0.8, SKIN, SKINDK, 0.45, (1, 0, 0.3)), hoop((0.4, s * 8.2, 46.6), (1, 0.2 * s, 0), 1.7, 0.5, GOLD_, 12, 5))
        h.add(claw([(8.4, s * 2.3, 45.2), (9.2, s * 2.7, 47.2), (8.6, s * 2.8, 49.4)], 0.75, FANG, n=6, steps=6), tube([(8.6, s * 0.5, 48.0), (8.0, s * 3.6, 47.0), (5.6, s * 5.6, 44.2)], [0.5, 0.85, 0.2], on(HAIR, 1.0), 6))
    h.add(tube([(8.3, 3.0, 45.0), (9.2, 0, 44.7), (8.3, -3.0, 45.0)], [0.4, 1.3, 0.4], on(rgb(0.25, 0.01, 0.03), 0.8), 6), *([claw([(9.5 - 0.10 * y * y, y, 46.0), (9.7 - 0.10 * y * y, y, 44.4)], 0.5, FANG.but(bias=1.2), n=5, steps=3) for y in (-1.6, -0.55, 0.55, 1.6)] if fine() else []))
    for i in range(3): h.add(lock(9 - 2 * abs(i - 1), 1.9, HAIR, HAIRTIP, 6, 7, 0.5, 0.2).aim((6.2, 1.9 * (i - 1), 41.6), (0.35, 0.18 * (i - 1), -1), (1, 0, 0)))
    rows = ((9, 27, 4.6, 0.0, 56.4, 0.15), (10, 23, 4.2, -3.6, 54.4, -0.30), (9, 19, 3.8, -5.4, 49.6, -0.85))
    for j, (k, L, w, x, z, back) in enumerate(rows):
        for i in range(R(k, 5)):
            y = -1 + 2 * (i + 0.5) / R(k, 5); l = L * (1 - 0.30 * abs(y)) * (0.82 + 0.36 * rnd(i, j)); h.add(lock(l, w, HAIR, HAIRTIP, 6, 9, 0.5, 0.42 * (1 if i % 2 else -0.5)).aim((x - 1.5 * abs(y), 5.4 * y, z - 2.6 * y * y), (back - 0.25, 1.15 * y, 1.0), (1, 0.2 * y, 0.3)))
    lim = lambda a, b_: wet(SKIN, SKINDK, SKINHI, a, b_, 0.55)
    ring = lambda x, r, t=0.95: hoop((x, 0, 0), (1, 0, 0), r, t, GOLD_, 18, 6, 1.5)
    u_ = goo([((0, 0, 0), (19, 0, 0), 5.0, 3.5), ((8, 0, 2.0), (6.4, 4.5, 3.8)), ((10, 0, -2.0), (6.0, 4.1, 3.0))], lim(-5, 6), 1.1, 1.0).add(ring(13.6, 4.7), ring(15.2, 4.3, 0.6))
    f_ = goo([((0, 0, 0), (16, 0, 0), 3.7, 2.6), ((5.2, 0, 0.8), (5.6, 4.2, 4.0)), ((19.5, 0, 0), (3.6, 3.7, 3.3))], lim(-4, 5), 1.0, 0.8).add(ring(12.4, 3.7), ring(14.0, 3.5, 0.7), ring(15.6, 3.3))
    for j in range(4): f_.add(tube(smooth_path([(19.4, -2.9 + 1.9 * j, 3.2), (22.6, -2.9 + 1.9 * j, 2.2), (22.4, -2.9 + 1.9 * j, -1.6), (19.8, -2.9 + 1.9 * j, -2.8)], R(6, 4)), 1.12, SKIN, 6, up=(0, 1, 0)))
    st = turned([(-5, 1.0, LACDK), (-4, 1.5, WOOD_), (12, 1.35, GOLD_), (13, 2.2, LAC), (14.4, 3.1), (17.0, 3.1, LACDK), (18.2, 2.0)], 11)
    # a drum: a lacquered barrel, hide laced over both ends with gold studs, three commas chasing each other
    d = turned([(-5.0, 7.2, GOLD_), (-4.3, 8.1, LACDK), (-3.0, 8.7, LAC), (0, 9.3, LAC), (3.0, 8.7, LACDK), (4.3, 8.1, GOLD_), (5.0, 7.5, HIDE), (5.15, 6.9), (5.25, 0.02)], 22)
    if fine(): d.add(*[ball((x, 8.75 * math.cos(t), 8.75 * math.sin(t)), 0.72, GOLD_, 6, 4) for x in (-3.4, 3.4) for t in np.arange(12) * tau / 12])
    def comma(m, x, w=1.0): return [tube([(x, (1.0 + 4.3 * v) * math.cos(k * tau / 3 + 2.6 * v), (1.0 + 4.3 * v) * math.sin(k * tau / 3 + 2.6 * v)) for v in np.linspace(0.22, 1, R(11, 6))], w * np.interp(np.linspace(0, 1, R(11, 6)), [0, 0.2, 1], [1.5, 1.75, 0.12]), m, 6, up=(1, 0, 0), flat=0.25) for k in range(3)]
    d.add(*comma(on(INKY, 1.0), 5.35)); mk = Part().add(*comma(lit(1.0, 0.93, 0.62, bias=2.6), 5.6, 1.15), hoop((5.5, 0, 0), (1, 0, 0), 6.5, 0.42, lit(1.0, 0.80, 0.34, bias=2.4), 22, 4))
    rg = hoop((-9, 0, 32), (1, 0, 0), 43, 1.15, GOLDDK, 56, 6).add(hoop((-9, 0, 32), (1, 0, 0), 39.6, 0.6, GOLD_, 56, 5), *[rod((-9, 39.6 * math.cos(t), 32 + 39.6 * math.sin(t)), (-9, 43 * math.cos(t), 32 + 43 * math.sin(t)), 0.5, GOLD_, 5) for t in np.arange(R(40, 16)) * tau / R(40, 16)])
    # the wind god's brother wears the wind: a scarf blown up in an arch behind him
    v = np.linspace(-1, 1, R(37, 17)); C = np.stack([-7 - 9 * (1 - v ** 2) + 5 * np.abs(v) ** 3, 25.5 * np.sin(v * 2.15) * (1 + 0.25 * np.abs(v) ** 3), 30 + 32 * np.cos(v * 1.75) - 4 * np.abs(v) ** 6], 1); wide = 4.8 * (1 - 0.78 * np.abs(v) ** 5); tw = 0.8 * np.sin(v * 7.0)
    G = [[C[i] + np.array([math.cos(tw[i]), 0.0, math.sin(tw[i])]) * wide[i] * e for e in (-1, -0.34, 0.34, 1)] for i in range(len(v))]; sc = surf(np.array(G), along(SILK, SILKHI, 30, 62), 0.55, SILK.mix(LACDK, 0.35), False, np.array([0, 0, 20.0]), wall=GOLD_, walls='tbs')
    return dict(body=b, head=h, upper=u_, fore=f_, stick=st, drum=d, mark=mk, ring=rg, scarf=sc)


W3 = lambda g: (lambda out, name: write_model(out, name, g, free=PIECES))
if __name__ == '__main__': main(dict(ThunderRod=W3(thunder_rod), Raijin=W3(raijin)))

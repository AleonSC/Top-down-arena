"""The Knight's weapons (weapons.py): blades, poles, shields and gauntlets of steel and gold. Frame and shapes: weapon_kit.py."""
from weapon_kit import *

MOON = lit(0.62, 0.80, 1.0); SUN = lit(1.0, 0.90, 0.55); SUNHOT = lit(1.0, 0.97, 0.82); ARC = lit(0.45, 0.80, 1.0); EMBER = lit(1.0, 0.62, 0.25); LIGHT = lit(0.80, 0.88, 1.0)
BLUE = hx(0x27406f, 0.6); BLUELT = hx(0x3f63a3, 0.7); WINE = hx(0x7a1f2d, 0.2); PALE = hx(0xe9e4d2, 0.35); STONE = hx(0x8b8781, 0.5); STONEDK = hx(0x5d5a56, 0.4)
AX = (1, 0, 0); UP = (0, 0, 1)


def runes(x0, x1, z, m, n=5, w=0.55, seed=1):
    """Small lit runes along a blade's middle, both sides."""
    q = Part(); n = R(n, 3)
    for i in range(n):
        x = x0 + (x1 - x0) * (i + 0.5) / n; k = int(rnd(i, seed) * 3)
        for s in (-1, 1):
            p = [[(-1.6, 0), (1.6, 0)], [(-1.4, -w), (0, w), (1.4, -w)], [(-1.2, w), (1.2, -w)]][k]
            q.add(tube([(x + a, b, s * z) for a, b in p], 0.2, on(m, 0.8), 4)); q.add(tube([(x - 0.4, -w, s * z), (x + 0.5, w, s * z)], 0.18, on(m, 0.8), 4)) if fine() else None
    return q


def greatsword():
    # the Moonlit Crescent: 17 px of handle behind the rear hand's middle, the guard at 19
    q = grip(-20.5, 15.5, 1.75, turns=11); q.add(turned([(-25.5, 0.6, GILTDK), (-24.6, 1.7), (-23.2, 2.6, GILT), (-21.6, 2.2), (-20.4, 1.5)], 14), hoop((-23.1, 0, 0), (0, 0, 1), 2.6, 0.45, GILT, 18), cabochon((-23.1, 0, 1.9), UP, 1.05, MOON, GILT, 1.0), cabochon((-23.1, 0, -1.9), (0, 0, -1), 1.05, MOON, GILT, 1.0))
    q.add(turned([(-3.2, 1.9, GILT), (-2.6, 2.3), (-1.6, 2.3), (-1.0, 1.9)], 12), turned([(14.6, 1.8, GILT), (15.4, 2.5), (16.6, 2.5), (17.4, 1.9)], 12))
    for s in (-1, 1):  # a guard like two crescent moons, horns to the blade
        q.add(tube(smooth_path([(17.0, 0, 0), (17.4, s * 5, 0), (18.8, s * 9.6, 0), (22.4, s * 12.4, 0)], R(9, 5)), np.interp(np.linspace(0, 1, R(9, 5)), [0, 0.3, 0.8, 1], [1.5, 1.7, 1.2, 0.25]), GILT, 8, flat=0.85))
        q.add(tube(smooth_path([(16.0, s * 2, 0), (15.0, s * 5, 0), (14.6, s * 7.6, 0)], R(5, 3)), np.linspace(0.9, 0.2, R(5, 3)), GILTDK, 6), gem((19.6, s * 5.0, 1.15), UP, 0.9, 1.5, MOON, 0.8, GILT, AX), gem((19.6, s * 5.0, -1.15), (0, 0, -1), 0.9, 1.5, MOON, 0.8, GILT, AX))
    q.add(box((18.4, 0, 0), (2.0, 2.8, 1.9), GILT, 0.6), cabochon((18.4, 0, 1.8), UP, 1.7, MOON, GILTDK, 1.0), cabochon((18.4, 0, -1.8), (0, 0, -1), 1.7, MOON, GILTDK, 1.0))
    L = 85.5; st = [(0, -5.2, 4.4, 1.3), (2.5, -5.4, 4.6, 1.35), (5.0, -7.6, 4.9, 1.35), (24, -7.4, 4.7, 1.2), (46, -7.1, 4.4, 1.05), (62, -6.7, 4.0, 0.95), (70, -6.0, 3.6, 0.85), (77.5, -3.4, 2.9, 0.65), (82.5, 0.1, 2.2, 0.4), (L, 1.4, 1.6, 0.05)]
    if far(): st = [st[i] for i in (0, 2, 4, 6, 7, 9)]
    b = blade(st, hx(0x8397b6, 1.0), hx(0xd3deee, 1.0), 0.2, 0.42, hx(0x4c6284, 0.9)); b.add(runes(9, 60, 0.95, MOON, 7, 0.75, 3)); b.add(box((0.6, -0.3, 0), (1.6, 3.6, 1.75), GILTDK, 0.4))
    for s in (-1, 1): b.add(flat([(5, -3.3), (12, -2.7), (15, -4.4), (12.5, -5.8), (5, -6.0)], 0.3, on(GILT, 0.5), 0.0, s * 1.2))
    return dict(Greatsword=q, GreatswordBlade=b)


def halberd():
    # its head: the point's end at 0, back along -x; the axe to the right, the fluke to the left; the shaft from its butt at 0 to 166
    h = turned([(-24, 2.2, IRONDK), (-22.5, 2.9, BLADEDK), (-20, 2.5), (-17.5, 2.6, GILT), (-16.4, 2.6, BLADEDK), (-15.5, 1.9)], 12)
    s0 = np.array([(-16.5, 1.7), (-13, 2.2), (-9, 1.9), (-4, 1.0), (1.5, 0.05)]); h.add(blade([(x, -w, w, 0.95 * w ** 0.6 + 0.1) for x, w in s0], BLADE, EDGE, 0.4))
    for s in (-1, 1): h.add(box((-38, 0, s * 2.0), (15, 0.9, 0.35), BLADEDK, 0.15), *[stud((x, 0, s * 2.35), (0, 0, s), 0.55, GILT, 0.8) for x in (-26, -34, -42, -50)])
    k = R(13, 7); a = np.linspace(-1, 1, k); edge = [(-35 - 17.0 * v - 1.0 * v * v, 21.5 - 5.5 * v * v) for v in a]
    ax = [(-31.0, 2.2), (-27, 5.4), (-22.0, 11.5)][:3]; body = [(-28.5, 2.0), (-27.5, 6.0), (-23.0, 11.0), *[(x, y - 2.6) for x, y in edge], (-46.0, 10.0), (-42.5, 6.0), (-41.5, 2.0)]
    h.add(flat(body, 1.5, BLADE, 0.35)); m0 = [(x, y - 2.8) for x, y in edge]; rim = []
    for i in range(k): rim.append(np.array([(m0[i][0], m0[i][1], 0.74), (edge[i][0], edge[i][1], 0.03), (m0[i][0], m0[i][1], -0.74)]))
    g = Part(np.vstack(rim), [], EDGE)
    for i in range(k - 1): g.f += [(3 * i, 3 * i + 3, 3 * i + 4, 3 * i + 1), (3 * i + 1, 3 * i + 4, 3 * i + 5, 3 * i + 2)]
    g.m = [EDGE] * len(g.f); h.add(orient(g, lambda c: (0, 0.35, c[2])))
    for s in (-1, 1):
        h.add(flat([(-31, 4.2), (-30, 7.6), (-26.5, 11.5), (-35, 15.2), (-43.5, 10.5), (-40, 7.4), (-39, 4.2)], 0.3, on(BLUE, 0.4), 0.0, s * 0.78), hoop((-35, 9.3, s * 0.95), UP, 2.0, 0.35, on(GILT, 0.8), 14, 4), stud((-35, 9.3, s * 0.95), (0, 0, s), 1.0, GILT, 1.0))
    h.add(flat([(-28.5, -2.0), (-31.0, -8.0), (-41.5, -18.5), (-39.0, -9.5), (-41.5, -2.0)], 1.5, BLADE, 0.4), flat([(-31.2, -7.8), (-41.5, -18.5), (-34.6, -9.2)], 0.9, EDGE, 0.2))
    h.add(turned([(-62, 2.4, GILT), (-61, 3.1), (-58.6, 3.1), (-57.6, 2.4)], 12), turned([(-27.6, 2.5, GILT), (-26.8, 3.0), (-25.4, 3.0), (-24.6, 2.5)], 12), turned([(-45.4, 2.5, GILT), (-44.6, 3.0), (-43.2, 3.0), (-42.4, 2.5)], 12))
    for i in range(3 if fine() else 0):  # a tassel under the head
        an = 0.9 + 2.1 * i; h.add(streamer([(-59.5, 2.6 * math.cos(an), 2.6 * math.sin(an)), (-63, 4.4 * math.cos(an), 4.0 * math.sin(an) - 1), (-70, 4.6 * math.cos(an + 0.3), 3.6 * math.sin(an) - 4.5)], 2.2, WINE, 5, 0.3))
    s = shaft(0, 166, 2.05, WOOD, (), GILT, 10); s.add(turned([(-7.5, 0.1, BLADEDK), (-3.2, 1.5), (-0.4, 2.5, IRONDK), (4.6, 2.6), (5.4, 2.1)], 10), turned([(98, 2.2, IRONDK), (99, 2.55), (101, 2.55), (102, 2.2)], 10))
    for x in (20, 60, 124, 146): s.add(turned([(x - 0.8, 2.1, GILTDK), (x - 0.5, 2.45), (x + 0.5, 2.45), (x + 0.8, 2.1)], 9))
    return dict(HalberdHead=h, HalberdShaft=s)


def lance():
    q = shaft(-30, 100, 1.95, WOOD, (28, 84), GILT, 10); q.add(turned([(-37.5, 0.08, BLADEDK), (-33.2, 1.4), (-30.4, 2.3, IRONDK), (-26, 2.4), (-25.4, 2.0)], 10), grip(-9.5, 7.5, 2.15, turns=6, over=1.95))
    q.add(turned([(10.5, 2.1, GILT), (12, 5.4), (13.4, 6.6), (14.2, 6.6), (13.8, 5.0), (15.0, 2.6), (17.4, 2.05)], 16))  # a hand guard
    q.add(turned([(93, 2.1, IRONDK), (94, 2.9, BLADE), (99.5, 2.6), (103, 2.1), (105.5, 1.7)], 12)); st = [(102, -1.6, 1.6, 1.3), (105, -3.4, 3.4, 1.4), (108.5, -4.9, 4.9, 1.35), (113, -4.7, 4.7, 1.2), (121, -2.9, 2.9, 0.9), (127, -1.2, 1.2, 0.5), (130, -0.05, 0.05, 0.05)]
    q.add(blade(st, BLADE, EDGE, 0.34, 0.22, BLADEDK))
    for s in (-1, 1): q.add(claw([(96, s * 2.0, 0), (98.5, s * 6.4, 0), (103.5, s * 9.6, 0)], 1.25, GILT, n=7, steps=6), stud((97, 0, s * 2.7), (0, 0, s), 0.8, GILT, 0.8))
    cols = R(9, 5); g = []  # the pennant, tied behind the head, its weight how far down it
    for i in range(cols + 1): u = i / cols; g.append([(90 - 34 * u, 2.0 + 1.6 * u + (v * (1 - 0.55 * u) + (1.5 if u > 0.6 else 0) * (u - 0.6) * (1 if v > 0.5 else 0)) * 9.0, -0.2 * u) for v in (0, 0.25, 0.5, 0.75, 1)])
    p = surf(g, WINE, 0.3, WINE.mix(Mat(0, 0, 0), 0.2), mid=(70, 5, -9), walls='bs'); p.add(tube([r[0] for r in g], 0.32, GILT, 4), tube([r[-1] for r in g], 0.32, GILT, 4))
    return dict(Lance=q, LancePennant=(p, lambda x, y, z: min(1, max(0, (90 - x) / 34))))


def curved(top, foot, wide, r, m, inner, thick=1.0, rows=9, cols=9, tip=0.0, at=0.0):
    """A shield's plate, its face to x: `wide(v)` its half width at v (0 the top, 1 the foot), rolled round an upright axis `r` behind."""
    rows, cols = R(rows, 6), R(cols, 5); g = []
    for i in range(rows + 1):
        v = i / rows; z = top + (foot - top) * v; w = wide(v); g.append([(at + r * (math.cos(u * w / r) - 1) - tip * (abs(v - 0.4)) ** 2, r * math.sin(u * w / r), z - (1 - v) * 0.0) for u in np.linspace(-1, 1, cols)])
    return surf(g, m, thick, inner, mid=(at - 60, 0, (top + foot) / 2), walls='tbs'), np.array(g)


def heater():
    f = lambda v: 11.4 * (1.0 if v < 0.38 else max(0, math.cos((v - 0.38) / 0.62 * pi / 2)) ** 0.75 + 0.012); q, g = curved(12.5, -16.5, f, 13.5, BLUE, LEATHERDK, 1.1, 10, 11, 3.0, 5.6)
    edge = np.vstack([g[0], g[1:, -1], g[::-1][1:, 0]]); q.add(tube(edge, 0.8, STEEL, 6, closed=True)); t = q.tree()
    lay = lambda pts, r, m, off=0.5: tube([(t.ray_cast(Vector((60, y, z)), Vector((-1, 0, 0)))[0] or Vector((5, y, z)))[:] for y, z in pts], r, on(m, 0.8), 5)
    q.add(lay([(0, z) for z in np.linspace(11.5, -15, R(9, 5))], 0.65, GILT), lay([(y, 3.2) for y in np.linspace(-10.6, 10.6, R(9, 5))], 0.65, GILT)); n = R(18, 10)
    q.add(lay([(4.6 * math.cos(a), 3.2 + 4.6 * math.sin(a)) for a in np.linspace(0, tau, n)], 0.4, GILT)); q.add(lathe([(5.8, 3.6), (6.6, 3.2), (8.0, 1.7), (8.6, 0.05)], on(STEEL, 1.0), 14).move(0, 0, 3.2))
    for a, z in ((-8.5, 9.6), (8.5, 9.6), (-8.2, -3), (8.2, -3), (0, -12.5)): c = t.ray_cast(Vector((60, a, z)), Vector((-1, 0, 0)))[0]; q.add(stud(c[:] if c else (4, a, z), AX, 0.8, STEEL, 1.0))
    q.add(tube([(3.2, -2.6, 0), (0.0, -2.4, 0), (0.0, 2.4, 0), (3.2, 2.6, 0)], 0.75, LEATHER, 5)); return q


def lightbringer():
    q = grip(-7.0, 2.4, 1.55, PALE, hx(0xb09a68, 0.3), 5); q.add(turned([(2.0, 1.5, GILT), (2.4, 2.1), (3.2, 2.1), (3.6, 1.6)], 12))
    q.add(ball((-9.5, 0, 0), (1.9, 2.5, 1.5), GILT, 12, 8), hoop((-9.5, 0, 0), UP, 3.0, 0.5, GILTDK, 20)); n = 10
    for i in range(n): a = tau * i / n; d = np.array([math.cos(a), math.sin(a), 0]); q.add(claw([(-9.5, 0, 0) + d * 3.1, (-9.5, 0, 0) + d * 4.6, (-9.5, 0, 0) + d * 5.8], 0.55, GILT, n=5, steps=4))
    for s in (-1, 1):
        q.add(cabochon((-9.5, 0, s * 1.3), (0, 0, s), 1.0, SUN, GILT, 0.8)); k = R(8, 5)
        q.add(tube(smooth_path([(3.6, s * 0.6, 0), (3.8, s * 4, 0), (2.6, s * 7.4, 0), (-0.4, s * 9.8, 0)], k), np.interp(np.linspace(0, 1, k), [0, 0.5, 1], [1.3, 1.25, 0.5]), GILT, 8), ball((-0.6, s * 9.9, 0), 0.95, GILTDK, 8, 5))
        q.add(claw([(4.2, s * 1.8, 0), (6.4, s * 3.8, 0), (9.6, s * 4.4, 0)], 0.8, GILT, n=6, steps=5))  # a wing up the blade's root
        q.add(cabochon((3.7, 0, s * 1.1), (0, 0, s), 1.35, SUNHOT, GILT, 1.0))
    q.add(box((3.7, 0, 0), (1.5, 2.0, 1.3), GILT, 0.4))
    st = [(5, -2.6, 2.6, 0.85), (9, -3.0, 3.0, 0.9), (24, -2.75, 2.75, 0.8), (40, -2.5, 2.5, 0.68), (50, -2.3, 2.3, 0.6), (55.5, -1.3, 1.3, 0.4), (59, -0.05, 0.05, 0.05)]
    b = blade(st, hx(0xcdc6b2, 0.9), hx(0xeeeade, 1.0), 0.26, 0.2, hx(0xd8c288, 0.8))
    for s in (-1, 1): b.add(box((29, 0, s * 0.62), (20.5, 0.42, 0.14), on(SUN, 0.8)))
    b.add(runes(12, 48, 0.72, SUNHOT, 4, 0.9, 5)); q.add(b); return q


def sabre():
    q = grip(-6.2, 2.4, 1.4, hx(0x23403d, 0.25), hx(0x4d7a72, 0.3), 5); q.add(turned([(-9.0, 0.5, GILTDK), (-8.4, 1.5), (-7.2, 1.9, GILT), (-6.2, 1.5)], 10))
    q.add(box((3.4, 0, 0), (0.8, 4.6, 1.3), GILT, 0.4), ball((3.4, 4.8, 0), 1.0, GILT, 8, 5)); k = R(9, 5); q.add(tube(smooth_path([(3.4, -4.4, 0), (1.0, -7.6, 0), (-3.6, -6.6, 0), (-7.4, -1.6, 0)], k), np.interp(np.linspace(0, 1, k), [0, 0.45, 1], [1.0, 0.85, 0.5]), GILT, 7, flat=1.35))
    n = R(10, 5); st = []
    for i in range(n): u = i / n; c = 4.5 * u * u; w = 2.7 * (1 - 0.5 * u ** 3); st.append((5 + 48 * u, c - w, c + w * 0.85, 0.75 - 0.3 * u))
    st.append((53, 4.45, 4.55, 0.05)); q.add(blade(st, hx(0x8aa0a8, 1.0), EDGE, 0.3, 0.2, hx(0x5d7d84, 0.9), back=BLADEDK), box((5.4, 0, 0), (1.0, 2.6, 1.0), GILTDK, 0.3))
    for s in (-1, 1): q.add(gem((3.4, 0, s * 1.25), (0, 0, s), 0.9, 1.6, lit(0.42, 0.95, 0.86), 0.8, GILT, (0, 1, 0)))
    return q


def quarterstaff():
    # the shaft from its butt at 0 to 149 (the lantern's neck), the lantern round 0
    s = shaft(0, 149, 1.95, IRON, (), BLADE, 10); s.add(turned([(-12, 0.08, BLADE), (-5, 1.7), (-0.6, 2.7, IRONDK), (2, 2.8), (2.8, 2.0)], 10))
    for x in (38, 58, 78, 98, 118, 138): s.add(turned([(x - 1.6, 2.0, GILT if x in (98, 138) else BLADEDK), (x - 1.2, 2.75), (x + 1.2, 2.75), (x + 1.6, 2.0)], 10))
    s.add(grip(3.5, 36, 2.1, turns=10, over=1.95), grip(60, 76, 2.1, turns=5, over=1.95))
    q = turned([(-11.5, 1.9, GILTDK), (-10.4, 3.0), (-9.4, 6.6, GILT), (-8.2, 7.2), (-7.4, 6.8), (-7.2, 2.0)], 12); q.add(turned([(7.2, 2.0, GILT), (7.4, 6.8), (8.2, 7.2), (9.6, 5.6), (12.0, 2.4), (14.2, 1.2), (17.0, 0.08)], 12))
    for a in ang(6): d = np.array([0, math.cos(a), math.sin(a)]); q.add(tube([d * 6.5 - (7.6, 0, 0), d * 8.6 - (3, 0, 0), d * 8.6 + (3, 0, 0), d * 6.5 + (7.6, 0, 0)], 0.62, STEEL, 5), ball(d * 8.9, 0.95, GILT, 7, 5))
    q.add(hoop((0, 0, 0), AX, 8.5, 0.4, STEEL, 18, 5)); o = [(-6.4, 0.3), (-2.6, 3.6), (2.2, 3.9), (6.4, 0.3)]
    c = lathe(o, SUN, 6, True, True, 5); c.add(ball((0, 0, 0), 5.6, SUN.but(alpha=0.22), 10, 7))
    return dict(Quarterstaff=s, StaffLantern=q, StaffFlame=c)


def warhammer():
    # its head round 0, the striking faces to both sides; the handle from 0 (its butt) to 88
    q = box((0, 0, 0), (7.6, 9.6, 7.2), STONE, 1.2)
    for s in (-1, 1):
        q.add(turned([(9.0, 7.0, STONEDK), (10.0, 8.6, BRASS), (12.4, 9.2), (14.6, 9.0, STONE), (15.6, 7.8), (16.0, 6.8, STONEDK), (16.05, 0.05)], 8, cap0=False).turn('z', s * pi / 2))
        q.add(box((0, 0, s * 7.0), (5.4, 6.8, 0.9), STONEDK, 0.5), cabochon((0, 0, s * 7.6), (0, 0, s), 2.3, EMBER, BRASS, 1.0)); q.add(*[stud((a * 5.6, b * 7.4, s * 7.2), (0, 0, s), 0.9, BRASS, 0.8) for a in (-1, 1) for b in (-1, 1)])
    q.add(turned([(-15.5, 2.3, IRONDK), (-13.6, 3.6, BRASS), (-10.8, 4.0), (-7.0, 4.6)], 10), turned([(7.2, 4.4, BRASS), (9.0, 4.0), (10.8, 2.6), (13.4, 1.1), (14.4, 0.08)], 8))
    if fine(): q.add(crack(q.copy().tree(), [(-6, -8, 9), (-2, -5, 9), (-3.4, -1, 9)], EMBER, 0.35, 0.8, (0, 0, 90)))
    s = shaft(0, 88, 2.0, WOODDK, (), BRASS, 9); s.add(grip(4, 34, 2.15, turns=9, over=2.0), turned([(-4.5, 0.6, BRASSDK), (-4.0, 2.6), (-1.6, 3.1, BRASS), (0.4, 2.4)], 10), turned([(35, 2.1, BRASS), (35.6, 2.6), (37.4, 2.6), (38, 2.1)], 10), turned([(62, 2.05, IRONDK), (62.6, 2.6), (76, 2.7), (77, 2.2)], 10))
    sp = Part()  # the Swing stance's spikes
    for s2 in (-1, 1):
        for a, b, l in ((0, 0, 8), (0, 1, 5), (0, -1, 5), (1, 0, 5), (-1, 0, 5)): sp.add(lathe([(0, 1.9 if l > 6 else 1.3), (l * 0.4, 1.1 if l > 6 else 0.75), (l, 0.05)], BRASS, 7).turn('z', s2 * pi / 2).move(a * 4.6, s2 * 15.8, b * 4.6))
    return dict(Warhammer=q, WarhammerShaft=s, WarhammerSpikes=sp)


def censer():
    h = turned([(-7.0, 1.2, BRASSDK), (-6.0, 2.2, BRASS), (-4.8, 1.7), (-3.6, 1.75, WINE), (5.0, 1.75), (6.0, 2.2, BRASS), (8.0, 1.8), (8.6, 1.2)], 12); h.add(hoop((10.2, 0, 0), UP, 2.0, 0.5, BRASS, 14))
    l = hoop((0, 0, 0), UP, 1.0, 0.36, BRASS, 12, 5); l.v[:, 0] *= 2.1
    # the head hangs from its ring at the top: the bowl, a pierced lid, smoke holes alight
    q = Part(); T = lambda p, n=16, **k: turned(p, n, **k).turn('y', -pi / 2)
    q.add(T([(-9.6, 1.0, BRASSDK), (-9.0, 3.6), (-8.0, 2.4), (-7.0, 5.0, BRASS), (-4.6, 8.2), (-1.4, 9.5), (0.2, 9.7), (0.8, 10.3, GILT), (1.8, 10.3), (2.3, 9.4), (3.0, 9.0, BRASS), (5.6, 7.4), (8.0, 4.4), (9.6, 2.4, GILT), (10.6, 2.9), (11.4, 1.6), (12.4, 0.6)]))
    q.add(hoop((0, 0, 14.0), (0, 1, 0), 1.8, 0.5, GILT, 14)); n = 8
    for i, a in enumerate(ang(n)):
        d = np.array([math.cos(a), math.sin(a), 0]); q.add(orient(ball(d * 8.3 + (0, 0, 4.4), (1.15, 1.15, 1.3), on(EMBER, 0.8), 7, 5), lambda c, d=d: c - d * 7)) ; q.add(tube([d * 9.9 + (0, 0, 1.2), d * 10.2 + (0, 0, -2.5), d * 8.4 + (0, 0, -6), d * 4 + (0, 0, -8.4)], 0.45, GILT, 5))
        if fine(): d2 = np.array([math.cos(a + pi / n), math.sin(a + pi / n), 0]); q.add(ball(d2 * 6.2 + (0, 0, 7.0), 0.8, on(EMBER, 0.8), 6, 4), ball(d2 * 9.6 - (0, 0, 1.6), 0.75, on(EMBER, 0.8), 6, 4))
    q.add(tube([(0, 0, -9.4), (0, 0, -12.0)], [0.9, 0.05], GILT, 6, up=AX)); return dict(CenserHaft=h, ChainLink=l, Censer=q)


def bulwark():
    # a panel 10 wide across x, its face to -y (out from its holder), z up; its two ends, the boss, and the whole kite as it is thrown (flat)
    p = box((0, 0, -0.6), (5.0, 1.2, 13.4), BLUE, 0.3); p.add(box((0, -1.0, 3.2), (5.0, 0.7, 0.8), on(GILT, 0.4)), box((0, -1.0, -5.6), (5.0, 0.7, 0.8), on(GILT, 0.4)), box((0, -0.4, 12.9), (5.05, 1.7, 0.9), STEEL, 0.3), box((0, -0.4, -14.1), (5.05, 1.7, 0.9), STEEL, 0.3))
    p.add(box((0, -1.1, 8.0), (4.0, 0.35, 2.6), on(BLUELT, 0.3), 0.2), box((0, -1.1, -1.2), (4.0, 0.35, 2.4), on(BLUELT, 0.3), 0.2), box((0, -1.1, -9.8), (4.0, 0.35, 2.4), on(BLUELT, 0.3), 0.2)); p.add(*[stud((x, -1.9, z), (0, -1, 0), 0.6, STEEL, 0.8) for x in (-4.0, 4.0) for z in (3.2, -5.6)], box((0, 1.25, -0.6), (4.8, 0.3, 12), LEATHERDK))
    e = side([(0, 13.8), (2.6, 11.5), (3.6, 4), (3.6, -8), (1.8, -13.5), (0, -15)], 3.4, STEEL, 0.7); e.add(*[stud((1.8, -1.8, z), (0, -1, 0), 0.7, GILT, 0.8) for z in (8, 0, -8)])
    b = lathe([(0, 6.6), (1.0, 6.4), (1.6, 5.0), (2.8, 4.6), (4.6, 3.0), (5.4, 1.2), (5.5, 0.05)], GILT, 18); b.add(cabochon((5.0, 0, 0), AX, 1.7, LIGHT, GILTDK, 1.0), *[stud((0.9, 5.7 * math.cos(a), 5.7 * math.sin(a)), AX, 0.55, STEEL, 0.8) for a in ang(8)])
    for s in (-1, 1): b.add(claw([(0.6, 0, s * 5.5), (1.0, 0, s * 9), (0.4, 0, s * 12.5)], 1.6, GILT, n=6, steps=5), claw([(0.6, s * 5.5, 0), (0.8, s * 9, 0), (0.2, s * 12, 0)], 1.4, GILT, n=6, steps=5))
    o = [(0, -13), (8, -11), (11, -4), (8, 5), (0, 15), (-8, 5), (-11, -4), (-8, -11)]; k = flat(o, 1.8, BLUE, 0.4); k.add(tube([(x, y, 0) for x, y in o], 1.0, STEEL, 6, closed=True))
    for s in (-1, 1): k.add(box((0, 1, s * 1.0), (0.6, 12.5, 0.3), on(GILT, 0.4)), box((0, -3, s * 1.0), (9.4, 0.6, 0.3), on(GILT, 0.4)), lathe([(0.8, 4.0), (1.5, 3.6), (2.8, 1.8), (3.2, 0.05)], on(GILT, 0.8), 14).turn('y', -s * pi / 2).move(0, -3, 0))
    return dict(BulwarkPanel=p, BulwarkEnd=e, BulwarkBoss=b, BulwarkKite=k)


def rapier():
    q = grip(-6.0, 3.4, 1.35, turns=6); q.add(turned([(-10.2, 0.4, GILTDK), (-9.4, 1.6), (-8.0, 2.1, GILT), (-6.6, 1.5), (-5.8, 1.3)], 12)); k = R(9, 5)
    q.add(turned([(6.4, 1.3, GILTDK), (6.7, 3.0, GILT), (7.6, 4.9), (8.6, 5.9), (8.9, 5.6), (8.2, 4.2), (7.9, 1.2)], 18))  # the cup
    for s in (-1, 1): q.add(tube(smooth_path([(5.0, 0, 0), (5.2, s * 4, 0), (4.0, s * 8.2, 0)], k), np.linspace(0.75, 0.5, k), GILT, 6), ball((3.9, s * 8.4, 0), 1.0, GILT, 8, 5))
    q.add(tube(smooth_path([(7.0, -5.0, 0), (3.0, -6.6, 0), (-3.0, -5.6, 0), (-8.2, -1.4, 0)], k), 0.6, GILT, 6), tube(smooth_path([(6.6, 4.4, 1.5), (3.6, 4.6, 2.6), (0.6, 2.6, 1.8), (-0.6, 0.8, 0.8)], k), 0.42, GILT, 5), tube(smooth_path([(6.6, 4.4, -1.5), (3.6, 4.6, -2.6), (0.6, 2.6, -1.8), (-0.6, 0.8, -0.8)], k), 0.42, GILT, 5))
    q.add(tube([(5.2, 0, 0), (7.8, 0, 0)], 1.1, GILTDK, 8)); b = blade([(0, -1.35, 1.35, 1.0), (10, -1.3, 1.3, 0.95), (40, -1.05, 1.05, 0.8), (80, -0.75, 0.75, 0.6), (92, -0.5, 0.5, 0.4), (98, -0.04, 0.04, 0.04)], BLADE, EDGE, 0.4, 0.25, BLADEDK)
    b.add(box((2, 0, 0), (2.4, 1.7, 1.1), GILTDK, 0.3)); return dict(Rapier=q, RapierBlade=b)


def vowguard():
    w = hx(0xf3f1ea, 0.9); q = grip(-6.6, 1.8, 1.45, LEATHER, LEATHERDK, 5); q.add(ball((-8.6, 0, 0), (2.0, 2.3, 1.7), SILVER, 12, 8), turned([(-7.4, 1.5, SILVER), (-6.8, 1.9), (-6.2, 1.5)], 10)); k = R(8, 5)
    for s in (-1, 1):
        for j, (x, y, r) in enumerate(((1.0, 10.8, 1.3), (3.4, 8.2, 1.05), (5.6, 5.6, 0.85))): q.add(claw([(3.0, s * 1.0, 0), (4.6 - 0.8 * j, s * y * 0.55, 0), (x, s * y, 0)], r, SILVER, n=7, steps=6))  # a winged guard
        q.add(cabochon((3.0, 0, s * 1.0), (0, 0, s), 1.55, LIGHT, SILVER, 1.0))
    q.add(box((3.0, 0, 0), (1.6, 2.0, 1.3), SILVER, 0.4)); b = blade([(4, -2.9, 2.9, 0.95), (8, -3.2, 3.2, 0.95), (24, -2.75, 2.75, 0.8), (38, -2.4, 2.4, 0.6), (42.5, -1.4, 1.4, 0.4), (45.5, -0.05, 0.05, 0.05)], w, LIGHT, 0.2, 0.22, LIGHT); q.add(b)
    f = lambda v: 12.5 * (0.92 + 0.08 * math.sin(v * pi) if v < 0.42 else max(0, math.cos((v - 0.42) / 0.58 * pi / 2)) ** 0.7 + 0.012); s0, g = curved(14, -17, f, 12.5, SILVER, LEATHERDK, 1.2, 10, 11, 3.0, 5.4)
    edge = np.vstack([g[0], g[1:, -1], g[::-1][1:, 0]]); s0.add(tube(edge, 0.95, STEEL, 6, closed=True)); t = s0.tree(); G2, _ = curved(10.6, -12.5, lambda v: 9.4 * (1 if v < 0.4 else max(0, math.cos((v - 0.4) / 0.6 * pi / 2)) ** 0.75 + 0.012), 12.5, on(LIGHT, 0.5), LIGHT, 0.4, 8, 9, 2.6, 5.95); s0.add(G2)
    hit = lambda y, z: np.array((t.ray_cast(Vector((60, y, z)), Vector((-1, 0, 0)))[0] or Vector((5, y, z)))[:]) + (0.7, 0, 0)
    for pts in ([(0, 13), (0, 4)], [(0, 4), (0, -15)], [(-11, 6), (0, 1)], [(11, 6), (0, 1)], [(-8, -5), (0, 1)], [(8, -5), (0, 1)]): s0.add(tube([hit(pts[0][0] + (pts[1][0] - pts[0][0]) * u, pts[0][1] + (pts[1][1] - pts[0][1]) * u) for u in np.linspace(0, 1, R(5, 3))], 0.75, on(SILVER, 0.9), 5))
    s0.add(lathe([(6.4, 3.8), (7.2, 3.4), (8.6, 1.8), (9.1, 0.05)], on(SILVER, 1.2), 14).move(0, 0, 1), cabochon((8.6, 0, 1), AX, 1.4, LIGHT, SILVER, 1.4), tube([(3.2, -2.6, 0), (0.0, -2.4, 0), (0.0, 2.4, 0), (3.2, 2.6, 0)], 0.75, LEATHER, 5))
    return dict(VowSword=q, VowShield=s0)


def gauntlet():
    # the Arc Knuckles' right one: over a fist round 0, the arm along x, its back to +y as the fist's (weapon_kit), the thumb's end up
    I = hx(0x2f3744, 0.8); C = hx(0xc58a3c, 0.95); q = lathe([(-19, 4.4), (-18, 5.2), (-10, 5.9), (-6.5, 5.6), (-5.6, 4.6)], I, 14, False, False); q.add(lathe([(-18.6, 4.1), (-6.0, 4.3)], IRONDK, 12, True, True))
    for x in (-16.2, -12.8, -9.4): q.add(turned([(x - 1.3, 5.4, C), (x - 0.8, 6.7), (x + 0.8, 6.7), (x + 1.3, 5.4)], 14), hoop((x + 1.7, 0, 0), AX, 6.0, 0.32, on(ARC, 0.5), 16, 4))
    q.add(box((0.3, 0.4, 0), (4.6, 5.0, 5.4), I, 1.6), box((3.8, 1.4, 0), (2.0, 4.6, 5.9), GUNLT, 1.0), box((-0.6, 5.0, 0), (3.6, 1.1, 4.4), C, 0.6), box((-0.4, 6.1, 0), (2.4, 0.4, 2.8), on(ARC, 0.6), 0.2))
    for i in range(4): z = -4.2 + 2.8 * i; q.add(turned([(5.4, 1.45, C), (6.8, 1.35), (7.8, 0.7), (7.9, 0.05)], 8, (0, 2.0, z)), box((4.2, -2.6, z), (2.0, 1.4, 1.15), IRONDK, 0.4))
    q.add(box((5.9, 2.0, 0), (0.3, 1.0, 5.4), on(ARC, 0.8)), box((0.6, -2.6, 5.4), (2.6, 1.5, 1.2), GUNLT, 0.5), tube([(-6, 4.6, 3), (-3.2, 6.2, 3), (0, 5.8, 3)], 0.5, on(ARC, 0.4), 5), tube([(-6, 4.6, -3), (-3.2, 6.2, -3), (0, 5.8, -3)], 0.5, on(ARC, 0.4), 5))
    return q


def parts():
    return {**greatsword(), **halberd(), **lance(), 'HeaterShield': heater(), 'Lightbringer': lightbringer(), 'Sabre': sabre(), **quarterstaff(), **warhammer(), **censer(), **bulwark(), **rapier(), **vowguard(), 'Gauntlet': gauntlet()}

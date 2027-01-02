"""The Ninja's weapons (weapons.py): folded steel with its temper line, silk wraps, lacquer, paper and iron. Frame: weapon_kit.py."""
from weapon_kit import *

SILK = hx(0x1b1d2b, 0.25); SILKLT = hx(0x3c4160, 0.3); SKINW = hx(0xd9d2bf, 0.2); TSU = hx(0x2a2622, 0.7); GOLDC = hx(0xcfa04a, 0.95); SAYA = hx(0x14151f, 0.9); STEELB = hx(0x96a3b8, 1.0); STEELDK = hx(0x4b5568, 0.9); STAR = hx(0x77839a, 1.0); STARDK = hx(0x363d4c, 0.8)
TEMPER = lit(0.80, 0.90, 1.0); PAPER = hx(0xf4e8cc, 0.08); PAPERDK = hx(0xd8c69e, 0.08); SEAL = hx(0xc93030, 0.1); JADE = lit(0.42, 0.92, 0.66); JADED = hx(0x3f8d68, 0.5); BLOODL = lit(1.0, 0.34, 0.40); LILAC = lit(0.74, 0.68, 1.0); SAGE = hx(0x86a874, 0.5); SAGEDK = hx(0x3a4a30, 0.4)
FAN = hx(0xe9dfc8, 0.1); FANDP = hx(0xb9c9d8, 0.1); SUN = hx(0xc8322e, 0.15); RIB = hx(0x39313a, 0.5); IRONB = hx(0x5a6377, 0.9)
X = (1, 0, 0); UP = (0, 0, 1)


def hilt(x0, x1, r, tie=SILKLT, n=6):
    """A silk-wrapped hilt: ray skin in diamonds between the crossing ties."""
    q = turned([(x0, r * 0.92, SILK), (x0 + 0.3, r), (x1 - 0.3, r), (x1, r * 0.92)], 10, flat=0.8); k = R(n, 3); w = (x1 - x0) / k
    for i in range(k if fine() else 0):
        c = x0 + (i + 0.5) * w
        for s in (-1, 1):
            q.add(plate([(-0.42 * w, 0), (0, -r * 0.62), (0.42 * w, 0), (0, r * 0.62)], 0.16, SKINW).aim((c, 0, s * r * 0.78), (0, 0, s), X))
            q.add(tube([(c - w / 2, -r * 0.95, s * 0.2), (c, 0, s * r * 0.98), (c + w / 2, r * 0.95, s * 0.2)], 0.28, tie, 4, flat=0.5), tube([(c - w / 2, r * 0.95, s * 0.2), (c, 0, s * r * 0.98), (c + w / 2, -r * 0.95, s * 0.2)], 0.28, tie, 4, flat=0.5))
    return q


def tsuba(x, r, m=TSU, rim=GOLDC, flat_=0.85, holes=4):
    q = turned([(x - 0.55, r * 0.92, rim), (x - 0.45, r), (x + 0.45, r), (x + 0.55, r * 0.92)], 22); q.add(turned([(x - 0.7, 0.05, m), (x - 0.7, r * 0.84), (x + 0.7, r * 0.84), (x + 0.7, 0.05)], 20))
    for a in ang(holes) + pi / 4: q.add(*[cabochon((x + s * 0.65, r * 0.55 * math.cos(a), r * 0.55 * math.sin(a)), (s, 0, 0), r * 0.16, rim, m, 0.4) for s in (-1, 1)] if fine() else [])
    q.v[:, 2] *= flat_; return q


def edged(L, w0, w1, bow, s, t=0.8, n=9, tip=5.0, ridge=0.42):
    """A single-edged blade along x: its edge to `s` (1 right), its point curving the other way; a ridge, the temper line inside the edge."""
    k = R(n, 4); st = []
    for i in range(k + 1): u = i / k; x = (L - tip) * u; c = -s * bow * (x / L) ** 2; w = w0 + (w1 - w0) * u; st.append((x, c, w, t * (1 - 0.3 * u)))
    rows = []
    for x, c, w, h in st: rows.append(np.array([(x, c - s * w * 0.5, 0.45 * h), (x, c + s * w * (0.5 - ridge) * 0.4, h), (x, c + s * w * 0.5, 0.02), (x, c + s * w * (0.5 - ridge) * 0.4, -h), (x, c - s * w * 0.5, -0.45 * h)]))
    c = -s * bow; rows.append(np.array([(L, c - s * w1 * 0.42, 0.1), (L, c - s * w1 * 0.4, 0.12), (L, c - s * w1 * 0.36, 0.0), (L, c - s * w1 * 0.4, -0.12), (L, c - s * w1 * 0.42, -0.1)]))
    q = solid_out(skin(rows, STEELB)); col = [STEELB, EDGE, EDGE, STEELB, STEELDK]
    for i in range((len(rows) - 1) * 5): q.m[i] = col[i % 5]
    for z in (-1, 1):
        p = [(x, c + s * w * (0.27 + 0.05 * math.sin(i * 2.1)), z * (h * 0.52)) for i, (x, c, w, h) in enumerate(st)]; q.add(tube(p, [0.16] * len(p), on(TEMPER, 0.5), 3))
    return q


def katana():
    q = hilt(-6.4, 7.6, 1.55); q.add(turned([(-8.4, 0.05, GOLDC), (-8.2, 1.2), (-7.2, 1.7), (-6.2, 1.5)], 12, flat=0.8), tsuba(8.0, 4.7), turned([(8.4, 1.5, GOLDC), (11.6, 1.6), (12.6, 1.5)], 8, flat=0.6)); q.add(*[tube([(-7.4, 0, -1.2), (-8.6, 0.8, -3.2), (-9.4, 0.4, -6.0)], [0.4, 0.35, 0.5], SEAL, 5)])
    return dict(Katana=q, KatanaBlade=edged(100, 3.6, 2.6, 5.0, -1, 0.75, 10, 5.5))


def nodachi():
    q = hilt(-22, 2.6, 1.9, hx(0x6b2430, 0.3), 9); q.add(turned([(-24.4, 0.05, GOLDC), (-24.2, 1.6), (-23, 2.2), (-21.8, 1.9)], 12, flat=0.8), tsuba(4.0, 6.0, holes=6), turned([(4.6, 2.0, GOLDC), (7.6, 2.0), (8.4, 1.8)], 8, flat=0.6)); q.add(*[streamer([(-23.4, s * 0.6, -0.6), (-26, s * 1.8, -3), (-28.5, s * 2.2, -8)], 1.2, SEAL, 5, 0.3) for s in (-1, 1)])
    return dict(NodachiHilt=q, NodachiBlade=edged(98, 6.4, 4.2, 4.0, 1, 1.05, 11, 8.0))


def star4(R_, waist, t, m, lt, bore, hooked=False, n=4):
    """A throwing star lying flat: each point ridged, its edges ground bright."""
    q = Part()
    for a in ang(n):
        p = [(waist * 0.6, -waist * 0.95), (R_ * 0.42, -waist * (0.66 if not hooked else 1.15)), (R_ * 0.74, -waist * (0.32 if not hooked else 0.95)), (R_, 0.0)] ; o = [(R_ * 0.6, waist * (0.46 if not hooked else 0.05)), (R_ * 0.36, waist * (0.74 if not hooked else 0.42)), (waist * 0.6, waist * 0.95)]
        body = flat([(waist * 0.2, 0)] + p + o, t, m, t * 0.22); q.add(body.turn('z', a)); r = tube([(waist * 0.7, 0, 0), (R_ * 0.5, -waist * (0.1 if not hooked else 0.35), 0), (R_ * 0.93, 0, 0)], [t * 0.95, t * 0.75, t * 0.2], lt, 4); q.add(r.turn('z', a))
        e = [np.array(v) for v in p]; q.add(tube([(x, y - 0.02, 0) for x, y in p], [t * 0.34] * 4, on(EDGE, 0.4), 4).turn('z', a))
    q.add(hoop((0, 0, 0), UP, bore, bore * 0.3, lt, 18, 6), turned([(-t * 0.75, 0.05, STARDK), (-t * 0.75, bore * 0.8), (t * 0.75, bore * 0.8), (t * 0.75, 0.05)], 16).turn('y', -pi / 2)); return q


def bo():
    q = turned([(-67, 0.3, SAGE), (-66.4, 2.6), (-57, 2.8), (-56.9, 3.1, SAGEDK), (-55, 3.1), (-54.9, 1.95, WOODLT), (0, 2.2), (54.9, 1.95), (55, 3.1, SAGEDK), (56.9, 3.1), (57, 2.8, SAGE), (66.4, 2.6), (67, 0.3)], 11)
    for s in (-1, 1):
        q.add(grip(s * 15 - 6.5, s * 15 + 6.5, 2.4, WRAP, WRAPLT, 6, over=2.17)); q.add(*[turned([(x - 0.4, 2.8, GOLDC), (x - 0.2, 3.05), (x + 0.2, 3.05), (x + 0.4, 2.8)], 11) for x in (s * 59, s * 64)], *[turned([(x - 0.35, 2.05, WOODDK), (x, 2.3), (x + 0.35, 2.05)], 10) for x in (s * 28, s * 41, s * 48)])
        q.add(*[streamer([(s * 53, 1.8 * k, -0.6), (s * 52, 3.4 * k, -3.0), (s * 50, 3.8 * k, -8.0)], 1.5, JADED, 5, 0.3) for k in (-1, 1)])
    return q


def nunchaku():
    # a stick, its chain's end at 0
    q = turned([(-1.2, 0.6, IRONB), (-0.6, 1.3), (1.6, 1.5), (2.0, 1.4, SAYA), (12, 1.45), (22.6, 1.6), (24.6, 1.75, GOLDC), (26.2, 1.75), (27, 1.1), (27.1, 0.05)], 8); q.add(hoop((-1.7, 0, 0), (0, 1, 0), 1.0, 0.32, IRONB, 10, 4), *[turned([(x - 0.4, 1.6 + x * 0.008, GOLDC), (x + 0.4, 1.6 + x * 0.008)], 8) for x in (4.0, 21.0)], grip(12, 19.5, 1.5, hx(0x5b2a2a, 0.2), hx(0x87503f, 0.2), 4, over=1.56)); return q


def kunai():
    q = hoop((-4.4, 0, 0), UP, 2.5, 0.62, STAR, 18, 6); q.add(grip(-2.0, 5.0, 1.15, SILK, SILKLT, 5), turned([(4.6, 1.2, GOLDC), (5.0, 1.7), (5.8, 1.7), (6.2, 1.2)], 10)); q.add(blade([(5.8, -1.3, 1.3, 0.8), (7.4, -2.8, 2.8, 0.85), (10.4, -3.2, 3.2, 0.8), (14.6, -1.8, 1.8, 0.55), (18.4, -0.05, 0.05, 0.05)], STAR, EDGE, 0.42, 0.0))
    for s in (-1, 1): q.add(tube([(7.0, 0, s * 0.95), (9.2, 1.0, s * 0.9), (11.0, -0.6, s * 0.75), (13.6, 0.2, s * 0.6)], 0.2, on(TEMPER, 0.5), 3))  # the dragon's coil
    q.add(streamer([(-6.6, 0, 0), (-9.4, 0.8, -1.4), (-13.0, 0.0, -4.6)], 1.7, SEAL, 5, 0.3)); return q


def needles():
    n = turned([(-1.6, 0.25, GOLDC), (-0.4, 0.52), (3.4, 0.5), (3.6, 0.3, STEELB), (10.6, 0.24), (12.4, 0.03)], 6); n.add(ball((-2.0, 0, 0), 1.2, JADE, 9, 6)); b = turned([(-0.4, 0.35, STARDK), (0.4, 0.62), (4.8, 0.6), (5.0, 0.4, STEELB), (16.4, 0.3), (18.4, 0.03)], 6); b.add(ball((-1.0, 0, 0), 1.35, BLOODL, 9, 6)); return dict(AcuNeedle=n, BloodNeedle=b)


def spirit_fan():
    q = Part(); n = R(12, 8); half = 1.0; t = np.linspace(-half, half, n + 1); ring = lambda r, z=0.0: [(r * math.cos(a), r * math.sin(a), z + (0.35 if i % 2 else -0.35) * r / 16) for i, a in enumerate(t)]
    q.add(surf([ring(5), ring(9), ring(12.5), ring(16)], hx(0xcdeedd, 0.1), 0.22, hx(0x9fd2b8, 0.1), mid=(8, 0, -40), walls='bs')); q.add(tube(ring(16.1), 0.42, GOLDC, 5), tube(ring(5), 0.3, JADED, 4))
    for a in np.linspace(-half, half, 7): q.add(tube([(0, 0, 0), (15.6 * math.cos(a), 15.6 * math.sin(a), 0.3)], [0.55, 0.3], JADED if abs(a) < 0.99 else hx(0x2b6b4d, 0.6), 5))
    q.add(cabochon((0, 0, 0.5), UP, 0.9, JADE, GOLDC, 1.0), *[ball((11.6 * math.cos(a), 11.6 * math.sin(a), 0.5), (1.5, 1.5, 0.16), on(JADE, 0.6), 9, 4) for a in (-0.5, 0.0, 0.5)], streamer([(-0.4, 0, 0), (-3, 0.4, -2), (-6, -0.4, -7)], 1.2, JADED, 5, 0.3)); return q


def tessen():
    # one leaf of the iron fan, 18 degrees wide, and the guard stick at each end
    a = math.radians(10.5); r = lambda k, z0, z1: [(k * math.cos(a), -k * math.sin(a), z0), (k, 0, z1), (k * math.cos(a), k * math.sin(a), z0)]
    q = surf([r(3.4, 0, 0.1), r(8.6, -0.1, 0.3)], FANDP, 0.2, FANDP, mid=(8, 0, -40), walls='bs'); q.add(surf([r(8.6, -0.1, 0.3), r(9.6, -0.1, 0.35), r(12.6, -0.15, 0.45), r(17, -0.2, 0.6)], FAN, 0.2, FANDP, mid=(8, 0, -40), walls='bs'), surf([r(9.9, 0.06, 0.52), r(12.3, 0.02, 0.6)], on(SUN, 0.6), 0.06, SUN, mid=(8, 0, -40), walls='bs'))
    q.add(tube([(0, 0, 0.0), (9, 0, 0.35), (17.4, 0, 0.66)], [0.42, 0.36, 0.26], RIB, 4), tube(r(17.2, 0.0, 0.55), 0.42, IRONB, 5)); g = side([(-1.6, -0.7), (-1.6, 0.9), (6, 1.0), (17.8, 0.9), (18.6, 0.2), (17.8, -0.6)], 1.2, IRONB, 0.3); g.add(cabochon((0, 0, 0.9), UP, 1.0, GOLDC, GOLDC, 0.8), *[box((x, 0, 1.0), (1.2, 0.34, 0.1), on(GOLDC, 0.4)) for x in (5, 9.5, 14)]); return dict(TessenLeaf=q, TessenGuard=g)


def ofuda():
    q = flat([(0, -4.4), (13, -4.4), (13, 4.4), (0, 4.4)], 0.24, PAPER, 0.0); z = 0.17
    for s in (-1, 1):
        q.add(*[box(((a + b) / 2, y, s * z), ((b - a) / 2, 0.22, 0.05), on(SEAL, 0.4)) for a, b, y in ((0.7, 12.3, -3.7), (0.7, 12.3, 3.7))], *[box((x, 0, s * z), (0.22, 3.7, 0.05), on(SEAL, 0.4)) for x in (0.9, 12.1)])
        q.add(hoop((6.4, 0, s * z), UP, 2.3, 0.3, on(SEAL, 0.6), 16, 4, flat=0.3), tube([(3.0, -1.2, s * z), (6.4, 1.0, s * z), (9.8, -1.2, s * z)], 0.34, on(INK, 0.6), 4, flat=0.4), tube([(6.4, -2.0, s * z), (6.4, 2.0, s * z)], 0.34, on(INK, 0.6), 4, flat=0.4), tube([(10.2, -1.8, s * z), (10.9, 0, s * z), (10.2, 1.8, s * z)], 0.28, on(INK, 0.6), 4, flat=0.4))
    return q


def kusari():
    # the sickle: 0 where its wooden grip ends, the blade hooking to the right and back; the weight, a ring at its top
    q = turned([(-17.4, 0.05, IRONB), (-17, 1.6), (-15.4, 2.0), (-14.6, 1.7, WOOD), (-6, 1.55), (-1.4, 1.75), (-0.8, 2.3, IRONB), (2.4, 2.3), (2.8, 0.8)], 10); q.add(hoop((-18.0, 0, 0), (0, 1, 0), 1.1, 0.36, IRONB, 12, 4), grip(-13.6, -4.6, 1.7, SILK, SILKLT, 5, over=1.69)); k = R(9, 5); u = np.linspace(0, 1, k)
    bz = lambda a, c, b, v: np.array(a) * (1 - v) ** 2 + np.array(c) * 2 * v * (1 - v) + np.array(b) * v * v; rows = []
    for v in u:
        o = bz((1.8, -1.5), (12.5, 7.5), (-5.0, 19.0), v); i = bz((-0.9, 0.8), (4.0, 7.6), (-5.0, 18.9), v); m = o * 0.62 + i * 0.38; h = 0.85 * (1 - 0.75 * v); rows.append(np.array([(*o, 0.35 * h), (*m, h), (*i, 0.02), (*m, -h), (*o, -0.35 * h)]))
    b = skin(rows, STEELB); col = [STEELB, EDGE, EDGE, STEELB, STEELDK]
    for i in range((k - 1) * 5): b.m[i] = col[i % 5]
    q.add(solid_out(b)); w = turned([(-7.6, 0.05, IRONB), (-7.4, 2.4), (-6, 4.6), (4.6, 5.6), (6.2, 4.6), (7.0, 2.0), (7.1, 0.05)], 8); w.add(hoop((8.2, 0, 0), (0, 1, 0), 1.6, 0.5, STAR, 12, 5), *[turned([(x - 0.5, r, GOLDC), (x + 0.5, r)], 8) for x, r in ((-3.6, 5.2), (3.0, 5.65))]); w.add(*[box((-0.4, 0, 0), (2.0, 0.6, 0.2), on(LILAC, 0.3)).move(0, 0, 5.3).turn('x', a) for a in ang(4)]); return dict(KusariSickle=q, KusariWeight=w)


def fuma():
    q = Part(); R_ = 24.0; bz = lambda a, c, b, v: np.array(a) * (1 - v) ** 2 + np.array(c) * 2 * v * (1 - v) + np.array(b) * v * v; P = lambda a, r: (r * R_ * math.cos(a), r * R_ * math.sin(a))
    for a in ang(4):
        lead = [bz(P(-0.55, 0.25), P(-0.5, 0.62), P(0, 1.0), v) for v in np.linspace(0, 1, R(8, 4))]; trail = [bz(P(0, 1.0), P(0.2, 0.5), P(0.6, 0.29), v) for v in np.linspace(0, 1, R(6, 3))][1:]
        q.add(flat([(2.0, 0)] + [tuple(p) for p in lead + trail], 1.7, STARDK, 0.5).turn('z', a), tube([(*p, 0) for p in lead], [0.62] * (len(lead) - 1) + [0.1], on(EDGE, 0.4), 4).turn('z', a)); c = [bz(P(-0.1, 0.27), P(-0.12, 0.5), P(-0.02, 0.86), v) for v in np.linspace(0, 1, R(5, 3))]
        for s in (-1, 1): q.add(tube([(*p, s * 0.9) for p in c], np.linspace(0.6, 0.12, len(c)), on(GOLDC, 0.3), 4).turn('z', a), stud((R_ * 0.3, 0.6, s * 0.9), (0, 0, s), 0.75, GOLDC, 0.5).turn('z', a))
    q.add(hoop((0, 0, 0), UP, 4.4, 1.3, IRONB, 20, 7), hoop((0, 0, 0), UP, 6.4, 0.6, GOLDC, 22, 5), turned([(-0.8, 0.05, SAYA), (-0.8, 3.6), (0.8, 3.6), (0.8, 0.05)], 16).turn('y', -pi / 2)); return q


def parts(): return dict(BoStaff=bo(), NunStick=nunchaku(), Kunai=kunai(), SpiritFan=spirit_fan(), Ofuda=ofuda(), Shuriken=star4(10, 3.6, 1.3, STAR, STEELB, 1.7), GreatStar=star4(20, 4.6, 2.2, STAR, STEELB, 2.8), Fuma=fuma(), **katana(), **nodachi(), **needles(), **tessen(), **kusari())

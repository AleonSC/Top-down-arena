"""The Knight's works in Blender, and two things others put down: `Tools/Blender/build.sh relics [TrojanHorse Ballista ...]` writes
Assets/Resources/Models/<Name>.bytes; posed by Game/Views/Models/AbilityRelics.cs. Sizes are px of the arena, as the looks draw them."""
from weapon_kit import *
from ability_kit import *

PIECES = ('wheel', 'arm', 'string', 'windlass', 'bolt', 'nut', 'chain', 'plank', 'under', 'link', 'foreU', 'foreL', 'hindU', 'hindL', 'paw', 'tail', 'wine', 'horn', 'pane', 'gem', 'lead', 'crack', 'crackB', 'post', 'plate', 'rim', 'crest', 'wear', 'stake', 'canister', 'pennant', 'fuse', 'glove', 'tower', 'lintel')
W0 = Mat(1, 1, 1); K0 = Mat(0, 0, 0); FELT = Mat(0.42, 0.09, 0.10, 0.08); STONE = Mat(0.55, 0.57, 0.61, 0.08); STONEDK = Mat(0.39, 0.41, 0.45, 0.06); OLDGOLD = Mat(0.86, 0.63, 0.24, 0.85)


def dim(alpha=1.0, bias=0.0): return lit(0.5, 0.5, 0.5, alpha, bias)                # a light the game colours (bmHot: a white-hot one would keep its own)
def vary(m, i, seed=1, k=0.22):
    """The same wood or stone, this board's own shade of it."""
    r = rnd(i + 0.31, seed) * 2 - 1; return m.mix(W0, 0.55 * k * r) if r > 0 else m.mix(K0, -k * r)
def up(q): return q.turn('y', -pi / 2)                                       # turned on x: stood up, x is now z
def down(q): return q.turn('y', pi / 2)                                      # hung: x is now how far down
def post(prof, n=12, at=(0, 0, 0)): return up(turned(prof, n)).move(*at)
def boards(x0, x1, n, y, z, h, m, seed=1, gap=0.35, bev=0.35, along='y', wild=0.0):
    """A floor of boards from x0 to x1, each `y` half as long across (or along)."""
    q = Part(); w = (x1 - x0) / n
    for i in range(n): c = x0 + (i + 0.5) * w; d = wild * (rnd(i, seed + 5) - 0.5); b = box((c, d, z), (w / 2 - gap / 2, y, h), vary(m, i, seed), bev); q.add(b if along == 'y' else b.turn('z', pi / 2))
    return q
def staved(path, a, b, m, count=14, p=2.3, seed=1, deep=0.035, steps=None, up=(0, 0, 1)):
    """A body of bent boards along a path, a seam between each two."""
    if not best(): count = max(7, int(round(count * (0.75 if fine() else 0.5))))
    n = count * (3 if fine() else 1); s = lambda u, t: 1 - deep * (int(round(t / tau * n)) % 3 == 0) if fine() else 1.0
    q = sweep(path, a, b, m, n / Q.k, True, True, up, p, s, steps); k = len(q.f)
    for i in range(k - 2): q.m[i] = vary(m, (i % n) // (n // count), seed)
    return q
def band(x, r, w, m, n=24, t=0.8, rivets=0, rm=None, squash=1.0):
    """An iron hoop round something on x."""
    q = turned([(x - w, r - 0.6, m), (x - w, r + t * 0.8), (x - w * 0.8, r + t), (x + w * 0.8, r + t), (x + w, r + t * 0.8), (x + w, r - 0.6)], n, flat=squash, cap0=False, cap1=False)
    if rivets and fine(): q.add(*[stud((x, (r + t) * math.cos(a), (r + t) * squash * math.sin(a)), (0, math.cos(a), math.sin(a)), w * 0.36, rm or lighter(m, 0.2), 0.6, h=0.8) for a in ang(rivets) + 0.13])
    return q
def lay(outline, m, thick, at, face=1, bias=0.8):
    """A badge cut from a sheet, seen from +x (or from -x): its outline (y, z) round `at`."""
    q = plate(outline, thick, on(m, bias), 0.0)
    if face < 0: q.turn('z', pi)
    return q.move(at[0] + face * thick, at[1], at[2])
def sun(r0, r1, n=12, turn=0.0): return [((r0 if k % 2 == 0 else r1) * math.cos(turn + k * pi / n), (r0 if k % 2 == 0 else r1) * math.sin(turn + k * pi / n)) for k in range(2 * n)]
def round_(r, n=18): n = sides(n, 7); return [(r * math.cos(tau * k / n), r * math.sin(tau * k / n)) for k in range(n)]
def kite(w, h): return [(0, -h), (w * 0.55, -h * 0.55), (w * 0.94, -h * 0.02), (w, h * 0.62), (w * 0.55, h * 0.78), (0, h * 0.84), (-w * 0.55, h * 0.78), (-w, h * 0.62), (-w * 0.94, -h * 0.02), (-w * 0.55, -h * 0.55)]
def crossed(a, b, w): return [(-w, -b), (w, -b), (w, -w), (a, -w), (a, w), (w, w), (w, b), (-w, b), (-w, w), (-a, w), (-a, -w), (-w, -w)]
def rope(path, r, m, twist=0.34, n=None):
    """Three strands laid round each other."""
    P = smooth_path(path, n or max(3, R(14, 4)))
    if not best(): return tube(P, r, m, 5)
    d = np.gradient(P, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; u0 = np.eye(3)[int(np.argmin(np.abs(d).mean(0)))]; L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]; q = Part()
    for k in range(3):
        o = []
        for i, p in enumerate(P): s = unit(np.cross(u0, d[i])); w = np.cross(d[i], s); a = tau * k / 3 + twist * L[i] / r; o.append(p + r * 0.5 * (math.cos(a) * s + math.sin(a) * w))
        q.add(tube(o, r * 0.62, vary(m, k, 3, 0.2), 5))
    return q


# --- The Trojan Horse -----------------------------------------------------------------------------------------------------

def horse():
    wood = look('HorseWoodC', 0.16); dk = look('HorseWoodDark', 0.14); lt = look('HorseWoodLight', 0.18); iron = look('HorseIron', 0.8); gold = Mat(0.93, 0.70, 0.30, 0.9); slit = look('HorseSlitDark')
    # the cart it stands on: boards across two long beams, iron at the corners, a rope to pull it by
    c = boards(-47, 37, 12, 19.6, 14.2, 1.2, lt, 3, 0.5, 0.4, wild=1.4); c.add(box((-5, 17.5, 10.6), (43, 2.1, 2.5), dk, 0.5), box((-5, -17.5, 10.6), (43, 2.1, 2.5), dk, 0.5))
    for x in (-31, 23): c.add(barrel_axle(x, iron, dk))
    for sx in (-1, 1):
        c.add(box((-5 + sx * 43.4, 0, 12.0), (1.6, 21.0, 3.6), dk, 0.5))
        for sy in (-1, 1):
            c.add(box((-5 + sx * 42.2, sy * 18.0, 12.2), (3.4, 3.5, 4.1), iron, 0.4)); c.add(*[stud((-5 + sx * (40.4 + 3.4 * j), sy * 21.4, 12.2 + 2 * k), (0, sy, 0), 0.6, gold, 0.6) for j in (0, 1) for k in (-1, 1)] if fine() else [])
    if fine(): c.add(rope([(39.6, 12, 12), (46, 9, 8.5), (51.5, 0, 6.4), (46, -9, 8.5), (39.6, -12, 12)], 0.95, look('BaRope')), *[hoop((39.8, s * 12, 12), (0, 1, 0), 1.9, 0.55, iron, 12) for s in (-1, 1)])
    # its legs: square timbers, a peg through each knee, an iron shoe
    for x, fore in ((-29, 0), (18, 1)):
        for s in (-1, 1):
            y = s * 11.0; k = 1 if fore else -1
            c.add(sweep([(x + (-1.5 if fore else -3.0), y, 45), (x + (0.5 if fore else -5.0), y * 1.03, 36), (x + (1.8 if fore else 0.8), y * 1.05, 27.5), (x + (0.6 if fore else -3.4), y * 1.05, 20), (x, y * 1.05, 15.2)], (6.4, 6.2, 4.0, 3.2, 3.6), (8.2 if fore else 9.4, 7.0 if fore else 8.6, 4.2, 3.4, 4.0), vary(wood, x + s, 4), 14, True, True, (1, 0, 0), 3.4, None, R(9, 5)))
            c.add(sweep([(x, y * 1.05, 20.0), (x + 0.6, y * 1.05, 17.4), (x + 1.0, y * 1.05, 15.2)], (3.9, 4.6, 5.0), (4.2, 5.0, 5.6), iron, 12, True, True, (1, 0, 0), 3.0)); c.add(stud((x + (1.8 if fore else 0.6), y + s * 4.0, 28), (0, s, 0), 1.5, gold, 0.6))
    # its barrel of staves, hooped with iron; a hatch on its back; a shuttered slit in a frame each side by three
    b = staved([(-45, 0, 49), (-42, 0, 48.6), (-36, 0, 48), (-24, 0, 47.6), (-6, 0, 48), (12, 0, 48.6), (22, 0, 50), (28, 0, 51), (31.5, 0, 51.6)], (6, 11.6, 16.0, 18.6, 18.8, 18.4, 15.8, 11.0, 5.0), (6, 11.6, 16.2, 18.8, 19.0, 18.8, 16.6, 12.0, 5.6), wood, 18, 2.15, 5, 0.03)
    for x, r in ((-27, 18.7), (-12.5, 19.0), (13.6, 18.6)): b.add(band(x, r, 1.9, iron, 30, 0.8, 14, gold).move(0, 0, 48))
    for s in (-1, 1):
        for x in (-19.8, -4.6, 3.8):
            y = s * 18.7; b.add(box((x, y, 50.4), (3.7, 1.5, 3.3), dk, 0.5), box((x, y + s * 1.0, 50.4), (2.8, 0.8, 1.7), slit)); b.add(box((x, y + s * 1.3, 54.1), (4.2, 1.7, 0.7), lt, 0.25))
    b.add(boards(-9, 9, 4, 7.4, 0, 1.0, lt, 8, 0.4, 0.3).move(0.5, 0, 67.4), box((0.5, 0, 66.6), (10.2, 8.6, 1.0), dk, 0.4))
    for y in (-4.6, 4.6): b.add(box((-1.5, y, 68.6), (8.4, 1.0, 0.45), on(iron, 0.4), 0.2), up(turned([(-1.4, 1.2, iron), (1.4, 1.2)], 8)).turn('x', pi / 2).move(-9.6, y, 68.4)); b.add(*[stud((x, y, 69.0), (0, 0, 1), 0.55, gold, 0.6) for x in (-6, 0, 6)] if fine() else [])
    b.add(hoop((7.0, 0, 69.0), (0.3, 0, 1), 2.0, 0.5, gold, 16))
    b.add(*[plate(sun(4.6, 2.6, 8), 0.8, gold, 0.2).aim((31.6, 0, 47.0), (1, 0, -0.1)), stud((32.2, 0, 46.9), (1, 0, -0.1), 1.6, look('HorseSlitDark', 0.6), 0.6)])
    # the neck: the same staves, a comb of boards for a mane; the head carved in planks, bridled in gold
    n = staved([(17, 0, 50), (23, 0, 57), (29, 0, 66), (33.5, 0, 75), (36.5, 0, 84), (37.5, 0, 88)], (9.0, 8.8, 7.2, 5.6, 4.8, 3.6), (13.6, 13.0, 10.4, 8.2, 6.8, 4.6), wood, 14, 2.6, 9, 0.03, R(10, 6), (-1, 0, 0.6))
    n.add(*[sweep([p - np.array(d) * 1.6, p + np.array(d) * 1.6], (a, a), (b_, b_), m, 20, True, True, (-1, 0, 0.6), 2.6) for p, d, a, b_, m in ((np.array([26.6, 0, 62.0]), (0.55, 0, 0.83), 8.6, 12.4, iron), (np.array([34.2, 0, 77.0]), (0.36, 0, 0.93), 5.9, 8.5, iron))])
    fins = R(9, 5); path = smooth_path([(8.5, 0, 63), (17.4, 0, 74.4), (24.4, 0, 84.4), (29.4, 0, 93.0), (36.0, 0, 97.0)], fins)
    for i, p in enumerate(path):
        u = i / (fins - 1); d = unit([-0.80 + 0.75 * u, 0, 0.60 + 0.4 * u]); o = np.array([[-4.2, -2.6], [5.4, -2.9], [8.6, -0.4], [5.8, 2.7], [-4.2, 2.6]]) * (1.0 - 0.25 * abs(u - 0.4))
        n.add(side([(x, z) for x, z in o], 2.6, vary(dk, i, 6, 0.3), 0.35).aim(p, d, (0.6, 0, 0.8)))
    h = Part(); h.add(staved([(-8, 0, -0.6), (-4, 0, 0.4), (1, 0, 0.6), (7, 0, -0.4), (13, 0, -1.4), (17, 0, -2.0), (18.6, 0, -2.4)], (3.4, 5.4, 5.8, 4.7, 3.8, 3.9, 2.6), (4.4, 7.0, 7.4, 5.6, 4.4, 4.2, 2.8), lt, 10, 3.0, 11, 0.03))
    h.add(box((13.4, 0, -4.2), (5.6, 3.95, 0.45), on(slit, 0.3)))
    for s in (-1, 1):
        h.add(turned([(-0.6, 4.2, dk), (0.5, 4.2), (0.9, 3.2, wood), (1.0, 0.05)], 16).aim((-0.6, s * 5.2, -1.6), (0.05, s, 0)), stud((16.0, s * 3.7, -0.7), (0.4, s, 0.2), 1.0, slit, 0.6)); h.add(ball((4.6, s * 4.75, 3.0), (2.6, 0.8, 2.1), dk, 12, 7))
        h.add(ear((-3.4, s * 3.3, 5.6), (-4.6, s * 4.8, 14.0), 2.4, 1.1, wood, slit, face=(1, -0.2 * s, 0))); h.add(sweep([(-3.0, s * 5.7, 5.0), (0.5, s * 6.0, -1.5), (10.4, s * 4.5, -3.2)], 0.4, 0.75, on(gold, 0.5), 5)); h.add(hoop((10.4, s * 4.6, -3.2), (0, 1, 0), 1.6, 0.5, gold, 12))
    h.add(sweep([(9.6, 0, -1.0), (11.2, 0, -1.2)], (4.8, 4.6), (5.6, 5.3), gold, 16, True, True, (0, 0, 1), 3.0), sweep([(-3.4, 0, 0.6), (-1.9, 0, 0.8)], (6.1, 6.2), (7.7, 7.8), gold, 18, True, True, (0, 0, 1), 3.0)); h.add(plate(sun(2.6, 1.5, 6), 0.7, gold, 0.15).aim((1.6, 0, 8.4), (0.25, 0, 1), (1, 0, 0)))
    h.add(*[side([(-3.0, -1.4), (3.4 - j, -1.6), (6.0 - j, 0.2), (3.0 - j, 1.6), (-3.0, 1.4)], 2.0, vary(dk, j, 7, 0.3), 0.3).aim((-4.6 + 2.6 * j, 0, 9.8 - 0.8 * j), (0.72, 0, 0.62 - 0.2 * j), (-0.6, 0, 0.8)) for j in range(3)])
    e = Part()
    for s in (-1, 1): e.add(ball((5.1, s * 5.35, 3.0), (1.5, 0.55, 1.15), dim(bias=1.2), 12, 7), ball((5.3, s * 5.8, 3.0), (0.55, 0.3, 0.75), on(slit, 2.2), 8, 5))
    at = (41.6, 0, 87.6), (0.90, 0, -0.44); h.aim(*at); e.aim(*at)
    t = Part()
    for k in range(5 if fine() else 2): a = tau * k / 5; o = np.array([0, 1.7 * math.cos(a), 1.7 * math.sin(a)]); t.add(rope([o * 0.6 + (-44, 0, 52.5), o + (-49, 0, 53), o * 1.2 + (-53.4, 0, 47), o * 1.3 + (-54.5, 0, 38), o * 0.9 + (-53.6, 0, 27 + 2 * rnd(k, 3))], 1.35 if best() else 1.8, look('BaRope').mix(dk, 0.25)))
    t.add(turned([(-1.6, 3.4, gold), (-1.2, 4.2), (1.2, 4.2), (1.6, 3.4)], 12).aim((-52.6, 0, 48.6), (0.35, 0, 1), (1, 0, 0)))
    s = Part()
    for x in (-19.8, -4.6, 3.8): s.add(box((x, 20.0, 50.4), (2.6, 0.55, 1.5), lit(1, 0.95, 0.8, bias=1.0))); s.add(ball((x, 20.6, 50.4), (4.4, 1.6, 3.2), lit(1, 0.8, 0.4, 0.22), 10, 6))
    return dict(cart=c, barrel=b, neckF=n, head=h, eyes=e, rope=t, slit=s, wheel=cartwheel(wood, dk, iron, gold))


def barrel_axle(x, iron, wood): return Part().add(box((x, 0, 9.6), (3.0, 19.6, 2.2), wood, 0.4), tube([(x, -25.5, 9.6), (x, 25.5, 9.6)], 1.7, iron, 9))
def cartwheel(wood, dk, iron, gold, r=9.6):
    """Turning on y: planks pegged to a cross, an iron tyre."""
    q = turned([(-2.1, r - 1.0, iron), (-2.4, r), (2.4, r), (2.1, r - 1.0)], 26, cap0=False, cap1=False).turn('z', pi / 2); n = 5
    for i in range(n):
        x0, x1 = -8.8 + 17.6 * i / n, -8.8 + 17.6 * (i + 1) / n; f = lambda x: math.sqrt(max(0.1, (r - 0.6) ** 2 - x * x)); X = np.linspace(x0 + 0.12, x1 - 0.12, 4)
        q.add(side([(x, f(x)) for x in X] + [(x, -f(x)) for x in X[::-1]], 3.4, vary(wood, i, 2, 0.3), 0.25))
    for s in (-1, 1): q.add(*[box((0, s * 2.1, z), (8.0 - abs(z) * 0.3, 0.55, 1.1), dk, 0.25) for z in (-4.4, 4.4)]); q.add(turned([(1.5, 3.4, iron), (2.6, 3.2), (3.4, 2.2, gold), (4.0, 1.6), (4.1, 0.05)], 14, cap0=False).turn('z', s * pi / 2))
    return q


# --- The Ballista ---------------------------------------------------------------------------------------------------------

def ballista():
    oak = look('BaOak', 0.18); dk = look('BaOakDark', 0.16); deep = look('BaOakDeep', 0.14); iron = look('BaIron', 0.8); steel = look('BaSteel', 1.0); cord = look('BaRope', 0.12); red = look('BaRed', 0.2); gold = OLDGOLD
    # its floor, square to the arena
    b = boards(-40.5, 40.5, 11, 39.5, 1.6, 0.9, oak, 2, 0.5, 0.35)
    for s in (-1, 1): b.add(box((0, s * 43.0, 2.6), (46, 3.4, 2.6), dk, 0.6), box((s * 43.0, 0, 2.7), (3.4, 39.4, 2.6), dk, 0.6))
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.add(flat([(sx * 47, sy * 47), (sx * 29, sy * 47), (sx * 29, sy * 39.4), (sx * 39.4, sy * 39.4), (sx * 39.4, sy * 29), (sx * 47, sy * 29)], 1.0, iron, 0.3, 5.4)); b.add(box((sx * 46.4, sy * 38, 2.7), (0.8, 9, 2.8), iron, 0.2), box((sx * 38, sy * 46.4, 2.7), (9, 0.8, 2.8), iron, 0.2))
            b.add(up(lathe([(0, 2.4), (1.6, 2.0), (3.0, 0.9), (3.3, 0.05)], gold, 12)).move(sx * 43, sy * 43, 5.7)); b.add(*[stud(p, (0, 0, 1), 0.85, steel, 0.6) for p in ((sx * 43, sy * 32.4, 5.9), (sx * 32.4, sy * 43, 5.9))] if fine() else [])
    b.add(post([(2.4, 23.0, iron), (3.6, 23.0), (4.4, 21.8), (4.4, 17.0, gold), (5.0, 16.6), (5.0, 15.0), (4.6, 14.6, iron), (4.6, 0.05)], 34)); b.add(*[stud((19.6 * math.cos(a), 19.6 * math.sin(a), 4.3), (0, 0, 1), 0.9, steel, 0.6) for a in ang(12)] if fine() else [])
    # what turns on it: a post, the stock with its steel runners, the torsion springs in their frame, a saddle
    f = post([(4.6, 10.5, iron), (6.0, 9.4), (8.0, 7.4, dk), (15.0, 6.2), (17.0, 8.0, iron), (19.0, 8.4)], 16)
    f.add(side([(-62, 15.2), (-60, 19.4), (-38, 20.0), (-33, 25.6), (80, 25.6), (84, 23.4), (84, 20.6), (70, 18.0), (-24, 17.2), (-34, 14.6), (-60, 13.8)], 11.6, dk, 0.9)); f.add(*[side([(-31, 24.8), (81, 24.8), (81, 20.6), (68, 18.9), (-24, 18.2)], 1.4, oak, 0.35, s * 6.4) for s in (-1, 1)])
    f.add(*[box((23.5, s * 2.9, 26.2), (57, 0.75, 0.9), steel, 0.2) for s in (-1, 1)], box((23.5, 0, 25.6), (57, 2.2, 0.35), on(deep, 0.2)))
    for x in (-26, 4, 40): f.add(box((x, 0, 21.4), (2.0, 7.6, 4.6), iron, 0.3)); f.add(*[stud((x, s * 7.6, z), (0, s, 0), 0.7, gold, 0.6) for s in (-1, 1) for z in (19, 24)] if fine() else [])
    f.add(ball((-47, 0, 20.6), (8.6, 6.4, 2.4), Mat(0.34, 0.17, 0.10, 0.3), 18, 8), box((-55, 0, 23.4), (1.3, 5.8, 3.6), Mat(0.34, 0.17, 0.10, 0.3), 0.8))
    f.add(box((66, 0, 40.4), (6.4, 21, 2.0), dk, 0.5), box((66, 0, 13.4), (6.4, 21, 2.2), dk, 0.5)); f.add(*[box((66 + sx * 5.0, sy * 5.8, 27), (1.5, 1.6, 13), oak, 0.4) for sx in (-1, 1) for sy in (-1, 1)], *[box((66, s * 21.2, 27), (4.6, 1.2, 13.6), oak, 0.4) for s in (-1, 1)])
    for s in (-1, 1):
        f.add(box((66, s * 21.8, 40.6), (6.8, 1.0, 2.6), iron, 0.25), box((66, s * 21.8, 13.3), (6.8, 1.0, 2.7), iron, 0.25))
        k = 7 if best() else 4  # its spring: a skein of cord between two bronze washers
        f.add(*[tube([(66 + 3.2 * math.cos(a), s * 13.4 + 3.2 * math.sin(a), 15.4), (66 + 2.5 * math.cos(a + 0.7), s * 13.4 + 2.5 * math.sin(a + 0.7), 27), (66 + 3.2 * math.cos(a + 1.4), s * 13.4 + 3.2 * math.sin(a + 1.4), 38.6)], 1.75, vary(cord, i, 4, 0.25), 6, up=(1, 0, 0)) for i, a in enumerate(ang(k))])
        for z, w in ((41.8, 1), (11.8, -1)): f.add(post([(0, 5.6, gold), (1.8, 5.4), (2.4, 4.4), (2.4, 1.2, iron), (3.4, 1.2), (3.6, 0.6)], 16).scale(1, 1, w).move(66, s * 13.4, z - 0.6))
    f.add(plate(kite(6.4, 9.0), 1.2, red, 0.3).move(74.6, 0, 33.0), tube([(74.9, y, z + 33.0) for y, z in kite(6.4, 9.0)], 0.7, gold, 6, closed=True, up=(1, 0, 0)), lay(crossed(3.6, 5.0, 0.9), gold, 0.5, (74.6, 0, 33.4)))
    f.add(turned([(83, 3.6, iron), (84, 4.4), (87.5, 4.0), (89.0, 2.4), (89.0, 0.05)], 14).scale(1, 1.35, 1).move(0, 0, 21.6)); f.add(*[box((-62, s * 9.8, 15.6), (3.0, 1.3, 5.2), dk, 0.4) for s in (-1, 1)], box((-62, 0, 13.4), (2.6, 10, 1.4), dk, 0.3))
    # a bow arm from its spring to its nock, 91 long, bent back; a horn tip
    a = Part(); st = smooth_path([(-7, 0, 0), (0, 0, 0), (26, -3.0, 0), (56, -3.2, 0), (80, 1.0, 0), (91, 5.4, 0)], R(16, 7)); u = np.linspace(0, 1, len(st)); a.add(sweep(st, np.interp(u, [0, 0.1, 0.5, 0.9, 1], [3.4, 4.4, 3.8, 2.4, 1.6]), np.interp(u, [0, 0.1, 0.5, 0.9, 1], [3.0, 3.8, 3.2, 2.0, 1.4]), oak, 14, p=3.0))
    a.add(sweep(st[1:-1] + np.array([0, -1.0, 0]), np.interp(u[1:-1], [0, 1], [4.0, 1.9]), np.interp(u[1:-1], [0, 1], [2.2, 1.2]), deep, 10, p=3.0))
    for x, r in ((9, 5.0), (34, 4.5), (60, 3.8)): i = int(np.argmin(np.abs(st[:, 0] - x))); a.add(sweep([st[i] - (1.6, 0, 0), st[i] + (1.6, 0, 0)], (r, r), (r * 0.92, r * 0.92), iron, 14, p=3.0))
    a.add(turned([(80, 2.6, gold), (81, 3.1), (84, 2.9), (85, 2.2)], 12).move(0, 1.6, 0), ball((91.4, 5.8, 0), (2.4, 2.4, 2.4), gold, 12, 8), hoop((88.6, 3.4, 0), (0.9, 0.42, 0), 2.6, 0.7, cord, 12)); a.move(0, -0.4, 0)
    s = rope([(0, 0, 0), (5, 0, 0), (10, 0, 0)], 0.9, lighter(cord, 0.25), n=R(9, 2))
    w = Part().add(tube([(0, -23, 0), (0, 23, 0)], 1.7, iron, 9), turned([(-8, 4.6, iron), (-7.2, 4.8), (-6.6, 3.4, cord), (6.6, 3.4), (7.2, 4.8, iron), (8, 4.6)], 14).turn('z', pi / 2))
    if fine(): w.add(*[hoop((0, y, 0), (0, 1, 0), 3.4, 0.62, vary(cord, y, 5), 14) for y in np.linspace(-5.6, 5.6, 8)])
    for sd in (-1, 1): w.add(*[Part().add(tube([(0, 0, 0), (10.6, 0, 0)], [1.25, 0.95], dk, 7), ball((10.8, 0, 0), 1.6, gold, 8, 6)).turn('y', a0 + 0.4).move(0, sd * 20.5, 0) for a0 in ang(4)], turned([(-1.8, 2.8, iron), (1.8, 2.8)], 12).turn('z', pi / 2).move(0, sd * 20.5, 0))
    n = box((-3.0, 0, 0.2), (5.0, 2.1, 1.7), iron, 0.4); n.add(*[claw([(0, s * 1.6, 0.6), (3.2, s * 1.6, 1.6), (3.0, s * 1.6, -0.6)], 0.8, steel, n=6, steps=5) for s in (-1, 1)], ball((-7.4, 0, 1.0), (1.3, 1.3, 1.3), gold, 8, 6), hoop((-9.0, 0, 0.6), (0, 1, 0), 1.7, 0.5, iron, 12))
    return dict(base=b, frame=f, arm=a, string=s, windlass=w, nut=n, bolt=bolt_())


def bolt_():
    """From its tail at 0 to its point at 110, its shaft 86 long."""
    shaft_ = look('BaShaft', 0.2); steel = look('BaSteel', 1.0); red = look('BaRed', 0.15); gold = OLDGOLD
    q = turned([(0, 1.6, look('BaOakDeep')), (0.6, 2.2), (4, 2.2, shaft_), (40, 2.5), (80, 2.2), (81, 3.0, gold), (84.5, 3.2), (86, 2.6)], 12)
    q.add(blade([(85, -2.4, 2.4, 2.2), (89, -5.6, 5.6, 1.9), (94, -5.0, 5.0, 1.7), (104, -2.0, 2.0, 0.9), (110, -0.05, 0.05, 0.05)], steel, EDGE, 0.36), blade([(85, -2.0, 2.0, 2.0), (90, -3.8, 3.8, 1.5), (102, -1.6, 1.6, 0.8), (108.6, -0.05, 0.05, 0.05)], steel, EDGE, 0.36).turn('x', pi / 2))
    for a in ang(3) + pi / 2: q.add(side([(5, 1.6), (3, 7.2), (7, 8.4), (21, 4.4), (25, 1.6)], 0.7, red, 0.15).turn('x', a - pi / 2)); q.add(side([(2.6, 7.0), (6.8, 8.9), (21.5, 4.7), (21, 4.0), (7, 7.9)], 0.95, lighter(red, 0.12)).turn('x', a - pi / 2)) if fine() else None
    for x in (27, 31, 60): q.add(turned([(x - 0.9, 2.3, gold), (x - 0.6, 2.95), (x + 0.6, 2.95), (x + 0.9, 2.3)], 12))
    return q


# --- What hangs and stands ------------------------------------------------------------------------------------------------

def siegebell():
    """Its pivot 64 over the ground; a ghost of bronze, cast with a shield and a line of runes."""
    g = Mat(0.42, 0.86, 0.80, 0.28); hi = Mat(0.80, 0.97, 0.95, 0.45); deep = Mat(0.157, 0.47, 0.51, 0.3); q = Part(); n = 34
    prof = [(3.0, 0.05, g), (3.0, 6.5), (4.4, 10.4), (7.4, 13.2), (12, 15.2), (20, 16.4), (21, 17.4, hi), (23, 17.4), (24, 16.7, g), (31, 17.8), (37, 19.6), (38, 21.0, hi), (39.6, 21.6), (40.6, 21.2, g), (45, 25.2), (49, 29.4), (50.6, 30.4, hi), (52.0, 29.6), (51.6, 27.0, deep), (45, 21.6), (36, 16.6), (20, 13.4), (9, 10.0), (6.4, 0.05)]
    q.add(turned(prof, n)); q.v = q.v @ np.array([[0, 0, -1], [0, 1, 0], [1, 0, 0]]); q.v[:, 2] += 64
    for a in ang(6): d = np.array([math.cos(a), math.sin(a), 0]); q.add(tube([d * 6.6 + (0, 0, 59.4), d * 8.2 + (0, 0, 64.6), d * 4.0 + (0, 0, 69.6), (0, 0, 70.4)], 1.35, g, 7, up=(-d[1], d[0], 0)))
    q.add(post([(68.4, 3.0, hi), (70.0, 4.0), (72.4, 4.0), (74.0, 2.6)], 14))
    r = lambda z: float(np.interp(64 - z, [p[0] for p in prof[:16]], [p[1] for p in prof[:16]]))
    for a in ang(4 if fine() else 2):  # a shield on each side of it, a cross on that
        c = np.array([math.cos(a), math.sin(a), 0]); s = plate(kite(4.6, 6.4), 1.2, on(hi, 0.4), 0.3); s.add(lay(crossed(2.4, 3.4, 0.6), deep, 0.4, (0.1, 0, 0.4))); q.add(s.aim(c * (r(34.5) + 0.7) + (0, 0, 34.5), c + (0, 0, 0.13)))
    if fine():
        for i in range(24):  # runes round its waist
            a = tau * i / 24; c = np.array([math.cos(a), math.sin(a), 0]); k = int(rnd(i, 5) * 3); s = Part()
            for p in ([(0, -1.6), (0, 1.6)], [(-0.9, -0.4), (0, 1.5), (0.9, -0.4)], [(-0.8, 1.2), (0.8, -1.2)])[k:k + 2]: s.add(tube([(0.1, y, z) for y, z in p], 0.3, lit(0.9, 1, 1, bias=0.8), 4, up=(1, 0, 0)))
            q.add(s.aim(c * (r(47.5) + 0.2) + (0, 0, 47.5), c))
        q.add(*[ball((r(27) * math.cos(a) * 1.04, r(27) * math.sin(a) * 1.04, 27.0), 0.85, hi, 7, 5) for a in ang(28)])
    k = turned([(5, 1.5, deep), (40, 1.3), (42, 2.4), (45.0, 5.0, hi), (48.6, 5.6), (52.4, 4.4), (54.6, 2.2, deep), (60, 1.5), (60.6, 0.05)], 14); k.v = k.v @ np.array([[0, 0, -1], [0, 1, 0], [1, 0, 0]]); k.v[:, 2] += 64
    # its headstock: an oak beam it swings from, strapped, a wheel of a hoop at one end
    y = box((0, 0, 73.6), (18, 4.2, 3.8), deep, 0.9); y.add(side([(-11, 77), (-7, 81.0), (7, 81.0), (11, 77)], 7.4, deep, 0.8)); y.add(*[box((x, 0, 74.4), (1.5, 4.8, 5.4), hi, 0.3) for x in (-14, 14)], *[box((x, 0, 75.6), (1.4, 4.9, 7.0), g, 0.3) for x in (-5, 5)])
    for s in (-1, 1): y.add(turned([(18, 2.4, hi), (21, 2.4), (21.6, 3.4), (23.4, 3.4), (24, 2.0)], 12).turn('z', 0 if s > 0 else pi).move(0, 0, 73.6))
    return dict(bell=q, clapper=k, yoke=y)


def standard(kind):
    """Its cloth hangs across y from the bar at 68, facing x; the pole 74 tall."""
    cloth_, dkc, trim, glowc = {'war': ('BnCrimson', 'BnCrimsonDark', OLDGOLD, (1.0, 0.42, 0.30)), 'aegis': ('BnSteelCloth', 'BnSteelDark', look('BnSilver', 1.0), (0.62, 0.80, 1.0)), 'pilgrim': ('BnIvory', 'BnIvoryDark', OLDGOLD, (1.0, 0.88, 0.55))}[kind]
    oak = look('BnOak', 0.2); od = look('BnOakDark', 0.2); iron = look('BnIron', 0.85); c0 = look(cloth_, 0.10); c1 = look(dkc, 0.10); wide, long, topz = 15.0, 44.0, 66.0; GLOW = lit(*glowc, bias=1.0)
    p = post([(-1.0, 2.3, iron), (0, 2.6), (7.5, 2.4), (8.0, 2.9), (9.6, 2.9), (10.2, 2.0, oak), (40, 1.85), (40.4, 2.5, trim), (42.4, 2.5), (43, 1.85, oak), (64, 1.7), (64.4, 2.7, iron), (71.6, 2.7), (72.2, 2.0), (74.0, 1.7, trim)], 14, (-2.4, 0, 0))
    if fine(): p.add(rope([(-2.4 + 2.0 * math.cos(a), 2.0 * math.sin(a), 24 + a * 0.75) for a in np.linspace(0, tau * 3, R(26, 8))], 0.5, c0, n=R(26, 8)))
    p.add(tube([(-0.2, -18.6, 68), (-0.2, 18.6, 68)], 1.35, oak, 9, up=(1, 0, 0)))
    for s in (-1, 1):
        p.add(turned([(17.4, 1.5, trim), (18.0, 2.3), (19.6, 2.3), (20.6, 1.4), (22.6, 2.0), (24.4, 0.9), (25.2, 0.05)], 12).turn('z', s * pi / 2).move(-0.2, 0, 68), turned([(-1.0, 1.5, iron), (-0.7, 2.0), (0.7, 2.0), (1.0, 1.5)], 10).turn('z', pi / 2).move(-0.2, s * 10.5, 68))
        p.add(rope([(-0.4, s * 17.8, 68.8), (-1.4, s * 9.0, 73.0), (-2.4, s * 1.4, 76.0)], 0.45, trim if kind != 'aegis' else look('BnSteel'), n=R(9, 3)))
    # what tops it: a spearhead between two axe blades; a spear over a ring; a sun
    if kind == 'war':
        p.add(up(blade([(74, -1.6, 1.6, 1.3), (77, -3.8, 3.8, 1.2), (80, -3.4, 3.4, 1.0), (92, -0.05, 0.05, 0.05)], trim, lighter(trim, 0.4), 0.34).turn('x', 0)).move(-2.4, 0, 0)); p.add(*[plate(_wind_([(1.4 * s, 75), (4 * s, 75.6), (8.6 * s, 71.4), (9.4 * s, 77), (8.0 * s, 82), (4 * s, 78.6), (1.4 * s, 78.8)]), 1.2, trim, 0.3).move(-1.8, 0, 0) for s in (-1, 1)])
        p.add(*[claw([(-2.4 + 1.6 * math.cos(a), 1.6 * math.sin(a), 74.4), (-2.4 + 3.4 * math.cos(a), 3.4 * math.sin(a), 71), (-2.4 + 3.0 * math.cos(a), 3.0 * math.sin(a), 65.5 + rnd(a, 3))], 0.9, vary(c0, a, 2), n=5, steps=5) for a in ang(R(9, 5))])
    elif kind == 'aegis':
        p.add(up(blade([(76, -1.4, 1.4, 1.2), (79.5, -3.4, 3.4, 1.1), (92, -0.05, 0.05, 0.05)], look('BnSilver', 1.0), W0, 0.34)).move(-2.4, 0, 0), post([(73.4, 1.8, trim), (74.2, 3.2), (75.4, 3.2), (76.4, 1.6)], 12, (-2.4, 0, 0)))
        p.add(*[claw([(-2.4, s * 1.2, 76), (-2.4, s * 5.4, 77), (-2.4, s * 7.8, 82)], 1.1, trim, n=7, steps=6) for s in (-1, 1)])
    else:
        s = plate(sun(7.6, 4.4, 10, pi / 2), 1.3, trim, 0.25); s.add(turned([(0, 3.6, trim), (0.8, 3.4), (1.6, 2.0, GLOW), (1.9, 0.05)], 16), turned([(0, 3.6, trim), (0.8, 3.4), (1.6, 2.0, GLOW), (1.9, 0.05)], 16).turn('z', pi).move(-1.3, 0, 0)); p.add(s.move(-1.7, 0, 80.6), post([(73.6, 1.9, trim), (74.4, 3.0), (75.6, 3.0), (76.6, 1.7)], 12, (-2.4, 0, 0)))
    # where it split the floor: broken flags heaved up round its foot
    for i in range(6 if fine() else 0): a = tau * i / 6 + 0.4 * rnd(i, 3); r = 4.8 + 1.8 * rnd(i, 7); p.add(block((0, 0, 0), (2.4 + rnd(i, 4), 2.0 + rnd(i, 5), 0.9), vary(STONE, i, 3), i + 1, 0.35, 2, 0.1).turn('y', -0.45 - 0.3 * rnd(i, 9)).turn('z', a).move(-2.4 + r * math.cos(a), r * math.sin(a), 0.8))
    # the cloth: a swallowtail, trimmed; its badge on both sides
    rows, cols = R(16, 7), R(13, 7) | 1; w = lambda x, y, z: min(1.0, max(0.0, (topz - z) / long)); G = np.array([[(0, v * wide, topz - long * u * (1 - (0.22 * (1 - abs(v)) if u > 0 else 0) * u)) for v in np.linspace(-1, 1, cols)] for u in np.linspace(0, 1, rows + 1)])
    m = c0.but(); m.ramp = lambda x, y, z: tuple(np.array(c0.rgb) * (1.06 - 0.30 * w(x, y, z)) + 0.0 * y); q = surf(G, m, 0.5, m, mid=(-30, 0, 45), walls='bst')
    edge = np.vstack([G[:, 0], G[-1, 1:], G[::-1, -1][1:]]); q.add(tube(edge - np.array([0.25, 0, 0]), 0.62, trim, 6, up=(1, 0, 0)))
    for s in (-1, 1):  # a stripe inside the edge, the darker border outside it
        inn = [(g[0], g[1] * 0.80, g[2]) for g in G[1:, 0]]; x = 0.35 if s > 0 else -0.85
        for sd in (-1, 1): q.add(tube([(x, sd * abs(a[1]), a[2] + 1.6 * (i == len(inn) - 1)) for i, a in enumerate(inn)], 0.42, on(trim, 0.5), 4, up=(1, 0, 0)))
        low = [(x, g[1] * 0.80, g[2] + 3.2) for g in G[-1]]; q.add(tube(low, 0.42, on(trim, 0.5), 4, up=(1, 0, 0)), tube([(x, g[1] * 0.8, topz - 4.2) for g in G[0]], 0.42, on(trim, 0.5), 4, up=(1, 0, 0)))
        at = (0.0 if s > 0 else -0.5, 0, 47.4)
        if kind == 'aegis': q.add(lay(kite(8.6, 11.4), trim, 0.5, at, s, 0.9), lay(kite(7.2, 9.8), lighter(c0, 0.06), 0.7, at, s, 1.3), lay(crossed(5.6, 7.6, 1.25), trim, 0.95, (at[0], 0, at[2] + 0.8), s, 1.7))
        elif kind == 'pilgrim': q.add(lay(sun(10.6, 6.2, 12), trim, 0.5, at, s, 0.9), lay(round_(5.4), lighter(trim, 0.3), 0.75, at, s, 1.3), lay(round_(3.9), look('BnIvory', 0.3), 0.95, at, s, 1.6), lay(crossed(2.6, 2.6, 0.7), trim, 1.15, at, s, 2.0))
        else:
            q.add(lay(round_(10.6, 24), c1, 0.4, at, s, 0.7))
            for d in (-1, 1): sw = Part().add(plate([(-0.9, -4.6), (0.9, -4.6), (1.0, 0), (1.15, 4.4), (1.3, 8.6), (0, 11.6), (-1.3, 8.6), (-1.15, 4.4), (-1.0, 0)], 0.5 + 0.15 * (d + 1), on(lighter(trim, 0.35), 1.2 + d * 0.3)), plate([(-3.4, -5.0), (3.4, -5.0), (3.4, -3.9), (-3.4, -3.9)], 0.7 + 0.15 * (d + 1), on(trim, 1.6 + d * 0.3)), plate([(-0.75, -9.4), (0.75, -9.4), (0.75, -4.8), (-0.75, -4.8)], 0.6 + 0.15 * (d + 1), on(trim, 1.2 + d * 0.3))).turn('x', d * 0.72); sw.v[:, 0] += 1.0 + 0.2 * (d + 1); sw = sw if s > 0 else sw.turn('z', pi); q.add(sw.move(*at))
    if fine():
        for i, g in enumerate(G[-1][:: 1 if best() else 2]): q.add(claw([g + np.array([-0.25, 0, 0.2]), g + np.array([-0.25, 0, -1.6]), g + np.array([-0.25, 0, -3.4])], 0.6, trim, n=5, steps=3))
    for yb in np.linspace(-12, 12, 6): q.add(hoop((-0.25, yb, 68.0), (0, 1, 0), 2.0, 0.55, c1, 10))
    q.rig(w); return dict(pole=p, cloth=q)


def _wind_(o): a = sum(o[i][0] * o[(i + 1) % len(o)][1] - o[(i + 1) % len(o)][0] * o[i][1] for i in range(len(o))); return o if a > 0 else o[::-1]


# --- Holy steel -----------------------------------------------------------------------------------------------------------

def runes_(x0, x1, z, m, n, w, seed=1, r=0.3):
    q = Part(); n = R(n, 3)
    for i in range(n):
        x = x0 + (x1 - x0) * (i + 0.5) / n; k = int(rnd(i, seed) * 4)
        for s in (-1, 1):
            for p in ([[(-1.5, 0), (1.5, 0)], [(0.6, -1), (1.5, 0), (0.6, 1)]], [[(-1.4, -1), (0, 1), (1.4, -1)]], [[(-1.4, 0), (1.4, 0)], [(0, -1), (0, 1)]], [[(-1.2, 1), (1.2, -1)], [(-1.2, -1), (1.2, 1)]])[k]: q.add(tube([(x + a * w * 1.1, b * w, s * z) for a, b in p], r, on(m, 1.0), 4))
    return q


def hallowed():
    """Point down on the ground, its guard at 128 to 141, its pommel at 178."""
    gold = OLDGOLD; gd = Mat(0.60, 0.40, 0.14, 0.8); steel = Mat(0.96, 0.92, 0.76, 1.0); edge = Mat(1.0, 0.99, 0.93, 1.0); mint = lit(0.55, 1.0, 0.80); holy = lit(1.0, 0.93, 0.62)
    q = blade([(0, -13.0, 13.0, 3.4), (4, -14.2, 14.2, 3.4), (30, -13.6, 13.6, 3.1), (82, -13.2, 13.2, 2.6), (96, -10.4, 10.4, 2.2), (114, -5.0, 5.0, 1.4), (128, -0.05, 0.05, 0.05)], steel, edge, 0.26, 0.34, Mat(0.86, 0.72, 0.42, 0.9)); q.add(runes_(22, 88, 2.6, holy, 7, 1.9, 4, 0.48))
    for s in (-1, 1):
        q.add(flat([(0, -8.4), (0, 8.4), (11, 6.4), (16, 2.4), (24, 0), (16, -2.4), (11, -6.4)], 0.8, on(gold, 0.6), 0.2, s * 3.5), stud((9, 0, s * 3.7), (0, 0, s), 2.0, mint, 1.4))
        g = smooth_path([(-6.4, 0, 0), (-5.6, s * 12, 0), (-6.6, s * 26, 0), (-12.4, s * 38, 0), (-21, s * 45.4, 0), (-28.0, s * 45.0, 0)], R(18, 8)); u = np.linspace(0, 1, len(g)); q.add(sweep(g, np.interp(u, [0, 0.12, 0.55, 0.85, 1], [7.0, 5.0, 3.9, 2.8, 0.4]), np.interp(u, [0, 0.5, 1], [4.4, 3.2, 0.5]), gold, 14, p=2.6))
        for j, (y, l) in enumerate(((9, 11), (17, 13), (25, 13), (33, 11))): q.add(claw([(-5.6 + 0.035 * max(0, y - 14) * -6, s * y, 0), (1.2 - 0.18 * (y - 9), s * (y + 3.4), 0), (l * 0.55 - 0.45 * (y - 9), s * (y + 8.4), 0)], 2.0, vary(gold, j, 3, 0.15), n=8, steps=6))  # feathers of a wing toward the blade
        q.add(ball((-28.6, s * 44.6, 0), 2.5, gd, 10, 7))
    q.add(box((-6.6, 0, 0), (7.2, 8.4, 5.2), gold, 1.4), *[cabochon((-6.6, 0, s * 5.0), (0, 0, s), 4.0, mint, gd, 1.0, 0.7) for s in (-1, 1)], *[stud((-6.6 + a * 4.6, b * 5.6, s * 5.0), (0, 0, s), 0.8, lighter(gold, 0.3), 0.6) for a in (-1, 1) for b in (-1, 1) for s in (-1, 1)] if fine() else [])
    q.add(grip(-42, -13.8, 3.6, Mat(0.35, 0.23, 0.10, 0.3), Mat(0.62, 0.45, 0.2, 0.7), 8), turned([(-43.4, 3.6, gold), (-42.8, 4.8), (-41.2, 4.8), (-40.6, 3.6)], 14))
    q.add(turned([(-59.4, 0.4, gold), (-58.6, 3.4), (-55, 7.2), (-50, 8.6), (-45.6, 6.4), (-43.4, 3.8)], 18, flat=0.72), *[cabochon((-50.6, 0, s * 5.8), (0, 0, s), 3.4, mint, gd, 1.0, 0.7) for s in (-1, 1)], hoop((-50.4, 0, 0), (0, 0, 1), 8.9, 1.0, gd, 24))
    q.v = q.v @ np.array([[0, 0, -1], [0, 1, 0], [1, 0, 0]]); q.v[:, 2] += 128
    return dict(sword=q)


def excalibur():
    """Along x from the middle of its grip's end: the guard at 24.7, the point at 190."""
    gold = OLDGOLD; gd = Mat(0.60, 0.40, 0.14, 0.8); steel = Mat(0.90, 0.93, 1.0, 1.0); blue = lit(0.62, 0.86, 1.0); jewel = lit(0.45, 0.88, 1.0); holy = lit(1.0, 0.94, 0.66)
    h = grip(1.5, 20.4, 2.5, Mat(0.33, 0.20, 0.11, 0.3), Mat(0.66, 0.50, 0.22, 0.7), 7); h.add(turned([(-9.0, 0.3, gold), (-8.4, 2.0), (-6.0, 4.4), (-2.6, 5.0), (0.4, 3.6), (1.6, 2.6)], 16, flat=0.74), *[cabochon((-3.0, 0, s * 3.5), (0, 0, s), 2.0, jewel, gd, 1.0, 0.7) for s in (-1, 1)], turned([(20.0, 2.6, gold), (20.6, 3.5), (22, 3.5), (22.6, 2.8)], 12))
    for s in (-1, 1):
        g = smooth_path([(24.7, 0, 0), (24.6, s * 7, 0), (25.4, s * 15, 0), (29.0, s * 21.4, 0), (35.0, s * 24.0, 0)], R(14, 7)); u = np.linspace(0, 1, len(g)); h.add(sweep(g, np.interp(u, [0, 0.15, 0.7, 1], [4.0, 2.7, 2.1, 0.3]), np.interp(u, [0, 0.7, 1], [2.9, 1.9, 0.3]), gold, 12, p=2.5), ball((23.6, s * 13.6, 0), 1.5, gd, 8, 6))
        h.add(claw([(26.0, s * 3.4, 0), (31.0, s * 7.2, 0), (38.0, s * 8.8, 0)], 1.7, gold, n=7, steps=6), claw([(25.4, s * 9.4, 0), (30.0, s * 13.4, 0), (35.0, s * 15.0, 0)], 1.3, gold, n=7, steps=6)); h.add(cabochon((25.4, s * 7.4, 2.3), (0, 0, 1), 1.0, jewel, gd, 1.0), cabochon((25.4, s * 7.4, -2.3), (0, 0, -1), 1.0, jewel, gd, 1.0)) if fine() else None
    h.add(box((25.0, 0, 0), (4.0, 4.6, 3.3), gold, 0.9), *[cabochon((25.0, 0, s * 3.2), (0, 0, s), 2.6, jewel, gd, 1.0, 0.7) for s in (-1, 1)])
    b = blade([(28.6, -7.4, 7.4, 1.9), (33, -7.2, 7.2, 1.9), (90, -6.9, 6.9, 1.6), (150, -6.4, 6.4, 1.25), (167.2, -5.9, 5.9, 1.05), (180, -3.0, 3.0, 0.7), (190, -0.05, 0.05, 0.05)], steel, W0.but(gloss=1.0), 0.28, 0.30, Mat(0.62, 0.72, 0.90, 0.95)); b.add(runes_(48, 150, 1.45, holy, 11, 1.15, 7, 0.3))
    for s in (-1, 1): b.add(flat([(28.6, -4.6), (28.6, 4.6), (36, 3.4), (40, 1.2), (47, 0), (40, -1.2), (36, -3.4)], 0.5, on(gold, 0.6), 0.1, s * 1.95))
    return dict(hilt=h, blade=b)


def chalice():
    gold = look('ChGold', 0.95); deep = look('ChDeep', 0.8); bowl = look('ChBowl', 0.8); pale = look('ChPale', 1.0); mint = look('ChMint'); ruby = look('ChRuby', 1.0)
    prof = [(0, 0.05, deep), (0, 20.0), (1.2, 20.4, gold), (2.2, 19.8), (2.8, 17.6, deep), (3.4, 17.4, gold), (5.4, 11.6), (8.0, 6.2), (9.4, 4.8), (9.8, 6.4, pale), (11.0, 7.2), (12.4, 6.6), (12.8, 4.6, gold), (16.4, 3.9), (17.6, 5.0), (18.4, 9.6), (20.4, 16.2), (24.0, 21.6), (29.0, 24.6), (30.0, 25.6, pale), (31.0, 25.7), (31.8, 25.0, gold), (37.6, 25.6), (39.2, 26.8, pale), (40.4, 27.0), (41.0, 26.2), (40.6, 24.8), (38, 24.2, bowl), (30, 23.0), (24.6, 19.4), (21.6, 12.6), (20.6, 0.05)]
    c = post(prof, 40); n = 8; r = lambda z: float(np.interp(z, [p[0] for p in prof[:24]], [p[1] for p in prof[:24]]))
    for i, a in enumerate(ang(n)):
        d = np.array([math.cos(a), math.sin(a), 0]); w = unit(d + np.array([0, 0, -0.55]))
        c.add(cabochon(d * (r(25.4) - 0.2) + (0, 0, 25.4), w, 1.9 if i % 2 == 0 else 1.4, ruby if i % 2 == 0 else shine(mint, 1.0, 0.8), pale, 1.0, 0.7))
        if fine(): c.add(claw([d * 6.4 + (0, 0, 17.6), d * 15.4 + (0, 0, 18.6), d * 21.2 + (0, 0, 21.8)], 1.0, pale, n=6, steps=5)) if i % 2 else c.add(cabochon(d * 14.4 + (0, 0, 4.4), unit(d * 0.6 + np.array([0, 0, 1])), 1.4, ruby, pale, 1.0))
        if best(): d2 = np.array([math.cos(a + pi / n), math.sin(a + pi / n), 0]); c.add(plate(crossed(1.5, 2.1, 0.45), 0.5, on(pale, 0.6)).aim(d2 * (r(35) + 0.3) + (0, 0, 35), d2), *[ball(d2 * 20.2 * k + (0, 0, 1.4), 0.9, pale, 7, 5) for k in (1,)])
    for s in (-1, 1): k = R(12, 6); g = smooth_path([(0, s * 24.6, 35.0), (0, s * 31.4, 38.0), (0, s * 35.0, 32.0), (0, s * 30.0, 23.8), (0, s * 20.8, 22.4)], k); c.add(tube(g, np.interp(np.linspace(0, 1, k), [0, 0.5, 1], [1.3, 1.9, 1.1]), gold, 9, up=(1, 0, 0)), ball((0, s * 34.8, 33.0), 1.9, pale, 9, 6))
    # what's in it, 22 across at the full: lit from within, its middle paler
    w = post([(-0.3, 22.0, lit(*mint.rgb)), (0, 22.0), (0.25, 15, lit(*mint.mix(W0, 0.25).rgb)), (0.35, 7, lit(*mint.mix(W0, 0.5).rgb)), (0.4, 0.05)], 30, (0, 0, 0)); w.m = [m.but(ink=False) for m in w.m]; w.add(hoop((0, 0, 0.35), (0, 0, 1), 12, 0.45, lit(1, 1, 1, 0.6, 0.4), 26, 4, 0.4), hoop((2.6, 1.0, 0.4), (0, 0, 1), 4.6, 0.4, lit(1, 1, 1, 0.7, 0.6), 18, 4, 0.4))
    return dict(cup=c, wine=w)


def holylance():
    """Point down on the ground, 46 long."""
    gold = look('LrGold', 0.9); pale = look('LrPale', 0.9); mint = shine(look('LrMint')); q = blade([(0, -0.05, 0.05, 0.05), (4, -1.8, 1.8, 0.7), (9.6, -4.4, 4.4, 1.1), (13.0, -3.4, 3.4, 1.2), (16, -1.1, 1.1, 1.0)], pale, W0.but(gloss=1.0), 0.32); q.add(blade([(2, -0.05, 0.05, 0.05), (10, -2.4, 2.4, 0.8), (15, -1.2, 1.2, 1.0)], pale, W0, 0.32).turn('x', pi / 2))
    q.add(turned([(14.6, 1.2, gold), (15.4, 2.0), (17.0, 2.0), (17.8, 1.2), (18.0, 1.0, pale), (44, 0.95), (44.4, 1.3, gold)], 10)); q.add(*[turned([(x - 0.6, 1.0, gold), (x - 0.35, 1.45), (x + 0.35, 1.45), (x + 0.6, 1.0)], 10) for x in (24, 36, 40)])
    for s in (-1, 1): q.add(claw([(28.6, s * 0.8, 0), (28.4, s * 4.2, 0), (25.6, s * 7.0, 0)], 1.15, gold, n=7, steps=6), claw([(29.4, s * 0.8, 0), (31.6, s * 3.0, 0), (34.0, s * 3.6, 0)], 0.8, gold, n=6, steps=5))
    q.add(cabochon((28.6, 0, 0.9), (0, 0, 1), 1.2, mint, gold, 1.0), cabochon((28.6, 0, -0.9), (0, 0, -1), 1.2, mint, gold, 1.0), ball((45.6, 0, 0), 1.9, gold, 11, 8), hoop((45.6, 0, 0), (1, 0, 0), 2.05, 0.35, pale, 14)); q.turn('y', -pi / 2); return dict(body=q)


# --- The Drawbridge -------------------------------------------------------------------------------------------------------

def drawbridge():
    st = Mat(0.553, 0.573, 0.608, 0.07); s2 = Mat(0.482, 0.502, 0.537, 0.06); jt = Mat(0.278, 0.294, 0.322, 0.04); oak = Mat(0.478, 0.329, 0.196, 0.15); ok2 = Mat(0.369, 0.247, 0.145, 0.14); iron = Mat(0.227, 0.239, 0.263, 0.8); rail_ = Mat(0.329, 0.220, 0.125, 0.14); gold = OLDGOLD
    # a tower: courses of dressed stone round a dark core, a battered foot, merlons, a slit, a bracket for the chain; it stands with its gate side to -y
    t = box((0, 0, 28), (14.4, 14.4, 28), jt); rows = 7 if fine() else 4; h = 52.0 / rows
    for i in range(rows):
        z = 2.0 + (i + 0.5) * h; o = 0.5 if i == 0 else 0.0
        for k in range(4):
            cuts = [-15.6, -4.6 + 3 * rnd(i, k), 5.4 + 3 * rnd(k, i + 9), 15.6] if (i + k) % 2 == 0 else [-15.6, -8.6, 0.4 + 2 * rnd(i, k + 3), 9.0, 15.6]
            if not fine(): cuts = [-15.6, 0.6 * (-1) ** (i + k) * 4, 15.6]
            for a, b in zip(cuts, cuts[1:]):
                if (k + i) % 2 == 0 and b > 15: b -= 2.4  # (one side's end stone laps the next side's)
                if (k + i) % 2 == 1 and a < -15: a += 2.4
                f = block(((14.6 + o), (a + b) / 2, z), (1.7 + o, (b - a) / 2 - 0.22, h / 2 - 0.22), vary(st if rnd(i * 7 + k, a) > 0.35 else s2, i * 5 + k + a, 2, 0.20), i * 11 + k * 3 + int(a + 20), 0.55, 2, 0.02); t.add(f.turn('z', k * pi / 2))
    t.add(block((0, 0, 55.6), (17.6, 17.6, 1.9), vary(s2, 3), 3, 0.7, 3, 0.02), block((0, 0, 1.6), (17.8, 17.8, 1.7), s2, 5, 0.7, 3, 0.02), box((0, 0, 57.8), (13.6, 13.6, 0.5), jt))
    for a in range(3):
        for b in range(3):
            if a == 1 and b == 1: continue
            t.add(block(((a - 1) * 13.2, (b - 1) * 13.2, 61.6), (3.7, 3.7, 4.4), vary(st, a * 3 + b, 6), a * 3 + b + 20, 0.6, 2, 0.03))
    for a in (0, pi): t.add(Part().add(box((17.0, 0, 33), (0.6, 1.5, 6.6), on(VOID, 0.4)), box((16.7, 0, 41.4), (1.0, 3.2, 1.2), s2, 0.3), box((16.7, 0, 24.6), (1.0, 3.2, 1.2), s2, 0.3)).turn('z', a))
    sh = plate(kite(6.6, 9.4), 1.3, Mat(0.16, 0.30, 0.58, 0.5), 0.3).move(1.3, 0, 0); sh.add(tube([(1.4, y, z) for y, z in kite(6.6, 9.4)], 0.8, gold, 6, closed=True, up=(1, 0, 0)), lay(crossed(3.8, 5.6, 0.95), gold, 0.6, (1.3, 0, 0.6))); t.add(sh.copy().turn('z', pi / 2).move(0, 17.0, 34), sh.turn('z', -pi / 2).move(0, -17.0, 34)) if fine() else None
    t.add(box((13.5, -6, 51.6), (7.6, 1.2, 1.6), iron, 0.3), box((13.5, 6, 51.6), (7.6, 1.2, 1.6), iron, 0.3), turned([(-5, 3.0, iron), (-4, 4.4), (-3, 3.0, gold), (3, 3.0), (4, 4.4, iron), (5, 3.0)], 16).turn('z', pi / 2).move(19.4, 0, 51.6))
    # the beam across the gate, 132 long
    l = box((0, 0, 47), (4.0, 66, 4.4), ok2, 0.7); l.add(box((0, 0, 52.2), (5.2, 66, 1.1), oak, 0.3)); l.add(*[box((0, y, 47.4), (4.7, 2.2, 5.0), iron, 0.3) for y in (-44, -15, 15, 44)], *[box((s * 0.0 + 3.6, y, 40.8), (0.9, 0.9, 3.0), iron, 0.2) for s in (1,) for y in np.linspace(-38, 38, 9)])
    # 22 px of its deck, from its hinge along x: two boards, the iron run along them, a rail at each side; under it the beams that show while it stands up
    p = Part().add(box((5.4, 0, 0.8), (5.1, 45.8, 1.5), oak, 0.4), box((16.4, 0, 0.8), (5.3, 45.8, 1.5), vary(oak, 1, 4, 0.25), 0.4))
    for s in (-1, 1):
        p.add(box((11, s * 29, 2.55), (11.0, 2.2, 0.35), iron)); p.add(*[stud((x, s * 29, 2.8), (0, 0, 1), 1.05, lighter(iron, 0.28), 0.5) for x in (5.4, 16.4)]); p.add(box((11, s * 46.2, 3.6), (11.0, 3.9, 3.4), rail_, 0.6), box((11, s * 46.2, 7.3), (11.0, 2.9, 0.5), iron), box((1.8, s * 46.2, 4.0), (1.3, 4.4, 4.0), iron, 0.3)); p.add(stud((1.8, s * 50.4, 4.4), (0, s, 0), 0.8, gold, 0.5), stud((1.8, s * 46.2, 8.0), (0, 0, 1), 1.0, gold, 0.5)) if fine() else None
        if best(): p.add(*[stud((x, y * s, 2.3), (0, 0, 1), 0.6, iron, 0.4) for x in (2.6, 8.2, 13.6, 19.2) for y in (14, 39)])
    u = Part().add(box((5.4, 0, -0.9), (5.1, 45.6, 0.4), ok2), box((16.4, 0, -0.9), (5.3, 45.6, 0.4), ok2), *[box((11, y, -3.2), (11.0, 2.8, 2.2), rail_, 0.4) for y in (-30, 0, 30)], box((11, 0, -2.2), (2.0, 46, 1.4), iron, 0.3))
    c = Part()  # 48 px of chain
    for i in range(8): r = Part().add(tube([(-2.2, -1.55, 0), (2.2, -1.55, 0), (3.7, 0, 0), (2.2, 1.55, 0), (-2.2, 1.55, 0), (-3.7, 0, 0)], 0.75, vary(lighter(iron, 0.12), i, 3), 5, closed=True, up=(0, 0, 1))); c.add((r if i % 2 else r.turn('x', pi / 2)).move(3 + 6 * i, 0, 0))
    return dict(tower=t, lintel=l, plank=p, under=u, chain=c)


# --- Walls of plates and glass --------------------------------------------------------------------------------------------

def shieldplate():
    """20 wide across x, 34 tall, its face to y: the wall of plates' (steel), the game's colour on it; a stake that holds such a wall."""
    s = Mat(0.93, 0.95, 1.0, 0.85); s2 = Mat(0.66, 0.69, 0.76, 0.8); d = Mat(0.40, 0.42, 0.48, 0.7); g = OLDGOLD
    bow = lambda x, y, z: (x, y - 0.030 * x * x - 0.0035 * (z - 17) ** 2, z); o = [(-9.6, 2.0), (-7.4, 0), (7.4, 0), (9.6, 2.0), (9.6, 27), (7.0, 32.2), (0, 34), (-7.0, 32.2), (-9.6, 27)]
    face = lambda outl, y, t, m, bev=0.0: plate([(-x, z) for x, z in outl][::-1], t, m, bev).turn('z', pi / 2).move(0, y, 0)
    top = lambda x: float(np.interp(x, [-9.6, -7, 0, 7, 9.6], [27, 32.2, 34, 32.2, 27])); lo = lambda x: float(np.interp(x, [-9.6, -7.4, 7.4, 9.6], [2, 0, 0, 2])); q = Part(); X = np.linspace(-9.6, 9.6, R(13, 7) | 1)
    sheet = lambda f, y, t, m, inn, keel: surf([[(x * f, y + keel * max(0.0, 1 - abs(x) / 2.2), 17 + (lo(x) + (top(x) - lo(x)) * u - 17) * f) for x in X] for u in np.linspace(0, 1, R(9, 4))], m, t, inn, mid=(0, -60, 17), walls='tbs')
    q.add(sheet(1.0, 1.0, 2.4, s, d, 0.5), sheet(0.80, 1.75, 0.6, on(s.mix(s2, 0.55), 0.3), s2, 0.9))
    q.add(*[box((x, 2.3, z), (4.4, 0.75, 1.3), s2, 0.3) for x in (-4.6, 4.6) for z in (7.4, 26.4)], box((0, -2.0, 17), (6.6, 0.6, 1.4), d, 0.2), box((0, -2.0, 25), (6.6, 0.6, 1.4), d, 0.2)); q.add(turned([(1.6, 5.0, s2), (2.6, 4.6), (3.0, 3.4, s), (4.8, 2.6), (6.0, 1.0), (6.2, 0.05)], 16).turn('z', pi / 2).move(0, 0, 17.0))
    if fine(): q.add(*[stud((x, 3.0, z), (0, 1, 0), 0.75, s, 0.6) for x in (-7.4, -2.0, 2.0, 7.4) for z in (7.4, 26.4)])
    q.warp(bow)
    r = tube([(x, 0.3, z) for x, z in np.vstack([smooth_path([(*o[i], 0), (*o[(i + 1) % 9], 0)], R(4, 2) + 1)[:-1, :2] for i in range(9)])], 1.0, dim(), 6, closed=True, up=(0, 1, 0)).warp(bow)
    c = Part().add(face([(x * 1.0, z + 17) for x, z in kite(6.6, 10.0)], 3.4, 0.9, g, 0.25), face([(x, z + 17) for x, z in kite(5.2, 8.4)], 3.8, 0.9, Mat(0.14, 0.27, 0.55, 0.5)), face([(x, z + 18) for x, z in crossed(3.4, 5.6, 0.95)], 4.3, 0.9, g)).move(0, 1.2, 0)
    c.add(*[claw([(s_ * 5.0, 2.0, 30.0), (s_ * 8.6, 2.2, 34.0), (s_ * 9.6, 1.4, 39.0)], 1.4, g, n=7, steps=6) for s_ in (-1, 1)], claw([(0, 1.6, 32), (0, 1.8, 37), (0, 1.2, 42)], 1.8, g, n=7, steps=6))
    w = Part()  # what splits it as it wears
    for i, pts in enumerate(([(-1.6, 29), (0.4, 24), (-2.2, 20), (1.0, 14), (-0.6, 8), (1.8, 3)], [(0.4, 24), (4.0, 21), (6.4, 22)], [(1.0, 14), (4.6, 11), (7.6, 12)], [(-2.2, 20), (-5.4, 17), (-8, 18)], [(-0.6, 8), (-4.4, 6), (-6.4, 2.6)])[:5 if fine() else 2]): w.add(tube([(x, 0, z) for x, z in smooth_path([(a, b, 0) for a, b in pts], len(pts))[:, :2]], np.interp(np.linspace(0, 1, len(pts)), [0, 0.3, 1], [0.35, 0.75, 0.12]), dim(bias=2.4), 4, up=(0, 1, 0)))
    w.move(0, 2.1, 0).warp(bow)
    t = up(turned([(0, 0.05, d), (8, 1.9), (9, 2.6, s2), (30, 3.4), (31, 4.6, g), (33, 4.8), (34, 3.6)], 10)); t.add(ball((0, 0, 37.0), 4.2, lit(0.62, 0.84, 1.0), 12, 8), *[claw([(3.2 * math.cos(a), 3.2 * math.sin(a), 33), (4.8 * math.cos(a), 4.8 * math.sin(a), 37), (2.6 * math.cos(a), 2.6 * math.sin(a), 41.4)], 0.9, g, n=6, steps=5) for a in ang(4)])
    return dict(plate=q, rim=r, crest=c, wear=w, stake=t)


def rampart():
    """A length of the Fortress's rampart, 40 wide across x, 30 tall, its face to y."""
    s = Mat(0.95, 0.93, 0.88, 0.8); d = Mat(0.55, 0.52, 0.46, 0.7); q = Part()
    for x in (-13, 0, 13): q.add(box((x, 0, 14), (6.2, 2.4, 13.6), s if x else s.mix(d, 0.18), 0.7), box((x, 2.4, 14), (4.2, 0.5, 9.4), on(s.mix(d, 0.35), 0.2), 0.3))
    q.add(box((0, 1.6, 3.4), (19.6, 2.4, 2.0), d, 0.5), box((0, 1.6, 23.8), (19.6, 2.4, 1.7), d, 0.5)); q.add(*[box((x, 0, 28.6), (3.4, 2.2, 3.2), s, 0.6) for x in (-14, 0, 14)])
    if fine(): q.add(*[stud((x, 4.0, z), (0, 1, 0), 0.9, s, 0.5) for x in (-16.4, -6.6, 6.6, 16.4) for z in (3.4, 23.8)])
    q.add(turned([(2.4, 4.6, d), (3.4, 4.4), (4.4, 3.0, s), (5.6, 1.6), (6.0, 0.05)], 14).turn('z', pi / 2).move(0, 0, 13.6))
    return dict(plate=q, rim=Part().add(*[box((x, 0, 32.2), (3.6, 2.4, 0.55), dim()) for x in (-14, 0, 14)], box((0, 4.1, 23.8), (19.6, 0.3, 0.45), dim(bias=0.8)), box((0, 4.1, 3.4), (19.6, 0.3, 0.45), dim(bias=0.8))))


def glass():
    """One of its seven panes, 32 wide across x, 62 tall, a lancet window; the game colours the glass. A gilt post for each end."""
    lead = Mat(0.13, 0.11, 0.10, 0.6); gold = OLDGOLD; k = R(7, 4); a = np.linspace(0, 1, k); g0 = 1.0
    arch = lambda w, foot, spring, top: [(-w, foot), (w, foot)] + [(w * math.cos(v * pi / 2) ** 0.9 if v < 1 else 0, spring + (top - spring) * math.sin(v * pi / 2) ** 1.15) for v in a] + [(-w * math.cos(v * pi / 2) ** 0.9, spring + (top - spring) * math.sin(v * pi / 2) ** 1.15) for v in a[::-1][1:]]
    face = lambda o, y, t, m, bev=0.0: plate([(-x, z) for x, z in o][::-1], t, m, bev).turn('z', pi / 2).move(0, y, 0)
    pane = Mat(1, 1, 1, 1.0, alpha=0.62, ink=False); pale = Mat(1, 1, 1, 1.0, alpha=0.80, ink=False); q = Part(); lines = []
    # quarries: the lancet cut by its leads into diamonds, each its own strength of the colour
    W_, H = 14.2, 57.0; o = arch(W_, 4.0, 34, H); inside = lambda x, z: abs(x) <= W_ * (1 if z < 34 else max(0.0, math.cos(math.asin(min(1.0, ((z - 34) / (H - 34)) ** (1 / 1.15)))) ** 0.9)) + 0.01
    dx, dz = 7.1, 8.4
    for i in range(-2, 3):
        for j in range(0, 9):
            c = np.array([i * dx, 4.0 + j * dz * 0.5 * 2 if i % 2 == 0 else 4.0 + (j + 0.5) * dz]); d = [(0, -dz / 2), (dx, 0), (0, dz / 2), (-dx, 0)]
            p = clip([tuple(c + np.array(v)) for v in d], o)
            if len(p) >= 3:
                r = rnd(i * 3 + 7, j); m = pane.mix(W0, 0.0, alpha=0.52 + 0.30 * r) if rnd(i, j + 4) > 0.22 else pale; q.add(face(_wind_(p), 0.6, 1.2, m.mix(K0, 0.18 * rnd(j, i + 9))))
    fr = tube([(x, 0, z) for x, z in arch(15.0, 3.2, 34, 59.0)], 1.35, lead, 6, closed=True, up=(0, 1, 0)); fr.add(box((0, 0, 1.6), (15.9, 2.6, 1.7), gold, 0.4), box((0, 0, 33.8), (14.4, 0.95, 0.75), lead))
    for s in (-1, 1):  # the leads between the quarries
        for c in range(-2, 9):
            p = [(-W_ * 1.0, 4.0 + c * dz + s * -W_ / dx * dz / 2), (W_ * 1.0, 4.0 + c * dz + s * W_ / dx * dz / 2)]; pts = [np.array(p[0]) + (np.array(p[1]) - np.array(p[0])) * v for v in np.linspace(0, 1, 41)]; pts = [v for v in pts if inside(*v) and v[1] >= 4.0]
            if len(pts) > 2: fr.add(tube([(pts[0][0], 0, pts[0][1]), (pts[-1][0], 0, pts[-1][1])], 0.5, lead, 4, up=(0, 1, 0)))
    for s in (-1, 1): fr.add(face(_wind_([(s * 15.9, 34), (s * 15.9, 58.2), (s * 3.0, 58.6), *[(s * abs(x), z) for x, z in arch(15.4, 3.2, 34, 59.6)[2:2 + k]][::-1][1:-1]]), 1.0, 2.0, gold.mix(lead, 0.25)))
    fr.add(box((0, 0, 60.2), (16.0, 2.0, 1.3), gold, 0.4), up(lathe([(61.2, 1.8), (62.2, 2.4), (64.0, 1.6), (66.6, 0.05)], gold, 10)), *[box((s * 15.7, 0, 31), (0.9, 1.5, 30), gold, 0.3) for s in (-1, 1)])
    gm = Part().add(*[Part().add(turned([(0, 5.2, gold), (0.7, 5.0), (0.9, 4.2)], 18), turned([(0.6, 4.2, lit(1, 1, 1)), (1.2, 3.2), (1.6, 0.05)], 14), *[claw([(0.4, 4.6 * math.cos(b), 4.6 * math.sin(b)), (0.6, 7.4 * math.cos(b), 7.4 * math.sin(b)), (0.4, 9.6 * math.cos(b), 9.6 * math.sin(b))], 0.8, gold, n=5, steps=4) for b in ang(8)]).turn('z', s * pi / 2).move(0, s * 0.7, 33.8) for s in (-1, 1)])
    cr = [Part(), Part()]
    for j, sets in enumerate(([[(-9, 5), (-5, 14), (-8, 24), (-1, 33), (3, 44), (1, 55)], [(-8, 24), (-13, 30)], [(3, 44), (9, 47)]], [[(12, 6), (6, 15), (9, 24), (2, 30), (-6, 40), (-9, 47)], [(6, 15), (0, 11)], [(-6, 40), (-1, 49)]])):
        for p in sets: cr[j].add(tube([(x, 0, z) for x, z in p], np.interp(np.linspace(0, 1, len(p)), [0, 0.4, 1], [0.3, 0.55, 0.12]), lit(1, 1, 1, bias=1.6), 4, up=(0, 1, 0)))
    ps = post([(0, 4.6, gold), (2.4, 4.6), (3.2, 3.2), (5, 2.6), (20, 2.4), (20.6, 3.2), (22.4, 3.2), (23, 2.4), (58, 2.2), (58.6, 3.4), (61, 3.6), (62, 2.2), (63.4, 3.6), (66.4, 4.8), (69.6, 3.8), (71.4, 1.6), (74.5, 0.05)], 16)
    return dict(pane=q, lead=fr, gem=gm, crack=cr[0], crackB=cr[1], post=ps)


def clip(p, o):
    """A convex polygon cut to the inside of another."""
    o = _wind_(list(o))
    for i in range(len(o)):
        a, b = np.array(o[i], float), np.array(o[(i + 1) % len(o)], float); d = b - a
        if np.hypot(*d) < 1e-6: continue
        f = lambda q: d[0] * (q[1] - a[1]) - d[1] * (q[0] - a[0]); out = []
        for j in range(len(p)):
            u, v = np.array(p[j], float), np.array(p[(j + 1) % len(p)], float); fu, fv = f(u), f(v)
            if fu >= 0: out.append(tuple(u))
            if (fu >= 0) != (fv >= 0): out.append(tuple(u + (v - u) * fu / (fu - fv)))
        p = out
        if len(p) < 3: return []
    r = [p[0]]
    for q in p[1:]:
        if np.hypot(q[0] - r[-1][0], q[1] - r[-1][1]) > 0.05: r.append(q)
    return r


# --- Cavalry Call's lancer ------------------------------------------------------------------------------------------------

def lancer():
    import hero_knight as HK
    coat = look('CavHorse', 0.16); shade = look('CavHorseShade', 0.12); ivory = look('CavIvory', 0.08); cape_ = look('CavCape', 0.10); capedk = cape_.mix(K0, 0.38); steel = look('CavSteel', 1.0); plate_ = look('CavArmour', 0.9); gold = OLDGOLD; wood = look('CavShaft', 0.2); dark = Mat(0.10, 0.08, 0.08, 0.6); leather = Mat(0.30, 0.17, 0.10, 0.3)
    def groups():
        b = Trunk([(24, 0, 29.4), (20, 0, 29.6), (12, 0, 29.2), (2, 0, 28.0), (-8, 0, 28.0), (-18, 0, 30.0), (-25, 0, 29.6), (-29, 0, 28.4)], (2.0, 7.2, 9.0, 9.2, 9.2, 9.6, 7.0, 1.6), (3.0, 9.0, 11.2, 10.6, 10.2, 11.0, 8.4, 2.2)); body = b.body(b.coat(coat, shade, None, (-0.9, 0.0)), 24, 18)
        # the caparison: a cloth over its rump and one over its chest, down past its belly in folds, a gold hem, gold sunbursts on its flanks
        cap = Part(); top = 1.05
        for u0, u1, foot, badge in ((0.58, 0.965, 10.5, 0.80), (0.035, 0.33, 11.5, 0.17)):
            cols = R(15, 7); rows = R(5, 3); rows2 = R(6, 3)
            for s in (-1, 1):
                g = []
                for i in range(rows): a = 0.10 + (tau / 4 - 0.10) * i / (rows - 1); g.append([b.at(u, s * a, top + 0.10 * math.sin(9 * j))[0] for j, u in enumerate(np.linspace(u0, u1, cols))])
                last = g[-1]; P0 = [np.array(p) for p in last]
                for i in range(1, rows2 + 1): v = i / rows2; g.append([(p[0] * (1 + 0.05 * v) + (0.05 * v * 20 if u0 < 0.2 else -0.05 * v * 8), p[1] + s * (0.7 * v + 1.1 * v * math.sin(j * 1.75 + (0 if s > 0 else 0.8))), p[2] + (foot - 0.8 * math.cos(j * 1.75) - p[2]) * v) for j, p in enumerate(P0)])
                G = np.array(g); w = lambda x, y, z: min(1.0, max(0.0, (27.0 - z) / 16.0)); c0 = cape_.but(); c0.ramp = lambda x, y, z: tuple(np.array(cape_.rgb) * (0.72 + 0.34 * ss(10, 34, z))); q = surf(G, c0, 0.5, capedk, mid=(np.array(G)[:, :, 0].mean(), 0, 28), walls='bs')
                q.add(tube(G[-1] + np.array([0, 0, 0.2]), 0.75, gold, 5), tube(G[-2 if rows2 > 3 else -1] + np.array([0, s * 0.5, 0.6]), 0.34, on(gold, 0.6), 4) if fine() else Part(), tube(G[:, 0 if u0 > 0.3 else -1], 0.6, gold, 5), tube(G[:, -1 if u0 > 0.3 else 0], 0.45, gold, 5))
                j = int(round((badge - u0) / (u1 - u0) * (cols - 1))); p = G[rows - 1][j] * 0.75 + G[rows][j] * 0.25; o = unit([(-0.35 if u0 > 0.3 else 0.35), s, 0.1]); q.add(plate(sun(4.4, 2.4, 9), 0.5, on(gold, 0.9)).aim(p + o * 0.95, o), plate(round_(1.9, 12), 0.7, on(ivory, 1.4)).aim(p + o * 1.25, o)); q.rig(w); cap.add(q)
        # its saddle, high before and behind, over a cloth; the girth, the breast strap
        body.add(surf([[b.at(u, a, 1.0)[0] for u in np.linspace(0.33, 0.60, R(7, 4))] for a in np.linspace(-1.75, 1.75, R(15, 8))], capedk, 0.7, capedk, mid=(0, 0, 28), walls='tbs'))
        body.add(sweep([(9.6, 0, 44.6), (7.6, 0, 41.8), (3.0, 0, 39.9), (-5, 0, 39.8), (-10.4, 0, 42.0), (-13.4, 0, 46.6)], (2.8, 5.6, 6.8, 7.4, 7.6, 4.6), (0.9, 1.4, 1.9, 1.9, 1.5, 0.9), leather, 14, steps=R(12, 6)), tube([(9.9, -2.8, 45.0), (10.4, 0, 46.0), (9.9, 2.8, 45.0)], 0.9, gold, 6), tube(smooth_path([(-12.8, -5.0, 45.6), (-14.0, 0, 47.8), (-12.8, 5.0, 45.6)], 7), 0.9, gold, 6))
        # its neck in lames of steel under the mane; its head behind a chanfron with a gilt horn
        n = Trunk([(14.0, 0, 30.6), (18.6, 0, 35.8), (23.0, 0, 42.0), (26.8, 0, 47.6), (29.0, 0, 50.4)], (6.6, 6.2, 5.2, 4.5, 3.6), (9.4, 8.6, 6.8, 5.4, 4.2)); neck = n.body(n.coat(coat, shade, None), 18, 10)
        for i in range(6 if best() else 3 if fine() else 2):
            k = 6 if best() else 3 if fine() else 2; u = 0.16 + 0.70 * i / k; g = [[n.at(u + d * 0.86 / k, a, 0.55 + 0.35 * e)[0] for a in np.linspace(-1.75, 1.75, R(13, 7))] for d, e in ((0.0, 1.0), (0.5, 0.7), (1.0, 0.0))]; neck.add(surf(g, plate_ if i % 2 else steel, 0.4, dark, mid=tuple(n.mid(u + 0.4 / k)), walls='tb')); neck.add(tube(g[0], 0.32, on(gold, 0.4), 4)) if fine() else None
        m = R(9, 5)
        for i in range(m): u = i / (m - 1); p, d = n.at(0.10 + 0.84 * u, 0.0, 0.6); neck.add(claw([p, p + np.array([-3.4, 0.9 * (-1) ** i, 2.2]), p + np.array([-7.4 + 1.5 * u, 2.2 * (-1) ** i, -0.6 - 1.5 * u])], 2.0, vary(ivory, i, 3, 0.2), n=7, steps=6))
        h = Trunk([(47.4, 0, 40.4), (45.6, 0, 40.6), (41.0, 0, 43.2), (36.0, 0, 46.2), (31.4, 0, 48.6), (27.4, 0, 49.6)], (1.7, 3.0, 2.9, 3.6, 4.3, 2.4), (1.8, 3.2, 3.2, 4.4, 5.2, 3.0)); hc = h.coat(coat, None, None); hc.ramp = lambda x, y, z: tuple(np.array(coat.rgb) + (np.array(shade.rgb) * 0.8 - np.array(coat.rgb)) * ss(42.0, 46.5, x)); head = h.body(hc, 16, 14)
        g = [[h.at(u, a, 0.55)[0] for a in np.linspace(-1.0 + 0.45 * (1 - v), 1.0 - 0.45 * (1 - v), R(9, 5))] for v, u in zip(np.linspace(0, 1, R(8, 5)), np.linspace(0.12, 0.80, R(8, 5)))]; head.add(surf(g, steel, 0.5, dark, mid=(37, 0, 40), walls='tbs')); G = np.array(g); head.add(tube(np.vstack([G[:, 0], G[-1, 1:], G[::-1, -1][1:], G[0, ::-1][1:-1]]), 0.36, gold, 5, closed=True))
        p, d = h.at(0.60, 0.0, 0.9); head.add(lathe([(-0.4, 2.5), (0.5, 2.3), (0.9, 1.7)], on(gold, 0.6), 12).aim(p, d, (1, 0, 0)), horn([p, p + np.array([2.2, 0, 5.2]), p + np.array([5.4, 0, 10.6])], 1.55, gold, CREAM, 8, 7, 3))
        for s in (-1, 1):
            p, d = h.at(0.585, s * 1.12); head.add(ball(p, (1.3, 0.8, 1.15), dark, 10, 7), ball(p + np.array([0.35, s * 0.55, 0.45]), 0.32, lit(1, 1, 1, bias=2), 6, 4)); p2, _ = h.at(0.055, s * 1.1); head.add(ball(p2, (0.9, 0.6, 0.8), dark, 8, 5))
            head.add(ear((28.4, s * 2.6, 53.0), (28.6, s * 4.4, 59.6), 1.7, 0.8, coat, PINK, face=(1, -0.3 * s, 0))); p3, d3 = h.at(0.20, s * 1.62); head.add(hoop(p3, (0, 1, 0), 1.5, 0.42, gold, 12), tube([p3, h.at(0.46, s * 1.75, 0.5)[0], h.at(0.86, s * 1.6, 0.6)[0]], 0.5, on(leather, 0.4), 5), tube([h.at(0.17, a, 0.35)[0] for a in np.linspace(0, s * 2.9, 7)], 0.5, on(leather, 0.5), 5))
            if fine(): head.add(tube(smooth_path([p3, (32, s * 7.0, 39.5), (20, s * 7.6, 41.0), (12.5, s * 2.4, 44.6)], 9), 0.36, leather, 4))
        head.add(*[claw([(28.6, 0.8 * k, 54.0), (31.6, 1.2 * k, 55.6), (35.0 + abs(k), 1.4 * k, 53.0)], 1.0, vary(ivory, k, 5), n=6, steps=5) for k in (-1, 0, 1)])
        # its legs (thigh and cannon), a feathered hoof, shod; a long tail
        fu = limb([(-4.5, -0.5, 2.6, 4.4), (-1.0, 0, 3.0, 4.2), (4.0, 0.2, 2.3, 2.9), (8.6, 0, 1.8, 2.0), (10.5, 0, 2.0, 2.2)], coat, 11, 9); fl = limb([(-1.2, 0.2, 2.0, 2.2), (1.4, 0, 1.7, 1.8), (6.0, 0, 1.35, 1.45), (9.4, 0, 1.7, 1.8), (10.6, 0, 1.7, 1.8)], coat, 10, 8)
        hu = limb([(-5, 0, 3.0, 5.4), (-1.0, -0.4, 3.4, 5.6), (4.5, -0.2, 2.6, 4.0), (9.0, 0, 1.9, 2.4), (11.5, 0, 1.9, 2.2)], coat, 11, 9); hl = limb([(-1.4, 0.4, 1.9, 2.4), (1.8, -0.8, 1.7, 2.0), (6.6, -0.9, 1.35, 1.5), (10.2, -0.2, 1.7, 1.8), (11.8, 0, 1.7, 1.8)], coat, 10, 8)
        hoof = skin([oval(0.9, 0, 0.0, 3.2, 2.7, sides(12)), oval(0.8, 0, 0.7, 3.1, 2.6, sides(12)), oval(0.3, 0, 3.2, 2.2, 2.0, sides(12))], Mat(0.20, 0.16, 0.13, 0.5)); hoof.m[:sides(12)] = [IRON] * sides(12); hoof.add(*[claw([(1.4 * math.cos(a), 1.4 * math.sin(a), 4.6), (2.9 * math.cos(a), 2.7 * math.sin(a), 3.2), (3.3 * math.cos(a) - 0.4, 3.0 * math.sin(a), 0.7)], 1.0, vary(ivory, a, 4, 0.25), n=5, steps=5) for a in ang(R(9, 5))])
        t = Trunk([(0, 0, 0), (5, 0, 0), (13, 0, 0), (22, 0, 0), (30, 0, 0)], (1.5, 2.8, 3.6, 2.8, 0.4), (1.5, 2.8, 3.6, 2.8, 0.4)); tail = t.body(ivory, 11, 9); tail.add(t.fur((0.14, 0.32, 0.50, 0.68, 0.84), 7.5, ivory, 9, 5, 0.4, 0.24)) if fine() else None
        # the knight, the Knight's own plate, up in the saddle; the reins hand forward, the lance arm down over the lance
        r = Part(); lift = 23.6; back = -2.4; q0, T = HK.body(); g1, c1 = HK.gear(1, T.part); hm, hc1 = HK.helm(1); pd, pc = HK.pad(1); L = HK.limbs(); tr = lambda p: p.paint(lambda c, m: gold.but(bias=m.bias, ink=m.ink) if max(m.rgb) - min(m.rgb) < 0.02 and m.rgb[0] in (0.96, 0.62) else m)
        for p in (q0, g1, tr(c1), hm, tr(hc1), HK.plume(1).paint(lambda c, m: vary(ivory if m.rgb[0] > 0.9 else gold, c[1], 4, 0.15).but(bias=m.bias)), pd, tr(pc), pd.copy().mirror(), pc.copy().mirror()): r.add(p.move(back, 0, lift).drop(lambda c: c[2] < 36.0))
        for s in (-1, 1):
            hip = np.array([back + 0.5, s * 5.0, 41.2]); knee = np.array([9.0, s * 11.6, 38.6]); an = np.array([5.6, s * 12.6, 27.2]); th = L['thigh'].copy(); sh = L['shin'].copy(); ft = L['foot'].copy()
            th.scale(np.linalg.norm(knee - hip) / 8.0, 1.05, 1.05).aim(hip, knee - hip, (0.2, s * 0.6, 1)); sh.scale(np.linalg.norm(an - knee) / 8.4, 1.05, 1.05).aim(knee, an - knee, (1, s * 0.3, 0.2)); r.add(th, sh, ft.scale(0.95).turn('y', 0.10).turn('z', s * 0.12).move(an[0] + 0.6, an[1], an[2] - 3.4)); r.add(hoop((an[0] + 2.6, an[1], an[2] - 2.6), (1, 0, 0.1), 3.4, 0.5, gold, 14), box((an[0] + 2.6, an[1], an[2] - 5.6), (1.6, 3.0, 0.5), steel, 0.2), tube([(an[0] + 2.4, an[1], an[2] + 0.8), (an[0] - 0.5, s * 11.6, an[2] + 9.6)], 0.5, leather, 5))
        A = L['arm'][0]; F = L['fist']
        def arm_(sh, el, ha, z, fistz):
            sh, el, ha = np.array(sh), np.array(el), np.array(ha); up1 = A.copy().drop(lambda c: c[0] > 13.6); lo = A.copy().drop(lambda c: c[0] < 10.4).move(-12); r.add(up1.scale(np.linalg.norm(el - sh) / 12, 0.94, 0.94).aim(sh, el - sh, z), lo.scale(np.linalg.norm(ha - el) / 11, 0.94, 0.94).aim(el, ha - el, z), F.copy().aim(ha + unit(ha - el) * 0.8, ha - el, fistz))
        arm_((back, 9.0, 55.6), (-7.2, 15.0, 49.0), (3.0, 11.6, 46.6), (-0.5, 0.8, 0.5), (0, 1, 0.2)); arm_((back, -9.0, 55.6), (1.6, -14.2, 49.2), (10.4, -9.4, 47.2), (-0.4, -0.9, 0.3), (0, -0.4, 1))
        # its shield on that arm, its face out
        f = lambda v: 7.6 * (1.0 if v < 0.36 else max(0, math.cos((v - 0.36) / 0.64 * pi / 2)) ** 0.75 + 0.012); rows, cols = R(9, 6), R(9, 5); z0, z1 = 9.0, -12.5; sg = np.array([[(12 * (math.cos(v * f(u) / 12) - 1) + 1.2, 12 * math.sin(v * f(u) / 12), z0 + (z1 - z0) * u) for v in np.linspace(-1, 1, cols)] for u in np.linspace(0, 1, rows + 1)])
        s = surf(sg, cape_, 0.9, leather, mid=(-40, 0, 0), walls='tbs'); s.add(tube(np.vstack([sg[0], sg[1:, -1], sg[::-1][1:, 0]]), 0.72, gold, 6, closed=True), lay(sun(5.4, 3.0, 9), gold, 0.7, (1.0, 0, 1.0)), lay(round_(2.6), ivory, 1.0, (1.0, 0, 1.0), 1, 1.4)); r.add(s.aim((4.8, -17.0, 48.6), (0.18, -1, 0.10)))
        # the lance, couched: a striped shaft, the vamplate before the hand, a leaf of a head at 108
        q = turned([(0, 1.2, gold), (0.6, 2.7), (3, 2.7), (3.6, 2.1, wood), (14, 2.0), (28, 2.0), (96, 1.55), (100, 1.5)], 11); k = R(9, 3)
        if fine():
            for i in range(k): x = 34 + 60 * i / k; q.add(tube([(x + 6.4 * v, (1.98 - 0.0062 * (x - 34) + 0.12) * math.cos(tau * v), (1.98 - 0.0062 * (x - 34) + 0.12) * math.sin(tau * v)) for v in np.linspace(0, 1, R(9, 5))], 0.62, on(ivory, 0.3), 4, up=(1, 0, 0), flat=0.4))
        q.add(turned([(25.0, 2.2, gold), (25.6, 8.0), (26.4, 8.2, steel), (28.4, 6.6), (32.6, 3.6), (35.6, 2.4, gold), (36.6, 2.2)], 20), turned([(98, 1.7, gold), (99, 2.6), (101.4, 2.6), (102.4, 1.9, steel), (106, 1.9)], 12)); q.add(blade([(104, -1.7, 1.7, 1.5), (108, -4.0, 4.0, 1.3), (113, -3.6, 3.6, 1.15), (122, -1.4, 1.4, 0.6), (126.4, -0.05, 0.05, 0.05)], steel, W0.but(gloss=1.0), 0.34), blade([(104, -1.5, 1.5, 1.3), (109, -2.8, 2.8, 1.0), (120, -1.0, 1.0, 0.6), (125, -0.05, 0.05, 0.05)], steel, W0, 0.34).turn('x', pi / 2))
        q.aim((-16, 12.6, 48.6), (124, -8.0, -5.0))
        # its pennant from the pole along x, 30 long, two tails
        cols = R(9, 5); g = np.array([[(30 * u - (6.5 * (1 - abs(v)) * ss(0.75, 1, u)), 0.0, v * (6.2 - 2.6 * u)) for u in np.linspace(0, 1, cols)] for v in np.linspace(-1, 1, 7)]); pn = surf(g, gold.mix(ivory, 0.1, gloss=0.2), 0.35, gold.mix(K0, 0.12, gloss=0.2), mid=(15, -9, 0), walls='tbs'); pn.add(*[tube(e, 0.4, cape_, 4) for e in (g[0], g[-1], g[:, -1])], *[lay(sun(2.8, 1.6, 8), cape_, 0.3, (0, 0, 0)).turn('z', sd * pi / 2).move(9.5, sd * 0.25, 0) for sd in (-1, 1)])
        # the cape from its shoulders: hung as it would at rest; the ride throws it back
        kc = HK.cape(cape_, gold, w0=8.2, w1=13.0, foot=8.0, inner=capedk, tear=0.0); kc.move(back, 0, lift); kc.rig(lambda x, y, z: min(1.0, max(0.0, (34.6 + lift - z) / 26.6)))
        return dict(body=body, cap=cap, neckF=neck, head=head, foreU=fu, foreL=fl, hindU=hu, hindL=hl, paw=hoof, tail=tail, rider=r, lance=q, pennant=pn, cape=kc)
    return groups


# --- Small things ---------------------------------------------------------------------------------------------------------

def cannonball():
    """An iron ball 11 across its half, its middle at 0; a band, a seam of rivets, a fuse in a collar on top."""
    iron = look('CcIron', 0.85); li = look('CcIronLit', 0.9); bandm = look('CcBand', 0.8); q = ball((0, 0, 0), 11.0, iron, 26, 16); q.tone(lambda x, y, z: 1.0 + 0.14 * math.sin(1.1 * x + 2.0) * math.sin(1.3 * y) * math.sin(0.9 * z + 1.0))
    r = band(0, 10.9, 1.9, bandm, 30, 0.75, 12, li); q.add(r.turn('y', pi / 2)); q.add(band(0, 10.95, 1.1, bandm.mix(iron, 0.4), 30, 0.55, 0).turn('z', pi / 2))
    f = Part().add(post([(9.6, 3.6, bandm), (11.0, 3.4), (12.6, 2.6), (12.8, 1.6, look('CcBand', 0.3).mix(K0, 0.5))], 12), rope([(0, 0, 11.6), (0.4, 0, 14.4), (2.6, 0, 17.0), (6.2, 0, 18.0)], 0.95, Mat(0.55, 0.43, 0.27, 0.1), n=R(8, 4)))
    f.add(ball((6.6, 0, 18.1), 1.5, lit(1, 0.62, 0.25), 8, 6), ball((6.6, 0, 18.1), 3.0, lit(1, 0.55, 0.2, 0.30), 10, 6)); return dict(body=q, fuse=f)


def caltrop():
    """Four spikes forged from one bar, one always up (or bent over, and bloodied)."""
    iron = look('CaltropIron', 0.9); rim = look('CaltropRim', 1.0); blood = look('CaltropBlood', 0.9); c = np.array([0, 0, 3.6]); q = ball(c, (2.3, 2.3, 2.0), iron, 10, 7)
    def spike(a, b, m, r=1.35):
        a, b = np.asarray(a, float), np.asarray(b, float); L = np.linalg.norm(b - a); s = lathe([(0, r), (L * 0.30, r * 0.98), (L * 0.66, r * 0.62), (L * 0.70, r * 0.92), (L, 0.03)], m, 4 / Q.k, True, True, 4); s.m = [m if i % 4 in (0, 1) else m.mix(K0, 0.22) for i in range(len(s.m))]
        if fine(): s.add(claw([(L * 0.78, 0.5, 0), (L * 0.62, 1.5, 0), (L * 0.52, 2.3, 0)], 0.6, m, n=5, steps=4), claw([(L * 0.78, -0.5, 0), (L * 0.62, -1.5, 0), (L * 0.52, -2.3, 0)], 0.6, m, n=5, steps=4))
        u = unit(b - a); return s.aim(a, u, (0, 0, 1) if abs(u[2]) < 0.9 else (1, 0, 0))
    for a in ang(3): q.add(spike(c, (9.4 * math.cos(a), 9.4 * math.sin(a), 0.3), iron.mix(rim, 0.35)))
    b = Part(); P = smooth_path([(0, 0, 4), (0.2, 0, 7.4), (1.8, 0, 9.6), (4.6, 0, 10.0)], R(7, 4)); b.add(tube(P, np.interp(np.linspace(0, 1, len(P)), [0, 0.7, 1], [1.7, 1.1, 0.1]), rim, 5, up=(0, 1, 0))); b.add(ball((3.4, 0, 9.4), (1.7, 1.25, 1.0), on(blood, 0.8), 9, 6), claw([(3.4, 0.3, 9.2), (3.5, 0.5, 7.6), (3.5, 0.5, 6.2)], 0.55, on(blood, 0.8), n=5, steps=4), ball((0.2, 0, 5.6), (1.95, 1.95, 0.8), on(blood, 0.8), 8, 5))
    return dict(legs=q, spike=spike(c, (0, 0, 13.4), rim, 1.45), bent=b)


def warhorn():
    """Straight along x, 60 long, from its mouthpiece to its bell (the pose bends it); a gauntlet round the mouthpiece."""
    dk = look('VolHornDark', 0.6); lt = look('VolHornLight', 0.5); bandm = look('VolHornBand', 0.9).mix(OLDGOLD, 0.6); L = 60.0; r = lambda u: 1.5 * (1.6 + 5.2 * u ** 1.7) * 0.94; k = R(26, 9); U = np.linspace(0, 1, k); n = 18; q = lathe([(L * u, r(u) * (1 + 0.05 * math.sin(40 * u) * (u < 0.62))) for u in U], dk, n, True, False)
    c = dk.but(); c.ramp = lambda x, y, z: tuple(np.array(dk.rgb) * 1.3 + (np.array(lt.rgb) * 1.35 - np.array(dk.rgb) * 1.3) * ss(0.1, 0.95, x / L + 0.06 * math.sin(3 * math.atan2(z, y) + x * 0.2))); q.m = [c] * len(q.m)
    q.add(lathe([(L, r(1)), (L + 1.4, r(1) * 1.08), (L + 1.6, r(1) * 0.98), (L - 1, r(1) * 0.80), (L - 9, r(0.82) * 0.55), (L - 13, 0.05)], bandm, n, False, True)); m = sides(n, 6); q.m[-m - 1:] = [VOID.but(ink=False)] * (m + 1); q.m[-2 * m - 1:-m - 1] = [Mat(0.16, 0.09, 0.05, 0.3)] * m
    for u, w in ((0.10, 0.9), (0.35, 1.5), (0.68, 1.8), (0.95, 1.6)):
        x = L * u; a, b = r(max(0, u - w / L)), r(min(1, u + w / L)); q.add(lathe([(x - w, a * 0.98), (x - w, a + 0.7), (x - w * 0.6, a + 1.05), (x + w * 0.6, b + 1.05), (x + w, b + 0.7), (x + w, b * 0.98)], bandm, n, False, False))
        if fine() and u > 0.3: q.add(*[stud((x, (r(u) + 1.0) * math.cos(t), (r(u) + 1.0) * math.sin(t)), (0, math.cos(t), math.sin(t)), 0.62, lighter(bandm, 0.35), 0.5) for t in ang(8 if u < 0.5 else 12)])
    if fine():  # runes cut between the bands
        for i, u in enumerate((0.44, 0.52, 0.60, 0.76, 0.82, 0.88)):
            for t in (0.4, 2.5, 4.6): d = np.array([0, math.cos(t), math.sin(t)]); s_ = np.array([0, -math.sin(t), math.cos(t)]); q.add(tube([(L * u + a, 0, 0) + d * (r(u + a / L) + 0.08) + s_ * b for a, b in ([(-1.2, -1.0), (0, 1.0), (1.2, -1.0)], [(-1.4, 0), (1.4, 0)], [(-1.2, 1.0), (1.2, -1.0)])[(i + int(t)) % 3]], 0.28, on(shine(bandm).mix(Mat(1, 0.75, 0.4), 0.5), 0.5), 4, up=(1, 0, 0)))
    q.add(lathe([(-3.0, 2.2), (-3.4, 3.0), (-2.4, 3.2), (-1.4, 2.0), (0.4, 1.7)], bandm, 12)); q.add(*[hoop((L * u, 0, -r(u) - 1.8), (0, 1, 0), 1.3, 0.4, bandm, 10) for u in (0.35, 0.68)])
    import hero_knight as HK
    return dict(horn=q, glove=HK.limbs()['fist'].scale(1.25))


def breachhammer():
    """A sledge drawn in light: its haft from 0 to 118 along x, its head to 150, 40 to each side."""
    m = lit(0.98, 0.72, 0.24, 0.5); e = lit(1.0, 0.86, 0.50); c = lit(1.0, 0.94, 0.76); q = Part()
    core = box((134, 0, 0), (15.0, 22, 13.0), m.but(ink=False), 2.0); core.add(turned([(-14, 5.0, m.but(ink=False)), (-13, 6.2), (20, 5.0), (24, 4.0), (117, 4.0)], 10), *[turned([(20, 14.6, m.but(ink=False)), (22, 16.6), (37, 16.6), (40, 14.0), (40, 0.05)], 8, cap0=False).turn('x', pi / 8).turn('z', s * pi / 2).move(134, 0, 0) for s in (-1, 1)])
    def loop(pts, r=0.85, mm=e): return tube(pts, r, mm, 5, closed=True, up=(0.3, 0.5, 0.8))
    for s in (-1, 1):
        for y, r in ((40, 14.4), (22, 17.0), (36.5, 17.0)): q.add(loop([(134 + r * math.cos(a), s * y, r * math.sin(a)) for a in ang(8) + pi / 8], 1.0 if y == 40 else 0.75))
        q.add(*[tube([(134 + 17 * math.cos(a), s * 22, 17 * math.sin(a)), (134 + 17 * math.cos(a), s * 36.5, 17 * math.sin(a)), (134 + 14.4 * math.cos(a), s * 40, 14.4 * math.sin(a))], 0.7, e, 5, up=(1, 0, 0)) for a in ang(8) + pi / 8])
        q.add(loop([(119, -22, s * 13), (149, -22, s * 13), (149, 22, s * 13), (119, 22, s * 13)], 0.9)); q.add(tube([(134 - 8, 0, s * 13.6), (134, 8, s * 13.6), (134 + 8, 0, s * 13.6), (134, -8, s * 13.6)], 0.9, c, 5, closed=True, up=(0, 0, 1)), ball((134, 0, s * 13.4), (3.4, 3.4, 1.0), c, 10, 6))
        q.add(*[tube([(x, y, -13), (x, y, 13)], 0.9, e, 5, up=(1, 0, 0)) for x in (119, 149) for y in (s * 22,)])
    for x in (-13, 20, 44, 68, 92, 116): q.add(hoop((x, 0, 0), (1, 0, 0), 5.2 if x < 30 else 4.6, 0.7, e, 12, 5))
    q.add(*[tube([(-13, 5.0 * math.cos(a), 5.0 * math.sin(a)), (20, 5.0 * math.cos(a), 5.0 * math.sin(a)), (117, 4.2 * math.cos(a), 4.2 * math.sin(a))], 0.5, e, 4, up=(0, 0.3, 1)) for a in ang(4) + pi / 4]); q.add(*[hoop((x, 0, 0), (1, 0, 0), 5.8, 0.55, c, 12, 4) for x in (-6, 0, 6, 12)] if fine() else [])
    return dict(core=core, lines=q)


def decoy():
    """A blow-up soldier looking up at whoever shoots it, grinning: a weighted round foot, a body welded in rolls, stubby arms, a tin hat with a cross."""
    v = look('DecoyVinyl', 1.0); d = look('DecoyVinylDark', 0.9); hat = look('DecoyHelmet', 0.8); red = look('DecoyCross', 0.8); face = look('DecoyFace', 0.8); seam = d.mix(K0, 0.18)
    b = post([(0.2, 0.05, d), (0.2, 11.4), (1.6, 13.6), (3.6, 14.2), (5.6, 13.4), (6.6, 12.0, seam), (7.0, 12.0), (8.0, 13.2, v), (11.0, 14.2), (14.6, 14.4), (18.4, 13.6), (21.2, 11.9), (21.9, 11.2, seam), (22.3, 11.2), (23.2, 11.8, v), (25.0, 11.2), (27.2, 9.0), (28.6, 6.6), (29.4, 6.2, seam), (30.4, 0.05)], 30); b.v[:, 0] *= 0.92
    c = lambda x, y, z: x; T = b.tree(); f = lambda y, z: touch(T, (60, y * 1.0, z), (0, y * 0.6, z))[0]
    b.add(plate(crossed(5.4, 5.4, 1.9), 0.6, on(red, 0.8), 0.2).warp(lambda x, y, z: (f(y, z + 15)[0] + x + 0.55, y, z + 15)))
    for s in (-1, 1):  # arms out from the shoulders in one roll each, mitten hands; feet
        a = lathe([(-2.0, 0.05), (-1.6, 3.4), (1.0, 4.7), (4.6, 4.6), (6.0, 3.7), (6.4, 3.7), (7.6, 4.4), (10.0, 4.5), (12.2, 3.2), (13.0, 0.05)], v, 14); k = sides(14); a.m = [seam if 4 * k <= i < 5 * k else (d if i >= 5 * k else v) for i in range(len(a.f))]; b.add(a.aim((0.6, s * 10.8, 20.8), (0.22, s, 0.50), (1, 0, 0))); b.add(ball((9.0, s * 6.4, 3.6), (6.4, 5.2, 3.7), d, 14, 9), tube([(14.6, s * 6.4 - 3.0, 3.0), (15.3, s * 6.4, 2.8), (14.6, s * 6.4 + 3.0, 3.0)], 0.35, seam, 4))
        if fine(): b.add(ball((-2, s * 14.0, 16), (1.0, 0.45, 3.4), on(lit(1, 0.99, 0.95, 0.55), 0.5), 8, 6))
    b.add(tube([(-11.4, 5.0, 12.4), (-14.2, 6.0, 12.6)], [1.6, 1.5], d, 9), hoop((-14.0, 5.9, 12.6), (-1, 0.36, 0.1), 1.7, 0.5, seam, 12), ball((-14.6, 6.2, 12.6), (0.9, 1.4, 1.4), red, 9, 6))
    if fine(): b.add(tube([(12.4 * math.cos(a) * 0.93, 12.5 * math.sin(a), 6.8 + 0.0 * a) for a in ang(sides(30, 12))], 0.32, seam, 4, closed=True))
    h = Part(); sk = ball((0, 0, 35.0), (9.0, 9.4, 9.0), v, 24, 15); h.add(sk); T2 = sk.tree(); g = lambda y, z: touch(T2, (40, y, z), (0, y * 0.8, z))
    for s in (-1, 1):
        p, o = g(s * 3.4, 35.6); h.add(ball(p, (0.55, 1.5, 2.2), on(face, 0.8), 11, 7), ball(p + np.array([0.6, 0.45, 0.8]), (0.25, 0.42, 0.55), lit(1, 1, 1, bias=2.0), 6, 4)); p2, o2 = g(s * 5.6, 31.6); h.add(lathe([(0, 1.5), (0.18, 1.3)], on(Mat(0.93, 0.50, 0.42, 0.6), 0.6), 10, False, True).aim(p2, o2)); h.add(tube([g(s * 2.2, 39.0)[0] + (0.25, 0, 0), g(s * 3.6, 39.6)[0] + (0.25, 0, 0), g(s * 5.0, 38.8)[0] + (0.25, 0, 0)], [0.3, 0.55, 0.25], on(face, 0.8), 5)); h.add(ball((0, s * 9.4, 34.4), (1.6, 1.0, 2.0), v, 9, 6))
    gr = [g(y, 30.0 + 0.085 * y * y)[0] + np.array([0.2, 0, 0]) for y in np.linspace(-4.6, 4.6, R(11, 6))]; h.add(tube(gr, 0.55, on(face, 0.8), 5)); h.add(ball(g(0, 33.0)[0], (1.2, 1.2, 1.0), v.mix(red, 0.12), 9, 6)); h.add(tube([g(-3.0, 30.4)[0] + (0.1, 0, -0.1), g(0, 29.2)[0] + (0.15, 0, 0), g(3.0, 30.4)[0] + (0.1, 0, -0.1)], [0.2, 0.75, 0.2], on(lit(1, 1, 0.97), 0.7), 5))
    m = Part(); m.add(skin([oval(-1.4, 0, 39.6 + 0.0, 11.0, 12.0, sides(30, 12), 2.1), oval(-1.4, 0, 40.2, 12.2, 13.0, sides(30, 12), 2.1), oval(-1.4, 0, 41.2, 11.2, 11.8, sides(30, 12), 2.1), oval(-1.4, 0, 43.0, 10.0, 10.6, sides(30, 12), 2.1), oval(-1.4, 0, 46.4, 7.8, 8.4, sides(30, 12), 2.1), oval(-1.4, 0, 48.8, 4.4, 4.8, sides(30, 12), 2.0), oval(-1.4, 0, 49.6, 0.6, 0.6, sides(30, 12), 2.0)], hat))
    M = m.tree(); hp, ho = touch(M, (40, 0, 60), (0, 0, 40)); m.add(plate(crossed(2.7, 2.7, 0.95), 0.9, on(red, 0.8)).move(0.55, 0, 0).aim(hp, ho), tube([(-1.4 + 10.6 * math.cos(a), 11.2 * math.sin(a), 41.8) for a in ang(sides(28, 12))], 0.5, hat.mix(K0, 0.25), 5, closed=True))
    for s in (-1, 1): m.add(tube(smooth_path([(1.0, s * 9.9, 40.2), (3.4, s * 8.6, 32.0), (4.0, s * 4.4, 26.8), (4.4, 0, 25.8)], R(8, 5)), 0.5, seam, 5))
    h.add(m); h.turn('y', 0.0)
    can = turned([(-7.0, 2.4, seam), (-6.6, 4.0), (-5.4, 4.3, d), (-1.8, 4.3), (-1.6, 4.6, red), (1.6, 4.6), (1.8, 4.3, d), (5.0, 4.3), (6.0, 3.6, STEEL), (7.2, 2.6), (7.4, 1.4), (8.6, 1.4), (8.8, 0.6)], 16); can.add(tube([(7.8, 0, 0), (8.8, 2.6, 0), (6.0, 5.0, 0), (2.0, 5.2, 0)], 0.5, STEEL, 5), hoop((8.6, -2.6, 0), (0, 0, 1), 1.7, 0.35, STEEL, 12))
    return dict(body=b, head=h, canister=can)


W = lambda g: (lambda out, name: write_model(out, name, g, free=PIECES))
RELICS = dict(TrojanHorse=W(horse), Ballista=W(ballista), BallistaBolt=W(lambda: dict(bolt=bolt_())), SiegeBell=W(siegebell), WarStandard=W(lambda: standard('war')), AegisStandard=W(lambda: standard('aegis')), PilgrimsStandard=W(lambda: standard('pilgrim')),
    HallowedBlade=W(hallowed), Excalibur=W(excalibur), Chalice=W(chalice), HolyLance=W(holylance), Drawbridge=W(drawbridge), ShieldPlate=W(shieldplate), RampartPlate=W(rampart), SanctumGlass=W(glass), Lancer=W(lancer()),
    Cannonball=W(cannonball), Caltrop=W(caltrop), Warhorn=W(warhorn), BreachHammer=W(breachhammer), DecoyDummy=W(decoy))

if __name__ == '__main__': main(RELICS)

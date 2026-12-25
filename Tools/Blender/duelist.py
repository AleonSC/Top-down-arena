"""The Duelist in Blender: a fencing master in a black tailcoat and a crimson cape, a porcelain mask with gold brows, his rapier in his
right hand (-y). `Tools/Blender/build.sh duelist` writes Assets/Resources/Models/Duelist.bytes; Assets/Scripts/Game/Views/Models/
DuelistBlender.cs poses it: its joints and bones' lengths are the ones here. Groups:
  hips, body, padL/R, head, face, maskL/R, crack   where they stand (R his sword's side, -y)
  tails, cape              where they stand; their weight is how far down they hang
  upperL/R, fore, thigh, shin   along x from their joint, z the elbow's outer side or ahead of the knee
  fist, palm, footL/R, rapier   at the grip, the palm's middle, the ankle, the grip"""
from shapes import *
import warden as W

COAT = Mat(0.085, 0.080, 0.125, 0.16); LIT = Mat(0.15, 0.14, 0.21, 0.18); RED = Mat(0.60, 0.055, 0.125, 0.14); REDDK = Mat(0.30, 0.025, 0.07, 0.10); IVORY = Mat(0.72, 0.69, 0.66, 0.16); GLOVE = Mat(0.70, 0.67, 0.66, 0.2)
MASK = Mat(0.80, 0.78, 0.78, 0.55); HAIR = Mat(0.055, 0.045, 0.075, 0.6); BOOT = Mat(0.065, 0.055, 0.075, 0.9); STEEL = Mat(0.62, 0.68, 0.80, 1.0); RUBY = lit(1.0, 0.22, 0.30); EMBER = lit(1.0, 0.42, 0.42); SKIN = Mat(0.17, 0.12, 0.19, 0.3)
UPPER, FORE, THIGH, SHIN = 10.4, 8.5, 9.6, 8.6  # (the bones; the hand's middle is 4.1 past the wrist)


def torso():
    q = loft([(16.5, 0.0, 6.4, 7.6, 2.2), (20.0, 0.0, 5.7, 6.6, 2.2), (23.5, 0.4, 6.2, 7.6, 2.3), (28.0, 0.9, 7.4, 9.8, 2.4), (31.6, 0.6, 7.2, 10.9, 2.5), (34.0, 0.0, 6.0, 9.4, 2.3), (35.8, -0.3, 4.6, 6.0, 2.1), (37.0, -0.3, 3.6, 4.2)], COAT, 34, False, True)
    return q.warp(lambda x, y, z: (x + (0.5 * math.exp(-((z - 29) / 4) ** 2) * math.exp(-((abs(y) - 4.4) / 3) ** 2) if x > 0 else 0), y, z))


def body():
    base = torso(); T = base.tree(); q = Part().add(base)
    # a crimson plastron with gold braid across it and three rows of buttons, a white jabot with a ruby
    rows = R(9, 5); g = [[(w * (0.36 + 0.44 * t ** 1.3), 19.0 + 14.6 * t) for w in (-1, -0.86, -0.4, 0, 0.4, 0.86, 1)] for t in np.linspace(0, 1, rows)]; p = cloth(T, g, 0.5, 0.6, on(RED, 1.0))
    for i in range(rows - 1): p.m[i * 6] = p.m[i * 6 + 5] = on(GOLD, 1.5)
    q.add(p)
    for i in range(5 if fine() else 4):
        t = 0.12 + 0.19 * i; z = 19.0 + 14.6 * t; w = 0.30 + 0.36 * t ** 1.3
        for k in (-0.55, 0.55): q.add(tube([spot(T, b, z + k * (1 - abs(b) / w), 0.75)[0] for b in np.linspace(-w, w, R(9, 5))], 0.30, on(GOLD, 2.0), 5))
        for b in (-w, 0, w): at, out = spot(T, b, z, 0.55); q.add(stud(at, out, 0.72 if b else 0.85, GOLD, 2.6))
    for i in range(3): q.add(ball((7.0 + 0.5 * (i == 1) - 0.4 * i, 0, 34.6 - 1.7 * i), (1.6, 3.0 - 0.7 * i, 1.35), on(IVORY, 2.4 + 0.2 * i), 12, 6).warp(lambda x, y, z: (x + 0.35 * math.sin(y * 3.2), y, z)))
    q.add(lathe([(-0.4, 1.35), (0.5, 1.2)], on(GOLD, 3.2), 8, False, True).aim((8.0, 0, 35.0), (1, 0, 0.4)), ball((8.7, 0, 35.3), (0.7, 0.85, 0.85), on(RUBY, 3.6), 8, 5))
    # a crimson sash knotted at his side, its ends hanging, a gold belt clasp
    q.add(loft([(17.6, 0, 6.2, 7.2, 2.2), (18.0, 0, 6.8, 7.8, 2.2), (19.6, 0, 6.55, 7.45, 2.2), (21.4, 0.1, 6.4, 7.4, 2.2), (21.8, 0.1, 5.8, 6.8, 2.2)], RED.but(bias=1.2), 28, False, False)); q.add(ball((2.0, 7.9, 19.8), (1.9, 1.5, 1.7), RED.but(bias=1.6), 10, 6))
    at, out = spot(q.tree(), 0, 19.7); q.add(plate([(1.9 * math.cos(a), 1.6 * math.sin(a)) for a in np.arange(8) * tau / 8 + 0.39], 0.8, on(GOLD, 2.2), 0.25).aim(at, out), stud(at + out * 0.6, out, 0.8, RUBY, 2.8))
    # the high collar, black without, crimson within, edged in gold and open at the throat
    N = R(24, 12); A = np.linspace(0.50, tau - 0.50, N); G = []
    for u in np.linspace(0, 1, 5): G.append([(-0.6 + (5.2 + 2.4 * u + 0.8 * u * -math.cos(a)) * math.cos(a), (5.4 + 2.4 * u) * math.sin(a), 34.4 + (5.6 + 3.4 * ss(0.3, 1, (1 - math.cos(a)) / 2)) * u - 0.8 * (1 - u) * abs(math.sin(a))) for a in A])
    return q.add(surf(G, COAT.but(bias=0.4), 0.6, RED, False, (0, 0, 38), wall=GOLD, walls='st'), tube(np.array(G[-1]), 0.36, on(GOLD, 1.0), 5))


def tail_at(u, a, slit=9.0):
    """A spot of the coat's skirts, `u` of the way down and `a` round him (from 0.62 at his left, by his back, to tau - 0.62)."""
    b = abs(a - pi); L = 5.0 + 14.0 * ss(2.6, 1.0, b) - slit * math.exp(-(b / 0.12) ** 2); f = 1 + 0.05 * math.sin(a * 9) * u
    return ((6.5 + 6.0 * u * (0.4 + 0.6 * ss(2.2, 0.8, b))) * f * math.cos(a) - 2.0 * u * u, (7.7 + 4.4 * u) * f * math.sin(a), 17.8 - L * u)


def tails():
    q = Part()
    for k, (dx, l) in enumerate(((1.0, 11.0), (-1.6, 8.4))):  # (the sash's ends)
        G = [[(2.0 + dx * v + (w - 0.5) * (1.6 + 1.6 * v), 8.4 + 1.6 * math.sin(v * 2.2 + k), 19.4 - l * v) for w in np.linspace(0, 1, 4)] for v in np.linspace(0, 1, R(6, 4))]; q.add(surf(G, RED.but(bias=1.4), 0.5, REDDK, False, (0, 0, 15), walls='bs'), tube(np.array(G[-1]) - (0, 0, 0.2), 0.5, on(GOLD, 1.8), 5))
    # the coat's skirts: cut away in front, two long tails behind, lined crimson
    n = R(34, 16); r = R(9, 5); G = [[tail_at(u, a) for a in np.linspace(0.62, tau - 0.62, n)] for u in np.linspace(0, 1, r)]
    G = np.array(G); q.add(surf(G, COAT, 0.6, REDDK, False, (0, 0, 14), wall=on(GOLD, 0.6), walls='sb'), hem(G, 0.3, on(GOLD, 0.8), out=0.1))
    for e in (0, -1): q.add(tube(G[:, e], 0.3, on(GOLD, 0.8), 5))
    return q


def hips(): return loft([(12.4, 0.0, 4.2, 6.6, 2.2), (14.4, 0.0, 5.3, 7.2, 2.2), (16.5, 0, 5.6, 6.9, 2.2), (18.0, 0, 5.0, 6.0, 2.2)], IVORY.but(bias=-1.0), 24)


def pad(s):
    """An epaulette with a gold fringe."""
    e = Part(); e.add(ball((0, 0, 0), (4.9, 4.6, 2.3), GOLD, 16, 8).warp(lambda x, y, z: (x, y, max(z, -0.5))), band(-0.5, 4.7, 4.4, 0.55, 0.5, on(GOLDDK, 0.8), 2, 20), stud((0, 0, 2.2), (0, 0, 1), 1.0, RUBY, 1.6))
    for i in range(R(15, 8)):
        a = s * pi / 2 + (i / (R(15, 8) - 1) - 0.5) * 3.7; d = np.array([math.cos(a), math.sin(a), 0]); e.add(tube([d * 4.6 + (0, 0, -0.6), d * 5.2 + (0, 0, -2.2), d * 5.1 + (0, 0, -4.4)], [0.62, 0.66, 0.5], GOLD if i % 2 else GOLDDK.mix(GOLD, 0.4), 5, up=(1, 0, 0.01)))
    return e.turn('x', -s * 0.22).move(-0.2, s * 11.0, 34.8)


def cape_at(u, w, folds=1.5):
    """A spot of the cape, `u` of the way down it and `w` across, -1 at his sword's side to 1. (Without its folds: where duelist_moves.py measures its cloth from.)"""
    a = pi + w * (1.25 - 0.35 * u); wide = 11.0 + 9.0 * u; fold = folds * math.sin(w * 9.5 + 2.2 * u + 0.6) * ss(0.05, 0.8, u)
    return (-1.2 + (6.6 + 8.0 * u + fold) * math.cos(a) * (1 + 0.55 * u) - 3.0 * u * u, wide * math.sin(a) * -1 * 1.0 + 5.0 * u * u, 36.6 - 32.0 * u ** 1.05 + 1.0 * math.sin(w * 7 + 1) * u - 1.6 * (1 - u) * abs(w) + 2.4 * u * u * (w > 0) * w)


def cape():
    """From both shoulders, blown back and to his left: crimson, darker inside, a broad gold hem."""
    n = R(30, 14); r = R(15, 8); G = [[cape_at(u, w) for w in np.linspace(-1, 1, n)] for u in np.linspace(0, 1, r)]
    G = np.array(G); q = surf(G, RED, 0.7, REDDK, False, (4, 0, 24), wall=on(GOLD, 0.4), walls='sb'); q.add(hem(G, 0.6, on(GOLD, 0.9), out=0.1)); inn = G[max(1, int(r * 0.88))]; q.add(tube(inn + (inn - np.array([4, 0, inn[:, 2].mean()])) * 0.012, 0.32, on(GOLD, 1.0), 4))
    for e in (0, -1): q.add(tube(G[:, e], 0.5, on(GOLD, 0.9), 5))
    c = np.array([spot_c for spot_c in ((3.4, -9.4, 35.4), (6.4, -5.2, 32.9), (7.4, 0, 32.0), (6.4, 5.2, 32.9), (3.4, 9.4, 35.4))]); q.add(tube(smooth_path(c, R(17, 9)), [0.45 + 0.13 * (i % 2) for i in range(R(17, 9))], on(GOLD, 3.0), 5)); return q


HEAD = lambda q: q.scale(1.06).turn('y', -0.24).move(1.2, 0, 38.8)


def head():
    q = Part(); q.add(ball((-0.6, 0, 4.4), (5.7, 5.0, 6.0), HAIR, 22, 13), loft([(-3.4, -0.6, 2.7, 2.7), (0, -0.4, 2.8, 2.8)], IVORY.mix(Mat(0.6, 0.45, 0.4), 0.5), 12))
    # hair swept back in locks, a ribboned tail
    for i in range(9 if fine() else 5):
        w = (i / (8 if fine() else 4) - 0.5) * 2; q.add(tube(smooth_path([(3.6 - 0.9 * abs(w), w * 3.6, 8.7 - 1.3 * w * w), (0.6, w * 4.6, 11.2 - 2.6 * w * w), (-4.2, w * 4.4, 9.6 - 3.4 * w * w), (-7.0, w * 1.3, 4.6)], R(8, 5)), np.interp(np.linspace(0, 1, R(8, 5)), [0, 0.3, 0.7, 1], [0.5, 1.45, 1.35, 0.8]), HAIR if i % 2 else HAIR.mix(LIT, 0.6), 7))
    q.add(tube(smooth_path([(-6.4, 0, 5.0), (-9.6, 0, 4.4), (-12.4, 0.8, -0.6), (-13.0, 1.6, -7.0), (-15.0, 1.2, -11.0)], R(10, 6)), np.interp(np.linspace(0, 1, R(10, 6)), [0, 0.25, 0.6, 1], [1.2, 1.9, 1.6, 0.1]), HAIR.mix(LIT, 0.35), 8), ball((-7.8, 0, 4.9), (1.3, 2.0, 2.0), RED, 10, 6))
    for s in (-1, 1): q.add(plate([(s * a, b) for a, b in ((0.3, 0.4), (3.8, 2.4), (4.4, -0.2), (0.3, -0.4))][::-s], 0.5, RED).move(-8.4, 0, 5.2), tube([(-8.4, s * 0.8, 4.6), (-10.2, s * 2.4, 0.6), (-10.8, s * 2.6, -3.6)], [0.4, 0.9, 0.5], RED, 5))
    return HEAD(q)


def face():
    """What the mask hides: a dark face, two lights for eyes, a scar down the one."""
    f = lambda v: v / Q.k; m = ball((0.5, 0, 3.0), (4.5, 4.0, 5.4), SKIN, f(20), f(12)); m.add(tube([(4.6, 0, 4.8), (5.5, 0, 3.2), (5.8, 0, 2.2)], [0.5, 0.7, 0.9], SKIN, f(8)), ball((3.9, 0, -1.2), (1.3, 1.7, 1.2), SKIN, f(12), f(8)))
    for s in (-1, 1): m.add(ball((3.6, s * 2.4, 2.0), (1.3, 1.4, 1.0), SKIN, f(12), f(8)), tube([(5.0, s * 0.6, 5.0), (4.7, s * 2.0, 5.3), (3.2, s * 3.4, 4.9)], 0.65, SKIN, f(8)))
    m.mod(('REMESH', dict(mode='VOXEL', voxel_size=0.4)), ('SMOOTH', dict(factor=0.6, iterations=3)), ('DECIMATE', dict(ratio=0.08 * Q.k ** 1.6)))
    keep = [i for i, k in enumerate(m.f) if m.v[list(k)][:, 0].mean() > 1.0]; m.f = [m.f[i] for i in keep]; m.m = [m.m[i] for i in keep]; m.paint(lambda c, w: SKIN.but(bias=0.3)); T = m.tree(); q = Part().add(m)
    for s in (-1, 1):
        p, out = touch(T, (40, s * 2.0, 3.9), (0, s * 1.8, 3.9)); o = [(s * a, b) for a, b in ((-1.3, -0.2), (0.0, -0.6), (1.5, 0.5), (0.0, 0.55))][::s]; q.add(plate(o, 0.3, on(RUBY, 1.0)).aim(p + (0.15, 0, 0), (out[0], out[1] * 0.7, 0)))
    q.add(tube([touch(T, (40, y, z), (0, y * 0.9, z))[0] + (0.08, 0, 0) for y, z in ((-1.0, 6.4), (-1.9, 5.2), (-2.4, 2.4), (-2.1, 0.2))], [0.1, 0.26, 0.26, 0.08], on(RED, 0.9), 4), tube([touch(T, (40, y, z), (0, y * 0.9, z))[0] + (0.05, 0, 0) for y, z in ((-1.5, -0.6), (0, -0.9), (1.5, -0.6))], [0.08, 0.2, 0.08], on(HAIR, 0.9), 4)); return HEAD(q)


def mask():
    """Its two halves (his sword's side, -y, breaks away in the last stand) and the crack down it: porcelain, a long nose, hollow eyes with a
    red light in them, gold brows and filigree, a thin smile."""
    f = lambda v: v / Q.k; half = {-1: Part(), 1: Part()}
    m = ball((0.8, 0, 3.2), (5.3, 4.6, 6.0), MASK, f(24), f(14)); m.warp(lambda x, y, z: (x, y * (1 - 0.055 * max(0, 2.6 - z)), z)); parts = [tube([(5.6, 0, 5.4), (6.7, 0, 3.6), (7.5, 0, 2.2)], [0.65, 0.85, 1.1], MASK, f(9)), ball((5.2, 0, -1.6), (1.2, 1.5, 1.1), MASK, f(12), f(8))]
    for s in (-1, 1): parts += [ball((4.7, s * 2.6, 1.6), (1.5, 1.7, 1.2), MASK, f(12), f(8)), tube([(6.0, s * 0.6, 5.7), (5.6, s * 2.2, 6.3), (4.2, s * 3.8, 6.0)], 0.7, MASK, f(8))]
    m.add(*parts); m.mod(('REMESH', dict(mode='VOXEL', voxel_size=0.36)), ('SMOOTH', dict(factor=0.6, iterations=3)), ('DECIMATE', dict(ratio=0.10 * Q.k ** 1.6)))
    keep = [i for i, k in enumerate(m.f) if m.v[list(k)][:, 0].mean() > 1.0]; m.f = [m.f[i] for i in keep]; m.m = [m.m[i] for i in keep]; m.paint(lambda c, w: MASK.but(bias=0.6)); M = m.tree()
    for s in (-1, 1):
        on_it = [i for i, k in enumerate(m.f) if (m.v[list(k)][:, 1].mean() > 0) == (s > 0)]; half[s].add(Part(m.v.copy(), [m.f[i] for i in on_it], [m.m[i] for i in on_it]))
    def at(y, z, o=0.1): return touch(M, (40, y, z), (0, y * 0.9, z))[0] + np.array([o, 0, 0])
    for s in (-1, 1):
        q = half[s]; e = [(-1.55, -0.1), (-0.4, -0.75), (0.9, -0.5), (1.75, 0.65), (0.3, 0.75), (-0.9, 0.5)]; o = [(s * a, b) for a, b in e]; o = o if s > 0 else o[::-1]; p, out = touch(M, (40, s * 2.15, 4.3), (0, s * 1.9, 4.3)); out = (out[0], out[1] * 0.7, 0)
        q.add(plate([(a * 1.12, b * 1.2) for a, b in o], 0.3, on(HAIR.but(gloss=0), 1.6)).aim(p + (0.15, 0, 0), out), plate([(a * 0.62, b * 0.5) for a, b in o], 0.3, on(RUBY, 2.2)).aim(p + (0.4, 0, 0), out))
        q.add(tube([at(s * y, z, 0.25) for y, z in ((0.7, 5.6), (1.9, 6.5), (3.2, 7.0), (4.3, 6.5))], [0.35, 0.62, 0.52, 0.12], on(GOLD, 2.4), 6), tube([at(s * y, z, 0.12) for y, z in ((1.5, 2.7), (2.0, 1.4), (3.0, 0.8), (3.4, 1.8), (2.7, 2.2))], [0.12, 0.26, 0.28, 0.22, 0.1], on(GOLD, 2.0), 4))
        q.add(tube([at(s * y, z, 0.12) for y, z in ((0.0, -0.35), (1.2, -0.2), (2.3, 0.55))], [0.3, 0.26, 0.1], on(HAIR, 2.0), 4), tube([at(s * y, z, 0.2) for y, z in ((0.15, 0.55), (1.4, 0.45), (2.7, 1.3))], [0.34, 0.4, 0.08], on(GOLD, 2.3), 5))
        q.add(tube([at(s * y, 7.7 - 0.05 * y * y, 0.3) for y in np.linspace(0, 4.2, R(5, 3))], 0.3, on(GOLD, 2.0), 5))
    half[1].add(plate([(0, -2.5), (0.6, -1.1), (0, -0.7), (-0.6, -1.1)], 0.4, on(GOLD, 2.0)).move(*at(0, -1.6, 0.0) * (1, 0, 0)), stud(at(0, 7.0, 0.1), (1, 0, 0.35), 0.75, RUBY, 2.4))
    c = Part()
    for pts, r in (([(-0.5, 8.6), (0.3, 7.4), (-0.7, 6.2), (0.2, 5.0), (-0.9, 3.4), (-0.3, 1.8), (-1.3, 0.2), (-0.7, -1.4), (-1.1, -2.4)], 0.3), ([(-0.7, 6.2), (-2.2, 5.6), (-3.0, 6.0)], 0.2), ([(-0.9, 3.4), (-2.4, 2.4), (-3.6, 2.8)], 0.2), ([(-1.3, 0.2), (-2.4, -0.3)], 0.18)):
        c.add(tube([at(y, z, 0.05) for y, z in pts], [r * (0.6 + 0.4 * math.sin(pi * (i + 0.5) / len(pts))) for i in range(len(pts))], on(HAIR.but(gloss=0), 2.8), 4))
    return HEAD(half[-1]), HEAD(half[1]), HEAD(c)


def rapier():
    """Along x from the grip at 0: a long bright blade, a swept gold hilt."""
    q = Part(); n = R(8, 4); X = np.linspace(4.2, 52, n); w = np.interp(X, [4, 46, 52], [1.0, 0.62, 0.05]); q.add(skin([np.array([(x, a * k, b * k * 0.42) for a, b in ((1, 0), (0, 1), (-1, 0), (0, -1))]) for x, k in zip(X, w)], STEEL.but(glow=False), True, True)); q.add(tube([(x, 0, 0.42 * k + 0.06) for x, k in zip(X, w)], 0.16, on(lit(0.95, 0.97, 1.0), 0.9), 4))
    q.add(lathe([(-5.6, 0.9), (-5.0, 1.5), (-4.0, 1.5), (-3.4, 0.8)], GOLD, 10), tube([(x, 0, 0) for x in np.linspace(-3.6, 3.4, 5)], 0.85, BOOT, 7), lathe([(2.4, 3.5), (3.2, 3.2), (4.0, 2.0), (4.4, 0.8)], on(GOLD, 0.6), 14, False, True), lathe([(3.1, 2.9), (2.5, 3.2), (2.3, 3.6)], GOLDDK, 14, False, False))
    q.add(tube([(3.4, -6.6, 0), (3.8, -3.4, 0), (3.6, 0, 0), (3.8, 3.4, 0), (3.4, 6.6, 0)], [0.55, 0.6, 0.8, 0.6, 0.55], on(GOLD, 0.5), 6)); 
    for y in (-6.8, 6.8): q.add(ball((3.3, y, 0), 0.95, GOLD, 8, 5))
    q.add(tube(smooth_path([(3.0, 0, -2.8), (0.8, 0, -4.4), (-2.6, 0, -3.8), (-4.8, 0, -1.0)], R(9, 5)), 0.45, GOLD, 6, up=(0, 1, 0)), tube(smooth_path([(3.0, 2.8, 0.6), (0.4, 3.6, -1.6), (-2.0, 2.2, -3.4)], R(7, 4)), 0.34, GOLD, 5)); return q


def limb(P, r, m, n=12, k=11): return tube(smooth_path(P, R(k, 6)), np.interp(np.linspace(0, 1, R(k, 6)), np.linspace(0, 1, len(r)), r), m, n, up=(0.3, 1, 0.1))


def upper(): return limb([(-1.2, 0, 0), (2, 0, 0.2), (UPPER / 2, 0, 0.3), (UPPER, 0, 0), (UPPER + 1.6, 0, -0.4)], [3.4, 4.1, 4.1, 3.5, 2.0], COAT)


def fore():
    q = limb([(-1.4, 0, -0.2), (0.6, 0, 0.1), (FORE / 2, 0, 0.1), (FORE, 0, 0)], [2.6, 3.5, 3.1, 2.7], COAT); w = (FORE, 0, 0); d = (1, 0, 0)
    return q.add(lathe([(-5.4, 3.1), (-5.0, 4.4), (-4.4, 4.5), (-0.8, 3.6), (-0.6, 2.8)], RED.but(bias=0.8), 14, False, False).aim(w, d), hoop((FORE - 5.0, 0, 0), d, 4.45, 0.34, on(GOLD, 1.4), 18, 5), hoop((FORE - 0.7, 0, 0), d, 3.4, 0.28, on(GOLD, 1.4), 16, 4), lathe([(-0.8, 2.6), (0.2, 3.4), (0.8, 3.0), (1.6, 2.2)], on(IVORY, 0.8), 12, False, False).aim(w, d))


glove = lambda p: p.paint(lambda c, m: GLOVE.mix(IVORY, 0.4) if m.rgb == W.HIDE2.rgb else GLOVE)
def fist(): return glove(W.fist().mirror().scale(0.92))
def palm(): return glove(W.palm().scale(0.85))
def thigh(): return limb([(-1.0, 0, 0), (THIGH / 2, 0, 0.5), (THIGH, 0, 0), (THIGH + 2.6, 0, -0.2)], [4.0, 4.5, 3.8, 1.9], IVORY, 12, 8)


def shin():
    q = limb([(1.2, 0, 0), (2.6, 0, 0), (SHIN / 2 + 1, 0, -0.5), (SHIN, 0, 0)], [3.5, 3.6, 3.5, 2.6], BOOT, 12, 7)
    return q.add(lathe([(1.2, 3.7), (0.9, 4.4), (3.0, 4.25), (3.5, 3.5)], BOOT.mix(LIT, 0.6, bias=0.6), 14, False, False).aim((0, 0, 0), (1, 0, 0)), hoop((1.0, 0, 0), (1, 0, 0), 4.4, 0.36, on(GOLD, 1.2), 18, 5), stud((2.2, 0, 4.3), (-0.2, 0, 1), 0.8, GOLD, 1.8, (1, 0, 0)))


def foot(s):
    f = W.foot().scale(0.80, 0.78 * s, 0.85).paint(lambda c, m: BOOT if m.rgb == W.HIDE.rgb else BOOT.mix(LIT, 0.4)); return f.move(0, 0, -0.8).add(stud((3.2, 0, 1.0), (1, 0, 0.8), 0.9, GOLD, 1.6))


def parts():
    r, l, c = mask(); hang = lambda a, b: lambda x, y, z: (a - z) / (a - b)
    return {'hips': hips(), 'body': body(), 'padL': pad(1), 'padR': pad(-1), 'tails': (tails(), None, hang(17.8, 1.0)), 'cape': (cape(), None, lambda x, y, z: 0 if x > 1.5 else (36.6 - z) / 32), 'head': head(), 'face': face(), 'maskR': r, 'maskL': l, 'crack': c,
            'upper': upper(), 'fore': fore(), 'thigh': thigh(), 'shin': shin(), 'fist': fist(), 'palm': palm(), 'footL': foot(1), 'footR': foot(-1), 'rapier': rapier()}


NEAR = {'hips': ['tails', 'body'], 'body': ['padL', 'padR', 'cape', 'tails', 'head', 'maskL', 'maskR'], 'padL': ['body', 'cape'], 'padR': ['body', 'cape'], 'tails': ['body', 'hips'], 'cape': ['body', 'padL', 'padR'], 'head': ['body', 'maskL', 'maskR'], 'face': [], 'maskL': ['head', 'body'], 'maskR': ['head', 'body']}
AGAINST = {'body': ['hips'], 'hips': ['body'], 'maskL': ['head'], 'maskR': ['head']}
if __name__ == '__main__': build(sys.argv[1], parts, near=lambda n: NEAR.get(n, []), against=lambda n: AGAINST.get(n, []), free=[n for n in 'hips body padL padR tails cape head face maskL maskR upper fore thigh shin fist palm footL footR rapier'.split()])

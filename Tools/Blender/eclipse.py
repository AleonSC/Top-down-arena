"""The Eclipse in Blender: a stern golden sun in a crown of blades and fire, and the dead moon sliding over its face. Modelled as you
see it: x toward you, z up the screen. `Tools/Blender/build.sh eclipse` writes Assets/Resources/Models/Eclipse.bytes."""
from shapes import *

SUN = Mat(0.90, 0.56, 0.13, 0.55); SUNLT = Mat(0.98, 0.74, 0.30, 0.6); SUNDK = Mat(0.60, 0.29, 0.06, 0.5); WHITE = lit(1.0, 0.95, 0.80); FIRE = lit(1.0, 0.40, 0.16); FLARE = lit(1.0, 0.72, 0.26); RED = Mat(0.66, 0.10, 0.07, 0.4)
MOON = Mat(0.115, 0.12, 0.185, 0.12); MOONLT = Mat(0.24, 0.25, 0.36, 0.14); MOONDK = Mat(0.05, 0.05, 0.09, 0.1); COLD = lit(0.62, 0.74, 1.0)
SR = 20.0


def face():
    f = lambda v: v / Q.k; m = ball((0, 0, 0), (13.0, SR, SR), SUN, f(40), f(24)); add = [tube([(12.4, 0, 6.4), (15.2, 0, 1.6), (17.4, 0, -2.6)], [1.7, 2.2, 3.0], SUN, f(12)), ball((15.6, 0, -3.4), (2.4, 3.6, 2.2), SUN, f(14), f(10)), ball((11.6, 0, -13.2), (3.4, 4.6, 3.6), SUN, f(16), f(10))]
    for s in (-1, 1): add += [tube(smooth_path([(13.6, s * 1.6, 5.6), (13.6, s * 6.6, 9.4), (10.6, s * 12.6, 8.0)], 7), [1.9, 2.2, 2.0, 1.9, 1.7, 1.4, 1.0], SUN, f(10)), ball((9.8, s * 9.4, -4.4), (4.4, 5.0, 4.4), SUN, f(16), f(10)), tube(smooth_path([(14.6, s * 0.2, -8.2), (14.0, s * 3.4, -7.8), (12.4, s * 6.6, -8.8)], 6), [1.4, 1.5, 1.4, 1.2, 0.9, 0.5], SUN, f(9)), tube(smooth_path([(14.0, s * 0.2, -10.4), (13.4, s * 2.8, -10.4), (12.2, s * 5.2, -9.4)], 5), [1.4, 1.4, 1.2, 0.9, 0.5], SUN, f(9))]
    m.add(*add); m.mod(('REMESH', dict(mode='VOXEL', voxel_size=0.85)), ('SMOOTH', dict(factor=0.6, iterations=3)), ('DECIMATE', dict(ratio=0.22 * Q.k ** 1.5)))
    m.paint(lambda c, w: SUNLT if c[0] > 13.2 and (abs(c[1]) < 4.6 or c[2] > 4) else SUN); T = m.tree(); q = Part().add(m); at = lambda y, z, o=0.2: touch(T, (60, y, z), (0, y, z))[0] + np.array([o, 0, 0])
    for s in (-1, 1):  # eyes of white fire under the brows, engraved lines on the cheeks
        e = [(-4.2, 0.5), (-1.6, -1.9), (2.0, -1.5), (4.4, 1.5), (1.4, 1.5), (-1.6, 1.6)]; o = [(s * a, b) for a, b in e]; o = o if s > 0 else o[::-1]; p, out = touch(T, (60, s * 6.8, 3.4), (0, s * 6.2, 3.4)); out = (1, out[1] * 0.6, 0)
        q.add(plate([(a * 1.18, b * 1.35) for a, b in o], 0.5, on(SUNDK.mix(MOONDK, 0.6), 2.0)).aim(p + (0.4, 0, 0), out), plate([(a * 0.86, b * 0.85) for a, b in o], 0.5, on(WHITE, 2.8)).aim(p + (0.9, 0, 0), out), ball(p + (0.8, 0, 0.2), (1.4, 6.0, 3.8), on(FLARE.but(alpha=0.28), 3.0), 12, 7))
        q.add(tube([at(s * y, z, 0.1) for y, z in ((13.6, 1.6), (14.4, -1.0), (13.6, -4.4), (11.0, -7.6), (8.6, -8.6))], [0.15, 0.40, 0.46, 0.40, 0.12], on(SUNDK, 1.4), 4))
    q.add(tube([at(y, -9.3 + 0.02 * y * y, 0.1) for y in np.linspace(-6.2, 6.2, R(9, 5))], 0.42, on(SUNDK.mix(MOONDK, 0.4), 1.8), 4)); p = at(0, 11.6, 0.3); q.add(plate([(0, 3.6), (-2.0, 0), (0, -3.6), (2.0, 0)], 0.9, on(GOLD.but(gloss=0.9), 2.0), 0.2).move(*p), plate([(0, 2.2), (-1.2, 0), (0, -2.2), (1.2, 0)], 0.5, on(WHITE, 2.8)).move(*(p + (0.8, 0, 0))))
    return q


def crown():
    q = Part(); n = 48
    q.add(lathe([(-3.0, SR - 2), (0.4, SR + 0.4), (1.6, SR + 1.2), (2.0, SR + 2.6), (1.4, SR + 4.0), (0.0, SR + 4.4), (-2.6, SR + 4.0), (-3.4, SR + 2)], GOLD, n, False, False), hoop((0.9, 0, 0), (1, 0, 0), SR - 0.1, 0.9, on(FLARE, 1.2), n, 5), hoop((2.0, 0, 0), (1, 0, 0), SR + 2.6, 0.55, on(FIRE, 1.4), n, 5))
    for i in range(24 if fine() else 12): a = i * tau / (24 if fine() else 12); d = np.array([0, math.cos(a), math.sin(a)]); q.add(stud(d * (SR + 3.6) + (1.6, 0, 0), (1, 0, 0), 0.7, GOLDDK, 1.2))
    for i in range(16):  # blades of gold and tongues of fire, turn about
        a = i * tau / 16 + tau / 32 * 0; r0 = SR + 3.6; d = np.array([0, math.cos(a), math.sin(a)]); t = np.array([0, -math.sin(a), math.cos(a)])
        if i % 2 == 0:
            L = 17.0 if i % 4 == 0 else 12.0; w = 3.6; ridge = [d * r0 + (0.6, 0, 0), d * (r0 + L) + (-2, 0, 0)]; v = [d * r0 + t * w * 0.8 + (-1.6, 0, 0), d * (r0 + L * 0.28) + t * w + (-1.8, 0, 0), ridge[1], d * (r0 + L * 0.28) - t * w + (-1.8, 0, 0), d * r0 - t * w * 0.8 + (-1.6, 0, 0), ridge[0] + (0.6, 0, 0), d * (r0 + L * 0.28) + (1.4, 0, 0)]
            b = Part(v, [(0, 1, 6, 5), (1, 2, 6), (2, 3, 6), (3, 4, 5, 6)], [GOLD, GOLD, GOLDDK, GOLDDK]); orient(b, lambda c: (1, 0, 0)); back = Part(v, [(0, 1, 2, 3, 4)], GOLDDK); orient(back, lambda c: (-1, 0, 0)); q.add(b, back, tube([d * (r0 + 0.6) + (1.6, 0, 0), d * (r0 + L * 0.28) + (1.7, 0, 0), d * (r0 + L * 0.7) + (0.2, 0, 0)], [0.5, 0.6, 0.1], on(WHITE, 1.6), 4, up=(1, 0, 0)))
        else:
            for k, (l, wd, m, x) in enumerate(((13.5, 3.4, FIRE, -3.0), (9.0, 2.2, FLARE, -2.2), (5.6, 1.1, WHITE, -1.6))):
                P = [d * (r0 - 1 + l * u) + t * (2.2 * math.sin(u * 5.2 + i) * u) + np.array([x, 0, 0]) for u in np.linspace(0, 1, R(9, 5))]; q.add(tube(P, [max(0.05, wd * (1 - u) ** 0.8 * (0.75 + 0.5 * u)) for u in np.linspace(0, 1, R(9, 5))], m.but(bias=0.3 * k), 6, up=(1, 0, 0), flat=0.4))
    return q


def fire():
    """Loops of red fire thrown off its edge, and the light round it."""
    q = Part()
    for a, w, h in ((0.59, 0.13, 12.0), (2.55, 0.11, 9.0), (3.73, 0.14, 12.5), (5.30, 0.12, 9.5)):
        k = R(15, 8); u = np.linspace(0, 1, k); P = [np.array([-1.5 + 5.0 * math.sin(pi * v), (SR + 3 + h * math.sin(pi * v) ** 0.8) * math.cos(a + w * (2 * v - 1) * (1 + 0.9 * math.sin(pi * v))), (SR + 3 + h * math.sin(pi * v) ** 0.8) * math.sin(a + w * (2 * v - 1) * (1 + 0.9 * math.sin(pi * v)))]) for v in u]
        q.add(tube(P, [2.1 - 0.9 * math.sin(pi * v) + 0.3 * math.sin(9 * v) ** 2 for v in u], lit(1.0, 0.26, 0.16, ink=True), 7, up=(1, 0, 0)), tube(np.array(P) + (1.4, 0, 0), [0.9 - 0.4 * math.sin(pi * v) for v in u], on(FLARE, 2.6), 5, up=(1, 0, 0)), tube(P, 2.4, lit(1.0, 0.30, 0.15, alpha=0.20), 7, up=(1, 0, 0)))
    q.add(halo(-9, SR + 27, FLARE, 0.08), halo(-8, SR + 18, FLARE, 0.12), halo(-7, SR + 10, FLARE, 0.18)); return q


def moon():
    """0 its middle: cratered, a cold rim, a dead face half worn away."""
    r = 17.0; f = lambda v: v / Q.k; q = Part(); m = ball((0, 0, 0), r, MOON, 40, 24); g = np.random.RandomState(5); C = []
    for i in range(15 if fine() else 9): 
        for _ in range(60):
            d = g.randn(3); d[0] = abs(d[0]) + 0.35; d /= np.linalg.norm(d); w = r * (0.27 - 0.013 * i) * (0.8 + 0.4 * g.rand())
            if all(np.linalg.norm(d - e) * r > 1.25 * (w + x) for e, x in C): C.append((d, w)); break
    def dig(x, y, z):
        p = np.array([x, y, z]); k = 0.0
        for d, s in C: l = np.linalg.norm(p - d * r) / s; k += -0.16 * s * (1 - (l / 0.8) ** 2) if l < 0.8 else 0.12 * s * math.exp(-((l - 1.0) / 0.22) ** 2)
        return tuple(p * (1 + k / r))
    if fine(): m = ball((0, 0, 0), r, MOON, 64, 40)
    m.warp(dig); q.add(m)
    for d, s in C:
        u = (0, 0, 1) if abs(d[2]) < 0.9 else (0, 1, 0); q.add(hoop(d * (r + 0.10 * s), d, s * 1.0, 0.11 * s + 0.12, on(MOONLT, 0.8), 18, 5), lathe([(0.0, 0.80 * s), (-0.05, 0.01)], on(MOONDK, 0.7), 16, False, False).aim(d * (r - 0.02 * s), d, u))
    q.add(hoop((-1.0, 0, 0), (1, 0, 0), r + 0.5, 0.75, on(COLD, 0.5), 48, 5), halo(-5, r + 4, COLD, 0.10))
    T = m.tree()
    for l in ([(-9, 9), (-4, 4), (-5, -1), (0, -6), (-1, -12)], [(-4, 4), (3, 6), (8, 3)], [(0, -6), (6, -8)]): q.add(crack(T, [(60, a, b) for a, b in l], COLD, 0.42, 1.6, (60, 0, 0), 0.8, 3))
    return q


def parts(): return {'sun': face(), 'crown': crown(), 'fire': fire(), 'moon': moon().move(24.0, -19.0, 17.0)}


if __name__ == '__main__': build(sys.argv[1], parts, near=lambda n: [])

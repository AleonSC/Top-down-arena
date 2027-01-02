"""Sacrificial Ritual's spirit, the Crimson Reaper, and what stands round the body it left (Docs/SacrificialRitualRework.md).
`Tools/Blender/build.sh rite` writes Assets/Resources/Models/RiteReaper.bytes; posed by Game/Views/Models/CrimsonReaper.cs.

Groups: shroud, mantle (cloth), chest, hood, skull, jaw (where they stand); sleeve (BmSleeve); grip (a left hand closed round a rod); scythe (along z, held at 0, its
blade along -y); ray (a blade of its halo, out along x); thorn (20 up from 0, leaning along x); candle (its foot at 0, its wick at 13)"""
from stones import *
import cult, shapes

PIECES = ('sleeve', 'grip', 'scythe', 'ray', 'thorn', 'candle')
GORE = rgb(0.50, 0.018, 0.05, 0.6); GOREDK = rgb(0.13, 0.003, 0.018, 0.5); GOREHI = rgb(0.84, 0.07, 0.11, 0.8); EMBER = lit(1.0, 0.30, 0.20); HOTLINE = lit(1.0, 0.42, 0.34); WEFT = rgb(0.24, 0.006, 0.026, 0.22); WEFTDK = rgb(0.045, 0.001, 0.008, 0.2); WEFTHI = rgb(0.52, 0.022, 0.05, 0.3); IVORY = rgb(0.93, 0.87, 0.74, 0.35); IVORYDK = rgb(0.50, 0.31, 0.25, 0.3)


def strand(x, y, z0, long, r, back=3.0):
    """Blood running off a hem, drawn out to a drop."""
    k = R(8, 4); u = np.linspace(0, 1, k); P = np.stack([x - back * u * u, y + 0.6 * np.sin(5 * u + x), z0 - long * u], 1); q = tube(P, r * (1 - 0.72 * u), GORE.mix(GOREHI, 0.2), 6, up=(1, 0, 0)); return q.add(ball(P[-1], (r * 0.75, r * 0.75, r * 1.1), GOREHI, 7, 5))


def warscythe():
    """A spine for a shaft, a skull at its head, and a great blade of blood with a hot edge."""
    L0, L1 = 24.0, 25.0; q = cult.vertebrae([(0, 0.4, -L0), (0, 1.4, -8), (0, -0.6, 8), (0, 0, L1)], 1.35, 1.6, 17, IVORY); q.add(tube(smooth_path([(0, 0.4, -L0 - 1), (0, 1.4, -8), (0, -0.6, 8), (0, 0, L1)], R(12, 5)), 1.0, GOREDK, 6, up=(1, 0, 0)), claw([(0, 0.4, -L0), (0, 0.8, -L0 - 5), (0, -0.4, -L0 - 10)], 1.5, GOREHI, n=7))
    n = R(26, 8); v = np.linspace(0, 1, n); top = np.array([0, 0, L1]); a = np.radians(np.interp(v, [0, 0.42, 1], [0, 90, 205]))
    sp = np.stack([0 * v, 6.5 - 42.0 * v ** 0.94, 2.0 + 10.5 * np.sin(a) * np.interp(v, [0, 0.42, 1], [1, 1, 2.0])], 1); d = np.gradient(sp, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; out = np.stack([0 * v, d[:, 2], -d[:, 1]], 1); out *= np.sign(-out[n // 3, 2]) or 1
    w = np.interp(v, [0, 0.10, 0.35, 0.7, 1], [5.5, 9.5, 10.0, 6.2, 0.2]); q.add(cult.crescent(sp + top, out, w, np.interp(v, [0, 0.8, 1], [1.5, 1.0, 0.1]), (1, 0, 0), GORE, rgb(1.0, 0.13, 0.13, 0.9), HOTLINE, 0.6))
    if not far():
        for i in range(5): j = int((0.14 + 0.13 * i) * (n - 1)); o = sp[j] + top; q.add(claw([o + out[j] * 1.5, o - out[j] * 2.6 + d[j] * -1.0, o - out[j] * (6.4 - 0.7 * i) + d[j] * -3.4], 1.5 - 0.12 * i, GOREHI.mix(GORE, 0.4), n=6))  # (barbs down its back)
        for i, l in enumerate((9, 13, 7)): j = int((0.22 + 0.2 * i) * (n - 1)); o = sp[j] + top + out[j] * w[j] * 0.96; q.add(tube([o, o + (0, 0, -l * 0.5), o + (0, 0, -l)], [0.75, 0.4, 0.2], GOREHI, 5, up=(1, 0, 0)), ball(o + (0, 0, -l - 0.5), (0.7, 0.7, 1.1), GOREHI, 7, 5))
    s = shapes.skull(IVORY, None, EMBER, 0.3, 0.55, 0.085) if not far() else ball((0, 0, 0), 3, IVORY, 7, 5); return q.add(s.move(1.6, 0.4, L1 + 0.4), *[claw([(0, 1.5, L1 + 1), (0, 6, L1 + 4), (0, 10.5 + 2 * i, L1 + 2.5 - 5 * i)], 1.7, IVORY, n=6) for i in (0, 1)])


def ritereaper():
    k = cult; cloth = wet(WEFT, WEFTDK, WEFTHI, 0, 52, 0.25); deep = GOREDK.mix(EMBER, 0.28, glow=True)
    prof = [(0, 34.5, 4.8, 7.0, -0.4), (0.14, 31.0, 6.6, 9.8, -0.6), (0.38, 22.6, 7.2, 9.4, -1.8), (0.7, 11.0, 9.6, 12.2, -5.4), (1, -1.0, 11.5, 14.5, -11.0)]
    g = k.drape(prof, k.rows(14, 4, 0.94), R(56, 13), 0.74, 3.7, 11, 0.11, (0.25, 0.9), 0.28); q = k.opened(g, cloth, GOREHI, R(5, 2), deep, 0.0)
    if not far():
        for i in range(R(13, 6)): a = 0.9 + i * (tau - 1.8) / (R(13, 6) - 1); q.add(strand(-6.0 + 9.0 * math.cos(a), 11.6 * math.sin(a), 15 - 4 * rnd(i, 2), 11 + 6 * rnd(i, 5), 1.15, 5.0))
    c = Part().add(loft([(17.0, -0.6, 2.8, 3.4), (22.0, -0.2, 4.6, 5.8), (27.0, 0.2, 5.8, 7.8, 2.3), (32.0, 0.2, 5.6, 8.4, 2.3), (37.0, -0.2, 3.4, 4.8)], GOREDK, 22, True, True)); C = c.tree(); n = R(8, 4)
    for i in range(5 if not far() else 3):
        for s in (-1, 1): c.add(tube([k.spot(C, s * b, 21.6 + 2.8 * i + 1.6 * b, 0.4)[0] for b in np.linspace(0.14, 1.15, n)], np.linspace(0.95, 0.6, n), on(IVORY, 0.8), 6, least=3))
    c.add(ball((2.6, 0, 27.5), (3.4, 2.8, 3.8), lit(1.0, 0.26, 0.20, bias=0.6), 10, 7))
    for s in (-1, 1): c.add(claw([(0, s * 6, 32), (-4.0, s * 9, 39), (-9.0, s * 8, 46)], 1.7, IVORYDK, n=7))
    m = k.mantled([(0, 39.0, 3.6, 4.8, -0.2), (0.28, 37.0, 7.8, 11.6, -0.5), (0.62, 32.6, 10.6, 16.0, -1.6), (1, 20.4, 14.0, 18.6, -6.0)], wet(WEFT, WEFTDK, WEFTHI, 18, 46, 0.25), GOREHI, 0.66, 6.2, 11, 0.08, 3, deep)
    for s in (-1, 1):  # thorns of blood off its shoulders
        for y, x, l in ((10.5, -1, 11), (13.5, 2, 8), (12.0, -6, 9)): m.add(claw([(x, s * y, 33.0), (x - 1, s * (y + 3.4), 33 + l * 0.6), (x - 3, s * (y + 4.4), 33 + l)], 1.9, GOREHI.mix(GORE, 0.5), n=7))
    at = (1.8, 0, 43.4); look_ = -0.42
    h = k.cowl(wet(WEFT, WEFTDK, WEFTHI, -8, 24, 0.25), GOREHI, 1.06, tip=((-5.6, 0, 6.0), (-8.6, 0, 12.6), (-13.4, 0, 18.6), (-20.5, 0, 18.6)), wide=0.96, eyes_m=None, look=look_, at=at, void=GOREDK, rag=1.6)
    for i in range(9 if not far() else 5):  # a crown of thorns round it
        a = -2.1 + 4.2 * i / (8 if not far() else 4); p = np.array([1.2 + 6.4 * math.cos(a), 7.6 * math.sin(a), 5.4 + 1.2 * math.cos(a)]); o = unit((math.cos(a) * 0.9, math.sin(a), 1.25)); l = 8.0 + 3.5 * (i % 2); th = claw([p, p + o * l * 0.5 + (0, 0, 0.8), p + o * l + (0, 0, 2.8)], 1.35, IVORY, n=6); h.add(th.scale(1.06).turn('y', look_).move(*at))
    sk, jw = shapes.skull(IVORY, None, EMBER, 0.0, 0.92, 0.085, apart=True); put = lambda p: p.turn('y', look_).move(at[0] + 0.4, 0, at[2] - 0.4)
    ray = Part().add(cult.crescent(np.stack([np.linspace(0, 15, 8), 0 * np.linspace(0, 1, 8), -1.5 * np.ones(8)], 1), np.tile([0, 0, 1.0], (8, 1)), np.interp(np.linspace(0, 1, 8), [0, 0.3, 1], [1.6, 3.4, 0.2]), np.interp(np.linspace(0, 1, 8), [0, 1], [0.9, 0.1]), (0, 1, 0), GORE, GOREHI, HOTLINE, 0.3)) if not far() else claw([(0, 0, 0), (8, 0, 0), (15, 0, 0)], 1.8, GOREHI)
    return {'shroud': (q, k.hang(29.0, 0.0)), 'chest': c, 'mantle': (m, k.hang(35.0, 20.0)), 'hood': h, 'skull': put(sk), 'jaw': put(jw), 'sleeve': (k.arm(cloth_sleeve(), GOREHI, 4.2, 5.6, deep, droop=6.4), past_elbow()), 'grip': k.hand(1.0, IVORY, 1.15),
            'scythe': warscythe(), 'ray': ray, 'thorn': thorn(), 'candle': candle()}


def cloth_sleeve(): return WEFT


def thorn():
    """Out of the floor: twisted, barbed, its tip pale."""
    P = [(0, 0, -2), (-1.6, 0.6, 6), (0.2, -0.4, 13), (4.6, 0, 20)]; q = horn(P, 2.4, wet(GORE, GOREDK, GOREHI, 0, 20), IVORY, 9, 12); k = smooth_path(P, 12)
    if not far(): q.add(*[claw([k[i], k[i] + np.array([2.6 * math.cos(a), 2.6 * math.sin(a), 1.4]), k[i] + np.array([4.0 * math.cos(a), 4.0 * math.sin(a), 3.6])], 0.9, GOREHI, n=5, steps=5) for i, a in ((3, 2.0), (5, 4.3), (7, 0.5), (8, 3.0))])
    return q


def candle():
    """Blood run down and set round its foot, a pillar of it, a wick."""
    q = goo([((0, 0, 0.4), (3.6, 3.6, 1.0)), ((0, 0, 0), (0, 0, 10.6), 2.2, 1.8), ((2.0, 0.4, 9.6), (2.2, 0.6, 4.0), 0.8, 0.9), ((-1.2, 1.7, 10.0), (-1.4, 1.9, 2.0), 0.7, 0.9), ((-0.6, -1.9, 9.8), (-0.6, -2.2, 5.6), 0.7, 0.9)], wet(GORE, GOREDK, GOREHI, 0, 12), 0.75, 0.5); return q.add(tube([(0, 0, 10), (0.2, 0, 13)], 0.28, GOREDK, 5), ball((0, 0, 10.9), (1.5, 1.5, 0.35), lit(1.0, 0.5, 0.35, bias=0.5), 9, 4))


if __name__ == '__main__': main(dict(RiteReaper=lambda out, name: write_model(out, name, ritereaper, free=PIECES)))

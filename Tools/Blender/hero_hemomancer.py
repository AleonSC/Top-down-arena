"""The Hemomancer: a robe of black and crimson in tatters, a clasp of ribs over a beating heart, a ragged collar, vials of blood, clawed gauntlets, a
pale mask in a deep hood. Tank: a crown of bone, skulls on the shoulders; Healer: bone horns, a white stole; DPS: crimson horns, blades of blood."""
from hero_kit import *

ROBE = hx(0x8e1f33, 0.1); DEEP = hx(0x3d0f1c, 0.12); BLACK = hx(0x251a22, 0.15); LIN = hx(0x1a070d, 0.05); RED = hx(0xc9263f, 0.3); BONEC = hx(0xe9dec6, 0.35); BONEDK = hx(0xa8967a, 0.25); BONESH = hx(0xd0c0a0, 0.3); IRON = hx(0x4c4650, 0.8); IRONLT = hx(0x8a8290, 0.9)
BLOOD = Mat(0.82, 0.05, 0.13, 1.0); LITB = lit(1.0, 0.22, 0.30); EYE = lit(1.0, 0.36, 0.40); GILT = Mat(0.86, 0.66, 0.34, 0.85)


def body():
    base = robe(BLACK); T = On(base); q = base.copy()
    # a crimson front laced over black, its edges ragged
    q.add(T.lay([[(a * k + 0.02 * math.sin(z * 3), z) for a in np.linspace(-1, 1, R(11, 6))] for z, k in ((19.4, 0.72), (22, 0.62), (25, 0.70), (28, 0.86), (31, 1.0), (33, 1.25))], lambda u, v: 0.3 + 0.2 * math.sin(v * 14), 0.6, on(ROBE, 0.6)))
    # the heart, and the ribs that hold it
    p, o = T.at(0, 26.6, 0.9); h = ball((0, 0, 0), (1.5, 2.3, 2.6), on(BLOOD, 2.0), 12, 8).warp(lambda x, y, z: (x, y * (1 + 0.16 * z / 2.6) + 0.25 * z, z)); h.add(tube([(0, 0.9, 2.0), (0.2, 1.2, 3.2), (0.1, 0.4, 4.0)], 0.5, on(BLOOD, 2.1), 6, up=(0, 1, 0)), ball((0.9, -0.5, 0.6), (0.5, 0.9, 1.1), on(LITB, 2.6), 7, 5)); q.add(h.move(*p)); q.add(ball(p + (1.0, 0, 0), (1.4, 3.6, 3.8), LITB.but(alpha=0.14, bias=2.8), 11, 7))
    for s in (-1, 1):
        for i, (z, l, k) in enumerate(((29.6, 0.86, 2.0), (27.4, 0.94, 2.4), (25.2, 0.86, 2.2), (23.2, 0.66, 1.7))): q.add(tube(np.array([T.at(s * l * (1 - u) + s * 0.10, z + 1.7 * (1 - u) ** 2 - 0.5 * u, 0.5 + k * 0.75 * math.sin(min(1, u * 1.15) * pi * 0.62))[0] for u in np.linspace(0, 1, R(8, 5))]), np.interp(np.linspace(0, 1, R(8, 5)), [0, 0.6, 1], [0.62, 0.5, 0.18]), on(BONEC, 2.6), 6))
    # the belt: iron plates, a skull, vials, chains
    q.add(T.round(17.8, 20.2, 1.0, on(DEEP, 2.0), 28, 2, thick=0.9), T.studs([(a, 19.0) for a in np.linspace(0.45, tau - 0.45, 13)], 0.5, IRONLT, 2.8, 1.15)); q.add(T.put(skull(BONEC, hx(0x2a0a10), LITB, 0.0, 0.48, 0.12).move(1.2), 0, 18.8, 1.0))
    for i, a in enumerate((-0.62, -0.94, -1.26)): q.add(T.put(vial(on(BLOOD if i % 2 == 0 else LITB, 2.6), 3.8 - 0.4 * i, 0.95, BONEDK), a, 17.8, 2.2))
    q.add(T.put(pouch(1.7, 1.1, 1.8, DEEP, BLACK, IRONLT), 1.0, 16.4, 1.1))
    if fine(): q.add(*[hoop(T.at(0.42 + 0.075 * i, 17.4 - 2.6 * math.sin(pi * i / 11), 1.7 + 0.3 * (i % 2))[0], (0.2, 1, 0.3) if i % 2 else (1, 0.2, 0), 0.48, 0.16, on(IRONLT, 2.8), 7, 4) for i in range(12)])
    return q, T


def ragged(m, edge, wd, seed, **kw): return mantle(m, edge, wd, hem_at=lambda a: 2.6 * (1 - tatter(int((a % tau) / tau * 44), 44, 1.0, seed, 13)) * -1 + 1.6, **kw)


def gear(r, base):
    T = On(base, WD[r]); wd = WD[r]; q, c = Part(), Part()
    a = ragged(DEEP, None, wd, 2.0, top=34.6, foot=27.6, out=(8.6, 13.2), n=44); b = ragged(ROBE, None, wd, 5.0, top=35.4, foot=30.0, out=(7.4, 11.2), n=44, x=0.0); q.add(a, b); c.add(tube(a.sheet[-1], 0.34, on(TRIM, 0.7), 5, closed=True))
    # the collar, standing in points behind the neck
    n = R(30, 15); g = [[((4.9 + 2.6 * u) * math.cos(x), (5.4 + 3.0 * u) * math.sin(x), 34.0 + u * (3.0 + (2.8 if k % 2 else 0.6)) * ss(0.4, 1.3, abs(x))) for k, x in enumerate(np.linspace(0.45, tau - 0.45, n))] for u in (0, 0.5, 1)]; q.add(surf(g, ROBE, 0.5, BLACK, mid=(0, 0, 36), wall=DEEP, walls='bs'))
    q.add(gem((6.7, 0, 32.4), (1, 0, 0.45), 1.3, 1.8, LITB, 3.0, BONEC))
    if r == 0: q.add(*[bone(T.at(s * 1.0, 25.0 + 2.4 * i, 1.4)[0], T.at(s * 0.30, 22.8 + 2.6 * i, 2.0)[0], 0.55, on(BONEDK, 2.8), 6) for s in (-1, 1) for i in range(1)], T.round(20.6, 22.2, 1.0, on(IRON, 1.8), 26, 2)); c.add(T.line([(x, 21.4) for x in np.linspace(0, tau, 20)], 0.3, on(TRIM, 2.6), 1.5, 26, 4))
    elif r == 1: s, x = stole(T, WHITE, on(BLOOD, 1.9), z1=29.0, foot=19.4, off=1.0, a=(0.95, 0.86, 0.72, 0.60)); q.add(s); c.add(x)
    else: c.add(T.strap([(0.95, 29.4), (0.62, 26.4), (0.2, 22.6), (-0.3, 20.2)], 1.6, 1.0, on(TRIM, 1.8), n=9)); q.add(*[T.put(Part().add(claw([(0.4, 0, 0.6), (0.6, 0.2, -1.0), (0.4, 0.8, -3.0)], 0.7, on(BLOOD, 2.8), n=6, steps=5), rod((0.4, 0, 0.6), (0.4, 0, 2.0), 0.35, on(BONEC, 2.6), 6)), x, z, 1.2) for x, z in ((0.78, 27.6), (0.52, 25.2), (0.26, 22.8))])
    return q, c


def robes(r):
    """In tatters: crimson over black, blood risen up from the hem."""
    wd = WD[r]; q = skirt(BLACK, None, wd, seed=3.0, inner=LIN, tear=0.24, teeth=15, fold=0.08, folds=13); g = q.sheet; n = g.shape[1]; c = Part(); rs = g.shape[0]
    for i in range(rs - 1):
        for j in range(n): h = 0.30 * rnd(j // 2, 5.0) + 0.62; q.m[i * n + j] = DEEP.mix(ROBE, 0.55) if (i + 1) / (rs - 1) > h + 0.12 else DEEP if (i + 1) / (rs - 1) > h else BLACK
    over = skirt(ROBE, None, wd * 1.03, [(0, 19.6, 5.9, 7.1, 0), (0.12, 17.8, 6.4, 7.5, 0), (0.28, 15.4, 7.9, 8.9, 0), (0.6, 11.4, 9.7, 10.4, -0.4), (1.0, 7.4, 11.2, 11.9, -0.8)], rows=6, seed=5.0, inner=LIN, tear=0.55, teeth=13, fold=0.07, folds=11); s = over.sheet; m = s.shape[1]
    keep = [i for i in range(len(over.f)) if abs(((over.v[list(over.f[i])].mean(0)[1]) / max(0.1, over.v[list(over.f[i])].mean(0)[0]))) > 0.33 or over.v[list(over.f[i])].mean(0)[0] < 0]; over.f, over.m = [over.f[i] for i in keep], [over.m[i] for i in keep]; q.add(over)
    c.add(tube(s[-1] + 0.15 * s[-1] / np.linalg.norm(s[-1], axis=1)[:, None], 0.26, on(TRIM, 0.7), 4, closed=True).drop(lambda p: p[0] > 0 and abs(p[1] / p[0]) < 0.33))
    q.add(panel(g, 0, (0.22, 0.27), 0.0, 0.93, on(ROBE, 0.8), 0.6, on(GILT, 1.2), tip=0.10)); w = panel(g, 0, 0.1, 0.2, 0.4, ROBE).at; p = w(0.52, 0) + np.array([1.5, 0, 0]); q.add(Part().add(*[claw([(0, 0, 0), (0, k * 1.6, 1.3 - 1.4 * i), (0, k * 2.0, 2.9 - 2.4 * i)], 0.35, on(BONEC, 2.2), n=4, steps=4) for k in (-1, 1) for i in (0, 1)], ball((0, 0, 0), (0.5, 0.95, 1.2), on(BLOOD, 2.4), 9, 6)).turn('y', -0.35).move(*p))
    if r == 1:
        for k in (-1, 1): y = panel(g, k * 0.44, (0.17, 0.15), 0.0, 0.60, on(WHITE, 1.4), 1.7, on(BLOOD, 1.6), 6); q.add(y); e = y.sheet[int(len(y.sheet) * 0.72)].mean(0); c.add(cross(1.2, 0.25, on(TRIM, 2.4), 0.34).aim(e + unit((e[0], e[1], 0)) * 0.25, (e[0], e[1], 2.0)))
    return q, c


def head(r):
    q, c = Part(), Part(); h, rim = cowl(ROBE, LIN, DEEP, ((5.2, 0.3, 6.9, 8.4, 6.8, 2.8), (2.4, 0.3, 7.8, 9.2, 7.7, 1.2), (-1.6, 0.4, 7.9, 9.0, 7.5, 0), (-5.4, 0.8, 6.3, 7.4, 6.2, 0), (-8.6, 1.8, 3.6, 4.2, 3.6, 0), (-11.4, 2.0, 1.5, 1.8, 1.5, 0), (-14.0, 0.4, 0.15, 0.15, 0.15, 0)), seam=DEEP, fold=0.05, tear=0.9); q.add(h); c.add(tube(rim, 0.5, on(TRIM, 1.0), 6, closed=True, up=(1, 0, 0)))
    # a pale mask, a crack down it, its eyes burning
    m = face(BONEC, 0.95, dark=hx(0x2a0a10)).move(-0.9, 0, -0.8); F = On(m); q.add(m, eyes(EYE, 2.2, -0.3, 5.3, 1.6, 0.85, 0.34)); q.add(F.line([(0.30, 4.6), (0.36, 3.0), (0.24, 2.2), (0.36, 1.2)], 0.14, on(hx(0x2a0a10), 1.6), 0.05, 6, 3), F.line([(0.44, -1.0), (0.42, -2.4), (0.38, -4.0)], 0.26, on(BLOOD, 1.8), 0.08, 6, 4), F.line([(-0.42, -1.0), (-0.42, -2.0)], 0.22, on(BLOOD, 1.8), 0.08, 4, 4), *[F.line([(a, -3.6), (a, -4.6)], 0.10, on(hx(0x2a0a10), 1.6), 0.05, 3, 3) for a in (-0.2, 0, 0.2)])
    q.add(gem((7.4, 0, 8.3), (1, 0, 0.5), 1.3, 1.9, on(LITB, 0), 2.6, BONEC))
    if r == 0:  # a crown of bone, a skull at its front
        H = On(h, mid=(-1.0, 0)); n = 9
        for i in range(n): a = 0.62 + i / (n - 1) * (tau - 1.24); p, o = H.at(a, 5.4, 0.1); d = unit(o * (1, 1, 0)); l = 7.6 - 1.6 * (i % 2); q.add(claw([p - d * 0.5, p + d * 1.4 + (0, 0, l * 0.5), p + d * 0.7 + (0, 0, l)], 1.25, BONEC if i % 2 == 0 else BONEDK.mix(BONEC, 0.5), n=7, steps=6))
        q.add(tube([H.at(a, 5.0, 0.35)[0] for a in ang(R(26, 13))], 0.75, on(BONEDK, 0.8), 6, closed=True))
    else:
        for s in (-1, 1): q.add(claw([(1.0, s * 6.4, 4.6), (0.6, s * 10.0, 6.6), (-1.8, s * 11.4, 10.8), (-5.4, s * 9.6, 14.6)] if r == 1 else [(1.4, s * 5.8, 6.0), (-0.6, s * 8.2, 9.0), (-5.2, s * 9.0, 11.6), (-10.6, s * 8.4, 11.8)], 1.75, BONEC if r == 1 else RED, n=9, steps=10)); q.add(*[hoop((0.9 - 0.2 * i, s * (7.2 + 0.9 * i), (5.0 if r == 1 else 7.2) + (0.5 + 0.3 * (r == 2)) * i), (0, s, 0.5), 1.6 - 0.12 * i, 0.22, on(BONEDK if r == 1 else DEEP, 0.6), 9, 4) for i in range(3)])
    return q.move(0.8, 0, 40.4), c.move(0.8, 0, 40.4)


def pad(r):
    q, c = Part(), Part(); at = (0, 10.9 * WD[r], 32.6)
    if r == 0:
        q.add(shell(6.0, 5.2, 4.2, IRON, IRONLT, 0, 0, -0.1, 20, 2.4), skull(BONESH, hx(0x2a0a10), LITB, 0.4, 0.76, 0.12).turn('y', -0.25).turn('z', 1.0).move(0.4, 2.0, 4.4)); c.add(tube(oval(0, 0, -0.7, 6.3, 5.5, sides(22, 12), 2.4), 0.48, on(TRIM, 0.6), 5, closed=True)); q.add(*[claw([(x, 0.4, 3.0), (x * 1.5, 0.6, 5.6), (x * 1.7, 1.6, 8.0)], 1.1, BONEC, n=7, steps=6) for x in (-3.8, 3.8)])
    elif r == 1: q.add(shell(4.7, 4.1, 3.5, WHITE, BLOOD, 0, 0, -0.1, 18, 2.2)); c.add(cross(1.8, 0.4, on(TRIM, 1.6), 0.34).aim((0, 1.4, 3.75), (0, 0.36, 0.93), (1, 0, 0)))
    else: q.add(shell(4.7, 4.1, 3.4, DEEP, IRONLT, 0, 0, -0.1, 18, 2.2), *[claw([(2.4 - 2.2 * i, 0.6, 2.4), (1.2 - 2.6 * i, 2.0, 4.8), (-1.6 - 3.0 * i, 3.6, 7.0 - 0.8 * i)], 1.2, on(BLOOD, 0.9), n=6, steps=6) for i in range(3)]); c.add(tube(oval(0, 0, -0.6, 4.95, 4.35, sides(20, 12), 2.2), 0.38, on(TRIM, 0.6), 5, closed=True))
    a = (0.34, 0.36, 0.42)[r]; return q.turn('x', -a).move(*at), c.turn('x', -a).move(*at)


def limbs():
    a = robe_arm(BLACK, DEEP, LIN, IRON, 5.2, tear=0.9, seed=4.0, cord=RED, teeth=5); a.add(*[lathe([(x - 0.9, 2.3), (x - 0.8, 2.85), (x + 0.6, 2.75), (x + 1.0, 2.3)], on(IRONLT if i % 2 else IRON, 0.3), 12, False, False) for i, x in enumerate((17.6, 19.4, 21.2, 22.8))], *[claw([(x, 0, 2.6), (x - 0.8, 0, 4.0), (x - 2.2, 0, 4.8)], 0.6, on(BONEC, 0.6), n=5, steps=4) for x in (19.4, 21.8)])
    sh = lathe([(-1.8, 2.6), (2.0, 3.0), (5.0, 2.9), (8.6, 2.6)], BLACK, 11); f = shoe(BLACK, LIN); f.add(box((5.4, 0, -1.3), (1.6, 1.9, 0.9), on(IRON, 0.8), 0.6)); return dict(arm=(a, bent()), fist=fist(IRON, IRONLT, IRONLT, BONEC), thigh=sh.copy(), shin=sh, foot=f)


def parts():
    b, T = body(); d = dict(body=(b, up_from()), **limbs())
    for r in range(3):
        g, c = gear(r, T.part); h, hc = head(r); p, pc = pad(r); around = b.copy().scale(1, WD[r], 1); s, sc = robes(r)
        d['gear%d' % r] = (g, up_from(), around); d['trim%d' % r] = (c, up_from(), around); d['head%d' % r] = h; d['headT%d' % r] = (hc, None, h); d['pad%d' % r] = p; d['padT%d' % r] = (pc, None, p); d['skirt%d' % r] = (s, hang(20.0, 2.6)); d['skirtT%d' % r] = (sc, hang(20.0, 2.6))
    return d

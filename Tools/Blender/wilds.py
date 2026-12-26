"""The strange and the small that abilities call, in Blender: `Tools/Blender/build.sh wilds [Hydra Phoenix ...]` writes Assets/Resources/Models/<Name>.bytes;
posed by Game/Views/Models/AbilityWilds.cs. Sizes are the looks' own units, so reach and tells stay."""
from herd import *


# --- The Hydra ------------------------------------------------------------------------------------------------------------

def hydra():
    """Its coils on the ground, a neck 62 long straight along x, a head looking along x with the neck's end at 0."""
    dk = look('HydraDark', 0.45); md = look('HydraMid', 0.45); lt = look('HydraLight', 0.4); ey = look('HydraEye'); bel = lt.mix(CREAM, 0.45, gloss=0.35); tooth = CREAM
    body = Part()
    for i, (r, z, w, a0) in enumerate(((20.5, 6.6, 7.4, 0.3), (15.0, 15.0, 6.4, 2.2), (9.0, 21.0, 5.0, 4.4))):  # three coils, one on the other, each a snake's round back with its scales
        n = R(34, 10); P = np.array([(r * math.cos(a0 + tau * k / n), r * math.sin(a0 + tau * k / n), z + 0.9 * math.sin(a0 + tau * k / n * 2)) for k in range(n)]); c = md.but(); c.ramp = lambda x, y, z_, z0=z, w0=w: tuple(np.array(dk.rgb) + (np.array(md.rgb) - np.array(dk.rgb)) * ss(-0.7, 0.8, (z_ - z0) / w0)); body.add(tube(P, w, c, 12, closed=True, up=(0, 0, 1)))
        if fine():
            m = 22 if best() else 12
            for k in range(m): a = a0 + tau * (k + 0.5) / m; u = np.array([math.cos(a), math.sin(a), 0]); body.add(claw([u * r + np.array([0, 0, z + w * 0.8]), u * (r - 0.6) + np.array([0, 0, z + w * 1.1]) + np.array([-u[1], u[0], 0]) * 1.8, u * (r - 1) + np.array([0, 0, z + w * 1.25]) + np.array([-u[1], u[0], 0]) * 3.8], w * 0.24, lt, n=5, steps=4))
            if best():
                for row, (t, k0) in enumerate(((0.75, 0), (1.35, 0.5))):
                    for k in range(m): a = a0 + tau * (k + k0) / m; u = np.array([math.cos(a), math.sin(a), 0]); d = u * math.sin(t) + np.array([0, 0, math.cos(t)]); body.add(ball((0, 0, 0), (r * tau / m * 0.44, w * 0.34, 0.8), on(md.mix(lt, 0.35 - 0.2 * row), 0.2), 7, 4).aim(u * r + np.array([0, 0, z]) + d * w * 0.96, (-u[1], u[0], 0), d))
    tl = smooth_path([(20.5 * math.cos(0.3), 20.5 * math.sin(0.3), 5), (24, -6, 4), (30, -16, 3), (28, -26, 2.4), (20, -30, 2.0)], R(13, 5)); body.add(tube(tl, np.linspace(6.6, 0.4, len(tl)), md, 9, up=(0, 0, 1)))
    N = Trunk([(-2, 0, 0), (4, 0, 0), (18, 0, 0), (40, 0, 0), (56, 0, 0), (62, 0, 0)], (8.0, 7.8, 6.8, 5.4, 4.6, 4.4), (8.0, 7.6, 6.6, 5.2, 4.4, 4.2)); nc = N.coat(md, bel, dk, (-0.75, -0.45), (0.35, 0.9)); neck = N.body(nc, 14, 22)
    for i in range(16 if best() else 9 if fine() else 0):
        u = 0.05 + 0.88 * i / (15 if best() else 8); p, d = N.at(u, 0, -0.4); h = 5.4 - 2.6 * u; neck.add(claw([p, p + np.array([-1.2, 0, h * 0.6]), p + np.array([-3.4, 0, h])], 1.6 - 0.7 * u, lt, n=5, steps=4))
        if best(): neck.add(tube([N.at(u, pi + a, 0.12)[0] for a in np.linspace(-0.62, 0.62, 7)], 0.34, on(darker(bel, 0.35), 0.4), 4), *[ball((0, 0, 0), (1.9, 1.25, 0.6), on(md.mix(lt, 0.30), 0.2), 6, 4).aim(*[N.at(u + 0.02, s * 1.25, -0.1)[k] if k == 0 else (1, 0, 0) for k in (0, 1)], N.at(u + 0.02, s * 1.25)[1]) for s in (-1, 1)])
    h = Trunk([(21, 0, 1.4), (18.4, 0, 2.2), (12, 0, 3.0), (6, 0, 4.0), (0, 0, 2.6), (-3, 0, 1.4)], (2.4, 4.0, 4.6, 7.6, 6.6, 4), (1.3, 2.5, 3.0, 4.6, 5.0, 4)); hc = h.coat(md, bel, dk, (-0.9, -0.5), (0.3, 0.9)); head = h.body(hc, 16, 12); head.add(ball((12.5, 0, 0.6), (6.6, 3.4, 0.9), on(MAW, 0.2), 10, 5))
    for s in (-1, 1):
        p, d = h.at(0.52, s * 0.86); head.add(lamp(p, (1.0, 1.7, 1.3), ey, d + np.array([0.5, 0, 0]), BLACK, BLACK if best() else None, tilt=-0.4 * s), tube([p + np.array([2.8, -s * 1.0, 0.4]), p + np.array([0.2, s * 0.2, 1.9]), p + np.array([-3.0, s * 0.8, 1.8])], [0.4, 0.95, 0.4], dk.but(bias=0.5), 6))
        head.add(horn([(-1, s * 3.6, 6.2), (-5, s * 5.6, 9.4), (-10, s * 6.6, 11), (-15, s * 5.6, 14.4)], 1.7, lt, CREAM, 8, 9), horn([(0, s * 6.0, 2.4), (-4, s * 9.4, 2.6), (-9, s * 11, 4.4)], 1.4, lt, CREAM, 7, 7))
        if fine(): head.add(claw([(18.6, s * 2.8, 0.8), (19.0, s * 3.0, -2.2), (18.0, s * 2.8, -5.0)], 0.95, tooth, n=6, steps=5), teeth([(16.4, s * 3.4, 0.7), (8, s * 4.6, 0.8)], 1.9, tooth, 5, 0.5, (0, 0, -1)), ball((20.6, s * 1.1, 2.6), (0.6, 0.45, 0.4), on(BLACK, 0.5), 5, 4))
        if best(): head.add(web([[(-1, s * 5.4, 3.4), (-3, s * 6.4, 5.4), (-5, s * 6.0, 8.0)], [(-6, s * 8.6, 3.0), (-8, s * 7.6, 5.6), (-10, s * 6.4, 9.6)], [(-9, s * 10.6, 4.0), (-11, s * 8.6, 7.6), (-13.6, s * 6.0, 12.6)]], lt.mix(ey, 0.2), 0.3))
    if fine(): head.add(*[claw([h.at(u, 0, -0.3)[0], h.at(u, 0, 1.6)[0] + np.array([-1.4, 0, 0.4]), h.at(u, 0, 2.6)[0] + np.array([-3.2, 0, 0.8])], 1.0, lt, n=5, steps=4) for u in (0.45, 0.6, 0.75)])
    j = Trunk([(16.4, 0, -0.6), (13, 0, -1.4), (7, 0, -1.6), (0, 0, -0.6), (-3, 0, 0)], (1.8, 3.4, 4.6, 5.4, 3), (0.9, 1.4, 1.8, 2.4, 2)); jaw = j.body(j.coat(md, bel, MAW, (-0.6, 0.0), (0.2, 0.55)), 12, 8)
    for s in (-1, 1): jaw.add(claw([(14.6, s * 1.9, 0.2), (15.0, s * 2.2, 2.4), (14.4, s * 2.0, 4.6)], 0.8, tooth, n=6, steps=5), teeth([(12.6, s * 2.9, 0.0), (6, s * 4.0, 0.0)], 1.7, tooth, 4, 0.45)) if fine() else None
    if fine(): jaw.add(tube([(2, 0, 0.3), (9, 0, 0.9), (14, 0, 1.4), (17.6, 1.4, 2.4)], [1.2, 0.9, 0.5, 0.12], on(PINK, 0.4), 6, flat=0.4), tube([(14, 0, 1.4), (17.8, -1.4, 1.8)], [0.45, 0.1], on(PINK, 0.4), 5))
    return dict(body=body, neck=neck, head=head, jaw=jaw)


# --- The Octopus ----------------------------------------------------------------------------------------------------------

def octopus():
    """Its middle at 0; an arm 40 long along x, its suckers on -z."""
    b_ = look('OctoBody', 0.65); arm = look('OctoArm', 0.6); pale = look('OctoPale', 0.6); suck = look('OctoSucker', 0.5); teal = look('OctoTeal'); ink = Mat(0.14, 0.07, 0.23, 0.9)
    lean = lambda q: q.turn('y', -0.42).move(-4.5, 0, 11); c = arm.but(); c.ramp = lambda x, y, z: tuple(np.array(b_.rgb) + (np.array(arm.mix(pale, 0.55).rgb) - np.array(b_.rgb)) * ss(-12, 17, z)); body = lean(ball((0, 0, 0), (14.4, 14.8, 18.6), c, 26, 17).warp(lambda x, y, z: (x * (1 - 0.10 * ss(4, -16, z)), y * (1 - 0.06 * ss(4, -16, z)), z)))
    body.add(ball((1.6, 0, -2.4), (13.0, 13.8, 9.0), b_, 22, 9), ball((0.6, 0, -7.4), (14.0, 15.0, 4.6), b_, 22, 7)); t = body.tree()
    if fine():
        for k in range(17 if best() else 9): a, e = -2.4 + 4.8 * rnd(k, 2), 0.35 + 0.95 * rnd(k, 5); o = np.array([math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), math.sin(e)]); p, d = touch(t, np.array([-4, 0, 13]) + o * 60, (-4, 0, 13)); r = 1.0 + 1.5 * rnd(k, 9); body.add(ball((0, 0, 0), (r, r * 0.86, r * 0.42), on(b_ if k % 3 else pale, 0.3), 9, 5).aim(p, (1, 0.2, 0.1), d))
    for s in (-1, 1):
        body.add(ball((9.8, s * 7.0, 3.0), (4.6, 5.0, 5.6), arm, 13, 8), ball((11.6, s * 7.0, 3.2), (4.0, 4.3, 4.8), Mat(0.98, 0.97, 1.0, 0.9), 14, 9), ball((14.6, s * 6.6, 3.0), (1.5, 2.6, 3.2), ink.but(bias=0.6), 11, 7)); body.add(ball((15.8, s * 6.0 + 0.8, 4.6), (0.6, 0.9, 1.0), on(WHITE, 1.4), 7, 5), hoop((14.0, s * 6.7, 3.0), (1, 0, 0), 2.7, 0.4, on(teal, 0.9), 14, 4)) if fine() else None
        body.add(tube([(14.6, s * 3.4, 6.4), (13.6, s * 7.2, 8.4), (10.6, s * 11.0, 7.4)], [0.8, 1.5, 0.8], b_.but(bias=0.3), 7))
    if fine(): body.add(horn([(11, 0, -8), (15, 0, -9), (18, 0, -7.4)], 2.6, arm, pale, 9, 6), ball((18, 0, -7.4), (0.8, 1.5, 1.5), on(ink, 0.3), 8, 5))
    L = 40.0; X = np.linspace(-3, L, R(30, 9)); r = np.interp(X / L, [0, 0.5, 0.85, 1], [4.4, 2.7, 1.4, 0.45]); ac = arm.but(); ac.ramp = lambda x, y, z: tuple(np.array(pale.rgb) + (np.array(arm.rgb) - np.array(pale.rgb)) * ss(-0.75, -0.1, z / np.interp(x / L, [0, 0.5, 1], [4.4, 2.7, 0.5]))); tent = tube([(x, 0, 0) for x in X], r, ac, 10, least=5)
    n = 15 if best() else 8 if fine() else 0
    for i in range(n):
        u = 0.06 + 0.88 * i / max(1, n - 1); k = np.interp(u, [0, 0.5, 0.85, 1], [4.4, 2.7, 1.4, 0.45]); q = k * 0.34
        for s in (-1, 1): d = unit([0, s * 0.55, -1]); tent.add(lathe([(-0.2, q), (q * 0.7, q * 1.15), (q * 0.55, q * 0.6), (q * 0.2, 0.02)], on(suck, 0.2), 8, False, False).aim((u * L, d[1] * k * 0.94, d[2] * k * 0.94), d, (1, 0, 0)))
    if best(): tent.add(*[ball((u * L, 0, np.interp(u, [0, 0.5, 0.85, 1], [4.4, 2.7, 1.4, 0.45]) * 0.86), (1.5 * (1.1 - u), 1.2 * (1.1 - u), 0.6), on(b_, 0.3), 7, 4) for u in np.linspace(0.12, 0.8, 8)])
    return dict(body=body, tent=tent)


# --- The Phoenix ----------------------------------------------------------------------------------------------------------

def feather(l, w, m, tip, core=None, curl=0.0, t=0.35):
    """One along x, flat, its quill down the middle; `curl` how far its tip lifts."""
    U = np.linspace(0, 1, R(8, 4)); wd = np.interp(U, [0, 0.12, 0.45, 0.8, 1], [0.3, 0.85, 1.25, 0.92, 0.02]) * w; c = m.but(); c.ramp = lambda x, y, z: tuple(np.array(m.rgb) + (np.array(tip.rgb) - np.array(m.rgb)) * ss(0.35 * l, 0.95 * l, x)); G = [[(l * u, y * k, curl * l * u * u - 0.22 * abs(y) * k) for y in (1, 0, -1)] for u, k in zip(U, wd)]; q = surf(G, c, t, c, False, (l / 2, 0, -40), walls='tbs')
    if best() and core is not None: q.add(tube([(l * u, 0, curl * l * u * u + 0.1) for u in U[:-1]], np.linspace(0.16, 0.05, len(U) - 1) * w * 0.8, on(core, 0.8), 4))
    return q


def phoenix():
    """In the air, its middle at 0; a wing 40 out along x, y ahead; a tail plume 46 along x."""
    go = Mat(1.0, 0.80, 0.34, 0.45); og = look('PhxOrange', 0.4); rd = look('PhxRed', 0.4); co = look('PhxCore', 0.4); emb = shine(co, 1, 1.4)
    b = Trunk([(9, 0, 3.6), (5, 0, 1.6), (0, 0, 0), (-6, 0, -0.8), (-11, 0, -0.8), (-14, 0, -0.6)], (3.4, 5.8, 6.4, 5.6, 3.4, 0.8), (3.6, 6.0, 6.2, 5.0, 3.0, 0.8)); c = b.coat(og, go, rd, (-0.9, 0.1), (0.35, 0.95)); body = b.body(c, 18, 12)
    if not far(): body.add(b.fur((0.10, 0.24, 0.38, 0.52, 0.66, 0.80) if best() else (0.15, 0.4, 0.65), 4.8, c, 12, 3, 0.35, 0.18))
    n = Trunk([(3, 0, 0.6), (8.6, 0, 4.4), (12.2, 0, 9.2), (14, 0, 11.4)], (5.0, 4.4, 3.1, 2.7), (5.2, 4.8, 3.2, 2.7)); nc = n.coat(go, co, og); body.add(n.body(nc, 13, 8))
    if fine(): body.add(n.fur((0.75, 0.5, 0.25), 3.8, nc, 10, 9, 0.35, 0.24))
    h = Trunk([(19.6, 0, 10.6), (17.6, 0, 11.4), (14.6, 0, 12.4), (11.4, 0, 12.2), (10, 0, 11.8)], (1.4, 2.8, 3.8, 3.0, 1.2), (1.3, 2.6, 3.5, 2.9, 1.2)); body.add(h.body(h.coat(go, co, og, high=(0.3, 1.0)), 14, 9), horn([(18.6, 0, 11.4), (21.6, 0, 11.4), (24.2, 0, 10.0), (24.8, 0, 7.8)], 1.75, rd.mix(BLACK, 0.35, gloss=0.8), BLACK, 8, 8), claw([(18.8, 0, 9.8), (21, 0, 9.2), (22.6, 0, 8.4)], 1.1, rd.mix(BLACK, 0.45, gloss=0.8), n=7, steps=5))
    for s in (-1, 1): p, d = h.at(0.38, s * 0.95); body.add(lamp(p, (0.5, 0.95, 0.85), co, d + np.array([0.5, 0, 0]), rd.mix(BLACK, 0.5), BLACK if best() else None, tilt=-0.3 * s))
    for i, (y, l, a) in enumerate(((0, 13, 0.75), (1.5, 10.5, 0.62), (-1.5, 10.5, 0.62), (2.6, 8, 0.4), (-2.6, 8, 0.4))[:5 if fine() else 3]): body.add(feather(l, 1.5, go, rd, co, 0.25).turn('y', -(pi - a - 0.35)).turn('z', -y * 0.12).move(12.4, y * 0.6, 14.6))
    for s in (-1, 1): body.add(*[claw([(-7, s * 2.2, -4.6), (-10 - i, s * (2.4 + 0.5 * i), -7), (-11.6 - i, s * (2.4 + 0.7 * i), -8.4)], 0.6, rd.mix(BLACK, 0.4), n=5, steps=5) for i in (-1, 0, 1)]) if fine() else None
    # the wing: its bones, then three rows of feathers fanned back from them, the longest at the hand
    L = 40.0; el, wr = np.array([0.20 * L, 0.10 * L, 0]), np.array([0.42 * L, 0.06 * L, 0]); A = Part().add(tube([(0, 0, 0), el * 0.55 + (0, 0.6, 0), el, (el + wr) / 2 + (0, 0.2, 0), wr], np.array([2.6, 2.4, 2.0, 1.9, 1.7]), go, 8, up=(0, 0, 1))); B = Part().add(tube([(0, 0, 0), (0.22 * L, -0.02 * L, 0), (0.44 * L, -0.08 * L, 0)], [1.7, 1.2, 0.4], go, 7, up=(0, 0, 1)))
    def fan(q, p0, p1, a0, a1, l0, l1, k, w, m1, m2, z, sd):
        k = R(k, 3)
        for i in range(k): u = (i + 0.5) / k; p = np.asarray(p0, float) + (np.asarray(p1, float) - np.asarray(p0, float)) * u; a = a0 + (a1 - a0) * u; q.add(feather(l0 + (l1 - l0) * u, w * (1.0 if best() else 1.5), m1, m2, m1.mix(m2, 0.6), 0.05).turn('x', 0.05 * (i % 2)).turn('z', a).move(p[0], p[1], z + 0.03 * i))
    if far(): A.add(web([[(0, 0, 0), (0, -13, 0)], [tuple(el), (el[0], -17, 0)], [tuple(wr), (wr[0], -21, 0)]], og, 0.4)); B.add(web([[(0, 0, 0), (0, -21, 0)], [(0.2 * L, -1, 0), (0.42 * L, -20, 0)], [(0.44 * L, -3, 0), (0.62 * L, -8, 0)]], rd, 0.4))
    else:
        fan(A, (0, -0.4, 0), wr - (0, 1, 0), -1.75, -1.50, 14, 21, 7, 2.6, og, rd, -0.9, 1); fan(A, (0, 0, 0), wr, -1.80, -1.50, 9.5, 13.5, 7, 2.2, go, og, 0.1, 1); fan(A, (0, 0.6, 0), wr + (0, 0.6, 0), -1.85, -1.50, 5.5, 7.5, 7, 1.9, lighter(go, 0.25), go, 1.0, 1)
        fan(B, (0, -0.8, 0), (0.44 * L, -3.0, 0), -1.50, -0.28, 21, 19, 9, 2.7, og, rd, -0.9, 1); fan(B, (0, 0, 0), (0.42 * L, -2.6, 0), -1.50, -0.42, 13.5, 11, 8, 2.2, go, og, 0.1, 1); fan(B, (0, 0.6, 0), (0.38 * L, -1.6, 0), -1.50, -0.55, 7.5, 5.5, 7, 1.8, lighter(go, 0.25), go, 1.0, 1)
    P = Part().add(tube([(x, 0, 0) for x in np.linspace(0, 40, R(9, 4))], np.linspace(1.3, 0.35, R(9, 4)), go, 6)); k = R(13, 5)
    for i in range(k):
        x = 2 + 34 * i / (k - 1); l = 7.6 + 2.6 * math.sin(pi * i / (k - 1)); m1, m2 = go.mix(og, i / (k - 1)), og.mix(rd, 0.3 + 0.7 * i / (k - 1)); P.add(*[feather(l, 1.5, m1, m2, None, 0.0).turn('z', s * 0.42).move(x, s * 0.4, 0) for s in (-1, 1)])
    P.add(feather(13, 4.2, rd, go, co, 0.0).move(36, 0, 0.4), ball((42.6, 0, 0.7), (2.7, 2.2, 0.7), shine(go, 1, 0.8), 10, 5), ball((42.6, 0, 1.0), (1.4, 1.1, 0.7), shine(rd, 1, 1.4), 8, 5))
    return dict(body=body, wingA=A, wingB=B, plume=P)


# --- The Sleepy Cat -------------------------------------------------------------------------------------------------------

def catparts(shut=False):
    fur = look('CatFur', 0.06); dk = look('CatFurDark', 0.06); bel = look('CatBelly', 0.06); gold = look('CatGold'); ink = look('CatInk', 0.8); pk = look('CatPink', 0.35)
    h = Trunk([(9.6, 0, -3.2), (8.4, 0, -2.4), (4.8, 0, -0.4), (0, 0, 0.4), (-5, 0, 0), (-8.0, 0, -0.6)], (3.0, 6.4, 9.6, 10.2, 8.2, 3), (2.4, 5.0, 7.4, 8.4, 7.2, 3)); hc = h.coat(fur, bel, None, (-0.6, -0.1)); r0 = hc.ramp; hc.ramp = lambda x, y, z: tuple(np.array(r0(x, y, z)) + (np.array(bel.rgb) - np.array(r0(x, y, z))) * ss(7.2, 9.4, x)); head = h.body(hc, 20, 13); t = head.tree()
    if not far(): head.add(h.fur((0.84,), 5.0, hc, 14, 5, 0.4, 0.4))
    head.add(ball((11.0, 0, -1.9), (0.9, 1.4, 0.9), pk, 9, 5))
    for s in (-1, 1):
        head.add(ear((0.6, s * 5.8, 5.0), (-0.6, s * 9.0, 15.0), 5.0, 1.3, fur, pk, 0.35, (1, 0.35 * s, 0.1)))
        if shut: mark(head, t, [(8.6, s * 2.6, 1.0), (7.8, s * 4.6, -0.6), (6.0, s * 6.8, 0.8)], ink, 0.6, (70, s * 24, 6), 1.6, 9)
        else: p, d = touch(t, (60, s * 14, 6), (5.6, s * 4.9, 1.4)); head.add(lamp(p - np.asarray(d) * 0.2, (0.8, 2.3, 2.4), gold, d + np.array([0.7, 0, 0]), ink, ink))
        if fine(): head.add(ball((9.6, s * 1.9, -3.6), (1.9, 2.1, 1.6), bel, 10, 6), *[tube([(10.6, s * 3.0, -3.4), (10.0, s * 9, -3.0 + k * 1.6), (7.6, s * 15, -3.4 + k * 3.2)], [0.16, 0.13, 0.05], on(WHITE, 0.4), 3) for k in (-0.4, 0.5, 1.2)])
        if best(): head.add(*[lace(t, [(3.4 - k * 2.6, s * (1.0 + k * 2.6), 20), (0.2 - k * 2.4, s * (1.4 + k * 3.0), 20)], dk, 0.6, (2 - k * 2.4, s * (2 + k * 5), 80), 6, 0.8) for k in (0,)])
    if fine(): P = np.array([h.at(0.42 + 0.075 * math.cos(a), 0.24 * math.sin(a), 0.25)[0] for a in np.linspace(0.75, tau - 0.75, R(13, 6))]); head.add(tube(P, 0.85 * np.sin(np.linspace(0.12, pi - 0.12, len(P))) + 0.08, on(gold.but(gloss=0.8), 1.2), 5, up=(0.4, 0, 1), flat=0.5))  # a moon on its brow
    return fur, dk, bel, gold, ink, pk, head


def cat():
    fur, dk, bel, gold, ink, pk, head = catparts(); b = Trunk([(16, 0, 19), (11, 0, 18.6), (2, 0, 18), (-8, 0, 18.8), (-15, 0, 19.4), (-19, 0, 19.6)], (4.4, 7.2, 7.6, 8.0, 6.4, 1.6), (5.4, 8.8, 8.2, 9.0, 7.2, 1.8)); c = b.coat(fur, bel, dk.mix(fur, 0.4), (-0.95, -0.35), (0.55, 1.0)); r1 = c.ramp; c.ramp = lambda x, y, z: tuple(np.array(r1(x, y, z)) + (np.array(dk.rgb) - np.array(r1(x, y, z))) * 0.9 * ss(0.15, 0.6, math.cos((x - 1) * tau / 7.6)) * ss(-0.1, 0.6, b.rel(x, z)) * ss(17, 11, x)); body = b.body(c, 20, 13 if not best() else 25)
    if not far(): body.add(b.fur((0.06, 0.20, 0.36, 0.52, 0.68, 0.84) if best() else (0.1, 0.4, 0.7), 4.6, c, 14, 3, 0.4, 0.18), b.fur((0.0,), 6.6, bel, 11, 9, 0.4, 0.42))
    jaw = ball((6.8, 0, -5.8), (3.4, 3.0, 1.4), bel, 10, 6).add(ball((7.0, 0, -5.2), (2.8, 2.2, 0.9), on(MAW, 0.3), 9, 5), ball((7.6, 0, -4.8), (1.9, 1.3, 0.6), on(pk, 0.6), 8, 4))
    t = Trunk([(0, 0, 0), (6, 0, 0), (14, 0, 0), (22, 0, 0), (28, 0, 0)], (2.4, 3.4, 4.0, 3.4, 0.8), (2.4, 3.4, 4.0, 3.4, 0.8)); tc = fur.but(); tc.ramp = lambda x, y, z: tuple(np.array(fur.rgb) + (np.array(dk.rgb) - np.array(fur.rgb)) * (ss(0.1, 0.5, math.sin(x * 0.75)) * 0.7 if x < 19 else 1)); tail = t.body(tc, 11, 13)
    if not far(): tail.add(t.fur((0.12, 0.3, 0.48, 0.66, 0.84) if best() else (0.2, 0.5, 0.8), 5.0, tc, 9, 5, 0.4, 0.26))
    fu = limb([(-3.4, 0, 1.6, 2.4), (0, 0, 3.0, 3.8), (4.4, 0, 2.5, 2.8), (8.0, 0, 2.2)], fur, 10, 6); fl = limb([(-0.6, 0, 2.1), (2, 0, 2.3), (6, 0, 2.0), (8.4, 0, 2.1)], fur.mix(dk, 0.35), 9, 6); hu = limb([(-3.6, 0, 2, 3), (0, 0, 3.6, 5.0), (4.4, 0, 3.0, 3.6), (8.0, 0, 2.2, 2.4)], fur, 10, 6)
    pw = paw(4.0, 2.6, 2.7, bel, None, 4)
    return dict(body=body, head=head, jaw=jaw, tail=tail, foreU=fu, foreL=fl, hindU=hu, hindL=fl.copy(), paw=pw)


def catnap():
    """Curled up asleep, its face to +y and +x, its tail round its front."""
    fur, dk, bel, gold, ink, pk, head = catparts(True)
    c = fur.but(); c.ramp = lambda x, y, z: tuple(np.array(fur.rgb) + (np.array(dk.rgb) - np.array(fur.rgb)) * ss(10, 20, z) * (0.35 + 0.55 * ss(0.1, 0.6, math.cos(x * tau / 9)))); body = Part().add(ball((-3, -1, 9), (22, 17, 14.6), c, 24, 15), ball((-13, 6, 8.4), (11, 10.4, 10.2), c, 16, 9), ball((12, -3, 8), (10.5, 12, 9.6), c, 16, 9)).warp(lambda x, y, z: (x, y, max(0.3, z)))
    if not far():
        a = mane((22.4, 17.4, 15.0), [c] * (8 if best() else 4), 15, 4.6 if best() else 6.0, 0.45, 2.75, (-3, -1, 9), 3, lift=0.10, wild=0.3, dim=0.0); b = mane((11.4, 10.8, 10.6), [c] * (4 if best() else 2), 11, 3.8 if best() else 5.0, 0.7, 2.4, (0, 0, 0), 9, lift=0.10, wild=0.3, dim=0.0).turn('z', 0.9).move(-13, 6, 8.4); body.add(a, b); body.drop(lambda q: q[2] < 0.0)
    t = [(-14, 15, 6), (-6, 21, 4.6), (6, 23, 4), (17, 20, 3.8), (24, 13, 3.6)]; T = smooth_path(t, R(17, 7)); r = np.interp(np.linspace(0, 1, len(T)), [0, 0.3, 0.75, 1], [4.4, 4.6, 4.0, 0.8]); tc = fur.but(); tc.ramp = lambda x, y, z: tuple(np.array(fur.rgb) + (np.array(dk.rgb) - np.array(fur.rgb)) * ss(8, 18, x)); body.add(tube(T, r, tc, 11, up=(0, 0, 1)))
    body.add(*[ball(p, (4.6, 3.4, 2.6), bel, 11, 6).turn('z', 0) for p in ((15, 15, 2.8), (22, 9, 2.8))])
    return dict(body=body, head=head)


# --- The rodents ----------------------------------------------------------------------------------------------------------

def rodent(kind):
    f = ((0.72, 0.70, 0.77), (0.54, 0.43, 0.35), (1.0, 0.76, 0.32))[kind]; e = ((0.91, 0.66, 0.72), (0.83, 0.60, 0.60), (0.94, 0.63, 0.38))[kind]; l, w = ((9.5, 4.2), (13, 4.8), (9.6, 5.8))[kind]
    fur = Mat(*f, 0.08); pk = Mat(*e, 0.2); bel = lighter(fur, 0.55)
    def groups():
        b = Trunk([(l * 1.42, 0, w * 0.70), (l * 1.22, 0, w * 0.82), (l * 0.82, 0, w * 1.02), (l * 0.25, 0, w * 1.02), (-l * 0.40, 0, w * 1.08), (-l * 0.92, 0, w * 0.85), (-l * 1.05, 0, w * 0.75)], (w * 0.16, w * 0.42, w * 0.72, w * 0.80, w, w * 0.66, w * 0.15), (w * 0.15, w * 0.40, w * 0.70, w * 0.82, w * 0.98, w * 0.66, w * 0.15)); c = b.coat(fur, bel, darker(fur, 0.25), (-0.7, -0.1), (0.5, 1.0)); q = b.body(c, 13, 11)
        if best(): q.add(b.fur((0.42, 0.58, 0.74, 0.88), l * 0.26, c, 9, 3, 0.4, 0.18))
        q.add(ball((l * 1.44, 0, w * 0.74), w * 0.15, pk, 7, 4))
        for s in (-1, 1):
            r = w * (0.46, 0.40, 0.28)[kind]; q.add(ball((0, 0, 0), (r * 0.30, r, r), fur, 9, 6).add(ball((r * 0.22, 0, 0), (r * 0.16, r * 0.72, r * 0.72), on(pk, 0.4), 8, 5)).turn('z', s * 0.5).move(l * 0.80, s * w * 0.62, w * 1.72)); p, d = b.at(0.17, s * 0.85); q.add(ball(p, w * 0.15, BLACK, 7, 5))
            if best(): q.add(ball(p + np.array([0.1, s * 0.06, 0.12]) * w * 0.9, w * 0.05, on(WHITE, 1), 4, 3), *[tube([(l * 1.32, s * w * 0.2, w * 0.7), (l * 1.28, s * w * 0.9, w * (0.8 + 0.4 * k))], [0.10, 0.04], on(WHITE, 0.3), 3) for k in (-0.4, 0.6)], claw([(l * 1.36, s * 0.25, w * 0.52), (l * 1.38, s * 0.25, w * 0.26)], 0.24, CREAM, n=4, steps=3))
        leg_ = tube([(-w * 0.1, 0, 0), (w * 0.35, 0, 0.1), (w * 0.7, 0, 0)], [w * 0.26, w * 0.20, w * 0.13], fur.mix(pk, 0.4), 6).add(ball((w * 0.78, 0, w * 0.14), (w * 0.12, w * 0.14, w * 0.26), pk, 6, 4)); g = dict(body=q, leg=leg_)
        if kind < 2: g['tail'] = tube([(x, 0, 0) for x in np.linspace(0, l * 1.7, R(9, 4))], np.linspace(w * 0.17, w * 0.05, R(9, 4)), Mat(0.83, 0.63, 0.66, 0.3), 5)
        else: q.add(ball((-l * 1.04, 0, w * 0.95), w * 0.22, bel, 7, 5))
        return g
    return groups


def rodentportal():
    """A hoop 20 round standing across x, its middle at 0: the rim, six barrels that turn round it, the dark in it and its swirl."""
    vi = look('RmViolet', 0.7); te = look('RmTeal'); hole = Mat(0.05, 0.03, 0.10, 0.9); go = GILD; steel = Mat(0.42, 0.36, 0.55, 0.8)
    ring = hoop((0, 0, 0), (1, 0, 0), 20.5, 2.3, steel, 34, 8).add(hoop((1.7, 0, 0), (1, 0, 0), 19.4, 0.8, shine(vi, 1, 0.6), 34, 5), hoop((-0.4, 0, 0), (1, 0, 0), 22.6, 0.8, go, 34, 5))
    if fine():
        for i in range(8): a = tau * i / 8; d = np.array([0, math.cos(a), math.sin(a)]); ring.add(facet(0, 6.4, 1.9, vi.but(gloss=1.0), lighter(vi, 0.5), 5).aim(d * 21.6, d, (1, 0, 0)), lathe([(-0.6, 2.4), (0.9, 2.3), (1.2, 1.5)], go, 8).aim(d * 22.0, d, (1, 0, 0)))
    disc = lathe([(-0.6, 19.6), (-0.6, 0.02)], hole, 34, False, False).add(lathe([(-0.7, 0.02), (-0.7, 19.6)], hole, 34, False, False)); sw = Part()
    for i in range(3):
        k = (0.86, 0.62, 0.38)[i]; a0 = i * 2.1; A = np.linspace(a0, a0 + 2.6, R(12, 6)); sw.add(tube([(0.5 + 0.1 * i, math.cos(a) * 18 * k * (1 - 0.10 * j / len(A)), math.sin(a) * 18 * k * (1 - 0.10 * j / len(A))) for j, a in enumerate(A)], 1.15 * np.sin(np.linspace(0.05, pi - 0.05, len(A))) + 0.1, shine(te, 1, 0.8), 5, up=(1, 0, 0)))
    st = Part()
    for i in range(6): a = tau * i / 6; st.add(barrel(-3, 9.5, 2.1, go, math.cos(a) * 16.4, math.sin(a) * 16.4, 11, 0.62, 0.5, steel))
    st.add(hoop((5.6, 0, 0), (1, 0, 0), 16.4, 1.0, steel, 26, 5)) if fine() else None
    return dict(ring=ring, disc=disc, swirl=sw, studs=st)


# --- Honey Raid's bee -----------------------------------------------------------------------------------------------------

def honeybee():
    """72 behind its middle to 40 ahead, 17 over its own 0; a wing 50 out along x."""
    am = look('HoneyAmber', 0.35); lt = look('HoneyLight', 0.35); dk = Mat(0.17, 0.10, 0.05, 0.55); wax = look('HrWax', 0.5); deep = look('HrDeep', 0.7)
    b = Belly([(-4, 0, 18), (-16, 0, 18), (-32, 0, 16), (-48, 0, 12), (-58, 0, 8)], (15, 23.5, 25, 17, 4), (15, 22, 23.6, 16, 4)); body = stripes(b, 7, [am, dk], under=lt.mix(am, 0.4), trim=darker(am, 0.3) if best() else None, n=26, lip=1.5); body.add(sting(b, 15, 3.0, dk, 0.35, 8))
    th = Trunk([(16, 0, 19), (10, 0, 20), (0, 0, 20), (-8, 0, 19)], (13, 18, 18.6, 12), (12, 17, 17.6, 12)); fz = lt.mix(CREAM, 0.35, gloss=0.05); body.add(th.body(fz, 20, 9))
    if not far(): body.add(th.fur((0.06, 0.26, 0.46, 0.66, 0.86) if best() else (0.1, 0.5, 0.8), 9.0, fz, 15, 3, 0.4, 0.34))
    h = ball((26, 0, 17), (12, 14, 13), dk, 18, 11); ht = h.tree(); body.add(h)
    for s in (-1, 1):
        body.add(ball((29.4, s * 8.4, 19.4), (7.4, 6.8, 9.4), Mat(0.10, 0.05, 0.04, 1.0), 15, 10), feeler([(33, s * 3.4, 27), (37, s * 6, 36), (45, s * 11, 41), (53, s * 14, 38)], 1.15, dk, am)); body.add(ball((34.6, s * 10.4, 23.4), (1.6, 1.5, 2.2), on(WHITE, 1.4), 7, 5), ball((35.8, s * 7.6, 15.6), (0.8, 0.9, 1.0), on(WHITE, 1.4), 6, 4)) if fine() else None
        body.add(claw([(36, s * 2.0, 8), (41, s * 3.4, 5.4), (43, s * 0.8, 3.4)], 1.9, am, n=6, steps=5))
        for i, (hx_, kx, fx) in enumerate(((8, 15, 19), (0, 2, -2), (-8, -14, -20))): body.add(leg([(hx_, s * 12, 8), (kx, s * 25, 1), (fx + 2 * (1 - i), s * 22, -14), (fx + 4 * (1 - i), s * 21, -21)], 2.2, dk, dk, claws=BLACK, bristle=am if best() else None))
    if fine(): body.add(ball((30, 0, 27.0), (6.4, 7.4, 4.0), fz, 12, 6)); body.add(*[lathe([(0, 5.6), (1.6, 5.8), (2.0, 4.4)], on(GILD, 0.5), 14).aim((-14, s * 21.6, 24), (0, s, 0.35), (1, 0, 0)) for s in ()])
    w = wing(52, 30, dk, pane=(1.0, 0.95, 0.80), root=(1.0, 0.74, 0.26), thick=1.0, alpha=0.40); w2 = wing(36, 22, dk, pane=(1.0, 0.95, 0.80), root=(1.0, 0.74, 0.26), thick=0.8, alpha=0.40).move(-1, -9, -1.2); w.add(w2)
    # the pot slung under it: a turned clay jar, honey over its lip, in a net of rope
    clay = deep.mix(am, 0.30, gloss=0.6); pot = lathe([(-26, 9), (-24.5, 11), (-18, 15.4), (-10, 16.6), (-4, 13.4), (-1.6, 10.6), (-0.4, 12.2), (1.6, 12.4), (2.0, 10.4)], clay, 24).turn('y', UP).move(-6, 0, 0); pt = pot.tree(); pot.add(ball((-6, 0, 1.0), (10.6, 10.6, 3.0), lt.but(gloss=1.0), 18, 7))
    if fine():
        for k in range(6): a = tau * k / 6 + 0.3; l = 7 + 7 * rnd(k, 3); pot.add(tube([(-6 + 11.6 * math.cos(a), 11.6 * math.sin(a), 2.2), (-6 + 13.4 * math.cos(a), 13.4 * math.sin(a), 0.2), (-6 + (13.6 + 0.12 * l) * math.cos(a), (13.6 + 0.12 * l) * math.sin(a), -l * 0.55), (-6 + (15.0 + 0.10 * l) * math.cos(a), (15.0 + 0.10 * l) * math.sin(a), -l)], [1.5, 1.7, 1.4, 1.9], lt.but(gloss=1.0, bias=0.3), 7))
        pot.add(hoop((-6, 0, -8), (0, 0, 1), 17.0, 1.0, wax, 24, 5), hoop((-6, 0, -20), (0, 0, 1), 14.4, 1.0, wax, 22, 5))
        for k in range(6): a = tau * k / 6; pot.add(tube([(-6 + r * math.cos(a), r * math.sin(a), z) for r, z in ((14.6, -20.5), (17.2, -14), (17.2, -8), (13.6, -0.6), (9.5, 9), (5, 14))], 0.8, wax, 5))
    return dict(body=body, wingH=w, pot=pot)


# --- The Iron Armadillo's ball --------------------------------------------------------------------------------------------

def armadillo():
    """Curled up tight, 20 round its middle, rolling round y: banded shell, its head's shield and its tail tucked together at +x, a hub on each side."""
    pl = look('ArmPlate', 0.35); dk = look('ArmPlateDark', 0.3); lite = look('ArmLite', 0.5); gap = look('ArmGap').mix(look('ArmCore'), 0.6); sp = Mat(0.36, 0.90, 0.80); q = ball((0, 0, 0), 18.4, gap, 26, 16); N = 13; D = tau / 16
    def at(a, b, r): return (r * math.cos(b) * math.cos(a), r * math.sin(b), r * math.cos(b) * math.sin(a))
    for i in range(N):  # the bands, each lapping the next
        a0 = D * 1.6 + D * i; m = (pl, dk)[i % 2]; B = np.linspace(-1.02, 1.02, R(15, 6)); G = [[at(a0 + D * v, b, 18.6 + 1.9 * k) for b in B] for v, k in ((1.0, 0.10), (0.90, 1.0), (0.45, 0.86), (0.03, 0.36))]; q.add(surf(G, m, 0.9, darker(m, 0.4), False, (0, 0, 0), walls='tbs'))
        if fine():
            for j in range(9 if best() else 5): b = -0.86 + 1.72 * j / (8 if best() else 4); p = np.array(at(a0 + D * 0.62, b, 20.35)); q.add(ball((0, 0, 0), (1.75, 1.55, 0.62), on(m.mix(lite, 0.45), 0.2), 7, 4).aim(p, np.cross((0, 1, 0), p), p))
    a0 = 0.0; G = [[at(a0 + v, b * w, 20.4 + 0.5 * math.cos(v * 2)) for b in np.linspace(-1, 1, R(9, 5))] for v, w in ((-0.66, 0.22), (-0.48, 0.56), (-0.12, 0.84), (0.26, 0.92), (0.62, 0.90))]; q.add(surf(G, dk.mix(pl, 0.4), 1.4, dk, False, (0, 0, 0), walls='tbs'))  # the shield over its face
    q.add(surf([[at(v, b, 19.2) for b in np.linspace(-0.98, 0.98, R(9, 5))] for v in np.linspace(-0.72, 0.72, R(7, 4))], darker(dk, 0.42), 0.6, gap, False, (0, 0, 0), walls=''))
    for s in (-1, 1):
        q.add(ear(at(0.42, s * 0.52, 20.6), at(0.68, s * 0.84, 24.2), 2.6, 0.7, dk, PINK.mix(dk, 0.3), 0.4, at(0.42, s * 0.42, 1))); q.add(lamp(at(0.02, s * 0.40, 20.8), (0.6, 1.5, 1.0), sp, at(0.02, s * 0.40, 1), gap, None, False))
        if fine(): q.add(*[ball(at(0.36 - 0.18 * k, s * 0.12 * (1 + k % 2), 21.4), (0.8, 1.4, 1.2), on(lite.mix(pl, 0.4), 0.3), 6, 4) for k in range(3)])
    q.add(tube([at(a, 0.62 - 0.10 * k, 20.2) for k, a in enumerate(np.linspace(-1.5, -0.1, R(9, 5)))], np.linspace(3.0, 0.7, R(9, 5)), dk, 8, up=(0, 1, 0)))  # its tail, laid along the face
    for s in (-1, 1):  # the hubs: its shoulder's and its hip's shields, ringed
        q.add(lathe([(12.5, 14.6), (15.4, 14.0), (17.4, 11.0), (18.4, 9.8), (19.0, 6.6), (19.8, 6.0), (20.4, 0.02)], dk, 22, False, False).turn('z', s * pi / 2), hoop((0, s * 18.7, 0), (0, 1, 0), 8.2, 0.75, on(lite.mix(pl, 0.35), 0.3), 20, 5), ball((0, s * 20.2, 0), (3.4, 1.5, 3.4), GILD, 12, 6))
        if fine(): q.add(*[ball((0, 0, 0), (1.9, 1.5, 0.8), on(pl, 0.3), 7, 4).aim((12.4 * math.cos(t), s * 16.6, 12.4 * math.sin(t)), (-math.sin(t), 0, math.cos(t)), (0.6 * math.cos(t), s, 0.6 * math.sin(t))) for t in np.arange(12) * tau / 12]); q.add(*[ball((5.0 * math.cos(t), s * 20.0, 5.0 * math.sin(t)), (0.8, 0.5, 0.8), shine(sp, 1, 1.0), 6, 4) for t in np.arange(6) * tau / 6])
    return dict(ball=q)


# --- The Tunnel Worm ------------------------------------------------------------------------------------------------------

def worm():
    """Its neck 44 along x; its head looking along x from 0; one petal of its mouth, hinged at 0, x along it, z out."""
    fl = Mat(0.88, 0.42, 0.48, 0.55); dp = fl.mix(look('LarderBlood'), 0.45, gloss=0.5); bn = look('LarderBone', 0.75); mw = look('LarderMaw', 0.7); hide = look('DirtBrown', 0.2).mix(dp, 0.35)
    n = R(45, 14); X = np.linspace(0, 44, n); seg = 5.5; r = np.array([10.6 + 0.9 * math.sin((x / seg) % 1 * pi) ** 0.6 - 0.9 * (x / 44) for x in X]); c = fl.but(); c.ramp = lambda x, y, z: tuple((np.array(dp.rgb) + (np.array(fl.rgb) - np.array(dp.rgb)) * math.sin((x / seg) % 1 * pi) ** 0.8)); neck = tube([(x, 0, 0) for x in X], r, c, 16, least=7)
    if fine():
        for i in range(8): x = (i + 0.35) * seg; k = 5 if best() else 3; neck.add(*[claw([(x, 10.2 * math.sin(a), 10.2 * math.cos(a)), (x - 1.0, 12.6 * math.sin(a), 12.6 * math.cos(a)), (x - 3.4, 14.0 * math.sin(a), 14.0 * math.cos(a))], 1.5, hide, n=5, steps=4) for a in np.linspace(-1.1, 1.1, k)])
    head = lathe([(-3, 9.6), (1, 11.4), (5, 12.2), (8, 11.2), (9.4, 9.6), (7, 8.4), (2, 6.4), (-3, 3.4), (-5, 0.02)], fl, 24, False, False); head.paint(lambda q, m: mw if math.hypot(q[1], q[2]) < 9.4 and q[0] < 9.2 and not (q[0] < 0 and math.hypot(q[1], q[2]) > 8) else m)
    for ring, (x, r0, l, k) in enumerate(((8.6, 9.0, 4.6, 16), (4.6, 7.4, 3.8, 12), (0.6, 5.4, 3.0, 9))[:3 if best() else 2 if fine() else 1]): head.add(*[claw([(x, r0 * math.sin(a), r0 * math.cos(a)), (x + l * 0.35, (r0 - l * 0.45) * math.sin(a), (r0 - l * 0.45) * math.cos(a)), (x + l * 0.1, (r0 - l) * math.sin(a), (r0 - l) * math.cos(a))], 1.0 - 0.16 * ring, bn, n=5, steps=4) for a in np.arange(R(k, 7)) * tau / R(k, 7) + ring * 0.2])
    U = np.linspace(0, 1, R(8, 4)); wd = np.interp(U, [0, 0.3, 0.7, 1], [6.8, 8.0, 5.0, 0.6]); G = [[(17 * u, w * y, 1.4 - 1.6 * y * y * (w / 8) + 3.4 * math.sin(u * pi * 0.9)) for y in np.linspace(-1, 1, R(7, 4))] for u, w in zip(U, wd)]; pc = fl.but(); pc.ramp = lambda x, y, z: tuple(np.array(fl.rgb) + (np.array(hide.rgb) - np.array(fl.rgb)) * ss(3, 14, x)); petal = surf(G, pc, 1.6, dp.mix(mw, 0.3), False, (8, 0, -30), walls='tbs')
    petal.add(claw([(15.4, 0, 1.8), (18.4, 0, 0.8), (20.6, 0, -2.2)], 1.7, bn, n=6, steps=5))
    if fine(): petal.add(*[claw([(17 * u, s * w * 0.88, 0.6 + 3.0 * math.sin(u * pi * 0.9) - 1.2), (17 * u + 0.8, s * w * 0.72, -1.6 + 2 * math.sin(u * pi)), (17 * u + 1.0, s * w * 0.5, -3.4 + 2 * math.sin(u * pi))], 0.75, bn, n=5, steps=4) for s in (-1, 1) for u, w in ((0.25, 7.8), (0.5, 6.9), (0.74, 4.4))])
    dirt = Part()
    for k in range(9): a = k * tau / 9 + 0.3 * rnd(k); q = 13.5 + 4 * rnd(k, 2); s = 3.4 + 2.6 * rnd(k, 5); dirt.add(rock((q * math.cos(a), q * math.sin(a), s * 0.25), (s * 1.15, s, s * 0.8), look('DirtBrown', 0.05, 0.35 + 0.2 * (k % 2)), k + 3, 16, edge=look('DirtBrown', 0.05, 0.22)))
    return dict(neck=neck, head=head, petal=petal, dirt=dirt)


# --- Earthquake's Burrower -----------------------------------------------------------------------------------------------

def burrower():
    """Its neck 50 along x, its head looking along x from 0; one of its two mandibles, hinged at 0, along x, curving to -y; one digging claw, its wrist at 0, the forearm behind it; the soil heaped over it as it tunnels."""
    dk = look('BurrowDark', 0.35); md = look('BurrowMid', 0.35); lt = look('BurrowLight', 0.3); jawm = Mat(0.17, 0.16, 0.18, 0.8); eye_ = GILD; soil = look('BurrowMid', 0.05); soild = look('BurrowDark', 0.05).mix(soil, 0.35); mw = Mat(0.42, 0.10, 0.09, 0.5)
    N = 9; seg = 50 / N; r0 = lambda x: float(np.interp(x, [0, 25, 50], [18.0, 15.6, 12.6])); neck = tube([(x, 0, 0) for x in np.linspace(0, 50, R(16, 7))], [r0(x) * 0.9 for x in np.linspace(0, 50, R(16, 7))], darker(dk, 0.35), 16, least=7)
    for i in range(N):  # plates of shell, each lapping the one behind it
        x = i * seg; a, b = r0(x), r0(x + seg); m = md if i % 2 else md.mix(dk, 0.45); neck.add(lathe([(x - 1.6, a * 0.98), (x + 0.6, a * 1.07), (x + seg * 0.55, b * 1.02), (x + seg, b * 0.90)], m, 22 if best() else 18, False, False))
        if fine():
            for a_ in np.linspace(-1.2, 1.2, 5 if best() else 3): d = np.array([0, math.sin(a_), math.cos(a_)]); p = d * a * 1.04 + np.array([x + 1.0, 0, 0]); neck.add(claw([p, p + d * 2.4 + np.array([-1.6, 0, 0]), p + d * 3.8 + np.array([-4.6, 0, 0])], 1.9, lt, n=5, steps=4))
    h = Trunk([(20, 0, 1.0), (17.4, 0, 2.6), (12, 0, 3.6), (4, 0, 3.2), (-5, 0, 0.6), (-9, 0, 0)], (6.4, 10.6, 13.4, 14.8, 13.8, 7), (4.6, 7.6, 10.2, 12.0, 12.4, 7)); hc = h.coat(md, dk, lt, (-0.6, 0.0), (0.45, 1.0)); head = h.body(hc, 20, 12); t = head.tree()
    head.add(ball((17.6, 0, -1.6), (3.4, 8.4, 5.2), mw, 14, 8), ball((19.6, 0, -1.8), (1.9, 6.0, 3.4), darker(mw, 0.6), 12, 7)); k = 11 if best() else 7
    head.add(*[claw([(19.4, 7.6 * math.sin(a), -1.6 + 4.6 * math.cos(a)), (22.4, 5.8 * math.sin(a), -1.6 + 3.2 * math.cos(a)), (23.4, 3.0 * math.sin(a), -1.6 + 1.6 * math.cos(a))], 1.25, CREAM, n=5, steps=4) for a in np.arange(k) * tau / k + 0.15])
    shell = [(-6.5, 11.5, 13.4), (0.5, 14.6, 15.2), (7.5, 13.6, 14.0), (13.5, 10.2, 11.4)]
    for i, (x, hz, wy) in enumerate(shell): A = np.linspace(-1.15, 1.15, R(11, 5)); head.add(surf([[(x + dx - 1.4 * a * a, wy * math.sin(a) * k_, 2.6 + hz * math.cos(a) * k_ - (1.6 if i in (0, 3) else 0)) for a in A] for dx, k_ in ((-1.5, 0.88), (0.5, 0.99), (4.6, 0.97), (7.6, 0.86))], (md, dk.mix(md, 0.4))[i % 2], 1.1, darker(dk, 0.3), False, (x, 0, -8), walls='tbs')) if not far() else None
    for s in (-1, 1):
        for x, y, z, r in ((14.4, 8.8, 6.0, 1.7), (10.2, 11.6, 5.4, 1.3)): p, d = touch(t, (x + 14, s * (y + 24), z + 10), (x - 2, s * 4, z - 2)); head.add(lamp(p + d * 0.6, (0.9, r * 1.15, r), eye_, d + np.array([0.3, 0, 0.1]), jawm, BLACK if best() else None))
        head.add(horn([(6, s * 8, 13), (0, s * 11.6, 19), (-8, s * 12, 22)], 2.4, lt, CREAM, 8, 8))
    M = smooth_path([(-2, 1.5, 0), (6, 6.0, 0.4), (15, 6.4, 0.2), (22, 1.8, -0.4), (25.6, -4.6, -0.8)], R(15, 7)); mand = tube(M, np.interp(np.linspace(0, 1, len(M)), [0, 0.2, 0.6, 1], [3.2, 3.6, 2.6, 0.25]), jawm, 9, up=(0, 0, 1), flat=0.8)
    if fine(): mand.add(*[claw([M[int(u * (len(M) - 1))] + np.array([0, -1.0, 0]), M[int(u * (len(M) - 1))] + np.array([1.2, -3.8, 0]), M[int(u * (len(M) - 1))] + np.array([2.8, -5.2, 0])], 1.3, jawm.mix(lt, 0.3), n=5, steps=4) for u in (0.36, 0.52, 0.68)], tube([p + np.array([0, 0.4, q]) for p, q in zip(M[1:-3], np.interp(np.linspace(0, 1, len(M))[1:-3], [0, 0.2, 0.6, 1], [2.6, 2.9, 2.1, 0.25]))], 0.4, on(lt, 0.8), 4, up=(0, 0, 1)))
    hand = ball((3, 0, 0), (7.0, 6.4, 3.8), md.mix(dk, 0.3), 13, 8).add(ball((2, 0, 1.6), (5.4, 5.0, 3.2), md, 11, 6))
    for i, (y, l) in enumerate(((-4.4, 10), (-1.4, 13), (1.8, 13), (4.8, 10))): hand.add(claw([(7, y, 0.4), (7 + l * 0.6, y * 1.35, 1.8), (7 + l, y * 1.6, -2.6)], 1.9, CREAM, n=7, steps=6), ball((7.4, y, 0.6), (2.0, 1.9, 1.8), dk, 7, 5))
    hand.add(lathe([(-21, 3.0), (-14, 5.4), (-12.6, 6.0), (-12.4, 4.8), (-6, 5.8), (-4.4, 6.5), (-4.2, 5.2), (1, 5.6)], md.mix(dk, 0.45), 14 if best() else 9, False, False).scale(1, 0.95, 0.72))  # its forearm, two plates of shell
    mound = Part(); K = 26 if best() else 17 if not far() else 9; mound.add(dome((-4, 0, -1), (29, 18, 11.5), soild, (0, tau), (0.0, 1.5), 16, 5, 1.0) if not far() else ball((-4, 0, -1), (29, 18, 11.5), soild, 11, 6))
    for i in range(K): a, e = i * 2.399, 1.45 * (1 - (i + 0.5) / K); q = 3.6 + 3.6 * rnd(i, 7); c = np.array([-4 + 29 * math.cos(e) * math.cos(a), 18 * math.cos(e) * math.sin(a), -1 + 11.5 * math.sin(e)]); mound.add(rock(c, (q * 1.15, q, q * 0.72), soil.mix(soild, 0.6 * rnd(i, 3)), i + 5, 14, edge=lighter(soil, 0.2)))
    return dict(neck=neck, head=head, mandible=mand, hand=hand, mound=mound)


# --- The World Tree -------------------------------------------------------------------------------------------------------

def worldtree():
    bark = look('TreeRoot', 0.05); dk = darker(bark, 0.35); lo = look('TreeLo', 0.08); mid = look('TreeMid', 0.08); hi = look('TreeHi', 0.08); lit_ = hi.mix(look('TreeLeaf'), 0.6); gl = shine(look('TreeGlow'), 1, 1.2); bl = look('TreeBloom')
    tr = Part(); n = 15; prof = [(-1, 15), (3, 11.6), (9, 9.0), (20, 7.4), (34, 6.8), (46, 7.6), (56, 10)]; Z = np.linspace(-1, 56, R(15, 6)); rr = np.interp(Z, [p[0] for p in prof], [p[1] for p in prof]); k = sides(30, 9); c = bark.but(); c.ramp = lambda x, y, z: tuple(np.array(bark.rgb) * (0.80 + 0.35 * (0.5 + 0.5 * math.cos(6 * (math.atan2(y, x) - z * 0.045)))))
    tw = lambda a, z: 1 + 0.16 * math.cos(6 * (a - z * 0.045)) + (0.05 * math.cos(13 * (a - z * 0.03)) if best() else 0); lean = lambda z: np.array([1.6 * math.sin(z * 0.09), 1.0 * math.sin(z * 0.07 + 1), 0]); tr.add(skin([np.array([(r * tw(a, z) * math.cos(a), r * tw(a, z) * math.sin(a), z) for a in np.arange(k) * tau / k]) + lean(z) for z, r in zip(Z, rr)], c)); tt = tr.tree()
    for i in range(9):  # the roots, twisting out and into the ground
        g = tau * i / 9 + 0.3; l = 31 + (i * 37 % 17); P = smooth_path([(5 * math.cos(g), 5 * math.sin(g), 15), (11 * math.cos(g + 0.05), 11 * math.sin(g + 0.05), 8.6), (l * 0.5 * math.cos(g + 0.2), l * 0.5 * math.sin(g + 0.2), 4.4), (l * 0.8 * math.cos(g + 0.12), l * 0.8 * math.sin(g + 0.12), 2.6), (l * math.cos(g + 0.4), l * math.sin(g + 0.4), -1.4)], R(12, 5)); tr.add(tube(P, np.interp(np.linspace(0, 1, len(P)), [0, 0.3, 1], [5.4, 4.0, 0.9]), bark if i % 2 else bark.mix(dk, 0.4), 9))
        if fine(): j = len(P) // 2; h = g + 0.2 + (0.7 if i % 2 else -0.7); tr.add(claw([P[j], P[j] + np.array([6 * math.cos(h), 6 * math.sin(h), 0.4]), P[j] + np.array([13 * math.cos(h + 0.2), 13 * math.sin(h + 0.2), -3.4])], 2.2, dk.mix(bark, 0.4), n=6, steps=6), tube(np.array([p + (0, 0, q) for p, q in zip(P[2:-2], np.interp(np.linspace(0, 1, len(P))[2:-2], [0, 0.3, 1], [5.4, 4.0, 0.9]) * 0.96)]), 0.42, gl, 4, up=(0, 0, 1)))
    if not far():
        for i in range(5): g = i * tau / 5 + 0.4; tr.add(lace(tt, [(6.5 * math.cos(g + 0.32 * s), 6.5 * math.sin(g + 0.32 * s), 6 + 11 * s) for s in (0, 1, 2, 3, 4)], shine(look('TreeGlow')), 0.62, (90 * math.cos(g + 0.6), 90 * math.sin(g + 0.6), 26), 17, 1.2))
    for i in range(6): g = i * tau / 6 + 0.2; tr.add(tube(smooth_path([(0, 0, 44), (9 * math.cos(g), 9 * math.sin(g), 52), (22 * math.cos(g + 0.1), 22 * math.sin(g + 0.1), 58), (32 * math.cos(g), 32 * math.sin(g), 66)], R(8, 4)), np.linspace(5.0, 1.6, R(8, 4)), dk, 8))
    def clump(p, r, m, s):  # a ball of leaves: rows of them all round, paler to the light
        q = Part(); r3 = (r, r, r * 0.80); cm = m.but(); zc = 0; cm.ramp = lambda x, y, z: tuple(np.array(m.rgb) * (0.62 + 0.52 * ss(-r * 0.7, r * 0.8, z))); q.add(ball((0, 0, 0), (r * 0.93, r * 0.93, r * 0.72), cm, 9, 6))
        if fine():
            up = mane((r * 0.95, r * 0.95, r * 0.95), [cm, cm, cm] if best() else [cm, cm], 7, r * 0.74, 0.35, 1.75, seed=s, lift=0.42, wild=0.45, dim=0.0); up.turn('y', UP).scale(1, 1, 0.80); q.add(up)
        return q.turn('z', s * 1.3).move(*p)
    out = {'trunkF': tr}
    for layer, (name, cnt, ring, h, rad, m) in enumerate((('crownA', 9, 34, 60, 16.5, lo), ('crownB', 7, 21, 76, 15.5, mid), ('crownC', 4, 9.5, 90, 14, hi))):
        q = Part()
        for i in range(cnt): g = tau * i / cnt + layer * 0.4; r = rad + (i % 3) * 1.8; q.add(clump((ring * math.cos(g), ring * math.sin(g), h + (i % 2) * 4), r, m if i % 2 else m.mix(lit_ if layer == 2 else (mid, hi)[layer], 0.22), i + layer * 11))
        if layer == 2: q.add(clump((0, 0, 101), 13.5, lit_, 77))
        if not far():
            for i in range((9, 8, 7)[layer]): g = i * 2.399 + layer; e = 0.25 + 0.5 * rnd(i, layer); a = tau * i / cnt; p = np.array([(ring + rad * 0.95 * math.cos(e)) * math.cos(g), (ring + rad * 0.95 * math.cos(e)) * math.sin(g), h + 3 + rad * 0.86 * math.sin(e)]); q.add(*[ball((0, 0, 0), (1.9, 1.0, 0.5), Mat(*bl.rgb, 0.3, bias=0.6), 5, 3).move(1.9, 0, 0).turn('z', tau * j / 5).aim(p, (-math.sin(g), math.cos(g), 0), (math.cos(g), math.sin(g), 0.9)) for j in range(5)] if best() else [], ball(p + np.array([math.cos(g), math.sin(g), 0.9]) * 0.6, 1.0 if best() else 1.8, shine(bl, 1, 1.6), 7, 5))
        out[name] = q
    return out


WILDS = dict(Hydra=W(hydra), Octopus=W(octopus), Phoenix=W(phoenix), SleepyCat=W(cat), SleepyCatNap=W(catnap), Mouse=W(rodent(0)), Rat=W(rodent(1)), Hamster=W(rodent(2)), RodentPortal=W(rodentportal), HoneyBee=W(honeybee, longest=(8.0, 13.0, 28.0)),
    IronArmadillo=W(armadillo), TunnelWorm=W(worm), Burrower=W(burrower), WorldTree=W(worldtree, longest=(9.0, 14.0, 30.0)))

if __name__ == '__main__': main(WILDS)

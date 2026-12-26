"""The great beasts the abilities call, in Blender: `Tools/Blender/build.sh herd [Mammoth Hydra ...]` writes Assets/Resources/Models/<Name>.bytes;
posed by Game/Views/Models/AbilityHerd.cs. Sizes are the looks' own units, so reach and tells stay."""
from ability_kit import *

PIECES = ('foreU', 'foreL', 'hindU', 'hindL', 'paw', 'tail', 'trunk', 'ear', 'neck', 'tent', 'plume', 'wingA', 'wingB', 'wingH', 'petal', 'hand1', 'hand2', 'leg')
UP = -pi / 2  # (a lathe's axis is x: `.turn('y', UP)` stands it up)
GILD = Mat(1.0, 0.80, 0.34, 0.9); IVORY = look('MfTusk', 0.8)
def W(g, **kw): return lambda out, name: write_model(out, name, g, free=PIECES, **kw)



def skirt(ring, long, m, seed=1, out=0.18, wild=0.4, tip=1.15):
    """Locks hanging from a ring of places."""
    c = np.mean(ring, 0); o = [unit(np.array([p[0] - c[0], p[1] - c[1], 0])) for p in ring]; q = tufts(ring, o, (0, 0, -1), long, m, seed, wild, lift=out); n = len(ring); w = q.own(); w[:n, :3] = 0.78; w[n:2 * n, :3] = tip; return q
def round_(cx, cy, rx, ry, z, k): k = max(7, R(k)); return np.array([(cx + rx * math.cos(-j * pi / k), cy + ry * math.sin(-j * pi / k), z) for j in range(2 * k)])
def toned(q, fn):
    """Each corner's colour times what `fn(place)` says."""
    o = q.own()
    for i, p in enumerate(q.v): o[i, :3] = o[i, :3] * fn(p)
    return q
def mark(q, tree, path, m, w, eye, bias=1.6, n=16): return q.add(lace(tree, path, m, w, eye, n, bias)) if fine() else q


# --- Trunks ---------------------------------------------------------------------------------------------------------------

def nose(long, r0, r1, m, under, tip, rings=13):
    """An elephant's trunk along x, ridged, two fingers at its tip."""
    n = R(26, 7); X = np.linspace(0, long, n); r = np.interp(X / long, [0, 0.25, 1], [r0, r0 * 0.80, r1]) * (1 + (0.055 * np.cos(X / long * tau * rings) if best() else 0)); c = m.but(); c.ramp = lambda x, y, z: tuple(np.array(under.rgb) + (np.array(m.rgb) - np.array(under.rgb)) * ss(-0.7, 0.2, z / np.interp(x / long, [0, 1], [r0, r1])))
    q = tube([(x, 0, 0) for x in X], r, c, 11, least=6)
    if best():
        for i in range(rings): x = (i + 0.5) / rings * long; q.add(hoop((x, 0, 0), (1, 0, 0), np.interp(x / long, [0, 0.25, 1], [r0, r0 * 0.80, r1]) * 0.965, 0.22, on(darker(m, 0.4), 0.1), 12, 3))
    return q.add(ball((long, 0, 0), (r1 * 0.7, r1 * 1.02, r1 * 1.02), tip, 9, 5), claw([(long, 0, r1 * 0.5), (long + r1 * 0.9, 0, r1 * 0.6), (long + r1 * 1.5, 0, r1 * 0.1)], r1 * 0.45, tip, n=6, steps=4), claw([(long, 0, -r1 * 0.5), (long + r1 * 0.8, 0, -r1 * 0.6), (long + r1 * 1.1, 0, -r1 * 0.2)], r1 * 0.42, tip, n=6, steps=4), ball((long + r1 * 0.55, 0, 0), (r1 * 0.25, r1 * 0.5, r1 * 0.35), on(MAW, 0.6), 7, 4))


def pillar(la, lb, r0, r1, m, low, nail, shag=None):
    """An elephant's leg: two halves and a round foot with nails (its ankle 0.45 r1 up)."""
    u = limb([(-r0 * 0.7, 0, r0 * 0.8, r0 * 0.9), (0, 0, r0, r0 * 1.12), (la * 0.6, 0, r0 * 0.86), (la, 0, r1 * 1.02)], m, 12, 7); c = low.but(); c.ramp = lambda x, y, z: tuple(np.array(m.rgb) + (np.array(low.rgb) - np.array(m.rgb)) * ss(0, lb * 0.7, x))
    l = limb([(-r1 * 0.5, 0, r1 * 0.8), (0, 0, r1 * 1.02), (lb * 0.5, 0, r1 * 0.92), (lb, 0, r1 * 1.0)], c, 12, 6); f = lathe([(0, r1 * 1.12), (r1 * 0.10, r1 * 1.18), (r1 * 0.34, r1 * 1.08), (r1 * 0.62, r1 * 0.95)], low, 16).turn('y', UP)
    if shag is not None and not far(): u.add(u.trunk.fur((0.35, 0.72), la * 0.62, m, 9, 3, 0.4, 0.10)); l.add(l.trunk.fur((0.18, 0.55), lb * 0.60, c, 9, 5, 0.4, 0.12))
    elif best(): l.add(*[hoop((x, 0, 0), (1, 0, 0), r1 * k, 0.16, on(darker(low, 0.35), 0.1), 14, 3) for x, k in ((lb * 0.2, 0.97), (lb * 0.7, 0.93), (lb * 0.85, 0.95))])
    if not far(): f.add(*[ball((r1 * 1.10 * math.cos(a), r1 * 1.10 * math.sin(a), r1 * 0.20), (r1 * 0.20, r1 * 0.24, r1 * 0.24), nail.but(bias=0.4), 7, 5) for a in (-1.0, -0.5, 0, 0.5, 1.0)])
    return u, l, f


def mammoth():
    wool = look('MfWool', 0.04); lo = look('MfWoolDark', 0.04); hi = look('MfWoolLight', 0.04); eyem = look('MfCrack')
    b = Trunk([(34, 0, 52), (25, 0, 55), (9, 0, 57), (-9, 0, 51), (-25, 0, 46), (-36, 0, 43.5), (-41, 0, 42.5)], (8, 17, 22, 23.5, 21.4, 14.5, 3), (9, 19, 24, 23, 20.5, 14.5, 3.4)); c = b.coat(wool, lo, hi.mix(wool, 0.35), (-0.8, 0.0), (0.4, 1.0)); body = b.body(c, 26, 17)
    if not far():
        body.add(b.fur((0.10, 0.20, 0.30, 0.40, 0.50, 0.60, 0.70, 0.80, 0.90) if best() else (0.12, 0.32, 0.52, 0.72, 0.9), 11.5, c, 17, 3, 0.45, 0.20))
        for z, rx, ry, l, s in ((45, 33.5, 22.6, 17, 5), (38, 32.5, 21.4, 20, 9)) if fine() else ((42, 33, 22, 22, 5),): body.add(skirt(round_(-3, 0, rx, ry, z, 21), l, lo.mix(wool, 0.45 if s == 5 else 0.1), s, 0.10, 0.6))
    h = Trunk([(57, 0, 48), (53, 0, 53), (47, 0, 58), (39, 0, 62), (31, 0, 60), (25, 0, 56)], (5.6, 8.6, 12.6, 14.6, 13, 6), (6.2, 10, 14.5, 17.6, 16, 7)); hc = h.coat(wool, lo, hi, high=(0.5, 1.0)); head = h.body(hc, 22, 13)
    if not far():
        head.add(h.fur((0.86, 0.72, 0.58, 0.46) if best() else (0.8, 0.52), 9.5, hc, 15, 21, 0.45, 0.26)); t = ball((38, 0, 77), (8.4, 8.8, 6.6), hi, 14, 8); head.add(t, mane((8.6, 9.0, 6.8), [hi, hi.mix(wool, 0.3)] if fine() else [hi], 11, 8.0, 0.7, 1.7, (37.6, 0, 77.4), 4))
        head.add(tufts([(50.5 - abs(y) * 0.16, y, 68 - abs(y) * 0.42) for y in np.linspace(11.5, -11.5, 2 * R(9, 4))], [(1, 0, 0.3)] * (2 * R(9, 4)), (0.45, 0, -0.9), 9.5, hi.mix(wool, 0.2), 31, 0.5, closed=False, lift=0.25))  # its fringe
    for s in (-1, 1):
        head.add(horn([(48, s * 8.0, 48.5), (55, s * 12.5, 36), (66, s * 18, 29.5), (78, s * 18, 35), (84, s * 12, 46), (82, s * 5.5, 55)], 4.1, IVORY, lighter(IVORY, 0.5), 10, 17), ball((48, s * 8.0, 49), (5.6, 5.4, 5.4), wool, 10, 6))
        p, d = h.at(0.36, s * 1.02); head.add(lamp(p, (1.0, 1.7, 1.7), eyem, d + np.array([0.6, 0, 0]), lo, BLACK if best() else None))
        e = side([(0, 3), (-4, 6.5), (-9.5, 5), (-12, -1), (-10.5, -8), (-6, -10.5), (-2, -6)], 1.8, lo.mix(wool, 0.4), 0.7).turn('z', -s * 0.55).move(36, s * 14.4, 61); head.add(e)
    if best():
        for s in (-1, 1): head.add(*[hoop(q, d, r, 0.55, on(darker(IVORY, 0.30), 0.3), 12, 4) for q, d, r in (((51.4, s * 10.0, 42.3), (6, s * 4, -10), 4.0),)])
    fu, fl, f = pillar(16.5, 15, 10.4, 8.6, wool, lo, IVORY, True); tl = limb([(0, 0, 3.0), (10, 0, 2.2), (18, 0, 1.6)], lo, 8, 5)
    if not far(): tl.add(tl.trunk.fur((0.55, 0.85), 9, lo.mix(wool, 0.5), 7, 7, 0.5, 0.2))
    return dict(body=body, head=head, trunk=nose(46, 6.8, 2.9, lo.mix(wool, 0.55), lo, hi), tail=tl, foreU=fu, foreL=fl, paw=f)


def tusker():
    sk = look('TkSkin', 0.40); dk = look('TkSkinDark', 0.35); lt = look('TkSkinLight', 0.45); sp = look('TkSpirit', 0.45); iv = look('TkIvory', 0.9); pk = look('TkPink', 0.3)
    b = Trunk([(25, 0, 37), (15, 0, 37.5), (1, 0, 36.5), (-12, 0, 35.6), (-21, 0, 34.6), (-27, 0, 34), (-29.6, 0, 33.6)], (9, 17, 18.6, 18.4, 16.4, 11.4, 3.6), (9.5, 17.6, 18.4, 18.2, 16.8, 12.4, 4.2)); c = b.coat(sk, lt, dk.mix(sk, 0.35), (-0.95, -0.3), (0.5, 1.0)); body = b.body(c, 26, 15); t = body.tree()
    # the spirit blanket over its back, its gold hem, tassels and clasp
    U = np.linspace(0.30, 0.70, R(9, 4)); A = np.linspace(-1.42, 1.42, R(17, 7)); G = np.array([[b.at(u, a, 0.55)[0] for a in A] for u in U]); cl = sp.mix(sk, 0.18, gloss=0.25); cl.ramp = lambda x, y, z: tuple(np.array(cl.rgb) * (0.62 + 0.42 * ss(24, 52, z))); body.add(surf(G, cl, 0.7, dk, False, (0, 0, 36), walls='tbs'))
    e = [np.array([b.at(u, a, 0.9)[0] for u in U]) for a in (A[0], A[-1])] + [np.array([b.at(u, a, 0.9)[0] for a in A]) for u in (U[0], U[-1])]; body.add(*[tube(p, 0.72, on(GILD, 0.8), 6, up=(0, 0.3, 1)) for p in e])
    if fine():
        for a in (-0.95, 0.95): body.add(tube([b.at(u, a, 0.75)[0] for u in U], 0.42, on(lt, 0.9), 4))
        for s in (-1, 1):
            for u in np.linspace(0.33, 0.67, 5 if best() else 3): p, d = b.at(u, s * 1.46, 0.9); body.add(ball(p - np.array([0, 0, 0.8]), 0.95, on(GILD, 0.4), 8, 5), claw([p + np.array([0, 0, -1.2]), p + np.array([0, s * 0.3, -3.6]), p + np.array([0, s * 0.2, -5.2])], 0.95, sp, n=6, steps=4))
        for u in (0.42, 0.58):
            for s in (-1, 1): p, d = b.at(u, s * 0.62, 0.9); body.add(lathe([(0, 1.9), (0.5, 1.9), (0.7, 1.2)], on(GILD, 0.9), 12).aim(p, d, (1, 0, 0)), ball(p + d * 0.7, (1.0, 1.0, 0.7), shine(lighter(sp, 0.4), 1, 1.4), 8, 5))
    p, d = b.at(0.5, 0, 0.8); body.add(lathe([(0, 4.0), (0.8, 4.0), (1.2, 3.0)], on(GILD, 0.9), 16).aim(p, d, (1, 0, 0)), ball(p + d * 1.0, (2.3, 2.3, 1.5), shine(lighter(sp, 0.35), 1, 1.6), 12, 6))
    h = Trunk([(41.5, 0, 38), (37.5, 0, 42), (31, 0, 46), (24, 0, 47), (17.5, 0, 45), (13, 0, 42)], (4.8, 8.8, 12, 12.6, 11, 6), (5.4, 10, 13, 14, 12, 6.5)); hc = h.coat(sk.mix(lt, 0.18), lt, sk.mix(lt, 0.45), high=(0.4, 1.0)); head = h.body(hc, 22, 13)
    for s in (-1, 1):
        head.add(ball((26.5, s * 4.6, 56.2), (6.4, 5.4, 5.0), sk.mix(lt, 0.42), 13, 7), horn([(35, s * 6.4, 39), (41, s * 8.8, 34.5), (49, s * 9.0, 33), (56, s * 6.6, 38)], 2.9, iv, lighter(iv, 0.5), 9, 12), ball((35.4, s * 6.4, 39.4), (3.8, 3.8, 3.6), sk.mix(lt, 0.2), 9, 6))
        head.add(hoop((39.5, s * 8.2, 35.5), (6, s * 2, -4), 2.75, 0.62, on(GILD, 0.5), 14, 5)) if fine() else None
        p, d = h.at(0.34, s * 0.98); head.add(lamp(p, (0.9, 1.7, 1.7), Mat(*sp.rgb).mix(Mat(1, 1, 1), 0.35), d + np.array([0.5, 0, 0]), look('TkEye', 0.8), look('TkEye') if best() else None))
        if fine(): head.add(tube([p + np.array([1.8, -s * 0.6, 1.4]), p + np.array([0, s * 0.1, 2.4]), p + np.array([-2.2, 0.8 * s, 1.6])], [0.3, 0.7, 0.3], dk.but(bias=0.6), 5))
    if fine(): d0 = h.at(0.30, 0, 0.6); head.add(orient_out(ball(d0[0], (0.9, 1.6, 2.2), shine(sp, 1, 1.4), 9, 6), d0[0]), hoop(d0[0], d0[1], 2.4, 0.45, on(GILD, 1.0), 14, 4))
    o = [(0, 5), (5, 11.5), (13, 14.5), (20.5, 11), (24, 3), (22.5, -7), (17, -14), (11, -17), (6, -12), (1, -5)]; P = smooth_path([(x, 0, z) for x, z in o + o[:1]], R(26, 9))[:-1]; o2 = [(p[0], p[2]) for p in P]; bow = lambda x, y, z: (x, y - 0.012 * (x - 10) ** 2 + 0.6 * math.sin(z * 0.45) * ss(8, 20, x), z)
    ear_ = side(o2, 1.5, sk.mix(lt, 0.25), 0.5).warp(bow).add(side([(1.5 + (x - 1.5) * 0.80, z * 0.80) for x, z in o2], 0.5, on(pk.mix(sk, 0.35), 0.6), 0.0, 0.75).warp(bow))
    if best(): ear_.add(*[tube([bow(x, 1.05, z) for x, z in q], [0.4, 0.3, 0.12], on(pk.mix(dk, 0.3), 1.0), 4) for q in ([(2, 1), (9, 4), (17, 7)], [(2, 0), (10, -1), (18, -3)], [(2, -1), (8, -6), (13, -11)])])
    fu, fl, f = pillar(11.5, 10.5, 7.6, 6.0, sk.mix(dk, 0.35), dk, iv); f.add(hoop((0, 0, 5.4), (0, 0, 1), 6.2, 0.7, GILD, 16, 5)) if fine() else None; tl = limb([(0, 0, 1.9), (8, 0, 1.4), (14, 0, 1.0)], dk, 7, 5)
    if not far(): tl.add(tl.trunk.fur((0.8,), 6, look('TkInk', 0.2), 6, 7, 0.4, 0.2))
    return dict(body=body, head=head, ear=ear_, trunk=nose(34, 4.9, 2.2, sk.mix(lt, 0.15), lt, pk, 11), tail=tl, foreU=fu, foreL=fl, paw=f)


# --- The Tortoise Oracle --------------------------------------------------------------------------------------------------

def tortoise():
    sh = look('ToShell', 0.40); sc = look('ToScute', 0.35); sk = look('ToSkin', 0.12); old = sk.mix(sh, 0.4); mint = look('ToMint'); gold = look('ToGold', 0.9); horn_ = Mat(0.86, 0.84, 0.70, 0.5); beard = Mat(0.92, 0.94, 0.88, 0.1)
    body = Part(); c = np.array([0, 0, 15.0]); r = np.array([45.0, 41.0, 29.0])
    body.add(lathe([(7, 40), (10, 46.5), (14.5, 49.2), (17.5, 48), (19.5, 44)], old, 40).turn('y', UP).scale(1, 0.92, 1), ball(c, r * 0.965, darker(sh, 0.45), 32, 10).drop(lambda p: p[2] < 13))
    N = 18  # the rim's plates, then two rings of scutes over the dome, each with a paler heart
    if not far():
        for i in range(N): a = tau * i / N; body.add(dome((0, 0, 14), (50, 46, 12), sh.mix(sc, 0.34 if i % 2 else 0.12), (a + 0.02, a + tau / N - 0.02), (-0.15, 0.62), 4, 3, 1.4))
    for ring, (n, lo, hi, off) in enumerate(((11, 0.36, 0.80, 0.0), (7, 0.84, 1.20, 0.3))):
        for i in range(n):
            a = off + tau * i / n; w = tau / n; m = sh.mix(sc, 0.20 + 0.14 * (i % 2) + 0.12 * ring); body.add(dome(c, r, m, (a + 0.03, a + w - 0.03), (lo + 0.02, hi - 0.02), 7, 5, 1.6, rim=darker(sh, 0.35) if best() else None, rim_r=0.42))
            if fine():
                b, e = (lo + hi) / 2, (hi - lo) * 0.27; body.add(dome(c, r * 1.028, m.mix(sc, 0.35), (a + w * 0.24, a + w * 0.76), (b - e, b + e), 4, 3, 1.0))
                if best(): body.add(dome(c, r * 1.046, m.mix(lighter(sc, 0.3), 0.55), (a + w * 0.38, a + w * 0.62), (b - e * 0.45, b + e * 0.45), 3, 3, 0.7))
    z = 43.2; body.add(lathe([(-3, 16), (0.6, 15.6), (1.4, 14.4), (1.4, 0.01)], darker(sh, 0.15), 28, False, False).turn('y', UP).move(0, 0, z), hoop((0, 0, z + 1.6), (0, 0, 1), 13.6, 1.1, on(gold, 0.6), 32, 6), hoop((0, 0, z + 1.7), (0, 0, 1), 10.8, 0.45, on(gold, 0.6), 28, 4))
    if not far(): body.add(*[ball((math.cos(a) * 12.2, math.sin(a) * 12.2, z + 2.0), (0.95, 0.95, 0.7) if i % 3 else (1.5, 1.5, 0.9), shine(mint, 1, 1.4), 7, 4) for i, a in enumerate(np.arange(12) * tau / 12)])
    for i in range(4):
        s, x = (-1, 1)[i % 2], 1 if i < 2 else -1; d = unit([x * 0.8, s * 1.0, 0]); p0 = np.array([x * 25, s * 27, 15.0]); q = Trunk([p0, p0 + d * 9 + np.array([0, 0, -2]), p0 + d * 15 + np.array([0, 0, -6]), p0 + d * 17 + np.array([0, 0, -12])], (9.5, 9.6, 8.6, 8.4), (8.6, 8.8, 8.4, 6)); body.add(q.body(sk, 13, 8))
        f = (p0 + d * 17) * (1, 1, 0); body.add(ball((f[0], f[1], 2.6), (10, 9.4, 3.6), old, 13, 6).warp(lambda x, y, z: (x, y, max(0, z))))
        for k in (-1, 0, 1): v = unit(d + np.array([-d[1], d[0], 0]) * k * 0.55); body.add(claw([f + v * 8 + np.array([0, 0, 3]), f + v * 11.4 + np.array([0, 0, 2.6]), f + v * 13.4 + np.array([0, 0, 0.4])], 1.9, horn_, n=6, steps=5))
        if best():
            for k in range(7): u, a = 0.25 + 0.5 * rnd(k, i), -1.2 + 2.4 * rnd(k, i, 3); p, n = q.at(u, a); body.add(ball(p, (1.6, 1.6, 0.8), on(old, 0.3), 6, 4))
    body.add(claw([(-42, 0, 11), (-52, 3, 7), (-60, 9, 3)], 5.2, sk, n=9, steps=7))
    nk = Trunk([(0, 0, 0), (7, 0, 0), (14, 0, 0), (21, 0, 0)], (8.8, 8.0, 7.4, 6.8), (8.6, 7.8, 7.2, 6.6)); neck = nk.body(old, 14, 7)
    if fine(): neck.add(*[hoop((x, 0, 0), (1, 0, 0), k, 0.9, on(sk, 0.1), 16, 4) for x, k in ((5, 8.0), (9.5, 7.6), (14, 7.2), (18, 6.7))])
    h = Trunk([(16.5, 0, -2.6), (14.6, 0, -1.4), (9, 0, 0.6), (2, 0, 1.6), (-5, 0, 0.6), (-9, 0, -0.4)], (2.2, 5.0, 8.4, 9.8, 8.4, 5), (2.0, 4.4, 7.6, 8.8, 7.6, 4.6)); hc = h.coat(sk, lighter(sk, 0.18), old, high=(0.4, 1.0)); head = h.body(hc, 18, 12); ht = head.tree()
    head.add(ball((13.5, 0, -4.0), (5.0, 5.6, 1.6), darker(old, 0.3), 11, 5)); mark(head, ht, [(15.5, -2.5, -3.4), (17.0, 0, -3.2), (15.5, 2.5, -3.4)], BLACK, 0.4, (90, 0, 0))
    for s in (-1, 1):
        head.add(ball((8.4, s * 6.6, 3.0), (3.4, 3.0, 3.2), old, 10, 6), lamp((9.6, s * 8.6, 3.1), (0.9, 1.6, 1.8), mint, (0.55, s, 0.12), BLACK, BLACK if best() else None)); head.add(ball((16.2, s * 1.4, -0.4), (0.5, 0.6, 0.5), on(BLACK, 0.4), 6, 4))
        head.add(tufts([(10.6 - i * 0.62, s * (5.6 + i * 0.42), 6.4 + 0.05 * i) for i in range(2 * R(5, 3))][::s], [(0.2, s * 0.5, 0.8)] * (2 * R(5, 3)), (-0.5, s * 0.7, 0.18), 6.4, beard, 3 + s, 0.4, closed=False, lift=0.3))  # its brows
    for i, (x, w, l) in enumerate(((11.0, 5.0, 15), (9.0, 4.0, 13), (7.0, 3.2, 11)) if fine() else ((9.5, 4.6, 14),)): head.add(tufts([(x - 0.10 * y * y, y, -5.4) for y in np.linspace(w, -w, 2 * R(7, 4))], [(1, 0, 0)] * (2 * R(7, 4)), (0.0, 0, -1), l, beard.but(gloss=0.05), 11 + i, 0.5, closed=False, lift=0.12))
    hand = lambda l, w: flat([(-1.6, w * 0.5), (l * 0.55, w), (l, 0), (l * 0.55, -w), (-1.6, -w * 0.5)], 0.5, shine(mint, 1, 1.8))
    return dict(body=body, neck=neck, head=head, hand1=hand(9.4, 0.9).add(ball((0, 0, 0.2), 1.3, on(gold, 2.0), 9, 5)), hand2=hand(6.0, 1.2))


# --- The Land Shark -------------------------------------------------------------------------------------------------------

def shark():
    """Its middle 16 over the ground, as MsLandShark has it: the pose turns it round (0, 0, 16)."""
    top = look('SharkBody', 0.75); bel = look('SharkBelly', 0.7); ed = look('SharkEdge', 0.6); tooth = look('SharkTooth', 0.8); maw = look('SharkMouth', 0.6); dkt = darker(top, 0.28)
    b = Trunk([(66, 0, 20.0), (62, 0, 20.0), (50, 0, 19.4), (34, 0, 17.6), (14, 0, 16.2), (-4, 0, 16.2), (-18, 0, 16.4), (-27, 0, 16.6)], (2.2, 5.8, 9.8, 13.0, 15.0, 13.6, 11, 9.2), (1.8, 4.2, 7.6, 11.4, 15.0, 14.4, 12, 10)); c = b.coat(top, bel, dkt, (-0.42, -0.18), (0.45, 1.0)); body = b.body(c, 26, 20); t = body.tree()
    m = Trunk([(56, 0, 13.2), (46, 0, 11.4), (34, 0, 9.4), (26, 0, 9.6)], (4.2, 7.4, 9.4, 7), (0.9, 1.6, 2.4, 2.6)); body.add(m.body(maw, 12, 7).move(0, 0, 0.4))  # the roof of its mouth
    fin = lambda o, t_, k=0.5: side([(p[0], p[2]) for p in smooth_path([(x, 0, z) for x, z in o], R(16, 7))], t_, top, 0.0).paint(lambda q, w: w)
    def blade_fin(o, r, m_, ridge=0.55):  # a fin: thick at its leading edge, sharp behind
        P = smooth_path([(x, 0, z) for x, z in o], R(15, 7)); mid = P.mean(0); n = len(P); return orient_out(Part(np.vstack([P, [mid + (0, r, 0)], [mid - (0, r, 0)]]), [(i, (i + 1) % n, n) for i in range(n)] + [((i + 1) % n, i, n + 1) for i in range(n)], m_), mid)
    dorsal = dkt.but(); dorsal.ramp = lambda x, y, z: tuple(np.array(top.rgb) * (1.0 - 0.35 * ss(28, 52, z)))
    body.add(blade_fin([(12, 27), (4, 40), (-7, 53), (-14, 55), (-13, 46), (-12, 36), (-13, 28)], 2.8, dorsal), blade_fin([(-20, 26), (-25, 32), (-29, 33), (-28, 26)], 1.2, dorsal))
    for s in (-1, 1):
        fn = blade_fin([(8, 0), (2, 13), (-8, 24), (-15, 28), (-12, 17), (-9, 7), (-8, 0)], 1.6, top.mix(dkt, 0.3)).turn('x', -pi / 2); fn.v = np.stack([fn.v[:, 0], np.abs(fn.v[:, 1]) * 0 + fn.v[:, 1], fn.v[:, 2]], 1); w = fn.v.copy(); fn = Part(np.stack([w[:, 0] + 10, s * (11 + np.abs(w[:, 1]) * 0.92), 9.5 - np.abs(w[:, 1]) * 0.42 + w[:, 2]], 1), fn.f, fn.m); body.add(orient_out(fn, fn.v.mean(0)))
        if fine(): body.add(*[lace(t, [(20 - g * 4.4, s * 30, 22.5 - g * 0.3), (18.6 - g * 4.4, s * 30, 16), (19.4 - g * 4.4, s * 30, 10.5)], ed, 0.62, (18 - g * 4.4, s * 90, 16), 7, 1.0) for g in range(4 if best() else 3)])
        p, d = touch(t, (44, s * 60, 23.0), (44, 0, 22.0)); body.add(lamp(p, (0.9, 2.0, 2.0), Mat(1.0, 0.82, 0.34), d + np.array([0.35, 0, 0.1]), ed, BLACK)); body.add(tube([p + np.array([3.0, -s * 0.8, 1.0]), p + np.array([0, 0, 2.8]), p + np.array([-3.4, s * 0.7, 1.8])], [0.4, 1.0, 0.4], dkt.but(bias=0.7), 6))
        body.add(ball((61.5, s * 2.8, 22.0), (1.0, 0.6, 0.5), on(ed, 0.6), 6, 4))
        body.add(teeth([(58.5, s * 2.6, 14.4), (54, s * 5.4, 13.0), (46, s * 8.0, 11.6), (37, s * 9.2, 10.2)], 5.4, tooth, 9 if best() else 6, 1.25, (0.10, 0, -1), 0.35, 3))
        if best(): body.add(teeth([(56, s * 2.4, 14.0), (50, s * 5.4, 12.6), (42, s * 7.4, 11.0)], 3.6, tooth, 6, 0.9, (-0.25, -s * 0.25, -1), 0.3, 8))
    if best(): body.add(lace(t, [(30, s0 * 6, 40) for s0 in (1,)] + [(24, 8, 40), (19, 6.5, 40)], lighter(top, 0.35), 0.35, (24, 4, 120), 8, 1.0), lace(t, [(4, -7, 40), (-2, -9, 40), (-8, -7.6, 40)], lighter(top, 0.35), 0.35, (-2, -6, 120), 8, 1.0))
    j = Trunk([(53.5, 0, 8.4), (49, 0, 7.6), (40, 0, 7.0), (30, 0, 8.0), (24, 0, 9.4)], (2.0, 5.4, 8.6, 9.8, 7.6), (1.4, 2.4, 3.4, 4.0, 3.6)); jc = j.coat(bel, bel, maw, high=(0.25, 0.55)); jaw = j.body(jc, 16, 10); jaw.add(ball((39, 0, 10.0), (9, 4.4, 1.2), on(lighter(maw, 0.25), 0.4), 11, 5))
    for s in (-1, 1): jaw.add(teeth([(53.0, s * 1.8, 9.4), (48, s * 5.0, 9.4), (41, s * 7.6, 9.8), (34, s * 8.8, 10.8)], 5.0, tooth, 8 if best() else 5, 1.15, (0.06, 0, 1), 0.35, 5))
    tl = Trunk([(-3, 0, 0), (0, 0, 0), (14, 0, 0.4), (27, 0, 0.6), (40, 0, 1.0), (47, 0, 1.6)], (8.2, 9.2, 7.0, 4.2, 2.4, 1.2), (9.0, 10, 7.8, 5.2, 3.4, 1.8)); tc = tl.coat(top, bel, dkt, (-0.42, -0.18), (0.45, 1.0)); tail = tl.body(tc, 18, 11)
    tail.add(blade_fin([(35, 2), (42, 9), (50, 20), (57, 30), (61, 32), (57, 20), (52, 9), (50, 1), (53, -7), (56, -17), (52, -18), (46, -10), (40, -3)], 1.9, dkt))
    return dict(body=body, jaw=jaw, tail=tail)


# --- The Stampede ---------------------------------------------------------------------------------------------------------

def stampeder(kind):
    body_ = look('StampedeGreen', 0.25); deep = look('StampedeDeep', 0.15); lt = look('StampedeLight', 0.3); bone_ = Mat(0.96, 0.98, 0.90, 0.75); rune = shine(lighter(lt, 0.4), 1, 1.6)
    def groups():
        hip = (16, 12, 19)[kind]
        if kind == 0:
            b = Trunk([(20, 0, 21), (13, 0, 23.5), (5, 0, 24), (-6, 0, 21), (-16, 0, 20), (-22, 0, 19.5)], (6, 10.4, 11, 9, 8.2, 1.6), (7, 12.4, 13.4, 9.8, 8.6, 2)); c = b.coat(body_, deep, lt.mix(body_, 0.5)); r0 = c.ramp; c.ramp = lambda x, y, z: tuple(np.array(r0(x, y, z)) + (np.array(deep.rgb) - np.array(r0(x, y, z))) * ss(-6, 6, x) * 0.8)
            q = b.body(c, 20, 13)
            if not far(): q.add(b.fur((0.08, 0.20, 0.32, 0.44, 0.56) if best() else (0.1, 0.32, 0.52), 6.6, c, 14, 3, 0.45, 0.26), skirt(round_(8, 0, 10.5, 8.4, 15, 9), 8, deep, 5, 0.12, 0.6))
            h = Trunk([(32.5, 0, 14.6), (30, 0, 16.6), (25, 0, 19.6), (19, 0, 22.4), (14, 0, 22)], (2.6, 4.4, 6.4, 7.4, 4.6), (2.2, 4.2, 6.4, 7.4, 4.8)); hc = h.coat(deep, deep, body_); head = h.body(hc, 16, 10).add(ball((32.6, 0, 15.4), (1.2, 2.8, 1.7), darker(deep, 0.4), 10, 6)); ey = 0.52
            if not far(): head.add(h.fur((0.90, 0.72) if fine() else (0.8,), 5.4, deep.mix(body_, 0.3), 11, 9, 0.5, 0.34), skirt(round_(23, 0, 5.4, 3.8, 14.4, 7), 9, deep, 6, 0.06, 0.6))
            for s in (-1, 1): head.add(horn([(19, s * 6, 27), (20, s * 12, 27.5), (22.6, s * 15, 31.5), (24, s * 13.4, 37)], 2.7, bone_, lighter(bone_, 0.5), 9, 11, 4, deep), ear((17, s * 7.0, 24), (14.4, s * 12, 22.6), 1.7, 0.7, body_, deep, face=(1, 0, -0.2)))
            q.add(claw([(-21, 0, 21), (-26, 0, 17), (-28, 0, 9)], 1.4, deep, n=6, steps=6), ball((-28, 0, 8), (1.6, 1.6, 3.0), deep, 7, 5))
        elif kind == 1:
            b = Trunk([(15, 0, 16), (8, 0, 18), (0, 0, 17), (-10, 0, 15.6), (-17, 0, 15), (-19.6, 0, 15)], (5, 8, 8.4, 8.2, 5, 1), (5.6, 9.2, 9, 8.2, 5.4, 1.2)); c = b.coat(body_, deep, body_.mix(deep, 0.35)); q = b.body(c, 18, 11)
            if not far(): q.add(b.fur((0.12, 0.34, 0.56, 0.78) if best() else (0.2, 0.6), 4.6, c, 13, 3, 0.45, 0.2))
            for i in range(10 if best() else 6): x = 12 - i * (26 / (9 if best() else 5)); p, d = b.at(float(np.interp(-x, [-15, 19], [0, 1])), 0, -0.6); h_ = 6.6 - abs(i - 3) * 0.4; q.add(claw([p, p + np.array([-1.4, 0, h_ * 0.6]), p + np.array([-3.4, 0, h_])], 1.35, bone_.mix(deep, 0.15), n=5, steps=4))
            h = Trunk([(29.5, 0, 12.2), (27, 0, 12.8), (22.5, 0, 14.0), (17, 0, 16.4), (12, 0, 16.4)], (2.9, 2.9, 4.0, 6.4, 5), (2.7, 2.6, 3.8, 6.4, 5)); hc = h.coat(body_, deep, body_.mix(deep, 0.3)); head = h.body(hc, 15, 10); ey = 0.55
            head.add(ball((29.8, 0, 12.2), (0.9, 3.2, 2.9), deep, 11, 6)); head.add(*[ball((30.5, s * 1.2, 12.3), (0.4, 0.6, 0.9), on(BLACK, 0.6), 6, 4) for s in (-1, 1)]) if fine() else None
            if not far(): head.add(h.fur((0.85,), 4.6, hc, 11, 9, 0.5, 0.34))
            for s in (-1, 1): head.add(horn([(24, s * 2.8, 11.2), (26.4, s * 5.4, 11), (28, s * 7.0, 14), (26.6, s * 7.0, 18.6)], 1.45, bone_, lighter(bone_, 0.5), 8, 10), claw([(26, s * 2.4, 13.6), (27.4, s * 3.8, 15.0), (27.2, s * 4.0, 17.2)], 0.8, bone_, n=6, steps=5), ear((14.6, s * 4.6, 21), (11, s * 7.4, 26.6), 2.2, 0.8, deep, body_, face=(1, 0.2 * s, 0.2)))
            q.add(claw([(-19, 0, 16.6), (-22, 1.4, 18), (-22.4, -0.4, 20.4), (-20.6, 0.4, 20.0)], 0.8, deep, n=5, steps=7))
        else:
            b = Trunk([(13, 0, 25), (8, 0, 24.8), (0, 0, 23.6), (-9, 0, 23.4), (-16, 0, 24), (-19.4, 0, 24)], (3.6, 6.2, 6.4, 6.6, 5, 1), (5, 7.8, 7.2, 7.2, 6, 1.2)); c = b.coat(body_, lt, body_.mix(deep, 0.35)); q = b.body(c, 17, 11)
            if best(): q.add(*[ball(b.at(u, a)[0], (1.3, 1.1, 0.9), on(lt, 0.4), 7, 4) for u, a in ((0.52, 0.6), (0.62, 1.0), (0.70, 0.45), (0.80, 0.8), (0.52, -0.6), (0.62, -1.0), (0.70, -0.45), (0.80, -0.8))])
            n = Trunk([(9, 0, 25), (13, 0, 30.5), (16.4, 0, 36)], (4.6, 3.9, 3.0), (5.6, 4.6, 3.4)); nc = n.coat(body_.mix(deep, 0.2), deep, None); head = n.body(nc, 13, 7)
            if not far(): head.add(n.fur((0.15, 0.4, 0.65) if fine() else (0.3,), 6.0, body_.mix(deep, 0.45), 10, 9, 0.5, 0.26))
            h = Trunk([(30, 0, 33.4), (27.6, 0, 34.4), (23, 0, 36.6), (18.5, 0, 38.6), (15.4, 0, 38)], (1.5, 2.1, 2.5, 3.5, 2.2), (1.4, 1.9, 2.5, 3.4, 2.2)); head.add(h.body(h.coat(body_, lt, deep.mix(body_, 0.5)), 13, 9), ball((30.2, 0, 34.0), (0.8, 1.3, 1.0), deep, 8, 5)); ey = 0.58
            for s in (-1, 1):
                A = smooth_path([(16.4, s * 1.8, 41), (12.4, s * 6, 46), (11.6, s * 11, 52.4), (15, s * 13.6, 59), (20.4, s * 11.6, 64)], 41); head.add(tube(A[::4] if best() else A[::8], np.interp(np.linspace(0, 1, 11 if best() else 6), [0, 0.7, 1], [1.45, 1.0, 0.15]), bone_, 8), ball((16.4, s * 1.8, 40.8), (1.9, 1.7, 1.3), deep, 8, 5))
                for k, d, l in ((6, (1, 0.25 * s, 0.75), 8.4), (15, (0.95, 0.3 * s, 0.7), 8.8), (24, (-0.65, 0.5 * s, 0.75), 7.2), (31, (0.35, s * 0.9, 0.6), 6.0))[:4 if fine() else 2]: p = A[k]; d = unit(d); head.add(claw([p, p + d * l * 0.6, p + d * l + np.array([0, 0, 1.6])], 1.05, bone_, n=6, steps=6))
                head.add(ear((15.4, s * 3.0, 40), (11.6, s * 8.6, 41.6), 1.7, 0.6, body_, deep, face=(1, 0, -0.1)))
            q.add(claw([(-18.6, 0, 26), (-22, 0, 27.4), (-23.6, 0, 24.4)], 1.7, lt, n=6, steps=5))
        ht = Part()
        for s in (-1, 1): p, d = h.at(ey, s * 0.92); head.add(lamp(p, (0.6, 1.0, 1.0) if kind else (0.8, 1.2, 1.2), Mat(1, 1, 0.92), d + np.array([0.5, 0, 0]), deep, None, False))
        t = q.tree()
        if fine():  # the runes along its flank and back
            for s in (-1, 1): z = hip + (5 if kind != 1 else 4.4); q.add(lace(t, [(4, s * 30, z + 3), (0, s * 30, z - 1), (-3.4, s * 30, z + 2.4), (-7, s * 30, z - 1.6), (-10.6, s * 30, z + 1.6)] + ([(-14, s * 30, z - 0.4)] if kind == 0 else []), rune, 0.55, (-5, s * 80, z + 4), 13, 1.4))
        th = (3.1, 2.6, 2.0)[kind]; la, lb = ((8.8, 7.8), (6.6, 6.0), (10.2, 9.4))[kind]; lc = deep.but(); fu = limb([(-3, 0, th * 1.2, th * 1.7), (0, 0, th * 1.6, th * 2.1), (la * 0.6, 0, th * 1.15, th * 1.3), (la, 0, th * 0.86)], c if False else body_.mix(deep, 0.45), 9, 6); fl = limb([(-0.6, 0, th * 0.86), (0.6, 0, th * 0.95), (lb * 0.55, 0, th * 0.66), (lb, 0, th * 0.74)], lc, 8, 6)
        if kind == 0 and fine(): fl.add(fl.trunk.fur((0.4,), 4.6, deep, 8, 5, 0.4, 0.2))
        hoof = lathe([(0, th * 1.05), (th * 0.3, th * 1.0), (th * 0.95, th * 0.72)], bone_, 10).turn('y', UP).scale(1.15, 0.95, 1).move(th * 0.25, 0, 0)
        if best(): hoof.add(box((th * 1.0, 0, th * 0.4), (th * 0.5, 0.14, th * 0.42), on(deep, 0.6)))
        return dict(body=q, head=head, foreU=fu, foreL=fl, paw=hoof)
    return groups


HERD = dict(Mammoth=W(mammoth, longest=(8.0, 13.0, 28.0)), TidalTusker=W(tusker), TortoiseOracle=W(tortoise, longest=(8.0, 13.0, 28.0)), LandShark=W(shark), Bison=W(stampeder(0)), Boar=W(stampeder(1)), Stag=W(stampeder(2)))

if __name__ == '__main__':
    main(HERD)

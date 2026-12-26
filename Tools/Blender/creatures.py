"""The creatures that weapons, passives and cards call in, in Blender: the Callings' Demon and Fairy, the World Tree's Butterfly, the Wyvern Staff's Wyvern, the
Imp Caller's Imp, the Honeybee Staff's Bee, the Treant. (The Stone Sentinel is a golem: stones.py.) `Tools/Blender/build.sh creatures [Demon ...]` writes
Assets/Resources/Models/<Name>.bytes; posed by Game/Views/Models/AbilityCreatures.cs.

Groups (+y ones only where they come in pairs: the pose mirrors them); what flies has its middle at 0:
  Demon      body, head: where they are; wingA, wingB; armU (8.4 long), armL (8 to its palm): along x; leg (from the hip, hanging down z); tail (24 along x); flame (10 up z)
  Fairy      body; arm (along x from the shoulder, 4.6 long), wand (from the hand, along x); wingF, wingH: along x
  Butterfly  body; wingF, wingH: out along x, y ahead, white where the pose colours them
  Wyvern     body; neck (15 along x), head, jaw: round their joints, x ahead; tail (58 along x); wingA, wingB; leg (from the hip, trailing back)
  Imp        as the Blood Imp (beasts.py)
  Bee        body; wingF, wingH
  Treant     trunkF; root (24 along x from the trunk); armU (16.4 long), armL (15.6 to its fingers); crownA, crownB: where they are"""
from ability_kit import *
from beasts import imp, skinwing

PIECES = ('wingA', 'wingB', 'wingF', 'wingH', 'armU', 'armL', 'arm', 'wand', 'leg', 'tail', 'flame', 'neck', 'root')
UP = -pi / 2  # (x turned to z)


def tongue(h, r, out, core, lean=0.16):
    """A tongue of fire standing `h` up z."""
    p = [(0, 0, -0.3), (lean * h * 0.3, 0, h * 0.35), (-lean * h * 0.4, 0, h * 0.7), (lean * h * 0.7, 0, h)]; f = lambda s, m: tube(smooth_path([(a * s, b, c * s) for a, b, c in p], R(8, 4)), r * s * np.interp(np.linspace(0, 1, R(8, 4)), [0, 0.22, 0.6, 1], [0.55, 1.0, 0.55, 0.03]), m, 8)
    q = f(1, shine(out, 0.85, 0.6)); return q.add(f(0.66, shine(core, 1, 1.6))) if fine() else q


# --- The Demon -----------------------------------------------------------------------------------------------------------

def demon():
    sk = look('DemonSkin', 0.35); dk = look('DemonDark', 0.3); hn = look('DemonHorn', 0.6); fl = look('DemonFlame'); ey = look('DemonEye'); deep = sk.mix(dk, 0.55, gloss=0.3); brass = Mat(0.80, 0.56, 0.22, 0.8)
    b = Trunk([(0.6, 0, 12.0), (0.2, 0, 9.0), (0.6, 0, 5.0), (0.4, 0, 0.0), (-0.6, 0, -4.6), (-1.4, 0, -8.6)], (3.0, 5.4, 7.2, 5.4, 4.5, 2.2), (2.8, 3.9, 4.6, 3.7, 3.4, 2.0)); body = b.body(b.coat(sk, lighter(sk, 0.10), deep), 18, 13); t = body.tree()
    if fine():
        for s in (-1, 1):
            body.add(ball((4.0, s * 3.0, 4.6), (1.9, 3.1, 2.3), on(lighter(sk, 0.07), 0.3), 11, 7), ball((0.0, s * 7.0, 6.8), (2.9, 2.6, 2.9), on(sk, 0.2), 10, 7), ball((-3.2, s * 3.2, 4.6), (1.6, 2.6, 3.4), on(deep, 0.2), 9, 6))
            body.add(*[ball((3.2 - 0.35 * i, s * 1.35, 0.8 - 2.3 * i), (0.9, 1.25, 1.05), on(lighter(sk, 0.05), 0.35), 8, 5) for i in range(3)])
            body.add(*[claw([(-0.6 - 1.4 * i, s * (7.2 + 0.4 * i), 8.8 - 0.4 * i), (-1.4 - 1.6 * i, s * (9.0 + 0.5 * i), 11.0), (-1.2 - 1.6 * i, s * (9.4 + 0.5 * i), 13.0 - i)], 0.85, hn, n=6, steps=5) for i in range(2)])
        body.add(*[claw([(-4.0 + 0.2 * abs(i - 1), 0, 7.4 - 3.4 * i), (-6.0, 0, 8.6 - 3.4 * i), (-7.2, 0, 7.8 - 3.4 * i)], 0.8, hn, n=5, steps=5) for i in range(3)])
        body.add(tube([b.at(0.82, a, 0.35)[0] for a in np.arange(R(18, 8)) * tau / R(18, 8)], 0.75, dk, 5, closed=True), ball((2.9, 0, -5.6), (0.9, 1.9, 1.6), brass.but(bias=1.0), 9, 6), *[ball((3.7, s * 0.7, -5.4), (0.35, 0.45, 0.5), on(BLACK, 1.4), 6, 4) for s in (-1, 1)])
    o = [(-2.6, 0), (2.6, 0), (2.9, -4), (1.4, -6.4), (0.4, -5.2), (-0.8, -7.4), (-2.8, -4.4)]
    for x, d, l in ((3.0, 0.10, 1.0), (-3.6, -0.22, 1.1)): body.add(plate([(a, c * l) for a, c in o[::-1]], 0.5, dk.but(gloss=0.1)).turn('y', d).move(x, 0, -6.2))
    # the head on its thick neck, a bull's horns, a jaw full of teeth, a beard of coals
    h = Trunk([(8.4, 0, 11.0), (7.2, 0, 11.8), (4.6, 0, 13.4), (1.2, 0, 14.6), (-2.0, 0, 14.0), (-3.2, 0, 13.0)], (1.5, 2.5, 3.3, 4.3, 3.7, 1.2), (1.0, 1.7, 2.8, 3.7, 3.5, 1.2)); hc = h.coat(sk, None, deep); head = h.body(hc, 17, 11)
    head.add(ball((4.3, 0, 9.4), (3.8, 2.9, 1.7), deep, 12, 7), ball((3.0, 0, 9.6), (2.8, 2.6, 2.4), deep, 9, 6))
    for s in (-1, 1):
        head.add(horn([(1.2, s * 3.0, 16.2), (0.4, s * 6.4, 17.2), (1.4, s * 9.4, 19.2), (3.6, s * 10.2, 22.4), (5.8, s * 8.6, 25.4)], 1.75, dk.mix(hn, 0.35, gloss=0.6), hn, 9, 10, 4)); p, d = h.at(0.47, s * 0.86); head.add(lamp(p, (0.7, 1.25, 0.72), ey, d + np.array([0.7, 0, 0]), BLACK, None, False, -0.5 * s))
        head.add(ear((0.0, s * 3.6, 14.6), (-3.4, s * 9.0, 15.4), 1.35, 0.6, sk, PINK.mix(dk, 0.4), 0.45, (1, 0, 0.3)))
        if fine():
            head.add(tube([p + np.array([1.2, -0.9 * s, -0.1]), p + np.array([0.3, 0.1 * s, 1.15]), p + np.array([-1.4, 0.9 * s, 1.9])], [0.5, 0.9, 0.35], on(deep, 0.9), 6), ball((8.4, s * 0.85, 11.8), (0.45, 0.4, 0.4), on(BLACK, 0.8), 6, 4))
            head.add(*[claw([(6.6 - 1.4 * i, s * (1.2 + 0.65 * i), 9.8), (7.0 - 1.4 * i, s * (1.4 + 0.65 * i), 11.0 + (i == 0) * 0.8), (6.8 - 1.4 * i, s * (1.35 + 0.65 * i), 11.8 + (i == 0) * 1.1)], 0.42, CREAM.but(bias=0.8), n=5, steps=4) for i in range(3)])
    if fine(): head.add(*[claw([(5.2 - 0.6 * abs(i), 0.9 * i, 8.4), (6.0 - 0.8 * abs(i), 1.1 * i, 6.4), (5.6 - 0.8 * abs(i), 1.0 * i, 4.6 + 0.8 * abs(i))], 0.75, dk, n=5, steps=5) for i in (-2, -1, 0, 1, 2)])
    A, B = skinwing(27.0, dk.mix(sk, 0.30, gloss=0.3), sk.mix(dk, 0.25, gloss=0.35), hn, 1.15)
    au = limb([(-1.2, 0, 2.0), (1.6, 0.2, 2.7, 2.6), (5.0, 0, 2.2), (8.6, 0, 1.6)], sk, 10, 7); al = limb([(-0.6, 0, 1.7), (2.4, 0.2, 2.2), (5.4, 0, 1.7), (7.4, 0, 1.3)], sk.mix(dk, 0.2, gloss=0.35), 10, 7); al.add(ball((8.4, 0, 0), (1.9, 1.8, 1.2), deep, 9, 6))
    al.add(*[claw([(9.2, 1.25 * j, 0.2), (11.6, 1.8 * j, 0.6), (13.2, 1.9 * j, -0.9)], 0.72, hn, n=6, steps=5) for j in (-1, 0, 1)], claw([(7.6, 1.6, 0.2), (8.8, 3.2, 0.9), (10.4, 3.4, 0.6)], 0.6, hn, n=5, steps=4))
    if fine(): al.add(lathe([(-1.5, 1.95), (-1.2, 2.35), (1.2, 2.2), (1.5, 1.8)], brass, 12).move(5.6, 0, 0), *[claw([(5.6, 0, 2.0), (5.0, 0, 3.8), (4.0, 0, 4.8)], 0.6, hn, n=5, steps=4)])
    # a goat's leg, hanging bent
    leg = limb([(-0.8, 0, 1.6), (1.8, 0.5, 2.7, 2.5), (6.0, 0, 1.5)], sk.mix(dk, 0.15, gloss=0.2), 10, 6).aim((0, 0, 0), (0.55, 0.10, -0.83), (1, 0, 0)); leg.add(limb([(-0.5, 0, 1.4), (2.6, -0.3, 1.2), (5.6, 0, 0.9)], deep, 9, 5).aim((3.4, 0.6, -5.0), (-0.62, 0, -0.78), (-1, 0, 0)), limb([(-0.4, 0, 0.95), (3.6, 0, 0.85)], dk, 8, 4).aim((0.0, 0.6, -9.2), (0.30, 0, -0.95), (1, 0, 0)))
    leg.add(lathe([(0, 0.95), (0.6, 1.2), (2.6, 1.75), (2.8, 1.5)], hn.mix(BLACK, 0.72, gloss=0.6), 9).turn('y', pi / 2).move(1.0, 0.6, -12.2)) if fine() else None
    tl = limb([(0, 0, 2.0), (6, 0, 1.4), (13, 0, 0.95), (19, 0, 0.75)], sk.mix(dk, 0.2, gloss=0.35), 8, 10); tl.add(flat([(18.0, 0), (19.0, 3.0), (25.0, 0), (19.0, -3.0)], 1.0, dk, 0.3))
    return dict(body=body, head=head, wingA=A, wingB=B, armU=au, armL=al, leg=leg, tail=tl, flame=tongue(10, 2.1, fl, ey))


# --- The Fairy -----------------------------------------------------------------------------------------------------------

def fairy():
    gl = look('FairyGlow', 0.2); co = Mat(1.0, 0.86, 0.78, 0.25); wh = look('FairyCore', 0.2); wn = look('FairyWing'); hair = Mat(1.0, 0.80, 0.42, 0.45); leaf = Mat(0.56, 0.86, 0.52, 0.2)
    b = lathe([(-0.6, 1.5), (0.6, 1.25), (2.0, 1.75), (3.1, 1.5), (3.6, 0.7), (4.6, 0.62)], gl.but(ramp=lambda x, y, z: tuple(np.array(gl.rgb) * (1 - ss(2.9, 3.1, x)) + np.array(co.rgb) * ss(2.9, 3.1, x))), 12, False, False).turn('y', UP)
    pt = gl.but(); pt.ramp = lambda x, y, z: tuple(np.array(gl.rgb) + (np.array(wh.rgb) - np.array(gl.rgb)) * ss(-3.4, -7.0, z) if z < -3.4 else np.array(gl.rgb) * (0.88 + 0.12 * ss(0.5, -3.4, z)))
    for r, l, k, m in ((1.0, 6.6, 6, pt), (0.65, 4.6, 5, pt)) if fine() else ((1.0, 6.4, 5, pt),):  # a skirt of petals, two rows
        for i in range(k):
            a = tau * i / k + (0.5 if l < 5 else 0); u = np.linspace(0, 1, R(6, 4)); w = np.interp(u, [0, 0.35, 0.75, 1], [0.7, 1.9, 1.9, 0.3]) * (6 / k) ** 0.5
            rows = [[(r * (0.9 + 3.4 * v ** 0.8) - 0.5 * (j * j), w[n] * j, 0.4 - l * v + (0.7 * v * v if v > 0.7 else 0)) for j in (-1, 0, 1)] for n, v in enumerate(u)]; b.add(surf(np.array(rows, float), pt, 0.22, pt, False, (0, 0, -3), walls='').turn('z', a))
    for s in (-1, 1): b.add(tube([(0.0, s * 0.8, -3.0), (0.5, s * 0.8, -6.8), (-0.5, s * 0.8, -10.2)], [0.62, 0.48, 0.34], co, 6), claw([(-0.5, s * 0.8, -9.8), (0.3, s * 0.8, -11.0), (1.0, s * 0.8, -12.0)], 0.5, gl, n=6, steps=4))
    b.add(ball((0.2, 0, 6.4), (2.3, 2.25, 2.3), co, 13, 9))  # the head, a bun of gold hair with a flower in it
    b.add(ball((-0.75, 0, 7.0), (2.35, 2.65, 2.25), hair, 13, 8), ball((-1.6, 0, 9.4), (1.45, 1.45, 1.3), hair, 10, 6))
    if fine():
        b.add(*[claw([(1.0, s * 1.9, 8.2), (1.5, s * 2.45, 6.4), (1.1, s * 2.2, 4.6)], 0.55, hair, n=5, steps=5) for s in (-1, 1)], *[ball((2.25, s * 0.85, 6.35), (0.28, 0.36, 0.52), on(Mat(0.24, 0.14, 0.34, 0.9), 0.9), 7, 5) for s in (-1, 1)], ball((2.4, 0, 5.35), (0.2, 0.42, 0.16), on(PINK, 0.8), 6, 4))
        b.add(*[ear((0.1, s * 2.1, 6.4), (-0.9, s * 4.1, 7.5), 0.55, 0.25, co, None, 0.3, (1, 0, 0.2)) for s in (-1, 1)], *[ball((-0.2 + 0.75 * math.cos(tau * i / 5), 1.7 + 0.35 * math.sin(tau * i / 5), 8.9 + 0.6 * math.sin(tau * i / 5)), (0.5, 0.3, 0.5), on(wh, 0.5), 6, 4) for i in range(5)], ball((0.0, 2.0, 8.9), 0.4, on(hair, 0.9), 6, 4), hoop((0, 0, 0.7), (0, 0, 1), 1.36, 0.26, leaf, 14, 5))
    ar = tube([(0, 0, 0), (2.2, 0.15, 0.2), (4.4, 0, 0)], [0.56, 0.45, 0.36], co, 6); ar.add(ball((0.1, 0, 0), (0.85, 0.75, 0.75), gl, 8, 5), ball((4.7, 0, 0), 0.48, co, 7, 5))
    star = [(1.7 * (1 if i % 2 == 0 else 0.44) * math.cos(tau * i / 10), 1.7 * (1 if i % 2 == 0 else 0.44) * math.sin(tau * i / 10)) for i in range(10)]
    wd = tube([(-1.2, 0, 0), (4.4, 0, 0)], 0.2, Mat(0.93, 0.76, 0.40, 0.8), 5); wd.add(plate(star, 0.35, shine(Mat(1.0, 0.95, 0.62), 1, 1.2)).move(5.6, 0, 0))
    wi = dict(pane=tuple(wn.rgb), root=tuple(gl.rgb), alpha=0.50); return dict(body=b, arm=ar, wand=wd, wingF=wing(11.5, 7.2, lighter(gl, 0.35), thick=0.24, **wi), wingH=wing(8.0, 5.6, lighter(gl, 0.35), thick=0.2, **wi))


# --- The Butterfly -------------------------------------------------------------------------------------------------------

def sail(L, lead, back, rim, spots, dark, pale):
    """A butterfly's wing out along x, y ahead, white for its colour, a dark rim with pale spots, dark veins from the root."""
    n = R(11, 5); c = R(9, 4); U = np.linspace(0, 1, n); V = np.linspace(0, 1, c); f = lambda u, v: np.array([L * u * (1 - 0.10 * (2 * v - 1) ** 2 * u), lead(u) * v + back(u) * (1 - v), 0.0]); body = Mat(1, 1, 1, 0.2)
    q = surf(np.array([[f(u, v) for v in V] for u in U]), body, 0.3, body, False, (L / 2, 0, -9), walls='')
    def tone(p, m):
        u = min(1, max(0, p[0] / L)); v = (p[1] - back(u)) / max(0.2, lead(u) - back(u)); e = max(ss(1 - rim, 1 - rim * 0.55, u), ss(1 - rim * 0.55, 1 - rim * 0.2, v), ss(rim * 0.75, rim * 0.35, v) * ss(0.25, 0.4, u)); k = 0.72 + 0.28 * ss(0.0, 0.5, u); return Mat(*[k * (1 - e) + a * e for a in dark.rgb], 0.2)
    q.paint(tone)
    if fine():
        for v0, v1, u1 in ((0.55, 0.92, 0.86), (0.5, 0.68, 0.90), (0.45, 0.44, 0.90), (0.4, 0.20, 0.84)): q.add(tube([f(u, v0 + (v1 - v0) * u / u1) for u in np.linspace(0.04, u1, R(6, 4))], [0.34 * (1 - 0.5 * w) for w in np.linspace(0, 1, R(6, 4))], on(dark, 0.4), 4))
        for v in spots: q.add(ball(f(0.945, v), (0.05 * L, 0.05 * L, 0.24), on(pale, 0.7), 7, 4))
        q.add(ball(f(0.52, 0.62), (0.085 * L, 0.075 * L, 0.24), on(dark, 0.5), 9, 4), ball(f(0.52, 0.62), (0.045 * L, 0.04 * L, 0.32), on(pale, 0.9), 7, 4))
    return q


def butterfly():
    dk = Mat(0.17, 0.10, 0.12, 0.4); pale = Mat(1.0, 1.0, 0.94, 0.3); fz = Mat(0.42, 0.30, 0.26, 0.1); c = lambda *k: curve(np.linspace(0, 1, len(k)), k)
    b = Belly([(1.4, 0, 0.2), (-2.4, 0, 0), (-6.8, 0, -1.2)], (1.1, 1.15, 0.25), (1.1, 1.15, 0.25)); q = stripes(b, 5, [fz, pale.mix(fz, 0.35)]) if fine() else tube([(1.4, 0, 0.2), (-2.4, 0, 0), (-6.8, 0, -1.2)], [1.1, 1.1, 0.2], fz, 5)
    q.add(ball((2.4, 0, 0.5), (2.1, 1.55, 1.5), fz, 10, 7), ball((5.0, 0, 0.7), (1.15, 1.2, 1.1), dk, 9, 6))
    for s in (-1, 1):
        q.add(ball((5.5, s * 0.8, 0.9), (0.6, 0.55, 0.65), Mat(0.05, 0.04, 0.06, 1.0, bias=0.4), 7, 5), feeler([(5.6, s * 0.4, 1.5), (7.8, s * 1.6, 3.8), (10.4, s * 3.4, 4.8)], 0.24, dk, pale, 8))
        if fine(): q.add(*[tube([(2.6 - 1.2 * i, s * 1.0, -0.6), (3.0 - 1.8 * i, s * 2.4, -1.6), (2.4 - 2.2 * i, s * 2.2, -3.4)], 0.18, dk, 4) for i in range(3)])
    F = sail(16.0, c(1.6, 5.4, 8.6, 10.0, 7.4), c(-1.4, -2.0, -1.6, 0.0, 3.4), 0.20, (0.2, 0.4, 0.6, 0.8), dk, pale); H = sail(11.5, c(1.4, 2.8, 2.6, 1.0, -2.2), c(-1.4, -6.2, -9.4, -10.0, -7.4), 0.24, (0.25, 0.5, 0.75), dk, pale)
    return dict(body=q, wingF=F, wingH=H)


# --- The Wyvern ----------------------------------------------------------------------------------------------------------

def wyvern():
    bd = look('WyvBody', 0.5); be = look('WyvBelly', 0.4); dk = look('WyvDark', 0.4); mb = look('WyvMembrane', 0.35); go = look('WyvGold', 0.75); hot = look('WyvHot')
    def scutes(T, u0, u1, k, wide):  # plates across a belly
        q = Part()
        for i in range(R(k, 3)):
            u = u0 + (u1 - u0) * i / max(1, R(k, 3) - 1); p, d = T.at(u, pi, 0.05); w = T.w(u); q.add(ball((0, 0, 0), (1.75, w * wide, 0.7), lighter(be, 0.22, gloss=0.45, bias=0.3), 10, 5).aim(p, T.way(u), -d))
        return q
    b = Trunk([(15, 0, 2.6), (11, 0, 1.4), (4, 0, 0.2), (-5, 0, -0.4), (-12, 0, 0.0), (-15, 0, 0.2)], (3.4, 5.4, 7.2, 6.0, 4.4, 3.6), (3.6, 5.6, 6.8, 5.8, 4.4, 3.6)); body = b.body(b.coat(bd, be, dk.mix(bd, 0.45), (-0.8, -0.25), (0.30, 0.95)), 20, 15)
    if fine(): body.add(scutes(b, 0.08, 0.88, 9, 0.62))
    for i in range(R(7, 4)):
        u = 0.06 + 0.86 * i / (R(7, 4) - 1); p, d = b.at(u, 0, -0.4); l = 5.2 - 2.0 * abs(u - 0.45); body.add(claw([p, p + np.array([-1.2, 0, l * 0.6]), p + np.array([-3.6, 0, l])], 1.3, go, n=6, steps=5))
    if best(): body.add(*[ball(b.at(0.16 + 0.10 * i, s * (0.5 + 0.22 * j), 0.0)[0], (1.5, 1.0, 0.55), on(bd.mix(dk, 0.35, gloss=0.5), 0.25), 6, 4) for i in range(7) for j in (0, 1) for s in (-1, 1)])
    n = Trunk([(-2, 0, 0), (4, 0, 0), (10, 0, 0), (16, 0, 0)], (5.2, 4.8, 3.9, 3.3), (5.2, 4.8, 3.9, 3.3)); neck = n.body(n.coat(bd, be, dk.mix(bd, 0.45), (-0.8, -0.25), (0.30, 0.95)), 14, 9)
    if fine(): neck.add(scutes(n, 0.10, 0.95, 6, 0.66))
    for i in range(R(4, 3)): x = 1.5 + 3.6 * i * (4 / R(4, 3)); neck.add(claw([(x, 0, 4.2 - 0.09 * x), (x - 1.2, 0, 7.0 - 0.12 * x), (x - 3.2, 0, 8.6 - 0.14 * x)], 1.15, go, n=6, steps=5))
    # the head round its joint: a long wedge of a skull, swept horns, a web of a cheek fin
    h = Trunk([(16.4, 0, -0.4), (14.0, 0, 0.4), (8.4, 0, 1.4), (3.4, 0, 2.4), (-0.6, 0, 1.6), (-2.6, 0, 0.6)], (1.3, 2.3, 2.9, 4.7, 4.4, 2.8), (0.9, 1.5, 2.1, 3.5, 3.8, 2.8)); head = h.body(h.coat(bd, None, dk.mix(bd, 0.4)), 17, 13)
    head.add(claw([(13.6, 0, 1.6), (14.2, 0, 3.6), (13.0, 0, 5.2)], 0.9, go, n=6, steps=5))
    for s in (-1, 1):
        head.add(horn([(-0.4, s * 2.6, 4.2), (-5.6, s * 4.4, 6.6), (-11.0, s * 6.4, 7.4), (-15.4, s * 7.0, 10.0)], 1.55, go.mix(dk, 0.25, gloss=0.6), lighter(go, 0.35), 8, 9, 4)); p, d = h.at(0.50, s * 0.95); head.add(lamp(p, (0.75, 1.35, 0.9), go, d + np.array([0.4, 0, 0]), dk, BLACK if fine() else None, True, -0.25 * s))
        head.add(web([[(1.0, s * 4.0, 1.0), (-1.0, s * 4.0, -1.8)], [(-3.6, s * 7.6, 3.0), (-4.4, s * 6.4, -2.0)], [(-8.4, s * 10.0, 4.4), (-7.6, s * 8.4, -1.2)]], mb, 0.4)) if not far() else None
        if fine():
            head.add(*[tube([(1.0, s * 4.0, 1.0 - 1.2 * i), (-3.8, s * (7.6 - 0.6 * i), 3.0 - 2.4 * i), (-8.6, s * (10.2 - 0.9 * i), 4.6 - 2.9 * i)], [0.6, 0.45, 0.12], on(go, 0.5), 5) for i in range(3)], tube([p + np.array([2.0, -0.8 * s, 0.7]), p + np.array([0.2, 0.1 * s, 1.5]), p + np.array([-2.0, 0.5 * s, 2.0])], [0.4, 0.8, 0.3], on(dk.mix(bd, 0.3), 0.9), 6), ball((15.4, s * 1.1, 0.7), (0.6, 0.4, 0.4), on(BLACK, 0.7), 6, 4))
            head.add(teeth([(14.6, s * 1.4, -0.9), (10.6, s * 2.3, -0.5), (6.6, s * 3.0, -0.4)], 1.6, CREAM, 6, 0.42, (0.05, 0, -1), 0.4, 3 + s))
    jw = Trunk([(12.4, 0, 0.0), (10.6, 0, -0.3), (5.0, 0, -0.5), (0.0, 0, -0.4), (-1.6, 0, 0)], (1.0, 1.9, 2.6, 3.4, 2.0), (0.6, 0.95, 1.2, 1.6, 1.2)); jaw = jw.body(jw.coat(bd.mix(dk, 0.2, gloss=0.4), be), 13, 9); jaw.add(ball((5.8, 0, 0.55), (4.6, 1.5, 0.5), Mat(0.86, 0.34, 0.30, 0.6), 9, 5))
    if fine(): jaw.add(*[teeth([(11.6, s * 1.1, 0.5), (7.0, s * 2.1, 0.5), (3.0, s * 2.7, 0.7)], 1.4, CREAM, 5, 0.38, (0.05, 0, 1), 0.4, 7 + s) for s in (-1, 1)], *[claw([(2.0 + 2.2 * i, s * 1.6, -1.2), (0.8 + 2.2 * i, s * 2.0, -2.6), (-0.8 + 2.2 * i, s * 2.1, -3.2)], 0.45, go, n=5, steps=4) for i in range(2) for s in (-1, 1)])
    t = Trunk([(0, 0, 0), (12, 0, 0), (26, 0, 0), (40, 0, 0), (50, 0, 0)], (4.0, 3.5, 2.5, 1.6, 0.9), (4.0, 3.5, 2.5, 1.6, 0.9)); tail = t.body(t.coat(bd, be, dk.mix(bd, 0.45), (-0.8, -0.25), (0.30, 0.95)), 13, 20)
    for i in range(R(10, 5)): x = 2 + 42 * i / (R(10, 5) - 1); r = float(np.interp(x, [0, 12, 26, 40, 50], [4.0, 3.5, 2.5, 1.6, 0.9])); tail.add(claw([(x, 0, r * 0.8), (x + 1.6, 0, r + 1.6), (x + 3.4, 0, r * 0.8 + 2.6)], 0.25 * r + 0.35, go, n=5, steps=4))
    for s in (-1, 1): tail.add(web([[(43, s * 0.6, 0), (47, s * 0.4, 0)], [(47.5, s * 5.2, 0.4), (52, s * 3.4, 0)], [(54, s * 8.0, 0.8), (57, s * 1.6, 0)]], mb, 0.5), tube([(43, s * 0.6, 0), (47.5, s * 5.4, 0.4), (54.4, s * 8.4, 0.8)], [0.7, 0.55, 0.15], go, 5))
    tail.add(tube([(46, 0, 0), (53, 0, 0), (60, 0, 0.4)], [1.0, 0.7, 0.12], go, 6))
    A, B = skinwing(44.0, mb, bd.mix(dk, 0.30, gloss=0.5), go, 0.9)
    lg = limb([(-1, 0, 2.6), (2.0, 0.4, 3.2, 3.0), (7.6, 0, 1.9)], bd, 11, 7).aim((0, 0, 0), (-0.45, 0.12, -0.88), (1, 0, 0)); lg.add(limb([(-0.6, 0, 1.8), (3.4, -0.3, 1.5), (7.4, 0, 1.0)], bd.mix(dk, 0.2, gloss=0.5), 9, 6).aim((-3.3, 0.9, -6.4), (-0.86, 0, -0.5), (0, 0, -1)))
    lg.add(*[claw([(-9.2, 0.9 + 0.7 * j, -10.2), (-10.6, 0.9 + 1.9 * j, -12.2), (-9.2, 0.9 + 2.2 * j, -14.0)], 0.8, go, n=6, steps=5) for j in (-1, 0, 1)]); return dict(body=body, neck=neck, head=head, jaw=jaw, tail=tail, wingA=A, wingB=B, leg=lg)


# --- The Bee -------------------------------------------------------------------------------------------------------------

def bee():
    am = look('BeeGold', 0.35); dk = Mat(0.16, 0.10, 0.06, 0.5); fz = lighter(am, 0.45, gloss=0.05); b = Belly([(-0.6, 0, 0.2), (-4.4, 0, 0.2), (-8.8, 0, -0.9), (-11.4, 0, -2.0)], (3.6, 4.9, 3.6, 0.8), (3.5, 4.7, 3.4, 0.8)); q = stripes(b, 5, [am, dk])
    q.add(claw([(-11.0, 0, -1.9), (-13.0, 0, -2.7), (-15.0, 0, -3.8)], 0.8, dk, n=5, steps=4), ball((2.2, 0, 0.6), (3.5, 3.9, 3.8), fz, 11, 7), ball((6.2, 0, 0.2), (2.6, 3.0, 2.8), dk, 11, 7))
    if best(): q.add(Trunk([(4.8, 0, 0.6), (2.2, 0, 0.6), (-0.6, 0, 0.4)], (3.0, 4.0, 3.3), (3.0, 3.9, 3.2)).fur((0.2, 0.55), 2.6, fz, 11, 3, 0.4, 0.4))
    for s in (-1, 1):
        q.add(ball((7.0, s * 1.75, 0.8), (1.6, 1.45, 2.0), Mat(0.08, 0.05, 0.05, 1.0, bias=0.3), 9, 6), feeler([(7.4, s * 0.8, 2.6), (9.0, s * 1.8, 5.0), (11.4, s * 3.0, 5.4)], 0.32, dk, am, 6))
        q.add(*[tube([(3.6 - 2.2 * i, s * 2.4, -1.8), (4.4 - 3.0 * i, s * 4.6, -2.8), (3.6 - 3.4 * i, s * 4.2, -5.8)], [0.5, 0.42, 0.2], dk, 4) for i in range(3)]) if fine() else None
    w = dict(pane=(0.92, 0.98, 1.0), root=(1.0, 0.86, 0.5), alpha=0.42); return dict(body=q, wingF=wing(11.0, 6.6, dk, thick=0.26, **w), wingH=wing(7.6, 5.0, dk, thick=0.22, **w))


# --- The Treant ----------------------------------------------------------------------------------------------------------

def clump(p, r, m, s):
    """A ball of leaves: rows of them all round, paler to the light."""
    q = Part(); cm = m.but(); cm.ramp = lambda x, y, z: tuple(np.array(m.rgb) * (0.60 + 0.55 * ss(-r * 0.7, r * 0.8, z))); q.add(ball((0, 0, 0), (r * 0.93, r * 0.93, r * 0.74), cm, 9, 6))
    if fine(): q.add(mane((r * 0.95, r * 0.95, r * 0.95), [cm, cm, cm] if best() else [cm, cm], 7, r * 0.72, 0.35, 1.75, seed=s, lift=0.42, wild=0.45, dim=0.0).turn('y', UP).scale(1, 1, 0.82))
    return q.turn('z', s * 1.3).move(*p)


def treant():
    bark = look('RootBark', 0.05); hi = look('RootBarkHi', 0.06); knot = look('RootKnot', 0.04); thorn = look('RootThorn', 0.3); leaf = Mat(0.20, 0.50, 0.28, 0.06); light = leaf.mix(Mat(0.45, 0.80, 0.40), 0.55, gloss=0.06); eye_ = Mat(1.0, 0.80, 0.25); moss = Mat(0.36, 0.52, 0.22, 0.03)
    ridge = lambda a, z: 1 + 0.075 * math.cos(9 * (a + 0.012 * z)) + (0.035 * math.cos(17 * (a - 0.02 * z)) if best() else 0)
    c = bark.but(); c.ramp = lambda x, y, z: tuple(np.array(bark.rgb) * (0.72 + 0.42 * (0.5 + 0.5 * math.cos(9 * (math.atan2(y, x) + 0.012 * z)))) * (0.85 + 0.2 * ss(0, 40, z)))
    prof = [(-1, 19), (3, 15.6), (9, 13.2), (19, 12.0), (30, 12.6), (39, 12.0), (46, 9)]; Z = np.linspace(-1, 46, R(14, 6)); k = sides(40, 10); W_ = [p[1] for p in prof]; tr = skin([np.array([(r * ridge(a, z) * math.cos(a) + 0.8 * math.sin(z * 0.08), r * 1.06 * ridge(a, z) * math.sin(a), z) for a in np.arange(k) * tau / k]) for z, r in zip(Z, np.interp(Z, [p[0] for p in prof], W_))], c); t = tr.tree()
    front = lambda y, z: touch(t, (120, y, z), (0, y * 0.9, z))[0]
    for s in (-1, 1):  # eyes burning deep in two knotholes, under brows of wood
        p = front(s * 5.0, 27.5); n = np.array([1.0, s * 0.38, 0.05]); tr.add(ball((0, 0, 0), (1.5, 3.3, 2.7), on(knot, 0.5), 13, 7).aim(p, n), lamp(p + n * 1.1, (0.9, 1.9, 1.25), eye_, n, None, None, best(), -0.35 * s))
        if not far(): tr.add(tube([p + np.array([-0.4, s * 4.6, 0.2]), p + np.array([0.8, s * 3.0, 2.6]), p + np.array([1.2, s * -0.4, 2.7]), p + np.array([1.4, s * -3.4, 0.9])], [0.7, 1.7, 2.0, 1.0], on(hi, 0.8), 7), tube([p + np.array([-0.2, s * 4.0, -1.0]), p + np.array([0.7, s * 1.0, -3.1]), p + np.array([0.7, s * -2.6, -2.0])], [0.4, 0.95, 0.4], on(hi.mix(bark, 0.4), 0.7), 6))
    p = front(0, 23.0); tr.add(horn([p + np.array([-1.2, 0, 1.8]), p + np.array([2.0, 0, 0.8]), p + np.array([5.2, 0.6, 1.0]), p + np.array([7.6, 0.2, 3.0])], 1.8, bark, hi, 7, 7))  # a broken branch for a nose
    p = front(0, 16.6); m = [(-6.2, 0.9), (-3.4, -0.9), (0, -1.5), (3.4, -0.9), (6.2, 0.9), (3.4, 1.7), (1.2, 0.7), (-1.4, 1.9), (-3.4, 0.9)]; tr.add(plate(m, 1.3, on(darker(knot, 0.5), 0.9)).move(p[0] - 0.5, 0, 16.4)) if not far() else tr.add(box((p[0], 0, 16.4), (0.8, 5.0, 0.9), on(knot, 1)))
    if fine():
        tr.add(*[tube([(p[0] - 0.6, y0, z0), (p[0] + 0.9, (y0 + y1) / 2, (z0 + z1) / 2 + b_), (p[0] - 0.6, y1, z1)], [0.5, 1.15, 0.5], on(hi, 0.8), 6) for y0, z0, y1, z1, b_ in ((-7.4, 17.4, 0.4, 14.2, -0.8), (7.4, 17.4, -0.4, 14.2, -0.8))])
        for i in range(9): g = 0.95 + 4.4 * i / 8; q0, q1, q2 = [touch(t, (120 * math.cos(g + d), 120 * math.sin(g + d), z), (0, 0, z))[0] for d, z in ((0, 7), (0.06, 22 + 4 * (i % 3)), (0.02, 38 - 3 * (i % 2)))]; tr.add(tube(smooth_path([q0, q1, q2], R(8, 4)), np.interp(np.linspace(0, 1, R(8, 4)), [0, 0.4, 1], [0.7, 1.35, 0.4]), hi.mix(bark, 0.35), 5))
        for g, z, r in ((0.95, 10, 3.2), (1.2, 13.5, 2.4), (1.02, 16.4, 1.8), (-1.5, 24, 2.6), (-1.7, 28, 1.9)): q0, n = touch(t, (120 * math.cos(g), 120 * math.sin(g), z), (0, 0, z)); tr.add(lathe([(-0.4, r), (0.3, r * 1.05), (0.7, r * 0.7), (0.9, 0.05)], Mat(0.86, 0.48, 0.30, 0.3), 12, False).turn('y', UP).move(q0[0] + n[0] * r * 0.4, q0[1] + n[1] * r * 0.4, q0[2]), lathe([(-0.55, r * 0.92), (-0.3, r * 0.98)], CREAM, 12).turn('y', UP).move(q0[0] + n[0] * r * 0.4, q0[1] + n[1] * r * 0.4, q0[2]))
        for g, z, r in ((2.4, 30, 3.6), (3.6, 12, 4.2), (-0.7, 8, 3.2), (-2.6, 34, 3.4)): q0, n = touch(t, (120 * math.cos(g), 120 * math.sin(g), z), (0, 0, z)); tr.add(ball((0, 0, 0), (0.7, r, r * 0.75), on(moss, 0.2), 9, 5).aim(q0, n))
    for i in range(5): g = tau * i / 5 + 0.3; tr.add(tube(smooth_path([(3 * math.cos(g), 3 * math.sin(g), 38), (8 * math.cos(g), 8 * math.sin(g), 45), (13 * math.cos(g + 0.2), 13 * math.sin(g + 0.2), 51)], R(6, 3)), np.linspace(4.4, 1.6, R(6, 3)), bark.mix(knot, 0.35), 8))
    rt = Part(); P = smooth_path([(-3, 0, 3.0), (3, 0, 2.2), (9, 0.8, -1.4), (15, -0.8, -3.6), (21, 0.8, -5.6), (26, 0, -7.6)], R(12, 6)); rt.add(tube(P, np.interp(np.linspace(0, 1, len(P)), [0, 0.3, 0.7, 1], [5.0, 4.0, 2.4, 0.5]), bark, 9))
    if fine(): rt.add(claw([(9, 1.6, -1.6), (13, 5.4, -3.8), (17.6, 7.6, -6.8)], 1.8, bark.mix(knot, 0.2), n=6, steps=6), claw([(13, -1.6, -2.8), (16.6, -5.0, -4.6), (20.6, -6.4, -7.2)], 1.4, bark.mix(knot, 0.2), n=6, steps=6), claw([(17, -0.4, -2.6), (17.6, 0.4, 0.2), (19.6, 0.8, 1.4)], 0.7, thorn, n=5, steps=5), tube([p + np.array([0, 0.3, r]) for p, r in zip(P[1:-2], np.interp(np.linspace(0, 1, len(P))[1:-2], [0, 0.3, 0.7, 1], [4.8, 3.8, 2.2, 0.4]))], 0.75, hi.mix(bark, 0.3), 4))
    au = limb([(-3, 0, 4.4), (3, 0, 4.0), (8, 0.8, 3.3), (13, 0, 3.4), (17, 0, 2.8)], bark, 10, 9); al = limb([(-1.2, 0, 3.0), (3, 0.4, 3.2), (8, 0, 2.4), (11, 0, 2.3)], bark, 10, 8); al.add(*[claw([(10.4, 1.5 * j, 0.3 * (1 - abs(j))), (14.0, 2.9 * j, 0.6), (17.4, 3.5 * j, -0.6), (19.2, 3.5 * j, -2.6)], 1.25, hi, n=6, steps=7) for j in (-1, 0, 1)], claw([(8.6, 2.0, -0.6), (10.8, 4.8, -1.6), (13.6, 5.2, -2.8)], 1.1, hi, n=6, steps=5))
    au.add(clump((15.6, 0, 4.4), 6.0, light, 21), clump((11.0, 2.6, 3.8), 4.2, leaf, 22) if fine() else Part())
    if fine(): au.add(*[tube([(x, 0.4 * s, 3.2), (x + 4, 1.6 * s, 3.3), (x + 8, 0.6 * s, 2.8)], [0.4, 0.8, 0.3], hi.mix(bark, 0.35), 5) for x, s in ((-1, 1), (1, -1))]); al.add(tube([(0, 0.8, 2.8), (4, -0.6, 3.1), (9, 0.4, 2.3)], [0.4, 0.8, 0.3], hi.mix(bark, 0.35), 5), claw([(5.0, 0, 2.8), (4.6, 0.6, 5.2), (6.0, 0.8, 7.0)], 0.7, thorn, n=5, steps=5))
    A, B = Part(), Part()
    for i in range(7): g = tau * i / 7 + 0.45; A.add(clump((13.0 * math.cos(g), 13.0 * math.sin(g), 49 + 3.4 * (i % 2)), 10.4 + (i % 3) * 0.7, leaf if i % 2 else leaf.mix(light, 0.40, gloss=0.06), i))
    for i in range(3): g = tau * i / 3; B.add(clump((5.6 * math.cos(g), 5.6 * math.sin(g), 58.5 + i), 9.8, light.mix(leaf, 0.35 * (i % 2), gloss=0.06), 11 + i))
    B.add(clump((0, 0, 65), 7.6, lighter(light, 0.12), 17))
    if fine(): A.add(*[ball((0, 0, 0), (1.5, 1.5, 1.5), Mat(0.92, 0.30, 0.22, 0.7), 8, 6).move((13 + 9.6) * math.cos(g), (13 + 9.6) * math.sin(g), 48 + 5 * rnd(i, 4)) for i, g in enumerate(np.arange(6) * 1.05 + 0.1)])
    return dict(trunkF=tr, root=rt, armU=au, armL=al, crownA=A, crownB=B)


W = lambda g, **kw: (lambda out, name: write_model(out, name, g, free=PIECES, **kw))
_i = Mat(0.86, 0.22, 0.56, 0.35)
CREATURES = dict(Demon=W(demon), Fairy=W(fairy), Butterfly=W(butterfly), Wyvern=W(wyvern), Imp=W(imp(_i, darker(_i, 0.45), look('RitImpHorn'), Mat(1.0, 0.82, 0.25))), Bee=W(bee), Treant=W(treant, longest=(6.0, 10.0, 20.0)))

if __name__ == '__main__': main(CREATURES)

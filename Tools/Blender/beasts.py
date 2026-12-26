"""The Summoner's beasts in Blender, and the pack animals other abilities call: `Tools/Blender/build.sh beasts [Wolf Bear ...]` writes
Assets/Resources/Models/<Name>.bytes; posed by Game/Views/Models/AbilityBeasts.cs. Sizes are the looks' own units (MsMinionUnit), so reach and tells stay."""
from ability_kit import *

PIECES = ('foreU', 'foreL', 'hindU', 'hindL', 'paw', 'pawH', 'tail', 'legU', 'legL', 'fang', 'wingA', 'wingB', 'armU', 'armL', 'neck', 'tent', 'plume', 'claw')


# --- Four legs ------------------------------------------------------------------------------------------------------------

def wolf(alpha):
    fur = look('AlphaBody' if alpha else 'WolfBody', 0.06); sad = look('AlphaSaddle' if alpha else 'WolfSaddle', 0.06); ruff = look('AlphaMane' if alpha else 'WolfRuff', 0.05); muz = look('AlphaMuzzle' if alpha else 'WolfMuzzle', 0.06)
    pawm = look('WolfPaw', 0.08); nose = look('WolfNose', 0.9); inn = look('WolfEarIn', 0.1); fang = look('WolfFang', 0.7); eyem = look('AlphaEye' if alpha else 'WolfEye'); tip = look('WolfTailTip', 0.06); under = fur.mix(muz, 0.55)
    if alpha: fur = lighter(fur, 0.06); sad = lighter(sad, 0.05)
    def groups():
        b = Trunk([(11.5, 0, 15.8), (7, 0, 15.2), (0, 0, 15.4), (-7, 0, 15.6), (-12.5, 0, 15.2), (-15, 0, 15.0)], (1.0, 5.3, 4.8, 3.7, 4.3, 0.9), (1.4, 6.6, 5.5, 4.2, 4.8, 1.2)); c = b.coat(fur, under, sad)
        body = b.body(c, 20, 15)
        if not far(): body.add(b.fur((0.16, 0.30, 0.44, 0.58, 0.72, 0.86) if best() else (0.2, 0.45, 0.75), 4.6, c, 13, 3, 0.4, 0.24))
        n = Trunk([(4.0, 0, 15.6), (8.0, 0, 18.4), (12.0, 0, 21.4), (14.4, 0, 22.8)], (4.6, 5.0, 4.5, 3.4), (5.6, 5.4, 4.7, 3.4)); nc = n.coat(ruff, ruff, sad if not alpha else ruff, high=(0.5, 0.95)); neck = n.body(nc, 16, 8)
        neck.add(n.fur((0.86, 0.62, 0.38, 0.14) if fine() else (0.8, 0.35), 7.6 if alpha else 5.4, nc, 12, 11, 0.45, 0.42 if alpha else 0.30))
        # its head, looking along x
        h = Trunk([(25.0, 0, 20.6), (22.6, 0, 21.0), (19.0, 0, 21.7), (16.4, 0, 23.0), (13.2, 0, 23.6), (10.4, 0, 22.8)], (0.9, 1.45, 1.95, 3.9, 4.3, 2.2), (0.9, 1.35, 1.8, 3.2, 3.9, 2.0))
        hc = h.coat(fur, muz, sad, (-0.7, 0.3), (0.45, 0.9)); hc0 = hc.ramp; hc.ramp = lambda x, y, z: tuple(np.array(hc0(x, y, z)) + (np.array(muz.rgb) - np.array(hc0(x, y, z))) * ss(17.0, 20.0, x) * 0.75)
        head = h.body(hc, 16, 15); head.add(ball((25.0, 0, 21.0), (0.95, 1.05, 0.8), nose, 9, 6), ball((20.2, 0, 20.3), (3.9, 1.15, 0.5), on(MAW, 0.2), 8, 5))
        if fine(): head.add(h.fur((0.80,), 4.6, hc, 11, 21, 0.4, 0.5))
        for s in (-1, 1):
            head.add(ear((12.6, s * 2.5, 26.0), (11.2, s * 3.9, 32.0), 1.9, 0.85, look('WolfEar', 0.05) if not alpha else sad, inn, face=(1, -0.25 * s, 0.1)))
            p, d = h.at(0.47, s * 0.98); head.add(lamp(p - np.array(d) * 0.1, (0.62, 0.88, 0.58), eyem, d + np.array([0.5, 0, 0]), BLACK, BLACK if best() else None, tilt=-0.35 * s))
            if fine(): head.add(tube([p + np.array([1.3, -s * 0.5, 0.35]), p + np.array([0.1, 0.1 * s, 1.0]), p + np.array([-1.4, 0.5 * s, 1.1])], [0.2, 0.5, 0.25], sad.but(bias=0.8), 5))
            if fine(): head.add(claw([(23.0, s * 0.95, 20.2), (23.1, s * 1.0, 18.9), (22.8, s * 0.95, 17.9)], 0.36, fang, n=5, steps=4), teeth([(24.4, s * 0.45, 20.0), (23.6, s * 0.8, 20.1)], 0.7, fang, 2, 0.16, (0, 0, -1)), teeth([(22.0, s * 1.1, 20.2), (18.8, s * 1.5, 20.4)], 0.8, fang, 4, 0.2, (0, 0, -1)))
        if alpha and fine(): head.add(tube([h.at(0.40, 0.55, 0.05)[0], h.at(0.47, 0.75, 0.12)[0], h.at(0.56, 0.95, 0.05)[0]], 0.16, on(look('AlphaScar'), 1.6), 4))
        jw = Trunk([(23.2, 0, 19.2), (20.0, 0, 18.9), (16.6, 0, 19.2), (13.6, 0, 20.4)], (0.7, 1.2, 1.7, 2.2), (0.45, 0.65, 0.9, 1.3)); jc = jw.coat(muz.mix(sad, 0.18), muz, MAW, high=(0.15, 0.5)); jaw = jw.body(jc, 10, 7)
        if fine():
            for s in (-1, 1): jaw.add(claw([(22.4, s * 0.6, 19.3), (22.6, s * 0.75, 20.4), (22.3, s * 0.7, 21.3)], 0.3, fang, n=5, steps=4), teeth([(21.6, s * 0.75, 19.4), (18.6, s * 1.2, 19.6)], 0.7, fang, 4, 0.18))
            jaw.add(ball((19.6, 0, 19.65), (2.4, 0.8, 0.28), on(PINK, 0.5), 8, 5))
        # what a pose bends: the legs, a brush of a tail
        lf = fur.mix(pawm, 0.45); t = Trunk([(0, 0, 0), (4, 0, 0), (9, 0, 0), (14, 0, 0), (18, 0, 0)], (1.3, 2.3, 2.9, 2.3, 0.4), (1.3, 2.3, 2.9, 2.3, 0.4)); tc = fur.but(); tc.ramp = lambda x, y, z: tuple(np.array(fur.rgb) + (np.array(tip.rgb) - np.array(fur.rgb)) * ss(9, 16, x))
        tail = t.body(tc, 11, 9)
        if fine(): tail.add(t.fur((0.2, 0.42, 0.64, 0.84), 4.4, tc, 8, 31, 0.4, 0.30))
        fu = limb([(-3.0, 0, 1.0, 1.6), (-0.6, 0.2, 1.9, 3.0), (2.8, 0.1, 1.5, 2.1), (6.4, 0, 1.0, 1.1)], fur, 9, 7); fl = limb([(-0.4, 0.2, 1.0, 1.15), (2.4, 0, 0.95, 1.0), (5.2, 0, 0.75, 0.8), (6.8, 0, 0.8, 0.85)], lf, 8, 6)
        hu = limb([(-3.4, 0, 1.2, 1.8), (-0.8, -0.2, 2.2, 3.5), (2.8, 0, 1.7, 2.6), (6.6, 0, 1.0, 1.25)], fur, 9, 7); hl = limb([(-0.4, 0, 1.0, 1.2), (2.6, -1.5, 0.85, 1.05), (4.4, -1.9, 0.7, 0.85), (6.0, -0.9, 0.65, 0.75), (7.6, 0, 0.75, 0.8)], lf, 8, 8)
        return dict(body=body, neckF=neck, head=head, jaw=jaw, tail=tail, foreU=fu, foreL=fl, hindU=hu, hindL=hl, paw=paw(2.5, 1.35, 1.6, pawm, BLACK, 4, 0.7))
    return groups


def bear():
    fur = look('BearBodyC', 0.05); hump = look('BearHump', 0.05); back = look('BearBack', 0.05); hd = look('BearHead', 0.05); sn = look('BearSnout', 0.08); pw = look('BearPaw', 0.06); nose = look('BearNose', 0.9); tooth = look('BearTooth', 0.7); cl = look('BearIvory', 0.6)
    b = Trunk([(13.5, 0, 16.4), (8, 0, 18.0), (2, 0, 18.0), (-7, 0, 16.4), (-15, 0, 15.4), (-20, 0, 15.0)], (3.0, 8.8, 9.8, 9.4, 8.4, 1.5), (3.4, 9.2, 9.6, 8.8, 8.2, 1.6)); c = b.coat(fur, darker(fur, 0.18), hump, high=(0.2, 0.9)); body = b.body(c, 22, 15)
    if not far(): body.add(b.fur((0.08, 0.20, 0.33, 0.46, 0.59, 0.72, 0.85) if best() else (0.1, 0.35, 0.6, 0.85), 4.8, c, 15, 3, 0.4, 0.22))
    body.add(ball((-20.4, 0, 16.6), (2.2, 2.0, 2.0), back, 9, 6))
    n = Trunk([(6, 0, 18.4), (12, 0, 19.4), (17, 0, 19.8)], (7.4, 7.0, 6.0), (7.6, 7.0, 6.0)); neck = n.body(n.coat(fur, None, hump), 16, 6)
    if fine(): neck.add(n.fur((0.75, 0.45, 0.15), 5.2, n.coat(fur, None, hump), 13, 9, 0.4, 0.34))
    h = Trunk([(31.0, 0, 18.4), (28.6, 0, 18.9), (24.6, 0, 19.4), (21.0, 0, 21.2), (16.8, 0, 21.8), (12.6, 0, 20.8)], (1.9, 2.9, 3.4, 6.0, 6.8, 3.6), (1.7, 2.5, 3.0, 5.4, 6.4, 3.4)); hc = h.coat(hd, sn, back, high=(0.5, 1.0)); r0 = hc.ramp
    hc.ramp = lambda x, y, z: tuple(np.array(r0(x, y, z)) + (np.array(sn.rgb) - np.array(r0(x, y, z))) * ss(22.0, 25.5, x)); head = h.body(hc, 18, 15); head.add(ball((31.0, 0, 19.4), (1.3, 1.8, 1.3), nose, 10, 6), ball((26, 0, 17.4), (4.4, 2.1, 0.7), on(MAW, 0.2), 9, 5))
    if fine(): head.add(h.fur((0.82,), 4.6, hc, 13, 21, 0.4, 0.45))
    for s in (-1, 1):
        head.add(ball((14.8, s * 5.0, 27.0), (1.3, 2.3, 2.4), hd, 10, 7), ball((15.6, s * 5.0, 27.0), (0.9, 1.5, 1.6), on(sn, 0.8), 8, 6)); p, d = h.at(0.46, s * 0.92); head.add(lamp(p, (0.6, 0.85, 0.85), look('BearIvory'), d + np.array([0.5, 0, 0]), BLACK, BLACK))
        if fine(): head.add(tube([p + np.array([1.5, -0.6 * s, 0.6]), p + np.array([0.2, 0, 1.4]), p + np.array([-1.8, 0.7 * s, 1.2])], [0.3, 0.8, 0.3], back.but(bias=0.8), 5), claw([(28.8, s * 1.9, 17.8), (29.0, s * 2.0, 15.9), (28.5, s * 1.9, 14.6)], 0.55, tooth, n=5, steps=4), teeth([(27.4, s * 2.2, 17.7), (23.6, s * 2.5, 17.9)], 1.1, tooth, 4, 0.32, (0, 0, -1)))
    jw = Trunk([(29.0, 0, 16.0), (25.4, 0, 15.8), (21.0, 0, 16.4), (16.6, 0, 18.0)], (1.4, 2.3, 3.0, 3.6), (0.8, 1.2, 1.7, 2.2)); jaw = jw.body(jw.coat(sn.mix(back, 0.3), sn, MAW, high=(0.15, 0.5)), 11, 7)
    if fine():
        for s in (-1, 1): jaw.add(claw([(28.0, s * 1.3, 16.2), (28.3, s * 1.5, 17.9), (27.9, s * 1.4, 19.0)], 0.48, tooth, n=5, steps=4), teeth([(26.8, s * 1.6, 16.6), (23.2, s * 2.1, 16.8)], 1.0, tooth, 4, 0.3))
        jaw.add(ball((25.0, 0, 16.9), (3.2, 1.4, 0.4), on(PINK, 0.5), 8, 5))
    lf = fur.mix(pw, 0.35); fu = limb([(-4, 0, 2.2, 3.0), (-0.6, 0, 3.6, 5.0), (3.0, 0, 3.2, 3.8), (6.6, 0, 2.7, 2.8)], fur, 11, 7); fl = limb([(-0.8, 0, 2.6, 2.8), (2.6, 0, 2.9, 3.0), (5.2, 0, 2.5, 2.6), (6.6, 0, 2.3, 2.4)], lf, 10, 6)
    hu = limb([(-4, 0, 2.6, 3.6), (-0.6, 0, 4.2, 5.8), (3.0, 0, 3.6, 4.4), (6.6, 0, 2.7, 2.9)], fur, 11, 7); hl = limb([(-0.8, 0, 2.6, 2.8), (2.6, -0.8, 2.7, 2.8), (5.2, -0.4, 2.4, 2.5), (6.6, 0, 2.3, 2.4)], lf, 10, 6)
    if best():
        for q, k in ((fl, 5.0), (hl, 5.0)): q.add(q.trunk.fur((0.25, 0.6), 3.4, lf, 9, 5, 0.4, 0.2))
    return dict(body=body, neckF=neck, head=head, jaw=jaw, foreU=fu, foreL=fl, hindU=hu, hindL=hl, paw=paw(4.6, 3.1, 2.6, pw, cl, 5, 1.4))


# --- Eight legs -----------------------------------------------------------------------------------------------------------

def spider(body, back, legm, mark, fangm, eyem, queen=False, small=False, hair=None, sign='glass'):
    """A spider 11 round: its middle z 9.5 over the ground, the hips where MsArachnid has them; a leg's halves 12.5 and 20.5 long."""
    skinm = body.but(gloss=0.55); hair = back.mix(hair or lighter(back, 0.25), 0.22)
    def groups():
        b = Trunk([(-0.4, 0, 9.6), (-3.4, 0, 11.4), (-8.4, 0, 13.4), (-13.6, 0, 13.2), (-17.6, 0, 11.0), (-19.6, 0, 8.6)], (1.2, 4.6, 8.4, 7.9, 4.4, 0.8), (1.2, 4.4, 7.8, 7.4, 4.2, 0.8)); c = b.coat(skinm, darker(skinm, 0.35), back, high=(0.0, 0.8)); belly = b.body(c, 20, 13)
        if not far(): belly.add(b.fur((0.16, 0.78, 0.90) if best() else (0.2, 0.85), 1.9, hair.but(gloss=0.08), 17 if best() else 9, 5, 0.7, 0.7, tips=1.4))
        belly.add(*[claw([(-18.8, s * 1.2, 8.8), (-20.6, s * 1.5, 7.6), (-22.0, s * 1.0, 7.4)], 0.6, legm, n=5, steps=4) for s in (-1, 1)])
        # the mark on its back
        t = belly.tree(); eyeat = (-8, 0, 90)
        if sign == 'glass': g = [(-4.6, 2.6), (-4.6, -2.6), (-8.4, -0.75), (-12.4, -2.8), (-12.4, 2.8), (-8.4, 0.75)]
        elif sign == 'cross': g = [(-5.0, 0.7), (-5.0, -0.7), (-7.6, -0.8), (-7.8, -3.2), (-9.4, -3.2), (-9.4, -0.8), (-13.0, -0.5), (-13.0, 0.5), (-9.4, 0.8), (-9.4, 3.2), (-7.8, 3.2), (-7.6, 0.8)]
        else: g = None
        if g:
            n = len(g); c0 = (np.mean([p[0] for p in g]), 0.0); pts = [(c0[0], c0[1])]
            for i in range(n):
                a, bb = np.array(g[i]), np.array(g[(i + 1) % n]); pts += [tuple(a + (bb - a) * k / 3) for k in range(3 if fine() else 1)]
            v = [touch(t, eyeat, (p[0], p[1], 14.0)) for p in pts]; k = len(pts); belly.add(orient(Part([a + nn * 0.35 for a, nn in v], [(0, i, i % (k - 1) + 1) for i in range(1, k)], on(mark.but(gloss=0.8), 2.0)), lambda c: (0, 0, 1)))
        if queen and fine():
            for x, w in ((-11.0, 6.6), (-14.4, 5.6)): belly.add(*[lace(t, [(x + 0.6, s * 3.4, 20), (x - 0.2, s * w * 0.75, 18), (x - 1.6, s * w, 15)], mark, 0.42, eyeat, 8, 1.6) for s in (-1, 1)])
        f = Trunk([(10.6, 0, 8.8), (8.4, 0, 9.4), (4.6, 0, 10.0), (0.8, 0, 9.8), (-1.4, 0, 9.4)], (1.6, 4.4, 5.5, 4.6, 1.4), (1.6, 3.8, 4.7, 3.9, 1.3)); fc = f.coat(skinm.mix(back, 0.3), darker(skinm, 0.3), back); front = f.body(fc, 18, 11)
        if not far(): front.add(f.fur((0.62, 0.82) if best() else (0.7,), 1.7, hair.but(gloss=0.08), 15, 9, 0.7, 0.7, tips=1.4))
        for s in (-1, 1):
            for u, a, r in ((0.14, 0.42, 1.15), (0.22, 1.0, 0.95), (0.30, 0.30, 0.62), (0.36, 0.80, 0.62)) if fine() else ((0.16, 0.55, 1.3), (0.3, 0.9, 0.9)): p, d = f.at(u, s * a); front.add(lamp(p, r, eyem, d, BLACK if best() else None, None, True))
            front.add(tube([(8.4, s * 3.2, 8.2), (11.6, s * 4.4, 9.4), (13.8, s * 3.6, 7.2), (14.4, s * 2.8, 5.0)], [0.9, 0.8, 0.7, 0.4], legm, 6))  # its feelers
        if queen:
            z = 13.2; front.add(lathe([(-0.8, 4.0), (-0.8, 3.6), (0.9, 3.7), (0.9, 4.15)], mark.but(gloss=1.0), 18, False, False).turn('y', -pi / 2).move(4.4, 0, z), hoop((4.4, 0, z + 0.9), (0, 0, 1), 4.0, 0.42, mark.but(gloss=1.0), 18, 5), hoop((4.4, 0, z - 0.8), (0, 0, 1), 4.0, 0.42, mark.but(gloss=1.0), 18, 5))
            for i in range(7): a = tau * i / 7; p = np.array([4.4 + 3.9 * math.cos(a), 3.9 * math.sin(a), z + 0.7]); h = 4.6 if i % 2 == 0 else 3.2; front.add(claw([p, p + np.array([0.35 * math.cos(a), 0.35 * math.sin(a), h * 0.6]), p + np.array([0.9 * math.cos(a), 0.9 * math.sin(a), h])], 0.95, mark.but(gloss=1.0), n=5, steps=5)); front.add(ball(p + np.array([0.95 * math.cos(a), 0.95 * math.sin(a), h + 0.2]), 0.55, shine(eyem), 7, 5)) if fine() else None
            front.add(ball((8.6, 0, z + 0.4), (0.7, 1.1, 1.1), shine(eyem), 8, 6))
        fg = Part().add(limb([(-0.8, 0, 1.2), (1.6, 0.5, 1.7), (3.6, 0.2, 1.3), (4.4, 0, 0.8)], skinm.mix(back, 0.5), 8, 6), claw([(3.8, 0, 0.2), (5.4, -0.2, -1.0), (5.6, -0.6, -3.0), (4.6, -0.9, -4.8)], 0.95, fangm.but(gloss=0.9), n=7, steps=7))
        u = limb([(-0.6, 0, 1.1), (2.4, 0.3, 1.5, 1.6), (7, 0.2, 1.25), (12.0, 0, 1.0), (13.1, 0, 0.7)], legm, 8, 8); l = limb([(-0.5, 0, 1.05), (3.5, 0.5, 1.05), (10, 0.7, 0.75), (16.5, 0.35, 0.5), (20.6, 0, 0.18)], legm, 7, 9)
        jm = legm.mix(mark, 0.35, gloss=0.6)
        if not far(): u.add(hoop((11.4, 0, 0), (1, 0, 0), 1.12, 0.34, jm, 9, 4), hoop((2.0, 0, 0.3), (1, 0, 0), 1.55, 0.3, jm, 9, 4)); l.add(ball((0, 0, 0), 1.35, jm, 9, 6), hoop((8.4, 0, 0.65), (1, 0, 0), 0.92, 0.26, jm, 8, 4))
        if best():
            for q, a, bb, r in ((u, 3, 11, 1.3), (l, 2, 15, 0.9)):
                for i in range(7): x = a + (bb - a) * i / 6; w = 1 if i % 2 else -1; q.add(claw([(x, 0.3 * w, r * 0.8), (x + 0.7, 0.8 * w, r * 0.9 + 0.9), (x + 1.7, 1.0 * w, r * 0.9 + 1.4)], 0.17, hair, n=3, steps=3))
        return dict(belly=belly, front=front, fang=fg, legU=u, legL=l)
    return groups


# --- Skin wings -----------------------------------------------------------------------------------------------------------

def skinwing(span, skinm, bonem, edge=None, thick=1.0, scallop=0.30, fold=0.42):
    """A bat's wing as two pieces, x out along it, y ahead, flat: `wingA` from the shoulder to the wrist, its skin back to the flank; `wingB` the
    hand, its three fingers and the skin between, from the wrist."""
    L = span; w = L * fold; k = lambda q: (q[0] * L, q[1] * L, 0); S = (0, 0); E = (0.20, 0.10); W = (0.42, 0.06)  # shoulder, elbow, wrist
    def finger(a, b, r0, r1): m = (np.array(a) + np.array(b)) / 2 + np.array([0, 0.03]); return tube(smooth_path([k(a), k(m), k(b)], R(6, 3)), np.interp(np.linspace(0, 1, R(6, 3)), [0, 1], [r0, r1]) * thick, bonem, 6)
    def sheet(front, rear, dip, n=9, c=5):
        n = R(n, 4); c = max(2, R(c, 2)); F, B = smooth_path([k(p) for p in front], n), smooth_path([k(p) for p in rear], n); g = []
        for i in range(n):
            v = i / (n - 1); g.append([F[i] + (B[i] - F[i]) * j / (c - 1) * 1.0 + np.array([0, dip * L * math.sin(pi * v) * j / (c - 1), -0.04 * L * math.sin(pi * v) * math.sin(pi * j / (c - 1))]) for j in range(c)])
        return web(g, skinm)
    A = Part().add(sheet([S, E, W], [(0.0, -0.36), (0.18, -0.40), (0.36, -0.52)], 0.06), finger(S, E, 0.052 * L, 0.044 * L), finger(E, W, 0.044 * L, 0.036 * L), finger(W, (0.36, -0.52), 0.026 * L, 0.010 * L), ball(k(E), 0.05 * L * thick, bonem, 8, 5))
    tips = [(1.0 - 0.42, 0.02), (0.90 - 0.42, -0.40), (0.62 - 0.42, -0.58), (0.36 - 0.42, -0.58)]; B = Part(); O = (0, 0)
    for i in range(3):
        a, b = tips[i], tips[i + 1]; B.add(sheet([O, tuple(np.array(a) * 0.5 + np.array([0, 0.012])), a], [O, tuple(np.array(b) * 0.5 + np.array([0, 0.012])), b], 0.0, 8, 5).warp(lambda x, y, z: (x, y, z)))
    for i in range(3): B.add(finger(O, tips[i], 0.034 * L, 0.008 * L))
    B.add(claw([k((0, 0)), k((0.03, 0.09)), k((0.075, 0.13))], 0.034 * L * thick, (edge or bonem), n=6, steps=5))
    return A, B


def bat():
    """In the air, its middle at 0."""
    fur = look('BatBody').mix(look('BatEdge'), 0.24, gloss=0.06); sk = look('BatBody').mix(look('BatEdge'), 0.40, gloss=0.35); bn = look('BatEdge').mix(look('BatBody'), 0.35, gloss=0.3); inn = Mat(0.86, 0.52, 0.72, 0.2)
    b = Trunk([(4.4, 0, 0.6), (2.0, 0, 0.4), (-2.0, 0, -0.2), (-5.4, 0, -1.4), (-7.2, 0, -2.2)], (1.6, 3.4, 3.5, 2.2, 0.4), (1.6, 3.3, 3.4, 2.1, 0.4)); c = b.coat(fur, lighter(fur, 0.2), darker(fur, 0.2)); body = b.body(c, 14, 9)
    if fine(): body.add(b.fur((0.10, 0.34, 0.58) if best() else (0.15, 0.5), 2.8, c, 11, 3, 0.4, 0.35))
    h = Trunk([(9.4, 0, 1.6), (7.8, 0, 2.0), (5.6, 0, 2.8), (3.4, 0, 2.6)], (0.9, 1.9, 3.0, 2.0), (0.8, 1.7, 2.8, 1.9)); body.add(h.body(h.coat(fur, lighter(fur, 0.25)), 13, 8), ball((9.5, 0, 2.1), (0.5, 0.8, 0.6), BLACK, 7, 5))
    for s in (-1, 1):
        body.add(ear((4.6, s * 1.6, 4.6), (3.8, s * 4.0, 11.2), 1.7, 0.6, fur, inn, 0.5, (1, 0.1 * s, 0.1))); p, d = h.at(0.38, s * 0.95); body.add(lamp(p, 0.62, Mat(1.0, 0.62, 0.86), d + np.array([0.4, 0, 0]), None, None, True))
        if fine(): body.add(claw([(8.8, s * 0.6, 1.0), (8.9, s * 0.6, 0.0), (8.7, s * 0.55, -0.6)], 0.22, CREAM, n=4, steps=3), *[claw([(-6.0, s * 1.0, -2.4), (-7.6, s * (1.2 + 0.3 * i), -3.4), (-7.8, s * (1.2 + 0.4 * i), -4.4)], 0.24, bn, n=4, steps=4) for i in range(2)])
    A, B = skinwing(20.0, sk, bn, CREAM); return dict(body=body, wingA=A, wingB=B)


def imp(body, wingm, hornm, eyem):
    """Hunched in the air, its middle at 0; its arms' halves 4.2 and 4.4 long."""
    sk = body.but(gloss=0.35)
    def groups():
        b = Trunk([(2.6, 0, 3.2), (1.4, 0, 1.6), (-0.4, 0, -1.4), (-1.6, 0, -3.8), (-2.2, 0, -5.0)][::1], (1.2, 3.5, 2.7, 2.5, 0.8), (1.2, 2.9, 2.4, 2.4, 0.8)); q = b.body(b.coat(sk, lighter(sk, 0.14), darker(sk, 0.25)), 14, 9)
        if best(): q.add(*[ball((2.6, s * 1.3, 0.9), (1.0, 1.4, 1.1), on(lighter(sk, 0.08), 0.4), 8, 6) for s in (-1, 1)])
        h = Trunk([(8.0, 0, 3.6), (6.6, 0, 4.4), (4.4, 0, 5.4), (1.6, 0, 5.4), (0.2, 0, 4.8)], (0.7, 2.3, 3.2, 2.9, 1.0), (0.6, 1.9, 2.9, 2.7, 1.0)); q.add(h.body(h.coat(sk, lighter(sk, 0.1), darker(sk, 0.2)), 14, 9))
        for s in (-1, 1):
            q.add(horn([(3.0, s * 2.0, 7.4), (3.4, s * 3.6, 9.6), (5.6, s * 4.4, 11.8), (7.6, s * 3.6, 13.2)], 0.95, hornm.mix(BONE, 0.22, gloss=0.6), BONE, 7, 8, 3)); p, d = h.at(0.36, s * 0.80); q.add(lamp(p, (0.55, 1.0, 0.62), eyem, d + np.array([0.5, 0, 0]), BLACK if fine() else None, None, False, -0.45 * s))
            q.add(ear((1.6, s * 2.6, 5.8), (-1.4, s * 7.0, 7.4), 1.1, 0.5, sk, PINK, 0.4, (1, 0, 0.3)))
            if fine(): q.add(claw([(7.0, s * 0.9, 3.2), (7.3, s * 1.0, 2.3), (7.1, s * 0.95, 1.6)], 0.26, CREAM, n=4, steps=3)); q.add(tube([p + np.array([0.9, -0.5 * s, 0.5]), p + np.array([0, 0, 0.95]), p + np.array([-1.0, 0.5 * s, 1.2])], [0.25, 0.5, 0.2], darker(sk, 0.35, bias=0.8), 5))
            q.add(limb([(-0.6, 0, 1.2, 1.4), (1.8, 0.3, 1.3, 1.5), (4.0, 0, 0.8)], sk, 8, 5).aim((-1.4, s * 1.5, -3.6), (0.75, 0.5 * s, -0.5), (0, 0, 1)), limb([(-0.3, 0, 0.8), (2.0, -0.4, 0.65), (4.2, 0, 0.5)], darker(sk, 0.15), 7, 5).aim((1.6, s * 3.4, -5.6), (-0.65, -0.15 * s, -0.75), (-1, 0, 0)))
            q.add(*[claw([(-1.0, s * 2.9, -8.4), (0.4, s * (2.9 + 0.7 * j), -9.0), (0.9, s * (2.9 + 0.9 * j), -10.0)], 0.32, hornm.mix(BONE, 0.3), n=4, steps=4) for j in (-1, 0, 1)])
        A, B = skinwing(13.5, wingm.but(gloss=0.3), hornm.mix(wingm, 0.45, gloss=0.3), hornm.mix(BONE, 0.4), 1.1)
        t = limb([(0, 0, 1.0), (4, 0, 0.75), (8, 0, 0.55), (11, 0, 0.45)], sk, 7, 8); t.add(flat([(10.2, 0), (11.0, 1.9), (14.6, 0), (11.0, -1.9)], 0.7, darker(sk, 0.3), 0.2))
        au = limb([(-0.6, 0, 1.0), (1.4, 0, 1.15), (4.2, 0, 0.8)], sk, 8, 5); al = limb([(-0.3, 0, 0.85), (1.6, 0, 0.95), (4.0, 0, 0.6)], darker(sk, 0.12), 8, 5); al.add(ball((4.6, 0, 0), (1.1, 0.9, 0.7), darker(sk, 0.12), 8, 5), *[claw([(5.0, 0.6 * j, 0), (6.6, 0.9 * j, -0.1), (7.6, 0.9 * j, -0.9)], 0.36, hornm.mix(BONE, 0.45, gloss=0.6), n=5, steps=4) for j in (-1, 0, 1)])
        return dict(body=q, wingA=A, wingB=B, tail=t, armU=au, armL=al)
    return groups


W = lambda g: (lambda out, name: write_model(out, name, g, free=PIECES))
BEASTS = dict(Wolf=W(wolf(False)), WolfAlpha=W(wolf(True)), Bear=W(bear),
    Spider=W(spider(look('SpiderBody'), look('SpiderBack'), look('SpiderLeg', 0.5), look('SpiderMark', 0.6), look('SpiderMark'), look('SpiderEye'), hair=look('SpiderMark'))),
    BroodQueen=W(spider(lighter(look('BqBody'), 0.05), look('BqBack'), look('BqLeg', 0.5).mix(look('BqLegLit'), 0.25), look('BqGold'), look('BqFang'), look('BqEye'), True, hair=look('BqLegLit'))),
    Broodling=W(spider(lighter(look('BqBody'), 0.05), look('BqBack'), look('BqLegLit', 0.5).mix(look('BqLeg'), 0.4), look('BqGold'), look('BqFang'), look('BqEye'), sign=None, hair=look('BqLegLit'))),
    MendingSpider=W(spider(lighter(look('WebBody'), 0.12), look('WebHead'), look('WebLeg', 0.5).mix(look('WebHead'), 0.35), look('WebGreen'), CREAM, look('WebGreen'), hair=look('WebLeg'), sign='cross')),
    Bat=W(bat), BloodImp=W(imp(look('RitImpBody'), look('RitImpWing'), look('RitImpHorn'), look('RitEye'))))

if __name__ == '__main__': main(BEASTS)

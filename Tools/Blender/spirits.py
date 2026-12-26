"""What the Ninja and the dead call up, and what the other classes' arts leave in the air, in Blender: `Tools/Blender/build.sh spirits [SpiritDragon OniMask ...]`
writes Assets/Resources/Models/<Name>.bytes; posed by Game/Views/Models/AbilitySpirits.cs. Sizes are the looks' own, so reach and tells stay."""
import ability_kit
from ability_kit import *
from weapon_kit import blade, grip, guard, taper

PIECES = ('foreU', 'foreL', 'hindU', 'hindL', 'paw', 'tail', 'legU', 'legL', 'armU', 'armL', 'hand', 'claw', 'seg', 'strand', 'whisk', 'frond', 'brush', 'wing', 'mallet', 'disc', 'spear', 'shield', 'shieldB', 'buckler', 'sword',
    'helm', 'hood', 'crack', 'crackA', 'crackB', 'slip', 'post', 'mound', 'tip', 'dusk', 'dawn', 'gold', 'flame', 'caneB')
rgb = lambda r, g, b, gloss=0.12, **kw: Mat(r / 255, g / 255, b / 255, gloss, **kw)
look('DogmaBlue')  # (that reads the looks' colours; these are the ones written C255)
for f_ in glob.glob(GAME + '/Game/*.cs'):
    for m_ in re.finditer(r'(\w+) = C255\((\d+), (\d+), (\d+)\)', open(f_, encoding='utf-8').read()): ability_kit._said.setdefault(m_[1], tuple(int(v) / 255 for v in m_.groups()[1:]))


def lock(L, w, m, tip=None, n=6, steps=9, flat=0.42, curl=0.0):
    """A lock of hair along x, wide where it starts, to a point."""
    k = R(steps, 4); u = np.linspace(0, 1, k); q = tube([(L * a, 0, curl * L * a * a) for a in u], w * np.maximum(0.04, np.interp(u, [0, 0.15, 0.4, 0.75, 1], [0.55, 0.95, 1.0, 0.55, 0.03])), m, n, up=(0, 0, 1), flat=flat)
    if tip is not None:
        c = m.but(); a, b = np.array(m.rgb), np.array(tip.rgb); c.ramp = lambda x, y, z: tuple(a + (b - a) * ss(0.25 * L, 0.95 * L, x)); q.paint(lambda p, was: c)
    return q


# --- The Ninja's --------------------------------------------------------------------------------------------------------------

def dragon():
    """Dragon's Dogma: `seg` one length of its body (36 long, 10 round: the pose lays them end to end along its path and swells them), a head and a jaw at 0
    (sizes of DrawDogmaHead), locks, whiskers and fronds along x, a leg's halves 26 and 24 long, its claws."""
    blue = look('DogmaBlue', 0.55).mix(Mat(0.10, 0.34, 0.78), 0.45, gloss=0.55); deep = Mat(0.05, 0.13, 0.42, 0.6); pale = look('DgCore', 0.35); gold = look('DogmaGold', 0.7).mix(Mat(0.85, 0.52, 0.12), 0.35, gloss=0.75); goldlt = look('DogmaGold', 0.7); belly = pale.mix(goldlt, 0.35, gloss=0.4)
    ice = pale.mix(blue, 0.18); white = Mat(1, 1, 0.97, 0.6)
    def hide(x, y, z, r): return tuple(np.array(blue.rgb) + (np.array(deep.rgb) - np.array(blue.rgb)) * ss(0.15, 0.95, r) + (np.array(belly.rgb) - np.array(blue.rgb)) * (1 - ss(-0.72, -0.45, r)))
    def groups():
        n = sides(24, 10); n += n % 2; k = 12 if fine(0.7) else 6 if fine(0.4) else 4; a = np.arange(n) * tau / n; rings = []; shade = []
        for i in range(k + 1):
            row = []
            for j in range(n):
                low = math.sin(a[j]) < -0.55; up = (i % 2) if low else ((i + j) % 2); r = 10 * (1 + (0.075 if not low else 0.05) * (up - 0.5) * (1 if fine(0.4) else 0)); row.append((36 * i / k, -r * math.cos(a[j]) * 0.98, r * math.sin(a[j]) * (0.94 if not low else 0.86))); shade.append(1.12 if up else 0.74 if not low else 0.86)
            rings.append(np.array(row))
        c = blue.but(); c.ramp = lambda x, y, z: hide(x, y, z, z / 9.4); seg = solid_out(skin(rings, c, False, False)); o = seg.own(); o[:, :3] = np.array(shade)[:, None]
        for j in range(2 if fine(0.4) else 1):
            x = 18 * j + 3; seg.add(side([(x - 1.0, 8.4), (x + 11.5, 8.4), (x + 13.0, 10.4), (x + 14.5, 14.2), (x + 17.0, 18.2), (x + 11.0, 17.2), (x + 5.0, 14.0)], 1.5, gold, 0.45))
            if fine(): seg.add(side([(x + 4.0, 9.0), (x + 9.5, 9.0), (x + 12.0, 14.0), (x + 13.5, 16.3), (x + 9.0, 14.6)], 1.9, on(goldlt, 0.4), 0.3))
        if fine(0.4):
            for s in (-1, 1): seg.add(*[claw([(18 * j + 6, s * 9.3, -2.6), (18 * j + 12, s * 11.6, -2.0), (18 * j + 18, s * 12.6, -0.4)], 1.5, ice, n=5, steps=4) for j in range(2)])
        # the head, looking along x
        h = Trunk([(42.5, 0, 1.6), (40.5, 0, 2.4), (36, 0, 2.6), (29, 0, 2.4), (20, 0, 3.4), (11, 0, 5.4), (3, 0, 6.4), (-6, 0, 4.6), (-15, 0, 1.0), (-20, 0, 0)], (1.6, 4.6, 5.6, 5.3, 6.6, 9.4, 11.2, 11.0, 11.6, 11.8), (1.2, 3.6, 4.6, 4.2, 5.4, 7.6, 8.8, 9.4, 10.6, 11.2)); hc = blue.but(gloss=0.6)
        hc.ramp = lambda x, y, z: tuple(np.array(blue.rgb) + (np.array(deep.rgb) - np.array(blue.rgb)) * ss(0.2, 1.0, h.rel(x, z)) * ss(30, 8, x) + (np.array(ice.rgb) - np.array(blue.rgb)) * max(1 - ss(-0.8, -0.3, h.rel(x, z)), 0.75 * ss(26, 40, x))); head = h.body(hc, 22, 21)
        head.add(ball((22, 0, -1.4), (17.5, 5.4, 1.2), on(MAW, 0.2), 14, 5))
        ridge = [h.at(u, 1.0, 0)[0] + np.array([0, 0, 0.5]) for u in (0.10, 0.25, 0.4, 0.55, 0.68)]; head.add(tube(smooth_path(ridge, R(12, 5)), 1.3 * np.interp(np.linspace(0, 1, R(12, 5)), [0, 0.3, 1], [0.7, 0.8, 1.6]), gold, 6))
        for s in (-1, 1):
            head.add(ball((38.2, s * 3.7, 4.4), (4.0, 2.1, 1.9), blue.mix(ice, 0.55, gloss=0.6), 11, 7), tube([(40.0, s * 5.5, 4.2), (38.4, s * 5.9, 5.0), (36.8, s * 5.6, 4.6)], [0.25, 0.7, 0.25], on(deep, 1.0), 5))  # the nostrils, a curl behind
            head.add(claw([(37.6, s * 4.6, 6.0), (33.5, s * 7.4, 8.6), (29.0, s * 8.0, 12.0)], 1.5, gold, n=6, steps=6))
            head.add(tube(smooth_path([(20.5, s * 6.2, 7.6), (13.5, s * 9.2, 12.4), (4.0, s * 11.8, 14.8), (-7.0, s * 14.8, 19.5)], R(9, 5)), 2.5 * np.interp(np.linspace(0, 1, R(9, 5)), [0, 0.35, 0.7, 1], [0.35, 1.0, 0.8, 0.05]), gold, 7))  # the brow, flaring back
            p, d = h.at(0.55, s * 0.86); head.add(lamp(p + np.array([1.4, 0.9 * s, -0.2]), (1.9, 3.7, 2.1), look('DogmaGold').mix(Mat(1, 1, 0.9), 0.35), np.array(d) + np.array([0.55, 0, 0]), deep, deep, tilt=-0.35 * s))
            head.add(tube(smooth_path([(15.5, s * 7.8, 5.6), (10.0, s * 11.0, 4.0), (4.5, s * 11.9, 6.6)], R(7, 4)), 0.95, ice, 5))
            # the antlers: up and back, two tines
            A = [(1, s * 6.2, 12.6), (-7, s * 10.4, 21), (-19, s * 13.4, 26), (-33, s * 12.2, 33)]; head.add(horn(A, 2.5, gold, goldlt.mix(white, 0.4), 8, 11, 4), horn([(-9.5, s * 11.2, 22.4), (-9.0, s * 17.5, 27.5), (-13, s * 21.5, 34.5)], 1.7, gold, goldlt.mix(white, 0.4), 7, 7), horn([(-21, s * 13.4, 26.8), (-24, s * 18.2, 29.5), (-31, s * 21, 34)], 1.35, gold, goldlt.mix(white, 0.4), 6, 6))
            head.add(ear((-4.5, s * 10.2, 9.0), (-17, s * 21, 12.5), 3.3, 1.2, blue, ice, 0.5, (0.8, 0.2 * s, 0.4)))
            for j, (z, l) in enumerate(((4.5, 17), (-0.5, 15), (-5.0, 11)) if fine(0.4) else ((2, 16),)): head.add(claw([(-3 + 1.5 * j, s * 10.8, z), (-10, s * (15.5 - j), z + 0.6), (-4 - l, s * (18.5 - 2 * j), z + 2.5 - 1.6 * j)], 2.4 - 0.3 * j, ice if j % 2 else gold, n=6, steps=6))  # cheek spines
            head.add(claw([(37.0, s * 4.4, 0.4), (38.2, s * 5.0, -4.6), (36.6, s * 4.6, -9.0)], 1.25, white, n=7, steps=6))
            if fine(): head.add(teeth([(33.5, s * 4.8, -0.4), (22, s * 5.6, -0.6), (12, s * 7.2, -0.4)], 3.4, white, 7, 0.85, (0, 0.05 * s, -1)))
        if not far(): head.add(h.fur((0.74, 0.86) if fine() else (0.8,), 15, ice, 11, 5, 0.45, 0.34))
        jw = Trunk([(37.5, 0, -5.4), (34, 0, -6.0), (24, 0, -6.8), (12, 0, -6.6), (1, 0, -4.6), (-5, 0, -3.0)], (1.6, 4.1, 4.6, 6.4, 8.6, 7.6), (0.9, 1.9, 2.3, 2.9, 3.8, 3.6)); jc = blue.but(); jc.ramp = lambda x, y, z: tuple(np.array(blue.rgb) + (np.array(ice.rgb) - np.array(blue.rgb)) * (1 - ss(-0.9, 0.1, jw.rel(x, z))) + (np.array(MAW.rgb) - np.array(blue.rgb)) * ss(0.3, 0.7, jw.rel(x, z))); jaw = jw.body(jc, 14, 11)
        jaw.add(tube(smooth_path([(8, 0, -3.6), (18, 0, -3.4), (27, 0, -3.2), (34, 0, -1.6)], R(8, 4)), np.interp(np.linspace(0, 1, R(8, 4)), [0, 0.6, 1], [2.9, 2.4, 0.4]), on(look('DgMaw', 0.5), 0.4), 8, flat=0.42))
        for s in (-1, 1):
            jaw.add(claw([(34.6, s * 3.2, -5.0), (35.8, s * 3.9, -0.6), (34.6, s * 3.7, 3.0)], 1.1, white, n=6, steps=6))
            if fine(): jaw.add(teeth([(31.5, s * 3.9, -4.8), (22, s * 4.6, -5.0), (13, s * 6.2, -4.6)], 2.8, white, 6, 0.75))
            for j in range(3 if fine(0.4) else 1): jaw.add(lock(15 - 3 * j, 2.0, ice, white).aim((26 - 8 * j, s * (2.4 + 0.8 * j), -8.4), (-0.75, 0.25 * s, -0.55), (0, 0, 1)))
        jaw.add(lock(18, 2.6, white).aim((32, 0, -7.4), (-0.7, 0, -0.65), (0, 0, 1)))
        # what the pose lays along curves
        st = lock(48, 4.4, ice, blue, 7, 13); wh = tube([(74 * a, 0, 0) for a in np.linspace(0, 1, R(16, 7))], np.interp(np.linspace(0, 1, R(16, 7)), [0, 0.1, 1], [1.5, 1.3, 0.12]), goldlt, 5); m = pale.mix(blue, 0.12); fr = lock(62, 7.4, m, blue.mix(pale, 0.3), 8, 13, 0.24)
        if fine(): fr.add(*[lock(26 - 4 * j, 3.0, m, blue, 5, 7, 0.3).aim((10 + 11 * j, s * 5.2, 0), (0.92, 0.38 * s, 0), (0, 0, 1)) for j in range(3) for s in (-1, 1)])
        lc = blue.but(); u = limb([(-6, 0, 5.0, 6.0), (0, 0.4, 5.6, 7.4), (10, 0.6, 4.4, 5.4), (20, 0, 3.0, 3.6), (26, 0, 3.0, 3.2)], lc, 11, 9); l = limb([(-1.5, 0, 3.2, 3.6), (6, -0.6, 3.0, 3.4), (16, 0, 2.1, 2.2), (24, 0, 2.3, 2.3)], lc.mix(deep, 0.25), 10, 8)
        l.add(*[claw([(3 + 6 * j, 0, 2.6 - 0.5 * j), (0 + 6 * j, 0, 6.0 - 0.6 * j), (-6 + 6 * j, 0, 8.4 - 0.8 * j)], 1.5 - 0.2 * j, gold, n=5, steps=5) for j in range(3 if fine(0.4) else 1)])
        f = ball((2.0, 0, 0), (4.4, 4.0, 2.6), blue, 10, 7)
        for j in (-1, 0, 1): f.add(tube(smooth_path([(3, 2.0 * j, 0), (9, 4.6 * j, 0.9), (13, 6.0 * j, -0.6)], R(6, 3)), [1.9, 1.7, 1.6, 1.5, 1.5, 1.4][:R(6, 3)], blue, 7), claw([(12.2, 5.7 * j, -0.2), (16.5, 7.4 * j, 0.6), (20.0, 8.4 * j, -3.4)], 1.7, goldlt, n=6, steps=6))
        f.add(claw([(-1, 0, -0.6), (-6, 0, -0.4), (-9, 0, -4.0)], 1.6, goldlt, n=6, steps=5))
        return dict(head=head, jaw=jaw, seg=seg, strand=st, whisk=wh, frond=fr, legU=u, legL=l, claw=f)
    return groups


def avatar():
    """Spirit Avatar's ink giant (sizes of MsSpiritForm): its body from the waist up, a head, a tail of ink 78 long, arms of 38 and 40, the brush 156 long from its butt."""
    ink = Mat(0.085, 0.085, 0.13, 0.75); wet = Mat(0.20, 0.21, 0.30, 0.8); paper = look('SpPaper', 0.12); seal = look('SpSeal', 0.4); wood = look('SpWood', 0.35); gold = Mat(0.86, 0.62, 0.24, 0.75); shade = paper.mix(Mat(0.5, 0.42, 0.34), 0.45)
    def groups():
        n = R(34, 14); a = np.arange(n) * tau / n; rows = []; prof = [(56, -2, 11, 13), (61, -1.5, 13, 15.5), (68, -0.5, 14, 18), (77, 0, 15, 23), (85, 0, 13.6, 25), (91, 0, 9.5, 19), (95, 1, 7.0, 9)]; k = R(13, 7); P = np.array(prof); u = np.linspace(0, 1, k)
        for v in u:
            z, cx, rx, ry = (np.interp(v, np.linspace(0, 1, len(P)), P[:, i]) for i in range(4)); f = 1 + 0.035 * np.sin(a * 7 + 5 * v) * (1 if fine() else 0) * (1 - ss(0.75, 1, v)); rows.append(np.stack([cx + rx * f * np.sign(np.cos(a)) * np.abs(np.cos(a)) ** 0.85, ry * f * np.sign(np.sin(a)) * np.abs(np.sin(a)) ** 0.85, np.full(n, z)], 1))
        c = ink.but(); c.ramp = lambda x, y, z: tuple(np.array(wet.rgb) * (0.55 + 0.6 * ss(60, 92, z))); body = solid_out(skin(rows, c))
        # the robe crossed over its chest, its paper collar, the red sash and its knot
        for s, z0 in ((1, 0.0), (-1, 0.7)):
            col = smooth_path([(-7.5, s * 8.5, 96.5), (5.0, s * 10.0, 94.0), (13.8, s * 5.0, 84.0), (15.6 + z0, s * -2.5, 74.0), (14.6 + z0, s * -8.0, 66.5)], R(14, 6)); body.add(tube(col, 2.5, paper.but(bias=0.5 + z0), 6, up=(1, 0, 0), flat=0.42), tube(col + np.array([0.7, s * 2.4, 0.6]), 1.5, seal.but(bias=0.4 + z0), 5, up=(1, 0, 0), flat=0.5))
        for i, z in enumerate((58.4, 61.6, 64.8)): body.add(tube([(np.interp(z, P[:, 0], P[:, 1]) + (np.interp(z, P[:, 0], P[:, 2]) + 0.9) * np.sign(math.cos(b)) * abs(math.cos(b)) ** 0.85, (np.interp(z, P[:, 0], P[:, 3]) + 0.9) * np.sign(math.sin(b)) * abs(math.sin(b)) ** 0.85, z + 0.5 * math.sin(3 * b + i)) for b in np.arange(R(26, 12)) * tau / R(26, 12)], 2.0, seal if i != 1 else darker(seal, 0.18), 6, closed=True))
        body.add(ball((13.6, 5.5, 61.4), (3.2, 4.2, 4.4), seal, 10, 7), *[lock(24, 3.4, seal, darker(seal, 0.4), 6, 8, 0.3).aim((14.4, 5.5 + 2 * s, 59), (0.10, 0.22 * s, -1), (1, 0, 0)) for s in (-1, 1)])
        # the seal on its back: a paper charm, its strokes
        body.add(box((-15.8, 0, 78), (0.6, 9.5, 12.5), paper.but(bias=0.6), 0.3).turn('y', 0.0)); G = lambda y0, z0, y1, z1, w: tube([(-16.6, y0, z0), (-16.6, y1, z1)], w, on(seal, 1.6), 5, up=(1, 0, 0), flat=0.3)
        body.add(G(-7.4, 88, 7.4, 88, 0.8), G(-7.4, 68, 7.4, 68, 0.8), G(-7.4, 68, -7.4, 88, 0.8), G(7.4, 68, 7.4, 88, 0.8), G(0, 71, 0, 86, 1.1), G(-4.4, 82, 4.4, 82, 1.0), G(-4.8, 76, 4.8, 77, 1.0), G(-3.6, 71.4, -0.6, 75.4, 0.9), G(3.6, 71.4, 0.6, 75.4, 0.9))
        for i in range(11):  # the prayer beads
            b = -1.75 + 3.5 * i / 10; at = np.array([4 + math.cos(b) * 14.5, math.sin(b) * 17.5, 88 - max(0, math.cos(b)) * 13.5]); body.add(ball(at, 3.0, seal.but(gloss=0.8) if i == 5 else Mat(0.05, 0.05, 0.07, 0.9), 10, 7))
            if fine() and i == 5: body.add(lock(12, 1.5, seal, None, 6, 6, 0.8).aim(at + np.array([1.0, 0, -2.6]), (0.15, 0, -1), (1, 0, 0)))
        # torn wings of its haori on the shoulders
        for s in (-1, 1):
            st, q = R(7, 4), R(13, 7); G = [[(np.interp(j, [0, q - 1], [11.5, -12.5]) * (1 - 0.10 * i / (st - 1)), s * (15 + 19 * math.sin(0.5 * pi * i / (st - 1))), 94.5 - 15 * (i / (st - 1)) ** 1.7 - (3.2 * abs(math.sin(j * 2.1)) if i == st - 1 else 0) - 0.10 * (j - (q - 1) / 2) ** 2 * (13 / q) ** 2 * 0.5) for j in range(q)] for i in range(st)]
            body.add(surf(G if s > 0 else [r[::-1] for r in G], wet, 1.3, ink, False, np.array([0, s * 12.0, 74.0]), wall=paper, walls='b'))
        # its head: a bald ink brow, a topknot, the paper mask tied on
        hd = solid_out(skin([oval(x, 0, z, d, w, sides(20, 9)) for x, z, d, w in ((3, 91, 6.6, 6.8), (3.4, 95, 6.8, 7.0), (4, 99, 9.6, 9.8), (4, 104, 11, 11), (3, 109, 10.2, 10.2), (1.4, 113, 6.6, 6.8), (0.4, 114.6, 1.5, 1.5))], wet))
        hd.add(ball((-3, 0, 115), (3.6, 3.4, 2.6), seal, 10, 6), *[lock(17 - 2 * abs(j), 3.6, ink.but(gloss=0.6), wet, 6, 8, 0.6, 0.35).aim((-2, 0.8 * j, 116), (-0.55, 0.32 * j, 0.80 - 0.1 * abs(j)), (-1, 0, 0)) for j in (-1, 0, 1)])
        mz = R(11, 7); my = R(13, 7); G = []
        for i in range(mz):
            z = 1 - 2 * i / (mz - 1); w = 9.6 * math.sqrt(max(0.05, 1 - 0.92 * abs(z) ** 2.6)) * (1.0 if z > -0.2 else 1 - 0.28 * ss(0.2, 1.0, -z)); row = []
            for j in range(my):
                y = -1 + 2 * j / (my - 1); x = 16.4 - 6.4 * y * y - 1.6 * z * z; x += 1.9 * math.exp(-(y / 0.20) ** 2 - ((z + 0.10) / 0.30) ** 2) - 0.9 * math.exp(-((abs(y) - 0.42) / 0.20) ** 2 - ((z - 0.14) / 0.14) ** 2) + 0.8 * math.exp(-((abs(y) - 0.45) / 0.3) ** 2 - ((z - 0.38) / 0.12) ** 2); row.append((x, y * w, 103 + 12.4 * z))
            G.append(row)
        pm = paper.but(); pm.ramp = lambda x, y, z: tuple(np.array(paper.rgb) + (np.array(shade.rgb) - np.array(paper.rgb)) * ss(5, 10, abs(y)) * 0.7); mask = surf(G, pm, 1.2, shade, False, np.array([4.0, 0, 103.0]), wall=shade, walls='tblr'); hd.add(mask)
        face = lambda y, z: 16.4 - 6.4 * (y / 9.6) ** 2 - 1.6 * ((z - 103) / 12.4) ** 2
        for s in (-1, 1):
            hd.add(tube([(face(s * y, z) + 1.0, s * y, z) for y, z in ((1.6, 106.6), (3.8, 108.6), (7.4, 111.4))], [0.8, 1.3, 0.35], on(seal, 1.6), 5, up=(1, 0, 0), flat=0.4), tube([(face(s * y, z) + (0.4 if y < 6 else 0.5), s * y, z) for y, z in ((1.9, 104.2), (4.2, 104.4), (6.8, 106.0))], [0.35, 0.95, 0.3], on(ink, 1.6), 5, up=(1, 0, 0), flat=0.45))
            hd.add(tube([(face(s * y, z) + 0.45, s * y, z) for y, z in ((6.0, 101.4), (5.4, 97.6))], [0.75, 0.2], on(seal, 1.4), 5, up=(1, 0, 0), flat=0.4), tube(smooth_path([(8.6, s * 8.6, 104), (1, s * 11.8, 105), (-6, s * 8, 106), (-9.4, s * 1, 106)], R(8, 4)), 0.75, seal, 5), lock(20, 1.7, seal, darker(seal, 0.4), 5, 7, 0.35).aim((-9.6, s * 1.2, 105.4), (-0.72, 0.35 * s, -0.6), (0, 0, 1)))
        hd.add(tube([(face(y, 96.2) + 0.7, y, 96.2 - 0.25 * abs(y)) for y in (-2.6, 0, 2.6)], [0.2, 0.75, 0.2], on(seal, 1.5), 5, up=(1, 0, 0), flat=0.45), ball((face(0, 113) + 0.6, 0, 111.4), (0.5, 1.5, 1.5), on(seal, 1.4), 10, 6))
        # the tail of ink it rises on, its rags
        t = Trunk([(0, 0, 0), (10, 0, 0), (26, 0, 0), (46, 0, 0), (64, 0, 0), (78, 0, 0)], (13, 15.5, 13.4, 8.8, 4.4, 0.4), (12, 14.5, 12.8, 8.4, 4.2, 0.4)); tc = ink.but(); tc.ramp = lambda x, y, z: tuple(np.array(wet.rgb) * (0.75 - 0.45 * ss(10, 70, x))); tail = t.body(tc, 18, 14)
        for i in range(9 if fine() else 4): b = tau * i / (9 if fine() else 4) + 0.5; x = 14 + 7 * (i % 4); r = np.interp(x, [0, 10, 26, 46], [13, 15.5, 13.4, 8.8]) * 0.86; tail.add(lock(26 - 2 * (i % 4), 4.6, ink, wet, 6, 7, 0.4).aim((x, r * math.cos(b), r * math.sin(b)), (0.94, 0.26 * math.cos(b), 0.26 * math.sin(b)), (0, -math.sin(b), math.cos(b))))
        # an arm: a wide sleeve, a bare forearm bound in paper, a fist
        au = limb([(-5, 0, 8.5), (2, 0, 10.0), (14, 0, 9.0), (28, 0, 7.4), (38, 0, 6.6)], wet, 14, 9); n2 = R(16, 8); au.add(surf([[(x + (2.6 * abs(math.sin(j * 1.9)) if x > 30 else 0), r * math.cos(tau * j / n2), -r * math.sin(tau * j / n2) - max(0, math.sin(tau * j / n2)) * d) for j in range(n2)] for x, r, d in ((6, 10.2, 0), (16, 11.0, 0.6), (26, 11.8, 2.4), (34, 12.6, 5.2))], ink, 1.0, darker(ink, 0.4), True, np.array([[6, 0, 0], [16, 0, 0], [26, 0, 0], [34, 0, 0]], float), wall=seal, walls='b'))
        al = limb([(-4, 0, 6.6), (3, 0, 7.2), (16, 0, 6.0), (30, 0, 4.7), (40, 0, 4.8)], wet, 13, 9); al.add(*[hoop((14 + 4.0 * i, 0, 0), (1, 0.12 * (-1) ** i, 0.1), np.interp(14 + 4 * i, [3, 16, 30, 40], [7.2, 6.0, 4.7, 4.8]) + 0.35, 1.5, paper if i % 2 else shade, 16, 5, 1.6) for i in range(6 if fine(0.4) else 3)])
        hn = ball((1.5, 0, 0), (6.4, 6.6, 5.6), wet, 12, 8)  # the fist, closed round a rod along y
        for j in range(4): hn.add(tube(smooth_path([(3.0, -4.6 + 3.1 * j, 4.2), (7.4, -4.6 + 3.1 * j, 3.2), (7.6, -4.6 + 3.1 * j, -2.2), (3.6, -4.6 + 3.1 * j, -4.4)], R(7, 4)), 1.75, wet, 7, up=(0, 1, 0)))
        hn.add(tube(smooth_path([(1.0, -5.4, -2.4), (4.4, -6.6, -4.6), (7.0, -2.6, -5.0)], R(6, 4)), 1.8, wet, 7))
        # the brush
        br = tube([(x, 0, 0) for x in np.linspace(0, 94, R(16, 7))], [2.7 + (0.5 if i % 4 == 0 else 0) for i in range(R(16, 7))], wood, 9); br.add(*[lathe([(-0.9, 2.9), (0, 3.6), (0.9, 2.9)], darker(wood, 0.35), 10).move(x, 0, 0) for x in (16, 34, 53, 72)])
        br.add(lathe([(90, 2.8), (91, 4.4), (93.5, 4.9), (96, 4.0), (98, 4.2), (103, 5.0), (105, 4.6), (105.6, 3)], seal.but(gloss=0.7), 14), hoop((92.6, 0, 0), (1, 0, 0), 5.0, 0.7, gold, 16, 5), hoop((103.4, 0, 0), (1, 0, 0), 5.2, 0.7, gold, 16, 5), lathe([(-3.5, 1.0), (-3, 2.6), (0, 3.4), (2.6, 3.4), (3.4, 2.7)], gold, 10), tube(smooth_path([(-3, 0, 0), (-10, 0, 1.5), (-13, 0, -2.5), (-8, 0, -4.5), (-3, 0, -0.5)], R(10, 5)), 0.7, seal, 5))
        hc = ink.but(gloss=0.95); hc.ramp = lambda x, y, z: tuple(np.array(paper.rgb) * 0.55 * (1 - ss(106, 118, x)) + np.array((0.03, 0.03, 0.05)) * ss(106, 118, x)); hx_ = [(104, 4.4), (110, 6.2), (120, 7.9), (130, 7.2), (142, 4.4), (150, 2.0), (156, 0.2)]; nn = sides(18, 8)
        br.add(solid_out(skin([np.stack([np.full(nn, x + 0.0), r * (1 + 0.07 * np.cos(np.arange(nn) * tau / nn * 6) * fine()) * np.cos(np.arange(nn) * tau / nn), r * (1 + 0.07 * np.cos(np.arange(nn) * tau / nn * 6) * fine()) * np.sin(np.arange(nn) * tau / nn)], 1) for x, r in hx_], hc)))
        if fine(): br.add(*[lock(20, 1.5, ink.but(gloss=0.9), None, 5, 6, 0.6).aim((128, 5.0 * math.cos(b), 5.0 * math.sin(b)), (1, 0.05 * math.cos(b), 0.05 * math.sin(b)), (0, math.sin(b), math.cos(b))) for b in (0.4, 2.0, 3.4, 5.1)])
        return dict(body=body, head=hd, tail=tail, armU=au, armL=al, hand=hn, brush=br)
    return groups


def oni():
    """The Oni Mask on a player's face (sizes of MsOniForm; a hero's own units): `mask`, and `crack` over it once it is failing."""
    red = look('OmFace', 0.85); dk = darker(red, 0.45, gloss=0.8); lt = red.mix(Mat(1, 0.55, 0.4), 0.25, gloss=0.85); hornm = look('OmHorn', 0.5); gold = look('OmGold', 0.8); shade = look('OmShade', 0.6); hair = Mat(0.05, 0.03, 0.05, 0.4)
    def groups():
        nz, ny = R(17, 9), R(19, 9); G = []; e = lambda y, z, y0, z0, sy, sz: math.exp(-((y - y0) / sy) ** 2 - ((z - z0) / sz) ** 2)
        def f(y, z):  # how far out the face is there (y 0..1 to its side, z -1..1 up)
            a = abs(y); x = 6.2 - 5.4 * a ** 2.4 - 1.1 * abs(z) ** 2.5; return x + 2.5 * e(a, z, 0, -0.16, 0.17, 0.20) + 1.3 * e(a, z, 0.17, -0.22, 0.10, 0.10) + 1.5 * e(a, z, 0.38, 0.30, 0.22, 0.10) + 0.9 * e(a, z, 0.06, 0.34, 0.12, 0.16) - 1.7 * e(a, z, 0.40, 0.10, 0.17, 0.10) + 1.3 * e(a, z, 0.55, -0.20, 0.17, 0.16) + 1.1 * e(a, z, 0, -0.86, 0.35, 0.14) - 1.3 * e(a, z, 0, -0.52, 0.42, 0.10)
        half = lambda z: 8.6 * (1 - 0.30 * ss(0.35, 1, z) ** 2) * (1 - 0.46 * ss(0.15, 1.0, -z)); up = lambda y, z: 41 + 9.6 * z + (1.6 * abs(y) ** 1.6 if z > 0 else 0.6 * abs(y)) * abs(z); at = lambda y, z, out=0.0: np.array([2.6 + f(y, z) + out, y * half(z), up(y, z)])
        for i in range(nz): z = 1 - 2 * i / (nz - 1); G.append([at(-1 + 2 * j / (ny - 1), z) for j in range(ny)])
        c = red.but(); c.ramp = lambda x, y, z: tuple(np.array(dk.rgb) + (np.array(lt.rgb) - np.array(dk.rgb)) * ss(2.0, 9.4, x)); m = surf(G, c, 0.8, shade, False, np.array([-3.0, 0, 41.0]), wall=dk, walls='tblr')
        m.add(ball(at(0, -0.53, -0.8), (1.3, 4.3, 1.5), on(shade, 1.0), 12, 6))
        for s in (-1, 1):
            m.add(lamp(at(0.40 * s, 0.10, 0.15), (0.75, 1.75, 0.85), gold.mix(Mat(1, 1, 0.8), 0.25), (1, 0.28 * s, 0), shade, shade, tilt=-0.30 * s))
            br = [at(s * a, z, 0.35) for a, z in ((0.10, 0.24), (0.30, 0.34), (0.58, 0.50), (0.86, 0.80))]; m.add(tube(smooth_path(br, R(9, 5)), np.interp(np.linspace(0, 1, R(9, 5)), [0, 0.3, 0.75, 1], [0.75, 1.15, 0.9, 0.15]), gold, 7))
            for j in range(3 if fine() else 0): m.add(lock(5.0 - j, 0.85, hair, gold, 5, 5, 0.5).aim(at(s * (0.40 + 0.17 * j), 0.42 + 0.10 * j, 0.6), (0.35, 0.35 * s, 0.9), (1, 0, 0)))
            H = [at(0.42 * s, 0.72, -0.6), (6.2, s * 7.0, 53.6), (3.6, s * 9.8, 58.6), (4.4, s * 9.2, 65.0)]; m.add(horn(H, 2.15, hornm, look('OmGold').mix(dk, 0.25), 9, 13, 6, darker(hornm, 0.35)), hoop(np.array(H[0]) + np.array([0.0, 0.3 * s, 0.8]), np.array(H[1]) - np.array(H[0]), 2.35, 0.65, gold, 16, 5))
            m.add(claw([at(0.30 * s, -0.66, 0.1), at(0.34 * s, -0.46, 1.5), at(0.36 * s, -0.24, 1.7)], 0.85, hornm, n=7, steps=6), claw([at(0.18 * s, -0.42, 0.0), at(0.18 * s, -0.55, 0.6), at(0.17 * s, -0.68, 0.7)], 0.6, hornm, n=6, steps=5))
            ck = [at(s * a, z, 0.12) for a, z in ((0.92, 0.02), (0.72, -0.10), (0.50, -0.38), (0.34, -0.72))]; m.add(tube(smooth_path(ck, R(9, 5)), np.interp(np.linspace(0, 1, R(9, 5)), [0, 0.4, 1], [0.25, 0.6, 0.2]), on(shade, 0.9), 5, up=(1, 0, 0), flat=0.5))
            m.add(ear((2.0, s * 7.6, 41.5), (-0.6, s * 12.6, 47.5), 1.9, 0.8, red, dk, 0.4, (1, 0.2 * s, 0)), hoop((0.6, s * 9.9, 40.6), (0.35, 1, 0), 1.35, 0.32, gold, 14, 5))
            m.add(tube(smooth_path([(1.4, s * 8.2, 42), (-5, s * 9.6, 42.6), (-10.6, s * 6, 43), (-12.6, s * 0.8, 43)], R(9, 5)), 0.6, gold.mix(red, 0.6), 5))
        if fine(): m.add(*[box(at(0.07 * j, -0.455, -0.05), (0.5, 0.36, 0.75), on(hornm, 1.4), 0.12) for j in (-1.5, -0.5, 0.5, 1.5)], *[box(at(0.08 * j, -0.62, 0.0), (0.5, 0.36, 0.6), on(hornm, 1.4), 0.12) for j in (-1.5, -0.5, 0.5, 1.5)])
        m.add(ball(at(0, 0.62, 0.25), (0.6, 1.3, 1.5), gold, 10, 7), ball(at(0, 0.62, 0.75), (0.45, 0.6, 0.8), on(shine(look('OmRed').mix(Mat(1, 0.5, 0.3), 0.4)), 1.6), 8, 6))
        nb = 9 if fine() else 5
        for j in range(nb): b = -1 + 2 * j / (nb - 1); m.add(lock(9 - 3 * abs(b), 1.5, hair, dk, 5, 6, 0.5).aim((2.0, 4.6 * b, 50.6 - 0.6 * abs(b)), (-0.72, 0.42 * b, 0.62), (0, 0, 1)))
        cr = Part()
        for pts in (((0.05, 0.95), (0.16, 0.70), (0.04, 0.50), (0.22, 0.26)), ((0.22, 0.26), (0.10, 0.04), (0.30, -0.12), (0.22, -0.34)), ((0.10, 0.04), (-0.18, 0.02), (-0.34, -0.12)), ((0.16, 0.70), (0.42, 0.74), (0.62, 0.64)), ((0.30, -0.12), (0.62, -0.20), (0.86, -0.10))):
            w = np.interp(np.linspace(0, 1, len(pts)), [0, 0.5, 1], [0.40, 0.50, 0.15]); cr.add(tube([at(y, z, 0.35) for y, z in pts], w, on(shade, 2.6), 4, up=(1, 0, 0), flat=0.5), tube([at(y, z, 0.60) for y, z in pts], w * 0.42, on(shine(gold), 3.0), 4, up=(1, 0, 0), flat=0.5))
        return dict(mask=m, crack=cr)
    return groups


def beast():
    """Forbidden Path's hunter (sizes of MsBeastForm): long, black, a red fire down its spine; a leg's halves 13 and 13.6 (fore), 13.6 and 14.6 (hind)."""
    ink = Mat(0.075, 0.045, 0.065, 0.6); rim = look('BeastRim', 0.5); spine = look('BeastSpine', 0.4); red = look('FpRed', 0.6); under = Mat(0.16, 0.05, 0.075, 0.5); eyem = look('BeastEye'); fang = Mat(1.0, 0.90, 0.86, 0.7); hot = Mat(1.0, 0.36, 0.26)
    def groups():
        b = Trunk([(27, 0, 27.0), (19, 0, 27.4), (8, 0, 26.2), (-5, 0, 26.4), (-16, 0, 26.2), (-26, 0, 26.0), (-32, 0, 27.0)], (3, 10.6, 9.6, 6.6, 7.8, 8.2, 1.6), (4, 11.8, 10.2, 6.8, 8.4, 8.0, 1.8)); c = b.coat(ink, under, darker(ink, 0.4)); body = b.body(c, 22, 19)
        if not far(): body.add(b.fur((0.10, 0.22, 0.34, 0.46, 0.58, 0.68, 0.78, 0.88) if best() else (0.12, 0.32, 0.55, 0.78) if fine() else (0.15, 0.75), 7.8, c, 13, 3, 0.45, 0.22))
        for s in (-1, 1):
            body.add(*[tube(smooth_path([b.at(u, s * 0.55, 0.0)[0], b.at(u + 0.012, s * 0.15, 0.25)[0], b.at(u + 0.03, s * -0.45, 0.0)[0]], R(7, 4)), np.interp(np.linspace(0, 1, R(7, 4)), [0, 0.5, 1], [0.25, 0.95, 0.2]), under.but(gloss=0.7), 5) for u in ((0.34, 0.41, 0.48, 0.55) if fine() else ())])
            body.add(ball((14, s * 6.6, 26.6), (6.6, 4.2, 7.8), ink, 12, 8), ball((-21, s * 5.0, 25.6), (7.8, 4.0, 7.4), ink, 12, 8))
        for i in range(11 if fine() else 7):  # the hackles, black and burning by turns
            k = i / (10 if fine() else 6); x = 22 - 52 * k; z = b.at((27 - x) / 59.5, 1.0, 0)[0][2]; h = 13 * (1 - 0.45 * k); m = (red, ink)[i % 2]; body.add(horn([(x + 1.5, 0, z - 2.5), (x - 3.0, 0.8 * (-1) ** i, z + 0.55 * h), (x - 10.5, 2.0 * (-1) ** i, z + h)], 3.4 - 1.2 * k, m if i % 2 else red.mix(spine, 0.35), hot if i % 2 == 0 else spine, 6, 7))
        n = Trunk([(12, 0, 28.6), (20, 0, 31.4), (28, 0, 35.4), (34, 0, 38.4)], (8.4, 9.4, 8.0, 6.0), (10.0, 9.8, 8.0, 6.2)); nc = n.coat(ink, under, darker(ink, 0.4)); neck = n.body(nc, 18, 9)
        if not far(): neck.add(n.fur((0.88, 0.64, 0.40, 0.16) if fine() else (0.7, 0.3), 10.5, nc, 13, 11, 0.5, 0.36))
        for i in range(4): x, z = ((20, 39.6), (25, 41.8), (29.5, 43.2), (15.5, 38))[i]; neck.add(horn([(x + 1, 0, z - 2.6), (x - 3.4, 0.7 * (-1) ** i, z + 7), (x - 11.5, 1.8 * (-1) ** i, z + 13)], 3.3, red.mix(spine, 0.35) if i % 2 else ink, hot if i % 2 else spine, 6, 7))
        h = Trunk([(52.5, 0, 34.4), (50.4, 0, 35.2), (45.0, 0, 35.8), (40.0, 0, 38.2), (34.5, 0, 39.8), (28.6, 0, 38.6)], (1.4, 2.7, 3.3, 6.0, 7.0, 4.2), (1.2, 2.2, 2.7, 4.7, 5.9, 4.0)); hc = h.coat(ink, under, darker(ink, 0.3)); head = h.body(hc, 18, 17)
        head.add(ball((52.2, 0, 35.8), (1.4, 1.7, 1.2), BLACK, 9, 6), ball((45, 0, 33.6), (7.0, 2.4, 0.9), on(MAW, 0.2), 10, 5))
        if fine(): head.add(h.fur((0.82,), 7.5, hc, 13, 21, 0.45, 0.45))
        for s in (-1, 1):
            head.add(ear((31.6, s * 4.4, 43.2), (23.0, s * 9.6, 55.6), 3.2, 1.3, ink, spine, 0.4, (1, -0.2 * s, 0.1)), horn([(34.6, s * 3.6, 44.0), (30.4, s * 6.0, 49.6), (21.0, s * 5.6, 53.4)], 1.7, spine, hot, 7, 8, 4))
            p, d = h.at(0.45, s * 0.80); head.add(lamp(p, (1.0, 1.9, 1.0), eyem.mix(Mat(1, 0.7, 0.5), 0.2), np.asarray(d) + np.array([0.5, 0, 0]), BLACK, BLACK, tilt=-0.42 * s), claw([p + np.array([-1.2, 0.25 * s, 0.5]), p + np.array([-6, 1.6 * s, 2.0]), p + np.array([-12, 3.0 * s, 4.6])], 0.75, shine(eyem, 1.0, 1.8), n=5, steps=6))
            head.add(tube([p + np.array([3.0, -s * 0.9, 0.9]), p + np.array([0.3, 0.2 * s, 2.0]), p + np.array([-3.2, 1.0 * s, 2.6])], [0.45, 1.1, 0.4], ink.but(bias=0.7), 6))
            head.add(claw([(49.4, s * 2.1, 34.2), (49.8, s * 2.4, 31.2), (48.6, s * 2.2, 28.8)], 0.85, fang, n=6, steps=6))
            if fine(): head.add(teeth([(51.4, s * 1.2, 33.6), (50.4, s * 1.8, 33.7)], 1.5, fang, 2, 0.38, (0, 0, -1)), teeth([(47.4, s * 2.6, 33.9), (40.5, s * 3.4, 34.2)], 1.9, fang, 5, 0.48, (0, 0, -1)))
        jw = Trunk([(49.6, 0, 31.6), (45, 0, 31.0), (39, 0, 31.6), (33.6, 0, 34.0)], (1.4, 2.3, 3.4, 4.4), (0.9, 1.3, 1.8, 2.8)); jaw = jw.body(jw.coat(ink, under, MAW, high=(0.15, 0.5)), 12, 9); jaw.add(ball((43, 0, 32.4), (4.8, 1.5, 0.5), on(red, 0.5), 9, 5))
        for s in (-1, 1): jaw.add(claw([(48.0, s * 1.4, 31.8), (48.4, s * 1.7, 34.2), (47.6, s * 1.6, 36.2)], 0.65, fang, n=6, steps=5)); jaw.add(teeth([(46.2, s * 1.8, 32.0), (40.4, s * 2.8, 32.4)], 1.5, fang, 5, 0.4) if fine() else Part()); jaw.add(claw([(38, s * 3.2, 30.6), (34, s * 4.4, 29.0), (29, s * 4.8, 29.4)], 1.1, spine, n=5, steps=5))
        t = Trunk([(0, 0, 0), (8, 0, 0), (18, 0, 0), (30, 0, 0), (42, 0, 0)], (3.6, 4.6, 4.8, 3.6, 0.4), (3.6, 4.4, 4.6, 3.4, 0.4)); tc = ink.but(); tc.ramp = lambda x, y, z: tuple(np.array(ink.rgb) + (np.array(red.rgb) - np.array(ink.rgb)) * ss(20, 42, x)); tail = t.body(tc, 12, 12)
        if not far(): tail.add(t.fur((0.15, 0.34, 0.52, 0.70, 0.86) if fine() else (0.3, 0.7), 8.0, tc, 9, 31, 0.5, 0.28))
        leg = ink.mix(under, 0.35)
        fu = limb([(-5, 0, 2.6, 4.6), (-1, 0.3, 4.0, 6.2), (5, 0.3, 3.2, 4.4), (13, 0, 2.2, 2.5)], ink, 11, 9); fl = limb([(-1, 0.3, 2.3, 2.7), (5, 0, 2.1, 2.3), (10, 0, 1.6, 1.8), (13.6, 0, 1.8, 2.0)], leg, 10, 7); hu = limb([(-6, 0, 3.0, 5.0), (-1, -0.3, 4.4, 7.0), (6, 0, 3.4, 5.0), (13.6, 0, 2.2, 2.7)], ink, 11, 9); hl = limb([(-1, 0, 2.2, 2.6), (5, -2.6, 1.9, 2.3), (8.6, -3.2, 1.5, 1.8), (11.8, -1.6, 1.5, 1.7), (14.6, 0, 1.7, 1.9)], leg, 10, 10)
        fl.add(claw([(1.5, 0, 2.0), (-1.5, 0, 5.0), (-6, 0, 6.6)], 1.5, red.mix(spine, 0.4), n=5, steps=5)); hl.add(claw([(8.4, 0, -4.2), (6.4, 0, -7.0), (2.6, 0, -8.6)], 1.3, red.mix(spine, 0.4), n=5, steps=5))
        pw = ball((2.0, 0, 1.9), (4.8, 3.6, 2.4), leg, 12, 7).warp(lambda x, y, z: (x, y, max(0.0, z)))
        for j in (-1, 0, 1): pw.add(ball((5.6, 2.2 * j, 1.5), (2.4, 1.5, 1.6), leg.but(bias=0.3), 8, 6), claw([(6.6, 2.3 * j, 1.7), (10.0, 2.9 * j, 2.2), (12.4, 3.2 * j, 0.1)], 1.05, red.mix(hot, 0.25, gloss=0.8), n=6, steps=6))
        return dict(body=body, neckF=neck, head=head, jaw=jaw, tail=tail, foreU=fu, foreL=fl, hindU=hu, hindL=hl, paw=pw)
    return groups


def gong():
    """Five Shadow Gong (sizes of DrawGongShow), facing x: `frame`, `disc` on its cords from (0, 0, 98), the Ninja's `mallet` along x from the grip, 58 long."""
    wood = look('FsgWood', 0.45); lac = look('FsgLacquer', 0.7); red = look('FsgRed', 0.6); bronze = look('FsgBronze', 0.8); gold = look('FsgGold', 0.85); pale = look('FsgPale', 0.4); rope = Mat(0.82, 0.70, 0.45, 0.1); dk = darker(bronze, 0.35)
    def groups():
        f = Part()
        for s in (-1, 1):
            f.add(loft([(0, 0, 7.4, 7.4), (2.5, 0, 7.4, 7.4), (4.5, 0, 6.2, 6.2), (9, 0, 5.8, 5.8), (10, 0, 5.0, 5.0)], red, 14, p=3.2).move(0, s * 42, 0), loft([(9, 0, 4.4, 4.4), (55, 0, 4.0, 4.0), (106, 0, 3.6, 3.6)], wood, 14).move(0, s * 42, 0))
            f.add(box((0, s * 42, 3.2), (17, 3.4, 3.0), red, 0.9), *[box((q * 15.6, s * 42, 3.4), (2.0, 4.0, 3.9), gold, 0.6) for q in (-1, 1)])
            for q in (-1, 1): f.add(tube([(q * 14, s * 42, 5), (q * 3.4, s * 42, 25)], 1.9, lac, 7, up=(0, 1, 0)))
            for z in (28, 78): f.add(hoop((0, s * 42, z), (0, 0, 1), 4.3 - z * 0.004, 1.0, gold, 16, 5, 1.6))
            f.add(lathe([(0, 4.0), (1.4, 5.2), (3.6, 5.4), (5.0, 4.4)], gold, 14).aim((0, s * 42, 93), (0, 0, 1), (1, 0, 0)))
        bow = lambda y, z, up: (0, y, z + up * (abs(y) / 66) ** 2.6)
        def beam(L, z, up, h, w, m, bev=0.8):
            n = R(17, 9); ys = np.linspace(-L, L, n); g = [[np.array(bow(y, z, up)) + np.array([a * w, 0, b * h]) for a, b in ((1, -0.8), (1, 0.8), (0.86, 1), (-0.86, 1), (-1, 0.8), (-1, -0.8), (-0.86, -1), (0.86, -1))] for y in ys]; return solid_out(skin([np.array(r) for r in g], m))
        f.add(beam(56, 88, 0, 2.4, 2.2, lac), beam(60, 102.5, 3.0, 3.8, 4.4, lac), beam(67, 109.6, 7.5, 3.0, 5.8, red), beam(69, 113.4, 9.0, 1.4, 7.0, darker(wood, 0.45)), beam(48, 12.5, 0, 2.2, 2.0, lac))
        for s in (-1, 1): f.add(box((0, s * 66.5, 109.6 + 7.4), (6.3, 1.6, 3.9), gold, 0.5), box((0, s * 59.4, 105), (4.9, 1.4, 4.3), gold, 0.5), box((0, s * 55.6, 88), (2.8, 1.2, 3.0), gold, 0.4), box((0, s * 48, 12.5), (2.6, 1.2, 2.8), gold, 0.4))
        for q in (-1, 1): f.add(lathe([(0, 0.05), (0, 7.4), (0.9, 8.0), (1.8, 7.2), (1.8, 5.6), (1.2, 5.2), (1.2, 0.05)], gold, 18).aim((q * 5.2, 0, 109.2), (q, 0, 0), (0, 0, 1)), *[claw([(q * 6.6, 0.4 * math.cos(b), 109.2 + 0.4 * math.sin(b)), (q * 7.2, 2.6 * math.cos(b), 109.2 + 2.6 * math.sin(b)), (q * 6.8, 5.0 * math.cos(b + 0.35), 109.2 + 5.0 * math.sin(b + 0.35))], 0.95, on(red, 0.8), n=5, steps=5) for b in np.arange(5) * tau / 5 + pi / 2])
        # a sacred rope under the beam, its paper streamers
        n = R(38, 12); P = [(4.6, y, 98.5 - 9 * (1 - (y / 38) ** 2) * 0.55 - 0.0) for y in np.linspace(-38, 38, n)]; f.add(tube(P, 1.7 * (1 + 0.16 * np.cos(np.arange(n) * pi)) * np.interp(np.abs(np.linspace(-1, 1, n)), [0, 1], [1.2, 0.8]), rope, 7))
        for y in (-25, -9, 9, 25):
            z = 95.5 - 4.6 * (1 - (y / 38) ** 2)
            for i in range(3): f.add(box((5.2 + 0.25 * i, y + (1.5 if i % 2 else -1.5), z - 2.6 - 4.4 * i), (0.3, 2.3, 2.5), pale.mix(Mat(1, 1, 1), 0.6), 0.0).turn('x', 0.0))
        # the disc: a deep rim, hammered rings, five small bosses round the great one
        prof = [(-3.4, 0.05), (-3.4, 27), (-5.0, 30.2), (-3.6, 32.0), (2.2, 32.0), (3.6, 30.8), (3.6, 28.8), (2.0, 27.4), (1.7, 23.4), (2.7, 22.4), (1.9, 21.2), (2.1, 14.6), (3.0, 13.6), (2.3, 12.4), (2.6, 9.6), (4.2, 8.6), (7.0, 5.4), (7.8, 2.4), (8.0, 0.05)]
        d = lathe(prof, gold, 40); c = gold.but(); c.ramp = lambda x, y, z: (lambda r: tuple(np.array(gold.rgb) * (0.80 + 0.35 * math.exp(-((r - 18) / 5) ** 2) - 0.32 * math.exp(-((r - 27.4) / 1.8) ** 2) - 0.25 * math.exp(-((r - 10.8) / 1.6) ** 2)) if x > 0 else np.array(bronze.rgb)))(math.hypot(y, z)); d.paint(lambda p, w: c)
        d.add(*[lathe([(0, 2.7), (1.6, 2.3), (2.4, 0.9), (2.5, 0.05)], bronze.mix(gold, 0.3), 10, False).aim((1.8, 18 * math.cos(b), 18 * math.sin(b)), (1, 0, 0), (0, 0, 1)) for b in np.arange(5) * tau / 5 + pi / 2])
        if fine(): d.add(*[ball((3.2, 29.6 * math.cos(b), 29.6 * math.sin(b)), (0.9, 1.0, 1.0), bronze, 7, 5) for b in np.arange(16) * tau / 16])
        d.move(0, 0, 48)
        for s in (-1, 1): d.add(tube([(0, s * 14, 98), (0, s * 12.4, 88), (0, s * 11, 76.6)], 1.3, red, 7, up=(1, 0, 0)), hoop((0, s * 11, 76.0), (0, 1, 0), 2.6, 0.8, bronze, 14, 5), hoop((0, s * 14, 97.6), (0, 1, 0.2), 2.6, 1.1, red, 12, 5))
        m = tube([(-7, 0, 0), (10, 0, 0), (44, 0, 0)], [2.2, 2.0, 1.8], Mat(0.48, 0.29, 0.16, 0.4), 9); m.add(grip(-6, 8, 2.1, red, darker(red, 0.35), 6, over=2.1), lathe([(-1.4, 1.2), (-1, 2.8), (1, 2.8), (1.4, 1.2)], gold, 10).move(-7.4, 0, 0))
        h = lathe([(-13, 0.05), (-13, 6.2), (-11.6, 7.6), (-8, 8.2), (8, 8.2), (11.6, 7.6), (13, 6.2), (13, 0.05)], pale, 18).turn('z', pi / 2); h.add(*[hoop((0, q * 7.4, 0), (0, 1, 0), 8.3, 1.0, red, 20, 5, 1.4) for q in (-1, 1)], hoop((0, 0, 0), (0, 1, 0), 8.3, 1.5, red, 20, 5, 1.8), *[ball((0, q * 12.9, 0), (3.4, 0.5, 3.4), on(red, 0.5), 12, 5) for q in (-1, 1)]); m.add(h.move(50, 0, 0))
        return dict(frame=f, disc=d, mallet=m)
    return groups


def crane():
    """A crane of Hundred Paper Cranes (sizes of DrawCrane): `body` folded round 0, a `wing` for its left, hinged on x."""
    paper = look('HpcPaper', 0.08); dim = look('HpcWing', 0.08); seal = look('HpcSeal', 0.2); fold = darker(paper, 0.16)
    def tri(*t):  # folded sheets: each (corners, colour), seen from both sides
        q = Part()
        for p, m in t:
            p = np.array(p, float); n = np.cross(p[1] - p[0], p[2] - p[0]); n /= max(1e-6, np.linalg.norm(n)); k = len(p); q.add(Part(np.vstack([p + n * 0.09, p - n * 0.09]), [tuple(range(k)), tuple(range(2 * k - 1, k - 1, -1))], m))
        return q
    def groups():
        q = Part()
        for s in (-1, 1):
            q.add(tri(([(5.0, 0, 1.6), (0, 0, -3.8), (-1.0, s * 2.6, 0.6)], paper), ([(-6.0, 0, 1.6), (0, 0, -3.8), (-1.0, s * 2.6, 0.6)], fold), ([(5.0, 0, 1.6), (-1.0, s * 2.6, 0.6), (-1, 0, 3.4)], paper), ([(-6.0, 0, 1.6), (-1.0, s * 2.6, 0.6), (-1, 0, 3.4)], dim)))
            q.add(tri(([(3.0, s * 0.9, 0.2), (5.2, 0, 0.0), (10.6, 0, 7.6), (9.0, s * 0.35, 8.0)], paper), ([(3.0, s * 0.9, 0.2), (9.0, s * 0.35, 8.0), (3.4, 0, 2.6)], dim), ([(9.0, s * 0.4, 8.1), (10.8, 0, 6.6), (14.2, 0, 5.4), (10.4, 0, 9.0)], paper), ([(-3.6, s * 0.9, 0.0), (-5.6, 0, -0.4), (-12.6, 0, 8.0), (-4.6, 0, 2.6)], fold)))
        q.add(tri(([(12.0, 0.25, 6.3), (14.3, 0, 5.3), (12.2, 0.25, 7.4)], seal), ([(12.0, -0.25, 6.3), (14.3, 0, 5.3), (12.2, -0.25, 7.4)], seal)))
        w = tri(([(4.0, 0, 0), (-0.6, 0, 0.5), (-1.4, 14.0, 0.0)], paper), ([(-0.6, 0, 0.5), (-5.6, 0, 0), (-1.4, 14.0, 0.0)], dim)); w.add(lathe([(0, 1.7), (0.35, 1.5), (0.35, 0.05)], on(seal, 0.6), 7, False).aim((-1.0, 4.6, 0.30), (0, 0, 1), (1, 0, 0)))
        return dict(body=q, wing=w)
    return groups


def bamboo():
    """A stalk of the Bamboo Grove, 5 across and 62 long from its root at 0, cut on the slant; the pose sinks it into the floor. `caneB`: with leaves."""
    dk = rgb(47, 85, 32, 0.4); mid = rgb(127, 176, 74, 0.55); node = rgb(214, 228, 160, 0.4); cut = rgb(228, 220, 174, 0.2); leafm = rgb(98, 158, 58, 0.35)
    def cane(turned_, leaves):
        n = sides(12, 6); a = np.arange(n) * tau / n + 0.26; rows, tint = [], []
        def ring(z, r, t, slant=0.0): rows.append(np.stack([r * np.cos(a), r * np.sin(a), z + slant * np.sin(a) * r], 1)); tint.append(t)
        for i in range(6):
            z = 10.4 * i + (0.7 if i % 2 else 0); ring(z + 0.0, 2.75, 1.25); ring(z + 0.9, 2.36, 0.78)
            if fine(): ring(z + 4.6, 2.30, 1.0)
            ring(z + (9.6 if i < 5 else 3.4), 2.40, 0.95)
        top = 60.4; ring(top, 2.42, 1.05, 0.75); q = skin(rows, mid, True, False); c = mid.but(); c.ramp = lambda x, y, z: tuple(np.array(dk.rgb) + (np.array(mid.rgb) - np.array(dk.rgb)) * (0.35 + 0.65 * ss(-2.4, 1.6, x * 0.5 - y * 0.85))); q.paint(lambda p, w: c); o = q.own(); o[:, :3] = np.repeat(np.array(tint), n)[:, None]
        q.add(*[hoop((0, 0, 10.4 * i + (0.7 if i % 2 else 0) + 0.2), (0, 0, 1), 2.62, 0.34, on(node, 0.3), 12, 4) for i in range(1, 6)] if fine(0.4) else [])
        lip = np.stack([2.42 * np.cos(a), 2.42 * np.sin(a), top + 0.75 * np.sin(a) * 2.42], 1); inn = np.stack([1.6 * np.cos(a), 1.6 * np.sin(a), top + 0.75 * np.sin(a) * 1.6], 1); low = inn * np.array([0.9, 0.9, 1]) - np.array([0, 0, 2.2]); q.add(solid_out_up(skin([lip, inn], cut, False, False)), skin([inn, low], darker(cut, 0.45), False, True))
        for z, b, L in leaves:
            d = np.array([math.cos(b), math.sin(b), 0]); at = np.array([0, 0, z]) + d * 2.2; q.add(tube([at, at + d * 3 + np.array([0, 0, 2.2])], [0.5, 0.25], mid, 4, up=(0, 0, 1)))
            for j in range(3 if fine() else 2): e = b + 0.75 * (j - 1); w = np.array([math.cos(e), math.sin(e), 0.35 - 0.35 * abs(j - 1)]); q.add(lock(L - 1.5 * abs(j - 1), 1.35, leafm, lighter(leafm, 0.25), 4, 5, 0.22, -0.035).aim(at + d * 2.6 + np.array([0, 0, 2.0]), w, (0, 0, 1)))
        return q
    def solid_out_up(q): return orient(q, lambda p: (0, 0, 1))
    def groups(): return dict(cane=cane(0, ()), caneB=cane(1, ((42.4, 0.6, 9.5), (52.6, 3.5, 7.5))))
    return groups


def plates():
    """A plate of the Ceremonial Armor (11 by 9, DrawCerePlate) hanging upright, its face along x: `plate`, its cracks as it wears (`crackA`, `crackB`)."""
    edge = look('CereEdge', 0.6); lac = look('CereLacquer', 0.9); dk = look('CereLacquerDk', 0.8); gold = look('CereGold', 0.85); goldlt = look('CereGoldLt', 0.85); lace = look('CereLace', 0.15); crk = look('CereCrack', 0.1)
    def groups():
        bow = lambda y: -0.052 * y * y; q = Part()
        def row(y0, y1, z0, z1, out, m, t=0.7, k=None):  # a lame: bowed round the body, its foot lifted over the next
            k = R(k or 13, 5); ys = np.linspace(y0, y1, k); G = [[(bow(y) + out + (0.55 if i == 2 else 0.25 if i == 1 else 0), y * (1 + 0.012 * i), z) for y in ys] for i, z in enumerate((z1, (z0 + z1) / 2, z0))]; return surf(G, m, t, edge, False, np.array([-12.0, 0, (z0 + z1) / 2]), wall=edge, walls='tblr')
        q.add(row(-5.5, 5.5, -4.6, 4.7, -0.3, dk.mix(lac, 0.35), 0.5), *[tube([(bow(y) - 0.75, y, 3.9 * s * y / 5.2 * -1) for y in np.linspace(-5.2, 5.2, R(9, 5))], 0.42, lace, 5, up=(1, 0, 0), flat=1.5) for s in (-1, 1)], ball((-0.9, 0, 0), (0.55, 1.1, 1.1), gold, 9, 6), *[tube([(bow(y) - 0.7, y, z) for y in np.linspace(-5.0, 5.0, R(9, 5))], 0.28, gold, 5) for z in (3.7, -3.9)])  # (its back, seen when it hangs before you: crossed cords on a gold boss)
        for i in range(4): z = 2.5 - 1.95 * i; q.add(row(-4.9, 4.9, z - 2.15, z + 0.25, 0.35 - 0.12 * i, lac if i % 2 == 0 else lac.mix(dk, 0.4), 0.6))
        for i in range(4):
            z = 2.5 - 1.95 * i
            for j in range(7 if fine() else 5): y = -4.2 + 8.4 * j / (6 if fine() else 4); x = bow(y) + 0.95 - 0.12 * i; q.add(box((x, y, z - 1.1), (0.32, 0.26, 0.78), on(lace, 0.6), 0.1 if best() else 0))
        q.add(tube([(bow(y) + 0.8, y, 3.6 + 0.10 * (5.5 - abs(y))) for y in np.linspace(-5.7, 5.7, R(13, 5))], [1.0] * R(13, 5), gold, 7, up=(0, 0, 1), flat=1.1), tube([(bow(y) + 0.75, y, -5.0) for y in np.linspace(-5.4, 5.4, R(11, 5))], 0.5, gold, 6))
        for s in (-1, 1): q.add(tube([(bow(5.5) + 0.5, s * 5.6, z) for z in (4.2, 0, -5.0)], 0.5, gold, 6, up=(1, 0, 0)), ball((bow(4.4) + 1.9, s * 4.4, 3.8), (0.6, 0.85, 0.85), goldlt, 8, 5), tube(smooth_path([(0.2, s * 3.6, 4.6), (-0.6, s * 3.0, 7.2), (-1.4, s * 0.8, 8.4)], R(7, 4)), 0.42, lace, 5))
        q.add(lathe([(0, 2.1), (0.7, 1.9), (0.9, 1.3), (0.6, 1.1), (0.6, 0.05)], goldlt, 14, False).aim((1.4, 0, 3.9), (1, 0, 0), (0, 0, 1)), ball((2.1, 0, 3.9), (0.6, 0.85, 0.85), lac, 9, 6))  # a crest over its middle
        q.add(ball((-1.2, 0, 8.6), (0.8, 0.9, 0.8), gold, 8, 6))
        def crack_(*paths): return Part().add(*[tube([(bow(y) + 1.5, y, z) for y, z in P], np.interp(np.linspace(0, 1, len(P)), [0, 0.5, 1], [0.28, 0.42, 0.12]), on(crk, 2.4), 4, up=(1, 0, 0), flat=0.5) for P in paths])
        A = crack_([(-2.0, 4.6), (-1.0, 2.4), (-1.6, 1.0), (-0.4, -0.6), (-1.4, -2.4), (-1.0, -4.8)], [(-1.6, 1.0), (-3.4, 0.2), (-4.6, 0.6)]); B = crack_([(2.6, 4.6), (2.0, 2.0), (3.0, 0.4), (1.2, -1.0), (2.8, -4.8)], [(-0.4, -0.6), (1.2, -1.0)], [(3.0, 0.4), (5.0, 1.4)])
        return dict(plate=q, crackA=A, crackB=B)
    return groups


def senbon():
    """One of the Senbon Seekers, 16 long, its middle where DrawSenbonNeedle has it."""
    steel = rgb(219, 228, 238, 0.95); thread = rgb(194, 54, 43, 0.15); venom = rgb(143, 209, 79)
    def groups():
        q = lathe([(-7.2, 0.3), (-6.8, 0.75), (-3.0, 0.72), (3.6, 0.92), (6.4, 0.70), (8.8, 0.04)], steel, 8); q.add(turned([(-6.9, 0.95, thread), (-6.6, 1.25), (-5.9, 1.0), (-5.6, 1.28), (-4.9, 1.0), (-4.6, 1.25), (-4.2, 0.9)], 8), ball((-7.6, 0, 0), (0.7, 0.9, 0.9), steel, 7, 5), *[lock(6.5, 0.6, thread, None, 4, 5, 0.4).aim((-7.6, 0, 0), (-1, 0.32 * s, 0.10), (0, 0, 1)) for s in (-1, 1)])
        v = lathe([(4.6, 0.95), (6.6, 0.80), (9.0, 0.06)], shine(venom, 1.0, 0.8), 8); v.add(ball((6.8, 0, 0), (3.0, 2.0, 2.0), on(venom.but(alpha=0.28, glow=True), 0.2), 9, 6)); return dict(body=q.add(v))
    return groups


def kunai():
    """A kunai of the Blade Fan (EfKunai): a leaf of steel to 13.5, a violet wrap, its ring at -11, the wrap's end loose."""
    steel = look('SteelCol', 0.95); wrap = look('OrbitCol', 0.15); dark = Mat(0.30, 0.31, 0.38, 0.8)
    def groups():
        n = 4; st = [(-1.6, 0.9, 0.9), (0.6, 3.3, 0.95), (2.4, 3.5, 0.95), (8.0, 2.0, 0.7), (13.6, 0.05, 0.05)]; q = blade([(x, -w, w, h) for x, w, h in st], steel, lighter(steel, 0.6, gloss=1.0), 0.34, 0.0); q.add(lathe([(-2.2, 1.0), (-1.7, 1.75), (-0.7, 1.75), (-0.2, 1.1)], dark, 9))
        q.add(grip(-9.2, -2.0, 1.25, wrap, darker(wrap, 0.35), 6), hoop((-11.4, 0, 0), (0, 0, 1), 2.1, 0.6, dark, 16, 6), lock(9, 1.1, wrap, darker(wrap, 0.3), 5, 7, 0.3, 0.03).aim((-9.0, 0.9, 0), (-0.9, 0.42, 0.1), (0, 0, 1)), lock(7, 0.9, wrap, darker(wrap, 0.3), 5, 6, 0.3, -0.03).aim((-9.0, 0.9, 0), (-0.7, 0.75, -0.1), (0, 0, 1)))
        return dict(body=q)
    return groups


def talisman():
    """Spirit Ward's paper charm (14 by 24), its middle at 0, facing x; read from behind too: `paper`, and a `slip` that circles it."""
    paper = Mat(1.0, 0.93, 0.78, 0.1); red = Mat(0.86, 0.20, 0.18, 0.2); gold = Mat(0.95, 0.74, 0.34, 0.8); dim = darker(paper, 0.18)
    def groups():
        out = lambda y, z: 1.5 * math.sin((z + 12) / 24 * 2.6) - 0.018 * y * y; rows, cols = R(13, 6), R(7, 4); G = [[(out(y, z), y * (1 - 0.05 * math.cos(z)), z + (0.5 * abs(math.sin(y * 1.9)) if i == rows - 1 else 0)) for y in np.linspace(-7, 7, cols)] for i, z in enumerate(np.linspace(12, -12.6, rows))]; q = surf(G, paper, 0.5, paper, False, np.array([-60.0, 0, 0]), wall=dim, walls='tblr')
        for f in (1, -1):
            x = lambda y, z: out(y, z) + (0.28 if f > 0 else -0.78); L = lambda w, *P: tube(smooth_path([(x(y * f, z), y * f, z) for y, z in P], R(3 * len(P), len(P))), w, on(red, 1.0), 5, up=(1, 0, 0), flat=0.3)
            q.add(L(0.42, (-5.6, 10.6), (5.6, 10.6)), L(0.42, (-5.6, -10.8), (5.6, -10.8)), L(0.42, (-5.6, 10.6), (-5.6, 0), (-5.6, -10.8)), L(0.42, (5.6, 10.6), (5.6, 0), (5.6, -10.8)))
            q.add(L([0.4, 1.0, 1.0, 0.7, 0.5][:1][0] * 2.0, (0, 8.6), (0.2, 2), (0, -5.6)), L(0.75, (-3.6, 6.6), (3.6, 6.9)), L(0.7, (-3.0, 3.6), (3.0, 3.8)), L(0.65, (-0.2, 1.4), (-2.0, -1.4), (-4.2, -3.0)), L(0.65, (0.2, 1.4), (2.0, -1.4), (4.2, -3.0)), hoop((x(0, -7.6), 0, -7.6), (1, 0, 0), 1.9, 0.5, on(red, 1.0), 14, 5, 0.4))
        q.add(tube([(0.4, y, 12.4) for y in (-7.8, 0, 7.8)], 0.95, Mat(0.32, 0.17, 0.11, 0.5), 7), *[ball((0.4, s * 8.2, 12.4), 1.35, gold, 9, 6) for s in (-1, 1)], tube(smooth_path([(0.4, -5.6, 13.0), (0.2, -2.2, 16.8), (0.2, 0, 18.0), (0.2, 2.2, 16.8), (0.4, 5.6, 13.0)], R(11, 5)), 0.45, red, 5), ball((0.2, 0, 18.2), (1.3, 1.5, 1.3), red, 9, 6))
        for s in (-1, 1): q.add(tube([(0.4, s * 7.4, 12), (0.6, s * 7.8, 6)], 0.32, red, 4, up=(1, 0, 0)), lathe([(0, 0.4), (1.0, 1.1), (2.6, 1.3), (3.0, 0.9)], gold, 9).aim((0.6, s * 7.8, 6.2), (0, 0, -1), (1, 0, 0)), lock(6, 0.95, red, None, 6, 5, 0.9).aim((0.6, s * 7.8, 3.4), (0, 0, -1), (1, 0, 0)))
        s_ = surf([[(0, y, z) for y in (-2.2, 0, 2.2)] for z in (4.2, 0, -4.2)], paper, 0.35, paper, False, np.array([-60.0, 0, 0]), wall=dim, walls='tblr'); s_.add(*[tube([(f * 0.3 - 0.17, 0, 3), (f * 0.3 - 0.17, 0, -3)], 0.6, on(red, 0.8), 4, up=(1, 0, 0), flat=0.3) for f in (-1.2, 1.2)])
        return dict(paper=q, slip=s_)
    return groups


# --- The dead -----------------------------------------------------------------------------------------------------------------

def soldier():
    """The bone soldier of the Phalanx and the Skeleton Guard: its hips at (0, 0, 12), its shoulders at 24, its skull round (1, 0, 29.4); a leg's halves 5.4 and 5.7, an
    arm's 6 and 6.4 from joint to joint; the Phalanx's `shield` where it holds it (`shieldB` broken) and `spear` along x from the grip, the Guard's `buckler` and `sword`."""
    b = look('OssuBone', 0.3); b2 = look('OssuBone2', 0.25); dk = look('OssuBone3', 0.2); soul = look('OssuSoulHot'); iron = look('OssuIron', 0.55); rust = look('OssuRust', 0.25); cloth_ = look('OssuCloth', 0.05); tooth = look('OssuTooth', 0.5); s1, s2 = rgb(214, 207, 186, 0.35), rgb(184, 175, 150, 0.3); rim = rgb(79, 73, 60, 0.6); shaft_ = rgb(96, 74, 52, 0.3); crk = Mat(0.10, 0.09, 0.08)
    def shield(broken):
        q = Part()
        for i in range(5):
            u = (i - 2) / 2; y = u * 9.4; x = 5.4 - u * u * 2.6; top = 25.6 - u * u * 3 - (8 if broken and i == 3 else 0); lo = 3.2 + u * u * 1.6; m = (s1, s2)[i % 2]; r = 2.35
            q.add(lathe([(-1.2, 0.8), (-0.6, 2.4), (0.8, 3.0), (2.4, 2.7), (4.0, r), ((top - lo) * 0.5, r * 0.9), (top - lo - 4, r)] + ([(top - lo - 2.4, 2.7), (top - lo - 0.8, 3.0), (top - lo + 0.6, 2.4), (top - lo + 1.2, 0.8)] if not (broken and i == 3) else [(top - lo - 1.0, r * 1.02), (top - lo, 1.2)]), m, 11).aim((x, y, lo), (0, 0, 1), (1, 0, 0)))
            if fine() and not (broken and i == 3): q.add(*[ball((x + 0.3, y + 1.15 * s, top + 0.2), (1.5, 1.3, 1.3), m, 8, 6) for s in (-1, 1)])
        for z in (8.4, 20.2):
            P = smooth_path([(3.6, -11.4, z), (6.0, -9.4, z), (8.0, -4.6, z), (8.6, 0, z), (8.0, 4.6, z), (6.0, 9.4, z), (3.6, 11.4, z)], R(17, 7)); q.add(tube(P, 1.25, iron.mix(rust, 0.35), 6, flat=1.35)); q.add(*[stud(np.array(p) + np.array([0.8, 0, 0]), (1, 0, 0), 0.75, rim, 0.6) for p in ((8.4, -4.4, z), (8.4, 4.4, z), (6.2, -9.2, z), (6.2, 9.2, z))] if fine() else [])
        sk, jw = skull(s1, None, soul, 0, 0.92, 0.085, apart=True); q.add(sk.add(jw).turn('y', 0.12).move(6.6, 0, 14.6)); return q
    def groups():
        q = ball((0, 0, 12.0), (1.9, 2.6, 1.5), b2, 10, 7)
        for s in (-1, 1):
            q.add(ball((-0.3, s * 2.4, 12.9), (1.5, 1.7, 1.9), b, 9, 6).turn('x', 0.0), tube(smooth_path([(-1.0, s * 1.0, 13.6), (-0.4, s * 3.6, 14.4), (1.3, s * 3.2, 12.4)], R(7, 4)), 0.62, b, 6))
            for k in range(4 if fine(0.4) else 3):
                z = 22.2 - 2.05 * k; o = 4.8 - 0.42 * k; q.add(tube(smooth_path([(-1.2, 0, z + 0.5), (-1.6, s * o * 0.62, z + 0.6), (0.4, s * o, z - 0.2), (2.6, s * o * 0.72, z - 1.0), (3.5, s * 0.5, z - 1.2 - 0.1 * k)], R(11, 6)), np.interp(np.linspace(0, 1, R(11, 6)), [0, 0.5, 1], [0.7, 0.62, 0.5]), b if k % 2 == 0 else b.mix(b2, 0.25), 6))
            q.add(tube(smooth_path([(2.8, s * 0.6, 23.4), (1.2, s * 3.4, 24.3), (-0.2, s * 6.0, 24.0)], R(7, 4)), 0.62, b, 6), ball((-0.2, s * 6.0, 23.9), 1.35, b, 9, 6), plate([(1.8 * s, 1.6), (3.6 * s, 2.0), (3.0 * s, -2.0), (1.9 * s, -3.0)][::-s], 0.6, b2, 0.15).turn('z', pi).move(-1.9, 2 * s * 2.7 - s * 0.0, 21.6))
        q.add(tube([(3.6, 0, 23.2), (4.0, 0, 20.0), (3.6, 0, 17.0)], [0.8, 0.75, 0.4], b, 6, up=(0, 1, 0)))
        for k in range(7): z = 13.4 + 1.75 * k; q.add(ball((-0.7 - 0.5 * math.sin(k * 0.5), 0, z), (1.05, 1.15, 0.72), b if k % 2 else b2, 8, 5), claw([(-1.4 - 0.5 * math.sin(k * 0.5), 0, z), (-3.0, 0, z - 0.6)], 0.5, b2, n=4, steps=3) if fine() else Part())
        q.add(ball((0.9, 0, 19.0), (1.55, 1.7, 1.8), shine(soul, 1.0, 0.0), 9, 7), ball((0.9, 0, 19.0), (2.7, 3.0, 3.1), on(soul.but(alpha=0.22, glow=True), 0.0), 10, 7))
        # an iron belt, rags hanging from it
        q.add(hoop((0, 0, 13.2), (0.08, 0, 1), 2.9, 0.62, iron.mix(rust, 0.4), 18, 5, 1.4, 3.7), ball((3.0, 0, 13.3), (0.6, 1.2, 1.2), rust, 9, 6))
        for s, x0 in ((1, 2.9), (-1, -2.9)):
            r, c = R(6, 4), R(7, 4); G = [[(x0 + s * (0.5 * math.sin(2.2 * i / (r - 1)) + 0.25 * math.cos(3 * j)), y * (1 + 0.10 * i / (r - 1)), 13.0 - 7.6 * i / (r - 1) + (1.5 * abs(math.sin(j * 2.4)) if i == r - 1 else 0)) for j, y in enumerate(np.linspace(-2.3, 2.3, c))] for i in range(r)]; q.add(surf(G, cloth_, 0.35, cloth_, False, np.array([0, 0, 10.0]), wall=darker(cloth_, 0.3), walls='b'))
        sk, jw = skull(b, None, soul, 0, 0.80, 0.11, apart=True); sk = sk.move(1.0, 0, 29.2); jw = jw.move(1.0, 0, 29.2); q.add(tube([(-0.9, 0, 24.6), (-0.6, 0, 26.6)], 0.95, b2, 7, up=(1, 0, 0)))
        # a dented half helm: a cap over the brow, a nose guard, a cheek plate gone
        H = [[(0.2 + 5.5 * math.cos(a) * math.sin(v), 4.75 * math.sin(a) * math.sin(v), 30.0 + 4.9 * math.cos(v) + (0.25 * math.sin(3 * a) if v > 1.3 else 0)) for a in np.arange(R(20, 9)) * tau / R(20, 9)] for v in np.linspace(0.12, 1.62, R(7, 4))]; helm = surf(H, iron, 0.5, darker(iron, 0.5), True, np.array([[0.2, 0, 30.0]] * R(7, 4)), wall=rust, walls='b'); helm.add(hoop((0.2, 0, 29.8), (0, 0, 1), 5.7, 0.55, rust.mix(iron, 0.3), 22, 5, 1.4, 4.95), tube([(5.8, 0, 30.6), (6.5, 0, 28.4), (6.4, 0, 26.6)], [0.7, 0.65, 0.4], iron, 6, up=(0, 1, 0)), claw([(-0.5, 0, 34.4), (-1.2, 0, 36.8), (-3.4, 0, 38.6)], 1.0, rust, n=6, steps=5), *[plate([(-1.4, 1.2), (-1.7, -2.6), (0.2, -4.4), (1.6, -2.0), (1.6, 1.2)], 0.5, iron, 0.12).turn('z', 1.25 * s).move(1.4, 4.75 * s, 28.8) for s in (1,)], ball((0.2, 0, 34.8), (0.9, 0.9, 0.5), rust, 7, 5))
# a ragged hood over its skull, its mouth open to the brow, and the torn collar it hangs from
        wool = cloth_.mix(Mat(0.5, 0.45, 0.6), 0.14); st, n = R(11, 6), R(22, 11); at_ = np.linspace(0, 1, 6); u = np.linspace(0, 1, st)
        P = smooth_path([(4.4, 0, 30.4), (2.6, 0, 30.7), (-0.6, 0, 30.6), (-3.6, 0, 30.0), (-6.2, 0, 28.8), (-8.4, 0, 26.6)], st); Wy, Hz = np.interp(u, at_, [4.9, 5.4, 5.7, 5.0, 3.1, 0.3]), np.interp(u, at_, [5.0, 5.7, 5.9, 5.3, 3.3, 0.3]); d = np.gradient(P, axis=0); rows = []
        for k in range(st):
            w = d[k] / np.linalg.norm(d[k]); up = np.array([-w[2], 0, w[0]]) * (-1 if w[0] < 0 else 1); rows.append([P[k] + np.array([0, Wy[k] * math.cos(a), 0]) + up * Hz[k] * math.sin(a) * (1 + 0.10 * max(0, math.sin(a)) ** 6) * (1 + 0.05 * math.sin(3 * a + 7 * u[k])) + np.array([(-2.6 * max(0, -math.sin(a)) + 0.7 * max(0, math.sin(a)) ** 2) * (1 - ss(0, 0.3, u[k])), 0, 0]) for a in np.arange(n) * tau / n])
        hd = surf(rows, wool, 0.45, darker(wool, 0.6), True, P, wall=lighter(wool, 0.2), walls='t'); c = R(17, 9)
        hd.add(surf([[((-0.4 + 0.5 * v) - (4.6 + 2.6 * v) * math.cos(b), (4.4 + 3.0 * v) * math.sin(b), 26.6 - 5.4 * v ** 1.3 - (1.5 * abs(math.sin(b * 5.3)) if v == 1 else 0)) for b in np.linspace(-1.9, 1.9, c)] for v in np.linspace(0, 1, R(5, 3))], wool.mix(cloth_, 0.4), 0.4, darker(wool, 0.5), False, np.array([0, 0, 24.0]), wall=darker(wool, 0.3), walls='blr'))
        lu = bone((-0.4, 0, 0), (5.6, 0, 0), 0.85, b, 8); ll = bone((-0.3, 0, 0), (5.8, 0, 0), 0.72, b2, 8).add(tube([(0.4, -0.95, 0), (3, -1.2, 0), (5.2, -0.7, 0)], 0.32, b2, 4, up=(0, 0, 1)) if fine() else Part(), ball((0, 0, 0.35), (1.05, 1.0, 1.05), b, 8, 6)); foot = ball((-0.4, 0, 0.8), (1.3, 0.95, 0.8), b2, 8, 5).add(*[bone((0.2, 0.55 * j, 0.7), (3.0, 1.0 * j, 0.45), 0.42, b, 5) for j in (-1, 0, 1)])
        au = bone((-0.3, 0, 0), (6.2, 0, 0), 0.78, b, 8); al = bone((-0.2, 0.35, 0), (6.3, 0.35, 0), 0.52, b, 7).add(bone((-0.2, -0.45, 0), (6.3, -0.45, 0), 0.46, b2, 6)); hand = bonehand(b, 0.92, 0.55)
        sp = tube([(-17, 0, 0), (0, 0.12, 0), (17.4, 0, 0)], [0.75, 0.95, 0.85], shaft_, 7); sp.add(grip(-3.2, 3.2, 1.0, rust, darker(rust, 0.3), 5, over=0.97), lathe([(15.4, 0.95), (15.9, 1.55), (17.6, 1.7), (18.6, 1.1)], iron, 10), blade([(17.6, -0.9, 0.9, 0.7), (19.6, -2.2, 2.2, 0.75), (21.4, -2.0, 2.0, 0.7), (25.0, -1.0, 1.0, 0.5), (28.0, -0.05, 0.05, 0.05)], b, lighter(b, 0.5), 0.3), claw([(-16.6, 0, 0), (-19.5, 0, 0)], 1.0, iron, n=6, steps=4), lock(8.5, 1.1, cloth_, None, 5, 6, 0.3, -0.05).aim((15.6, 0.8, -0.4), (-0.55, 0.3, -0.78), (0, 1, 0)), lock(6.5, 0.9, cloth_, None, 5, 5, 0.3, 0.05).aim((15.6, 0.8, -0.4), (-0.2, 0.4, -0.9), (0, 1, 0)))
        bk = plate([(4.4 * math.sin(a) * (1 + 0.10 * math.sin(3 * a)), 5.2 * math.cos(a) * (1 - 0.14 * math.cos(2 * a))) for a in -np.arange(R(16, 8)) * tau / R(16, 8)], 0.9, b2, 0.25).add(tube([(0.3, 0, 4.6), (0.9, 0.2, 0), (0.3, 0, -4.4)], [0.5, 0.95, 0.4], b, 6, up=(0, 1, 0)), hoop((-0.2, 0, 0), (1, 0, 0), 4.6, 0.55, rust.mix(iron, 0.5), 20, 5, 1.0, None), *[stud((0.2, 2.7 * math.cos(a), 2.9 * math.sin(a)), (1, 0, 0), 0.55, iron, 0.8) for a in (0.7, 2.4, 3.9, 5.5)])
        sw = grip(-1.8, 1.8, 0.95, rust, darker(rust, 0.35), 4); sw.add(bone((2.0, -2.6, 0), (2.0, 2.6, 0), 0.62, b2, 7), blade([(2.2, -1.2, 1.2, 0.8), (6, -1.4, 1.1, 0.75), (10, -1.2, 1.6, 0.65), (13.6, -0.2, 1.9, 0.45), (17.0, 2.1, 2.2, 0.05)], b, lighter(b, 0.5), 0.3), ball((-2.3, 0, 0), 1.0, b, 8, 6), *[claw([(5 + 2.4 * i, -1.2, 0), (4.4 + 2.4 * i, -2.3, 0)], 0.5, b2, n=4, steps=3) for i in range(3)])
        f = lambda *P: tube([(x, y, z) for x, y, z in P], np.interp(np.linspace(0, 1, len(P)), [0, 0.4, 1], [0.25, 0.5, 0.15]), on(crk, 3.0), 4, up=(1, 0, 0), flat=0.5)
        cA = f((6.9, -9.4, 23.0), (7.6, -8.0, 18.4), (8.0, -5.4, 16.8), (7.6, -7.4, 12.4), (7.7, -5.0, 9.6)).add(f((8.0, -5.4, 16.8), (8.1, -3.6, 18.6), (7.9, -2.4, 22.0))); cB = f((7.2, 8.6, 21.0), (8.0, 5.2, 16.0), (7.8, 6.4, 11.6), (7.5, 4.6, 6.0)).add(f((8.0, 5.2, 16.0), (7.0, 8.6, 13.0), (5.8, 10.2, 13.8)))
        return dict(body=q, skull=sk, jaw=jw, helm=helm, hood=hd, legU=lu, legL=ll, paw=foot, armU=au, armL=al, hand=hand, spear=sp, buckler=bk, sword=sw, shield=shield(False), shieldB=shield(True), crackA=cA, crackB=cB)
    return groups


def prison():
    """A rib of the Bone Prison (sizes of MsPrisonBone at full height, leaning in along x and bowed toward +y): `rib`, the gate's `post` with its skull, `mound`, the soul at its `tip`."""
    b = look('BoneCol', 0.35); b2 = darker(b, 0.32, gloss=0.25); soil = look('LSoil', 0.05); hi = look('LSoilHi', 0.05); soul = look('SpiritCol')
    def shaftb(P, r, tip):
        k = R(15, 7); c = b.but(); c.ramp = lambda x, y, z: tuple(np.array(b2.rgb) + (np.array(b.rgb) - np.array(b2.rgb)) * (0.25 + 0.75 * ss(0, 14, z))); n = 10; Q_ = smooth_path(P, k); q = tube(Q_, np.interp(np.linspace(0, 1, k), np.linspace(0, 1, len(r)), r), c, n, up=(0, 1, 0), flat=0.78)
        q.add(ball((P[0][0] - 0.2, P[0][1] - 1.3, 1.6), (4.5, 4.2, 4.6), c, 12, 8), ball((P[0][0] + 0.3, P[0][1] + 1.7, 1.2), (4.2, 3.9, 4.0), c, 12, 8))
        if fine(): q.add(*[tube(smooth_path([Q_[int(k * u)] + np.array([0.6, 2.7 * s, 0]) * v for u, v in ((0.12, 1.02), (0.3, 0.98), (0.5, 0.8))], R(6, 3)), [0.1] + [0.32] * (R(6, 3) - 2) + [0.1], on(b2, 0.6), 4, up=(1, 0, 0)) for s in (-1, 1)])
        return q
    def groups():
        rib = shaftb([(-1, 0, 0.5), (-2.4, 2.0, 17), (4.0, 4.0, 31), (15.6, 5.0, 38.6)], [4.5, 3.7, 3.4, 2.6, 0.15], True)
        post = shaftb([(-1, 0, 0.5), (-2.6, 1.6, 20), (1.0, 3.2, 34), (5.6, 4.0, 39)], [4.6, 4.0, 3.6, 3.2, 2.6], False); sk, jw = skull(b, None, soul, 0, 1.22, 0.10, apart=True); post.add(sk.add(jw).turn('y', 0.22).move(7.6, 4.0, 44.0), horn([(3.4, 7.6, 48.5), (0.4, 12.4, 52.0), (3.0, 14.6, 57.5)], 1.7, b2, b, 7, 7, 4), horn([(3.4, 0.4, 48.5), (0.4, -4.4, 52.0), (3.0, -6.6, 57.5)], 1.7, b2, b, 7, 7, 4))
        for z in (12, 24): post.add(hoop((-1.8, 1.4 if z < 20 else 2.2, z), (0.05, 0.1, 1), 4.6 - 0.02 * z, 0.75, Mat(0.36, 0.28, 0.20, 0.1), 14, 5, 1.8))
        mound = Part(); g = np.random.RandomState(4)
        for i in range(9 if fine() else 5):
            a = tau * i / (9 if fine() else 5) + 0.4 * g.rand(); r = 6.6 + 2.0 * g.rand(); mound.add(rock((r * math.cos(a) - 0.6, r * math.sin(a), 0.7), (2.6 + 1.5 * g.rand(), 2.8 + 1.4 * g.rand(), 1.7 + 1.3 * g.rand()), hi if i % 2 else soil.mix(hi, 0.35), seed=i + 3, n=14, edge=hi.mix(soil, 0.25)))
        mound.add(ball((-0.8, 0, 0), (7.6, 8.2, 2.9), soil.mix(hi, 0.2), 14, 6).warp(lambda x, y, z: (x, y, max(0.02, z))))
        tip = ball((0, 0, 0), 1.5, shine(lighter(soul, 0.45), 1.0, 1.0), 9, 6).add(ball((0, 0, 0), 3.6, on(soul.but(alpha=0.26, glow=True), 0.4), 10, 7)); return dict(rib=rib, post=post, mound=mound, tip=tip)
    return groups


def scythes():
    """The scythes thrown and circling (sizes of MsScythe, 58 long): held at 0, the haft along x, the blade curving to its left; one of each colour."""
    wood = Mat(0.32, 0.26, 0.24, 0.4); bone_ = Mat(0.60, 0.56, 0.48, 0.3)
    def one(col):
        dark = darker(col, 0.45, gloss=0.9); pale = lighter(col, 0.75, gloss=1.0); steel = col.mix(Mat(0.75, 0.76, 0.86), 0.25, gloss=0.95)
        L = 58; foot, head = -L * 0.82, L * 0.18; q = tube(smooth_path([(foot, 0, 0), (foot * 0.6, 1.2, 0), (foot * 0.15, -0.8, 0), (head + 2, 0, 0)], R(13, 6)), 1.35, wood, 8); q.add(grip(-31, -17, 1.7, bone_, darker(bone_, 0.3), 7, over=1.42), lathe([(foot - 5.5, 0.05), (foot - 2.4, 1.9), (foot, 2.3), (foot + 1.8, 1.5)], dark, 9), *[lathe([(x - 0.9, 1.5), (x - 0.4, 2.2), (x + 0.4, 2.2), (x + 0.9, 1.5)], col, 10) for x in (-14.5, -4, 5)])
        q.add(lathe([(head - 3.4, 1.6), (head - 2.4, 2.8), (head + 1.6, 3.2), (head + 3.2, 2.2), (head + 5.4, 0.05)], dark, 11), ball((head - 0.4, 0, 0), (2.0, 1.6, 3.6), shine(lighter(col, 0.35), 1.0, 0.6), 10, 7), claw([(head + 1, -1.6, 0), (head + 2.0, -6.5, 0), (head - 2.0, -11.5, 0)], 2.0, dark, n=6, steps=7))
        rb, w = L * 0.56, L * 0.17; n = R(21, 9); rows = []; cx = head - rb  # the blade, along the arc MsReaperScythe draws
        for i in range(n):
            u = i / (n - 1); a = 1.62 * u; wu = w * (1 - u) ** 0.72 * (0.82 + 0.35 * math.sin(pi * min(1, u * 1.3))) + 0.08; r = np.array([math.cos(a), math.sin(a), 0]); th = np.interp(u, [0, 0.7, 1], [1.5, 0.9, 0.08]); o, i_ = rb + wu * 0.42, rb - wu * 0.72; m_ = rb + wu * 0.12; e_ = rb - wu * 0.38; rows.append([np.array([cx, 0, z]) + r * R_ for R_, z in ((o, 0), (m_, th), (e_, th * 0.62), (i_, 0), (e_, -th * 0.62), (m_, -th))])
        G = np.array(rows); k = 6; v = G.reshape(-1, 3); f, m = [], []
        for i in range(n - 1):
            for j in range(k): f.append((i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j)); m.append((dark, steel, pale, pale, steel, dark)[j])
        f += [tuple(range(k)), tuple((n - 1) * k + j for j in range(k))[::-1]]; m += [dark, pale]; bl = Part(v, [t for t in f], None); bl.f, bl.m = f, m; mid = G.mean(1); orient(bl, lambda c: c - mid[int(np.argmin(((mid - c) ** 2).sum(1)))]); q.add(bl)
        e = np.array([np.array([cx, 0, 0]) + np.array([math.cos(1.62 * u), math.sin(1.62 * u), 0]) * (rb - (w * (1 - u) ** 0.72 * (0.82 + 0.35 * math.sin(pi * min(1, u * 1.3)))) * 0.72) for u in np.linspace(0.04, 0.97, R(17, 7))]); q.add(tube(e, 0.34, shine(lighter(col, 0.7), 1.0, 0.8), 4))
        if fine(): q.add(*[tube(smooth_path([np.array([cx + math.cos(a) * (rb + 1.2), math.sin(a) * (rb + 1.2), z * 1.45]) for a in np.linspace(a0, a0 + 0.26, 4)], 5), [0.1, 0.42, 0.5, 0.42, 0.1], shine(lighter(col, 0.4), 1.0, 1.0), 4, flat=0.5) for a0 in (0.2, 0.55, 0.88) for z in (-1, 1)])
        return q
    groups = lambda: dict(dusk=one(look('DuskCol', 0.9)), dawn=one(look('DawnCol', 0.9)), gold=one(Mat(1.0, 0.80, 0.30, 0.9))); return groups


# --- The rest -----------------------------------------------------------------------------------------------------------------

def spectral():
    """A spectral sword of the Runic Array, 30 long (DrawSpectralSword), its hilt behind 0: pale steel, a gold guard, a violet ghost round the blade."""
    pale = look('ArcPale', 0.9); violet = Mat(0.72, 0.55, 1.0, 0.6); gold = Mat(1.0, 0.85, 0.45, 0.85)
    def groups():
        q = blade(taper(20.6, 2.5, 5.0, 7, -3.8, 0.85, waist=0.10), pale, Mat(1, 1, 1, 1.0), 0.32, 0.22, violet.mix(pale, 0.35)); q.add(guard(-4.2, 5.8, 0.95, gold, sweep=1.6, gemm=None), ball((-4.2, 0, 0), (1.5, 1.5, 1.6), gold, 9, 6), ball((-4.2, 0, 0), (0.9, 0.9, 1.95), shine(violet, 1.0, 0.8), 8, 6), grip(-10.6, -5.2, 0.85, Mat(0.30, 0.20, 0.50, 0.2), Mat(0.18, 0.12, 0.32, 0.2), 6), ball((-11.6, 0, 0), (1.4, 1.35, 1.35), gold, 9, 6), claw([(-12.6, 0, 0), (-14.6, 0, 0)], 0.7, gold, n=6, steps=3))
        if fine(): q.add(*[tube([(x, 0, z * 0.95), (x + 1.4, 0, z * 0.92)], [0.45, 0.1], shine(violet, 1.0, 0.8), 4, up=(0, 1, 0)) for x in (0, 3.4, 6.8) for z in (-1, 1)])
        q.add(blade(taper(23.4, 4.0, 6.4, 6, -4.6, 1.5, waist=0.06), on(violet.but(alpha=0.22, glow=True), -0.6), None, 0.35) if False else tube([(-4.6, 0, 0), (0, 0, 0), (9, 0, 0), (19.4, 0, 0)], [2.6, 3.9, 3.1, 0.1], on(violet.but(alpha=0.22, glow=True), -0.4), 8, flat=0.42)); return dict(body=q)
    return groups


def lantern():
    """The Soul Lantern, its middle at 0 (MsLantern): an iron `cage` hung from a ring, the soul's `flame` rooted at (0, 0, -7)."""
    iron = look('LanternIron', 0.8); lt = lighter(iron, 0.3, gloss=0.9); dk = darker(iron, 0.45, gloss=0.6); teal = look('LanternTeal'); hot = Mat(0.9, 1.0, 0.98)
    def groups():
        n = 6; hexa = lambda r, z, t=0.0: np.array([(r * math.cos(tau * k / n + t), r * math.sin(tau * k / n + t), z) for k in range(n)]); H = lambda prof, m: solid_out(skin([hexa(r, z) for z, r in prof], m)).bevel(0.35, 1) if fine() else solid_out(skin([hexa(r, z) for z, r in prof], m))
        q = H([(-15.4, 5.0), (-14.4, 9.0), (-12.8, 12.6), (-10.4, 12.6), (-9.4, 10.6)], iron); q.add(H([(10.2, 11.0), (11.0, 14.2), (12.6, 14.2), (14.4, 10.4), (17.8, 6.4), (19.4, 5.2), (20.6, 5.4), (21.6, 3.2), (22.6, 1.0)], iron))
        for k in range(n):
            a = tau * k / n; d = np.array([math.cos(a), math.sin(a), 0]); s = np.array([-math.sin(a), math.cos(a), 0]); q.add(tube(smooth_path([d * 10.9 + (0, 0, -10), d * 11.6 + (0, 0, 0), d * 11.2 + (0, 0, 11)], R(7, 3)), 0.85, lt, 6, up=tuple(s)), claw([d * 13.6 + (0, 0, 12.0), d * 16.4 + (0, 0, 12.6), d * 17.6 + (0, 0, 15.6)], 1.15, dk, n=6, steps=6), ball(d * 12.6 + (0, 0, -11.6), 1.2, lt, 7, 5))
            if fine(): q.add(ball(d * 11.5 + (0, 0, 0.4), (1.35, 1.35, 1.0), dk, 7, 5)); b = a + pi / 6; e = np.array([math.cos(b), math.sin(b), 0]); w = np.array([-math.sin(b), math.cos(b), 0]); q.add(tube(smooth_path([e * 10.0 + w * 4.2 + (0, 0, 9.2), e * 10.2 + (0, 0, 5.4), e * 10.0 - w * 4.2 + (0, 0, 9.2)], R(7, 4)), 0.42, lt, 5, up=tuple(e)), tube(smooth_path([e * 10.0 + w * 4.2 + (0, 0, -8.4), e * 10.2 + (0, 0, -5.2), e * 10.0 - w * 4.2 + (0, 0, -8.4)], R(7, 4)), 0.42, lt, 5, up=tuple(e)))
        q.add(lathe([(0, 2.4), (2.0, 1.6), (4.6, 0.7), (6.0, 0.05)], dk, 9).aim((0, 0, -15.2), (0, 0, -1), (1, 0, 0)), hoop((0, 0, 26.0), (1, 0, 0), 3.3, 0.8, lt, 16, 6), lathe([(0, 1.5), (1.0, 1.9), (2.0, 1.2)], dk, 9).aim((0, 0, 21.8), (0, 0, 1), (1, 0, 0)), ball((0, 0, -9.2), (5.0, 5.0, 1.2), dk, 12, 5))
        glass = Part()
        for k in range(n if fine(0.4) else 0): a, b = tau * k / n, tau * (k + 1) / n; glass.add(Part([(9.6 * math.cos(a), 9.6 * math.sin(a), -9.4), (9.6 * math.cos(b), 9.6 * math.sin(b), -9.4), (9.9 * math.cos(b), 9.9 * math.sin(b), 10.4), (9.9 * math.cos(a), 9.9 * math.sin(a), 10.4)], [(0, 1, 2, 3)], on(teal.but(alpha=0.13, glow=True), -0.5)))
        q.add(glass); f = flame((0, 0, -7.4), 19, 5.6, shine(teal, 0.85, 0.0), shine(hot, 1.0, 1.4), (0, 0), 9, 3, 4); f.add(ball((0, 0, -3.4), (3.4, 3.4, 3.6), shine(hot, 1.0, 1.0), 10, 7), ball((0, 0, -0.4), (8.4, 8.4, 9.2), on(teal.but(alpha=0.16, glow=True), -0.4), 13, 9))
        for s in (-1, 1): f.add(ball((3.0, 1.5 * s, -2.6), (0.6, 0.8, 1.2), on(Mat(0.03, 0.22, 0.22, glow=True), 2.4), 7, 5))
        return dict(cage=q, flame=f)
    return groups


W = lambda g: (lambda out, name: write_model(out, name, g, free=PIECES))
SPIRITS = dict(SpiritDragon=W(dragon()), SpiritAvatar=W(avatar()), OniMask=W(oni()), ForbiddenBeast=W(beast()), ShadowGong=W(gong()), PaperCrane=W(crane()), BambooStalk=W(bamboo()), CerePlate=W(plates()), SenbonNeedle=W(senbon()),
    Kunai=W(kunai()), Talisman=W(talisman()), BoneSoldier=W(soldier()), PrisonRib=W(prison()), Scythes=W(scythes()), SpectralBlade=W(spectral()), SoulLantern=W(lantern()))

if __name__ == '__main__': main(SPIRITS)

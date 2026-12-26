"""The familiars that come from weapons, passives and cards, in Blender: the Arcanist's shards, blades, glyphs and book, the storm cloud, the orbs, the
sprites and wisps, the bile, the little eclipse and the wailing spirits. `Tools/Blender/build.sh familiars [Nimbus Grimoire ...]` writes
Assets/Resources/Models/<Name>.bytes; posed by Game/Views/Models/AbilityFamiliars.cs. Sizes are the looks' own, so reach and tells stay. Each floats: a
group is modelled round its own middle or from its joint, and the pose says how high. Those that come many at once are kept under 1000 triangles."""
from ability_kit import *
from weapon_kit import blade, grip, facet

WHITE_ = Mat(1, 1, 1, 0.6); UP = (0, 0, 1); X_ = (1, 0, 0)


def fade(q, a, b, at):
    """Its faces' colours from `a` to `b` by `at(x, y, z)`, 0 to 1, a corner at a time."""
    m = a.but(); p, r = np.array(a.rgb), np.array(b.rgb); m.ramp = lambda x, y, z: tuple(p + (r - p) * min(1.0, max(0.0, at(x, y, z)))); return q.paint(lambda c, w: m)


def crystal(a, b, r, cols, seed=1, n=6, waist=0.10, flat=1.0, off=0.0):
    """A long cut stone from -a to b along x, its facets in turn from `cols` (the ones behind its waist darker)."""
    g = np.random.RandomState(seed); t = np.arange(n) * tau / n + off; k = 1 + 0.16 * (g.rand(n) - 0.5); o = lambda x, w, j: np.stack([x + j * (g.rand(n) - 0.5), w * r * k * np.cos(t), flat * w * r * k * np.sin(t)], 1)
    q = skin([o(-a, 0.03, 0), o(-a * 0.30, 0.92, a * 0.12), o(b * waist, 1.0, b * 0.06), o(b * 0.52, 0.74, b * 0.10), o(b, 0.02, 0)], cols[0]); dk = [darker(c, 0.34) for c in cols]
    q.m = [(dk if i < n + 1 else cols)[((i % n) * 2 + i // n) % len(cols)] for i in range(len(q.f))]; return q


def upright(st, m, n=13, steps=9):
    """A body standing on its end, through (z, how far ahead its middle is, half its depth, half its width)."""
    st = np.array(st, float); k = R(steps, 5); u = np.linspace(0, 1, k); f = [curve(np.linspace(0, 1, len(st)), st[:, j]) for j in range(4)]; return loft([(f[0](v), f[1](v), max(0.03, f[2](v)), max(0.03, f[3](v))) for v in u], m, n)


# --- The Arcanist's ---------------------------------------------------------------------------------------------------------------

def shard():
    """An Orbit Shard, its point 14 ahead of 0 and its tail 12 behind (MsShard): a cut amethyst held in a gold collar, three splinters swept back from it; `vein`: the light along its edges; `chip`: one of the bits that trail it."""
    lite, deep, pale, gold = look('ArcLite', 0.95), look('ArcDeep', 0.95), look('ArcPale', 1.0), look('ArcGold', 0.95); mid = deep.mix(lite, 0.45); cols = [mid, lite.mix(pale, 0.35), deep.mix(lite, 0.15), lite, deep, mid.mix(pale, 0.25)]
    def groups():
        q = crystal(12, 14, 5.0, cols, 3, 6, 0.10, 0.94); r = lambda k, x: [(x, 5.0 * k * math.cos(a), 5.0 * 0.94 * k * math.sin(a)) for a in ang(6)]
        q.add(skin([np.array(r(0.90, -4.4)), np.array(r(1.13, -3.6)), np.array(r(1.16, -1.6)), np.array(r(0.98, -0.8))], gold, False, False), *[claw([(-1.4, 5.5 * math.cos(a), 5.2 * math.sin(a)), (1.6, 5.8 * math.cos(a), 5.5 * math.sin(a)), (4.6, 4.5 * math.cos(a), 4.3 * math.sin(a))], 0.85, on(gold, 0.6), n=5, steps=4) for a in ang(3)])
        for a in ang(3) + pi / 3: d = np.array([0, math.cos(a), math.sin(a)]); q.add(crystal(1.5, 8.2, 1.7, [deep, mid, lite], 5, 4 if far() else 5).aim(d * 4.1 + (-3.4, 0, 0), d * 0.52 + np.array([-0.86, 0, 0]), X_))
        v = Part().add(*[tube([(-0.4, 5.05 * math.cos(a), 4.75 * math.sin(a)), (7.2, 3.75 * math.cos(a), 3.5 * math.sin(a)), (13.9, 0.1 * math.cos(a), 0.1 * math.sin(a))], [0.12, 0.40, 0.14], shine(pale, 1.0, 1.0), 4, up=(0, -math.sin(a), math.cos(a))) for a in ang(3) + pi / 3])
        return dict(body=q, vein=v, chip=crystal(1.6, 2.6, 1.25, [lite, mid, deep], 9, 4))
    return groups


def dancer():
    """A Dancing Blade as DrawBladeShape has it, its point 24 ahead of 0 and its pommel 17 behind: a leaf blade with runes down its fuller, a winged gold guard, a moon for a pommel; `runes`: their light; `ribbon`: a silk tail 15 long along x."""
    pale, violet, gold, ink = look('ArcPale', 1.0), look('ArcViolet', 0.6), look('ArcGold', 0.95), look('ArcInk', 0.5); goldd = darker(gold, 0.42); steel = pale.mix(violet, 0.28, gloss=1.0); silk = look('ArcViolet', 0.15)
    def groups():
        st = [(-5.2, -2.5, 2.5, 1.25), (-1.5, -2.35, 2.35, 1.25), (4, -2.9, 2.9, 1.15), (10, -3.7, 3.7, 1.0), (15, -3.3, 3.3, 0.85), (20, -1.8, 1.8, 0.55), (24.2, -0.05, 0.05, 0.05)]; st = st if fine() else [st[i] for i in (0, 2, 3, 5, 6)]
        q = blade(st, steel, Mat(1, 1, 1, 1.0), 0.30, 0.30, darker(violet, 0.62, gloss=0.4))
        for s in (-1, 1):  # its guard: a wing to each side, three feathers in the finest
            q.add(tube(smooth_path([(-6.2, 0, 0), (-6.6, s * 3.2, 0), (-5.2, s * 6.2, 0), (-2.4, s * 8.4, 0)], R(5, 4)), np.interp(np.linspace(0, 1, R(5, 4)), [0, 0.6, 1], [1.7, 1.35, 0.12]), gold, 5, up=UP, flat=0.8))
            if best(): q.add(*[claw([(-6.8, s * y, 0), (-7.8 - 0.3 * i, s * (y + 1.4), 0), (-7.4, s * (y + 3.4), 0)], 0.85, goldd, n=4, steps=3) for i, y in enumerate((1.6, 3.4))])
        q.add(ball((-6.0, 0, 0), (2.3, 2.1, 1.9), gold, 7, 5), *[lathe([(0, 1.45), (0.5, 1.15), (0.8, 0.1)], shine(violet, 1.0, 0.8), 7, False, True).aim((-6.0, 0, 1.55), UP, X_)])
        q.add(grip(-14.0, -7.6, 1.15, ink, violet.mix(ink, 0.45), 3, n=6), tube([(-14.4 - 3.1 * math.sin(a), 3.0 * math.cos(a), 0) for a in np.linspace(-0.35, pi + 0.35, R(7, 5))], np.interp(np.linspace(0, 1, R(7, 5)), [0, 0.5, 1], [0.12, 1.1, 0.12]), gold, 4, up=UP), ball((-14.8, 0, 0), 1.35, shine(violet, 1.0, 0.4), 6, 4))
        marks = [[(0, -0.6), (1.5, 0.6), (3.0, -0.6)], [(4.4, 0.7), (4.4, -0.7), (6.6, 0.0), (4.4, 0.7)], [(8.4, -0.8), (9.6, 0.8), (10.4, -0.8)], [(12.0, 0.6), (13.6, 0.0), (12.0, -0.6)], [(-3.0, 0.5), (-1.6, -0.5)]]; r = Part()
        for m in marks if best() else marks[:3] if fine() else [[(-2, 0), (13, 0)]]:
            r.add(tube([(x, y, np.interp(x, [-3, 14], [0.95, 0.72])) for x, y in m], 0.34 if fine() else 0.55, shine(lighter(violet, 0.35), 1.0, 1.0), 4))
        n = R(7, 4); u = np.linspace(0, 1, n); w = np.interp(u, [0, 0.12, 0.7, 1], [0.35, 1.25, 1.1, 0.25]); rb = tube([(15 * v, 0, 0) for v in u], w, silk, 4, up=(0, 1, 0), flat=0.22); fade(rb, silk, darker(silk, 0.35), lambda x, y, z: x / 15)
        return dict(body=q, runes=r, ribbon=rb)
    return groups


RUNES = [[0, -1, 0, 1, 0, -1, .7, -.4, 0, -.1, .7, -.4], [-.5, -1, -.5, 1, -.5, -.15, .6, -1, -.5, -.15, .6, 1], [0, -1, -.7, 0, -.7, 0, 0, 1, 0, 1, .7, 0, .7, 0, 0, -1, 0, -.5, 0, .5],
    [-.7, -1, .7, 1, .7, -1, -.7, 1, -.7, 0, .7, 0], [-.6, 1, -.6, -1, -.6, -1, .6, -.35, .6, -.35, -.6, .3, -.6, .3, .6, 1]]  # (GlyphRunes, GlyphStylusLook.cs)


def glyph():
    """A glyph as you see it, x to the right, y up, z toward you, 8 its size (GlyphS): Harm's `harm` tablet, a dark diamond in a gold frame, in `harmRing`, four hooked blades; Mend's `mend`, a round jade stone,
    in `mendRing`, a wreath of leaves; the five runes on either: `harm0`..`mend4`."""
    s = 8.0; gold, jade, ink = look('GlyphHarmColor', 0.95), look('GlyphMendColor', 0.75), look('ArcInk', 0.7); ember = look('GlyEmber'); deep = jade.mix(Mat(0.02, 0.13, 0.11), 0.86, gloss=0.25); leaf_ = jade.mix(Mat(0.05, 0.36, 0.26), 0.45, gloss=0.4)
    stone = Mat(0.075, 0.045, 0.10, 0.15)
    def tablet(ring, h, rim, body):
        """A slab of the outline `ring(k)`: a raised frame and the stone sunk in it, both faces."""
        o = lambda k, z: np.array([(x, y, z) for x, y in ring(k)]); q = skin([o(0.80, -h * 0.55), o(0.86, -h), o(0.98, -h), o(1.08, -h * 0.4), o(1.08, h * 0.4), o(0.98, h), o(0.86, h), o(0.80, h * 0.55)], rim); n = len(ring(1)); q.m[-1] = q.m[-2] = body
        return q
    def rune(k, base, hot):
        q = Part(); r = RUNES[k]
        for i in range(0, len(r), 4):
            a, b = np.array([r[i] * 0.55 * s, -r[i + 1] * 0.75 * s, 0]), np.array([r[i + 2] * 0.55 * s, -r[i + 3] * 0.75 * s, 0]); d = unit(b - a) * 0.5
            if not far(): q.add(tube([a - d, b + d], 1.0, shine(base, 1.0, 0.6), 5, up=UP, flat=0.45))
            q.add(tube([a - d * 0.4 + (0, 0, 0.28), b + d * 0.4 + (0, 0, 0.28)], 0.52, shine(hot, 1.0, 1.6), 4, up=UP, flat=0.7))
        return q.move(0, 0, 1.75)
    def groups():
        dia = lambda k: [(9.5 * k * c, 9.5 * k * v) for c, v in ((1, 0), (0.56, 0.56), (0, 1), (-0.56, 0.56), (-1, 0), (-0.56, -0.56), (0, -1), (0.56, -0.56))]; rnd_ = lambda k: [(8.3 * k * math.cos(a), 8.3 * k * math.sin(a)) for a in ang(R(14, 9))]
        h = tablet(dia, 2.0, gold, stone); m = tablet(rnd_, 1.9, jade, deep); hr, mr = Part(), Part()
        if fine(): h.add(*[facet(-0.4, 2.8, 1.35, gold, None, 4, 0.9, 0.2, (10.0 * math.cos(a), 10.0 * math.sin(a), 0), (math.cos(a), math.sin(a), 0)) for a in ang(4)]); m.add(*[ball((8.9 * math.cos(a), 8.9 * math.sin(a), 0), 1.15, lighter(jade, 0.5, gloss=1.0), 6, 4) for a in ang(4) + pi / 4])
        for a in ang(4):  # a hooked blade: from the ring out to its point, leaning the way it turns
            c, k = R(8, 4), []
            for v in np.linspace(0, 1, c): b = a + 1.30 * v; r = 12.0 + 4.8 * v ** 2.0; w = 1.6 * math.sin(pi * min(1, 0.12 + 0.88 * v)) ** 0.7 * (1 - 0.35 * v) + 0.08; d, t = np.array([math.cos(b), math.sin(b), 0]), 0.75 * (1 - 0.7 * v); k.append(np.array([d * (r + w), d * r + (0, 0, t), d * (r - w), d * r - (0, 0, t)]))
            z = solid_out(skin(k, gold)); z.m = [(gold, lighter(gold, 0.35), lighter(gold, 0.35), gold)[i % 4] if i < 4 * (c - 1) else gold for i in range(len(z.f))]; hr.add(z); d = np.array([math.cos(a - 0.12), math.sin(a - 0.12), 0]); hr.add(ball(d * 12.2, 1.1, shine(ember, 1.0, 0.4), 6, 4))
        mr.add(hoop((0, 0, 0), UP, 12.2, 0.55, jade, 20, 4))
        for i, a in enumerate(ang(8 if fine() else 4) + pi / 8):  # its leaves, in pairs along the stem
            d = np.array([math.cos(a), math.sin(a), 0]); t = np.array([-math.sin(a), math.cos(a), 0]); o = 1 if i % 2 else -0.55; f = unit(t * 0.92 + d * 0.55 * o); g = lathe([(0, 0.15), (1.5, 1.45), (3.0, 1.5), (5.4, 0.05)], leaf_ if i % 2 else jade, 5).warp(lambda x, y, z: (x, y, z * 0.36)); mr.add(g.aim(d * 12.2, f, UP))
        out = dict(harm=h, harmRing=hr, mend=m, mendRing=mr)
        for k in range(5): out['harm%d' % k] = rune(k, gold.mix(ember, 0.5), look('GlyHarmHot')); out['mend%d' % k] = rune(k, jade, look('GlyMendHot'))
        return out
    return groups


def tome():
    """The Rift Grimoire lying open (MsTome): x up its page, y across, z out of it, 0 at its spine. `book`; `ink`: what glows on it; `leaf`: a page from the spine along x, 12.4 wide, it curls by its weight; `ribbon`: 11 long along x."""
    cover, trim, page, gold, ink = look('TomeCover', 0.35), look('TomeEdge', 0.5), look('TomePage', 0.05).mix(Mat(0.58, 0.47, 0.32), 0.34), look('ArcGold', 0.95), look('ArcDeep', 0.2); goldd = darker(gold, 0.4); edge = page.mix(Mat(0.55, 0.42, 0.25), 0.35); glow = Mat(0.62, 0.45, 1.0); H = 11.6
    top = lambda d: float(np.interp(d, [0, 0.7, 1.8, 3.6, 6.5, 10, 13.0], [0.1, 1.4, 2.6, 3.3, 3.35, 2.8, 2.1])); low = lambda d: -1.5 + 0.10 * d
    def groups():
        q, g = Part(), Part(); D = 13.0 * np.linspace(0, 1, R(9, 5)) ** 1.25
        for s in (-1, 1):
            q.add(orient_out(skin([np.array([(x * 0.985 if i in (0, 3) else x, s * d, low(d) - z - 0.0) for i, (x, z) in enumerate(((-H - 0.9, 1.0), (-H - 0.9, 0.0), (H + 0.9, 0.0), (H + 0.9, 1.0)))]) for d in (0.6, 5, 10, 14.6)], cover), (0, s * 7.5, -1.5)))
            q.add(tube([(-H - 0.9, s * 1.0, low(1) - 0.4), (-H - 0.9, s * 14.6, low(14.6) - 0.4), (H + 0.9, s * 14.6, low(14.6) - 0.4), (H + 0.9, s * 1.0, low(1) - 0.4)], 0.55, trim, 5, up=UP))
            b = [[(x, s * d, top(d) - (0.25 if abs(x) > H - 0.9 else 0)) for d in D] for x in (np.linspace(-H + 0.4, H - 0.4, 4) if fine() else (-H + 0.4, H - 0.4))]; q.add(surf(b, page, 0.9, page, False, (0, s * 6, -9), walls=''))
            k = R(4, 1) if fine() else 1  # the leaves' edges, foot, head and side, in layers
            for j in range(k):
                z = lambda d, v: low(d) + 0.05 + (top(d) - low(d) - 0.05) * v; v0, v1 = j / k, (j + 1) / k; m = edge if j % 2 == 0 else page.mix(edge, 0.25); o = 0.35 * (j % 2) * fine()
                for e in (-1, 1): q.add(orient(Part([(e * (H - 0.4 + o), s * d, z(d, v)) for v in (v0, v1) for d in D], [(i, i + 1, i + 1 + len(D), i + len(D)) for i in range(len(D) - 1)], m), lambda c, e=e: (e, 0, 0)))
                q.add(orient(Part([(x, s * (13.0 + o), z(13.0, v)) for v in (v0, v1) for x in (-H + 0.4, H - 0.4)], [(0, 1, 3, 2)], m), lambda c: (0, s, 0)))
            for e in (-1, 1):  # gold at the corners, and its two clasps
                q.add(orient_out(Part([(e * (H + 1.5), s * 15.3, low(15) + 0.5), (e * (H - 3.0), s * 15.3, low(15) + 0.5), (e * (H + 1.5), s * 10.8, low(11) + 0.5), (e * (H + 1.5), s * 15.3, low(15) - 1.5), (e * (H - 3.0), s * 15.3, low(15) - 1.5), (e * (H + 1.5), s * 10.8, low(11) - 1.5)], [(0, 1, 2), (3, 4, 5), (0, 1, 4, 3), (1, 2, 5, 4), (2, 0, 3, 5)], gold), (e * H, s * 13.8, low(13.8) - 0.5)))
                if fine(): q.add(ball((e * (H - 0.1), s * 14.0, low(14) + 0.6), 0.6, on(gold, 0.6), 7, 4), box((e * 5.0, s * 15.3, low(15) - 0.2), (1.2, 0.9, 0.75), goldd, 0.2))
            for i in range(5 if fine() else 3):  # its writing
                x = 7.4 - (3.2 if fine() else 5.2) * i; a, b_ = 2.6, (11.2, 10.4, 11.0, 9.6, 6.4)[i]
                if s > 0 and i in (1, 2, 3) and fine(): continue
                q.add(tube([(x, s * d, top(d) + 0.10) for d in np.linspace(a, b_, R(5, 3))], 0.46, on(darker(ink, 0.25), 0.8), 4, up=UP, flat=0.5))
        q.add(tube([(-H - 1.3, 0, -1.9), (H + 1.3, 0, -1.9)], 1.5, cover, 8, up=UP), *[tube([(x, 1.7 * math.cos(a), -1.9 + 1.7 * math.sin(a)) for a in ang(R(9, 6))], 0.42, gold, 4, closed=True, up=X_) for x in (-H - 0.9, -4.5, 4.5, H + 0.9)])
        sg = lambda pts, r=0.34: tube([(x, d, top(d) + 0.16) for x, d in pts], r, shine(glow, 1.0, 1.4), 4, up=UP, flat=0.6); c = (0.2, 6.9)
        g.add(tube([(c[0] + 3.7 * math.cos(a), c[1] + 3.7 * math.sin(a), top(c[1] + 3.7 * math.sin(a)) + 0.16) for a in ang(R(16, 8))], 0.34, shine(glow, 1.0, 1.4), 4, closed=True, up=UP, flat=0.6))
        for j in range(3): a, b_ = tau * j / 3, tau * (j + 1) / 3; g.add(sg([(c[0] + 3.6 * (math.cos(a) * (1 - v) + math.cos(b_) * v), c[1] + 3.6 * (math.sin(a) * (1 - v) + math.sin(b_) * v)) for v in np.linspace(0, 1, R(4, 2))]))
        g.add(ball((c[0], c[1], top(c[1]) + 0.2), (1.0, 1.0, 0.5), shine(glow, 1.0, 1.6), 8, 4))
        if fine(): g.add(sg([(8.6, -2.6), (6.4, -2.6)], 0.5), sg([(8.6, -4.2), (6.4, -4.2)], 0.5), sg([(8.6, -2.6), (6.4, -4.2)], 0.4))
        n = R(7, 4); f = surf([[(12.4 * v, y, 0) for v in np.linspace(0, 1, n)] for y in (-H + 0.7, H - 0.7)], page, 0.14, page, False, (6, 0, -30), walls=''); f.add(*[tube([(2.4, y, z), (12.0 - 1.6 * (i % 2), y, z)], 0.42, on(darker(ink, 0.25), 0.6), 4, up=UP, flat=0.4) for i, y in enumerate((-6.4, -2.1, 2.1, 6.4)) for z in (0.12, -0.26)] if fine() else [])
        u = np.linspace(0, 1, R(7, 4)); rb = tube([(11 * v, 0, 0) for v in u], np.interp(u, [0, 0.8, 1], [1.0, 1.15, 1.5]), look('ArcGold', 0.4), 6, up=(0, 1, 0), flat=0.24)
        return dict(book=q, ink=g, leaf=(f, lambda x, y, z: min(1.0, max(0.0, x / 12.4))), ribbon=rb)
    return groups


# --- Weather and light ------------------------------------------------------------------------------------------------------------

def nimbus():
    """The storm cloud, its middle at 0, x toward you, about 34 to each side (MsNimbus). `cloud` with its brows and mouth, `eyes` (x up its face, z out of it: a blink is a squeeze along x), `puff` (one of those round it), `crown` (the heap on top),
    `bolt` (it hangs from 0), `drop` (three streaks of rain), `splash` (one landing)."""
    belly, mid, top_, edge, eye, rain = look('CloudBelly', 0.05), look('CloudMid', 0.05), look('CloudTop', 0.05), look('CloudEdge', 0.08), look('CloudEye'), look('RainColor'); bolt_ = look('StormWhite')
    def shaded(z0=-10.0, z1=24.0):
        m = mid.but(); K = [-1e9, z0, z0 + 0.30 * (z1 - z0), z0 + 0.62 * (z1 - z0), z1, 1e9]; C = np.array([belly.rgb, belly.rgb, mid.mix(belly, 0.45).rgb, mid.rgb, top_.mix(mid, 0.12).rgb, top_.mix(mid, 0.12).rgb]); m.ramp = lambda x, y, z: tuple(np.interp(z, K, C[:, j]) for j in range(3)); return m
    def heap(balls, m, voxel, ratio):
        """Balls grown into one another."""
        f = lambda v: v / Q.k; q = Part().add(*[ball(p[:3], p[3] if len(p) == 4 else p[3:], m, f(14), f(9)) for p in balls]); return q.mod(('REMESH', dict(mode='VOXEL', voxel_size=voxel)), ('SMOOTH', dict(factor=0.5, iterations=2)), ('DECIMATE', dict(ratio=ratio * Q.k ** 1.5)))
    def groups():
        g = np.random.RandomState(8); m = shaded(); B = [(0, 0, 2, 20, 25, 13), (13.5, 0, 3, 13.5, 18, 13), (-4, 0, 11, 17, 20, 13), (10, 15, 0, 11, 11, 10), (10, -15, 0, 11, 11, 10), (-10, 14, 1, 12, 12, 10), (-10, -14, 1, 12, 12, 10), (0, 23, -1, 9), (1, -23, -1, 9)]
        for i in range(15): a = i * 2.4 + 0.5; e = -0.35 + 1.0 * (i / 15); d = np.array([math.cos(a) * math.cos(e) * 21, math.sin(a) * math.cos(e) * 25, 5 + 15 * math.sin(e)]); B.append((*d, 5.2 + 2.6 * g.rand())) if not (d[0] > 9 and abs(d[1]) < 17 and d[2] < 16) else None
        q = heap(B, m, 1.25, 0.105); T = q.tree(); at = lambda y, z, o=0.0: touch(T, (90, y, z + 34), (0, y, z - 6))[0] + unit((0.9, 0, 0.42)) * o
        for s in (-1, 1): q.add(heap([(*(at(s * y, z) + (r_, 0, 0)), r) for y, z, r, r_ in ((2.7, 1.6, 1.9, 0.5), (5.3, 3.4, 2.4, 0.7), (8.3, 5.4, 2.5, 0.6), (11.2, 6.6, 1.8, 0.2))], mid.mix(belly, 0.35), 0.55, 0.08)) if fine() else q.add(tube([at(s * y, z, 0.6) for y, z in ((2.4, 1.6), (7.0, 4.6), (11.4, 6.8))], [1.3, 2.2, 1.0], mid.mix(belly, 0.35), 5, up=X_))
        q.add(tube([at(y, -8.8 - 0.07 * y * y, 0.25) for y in np.linspace(-4.4, 4.4, R(8, 4))], np.interp(np.linspace(0, 1, R(8, 4)), [0, 0.3, 0.7, 1], [0.25, 0.75, 0.75, 0.25]), on(belly.mix(Mat(0, 0, 0), 0.45), 1.6), 5, up=X_))
        e = Part(); fr = lambda q_: (0.88 * (q_[2] - 10.4) - 0.47 * (q_[0] - 25.6), q_[1], 0.88 * (q_[0] - 25.6) + 0.47 * (q_[2] - 10.4))  # (into the frame the pose hangs them in)
        for s in (-1, 1): o = np.array(fr(at(s * 6.4, -3.4))); e.add(ball(o + (0, 0, -0.5), (3.9, 3.4, 1.5), on(belly.mix(Mat(0, 0, 0), 0.6), 1.2), 12, 7), ball(o + (-0.3, -0.1 * s, 0.45), (2.9, 2.4, 1.3), shine(eye, 1.0, 2.2), 11, 6), *([ball(o + (1.0, -0.8, 1.5), (0.8, 0.7, 0.5), shine(WHITE_, 1.0, 3.0), 6, 4)] if fine() else []))
        pf = heap([(0, 0, 0, 9), (4, 6, -1, 6.4), (-3, -7, 0, 6.6), (3, -3, 4, 6.0), (-2, 5, 4, 5.6), (7, 0, -2, 5.0)], shaded(-10, 13), 1.0, 0.09)
        cr = heap([(0, 0, 0, 14, 15, 9), (7, 5, 5, 8), (-5, 7, 6, 8), (-6, -6, 6, 8.4), (6, -7, 4, 7.4), (0, 0, 9, 7.6), (12, -1, 0, 6), (-2, 13, 0, 6), (-3, -14, 0, 6)], shaded(-20, 13), 1.05, 0.09)
        b = tube([(0, 0, 0), (1, 3.4, -6), (0, -1.6, -8.4), (0, 2.6, -18), (0, -1.4, -19.4), (0, 1.4, -31)], [1.7, 1.3, 1.5, 1.0, 1.1, 0.1], shine(bolt_, 1.0, 0.5), 5, up=X_).add(tube([(0, -1.2, -9), (0, -6, -13), (0, -5, -15), (0, -8.6, -22)], [0.9, 0.7, 0.7, 0.08], shine(bolt_, 1.0, 0.5), 4, up=X_))
        d = Part().add(*[lathe([(-4.8 * k, 0.05), (2.6 * k, 0.62), (4.2 * k, 0.55), (4.9 * k, 0.05)], shine(rain, 1.0, 0.0), 5, least=4).aim((x, y, z), (0, 0, -1), X_) for x, y, z, k in ((0, 0, 0, 1.15), (5.5, 4.5, 7.5, 0.9), (-4.5, 5.0, 14.0, 1.0))])
        sp = hoop((0, 0, 0.3), UP, 3.0, 0.32, shine(rain, 0.8, 0.0), 12, 4).add(*[claw([(2.8 * math.cos(a), 2.8 * math.sin(a), 0.3), (3.8 * math.cos(a), 3.8 * math.sin(a), 2.0)], 0.36, shine(rain, 0.9, 0.2), n=4, steps=3) for a in ang(4) + 0.4])
        return dict(cloud=q, eyes=e, puff=pf, crown=cr, bolt=b, drop=d, splash=sp)
    return groups


def stormorb():
    """The Storm Orb round 0 (MsStormOrb): a ball of storm glass with the lightning wound over it, 6.6 across its half, in a gimbal of steel: `outer` (its axis x, 13.4) and `inner` (its axis y, 10); `arc`: a spark from the ball at 6 out to 13 along x."""
    blue, white, steel, brass = look('StormBlue', 0.9), look('StormWhite'), Mat(0.34, 0.40, 0.52, 0.95), Mat(0.86, 0.66, 0.34, 0.95); dk = darker(steel, 0.45)
    def groups():
        glass_ = blue.mix(Mat(0.05, 0.10, 0.34), 0.62, gloss=1.0); c = fade(ball((0, 0, 0), 6.6, glass_, 16, 10), glass_, blue, lambda x, y, z: 0.5 * ss(-2, 6, z)); k = R(13, 7)
        for j in range(3): P = [(6.72 * math.cos(tau * j / 3 + 2.6 * v) * math.cos(1.35 * v), 6.72 * math.sin(tau * j / 3 + 2.6 * v) * math.cos(1.35 * v), 6.72 * math.sin(1.35 * v)) for v in np.linspace(-1, 1, k)]; c.add(tube(P, 0.75 * np.sin(np.linspace(0.35, pi - 0.35, k)), shine(white.mix(blue, 0.25), 1.0, 0.8), 4))
        c.add(*[ball((0, 0, s * 6.2), (2.5, 2.5, 0.9), shine(white, 1.0, 1.0), 9, 4) for s in (-1, 1)])
        def ring(r, ax, w):
            u = np.array(ax, float); h = R(26, 12); a = np.arange(h) * tau / h; e1 = np.array([0, 1.0, 0]) if ax == X_ else np.array([1.0, 0, 0]); e2 = np.cross(u, e1); prof = [(-w, -0.55), (w, -0.55), (w, 0.35), (0.35 * w, 0.75), (-0.35 * w, 0.75), (-w, 0.35)]; rings = [np.array([(e1 * math.cos(t) + e2 * math.sin(t)) * (r + o) + u * z for z, o in prof]) for t in a]
            q = skin(rings, steel, False, False); n = len(prof); z = (h - 1) * n; q.f += [(z + j, z + (j + 1) % n, (j + 1) % n, j) for j in range(n)]; q.m += [steel] * n; mid = np.array(rings).mean(1); return orient(q, lambda p: p - mid[int(np.argmin(((mid - p) ** 2).sum(1)))]), e1, e2
        o, e1, e2 = ring(12.6, X_, 1.35); i, f1, f2 = ring(9.7, (0, 1, 0), 1.0)
        for a in ang(4):  # brass collars, a claw from each toward the ball
            d = e1 * math.cos(a) + e2 * math.sin(a); o.add(box((0, 0, 0), (1.5, 1.9, 1.1), brass, 0.35).aim(d * 12.7, np.cross(d, X_), d), lathe([(0, 1.0), (0.9, 0.5), (1.5, 0.08)], on(brass, 0.3), 6).aim(d * 12.2, -d, X_), ball(d * 14.3, 1.1, brass, 7, 5))
        for a in ang(2): d = f1 * math.cos(a) + f2 * math.sin(a); i.add(lathe([(-3.4, 0.8), (-0.6, 1.2), (0.9, 1.2), (1.4, 0.4)], brass, 7).aim(d * 10.6, d, (0, 1, 0)))
        ar = bolt((6.0, 0, 0), (12.6, 1.0, 1.5), 0.5, white, 4, 6, 0.20, 1, False).add(bolt((6.0, 0, 0), (10.4, -5.0, -3.0), 0.38, white, 9, 5, 0.18, 0, False))
        return dict(core=c, outer=o, inner=i, arc=ar)
    return groups


def lightorb():
    """A Light Orb round 0 (MsLightOrb): a warm pearl, 5.6, in an open gold flower (`calyx`); `halo`: a ring 11.4 out with three beads on it, its axis z."""
    lit_ = Mat(1.0, 0.95, 0.6, 0.9); pearl_ = Mat(1.0, 0.86, 0.50, 0.9); gold = Mat(0.98, 0.76, 0.30, 0.95); hot = Mat(1.0, 0.98, 0.84)
    def groups():
        p = ball((0, 0, 0), 5.6, pearl_, 13, 8); fade(p, pearl_, hot.but(gloss=0.9), lambda x, y, z: ss(-3, 5, z)); n = 6
        for a in ang(6) + 0.2: p.add(claw([(5.5 * math.sin(0.35) * math.cos(a), 5.5 * math.sin(0.35) * math.sin(a), 5.5 * math.cos(0.35) + 0.08), (5.7 * math.sin(0.75) * math.cos(a), 5.7 * math.sin(0.75) * math.sin(a), 5.7 * math.cos(0.75)), (5.6 * math.sin(1.15) * math.cos(a), 5.6 * math.sin(1.15) * math.sin(a), 5.6 * math.cos(1.15) + 0.05)], 0.55, shine(hot, 1.0, 0.8), n=3, steps=3))
        p.add(ball((0, 0, 5.2), (2.2, 2.2, 0.8), shine(hot, 1.0, 1.0), 7, 4)); c = Part()
        for i, a in enumerate(ang(n)):  # its petals, opening outward
            d = np.array([math.cos(a), math.sin(a), 0]); t = np.array([-math.sin(a), math.cos(a), 0]); rows = []
            for u in np.linspace(0, 1, R(4, 3)):
                r, z = np.interp(u, [0, 0.35, 0.7, 1], [2.4, 6.2, 8.8, 10.8]), np.interp(u, [0, 0.35, 0.7, 1], [-6.4, -5.0, -2.2, 1.0]); w = np.interp(u, [0, 0.45, 0.75, 1], [1.3, 3.5, 2.9, 0.05]); rows.append([d * (r + 0.4 * abs(v)) + t * w * v + (0, 0, z + 0.7 * abs(v)) for v in (-1, 0, 1)])
            c.add(surf(rows, gold if i % 2 else lighter(gold, 0.22), 0.4, darker(gold, 0.28), False, (0, 0, 3), walls='st'))
        c.add(lathe([(-6.0, 2.6), (-7.2, 2.2), (-8.0, 1.0), (-10.2, 0.05)][::-1], gold, 8).turn('y', -pi / 2) if fine() else ball((0, 0, -6.8), (2.4, 2.4, 1.8), gold, 7, 4))
        h = hoop((0, 0, 0), UP, 11.4, 0.5, gold, 20, 4).add(*[ball((11.4 * math.cos(a), 11.4 * math.sin(a), 0), 1.3, shine(hot, 1.0, 0.4), 6, 4) for a in ang(3)])
        return dict(pearl=p, calyx=c, halo=h)
    return groups


def eyes_(x, y, z, r, m=None, glint=True):
    """Two dark eyes, tall, a glint in each."""
    m = m or Mat(0.05, 0.07, 0.10, 0.9); q = Part()
    for s in (-1, 1): q.add(ball((x, s * y, z), r, on(m, 1.2), 9, 6)); q.add(ball((x + r[0] * 0.75, s * y - 0.32 * r[1], z + 0.42 * r[2]), 0.36 * r[1], shine(WHITE_, 1.0, 2.4), 6, 4)) if glint and fine() else None
    return q


def leafy(l, w, m, vein, bow=0.18, cup=0.25, thick=0.28, n=6):
    """A leaf along x from its stalk, bowed toward +z."""
    k = R(n, 3); f = lambda u: w * math.sin(pi * min(1, 0.10 + 0.90 * u) ** 0.8) ** 0.85 if u < 0.999 else 0.02; q = surf([[(l * u, v * f(u), bow * l * (u - u * u) * 2 + cup * abs(v) * f(u) * 0.8) for v in (-1, 0, 1)] for u in np.linspace(0, 1, k)], m, thick, darker(m, 0.3), False, (l / 2, 0, -30), walls='s')
    return q.add(tube([(l * u, 0, bow * l * (u - u * u) * 2 + 0.08) for u in np.linspace(0.02, 0.92, k)], np.interp(np.linspace(0, 1, k), [0, 1], [0.34, 0.08]), on(vein, 0.5), 4, up=UP)) if fine() else q


def sprite():
    """A Sprite, x toward you, its middle at 0 (MsWisp's size): a seed of light with a big-eyed face in a collar of leaves; `sprout` on its head from 0 up along x; `wing`: from its root along x, its upper edge toward +y, its face to z; `tail`: from 0 along x."""
    col = Mat(0.5, 1.0, 0.6, 0.5); deep = Mat(0.10, 0.42, 0.24, 0.35); pale = Mat(0.70, 0.98, 0.64, 0.4); green = Mat(0.30, 0.74, 0.34, 0.3)
    def groups():
        q = upright([(-6.6, 0, 0.6, 0.6), (-5.4, 0, 2.8, 2.9), (-2.4, 0.2, 4.6, 4.9), (1.6, 0.4, 6.1, 6.5), (5.4, 0.1, 5.6, 6.0), (8.2, -0.2, 2.9, 3.1), (10.2, -0.5, 0.1, 0.1)], col, 12, 9); fade(q, col.mix(deep, 0.35), pale, lambda x, y, z: ss(-7, 5, z) * 0.55 + 0.45 * ss(1, 6, x))
        q.add(eyes_(5.7, 2.5, 2.7, (1.0, 1.25, 1.9), Mat(0.03, 0.15, 0.10, 0.9)), *[ball((5.3, s * 4.1, 0.0), (0.6, 0.95, 0.6), on(Mat(1.0, 0.72, 0.62, 0.3), 0.9), 6, 4) for s in ((-1, 1) if fine() else ())], tube([(6.5, y, 0.1 + 0.22 * y * y) for y in np.linspace(-1.1, 1.1, R(5, 3))], 0.24, on(Mat(0.03, 0.15, 0.10, 0.5), 1.4), 4, up=X_) if fine() else Part())
        for i, a in enumerate(ang(6)): d = np.array([math.cos(a + 0.5), math.sin(a + 0.5), 0]); q.add(leafy(6.6 if i % 2 else 5.6, 2.3, green if i % 2 else green.mix(deep, 0.35), col, 0.10, 0.3, n=4).aim(d * 3.4 + (0.2, 0, -3.4), d * 0.80 + np.array([0, 0, -0.62]), UP))
        q.add(ball((4.1, 0, -3.6), (0.9, 1.2, 1.2), shine(Mat(1.0, 1.0, 0.75), 1.0, 1.0), 8, 5))
        sp = tube([(0, 0, 0), (2.4, 0, 0.3), (4.4, 0, 0)], [0.75, 0.55, 0.45], green, 5, up=UP).add(*[leafy(6.2, 2.0, green if s > 0 else green.mix(col, 0.35), pale, 0.14, 0.3, n=5).aim((4.2, 0, 0), (0.62, s * 0.80, 0), X_) for s in (-1, 1)])
        wm = Mat(0.62, 1.0, 0.72, 0.5, alpha=0.72); w = leafy(10.5, 3.6, wm, pale, 0.10, 0.1, 0.16).add(leafy(7.0, 2.6, wm, pale, 0.08, 0.1, 0.16).turn('z', -0.95).move(0.3, -0.6, 0))
        u = np.linspace(0, 1, R(7, 4)); t = fade(tube([(8.5 * v, 0, 1.5 * math.sin(3.0 * v) * v) for v in u], np.interp(u, [0, 0.3, 1], [2.3, 1.7, 0.05]), col, 7, up=UP), col.mix(deep, 0.35), deep, lambda x, y, z: x / 8.5)
        return dict(body=q, sprout=sp, wing=w, tail=t)
    return groups


def lanternwisp():
    """The Wisp Lantern's wisp, x toward you, its middle at 0 (MsWisp's size): a living flame with a face, standing in the iron cup of the burner it got out of; `lick`: a tongue of it, 11 long along x from its root, it curls by its weight; `link`: a bit of chain under the cup."""
    pale = Mat(0.85, 1.0, 0.95, 0.4); teal = look('LanternTeal', 0.4); iron = look('LanternIron', 0.8)
    def groups():
        q = upright([(-5.6, 0, 3.2, 3.2), (-3, 0.2, 5.2, 5.4), (1.0, 0.4, 6.2, 6.5), (5.4, 0.0, 4.6, 4.8), (10.0, -1.2, 2.3, 2.4), (15.2, -3.6, 0.05, 0.05)], pale, 13, 11); fade(q, teal.mix(pale, 0.10), Mat(0.70, 0.96, 0.90), lambda x, y, z: min(1.0, 0.75 * ss(-4, 5, z) + 0.45 * ss(1, 6, x) * ss(-5, 0, z)) * (1 - 0.8 * ss(7, 14, z)))
        q.add(eyes_(5.5, 2.5, 1.6, (1.0, 1.15, 2.1), Mat(0.02, 0.17, 0.19, 0.9)), ball((6.4, 0, -1.7), (0.5, 0.8, 0.95), on(Mat(0.02, 0.17, 0.19, 0.6), 1.3), 7, 4) if fine() else Part())
        cup = solid_out(lathe([(-9.8, 0.5), (-9.0, 2.4), (-7.6, 2.8), (-6.2, 5.0), (-4.6, 6.1), (-3.9, 6.3), (-3.9, 5.5), (-5.0, 4.4)], iron, 12).turn('y', -pi / 2)); q.add(cup, hoop((0, 0, -4.0), UP, 6.2, 0.55, lighter(iron, 0.3), 14, 4), *[claw([(5.9 * math.cos(a), 5.9 * math.sin(a), -4.4), (7.6 * math.cos(a), 7.6 * math.sin(a), -2.6), (7.4 * math.cos(a), 7.4 * math.sin(a), 0.4)], 0.95, lighter(iron, 0.15), n=4, steps=4) for a in ang(4) + pi / 4])
        k = R(7, 4); u = np.linspace(0, 1, k); lk = tube([(11 * v, 0, 0) for v in u], np.interp(u, [0, 0.25, 0.6, 1], [1.3, 2.3, 1.5, 0.05]), teal, 6, up=UP, flat=0.75); fade(lk, pale, teal, lambda x, y, z: ss(1, 9, x))
        ln = Part().add(tube([(1.7 + 1.9 * math.cos(a), 1.15 * math.sin(a), 0) for a in ang(R(10, 6))], 0.42, iron, 4, closed=True), tube([(4.4 + 1.9 * math.cos(a), 0, 1.15 * math.sin(a)) for a in ang(R(10, 6))], 0.42, lighter(iron, 0.2), 4, closed=True, up=(0, 1, 0)))
        return dict(body=q, lick=(lk, lambda x, y, z: min(1.0, max(0.0, x / 11))), link=ln)
    return groups


def bileball():
    """The Bile Ball round 0, 12 out (MsBile): a knot of swollen bile with sores on it and what it was coughed up with; `drip`: a drop, 0 its middle, its tail back along -x; `bubble`: one swelling on its skin, from 0 up along x."""
    bile = look('BileGreen', 1.0); skin_ = Mat(0.5, 0.6, 0.15, 1.0); dk = Mat(0.24, 0.31, 0.07, 0.9); pus = bile.mix(Mat(1, 1, 0.8), 0.45, gloss=1.0); bone_ = Mat(0.86, 0.80, 0.62, 0.4)
    def groups():
        g = np.random.RandomState(12); f = lambda v: v / Q.k; q = ball((0, 0, 0), 10.0, skin_, f(20), f(13)); sores = []; n = 13
        for i in range(n): z = 1 - 2 * (i + 0.5) / n; a = i * 2.39996 + 0.4; d = np.array([math.sqrt(1 - z * z) * math.cos(a), math.sqrt(1 - z * z) * math.sin(a), z]); r = 3.0 + 2.2 * g.rand(); q.add(ball(d * (12.6 - r), r, skin_, f(12), f(8))); sores.append((d, r))
        q.mod(('REMESH', dict(mode='VOXEL', voxel_size=0.75)), ('SMOOTH', dict(factor=0.5, iterations=2)), ('DECIMATE', dict(ratio=0.10 * Q.k ** 1.4))); m = skin_.but(); a, b, c = np.array(dk.rgb), np.array(skin_.rgb), np.array(bile.rgb)
        def ramp(x, y, z): r = math.sqrt(x * x + y * y + z * z); k = ss(9.4, 12.0, r); return tuple(a + (b - a) * min(1, 2 * k) + (c - b) * max(0, 2 * k - 1))
        m.ramp = ramp; q.paint(lambda p, w: m)
        for i, (d, r) in enumerate(sores):
            if i % 3 == 1: q.add(lathe([(0, 0.62 * r), (0.45, 0.60 * r), (0.55, 0.42 * r)], on(dk, 0.4), 9, False, False).aim(d * 12.2, d, UP if abs(d[2]) < 0.9 else X_), ball(d * 12.35, 0.42 * r, on(pus, 0.5), 8, 5))
        if fine():
            for d, l in (((-0.35, 0.80, 0.48), 5.5), ((0.45, -0.62, 0.64), 4.6)): d = unit(d); q.add(bone(d * 9.5, d * (12 + l), 1.0, bone_, 7, 1.5, up=(1, 0, 0)))
            q.add(*[claw([p * 11.4, p * 13.4 + (0.4, 0.3, 0), p * 14.6 + (1.2, 0.6, 0)], 1.0, bone_, n=5, steps=4) for p in (unit((0.75, 0.55, 0.35)), unit((0.80, 0.20, 0.62)))])
        dr = fade(solid_out(lathe([(-6.0, 0.05), (-3.0, 0.9), (0, 2.6), (1.9, 2.3), (2.9, 0.05)], skin_, 9)), bile, skin_, lambda x, y, z: 1 - ss(-5, 1, x))
        bb = fade(ball((1.0, 0, 0), (2.6, 2.4, 2.4), pus, 9, 6), skin_, pus, lambda x, y, z: ss(-0.5, 3, x)); return dict(ball=q, drip=dr, bubble=bb)
    return groups


# --- The late bosses' ---------------------------------------------------------------------------------------------------------------

def echo():
    """The Eclipse in little as you see it, x toward you, z up the screen (MsLittleEclipse): `moon` 9 round 0; `crown`, the sun's rim behind it; `rays`, six wavy blades to 19, and `flares`, six tongues of fire to 15.5, from deep behind the moon so they can grow;
    `eyes` (x up its face, z out of it), `bead`: the diamond on its rim."""
    sun = Mat(1.0, 0.80, 0.30, 0.85); dk = Mat(0.66, 0.36, 0.08, 0.7); black = Mat(0.075, 0.06, 0.10, 0.35); ash = Mat(0.20, 0.17, 0.27, 0.3); fire = Mat(1.0, 0.46, 0.16); hot = Mat(1.0, 0.93, 0.66)
    def groups():
        g = np.random.RandomState(3); m = ball((0, 0, 0), 9.0, black, 20, 12); C = [(unit((0.8, 0.42, 0.50)), 2.5), (unit((0.8, -0.55, -0.28)), 2.0), (unit((0.8, 0.28, -0.62)), 1.6), (unit((0.6, -0.40, 0.72)), 1.7), (unit((0.55, 0.85, -0.15)), 1.6)]
        for d, s in C if fine() else C[:2]: u = UP if abs(d[2]) < 0.9 else (0, 1, 0); m.add(hoop(d * 8.95, d, s, 0.32, on(ash, 0.6), 14, 4), lathe([(0.02, 0.85 * s), (0.06, 0.02)], on(darker(black, 0.5), 0.5), 10, False, False).aim(d * 8.85, d, u))
        c = lathe([(-2.4, 7.4), (0.2, 8.8), (0.9, 9.5), (0.7, 10.6), (-0.6, 11.2), (-2.4, 10.4)], sun, 30, False, False).add(hoop((0.9, 0, 0), X_, 9.45, 0.42, shine(hot, 1.0, 0.8), 30, 4)); c.add(*[stud((0.3, 10.8 * math.cos(a), 10.8 * math.sin(a)), X_, 0.62, dk, 0.8) for a in ang(12) + 0.26] if fine() else [])
        def ray(a, r0, r1, w, wave, m, m2, t):
            k = R(9, 5); rows = []
            for v in np.linspace(0, 1, k): r = r0 + (r1 - r0) * v; b = a + wave * math.sin(5.6 * v) * (0.3 + 0.7 * v) / r; wd = w * (1 - v) ** 0.75 * (0.8 + 0.5 * v) + 0.03; d, s = np.array([0, math.cos(b), math.sin(b)]), np.array([0, -math.sin(b), math.cos(b)]); rows.append(np.array([d * r + s * wd, d * r + (t * (1 - 0.8 * v), 0, 0), d * r - s * wd, d * r - (t * (1 - 0.8 * v), 0, 0)]))
            q = solid_out(skin(rows, m)); n = 4 * (k - 1); q.m = [(m, m2)[i % 4 in (1, 2)] if i < n else m for i in range(len(q.f))]; return q
        rays = Part().add(*[ray(a, 6.0, 19.2, 2.6, 1.3, sun, dk.mix(sun, 0.45), 1.5) for a in ang(6)]).move(-2.2); fl = Part().add(*[ray(a, 6.0, 15.6, 2.3, -1.2, shine(fire, 1.0, 0.0), shine(fire.mix(hot, 0.45), 1.0, 0.0), 1.0) for a in ang(6) + pi / 6]).move(-3.4)
        e = Part()
        for s in (-1, 1): o = [(1.9, 0.9), (0.6, -1.0), (-1.6, -0.6), (-2.2, 0.9), (-0.4, 1.5)]; o = [(s * a, b) for a, b in o]; o = o if s > 0 else o[::-1]; q = plate([(a, b) for a, b in o], 0.5, shine(hot.mix(fire, 0.35), 1.0, 1.6)); v = q.v.copy(); q.v = np.stack([v[:, 2], v[:, 1] + s * 3.4, v[:, 0]], 1); e.add(q)
        b = ball((0, 0, 0), 1.7, shine(WHITE_, 1.0, 1.0), 9, 6).add(*[lathe([(0, 0.55), (4.6, 0.04)], shine(WHITE_, 1.0, 0.8), 4, least=4).aim((0, 0, 0), (0, math.cos(a), math.sin(a)), X_) for a in ang(4)])
        return dict(moon=m, crown=c, rays=rays, flares=fl, eyes=e, bead=b)
    return groups


def wailer():
    """A Wailing Spirit, x ahead (MsWailer): its `skull` and `jaw` (hinged at (-1.1, 0, -2.6)), 0 between its eyes; `mane`: the cold fire round the back of it; `trail`: a rag of soul fire 24 long along x, from its head back."""
    soul = look('SpiritCol', 0.3); pale = soul.mix(WHITE_, 0.62, gloss=0.35); deep = soul.mix(Mat(0.02, 0.10, 0.34), 0.62); hot = soul.mix(WHITE_, 0.55)
    def groups():
        dark = Mat(0.015, 0.05, 0.11, glow=True); sk, jw = skull(pale, dark, None, 0, 1.12, 0.031, apart=True, teeth=False); jw.mod(('DECIMATE', dict(ratio=0.55))) if best() else None; sk.add(*[ball((4.9, s * 2.3, 0.85), (0.8, 0.95, 0.95), shine(hot, 1.0, 1.6), 6, 4) for s in (-1, 1)])
        for i in range(5 if fine() else 0): y = (i - 2) * 1.12; x = 6.3 - 0.09 * y * y; sk.add(box((x, y, -4.7), (0.40, 0.45, 0.85), on(lighter(pale, 0.5), 0.7))); jw.add(box((x - 0.2, y, -6.2), (0.36, 0.43, 0.6), on(lighter(pale, 0.4), 0.7)))
        def tongue(L, w, seed=0, a=soul, b=deep): k = R(6, 4); u = np.linspace(0, 1, k); q = tube([(L * v, 0.10 * L * math.sin(4.2 * v + seed) * v, 0.06 * L * math.sin(3.4 * v + 2 * seed) * v) for v in u], w * np.interp(u, [0, 0.25, 0.6, 1], [0.6, 1.0, 0.62, 0.03]), a, 5, up=UP, flat=0.7); fade(q, a.mix(WHITE_, 0.30), b, lambda x, y, z: ss(0.05 * L, 0.95 * L, x)); return q.add(tube([(L * v, 0.10 * L * math.sin(4.2 * v + seed) * v, 0.06 * L * math.sin(3.4 * v + 2 * seed) * v + 0.66 * w * np.interp(v, [0, 0.25, 0.6, 1], [0.6, 1.0, 0.62, 0.03])) for v in u[:-1]], 0.24 * w * np.sin(np.linspace(0.5, pi - 0.1, k - 1)), shine(hot, 1.0, 0.6), 3, up=UP, flat=0.5)) if best() and L > 20 else q
        mn = Part(); k = 5
        for i, a in enumerate(ang(k) + 0.45): d = np.array([0, math.cos(a), math.sin(a)]); mn.add(tongue(10.5 + 2.5 * (i % 2), 2.7, i).aim(d * 3.7 + (-1.6, 0, 1.4), d * 0.52 + np.array([-0.86, 0, 0.10]), UP))
        mn.add(fade(ball((-3.2, 0, 1.5), (4.6, 5.0, 4.9), soul, 9, 6), soul.mix(deep, 0.35), soul, lambda x, y, z: ss(-7, 0, x)))
        tr = Part().add(tongue(24, 3.9, 1), tongue(19, 2.6, 2.2).move(0.5, 2.6, 0.6), tongue(20, 2.6, 4.0).move(0.5, -2.6, 0.4)); return dict(skull=sk, jaw=jw, mane=mn, trail=tr)
    return groups


ALL = ('body', 'vein', 'chip', 'runes', 'ribbon', 'harm', 'harmRing', 'mend', 'mendRing', *['%s%d' % (a, k) for a in ('harm', 'mend') for k in range(5)], 'book', 'ink', 'leaf', 'cloud', 'eyes', 'puff', 'crown', 'bolt', 'drop', 'splash', 'core', 'outer', 'inner', 'arc',
    'pearl', 'calyx', 'halo', 'sprout', 'wing', 'tail', 'lick', 'link', 'ball', 'drip', 'bubble', 'moon', 'rays', 'flares', 'bead', 'skull', 'jaw', 'mane', 'trail')
W = lambda g, **kw: (lambda out, name: write_model(out, name, g, free=ALL, **kw))
FAMILIARS = dict(OrbitShard=W(shard()), DancingBlade=W(dancer()), Glyph=W(glyph()), Grimoire=W(tome()), Nimbus=W(nimbus()), StormOrb=W(stormorb()), LightOrb=W(lightorb()), Sprite=W(sprite()), LanternWisp=W(lanternwisp()),
    BileBall=W(bileball()), Echo=W(echo()), WailingSpirit=W(wailer()))

if __name__ == '__main__': main(FAMILIARS)

"""Models, rigs and animates the Riot Captain in Blender: writes RiotCaptain.blend, which export.py turns into the game's mesh.
  python Tools/Blender/riot_captain.py        then  python Tools/Blender/export.py Tools/Blender/RiotCaptain.blend
Running it again overwrites RiotCaptain.blend: once that has been edited by hand, only export.py is needed.
A heavy officer 64 tall (its radius is 23): greatcoat, peaked cap, moustache; its left hand on the shield's grip, its right with the baton."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from figure import *

# --- the materials; the game gives them their colours of the moment (Game/Views/Models/RiotCaptainModel.cs) ---
MATS = dict(Coat=(0.05, 0.08, 0.2), Lapel=(0.03, 0.045, 0.12), Lining=(0.4, 0.04, 0.06), Gold=(0.9, 0.55, 0.1), Skin=(0.62, 0.36, 0.24), Hair=(0.3, 0.28, 0.27), Eye=(0.95, 0.95, 0.9), Dark=(0.02, 0.02, 0.025),
            Cap=(0.035, 0.055, 0.15), Band=(0.015, 0.015, 0.025), Visor=(0.01, 0.01, 0.015), Leather=(0.03, 0.025, 0.03), Glove=(0.05, 0.045, 0.05), Boot=(0.02, 0.02, 0.025), Sole=(0.05, 0.05, 0.055),
            Slacks=(0.05, 0.06, 0.1), Steel=(0.55, 0.6, 0.7), Face=(0.35, 0.48, 0.75), Back=(0.12, 0.16, 0.26), Rim=(0.1, 0.14, 0.26), Glass=(0.03, 0.06, 0.12), Letters=(0.9, 0.93, 1.0), Rivet=(0.75, 0.82, 0.95),
            Scratch=(0.12, 0.17, 0.3), Stripe=(0.9, 0.55, 0.1), Baton=(0.02, 0.02, 0.025), Gas=(0.3, 0.75, 0.15), GasTop=(0.3, 0.32, 0.36), Whistle=(0.8, 0.85, 0.95), Knuckle=(0.55, 0.6, 0.7), Gun=(0.05, 0.05, 0.065), Wood=(0.3, 0.13, 0.05),
            Flash=(1.0, 0.75, 0.3), Ribbon=(0.65, 0.06, 0.08))
SHINE = dict(Gold=(0.3, 0.9), Visor=(0.12, 0.2), Boot=(0.25, 0), Leather=(0.4, 0), Glove=(0.45, 0), Steel=(0.3, 1), Knuckle=(0.3, 1), Face=(0.35, 0.9), Rim=(0.4, 0.8), Rivet=(0.3, 1), Baton=(0.3, 0), Gun=(0.3, 0.8), Whistle=(0.2, 1), Skin=(0.5, 0), Gas=(0.4, 0.2), GasTop=(0.3, 1), Glass=(0.08, 0))

SH, AD, AN = V(0, 14.4, 42.5), unit(V(0, 0.72, -0.694)), unit(V(0, 0.694, 0.72))  # the left arm at rest: its shoulder, along it, the back of the hand
UP, FORE, HAND = 14.0, 14.0, 6.0                                                  # upper arm, forearm, wrist to the middle of the fist
SX, SR, SW, SZ = 7.0, 22.0, 1.05, (4.0, 46.0)                                     # the shield: its curve's middle and radius, half its sweep, its foot and top
GX = 20.8                                                                         # its two grips, this far ahead


def arm(s, x=0.0, n=0.0, k=1):
    """A place on its left (k 1) or right arm at rest: s along it, x ahead, n out from the back of the hand."""
    p = SH + AD * s + AN * n + V(x, 0, 0); return V(p[0], p[1] * k, p[2])


def on_arm(p): q = V(p[0], abs(p[1]), p[2]) - SH; return float(np.dot(q, AD))


def bent(a, z, r=0.0):
    """A place on the shield: a round it, z up it, r out from its face."""
    return V(SX + (SR + r) * math.cos(a), (SR + r) * math.sin(a), z)


def coat_parts():
    p = [
        [(-0.4, 0, 38, (9.2, 12.8, 8))], [(1.8, 0, 30, (9.6, 11.6, 7.2))], [(0.8, 0, 24.6, (8.8, 10.4, 3.8))], [(-3.2, 0, 41, (6.4, 9.4, 5))],   # chest, paunch, waist, back
        [(-0.4, 0, 45, (5.6, 6, 2.6)), (-0.4, 0, 42, (7, 9, 3))],                                                                              # up to the collar
    ]
    return p + mirrored([
        [(5, 5.2, 38, (4.4, 6, 5.2))], [(-0.4, 5, 44.2, 3.6), (0, 13, 42.4, 4)],
        [ball(arm(-1), 6), ball(arm(3.4), 5.4)], [ball(arm(3), 5.2), ball(arm(12.6), 4.5)], [ball(arm(12.6), 4.6), ball(arm(15.4), 4.7)], [ball(arm(15), 4.6), ball(arm(24.6), 4.3)],
    ])


def head_parts():
    return [
        [(-1.6, 0, 43.6, 5), (1.2, 0, 49, 4.6)],                                                                 # neck
        [(1.2, 0, 53.4, (5.5, 5.1, 5))], [(2.2, 0, 51.4, (5.3, 5, 4.8))],                                         # skull
        [(4.8, 0, 47.8, (3.4, 4.5, 2.4)), (2.6, 0, 49, (4.6, 5.2, 2.8)), (6, 0, 47.3, (2.2, 3.2, 1.9))],           # jaw
        [(4, 0, 45.8, (3.2, 3.6, 1.6))],                                                                        # and what hangs under it
        [(7.8, 0, 51.3, (1.8, 1.6, 1.4)), (6.8, 0, 53.4, 1)],                                                     # nose
    ] + mirrored([[(6.6, 0.8, 54, 1.2), (5.2, 4, 54.4, 1.4)], [(5.4, 3.3, 50.8, 1.8)], [(1, 5.4, 51.8, (1.3, 0.8, 2)), (0.5, 5.8, 52.6, (1.2, 0.7, 1.2))]])


def fist(k):
    """A gloved hand closed on a bar that runs ahead (x) through it at (34, -1)."""
    q = lambda s, x, n: arm(29 + (s - 29) * 0.86, x * 0.86, n * 0.86, k)
    h = [[ball(q(s, x, n), 2.3) for s in (28.8, 34.6) for x in (-3.8, 3.8) for n in (-1.5, 1.3)], [ball(arm(23.5, k=k), 3.5), ball(arm(29, k=k), 3.3)]]
    for i in range(4):
        x = (i - 1.5) * 3.3; o = 0.55 if i in (0, 3) else 0; pts = [(34.4 - o, 2.4, 2.1), (38.3 - o, 1.7, 1.9), (38 - o, -2.6, 1.8), (34, -3.9, 1.7)]
        for a, b in zip(pts, pts[1:]): h.append([ball(q(a[0], x, a[1]), a[2]), ball(q(b[0], x, b[1]), b[2])])
    th = [(29.8, 5.2, -0.6, 2.1), (33.6, 7, -2.2, 1.95), (37, 4.8, -5, 1.8), (37.2, 1.6, -5.6, 1.6)]
    for a, b in zip(th, th[1:]): h.append([ball(q(*a[:3]), a[3]), ball(q(*b[:3]), b[3])])
    return h


HOLD = lambda k, x=0.0: arm(UP + FORE + HAND, x, -1.0, k)  # the middle of the bar in a fist


def strap(bm, t, pts, half, off=0.1, thick=0.6, closed=False, steps=3):
    """A flat strap laid over the surface t along pts (near it)."""
    pts = [V(*p) for p in pts]; m = len(pts); path = []
    for i in range(m if closed else m - 1): path += [lerp(pts[i], pts[(i + 1) % m], u / steps) for u in range(steps)]
    if not closed: path.append(pts[-1])
    hits = [t.find_nearest(B(p)) for p in path]; c = [G(h[0]) for h in hits]; nr = [unit(G(h[1])) for h in hits]; m = len(c); rows = []
    for i in range(m):
        a, b = (c[i - 1], c[(i + 1) % m]) if closed else (c[max(0, i - 1)], c[min(m - 1, i + 1)]); w = unit(np.cross(nr[i], b - a)) * half
        rows.append([bm.verts.new(B(c[i] + w * s + nr[i] * o)) for s, o in ((-1, off - 0.3), (-1, off + thick), (1, off + thick), (1, off - 0.3))])
    loft(bm, rows, closed=closed)


def shell(bm, place, us, vs, thick, skip=lambda i, j: False):
    """A curved slab: place(u, v, r) over the grid us x vs, `thick` deep, its open edges walled."""
    f = [[bm.verts.new(B(place(u, v, 0))) for v in vs] for u in us]; b = [[bm.verts.new(B(place(u, v, -thick))) for v in vs] for u in us]; edge = {}
    for i in range(len(us) - 1):
        for j in range(len(vs) - 1):
            if skip(i, j): continue
            q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
            bm.faces.new([f[x][y] for x, y in q]); bm.faces.new([b[x][y] for x, y in reversed(q)])
            for a, c in zip(q, q[1:] + q[:1]): edge[(a, c)] = 1
    for a, c in list(edge):
        if (c, a) not in edge: bm.faces.new((f[c[0]][c[1]], f[a[0]][a[1]], b[a[0]][a[1]], b[c[0]][c[1]]))
    bmesh.ops.delete(bm, geom=[v for r in f + b for v in r if not v.link_faces], context='VERTS')


LETTERS = dict(R=[[(0, 0), (0, 2)], [(0, 2), (0.85, 2), (1, 1.75), (1, 1.25), (0.85, 1), (0, 1)], [(0.45, 1), (1, 0)]], I=[[(0, 0), (0, 2)]],
               O=[[(0.15, 0), (0.85, 0), (1, 0.2), (1, 1.8), (0.85, 2), (0.15, 2), (0, 1.8), (0, 0.2), (0.15, 0)]], T=[[(0, 2), (1, 2)], [(0.5, 2), (0.5, 0)]])


def shield(names, level, n):
    out = {}; fine, mid = level == 0, level < 2; lo, hi = SZ; slit = (33.0, 40.0, 0.5)
    us = sorted(set(np.linspace(-SW, SW, (13, 9, 5)[level]).tolist() + ([-slit[2], slit[2]] if mid else []))); vs = [lo, 7, 11, 14.5, 18, 22, 25.5, 29, slit[0], 36.5, slit[1], 43, hi] if fine else [lo, 11, 18, 25.5, slit[0], slit[1], hi] if mid else [lo, 25, hi]
    hole = lambda i, j: mid and abs(us[i] + us[i + 1]) / 2 < slit[2] and slit[0] <= vs[j] < slit[1]
    round_foot = lambda u, v: v + (2.6 * max(0, (abs(u) - 0.72) / 0.33) ** 2 if v < 12 else -2.2 * max(0, (abs(u) - 0.72) / 0.33) ** 2 if v > 41 else 0)  # its corners cut round
    at = lambda u, v, r: bent(u, round_foot(u, v), r - 0.9 * ((v - 25) / 21) ** 2)
    face = solid('Shield', lambda bm: shell(bm, at, us, vs, 1.1, hole)); paint(face, lambda c, f: 'Back' if np.hypot(c[0] - SX, c[1]) < SR - 0.75 - 0.9 * ((c[2] - 25) / 21) ** 2 else 'Face', names); out['Shield'] = face
    walk = [(u, lo) for u in np.linspace(-SW, SW, n(13))] + [(SW, v) for v in np.linspace(lo, hi, n(8))[1:-1]] + [(u, hi) for u in np.linspace(SW, -SW, n(13))] + [(-SW, v) for v in np.linspace(hi, lo, n(8))[1:-1]]
    pts = [at(u, v, -0.5) for u, v in walk]; m = len(pts)
    rim = solid('Rim', lambda bm: loft(bm, [ring(bm, p, pts[(i + 1) % m] - pts[i - 1], 1.35, (7, 5, 4)[level], up=(0.9, 0.31, 0.2)) for i, p in enumerate(pts)], closed=True)); paint(rim, 'Rim', names); out['Rim'] = rim
    if mid:
        glass = solid('Glass', lambda bm: [bm.faces.new([bm.verts.new(B(at(a, b, -0.45))) for a, b in ((u0, slit[0]), (u1, slit[0]), (u1, slit[1]), (u0, slit[1]))]) for u0, u1 in zip(us, us[1:]) if abs(u0 + u1) / 2 < slit[2]])
        for f in glass.data.polygons:
            if G(f.normal * U)[0] < 0: f.flip()
        paint(glass, 'Glass', names); out['Glass'] = glass
        def frame_of(bm):
            w = [(u, slit[0]) for u in np.linspace(-slit[2], slit[2], n(7))] + [(u, slit[1]) for u in np.linspace(slit[2], -slit[2], n(7))]; q = [at(u, v, 0.1) for u, v in w]
            loft(bm, [ring(bm, p, q[(i + 1) % len(q)] - q[i - 1], 0.75, 5 if fine else 4, up=(0.9, 0.31, 0.2)) for i, p in enumerate(q)], closed=True)
        g = solid('Slit', frame_of); paint(g, 'Rim', names); out['Slit'] = g
    def bars(bm):  # two gold stripes of rank
        for z, h in ((12.4, 2.6), (17, 1.2)):
            a = np.linspace(-SW + 0.05, SW - 0.05, (13, 7, 4)[level])
            for u0, u1 in zip(a, a[1:]): bm.faces.new([bm.verts.new(B(at(u, v, 0.3))) for u, v in ((u0, z), (u1, z), (u1, z + h), (u0, z + h))])
    def words(bm):
        x = -1.47; size = 3.1; th = 0.62
        for ch, w in (('R', 1), ('I', 0), ('O', 1), ('T', 1)):
            for line in LETTERS[ch]:
                p = [V(x * 1.0 + a * 0.62, 21.6 + b * size) for a, b in line]
                for (a, b) in zip(p, p[1:]):
                    pa, pb = V(a[0] * 7.2, a[1]), V(b[0] * 7.2, b[1]); d = unit(pb - pa); s = V(-d[1], d[0]) * th; pa = pa - d * th; pb = pb + d * th; k = 3 if abs(d[0]) > 0.5 and fine else 1
                    for u in range(k): q = [lerp(pa, pb, u / k) - s, lerp(pa, pb, (u + 1) / k) - s, lerp(pa, pb, (u + 1) / k) + s, lerp(pa, pb, u / k) + s]; bm.faces.new([bm.verts.new(B(at(c[0] / SR, c[1], 0.35))) for c in q])
            x += w * 0.62 + 0.36
    def scars(bm):
        for (u0, v0), (u1, v1), w in (((0.62, 31), (0.9, 23.5), 0.35), ((0.7, 32), (0.97, 25.5), 0.3), ((-0.9, 41.5), (-0.62, 38), 0.3), ((-0.35, 9), (0.1, 6.4), 0.32)):
            a, b = V(u0, v0), V(u1, v1); mid_ = (a + b) / 2; s = unit(V(-(b - a)[1], (b - a)[0] * SR)) * w; bm.faces.new([bm.verts.new(B(at(q[0], q[1], 0.32))) for q in (a, mid_ - V(s[0] / SR, s[1]), b, mid_ + V(s[0] / SR, s[1]))])
    flat = [('Stripes', bars, 'Stripe')] + ([('Letters', words, 'Letters')] if mid else []) + ([('Scratches', scars, 'Scratch')] if fine else [])
    for name, fn, mat in flat:
        o = solid(name, fn)
        for f in o.data.polygons:
            c = G(f.center); nr = G(f.normal * U)
            if nr[0] * (c[0] - SX) + nr[1] * c[1] < 0: f.flip()
        paint(o, mat, names); out[name] = o
    if fine:
        rv = solid('Rivets', lambda bm: [hull(bm, [ball(at(u, v, 0.1), 0.62)], 5) for u, v in [(s * 0.95, z) for s in (-1, 1) for z in (9, 21, 31, 40)] + [(s * 0.62, 43.4) for s in (-1, 0, 1)] + [(s * 0.62, 6.6) for s in (-1, 1)]])
        paint(rv, 'Rivet', names); out['Rivets'] = rv
    if mid:
        grip = solid('Grips', lambda bm: [(tube(bm, V(GX, y, 20.6), V(GX, y, 31.4), [(0, 1), (1, 1)], n(7)), pipe(bm, [V(GX, y, 21), V(27.4, y, 20)], 1, 4), pipe(bm, [V(GX, y, 31), V(27.4, y, 32)], 1, 4)) for y in (-5, 5)]); paint(grip, 'Leather', names); out['Grips'] = grip
    return out


def build(level):
    """Every piece at rest, name -> object, for one level of detail: 0 close up, 1 at play size, 2 far off."""
    out = {}; fine, mid = level == 0, level < 2; k0 = (1, 0.46, 0.17)[level]; few = lambda t: max(16, int(t * k0)); n = lambda full, least=4: max(least, round(full * (1, 0.7, 0.45)[level]))
    names = {m: material(m, c, *SHINE.get(m, (0.75, 0)), glow=3.0 if m == 'Flash' else 1.0 if m == 'Eye' else 0) for m, c in MATS.items()}
    def add(name, ob, mat): paint(ob, mat, names); out[name] = ob; return ob

    # the greatcoat: its body and sleeves, gold round the cuffs
    whole = fused('Coat', coat_parts(), 0.4, 5); skin = tree(whole); coat = twin(whole); decimated(coat, few(1150))
    cut(coat, [(arm(s, k=k), V(0, AD[1] * k, AD[2])) for k in (-1, 1) for s in (22.2, 23.6)], lambda p: abs(p[1]) > 17)
    add('Coat', coat, lambda c, f: 'Gold' if abs(c[1]) > 17 and 22.2 < on_arm(c) < 23.6 else 'Coat')
    for k, t in ((-1, 'R'), (1, 'L')): add('Cuff' + t, solid('Cuff' + t, lambda bm: tube(bm, arm(23.8, k=k), arm(27.4, k=k), [(0, 4.6), (0.1, 5.3), (0.9, 5.7), (1, 5.2)] if fine else [(0, 5), (1, 5.6)], n(14, 6))), 'Coat')
    front = lambda y, z: G(skin.ray_cast(B((40, y, z)), Vector((0, 1, 0)))[0])
    top = lambda x, y: G(skin.ray_cast(B((x, y, 80)), Vector((0, 0, -1)))[0])

    # its skirts, open at the front, slit at the back, lined in crimson
    def skirt(k):
        a0, a1 = 0.3, math.pi - 0.05
        def at(u, v, r):
            a = a0 + (a1 - a0) * u + 0.22 * (1 - u) * v; f = v ** 0.8; w = 0.55 * v * math.sin(u * 17 + 1)
            return V(0.8 + (9.3 + 3.6 * f + w + r) * math.cos(a), k * (10.9 + 3.2 * f + w + r) * math.sin(a), 25.4 - 17.4 * v - 0.8 * v * math.cos(a))
        return lambda bm: shell(bm, at, np.linspace(0, 1, (13, 8, 5)[level]), np.linspace(0, 1, (6, 4, 3)[level]), 0.8)
    for k, t in ((-1, 'R'), (1, 'L')):
        o = solid('Skirt' + t, skirt(k)); add('Skirt' + t, o, lambda c, f: 'Coat' if G(f.normal * U)[0] * (c[0] - 0.8) + G(f.normal * U)[1] * c[1] > 0 else 'Lining')

    # what's on it: belt and cross strap, collar and lapels, buttons, medals, the gold cord
    ringed = lambda z, m: [V(1 + 16 * math.cos(a), 16 * math.sin(a), z) for a in (math.tau * i / m for i in range(m))]
    around = lambda z, m: [G(skin.ray_cast(B(p), (B((1, 0, z)) - B(p)).normalized())[0]) for p in ringed(z, m)]
    add('Belt', solid('Belt', lambda bm: strap(bm, skin, around(25.6, n(18, 8)), 1.5, 0.35, 0.9, True, 1)), 'Leather')
    if mid:
        add('Strap', solid('Strap', lambda bm: strap(bm, skin, [top(1, -7.5), front(-6.6, 43), front(-3, 37), front(1.6, 32), front(6.4, 27)], 1.0, 0.1, 0.6, steps=2 if fine else 1)), 'Leather')
        buckle = front(0, 25.6); add('Buckle', solid('Buckle', lambda bm: hull(bm, [(buckle[0] + 1.2, y, 25.6 + z, 0.5) for y in (-1.7, 1.7) for z in (-1.4, 1.4)], 5)), 'Gold')
        rows = (29.4, 33.4, 37.4, 41.2) if fine else (31, 38)
        add('Buttons', solid('Buttons', lambda bm: [hull(bm, [ball(front(y * (2.6 + 0.16 * (z - 29)), z) + V(0.2, 0, 0), (0.7, 0.95, 0.95))], 6 if fine else 4) for z in rows for y in (-1, 1)]), 'Gold')
    collar = solid('Collar', lambda bm: tube(bm, V(-0.9, 0, 43.6), V(0.3, 0, 48.4), [(0, 7.2), (0.92, 6.2), (1, 5.6)], n(14, 7))); add('Collar', collar, 'Lapel')
    if fine:
        def revers(bm):
            for k in (-1, 1): strap(bm, skin, [front(k * 3.6, 44.6), front(k * 5.6, 40.6), front(k * 4, 36)], 1.7, 0.05, 0.35)
        add('Lapels', solid('Lapels', revers), 'Lapel')
        add('Tabs', solid('Tabs', lambda bm: [hull(bm, [(5.4, k * 2.2, 45.4, 0.5), (4.6, k * 3.6, 47.2, 0.5), (4.2, k * 4.4, 45.4, 0.5)], 5) for k in (-1, 1)]), 'Gold')
        for name, mat, spots in (('RibbonA', 'Ribbon', ((6.6, 40.6), (9.8, 40.6))), ('RibbonB', 'Gold', ((8.2, 40.6),)), ('RibbonC', 'Knuckle', ((6.6, 39), (9.8, 39))), ('RibbonD', 'Ribbon', ((8.2, 39),))):
            add(name, solid(name, lambda bm: [strap(bm, skin, [front(y - 0.75, z), front(y + 0.75, z)], 0.65, 0.1, 0.45, steps=1) for y, z in spots]), mat)
        c0, c1 = top(4.4, -11.4) + V(0.3, 0, -0.4), front(-3, 37.4)
        def cords(bm):
            for sag, out_ in ((3.4, 0.8), (6.2, 0.9)):
                pts = [lerp(c0, c1, u) - V(0, 0, sag * 4 * u * (1 - u)) for u in np.linspace(0, 1, 7)]; h = [skin.find_nearest(B(p)) for p in pts]
                pipe(bm, [G(q[0]) + unit(G(q[1])) * out_ for q in h], 0.62, 5)
        add('Cord', solid('Cord', cords), 'Gold')
        pouch = lambda bm: (hull(bm, [(3 + x, 13.2 + y, 23.4 + z, 0.8) for x in (-2, 2) for y in (-0.6, 0.8) for z in (-2.6, 1.6)], 5), hull(bm, [(-3 + x, -13 + y, 23.4 + z, 0.8) for x in (-1.6, 1.6) for y in (-0.8, 0.6) for z in (-2.4, 1.6)], 5))
        add('Pouches', solid('Pouches', pouch), 'Leather')
    def boards(bm):
        for k in (-1, 1): a = top(-0.2, k * 8.2); b = top(-0.2, k * 14); hull(bm, [ball(a + V(0, 0, 0.3), (2, 1.2, 0.7)), ball(b + V(0, 0, 0.2), (4.6, 4.4, 1.1))], n(14, 6))
    add('Boards', solid('Boards', boards), 'Gold')
    if mid:
        def fringe(bm):
            for k in (-1, 1):
                b = top(-0.2, k * 14)
                for a in np.linspace(-1.5, 1.5, 9 if fine else 5):
                    d = V(math.sin(a) * 1.02, k * math.cos(a), 0); p = b + d * 4.4 + V(0, 0, 0.1); hull(bm, [ball(p, 0.85 if fine else 1.2), ball(p + d * 1.1 - V(0, 0, 3.8 + 1.2 * math.cos(a)), 0.6 if fine else 0.9)], 4)
        add('Fringe', solid('Fringe', fringe), 'Gold')

    # the head: a heavy jaw, a moustache, the peaked cap down over its eyes
    head = fused('Head', head_parts(), 0.26, 4); trim(head, collar); decimated(head, few(520)); cut(head, [(V(0.4, 0, 50), unit(V(1, 0, 0.25)))], lambda p: p[2] > 48.4)
    add('Head', head, lambda c, f: 'Hair' if c[2] > 48.6 and (c[0] - 0.4) + (c[2] - 50) * 0.25 < 0 and abs(c[1]) < 5.3 else 'Skin')
    def face(bm):
        for k in (-1, 1): hull(bm, [(6.95, k * 1.6, 52.5, (0.55, 0.8, 0.55)), (6.2, k * 3.3, 52.5, (0.55, 0.65, 0.5))], 6)
    def hair(bm):
        for k in (-1, 1):
            hull(bm, [(8.3, k * 0.6, 49.9, (1.1, 1.1, 1.25)), (7.5, k * 3, 49, (1.2, 1.2, 1.45))], n(8)); hull(bm, [(7.5, k * 3, 49, (1.2, 1.2, 1.45)), (5.8, k * 5.6, 48, 1.05)], n(8)); hull(bm, [(5.8, k * 5.6, 48, 1.05), (5.2, k * 7.2, 50.2, 0.45)], n(6))
            if fine: hull(bm, [(8, k * 0.9, 53.5, 0.6), (6.4, k * 4.4, 54.4, 0.6)], 5); hull(bm, [(2.8, k * 5, 52.6, 0.7), (3.4, k * 5.1, 48.8, 0.55)], 5)
    if mid: add('Eyes', solid('Eyes', face), 'Eye')
    add('Whiskers', solid('Whiskers', hair), 'Hair')
    if fine: add('Mouth', solid('Mouth', lambda bm: hull(bm, [(7.9, -1.5, 47.4, 0.35), (8.1, 0, 47.6, 0.35), (7.9, 1.5, 47.4, 0.35)], 4)), 'Dark')
    ax = unit(V(0.1, 0, 1)); c = V(1.0, 0, 55.2); m = n(18, 8); oval = lambda bm, h, r, lift=0.0: [bm.verts.new(B(c + ax * h + V(r * 1.06 * math.cos(a), r * math.sin(a), lift * max(0, math.cos(a))))) for a in (math.tau * i / m for i in range(m))]
    add('Band', solid('Band', lambda bm: loft(bm, [oval(bm, 0, 6.2), oval(bm, 3.2, 6.4)])), 'Band')
    crown = [(3.1, 6.5, 0), (4.4, 8.4, 0.6), (6, 9.5, 1.6), (7.2, 9, 2), (8, 6.6, 1.9), (8.3, 3, 1.2)] if fine else [(3.1, 6.5, 0), (5.6, 9.4, 1.4), (7.4, 8.4, 2)]
    add('Cap', solid('Cap', lambda bm: loft(bm, [oval(bm, h, r, q) for h, r, q in crown])), 'Cap')
    def visor(bm): shell(bm, lambda u, v, r: c + V((6.1 + 3.4 * v * math.cos(u * 0.8)) * math.cos(u) * 1.05, (6.1 + 2.6 * v) * math.sin(u), 0.7 - 1.1 * v * math.cos(u) + r), np.linspace(-1.25, 1.25, (11, 7, 5)[level]), np.linspace(0, 1, 3 if fine else 2), 0.5)
    add('Visor', solid('Visor', visor), 'Visor')
    def braid(bm):
        for h, r in ((0.5, 0.42), (3.1, 0.5)) if fine else ((3.1, 0.6),):
            q = [c + ax * h + V(6.75 * math.cos(a), 6.4 * math.sin(a), 0) for a in (math.tau * i / m for i in range(m))]; loft(bm, [ring(bm, p, q[(i + 1) % m] - q[i - 1], r, 4, up=(0.1, 0.2, 0.97)) for i, p in enumerate(q)], closed=True)
        star = [(1.0 if i % 2 else 2.3) for i in range(10)]; o = c + ax * 5.6 + V(9.6, 0, 1.2); d = unit(V(1, 0, 0.12)); up = unit(V(-0.12, 0, 1))
        rim = [bm.verts.new(B(o + (up * math.cos(math.pi * i / 5 + math.pi) * -1 + V(0, 1, 0) * math.sin(math.pi * i / 5)) * r)) for i, r in enumerate([2.4 if i % 2 == 0 else 1.05 for i in range(10)])]
        f, b = bm.verts.new(B(o + d * 1.1)), bm.verts.new(B(o - d * 0.8))
        for i in range(10): bm.faces.new((rim[i], rim[(i + 1) % 10], f)); bm.faces.new((rim[(i + 1) % 10], rim[i], b))
    if mid: add('Badge', solid('Badge', braid), 'Gold')
    else: add('Badge', solid('Badge', lambda bm: hull(bm, [ball(c + ax * 5.6 + V(9.4, 0, 1.2), 1.8)], 4)), 'Gold')

    # hands and boots
    for k, t in ((-1, 'R'), (1, 'L')):
        f = trim(fused('Glove' + t, fist(k), 0.3, 3), whole); add('Glove' + t, decimated(f, few(380)), 'Glove')
        if mid: add('Knuckles' + t, solid('Knuckles' + t, lambda bm: hull(bm, [ball(arm(29 + (s - 29) * 0.86, x, 3.5, k), 0.9) for s in (33, 34.6) for x in (-3.7, 3.7)], n(6))), 'Knuckle')
        legs = [[(0.4, k * 5, 23, 5.2), (0.8, k * 7.2, 13, 4.6)]]; add('Slacks' + t, decimated(fused('Slacks' + t, legs, 0.5, 2), few(110)), 'Slacks')
        boot = [[(0.7, k * 7.4, 13.4, (4.7, 4.6, 1.2)), (0.2, k * 7.7, 7, (3.9, 3.8, 2))], [(0.2, k * 7.7, 7, (3.9, 3.8, 2)), (-0.2, k * 7.8, 3, (3.9, 3.6, 2))], [(-0.5, k * 7.8, 2.9, (3.8, 3.6, 2)), (6.8, k * 8.2, 2.5, (3.3, 3.8, 1.9))], [(7, k * 8.2, 2.7, (3.2, 3.7, 2.3))]]
        add('Boot' + t, decimated(fused('Boot' + t, boot, 0.32, 2), few(260)), 'Boot')
        if mid:
            sole = solid('Sole' + t, lambda bm: (hull(bm, [(-1.8, k * 7.8, 0.8, (3.1, 3.6, 0.8)), (0.8, k * 7.8, 0.8, (3.1, 3.4, 0.8))], 12), hull(bm, [(3.8, k * 8.1, 0.8, (3.1, 4, 0.7)), (7.6, k * 8.3, 0.8, (3.4, 4, 0.7))], 12))); add('Sole' + t, decimated(sole, few(90)), 'Sole')
            add('Greave' + t, solid('Greave' + t, lambda bm: (hull(bm, [(4.1, k * 7.5, 11.6, (1.4, 3, 1.2)), (3.2, k * 7.8, 6.2, (1.4, 2.5, 1))], n(8)), hull(bm, [(4.9, k * 7.3, 14.4, (1.6, 3.3, 2.3))], n(8)))), 'Steel')

    # what it holds: the baton, a gas canister, the whistle (right hand); the shotgun (left hand)
    h = HOLD(-1)
    def baton(bm): tube(bm, h - V(8, 0, 0), h + V(23, 0, 0), [(0, 1.2), (0.03, 1.7), (0.1, 1.7), (0.14, 1.25), (0.94, 1.35), (1, 0.9)] if fine else [(0, 1.5), (1, 1.4)], n(8)); tube(bm, h + V(6.4, 0, 0), h + V(6.4, 0, 0) + AN * V(1, -1, 1) * -6.4, [(0, 1), (0.8, 1), (0.85, 1.5), (1, 1.4)] if fine else [(0, 1), (1, 1.2)], n(7))
    add('Baton', solid('Baton', baton), 'Baton')
    add('Canister', solid('Canister', lambda bm: tube(bm, h - V(7.6, 0, 0), h + V(9.4, 0, 0), [(0, 2.7), (0.06, 3.2), (0.94, 3.2), (1, 2.6)], n(11, 6))), 'Gas')
    add('Cap2', solid('Cap2', lambda bm: (tube(bm, h + V(9.2, 0, 0), h + V(12.2, 0, 0), [(0, 1.9), (1, 1.7)], n(8)), hull(bm, [ball(h + V(12, 0, 0), 0.7), ball(h + V(11.4, 0, 3) , 0.55), ball(h + V(6.4, 0, 4.4), 0.5)], 4))), 'GasTop')
    if mid: add('Whistle', solid('Whistle', lambda bm: (hull(bm, [ball(h + V(6, 0, 0), 1.9)], n(8)), hull(bm, [ball(h + V(6.6, 0, 0.8), 0.9), ball(h + V(6.6, 0, 0.8) + AD * V(1, -1, 1) * 3.4, 0.75)], 5))), 'Whistle')
    g = lambda s, x, nn=-1.0: arm(s, x, nn, 1)
    def gun(bm):
        tube(bm, g(37, 7.4), g(63, 7.4), [(0, 1.35), (0.96, 1.3), (0.965, 1.65), (1, 1.6)] if fine else [(0, 1.4), (1, 1.4)], n(8)); tube(bm, g(37, 4.9), g(59, 4.9), [(0, 1.1), (1, 1.1)], n(7)); hull(bm, [ball(g(s, x, -1 + q), 0.8) for s in (28, 38.4) for x in (5, 8) for q in (-1, 1)], 5)
        if fine: hull(bm, [ball(g(62, 9), 0.4), ball(g(60.4, 8.6), 0.4)], 4)
    def wood(bm): hull(bm, [ball(g(33.6, 5), 1.3), ball(g(34.4, -3.4), 1.5)], n(7)); hull(bm, [ball(g(28.6, 6.4), 1.5), ball(g(18, 5.8), (2.6, 1.1, 1.6)), ball(g(17.6, 8), 1.2)], n(7))
    add('Gun', solid('Gun', gun), 'Gun'); add('Stock', solid('Stock', wood), 'Wood')
    add('Pump', solid('Pump', lambda bm: tube(bm, g(44, 5), g(52.4, 5), [(0, 1.8), (0.08, 2.1), (0.3, 1.9), (0.5, 2.1), (0.7, 1.9), (0.92, 2.1), (1, 1.8)] if fine else [(0, 2), (1, 2)], n(8))), 'Wood')
    def burst(bm):
        o = g(65, 7.4); x, y = V(1, 0, 0), AN; tip = bm.verts.new(B(o + AD * 11)); tail = bm.verts.new(B(o - AD * 1.5)); pts = [bm.verts.new(B(o + AD * (2.6 if i % 2 else 1) + (x * math.cos(math.tau * i / 12) + y * math.sin(math.tau * i / 12)) * (2 if i % 2 else 5.6))) for i in range(12)]
        for i in range(12): bm.faces.new((pts[i], pts[(i + 1) % 12], tip)); bm.faces.new((pts[(i + 1) % 12], pts[i], tail))
    add('Flash', solid('Flash', burst), 'Flash')

    bpy.data.objects.remove(whole); held = [out[p] for p in ('Baton', 'Canister', 'Cap2', 'Whistle', 'Gun', 'Stock', 'Pump', 'Flash') if p in out]; guard = shield(names, level, n); body = [o for o in out.values() if o not in held]; out.update(guard)
    for name, o in out.items():
        for f in o.data.polygons: f.use_smooth = True
        o.data.set_sharp_from_angle(angle=math.radians(38)); weigh(o, bones_of(name))
    occlusion(body); occlusion(held, floor=0.6); occlusion(list(guard.values()), floor=0.55)
    return out


# --- the skeleton ---
def skeleton():
    s = dict(pelvis=(None, V(0, 0, 21.5), V(0, 0, 26)), spine=('pelvis', V(0, 0, 26), V(0, 0, 33)), chest=('spine', V(0, 0, 33), V(0, 0, 44)), head=('chest', V(-0.4, 0, 45), V(1.4, 0, 55)))
    for k, t in ((1, 'L'), (-1, 'R')):
        s['uarm' + t] = ('chest', arm(0, k=k), arm(UP, k=k)); s['farm' + t] = ('uarm' + t, arm(UP, k=k), arm(UP + FORE, k=k)); s['fist' + t] = ('farm' + t, arm(UP + FORE, k=k), arm(UP + FORE + HAND, k=k))
        s['thigh' + t] = ('pelvis', V(0, k * 5.6, 21), V(0.8, k * 7.2, 12.8)); s['shin' + t] = ('thigh' + t, V(0.8, k * 7.2, 12.8), V(0, k * 7.8, 4.4)); s['foot' + t] = ('shin' + t, V(0, k * 7.8, 4.4), V(8, k * 8.2, 1.4))
        s['front' + t] = ('pelvis', V(6, k * 6, 25), V(9, k * 7, 9)); s['back' + t] = ('pelvis', V(-6, k * 6, 25), V(-9, k * 7, 9))   # the coat's skirts
    s['pump'] = ('fistL', arm(44, 5), arm(52, 5)); s['shield'] = (None, V(GX, 0, 26), V(GX, 0, 40)); return s


def torso_rule(p):
    a, b = smooth(23, 28, p[2]), smooth(29, 37, p[2]); return dict(pelvis=1 - a, spine=a * (1 - b), chest=a * b)


def coat_rule(p):
    t = 'L' if p[1] > 0 else 'R'; w = smooth(-3.2, 3.2, abs(p[1]) - 14.6 + max(0, 36 - p[2]) * 0.12)
    if w <= 0: return torso_rule(p)
    s = on_arm(p); e = smooth(UP - 2.8, UP + 2.8, s); r = {'uarm' + t: w * (1 - e), 'farm' + t: w * e}
    if w < 1: r['chest'] = 1 - w
    return r


def skirt_rule(p):
    t = 'L' if p[1] > 0 else 'R'; h = smooth(25.6, 18, p[2]); q = smooth(6, -6, p[0]); return {'pelvis': 1 - h, 'front' + t: h * (1 - q), 'back' + t: h * q}


def bones_of(piece):
    t = piece[-1]
    if piece == 'Coat': return coat_rule
    if piece[:4] == 'Cuff': return 'farm' + t
    if piece[:5] == 'Skirt': return skirt_rule
    if piece in ('Belt', 'Strap', 'Buckle', 'Buttons', 'Lapels', 'Cord', 'Pouches') or piece[:6] == 'Ribbon': return torso_rule
    if piece in ('Collar', 'Tabs'): return 'chest'
    if piece in ('Boards', 'Fringe'): return lambda p: {'chest': 0.62, 'uarm' + ('L' if p[1] > 0 else 'R'): 0.38}
    if piece == 'Head': return lambda p: dict(chest=1 - smooth(44.5, 48, p[2]), head=smooth(44.5, 48, p[2]))
    if piece in ('Eyes', 'Whiskers', 'Mouth', 'Band', 'Cap', 'Visor', 'Badge'): return 'head'
    if piece[:5] == 'Glove': return lambda p: (lambda h: {'farm' + t: 1 - h, 'fist' + t: h})(smooth(26.4, 29.4, on_arm(p)))
    if piece[:8] == 'Knuckles': return 'fist' + t
    if piece[:6] == 'Slacks': return lambda p: (lambda a, b: {'pelvis': 1 - a, 'thigh' + t: a * (1 - b), 'shin' + t: a * b})(smooth(24, 19, p[2]), smooth(15, 10.5, p[2]))
    if piece[:4] in ('Boot', 'Sole'): return lambda p: {'foot' + t: 1 - smooth(4.4, 7, p[2]), 'shin' + t: smooth(4.4, 7, p[2])}
    if piece[:6] == 'Greave': return 'shin' + t
    if piece in ('Baton', 'Canister', 'Cap2', 'Whistle'): return 'fistR'
    if piece in ('Gun', 'Stock', 'Flash'): return 'fistL'
    return 'pump' if piece == 'Pump' else 'shield'


BONES = skeleton()


# --- the poses ---
def pose(root, hips, lean, yaw, roll, head, fists, elbows, bars, grips, feet, guard, tails, pump, aim):
    """fists: where the bar in each hand is; bars: which way it points out of the thumb's side; grips: how far each hand is on the shield's
    grip instead; guard: the shield's slide and turn; tails: the skirts blown back, sideways; aim: how far the left wrist bends to level the gun, and where at."""
    P = Pose(BONES); P.set('pelvis', turn(*hips), root); P.set('spine', turn(lerp(hips[0], lean, 0.55), lerp(hips[1], yaw, 0.5), roll * 0.5)); P.set('chest', turn(lean, yaw, roll)); P.set('head', turn(*head))
    P.set('shield', turn(*guard[3:]), guard[:3])
    for k, t in ((1, 'L'), (-1, 'R')):
        i = 0 if k > 0 else 1; f = lerp(fists[i], P.spot('shield', V(GX, k * 5, 26)), grips[i]); bar = unit(lerp(bars[i], P.rot['shield'] @ V(0, 0, 1), grips[i])); d = unit(f - P.spot('chest', arm(0, k=k)))
        for _ in range(4):
            to = unit(lerp(d, unit(V(*aim[1])), aim[0])) if k > 0 else d; h = np.cross(bar, to) * k
            d = limb(P, 'uarm' + t, 'farm' + t, f - to * HAND + unit(h - to * np.dot(h, to)), V(*elbows[i]), V(-1, 0, 0))
        d = unit(lerp(d, unit(V(*aim[1])), aim[0])) if k > 0 else d
        P.set('fist' + t, frame(d, np.cross(bar, d) * k) @ frame(AD * V(1, k, 1), AN * V(1, k, 1)).T)
        x, y, z, pitch = feet[i]; ankle = V(x, k * 7.8 + y, 4.4 + z) + (turn(pitch) @ V(-5.6, 0, 0) + V(5.6, 0, 0)) * (1 if pitch > 0 else 0)
        limb(P, 'thigh' + t, 'shin' + t, ankle, V(1, k * 0.16, 0.1), V(1, 0, 0)); P.set('foot' + t, turn(pitch, k * 0.12))
        thigh = P.rot['thigh' + t] @ V(0, 0, -1); a = math.atan2(thigh[0], -thigh[2])
        P.set('front' + t, turn(-0.95 * max(0, a) + 0.4 * tails[0], 0, k * 0.1 + tails[1])); P.set('back' + t, turn(-0.8 * min(0, a) + tails[0], 0, k * 0.1 + tails[1]))
    P.set('pump', P.rot['fistL'], P.rot['fistL'] @ (AD * -pump * 7)); return P


STAND = dict(root=(0, 0, -0.8), hips=(0.02, 0, 0), lean=0.12, yaw=0.08, roll=0.0, head=(-0.16, 0), fists=[(16, 8, 26), (11.5, -20.5, 31)], elbows=[(-0.5, 1, -0.5), (-0.7, -1, -0.4)], bars=[(0, 0, 1), (0.62, -0.12, 0.78)], grips=[1.0, 0.0],
             feet=[(1.5, 0.8, 0, 0), (-1.5, -0.8, 0, 0)], guard=(0, 0, 0, 0, 0, 0), tails=(0.0, 0.0), pump=0.0, aim=(0.0, (1, 0, -0.1)))
def with_(p, **k): return {**p, **k}


def idle(u):
    """At the ready; twice a breath the baton raps the shield's edge."""
    b = math.sin(math.tau * u); p = dict(STAND); rap = max(0, 1 - abs(u - 0.5) / 0.09) + max(0, 1 - abs(u - 0.75) / 0.09)
    p['lean'] += 0.015 * b; p['root'] = (0, 0, -0.8 + 0.25 * b); p['fists'] = [p['fists'][0], (11.5 + 1.5 * rap, -20.5 + 2 * rap, 31 + 0.7 * b)]; p['bars'] = [(0, 0, 1), (0.62 + 0.3 * rap, -0.12 + 0.3 * rap, 0.78 - 0.45 * rap)]
    p['guard'] = (-0.5 * rap, 0, 0.2 * b, 0, 0, 0); p['head'] = (-0.16 + 0.03 * rap, 0); return p


def walk(u):
    p = dict(STAND); a = math.tau * u; s = math.cos(a)  # (s 1: the left foot ahead)
    p['feet'] = [stride(u, 9, 4.6, 0.5), stride(u + 0.5, 9, 4.6, 0.5)]; p['root'] = (0, 1.4 * math.sin(a), -1.7 - 0.8 * math.cos(2 * a)); p['hips'] = (0.05, -0.12 * s, -0.05 * math.sin(a))
    p['lean'] = 0.17 + 0.02 * math.cos(2 * a); p['yaw'] = 0.06 + 0.1 * s; p['roll'] = 0.06 * math.sin(a); p['head'] = (-0.14, 0.02 * s); p['fists'] = [p['fists'][0], (11 + 3 * s, -21, 30.5 + 1.2 * math.cos(2 * a))]
    p['guard'] = (0.8 * math.cos(2 * a), 0.9 * math.sin(a), 0.7 - 0.9 * math.cos(2 * a), 0.02 * math.cos(2 * a), 0, 0.035 * math.sin(a)); p['tails'] = (0.12 + 0.05 * math.cos(2 * a + 1), 0.05 * math.sin(a)); return p


COILED = with_(STAND, root=(-6, -0.5, -5.4), hips=(0.2, -0.15, 0), lean=0.52, yaw=-0.42, roll=0.05, head=(0.2, 0.05), fists=[(16, 8, 26), (-9, -22, 41)], elbows=[(-0.6, 1, -0.4), (-1, -0.6, 0.2)], bars=[(0, 0, 1), (-0.45, -0.3, 0.85)],
               feet=[(5, 1.4, 0, 0), (-12, -1.6, 0, 0.45)], guard=(-6, 0, -1.2, 0.13, 0, 0), tails=(-0.05, 0))
CHARGE = with_(STAND, root=(5, 0, -4.2), hips=(0.4, -0.1, 0), lean=0.74, yaw=-0.34, roll=0.0, head=(0.34, 0.02), fists=[(20, 8, 26), (-6, -22, 27)], elbows=[(-0.4, 1, -0.2), (-1, -0.7, 0.3)], bars=[(0, 0, 1), (-0.75, -0.35, 0.5)], guard=(4.5, 0, 0.6, 0.2, 0, 0), tails=(0.75, 0))
LOW = with_(STAND, root=(-0.5, 0, -2.6), hips=(0.16, 0.05, 0), lean=0.5, yaw=0.3, roll=0.06, head=(0.34, 0.1), fists=[(9, 22, 22), (9, -18, 20)], elbows=[(-0.8, 0.8, 0), (-0.8, -1, 0)], bars=[(0, 0, 1), (0.85, 0, -0.45)], feet=[(4, 1.5, 0, 0), (-5, -1.4, 0, 0.2)],
            guard=(-14, 24, -1.6, 0.0, 1.15, 0.16))
DAZED = with_(LOW, root=(0, 0, -3), hips=(0.1, 0, 0), lean=0.34, yaw=0.05, roll=0.0, head=(0.42, 0), fists=[(4, 26, 21), (5, -21, 14)], bars=[(0, 0, 1), (0.6, -0.3, -0.75)], feet=[(3, 2.2, 0, 0), (-2, -2.2, 0, 0)], guard=(-21, 28, -1.6, 0.1, 1.45, 0.2))
COCKED = with_(STAND, root=(-2.6, 0, -1.8), hips=(0, -0.2, 0), lean=-0.08, yaw=-0.55, roll=0.06, head=(0.02, 0), fists=[(16, 8, 26), (-10, -21, 52)], elbows=[(-0.5, 1, -0.5), (-0.5, -1, -0.1)], bars=[(0, 0, 1), (-0.3, -0.1, 1)], feet=[(5, 0.8, 0, 0), (-7, -1.2, 0, 0.25)], guard=(-1.5, 0, 0, -0.04, 0, 0))
PIN = with_(STAND, lean=0.06, yaw=0.12, head=(0.22, -0.08), fists=[(16, 8, 26), (13.5, -5, 44)], elbows=[(-0.5, 1, -0.5), (-0.4, -1, -0.5)], bars=[(0, 0, 1), (0.1, 0.35, 0.95)])
LOBBED = with_(STAND, root=(3, 0, -2.6), hips=(0.1, 0.15, 0), lean=0.42, yaw=0.45, roll=0, head=(0.12, 0), fists=[(16, 8, 26), (22, -12, 51)], elbows=[(-0.5, 1, -0.5), (0, -1, -0.4)], bars=[(0, 0, 1), (0.7, 0.2, 0.6)], feet=[(5, 0.8, 0, 0), (-7, -1.2, 0, 0.6)], guard=(1, 0, -0.6, 0.05, 0, 0))
AIMED = with_(STAND, root=(-0.6, 0, -1.6), hips=(0.04, 0.05, 0), lean=0.14, yaw=-0.3, roll=-0.03, head=(0.14, 0.04), fists=[(18, 11, 45), (14, -8, 27)], elbows=[(-0.4, 1, -0.5), (-0.6, -1, -0.4)], bars=[(0.1, 0, 1), (0, 0, 1)], aim=(1.0, (1, -0.04, -0.12)), grips=[0.0, 1.0], feet=[(5, 1, 0, 0), (-6, -1.2, 0, 0.1)], guard=(0, 0, -1.2, 0, 0, 0))
KICKED = with_(AIMED, root=(-2.8, 0, -1.8), lean=-0.04, yaw=0.0, roll=0.05, head=(0.0, 0.02), fists=[(11, 12.5, 48), (14, -8, 27)], bars=[(-0.5, 0, 0.85), (0, 0, 1)], aim=(1.0, (1, 0, 0.5)), guard=(-1.4, 0, -1, -0.05, 0, 0))
BLOWN = with_(STAND, root=(0.4, 0, -0.6), lean=-0.02, yaw=0.16, head=(-0.12, 0), fists=[(16, 8, 26), (14.6, -4, 45.4)], elbows=[(-0.5, 1, -0.5), (-0.1, -1, -0.3)], bars=[(0, 0, 1), (0.1, 0.5, 0.85)])


def coil(u):
    p = blend(STAND, COILED, smooth(0, 0.45, u)); q = max(0, u - 0.4) / 0.6; paw = math.sin(q * math.tau * 2) * (1 if q > 0 else 0)  # its back foot paws the floor
    p['feet'][1] = (p['feet'][1][0] - 2.4 * paw, p['feet'][1][1], 1.4 * max(0, paw), p['feet'][1][3]); p['root'] = (p['root'][0] - 1.2 * q, *p['root'][1:]); return p
def charge(u):
    p = dict(CHARGE); a = math.tau * u; p['feet'] = [stride(u, 11, 6.5, 0.9), stride(u + 0.5, 11, 6.5, 0.9)]; p['root'] = (5, 1.2 * math.sin(a), -4.4 - 1.0 * math.cos(2 * a)); p['hips'] = (0.4, -0.1 - 0.16 * math.cos(a), 0)
    p['guard'] = (4.5 + 0.5 * math.cos(2 * a), 0.7 * math.sin(a), 1.2 - 0.9 * math.cos(2 * a), 0.2, 0, 0.03 * math.sin(a)); p['tails'] = (0.75 + 0.12 * math.sin(2 * a), 0.08 * math.sin(a)); return p
def daze(u):
    a = math.tau * u; s, c = math.sin(a), math.cos(a); p = dict(DAZED); p['root'] = (1.2 * c, 2.2 * s, -3 - 0.4 * abs(s)); p['roll'] = 0.16 * s; p['lean'] = 0.34 + 0.08 * c; p['yaw'] = 0.05 + 0.08 * c; p['head'] = (0.42 + 0.14 * math.sin(a + 1), 0.24 * math.cos(a + 1), 0.24 * math.sin(a + 0.5))
    p['fists'] = [DAZED['fists'][0], (5 + 2 * c, -21 + 1.6 * s, 14)]; p['guard'] = (-21, 28 + 0.8 * s, -1.6, 0.1, 1.45, 0.2 + 0.05 * s); return p
def pant(u): b = math.sin(math.tau * u); p = dict(LOW); p['lean'] += 0.05 * b; p['root'] = (-0.5, 0, -2.6 - 0.5 * b); p['fists'] = [LOW['fists'][0], (9, -18, 20 - 0.8 * b)]; p['head'] = (0.34 - 0.06 * b, 0.1); return p
def lob(u):
    if u < 0.34: return blend(STAND, PIN, smooth(0, 0.24, u))
    if u < 0.86: p = blend(PIN, COCKED, smooth(0.34, 0.7, u)); return p
    return blend(COCKED, LOBBED, smooth(0.86, 1, u))
def fire(u):
    """From the shot: the kick up, the pump racked with a jerk, level again."""
    k = smooth(0, 0.08, u) * (1 - smooth(0.12, 0.5, u)); p = blend(AIMED, KICKED, k); p['pump'] = smooth(0.34, 0.5, u) * (1 - smooth(0.56, 0.72, u)); p['bars'] = [tuple(V(*p['bars'][0]) + V(-0.2, 0, 0) * p['pump']), p['bars'][1]]; return p
def blow(u): b = math.sin(math.tau * u); p = dict(BLOWN); p['lean'] += 0.03 * b; p['head'] = (-0.12 + 0.04 * b, 0); p['root'] = (0.4, 0, -0.6 + 0.3 * b); return p


for q in (STAND, LOW, DAZED, COCKED, PIN, LOBBED, AIMED, KICKED, BLOWN, COILED, CHARGE): q['head'] = tuple(q['head']) + (0.0,) * (3 - len(q['head']))
def three(fn): return lambda u: (lambda p: with_(p, head=tuple(p['head']) + (0.0,) * (3 - len(p['head']))))(fn(u))


CLIPS = [('Idle', idle, 16, True), ('Walk', walk, 16, True), ('Wind', coil, 14, False), ('Charge', charge, 10, True), ('Dazed', daze, 14, True), ('Low', pant, 8, True), ('Gas', lob, 16, False), ('Fire', fire, 12, False), ('Whistle', blow, 6, True)]  # name, pose(0-1), frames, loops
CLIPS = [(name, three(fn), frames, loops) for name, fn, frames, loops in CLIPS]

if __name__ == '__main__': make('RiotCaptain', BONES, build, CLIPS, pose)

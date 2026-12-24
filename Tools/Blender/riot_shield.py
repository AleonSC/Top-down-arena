"""Models, rigs and animates the Riot Shield (the officer and its shield) in Blender: writes RiotShield.blend, which export.py turns into the
game's mesh.
  python Tools/Blender/riot_shield.py        then  python Tools/Blender/export.py Tools/Blender/RiotShield.blend
Running it again overwrites RiotShield.blend: once that has been edited by hand, only export.py is needed.
A prison officer in riot gear, 52 tall (its radius is 23), both hands on a steel shield 74 wide with its sides folded back; its baton hangs on
its belt until the shield breaks."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from figure import *

# --- the materials; the game gives them their colours of the moment (Game/Views/Models/RiotShieldModel.cs) ---
BARS = [f'N{k}{i}' for k in range(2) for i in range(7)]  # its unit number: seven bars a digit, those of its number shown
MATS = dict(Fatigue=(0.1, 0.17, 0.36), Plate=(0.04, 0.055, 0.1), Trim=(0.12, 0.15, 0.24), Visor=(0.3, 0.62, 0.95), Shine=(0.95, 0.98, 1.0), Dark=(0.02, 0.02, 0.025), Patch=(0.85, 0.85, 0.75), Glove=(0.03, 0.03, 0.04),
            Boot=(0.025, 0.025, 0.03), Sole=(0.06, 0.06, 0.065), Leather=(0.05, 0.035, 0.03), Grip=(0.03, 0.03, 0.035), Steel=(0.55, 0.6, 0.7), Radio=(0.05, 0.05, 0.06), Lamp=(1.0, 0.2, 0.15), Baton=(0.02, 0.02, 0.025), BatonHip=(0.02, 0.02, 0.025),
            Face=(0.42, 0.58, 0.88), Back=(0.13, 0.18, 0.3), Rim=(0.12, 0.17, 0.3), Rib=(0.3, 0.42, 0.68), Glass=(0.03, 0.06, 0.13), Glint=(0.7, 0.88, 1.0), Stripe=(0.95, 0.62, 0.08), Hazard=(0.03, 0.03, 0.04), Rivet=(0.8, 0.88, 1.0),
            Crack1=(0.03, 0.04, 0.08), Crack2=(0.03, 0.04, 0.08), Crack3=(0.03, 0.04, 0.08), **{b: (0.05, 0.08, 0.17) for b in BARS})
SHINE = dict(Plate=(0.45, 0.1), Visor=(0.08, 0.1), Boot=(0.35, 0), Glove=(0.5, 0), Steel=(0.3, 1), Face=(0.35, 0.85), Rim=(0.4, 0.8), Rib=(0.35, 0.85), Rivet=(0.3, 1), Baton=(0.3, 0), BatonHip=(0.3, 0), Glass=(0.08, 0))

ARM = Arm(V(0, 11.4, 35.2), V(0, 0.74, -0.673), V(0, 0.673, 0.74), 11.6, 11.6, 4.9, 0.7)
arm, on_arm, fist = ARM.at, ARM.along, ARM.fist
SX, FOLD, WING, HALF, LO, HI = 31.0, 20.0, 0.44, 38.0, 3.5, 43.5  # the shield: how far ahead, where its sides fold, by how much, half its width along it, its foot and top
GX, GY, GZ = 25.4, 11.5, 25.0                                     # its grips
HIP, ANKLE, FOOT = 5.0, 4.0, 6.4                                  # the legs: hips and feet this far to the side
SLIT = (31.5, 38.5, 13.0)                                         # its window: from, to, half its width


def on_shield(y, z, r=0.0):
    """A place on it: y along it (to its left), z up, r out from its face."""
    a = abs(y); s = 1 if y > 0 else -1; w = max(0, a - FOLD); bend = WING * smooth(FOLD - 0.6, FOLD + 0.6, a)
    x = SX - 0.9 * (min(a, FOLD) / FOLD) ** 2 - w * math.sin(WING); q = min(a, FOLD) + w * math.cos(WING)
    return V(x + r * math.cos(bend), s * (q + r * math.sin(bend)), z)


def edge(y, z):
    """Its outline: lower at the sides, the corners cut."""
    a = abs(y); top = HI - 3.2 * smooth(FOLD, HALF, a) - 3.4 * smooth(HALF - 4.2, HALF, a); low = LO + 2.8 * smooth(HALF - 4.2, HALF, a); return low + (z - LO) * (top - low) / (HI - LO)


def fatigue_parts():
    p = [[(0, 0, 31.5, (6, 8.6, 7))], [(0.4, 0, 24.4, (6, 7.4, 4))], [(0, 0, 19.8, (6, 7.6, 3.4))], [(-0.4, 0, 38.4, (4, 4.6, 2.2)), (-0.4, 0, 35, (5, 6.4, 3))]]
    return p + mirrored([
        [(-0.2, 5, 35, 3.4), (0, 11.2, 34.8, 4.1)], [ball(arm(-0.6), 4.9), ball(arm(3.4), 4.5)], [ball(arm(3), 4.4), ball(arm(10.6), 3.8)], [ball(arm(10.6), 3.9), ball(arm(13), 4)], [ball(arm(12.8), 3.9), ball(arm(21), 3.4)],
        [(0, 4.6, 18.8, 4.7), (0.8, 5.5, 11.8, 4)], [(0.8, 5.5, 11.8, 3.9), (0.1, 5.9, 8.8, 3.1)],
    ])


def vest_parts():
    return [[(0.3, 0, 32, (7.4, 9.2, 5.6))], [(0.7, 0, 26.4, (7.3, 8.6, 3.6))], [(4.6, 0, 31.6, (3.6, 6.4, 4.6))], [(-4.6, 0, 32, (3.4, 6.8, 5.2))]] + mirrored([[(-2.8, 5.2, 37.4, (2.6, 2.6, 1.5)), (2.8, 5.2, 37, (2.6, 2.6, 1.5))]])


def shield(names, level, n):
    out = {}; fine, mid = level == 0, level < 2; z0, z1, zw = SLIT
    ys = (-HALF, -HALF + 4.2, -29, -FOLD, -zw, -6.5, 0, 6.5, zw, FOLD, 29, HALF - 4.2, HALF) if fine else (-HALF, -HALF + 4.2, -FOLD, -zw, zw, FOLD, HALF - 4.2, HALF) if mid else (-HALF, -FOLD, FOLD, HALF)
    vs = (LO, 7, 12, 16, 20, 24, 28, z0, z1, HI) if fine else (LO, 12, 22, z0, z1, HI) if mid else (LO, 23, HI)
    hole = lambda i, j: mid and abs(ys[i] + ys[i + 1]) / 2 < zw and vs[j] == z0; at = lambda y, z, r: on_shield(y, edge(y, z), r)
    face = solid('Shield', lambda bm: shell(bm, at, ys, vs, 1.3, hole))
    def side(c, f):
        s = 1 if c[1] > 0 else -1; nr = G(f.normal * U); d = V(math.cos(WING), s * math.sin(WING), 0) if abs(c[1]) > FOLD else V(1, 0, 0); return 'Face' if np.dot(nr, d) > 0.3 else 'Back'
    paint(face, side, names); out['Shield'] = face
    walk = [(y, LO) for y in ys] + [(HALF, z) for z in vs[1:-1]] + [(y, HI) for y in reversed(ys)] + [(-HALF, z) for z in reversed(vs[1:-1])]; pts = [at(y * 1.02, z + (0.8 if z == HI else -0.8 if z == LO else 0), -0.6) for y, z in walk]; m = len(pts)  # (round the plate's edge, not through it)
    out['Rim'] = paint_(solid('Rim', lambda bm: loft(bm, [ring(bm, p, pts[(i + 1) % m] - pts[i - 1], 1.3, (6, 5, 4)[level], up=(0.9, 0.31, 0.2)) for i, p in enumerate(pts)], closed=True)), 'Rim', names)
    if mid:
        q = [(y, z0) for y in ys if abs(y) <= zw] + [(y, z1) for y in reversed(ys) if abs(y) <= zw]; g = [at(y, z, 0) for y, z in q]
        out['Slit'] = paint_(solid('Slit', lambda bm: loft(bm, [ring(bm, p, g[(i + 1) % len(g)] - g[i - 1], 0.8, 5 if fine else 4, up=(0.9, 0.31, 0.2)) for i, p in enumerate(g)], closed=True)), 'Rim', names)
        inner = [y for y in ys if abs(y) <= zw]
        out['Glass'] = front(solid('Glass', lambda bm: [quad(bm, [at(a, z0, -0.5), at(b, z0, -0.5), at(b, z1, -0.5), at(a, z1, -0.5)]) for a, b in zip(inner, inner[1:])]), 'Glass', names)
        out['Glint'] = front(solid('Glint', lambda bm: [quad(bm, [at(y, z0 + 1, -0.2), at(y + w, z0 + 1, -0.2), at(y + w + 2.6, z1 - 1, -0.2), at(y + 2.6, z1 - 1, -0.2)]) for y, w in ((-10, 2.4), (-6.2, 1))]), 'Glint', names)
        def ribs(bm):  # a rib down each fold, and one across under the window
            for s in (-1, 1): hull(bm, [ball(at(s * FOLD, z, 0.1), (1, 1.5, 0.9)) for z in (LO + 2.2, HI - 2)], n(8))
            for a, b in ((-FOLD + 1, FOLD - 1),): hull(bm, [ball(at(y, 29, -0.2), (1, 0.8, 0.9)) for y in (a, -8, 8, b)], n(8))
        out['Ribs'] = paint_(solid('Ribs', ribs), 'Rib', names)
    bands = [(-HALF + 3, -29, -FOLD - 1.6)[::2] if not fine else (-HALF + 3, -29, -FOLD - 1.6), (-FOLD + 1.6, -6.5, 6.5, FOLD - 1.6) if fine else (-FOLD + 1.6, FOLD - 1.6), (FOLD + 1.6, 29, HALF - 3) if fine else (FOLD + 1.6, HALF - 3)]
    out['Stripe'] = front(solid('Stripe', lambda bm: [quad(bm, [at(a, 7.4, 0.3), at(b, 7.4, 0.3), at(b, 12, 0.3), at(a, 12, 0.3)]) for g_ in bands for a, b in zip(g_, g_[1:])]), 'Stripe', names)
    if mid:
        def slants(bm):
            for g_ in bands:
                y = g_[0] + 0.6
                while y < g_[-1] - 4.4: quad(bm, [at(y, 7.4, 0.4), at(y + 2.3, 7.4, 0.4), at(y + 4.3, 12, 0.4), at(y + 2, 12, 0.4)]); y += 4.7
        out['Hazard'] = front(solid('Hazard', slants), 'Hazard', names)
        hw, hh, th = 2.9, 4.5, 0.85; segs = [(-hw, hh, hw, hh), (-hw, hh, -hw, 0), (hw, hh, hw, 0), (-hw, 0, hw, 0), (-hw, 0, -hw, -hh), (hw, 0, hw, -hh), (-hw, -hh, hw, -hh)]  # (the order of ThugSegs, ThugLook.cs)
        for k in range(2):
            for i, (y0, za, y1, zb) in enumerate(segs):
                cy = -5.2 + 10.4 * k; g_ = 0.25; flat = za == zb
                p = [(y0 + g_, za - th), (y1 - g_, za - th), (y1 - g_, za + th), (y0 + g_, za + th)] if flat else [(y0 - th, zb + g_), (y0 + th, zb + g_), (y0 + th, za - g_), (y0 - th, za - g_)]
                out[f'N{k}{i}'] = front(solid(f'N{k}{i}', lambda bm: quad(bm, [at(cy + a, 20.6 + b, 0.35) for a, b in p])), f'N{k}{i}', names)
    # the damage, a third more of it at a time: a star where a shot landed, then cracks that run on to the edges
    star = lambda y, z, r, k, a0: [[(y, z), (y + math.cos(a) * r * 0.5 + 0.5, z + math.sin(a) * r * 0.5), (y + math.cos(a + 0.25) * r, z + math.sin(a + 0.25) * r)] for a in (a0 + math.tau * i / k for i in range(k))]
    marks = [star(27.5, 30, 5.2, 5, 0.4) + [[(27.5, 30), (31, 24.5), (29.4, 20.5), (32.4, 16)]],
             star(-14.5, 17.5, 5.6, 6, 0.1) + [[(-14.5, 17.5), (-19, 23), (-17.6, 27), (-23.5, 32.5), (-22, 36), (-26, 41)]],
             star(12.6, 24, 6.4, 6, 0.8) + star(-29, 19, 4.6, 5, 0) + [[(12.6, 24), (15.8, 29.4), (14.4, 33), (18, 37.6), (16.4, 42)], [(12.6, 24), (8.8, 17.6), (10.4, 14.6), (6, 9), (7.2, 5)]]]
    for i, lines in enumerate(marks[:3 if mid else 0]):
        def cracks(bm):
            for line in lines if fine else lines[::1 if len(lines) < 4 else 2] + lines[-1:]:
                w = [0.75 * (1 - 0.75 * j / (len(line) - 1)) for j in range(len(line))]; L, Rr = [], []
                for j, p in enumerate(line):
                    d = unit(V(*line[min(j + 1, len(line) - 1)]) - V(*line[max(0, j - 1)])); L.append((p[0] - d[1] * w[j], p[1] + d[0] * w[j])); Rr.append((p[0] + d[1] * w[j], p[1] - d[0] * w[j]))
                for j in range(len(line) - 1): quad(bm, [at(y, z, 0.45) for y, z in (Rr[j], Rr[j + 1], L[j + 1], L[j])])
        out[f'Cracks{i + 1}'] = front(solid(f'Cracks{i + 1}', cracks), f'Crack{i + 1}', names)
    if fine: out['Rivets'] = paint_(solid('Rivets', lambda bm: [hull(bm, [ball(at(y, z, 0.1), 0.6)], 5) for y, z in [(s * 34.6, z) for s in (-1, 1) for z in (15, 24, 33)] + [(s * 22.8, z) for s in (-1, 1) for z in (15, 24, 33, 40)] + [(s * 17.2, z) for s in (-1, 1) for z in (15, 40)] + [(0, 41.3)]]), 'Rivet', names)
    if mid:
        grips = lambda bm: [(tube(bm, V(GX, y, GZ - 5), V(GX, y, GZ + 5), [(0, 0.95), (1, 0.95)], n(7)), pipe(bm, [V(GX, y, GZ - 4.7), V(SX - 1.8, y, GZ - 5.6)], 0.95, 4), pipe(bm, [V(GX, y, GZ + 4.7), V(SX - 1.8, y, GZ + 5.6)], 0.95, 4)) for y in (-GY, GY)]
        out['Grips'] = paint_(solid('Grips', grips), 'Grip', names)
    return out


def paint_(ob, mat, names): paint(ob, mat, names); return ob
def quad(bm, pts): return bm.faces.new([bm.verts.new(B(p)) for p in pts])
def front(ob, mat, names):
    """Its faces all turned ahead."""
    for f in ob.data.polygons:
        if G(f.normal * U)[0] < 0: f.flip()
    return paint_(ob, mat, names)


def build(level):
    """Every piece at rest, name -> object, for one level of detail: 0 close up, 1 at play size, 2 far off."""
    out = {}; fine, mid = level == 0, level < 2; k0 = (1, 0.42, 0.16)[level]; few = lambda t: max(16, int(t * k0)); n = lambda full, least=4: max(least, round(full * (1, 0.7, 0.45)[level]))
    names = {m: material(m, c, *SHINE.get(m, (0.75, 0)), glow=1.5 if m == 'Lamp' else 0.25 if m == 'Visor' else 0) for m, c in MATS.items()}
    def add(name, ob, mat): paint(ob, mat, names); out[name] = ob; return ob

    # riot fatigues under an armoured vest
    body = fused('Fatigues', fatigue_parts(), 0.4, 5); vest = fused('Vest', vest_parts(), 0.4, 3); skin = tree(vest)
    whole = twin(body); trim(body, vest, 0.5); add('Fatigues', decimated(body, few(1500)), 'Fatigue'); add('Vest', decimated(vest, few(430)), 'Plate')
    face = lambda y, z, s=1: G(skin.ray_cast(B((s * 40, y, z)), Vector((0, s, 0)))[0])
    if mid:
        def plates(bm):  # the chest plate in two, the belly in bands
            for k in (-1, 1): hull(bm, [ball(face(k * y, z) + V(-0.2, 0, 0), 0.8) for y, z in ((1.1, 35.6), (5.8, 34.8), (1.1, 30.2), (5.6, 30.8))], n(6))
        add('Chest', solid('Chest', plates), 'Trim')
        add('PatchB', solid('PatchB', lambda bm: strap(bm, skin, [face(y, 33, -1) for y in (-5.2, -2, 2, 5.2)], 1.5, 0.1, 0.5, steps=2 if fine else 1)), 'Patch')
        belt = [V(0.4 + 14 * math.cos(a), 14 * math.sin(a), 22.4) for a in (math.tau * i / n(18, 8) for i in range(n(18, 8)))]; under = tree(whole)
        add('Belt', solid('Belt', lambda bm: strap(bm, under, [G(under.ray_cast(B(p), (B((0.4, 0, 22.4)) - B(p)).normalized())[0]) for p in belt], 1.3, 0.3, 0.9, True, 1)), 'Leather')
        def pouches(bm):
            for y in (-4.6, 0, 4.6) if fine else (-3, 3): x = face(y, 26.4)[0]; hull(bm, [(x + 0.5 + a, y + b, 26 + c, 0.5) for a in (-0.6, 0.9) for b in (-1.5, 1.5) for c in (-1.7, 1.7)], 4)
            hull(bm, [(-6 + a, 5 + b, 22 + c, 0.6) for a in (-1, 1) for b in (-1.6, 1.6) for c in (-1.6, 1.4)], 4)
        add('Pouches', solid('Pouches', pouches), 'Leather')
    if fine:
        add('PatchF', solid('PatchF', lambda bm: hull(bm, [ball(face(y, z) + V(0.75, 0, 0), 0.4) for y in (-5, -1.8) for z in (33.4, 34.8)], 4)), 'Patch')
        rad = face(4.4, 34) + V(0.9, 0, 0)
        add('Radio', solid('Radio', lambda bm: (hull(bm, [(rad[0] + a, 4.4 + b, 33.4 + c, 0.45) for a in (-0.5, 0.8) for b in (-1.1, 1.1) for c in (-1.7, 1.7)], 4), pipe(bm, [V(rad[0], 5.2, 35), V(rad[0] - 0.6, 5.4, 39.4)], 0.3, 4))), 'Radio')
        add('Lamp', solid('Lamp', lambda bm: hull(bm, [(rad[0] + 1.2, 4, 34.4, 0.45)], 4)), 'Lamp')
        cuffs = lambda bm: [torus(bm, V(-6.6, y, 21), (1, 0.2, 0), 1.3, 0.32, 9, 4) for y in (-3.4, -5.4)]
        add('Cuffs', solid('Cuffs', cuffs), 'Steel')
    def shoulders(bm):
        for k in (-1, 1):
            hull(bm, [ball(arm(-1.4, 0, 1.2, k), (5.2, 4.2, 3.6)), ball(arm(2.6, 0, 1.6, k), (4.9, 3.4, 3.2))], n(12, 6))
            if mid: hull(bm, [ball(arm(5, 0, 1.9, k), (4.5, 2.6, 2.6)), ball(arm(6.6, 0, 1.7, k), (4.2, 2.2, 2.4))], n(10, 6))
    add('Shoulders', solid('Shoulders', shoulders), 'Plate')
    if mid:
        for k, t in ((-1, 'R'), (1, 'L')):
            add('Elbow' + t, solid('Elbow' + t, lambda bm: hull(bm, [ball(arm(11.8, -2.6, 0, k), (1.9, 2.7, 2.7))], n(9, 6))), 'Plate')
            add('Guard' + t, solid('Guard' + t, lambda bm: hull(bm, [ball(arm(14.6, 0, 2.4, k), (3.2, 1.6, 1.7)), ball(arm(20.4, 0, 2, k), (2.8, 1.5, 1.6))], n(9, 5))), 'Plate')

    # the helmet: a shell, a ridge, a guard for the neck, the visor down over the face
    c = V(0.2, 0, 45.4); R0 = (7.1, 6.5, 6.6)
    helm = fused('Helmet', [[(*c, R0)], [(-3.2, 0, 42.4, (4.4, 5.8, 3.4))], [(-4.6, 0, 40.4, (3, 5, 1.6))]] + mirrored([[(0.6, 5.4, 43, (3, 1.4, 3.2))]]), 0.3, 3); add('Helmet', decimated(helm, few(420)), 'Plate')
    def visor(r0, us, vs, thick=0.6): return lambda bm: shell(bm, lambda u, v, r: V(c[0] + 0.3 + (r0 + r - 1.4 * (v / 4.4) ** 2 * 0.6) * math.cos(u), (r0 - 0.5 + r) * math.sin(u) * 0.95, 43.6 + v), us, vs, thick)
    wide = lambda a, m: np.linspace(-a, a, m)
    add('Visor', solid('Visor', visor(8.3, wide(1.12, (11, 7, 5)[level]), (-4.6, -1.8, 1.2, 3.6) if fine else (-4.6, 0, 3.6))), 'Visor')
    if mid:
        add('Brow', solid('Brow', visor(8.7, wide(1.3, 9 if fine else 5), (3.2, 5.2), 1.2)), 'Trim')
        add('Shine', solid('Shine', visor(8.6, (0.38, 0.58), (-3.6, -1.8, 1.2, 3), 0.2)), 'Shine')
        add('Ridge', solid('Ridge', lambda bm: loft(bm, [ring(bm, c + V(R0[0] * math.cos(a), 0, R0[2] * math.sin(a)) * 1.02, V(-math.sin(a), 0, math.cos(a)), 0.9, 5, up=(0, 1, 0)) for a in np.linspace(0.75, 2.75, 7 if fine else 4)])), 'Trim')
        add('Pivots', solid('Pivots', lambda bm: [tube(bm, V(1.4, k * 5.8, 46.6), V(1.4, k * 7.9, 46.6), [(0, 1.8), (0.8, 1.8), (1, 1.2)], n(8, 5)) for k in (-1, 1)]), 'Steel')
    add('Neck', solid('Neck', lambda bm: hull(bm, [(1, 0, 40.6, (4.6, 4.6, 2)), (0.4, 0, 38.4, (4.4, 5, 1.6))], n(10, 6))), 'Dark')

    # gloves, knees, shins, boots
    for k, t in ((-1, 'R'), (1, 'L')):
        g = trim(fused('Glove' + t, fist(k), 0.28, 3), whole); add('Glove' + t, decimated(g, few(330)), 'Glove')
        if mid:
            add('Knee' + t, solid('Knee' + t, lambda bm: hull(bm, [(3.9, k * 5.5, 12.6, (1.6, 3, 2.6)), (3.6, k * 5.6, 10.4, (1.5, 2.6, 1.6))], n(9, 6))), 'Plate')
            add('Shin' + t, solid('Shin' + t, lambda bm: hull(bm, [(3.3, k * 5.8, 8.4, (1.3, 2.7, 0.9)), (2.6, k * 6.1, 4.8, (1.4, 2.3, 0.9))], n(9, 5))), 'Trim')
        boot = [[(0.2, k * 6, 6.6, (3.6, 3.5, 1.6)), (-0.2, k * 6.2, 2.6, (3.4, 3.1, 1.7))], [(-0.4, k * 6.2, 2.5, (3.3, 3.1, 1.7)), (5.4, k * 6.6, 2.2, (2.9, 3.3, 1.7))]]
        add('Boot' + t, decimated(fused('Boot' + t, boot, 0.32, 2), few(210)), 'Boot')
        if mid: add('Sole' + t, solid('Sole' + t, lambda bm: hull(bm, [(-1.4, k * 6.2, 0.6, (2.9, 3.2, 0.6)), (5.8, k * 6.7, 0.6, (3, 3.5, 0.6))], n(12, 6))), 'Sole')

    # the baton: on its belt, or in its right hand
    h = arm(ARM.up + ARM.fore + ARM.hand, 0, -0.9, -1)
    def stick(o, d, side): return lambda bm: (tube(bm, o - d * 5.6, o + d * 19, [(0, 1), (0.03, 1.35), (0.94, 1.15), (1, 0.8)] if fine else [(0, 1.3), (1, 1.2)], n(8)), tube(bm, o + d * 4.4, o + d * 4.4 + side * 4.6, [(0, 0.85), (1, 1.1)], n(7)))
    add('Baton', solid('Baton', stick(h, V(1, 0, 0), ARM.an * V(1, -1, 1) * -1)), 'Baton')
    if mid: add('BatonHip', solid('BatonHip', stick(V(-1.6, -8.9, 21.4), unit(V(-0.5, -0.12, -0.86)), V(-0.86, 0, 0.5))), 'BatonHip')

    bpy.data.objects.remove(whole); guard = shield(names, level, n); held = [out[p] for p in ('Baton', 'BatonHip') if p in out]; me = [o for o in out.values() if o not in held]; out.update(guard)
    for name, o in out.items():
        for f in o.data.polygons: f.use_smooth = True
        o.data.set_sharp_from_angle(angle=math.radians(38)); weigh(o, bones_of(name))
    occlusion(me); occlusion(held, floor=0.6); occlusion(list(guard.values()), floor=0.6)
    return out


# --- the skeleton ---
def skeleton():
    s = dict(pelvis=(None, V(0, 0, 18.5), V(0, 0, 22)), spine=('pelvis', V(0, 0, 22), V(0, 0, 27.5)), chest=('spine', V(0, 0, 27.5), V(0, 0, 37)), head=('chest', V(-0.4, 0, 39), V(0.8, 0, 48)))
    for k, t in ((1, 'L'), (-1, 'R')):
        u, w, e = ARM.up, ARM.up + ARM.fore, ARM.up + ARM.fore + ARM.hand
        s['uarm' + t] = ('chest', arm(0, k=k), arm(u, k=k)); s['farm' + t] = ('uarm' + t, arm(u, k=k), arm(w, k=k)); s['fist' + t] = ('farm' + t, arm(w, k=k), arm(e, k=k))
        s['thigh' + t] = ('pelvis', V(0, k * HIP, 18.8), V(0.8, k * 5.7, 11.6)); s['shin' + t] = ('thigh' + t, V(0.8, k * 5.7, 11.6), V(0, k * FOOT, ANKLE)); s['foot' + t] = ('shin' + t, V(0, k * FOOT, ANKLE), V(7, k * 6.8, 1.2))
    s['shield'] = (None, V(GX, 0, GZ), V(GX, 0, GZ + 14)); return s


def torso_rule(p):
    a, b = smooth(19.5, 24, p[2]), smooth(25, 31, p[2]); return dict(pelvis=1 - a, spine=a * (1 - b), chest=a * b)


def fatigue_rule(p):
    t = 'L' if p[1] > 0 else 'R'
    if p[2] < 21 and abs(p[1]) < 12.5:
        a, b = smooth(21, 16.5, p[2]), smooth(13.6, 9.6, p[2])
        return {'pelvis': 1 - a, 'thigh' + t: a} if a < 1 else {'thigh' + t: 1 - b, 'shin' + t: b}
    w = smooth(-2.6, 2.6, abs(p[1]) - 11.4 + max(0, 30 - p[2]) * 0.1)
    if w <= 0: return torso_rule(p)
    e = smooth(ARM.up - 2.4, ARM.up + 2.4, on_arm(p)); r = {'uarm' + t: w * (1 - e), 'farm' + t: w * e}
    if w < 1: r['chest'] = 1 - w
    return r


def bones_of(piece):
    t = piece[-1]
    if piece == 'Fatigues': return fatigue_rule
    if piece in ('Vest', 'Chest', 'PatchB', 'PatchF', 'Radio', 'Lamp'): return torso_rule if piece == 'Vest' else 'chest'
    if piece in ('Belt', 'BatonHip', 'Cuffs'): return 'pelvis'
    if piece == 'Pouches': return lambda p: torso_rule(V(0, 0, p[2]))
    if piece == 'Shoulders': return lambda p: (lambda w: {'chest': 1 - w, 'uarm' + ('L' if p[1] > 0 else 'R'): w})(0.45 + 0.5 * smooth(-1, 5, on_arm(p)))
    if piece[:5] in ('Elbow', 'Guard'): return 'farm' + t
    if piece in ('Helmet', 'Visor', 'Brow', 'Shine', 'Ridge', 'Pivots'): return 'head'
    if piece == 'Neck': return lambda p: dict(chest=1 - smooth(38, 41, p[2]), head=smooth(38, 41, p[2]))
    if piece[:5] == 'Glove': return lambda p: (lambda h: {'farm' + t: 1 - h, 'fist' + t: h})(smooth(ARM.up + ARM.fore - 1.4, ARM.up + ARM.fore + 1, on_arm(p)))
    if piece[:4] in ('Knee', 'Shin'): return 'shin' + t
    if piece[:4] in ('Boot', 'Sole'): return lambda p: {'foot' + t: 1 - smooth(4, 6.4, p[2]), 'shin' + t: smooth(4, 6.4, p[2])}
    return 'fistR' if piece == 'Baton' else 'shield'


BONES = skeleton()


# --- the poses ---
def pose(**k): return person(BONES, ARM, [V(GX, GY, GZ), V(GX, -GY, GZ)], foot=FOOT, ankle=ANKLE, **k)


STAND = dict(root=(0, 0, -1.2), hips=(0.05, 0, 0), lean=0.2, yaw=0.0, roll=0.0, head=(0.0, 0, 0), fists=[(18, 11, 24), (18, -11, 24)], elbows=[(-0.6, 1, -0.6), (-0.6, -1, -0.6)], bars=[(0, 0, 1), (0, 0, 1)], grips=[1.0, 1.0],
             feet=[(3, 0.8, 0, 0), (-3, -0.8, 0, 0)], guard=(0, 0, 0, 0, 0, 0), aim=(0.0, (1, 0, 0)))
def with_(p, **k): return {**p, **k}


def idle(u):
    """On guard: breathing, a glance to each side over the rim."""
    b, s = math.sin(math.tau * u), math.sin(math.tau * 2 * u); p = dict(STAND); p['lean'] += 0.02 * s; p['root'] = (0, 0.5 * b, -1.2 + 0.25 * s); p['guard'] = (0.2 * s, 0.4 * b, 0.25 * s, 0, 0, 0.01 * b); p['head'] = (0.02 * s, 0.22 * b, 0); return p


def walk(u):
    p = dict(STAND); a = math.tau * u; s = math.cos(a)  # (s 1: the left foot ahead)
    p['feet'] = [stride(u, 9.5, 4.4, 0.6), stride(u + 0.5, 9.5, 4.4, 0.6)]; p['root'] = (0, 1.1 * math.sin(a), -2.6 - 0.8 * math.cos(2 * a)); p['hips'] = (0.1, -0.12 * s, -0.05 * math.sin(a))
    p['lean'] = 0.3 + 0.02 * math.cos(2 * a); p['yaw'] = 0.05 * s; p['roll'] = 0.05 * math.sin(a); p['head'] = (0.06, 0, 0); p['guard'] = (0.5 * math.cos(2 * a), 0.8 * math.sin(a), 0.5 - 0.8 * math.cos(2 * a), 0, 0.02 * s, 0.03 * math.sin(a)); return p


BRACED = with_(STAND, root=(-6, 0, -6.4), hips=(0.24, 0.1, 0), lean=0.62, yaw=0.34, roll=0.04, head=(0.16, 0, 0), feet=[(5, 1.6, 0, 0), (-12, -1.6, 0, 0.5)], guard=(-9.4, 0, -1.4, 0.1, 0, 0))
DRIVEN = with_(STAND, root=(7, 0, -5.4), hips=(0.42, 0.1, 0), lean=0.66, yaw=0.12, head=(0.1, 0, 0), guard=(9, 0, 0.8, -0.1, 0, 0))
LOW = with_(STAND, root=(-0.5, 0, -3), hips=(0.2, 0.08, 0), lean=0.52, yaw=0.3, roll=0.05, head=(0.3, 0.1, 0), fists=[(18, 11, 24), (7, -9.6, 13.4)], elbows=[(-0.8, 0.8, 0), (-0.7, -1, 0.3)], bars=[(0, 0, 1), (0.6, 0.7, -0.1)], grips=[1.0, 0.0], feet=[(4, 1.4, 0, 0), (-4, -1.4, 0, 0.1)],
            guard=(-14.5, 20, -2.6, 0.02, 1.35, 0.16))
AWAY = (0, 0, 0, 0, 0, 0)
REEL = with_(STAND, root=(-2, 0, -2.4), hips=(-0.05, 0, 0), lean=-0.12, head=(0.1, 0, 0), fists=[(6, 21, 24), (4, -21, 22)], elbows=[(-0.6, 1, 0), (-0.6, -1, 0)], bars=[(0.7, 0.2, 0.4), (0.7, -0.4, 0.4)], grips=[0.0, 0.0], feet=[(3, 2.2, 0, 0), (-4, -2.2, 0, 0.1)], guard=AWAY)
SWING = with_(STAND, root=(0, 0, -1.8), hips=(0.1, 0, 0), lean=0.3, head=(0.0, 0, 0), elbows=[(-0.6, 1, -0.2), (-0.4, -1, 0)], grips=[0.0, 0.0], feet=[(4, 1.4, 0, 0), (-4, -1.4, 0, 0.1)], guard=AWAY)


def brace(u):
    p = blend(STAND, BRACED, smooth(0, 0.7, u)); q = max(0, u - 0.7) / 0.3; s = 0.5 * q * math.sin(u * 90); g = p['guard']; p['guard'] = (g[0], g[1] + s, g[2], *g[3:]); return p


def bash(u):
    p = dict(DRIVEN); a = math.tau * u; p['feet'] = [stride(u, 12, 6, 1.0), stride(u + 0.5, 12, 6, 1.0)]; p['root'] = (7, 0, -5.4 - 0.8 * math.cos(2 * a)); p['guard'] = (9, 0, 0.8 - 0.6 * math.cos(2 * a), -0.1, 0, 0.02 * math.sin(a)); return p


def pant(u): b = math.sin(math.tau * u); p = dict(LOW); p['lean'] += 0.05 * b; p['root'] = (-0.5, 0, -3 - 0.45 * b); p['head'] = (0.3 - 0.07 * b, 0.1, 0); return p


def reel(u):
    a = math.tau * u; s, c = math.sin(a), math.cos(a); p = dict(REEL); p['root'] = (-2 + 1.4 * c, 1.8 * s, -2.4 - 0.4 * abs(s)); p['roll'] = 0.16 * s; p['lean'] = -0.08 + 0.12 * c; p['yaw'] = 0.12 * s; p['head'] = (0.12 + 0.14 * c, 0.3 * s, 0.2 * s)
    p['fists'] = [(6 + 2 * c, 21, 24 + 3 * s), (4 - 2 * c, -21, 22 - 3 * s)]; return p


def swing(p, u):
    """The baton over and across: down to its left, back up over its shoulder."""
    a = math.tau * u; s, c = math.sin(a), math.cos(a); p['yaw'] = 0.42 * s; p['roll'] = 0.08 * s; p['head'] = (0.02, 0.1 * s, 0)
    p['fists'] = [(9 - 4 * s, 16, 24 + 2 * c), (17 + 3 * c, -6 + 13 * s, 32 + 7 * c)]; p['bars'] = [(0.7, 0.2, 0.5), tuple(unit(V(0.75, 0.75 * s, 0.35 + 0.75 * c)))]; return p
def flail(u): return swing(dict(SWING), u)
def rush(u):
    p = walk(u); q = with_(SWING, feet=p['feet'], root=p['root'], hips=p['hips']); return swing(q, u)


CLIPS = [('Idle', idle, 16, True), ('Walk', walk, 16, True), ('Brace', brace, 14, False), ('Bash', bash, 10, True), ('Low', pant, 8, True), ('Stagger', reel, 14, True), ('Flail', flail, 12, True), ('Rush', rush, 16, True)]  # name, pose(0-1), frames, loops

if __name__ == '__main__': make('RiotShield', BONES, build, CLIPS, pose)

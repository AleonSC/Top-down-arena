"""The Warden in Blender: a chief jailer in a navy greatcoat, peaked cap and moustache, with his baton, riot shotgun, radio, gas can
and keys. `Tools/Blender/build.sh warden` writes Assets/Resources/Models/Warden.bytes; drawn by Game/Views/Models/WardenBlender.cs.

Groups (see warden_kit.py for the frame; the pose code places them):
  body, head, skirt   where they stand at rest; the body bends from the waist (its weight), the skirt's weight is how far down it is
  arm                 along x, shoulder at 0, elbow at 12, hand at 24; +z is the elbow's outer side; its weight: past the elbow
  fistR, fistL, palmR, palmL   round the hand's middle, x along the forearm, a held thing along z
  thigh, shin         along x, 7.5 long, +z behind the knee; footR, footL   from the ankle, x ahead
  baton, gun, pump    along x from the grip; radio, can, ring, key   hanging or standing on z"""
import math, sys
import numpy as np
from warden_kit import *

pi = math.pi
COAT = Mat(0.135, 0.185, 0.325, 0.10); LIT = Mat(0.19, 0.26, 0.43, 0.12); DEEP = Mat(0.085, 0.11, 0.19, 0.10)
RED = Mat(0.62, 0.095, 0.185, 0.14); REDDK = Mat(0.38, 0.06, 0.125, 0.10)
GOLD = Mat(0.93, 0.68, 0.25, 0.75); GOLDDK = Mat(0.66, 0.44, 0.15, 0.7)
HIDE = Mat(0.105, 0.105, 0.13, 0.75); HIDE2 = Mat(0.155, 0.15, 0.18, 0.6); BOOT = Mat(0.13, 0.13, 0.165, 0.95); PATENT = Mat(0.05, 0.055, 0.08, 1.0)
SKIN = Mat(0.80, 0.57, 0.45, 0.16); RUDDY = Mat(0.80, 0.42, 0.35, 0.18); GREY = Mat(0.66, 0.68, 0.75, 0.25); GREYDK = Mat(0.36, 0.38, 0.45, 0.2)
STEEL = Mat(0.55, 0.60, 0.70, 1.0); GUN = Mat(0.20, 0.22, 0.275, 0.9); GUNDK = Mat(0.10, 0.11, 0.145, 0.9); WOOD = Mat(0.44, 0.27, 0.14, 0.5)
AMBER = Mat(1.0, 0.72, 0.30, glow=True); EYE = Mat(1.0, 0.86, 0.50, glow=True, bias=1.4, ink=False)
CAN = Mat(0.42, 0.48, 0.33, 0.5); BAND = Mat(0.80, 0.84, 0.50, 0.3); WHITE = Mat(0.86, 0.87, 0.92, 0.2)


def on(m, bias, **kw): return m.but(bias=bias, ink=False, **kw)
def ss(a, b, x): x = min(1.0, max(0.0, (x - a) / (b - a))); return x * x * (3 - 2 * x)


def button(at, out, r=0.95, m=GOLD, bias=2.2, up=(0, 0, 1)):
    m = on(m, bias)
    return lathe([(-0.2, r), (0.35, r * 0.94), (0.62, r * 0.5)], m, 8, False, True, 5).aim(at, out, up)


def spot(tree, a, z, off=0.0):
    """Where a body's skin is at the angle `a` round it and the height z, and which way is out."""
    d = Vector((math.cos(a), math.sin(a), 0)); hit, nor, _, _ = tree.ray_cast(Vector((0, 0, z)) + d * 60, -d)
    if nor.dot(d) < 0: nor = -nor
    return np.array(hit) + np.array(nor) * off, np.array(nor)


# --- The body -------------------------------------------------------------------------------------------------------------

def torso():
    q = loft([(14.0, 0.0, 9.0, 10.9, 2.2), (18.0, 0.1, 8.7, 10.6, 2.2), (21.0, 0.5, 9.0, 11.2, 2.3), (24.6, 1.1, 9.9, 12.5, 2.4), (28.2, 1.3, 10.1, 13.6, 2.5),
              (31.4, 0.7, 9.2, 13.9, 2.5), (33.8, 0.1, 7.6, 11.6, 2.3), (35.4, -0.2, 6.0, 7.6, 2.1), (36.6, -0.2, 4.6, 5.2, 2.0)], COAT, 36, False, True)
    def chest(x, y, z):  # the chest's two halves, the small of the back, folds pulled in by the belt
        a = math.atan2(y, x - 0.5); k = math.exp(-((z - 28.5) / 4.5) ** 2)
        g = 0.55 * k * math.exp(-((abs(a) - 0.52) / 0.36) ** 2) - 0.35 * k * math.exp(-(a / 0.16) ** 2)
        g -= 0.9 * math.exp(-((z - 22.5) / 5) ** 2) * math.exp(-((abs(a) - pi) / 0.7) ** 2)
        g += 0.32 * math.sin(a * 11 + 0.7) * math.exp(-((z - 21.0) / 2.2) ** 2)
        return x + math.cos(a) * g, y + math.sin(a) * g, z
    return q.warp(chest)


def body():
    base = torso(); T = base.tree(); q = Part().add(base)
    R = lambda n, lo=2: max(lo, int(round(n * Q.k)))
    # the lapels, folded open; in the V between them a high dark collar and a white stock
    for s in (-1, 1):
        rows = R(9, 5); g = []
        for i in range(rows):
            t = i / (rows - 1); z = 25.6 + 9.0 * t; a0, a1 = 0.05 + 0.30 * t, 0.06 + 0.74 * min(1, t * 1.22) ** 0.85 - (0.20 * ss(0.80, 0.86, t) if Q.k > 0.5 else 0)
            g.append([(s * (a0 + (a1 - a0) * j / R(4)), z) for j in range(R(4) + 1)])
        q.add(cloth(T, g, lambda u, v: 0.55 + 0.45 * math.sin(pi * min(1, v * 0.8 + 0.1)), 0.9, on(RED, 1.0)))
        edge = [spot(T, g[i][-1][0], g[i][-1][1], 0.62)[0] for i in range(rows)]
        q.add(tube(edge, 0.26, on(GOLD, 1.5), 5))
    q.add(cloth(T, [[(a, z) for a in np.linspace(-0.05 - 0.27 * (z - 26.4) / 8, 0.05 + 0.27 * (z - 26.4) / 8, 3)] for z in np.linspace(26.4, 34.6, R(5, 3))], 0.25, 0.3, on(DEEP, 0.6)))
    q.add(cloth(T, [[(a, z) for a in np.linspace(-0.13, 0.13, 4)] for z in np.linspace(31.4, 34.4, 3)], lambda u, v: 0.4 + 0.5 * math.sin(pi * v), 0.5, on(WHITE, 1.7)))
    # the front edge of the coat, the buttons in two rows, the pockets' flaps
    q.add(cloth(T, [[(a, z) for a in (-0.05, 0.02, 0.05)] for z in np.linspace(20.2, 25.8, R(5, 3))], 0.42, 0.5, on(RED, 0.8)))
    for s in (-1, 1):
        for a, z in ((0.40, 21.9), (0.40, 24.6), (0.76, 27.2)) if s < 0 else ((0.56, 25.0),):  # (none under the sash)
            q.add(button(*spot(T, s * a, z)))
    # the sash, gold-edged, from his left shoulder to his right hip, front and back
    for back in (0, 1):
        ends = [(-1.02, 34.6), (-0.66, 31.6), (-0.1, 27.0), (0.46, 22.6), (0.84, 19.6)] if not back else [(-1.5, 34.6), (-2.0, 32.0), (-2.7, 28.0), (-3.6, 23.4), (-4.3, 19.6)]
        n = R(11, 6); c = smooth_path([(a * 11.5, z, 0) for a, z in ends], n); d = np.gradient(c, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]
        side = np.stack([-d[:, 1], d[:, 0]], 1); g = [[((c[i, 0] + side[i, 0] * w) / 11.5, min(35.2, c[i, 1] + side[i, 1] * w)) for w in (-2.0, -1.45, 0, 1.45, 2.0)] for i in range(n)]
        p = cloth(T, g, lambda u, v: 1.0 + 0.12 * math.sin(pi * v), 1.0, on(RED, 1.8)); gold = on(GOLD, 1.9)
        for i in range(n - 1): p.m[i * 4] = p.m[i * 4 + 3] = gold
        q.add(p)
    # medals: a bar of ribbons and two hanging
    at, out = spot(T, 0.66, 31.0, 0.2); bar = Part()
    for i, m in enumerate((RED, WHITE, LIT, GOLD)):
        bar.add(box((0, -2.1 + 1.4 * i, 0.9), (0.4, 0.66, 0.62), on(m, 2.0), 0.15))
    star = [(r * math.sin(a), -2.3 + r * math.cos(a)) for a, r in [(-k * pi / 8, 2.1 if k % 2 == 0 else 1.15) for k in range(16)]]
    bar.add(plate(star, 0.5, on(GOLD, 2.4)).move(0.5), plate([(0.85 * math.cos(t), -2.3 + 0.85 * math.sin(t)) for t in np.linspace(0, 2 * pi, 8, endpoint=False)], 0.3, on(RED, 2.8)).move(0.75))
    q.add(bar.aim(at, out))
    # the belt: broad, a keyhole on its buckle; a holster on his left, pouches behind, the half belt across the small of his back
    q.add(loft([(16.7, 0.05, 9.5, 11.4, 2.2), (17.0, 0.05, 10.0, 11.9, 2.2), (20.0, 0.25, 9.9, 11.9, 2.25), (20.3, 0.3, 9.3, 11.3, 2.25)], on(HIDE, 1.2), 28, False, False))
    bk = Part().add(box((0, 0, 0), (0.7, 3.0, 2.3), on(GOLD, 2.6), 0.55), box((0.45, 0, 0), (0.6, 2.15, 1.5), on(GOLDDK, 2.9), 0.3))
    bk.add(plate([(0.62 * math.sin(-a), 0.42 + 0.62 * math.cos(a)) for a in np.linspace(0.5, 2 * pi - 0.5, 8) - pi][::1], 0.3, on(PATENT, 3.4)).move(1.25), plate([(-0.26, 0.2), (-0.5, -1.05), (0.5, -1.05), (0.26, 0.2)], 0.3, on(PATENT, 3.4)).move(1.25))
    q.add(bk.move(10.3, 0, 18.5))
    hol = Part().add(box((0, 0, 0), (2.5, 1.2, 3.4), HIDE2.but(bias=1.6), 0.7), box((0.2, -0.5, 2.6), (2.7, 1.3, 1.5), on(HIDE, 1.9), 0.6), box((-0.6, 0.2, 4.4), (1.2, 0.75, 1.3), on(WOOD, 1.7), 0.4))
    hol.add(button((0.4, -1.8, 2.2), (0, -1, 0), 0.6)); q.add(hol.turn('y', 0.18).move(1.0, -13.0, 15.6))
    for a in (2.45, -2.45):
        p = Part().add(box((0, 0, 0), (1.3, 2.1, 1.9), HIDE2.but(bias=1.6), 0.5), box((0.25, 0, 1.2), (1.35, 2.25, 1.0), on(HIDE, 1.9), 0.4), button((1.6, 0, 0.6), (1, 0, 0), 0.5))
        at, out = spot(T, a, 18.4, 1.9); q.add(p.aim(at, (out[0], out[1], 0)))
    g = [[(a, z) for z in (21.6, 22.0, 23.6, 24.0)] for a in np.linspace(pi - 0.62, pi + 0.62, R(9, 5))]; p = cloth(T, g, 0.7, 0.8, on(COAT.mix(LIT, 0.4), 1.2)); q.add(p)
    for s in (-1, 1): at, out = spot(T, pi + s * 0.5, 22.8, 0.6); q.add(button(at, out, 0.75))
    # the high collar, crimson, a gold edge and a key on each side of the throat
    rows = []; N = sides(26)
    for i in range(N + 1):
        a = 0.36 + (2 * pi - 0.72) * i / N; f = (1 - math.cos(a)) / 2; lift = 38.2 + 2.3 * f
        rows.append([(z, r) for z, r in ((33.4, 7.6), (34.6, 6.75), (36.6, 6.35), (lift, 6.8 + 0.4 * f), (lift, 6.1 + 0.4 * f), (36.4, 5.6), (34.8, 5.5))])
    for i, row in enumerate(rows):  # (its foot just on the coat, not through it)
        a = 0.36 + (2 * pi - 0.72) * i / N; hit = T.ray_cast(Vector((-0.3 + 7.0 * math.cos(a) * 0.98, 7.0 * math.sin(a) * 1.06, 60)), Vector((0, 0, -1)))[0]
        z = max(33.0, min(36.2, hit.z - 0.25 if hit else 34.0)); row[0] = (z, 7.15); row[1] = (max(z + 0.3, 35.6), 6.75); row[2] = (max(z + 0.6, 36.8), 6.4)
    ring = lambda j: [(-0.3 + r * math.cos(0.36 + (2 * pi - 0.72) * i / N) * 0.98, r * math.sin(0.36 + (2 * pi - 0.72) * i / N) * 1.06, z) for i in range(N + 1) for z, r in [rows[i][j]]]
    q.add(skin([np.array(ring(j)) for j in range(7)], RED.but(bias=0.8), False, False, False).paint(lambda c, m: m if math.hypot(c[0] + 0.3, c[1]) > 6.2 or c[2] > 38 else REDDK.but(bias=0.8)))
    top = np.array([(np.array(a) + np.array(b)) / 2 for a, b in zip(ring(3), ring(4))]); q.add(tube(np.vstack([ring(1)[0], ring(2)[0], top, ring(2)[-1], ring(1)[-1]]), 0.34, on(GOLD, 1.4), 4))
    for s in (-1, 1):
        a = s * 0.66; k = Part().add(tube([(0, 0.75 * math.cos(t), 1.0 + 0.75 * math.sin(t)) for t in np.linspace(0, 2 * pi, 8, endpoint=False)], 0.24, on(GOLD, 2.0), 4, closed=True, up=(1, 0, 0)), box((0, 0, -0.9), (0.25, 0.26, 1.25), on(GOLD, 2.0)), box((0, 0.5, -1.6), (0.25, 0.5, 0.24), on(GOLD, 2.0)))
        q.add(k.aim((-0.3 + 6.75 * math.cos(a), 7.1 * math.sin(a), 36.3), (math.cos(a), math.sin(a), 0.1)))
    # the epaulettes: a board, a domed end in a thick rim, bullion hanging round it
    for s in (-1, 1):
        e = Part(); e.add(box((-0.2, 8.7, 0.35), (2.5, 1.9, 0.5), on(GOLD, 1.0), 0.3), box((-0.2, 8.3, 0.75), (1.7, 1.2, 0.4), on(RED, 1.4), 0.2))
        e.add(button((-0.2, 8.0, 1.1), (0, 0, 1), 0.85, up=(1, 0, 0), bias=2.6))
        C = np.array([-0.2, 14.6]); n = sides(22)
        e.add(skin([oval(C[0], C[1], z, rx, ry, n) for z, rx, ry in ((-0.7, 4.9, 4.7), (0.2, 5.3, 5.1), (0.95, 5.1, 4.9), (1.3, 4.4, 4.2), (1.2, 3.8, 3.6), (1.75, 2.9, 2.7), (2.1, 1.5, 1.4))], GOLD.but(bias=1.6), False, True).paint(lambda c, m: on(GOLDDK, 1.7) if 3.5 < math.hypot(c[0] - C[0], c[1] - C[1]) < 4.3 and c[2] > 1.1 else m))
        k = max(7, int(round(15 * Q.k))); w = 4 if Q.k > 0.8 else 2; aa = np.linspace(-1.05, pi + 1.05, k * w + 1); rr = []
        for z, r in ((0.0, 4.7), (-1.8, 5.6), (-4.9, 6.0), (-5.3, 5.3)):
            rr.append(np.array([(C[0] + (r + bump) * math.cos(a) * 1.02, C[1] + (r + bump) * math.sin(a) * 0.98, z - 0.35 * abs(math.sin(a * 3.1))) for i, a in enumerate(aa) for bump in [(0.42 if w == 2 else 0.5) * abs(math.sin(pi * i / w)) - 0.22]]))
        fr = skin(rr[::-1], GOLD.but(bias=1.2), False, False, False)
        for i in range(len(fr.f)):
            j = i % (k * w)
            if w == 4 and j % 4 in (0, 3): fr.m[i] = GOLDDK.but(bias=1.2)
        e.add(fr); e.turn('x', -0.10).move(0, 0.2, 36.9)
        q.add(e if s > 0 else e.mirror())
    return q


def skirt():
    """From the belt to the shins, open in front, folds deepening to the hem, crimson inside, a vent behind."""
    n, rows = max(20, int(48 * Q.k)), max(4, int(7 * Q.k)); r0 = []; r1 = []
    for i in range(rows + 1):
        d = i / rows; z = 18.6 - 14.2 * d; o = []; inn = []
        for j in range(n + 1):
            u = j / n; a0 = 0.10 + 0.26 * d; a = a0 + (2 * pi - 2 * a0) * u
            fold = math.cos(a * 9 + 0.5 * math.sin(a * 2)) * 0.95 * d ** 1.25 + 0.35 * math.cos(a * 4 + 1) * d
            vent = -1.3 * d * math.exp(-((a - pi) / 0.10) ** 2); turn = 0.9 * d * math.exp(-min(u, 1 - u) / 0.03)  # (its front edges turned out)
            rx, ry = 9.3 + 3.7 * d ** 0.85, 11.2 + 4.0 * d ** 0.85
            for lst, e in ((o, 0.0), (inn, -0.75)):
                r = fold + vent + turn + e; lst.append((0.05 + (rx + r) * math.cos(a), (ry + r) * math.sin(a), z + 0.25 * fold * d))
        r0.append(np.array(o)); r1.append(np.array(inn))
    q = skin(r0[::-1], COAT, False, False, False)
    for i in range(len(q.f)):
        if i // n == 0: q.m[i] = RED
    lining = skin(r1, on(REDDK.mix(RED, 0.35), 0.0), False, False, False); q.add(lining)
    hem = np.vstack([[(p + w) / 2 for p, w in zip(r0[i:i + 1][0][:1], r1[i][:1])] for i in range(rows)] + [(r0[-1] + r1[-1]) / 2] + [[(r0[i][-1] + r1[i][-1]) / 2] for i in range(rows - 1, -1, -1)])
    q.add(tube(hem, 0.45, on(GOLD, 1.6), 4))
    return q


# --- The head -------------------------------------------------------------------------------------------------------------

def head():
    z0 = 37.0; q = Part()
    skull = loft([(-1.6, 0.0, 3.9, 3.7), (-0.2, 1.0, 4.6, 3.8, 2.3), (1.2, 1.3, 5.1, 4.8, 2.6), (3.4, 0.8, 5.4, 5.3, 2.4), (6, 0.4, 5.6, 5.4, 2.2), (8.6, 0.2, 5.8, 5.6), (11, 0.2, 5.4, 5.2)], SKIN, 24 / Q.k)
    face = [ball((5.5, 0, 0.6), (1.5, 2.1, 1.35), SKIN, 14 / Q.k, 9 / Q.k), tube([(5.7, 0, 6.6), (6.7, 0, 5.2), (7.5, 0, 4.0)], [0.75, 0.95, 1.2], SKIN, 10 / Q.k), ball((7.3, 0, 3.9), (1.3, 1.25, 1.1), SKIN, 14 / Q.k, 9 / Q.k)]
    for s in (-1, 1):
        face += [ball((6.6, s * 1.05, 3.7), (0.9, 0.75, 0.75), SKIN, 10 / Q.k, 8 / Q.k), ball((4.6, s * 3.0, 3.7), (1.5, 1.7, 1.3), SKIN, 12 / Q.k, 8 / Q.k), ball((0.8, s * 4.3, 1.0), (1.8, 1.2, 1.5), SKIN, 12 / Q.k, 8 / Q.k),
                 tube([(6.0, s * 0.5, 6.7), (5.7, s * 2.2, 7.2), (4.2, s * 3.9, 7.2)], [0.8, 0.95, 0.8], SKIN, 10 / Q.k),
                 tube([(0.2, s * 5.3, 3.0), (-0.3, s * 5.9, 4.4), (-0.7, s * 6.1, 5.9)], [0.6, 0.9, 1.0], SKIN, 10 / Q.k)]
    skull.add(*face)  # (one skin over all of it, as if modelled from one lump)
    skull.mod(('REMESH', dict(mode='VOXEL', voxel_size=0.42)), ('SMOOTH', dict(factor=0.6, iterations=3)), ('DECIMATE', dict(ratio=0.07 * Q.k ** 1.3)))
    skull.paint(lambda c, m: RUDDY if (c[0] > 6.4 and 3.0 < c[2] < 5.0 and abs(c[1]) < 1.7) else m)
    skull.f, skull.m = zip(*[(f, m) for f, m in zip(skull.f, skull.m) if skull.v[list(f)][:, 2].max() < 9.6 and skull.v[list(f)][:, 2].min() > -1.4]); skull.f, skull.m = list(skull.f), list(skull.m)
    T = skull.tree(); q.add(skull)
    # grey hair cropped behind, sideburns, brows, the moustache; eyes alight in the shadow of the peak
    R = lambda n, lo=2: max(lo, int(round(n * Q.k)))
    q.add(cloth(T, [[(a, z) for a in np.linspace(1.72, 2 * pi - 1.72, R(13, 7))] for z in (2.0, 4.0, 6.4, 8.8)], lambda u, v: 0.3 + 0.35 * u, 0.6, GREYDK.but(bias=0.5)))
    for s in (-1, 1):
        q.add(cloth(T, [[(s * a, z) for a in np.linspace(1.12 - 0.12 * w, 1.42, 3)] for z, w in ((0.9, 0), (2.6, 1), (5.2, 0.4), (8.4, 0))], 0.55, 0.6, on(GREY, 0.9)))
        q.add(tube(smooth_path([(6.5, s * 0.75, 6.35), (6.35, s * 2.1, 7.05), (5.1, s * 3.9, 7.55)], R(5, 3)), np.interp(np.linspace(0, 1, R(5, 3)), [0, 0.5, 1], [0.55, 0.72, 0.2]), on(GREY, 1.6), 6))
        q.add(tube(smooth_path([(7.4, s * 0.1, 2.75), (7.35, s * 1.6, 2.35), (6.3, s * 3.5, 1.7), (5.0, s * 5.2, 2.0), (4.3, s * 6.2, 3.3)], R(10, 5)), np.interp(np.linspace(0, 1, R(10, 5)), [0, 0.25, 0.55, 0.85, 1], [0.75, 1.15, 0.95, 0.5, 0.12]), GREY.but(bias=1.8), 8))
        a = 0.36; at, out = spot(T, s * a, 5.62, 0.12); e = [(-1.25, 0.25), (-0.5, -0.42), (0.6, -0.45), (1.2, -0.1), (0.7, 0.34), (-0.4, 0.55)]  # (y toward the ear)
        o = [(s * y, z) for y, z in e]; q.add(plate(o if s > 0 else o[::-1], 0.35, EYE).move(0.35).aim(at, (out[0], out[1], -0.05)))
        o = [(s * y * 1.35, z * 1.75) for y, z in e]; q.add(plate(o if s > 0 else o[::-1], 0.2, on(Mat(0.16, 0.08, 0.09, 0.0), 0.9)).move(0.12).aim(at, (out[0], out[1], -0.05)))
    if Q.k > 0.8:  # an old scar down his left cheek
        c = [spot(T, a, z, 0.12)[0] for a, z in ((-0.52, 4.9), (-0.60, 3.9), (-0.66, 2.7), (-0.75, 1.9))]; q.add(tube(smooth_path(c, 7), [0.08, 0.2, 0.24, 0.26, 0.24, 0.18, 0.06], on(Mat(0.93, 0.62, 0.56, 0.1), 0.9), 4))
    cap = Part(); face, q = q, cap
    # the cap: a crimson band, a great crown pulled up in front, a patent peak edged in gold, a cord, a winged badge
    n = 28; q.add(loft([(7.5, 0.2, 6.2, 6.0), (7.7, 0.2, 6.55, 6.35), (11.4, 0.1, 6.7, 6.5)], on(RED, 0.8), n, False, False))
    for z in (7.75, 11.3): q.add(tube(oval(0.15, 0, z, 6.68, 6.48, sides(26)), 0.24, on(GOLD, 1.2), 4, closed=True))
    def saddle(x, y, z):
        k = ss(11.0, 16.0, z); a = math.atan2(y, x); w = 0.18 * math.sin(a * 7 + 1) * math.exp(-((z - 13.6) / 1.6) ** 2)
        return x + w * math.cos(a) + 0.5 * k, y + w * math.sin(a), z + k * (0.21 * x + 0.012 * max(0, x) ** 2 - 0.018 * abs(y) ** 1.5)
    crown = loft([(11.1, 0.1, 6.5, 6.3), (11.7, 0.0, 6.9, 6.75), (12.6, -0.2, 7.8, 7.8), (13.7, -0.4, 9.0, 9.2), (14.7, -0.5, 9.7, 10.1), (15.3, -0.5, 9.8, 10.2), (15.8, -0.5, 9.3, 9.7), (15.95, -0.5, 8.0, 8.4), (15.8, -0.5, 5.2, 5.5), (15.5, -0.5, 2.2, 2.3)], COAT.but(gloss=0.14, bias=0.6), n)
    q.add(crown.warp(saddle))
    q.add(tube([saddle(*p) for p in oval(-0.5, 0, 15.1, 9.95, 10.35, sides(30))], 0.4, RED.but(bias=1.2), 4, closed=True))
    A, K = max(9, int(17 * Q.k)), max(2, int(4 * Q.k)); tops = []; unders = []
    for i in range(K + 1):
        u = i / K; row = []; low = []
        for j in range(A):
            a = -1.28 + 2.56 * j / (A - 1); ext = 0.5 + 3.3 * max(0, math.cos(a * 1.12)) ** 0.75; c, s = math.cos(a), math.sin(a)
            p = np.array([0.2 + (6.45 + ext * u) * c, (6.25 + ext * u * 0.8) * s, 8.5 - (0.16 * u + 0.30 * u * u) * ext + 0.5 * (1 - c) * -1.1]); row.append(p); low.append(p - np.array([0.1 * c, 0.1 * s, 0.42]))
        tops.append(np.array(row)); unders.append(np.array(low))
    q.add(skin(tops[::-1], PATENT.but(bias=1.2), False, False, False), skin(unders, on(DEEP, 0.9), False, False, False))
    q.add(tube((tops[-1] + unders[-1]) / 2, 0.36, on(GOLD, 1.7), 4))
    cord = [(0.2 + 7.05 * math.cos(a), 6.85 * math.sin(a), 8.75 + 0.35 * math.cos(a)) for a in np.linspace(-1.36, 1.36, R(15, 7))]; q.add(tube(cord, [0.42 + 0.1 * (i % 2) for i in range(len(cord))], on(GOLD, 1.8), 6))
    for s in (-1, 1): q.add(button((0.2 + 6.75 * math.cos(1.4), s * 6.6 * math.sin(1.4), 8.8), (math.cos(1.4), s * math.sin(1.4), 0), 0.85, bias=2.2))
    b = Part(); shield = [(0, -2.1), (1.15, -1.2), (1.5, 0.4), (1.35, 1.7), (0, 2.15), (-1.35, 1.7), (-1.5, 0.4), (-1.15, -1.2)]
    b.add(plate(shield, 0.8, on(GOLD, 2.6), 0.3), plate([(y * 0.68, z * 0.68) for y, z in shield], 0.3, on(RED, 3.0)).move(0.22))
    b.add(plate([(0.42 * math.cos(t), 0.4 + 0.42 * math.sin(t)) for t in np.linspace(0, 2 * pi, 8, endpoint=False)], 0.2, on(PATENT, 3.4)).move(0.4), plate([(-0.17, 0.3), (-0.34, -0.85), (0.34, -0.85), (0.17, 0.3)], 0.2, on(PATENT, 3.4)).move(0.4))
    if Q.k > 0.5:
        for s in (-1, 1):
            for i, (l, zz, r) in enumerate(((3.9, 1.35, 0.42), (3.3, 0.45, 0.22), (2.5, -0.35, 0.02))):
                o = [(1.2, zz - 0.42), (1.2 + l * 0.7, zz - 0.36 + r * l * 0.62), (1.2 + l, zz + r * l), (1.2 + l * 0.6, zz + 0.42 + r * l * 0.6), (1.2, zz + 0.42)]
                b.add(plate(o if s > 0 else [(-y, z) for y, z in o][::-1], 0.45, on(GOLD if i != 1 else GOLDDK.mix(GOLD, 0.5), 2.4 + 0.1 * i)).move(-0.1 - 0.12 * i).warp(lambda x, y, z: (x - 0.055 * y * y, y, z)))
    q.add(b.aim((9.1, 0, 13.75), (1, 0, -0.42)))
    face.add(cap.move(0, 0, -8).turn('y', -0.13).move(-0.3, 0, 8.3))  # (set back on his head: the game looks down on him)
    return face.move(0.6, 0, z0)


# --- Limbs ----------------------------------------------------------------------------------------------------------------

def arm():
    prof = [(-4.4, 1.6), (-3.6, 3.6), (-2.0, 4.8), (0.4, 5.05), (3.0, 4.75), (6.0, 4.25), (8.6, 4.0), (9.8, 4.25), (10.8, 3.9), (11.7, 4.3), (12.6, 3.95), (13.6, 4.2), (14.8, 3.75), (17.0, 3.65), (18.0, 3.7)]
    if Q.k < 0.8: prof = prof[::2] + [prof[-1]] if len(prof) % 2 == 0 else prof[::2]
    q = lathe(prof, COAT, 16, True, False).warp(lambda x, y, z: (x + 0.22 * z * math.exp(-((x - 11.7) / 2.4) ** 2), y * 1.0, z + 0.3 * math.exp(-((x - 12) / 2.0) ** 2) * (1 if z > 0 else 0)))
    q.add(lathe([(16.2, 3.6), (16.0, 4.6), (16.4, 5.0), (19.4, 4.75), (20.4, 4.6), (20.6, 4.0), (20.4, 3.2)], RED.but(bias=0.9), 18, False, False))  # the turned-back cuff
    q.add(tube([(16.35, 4.95 * math.cos(t), 4.95 * math.sin(t)) for t in np.linspace(0, 2 * pi, sides(18), endpoint=False)], 0.3, on(GOLD, 1.4), 4, closed=True, up=(1, 0, 0)))
    for a in (0.15, -0.55, 0.85) if Q.k > 0.5 else (0.15,): q.add(button((18.2, 4.75 * math.sin(a), 4.75 * math.cos(a)), (0, math.sin(a), math.cos(a)), 0.72, up=(1, 0, 0)))
    q.add(lathe([(20.0, 3.3), (20.6, 3.55), (21.2, 3.4), (22.3, 2.7), (23.4, 2.6)], HIDE, 12, False, False))
    return q


def fist():
    """His right, round a thing held along z, the thumb's side up."""
    q = box((-1.3, 0.1, 0), (2.5, 2.2, 3.0), HIDE, 1.1, 2); q.add(box((-0.2, 2.1, 0.0), (2.0, 0.6, 2.7), on(HIDE2, 0.5), 0.45))
    for i, z in enumerate((2.35, 0.8, -0.8, -2.3)):
        r = (1.0, 1.08, 1.05, 0.9)[i]; q.add(tube(smooth_path([(0.4, 2.1, z), (2.5, 1.9, z), (3.2, 0.2, z), (2.4, -1.7, z), (0.6, -2.2, z)], max(4, int(6 * Q.k))), r, HIDE, 6))
    q.add(tube(smooth_path([(-2.2, -1.5, 2.2), (-0.4, -2.5, 3.0), (1.7, -2.7, 2.3), (2.7, -2.3, 1.4)], max(4, int(7 * Q.k))), [1.2] * max(4, int(7 * Q.k)), HIDE.but(bias=0.4), 6))
    return q


def palm():
    """His right, open: the palm down (-z), fingers ahead and apart."""
    q = box((-0.4, 0, 0), (2.9, 2.9, 1.25), HIDE, 0.9, 2); q.add(box((-0.6, 0, 1.0), (2.0, 2.2, 0.5), HIDE2.but(bias=0.5), 0.4))
    for i, y in enumerate((-2.2, -0.75, 0.75, 2.15)):
        l = (4.6, 5.3, 5.1, 4.1)[i]; sp = (-0.24, -0.08, 0.08, 0.26)[i]
        q.add(tube(smooth_path([(1.6, y, 0.2), (2.6 + l * 0.45, y + sp * l * 0.5, 0.35), (2.4 + l, y + sp * l, -0.7)], max(3, int(6 * Q.k))), np.linspace(1.05, 0.78, max(3, int(6 * Q.k))), HIDE, 6))
    q.add(tube(smooth_path([(-1.4, -2.2, -0.2), (0.8, -4.0, -0.6), (2.6, -4.9, -0.9)], max(3, int(5 * Q.k))), np.linspace(1.2, 0.85, max(3, int(5 * Q.k))), HIDE, 6))
    return q


def thigh(): return lathe([(-2.6, 2.4), (-1.0, 4.4), (1.5, 4.9), (4.5, 4.4), (7.5, 3.7), (9.0, 2.4)], DEEP, 14)


def shin():
    """The boot's shaft: a turned top, creases at the ankle, a buckled strap."""
    q = lathe([(-2.4, 2.4), (-1.6, 4.0), (0.2, 4.45), (1.4, 4.3)], HIDE2.but(bias=0.4), 16, True, False)
    q.add(lathe([(0.9, 3.95), (3.2, 4.0), (5.0, 3.55), (5.8, 3.75), (6.5, 3.4), (7.2, 3.65), (8.0, 3.3), (9.4, 3.1)], BOOT, 16, False, True))
    if Q.k > 0.5:
        q.add(tube([(2.4, 4.05 * math.cos(t), 4.05 * math.sin(t)) for t in np.linspace(0, 2 * pi, sides(16), endpoint=False)], 0.42, on(HIDE2, 0.8), 4, closed=True, up=(1, 0, 0)), box((2.4, 4.3, 0.5), (0.8, 0.35, 0.8), on(GOLD, 1.4), 0.2))
    return q


def foot():
    sole = [(-4.7, 0, 0), (-4.2, 2.6, 0), (-1.5, 2.8, 0), (2.5, 3.5, 0), (6.4, 3.3, 0), (8.6, 1.8, 0), (9.1, 0.1, 0), (8.6, -1.7, 0), (6.4, -3.0, 0), (2.5, -3.1, 0), (-1.5, -2.6, 0), (-4.2, -2.5, 0)]
    p = smooth_path(sole + [sole[0]], max(10, int(18 * Q.k)) + 1)[:-1][::-1]
    up = lambda k, z, dx=0.0, lift=0.0: np.array([(x * k + dx, y * k, z + lift * max(0.0, 1 - abs(x - 4) / 6)) for x, y, _ in p])
    q = skin([up(1.0, -4.0)[:, :], up(1.03, -3.7), up(1.03, -2.9), up(0.98, -2.7)], HIDE2, True, False)
    q.add(skin([up(0.96, -2.9), up(0.98, -2.0), up(0.94, -0.6, -0.1, 0.5), up(0.80, 0.6, -0.4, 0.4), up(0.60, 1.4, -0.9), up(0.52, 2.8, -1.4), up(0.50, 4.2, -1.5)], BOOT, False, True))
    q.add(box((-3.0, 0, -3.5), (1.9, 2.55, 0.65), HIDE2.but(bias=-0.2), 0.3))
    q.paint(lambda c, m: m.but(bias=-7.0) if c[2] > 0.3 else m)  # (the ankle is under the coat, whichever way he steps)
    return q


# --- What he holds --------------------------------------------------------------------------------------------------------

def baton():
    """Along x from the grip; its lit head at 21 (the glow round it is the game's)."""
    q = lathe([(-7.2, 1.0), (-6.9, 1.9), (-5.9, 2.0), (-5.4, 1.5)], GOLD, 10); rib = [(-5.4 + i * 1.2, 1.75 if i % 2 else 1.45) for i in range(9)] if Q.k > 0.5 else [(-5.4, 1.6), (4.2, 1.6)]
    q.add(lathe(rib, on(HIDE2, 0.0), 8, False, False), lathe([(4.0, 1.6), (4.2, 2.7), (5.0, 2.9), (5.6, 2.2), (5.8, 1.7)], GOLD, 12, False, False))
    q.add(lathe([(5.6, 1.7), (12, 1.75), (15.6, 1.9), (16.0, 1.9)], GUN, 10, False, False))
    for x in (8.0, 11.0, 14.0) if Q.k > 0.5 else (11.0,): q.add(lathe([(x - 0.5, 1.7), (x - 0.4, 2.15), (x + 0.4, 2.15), (x + 0.5, 1.7)], on(STEEL, 0.6), 9, False, False))
    q.add(lathe([(15.8, 1.8), (16.0, 2.6), (17.0, 2.8), (17.4, 2.2)], GOLD.but(bias=0.4), 12, False, True))
    q.add(ball((20.0, 0, 0), (2.5, 1.75, 1.75), AMBER, 10, 7))
    for k in range(4): a = pi / 4 + k * pi / 2; q.add(tube(smooth_path([(17.0, 2.2 * math.cos(a), 2.2 * math.sin(a)), (19.6, 2.7 * math.cos(a), 2.7 * math.sin(a)), (22.4, 1.3 * math.cos(a), 1.3 * math.sin(a))], max(3, int(5 * Q.k))), 0.42, on(STEEL, 0.8), 4, up=(0, math.cos(a), math.sin(a))))
    h = Part().add(lathe([(0, 1.0), (1.2, 0.95), (5.2, 1.1), (6.2, 1.5), (7.0, 1.4), (7.4, 0.7)], GUN, 9)); q.add(h.turn('z', pi / 2).move(3.4, 0, 0))
    return q


def gun():
    """The riot shotgun, along x from the hand at its grip; the muzzle at 33, up 2.4."""
    st = [(-12.0, -4.6), (-11.4, -0.4), (-6.0, 1.2), (-1.0, 2.6), (1.0, 2.6), (1.0, 0.0), (-1.4, -1.6), (-2.2, -3.6), (-3.8, -3.6), (-4.0, -1.6)]
    q = Part().add(plate([(-x, z) for x, z in st], 2.6, WOOD, 0.55, 2 if Q.k > 0.8 else 1).move(1.3).turn('z', pi / 2))
    q.add(box((-12.1, 0, -2.5), (0.7, 1.45, 2.3), GUNDK, 0.4))
    q.add(box((6.0, 0, 1.9), (6.4, 1.75, 2.3), GUN, 0.7), box((6.6, 1.5, 2.3), (2.6, 0.5, 1.0), on(GUNDK, 0.6), 0.2), box((9.5, 0, 4.4), (2.6, 0.8, 0.5), GUNDK.but(bias=0.6), 0.2))
    q.add(tube([(1.0, 0, -0.4), (1.6, 0, -2.0), (3.6, 0, -2.2), (4.6, 0, -0.5)], 0.36, GUNDK, 5, up=(0, 1, 0)))
    q.add(lathe([(12.0, 1.45), (31.0, 1.35), (31.2, 1.9), (33.2, 1.9), (33.4, 1.2), (31.8, 0.9)], GUN, 12, False, True).move(0, 0, 2.6))
    q.add(lathe([(12.0, 1.3), (27.4, 1.3), (27.6, 1.6), (28.8, 1.5), (29.2, 0.7)], GUNDK.mix(GUN, 0.4), 10).move(0, 0, -0.2))
    n = 9  # the heat shield, slotted
    sh = skin([np.array([(x, 2.05 * math.sin(a), 2.6 + 2.05 * math.cos(a)) for a in np.linspace(1.25, -1.25, n)]) for x in np.linspace(13.5, 27.0, max(4, int(12 * Q.k)))], GUN.mix(STEEL, 0.25).but(bias=0.5), False, False, False)
    q.add(sh.paint(lambda c, m: on(GUNDK, 0.6) if Q.k > 0.8 and abs(c[1]) < 1.35 and int((c[0] - 13.5) / 1.23) % 2 == 1 else m))
    q.add(box((32.0, 0, 5.0), (0.5, 0.3, 0.7), on(AMBER, 0.8)), box((20.0, 0, 1.0), (0.6, 1.6, 2.6), GUNDK.but(bias=0.4), 0.2))
    for i in range(4 if Q.k > 0.5 else 0):  # spare shells on its side
        q.add(lathe([(0, 0.72), (2.6, 0.72), (2.7, 0.3)], on(RED, 1.0), 8).turn('y', -pi / 2).move(3.4 + 1.6 * i, 2.35, 0.6), lathe([(0, 0.8), (0.7, 0.8)], on(GOLD, 1.2), 8).turn('y', -pi / 2).move(3.4 + 1.6 * i, 2.35, 0.2))
    return q


def pump():
    prof = [(-3.6, 1.6), (-3.4, 2.3)] + ([(-3.0 + 0.62 * i, 2.45 if i % 2 else 2.1) for i in range(11)] if Q.k > 0.5 else []) + [(3.6, 2.3), (3.8, 1.6)]
    return lathe(prof, WOOD.but(bias=0.5), 12).scale(1, 1, 0.95)


def radio():
    q = box((0, 0, 0.8), (1.5, 2.3, 4.6), GUN, 0.6); q.add(box((1.45, 0, -1.4), (0.3, 1.6, 1.7), on(GUNDK, 0.8), 0.1), box((1.5, 0, 2.9), (0.3, 1.6, 0.9), on(Mat(0.5, 0.85, 0.95, glow=True), 1.0), 0.1))
    if Q.k > 0.5:
        for i in range(4): q.add(box((1.85, 0, -2.6 + 0.8 * i), (0.12, 1.3, 0.16), on(STEEL, 1.2)))
    q.add(lathe([(0, 0.8), (1.0, 0.8), (1.2, 0.45), (9.4, 0.32), (9.6, 0.6), (10.4, 0.5)], GUNDK.mix(STEEL, 0.3), 7).turn('y', -pi / 2).move(0, -1.4, 5.2), lathe([(0, 0.7), (1.0, 0.7)], on(GOLD, 0.6), 8).turn('y', -pi / 2).move(0, 1.2, 5.3))
    return q


def can():
    q = Part().add(lathe([(-4.0, 2.8), (-3.7, 3.3), (5.4, 3.3), (6.4, 2.5), (6.8, 1.6), (7.6, 1.5)], CAN, 14), lathe([(-1.0, 3.45), (0.6, 3.45)], on(BAND, 0.8), 14, False, False), lathe([(2.4, 3.42), (3.0, 3.42)], on(BAND, 0.8), 14, False, False), lathe([(7.4, 1.2), (9.2, 1.1)], STEEL, 9)).turn('y', -pi / 2)
    q.add(tube([(0.2, 0, 9.4), (2.2, 0, 9.2), (3.8, 0, 7.0), (4.1, 0, 3.0)], 0.5, STEEL, 5, up=(0, 1, 0)), tube([(-1.6 + 1.1 * math.cos(t), 0, 9.6 + 1.1 * math.sin(t)) for t in np.linspace(0, 2 * pi, 9, endpoint=False)], 0.26, GOLD, 4, closed=True, up=(0, 1, 0)))
    return q


def ring(): return tube([(0, 2.8 * math.cos(t), 2.8 * math.sin(t)) for t in np.linspace(0, 2 * pi, sides(18, 8), endpoint=False)], 0.5, GOLD, 6, closed=True, up=(1, 0, 0))


def key():
    """Hanging down from the ring, its bow round it."""
    q = tube([(0, 1.15 * math.cos(t), -1.0 + 1.15 * math.sin(t)) for t in np.linspace(0, 2 * pi, sides(10, 6), endpoint=False)], 0.42, GOLD, 5, closed=True, up=(1, 0, 0))
    q.add(box((0, 0, -4.4), (0.42, 0.42, 2.3), GOLD, 0.15), box((0, 0, -2.5), (0.6, 0.65, 0.35), GOLDDK, 0.1))
    for z, w in ((-6.3, 1.0), (-5.2, 0.75)): q.add(box((0, 0.3 + w, z), (0.34, w, 0.36), GOLD, 0.1))
    return q


def net():
    """The net gathered to be thrown, along x: the knot his hand is near at -12, its mouth spread by the weights at 6."""
    rope = Mat(0.82, 0.74, 0.55, 0.05); n = 8; prof = [(-12.0, 0.5), (-8.0, 1.1), (-4.0, 2.6), (0.0, 4.2), (3.5, 5.4), (6.0, 5.6)]; q = Part()
    for i in range(n):
        for way in (1, -1):
            pts = [(x, r * math.cos(2 * pi * i / n + way * 0.10 * (x + 12)), r * math.sin(2 * pi * i / n + way * 0.10 * (x + 12))) for x, r in prof]
            q.add(tube(smooth_path(pts, max(4, int(9 * Q.k))), 0.34, rope, 4, up=(0.2, math.cos(i), math.sin(i))))
        a = 2 * pi * i / n + 1.8
        if i % 2 == 0 or Q.k > 0.5: q.add(ball((6.4, 5.7 * math.cos(a), 5.7 * math.sin(a)), (1.35, 1.35, 1.35), on(GUNDK.mix(STEEL, 0.4), 0.4), 8, 5))
    q.add(tube([(6.0, 5.6 * math.cos(t), 5.6 * math.sin(t)) for t in np.linspace(0, 2 * pi, sides(20, 8), endpoint=False)], 0.42, rope.mix(HIDE2, 0.3), 4, closed=True, up=(1, 0, 0)), ball((-12.0, 0, 0), (1.5, 1.2, 1.2), rope.mix(HIDE2, 0.4), 8, 5))
    return q


def main(out):
    m = Model()
    for li, k in enumerate(Model.LODS):
        Q.k = k; f, p, ft = fist(), palm(), foot()
        for name, part, w in (('body', body(), lambda x, y, z: ss(19.5, 31.0, z)), ('head', head(), None), ('skirt', skirt(), lambda x, y, z: (18.6 - z) / 14.2), ('arm', arm(), lambda x, y, z: ss(9.0, 14.6, x)),
                              ('fistR', f, None), ('fistL', f.mirror(), None), ('palmR', p, None), ('palmL', p.mirror(), None), ('thigh', thigh(), None), ('shin', shin(), None), ('footR', ft, None), ('footL', ft.mirror(), None),
                              ('baton', baton(), None), ('gun', gun(), None), ('pump', pump(), None), ('radio', radio(), None), ('can', can(), None), ('ring', ring(), None), ('key', key(), None), ('net', net(), None)):
            m.put(li, name, part, w)
    m.save(out, near=lambda n: {'body': ['head', 'skirt'], 'head': ['body'], 'skirt': ['body']}.get(n, []))


if __name__ == '__main__': main(sys.argv[1])

"""The Devourer in Blender: a great worm of raw flesh under dark plates, rings of teeth down a burning throat.
`Tools/Blender/build.sh devourer` writes Assets/Resources/Models/Devourer.bytes; Assets/Scripts/Game/Views/Models/DevourerBlender.cs poses it.
Modelled out straight along x, its neck's end at 0, its tail behind; the game lays it along a curve. Groups:
  body, spines, cracks          the worm, what stands on its back, and the light in its split skin
  maw, throat                   the lip with its eyes, the fire down it; x out of it, the lip at LIP
  teeth0, teeth1, teeth2        its rings of teeth from the lip down, their weight 0 at the root and 1 at the tip
  hook                          one of four: x out of the mouth, z away from its middle, from its root"""
from shapes import *

FLESH = Mat(0.60, 0.145, 0.215, 0.35); PALE = Mat(0.76, 0.36, 0.36, 0.3); GUM = Mat(0.40, 0.035, 0.09, 0.7); DEEP = Mat(0.17, 0.012, 0.035, 0.5); PLATE = Mat(0.17, 0.055, 0.095, 0.75); EDGE = Mat(0.38, 0.13, 0.18, 0.6); TOOTH = Mat(0.82, 0.76, 0.62, 0.4)
FIRE = lit(1.0, 0.45, 0.12); HOT = lit(1.0, 0.86, 0.45); BILE = lit(0.86, 1.0, 0.30)
PATH = np.array([(13, 0, 27.5), (4, 0, 24.5), (-8, 0, 20.5), (-22, 2, 18.5), (-36, 6, 16.0), (-49, 6, 12.5), (-60, 0, 9.0), (-69, -7, 6.0), (-76, -10, 7.0), (-80, -9, 12.0)], float)
RAD = np.array([17.0, 19.0, 18.6, 17.4, 15.4, 12.6, 9.6, 6.6, 3.6, 0.5])


FAR = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(PATH, axis=0), axis=1))])  # (how far down it each of those is: DevourFar in DevourerBlender.cs)
LIP = 2.7


def at(u): return np.array([-np.interp(u * 9, range(10), FAR), 0, 0]), np.interp(u * 9, range(10), RAD), np.array([-1.0, 0, 0])


def skinat(u, a, off=0.0, k=1.0): p, r, d = at(u); out = np.array([0, math.sin(a), math.cos(a)]); return p + out * (r * k + off), out


SEG = 13
def ring(u): return 0.55 + 0.45 * abs(math.sin(pi * u * SEG)) ** 0.6


def body():
    q = Part(); k = R(80, 40); U = np.linspace(0.0, 1, k); n = sides(28, 16); A = np.arange(n) * tau / n; rows = [[skinat(u, a, 0, 0.90 + 0.10 * ring(u) + 0.012 * math.sin(a * 6 + u * 30))[0] for a in A] for u in U]
    b = surf(rows, FLESH, closed=True, mid=np.array([at(u)[0] for u in U])); 
    def tint(c, m):
        u = np.interp(-c[0], FAR, range(10)) / 9; under = -c[2] / max(1, at(u)[1]); groove = ring(u); return PALE if under > 0.25 else (GUM if groove < 0.72 else FLESH)
    q.add(b.paint(tint))
    # plates down its back, each lapping the next, a spine on each, spikes at their corners
    for i in range(SEG - 1):
        u0 = (i + 0.62) / SEG * 1.0; u1 = u0 + 1.28 / SEG; 
        if u1 > 0.985: break
        r = at((u0 + u1) / 2)[1]; W = 1.02 - 0.012 * i; C = np.linspace(-W, W, R(17, 9)); G = []
        for v in np.linspace(0, 1, R(6, 4)): G.append([skinat(u0 + (u1 - u0) * (v * (1 - 0.30 * (abs(a) / W) ** 2)), a, 0.5 + 1.9 * v * r / 17 + 1.1 * math.exp(-(a / 0.16) ** 2) * r / 17)[0] for a in C])
        G = np.array(G); q.add(surf(G, PLATE, 0.9, DEEP, False, np.array([at(u0 + (u1 - u0) * v)[0] for v in np.linspace(0, 1, len(G))]), wall=EDGE, walls='sb'), tube(G[-1], 0.42 * r / 17 + 0.12, on(EDGE, 0.7), 5))
        # gills glowing at its sides
        if i < 8:
            for s in (-1, 1):
                p, out = skinat(u0 + 0.35 / SEG, s * 1.42, 0.15); z = (0, 0, 1); q.add(ball((0, 0, 0), (0.8, 1.7 * r / 17, 2.6 * r / 17), on(GUM, 1.0), 10, 6).aim(p, out), ball((0.35, 0, 0), (0.6, 0.95 * r / 17, 1.8 * r / 17), on(FIRE, 1.6), 9, 5).aim(p, out))
    return q


def spines():
    """One to each plate and one at each of its corners, the sting at its tail."""
    q = Part()
    for i in range(SEG - 1):
        u0 = (i + 0.62) / SEG; u1 = u0 + 1.28 / SEG
        if u1 > 0.985: break
        r = at((u0 + u1) / 2)[1]
        for a, l in ((0.0, 9.0), (-0.62, 5.0), (0.62, 5.0)) if r > 5 else ((0.0, 7.0),): p, out = skinat(u0 + (u1 - u0) * (0.62 if a == 0 else 0.5), a, 1.0); d = at(u0)[2]; l *= r / 17 + 0.12; q.add(claw([p, p + out * l * 0.6 - d * l * -0.0 + (-0.25 * l, 0, 0), p + out * l * 0.8 + (-l * 0.85, 0, 0)], 2.1 * r / 17 + 0.3, TOOTH, n=6, steps=5))
    a, b = np.array([-FAR[-2], 0, 0]), np.array([-FAR[-1], 0, 0]); q.add(claw([a + (0.5, 0, 0), b, b + (-7, 0, 3.0), b + (-10.5, 0, 9.0)], 3.2, TOOTH, n=8))
    for s in (-1, 1): q.add(claw([a + (0, s * 2, 0), b + (0, s * 6, 0), b + (-4, s * 9, 3)], 1.7, TOOTH, n=6))
    return q


def cracks():
    """Down its flanks and across the grooves of its back, where the skin splits."""
    q = Part()
    for i in range(9):
        u = (i + 0.35) / SEG
        for s in (-1, 1):
            r = at(u)[1] / 17; A = [s * (1.12 + 0.17 * j) for j in range(6)]; P = [skinat(u + (0.013 if j % 2 else -0.013) + 0.010 * rnd(i, j + 9 * s), a, 0.35, 0.985)[0] for j, a in enumerate(A)]; q.add(tube(P, [0.25 * r + 0.9 * r * math.sin(pi * (j + 0.4) / 6) for j in range(6)], on(HOT if i % 3 == 0 else FIRE, 1.2), 5, up=(1, 0, 0)))
            if fine(): q.add(tube([P[2], skinat(u - 0.030, A[2] + 0.05 * s, 0.35, 0.985)[0], skinat(u - 0.045, A[3], 0.3, 0.985)[0]], [0.6 * r, 0.45 * r, 0.12], on(FIRE, 1.2), 5, up=(0, 0, 1)))
    return q


MAW = lambda q: q.scale(1.0, 0.94, 0.94).move(LIP, 0, 0)


def maw():
    q = Part(); n = 34; q.add(lathe([(-9.0, 19.0), (-4.0, 20.2), (-0.6, 19.8), (1.8, 18.2), (2.4, 16.4), (1.4, 14.8)], FLESH, n, False, False), lathe([(1.5, 15.2), (0.2, 14.4), (-3.0, 12.6)], GUM, n, False, False), lathe([(-3.0, 12.7), (-3.4, 12.2), (-6.5, 9.4)], DEEP, n, False, False))
    m = R(20, 10)
    for i in range(m):  # the lip: folds of gum, a long tooth from every other one
        a = i * tau / m; d = np.array([0, math.sin(a), math.cos(a)]); q.add(ball(d * 17.4 + (1.6, 0, 0), (2.5, 2.5, 2.5), PALE if i % 2 else FLESH.mix(PALE, 0.4), 10, 7))
    # small burning eyes on its brow, in two rows
    for s in (-1, 1):
        for a, x, r in ((0.32, -5.4, 1.9), (0.58, -8.2, 1.45), (0.22, -9.6, 1.25), (1.16, -5.0, 1.3), (1.36, -8.4, 1.0)): d = np.array([0, s * math.sin(a), math.cos(a)]); b = d * 20.0 + np.array([x, 0, 0]); q.add(ball(b, (r * 1.25, r * 1.25, r * 1.25), GUM.but(bias=0.8), 10, 7), ball(b + d * r * 0.55 + (r * 0.2, 0, 0), (r * 0.85, r * 0.85, r * 0.85), on(BILE, 1.5), 9, 6), ball(b + d * r * 1.2 + (r * 0.55, 0, 0), (r * 0.36, r * 0.2, r * 0.5), on(VOID, 2.2), 6, 4))
    if fine():
        for i, a in enumerate((2.75, 3.3, 3.75, 2.2)): d = np.array([0, math.sin(a), math.cos(a)]); b = d * 16.6 + np.array([3.4, 0, 0]); q.add(tube([b, b + (0.4, 0, -2.6), b + (0.2, 0, -5.4 - 2 * rnd(i, 4))], [0.55, 0.28, 0.6], on(Mat(0.95, 0.55, 0.45, 0.8, alpha=0.7), 1.0), 5, up=(1, 0, 0)))
    return MAW(q)


def throat(): return MAW(Part().add(lathe([(-6.5, 9.5), (-7.0, 9.0), (-10.0, 5.6)], lit(0.55, 0.05, 0.05), 26, False, False), lathe([(-9.9, 5.8), (-10.0, 0.01)], FIRE, 22, False, False), lathe([(-9.6, 3.4), (-9.7, 0.01)], on(HOT, 1.0), 18, False, False), glow((-8.0, 0, 0), (2.0, 8.0, 8.0), FIRE, 0.30)))


def teeth(r):
    cnt, r0, x0, l, inw, w = ((14, 15.6, 1.6, 9.0, 6.2, 1.75), (14, 12.9, -2.6, 6.2, 5.0, 1.35), (12, 9.6, -6.2, 4.4, 4.0, 1.05))[r]; cnt = cnt if fine() else int(cnt * 0.7); q = Part()
    for i in range(cnt): a = (i + 0.5 * (r % 2)) * tau / cnt; d = np.array([0, math.sin(a), math.cos(a)]); ll = l * (0.82 + 0.36 * rnd(i, r + 3)); b = d * r0 + np.array([x0, 0, 0]); q.add(ball(b, (1.0, w * 1.15, w * 1.15), on(GUM.mix(PALE, 0.3), 0.5), 8, 5), claw([b, b + np.array([ll * 0.55, 0, 0]) - d * inw * 0.25, b + np.array([ll * 0.75, 0, 0]) - d * inw], w, TOOTH.but(bias=0.6 + 0.3 * r), n=6, steps=6))
    return MAW(q), None, lambda x, y, z: min(1.0, max(0.0, (x - LIP - x0 - 0.8) / (l * 0.70)))


def hook():
    """Plated at its root."""
    d = np.array([0, 0, 1.0]); q = Part(); q.add(ball((0, 0, 0), (5.0, 4.2, 4.2), PLATE, 13, 9), claw([d * 1.0, d * 8.0 + (6.0, 0, 0), d * 7.0 + (14.5, 0, 0), d * 0.4 + (19.0, 0, 0)], 3.2, PLATE, n=9, steps=11), claw([d * 6.8 + (11.0, 0, 0), d * 5.0 + (16.0, 0, 0), -d * 0.4 + (19.6, 0, 0)], 1.9, TOOTH.but(bias=0.6), n=8, steps=7), hoop(d * 2.6 + (1.6, 0, 0), d + (0.8, 0, 0), 3.2, 0.6, on(EDGE, 0.7), 16, 5)); return q.scale(1.0, 0.94, 0.94)


def parts(): return {'body': body(), 'spines': spines(), 'cracks': cracks(), 'maw': maw(), 'throat': throat(), **{f'teeth{r}': teeth(r) for r in range(3)}, 'hook': hook()}


if __name__ == '__main__': print('FAR', ', '.join(f'{f:.1f}f' for f in FAR)); build(sys.argv[1], parts, near=lambda n: {'body': ['maw'], 'maw': ['body']}.get(n, ['maw'] if n.startswith('teeth') else []), against=lambda n: [], free=['hook', 'spines', 'cracks', 'throat'])

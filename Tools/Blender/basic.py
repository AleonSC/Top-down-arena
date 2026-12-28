"""The basic faction in Blender, the Grunt (a run's first shooter, and the loadout preview's target dummies) and the Sniper so far.
`Tools/Blender/build.sh basic [Grunt]` writes Assets/Resources/Models/<Name>.bytes; posed by Game/Views/Models/BasicBlender.cs.

Groups (the pose code places them; what stands is where it was modelled, the rest round its own joint; one side's parts are the +y side's, mirrored
for the other):
  hips, chest, helm           where they stand; skirt: the half cape round its hips, its weight how far down it hangs
  thigh, shin                 along x from the joint, z the way it bends; boot: from the ankle, 4 over the floor
  sleeve                      24 long along x, its weight past the elbow (BmSleeve); glove: from the wrist along x, shut round a rod along y
  pad                         a shoulder's, round its middle
  Grunt   blaster (along x, held at 0; its three barrels end at MUZZLES), breech (the block that kicks back as it fires), coils (the lights round its
          barrels), vents (the lights in its pack), core (the light on its chest)
  Sniper  cape (off its left shoulder, its weight how far down it hangs), rifle (along x, held at 0; its rails end at RAILS), bolt (the block it draws
          back after a shot), glass (what lights up: the scope's glass, the coils, the light between the rails)"""
from squall import *
import squall

RED = Mat(0.86, 0.175, 0.205, 0.62); REDLT = Mat(1.0, 0.42, 0.40, 0.8); REDDK = Mat(0.46, 0.075, 0.110, 0.5); WINE = Mat(0.235, 0.050, 0.080, 0.3)  # painted plate
SUIT = Mat(0.150, 0.160, 0.220, 0.14); SUITLT = Mat(0.245, 0.260, 0.345, 0.16); SUITDK = Mat(0.068, 0.072, 0.105, 0.12)                              # the suit under it
STEEL = Mat(0.66, 0.70, 0.79, 0.9); STEELDK = Mat(0.34, 0.37, 0.45, 0.8); WEB = Mat(0.315, 0.225, 0.150, 0.15); WEBDK = Mat(0.175, 0.120, 0.085, 0.12)
VISOR = lit(1.0, 0.90, 0.58); EMBER = lit(0.95, 0.44, 0.17); GLINT = lit(1.0, 0.985, 0.90)

FAN = 0.22                                                                                        # the spread between its shots (GruntFire, BasicBrains.cs)
MUZZLES = [(17.6, 0.0, 0.5), (15.9, 4.05, 0.5), (15.9, -4.05, 0.5)]                               # (BasicBlender.cs marks them: GruntMuzzles)


# --- Its three-cornered helmet ------------------------------------------------------------------------------------------------

HZ = [-1.4, 0.6, 3.6, 7.2, 10.2, 12.6, 14.0, 14.7]; HR = [7.0, 7.9, 8.8, 8.95, 7.7, 5.3, 2.9, 0.5]; HX = [0.5, 0.6, 0.85, 0.7, 0.1, -0.7, -1.2, -1.4]
def corner(a): return 1 + 0.235 * math.cos(3 * a) + 0.035 * math.cos(6 * a)  # a point ahead, two behind
def head(a, z, off=0.0):
    r = (curve_(z, HR) + off) * corner(a); return (curve_(z, HX) + r * math.cos(a), r * math.sin(a), z)
def curve_(z, V):
    """Smoothly through the helmet's heights."""
    i = int(np.clip(np.searchsorted(HZ, z) - 1, 0, len(HZ) - 2)); u = min(1.0, max(0.0, (z - HZ[i]) / (HZ[i + 1] - HZ[i]))); p = [V[max(0, i - 1)], V[i], V[i + 1], V[min(len(V) - 1, i + 2)]]
    return 0.5 * (2 * p[1] + (p[2] - p[0]) * u + (2 * p[0] - 5 * p[1] + 4 * p[2] - p[3]) * u ** 2 + (3 * p[1] - p[0] - 3 * p[2] + p[3]) * u ** 3)
def patch(a, z, m, off=0.5, thick=0.8, n=13, k=4, rim=None, rim_r=0.36, inner=None, flare=0.0, bias=0.0, sag=0.0):
    """A plate on the helmet between the angles `a` and heights `z` (each a pair, or for z a function of the angle's place 0..1), standing off by `off`, more at
    its foot (`flare`)."""
    n, k = R(n, 4), R(k, 3); lo, hi = (q if callable(q) else (lambda w, q=q: q) for q in z)
    G = np.array([[head(a[0] + (a[1] - a[0]) * w, hi(w) + (lo(w) - hi(w)) * v - sag * math.sin(pi * w) * v, off + flare * v ** 1.5) for w in np.linspace(0, 1, n)] for v in np.linspace(0, 1, k)])
    q = surf(G, m.but(bias=bias), thick, None if far() else (inner or SUITDK), False, (0, 0, 6), wall=m.but(bias=bias), walls='tbs')
    if rim is not None and not far(): e = np.vstack([G[0], G[1:, -1], G[-1][::-1][1:], G[1:-1, 0][::-1]]); q.add(tube(e, rim_r, on(rim, bias + 0.7), 5 if fine() else 3, closed=True, up=unit(G.reshape(-1, 3).mean(0) - (0, 0, 6)), least=3))
    q.G = G; return q


def helmet():
    """Looking along x, its neck at 0: a three-cornered dome with a brow over a lit visor, a breather, cheek plates, a swept crest, an aerial."""
    n = sides(34, 9); ring = lambda z, off=0.0: np.array([head(t, z, off) for t in np.arange(n) * tau / n])
    q = skin([ring(z, -1.0) for z in (-1.2, 1.6, 7.0)], GUNDK, True, False)                                                        # what the visor is sunk into
    q.add(skin([ring(z) for z in ((6.9, 8.0, 9.2, 10.6, 11.8, 13.0, 14.0, 14.6) if not far() else (6.9, 9.4, 12.0, 14.6))], RED, False, True))    # the dome
    q.add(patch((-1.42, 1.42), (2.2, 7.3), VISOR, -0.75, 0.4, 19, 5, bias=1.0, flare=1.25).paint(lambda c, w: w.but(ink=False)))              # the visor
    if far(): return q.add(patch((-1.75, 1.75), (-1.4, 2.5), REDDK, 0.35, 0.8), patch((1.7, tau - 1.7), (-1.6, 6.9), REDDK, 0.3, 0.8, flare=0.7), thin([(3.4, 0, 12.6), (-6.0, 0, 16.6), (-12.6, 0, 18.6)], 1.7, REDLT))
    brow = patch((-1.66, 1.66), (lambda w: 6.95 - 0.55 * abs(2 * w - 1) ** 2, lambda w: 8.7 + 0.2 * abs(2 * w - 1) ** 2), RED, 0.45, 1.1, 21, 3, STEEL, 0.34, bias=1.2); q.add(brow)
    q.add(patch((1.78, tau - 1.78), (-1.7, 6.6), REDDK, 0.35, 0.8, 17, 4, STEEL, 0.36, flare=1.0))                                    # the neck guard
    q.add(tube([head(a, 6.75, 0.25) for a in np.linspace(1.7, tau - 1.7, R(19, 7))], 0.45, on(STEELDK, 0.8), 5))
    for s in (-1, 1):                                                                                                               # the cheeks, a gap for the breather between them
        q.add(patch((s * 0.52, s * 1.80), (lambda w: -1.7 + 1.1 * w, lambda w: 2.35 + 0.35 * w), RED, 0.55, 1.0, 9, 4, STEELDK, 0.32, bias=0.6))
        q.add(lathe([(-0.4, 2.7), (0.8, 2.7), (1.4, 2.1), (1.4, 1.5), (0.9, 1.3), (0.9, 0.1)], STEELDK.but(bias=0.8), 16, False, False, 6).aim(head(s * 1.92, 4.0, 0.2), (math.cos(s * 1.75), math.sin(s * 1.75), 0)))
        if fine(): q.add(ball(np.array(head(s * 1.92, 4.0, 1.5)), (0.75, 0.75, 0.75), on(EMBER, 2.4), 8, 5))
    # the breather between the cheeks: a snout with a filter each side
    p = np.array(head(0, 0.2, 0.0)); q.add(box(p + (-0.6, 0, -0.1), (1.7, 2.5, 2.0), GUN.but(bias=0.9), 0.6))
    if fine(): q.add(*[box(p + (1.15, 0, z), (0.25, 1.5, 0.22), on(STEELDK, 2.2)) for z in (-1.1, -0.35, 0.4, 1.15)])
    for s in (-1, 1): q.add(lathe([(-0.6, 1.5), (1.6, 1.5), (1.9, 1.15), (1.9, 0.75), (1.4, 0.6), (1.4, 0.05)], GUN.but(bias=1.2), 13, False, False).aim(p + (-0.9, s * 2.7, -0.6), (0.72, s * 0.62, -0.32)), hoop(p + (0.0, s * 3.5, -1.0), (0.72, s * 0.62, -0.32), 1.5, 0.3, on(STEEL, 1.6), 14, 4) if fine() else Part())
    # the crest: a blade from the brow back past the nape, on a steel rail
    U = np.linspace(0, 1, R(15, 6)); top = [(4.6, 11.0), (2.4, 12.7), (-0.6, 14.4), (-4.0, 14.4), (-7.0, 13.2), (-9.4, 11.0)]; T = smooth_path([(x, 0, z) for x, z in top], len(U)); rise = np.interp(U, [0, 0.2, 0.55, 1.0], [0.4, 2.2, 3.7, 5.4])
    ring_ = lambda p, h, w: [tuple(np.array(p) + d) for d in ((0, -w, -0.8), (-0.10 * h, -w, h * 0.45), (-0.55 * h, -0.10, h), (-0.55 * h, 0.10, h), (-0.10 * h, w, h * 0.45), (0, w, -0.8))]
    blade = orient_out(skin([ring_(p, h, w) for p, h, w in zip(T, rise, np.interp(U, [0, 0.3, 1], [0.5, 1.0, 0.55]))], REDLT, True, True), (-2.5, 0, 12.5)); q.add(blade.paint(lambda c, w: on(w, 1.0)))
    for s in (-1, 1): q.add(tube([tuple(np.array(p) + (0, s * 1.15, 0.15)) for p in T], 0.42, on(STEEL, 1.5), 5))
    if fine():
        for s in (-1, 1):  # seams over the dome, a stencilled mark, the brow's bolts
            q.add(tube([np.array(head(s * a, z, 0.05)) for a, z in ((0.55, 9.0), (0.72, 10.2), (1.05, 11.5), (1.7, 12.6))], 0.22, on(WINE, 0.7), 4))
            c = np.array(head(s * 1.18, 9.4, 0.12)); o = unit((math.cos(s * 1.1), math.sin(s * 1.1), 0.62)); q.add(plate([(0, 1.35), (-1.25, -0.8), (1.25, -0.8)], 0.3, on(STEEL.mix(HOT, 0.5, glow=False), 1.2)).aim(c, o))
            for a in (0.35, 0.85, 1.35): q.add(stud(head(s * a, 7.75 - 0.1 * a * a, 0.62), (math.cos(a), s * math.sin(a), 0.1), 0.48, STEEL, 2.6))
        q.add(tube([head(1.95, 5.4, 0.6), np.array(head(1.95, 8.4, 1.7)) + (-0.6, 0, 0), np.array(head(1.95, 8.4, 1.7)) + (-3.2, 0.8, 8.8)], [0.42, 0.34, 0.18], on(STEELDK, 1.0), 5, up=(1, 0, 0)))  # the aerial
        q.add(ball(np.array(head(1.95, 8.4, 1.7)) + (-3.25, 0.8, 9.1), 0.55, on(EMBER, 1.6), 7, 5), upright([(-0.8, 0.75), (0.9, 0.62)], GUN.but(bias=1.1), 8).move(*(np.array(head(1.95, 6.6, 1.1)))))
    if best(): q.add(tube([head(a, 5.9, -0.45) for a in np.linspace(-1.30, 1.30, 21)], 0.2, on(GLINT, 2.2), 4), *[tube([head(s * a, 2.4, 0.6), head(s * a, 4.8, 0.0), head(s * a, 7.0, -0.55)], 0.2, on(Mat(0.62, 0.36, 0.13, glow=True), 1.8), 4, up=(1, 0, 0)) for s in (-1, 1) for a in (0.42, 0.98)])
    return q


# --- What it wears --------------------------------------------------------------------------------------------------------------

def greave():
    """Its shin: a dark leg with a plate down its front, a cap over the knee, a strap round the calf."""
    q = lathe([(0.0, 3.0), (2.4, 3.35), (5.0, 2.9), (8.1, 2.5)], SUIT, 13, not far(), not far(), 5)
    n = R(9, 4); wrap = lambda x, r, w: [(x, r * math.sin(a), r * math.cos(a)) for a in np.linspace(-w, w, n)]
    q.add(surf(np.array([wrap(x, r, w) for x, r, w in ((-0.4, 3.9, 1.05), (1.6, 4.35, 1.25), (4.2, 3.95, 1.3), (6.9, 3.55, 1.15))]), RED, 0.8, None if far() else SUITDK, False, (3.5, 0, 0), wall=REDDK, walls='tbs'))
    if far(): return q
    q.add(ball((-0.7, 0, 2.7), (2.5, 2.9, 2.1), on(RED, 0.8), 12, 7), hoop((-0.6, 0, 3.0), (0.25, 0, 1), 2.45, 0.38, on(STEEL, 1.4), 18, 4))
    q.add(tube([(1.6, 0, 4.5), (4.2, 0, 4.15), (6.8, 0, 3.75)], [0.35, 0.55, 0.35], on(REDLT, 0.9), 5, up=(0, 1, 0)))              # its ridge
    if fine(): q.add(hooped(3.05, section(0.62, 0.42, 0.2), WEB.but(bias=0.6), 18).move(4.6, 0, 0), tube(np.array(wrap(6.8, 3.65, 1.15)), 0.32, on(STEEL, 0.9), 4, up=(1, 0, 0)), box((4.6, 3.3, 0.4), (0.8, 0.35, 0.8), on(STEEL, 1.6), 0.2))
    return q


def thighs():
    q = trouser(7.5, 4.0, 3.3, SUIT); n = R(8, 4); wrap = lambda x, r, w: [(x, r * math.sin(a), r * math.cos(a)) for a in np.linspace(-w, w, n)]
    if far(): return q
    q.add(surf(np.array([wrap(x, r, w) for x, r, w in ((1.0, 4.65, 0.75), (3.2, 4.6, 0.95), (6.0, 4.1, 0.80))]), RED, 0.7, SUITDK, False, (3.4, 0, 0), wall=REDDK, walls='tbs').paint(lambda c, w: w.but(bias=0.5)))
    if fine(): q.add(tube(np.array(wrap(1.0, 4.75, 0.75)), 0.32, on(STEEL, 1.2), 4, up=(1, 0, 0)), tube(np.array(wrap(6.0, 4.2, 0.80)), 0.32, on(STEEL, 1.2), 4, up=(1, 0, 0)))
    return q


def arms():
    """Its sleeve: ribbed at the elbow, a cap over it, a bracer round the forearm, a red band above."""
    q = squall.sleeve(SUIT, SUITLT, 3.6, 2.9)
    if far(): return q.paint(lambda c, w: REDDK if c[0] > 14.5 else w)
    q.add(lathe([(14.6, 2.9), (14.9, 3.65), (18.4, 3.75), (21.2, 3.35), (21.5, 2.7)], RED.but(bias=0.5), 15, False, False), lathe([(5.4, 3.3), (5.6, 3.85), (7.6, 3.75), (7.8, 3.2)], REDDK.but(bias=0.5), 14, False, False))
    for x, r in ((14.9, 3.7), (21.1, 3.4)): q.add(hoop((x, 0, 0), (1, 0, 0), r, 0.34, on(STEEL, 1.0), 17, 4))
    if fine(): q.add(ball((12.0, 0, -2.4), (2.3, 2.3, 1.7), on(REDDK, 0.7), 10, 6), *[box((18.0, s * 1.5, 3.55), (1.9, 0.42, 0.42), on(STEELDK, 1.2), 0.15) for s in (-1, 1)], ball((18.0, 0, 3.75), (0.9, 0.45, 0.4), on(EMBER, 1.6), 7, 4))
    return q


def fist():
    """A glove shut round a rod, a plate over its knuckles."""
    q = closed(SUITDK.mix(SUITLT, 0.35), RED)
    return q if far() else q.add(lathe([(-3.4, 2.7), (-3.1, 3.1), (-1.0, 2.5), (0.2, 1.9)], WEB, 13, False, False), *([hoop((-3.2, 0, 0), (1, 0, 0), 2.95, 0.34, on(STEELDK, 0.7), 14, 4)] if best() else []))


def shoulder():
    """Two plates over the shoulder, steel along their edges, three marks in white: one a shot."""
    q = pauldron(RED, REDDK, STEEL, (6.0, 5.5, 4.9), 0.34)
    if not fine(): return q
    m = on(STEEL.mix(HOT, 0.55, glow=False), 1.8); c = Part()
    for i in (-1, 0, 1): d = unit((0.52 * i, 0.80, 0.52)); p = np.array((6.0, 5.5, 4.9)) * d; c.add(plate([(-0.36, 1.05), (-0.36, -1.05), (0.36, -1.05), (0.36, 1.05)], 0.3, m).aim(p * 1.03, d))
    return q.add(c.turn('x', -0.34))


# --- The Grunt ------------------------------------------------------------------------------------------------------------------

def grunt():
    """A foot soldier in layered red plate over a dark suit, its helmet the red triangle it is from above; a power pack on its back; a blaster with
    three barrels fanned out as its shots are."""
    def hips():
        q = loft([(12.0, 0, 4.9, 6.9), (14.5, 0, 6.3, 8.2), (18.5, 0, 6.5, 8.4), (21, 0, 6.3, 8.1)], SUIT, 20, True, False); T = q.tree(); q.add(band(18.6, 6.6, 8.5, 1.35, 0.8, WEB.but(bias=0.6), 2.1, 26))
        for a, w, z1 in ((0.0, 0.42, 11.6), (1.42, 0.52, 11.8), (-1.42, 0.52, 11.8)) if not far() else ((1.42, 0.5, 12.0), (-1.42, 0.5, 12.0)):   # plates hung from the belt: one ahead, one over each hip
            g = [[(rx * math.cos(a + w * f * k), ry * math.sin(a + w * f * k), z) for k in np.linspace(-1, 1, R(7, 3))] for z, rx, ry, f in ((17.6, 7.6, 9.5, 0.86), (15.0, 8.4, 10.3, 1.0), (13.0, 8.9, 10.8, 0.94), (z1, 9.1, 11.0, 0.55))]; k = surf(np.array(g), RED.but(bias=0.8), 0.7, None if far() else SUITDK, False, (0, 0, 15), wall=REDDK, walls='tbs'); G = k.outer; q.add(k)
            if fine(): q.add(tube(np.vstack([G[0], G[1:, -1], G[-1][::-1][1:], G[1:-1, 0][::-1]]), 0.34, on(STEEL, 1.6), 4, closed=True, up=(math.cos(a), math.sin(a), 0)))
        if far(): return q
        q.add(box((7.6, 0, 18.6), (0.7, 1.9, 1.5), on(STEEL, 1.6), 0.35), box((8.3, 0, 18.6), (0.25, 0.9, 0.7), on(EMBER, 2.4)))
        for a in (0.72, -0.72, 2.25, -2.25, 2.8): at, out = spot(q.tree(), a, 18.2); q.add(box((0, 0, 0), (1.35, 1.75, 1.9), WEB.but(bias=0.7), 0.5).aim(at + out * 0.8, (out[0], out[1], 0)), box((0.3, 0, 1.0), (1.25, 1.85, 0.8), WEBDK.but(bias=1.2), 0.3).aim(at + out * 0.8, (out[0], out[1], 0)), stud(at + out * 2.4 + (0, 0, 0.6), out, 0.42, STEEL, 2.0) if fine() else Part())
        return q
    def skirt():  # a half cape from hip to hip round the back
        g = drape([(0, 18.4, 7.2, 9.1, 0.0), (0.4, 14.4, 8.8, 10.8, -0.7), (1, 7.4, 10.8, 12.6, -1.8)], rows(6, 2), R(40, 10), 0.10, 4.1, 11, 0.06, (1.0, 1.9)); return opened(g, SUITDK.mix(WINE, 0.55), RED, max(2, R(11, 3)), WINE, 0.4)
    def chest():
        q = loft([(16.4, 0, 6.2, 8.0), (19, 0, 6.3, 8.1), (23, 0.3, 7.0, 9.3), (27.5, 0.5, 7.7, 10.6), (31.5, 0.1, 6.8, 10.3), (34.4, -0.4, 4.9, 7.0), (36.4, -0.5, 3.9, 4.6)], SUIT, 26, False, True); T = q.tree()
        if far(): return q.add(laid(T, [(33.0, -0.70, 0.70), (30.0, -1.05, 1.05), (24.6, -0.8, 0.8)], RED, 0.9, 1.2, 9, 5, 0.6, 0.9), box((-9.8, 0, 27), (2.8, 6.0, 6.0), REDDK))
        # the belly's bands, the breastplate in two halves over a keel, the collar
        for z in (22.6, 20.0): q.add(laid(T, [(z + 1.5, -0.86, 0.86), (z - 1.2, -0.74, 0.74)], REDDK, 0.55, 0.9, 11, 3, 0.25, 0.0, STEELDK, 0.28))
        for s in (-1, 1): q.add(laid(T, [(33.6, s * 0.10, s * 0.72), (31.0, s * 0.10, s * 1.12), (27.4, s * 0.10, s * 1.16), (24.0, s * 0.10, s * 0.74)], RED, 0.95, 1.3, 9, 7, 0.85, 0.0, STEEL, 0.36, REDDK, 0.6))
        P = q.tree(); keel = [spot(P, 0.0, z, 0.35)[0] for z in (33.2, 31.6, 26.0, 24.2)]; q.add(tube(smooth_path(keel, R(9, 4)), [0.7] + [1.0] * (R(9, 4) - 2) + [0.5], on(REDLT, 1.2), 6, up=(0, 1, 0)))
        at, out = spot(P, 0.0, 29.0); q.add(lathe([(-1.0, 2.7), (0.9, 2.7), (1.5, 2.15), (1.5, 1.7), (0.9, 1.55)], STEEL.but(bias=1.7), 17, False, False).aim(at, out))  # the ring round its core
        n = R(24, 10); A = np.linspace(0.5, tau - 0.5, n); g = np.array([[((4.4 + 1.6 * v) * math.cos(a) - 0.5, (5.4 + 2.0 * v) * math.sin(a), 34.2 + 3.6 * v - 0.9 * v * math.cos(a)) for a in A] for v in (0, 0.5, 1)]); q.add(surf(g, REDDK, 0.8, SUITDK, False, (0, 0, 35), wall=RED, walls='ts'), tube(g[-1], 0.42, on(STEEL, 0.8), 5) if fine() else Part())
        for s in (-1, 1): q.add(strap(T, [(s * 0.66, 34.6), (s * 1.15, 33.6), (s * 2.0, 33.8), (s * 2.6, 33.0)], 1.05, WEB, 0.9, 12, 1.4))                          # straps over the shoulders to the pack
        if fine():
            q.add(strap(P, [(1.02, 32.6), (0.62, 29.4), (0.12, 25.6), (-0.42, 22.6), (-1.1, 20.6)], 1.0, WEB, 0.55, 18, 1.9, WEBDK))                      # a bandolier of cells across it
            Pb = P
            for u in ((0.74, 30.3), (0.50, 28.4), (0.26, 26.6), (0.02, 25.1), (-0.24, 23.6)): at, out = spot(Pb, *u); d = unit((0.0, 0.45, 0.62)); q.add(tube([at + out * 1.5 - d * 1.35, at + out * 1.5 + d * 0.7], 0.62, GUN.but(bias=2.8), 7, up=out), tube([at + out * 1.5 + d * 0.7, at + out * 1.5 + d * 1.35], [0.62, 0.42], on(EMBER, 3.0), 7, up=out))
            q.add(rivets(P, [(s * a, z) for s in (-1, 1) for a, z in ((0.88, 31.2), (0.98, 28.2), (0.60, 25.0))], 0.5, STEEL, 2.2))
        # the pack: a shell with a frame round it, two cells standing in it, a grille, its pipes
        q.add(box((-9.8, 0, 27.0), (2.7, 6.1, 6.3), REDDK, 1.1), box((-9.0, 0, 27.0), (2.4, 6.7, 4.4), GUN, 0.7))
        for s in (-1, 1): q.add(upright([(19.6, 0.7), (20.2, 1.9), (33.2, 1.9), (34.4, 1.2), (34.4, 0.7), (35.8, 0.7)], STEELDK, 13).move(-11.6, s * 3.3, 0), *[hoop((-11.6, s * 3.3, z), (0, 0, 1), 1.95, 0.36, on(STEEL, 0.9), 15, 4) for z in (21.4, 32.2)])
        if fine():
            q.add(box((-12.7, 0, 30.4), (0.6, 1.0, 2.2), STEELDK.but(bias=0.6), 0.25), *[tube(smooth_path([(-10.4, s * 5.6, 31.6), (-7.0, s * 9.8, 29.6), (-1.4, s * 11.0, 25.8), (4.4, s * 8.6, 24.4)], R(15, 6)), 0.72, RUBBER.but(bias=0.8), 6) for s in (-1, 1)])
            q.add(*[lathe([(-0.8, 1.1), (0.8, 1.1)], on(STEEL, 1.4), 9).aim((-10.4, s * 5.7, 31.6), (0.4, s, -0.3)) for s in (-1, 1)])
        return q
    def vents():  # the pack's lights: a window down each cell, the slots of its grille
        q = Part()
        for s in (-1, 1): q.add(box((-13.35, s * 3.3, 26.8), (0.35, 0.65, 3.6), EMBER.but(bias=1.6), 0.0))
        if not far(): q.add(*[box((-13.0, 0, z), (0.35, 1.15, 0.36), EMBER.but(bias=1.4)) for z in (22.6, 24.2, 25.8, 27.4)])
        return q
    def core():
        q = ball((0, 0, 0), (0.95, 1.65, 1.65), EMBER.but(bias=2.2), 12, 6); return q if far() else q.add(ball((0.45, 0, 0), (0.75, 0.85, 0.85), on(GLINT, 2.8), 9, 5))
    def blaster():
        """Along x, held at 0: a receiver with red sides, a stock, a sight, a cell under it, a housing that parts into three barrels."""
        if far(): return box((-1.0, 0, 0), (8.0, 1.8, 2.3), GUN).add(box((-9.6, 0, -0.6), (1.6, 1.3, 1.9), REDDK), box((8.4, 0, 0.4), (2.2, 3.1, 1.9), RED), *[tube([(8.0, y * 0.5, 0.5), m], 1.25, STEELDK, 5, up=(0, 0, 1), least=4) for m in MUZZLES for y in (m[1],)])
        q = box((-0.8, 0, 0), (7.0, 1.75, 2.3), GUN, 0.55); q.add(box((-0.6, 0, -0.3), (5.2, 2.15, 1.35), RED.but(bias=0.5), 0.4), box((-0.8, 0, 2.55), (6.4, 0.95, 0.5), STEELDK.but(bias=0.5), 0.2))
        q.add(box((-8.8, 0, -0.4), (1.5, 1.3, 2.3), REDDK, 0.5), box((-10.5, 0, -0.5), (0.45, 1.4, 2.5), RUBBER, 0.25))                                                                            # the stock
        q.add(tube([(-4.4, 0, -2.0), (-5.3, 0, -7.4)], [1.3, 1.15], WEBDK, 8, up=(0, 1, 0)), tube([(5.8, 0, -1.8), (5.4, 0, -7.0)], [1.25, 1.15], WEBDK, 8, up=(0, 1, 0)))                           # its grips
        q.add(box((0.9, 0, -4.2), (1.3, 1.05, 2.6), STEELDK, 0.35))                                                                                                                                 # the cell
        hull = loft([(5.2, 0.2, 2.0, 1.9, 3.0), (7.4, 0.3, 2.3, 2.7, 3.0), (9.6, 0.4, 2.2, 3.7, 3.0), (10.9, 0.45, 1.9, 3.9, 3.0)], RED, 18); hull.warp(lambda x, y, z: (z, y, x)); q.add(orient_out(hull, (8.0, 0, 0.3)))   # where the barrels part
        q.add(orient_out(loft([(10.4, 0.45, 2.15, 4.15, 3.0), (11.3, 0.45, 2.15, 4.15, 3.0)], STEEL, 18).warp(lambda x, y, z: (z, y, x)), (10.8, 0, 0.4)))
        for i, m in enumerate(MUZZLES):
            y = (0, 1, -1)[i]; d = unit((math.cos(FAN), y * math.sin(FAN), 0)); L = 7.2 if y == 0 else 6.0; at = np.array(m) - d * L; q.add(lathe([(0, 1.05), (L - 2.9, 1.05), (L - 2.9, 1.5), (L - 0.4, 1.62), (L, 1.4), (L, 0.95), (L - 1.4, 0.8), (L - 1.4, 0.05)], STEELDK, 14, False, False, 6).aim(at, d))
            if fine(): q.add(hoop(np.array(m) - d * 0.3, d, 1.5, 0.3, on(STEEL, 1.0), 15, 4), hoop(np.array(m) - d * 2.8, d, 1.45, 0.3, on(STEEL, 0.8), 15, 4))
        # the sight on its rail
        q.add(box((1.6, 0, 3.5), (0.9, 0.7, 0.7), GUN, 0.2), box((-3.0, 0, 3.5), (0.9, 0.7, 0.7), GUN, 0.2), lathe([(-5.4, 1.05), (-5.0, 1.35), (-3.6, 1.35), (-3.2, 1.0), (1.8, 1.0), (2.4, 1.45), (3.9, 1.45), (4.1, 1.1), (3.3, 0.95), (3.3, 0.05)], GUN.but(bias=0.3), 13, True, False).move(0, 0, 5.0), ball((3.5, 0, 5.0), (0.3, 0.9, 0.9), on(EMBER, 1.6), 9, 5))
        if fine():
            q.add(hoop((-2.4, 0, -3.3), (0, 1, 0), 1.35, 0.26, on(GUN, 0.4), 13, 4), *[box((x, s * 3.0 * (0.72 + 0.045 * (x - 6)), 1.7), (0.35, 0.6, 0.7), on(WINE, 1.2)) for x in (7.2, 8.5, 9.8) for s in (-1, 1)])
            q.add(*[stud((x, s * 2.15, -0.3), (0, s, 0), 0.42, STEEL, 1.6) for x in (-5.0, 3.8) for s in (-1, 1)], *[plate([(-0.24, 0.8), (-0.24, -0.8), (0.24, -0.8), (0.24, 0.8)], 0.2, on(STEEL.mix(HOT, 0.5, glow=False), 1.5)).aim((x, s * 2.2, -0.3), (0, s, 0)) for x in (-1.9, -0.7, 0.5) for s in (-1, 1)])
            q.add(box((0.9, 0, -5.6), (1.4, 1.15, 0.4), on(RED, 0.8), 0.15), *[box((0.9, s * 1.06, -3.9), (0.5, 0.12, 1.1), on(EMBER, 1.4)) for s in (-1, 1)])
        if best(): q.add(tube(smooth_path([(-7.4, 1.6, 0.6), (-4.6, 3.3, 1.6), (1.0, 3.5, 1.9), (5.4, 2.4, 1.6)], 13), 0.42, on(RUBBER, 0.9), 5), *[box((x, 0, 3.15), (0.28, 0.8, 0.22), on(STEEL, 1.0)) for x in (-6.4, -5.4, 3.9, 4.9)])
        return q
    def breech():  # the block on its right side that kicks back
        if far(): return box((-1.0, 0, 2.4), (2.0, 1.2, 0.6), STEEL)
        q = box((-1.6, 0, 1.9), (2.6, 2.25, 0.85), STEEL.but(bias=1.0), 0.3); q.add(tube([(-2.6, -1.8, 1.9), (-2.6, -4.2, 2.1)], [0.42, 0.5], on(STEELDK, 1.4), 6, up=(1, 0, 0)), ball((-2.6, -4.3, 2.1), 0.72, on(RUBBER, 1.6), 7, 5))
        if fine(): q.add(*[box((x, 0, 2.6), (0.18, 2.0, 0.28), on(STEELDK, 1.6)) for x in (-3.4, -2.8, -2.2, -1.6)])
        return q
    def coils():  # rings of light round each barrel, a strip down the housing
        q = Part()
        for i, m in enumerate(MUZZLES):
            y = (0, 1, -1)[i]; d = unit((math.cos(FAN), y * math.sin(FAN), 0))
            for b in (3.6, 4.7) if not far() else (4.0,): q.add(hooped(1.12, section(0.36, 0.34, 0.12), EMBER.but(bias=1.0), 15, least=6).aim(np.array(m) - d * b, d))
        if not far(): q.add(box((8.1, 0, 2.7), (1.9, 0.5, 0.22), EMBER.but(bias=1.6)))
        return q
    drop = hang(17.6, 7.4)
    return dict(hips=hips(), skirt=skirt(), chest=chest(), helm=helmet().move(0.0, 0, 35.2), pad=shoulder(), thigh=thighs(), shin=greave(), boot=boot(GUNDK.mix(GUN, 0.35), RUBBER, RED), sleeve=arms(), glove=fist(),
                blaster=blaster(), breech=breech(), coils=coils(), vents=vents(), core=core()), dict(skirt=drop, sleeve=past_elbow())


# --- The Sniper -----------------------------------------------------------------------------------------------------------------

YEL = Mat(0.97, 0.80, 0.235, 0.55); YELLT = Mat(1.0, 0.93, 0.56, 0.7); OCH = Mat(0.635, 0.465, 0.140, 0.2); OCHDK = Mat(0.330, 0.235, 0.090, 0.15)  # its yellow: paint, then dyed cloth
COALLT = Mat(0.265, 0.262, 0.285, 0.14); COALDK = Mat(0.070, 0.070, 0.085, 0.1); LENS = lit(1.0, 0.86, 0.36)

def lens(at, way, r, m=GUN, rim=STEEL):
    """A glass in its ring, lit."""
    q = lathe([(-1.2, r * 1.15), (0.5, r * 1.22), (0.9, r * 1.05), (0.6, r * 0.9)], m.but(bias=1.2), 17, True, False, 6).aim(at, way); at, way = np.array(at, float), unit(way)
    q.add(ball((0, 0, 0), (0.45, r * 0.92, r * 0.92), LENS.but(bias=2.0), 13, 6).aim(at + way * 0.45, way))
    if fine(): q.add(hoop(at + way * 0.65, way, r * 1.12, 0.26, on(rim, 1.9), 18, 4), ball((0, 0, 0), (0.25, r * 0.3, r * 0.3), on(GLINT, 2.8), 7, 4).aim(at + way * 0.85 + np.array((0, r * 0.32, r * 0.34)), way))
    return q
def slim(m, dk=None):
    q = loft([(12.0, 0, 4.4, 6.2), (14.5, 0, 5.6, 7.4), (18.5, 0, 5.7, 7.4), (21, 0, 5.5, 7.1)], m, 20, True, False); return q
def torso(m): return loft([(16.4, 0, 5.3, 6.9), (19, 0, 5.4, 7.0), (23, 0.3, 6.0, 8.0), (27.5, 0.5, 6.7, 9.4), (31.5, 0.1, 6.1, 9.4), (34.4, -0.4, 4.5, 6.4), (36.4, -0.5, 3.6, 4.3)], m, 26, False, True)
def pouches(q, places, z=18.2, m=WEB, dk=WEBDK):
    T = q.tree()
    for a in places: at, out = spot(T, a, z); o = (out[0], out[1], 0); q.add(box((0, 0, 0), (1.3, 1.6, 1.8), m.but(bias=0.7), 0.5).aim(at + out * 0.8, o), box((0.3, 0, 1.0), (1.2, 1.7, 0.75), dk.but(bias=1.2), 0.3).aim(at + out * 0.8, o))
    return q
def diamond(a): return 1 + 0.105 * math.cos(4 * a) + 0.05 * math.cos(2 * a)
def swept(fn):
    """A helmet's heights and outline swapped for another's while `fn` builds."""
    global corner, HR, HX, HZ; was = corner, HR, HX, HZ; corner = diamond; HZ = [-1.4, 0.6, 3.6, 7.2, 10.2, 12.4, 13.6, 14.1]; HR = [6.0, 7.0, 7.9, 8.0, 6.9, 4.7, 2.5, 0.4]; HX = [0.3, 0.4, 0.5, 0.2, -0.6, -1.5, -2.0, -2.2]
    try: return fn()
    finally: corner, HR, HX, HZ = was


RAILS = (42.3, 0.0, 0.7)  # where its rifle's rails end (BasicBlender.cs marks it: SniperMuzzle)


def sniper():
    """The recon trooper: slim yellow plate over a dark suit, a pointed helmet with three glasses on a ring, a long mantle off one shoulder; a rail rifle
    with its coils alight."""
    def chest():
        q = torso(SUIT); T = q.tree()
        if far(): return q.add(laid(T, [(33.0, -0.70, 0.70), (30.0, -1.05, 1.05), (24.6, -0.7, 0.7)], YEL, 0.9, 1.2, 9, 5, 0.6, 0.9), box((-8.6, 0, 27), (2.2, 4.4, 5.4), OCHDK))
        for z in (22.4, 20.0): q.add(laid(T, [(z + 1.3, -0.80, 0.80), (z - 1.1, -0.66, 0.66)], OCHDK, 0.5, 0.8, 11, 3, 0.2, 0.0, STEELDK, 0.26))
        q.add(laid(T, [(33.8, -0.62, 0.62), (31.4, -1.10, 1.10), (28.0, -1.02, 1.02), (23.8, -0.34, 0.34)], YEL, 0.9, 1.2, 13, 8, 0.6, 1.0, STEEL, 0.34, OCHDK, 0.6)); P = q.tree()
        for s in (-1, 1): q.add(laid(T, [(30.6, s * 1.25, s * 1.9), (24.4, s * 1.15, s * 1.75)], OCHDK, 0.7, 0.9, 6, 4, 0.2, 0.0, STEELDK, 0.26))
        q.add(lens(spot(P, 0.42, 30.0, 0.3)[0], spot(P, 0.42, 30.0)[1], 0.95))
        n = R(22, 10); A = np.linspace(0.6, tau - 0.6, n); g = np.array([[((4.0 + 1.3 * v) * math.cos(a) - 0.5, (4.9 + 1.7 * v) * math.sin(a), 34.4 + 3.0 * v - 0.8 * v * math.cos(a)) for a in A] for v in (0, 0.5, 1)]); q.add(surf(g, OCHDK, 0.7, SUITDK, False, (0, 0, 35), wall=YEL, walls='ts'))
        q.add(box((-8.4, 0, 27.4), (2.2, 4.6, 5.6), GUN, 0.8), upright([(20.6, 1.2), (21.2, 2.6), (33.4, 2.6), (34.2, 1.6)], STEELDK, 15).move(-11.0, 0, 0))  # the rifle's cell on its back
        if fine(): q.add(*[hoop((-11.0, 0, z), (0, 0, 1), 2.7, 0.4, on(YEL, 0.9), 17, 4) for z in (22.4, 32.0)], tube(smooth_path([(-9.6, 4.2, 24.0), (-6.0, 9.4, 22.0), (0.0, 10.4, 22.6), (4.4, 8.2, 25.0)], 13), 0.7, RUBBER.but(bias=0.8), 6), tube([(-10.4, -3.6, 32.0), (-11.2, -4.4, 44.0), (-13.4, -5.0, 52.0)], [0.38, 0.28, 0.14], on(STEELDK, 0.8), 5, up=(1, 0, 0)), rivets(P, [(s * 0.86, 30.8) for s in (-1, 1)] + [(s * 0.40, 25.4) for s in (-1, 1)], 0.42, STEEL, 2.2))
        if not far(): q.add(*[box((-13.7, 0, z), (0.3, 1.2, 0.42), LENS.but(bias=1.6)) for z in (24.4, 26.2, 28.0, 29.8)])
        return q
    def hips():
        q = slim(SUIT); q.add(band(18.6, 5.9, 7.6, 1.2, 0.7, WEBDK.but(bias=0.6), 2.1, 24))
        for s in (-1, 1): g = [[(rx * math.cos(s * 1.45 + 0.5 * f * k), ry * math.sin(s * 1.45 + 0.5 * f * k), z) for k in np.linspace(-1, 1, R(7, 3))] for z, rx, ry, f in ((17.6, 6.9, 8.6, 0.9), (14.6, 7.6, 9.4, 1.0), (11.2, 8.2, 10.0, 0.45))]; q.add(surf(np.array(g), YEL.but(bias=0.8), 0.7, None if far() else SUITDK, False, (0, 0, 15), wall=OCHDK, walls='tbs'))
        if not far(): pouches(q, (0.6, -0.6, 2.4, -2.4)); q.add(box((6.7, 0, 18.6), (0.5, 1.4, 1.2), on(STEEL, 1.8), 0.3))
        return q
    def cape():  # off its left shoulder, down its back to a point
        n, k = R(15, 6), rows(8, 3, 0.95); g = np.array([[((6.6 + 5.4 * u ** 0.7) * math.cos(a) - 0.6 - 1.8 * u, (9.4 + 3.8 * u ** 0.7) * (1 + 0.05 * u * math.sin(9 * a)) * math.sin(a), 35.6 - (17 + 13.5 * math.sin(pi * w) ** 0.8 * (0.35 + 0.65 * w)) * u - 1.4 * abs(w - 0.4) * (1 - u)) for w, a in ((w, 1.55 + 2.35 * w) for w in np.linspace(0, 1, n))] for u in k])
        q = surf(g, COALLT.mix(OCH, 0.25), 0.55, None if far() else COALDK, False, (0, 0, 20), wall=YEL, walls='sb'); c = n - 1
        for i in range(c * (len(k) - 2), c * (len(k) - 1)): q.m[i] = YEL
        if fine(): q.add(hem(g, 0.34, on(YEL, 0.8), out=0.1), *[tube(g[:, j], 0.34, on(YEL, 0.8), 5) for j in (0, -1)])
        return q
    def helm():
        def go():
            n = sides(32, 9); ring = lambda z, off=0.0: np.array([head(t, z, off) for t in np.arange(n) * tau / n]); q = skin([ring(z, -0.9) for z in (-1.2, 1.6, 7.0)], GUNDK, True, False)
            q.add(skin([ring(z) for z in ((6.2, 7.6, 9.2, 10.8, 12.4, 13.6, 14.05) if not far() else (6.2, 9.4, 12.4, 14.0))], YEL, False, True))
            q.add(patch((-1.3, 1.3), (1.6, 6.8), GUNDK, -0.25, 0.5, 17, 4, bias=0.7), patch((1.5, tau - 1.5), (-1.7, 6.4), YEL, 0.3, 0.8, 17, 4, STEEL if not far() else None, 0.32, flare=0.9), patch((-1.0, 1.0), (-1.7, 1.5), OCHDK, 0.5, 0.9, 11, 3, STEELDK if not far() else None, 0.3))
            if far(): return q.add(lens(np.array(head(0.42, 4.4, 0.6)), (1, 0.4, 0.2), 2.3))
            q.add(patch((-1.45, 1.45), (lambda w: 6.4 - 0.5 * abs(2 * w - 1) ** 2, lambda w: 8.0), YEL, 0.5, 1.0, 19, 3, STEEL, 0.32, bias=1.2))
            c = np.array(head(0.0, 4.4, 0.35)); w = unit((1, 0.0, 0.22)); q.add(lathe([(-1.0, 3.9), (0.5, 3.9), (0.9, 3.4), (0.9, 0.05)], GUN.but(bias=1.2), 19, False, False).aim(c, w))   # the ring of glasses: a great one, two small
            for y, z, r in ((1.35, 0.35, 1.95), (-1.75, 1.55, 1.05), (-1.75, -1.45, 1.05)): q.add(lens(c + w * 1.2 + np.array((0, y, z)), w, r, GUN, STEEL))
            q.add(tube(smooth_path([np.array(head(0, z, 0.15)) for z in (8.4, 10.6, 12.6)] + [np.array(head(pi, z, 0.15)) for z in (13.4, 11.0, 7.6)], R(17, 6)), [0.5] + [1.0] * (R(17, 6) - 2) + [0.5], on(YELLT, 0.9), 6, up=(0, 1, 0)))
            for s in (-1, 1): q.add(lathe([(-0.4, 2.3), (0.9, 2.3), (1.5, 1.6), (1.5, 0.05)], STEELDK.but(bias=0.8), 14, False, False, 6).aim(head(s * 1.72, 4.0, 0.2), (0, s, 0)))
            if fine(): q.add(box(np.array(head(1.72, 6.4, 1.8)), (2.6, 0.9, 1.0), GUN.but(bias=0.9), 0.3), lens(np.array(head(1.72, 6.4, 1.8)) + (2.7, 0, 0), (1, 0, 0), 0.72), *[tube([np.array(head(s * a, z, 0.05)) for a, z in ((0.45, 8.4), (0.62, 10.0), (1.0, 11.6), (1.8, 12.6))], 0.2, on(OCHDK, 0.7), 4) for s in (-1, 1)])
            return q
        return swept(go)
    def pad():
        q = pauldron(YEL, OCHDK, STEEL, (5.4, 5.0, 4.6), 0.34); return q
    def rifle():
        if far(): return box((-1.0, 0, 0), (8.0, 1.6, 2.2), GUN).add(box((-10.6, 0, -0.6), (1.8, 1.1, 2.2), OCHDK), box((24.0, 0, 1.9), (17.6, 1.0, 0.6), STEELDK), box((24.0, 0, -0.5), (17.6, 1.0, 0.6), STEELDK), box((1.6, 0, 4.4), (4.2, 1.2, 1.2), GUNDK))
        q = box((-0.4, 0, 0.2), (7.4, 1.6, 2.2), GUN, 0.5); q.add(box((0.2, 0, 0.0), (5.4, 1.95, 1.2), YEL.but(bias=0.5), 0.4), box((-10.8, 0, -0.6), (0.7, 1.2, 2.8), RUBBER, 0.3), tube([(-7.4, 0, 1.4), (-10.6, 0, 1.4)], [0.7, 0.7], STEELDK, 6), tube([(-7.0, 0, -1.2), (-10.6, 0, -2.6)], [0.6, 0.6], STEELDK, 6))
        q.add(tube([(-3.4, 0, -1.8), (-4.4, 0, -6.6)], [1.2, 1.05], WEBDK, 8, up=(0, 1, 0)), box((2.2, 0, -3.4), (1.6, 1.0, 1.8), STEELDK, 0.35))
        for z in (2.0, -0.6): q.add(orient_out(sweep([(6.6, 0, z), (30.0, 0, z), (41.2, 0, z)], [1.05, 1.0, 0.7], [0.75, 0.7, 0.5], STEELDK.but(bias=0.3), 8, p=4.0), (24, 0, z)))   # its two rails
        for x in (9.4, 21.4, 33.4): q.add(box((x, 0, 0.7), (1.0, 1.5, 2.4), YEL.but(bias=0.5), 0.35))
        q.add(box((9.6, 0, -2.2), (3.6, 1.1, 0.8), RUBBER, 0.3), box((41.4, 0, 2.0), (0.8, 0.95, 0.9), YEL.but(bias=0.7), 0.2), box((41.4, 0, -0.6), (0.8, 0.95, 0.9), YEL.but(bias=0.7), 0.2))
        q.add(box((1.4, 0, 5.0), (4.0, 1.4, 1.5), GUNDK, 0.4), box((0.8, 0, 3.1), (1.6, 0.7, 0.7), GUN, 0.2), lathe([(5.2, 1.5), (7.0, 1.7), (7.2, 1.3)], GUNDK, 14, False, False).move(0, 0, 5.0))
        if fine(): q.add(box((1.4, 1.45, 5.2), (2.6, 0.12, 0.4), on(LENS, 1.6)), *[stud((x, s * 1.95, 0.0), (0, s, 0), 0.38, STEEL, 1.8) for x in (-4.2, 4.4) for s in (-1, 1)], *[box((x, 0, 2.95), (0.22, 0.8, 0.24), on(STEEL, 1.0)) for x in (12.0, 13.2, 14.4, 15.6)], tube(smooth_path([(-6.6, 1.4, 0.6), (-4.0, 3.0, 1.0), (3.0, 3.0, 1.4), (8.0, 1.6, 1.0)], 11), 0.45, RUBBER.but(bias=0.8), 5))
        return q
    def bolt_():
        q = box((-3.4, 0, 2.7), (1.8, 1.2, 0.5), STEEL.but(bias=1.0), 0.2); return q if far() else q.add(tube([(-3.4, 1.0, 2.6), (-3.4, 3.2, 2.6)], [0.45, 0.5], on(STEEL, 1.6), 6, up=(1, 0, 0)))
    def glass():
        q = ball((7.1, 0, 5.0), (0.45, 1.25, 1.25), LENS.but(bias=2.2), 11, 6)
        q.add(box((25.4, 0, 0.7), (15.0, 0.42, 0.55), LENS.but(bias=1.0)))                                             # the light between its rails
        if not far(): q.add(*[hooped(1.45, section(0.32, 0.30, 0.1), LENS.but(bias=1.2), 12, least=6).aim((x, 0, 0.7), (1, 0, 0)) for x in (13.4, 15.6, 17.8, 25.4, 27.6, 29.8)])
        return q
    return dict(hips=hips(), chest=chest(), cape=cape(), helm=helm().move(0.6, 0, 35.4), pad=pad(), thigh=trouser(7.5, 3.6, 3.0, SUIT), shin=plated(), boot=boot(GUNDK.mix(GUN, 0.35), RUBBER, YEL, 0.94), sleeve=armplate(), glove=closed(SUITDK.mix(SUITLT, 0.35), YEL),
                rifle=rifle(), bolt=bolt_(), glass=glass()), dict(cape=hang(34.0, 6.0), sleeve=past_elbow())
def plated():
    q = lathe([(0.0, 2.7), (2.4, 3.05), (5.0, 2.7), (8.1, 2.35)], SUIT, 13, not far(), not far(), 5); n = R(9, 4); wrap = lambda x, r, w: [(x, r * math.sin(a), r * math.cos(a)) for a in np.linspace(-w, w, n)]
    q.add(surf(np.array([wrap(x, r, w) for x, r, w in ((-0.8, 3.4, 0.7), (1.6, 3.95, 1.15), (4.2, 3.6, 1.2), (6.9, 3.2, 1.0))]), YEL, 0.7, None if far() else SUITDK, False, (3.5, 0, 0), wall=OCHDK, walls='tbs'))
    return q if far() else q.add(tube([(-0.6, 0, 3.6), (1.6, 0, 4.15), (4.2, 0, 3.8), (6.8, 0, 3.4)], [0.3, 0.55, 0.5, 0.3], on(YELLT, 0.9), 5, up=(0, 1, 0)))
def armplate():
    q = squall.sleeve(SUIT, SUITLT, 3.3, 2.6)
    if far(): return q.paint(lambda c, w: OCHDK if c[0] > 14.5 else w)
    q.add(lathe([(14.6, 2.6), (14.9, 3.3), (18.4, 3.4), (21.2, 3.0), (21.5, 2.4)], YEL.but(bias=0.5), 15, False, False)); return q.add(*[hoop((x, 0, 0), (1, 0, 0), r, 0.3, on(STEEL, 1.0), 16, 4) for x, r in ((14.9, 3.35), (21.1, 3.05))], ball((12.0, 0, -2.2), (2.1, 2.1, 1.5), on(OCHDK, 0.7), 10, 6)) if fine() else q


# --- The Brute ------------------------------------------------------------------------------------------------------------------

RUST = Mat(0.830, 0.400, 0.255, 0.5); RUSTLT = Mat(0.960, 0.600, 0.420, 0.55); RUSTDK = Mat(0.440, 0.185, 0.130, 0.35); IRON = Mat(0.330, 0.320, 0.350, 0.75); IRONLT = Mat(0.560, 0.550, 0.580, 0.85); IRONDK = Mat(0.150, 0.145, 0.170, 0.6)
HIDE = Mat(0.780, 0.390, 0.270, 0.22); HIDEDK = Mat(0.480, 0.200, 0.150, 0.18); HIDELT = Mat(0.930, 0.600, 0.450, 0.2); TUSK = Mat(0.940, 0.870, 0.720, 0.35); FIRE = lit(1.0, 0.55, 0.16); FIREHOT = lit(1.0, 0.86, 0.45)
BARREL = [(16.5, 0, 7.2, 9.2), (20, 0.3, 8.8, 11.8), (26, 0.8, 10.8, 14.6), (31.5, 0.2, 10.8, 15.2), (35.5, -1.0, 8.8, 12.2), (38.5, -1.8, 5.2, 7.0)]

def trunk(m, k=1.0): return loft([(z, x, a * k, b * k) for z, x, a, b in BARREL], m, 34, False, True)
def loins(m, belt_, buckle):
    q = loft([(10.6, 0, 5.8, 8.2), (13.5, 0, 7.4, 9.8), (17.5, 0, 7.8, 10.2), (20.5, 0, 7.4, 9.6)], m, 24, True, False); q.add(band(17.8, 8.1, 10.5, 1.7, 0.9, belt_.but(bias=0.6), 2.1, 28)); return q.add(buckle.move(9.0, 0, 17.8))
def tasset(a, w, z0, z1, m, trim, rx=8.6, ry=11.2):
    """A plate hung from the belt at the angle `a`."""
    g = np.array([[((rx + 1.5 * v) * math.cos(a + w * k * (1 - 0.25 * v)), (ry + 1.5 * v) * math.sin(a + w * k * (1 - 0.25 * v)), z0 + (z1 - z0) * v - 1.3 * v * (1 - k * k)) for k in np.linspace(-1, 1, R(7, 3))] for v in np.linspace(0, 1, R(5, 3))]); q = surf(g, m.but(bias=0.8), 0.9, None if far() else IRONDK, False, (0, 0, (z0 + z1) / 2), wall=trim, walls='tbs')
    return q.add(hem(g, 0.4, on(trim, 0.9), out=0.1)) if fine() else q
def greaves(m, trim, under):
    q = lathe([(0.0, 3.6), (2.4, 4.0), (5.0, 3.6), (8.1, 3.3)], under, 14, not far(), not far(), 5); n = R(11, 4); wrap = lambda x, r, w: [(x, r * math.sin(a), r * math.cos(a)) for a in np.linspace(-w, w, n)]
    q.add(surf(np.array([wrap(x, r, w) for x, r, w in ((-1.0, 4.4, 0.8), (1.6, 5.1, 1.25), (4.4, 4.8, 1.35), (7.2, 4.6, 1.2))]), m, 0.9, None if far() else IRONDK, False, (3.5, 0, 0), wall=trim, walls='tbs')); return q.add(ball((-0.4, 0, 3.4), (2.6, 3.1, 2.0), on(trim, 0.8), 12, 7)) if fine() else q
def bigfist(at, s, m, plate_): return closed(m, plate_, s).move(at, 0, 0)
def stackpipe(x, y, z0, z1, r, m, trim): return Part().add(upright([(z0, r), (z1 - 1.6, r), (z1 - 1.4, r * 1.35), (z1, r * 1.45), (z1 - 0.1, r * 0.95), (z1 - 2.2, r * 0.8)], m, 14, True, False), upright([(z0 + 2.2, r * 1.18), (z0 + 3.2, r * 1.18)], on(trim, 0.8), 14, False, False)).move(x, y, 0)


def bruteA():
    """The siege hulk: a walking boiler in thick rust-red plate, its little helm sunk between shoulders like doors, a furnace behind the bars in its
    chest, two exhausts on its back, piston gauntlets as big as its head."""
    def chest():
        q = trunk(SUITDK); T = q.tree()
        for z in (22.6, 19.4): q.add(laid(T, [(z + 1.6, -1.0, 1.0), (z - 1.4, -0.9, 0.9)], RUSTDK, 0.6, 1.0, 13, 3, 0.2, 0.0, IRON, 0.32))
        q.add(laid(T, [(37.0, -0.75, 0.75), (33.0, -1.22, 1.22), (28.4, -1.24, 1.24), (24.0, -0.95, 0.95)], RUST, 1.1, 1.5, 21, 8, 0.7, 0.35, IRONLT, 0.46, RUSTDK, 0.7)); P = q.tree()
        c, w = spot(P, 0.0, 29.6, 0.0); w = unit((1, 0, 0.12)); q.add(lathe([(-2.0, 6.0), (0.6, 6.0), (1.5, 5.3), (1.3, 4.5), (-1.0, 4.4)], IRON.but(bias=1.0), 28, False, False, 8).aim(c, w), lathe([(-1.0, 4.4), (-1.0, 0.05)], IRONDK.but(bias=0.5), 22, False, False, 6).aim(c, w))
        for y in (-2.7, 0.0, 2.7): h = math.sqrt(4.7 ** 2 - y * y); q.add(tube([c + w * 1.1 + np.array((0, y, -h)), c + w * 1.7 + np.array((0, y, 0)), c + w * 1.1 + np.array((0, y, h))], 0.62, on(IRONLT, 1.4), 6, up=(0, 1, 0)))
        q.add(*[stud(c + w * 1.3 + np.array((0, 5.7 * math.cos(b), 5.7 * math.sin(b))), w, 0.55, IRONLT, 2.2) for b in np.arange(8) * tau / 8 + 0.39])
        q.add(upright([(21.0, 3.0), (22.4, 6.2), (34.0, 6.4), (37.4, 4.6), (38.2, 1.0)], IRON.but(bias=0.3), 24).move(-11.4, 0, 0), *[hoop((-11.4, 0, z), (0, 0, 1), 6.45, 0.55, on(RUST, 0.9), 26, 5) for z in (24.4, 32.4)], *[stackpipe(-12.4, s * 7.4, 25.0, 45.0, 2.1, IRONDK, RUST) for s in (-1, 1)])
        q.add(*[tube(smooth_path([(-11.6, s * 6.4, 25.4), (-9.0, s * 13.0, 23.0), (0.0, s * 13.4, 22.0), (6.4, s * 10.4, 25.4)], 15), 1.05, RUBBER.but(bias=0.8), 7) for s in (-1, 1)], rivets(P, [(s * a, z) for s in (-1, 1) for a, z in ((0.78, 35.0), (1.08, 31.4), (0.82, 25.4))], 0.62, IRONLT, 2.2))
        n = R(26, 11); A = np.linspace(0.75, tau - 0.75, n); g = np.array([[((6.4 + 1.8 * v) * math.cos(a) - 0.9, (8.0 + 2.0 * v) * math.sin(a), 36.0 + 4.6 * v - 1.2 * v * math.cos(a)) for a in A] for v in (0, 0.5, 1)]); q.add(surf(g, RUST, 1.0, SUITDK, False, (0, 0, 37), wall=IRONLT, walls='ts'))  # its gorget
        return q
    def hips():
        q = loins(SUITDK, WEBDK, box((0, 0, 0), (0.7, 2.6, 2.0), on(IRONLT, 1.8), 0.5)); q.add(tasset(0.0, 0.42, 16.6, 8.8, RUST, IRONLT), *[tasset(s * 1.35, 0.52, 16.8, 9.2, RUST, IRONLT) for s in (-1, 1)], tasset(pi, 0.5, 16.8, 10.0, RUSTDK, IRON)); return q
    def helm():
        q = loft([(-3.6, 0.4, 5.4, 5.2, 2.6), (-1.0, 0.6, 5.9, 5.6, 2.7), (2.4, 0.5, 5.8, 5.6, 2.6), (5.0, 0.0, 5.0, 4.9, 2.4), (6.6, -0.5, 3.2, 3.2, 2.2), (7.1, -0.6, 1.0, 1.0, 2.0)], RUST, 24, True, True); T = q.tree()
        q.add(laid(T, [(2.6, -0.95, 0.95), (0.2, -0.95, 0.95)], IRONDK, 0.1, 0.4, 13, 3, 0.1, 0.0, IRONLT, 0.42)); q.add(laid(T, [(-0.3, -0.16, 0.16), (-3.4, -0.10, 0.10)], IRONLT, 0.5, 0.7, 5, 3)); q.add(*[box(spot(T, s * a, -2.2, 0.15)[0], (0.3, 0.22, 0.8), on(IRONDK, 1.4)) for s in (-1, 1) for a in (0.34, 0.52, 0.70)])
        q.add(tube(smooth_path([(6.2, 0, 3.2), (4.6, 0, 6.4), (-0.6, 0, 8.2), (-5.2, 0, 5.4)], 13), [0.6] + [1.1] * 11 + [0.6], on(IRONLT, 0.9), 6, up=(0, 1, 0))); return q
    def eyes_(): return Part().add(*[box((6.35, s * 2.2, 1.4), (0.35, 1.35, 0.55), FIREHOT.but(bias=2.2)).turn('z', 0) for s in (-1, 1)])
    def heat():
        c = np.array(spot(trunk(SUITDK).tree(), 0.0, 29.6, 0.0)[0]); q = lathe([(0.0, 4.2), (0.9, 3.4), (1.2, 0.05)], FIRE.but(bias=0.4), 20, False, False, 6).aim(c + np.array((1.6, 0, 0)), (1, 0, 0.12)); q.add(*[upright([(43.2, 1.7), (43.6, 0.05)], FIRE.but(bias=1.0), 12, False, False).move(-12.4, s * 7.4, 0) for s in (-1, 1)]); return q
    def pad():
        q = pauldron(RUST, RUSTDK, IRONLT, (9.2, 8.6, 8.0), 0.30); return q.add(*[claw([(x, 2.2, 6.4), (x * 1.1, 4.0, 9.4), (x * 1.2, 5.2, 12.4)], 1.5, IRONLT, n=7, steps=5) for x in (-3.6, 3.6)])
    def upper(): return lathe([(-1.0, 3.8), (1.0, 4.9), (6.0, 4.7), (10.6, 4.0)], SUIT, 14, True, True, 5).add(hoop((7.6, 0, 0), (1, 0, 0), 4.6, 0.5, on(RUST, 0.7), 16, 5))
    def fore():
        q = lathe([(-1.6, 3.6), (0.2, 5.0), (4.6, 6.2), (8.2, 6.6), (8.8, 5.4)], RUST, 20, True, True, 6); q.add(*[hoop((x, 0, 0), (1, 0, 0), r, 0.55, on(IRONLT, 0.9), 22, 5) for x, r in ((0.6, 5.1), (8.0, 6.6))], ball((-0.6, 0, -4.0), (3.4, 3.4, 2.4), on(IRON, 0.7), 12, 7))
        for y in (-1, 1): q.add(tube([(1.0, y * 5.6, -1.6), (5.4, y * 6.8, -1.6)], 1.15, on(IRONDK, 0.8), 8), tube([(5.0, y * 6.8, -1.6), (11.0, y * 6.0, -1.2)], 0.65, on(IRONLT, 1.0), 7))
        return q.add(bigfist(8.2, 1.92, SUITLT.mix(IRONDK, 0.5), RUST), *[ball((18.2, y, 2.0), (1.5, 1.3, 1.6), on(IRONLT, 1.4), 9, 6) for y in (-3.8, -1.3, 1.2, 3.6)])
    return dict(hips=hips(), chest=chest(), helm=helm(), eyes=eyes_(), heat=heat(), pad=pad(), thigh=trouser(7.5, 4.9, 4.2, SUIT), shin=greaves(RUST, IRONLT, SUITDK), boot=boot(IRONDK, RUBBER, RUST, 1.2), upper=upper(), fore=fore()), {}


def veins(T, rows_, r=0.34, off=0.12):
    """Cracks of fire over the skin: each a wandering line of (angle, z)."""
    q = Part()
    for k, pts in enumerate(rows_):
        P = [spot(T, a, z, off)[0] for a, z in pts]; q.add(tube(smooth_path(P, R(4 * len(P), 5)), np.linspace(r * 1.25, r * 0.4, R(4 * len(P), 5)), FIRE.but(bias=1.6), 5, least=3))
    return q


def bruteB():
    """The horned berserker: today's beast grown up: bare rust hide over a gorilla's shoulders, great curved horns, bone spines down its back, an iron
    collar and broken chains, cracks of fire that open as it rages."""
    def meat():
        q = trunk(HIDE)
        for s in (-1, 1): q.add(ball((7.6, s * 5.6, 30.4), (4.6, 6.4, 4.8), HIDE, 16, 10), ball((-3.0, s * 7.6, 35.0), (6.6, 7.0, 5.4), HIDE, 16, 10), ball((-6.4, s * 7.8, 27.6), (5.4, 6.8, 7.6), HIDE, 14, 9), *[ball((9.6 - 0.5 * i, s * 2.7, 24.6 - 3.0 * i), (1.9, 2.5, 1.7), HIDELT, 11, 7) for i in range(3)])
        return q
    def chest():
        q = meat(); T = q.tree(); q.add(strap(T, [(1.35, 35.6), (0.75, 31.6), (0.1, 26.4), (-0.6, 22.4), (-1.2, 19.4)], 1.9, WEBDK, 0.5, 18, 1.4, IRON))
        at, out = spot(T, 0.42, 29.0, 1.0); q.add(lathe([(-0.4, 2.7), (0.6, 2.7), (0.9, 2.0), (0.5, 1.5)], on(IRONLT, 1.8), 18, True, False).aim(at, out))
        for i in range(5): z = 37.6 - 4.2 * i; x = -7.4 - 5.2 * math.sin(0.35 + 0.48 * i); L = 11.5 - 1.2 * i; q.add(*[claw([(x + 1.5, y, z), (x - 0.55 * L, y * 1.7, z + 0.42 * L), (x - 1.0 * L, y * 2.3, z + 1.05 * L)], (2.5 if y == 0 else 1.7) - 0.18 * i, TUSK, n=8, steps=6) for y in ((0,) if i % 2 == 0 else (-4.2, 0, 4.2))])
        n = R(30, 12); q.add(tube([(8.2 * math.cos(a) + 0.2, 9.0 * math.sin(a), 37.0 - 1.4 * math.cos(a)) for a in np.arange(n) * tau / n], 1.7, IRON.but(bias=0.7), 8, closed=True, up=(0, 0, 1)), *[claw([(9.2 * math.cos(a), 10.0 * math.sin(a), 37.0 - 1.4 * math.cos(a)), (12.6 * math.cos(a), 13.6 * math.sin(a), 38.0 - 1.4 * math.cos(a))], 1.15, IRONLT, n=6, steps=4) for a in (0.6, 1.1, -0.6, -1.1, 0.0)])
        for k in range(5): z = 34.6 - 2.5 * k; q.add(hoop((9.4 + 0.7 * math.sin(k), -4.6 - 0.2 * k, z), (1, 0, 0) if k % 2 else (0.2, 1, 0), 1.35, 0.42, on(IRONLT, 1.4), 13, 5, ry=1.8))  # a broken chain
        return q
    def hips():
        q = loins(HIDEDK, WEBDK, lathe([(-0.4, 3.0), (0.6, 3.0), (1.0, 2.2), (1.0, 0.05)], on(IRONLT, 1.8), 18, True, False)); g = [[((8.4 + 2.0 * v) * math.cos(a), (10.6 + 1.8 * v) * math.sin(a), 16.8 - (6.4 + 2.2 * abs(math.sin(4.5 * a + 0.6))) * v) for a in np.arange(40) * tau / 40] for v in np.linspace(0, 1, 5)]
        return q.add(surf(np.array(g), WEB.mix(HIDEDK, 0.35), 0.6, WEBDK, True, (0, 0, 13), wall=WEBDK))
    def helm():
        q = Part().add(ball((0, 0, 0), (6.4, 5.8, 6.2), HIDE, 18, 12), ball((3.8, 0, -3.0), (4.6, 5.0, 3.4), HIDELT, 14, 9), ball((4.2, 0, 2.8), (3.2, 5.6, 1.7), HIDEDK, 14, 7))
        q.add(loft([(-6.2, 3.8, 4.7, 5.0, 2.6), (-4.6, 4.2, 5.2, 5.5, 2.6), (-2.6, 4.2, 5.0, 5.4, 2.6)], IRON.but(bias=1.0), 20, True, False), *[tube([(8.6, y, -2.8), (9.3, y, -4.6), (8.4, y, -6.0)], 0.45, on(IRONLT, 1.6), 5, up=(0, 1, 0)) for y in (-2.8, -0.95, 0.95, 2.8)])   # its iron jaw
        for s in (-1, 1): q.add(claw(smooth_path([(-0.6, s * 4.4, 3.6), (-1.0, s * 9.6, 5.4), (1.4, s * 13.8, 9.2), (6.6, s * 14.0, 14.6)], 12), 2.7, TUSK, n=11, steps=12), hoop((-0.8, s * 6.4, 4.2), (-0.1, s * 1.0, 0.32), 2.7, 0.55, on(IRONLT, 1.2), 15, 5), claw([(7.4, s * 4.0, -4.0), (9.4, s * 4.8, -1.2), (9.6, s * 5.0, 2.2)], 1.0, TUSK, n=6, steps=5), claw([(-1.0, s * 5.4, 0.6), (-3.0, s * 8.4, 1.2), (-5.0, s * 10.0, 0.2)], 1.5, HIDEDK, n=6, steps=5))
        return q
    def eyes_(): return Part().add(*[ball((0, 0, 0), (0.6, 1.35, 0.75), FIREHOT.but(bias=2.4), 9, 6).turn('x', -s * 0.30).move(6.3, s * 2.5, 1.0) for s in (-1, 1)])
    def heat():
        T = meat().tree(); L = [[(0.9, 34), (0.75, 31.5), (0.95, 29), (0.7, 26.5), (0.9, 24)], [(0.75, 31.5), (0.5, 32.4), (0.35, 33.6)], [(-0.55, 34.6), (-0.7, 32), (-0.5, 29.6), (-0.75, 27), (-0.6, 24.6), (-0.8, 22)], [(-0.7, 32), (-1.0, 31.4), (-1.2, 29.6)], [(1.9, 36), (2.1, 33), (1.95, 30), (2.2, 27), (2.0, 24)], [(-1.9, 36), (-2.1, 33), (-1.95, 30), (-2.2, 27), (-2.0, 24)], [(2.1, 33), (2.45, 32), (2.7, 30.4)], [(-2.1, 33), (-2.45, 32), (-2.7, 30.4)]]; return veins(T, L, 0.5)
    def upper(): return Part().add(ball((0.4, 0, 0), (6.0, 5.8, 5.8), HIDE, 16, 10), ball((5.6, 0, 0.8), (5.4, 4.7, 5.0), HIDE, 14, 9), lathe([(0, 4.4), (10.4, 3.8)], HIDEDK, 14, False, True, 5))
    def fore():
        q = lathe([(-1.4, 3.4), (1.0, 5.0), (4.2, 5.7), (8.6, 4.6)], HIDE, 18, True, False, 6); q.add(lathe([(3.0, 5.7), (3.3, 6.5), (8.6, 5.7), (8.9, 4.4)], IRON.but(bias=0.8), 20, False, False), *[hoop((x, 0, 0), (1, 0.12 * (-1) ** i, 0), 6.5 - 0.12 * i, 0.62, on(IRONLT, 1.0), 20, 5) for i, x in enumerate((4.0, 6.0, 8.0))], *[claw([(5.8, 5.6 * math.sin(a), 5.6 * math.cos(a)), (6.6, 9.0 * math.sin(a), 9.0 * math.cos(a))], 1.15, TUSK, n=6, steps=4) for a in (pi, pi - 0.8, pi + 0.8)])
        return q.add(bigfist(8.0, 1.95, HIDE, None), *[ball((18.0, y, 2.4), (1.5, 1.4, 1.5), on(HIDELT, 0.7), 9, 6) for y in (-3.9, -1.3, 1.25, 3.7)])
    return dict(hips=hips(), chest=chest(), helm=helm(), eyes=eyes_(), heat=heat(), thigh=trouser(7.5, 5.3, 4.4, HIDE), shin=greaves(IRON, IRONLT, HIDE), boot=boot(HIDEDK, WEBDK, IRON, 1.2), upper=upper(), fore=fore()), {}


def bruteC():
    """The wrecker: a trooper as wide as a door in riveted rust plate and a leather apron, a welder's mask with one burning slit, and a maul with a
    furnace for a head, held in both hands."""
    def chest():
        q = trunk(SUITDK, 0.92); T = q.tree(); q.add(laid(T, [(35.6, -0.95, 0.95), (31.0, -1.15, 1.15), (25.0, -0.95, 0.95), (19.6, -0.70, 0.70)], WEB, 0.9, 1.2, 19, 9, 0.6, 0.0, WEBDK, 0.4)); q.add(laid(T, [(36.6, -0.62, 0.62), (33.6, -1.0, 1.0), (29.6, -0.86, 0.86)], RUST, 2.0, 1.2, 17, 5, 0.7, 0.5, IRONLT, 0.44)); P = q.tree()
        q.add(*[strap(P, [(s * 0.62, 36.0), (s * 0.95, 33.6), (s * 1.5, 30.0), (s * 1.9, 24.0)], 1.5, WEBDK, 0.5, 14, 1.3, IRON) for s in (-1, 1)], rivets(P, [(s * a, z) for s in (-1, 1) for a, z in ((0.5, 35.4), (0.82, 32.8), (0.62, 30.8))], 0.6, IRONLT, 2.2), *[box(np.array(spot(P, s * 0.34, 25.2, 0.3)[0]), (0.6, 2.0, 1.7), WEBDK.but(bias=1.0), 0.4) for s in (-1, 1)])
        for s in (-1, 1): q.add(upright([(20.0, 1.0), (21.0, 3.5), (34.0, 3.5), (35.6, 2.4), (36.6, 0.9)], RUST.but(bias=0.3), 18).move(-11.4, s * 4.2, 0), upright([(36.4, 1.0), (38.2, 1.0)], on(IRONLT, 1.0), 9).move(-11.4, s * 4.2, 0), *[hoop((-11.4, s * 4.2, z), (0, 0, 1), 3.6, 0.42, on(IRONLT, 0.9), 18, 4) for z in (23.6, 32.0)], tube(smooth_path([(-11.4, s * 4.2, 38.0), (-8.0, s * 9.0, 40.0), (-1.0, s * 12.6, 37.0), (4.0, s * 11.0, 32.0)], 15), 0.75, RUBBER.but(bias=0.8), 6))
        return q
    def hips():
        q = loins(SUITDK, WEBDK, box((0, 0, 0), (0.7, 2.4, 1.9), on(IRONLT, 1.8), 0.5)); q.add(tasset(0.0, 0.62, 16.8, 5.8, WEB, WEBDK), *[tasset(s * 1.4, 0.46, 16.8, 9.8, RUST, IRONLT) for s in (-1, 1)])
        T = q.tree(); at, out = spot(T, 2.2, 15.0, 1.4); return q.add(box((0, 0, 0), (1.6, 2.4, 2.6), WEBDK.but(bias=0.8), 0.6).aim(at, (out[0], out[1], 0)))
    def helm():
        q = ball((-0.8, 0, 1.0), (6.2, 6.0, 6.6), SUITDK, 18, 12); q.add(ball((-0.6, 0, 1.6), (6.7, 6.6, 6.9), RUSTDK, 20, 12)); dome = lambda v: 1.0 if v < 0.72 else 1 - 0.62 * ((v - 0.72) / 0.28) ** 2; g = np.array([[(6.6 * math.cos(a) * dome(v) + 0.8 + 0.9 * (1 - abs(2 * v - 1)), 7.0 * math.sin(a) * (1 - 0.18 * max(0, 0.45 - v)) * dome(v), -6.2 + 14.6 * v + 1.2 * (1 - dome(v))) for a in np.linspace(-1.35, 1.35, R(17, 7))] for v in np.linspace(0, 1, R(13, 6))]); q.add(surf(g, RUST, 1.0, IRONDK, False, (0, 0, 0), wall=IRONLT, walls='tbs')); T = q.tree()
        q.add(box((7.9, 0, 1.4), (0.8, 4.3, 1.75), IRON.but(bias=1.4), 0.5), *[stud((8.6, y, z), (1, 0, 0), 0.42, IRONLT, 2.4) for y in (-3.7, 3.7) for z in (0.3, 2.5)], *[box((7.7, y, -3.2), (0.4, 0.32, 1.3), on(IRONDK, 1.6)) for y in (-2.4, -1.2, 0, 1.2, 2.4)])
        q.add(*[lathe([(-0.4, 2.2), (0.9, 2.2), (1.4, 1.4), (1.4, 0.05)], IRONLT.but(bias=0.8), 15, False, False, 6).aim((0.2, s * 6.3, 1.0), (0, s, 0)) for s in (-1, 1)], band(4.4, 6.0, 6.3, 0.8, 0.6, WEBDK.but(bias=0.7), 2.0, 24)); return q
    def eyes_(): return box((8.75, 0, 1.4), (0.2, 3.1, 0.62), FIREHOT.but(bias=2.4))
    def pad(): return pauldron(RUST, RUSTDK, IRONLT, (7.6, 7.0, 6.4), 0.32)
    def maul():
        q = tube([(-19.0, 0, 0), (24.0, 0, 0)], [1.25, 1.35], IRONDK, 10); q.add(*[lathe([(-1.0, 1.4), (-0.7, 2.0), (0.7, 2.0), (1.0, 1.4)], on(IRONLT, 0.8), 13, False, False).move(x, 0, 0) for x in (-18.6, 6.0, 18.6)], *[hoop((x, 0, 0), (1, 0.2, 0), 1.45, 0.42, on(WEB, 0.8), 11, 4) for x in list(np.linspace(-16, -9, 7)) + list(np.linspace(-5, 3, 7))])
        q.add(loft([(-9.0, 0, 5.0, 5.0, 4.0), (-8.2, 0, 5.7, 5.7, 4.0), (-4.8, 0, 5.5, 5.5, 4.0), (-4.3, 0, 4.5, 4.5, 4.0), (4.3, 0, 4.5, 4.5, 4.0), (4.8, 0, 5.5, 5.5, 4.0), (8.2, 0, 5.7, 5.7, 4.0), (9.0, 0, 5.0, 5.0, 4.0)], RUST, 28, True, True).move(25.0, 0, 0)); q.add(*[band(z, 5.7, 5.7, 0.8, 0.5, on(IRONLT, 0.9), 4.0, 28).move(25.0, 0, 0) for z in (-6.5, 6.5)], *[claw([(25.0 + x, y, z * 8.6), (25.0 + x * 1.1, y * 1.1, z * 12.0)], 1.3, IRONLT, n=6, steps=4) for x in (-2.7, 2.7) for y in (-2.7, 2.7) for z in (-1, 1)])
        return q
    def coals():
        q = Part()
        for a in range(4): q.add(*[box((25.0 + 4.55 * math.cos(a * pi / 2) + dy * math.sin(a * pi / 2), 4.55 * math.sin(a * pi / 2) - dy * math.cos(a * pi / 2), 0), (0.35 if a % 2 == 0 else 0.62, 0.62 if a % 2 == 0 else 0.35, 3.3), FIRE.but(bias=1.6)) for dy in (-2.4, 0, 2.4)])
        return q
    return dict(hips=hips(), chest=chest(), helm=helm(), eyes=eyes_(), pad=pad(), thigh=trouser(7.5, 4.9, 4.2, SUIT), shin=greaves(RUST, IRONLT, SUITDK), boot=boot(WEBDK, RUBBER, IRON, 1.2), sleeve=squall.sleeve(SUIT, RUSTDK, 5.0, 4.4), glove=closed(WEBDK, RUST, 1.35),
                maul=maul(), heat=coals()), dict(sleeve=past_elbow())


squall.KIN = KIN = dict(Grunt=grunt, Sniper=sniper, BruteA=bruteA, BruteB=bruteB, BruteC=bruteC)
squall.STANDS = dict(Grunt=('hips', 'skirt', 'chest', 'helm'), Sniper=('hips', 'cape', 'chest', 'helm'), **{'Brute' + k: ('hips', 'chest') for k in 'ABC'})
squall.CLOTHS = ('skirt', 'cape')

if __name__ == '__main__':
    Model.LODS = Model.LODS if len(Model.LODS) == 1 else (1.0, 0.58, 0.30)
    if os.environ.get('LEVEL'): Model.LODS = (float(os.environ['LEVEL']),)
    for name in sys.argv[2:] or KIN: write('%s/%s.bytes' % (sys.argv[1], name), name)

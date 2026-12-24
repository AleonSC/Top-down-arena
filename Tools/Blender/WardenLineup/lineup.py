"""The Warden's lineup, one function a figure: its pose, its clothes, its kit."""
import os
import numpy as np
from clay import *
from parts import *

ROSTER, VIEW = {}, {}


def figure(name, edge, scale=1., **view):
    """Puts a figure on the roster: its name, its neon edge, its size beside the others, the angle its portrait is taken from (yaw, pitch)."""
    def wrap(fn):
        ROSTER[name], VIEW[name] = (fn, edge, scale), view
        return fn
    return wrap


HERE = os.path.dirname(os.path.abspath(__file__))
FONTS = os.path.join(HERE, '..', '..', '..', 'Assets', 'Resources', 'Fonts')
FONT, STENCIL = os.path.join(FONTS, 'Rajdhani-Bold.ttf'), os.path.join(FONTS, 'Rajdhani-Bold.ttf')
KHAKI, NAVYCAP, STICK = (.78, .68, .48), (.16, .2, .32), (.2, .22, .3)


@figure('Guard', (.35, .55, 1.))
def guard(fig, sarge=False):
    """Khaki, a gold star, a side-handled nightstick up at his side, the other fist on his belt. The Sergeant: gold chevrons and a gold cap band."""
    p = Pose(18, ((-2.5, -6.8, -.35), (4., 7., .3)), lean=.03, twist=.12, look=(.0, .06, 0))
    H, C = p.hip, p.chest
    for i in (0, 1):
        boot(fig, 'Boot' + 'LR'[i], p.feet[i], (-1, 1)[i])
    tr = trousers(fig, p, SLACKS, (4.7, 4., 3.4), hem=3.9, stripe=GOLD if sarge else mix(KHAKI, SLACKS, .25), end=.45)
    if sarge:                       # the stick on his shoulder, the other hand sending them in
        hr = aim(C.w(10.5, 13.6, 7.), unit((-.62, .02, .8)), (1, .1, .6))
        hl = Fr(C.w(20.5, -12.5, 13.5), yaw=-.12, pitch=-.06, roll=-.5)
        wl = palm(fig, 'HandL', hl, -1, SKIN, point=True)
    else:
        hr = aim(C.w(12.5, 14.5, 7.5), unit((.38, .3, .87)), (1, -.25, -.3))
        hl = aim(H.w(7.6, -9.2, .6), (.1, -.35, .9), (.45, .85, -.15))
        wl = hand(fig, 'HandL', hl, -1, SKIN, g=.5)
    d = hr.R[:, 2]
    wr = hand(fig, 'HandR', hr, 1, SKIN, g=1.2)
    sh = shirt(fig, p, KHAKI, (wl, wr), seed=4, cuff=mix(KHAKI, WHITE, .15), bend=((-.35, -1, -.1), (-.5, 1, -.7)))
    collar(fig, p, sh.body, mix(KHAKI, WHITE, .12), tie=INK, clip=GOLD)
    for s in (-1, 1):
        pocket(fig, 'Pocket' + 'LR'[s > 0], sh.body, C, s * 5., 9.2, mix(KHAKI, WHITE, .05), button=GOLD)
    straps(fig, C, sh, mix(KHAKI, SLACKS, .3), GOLD)
    badge(fig, 'Badge', seat(lambda P: sh.body(P) - .3, C, .56, 12.7, .1, True), 1.8, GOLD, kind='star')
    g = belt(fig, p, lambda P: any_(sh.torso(P), tr(P)), z=-.6)
    pouch(fig, 'PouchA', g, H, .95, -.9, LEATHER, stud=GOLD)
    pouch(fig, 'PouchB', g, H, 1.75, -1.2, INK, 1.9, 2., stud=STEEL)
    pouch(fig, 'PouchC', g, H, 2.7, -1.2, INK, 2.2, 1.8, 1., stud=STEEL)
    radio(fig, g, H, -2.15, -.8, sh, C)
    if sarge:
        chevrons(fig, sh, C)
    h = p.head()
    head(fig, h, SKIN, brow=.55, moustache=((.22, .14, .1), 'walrus' if sarge else 'tash'), hair=(.2, .13, .09), jaw=1.1 if sarge else 1.05, mouth='shout' if sarge else 'scowl')
    cap_(fig, h, NAVYCAP, GOLD if sarge else INK, GOLD, crest='crest', bandmat='gold' if sarge else 'cloth', strapcol=GOLD if sarge else None)
    baton(fig, aim(hr.o, np.cross(d, (0, .3, 1)), d), 35., STICK)


def chevrons(fig, sh, C, col=GOLD, n=3):
    """A sergeant's stripes on each upper sleeve."""
    for i, s in enumerate((-1, 1)):
        A = sh.arms[i]
        u = unit(A.b - A.a)
        out = C.d(.25, s, .3)
        out = unit(out - u * float(out @ u))
        w = np.cross(u, out)
        for k in range(n):
            mid = A.a + u * (1.6 + 1.55 * k)
            pts = [mid + w * x + u * (abs(x) * .62) + out * 5 for x in (-2.7, -1.35, 0, 1.35, 2.7)]
            q = cast(sh, pts, -out)
            fig.strap(f'Chevron{"LR"[i]}{k}', sh, [q[0], q[1], q[2] - u * .1], .48, 'gold', col, .28, n=16)
            fig.strap(f'Chevron{"LR"[i]}{k}b', sh, [q[2] - u * .1, q[3], q[4]], .48, 'gold', col, .28, n=16)


@figure('Sergeant', (.35, .55, 1.), 1.08)
def sergeant(fig):
    guard(fig, True)


SILVER, NAVY = (.85, .88, .93), (.2, .26, .44)


@figure('SecurityGuard', (.42, .61, .7))
def security(fig):
    """Navy, a silver badge, SECURITY across his back, dark glasses; the pistol levelled in both hands."""
    p = Pose(17.4, ((-5.2, -7.4, -.45), (4.6, 7.2, .15)), lean=.1, twist=-.05, look=(0, .05, .05))
    H, C = p.hip, p.chest
    for i in (0, 1):
        boot(fig, 'Boot' + 'LR'[i], p.feet[i], (-1, 1)[i])
    tr = trousers(fig, p, SLACKS, (4.8, 4.1, 3.4), hem=3.9, seed=5, stripe=mix(SLACKS, SILVER, .45))
    grip = Fr((21.5, 1.6, 30.2), 0, -.02, 0)
    hr = aim(grip.w(-.9, 0, -2.9), grip.d(.26, 0, 1), grip.d(1, 0, 0))
    hl = aim(grip.w(-.2, -.9, -3.9), grip.d(.3, .1, 1), grip.d(1, .2, 0))
    wr = hand(fig, 'HandR', hr, 1, GLOVE, 'leather', g=1.35, trigger=True, cuff=mix(GLOVE, WHITE, .12))
    wl = hand(fig, 'HandL', hl, -1, GLOVE, 'leather', g=2.5, cuff=mix(GLOVE, WHITE, .12))
    sh = shirt(fig, p, NAVY, (wl, wr), broad=1.05, seed=8, cuff=False, bend=((-.2, -1, -.75), (-.2, 1, -.75)), reach=22.5)
    collar(fig, p, sh.body, mix(NAVY, WHITE, .08), 1.05, tie=INK, clip=SILVER)
    for s in (-1, 1):
        pocket(fig, 'Pocket' + 'LR'[s > 0], sh.body, C, s * 5.2, 9., mix(NAVY, WHITE, .06), button=SILVER)
    straps(fig, C, sh, mix(NAVY, INK, .4), SILVER, 1.05, rank=0)
    badge(fig, 'Badge', seat(lambda P: sh.body(P) - .3, C, .54, 12.8, .1, True), 1.7, SILVER, 'metal', 'crest')
    # the band across his back
    back = Fr(C.w(0, 0, 11.2), R=C.R @ Fr(yaw=np.pi).R)
    fig.patch('BackBand', sh.body, back, 8.2, 2., 'cloth', (.95, .96, .97), .2, corner=.2, nu=41)
    fig.text('BackText', 'SECURITY', lambda P: sh.body(P) - .2, back, 3.3, 'cloth', (.08, .1, .2), .08, FONT, 1.02)
    g = belt(fig, p, lambda P: any_(sh.torso(P), tr(P)), z=-.6, buckle=SILVER)
    pouch(fig, 'MagsA', g, H, -.72, -.9, INK, 1.25, 2.3, stud=SILVER)
    pouch(fig, 'MagsB', g, H, -1.12, -.9, INK, 1.25, 2.3, stud=SILVER)
    pouch(fig, 'Cuffs', g, H, 2.6, -1., INK, 2., 1.9, stud=SILVER)
    hol = seat(tr, H, 1.45, -3.4, 1.2)
    fig.clay('Holster', lambda P: cut(slab(hol(P), [(-2.1, 3.4), (2.3, 3.4), (2., -1.), (1.3, -4.8), (-1.2, -4.8), (-1.7, -.5)], 1.25, .55, (1, 2, 0)), slab(hol(P), [(-1.5, 4.4), (1.8, 4.4), (1.5, -1.), (.8, -4.2), (-.7, -4.2)], .7, .3, (1, 2, 0)), .1), 'leather', INK, .13)
    radio(fig, g, H, -2.2, -.8, sh, C)
    h = p.head()
    head(fig, h, SKIN, brow=.4, hair=(.12, .09, .08), jaw=1.18, nose=.92, stubble=.18, brows=(.12, .09, .08))
    shades(fig, h)
    c = curve([h.w(-.4, -6.1, -.6), h.w(-1.6, -5.9, -3), h.w(-2.4, -4.9, -6), C.w(-3.6, -4.2, 17.5)], 120)
    w = np.linspace(0, 18 * 2 * np.pi, 120)
    fig.put('EarPiece', tube(c + np.stack([np.cos(w), np.sin(w), 0 * w], 1).astype(F) * .22, .13, 120, 6, smooth=False), 'rubber', (.8, .82, .86))
    cap_(fig, h, (.13, .17, .3), mix(SILVER, INK, .5), SILVER, crest='crest')
    pistol(fig, grip, SILVER)


def shades(fig, h, col=(.03, .035, .05)):
    """Dark glasses."""
    def lens(P):
        q = h(P)
        Q = np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1)
        f = Fr((6.05, 2.25, .15), yaw=.28)
        d = slab(f(Q), [(-1.75, .95), (1.85, .8), (1.75, -.5), (.7, -1.35), (-.6, -1.3), (-1.5, -.6)], .22, .12, (1, 2, 0))
        return d
    fig.clay('Shades', lens, 'glass:.05', col, .08)
    fig.clay('ShadesRim', lambda P: (lambda Q: any_(cap(Q, (6.6, .3, .75), (6.35, .9, .8), .17), chain(Q, [(5.5, 3.85, .85), (4., 5., .7), (-.6, 5.9, .9)], (.2, .22, .2), .1)))(np.stack([h(P)[:, 0], np.abs(h(P)[:, 1]), h(P)[:, 2]], 1)), 'metal', STEEL, .09)


HIVIS, VOLT = (1., .86, .25), (.75, .91, 1.)


@figure('TaserGuard', (.4, .6, 1.))
def taser(fig):
    """A slate shirt under a hi-vis vest, an electric-blue badge, both hands on a yellow-banded taser, its prongs crackling."""
    p = Pose(17.2, ((-4.8, -7.2, -.4), (4.8, 6.6, .2)), lean=.08, twist=.0, look=(0, .04, -.05))
    H, C = p.hip, p.chest
    shirtc = (.33, .37, .46)
    for i in (0, 1):
        boot(fig, 'Boot' + 'LR'[i], p.feet[i], (-1, 1)[i])
    tr = trousers(fig, p, SLACKS, (4.7, 4., 3.4), hem=3.9, seed=9, stripe=mix(SLACKS, HIVIS, .75))
    grip = Fr((23.5, .4, 28.), 0, -.05, 0)
    hr = aim(grip.w(-.2, 0, -3.), grip.d(.16, 0, 1), grip.d(1, 0, 0))
    hl = aim(grip.w(.6, -.8, -4.), grip.d(.2, .1, 1), grip.d(1, .2, 0))
    wr = hand(fig, 'HandR', hr, 1, GLOVE, 'leather', g=1.4, trigger=True, cuff=HIVIS)
    wl = hand(fig, 'HandL', hl, -1, GLOVE, 'leather', g=2.5, cuff=HIVIS)
    sh = shirt(fig, p, shirtc, (wl, wr), seed=12, cuff=False, bend=((-.3, -1, -.7), (-.3, 1, -.7)), reach=24)
    collar(fig, p, sh.body, mix(shirtc, WHITE, .15), tie=INK)
    vest(fig, C, sh, HIVIS)
    straps(fig, C, sh, INK, VOLT)
    g = belt(fig, p, lambda P: any_(sh.torso(P), tr(P)), z=-1., buckle=STEEL)
    pouch(fig, 'PouchA', g, H, 1.2, -1.2, INK, 1.7, 2.1, stud=STEEL)
    pouch(fig, 'PouchB', g, H, 1.9, -1.2, HIVIS, 1.5, 1.8, stud=INK)
    pouch(fig, 'Cuffs', g, H, 2.75, -1.2, INK, 2., 1.8, stud=STEEL)
    radio(fig, g, H, -2.1, -.9, lambda P: sh(P) - .55, C, cord=False)
    h = p.head()
    head(fig, h, SKIN, brow=.35, hair=(.42, .26, .14), brows=(.36, .22, .12), jaw=.98, nose=.88, mouth='grit', eye=(.25, .45, .6), lids=.2)
    cap_(fig, h, (.17, .2, .29), INK, VOLT, crest='diamond')
    # the taser
    f0 = lambda P: slab(grip(P), [(-2.6, -.8), (13., -.8), (14.2, .2), (14.2, 3.6), (12.6, 4.6), (1.4, 4.6), (-2.9, 3.4)], 2.3, .7, (0, 2, 1))

    def shellf(P):
        q = grip(P)
        d = f0(P)
        for i in range(3):
            d = cut(d, box(q, (3. + i * 1.4, 2.4, 2.), (.3, .4, 1.3), .15, Fr(pitch=.4)), .08)
            d = cut(d, box(q, (3. + i * 1.4, -2.4, 2.), (.3, .4, 1.3), .15, Fr(pitch=.4)), .08)
        return cut(d, box(q, (-2.4, 0, 3.), (1.2, 1.2, .9), .2), .1)
    fig.clay('Taser', shellf, 'paint', (.86, .89, .95), .1)

    def blk(P):
        q = grip(P)
        d = slab(q, [(-1.6, .2), (2.8, .2), (2.2, -4.2), (1.2, -8.), (-3.2, -8.), (-2.6, -4.)], 1.6, .6, (0, 2, 1))
        t = cut(slab(q, [(2., 0), (8., 0), (7.4, -3.), (2.2, -3.2)], .6, .3, (0, 2, 1)), slab(q, [(2.6, -.2), (7., -.2), (6.5, -2.3), (2.4, -2.4)], 2, .3, (0, 2, 1)), .1)
        n = box(q, (15., 0, 1.9), (1.4, 2., 1.8), .4)
        return any_(d, t, n, chain(q, [(4.6, 0, 0), (4.8, 0, -1.2), (4.2, 0, -2.2)], (.4, .35, .3), .1))
    fig.clay('TaserGrip', blk, 'paint', (.13, .14, .18), .1)
    fig.clay('TaserBand', lambda P: smax(f0(P) - .22, np.abs(grip(P)[:, 0] - 10.6) - 1.5, .15), 'paint', HIVIS, .1)
    fig.clay('TaserCell', lambda P: box(grip(P), (-2.5, 0, 3.), (.5, .95, .65), .15), 'glow:4', VOLT, .08)
    tips = []
    for s in (-1, 1):
        a, b, c = grip.w(15.5, s * 1.3, 1.9), grip.w(18.5, s * 1.5, 1.9), grip.w(22.6, s * 2.6, 1.9)
        fig.put('Prong' + 'LR'[s > 0], tube([a, b, c], lambda t: .62 - .34 * t, 24, 10), 'metal', STEEL)
        fig.put('ProngTip' + 'LR'[s > 0], turned([(0, 1.), (.5, .8), (.8, 0), (.5, -.8), (0, -1.)], Fr(c), 14), 'glow:14', VOLT)
        tips.append(c)
    r = np.random.RandomState(4)
    bolts = [(tips[0], tips[1], 1.2, .3)] + [(tips[k % 2], tips[k % 2] + V(*e), 1.1, .2) for k, e in enumerate([(5.5, -2.5, 3.2), (6., 3., 2.6), (4., -4.5, -2.4), (4.6, 4.6, -1.6)])]
    ms = []
    for a, b, j, w in bolts:
        t = np.linspace(0, 1, 7)[:, None]
        q = a + (b - a) * t + r.randn(7, 3).astype(F) * j * .55 * np.sin(np.pi * t)
        ms.append(tube(q, lambda u, w=w: w * (1 - .55 * u) if w < .3 else w, None, 6, smooth=False))
    fig.put('Sparks', join(ms), 'glow:16', (.72, .9, 1.))


def vest(fig, C, sh, col, silver=(.84, .87, .9)):
    """A hi-vis vest over the shirt, zipped, with silver tape round it and over the shoulders."""
    body = sh.torso

    def over(P):
        q = C(P)
        Q = np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1)
        d = smin(body(P), ell(Q, (0, 9., 13.1), (4.1, 3.8, 3.5)), 2.)
        return d

    def v(P):
        q = C(P)
        Q = np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1)
        d = over(P) - .58
        d = cut(d, ell(Q, (0, 13.4, 11.5), (6.2, 4.2, 6.6)), .25)
        d = cut(d, ell(Q, (7.5, 0, 18.4), (7.2, 3.7, 6.4)), .25)
        d = cut(d, ell(Q, (-1, 0, 19.2), (6, 5.3, 3.6)), .25)
        d = smax(d, .9 - q[:, 2], .3)
        return d + .3 * np.exp(-(q[:, 1] / .16) ** 2) * (q[:, 0] > 2)

    def paint(P, N, K):
        q = C(P)
        y = np.abs(q[:, 1])
        tape = (np.abs(q[:, 2] - 4.) < 1.) | ((np.abs(y - 6.) < .95) & (q[:, 2] > 4.))
        K = tint(K, silver, tape * 1.)
        edge = ((np.abs(np.abs(q[:, 2] - 4.) - 1.12) < .13) & ~((np.abs(y - 6.) < .95) & (q[:, 2] > 4.9))) | ((np.abs(np.abs(y - 6.) - 1.07) < .13) & (q[:, 2] > 5.1))
        return tint(K, mix(col, INK, .55), edge * .9)
    fig.clay('Vest', v, 'cloth', col, .11, paint)
    back = Fr(C.w(0, 0, 9.4), R=C.R @ Fr(yaw=np.pi).R)
    fig.text('VestText', 'OFFICER', v, back, 2.5, 'cloth', (.12, .14, .2), .08, FONT)
    fig.clay('VestZip', lambda P: box(on(v, C.w(9, .3, 7.2))(P), (.15, 0, -.6), (.2, .3, .9), .12), 'metal', STEEL, .07)


OLIVE, GAS = (.52, .58, .36), (.7, .95, .45)


@figure('GasGrenadier', (.62, .92, .42))
def grenadier(fig):
    """Olive drab, a bandolier of gas canisters, a rubber gas hood with two lit lenses; a canister cocked back to lob."""
    cloth = mix(OLIVE, INK, .15)
    p = Pose(17.6, ((5.4, -6.8, -.1), (-5.6, 7., .5)), lean=-.03, twist=.32, look=(0, .02, -.04))
    H, C = p.hip, p.chest
    for i in (0, 1):
        boot(fig, 'Boot' + 'LR'[i], p.feet[i], (-1, 1)[i], top=9.4)
    tr = trousers(fig, p, mix(OLIVE, SLACKS, .72), (4.9, 4.3, 3.5), hem=7.2, bag=1., seed=14, end=.5)
    hr = aim(C.w(-1., 24.5, 22.5), unit((-.25, .42, .87)), (-.2, .3, 1))
    hl = Fr(C.w(16.5, -15., 13.5), yaw=-.45, pitch=-.2, roll=-.35)
    wr = hand(fig, 'HandR', hr, 1, GLOVE, 'leather', g=2.9, cuff=mix(GLOVE, OLIVE, .3))
    wl = palm(fig, 'HandL', hl, -1, GLOVE, 'leather', curl=.2, spread=.2)
    sh = shirt(fig, p, cloth, (wl, wr), broad=1.04, seed=15, cuff=mix(cloth, WHITE, .1), bend=((-.3, -1, -.6), (.1, 1, -.55)), reach=23)
    for s in (-1, 1):
        pocket(fig, 'Pocket' + 'LR'[s > 0], sh.body, C, s * 5.3, 8.6, mix(cloth, WHITE, .05), button=GUN)
    straps(fig, C, sh, mix(cloth, INK, .35), GUN, 1.04)
    g = belt(fig, p, lambda P: any_(sh.torso(P), tr(P)), z=-.7, buckle=GAS, col=LEATHER)
    pouch(fig, 'PouchA', g, H, 1.3, -1., LEATHER, 2., 2.2, 1.3, stud=GAS)
    pouch(fig, 'PouchB', g, H, 2.5, -1., LEATHER, 2.2, 2.2, 1.3, stud=GAS)
    radio(fig, g, H, -2.15, -.8)
    # the bandolier: shoulder to hip, its canisters standing in loops
    path = cast(sh.body, [C.w(24, y, z) for y, z in ((-7.6, 15.2), (-4.4, 12.4), (-1., 9.4), (2.6, 6.4), (6.2, 3.), (8.4, 1.))], C.d(-1, 0, 0))
    fig.strap('Bandolier', sh.body, path, 1.5, 'leather', LEATHER, .5, n=70, paint=lambda P, N, K: K)
    rear = cast(sh.body, [C.w(-24, y, z) for y, z in ((-7.4, 15.6), (-4.2, 11.6), (0, 8.), (4.4, 4.4), (8., 1.6))], C.d(1, 0, 0))
    fig.strap('BandolierBack', sh.body, rear, 1.5, 'leather', LEATHER, .5, n=60)
    c = curve(path, 60)
    for i, k in enumerate((8, 20, 32, 44)):
        o = on(lambda P: sh.body(P) - .5, c[k], (0, 0, 1), 1.35)
        t = unit(c[k + 1] - c[k - 1])
        up = unit(np.cross(o.R[:, 0], t))
        up = up if up[2] > 0 else -up
        f = aim(o.o - up * 2.9, up, o.R[:, 0])
        canister(fig, f'Round{i}', f, .56, GAS, glow=True, top=False)
        fig.clay(f'Loop{i}', lambda P, f=f: smax(np.abs(cyl(f(P), (0, 0, 1.6), (0, 0, 3.6), 2., .1)) - .16, np.abs(f(P)[:, 2] - 2.6) - .8, .1), 'leather', mix(LEATHER, INK, .25), .1)
        fig.clay(f'RoundCap{i}', lambda P, f=f: cyl(f(P), (0, 0, 4.9), (0, 0, 5.7), .8, .2), 'metal', GUN, .09)
    canister(fig, 'Canister', aim(hr.o - hr.R[:, 2] * 4.6, hr.R[:, 2], hr.R[:, 0]), .98, GAS, glow=True)
    gas_hood(fig, p.head(22.6), C)


def gas_hood(fig, h, C, rubber=(.33, .37, .33), lens=GAS):
    """A rubber hood drawn over head and collar, two round lenses, a filter at the chin and a hose to a second at the side."""
    def f(P):
        q = h(P)
        Q = np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1)
        d = ell(Q, (-.5, 0, 1.2), (7., 6.5, 7.))
        d = smin(d, ell(Q, (2.6, 0, -2.6), (4.7, 4.6, 4.4)), 2.)
        d = smin(d, cyl(Q, (4.2, 0, -3.6), (8.4, 0, -4.6), 2.5, .6), 1.2)
        sk = loft(q, [(-9.4, -1.4, 0, 9., 11.2), (-7.6, -1.2, 0, 7.4, 8.8), (-5.4, -1., 0, 5.6, 5.9), (-3., -.6, 0, 5.4, 5.4)], .6)
        th = np.arctan2(q[:, 1], q[:, 0])
        sk = sk - .32 * np.sin(th * 7 + 1.) * step(-5, -9, q[:, 2])
        d = smin(d, sk, 1.2)
        d = smin(d, cyl(Q, (4., 2.95, 1.1), (6.3, 3.5, 1.2), 2.65, .6), .6)
        # the seam over its crown, the straps' creases
        d = d + .14 * np.exp(-(q[:, 1] / .16) ** 2) * (q[:, 2] > 1.5)
        d = d - .14 * np.sin(q[:, 2] * 3.2 + q[:, 0]) * np.exp(-((q[:, 2] + 4.4) / 1.4) ** 2) * (q[:, 0] < 3)
        return d
    fig.clay('Hood', f, 'rubber', rubber, .15, lit=.8)
    for s in (-1, 1):
        a, b = h.w(6., s * 3.42, 1.2), h.w(7.2, s * 3.72, 1.25)
        u = unit(b - a)
        fr = aim(b, u, (0, 0, 1))
        fig.clay('LensRim' + 'LR'[s > 0], lambda P, fr=fr: any_(cut(cyl(fr(P), (0, 0, -1.3), (0, 0, .5), 2.6, .3), cyl(fr(P), (0, 0, -.2), (0, 0, 1.), 1.95, .1), .08), *[sph(fr(P), (2.28 * np.cos(q), 2.28 * np.sin(q), .5), .22) for q in np.arange(6) * np.pi / 3]), 'metal', GUN, .1)
        fig.clay('Lens' + 'LR'[s > 0], lambda P, fr=fr: ell(fr(P), (0, 0, -.35), (1.98, 1.98, .85)), 'glass:3.2', lens, .1)
    fr = aim(h.w(8., 0, -4.5), h.d(.97, 0, -.24), (0, 0, 1))
    fig.clay('Filter', lambda P: cut(any_(cyl(fr(P), (0, 0, -.4), (0, 0, 3.2), 2.75, .35), cyl(fr(P), (0, 0, .5), (0, 0, 1.), 3., .15), cyl(fr(P), (0, 0, 2.), (0, 0, 2.5), 3., .15)), any_(*[cyl(fr(P), (1.5 * np.cos(q), 1.5 * np.sin(q), 2.9), (1.5 * np.cos(q), 1.5 * np.sin(q), 4), .42, .05) for q in np.arange(6) * np.pi / 3], cyl(fr(P), (0, 0, 2.9), (0, 0, 4), .5, .05)), .08), 'metal', GUN, .11)
    hose = curve([h.w(6., -2.2, -4.4), h.w(6.4, -5.6, -7.), h.w(2.6, -8.4, -10.4), C.w(6., -8.6, 8.6)], 90)
    fig.put('Hose', tube(hose, lambda t: .95 + .16 * np.sin(t * 150), 90, 12, smooth=False), 'rubber', GUN)
    for z, r in ((2.6, .2), (-.6, .2)):
        pts = [h.w(np.cos(a) * 9, np.sin(a) * 9, z + 1.2 * np.cos(a) * -1) for a in np.linspace(.75, 2 * np.pi - .75, 16)]
        fig.strap(f'HoodStrap{z}', f, pts, .55, 'leather', INK, .25, n=70)


FATIGUE, PLATE, RIOTSTEEL, VISOR = (.3, .4, .62), (.19, .22, .31), (.62, .74, .98), (.65, .85, 1.)


@figure('RiotShield', (.55, .68, .95), yaw=-1.02, pitch=.2)
def riot(fig):
    """Steel-blue fatigues, riot plate, a visored helmet; braced behind a wide steel shield."""
    p = Pose(18.4, ((-6., -7.6, -.3), (5.5, 7.4, .1)), lean=.12, look=(0, .1, 0))
    H = p.hip
    for i in (0, 1):
        boot(fig, 'Boot' + 'LR'[i], p.feet[i], (-1, 1)[i], top=9.6, k=1.05)
    tr = trousers(fig, p, mix(FATIGUE, INK, .35), (5.2, 4.5, 3.7), hem=7.6, bag=1., seed=21)
    sx, sz = 30., 20.4
    bars = []
    ws = []
    for i, s in enumerate((-1, 1)):
        o = V(sx - 5., s * 11, sz + .8)
        h = aim(o, (0, -.1 * s, 1), (1, 0, 0))
        ws.append(hand(fig, 'Hand' + 'LR'[i], h, s, GLOVE, 'leather', g=.95, cuff=PLATE))
        bars.append(h)
    sh = shirt(fig, p, FATIGUE, ws, broad=1.08, seed=22, cuff=False, bend=((-.4, -1, -.5), (-.4, 1, -.5)), reach=24)
    g = belt(fig, p, lambda P: any_(sh.torso(P), tr(P)), z=-.7, buckle=RIOTSTEEL)
    pouch(fig, 'PouchA', g, H, 1.7, -1.1, INK, 2., 2.2, stud=RIOTSTEEL)
    pouch(fig, 'PouchB', g, H, 2.7, -1.1, INK, 2.2, 2.2, stud=RIOTSTEEL)
    radio(fig, g, H, -2.2, -.8)
    armour(fig, p, sh, tr, PLATE, RIOTSTEEL, 1.08)
    riot_helmet(fig, p.head(23.2), PLATE, RIOTSTEEL, VISOR)
    slab_shield(fig, Fr((sx, 0, sz), pitch=-.06), RIOTSTEEL, bars)


def armour(fig, p, sh, tr, plate, trim, broad=1., label='RIOT'):
    """Riot plate: chest and back, shoulders, elbows, knees and shins."""
    C = p.chest

    def chest(P):
        q = C(P)
        s = np.abs(q[:, 1])
        d = np.abs(sh.torso(P) - 1.05) - .55
        out = np.stack([s, q[:, 2]], 1)
        lim = poly(out, [(-20, 1.6), (6.4, 1.6), (8.8, 4.6), (9.2, 8.8), (7.4, 11.4), (7.8, 15.2), (4.6, 15.8), (3.4, 13.4), (-20, 12.8)])
        d = smax(d, lim, .35)
        d = smax(d, 1.2 - np.abs(q[:, 0] + .4), .2)
        for z in (4.6, 7.2):                                              # its ribbed belly
            d = d + .22 * np.exp(-((q[:, 2] - z + .06 * s ** 1.5) / .2) ** 2)
        return d + .2 * np.exp(-(q[:, 1] / .22) ** 2) * (q[:, 2] > 7.6) * (q[:, 0] > 0)
    fig.clay('ChestPlate', chest, 'paint', plate, .15, lit=1.2)
    fr = Fr(C.w(0, 0, 10.6), R=C.R)
    fig.patch('Tab', chest, fr, 5., 1.5, 'cloth', (.95, .95, .88), .18, corner=.2, nu=25)
    fig.text('TabText', label, lambda P: chest(P) - .18, fr, 2.9, 'cloth', (.09, .11, .18), .08, FONT, 1.15)
    bk = Fr(C.w(0, 0, 10.), R=C.R @ Fr(yaw=np.pi).R)
    fig.patch('TabBack', chest, bk, 7., 2., 'cloth', (.95, .95, .88), .18, corner=.2, nu=33)
    fig.text('TabBackText', label, lambda P: chest(P) - .18, bk, 4., 'cloth', (.09, .11, .18), .08, FONT, 1.15)
    for i, s in enumerate((-1, 1)):
        A = sh.arms[i]
        f = Fr(C.w(0, s * 11.6 * broad, 14.2), R=C.R @ Fr(roll=s * .5).R)

        def pad(P, f=f, s=s):
            q = f(P)
            d = None
            for k in range(3):
                e = np.abs(ell(q, (0, s * .5 * k, -1.5 * k), (5.6 - .35 * k, 5. - .2 * k, 4.4 - .3 * k))) - .34
                e = smax(e, -.4 - 1.0 * k - q[:, 2] + .12 * q[:, 0] ** 2 * .3, .15)
                d = e if d is None else np.minimum(d, e)
            return d
        fig.clay('Shoulder' + 'LR'[i], pad, 'paint', plate, .14, lambda P, N, K, f=f: tint(K, trim, .9 * (np.abs(f(P)[:, 2] + .15 - .036 * f(P)[:, 0] ** 2) < .28) * (norm(f(P)) > 4.6)), lit=1.2)
        for nm, L, jt in (('Elbow', A, None), ('Knee', tr.legs[i], None)):
            u = unit(unit(L.b - L.a) + unit(L.c - L.b))
            out = -L.inn
            fr = aim(L.b + out * (2.4 if nm == 'Elbow' else 3.2), u, out)
            k = 1. if nm == 'Elbow' else 1.28

            def cop(P, fr=fr, k=k):
                q = fr(P) / k
                d = np.abs(ell(q, (-1.6, 0, 0), (3.1, 3.2, 3.6))) - .36
                d = smax(d, -.6 - q[:, 0], .2)
                d = smin(d, box(q, (1.35, 0, 0), (.5, 1.2, 1.7), .45), .3)
                return d * k
            fig.clay(nm + 'LR'[i], cop, 'paint', plate, .13, lit=1.2)
        L = tr.legs[i]
        u = unit(L.c - L.b)
        n = float(np.linalg.norm(L.c - L.b))
        fr = aim((L.b + L.c) / 2 + u * .6, u, p.feet[i].R[:, 0])
        fig.clay('Shin' + 'LR'[i], lambda P, fr=fr, n=n: smax(np.abs(loft(fr(P), [(-n * .5, 0, 0, 4.7, 4.7), (0, .3, 0, 5.2, 4.9), (n * .5, 0, 0, 4.7, 4.5)], .5)) - .38, .5 - fr(P)[:, 0] + .25 * np.exp(-(fr(P)[:, 1] / .5) ** 2), .25), 'paint', plate, .14, lit=1.2)


def riot_helmet(fig, h, shellc, steel, visor):
    """A riot helmet: a ridged dome, a neck guard, a lit visor down over the face, a chin guard."""
    def dome(P):
        q = h(P)
        Q = np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1)
        d = ell(Q, (-.6, 0, 1.6), (7.5, 7., 7.1))
        d = smin(d, ell(Q, (-2.6, 4.8, -2.2), (3.8, 2.5, 3.9)), 1.2)
        nk = loft(q, [(-6.8, -3., 0, 6.6, 7.4), (-4.2, -1.8, 0, 6.4, 6.8), (-1.5, -.8, 0, 6.8, 6.6)], .5)
        d = smin(d, smax(nk, q[:, 0] + .4, .4), .8)
        face = ell(Q, (6.4, 0, -2.2), (5.2, 5.6, 5.7))
        d = cut(d, face, .5)
        d = d + .16 * np.exp(-((q[:, 2] - 2.6 - .25 * q[:, 0]) / .2) ** 2) * (np.abs(q[:, 1]) > 2)
        return d
    fig.clay('Helmet', dome, 'paint', shellc, .15, lit=1.2)
    fig.clay('HelmetInside', lambda P: smax(ell(h(P), (-.4, 0, -.6), (6., 5.6, 6.6)), -7. - h(P)[:, 2], .3), 'cloth', INK, .2)
    # the ridge over the top
    a = np.linspace(-.2, 2.75, 40)
    pts = np.stack([-.6 + 7.35 * np.cos(a), 0 * a, 1.6 + 6.95 * np.sin(a)], 1)
    fig.strap('Ridge', dome, h.w(pts), lambda t: .95 + .4 * np.sin(t * np.pi), 'metal', steel, .75, n=50)
    # the visor: a curved pane
    nu, nv = 41, 21
    u, v = np.meshgrid(np.linspace(-1.02, 1.02, nu), np.linspace(-1, 1, nv), indexing='ij')

    def pane(k):
        x = -.6 + k * 8.6 * np.cos(u * 1.) + .6 * (1 - v) * .5
        y = k * 7.9 * np.sin(u * 1.)
        z = -.9 + v * 3.7 * (1 - .28 * np.abs(u) ** 3) - .25 * np.abs(u) + .3
        return h.w(np.stack([x, y, z], -1).reshape(-1, 3)).astype(F)
    G = pane(1.)
    N = unit_rows(np.stack([np.cos(u), np.sin(u), 0 * u + .12], -1).reshape(-1, 3)) @ h.R.T
    m = shell(G, N.astype(F), nu, nv, .28, 0.)
    vv = np.r_[v.ravel(), v.ravel()]
    m.C = np.asarray(visor, F) * (.62 + .38 * step(-1, .7, vv))[:, None]
    fig.put('Visor', m, 'glass:.85')
    fig.put('VisorRim', join([tube(G.reshape(nu, nv, 3)[:, j] + .1 * N.reshape(nu, nv, 3)[:, j].astype(F), .34, 41, 8, smooth=False) for j in (0, nv - 1)] + [tube(G.reshape(nu, nv, 3)[i], .34, nv, 8, smooth=False) for i in (0, nu - 1)]), 'paint', INK)
    fig.clay('Hinges', lambda P: (lambda Q: any_(cyl(Q, (1.3, 6.4, 1.2), (1.6, 8., 1.2), 1.5, .3), box(Q, (2.7, 7.3, .6), (1.7, .4, .7), .25), cyl(Q, (1.3, 7., 1.2), (1.65, 8.35, 1.2), .6, .15)))(np.stack([h(P)[:, 0], np.abs(h(P)[:, 1]), h(P)[:, 2]], 1)), 'metal', steel, .12)

    def chin(P):
        q = h(P)
        Q = np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1)
        d = np.abs(ell(Q, (1.2, 0, -3.6), (6.6, 5.5, 3.6))) - .5
        d = smax(d, q[:, 2] + 4.2, .3)
        d = smax(d, .4 - q[:, 0], .3)
        for k in range(-2, 3):
            d = cut(d, box(q, (7., k * 1.25, -5.4), (3., .28, .75), .15), .1)
        return d
    fig.clay('ChinGuard', chin, 'paint', mix(shellc, INK, .4), .12)


def unit_rows(v):
    return v / np.maximum(np.linalg.norm(v, axis=1), 1e-9)[:, None]


def glint(q, C, bars, z=10.5):
    """Light caught in a pane: slanted bars at -y, each so wide."""
    return tint(C, (.55, .74, 1.), .5 * np.clip(sum(np.exp(-((q[:, 1] + y - (q[:, 2] - z) * .7) / w) ** 6) for y, w in bars), 0, 1))


def slab_shield(fig, f, steel, bars, half=36., hh=20.):
    """The Riot Shield's slab: 72 wide, 40 tall (what it blocks), gently bowed; a glass slit, a stripe with its stencil, rivets, dents and scars."""
    bow = lambda q: q[:, 0] + 3.2 * (q[:, 1] / half) ** 2
    out = [(-half + 5, -hh), (half - 5, -hh), (half, -hh + 5), (half, hh - 4), (half - 4, hh), (-half + 4, hh), (-half, hh - 4), (-half, -hh + 5)]
    win = [(-half * .5, 6.8), (half * .5, 6.8), (half * .5 + 1.6, 8.6), (half * .5 + 1.6, 13.2), (half * .5, 15.), (-half * .5, 15.), (-half * .5 - 1.6, 13.2), (-half * .5 - 1.6, 8.6)]

    def B(P):
        q = f(P)
        return np.stack([bow(q), q[:, 1], q[:, 2]], 1)
    r = np.random.RandomState(6)
    dents = [(r.uniform(-.8, .8) * half, r.uniform(-.8, .15) * hh, r.uniform(1.6, 3.)) for _ in range(7)]
    marks = [(r.uniform(-.85, .85) * half, r.uniform(-.85, .2) * hh, r.uniform(-.9, .9), r.uniform(3, 7)) for _ in range(12)]

    def plate(P):
        q = B(P)
        d2 = poly(q[:, 1:], out)
        d = np.sqrt(np.maximum(d2 + .5, 0) ** 2 + np.maximum(np.abs(q[:, 0]) - 1.0 + .5, 0) ** 2) + np.minimum(np.maximum(d2 + .5, np.abs(q[:, 0]) - .5), 0) - .5
        rim = np.sqrt((d2 + 1.3) ** 2 + (q[:, 0] - .5) ** 2) - 1.55
        d = smin(d, rim, .5)
        w = poly(q[:, 1:], win)
        d = smin(d, np.sqrt((w - .9) ** 2 + (q[:, 0] - .9) ** 2) - .95, .4)
        d = cut(d, smax(w, -q[:, 0] - 6, .1), .2)
        rib = smax(np.abs(np.abs(q[:, 1]) - half * .74) - 1.2, np.maximum(np.abs(q[:, 2] + 1) - hh * .74, np.abs(q[:, 0] - .9) - .5), .4)
        d = smin(d, rib, .5)
        for y, z, k in dents:
            d = d + .34 * np.exp(-((q[:, 1] - y) ** 2 + (q[:, 2] - z) ** 2) / k ** 2) * (q[:, 0] > 0)
        return d

    def paint(P, N, C):
        q = B(P)
        fr = q[:, 0] > .3
        st = (np.abs(q[:, 2] + 5.4) < 3.) & fr & (np.abs(q[:, 1]) < half * .66)
        C = tint(C, (.86, .92, 1.), .9 * st)
        C = tint(C, mix(steel, INK, .6), .8 * fr * (np.abs(np.abs(q[:, 2] + 5.4) - 3.15) < .22) * (np.abs(q[:, 1]) < half * .66))
        g = 0
        for y, z, a, L in marks:
            u = (q[:, 1] - y) * np.cos(a) + (q[:, 2] - z) * np.sin(a)
            v = -(q[:, 1] - y) * np.sin(a) + (q[:, 2] - z) * np.cos(a)
            g = np.maximum(g, np.exp(-(v / .13) ** 2) * (np.abs(u) < L / 2))
        C = tint(C, mix(steel, INK, .5), .7 * g * fr * ~st)
        d2 = poly(q[:, 1:], out)
        C = tint(C, mix(steel, INK, .5), .85 * step(-2.9, -2.5, d2))
        C = tint(C, (.9, .94, 1.), .7 * step(.55, .9, noise(q, 2.2, 9)) * (d2 > -1.3))
        return tint(C, mix(steel, (.3, .3, .38), .6), .3 * step(-hh * .5, -hh, q[:, 2]))
    fig.clay('Shield', plate, 'steel', steel, .2, paint, lit=1.3)
    fig.clay('ShieldGlass', lambda P: smax(np.abs(B(P)[:, 0]) - .5, poly(B(P)[:, 1:], win) - .3, .1), 'glass:.35', (.16, .27, .5), .16, lambda P, N, C: glint(B(P), C, ((9., 2.6), (3.6, .9))))
    face = lambda P: B(P)[:, 0] - 1.0
    fig.text('Stencil', 'RIOT  CONTROL', face, Fr(f.w(0, 0, -5.5), R=f.R), 5.2, 'paint', (.1, .14, .26), .06, STENCIL, 1.12)
    rv = []
    for y in np.linspace(-half + 3.6, half - 3.6, 13):
        for z in (-hh + 3.4, hh - 3.2):
            rv.append((y, z))
    for z in np.linspace(-hh + 9, hh - 9, 4):
        rv += [(-half + 3.4, z), (half - 3.4, z)]
    fr = [Fr(f.w(1.05 - 3.2 * (y / half) ** 2, y, z), R=f.R) for y, z in rv]
    buttons(fig, 'Rivets', fr, .62, mix(steel, WHITE, .2), 'metal')
    fig.clay('ShieldGrips', lambda P: any_(*[any_(cyl(h(P), (0, 0, -3.8), (0, 0, 3.8), .95, .2), cap(h(P), (0, 0, 3.6), (4., 0, 4.2), .8), cap(h(P), (0, 0, -3.6), (4., 0, -4.2), .8)) for h in bars]), 'rubber', INK, .13)


ORANGE, NUMBER, IRON, KNUCKLE = (1., .55, .2), (.96, .95, .9), (.28, .29, .33), (.78, .17, .13)


def jumpsuit(fig, p, wrists, col=ORANGE, number='4471', seed=30, hem=5., broad=1.1, belly=0., bend=((-.4, -1, -.4), (-.4, 1, -.4)), dirt=.5):
    """A prisoner's one-piece: zipped, open at the neck over a white vest, gathered at the waist, his number on chest and back."""
    H, C = p.hip, p.chest
    dark = mix(col, INK, .32)

    def grime(P, N, K):
        return tint(K, mix(col, (.3, .16, .1), .7), dirt * .55 * step(.2, 1.1, noise(P, 7., 5)))
    tr = trousers(fig, p, col, (5.2, 4.5, 3.6), gap=4.8, hem=hem, bag=.7, seed=seed, end=.55, amp=.5, paint=grime, dirt=dirt)

    def front(P, N, K):
        q = C(P)
        K = grime(P, N, K)
        v = (q[:, 2] - 11.2) * .52 - np.abs(q[:, 1])
        return tint(tint(K, NUMBER, step(-.05, .05, v) * (q[:, 0] > 0)), dark, .8 * np.exp(-((v + .25) / .2) ** 2) * (q[:, 0] > 0) * (q[:, 2] > 10.6))
    sh = shirt(fig, p, col, wrists, broad=broad, seed=seed + 1, name='Top', paint=front, cuff=dark, bend=bend, belly=belly, tuck=.6, r=(4.1, 3.5, 2.8))
    both = lambda P: any_(sh.torso(P), tr(P))

    def waist(P):
        q = H(P)
        th = np.arctan2(q[:, 1], q[:, 0])
        return smax(both(P) - .3 - .1 * np.sin(th * 34), np.abs(q[:, 2] - .6) - 1.25, .3)
    fig.clay('Waist', waist, 'cloth', dark, .13)
    collar(fig, p, sh.body, dark, broad, open_=.9)
    zip_ = cast(sh.body, [C.w(24, 0, z) for z in np.linspace(11.2, 2.4, 7)], C.d(-1, 0, 0))
    fig.strap('Placket', sh.body, zip_, .75, 'cloth', dark, .2, n=40)
    fig.strap('Zip', lambda P: sh.body(P) - .2, zip_, .22, 'metal', STEEL, .14, n=40)
    z = on(lambda P: sh.body(P) - .3, zip_[0], out=.1)
    fig.clay('ZipPull', lambda P: cut(box(z(P), (.15, 0, -.9), (.16, .42, 1.), .14), cyl(z(P), (-1, 0, -1.4), (1, 0, -1.4), .2, .02), .04), 'metal', STEEL, .07)
    if number:
        fr = Fr(C.w(0, 0, 9.4), R=seat(sh.body, C, .56, 9.4).R)
        fig.patch('Number', sh.body, fr, 2.7, 1.45, 'cloth', NUMBER, .2, corner=.2)
        fig.text('NumberText', number, lambda P: sh.body(P) - .2, fr, 2.7, 'cloth', INK, .07, FONT)
        bk = Fr(C.w(0, 0, 9.4), R=C.R @ Fr(yaw=np.pi).R)
        fig.patch('BackPatch', sh.body, bk, 6.6, 3.1, 'cloth', NUMBER, .22, corner=.15, nu=33)
        fig.text('BackNumber', number, lambda P: sh.body(P) - .22, Fr(bk.w(0, 0, -.6), R=bk.R), 4.6, 'cloth', INK, .07, FONT)
        fig.text('BackText', 'STATE PRISON', lambda P: sh.body(P) - .22, Fr(bk.w(0, 0, 2.1), R=bk.R), 1.7, 'cloth', INK, .07, FONT, 1.05)
    return sh, tr


def broken_cuff(fig, name, w, elbow, r=2.95, away=(0, 0, -1), seed=0, k=1.):
    """A handcuff still locked on a wrist, what's left of its chain hanging from it."""
    u = unit(w - elbow)
    shackle(fig, name, w - u * 1.1 * k, w + u * .9 * k, r - .35, w=.95 * k)
    a = w + u * .1 + V(*away) * (r + .5)
    r_ = np.random.RandomState(seed)
    pts = [a, a + V(*away) * 2.4 * k + V(*r_.uniform(-.5, .5, 3)), a + V(*away) * 5.2 * k + V(*r_.uniform(-1.2, 1.2, 3))]
    links(fig, name + 'Chain', pts, 1.25 * k, .36 * k)


@figure('Rioter', (1., .55, .2))
def rioter(fig):
    """An orange jumpsuit, a shaved head, broken cuffs on both wrists: one fist thrown, the other cocked, shouting."""
    p = Pose(16.6, ((8., -6.4, -.05), (-8.5, 7.4, .35, 1.2, .38)), lean=.2, twist=.42, look=(-.02, .1, .06))
    C = p.chest
    for i in (0, 1):
        boot(fig, 'Boot' + 'LR'[i], p.feet[i], (-1, 1)[i], top=7.6)
    a = V(24., -15.5, 27.)
    b = C.w(5.5, 17.6, 14.5)
    hl = aim(a, (.02, .75, .66), (1, -.1, -.1))
    hr = aim(b, (-.55, .25, .8), (.8, -.35, .5))
    wl = hand(fig, 'HandL', hl, -1, CON_SKIN, k=1.12)
    wr = hand(fig, 'HandR', hr, 1, CON_SKIN, k=1.12)
    sh, tr = jumpsuit(fig, p, (wl - unit(wl - C.w(0, -11, 13)) * 1.2, wr - unit(wr - C.w(2, 24, 5)) * 1.2), number='4471', bend=((-.3, -1, -.5), (-.5, 1, -.8)))
    for i, w in enumerate((wl, wr)):
        broken_cuff(fig, 'Cuff' + 'LR'[i], w, sh.arms[i].b, seed=i + 2)
    head(fig, p.head(22.2, 1.02), CON_SKIN, brow=.8, mouth='shout', stubble=.75, scalp=.72, jaw=1.12, brows=(.25, .17, .13), scar=True, lids=.1, neck=1.1)


@figure('BottleRioter', (1., .55, .2))
def bottle(fig):
    """A Rioter with a bottle cocked back, its rag alight."""
    p = Pose(17.4, ((7.4, -6.6, .0), (-7., 7., .5)), lean=-.04, twist=.4, look=(0, .04, .05))
    C = p.chest
    for i in (0, 1):
        boot(fig, 'Boot' + 'LR'[i], p.feet[i], (-1, 1)[i], top=7.6)
    hr = aim(C.w(-4.5, 20.5, 25.), unit((-.5, .18, .85)), (-.35, .1, .9))
    hl = Fr(C.w(20., -11., 15.), yaw=-.3, pitch=-.25, roll=-.4)
    wr = hand(fig, 'HandR', hr, 1, CON_SKIN, g=1.5, k=1.12)
    wl = palm(fig, 'HandL', hl, -1, CON_SKIN, k=1.1, curl=.16, spread=.24)
    sh, tr = jumpsuit(fig, p, (wl - unit(wl - C.w(0, -11, 13)) * 1.2, wr - V(0, 0, 1.)), number='2093', seed=40, bend=((-.3, -1, -.6), (0, 1, -.6)))
    for i, w in enumerate((wl, wr)):
        broken_cuff(fig, 'Cuff' + 'LR'[i], w, sh.arms[i].b, seed=i + 5)
    head(fig, p.head(22.2, 1.02), CON_SKIN, brow=.7, mouth='grit', stubble=.85, scalp=.8, jaw=1.05, nose=1.12, brows=(.16, .11, .09), eye=(.2, .32, .2), neck=1.05, bruise=True)
    green = mix((.55, .95, .45), INK, .3)
    f = Fr(hr.o - hr.R[:, 2] * 1.2, R=hr.R)
    fig.put('Bottle', turned([(0, -3.6), (2.4, -3.6), (2.85, -3.1), (2.9, 3.6), (2.6, 5.), (1.5, 6.8), (1.15, 8.), (1.12, 10.2), (1.4, 10.3), (1.4, 11.2), (1.05, 11.3), (0, 11.3)], f, 32), 'glass:.28', green)
    fig.put('BottleLabel', turned([(2.92, -1.6), (3., -1.55), (3.02, 2.), (2.94, 2.05)], f, 32), 'cloth', (.86, .82, .66))
    rag = [f.w(0, 0, 9.8), f.w(.1, .1, 11.6), f.w(-.9, .5, 12.6), f.w(-1.9, .9, 11.6)]
    fig.put('Rag', tube(rag, lambda t: 1.0 - .25 * t + .14 * np.sin(t * 30), 26, 9), 'cloth', (.85, .8, .7))
    flame(fig, 'Flame', f.w(-.8, .5, 12.6), 1.15)


@figure('BallAndChain', (1., .55, .2), yaw=-.1, pitch=.14)
def ball_chain(fig):
    """The Rioter's variant: bent double, hauling an iron ball chained to his ankle."""
    p = Pose(16., ((10.5, -6.2, -.1), (-7.5, 7.2, .15, .6, .3)), lean=.62, twist=.1, look=(0, .3, -.04))
    C = p.chest
    for i in (0, 1):
        boot(fig, 'Boot' + 'LR'[i], p.feet[i], (-1, 1)[i], top=7.6)
    hl = aim(C.w(4., -14.5, -6.), (.45, .5, .75), (.35, .15, -1))
    hr = aim(C.w(10., 13.5, -4.), (.3, -.5, .8), (.55, -.1, -1))
    wl = hand(fig, 'HandL', hl, -1, CON_SKIN, k=1.12)
    wr = hand(fig, 'HandR', hr, 1, CON_SKIN, k=1.12)
    sh, tr = jumpsuit(fig, p, (wl, wr), number='1186', seed=50, broad=1.16, bend=((-.9, -1, .2), (-.9, 1, .2)))
    for i, w in enumerate((wl, wr)):
        broken_cuff(fig, 'Cuff' + 'LR'[i], w, sh.arms[i].b, seed=i + 9)
    head(fig, p.head(21.6, 1.02, 2.4), CON_SKIN, brow=.9, mouth='grit', stubble=.9, scalp=.35, jaw=1.15, brows=(.35, .33, .32), neck=1.2, lids=.4)
    ft = p.feet[1]
    a = ft.w(-1.2, 0, 7.2)
    shackle(fig, 'Ankle', a - V(0, 0, 1.2), a + V(0, 0, 1.2), 3.7, w=1.4)
    ball = V(-15., 32., 11.6)
    ring = ball + unit(V(.3, -1., .05)) * 13.4
    path = [a + V(-.6, 4.8, -.4), a + V(-1., 7., -4.), ring + V(.8, -3.4, -4.), ring + V(.2, -1.2, 0)]
    links(fig, 'Chain', path, 2.3, .62, STEEL)

    def iron(P):
        d = sph(P, ball, 11.6)
        q = P - ball
        d = smin(d, smax(np.abs(q[:, 1] * .97 + q[:, 0] * .24) - 1.5, norm(q) - 12.1, .2), .15)
        return d + .1 * noise(P, 2.6, 5) * .6
    fig.clay('Ball', iron, 'steel', mix(IRON, WHITE, .1), .22, lambda P, N, K: tint(K, (.42, .26, .18), .55 * step(.35, 1.1, noise(P, 5., 12))), lit=1.6)
    u = unit(ring - ball)
    fig.clay('BallEye', lambda P: any_(cyl(P, ball + u * 11., ball + u * 12.4, 2.6, .4), tor(P, ring, np.cross(u, (0, 0, 1)), 1.8, .6)), 'metal', mix(IRON, STEEL, .5), .13)
    c = [Fr(ball + ((np.cos(t) * unit(V(-.97, .24, 0)) + np.sin(t) * V(0, 0, 1)) * 12.05), R=(lambda n: np.stack([n, unit(np.cross(V(.24, .97, 0), n)), V(.24, .97, 0)], 1))(np.cos(t) * unit(V(-.97, .24, 0)) + np.sin(t) * V(0, 0, 1))) for t in np.arange(14) * 2 * np.pi / 14]
    buttons(fig, 'BallRivets', c, .8, mix(IRON, STEEL, .5), 'metal')
    fw = unit(V(.35, -1., .25))
    y = unit(np.cross((0, 0, 1), fw))
    fig.text('BallText', '100 LB', iron, Fr(ball, R=np.stack([fw, y, np.cross(fw, y)], 1)), 5.4, 'paint', (.86, .84, .78), .06, STENCIL)


INKBLUE, TAPE = (.2, .3, .5), (.92, .9, .84)


@figure('Thug', (.6, .62, .66))
def thug(fig, armoured=False):
    """A hunched brute in a grey tank top, its jumpsuit knotted at the waist, tattooed arms, giant taped fists. A broken cuff hangs on one arm, red wraps cover the knuckles. Charging, it wears banded steel on its shoulders."""
    p = Pose(16., ((-3., -9., -.3), (4.6, 9.4, .25)), lean=.34 if not armoured else .5, twist=.12, look=(.0, .16 if not armoured else .3, 0))
    H, C = p.hip, p.chest
    for i in (0, 1):
        boot(fig, 'Boot' + 'LR'[i], p.feet[i], (-1, 1)[i], k=1.32, top=6.6)
    tr = trousers(fig, p, ORANGE, (6.9, 5.8, 4.7), gap=5.2, wide=1.2, hem=5.4, bag=.8, seed=61, end=.6, amp=.55, dirt=.5)
    sho = [C.w(-1., s * 15.4, 16.) for s in (-1, 1)]
    if armoured:
        o = [C.w(17., -15.5, -1.), C.w(15., 16.5, -.5)]
    else:
        o = [C.w(15.5, -19.5, -3.5), C.w(20., 16., 7.)]
    fr = [aim(o[0], (.3, .55, .75), (.55, .1, -.8)), aim(o[1], (-.1, -.6, .8), (1, -.25, -.1 if not armoured else -.7))]
    K = 2.15
    w = [h.w(np.array((-5.4, s * 1.2, 0)) * K) for h, s in zip(fr, (-1, 1))]
    el = [ik(sho[i], w[i], C.d(-.55, s, -.1), 25.5) for i, s in enumerate((-1, 1))]

    def torso(P):
        q = C(P)
        Q = np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1)
        d = loft(q, [(-3, 0, 0, 8., 10.), (1., .8, 0, 9.6, 11.4), (6, .6, 0, 9.6, 12.2), (11, .2, 0, 10.2, 14.), (16., -1., 0, 8.6, 13.), (20, -1.4, 0, 5.4, 7.)], 1.)
        d = smin(d, ell(Q, (3., 0, 3.4), (8.4, 10., 6.6)), 2.)
        d = smin(d, ell(Q, (6., 5.6, 12.4), (4.8, 6.2, 4.6)), 1.6)
        d = smin(d, ell(Q, (-4.6, 7.4, 12.6), (5.4, 7., 7.)), 2.2)
        d = smin(d, cap(Q, (1.2, 2.4, 22.6), (-1.4, 12.4, 18.4), 3.8, 3.6), 2.2)
        d = d + .5 * np.exp(-(q[:, 1] / 1.1) ** 2) * step(8, 11, q[:, 2]) * step(17, 14, q[:, 2]) * (q[:, 0] > 2)
        return d + .4 * np.exp(-(q[:, 1] / 1.4) ** 2) * (q[:, 0] < -3)

    def skin(P):
        d = torso(P)
        for i, s in enumerate((-1, 1)):
            d = smin(d, muscle(P, sho[i], el[i], w[i], 6.7, C.d(1, -s * .3, .2), 1.12), 1.7)
        return d

    def tattoo(P, N, col):
        col = tint(col, mix(CON_SKIN, (.82, .42, .34), .7), .25 * np.exp(-((C(P)[:, 2] - 12) / 5) ** 2) * (np.abs(C(P)[:, 1]) < 9))
        for i in (0, 1):                                      # bands and flames up one arm, a barbed ring and a star on the other
            U, L = aim(sho[i], el[i] - sho[i], C.d(1, 0, 0)), float(np.linalg.norm(el[i] - sho[i]))
            W, M = aim(el[i], w[i] - el[i], C.d(1, 0, 0)), float(np.linalg.norm(w[i] - el[i]))
            q, r = U(P), W(P)
            near = np.hypot(q[:, 0], q[:, 1]) < 8.2
            t, th = q[:, 2] / L, np.arctan2(q[:, 1], q[:, 0])
            t2, t3 = r[:, 2] / M, np.arctan2(r[:, 1], r[:, 0])
            near2 = np.hypot(r[:, 0], r[:, 1]) < 6.4
            if i == 0:
                m = near * (t > .2) * (t < .98) * (np.abs(np.mod(t * 3.6 + .16 * np.sin(th * 6), 1) - .5) < .2)
                m = np.maximum(m, near * (np.abs(t - .16 - .1 * np.abs(np.mod(th * 1.6, 1) - .5) * 2) < .035))
                m = np.maximum(m, near2 * (t2 > .1) * (t2 < .5) * (np.abs(np.mod(t2 * 7 + .35 * np.sin(t3 * 4), 1) - .5) < .24))
            else:
                m = near * ((np.abs(t - .62 - .03 * np.sin(th * 7)) < .022) | ((np.abs(np.mod(th * 7 / (2 * np.pi) + .25, 1) - .5) < .1) & (np.abs(t - .62) < .075)))
                sp = poly(np.stack([(q[:, 0] * np.sin(.5) * -1 + (q[:, 1]) * np.cos(.5)) , -q[:, 2] + L * .28], 1), star(5, 2.9, .42))
                m = np.maximum(m, (sp < 0) * (sp > -.42) * near * (q[:, 0] + q[:, 1] > 3.))
                m = np.maximum(m, near2 * (np.abs(t2 - .28) < .05) + near2 * (np.abs(t2 - .42) < .022))
            col = tint(col, INKBLUE, .8 * m)
        return col
    fig.clay('Body', skin, 'skin', CON_SKIN, .22, tattoo, lit=.5)

    def tankarm(Q):                                           # leaves a strap a hand wide, curving in under the arm
        return np.interp(Q[:, 2], [2, 7, 10, 14, 19, 24], [15., 12.2, 9.6, 8.3, 8.6, 9.5]) - Q[:, 1]

    def tankneck(Q):
        front = np.interp(Q[:, 1], [0, 2., 4., 5.2, 6], [12.6, 13.2, 15.6, 19., 26.])
        back = np.interp(Q[:, 1], [0, 2.5, 4.4, 5.2, 6], [16.4, 16.8, 18.4, 21., 27.])
        return (np.where(Q[:, 0] > 0, front, back) - Q[:, 2]) * .6

    def hemline(q):
        Q = np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1)
        return step(.75, .6, np.minimum(tankarm(Q), tankneck(Q)))

    def tank(P):
        q = C(P)
        Q = np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1)
        d = torso(P) - .5
        d = cut(d, tankarm(Q), .3)
        d = cut(d, tankneck(Q), .3)
        return smax(d, -1.5 - q[:, 2], .3) - creases(P, C, [(1.4, 1., .3, .5, .8, .8), (3.2, -1.4, 2.4, .5, .8, .9), (3., 1.6, -1.8, .45, .8, 1.), (6., 2., 2.2, .3, .9, 2.), (6.2, 1.8, -2.4, .3, .9, 2.)])
    fig.clay('Tank', tank, 'cloth', (.6, .62, .66), .2, lambda P, N, K: tint(tint(K, (.42, .36, .3), .45 * step(.3, 1.1, noise(P, 6., 31))), (.4, .42, .47), .7 * hemline(C(P))))
    # the jumpsuit's top half, rolled down and knotted by its sleeves
    waistband(fig, H, lambda P: any_(torso(P), tr(P)), ORANGE, 1.25)
    for i, s in enumerate((-1, 1)):
        boxed(fig, 'Fist' + 'LR'[i], fr[i], s, K, el[i], w[i], skin)
    broken_cuff(fig, 'Cuff', el[1] + (w[1] - el[1]) * .47, el[1], r=5.5, away=unit((.35, .5, -1.)), k=1.75, seed=4)
    if armoured:
        for i, s in enumerate((-1, 1)):
            f = Fr(C.w(-1., s * 16.6, 18.4), R=C.R @ Fr(roll=s * .45).R)
            steel = (.62, .68, .78)

            def pad(P, f=f):
                q = f(P)
                d = None
                for k in range(3):
                    e = np.abs(ell(q, (0, s * 1.5 * k, -2.5 * k), (9.6 - .3 * k, 8.4 - .2 * k, 5.8 - .2 * k))) - .55
                    e = smax(e, .9 - 2.5 * k - q[:, 2] - .012 * q[:, 0] ** 2, .25)
                    e = e + .3 * np.exp(-((q[:, 2] - 1.9 + 2.5 * k + .012 * q[:, 0] ** 2) / .25) ** 2)
                    d = e if d is None else np.minimum(d, e)
                return d

            def worn(P, N, K, f=f):                              # each band's lower edge dark, rust in the hollows
                q = f(P)
                z = q[:, 2] + .012 * q[:, 0] ** 2
                e = np.max(np.stack([np.exp(-((z - 1.7 + 2.5 * k) / .55) ** 2) for k in range(3)]), 0)
                return tint(tint(K, (.4, .3, .26), .3 * step(.4, 1.1, noise(P, 4., 6))), (.13, .14, .18), .85 * e)
            fig.clay('Pad' + 'LR'[i], pad, 'steel', steel, .2, worn, lit=1.6)
            rv = [(f.w(x, s * 14, z), f.d(0, -s, .12)) for x, z in ((-6.2, .2), (0, 1.1), (6.2, .2), (-5.6, -2.4), (5.6, -2.4), (-5., -4.9), (5., -4.9))]
            buttons(fig, 'Rivets' + 'LR'[i], [on(pad, cast(pad, a[None], b)[0], out=.1) for a, b in rv], .85, mix(steel, WHITE, .35), 'metal')
    head(fig, p.head(24.6, 1.08, 6.2), CON_SKIN, brow=.95, mouth='grit' if armoured else 'scowl', stubble=.8, scalp=.62, jaw=1.24, nose=1.12, neck=1.5, brows=(.24, .17, .13), scar=True, ears=.85, lids=.5)
    # his tags
    c = [C.w(x, y, z) for x, y, z in ((3.4, -5.4, 21.4), (9., -3.2, 17.6), (11.4, 0, 14.6), (9., 3.2, 17.6), (3.4, 5.4, 21.4))]
    links(fig, 'TagChain', c, .52, .17, STEEL)
    t = on(lambda P: any_(skin(P), tank(P)), C.w(12.4, 0, 13.6), out=.3)
    fig.clay('Tags', lambda P: any_(*[cut(slab(Fr(t.w(.2 * k, .5 * k, -.6), R=t.R @ Fr(roll=.3 * (k * 2 - 1)).R)(P), [(-.8, 1.4), (.8, 1.4), (1., 1.), (1., -1.3), (.6, -1.7), (-.6, -1.7), (-1., -1.3), (-1., 1.)], .12, .06, (1, 2, 0)), cyl(Fr(t.w(.2 * k, .5 * k, -.6), R=t.R @ Fr(roll=.3 * (k * 2 - 1)).R)(P), (-1, 0, 1.), (1, 0, 1.), .22, .02), .03) for k in (0, 1)]), 'metal', (.8, .83, .88), .07)


def waistband(fig, H, both, col, k=1., r=(1.5, 1.)):
    """A jumpsuit's top rolled down round the waist, its sleeves tied in front."""
    def roll(P):
        q = H(P)
        th = np.arctan2(q[:, 1], q[:, 0])
        d = both(P)
        z = q[:, 2] - .4
        d = np.sqrt(np.maximum(d - .2, 0) ** 2 * 1. + (z / 1.5) ** 2 * .7) - 1.35 * k
        return d - .3 * np.sin(th * 9 + z * 1.6 + 1.2 * np.sin(th * 4)) - .16 * np.sin(th * 23 + z * 2.)
    fig.clay('Rolled', roll, 'cloth', mix(col, INK, .06), .18)
    n = seat(both, H, 0, .4, 1.6 * k)
    fig.clay('Knot', lambda P: smin(ell(n(P), (.4, 0, 0), (1.9 * k, 2.4 * k, 1.8 * k)), tor(n(P), (.3, 0, 0), (.2, 1, .3), 1.55 * k, .85 * k), .4) - .14 * np.sin(n(P)[:, 2] * 4 + n(P)[:, 1] * 3), 'cloth', col, .14)
    for s, L, sw in ((-1, 11.5, -1.), (1, 13.5, .4)):
        pts = [n.w(.2, s * .8, -.8), n.w(1.8 * k, s * 2.6 * k, -3.2), n.w(1.5, s * 3.8 * k + sw * .5, -L * .62), n.w(.6, s * 4.4 * k + sw, -L)]
        c = curve(pts, 9)
        rs = [1.35 * k, 1.5 * k, 1.75 * k, 1.9 * k, 2. * k, 2. * k, 2.05 * k, 2.1 * k, 2.1 * k]

        def sleeve(P, c=c, rs=rs, s=s):
            q = H(P)
            d = chain(P, c, rs, .5)
            ph = (P - c[0]) @ unit(c[-1] - c[0])
            d = d - .2 * np.sin(ph * 2.7 + 1.4 * np.sin(q[:, 1] * 1.3)) * step(0, 1, ph)
            return cut(d, cap(P, c[-1] - unit(c[-1] - c[-2]) * .3, c[-1] + unit(c[-1] - c[-2]) * 5, 1.45 * k), .2)
        fig.clay('Sleeve' + 'LR'[s > 0], sleeve, 'cloth', col, .16)


def boxed(fig, name, fr, s, K, el, w, arm):
    """A giant fist wound in tape to the middle of the forearm, the fingers' ends bare."""
    f0 = lambda P: fist(fr(P) / K, s, .5) * K

    def hands(P):
        q = fr(P) / K
        Q = q * np.array((1, s, 1), F)
        wrap = np.mod(Q[:, 0] * 1.05 + .32 * Q[:, 2] + 9, 1.) - .5
        return f0(P) - .14 * K * step(.6, 1.6, Q[:, 1] + .3 * (Q[:, 0] < 0)) * (.5 - np.abs(wrap)) * 1.1

    def paint(P, N, C):
        Q = fr(P) / K * np.array((1, s, 1), F)
        bare = step(.5, .3, Q[:, 1]) * step(-.2, .1, Q[:, 0] + .2) + step(-.2, -.4, Q[:, 1]) * (Q[:, 0] > -2.6)
        C = tint(C, CON_SKIN, np.clip(bare, 0, 1))
        wrap = np.mod(Q[:, 0] * 1.05 + .32 * Q[:, 2] + 9, 1.) - .5
        C = tint(C, (.6, .55, .46), .55 * step(.40, .48, np.abs(wrap)) * (1 - np.clip(bare, 0, 1)))
        red = step(.9, 1.15, Q[:, 0]) * step(.2, .5, Q[:, 1] + .35 * Q[:, 0]) * step(2.75, 2.5, Q[:, 1])
        return tint(tint(C, KNUCKLE, .92 * red), mix(KNUCKLE, INK, .5), .45 * red * step(.38, .48, np.abs(wrap)))
    fig.clay(name, hands, 'cloth', TAPE, .2, paint, lit=.6)
    u = unit(w - el)
    L = float(np.linalg.norm(w - el))
    fr2 = aim(el, u, (0, 0, 1))

    def wraps(P):
        q = fr2(P)
        th = np.arctan2(q[:, 1], q[:, 0])
        d = arm(P) - .28 - .34 * (.5 - np.abs(np.mod(q[:, 2] / 2.3 + th / (2 * np.pi), 1) - .5))
        return smax(smax(d, np.maximum(L * .52 - q[:, 2], q[:, 2] - L - 2.6), .3), np.hypot(q[:, 0], q[:, 1]) - 6.6, .3)

    def seam(P, N, C):
        q = fr2(P)
        th = np.arctan2(q[:, 1], q[:, 0])
        return tint(C, (.6, .55, .46), .6 * step(.4, .48, np.abs(np.mod(q[:, 2] / 2.3 + th / (2 * np.pi), 1) - .5)))
    fig.clay(name + 'Wraps', wraps, 'cloth', TAPE, .18, seam, lit=.6)


@figure('ThugCharging', (1., .32, .2))
def thug_charging(fig):
    thug(fig, True)


@figure('Shiv', (.85, .85, .8))
def shiv(fig):
    """Hooded: a pale hoodie, two lit eyes in the dark of it, creeping low with a long taped shank held back."""
    top, legs = mix((.85, .85, .8), INK, .22), (.3, .3, .34)
    p = Pose(14.6, ((9.5, -6.8, -.15), (-8.5, 7.6, .5, .8, .3)), lean=.42, twist=.28, look=(-.06, .16, .08), pelvis=.1)
    H, C = p.hip, p.chest
    for i in (0, 1):
        boot(fig, 'Boot' + 'LR'[i], p.feet[i], (-1, 1)[i], k=.94, top=7.)
    tr = trousers(fig, p, legs, (4.5, 3.8, 3.), gap=4.2, wide=.92, hem=5., bag=.6, seed=71, end=.5, dirt=.3)
    d = unit((.95, -.08, .3))
    hr = aim(C.w(-1.5, 15.6, 5.5), d, (.3, .1, -1))
    hl = Fr(C.w(18., -10.5, 9.), yaw=.1, pitch=-.15, roll=-.7)
    wr = hand(fig, 'HandR', hr, 1, CON_SKIN, g=1.1)
    wl = palm(fig, 'HandL', hl, -1, CON_SKIN, curl=.42, spread=.2)

    sh = shirt(fig, p, top, (wl, wr), broad=.9, seed=72, name='Hoodie', cuff=mix(top, INK, .25), r=(3.7, 3.2, 2.7), bend=((-.4, -1, -.3), (-.8, 1, .2)), tuck=.55, reach=22)
    both = lambda P: any_(sh.torso(P), tr(P))

    def rib(P):
        q = H(P)
        th = np.arctan2(q[:, 1], q[:, 0])
        return smax(both(P) - .75 - .12 * np.sin(th * 40), np.abs(q[:, 2] + .4) - 1.7, .35)
    fig.clay('Hem', rib, 'cloth', mix(top, INK, .25), .13)
    # the pouch in front, the hood's strings
    fr = Fr(C.w(0, 0, 4.4), R=C.R)
    fig.patch('Pocket', sh.torso, fr, 5.4, 2.7, 'cloth', mix(top, INK, .08), .3, corner=.3, nu=27, shape=lambda u, v: (u * (1 - .26 * step(-.3, 1, v)), v))
    h = p.head(21.4, .98, .6)
    hood(fig, h, C, top, (1., 1., .94))
    for s in (-1, 1):
        a = h.w(4.6, s * 2.6, -6.6)
        q = cast(sh.body, [C.w(24, s * 2., z) for z in (13., 10.6, 8. - s)], C.d(-1, 0, 0)) + C.d(.35, 0, 0)
        fig.put('String' + 'LR'[s > 0], tube([a, q[0], q[1], q[2]], .3, 30, 8), 'cloth', NUMBER)
        fig.put('Aglet' + 'LR'[s > 0], tube([q[2], q[2] - C.d(0, 0, 1.2)], .36, 6, 8), 'metal', STEEL)
    shank(fig, 'Shank', Fr(hr.o, R=np.stack([unit(np.cross(np.cross(d, (0, 0, -1)), d)), unit(np.cross(d, (0, 0, -1))), d], 1)), 20.)


def hood(fig, h, C, cloth, eyes):
    """A deep hood, its peak standing up behind; a face lost in shadow but for its eyes."""
    def outer(P):
        q = h(P)
        Q = np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1)
        d = ell(Q, (-.8, 0, 1.1), (7.6, 7., 8.2))
        d = smin(d, chain(Q, [(-2.6, 0, 5.4), (-4.8, 0, 9.), (-8.4, 0, 12.6)], (4.8, 3., .7), 1.), 2.4)
        d = smin(d, loft(q, [(-9.6, -1.8, 0, 8.4, 9.6), (-7.4, -1.4, 0, 7.4, 8.), (-4.4, -1., 0, 6.6, 6.6)], .8), 1.6)
        return d

    def f(P):
        q = h(P)
        Q = np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1)
        d = outer(P)
        lip = ell(Q, (6.4, 0, -.6), (5.2, 4.7, 6.2))
        d = smin(d, np.sqrt(np.maximum(np.abs(lip) - .1, 0) ** 2 + np.maximum(np.abs(d) - .2, 0) ** 2) - .75, .5)
        d = cut(d, lip, .35)
        d = cut(d, ell(Q, (1.6, 0, -.4), (5.6, 4.8, 6.)), .3)
        d = d - .22 * np.sin(q[:, 0] * 2.1 + 1.4 * np.sin(q[:, 2] * .8)) * step(2, -1, q[:, 0]) * step(-9, -5, q[:, 2])
        d = d + .2 * np.exp(-(q[:, 1] / .18) ** 2) * (q[:, 2] > 1)
        return d
    fig.clay('Hood', f, 'cloth', cloth, .16)

    def face(P):
        q = h(P)
        Q = np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1)
        d = ell(Q, (-.6, 0, .4), (5.4, 4.7, 5.6))
        d = smin(d, ell(Q, (1.4, 0, -3.2), (3.6, 3.4, 3.2)), 1.6)
        return d
    fig.clay('Face', face, 'cloth', (.012, .011, .018), .2, cav=0, lit=0)

    def slits(P):
        q = h(P)
        Q = np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1)
        return ell(Q, (4.5, 1.95, .7), (.6, 1.2, .42), Fr(roll=-.42, yaw=.3))
    fig.clay('Eyes', slits, 'glow:7', eyes, .07, cav=0, lit=0)


@figure('TwinShanks', (.85, .85, .8))
def twin(fig):
    """The other Shiv: wiry and shirtless, a red headband, his jumpsuit knotted at the waist, a shank in each hand."""
    p = Pose(15.4, ((8., -7.4, -.2), (-6.4, 7.8, .45)), lean=.28, twist=-.2, look=(-.12, .14, -.05))
    H, C = p.hip, p.chest
    for i in (0, 1):
        boot(fig, 'Boot' + 'LR'[i], p.feet[i], (-1, 1)[i], k=.94, top=7.2)
    tr = trousers(fig, p, ORANGE, (4.6, 3.9, 3.1), gap=4.2, wide=.92, hem=5.2, bag=.7, seed=81, end=.55, dirt=.45)
    d1, d2 = unit((.86, -.22, .46)), unit((-.25, -.93, .16))
    hr = aim(C.w(13.5, 14.5, 9.), d1, (.5, -.1, -.6))
    hl = aim(C.w(14.5, -12.5, 6.), -d2, (.9, -.1, .3))
    wr = hand(fig, 'HandR', hr, 1, CON_SKIN, g=1.1)
    wl = hand(fig, 'HandL', hl, -1, CON_SKIN, g=1.1)
    ws = (wl, wr)
    sho = [C.w(0, s * 9.4, 13.4) for s in (-1, 1)]
    el = [ik(sho[i], ws[i], C.d(-.5, s, -.5), 21.5) for i, s in enumerate((-1, 1))]

    def torso(P):
        q = C(P)
        Q = np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1)
        d = loft(q, [(-3, 0, 0, 5.4, 7.2), (1., .2, 0, 5.1, 6.7), (5, .3, 0, 5.3, 7.2), (9.4, .2, 0, 6., 9.), (13., -.4, 0, 5., 8.6), (16., -.7, 0, 3.6, 4.8)], .9)
        d = smin(d, ell(Q, (3.6, 3.5, 10.4), (2.7, 3.6, 2.5)), .8)
        d = smin(d, ell(Q, (-3., 4.4, 9.6), (3., 4., 5.2)), 1.4)
        d = smin(d, cap(Q, (-.4, 1.6, 17.6), (-.8, 8., 14.6), 1.9, 1.9), 1.4)
        d = smin(d, cap(Q, (3.6, .8, 14.9), (1.2, 7.4, 15.1), .55, .5), .5)      # collar bones
        for z in (1.4, 3.6, 5.8):                                                    # a lean belly
            d = smin(d, ell(Q, (4.5, 1.35, z), (1.2, 1.25, 1.)), .35)
        for k in range(3):                                                           # and ribs
            d = d - .2 * np.exp(-((Q[:, 2] - 5.4 - k * 1.5 + .35 * (Q[:, 1] - 5)) / .4) ** 2) * step(3.8, 5., Q[:, 1]) * (q[:, 0] > -1)
        return d + .3 * np.exp(-(q[:, 1] / .5) ** 2) * (np.abs(q[:, 0]) > 2) * (q[:, 2] < 13)

    def skin(P):
        d = torso(P)
        for i, s in enumerate((-1, 1)):
            d = smin(d, muscle(P, sho[i], el[i], ws[i], 3.75, C.d(1, -s * .3, .2)), 1.)
        return d

    def ink(P, N, col):
        q = C(P)
        # a serpent's S across the chest, numerals, a band on each arm
        w = np.abs(q[:, 1] - 1.2 * np.sin(q[:, 2] * 1.05) - (q[:, 2] - 8) * .55)
        m = (q[:, 0] > 1) * (q[:, 2] > 3.6) * (q[:, 2] < 14) * ((w < .42) | (np.abs(w - .95) < .13))
        for i in (0, 1):
            U, L = aim(sho[i], el[i] - sho[i], C.d(1, 0, 0)), float(np.linalg.norm(el[i] - sho[i]))
            t = U(P)
            th = np.arctan2(t[:, 1], t[:, 0])
            near = np.hypot(t[:, 0], t[:, 1]) < 4.
            m = np.maximum(m, near * ((np.abs(t[:, 2] / L - .55 - .05 * np.abs(np.mod(th * 5 / np.pi, 2) - 1)) < .045) | (np.abs(t[:, 2] / L - .74) < .02)))
        col = tint(col, INKBLUE, .78 * m)
        nip = np.exp(-(((np.abs(q[:, 1]) - 4.6) / .55) ** 2 + ((q[:, 2] - 9.4) / .5) ** 2)) * (q[:, 0] > 2)
        return tint(col, (.72, .4, .34), .7 * nip)
    fig.clay('Body', skin, 'skin', CON_SKIN, .16, ink, lit=.5)
    waistband(fig, H, lambda P: any_(torso(P), tr(P)), ORANGE, .92)
    h = p.head(21.6, .95, 1.4)
    head(fig, h, CON_SKIN, brow=.8, mouth='smirk', stubble=.45, scalp=.6, jaw=.9, nose=1.1, neck=.82, brows=(.18, .12, .1), scar=False, lids=.25)
    red = (.8, .15, .15)

    def band(P):
        q = h(P)
        return smax(ell(q, (-.5, 0, 1.6), (6.35, 5.85, 5.95)) - .1, np.abs(q[:, 2] - 3.6 - .08 * q[:, 0]) - 1.15, .3) - .1 * np.sin(q[:, 2] * 5 + .6 * np.sin(np.arctan2(q[:, 1], q[:, 0]) * 3))
    fig.clay('Headband', band, 'cloth', red, .12)
    fig.clay('HeadbandKnot', lambda P: ell(h(P), (-6.7, .4, 3.2), (1.1, 1.3, 1.1)) - .1 * np.sin(h(P)[:, 1] * 6), 'cloth', red, .1)
    for s, L in ((-1, 8.6), (1, 7.)):
        c = np.array([(-7., .4, 3.2), (-9.4, .4 + s * 1.2, 3.4), (-11.8, .4 + s * 2.2, 2.2), (-14 - .3 * L + 2, .4 + s * 2.6, 2.4 - s * .8)])
        g = curve(h.w(c), 24)
        t = np.gradient(g, axis=0)
        side = unit_rows(np.cross(t, h.d(0, 1, .25)))
        wd = np.linspace(.75, 1.25, 24)[:, None]
        v = np.linspace(-1, 1, 5)
        G = (g[:, None] + side[:, None] * (v[None, :, None] * wd[:, None])).reshape(-1, 3).astype(F)
        N = np.repeat(unit_rows(np.cross(side, t)), 5, 0).astype(F)
        fig.put('Tail' + 'LR'[s > 0], shell(G, N, 24, 5, .22), 'cloth', red)
    for nm, hd, dr in (('ShankR', hr, d1), ('ShankL', hl, d2)):
        x = unit(np.cross(np.cross(dr, (0, 0, -1)), dr))
        shank(fig, nm, Fr(hd.o, R=np.stack([x, np.cross(dr, x), dr], 1)), 20. if nm == 'ShankR' else 16.)
    for i in (0, 1):                                                                 # rag wound round the wrists
        u = unit(ws[i] - el[i])
        fr = aim(ws[i], u, (1, 0, 0))
        fig.clay('Rag' + 'LR'[i], lambda P, fr=fr: smax(skin(P) - .3 - .2 * np.abs(np.sin(fr(P)[:, 2] * 1.9 + .5 * np.arctan2(fr(P)[:, 1], fr(P)[:, 0]))), np.maximum(np.abs(fr(P)[:, 2] + 2.) - 2.3, np.hypot(fr(P)[:, 0], fr(P)[:, 1]) - 4), .3), 'cloth', TAPE, .12)


MUSTARD, UNDER, BRASS, WORKGLOVE = (.72, .6, .3), (.36, .4, .5), (1., .82, .36), (.34, .28, .2)


@figure('Turnkey', (.95, .78, .3))
def turnkey(fig):
    """The prison's janitor: mustard overalls, a beanie with a red bobble, a great ring of brass keys at his hip, his hammer; a Floor Mine on his back."""
    p = Pose(16.6, ((8.4, -6., .05), (-6.6, 7., .3, 1.4, .42)), lean=.12, twist=-.14, look=(-.22, .06, .05))
    H, C = p.hip, p.chest
    for i in (0, 1):
        boot(fig, 'Boot' + 'LR'[i], p.feet[i], (-1, 1)[i], mix(LEATHER, (.5, .3, .15), .3), top=7.4)
    tr = trousers(fig, p, MUSTARD, (5.3, 4.6, 3.8), gap=4.7, wide=1.05, hem=4.6, bag=.6, seed=91, end=.6, amp=.5, dirt=.55, top=4.)
    d = unit((-.55, .22, .8))
    hr = aim(C.w(10.5, 13.8, 6.5), d, (.7, 0, .4))
    hl = aim(C.w(9.5, -13.5, .5), (.1, .3, 1), (.75, .3, -.5))
    wr = hand(fig, 'HandR', hr, 1, WORKGLOVE, 'leather', g=.95, cuff=mix(WORKGLOVE, WHITE, .18))
    wl = hand(fig, 'HandL', hl, -1, WORKGLOVE, 'leather', g=.6, cuff=mix(WORKGLOVE, WHITE, .18))
    sh = shirt(fig, p, UNDER, (wl, wr), broad=1.0, seed=92, belly=1.7, cuff=False, bend=((-.6, -1, -.4), (-.5, 1, -.7)), chest=.85)
    collar(fig, p, sh.body, mix(UNDER, WHITE, .12), open_=.5)
    # the bib: up from the trousers over his belly, side to side and higher in front
    trunk = lambda P: any_(sh.torso(P), tr(P))

    def bib(P):
        q = C(P)
        y = np.abs(q[:, 1])
        topz = np.where(q[:, 0] > 0, np.interp(y, [0, 5., 6., 7.6, 9.5, 11], [11.2, 11.2, 10.6, 6.4, 4.2, 3.8]), np.interp(y, [0, 3.4, 6.5, 11], [9.6, 8.6, 5., 3.8]))
        d = trunk(P) - .55
        return smax(smax(d, q[:, 2] - topz, .25), -1.2 - q[:, 2], .3) + .16 * np.exp(-((topz - q[:, 2] - .8) / .1) ** 2)
    fig.clay('Bib', bib, 'cloth', MUSTARD, .16, lambda P, N, K: tint(K, mix(MUSTARD, (.3, .2, .12), .7), .5 * step(.3, 1.2, noise(P, 5., 22))))
    fig.patch('BibPocket', bib, Fr(C.w(0, 0, 7.6), R=C.R), 3.3, 2.1, 'cloth', mix(MUSTARD, WHITE, .08), .25, corner=.3)
    fig.patch('KneePatch', tr, Fr(tr.legs[0].b, R=aim(V(0, 0, 0), -unit(tr.legs[0].c - tr.legs[0].a), p.feet[0].R[:, 0]).R), 2.5, 2.6, 'cloth', mix(MUSTARD, INK, .35), .22, corner=.2)
    for i, (y, c) in enumerate(((-1.4, (.85, .25, .2)), (-.4, STEEL))):                 # a pencil and a driver in it
        o = cast(bib, [C.w(24, y, 9.9)], C.d(-1, 0, 0))[0] + C.d(.35, 0, 0)
        fig.put(f'Tool{i}', tube([o - C.d(0, 0, 1), o + C.d(.1, .1 * i, 1.6 + .6 * i)], .34, 6, 8), 'paint', c)
    strapc = (.5, .4, .2)
    over = lambda P: any_(sh.body(P), bib(P))
    for s in (-1, 1):
        a = cast(over, [C.w(24, s * 4.4, 10.2), C.w(24, s * 4.9, 13.)], C.d(-1, 0, 0))
        b = cast(over, [C.w(-1, s * 5.9, 30)], C.d(0, 0, -1))
        c = cast(over, [C.w(-24, s * 4.6, 13.), C.w(-24, s * 2.6, 9.4)], C.d(1, 0, 0))
        fig.strap('Brace' + 'LR'[s > 0], over, np.concatenate([a, b, c]), 1.15, 'cloth', strapc, .32, n=70)
        o = on(lambda P: over(P) - .4, a[0], out=.1)
        fig.clay('Buckle' + 'LR'[s > 0], lambda P, o=o: any_(cut(box(o(P), (.1, 0, 0), (.28, 1.55, 1.25), .22), box(o(P), (.1, 0, .1), (1, 1., .7), .15), .08), cyl(o(P), (0, 0, -.9), (.5, 0, -.9), .55, .15)), 'gold', BRASS, .08)
    # his keys, hung from a hook at the hip
    hk = seat(trunk, H, -1.42, -.6, .8)
    fig.clay('Hook', lambda P: any_(box(hk(P), (-.1, 0, 0), (.6, 1.3, .8), .3), tor(hk(P), (.9, 0, -.9), (0, 1, 0), .85, .3)), 'gold', BRASS, .09)
    key_ring(fig, 'Keys', Fr(hk.w(1.7, 0, -4.2), R=np.stack([H.d(1, 0, .0), H.d(0, 1, 0), H.d(0, 0, 1)], 1) @ Fr(yaw=.25, pitch=.1).R), 1.02, 5, swing=-.12, fan=.36)
    # the hammer on his shoulder
    f = Fr(hr.o, R=np.stack([unit(np.cross(np.cross(d, C.d(0, -1, .2)), d)), unit(np.cross(d, unit(np.cross(np.cross(d, C.d(0, -1, .2)), d)))), d], 1))
    fig.clay('Handle', lambda P: chain(f(P), [(0, 0, -4.4), (0, 0, 0), (0, 0, 5), (0, 0, 15.6)], (1.25, 1.05, .9, 1.), .5), 'leather', (.55, .4, .22), .12, lambda P, N, K: K * (1 + .12 * np.sin(f(P)[:, 0] * 7 + 1.4 * noise(f(P), 4., 2)))[:, None])

    def iron(P):
        q = f(P) - np.array((0, 0, 16.), F)
        d = box(q, (0, 0, 0), (1.8, 1.6, 1.5), .5)
        d = np.minimum(d, cyl(q, (1.2, 0, 0), (4.4, 0, 0), 1.25, .3))
        d = smin(d, cyl(q, (4., 0, 0), (5.8, 0, 0), 2., .35), .3)
        c = chain(q, [(-1.4, 0, 0), (-4., 0, .1), (-6.6, 0, -1.4)], (1.3, 1., .5), .5)
        return np.minimum(d, cut(smax(c, np.abs(q[:, 1]) - 1.15, .2), slab(q, [(-3.6, -.28), (-3.6, .28), (-9, .6), (-9, -.6)], 6, .05, (0, 1, 2)), .1))
    fig.clay('HammerHead', iron, 'metal', (.35, .37, .42), .12, lit=1.6)
    # the mine, buckled to his back
    b = seat(over, Fr(C.w(0, 0, 7.6), R=C.R @ Fr(yaw=np.pi).R), 0, 0, .3)
    z = Fr(b.o, R=np.stack([b.R[:, 2], b.R[:, 1] * -1, b.R[:, 0]], 1))
    mine = (.42, .46, .28)
    fig.put('Mine', turned([(0, 0), (5.4, 0), (5.8, .4), (5.8, 1.6), (5.2, 2.2), (3.6, 2.4), (3.4, 3.), (2.6, 3.4), (0, 3.4)], z, 40), 'paint', mine)
    fig.put('MineLight', turned([(1., 3.3), (1., 3.7), (.7, 4.1), (0, 4.2)], z, 20), 'glow:7', (1, .16, .1))
    buttons(fig, 'MineBolts', [Fr(z.w(4.7 * np.cos(a), 4.7 * np.sin(a), 2.35), R=np.stack([z.R[:, 2], z.R[:, 0], z.R[:, 1]], 1)) for a in np.arange(8) * np.pi / 4], .5, mix(mine, INK, .5), 'metal')
    h = p.head(22.2)
    head(fig, h, SKIN, brow=.05, mouth='worry', stubble=.7, nose=1.28, jaw=.96, brows=(.3, .22, .16), gaze=(1, -.42, .02), eye=(.35, .25, .14), hair=(.3, .22, .16), ears=1.12, lids=.0)
    beanie(fig, h)


def beanie(fig, h, knit=(.2, .22, .26), roll=(.95, .78, .3), bob=(.85, .25, .2)):
    """A ribbed beanie, its brim rolled in his own yellow, a red bobble on top."""
    def dome(P):
        q = h(P)
        th = np.arctan2(q[:, 1], q[:, 0] + .6)
        d = smin(ell(q, (-.8, 0, 3.6), (6.7, 6.15, 5.3)), ell(q, (-2., 0, 7.2), (4., 3.9, 3.)), 2.)
        return smax(d, 1.6 - q[:, 2], .4) - .13 * np.sin(th * 26) * step(10.5, 7., q[:, 2])

    def brim(P):
        q = h(P)
        th = np.arctan2(q[:, 1], q[:, 0] + .6)
        d = np.hypot((np.hypot((q[:, 0] + .7) / 1.07, q[:, 1]) - 5.95) / .85, (q[:, 2] - 3. - .06 * q[:, 0]) / 1.75) - 1.
        return d * .85 - .13 * np.sin(th * 24)
    fig.clay('Beanie', dome, 'cloth', knit, .12)
    fig.clay('Brim', brim, 'cloth', mix(roll, INK, .1), .11)
    r = np.random.RandomState(3)
    k = unit_rows(r.randn(60, 3)).astype(F)
    c = h.w(-2.6, 0, 11.4)
    fig.clay('Bobble', lambda P: sph(P, c, 1.9) - .28 * (np.max((P - c) @ k.T / np.maximum(norm(P - c), .1)[:, None], 1) - .93) * 9, 'cloth', bob, .11)


CAPNAVY, COATNAVY, CAPSTEEL = (.15, .19, .36), (.19, .25, .46), (.62, .74, .98)


def greatcoat(fig, p, col, trim, gold, wrists, broad, lining, hem, seed, belly=0., wind=0., reach=24., bend=((-.45, -1, -.5), (-.45, 1, -.5)), length=-13.4, flare=1., rows=4, blow=(0, 0), cuffs=None):
    """An officer's long coat: double-breasted, a high stiff collar, deep cuffs, skirts open over the legs. Returns the shirt under it all and the belt's field."""
    H, C = p.hip, p.chest
    sh = shirt(fig, p, col, wrists, broad=broad, seed=seed, name='Coat', cuff=False, belly=belly, reach=reach, bend=bend, tuck=.42, r=(4.1, 3.5, 3.1),
               paint=lambda P, N, K: tint(K, mix(col, WHITE, .16), .35 * np.exp(-((C(P)[:, 2] - 11) / 5.) ** 2) * (C(P)[:, 0] > 0)))
    skirts(fig, Fr(H.w(0, 0, 1.6), R=H.R), col, lining, hem, 0., length, (7.7 * broad, 9.3 * broad), (11.6 * broad * flare, 13.6 * broad * flare), front=.36, wind=wind, seed=seed, gold=gold, name='Skirt', blow=blow)

    def flap(P):                                               # the front's overlap, its edge a seam down one side
        q = C(P)
        return smax(sh.body(P) - .42, np.maximum(np.maximum(np.abs(q[:, 1]) - np.interp(q[:, 2], [0, 8, 15], [3.9, 4.9, 6.2]), q[:, 2] - 15.8), -q[:, 0]), .3)
    fig.clay('Front', flap, 'cloth', col, .16)
    ff = lambda P: np.minimum(flap(P), sh.body(P))
    edge = cast(ff, [C.w(26, -np.interp(z, [0, 8, 15], [3.7, 4.7, 6.]), z) for z in np.linspace(15.2, 0, 8)], C.d(-1, 0, 0))
    fig.strap('FrontPiping', ff, edge, .2, 'gold', gold, .22, n=50)
    bt = []
    for z in np.linspace(12.6, 2.2, rows):
        for s in (-1, 1):
            bt.append(seat(ff, C, s * np.interp(z, [0, 8, 14], [.3, .33, .5]), z, .1, True))
    buttons(fig, 'Buttons', bt, .92, gold)

    def neck(P):                                                # a stand-up collar, open a finger at the throat
        q = C(P)
        d = np.abs(loft(q, [(13.6, -.2, 0, 6. * broad ** .5, 6.8 * broad ** .5), (16.2, -.1, 0, 5.1, 5.7), (19.4, .1, 0, 5.5, 5.9)], .4)) - .42
        d = smax(d, np.maximum(14.2 - q[:, 2], q[:, 2] - 19.6 + .16 * q[:, 0] + .05 * np.maximum(q[:, 0], 0) ** 2), .3)
        return smax(d, .35 + .22 * np.maximum(q[:, 2] - 16.4, 0) - np.abs(q[:, 1]) - 20 * (q[:, 0] < 0), .2)
    fig.clay('Collar', neck, 'cloth', trim, .13, lambda P, N, K: tint(K, gold, .95 * step(.62, .5, np.abs(C(P)[:, 2] - 19.3 + .16 * C(P)[:, 0] + .05 * np.maximum(C(P)[:, 0], 0) ** 2))))
    for s in (-1, 1):                                          # its tabs
        badge(fig, 'Tab' + 'LR'[s > 0], seat(neck, C, s * .62, 16.4, .05, True), .95, gold, kind='star')
    for i, A in enumerate(sh.arms):                            # the cuffs: turned back, edged, buttoned
        u = unit(A.c - A.b)
        f = aim(A.c, u, -A.inn)

        def cf(P, f=f):
            q = f(P)
            d = np.abs(loft(q, [(-6., 0, 0, 3.7 * broad, 3.7 * broad), (-5.4, 0, 0, 3.95 * broad, 3.95 * broad), (.6, 0, 0, 3.35 * broad, 3.35 * broad)], .4)) - .4
            return smin(d, smax(np.abs(np.hypot(q[:, 0], q[:, 1]) - 3.85 * broad + .1 * (q[:, 2] + 5.)) - .3, np.abs(q[:, 2] + 5.6) - .5, .2), .2)
        fig.clay('Cuff' + 'LR'[i], cf, 'cloth', cuffs or trim, .14, lambda P, N, K, f=f: tint(K, gold, .95 * (step(.42, .3, np.abs(f(P)[:, 2] + 5.3)))))
    g = belt(fig, p, lambda P: any_(sh.torso(P), sh.body(P)) - .3, z=.9, w=1.7, off=.75, buckle=gold, big=1.25)
    return sh, ff, g


@figure('RiotCaptain', (.5, .66, 1.), 1.45, yaw=-.5, pitch=.16)
def captain(fig):
    """The Riot Captain: heavy, navy and gold, a long coat and fringed epaulettes, behind a curved tower shield; his baton raised, a shotgun on his back."""
    B = 1.16
    p = Pose(19.2, ((-3., -8.4, -.4), (4.5, 8.6, .35)), lean=.05, twist=.04, look=(-.12, .07, .03))
    H, C = p.hip, p.chest
    for i in (0, 1):
        boot(fig, 'Boot' + 'LR'[i], p.feet[i], (-1, 1)[i], k=1.12, top=11.5)
    trousers(fig, p, mix(COATNAVY, INK, .45), (5.2, 4.5, 3.8), gap=5., hem=9.2, seed=101, stripe=GOLD, end=.45)
    d = unit((.22, -.42, .88))
    hl = aim(C.w(12.5, -19.5, 9.5), d, (1, .1, -.2))
    mid, R = .93, 33.5
    grip = V(np.cos(mid) * (R - 6.5), np.sin(mid) * (R - 6.5), 26.)
    hr = aim(grip, (0, 0, 1), (np.cos(mid), np.sin(mid), 0))
    wl = hand(fig, 'HandL', hl, -1, GLOVE, 'leather', g=1.2, k=1.16)
    wr = hand(fig, 'HandR', hr, 1, GLOVE, 'leather', g=.95, k=1.16)
    sh, ff, g = greatcoat(fig, p, COATNAVY, mix(COATNAVY, INK, .35), GOLD, (wl, wr), B, (.32, .42, .72), mix(COATNAVY, INK, .45), 102, belly=.6, reach=25.5, wind=.12)
    for s in (-1, 1):
        epaulette(fig, 'Epaulette' + 'LR'[s > 0], sh.body, C, s, B, GOLD, COATNAVY, 1.1)
    badge(fig, 'Badge', seat(ff, C, .72, 11., .1, True), 1.7, GOLD, kind='star')
    # a whistle on its cord
    w = cast(ff, [C.w(26, y, z) for y, z in ((-5.4, 13.6), (-4.4, 10.6), (-5.6, 8.))], C.d(-1, 0, 0)) + C.d(.4, 0, 0)
    fig.put('WhistleCord', tube(np.concatenate([[C.w(5., -4.2, 17.)], w]), .3, 40, 8), 'cloth', (.85, .88, .95))
    wf = on(ff, w[-1] - C.d(0, 0, .8), out=.9)
    fig.clay('Whistle', lambda P: cut(any_(cyl(wf(P), (0, -.8, 0), (0, .8, 0), 1.25, .3), box(wf(P), (0, 0, 1.6), (.5, .7, 1.4), .2)), cyl(wf(P), (-3, 0, .4), (3, 0, .4), .4, .1), .08), 'metal', (.86, .9, .98), .09)
    pouch(fig, 'PouchA', g, H, -.85, .5, INK, 1.7, 2.3, stud=GOLD)
    pouch(fig, 'PouchB', g, H, -1.35, .5, INK, 1.7, 2.3, stud=GOLD)
    # the shotgun across his back
    bk = seat(sh.body, Fr(C.w(0, 0, 9.), R=C.R @ Fr(yaw=np.pi).R), 0, 0, 2.6)
    x = unit(bk.R[:, 1] * .62 + bk.R[:, 2] * .8)
    shotgun(fig, Fr(bk.w(0, -5., -7.), R=np.stack([x, bk.R[:, 0], np.cross(x, bk.R[:, 0])], 1)), 28., double=True)
    h = p.head(23.6, 1.04)
    head(fig, h, SKIN, brow=.75, mouth='scowl', jaw=1.24, hair=(.84, .85, .88), brows=(.7, .71, .75), stubble=.35, eye=(.25, .4, .6), scar=True, lids=.3, neck=1.05, moustache=((.88, .89, .92), 'walrus'))
    cap_(fig, h, CAPNAVY, GOLD, GOLD, crest='star', bandmat='gold', strapcol=GOLD, tall=1.12, k=1.04, piping=GOLD)
    baton(fig, aim(hl.o, np.cross(d, (.2, -.2, 1)), d), 27., STICK, 1.12, turn=1.)
    tower(fig, mid, R, 1.15 * 1.6, grip)


def tower(fig, mid, R, sweep, grip, lo=3.6, hi=43.6):
    """The Riot Captain's tower shield: a curved plate with rolled rims, a barred window, RIOT in white and two gold stripes of rank."""
    half, hh, zc = sweep * R / 2, (hi - lo) / 2, (lo + hi) / 2
    out = [(-half + 4, -hh), (half - 4, -hh), (half, -hh + 4), (half, hh - 6), (half * .72, hh - 1.4), (0, hh + 1.2), (-half * .72, hh - 1.4), (-half, hh - 6), (-half, -hh + 4)]
    win = [(-10.6, 6.6), (10.6, 6.6), (11.8, 7.8), (11.8, 12.4), (10.6, 13.6), (-10.6, 13.6), (-11.8, 12.4), (-11.8, 7.8)]
    rim_c, steel = (.3, .38, .58), CAPSTEEL

    def B(P):
        r = np.hypot(P[:, 0], P[:, 1])
        a = np.mod(np.arctan2(P[:, 1], P[:, 0]) - mid + np.pi, 2 * np.pi) - np.pi
        return np.stack([r - R, a * R, P[:, 2] - zc], 1)
    at = lambda y, z, o=0.: V(np.cos(mid + y / R) * (R + o), np.sin(mid + y / R) * (R + o), zc + z)
    fr = lambda y, z, o=0.: Fr(at(y, z, o), yaw=mid + y / R)
    rs = np.random.RandomState(12)
    dents = [(rs.uniform(-.8, .8) * half, rs.uniform(-.8, .1) * hh, rs.uniform(1.5, 2.6)) for _ in range(6)]
    marks = [(rs.uniform(-.85, .85) * half, rs.uniform(-.85, .1) * hh, rs.uniform(-.9, .9), rs.uniform(3, 7)) for _ in range(10)]

    def plate(P):
        q = B(P)
        d2 = poly(q[:, 1:], out)
        d = smax(np.abs(q[:, 0]) - .95, d2, .4)
        w = poly(q[:, 1:], win)
        d = smin(d, np.sqrt((w - .9) ** 2 + (q[:, 0] - .9) ** 2) - .95, .4)
        d = cut(d, smax(w, -q[:, 0] - 6, .1), .2)
        rib = smax(np.abs(np.abs(q[:, 1]) - half * .7) - 1.1, np.maximum(np.abs(q[:, 2] + 1) - hh * .7, np.abs(q[:, 0] - .9) - .5), .4)
        d = smin(d, rib, .5)
        for y, z, k in dents:
            d = d + .3 * np.exp(-((q[:, 1] - y) ** 2 + (q[:, 2] - z) ** 2) / k ** 2) * (q[:, 0] > 0)
        return d

    def paint(P, N, C):
        q = B(P)
        g = 0
        for y, z, a, L in marks:
            u, v = (q[:, 1] - y) * np.cos(a) + (q[:, 2] - z) * np.sin(a), -(q[:, 1] - y) * np.sin(a) + (q[:, 2] - z) * np.cos(a)
            g = np.maximum(g, np.exp(-(v / .13) ** 2) * (np.abs(u) < L / 2))
        C = tint(C, mix(steel, INK, .5), .65 * g * (q[:, 0] > .3))
        return tint(C, mix(steel, (.3, .3, .38), .6), .3 * step(-hh * .5, -hh, q[:, 2]))
    fig.clay('Shield', plate, 'steel', steel, .2, paint, lit=1.3)
    fig.text('Stencil', 'RIOT', lambda P: B(P)[:, 0] - .95, fr(0, 1.3), 7., 'paint', (.92, .95, 1.), .06, STENCIL, 1.15)
    fig.clay('ShieldRim', lambda P: np.hypot(np.minimum(np.abs(poly(B(P)[:, 1:], out) + .4), 9), B(P)[:, 0]) - 1.6, 'steel', rim_c, .16, lit=1.2)
    for k, z in enumerate((-10.2, -5.2)):
        fig.clay(f'Rank{k}', lambda P, z=z: smax(smax(np.abs(B(P)[:, 0] - 1.) - .42, np.abs(B(P)[:, 2] - z - 1.6 * np.cos(np.minimum(np.abs(B(P)[:, 1]) / half, 1) * np.pi / 2) + 1.) - 1.2, .15), np.abs(B(P)[:, 1]) - half + 1.6, .15), 'gold', GOLD, .15)
    fig.clay('ShieldGlass', lambda P: smax(np.abs(B(P)[:, 0]) - .4, poly(B(P)[:, 1:], win) - .3, .1), 'glass:.35', (.16, .27, .5), .16, lambda P, N, C: glint(B(P), C, ((5., 1.6), (1.6, .6))))
    fig.clay('ShieldBars', lambda P: any_(*[smax(np.hypot(B(P)[:, 0] - 1.1, B(P)[:, 1] - y) - .55, np.abs(B(P)[:, 2] - 10.1) - 3.9, .2) for y in (-7.4, -2.5, 2.5, 7.4)]), 'steel', rim_c, .12)
    rv = [(y, z) for y in np.linspace(-half + 3.4, half - 3.4, 11) for z in (-hh + 3.2, hh - 5.)] + [(s * (half - 3.4), z) for s in (-1, 1) for z in (-9.6, -3., 3.6, 9.)]
    buttons(fig, 'Rivets', [fr(y, z, 1.) for y, z in rv], .62, mix(steel, WHITE, .2), 'metal')
    o = unit(V(np.cos(mid), np.sin(mid), 0)) * 6.
    fig.clay('ShieldGrip', lambda P: any_(cyl(P, grip - V(0, 0, 4.), grip + V(0, 0, 4.), .95, .2), cap(P, grip + V(0, 0, 3.8), grip + o + V(0, 0, 4.6), .8), cap(P, grip - V(0, 0, 3.8), grip + o - V(0, 0, 4.6), .8)), 'rubber', INK, .13)


WCOAT, CRIMSON, WGOLD, WGLOVE = (.12, .17, .29), (.72, .16, .27), (.94, .72, .29), (.07, .08, .1)


@figure('Warden', (1., .25, .5), 1.8, yaw=-.36, pitch=.07)
def warden(fig):
    """The Warden: a navy greatcoat trimmed in crimson and gold, sash, medals, fringed epaulettes; his baton's tip lit amber in one hand, every key in the prison in the other."""
    B = 1.24
    p = Pose(20.4, ((-3.4, -8.4, -.35), (5., 8.6, .3)), lean=-.02, twist=.1, look=(-.1, .1, .03))
    C = p.chest
    for i in (0, 1):
        boot(fig, 'Boot' + 'LR'[i], p.feet[i], (-1, 1)[i], k=1.12, top=12.5, laces=False, mat='polish')
    trousers(fig, p, mix(WCOAT, INK, .5), (5.2, 4.4, 3.7), gap=5., hem=10.4, seed=111, stripe=CRIMSON, end=.4)
    d = unit((.5, .34, .8))
    hr = aim(C.w(13., 19.5, 4.5), d, (1, -.2, -.5))
    hl = aim(C.w(14.5, -18.5, 14.5), (.25, .85, .35), (.75, .1, .55))
    wr = hand(fig, 'HandR', hr, 1, WGLOVE, 'leather', g=1.2, k=1.2)
    wl = hand(fig, 'HandL', hl, -1, WGLOVE, 'leather', g=.7, k=1.2)
    sh, ff, g = greatcoat(fig, p, WCOAT, CRIMSON, WGOLD, (wl, wr), B, mix(CRIMSON, INK, .25), CRIMSON, 112, reach=26.5, wind=.5, length=-15., flare=1.06, blow=(0, 2.4), belly=.2)
    both = lambda P: smin(ff(P), sh.body(P), 1.4)
    # the sash, shoulder to hip, front and back
    top = cast(both, [C.w(0, -7., 40)], C.d(0, 0, -1))
    line = np.concatenate([cast(both, [C.w(-30, y, z) for y, z in ((6.4, 1.6), (-1., 8.5), (-5.8, 14.6))], C.d(1, 0, 0)), top, cast(both, [C.w(30, y, z) for y, z in ((-6.6, 14.8), (-3.4, 10.8), (.8, 6.8), (5.4, 2.4), (7.2, .9))], C.d(-1, 0, 0))])
    fig.strap('Sash', both, line, 1.9, 'cloth', CRIMSON, .36, n=120)
    on_sash = lambda P: both(P) - .3
    for k in (-1, 1):
        t = np.gradient(line, axis=0)
        n = np.array([on(both, q).R[:, 0] for q in line])
        side = unit_rows(np.cross(n, t))
        fig.strap('SashEdge' + 'LR'[k > 0], on_sash, line + side * k * 1.72, .22, 'gold', WGOLD, .16, n=120)
    for s in (-1, 1):
        epaulette(fig, 'Epaulette' + 'LR'[s > 0], sh.body, C, s, B, WGOLD, CRIMSON, 1.24, fringe=22)
    # his medals: ribbons over a star, a disc, a cross
    for k, (y, rib, kind) in enumerate(((5.2, CRIMSON, 'star'), (7.5, (.2, .35, .7), 'crest'), (9.6, (.85, .85, .8), 'star'))):
        o = seat(both, Fr(C.w(0, y, 0), R=C.R), 0., 12.4, .12, True)
        fig.clay(f'Ribbon{k}', lambda P, o=o: slab(o(P), [(-.95, .9), (.95, .9), (.95, -.9), (0, -1.5), (-.95, -.9)], .2, .08, (1, 2, 0)), 'cloth', rib, .08, lambda P, N, K, o=o: tint(K, WHITE, .85 * (np.abs(np.abs(o(P)[:, 1]) - .5) < .13)))
        badge(fig, f'Medal{k}', Fr(o.w(.25, 0, -2.3), R=o.R), 1.05, WGOLD if k < 2 else (.86, .9, .96), 'gold' if k < 2 else 'metal', kind)
    # an aiguillette looped under the epaulette
    for k, L in enumerate((3.4, 5.2)):
        c = cast(both, [C.w(30, 9.4 - .6 * k, 15.4), C.w(30, 9.8 + .3 * k, 15. - L), C.w(30, 6.6, 14.8 - L * 1.05), C.w(30, 3.2, 14.6)], C.d(-1, 0, 0)) + C.d(.35, 0, 0)
        fig.put(f'Braid{k}', tube(c, lambda t: .34 + .07 * np.sin(t * 110), 110, 8), 'gold', WGOLD)
    # his key ring, held up
    key_ring(fig, 'Keys', Fr(hl.o - V(0, 0, 4.9), R=np.stack([unit(V(.55, .8, 0)), unit(V(-.8, .55, 0)), V(0, 0, 1)], 1) @ Fr(yaw=.9).R), 1.42, 6, swing=.05, fan=.34)
    h = p.head(24.4, 1.06)
    grey = (.66, .67, .7)
    head(fig, h, mix(SKIN, WHITE, .06), brow=.7, mouth='scowl', jaw=1.16, nose=1.14, hair=grey, brows=(.5, .5, .53), eye=(.45, .5, .56), scar=True, lids=.55, moustache=(grey, 'walrus'), neck=1.1)
    cap_(fig, h, (.11, .15, .25), CRIMSON, WGOLD, peak=(.04, .05, .09), crest='diamond', strapcol=WGOLD, tall=1.14, k=1.08, piping=WGOLD, gem=(1., .3, .42))
    baton(fig, aim(hr.o, np.cross(d, (0, .3, 1)), d), 25., (.17, .19, .27), 1.2, tip=(1., .56, .13), side=False)


# where each stands in the picture of them all: right, back (metres), turned
PLACES = {
    'Warden': (.2, 4.7, 0.), 'RiotCaptain': (5.2, 5.2, .16), 'ThugCharging': (-4.9, 5., .12),
    'Turnkey': (-6.4, 1.9, .24), 'BottleRioter': (-3.9, 1.9, .16), 'Thug': (-1.5, 1.7, .08), 'Sergeant': (2.5, 1.9, -.06), 'SecurityGuard': (4.6, 2., -.14), 'RiotShield': (7.8, 1.6, -.42),
    'BallAndChain': (-7.4, -1.2, .24), 'Shiv': (-4.9, -1.2, .14), 'Rioter': (-2.7, -1.4, .1), 'TwinShanks': (-.1, -1.5, .06), 'TaserGuard': (1.7, -1.4, -.1), 'Guard': (3.7, -1.2, -.12), 'GasGrenadier': (5.9, -1.1, -.2),
}

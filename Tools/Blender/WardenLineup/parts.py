"""What the figures share: heads, hands, boots, legs, the officers' uniform, belt and peaked cap. Sizes and colours are the game's
(SculptedPrison.cs, SculptedRulers.cs and the looks they come from)."""
import numpy as np
from clay import *

INK, GUN, STEEL, LEATHER = (.12, .12, .15), (.2, .22, .28), (.62, .66, .74), (.34, .22, .14)
SKIN, CON_SKIN, GLOVE = (.9, .72, .56), (.93, .74, .58), (.12, .13, .17)
SLACKS, GOLD, WHITE, SOLE = (.16, .19, .28), (1., .82, .36), (.96, .95, .9), (.085, .085, .1)


def mix(a, b, t):
    return tuple(np.asarray(a, F) * (1 - t) + np.asarray(b, F) * t)


def tint(C, c, k):
    """Colour c laid over C as strongly as k (N,)."""
    return C + (np.asarray(c, F)[None] - C) * np.clip(k, 0, 1)[:, None]


def creases(P, fr, rid, fade=3.):
    """Folds round a body: rows of (height, lean, side, depth, width, how one-sided) in fr."""
    q = fr(P)
    th = np.arctan2(q[:, 1], q[:, 0])
    h = np.zeros(len(P), F)
    for z, tilt, t0, amp, w, pw in rid:
        c = np.cos(th - t0)
        h += amp * np.exp(-((q[:, 2] - z - tilt * c) / w) ** 2) * np.power(.5 + .5 * c, pw)
    return h


def seat(f, fr, th, z, out=0., flat=False):
    """Where f is met coming in toward fr's axis at angle th, height z: a frame there, its x looking out (flat: square to the surface)."""
    d = fr.d(np.cos(th), np.sin(th), 0)
    p = cast(f, fr.w(0, 0, z) + d * 30, -d, far=48)[0]
    x = d
    if flat:
        p, N = settle(f, p[None], 3)
        p, x = p[0], N[0]
    y = unit(np.cross(fr.R[:, 2], x))
    return Fr(p + x * out, R=np.stack([x, y, np.cross(x, y)], 1))


def on(f, p, up=(0, 0, 1), out=0.):
    """A frame on f's surface nearest p, its x square to it."""
    q, N = settle(f, np.asarray(p, F)[None], 12)
    x = N[0]
    y = unit(np.cross(up, x))
    return Fr(q[0] + x * out, R=np.stack([x, y, np.cross(x, y)], 1))


# ---------------------------------------------------------------- heads

def slot(q, h, wide, deep):
    """An open mouth: a lens-shaped slot, `h` half its height, cut in as far as `deep` from the teeth's middle."""
    a, r = np.arctan2(q[:, 1], q[:, 0] - 1.6), np.hypot(q[:, 0] - 1.6, q[:, 1])
    k = np.sqrt(np.clip(1 - (a / wide) ** 2, 0, 1))
    return np.maximum(smax(np.abs(q[:, 2] + 3.95 - .25 * (a / wide) ** 2) - h * k, (np.abs(a) - wide) * 3.4, .1), deep - r)


def head(fig, fr, skin, jaw=1., neck=1., nose=1., brow=.0, mouth='scowl', stubble=.0, hair=None, brows=(.2, .13, .09), eye=(.32, .22, .14),
         moustache=None, gaze=(1, 0, -.06), scalp=0., scar=False, lids=.35, ears=1., tan=0., bruise=False, h=.12):
    """A stylised head in fr (its middle at the ears; about 6.2 to the brow). brow: how hard it frowns. Returns its field."""
    tilt = .16 + .5 * brow

    def face(P):
        q = fr(P)
        Q = np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1)
        d = ell(Q, (-.5, 0, 1.5), (6., 5.45, 5.6))
        d = smin(d, ell(Q, (1.3, 0, -2.4), (4.4, 4.35 * jaw, 4.3)), 2.2)
        d = smin(d, ell(Q, (2.7, 2.1 * jaw, -4.5), (2., 1.7 * jaw, 1.5)), 1.7)
        d = smin(d, ell(Q, (4.4, 0, -5.4), (1.6, 1.9 * jaw, 1.4)), 1.1)
        d = smin(d, ell(Q, (3.4, 3.1, -1.3), (2.05, 1.7, 1.45)), 1.4)
        d = smin(d, cap(Q, (5.2, .4, 1.75 - .25 * brow), (4.1, 3.5, 2.5 + .3 * brow), 1., .85), .8)
        d = cut(d, ell(Q, (6.1, 2.15, .3), (1.5, 1.6, 1.05)), .7)
        # the lids, the upper drawn down toward the nose when it scowls
        d = smin(d, sph(Q, (4.3, 2.1, .3), 1.62), .25)
        d = cut(d, ell(Q, (6., 2.1, .2 - .16 * lids), (1.5, 1.2, .62 - .24 * lids), Fr(roll=-tilt)), .14)
        n = nose
        d = smin(d, cap(Q, (5.3, 0, 1.4), (6.3 + .7 * n, 0, -1.25), .72, .98 * n), .75)
        d = smin(d, ell(Q, (6.25 + .85 * n, 0, -1.5), (1.2 * n, 1.2 * n, 1.02 * n)), .5)
        d = smin(d, ell(Q, (6.1, 1.02 * n, -1.75), (1., .72, .68)), .35)
        d = cut(d, ell(Q, (6.75, .55 * n, -2.5), (.5, .32, .3)), .15)
        d = d + .22 * np.exp(-((Q[:, 1] - 1.9 - .35 * (-1.4 - Q[:, 2])) / .35) ** 2) * step(-3.8, -2.6, Q[:, 2]) * step(-.8, -1.8, Q[:, 2]) * step(2, 4, Q[:, 0])  # the line beside the nose
        if mouth == 'scowl':
            d = smin(d, ell(Q, (5.35, 0, -4.35), (.75, 1.35, .5)), .4)
            d = cut(d, chain(Q, [(6.1, 0, -3.62), (5.7, 1.2, -3.72), (4.7, 2.2, -4.15)], (.2, .19, .12), .1), .22)
        elif mouth == 'shout':
            d = smin(d, ell(Q, (4.4, 0, -4.1), (1.75, 2.75, 2.5)), .9)
            d = cut(d, slot(Q, 1.55, .62, 2.), .3)
        elif mouth == 'grit':
            d = smin(d, ell(Q, (4.4, 0, -3.9), (1.6, 2.7, 1.6)), .7)
            d = cut(d, slot(Q, .78, .64, 3.), .2)
        elif mouth == 'smirk':
            d = cut(d, chain(q, [(5.2, -1.6, -3.9), (6., 0, -3.75), (5., 2., -3.2)], (.14, .19, .13), .1), .22)
        elif mouth == 'worry':
            d = smin(d, ell(Q, (5.3, 0, -4.4), (.7, 1.1, .5)), .4)
            d = cut(d, ell(Q, (6., 0, -3.75), (1., 1.2, .36)), .18)
        e = ell(Q, (-.6, 5.7, -.3), (1.7 * ears, .8, 2.25 * ears), Fr(yaw=-.35, pitch=-.15))
        e = cut(e, ell(Q, (-.1, 6.5, -.2), (1.05 * ears, .75, 1.5 * ears), Fr(yaw=-.35, pitch=-.15)), .3)
        d = smin(d, e, .45)
        d = smin(d, cap(Q, (-1.3, 0, -4), (-2., 0, -10.5), 3.5 * neck, 3.9 * neck), 1.6)
        if neck > 1.1:
            d = smin(d, cap(Q, (-2.2, 1.5, -4), (-4.6, 5.6 * neck, -10.6), 1.6 * neck, 1.7 * neck), 2.)
        if scar:
            d = cut(d, chain(q, [(5.2, 3.6, 4.2), (6., 2.9, 1.6), (4.9, 3.5, -1.2), (4.5, 3.4, -3)], (.12, .16, .16, .08), .1), .2)
        return d

    dark = mix(skin, (.45, .2, .16), .55)

    def paint(P, N, C):
        q = fr(P)
        y = np.abs(q[:, 1])
        C = tint(C, mix(skin, (.86, .36, .28), .8), .42 * np.exp(-((q[:, 0] - 7.2) ** 2 + y ** 2 + (q[:, 2] + 1.4) ** 2) / 2.6))
        C = tint(C, mix(skin, (.88, .4, .3), .7), .3 * np.exp(-((y - 3.4) ** 2 + (q[:, 2] + 1.6) ** 2) / 2.4) * (q[:, 0] > 1))
        C = tint(C, mix(skin, (.88, .4, .3), .7), .4 * step(5., 5.9, y) * step(-4.4, -3., q[:, 2]))
        C = tint(C, dark, .45 * np.exp(-(((y - 2.1) / 1.5) ** 2 + ((q[:, 2] - .2) / 1.) ** 2) * 1.2) * (q[:, 0] > 3))
        if tan:
            C = tint(C, mix(skin, (.6, .35, .2), .6), np.full(len(P), tan))
        if stubble:
            m = step(-1.6, -3., q[:, 2] - .22 * np.maximum(0, 3.4 - q[:, 0])) * step(-9, -6.6, q[:, 2]) * step(-1.6, .6, q[:, 0] + .1 * q[:, 2])
            m = m * (1 - .9 * np.exp(-((y / 1.7) ** 2 + ((q[:, 2] + 3.85) / .75) ** 2)))
            C = tint(C, (.27, .22, .22), stubble * m * (.85 + .15 * noise(q, .5, 3)))
        if scalp:
            line = 3.2 + .16 * (q[:, 0] - 3) - .75 * step(3.4, 5., y) * (q[:, 0] > 0)
            m = step(0, .7, q[:, 2] - np.where(q[:, 0] > 0, line, np.maximum(-3.4, line + 1.15 * q[:, 0]))) * step(5.75, 5.3, np.abs(q[:, 1]))
            C = tint(C, (.3, .25, .25), scalp * m * (.9 + .1 * noise(q, .45, 5)))
        if mouth in ('scowl', 'smirk', 'worry'):
            C = tint(C, mix(skin, (.7, .3, .28), .75), .6 * np.exp(-((y / 1.7) ** 4 + ((q[:, 2] + 4.15) / .42) ** 2)) * (q[:, 0] > 4))
        if mouth in ('shout', 'grit'):
            Q = np.stack([q[:, 0], y, q[:, 2]], 1)
            m = slot(Q, 1.55 if mouth == 'shout' else .78, .62, 0.)
            r = np.hypot(q[:, 0] - 1.6, y)
            C = tint(C, (.2, .04, .05), step(.02, -.12, m) * step(3.75, 3.4, r))
            C = tint(C, mix(skin, (.72, .3, .28), .7), .65 * np.exp(-((m - .12) / .2) ** 2) * (q[:, 0] > 3))
        if scar:
            C = tint(C, (.86, .5, .46), .7 * np.exp(-(chain(q, [(5.2, 3.6, 4.2), (6., 2.9, 1.6), (4.9, 3.5, -1.2), (4.5, 3.4, -3)], (.1, .1, .1, .1)) / .3) ** 2))
        if bruise:
            C = tint(C, (.42, .25, .42), .55 * np.exp(-(((q[:, 1] + 2.9) / 1.5) ** 2 + ((q[:, 2] + 1.) / 1.) ** 2)) * (q[:, 0] > 2))
        return C

    fig.clay('Head', face, 'skin', skin, h, paint, lit=.4)
    # the eyes
    for s in (-1, 1):
        c = fr.w(4.3, s * 2.1, .3)
        g = unit(fr.d(gaze[0], gaze[1] - s * .06, gaze[2]))

        def eyes(P, N, C, c=c, g=g):
            k = np.degrees(np.arccos(np.clip(((P - c) / np.maximum(norm(P - c), 1e-6)[:, None]) @ g, -1, 1)))
            C = tint(C, eye, step(27, 25, k))
            C = tint(C, (.02, .02, .03), step(15, 13.5, k) + .8 * step(3.5, 0, np.abs(k - 26)))
            return C
        fig.clay('Eye' + 'LR'[s > 0], lambda P, c=c: sph(P, c, 1.44 * fr.s), 'eye', (.95, .94, .9), .09, eyes, cav=0, lit=0)
    if brows is not None:
        def hairy(P):
            q = fr(P)
            Q = np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1)
            d = chain(Q, [(6.05, .85, 1.85 - .75 * brow), (5.75, 2.2, 2.5 - .1 * brow), (4.3, 3.9, 2.75 + .5 * brow)], (.54, .62, .36), .4)
            return d + .05 * np.sin(Q[:, 1] * 5.5 - Q[:, 2] * 8.5)
        fig.clay('Brows', hairy, 'cloth', brows, .1)
    if moustache is not None:
        col, kind = moustache

        def tash(P):
            q = fr(P)
            Q = np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1)
            if kind == 'walrus':
                d = chain(Q, [(6.6, .3, -2.85), (6.3, 1.4, -3.2), (5., 2.7, -4.3), (4.2, 3., -5.7)], (.75, .95, .75, .28), .5)
            else:
                d = chain(Q, [(6.75, .3, -2.75), (6.3, 1.4, -3.0), (5.3, 2.6, -3.5)], (.62, .74, .22), .5)
            return d + .06 * np.sin(Q[:, 1] * 8.5 + Q[:, 2] * 2.6)
        fig.clay('Moustache', tash, 'cloth', col, .1)
    if hair is not None:
        fig.clay('Hair', lambda P: hairline(P, fr, face), 'cloth', hair, .14, lambda P, N, C: C * (1 + .12 * np.sin(fr(P)[:, 1:2] * 6 + fr(P)[:, 2:] * 2)))
    if mouth in ('shout', 'grit'):
        up = mouth == 'shout'

        def teeth(P):
            q = fr(P)
            d = None
            for k in range(-4, 4):
                a = (k + .5) * .165
                fade = np.sqrt(1 - (a / .8) ** 2)
                for top in (1, 0):
                    z = -3.95 + (1 if top else -1) * ((1.12 if up else .36) * fade) + .2 * (a / .62) ** 2
                    c = box(q, (1.6 + 3.3 * np.cos(a), 3.3 * np.sin(a), z), (.3, .265, .42 if up else .33), .13, Fr(yaw=a))
                    d = c if d is None else np.minimum(d, c)
            return d
        fig.clay('Teeth', teeth, 'eye', (.93, .9, .8), .08, cav=.5)
        if mouth == 'shout':
            fig.clay('Tongue', lambda P: ell(fr(P), (3.6, 0, -4.7), (1.5, 1.3, .45)), 'skin', (.72, .28, .28), .12)
    return face


def hairline(P, fr, face):
    """Short hair at the sides and back, under a cap."""
    q = fr(P)
    d = face(P) - .32 + .06 * np.sin(q[:, 1] * 8 + q[:, 2] * 3)
    d = smax(d, q[:, 0] - 1.2 + .25 * np.maximum(0, -q[:, 2]) * (np.abs(q[:, 1]) > 3), .3)
    d = smax(d, -3.9 - q[:, 2], .3)
    d = smax(d, q[:, 2] - 4.5, .3)
    return cut(d, ell(np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1), (-.4, 6., -.6), (2.1, 1.6, 2.5)), .2)


# ---------------------------------------------------------------- hands

def fist(q, s, g=.45, trigger=False, thumb=True):
    """A hand closed on a bar of radius g along z (thumb side up), the fingers going round it from the back of the hand (+y for s = 1) over the
    front (x) to the palm; its wrist at (-4.4, s * (g + .8), 0)."""
    Q = q * np.array((1, s, 1), F)
    n = g + 1.15
    d = box(Q, (-1., n + .05, -.05), (2.5, 1.15, 2.7), 1.)
    d = smin(d, ell(Q, (-2.6, g + .5, -.9), (1.7, 1.2, 1.7)), .8)
    d = smin(d, cap(Q, (-2.6, n, 0), (-5.6, n - .3, 0), 1.75, 1.85), 1.2)
    fs = None
    for i, (z, r) in enumerate(((2.12, .8), (.72, .84), (-.7, .82), (-2.05, .7))):
        R = g + r * 1.08
        ph = np.radians([38, 96, 170, 232])
        p = [(R * 1.12 * np.sin(a), R * 1.12 * np.cos(a), z * (1 - .05 * j)) for j, a in enumerate(ph)]
        if trigger and i == 0:
            p = [(R * np.sin(.6), R * np.cos(.6), z + .1), (R + 1.3, .9, z + .55), (R + 2.4, -.1, z + .35), (R + 2.9, -.5, z)]
        c = chain(Q, p, (r * 1.12, r * 1.02, r * .95, r * .86), .3)
        c = smin(c, sph(Q, p[0], r * 1.18), .25)
        fs = c if fs is None else smin(fs, c, .1)
    d = smin(d, fs, .38)
    if thumb:
        t = chain(Q, [(-2.6, .7, 1.7), (-1.5, -.7 - g, 2.6), (.9, -1.5 - g, 2.2)], (1.05, .95, .82), .4)
        d = smin(d, t, .3)
    return d


def hand(fig, name, fr, s, col, mat='skin', g=.45, k=1., trigger=False, cuff=None, h=.12, nails=True):
    """A closed hand in fr (its z the bar it holds). Returns where its wrist is."""
    f = lambda P: fist(fr(P) / k, s, g / k, trigger) * k

    def paint(P, N, C):
        q = fr(P) / k * np.array((1, s, 1), F)
        if mat == 'skin':
            C = tint(C, mix(col, (.88, .4, .32), .6), .4 * np.exp(-((q[:, 0] - 1.) ** 2 + (q[:, 1] - 2) ** 2) / 1.6))
        else:
            C = tint(C, mix(col, (.4, .42, .5), .5), .5 * np.exp(-(np.abs(q[:, 1] - g - 2.2) / .25) ** 2) * (np.abs(q[:, 0] + 1) < 1.6) * (np.abs(np.mod(q[:, 2] + 3.5, 1.4) - .7) < .12))
        return C
    fig.clay(name, f, mat, col, h * max(1, k * .8), paint, lit=.5)
    if cuff is not None:
        a, b = fr.w(np.array((-4.2, s * (g / k + .9), 0)) * k), fr.w(np.array((-6.3, s * (g / k + .8), 0)) * k)
        fig.clay(name + 'Cuff', lambda P: any_(cyl(P, a, b, 2.45 * k, .5), tor(P, a, b - a, 2.25 * k, .38 * k)), mat, cuff, .14)
    return fr.w(np.array((-5., s * (g / k + .85), 0)) * k)


# ---------------------------------------------------------------- boots and legs

FOOT = [(-3.5, 0), (-3.3, -1.7), (-2., -2.35), (0, -2.2), (2, -2.35), (4.4, -2.85), (6.6, -2.5), (7.8, -1.1), (8.0, .3), (7.3, 1.9), (5.6, 2.7), (3., 2.5), (1., 2.1), (-1.6, 2.35), (-3.1, 1.8)]


def boot(fig, name, fr, s, col=INK, sole=SOLE, k=1., top=8.6, laces=True, mat='leather', toe=None):
    """A boot in fr: its sole's middle on the floor below the ankle, x along the foot."""
    pts = [(x, y * s) for x, y in FOOT]

    def upper(P):
        q = fr(P) / k
        d = ell(q, (4.4, .1 * s, 2.6), (3.7, 2.75, 2.35))
        d = smin(d, ell(q, (.6, 0, 3.1), (4.1, 2.45, 3.1)), 1.6)
        d = smin(d, cap(q, (-.4, 0, 3.8), (-.7, 0, top), 2.75, 3.05), 1.3)
        d = smax(d, .8 - q[:, 2], .3)
        d = smax(d, q[:, 2] - top, .5)
        d = smin(d, tor(q, (-.7, 0, top - .2), (0, 0, 1), 2.75, .5), .25)
        d = d + .13 * np.exp(-((q[:, 0] - 4.7 + .1 * q[:, 1] ** 2) / .17) ** 2) * (q[:, 0] > 1)     # the toe cap's seam
        d = d + .1 * np.exp(-((np.abs(q[:, 1]) - 1.15) / .14) ** 2) * step(1.2, 2.4, q[:, 0]) * (q[:, 2] > 3)  # the tongue's
        d = d - .16 * np.exp(-((q[:, 2] - 6. + .5 * q[:, 0]) / .5) ** 2) - .12 * np.exp(-((q[:, 2] - 4.6 + .4 * q[:, 0]) / .4) ** 2)  # creases at the ankle
        return d * k

    def under(P):
        q = fr(P) / k
        d = slab(q - np.array((0, 0, .72), F), pts, .72, .22, (0, 1, 2))
        d = smin(d, smax(slab(q - np.array((0, 0, .45), F), pts, .5, .15, (0, 1, 2)), q[:, 0] + .3, .1), .05)
        d = cut(d, smax(np.abs(np.mod(q[:, 0], 1.3) - .65) - .2, np.maximum(q[:, 2] - .55, 1.9 - np.abs(q[:, 1])), .05), .08)
        d = cut(d, box(q, (.9, 0, .1), (.8, 4, .42), .1), .15)
        return d * k

    def paint(P, N, C):
        q = fr(P) / k
        if toe is not None:
            C = tint(C, toe, step(4.6, 4.9, q[:, 0] + .1 * -q[:, 1] ** 2 * -1))
        return tint(C, mix(col, (.5, .45, .4), .35), .5 * step(2., .8, q[:, 2]) * (.5 + .5 * noise(q, 1.6, 7)))
    fig.clay(name, upper, mat, col, .15 * max(1, k * .8), paint)
    fig.clay(name + 'Sole', under, 'rubber', sole, .15)
    if laces:
        ms = []
        for i in range(5):
            z = 4.5 + i * .95
            p, _ = settle(upper, fr.w(np.array([(3.4 - i * .42, y, z) for y in (-1.25, -.4, .4, 1.25)], F) * k))
            ms.append(tube(p, .2 * k, 14, 7))
        fig.put(name + 'Laces', join(ms), 'cloth', mix(col, WHITE, .3))
    return upper


class Pose:
    """Where a figure's joints are. feet: (x, y, turn[, lift, pitch]) of its two feet, first the one at y < 0."""

    def __init__(self, hip=18., feet=((-3, -6.6, -.25), (4, 6.8, .2)), lean=0., twist=0., tip=0., look=(0, 0, 0), sway=(0, 0), drop=0., pelvis=0.):
        self.hip = Fr((sway[0], sway[1], hip - drop), pelvis, lean * .25, 0)
        self.chest = Fr((sway[0], sway[1], hip - drop), twist, lean, tip)
        self.feet = [Fr((f[0], f[1], f[3] if len(f) > 3 else 0), f[2], f[4] if len(f) > 4 else 0) for f in feet]
        self.look = look
        self.lean = lean

    def head(self, up=22.4, s=1., x=1.):
        c = self.chest.w(x, 0, up)
        return Fr(c, *self.look, s=s)


def trousers(fig, p, col, r=(5., 4.2, 3.3), gap=4.6, bag=0., hem=4.4, seed=1, top=3., stripe=None, wide=1., name='Trousers', end=.4, amp=.45, knee_in=0., mat='cloth', paint=None, h=.2, dirt=0.):
    """Trousers from the waist down to the boots. Returns their field."""
    H = p.hip
    legs = []
    for i, s in enumerate((-1, 1)):
        a = H.w(0, s * gap * wide, -.5)
        ft = p.feet[i]
        c = ft.w(-.6, 0, hem)
        k = ik(a, c, ft.d(1, s * (.18 - knee_in), .1), float(np.linalg.norm(a - c)) * 1.03 + .3)
        legs.append(Limb(a, k, c, r[0] * wide ** .5, r[1], r[2], seed * 7 + i, amp, bag, end))

    def f(P):
        q = H(P)
        d = loft(q, [(-4.5, 0, 0, 4.6 * wide, 6.6 * wide), (-1.5, 0, 0, 6.4 * wide, 8.6 * wide), (1.5, 0, 0, 6.7 * wide, 8.6 * wide), (top + 1, 0, 0, 6.5 * wide, 8.3 * wide)], .8)
        for i, L in enumerate(legs):
            g = L(P)
            ft = p.feet[i]
            g = smax(g, hem - .4 - ft(P)[:, 2], .35)
            d = smin(d, g, 1.5)
        d = d + .28 * np.exp(-(q[:, 1] / .35) ** 2) * step(0, -5, q[:, 2]) * (np.abs(q[:, 0]) > 1)       # the seam between the legs
        d = d - creases(P, H, [(-3.4, 1.4, .5, .4, .6, 2.), (-3.4, 1.4, -.5, .4, .6, 2.), (-4.8, 1.8, .7, .35, .6, 2.), (-4.8, 1.8, -.7, .35, .6, 2.)])
        return d

    def pt(P, N, C):
        if dirt:
            C = tint(C, mix(col, (.2, .16, .14), .7), dirt * step(12, 4, P[:, 2]) * (.55 + .45 * noise(P, 3., 4)))
        return paint(P, N, C) if paint is not None else C
    fig.clay(name, f, mat, col, h, pt)
    if stripe is not None:
        for i, (L, s) in enumerate(zip(legs, (-1, 1))):
            side = H.d(0, s, 0)
            line = [H.w(0, 0, 1.5), L.a, (L.a + L.b) / 2, L.b, (L.b + L.c) / 2, L.c - unit(L.c - L.b) * .4]
            fig.strap('Stripe' + 'LR'[i], f, cast(f, np.array(line) + side * 24, -side), .62, 'cloth', stripe, .12, n=60)
    f.legs = legs
    return f


# ---------------------------------------------------------------- the officers

def shirt(fig, p, col, wrists, broad=1., seed=3, name='Shirt', belly=0., paint=None, cuff=None, mat='cloth', reach=23., r=(3.9, 3.15, 2.45), bend=((-.5, -1, -.6), (-.5, 1, -.6)), h=.2, tuck=.5, chest=1.):
    """A shirt with both sleeves, shoulder to wrist. Returns its field and the bare body's (no sleeves), for what lies on it."""
    C = p.chest
    b = broad
    fold = [(1.6, .7, .4, tuck, .7, .7), (1.2, -.8, 2.4, tuck, .6, .8), (2.7, 1.2, -1.9, tuck * .8, .7, 1.), (4.2, 1.9, 2., tuck * .7, .7, 1.4), (4.4, 1.6, -2.3, tuck * .7, .7, 1.4), (3.4, -1.3, 1.1, tuck * .6, .6, 2.), (5.6, 2.2, -1.2, tuck * .5, .7, 2.)]

    def body(P):
        q = C(P)
        d = loft(q, [(-3, 0, 0, 6.5 * b, 8.3 * b), (0, 0, 0, (6.7 + belly * .4) * b, 8.5 * b), (4.2, .3 + belly * .5, 0, (7.2 + belly) * b, 9.3 * b), (8.8, .7 + belly * .2, 0, (7.8 + belly * .4) * b, 10.6 * b), (12.6, .1, 0, 6.8 * b, 10.3 * b), (15.4, -.4, 0, 4.9 * b, 7. * b), (17.6, -.5, 0, 3.6, 4.2)], .8)
        Q = np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1)
        d = smin(d, ell(Q, (3.9 * b, 4.1 * b, 9.6), (4.1 * b * chest, 4.5 * b, 3.6)), 2.2)
        d = smin(d, ell(Q, (-3.2 * b, 4.4 * b, 10.8), (3.9 * b, 4.6 * b, 4.6)), 2.2)
        return d - creases(P, C, fold)
    arms = []
    for i, s in enumerate((-1, 1)):
        a = C.w(0, s * 10.6 * b, 13.)
        w = np.asarray(wrists[i], F)
        L = max(reach * b ** .5, float(np.linalg.norm(a - w)) * 1.02)
        arms.append(Limb(a, ik(a, w, C.d(*bend[i]), L), w, r[0] * b, r[1] * b, r[2] * b, seed * 11 + i, .42, 0., .22))

    def f(P):
        d = body(P)
        q = C(P)
        Q = np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1)
        d = smin(d, ell(Q, (0, 10.3 * b, 13.1), (4. * b, 3.7 * b, 3.5 * b)), 2.)
        for i, A in enumerate(arms):
            u = unit(A.c - A.b)
            d = smin(d, smax(A(P), (P - A.c) @ u - .2, .3), 1.3)
        d = d + .14 * np.exp(-((Q[:, 1] - 8.7 * b - .12 * (q[:, 2] - 11) ** 2 * .3) / .2) ** 2) * step(8, 10, q[:, 2])     # the armholes' seam
        return d
    fig.clay(name, f, mat, col, h, paint)
    for i, A in enumerate(arms):
        u = unit(A.c - A.b)
        if cuff is not False:
            fig.clay(f'{name}Cuff{"LR"[i]}', lambda P, A=A, u=u: any_(cyl(P, A.c - u * 1.9, A.c + u * .5, (r[2] + .38) * b, .35), sph(P, A.c - u * .7 + unit(np.cross(u, (0, 0, 1))) * (1 if i else -1) * (r[2] + .5) * b, .42)), mat, cuff or mix(col, WHITE, .12), .14)
    def trunk(P):
        q = C(P)
        return smin(body(P), ell(np.stack([q[:, 0], np.abs(q[:, 1]), q[:, 2]], 1), (0, 10.3 * b, 13.1), (4. * b, 3.7 * b, 3.5 * b)), 2.)
    f.body, f.torso, f.arms = trunk, body, arms
    return f


def collar(fig, p, body, col, broad=1., open_=.0, mat='cloth', name='Collar', tie=None, clip=None, long=1., back=True):
    """A pressed collar with two points, and the tie under it."""
    C = p.chest

    def stand(P):
        q = C(P)
        d = np.abs(loft(q, [(14, -.5, 0, 4.9, 5.4), (16.4, -.4, 0, 4.3, 4.7), (18.6, -.5, 0, 4.1, 4.4)], .3)) - .34
        return smax(d, np.maximum(15 - q[:, 2], q[:, 2] - 18.4 + .28 * np.maximum(0, q[:, 0])), .15)

    def leaf(P):
        q = C(P)
        s = np.abs(q[:, 1])
        Q = np.stack([q[:, 0], s, q[:, 2]], 1)
        d = np.abs(loft(q, [(12.2, .5, 0, 6.3, 7.3), (14.6, -.1, 0, 5.4, 6.1), (17., -.4, 0, 4.7, 5.1), (18.7, -.5, 0, 4.2, 4.5)], .3)) - .3
        # each leaf: down from the neck to a point beside the tie
        a = np.arctan2(Q[:, 1], Q[:, 0] + 1.2)
        low = np.interp(a, [0, .16, .52, .85, 1.5, 3.2], [16.6, 15.6 - open_, 12.6, 14.6, 15.5, 15.6])
        d = smax(d, low - q[:, 2], .15)
        d = smax(d, q[:, 2] - 18.5 + .26 * np.maximum(0, q[:, 0]), .15)
        return smax(d, .1 + open_ + .25 * np.maximum(0, 17.2 - q[:, 2]) - s, .1)
    fig.clay(name, lambda P: smin(stand(P), leaf(P), .1), mat, col, .14)
    if tie is not None:
        fig.clay('TieKnot', lambda P: cut(smin(cap(P, C.w(4.9, 0, 16.3), C.w(6.1, 0, 14.6), 1.25, .8), ell(P, C.w(5.4, 0, 15.6), (1., 1.35, 1.1)), .4), cap(P, C.w(6.9, 0, 14.2), C.w(6.6, .1, 13.2), .16), .25), 'cloth', tie, .1)
        end = 13.6 - 10.8 * long
        pts = cast(body, [C.w(20, 0, z) for z in np.linspace(15., end, 9)], C.d(-1, 0, 0))
        fig.strap('Tie', lambda P: body(P) - .12, pts, lambda t: (.72 + .95 * t) if t < .9 else 1.58 * max(.06, (1 - t) / .1), 'cloth', tie, .42, n=44)
        if clip is not None:
            fr = seat(lambda P: body(P) - .55, C, 0., 7.2, 0., True)
            fig.clay('TieClip', lambda P: box(fr(P), (.05, 0, 0), (.28, 1.75, .3), .15), 'gold', clip, .08)


def star(n=5, r=1., inner=.5, turn=np.pi / 2):
    a = turn + np.arange(n * 2) * np.pi / n
    k = np.where(np.arange(n * 2) % 2 == 0, r, r * inner)
    return np.stack([np.cos(a) * k, np.sin(a) * k], 1)


CREST = [(0, 1.25), (.55, .98), (1.05, 1.02), (1.1, .2), (.9, -.45), (.45, -.95), (0, -1.25), (-.45, -.95), (-.9, -.45), (-1.1, .2), (-1.05, 1.02), (-.55, .98)]


def badge(fig, name, fr, k, col, mat='gold', kind='crest', gem=None):
    """A badge in fr, its x looking out: a crest with a star raised on it, or a star, or a diamond."""
    q_ = lambda P: fr(P) / k
    if kind == 'crest':
        f = lambda P: smin(cut(slab(q_(P), CREST, .16, .07, (1, 2, 0)), slab(q_(P) - np.array((.2, 0, 0), F), np.array(CREST) * .8, .1, .03, (1, 2, 0)), .03), slab(q_(P), star(5, .62, .45), .2, .06, (1, 2, 0)), .02) * k
    elif kind == 'star':
        f = lambda P: smin(any_(slab(q_(P), star(6, 1.15, .62), .14, .06, (1, 2, 0)), *[sph(q_(P), (0, 1.12 * np.cos(a), 1.12 * np.sin(a)), .15) for a in np.pi / 2 + np.arange(6) * np.pi / 3]), any_(tor(q_(P), (.12, 0, 0), (1, 0, 0), .5, .09), ell(q_(P), (.1, 0, 0), (.18, .36, .36))), .03) * k
    else:
        f = lambda P: smax(slab(q_(P), [(0, 1.35), (1., 0), (0, -1.35), (-1., 0)], .4, .06, (1, 2, 0)), q_(P)[:, 0] + .28 * (np.abs(q_(P)[:, 1]) + np.abs(q_(P)[:, 2]) * .75) - .42, .03) * k
    fig.clay(name, f, mat, col, .045 * k, cav=1.2)
    if gem is not None:
        fig.clay(name + 'Gem', lambda P: ell(q_(P), (.24, 0, 0), (.16, .24, .24)) * k, 'glow:2', gem, .05 * k)


def buttons(fig, name, frs, r, col, mat='gold'):
    """Round buttons with a rolled rim."""
    prof = [(0, .12), (.55, .1), (.68, .2), (.9, .2), (1., .08), (1., -.2), (0, -.25)]
    fig.put(name, join([turned(np.array(prof) * r, Fr(c.o, R=np.stack([c.R[:, 1], c.R[:, 2], c.R[:, 0]], 1)), 20) for c in frs]), mat, col)


def pocket(fig, name, body, C, y, z, col, k=1., button=None, w=2.2, hh=2.2):
    """A pleated breast pocket with a pointed flap."""
    fr = Fr(C.w(0, 0, z), R=seat(body, C, np.arctan2(y, 8.), z).R)
    fig.patch(name, body, fr, w * k, hh * k, 'cloth', col, .24, corner=.5)
    fl = Fr(fr.o + C.d(0, 0, (hh - .55) * k), R=fr.R)
    lay = lambda P: body(P) - .24
    fig.patch(name + 'Flap', lay, fl, (w + .15) * k, 1. * k, 'cloth', mix(col, WHITE, .1), .22, shape=lambda u, v: (u, np.where(v < 0, v * (1.25 - .55 * np.abs(u)), v)))
    if button is not None:
        b = on(lambda P: body(P) - .46, cast(body, fl.o - C.d(0, 0, .5 * k) + fr.R[:, 0] * 20, -fr.R[:, 0])[0])
        buttons(fig, name + 'Button', [b], .42 * k, button)


def belt(fig, p, f, z=0., w=1.5, off=.7, col=INK, buckle=GOLD, name='Belt', big=1., mat='leather', stitch=True):
    """A belt drawn round f at the hips. Returns its field."""
    H = p.hip

    def g(P):
        return smax(f(P) - off, np.abs((P - H.o) @ H.R[:, 2] - z) - w, .3)

    def pt(P, N, C):
        t = (P - H.o) @ H.R[:, 2] - z
        return tint(C, mix(col, WHITE, .3), stitch * .55 * np.exp(-((np.abs(t) - w + .42) / .09) ** 2)) if stitch else C
    fig.clay(name, g, mat, col, .15, pt, lit=.8)
    if buckle is not None:
        fr = seat(g, H, 0, z)
        fig.clay(name + 'Buckle', lambda P: any_(cut(box(fr(P), (.2, 0, 0), (.38, 2.2 * big, 1.75 * big), .28), box(fr(P), (.5, 0, 0), (.4, 1.5 * big, 1.05 * big), .2), .12), box(fr(P), (.3, 0, 0), (.3, .26, 1.3 * big), .16)), 'gold', buckle, .09)
    return g


def pouch(fig, name, g, H, th, z, col, w=1.6, h=2.2, d=1.2, stud=None):
    fr = seat(g, H, th, z, d * .7)

    def f(P):
        q = fr(P)
        a = box(q, (0, 0, 0), (d, w, h), .5)
        fl = box(q, (.2, 0, h * .45), (d + .15, w + .2, h * .6), .5)
        return smin(a, smax(fl, h * .05 + .25 * np.abs(q[:, 1]) - q[:, 2], .2), .05)
    fig.clay(name, f, 'leather', col, .13)
    if stud is not None:
        buttons(fig, name + 'Stud', [Fr(fr.w(d + .35, 0, h * .2), R=fr.R)], .36, stud)


def radio(fig, g, H, th, z, chestf=None, C=None, led=(1, .16, .12), side=-1, cord=True):
    """The belt radio, its aerial, and a microphone on the shoulder with a red light."""
    fr = seat(g, H, th, z, 1.)

    def f(P):
        q = fr(P)
        d = box(q, (0, 0, .6), (1.15, 1.55, 2.9), .4)
        for i in range(4):
            d = cut(d, box(q, (1.2, 0, -.6 - i * .55), (.25, 1.05, .14), .08), .06)
        d = cut(d, box(q, (1.2, 0, 1.9), (.2, 1.1, .7), .1), .06)
        return any_(d, cyl(q, (0, -.8, 3.3), (0, -.8, 4.1), .5, .12))
    fig.clay('Radio', f, 'paint', GUN, .11)
    fig.put('RadioAerial', tube([fr.w(0, .8, 3.2), fr.w(0, .8, 5.6), fr.w(-.2, .9, 8.4)], lambda t: .42 - .16 * t, 16, 10), 'rubber', INK)
    fig.clay('RadioScreen', lambda P: box(fr(P), (1.05, 0, 1.9), (.1, 1., .6), .08), 'glass:1.4', (.45, .95, .6), .08)
    if chestf is not None:
        m = seat(chestf, Fr(C.w(0, side * 6.2, 0), R=C.R), side * .22, 12.2, .5, True)

        def mic(P):
            q = m(P)
            d = box(q, (0, 0, 0), (.75, 1.15, 1.5), .4)
            for i in range(3):
                d = cut(d, box(q, (.8, 0, .5 - i * .5), (.2, .7, .13), .06), .05)
            return d
        fig.clay('Mic', mic, 'paint', GUN, .09)
        fig.put('MicLight', turned([(0, .3), (.25, .24), (.34, 0), (.3, -.2), (0, -.2)], Fr(m.w(.25, .6, 1.55), R=m.R), 14), 'glow:9', led)
        if cord:
            a, b = m.w(0, 0, -1.5), fr.w(.2, -.6, 3.6)
            mid = (a + b) / 2 + C.d(1.2, side * 2.4, 0)
            c = curve([a, mid, b], 150)
            t = np.gradient(c, axis=0)
            t /= np.linalg.norm(t, axis=1)[:, None]
            u = np.cross(t, (0.1, .2, 1.))
            u /= np.linalg.norm(u, axis=1)[:, None]
            v = np.cross(t, u)
            w = np.linspace(0, 26 * 2 * np.pi, 150)
            fig.put('MicCord', tube(c + (u * np.cos(w)[:, None] + v * np.sin(w)[:, None]) * .3, .15, 150, 6, smooth=False), 'rubber', INK)


def straps(fig, C, f, col, piping=None, broad=1., rank=0, name='ShoulderStrap', mat='cloth', gold=GOLD):
    """The shoulder straps, buttoned by the collar, with `rank` bars."""
    for s in (-1, 1):
        pts = [C.w(-.2, s * 6. * broad, 16.5), C.w(0, s * 8.6 * broad, 16.8), C.w(0, s * 11.6 * broad, 16.)]
        fig.strap(f'{name}{"LR"[s > 0]}', f, pts, lambda t: 1.35 + .35 * t if t > .1 else 1.0 + 3.5 * t, mat, col, .3)
        buttons(fig, f'{name}Button{"LR"[s > 0]}', [on(lambda P: f(P) - .42, pts[0] + (pts[1] - pts[0]) * .3, C.d(1, 0, 0))], .55, piping or gold)
        for i in range(rank):
            q = pts[1] + (pts[2] - pts[1]) * (.15 + .42 * i)
            fig.strap(f'{name}Bar{"LR"[s > 0]}{i}', lambda P: f(P) - .3, [q + C.d(-1.1, 0, 0), q + C.d(1.1, 0, 0)], .38, 'gold', gold, .22, n=10)


def cap_(fig, fr, crown, band, gold, peak=INK, k=1., tall=1., piping=None, strapcol=None, crest='crest', name='Cap', bandmat='cloth', gem=None):
    """The peaked cap: a band, a crown that flares and rides up at the front, piping, a glossy peak and its chin strap, a badge."""
    t = Fr(fr.w(-.3, 0, 3.5), R=(fr.sub(pitch=-.1).R), s=fr.s * k)

    def bandf(P):
        q = t(P)
        return loft(q, [(-.5, -.2, 0, 6.25, 6.1), (1.2, -.2, 0, 6.35, 6.2), (3., -.2, 0, 6.5, 6.35)], .35) * t.s

    def crownf(P):
        q = t(P).copy()
        q[:, 2] -= .055 * q[:, 0] * step(2, 6, q[:, 2]) * 3.2 * tall       # it rides up at the front
        z = 1 + (tall - 1)
        d = loft(q, [(2.5, -.2, 0, 6.35, 6.2), (3.4, -.2, 0, 6.9, 6.8), (4.8 * z, -.35, 0, 8.7, 8.9), (6. * z, -.5, 0, 9.5, 9.8), (6.5 * z, -.5, 0, 9.45, 9.75)], .5)
        d = smin(d, ell(q, (-.5, 0, 6. * z), (9.3, 9.6, 1.9)), .5)
        th = np.arctan2(q[:, 1], q[:, 0])
        d = d - .16 * np.sin(th * 9 + 1.5 * np.sin(th * 2)) * np.exp(-((q[:, 2] - 4.) / 1.) ** 2)                                        # gathered into the band
        d = d + .1 * np.exp(-(q[:, 2] - 6.05 * z) ** 2 / .03)
        return d * t.s
    fig.clay(name + 'Band', bandf, bandmat, band, .15, lit=.5)
    fig.clay(name + 'Crown', crownf, 'cloth', crown, .18)
    a = np.linspace(0, 2 * np.pi, 72, endpoint=False)
    z = 1 + (tall - 1)
    r = np.stack([-.5 + 9.42 * np.cos(a), 9.72 * np.sin(a), np.full(72, 6.05 * z)], 1)
    r[:, 2] += .055 * r[:, 0] * 3.2 * tall
    fig.put(name + 'Piping', tube(t.w(r), .24 * t.s, 72, 8, True, False), 'cloth', piping or mix(crown, WHITE, .25))
    # the peak
    nu, nv = 41, 13
    u, v = np.meshgrid(np.linspace(-1.12, 1.12, nu), np.linspace(0, 1, nv), indexing='ij')
    lon = 4.6 * np.power(np.cos(u * 1.32), .6)
    R0 = 6.15
    x = (R0 + v * lon) * np.cos(u) - .2
    y = (R0 * 1.0 + v * lon * .85) * np.sin(u)
    zz = .5 - v * 1.5 - v * v * .7 - .5 * np.abs(np.sin(u)) ** 2 * (1 - v)
    G = t.w(np.stack([x, y, zz], -1).reshape(-1, 3))
    g = G.reshape(nu, nv, 3)
    N = np.cross(np.gradient(g, axis=0), np.gradient(g, axis=1)).reshape(-1, 3)
    N /= np.maximum(np.linalg.norm(N, axis=1), 1e-6)[:, None]
    N *= np.where(N @ t.R[:, 2] < 0, -1, 1)[:, None]
    fig.put(name + 'Peak', shell(G, N, nu, nv, .34 * t.s, 0.), 'polish', peak)
    rim = g[:, -1] + N.reshape(nu, nv, 3)[:, -1] * .12
    fig.put(name + 'PeakRim', tube(rim[1:-1], .26 * t.s, 39, 8, smooth=False), 'polish', mix(peak, WHITE, .1))
    s = np.linspace(-1.35, 1.35, 30)
    c = np.stack([6.42 * np.cos(s) - .2 + .62 * np.cos(s) ** 8, 6.27 * np.sin(s), .95 - .55 * np.cos(s) ** 2 + .5 * np.abs(s / 1.35) ** 3], 1)
    fig.put(name + 'Strap', tube(t.w(c), .42 * t.s, 30, 8, smooth=False), 'gold' if strapcol is not None else 'polish', strapcol or INK)
    buttons(fig, name + 'Studs', [Fr(t.w(6.5 * np.cos(1.38) - .2, sg * 6.4 * np.sin(1.38), 1.45), R=t.R @ Fr(yaw=sg * 1.38).R) for sg in (-1, 1)], .62 * t.s, gold)
    if crest:
        c = Fr(t.w(6.85, 0, 3.4), R=t.R @ Fr(pitch=-.5).R)
        badge(fig, name + 'Badge', c, 1.55 * t.s, gold, 'gold', crest, gem)
    return t


def baton(fig, fr, len_, col=(.2, .22, .3), k=1., back=6., side=True, name='Nightstick', tip=None, handle=8., turn=-1.):
    """A side-handled nightstick along fr's x from the hand, `len_` ahead of it."""
    def f(P):
        q = fr(P)
        d = cyl(q, (-back, 0, 0), (len_, 0, 0), 1.32 * k, .55 * k)
        d = smin(d, sph(q, (len_ - 1.1 * k, 0, 0), 1.55 * k), .5)
        d = d + .1 * np.exp(-(np.abs(q[:, 0] - len_ + 3.6 * k) / .25) ** 2) + .1 * np.exp(-(np.abs(q[:, 0] - len_ + 4.6 * k) / .25) ** 2)
        d = d + .09 * (np.sin(q[:, 0] * 4.4) > 0) * step(-back + .6, -back + 1, q[:, 0]) * step(2.2, 1.8, q[:, 0])
        if side:
            e = cyl(q, (3.9, 0, 0), (3.9, turn * handle, 0), 1.05 * k, .3)
            e = smin(e, ell(q, (3.9, turn * handle, 0), (1.6 * k, 1.05 * k, 1.6 * k)), .4)
            e = e + .08 * (np.sin(q[:, 1] * 5) > 0) * step(2.4, 2.8, np.abs(q[:, 1])) * step(handle - 1, handle - 1.6, np.abs(q[:, 1]))
            d = smin(d, e, .5)
        return d
    fig.clay(name, f, 'paint', col, .12)
    if tip is not None:
        fig.clay(name + 'Tip', lambda P: smin(sph(fr(P), (len_ + .6, 0, 0), 1.9 * k), cyl(fr(P), (len_ - 1.4, 0, 0), (len_ + .4, 0, 0), 1.75 * k, .2), .3), 'glow:1.3', tip, .12)


# ---------------------------------------------------------------- more hands, bare bodies

def open_hand(q, s, curl=.35, spread=.16, point=False):
    """An open hand: fingers along x, its back up (+z), the thumb toward -y * s; its wrist at (-3.9, 0, 0). point: only the first finger out."""
    Q = q * np.array((1, s, 1), F)
    d = box(Q, (0, 0, 0), (2.4, 2.65, .95), .85)
    d = smin(d, ell(Q, (-1.2, -1.7, -.5), (1.9, 1.2, 1.1)), .6)
    d = smin(d, cap(Q, (-2., 0, 0), (-5.2, 0, 0), 1.6, 1.85), 1.2)
    fs = None
    for i, (y, L, r) in enumerate(((-1.98, 1.72, .76), (-.68, 1.95, .8), (.68, 1.82, .77), (1.95, 1.4, .67))):
        c = curl if not (point and i > 0) else 1.45
        c = .04 if point and i == 0 else c
        a, yaw, p, pts = 0., (i - 1.5) * spread, np.array((2.1, y, .05), F), []
        pts.append(p)
        for seg in (1.05, .85, .72):
            a += c * (1.1 if seg > 1 else 1.)
            p = p + np.array((np.cos(a) * np.cos(yaw), np.cos(a) * np.sin(yaw), -np.sin(a)), F) * L * seg
            pts.append(p)
        f = smin(chain(Q, pts, (r * 1.12, r, r * .94, r * .84), .25), sph(Q, pts[0], r * 1.12), .2)
        fs = f if fs is None else smin(fs, f, .1)
    d = smin(d, fs, .4)
    t = chain(Q, [(-1.6, -2., -.5), (.2, -3.7, -1.1), (1.8, -4., -1.5)] if not point else [(-1.6, -2., -.6), (.6, -2.6, -1.8), (2., -1.2, -2.3)], (1., .88, .74), .35)
    return smin(d, t, .4)


def palm(fig, name, fr, s, col, mat='skin', k=1., curl=.35, spread=.16, point=False, h=.12):
    fig.clay(name, lambda P: open_hand(fr(P) / k, s, curl, spread, point) * k, mat, col, h, lit=.5,
             paint=lambda P, N, C: tint(C, mix(col, (.88, .4, .32), .6), (mat == 'skin') * .3 * np.exp(-((fr(P)[:, 0] / k - 2.2) ** 2) / .5)))
    return fr.w(-4.4 * k, 0, 0)


def muscle(P, a, b, c, r, inner, fore=1.):
    """A bare arm: shoulder, biceps, triceps, forearm."""
    a, b, c = (np.asarray(q, F) for q in (a, b, c))
    U, L1 = aim((a + b) / 2, b - a, inner), float(np.linalg.norm(b - a))
    W, L2 = aim(b + (c - b) * .34, c - b, inner), float(np.linalg.norm(c - b))
    q, w = U(P), W(P)
    d = cap(P, a, b, .66 * r, .56 * r)
    d = smin(d, ell(q, (.36 * r, .06 * r, .02 * L1), (.58 * r, .58 * r, L1 * .36)), .28 * r)
    d = smin(d, ell(q, (-.36 * r, .16 * r, -.08 * L1), (.52 * r, .5 * r, L1 * .4)), .28 * r)
    d = smin(d, ell(q, (-.3 * r, -.2 * r, .02 * L1), (.46 * r, .44 * r, L1 * .36)), .22 * r)
    d = smin(d, ell(q, (-.02 * r, 0, -.42 * L1), (1.02 * r, 1.0 * r, .5 * L1)), .34 * r)
    e = cap(P, b, c, .5 * r, .42 * r)
    e = smin(e, ell(w, (.2 * r, .16 * r, 0), (.6 * r * fore, .56 * r * fore, L2 * .42)), .25 * r)
    e = smin(e, ell(w, (-.22 * r, -.14 * r, -.02 * L2), (.54 * r * fore, .52 * r * fore, L2 * .4)), .22 * r)
    return smin(d, e, .3 * r)


# ---------------------------------------------------------------- things

def links(fig, name, pts, size=2.2, r=.55, col=STEEL, mat='metal', closed=False, twist=0.):
    """A chain along a curve: links in turn upright and flat."""
    L = float(np.linalg.norm(np.diff(curve(pts, 200), axis=0), axis=1).sum())
    n = max(2, int(round(L / (size * 1.55))) + 1)
    c = curve(pts, n)
    t = np.gradient(c, axis=0)
    ms = []
    a = np.linspace(0, 2 * np.pi, 26, endpoint=False)
    for i in range(n):
        x = unit(t[i])
        z = unit(np.cross(x, (0, 1, 0) if abs(x[1]) < .8 else (1, 0, 0)))
        y = np.cross(z, x)
        q = twist + (i % 2) * np.pi / 2
        v = y * np.cos(q) + z * np.sin(q)
        ex = np.sign(np.cos(a)) * np.abs(np.cos(a)) ** .8
        p = c[i] + x * (ex * size)[:, None] + v * (np.sin(a) * size * .62)[:, None]
        ms.append(tube(p.astype(F), r, 26, 9, True, False))
    fig.put(name, join(ms), mat, col)


def shackle(fig, name, a, b, r, col=STEEL, w=1.5):
    """A steel cuff round a wrist or an ankle: a hinged band, its lock, its pin."""
    a, b = np.asarray(a, F), np.asarray(b, F)
    u = unit(b - a)
    fr = aim((a + b) / 2, u, (1, 0, .2))

    def f(P):
        q = fr(P)
        rad = np.sqrt(q[:, 0] ** 2 + q[:, 1] ** 2)
        d = np.sqrt(np.maximum(np.abs(rad - r - .35) - .3, 0) ** 2 + np.maximum(np.abs(q[:, 2]) - w + .2, 0) ** 2) - .25
        d = cut(d, np.maximum(np.abs(q[:, 1]) - .12, -q[:, 0]), .06)
        d = np.minimum(d, box(q, (r + 1., 0, 0), (.75, 1.1, w * .85), .25))
        d = np.minimum(d, cyl(q, (-r - .9, 0, -w), (-r - .9, 0, w), .6, .15))
        return cut(d, any_(cyl(q, (r + 1.2, 0, .25), (r + 2, 0, .25), .28, .05), box(q, (r + 1.7, 0, -.25), (.3, .12, .5), .05)), .05)
    fig.clay(name, f, 'metal', col, .1)
    return fr


def shank(fig, name, fr, length, blade=(.85, .9, .95), tape=(.92, .9, .84), k=1.):
    """A sharpened length of steel, its grip wound in tape; fr's z the way it points."""
    def grip(P):
        q = fr(P) / k
        d = cap(q, (0, 0, -4.2), (0, 0, 3.4), 1.28, 1.1)
        return (d - .1 * np.abs(np.sin((q[:, 2] + .3 * q[:, 0]) * 3.4))) * k
    fig.clay(name + 'Grip', grip, 'cloth', tape, .1, lambda P, N, C: tint(C, (.55, .5, .42), .35 * step(.3, .9, noise(P, 1.2, 8))))
    L = length / k

    def steel(P):
        q = fr(P) / k
        d = slab(q, [(-.95, 2.6), (1.0, 2.6), (1.35, 5.), (1.15, L * .55), (.15, L + 3.), (-.55, L * .8), (-.8, L * .62), (-1.05, L * .6), (-.95, L * .4), (-1.2, L * .38)], .42, .04, (0, 2, 1))
        d = smax(d, np.abs(q[:, 1]) - .42 + .3 * np.maximum(0, q[:, 0] - .1), .03)          # ground to an edge
        return smax(d, np.abs(q[:, 1]) - .42 + .26 * np.maximum(0, -q[:, 0] - .5), .03) * k
    fig.clay(name + 'Blade', steel, 'metal', blade, .075, lambda P, N, C: tint(C, (.52, .56, .62), .55 * step(.35, .0, (fr(P) / k)[:, 0]) + .25 * (noise(P, 1.5, 2) > .5)))


def canister(fig, name, fr, k=1., col=(.7, .95, .45), top=True, mat='paint', glow=False):
    """A gas canister standing on fr's z: rolled ribs, a stencilled band, a fuze with its lever and ring."""
    p = [(0, 0), (2.6, 0), (3.1, .35), (3.1, 1.), (2.85, 1.2), (2.85, 1.6), (3.1, 1.8), (3.1, 6.6), (2.85, 6.8), (2.85, 7.2), (3.1, 7.4), (3.1, 8.3), (2.7, 8.8), (1.5, 9.), (0, 9.)]
    b = turned(np.array(p) * k, fr, 28)
    fig.put(name, b, mat, col)
    fig.put(name + 'Band', turned(np.array([(3.1, 3.), (3.18, 3.05), (3.18, 5.3), (3.1, 5.35)]) * k, fr, 28), 'glow:1.2' if glow else 'paint', mix(col, (1, 1, .85), .6))
    if top:
        fig.clay(name + 'Fuze', lambda P: any_(cyl(fr(P) / k, (0, 0, 8.7), (0, 0, 11.), 1.15, .25), box(fr(P) / k, (.4, 0, 11.3), (1.5, .8, .4), .2),
                                              chain(fr(P) / k, [(1.7, 0, 11.4), (3.2, 0, 10.2), (3.65, 0, 6.2)], (.38, .38, .34), .1)) * k, 'metal', GUN, .11 * k)
        a = np.linspace(0, 2 * np.pi, 20, endpoint=False)
        fig.put(name + 'Ring', tube(fr.w(np.stack([-1.4 - np.cos(a) * 1.3 - 1., np.sin(a) * .4, 10.6 + np.sin(a) * 1.3], 1) * k), .2 * k, 20, 7, True, False), 'metal', STEEL)


def key(fr, k=1., kind=0):
    """A big old key hanging down fr's -z."""
    def f(P):
        q = fr(P) / k
        d = tor(q, (0, 0, -1.6), (0, 1, 0), 1.25, .36)
        d = np.minimum(d, cyl(q, (0, 0, -2.6), (0, 0, -9.), .42, .1))
        d = np.minimum(d, np.minimum(tor(q, (0, 0, -3.3), (0, 0, 1), .42, .2), tor(q, (0, 0, -3.9), (0, 0, 1), .42, .2)))
        t = [(.2, -6.2), (2.2, -6.2), (2.2, -7.), (1.5, -7.), (1.5, -7.5), (2.4, -7.5), (2.4, -8.6), (.2, -8.6)] if kind % 2 == 0 else [(.2, -6.4), (1.7, -6.4), (1.7, -7.1), (2.3, -7.1), (2.3, -8.), (1.2, -8.), (1.2, -8.7), (.2, -8.7)]
        return np.minimum(d, slab(q, t, .3, .08, (0, 2, 1))) * k
    return f


def key_ring(fig, name, fr, k=1., n=4, swing=0., col=(1., .82, .36), fan=.42):
    """A ring of keys in fr's x-z plane, its keys fanned out below."""
    a = np.linspace(0, 2 * np.pi, 44, endpoint=False)
    R = 3.6
    fig.put(name, tube(fr.w(np.stack([np.cos(a) * R, 0 * a, np.sin(a) * R], 1) * k), .42 * k, 44, 10, True, False), 'gold', col)
    fs = []
    for i in range(n):
        b = (i - (n - 1) / 2) * fan + swing
        at = fr.sub(np.array((np.sin(b) * R, (i % 2 - .5) * .7, -np.cos(b) * R + 1.3)) * k, yaw=(-1) ** i * .5, pitch=0, roll=0)
        c = Fr(at.o, R=(fr.sub(pitch=b * -1.).R @ Fr(yaw=(-1) ** i * .55).R))
        fs.append(key(c, k * (1. if i % 3 else 1.12), i))
    fig.clay(name + 'Keys', lambda P: np.minimum.reduce([f(P) for f in fs]), 'gold', col, .085 * k)


def epaulette(fig, name, f, C, s, broad, gold, base, k=1., fringe=20, bar=None):
    """A gold shoulder board with a hanging bullion fringe."""
    o = on(f, C.w(0, s * 11.2 * broad, 17.5 * broad ** .3), C.d(1, 0, 0), .25)
    x, up = C.d(1, 0, 0), o.R[:, 0]
    y = unit(np.cross(up, x)) * 1.
    y = y * (1 if (y @ C.R[:, 1]) * s > 0 else -1)
    x = np.cross(y, up)
    b = Fr(o.o, R=np.stack([x, y, up], 1))
    out = [(-1.9, -4.6), (1.9, -4.6), (2.15, -1), (3.3, .4), (3.75, 2.), (3.1, 3.7), (1.6, 4.7), (0, 5.), (-1.6, 4.7), (-3.1, 3.7), (-3.75, 2.), (-3.3, .4), (-2.15, -1)]
    q_ = lambda P: b(P) / k
    fig.clay(name, lambda P: any_(slab(q_(P), out, .45, .2, (0, 1, 2)), smax(np.abs(slab(q_(P), out, .7, .2, (0, 1, 2)) + .35) - .22, -q_(P)[:, 2], .1)) * k, 'gold', gold, .11 * k)
    fig.clay(name + 'Inlay', lambda P: slab(q_(P) - np.array((0, 0, .3), F), np.array(out) * .74, .32, .1, (0, 1, 2)) * k, 'cloth', bar or base, .11 * k)
    badge(fig, name + 'Pip', Fr(b.w(0, 1.9 * k, .72 * k), R=np.stack([up, x, y], 1)), 1.3 * k, gold, kind='star')
    ms = []
    for i in range(fringe):
        a = -.55 + (np.pi + 1.1) * i / (fringe - 1)
        p = np.array((np.cos(a) * 3.75, 2. + np.sin(a) * 3.05, -.1), F)
        d = np.array((np.cos(a) * .55, max(.12, np.sin(a)) * .6, 0), F)
        w = b.w(np.array([p, p + d * 1.4 + (0, 0, -.6), p + d * 1.9 + (0, 0, -2.4), p + d * 1.8 + (0, 0, -5.2)], F) * k)
        ms.append(tube(w, lambda t: (.44 + .09 * np.sin(t * 40)) * k, 26, 7))
    fig.put(name + 'Fringe', join(ms), 'gold', mix(gold, (.5, .3, .1), .22))


def skirts(fig, H, col, lining, hem, z0=0., z1=-13., r0=(7.4, 9.4), r1=(12.6, 15.6), front=.42, back=.06, wind=0., seed=0, folds=5, hemw=.1, gold=None, name='Coat', blow=(0, 0)):
    """A long coat's skirts, open at the front and slit at the back: folds that deepen toward the hem, lined, hemmed."""
    r = np.random.RandomState(seed)
    nu, nv = 90, 34
    for s in (-1, 1):
        a, t = np.meshgrid(np.linspace(front, np.pi - back, nu), np.linspace(0, 1, nv), indexing='ij')
        ph = r.uniform(0, 6)
        w = np.sin(a * folds * 2 + ph + .6 * np.sin(a * 3 + ph)) * t ** 1.4
        e = t ** .85
        rx, ry = r0[0] + (r1[0] - r0[0]) * e + w * 1.05, r0[1] + (r1[1] - r0[1]) * e + w * 1.05
        bk = .5 - .5 * np.cos(a)
        x = np.cos(a) * rx - wind * bk * t ** 1.7 * 9 + blow[0] * t ** 1.8
        y = s * np.sin(a) * ry + blow[1] * t ** 1.8
        z = z0 + (z1 - z0) * t + wind * bk * t ** 2 * 5 + .5 * w - .8 * np.sin(a) * t
        G = H.w(np.stack([x, y, z], -1).reshape(-1, 3)).astype(F)
        g = G.reshape(nu, nv, 3)
        N = np.cross(np.gradient(g, axis=0), np.gradient(g, axis=1)).reshape(-1, 3)
        N /= np.maximum(np.linalg.norm(N, axis=1), 1e-6)[:, None]
        out = H.d(np.stack([np.cos(a).ravel(), s * np.sin(a).ravel(), 0 * a.ravel()], 1).astype(F))
        N *= np.where((N * out).sum(1) < 0, -1, 1)[:, None]
        m = shell(G, N, nu, nv, .55, 0.)
        k = nu * nv
        T, A = t.ravel(), a.ravel()
        C = np.tile(np.asarray(col, F), (2 * k, 1)) * (1 - .3 * np.clip(-w.ravel(), 0, 1))[np.r_[0:k, 0:k], None]
        edge = (T > 1 - hemw) | (A < front + .1)
        C[:k][edge] = hem
        if gold is not None:
            C[:k][(np.abs(T - (1 - hemw - .035)) < .018) & (A > front + .1)] = gold
        C[k:] = np.asarray(lining, F) * (1 - .35 * (1 - T))[:, None]
        m.C = C
        fig.put(name + 'LR'[s > 0], m, 'cloth')


def pistol(fig, fr, slide=(.8, .83, .88), k=1., name='Pistol', sight=(1., .69, .18)):
    """The Security Guard's service pistol: fr's x the barrel, its middle at the grip."""
    q_ = lambda P: fr(P) / k

    def frame(P):
        q = q_(P)
        d = slab(q, [(-2.6, -.4), (17.6, -.4), (17.6, 1.8), (-2.9, 1.8)], 1.75, .3, (0, 2, 1))
        g = slab(q, [(-1.7, .6), (2.6, .6), (1.7, -4), (.8, -8.3), (-3.6, -8.3), (-3., -4.5)], 1.6, .6, (0, 2, 1))
        g = g + .07 * (np.sin(q[:, 0] * 6) * np.sin(q[:, 2] * 6) > .1) * (np.abs(q[:, 1]) > 1.2)
        d = smin(d, g, .4)
        t = cut(slab(q, [(2., .4), (8.6, .4), (8.2, -2.8), (7., -3.6), (2.4, -3.6)], .62, .3, (0, 2, 1)), slab(q, [(2.6, .1), (7.5, .1), (7.1, -2.3), (6.4, -2.8), (2.4, -2.8)], 2., .3, (0, 2, 1)), .1)
        d = np.minimum(d, t)
        d = np.minimum(d, chain(q, [(4.6, 0, .4), (4.9, 0, -1.), (4.3, 0, -2.2)], (.42, .36, .3), .1))
        for i in range(4):
            d = cut(d, box(q, (11.4 + i * 1.5, 0, -.5), (.34, 3, .35), .08), .06)
        return np.minimum(d, box(q, (-1.4, 0, -8.7), (2.5, 1.75, .5), .25)) * k

    def top(P):
        q = q_(P)
        d = slab(q, [(-3.4, 1.9), (19.4, 1.9), (19.4, 4.6), (18.6, 5.7), (-2.6, 5.7), (-3.6, 4.8)], 2., .45, (0, 2, 1))
        for i in range(6):
            d = cut(d, box(q, (-2.2 + i * .95, 2.05, 3.7), (.22, .3, 1.5), .08, Fr(pitch=.25)), .06)
            d = cut(d, box(q, (-2.2 + i * .95, -2.05, 3.7), (.22, .3, 1.5), .08, Fr(pitch=.25)), .06)
        d = cut(d, box(q, (8., -1.4, 4.9), (2.5, 1.3, 1.1), .15), .08)
        return d * k
    fig.clay(name, frame, 'paint', (.13, .14, .18), .1 * k)
    fig.clay(name + 'Slide', top, 'metal', slide, .1 * k)
    fig.clay(name + 'Barrel', lambda P: any_(cut(cyl(q_(P), (17, 0, 3.7), (21.6, 0, 3.7), 1.25, .2), cyl(q_(P), (20, 0, 3.7), (23, 0, 3.7), .72, .05), .08), box(q_(P), (8., -.9, 4.7), (2.3, .9, .8), .2), box(q_(P), (-3.6, 0, 4.4), (.7, .5, 1.), .25)), 'metal', GUN, .1 * k)
    fig.clay(name + 'Sights', lambda P: any_(box(q_(P), (17.6, 0, 6.2), (.6, .35, .6), .12), cut(box(q_(P), (-1.6, 0, 6.2), (.5, 1.3, .6), .12), box(q_(P), (-1.6, 0, 6.6), (1, .4, .5), .05), .04)), 'paint', INK, .08 * k)
    fig.clay(name + 'Light', lambda P: any_(sph(q_(P), (17.05, 0, 6.4), .34), *[sph(q_(P), (-2.15, y, 6.4), .26) for y in (-.85, .85)]), 'glow:7', sight, .06 * k)


def shotgun(fig, fr, L=30., k=1., wood=(.43, .29, .17), metal=(.23, .25, .29), name='Shotgun', double=False):
    """A riot shotgun, fr's x the barrel, its middle at the grip."""
    q_ = lambda P: fr(P) / k

    def rec(P):
        q = q_(P)
        d = slab(q, [(-1., -.4), (11., -.4), (12., .4), (12., 3.8), (1., 3.8), (-1.6, 2.6)], 1.75, .4, (0, 2, 1))
        d = cut(d, box(q, (6.5, 1.7, 2.3), (2.4, .4, .9), .15), .08)
        t = cut(slab(q, [(.4, -.1), (6., -.1), (5.6, -2.8), (1., -2.8)], .5, .25, (0, 2, 1)), slab(q, [(1., 0), (5.3, 0), (4.9, -2.1), (1.5, -2.1)], 2, .2, (0, 2, 1)), .08)
        return np.minimum(d, t) * k

    def bars(P):
        q = q_(P)
        if double:
            d = any_(*[cut(cyl(q, (11, y, 2.6), (L, y, 2.6), 1.35, .15), cyl(q, (L - 2, y, 2.6), (L + 2, y, 2.6), .85, .05), .06) for y in (-1.3, 1.3)])
        else:
            d = any_(cut(cyl(q, (11, 0, 2.6), (L, 0, 2.6), 1.4, .15), cyl(q, (L - 2, 0, 2.6), (L + 2, 0, 2.6), .9, .05), .06), cyl(q, (11, 0, -.1), (L - 4, 0, -.1), 1.05, .4), box(q, (L - 6, 0, 1.2), (.7, 1.3, 2.4), .3))
        return any_(d, sph(q, (L - 1.2, 0, 4.2), .4)) * k

    def furn(P):
        q = q_(P)
        d = slab(q, [(-.6, 2.9), (-.4, -.4), (-4., -1.8), (-13.5, -4.6), (-14.2, 1.2), (-5.5, 2.)], 1.35, .7, (0, 2, 1))
        e = cyl(q, (14.4, 0, 0), (21.4, 0, 0), 2., .6)
        return np.minimum(d, e - .12 * np.sin(q[:, 0] * 5)) * k
    fig.clay(name, rec, 'metal', metal, .12 * k)
    fig.clay(name + 'Barrel', bars, 'metal', (.16, .17, .21), .12 * k)
    fig.clay(name + 'Wood', furn, 'leather', wood, .12 * k, lambda P, N, C: C * (1 + .14 * np.sin(q_(P)[:, 2] * 5 + 1.5 * noise(q_(P), 3., 1)))[:, None])


def flame(fig, name, at, k=1.):
    """A small stylised flame: a yellow heart in an orange tongue."""
    f = lambda q, s: chain(q, [(0, 0, 0), (.3, .2, 2.4 * s), (-.3, .1, 4.6 * s), (.5, -.2, 6.6 * s)], (1.5 * s, 1.25 * s, .65 * s, .1), .9)
    fig.clay(name, lambda P: any_(f((P - at) / k, 1.), chain((P - at) / k, [(.6, .8, .6), (1., 1.4, 2.6), (.6, 1.3, 4.)], (.7, .5, .08), .4)) * k, 'glow:1.5', (1., .3, .03), .13 * k,
             lambda P, N, C: tint(tint(C, (1., .66, .1), step(3.6, .4, (P[:, 2] - at[2]) / k)), (1, .92, .5), step(1.2, -.6, (P[:, 2] - at[2]) / k)))

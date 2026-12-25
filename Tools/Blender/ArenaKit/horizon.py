"""The Singularity's event horizon kit for the game's 3D view (Assets/Scripts/Game/Views/Arena/HorizonArena.cs): black walls, the bent light that runs
along their edges and sinks down their faces, its disc burning outside, stars under a glass floor, blocks of black glass with star trails in them. All of
it is light, so nothing is modelled: each picture is painted here by the mockup's own rules (../ArenaMockup/void_looks.py, `horizon`).
Usage: ../.venv/bin/python horizon.py [out file]     (../build.sh horizon runs it; about 20 seconds)

The light flows: edge, band, rim and disc are LONG units that carry on into themselves, and LAP more of the same, so the game can slide them along (`Flow`).
The game adds them to what's there: black is nothing."""
import functools
import math
import numpy as np
from bake import EDGE, file, kit

LONG, LAP = 504., 36.          # 7 panels, and half a one: the longest stretch the game lays at once
HEAT = [(0, (1., .95, .86)), (.12, (1., .84, .62)), (.30, (1., .50, .60)), (.55, (.70, .28, .95)), (.80, (.36, .16, .82)), (1., (.17, .08, .48))]  # (the boss's own disc, ../singularity.py)


# --- painting -------------------------------------------------------------------------------------------------------------------------------

def grid(w, h, px):
    """Each pixel's place in units, x from the left and y from the top, the margin bake.py keeps round a piece included."""
    nx, ny = round(w * px) + 2 * EDGE, round(h * px) + 2 * EDGE
    return np.meshgrid((np.arange(nx) - EDGE + .5) / px, (np.arange(ny) - EDGE + .5) / px)


def lin(c):
    c = np.asarray(c, float)
    return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def heat(k):
    """The disc's colour, 0 white hot to 1 violet embers, as light."""
    k = np.clip(k, 0, 1)
    return np.stack([np.interp(k, [a for a, _ in HEAT], lin([c[i] for _, c in HEAT])) for i in range(3)], -1)


def shown(light):
    """Light as the screen shows it: the brightest rolls off to white."""
    c = 1 - np.exp(-np.clip(light, 0, None) * 1.25)
    c = c + (c.max(-1, keepdims=True) - c) * np.clip(light.max(-1, keepdims=True) - 1.2, 0, 2.4) * .28
    return (np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055) * 255).clip(0, 255).round().astype(np.uint8)


def noise(x, y, over, cells, seed):
    """Smooth -1..1 over the plane, the same again every `over` (x, y), `cells` of it that way each."""
    (ox, oy), (nx, ny) = over, cells
    way = np.random.default_rng(seed).random((ny, nx)) * 2 * math.pi
    u, v = x / ox * nx, y / oy * ny
    i, j = np.floor(u).astype(int), np.floor(v).astype(int)
    u, v = u - i, v - j
    at = lambda a, b: (lambda t: np.cos(t) * (u - a) + np.sin(t) * (v - b))(way[(j + b) % ny, (i + a) % nx])
    f = lambda t: t * t * t * (t * (t * 6 - 15) + 10)
    p, q = f(u), f(v)
    return ((at(0, 0) * (1 - p) + at(1, 0) * p) * (1 - q) + (at(0, 1) * (1 - p) + at(1, 1) * p) * q) * 1.5


def cloud(x, y, over, cells, seed, n=5, rough=.55):
    """Noise on finer noise, about -1..1."""
    return sum(noise(x, y, over, (cells[0] << k, cells[1] << k), seed + k) * rough ** k for k in range(n))


def step(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def flow(x, u, seed):
    """How bright the light runs: long threads along the wall, `u` units across them, and slow bright stretches."""
    slow = .5 + .5 * noise(x, u * 0, (LONG, 1.), (4, 1), 90)
    thread = .5 + .5 * noise(x, u, (LONG, 64.), (9, 54), seed)
    fine = .5 + .5 * noise(x, u, (LONG, 64.), (15, 150), seed + 1)
    return (.45 + 1.5 * slow ** 2.2) * (.35 + .9 * thread) * (.6 + .7 * fine)


# --- the light that runs --------------------------------------------------------------------------------------------------------------------

def edge():
    """Down a face, from the wall's top: the edge white hot, its light sinking down."""
    x, y = grid(LONG + LAP, 50, 3.75)
    y = np.maximum(y, 0)
    hot = 3.0 * step(y, 6.4, 3.2) * (.46 + .50 * flow(x, y * 0, 3)) * (.86 + .14 * np.cos(y * 1.1))
    under = np.clip(y - 4.5, 0, None)
    sink = (1.15 * np.exp(-under / 3.4) + .17 * np.exp(-under / 11.)) * step(y, 3., 6.) * flow(x, y * .20, 11)
    return shown(hot[..., None] * heat(.075 + .022 * y) + (sink * step(y, 50, 36))[..., None] * heat(.18 + np.minimum(.64, under / 30)))


def mirror():
    """The same edge in the floor: out of focus."""
    x, y = grid(LONG + LAP, 50, 1.5)
    k = .036 * np.exp(-((y - 17) / 9.) ** 2) * step(y, 0, 9) * (.35 + .5 * flow(x, y * 0, 3))
    return shown(k[..., None] * heat(np.array(.52)))


def laid(wide, far, power, seed, fade):
    """On a top, from the open edge in."""
    x, y = grid(LONG + LAP, far, 3.75)
    y = np.maximum(y, 0)
    q = np.clip(y / wide, 0, 1)
    broken = .25 + 1.5 * step(noise(x, y, (LONG, 64.), (6, 40 if wide > 20 else 70), seed + 5), -.75, .75)
    k = power * (1 - q) ** fade * flow(x, y * (.55 if wide > 20 else 1.1), seed) * broken + 2.2 * np.exp(-(y / 1.1) ** 2) * (.4 + .5 * flow(x, y * 0, 3))
    return shown(k[..., None] * heat(.18 + .68 * q))


def disc():
    """The disc, from its near edge out: a thin bright ring, then threads cooling to violet. Four times as big in the game."""
    x, y = grid((LONG + LAP) / 2, 140, 3.75)
    x, q = x * 2, np.clip(y / 140, 0, 1)
    f = .5 + .5 * cloud(x, y + 2.5 * noise(x, y, (LONG, 160.), (3, 4), 32), (LONG, 160.), (2, 22), 31, 5, .64)
    thread = step(f, .28, .80) ** 1.5
    k = (1 - q) ** 1.9 * (1.35 * thread + .16) * step(y, 1, 7) + 1.5 * np.exp(-((y - 2.4) / 1.1) ** 2) * (.35 + .8 * f)
    return shown((k * step(q, 1., .8))[..., None] * heat(np.where(y < 5, .08 + .034 * y, .25) + .72 * np.clip(q ** .75 + (.5 - f) * .22, 0, 1)))


# --- walls and floor ------------------------------------------------------------------------------------------------------------------------

def arcs(x, y, out, n, w, h, seed, power, wrap=None):
    """The stars behind, drawn out into thin arcs."""
    rng = np.random.default_rng(seed)
    for _ in range(n):
        s, z, half = rng.uniform(0, w), rng.uniform(.18 * h, .86 * h), rng.uniform(5, 22) * min(1, w / 90)
        d = x - s
        if wrap:
            d = (d + wrap / 2) % wrap - wrap / 2
        near = np.abs(d) < half
        fat = .20 + .22 * rng.random()
        line = np.exp(-((y - z + .008 * d * d) / fat) ** 2) * np.sqrt(np.clip(1 - (d / half) ** 2, 0, 1)) * near
        out += (line * power * rng.uniform(.5, 1.))[..., None] * lin([(.80, .88, 1.), (.66, .60, 1.), (1., .80, .72)][int(rng.integers(3))])


@functools.lru_cache
def wall():
    """A face without its edge's light: black glass, a few stars smeared across it, the thin line it stands on."""
    x, y = grid(LONG, 72, 4)
    k = .5 + .5 * cloud(x, y, (LONG, 144.), (5, 3), 51, 4)
    out = np.stack([.0008 + .0014 * k, .0006 + .0010 * k, .0020 + .0042 * k], -1)
    arcs(x, y, out, 17, LONG, 72, 5, .62, LONG)
    out += (np.exp(-((y - 71.2) / .7) ** 2) * 1.1 + np.exp(-(72 - y).clip(0) / 3.) * .02)[..., None] * lin((.56, .40, 1.))
    return shown(out)


def top():
    x, y = grid(72, 72, 1)
    return shown(np.ones(x.shape + (3,)) * np.array((.0009, .0007, .0022)))


def ground():
    """Dark glass, thin cloud and stars far under it."""
    x, y = grid(LONG, LONG, 2.5)
    o = (LONG, LONG)
    big, band = .5 + .5 * cloud(x + 22 * noise(x, y, o, (5, 5), 71), y + 22 * noise(x, y, o, (5, 5), 72), o, (3, 3), 61, 6), .5 + .5 * noise(x, y, o, (2, 2), 73)
    rose = step(noise(x, y, o, (3, 2), 74), .0, .55)[..., None]
    k = (step(big, .40, .92) * (.25 + .9 * step(band, .25, .75)))[..., None]
    out = lin((.036, .046, .096)) * .95 + k * (lin((.13, .29, .48)) * (1 - rose) + lin((.36, .20, .50)) * rose) * .62
    rng = np.random.default_rng(7)
    px = 2.5
    for n, size, power in ((95, .62, 1.5), (380, .46, .62), (900, .40, .20)):
        for _ in range(n):
            sx, sy, s, p = rng.uniform(0, LONG), rng.uniform(0, LONG), size * rng.uniform(.7, 1.25), power * rng.uniform(.3, 1.) ** 1.6
            tint = lin([(.95, .97, 1.), (.78, .87, 1.), (.62, .74, 1.), (1., .88, .80)][int(rng.integers(4))])
            for ax in (-LONG, 0, LONG):  # (one on the picture's edge is on the far one too)
                for ay in (-LONG, 0, LONG):
                    i, j = round((sx + ax) * px) + EDGE, round((sy + ay) * px) + EDGE
                    if -6 < i < x.shape[1] + 6 and -6 < j < x.shape[0] + 6:
                        a = np.s_[max(0, j - 5):max(0, j + 6), max(0, i - 5):max(0, i + 6)]
                        out[a] += (p * np.exp(-((x[a] - sx - ax) ** 2 + (y[a] - sy - ay) ** 2) / s ** 2))[..., None] * tint
    return shown(out)


def rings():
    """A quarter of how space bends round the middle: thin rings, closer the nearer it is (its corner, top left, is the middle)."""
    x, y = grid(350, 350, 2.5)
    r = np.hypot(np.abs(x), np.abs(y))
    at = [(104.6, .85, 1.)] + [(50, .5, .50), (74, .5, .50)] + [(104. * 1.27 ** k, .5, .50 - .045 * k) for k in range(1, 5)]
    k = sum(p * np.exp(-((r - q) / w) ** 2) for q, w, p in at)
    return (np.repeat(k[..., None], 3, -1).clip(0, 1) * 255).round().astype(np.uint8)


# --- blocks of black glass ------------------------------------------------------------------------------------------------------------------

def lines(x, y, w, h, wide):
    """How near the rim of a w by h face."""
    d = np.minimum(np.minimum(x, w - x), np.minimum(y, h - y))
    return np.exp(-((d - wide * .5).clip(0) / (wide * .42)) ** 2), np.exp(-d.clip(0) / 5.)


def block(w, h, seed, heavy, lid):
    """A side, or the top with a night's stars turning in it; a heavy one bound in the hole's own light (no hole in it: that would read as a well)."""
    x, y = grid(w, h, 6)
    rim, glow = lines(x, y, w, h, 2. if heavy else 1.3)
    out = np.ones(x.shape + (3,)) * np.array((.0014, .0016, .0042)) * (1.6 if lid else 1.)
    tint = heat(np.array(.13)) if heavy else lin((.50, .68, 1.))
    out += (rim * (1.7 if heavy else 1.05) + glow * (.05 if heavy else .018))[..., None] * tint
    if heavy:  # bound twice
        far = np.minimum(np.minimum(x, w - x), np.minimum(y, h - y))
        out += ((np.exp(-((far - 5.2) / .55) ** 2) * 1.1 + np.exp(-np.abs(far - 5.2) / 1.6) * .05) * (far < 20))[..., None] * tint
    if not lid:
        arcs(x, y, out, 5, w, h, seed, .5)
        return shown(out)
    rng = np.random.default_rng(seed)
    r, a = np.hypot(x - w / 2, y - h / 2), np.arctan2(y - h / 2, x - w / 2)
    for k in range(15):
        q, at, long = 2.4 + (13. if heavy else 15.6) * (k + .6 * rng.random()) / 15, rng.uniform(0, 2 * math.pi), rng.uniform(.65, 1.25)
        d = np.abs((a - at + math.pi) % (2 * math.pi) - math.pi)
        line = np.exp(-((r - q) / rng.uniform(.26, .44)) ** 2) * step(d, long, long * .55)
        out += (line * rng.uniform(.8, 2.2))[..., None] * lin([(.86, .92, 1.), (.62, .76, 1.), (1., .84, .72)][int(rng.integers(3))])
    out += (np.exp(-(r / .7) ** 2) * 1.1)[..., None] * lin((.86, .92, 1.))
    return shown(out)


# name: how it's painted, its size in units, pixels a unit, its kind (0: a picture; 1: how much of it there is, in any colour)
PIECES = {
    'edge': (edge, LONG + LAP, 50, 3.75, 0),
    'mirror': (mirror, LONG + LAP, 50, 1.5, 0),
    'band': (lambda: laid(11.5, 13, 2.3, 21, 1.8), LONG + LAP, 13, 3.75, 0),
    'rim': (lambda: laid(34, 36, 2.6, 41, 1.7), LONG + LAP, 36, 3.75, 0),
    'disc': (disc, (LONG + LAP) / 2, 140, 3.75, 0),
    'ground': (ground, LONG, LONG, 2.5, 0),
    'rings': (rings, 350, 350, 2.5, 1),
    'top': (top, 72, 72, 1, 0),
    'heavytop': (lambda: block(48, 48, 25, True, True), 48, 48, 6, 0),
    'heavyside': (lambda: block(48, 34, 26, True, False), 48, 34, 6, 0),
}
for i in range(7):  # (each a panel of it)
    PIECES['wall%d' % i] = (lambda i=i: wall()[:, i * 72 * 4:(i + 1) * 72 * 4 + 2 * EDGE], 72, 72, 4, 0)
for i in range(2):
    PIECES['blocktop%d' % i] = (lambda i=i: block(44, 44, 21 + i, False, True), 44, 44, 6, 0)
    PIECES['blockside%d' % i] = (lambda i=i: block(44, 34, 23 + i, False, False), 44, 34, 6, 0)

if __name__ == '__main__':
    kit(PIECES, file('Horizon'))

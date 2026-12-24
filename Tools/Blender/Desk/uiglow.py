"""What the game draws on its UI over today's desk (no bloom in the built-in pipeline), at DeskScene.cs's camera: the overhead cone
(DeskLightCone.cs), the light bar's halo (DeskRack.cs), the slot's halo and ray (DeskLedGlow.cs). Usage: uiglow.py <render.png> <out.png>."""
import colorsys, math, sys
import numpy as np
from PIL import Image, ImageDraw

HUE = .535
LED, BAR = colorsys.hsv_to_rgb(HUE, .72, 1), colorsys.hsv_to_rgb(HUE, .7, 1)
im = np.asarray(Image.open(sys.argv[1]).convert('RGB'), np.float32) / 255
h, w = im.shape[:2]
K = w / 1280
TV = math.tan(math.radians(20))
look = np.array([0, -.05, -.4])
d = np.array([0, .5, -1]) / math.hypot(.5, 1)
pos = look + d * 4 / TV
f = -d
r = np.cross([0, 1, 0], f); r /= np.linalg.norm(r)
u = np.cross(f, r)


def at(x, y, z):
    v = np.array([x, y, z], float) - pos
    k = max(.01, v @ f) * TV
    return ((v @ r / (k * 16 / 9) + 1) / 2 * w, (1 - v @ u / k) / 2 * h)


def over(a, c):
    global im
    im = im * (1 - a[..., None]) + np.array(c, np.float32) * a[..., None]


Y, X = np.mgrid[0:h, 0:w].astype(np.float32)


def radial(cx, cy, rw, rh, c, a):
    over(np.clip(1 - np.hypot((X - cx) / rw, (Y - cy) / rh), 0, 1) * a, c)


# the cone: the hull of its apex and the circle it lights
R = 9 * math.tan(math.radians(18))
pts = sorted([at(0, 9, -1.9)] + [at(math.cos(a) * R, 0, -1.9 + math.sin(a) * R) for a in (i * math.pi / 16 for i in range(32))])
def half(p):
    o = []
    for q in p:
        while len(o) > 1 and (o[-1][0] - o[-2][0]) * (q[1] - o[-2][1]) - (o[-1][1] - o[-2][1]) * (q[0] - o[-2][0]) <= 0:
            o.pop()
        o.append(q)
    return o[:-1]
hull = half(pts) + half(pts[::-1])
m = Image.new('L', (w, h), 0)
ImageDraw.Draw(m).polygon(hull, fill=255)
y0, y1 = max(min(p[1] for p in hull), -40 * K), min(max(p[1] for p in hull), h + 40 * K)
t = np.clip((Y - y0) / (y1 - y0), 0, 1)
over(np.asarray(m, np.float32) / 255 * (.13 * (1 - t) ** 2 + .02 * (1 - t)), (.82, .93, 1))
# the slot: its halo, then the ray in slices and bands
l0, r0 = at(-.32, .4, -1.48), at(.32, .4, -1.48)
sw = r0[0] - l0[0]
radial((l0[0] + r0[0]) / 2, l0[1], sw * .7, sw * .12, LED, .35)
S = Image.new('L', (w * 2, h * 2), 0)
D = ImageDraw.Draw(S)
lerp = lambda a, b, k: a + (b - a) * k
def ray(a, k):
    p = at((a * 2 - 1) * lerp(.32, 1.05, k), lerp(.4, .18, k), lerp(-1.48, -2.35, k))
    return p[0] * 2, p[1] * 2
for i in range(28):
    um = (i + .5) / 28 * 2 - 1
    e = max(0, 1 - abs(um)) ** .6 * (.75 + .25 * math.sin(um * 22 + 1.3) * math.sin(um * 9))
    for b in range(20):
        D.polygon([ray(i / 28, b / 20), ray((i + 1) / 28, b / 20), ray((i + 1) / 28, (b + 1) / 20), ray(i / 28, (b + 1) / 20)], fill=round(1500 * .16 * (1 - (b + .5) / 20) ** 1.8 * e))
over(np.asarray(S.resize((w, h), Image.BOX), np.float32) / 1500, LED)
# the light bar
b0, b1 = at(2.95, .1, -1.05), at(2.95, 1.8, -1.05)
bh, cy = abs(b0[1] - b1[1]), (b0[1] + b1[1]) / 2
radial(b0[0], cy, bh * .45, bh * .85, BAR, .34)
radial(b0[0], cy, bh * .12, bh * .62, BAR, .4)
Image.fromarray((np.clip(im, 0, 1) * 255).round().astype(np.uint8)).save(sys.argv[2])

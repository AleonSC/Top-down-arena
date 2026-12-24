"""The baked layers put together (bake.py's pictures): reading them, the bloom, haze and vignette the finished picture has, and its film
look (AgX) as the game's shader computes it. pack.py and check.py share this."""
import colorsys, json, os
import numpy as np
import OpenEXR
from PIL import Image

ORDER = ['room', 'stand', 'things', 'kb', 'keys']            # back to front
TV = np.tan(np.radians(20))


LOOK = np.array([0, -.05, -.4])                              # DeskScene.cs's camera at rest: DeskLook, DeskDir
DIR = np.array([0, .5, -1]) / np.hypot(.5, 1)
EYE = LOOK + DIR * 4 / TV
BAR = (2.95, .1, -1.05), (2.95, 1.8, -1.05)                  # the light bar's ends (DeskRack.cs's DeskBarAt, BarH)


def basis():
    f = -DIR
    r = np.cross([0, 1, 0], f)
    r = r / np.linalg.norm(r)
    return f, r, np.cross(f, r)


def grid(window, w, h):
    x0, x1, y0, y1 = window
    return np.meshgrid((np.arange(w) + .5) / w * (x1 - x0) + x0, y1 - (np.arange(h) + .5) / h * (y1 - y0))


def led(hue, s=.8):
    """The picked hue as light (DeskLed(.8), linear)."""
    c = np.array(colorsys.hsv_to_rgb(hue, s, 1), np.float32)
    return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def read(path):
    ch = OpenEXR.File(path).channels()
    return next(np.array(c.pixels, np.float32) for k, c in ch.items() if 'Combined' in k)


def load(work):
    meta = json.load(open(os.path.join(work, 'layers.json')))
    out = {}
    for k, m in meta.items():
        out[k] = dict(lamp=read(os.path.join(work, k + '_lamp.exr')), led=read(os.path.join(work, k + '_led.exr')), window=m['window'])
    return out


def crop(img, window, to, size):
    """A layer's picture as seen in another window (both on the plane one unit from the camera; rows run down)."""
    h, w = img.shape[:2]
    x0, x1, y0, y1 = window
    sx, sy = w / (x1 - x0), h / (y1 - y0)
    box = ((to[0] - x0) * sx, (y1 - to[3]) * sy, (to[1] - x0) * sx, (y1 - to[2]) * sy)
    small = min(sx * (to[1] - to[0]) / size[0], 9) > 1.2
    out = np.zeros((size[1], size[0], img.shape[2]), np.float32)
    xs = (np.arange(size[0]) + .5) / size[0] * (box[2] - box[0]) + box[0] - .5
    ys = (np.arange(size[1]) + .5) / size[1] * (box[3] - box[1]) + box[1] - .5
    if small:  # average first
        k = max(1, int(round(sx * (to[1] - to[0]) / size[0])))
        if k > 1:
            hh, ww = h // k * k, w // k * k
            img = img[:hh, :ww].reshape(hh // k, k, ww // k, k, -1).mean((1, 3))
            xs, ys = (xs + .5) / k - .5, (ys + .5) / k - .5
            h, w = img.shape[:2]
    ix, iy = np.floor(xs).astype(int), np.floor(ys).astype(int)
    fx, fy = (xs - ix)[None, :, None], (ys - iy)[:, None, None]
    ok = ((xs > -1) & (xs < w))[None, :, None] * ((ys > -1) & (ys < h))[:, None, None]
    g = lambda j, i: img[np.clip(j, 0, h - 1)][:, np.clip(i, 0, w - 1)]
    out[:] = ((g(iy, ix) * (1 - fx) + g(iy, ix + 1) * fx) * (1 - fy) + (g(iy + 1, ix) * (1 - fx) + g(iy + 1, ix + 1) * fx) * fy) * ok
    return out


def blur(a, s):
    k = max(1, int(s / 4))
    h, w = a.shape[:2]
    hh, ww = max(1, h // k), max(1, w // k)
    r = int(3 * s / k) + 1
    g = np.exp(-.5 * (np.arange(-r, r + 1) / (s / k)) ** 2)
    g /= g.sum()
    out = []
    for i in range(a.shape[2]):
        x = np.asarray(Image.fromarray(a[..., i]).resize((ww, hh), Image.BOX))
        for ax in (0, 1):
            p = np.pad(x, ((r, r), (0, 0)) if ax == 0 else ((0, 0), (r, r)), 'edge')
            m = x.shape[ax]
            x = sum(g[j] * (p[j:j + m] if ax == 0 else p[:, j:j + m]) for j in range(len(g)))
        out.append(np.asarray(Image.fromarray(x.astype(np.float32)).resize((w, h), Image.BICUBIC)))
    return np.stack(out, -1)


IN = np.array([[.5973, .3005, .1022], [.1166, .7655, .1179], [.1002, .1822, .7176]], np.float32)
OUT = np.array([[1.7221, -.5595, -.1627], [-.2066, 1.2236, -.0170], [-.2005, -.2518, 1.4523]], np.float32)


def film(rgb):
    """Blender's AgX, Medium High Contrast, as Desk.shader has it (fitted: within .012 for greys, .007 on average for colours)."""
    u = np.maximum(rgb @ IN.T, 1e-7) ** .85205
    y = np.clip(1.03214 * (u / (u + .19105)) ** 1.35046, 0, 1)
    return np.clip(np.maximum(y ** 2.2 @ OUT.T, 0) ** (1 / 2.2), 0, 1)


def over(base, a):
    return base * (1 - np.clip(a[..., 3:4], 0, 1)) + a[..., :3]


def finish(L, hue=.535, wide=2400):
    """The whole picture's own touches, put into every layer's picture in place: a little haze far off, the glow round what's bright (worked
    out on the picture with all its layers on, at the usual hue), and darker corners. Two lights: rgb of each keeps its own share."""
    room = L['room']
    f, r, u = basis()
    h, w = room['lamp'].shape[:2]
    x, y = grid(room['window'], w, h)
    d = f + r * x[..., None] + u * y[..., None]
    with np.errstate(divide='ignore'):
        far = np.minimum(np.where(d[..., 1] < 0, (-5 - EYE[1]) / d[..., 1], 1e9), (7 - EYE[2]) / d[..., 2])  # the floor, or the servers' fronts
    m = np.clip((far - 11) / 14, 0, 1)[..., None] * .12
    for k, add in (('lamp', 0.), ('led', .05)):
        room[k][..., :3] = room[k][..., :3] * (1 - m) + add * m
    x0, x1, y0, y1 = win = room['window']
    size = (wide, int(round(wide * (y1 - y0) / (x1 - x0))))
    full = {}
    for k in ('lamp', 'led'):
        c = np.zeros((size[1], size[0], 3), np.float32)
        for n in ORDER[:3] + ['kb', 'keys', 'panes', 'front']:
            c = over(c, crop(L[n][k], L[n]['window'], win, size))
        full[k] = c
    top = (full['lamp'] + full['led'] * led(hue)).max(-1, keepdims=True)
    hot = np.clip((top - .8) / 1.2, 0, 1) * np.minimum(1, 14 / np.maximum(top, 1e-6))
    px, py = grid(win, *size)
    (ax, ay), (bx, by) = (((np.array(p) - EYE) @ r / ((np.array(p) - EYE) @ f), (np.array(p) - EYE) @ u / ((np.array(p) - EYE) @ f)) for p in BAR)
    k = np.clip((py - ay) / (by - ay), 0, 1)
    hot *= (np.hypot(px - ax - (bx - ax) * k, py - ay - (by - ay) * k) > .01)[..., None]  # not the light bar's: in front of the far room, its glow must move with it (the game draws it)
    dot = wide / (x1 - x0) * (2 * TV * 16 / 9) / 1920
    glow = {k: sum(w * blur(full[k] * hot, s * dot) for w, s in ((.10, 5), (.055, 18), (.035, 60))) for k in full}
    for n, a in L.items():
        h, w = a['lamp'].shape[:2]
        px, py = grid(a['window'], w, h)
        d = np.hypot(px / (2 * TV * 16 / 9) * 1.1, .5 - py / (2 * TV) - .46)
        a['dark'] = (1 - .45 * np.clip((d - .28) / .5, 0, 1) ** 1.6)[..., None]
        if n in ORDER:
            for k in glow:
                a[k][..., :3] += crop(glow[k], win, a['window'], (w, h)) * np.clip(a[k][..., 3:4], 0, 1)
        if n == 'room':  # gone by the picture's edge: only the first look, from far off, sees past it
            e = np.minimum(np.minimum(px - x0, x1 - px), np.minimum(py - y0, y1 - py))
            a['dark'] = a['dark'] * np.clip(e / .06, 0, 1)[..., None]
        for k in ('lamp', 'led'):
            a[k][..., :3] *= a['dark']
    return L


def picture(L, hue, window, size, extra=('panes', 'front')):
    c = np.zeros((size[1], size[0], 3), np.float32)
    for n in ORDER + list(extra):
        a = crop(L[n]['lamp'], L[n]['window'], window, size)
        b = crop(L[n]['led'], L[n]['window'], window, size)
        a[..., :3] += b[..., :3] * led(hue)
        c = over(c, a)
    return film(c)

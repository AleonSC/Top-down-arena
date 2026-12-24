"""The desk mockup's finish: a little haze with distance, bloom round the lights, a vignette, then Blender's AgX look.
Usage: post.py <in.exr> <out.png>   HAZE, BLOOM, EXPO, HUE, PLAIN=1 (no haze or bloom: how the game draws today)."""
import colorsys, os, sys
import numpy as np
import bpy, OpenEXR
from PIL import Image

E = os.environ.get
src, out = sys.argv[1], sys.argv[2]
ch = OpenEXR.File(src).channels()
rgb = mist = None
for k, c in ch.items():
    a = np.asarray(c.pixels, np.float32)
    if 'Combined' in k and a.ndim == 3:
        rgb = a[..., :3]
    elif 'Mist' in k:
        mist = a if a.ndim == 2 else a[..., 0]
if rgb is None:
    get = lambda s: np.asarray(next(v for k, v in ch.items() if k.endswith('Combined.' + s)).pixels, np.float32)
    rgb = np.stack([get(s) for s in 'RGB'], -1)
h, w = rgb.shape[:2]
plain = E('PLAIN') == '1'


def blur(a, s):
    """A gaussian blur, done small when it's wide."""
    k = max(1, int(s / 4))
    hh, ww = max(1, h // k), max(1, w // k)
    ims = []
    for i in range(3):
        im = Image.fromarray(a[..., i], 'F').resize((ww, hh), Image.BOX)
        x = np.asarray(im)
        r = int(3 * s / k) + 1
        g = np.exp(-.5 * (np.arange(-r, r + 1) / (s / k)) ** 2)
        g /= g.sum()
        x = np.apply_along_axis(lambda v: np.convolve(np.pad(v, r, 'edge'), g, 'valid'), 0, x)
        x = np.apply_along_axis(lambda v: np.convolve(np.pad(v, r, 'edge'), g, 'valid'), 1, x)
        ims.append(np.asarray(Image.fromarray(x.astype(np.float32), 'F').resize((w, h), Image.BICUBIC)))
    return np.stack(ims, -1)


if not plain:
    led = np.array(colorsys.hsv_to_rgb(float(E('HUE', '.535')), .8, 1), np.float32) ** 2.2
    if mist is not None:
        m = np.clip(mist, 0, 1)[..., None] * float(E('HAZE', '.12'))
        rgb = rgb * (1 - m) + led * .05 * m
    k = float(E('BLOOM', '1'))
    hot = np.minimum(rgb, 14.) * np.clip((rgb.max(-1, keepdims=True) - .8) / 1.2, 0, 1)
    u = w / 1920
    rgb = rgb + k * (.10 * blur(hot, 5 * u) + .055 * blur(hot, 18 * u) + .035 * blur(hot, 60 * u))
    y, x = np.mgrid[0:h, 0:w]
    d = np.hypot((x / w - .5) * 1.1, (y / h - .46))
    rgb = rgb * (1 - .45 * np.clip((d - .28) / .5, 0, 1) ** 1.6)[..., None]
    rgb = rgb + np.random.default_rng(1).normal(0, .0016, (h, w, 1)) * (1 - np.clip(rgb.max(-1, keepdims=True), 0, 1))
S = bpy.context.scene
S.view_settings.view_transform = 'Standard' if plain else 'AgX'
S.view_settings.look = 'None' if plain else 'AgX - Medium High Contrast'
S.view_settings.exposure = float(E('EXPO', '0'))
im = bpy.data.images.new('p', w, h, float_buffer=True, alpha=False)
im.colorspace_settings.name = 'Linear Rec.709'
px = np.ones((h, w, 4), np.float32)
px[..., :3] = np.maximum(rgb, 0)[::-1]
im.pixels.foreach_set(px.ravel())
S.render.image_settings.file_format = 'PNG'
S.render.image_settings.color_mode = 'RGB'
im.save_render(out, scene=S)

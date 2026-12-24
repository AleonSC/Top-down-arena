"""The game's neon edge: a lit line round each figure's outline, under the figures in front of it, and its light on the air behind."""
import numpy as np
from PIL import Image
from scipy.ndimage import distance_transform_edt, gaussian_filter


def edge(path, mask, edges, width=2.2, glow=.55, out=None):
    """edges: a colour for each figure (0-1), in the mask's order; width: the line's, for a picture 1000 px tall."""
    im = np.asarray(Image.open(path).convert('RGB'), np.float32) / 255
    h, w = im.shape[:2]
    m = np.asarray(Image.open(mask).convert('RGBA'), np.float32)
    ids = np.where(m[..., 3] > 127, np.round(m[..., 0] / 255 * 32), 0).astype(int)
    k = ids.shape[0] / h
    W = width * h / 1000 * k
    any_ = ids > 0
    line = np.zeros(ids.shape + (3,), np.float32)
    al = np.zeros(ids.shape, np.float32)
    halo = np.zeros_like(line)
    for i, c in enumerate(edges):
        me = ids == i + 1
        if not me.any():
            continue
        d = distance_transform_edt(~me)
        a = np.clip(W + .5 - d, 0, 1) * ~me
        # over the floor and the figures behind it, never over those in front (the last of the list stands nearest)
        front = np.isin(ids, np.arange(i + 2, len(edges) + 1))
        a = a * ~front
        c = np.asarray(c, np.float32)
        line = line * (1 - a[..., None]) + (c * .82 + .18) * a[..., None]
        al = np.maximum(al, a)
        halo += (gaussian_filter(me.astype(np.float32), W * 5) * .6 + gaussian_filter(me.astype(np.float32), W * 16) * .5)[..., None] * c
    small = lambda q: q.reshape(h, int(k), w, int(k), -1).mean((1, 3))
    al, line, halo, inside = small(al), small(line), small(halo), small(any_.astype(np.float32))
    im = im + halo * glow * .5 * (1 - inside) * (1 - im)
    im = im * (1 - al) + np.where(al > 0, line, 0)
    # a little bloom, and the corners darker
    bright = np.clip(im - .78, 0, 1)
    im = im + sum(gaussian_filter(bright, (s * h / 1000, s * h / 1000, 0)) * q for s, q in ((4, .5), (14, .4)))
    y, x = np.mgrid[0:h, 0:w]
    r = np.hypot((x / w - .5) * 1.1, y / h - .5)
    im = im * (1 - .5 * np.clip(r - .32, 0, 1) ** 1.3)[..., None]
    Image.fromarray((np.clip(im, 0, 1) * 255 + .5).astype(np.uint8)).save(out or path)

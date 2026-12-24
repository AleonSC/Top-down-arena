"""The desk mockup's pictures (out/tex): the key faces, the desk top's circuit traces, the phone's hue ring, the disks' labels and the
monitor's glass, from the game's own fonts, colours and Tools/Preview renders. Usage: textures.py <folder with standby.png menu.png who2d.png> <out>."""
import json, math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
FONTS = os.path.join(HERE, '..', '..', '..', 'Assets', 'Resources', 'Fonts')
GOLD, RED, AMBER, TEAL, BLUE, INK = (255, 204, 89), (235, 84, 92), (255, 181, 71), (89, 217, 232), (102, 163, 255), (150, 172, 205)
CODE = {'g': GOLD, 'r': RED, 'a': AMBER, 'n': TEAL, 'b': BLUE}

# the keyboard exactly as DeskScene.cs lays it out: legend|width|action|colour, "-|gap" for a space
ROWS = [
    ['ESC|1|QUIT|r', '-|1', 'F1', 'F2', 'F3', 'F4', '-|0.5', 'F5', 'F6', 'F7', 'F8', '-|0.5', 'F9', 'F10', 'F11', 'F12'],
    ['`', '1', '2', '3', '4', '5', '6', '7', '8', '9', '0', '-', '=', 'BKSP|2'],
    ['TAB|1.5', 'Q', 'W', 'E', 'R', 'T', 'Y', 'U', 'I', 'O', 'P', '[', ']', '\\|1.5'],
    ['CAPS|1.75', 'A', 'S', 'D', 'F', 'G', 'H', 'J', 'K', 'L', ';', "'", 'ENTER|2.25|LOAD DISK|g'],
    ['SHIFT|2.25', 'Z', 'X', 'C', 'V', 'B', 'N|1|NEW DISK|b', 'M', ',', '.', '/', 'SHIFT|2.75'],
    ['CTRL|1.25', 'WIN|1.25', 'ALT|1.25', '|6.25|LOAD DISK|b', 'ALT|1.25', 'FN|1.25', 'MENU|1.25', 'CTRL|1.25'],
]
SIDE = [('DEL|1|EJECT|a', 15.0, 1), ('▲|1|▲|n', 16.0, 4), ('◄|1|◄|n', 15.0, 5), ('▼|1|▼|n', 16.0, 5), ('►|1|►|n', 17.0, 5)]


def keys():
    """Every key: legend, width in units, action, colour, row, column."""
    out = []
    def add(s, row, col):
        f = s.split('|')
        out.append(dict(legend=f[0], w=float(f[1]) if len(f) > 1 else 1., act=f[2] if len(f) > 2 else None,
                        color=CODE[f[3]] if len(f) > 3 else None, row=row, col=col))
        return out[-1]['w']
    for r, row in enumerate(ROWS):
        c = 0.
        for s in row:
            if s.startswith('-|'):
                c += float(s[2:])
            else:
                c += add(s, r, c)
    for s, col, row in SIDE:
        add(s, row, col)
    return out


def font(name, size):
    return ImageFont.truetype(os.path.join(FONTS, name + '.ttf'), size)


def key_atlas(out):
    """The whole keyboard's legends in one picture laid out as the keyboard: colour, and alpha where the ink is."""
    u = 160
    im = Image.new('RGBA', (int(18.5 * u), int(6.35 * u)), INK + (0,))
    lay = np.array(im)
    for k in keys():
        y = (0 if k['row'] == 0 else k['row'] + .35) * u
        cell = Image.new('L', (int(k['w'] * u), u), 0)
        d = ImageDraw.Draw(cell)
        w, col = cell.width, k['color'] or INK
        if k['act'] and k['legend'] in '▲◄▼►' and k['legend']:
            a = {'▲': 0, '►': 90, '▼': 180, '◄': 270}[k['legend']]
            pts = [(math.sin(math.radians(a + t)) * 30 + w / 2, -math.cos(math.radians(a + t)) * 30 + u / 2) for t in (0, 130, 230)]
            d.polygon(pts, fill=255)
        elif k['act']:
            f = font('Rajdhani-Bold', 26 if w < 200 else 40)
            d.text((w / 2, u / 2 + (10 if k['legend'] else 0)), k['act'], font=f, fill=255, anchor='mm')
            if k['legend']:
                d.text((30, 26), k['legend'], font=font('Rajdhani-Bold', 28), fill=190, anchor='lt')
            d.rectangle([w / 2 - 20, u - 38, w / 2 + 20, u - 32], fill=255)
        elif k['legend']:
            big = len(k['legend']) < 3 and not k['legend'].startswith('F1') and not (k['legend'][0] == 'F' and len(k['legend']) == 2)
            d.text((34, 30), k['legend'], font=font('Rajdhani-Bold', 62 if big else 34), fill=255, anchor='lt')
        x0, y0 = int(k['col'] * u), int(y)
        m = np.array(cell)
        reg = lay[y0:y0 + u, x0:x0 + w]
        reg[..., :3] = col
        reg[..., 3] = np.maximum(reg[..., 3], m[:reg.shape[0], :reg.shape[1]])
    Image.fromarray(lay).save(os.path.join(out, 'keys.png'))
    json.dump(keys(), open(os.path.join(out, 'keys.json'), 'w'))


def desk_top(out, W=3072, H=1536):
    """The desk top (6.8 x 3.4): gunmetal in panels with etched circuit traces. R: tone, G: glow, B: height."""
    rnd = random.Random(11)
    n = np.random.default_rng(3)
    tone = np.full((H, W), 0.5, np.float32)
    grain = n.normal(0, 1, (H, W // 24)).repeat(24, 1)[:, :W]
    tone += grain * .035
    glow, high = Image.new('L', (W, H), 0), Image.new('L', (W, H), 160)
    dg, dh = ImageDraw.Draw(glow), ImageDraw.Draw(high)
    for x in (int(W * .25), int(W * .75)):  # panel seams
        dh.line([(x, 0), (x, H)], fill=30, width=7)
    dh.line([(0, int(H * .5)), (W, int(H * .5))], fill=30, width=7)
    step = 32
    used = set()
    def pad(x, y, b, r=11):
        dg.ellipse([x - r, y - r, x + r, y + r], outline=b, width=5)
        dh.ellipse([x - r, y - r, x + r, y + r], outline=90, width=5)
    for _ in range(64):  # traces: straight runs with 45 degree turns, ending on pads, in twos and threes like a real board's
        x, y = rnd.randrange(2, W // step - 2), rnd.randrange(2, H // step - 2)
        dirs = [(1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1)]
        d = rnd.randrange(0, 8, 2)
        b = rnd.choice([70, 105, 150, 200])
        pts = [(x, y)]
        for _ in range(rnd.randrange(3, 7)):
            run = rnd.randrange(2, 9) if d % 2 == 0 else rnd.randrange(1, 4)
            ok = True
            for _ in range(run):
                nx, ny = x + dirs[d][0], y + dirs[d][1]
                if (nx, ny) in used or not (1 < nx < W // step - 1 and 1 < ny < H // step - 1):
                    ok = False
                    break
                x, y = nx, ny
                used.add((x, y))
            pts.append((x, y))
            if not ok:
                break
            d = (d + rnd.choice([1, 7])) % 8
        if len(set(pts)) < 2:
            continue
        p = [(a * step, c * step) for a, c in pts]
        dg.line(p, fill=b, width=4, joint='curve')
        dh.line(p, fill=95, width=8, joint='curve')
        pad(*p[0], min(255, b + 50))
        pad(*p[-1], min(255, b + 50))
    im = np.stack([np.clip(tone * 255, 0, 255), np.array(glow, np.float32), np.array(high.filter(ImageFilter.GaussianBlur(1.2)), np.float32)], -1)
    Image.fromarray(im.astype(np.uint8)).save(os.path.join(out, 'desk.png'))


def phone(out, hue=.535, name='phone.png'):
    """The phone's screen: the hue ring with the picked hue marked (DeskPhone.cs)."""
    import colorsys
    w, h = 520, 1040
    im = Image.new('RGB', (w, h), (6, 8, 12))
    d = ImageDraw.Draw(im)
    c = (w / 2, h * .42)
    for i in range(360):
        rgb = tuple(int(255 * v) for v in colorsys.hsv_to_rgb(i / 360, .8, 1))
        d.pieslice([c[0] - 190, c[1] - 190, c[0] + 190, c[1] + 190], i - .6, i + 1.6, fill=rgb)
    d.ellipse([c[0] - 130, c[1] - 130, c[0] + 130, c[1] + 130], fill=(6, 8, 12))
    led = tuple(int(255 * v) for v in colorsys.hsv_to_rgb(hue, .72, 1))
    d.ellipse([c[0] - 70, c[1] - 70, c[0] + 70, c[1] + 70], fill=led)
    a = hue * 2 * math.pi
    m = (c[0] + 160 * math.cos(a), c[1] + 160 * math.sin(a))
    d.ellipse([m[0] - 25, m[1] - 25, m[0] + 25, m[1] + 25], fill=(255, 255, 255))
    d.text((w / 2, h * .77), 'LED', font=font('Rajdhani-Bold', 64), fill=led, anchor='mm')
    d.rounded_rectangle([w / 2 - 70, h - 46, w / 2 + 70, h - 34], 6, fill=(90, 95, 105))
    im.save(os.path.join(out, name))


def glass(src, out):
    """The monitor's glass: the game's own screens with a phosphor's soft glow, scanlines and a darker rim."""
    for name in ('standby', 'menu'):
        im = Image.open(os.path.join(src, name + '.png')).convert('RGB').resize((2560, 1440), Image.LANCZOS)
        a = np.asarray(im, np.float32) / 255
        lin = a ** 2.2
        soft = np.asarray(im.filter(ImageFilter.GaussianBlur(14)), np.float32) / 255
        wide = np.asarray(im.filter(ImageFilter.GaussianBlur(60)), np.float32) / 255
        k = .5 if name == 'standby' else .2
        lin = lin + k * soft ** 2.2 + k * wide ** 2.2
        y, x = np.mgrid[0:1440, 0:2560].astype(np.float32)
        lines = .78 + .22 * np.cos(y / 6. * 2 * np.pi)
        u, v = x / 2560 * 2 - 1, y / 1440 * 2 - 1
        rim = np.clip(1.12 - .42 * (np.abs(u) ** 5 + np.abs(v) ** 5), 0, 1)
        lin *= (lines * rim)[..., None]
        Image.fromarray((np.clip(lin, 0, 1) ** (1 / 2.2) * 255).astype(np.uint8)).save(os.path.join(out, name + '_glass.png'))


def labels(src, out):
    """The paper labels off the carousel's own disk art (DrawCarDisk): x, y, w, h on the 1280 x 720 canvas."""
    im = Image.open(os.path.join(src, 'who2d.png')).convert('RGB')
    k = im.width / 1280
    for name, (x, y, w, h) in dict(label0=(530, 353, 219, 143), label1=(839, 392, 131, 86), label2=(309, 392, 131, 86)).items():
        im.crop([int(v * k) for v in (x, y, x + w, y + h)]).resize((1314, 858), Image.LANCZOS).save(os.path.join(out, name + '.png'))
    for name, (x, y, w, h) in dict(disk0=(510, 262, 260, 260), disk1=(827, 338, 156, 156), disk2=(297, 338, 156, 156)).items():  # the whole faces, for today's rack
        im.crop([int(v * k) for v in (x, y, x + w, y + h)]).resize((520, 520), Image.LANCZOS).save(os.path.join(out, name + '.png'))


if __name__ == '__main__':
    src, out = sys.argv[1], sys.argv[2]
    os.makedirs(out, exist_ok=True)
    key_atlas(out); desk_top(out); phone(out); phone(out, .86, 'phone_pink.png'); glass(src, out); labels(src, out)

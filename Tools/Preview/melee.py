# melee.sh's frames (ShotMelee.cs) drawn with the game's shaders (gpu.py) and laid side by side: melee.py <picture> <w>x<h> <name>=<label> ...; run in out/
import glob, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)))); import gpu

to, size, rows = sys.argv[1], [int(x) for x in sys.argv[2].split('x')], [r.split('=', 1) for r in sys.argv[3:]]
card = gpu.Card(1280, 720, 2); bloom = gpu.Bloom(card.gl); w, h = size; bar = 34; made = []
for name, label in rows:
    row = []
    for f in sorted(glob.glob(name + '-[0-9]*.gpu')):
        px = bloom.draw(card.draw(os.path.abspath(f))); os.remove(f)
        x, y = (px.shape[1] - w) // 2, (px.shape[0] - h) // 2; row.append(px[y:y + h, x:x + w])
    if not row: sys.exit(name + ': no frames: ' + open(name + '.log').read()[-800:])
    if os.environ.get('ANIM'):  # (a loop a look too, at the game's speed when every 2nd frame is kept)
        im = [Image.fromarray(r) for r in row]; ms = [33] * (len(im) - 1) + [500]
        im[0].save(name + '.webp', save_all=True, append_images=im[1:], duration=ms, loop=0, quality=82); print('Tools/Preview/out/' + name + '.webp', len(im), 'frames')
        row = row[::max(1, len(row) // 6)][:6]
    made.append((label, np.hstack(row)))
wide = max(r.shape[1] for _, r in made); labels = any(l for l, _ in made); bar = bar if labels else 0
out = Image.new('RGB', (wide, len(made) * (h + bar)), (12, 14, 18)); d = ImageDraw.Draw(out)
font = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', 20) if os.path.exists('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf') else ImageFont.load_default()
for i, (label, r) in enumerate(made):
    d.text((12, i * (h + bar) + 6), label, fill=(240, 214, 140), font=font); out.paste(Image.fromarray(r), (0, i * (h + bar) + bar))
out.save(to); print('Tools/Preview/out/' + to, out.size)

# gunmock.sh's frames drawn with the game's shaders, as a looping clip and a strip of six: gunmock.py <name> <every>; run in out/
import glob, os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__)))); sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import gpu
name, every = sys.argv[1], int(sys.argv[2]); card = gpu.Card(1280, 720, 2); bloom = gpu.Bloom(card.gl); im = []
W, H = 960, 480
for f in sorted(glob.glob(name + '-[0-9]*.gpu')):
    px = bloom.draw(card.draw(os.path.abspath(f))); os.remove(f)
    x, y = (px.shape[1] - W) // 2 - 130, (px.shape[0] - H) // 2; im.append(Image.fromarray(px[y:y + H, x:x + W]))
if not im: sys.exit(name + ': no frames: ' + open(name + '.log').read()[-800:])
im[0].save(name + '.webp', save_all=True, append_images=im[1:], duration=round(every * 1000 / 60), loop=0, quality=80)
pick = [im[i * (len(im) - 1) // 5] for i in range(6)]
s = Image.new('RGB', (W * 2, H * 3))
for i, p in enumerate(pick): s.paste(p, (i % 2 * W, i // 2 * H))
s.save(name + '.png'); print('Tools/Preview/out/' + name, len(im), 'frames')

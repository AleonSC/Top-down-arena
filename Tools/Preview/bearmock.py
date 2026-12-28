# bearmock.sh's frames drawn with the game's shaders: <name>.mp4 and <name>.png, a contact sheet; run in out/
import glob, os, subprocess, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))) + '/Preview'); import gpu
name = sys.argv[1]; files = sorted(glob.glob(name + '-[0-9]*.gpu'))
if not files: sys.exit(name + ': no frames: ' + open(name + '.log').read()[-1500:])
card = gpu.Card(1280, 720, 2); bloom = gpu.Bloom(card.gl); row = []
for f in files:
    row.append(np.asarray(bloom.draw(card.draw(os.path.abspath(f))))[..., :3].astype('uint8'))
    for x in (f, f[:-4] + '.sheet', f[:-4] + '.bumps'):
        if os.path.exists(x): os.remove(x)
h, w = row[0].shape[:2]
p = subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', '%dx%d' % (w, h), '-r', '30', '-i', '-', '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '20', '-movflags', '+faststart', name + '.mp4'], stdin=subprocess.PIPE)
for r in row: p.stdin.write(r.tobytes())
p.stdin.close(); p.wait()
n = min(20, len(row)); out = Image.new('RGB', (480 * 4, 270 * ((n + 3) // 4)))
for i in range(n): out.paste(Image.fromarray(row[i * len(row) // n]).resize((480, 270)), (480 * (i % 4), 270 * (i // 4)))
out.save(name + '.png')
if os.environ.get('KEEP'): [Image.fromarray(r).save('%s-f%03d.png' % (name, i)) for i, r in enumerate(row)]
print(name, len(row), 'frames', w, h)

# katana.sh's frames (ShotKatana.cs) drawn with the game's shaders (gpu.py), into a video and a sheet each: katana.py <w>x<h> <name> ...; run in out/ (SS=1: a quick draft)
import glob, multiprocessing as mp, os, subprocess, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
W, H = [int(x) for x in sys.argv[1].split('x')]
FONT = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
card = bloom = None

def draw(f):
    global card, bloom
    if card is None:
        import gpu
        card = gpu.Card(1280, 720, int(os.environ.get('SS', '2'))); bloom = gpu.Bloom(card.gl)
    px = bloom.draw(card.draw(os.path.abspath(f))); os.remove(f)
    for more in ('.sheet', '.bumps'):  # (each frame's own copy of the arena's pictures)
        if os.path.exists(f[:-4] + more): os.remove(f[:-4] + more)
    x, y = [int(q) for q in os.environ['CROPAT'].split(',')] if 'CROPAT' in os.environ else ((px.shape[1] - W) // 2, (px.shape[0] - H) // 2)
    im = px[y:y + H, x:x + W]; out = f[:-4] + '.npy'; np.save(out, im); return out

if __name__ == '__main__':
    size = int(os.environ.get('SAYPX', '20')); font = ImageFont.truetype(FONT, size) if os.path.exists(FONT) else ImageFont.load_default()
    jobs = [(n, sorted(glob.glob(n + '-[0-9]*.gpu'))) for n in sys.argv[2:]]
    with mp.get_context('spawn').Pool(int(os.environ.get('JOBS', '4')), maxtasksperchild=1) as pool:  # (a new process each 20 frames: Mesa keeps memory for every one it draws)
        for name, files in jobs:
            if not files: sys.exit(name + ': no frames: ' + open(name + '.log').read()[-900:])
            steps = open(name + '.steps').read().split('\n'); made = pool.map(draw, files, chunksize=int(os.environ.get("CHUNK", "20"))); ims = []
            for f, s in zip(made, steps):
                im = Image.fromarray(np.load(f)); os.remove(f); d = ImageDraw.Draw(im); d.text((15, H - 15 - size), s, fill=(0, 0, 0), font=font); d.text((14, H - 16 - size), s, fill=(244, 240, 228), font=font); ims.append(im)
            cols = int(os.environ.get('SHEET', '6'))
            if cols:
                rows = (len(ims) + cols - 1) // cols; k = float(os.environ.get('SHEETK', '0.5')); w, h = int(W * k), int(H * k); sheet = Image.new('RGB', (cols * w, rows * h))
                for i, im in enumerate(ims): sheet.paste(im.resize((w, h), Image.LANCZOS), (i % cols * w, i // cols * h))
                sheet.save(name + '.png'); print('Tools/Preview/out/%s.png' % name, sheet.size)
            if not os.environ.get('ONLYSHEET'):
                p = subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', '%dx%d' % (W, H), '-r', os.environ.get('CLIPFPS', '60'), '-i', '-', '-c:v', 'libx264', '-crf', '19', '-preset', 'slow', '-pix_fmt', 'yuv420p', '-g', '20', '-movflags', '+faststart', name + '.mp4'], stdin=subprocess.PIPE)
                for im in ims: p.stdin.write(im.tobytes())
                p.stdin.close(); p.wait(); print('Tools/Preview/out/%s.mp4' % name, len(ims), 'frames')

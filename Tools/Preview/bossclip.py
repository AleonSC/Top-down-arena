# A captioned video of a boss's attacks in the 3D view (bossclip.sh says how to run it): each clip is a live fight that ShotBossClip.cs records
# frame by frame, gpu.py's card draws with the game's shaders, and ffmpeg puts together with a caption.
#   bossclip.py --draw <folder> <clip> <out.mp4 | folder> <WxH>   (its own step: draws a clip's recorded frames, deleting each one once drawn)
import glob, os, re, shutil, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, 'out')
FONTS = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Fonts')
COLOURS = [(255, 205, 90), (110, 175, 255), (255, 150, 70), (200, 140, 255), (120, 225, 160), (255, 90, 85)]  # a phase's (the last phase's: the last)
sys.path.insert(0, HERE)

def die(msg): print(msg, file=sys.stderr); sys.exit(1)

def draw(src, name, dest, size):
    import moderngl, numpy as np, gpu
    class Card(gpu.Card):  # gpu.py's card at any size with 4x multisampling, giving back what it frees (a clip is hundreds of frames)
        def __init__(s):
            super().__init__(1280, 720, 1); g = s.gl; g.gc_mode = 'auto'
            deep = g.depth_texture(size, samples=4); s.real = g.framebuffer(g.texture(size, 4, samples=4), deep); s.deep = g.framebuffer([], deep)
            s.flat = g.framebuffer(g.texture(size, 4)); s.had = {}
        def sheet(s, path, at):  # (kept, or it would be freed before it's drawn with; loaded again when it changes)
            b = open(path, 'rb').read()
            if b != s.had.get(at, (None, 0))[0]:
                im = Image.open(path).convert('RGB').transpose(Image.FLIP_TOP_BOTTOM); t = s.gl.texture(im.size, 3, im.tobytes()); t.build_mipmaps()
                t.filter = (moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR); t.anisotropy = 8.; t.repeat_x = t.repeat_y = False; s.had[at] = b, t
            s.had[at][1].use(at)
        def shot(s, path):
            real = s.real
            class Resolved:  # (draw() ends by reading the picture and averaging it in numpy: done on the card instead)
                def __getattr__(_, k): return getattr(real, k)
                def __setattr__(_, k, v): setattr(real, k, v)
                def read(_, components=3):
                    s.gl.copy_framebuffer(s.flat, real); s.got = s.flat.read(components=3); return bytes(1280 * 720 * 3)
            s.fbo = Resolved(); s.draw(path)
            return np.frombuffer(s.got, np.uint8).reshape(size[1], size[0], 3)[::-1]
    card, video = Card(), None
    if dest.endswith('.mp4'):
        video = subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', '%dx%d' % size, '-r', '30', '-i', '-', '-c:v', 'libx264',
                                  '-preset', 'ultrafast', '-crf', '10', '-threads', '1', '-pix_fmt', 'yuv420p', dest], stdin=subprocess.PIPE)
    for f in sorted(glob.glob(os.path.join(src, name + '-[0-9]*.gpu'))):
        im = card.shot(f)
        if video: video.stdin.write(im.tobytes())
        else: Image.fromarray(im).save(os.path.join(dest, os.path.basename(f)[:-4] + '.png'))
        for old in (f, f[:-4] + '.sheet', f[:-4] + '.bumps'):
            if os.path.exists(old): os.remove(old)
    if video:
        video.stdin.close()
        if video.wait(): die('ffmpeg failed on ' + dest)

def game(work, tag, clip, settings='', timeout=900):
    """Runs the preview with BOSSCLIP=clip; its report. Once more on a failure: under load the preview match can miss its start."""
    tmp = os.path.join(work, 'tmp-' + tag); os.makedirs(tmp, exist_ok=True)
    e = dict(os.environ, TMPDIR=tmp, GPU='1', VIEW='3d', HUDMODE='2', MAPVIEW='2,2,1', ZOOM='1.3', BOSSCLIP=clip, BOSSCLIPSET=settings)
    for _ in range(2):
        r = subprocess.run(['mono', 'shot.exe', tag, '5', '1', '2', 'hud'], cwd=work, env=e, capture_output=True, text=True, timeout=timeout)
        if r.returncode == 0 or 'error: ' in r.stderr: break
    shutil.rmtree(tmp, ignore_errors=True)
    if r.returncode: die('%s failed:\n%s' % (clip, (r.stderr or r.stdout)[-1500:]))
    return r.stderr

def caption(path, size, no, clip):
    big, mid, small = (ImageFont.truetype(os.path.join(FONTS, f), n) for f, n in (('VT323-Regular.ttf', 84), ('VT323-Regular.ttf', 42), ('Rajdhani-SemiBold.ttf', 38)))
    im = Image.new('RGBA', (1920, 1080)); d = ImageDraw.Draw(im); col = clip['colour']; name = clip['title'].upper(); tip = clip['tip']
    x = 72 + int(d.textlength(str(no), big)) + 18; foot = 236 if tip else 178
    right = 72 + int(max(x - 72 + d.textlength(name, big), d.textlength(tip, small), d.textlength(clip['phase'], mid))) + 32
    d.rectangle((40, 36, right, foot), fill=(8, 10, 16, 190)); d.rectangle((40, 36, 48, foot), fill=col + (255,))
    d.text((72, 46), clip['phase'], col + (255,), mid); d.text((72, 80), str(no), col + (255,), big)
    d.text((x, 80), name, (240, 240, 235, 255), big); d.text((72, 176), tip, (205, 212, 225, 255), small)
    im.resize(size, Image.LANCZOS).save(path)

def words(s): return re.sub(r'(?<=[a-z0-9])(?=[A-Z])', ' ', s)

def clips_of(boss, turns, want):
    """The boss's clips: its list's (bossclips/<boss>.txt), or each turn once, in fight order."""
    phases = []; at = {}
    for ph, turn, secs, top, end in turns:
        if ph not in phases: phases.append(ph)
        at.setdefault(turn, (ph, float(secs), round(float(top) * 100), round(float(end) * 100)))
    path = os.path.join(HERE, 'bossclips', boss + '.txt'); out = []
    if os.path.exists(path):
        for no, line in enumerate(open(path, encoding='utf-8'), 1):
            if not line.strip() or line.startswith('#'): continue
            f = [x.strip() for x in line.split('|')]
            if len(f) != 4 or f[2].count(',') != 2 or f[2].split(',')[0] not in at: die('%s:%d: title | tip | turn,from,to | settings, with a turn of its own (see: bossclip.sh %s list)' % (path, no, boss))
            out.append(dict(title=f[0], tip=f[1], cut=f[2], set=f[3]))
    else:
        most = float(os.environ.get('SECS', 7))
        out = [dict(title=words(t), tip='', cut='%s,0,%g' % (t, min(max(at[t][1], 3), most)), set='') for t in at if t != 'Rest']
    for w in want:
        if w not in at: die('%s has no turn %s: %s' % (boss, w, ', '.join(t for t in at if t != 'Rest')))
    out = [c for c in out if not want or c['cut'].split(',')[0] in want]
    for c in out:
        ph, _, top, end = at[c['cut'].split(',')[0]]
        c['phase'] = '%s  %s' % (words(ph).upper(), '%d-%d%%' % (top, end) if end else 'below %d%%' % top)
        c['colour'] = COLOURS[-1] if ph == phases[-1] else COLOURS[phases.index(ph) % (len(COLOURS) - 1)]
        c['set'] = (c['set'] + ' ' + os.environ.get('BOSSCLIPSET', '')).strip()  # (the later of two wins)
    return out

def board(work, clips, path):
    F = ImageFont.truetype(os.path.join(FONTS, 'VT323-Regular.ttf'), 26); W, H, L = 400, 225, 30
    rows = [sorted(glob.glob(os.path.join(work, 'c%02d-*.png' % i))) for i in range(len(clips))]
    im = Image.new('RGB', (W * max(len(r) for r in rows), (H + L) * len(rows)), (10, 11, 16)); d = ImageDraw.Draw(im)
    for i, (c, r) in enumerate(zip(clips, rows)):
        d.text((8, i * (H + L) + 2), '%d  %s   %s   %s   %s' % (i + 1, c['title'], c['phase'], c['cut'], c['set']), c['colour'], F)
        for k, f in enumerate(r): im.paste(Image.open(f).resize((W, H), Image.LANCZOS), (k * W, i * (H + L) + L))
    im.save(path)

def main():
    if len(sys.argv) < 2: die('Usage: Tools/Preview/bossclip.sh <boss> [turn ... | list]')
    import sweep  # (its compile)
    boss, want = sys.argv[1], sys.argv[2:]; quick = os.environ.get('BOARD') == '1'
    work = os.path.join(OUT, 'bossclip-' + boss); shutil.rmtree(work, ignore_errors=True)
    try:
        sweep.compile_to(work)
        turns = [l.split('\t')[1:] for l in game(work, 'list', boss + ',list').splitlines() if l.startswith('turn\t')]
        if want == ['list']: print('\n'.join('\t'.join(t) for t in turns)); return
        clips = clips_of(boss, turns, want); size = (640, 360) if quick else tuple(int(x) for x in os.environ.get('SIZE', '1920x1080').split('x'))
        def make(i):
            c = clips[i]; tag = 'c%02d' % i; mp4 = os.path.join(work, tag + '.mp4')
            game(work, tag, boss + ',' + c['cut'], c['set'] + (' every=30' if quick else ''))
            if not glob.glob(os.path.join(work, tag + '-*.gpu')): die('%s: no frames (%s)' % (c['title'], c['cut']))
            r = subprocess.run([sys.executable, os.path.abspath(__file__), '--draw', work, tag, work if quick else mp4, '%dx%d' % size], env=dict(os.environ, LP_NUM_THREADS='1'), capture_output=True, text=True)
            if r.returncode: die('drawing %s failed:\n%s' % (c['title'], r.stderr[-1500:]))
            if quick: return 0
            png = os.path.join(work, tag + '-caption.png'); done = os.path.join(work, tag + '-done.mp4'); caption(png, size, i + 1, c)
            subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', mp4, '-i', png, '-filter_complex', '[0][1]overlay,format=yuv420p', '-c:v', 'libx264', '-preset', 'medium', '-crf', '21', '-threads', '1', '-r', '30', done], check=True)
            return float(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', done], check=True, capture_output=True, text=True).stdout)
        with ThreadPoolExecutor(int(os.environ.get('JOBS', os.cpu_count() or 2))) as pool: secs = list(pool.map(make, range(len(clips))))
        if quick: board(work, clips, os.path.join(OUT, boss + '-board.png')); print('out/%s-board.png' % boss); return
        parts = os.path.join(work, 'parts.txt'); open(parts, 'w').writelines("file 'c%02d-done.mp4'\n" % i for i in range(len(clips)))
        subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'concat', '-i', parts, '-c', 'copy', '-movflags', '+faststart', os.path.join(OUT, boss + '-attacks.mp4')], check=True)
        t = 0.
        for c, s in zip(clips, secs): print('%d:%02d  %-28s %s' % (t // 60, t % 60, c['title'], c['phase'])); t += s
        print('out/%s-attacks.mp4 (%d:%02d)' % (boss, t // 60, t % 60))
    finally: shutil.rmtree(work, ignore_errors=True)

if __name__ == '__main__':
    if sys.argv[1:2] == ['--draw']: draw(sys.argv[2], sys.argv[3], sys.argv[4], tuple(int(x) for x in sys.argv[5].split('x')))
    else: main()

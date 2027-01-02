"""The 3D view's effects looked over (ShotFxAudit.cs): every weapon's Fire and Alt, every ability and every effect by itself, as the graphics card draws them.
  fxaudit.py <list> [<sheet>]    the lines of <list> (ShotFxAudit.cs says what's in one), a labelled contact sheet per 24 pictures: out/<sheet>-1.png, ...
  fxaudit.py all|fire|alt|cast|fx [<sheet>]   a list made here: every weapon, ability or FxKind (or all of them)
Either also writes out/<sheet>.tsv: each FxKind's share of light that lies on the floor (1: still flat). JOBS=<n> at once (default 4); KEEP=1: each whole picture too. EXE=<path>: a shot.exe built before.
Needs what gpu.py needs."""
import glob, os, re, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
from multiprocessing import Pool
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, 'out'); ROOT = os.path.join(HERE, '../..')
CROP = (320, 90, 960, 630)  # of the 1280 x 720 picture
COLS, SIZE, PER = 6, (400, 338), 24

def core(name): return open(os.path.join(ROOT, 'Assets/Scripts/Core', name), encoding='utf-8').read()

def every(kind):
    out = []
    if kind in ('fire', 'alt', 'all'):
        ids = re.findall(r'^\s*(\w+),', re.search(r'enum WeaponId[^{]*\{(.*?)\n    \}', re.sub(r'//.*', '', core('Defs.cs')), re.S).group(1), re.M)
        for k in ('fire', 'alt'):
            if kind in (k, 'all'): out += ['%s-%s|%s|%s|%s' % (k, w, k, w, '0.15,0.45,0.95' if k == 'fire' else '0.12,0.4,0.9') for w in ids if w not in ('None', 'TrainingPistol')]
    if kind in ('cast', 'all'):
        names = []
        for f in sorted(glob.glob(os.path.join(ROOT, 'Assets/Scripts/Core/**/*.cs'), recursive=True)):
            names += re.findall(r'new AbilityDef\s*\{[^}]*?Name = "([^"]+)"', open(f, encoding='utf-8').read())
        out += ['cast-%s|cast|%s|0.15,0.5,1.2' % (re.sub(r'\W', '', n), n) for n in dict.fromkeys(names)]
    if kind in ('fx', 'all'):
        ids = re.findall(r'^\s*(\w+),', re.search(r'enum FxKind[^{]*\{(.*?)\n    \}', re.sub(r'//.*', '', core('Match/FxKind.cs')), re.S).group(1), re.M)
        out += ['fx-%s|fx|%s|0.1,0.3' % (i, i) for i in ids]
    return out

def main():
    what = sys.argv[1]; sheet = sys.argv[2] if len(sys.argv) > 2 else os.path.splitext(os.path.basename(what))[0]
    lines = every(what) if what in ('all', 'fire', 'alt', 'cast', 'fx') else [l for l in open(what).read().split('\n') if l.strip() and l[0] != '#']
    os.makedirs(OUT, exist_ok=True); jobs = max(1, min(int(os.environ.get('JOBS', '4')), len(lines)))
    exe = os.environ.get('EXE') or OUT + '/shot.exe'
    if 'EXE' not in os.environ:
        src = [HERE + '/Stubs.cs'] + sorted(glob.glob(HERE + '/Shot*.cs')) + sorted(glob.glob(ROOT + '/Assets/Scripts/Core/**/*.cs', recursive=True)) + sorted(glob.glob(ROOT + '/Assets/Scripts/Game/**/*.cs', recursive=True))
        r = subprocess.run(['mcs', '-langversion:7.2', '-nowarn:414,169,649,219,618', '-out:' + exe] + src, capture_output=True, text=True)
        if r.returncode: sys.exit('\n'.join(l for l in (r.stdout + r.stderr).split('\n') if 'error' in l)[:4000])
    def part(k):
        p = '%s/%s.part%d' % (OUT, sheet, k); open(p, 'w').write('\n'.join(lines[k::jobs]))
        r = subprocess.run(['mono', exe, sheet + '-part%d' % k, '1', '1', '1', 'hud'], cwd=OUT, env=dict(os.environ, VIEW='3d', FXAUDIT=p, FXFLAT=p + '.tsv'), capture_output=True, text=True)
        os.remove(p); return '\n'.join(l for l in r.stdout.split('\n') if 'FAILED' in l) + (r.stderr[-1500:] if r.returncode else '')
    with ThreadPoolExecutor(jobs) as ex:
        for said in ex.map(part, range(jobs)):
            if said.strip(): print(said.strip())
    flat = {}
    for p in glob.glob('%s/%s.part*.tsv' % (OUT, glob.escape(sheet))):
        for l in open(p):
            k, n, share, top = l.rstrip('\n').split('\t'); n = int(n); a = flat.setdefault(k, [0, 0., 0]); a[1] = (a[1] * a[0] + float(share) * n) / (a[0] + n); a[0] += n; a[2] = max(a[2], int(top))
        os.remove(p)
    open('%s/%s.tsv' % (OUT, sheet), 'w').write(''.join('%.2f\t%d\t%d\t%s\n' % (v[1], v[2], v[0], k) for k, v in sorted(flat.items(), key=lambda kv: -kv[1][1])))
    shots = [(l.split('|')[0] + '-%d' % i, l.split('|')[0] + ' ' + t) for l in lines for i, t in enumerate(sorted(l.split('|')[3].split(','), key=float))]
    pages = [('%s/%s-%d.png' % (OUT, sheet, k + 1), shots[at:at + PER]) for k, at in enumerate(range(0, len(shots), PER))]
    with Pool(jobs, maxtasksperchild=1) as pool:  # (a process a sheet: Mesa's memory goes with it)
        pool.map(page, pages, chunksize=1)
    print('%d pictures, %d sheets: Tools/Preview/out/%s-*.png, %s.tsv' % (len(shots), len(pages), sheet, sheet))

def page(job):
    """One contact sheet: (its file, its pictures and their labels)."""
    path, some = job
    import gpu; from PIL import Image, ImageDraw, ImageFont
    card = gpu.Card(1280, 720, 1); card.gl.gc_mode = 'auto'; bloom = gpu.Bloom(card.gl); font = ImageFont.truetype('/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf', 15)
    w, h = SIZE; im = Image.new('RGB', (COLS * (w + 4), (len(some) + COLS - 1) // COLS * (h + 22)), (20, 22, 30)); d = ImageDraw.Draw(im)
    for i, (f, label) in enumerate(some):
        p = '%s/%s' % (OUT, f)
        if not os.path.exists(p + '.gpu'): continue
        pic = Image.fromarray(bloom.draw(card.draw(p + '.gpu'))); x, y = (i % COLS) * (w + 4), (i // COLS) * (h + 22)
        if os.environ.get('KEEP'): pic.save(p + '.png')
        im.paste(pic.crop(CROP).resize(SIZE, Image.LANCZOS), (x, y + 20)); d.text((x + 3, y + 2), label, font=font, fill=(230, 232, 245))
        for e in ('.gpu', '.sheet', '.bumps'):
            if os.path.exists(p + e): os.remove(p + e)
    im.save(path)

if __name__ == '__main__': main()

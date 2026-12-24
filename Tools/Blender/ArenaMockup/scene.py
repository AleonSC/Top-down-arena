"""The arena mockup's scene, taken from the game itself: the preview tool's own build (Tools/Preview) in a copy of the source, patched so that
the 3D view's figures come out whole, unlit and in full detail, and every wall, prop and turret is written down as data.
Usage: scene.py <work folder> [out name]   (with Shot's own settings: VIEW=3d ZOOM=1 CAMAT=x,y ...; MOCKFIGHT=1 the fight below)
Writes <work>/<out>.json (walls, props, traps, shots, camera) and <work>/<out>.tri (the figures: id, x, y, z, r, g, b, a a corner;
a lit corner's red has 10 added and its green 10 times its shine in twentieths). Nothing in the repository changes."""
import os, re, shutil, subprocess, sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..', '..', '..'))
work, name = os.path.abspath(sys.argv[1]), sys.argv[2] if len(sys.argv) > 2 else 'scene'
src = os.path.join(work, 'src')
exe = os.path.join(src, 'Tools/Preview/out/shot.exe')


def patch(path, *subs):
    p = os.path.join(src, 'Assets/Scripts/Game/Views', path)
    s = open(p, encoding='utf-8').read()
    for a, b in subs:
        if a not in s:
            sys.exit(f'{path}: the game changed, no longer there: {a}')
        s = s.replace(a, b, 1)
    open(p, 'w', encoding='utf-8').write(s)


def build():
    shutil.rmtree(src, ignore_errors=True)
    shutil.copytree(os.path.join(ROOT, 'Assets/Scripts'), os.path.join(src, 'Assets/Scripts'))
    shutil.copytree(os.path.join(ROOT, 'Tools/Preview'), os.path.join(src, 'Tools/Preview'), ignore=shutil.ignore_patterns('out'))
    os.symlink(os.path.join(ROOT, 'Assets/Resources'), os.path.join(src, 'Assets/Resources'))
    os.makedirs(os.path.dirname(exe), exist_ok=True)
    patch('Models/Sculpt.cs',
          ('int msFinish = 2;', 'int msFinish = MockOn ? 1 : 2;'),
          ('msSeg = px < 45f ?', 'msSeg = MockOn ? 1.6f : px < 45f ?'),
          ('msTiny = 0.022f * tall * 45f', 'msTiny = (MockOn ? 0f : 0.022f) * tall * 45f'),
          ('Color MsShade(Color c, Vector3 n)\n        {', 'Color MsShade(Color c, Vector3 n)\n        {\n            if (MockOn) { c.r += 10f; c.g += 10f * Mathf.Round(Mathf.Clamp01(msGloss) * 20f); return c; }'),
          ('msOn4[a] = side < 0f ? front < 0f : front > 0f;', 'msOn4[a] = MockOn || (side < 0f ? front < 0f : front > 0f);'),
          ('void MsHidden(MsKept k, bool blender)\n        {', 'void MsHidden(MsKept k, bool blender)\n        {\n            if (MockOn) return;'),
          ('void MsDraw(MsKept k)\n        {', 'void MsDraw(MsKept k)\n        {\n            if (MockOn) { for (int i = 0; i < k.N; i++) MockPut(MockId, k.P[i].x + mO.X, k.P[i].y + mO.Y, k.P[i].z, k.C[i]); }'))
    patch('Models/BlenderModel.cs', ('if (!front)\n                    continue;', 'if (!front && !MockOn)\n                    continue;'))
    patch('Models/FigureMesh.cs', ('fgShown[t] = front < 0f;', 'fgShown[t] = MockOn || front < 0f;'))
    patch('Projection/Projection.cs',
          ('void PvModelTri(Vector3 a, Vector3 b, Vector3 c)\n        {', 'void PvModelTri(Vector3 a, Vector3 b, Vector3 c)\n        {\n            if (MockOn) { MockPut(MockId + 1000000, a.x, a.y, a.z, glCur); MockPut(MockId + 1000000, b.x, b.y, b.z, glCur); MockPut(MockId + 1000000, c.x, c.y, c.z, glCur); }'),
          ('void PvStandPlayer(Player p)\n        {', 'void PvStandPlayer(Player p)\n        {\n            MockId = -p.Id;'),
          ('void PvStandEnemy(Enemy e)\n        {', 'void PvStandEnemy(Enemy e)\n        {\n            MockId = e.Id;'),
          ('            pvMode = 0;\n            pvWallNow = true;\n            PvWalls();', '            pvMode = 0;\n            pvWallNow = true;\n            PvWalls();\n            MockWrite();'),
          ('            pvBodies.Clear();\n            pvPropNow = false;', '            pvBodies.Clear();\n            MockBuf.SetLength(0); MockId = 0;\n            pvPropNow = false;'))
    shutil.copy(os.path.join(HERE, 'MockDump.cs.txt'), os.path.join(src, 'Assets/Scripts/Game/MockDump.cs'))
    shutil.copy(os.path.join(HERE, 'ShotArenaMock.cs.txt'), os.path.join(src, 'Tools/Preview/ShotArenaMock.cs'))
    p = os.path.join(src, 'Tools/Preview/ShotEnemyModels.cs')
    s = open(p, encoding='utf-8').read()
    s = s.replace('static void EnemyModelScene(Player me) {', 'static void EnemyModelScene(Player me) {\n    ArenaMockScene(me);', 1)
    open(p, 'w', encoding='utf-8').write(s)
    cs = subprocess.run('shopt -s globstar; mcs -langversion:7.2 -nowarn:414,169,649,219,618,1635,168,1717 -out:out/shot.exe Stubs.cs Shot*.cs ../../Assets/Scripts/Core/*.cs '
                        '../../Assets/Scripts/Game/**/*.cs', shell=True, executable='/bin/bash', cwd=os.path.join(src, 'Tools/Preview'), capture_output=True, text=True)
    if cs.returncode:
        sys.exit('\n'.join(l for l in (cs.stdout + cs.stderr).splitlines() if 'error' in l)[:4000])


if os.environ.get('REBUILD') == '1' or not os.path.exists(exe):
    build()
env = dict(os.environ)
if env.get('PICTURE') != '1':  # (PICTURE=1: the game's own picture of it, <work>/<out>.png)
    env['MOCKOUT'] = os.path.join(work, name)
env.setdefault('VIEW', '3d')
r = subprocess.run(['mono', 'shot.exe', name, os.environ.get('SECONDS_', '1'), '1', os.environ.get('PLAYERS', '3'), 'hud'], cwd=os.path.dirname(exe), env=env, capture_output=True, text=True)
print((r.stderr or r.stdout)[-1500:])
if env.get('PICTURE') == '1':
    subprocess.run([sys.executable, '../shot.py', name, os.path.join(work, name + '.png')], cwd=os.path.dirname(exe), check=True)

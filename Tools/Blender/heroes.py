"""The eight player classes in Blender, each in its three roles' build and gear. `Tools/Blender/build.sh heroes [Knight ...]` writes
Assets/Resources/Models/Hero<Class>.bytes (those, or all eight); posed by Game/Views/Models/HeroBlender.cs. The frame, the groups and the
shapes they share: hero_kit.py. A class a file: hero_knight.py, hero_soldier.py, ..."""
import importlib, sys, time

ALL = ('Soldier', 'Engineer', 'Knight', 'Ninja', 'Elementalist', 'Summoner', 'Hemomancer', 'Arcanist')

if __name__ == '__main__':
    out, names = sys.argv[1], sys.argv[2:] or ALL
    from hero_kit import write
    for n in names:
        t = time.time(); write(out, n, importlib.import_module('hero_' + n.lower()).parts); print('  (%.0f s)' % (time.time() - t))

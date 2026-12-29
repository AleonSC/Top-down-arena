"""The players' weapons in Blender, a file a class: weapon_knight.py, weapon_soldier.py, ... `Tools/Blender/build.sh weapons [Knight ...]` writes
Assets/Resources/Models/Weapons<Class>.bytes (those, or all ten: weapon_thrown.py is what nobody holds, weapon_brawler.py the Blood Brawler's boxer); held and swung by Game/Views/Models/WeaponBlender.cs. Their frame and the
shapes they share: weapon_kit.py."""
import importlib, sys, time

ALL = ('Soldier', 'Engineer', 'Knight', 'Ninja', 'Elementalist', 'Summoner', 'Hemomancer', 'Arcanist', 'Thrown', 'Brawler')

if __name__ == '__main__':
    out, names = sys.argv[1], sys.argv[2:] or ALL
    from weapon_kit import write_weapons
    for n in names:
        t = time.time(); write_weapons(out, n, importlib.import_module('weapon_' + n.lower()).parts); print('  (%.0f s)' % (time.time() - t))

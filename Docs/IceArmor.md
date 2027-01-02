# Ice Armor

**Status: built (Jan 2, 2027).** The Tank Elementalist's Ice Armor, in Frost Nova's place. Glacial Tomb stays as it was.

## Why

The owner (Jan 2): "tank elementalist ability frost nova and glacial tomb seem too similar". Both froze everyone around you for about the same 40 damage; the Tomb just does it to the whole map. Of the proposed reworks the owner picked an ice armour, of its two looks Icicle Hide, and named it Ice Armor.

## The rules (`Core/IceArmor.cs`)

- 12 s cooldown. The ice soaks 80 damage for 6 s, before the Juggernaut Suit, shields and health. Cast again, it starts afresh.
- An enemy that hits you up close (within 120 px of its edge; not its shots) is chilled: a stack, and slowed to 45% for 3 s.
- Out of time or used up, what's left flies off.
- Permafrost (Rare, two stacks): soaks 40 more and lasts 2 s longer a card.
- Mastered: the burst at the end deals 40 damage to every enemy within 150 px and chills them (not when you go down).

## The look (`IceArmorLook.cs`, model `Tools/Blender/ice_armor.py`)

Curled in, then thrown open as rime and a mane of icicles burst out. The icicles standing are the armor left: a shot snaps some off on the side it came from, a blow up close shoots up to seven into the attacker. At the end every one flies out; mastered, a volley goes as far as the burst hurts.

See it: `CASTAROUND=8 CASTFREE=1 CASTAIM=0 CASTZOOM=3 CASTTO=8 CASTEVERY=12 Tools/Preview/cast.sh x a:IceArmor`.

The look that wasn't picked, Glacier Plate (cut plates that fly up, lock on and break off one by one), and both mockups: https://claude.ai/artifact/NqF4UqBkhQBTdes7pQ6Qv9; their files are in PR #1809's first commit (a2fa5c5).

#!/usr/bin/env python3
"""Turns out/raw.json (Dump.cs) into the build tree page's files, out/site: data.json (one record a line), pics.json (the card
pictures it shows) and index.html. Prints the counts and what has no upgrade card of its own. Run by tree.sh."""
import json, os, re, shutil
os.chdir(os.path.dirname(os.path.abspath(__file__)))
raw = json.load(open('out/raw.json', encoding='utf-8'))
src = open('../../Assets/Scripts/Game/CardPictures.Generated.cs', encoding='utf-8').read()
pictures = dict(re.findall(r'\["(\w+)"\] = "([^"]*)"', src))
key = lambda name: ''.join(c for c in name if c.isalpha()).lower()  # (PhosphorArt.Key's rule)
used = set()

def pic(*names):
    """the first of these names with a picture: a weapon or ultimate has none, so it borrows its own card's"""
    for n in map(key, names):
        if n in pictures:
            used.add(n)
            return n

def record(kind, r, **more):
    """r as a record of this kind, without its empty fields"""
    r = {**r, **more}
    return {'t': kind, **{k: v for k, v in r.items() if v not in (None, 'None', '', False, [], {}) or k in ('choice', 'i')}}

# A 1st ability's own card is the ability itself, so the tree notes it on the ability instead.
cards = [c for c in raw['cards'] if not c['retired'] and not c['cls']]
desc = {c['i']: c['desc'] for c in cards}
variant_of = {v: w['id'] for w in raw['weapons'] for v in w['variants']}
for_weapon = lambda w: [c['name'] for c in cards if w['id'] in (c['weapons'] or [])]
for_ability = lambda a: [c['name'] for c in cards if c['req'] == a['id']]
weapons = list({w['id']: w for w in raw['weapons']}.values())  # (a stand-in fills several lobby places: once)

rows = [record('role', r) for r in raw['roles']] + [record('class', k) for k in raw['classes']]
for w in weapons:
    mods = {int(i): 0 if text == desc[int(i)] else text for i, text in (m.split('|', 1) for m in w['mods'])}  # 0: the card's usual text
    rows.append(record('weapon', w, variants=None, of=variant_of.get(w['id']), mods=mods, pic=pic(*for_weapon(w))))
for a in raw['abilities']:
    rows.append(record('ability', a, cd=round(a['cd'], 1), pic=pic(a['name'], *for_ability(a))))
for c in cards:
    rows.append(record('card', c, rarity=c['rarity'].capitalize(), pic=pic(c['name'])))

def write(name, records):
    lines = ',\n'.join(json.dumps(r, ensure_ascii=False, separators=(',', ':')) for r in records)
    open('out/site/' + name, 'w', encoding='utf-8').write('[\n' + lines + '\n]\n')

shutil.rmtree('out/site', ignore_errors=True)
os.makedirs('out/site')
write('data.json', rows)
write('pics.json', [[k, pictures[k]] for k in sorted(used)])
shutil.copy('page/index.html', 'out/site/index.html')

first = [a for a in raw['abilities'] if a['choice'] in (0, 1, 2, 4)]  # AbilityDef.Choice: 3 an ultimate, 4 the 4th choice, -1 only from cards
ults = [a for a in raw['abilities'] if a['choice'] == 3]
none = lambda what, of: [x['name'] for x in what if not of(x)]
print(f'{len(weapons)} weapons, {len(first)} 1st abilities, {len(ults)} Ultimates, {len(cards)} upgrade cards')
for label, names in (('weapons', none([w for w in weapons if w['calling'] == 'None'], for_weapon)),
                     ('1st abilities', none(first, for_ability)), ('Ultimates', none(ults, for_ability))):
    print(f'No card of their own, {label} ({len(names)}): {", ".join(names)}')

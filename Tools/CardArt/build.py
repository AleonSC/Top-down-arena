#!/usr/bin/env python3
"""The card pictures: pics_*.py (one drawing a card, P['Card Name']) -> Assets/Scripts/Game/CardPictures.Generated.cs.
  build.py                 write the C# file (fails on a card or service with no picture, a picture of nothing, or two alike)
  build.py --check         fail if the C# file isn't what the drawings give
  build.py --sheet ninja   out/ninja.png: that file's pictures big, with names, and the cards of its class still to draw
cards.sh first writes out/cards.json, the list of cards and abilities (only build.py's coverage check and the sheets need it)."""
import glob,importlib,json,os,sys
os.chdir(os.path.dirname(os.path.abspath(__file__))); sys.path.insert(0,'.')
import lines
OUT='../../Assets/Scripts/Game/CardPictures.Generated.cs'
def group(x): return 'callings' if x['calling']!='None' else 'bosses' if x['boss'] else x['kit'].lower() or 'general'
def cards(): return json.load(open('out/cards.json')) if os.path.exists('out/cards.json') else None
def key(n): return ''.join(c for c in n if c.isalpha()).lower()  # (PhosphorArt.Key's rule)
def load(only=None):
    P={}
    for f in sorted(glob.glob('pics_*.py')):
        g=f[5:-3]
        if only and g!=only: continue
        for n,p in importlib.import_module(f[:-3]).P.items():
            if n in P: sys.exit(f'{n} is drawn twice ({f})')
            P[n]=p
    return P
def text(C):
    o=['// Written by Tools/CardArt/build.py from its drawings (pics_*.py): change those, not this file.','using System.Collections.Generic;','','namespace Arena','{',
       '    /// The cards\' pictures (upgrades, room cards, shop services) as outlines on a 24 x 24 grid (read by PhosphorArt.cs; the text: Tools/CardArt/lines.py, code), keyed',
       '    /// by the card name\'s letters in lower case.','    public static class CardPictures','    {',
       '        public static readonly Dictionary<string, string> All = new Dictionary<string, string>','        {']
    return '\n'.join(o+['            ["%s"] = "%s",'%(key(n),C[n]) for n in sorted(C,key=key)]+['        };','    }','}',''])
def main(a):
    if a[:1]==['--sheet']:
        P=load(a[1]); lines.show(P,f'out/{a[1]}.png'); L=cards()
        if L: print('still to draw:',[x['name'] for x in L if x['name'] not in P and not x.get('optional') and group(x)==a[1]])
        print(len(P),f'pictures: {os.getcwd()}/out/{a[1]}.png'); return
    P=load(); C={n:lines.code(p) for n,p in P.items()}; L=cards(); bad=[]
    if L:
        names={x['name'] for x in L}; bad+=[f"{x['name']}: no picture" for x in L if x['name'] not in P and not x.get('optional')]+[f'{n}: no such card or ability' for n in P if n not in names]
    seen={}
    for n in P:
        if C[n] in seen: bad.append(f'{n} and {seen[C[n]]} are the same picture')
        seen[C[n]]=n
    if bad: print('\n'.join(sorted(bad))); sys.exit(1)
    t=text(C)
    if a[:1]==['--check']:
        if not os.path.exists(OUT) or open(OUT).read()!=t: sys.exit('CardPictures.Generated.cs is out of date: run Tools/CardArt/build.py')
        print(f'{len(P)} card pictures, up to date'); return
    open(OUT,'w').write(t); print(f'{len(P)} card pictures written')
if __name__=='__main__': main(sys.argv[1:])

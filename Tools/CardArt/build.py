#!/usr/bin/env python3
"""The upgrade cards' pictures: pics_*.py (one drawing a card, P['Card Name']) -> Assets/Scripts/Game/CardPictures.Generated.cs.
  build.py                 write the C# file (fails on a card with no picture, a picture of no card, or two cards alike)
  build.py --check         fail if the C# file isn't what the drawings give (CI)
  build.py --sheet ninja   out/ninja.png: that file's pictures big, with names, and the cards of its class still to draw
cards.sh first writes out/cards.json, the list of cards (only build.py's coverage check and the sheets need it)."""
import glob,importlib,json,os,sys
os.chdir(os.path.dirname(os.path.abspath(__file__))); sys.path.insert(0,'.')
import kit,emit
OUT='../../Assets/Scripts/Game/CardPictures.Generated.cs'
def group(x): return 'callings' if x['calling']!='None' else 'bosses' if x['boss'] else x['kit'].lower() or 'general'
def cards(): return json.load(open('out/cards.json')) if os.path.exists('out/cards.json') else None
def key(n): return ''.join(c for c in n if c.isalpha()).lower()  # (PixelArt.CardKey's rule)
def load(only=None):
    P={}
    for f in sorted(glob.glob('pics_*.py')):
        g=f[5:-3]
        if only and g!=only: continue
        for n,p in importlib.import_module(f[:-3]).P.items():
            if n in P: sys.exit(f'{n} is drawn twice ({f})')
            P[n]=p
    return P
def text(P):
    o=['// Written by Tools/CardArt/build.py from its drawings (pics_*.py): change those, not this file.','using System.Collections.Generic;','using UnityEngine;','','namespace Arena','{',
       '    /// The upgrade cards\' pictures, 24 x 24, a character a pixel (Shades, and w for white), keyed by the card name\'s letters in lower case.','    public static class CardPictures','    {',
       '        public static readonly Dictionary<char, Color32> Shades = new Dictionary<char, Color32>','        {']
    o+=["            { '%s', new Color32(%d, %d, %d, 255) },"%((c,)+v) for c,v in emit.COL.items() if c!='w']
    o+=['        };','','        public static readonly Dictionary<string, string[]> All = new Dictionary<string, string[]>','        {']
    for n in sorted(P,key=key):
        o+=['            ["%s"] = new[]  // %s'%(key(n),n),'            {']+['                "%s",'%r for r in emit.rows(P[n])]+['            },']
    return '\n'.join(o+['        };','    }','}',''])
def main(a):
    if a[:1]==['--sheet']:
        P=load(a[1]); kit.show(P,f'out/{a[1]}.png'); C=cards()
        if C: print('still to draw:',[x['name'] for x in C if x['name'] not in P and group(x)==a[1]])
        print(len(P),f'pictures: {os.getcwd()}/out/{a[1]}.png'); return
    P=load(); t=text(P); C=cards(); bad=[]
    if C:
        names={x['name'] for x in C}; bad+=[f'{n}: no picture' for n in names if n not in P]+[f'{n}: no such card' for n in P if n not in names]
    seen={}
    for n in P:
        r=tuple(emit.rows(P[n]))
        if r in seen: bad.append(f'{n} and {seen[r]} are the same picture')
        seen[r]=n
    if bad: print('\n'.join(sorted(bad))); sys.exit(1)
    if a[:1]==['--check']:
        if not os.path.exists(OUT) or open(OUT).read()!=t: sys.exit('CardPictures.Generated.cs is out of date: run Tools/CardArt/build.py')
        print(f'{len(P)} card pictures, up to date'); return
    open(OUT,'w').write(t); print(f'{len(P)} card pictures written')
if __name__=='__main__': main(sys.argv[1:])

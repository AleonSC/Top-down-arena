import json,subprocess,sys
from emit import *
import s1
cards={c['name']:c for c in json.load(open('../dump/cards.json'))}
out=['using System.Collections.Generic;','using UnityEngine;','namespace Arena','{','    public static partial class PixelArt','    {','        static readonly Dictionary<char, Color32> Shades = new Dictionary<char, Color32>','        {']
for ch,c in COL.items(): out.append("            { '%s', new Color32(%d, %d, %d, 255) },"%(ch if ch!="'" else "\\'",*c))
out+=['        };','        static readonly Dictionary<string, string[]> Detail = new Dictionary<string, string[]>','        {']
for n,p in s1.P.items():
    out.append('            ["%s"] = new[]  // %s'%(cards[n]['key'],n)); out.append('            {'); out+=['                "%s",'%r for r in rows(p)]; out.append('            },')
out+=['        };','    }','}']
open('/home/user/Top-down-arena/Assets/Scripts/Game/PixelArtDetail.cs','w').write('\n'.join(out)+'\n')

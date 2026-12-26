"""The pictures' shades as characters: each of kit.RAMPS' colours has one, and '.' is clear. None is one of PixelArt.Palette's
(the 12 x 12 icons'), but white, so the two tables join."""
import kit
POOL=[c for c in "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!#$%&()*+,-/:;<=>?@[]^_`{|}~" if c not in 'kwgGyYorRpbBcnNvVmM']
CH={}; COL={'w':(255,255,255)}; _it=iter(POOL)
for _m,_r in list(kit.RAMPS.items())+[('',[kit.INK])]:
    for _i,_c in enumerate(_r):
        _k=next((k for k,v in COL.items() if v==_c),None) or next(_it)
        CH[(_m,_i)]=_k; COL[_k]=_c
def rows(p):
    n=kit.N; on=p.idx>=0; o=on.copy(); o[1:]|=on[:-1]; o[:-1]|=on[1:]; o[:,1:]|=on[:,:-1]; o[:,:-1]|=on[:,1:]
    return [''.join(CH[(p.mat[y,x],int(p.idx[y,x]))] if on[y,x] else CH[('',0)] if o[y,x] else '.' for x in range(n)) for y in range(n)]

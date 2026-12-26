import sys, importlib
OLD='kwgGyYorRpbBcnNvVmM'
POOL=[c for c in "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!#$%&'()*+,-/:;<=>?@[]^_`{|}~" if c not in OLD]
import kit
CH={}; it=iter(POOL)
for m,r in kit.RAMPS.items():
    for i,c in enumerate(r):
        CH[(m,i)]='w' if c==(255,255,255) else next(it)
INKCH=next(it)
COL={ch:kit.RAMPS[m][i] for (m,i),ch in CH.items() if ch!='w'}; COL[INKCH]=kit.INK
def rows(p,n=24):
    on=p.idx>=0; o=on.copy(); o[1:]|=on[:-1]; o[:-1]|=on[1:]; o[:,1:]|=on[:,:-1]; o[:,:-1]|=on[:,1:]
    return [''.join(CH[(p.mat[y,x],int(p.idx[y,x]))] if on[y,x] else INKCH if o[y,x] else '.' for x in range(n)) for y in range(n)]

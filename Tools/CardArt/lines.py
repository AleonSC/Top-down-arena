"""A picture's parts (kit.Pic) as outlines for the game, and a look at them here. The game cuts away what later parts cover."""
import math, numpy as np
from kit import N,S,M,GLOW
from PIL import Image,ImageDraw,ImageFilter
def soft(f,sigma):
    r=int(3*sigma+.5); k=np.exp(-np.arange(-r,r+1)**2/(2*sigma**2)); k/=k.sum()
    for ax in(0,1): f=np.apply_along_axis(lambda v:np.convolve(v,k,'same'),ax,f)
    return f
def contours(f,t=.5):
    """the closed lines round where f > t, as [(x,y)], in cells (marching squares)"""
    on=f>t; c=on[:-1,:-1]*8+on[:-1,1:]*4+on[1:,1:]*2+on[1:,:-1]*1; nxt={}
    top=lambda y,x:(x+(t-f[y,x])/(f[y,x+1]-f[y,x]),y); left=lambda y,x:(x,y+(t-f[y,x])/(f[y+1,x]-f[y,x]))
    E={'T':lambda y,x:(('h',y,x),top(y,x)),'B':lambda y,x:(('h',y+1,x),top(y+1,x)),'L':lambda y,x:(('v',y,x),left(y,x)),'R':lambda y,x:(('v',y,x+1),left(y,x+1))}
    W={1:['LB'],2:['BR'],3:['LR'],4:['RT'],5:['LT','RB'],6:['BT'],7:['LT'],8:['TL'],9:['TB'],10:['TR','BL'],11:['TR'],12:['RL'],13:['RB'],14:['BL']}
    for y,x in zip(*np.where((c>0)&(c<15))):
        for a,b in W[int(c[y,x])]: k,p=E[a](y,x); nxt[k]=(E[b](y,x)[0],p)
    out=[]
    while nxt:
        k0,(k,p)=nxt.popitem(); loop=[p]
        while k!=k0: k,p=nxt.pop(k); loop.append(p)
        out.append(loop+[loop[0]])
    return out
def simple(p,tol):
    """fewer points, none further than tol from the line (Douglas-Peucker)"""
    p=np.array(p); keep=np.zeros(len(p),bool); keep[[0,-1]]=True; st=[(0,len(p)-1)]
    if np.allclose(p[0],p[-1]):
        far=int(np.argmax(((p-p[0])**2).sum(1))); keep[far]=True; st=[(0,far),(far,len(p)-1)]
    while st:
        a,b=st.pop()
        if b-a<2: continue
        d=p[b]-p[a]; L=math.hypot(*d) or 1e-9; q=p[a+1:b]-p[a]; h=np.abs(q[:,0]*d[1]-q[:,1]*d[0])/L; i=int(np.argmax(h))
        if h[i]>tol: i+=a+1; keep[i]=True; st+=[(a,i),(i,b)]
    return p[keep]
def outline(m,tol,sigma=1.6):
    o=[]
    for c in contours(soft(np.pad(m,6).astype(float),sigma)):
        c=np.array(c)-6; x,y=c[:,0],c[:,1]
        if abs((x[:-1]*y[1:]-x[1:]*y[:-1]).sum())/2/S/S>=.45: o.append([((a+.5)/S,(b+.5)/S) for a,b in simple(c,tol*S)])
    return o
def groups(pts):
    """grid cells that touch, corners too"""
    left=set(pts); o=[]
    while left:
        st=[left.pop()]; g=[]
        while st:
            x,y=st.pop(); g.append((x,y))
            for q in [(x+a,y+b) for a in(-1,0,1) for b in(-1,0,1)]:
                if q in left: left.remove(q); st.append(q)
        o.append(sorted(g))
    return o
def parts(p):
    """[(kind, glow 0-9, [points])]: s a shape, f a mark inside one, l a line, d a dot"""
    out=[]; q=[]
    for x in p.parts:  # cells put down one after another are one drawing
        if x[0]=='p' and q and q[-1][0]=='p': q[-1]=('p',q[-1][1]+[(c,x[2],x[3]) for c in x[1]])
        else: q.append(('p',[(c,x[2],x[3]) for c in x[1]]) if x[0]=='p' else x)
    glow=lambda mat,shade:int(round(min(1,(.32+.125*shade)*(.35+.65*GLOW[mat]))*9))
    for x in q:
        add=lambda k,c,g=None:out.append((k,glow(*x[2:4]) if g is None else g,c))
        if x[0]=='l': add('l',[x[1]]); continue
        if x[0]=='m':
            n=x[1].sum()/S/S
            if n>=1.2:
                c=outline(x[1],.07)
                if c: add('f' if x[4] else 's',c)
            elif n>.3: ys,xs=np.where(x[1]); add('d',[[(xs.mean()/S,ys.mean()/S)]])
            continue
        of={c:(m,i) for c,m,i in x[1]}
        for g in groups(of):
            a=np.array(g,float)+.5; g0=int(round(sum(glow(*of[c]) for c in g)/len(g)))
            if len(g)>=2:
                e=a-a.mean(0); _,s,v=np.linalg.svd(e,full_matrices=False)
                if s[1]<.34*s[0]: t=e@v[0]; add('l',[[tuple(a.mean(0)+v[0]*t.min()),tuple(a.mean(0)+v[0]*t.max())]],g0); continue
            if len(g)>=3:
                m=np.zeros((M,M),bool)
                for cx,cy in g: m[cy*S:cy*S+S,cx*S:cx*S+S]=1
                c=outline(m,.12,2.2)
                if c: add('f',c,g0); continue
            for cx,cy in a: add('d',[[(cx,cy)]],g0)
    return out
def code(p):
    """the parts as text: kind, glow, then each outline's points, a number two letters (hi A-U, lo a-x: hi * 24 + lo twentieths)"""
    n=lambda v:(lambda q:chr(65+q//24)+chr(97+q%24))(min(480,max(0,int(round(v*20)))))
    return '|'.join('%s%d'%(k,g)+';'.join(''.join(n(x)+n(y) for x,y in c) for c in cs) for k,g,cs in parts(p))
def look(p,k=8,ink=(64,240,215)):
    """roughly what the game shows, k pixels to a grid cell"""
    A=3; W=N*k; top=Image.new('RGB',(W*A,W*A)); d=ImageDraw.Draw(top); hatch=Image.new('L',(W*A,W*A)); h=ImageDraw.Draw(hatch); pitch=max(3,round(.72*k))
    for kind,g,cs in parts(p):
        q=[[(x*k*A,y*k*A) for x,y in c] for c in cs]; line=int(max(1,(.34 if kind!='f' else .25)*k*A)); on=(255,)*3 if kind!='f' else (184,)*3
        if kind in 'sf':
            m=Image.new('1',(W*A,W*A))
            for c in q: b=Image.new('1',m.size); ImageDraw.Draw(b).polygon(c,fill=1); m=Image.fromarray(np.asarray(m)^np.asarray(b))
            top.paste((0,0,0),(0,0),m); hatch.paste(int(g/9*200),(0,0),m)
        for c in q:
            if kind=='d': r=.36*k*A; x,y=c[0]; d.ellipse((x-r,y-r,x+r,y+r),fill=on)
            else: d.line(c,fill=on,width=line,joint='curve')
    t=np.asarray(top.convert('L').resize((W,W),Image.LANCZOS)).astype(float)/255; f=np.asarray(hatch.resize((W,W),Image.BOX)).astype(float)/255*((np.arange(W)%pitch)[:,None]==pitch//2)
    b=np.asarray(Image.fromarray((t*255).astype('uint8')).filter(ImageFilter.GaussianBlur(.4*k))).astype(float)/255; c=np.array(ink)/255.
    return Image.fromarray((np.clip((f*.8+b*.9)[...,None]*c*(1-t[...,None])+t[...,None]*(c*.55+.45),0,1)*255).astype('uint8'))
def show(pics,out,k=8,cols=8):
    n=len(pics); w=N*k+10; im=Image.new('RGB',(cols*w,(n+cols-1)//cols*(w+14)),(4,6,10)); d=ImageDraw.Draw(im)
    for i,(nm,p) in enumerate(pics.items()): x,y=i%cols*w+5,i//cols*(w+14)+4; im.paste(look(p,k),(x,y)); d.text((x,y+N*k+1),nm,fill=(220,230,240))
    im.save(out)

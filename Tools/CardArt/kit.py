"""24x24 card pictures from shapes: each part is a shape in a material, lit from the top left, quantised to the material's
five shades. Shapes are masks at 6x the size; coordinates are art pixels, (0,0) the top left, (12,12) the middle.
README.md has the guide; motifs.py the ready-made parts."""
import math, numpy as np
from PIL import Image
N=24; S=6; M=N*S
RAMPS=dict(
 steel='2b3148 566078 8b96ae c3ccdd ffffff', gold='6b3512 b8651c eba22f ffd75a fff3b0', fire='7a1620 d6322f ff7a2a ffc043 fff2a8',
 red='4a0e1c 96202f e03a42 ff7a74 ffd0c4', ice='1c3f7a 2f7fd0 63c3f5 b0efff ffffff', blue='1d2a6e 2f55c0 5a96ff 9cc8ff e6f4ff',
 green='103f2a 1f7d41 4cc455 9aef78 eaffc0', violet='2e1760 5b33a8 9a5cf0 cb9dff f3e2ff', pink='6a1c4e b83a7e ff79b4 ffb5d6 fff0f7',
 wood='3a2115 6b4025 a06a3c cf9a5e f0cf98', bone='5b5266 9a90a0 d3cabf f5eeda ffffff', coal='12131f 23263a 3b4160 5b6488 8a94b8',
 teal='0e3f4a 15747a 2cbfae 7cf0d2 e0fff5', skin='6e3524 b26a45 e6a472 ffd0a0 fff0d8')
RAMPS={k:[tuple(int(h[i:i+2],16) for i in(0,2,4)) for h in v.split()] for k,v in RAMPS.items()}
INK=(11,12,22)
yy,xx=np.mgrid[0:M,0:M]; X=(xx+.5)/S; Y=(yy+.5)/S
def poly(*p):
    m=np.zeros((M,M),bool); n=len(p)
    for i in range(n):
        x0,y0=p[i]; x1,y1=p[(i+1)%n]
        if y0==y1: continue
        c=((y0>Y)!=(y1>Y))&(X<(x1-x0)*(Y-y0)/(y1-y0)+x0); m^=c
    return m
def circ(x,y,r): return (X-x)**2+(Y-y)**2<=r*r
def ell(x,y,rx,ry,a=0):
    c,s=math.cos(math.radians(a)),math.sin(math.radians(a)); u=(X-x)*c+(Y-y)*s; v=-(X-x)*s+(Y-y)*c
    return (u/rx)**2+(v/ry)**2<=1
def rect(x,y,w,h,r=0):
    if r<=0: return (X>=x)&(X<=x+w)&(Y>=y)&(Y<=y+h)
    qx=np.abs(X-x-w/2)-(w/2-r); qy=np.abs(Y-y-h/2)-(h/2-r)
    return np.hypot(np.maximum(qx,0),np.maximum(qy,0))+np.minimum(np.maximum(qx,qy),0)<=r
def line(x0,y0,x1,y1,w=2,w1=None):
    w1=w if w1 is None else w1; dx,dy=x1-x0,y1-y0; L=dx*dx+dy*dy or 1e-9
    t=np.clip(((X-x0)*dx+(Y-y0)*dy)/L,0,1); return np.hypot(X-x0-t*dx,Y-y0-t*dy)<=(w+(w1-w)*t)/2
def path(pts,w=2,w1=None):
    w1=w if w1 is None else w1; m=np.zeros((M,M),bool); n=len(pts)-1
    for i in range(n): m|=line(*pts[i],*pts[i+1],w+(w1-w)*i/n,w+(w1-w)*(i+1)/n)
    return m
def curve(p0,p1,p2,w=2,w1=None,n=14):
    return path([((1-t)**2*p0[0]+2*t*(1-t)*p1[0]+t*t*p2[0],(1-t)**2*p0[1]+2*t*(1-t)*p1[1]+t*t*p2[1]) for t in np.linspace(0,1,n)],w,w1)
def arc(x,y,r,a0,a1,w=2,w1=None,n=24,ry=None):
    ry=ry or r; return path([(x+r*math.cos(math.radians(a)),y+ry*math.sin(math.radians(a))) for a in np.linspace(a0,a1,n)],w,w1)
def ring(x,y,r,w): d=np.hypot(X-x,Y-y); return np.abs(d-r)<=w/2
def star(x,y,r,r1,n=5,a=-90): return poly(*[(x+(r if i%2==0 else r1)*math.cos(math.radians(a+i*180/n)),y+(r if i%2==0 else r1)*math.sin(math.radians(a+i*180/n))) for i in range(2*n)])
def flip(m): return m[:,::-1]
def vflip(m): return m[::-1]
def shift(m,dx,dy):
    o=np.zeros_like(m); dx=int(round(dx*S)); dy=int(round(dy*S)); h=M
    o[max(dy,0):h+min(dy,0),max(dx,0):h+min(dx,0)]=m[max(-dy,0):h+min(-dy,0),max(-dx,0):h+min(-dx,0)]; return o
def rot(m,a,cx=12,cy=12):
    c,s=math.cos(math.radians(a)),math.sin(math.radians(a)); u=(X-cx)*c+(Y-cy)*s+cx; v=-(X-cx)*s+(Y-cy)*c+cy
    ui=np.floor(u*S).astype(int); vi=np.floor(v*S).astype(int); ok=(ui>=0)&(ui<M)&(vi>=0)&(vi<M); o=np.zeros_like(m); o[ok]=m[vi[ok],ui[ok]]; return o
def scale(m,k,cx=12,cy=12):
    u=(X-cx)/k+cx; v=(Y-cy)/k+cy; ui=np.floor(u*S).astype(int); vi=np.floor(v*S).astype(int); ok=(ui>=0)&(ui<M)&(vi>=0)&(vi<M); o=np.zeros_like(m); o[ok]=m[vi[ok],ui[ok]]; return o
def _dist(m,b):
    d=np.zeros((M,M)); e=m.copy()
    for i in range(int(b*S)):
        d+=e; f=e.copy(); f[1:]&=e[:-1]; f[:-1]&=e[1:]; f[:,1:]&=e[:,:-1]; f[:,:-1]&=e[:,1:]; f[0]=f[-1]=False; f[:,0]=f[:,-1]=False
        if i%2: g=f.copy(); g[1:]&=f[:-1]; g[:-1]&=f[1:]; g[:,1:]&=f[:,:-1]; g[:,:-1]&=f[:,1:]; f=g if False else f
        e=f
    return d/S
class Pic:
    def __init__(s): s.idx=np.full((N,N),-1); s.mat=np.full((N,N),'',dtype=object)
    def add(s,m,mat,bev=2.2,mid=2.0,amp=1.7,sep=True,flat=None,grad=.35,cut=.45):
        """mask, material; bev: how rounded; mid: the middle shade (0-4); flat: one shade; sep: a dark seam where it covers another part"""
        cov=m.reshape(N,S,N,S).mean((1,3)); on=cov>=cut
        if flat is None:
            h=np.sqrt(np.clip(_dist(m,bev)/bev,0,1)); gy,gx=np.gradient(h); L=(gx*.62+gy*.78)*S*bev*1.05; g=((12-X)*.5+(12-Y)*.7)/12
            v=mid+amp*np.clip(L,-1.2,1.2)+grad*g; w=m.astype(float); sv=(v*w).reshape(N,S,N,S).sum((1,3))/np.maximum(w.reshape(N,S,N,S).sum((1,3)),1e-9)
            q=np.clip(np.round(sv),0,4).astype(int)
        else: q=np.full((N,N),flat)
        if sep:
            o=on.copy(); o[1:]|=on[:-1]; o[:-1]|=on[1:]; o[:,1:]|=on[:,:-1]; o[:,:-1]|=on[:,1:]; e=o&~on&(s.idx>=0); s.idx[e]=0
        s.idx[on]=q[on]; s.mat[on]=mat; return s
    def put(s,motif,x=12,y=12,k=1,a=0,mirror=False,mat=None,**kw):
        """a motif (motifs.py: parts drawn round (12,12)) with its middle at x,y, k times the size, turned a degrees clockwise;
        mat: another material for its main parts (those marked main), or a dict of material -> material"""
        for m,mt,o in motif:
            if mirror: m=flip(m)
            if k!=1: m=scale(m,k)
            if a: m=rot(m,a)
            if (x,y)!=(12,12): m=shift(m,x-12,y-12)
            o=dict(o); main=o.pop('main',False)
            if isinstance(mat,dict): mt=mat.get(mt,mt)
            elif mat and main: mt=mat
            if 'bev' in o: o['bev']=max(.8,o['bev']*k)
            o.update(kw); s.add(m,mt,**o)
        return s
    def cut(s,m,at=.5):
        on=m.reshape(N,S,N,S).mean((1,3))>=at; s.idx[on]=-1; s.mat[on]=''; return s
    def px(s,mat,i,*pts):
        for x,y in pts:
            if 0<=x<N and 0<=y<N: s.idx[y,x]=i; s.mat[y,x]=mat
        return s
    def spark(s,mat,x,y,r=2,i=3):
        s.px(mat,4,(x,y))
        for k in range(1,r+1): s.px(mat,i if k<r or r==1 else i-1,(x+k,y),(x-k,y),(x,y+k),(x,y-k))
        return s
    def out(s,ink=True):
        im=np.zeros((N,N,4),np.uint8); on=s.idx>=0
        if ink:
            o=on.copy(); o[1:]|=on[:-1]; o[:-1]|=on[1:]; o[:,1:]|=on[:,:-1]; o[:,:-1]|=on[:,1:]; e=o&~on; im[e]=INK+(255,)
        for y in range(N):
            for x in range(N):
                if on[y,x]: im[y,x]=RAMPS[s.mat[y,x]][s.idx[y,x]]+(255,)
        return Image.fromarray(im,'RGBA')
def show(pics,out,k=5,cols=10,bg=(9,16,24)):
    from PIL import ImageDraw
    n=len(pics); r=(n+cols-1)//cols; w=N*k+16; im=Image.new('RGB',(cols*w,r*(w+14)),(4,6,10)); d=ImageDraw.Draw(im)
    for i,(nm,p) in enumerate(pics.items()):
        x,y=i%cols*w+8,i//cols*(w+14)+6; d.rectangle((x-2,y-2,x+N*k+1,y+N*k+1),fill=bg,outline=(60,80,110)); q=(p.out() if isinstance(p,Pic) else p).resize((N*k,N*k),Image.NEAREST); im.paste(q,(x,y),q); d.text((x,y+N*k+3),nm,fill=(220,230,240))
    im.save(out)

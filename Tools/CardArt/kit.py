"""Card pictures from shapes: each part is a shape in a material, laid on the ones before it. The game draws them as phosphor
lines on a dark screen (Assets/Scripts/Game/PhosphorArt.cs): every part's outline, with what a later part covers left out,
filled with scanlines as bright as its material and shade. Shapes are masks at 6x the size of the 24 x 24 grid; (0,0) is the
top left, (12,12) the middle. README.md has the guide; motifs.py the ready-made parts."""
import math, numpy as np
from PIL import Image
N=24; S=6; M=N*S
GLOW=dict(steel=.68,gold=.77,fire=.66,red=.41,ice=.70,blue=.48,green=.75,violet=.47,pink=.55,wood=.67,bone=.94,coal=.53,teal=.81,skin=.74)  # how bright a material's glow is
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
class Pic:
    """parts, back to front: ('m', mask, material, shade 0-4, inner) or ('p', grid cells, material, shade) or ('l', two ends, material, shade)"""
    def __init__(s): s.parts=[]
    def add(s,m,mat,mid=2.0,sep=True,flat=None):
        """mask, material; mid: its shade (0-4), or flat for light, eyes and marks; flat with sep=False: a mark inside the part under it, in a fainter line"""
        s.parts.append(('m',m.copy(),mat,mid if flat is None else flat,flat is not None and not sep)); return s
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
            o.update(kw); s.add(m,mt,**o)
        return s
    def cut(s,m):
        """takes a mask out of every part so far"""
        s.parts=[(p[0],p[1]&~m)+p[2:] if p[0]=='m' else p for p in s.parts]; return s
    def px(s,mat,i,*pts):
        """grid cells, drawn as dots, or a line where they're in a row"""
        s.parts.append(('p',[p for p in pts if 0<=p[0]<N and 0<=p[1]<N],mat,i)); return s
    def ln(s,mat,i,a,b):
        """a single glowing line from a to b"""
        s.parts.append(('l',[a,b],mat,i)); return s
    def spark(s,mat,x,y,r=2,i=3):
        """a four-pointed twinkle"""
        for q in ((r+.4,0),(0,r+.4)): s.parts.append(('l',[(x+.5-q[0],y+.5-q[1]),(x+.5+q[0],y+.5+q[1])],mat,4))
        return s

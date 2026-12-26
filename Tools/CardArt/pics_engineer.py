"""The Engineer's cards."""
from kit import *
from motifs import *
P={}
def cube(p,x,y,r,h,mat):
    t=r*.5; p.add(poly((x-r,y),(x,y+t),(x,y+t+h),(x-r,y+h)),mat,flat=2); p.add(poly((x+r,y),(x,y+t),(x,y+t+h),(x+r,y+h)),mat,flat=1,sep=False); p.add(poly((x-r,y),(x,y-t),(x+r,y),(x,y+t)),mat,flat=3,sep=False); p.add(path([(x-r+.5,y+.2),(x,y+t+.2),(x+r-.5,y+.2)],.9)|line(x,y+t,x,y+t+h-.6,.9),mat,flat=4,sep=False)
# Vector Wall: a wall of glowing blocks, an enemy shot breaking on it
p=Pic()
for x,y in ((18.6,3.4),(11.8,6.8),(5,10.2)): cube(p,x,y,4.4,10,'teal')
p.add(star(17,17.4,6,2.8,8),'fire',flat=1); p.add(star(17,17.4,4.4,2.2,8),'fire',flat=3,sep=False); p.add(circ(17,17.4,1.6),'fire',flat=4,sep=False); P['Vector Wall']=p
# a pylon: a steel mast on three feet
def mast(p,x,y,h,k=1): p.add(line(x,y+h-3*k,x-5*k,y+h,2*k)|line(x,y+h-3*k,x+5*k,y+h,2*k)|line(x,y+h-3*k,x,y+h+.8*k,2*k),'steel',bev=1.1,mid=1.7); p.add(rect(x-1.6*k,y,3.2*k,h-2*k,.4),'steel',bev=1.4,mid=2.2)
# Med Pylon: a pylon with a green cross on its head, its heal laser reaching out
p=Pic(); p.add(line(11,8,24,2.4,3.4),'green',flat=2); p.add(line(11,8,24,2.4,1.5),'green',flat=4,sep=False); mast(p,8.4,12,10.4); p.add(rot(rect(12,6.2,5,4,.6),-23,8.4,8.4),'steel',bev=1.4,mid=2.2)
p.add(rect(2.4,2.4,12,11.4,2.4),'steel',bev=2.2,mid=2.4); p.add(rect(6.8,3.8,3.2,8.6,.2)|rect(4,6.5,8.8,3.2,.2),'green',bev=1.2,mid=2.4); p.px('green',3,(20,8),(17,1),(22,6)); P['Med Pylon']=p
# Drag Pylon: a pylon with a violet crystal, its slowing field spread on the floor
p=Pic(); p.add(ell(12,18.2,11.4,5),'violet',flat=1); p.add(ell(12,18.2,9,3.6),'violet',flat=0,sep=False); p.add((ell(12,18.2,11.4,5)&((np.abs((X-12)+(Y-18.2)*1.6)%6<.9)|(np.abs((X-12)-(Y-18.2)*1.6)%6<.9))),'violet',flat=2,sep=False); p.add(ell(12,18.2,11.4,5)&~ell(12,18.2,10.2,4),'violet',flat=3,sep=False)
mast(p,12,9,10); p.add(rect(8.4,9.6,7.2,2.4,.7),'gold',bev=1.1,mid=2.2); p.add(poly((12,.4),(15.8,5),(12,10.6),(8.2,5)),'violet',bev=2.2,mid=2.6); P['Drag Pylon']=p
# Wide Field: the pylon with its field pushed out wide on both sides
p=Pic(); e=ell(12,16.4,12.2,6.8); p.add(e,'violet',flat=3); p.add(ell(12,16.4,10.9,5.6),'violet',flat=0,sep=False); p.add(ell(12,16.4,8,3.9),'violet',flat=2,sep=False); p.add(ell(12,16.4,6.8,2.9),'violet',flat=0,sep=False)
a=poly((.4,16.4),(5,12.2),(5,15),(8.4,15),(8.4,17.8),(5,17.8),(5,20.6)); p.add(a|flip(a),'gold',bev=1.4,mid=2.6)
mast(p,12,9,9,.8); p.add(rect(9.2,8.6,5.6,2,.6),'gold',bev=1.1,mid=2.2); p.add(poly((12,.8),(15,4.8),(12,9.4),(9,4.8)),'violet',bev=2.2,mid=2.6); P['Wide Field']=p

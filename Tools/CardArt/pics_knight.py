"""The Knight's upgrade cards (README.md has the guide)."""
from kit import *
from motifs import *
P={}
def stun(p,*at):
    """little gold stun stars"""
    for x,y in at: p.px('gold',4,(x,y)); p.px('gold',3,(x-1,y),(x+1,y),(x,y-1),(x,y+1))
# Helpers: a war horse's head looking right, a caltrop, an open hand, sound rings
def horse(p,mat,face,mane,x=0,y=0,k=1):
    t=lambda m: shift(scale(m,k),x,y)
    p.add(t(poly((2,23),(2.6,14),(5.4,8),(9,5),(10,1),(12.4,4.2),(16,6.6),(21.4,11),(22.6,14),(21,17),(17.6,16.8),(14,14),(13,17.4),(15,23))),mat,bev=3*k,mid=2.2)
    p.add(t(poly((10.4,4.6),(12.6,3.6),(16.4,6.2),(21.6,10.6),(20,12.8),(14.6,9.6),(10.6,7.6))),face,bev=1.6*k,mid=2.6)
    p.add(t(poly((9.6,1),(5,3),(2,8.4),(.6,16.6),(4,13.4),(5.8,9),(9.6,6))),mane,bev=1.8*k); q=t(circ(13,10.6,.9)); p.add(q,'coal',flat=0,sep=False,cut=.35); p.add(t(circ(20.6,14.2,.6)),'coal',flat=0,sep=False,cut=.3)
def caltrop(p,x,y,k,mat='steel',tip=None):
    for a in(-90,35,145):
        c,s=math.cos(math.radians(a)),math.sin(math.radians(a)); L=9*k; p.add(poly((x-s*2.7*k,y+c*2.7*k),(x+c*L-s*.5,y+s*L+c*.5),(x+c*L+s*.5,y+s*L-c*.5),(x+s*2.7*k,y-c*2.7*k)),mat,bev=1.6*k+.2,mid=2.5,sep=False)
    p.add(circ(x,y,2.7*k),mat,bev=2*k,mid=2.7,sep=False)
def hand(f=lambda m:m):
    q=[(f(rect(x,y,w,11,1.2)),1.4,2.4,True) for x,y,w in((6.9,5.4,2.6),(9.9,3,2.7),(13,3,2.7),(16,5,2.5))]
    return q+[(f(line(5.4,17.6,2.6,12,2.9)),1.5,2.2,True),(f(rect(6.2,11.6,12.4,8.8,3)),3,2.4,False)]
def toll(p,y=9.5,mat='teal',rs=(6.2,9),x=2.4):
    for r in rs: p.add(arc(12+x,y,r,-46,46,1.6),mat,flat=3 if r==rs[0] else 2); p.add(arc(12-x,y,r,134,226,1.6),mat,flat=3 if r==rs[0] else 2)

# Shield Wall: three riveted steel plates side by side, the middle one in front, a bullet stopped dead
p=Pic()
for x in(.8,15.8): p.add(rect(x,5.6,7.4,15.8,1),'steel',bev=1.6,mid=1.4); p.add(rect(x+2.4,8,2.6,11,.4),'blue',bev=1,mid=1.4,sep=False)
p.add(rect(6,1.6,12,21,1.2),'steel',bev=1.8,mid=2.5); p.add(rect(9.2,5,5.6,14.4,.6),'blue',bev=1.6,mid=2.2); p.add(rect(6.4,10.4,11.2,3),'steel',bev=1.4,mid=2.6)
p.px('gold',3,(7,3),(16,3),(7,20),(16,20)); p.px('gold',4,(8,11),(15,11)); P['Shield Wall']=p

# Leap Slam: an armoured boot dropping from the sky, the floor bursting out from under it
def blast(rx,ry,k,x=12,y=20,n=12): return poly(*[(x+(rx if i%2==0 else rx*k)*math.cos(math.radians(i*180/n-90)),y+(ry if i%2==0 else ry*k)*math.sin(math.radians(i*180/n-90))) for i in range(2*n)])&(Y<23.3)
p=Pic(); p.add(line(4.6,1,4.6,7,1.4)|line(19.4,1.6,19.4,7.6,1.4),'ice',flat=3)
for q,i in((((.4,23),(.6,18.6),(3,19.4),(1.4,11.6),(6.4,16.4),(17.6,16.4),(22.8,10.6),(21,19.4),(23.6,18),(23.6,23)),1),(((2,23),(4.4,20),(3.6,15.8),(7,18.4),(17.4,18.4),(20.8,14.8),(19.8,20),(22,23)),2),(((5,23),(6.4,20),(17.8,20),(19,23)),3)): p.add(poly(*q),'fire',flat=i,sep=False)
p.add(poly((7.4,1.4),(14.6,1.4),(14.4,9.6),(18.8,13),(19.4,18),(6.6,18)),'steel',bev=3)
p.add(rect(6.6,1,8.8,2.8,.8),'gold',bev=1.2); p.add(line(7.4,10.4,14.2,10,1),'steel',flat=0,sep=False); p.add(line(13.6,14.6,15.6,11.4,.9),'steel',flat=0,sep=False)
p.add(rect(5.8,17,14.4,2.4,.6),'coal',bev=1,mid=2.4); P['Leap Slam']=p

# Cavalry Call: a war horse's head at the charge, steel over its face, a red mane
p=Pic(); horse(p,'wood','steel','red'); p.add(line(3,18.4,14,20,2.2),'blue',bev=1.1); p.px('gold',3,(8,19),(9,19)); P['Cavalry Call']=p

# Consecrate: the Holy Cross in flight, light streaming behind
p=Pic(); g=lambda m: shift(rot(m,32,12,11),1,.4)
p.add(line(2,14.4,5.4,12.4,1.4)|line(1.2,19,4.4,17,1.4)|line(9,23,11,19.6,1.4)|line(14,22.4,15.4,19.8,1.4),'fire',flat=3)
p.add(g(poly((9.2,22.4),(10.2,12.6),(3.4,13.8),(3.4,6.6),(10.2,7.8),(9,.6),(15,.6),(13.8,7.8),(20.6,6.6),(20.6,13.8),(13.8,12.6),(14.8,22.4))),'gold',bev=2.4,mid=2.5); p.add(g(circ(12,10.2,1.8)),'green',flat=3); p.px('green',4,(12,10)); P['Consecrate']=p

# Guardian's Oath: a knight with his arm round a smaller ally, a ring of light about them
p=Pic(); p.add(ring(12,12,10.6,1.9),'gold',bev=1.1,mid=2.7)
p.add(poly((12.4,21),(12.8,13.4),(18.6,13.4),(20,21)),'green',bev=2,mid=2.3); p.add(circ(15.8,10.8,2.7),'skin',bev=2,mid=2.6)
p.add(poly((3.6,21.6),(3.8,12.6),(6,10.4),(11.4,10.4),(13.4,12.6),(13.6,21.6)),'steel',bev=2.4,mid=2.2); p.add(line(12,13.4,18.6,16.2,2.6),'steel',bev=1.3,mid=2.6)
p.add(rect(5.4,3.4,6.6,7.2,1.8),'steel',bev=2,mid=2.8); p.add(rect(7,6,5,1.1)|rect(9,6,1,3.6),'coal',flat=0,sep=False); P["Guardian's Oath"]=p

# Lay on Hands: an open palm, a green cross of light in it
p=Pic()
for m_,b,i,s in hand(): p.add(m_,'skin',bev=b,mid=i,sep=s)
p.add(rect(7.4,20,10,2.8,.6),'gold',bev=1.2); p.add(rect(10.8,11.6,3,8,.4)|rect(8.3,14.1,8,3,.4),'green',bev=1.4,mid=2.8); p.spark('green',21,4,1); p.px('green',3,(3,5),(4,8),(21,11)); P['Lay on Hands']=p

# Bladed Dive: a sword whirling, two crescents of steel light round it
p=Pic(); p.add(arc(12,12,9.8,-170,-62,.6,3.4),'ice',bev=1.4,mid=2.6); p.add(arc(12,12,9.8,10,118,.6,3.4),'ice',bev=1.4,mid=2.6)
p.add(poly((9.4,11.4),(16.6,4.4),(20,4),(19.6,7.4),(12.6,14.6)),'steel',bev=1.7,mid=2.5); p.add(line(7,10.4,13.6,17,2.4),'gold',bev=1.1); p.add(line(5,19,9,15,2.4),'red',bev=1.1); P['Bladed Dive']=p

# The Gauntlet: a steel glove thrown down as a challenge, fingers spread
p=Pic()
for q,i in((line(7,9.4,2.4,14.4,3.8,3),2.7),(line(8.8,13,5.8,20.6,3.4,2.8),2.0),(line(17,13,20.2,19.4,3.2,2.6),1.9),(line(11.4,14,10.6,22,3.4,2.8),2.7),(line(14.4,14,15.6,21.6,3.4,2.8),2.4)): p.add(q,'steel',bev=1.7,mid=i)
p.add(poly((6.4,7.6),(17.6,7.6),(19,13),(17.4,15.6),(8,15.6),(6,12.4)),'steel',bev=2.8,mid=2.6); p.add(poly((3.4,.8),(20.6,.8),(17.8,7.6),(6.2,7.6)),'red',bev=2.4,mid=2.3); p.add(rect(2.8,.6,18.4,2.2,.6)|rect(5.6,6.6,12.8,2.2,.6),'gold',bev=1.1)
p.add(line(8.4,12.4,16.8,12.4,.9),'steel',flat=1,sep=False); P['The Gauntlet']=p

# Caltrop Run: a boot sprinting off, iron caltrops scattered behind
p=Pic(); p.put(BOOT,15,8.4,k=.78,a=-18); p.px('ice',3,(5,3),(6,3),(7,3),(3,7),(4,7),(5,7),(6,7)); caltrop(p,5.6,17.6,.62); caltrop(p,17,20,.46); P['Caltrop Run']=p

# Siege Bell: a ghostly teal bell, its toll ringing out either side
p=Pic(); p.put(BELL,12,12.6,k=.84,mat='teal'); toll(p); P['Siege Bell']=p

# Sanctum Glass: a pointed church window in coloured glass, leaded
def arch(x,b,w,h): r=w*.7; return rect(x-w/2,b-h,w,h)|(circ(x-w/2+r,b-h,r)&circ(x+w/2-r,b-h,r)&(Y<=b-h))
p=Pic(); p.add(arch(12.5,23,17,11),'steel',bev=1.4,mid=2.2); w=arch(12.5,21.4,13,10); p.add(w,'coal',flat=0,sep=False)
for a,b,c_,d,mt in((0,0,12,10,'violet'),(13,0,24,10,'blue'),(0,11,12,16,'red'),(13,11,24,16,'gold'),(0,17,12,24,'gold'),(13,17,24,24,'red')): p.add(w&rect(a,b,c_-a,d-b),mt,bev=1.6,mid=2.6,sep=False)
p.add(poly((12.5,7.6),(16.6,13.4),(12.5,19.2),(8.4,13.4)),'green',bev=2,mid=2.8); P['Sanctum Glass']=p

# Cannon Call: a cannon on its wheel, the ball leaving the muzzle in a flash
p=Pic(); p.add(star(17.6,6.4,6.4,3.4,8,-30),'fire',flat=2); p.add(star(17.6,6.4,4.8,2.8,8,-30),'fire',flat=3,sep=False)
p.add(poly((1,16),(8,12),(12,16),(4,22.6),(.6,22.6)),'wood',bev=1.6,mid=1.6); p.add(rot(rect(1.4,8.6,12.4,8,2),-34,8,14),'steel',bev=3,mid=2,amp=2); p.add(rot(rect(12.2,7.8,2.6,9.8,.6),-34,8,14),'steel',bev=1.1,mid=2.8)
p.add(circ(8.6,18,4.8),'wood',bev=1.4,mid=2.8); p.add(circ(8.6,18,3),'coal',flat=0,sep=False); p.add(rect(8.1,14.4,1,7)|rect(5,17.5,7,1),'wood',flat=3,sep=False); p.add(circ(8.6,18,1.4),'gold',flat=3,sep=False); p.add(circ(19,5,3),'coal',bev=2.6,mid=2.6,amp=2); P['Cannon Call']=p

# Tower Shield: one huge curved plate shield, gold rimmed, a boss in its middle
p=Pic(); t=poly((3.6,3.4),(8,1.6),(12,1),(16,1.6),(20.4,3.4),(20.4,20.6),(16,22.4),(12,23),(8,22.4),(3.6,20.6)); p.add(t,'gold',bev=1.3,mid=2.3); p.add(t&rect(5.8,3.6,12.4,16.8),'steel',bev=2.6,mid=2.3)
p.add(rect(10.8,3.6,2.4,16.8),'blue',flat=2,sep=False); p.add(rect(5.8,10.8,12.4,2.4),'blue',flat=2,sep=False); p.add(circ(12,12,4),'gold',bev=2.8,mid=2.6); P['Tower Shield']=p

# Earthshaker: the armoured boot has split the floor open, slabs tilted up and stars flying
p=Pic(); p.add(poly((1,22.6),(1,17),(7.4,14.2),(10.6,22.6)),'wood',bev=2,mid=2.2); p.add(poly((23,22.6),(23,16),(17,13.4),(13.4,22.6)),'wood',bev=2,mid=1.8); p.add(poly((7.4,15),(17,14.4),(13.6,22.8),(10.4,22.8)),'fire',flat=1); p.add(poly((9.2,16),(15.2,16),(12.6,22.8),(11.4,22.8)),'fire',flat=3,sep=False)
p.put(BOOT,12.4,8.6,k=.74,mat='steel'); stun(p,(3,10),(21,8),(4,3)); P['Earthshaker']=p

# Iron Will: the war horse all in iron, a lance couched level under its jaw
p=Pic(); horse(p,'steel','steel','blue',-.6,-1.8,.88); p.add(line(0,19.6,12,19.6,2.2),'wood',bev=1); p.add(poly((8.6,15.4),(12.4,17.4),(12.4,21.8),(8.6,23.8)),'gold',bev=1.4); p.add(poly((12,16.8),(23.8,19.6),(12,22.4)),'steel',bev=1.8,mid=2.6); P['Iron Will']=p

# Great Bell: the teal bell grown huge, swinging from its beam, the toll throwing stun stars
p=Pic(); g=lambda m: rot(shift(m,1.6,0),14,13.6,3)
b=poly((5.4,16.6),(6.6,8.4),(8.8,4.8),(12,3.4),(15.2,4.8),(17.4,8.4),(18.6,16.6),(20.8,19.6),(3.2,19.6))
p.add(g(circ(12,20.6,2.1)),'gold',bev=1.4); p.add(g(b),'teal',bev=3.4,mid=2.1); p.add(g(rect(5.4,14.2,13.2,2)),'gold',bev=1,mid=2.6,sep=False); p.add(rect(3,.8,20,2.8,.8),'wood',bev=1.3); p.add(rect(11.2,.4,4.8,4,.8),'steel',bev=1.2)
stun(p,(21,7),(21,20),(2,7)); P['Great Bell']=p

# Sacred Ground: the Holy Cross planted, rings of light spreading over the floor
p=Pic(); p.add(ell(12,18.4,11.6,4.6),'fire',flat=2); p.add(ell(12,18.4,9.4,3.4),'gold',flat=1,sep=False); p.add(ell(12,18.4,7,2.4),'fire',flat=3,sep=False); p.add(ell(12,18.4,4.6,1.4),'fire',flat=4,sep=False)
p.add(poly((9.8,18.4),(10.4,10.4),(4.4,11.4),(4.4,5.2),(10.4,6.2),(9.4,.8),(14.6,.8),(13.6,6.2),(19.6,5.2),(19.6,11.4),(13.6,10.4),(14.2,18.4)),'gold',bev=2.2,mid=2.6); p.add(circ(12,8.3,1.6),'green',flat=3); p.px('green',4,(11,7)); P['Sacred Ground']=p

# Bulwark: the ring of light round a stone shield topped like a castle wall
p=Pic(); p.add(ring(12,12,10.4,2.6),'gold',bev=1.3,mid=2.7)
p.add(poly((5,4),(8,4),(8,6),(10.4,6),(10.4,4),(13.6,4),(13.6,6),(16,6),(16,4),(19,4),(19,13),(16.4,18),(12,21.4),(7.6,18),(5,13)),'steel',bev=2.2,mid=2.2)
p.add(rect(5.4,9,13.2,.9)|rect(6.4,13.6,11.4,.9)|rect(9,6.6,.9,2.4)|rect(14.2,9.4,.9,4.4)|rect(9,14,.9,4.4),'steel',flat=0,sep=False); P['Bulwark']=p

# Miracle: two cupped hands lifting a shining green heart
p=Pic()
for a in range(-150,-20,30): c,s=math.cos(math.radians(a)),math.sin(math.radians(a)); p.add(line(12+c*8,9.4+s*7.6,12+c*11.4,9.4+s*9.6,1.5),'gold',flat=3)
p.put(HEART,12,9.4,k=.6,mat='green')
for f in(lambda m:m,flip):
    for i in(0,1,2): p.add(f(path([(1.8+i*2.4,9.8+i*2),(3+i*2.2,14+i*1.4),(7+i*1.4,18)],2.5)),'skin',bev=1.3,mid=2.6-i*.3)
    p.add(f(poly((5.6,16),(9,15.6),(11.9,17.4),(11.9,21),(7.4,21))),'skin',bev=2.2,mid=2.4,sep=False); p.add(f(rect(6.4,20.6,5.4,2.6,.4)),'gold',bev=1.1)
P['Miracle']=p

# Rose Window: a round window of glass petals about a gold heart
p=Pic(); p.add(circ(12,12,11.2),'steel',bev=1.5,mid=2.2); p.add(circ(12,12,9.4),'coal',flat=0,sep=False)
for i,mt in enumerate(('red','violet','blue','red','violet','blue')): p.add(rot(ell(12,6.6,2.7,3.4),i*60),mt,bev=1.8,mid=2.7,sep=False)
for i in range(6): p.add(rot(circ(12,3.9,1.1),30+i*60),'green',flat=3,sep=False)
p.add(circ(12,12,2.7),'gold',bev=1.8,mid=2.8); P['Rose Window']=p

# Coup de Grace: the sword driven straight down through a skull
p=Pic(); p.add(arc(12,12,10.6,-75,35,.6,3.2),'red',bev=1.4,mid=2.6); p.add(arc(12,12,10.6,105,215,.6,3.2),'red',bev=1.4,mid=2.6)
p.put(SKULL,12,16.2,k=.76); p.add(poly((9.8,5.4),(14.2,5.4),(13.8,11),(12,13.4),(10.2,11)),'steel',bev=1.7,mid=2.5); p.add(rect(6.8,4,10.4,2.4,.8),'gold',bev=1.2); p.add(rect(10.9,.6,2.2,3.8),'wood',bev=1.1); P['Coup de Grace']=p

# Iron Grip: a steel fist raised and clenched tight, the force of it bursting off the knuckles
def fist(p,mat,f=lambda m:m):
    p.add(f(rect(4,8,16,9,3)),mat,bev=2.4,mid=1.5)
    for i,h in enumerate((5.4,4.2,4.2,5.6)): p.add(f(rect(4+i*4,h,4,12.6-h,1.7)),mat,bev=1.8,mid=2.6); p.add(f(rect(4.4+i*4,h+3.4,3.2,.9)),mat,flat=1,sep=False)
    p.add(f(line(5.4,15.6,15,12.6,3.8)),mat,bev=2,mid=2.7)
p=Pic()
for q in((12,.6,12,2.4),(5,1.4,6.2,3.4),(19,1.4,17.8,3.4),(1,6,2.6,7.4),(23,6,21.4,7.4)): p.add(line(*q,1.5),'fire',flat=3)
p.add(poly((7.6,15),(16.4,15),(17.6,23),(6.4,23)),'steel',bev=2,mid=2); p.add(rect(5.6,20.6,12.8,2.4,.5),'gold',bev=1.1); fist(p,'steel'); P['Iron Grip']=p

# Barbed Iron: a heap of caltrops, the great one in front, every point bloodied
p=Pic()
for x,y,k in((4.4,5.8,.5),(19.6,5.8,.5),(12,14.4,1.14)):
    caltrop(p,x,y,k)
    for a in(-90,35,145): c,s=math.cos(math.radians(a)),math.sin(math.radians(a)); p.add(line(x+c*6.4*k,y+s*6.4*k,x+c*9.4*k,y+s*9.4*k,1.8*k+.7,.9),'red',flat=2,sep=False)
p.px('red',3,(4,16),(20,16),(12,22)); p.px('red',2,(4,17),(20,17),(12,23)); P['Barbed Iron']=p

# Siege Powder: the cannonball falling in flames, a bigger blast about to break the boards
p=Pic(); p.add(poly((21.5,.5),(8,8),(16,16)),'fire',flat=1); p.add(poly((19.5,3),(9.5,9.5),(14.5,14.5)),'fire',flat=2,sep=False); p.add(poly((17,6),(11,10),(14,13)),'fire',flat=3,sep=False); p.add(circ(9.6,13.6,5.6),'coal',bev=4,mid=2.2,amp=2)
p.px('steel',4,(7,10),(8,10),(7,11)); p.add(rect(1,20.6,22,2),'wood',mid=1.6); p.px('fire',3,(3,18),(17,18),(19,16)); P['Siege Powder']=p

# Bodkin Points: three burning arrows raining down, long square steel points first
p=Pic()
for x,y in((4.4,1.2),(19.6,.2),(12,3)):
    p.add(poly((x-3,y+11.4),(x-3,y+7),(x-1.4,y+8.4),(x-.4,y+4.6),(x+1.4,y+7.4),(x+3,y+5.6),(x+3,y+11.4)),'fire',flat=2); p.add(rect(x-1,y+1,2,11),'wood',bev=1,mid=2.4)
    p.add(poly((x-3,y-.4),(x-.8,y+1.6),(x+.8,y+1.6),(x+3,y-.4),(x+3,y+2.6),(x,y+5),(x-3,y+2.6)),'red',bev=1.4,mid=2.3); p.add(poly((x-3,y+11),(x+3,y+11),(x+2.2,y+14.4),(x,y+20.6),(x-2.2,y+14.4)),'steel',bev=2,mid=2.5)
P['Bodkin Points']=p

# Windlass: the ballista from above, its string wound back by a big winch wheel
p=Pic(); g=lambda m: rot(m,40)
p.add(g(arc(12,12.6,10.6,-162,-18,2.8,ry=8.6)),'wood',bev=1.4,mid=2.4); p.add(g(line(2.4,10,12,16,1)|line(21.6,10,12,16,1)),'bone',flat=2,sep=False)
p.add(g(rect(9.8,3.4,4.4,17,.8)),'wood',bev=1.6,mid=2); p.add(g(rect(11.2,1,1.6,15)),'steel',flat=3); p.add(g(poly((9.4,2.4),(12,-2.4),(14.6,2.4))),'steel',bev=1.4,mid=2.6)
p.put(GEAR,7,17.4,k=.52,mat='gold'); P['Windlass']=p

# Plate Armour: a polished breastplate with shoulder plates
p=Pic(); p.add(ell(4.6,6.6,4.2,4,-20)|ell(19.4,6.6,4.2,4,20),'steel',bev=2.6,mid=2.2)
b=poly((6.6,3.4),(9.6,2.4),(10.4,5),(13.6,5),(14.4,2.4),(17.4,3.4),(19,8),(18.4,14),(16.4,17),(18.6,22),(5.4,22),(7.6,17),(5.6,14),(5,8)); p.add(b,'steel',bev=3,mid=2.5)
p.add(rect(11.5,6,1,10),'steel',flat=1,sep=False); p.add(poly((6.8,16),(17.2,16),(17.4,18.2),(6.6,18.2)),'gold',bev=1.1); p.add(path([(9.2,2.8),(10.4,5.4),(13.6,5.4),(14.8,2.8)],1.4),'gold',bev=1); p.add(circ(12,10,1.7),'blue',bev=1.3,mid=2.6); P['Plate Armour']=p

# Quake Hammer: the warhammer's face driven into the floor, splitting it
p=Pic(); p.add(star(9,17.4,10.4,5.4,9,-90)&(Y<18.6),'fire',flat=2); p.add(rect(0,18,24,5.4,.6),'wood',bev=1.8,mid=1.8); p.add(path([(8.6,18),(6,20.4),(8,24)],2.2)|path([(13,18),(17.4,20),(16,24)],2)|path([(6,20.4),(1.6,21.6)],1.2)|path([(17,20),(22,21)],1.2),'fire',flat=3,sep=False)
g=lambda m: rot(m,-10,9,18); p.add(g(line(12,9.4,24.6,5,3)),'wood',bev=1.4,mid=2.6); p.add(g(rect(4.8,3,8.4,14)),'steel',bev=3,mid=1.9); p.add(g(rect(3,1.4,12,3.6,1)),'steel',bev=1.7,mid=2.5); p.add(g(rect(3,13.6,12,4.2,1)),'steel',bev=1.8,mid=2.6); p.add(g(rect(11.6,7,3.4,4.6,.6)),'gold',bev=1.3,mid=2.5); p.add(rect(19.4,12.6,2.4,2.4)|rect(17,9.8,1.4,1.4),'wood',flat=3); P['Quake Hammer']=p

# Breacher: the war lance punching through a brick wall
p=Pic(); w=rect(12.6,.6,8,22.8)&~circ(12,11.6,3); p.add(w,'red',bev=1.4,mid=1.7)
for y in(5,18): p.add(rect(12,y,9,.9),'coal',flat=0,sep=False)
for x,y in((16.2,.8),(16.2,19)): p.add(rect(x,y,.9,4.2)&w,'coal',flat=0,sep=False)
p.add(star(16.4,11.6,6.4,4.2,8,-70),'fire',flat=3); p.add(rect(22,6,1.8,1.8)|rect(21.6,16.4,2,2),'red',flat=3); p.add(rect(0,10.4,11,2.8),'wood',bev=1.2,mid=2.4); p.add(poly((2.4,12.8),(9,12.8),(9,18.6),(5.7,16.4),(2.4,18.6)),'blue',bev=1.4,mid=2.4)
p.add(poly((8,7),(12.6,7.4),(23.8,11.8),(12.6,16.2),(8,16.6),(10,11.8)),'steel',bev=2.4,mid=2.5); P['Breacher']=p

# Long Haft: a halberd held upright on a very long pole, the sweep of its blade behind it
p=Pic(); p.add(arc(13.4,10,10,100,172,.8,3),'ice',bev=1.4,mid=2.7)
p.add(rect(12.6,1,2.6,22.6),'wood',bev=1.3,mid=2.4); p.add(poly((11.8,4.4),(13.9,-.6),(16,4.4)),'steel',bev=1.6,mid=2.7)
p.add(poly((13,5),(9,5),(6,1.4),(3.2,4.4),(2.4,8.4),(3.2,12.4),(6,15.4),(9,11.6),(13,11)),'steel',bev=2.2,mid=2.6); p.add(poly((14.8,5.6),(18.6,5.4),(22.4,10.6),(18.4,9.4),(14.8,10)),'steel',bev=1.6,mid=2.1); p.add(rect(11.8,4,4.2,2,.4)|rect(11.8,10,4.2,2,.4),'gold',bev=1.1); p.add(rect(12,20.8,3.8,2.6,.6),'gold',bev=1.1); P['Long Haft']=p

# Iron Boss: the blue kite shield, its great domed boss ringing from a blow
p=Pic(); k_=poly((3.8,4.4),(7.8,1.8),(12,1),(16.2,1.8),(20.2,4.4),(19.4,11),(16.4,17.4),(12,23.2),(7.6,17.4),(4.6,11))
p.add(k_,'steel',bev=1.5,mid=2.4); p.add(scale(k_,.78,12,10.6),'blue',bev=2.4,mid=2); p.add(rect(11.2,13,1.6,8)&scale(k_,.78,12,10.6),'gold',flat=2,sep=False); p.add(circ(12,9.6,5),'steel',bev=1.5,mid=1.7); p.add(circ(12,9.6,3.7),'gold',bev=3.6,mid=2.7,amp=2)
p.add(arc(12,9.6,11,-28,28,1.4)|arc(12,9.6,11,152,208,1.4),'gold',flat=3); P['Iron Boss']=p

# Pilgrim's Staff: the lantern-headed staff, its light green with healing
p=Pic(); p.add(line(3,22.4,13.4,9.6,2.6),'wood',bev=1.3,mid=2.4); p.add(line(6.4,15.4,10.4,18.6,1.6),'gold',bev=1)
g=lambda m: rot(m,39,15.6,7); p.add(g(rect(11.4,1.6,8.4,2.4,.8)|rect(11.4,10,8.4,2.4,.8)|poly((13,2),(15.6,-1),(18.2,2))),'gold',bev=1.2); p.add(g(rect(12.2,3.8,6.8,6.4)),'green',bev=3,mid=3,amp=1.4); p.add(g(rect(12,3.8,1.1,6.4)|rect(18,3.8,1.1,6.4)),'gold',flat=1,sep=False)
p.add(rect(3.6,3,2.2,6.6,.3)|rect(1.4,5.2,6.6,2.2,.3),'green',bev=1.1,mid=2.8); P["Pilgrim's Staff"]=p

# Daybreak: the longsword laid level as the horizon, the sun rising over its blade
p=Pic(); C=(14,16)
for a in range(-180,1,30): c,s=math.cos(math.radians(a)),math.sin(math.radians(a)); r=11.6 if a in(-150,-90,-30) else 10; p.add(line(C[0]+c*7.8,C[1]+s*7.8,C[0]+c*r,C[1]+s*r,2.2,1.2)&(Y<15.4)&(X<23.4),'fire',flat=2)
p.add(circ(*C,6.8)&(Y<17),'gold',bev=5,mid=3); p.add(poly((7,16),(20.6,16),(23.6,17.8),(20.6,19.6),(7,19.6)),'steel',bev=1.7,mid=2.6); p.add(rect(5.6,12.6,2.6,10.4,.9),'gold',bev=1.3); p.add(rect(1.6,16.7,4.4,2.2),'blue',bev=1.1); p.add(circ(1.8,17.8,1.7),'gold',bev=1.2); p.add(rect(10,21,11,1.2,.4),'fire',flat=2); P['Daybreak']=p

# Thick Incense: a gold censer on its chains, drowned in rolling smoke
p=Pic(); p.add(circ(4.4,5.6,3.4)|circ(8.6,3.6,2.6)|circ(3.4,10.4,2.6)|circ(19.8,6.4,3.2)|circ(20.6,11,2.6)|circ(16,3.8,2.4),'bone',bev=3,mid=2.1)
p.add(line(12,.4,12,6,1.6),'steel',bev=.8,mid=2.8); p.add(poly((6.4,11),(8,8),(10.6,6.6),(12,4.4),(13.4,6.6),(16,8),(17.6,11)),'gold',bev=1.8,mid=2.6); p.add((circ(12,12.4,6.2)&(Y>11.6))|rect(9.6,18,4.8,3),'gold',bev=3,mid=2.3); p.add(rect(5.2,10.6,13.6,1.8,.4),'gold',bev=1,mid=3)
p.add(rect(8.4,14,1.6,2)|rect(11.2,14.4,1.6,2)|rect(14,14,1.6,2),'fire',flat=2,sep=False); p.add(circ(3.8,18.6,3.4)|circ(8.6,20.4,2.8)|circ(20.2,18.8,3.2)|circ(15.6,20.6,2.6)|rect(3.8,19,16.4,4,1.6),'bone',bev=3,mid=2.5); P['Thick Incense']=p

# Whirling Sabres: two curved sabres chasing each other round
p=Pic()
for f in(lambda m:m,lambda m:rot(m,180)):
    p.add(f(curve((8.4,6.4),(18.4,2.4),(21.4,13),3.6,.6)|curve((9,7.4),(16.6,5),(21,12),2.4,.6)),'steel',bev=1.6,mid=2.6); p.add(f(line(7.6,3,9.2,9.6,2.2)),'gold',bev=1.1); p.add(f(line(4,8.4,7.6,6.8,2.4)),'red',bev=1.1)
P['Whirling Sabres']=p

# Lunar Arc: the greatsword flying across a crescent moon
p=Pic(); p.add(circ(10.6,12.6,10.2)&~circ(15.4,8.6,8.6),'ice',bev=2.6,mid=2.6); p.add(poly((9.6,11.6),(18.6,2.4),(22.8,1.2),(21.6,5.4),(12.4,14.4)),'steel',bev=1.9,mid=2.5); p.add(line(11.4,12.6,19.6,4.4,.8),'steel',flat=1,sep=False); p.add(line(6.8,9.8,14.2,17.2,2.6),'gold',bev=1.2); p.add(line(5.6,18.4,9.4,14.6,2.6),'violet',bev=1.2); p.add(circ(5,19,1.8),'gold',bev=1.2); P['Lunar Arc']=p

# Duelist's Edge: a rapier's thin blade through two enemy shots
p=Pic(); p.add(line(1.8,22.2,6.4,17.6,2.4),'wood',bev=1.1); p.add(curve((9.6,19),(8,23),(2.8,21.8),1.4),'gold',bev=.9,mid=1.8); p.add(line(8,16,22.8,1.2,2.4,1.2),'steel',bev=1.1,mid=2.8); p.add(rot(rect(3.4,14.6,9.8,2.8,1.3),45,8.3,16),'gold',bev=1.5,mid=2.6)
for x,y in((12.5,11.5),(18.5,5.5)): p.add(circ(x,y,2.5),'red',bev=2.2,mid=2.6)
P["Duelist's Edge"]=p

# Counter Hammer: a gold fist in a blue coiled cuff, slammed down into a burst
p=Pic(); p.add(blast(12.2,9,.66,12,18.6,11),'fire',flat=2); p.add(blast(10,6.6,.66,12,19,11),'fire',flat=3,sep=False)
p.add(rect(6.6,.4,10.8,7,.8),'blue',bev=2.4,mid=2.2); p.add(rect(6.6,1.6,10.8,1.1)|rect(6.6,4,10.8,1.1),'ice',flat=3,sep=False); fist(p,'gold',lambda m: shift(vflip(m),0,.4)); P['Counter Hammer']=p

# Steadfast Faith: the heater shield brimming with gold light, a white sword held before it
p=Pic(); s_=poly((2.4,4.4),(12,2.6),(21.6,4.4),(21,12.4),(18,18),(12,22.6),(6,18),(3,12.4)); p.add(s_,'steel',bev=1.4,mid=2.6); p.add(scale(s_,.78,12,11.6),'gold',bev=4,mid=3,amp=1.5)
p.add(poly((10.6,11),(10.6,2.4),(12,.2),(13.4,2.4),(13.4,11)),'steel',bev=1.3,mid=3); p.add(rect(7.4,10.4,9.2,2.4,.8),'blue',bev=1.2,mid=2.4); p.add(rect(11,12.6,2,4.4),'blue',bev=1,mid=1.8); p.add(circ(12,17.6,1.6),'blue',bev=1.1,mid=2.6); P['Steadfast Faith']=p

# Live Wire: a coiled blue gauntlet clenched round a live bolt of lightning
p=Pic(); p.add(poly((21.6,.2),(14.6,.2),(9.6,9),(9.6,14.6),(13,15),(8.4,23.8),(21,13.4),(21,9.4),(16.4,8.6)),'gold',bev=1.8,mid=2.8)
p.put(FIST,11.6,12,k=.92,mat={'skin':'blue'}); p.add(rect(8.6,10.6,5.4,2.7,1.3),'ice',bev=1.3,mid=2.4); p.add(rect(0,9,4.2,6,.6),'steel',bev=1.5,mid=1.8); p.add(rect(3.4,7.8,2.4,8.4,.8),'ice',bev=1.2,mid=2.2)
p.px('gold',4,(22,6),(23,5),(22,17),(23,18),(6,3),(7,4),(3,20),(4,19)); P['Live Wire']=p

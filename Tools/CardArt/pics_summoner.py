from kit import *
from motifs import *
P={}
def sym(m): return m|flip(m)
def both(p,mat,i,*pts): return p.px(mat,i,*pts,*[(23-x,y) for x,y in pts])
def grid(pic,x0,y0,mat,rows,mir=False,sep=True,**L):
    """pixels by hand: a digit is a shade of mat, a letter one of L's (material, shade), a dot nothing"""
    on=[]
    for j,r in enumerate(rows):
        for i,c in enumerate(r[::-1] if mir else r):
            if c!='.': on.append((x0+i,y0+j)+((mat,int(c)) if c.isdigit() else L[c]))
    for x,y,m,i in on: pic.px(m,i,(x,y))
    return pic
# Golem Wall: three basalt golems shoulder to shoulder, embers for eyes
p=Pic()
for m in(lambda q:q,flip): p.add(m(rect(1.4,17,2.4,5)|rect(5,17,2.4,5)),'coal',mid=2.2); p.add(m(rect(.6,9.6,8,8.6,1.4)),'coal',mid=2.7); p.add(m(rect(2,4.6,5,5,1)),'coal',mid=3)
both(p,'fire',3,(3,7),(5,7)); both(p,'fire',2,(3,12),(4,13),(3,14))
p.add(rect(8,18,3.4,5,.6)|rect(12.6,18,3.4,5,.6),'steel',mid=1.4); p.add(sym(rect(5,9.6,4,9,1.6)),'steel',mid=1.7); p.add(poly((7.6,9),(16.4,9),(15.6,18.6),(8.4,18.6)),'steel',mid=1.8); p.add(rect(8.6,3,6.8,6.6,1.2),'steel',mid=2)
p.px('coal',0,*[(x,6) for x in range(9,15)]); both(p,'fire',3,(10,6)); p.px('fire',2,(12,11),(11,12),(12,13),(12,14),(13,15),(11,15)); p.px('fire',3,(12,13)); P['Golem Wall']=p
# Earthquake: the ground cracked open, a burning rift down it, rocks thrown up
p=Pic(); g=poly((1.4,12.4),(8.6,10.6),(10.6,14),(8.6,16),(11,18.4),(9.4,22.4),(4,21.4),(1.6,18)); p.add(poly((8,10.8),(16,10.8),(14.6,14),(16.4,16),(13.4,19),(12,23),(9,22),(10,18),(7.6,16)),'fire',flat=2)
p.add(poly((9.8,11.6),(13.8,11.6),(12.8,14),(14.2,16),(11.6,18.6),(11,21.4),(11,18),(9.4,16)),'fire',flat=3,sep=False)
p.add(g,'wood',mid=1.8); p.add(flip(g),'wood',mid=1.8)
p.add(poly((9.4,2.6),(14,1.8),(15.6,5.4),(12.4,8),(9,6.4)),'wood',mid=2.3); p.add(poly((3.4,5),(6.4,4.4),(7,7.4),(4.4,8.6)),'wood',mid=2.3); p.add(poly((18.4,4),(21.4,5),(20.4,8),(17.6,7)),'wood',mid=2.1)
p.px('fire',3,(8,9),(16,8),(2,9),(17,2)); P['Earthquake']=p
# Force Pact: a red enemy bound in violet soul chains
p=Pic(); p.add(poly((3.4,22),(4.4,15.4),(8,13),(16,13),(19.6,15.4),(20.6,22)),'red',mid=1.7); p.add(sym(poly((7,6.4),(3.2,5.4),(3,1),(5.6,3.2),(9,3.6))),'bone',mid=2.3)
p.add(circ(12,8.4,6.4)|rect(7.4,10,9.2,4.6,1.6),'red',mid=2.1); both(p,'gold',4,(8,8),(9,9),(9,8)); both(p,'gold',3,(10,9)); both(p,'red',0,(7,7),(8,7),(9,7),(10,8)); p.px('red',0,*[(x,12) for x in range(9,15)]); both(p,'bone',3,(9,12),(11,12))
for i,(x,y) in enumerate(((3.6,16.4),(7.6,18.4),(12,19.2),(16.4,18.4),(20.4,16.4))): p.add(ring(x,y,1.9,1.5) if i%2==0 else ell(x,y,2.4,1.2,0),'violet',mid=2.9)
P['Force Pact']=p
# Mending Web: a violet spider with a green cross on its back, climbing out of its silver web
def spider(p,x,y,k,mat='violet',mid=2,lmid=2.4,w=1.5):
    T=lambda m: shift(scale(m,k),x-12,y-12); w=w/k
    L=path([(12,10),(6,4.4),(3,8)],w)|path([(12,11),(4.6,9.4),(1.4,14)],w)|path([(12,12),(5,14),(3.4,19)],w)|path([(12,13),(7,17),(7.4,22)],w)
    p.add(T(sym(L)),mat,mid=lmid); p.add(T(ell(12,15.4,5,5.4)),mat,mid=mid); p.add(T(circ(12,7.6,3.4)),mat,mid=mid+.2)
p=Pic()
for a in(4,31,59,86): p.ln('bone',2,(1,1),(1+21*math.cos(math.radians(a)),1+21*math.sin(math.radians(a))))
for r in(5,8.6,12.4,16.2,20):
    q=[(1+r*math.cos(math.radians(a)),1+r*math.sin(math.radians(a))) for a in(4,31,59,86)]
    for a,b in zip(q,q[1:]): m=(1+((a[0]+b[0])/2-1)*.9,1+((a[1]+b[1])/2-1)*.9); p.ln('bone',3,a,m); p.ln('bone',3,m,b)
spider(p,14.2,13.4,.8); p.px('green',3,*[(x+a,y+b) for x,y in((13,13),(11,15),(13,15),(15,15),(13,17)) for a in(0,1) for b in(0,1)]); p.px('green',4,(13,13),(11,15),(13,15)); p.px('pink',4,(12,9),(15,9)); P['Mending Web']=p
# Phoenix: the firebird, wings thrown up, burning tail plumes
p=Pic()
p.add(sym(curve((11,16),(8.6,18.6),(5,19.8),2.4,1.6)),'fire',mid=1.6); p.add(line(12,15,12,22.8,3,1.4),'fire',mid=2.2)
w=poly((11,16),(6,15.4),(3.4,12.6),(5,12.4),(1.4,9.2),(3.6,9),(.6,4.6),(3,5),(2.6,.6),(6.4,4.4),(9,8.4),(11,10)); p.add(sym(w),'fire',flat=2)
p.add(sym(poly((11,14.2),(7,12.4),(4.8,8.4),(4.4,4.4),(7.4,8),(11,11.4))),'fire',flat=3,sep=False)
p.add(ell(12,14,2.7,4.6)|poly((10.6,12),(10.4,6.6),(13.6,6.6),(13.4,12)),'fire',mid=2.9); p.add(poly((11.4,4),(8.8,.4),(11.8,2),(12.4,-.2),(13.2,2.2),(15,1.4),(13.6,4)),'gold',mid=2.4)
p.add(poly((14,4.8),(17.8,6.4),(14,7.8)),'gold',mid=2.8); p.add(circ(12.4,6,2.6),'fire',mid=3); p.add(circ(13.2,5.6,.6),'coal',flat=4,sep=False); P['Phoenix']=p
# Soul Lantern: a gold lantern with a little green soul in it
def lantern(p,x=12,y=12,k=1,a=0,mat='gold',glass='teal'):
    T=lambda m: shift(rot(scale(m,k),a),x-12,y-12)
    p.add(T(arc(12,4.6,3.2,-190,10,1.5)),mat,mid=1.8); p.add(T(poly((9,4.4),(15,4.4),(18.4,8),(5.6,8))),mat,mid=2.3); p.add(T(rect(6.4,7.8,11.2,11)),glass,flat=0); 
    p.add(T(rect(6,7.4,1.6,12)|rect(16.4,7.4,1.6,12)),mat,mid=1.7); p.add(T(rect(4.8,18.4,14.4,3.4,1)),mat,mid=2.1); return T
def soul(p,x,y,k=1,mat='teal',lean=0,i=(2,3)):
    """a flame-shaped spirit, about 10 wide and 13 high at k=1"""
    T=lambda m: shift(scale(m,k),x-12,y-12)
    b=circ(12,14,5)|poly((7.1,13.4),(8.4,9),(11+lean,3.6),(12.4+lean*.3,7.4),(15.4,9.4),(16.9,13.4)); p.add(T(b),mat,mid=i[0]+.4)
    return T
p=Pic(); lantern(p); soul(p,12,12.4,.86,'teal'); p.px('coal',0,(10,14),(10,13),(13,14),(13,13)); p.px('teal',4,(11,10),(11,11)); p.px('teal',3,(2,9),(21,12),(3,15)); P['Soul Lantern']=p
# Bat Swarm: bats swooping, the first one close
def bat(p,x,y,k,mid=2):
    q=sym(poly((12,8.6),(10.2,5.4),(9.6,8.8),(7.6,8),(3.4,3.6),(.2,5.4),(.6,14),(3.4,11.4),(5.4,14.6),(8,12.4),(10,16.4),(12,18)))
    return p.add(shift(scale(q,k),x-12,y-12),'violet',mid=mid)
p=Pic(); bat(p,4.8,4.4,.4); bat(p,19.2,4.4,.4)
p.add(sym(poly((10,12.4),(7,9.6),(3,8.6),(.4,11.6),(.6,21),(3.2,17.6),(5.4,20.4),(7.4,17),(10,19.4))),'violet',mid=1.8); 
for x,y in((3.2,17.6),(7.4,17)): p.ln('violet',2,(x,y-.6),(6.6,10.6)); p.ln('violet',2,(24-x,y-.6),(17.4,10.6))
p.add(ell(12,16,3.6,5.2)|sym(poly((8.6,13.4),(8,7.4),(11.8,11.2))),'violet',mid=2.6); p.add(sym(poly((9.2,13.8),(11.4,15),(10,15.8))),'gold',flat=4,sep=False); p.add(sym(poly((10,17.6),(11.4,17.6),(10.8,19.6))),'bone',flat=4,sep=False); P['Bat Swarm']=p
# Hydra: three green heads on curling necks, the middle one facing you
p=Pic(); n=curve((8.6,22),(1.4,19),(5.6,12),3.6,3); p.add(sym(n),'green',mid=1.6)
p.add(poly((4,23),(5.4,20),(9,18),(15,18),(18.6,20),(20,23)),'green',mid=1.5); p.add(line(12,21,12,8,4.6,4),'green',mid=1.9)
for y in(12,14.2,16.4,18.6): p.ln('gold',2,(11,y),(13,y))
p.add(sym(poly((8,14.4),(3.4,14),(.6,15.4),(2.2,12.8),(.2,11.6),(2.4,8.4),(5.4,7),(7.6,5),(7.4,8),(8.8,10.4))),'green',mid=2.3); p.ln('green',3,(2.2,12.6),(5.6,12.2)); p.ln('green',3,(21.8,12.6),(18.4,12.2)); p.add(sym(circ(4.6,9.8,.8)),'gold',flat=4,sep=False)
p.add(sym(poly((9,3.4),(7.4,.2),(11,1.8)))|poly((8,3.4),(10,1.4),(14,1.4),(16,3.4),(15.4,7),(13.4,9.8),(10.6,9.8),(8.6,7)),'green',mid=2.6)
p.add(sym(poly((9.2,3.8),(11.4,5.2),(9.8,5.8))),'gold',flat=4,sep=False); p.ln('green',0,(11.3,8.2),(11.3,8.3)); p.ln('green',0,(12.7,8.2),(12.7,8.3)); P['Hydra']=p
# Alpha Call: a wolf sitting up to howl at a blood moon
p=Pic(); p.add(circ(13,10.2,9.6),'red',mid=2)
p.add(curve((5,20.6),(.8,21.6),(1.4,15.6),2.8,1.4),'steel',mid=1.4); p.add(line(12.6,15,13,22.4,2.6),'steel',mid=.9)
p.add(poly((9.6,8.6),(15.4,9),(17,13),(15.6,18),(10,21),(4.8,20),(5.8,14)),'steel',mid=1.8); p.add(ell(7.6,18.6,4.4,4.2),'steel',mid=1.7); p.add(path([(15.4,14),(15.6,22.2)],2.8,2.4)|rect(14.4,21,4,1.8,.6),'steel',mid=2.2)
p.add(poly((9.2,10),(6.6,5),(11.6,6.4),(14,5),(17.6,.6),(19.4,1.6),(17,6.4),(20,5.4),(20,7),(16,10.6),(12,12)),'steel',mid=2.4); p.px('coal',0,(18,0),(19,1),(13,7),(14,7)); p.px('steel',0,(8,6),(9,7),(16,8),(17,7)); P['Alpha Call']=p
# Stampede: a spirit bison at full charge, dust kicked up behind it
p=Pic()
p.add(path([(8.4,14),(9.4,18),(7.6,22)],2.6,2)|path([(15,15),(19,17.6),(19.4,21.6)],2.6,2),'teal',mid=1.1); p.add(path([(5,14),(4.8,17.6),(1.8,20.6)],3,2.2)|path([(12.4,15),(15.2,18.4),(13.8,22.2)],3,2.2),'teal',mid=2.1)
p.add(curve((4,10.6),(.8,9),(1,5.4),1.6),'teal',mid=2.4); p.add(ell(6.4,12.6,4.8,4)|ell(12.4,10,6.2,6.6)|poly((3.4,9.6),(9,4),(10,16),(5,16.4)),'teal',mid=2.3)
p.add(poly((13,8),(17,6.6),(21,9),(22.8,14),(21.4,17),(18.4,17),(17,20),(14.4,16.4),(12.6,12)),'teal',mid=1.2); p.add(curve((15.4,8.6),(20.4,8),(20,2.4),2.8,1),'bone',mid=3)
p.px('gold',4,(19,11),(20,11)); p.px('gold',3,(19,12)); p.px('teal',4,(22,14)); p.px('teal',3,(0,15),(1,17),(4,22),(5,20)); P['Stampede']=p
# Octopus Familiar: a violet octopus with big round eyes, arms curling
def octo(p,arms,y=0,mat='violet'):
    for a in arms: p.add(a,mat,mid=1.9)
    p.add(shift(ell(12,8.6,7.2,7)|rect(7,9,10,7,3),0,y),mat,mid=2.3)
A=[curve((8,14),(1,14),(2,8.6),2.4,1.4),curve((8.6,15),(1.6,18),(4.4,21.6),2.4,1.4),curve((10.6,15.6),(8,18),(9.4,22),2.4,1.5)]
p=Pic(); octo(p,[flip(a) for a in A]+A)
p.add(sym(circ(8.6,10.2,2.6)),'bone',flat=4); both(p,'coal',0,(8,10),(9,10),(8,11),(9,11)); both(p,'bone',4,(8,10)); both(p,'bone',2,(8,12),(9,12)); p.px('pink',3,(11,14),(12,14)); p.px('violet',4,(8,4),(9,3),(8,3)); P['Octopus Familiar']=p
# Land Shark: a shark leaping out of its puddle, jaws open
p=Pic(); p.add(ell(11,20.4,10,2.8),'blue',mid=1.6)
b=poly((6,20.6),(4.6,14),(7,8),(12,3.8),(17.4,2),(21.6,2.6),(20,6),(17.4,9.4),(14.6,13),(13.4,20.6)); p.add(b,'steel',mid=1.9)
p.add(poly((13.4,20.6),(11.4,20.6),(11.8,14),(14.6,9.6),(17,8.8),(15,13)),'bone',mid=3,sep=False)
p.add(poly((21.4,4),(19.6,8.6),(15,9.6),(14.6,7.4)),'red',flat=1,sep=False); p.add(poly((14.4,8.6),(20,10.6),(18,12.6),(13.6,12)),'steel',mid=2.2); p.px('bone',4,(20,5),(18,6),(16,7),(18,9),(16,9),(19,10))
p.add(poly((7.6,8.6),(1.8,6.4),(4.8,14)),'steel',mid=1.8); p.add(poly((11,14),(15.6,18.6),(10,17.6)),'steel',mid=1.4); p.px('ice',3,(2,17),(1,15),(17,17),(19,15),(20,18),(4,19)); p.px('ice',4,(5,19),(6,20),(15,20),(16,19)); p.px('coal',0,(12,5),(13,5),(12,6),(13,6)); p.px('gold',4,(13,5)); P['Land Shark']=p
# Warding Ink: a stick of spirit chalk drawing a thick violet line, a red bullet bursting on it
p=Pic(); p.add(path([(2.2,13.4),(3.4,17.6),(7,20.4),(13.6,20.4)],4.6,4),'violet',mid=2.5); p.px('violet',4,(2,14),(3,16),(5,18),(8,19),(9,19))
C=lambda m: shift(rot(m,27,14,19),-.4,0)
p.add(C(poly((11.2,16.6),(16.8,16.6),(15,20.6),(13,20.6))),'violet',mid=3); p.add(C(rect(11,3.6,6,13.4,.4)),'bone',flat=2); p.add(C(rect(11,5,2,12)),'bone',flat=3,sep=False); p.add(C(rect(15.4,5,1.6,12)),'bone',flat=1,sep=False); p.add(C(ell(14,4,3,1.5)),'bone',flat=4,sep=False)
p.add(star(6.4,10,6.2,2.8,7,-100),'red',flat=2); p.add(star(6.4,10,3.8,2,7,-100),'fire',flat=3,sep=False); p.add(circ(6.4,10,1.5),'fire',flat=4,sep=False); p.px('red',3,(1,5),(11,3),(3,1),(13,8)); P['Warding Ink']=p
# Kindred Spirits: a wider lantern with two souls in it, a teal one and a pink one, cheek to cheek
p=Pic(); p.add(arc(12,4.4,3.2,-190,10,1.5),'gold',mid=1.8); p.add(poly((8,4),(16,4),(22.4,8.4),(1.6,8.4)),'gold',mid=2.3); p.add(rect(3,8,18,11),'teal',flat=0)
p.add(circ(8,14.6,4)|poly((4.1,14),(5,11.4),(6.6,8.6),(8.6,11),(11.6,12.6)),'teal',mid=2.6); p.add(circ(16,14.6,4)|poly((19.9,14),(19,11.4),(17.4,8.6),(15.4,11),(12.4,12.6)),'pink',mid=2.6)
p.px('coal',0,(7,14),(7,15),(10,14),(10,15),(13,14),(13,15),(16,14),(16,15)); p.px('teal',0,(8,17),(9,17)); p.px('pink',0,(14,17),(15,17)); p.add(sym(rect(2,8,1.8,11.4)),'gold',mid=1.7); p.add(rect(1,18.6,22,3.6,1),'gold',mid=2.1); P['Kindred Spirits']=p
# Basalt Hide: a golem up close, thick plates on its shoulders and a molten heart
p=Pic(); p.add(poly((5,10),(19,10),(18,22.6),(6,22.6)),'coal',mid=2.4); p.add(sym(rect(1,14,5.6,8.6,1.6)),'coal',mid=2.6); p.add(sym(poly((.8,9.6),(4,6.4),(8.6,7.6),(9,13),(6,15.6),(.8,14.6))),'steel',mid=1.9)
p.add(poly((7.6,2.6),(16.4,2.6),(17.4,6),(16,11),(8,11),(6.6,6)),'steel',mid=2); p.add(rect(8.4,6,7.2,2),'coal',flat=0,sep=False); both(p,'fire',3,(9,6),(10,6),(9,7)); both(p,'fire',4,(10,7))
p.put(HEART,12,16.6,k=.4,mat='fire'); p.px('fire',4,(10,15)); p.px('fire',2,(3,17),(4,18),(3,19),(20,17),(19,18),(20,19)); P['Basalt Hide']=p
# Deep Tremor: the Burrower heaving out of its mound, jaws open, shovel claws in the dirt
p=Pic(); p.add(circ(12,8.8,7)|rect(5,9,14,11),'wood',mid=2.1); p.add(sym(poly((5,5.6),(4,1.4),(8.6,3.4))),'steel',mid=2); p.add(poly((9.4,3.4),(12,-.4),(14.6,3.4),(12,5)),'steel',mid=2.4)
p.add(ell(12,14,4.8,4),'red',flat=0); p.add(ell(12,15.4,2.6,2),'red',flat=1,sep=False); both(p,'bone',4,(8,12),(8,13),(10,11),(10,12),(9,17),(11,17)); both(p,'gold',4,(8,6),(9,7),(8,7)); both(p,'coal',0,(9,6),(7,6),(7,5),(8,5))
p.add(poly((1,23),(2.6,20.4),(7,19),(12,20.4),(17,19),(21.4,20.4),(23,23)),'wood',mid=1)
p.add(sym(circ(3.4,15.4,2.9)),'wood',mid=2.2); 
for x,y in((1.6,17),(3.8,17.6),(6,17)): p.add(sym(line(x,y,x+.2,y+3.4,1.7,1)),'bone',mid=3)
p.px('wood',3,(1,9),(22,9),(3,11),(20,11),(1,6),(22,5)); P['Deep Tremor']=p
# Kindred Bond: the bound enemy's own heart, horned and glad, in its violet chain
p=Pic(); p.add(sym(poly((5.4,6.6),(1.6,5.4),(1.6,1),(4.4,3),(8,3.6))),'bone',mid=2.4); p.add(shift(scale(circ(7.6,9,4.7)|circ(16.4,9,4.7)|poly((3.6,11.3),(20.4,11.3),(12,20.8)),1.02),0,.6),'red',mid=2.2)
both(p,'gold',4,(8,9),(9,8),(7,8)); both(p,'gold',4,(8,8)); both(p,'red',0,(7,9),(9,9)); p.px('red',0,(10,11),(11,12),(12,12),(13,11))
for i,(x,y) in enumerate(((3.4,13),(7,15.6),(12,16.8),(17,15.6),(20.6,13))): p.add(ring(x,y,1.8,1.5) if i%2==0 else ell(x,y,2.5,1.2,25 if x<12 else -25),'violet',mid=2.9)
P['Kindred Bond']=p
# Thundering Herd: a spirit bison head on, horns wide, thunder under it
p=Pic(); p.add(sym(path([(9,8),(4.4,8.6),(1.8,5.6),(2.6,2)],3.4,1.2)),'bone',mid=2.6); p.add(sym(ell(5.6,11.4,2.6,1.5,20)),'teal',mid=1.5)
p.add(poly((6.4,6),(9,3),(15,3),(17.6,6),(18,12),(16,17),(14.6,21),(9.4,21),(8,17),(6,12)),'teal',mid=2); p.add(poly((7,4.8),(9.4,1.6),(12,2.6),(14.6,1.6),(17,4.8),(15.4,8.4),(13.6,7),(12,9.6),(10.4,7),(8.6,8.4)),'teal',mid=1.2)
p.add(rect(8.6,15.6,6.8,5,1.8),'teal',mid=3); p.add(sym(poly((7.4,9.4),(10.8,11.4),(8.4,12.2))),'gold',flat=4,sep=False); p.add(sym(circ(10.4,18.2,.7)),'teal',flat=0,sep=False)
p.add(sym(poly((4.4,13.4),(1.2,17.8),(3.2,17.8),(1.4,22.8),(6.2,16.6),(4,16.6),(5.8,13.4))),'gold',mid=2.8)
P['Thundering Herd']=p
# Plague Rats: a red-eyed rat scurrying in, another right behind it
p=Pic()
def rat(p,T,mid):
    p.add(T(curve((5,18),(-1,18.6),(1,12.4),1.9,1.2)),'pink',mid=mid); p.add(T(line(6.4,19.6,4.8,22,2)|line(13.6,19.4,15.4,22,2)|line(9.4,19.6,10,22.2,2)),'pink',mid=mid+.2)
    p.add(T(ell(9,16.2,6.4,4.6)|ell(14.4,16,4.4,4)|poly((14,12.2),(17,12.6),(22.4,17.4),(21,19.4),(14,20))),'steel',mid=mid); p.add(T(circ(12.4,11.8,3)),'steel',mid=mid+.3); p.add(T(circ(12.4,11.8,1.5)),'pink',flat=2,sep=False)
rat(p,lambda m: shift(scale(m,.56),-3.4,-7.4),1.6); rat(p,lambda m: shift(m,1.2,.6),2.2)
p.add(poly((17,15.2),(19.4,16.2),(17.6,17)),'red',flat=4,sep=False); p.add(circ(23,18.2,.9),'pink',flat=4); p.add(poly((19.4,19.8),(21.4,19.4),(21,22)),'bone',flat=4); p.ln('red',4,(11.6,6.2),(12.4,6.6)); P['Plague Rats']=p
# Ice Age: a woolly mammoth head on, long tusks, icicles in its coat
p=Pic(); p.add(sym(ell(4.4,9,3,3.6,20)),'wood',mid=1.4)
p.add(circ(12,7.6,6)|poly((5,8),(19,8),(18,15),(6,15)),'wood',mid=1.9); p.add(poly((8,1.6),(16,1.6),(17.4,5),(15,7.6),(13.4,5.6),(12,8),(10.6,5.6),(9,7.6),(6.6,5)),'wood',mid=2.8)
p.add(path([(12,11),(12,17),(12.6,21.4)],5,3.4),'wood',mid=2.3); p.px('wood',0,*[(x,y) for y in(13,15,17,19) for x in(11,12)])
p.add(sym(path([(7.4,13),(5,17),(5.4,20.4),(8.4,22)],3,1.2)),'bone',mid=2.8); both(p,'ice',4,(7,9),(8,9)); both(p,'ice',2,(8,10)); both(p,'wood',0,(7,8),(8,8))
p.add(sym(poly((1.4,11.4),(4.4,12),(2.8,17.4))),'ice',mid=2.6); p.px('ice',3,(1,20),(22,20),(1,3),(22,3)); P['Ice Age']=p
# Hatchery: a broodling climbing out of a cracked egg
p=Pic(); p.add(sym(path([(9,10),(4.6,5),(1.6,8.6)],1.8,1.2)|path([(9.4,9),(7.4,2.6),(4.4,2)],1.8,1.2)),'violet',mid=2.6); p.add(circ(12,8.4,5),'violet',mid=2.1)
both(p,'pink',3,(9,7),(10,7),(9,8),(10,8)); both(p,'pink',4,(9,7)); both(p,'pink',3,(11,5)); both(p,'bone',4,(11,11),(11,12))
p.add(poly((3.6,14),(6,11.6),(8,14.4),(10.4,12),(12.4,15),(14.8,12),(16.6,14.2),(18.4,11.6),(20.4,14),(19.4,19),(16,22.6),(8,22.6),(4.6,19)),'bone',mid=2.3); p.add(circ(8,18,1.4)|circ(15.6,17,1.1)|circ(12.6,20.4,1.1),'violet',flat=2,sep=False)
p.add(sym(path([(6.8,10),(4.4,10.6),(4.6,14.4)],1.8,1.4)),'violet',mid=2.8); p.add(poly((19.4,2),(22.6,3.6),(21,6.4),(18.6,5)),'bone',mid=2.4); P['Hatchery']=p
# Deep Trunk: the spirit elephant spraying a long jet from its raised trunk
p=Pic(); p.add(poly((1.4,22.6),(2,12),(8,8),(14,10),(15,16),(12,22.6)),'steel',mid=1.6); p.add(circ(10,11,6),'steel',mid=2.2)
p.add(path([(13,14),(17.4,17.6),(20.6,14.6),(19.4,9.6)],5.4,3),'steel',mid=2.3); p.add(curve((12,17),(14.4,22),(18.4,21.4),2.4,1),'bone',mid=2.9); p.add(poly((1,7.4),(5.6,5.6),(9.4,8.4),(9,14),(5,18.4),(1.4,15)),'steel',mid=1.9); p.add(poly((3,9),(5.6,8),(7.4,9.6),(7,13),(5,15.4),(3,13.4)),'pink',flat=1,sep=False)
p.px('coal',0,(12,10),(13,10),(12,11),(13,11)); p.px('bone',4,(12,10))
p.add(path([(18.8,7.4),(16.4,3.4),(10,2),(4,3)],3,2.4),'blue',mid=2.6); p.add(path([(20,7),(20.6,4),(22,1.6)],2,1.4),'blue',mid=2.8); p.px('ice',4,(17,4),(14,2),(10,1),(6,2)); p.px('ice',3,(1,4),(2,2),(3,6),(22,5),(18,1),(1,1)); P['Deep Trunk']=p
# Great White: the shark's open jaws, coming straight at you
p=Pic(); p.add(poly((12,.6),(15.6,4),(19.6,7.4),(21.8,12.6),(20.4,18.4),(16,22.4),(8,22.4),(3.6,18.4),(2.2,12.6),(4.4,7.4),(8.4,4)),'steel',mid=1.9)
p.add(poly((5,13),(12,9),(19,13),(19,18),(15.4,22),(8.6,22),(5,18)),'bone',flat=2); p.add(poly((6,13.4),(12,10.4),(18,13.4),(17.6,17.6),(14.6,20.6),(9.4,20.6),(6.4,17.6)),'red',flat=1); p.add(ell(12,17,3.6,2.8),'red',flat=0,sep=False)
for x,y in((7.6,12.8),(10.5,11.4)): p.add(sym(poly((x-1.6,y),(x+1.6,y-.6),(x+.2,y+4.2))),'bone',flat=4)
for x,y in((8.4,20.6),(10.8,21.6)): p.add(sym(poly((x-1.4,y),(x+1.2,y+.4),(x,y-3.4))),'bone',flat=3)
both(p,'coal',0,(6,8),(7,8),(6,9),(5,9)); both(p,'red',3,(6,9)); both(p,'steel',0,(10,5)); both(p,'ice',3,(1,21),(1,5),(3,3)); P['Great White']=p
# Three Hearts: the octopus juggling three hearts
p=Pic()
A3=[curve((8,17),(3,18),(4,11),2.4,1.5),curve((9,18),(3.6,20),(2,22),2.4,1.4),curve((10.6,18),(9,20.4),(8.4,22.6),2.4,1.5)]
for a in A3: p.add(sym(a),'violet',mid=1.9)
p.add(ell(12,13.4,5.6,5.4)|rect(7.6,14,8.8,5,2.4),'violet',mid=2.4); p.add(sym(circ(9.2,14,2.1)),'bone',flat=4); p.add(sym(circ(9.4,14.2,1)),'coal',flat=0,sep=False); p.ln('pink',3,(11.2,17.4),(12.8,17.4))
p.put(HEART,4,7,k=.38,a=-14); p.put(HEART,20,7,k=.38,a=14); p.put(HEART,12,4,k=.38); P['Three Hearts']=p
# Silk Choir: a web strung wide between two walls, the spider in the middle of it
p=Pic()
for y0,y1 in((2.6,21.4),(7.4,16.6),(12,12),(16.6,7.4),(21.4,2.6)): p.ln('bone',3,(3.4,y0),(20.6,y1))
for r in(3.6,5.6,8.2):
    for s in(-1,1):
        q=[(12+s*r,12+r*t) for t in(-1.09,-.535,0,.535,1.09)]
        for a,b in zip(q,q[1:]): m=((a[0]+b[0])/2-s*.7,(a[1]+b[1])/2); p.ln('bone',3,a,m); p.ln('bone',3,m,b)
for m in(lambda q:q,flip):
    for y,w in((.6,3.8),(6.4,3),(12.2,3.8),(18,3)): p.add(m(rect(.2,y,w,5.4,.8)),'steel',mid=1.4)
spider(p,12,12.4,.56,w=1.2); P['Silk Choir']=p
# Rebirth Flame: the phoenix lifting out of its own ashes, burning gold
p=Pic(); p.put(FLAME,12,15.4,k=.94); 
p.add(poly((10,15),(4,12.6),(1,6),(1.6,1.6),(5.6,5),(9,6.4),(12,10)),'gold',mid=2.4); p.add(line(3.4,4.6,9,11.6,1)|line(2.6,7.6,8,12.8,1),'gold',flat=1,sep=False)
p.add(path([(9.6,16.6),(12.6,14),(13.4,9),(16,5.6)],6,3.6),'gold',mid=2.7); p.add(circ(16.4,5.4,2.8),'gold',mid=2.8); p.add(poly((18.6,3.6),(22.6,6.4),(18.2,7.4)),'fire',flat=2); p.add(line(15.4,3.6,10.6,2,1.8,1)|line(16,3,13.6,.4,1.6,1),'fire',flat=2); p.px('coal',0,(16,5)); P['Rebirth Flame']=p
# Blood Bats: a bat's face, ears wide, blood running off its fangs
p=Pic(); p.add(sym(poly((8.6,11),(3.6,8.6),(.6,12),(1.4,20.4),(3.4,17),(5,19.6),(7,16.4),(10,17))),'violet',mid=1.6)
p.add(sym(poly((5,9.6),(3.4,.8),(7.4,2.2),(11.4,6.6))),'red',mid=1.9); p.add(sym(poly((6.2,7),(5,2.8),(9,5.6))),'pink',flat=1,sep=False); p.add(circ(12,10.2,6.2),'red',mid=1.9)
p.add(sym(poly((7.2,7.6),(11,9.4),(8.6,10.6))),'gold',flat=4,sep=False); p.add(poly((7.8,12.4),(16.2,12.4),(14.8,15.2),(9.2,15.2)),'red',flat=0,sep=False); p.add(sym(poly((8.6,12.4),(10.8,12.4),(9.6,16.6))),'bone',flat=4)
for x,y in((9.4,20),(14.8,21.4)): p.add(circ(x,y,1.3)|poly((x-1.2,y-.4),(x,y-3),(x+1.2,y-.4)),'red',mid=2.6)
P['Blood Bats']=p
# Venom Glands: a hydra head striking, its cheek sac swollen, violet venom off the fangs
p=Pic(); p.add(path([(2.6,22.6),(1.8,16),(6,11)],5.4,6),'green',mid=1.6); p.add(poly((6,13),(12,14.6),(20,18.8),(18,21.4),(11,20),(5,17)),'green',mid=1.6)
p.add(poly((8,13.4),(19.6,13.4),(16.6,16.4),(10,15.6)),'red',flat=0); p.add(poly((2.6,9),(5,4),(10,2.4),(15,4.6),(21.6,8),(22.4,11.6),(20.4,14),(12,13.6),(6,15)),'green',mid=2.3); p.add(poly((2.2,7),(.6,2),(6,4)),'green',mid=2.6)
p.add(circ(7.6,13.4,3.6),'violet',mid=2.6); p.add(poly((17.4,13),(20.6,13),(19.6,18))|poly((13,13),(15,13),(14.2,16.4)),'bone',flat=4); p.px('gold',4,(12,7),(13,7),(12,8),(13,8)); p.px('coal',0,(13,7),(13,8),(11,6),(12,6),(13,6),(14,7)); p.px('green',0,(20,9)); grid(p,19,19,'violet',['.3.','343','333','.2.']); p.px('violet',3,(14,17),(14,18),(20,18)); P['Venom Glands']=p
# Pack Leader: a wolf face on under a gold crown
p=Pic(); p.add(sym(poly((4,13),(3.4,4.6),(9.6,8.4))),'steel',mid=1.6); p.add(poly((6.4,8),(17.6,8),(20.6,13),(22,18),(18.4,17.4),(15,21),(12,23),(9,21),(5.6,17.4),(2,18),(3.4,13)),'steel',mid=1.9)
p.add(poly((12,12.6),(15,17),(14.4,21),(12,22.6),(9.6,21),(9,17)),'bone',mid=2.7); both(p,'red',3,(7,13),(8,13),(8,14)); both(p,'red',4,(7,13)); both(p,'steel',0,(6,12),(7,12),(8,12),(9,13)); p.px('coal',0,(11,18),(12,18),(11,17),(12,17),(10,17),(13,17),(11,20),(12,20))
p.put(CROWN,12,5.2,k=.56); P['Pack Leader']=p
# Pack Bond: a big paw with a heart for its pad
p=Pic(); 
for x,y,a in((3.8,11,-20),(8.6,5.4,-8),(15.4,5.4,8),(20.2,11,20)): p.add(ell(x,y,2.6,3.5,a),'wood',mid=2.4)
p.put(HEART,12,16,k=.72); P['Pack Bond']=p
# Granite Golem: the staff's golem heaving a granite boulder over its head
p=Pic(); p.add(rect(6,19.4,4.4,3.6,.6)|rect(13.6,19.4,4.4,3.6,.6),'steel',mid=1); p.add(poly((5,14.6),(19,14.6),(17.4,20.6),(6.6,20.6)),'steel',mid=1.3)
b=poly((2.6,5.6),(5.4,1.8),(11,.4),(18,1.4),(21.6,5.4),(19.6,9.4),(12,10.6),(4.6,9.4)); p.add(b,'bone',flat=2); p.add(b&poly((2,6),(5,1),(12,0),(10.4,5),(6,6.6)),'bone',flat=3,sep=False); p.add(b&poly((12,0),(19,1),(17,5.4),(10.4,5)),'bone',flat=2,sep=False); p.add(b&(poly((1,12),(3,7),(6,6.6),(10,8.4),(17,7.6),(22.6,5),(20,12))),'bone',flat=1,sep=False); p.add(b&poly((10,8.4),(17,7.6),(20,12),(10,12)),'bone',flat=0,sep=False); p.px('bone',4,(6,2),(5,3),(7,2)); p.px('bone',1,(8,4),(14,2),(15,3),(13,6)); p.px('bone',0,(6,8))
p.add(sym(path([(5.4,16.6),(3.8,15),(3.6,10)],4)),'steel',mid=1.6); p.add(sym(rect(1.6,7.4,4.8,3.8,1)),'steel',mid=2.1); p.add(rect(8,11.6,8,6,1),'steel',mid=1.9); p.px('coal',0,*[(x,14) for x in range(9,15)]); both(p,'gold',4,(10,14)); both(p,'gold',3,(9,14)); p.px('fire',3,(11,18),(12,19)); P['Granite Golem']=p
# Ossuary: skulls stacked, cold light in their eyes
def skull(p,x,y,k,eye='teal'):
    T=lambda m: shift(scale(m,k),x-12,y-12)
    p.add(T(circ(12,10.5,7.6)|rect(7.6,15,8.8,5.4,1.2)),'bone',mid=2.3); p.add(T(circ(8.6,11.4,2.4)|circ(15.4,11.4,2.4)|poly((12,13.6),(10.6,16),(13.4,16))),'coal',flat=0,sep=False)
p=Pic(); p.add(path([(2,20.6),(22,20.6)],2.6)|circ(2,19.4,1.6)|circ(2,22,1.4)|circ(22,19.4,1.6)|circ(22,22,1.4),'bone',mid=1.8)
skull(p,6.4,16,.62); skull(p,17.6,16,.62); skull(p,12,7,.68)
p.px('teal',3,(9,6),(14,6),(4,15),(8,15),(15,15),(19,15)); p.px('teal',4,(10,6),(13,6)); p.px('bone',1,(10,12),(12,12),(14,12),(5,20),(7,20),(16,20),(18,20)); P['Ossuary']=p
# Deep Claws: a bear's paw raking down, red gashes opening beside its claws
p=Pic(); p.add(line(2,1,7,6,8.6,11),'wood',mid=1.8)
for a,b,c in(((19.6,8.6),(23.4,13),(21,19)),((14.6,15),(17.2,18.6),(14.4,23)),((3.4,14.4),(4.6,18.6),(2.6,22.4))): p.add(curve(a,b,c,2.6,.9),'red',flat=2); p.add(curve(a,b,c,1.2,.3),'red',flat=3,sep=False)
for x,y in((13.8,4),(12,10),(5.2,12.4)): p.add(circ(x,y,3.2),'wood',mid=2.5)
for a,b,c in(((16,4.4),(19.8,6),(19.6,12.6)),((14,11.6),(16.4,14.4),(14.2,20)),((6.4,14.8),(9.4,17),(7.4,22.6))): p.add(curve(a,b,c,3.4,.9),'bone',mid=2.9)
P['Deep Claws']=p
# Wildfire Seeds: a firefly, its lamp blazing, dropping seeds as it goes
p=Pic(); p.add(ell(13.4,6,5.6,2.7,62)|ell(8,9.4,5.8,2.6,28),'ice',mid=2.8)
p.add(ell(8.8,16,4.6,5.8,40),'fire',flat=2); p.add(ell(8.4,16.4,3.4,4.4,40),'fire',flat=3,sep=False); p.add(ell(8,17,2,2.8,40),'fire',flat=4,sep=False)
p.add(ell(14.4,11.6,3.6,3.2,-40),'wood',mid=1.4); p.add(circ(18,8.4,2.8),'wood',mid=2); p.add(path([(19,6.4),(19.6,3.4),(21.4,2)],1.2)|path([(20,7.2),(22.4,6)],1.2),'wood',flat=2); p.px('gold',4,(18,8),(19,9)); p.add(line(14,14.4,14.6,17.4,1.2)|line(16.6,13.6,18.4,16,1.2),'wood',flat=1)
p.px('green',3,(2,20),(3,20),(2,21),(3,21),(15,21),(16,21),(15,22),(16,22),(1,13),(20,19),(21,19)); p.px('green',4,(2,20),(15,21)); p.px('fire',3,(11,22),(4,10),(7,22)); P['Wildfire Seeds']=p
# Deep Roots: the treant, scowling, its roots reaching wide and deep
p=Pic(); p.add(path([(8.4,15.6),(4.6,16.4),(1.2,20)],3.4,1.4)|path([(9,17),(6.4,20),(6,23)],3.2,1.4)|path([(15.6,15.6),(19.4,16.4),(22.8,20)],3.4,1.4)|path([(15,17),(17.6,20),(18,23)],3.2,1.4)|path([(12,17),(11.6,20),(12.4,23)],3.2,1.4),'wood',mid=1.7)
p.add(poly((6.6,6),(17.4,6),(17,12),(18.2,18),(5.8,18),(7,12)),'wood',mid=2.1); p.add(circ(5.8,5,3.6)|circ(18.2,5,3.6)|circ(12,3.6,3.4)|rect(6,3.4,12,4.4,2),'green',mid=2.1)
both(p,'gold',4,(9,11),(10,11)); both(p,'gold',3,(9,12),(10,12)); both(p,'wood',0,(8,9),(9,10),(10,10),(8,10),(8,11)); p.px('wood',0,*[(x,15) for x in range(9,15)],(9,16),(14,16),(11,14),(12,14)); p.px('green',3,(2,17),(21,17)); p.px('green',4,(5,3),(11,1)); P['Deep Roots']=p
# Alpha Pack: a wolf in mid-pounce, stars knocked loose under its jaws
p=Pic(); p.add(curve((17,7),(20,2.6),(23,3),2.6,1.2),'steel',mid=2); p.add(path([(17,10),(20,13.4),(22.6,16.6)],3.2,1.6)|path([(10,13),(8,17),(4.6,18.6)],2.8,1.8),'steel',mid=.9)
p.add(path([(17.6,8.4),(13,9.6),(8.8,9.8)],6,7.4),'steel',mid=1.8); p.add(path([(16.4,10.6),(18,14.6),(21,18.6)],3.4,1.8)|path([(9,13),(5.4,15.4),(2,15.2)],2.8,1.8),'steel',mid=2)
p.add(poly((9.4,4.6),(9.6,.6),(6.6,4))|poly((11,5.6),(12.8,1.8),(8.6,3.6)),'steel',mid=1.6); p.add(poly((10.6,4.6),(6,3.6),(1,6.8),(1,9),(5.6,9.4),(3,11.6),(4.4,12.8),(10.6,11.4)),'steel',mid=2.2); p.px('red',1,(2,10),(3,10),(4,10),(3,9),(4,11)); p.px('bone',4,(2,9),(4,9)); p.px('gold',4,(6,6)); p.px('coal',0,(0,7),(1,7),(5,5),(6,5))
p.put(STAR,6.4,20.6,k=.26); p.put(STAR,13.4,19,k=.3); P['Alpha Pack']=p
# Will-o'-Wisp: a blue flame spirit with small ones circling it
p=Pic(); p.add(arc(12,14.6,10,-10,190,1.3,ry=5.6),'ice',flat=1); p.put(FLAME,12,9.8,k=.82,mat='blue'); both(p,'coal',0,(10,11),(10,12)); p.px('coal',0,(11,14),(12,14))
for x,y in((2.8,14.4),(21.2,14.4),(12,20.8)): p.add(circ(x,y,2.2)|poly((x-2.1,y),(x+.4,y-4.8),(x+2.1,y)),'ice',mid=2.6)
P["Will-o'-Wisp"]=p
# Imp Horde: a grinning horned imp, two more crowding in behind it
p=Pic()
def imp(p,x,y,k,mid):
    T=lambda m: shift(scale(m,k),x-12,y-12)
    p.add(T(sym(path([(8.6,8.4),(5.4,6.6),(5.8,1.4)],3,1.1))),'bone',mid=mid+.8); p.add(T(ell(12,12.4,6.6,6.2)|sym(poly((7,11),(.8,7.6),(3.4,13),(7,15.4)))|poly((8,16),(16,16),(12,21))),'fire',mid=mid)
    p.add(T(sym(poly((7.2,10),(11.2,12.2),(8.4,13.2)))),'gold',flat=4,sep=False); p.add(T(poly((7.6,15),(9.4,15.8),(12,16.2),(14.6,15.8),(16.4,15),(15,17.8),(12,18.8),(9,17.8))),'coal',flat=0,sep=False)
imp(p,5,6.4,.5,1.4); imp(p,19,6.4,.5,1.4); imp(p,12,14.2,.86,2.1); P['Imp Horde']=p
# Bigger Hive: a fat straw hive running with honey, a bee coming home to it
p=Pic()
for x,y,w in((6.4,.6,4.2),(4,3.2,9),(2.2,6.4,12.6),(1,9.8,15),(.6,13.4,15.8),(1.4,17,14.2)): p.add(rect(x,y,w,4.2,1.9),'gold',mid=1.7)
p.add(circ(5.6,16.8,2.3)|rect(3.3,16.8,4.6,4.2),'wood',flat=0); p.add(rect(.4,20.4,17,2.6,1.2)|path([(12.4,18),(12.4,21)],2),'gold',flat=3); 
p.add(ell(16,8,1.6,3,-18)|ell(19,8,1.6,3,18),'ice',mid=3); p.add(ell(17.6,12.4,4.6,2.8),'gold',mid=2.8); p.add(circ(21.6,12.2,1.9),'wood',mid=2); p.ln('coal',0,(16,10),(16,14.8)); p.ln('coal',0,(18.2,9.9),(18.2,14.9)); p.ln('coal',0,(22.4,10.6),(23.4,8.8)); P['Bigger Hive']=p
# Stormwing: the wyvern beating one huge wing, the gale coming off it
p=Pic(); p.add(path([(12,16),(16,20.6),(21.4,20.4),(22.4,17)],3.6,1),'teal',mid=1.6)
p.add(poly((10,14.6),(9,8),(12,1.4),(14.4,2.4),(20,2.2),(23,6.4),(19.4,6.6),(21,11),(17.4,10.4),(17.4,14.4),(13.6,13.4)),'teal',mid=2.8); p.add(line(11.4,13.4,13.4,3,1.4)|line(13.4,3.6,18.6,6.6,.9)|line(12.6,6.6,17,10.4,.9),'teal',flat=1,sep=False)
p.add(ell(9.8,15.6,4.2,3.4,20),'teal',mid=1.9); p.add(path([(8,14.6),(4.4,13),(5,8.6)],3.6,3),'teal',mid=2); p.add(poly((7.4,4.8),(3.6,4.6),(.6,8),(1,9.6),(5,9.8),(7.4,8.6)),'teal',mid=2.5); p.add(line(6.4,5,9,2.4,1.8,.8)|line(5,4.8,6,2,1.4,.8),'gold',mid=2.6); p.px('gold',4,(4,6)); p.px('coal',0,(1,8))
p.add(line(8.6,18,7.6,21.4,2)|line(11.6,18.4,12,21.6,2),'gold',mid=1.8); p.px('ice',3,*[(x,12) for x in(20,21,22)],*[(x,15) for x in(19,20,21,22,23)],(1,12),(0,13),(1,17),(2,18),(3,18)); P['Stormwing']=p

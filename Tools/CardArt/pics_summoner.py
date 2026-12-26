from kit import *
from motifs import *
P={}
def sym(m): return m|flip(m)
def both(p,mat,i,*pts): return p.px(mat,i,*pts,*[(23-x,y) for x,y in pts])
def grid(p,x0,y0,mat,rows,mir=False,sep=True,**L):
    """pixels by hand: a digit is a shade of mat, a letter one of L's (material, shade), a dot nothing"""
    on=[]
    for j,r in enumerate(rows):
        for i,c in enumerate(r[::-1] if mir else r):
            if c!='.': on.append((x0+i,y0+j)+((mat,int(c)) if c.isdigit() else L[c]))
    S={(x,y) for x,y,_,_ in on}
    if sep:
        for x,y in S:
            for q in((x+1,y),(x-1,y),(x,y+1),(x,y-1)):
                if q not in S and 0<=q[0]<N and 0<=q[1]<N and p.idx[q[1],q[0]]>=0: p.idx[q[1],q[0]]=0
    for x,y,m,i in on: p.px(m,i,(x,y))
    return p
def golem(p,x,y,k,mat,mid,eye='fire'):
    """a stone golem, feet at y, k times 14 px wide"""
    def T(m): return shift(scale(m,k,12,22),x-12,y-22)
    p.add(T(rect(7,17,4.2,5,.8)|rect(12.8,17,4.2,5,.8)),mat,bev=1.4,mid=mid-.4)
    p.add(T(poly((5.4,9),(18.6,9),(17.4,18.4),(6.6,18.4))),mat,bev=2.4,mid=mid)
    p.add(T(rect(3,9,4.6,10,1.6)|rect(16.4,9,4.6,10,1.6)),mat,bev=1.8,mid=mid+.1)
    p.add(T(rect(8.2,3.6,7.6,6.6,1.4)),mat,bev=1.8,mid=mid+.3)
    return T
# Golem Wall: three basalt golems shoulder to shoulder, embers for eyes
p=Pic()
for m in(lambda q:q,flip): p.add(m(rect(1.4,17,2.4,5)|rect(5,17,2.4,5)),'coal',bev=1.2,mid=2.2); p.add(m(rect(.6,9.6,8,8.6,1.4)),'coal',bev=2,mid=2.7); p.add(m(rect(2,4.6,5,5,1)),'coal',bev=1.6,mid=3)
both(p,'fire',3,(3,7),(5,7)); both(p,'fire',2,(3,12),(4,13),(3,14))
p.add(rect(8,18,3.4,5,.6)|rect(12.6,18,3.4,5,.6),'steel',bev=1.4,mid=1.4); p.add(sym(rect(5,9.6,4,9,1.6)),'steel',bev=1.8,mid=1.7); p.add(poly((7.6,9),(16.4,9),(15.6,18.6),(8.4,18.6)),'steel',bev=2,mid=1.8); p.add(rect(8.6,3,6.8,6.6,1.2),'steel',bev=1.8,mid=2)
p.px('coal',0,*[(x,6) for x in range(9,15)]); both(p,'fire',3,(10,6)); p.px('fire',2,(12,11),(11,12),(12,13),(12,14),(13,15),(11,15)); p.px('fire',3,(12,13)); P['Golem Wall']=p
# Earthquake: the ground cracked open, a burning rift down it, rocks thrown up
p=Pic(); g=poly((1.4,12.4),(8.6,10.6),(10.6,14),(8.6,16),(11,18.4),(9.4,22.4),(4,21.4),(1.6,18)); p.add(poly((8,10.8),(16,10.8),(14.6,14),(16.4,16),(13.4,19),(12,23),(9,22),(10,18),(7.6,16)),'fire',flat=2)
p.add(poly((9.8,11.6),(13.8,11.6),(12.8,14),(14.2,16),(11.6,18.6),(11,21.4),(11,18),(9.4,16)),'fire',flat=3,sep=False)
p.add(g,'wood',bev=2.4,mid=1.8); p.add(shift(flip(g),0,0),'wood',bev=2.4,mid=1.8)
p.add(poly((9.4,2.6),(14,1.8),(15.6,5.4),(12.4,8),(9,6.4)),'wood',bev=2,mid=2.3); p.add(poly((3.4,5),(6.4,4.4),(7,7.4),(4.4,8.6)),'wood',bev=1.4,mid=2.3); p.add(poly((18.4,4),(21.4,5),(20.4,8),(17.6,7)),'wood',bev=1.4,mid=2.1)
p.px('fire',3,(8,9),(16,8),(2,9),(17,2)); P['Earthquake']=p
# Force Pact: a red enemy bound in violet soul chains
p=Pic(); p.add(poly((3.4,22),(4.4,15.4),(8,13),(16,13),(19.6,15.4),(20.6,22)),'red',bev=3,mid=1.7); p.add(sym(poly((7,6.4),(3.2,5.4),(3,1),(5.6,3.2),(9,3.6))),'bone',bev=1.3,mid=2.3)
p.add(circ(12,8.4,6.4)|rect(7.4,10,9.2,4.6,1.6),'red',bev=4,mid=2.1); both(p,'gold',4,(8,8),(9,9),(9,8)); both(p,'gold',3,(10,9)); both(p,'red',0,(7,7),(8,7),(9,7),(10,8)); p.px('red',0,*[(x,12) for x in range(9,15)]); both(p,'bone',3,(9,12),(11,12))
for i,(x,y) in enumerate(((3.6,16.4),(7.6,18.4),(12,19.2),(16.4,18.4),(20.4,16.4))): p.add(ring(x,y,1.9,1.5) if i%2==0 else ell(x,y,2.4,1.2,0),'violet',bev=1,mid=2.9)
P['Force Pact']=p
# Mending Web: a violet spider with a green cross on its back, climbing out of its silver web
def spider(p,x,y,k,mat='violet',mid=2,lmid=2.4,w=1.5):
    T=lambda m: shift(scale(m,k),x-12,y-12); w=w/k
    L=path([(12,10),(6,4.4),(3,8)],w)|path([(12,11),(4.6,9.4),(1.4,14)],w)|path([(12,12),(5,14),(3.4,19)],w)|path([(12,13),(7,17),(7.4,22)],w)
    p.add(T(sym(L)),mat,bev=.8,mid=lmid); p.add(T(ell(12,15.4,5,5.4)),mat,bev=4*k,mid=mid); p.add(T(circ(12,7.6,3.4)),mat,bev=2.4*k,mid=mid+.2)
p=Pic()
for a in(4,31,59,86): p.add(line(1,1,1+21*math.cos(math.radians(a)),1+21*math.sin(math.radians(a)),1),'bone',flat=2,sep=False,cut=.4)
for r in(7,12.6,18.6):
    q=[(1+r*math.cos(math.radians(a)),1+r*math.sin(math.radians(a))) for a in(4,31,59,86)]
    for a,b in zip(q,q[1:]): p.add(curve(a,((a[0]+b[0])/2*.8+.2,(a[1]+b[1])/2*.8+.2),b,1.1),'bone',flat=3,sep=False,cut=.4)
spider(p,14.2,13.4,.8); p.px('green',3,*[(x+a,y+b) for x,y in((13,13),(11,15),(13,15),(15,15),(13,17)) for a in(0,1) for b in(0,1)]); p.px('green',4,(13,13),(11,15),(13,15)); p.px('pink',4,(12,9),(15,9)); P['Mending Web']=p
# Phoenix: the firebird, wings thrown up, three burning tail plumes
p=Pic()
p.add(sym(curve((11,16),(8.6,18.6),(5,19.4),2.4,1.6)),'fire',bev=1.2,mid=1.6); p.add(line(12,15,12,22.6,3,1.4),'fire',bev=1.4,mid=2.2)
w=poly((11,16),(6,15.4),(3.4,12.6),(5,12.4),(1.4,9.2),(3.6,9),(.6,4.6),(3,5),(2.6,1),(6.4,4.4),(9,8.4),(11,10)); p.add(sym(w),'fire',flat=1); 
p.add(sym(poly((11,14.6),(6.6,13.4),(4.6,9.8),(3.4,5),(6.6,7.6),(8.6,10.4),(11,11.4))),'fire',flat=2,sep=False); p.add(sym(poly((11,13.4),(7.6,12),(5.6,8.4),(8.6,11),(11,12))),'fire',flat=3,sep=False)
p.add(ell(12,13.4,2.6,4.4),'fire',bev=2.4,mid=2.9); p.add(line(12,10,11.6,6,3.4),'fire',bev=1.6,mid=3); p.add(poly((9.8,4),(8,.4),(11,1.8),(13,.2),(13,3.4)),'fire',flat=2); p.add(circ(11.6,5,2.6),'fire',bev=2,mid=3.2); p.add(poly((13.6,3.8),(17,5.4),(13.6,7)),'bone',flat=3); p.px('coal',0,(12,4)); P['Phoenix']=p
# Soul Lantern: a gold lantern with a little green soul in it
def lantern(p,x=12,y=12,k=1,a=0,mat='gold',glass='teal'):
    T=lambda m: shift(rot(scale(m,k),a),x-12,y-12)
    p.add(T(arc(12,4.6,3.2,-190,10,1.5)),mat,bev=.9,mid=1.8); p.add(T(poly((9,4.4),(15,4.4),(18.4,8),(5.6,8))),mat,bev=1.4,mid=2.3); p.add(T(rect(6.4,7.8,11.2,11)),glass,flat=0); 
    p.add(T(rect(6,7.4,1.6,12)|rect(16.4,7.4,1.6,12)),mat,bev=.8,mid=1.7); p.add(T(rect(4.8,18.4,14.4,3.4,1)),mat,bev=1.4,mid=2.1); return T
def soul(p,x,y,k=1,mat='teal',lean=0,i=(2,3)):
    """a flame-shaped spirit, about 10 wide and 13 high at k=1"""
    T=lambda m: shift(scale(m,k),x-12,y-12)
    b=circ(12,14,5)|poly((7.1,13.4),(8.4,9),(11+lean,3.6),(12.4+lean*.3,7.4),(15.4,9.4),(16.9,13.4)); p.add(T(b),mat,bev=3.4*k,mid=i[0]+.4)
    return T
p=Pic(); lantern(p); soul(p,12,12.4,.86,'teal'); p.px('coal',0,(10,14),(10,13),(13,14),(13,13)); p.px('teal',4,(11,10),(11,11)); p.px('teal',3,(2,9),(21,12),(3,15)); P['Soul Lantern']=p
# Bat Swarm: four bats swooping, the first one close
BAT=['1.........1','21..2.2..12','321.333.123','32232y2y223','.2.33333.2.','...2bbb2...','....222....','.....1.....']
def bat(p,x,y,a=2): 
    return grid(p,x,y,'violet',['1..1.1..1','21.222.12','22y222y22','.1.222.1.','....1....'] if a==2 else ['1.1.1','2y2y2','.121.'],y=('gold',4),b=('bone',4))
p=Pic(); T=lambda m:m
BW=['.....33...','..44333...','.4333322..','.43332222.','4333222222','4332222222','3322222222','3221222122','321.122.12','21..12...1','2....1....','1.........']
grid(p,0,8,'violet',BW); grid(p,14,8,'violet',[r.replace('4','3') for r in BW],True)
p.add(ell(12,16.4,3.4,5)|sym(poly((8.8,13.6),(8.4,7.8),(11.6,11.4))),'violet',bev=2.2,mid=2.6); both(p,'gold',4,(10,14)); both(p,'violet',0,(9,14)); both(p,'bone',4,(10,17)); p.px('red',1,(11,17),(12,17))
bat(p,0,1); bat(p,14,0); grid(p,9,4,'violet',['1.1.1','22222','.1.1.']); P['Bat Swarm']=p
# Hydra: three green heads on curling necks, the middle one facing you
HH=['..344333..','.33222222.','332gk22222','3222222221','222bk.b.b.','.221rr....','..2222221.','....1111..']
p=Pic(); n=curve((8.6,22),(1.6,18),(6.4,11),3.6,3); p.add(n,'green',bev=1.8,mid=1.6); p.add(flip(n),'green',bev=1.8,mid=1.5)
p.add(poly((4,23),(5.4,20),(9,18),(15,18),(18.6,20),(20,23)),'green',bev=2.6,mid=1.5); p.add(line(12,21,12,8,4.6,4),'green',bev=2,mid=1.9)
for y in(11,13,15,17,19): p.px('gold',2,(11,y),(12,y))
grid(p,14,6,'green',HH,g=('gold',4),k=('green',0),b=('bone',4),r=('red',1)); grid(p,0,6,'green',HH,True,g=('gold',4),k=('green',0),b=('bone',4),r=('red',1))
p.add(sym(poly((9,3.4),(7.4,.4),(11,1.8)))|poly((8,3.4),(10,1.4),(14,1.4),(16,3.4),(15.4,7),(13.4,9.6),(10.6,9.6),(8.6,7)),'green',bev=2.4,mid=2.6)
both(p,'gold',4,(9,4),(10,5)); both(p,'green',0,(9,3),(10,4),(11,8)); P['Hydra']=p
# Alpha Call: a wolf howling at a blood moon
p=Pic(); p.add(circ(14.6,10.6,9),'red',bev=2,mid=2,amp=.7)
wf=poly((1.4,23),(3,17),(6,12),(2.8,9.6),(1.2,4),(6.8,7),(9.6,5.6),(15.6,.4),(18,1),(17.4,3.6),(14.4,6.2),(18.6,5),(19.2,7),(14,11),(15.8,13.6),(14.2,13.8),(17,17.4),(15.2,17.6),(18.4,23))
p.add(wf,'steel',bev=1.8,mid=1.5,amp=1.2); p.add(poly((11.6,11),(13.6,11.4),(14.4,14),(15.8,17.6),(17.4,23),(14,23),(13,18)),'steel',flat=3,sep=False)
p.px('coal',0,(16,0),(17,0),(17,1),(10,7),(11,8),(12,8)); p.px('steel',0,(4,7),(5,8),(5,9)); p.px('bone',4,(16,4),(17,5)); P['Alpha Call']=p
# Stampede: a spirit bison at full charge, dust kicked up behind it
p=Pic()
p.add(path([(5.4,15),(2.6,17.6),(1.4,21)],2.6,2)|path([(13,16),(16.6,18.6),(20.4,20.6)],2.6,2),'teal',bev=1.2,mid=1); p.add(path([(8,15),(6.4,18.6),(7.6,22)],2.8,2.2)|path([(12,16),(11.6,19),(14.6,22)],2.8,2.2),'teal',bev=1.2,mid=1.8)
p.add(curve((4,10.6),(.8,9),(1,5.4),1.6),'teal',bev=.8,mid=2.4); p.add(ell(6.4,12.6,4.8,4)|ell(12.4,10,6.2,6.6)|poly((3.4,9.6),(9,4),(10,16),(5,16.4)),'teal',bev=4,mid=2.3)
p.add(poly((13,8),(17,6.6),(21,9),(22.8,14),(21.4,17),(18.4,17),(17,20),(14.4,16.4),(12.6,12)),'teal',bev=2.4,mid=1.2); p.add(curve((15.4,8.6),(20.4,8),(20,2.4),2.8,1),'bone',bev=1.1,mid=3)
p.px('gold',4,(19,11),(20,11)); p.px('gold',3,(19,12)); p.px('teal',4,(22,14)); p.px('teal',3,(4,20),(4,22),(10,22),(0,18),(18,22)); P['Stampede']=p
# Octopus Familiar: a violet octopus with big round eyes, arms curling
def octo(p,arms,y=0,mat='violet'):
    for a in arms: p.add(a,mat,bev=1.2,mid=1.9)
    p.add(shift(ell(12,8.6,7.2,7)|rect(7,9,10,7,3),0,y),mat,bev=4.6,mid=2.3)
A=[curve((8,14),(1,14),(2,8.6),2.4,1.4),curve((8.6,15),(1.6,18),(4.4,21.6),2.4,1.4),curve((10.6,15.6),(8,18),(9.4,22),2.4,1.5)]
p=Pic(); octo(p,[flip(a) for a in A]+A)
p.add(sym(circ(8.6,10.2,2.6)),'bone',flat=4); both(p,'coal',0,(8,10),(9,10),(8,11),(9,11)); both(p,'bone',4,(8,10)); both(p,'bone',2,(8,12),(9,12)); p.px('pink',3,(11,14),(12,14)); p.px('violet',4,(8,4),(9,3),(8,3)); P['Octopus Familiar']=p
# Land Shark: a shark leaping out of its puddle, jaws open
p=Pic(); p.add(ell(11,20.4,10,2.8),'blue',bev=2,mid=1.6)
b=poly((6,20.6),(4.6,14),(7,8),(12,3.8),(17.4,2),(21.6,2.6),(20,6),(17.4,9.4),(14.6,13),(13.4,20.6)); p.add(b,'steel',bev=3.4,mid=1.9)
p.add(poly((13.4,20.6),(11.4,20.6),(11.8,14),(14.6,9.6),(17,8.8),(15,13)),'bone',bev=1.4,mid=3,sep=False)
p.add(poly((21.4,4),(19.6,8.6),(15,9.6),(14.6,7.4)),'red',flat=1,sep=False); p.add(poly((14.4,8.6),(20,10.6),(18,12.6),(13.6,12)),'steel',bev=1,mid=2.2); p.px('bone',4,(20,5),(18,6),(16,7),(18,9),(16,9),(19,10))
p.add(poly((7.6,8.6),(1.8,6.4),(4.8,14)),'steel',bev=1.6,mid=1.8); p.add(poly((11,14),(15.6,18.6),(10,17.6)),'steel',bev=1.2,mid=1.4); p.px('ice',3,(2,17),(1,15),(17,17),(19,15),(20,18),(4,19)); p.px('coal',0,(14,6)); p.px('steel',4,(14,5)); p.px('ice',4,(5,19),(6,20),(15,20),(16,19)); P['Land Shark']=p
# Warding Ink: a stick of spirit chalk drawing a violet line, a red bullet bursting on it
p=Pic(); p.add(path([(1.6,16.4),(4,19),(8,19.8),(12.4,19.6)],4.2,3.8),'violet',bev=1.8,mid=2.5); p.px('violet',4,(3,17),(6,18),(9,18))
p.add(poly((12,19.8),(11.6,15.4),(15.6,18.6)),'violet',bev=1.2,mid=3); p.add(poly((11.8,15.6),(17.8,2.4),(22.8,5),(16,18.8)),'bone',bev=1.7,mid=2.5); p.add(poly((13,13),(14.2,10.4),(18.6,13),(17.4,15.8)),'violet',bev=1.4,mid=1.8,sep=False)
p.add(poly((1,1),(9.4,8.6),(4.4,11.6)),'red',flat=1); p.add(circ(6.8,10.6,3.2),'red',bev=2.6,mid=2.6); p.px('red',3,(1,13),(2,11),(11,13),(11,10),(12,7),(10,15)); P['Warding Ink']=p
# Kindred Spirits: a teal soul and a pink one rising out of the lantern together, cheek to cheek
p=Pic(); p.add(path([(12,20),(9.6,17),(7.6,13)],3,6),'teal',bev=2,mid=1.8); p.add(path([(12,20),(14.4,17),(16.4,13)],3,6),'pink',bev=2,mid=1.8)
p.add(circ(7,9.4,5.2)|poly((1.8,9.4),(1.6,1),(5.4,3.4),(7.6,1.4),(10.6,6)),'teal',bev=3,mid=2.3,amp=1.1); p.add(circ(17,9.4,5.2)|poly((22.2,9.4),(22.4,1),(18.6,3.4),(16.4,1.4),(13.4,6)),'pink',bev=3,mid=2.3,amp=1.1)
p.px('coal',0,(5,8),(5,9),(9,8),(9,9),(14,8),(14,9),(18,8),(18,9)); p.px('coal',0,(6,11),(7,12),(8,11),(15,11),(16,12),(17,11)); p.add(rect(7.4,18.4,9.2,2.2,.6)|rect(5.6,20.4,12.8,2.6,.8),'gold',bev=1.3,mid=2.4); P['Kindred Spirits']=p
# Basalt Hide: a golem up close, thick plates on its shoulders and a molten heart
p=Pic(); p.add(poly((5,10),(19,10),(18,22.6),(6,22.6)),'coal',bev=2,mid=2.4); p.add(sym(rect(1,14,5.6,8.6,1.6)),'coal',bev=2,mid=2.6); p.add(sym(poly((.8,9.6),(4,6.4),(8.6,7.6),(9,13),(6,15.6),(.8,14.6))),'steel',bev=2.2,mid=1.9)
p.add(poly((7.6,2.6),(16.4,2.6),(17.4,6),(16,11),(8,11),(6.6,6)),'steel',bev=2.2,mid=2); p.add(rect(8.4,6,7.2,2),'coal',flat=0,sep=False); both(p,'fire',3,(9,6),(10,6),(9,7)); both(p,'fire',4,(10,7))
p.put(HEART,12,16.6,k=.4,mat='fire'); p.px('fire',4,(10,15)); p.px('fire',2,(3,17),(4,18),(3,19),(20,17),(19,18),(20,19)); P['Basalt Hide']=p
# Deep Tremor: the Burrower heaving out of its mound, jaws open, shovel claws in the dirt
p=Pic(); p.add(circ(12,8.8,7)|rect(5,9,14,11),'wood',bev=4,mid=2.1); p.add(sym(circ(6,3.4,2)),'wood',bev=1.4,mid=2.2)
p.add(ell(12,14,4.8,4),'red',flat=0); p.add(ell(12,15.4,2.6,2),'red',flat=1,sep=False); both(p,'bone',4,(8,12),(8,13),(10,11),(10,12),(9,17),(11,17)); both(p,'gold',4,(8,6),(9,7),(8,7)); both(p,'coal',0,(9,6),(7,6),(7,5),(8,5))
p.add(poly((1,23),(2.6,20.4),(7,19),(12,20.4),(17,19),(21.4,20.4),(23,23)),'wood',bev=1.6,mid=1)
p.add(sym(circ(3.4,15.4,2.9)),'wood',bev=2,mid=2.2); 
for x,y in((1.6,17),(3.8,17.6),(6,17)): p.add(sym(line(x,y,x+.2,y+3.4,1.7,1)),'bone',bev=.8,mid=3)
p.px('wood',3,(1,9),(22,9),(3,11),(20,11),(1,6),(22,5)); P['Deep Tremor']=p
# Kindred Bond: the bound enemy's own heart, horned and glad, in its violet chain
p=Pic(); p.add(sym(poly((5.4,6.6),(1.6,5.4),(1.6,1),(4.4,3),(8,3.6))),'bone',bev=1.3,mid=2.4); p.add(shift(scale(circ(7.6,9,4.7)|circ(16.4,9,4.7)|poly((3.6,11.3),(20.4,11.3),(12,20.8)),1.02),0,.6),'red',bev=4,mid=2.2)
both(p,'gold',4,(8,9),(9,8),(7,8)); both(p,'gold',4,(8,8)); both(p,'red',0,(7,9),(9,9)); p.px('red',0,(10,11),(11,12),(12,12),(13,11))
for i,(x,y) in enumerate(((3.4,13),(7,15.6),(12,16.8),(17,15.6),(20.6,13))): p.add(ring(x,y,1.8,1.5) if i%2==0 else ell(x,y,2.5,1.2,25 if x<12 else -25),'violet',bev=1,mid=2.9)
P['Kindred Bond']=p
# Thundering Herd: a spirit bison head on, horns wide, thunder under it
p=Pic(); p.add(sym(path([(9,8),(4.4,8.6),(1.8,5.6),(2.6,2)],3.4,1.2)),'bone',bev=1.4,mid=2.6); p.add(sym(ell(5.6,11.4,2.6,1.5,20)),'teal',bev=1.2,mid=1.5)
p.add(poly((6.4,6),(9,3),(15,3),(17.6,6),(18,12),(16,17),(14.6,21),(9.4,21),(8,17),(6,12)),'teal',bev=3.4,mid=2); p.add(poly((7,4.8),(9.4,1.6),(12,2.6),(14.6,1.6),(17,4.8),(15.4,8.4),(13.6,7),(12,9.6),(10.4,7),(8.6,8.4)),'teal',bev=1.4,mid=1.2)
p.add(rect(8.6,15.6,6.8,5,1.8),'teal',bev=1.8,mid=3); both(p,'gold',4,(8,10),(9,11)); both(p,'gold',3,(9,10)); both(p,'teal',0,(7,9),(8,9),(9,9),(10,18))
for m in(0,1): grid(p,17*m+0,14,'gold',['...33.','..332.','.3332.','43333.','..332.','..32..','.32...','.2....'],m)
P['Thundering Herd']=p
# Plague Rats: a red-eyed rat bounding in with blood on its teeth, another right behind it
p=Pic(); grid(p,2,2,'steel',['......2pp...','..322222p22.','.2222222r222','.11111111111','pp1.p1..1pb.','...p...p....'],p=('pink',2),r=('red',3),b=('bone',4)); p.px('pink',2,(1,5),(0,4),(0,3))
p.add(curve((5,18),(0,18.6),(1,11.4),1.8,1),'pink',bev=.8,mid=2.2)
p.add(ell(9.4,16.4,6.8,4.6)|poly((12,12.4),(17,11),(22.6,16.4),(21,19),(13,20)),'steel',bev=3.6,mid=2.1); p.add(circ(14,11.4,2.8),'steel',bev=1.6,mid=2.2); p.add(circ(14.2,11.8,1.5),'pink',flat=2,sep=False)
p.add(line(5.4,20,3.6,22.4,2)|line(12.6,20,14.2,22.4,2)|line(8,20.4,8.6,22.6,2),'pink',bev=.9,mid=2.4); p.px('steel',0,(17,13),(19,13),(18,12)); p.px('red',3,(17,14),(18,14),(17,13)); p.px('red',4,(18,13)); p.px('pink',2,(22,16),(22,15)); p.px('bone',4,(20,19),(20,20)); p.px('red',2,(18,18),(19,18),(21,22),(18,21),(22,19)); P['Plague Rats']=p
# Ice Age: a woolly mammoth head on, long tusks, icicles in its coat
p=Pic(); p.add(sym(ell(4.4,9,3,3.6,20)),'wood',bev=1.8,mid=1.4)
p.add(circ(12,7.6,6)|poly((5,8),(19,8),(18,15),(6,15)),'wood',bev=4,mid=1.9); p.add(poly((8,1.6),(16,1.6),(17.4,5),(15,7.6),(13.4,5.6),(12,8),(10.6,5.6),(9,7.6),(6.6,5)),'wood',bev=1.4,mid=2.8)
p.add(path([(12,11),(12,17),(12.6,21.4)],5,3.4),'wood',bev=2,mid=2.3); p.px('wood',0,*[(x,y) for y in(13,15,17,19) for x in(11,12)])
p.add(sym(path([(7.4,13),(5,17),(5.4,20.4),(8.4,22)],3,1.2)),'bone',bev=1.3,mid=2.8); both(p,'ice',4,(7,9),(8,9)); both(p,'ice',2,(8,10)); both(p,'wood',0,(7,8),(8,8))
p.add(sym(poly((1.4,11.4),(4.4,12),(2.8,17.4))),'ice',bev=1,mid=2.6); p.px('ice',3,(1,20),(22,20),(1,3),(22,3)); P['Ice Age']=p
# Hatchery: a broodling climbing out of a cracked egg
p=Pic(); p.add(sym(path([(9,10),(4.6,5),(1.6,8.6)],1.8,1.2)|path([(9.4,9),(7.4,2.6),(4.4,2)],1.8,1.2)),'violet',bev=.9,mid=2.6); p.add(circ(12,8.4,5),'violet',bev=3.6,mid=2.1)
both(p,'pink',3,(9,7),(10,7),(9,8),(10,8)); both(p,'pink',4,(9,7)); both(p,'pink',3,(11,5)); both(p,'bone',4,(11,11),(11,12))
p.add(poly((3.6,14),(6,11.6),(8,14.4),(10.4,12),(12.4,15),(14.8,12),(16.6,14.2),(18.4,11.6),(20.4,14),(19.4,19),(16,22.6),(8,22.6),(4.6,19)),'bone',bev=3.4,mid=2.3); p.add(circ(8,18,1.4)|circ(15.6,17,1.1)|circ(12.6,20.4,1.1),'violet',flat=2,sep=False)
p.add(sym(path([(6.8,10),(4.4,10.6),(4.6,14.4)],1.8,1.4)),'violet',bev=.9,mid=2.8); p.add(poly((19.4,2),(22.6,3.6),(21,6.4),(18.6,5)),'bone',bev=1,mid=2.4); P['Hatchery']=p
# Deep Trunk: the spirit elephant spraying a long jet from its raised trunk
p=Pic(); p.add(poly((1.4,22.6),(2,12),(8,8),(14,10),(15,16),(12,22.6)),'steel',bev=3,mid=1.6); p.add(circ(10,11,6),'steel',bev=4,mid=2.2)
p.add(path([(13,14),(17.4,17.6),(20.6,14.6),(19.4,9.6)],5.4,3),'steel',bev=1.8,mid=2.3); p.add(curve((12,17),(14.4,22),(18.4,21.4),2.4,1),'bone',bev=1,mid=2.9); p.add(poly((1,7.4),(5.6,5.6),(9.4,8.4),(9,14),(5,18.4),(1.4,15)),'steel',bev=2.2,mid=1.9); p.add(poly((3,9),(5.6,8),(7.4,9.6),(7,13),(5,15.4),(3,13.4)),'pink',flat=1,sep=False)
p.px('coal',0,(12,10),(13,10),(12,11),(13,11)); p.px('bone',4,(12,10))
p.add(path([(18.8,7.4),(16.4,3.4),(10,2),(4,3)],3,2.4),'blue',bev=1.4,mid=2.6); p.add(path([(20,7),(20.6,4),(22,1.6)],2,1.4),'blue',bev=1,mid=2.8); p.px('ice',4,(17,4),(14,2),(10,1),(6,2)); p.px('ice',3,(1,4),(2,2),(3,6),(22,5),(18,1),(1,1)); P['Deep Trunk']=p
# Great White: the shark's open jaws, coming straight at you
p=Pic(); p.add(poly((12,.6),(15.6,4),(19.6,7.4),(21.8,12.6),(20.4,18.4),(16,22.4),(8,22.4),(3.6,18.4),(2.2,12.6),(4.4,7.4),(8.4,4)),'steel',bev=3.4,mid=1.9)
p.add(poly((5,13),(12,9),(19,13),(19,18),(15.4,22),(8.6,22),(5,18)),'bone',flat=2); p.add(poly((6,13.4),(12,10.4),(18,13.4),(17.6,17.6),(14.6,20.6),(9.4,20.6),(6.4,17.6)),'red',flat=1); p.add(ell(12,17,3.6,2.8),'red',flat=0,sep=False)
for x,y in((7.6,12.8),(10.5,11.4)): p.add(sym(poly((x-1.6,y),(x+1.6,y-.6),(x+.2,y+4.2))),'bone',flat=4)
for x,y in((8.4,20.6),(10.8,21.6)): p.add(sym(poly((x-1.4,y),(x+1.2,y+.4),(x,y-3.4))),'bone',flat=3)
both(p,'coal',0,(6,8),(7,8),(6,9),(5,9)); both(p,'red',3,(6,9)); both(p,'steel',0,(10,5)); both(p,'ice',3,(1,21),(1,5),(3,3)); P['Great White']=p
# Three Hearts: the octopus juggling three hearts
p=Pic()
A3=[curve((8,17),(3,18),(4,11),2.4,1.5),curve((9,18),(3.6,20),(2,22),2.4,1.4),curve((10.6,18),(9,20.4),(8.4,22.6),2.4,1.5)]
for a in A3: p.add(sym(a),'violet',bev=1.2,mid=1.9)
p.add(ell(12,13.4,5.6,5.4)|rect(7.6,14,8.8,5,2.4),'violet',bev=4,mid=2.4); p.add(sym(rect(8,12.4,3,4,1)),'bone',flat=4); both(p,'coal',0,(9,14),(10,14),(9,15),(10,15)); both(p,'bone',4,(9,14)); p.px('pink',3,(11,17),(12,17))
p.put(HEART,4,6.6,k=.36,a=-14); p.put(HEART,20,6.6,k=.36,a=14); p.put(HEART,12,3.4,k=.36); P['Three Hearts']=p
# Silk Choir: a web strung wide between two walls, the spider in the middle of it
p=Pic()
for y0,y1,b in((3,3,4),(8.4,8.4,1.4),(15.6,15.6,-1.4),(21,21,-4)): p.add(curve((4,y0),(12,y0+b*1.5),(20,y1),1.1),'bone',flat=3,sep=False,cut=.4)
for x,h in((7,7.6),(10,5.6),(14,5.6),(17,7.6)): p.add(line(x,12-h,x,12+h,1),'bone',flat=2,sep=False,cut=.4)
for m in(lambda q:q,flip):
    for y,w in((.8,4.4),(6.4,3.6),(12,4.4),(17.6,3.8)): p.add(m(rect(.4,y,w,5.4,.8)),'steel',bev=1.6,mid=1.4)
spider(p,12,11.6,.62,w=1.4); p.px('green',3,(11,12),(12,12),(11,13),(12,13),(11,14),(12,14),(10,13),(13,13)); P['Silk Choir']=p
# Rebirth Flame: the phoenix lifting out of its own ashes, burning gold
p=Pic(); p.put(FLAME,12,15.4,k=.94); 
p.add(poly((10,15),(4,12.6),(1,6),(1.6,1.6),(5.6,5),(9,6.4),(12,10)),'gold',bev=2,mid=2.4); p.add(line(3.4,4.6,9,11.6,1)|line(2.6,7.6,8,12.8,1),'gold',flat=1,sep=False)
p.add(path([(9.6,16.6),(12.6,14),(13.4,9),(16,5.6)],6,3.6),'gold',bev=2.4,mid=2.7); p.add(circ(16.4,5.4,2.8),'gold',bev=2,mid=2.8); p.add(poly((18.4,3.8),(22.4,6.6),(18,7.6)),'red',bev=1,mid=2.2); p.add(poly((13.6,4.4),(11.4,1),(14.6,2),(16,.4),(17,3)),'red',flat=2); p.px('coal',0,(17,4),(17,5)); P['Rebirth Flame']=p
# Blood Bats: a bat's face, ears wide, blood running off its fangs
p=Pic(); p.add(sym(poly((8.6,11),(3.6,8.6),(.6,12),(1.4,20.4),(3.4,17),(5,19.6),(7,16.4),(10,17))),'violet',bev=1.8,mid=1.6)
p.add(sym(poly((5,9.6),(3.4,.8),(7.4,2.2),(11.4,6.6))),'red',bev=1.6,mid=1.9); p.add(sym(poly((6.4,7.6),(5,2.8),(9,6.4))),'pink',flat=1,sep=False); p.add(circ(12,10.6,6.4),'red',bev=4,mid=1.9)
both(p,'gold',4,(8,9),(9,9),(9,10)); both(p,'gold',2,(8,10)); both(p,'red',0,(7,8),(8,8),(9,8),(10,9)); both(p,'red',0,(11,11)); p.add(poly((8,13),(16,13),(14.6,15.6),(9.4,15.6)),'red',flat=0,sep=False); both(p,'bone',4,(9,13),(9,14),(9,15),(10,13)); both(p,'bone',3,(11,13))
p.put(DROP,12,20.4,k=.3); both(p,'red',3,(9,17)); P['Blood Bats']=p
# Venom Glands: a hydra head striking, its cheek sac swollen, violet venom off the fangs
p=Pic(); p.add(path([(2.6,22.6),(1.8,16),(6,11)],5.4,6),'green',bev=2.4,mid=1.6); p.add(poly((6,13),(12,14.6),(20,18.8),(18,21.4),(11,20),(5,17)),'green',bev=1.8,mid=1.6)
p.add(poly((8,13.4),(19.6,13.4),(16.6,16.4),(10,15.6)),'red',flat=0); p.add(poly((2.6,9),(5,4),(10,2.4),(15,4.6),(21.6,8),(22.4,11.6),(20.4,14),(12,13.6),(6,15)),'green',bev=3,mid=2.3); p.add(poly((2.2,7),(.6,2),(6,4)),'green',bev=1.2,mid=2.6)
p.add(circ(7.6,13.4,3.6),'violet',bev=2.6,mid=2.6); p.add(poly((17.4,13),(20.6,13),(19.6,18))|poly((13,13),(15,13),(14.2,16.4)),'bone',flat=4); p.px('gold',4,(12,7),(13,7),(12,8),(13,8)); p.px('coal',0,(13,7),(13,8),(11,6),(12,6),(13,6),(14,7)); p.px('green',0,(20,9)); p.add(circ(21,20.6,1.6),'violet',flat=3); p.px('violet',4,(20,20)); p.px('violet',3,(15,18),(22,17)); P['Venom Glands']=p
# Pack Leader: a wolf face on under a gold crown
p=Pic(); p.add(sym(poly((4,13),(3.4,4.6),(9.6,8.4))),'steel',bev=1.6,mid=1.6); p.add(poly((6.4,8),(17.6,8),(20.6,13),(22,18),(18.4,17.4),(15,21),(12,23),(9,21),(5.6,17.4),(2,18),(3.4,13)),'steel',bev=3,mid=1.9)
p.add(poly((12,12.6),(15,17),(14.4,21),(12,22.6),(9.6,21),(9,17)),'bone',bev=1.6,mid=2.7); both(p,'red',3,(7,13),(8,13),(8,14)); both(p,'red',4,(7,13)); both(p,'steel',0,(6,12),(7,12),(8,12),(9,13)); p.px('coal',0,(11,18),(12,18),(11,17),(12,17),(10,17),(13,17),(11,20),(12,20))
p.put(CROWN,12,5.2,k=.56); P['Pack Leader']=p
# Pack Bond: a big paw with a heart for its pad
p=Pic(); 
for x,y,a in((3.8,11,-20),(8.6,5.4,-8),(15.4,5.4,8),(20.2,11,20)): p.add(ell(x,y,2.6,3.5,a),'wood',bev=2,mid=2.4)
p.put(HEART,12,16,k=.72); P['Pack Bond']=p
# Granite Golem: the staff's golem heaving a granite boulder over its head
p=Pic(); p.add(rect(6.6,18.4,4,4.6,.8)|rect(13.4,18.4,4,4.6,.8),'coal',bev=1.4,mid=2.4); p.add(sym(path([(6.6,16),(3.6,14),(4,8.6)],3.6)),'coal',bev=1.6,mid=2.8); p.add(poly((5.6,13),(18.4,13),(17,20),(7,20)),'coal',bev=2.2,mid=2.6); p.add(rect(8.6,10.4,6.8,5.4,1),'coal',bev=1.6,mid=3.1); both(p,'gold',3,(10,13)); both(p,'gold',4,(9,13))
p.add(poly((3,5.4),(6.4,1.6),(13,.6),(19,2.4),(21.6,6),(19,9.6),(11,10.6),(5,9.4)),'steel',bev=3.4,mid=2.4); p.add(path([(9,3),(11,5),(10,7)],1)|path([(16,4),(15,6),(17,8)],1),'steel',flat=1,sep=False); P['Granite Golem']=p

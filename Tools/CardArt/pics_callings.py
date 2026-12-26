"""The Callings: the Summoner's Spider, Fairy and Demon, the Soldier's nine Calling weapons, and the cards that improve each."""
from kit import *
from motifs import *
P={}
def turn(a,cx,cy,*pts): c,s=math.cos(math.radians(a)),math.sin(math.radians(a)); return [(cx+x*c-y*s,cy+x*s+y*c) for x,y in pts]
def both(k): return k|flip(k)

# ---- Spider: violet, thick bent legs, red eyes, bone fangs ----
def legs(w=1.7):
    return both(path([(9,12.6),(5.6,5.4),(3.6,1.6)],w,.9)|path([(9,13),(3.8,8),(.8,10.8)],w,.9)|path([(9,14),(4,13),(1.6,18)],w,.9)|path([(9.4,15),(6.2,17.6),(5.8,22)],w,.9))
BUG=[m(legs(),'violet',True,bev=1.1,mid=1.6),m(circ(12,8.6,6),'violet',True,bev=4),m(ell(12,15.6,4.9,4.3),'violet',True,bev=3,mid=2.4),
 m(both(poly((8.2,18),(11,18.6),(10,22.4))),'bone',flat=3)]
def eyes(p,x=0,y=0,mat='red'): p.px(mat,3,(9+x,14+y),(10+x,14+y),(13+x,14+y),(14+x,14+y),(9+x,15+y),(10+x,15+y),(13+x,15+y),(14+x,15+y)); p.px(mat,4,(9+x,14+y),(13+x,14+y)); p.px(mat,2,(11+x,12+y),(12+x,12+y))
# a spiderling, 7 px across, its middle at x,y
def small(p,x,y,mat='violet'):
    p.px(mat,1,(x-3,y-1),(x-3,y+2),(x+3,y-1),(x+3,y+2),(x-2,y-2),(x+2,y-2),(x-2,y+1),(x+2,y+1),(x-2,y),(x+2,y))
    p.px(mat,2,*[(x+i,y+j) for i in(-1,0,1) for j in(-1,0,1)]); p.px(mat,3,(x-1,y-1),(x,y-1)); p.px('red',3,(x-1,y+1),(x+1,y+1)); p.px('red',3)

# Call the Spider: the spider head-on, legs spread
p=Pic(); p.put(BUG); eyes(p); P['Call the Spider']=p

# Silk Snare: a corner web, its spider sitting on it
p=Pic(); A=(0,30,60,90); V=lambda r,a_: (1.4+r*math.cos(math.radians(a_)),1.4+r*math.sin(math.radians(a_)))
for a_ in A: p.add(line(1.4,1.4,*V(21.4 if a_ in(0,90) else 23,a_),1.1),'bone',flat=2,sep=False)
for r_ in(8.4,14.6,20.6):
    for a0,a1 in zip(A,A[1:]): p.add(curve(V(r_,a0),V(r_*.78,(a0+a1)/2),V(r_,a1),1.05),'bone',flat=4,sep=False)
p.put(BUG,15.8,15.8,k=.66); p.px('red',3,(14,17),(17,17),(14,18),(17,18)); P['Silk Snare']=p

# Thick Carapace: the spider from above under a riveted steel shell
p=Pic()
p.add(both(path([(8,9),(4.4,4),(3,.8)],1.8,1)|path([(7,11),(2.6,9),(.8,12)],1.8,1)|path([(7,14),(2.8,15.4),(1.6,19.6)],1.8,1)|path([(8,17),(5.4,20),(5.4,23)],1.8,1)),'violet',bev=1.1,mid=1.8)
p.add(ell(12,19,4.4,3.6),'violet',bev=2.4,mid=2.4)
p.add(poly((12,1.4),(17.4,3.4),(20,9),(18.6,15.6),(12,18.4),(5.4,15.6),(4,9),(6.6,3.4)),'steel',bev=3.4,mid=2.3)
p.add(path([(5,9.4),(12,12.4),(19,9.4)],1)|line(12,12.4,12,18,1),'steel',flat=0,sep=False)
p.px('gold',3,(8,6),(15,6),(8,14),(15,14)); p.px('red',3,(10,19),(13,19),(10,20),(13,20)); P['Thick Carapace']=p

# Spider Queen: the spider's crowned face, three spiderlings running out below
p=Pic(); p.add(both(path([(8,11),(4.4,6.6),(1.4,11.4)],1.9,1.1)|path([(8,13),(3.6,13),(1.4,17.4)],1.9,1.1)),'violet',bev=1.2,mid=1.7)
p.add(ell(12,11.4,6.6,5.8),'violet',bev=4,mid=2.3); p.add(both(poly((8.4,15.6),(11.2,16.2),(10.2,19.4))),'bone',flat=3)
p.add(poly((6,7.6),(5,.8),(9,3.8),(12,.2),(15,3.8),(19,.8),(18,7.6)),'gold',bev=1.6,mid=2.4); p.px('red',3,(11,5),(12,5)); p.px('ice',3,(8,5),(15,5))
p.px('red',3,(8,10),(9,10),(8,11),(9,11),(14,10),(15,10),(14,11),(15,11),(11,12),(12,12)); p.px('red',4,(8,10),(14,10))
for x_,y_ in((4,21),(12,21),(19,21)): small(p,x_,y_)
P['Spider Queen']=p

# ---- Fairy: pale skin, gold hair, a green dress, blue wings ----
WINGS=[m(both(ell(5.6,7.4,5.4,3.9,38)),'ice',True,bev=2,mid=2.8),m(both(ell(6.6,15.6,4,2.8,-40)),'ice',True,bev=1.6,mid=2.4)]
FAIRY=WINGS+[m(line(10.8,17,10.4,22.4,1.6)|line(13.2,17,13.8,21.8,1.6),'skin',bev=.9,mid=2.6),m(poly((10.4,9.6),(13.6,9.6),(14,12.6),(17,18.4),(14.4,17.6),(12,19.4),(9.6,17.6),(7,18.4),(10,12.6)),'green',bev=1.8,mid=2.5),
 m(line(10.4,10.6,7.4,13.6,1.4)|line(13.6,10.6,17,8.4,1.4),'skin',bev=.8,mid=2.8),m(circ(12,6,3.5),'skin',bev=2.4,mid=2.6),m((circ(12,5.4,4)&(Y<5))|circ(12,1.7,1.7)|rect(8,4,1.4,4)|rect(14.6,4,1.4,4),'gold',bev=1.6,mid=2.6)]
# Call the Fairy: the fairy, wings wide, her wand up
p=Pic(); p.put(FAIRY,11.4,12); p.add(line(16.8,8.6,19.6,4.6,1.1),'wood',flat=3); p.spark('pink',20,4,2); p.px('coal',0,(10,6),(13,6)); P['Call the Fairy']=p

# Pixie Dust: the fairy shaking out dust that catches fire as it falls
p=Pic(); p.put(FLAME,17.2,17.4,k=.58); p.put(FAIRY,8.6,8.6,k=.78,a=14)
for mt,i_,x_,y_ in(('pink',3,15,8),('pink',2,18,6),('pink',3,18,10),('gold',3,21,9),('pink',3,14,12),('gold',3,11,18),('gold',2,8,21)): p.px(mt,i_,(x_,y_),(x_+1,y_),(x_,y_+1),(x_+1,y_+1)); p.px(mt,4,(x_,y_))
P['Pixie Dust']=p

# Second Wind: a healing heart lifted on the fairy's wings
p=Pic(); p.add(both(ell(5.4,7.6,5.2,4.2,30)),'ice',bev=2.4,mid=2.8); p.add(both(ell(4.8,15,4.2,2.7,-24)),'ice',bev=1.8,mid=2.3)
p.add(both(line(9,10,3.4,6.6,.8)|line(9,14,3.6,15.6,.8)),'ice',flat=1,sep=False)
p.put(HEART,12,13.4,k=.76,mat='green'); p.px('green',4,(8,9),(9,9),(7,10),(8,10)); P['Second Wind']=p

# Fairy Ring: the fairy over a ring of red toadstools
def shroom(p,x,y,r):
    p.add(rect(x-r*.32,y,r*.64,r*1.1,.3),'bone',bev=1,mid=2.8); p.add(ell(x,y,r,r*.92)&(Y<y+.5),'red',bev=r*.7,mid=2.4)
p=Pic(); p.put(FAIRY,12,8,k=.72)
for x_,y_,r_ in((4,13.6,2.6),(20,13.6,2.6),(7,18.6,3.2),(17,18.6,3.2),(12,20,3.4)): shroom(p,x_,y_,r_)
p.px('bone',4,(3,12),(20,12),(6,17),(17,17),(11,18),(13,19)); P['Fairy Ring']=p

# ---- Demon: a red horned head, bone horns, yellow eyes ----
HORNS=both(poly((8.6,8),(4.4,8.4),(1.2,5.4),(1.4,.6),(3.6,3.8),(7,4.4)))
HEAD=[m(both(poly((5,9),(.8,8.4),(3.6,14))),'red',True,bev=1.2,mid=1.6),m(HORNS,'bone',bev=1.8,mid=2.6),
 m(poly((6,5.4),(12,4),(18,5.4),(20,11),(17.6,17.6),(12,22.6),(6.4,17.6),(4,11)),'red',True,bev=4,mid=2.2)]
def face(p,dx=0,dy=0):
    p.add(shift(both(poly((6.4,9.6),(11,12),(10.4,13.6),(7.4,13))),dx,dy),'fire',flat=4,sep=True)
    p.add(shift(poly((7.4,15.4),(16.6,15.4),(14.6,18.6),(9.4,18.6)),dx,dy),'coal',flat=0,sep=False)
# Call the Demon: its grinning head
p=Pic(); p.put(HEAD); face(p); p.px('bone',4,(8,15),(8,16),(15,15),(15,16),(11,15),(12,15),(10,18),(13,18)); P['Call the Demon']=p

# Soul Feast: the demon's gaping mouth, a pale soul going down it
p=Pic(); p.put(HEAD); p.add(both(poly((6.4,7),(11,9.2),(10.4,10.6),(7.2,9.8))),'fire',flat=4)
p.add(ell(12,16.2,6.2,5.4),'coal',flat=0); p.add(circ(12,16.6,2.9)|poly((9.2,16),(9.6,20.6),(11,19.4),(12,21),(13,19.4),(14.4,20.6),(14.8,16)),'ice',bev=2,mid=2.9)
p.px('blue',0,(11,16),(13,16),(11,17),(13,17)); p.px('bone',4,(8,12),(9,12),(8,13),(14,12),(15,12),(15,13),(7,18),(16,18),(7,17),(16,17)); P['Soul Feast']=p

# Hellfire: the ground on fire, a demon's grin in the flames
p=Pic(); p.add(rect(1,20.4,22,2.6,.8),'coal',bev=1.4,mid=2.4)
p.put(FLAME,4.6,16.4,k=.46); p.put(FLAME,19.6,16.2,k=.48); p.put(FLAME,12,11.6,k=.98)
p.add(both(poly((7.4,11.2),(11,13.2),(10.6,15),(8,14))),'fire',flat=0,sep=False); p.add(both(poly((7.4,16.6),(9,17.4),(10,16.8),(12,17.8),(12,19.8),(9,19.4))),'fire',flat=0,sep=False); P['Hellfire']=p

# Infernal Pact: a contract stamped with the demon's head, burning from the bottom
p=Pic(); p.add(rect(3,2.6,18,18),'bone',bev=1.4,mid=2.8,amp=1.2); p.add(rect(1.4,1,21.2,3.6,1.8),'wood',bev=1.6,mid=2.3)
p.put(HEAD,12,11.4,k=.62,mat={'bone':'red'},sep=False); p.px('bone',4,(9,11),(10,12),(14,11),(13,12)); p.px('red',0,(11,15),(12,15),(10,14),(13,14))
p.add(poly((1.6,23.4),(1.6,16),(4,18.6),(6,14.4),(8.8,19.4),(11,17.8),(13.6,19.4),(17.4,14.4),(19.4,18.4),(22.4,15.4),(22.4,23.4)),'fire',flat=1)
p.add(poly((3,23.4),(3.6,20.4),(6.2,18),(8.6,21.4),(11.2,20),(14,21.4),(17.2,18),(19.4,21),(20.8,19.6),(21.2,23.4)),'fire',flat=3,sep=False); P['Infernal Pact']=p

# ---- Siege Cannon: a fat steel barrel, hot orange lip, on a wheel ----
# Call the Siege Cannon: the fat cannon on its wheel, its lip glowing hot
p=Pic(); T=lambda *q: poly(*turn(-26,11,11.8,*q)); C_=lambda x,y=0: turn(-26,11,11.8,(x,y))[0]
p.add(circ(*C_(-10),2),'steel',bev=1.6,mid=1.4); p.add(circ(*C_(-6),4.9)|T((-6,-4.9),(8,-5.6),(8,5.6),(-6,4.9)),'steel',bev=5,mid=2.1); p.add(T((-1.6,-5.7),(1,-5.8),(1,5.8),(-1.6,5.7)),'steel',bev=5,mid=1.2)
p.add(ell(*C_(8.4),3.6,6.7,-26),'fire',bev=2,mid=2.3); p.add(ell(*C_(9),1.9,4.6,-26),'coal',flat=0)
p.add(circ(7.6,17.6,5),'wood',bev=1.6,mid=2.3); p.add(circ(7.6,17.6,3),'coal',flat=0,sep=False); p.add(line(7.6,14,7.6,21,1.1)|line(4,17.6,11,17.6,1.1),'wood',flat=2,sep=False); p.add(circ(7.6,17.6,1.4),'gold',bev=1.2); P['Call the Siege Cannon']=p

# Bigger Bore: the muzzle head-on, a shell waiting in it, arrows pushing it wider
p=Pic()
for a_ in(45,135,225,315): p.add(poly(*turn(a_,12,12,(15.6,0),(9.6,-4.6),(9.6,4.6))),'gold',bev=1.6,mid=2.6)
p.add(circ(12,12,8.6),'steel',bev=2.4); p.add(circ(12,12,6.3),'fire',bev=1.2,mid=2); p.add(circ(12,12,5.1),'coal',flat=0); p.add(circ(12,12,3.2),'gold',bev=3); p.px('gold',4,(11,10),(10,11)); P['Bigger Bore']=p

# Aftershock: ground cracked open and glowing round the blast, stun stars over it
p=Pic(); p.add(ell(12,16.4,11.4,6.2),'steel',bev=1.4,mid=1.5); p.add(ell(12,15,11.4,6.2),'steel',bev=2,mid=2.1)
for q in([(12,14.4),(8,12.6),(5.6,14),(3.4,13.4)],[(12,14.4),(16,12.6),(18.4,14),(20.6,13.4)],[(12,14.4),(8.6,17),(7.6,19.4),(6,20.6)],[(12,14.4),(14.6,17),(16.4,18.4),(17,20.6)],[(12,14),(12.6,10.6),(11,8.6)]): p.add(path(q,2,1.1),'fire',flat=1,sep=False); p.add(path(q[:3],.9),'fire',flat=3,sep=False)
p.add(ell(12,14.4,3.6,2.4),'fire',flat=3); p.add(ell(12,14.4,1.8,1.2),'fire',flat=4,sep=False)
for x_,y_,r_ in((4.4,5.6,3.2),(12,4,3.8),(19.6,5.6,3.2)): p.add(star(x_,y_,r_,r_*.45),'gold',bev=1.2,mid=2.8)
P['Aftershock']=p

# Bombardment: the shell's burst flinging out four bomblets
p=Pic(); p.add(line(4.6,4.6,19.4,19.4,2.4)|line(19.4,4.6,4.6,19.4,2.4),'fire',flat=1); p.put(BURST,12,12,k=.74)
for x_,y_ in((4.2,4.2),(19.8,4.2),(4.2,19.8),(19.8,19.8)): p.add(circ(x_,y_,3.6),'steel',bev=3.4,mid=1.6,amp=2)
P['Bombardment']=p

# ---- Slug Breacher: a stubby pump shotgun with blue bands; its slugs are blue-banded lead, its shells red with brass ends ----
SHELL=[m(rect(7.6,3,8.8,14,1.6),'red',True,bev=3),m(rect(7,15.6,10,5.6,.8),'gold',bev=3,mid=2.4)]
SLUG=[m(rect(2.6,6.4,11,11.2,1)|ell(13.4,12,7.6,5.6),'steel',True,bev=4.4,mid=2.2),m(rect(4.6,6,2,12)|rect(8.6,6,2,12),'blue',bev=4.4,mid=2.3)]
# Call the Slug Breacher: the shotgun over one of its shells
p=Pic(); p.add(poly((.8,8.4),(7.6,5.4),(7.6,10.6),(3.6,14.6),(.8,15.4)),'wood',bev=2.4,mid=2.3); p.add(rect(12,8,8,4.6,1.2),'wood',bev=1.8,mid=2)
p.add(rect(6.4,3.6,14.6,6.2,.8),'steel',bev=3,mid=2); p.add(rect(11,3.6,1.8,6.2)|rect(15.6,3.6,1.8,6.2),'blue',bev=3,mid=2.4,sep=False); p.add(rect(20,2.8,3,7.8,.6),'steel',bev=1.8,mid=1.5); p.add(arc(9,10.6,2.2,0,180,1.2),'steel',flat=1)
p.put(SHELL,14.6,18.2,k=.62,a=90); P['Call the Slug Breacher']=p

# Door Kicker: a slug smashing out through a plank door
p=Pic(); p.add(rect(1.2,.8,13.4,22.4,.4),'wood',bev=1.6,mid=2.1); p.add(rect(5.2,.8,.9,22.4)|rect(10,.8,.9,22.4),'wood',flat=0,sep=False); p.add(rect(.6,2.8,14.6,2.4,.3)|rect(.6,18.8,14.6,2.4,.3),'steel',bev=1.1,mid=1.8)
p.add(star(11,12,6,3.4,8,22),'coal',flat=0); p.put(SLUG,16.6,12,k=.62)
p.add(poly((15.4,7.4),(20,2),(18.6,7))|poly((15.4,16.6),(20,22),(18.6,17)),'wood',flat=3); P['Door Kicker']=p

# Concussive: the slug driving a shock wave ahead of it
p=Pic(); p.put(SLUG,7.6,12,k=.68)
p.add(arc(6,12,10,-50,50,2.4),'ice',flat=4); p.add(arc(4.4,12,14.4,-44,44,2.2),'ice',flat=2); p.add(arc(3,12,18.8,-30,30,2),'blue',flat=2)
p.add(star(4,3.8,3.2,1.4),'gold',bev=1.2,mid=2.8); p.add(star(4,20.4,3.2,1.4),'gold',bev=1.2,mid=2.8); P['Concussive']=p

# Breach and Clear: three shells lined up, the first already blowing
p=Pic(); p.put(BURST,12,8.4,k=.9)
for x_,y_ in((4.4,16),(19.6,16),(12,16.6)): p.put(SHELL,x_,y_,k=.62)
P['Breach and Clear']=p

# ---- Flak Mount: twin barrels with flared gold muzzles on a turning shoulder mount ----
def barrels(cx,cy,a,k=1): T=lambda *q: poly(*turn(a,cx,cy,*[(x*k,y*k) for x,y in q])); return T((2,-4.8),(12,-4.8),(12,-1.2),(2,-1.2))|T((2,1.2),(12,1.2),(12,4.8),(2,4.8)),T((10.6,-5.8),(14.6,-6.2),(14.6,-.5),(10.6,-.7))|T((10.6,.7),(14.6,.5),(14.6,6.2),(10.6,5.8))
def flak(p,cx,cy,a,k=1):
    b,z=barrels(cx,cy,a,k); p.add(b,'steel',bev=1.6*k,mid=2.2); p.add(z,'gold',bev=1.8*k,mid=2.3); p.add(circ(cx,cy,6*k),'green',bev=4*k,mid=1.7); p.add(circ(cx,cy,2.3*k),'steel',bev=2*k,mid=2.4)
# Call the Flak Mount: the twin guns aimed up off the shoulder plate
p=Pic(); p.add(poly((.8,23),(2,19.4),(7,17.4),(12,17.4),(17,19.4),(18.2,23)),'steel',bev=2,mid=1.7); flak(p,9.4,13.6,-48); P['Call the Flak Mount']=p

# Quick Traverse: the guns whipping round, a turning arrow behind them
p=Pic(); p.add(arc(11,14.4,9.4,150,262,3),'ice',bev=1.4,mid=2.5); p.add(poly((9.4,.4),(16,4.6),(9.6,9.4)),'ice',bev=1.6,mid=2.6); flak(p,11,16,-24,.84); P['Quick Traverse']=p

# Wide Arc: the guns in the corner, their cover reaching far out, a shot stopped at its edge
p=Pic(); p.add(arc(3,21,18.4,-90,0,2.8),'ice',bev=1.4,mid=2.8); flak(p,6,18,-45,.66); p.add(circ(18.6,5.4,3.6),'red',bev=3,mid=2.5); p.px('gold',4,(14,3),(21,10)); p.px('gold',3,(13,1),(23,11)); P['Wide Arc']=p

# Return Fire: an enemy shot turned round into a flak round
p=Pic(); p.add(line(17,5,9,5,3.2)|arc(9,11.6,6.6,-90,-180,3.2),'red',bev=1.6,mid=1.9); p.add(arc(9,11.6,6.6,-176,-270,3.2)|line(9,18.2,13,18.2,3.2),'gold',bev=1.6,mid=2.3,sep=False); p.add(circ(18.2,5,4.2),'red',bev=3.4,mid=2.5); p.add(circ(18,4.8,1.7),'red',flat=4,sep=False); p.put(BULLET,16,18.2,k=.72,a=90); P['Return Fire']=p

# ---- Defib Cannon: a teal gun, two prongs and an arc between them ----
def zig(*q): return path(q,1.9,1.1)
# Call the Defib Cannon: a fat teal gun with a heart on it, a spark between its prongs
p=Pic(); p.add(poly((4,14),(10,14),(8.6,23),(2.6,23)),'coal',bev=2,mid=3.2); p.add(rect(12,3.6,8.4,3,1)|rect(12,14.4,8.4,3,1),'steel',bev=1.4,mid=2.3); p.add(poly((1.4,5),(3.4,3.4),(11.6,3.4),(14.6,6),(14.6,14.6),(11.6,17),(3.4,17),(1.4,15.4)),'teal',bev=3,mid=2)
p.put(HEART,7.6,10.4,k=.42); p.add(circ(20.4,5,2.4)|circ(20.4,16,2.4),'steel',bev=2,mid=2.7); p.add(zig((20.4,7),(18,9.6),(22,11.2),(20,14)),'gold',flat=3); P['Call the Defib Cannon']=p

# Overvolt: a voltmeter pinned in the red, spitting sparks
p=Pic(); p.add(rect(1.4,4.4,20,17.6,3),'teal',bev=2,mid=1.8); p.add((circ(11.4,17,9)&(Y<17.4)),'bone',bev=1.2,mid=2.7); p.add(arc(11.4,17,6.8,-178,-72,2),'green',flat=2,sep=False); p.add(arc(11.4,17,6.8,-62,-2,2.2),'red',flat=2,sep=False)
p.add(line(11.4,17,17.8,12,2.2,1.2),'coal',flat=0,sep=False); p.add(circ(11.4,17.4,2.3),'steel',bev=1.8,mid=2.4); p.add(zig((17.4,5.4),(19.6,4),(19,2.4),(21.4,.8))|zig((19.4,8),(21.4,7.4),(21.6,5.8),(23.4,5.2)),'gold',flat=3); P['Overvolt']=p

# Quick Paddles: the two paddles brought face to face, the charge jumping between them
p=Pic(); p.add(both(poly((.8,8),(5.4,6.4),(5.4,17.6),(.8,16))),'teal',bev=2.2,mid=2.2); p.add(both(rect(4.8,3,3.8,18,1.4)),'steel',bev=1.8,mid=2.4); p.px('red',3,(2,11),(2,12),(21,11),(21,12))
p.add(path([(8.6,8),(11.4,6.4),(12.6,9.6),(15.4,8)],1.7)|path([(8.6,15.6),(11.4,14),(12.6,17.4),(15.4,15.6)],1.7),'gold',flat=3); p.add(line(8.6,12,15.4,12,1),'gold',flat=4); P['Quick Paddles']=p

# Clear!: a green heart with a pulse across it, the jolt leaping off it three ways
p=Pic(); p.add(zig((12,8),(10.4,4.6),(13.8,3.6),(12,0))|zig((7,15),(5.6,18.6),(3.4,17.4),(1,22.4))|zig((17,15),(18.4,18.6),(20.6,17.4),(23,22.4)),'ice',flat=3)
p.put(HEART,12,12.4,k=1.06,mat='green'); p.add(path([(2.6,12.4),(8.4,12.4),(10.4,8),(13,17.4),(15,12.4),(21.4,12.4)],1.5),'bone',flat=4); P['Clear!']=p

# ---- Nano Sprayer: a paint-gun with a big green tank on top; its mist is pale teal ----
def mist(p,*c,lo=1):
    a=circ(*c[0])
    for q in c[1:]: a=a|circ(*q)
    p.add(a,'teal',flat=lo)
    for i,(dx,dy,dr) in((2,(-.2,-.4,.6)),(3,(-.7,-.9,1.5)),(4,(-1.5,-1.7,3.1))):
        for x,y,r in c:
            if r>dr+.8: p.add(circ(x+dx,y+dy,r-dr)&a,'teal',flat=i,sep=False)
# Call the Nano Sprayer: tank, trigger and bell nozzle, puffing mist
p=Pic(); p.add(poly((3.4,14),(8.6,14),(7.4,23),(2.2,23)),'coal',bev=2,mid=3.1); p.add(rect(2.4,3,9.6,9,2.6),'green',bev=3,mid=2.4); p.add(rect(3.6,1,7.2,2.6,.8),'steel',bev=1.2,mid=2.2)
p.add(rect(1.4,10.8,12,4.8,1.2),'steel',bev=2,mid=2.1); p.add(poly((12.4,11.4),(16,8.8),(16,17.6),(12.4,15)),'steel',bev=2,mid=2.5); p.add(arc(9.6,16,2,0,180,1.2),'steel',flat=1); mist(p,(19,13.2,3),(20.6,8.8,2.8),(20.6,17.6,2.8)); P['Call the Nano Sprayer']=p

# Dense Mist: a great bank of mist rolling out of the nozzle
p=Pic(); mist(p,(18.4,5,3.8),(18.6,18.8,3.8),(12,7.8,4.4),(12,16.4,4.4),(18.6,12,4.6),(13,12,5),lo=2); p.add(poly((.4,9),(2.6,9),(7,5),(7,18.8),(2.6,14.8),(.4,14.8)),'steel',bev=2.4,mid=2.1); P['Dense Mist']=p

# Nanite Boost: one nanite, a little round robot with a healing cross on its shell
p=Pic(); p.add(both(path([(7,9),(3,6.6),(1.6,9.6)],1.7)|path([(6,13),(1.8,13.4),(1.4,17)],1.7)|path([(7.4,17),(4.4,19.6),(4.8,22.6)],1.7)),'steel',bev=1,mid=2)
p.add(both(line(10,5,8,1.4,1.3)|circ(8,1.8,1.3)),'steel',bev=1,mid=2.6); p.add(ell(12,13,7.4,8.4),'teal',bev=4.6,mid=2.1); p.add(rect(7.4,5.6,9.2,3.6,1.8),'coal',flat=0); p.px('green',4,(9,7),(10,7),(13,7),(14,7)); p.put(PLUS,12,14.6,k=.46); P['Nanite Boost']=p

# Gray Goo: a dead foe melting into grey goo, healing popping out of it
p=Pic(); p.add(ell(12,20.6,11.2,2.8)|circ(3.6,19.4,2)|circ(20.6,19.2,2.2),'steel',bev=2.2,mid=1.4); p.put(SKULL,12,10.6,k=1,mat={'bone':'steel'})
p.add(line(9,17,9,21.4,2.2)|line(14.6,17,14.6,22,2.2),'steel',bev=1.4,mid=2.2,sep=False); p.add(line(5.6,12,5.2,16,2,2.6),'steel',bev=1.4,mid=2.2,sep=False); p.add(circ(18.8,16,1.2),'steel',bev=1,mid=2.4)
p.put(PLUS,20.6,4.4,k=.36); p.put(PLUS,3,5,k=.3); P['Gray Goo']=p

# ---- Lifeline Tether: a white pod with a green lens, its beam bright green ----
def pod(p,x,y,k=1):
    p.add(circ(x,y,5.6*k),'steel',bev=3*k,mid=2.6); p.add(circ(x,y,3.4*k),'green',bev=2.4*k,mid=2.6)
def beam(p,m0,m1): p.add(m0,'green',flat=1); p.add(m1,'green',flat=4,sep=False)
# Call the Lifeline Tether: the pod on its shoulder clamp, its beam on a heart
p=Pic(); p.add(poly((.6,23.4),(1.6,20),(10,20),(11.2,23.4)),'steel',bev=1.8,mid=1.6); p.add(rect(3.8,17,4,4),'steel',bev=1.4,mid=1.4); beam(p,line(6,15,18.4,6,4.6,3.4),line(6,15,18.4,6,2,1.3)); pod(p,5.8,14.8,.92); p.put(HEART,18.4,5.6,k=.5); P['Call the Lifeline Tether']=p

# Strong Link: two heavy green links locked together
p=Pic(); K=lambda x,y: ell(x,y,8.4,5.6,-45)&~ell(x,y,5,2.3,-45)
p.add(K(8,16),'green',bev=1.8,mid=2.1); p.add(K(16,8),'green',bev=1.8,mid=2.6); p.add(K(8,16)&(X-Y>-.4)&(X+Y>20),'green',bev=1.8,mid=2.1); P['Strong Link']=p

# Long Line: a reel of the beam, its line snaking far out to a heart
p=Pic(); p.add(curve((3.6,14),(1,2),(8,2.8),2.2)|curve((8,2.8),(13.4,3.4),(13,10),2.2)|curve((13,10),(13,18),(18,16),2.2)|curve((18,16),(21.6,14),(19.4,7),2.2),'green',bev=1.2,mid=2.9)
p.add(circ(6.8,17,5.8),'steel',bev=1.6,mid=2.2); p.add(circ(6.8,17,4),'green',bev=1.4,mid=2); p.add(circ(6.8,17,1.7),'steel',bev=1.4,mid=2.8); p.put(HEART,18.8,5.8,k=.56); P['Long Line']=p

# Second Chance: a broken heart laced back together with the beam
p=Pic(); H=HEART[0][0]; z=poly((12,0),(12.6,7),(10,10),(13.6,13.4),(11,17),(12.4,24),(24,24),(24,0))
p.add(shift(H&~z,-1.2,0),'red',bev=3.4,mid=1.9); p.add(shift(H&z,1.2,0),'red',bev=3.4,mid=1.9)
for x0,y0,x1,y1 in((6.6,8.2,17,6.6),(6.6,12.2,17.4,10.8),(8.4,16,16.4,14.6)): p.add(line(x0,y0,x1,y1,2.2),'green',flat=3)
P['Second Chance']=p

# ---- Railspike: a very long gun, two steel rails with a glowing spike between them ----
def spike(p,cx,cy,a,l0,l1,w=1.5,mat='ice'): p.add(poly(*turn(a,cx,cy,(l0,-w),(l1-4*w,-w),(l1,0),(l1-4*w,w),(l0,w))),mat,bev=w,mid=2.9)
# Call the Railspike: the gun corner to corner, its spike charged
p=Pic(); T=lambda *q: poly(*turn(-42,8.6,15.4,*q))
p.add(T((-3,2),(1.4,2),(1.6,9.6),(-2.8,9.6)),'coal',bev=1.6,mid=3.1); p.add(T((-9.6,-3),(-3,-3.4),(-3,3.4),(-9.4,5)),'coal',bev=2,mid=3)
p.add(T((-1,-5),(13.6,-5),(15.4,-1.9),(-1,-1.9))|T((-1,1.9),(15.4,1.9),(13.6,5),(-1,5)),'steel',bev=1.5,mid=2.2); spike(p,8.6,15.4,-42,0,20,2); p.add(T((-4.6,-5),(3,-5),(3,5),(-4.6,5)),'steel',bev=2.4,mid=1.7); p.add(T((-2.6,-2),(1,-2),(1,2),(-2.6,2)),'blue',flat=3); P['Call the Railspike']=p

# Capacitors: a bank of three, charge leaping across their tops
p=Pic(); p.add(rect(1.4,20,21.2,3,.8),'steel',bev=1.4,mid=1.5)
for x_ in(2,9.1,16.2): p.add(rect(x_,7.4,5.8,13,1.2),'blue',bev=2.8,mid=2.1); p.add(rect(x_,6.6,5.8,2.8,.8),'steel',bev=1.2,mid=2.5); p.add(rect(x_+1,12,1.4,6),'ice',flat=3,sep=False)
p.add(zig((4.9,6.4),(4.6,2),(7.4,4),(9,1.2),(12,5.6))|zig((12,5.6),(14.6,1),(16.4,4),(19.2,1.8),(19.1,6.4)),'gold',flat=3); P['Capacitors']=p

# Tungsten Core: a spike cut open, the heavy core inside its copper jacket
p=Pic(); p.add(poly((12,.2),(15.6,5.4),(18.6,12),(18.6,20),(5.4,20),(5.4,12),(8.4,5.4)),'gold',bev=1.6,mid=2.1); p.add(poly((12,4),(14,7.4),(16.4,12.6),(16.4,19),(7.6,19),(7.6,12.6),(10,7.4)),'gold',flat=0,sep=False)
p.add(poly((12,5.4),(13.4,8.4),(15.4,13),(15.4,18.4),(8.6,18.4),(8.6,13),(10.6,8.4)),'steel',bev=3,mid=1.8,amp=2); p.add(rect(4.4,19.4,15.2,3.6,.8),'blue',bev=1.8,mid=2.3); p.px('steel',4,(10,11),(10,12),(9,13)); P['Tungsten Core']=p

# Skewer: the spike run through two foes
p=Pic(); spike(p,12,12,-42,-16,-3,1.7)
for x_,y_,mt in((7,16.6,'red'),(14.2,10,'violet')): p.add(circ(x_,y_,4.7),mt,bev=3.6,mid=2.2); a_,b_=int(x_),int(y_); p.px('bone',4,(a_-2,b_-1),(a_+1,b_-1),(a_-2,b_),(a_+1,b_)); p.px('coal',0,(a_-1,b_),(a_+2,b_),(a_-1,b_+2),(a_,b_+2),(a_+1,b_+2))
spike(p,12,12,-42,7.4,16,2.1); P['Skewer']=p

# ---- Rocket Pod: a boxy olive pod, six red noses in its face ----
ROCKET=[m(poly((9.6,19),(14.4,19),(12,23.6)),'fire',flat=3),m(both(poly((9,12.6),(5,17.4),(5,20.4),(9,18.8))),'red',True,bev=1.4,mid=1.8),m(rect(8.4,7,7.2,12.6,.6),'steel',bev=3,mid=2.4),m(poly((8,8.4),(9,4.4),(12,.6),(15,4.4),(16,8.4)),'red',True,bev=2.6,mid=2.3)]
# Call the Rocket Pod: the pod face-on in its frame, loaded
p=Pic(); p.add(poly((6,16),(12,16),(11,23.4),(5,23.4)),'coal',bev=1.8,mid=3.1); p.add(poly((1,4.6),(4.4,1.4),(22.8,1.4),(22.8,14.8),(19.4,18.4)),'green',flat=0); p.add(poly((1.8,4.2),(4.6,1.4),(22.4,1.4),(19.6,4.2)),'green',flat=3,sep=False)
p.add(rect(1,4.4,18.6,14,.8),'green',bev=1.2,mid=1.7,amp=1.3)
for x_ in(4.5,10.5,16.5):
    for y_ in(8.5,14.5): p.add(circ(x_,y_,2.6),'coal',flat=0,sep=False); p.add(circ(x_,y_,2.1),'red',bev=1.8,mid=2.6,sep=False)
P['Call the Rocket Pod']=p

# Extra Tubes: two gold tubes bolted on beside the pod's own
p=Pic()
for x_,y_,mt in((9.4,7,'green'),(14.8,7,'green'),(4,3,'gold'),(20.2,3,'gold')): p.add(poly((x_-2,y_+3.4),(x_-1.6,y_),(x_,y_-2.4),(x_+1.6,y_),(x_+2,y_+3.4)),'red',bev=1.8,mid=2.4); p.add(rect(x_-2.6,y_+3,5.2,22.6-y_-3,.8),mt,bev=2.4,mid=1.8 if mt=='green' else 2.2)
p.add(rect(1,13,22.4,2.6,.4),'steel',bev=1.2,mid=1.8); P['Extra Tubes']=p

# Warheads: a rocket coming down into a blast as wide as the card
p=Pic(); g=Y<22.6
p.add(star(12,20.6,12.6,7.6,12,-90)&g,'fire',flat=1); p.add(star(12,20.6,10,6.2,12,-90)&g,'fire',flat=2,sep=False); p.add(star(12,20.6,7,4.4,12,-90)&g,'fire',flat=3,sep=False); p.add(circ(12,21,3.2)&g,'fire',flat=4,sep=False)
p.put(ROCKET[1:],12,8.4,k=.8,a=180); P['Warheads']=p

# Cluster Payload: a fat rocket cut open on the two bomblets it carries
p=Pic(); p.add(both(poly((7,12),(1.6,17.4),(1.6,22),(7,19.6))),'red',bev=1.6,mid=1.8); p.add(poly((8,20),(16,20),(14,22.4),(12,23.8),(10,22.4)),'fire',flat=3); p.add(rect(5.6,7,12.8,13.4,.8),'steel',bev=2.4,mid=2.3); p.add(poly((5.4,7.8),(7,4),(12,.4),(17,4),(18.6,7.8)),'red',bev=3,mid=2.3)
p.add(rect(8,9,8,10,.8),'coal',flat=0); p.add(circ(12,11.5,2.5),'gold',bev=2.2,mid=2.4); p.add(circ(12,16.5,2.5),'gold',bev=2.2,mid=2.4); P['Cluster Payload']=p

# ---- Shoulder Minigun: a cluster of long barrels, two rings, a gold drum ----
# Call the Shoulder Minigun: three long barrels out of a heavy motor, a gold ammo drum under it
p=Pic(); p.add(rect(8,4,13,11),'coal',flat=0)
for y_ in(4,8,12): p.add(rect(8,y_,15,3),'steel',bev=1.3,mid=2.4,sep=False); p.px('coal',0,(22,y_+1))
p.add(rect(14,3,3,13,.6),'steel',bev=3,mid=1.3); p.add(path([(2.8,5),(2.8,1.6),(6.6,1.6),(6.6,5)],2),'coal',bev=1.2,mid=3.4); p.add(rect(.6,3.6,8.4,12,2),'steel',bev=3,mid=2); p.add(circ(6.6,17,5.6),'gold',bev=2.4,mid=2.1); p.add(circ(6.6,17,2.4),'gold',flat=0,sep=False); P['Call the Shoulder Minigun']=p

# Belt Feed: three fat brass rounds clipped side by side, climbing into the gun
p=Pic(); BELT=((3.8,14.4),(12,12),(20.2,9.6))
for x_,y_ in((0,16.4),(8,14.2),(16,11.8),(23.6,9.6)): p.add(rect(x_-2.4,y_-1.6,4.8,4,.6),'steel',bev=1.4,mid=1.6)
for x_,y_ in BELT: p.put(BULLET,x_,y_,k=.86,mat={'gold':'fire','steel':'gold'}); p.add(rect(x_-3.4,y_+1.2,6.8,2),'steel',bev=1.2,mid=2)
P['Belt Feed']=p

# Tracer Rounds: a round trailing a long line of fire, two more streaks beside it
p=Pic(); p.add(line(1,22.6,15,8.6,1,6),'fire',flat=1); p.add(line(3,20.6,15,8.6,.6,3.8),'fire',flat=3,sep=False); p.add(line(1.4,13,8.6,5.8,.6,2)|line(11.4,22.4,18.6,15.2,.6,2),'fire',flat=2); p.px('fire',4,(8,5),(8,6),(18,15),(18,14)); p.put(BULLET,17,6.6,k=.68,a=45); P['Tracer Rounds']=p

# Bullet Storm: a storm cloud raining two streams of rounds
p=Pic()
for x_,y_ in((4.2,16.2),(9.6,18.8),(15,16.2),(20.4,18.8)): p.put(BULLET,x_,y_,k=.54,a=180)
p.put(CLOUD,12,6.6,k=1.02); P['Bullet Storm']=p

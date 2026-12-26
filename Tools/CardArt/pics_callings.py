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
p=Pic(); p.add(rect(1.4,.8,14,22.4,.4),'wood',bev=1.6,mid=2); p.add(rect(5.6,.8,.9,22.4)|rect(10.4,.8,.9,22.4),'wood',flat=0,sep=False); p.add(rect(.8,2.8,15,2.2,.3)|rect(.8,19,15,2.2,.3),'steel',bev=1.1,mid=1.8)
p.add(star(9.6,12,8,4.8,9,10),'coal',flat=0); p.put(SLUG,14.6,12,k=.84)
p.add(poly((16,5.4),(20.4,1.4),(19,6))|poly((19.4,18.4),(22.6,22),(17,19.4)),'wood',flat=3); P['Door Kicker']=p

# Concussive: the slug driving a shock wave ahead of it
p=Pic(); p.put(SLUG,7.6,12,k=.68)
p.add(arc(6,12,10,-52,52,2.2),'ice',flat=4); p.add(arc(4.4,12,15,-46,46,2),'ice',flat=2); p.add(arc(3,12,19.4,-32,32,1.6),'blue',flat=2)
p.add(star(4,3.8,3.2,1.4),'gold',bev=1.2,mid=2.8); p.add(star(4,20.4,3.2,1.4),'gold',bev=1.2,mid=2.8); P['Concussive']=p

# Breach and Clear: three shells fanned over the blast they make
p=Pic(); p.put(BURST,12,10,k=1); p.put(SHELL,4.8,15.6,k=.62,a=-22); p.put(SHELL,19.2,15.6,k=.62,a=22); p.put(SHELL,12,14.6,k=.68); P['Breach and Clear']=p

# ---- Flak Mount: twin barrels with flared gold muzzles on a turning shoulder mount ----
def barrels(cx,cy,a,k=1): T=lambda *q: poly(*turn(a,cx,cy,*[(x*k,y*k) for x,y in q])); return T((2,-4.8),(12,-4.8),(12,-1.2),(2,-1.2))|T((2,1.2),(12,1.2),(12,4.8),(2,4.8)),T((10.6,-5.8),(14.6,-6.2),(14.6,-.5),(10.6,-.7))|T((10.6,.7),(14.6,.5),(14.6,6.2),(10.6,5.8))
def flak(p,cx,cy,a,k=1):
    b,z=barrels(cx,cy,a,k); p.add(b,'steel',bev=1.6*k,mid=2.2); p.add(z,'gold',bev=1.8*k,mid=2.3); p.add(circ(cx,cy,6*k),'green',bev=4*k,mid=1.7); p.add(circ(cx,cy,2.3*k),'steel',bev=2*k,mid=2.4)
# Call the Flak Mount: the twin guns aimed up off the shoulder plate
p=Pic(); p.add(poly((.8,23),(2,19.4),(7,17.4),(12,17.4),(17,19.4),(18.2,23)),'steel',bev=2,mid=1.7); flak(p,9.4,13.6,-48); P['Call the Flak Mount']=p

# Quick Traverse: the guns swung round so fast they leave ghosts behind
p=Pic(); 
for a_,i_ in((-152,1),(-100,2)): b,z=barrels(11.4,15.6,a_,.86); p.add(b|z,'blue',flat=i_)
flak(p,11.4,15.6,-46,.9); P['Quick Traverse']=p

# Wide Arc: the guns under a wide fan of cover, a shot stopped at its edge
p=Pic(); p.add(arc(12,20,18.6,-155,-25,2.2),'ice',bev=1.2,mid=2.9); p.add(arc(12,20,14,-150,-30,1.4),'blue',flat=2); flak(p,12,19,-90,.66)
for x_,y_ in((3.4,13),(20.6,13)): p.add(circ(x_,y_,2.2),'red',bev=1.8,mid=2.6)
P['Wide Arc']=p

# Return Fire: an enemy shot turned round into a flak round
p=Pic(); p.add(path([(17,4.6),(8,4.6)],3)|arc(8,11.4,6.8,-90,-270,3)|line(8,18.2,13,18.2,3),'gold',bev=1.6,mid=2); p.add(circ(18.4,4.8,4),'red',bev=3.4,mid=2.4); p.put(BULLET,16.6,18.2,k=.62,a=90); P['Return Fire']=p

# ---- Defib Cannon: a teal gun, two prongs and an arc between them ----
def zig(*q): return path(q,1.9,1.1)
# Call the Defib Cannon
p=Pic(); p.add(poly((4,14),(9.4,14),(8,22.4),(2.4,22.4)),'coal',bev=2,mid=2.9); p.add(rect(12,3.6,8.4,3,1)|rect(12,14.4,8.4,3,1),'steel',bev=1.4,mid=2.3); p.add(poly((1.4,5),(3.4,3.4),(11.6,3.4),(14.6,6),(14.6,15),(11.6,17.6),(3.4,17.6),(1.4,16)),'teal',bev=3,mid=2)
p.put(HEART,7.6,10.4,k=.42); p.add(circ(20.4,5,2.4)|circ(20.4,16,2.4),'steel',bev=2,mid=2.7); p.add(zig((20.4,7),(18,9.6),(22,11.2),(20,14)),'gold',flat=3); P['Call the Defib Cannon']=p

# Overvolt: a voltmeter pinned in the red, spitting sparks
p=Pic(); p.add(rect(1.4,4.4,20,17.6,3),'teal',bev=2,mid=1.8); p.add((circ(11.4,17,9)&(Y<17.4)),'bone',bev=1.2,mid=2.7); p.add(arc(11.4,17,6.8,-178,-72,2),'green',flat=2,sep=False); p.add(arc(11.4,17,6.8,-62,-2,2.2),'red',flat=2,sep=False)
p.add(line(11.4,17,17.8,12,2.2,1.2),'coal',flat=0,sep=False); p.add(circ(11.4,17.4,2.3),'steel',bev=1.8,mid=2.4); p.add(zig((17.4,5.4),(19.6,4),(19,2.4),(21.4,.8))|zig((19.4,8),(21.4,7.4),(21.6,5.8),(23.4,5.2)),'gold',flat=3); P['Overvolt']=p

# Quick Paddles: the two paddles, handles out, slammed together over a spark
p=Pic()
for k_ in(0,1):
    F=flip if k_ else (lambda q: q)
    p.add(F(rot(rect(3.6,1.2,4,9.4,1.6),-14,6,8)),'teal',bev=2,mid=2.1); p.add(F(rot(rect(1.6,8.6,8.4,9.4,1.8),-14,6,12)),'steel',bev=2,mid=2.3)
p.put(BOLT,12,14,k=.8); P['Quick Paddles']=p

# Clear!: a green heart with a jolt across it, arcing out to three foes
p=Pic(); E_=((3,3),(21,3),(12,22))
for q in(((8,9),(5,8.4),(6.4,5.6),(3,3)),((16,9),(19,8.4),(17.6,5.6),(21,3)),((12,16),(10.4,18),(13.6,19.4),(12,22))): p.add(zig(*q),'ice',flat=3)
p.put(HEART,12,11.4,k=.74,mat='green'); p.add(path([(5,11.6),(8.6,11.6),(10.4,8.4),(12.8,15),(14.6,11.6),(19,11.6)],1.3),'bone',flat=4,sep=False)
for x_,y_ in E_: p.add(circ(x_,y_,2.4),'red',bev=2,mid=2.4)
P['Clear!']=p

# ---- Nano Sprayer: a green tank under a pistol with a wide bell nozzle; its mist is teal-green ----
def mist(*c):
    a=c[0]*0 if hasattr(c[0],'shape') else None
    for x,y,r in c: a=circ(x,y,r) if a is None else a|circ(x,y,r)
    return a
def sprayer(p,x=0,y=0):
    A_=lambda q,*o,**w: p.add(shift(q,x,y),*o,**w)
    A_(poly((3.6,10),(8,10),(7,17),(2.4,17)),'coal',bev=1.8,mid=2.9); A_(rect(2,6.4,11,4.8,1),'steel',bev=2,mid=2.1); A_(poly((12,7),(17,4),(17,13.6),(12,10.6)),'steel',bev=2,mid=2.6)
    A_(rect(8.4,11,6,9.6,2.4),'green',bev=2.6,mid=2.5); A_(rect(8,10.6,6.8,2,.6),'steel',bev=1.2,mid=1.8)
# Call the Nano Sprayer: the sprayer puffing mist
p=Pic(); sprayer(p,-1,-.4); p.add(circ(18.6,8.4,2.6)|circ(21,5.4,2)|circ(21,11.4,2.2),'teal',bev=2.2,mid=2.9); P['Call the Nano Sprayer']=p

# Dense Mist: a great bank of mist rolling out of the nozzle
p=Pic(); p.add(mist((9,12,4),(13,7.6,5),(13.4,16.4,5),(18.6,11.6,5),(18.6,5.4,3.4),(18.8,18.4,3.4)),'teal',bev=4,mid=2.6); p.add(poly((.4,9.6),(3,9.6),(7.4,5.6),(7.4,18),(3,14.4),(.4,14.4)),'steel',bev=2.4,mid=2.1); P['Dense Mist']=p

# Nanite Boost: one nanite, a little round robot with a healing cross on its shell
p=Pic(); p.add(both(path([(7,9),(3,6.6),(1.6,9.6)],1.7)|path([(6,13),(1.8,13.4),(1.4,17)],1.7)|path([(7.4,17),(4.4,19.6),(4.8,22.6)],1.7)),'steel',bev=1,mid=2)
p.add(both(line(10,5,8,1.4,1.3)|circ(8,1.8,1.3)),'steel',bev=1,mid=2.6); p.add(ell(12,13,7.4,8.4),'teal',bev=4.6,mid=2.1); p.add(rect(7.4,5.6,9.2,3.6,1.8),'coal',flat=0); p.px('green',4,(9,7),(10,7),(13,7),(14,7)); p.put(PLUS,12,14.6,k=.46); P['Nanite Boost']=p

# Gray Goo: a grey blob bursting open on the healing it leaves
p=Pic(); g=circ(12,13,6.6)
for x0,y0,r_ in((3.4,6,2.2),(20.4,5.6,2.4),(2.6,17.6,2),(21.4,18,2.2),(12,2.8,2.2),(8,21.4,1.8),(16.4,21.6,1.7)): g=g|circ(x0,y0,r_)|line(12,13,x0,y0,3.4,1.6)
p.add(g,'steel',bev=3.4,mid=1.9); p.put(PLUS,12,13,k=.56); P['Gray Goo']=p

# ---- Lifeline Tether: a white pod with a green lens, its beam bright green ----
def pod(p,x,y,k=1):
    p.add(circ(x,y,5.6*k),'steel',bev=3*k,mid=2.6); p.add(circ(x,y,3.4*k),'green',bev=2.4*k,mid=2.6)
def beam(p,m0,m1): p.add(m0,'green',flat=1); p.add(m1,'green',flat=4,sep=False)
# Call the Lifeline Tether: the pod on its shoulder clamp, its beam on a heart
p=Pic(); p.add(poly((1,22.8),(2.4,18.4),(11,18.4),(12.4,22.8)),'steel',bev=2,mid=1.6); p.add(rect(4.6,14,4.4,5),'steel',bev=1.4,mid=1.4); beam(p,line(8,12,18,6,3.6),line(8,12,18,6,1.4)); pod(p,6.8,12.4); p.put(HEART,17.8,6.6,k=.56); P['Call the Lifeline Tether']=p

# Strong Link: three heavy green links
p=Pic(); K=lambda x,y: (ell(x,y,5.4,3.9,-45)&~ell(x,y,2.8,1.5,-45))
p.add(K(5.6,18.4),'green',bev=1.8,mid=2.2); p.add(K(18.4,5.6),'green',bev=1.8,mid=2.2); p.add(line(8.4,15.6,15.6,8.4,3.4),'green',bev=1.8,mid=2.8); P['Strong Link']=p

# Long Line: a drum of the beam paying out across the card
p=Pic(); P['Long Line']=p

# Second Chance: a hand hauled up by the beam
p=Pic(); beam(p,curve((13,0),(10,8),(13,14),4),curve((13,0),(10,8),(13,14),1.6)); p.put(FIST,11.6,14.4,k=.92,a=-90); P['Second Chance']=p

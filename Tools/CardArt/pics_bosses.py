"""The bosses' legendary cards."""
from kit import *
from motifs import *
P={}
# a bee seen from the side, facing left: gold with dark stripes, two pale wings
_body=ell(13.6,14.6,7.6,5.4,12)
BEE=[m(ell(15.6,6.2,2.8,5.6,32)|ell(10.8,6,2.6,5.4,-4),'ice',bev=1.6,mid=2.9),m(poly((19,14.6),(23.2,18.4),(17.6,18.6)),'steel',bev=1.2),m(_body,'gold',True,bev=4,mid=2.6),
 m(_body&(np.abs(X+Y*.2-15)<1.15)|_body&(np.abs(X+Y*.2-19)<1.05),'coal',flat=1,sep=False),m(circ(6,12.2,3.7),'coal',bev=2.6,mid=2.4),m(circ(4.9,12,1.2),'red',flat=3,sep=False),m(curve((5,9),(3.6,6.4),(1.6,6.6),1),'coal',flat=3)]
# Warden's Guard: a riot guard in a blue helmet, visor down, his baton raised
p=Pic(); p.add(line(20.6,2.4,20.6,14,2.6),'coal',bev=1.2,mid=3); p.add(rect(18.6,11.2,4,1.6,.4),'steel',mid=2.4)
p.add(poly((1.4,23),(2.6,17.4),(7,14.6),(14,14.6),(19,17),(22.8,14.4),(23,18),(18.4,21.4),(18,23)),'blue',bev=2.6,mid=1.7); p.add(circ(20.8,14.8,2.3),'coal',bev=1.6,mid=2.6)
p.add(circ(10.4,8.4,7),'blue',bev=4.4,mid=1.9); p.add(rect(4.4,7.4,12,5.4,2),'ice',bev=2,mid=2.3); p.add(poly((9,8),(11.4,8),(8.4,12.4),(6,12.4)),'ice',flat=4,sep=False); p.add(rect(5.8,13,9.2,2.6,1),'coal',bev=1,mid=2.4)
p.add(star(10.4,19.4,2.9,1.4,5),'gold',bev=1,mid=2.8); p.add(rect(9.4,1,2,4,.6),'gold',bev=.9); P["Warden's Guard"]=p
# Stun Gun: a yellow stun gun, a bolt cracking from its two prongs
p=Pic(); p.add(poly((3.6,12),(10,12),(8.6,21.8),(2,21.8)),'coal',bev=1.8,mid=2.8); p.add(arc(11,13.6,2.6,0,170,1.3),'coal',bev=.8,mid=2.8); p.add(rect(1,6.6,12.6,6.8,1.4),'gold',bev=2.2,mid=2.3); p.add(rect(2.8,9,6.6,1.8,.4),'coal',flat=1,sep=False)
p.add(rect(12.4,5.4,3,2.8,.4)|rect(12.4,11.8,3,2.8,.4),'steel',bev=1,mid=2.6); p.add(poly((14.6,8.6),(19.6,4.6),(18.8,8.8),(24,7.4),(18.8,15.6),(19.2,11),(14.6,11.6)),'ice',bev=1.2,mid=3); p.px('ice',3,(21,2),(23,3),(17,3),(22,16),(16,17),(20,18)); P['Stun Gun']=p
# Searchlight: a big lamp on its stand throwing a cone of light up and away
p=Pic(); e=circ(7,14,17.4); p.add(poly((7.4,8.6),(10,-4),(32,-4),(32,13.8),(12.6,16))&e,'gold',flat=2); p.add(poly((8.4,9.6),(14.4,-4),(32,-4),(32,8.6),(12.6,14.8))&e,'gold',flat=3,sep=False); p.add(poly((9.6,11.4),(19.6,-4),(30,-4),(30,3),(12,13.8))&e,'gold',flat=4,sep=False)
p.add(rect(1.6,20,11.4,2.6,.8),'steel',bev=1.2,mid=1.8); p.add(line(7.4,14,7.4,20.4,2.6),'steel',bev=1,mid=1.6)
p.add(rot(rect(1,9.2,9.4,9,3.4),-38,7,14),'steel',bev=3.4,mid=2.1); p.add(line(6.5,7.4,13.9,16.9,2.7),'steel',bev=1.1,mid=2.9); p.add(circ(6,15,1.6),'red',bev=1,mid=2.4); P['Searchlight']=p
# Hive Drones: a drone in front, its twin circling behind
p=Pic(); p.put(BEE,17.8,6.2,.52,mirror=True); p.put(BEE,9.4,15.6,.8); p.px('gold',3,(3,5),(6,3),(9,2),(21,16),(20,19),(18,21)); P['Hive Drones']=p
# Royal Dive: the crowned Queen crashing stinger first into a splash of honey
p=Pic(); w=ell(5,8.4,6,2.7,36)|ell(6.4,12.6,4,1.9,4); p.add(w|flip(w),'ice',bev=1.8,mid=2.8); h=curve((8,21),(3.4,20),(1.8,15),3.4,1.6)|curve((8,21),(7,19),(6.4,16.4),2.6,1.6)|circ(1.8,15,1.2)|circ(6.2,16.2,1.1); p.add(h|flip(h)|ell(12,21.2,9.4,2.6),'fire',bev=1.6,mid=2.7,amp=1)
b=ell(12,14.4,4.8,5.4)|poly((8.6,17),(15.4,17),(12,22.6)); p.add(b,'gold',bev=3.4,mid=2.8); p.add(b&((np.abs(Y-13.2)<1)|(np.abs(Y-17)<.95)),'coal',flat=1,sep=False)
p.add(circ(12,7.8,3.9),'gold',bev=2.6,mid=2.7); p.add(ell(9.8,7.8,1.4,1.7)|ell(14.2,7.8,1.4,1.7),'coal',flat=0,sep=False); p.px('bone',4,(9,7),(13,7)); p.add(poly((7.6,4.6),(6.8,.2),(9.8,2.2),(12,-.6),(14.2,2.2),(17.2,.2),(16.4,4.6)),'violet',bev=1.2,mid=2.8); p.px('gold',4,(12,3),(11,3),(9,3),(14,3))
p.px('fire',3,(3,12),(20,12)); P['Royal Dive']=p
# Bomber Escort: a bomb with wings, stripes and a lit fuse
p=Pic(); w=ell(4.6,8.4,5.6,2.9,35); p.add(w|flip(w),'ice',bev=1.8,mid=2.9); b=circ(12,14.4,7.4); p.add(b,'coal',bev=5,mid=2.4,amp=2); p.add(b&(np.abs(Y-18+((X-12)**2)*.03)<1.2),'gold',bev=1.2,mid=2.4,sep=False)
p.add(rect(9.8,5,4.4,3.4,.8),'steel',bev=1.2,mid=2.4); p.add(curve((12,5),(12.4,2),(15.4,2.8),1.4),'wood',bev=.8); p.add(star(16.6,2.8,2.9,1.3,4),'fire',flat=3); p.px('fire',4,(16,2),(16,3)); p.add(poly((6.8,11),(10.8,12.8),(10.6,14.6),(7.4,14.2)),'red',flat=3,sep=False); p.add(flip(poly((6.8,11),(10.8,12.8),(10.6,14.6),(7.4,14.2))),'red',flat=3,sep=False); p.px('steel',4,(8,9),(9,9)); P['Bomber Escort']=p
# Twin Scythes: crossed, a pink blade and a blue one swept outwards
p=Pic(); h=line(5.4,21.6,16.4,4.2,1.9); bl=(circ(14.4,12,9.2)&~circ(12.6,14.2,8.6)&(X>14.2))|poly((14.2,2.8),(18,2.6),(18.6,6.8),(15.2,6.6))
p.add(flip(h),'wood',bev=1,mid=1.8); p.add(flip(bl),'blue',bev=1.5,mid=2.7); p.add(h,'wood',bev=1,mid=2.2); p.add(bl,'pink',bev=1.5,mid=2.5); p.add(circ(12,11.4,1.4),'gold',bev=1); P['Twin Scythes']=p
# Final Reap: a phantom scythe hooked over a skull
p=Pic(); p.put(SKULL,8.8,15.4,.72); p.add(line(20.6,22.6,17.2,4,2.2),'wood',bev=1,mid=1.9); bl=(ell(12,11,11.6,9.8)&~ell(12.4,14.6,11.4,9.8)&(Y<13)&(X<19.6)); p.add(bl,'violet',bev=1.6,mid=2.5); p.add(rect(15.4,1.8,5,3.6,.8),'gold',bev=1.2,mid=2.2); p.px('violet',3,(1,17),(2,20),(0,14)); P['Final Reap']=p
# Scythe Throw: a giant scythe spinning, its swing trailing round it
p=Pic(); p.add(arc(12,12,10.6,95,200,3,.8),'pink',flat=1); p.add(arc(12,12,10.4,95,160,1.4,.6),'pink',flat=2,sep=False); 
p.add(line(4.4,19,15.4,5,2.3),'wood',bev=1,mid=2.2); bl=circ(10.4,12.6,12.2)&~circ(7,14.6,11.6)&(Y<22)&(X>11.4); p.add(bl,'pink',bev=2,mid=2.6); p.add(circ(14.6,5.8,2.1),'gold',bev=1.2); p.add(circ(8.6,13.6,1.3),'gold',bev=.8); P['Scythe Throw']=p
# Collapse Rounds: a bullet striking, the air round its tip sucked into a black hole
p=Pic(); cx,cy=14.4,9.2
for a in range(20,380,60): p.add(curve((cx+9.2*math.cos(math.radians(a)),cy+9.2*math.sin(math.radians(a))),(cx+7.4*math.cos(math.radians(a+42)),cy+7.4*math.sin(math.radians(a+42))),(cx+3.4*math.cos(math.radians(a+66)),cy+3.4*math.sin(math.radians(a+66))),1,2.6),'violet',flat=2,sep=False)
p.add(circ(cx,cy,4.6),'pink',bev=2,mid=2.8,sep=False); p.add(circ(cx,cy,2.9),'coal',flat=0,sep=False); p.put(BULLET,6.6,17.4,.62,a=45); P['Collapse Rounds']=p
# Graviton Rounds: a bullet with heavy rings of gravity turning round it
p=Pic(); r=ell(12,12,11,4.2,-24)&~ell(12,12,8.8,2.4,-24); up=(Y-12)+(X-12)*.45<0; p.add(r&up,'violet',bev=1,mid=1.6); p.put(BULLET,12,12,.98,mat='violet'); p.add(r&~up,'violet',bev=1,mid=2.8); p.add(circ(2.4,16.4,2),'pink',bev=1.6,mid=2.6); p.add(circ(21.6,7.6,1.6),'pink',bev=1.4,mid=2.6); P['Graviton Rounds']=p
# Dark Matter: a black orb in a tilted ring of violet light, burning straight on
p=Pic(); r=ell(12,12,11.6,4.4,-28)&~ell(12,12,7,1.7,-28); up=(Y-12)+(X-12)*.53<0; p.add(r&up,'violet',bev=1.4,mid=2); p.add(circ(12,12,7.4),'pink',bev=1.4,mid=2.6); p.add(circ(12,12,6),'coal',bev=5,mid=.7,amp=1,sep=False); p.add(r&~up,'violet',bev=1.4,mid=2.9); p.spark('pink',20,3,1); p.spark('pink',3,20,1); P['Dark Matter']=p
# Stone Sentinel: a quarry golem, small legs and great fists, its eyes and heart alight
p=Pic(); p.add(rect(7,17,4.4,5.4,1)|rect(12.6,17,4.4,5.4,1),'bone',bev=1.8,mid=1.2); p.add(rect(5.6,7.6,12.8,11,3),'bone',bev=3,mid=1.7); p.add(rect(8,2,8,7.4,1.8),'bone',bev=2.4,mid=2)
a=poly((.8,9),(5.6,6.4),(7,10.4),(5.6,14))|rect(.6,12.4,6.4,7.4,1.8); p.add(a|flip(a),'bone',bev=2.4,mid=1.9); p.add(rect(9,5,2.2,1.8)|rect(12.8,5,2.2,1.8),'gold',flat=3,sep=False); p.add(poly((12,10),(14.6,13),(12,16),(9.4,13)),'gold',bev=1.6,mid=2.8)
p.px('green',2,(1,9),(2,8),(3,8),(4,7),(8,2),(9,2),(10,2),(2,9)); p.px('green',3,(3,7),(9,1),(8,1)); p.px('bone',0,(18,14),(19,15),(19,16),(4,15),(4,16)); P['Stone Sentinel']=p
# Meteor Call: three meteors falling one after another
def meteor(p,x,y,r,tail):
    for w,h,i in ((1.04,1,1),(.74,.72,2),(.4,.46,3)): p.add(poly((x-r*w*.8,y-r*w*.6),(x+tail*h,y-tail*h*1.25),(x+r*w,y+r*w*.1))|circ(x,y,r*w),'fire',flat=i,sep=i==1)
    p.add(poly(*[(x-r*.06+r*q*math.cos(math.radians(a)),y+r*.1+r*q*math.sin(math.radians(a))) for a,q in ((-85,.92),(-40,1),(-5,.92),(30,1.05),(75,.95),(115,1.05),(155,.95),(200,1.04),(240,.95))]),'wood',bev=r*.8,mid=1.8,amp=2)
p=Pic(); meteor(p,3.8,8.2,2.9,5.6); meteor(p,18.4,17,3.2,5); meteor(p,9,15.8,5.6,12.2); p.px('fire',3,(7,15),(8,16),(10,17),(9,16),(11,14),(18,17),(3,9)); P['Meteor Call']=p
# Fault Line: a stone floor split open, fire bursting out of the crack
p=Pic(); p.add(poly((12,.6),(14.4,6),(18,3.4),(17.2,9.6),(15.6,22),(8.6,22),(6.6,10),(5.4,4.4),(9.4,7.4)),'fire',flat=1); p.add(poly((12,4.6),(13.6,9),(16,7.4),(14.6,22),(9.6,22),(8,8.4),(10.4,10)),'fire',flat=2,sep=False); p.add(poly((12,9),(13.6,14),(13,22),(10.6,22),(10.4,13.4)),'fire',flat=3,sep=False)
l=poly((-.4,13),(3,10.6),(8,12.4),(6.8,15),(9.8,17),(8.8,19.4),(10.6,23),(-.4,23)); p.add(l,'bone',bev=2,mid=1.8); r=poly((24.4,12),(20,10),(15.4,12.6),(17,15.4),(13.8,17.4),(15,20),(12.8,23),(24.4,23)); p.add(r,'bone',bev=2,mid=1.6)
p.add(poly((2.6,4),(5,3),(6,5.4),(3.6,6.8)),'bone',bev=1.2,mid=1.8); p.add(poly((19,5),(21.6,4),(22,7),(20,7.8)),'bone',bev=1.2,mid=1.8); p.px('bone',0,(2,16),(3,17),(3,18),(20,16),(20,17),(19,18)); P['Fault Line']=p
# Masquerade: the Duelist's white mask under a red feather, its violet double behind it
FACE=ell(12,11,7.6,7.4)|poly((4.6,12),(19.4,12),(15.6,19.4),(12,22.4),(8.4,19.4)); SLIT=poly((5.6,10),(8,8.8),(10.8,11.4),(10.4,12.8),(7.4,12.6)); SLIT=SLIT|flip(SLIT)
p=Pic(); d=lambda k:shift(scale(k,.88),-4,.4); p.add(d(FACE),'violet',bev=2.8,mid=1.6); p.add(d(SLIT),'pink',flat=3,sep=False)
g=lambda k:shift(scale(k,.92),2,1.8)
p.add(poly((13,7),(13.4,2.6),(16.4,.2),(20.4,.4),(23.4,3),(22.4,6.6),(20.6,4.4),(17.4,4.6),(15.4,7.4)),'red',bev=1.8,mid=2.3); p.add(g(FACE),'bone',bev=3.2,mid=2.8); p.add(g(SLIT),'coal',flat=0,sep=False); p.add(g(poly((12,2.8),(14.2,6),(12,9.6),(9.8,6))),'gold',bev=1.3,mid=2.6); p.px('red',2,(13,7),(14,7),(13,6))
p.add(g(poly((8.4,14.2),(9.4,16),(8.4,18.4),(7.4,16))),'red',flat=2,sep=False); p.add(g(curve((10.2,18.2),(12,19.4),(14.4,17.6),1.1)),'red',flat=1,sep=False); P['Masquerade']=p
# Salute: a red gauntlet raising a rapier before the strike, its sweep glowing behind
p=Pic(); p.add(arc(12,12,10.2,-105,-250,.6,3.4),'red',flat=1); p.add(arc(12,12,10.2,-140,-235,.6,1.6),'red',flat=2,sep=False); p.add(poly((10.2,13),(10.4,3),(12,-1),(13.6,3),(13.8,13)),'steel',bev=1.5,mid=2.6); p.add(line(12.4,3,12.4,12,.8),'steel',flat=1,sep=False)
p.add(arc(13.6,16.4,4.4,-75,75,1.6),'gold',bev=.9,mid=2.2); p.add(poly((5.4,10.6),(8,12),(16,12),(18.6,10.6),(17.6,14.4),(6.4,14.4)),'gold',bev=1.6,mid=2.5)
p.add(rect(8.6,14.4,6.8,6.4,1.8),'red',bev=2,mid=2.1); 
for i in (0,1,2): p.add(rect(8,14.4+i*2.1,5.4,2.1,.9),'red',bev=1,mid=2.6)
p.add(rect(8.2,20.6,7.6,3,.8),'bone',bev=1.2,mid=2.4); p.spark('gold',17,4,2); P['Salute']=p
# Hanging Blades: a blade hanging point down by a thread, two more flying out both ways
p=Pic(); a=poly((-.4,14),(4.6,11.4),(6,11.4),(6,16.6),(4.6,16.6)); p.add(a|flip(a),'red',bev=1.6,mid=2.8); g=rect(5.4,10.2,1.8,7.6,.6); p.add(g|flip(g),'gold',bev=1,mid=2)
p.add(line(12,-1,12,3,1),'bone',flat=2); p.add(rect(10.8,1.6,2.4,4.4,.8),'coal',bev=1.1,mid=2.8); p.add(poly((9.4,7),(14.6,7),(14.8,17),(12,23.6),(9.2,17)),'steel',bev=2,mid=2.6); p.add(line(12,9,12,20,.8),'steel',flat=1,sep=False); p.add(rect(6.6,5,10.8,2.6,1.1),'gold',bev=1.2,mid=2.5); P['Hanging Blades']=p
# Wailing Spirits: a wailing ghost with its arms up, two more behind it
p=Pic()
for x,y in ((4,6.4),(20,6.4)): p.add(circ(x,y,3.4)|curve((x,y+1),(x+(.6 if x<12 else -.6),y+7),(x+(4 if x<12 else -4),y+9),5,1),'teal',bev=2.4,mid=1.6); p.px('coal',0,(int(x)-1,int(y)-1),(int(x)+1,int(y)-1),(int(x),int(y)+1),(int(x)-1,int(y)),(int(x)+1,int(y)),(int(x),int(y)+2))
b=ell(12,9.6,5.6,6.4)|curve((12,10),(12.6,19),(6,21.6),10.6,1.4); arm=curve((7.4,14),(2.6,15.4),(2.4,11.4),2.8,2); p.add(arm|flip(arm),'teal',bev=1.4,mid=2.6); p.add(b,'teal',bev=3.6,mid=2.9)
p.add(ell(9.8,8.2,1.2,1.8,12)|ell(14.2,8.2,1.2,1.8,-12)|ell(12,13,1.6,2.4),'coal',flat=0,sep=False); P['Wailing Spirits']=p
# Bone Prison: great ribs risen in a ring, closing over a caught enemy
p=Pic(); p.add(ell(12,19.8,10.8,3.4),'teal',flat=1); p.add(ell(12,19.8,8.4,2.3),'teal',flat=2,sep=False)
c=curve((8,18),(6.6,9),(11,6),2.4,1.2); p.add(c|flip(c),'bone',bev=1.2,mid=1.3); p.add(circ(12,15.4,3.7),'red',bev=2.8,mid=2.1); p.px('gold',4,(11,15),(13,15)); p.px('coal',0,(11,17),(12,17),(13,17))
c=curve((4.6,21.4),(-2.6,6),(9.6,1.6),4,1.3); p.add(c|flip(c),'bone',bev=1.8,mid=2.5); p.px('teal',3,(12,22),(9,21),(15,21),(12,3),(12,1)); P['Bone Prison']=p
# Grave Hands: a dead hand clawing up out of the grave dirt
p=Pic(); p.add(poly((8.6,21),(9.2,14),(15.4,14),(16,21)),'green',bev=2.2,mid=1.4); p.add(rect(7.4,8.4,9.2,7,2.4),'green',bev=2.4,mid=1.7)
for a,b,c in (((8.4,10),(6.6,6.4),(7.8,2.6)),((11,9.4),(10.6,4.6),(11.8,.8)),((13.6,9.4),(14.6,4.8),(15.4,1.4)),((15.8,10.6),(19,7.6),(18.8,4))): p.add(curve(a,b,c,2.6,1.7),'green',bev=1.2,mid=2); p.px('bone',3,(int(c[0]),int(c[1])))
p.add(curve((8.6,14),(4.6,13.4),(3.4,9.4),2.8,1.7),'green',bev=1.2,mid=1.9); p.px('bone',3,(3,9)); p.px('green',0,(10,12),(12,12),(14,12))
p.add(ell(12,21.4,11,3)|circ(5,19.6,2.2)|circ(18.6,19.4,2.6)|circ(12,19.8,2),'wood',bev=2,mid=1.6); p.px('wood',3,(2,17),(21,16),(20,14),(4,16)); P['Grave Hands']=p
# Storm Orb: a ball of blue lightning, a bolt burning inside, sparks arcing off it
p=Pic()
for a in (30,120,210,300): p.add(rot(path([(17,12),(19.6,10.4),(19.8,13.2),(24,11)],1.25,.9),a),'ice',flat=3)
p.add(circ(12,12,7.6),'blue',bev=5.4,mid=1.9,amp=1.9); p.add(poly((14.4,5.2),(7.8,12.6),(11.2,12.8),(9.6,18.8),(16.4,11),(12.8,10.8)),'gold',bev=1.4,mid=3); p.px('ice',4,(7,8),(8,7)); P['Storm Orb']=p
# Rod Cage: two of the Herald's rods, lightning strung between them
p=Pic(); z=poly((6,3.4),(13.6,5.2),(12.6,2),(19,4.4),(19,6.6),(10.6,5.4),(11.6,8.6),(6,5.6)); p.add(z|shift(z,0,9.4),'ice',bev=1.1,mid=3)
for x in (4.2,19.8): p.add(rect(x-1.2,6,2.4,14),'steel',bev=1.2,mid=2.2); p.add(rect(x-2.4,9,4.8,1.8,.6)|rect(x-2.4,12.2,4.8,1.8,.6)|rect(x-2.4,15.4,4.8,1.8,.6),'gold',bev=1,mid=2.3); p.add(rect(x-3.4,19.2,6.8,3.4,.8),'steel',bev=1.4,mid=1.7); p.add(circ(x,4.6,3.2),'gold',bev=2.4,mid=2.4)
p.px('ice',4,(12,18),(9,19),(14,20),(12,11)); P['Rod Cage']=p
# Calm Eye: a hurricane's arms wheeling round one calm open eye
p=Pic()
for i in range(4): a=i*90+20; p.add(path([(12+(4.6+t*7)*math.cos(math.radians(a-t*125)),12+(4.6+t*7)*math.sin(math.radians(a-t*125))) for t in np.linspace(0,1,16)],5.4,.8),'blue',bev=2,mid=2)
p.add(circ(12,12,7),'blue',bev=2,mid=1.4,sep=False); e=poly((5,12),(8,8.8),(12,7.4),(16,8.8),(19,12),(16,15.2),(12,16.6),(8,15.2)); p.add(e,'ice',bev=1.4,mid=3.4); p.add(circ(12,12,3.1),'gold',bev=2,mid=2.4,sep=False); p.add(circ(12,12,1.3),'coal',flat=0,sep=False); p.px('ice',4,(11,10)); P['Calm Eye']=p
# Tunnel Worm: a lamprey bursting up through the floor, its round mouth all teeth
p=Pic(); b=curve((7,22),(4.4,11),(12.6,9),8.4,10); p.add(b,'pink',bev=4,mid=1.5); 
for x0,y0,x1,y1 in ((3,17.4,9.6,16.6),(3.4,13.6,9.6,14.2)): p.add(line(x0,y0,x1,y1,1),'pink',flat=0,sep=False)
p.add(circ(14.4,9,7.8),'pink',bev=2,mid=2.3); p.add(circ(14.4,9,5.6),'red',flat=1,sep=False); p.add(circ(14.4,9,2.4),'coal',flat=0,sep=False)
for a in range(0,360,45): p.add(poly(*[(14.4+r*math.cos(math.radians(a+d)),9+r*math.sin(math.radians(a+d))) for r,d in ((6,-17),(6,17),(2.6,0))]),'bone',bev=1,mid=3,sep=False)
p.add(ell(9,22,8.6,2.6)|circ(2.6,20.4,2)|circ(14.6,20.2,2.4),'wood',bev=1.8,mid=1.7); p.px('wood',3,(1,16),(18,19),(20,21),(19,17)); P['Tunnel Worm']=p
# Swallow: the Devourer's head, jaws wide, sucking bullets in
p=Pic(); p.add(ell(5.6,12,7,7.6),'green',bev=4,mid=1.6); u=poly((1,6),(5,2.4),(11,.6),(17,1),(19,3.4),(17,5),(8.4,12)); d=vflip(u); p.add(poly((6,12),(15.6,4),(15.6,20)),'red',flat=0); p.add(poly((9.6,12),(15.6,9.4),(17,12),(15.6,14.6)),'red',flat=1,sep=False); p.add(u|d,'green',bev=2.4,mid=2.1)
for x,y in ((10.8,8.6),(14,6),(17.2,3.8)): k=poly((x-1.7,y+.4),(x+1.3,y-1.6),(x+.9,y+3)); p.add(k|vflip(k),'bone',bev=1,mid=3,sep=False)
p.add(circ(7,5.8,1.9),'gold',flat=3); p.px('coal',0,(7,5),(7,6))
for x,y in ((13.6,12),(20.8,9),(21,15)): p.add(poly((x-3,y),(x-1,y-1.4),(x+.6,y-1.4),(x+.6,y+1.4),(x-1,y+1.4)),'gold',bev=1.2,mid=2.8); p.add(rect(x+.6,y-1.5,1.6,3),'steel',bev=1,mid=2.4)
P['Swallow']=p
# Jaws: the Devourer's two jaws snapping shut, tooth between tooth
p=Pic(); u=poly((1.4,8.6),(3,3.6),(8,1),(16,1),(21,3.6),(22.6,8.6),(12,9.6)); p.add(u,'pink',bev=2.4,mid=1.9); p.add(vflip(u),'pink',bev=2.4,mid=1.5)
for x in (3.4,9.2,14.8,20.6): p.add(poly((x-2.4,7),(x+2.4,7),(x,14.2)),'bone',bev=1.4,mid=2.8)
for x in (6.3,12,17.7): p.add(poly((x-2.4,17),(x+2.4,17),(x,9.8)),'bone',bev=1.4,mid=2.3)
P['Jaws']=p
# Echo: a little eclipse, the echoes of four other bosses circling it
p=Pic(); p.add(ring(12,12,9.2,1),'violet',flat=1); p.add(star(12,12,8.4,5.6,12),'gold',flat=2); p.add(circ(12,12,6),'gold',flat=4,sep=False); p.add(circ(12,12,5),'coal',bev=4,mid=.5,amp=.9,sep=False)
for a,mt in ((-135,'fire'),(-45,'green'),(45,'ice'),(135,'violet')): p.add(circ(12+9.4*math.cos(math.radians(a)),12+9.4*math.sin(math.radians(a)),3),mt,bev=2.4,mid=2.3)
P['Echo']=p
# Totality: the sun gone behind a black moon, its last gem of light on the rim
p=Pic()
for i,(r,k) in enumerate(((12,1),(10.4,1),(12,1),(10,1),(11.8,1),(10.4,1),(12,1),(10,1))): a=i*45+10; p.add(poly(*[(12+q*math.cos(math.radians(a+d)),12+q*math.sin(math.radians(a+d))) for q,d in ((7,-22),(r,0),(7,22))]),'violet',flat=1,sep=False)
p.add(circ(12,12,9),'violet',flat=2,sep=False); p.add(circ(12,12,8),'bone',flat=4,sep=False); p.add(circ(11.6,12.4,7.2),'coal',bev=6,mid=.4,amp=.8,sep=False); p.add(star(17.6,6.4,5.4,1.7,4,-90),'gold',flat=3,sep=False); p.add(circ(17.6,6.4,2),'gold',flat=4,sep=False); P['Totality']=p
# Corona: a ring of the sun's fire burning round you
p=Pic(); 
for k,i in ((1,1),(.86,2)):
    f=np.zeros((M,M),bool)
    for a in range(0,360,40): f|=poly(*[(12+q*math.cos(math.radians(a+d)),12+q*math.sin(math.radians(a+d))) for q,d in ((8,-24),(12.2*k,20),(8,26))])
    p.add((f|circ(12,12,9.8*k))&~circ(12,12,6.4),'fire',flat=i,sep=False)
p.add(ring(12,12,7,1.6),'fire',flat=3,sep=False); p.add(circ(12,9.6,2.2),'ice',bev=1.6,mid=2.6); p.add(poly((8.6,16.6),(9.2,13.4),(11,12.2),(13,12.2),(14.8,13.4),(15.4,16.6)),'ice',bev=1.6,mid=2.2); P['Corona']=p

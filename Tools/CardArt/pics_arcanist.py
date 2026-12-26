"""The Arcanist's cards: violet force and gold runes."""
from kit import *
from motifs import *
P={}
# an enemy: a red horned head with gold eyes
_h=poly((5.6,9.4),(2.6,1.6),(10.4,6)); FOE=[m(_h|flip(_h),'bone',bev=1.6,mid=2.4),m(circ(12,13.2,8.4),'red',True,bev=5,mid=2),m(poly((7,11),(11,13),(10.6,15),(7.6,14.4))|flip(poly((7,11),(11,13),(10.6,15),(7.6,14.4))),'gold',flat=3,sep=False),m(rect(9,17.4,6,1.4,.4),'red',flat=0,sep=False)]
# a friend: a blue helmeted head and shoulders
PAL=[m(poly((3,22),(4,16),(8,13.4),(16,13.4),(20,16),(21,22)),'blue',True,bev=3,mid=2),m(circ(12,8.4,6),'blue',True,bev=4,mid=2.3),m(rect(7.4,7,9.2,4,1.6),'ice',bev=1.4,mid=3)]
# Kinetic Grasp: an open hand holding up a violet knot with enemies in it
p=Pic(); p.add(circ(12,8,8),'violet',flat=1); p.add(ring(12,8,7.4,1.3),'violet',flat=3,sep=False); p.put(FOE,8.8,6.4,.36); p.put(FOE,15.4,8,.36); p.put(FOE,10.6,11.6,.32)
p.add(rect(9,19,6.4,4.6,.8),'violet',bev=1.4,mid=1.8)
for a,b,c in (((6.6,18),(2.8,16.6),(2.4,12.6)),((8.6,17.4),(6,16),(6.2,14.4)),((15.6,17.4),(18,16),(17.8,14.4)),((17,18.4),(21.6,17),(21.8,13))): p.add(curve(a,b,c,2.6,2),'skin',bev=1.2,mid=2.4)
p.add(ell(12,18,6,2.9),'skin',bev=2,mid=2.3); P['Kinetic Grasp']=p
# Arcane Tether: an ally lassoed in a gold cord, a violet hand hauling them in
p=Pic(); p.add(line(17.4,14,21.6,21.4,3.4)|line(15,14.6,15.4,21.8,3.4),'blue',bev=1.6,mid=1.7); p.add(line(20,8.6,22.6,3.6,2.8),'blue',bev=1.4,mid=2.1); p.add(poly((11.4,8.6),(13.6,7),(19.4,7),(21.4,9),(20,16),(13,16)),'blue',bev=2.4,mid=2.1)
p.add(circ(15.4,4.6,4),'blue',bev=2.8,mid=2.5); p.add(rect(11.8,3.4,5.8,2.8,1.2),'ice',bev=1.2,mid=3)
p.add(arc(16.4,10.2,6.2,-14,194,2.2,ry=2.6),'gold',bev=1,mid=2.8); p.add(curve((10.4,10.6),(7.6,11),(6,16.6),2.1,2.2),'gold',bev=1,mid=2.5)
p.add(poly((-.4,20),(3,17.2),(7.6,21),(5,24),(-.4,24)),'violet',bev=1.8,mid=1.5); p.add(rot(rect(2,14.6,7,5.8,2),20,5.4,17.4),'violet',bev=2,mid=2.5); p.px('violet',0,(4,17),(6,18),(4,18),(6,19)); P['Arcane Tether']=p
# Possess: a violet spirit pouring down into an enemy, its eyes gone violet
p=Pic(); p.put(FOE,12,15.6,.8,mat={'gold':'red'}); p.add(poly((7.2,14),(11.4,15.6),(11.2,17.8),(7.6,17.2))|flip(poly((7.2,14),(11.4,15.6),(11.2,17.8),(7.6,17.2))),'violet',flat=4)
p.add(curve((12.4,5.4),(13.4,9),(11.6,12.2),8.4,2.4)|circ(12.4,4.8,4.4),'violet',bev=2.8,mid=2.5); a=curve((9,6),(4.6,6.6),(4.8,2.6),2.2,1.4); p.add(a|shift(flip(a),.8,0),'violet',bev=1.2,mid=2.3,sep=False); p.add(ell(10.8,4.4,1,1.4)|ell(14.2,4.4,1,1.4),'coal',flat=0,sep=False); P['Possess']=p
# Telekinetic Crush: a violet grip slamming two enemies together
p=Pic(); g=arc(12,12,10,115,245,3.4,3.4)|poly((7,.6),(9.6,4.4),(5.4,6.4))|poly((7,23.4),(9.6,19.6),(5.4,17.6)); p.add(star(12,12,8.6,3.4,8,-90),'fire',flat=3); p.put(FOE,8,12,.5,a=12); p.put(FOE,16,12,.5,a=-12); p.add(g|flip(g),'violet',bev=1.6,mid=2.4); P['Telekinetic Crush']=p
# Sigil of Ruin: a gold ring of runes round an open eye
p=Pic(); p.add(ring(12,12,8.6,2),'gold',bev=1,mid=2.3)
for a in range(0,360,90): p.add(rot(poly((12,-.4),(14.4,3.4),(12,7),(9.6,3.4)),a),'gold',bev=1.4,mid=2.7)
p.add(poly((4.6,12),(8.4,8.6),(12,7.4),(15.6,8.6),(19.4,12),(15.6,15.4),(12,16.6),(8.4,15.4)),'gold',bev=1.2,mid=3.2); p.add(circ(12,12,3.5),'violet',bev=2,mid=2.2,sep=False); p.add(ell(12,12,.9,2.6),'coal',flat=0,sep=False); P['Sigil of Ruin']=p
# Phase Step: you slipping away in a violet streak from the rune left on the floor
p=Pic(); p.add(ell(6.6,18.8,6.4,3.9),'pink',flat=3); p.add(ell(6.6,18.8,4.9,2.6),'violet',flat=0,sep=False); p.add(poly((6.6,16.8),(9,18.8),(6.6,20.8),(4.2,18.8)),'pink',flat=4,sep=False)
p.add(poly((4,13.6),(14,2.6),(14,8)),'violet',flat=1); p.add(poly((6.6,14.4),(14,6.6),(15,13)),'violet',flat=2)
p.add(poly((14.4,10),(19.4,9),(22.6,18),(17.6,17),(13.4,19.6),(13,14)),'violet',bev=2.2,mid=1.9); p.add(poly((12.6,8),(14,2.6),(17.6,.8),(21,3),(21.6,8),(18.6,11),(15,10.6)),'violet',bev=2.6,mid=2.4); p.add(ell(17.8,6.6,2.7,3),'coal',flat=0,sep=False); p.px('gold',4,(17,6),(19,6)); p.add(line(14,12.4,20.6,11.4,1.4),'gold',bev=.8,mid=2.6); P['Phase Step']=p
# Heavy Knot: the knot bound tight round an enemy, bursting wide where it lands
p=Pic(); p.add(star(12,12.4,12.6,7,9,-70),'pink',flat=2); p.add(star(12,12.4,10.8,6.6,9,-70),'pink',flat=3,sep=False)
p.add(circ(12,12.4,7.6),'violet',bev=4.6,mid=1.5,amp=2); p.put(FOE,12.2,12,.58)
for a,b,c in (((4.4,12),(9,20.6),(19.6,14.4)),((6,7.4),(12,2),(18.4,8))): p.add(curve(a,b,c,2.7,2.4),'violet',bev=1.3,mid=3)
P['Heavy Knot']=p
# Soul Anchor: a gold anchor with a green heart hung on its shank
p=Pic(); p.add(ring(12,3.6,2.9,1.8),'gold',bev=.9,mid=2.7); p.add(rect(10.6,6,2.8,16,.4),'gold',bev=1.3,mid=2.4); p.add(arc(12,11.6,9,18,162,3.2),'gold',bev=1.5,mid=2.3); f=poly((.4,15),(3.4,9.6),(7.6,14.4)); p.add(f|flip(f),'gold',bev=1.4,mid=2.7); p.add(rect(5.4,6.6,13.2,2.8,1.2),'gold',bev=1.2,mid=2.6)
p.put(HEART,12,14.2,.46,mat='green'); p.px('violet',3,(2,3),(4,5),(20,2),(21,6),(18,4),(3,7)); P['Soul Anchor']=p
# Deep Possession: an hourglass, the spirit above running down into the enemy below
p=Pic(); p.add(poly((4.6,3),(19.4,3),(18.6,8),(13.6,12),(18.6,16),(19.4,21),(4.6,21),(5.4,16),(10.4,12),(5.4,8)),'ice',bev=1.4,mid=.9,amp=1); p.add(circ(12,6.4,4.2)|poly((8,7.4),(16,7.4),(12.6,13),(11.4,13)),'violet',bev=2.6,mid=2.6); p.add(ell(10.4,6.4,.95,1.4)|ell(13.6,6.4,.95,1.4),'coal',flat=0,sep=False)
p.put(FOE,12,16.8,.46); p.add(rect(3,.6,18,3,1)|rect(3,20.6,18,3,1),'gold',bev=1.4,mid=2.4); P['Deep Possession']=p
# Crushing Will: a great violet claw closing on an enemy from above, sparks flying off it
p=Pic(); c=curve((9,4),(4.4,8),(7.6,14),3,1.6); p.add(c|flip(c),'violet',bev=1.4,mid=1.4); p.put(FOE,12,14,.62)
c=path([(7.6,5.4),(3.4,8.4),(2.4,13),(4,17.4),(8.2,20.8)],4.4,1.5); p.add(c|flip(c),'violet',bev=2,mid=2.4); p.add(rect(4.6,1.8,14.8,5.4,2.6),'violet',bev=2.6,mid=2.6); p.add(rect(7,-.2,10,2.9,.8),'gold',bev=1.2,mid=2.5)
p.px('fire',3,(12,21),(11,21),(12,22),(11,22),(10,23),(13,23),(1,21),(2,20),(22,21),(21,20)); P['Crushing Will']=p
# Deep Mark: the sigil's gold eye burnt into an enemy's brow, rays spreading wide
p=Pic()
for a in range(0,360,45): p.add(rot(poly((12,-.6),(13.9,5),(10.1,5)),a+22.5),'gold',flat=2)
p.put(FOE,12,13.2,.9,mat={'gold':'red'}); p.px('red',0,*[(x,y) for x in (7,8,9,14,15,16) for y in (15,16)]); p.px('gold',3,(8,16),(9,16),(14,16),(15,16),(7,15),(16,15),(8,15),(15,15))
p.add(poly((5.6,10.4),(9,7.6),(12,6.6),(15,7.6),(18.4,10.4),(15,13),(12,14),(9,13)),'gold',bev=1.2,mid=3); p.add(circ(12,10.3,2.5),'violet',bev=1.4,mid=2.6,sep=False); p.px('coal',0,(11,10),(12,10),(11,11),(12,11),(11,9),(12,9)); P['Deep Mark']=p
# Unstable Rune: the rune on the floor blowing up, its diamond split by the blast
p=Pic(); p.add(ell(12,18.8,11.6,4.6),'pink',flat=3); p.add(ell(12,18.8,9.6,3.1),'violet',flat=0,sep=False)
p.add(poly((6.6,19.6),(1.6,9.4),(5.8,10),(5,2.6),(9.4,5),(12,-.4),(14.6,5),(19,2.6),(18.2,10),(22.4,9.4),(17.4,19.6)),'pink',flat=2)
p.add(poly((12,3.4),(19,12),(12,20.6),(5,12)),'violet',bev=2.6,mid=2.3); p.add(path([(12,4.4),(10.6,8),(13.4,11),(10.8,14.4),(12,19.4)],1.9),'pink',flat=4,sep=False); P['Unstable Rune']=p

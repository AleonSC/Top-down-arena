"""The cards any class can get: stats, the parry shield, weapon mods, move swaps, milestones."""
from kit import *
from motifs import *
P={}
SHOT=[m(poly((2,8),(12,8),(18,9.4),(21.8,12),(18,14.6),(12,16),(2,16)),'gold',True,bev=3),m(rect(2,8,4,8),'steel',bev=3)]   # a round flying right
ROUND=[m(poly((9,11),(9.4,7),(10.8,4.4),(12,3.4),(13.2,4.4),(14.6,7),(15,11)),'gold',True,bev=2),m(rect(9,11,6,9.6,.5),'steel',bev=2),m(rect(8.4,19,7.2,1.8,.4),'steel',flat=1)]
def speed(p,*lines,mat='ice',i=3):
    for x,y,n in lines: p.px(mat,i,*[(x+k,y) for k in range(n)])
    return p
def heater(x=12,y=12,k=1): return shift(scale(poly((3.6,4.6),(12,2.2),(20.4,4.6),(20,12.4),(17,18),(12,21.8),(7,18),(4,12.4)),k),x-12,y-12)
# Sharpened Rounds: one round, its tip ground to a gleaming point
p=Pic(); p.put(BULLET,12,13.2,k=1.04,mat={'steel':'gold'}); p.add(poly((7.6,11.4),(8.4,7),(12,.6),(15.6,7),(16.4,11.4)),'steel',bev=2.2,mid=3); p.spark('ice',18,4,3); p.px('ice',4,(5,7),(20,10)); P['Sharpened Rounds']=p
# Quick Trigger: a trigger being squeezed, two streaks behind
p=Pic(); p.add(poly((1.6,3),(22.4,3),(22.4,9),(18,9.4),(1.6,9.4)),'steel',bev=2.2); p.add(path([(4.4,9),(5,15.4),(9,18.6),(15,18.6),(18.6,15),(19,9)],2.2),'steel',bev=1.1,mid=1.7); p.add(path([(12.6,8.6),(12.8,12),(10,15)],3,2),'gold',bev=1.4,mid=2.6); p.px('steel',1,(4,5),(5,5),(6,5),(8,5),(9,5),(10,5)); p.px('gold',3,(1,14),(2,17),(5,20),(22,14),(21,17)); P['Quick Trigger']=p
# Hair Trigger: three rounds leaving nose to tail
p=Pic()
for y,x in((5.4,14.4),(12,16.4),(18.6,14.4)): p.put(SHOT,x,y,k=.56)
speed(p,(1,5,6),(3,12,6),(1,18,6),(0,9,3),(0,15,3)); P['Hair Trigger']=p
# Magnum Rounds: a normal round beside a huge one
p=Pic(); p.put(ROUND,5.4,15.6,k=.62); p.put(BULLET,15,12,k=1.08); P['Magnum Rounds']=p
# Light Boots: a boot with a small wing at the heel
p=Pic(); p.put(BOOT,12.8,12.6,k=.92); p.put(WING,5.4,9.4,k=.5,mirror=True); P['Light Boots']=p
# Sprinter: a boot at full stride, tipped forward, wind behind
p=Pic(); p.put(BOOT,14,11.6,k=.9,a=22,mat='red'); speed(p,(1,6,6),(0,10,5),(2,14,5),(4,18,5)); P['Sprinter']=p
# Vitality: a heart
p=Pic(); p.put(HEART); p.px('red',4,(6,6),(7,6),(5,7),(5,8)); P['Vitality']=p
# Fortitude: a heart strapped in steel
p=Pic(); p.put(HEART,12,12,k=1.08); p.add(poly((1.6,9.4),(22.4,9.4),(21,13),(3,13)),'steel',bev=1.5); p.px('steel',0,(5,11),(9,11),(14,11),(18,11)); P['Fortitude']=p
# Iron Constitution: a heart of solid steel, riveted
p=Pic(); p.put(HEART,12,12,k=1.08,mat='steel'); p.put(HEART,12,12.2,k=.5); p.px('steel',4,(4,10),(19,10),(12,19)); P['Iron Constitution']=p
# Mending: a heart with a stitched-in white cross
p=Pic(); p.put(HEART,12,12,k=1.04); p.put(PLUS,12,11.4,k=.5,mat='bone'); P['Mending']=p
# Regeneration: a heart inside a green renewing loop
p=Pic(); p.add(arc(12,12,9.8,-60,200,2.2),'green',bev=1.1,mid=2.4); p.add(poly((13.4,.4),(20.6,3.4),(14.4,8)),'green',bev=1.4,mid=2.5); p.put(HEART,12,12.4,k=.62); P['Regeneration']=p
# Focus: an hourglass
p=Pic(); p.put(HOURGLASS); P['Focus']=p
# Clarity: an hourglass of ice-blue sand, ringed by a gleam
p=Pic(); p.put(HOURGLASS,12,12,k=.86,mat={'gold':'violet','wood':'gold'}); p.spark('ice',3,6,2); p.spark('ice',20,17,2); p.px('ice',3,(20,5),(3,18)); P['Clarity']=p
# Quickening: a clock with its hands a blur
p=Pic(); p.put(CLOCK,13.4,12,k=.94); speed(p,(0,7,5),(0,12,3),(0,17,5)); p.add(poly((13.4,12),(17,5.4),(20,8.6)),'gold',flat=3,sep=False); P['Quickening']=p
# Quick Refit: a wrench over a plate
p=Pic(); p.put(SHIELD,10,12.6,k=.84,mat='steel'); p.add(line(9,20,17.4,8.6,3),'gold',bev=1.5); p.add(circ(18.4,6.8,4.4)&~rot(rect(16.6,0,3.6,6.4),36,18.4,6.8),'gold',bev=1.6); P['Quick Refit']=p
# Thick Skin: a steel breastplate
p=Pic(); b=poly((5,4),(9,3),(10,6.6),(14,6.6),(15,3),(19,4),(19.6,12),(17.4,20.4),(12,22.4),(6.6,20.4),(4.4,12)); p.add(b,'steel',bev=3.4); p.add(ell(3.8,7.4,3.6,3.8)|ell(20.2,7.4,3.6,3.8),'steel',bev=2.6,mid=2.3); p.add((line(12,8,12,15,1.1)|curve((6,14.6),(9.4,17),(12,14.8),1.1)|curve((12,14.8),(14.6,17),(18,14.6),1.1)),'steel',flat=1,sep=False); p.add(rect(5.8,18,12.4,2,.4)&b,'gold',bev=1.1); P['Thick Skin']=p
# Iron Plates: three stacked plates, riveted
p=Pic()
for i,y in enumerate((14.6,9,3.4)): p.add(poly((3,y),(21,y),(19.6,y+6),(12,y+8),(4.4,y+6)),'steel',bev=1.8,mid=1.7+.35*i); p.px('gold',3,(5,int(y)+2),(18,int(y)+2))
P['Iron Plates']=p
# Shared Plating: one shield held out over two smaller ones
p=Pic(); p.put(SHIELD,5.6,16,k=.55,mat='green'); p.put(SHIELD,18.4,16,k=.55,mat='green'); p.put(SHIELD,12,8.8,k=.8); P['Shared Plating']=p
# Reinforced Guard: the parry shield banded with steel
p=Pic(); p.add(heater(),'blue',bev=3); p.add(rect(2,7,20,2.8)&heater(),'steel',bev=1.3); p.add(rect(2,13.6,20,2.8)&heater(),'steel',bev=1.3); p.px('gold',3,(6,8),(12,8),(17,8),(8,15),(12,15),(15,15)); P['Reinforced Guard']=p
# Wide Guard: a broad curved shield sweeping round
p=Pic(); p.add(arc(12,19,13.4,-164,-16,5,ry=13.4)&(X>.6)&(X<23.4),'blue',bev=2.6); p.add(arc(12,19,15.4,-150,-30,1.1,ry=15.4),'ice',flat=4,sep=False); p.put(SHIELD,12,16.6,k=.52,mat='steel'); P['Wide Guard']=p
# Light Guard: the parry shield on a white wing
p=Pic(); p.put(WING,7.6,11.6,k=.86,mirror=True); p.put(SHIELD,15.4,12.8,k=.74); P['Light Guard']=p
# Mirror Guard: a glass shield, a shot glancing off
p=Pic(); p.add(heater(9.6,12.4,.96),'steel',bev=1.5); p.add(heater(9.6,12.4,.74),'ice',bev=2,mid=2.4); p.add((line(5,15,12.6,6.4,1.6)|line(8,17.4,14,10.6,1))&heater(9.6,12.4,.74),'ice',flat=4,sep=False); p.add(line(17,11,21.6,5.6,2),'red',bev=1); p.add(poly((23,3),(22.6,8.4),(18.6,5)),'red',bev=1,mid=2.6); P['Mirror Guard']=p
# Riposte: a blade thrust from behind the shield
p=Pic(); p.put(SHIELD,8.6,13.6,k=.8); p.put(SWORD,14.4,9.6,k=.86); P['Riposte']=p
# Counterstance: a shield cracking with stored lightning
p=Pic(); p.put(SHIELD,12,12,k=1); p.put(BOLT,12.4,11.6,k=.78); P['Counterstance']=p
# Extra Use: a charge card, one pip lit and one more dropping in
def uses(lit):
    p=Pic(); p.add(rect(3,5,18,16,2),'steel',bev=1.6,mid=1.4); p.add(rect(5,7,14,12,1),'coal',flat=0,sep=False)
    if lit<0: p.add(rect(6.6,9,4.4,8,1),'gold',bev=1.6,mid=2.5); p.add(rect(13,9,4.4,8,1),'gold',bev=1.6,mid=2.5); p.add(poly((15.2,7.4),(18.6,3.6),(16.4,3.6),(16.4,.6),(14,.6),(14,3.6),(11.8,3.6)),'green',bev=1.2,mid=2.6)
    else:
        for i in range(4): p.add(rect(6+(i%2)*6.4,8+(i//2)*5.4,5.4,4.4,.8),'gold' if i==lit else 'coal',bev=1.3,mid=2.7 if i==lit else 2)
        p.spark('gold',int(8+(lit%2)*6),int(9+(lit//2)*6),1,4)
    return p
P['Extra Use']=uses(-1)
for i,n in enumerate(('1st','2nd','3rd','4th')): P[f'Extra Use: {n} Ability']=uses(i)
# Sanctuary: a healing cross in a wide green ring
p=Pic(); p.add(ring(12,12,10.2,1.8),'green',bev=1,mid=2.4); p.add(ring(12,12,7.2,1),'green',flat=1); p.put(PLUS,12,12,k=.5,mat='green'); p.px('green',4,(4,4),(19,4),(4,19),(19,19)); P['Sanctuary']=p
# Multishot: three rounds fanned
p=Pic(); p.put(ROUND,5.6,13.4,k=.88,a=-24); p.put(ROUND,18.4,13.4,k=.88,a=24); p.put(ROUND,12,11.4,k=1); P['Multishot']=p
# Barrage: a wall of rounds
p=Pic()
for r,(y,xs) in enumerate(((5.4,(4.4,9.6,14.8,20)),(12.4,(4.4,9.6,14.8,20)))): 
    for x in xs: p.put(ROUND,x-.4,y+1.4,k=.66)
p.add(rect(1,18.4,22,3.4,.8),'steel',bev=1.4,mid=1.5); P['Barrage']=p
# Hollow Points: a round with its nose opened out in petals
p=Pic(); p.add(poly((8.4,12),(3.4,5),(7.4,4.4),(9.6,7.4),(12,2.4),(14.4,7.4),(16.6,4.4),(20.6,5),(15.6,12)),'gold',bev=2,mid=2.3); p.add(ell(12,9.4,2.6,1.6),'red',flat=1); p.add(rect(8.2,11.6,7.6,9.6,.6),'steel',bev=2.6); p.add(rect(7.4,19.6,9.2,2,.4),'steel',flat=1); P['Hollow Points']=p
# Second Helping: two of the same card
CARD=[m(rect(5,3,14,18,1.6),'violet',True,bev=1.4),m(rect(7,5,10,14,.8),'coal',flat=1,sep=False)]
p=Pic(); p.put(CARD,8.6,11,k=.88,a=-10,mat='blue'); p.put(CARD,14.6,12.8,k=.92,a=8,mat='gold'); p.put(STAR,14.6,12.8,k=.42); P['Second Helping']=p
# Wide Choice: a fanned hand of cards
p=Pic()
for i,(a,c) in enumerate(((-36,'red'),(-12,'blue'),(12,'violet'),(36,'gold'))): p.add(rot(rect(8.4,2.4,7.4,13,1.2),a,12,22),c,bev=1.3); p.add(rot(rect(10,4.2,4.2,9.4,.4),a,12,22),c,flat=1,sep=False)
P['Wide Choice']=p
# Piercing Rounds: a round straight through a heavy plate
p=Pic(); p.add(rect(10.4,1.6,5,20.8,.8),'steel',bev=1.8,mid=1.7); p.add(poly((9,9),(16.6,7),(16.6,17),(9,15)),'coal',flat=0,sep=False); p.put(SHOT,14,12,k=.86); speed(p,(0,10,3),(0,13,3),mat='gold',i=2); p.px('steel',3,(17,5),(19,3),(18,18),(20,20),(8,6),(8,17)); P['Piercing Rounds']=p
# Velocity Rounds: a slim dart of a round with a long hot trail
p=Pic(); p.add(poly((0,10),(12,8.4),(12,15.6),(0,14)),'fire',flat=1); p.add(poly((2,11),(12,9.6),(12,14.4),(2,13)),'fire',flat=2,sep=False); p.add(poly((6,11.6),(12,10.8),(12,13.2),(6,12.4)),'fire',flat=4,sep=False); p.add(poly((10,7.6),(16,8.4),(23.4,12),(16,15.6),(10,16.4)),'steel',bev=2.4,mid=2.4); speed(p,(3,5,7),(1,18,7)); P['Velocity Rounds']=p
# Homing Rounds: a round bending round into a marked target
p=Pic(); p.put(RETICLE,16.6,7.4,k=.62); p.add(curve((2,9),(3,22),(12.4,15.4),2.2),'steel',bev=1,mid=1.4); p.add(rot(poly((9,15),(14,15),(16.4,17),(14,19),(9,19)),-42,12,17),'gold',bev=1.7,mid=2.5); P['Homing Rounds']=p
# Ricochet: a round bouncing off a plate
p=Pic(); p.add(rect(1,18.4,22,4,.8),'steel',bev=1.7); p.add(poly((1.6,2.6),(4,1.6),(12.6,18),(11,18)),'fire',flat=2); p.add(poly((11.4,18.2),(13,18.4),(17.4,10.4),(15.4,9.2)),'fire',flat=3); p.put(ROUND,18.2,6.6,k=.74,a=30); p.add(star(11.8,17.6,4.4,1.8,6),'fire',flat=4); P['Ricochet']=p
# Incendiary Rounds: a round alight
p=Pic(); p.put(FLAME,12,11.6,k=1.08); p.put(ROUND,12,15.6,k=.78,mat='steel'); P['Incendiary Rounds']=p
# Cryo Rounds: a round frozen in a snowflake
p=Pic(); p.put(SNOWFLAKE,12,12,k=1.06); p.put(ROUND,12,12.2,k=.76,mat='blue'); P['Cryo Rounds']=p
# Shock Rounds: a round with lightning arcing off both sides
p=Pic(); p.put(BOLT,5.4,12,k=.84,a=8); p.put(BOLT,18.6,12,k=.84,a=-172); p.put(ROUND,12,12,k=1.02,mat='ice'); P['Shock Rounds']=p
# Explosive Rounds: a round bursting as it lands
p=Pic(); p.put(BURST,13.4,13,k=1); p.put(ROUND,8.6,8.4,k=.84,a=135,mat='red'); P['Explosive Rounds']=p
# Phase Shift: a cyan ghost, half gone
p=Pic(); g=ell(12,9.6,7.6,7.8)|(rect(4.4,9.6,15.2,10)|circ(6.9,19.4,2.5)|circ(12,19.4,2.5)|circ(17.1,19.4,2.5)); p.add(g,'ice',bev=3,mid=2.4); p.add(ell(9,9.8,1.7,2.4)|ell(15,9.8,1.7,2.4),'coal',flat=0,sep=False)
d=((np.floor(X)+np.floor(Y))%2==0)&(X>14.6); p.cut(g&d); p.px('violet',3,(21,5),(22,10),(21,15),(23,18),(22,2)); P['Phase Shift']=p
# Grapple: a three-pronged hook on its rope
p=Pic(); p.add(path([(1.4,22.6),(3.4,18.6),(6.6,19.4),(8,15.4)],1.9),'wood',bev=.9,mid=2.6)
hk=line(12,19.6,12,5,2.6)|curve((12,8.4),(3,1),(2.6,12),2.8,1.3)|curve((12,8.4),(21,1),(21.4,12),2.8,1.3); p.add(shift(rot(hk,40),1.6,-.4),'steel',bev=1.4,mid=2.4); p.add(shift(rot(poly((9.8,7),(12,.4),(14.2,7)),40),1.6,-.4),'steel',bev=1.2,mid=3); p.add(circ(8.8,15.4,1.9),'gold',bev=1.2); P['Grapple']=p
# Maelstrom: shots caught in a violet whirl
p=Pic(); sp=path([(12+(1.4+a/76)*math.cos(math.radians(a)),12+(1.4+a/76)*math.sin(math.radians(a))) for a in range(0,660,14)],2); p.add(sp,'violet',bev=1.1,mid=2.3); p.add(sp|rot(sp,180),'violet',bev=1.1,mid=2.2)
for x,y in((4,5),(20,6),(5.4,19.4),(18.8,18.6)): p.add(circ(x,y,1.9),'gold',bev=1.4,mid=2.6)
p.add(circ(12,12,1.8),'violet',flat=4); P['Maelstrom']=p
# Bubble: a glassy dome with a slowed shot hanging in it
p=Pic(); p.add((ell(12,19,10.6,16))&(Y<19.4),'blue',bev=2,mid=1.2,amp=1.4); p.add((ell(12,19,10.6,16)&~ell(12,19.4,9.2,14.4))&(Y<19.4),'ice',bev=1,mid=2.6); p.add(arc(12,17.4,7.4,-160,-122,1.5),'ice',flat=4,sep=False); p.add(circ(13,13,2.3),'gold',bev=2,mid=2.4); p.add(rect(.8,19.2,22.4,2.6,.8),'steel',bev=1.2); P['Bubble']=p
# Swarm Rounds: a round striped and winged like a bee, two little ones splitting off
p=Pic(); p.add(ell(8.6,5.6,2.6,4.8,-32)|ell(13.8,5.4,2.6,4.8,14),'ice',bev=1.4,mid=2.9); p.add(poly((1.6,8.4),(13,8.4),(18,10),(21,13),(18,16),(13,17.6),(1.6,17.6)),'gold',bev=3,mid=2.3)
p.add(rect(5.4,8.4,2.4,9.2)|rect(10,8.4,2.4,9.2),'coal',flat=1,sep=False); p.add(rect(1.6,8.4,1.8,9.2),'steel',bev=1.2)
for y in(4.6,20.8): p.add(poly((17,y-1.5),(20.4,y-1.5),(23,y),(20.4,y+1.5),(17,y+1.5)),'gold',bev=1.2,mid=2.5); p.px('coal',1,(18,int(y-1)),(18,int(y)),(18,int(y+1)))
p.add(circ(17,12,.8),'coal',flat=0,sep=False); P['Swarm Rounds']=p
# Royal Jelly: a jar of golden jelly wearing a crown
p=Pic(); p.add(rect(4.6,8.4,14.8,13.4,3),'ice',bev=1.4,mid=2); p.add(rect(6.2,12,11.6,8.6,2),'gold',bev=3,mid=2.4); p.add(rect(5.6,6.6,12.8,2.8,.8),'wood',bev=1.2); p.put(CROWN,12,4.4,k=.5); p.px('ice',4,(6,11),(6,12)); P['Royal Jelly']=p
# Brood Mother: a cracking egg with a turret barrel poking out
p=Pic(); p.add(ell(12,14.6,8.2,7.6),'bone',bev=5); p.add(poly((2,1),(22,1),(22,12.4),(18,10.4),(15.4,13.4),(12.6,10.4),(9.8,13.4),(6.6,10.4),(2,12.8)),'coal',flat=0,sep=False); p.cut(poly((2,0),(22,0),(22,11.4),(18,9.4),(15.4,12.4),(12.6,9.4),(9.8,12.4),(6.6,9.4),(2,11.8)))
p.add(circ(11.4,8.6,4.2)&(Y<11.2),'steel',bev=2.4,mid=2.3); p.add(rot(rect(12,6.4,10,3.2,.6),-24,12,8),'steel',bev=1.5,mid=1.8); p.px('red',3,(10,8)); p.px('gold',3,(22,1),(23,3),(21,5)); P['Brood Mother']=p
# Executioner: a broad headsman's axe
p=Pic(); p.add(line(12,3,12,22.4,2.4),'wood',bev=1.2); p.add(poly((12.6,5),(17.6,5.4),(22.6,2.4),(23,10),(21.4,16),(17,12.6),(12.6,12)),'steel',bev=2.2,mid=2.4); p.add(flip(poly((12.6,5),(17.6,5.4),(22.6,2.4),(23,10),(21.4,16),(17,12.6),(12.6,12))),'steel',bev=2.2,mid=2); p.add(rect(9.8,4,4.4,9,.8),'red',bev=1.6); P['Executioner']=p
# Twin Fang: two fangs in a red gum, one drop each
p=Pic(); p.add(poly((5,6),(10.6,6),(9.8,12),(7.6,18.4),(5.4,12))|flip(poly((5,6),(10.6,6),(9.8,12),(7.6,18.4),(5.4,12))),'bone',bev=2,mid=2.6); p.add(rect(2.4,2.4,19.2,5.6,2.4),'red',bev=2.2); p.add(circ(7.6,20.8,1.4)|circ(16.4,20.8,1.4),'red',bev=1,mid=2.6); P['Twin Fang']=p
# Soul Harvest: a scythe with a freed soul rising by it
p=Pic(); p.put(SCYTHE,11.4,12.4,k=1.02); p.add(circ(5.4,6.6,3.6)|poly((1.8,7.6),(9,7.6),(7.6,12.6),(3,16.4)),'teal',bev=2.4,mid=2.7); p.px('coal',0,(4,6),(6,6)); P['Soul Harvest']=p
# Scholar: an open book under a star
p=Pic(); b=poly((12,10.4),(8,8.4),(2,9),(2,19.6),(8,19),(12,21)); p.add(shift(b|flip(b),0,.9),'blue',bev=1.2,mid=1.6); p.add(b,'bone',bev=1.6,mid=2.8); p.add(flip(b),'bone',bev=1.6,mid=2.4); p.px('wood',2,*[(x,y) for y in(12,14,16) for x in(4,5,6,7,8,15,16,17,18,19)]); p.put(STAR,12,4.8,k=.46); P['Scholar']=p
# Reroll Cache: a die between two turning arrows
p=Pic(); p.add(arc(12,12,8.6,-160,-20,2.4),'gold',bev=1.2); p.add(poly((17.4,10.4),(23,9),(21,3.6)),'gold',bev=1.4); p.add(arc(12,12,8.6,20,160,2.4),'gold',bev=1.2); p.add(poly((6.6,13.6),(1,15),(3,20.4)),'gold',bev=1.4); p.add(rect(7.6,7.6,8.8,8.8,1.4),'bone',bev=1.2,mid=2.8); p.px('red',2,(9,9),(14,9),(9,14),(14,14)); p.add(rect(11,11,2,2),'red',flat=2,sep=False); P['Reroll Cache']=p
# Fortune: a four-leaf clover
p=Pic(); leaf=scale(circ(7.6,9,4.7)|circ(16.4,9,4.7)|poly((3.6,11.3),(20.4,11.3),(12,20.8)),.56,12,20.8); p.add(curve((12,11),(13,18),(17.6,22.4),1.8),'green',flat=1)
for a in(0,90,180,270): p.add(shift(rot(shift(leaf,0,-9.6),a,12,11.2),0,-.6),'green',bev=2,mid=2.3)
p.spark('gold',20,3,2); P['Fortune']=p
# Milestone Compass: a brass compass
p=Pic(); p.add(circ(12,13,9.4),'gold',bev=1.8); p.add(circ(12,13,7.2),'bone',bev=1,mid=2.8); p.add(ring(12,2.6,1.7,1.2),'gold',bev=.8); p.add(poly((15.6,7.6),(13.4,14.2),(10.6,11.8)),'red',bev=1,mid=2.4,sep=False); p.add(poly((8.4,18.4),(13.4,14.2),(10.6,11.8)),'blue',bev=1,mid=2.2,sep=False); P['Milestone Compass']=p
# Architect: a blueprint with a set square on it
p=Pic(); p.add(rect(2,3,17,18,1),'blue',bev=1.2,mid=1.8); p.px('ice',3,*[(x,6) for x in range(5,14)],*[(x,13) for x in range(5,10)],*[(5,y) for y in range(6,17)],*[(x,17) for x in range(5,12)],*[(13,y) for y in range(6,10)]); p.add(poly((22,6),(22,22),(8,22))&~poly((19,13.4),(19,19),(14,19)),'gold',bev=1.4,mid=2.4); P['Architect']=p

"""The room cards (RoomCards.cs, and the vendors' in Hand.cs), then the shop's and the Medic's services (Game.ServiceNames)."""
from kit import *
from motifs import *
P={}
def vector(p,x,y,k=1):
    """the vector mark (VectorPickupLook.cs): a square tile with a plus, 8 cells wide times k"""
    p.add(rect(x-4*k,y-4*k,8*k,8*k),'ice',mid=3.4); p.ln('ice',4,(x-2.2*k,y),(x+2.2*k,y)); return p.ln('ice',4,(x,y-2.2*k),(x,y+2.2*k))
# Foundry: an anvil, a glowing ingot on it, sparks off it
p=Pic(); p.add(poly((8,16),(16,16),(16.6,18.6),(19.6,19.4),(19.6,22.4),(4.4,22.4),(4.4,19.4),(7.4,18.6)),'steel',mid=1.4)
p.add(poly((6.6,10.6),(22.6,10.6),(22.6,13.6),(16.4,15),(15.4,17.4),(8.6,17.4),(8,15.6),(4.4,14.4),(1,10.6)),'steel',mid=2)
p.add(poly((8.6,6.6),(17.4,6.6),(19,10.6),(7,10.6)),'fire',mid=3.6); p.ln('gold',4,(6.4,5.4),(4,2.6)); p.ln('gold',4,(12.6,4.4),(12.6,1)); p.ln('gold',4,(18.6,5.4),(21,2.6)); p.px('gold',4,(2,6),(22,6),(8,1),(17,1)); P['Foundry']=p
# Server Room: a rack of three units, each with its lights and slots
p=Pic(); p.add(rect(3,1.6,18,20.8,1.2),'coal',mid=1)
for i in range(3):
    y=3.6+i*5.8; p.add(rect(5,y,14,4.8,.5),'blue',mid=2); p.ln('blue',3,(7,y+1.6),(12,y+1.6)); p.ln('blue',3,(7,y+3.2),(12,y+3.2)); p.add(circ(16.2,y+2.4,1.1),'ice',flat=4,sep=False)
P['Server Room']=p
# Bunker: a dome with a lit slit, sandbags in front
p=Pic(); p.add((circ(12,13,9.6)&(Y<17))|rect(2.4,13,19.2,5),'steel',mid=1.6); p.add(rect(6,9,12,3.4,.6),'gold',flat=4)
for x in(1,8.6,16.2): p.add(rect(x,18.2,6.8,4.2,1.9),'wood',mid=2.2)
for x in(4.8,12.4): p.add(rect(x,14.4,6.8,4.2,1.9),'wood',mid=2.6)
P['Bunker']=p
# Infirmary: a medic's case, its cross
p=Pic(); p.add(rect(7.6,2.6,8.8,6,1.6)&~rect(9.6,4.6,4.8,6,.6),'steel',mid=1.6); p.add(rect(1.6,6.6,20.8,15,1.8),'bone',mid=1.6); p.add(rect(10,9,4,10.4)|rect(6.8,12.2,10.4,4),'green',mid=3.4); P['Infirmary']=p
# Mint: a coin struck with the vector mark, two more under it
p=Pic()
for y in(18.4,15.4): p.add(ell(12,y+1.4,9,3)|rect(3,y,18,1.4)|ell(12,y,9,3),'gold',mid=1.4)
p.add(circ(12,9.6,8.2),'gold',mid=2.2); vector(p,12,9.6); P['Mint']=p
# Academy: a mortarboard, its tassel hanging
p=Pic(); p.add(poly((6,10),(18,10),(18,17),(15,19.4),(9,19.4),(6,17)),'violet',mid=1.4); p.add(poly((12,3),(23,9.4),(12,15.8),(1,9.4)),'violet',mid=2.6)
p.add(circ(12,9.4,1.1),'gold',flat=4,sep=False); p.ln('gold',4,(12,9.4),(20.4,11)); p.ln('gold',4,(20.4,11),(20.4,16)); p.add(poly((19.4,16),(21.4,16),(22.4,21.4),(18.4,21.4)),'gold',mid=3); P['Academy']=p
# Treasury: a vault's round door, its wheel
p=Pic(); p.add(rect(1.4,1.4,21.2,21.2,1.6),'steel',mid=1); p.add(circ(12,12,8.8),'gold',mid=2); p.add(circ(12,12,6.6),'steel',mid=1.2)
wheel=rect(11.1,6.6,1.8,10.8,.6); p.add(wheel|rot(wheel,60)|rot(wheel,120)|circ(12,12,2.2),'gold',mid=3.6)
for q in((3.4,3.4),(20.6,3.4),(3.4,20.6),(20.6,20.6)): p.add(circ(*q,.7),'bone',flat=4,sep=False)
P['Treasury']=p
# Loot Room: a chest thrown open, light pouring out of it
p=Pic(); p.ln('gold',4,(7,6),(5,1.6)); p.ln('gold',4,(12,5),(12,.8)); p.ln('gold',4,(17,6),(19,1.6))
p.add(poly((2.6,8.4),(4.6,5.6),(19.4,5.6),(21.4,8.4),(21.4,12.4),(2.6,12.4)),'wood',mid=1); p.add(circ(7.6,11,2.5),'gold',mid=4); p.add(circ(16.4,11,2.5),'gold',mid=4); p.add(poly((9.6,6.6),(14.4,6.6),(16.4,9.2),(12,14.6),(7.6,9.2)),'ice',mid=3.6); p.ln('ice',4,(7.8,9.2),(16.2,9.2))
p.add(rect(1.8,12.4,20.4,9.8,1),'wood',mid=2); p.add(rect(1.8,12.4,20.4,2.4,.4),'gold',mid=2.6); p.add(rect(9.8,13.4,4.4,5.4,.8),'gold',mid=3.6); p.add(circ(12,15.8,.9),'coal',flat=0,sep=False); P['Loot Room']=p
# Mini-boss Room: a horned skull
p=Pic()
for f in(False,True):
    h=curve((7,8.4),(1,8),(2,1.6),4.4,.8); p.add(flip(h) if f else h,'bone',mid=1.6)
p.add(circ(12,11.4,7.4)|rect(8,15.4,8,6.4,1),'red',mid=2.4); p.add(poly((6.8,10),(11,11.6),(10.4,14),(7.4,13.6))|poly((17.2,10),(13,11.6),(13.6,14),(16.6,13.6)),'fire',flat=4); p.add(poly((12,14.6),(13,17),(11,17)),'coal',flat=0,sep=False)
for x in(10,12,14): p.ln('bone',3,(x,18.8),(x,21.4))
P['Mini-boss Room']=p
# Relic Room: a cut gem floating over its pedestal
p=Pic(); p.add(poly((7.4,17.6),(16.6,17.6),(18,22.6),(6,22.6)),'steel',mid=1.4); p.add(rect(4.6,15.4,14.8,2.8,.6),'steel',mid=2.4)
p.add(poly((8,1.6),(16,1.6),(20,6),(12,14),(4,6)),'ice',mid=2.6); p.ln('ice',4,(4.6,6),(19.4,6)); p.ln('ice',4,(9.4,6),(12,13)); p.ln('ice',4,(14.6,6),(12,13)); p.ln('ice',4,(9.4,6),(11,2)); p.ln('ice',4,(14.6,6),(13,2)); p.px('gold',4,(2,2),(21,11),(2,12),(22,1)); P['Relic Room']=p
# Shrine Room: a healing cross over a stepped plinth, its light
p=Pic(); p.add(rect(3,19.6,18,3,.5),'steel',mid=1.4); p.add(rect(6,16.4,12,3.4,.5),'steel',mid=2.2); p.add(rect(9.6,1.6,4.8,12.8,.6)|rect(5.6,5.6,12.8,4.8,.6),'green',mid=3.4)
for a,b in(((3.6,4),(1.4,2.4)),((20.4,4),(22.6,2.4)),((3.6,12),(1.4,13.6)),((20.4,12),(22.6,13.6))): p.ln('green',4,a,b)
P['Shrine Room']=p
# Shop: a stall, its striped awning over the counter
p=Pic(); p.add(rect(3.4,8,2,14)|rect(18.6,8,2,14),'wood',mid=1.4); p.add(poly((6.6,15),(7.6,11.4),(9.6,11.4),(10.6,15)),'ice',mid=3.4); p.add(circ(15,13.6,2),'red',mid=3.4); p.add(rect(2,15,20,7.4,.8),'wood',mid=2); p.add(rect(8.6,17.2,6.8,3.4,.6),'bone',flat=3,sep=False)
for i in range(5): p.add(poly((5+i*2.8,2),(7.8+i*2.8,2),(5.2+i*4.2,8.4),(1+i*4.2,8.4))|(circ(3.1+i*4.2,8.4,2.1)&(Y>8.2)),'gold',mid=3.4 if i%2==0 else 1)
P['Shop']=p
# Arms Dealer: a gun over an open crate
p=Pic(); p.add(poly((14.4,8),(17.2,8),(18.6,13.4),(15.4,13.4)),'coal',mid=1.6); p.add(poly((8.4,8),(11,8),(9.8,13.4),(6.8,13.4)),'wood',mid=1.6)
p.add(poly((1,4.6),(7,4.6),(7,8),(4.6,8.4),(1,10.4)),'wood',mid=1.6); p.add(rect(18.6,5,4.6,1.9,.3),'steel',mid=2.6); p.add(rect(6.4,3.8,12.8,4.8,.8),'steel',mid=2); p.add(rect(9,1.2,6,2,.9),'steel',mid=3)
p.add(rect(2.4,12.6,19.2,2.8,.5),'steel',mid=2.6); p.add(rect(3.2,15.4,17.6,7.2,.5),'wood',mid=1.8); p.ln('wood',3,(6.4,15.6),(6.4,22.4)); p.ln('wood',3,(17.6,15.6),(17.6,22.4)); p.ln('wood',3,(9,19),(15,19)); P['Arms Dealer']=p
# Medic: a capsule, half of it clear
p=Pic(); cap=rot(rect(1,7.4,22,9.2,4.6),-40); half=rot(rect(12,0,14,24),-40); p.add(cap,'pink',mid=3); p.add(cap&half,'bone',mid=.6); p.ln('bone',4,(14,6.4),(17,4)); p.px('pink',4,(3,5),(20,19),(5,3),(22,17)); P['Medic']=p
# Add stock: two cards fanned out, a plus on the front one
p=Pic(); p.add(rot(rect(3.6,3,11.6,16,1.2),-14,9.4,11),'gold',mid=1.2); p.add(rot(rect(9.4,4.6,12,16.6,1.2),9,15.4,13),'gold',mid=1.8); p.add(rot(rect(13.9,8.6,3,8.6)|rect(11.1,11.4,8.6,3),9,15.4,13),'green',mid=4); P['Add stock']=p
# Sell upgrade: a price tag with the vector mark hanging off a card
p=Pic(); p.add(rot(rect(2,2,12,16.6,1.2),-8,8,10),'gold',mid=1.2); p.add(star(6.8,7,3.4,1.5),'gold',mid=2.4)
p.add(rot(poly((5.4,13),(9.4,8),(23.2,8),(23.2,18),(9.4,18)),42,14.4,13),'gold',mid=3); p.add(circ(10,9.2,1.2),'coal',flat=0); vector(p,16.8,15.4,.62); P['Sell upgrade']=p
# Full heal: a heart with a plus on it
p=Pic(); p.put(HEART,12,12.4,k=1.1); p.add(rect(10.4,6.8,3.2,9.2)|rect(7.4,9.8,9.2,3.2),'bone',mid=4); P['Full heal']=p
# Revive token: a coin with a heart on it, winged, a halo over it
p=Pic(); p.put(WING,4.6,12,k=.46,mirror=True); p.put(WING,19.4,12,k=.46); p.add(ell(12,2.8,5,1.9)&~ell(12,2.8,3.4,.9),'gold',mid=4); p.add(circ(12,14,7.6),'gold',mid=1.8); p.put(HEART,12,14.4,k=.48); P['Revive token']=p
# Floor kit (retired): spikes up out of a tiled floor
p=Pic(); p.add(poly((5.4,11.6),(18.6,11.6),(23,22),(1,22)),'steel',mid=1.6); p.ln('steel',3,(3.4,16.4),(20.6,16.4)); p.ln('steel',3,(9.8,11.6),(8.4,22)); p.ln('steel',3,(14.2,11.6),(15.6,22))
for x,y in((8,13.4),(16,13.4),(12,18.4)): p.add(poly((x,y-10.6),(x+2.4,y),(x-2.4,y)),'red',mid=3)
P['Floor kit']=p
# Vector pack (retired): three vector tiles in a pile
p=Pic(); vector(p,6.6,17,1.15); vector(p,17.4,17,1.15); vector(p,12,7,1.15); P['Vector pack']=p

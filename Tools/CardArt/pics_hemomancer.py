"""The Hemomancer's card pictures: red blood against a second material (bone, gold, steel, ice, green), so no two read alike."""
from kit import *
from motifs import *
P={}
# ---- shapes this class uses more than once
def drop(x,y,k=1,a=0):
    m=circ(12,15,6.2)|poly((6.6,12),(12,2.2),(17.4,12))
    return shift(rot(scale(m,k),a),x-12,y-12)
def spike(x,y,a,l,w=2.4):
    """a thorn or needle: its foot at x,y, l long, pointing a degrees (0 right, 90 down)"""
    c,s=math.cos(math.radians(a)),math.sin(math.radians(a))
    return poly((x-s*w/2,y+c*w/2),(x+c*l,y+s*l),(x+s*w/2,y-c*w/2))
def crystal(p,x,y,k=1,a=0,mat='red'):
    """a long cut gem on a flat foot: a light face left, a dark one right, a glint down the edge between"""
    T=lambda m: shift(rot(scale(m,k),a),x-12,y-12)
    p.add(T(poly((11,1.5),(16.6,7.6),(16.2,22),(7.8,22),(7.4,7.6))),mat,flat=1)
    p.add(T(poly((11,1.5),(11.6,8.4),(11.4,22),(7.8,22),(7.4,7.6))),mat,flat=2,sep=False)
    p.add(T(poly((11,1.5),(11.6,8.4),(7.4,7.6))),mat,flat=4,sep=False); p.add(T(poly((7.4,7.6),(9,7.9),(9.2,22),(7.8,22))),mat,flat=3,sep=False)
def giftbox(p,y=9.6,h=11.6):
    """the gift: a red box with a gold ribbon down its front"""
    p.add(rect(4,y,16,h,.8),'red',bev=2.4,mid=2); p.add(rect(10.2,y,3.6,h),'gold',bev=1.2,mid=2.2,sep=False)
def bricks(p,y0,rows=4,h=3.6,x0=1,w=22):
    """the Blood Wall: courses of red brick"""
    for r in range(rows):
        xs=[x0]+[x for x in np.arange(x0+(3.7 if r%2 else 7.4),x0+w-1,7.4)]+[x0+w]
        for a,b in zip(xs,xs[1:]): p.add(rect(a+.1,y0+r*h,b-a-.2,h-.1,.5),'red',bev=1.3,mid=2.1)
def spray(x,y,ends,w=1.6,w1=3.4):
    """a jet from x,y splitting into round-ended fingers"""
    m=np.zeros((M,M),bool)
    for e in ends: m|=line(x,y,*e,w,w1)
    return m
HOOK=arc(9.6,12,3.4,0,180,2.6)|line(13,12.4,13,7,2.6)|poly((3.8,12.8),(5.8,6.6),(10,12))

# ---- first abilities
# Blood Shell: someone safe inside a big bubble of blood, a bullet flattened on it
p=Pic(); p.add(ring(11.4,12.4,9,2.6),'red',bev=1.5,mid=2.2); p.add(arc(11.4,12.4,6.8,-170,-130,1.3),'red',flat=4)
p.add(circ(11.4,9.4,2.6),'bone',bev=2,mid=2.6); p.add(poly((6.6,15),(8.6,12.4),(14.2,12.4),(16.2,15),(15,18.6),(7.8,18.6)),'steel',bev=1.6,mid=2.2)
p.add(poly((23.4,3),(20.8,.6),(17,4.4),(17.6,6.4),(19.6,7)),'gold',bev=1.4,mid=2.4); p.px('gold',4,(15,1),(23,8)); P['Blood Shell']=p
# Blood Wall: a wall of blood bricks topped with bone thorns
p=Pic(); t=np.zeros((M,M),bool)
for x in(3.6,9.2,14.8,20.4): t|=spike(x,9,-90,7.8,4.8)
p.add(t,'bone',bev=1.7,mid=2.4); bricks(p,7.6,4); P['Blood Wall']=p
# Exsanguinate: a big barbed hook on a rope of vein, a drop falling off its point
p=Pic(); p.add(curve((22.4,7),(21.4,-1.4),(15,5.6),3),'red',bev=1.5,mid=2.3)
p.add(line(14.2,7.4,14.2,14.6,3)|arc(8.8,14.6,5.4,0,170,3,2.8),'steel',bev=1.6,mid=2.4); p.add(poly((.8,15.8),(2.6,6.8),(10,13.6),(5.4,14.4)),'steel',bev=1.4,mid=2.6)
p.add(ring(14.2,7,2.7,1.9),'steel',bev=1,mid=2.2); p.add(drop(19.6,17,.54),'red',bev=2); P['Exsanguinate']=p
# Blood Gift: a wrapped present with a heart for its bow
p=Pic(); giftbox(p,11,11); p.add(rect(2.8,8.6,18.4,4,.8),'red',bev=1.6,mid=2.6); p.add(rect(10.2,8.6,3.6,4),'gold',bev=1,mid=2.7,sep=False)
p.add(shift(scale(ell(12,12,8,4.6,28),.62),-5.2,-6.6)|shift(scale(ell(12,12,8,4.6,-28),.62),5.2,-6.6),'gold',bev=1.8,mid=2.2); p.put(HEART,12,6.4,k=.44); P['Blood Gift']=p
# Blood Freeze: a drop of blood caught in a block of ice
p=Pic(); p.add(poly((12,1.4),(21.4,6),(21.4,17.6),(12,22.6),(2.6,17.6),(2.6,6)),'ice',flat=1); p.add(poly((12,1.4),(21.4,6),(12,10.6),(2.6,6)),'ice',flat=3,sep=False)
p.add(poly((2.6,6),(12,10.6),(12,22.6),(2.6,17.6)),'ice',flat=2,sep=False); p.add(drop(12,12.6,.62),'red',bev=3); p.add(line(2.6,6,12,10.6,.9)|line(21.4,6,12,10.6,.9),'ice',flat=4,sep=False)
p.add(drop(12,12.6,.62),'red',bev=3,sep=False); p.px('ice',4,(4,9),(4,10),(5,11),(18,17),(19,16)); P['Blood Freeze']=p
# Martyr: a heart run through with a sword, a halo over it
p=Pic(); p.add(line(21.6,6.4,17.4,9.2,2),'steel',bev=1); p.put(HEART,11.6,13.4,k=.86)
p.add(line(1.4,20,6,17,2.2,2.2)|poly((1,18.4),(0,22),(3.8,21.2)),'steel',bev=1,mid=2.4); p.add(line(17,6,20.4,11.4,2),'gold',bev=1); p.add(line(20.6,6.8,23,5.2,2.2),'wood',bev=1)
p.add(ell(10.6,3,6.6,2.3)&~ell(10.6,3,4.2,.9),'gold',bev=.9,mid=2.8); P['Martyr']=p
# Arterial Spray: someone holding out an opened wrist, a wide jet of blood blasting from it
p=Pic(); p.add(line(9,11.6,18.6,4.4,1.8,3.6)|line(9,11.6,20.4,11.8,1.8,4)|line(9,11.6,18.6,19,1.8,3.6),'red',bev=1.6,mid=2.3)
p.add(circ(4,6.8,2.9),'bone',bev=2,mid=2.6); p.add(poly((1,11.4),(2.4,10),(6.4,10),(7.4,11.6),(6.8,20.4),(1.2,20.4)),'steel',bev=1.8,mid=2.1); p.add(line(5,12,9.6,11.7,2.4),'bone',bev=1.2,mid=2.4)
p.px('red',3,(22,2),(23,2),(22,3),(21,21),(22,21),(22,22)); p.px('red',2,(21,8),(20,1),(23,15),(18,22),(14,4),(14,20)); P['Arterial Spray']=p
# Blood Debt: a contract sealed with a drop of blood
p=Pic(); p.add(poly((3.4,3.4),(18,1.4),(20.4,19),(5.8,21)),'bone',bev=1.6,mid=2.7); 
for i,l in enumerate((9.4,9.4,8,3.6)): p.add(shift(line(6.4,6.6,6.4+l,6.6-l*.137,1.1),i*.45,i*3.3),'coal',flat=2,sep=False)
p.add(circ(16.6,16.8,5.6)|circ(12.6,20,1.8)|circ(21.4,13.4,1.6)|circ(20.6,20.6,1.7),'red',bev=1.6,mid=1.9); p.add(drop(16.6,16.8,.42),'red',flat=4,sep=False); P['Blood Debt']=p
# Vein Rush: a runner of blood leaning into the dash, trailing streaks
RUNNER=circ(17.8,5,2.9)|poly((11.2,9.6),(15,7),(18.6,9.4),(14.4,15.8),(9.6,14.4))|path([(17,9.4),(19.4,12.6),(22.4,11.2)],2.3)|path([(12.6,9),(9,10),(7.6,12.8)],2.3)|path([(13,14.4),(17.4,16.4),(16.4,21.6)],2.8,2.4)|path([(10.8,14),(8.4,18),(3.6,19)],2.8,2.3)
p=Pic(); p.add(line(.6,4.6,11,4.6,1.4,2)|line(1.6,8.4,8,8.4,1.4,1.8)|line(.4,14,5.4,14,1.2,1.8),'bone',bev=1,mid=2); p.add(RUNNER,'red',bev=1.8,mid=2.4); p.px('bone',4,(18,4),(19,4)); P['Vein Rush']=p
# Blood Totem: a bone skull on a stake with a beating heart, veins reaching out of it
p=Pic(); p.add(curve((12,14),(5,9),(1.6,14.4),2,1.2)|curve((12,14),(19,9),(22.4,14.4),2,1.2)|curve((12,17),(6,16),(4,21.4),2,1.2)|curve((12,17),(18,16),(20,21.4),2,1.2),'red',bev=1.1,mid=1.9)
p.add(poly((9.4,10),(14.6,10),(14,18),(12,23),(10,18)),'wood',bev=1.8); p.put(SKULL,12,6.6,k=.58); p.put(HEART,12,14.8,k=.46); P['Blood Totem']=p
# Clot Crystals: a stand of three crystals of clot, a gold shot shattering on them
p=Pic(); crystal(p,6.4,14.6,.66,-28); crystal(p,18.4,14.8,.66,28); crystal(p,12.6,11.4,.9); p.add(rect(4.6,19,15.4,3.6,1.6),'coal',bev=1.6,mid=2.8); p.add(star(19.6,4.6,3.6,1.6,4),'gold',flat=3); p.px('gold',4,(19,4)); p.px('gold',2,(23,1),(22,8),(16,1)); P['Clot Crystals']=p
# Thorn Bloom: a blossom of blood throwing long needles all round
p=Pic(); t=np.zeros((M,M),bool)
for i in range(8): t|=spike(12,12,i*45+22.5,12.6,5.4)
p.add(t,'bone',bev=1.6,mid=2.4); t=np.zeros((M,M),bool)
for i in range(4): t|=circ(12+2.9*math.cos(math.radians(i*90-90)),12+2.9*math.sin(math.radians(i*90-90)),2.9)
p.add(t,'red',bev=2.2,mid=2.1); p.add(circ(12,12,1.6),'gold',flat=3); P['Thorn Bloom']=p

# ---- their upgrades
# Hardened Blood: the bubble plated in riveted steel, a heal glowing inside
p=Pic(); p.add(circ(12,12,8),'red',bev=5,mid=1.7); p.add(ring(12,12,9.4,3.2),'steel',bev=1.6,mid=2.2)
for i in range(6): a=math.radians(i*60-90); p.add(circ(12+9.4*math.cos(a),12+9.4*math.sin(a),1.9),'gold',bev=1.2,mid=2.4)
p.put(PLUS,12,12,k=.46); P['Hardened Blood']=p
# Blood Oath: a hand raised to swear over the blood wall, its palm cut
p=Pic(); p.add(line(8,9,7,3.8,2.7)|line(11,8,10.8,2,2.7)|line(14,8,14.6,2.4,2.7)|line(16.8,9.6,18.4,4.8,2.5)|line(8,14,3.4,10,2.8)|rect(6.8,7.6,11,9,2.4)|rect(8.4,14,8,6,.6),'skin',bev=1.7,mid=2.3)
p.add(line(9,9.4,14.8,13,1.4),'red',flat=2,sep=False); p.add(spike(3.4,17,-90,5.4,4)|spike(20.6,17,-90,5.4,4),'bone',bev=1.5,mid=2.4); bricks(p,16,2,3.6); P['Blood Oath']=p
# Deep Veins: three hooks let down on long veins, the middle one deepest
p=Pic()
for x,b in((7.2,9.2),(21,9.2),(11.7,18.4)): p.add(line(x+.9,2.4,x+.9,b-3,2),'red',bev=1.1,mid=2.4); p.add(shift(scale(HOOK,.86),x-12,b-12),'steel',bev=1.3,mid=2.5)
p.add(curve((1,4.2),(12,-.6),(23,4.2),3),'red',bev=1.6,mid=2.2); p.add(drop(19,19.2,.44),'red',bev=1.8); P['Deep Veins']=p
# Lifeblood: the same present flung open, a big healing heart leaping out
p=Pic(); p.add(poly((4,15),(.6,10.6),(4,8.8),(8,14))|poly((20,15),(23.4,10.6),(20,8.8),(16,14)),'gold',bev=1.4,mid=2.2); giftbox(p,14.6,8); p.put(HEART,12,8.4,k=.84); p.put(PLUS,12,8,k=.46); P['Lifeblood']=p
# Hungry Earth: the frozen ground closes its ice teeth on a boot
p=Pic(); p.put(BOOT,10.8,8.6,k=.84); p.add(spike(2.2,20,-82,14,5)|spike(21.6,20,-98,14,5)|spike(7,20,-88,5.6,5)|spike(12,20,-90,5,5)|spike(17,20,-92,5.6,5),'ice',bev=1.8,mid=2.3); p.add(rect(.8,18.6,22.4,4,1.6),'red',bev=1.6,mid=1.8); P['Hungry Earth']=p
# Saint's Blood: a drop with wings and a halo
p=Pic(); p.put(WING,18.2,12.6,k=.62); p.put(WING,5.8,12.6,k=.62,mirror=True); p.add(drop(12,13.6,.86),'red',bev=4); p.add(ell(12,2.9,5.6,2.2)&~ell(12,2.9,3.3,.8),'gold',bev=.9,mid=2.8); P["Saint's Blood"]=p
# High Pressure: a gauge deep in the red over a pipe, the jet blasting out of its nozzle
p=Pic(); p.add(spray(13,18.6,((21.6,15),(21.8,18.6),(21.6,22)),2.4,2.8)|poly((12,17),(20,15.4),(20,21.8),(12,20.4)),'red',bev=1.6,mid=2.4); p.add(rect(.8,16.6,11,4,.4),'steel',bev=1.6,mid=1.9); p.add(rect(10.8,15.2,2.8,6.8,.6),'steel',bev=1.2,mid=2.5); p.add(rect(7,14,4,3.4),'steel',bev=1.2,mid=1.6)
p.add(circ(9,8.5,7.5),'steel',bev=1.5); p.add(circ(9,8.5,5.7),'bone',bev=1,mid=2.8); p.add(arc(9,8.5,4.4,-70,40,2.4),'red',flat=2,sep=False); p.add(line(9,9,11.6,6.8,1.4),'coal',flat=0,sep=False); P['High Pressure']=p
# Usury: a stack of coins, a drop of blood stamped on the one on top
p=Pic()
for i,x in enumerate((3,4.6,3.4)): p.add(rect(x,19-i*3.5,16.4,3.4,1.3),'gold',bev=1.3,mid=2)
p.add(circ(12,7.4,6.6),'gold',bev=1.4,mid=2.4); p.add(circ(12,7.4,4.6),'gold',flat=1,sep=False); p.add(drop(12,7,.5),'red',bev=2.4,sep=False); P['Usury']=p
# Crimson Tide: the rush grown into a great red wave with foam of bone
p=Pic(); p.put(WAVE,12,12.4,mat='red'); p.add(curve((2.4,10),(8,1.6),(15.6,3.8),1.8)|curve((15.6,3.8),(20,5),(20.6,9.6),1.8),'bone',flat=3,sep=False); p.px('bone',4,(21,12),(19,14),(4,4),(1,7)); P['Crimson Tide']=p
# Thornwork: a green thorn vine leaping from point to point, a bloom of blood at its head
p=Pic(); v=curve((2.6,21),(5.4,1.6),(10,12.4),2.8)|curve((10,12.4),(14,22.4),(18,8),2.8); p.add(spike(4,15,195,4.6,3.6)|spike(6.4,8.6,-110,5.6,3.6)|spike(9.4,11,-25,5,3.6)|spike(13.6,17,95,5.4,3.6)|spike(16.4,13.6,15,5,3.6)|spike(3,19,20,5,3.4),'bone',bev=1.3,mid=2.4); p.add(v,'green',bev=1.4,mid=2.1)
t=np.zeros((M,M),bool)
for i in range(5): t|=circ(18+3*math.cos(math.radians(i*72-90)),5.8+3*math.sin(math.radians(i*72-90)),2.2)
p.add(t,'red',bev=1.8,mid=2.2); p.add(circ(18,5.8,1.4),'gold',flat=3); P['Thornwork']=p
# Bloodroot: a small totem on the ground, its roots running deep and wide below
p=Pic(); p.add(rect(1.6,11.4,20.8,2.6,1),'green',bev=1.2,mid=2)
p.add(curve((12,11),(12.8,17),(11.4,23),4.6,1.6)|curve((10.6,13),(7,18.4),(1.6,17.4),3.6,1.3)|curve((13.4,13),(17,18.4),(22.4,17.4),3.6,1.3)|curve((10.4,15),(9,20),(5.6,22.6),2.8,1.3)|curve((13.6,15),(15,20),(18.4,22.6),2.8,1.3),'red',bev=1.5,mid=2.3); p.put(SKULL,12,6.6,k=.62); P['Bloodroot']=p
# Hard Clot: one great crystal set in steel claws, a shot sparking off it
p=Pic(); crystal(p,12,11.2,1.08); p.add(poly((2.4,9.6),(6.2,12.6),(8.2,17.4),(15,17.4),(17.4,12.6),(21.2,9.6),(20,19),(16.6,22.8),(6.8,22.8),(3.4,19)),'steel',bev=1.9,mid=2.2); p.add(circ(11.7,20,1.8),'gold',bev=1.1,mid=2.8); p.add(star(18.6,4.6,4,1.5,4),'gold',flat=3); p.px('gold',4,(18,4)); P['Hard Clot']=p
# Bloodthirst: an open mouth with two long fangs, blood dripping off one
p=Pic(); p.add(ell(12,12,11,9.4),'red',bev=2.4,mid=2); p.add(ell(12,12.4,8,6.6),'coal',flat=0,sep=False); p.add(ell(12,18,5.4,3)&ell(12,12.4,8,6.6),'pink',flat=2,sep=False); p.add(ell(11,17.8,3,1.4),'pink',flat=3,sep=False)
p.add((rect(6,5,12,4)|poly((5,8),(9.8,7),(7.8,16))|poly((19,8),(14.2,7),(16.2,16)))&ell(12,12.4,8,6.6),'bone',bev=1.3,mid=2.8); p.px('red',3,(16,17)); p.px('red',2,(16,18),(15,18)); P['Bloodthirst']=p
# Crimson Whip: a long whip of blood on a gold and wood handle, chain links on its tip
p=Pic(); p.add(curve((8.6,15.6),(1,2.6),(11,3.4),3.4,3)|curve((11,3.4),(20.4,3),(18.8,11.4),3,2.2),'red',bev=1.6,mid=2.4); p.add(line(4,22,8.4,15.6,3.8),'wood',bev=1.6,mid=2.2); p.add(line(6.2,14.4,11,17.2,2.2)|circ(3.8,21.4,2.1),'gold',bev=1.2,mid=2.4)
p.add(ell(18.8,13.4,2.6,2.8)&~ell(18.8,13.4,.9,1.1),'steel',bev=1,mid=2.5); p.add(ell(18.8,20.4,2.6,2.8)&~ell(18.8,20.4,.9,1.1),'steel',bev=1,mid=2.5); p.add(rect(17.9,14.8,1.9,4.4,.8),'steel',bev=.9,mid=2.8); P['Crimson Whip']=p
# Deep Pool: a green hand going under in a wide pool of gore
p=Pic(); p.add(ell(12,17.4,11,5.2),'red',bev=1.6,mid=1.8); p.add(ell(12,17,7.6,3),'red',flat=1,sep=False); p.add(ell(12,17,7.6,3)&~ell(12,17.4,6.4,2.1),'red',flat=3,sep=False)
p.add(line(12,17,12,10,4)|line(10,9,7,5,2.2)|line(11,8,10,2.6,2.2)|line(13,8,14,2.6,2.2)|line(14,9,17.4,5.4,2.2)|circ(12,9.4,3.2),'green',bev=1.6,mid=2.2); p.add((ell(12,18.6,4.4,2))&(Y>17.4),'red',flat=2,sep=False); P['Deep Pool']=p
# Hungry Tendrils: blood tendrils with pink suckers curling up, the middle one a round toothed mouth
p=Pic(); a=path([(8.6,23.4),(4.6,20.4),(3.2,15.4),(4.4,9.6),(3.6,6.4),(1.9,7.4)],4.2,1.8); p.add(a|flip(a),'red',bev=1.8,mid=2)
t=circ(4.6,18,1)|circ(4.2,14.4,1)|circ(5,11,.9); p.add(t|flip(t),'pink',flat=3,sep=False); p.add(curve((12,23.8),(13,16),(12,9),5.4,5),'red',bev=2.2,mid=2.2)
p.add(circ(12,7,6),'red',bev=1.8,mid=2.5); p.add(circ(12,7,4.6),'bone',flat=3,sep=False); p.add(star(12,7,4.8,2.3,7),'coal',flat=0,sep=False); P['Hungry Tendrils']=p
# Generous Blood: a full transfusion dart with gold flights, a healing plus beside it
def dart(p,x=12,y=12,k=1,a=0):
    """a syringe dart, its needle down left"""
    T=lambda m: shift(rot(scale(m,k),a+45),x-12,y-12)
    p.add(T(rect(11.3,17,1.4,7)),'steel',flat=3); p.add(T(poly((8,-1.4),(16,-1.4),(13.6,5),(10.4,5))),'gold',bev=1.4,mid=2.4); p.add(T(rect(7.8,4,8.4,12.4,1)),'ice',bev=1.4,mid=2.6); p.add(T(rect(9.2,6,5.6,9.2,.6)),'red',bev=1.8,mid=2.3,sep=False); p.add(T(rect(9.4,15.8,5.2,2.4,.4)),'steel',bev=1,mid=2)
p=Pic(); dart(p,12.6,11.4,.98); p.put(PLUS,18,18,k=.48); P['Generous Blood']=p
# Rich Blood: the orb of blood ringed in gold, a crown on it
p=Pic(); r=ell(12,14.6,11.2,3.8,-14); g=r&~ell(12,14.6,8.8,1.9,-14)
p.add(g,'gold',bev=1,mid=1.6); p.put(ORB,12,14,k=.92,mat='red'); p.add(g&(Y>14.6+(X-12)*-.25),'gold',bev=1.1,mid=2.7); p.put(CROWN,12,4.4,k=.5); P['Rich Blood']=p
# Red Thread: a spool of blood-red thread and a needle
p=Pic(); p.add(rect(2,2,13,4,1.2)|rect(2,18.4,13,4,1.2),'wood',bev=1.6,mid=2.3); p.add(rect(3.6,5.6,9.8,13.2,1.4),'red',bev=3,mid=2.2)
for y in(8,10.8,13.6,16.4): p.add(line(3.8,y+.5,13.2,y-.5,.8),'red',flat=1,sep=False)
p.add(curve((13,16),(17,23.4),(18.4,14),1.5)|curve((18.4,14),(18.8,9.6),(20.6,8),1.5),'red',flat=3); p.add(line(20.6,4,20.6,21.4,2.4,.8),'steel',bev=1,mid=2.8); p.add(line(20.6,4.6,20.6,6.6,.8),'coal',flat=0,sep=False); P['Red Thread']=p
# Pacemaker: the heart on its chain, a gold beat running through it
p=Pic(); 
for i in range(3): p.add(ring(3.4+i*2.9,3.4+i*2.5,1.9,1.3),'steel',bev=.9,mid=2.5)
p.put(HEART,14,14.4,k=.98); p.add(path([(4,15),(9.4,15),(11.4,10.4),(14.4,19),(16.6,13.4),(18,15),(23.4,15)],1.7),'gold',flat=3); P['Pacemaker']=p
# Hemophilia: a ring of steel needles swirling round a drop that bursts
p=Pic()
for i in range(6):
    a=i*60+10; c=math.radians(a); d=math.radians(a+100); p.add(spike(12+9*math.cos(c)-4.4*math.cos(d),12+9*math.sin(c)-4.4*math.sin(d),a+100,9.4,3.8),'steel',bev=1.2,mid=2.6)
p.add(star(12,12,6.4,3.8,7),'red',bev=2.4,mid=2.2); p.add(circ(12,12,1.7),'red',flat=4,sep=False); P['Hemophilia']=p
# Event Horizon: a black hole swallowing a whirl of blood
p=Pic()
for i in range(2): p.add(path([(12+(6+t*4.8)*math.cos(math.radians(i*180-60+t*215)),12+(6+t*4.8)*math.sin(math.radians(i*180-60+t*215))) for t in np.linspace(0,1,24)],6,1.4),'red',bev=2,mid=2.2)
p.add(circ(12,12,5.6),'gold',flat=3); p.add(circ(12,12,4.4),'coal',flat=0,sep=False); p.px('bone',4,(20,3),(3,20)); P['Event Horizon']=p
# Puppeteer: a blood fist working a wooden cross, a green grunt dangling limp from its strings
p=Pic(); p.add(line(4,5,4.6,14,1.1)|line(20,5,19.4,14,1.1)|line(12,5,12,10,1.1),'red',flat=3)
p.add(path([(12,15),(7.6,16.4),(4.6,13.4)],2.4)|path([(12,15),(16.4,16.4),(19.4,13.4)],2.4)|line(10.8,18,9.4,22.4,2.6)|line(13.2,18,15,22.4,2.6)|rect(9.4,13.4,5.2,6.2,1.4),'green',bev=1.4,mid=1.9); p.add(circ(12,11.6,3),'green',bev=2.2,mid=2.4); p.px('coal',0,(11,11),(13,11),(11,12),(13,12))
p.add(line(2.6,4.4,21.4,4.4,2.6),'wood',bev=1.3,mid=2.3); p.add(rect(7.4,1,9.2,6.4,2),'red',bev=2,mid=2.3); p.add(line(9.7,3,9.7,6.8,.7)|line(12,3,12,6.8,.7)|line(14.3,3,14.3,6.8,.7),'red',flat=0,sep=False); P['Puppeteer']=p
# Blood Harvest: a sickle cutting gold corn whose grains are drops of blood
p=Pic(); p.add(curve((18.6,22.8),(18,14),(16.6,8),1.8),'gold',bev=1,mid=2.4); p.add(drop(16,4.6,.46,-6)|drop(12.6,11,.42,-48)|drop(20.4,9.8,.42,40),'red',bev=2,mid=2.4)
p.add(circ(8.8,12.6,8.4)&~circ(11.6,10.2,7),'steel',bev=1.6,mid=2.5); p.add(line(12,19.8,15.8,22.2,3),'wood',bev=1.3); P['Blood Harvest']=p
# Burst Vessels: a spear stuck in, blood bursting out round its head
p=Pic(); p.add(star(14,10,9.8,5.4,9,-70),'red',flat=1); p.add(star(14,10,8,4.6,9,-70),'red',flat=2,sep=False); p.add(star(14,10,5.8,3.4,9,-70),'red',flat=3,sep=False)
p.add(line(1.6,22.4,11,13,2.4),'wood',bev=1.2,mid=2.3); p.add(poly((22.8,1.2),(18.8,10),(12.8,14),(10,11.2),(14,5.2)),'steel',bev=1.8,mid=2.5); p.add(line(12.6,11.4,19.6,4.4,.8),'steel',flat=1,sep=False); p.add(line(8.4,12,12,15.6,2.4),'gold',bev=1,mid=2.4); p.px('red',3,(3,8),(6,3),(23,13),(20,20)); P['Burst Vessels']=p

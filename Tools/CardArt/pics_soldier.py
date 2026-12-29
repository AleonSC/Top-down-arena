from kit import *
from motifs import *
P={}
class T:
    """shapes drawn round 0,0, then turned a degrees clockwise, k times the size, with their middle at x,y (nothing is cut off by the turn)"""
    def __init__(s,x=12,y=12,a=0,k=1): s.x,s.y,s.k=x,y,k; s.c,s.s=math.cos(math.radians(a)),math.sin(math.radians(a)); s.a=a
    def at(s,u,v): return (s.x+s.k*(u*s.c-v*s.s),s.y+s.k*(u*s.s+v*s.c))
    def poly(s,*p): return poly(*[s.at(*q) for q in p])
    def rect(s,u,v,w,h): return s.poly((u,v),(u+w,v),(u+w,v+h),(u,v+h))
    def line(s,u0,v0,u1,v1,w=2,w1=None): return line(*s.at(u0,v0),*s.at(u1,v1),w*s.k,None if w1 is None else w1*s.k)
    def circ(s,u,v,r): return circ(*s.at(u,v),r*s.k)
    def ell(s,u,v,rx,ry,a=0): return ell(*s.at(u,v),rx*s.k,ry*s.k,a+s.a)
def sprite(p,x,y,rows,key):
    """pixels typed out: rows of letters, key = letter -> (material, shade)"""
    for j,r in enumerate(rows.split()):
        for i,c in enumerate(r):
            if c!='.': p.px(*key[c],(x+i,y+j))
    return p
def figure(p,x,y,mat='green'):
    """a small soldier in a helmet, 8 x 11, his top left at x,y"""
    return sprite(p,x,y,'..DCBA.. .DCCBBA. .AAAAAA. ..TSSs.. ..SSss.. .CCBBBA. CDCBBBAB S.CBBA.s ..CBBA.. ..CA.BA. ..BA.BA.',dict(A=(mat,1),B=(mat,2),C=(mat,3),D=(mat,4),S=('skin',2),s=('skin',1),T=('skin',3)))
# Shockwave: a white flash, its thick ring of force flinging enemy bullets off
p=Pic(); p.add(ring(11.5,12.5,8.9,3.2),'blue',mid=2.4); p.add(star(11.5,12.5,6.6,2.6,4)|star(11.5,12.5,5,2.6,4,-45),'ice',flat=2); p.add(star(11.5,12.5,5.6,1.9,4)|star(11.5,12.5,3.8,2,4,-45),'ice',flat=4,sep=False)
for x,y,r in((20.6,3.2,2),(21.6,21.4,1.4),(2.2,3,1.4)): p.add(circ(x,y,r),'red',mid=2.6)
P['Shockwave']=p
# Overdrive: a red bolt in a gauge's arc
p=Pic(); p.add(arc(12,12.5,9.2,-215,35,2.2),'steel',mid=1.6); p.add(poly((14.6,2.2),(6.6,13.4),(11.4,13.4),(9,21.8),(18,9.8),(12.8,9.8)),'red',mid=2.4); p.px('red',4,(13,4),(12,5),(12,6)); P['Overdrive']=p
# Blink: the runner whole on the right, breaking into squares behind
p=Pic(); body=circ(15.4,4.8,2.9)|poly((11.4,9),(13,7.8),(18.4,7.8),(19.6,9.4),(18.6,15.4),(12.6,15.4))|line(18.4,9.6,21.6,12.4,2.4)|line(12.4,9.4,9.6,13,2.4)|line(16.8,15,20,21.4,2.8)|line(14,15,11.6,18.4,2.8)|line(11.6,18.4,8.8,20.8,2.4); p.add(body,'violet',mid=2.4)
for x,y,w,i in((6,5,2,3),(3,3,1,2),(7,9,2,2),(4,8,2,3),(1,10,1,2),(5,13,2,2),(2,14,2,3),(5,17,2,3),(3,20,1,2),(0,6,1,1),(8,2,1,3),(0,17,1,1)): p.px('violet',i,*[(x+a,y+b) for a in range(w) for b in range(w)])
p.px('ice',4,(16,4)); P['Blink']=p
# Starburst: a ring of heavy lilac shots flying out of a white core
p=Pic(); shot=circ(12,3.4,2.1)|poly((9.9,3.6),(14.1,3.6),(12,9.2))
for a in range(0,360,45): p.add(rot(shot,a),'violet',mid=2.7 if a%90 else 2.2)
p.add(circ(12,12,2.5),'violet',flat=3); p.add(circ(12,12,1.4),'violet',flat=4,sep=False); P['Starburst']=p
# Turret: a gold twin-barrelled gun on a tripod, firing to the right
p=Pic(); p.add(line(7,13,2.4,21.2,2.6)|line(7,13,11.6,21.2,2.6)|line(7,13,7,20,2.4),'steel',mid=1.6)
for y in(4,8.6): p.add(rect(9,y,11,3,.4),'steel',mid=2.5); p.add(rect(17,y-.5,2.6,4,.4),'steel',mid=1.4)
p.add(rect(1.6,2.4,10.8,11.4,2.6),'gold',mid=2.2); p.px('gold',0,*[(x,y) for x in(4,6,8) for y in(6,7,8,9)])
for y in(5,9): p.px('fire',4,(20,y),(20,y+1),(21,y)); p.px('fire',3,(21,y+1),(22,y),(20,y-1),(21,y-1)); p.px('fire',2,(23,y),(22,y+1),(20,y+2))
P['Turret']=p
# Barrier: the soldier in a blue bubble, enemy bullets bouncing off
p=Pic(); p.add(circ(11.4,12.6,9.8),'blue',flat=0); p.add(ring(11.4,12.6,9.6,1.9),'ice',mid=2.2)
p.add(rect(8.4,16,2.6,4.6,.6)|rect(11.8,16,2.6,4.6,.6),'green',mid=1.6); p.add(rect(6.2,11.4,10.4,2.4,1.1)|rect(8,10.8,6.8,6.4,1.2),'green',mid=2.2); p.add(circ(11.4,8.6,2.4),'skin',mid=2.4); p.add(circ(11.4,8.2,3.2)&(Y<8.4)|rect(7.6,7.6,7.6,1.2,.5),'green',mid=2.8)
p.ln('ice',4,(4.4,11),(5.4,8.4)); p.ln('ice',4,(5.4,8.4),(7,6.6)); p.add(circ(20.8,3.2,1.9),'red',mid=2.6); p.add(circ(22.4,18.6,1.3),'red',mid=2.6); P['Barrier']=p
# Roar: a lion roaring at you, waves of sound to both sides
def lion(p,x=12,y=11,k=1):
    t=T(x,y,0,k)
    p.add(star(x,y,9.6*k,7.2*k,11),'wood',mid=1.7); p.add(t.circ(-5,-6,2.2)|t.circ(5,-6,2.2),'gold',mid=1.4)
    p.add(t.ell(0,-1,6,6)|t.ell(0,5,4.6,4),'gold',mid=2.4); p.add(t.ell(0,4.4,3.3,3.6),'red',flat=0); p.add(t.ell(0,6.2,2,1.4),'red',flat=2,sep=False)
    p.add(t.poly((-3,-1),(3,-1),(3.6,2),(0,2.8),(-3.6,2)),'bone',mid=2.4,sep=False); p.add(t.poly((-1.8,-2),(1.8,-2),(0,.4)),'coal',flat=0,sep=False)
    return p
p=lion(Pic(),12,11.4,1); p.px('coal',0,(8,8),(9,9),(15,8),(14,9)); p.px('red',3,(8,9),(15,9)); p.px('bone',4,(10,14),(13,14),(10,15),(13,15))
p.add(arc(12,12,10.2,-28,28,1.7)|arc(12,12,10.2,152,208,1.7),'fire',flat=2); P['Roar']=p
# Bulldoze: a fist charging
p=Pic(); p.add(rect(3.4,8,3,8,.8),'steel',mid=1.8); p.add(rect(6,7.4,9,10,2.6),'skin'); 
for i in range(4): p.add(rect(12.6,5.6+i*3.1,6.4-(.8 if i in(0,3) else 0),3,1.4),'skin',mid=2.3)
p.add(rect(8.4,10.4,6,3,1.4),'skin',mid=2.4); p.px('ice',3,*[(0+i,6) for i in range(4)],*[(0+i,18) for i in range(5)],(21,4),(22,3),(22,12),(23,12),(21,20),(22,21)); P['Bulldoze']=p
# Mend Pulse: a green cross sending out a ring
p=Pic(); 
for a in(45,135,225,315): p.add(arc(12,12,10.2,a-33,a+33,1.9),'green',mid=1.9)
p.add(rect(9.4,4.6,5.2,14.8,1)|rect(4.6,9.4,14.8,5.2,1),'green',mid=2.6); p.add(rect(11.2,7,1.6,10)|rect(7,11.2,10,1.6),'green',flat=4,sep=False); P['Mend Pulse']=p
# Adrenaline Shot: a syringe of orange fluid
def syringe(p,x=12,y=12,a=45,k=1,fl='fire',plunge=0):
    t=T(x,y,a,k); u=plunge
    p.add(t.line(0,7,0,14,1.3),'steel',mid=3); p.add(t.rect(-2.2,5.6,4.4,2.6),'steel',mid=1.8)
    p.add(t.rect(-1.2,-11.4+u,2.4,8),'steel',mid=2); p.add(t.rect(-4,-13+u,8,2.6),'steel',mid=2.6)
    p.add(t.rect(-3.9,-5.6,7.8,11.6),'ice',mid=2.8); p.add(t.rect(-2.7,-3+u,5.4,8-u),fl,mid=2.2,sep=False)
    p.add(t.rect(-5.6,-6.8,11.2,2.2),'steel',mid=2.2); return p
p=syringe(Pic(),12.4,11.6,k=.94); P['Adrenaline Shot']=p
# Deployable Medkit: a white case with a red cross, two green orbs beside it
p=Pic(); p.add(rect(7,2.6,10,6,2)&~rect(9,4.8,6,4),'steel',mid=1.8); p.add(rect(2,6,20,14,2.4),'bone',mid=2.7)
p.add(rect(2,11.6,2.4,3)|rect(19.6,11.6,2.4,3),'steel',mid=1.6); p.add(rect(10,8,4,10)|rect(7,11,10,4),'red',mid=2.3); P['Deployable Medkit']=p
# Poison Dart: a feathered dart, venom dripping from its needle
def dart(p,x=12,y=12,a=45,k=1,mat='pink'):
    t=T(x,y,a,k)
    p.add(t.poly((0,-5),(-4,-8),(-4,-13),(0,-9.6),(4,-13),(4,-8)),mat,mid=2.4); p.add(t.line(0,-10,0,-2,1.1),'steel',flat=1,sep=False)
    p.add(t.line(0,5,0,13,1.4),'steel',mid=3); p.add(t.poly((-3.2,-4.4),(3.2,-4.4),(2.8,3),(1,6.4),(-1,6.4),(-2.8,3)),'green',mid=2.3); return p
p=dart(Pic(),12.4,11.4,k=.94); p.add(circ(4,20.2,1.9)|poly((2.4,19.6),(4,16.4),(5.6,19.6)),'green',mid=2.6); P['Poison Dart']=p
# Airstrike: a jet from above, a bomb falling from each wing
def bomb(p,x,y,a=0,k=1,mat='red'):
    t=T(x,y,a,k); p.add(t.poly((-4,-8),(-1.4,-6.6),(1.4,-6.6),(4,-8),(4,-4.6),(1.6,-2),(-1.6,-2),(-4,-4.6)),'steel',mid=2.2)
    p.add(t.ell(0,1,3.7,5)|t.poly((-3,3),(3,3),(0,7.6)),mat,mid=2.4); return p
def jet(p,x,y,a,k=1):
    t=T(x,y,a,k)
    p.add(t.poly((0,-13.4),(2,-9),(2.8,-4),(13.4,3.4),(13.4,6.6),(2.8,4.4),(2.4,8),(6.4,11),(6.4,13),(0,11.6),(-6.4,13),(-6.4,11),(-2.4,8),(-2.8,4.4),(-13.4,6.6),(-13.4,3.4),(-2.8,-4),(-2,-9)),'steel',mid=2.3)
    p.add(t.ell(0,-5.4,1.6,3.2),'ice',mid=2.6); return p
p=Pic(); jet(p,12,10,0,.76); p.px('fire',3,(11,19),(12,19),(11,20),(12,20)); p.px('fire',2,(11,21),(12,21),(11,22),(12,22)); bomb(p,4,18.8,0,.62); bomb(p,20,18.8,0,.62); P['Airstrike']=p
# Claymore: the curved green plate on its legs, its red light on
def clay(p):
    p.add(line(6.4,14,3.4,21.4,2.2)|line(6.4,14,9.4,21.4,2.2)|line(17.6,14,14.6,21.4,2.2)|line(17.6,14,20.6,21.4,2.2),'steel',mid=1.7)
    p.add(poly((1.6,6),(7,4.8),(17,4.8),(22.4,6),(22,16.6),(16.6,15.4),(7.4,15.4),(2,16.6)),'green',mid=1.6); return p
p=clay(Pic()); p.px('green',0,*[(x,y) for y in(8,9) for x in(5,6,8,9,11,12,14,15,17,18)],*[(x,y) for y in(11,12) for x in(6,7,8,10,11,13,14,15,16)]); p.add(circ(12,3.2,2),'red',mid=2.8); P['Claymore']=p
# Deployable Cover: a ribbed steel wall with a hazard band, two bullets stopped on it
def wall(p,x,y,w,h):
    p.add(rect(x,y,w,h,.8),'steel',mid=2.2); b=rect(x+.9,y+h-6,w-1.8,3.4); p.add(b,'gold',flat=2)
    p.add(b&(((X-x)+(Y-y))%5<2.2),'coal',flat=0,sep=False); return p
p=Pic(); p.add(poly((1,22),(3,17),(6,17),(6.6,22))|poly((17.4,22),(18,17),(21,17),(23,22)),'steel',mid=1.4); wall(p,2,5,20,14)
p.add(rect(1.4,3.4,21.2,2.8,.8),'steel',mid=1.6); p.px('steel',0,*[(x,y) for x in(8,15) for y in range(7,12)]); p.px('red',3,(5,9),(18,8),(19,8)); p.px('red',4,(4,9)); p.px('fire',4,(12,8)); P['Deployable Cover']=p
# Decoy Dummy: a grinning blow-up soldier, a red cross on his chest
def dummy(p,x=0,y=0,k=1):
    t=T(12+x,12+y,0,k)
    p.add(t.ell(0,9.2,7,1.8),'bone',mid=1.4); p.add(t.ell(-8,1.4,2.6,3.8,35)|t.ell(8,1.4,2.6,3.8,-35),'bone',mid=2.2)
    p.add(t.ell(0,3.6,6.6,5.8),'bone',mid=2.5); p.add(t.circ(0,-5.4,4.9),'bone',flat=3)
    p.add((t.ell(0,-7,6.2,4.4)&(Y<12+y-6.6*k))|t.rect(-7,-7.6,14,1.8),'green',mid=1.8); return p
p=dummy(Pic()); p.add(rect(11,12.6,2,6)|rect(9,14.6,6,2),'red',flat=2); p.px('coal',0,(9,7),(14,7),(9,8),(14,8),(9,10),(14,10),(10,11),(11,11),(12,11),(13,11)); P['Decoy Dummy']=p
# Tactical Vest: an olive vest, a red grenade clipped in the middle, a pouch on each side
p=Pic(); p.add(poly((4,2),(9,2),(10,6.4),(14,6.4),(15,2),(20,2),(21.4,8.6),(19.6,11),(20,22),(4,22),(4.4,11),(2.6,8.6)),'green',mid=1.9)
p.add(rect(5,14.6,4.6,6,.6)|rect(14.4,14.6,4.6,6,.6),'wood',mid=2.3); p.add(rect(5,14.6,4.6,1.9)|rect(14.4,14.6,4.6,1.9),'wood',flat=3,sep=False)
p.add(ell(12,13,2.7,3.4),'red',mid=2.3); p.add(rect(11,8,2,2),'steel',flat=3); p.px('gold',3,(13,8),(14,8),(14,9)); P['Tactical Vest']=p
# Bastion: a bigger bubble round a stone tower
p=Pic(); p.add(circ(12,12,10.6),'blue',flat=0)
p.add(rect(7.4,9,9.2,12,.2),'steel',mid=2.1); p.add(rect(6,6.4,12,4.4),'steel',mid=2.4); p.add(rect(6,4,3,3)|rect(10.5,4,3,3)|rect(15,4,3,3),'steel',mid=2.8,sep=False)
p.add(rect(10,15,4,6.6,0)|circ(12,15,2),'coal',flat=0); p.add(ring(12,12,10.3,2),'ice',mid=2.3); p.px('ice',4,(5,6),(4,7),(4,8)); P['Bastion']=p
# Bellow: the roaring lion on a shield
p=Pic(); p.put(SHIELD,mat='red'); t=T(12,10.6)
p.add(star(12,10.6,6.8,5,10),'wood',mid=2.4); p.add(t.ell(0,-.6,4,4.2)|t.ell(0,3,3.2,3.4),'gold',mid=2.6,sep=False); p.add(t.ell(0,3.6,2,2.2),'red',flat=0,sep=False); p.px('coal',0,(9,9),(10,9),(13,9),(14,9),(11,11),(12,11)); p.px('bone',4,(10,13),(13,13)); p.px('red',2,(11,15),(12,15)); P['Bellow']=p
# Juggernaut: a steel gauntlet with a gold cuff, the hit bursting off its knuckles
p=Pic()
for i,(r,q) in enumerate(((9.6,6),(7.6,4.8),(5.6,3.6))): p.add(star(14.4,12,r,q,9,0),'fire',flat=i+1,sep=i==0)
p.put(FIST,8.8,12.4,k=.94,mat=dict(skin='steel',steel='gold')); P['Juggernaut']=p
# Reinforced Plating: two riveted plates, one behind the other
p=Pic(); wall(p,7.6,2,15,13); p.add(rect(1.4,7.6,16,14.4,.8),'steel',mid=2.5); b=rect(2.6,13.2,13.6,4.4); p.add(b,'gold',flat=2); p.add(b&((X+Y)%5.6<2.6),'coal',flat=0,sep=False)
p.px('steel',0,(3,9),(15,9),(3,20),(15,20)); p.px('steel',4,(9,3),(20,3)); P['Reinforced Plating']=p
# Deployable Turret (an ability with no card): the heavy turret you climb into, twin barrels through its blast shield, on its opened crate, firing
p=Pic(); p.add(poly((2,18.4),(16,18.4),(17.6,22.8),(.6,22.8)),'wood',mid=2.2); p.add(rect(3.4,20,11,1),'wood',flat=0,sep=False)
p.add(poly((5.6,14),(11.4,14),(13,18.6),(4,18.6)),'steel',mid=1.5); p.add(rect(.8,8.6,7,6.4,1.6),'steel',mid=1.9)
for y in(6.8,11.8): p.add(rect(11,y,7,3.2,.4),'steel',mid=2.5); p.add(rect(17,y-.6,2.4,4.4,.4),'steel',mid=1.4)
p.add(poly((7.4,2.6),(11.4,1.4),(13.4,4),(13.4,15),(11.4,17.4),(7.4,16.4)),'gold',mid=2.3); p.add(rect(8.8,4.4,3,1.8),'coal',flat=0,sep=False)
for y in(8.4,13.4): p.add(poly((20,y-1.6),(23.6,y),(20,y+1.6),(20.8,y)),'fire',flat=4)
P['Deployable Turret']=p
# Overclocked Barrels: the turret's twin barrels glowing red hot
p=Pic(); t=T(6,17.6,-42)
for v in(-4.6,.8):
    p.add(t.rect(2,v,15.4,4),'fire',flat=1); p.add(t.rect(7,v+.2,10.4,3.6),'fire',flat=2,sep=False); p.add(t.rect(11,v+.6,6.4,2.8),'fire',flat=3,sep=False); p.add(t.rect(14.6,v+1,2.8,2),'fire',flat=4,sep=False)
p.add(circ(6.4,17,5.8),'gold',mid=2.2); p.add(circ(6.4,17,2.2),'steel',mid=1.6); P['Overclocked Barrels']=p
# Double-Ply: the dummy close up, taped where he was shot, a bullet bouncing off
p=dummy(Pic(),-1.6,3.6,1.24); p.px('coal',0,*[(x,y) for x in(6,13) for y in(8,9)],(6,12),(13,12),*[(x,13) for x in range(7,13)])
p.add(line(7.4,16,13.4,21,2.4)|line(13.4,16,7.4,21,2.4),'gold',mid=2.8); p.add(circ(21,8.4,1.9),'red',mid=2.6); p.px('fire',3,(20,12),(22,13),(20,5),(23,4)); P['Double-Ply']=p
# Greater Mending: a big green heart, a white cross on it, pulses to both sides
p=Pic(); p.put(HEART,12,12.4,k=.9,mat='green'); p.add(rect(11,8,2,8)|rect(8,11,8,2),'bone',flat=4); p.add(arc(12,12,10.6,-34,34,1.7)|arc(12,12,10.6,146,214,1.7),'green',mid=2.8); P['Greater Mending']=p
# Long Dose: the syringe laid over a clock
p=Pic(); p.put(CLOCK,9.6,9.6,k=.88); syringe(p,14.2,14.4,k=.8); P['Long Dose']=p
# Virulence: a spiked green germ, the dart stuck in it
p=Pic(); g=circ(10.2,13.6,5.8)
for a in range(0,360,45): g=g|T(10.2,13.6,a).line(0,-5,0,-8.2,1.6)|T(10.2,13.6,a).circ(0,-8,1.3)
p.add(g,'green',mid=2.2); p.add(circ(8,11.8,1.5)|circ(12.2,16.2,1.6)|circ(7.6,16.6,1),'green',flat=0,sep=False); dart(p,17,6.8,45,.62); P['Virulence']=p
# Bigger Boom: the jet's bomb over a blast that fills the floor
p=Pic(); p.add(star(12,17,12.4,7.6,9)&(Y<22.4)&(Y>5),'fire',flat=1); p.add(star(12,18,9.4,5.8,9)&(Y<22.4),'fire',flat=2,sep=False); p.add(star(12,19,6.8,4,9)&(Y<22.4),'fire',flat=3,sep=False)
bomb(p,12,8,14,1); P['Bigger Boom']=p
# Shaped Charge: the claymore from the side, its blast going out in one cone
p=Pic(); p.add(poly((6,9.6),(17,1),(18,5),(23.4,4.6),(20.4,9),(23.6,12),(20.4,15),(23.4,19.4),(18,19),(17,23),(6,14.4)),'fire',flat=1); p.add(poly((6,10.4),(16,5),(17,8.4),(21,8.8),(18.4,12),(21,15.2),(17,15.6),(16,19),(6,13.6)),'fire',flat=2,sep=False); p.add(poly((6,11),(14,9),(17,12),(14,15),(6,13)),'fire',flat=4,sep=False)
p.add(line(4,15,1.6,21.4,2.2)|line(5,15,8.4,21.4,2.2),'steel',mid=1.8); p.add(poly((1.6,3),(6,3),(8,7.4),(8,14.6),(6,19),(1.6,19),(3.4,14.6),(3.4,7.4)),'green',mid=1.8); P['Shaped Charge']=p
# Field Surgeon: the medkit sprung open, health orbs flying out
p=Pic(); p.add(poly((2.6,14),(4.6,8),(19.4,8),(21.4,14)),'steel',mid=1.4); p.add(rect(2,13.4,20,8.8,1.6),'bone',mid=2.7); p.add(rect(10.7,14.4,2.6,7)|rect(8.5,16.6,7,2.6),'red',flat=2)
for x,y in((4,6),(12,4),(20,6)): p.add(circ(x,y,3.4),'green',mid=2.2); p.px('green',4,(x-2,y-1),(x-1,y-2))
p.add(circ(12,11,2.4),'green',mid=2.8); P['Field Surgeon']=p
# Quartermaster: a supply crate marked with a green cross
p=Pic(); p.add(rect(2,4,20,17,.6),'wood',mid=1.6); p.add(rect(2,4,20,3,.4)|rect(2,18,20,3,.4),'wood',mid=2.5); p.add(rect(2,4,3,17,.4)|rect(19,4,3,17,.4),'wood',mid=2.5)
p.add(circ(12,12.5,5.6),'bone',mid=2.9); p.add(rect(10.6,8.6,2.8,8)|rect(8,11.1,8,2.8),'green',mid=2.2); p.px('steel',4,(3,5),(20,5),(3,19),(20,19)); P['Quartermaster']=p
# Point Blank: a scattergun going off, the blast right at its muzzle
p=Pic()
for i,(r,q) in enumerate(((8.4,5),(6.4,3.8),(4.4,2.6))): p.add(star(15.6,9.4,r,q,9,0),'fire',flat=i+1,sep=i==0)
p.add(poly((1,10.6),(4,8),(6,8),(6,12.6),(4.8,13.6),(4,18.4),(1,18.4)),'wood',mid=2.2); p.add(arc(7.2,13.4,2.3,0,180,1.3),'steel',mid=1.8); p.add(rect(4.6,6.6,5,6.8,.6),'steel',mid=1.8)
p.add(poly((9,7),(13,6.6),(15.6,5),(15.6,13.4),(13,12),(9,11.8)),'steel',mid=2.6); p.add(rect(9.4,10.8,4.4,3.4,.8),'wood',mid=2.6); P['Point Blank']=p
# Wide Burst: a flak shell gone off in the air, splinters flying wide to both sides
p=Pic(); fl=lambda k:[(12+x*k,12+y*k) for x,y in((-10,0),(-5.6,-2.4),(-6.6,-6.6),(-2.8,-4.6),(0,-8),(2.8,-4.6),(6.6,-6.6),(5.6,-2.4),(10,0),(5.6,2.4),(6.6,6.6),(2.8,4.6),(0,8),(-2.8,4.6),(-6.6,6.6),(-5.6,2.4))]
for a in(-37,37,143,217): u=T(12,12,a); p.add(u.poly((8.6,-1.2),(10.6,-2.6),(14,0),(10.6,2.2),(8.6,1.2)),'steel',mid=2.8)
for i,k in enumerate((1,.78,.52)): p.add(poly(*fl(k)),'fire',flat=i+1,sep=i==0)
p.add(circ(12,12,1.9),'fire',flat=4,sep=False); P['Wide Burst']=p
# Crowd Control: a fat rubber ball bouncing its way across, three hops
p=Pic(); hop=[(1+k*.5,17.6-9.6*abs(math.sin((k*.5)/6.2*math.pi))) for k in range(0,32)]
[p.ln('gold',3,a,b) for a,b in zip(hop,hop[1:])]; p.add(rect(1,20,22,2.2,.6),'steel',mid=2.2)
for x in(7.2,13.4): p.add(poly((x-2.4,20),(x-1.4,17.6),(x,19),(x+1.4,17.6),(x+2.4,20)),'fire',mid=2.8)
p.add(circ(17.4,7.4,5.2),'fire',mid=2.6); p.add(circ(15.6,5.6,1.5),'fire',flat=4,sep=False); P['Crowd Control']=p
# Undertow Pump: a violet whirl dragging a health orb into its middle
p=Pic()
for s in(-20,160): p.add(path([(12+(10.4-6.2*q)*math.cos(math.radians(s+q*270)),12+(10.4-6.2*q)*math.sin(math.radians(s+q*270))) for q in np.linspace(0,1,30)],1.6,3.6),'violet',mid=2.4)
p.add(circ(12,12,3.8),'green',mid=2.1); p.add(rect(11,9.8,2,4.4)|rect(9.8,11,4.4,2),'green',flat=4,sep=False); P['Undertow Pump']=p
# Hot Lead: the revolver, its barrel glowing from the last shot
p=Pic(); p.add(poly((2,10.6),(7.4,10.6),(7,15.6),(5.2,21.6),(.6,20.8),(1.8,15)),'wood',mid=2); p.add(arc(9.4,14,2.6,-10,190,1.4),'steel',mid=1.6)
p.add(rect(2,6.4,11,6.6,1),'steel',mid=2); p.add(poly((.8,7.4),(1.4,3),(4,3.4),(4.2,7.4)),'steel',mid=2.4); p.add(rect(10.6,9.4,7.4,2.6,.5),'steel',mid=1.6)
p.add(rect(10.6,5,12.4,4.8,.4),'fire',flat=1); p.add(rect(14,5,9,4.8),'fire',flat=2,sep=False); p.add(rect(18,5,5,4.8),'fire',flat=3,sep=False); p.add(rect(12,5,11,1),'fire',flat=4,sep=False); p.px('fire',3,(12,5),(13,5),(14,5))
p.add(rect(5,5.4,6.4,9,1.4),'steel',mid=2.7); p.add(rect(7,7,1,5.6)|rect(9,7,1,5.6),'steel',flat=0,sep=False); P['Hot Lead']=p
# Steady Draw: the bow fully drawn, its arrow glowing green
p=Pic(); t=T(12,12,-45); bow=path([t.at(*q) for q in((-.6,-11),(1.6,-9.4),(3.6,-6),(4.4,-2),(4.4,2),(3.6,6),(1.6,9.4),(-.6,11))],2.3)
p.add(t.line(-.6,-11,-7,0,1)|t.line(-.6,11,-7,0,1),'bone',flat=3); p.add(bow,'wood',mid=2.4); p.add(t.line(-8,0,10,0,1.7),'gold',mid=2.4); p.add(t.poly((8.4,-2.8),(14.4,0),(8.4,2.8)),'green',mid=3); p.add(t.poly((-10.6,-2.4),(-6.6,-2),(-5.4,0),(-6.6,2),(-10.6,2.4),(-9,0)),'green',mid=2.4); P['Steady Draw']=p
# Kill Zone: two tracers meeting in a red zone
p=Pic(); p.add(circ(12,12,10),'red',flat=0); p.add(ring(12,12,9.8,2.2),'red',mid=2.3)
for s in(1,-1):
    a=line(12-9.6*s,21.6,12+6.6*s,5.4,1.2,3); p.add(a,'gold',mid=2.6); p.add(circ(12+6.4*s,5.6,1.9),'gold',flat=4,sep=False)
p.add(star(12,12,5,1.8,4),'fire',flat=4); P['Kill Zone']=p
# Supercharge: the railgun's rails charged white-blue, the beam leaving them
p=Pic(); p.add(rect(8,9,11,5),'ice',flat=2); p.add(rect(8,10,12,3),'ice',flat=4,sep=False)
p.add(poly((1,8.6),(4.6,7.4),(4.6,14),(3.4,14.6),(3,17.6),(1,17.6)),'wood',mid=2.2); p.add(poly((5,15),(9,15),(8,21.6),(4,21.6)),'wood',mid=2); p.add(rect(3.6,6.4,6,10,.8),'steel',mid=2)
p.add(rect(8.6,5.6,9.4,3.6,.5)|rect(8.6,13.8,9.4,3.6,.5),'steel',mid=2.5); p.add(rect(5,9,3,5),'ice',flat=3); s=star(18.4,11.5,5.6,2.4,4); p.add(s,'ice',flat=3,sep=False); p.add(star(18.4,11.5,4,1.8,4)|rect(10,10,9,3),'ice',flat=4,sep=False)
p.px('ice',3,(9,4),(10,3),(11,2),(12,2),(12,3),(13,4),(14,3),(15,2),(16,1),(11,19),(12,20),(13,21),(14,20),(14,19),(15,20),(16,21),(17,22)); P['Supercharge']=p
# Redline: a rev counter, its needle in the red
p=Pic(); p.add(circ(12,12,10.8),'steel',mid=2.2); p.add(circ(12,12,8.6),'coal',flat=0); p.add(arc(12,12.4,6.6,-215,-150,2.8),'green',flat=2,sep=False); p.add(arc(12,12.4,6.6,-138,-78,2.8),'gold',flat=2,sep=False); p.add(arc(12,12.4,6.6,-66,35,2.8),'red',flat=2,sep=False)
p.add(line(9.6,15,17.8,7.4,3,1.4),'bone',flat=4); p.add(circ(11.6,13,2.4),'steel',mid=2.4); P['Redline']=p
# Quick Loader: two shotgun shells rushing in
p=Pic()
for x,y in((9,3.4),(5,13.4)):
    p.add(rect(x+3,y,11,7,.8),'red',mid=2.3); p.add(rect(x+11.4,y+1,1.6,5),'red',flat=1,sep=False); p.add(rect(x,y-.4,4,7.8,.6),'gold',mid=2.4)
p.px('ice',3,*[(x,5) for x in range(2,7)],*[(x,8) for x in range(4,7)],*[(x,15) for x in range(0,3)],*[(x,18) for x in range(1,3)]); P['Quick Loader']=p
# Heavy Drum: the grenade drum, all its chambers loaded
p=Pic(); p.add(circ(14,10,8.6)|circ(10,14,8.6)|poly((3.9,7.9),(7.9,3.9),(20.1,16.1),(16.1,20.1)),'steel',mid=1.6); p.add(circ(10,14,8.8),'steel',mid=2.4)
for a in range(-90,270,60): t=T(10,14,a); p.add(t.circ(5.6,0,2.4),'green',mid=2.5)
p.add(circ(10,14,1.6),'gold',mid=2.6); P['Heavy Drum']=p
# Gun Kata: two rifles crossed, a bullet swatted off them
def rifle(p,mir):
    t=T(12,14,-45); q=lambda m:flip(m) if mir else m
    p.add(q(t.poly((-11.6,-1.6),(-5,-1.8),(-5,1.8),(-11.6,3.6))),'wood',mid=2.2); p.add(q(t.line(4,0,13,0,2)),'steel',mid=2.6); p.add(q(t.poly((-2,1),(1,1),(2.4,6),(-.8,6))),'gold',mid=2.2)
    p.add(q(t.rect(-5.6,-2.2,8,4.4)),'steel',mid=2.1); p.add(q(t.rect(2,-1.9,5.4,3.8)),'wood',mid=2.6)
p=Pic(); rifle(p,True); rifle(p,False); p.add(circ(12,4.6,2.6),'red',mid=2.6); p.px('fire',3,(12,0),(11,0),(8,2),(7,1),(15,2),(16,1)); P['Gun Kata']=p

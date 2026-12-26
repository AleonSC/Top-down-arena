"""The Ninja's cards: jade is chakra and healing, violet shadow, red lacquer and paper seals."""
from kit import *
from motifs import *
P={}
# ---- parts of this file, round (12,12) like motifs.py's
def _r4(k,s=0): return [rot(k,a) for a in range(s,360,90)]
def _ninja(hood='violet',band='red',mid=1.7):
    """a hooded head: eyes in a slit of skin, a forehead plate on a headband"""
    return [m(circ(12,11,8.4)|poly((4,12),(20,12),(18.4,18),(14,21),(10,21),(5.6,18)),hood,True,bev=4,mid=mid),
     m(rect(5.4,10.6,13.2,4.4,1.6),'skin',bev=1.2,mid=2.6),m(rect(7,11.8,2.6,2)|rect(14.4,11.8,2.6,2),'coal',flat=0,sep=False),
     m(poly((3.6,6.8),(20.4,6.8),(20.8,10),(3.2,10)),band,bev=1.4,mid=2.2),m(rect(8,6,8,4.2,.8),'steel',bev=1.2,mid=2.7)]
NINJA=_ninja()
_b=_r4(poly((12,.2),(15.8,6.6),(15,12),(9,12),(9.8,6.4)))  # straight blades: hooked ones read as another sign
FUMA=[m(_b[0]|_b[1]|_b[2]|_b[3],'steel',True,bev=2.2,mid=2.4),m(ring(12,12,2.9,2.2),'red',bev=1.2,mid=2.4),m(circ(12,12,1.6),'coal',flat=0,sep=False)]

def _smoke(p,mat,*cs,mid=2.7,bev=2.6):
    k=circ(*cs[0])
    for c in cs[1:]: k=k|circ(*c)
    return p.add(k,mat,bev=bev,mid=mid)
def _plus(p,x,y,r=3,mat='green'): return p.add(rect(x-1,y-r,2,2*r)|rect(x-r,y-1,2*r,2),mat,bev=.9,mid=2.8)
def _glyph(p,x,y,rows,mat='red',i=2): return p.px(mat,i,*[(x+a,y+b) for b,r in enumerate(rows) for a,c in enumerate(r) if c=='#'])

# Shadow Clone: the ninja in front of two shadow clones, shoulder to shoulder
def _man(p,x,y,suit,mid=2,clone=False):
    p.add(poly((x-3.6,y+15),(x-3.6,y+9.4),(x-2,y+7),(x+2,y+7),(x+3.6,y+9.4),(x+3.6,y+15)),suit,bev=2.2,mid=mid); p.add(rect(x-3.6,y,7.2,8,2.8),suit,bev=2.6,mid=mid)
    if clone: p.add(rect(x-3,y+3,6,3),suit,flat=0,sep=False); p.add(rect(x-3.6,y+1,7.2,2),suit,flat=4,sep=False); p.px('pink',3,(int(x)-2,int(y)+4),(int(x)+1,int(y)+4)); return p.add(rect(x-3.6,y+11,7.2,1.6),suit,flat=4,sep=False)
    p.add(rect(x-3,y+3,6,3),'skin',flat=3,sep=False); p.px('coal',0,(int(x)-2,int(y)+4),(int(x)+1,int(y)+4)); p.add(rect(x-3.6,y+1,7.2,2),'red',flat=2,sep=False); return p.add(rect(x-3.6,y+11,7.2,1.6),'red',flat=2,sep=False)
p=Pic(); _man(p,4,2,'violet',1.9,True); _man(p,20,2,'violet',1.9,True); _man(p,12,7,'coal',2.6); P['Shadow Clone']=p
# Smoke Bomb: the round bomb with its teal cap, smoke rolling out under it
p=Pic(); p.add(circ(12,11.8,7),'coal',bev=5,mid=2.5,amp=2); p.add(rect(8.8,2.8,6.4,3.4,1),'teal',bev=1.4); p.add(rect(5.4,10.4,13.2,2.2)&circ(12,11.8,7),'teal',flat=2,sep=False)
p.add(curve((12,3),(12.6,.8),(16.4,1.6),1.3),'wood',bev=.8); p.px('fire',4,(17,1)); p.px('fire',3,(18,1),(17,0),(17,2)); p.px('coal',4,(8,7),(9,7),(8,8))
_smoke(p,'steel',(3.8,18.4,3.2),(8.6,19.6,2.8),(13,20.2,2.4),(17.4,19.4,3),(20.6,17.6,2.8)); P['Smoke Bomb']=p
# Ceremonial Armor: a red lacquered samurai helmet with gold horns, laced in blue
p=Pic(); p.add(poly((3.4,11.6),(20.6,11.6),(22.8,19.4),(17.6,21),(16.4,14),(7.6,14),(6.4,21),(1.2,19.4)),'red',bev=1.8,mid=1.6)
p.add(line(3.4,15.4,6.6,16.2,1.4)|line(20.6,15.4,17.4,16.2,1.4),'blue',flat=2,sep=False)
p.add(circ(12,12,7.8)&(Y<12),'red',bev=4,mid=2.2); p.add(rect(3,11,18,2.4,1.1),'gold',bev=1.2)
p.add(poly((8,13.4),(16,13.4),(15.4,19.4),(12,22),(8.6,19.4)),'coal',bev=1.6,mid=1.4); p.add(rect(9,14.6,2,1.6)|rect(13,14.6,2,1.6),'gold',flat=4,sep=False)
hn=curve((11,10),(3.6,10),(3.6,1.4),2.4,.9); p.add(hn|flip(hn),'gold',bev=1.3,mid=2.7); p.add(circ(12,9.6,2),'gold',bev=1.6,mid=2.8); P['Ceremonial Armor']=p
# Healing Dash: two bare jade footprints on the run, crosses of healing beside them
def _foot(p,x,y,mir=1):
    p.add(ell(x,y+.6,3.3,3,0)|ell(x+.5*mir,y+5.4,2.3,2.5)|poly((x-2.4,y+1),(x+2.6,y+1),(x+2.4,y+5.4),(x-1.6,y+5.4)),'green',bev=2,mid=2.2)
    X0=int(round(x)); Y0=int(round(y)); return p.px('green',3,(X0+3*mir-(mir<0),Y0-5),(X0+2*mir-(mir<0),Y0-5),(X0+3*mir-(mir<0),Y0-4),(X0+2*mir-(mir<0),Y0-4),(X0+0*mir-(mir<0),Y0-5),(X0+0*mir-(mir<0),Y0-4),(X0-2*mir-(mir<0),Y0-4),(X0-2*mir-(mir<0),Y0-3),(X0-4*mir-(mir<0),Y0-3),(X0-4*mir-(mir<0),Y0-2))
p=Pic(); _foot(p,7,14.4,1); _foot(p,17,7.4,-1); _plus(p,5,5,3,'teal'); _plus(p,18,19,3,'teal'); P['Healing Dash']=p
# Substitution: the log left behind in a puff of smoke
def _log(p,x=12,top=4.4,b=21,w=11):
    p.add(rect(x-w/2,top,w,b-top,1),'wood',bev=4.4,mid=1.8); p.add(ell(x,top,w/2,2.7),'wood',bev=.9,mid=3.2); p.add(ell(x,top,w/2-1.8,1.4),'wood',flat=1,sep=False); p.add(ell(x,top,w/2-3,.8),'wood',flat=3,sep=False)
    p.px('wood',0,*[(int(x)-3,int(top)+k) for k in(5,6,7,8)],*[(int(x)+2,int(top)+k) for k in(8,9,10,11)]); return p
p=Pic(); p.add(line(16,12.6,20.8,8.6,3,2.4),'wood',bev=1.4,mid=2.4); _log(p); _smoke(p,'steel',(3.4,18.2,3),(7.6,19.8,2.8),(12,20.6,2.2),(16.4,19.8,2.8),(20.6,18.4,2.8)); p.px('steel',3,(2,12),(21,3),(4,5)); P['Substitution']=p
# Spirit Ward: a paper talisman planted under its teal dome
p=Pic(); d=(circ(12,13.4,11)&(Y<19.6)); p.add(d,'teal',flat=0); p.add(ring(12,13.4,10.2,2)&(Y<19.6),'teal',bev=1,mid=2.7,sep=False); p.add(rect(.6,18.8,22.8,2.8,1.2),'teal',bev=1.2,mid=2)
p.add(rect(8,5.4,8,14.4,.4),'bone',bev=1.2,mid=2.8); p.add(rect(8,5,8,2),'red',flat=2,sep=False); _glyph(p,10,9,['.##.','####','.##.','####','.##.','#..#','#..#']); P['Spirit Ward']=p
# Shadow Step: a dagger lunging out of violet smoke
p=Pic()
for x,y,r in((3.6,13.6,2.6),(10.4,20.6,2.6),(5,19.4,3.6)): p.add(circ(x,y,r),'violet',bev=2.4,mid=1.7)
p.add(poly((8,13.4),(17.4,4),(21.8,2),(19.8,6.4),(10.4,15.8)),'steel',bev=1.7,mid=2.4); p.add(line(9.8,14,16.6,7.2,.7),'steel',flat=1,sep=False); p.add(line(5.4,11.4,12.4,18.4,2.2),'gold',bev=1.1); p.add(line(4.8,19,8,15.8,2.4),'coal',bev=1.2,mid=2.6); p.px('violet',3,(2,9),(14,21),(16,19),(1,18)); P['Shadow Step']=p
# Vanish: the hooded head coming apart into squares
p=Pic(); p.put(NINJA,10.6,12.4,1)
for x,y,w,h in((14,2,4,4),(16,7,4,2),(17,4,5,9),(15,10,2,2),(15,14,6,3),(13,17,3,2),(16,17,4,5),(13,20,3,2)): p.cut(rect(x,y,w,h))
for x,y,w,i in((16,3,2,3),(19,2,2,2),(18,7,3,2),(22,6,1,3),(18,12,2,3),(21,11,2,1),(17,15,2,2),(20,16,3,1),(16,19,2,2),(20,21,1,2),(22,1,1,1),(13,1,1,3)): p.px('violet',i,*[(x+a,y+b) for a in range(w) for b in range(w)])
P['Vanish']=p
# Blade Fan: three kunai spread like a fan
def _kun(p,x,y,k,a,wrap='red',vein=True):
    for q,t,o in(m(rect(10.7,13,2.6,5.4),wrap,bev=1.2,mid=2.2),m(ring(12,20,2.2,1.7),'steel',bev=.8,mid=2.2),m(poly((12,.6),(15.8,9),(13,14),(11,14),(8.2,9)),'steel',bev=2.2,mid=2.5),m(line(12,5,12,13,.8),'steel',flat=1,sep=False)):
        if 'flat' in o and not vein: continue
        o=dict(o); o.pop('main',0); o['bev']=max(.8,o['bev']*k); p.add(shift(rot(scale(q,k),a),x-12,y-12),t,**o)
    return p
p=Pic()
for a,k in((-44,.86),(44,.86),(0,1)): r=7 if a else 9.6; _kun(p,12+r*math.sin(math.radians(a)),21.6-r*math.cos(math.radians(a)),k,a,vein=a==0)
P['Blade Fan']=p
# Bamboo Grove: three cut stalks bursting out of the ground
def _stalk(p,x,top,lean,w=4.6,b=20.6,mir=False,gap=5):
    f=(lambda q:flip(q)) if mir else (lambda q:q); x=24-x if mir else x
    p.add(f(poly((x-w/2,b),(x-w/2+lean,top+3.4),(x+w/2+lean,top),(x+w/2,b))),'green',bev=2,mid=2.1)
    for y in np.arange(top+7,b-1.4,gap): c=x+lean*(b-y)/(b-top); p.add(f(line(c-w/2,y,c+w/2,y,1.1)),'green',flat=0,sep=False)
    return p.add(f(poly((x-w/2+lean,top+3.4),(x+w/2+lean,top),(x+w/2+lean,top+2.4),(x-w/2+lean,top+5.6))),'bone',flat=3,sep=False)
p=Pic(); _stalk(p,6.6,7.4,-3); _stalk(p,17.4,8.6,-3,mir=True); _stalk(p,12,1,0,5.4)
p.add(poly((1.6,22.4),(4,18.4),(7.6,20.2),(10,18),(13.4,20.2),(16.4,18.2),(19.4,20),(22.4,22.4)),'wood',bev=1.6,mid=1.8); P['Bamboo Grove']=p
# Chakra Reserves: a jade flame of chakra rising through its ring
p=Pic(); p.add(arc(12,16.6,10.2,-180,0,2,ry=4),'gold',bev=1,mid=1.5); p.put(FLAME,12,10.6,.94,mat='teal'); p.add(arc(12,16.6,10.2,0,180,2.4,ry=4),'gold',bev=1,mid=2.6); p.px('teal',3,(3,8),(20,6),(4,4)); P['Chakra Reserves']=p
# Senbon Seekers: three poison-tipped needles flying out together
p=Pic()
for x,y in((7.8,8),(16,16.2),(12.4,11.6)):
    k=1 if x==12.4 else .8; p.put([m(line(12,3,12,22,1.8,3.2),'steel',bev=1.3,mid=2.6),m(line(12,.6,12,8,1.2,2.6),'green',bev=1.2,mid=2.7,sep=False),m(rect(9.8,17.4,4.4,2,.6),'red',bev=.9)],x,y,k,45)
P['Senbon Seekers']=p
# ---- upgrades of the abilities
# Mirror Image: a hand mirror with the ninja's face in it
p=Pic(); p.add(line(12,18,12,22.4,3),'wood',bev=1.3); p.add(ell(12,10,9.4,9.4),'gold',bev=1.6,mid=2.2); p.add(circ(12,10,7.4),'ice',bev=1.2,mid=1.6)
p.put(_ninja('violet','red',2),12,10.4,.6); p.px('ice',4,(6,7),(7,6),(8,5)); P['Mirror Image']=p
# Thick Smoke: a cloud of smoke swallowing its own bomb
p=Pic(); _smoke(p,'steel',(4.8,15.4,4.2),(6.6,8.6,4.8),(12.8,5.8,4.9),(18,9.4,4.6),(19.2,16,4.2),(12,14,6),(8.4,18.4,3.6),(15.6,18.6,3.6),bev=4.4,mid=2.5)
p.add(arc(6.4,9.6,2.6,100,250,1.2)|arc(17.6,10.4,2.6,-70,60,1.2)|arc(12.6,6.8,2.8,200,330,1.2),'steel',flat=1,sep=False)
p.add(circ(12,14.6,4.8),'coal',bev=3.4,mid=2.4,amp=2); p.add(rect(10,8.2,4,2.6,.6),'teal',bev=1); p.add(rect(7.4,14,9.2,1.7)&circ(12,14.6,4.8),'teal',flat=2,sep=False); _smoke(p,'steel',(7.4,20.4,2.6),(11,20.8,2.2),(15.6,20.4,2.8),mid=2.8); P['Thick Smoke']=p
# Hidden Needles: a big drop of poison run through by two crossed needles
p=Pic(); nd=line(3,21,20.6,3.4,3,1.2); p.add(flip(nd),'steel',bev=1.1,mid=2.5); p.add(nd,'steel',bev=1.1,mid=2.7); p.put(DROP,12,12.4,.72,mat='green'); p.px('green',4,(10,13),(10,14),(11,12)); P['Hidden Needles']=p
# Tempered Steel: the samurai helmet from the side, in steel still glowing from the forge
p=Pic(); p.add(poly((6,11.6),(15,11.6),(13.4,18),(11,21.4),(1,21.4),(2.6,17)),'steel',bev=1.8,mid=1.7); p.add(poly((2.2,17.6),(13.6,17.6),(11,21.6),(1,21.6)),'fire',flat=2,sep=False); p.add(poly((1.4,19.8),(12.6,19.8),(11,21.6),(1,21.6)),'fire',flat=3,sep=False); p.add(line(4,14.4,14.4,14.4,1),'steel',flat=0,sep=False)
p.add((circ(12.4,11.6,8.2)&(Y<12)),'steel',bev=5,mid=2.5); p.add(curve((9,4.6),(7.6,8),(8,11.6),1)|curve((13.4,3.6),(13.6,8),(13.2,11.6),1),'steel',flat=1,sep=False)
p.add(poly((5,10.6),(20,10.6),(23,13.8),(17,13.4),(5,13.2)),'gold',bev=1.3); p.add(curve((18,10.4),(22,8),(20.6,1),2.8,.9),'fire',bev=1.4,mid=2.8); p.add(poly((14.6,14.4),(19.6,14.4),(19,18.6),(16,20.4),(14,17.6)),'coal',bev=1.6,mid=1.8); p.px('fire',4,(17,15),(18,15)); p.px('fire',3,(16,22),(20,21),(22,18),(2,14)); P['Tempered Steel']=p
# Rhizome: a shoot above the ground, its thick roots spreading under it
p=Pic()
for q in(curve((12,14),(5,13),(2,20.6),3,1.4),curve((12,14),(19,13),(22,20.6),3,1.4),curve((12,14),(9.6,18),(8.4,22.6),2.8,1.4),curve((12,14),(14.6,18),(15.6,22.6),2.8,1.4)): p.add(q,'wood',bev=1.2,mid=2.5)
p.add(poly((8,14.6),(8.6,7),(12,.8),(15.4,7),(16,14.6)),'green',bev=2.6,mid=2.2); p.add(poly((8,14.6),(8.2,10),(13.4,14.6))|poly((16,14.6),(15.6,8.4),(11.4,14.6)),'green',bev=1.4,mid=1.5); p.add(rect(1.4,12.8,5.4,1.8,.6)|rect(17.2,12.8,5.4,1.8,.6),'wood',bev=1,mid=1.4); P['Rhizome']=p
# Morning Dew: one big bare jade footprint with dew gathered on it
p=Pic(); p.add(ell(9,12,5,4.6)|ell(10,19,3.6,3.6)|poly((5,13),(13.4,13),(13.4,19),(6.8,19)),'green',bev=3,mid=2.1)
for x,y,w,h in((12,3,4,4),(8.6,3,2.4,3),(5.4,4.4,2,2.6),(2.6,6.6,2,2)): p.add(rect(x,y,w,h,.7),'green',bev=1.2,mid=2.7)
p.put(DROP,18,15.6,.66,mat='ice'); p.put(DROP,8.4,11.6,.32,mat='ice'); p.px('ice',4,(16,16),(16,17)); P['Morning Dew']=p
# Body Double: the log dressed up as a ninja, behind a shield
p=Pic(); p.add(rect(2.8,4,12.4,17.4,1),'wood',bev=4.4,mid=1.9); p.add(ell(9,4.2,6.2,2.7),'wood',bev=.9,mid=3.2); p.add(ell(9,4.2,4,1.3),'wood',flat=1,sep=False)
p.add(poly((14,8),(19.4,4.6),(20.4,7.4),(15,10)),'red',bev=1.1,mid=2.2); p.add(rect(2.4,7,13.2,3.4),'red',bev=1.3); p.add(rect(5.6,6.4,6.8,4.4,.6),'steel',bev=1.2,mid=2.8)
p.add(rect(4,12,10,4),'skin',flat=3,sep=False); p.px('coal',0,*[(x+a,13+b) for x in(5,10) for a in(0,1) for b in(0,1)]); p.put(SHIELD,18.2,17.8,.52); P['Body Double']=p
# Deep Reserves: a ninja's gourd full to the lip, jade chakra welling out of it
p=Pic(); p.put(FLAME,12,3.2,.42,mat='teal'); p.add(circ(12,16,6.9)|circ(12,8.4,3.5)|rect(10,5,4,3),'wood',bev=4,mid=2.3); p.add(rect(9.4,4.8,5.2,2.2,.6),'gold',bev=1); p.add(rect(9,10.2,6,1.8,.8),'red',bev=1,mid=2.2); p.add(poly((14.4,10.4),(18.6,8.4),(19.6,11.4),(15,12)),'red',bev=1,mid=2.2)
p.add(circ(12,16.8,4.3),'teal',bev=3,mid=1.8); p.add(arc(12,16.8,2.8,-200,60,1.5,1.2)|arc(12.4,17.2,1.2,60,200,1.2),'teal',flat=4,sep=False); P['Deep Reserves']=p
# Sacred Seal: the great gold seal with a paper charm at each point
p=Pic(); p.add(circ(12,12,10.4),'teal',flat=0); p.add(ring(12,12,9.4,2.6),'gold',bev=1.3,mid=2.4,sep=False)
for a in(0,90,180,270): p.add(rot(rect(10,.4,4,5.2,.3),a),'bone',bev=1,mid=2.7); p.add(rot(rect(11,2,2,2),a),'red',flat=2,sep=False)
p.add(circ(12,12,5.2),'red',bev=1.6,mid=2); _glyph(p,9,9,['..##..','######','..##..','.####.','#.##.#','..##..'],'gold',4); P['Sacred Seal']=p
# Assassinate: the dagger driven down into a skull
p=Pic(); p.put([m(poly((9,8.6),(15,8.6),(14.4,17),(12,22),(9.6,17)),'steel',bev=2.2,mid=2.5),m(line(12,9,12,18,.9),'steel',flat=1,sep=False),m(rect(6,6.6,12,2.6,1),'gold',bev=1.2),m(rect(10.4,1.4,3.2,5.4,.6),'violet',bev=1.3,mid=2),m(circ(12,1.6,1.8),'gold',bev=1.2)],15.8,8.6,.92,34)
p.put(SKULL,8.6,15,.72); p.px('red',2,(10,9),(11,9),(12,10),(11,10),(12,11),(10,10)); p.px('red',3,(17,16),(19,14),(16,19)); P['Assassinate']=p
# Unseen Blade: eyes in the dark over a blade held level
p=Pic(); p.add(circ(12,11,9.4)|poly((2.8,12),(21.2,12),(22.4,22),(1.6,22)),'violet',bev=4,mid=1.1); p.add(rect(5,7.4,14,4.6,2),'violet',flat=0,sep=False); p.add(poly((6,7.8),(11,10),(10,11.6),(7,11))|flip(poly((6,7.8),(11,10),(10,11.6),(7,11))),'red',flat=3,sep=False)
p.add(poly((7.6,14.4),(20,14.4),(23.4,17.4),(7.6,17.4)),'steel',bev=1.5,mid=2.7); p.add(rect(6,12.8,2.2,6.2,.6),'gold',bev=1.1); p.add(rect(.8,14.6,5.4,2.8,.6),'coal',bev=1.2,mid=2.6); P['Unseen Blade']=p
# Storm of Steel: six kunai flying out in a ring
p=Pic()
for a in range(0,360,60): p.add(rot(poly((12,0),(14.6,5),(12.8,7.8),(11.2,7.8),(9.4,5)),a),'steel',bev=1.5,mid=2.5); p.add(rot(rect(11,7.4,2,2.6),a),'red',bev=.8,mid=2.2,sep=False)
p.add(ring(12,12,2,1.4),'gold',bev=.9,mid=2.4); P['Storm of Steel']=p
# Kami Vessel: a masked spirit of blue flame under a gold crescent moon
p=Pic(); p.add(circ(12,12,11)&~circ(15.2,8.8,9.4),'gold',bev=2,mid=2.4); p.put(FLAME,14.6,9.8,.88,mat='blue')
p.add(poly((8.6,8),(20.6,8),(20.8,13),(18.4,17.4),(14.6,19.8),(10.8,17.4),(8.4,13)),'bone',bev=2.4,mid=2.7); p.add(poly((9.8,11),(13.2,12),(12.6,13.6),(10.2,13.2))|poly((19.4,11),(16,12),(16.6,13.6),(19,13.2)),'coal',flat=0,sep=False)
p.px('red',2,(14,8),(14,9),(14,10),(10,15),(11,16),(19,15),(18,16),(14,17),(15,17)); P['Kami Vessel']=p
# Forbidden Hunger: the shadow beast's open maw
p=Pic(); p.add(poly((2,1),(8,5),(16,5),(22,1),(22.6,12),(20,20),(15,23),(9,23),(4,20),(1.4,12)),'violet',bev=3,mid=1.4); p.add(poly((5,6.6),(10,8.8),(9,10.2),(6,9.6))|flip(poly((5,6.6),(10,8.8),(9,10.2),(6,9.6))),'fire',flat=3,sep=False)
p.add(ell(12,16.2,7.8,5.2),'red',flat=0); p.add(ell(12,19,4.4,2.2),'red',flat=2,sep=False)
p.add(poly((4.8,12.6),(9.2,11.4),(7.6,17.4))|flip(poly((4.8,12.6),(9.2,11.4),(7.6,17.4)))|poly((9.8,11),(14.2,11),(12,14)),'bone',flat=4,sep=False); p.add(poly((7.6,21),(10,21.4),(8.8,17.8))|flip(poly((7.6,21),(10,21.4),(8.8,17.8))),'bone',flat=3,sep=False); P['Forbidden Hunger']=p
# Thousand Folds: a white paper crane, its far wing folded in pink
p=Pic()
def _cr(p,x,y,k,wing='pink'):
    f=lambda i,mt,*q: p.add(shift(scale(poly(*q),k),x-12,y-12),mt,flat=i)
    f(2,wing,(11,15),(20.4,1),(18,15)); f(2,'bone',(15,18.6),(23.6,8),(15.4,13.4)); f(4,'bone',(10,20),(5.6,5.6),(2.6,6.8),(6.4,17.6)); f(1,'bone',(5.8,5.6),(2.6,6.4),(.2,11.4),(3.8,8.6))
    f(4,'bone',(7,15.4),(9.4,.4),(16.4,15.4)); f(2,'bone',(6.6,15),(18,15),(12,22.4)); return f(3,'bone',(6.6,15),(12,15),(12,22.4))
_cr(p,12,12.4,1); P['Thousand Folds']=p
# Astral Bond: a violet spirit rising out of the ninja sitting cross-legged below
p=Pic(); p.add(curve((9,9.6),(3.6,10.4),(2.4,4.4),3.6,1.8)|curve((15,9.6),(20.4,10.4),(21.6,4.4),3.6,1.8)|circ(12,4.4,3.9)|poly((8.6,6),(15.4,6),(16.4,10),(14.6,14),(9.4,14),(7.6,10)),'violet',bev=2.4,mid=2.9); p.px('coal',0,(10,4),(10,5),(13,4),(13,5))
p.add(poly((7.6,16),(16.4,16),(15.6,21),(8.4,21)),'coal',bev=2,mid=2.4); p.add(circ(12,13.4,3.9),'coal',bev=2.6,mid=2.5); p.add(rect(9,13,6,2.4),'skin',flat=3,sep=False); p.px('coal',0,(10,14),(13,14)); p.add(rect(8.4,11,7.2,1.8),'red',flat=2,sep=False)
p.add(ell(6.8,20.8,5.4,2.1,-10),'coal',bev=1.6,mid=2.9); p.add(ell(17.2,20.8,5.4,2.1,10),'coal',bev=1.6,mid=2.6); p.add(rect(10,19,4,2.4,1),'skin',flat=2); P['Astral Bond']=p
# Hundred Meridians: a body of jade with its pressure points lit in gold
p=Pic(); p.add(circ(12,4.2,3.4)|rect(10.6,6,2.8,3)|poly((6,8.4),(18,8.4),(19,10.4),(15.8,11.6),(16,16),(8,16),(8.2,11.6),(5,10.4))|line(6.8,10,2.4,16,3)|line(17.2,10,21.6,16,3)|line(10,15.6,8.2,22,3.6)|line(14,15.6,15.8,22,3.6),'teal',bev=2.6,mid=1.7)
p.add(path([(4.4,13.6),(7.5,10.5),(12.5,10.5),(16.5,10.5),(19.6,13.6)],1)|path([(12.5,4.5),(12.5,14.5)],1),'gold',flat=1,sep=False)
for x,y in((12,4),(12,10),(12,14),(7,10),(16,10),(3,14),(20,14),(9,18),(14,18)): p.px('gold',4,(x,y)); p.px('gold',3,(x-1,y),(x+1,y),(x,y-1),(x,y+1))
P['Hundred Meridians']=p
# Temple Bronze: the bronze gong in its red frame, smoke spreading below
p=Pic(); p.add(rect(2.6,4,2.8,16)|rect(18.6,4,2.8,16),'red',bev=1.4,mid=1.9); p.add(poly((.4,1.4),(4,2.4),(20,2.4),(23.6,1.4),(22.6,5),(1.4,5)),'red',bev=1.6,mid=2.3); p.add(circ(12,12.6,7),'gold',bev=1.8,mid=1.7); p.add(circ(12,12.6,5),'gold',bev=1.4,mid=2.3); p.add(circ(12,12.6,2),'gold',bev=1.6,mid=3)
_smoke(p,'steel',(3.4,20.2,2.8),(8,21,2.2),(12.4,21.4,1.8),(16.4,21,2.2),(20.8,20.2,2.8),mid=2.5); P['Temple Bronze']=p
# Ghost Step: a ghost in a ninja's headband darting off
p=Pic(); p.add(circ(14.6,9.6,7.6)|poly((7,9.6),(22.2,9.6),(21,16),(18.6,14.8),(17.4,19),(14,17),(11,21.6),(8.4,18.4),(1.4,20.6),(5.6,15.4)),'ice',bev=4,mid=2.6)
p.add(poly((7.4,5.4),(1.6,2),(1,5),(4,6.4),(.8,9),(3,10.8),(8,8.4)),'red',bev=1.1,mid=2); p.add(rect(7,5.2,15,3,.6),'red',bev=1.2,mid=2.3); p.add(rect(14.6,4.6,5,4,.6),'steel',bev=1,mid=2.8); p.add(rect(13,10,2.2,3.2,.8)|rect(18,10,2.2,3.2,.8),'coal',flat=0,sep=False); P['Ghost Step']=p
# Heavy Weight: the iron weight flying at the end of its chain
p=Pic(); p.add(ring(3.6,3.6,2.4,1.7),'steel',bev=.9,mid=2.6); p.add(ring(7.4,7.2,2.4,1.7),'steel',bev=.9,mid=2.2); p.put([m(poly((8.6,3),(15.4,3),(20.6,9),(20.6,16),(16,21),(8,21),(3.4,16),(3.4,9)),'coal',bev=4,mid=2.6,amp=2),m(rect(3.4,11.2,17.2,2.4),'red',bev=1,mid=2)],14.8,14.6,.78,-45)
p.px('gold',3,(20,4),(21,4),(20,3),(21,3),(4,18),(5,18),(4,19),(5,19),(16,2),(2,14)); P['Heavy Weight']=p
# Iron Bo: an iron-capped staff in a full spin
p=Pic(); p.add(arc(12,12,10,195,295,.8,2.6)|arc(12,12,10,15,115,.8,2.6),'ice',bev=1,mid=2.2); p.add(line(3.6,20.4,20.4,3.6,3.8),'wood',bev=1.9,mid=2.2)
for a in(0,180): p.add(rot(line(16.4,7.6,21,3,5),a),'steel',bev=2.2,mid=2.4); p.add(rot(line(13.6,7.8,16.2,10.4,1.8),a),'gold',bev=1)
P['Iron Bo']=p
# Star Thief: the Fuma Shuriken with four stolen shots circling it as little stars
p=Pic(); p.put(FUMA,12,12,.98)
for x,y in((4.4,4.6),(19.6,20.2),(19.8,4.8),(4.2,20)): p.add(star(x,y,3.5,1.7,5),'gold',bev=1.4,mid=2.8)
P['Star Thief']=p
# Long Loop: the Fuma Shuriken at the end of its long loop home
p=Pic(); p.add(arc(10.4,13.8,8.8,300,35,3,1),'ice',bev=1.3,mid=2.2); p.put(FUMA,15.8,8.2,.74,30); P['Long Loop']=p
# Potent Dose: one great needle, a fat drop of medicine and one of blood at its point
p=Pic(); p.add(line(9,9,20.6,20.6,2.8,1),'steel',bev=1.2,mid=2.7); p.add(line(3.4,3.4,10,10,5),'gold',bev=2,mid=2.2)
for t in(5,7.2,9.4): p.add(line(t+1.8,t-1.8,t-1.8,t+1.8,.9),'gold',flat=0,sep=False)
p.put(DROP,7.4,17,.6,mat='green'); p.put(DROP,17.6,8.6,.44); P['Potent Dose']=p
# Gale Fan: the spirit fan thrown open, a healing gust curling off it
def _fan(p,cx,cy,r,a0,a1,mats,ri=0,rib='wood',n=6,edge=4):
    d=(np.degrees(np.arctan2(Y-cy,X-cx))-a0)%360+a0; R=np.hypot(X-cx,Y-cy); st=(a1-a0)/n; sect=(d>=a0)&(d<=a1)&(R<=r)
    p.add(sect&(R>ri),mats[0],flat=mats[1])
    for i in range(1,n,2): p.add((d>=a0+i*st)&(d<=a0+(i+1)*st)&(R<=r)&(R>ri),mats[0],flat=mats[2],sep=False)
    q=np.zeros_like(sect)
    for i in range(n+1): a=math.radians(a0+i*st); q=q|line(cx,cy,cx+(ri+.4)*math.cos(a),cy+(ri+.4)*math.sin(a),1.4)
    p.add(q&sect,rib,bev=1,mid=2.4); p.add(sect&(R>r-1.7),mats[0],flat=edge,sep=False); return p.add(circ(cx,cy,1.8),'gold',bev=1.2,mid=2.6)
p=Pic(); _fan(p,3.4,20.4,15,-96,2,('teal',2,1),6); p.add(line(9,2.2,17.4,2.2,2)|arc(17.4,5.2,3,-90,140,2,1.2),'green',bev=1.1,mid=2.8); p.add(line(17,11.4,20,11.4,1.8)|arc(20,13.6,2.2,-90,140,1.8,1),'green',bev=1,mid=2.8); P['Gale Fan']=p
# Blessed Paper: an ofuda ablaze with light, a cross of healing written on it
p=Pic(); p.add(star(12,12,12,7.4,12,-75),'gold',flat=2); p.add(star(12,12,9.6,6.4,12,-75),'gold',flat=3,sep=False); p.add(circ(12,12,7),'gold',flat=4,sep=False); p.put([m(rect(7.4,2.4,9.2,19.2,.4),'bone',bev=1.3,mid=2.8),m(rect(7.4,2.4,9.2,2.2)|rect(7.4,19.4,9.2,2.2),'red',flat=2,sep=False)],12,12,.98,12); p.add(rect(11,8,2,8)|rect(8,11,8,2),'green',flat=1,sep=False); p.add(rect(11,8,2,7)|rect(8,11,7,2),'green',flat=2,sep=False); P['Blessed Paper']=p
# Barbed Stars: a throwing star with a barb behind each bloodied point
p=Pic(); b=poly((12,0),(16.6,6.8),(14.1,6),(14.4,12),(9.6,12),(9.9,6),(7.4,6.8)); q=circ(12,12,3.6)
for a in(18,108,198,288): q=q|rot(b,a)
p.add(q,'steel',bev=1.6,mid=2.4,amp=1.4,grad=.8)
for a in(18,108,198,288): p.add(rot(poly((12,0),(14.4,3.6),(9.6,3.6)),a),'red',flat=2,sep=False)
p.add(circ(12,12,1.8),'coal',flat=0,sep=False); P['Barbed Stars']=p
# Honed Edge: the katana, light bursting off its fresh edge
p=Pic(); bl=curve((17,17.6),(9,12.6),(3,1.4),3.8,2.2); p.add(bl,'steel',bev=1.7,mid=2.4); p.add(curve((15.8,17.6),(7.8,12.8),(2.6,2.6),1),'ice',flat=4,sep=False); p.add(line(17,17,22,21.4,3.4),'red',bev=1.5,mid=1.9); p.add(line(19.8,14.2,14.8,19.6,2.4),'gold',bev=1.2)
p.add(star(14.5,6.5,6,1.5,4),'gold',flat=3); p.add(star(14.5,6.5,3,1.2,4),'gold',flat=4,sep=False); P['Honed Edge']=p
# Dragon's Hunger: a fire dragon's jaws closing on the kunai it is thrown with
p=Pic(); p.add(poly((1,3),(7,5),(4,8),(9,8),(9,16),(4,18.6),(1,17)),'fire',flat=1); p.add(poly((5,7),(9.6,3),(13,5.6),(20,6.6),(22.4,9.4),(21,11.4),(12,11.6),(10,13),(15,17),(19.6,17.4),(17.6,20.6),(10,21),(5,17)),'red',bev=2.4,mid=2.3)
p.add(poly((9.6,4),(5,.8),(13,3.6)),'gold',bev=1.1,mid=2.6); p.add(poly((13.6,11.2),(16,11.2),(14.6,14))|poly((18.4,11.2),(20.6,11.2),(19.8,14.4))|poly((14.6,17),(17,17),(16,14.4)),'bone',flat=4,sep=False); p.px('gold',4,(12,7),(13,7)); p.px('coal',0,(13,8),(20,8)); P["Dragon's Hunger"]=p
# Shadow Mark: a violet mark with the kunai struck through its middle
p=Pic(); p.add(circ(10,14,7.6),'violet',flat=0); p.add(ring(10,14,7.6,2.4),'violet',bev=1.3,mid=2.5,sep=False)
for a in(0,90,180,270): p.add(rot(rect(8.8,2.4,2.4,5.2,.4),a,10,14),'violet',bev=1,mid=2.9,sep=False)
_kun(p,15.6,8.4,.92,225,'red'); p.px('pink',4,(8,15)); p.px('pink',2,(7,14),(8,17),(6,16),(7,17),(10,17)); P['Shadow Mark']=p
# Iron Links: the nunchaku hanging from three heavy iron links
p=Pic(); p.add(line(6.4,8.4,3.8,20.4,4.6),'red',bev=2.2,mid=1.8); p.add(line(17.6,8.4,20.2,20.4,4.6),'red',bev=2.2,mid=2.2)
for q in(line(6.6,7.4,6.2,9.2,5),line(4.4,17.6,3.8,20.6,5)): p.add(q|flip(q),'coal',bev=2,mid=2.5)
for x,y in((7.6,4.8),(16.4,4.8),(12,3.4)): p.add(ring(x,y,2.3,1.8),'steel',bev=1,mid=2.7)
P['Iron Links']=p
# Tamahagane: the nodachi in a long sweep, its steel still hot
p=Pic(); up=(Y-17.4)*14+12.8*(X-7)<0
for w,r,a,i in((10,16.4,-98,1),(7,16.4,-92,2),(3.6,16.4,-84,3)): p.add(arc(3,21.4,r,a,-36,.5,w)&up,'fire',flat=i,sep=i==1)
p.add(line(7,17.4,21,4.6,4.4,2.4),'steel',bev=2,mid=2.6); p.add(line(8,18,21.4,5.6,1.1),'steel',flat=1,sep=False); p.add(line(2.4,21.6,6,18.4,3.2),'red',bev=1.4,mid=2); p.add(line(4.2,15.6,9,20.8,2.4),'gold',bev=1.2); P['Tamahagane']=p
# Divine Wind: a great red war fan with a gold sun on it, petals riding its wind
p=Pic(); _fan(p,12,21.2,13.2,-152,-28,('red',2,1),5,'steel',6,3); p.add(circ(12,12.8,2.7),'gold',bev=1.8,mid=2.8,sep=False)
for x,y,a in((4.6,5,-35),(12.4,3,10),(20,4.6,40)): p.add(ell(x,y,2.7,1.6,a),'pink',bev=1.4,mid=2.6)
P['Divine Wind']=p
if __name__=='__main__': show(P,'out/ninja.png')

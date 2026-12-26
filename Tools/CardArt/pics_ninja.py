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
KUNAI=[m(rect(10.6,13,2.8,5.4),'red',True,bev=1.2,mid=2),m(ring(12,20,2.3,1.7),'steel',bev=.8,mid=2.2),m(poly((12,.8),(16.4,9.6),(13,14),(11,14),(7.6,9.6)),'steel',bev=2.4,mid=2.5),m(line(12,4,12,13,.8),'steel',flat=1,sep=False)]
SHURI=[m(star(12,12,11.4,4,4),'steel',True,bev=2,mid=2.3),m(circ(12,12,1.9),'coal',flat=0)]
FUMA=[m(k,'steel',True,bev=1.8,mid=2.4) for k in _r4(poly((10,12),(8.6,6),(11.4,1.6),(18.4,1.2),(14.8,4.6),(14.4,12)))]+[m(circ(12,12,2.8),'red',bev=1.4),m(circ(12,12,1.1),'coal',flat=0,sep=False)]
NEEDLE=[m(line(12,1.4,12,22,1,3.2),'steel',True,bev=1.2,mid=2.6),m(poly((12,.6),(13.5,7.6),(10.5,7.6)),'green',bev=.9,mid=2.6)]
GLYPH=path([(8.6,8),(15.4,8)],1.6)|path([(12,5.6),(12,17.6)],1.6)|path([(8.8,12),(15.2,12)],1.6)|path([(12,13),(9,17)],1.5)|path([(12,13),(15,17)],1.5)
def _ofuda(mat='bone',glyph='red'): return [m(rect(6.4,2,11.2,20,.4),mat,True,bev=1.4,mid=2.8),m(rect(6.4,2,11.2,2),glyph,flat=2,sep=False),m(GLYPH,glyph,flat=2,sep=False)]
def _puffs(p,mat,*cs,mid=2.2):
    for x,y,r in cs: p.add(circ(x,y,r),mat,bev=max(1.4,r*.8),mid=mid)
    return p

def _smoke(p,mat,*cs,mid=2.7,bev=2.6):
    k=circ(*cs[0])
    for c in cs[1:]: k=k|circ(*c)
    return p.add(k,mat,bev=bev,mid=mid)
def _plus(p,x,y,r=3,mat='green'): return p.add(rect(x-1,y-r,2,2*r)|rect(x-r,y-1,2*r,2),mat,bev=.9,mid=2.8)
def _glyph(p,x,y,rows,mat='red',i=2): return p.px(mat,i,*[(x+a,y+b) for b,r in enumerate(rows) for a,c in enumerate(r) if c=='#'])
SEAL=['..#..','#####','..#..','.###.','#.#.#','..#..','.###.']

# Shadow Clone: the ninja in front of two shadow clones, shoulder to shoulder
def _man(p,x,y,suit,band,eye,mid=2,face='skin'):
    p.add(poly((x-4.4,y+17),(x-4.2,y+10),(x-2.4,y+7.4),(x+2.4,y+7.4),(x+4.2,y+10),(x+4.4,y+17)),suit,bev=2.4,mid=mid)
    p.add(rect(x-4,y,8,8.4,3),suit,bev=2.6,mid=mid); p.add(rect(x-3,y+3.4,6,2.6),face,flat=3 if face=='skin' else 0,sep=False); p.px(eye,0 if face=='skin' else 4,(int(x)-2,int(y)+4),(int(x)+1,int(y)+4))
    p.add(rect(x-4.4,y+1.4,8.8,2),band,bev=1,mid=2.2 if band!='violet' else 3,sep=False); return p.add(rect(x-4.3,y+12.4,8.6,1.8),band,bev=.8,mid=2.2 if band!='violet' else 3,sep=False)
p=Pic(); _man(p,4.8,1.6,'violet','violet','pink',1.3,'violet'); _man(p,19.2,1.6,'violet','violet','pink',1.3,'violet'); _man(p,12,5.6,'coal','red','coal',2.4); P['Shadow Clone']=p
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
# Healing Dash: two jade footprints on the run, a cross of healing in each
def _sole(p,x,y,k,a,mat='green'):
    for q in(ell(12,8,5,6.4),ell(12.4,19.2,3.7,3)): p.add(shift(rot(scale(q,k),a),x-12,y-12),mat,bev=2,mid=2)
    return p
p=Pic(); _sole(p,6.6,14,.92,10); _sole(p,17,10,.92,10)
for x,y in((6,9),(17,5)): p.px('green',4,(x,y),(x+1,y),(x,y+1),(x+1,y+1),(x-1,y),(x-1,y+1),(x+2,y),(x+2,y+1),(x,y-1),(x+1,y-1),(x,y+2),(x+1,y+2))
P['Healing Dash']=p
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
def _kun(p,x,y,k,a,wrap='red'):
    for q,t,o in KUNAI:
        o=dict(o); o.pop('main',0); o['bev']=max(.8,o['bev']*k); p.add(shift(rot(scale(q,k),a),x-12,y-12),wrap if t=='red' else t,**o)
    return p
p=Pic()
for a,k in((-50,.8),(50,.8),(0,.92)): r=7 if a else 9.6; _kun(p,12+r*math.sin(math.radians(a)),20.8-r*math.cos(math.radians(a)),k,a)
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
for x,y in((7.4,7.4),(16.6,16.6),(12.6,11.4)): 
    k=1 if x==12.6 else .84; p.put([m(line(12,3,12,22,1.8,3.2),'steel',bev=1.3,mid=2.6),m(line(12,.6,12,8,1.2,2.6),'green',bev=1.2,mid=2.7,sep=False),m(rect(9.8,17.4,4.4,2,.6),'red',bev=.9)],x,y,k,45)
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
p=Pic(); nd=line(3,21,20.6,3.4,3,1.2); p.add(line(3,3,21,21,1.2,3) if 0 else flip(nd),'steel',bev=1.1,mid=2.5); p.add(nd,'steel',bev=1.1,mid=2.7); p.put(DROP,12,12.4,.72,mat='green'); p.px('green',4,(10,13),(10,14),(11,12)); P['Hidden Needles']=p
# Tempered Steel: a cuirass of steel rows, the lowest still glowing from the forge
p=Pic(); p.add(poly((4,2.6),(8.4,1.8),(10,5.4),(14,5.4),(15.6,1.8),(20,2.6),(19.4,8),(21,11.4),(20,16),(21.6,21.8),(2.4,21.8),(4,16),(3,11.4),(4.6,8)),'steel',bev=3.4,mid=2.3)
hot=poly((3.6,17),(20.4,17),(21.6,21.8),(2.4,21.8)); p.add(hot,'fire',flat=2,sep=False); p.add(hot&(Y>19.4),'fire',flat=3,sep=False); p.add(rect(3,13,18,1.1)|rect(3,16.6,18,1.1)|rect(7,9.4,10,1.1),'steel',flat=0,sep=False)
for x in(7.6,11.5,15.4): p.add(rect(x,17.8,.9,4),'fire',flat=0,sep=False); p.add(rect(x,14.2,.9,2.4),'steel',flat=0,sep=False)
p.add(circ(12,7.4,1.6),'gold',bev=1.1,mid=2.7); p.px('fire',3,(1,18),(22,17),(1,14),(22,13)); P['Tempered Steel']=p
# Rhizome: a shoot above the ground, its thick roots spreading under it
p=Pic()
for q in(curve((12,14),(5,13),(2,20.6),3,1.4),curve((12,14),(19,13),(22,20.6),3,1.4),curve((12,14),(9.6,18),(8.4,22.6),2.8,1.4),curve((12,14),(14.6,18),(15.6,22.6),2.8,1.4)): p.add(q,'wood',bev=1.2,mid=2.5)
p.add(poly((8,14.6),(8.6,7),(12,.8),(15.4,7),(16,14.6)),'green',bev=2.6,mid=2.2); p.add(poly((8,14.6),(8.2,10),(13.4,14.6))|poly((16,14.6),(15.6,8.4),(11.4,14.6)),'green',bev=1.4,mid=1.5); p.add(rect(1.4,12.8,5.4,1.8,.6)|rect(17.2,12.8,5.4,1.8,.6),'wood',bev=1,mid=1.4); P['Rhizome']=p
# Morning Dew: one big bare jade footprint with dew gathered on it
p=Pic(); p.add(ell(9.6,11.4,5.4,5)|ell(10.8,18.6,3.7,3.7)|poly((5.6,13),(14.4,13),(14,19),(7.6,19)),'green',bev=3,mid=2.1)
for x,y,r in((4.4,6,1.5),(6.8,3.8,1.6),(10.2,2.7,1.8),(14.8,3.7,2.5)): p.add(circ(x,y,r),'green',bev=1.4,mid=2.5)
p.put(DROP,17.6,15.4,.66,mat='ice'); p.put(DROP,8.8,11.2,.32,mat='ice'); p.px('ice',4,(16,16),(16,17)); P['Morning Dew']=p
# Body Double: the log dressed up as a ninja, behind a shield
p=Pic(); _log(p,9,4,21,12.4); p.add(poly((14,8),(19.4,4.6),(20.4,7.4),(15,10)),'red',bev=1.1,mid=2.2); p.add(rect(2.4,7,13.2,3.4),'red',bev=1.3); p.add(rect(5.6,6.4,6.8,4.4,.6),'steel',bev=1.2,mid=2.8)
p.px('coal',0,*[(x+a,12+b) for x in(5,10) for a in(0,1) for b in(0,1)]); p.put(SHIELD,17,16.6,.58); P['Body Double']=p
# Deep Reserves: a jar brimming over with jade chakra
p=Pic(); p.add(ell(12,15,8.4,7)|rect(7,18,10,4,1),'wood',bev=5,mid=2); p.add(rect(4.4,15.2,15.2,1.8)&ell(12,15,8.4,7),'gold',flat=2,sep=False); p.add(ell(12,8,6.8,2.6),'wood',bev=1.2,mid=2.8)
p.add(poly((6.4,7.4),(7.6,3.6),(9.8,4.8),(12.2,.6),(14.2,4.4),(16.4,3),(17.6,7.4)),'teal',bev=2,mid=2.2); p.add(ell(12,7.4,5.6,1.8)|rect(6.4,7,3,7,1.5)|rect(14.6,7,2.8,4.4,1.4),'teal',bev=1.4,mid=2.8,sep=False); P['Deep Reserves']=p
# Sacred Seal: the great gold seal with a paper charm at each point
p=Pic(); p.add(circ(12,12,10.4),'teal',flat=0); p.add(ring(12,12,9.4,2.6),'gold',bev=1.3,mid=2.4,sep=False)
for a in(0,90,180,270): p.add(rot(rect(10,.4,4,5.2,.3),a),'bone',bev=1,mid=2.7); p.add(rot(rect(11,2,2,2),a),'red',flat=2,sep=False)
p.add(circ(12,12,5.2),'red',bev=1.6,mid=2); _glyph(p,9,9,['..##..','######','..##..','.####.','#.##.#','..##..'],'gold',4); P['Sacred Seal']=p
# Assassinate: the dagger driven straight down, blood flying
p=Pic(); p.add(star(12,17.6,8.2,3.8,8,-67.5)&(Y>10),'red',flat=1); p.add(star(12,17.8,5.6,3,8,-67.5),'red',flat=2,sep=False)
p.add(poly((8.8,6.6),(15.2,6.6),(14.8,14.6),(12,20.6),(9.2,14.6)),'steel',bev=2.2,mid=2.5); p.add(line(12,8,12,16,.9),'steel',flat=1,sep=False); p.add(rect(5.4,5.2,13.2,2.6,1),'gold',bev=1.2); p.add(rect(10.4,1.2,3.2,4.4,.6),'violet',bev=1.3,mid=2)
p.px('red',3,(3,11),(20,10),(1,15),(22,16)); P['Assassinate']=p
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
# Thousand Folds: a big folded paper crane, a pink one behind it
def _crane(p,x,y,k,mat='bone',mir=False,mid=2.6):
    f=lambda *q,**o: p.add(shift(scale(flip(poly(*q)) if mir else poly(*q),k),x-12,y-12),mat,**o)
    f((9,14),(1,6.4),(12,18),bev=1.2,mid=mid-.8); f((13.4,17),(20,6),(22.8,9.4),(20.4,9),(16.4,17.6),bev=1.2,mid=mid-.4)
    f((8.4,14),(14,1),(16.4,14),bev=1.6,mid=mid-1.1); f((7.4,14.6),(6.6,2.6),(15,14.4),bev=2,mid=mid+.3); return f((7.4,14),(16.6,14),(12,21),bev=1.8,mid=mid-.2)
p=Pic(); _crane(p,16.6,7.4,.62,'pink',mid=2.2); _crane(p,10.6,13.4,.92); P['Thousand Folds']=p
if __name__=='__main__': show(P,'out/ninja.png')

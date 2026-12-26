from kit import *
from motifs import *
P={}
def pol(x,y,r,a): return x+r*math.cos(math.radians(a)),y+r*math.sin(math.radians(a))
def tongue(x,b,w,h,lean=0):
    """a flame tongue standing on b: round at the foot, an s-curve to its tip"""
    return curve((x,b-w*.45),(x-lean*.6,b-h*.55),(x+lean,b-h+.4),w*.96,.5,18)|ell(x,b-w*.45,w*.5,w*.45)
def flames(p,ts,lv=((1,1),(2,.68),(3,.36)),mat='fire'):
    """tongues (x,base,w,h,lean) drawn together, one shade inside the other: lv = (shade, size)"""
    for n,(i,k) in enumerate(lv):
        m=np.zeros((M,M),bool)
        for x,b,w,h,l in ts: m|=tongue(x,b,w*k,h*k,l*k)
        p.add(m,mat,flat=i,sep=n==0)
def shard(x,y,a,L,w,at=.38):
    """a crystal from (x,y) pointing to a degrees, L long, widest at `at`"""
    d=(math.cos(math.radians(a)),math.sin(math.radians(a))); n=(-d[1],d[0]); c=(x+d[0]*L*at,y+d[1]*L*at)
    return poly((x,y),(c[0]+n[0]*w/2,c[1]+n[1]*w/2),(x+d[0]*L,y+d[1]*L),(c[0]-n[0]*w/2,c[1]-n[1]*w/2))
def flake(p,x,y,big=True):
    """a snowflake of 5 (or 3) pixels"""
    if big: p.px('ice',4,*[(x+d,y) for d in(-2,-1,0,1,2)],*[(x,y+d) for d in(-2,-1,1,2)]); p.px('ice',3,(x-1,y-1),(x+1,y-1),(x-1,y+1),(x+1,y+1))
    else: p.px('ice',4,(x,y),(x-1,y),(x+1,y),(x,y-1),(x,y+1))
def gust(x0,y0,x1,r,up=True,w=2.2):
    """a line of wind running right that curls back on itself at its end"""
    s=-1 if up else 1
    return line(x0,y0,x1,y0,w*.5,w)|arc(x1,y0+s*r,r,90*(1 if up else -1),(-150 if up else 150),w,w*.7)

# Aeroaegis: a hooded mage inside whirling bands of wind
p=Pic()
for x,y,a,b in((12,11.6,10.4,3.6),(12,18.6,9.6,2.8)): p.add(arc(x,y,a,180,360,1.6,ry=b),'teal',flat=1)
p.add(poly((8.6,9),(15.4,9),(18.4,22.6),(5.6,22.6)),'violet',bev=2.6); p.add(poly((12,1),(17,6.6),(16,12),(8,12),(7,6.6)),'violet',bev=2.2,mid=2.5); p.add(ell(12,8,2.6,2.6),'coal',flat=0,sep=False); p.px('gold',4,(10,7),(13,7))
p.add(arc(12,11.6,10.1,-12,168,1,3,ry=3.6),'teal',bev=1.4,mid=3); p.add(arc(12,18.6,9.8,-6,172,1.2,2.8,ry=2.8),'teal',bev=1.4,mid=3)
P['Aeroaegis']=p
# Frost Nova: spikes of ice bursting out all round from a white flash
p=Pic()
for a in range(45,360,90): p.add(shard(*pol(12,12,1.5,a),a,10,4.4),'ice',bev=1.5,mid=1.6)
for a in range(0,360,90): p.add(shard(*pol(12,12,1,a),a,10.4,5),'ice',bev=1.7,mid=2.5)
p.add(star(12,12,4.6,2.2,8),'ice',flat=4); p.px('ice',3,(6,2),(21,6),(17,21),(2,17)); P['Frost Nova']=p
# Flame Wall: a row of flames shoulder to shoulder
p=Pic(); flames(p,((4.4,21,6.6,15,-.6),(9.4,21,6.8,18.6,.8),(14.6,21,6.8,16,-.9),(19.6,21,6.4,19,.6)),((1,1),(2,.78),(3,.52),(4,.24))); p.add(rect(1,20,22,2.4,.8),'coal',bev=1,mid=2.8); P['Flame Wall']=p
# Healing Rain: a big green drop with a white cross, rain falling round it
p=Pic(); p.put(DROP,12.4,12.6,mat='green',k=1.05); p.add(rect(11.2,11.6,2.8,8,.4)|rect(8.6,14.2,8,2.8,.4),'green',flat=4,sep=False)
p.put(DROP,4,6.4,k=.42,mat='ice'); p.put(DROP,20.4,5.4,k=.42,mat='ice'); p.put(DROP,3.4,18.4,k=.34,mat='ice'); p.put(DROP,21,17,k=.34,mat='ice'); P['Healing Rain']=p
# Gust Gate: a standing ring of wind, a gust blowing through it
p=Pic(); p.add(arc(12,12,6,90,270,3,ry=9.4),'teal',bev=1.5,mid=1.5)
p.add(poly((1,10.4),(15.6,9.4),(15.6,5.6),(22.8,12),(15.6,18.4),(15.6,14.6),(1,13.6)),'teal',bev=1.8,mid=3.3)
p.add(arc(12,12,6,-90,-32,3,ry=9.4)|arc(12,12,6,32,90,3,ry=9.4),'teal',bev=1.5,mid=2.1); p.px('teal',3,(1,7),(2,7),(3,7),(2,17),(3,17),(4,17)); P['Gust Gate']=p
# Lumen Ward: a lantern throwing a wide cone of light, a healing cross in the beam
p=Pic(); p.add(poly((6,10),(23,1.4),(23,22.6),(6,16)),'gold',flat=2); p.add(poly((6,10.6),(23,5),(23,19),(6,15.4)),'gold',flat=3,sep=False); p.add(poly((6,10.4),(12.4,8.6),(12.4,17.4),(6,15.6)),'gold',flat=4,sep=False)
p.put(LANTERN,6,12.4,k=.72); p.put(PLUS,17.4,12,k=.5); P['Lumen Ward']=p
# Meteor: a burning rock coming down to the right
p=Pic(); 
for i,q in((1,((1,1),(18,7),(8,18))),(2,((4,4),(17,9),(10,17))),(3,((7,7),(16,11),(11,16)))): p.add(poly(*q),'fire',flat=i,sep=i==1)
p.add(poly((11,10),(15,8),(20,9.6),(22.4,14),(21.4,19),(17,22.2),(12,21),(9,17),(9,13)),'wood',bev=3.4,mid=1.9,amp=2); p.add(path([(12,14),(15,15),(16,18.6),(19,19.4)],1.1)|path([(15,15),(18.4,12.4)],1.1),'fire',flat=3,sep=False); p.px('fire',3,(5,14),(3,10),(14,3),(18,4)); P['Meteor']=p
# Blizzard: a snow cloud driving flakes along the wind
p=Pic(); p.put(CLOUD,12,8,k=.95,mat='ice'); flake(p,6,16); flake(p,14,19); flake(p,20,14,False); flake(p,3,21,False); p.px('ice',2,(10,14),(9,15),(18,17),(17,18),(10,20),(9,21)); P['Blizzard']=p
# Tsunami: a towering wave with a torn white lip
p=Pic(); w=WAVE[0][0]; p.add(w,'blue',bev=3,mid=1.9); p.add(curve((5,20),(4.4,10),(12.4,5.6),1.6,1)|curve((9.4,20),(8.4,13),(13,9.6),1.4,.8),'blue',flat=1,sep=False)
P['Tsunami']=p
# Flood: water thrown up all round in a crown
def crown(p,y=0,h=1):
    f=lambda v:18.6-(18.6-v)*h+y
    p.add(ell(12,18.8+y,11,3.4),'blue',bev=1.4,mid=1.4)
    p.add(curve((7,19+y),(4.6,f(14)),(2.6,f(8.6)),5,1)|curve((17,19+y),(19.4,f(14)),(21.4,f(8.6)),5,1)|curve((9.6,19+y),(8.4,f(11)),(7.6,f(4.6)),5,1)|curve((14.4,19+y),(15.6,f(11)),(16.4,f(4.6)),5,1)|ell(12,17.6+y,8,3),'blue',bev=2,mid=2.3)
    p.add(ell(12,18.2+y,5.6,1.5),'blue',flat=3,sep=False)
p=Pic(); crown(p); 
for x,y,r in((12,5,1.7),(3.4,4.6,1.2),(20.6,4.6,1.2)): p.add(circ(x,y,r),'blue',bev=1.4,mid=2.8)
P['Flood']=p
# Water Ward: four drops chasing each other round their orbit
p=Pic()
for a in(-20,70,160,250): x,y=pol(12,12,7.8,a); p.add(circ(x,y,3.1)|arc(12,12,7.8,a-52,a,.6,5.6),'blue',bev=2.6,mid=2.2,amp=2); x,y=pol(12,12,7.8,a-4); p.px('blue',4,(int(x-.8),int(y-.8)))
P['Water Ward']=p
# Gale Wall: gusts curling back on themselves, a shot caught in each curl
p=Pic(); 
for y,x,r,u,x0,i in((9,7.6,3.4,-1,1.4,2.9),(12.6,18.2,3.8,-1,3,2.5),(16,12.4,3.2,1,1.4,2.9)):
    p.add(line(x0,y,x,y,1.4,2.3)|arc(x,y+u*r,r,-90*u,170*u,2.3,1.5),'teal',bev=1.2,mid=i); p.add(circ(x-.1,y+u*r,1.5),'red',bev=1.2,mid=2.6)
P['Gale Wall']=p
# Eye of the Storm: a whirl of wind with an eye in its heart
p=Pic()
for a in(0,120,240): p.add(path([pol(12,12,10.8-5.2*t,a+190*t) for t in np.linspace(0,1,20)],1,3.4),'teal',bev=1.5,mid=2.6)
p.put(EYE,12,12,k=.62); P['Eye of the Storm']=p
# High Tide: the flood's water climbing to the moon
p=Pic(); p.add(circ(11.4,6.9,5.9)&~circ(14.6,5.1,4.8),'gold',bev=2,mid=2.9); p.px('gold',4,(17,4),(20,8),(16,9)); crown(p,y=.8,h=.5); P['High Tide']=p
# Permafrost: a skull frozen inside a block of ice
p=Pic(); 
for x,a,L in((4.4,-104,9),(19.6,-76,9)): p.add(shard(x,23,a,L,4.6),'ice',bev=1.4,mid=1.8)
p.add(poly((5,2),(17.4,1.4),(20.4,5),(20.6,21),(18,22.6),(5.6,22.6),(3.4,19.6),(3.4,5)),'ice',bev=1.7,mid=1.7); p.put(SKULL,12,12.4,k=.78,mat='ice',sep=False); p.px('ice',4,(6,4),(7,4),(5,5),(5,6),(18,18),(17,19)); P['Permafrost']=p

# Inferno: a brick wall roaring with white-hot fire
p=Pic(); flames(p,((4.6,20,7.4,15.4,-1),(19.4,20,7.4,16.4,1),(12,21,10.4,20,.8)),((1,1),(2,.8),(3,.6),(4,.36)))
p.add(rect(1,17,22,6,.4),'red',bev=1,mid=1.8); p.add(rect(1,20,22,.9)|rect(5.1,17,.8,3)|rect(12.1,17,.8,3)|rect(18.1,17,.8,3)|rect(8.1,20,.8,3)|rect(15.1,20,.8,3),'red',flat=0,sep=False); P['Inferno']=p
# Monsoon: a wide storm cloud pouring sheets of healing rain
p=Pic()
for i,(x,L) in enumerate(((5.6,8),(9.8,12.4),(14,9),(18.2,12.4),(21.6,8))): p.add(line(x,9.6,x-L*.3,9.6+L,1.6,2.6),('green','ice')[i%2],bev=1.2,mid=2.6)
p.add(circ(6,7.4,4.4)|circ(11.6,5.8,4.9)|circ(17.4,7,4.6)|rect(1.4,7,21.2,4.8,2.2),'steel',bev=2.8,mid=1.7); P['Monsoon']=p
# Jet Stream: a boot running through the ring of wind
p=Pic(); p.add(ring(12,12,9.8,2.4),'teal',bev=1.5,mid=2.2); p.add(line(.8,9.4,8,9.4,.8,2)|line(.8,14.4,9,14.4,.8,2),'teal',bev=1,mid=3.6); p.put(BOOT,13,12.4,k=.8,a=-12); P['Jet Stream']=p
# Dawnlight: the sun coming up over a green hill
p=Pic()
for a in(-166,-128,-90,-52,-14): p.add(poly(pol(12,14.4,7.6,a-12),pol(12,14.4,12.6,a),pol(12,14.4,7.6,a+12)),'gold',bev=1.2,mid=2)
p.add(circ(12,14.4,6.8),'gold',bev=4,mid=3.1); p.add((ell(8,24,12,6.6)|ell(19,24.6,9,5.4))&(Y<22.6)&(X>1)&(X<23),'green',bev=1.8,mid=2.2); P['Dawnlight']=p
# Cataclysm: the meteor striking the ground in a blast
p=Pic()
p.add(poly((1,20),(3.4,14),(.8,9),(6,10),(5,3),(10,6.4),(12.4,.8),(15,6.2),(19.6,2.6),(18.6,9.6),(23.2,9),(20.6,14),(23,20)),'fire',flat=1); p.add(poly((3.6,20),(5.6,14),(4,10.8),(7.6,11.4),(7.4,6.4),(11,8.6),(12.4,4),(14.4,8.4),(17.6,6),(16.8,11),(20,11),(18.4,14.6),(20.6,20)),'fire',flat=2,sep=False); p.add(circ(12,14.4,7),'fire',flat=3,sep=False)
p.add(poly((7,12.4),(10,8.6),(14.4,8.6),(17.6,12),(18,17),(16,21),(8,21),(5.8,17)),'wood',bev=3.6,mid=1.9,amp=2); p.add(path([(11,10),(11.6,14),(9,17)],1.1)|path([(11.6,14),(15,15.4),(14.4,19)],1.1),'fire',flat=3,sep=False)
p.add(poly((.8,20),(7,19.4),(9,20.6),(15,20.6),(17,19.4),(23.2,20),(21.6,22.8),(2.4,22.8)),'coal',bev=1.2,mid=2.8); P['Cataclysm']=p
# Whiteout: a white tornado of snow
p=Pic()
for i,(x,y,a,b) in enumerate(((11.6,21,2.6,1.6),(13,17.6,4.2,2),(12.6,13.6,6.2,2.5),(11.2,9.2,8.4,3),(12,4.8,10.8,3.6))): p.add(ell(x,y,a,b,-6),'ice',bev=1.8,mid=2.2+.15*i)
p.add(ell(12.4,4,7.4,1.5,-6),'ice',flat=1,sep=False); flake(p,4,17); flake(p,20,19,False); flake(p,21,12,False); p.px('ice',3,(1,11),(7,22),(18,15)); P['Whiteout']=p
# Momentum Bank: a jar filling with caught shots, a gust curling out of its neck
p=Pic(); p.add(rect(2.4,9.4,19.2,13.2,3.4)|rect(5,7,14,4,1),'teal',bev=1.6,mid=1.5); p.add(rect(4,9,16,12,2),'teal',flat=0,sep=False)
for x,y in((8,18),(16,18),(12,12)): p.add(circ(x,y,3),'red',bev=2.6,mid=2.3,sep=False)
p.add(rect(4,6.4,16,2.6,1),'gold',bev=1.1,mid=2.4); p.add(line(4.6,4.4,13.4,4.4,1.2,2.2)|arc(13.4,2.9,1.6,90,-60,1.8,1.4),'teal',bev=1,mid=3.2); P['Momentum Bank']=p
# Deep Current: a great drop with a current turning inside it
p=Pic(); p.add(circ(12,14.4,8)|poly((4.8,11),(12,.8),(19.2,11)),'blue',bev=4.4,mid=1.6); p.add(path([pol(12,14.4,6-5*t,-150+520*t) for t in np.linspace(0,1,30)],1.2,2.2),'ice',flat=3,sep=False); p.px('blue',4,(9,7),(10,6),(8,8)); P['Deep Current']=p
# Riptide: a wave rolling back with a skull caught in its curl
p=Pic(); w=flip(WAVE[0][0]); p.add(w,'teal',bev=3,mid=1.9); p.add(flip(curve((5,20),(4.4,10),(12.4,5.6),1.6,1)|curve((9.4,20),(8.4,13),(13,9.6),1.4,.8)),'teal',flat=1,sep=False); p.put(SKULL,6.6,13,k=.42,a=-25); P['Riptide']=p

# Arcane Surge: a mage's staff, lightning leaping off its violet crystal
p=Pic(); p.add(line(3,21.6,12.6,10.6,2.6),'wood',bev=1.2); p.add(curve((11.8,11.4),(10.4,5),(14.6,2.6),2.2,1)|curve((12,11.6),(18.8,12.8),(21,8.6),2.2,1),'gold',bev=1.1); p.add(poly((19.6,1.4),(21,5.6),(17.6,10.4),(12.8,10.6),(13,5.8)),'violet',bev=2.6,mid=2.6)
p.add(path([(10,3.4),(7.4,2.4),(7.6,6),(4.2,5),(2,9)],1.8,1)|path([(18.4,13.4),(21,15.6),(17.6,17),(19.8,19.4),(17.2,22.4)],1.8,1),'violet',flat=3); P['Arcane Surge']=p
# Napalm: a fuel can with fire at its spout
p=Pic(); p.add(line(12.6,10.6,16.6,8.4,3),'steel',bev=1.3,mid=1.8); p.add(arc(6.6,8.4,3,180,360,1.8),'red',bev=1,mid=1.6); p.add(rect(1.6,8.2,13.6,14.4,1.8),'red',bev=2,mid=2.1); p.add(line(4.8,11.8,12,19.4,1.4)|line(12,11.8,4.8,19.4,1.4),'red',flat=1,sep=False)
flames(p,((18.6,12.4,8,11.4,-.6),),((1,1),(2,.76),(3,.5),(4,.26))); p.px('fire',3,(17,15),(19,17),(18,20)); P['Napalm']=p
# Rime Counter: a frost lance beating a sword aside in a flash
p=Pic(); p.put(SWORD,12.4,11.8,k=.98,mirror=True); p.add(line(1.8,22.2,8,16,2.6),'blue',bev=1.1,mid=2); p.add(poly((5.6,18.4),(6.6,11.4),(22.4,1.6),(12.6,17.4)),'ice',bev=2.2,mid=2.4)
p.add(star(12,12,5.6,2,4,-90),'gold',flat=3); p.add(star(12,12,3.2,1.6,4,-90),'gold',flat=4,sep=False); P['Rime Counter']=p
# Glacier: an iceberg, most of it under the water
p=Pic(); p.add(poly((3.4,12),(20.6,12),(21.8,15),(17,19.6),(12.4,22.8),(8,20.4),(2.4,15.6)),'blue',bev=2.4,mid=1.8); p.add(poly((2.6,12.6),(5.6,7),(7.6,8),(11.4,1.4),(14.8,6),(16.4,5),(21.4,12.6)),'ice',bev=2,mid=2.6); p.add(poly((11.6,3),(14.6,7.4),(13,12.4),(10.8,8)),'ice',flat=1,sep=False); p.add(poly((16.6,6.6),(19.6,12),(16,12.4)),'ice',flat=1,sep=False)
p.add(rect(.6,12.2,22.8,1.4,.6),'ice',flat=3,sep=False); P['Glacier']=p
# Forked Thunder: a storm hammer with lightning forking down off both ends of its head
p=Pic(); p.add(line(12,9,12,21.7,2.6),'wood',bev=1.2); p.add(rect(3.4,1.4,17.2,8.4,1.4),'steel',bev=2.4,mid=1.9); p.add(rect(3.4,1.4,3,8.4,.8)|rect(17.6,1.4,3,8.4,.8),'steel',bev=1,mid=1.2); p.add(rect(8.6,4.2,6.8,2.6,.6),'ice',flat=2,sep=False)
z=path([(5,10.6),(7.6,14),(4,15.6),(6.8,18.6),(5.4,22.4)],2.4,1.1)|path([(4.4,15.6),(1.4,19.6)],1.8,1); p.add(z,'gold',bev=1,mid=3); p.add(flip(z),'gold',bev=1,mid=3); P['Forked Thunder']=p
# Sunstone: a cut golden gem casting rays
p=Pic()
for a in range(0,360,45): p.add(line(*pol(12,12,7,a),*pol(12,12,10.6,a),2.6,1.2),'gold',flat=3)
o=lambda r:poly(*[pol(12,12,r,22.5+45*i) for i in range(8)]); p.add(o(7.6),'fire',bev=2.4,mid=1.9); p.add(o(4.4),'gold',flat=2,sep=False); p.add(o(4.4)&(X+Y<23),'gold',flat=4,sep=False)
P['Sunstone']=p
# Prism: a glass prism splitting a white beam into colours
p=Pic(); p.add(rect(.6,13,8,2),'bone',flat=4)
for i,(m_,s_) in enumerate((('red',2),('gold',2),('green',2),('blue',2),('violet',2))): p.add(poly((13,10+i*.9),(23,3.4+i*3.4),(23,6.8+i*3.4),(13,10.9+i*.9)),m_,flat=s_,sep=False)
p.add(poly((10.6,2.4),(19,20.4),(2.2,20.4)),'ice',bev=2.2,mid=2.3); p.add(poly((10.6,7.4),(15.4,18.2),(5.8,18.2)),'ice',flat=1,sep=False); P['Prism']=p

# Cloudburst: a thunderhead on its bolt, a green ring of healing rain on the ground
p=Pic(); p.add(ell(12,19.8,10.8,3.2)&~ell(12,19.8,8.2,1.6),'green',bev=1,mid=2.7)
for x,y in((4.6,12.4),(19.4,12.4),(7.4,15.4),(16.6,15.4)): p.add(line(x,y-1.6,x,y+1.2,1.6,2.2),'ice',flat=2)
p.add(poly((13.4,8),(8.6,15),(11.4,15),(10,21.4),(16,13.4),(13,13.4),(15.6,8)),'gold',bev=1.3,mid=2.6); p.add(circ(6.4,6.4,3.6)|circ(11.6,5,4.2)|circ(17.2,6.4,3.8)|rect(2.8,5.8,18.2,4.2,2),'bone',bev=2.6,mid=2.4); P['Cloudburst']=p
# Wildfire: a white-hot fireball trailing a long tail of flame
p=Pic()
for i,k in((1,1),(2,.72),(3,.42)):
    q=lambda x,y:(15.6+(x-15.6)*(.35+.65*k),8.4+(y-8.4)*(.35+.65*k))
    p.add(circ(15.6,8.4,7*k)|poly(q(9,5),q(3,8.6),q(6.4,10.6),q(1.2,15.4),q(6,15.6),q(1.6,22.6),q(8.4,18),q(9,22.6),q(13.4,16.6),q(15.6,20.4),q(20,14)),'fire',flat=i,sep=i==1)
p.add(circ(16.6,7.4,2.4),'fire',flat=4,sep=False); P['Wildfire']=p
# Static Field: a ball of charge throwing arcs out all round
p=Pic()
for a in range(-90,270,60): p.add(path([pol(12,12,3,a),pol(12,12,7,a+14),pol(12,12,7.6,a-12),pol(12,12,10.5,a+2)],2.6,1.3),'gold',bev=1,mid=2.9)
p.add(circ(12,12,5.4),'blue',bev=4.4,mid=2); p.add(circ(12,12,2.6),'blue',flat=4,sep=False); P['Static Field']=p
# Frozen Halo: five ice shards wheeling on a ring of frost
p=Pic(); p.add(ring(12,12.6,6.6,1.6),'ice',flat=1)
for i in range(5): a=-90+72*i; x,y=pol(12,12.6,7.2,a); p.add(shard(*pol(x,y,4,a+215),a+35,9.2,5.2,.4),'ice',bev=1.8,mid=2.5)
P['Frozen Halo']=p
# Tectonic: stone spears bursting out of the ground
p=Pic()
for x,a,L,w in((7,-130,9,4.6),(17,-50,9,4.6),(9,-110,16.4,5.4),(15,-70,16.4,5.4)): p.add(shard(x,20.6,a,L,w,.2),'wood',bev=1.8,mid=1.8)
p.add(shard(12,22,-90,21,7.4,.2),'wood',bev=2.4,mid=2.3); p.add(poly((1,21),(4,18.6),(7,20),(9,18.4),(12,20),(15,18.4),(17,20),(20,18.6),(23,21),(21,22.9),(3,22.9)),'bone',bev=1.4,mid=1); P['Tectonic']=p
# Gale Force: a great blade of wind flying forward, a lesser one behind it
p=Pic()
for y,x in((7.4,2.6),(12,.8),(16.6,2.6)): p.add(line(x,y,x+4.2,y,1,1.9),'teal',flat=2)
for x,r,h,d,i in((13.4,8,7.4,4.4,2.2),(23,12,11,6.4,2.8)): p.add(circ(x-r,12,r)&~circ(x-r-d,12,r+.6)&(np.abs(Y-12)<h),'teal',bev=2,mid=i)
P['Gale Force']=p
# Backdraft: a ring of fire standing round scorched ground
p=Pic(); p.add(ell(12,16.4,10.4,5),'fire',flat=0)
flames(p,[(12+8.6*math.cos(math.radians(a)),17+4.4*math.sin(math.radians(a)),5.4,h,0) for a,h in((180,11),(215,11.4),(250,10),(290,12.6),(325,10.4),(360,11.6))]); flames(p,[(12+8.6*math.cos(math.radians(a)),18+4.6*math.sin(math.radians(a)),5.4,h,0) for a,h in((150,7),(112,6.4),(68,7.4),(30,6.6))]); P['Backdraft']=p
# Granite Knuckles: a raised stone fist, lava glowing in its cracks
p=Pic(); p.add(rect(7.4,15,9.6,7.6,1),'bone',bev=2.4,mid=1.1); p.add(rect(4,7,16,11,3),'bone',bev=2.4,mid=1.3)
for i in range(4): p.add(rect(3.4+i*4.3,2.2+(1 if i in(0,3) else 0),4.3,9.4,1.8),'bone',bev=2,mid=1.6)
p.add(rect(3.4,10.4,12.6,4.8,2.3),'bone',bev=2.1,mid=1.9); p.add(path([(18.6,12.4),(16,15.4),(17,18)],1.2)|path([(9.8,3.6),(10.8,6),(9.6,8.6)],1.1)|path([(7,11),(9,13),(8,14.6)],1.1)|path([(9,17.6),(11.4,19.4),(10.4,22)],1.2),'fire',flat=2,sep=False)
p.px('gold',3,(1,1),(2,2),(21,2),(22,1),(21,8),(22,8),(1,9),(2,9)); P['Granite Knuckles']=p
# Bedrock: the stone colossus standing on cracked ground
p=Pic(); p.add(rect(1,20,22,2.8,.8),'coal',bev=1.1,mid=2.8); p.add(rect(6.6,15,4,6,.8)|rect(13.4,15,4,6,.8),'wood',bev=1.6,mid=1.6); p.add(poly((5.6,6.6),(18.4,6.6),(16.8,16.6),(7.2,16.6)),'wood',bev=2.6,mid=2)
p.add(circ(4.8,8.6,3.6)|rect(1.4,11,5.4,8,2),'wood',bev=2.4,mid=2.2); p.add(circ(19.2,8.6,3.6)|rect(17.2,11,5.4,8,2),'wood',bev=2.4,mid=1.8); p.add(rect(8.4,1.6,7.2,6.8,2),'wood',bev=2,mid=2.4); p.px('fire',3,(9,5),(10,5),(13,5),(14,5)); p.add(path([(12,9.4),(10.6,11.6),(13.4,13),(12,15.4)],1.2),'fire',flat=2,sep=False); P['Bedrock']=p

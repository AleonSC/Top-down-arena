"""Ready-made parts for the card pictures, each drawn about 20 px big round (12,12): p.put(HEART, 17, 7, k=.5, a=20, mat='violet').
A motif is a list of (mask, material, options); options with main=True take put()'s mat."""
from kit import *
def m(mask,mat,main=False,**kw):
    return (mask,mat,dict(kw,main=main))
HEART=[m(circ(7.6,9,4.7)|circ(16.4,9,4.7)|poly((3.6,11.3),(20.4,11.3),(12,20.8)),'red',True)]
DROP=[m(circ(12,15,6.2)|poly((6.6,12),(12,2.2),(17.4,12)),'red',True)]
FLAME=[m(ell(12,16,7.4,6.6)|poly((4.8,14),(5.5,8),(8.5,11),(11,1.2),(16,8),(17.5,5.8),(19.4,14)),'fire',True,flat=1),
 m(ell(12,17,5.6,5)|poly((6.5,16),(8.5,11.8),(10.2,13),(12,5.5),(15,11),(16,9.8),(17.5,16)),'fire',True,flat=2,sep=False),
 m(ell(12,18.3,3.9,3.4)|poly((8.2,18),(12,10),(15.8,18)),'fire',True,flat=3,sep=False),m(ell(12,19.6,2.2,2),'fire',True,flat=4,sep=False)]
BOLT=[m(poly((14.6,2.2),(6.6,13.4),(11.4,13.4),(9,21.8),(18,9.8),(12.8,9.8)),'gold',True,mid=2.4)]
PLUS=[m(rect(9,3.5,6,17,1)|rect(3.5,9,17,6,1),'green',True,mid=2.4)]
SKULL=[m(circ(12,10.5,7.6)|rect(8,15,8,5.6,1),'bone',True,mid=2.6),m(circ(8.9,11.4,2)|circ(15.1,11.4,2)|poly((12,13.4),(10.9,15.8),(13.1,15.8)),'coal',flat=0,sep=False),m(rect(10,17.8,.9,3)|rect(12.7,17.8,.9,3),'coal',flat=1,sep=False)]
BULLET=[m(poly((8,10),(8.6,6),(10.6,3),(12,2.2),(13.4,3),(15.4,6),(16,10)),'gold',True),m(rect(8,10,8,11.4,.6),'steel'),m(rect(7.4,19.4,9.2,2,.4),'steel',flat=1)]
ARROW=[m(line(4.6,19.4,17,7,1.5),'wood'),m(poly((21.6,2.4),(19.4,10),(14,4.6)),'steel',mid=2.4),m(poly((2,18.4),(5.4,15),(8,16),(4.6,19.4))|poly((5.6,22),(9,18.6),(8,16),(4.6,19.4)),'red',True)]
SHIELD=[m(poly((3.6,4.6),(12,2.2),(20.4,4.6),(20,12.4),(17,18),(12,21.8),(7,18),(4,12.4)),'steel'),m(poly((6,6.6),(12,4.8),(18,6.6),(17.6,12),(15.4,16.2),(12,19),(8.6,16.2),(6.4,12)),'blue',True)]
SWORD=[m(poly((9.4,12.8),(18.6,3.4),(21.8,2.2),(20.6,5.4),(11.2,14.6)),'steel',mid=2.4),m(line(6,11.4,12.6,18,2.2),'gold'),m(line(3.6,20.4,8.4,15.6,2.2),'wood',True),m(circ(3.4,20.6,1.7),'gold')]
DAGGER=[m(poly((8,13.4),(17.4,4),(21.8,2),(19.8,6.4),(10.4,15.8)),'steel',mid=2.4),m(line(9.8,14,16.6,7.2,.7),'steel',flat=1,sep=False),m(line(5.4,11.4,12.4,18.4,2.2),'gold'),m(line(4,19.8,8,15.8,2.4),'coal',True,mid=2.6)]
HAMMER=[m(line(12,9,12,22,2.4),'wood'),m(rect(4,2.4,16,8,1.2),'steel',True),m(rect(4,2.4,2.6,8,.6)|rect(17.4,2.4,2.6,8,.6),'steel',True,mid=1.4)]
AXE=[m(line(6.4,21.6,14.4,4,2.2),'wood'),m(poly((11.4,3.4),(16,2),(21.6,6.4),(21.4,13.6),(16.4,11.4),(10.6,10)),'steel',True,mid=2.4)]
SCYTHE=[m(line(5.4,21.6,16.4,4.2,1.9),'wood'),m((circ(14.4,12,9.2)&~circ(12.6,14.2,8.6)&(X>14.2))|poly((14.2,2.8),(18,2.6),(18.6,6.8),(15.2,6.6)),'steel',True,mid=2.6)]
ORB=[m(circ(12,12,8.6),'violet',True),m(ell(8.8,8,1.8,1.3,-35),'violet',True,flat=4,sep=False)]
CLOCK=[m(circ(12,12,9.6),'gold',True),m(circ(12,12,7.4),'bone',mid=2.8),m(path([(12,7),(12,12),(15.6,13.8)],1.5),'coal',flat=1,sep=False)]
HOURGLASS=[m(poly((6.4,4),(17.6,4),(16.6,8.6),(13.2,12),(16.6,15.4),(17.6,20),(6.4,20),(7.4,15.4),(10.8,12),(7.4,8.6)),'ice',mid=1.4),m(poly((8,6.6),(16,6.6),(12,11))|poly((8,19),(9.4,16),(12,14.4),(14.6,16),(16,19)),'gold',True,sep=False),m(rect(4.6,2,14.8,2.6,.8)|rect(4.6,19.4,14.8,2.6,.8),'wood')]
CROWN=[m(poly((3,19),(2.4,7),(7.4,11.6),(12,4),(16.6,11.6),(21.6,7),(21,19)),'gold',True),m(circ(12,14.6,1.6)|circ(6.8,15.2,1.1)|circ(17.2,15.2,1.1),'red',mid=2.6)]
CLOUD=[m(circ(7,13.4,4.6)|circ(12.6,10,5.6)|circ(18,13.8,4)|rect(7,13,11,5,2),'steel',True,mid=2.6)]
WAVE=[m(poly((1,21.6),(1,13),(4,7),(9.4,3),(15,2.6),(19,5.4),(20.4,9),(18,8),(15.4,8.4),(13.4,11),(13.8,15),(17,17.4),(23,17),(23,21.6)),'blue',True),m(curve((3,9.4),(8,1.6),(15.6,3.4),1.5)|curve((15.6,3.4),(19.6,5),(20.4,9),1.5),'ice',flat=4,sep=False)]
SNOWFLAKE=[m(rot(line(12,2,12,22,1.7)|path([(9,3.6),(12,6.6),(15,3.6)],1.4)|path([(9,20.4),(12,17.4),(15,20.4)],1.4),a),'ice',True,mid=2.8,sep=False) for a in(0,60,120)]
BOOT=[m(poly((8,2.4),(15.6,2.4),(15.4,12),(21.4,15.4),(22,19),(7,19)),'wood',True),m(rect(6.2,18.4,16.2,2.8,.8),'coal'),m(rect(7.4,2,8.8,2.8,.8),'wood',True,mid=2.8)]
FIST=[m(rect(3.4,8,3,8,.8),'steel',mid=1.8),m(rect(6,7.4,9,10,2.6),'skin',True)]+[m(rect(12.6,5.6+i*3.1,6.4-(.8 if i in(0,3) else 0),3,1.4),'skin',True,mid=2.3) for i in range(4)]+[m(rect(8.4,10.4,6,3,1.4),'skin',True,mid=2.4)]
EYE=[m(poly((1.6,12),(6,7),(12,5),(18,7),(22.4,12),(18,17),(12,19),(6,17)),'bone',mid=2.8),m(circ(12,12,5),'violet',True),m(circ(12,12,2.2),'coal',flat=0,sep=False),m(circ(10.4,10.2,1),'bone',flat=4,sep=False)]
BURST=[m(star(12,12,11,5.6,8),'fire',True,flat=1),m(star(12,12,8.6,4.6,8),'fire',True,flat=2,sep=False),m(star(12,12,6,3.4,8),'fire',True,flat=3,sep=False),m(circ(12,12,2.4),'fire',True,flat=4,sep=False)]
STAR=[m(star(12,12.6,11,4.8),'gold',True)]
BOMB=[m(circ(10.6,14,7.6),'coal',True,mid=2.2),m(rot(rect(13.6,4.6,5,4,.8),45,16,6.6),'steel'),m(curve((17.4,5.4),(19.6,2),(21.6,4.4),1.3),'wood'),m(star(21.4,4.6,2.6,1.2,4),'fire',flat=3,sep=False)]
GEAR=[m(circ(12,12,7.4)|rect(10,1.8,4,20.4,.6)|rect(1.8,10,20.4,4,.6)|rot(rect(10,1.8,4,20.4,.6)|rect(1.8,10,20.4,4,.6),45),'steel',True),m(circ(12,12,3.2),'coal',flat=0)]
RETICLE=[m(ring(12,12,7.4,2),'red',True),m(rect(11,1.4,2,6)|rect(11,16.6,2,6)|rect(1.4,11,6,2)|rect(16.6,11,6,2),'red',True,mid=2.6),m(circ(12,12,1.4),'red',True,flat=3)]
CHAIN=[m(ring(7.4,16.6,3.9,2.2),'steel',True),m(ring(16.6,7.4,3.9,2.2),'steel',True),m(line(9.4,14.6,14.6,9.4,2.4),'steel',True,mid=2.4)]
WING=[m(poly((2,18),(3,9),(8,4),(22,2.4),(20,7),(17.6,8),(18,11),(14.6,12),(14.6,15),(10.6,15.6),(8,20)),'bone',True,mid=2.5),m(curve((5.4,16),(8,9),(18,5),1)|curve((7,17),(10,12),(15.6,9.6),1),'bone',True,flat=1,sep=False)]
LEAF=[m(ell(12.6,11.4,10.2,5.4,-45)|poly((18,2),(21.8,2.2),(22,6)),'green',True),m(line(3,21,17.6,6.4,1.1),'green',True,flat=0,sep=False)]
PAW=[m(ell(12,16,5.8,4.8),'wood',True)]+[m(ell(x,y,2.3,3,a),'wood',True) for x,y,a in((4.6,10.6,-20),(9,5.6,-8),(15,5.6,8),(19.4,10.6,20))]
POTION=[m(circ(12,14.6,7)|rect(9.4,4,5.2,6),'ice',mid=2.2),m((circ(12,14.6,5.6)&(Y>12.6)),'green',True),m(rect(8.4,2,7.2,3,.8),'wood')]
FANG=[m(poly((8,2.6),(16,2.6),(15.4,10),(12,21.4),(8.6,10)),'bone',True,mid=2.6),m(rect(6.6,1.6,10.8,3.4,1.2),'red')]
SPIDER=[m(path([(12,11),(5+i*.4,5+i*4.2-(2 if i==0 else 0)),(1.6+i*.5,9+i*4.4-(4 if i==0 else 0))],1.2)|flip(path([(12,11),(5+i*.4,5+i*4.2-(2 if i==0 else 0)),(1.6+i*.5,9+i*4.4-(4 if i==0 else 0))],1.2)),'violet',True,mid=1.8,sep=False) for i in(0,1,2,3)]+[m(ell(12,15,4.6,5.2),'violet',True),m(circ(12,8.6,3),'violet',True),m(circ(10.8,8,.8)|circ(13.2,8,.8),'red',flat=3,sep=False)]
UP=[m(poly((12,2.4),(21,12),(15.6,12),(15.6,21.4),(8.4,21.4),(8.4,12),(3,12)),'green',True,mid=2.4)]
NOTCHARROW=[m(poly((1.6,8.6),(12.6,8.6),(12.6,3),(22.4,12),(12.6,21),(12.6,15.4),(1.6,15.4)),'gold',True,mid=2.4)]
RINGS=[m(ring(12,12,10,1.8),'gold',True,mid=1.6),m(ring(12,12,6,1.8),'gold',True,mid=2.8)]
GUN=[m(rect(4,6.4,17,5.4,1),'steel',True),m(poly((5,11),(11,11),(9.4,20.4),(3.6,20.4)),'wood'),m(arc(12.4,12.4,2.6,0,180,1.2),'steel',True,mid=1.6),m(rect(18.6,5,2,2,.4),'steel',True,flat=1)]
MASK=[m(poly((4,4),(20,4),(20.4,12),(17,18),(12,21.6),(7,18),(3.6,12)),'bone',True,mid=2.7),m(poly((6,9.4),(10.6,10.8),(9.6,12.8),(6.4,12))|flip(poly((6,9.4),(10.6,10.8),(9.6,12.8),(6.4,12))),'coal',flat=0,sep=False)]
BATTERY=[m(rect(9,1.8,6,3,.6),'steel'),m(rect(6,4,12,18,1.6),'steel'),m(rect(8,6.4,8,13.4,.6),'ice',True,mid=2.2)]
SCROLL=[m(rect(5.4,4,13.2,16),'bone',True,mid=2.8),m(rect(3.6,2.2,16.8,3.4,1.6)|rect(3.6,18.4,16.8,3.4,1.6),'wood')]
VEST=[m(poly((5,3),(9,3),(10,7),(14,7),(15,3),(19,3),(20.6,9),(19,11),(19.4,21),(4.6,21),(5,11),(3.4,9)),'green',True,mid=1.8)]
LANTERN=[m(arc(12,5,3.4,-180,0,1.4),'steel'),m(rect(6.6,5,10.8,2.6,.8)|rect(6,18.6,12,3,.8),'steel'),m(rect(7.4,7.4,9.2,11.4),'gold',True,mid=2.8),m(rect(7,7.4,1.2,11.4)|rect(15.8,7.4,1.2,11.4)|rect(11.4,7.4,1.2,11.4),'steel',flat=1,sep=False)]
BELL=[m(poly((6,17),(7.2,9),(9.6,5),(12,3.8),(14.4,5),(16.8,9),(18,17),(20.4,19.4),(3.6,19.4)),'gold',True),m(circ(12,20.6,1.8),'gold',True,mid=1.6),m(ring(12,3,1.5,1),'steel')]
CROSS=[m(poly((10,2),(14,2),(14,7),(19,7),(19,11),(14,11),(14,22),(10,22),(10,11),(5,11),(5,7),(10,7)),'gold',True,mid=2.5)]
MOTIFS={k:v for k,v in list(globals().items()) if k.isupper() and isinstance(v,list) and v and isinstance(v[0],tuple) and len(v[0])==3 and hasattr(v[0][0],'shape')}
if __name__=='__main__':
    from lines import show
    show({k:Pic().put(v) for k,v in MOTIFS.items()},'out/motifs.png')

from kit import *
P={}
def heart(x=12,y=12,k=1): return scale(circ(7.6,9,4.7)|circ(16.4,9,4.7)|poly((3.6,11.3),(20.4,11.3),(12,20.8)),k)if (x,y)==(12,12) else shift(scale(circ(7.6,9,4.7)|circ(16.4,9,4.7)|poly((3.6,11.3),(20.4,11.3),(12,20.8)),k),x-12,y-12)
p=Pic(); p.add(heart(),'red',bev=4); p.px('red',4,(6,6),(7,6),(5,7),(5,8)); P['Vitality']=p
# Incendiary
def flame(x,b,w,h): return curve((x-w*.1,b-w*.5),(x-w*.55,b-h*.55),(x+w*.12,b-h),w*.9,.3,18)|ell(x,b-w*.52,w*.5,w*.52)
p=Pic(); f=ell(12,16,7.4,6.6)|poly((4.8,14),(5.5,8),(8.5,11),(11,1.2),(16,8),(17.5,5.8),(19.4,14)); p.add(f,'fire',flat=1); p.add(ell(12,17,5.6,5)|poly((6.5,16),(8.5,11.8),(10.2,13),(12,5.5),(15,11),(16,9.8),(17.5,16)),'fire',flat=2,sep=False); p.add(ell(12,18.3,3.9,3.4)|poly((8.2,18),(12,10),(15.8,18)),'fire',flat=3,sep=False); p.add(ell(12,19.6,2.2,2),'fire',flat=4,sep=False); p.px('fire',3,(3,8),(20,3),(7,3)); P['Incendiary Rounds']=p
# Overdrive
p=Pic(); p.add(arc(12,12.5,9.2,-215,35,2.2),'steel',mid=1.6); p.add(poly((14.6,2.2),(6.6,13.4),(11.4,13.4),(9,21.8),(18,9.8),(12.8,9.8)),'red',bev=1.6,mid=2.4); p.px('red',4,(13,4),(12,5),(12,6)); P['Overdrive']=p
# Shadow Step: a dagger lunging out of violet smoke
p=Pic(); 
for x,y,r in((3.6,13.6,2.6),(10.4,20.6,2.6),(5,19.4,3.6)): p.add(circ(x,y,r),'violet',bev=2.4,mid=1.7)
p.add(poly((8,13.4),(17.4,4),(21.8,2),(19.8,6.4),(10.4,15.8)),'steel',bev=1.7,mid=2.4); p.add(line(9.8,14,16.6,7.2,.7),'steel',flat=1,sep=False); p.add(line(5.4,11.4,12.4,18.4,2.2),'gold',bev=1.1); p.add(line(4.8,19,8,15.8,2.4),'coal',bev=1.2,mid=2.6); p.px('violet',3,(2,9),(14,21),(16,19),(1,18)); P['Shadow Step']=p
# Blink: the runner whole on the right, breaking into squares behind
p=Pic(); body=circ(15.4,4.8,2.9)|poly((11.4,9),(13,7.8),(18.4,7.8),(19.6,9.4),(18.6,15.4),(12.6,15.4))|line(18.4,9.6,21.6,12.4,2.4)|line(12.4,9.4,9.6,13,2.4)|line(16.8,15,20,21.4,2.8)|line(14,15,11.6,18.4,2.8)|line(11.6,18.4,8.8,20.8,2.4); p.add(body,'violet',bev=1.8,mid=2.4)
for x,y,w,i in((6,5,2,3),(3,3,1,2),(7,9,2,2),(4,8,2,3),(1,10,1,2),(5,13,2,2),(2,14,2,3),(5,17,2,3),(3,20,1,2),(0,6,1,1),(8,2,1,3),(0,17,1,1)): p.px('violet',i,*[(x+a,y+b) for a in range(w) for b in range(w)])
p.px('ice',4,(16,4)); P['Blink']=p
# Reroll cache: two dice/arrows
p=Pic(); p.add(arc(12,12,8.6,-160,-20,2.4),'gold',bev=1.2); p.add(poly((17.4,10.4),(23,9),(21,3.6)),'gold',bev=1.4); p.add(arc(12,12,8.6,20,160,2.4),'gold',bev=1.2); p.add(poly((6.6,13.6),(1,15),(3,20.4)),'gold',bev=1.4); p.add(rect(7.6,7.6,8.8,8.8,1.4),'bone',bev=1.2,mid=2.8); p.px('red',2,(9,9),(14,9),(9,14),(14,14)); p.add(rect(11,11,2,2),'red',flat=2,sep=False); P['Reroll Cache']=p
# Twin scythes: crossed, a pink blade and a blue one swept outwards
p=Pic(); h=line(5.4,21.6,16.4,4.2,1.9); bl=(circ(14.4,12,9.2)&~circ(12.6,14.2,8.6)&(X>14.2))|poly((14.2,2.8),(18,2.6),(18.6,6.8),(15.2,6.6))
p.add(flip(h),'wood',bev=1,mid=1.8); p.add(flip(bl),'blue',bev=1.5,mid=2.7); p.add(h,'wood',bev=1,mid=2.2); p.add(bl,'pink',bev=1.5,mid=2.5); p.add(circ(12,11.4,1.4),'gold',bev=1); P['Twin Scythes']=p
# Cannonball falling
p=Pic(); p.add(poly((21.5,.5),(8,8),(16,16)),'fire',flat=1); p.add(poly((19.5,3),(9.5,9.5),(14.5,14.5)),'fire',flat=2,sep=False); p.add(poly((17,6),(11,10),(14,13)),'fire',flat=3,sep=False); p.add(circ(9.6,13.6,5.6),'coal',bev=4,mid=2.2,amp=2); p.px('steel',4,(7,10),(8,10),(7,11)); p.add(rect(1,20.6,22,2),'wood',mid=1.6); p.px('fire',3,(3,18),(17,18),(19,16)); P['Siege Powder']=p
# Bulldoze: fist charging
p=Pic(); p.add(rect(3.4,8,3,8,.8),'steel',mid=1.8); p.add(rect(6,7.4,9,10,2.6),'skin',bev=2.6); 
for i in range(4): p.add(rect(12.6,5.6+i*3.1,6.4-(.8 if i in(0,3) else 0),3,1.4),'skin',bev=1.4,mid=2.3)
p.add(rect(8.4,10.4,6,3,1.4),'skin',bev=1.3,mid=2.4); p.px('ice',3,*[(0+i,6) for i in range(4)],*[(0+i,18) for i in range(5)],(21,4),(22,3),(22,12),(23,12),(21,20),(22,21)); P['Bulldoze']=p
if __name__=='__main__': show(P,'s1.png')

import json,sys,textwrap
from PIL import Image,ImageDraw,ImageFont
P=dict(k=(20,20,30),w=(255,255,255),g=(190,198,215),G=(110,118,138),y=(255,215,80),Y=(225,140,40),o=(255,140,40),r=(240,64,64),R=(150,30,40),p=(255,128,180),b=(90,150,255),B=(40,75,180),c=(140,230,255),n=(100,230,100),N=(40,140,65),v=(180,115,255),V=(100,50,165),m=(155,100,65),M=(90,55,30))
f=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',10); fb=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',11)
def icon(rows,s):
    n=len(rows); im=Image.new('RGBA',(n,n))
    for y,r in enumerate(rows):
        for x,ch in enumerate(r):
            if ch in P: im.putpixel((x,y),P[ch]+(255,))
    return im.resize((s,s),Image.NEAREST)
def sheet(items,out,cols=8,cw=170,ch=170,s=96):
    rows=(len(items)+cols-1)//cols
    im=Image.new('RGB',(cols*cw,rows*ch),(10,14,24)); d=ImageDraw.Draw(im)
    for i,x in enumerate(items):
        ox,oy=i%cols*cw,i//cols*ch
        d.rectangle((ox+2,oy+2,ox+cw-3,oy+ch-3),outline=(40,50,70))
        if x['rows']: ic=icon(x['rows'],s); im.paste(ic,(ox+(cw-s)//2,oy+6),ic)
        d.text((ox+5,oy+s+8),x['name'][:26],font=fb,fill=(255,255,255))
        for k,l in enumerate(textwrap.wrap(x['desc'],29)[:4]): d.text((ox+5,oy+s+22+k*11),l,font=f,fill=(150,165,190))
    im.save(out)
if __name__=='__main__':
    c=json.load(open('dump/cards.json')); seen=set(); u=[]
    for x in c:
        if x['key'] in seen: continue
        seen.add(x['key']); u.append(x)
    own=[x for x in u if x['key'].startswith('card_')]; oth=[x for x in u if not x['key'].startswith('card_')]
    print(len(own),len(oth))
    for n,l in(('own',own),('oth',oth)):
        for i in range(0,len(l),48): sheet(l[i:i+48],f'sheets/{n}{i//48}.png')

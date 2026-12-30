# white skill signs, 192x192, drawn eight times larger: fala, surf, blok
from PIL import Image,ImageDraw
import math,sys
S=192*8;out=sys.argv[1];P=lambda x,y:(x*S,y*S)
def new(): im=Image.new('L',(S,S),0);return im,ImageDraw.Draw(im)
def save(im,n): a=im.resize((192,192),Image.LANCZOS);o=Image.new('RGBA',(192,192),(255,255,255,0));o.putalpha(a);o.save(f'{out}/{n}.png')
def arc(cx,cy,r0,r1,a0,a1,n=80): return [P(cx+(r0+(r1-r0)*i/n)*math.cos(math.radians(a0+(a1-a0)*i/n)),cy-(r0+(r1-r0)*i/n)*math.sin(math.radians(a0+(a1-a0)*i/n))) for i in range(n+1)]
# the wave: a back that rises, a curl that closes over itself
im,d=new();cx,cy=.60,.46
back=[P(.03+.0*0,.90)]+[P(.03+t*.36,.90-.52*t**1.7-.02*t) for t in [i/30 for i in range(31)]]
outer=arc(cx,cy,.36,.30,150,-28);inner=arc(cx,cy,.235,.20,-28,215)[::1]
d.polygon([P(.03,.90)]+[P(.03+.255*t,.90-.62*t**1.9) for t in [i/40 for i in range(41)]]+outer+inner+[P(.50,.70),P(.66,.76),P(.97,.74),P(.97,.90)],fill=255)
d.polygon([P(.03,.90),P(.97,.90),P(.97,.80),P(.60,.80),P(.42,.72),P(.40,.55),P(.28,.60)],fill=255)
save(im,'fala')
# the ride: a man crouching on a board, the wave under it
im,d=new();w=int(.085*S)
def limb(*p,w=w):
    q=[P(*x) for x in p];d.line(q,fill=255,width=w,joint='curve')
    for x,y in q:d.ellipse((x-w/2,y-w/2,x+w/2,y+w/2),fill=255)
d.ellipse((*P(.49,.045),*P(.655,.21)),fill=255);limb((.52,.27),(.44,.46),w=int(.12*S));limb((.52,.28),(.70,.30),(.83,.22),w=int(.062*S));limb((.50,.28),(.33,.30),(.22,.40),w=int(.062*S));limb((.44,.47),(.60,.50),(.62,.64));limb((.42,.47),(.32,.55),(.36,.66))
bd=[P(.12+.78*t,.70+.055*math.sin(math.pi*t)*0-(.10*max(0,t-.72)**1.0)) for t in [i/40 for i in range(41)]];d.line(bd,fill=255,width=int(.062*S),joint='curve')
for x,y in (bd[0],bd[-1]):r=.031*S;d.ellipse((x-r,y-r,x+r,y+r),fill=255)
for k,y in ((0,.845),):
    p=[P(.05+.90*t,y+.035*math.sin(t*6.283*2.5)) for t in [i/80 for i in range(81)]];d.line(p,fill=255,width=int(.06*S),joint='curve')
    for x,yy in (p[0],p[-1]):r=.03*S;d.ellipse((x-r,yy-r,x+r,yy+r),fill=255)
save(im,'surf')
# the block: his board upright with its swirl, and blows that glance off
im,d=new();cx=.57;pts=[]
for i in range(121):
    t=i/120*2*math.pi;y=math.cos(t);x=math.sin(t);pts.append(P(cx+.205*math.copysign(abs(x)**.92,x),.50-.455*y))
d.polygon(pts,fill=255);d.line([P(cx,.09),P(cx,.29)],fill=0,width=int(.030*S));d.line([P(cx,.71),P(cx,.91)],fill=0,width=int(.030*S))
for s in (0,180):
    a=[(r,s+k*250) for k,r in ((i/60,.128-.108*i/60) for i in range(61))]
    q=[P(cx+r*math.cos(math.radians(t)),.50-r*math.sin(math.radians(t))) for r,t in a];n=len(q)
    for i in range(n-1): d.line([q[i],q[i+1]],fill=0,width=int(S*(.012+.034*math.sin(math.pi*min(1,(i+6)/n)))))
for y,l in ((.27,.20),(.50,.25),(.73,.20)):
    p=[P(.295-l,y),P(.275,y)];d.line(p,fill=255,width=int(.062*S));d.polygon([P(.225,y-.075),P(.325,y),P(.225,y+.075)],fill=255);r=.031*S;x,yy=p[0];d.ellipse((x-r,yy-r,x+r,yy+r),fill=255)
save(im,'blok')

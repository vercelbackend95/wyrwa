# white signs of armour and frenzy, for the row under the health bar and the name tags: python icons_crates.py
from PIL import Image,ImageDraw
import os
S=192;K=8;D=os.path.dirname(os.path.abspath(__file__))+'/../../Assets/Wyrwa/Resources/UI/ikony/'
def smooth(p):
    # Chaikin's corner cutting; points with a third value stay sharp
    for _ in range(4):
        q=[]
        for i,a in enumerate(p):
            b,z=p[(i+1)%len(p)],p[i-1]
            q+=[a] if len(a)>2 else [(a[0]*.75+z[0]*.25,a[1]*.75+z[1]*.25),(a[0]*.75+b[0]*.25,a[1]*.75+b[1]*.25)]
        p=q
    return [a[:2] for a in p]
def sign(n,f):
    m=Image.new('L',(S*K,S*K),0);d=ImageDraw.Draw(m);f(lambda p,v=255:d.polygon([(x*K,y*K) for x,y in p],fill=v));m=m.resize((S,S),Image.LANCZOS);i=Image.new('RGBA',(S,S),(255,255,255,0));i.putalpha(m);i.save(D+n+'.png')
SHIELD=smooth([(96,20),(136,25),(170,14,1),(172,84),(150,142),(96,182,1),(42,142),(20,84),(22,14,1),(56,25)])
def shield(P):
    k=lambda s,dy=0:[(96+(x-96)*s,92+(y-92)*s+dy) for x,y in SHIELD];P(SHIELD);P(k(.80),0);P(k(.62));P([(93,20),(99,20),(99,180),(93,180)],0)
def flame(P):
    o=smooth([(92,184),(48,176),(22,136),(24,92),(40,42,1),(56,70),(70,72),(72,40),(106,8,1),(114,46),(136,70),(146,38,1),(172,86),(170,140),(138,176)]);P(o);P([(96+(x-96)*.46,184+(y-184)*.50-14) for x,y in o],0)
for n,f in(('pancerz',shield),('szal',flame)): sign(n,f)

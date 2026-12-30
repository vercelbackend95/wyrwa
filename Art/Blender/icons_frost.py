# white signs of the ice sorceress for the buttons and the list of eliminations: python icons_frost.py
from PIL import Image,ImageDraw
import math,os
S=192;K=8;import sys;D=os.path.dirname(os.path.abspath(__file__))+'/../../Assets/Wyrwa/Resources/UI/ikony/'
def sign(n,f):
    m=Image.new('L',(S*K,S*K),0);d=ImageDraw.Draw(m);P=lambda p,v=255:d.polygon([(x*K,y*K) for x,y in p],fill=v);f(P,d);m=m.resize((S,S),Image.LANCZOS);i=Image.new('RGBA',(S,S),(255,255,255,0));i.putalpha(m);i.save(D+n+'.png')
def line(P,a,b,w,v=0): dx,dy=b[0]-a[0],b[1]-a[1];l=math.hypot(dx,dy);nx,ny=-dy/l*w/2,dx/l*w/2;P([(a[0]+nx,a[1]+ny),(b[0]+nx,b[1]+ny),(b[0]-nx,b[1]-ny),(a[0]-nx,a[1]-ny)],v)
def spear(P,d):
    # along the diagonal: u along, v across
    q=lambda u,v:(96+(u*.7071+v*.7071),96+(-u*.7071+v*.7071))
    P([q(112,0),q(40,20),q(12,9),q(12,-9),q(40,-20)]);P([q(16,6.5),q(-104,4.5),q(-112,0),q(-104,-4.5),q(16,-6.5)])
    for s in(1,-1): P([q(16,5*s),q(-16,34*s),q(-2,5*s)]);P([q(-6,5*s),q(-42,27*s),q(-24,5*s)]);P([q(-86,4*s),q(-112,19*s),q(-102,3*s)])
    line(P,q(92,0),q(26,0),4.5)
def wall(P,d):
    for x,w,h,t in((22,30,86,8),(50,34,132,-3),(82,36,160,4),(116,32,118,-6),(146,28,78,4)): P([(x,176),(x,176-h*.72),(x+w/2+t,176-h),(x+w,176-h*.74),(x+w,176)])
    for a,b in(((51,176),(51,70)),((83,176),(83,50)),((117,176),(117,74)),((147,176),(147,104))): line(P,a,b,5)
    line(P,(100,34),(98,120),4.5);line(P,(98,120),(108,146),4.5);line(P,(66,68),(66,118),4.5);line(P,(132,82),(130,118),4.5)
def step(P,d):
    for y,x0,x1,w in((58,14,92,10),(92,4,84,12),(126,20,88,10)): P([(x0,y),(x1,y-w/2),(x1,y+w/2)])
    c=(126,92);R=60                                                             # a flake with a crystal in the middle
    for k in range(6):
        a=k*math.pi/3+math.pi/6;e=(c[0]+R*math.cos(a),c[1]+R*math.sin(a));line(P,c,e,10,255);m=(c[0]+R*.62*math.cos(a),c[1]+R*.62*math.sin(a))
        for s in(.9,-.9): line(P,m,(m[0]+22*math.cos(a+s),m[1]+22*math.sin(a+s)),8,255)
    h=lambda r:[(c[0]+r*math.cos(k*math.pi/3),c[1]+r*math.sin(k*math.pi/3)) for k in range(6)];P(h(27),0);P(h(21))
def rain(P,d):
    for x,y,w,h in((20,34,24,78),(56,8,30,112),(98,24,26,92),(134,10,28,84)): P([(x+w*.55,y),(x+w,y+h*.24),(x+w*.45,y+h),(x,y+h*.22)]);line(P,(x+w*.55,y+h*.16),(x+w*.48,y+h*.62),4)
    d.ellipse([10*K,136*K,182*K,184*K],fill=255);d.ellipse([22*K,143*K,170*K,177*K],fill=0);P([(96,130),(108,160),(96,171),(84,160)])
for n,f in(('spear',spear),('icewall',wall),('froststep',step),('icicles',rain)): sign(n,f)
# Her portraits (frost.png, frost_face.png) come from portret/frost.py. In the folder Art/Blender, with the bpy package:
#   for p in FrHead FrBraid,FrThigh,FrShin,FrFoot FrChest,FrPelvis FrArmI,FrForeI,FrHandI,FrArm,FrFore,FrHand FrCape,FrSkirtF,FrSkirtB,FrSkirtS; do HI=1 ONLY=$p SAVE=/tmp/hi/p_${p%%,*}.blend python m_frost.py -P m_frost.py -- ; done
#   python portret/frost.py /tmp/hi frost.png "az=38,px=2048,asp=.8,spp=40,alpha=1,h=2.24,t=.12/.05/1.045,vt=Filmic,look=Medium_High_Contrast,ev=.2,amb=.16,key=1.05,fn=.14/-.10/.10,ff=-.17/.13/.10,near=.16/-.46/1.04,hn=.25/-.10/.35,far=.37/.34/1.18,hf=.95/-.45/.35,spear=1,sp=.10/.03/.06,st=.05,ice=1,tw=-.24,hy=-.16,lean=-.03,hr=-.05,hp=.02"
#   python portret/frost.py /tmp/hi frost_face.png "az=36,px=1024,spp=48,alpha=1,h=.58,t=.03/0/1.53,vt=Filmic,look=Medium_High_Contrast,ev=.2,amb=.16,key=1.05,fn=.14/-.10/.10,ff=-.17/.13/.10,near=.16/-.46/1.04,hn=.25/-.10/.35,far=.37/.34/1.18,hf=.95/-.45/.35,spear=1,sp=.10/.03/.06,st=.05,ice=1,tw=-.24,hy=-.16,lean=-.03,hr=-.05,hp=.02,spear=0,ice=0"     (then halved)

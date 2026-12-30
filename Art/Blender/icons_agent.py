# white signs of the Agent for the buttons and the list of eliminations: python icons_agent.py
from PIL import Image,ImageDraw
import math,os
S=192;K=8;D=os.path.dirname(os.path.abspath(__file__))+'/../../Assets/Wyrwa/Resources/UI/ikony/'
def sign(n,f):
    m=Image.new('L',(S*K,S*K),0);d=ImageDraw.Draw(m);P=lambda p,v=255:d.polygon([(x*K,y*K) for x,y in p],fill=v);f(P,d);m=m.resize((S,S),Image.LANCZOS);i=Image.new('RGBA',(S,S),(255,255,255,0));i.putalpha(m);i.save(D+n+'.png')
def turned(cx,cy,a):
    c,s=math.cos(math.radians(a)),math.sin(math.radians(a)); return lambda x,y:(cx+x*c+y*s,cy-x*s+y*c)          # x along, y down, turned up by a degrees
def box(P,q,x0,y0,x1,y1,v=255): P([q(x0,y0),q(x1,y0),q(x1,y1),q(x0,y1)],v)
def rifle(P,d):
    q=turned(92,98,30)
    P([q(-104,-12),q(-60,-16),q(-60,4),q(-84,6),q(-92,28),q(-104,28)])                                          # stock
    box(P,q,-62,-17,64,7);box(P,q,60,-10,106,-1);box(P,q,86,-14,104,3)                                         # body, barrel, brake
    P([q(-44,5),q(-24,5),q(-34,40),q(-54,38)]);P([q(-10,5),q(14,5),q(26,48),q(4,50),q(-6,28)])                 # grip, magazine
    box(P,q,24,12,78,28);box(P,q,70,9,80,31)                                                                   # the launcher
    box(P,q,-36,-34,10,-22);box(P,q,-28,-23,-20,-15);box(P,q,-6,-23,2,-15)                                     # sight
    for x in(26,42,58): box(P,q,x,-9,x+9,-3,0)
def launcher(P,d):
    q=turned(118,70,38);P([q(-34,-26),q(8,-26),q(8,26),q(-34,26)]);P([q(14,-26)]+[q(14+44*math.sin(t*math.pi/24),-26*math.cos(t*math.pi/24)) for t in range(25)]+[q(14,26)]);box(P,q,-50,-20,-39,20)
    for y,l in((-22,46),(0,66),(22,46)): P([q(-60,y-6),q(-60,y+6),q(-60-l,y)])
def knife(P,d):
    q=turned(96,96,45)
    P([q(-14,-13),q(62,-13),q(84,-9),q(118,13),q(-14,13)]);P([q(-4,-4),q(58,-4),q(70,1),q(-4,1)],0)            # blade with its groove
    box(P,q,-26,-27,-16,27);P([q(-30,-12),q(-98,-12),q(-108,-4),q(-108,8),q(-98,14),q(-30,14)])
    for x in(-46,-62,-78): P([q(x,-13),q(x+6,-13),q(x+2,15),q(x-4,15)],0)
def heal(P,d):
    q=turned(80,112,45)                                                                                        # an injector, and the cross of what it does
    box(P,q,-46,-19,34,19);box(P,q,-34,-9,22,9,0);box(P,q,-34,-9,-2,9);P([q(38,-12),q(50,-12),q(56,-3),q(92,-1.6),q(92,1.6),q(56,3),q(50,12),q(38,12)]);box(P,q,-66,-6,-46,6);box(P,q,-76,-20,-65,20)
    c=(146,140);r=lambda a,b:P([(c[0]-a,c[1]-b),(c[0]+a,c[1]-b),(c[0]+a,c[1]+b),(c[0]-a,c[1]+b)]);r(34,12);r(12,34)
if __name__=='__main__':
    for n,f in(('rifle',rifle),('launcher',launcher),('knife',knife),('heal',heal)): sign(n,f)
# His portraits (agent.png, agent_face.png) and the rifles (rifle0..3.png) come from portret/agent.py. In the folder Art/Blender, with the bpy package and openvdb:
#   for p in AgHead AgChest AgPelvis,AgFoot AgThighN,AgThighF AgArm,AgFore AgHand,AgShin AgScarf AgRifle AgRifle1 AgRifle2 AgRifle3; do HI=1 ONLY=$p SAVE=/tmp/hi/p_${p%%,*}.blend python m_agent.py -P m_agent.py -- ; done
#   A="az=40,vt=Filmic,look=Medium_High_Contrast,ev=.35,amb=.16,key=1.3,alpha=1"
#   python portret/agent.py /tmp/hi agent.png "$A,gd=.30/.62/.55,gu=-.35/-.42/.67,g=.27/-.22/1.00,fn=.03/-.23/.10,ff=.02/.26/.10,ptw=-.30,tw=-.22,lean=.06,h=2.04,t=.02/.08/.935,px=2048,asp=.8,spp=40"
#   python portret/agent.py /tmp/hi agent_face.png "$A,gd=.55/.62/-.3,gu=0/0/1,g=.27/-.24/.92,ptw=-.30,tw=-.22,lean=.06,hy=-.36,h=.55,t=.03/.01/1.545,px=1024,spp=48"     (then halved)
#   python portret/agent.py /tmp/hi rifle0.png "part=AgRifle,az=82,el=6,h=1.2,t=.12/0/.05,vt=Filmic,look=Medium_High_Contrast,ev=.5,amb=.35,key=1.2,alpha=1,px=1024,spp=32"     (then turned by 32 degrees, cut to its edges and shrunk to 256)

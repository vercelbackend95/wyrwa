# white signs of the smith for the buttons, the notices and the list of eliminations: python icons_smith.py
from PIL import Image,ImageDraw
import math,os
S=192;K=8;D=os.path.dirname(os.path.abspath(__file__))+'/../../Assets/Wyrwa/Resources/UI/ikony/'
def sign(n,f):
    m=Image.new('L',(S*K,S*K),0);d=ImageDraw.Draw(m);P=lambda p,v=255:d.polygon([(x*K,y*K) for x,y in p],fill=v);f(P,d);m=m.resize((S,S),Image.LANCZOS);i=Image.new('RGBA',(S,S),(255,255,255,0));i.putalpha(m);i.save(D+n+'.png')
def hammer(P,d):
    # on the diagonal: u along the haft towards the head, v across
    q=lambda u,v:(90+(u+v)*.7071,102+(-u+v)*.7071);B=lambda u0,u1,v0,v1,w=255,c=0:P([q(u0+c,v0),q(u1-c,v0),q(u1,v0+c),q(u1,v1-c),q(u1-c,v1),q(u0+c,v1),q(u0,v1-c),q(u0,v0+c)],w)
    B(-112,30,-8,8);B(-120,-104,-13,13,c=5)                                     # the haft and its pommel
    for u in(-92,-76,-60): P([q(u,-9),q(u+5,-9),q(u+13,9),q(u+8,9)],0)
    B(26,86,-40,40,c=5);B(20,92,-70,-46,c=9);B(20,92,46,70,c=9);B(86,98,-13,13,c=4) # block, two faces, the cap over the haft
    B(47,65,-26,26,0,9);B(52,60,-20,20,255,4)
def ingot(P,d):
    P([(34,100),(132,72),(168,92),(70,122)]);P([(28,108),(66,130),(60,168),(14,142)]);P([(74,130),(174,99),(184,134),(68,168)])      # top, end and side of the bar
    P([(74,103),(128,87.5),(140,94),(86,110)],0)
    for x,y,h,w in((56,58,42,15),(92,44,50,17),(128,40,40,14)):                # heat over it
        a=[(x+w*.55*math.sin(t*math.pi*1.5)-w*.5*(1-t)*(.35+t*1.3),y+h*(.5-t)) for t in[i/20 for i in range(21)]];b=[(x+w*.55*math.sin(t*math.pi*1.5)+w*.5*(1-t)*(.35+t*1.3),y+h*(.5-t)) for t in[i/20 for i in range(21)]];P(a+b[::-1])
for n,f in(('hammer',hammer),('ingot',ingot)): sign(n,f)

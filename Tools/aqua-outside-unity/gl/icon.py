# icon.py outdir: a ball of his water that lets out the jet, four rarities
import sys,math,numpy as np
out=sys.argv[1]; sys.argv=[sys.argv[0],'/home/user/w/out/hi']
import view; from pose import *
from PIL import Image
s=open('portrait.py').read(); exec(s[s.index('def ball('):s.index('palm=world(')])
tilt=math.radians(33); d=np.array([math.cos(tilt),math.sin(tilt),0]); q=np.array([-d[1],d[0],0])
def ribbon(a,b,w0,w1,n=60):
    V=[];U=[]
    for i in range(n): u=i/(n-1); p=a+(b-a)*u; w=(w0+(w1-w0)*u**.7)*(1+.06*math.sin(u*9)); k=min(1,u*14+.5)*min(1,(1-u)*5); V+=[p-q*w,p+q*w]; U+=[(u*3.2,-1,u,k),(u*3.2,1,u,k)]
    return np.array(V,'f4'),np.array(U,'f4'),np.array([t for z in range(0,2*n-2,2) for t in ((z,z+1,z+3),(z,z+3,z+2))],'i4')
R=view.Rig(512,512,2)
for i in range(4):
    c0=np.array([-.27,-.20,0]); r=.150+.008*i; meshes=[ball(c0,r,1.)]; g=np.random.default_rng(11)
    for k in range(9+3*i): an=g.uniform(-.95,.95); rr=g.uniform(.10,.30+.02*i); p=c0+d*.56; meshes.append(ball(p+(d*math.cos(an)+q*math.sin(an))*rr*.75+[0,0,g.uniform(-.1,.05)],g.uniform(.012,.034),0,.5,5+k,18))
    a=c0+d*r*.55+[0,0,.02]; V,U,I=ribbon(a,a+d*(.66+.02*i),.085+.012*i,.20+.028*i)
    def add(R,vals,VP):
        c=R.c; c.enable(c.BLEND); c.blend_func=(c.ONE,c.ONE_MINUS_SRC_ALPHA); c.disable(c.CULL_FACE); pr,k=R.setup('water_fwd',{**vals,'_Kind':[3.],'_Flow':[2.1+i*.37],'_SunCol':np.array(vals['_SunCol'])*3.6}); f=np.c_[V,np.ones(len(V))].astype('f4'); c.vertex_array(pr,[(c.buffer(f.tobytes()),'4f','i_p'),(c.buffer(U.tobytes()),'4f','i_uv')],c.buffer(I.tobytes())).render()
    im=R.shot(meshes,(.0,.0,-9),(.0,.0,0),fov=6.0,t=7.3,alpha=True,add=add,lamps=[(-1.5,1.4,-1.2,9,5,11,15),(1.4,1.2,-2.5,7,7,6,5)],key=.65,aqua={'_Surge':[.7],'_Rim':[.3]},toon={'_Rim':[.4]}).resize((256,256),Image.LANCZOS); im.save(f'{out}/strumien{i}.png')

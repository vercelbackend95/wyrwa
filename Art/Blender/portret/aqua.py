# Aqua's portraits, made with the game's own shaders outside Unity: python portrait.py menu|face out.png height parts_dir. Needs the files of Tools/aqua-outside-unity/gl next to it (view.py, pose.py) and the parts from parts.py (HI=1)
# portrait.py menu|face out.png H [dir]
import sys,math,numpy as np
what,out,H=sys.argv[1],sys.argv[2],int(sys.argv[3]); d=sys.argv[4] if len(sys.argv)>4 else '/home/user/w/out/lo'; sys.argv=[sys.argv[0],d]
import view,pose,sh; from pose import *
from PIL import Image
o=M(); T=Matrix.Translation; hip=Vector((0,0,.80)); E=lambda *a:Euler(a).to_matrix().to_4x4(); tw=-.22
o.add('QPelvis',T(hip)@E(.03,.02,tw*.4)); ch=T(hip+Vector((0,0,.06)))@E(-.04,.02,tw); o.add('QChest',ch); nk=ch@Vector((.015,0,.475)); hd=T(nk)@E(.03,.04,-.30 if what=='menu' else -.16); o.add('QHead',hd,up=True); r=hd.to_3x3()
o.add(bent('QHairA',-42),hang(hd@Vector((-.11,0,.34)),r@Vector((-1,.25,-.10))),up=True); o.add(bent('QHairB',38),hang(hd@Vector((-.12,0,.20)),r@Vector((-.75,.35,-.75))),up=True)
o.add(bent('QSashF',10),hang(hip+Vector((.118,0,.03)),(.14,-.05,-1))); o.add(bent('QSashB',-34),hang(hip+Vector((-.105,0,.035)),(-.30,.10,-1)))
for m,h,f in ((1,(0,-.09,-.04),(.10,-.23,.122)),(-1,(0,.09,-.04),(-.14,.22,.122))): h=hip+Vector(h);k,e=two(h,f,.35,.345,(1,-.45*m,.1)); fx=(1,-.35*m,0); o.add('QThigh',hang(h,k-h,fx),m); o.add('QShin',hang(k,e-k,fx),m); o.add('QFoot',T(e)@E(0,0,-.42*m),m)
near=Vector((.14,-.66,1.03)) if what=='menu' else Vector((.2,-.5,.8)); far=Vector((-.02,.57,1.20))
def look(f,p,pos): f=Vector(f).normalized(); p=Vector(p); p=(p-f*p.dot(f)).normalized(); return T(pos)@Matrix((f,p,f.cross(p))).transposed().to_4x4()
for m,w,R in ((1,near,look((.50,-.45,.55),(.2,-.3,1),near)),(-1,far,look((.15,.10,1),(0,1,0),far))):
    s=ch@Vector((0,-.232*m,.355)); e,q=two(s,w,.265,.27,(-.6,-.62*m,-.45)); o.add('QArm',hang(s,e-s),m); o.add('QFore',hang(e,q-e,(.4,0,1)),m); o.add('QHand',R,m)
bm=Matrix((Vector((-.10,.10,1)).normalized(),Vector((-.45,.9,-.1)),Vector((1,.45,.05)))); x=Vector((-.09,.14,1)).normalized(); zz=Vector((.86,-.5,0)); zz=(zz-x*zz.dot(x)).normalized(); o.add('QBoard',T(Vector((-.16,.56,.88)))@Matrix((x,zz.cross(x),zz)).transposed().to_4x4())
yaw=46; mesh=o.mesh(yaw); a=math.radians(yaw)
def world(p): p=np.array([p[0],p[2],p[1]]); return np.array([p[0]*math.cos(a)+p[2]*math.sin(a),p[1],-p[0]*math.sin(a)+p[2]*math.cos(a)])
def ball(ctr,rad,core=0.,foam=0.,seed=5.,n=64):
    """A ball of his water in the picture's space; core: the whirlpool turned towards the viewer."""
    th,ph=np.meshgrid(np.linspace(1e-3,math.pi-1e-3,n),np.linspace(0,2*math.pi,2*n+1),indexing='ij'); N=np.stack([np.sin(th)*np.cos(ph),np.cos(th),np.sin(th)*np.sin(ph)],-1).reshape(-1,3); w=2*n+1; q=np.arange((n-1)*w).reshape(n-1,w)[:,:-1].ravel(); T_=np.concatenate([np.c_[q,q+w,q+1],np.c_[q+1,q+w,q+w+1]])
    P=N*rad*(1+.03*np.sin(N[:,:1]*9+1)*np.sin(N[:,1:2]*7)); rot=np.stack([-N[:,2],N[:,1],N[:,0]],1); ref=np.where(np.abs(rot[:,1:2])<.9,[[0,1,0]],[[1,0,0]]); t0=np.cross(rot,ref); t0/=np.linalg.norm(t0,axis=1)[:,None]; tw=np.stack([t0[:,2],t0[:,1],-t0[:,0]],1); rest=rot*rad*(.075/rad if core else 1)+[0,.292 if core else 0,0]
    a_=1-core*np.clip((-N[:,2]-.1)*1.6,0,1); L=len(N); return dict(p=P+ctr,n=N,t=np.c_[tw,np.ones(L)],c=np.c_[np.tile([.09,.45,.66],(L,1)),a_],u0=np.tile([1.,3.05],(L,1)),u1=np.c_[np.full(L,2.12),np.full(L,foam)],u2=np.c_[rest,np.full(L,seed)],u3=rot,T0=np.zeros((0,3),np.int32),T1=T_)
palm=world(near+Vector((.09,-.03,.10)))
balls=[]
if what=='menu':
    c_=palm+np.array([.0,.155,0]); balls=[ball(c_,.115,1.)]; g=np.random.default_rng(3)
    for i in range(15): an=g.uniform(0,6.28); rd=g.uniform(.15,.27); balls.append(ball(c_+np.array([math.cos(an)*rd,math.sin(an)*rd*.8+.05,g.uniform(-.1,.1)]),g.uniform(.007,.021),0,.5,5+i,16))
def add(R,vals,VP): pass
lamps=[(-2.6,2.4,1.6,9,9,22,34),(2.4,1.6,1.9,9,30,14,5),(1.2,2.2,-3.2,9,10,8.5,6.5),(palm[0],palm[1]+.25,palm[2]-.35,2.2,.25,.95,1.1)]
if what=='menu': W=int(H*.8); R=view.Rig(W,H,2); im=R.shot([mesh]+balls,(-.02,1.12,-9),(-.02,1.055,0),fov=14.2,sky=1,t=7.3,lamps=lamps,alpha=True,add=add,aqua={'_Surge':[.35],'_Lift':[.34],'_Rim':[.7]},toon={'_Rim':[.9]},key=.5,ev=.0)
else: R=view.Rig(H,H,3); im=R.shot([mesh],(.09,1.50,-9),(.05,1.575,0),fov=4.3,sky=1,t=7.3,lamps=lamps[:3],alpha=True,aqua={'_Surge':[.2],'_Lift':[.34],'_Rim':[.7]},toon={'_Rim':[.9]},key=.42,ev=.0)
im.save(out); bg=Image.new('RGBA',im.size,(48,54,62,255)); bg.alpha_composite(im); bg.convert('RGB').save(out[:-4]+'_bg.png')

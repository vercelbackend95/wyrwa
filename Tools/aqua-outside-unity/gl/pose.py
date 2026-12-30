# quick poses of the parts in Blender space -> mesh for view.py
import numpy as np,math,sys
import bpy
from mathutils import Vector,Matrix,Euler
DIR=sys.argv[1] if len(sys.argv)>1 and '/' in sys.argv[1] else '/home/user/w/out/lo'
cache={}
def part(n):
    if n not in cache:
        z=np.load(f'{DIR}/{n}.npz'); cache[n]={k:z[k] for k in z}
    return cache[n]
def bent(n,ang,pw=1.):
    d=dict(part(n)); c=d['V'].copy(); N=d['N'].copy(); L=-c[:,2].min(); s=np.linspace(0,L,200); th=np.radians(ang)*(s/L)**pw; px=np.concatenate([[0],np.cumsum(np.sin(th[:-1])*np.diff(s))]); pz=-np.concatenate([[0],np.cumsum(np.cos(th[:-1])*np.diff(s))]); q=np.clip(-c[:,2],0,L); t=np.interp(q,s,th); X=np.interp(q,s,px); Z=np.interp(q,s,pz); u=np.maximum(c[:,2],0); x=c[:,0].copy(); c[:,0]=X+x*np.cos(t); c[:,2]=Z+x*np.sin(t)+u; nx,nz=N[:,0].copy(),N[:,2].copy(); N[:,0]=nx*np.cos(t)-nz*np.sin(t); N[:,2]=nx*np.sin(t)+nz*np.cos(t); d['pV'],d['pN']=c,N; return d
class M:
    def __init__(s): s.l=[]; s.seed=0
    def add(s,d,Mx,m=1,up=False):
        if isinstance(d,str): d=part(d)
        s.seed+=1.7; R=np.array(Mx.to_3x3()); T=np.array(Mx.translation); fl=np.array([1,m,1]); sw=lambda a:a[:,[0,2,1]]; V=d.get('pV',d['V'])*fl; N=d.get('pN',d['N'])*fl; n0=sw(d['N']); ref=np.where(np.abs(n0[:,1:2])<.9,[[0,1,0]],[[1,0,0]]); t0=np.cross(n0,ref); t0/=np.linalg.norm(t0,axis=1)[:,None]+1e-9; t0b=sw(t0)*fl
        water=d['u0'][d['T'][:,0],1]>=2.5; r=sw(d['V']); w=np.where(d['u0'][:,1]>=2.5,(2+s.seed)*(-1 if up else 1),2.); r2=r.copy(); r2[:,0]+=np.where(d['u0'][:,1]>=2.5,0,s.seed)
        T_=d['T'] if m<0 else d['T'][:,[0,2,1]]; T_=T_[:,[0,2,1]]
        s.l.append(dict(p=sw(V@R.T+T),n=sw(N@R.T),t=np.c_[sw(t0b@R.T),np.full(len(V),float(m))],c=d['C'],u0=d['u0'],u1=d['u1'],u2=np.c_[r2,w],u3=n0,T0=T_[~water],T1=T_[water]))
    def mesh(s,yaw=30):
        o={k:np.concatenate([x[k] for x in s.l]) for k in ('p','n','t','c','u0','u1','u2','u3')}; k=np.cumsum([0]+[len(x['p']) for x in s.l]); 
        for q in('T0','T1'): o[q]=np.concatenate([x[q]+k[i] for i,x in enumerate(s.l)])
        a=math.radians(yaw); R=np.array([[math.cos(a),0,math.sin(a)],[0,1,0],[-math.sin(a),0,math.cos(a)]]); 
        for q in('p','n'): o[q]=o[q]@R.T
        o['t']=np.c_[o['t'][:,:3]@R.T,o['t'][:,3:]]; return o
def two(p,c,l1,l2,pole):
    p,c,pole=Vector(p),Vector(c),Vector(pole);d=c-p;q=min(max(d.length,abs(l1-l2)+.01),l1+l2-.002);d.normalize();x=(l1*l1-l2*l2+q*q)/(2*q);w=pole-d*pole.dot(d);w.normalize();return p+d*x+w*math.sqrt(max(0,l1*l1-x*x)),p+d*q
def hang(p,z,x=(1,0,0)): k=-Vector(z).normalized();f=Vector(x);f=(f-k*f.dot(k)).normalized();s=k.cross(f);return Matrix.Translation(Vector(p))@Matrix((f,s,k)).transposed().to_4x4()
def stand(jet=False,board=True):
    o=M(); T=Matrix.Translation; hip=Vector((0,0,.80)); o.add('QPelvis',T(hip)@Euler((0,.02,0)).to_matrix().to_4x4()); ch=T(hip+Vector((0,0,.06)))@Euler((0,.06,-.16)).to_matrix().to_4x4(); o.add('QChest',ch); nk=ch@Vector((.015,0,.475)); hd=T(nk)@Euler((0,.05,.10)).to_matrix().to_4x4(); o.add('QHead',hd,up=True); r=hd.to_3x3()
    o.add(bent('QHairA',-45),hang(hd@Vector((-.11,0,.34)),r@Vector((-1,.1,-.10))),up=True); o.add(bent('QHairB',35),hang(hd@Vector((-.12,0,.20)),r@Vector((-.75,.1,-.85))),up=True)
    o.add(bent('QSashF',14),hang(hip+Vector((.115,0,.02)),(.18,0,-1))); o.add(bent('QSashB',-24),hang(hip+Vector((-.105,0,.03)),(-.18,0,-1)))
    for m,h,f in ((1,(0,-.09,-.04),(.17,-.16,.122)),(-1,(0,.09,-.04),(-.18,.16,.122))): h=hip+Vector(h);k,e=two(h,f,.35,.345,(1,-.25*m,.1)); fx=(1,-.15*m,0); o.add('QThigh',hang(h,k-h,fx),m); o.add('QShin',hang(k,e-k,fx),m); o.add('QFoot',T(e)@Euler((0,0,-.28*m)).to_matrix().to_4x4(),m)
    if jet: W=((1,Vector((.52,-.20,1.17)),(0,.0,.0)),(-1,Vector((.42,.12,1.10)),(.6,0,0)))
    else: W=((1,Vector((.30,-.42,1.02)),(-.5,-.35,.25)),(-1,Vector((.12,.46,.86)),(1.2,.5,0)))
    for m,w,rr in W: s=ch@Vector((0,-.232*m,.355)); e,q=two(s,w,.265,.27,(-.55,-.62*m,-.45)); o.add('QArm',hang(s,e-s),m); o.add('QFore',hang(e,q-e,(.4,0,1)),m); o.add('QHand',T(q)@Euler(rr).to_matrix().to_4x4(),m)
    if board: o.add('QBoard',ch@T(Vector((-.32,.04,.18)))@Matrix.Rotation(-math.radians(73),4,'Y')@Matrix.Rotation(.8,4,'X'))
    return o

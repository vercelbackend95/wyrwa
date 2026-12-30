"""Blood spray, thrown to the right from (0.12, 0.5). Strands thin out as they stretch and break into drops."""
import numpy as np,math
from scipy.ndimage import gaussian_filter,distance_transform_edt
from PIL import Image
R=768; S=256; rs=np.random.RandomState(11)
def lin(h): c=np.array([int(h[i:i+2],16)/255 for i in(1,3,5)]); return np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
srgb=lambda x:np.where(np.clip(x,0,1)<=.0031308,np.clip(x,0,1)*12.92,1.055*np.clip(x,0,1)**(1/2.4)-.055)
FR,DK=lin('#7A0F12')*1.25,lin('#3E0A0C')*1.3; O=np.array([.12,.5])
st=[]
for _ in range(30): a=rs.normal(.02,.31); st.append(dict(a=a,v=rs.uniform(.42,1.12)*(1-.35*abs(a)),r=rs.uniform(.0035,.0105),k=rs.uniform(6,13),p=rs.uniform(0,6.28),b=rs.normal(0,.10),n=0,t0=rs.uniform(0,.03),e=rs.uniform(.20,.48)))
nd=340; da=rs.normal(.02,.36,nd); dv=rs.beta(1.6,1.7,nd)*1.15+.10; dr=np.minimum(np.abs(rs.normal(0,.0024,nd))+.0012,.0078); dt0=rs.uniform(0,.05,nd); dl=rs.uniform(.5,1.0,nd)
grain=gaussian_filter(rs.randn(R,R),5,mode='wrap'); grain/=grain.std(); g2=gaussian_filter(rs.randn(R,R),2.6,mode='wrap'); g2/=g2.std()
yy,xx=np.mgrid[0:R,0:R]; X=(xx+.5)/R; Y=1-(yy+.5)/R
def put(F,x,y,r,s=1.,a=0.):
    q=r*2.1*s; i0,i1=max(0,int((x-q)*R)),min(R,int((x+q)*R)+2); j0,j1=max(0,int((1-y-q)*R)),min(R,int((1-y+q)*R)+2)
    if i1<=i0 or j1<=j0: return
    dx=X[j0:j1,i0:i1]-x; dy=Y[j0:j1,i0:i1]-y; u=(dx*math.cos(a)+dy*math.sin(a))/s; w=-dx*math.sin(a)+dy*math.cos(a); F[j0:j1,i0:i1]+=np.exp(-2.4*((u*u+w*w)/(r*r)-1))
C=np.zeros((2048,2048,4),np.float32); D=np.zeros_like(C); DR=2.0; GR=.34
def pos(a,v,t): k=(1-math.exp(-DR*t))/DR; return O[0]+math.cos(a)*v*k*1.9,O[1]+math.sin(a)*v*k*1.9-.5*GR*t*t
for f in range(64):
    t=(f+1)/64; F=np.zeros((R,R),np.float64)
    for s in st:
        q=t-s['t0']
        if q<=0: continue
        L=s['v']*(1-math.exp(-DR*q))/DR*1.9; w=min(s['r'],s['r']*math.sqrt(.10/max(L,.02)))*min(1,q*22); A=min(1.35,(q/s['e'])**2.2); m=int(26+L*520); fade=np.clip((1.02-t)/.42,0,1)**.6
        for u in np.linspace(.10+.55*min(1,q*1.6),1,m):    # the tail lets go of the wound
            r=w*(1.25-.55*u)*(1+A*math.cos(u*s['k']*6.283+s['p']+1.3*math.sin(u*9+s['p'])))*fade
            if r<.0009: continue
            a=s['a']+s['b']*u*u; x,y=pos(a,s['v']*u,q); put(F,x,y,r,1+.5*(1-A/1.35)+.25,a-GR*q*.5)
    for i in range(nd):
        q=t-dt0[i]
        if q<=0 or t>dl[i]: continue
        x,y=pos(da[i],dv[i],q); sp=dv[i]*math.exp(-DR*q); put(F,x,y,dr[i]*min(1,(dl[i]-t)/.16),1+1.5*sp,da[i]-GR*q*.5)
    if t<.34:      # the torn sheet of the first instants
        dx,dy=X-O[0],Y-O[1]; rr=np.hypot(dx,dy); an=np.arctan2(dy,dx); lead=.36*(1-math.exp(-6*t)); u=rr/np.maximum(lead*(1+.20*np.interp(an,np.linspace(-1.2,1.2,40),np.random.RandomState(3).randn(40)*.8)),.004)
        cut=-1.25+t*13+u*1.9; sh=(1-u)*4.5; sh=np.minimum(sh,(.62-np.abs(an-.02))*7); sh=np.minimum(sh,(u-(t-.10)*4)*5); F+=np.clip(np.minimum(sh,(grain*1.0+g2*.6-cut)*.9)+.6,0,1.5)
    a=np.clip((F-.72)/.42,0,1); a=a*a*(3-2*a); th=np.minimum(np.sqrt(np.clip(F-.6,0,None)),1.7); ed=distance_transform_edt(a>.35); ed=np.sqrt(np.minimum(ed,9)*2)+.45*gaussian_filter(grain,2)*np.clip(ed/9,0,1); h=gaussian_filter(ed,1.4)*1.15; th=np.clip(ed/3.2,0,1.3)
    gy,gx=np.gradient(h); n=np.stack([-gx,gy,np.ones_like(gx)],-1); n/=np.linalg.norm(n,axis=-1,keepdims=True); l1=np.array([-.45,.72,.53]); l1/=np.linalg.norm(l1); hv=l1+[0,0,1]; hv/=np.linalg.norm(hv); df=np.clip(n@l1,0,1); sp=np.clip(n@hv,0,1)**70; rim=(1-n[...,2])**2
    thick=np.clip(th/1.3,0,1)[...,None]; col=(FR*(1-thick)+DK*thick)*(.30+1.05*df[...,None]**1.6)+sp[...,None]*np.array([.55,.36,.33])+rim[...,None]*FR*.10
    big=np.concatenate([col*a[...,None],a[...,None],(df*a)[...,None],(sp*a)[...,None],(thick[...,0]*a)[...,None]],-1).reshape(S,3,S,3,-1).mean((1,3)); al=big[...,3]
    b=np.minimum.reduce([np.arange(S)[None].repeat(S,0),np.arange(S)[:,None].repeat(S,1),S-1-np.arange(S)[None].repeat(S,0),S-1-np.arange(S)[:,None].repeat(S,1)]); lim=np.clip((b-2)/8,0,1); wa=np.maximum(al,1e-4)[...,None]; col=np.where(al[...,None]>.004,big[...,:3]/wa,FR*.6); al=al*lim*np.clip((63-f)/5,0,1)
    y,x=divmod(f,8); sl=np.s_[y*S:y*S+S,x*S:x*S+S]; C[sl]=np.concatenate([srgb(col),al[...,None]],-1); D[sl]=np.concatenate([np.where(al[...,None]>.004,big[...,4:7]/wa,0.5),al[...,None]],-1)
im=lambda q:Image.fromarray((np.clip(q,0,1)*255+.5).astype(np.uint8),'RGBA'); im(C).save('sh/blood.png',optimize=True); im(D).save('sh/blood_maski.png',optimize=True)
k=(np.add.outer(np.arange(2048)//S,np.arange(2048)//S)%2)[...,None]; bg=np.where(k,lin('#6b625a'),lin('#8FB3B5')*.6); c=C[...,:3]; l=np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4); Image.fromarray((srgb(l*C[...,3:]+bg*(1-C[...,3:]))*255+.5).astype(np.uint8)).save('sh/blood_podglad.jpg',quality=90)

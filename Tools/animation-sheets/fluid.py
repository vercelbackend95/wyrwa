"""3D gas simulation -> 8x8 animation sheets (2048 px, straight alpha). usage: fluid.py fireball|smoke|breath N outdir"""
import sys,time,math,numpy as np,numba as nb
from scipy.fft import rfftn,irfftn
from scipy.ndimage import gaussian_filter,zoom
from PIL import Image
kind=sys.argv[1]; N=int(sys.argv[2]); out=sys.argv[3]; nb.set_num_threads(int(sys.argv[4]) if len(sys.argv)>4 else 4); TH=nb.get_num_threads()
NX,NZ=N,N; NY=max(48,N//2)//2*2            # x right, y depth (camera looks along +y), z up
F=nb.njit(parallel=True,fastmath=True,cache=True)
@F
def advect(q,u,v,w,dt,o):
    X,Y,Z=q.shape
    for i in nb.prange(X):
        for j in range(Y):
            for k in range(Z):
                x=i-dt*u[i,j,k]; y=j-dt*v[i,j,k]; z=k-dt*w[i,j,k]
                x=min(max(x,0.),X-1.001); y=min(max(y,0.),Y-1.001); z=min(max(z,0.),Z-1.001)
                a=int(x); b=int(y); c=int(z); fx=x-a; fy=y-b; fz=z-c
                o[i,j,k]=((q[a,b,c]*(1-fz)+q[a,b,c+1]*fz)*(1-fy)+(q[a,b+1,c]*(1-fz)+q[a,b+1,c+1]*fz)*fy)*(1-fx)+((q[a+1,b,c]*(1-fz)+q[a+1,b,c+1]*fz)*(1-fy)+(q[a+1,b+1,c]*(1-fz)+q[a+1,b+1,c+1]*fz)*fy)*fx
@F
def mac(q,f,b,u,v,w,dt,o):   # MacCormack correction, clamped to the neighbours it came from: keeps thin wisps
    X,Y,Z=q.shape
    for i in nb.prange(X):
        for j in range(Y):
            for k in range(Z):
                x=min(max(i-dt*u[i,j,k],0.),X-1.001); y=min(max(j-dt*v[i,j,k],0.),Y-1.001); z=min(max(k-dt*w[i,j,k],0.),Z-1.001); a=int(x); d=int(y); c=int(z)
                lo=1e9; hi=-1e9
                for p in range(2):
                    for r in range(2):
                        for s in range(2):
                            t=q[a+p,d+r,c+s]; lo=min(lo,t); hi=max(hi,t)
                o[i,j,k]=min(max(f[i,j,k]+.5*(q[i,j,k]-b[i,j,k]),lo),hi)
@F
def vort_(u,v,w,eps,dt):
    X,Y,Z=u.shape; a=np.zeros((X,Y,Z),np.float32); b=np.zeros((X,Y,Z),np.float32); c=np.zeros((X,Y,Z),np.float32); m=np.zeros((X,Y,Z),np.float32)
    for i in nb.prange(1,X-1):
        for j in range(1,Y-1):
            for k in range(1,Z-1):
                a[i,j,k]=.5*(w[i,j+1,k]-w[i,j-1,k]-v[i,j,k+1]+v[i,j,k-1]); b[i,j,k]=.5*(u[i,j,k+1]-u[i,j,k-1]-w[i+1,j,k]+w[i-1,j,k]); c[i,j,k]=.5*(v[i+1,j,k]-v[i-1,j,k]-u[i,j+1,k]+u[i,j-1,k]); m[i,j,k]=math.sqrt(a[i,j,k]**2+b[i,j,k]**2+c[i,j,k]**2)
    for i in nb.prange(2,X-2):
        for j in range(2,Y-2):
            for k in range(2,Z-2):
                gx=m[i+1,j,k]-m[i-1,j,k]; gy=m[i,j+1,k]-m[i,j-1,k]; gz=m[i,j,k+1]-m[i,j,k-1]; l=1/(math.sqrt(gx*gx+gy*gy+gz*gz)+1e-4); gx*=l; gy*=l; gz*=l
                u[i,j,k]+=dt*eps*(gy*c[i,j,k]-gz*b[i,j,k]); v[i,j,k]+=dt*eps*(gz*a[i,j,k]-gx*c[i,j,k]); w[i,j,k]+=dt*eps*(gx*b[i,j,k]-gy*a[i,j,k])
def vort(u,v,w,eps,dt): vort_(u,v,w,np.float32(eps*(N/96)**.75),np.float32(dt))
kx=(2*np.pi*np.fft.fftfreq(NX)).astype(np.float32)[:,None,None]; ky=(2*np.pi*np.fft.fftfreq(NY)).astype(np.float32)[None,:,None]; kz=(2*np.pi*np.fft.rfftfreq(NZ)).astype(np.float32)[None,None,:]; k2=kx*kx+ky*ky+kz*kz; k2[0,0,0]=1
def project(u,v,w,s=None):
    U,V,W=[rfftn(q,workers=TH) for q in(u,v,w)]; d=1j*(kx*U+ky*V+kz*W)
    if s is not None: d-=rfftn(s,workers=TH)
    p=d/k2                                     # laplace(phi)=div-s  ->  u += i k p
    return [irfftn(q+1j*k_*p,s=u.shape,workers=TH).astype(np.float32) for q,k_ in((U,kx),(V,ky),(W,kz))]
rs=np.random.RandomState({'fireball':7,'smoke':21,'breath':5}[kind])
def noise(sig):   # sig as a share of the cell
    q=gaussian_filter(rs.randn(NX,NY,NZ).astype(np.float32),sig*N,mode='wrap'); return q/q.std()
gx,gy,gz=np.meshgrid((np.arange(NX)+.5)/N-.5,(np.arange(NY)+.5)/N-.5*NY/N,(np.arange(NZ)+.5)/N-.5,indexing='ij',sparse=True); gx,gy,gz=[q.astype(np.float32) for q in(gx,gy,gz)]
Z0=lambda:np.zeros((NX,NY,NZ),np.float32)
u,v,w,D,T=Z0(),Z0(),Z0(),Z0(),Z0(); t1,t2,t3=Z0(),Z0(),Z0(); NF=noise(.035)*.6+noise(.014)*.5; NL=noise(.09)
def move(q,dt,sharp=True):
    advect(q,u,v,w,dt,t1)
    if not sharp: return t1.copy()
    advect(t1,u,v,w,-dt,t2); mac(q,t1,t2,u,v,w,dt,t3); return t3.copy()
edge=np.clip((.5-np.abs(gx))/.10,0,1)*np.clip((.5-np.abs(gz))/.10,0,1); edge=np.asarray(edge*edge*(3-2*edge),np.float32)     # keeps the cell border empty
if kind=='fireball': e_=np.clip((.485-np.sqrt(gx**2+gz**2))/.13,0,1); edge=np.broadcast_to(e_*e_*(3-2*e_),(NX,1,NZ)).astype(np.float32)
if kind=='breath': e_=np.clip((.5-gx)/.16,0,1)*np.clip((.5-np.abs(gz))/.12,0,1); edge=(e_*e_*(3-2*e_)).astype(np.float32)
@F
def march(D,T,lx,lz,so,sd,ht):   # orthographic: front to back absorption, own shadow, hidden heat
    X,Y,Z=D.shape; L=np.zeros((X,Y,Z),np.float32); O=np.zeros((X,Z,5),np.float32)
    n=max(1,int(X*.02))
    for i in nb.prange(X):
        for j in range(0,Y,2):
            for k in range(Z):
                s=0.
                if D[i,j,k]>.003:
                    for q in range(1,15):
                        a=int(i+lx*q*n); b=int(j-.45*q*n); c=int(k+lz*q*n)
                        if a<0 or a>=X or b<0 or b>=Y or c<0 or c>=Z: break
                        s+=D[a,b,c]
                L[i,j,k]=math.exp(-s*n*sd); L[i,j+1,k]=L[i,j,k]
    for i in nb.prange(X):
        for k in range(Z):
            t=1.; hh=0.; hw=0.; li=0.; h1=0.
            for j in range(Y):
                d=D[i,j,k]
                if d<.002: continue
                a=1-math.exp(-d*so); g=t*a; li+=g*L[i,j,k]; q=T[i,j,k]; hh+=g*q; h1+=t*max(0.,q-.25)*ht; t*=1-a
                if t<.004: break
            O[i,k,0]=1-t; O[i,k,1]=hh; O[i,k,2]=li; O[i,k,3]=h1
    return O
frames=[]
def shoot(so,sd,ht):
    O=march(np.ascontiguousarray(D),np.ascontiguousarray(T),-.62,.70,so*192/N,sd*192/N,ht*192/N); frames.append(O[:,::-1].transpose(1,0,2).copy())
t0=time.time()
if kind=='fireball':
    SUB=3; r=np.sqrt(gx**2+gy**2+(gz+.03)**2); ball=np.clip((.125+.004*NL+.020*NF-r)/.03,0,1).astype(np.float32); D=ball*1.6; T=ball*np.clip(1.10+.36*NF+.10*NL,.5,1.6); dirn=1+.07*NL+.42*NF
    for q,g in((u,gx),(v,gy),(w,gz)): q+= (g/(r+.02)*ball*dirn*N*.057)
    for f in range(64):
        for s in range(SUB):
            q=f+s/SUB; dt=1/SUB
            src=np.maximum(T-.35,0)*(1+.5*NF)*(1.05*math.exp(-q/2.6)+.05*math.exp(-q/14)); w+=dt*N*(.0004+.0011*min(1,q/14))*(T*1.0+D*.16)
            vort(u,v,w,.75*math.exp(-q/20)+.16,dt); u,v,w=project(u,v,w,src.astype(np.float32))
            D,T=move(D,dt),move(T,dt); nu=[move(x,dt,False) for x in(u,v,w)]; k=.86 if q<12 else .955; u,v,w=[x*k**dt for x in nu]
            T*=np.float32(.968**dt); T-=np.float32(dt)*(.004+.010*min(1,q/10))*np.clip(1-.75*np.roll(NF,int(q*.4),2),.1,2.4)+np.float32(dt*.030)*np.clip(.6-D,0,1); np.maximum(T,0,out=T)
            D*=np.float32((.992 if q<20 else .965 if q<40 else .91)**dt); D-=np.float32(dt*.0045*max(0,min(1,(q-22)/14)))*(1+.8*NF); np.maximum(D,0,out=D); D*=1-(1-edge)*.25; T*=1-(1-edge)*.25
        shoot(.13,.060,.010)
elif kind=='smoke':
    SUB=4
    for f in range(64):
        for s in range(SUB):
            q=f+s/SUB; dt=2/SUB; on=max(0,min(1,(32-q)/12)); sx=.035*math.sin(q*.31)+.02*math.sin(q*.83+1); rr=np.sqrt((gx-sx*.55)**2+(gy-.02*math.sin(q*.5))**2+((gz+.40)*1.1)**2); bl=np.clip((.020+.006*np.roll(NF,int(q*5),2)-rr)/.014,0,1).astype(np.float32)
            D+=(bl*np.maximum(1.5*on-D,0)*.7); T+=bl*(1.*on)*.35; w+=bl*N*.030*on; u+=bl*N*.014*math.sin(q*.47+.6)*on; v+=bl*N*.006*math.sin(q*.61)*on; u+=NL*D*N*.0004; w+=dt*N*.0085*T+dt*N*.0009*D
            vort(u,v,w,.42,dt); u,v,w=project(u,v,w); D,T=move(D,dt),move(T,dt); nu=[move(x,dt,False) for x in(u,v,w)]; u,v,w=[x*.992**dt for x in nu]
            T*=np.float32(.982**dt); D*=np.float32((.997 if q<30 else .988 if q<50 else .955)**dt); D*=1-(1-edge)*.3
        shoot(.30,.08,.0)
else:
    SUB=4; Tt=64+16+8            # 16 start, 32 loop (blended with the 8 frames before it), 16 end
    keep=[]
    for f in range(88):
        for s in range(SUB):
            q=f+s/SUB; dt=1/SUB; on=1. if f<72 else max(0,1-(q-72)/2.5); P=N*.085
            rr=np.sqrt((gy)**2+(gz)**2); wob=np.roll(NF,(int(q*37)%NX,int(q*13)%NY,int(q*23)%NZ),(0,1,2)); mouth=(np.clip((.034+.012*wob-rr)/.012,0,1)*(gx<-.445)).astype(np.float32); m=mouth*on
            D+=m*np.maximum(1.5-D,0); T+=m*np.maximum(1.35-T,0); fan=1+.35*wob; pul=1+.18*math.sin(q*1.9)+.12*math.sin(q*3.7)
            u+=m*(P*pul*fan-u); w+=m*(P*(.22*np.sin(q*2.3+gz*60)+.30*np.roll(wob,17,2)+gz*9)-w); v+=m*(P*(.3*np.roll(wob,29,0)+gy*7)-v)
            src=np.maximum(T-.3,0)*.20*(1+.6*wob); w+=dt*N*.0010*T
            vort(u,v,w,.55,dt); u,v,w=project(u,v,w,src.astype(np.float32)); D,T=move(D,dt),move(T,dt); nu=[move(x,dt,False) for x in(u,v,w)]; u,v,w=[x*.965**dt for x in nu]
            T*=np.float32(.955**dt); T-=np.float32(dt*.008)+np.float32(dt*.03)*np.clip(.4-D,0,1); np.maximum(T,0,out=T); D*=np.float32((.945 if f<72 else .90)**dt); D*=1-(1-edge)*.3; T*=1-(1-edge)*.3
        shoot(.11,.04,.012)
    a=frames; mix=lambda x,y,k:x*(1-k)+y*k
    loop=[a[40+i] if i<24 else mix(a[40+i],a[8+i],(i-23)/9) for i in range(32)]                       # frame 47 runs into frame 16
    frames=[a[i] if i<11 else mix(a[i],a[24+i],(i-10)/6) for i in range(16)]+loop+[a[72+i] if i>4 else mix(loop[i],a[72+i],(i+1)/6) for i in range(16)]
print('sim',round(time.time()-t0,1),'s',len(frames)); np.save(f'{out}/{kind}_{N}.npy',np.asarray(frames,np.float32))

"""Smoke thread: a veil of tracer particles carried by turning air. Same output layout as fluid.py"""
import numpy as np,numba as nb,sys
from scipy.ndimage import gaussian_filter
S=512; G=64; rs=np.random.RandomState(4)
def field(sig):
    a=[gaussian_filter(rs.randn(G,G,G),sig,mode='wrap') for _ in range(3)]; d=lambda q,k:(np.roll(q,-1,k)-np.roll(q,1,k))*.5
    c=np.stack([d(a[2],1)-d(a[1],2),d(a[0],2)-d(a[2],0),d(a[1],0)-d(a[0],1)],-1); return (c/c.std()).astype(np.float32)
F1,F2,F3=field(5.),field(2.6),field(1.5)
@nb.njit(fastmath=True)
def samp(F,x,y,z):
    x=x%G; y=y%G; z=z%G; a=int(x)%G; b=int(y)%G; c=int(z)%G; fx=x-int(x); fy=y-int(y); fz=z-int(z); a1=(a+1)%G; b1=(b+1)%G; c1=(c+1)%G; o=np.zeros(3,np.float32)
    for k in range(3): o[k]=((F[a,b,c,k]*(1-fz)+F[a,b,c1,k]*fz)*(1-fy)+(F[a,b1,c,k]*(1-fz)+F[a,b1,c1,k]*fz)*fy)*(1-fx)+((F[a1,b,c,k]*(1-fz)+F[a1,b,c1,k]*fz)*(1-fy)+(F[a1,b1,c,k]*(1-fz)+F[a1,b1,c1,k]*fz)*fy)*fx
    return o
@nb.njit(parallel=True,fastmath=True)
def step(P,T,t,dt,F1,F2,F3):
    for i in nb.prange(len(P)):
        a=t+dt-T[i]
        if a<=0: continue
        dq=min(dt,a); x,y,z=P[i]; h=min(1.,max(0.,(z-.05)/.55)); g=.0008+.0070*h**1.1
        u=samp(F1,x*52+7,y*52,z*52-t*.42)*g*.75; v=samp(F2,x*60+t*.05,y*60+9,z*60-t*.62)*g*1.1*h; w=samp(F3,x*64,y*64+t*.03,z*64-t*.7)*g*.8*h
        up=.0200*(1-.42*h)
        P[i,0]+=dq*(u[0]+v[0]+w[0]-(x-.5)*.004); P[i,1]+=dq*(u[1]+v[1]+w[1]); P[i,2]+=dq*(up+(u[2]+v[2])*.3)
@nb.njit(fastmath=True)
def splat(P,T,t,o,n):
    for i in range(len(P)):
        a=t-T[i]
        if a<=0: continue
        x=P[i,0]*S-.5; z=(1-P[i,2])*S-.5
        if x<1 or z<1 or x>=S-2 or z>=S-2: continue
        k=min(n-1,int(a/52*n)); q=min(1.,a/5)*max(0.,1-(a/62)**2)*min(1.,(T[i]+1)/9)*min(1.,(38-T[i])/9); j=int(x); l=int(z); fx=x-j; fz=z-l
        o[k,l,j]+=q*(1-fx)*(1-fz); o[k,l,j+1]+=q*fx*(1-fz); o[k,l+1,j]+=q*(1-fx)*fz; o[k,l+1,j+1]+=q*fx*fz
M=1400000; T=np.sort(rs.uniform(-1.,38,M)).astype(np.float32); th=rs.uniform(-1,1,M); P=np.zeros((M,3),np.float32)
nar=np.clip((T+1.5)/10,.12,1)**.8*np.clip((39.5-T)/8,.15,1); P[:,0]=.5+.022*th*nar+.012*np.sin(T*.55)+.004*np.sin(T*1.7); P[:,1]=.020*nar*np.cos(th*2.2)+rs.normal(0,.0008,M); P[:,2]=.055
P[T<0]=np.where(True,P[T<0],0); fr=[]
for f in range(64):
    for s in range(3): step(P,T,np.float32(f+s/3),np.float32(1/3),F1,F2,F3)
    n=6; o=np.zeros((n,S,S),np.float32); splat(P,T,f+1.,o,n); d=sum(gaussian_filter(o[k],.6+k*.55) for k in range(n))/M*S*S
    d=d.reshape(256,2,256,2).mean((1,3)); soft=gaussian_filter(d,1.2); gy,gx=np.gradient(gaussian_filter(d,2.)); al=1-np.exp(-d*.115); al*=.9
    li=np.clip(.62+(-gx*.62*-1+gy*.70*1)*1.1/(.25+soft),0,1); fr.append(np.stack([al,al*0,al*li,al*0,al*0],-1))
np.save('sh/smoke_256.npy',np.asarray(fr,np.float32))

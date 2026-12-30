"""frames -> colour sheet, data sheet, preview"""
import sys,numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
kind,src,out=sys.argv[1:4]; S=256
A=np.load(src); assert len(A)==64,len(A)
def lin(h): h=h.lstrip('#'); c=np.array([int(h[i:i+2],16)/255 for i in(0,2,4)]); return np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
def srgb(x): x=np.clip(x,0,1); return np.where(x<=.0031308,x*12.92,1.055*x**(1/2.4)-.055)
def rs(im):
    if im.shape[0]==S: return im
    return np.stack([np.asarray(Image.fromarray(im[...,c]).resize((S,S),Image.LANCZOS)) for c in range(im.shape[2])],-1)
yy,xx=np.mgrid[0:S,0:S]; b=np.minimum.reduce([xx,yy,S-1-xx,S-1-yy]).astype(np.float32); lim=np.clip((b-3)/12,0,1)
if kind=='breath': lim=np.clip((np.minimum.reduce([yy,S-1-yy,S-1-xx])-3)/12.,0,1)*np.clip((xx-1)/3.,0,1)
smoke={'fireball':('#1d1714','#75665a'),'smoke':('#4a4442','#b9ada0'),'breath':('#241c19','#6f5f54')}[kind]; k0,k1=lin(smoke[0]),lin(smoke[1])
C=np.zeros((S*8,S*8,4),np.float32); M=np.zeros_like(C); m_=[]
for f in range(64):
    q=rs(A[f]); end={'fireball':52,'smoke':52,'breath':58}[kind]; fd=np.clip((63.0-f)/(63-end),0,1)**.8; q[...,[0,1,2,3]]*=fd; al=np.clip(q[...,0],0,1)*lim; w=np.maximum(q[...,0],1e-3); heat=np.clip(q[...,1]/w,0,1.4); li=np.clip(q[...,2]/w,0,1); glow=np.clip(q[...,3],0,3)*lim
    if kind=='fireball':      # creases between the lobes burn darker and redder; the finest combed noise is calmed
        soft=lambda x,s: gaussian_filter(x*al,s)/np.maximum(gaussian_filter(al,s),1e-3); heat=soft(heat,.75); d1=heat/np.maximum(soft(heat,14),.05); d2=li/np.maximum(soft(li,18),.05); heat=heat*np.clip(d1,.55,1.25)**1.3*np.clip(.45+.55*d2,.6,1.2)
    h=np.clip(heat*(.86 if kind=="fireball" else .88),0,1.1); 
    burn=np.stack([3.3*h**1.25*np.clip(h*3,0,1),1.75*h**2.9,.85*h**6],-1); base=k0+(k1-k0)*(.12+.88*li)[...,None]**1.1
    if kind=='smoke': burn*=0
    # fire that shines through its own smoke adds light and cover
    if kind!='smoke': al=np.clip(1-(1-al)*np.exp(-glow*.9),0,1)
    col=base*(1-np.clip(h*1.3,0,1))[...,None]**2+burn; hi=col.max(-1,keepdims=True); col=np.where(hi>.8,col*(.8+.2*(1-np.exp(-(hi-.8)*1.1)))/np.maximum(hi,1e-6)+np.clip(hi-1.6,0,1.4)*.10,col)
    y,x=divmod(f,8); sl=np.s_[y*S:y*S+S,x*S:x*S+S]
    # bleed colour outwards so that filtering and mip levels show no dark rim
    wa=al[...,None]; bl=sum(gaussian_filter(col*wa,(s,s,0)) for s in(2,8,30)); bw=sum(gaussian_filter(wa,(s,s,0)) for s in(2,8,30)); fill=bl/np.maximum(bw,1e-6); col=np.where(wa>.02,col,fill)
    C[sl]=np.concatenate([srgb(col),al[...,None]],-1); M[sl]=np.stack([np.clip(h/1.15,0,1),li,np.clip(q[...,0],0,1)*lim,al],-1); m_.append(al.mean())
Image.fromarray((np.clip(C,0,1)*255+.5).astype(np.uint8),'RGBA').save(f'{out}/{kind}.png',optimize=True); Image.fromarray((np.clip(M,0,1)*255+.5).astype(np.uint8),'RGBA').save(f'{out}/{kind}_maski.png',optimize=True)
bg=np.zeros((S*8,S*8,3),np.float32); bg[:]=lin('#26262C'); bg[:, :]=np.where((np.add.outer(np.arange(S*8)//S,np.arange(S*8)//S)%2)[...,None],bg,lin('#8FB3B5')*.6); i=C[...,:3]; l=np.where(i<=.04045,i/12.92,((i+.055)/1.055)**2.4); p=l*C[...,3:]+bg*(1-C[...,3:])
Image.fromarray((srgb(p)*255+.5).astype(np.uint8)).save(f'{out}/{kind}_podglad.jpg',quality=90); print(kind,'coverage',np.round(m_[::8],3),'edge alpha',max(C[::S,:,3].max(),C[S-1::S,:,3].max()))

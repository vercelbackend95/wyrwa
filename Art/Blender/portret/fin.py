# slight glow around the ember parts, premultiplied handling, and clean alpha edges
import cv2,sys,numpy as np
i=cv2.imread(sys.argv[1],-1);print(i.shape,i.dtype)
s=65535. if i.dtype==np.uint16 else 255.
i=i.astype(np.float32)/s;c,a=i[...,:3],i[...,3:]
b,g,r=c[...,0],c[...,1],c[...,2]
m=np.clip((r-.78)*5,0,1)*np.clip((r-b-.35)*4,0,1)
H=i.shape[0]
gl=sum(w*cv2.GaussianBlur(c*m[...,None]*a,(0,0),H*k) for w,k in((.5,.004),(.45,.012)))
p=c*a;p=1-(1-p)*(1-np.clip(gl,0,1)*np.minimum(1,a+.0))      # only on the body: no halo outside the outline
c=np.where(a>1e-3,p/np.maximum(a,1e-3),0)
u8=(np.clip(c,0,1)*255+.5).astype(np.uint8)
mask=(a[...,0]>.02).astype(np.uint8)                          # bleed colour under transparent pixels, so filtering makes no dark rim
k=np.ones((3,3),np.uint8);x=u8*mask[...,None]
for _ in range(12):
    d=cv2.dilate(x,k);nm=cv2.dilate(mask,k);n=(nm==1)&(mask==0);x[n]=d[n];mask=nm
cv2.imwrite(sys.argv[2],np.dstack([x,(a[...,0]*255+.5).astype(np.uint8)]),[9 and cv2.IMWRITE_PNG_COMPRESSION,9])

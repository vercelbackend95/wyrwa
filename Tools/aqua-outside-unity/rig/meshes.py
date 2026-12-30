import numpy as np,glob,os,struct
for f in glob.glob('/home/user/w/out/lo/*.npz'):
    z=np.load(f); sw=lambda a:np.c_[-a[:,0],a[:,2],-a[:,1]].astype(np.float32); n=len(z['V']); T=z['T'].astype(np.int32)
    open('/home/user/w/out/mesh/'+os.path.basename(f)[:-4]+'.mesh','wb').write(struct.pack('ii',n,len(T))+sw(z['V']).tobytes()+sw(z['N']).tobytes()+z['C'].astype(np.float32).tobytes()+z['u0'].astype(np.float32).tobytes()+z['u1'].astype(np.float32).tobytes()+T.tobytes())

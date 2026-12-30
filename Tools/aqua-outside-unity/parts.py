# parts.py out_dir [names]: builds parts in parallel processes and dumps them as npz
import sys,os,time,subprocess
if sys.argv[1]!='-one':
    out=sys.argv[1]; os.makedirs(out,exist_ok=True); names=sys.argv[2].split(',') if len(sys.argv)>2 else 'QHead QChest QPelvis QHairA QHairB QSashF QSashB QArm QFore QHand QThigh QShin QFoot QBoard'.split()
    run=[];q=list(names);bad=0
    while q or run:
        while q and len(run)<4: n=q.pop(0); run.append((n,subprocess.Popen([sys.executable,__file__,'-one',out,n],stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True)))
        for r in run[:]:
            if r[1].poll() is not None: run.remove(r); t=r[1].stdout.read(); print(r[0],[l for l in t.splitlines() if 'PART' in l or 'TIME' in l] if r[1].returncode==0 else t[-1500:],flush=True)
        time.sleep(.1)
    sys.exit()
out,n=sys.argv[2:4]; t=time.time()
import bpy; sys.path.append(os.path.join(bpy.utils.resource_path('LOCAL'),'python/lib/python3.13/site-packages')); sys.path.insert(0,os.environ.get('SRC','/home/user/w/Game/Art/Blender')); sys.argv=['b','-P','m_aqua.py','--']
import numpy as np, m_aqua as Q
o=Q.PARTS[n](); me=o.data; me.calc_loop_triangles(); L=len(me.loops)
def get(c,a,k,t=np.float32): r=np.empty(len(c)*k,t); c.foreach_get(a,r); return r.reshape(-1,k)
li=get(me.loops,'vertex_index',1,np.int32)[:,0]; V=get(me.vertices,'co',3); N=get(me.corner_normals,'vector',3); C=get(me.color_attributes['Col'].data,'color',4); u0=get(me.uv_layers['Line'].data,'uv',2); u1=get(me.uv_layers['Mat'].data,'uv',2); T=get(me.loop_triangles,'loops',3,np.int32)
np.savez(f'{out}/{n}.npz',V=V[li],N=N,C=C,u0=u0,u1=u1,T=T); print('TIME',round(time.time()-t,1))

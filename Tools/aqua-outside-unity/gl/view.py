# renders posed meshes with the game's own shaders. as a module: Rig().shot(mesh dict, ...)
import json,re,os,numpy as np,moderngl
from PIL import Image
from scipy.ndimage import gaussian_filter
D=os.path.dirname(os.path.abspath(__file__))+'/o/'
lin=lambda c:np.where(np.asarray(c)<=.04045,np.asarray(c)/12.92,((np.asarray(c)+.055)/1.055)**2.4)
def noise():
    f=D+'noise.npy'
    if os.path.exists(f): return np.load(f)
    S=512; lat=np.random.RandomState(9).rand(128,128); u=np.arange(S)/S; X,Y=np.meshgrid(u,u)
    def V(x,y,per): xi=x.astype(int); yi=y.astype(int); fx=x-xi; fy=y-yi; fx=fx*fx*(3-2*fx); fy=fy*fy*(3-2*fy); x1=(xi+1)%per; y1=(yi+1)%per; xi=xi%per; yi=yi%per; l=lambda a,b,t:a+(b-a)*t; return l(l(lat[yi,xi],lat[yi,x1],fx),l(lat[y1,xi],lat[y1,x1],fx),fy)
    a=0; 
    for o in range(6): f_=4*2**o; n=V(X*f_,Y*f_,f_); a=a+(n if o==0 else np.abs(n*2-1)/(1<<o))
    b=V(X*16,Y*16,16)*.5+V(X*32,Y*32,32)*.35+V(X*64,Y*64,64)*.3+V(X*128,Y*128,128)*.15
    nm=lambda q:(q-q.min())/(q.max()-q.min()); a=nm(a); b=nm(b); dx=np.roll(a,-1,1)-np.roll(a,1,1); dy=np.roll(a,-1,0)-np.roll(a,1,0)
    r=(np.clip(np.stack([a,b,.5-dx*10,.5-dy*10],-1),0,1)*255+.5).astype(np.uint8); np.save(f,r); return r
class Rig:
    def __init__(s,W,H,ss=2):
        s.W,s.H,s.ss=W,H,ss; c=s.c=moderngl.create_context(standalone=True,backend='egl',require=430); w,h=W*ss,H*ss; s.col=c.texture((w,h),4,dtype='f2'); s.fb=c.framebuffer([s.col],c.depth_texture((w,h))); s.P={}; s.J={}
        n=noise(); s.nt=c.texture((512,512),4,n.tobytes()); s.nt.filter=(moderngl.LINEAR_MIPMAP_LINEAR,moderngl.LINEAR); s.nt.build_mipmaps(); s.white=c.texture((1,1),4,bytes([255]*4))
        s.bgp=c.program(vertex_shader='#version 430\nout vec2 u;void main(){u=vec2(gl_VertexID&1,gl_VertexID>>1)*2.;gl_Position=vec4(u*2-1,.9999,1);}',fragment_shader='#version 430\nin vec2 u;out vec4 o;uniform vec3 a,b;void main(){o=vec4(mix(a,b,u.y),1);}')
    def prog(s,n):
        if n in s.P: return s.P[n]
        B={('v','_Global'):0,('f','_Global'):2,('v','UnityPerMaterial'):1,('f','UnityPerMaterial'):3}
        def fx(t,k): return re.sub(r'layout\(binding = \d+, std140\) uniform (\w+)',lambda m:f'layout(binding = {B[(k,m[1])]}, std140) uniform {m[1]}{k.upper()}',t)
        p=s.c.program(vertex_shader=fx(open(D+n+'.vert').read(),'v'),fragment_shader=fx(open(D+n+'.frag').read(),'f')); s.P[n]=p; s.J[n]=[]
        for k,e in (('v','vert'),('f','frag')):
            j=json.load(open(D+f'{n}.{e}.json'))
            for u in j.get('ubos',[]): s.J[n].append((B[(k,u['name'].replace('$','_'))],u['block_size'],[(m['name'],m['offset'],m['type']) for m in j['types'][u['type']]['members']]))
        return p
    def setup(s,n,vals):
        p=s.prog(n); keep=[]
        for b,size,ms in s.J[n]:
            d=bytearray(size)
            for nm,o,t in ms:
                if nm in vals: a=np.asarray(vals[nm],np.int32 if t=='int' else np.float32).tobytes(); d[o:o+len(a)]=a
            bu=s.c.buffer(bytes(d)); bu.bind_to_uniform_block(b); keep.append(bu)
        for m in p:
            if m.startswith('SPIRV_Cross_Combined'): i=1 if '_FxNoise' in m else 2 if '_SheetSpray' in m else 3 if '_SheetWisp' in m else 0; (s.nt if i==1 else s.sheet(i) if i else s.white if s.sky else s.black).use(i); p[m].value=i
        return p,keep
    black=None; tx={}
    def sheet(s,i):
        if i not in s.tx: im=Image.open('/mnt/user-data/uploads/Game/Assets/Wyrwa/Resources/Art/Fx/fx_%s.png'%('spray' if i==2 else 'wisp')).convert('RGBA').transpose(Image.FLIP_TOP_BOTTOM); t=s.c.texture(im.size,4,im.tobytes()); t.filter=(moderngl.LINEAR_MIPMAP_LINEAR,moderngl.LINEAR); t.build_mipmaps(); s.tx[i]=t
        return s.tx[i]
    def shot(s,meshes,cam,look,fov=30,sky=1,t=10.,team=0,lamps=(),aqua={},toon={},bg=None,add=None,pre=None,alpha=False,key=1.,ev=0.):
        """meshes: list of dict(p,n,t,c,u0,u1,u2,u3 arrays; T0 toon triangles, T1 water triangles). add(rig,vals,VP): extra drawing."""
        c=s.c; W,H=s.W*s.ss,s.H*s.ss; s.sky=sky>.5
        if s.black is None: s.black=c.texture((1,1),4,bytes([0]*4))
        cam=np.array(cam,float); f=np.array(look,float)-cam; f/=np.linalg.norm(f); r=np.cross([0,1,0],f); r/=np.linalg.norm(r); up=np.cross(f,r); V=np.eye(4); V[0,:3]=r; V[1,:3]=up; V[2,:3]=f; V[:3,3]=-V[:3,:3]@cam; g=1/np.tan(np.radians(fov/2)); a,b=.3,320.
        Pm=np.array([[g*H/W,0,0,0],[0,g,0,0],[0,0,(b+a)/(b-a),-2*b*a/(b-a)],[0,0,1,0]]); VP=Pm@V; sd=np.array([-.428,.719,-.547]); LP=np.zeros((12,4),np.float32); LC=np.zeros((12,4),np.float32)
        for i,l in enumerate(lamps): LP[i]=l[:4]; LC[i,:3]=l[4:7]
        cloth=[(.20,.60,.95),(.95,.17,.15)][team]; vals=dict(_VP=VP.T,_WorldSpaceCameraPos=cam,_Time=[t/20,t,t*2,t*3],_SunDir=[*sd,0],_SunCol=np.array([*lin([1,.788,.541]),0])*4.2*(.95 if sky else 0)*key,_LampN=[len(lamps)],_LampP=LP,_LampC=LC,_Darkness=[1.],_Feet=np.zeros((4,4)),
            _Team=[*lin(cloth),1],_Flash=[1,1,1,0],_Tint=[1]*4,_Line=[.022],_LineColor=[*lin([.018,.032,.055]),1],_Rim=[1.15],_Heat=[1.],_Lift=[.16],_Glow=[0.],_Far=[0.],_Sign=[0.],_Hex=[0.])
        s.fb.use(); c.clear(0,0,0,0,depth=1); c.enable(c.DEPTH_TEST); c.disable(c.BLEND); c.disable(c.CULL_FACE)
        k=bg or (((.26,.38,.40),(.50,.62,.62)) if sky else ((.020,.022,.025),(.035,.04,.045))); s.bgp['a'].value,s.bgp['b'].value=k; alpha or c.vertex_array(s.bgp,[]).render(c.TRIANGLES,3); c.enable(c.CULL_FACE)
        if pre: pre(s,vals,VP)
        for m in meshes:
            full=np.concatenate([m['p'],np.ones((len(m['p']),1))],1); arr=dict(p=full,n=m['n'],t=m['t'],c=m['c'],u0=m['u0'],u1=m['u1'],u2=m['u2'],u3=m['u3']); bs={q:c.buffer(np.ascontiguousarray(v,np.float32).tobytes()) for q,v in arr.items()}; sz={q:v.shape[1] for q,v in arr.items()}
            for sh,T,ex in (('toon',m['T0'],m.get('P0',toon)),('aqua',m['T1'],m.get('P1',{'_Rim':[.95],'_Lift':[.30],'_Flow':[t],'_Surge':[0.],**aqua}))):
                if not len(T): continue
                ib=c.buffer(np.ascontiguousarray(T,np.int32).tobytes()); vv={**vals,**ex}
                for ps in (('fwd',) if alpha else ('fwd','line')):
                    p,kp=s.setup(f'{sh}{"p" if alpha and sh=="toon" else ""}_{ps}',vv); c.cull_face='back' if ps=='fwd' else 'front'; at=[(bs[x[2:]],f'{sz[x[2:]]}f',x) for x in p if x.startswith('i_') and x[2:] in bs]; c.vertex_array(p,at,ib).render()
        if add: add(s,vals,VP)
        im=np.frombuffer(s.col.read(),np.float16).reshape(H,W,4)[::-1].astype(np.float32); A=np.clip(im[...,3:],0,1); im=im[...,:3]; im=np.nan_to_num(im,nan=0,posinf=50); deep=0 if sky else 1; x=np.maximum(im-(.95 if sky else .9),0); x=np.minimum(x,6); q=s.ss*s.H/675; bl=sum(gaussian_filter(x,(z*q,z*q,0))*w for z,w in((2,.4),(6,.3),(16,.2),(40,.15)))
        im=im+bl*(.5+.12*deep); im*=2**(.30+.22*deep); im*=np.array([.94,1,1] if deep else [1,.985,.96]); D=lambda q:q.reshape(s.H,s.ss,s.W,s.ss,-1).mean((1,3)) if s.ss>1 else q
        if alpha: a=D(A); im=D(im*A if False else np.minimum(im,9))*2**ev; im=im/np.maximum(a,.02)
        else: im=D(im)
        M=np.array([[.59719,.35458,.04823],[.076,.90834,.01566],[.0284,.13383,.83777]]); M2=np.array([[1.60475,-.53108,-.07367],[-.10208,1.10813,-.00605],[-.00327,-.07276,1.07602]]); x=im@M.T; x=(x*(x+.0245786)-.000090537)/(x*(.983729*x+.4329510)+.238081); im=np.clip(x@M2.T,0,1)
        im=np.where(im<=.0031308,im*12.92,1.055*im**(1/2.4)-.055); im=np.clip((im-.42)*1.12+.42,0,1)
        if alpha: return Image.fromarray((np.concatenate([im*(a>.004),a],-1)*255+.5).astype(np.uint8),'RGBA')
        return Image.fromarray((im*255+.5).astype(np.uint8))
TUN=[(-3.2,3.2,-1.2,14,60,24,7),(4.2,2.6,-1.5,14,45,17,5),(.4,2.0,-1.6,8,2.2,5.0,4.6)]

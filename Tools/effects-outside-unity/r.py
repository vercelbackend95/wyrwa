"""renders the saved moments with the game's own shaders (Fx.shader, Stain.hlsl, Common.hlsl). usage: r.py outdir name..."""
import sys,json,struct,glob,os,numpy as np,moderngl
from PIL import Image
from scipy.ndimage import gaussian_filter
from scipy.spatial import ConvexHull
W,H=int(os.environ.get('RW',1200)),int(os.environ.get('RH',675)); out=sys.argv[1]; src='/tmp/chk/out'; shd=os.environ.get('TEX','')
c=moderngl.create_context(standalone=True,backend='egl',require=430)
import re
BN={('v','_Global'):0,('f','_Global'):2,('v','UnityPerMaterial'):1,('f','UnityPerMaterial'):3}
def fixb(t,k): return re.sub(r'layout\(binding = \d+, std140\) uniform (\w+)',lambda m:f'layout(binding = {BN[(k,m[1])]}, std140) uniform {m[1]}{k.upper()}',t)
P=lambda n:c.program(vertex_shader=fixb(open(n+'.vert').read(),'v').replace('gl_VertexIndex','gl_VertexID'),fragment_shader=fixb(open(n+'.frag').read(),'f'))
fxp,scp=P('fx'),P('scene')
rkp=c.program(vertex_shader='#version 430\nin vec3 p;in vec3 n;in vec3 col;uniform mat4 VP;out vec3 w;out vec3 N;out vec3 C;void main(){w=p;N=n;C=col;gl_Position=VP*vec4(p,1);}',fragment_shader='''#version 430
in vec3 w;in vec3 N;in vec3 C;out vec4 o;uniform vec4 LP[12];uniform vec4 LC[12];uniform int LN;uniform sampler2D sky;uniform vec3 sun;uniform vec3 sc;void main(){vec3 n=normalize(N);vec4 s=texture(sky,w.xy/vec2(112,64));vec3 l=mix(vec3(.05),mix(vec3(.6,.45,.35),vec3(.7,.9,1.15),n.y*.5+.5),s.r)+sc*max(dot(n,sun),0)*s.g;for(int i=0;i<LN;i++){vec3 d=LP[i].xyz-w;float q=dot(d,d),f=q/(LP[i].w*LP[i].w);f=clamp(1-f*f,0,1);l+=LC[i].rgb*f*f/q/(1+.55*f*f/q)*(.2+.8*max(dot(n,normalize(d)),0));}o=vec4(C*C*l,1);}''')
def tex(a,w,h,n=4,mip=False,rep=False,f='f1'):
    t=c.texture((w,h),n,a,dtype=f); t.filter=(moderngl.LINEAR_MIPMAP_LINEAR if mip else moderngl.LINEAR,moderngl.LINEAR); t.repeat_x=t.repeat_y=rep
    if mip: t.build_mipmaps()
    return t
noise=tex(open(src+'/noise.raw','rb').read(),256,256,4,True,True)
sheets={}
for k in ('Fire','Wisp','Breath','Spray'):
    f=f'{shd}/fx_{k.lower()}.png'
    if shd and os.path.exists(f): im=Image.open(f).convert('RGBA'); sheets['_Sheet'+k]=tex(im.transpose(Image.FLIP_TOP_BOTTOM).tobytes(),*im.size,4,True)
def ubo(js,vals):
    j=json.load(open(js)); r=[]
    for u in j.get('ubos',[]):
        b=bytearray(u['block_size'])
        for m in j['types'][u['type']]['members']:
            if m['name'] in vals:
                a=np.asarray(vals[m['name']],np.int32 if m['type']=='int' else np.float32).tobytes(); 
                b[m['offset']:m['offset']+len(a)]=a
        r.append((u['name'],BN[('v' if '.vert' in js else 'f',u['name'].replace('$','_'))],bytes(b)))
    return r
rs=np.random.RandomState(3); hulls=[]
for k in range(5):
    q=rs.randn(14,3); q/=np.linalg.norm(q,axis=1)[:,None]; q*=rs.uniform(.6,1,(14,1))*np.array([.5,.38,.42] if k!=2 else [.13,.62,.13]); h=ConvexHull(q); T=q[h.simplices]; n=h.equations[:,:3]; fl=np.einsum('ij,ij->i',np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]),n)<0; T[fl]=T[fl][:,::-1]; hulls.append((T,n))
def eul(x,y,z):
    x,y,z=np.radians([x,y,z]); cx,sx,cy,sy,cz,sz=np.cos(x),np.sin(x),np.cos(y),np.sin(y),np.cos(z),np.sin(z); return np.array([[cy,0,sy],[0,1,0],[-sy,0,cy]])@np.array([[1,0,0],[0,cx,-sx],[0,sx,cx]])@np.array([[cz,-sz,0],[sz,cz,0],[0,0,1]])
names=sys.argv[2:] or sorted(os.path.basename(f)[:-4] for f in glob.glob(src+'/*.bin'))
col=c.texture((W,H),4,dtype='f2'); fb=c.framebuffer([col],c.depth_texture((W,H))); q=c.vertex_array(scp,[]); 
for nm in names:
    d=open(f'{src}/{nm}.bin','rb').read(); o=0
    def rd(n,t='f'):
        global o; a=np.frombuffer(d,np.float32 if t=='f' else np.int32,n,o); o+=4*n; return a
    cx,cy,dist,tm=rd(4); now=rd(4); blood=rd(4); blast=rd(16); her=rd(24).reshape(4,6); ln=rd(1,'i')[0]; li=rd(7*ln).reshape(-1,7); rn=rd(1,'i')[0]; ro=rd(11*rn).reshape(-1,11); qn=rd(1,'i')[0]; vb=d[o:o+qn*192]; o+=qn*192
    tx=[]
    for _ in range(2): w,h=rd(2,'i'); tx.append(tex(d[o:o+w*h*4],w,h)); o+=w*h*4
    N=449*257; de=np.frombuffer(d,np.uint8,N,o); hull=np.frombuffer(d,np.uint8,N,o+2*N); dn=tex(np.stack([de,de*0,hull],-1).tobytes(),449,257,3)
    cam=np.array([cx,cy+1.6,-dist]); a=np.arctan(1.6/dist); f=np.array([0,-np.sin(a),np.cos(a)]); up=np.array([0,np.cos(a),np.sin(a)]); r=np.array([1,0,0]); V=np.eye(4); V[0,:3]=r; V[1,:3]=up; V[2,:3]=f; V[:3,3]=-V[:3,:3]@cam
    g=1/np.tan(np.radians(15)); n_,f_=3.,320.; Pm=np.array([[g*H/W,0,0,0],[0,g,0,0],[0,0,(f_+n_)/(f_-n_),-2*f_*n_/(f_-n_)],[0,0,1,0]]); VP=Pm@V
    lamps=[(*l[:4],*l[4:7],0) for l in li]
    for h in her: 
        if cy<32: pass
    if cy<32: lamps+= [(cx-6.5,cy+1.2,1.5,14,60,24,7,0),(cx+8,cy+2.2,1.8,14,45,17,5,0)]
    LP=np.zeros((12,4),np.float32); LC=np.zeros((12,4),np.float32)
    for i,l in enumerate(lamps[:12]): LP[i]=l[:4]; LC[i]=l[4:]
    sd=np.array([-.45,.72,-.53]); sd/=np.linalg.norm(sd); sun=np.array([1,.58,.26,0])*4.2*.8/ 1.0
    vals=dict(_VP=VP.T,_IVP=np.linalg.inv(VP).T,_WorldSpaceCameraPos=cam,_Time=[tm/20,tm,tm*2,tm*3],_SunDir=[*sd,0],_SunCol=sun,_LampN=[len(lamps[:12])],_LampP=LP,_LampC=LC,_Darkness=[1.],_Feet=np.array([[h[0],h[1],h[2]>0,0] for h in her]),_Blast=blast,_StainNow=now,_StainBlood=blood,_Hero=np.array([[h[0],h[1],h[2],h[3]] for h in her]),_HeroB=np.array([[h[5],h[4],0,0] for h in her]),_Shape=[-1.],_Add=[0.])
    fb.use(); c.clear(0,0,0,1,depth=1)
    binds={'_SkyMap':tx[1],'_FxNoise':noise,'_StainTex':tx[0],'_Dens':dn,**sheets}
    def setup(p,js):
        L=[]; 
        for J in js:
            for name,b,data in ubo(J,vals): bu=c.buffer(data); bu.bind_to_uniform_block(b); L.append(bu)
        k=0
        for m in p:
            if m.startswith('SPIRV_Cross_Combined'):
                for t,x in binds.items():
                    if m.startswith('SPIRV_Cross_Combined'+t+'sampler'): x.use(k); p[m].value=k; k+=1
        return L
    c.disable(c.BLEND); c.enable(c.DEPTH_TEST); c.depth_func='<='; c.disable(c.CULL_FACE); L=setup(scp,['scene.frag.json']); q.render(c.TRIANGLES,3)
    if rn:
        vv=[]
        for k in ro:
            kd=int(k[7]); T,n=hulls[min(kd%10,3) if kd<10 else (4 if kd<20 else 2)]; R=eul(*k[4:7]); s=k[3]*(1 if kd<10 else 2.0 if kd<20 else .55); T2=(T*s)@R.T+k[:3]; n2=n@R.T; vv.append(np.concatenate([T2.reshape(-1,3),np.repeat(n2,3,0),np.repeat(k[None,8:11],len(T)*3,0)],1))
        vv=np.concatenate(vv).astype('f4'); rkp['VP'].write(VP.T.astype('f4').tobytes()); rkp['LP'].write(LP.tobytes()); rkp['LC'].write(LC.tobytes()); rkp['LN'].value=len(lamps[:12]); tx[1].use(9); rkp['sky'].value=9; rkp['sun'].value=tuple(sd); rkp['sc'].value=tuple(sun[:3]); c.vertex_array(rkp,[(c.buffer(vv.tobytes()),'3f 3f 3f','p','n','col')]).render()
    if qn:
        c.enable(c.BLEND); c.blend_func=(c.ONE,c.ONE_MINUS_SRC_ALPHA); fb.depth_mask=False; L2=setup(fxp,['fx.vert.json','fx.frag.json']); ix=(np.arange(qn)[:,None]*4+np.array([0,1,2,0,2,3])).astype('i4'); nms=['i_p','i_c','i_uv','i_e']; va=c.vertex_array(fxp,[(c.buffer(vb),'3f 4f1 4f 4f',*nms)],c.buffer(ix.tobytes())); va.render(); fb.depth_mask=True
    im=np.frombuffer(col.read(),np.float16).reshape(H,W,4)[::-1,:,:3].astype(np.float32); deep=np.clip((32-cy)/20,0,1); im=np.nan_to_num(im,nan=0,posinf=50)
    b=np.maximum(im-.92,0); b=np.minimum(b,6); bl=sum(gaussian_filter(b,(s,s,0))*k for s,k in((2,.4),(6,.3),(16,.2),(40,.15))); im=im+bl*(.5+.12*deep); im*=2**(.30+.22*deep); im*=np.array([1,.985,.96])*(1-deep)+np.array([.94,1,1])*deep
    M=np.array([[.59719,.35458,.04823],[.076,.90834,.01566],[.0284,.13383,.83777]]); M2=np.array([[1.60475,-.53108,-.07367],[-.10208,1.10813,-.00605],[-.00327,-.07276,1.07602]]); x=im@M.T; x=(x*(x+.0245786)-.000090537)/(x*(.983729*x+.4329510)+.238081); im=np.clip(x@M2.T,0,1)
    im=np.where(im<=.0031308,im*12.92,1.055*im**(1/2.4)-.055); im=np.clip((im-.42)*1.12+.42,0,1); yy,xx=np.mgrid[-1:1:H*1j,-1:1:W*1j]; im*=(1-(.10+.10*deep)*(xx**2+yy**2))[...,None]
    Image.fromarray((np.clip(im,0,1)*255+.5).astype(np.uint8)).save(f'{out}/{nm}.jpg',quality=92)

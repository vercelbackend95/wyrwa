# scene.py names... [-H height] [-cave]: renders the moments saved by rig with the game's shaders -> out/s_<name>.png and out/all.png
import sys,subprocess,struct,numpy as np
A=[a for a in sys.argv[1:] if a[0]!='-']; cave='-cave' in sys.argv; H=int(next((a[2:] for a in sys.argv if a[:2]=='-H'),640)); O='/home/user/w/out/'
if len(A)>1:
    from PIL import Image
    ex=[a for a in sys.argv[1:] if a[0]=='-']; L=list(A); run=[]
    while L or run:
        while L and len(run)<4: run.append(subprocess.Popen([sys.executable,sys.argv[0],L.pop(0)]+ex))
        run[0].wait(); run.pop(0)
    im=[Image.open(f'{O}s_{a}.png') for a in A]; W=Image.new('RGB',(sum(i.width for i in im),H)); x=0
    for i in im: W.paste(i,(x,0)); x+=i.width
    W.save(O+'all.png'); sys.exit()
import view
n=A[0]; d=open(f'{O}bin/{n}.bin','rb').read(); o=0
def g(f):
    global o; r=struct.unpack_from('<'+f,d,o); o+=struct.calcsize('<'+f); return r
def arr(k,t=np.float32):
    global o; b,=g('i'); a=np.frombuffer(d,t,b//4 if t!=np.uint8 else b,o); o+=b; return a.reshape(-1,k) if k else a
def props():
    global o; r={}
    for _ in range(g('i')[0]): l=d[o]; k=d[o+1:o+1+l].decode(); o+=1+l; r[k]=list(g('4f'))
    return r
cx,cy,hi,tm=g('4f'); ms=[]
for _ in range(g('i')[0]):
    side,=g('i'); m=dict(p=arr(3),n=arr(3),t=arr(4),c=arr(4),u0=arr(2),u1=arr(2),u2=arr(4),u3=arr(3),T0=arr(3,np.int32),T1=arr(3,np.int32)); m['P0']=props(); m['P1']=props(); ms.append(m)
sh=[(arr(3),arr(4),arr(3,np.int32),props()) for _ in range(g('i')[0])]; q,=g('i'); vb=d[o:o+q*192]; o+=q*192; blast=np.array(g('16f'),np.float32); de=arr(0,np.uint8); NX,NY=g('2i'); de=de[:NX*NY].reshape(NY,NX)
wide={'jet':1.9,'jet0':1.9,'jetup':1.3,'jetend':1.3,'jetdown':1.4,'ridejet':1.6,'ride':1.4,'cast':1.4}.get(n,.8); R=view.Rig(int(H*wide),H,2 if H<=800 else 1); c=R.c
gp=c.program(vertex_shader='#version 430\nin vec3 p;in vec3 n;uniform mat4 VP;out vec3 w;out vec3 N;void main(){w=p;N=n;gl_Position=VP*vec4(p,1);}',fragment_shader='#version 430\nin vec3 w;in vec3 N;out vec4 o;uniform float k;float h(vec2 p){return fract(sin(dot(floor(p),vec2(12.9,78.2)))*43758.5);}void main(){vec3 c=mix(vec3(.10,.065,.04),vec3(.20,.13,.08),h(w.xy*4+w.z*3)*.5+h(w.xy*11)*.3);if(N.y>.5)c=mix(c,vec3(.16,.19,.07),.7)*1.6;o=vec4(c*k,1);}')
def pre(R,vals,VP):
    y,x=np.nonzero(de>=128); k=(abs(x/4-cx)<hi*2)&(abs(y/4-cy)<hi); x,y=x[k],y[k]; V=[]
    if not len(x): return
    def quad(a,b,c_,d_,n): V.append(np.stack([np.c_[v,np.broadcast_to(n,(len(v),3))] for v in(a,b,c_,a,c_,d_)],1).reshape(-1,6))
    f=lambda dx,dy,z:np.c_[x/4+dx-.125,y/4+dy-.125,np.full(len(x),z)]; quad(f(0,0,-.76),f(.25,0,-.76),f(.25,.25,-.76),f(0,.25,-.76),(0,0,-1)); quad(f(0,.25,-.76),f(.25,.25,-.76),f(.25,.25,3),f(0,.25,3),(0,1,0)); v=np.concatenate(V).astype('f4'); c.disable(c.CULL_FACE); gp['VP'].write(VP.T.astype('f4').tobytes()); gp['k'].value=.12 if cave else 1.; c.vertex_array(gp,[(c.buffer(v.tobytes()),'3f 3f','p','n')]).render(); c.enable(c.CULL_FACE)
def add(R,vals,VP):
    c.enable(c.BLEND); c.blend_func=(c.ONE,c.ONE_MINUS_SRC_ALPHA); c.disable(c.CULL_FACE); R.fb.depth_mask=False; vals=dict(vals,_Blast=blast.reshape(4,4))
    for p,u,T,P in sh:
        pr,_k=R.setup('water_fwd',{**vals,**P}); full=np.c_[p,np.ones(len(p))].astype('f4'); c.vertex_array(pr,[(c.buffer(full.tobytes()),'4f','i_p'),(c.buffer(u.astype('f4').tobytes()),'4f','i_uv')],c.buffer(T.astype('i4').tobytes())).render()
    if q:
        pr,_k=R.setup('fx_fwd',{**vals,'_Shape':[-1.],'_Add':[0.]}); ix=(np.arange(q)[:,None]*4+np.array([0,1,2,0,2,3])).astype('i4'); at=[x for x in('i_p','i_c','i_uv','i_e')]; c.vertex_array(pr,[(c.buffer(vb),'3f 4f1 4f 4f',*at)],c.buffer(ix.tobytes())).render()
    R.fb.depth_mask=True
dist=hi/2/np.tan(np.radians(15)); lamps=[(cx-3.6,cy+2.2,-1.2,14,60,24,7),(cx+4.4,cy+1.6,-1.5,14,45,17,5),(cx+.3,cy+.6,-1.4,8,2.2,5.0,4.6)] if cave else ()
R.shot(ms,(cx,cy+.09*dist,-dist),(cx,cy,0),sky=0 if cave else 1,t=tm,lamps=lamps,pre=pre,add=add).save(f'{O}s_{n}.png')

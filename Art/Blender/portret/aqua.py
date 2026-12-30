# Aqua: python aqua.py <widok> <out.png> <wysokość> <próbki> [klucz=wartość...]
import sys,os,math,json
import bpy
from mathutils import Vector,Matrix,Euler
VIEW,OUT,HPX,SPP=sys.argv[1],os.path.abspath(sys.argv[2]),int(sys.argv[3]),int(sys.argv[4])
O=dict(a.split('=',1) for a in sys.argv[5:]);g=lambda k,d:type(d)(float(O[k])) if k in O and not isinstance(d,str) else O.get(k,d)
# python aqua.py menu|twarz wynik.png wysokosc probki blends=a.blend,...   (czesci Q... z m_aqua.py i Bazooka z models_hero.blend)
sys.path.append(os.path.join(bpy.utils.resource_path('LOCAL'),'python/lib/python3.13/site-packages'))
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;parts={}
for b in O['blends'].split(','):
    with bpy.data.libraries.load(b) as (s,d): d.objects=[n for n in s.objects if n[0]=='Q' or n=='Bazooka']
    for o in d.objects: parts[o.name]=o
lin=lambda h:[((x+.055)/1.055)**2.4 if x>.04045 else x/12.92 for x in (int(h[i:i+2],16)/255 for i in (0,2,4))]
# ---- materiał z danych w wierzchołkach, jak w Toon.shader
m=bpy.data.materials.new('hero');m.use_nodes=True;nt=m.node_tree;N=nt.nodes;L=nt.links;P=next(n for n in N if n.type=='BSDF_PRINCIPLED')
def nd(t,**k):
    n=N.new(t)
    for a,b in k.items(): setattr(n,a,b)
    return n
def ma(op,a,b,c=None):
    n=nd('ShaderNodeMath',operation=op)
    for i,v in enumerate((a,b,c)):
        if v is None: continue
        if isinstance(v,(int,float)): n.inputs[i].default_value=v
        else: L.new(v,n.inputs[i])
    return n.outputs[0]
at=nd('ShaderNodeAttribute',attribute_name='Col');gam=nd('ShaderNodeGamma');gam.inputs[1].default_value=2.2;L.new(at.outputs['Color'],gam.inputs[0])
def mul(a,b,f=1.,bt='MULTIPLY'):
    x=nd('ShaderNodeMix',data_type='RGBA',blend_type=bt);S={s.identifier:s for s in x.inputs}
    for s,v in ((S['Factor_Float'],f),(S['A_Color'],a),(S['B_Color'],b)):
        if hasattr(v,'node'): L.new(v,s)
        else: s.default_value=v
    return next(s for s in x.outputs if s.identifier=='Result_Color')
team=mul((*[x*g('cl',.62) for x in lin(g('team','2f7de0'))],1),(1,1,1,1),at.outputs['Alpha'],'MIX');base=mul(gam.outputs[0],team)
uv=nd('ShaderNodeUVMap',uv_map='Mat');sx=nd('ShaderNodeSeparateXYZ');L.new(uv.outputs[0],sx.inputs[0]);ro=ma('SUBTRACT',sx.outputs[0],2.);v=sx.outputs[1];metal=ma('MULTIPLY',v,ma('LESS_THAN',v,1.2));glow=ma('MAXIMUM',ma('SUBTRACT',v,2.),0.)
ul=nd('ShaderNodeUVMap',uv_map='Line');sl=nd('ShaderNodeSeparateXYZ');L.new(ul.outputs[0],sl.inputs[0]);soft=sl.outputs[1]
tc=nd('ShaderNodeTexCoord');n1=nd('ShaderNodeTexNoise');n1.inputs['Scale'].default_value=g('nz',60.);n1.inputs['Detail'].default_value=6;n1.inputs['Roughness'].default_value=.62;L.new(tc.outputs['Object'],n1.inputs['Vector'])
n2=nd('ShaderNodeTexVoronoi',feature='DISTANCE_TO_EDGE');n2.inputs['Scale'].default_value=150;L.new(tc.outputs['Object'],n2.inputs['Vector'])
vor=ma('MINIMUM',ma('MULTIPLY',n2.outputs[0],5.),1.);hgt=ma('ADD',n1.outputs[0],ma('MULTIPLY',vor,ma('MULTIPLY',ma('LESS_THAN',ma('ADD',metal,soft),.3),g('vor',.04))))
bp=nd('ShaderNodeBump');bp.inputs['Strength'].default_value=g('bump',.14);bp.inputs['Distance'].default_value=.004;L.new(hgt,bp.inputs['Height']);L.new(bp.outputs[0],P.inputs['Normal'])
var=nd('ShaderNodeMapRange');var.inputs[1].default_value=.3;var.inputs[2].default_value=.7;var.inputs[3].default_value=.72;var.inputs[4].default_value=1.22;L.new(n1.outputs[0],var.inputs[0])
vc=nd('ShaderNodeCombineColor');[L.new(var.outputs[0],i) for i in vc.inputs];base=mul(base,vc.outputs[0])
hs=nd('ShaderNodeHueSaturation');hs.inputs['Hue'].default_value=g('hue',.53);hs.inputs['Saturation'].default_value=g('sat',1.12);L.new(base,hs.inputs['Color'])          # wody, nie turkusu: odcien przesuniety w strone blekitu tylko tam, gdzie jest niebieski
sp=nd('ShaderNodeSeparateColor');L.new(base,sp.inputs[0]);isb=ma('MINIMUM',ma('MAXIMUM',ma('MULTIPLY',ma('SUBTRACT',sp.outputs[1],ma('MULTIPLY',sp.outputs[0],1.6)),14.),0.),1.);base=mul(base,hs.outputs[0],isb,'MIX')
lift=nd('ShaderNodeVectorMath',operation='SCALE');lift.inputs['Scale'].default_value=g('lift',.95);L.new(base,lift.inputs[0])
L.new(lift.outputs[0],P.inputs['Base Color']);L.new(ma('MINIMUM',ma('MAXIMUM',ma('ADD',ro,ma('MULTIPLY',ma('SUBTRACT',n1.outputs[0],.5),.35)),.12),1.),P.inputs['Roughness']);L.new(metal,P.inputs['Metallic'])
L.new(gam.outputs[0],P.inputs['Emission Color']);L.new(ma('MULTIPLY',glow,g('heat',.8)),P.inputs['Emission Strength'])
for o in parts.values(): o.data.materials.clear();o.data.materials.append(m)
# ---- poza: na luzie, z bazooką w bliższej ręce i deską postawioną obok
aim=math.radians(g('aim',106.));gs=.74;grip=Vector((g('gx',.17),g('gy',-.47),g('gz',.93)))
R=lambda x,z:Vector((x*math.cos(aim)-z*math.sin(aim),0,x*math.sin(aim)+z*math.cos(aim)));near=grip+R(-.075*gs,-.125*gs)+Vector((0,-.02,0));far=Vector((g('fx',.10),g('fy',.56),g('fz',1.16)))
def bend(o,ang,axis='x',pw=1.):
    """Wygina wiszącą część (ogon, pelerynę) po łuku."""
    me=o.data.copy();n=len(me.vertices);import numpy as np;c=np.empty(n*3,np.float32);me.vertices.foreach_get('co',c);c=c.reshape(-1,3);nn=[]
    Lz=-c[:,2].min();K=200;s=np.linspace(0,Lz,K);th=np.radians(ang)*(s/Lz)**pw;px=np.concatenate([[0],np.cumsum(np.sin(th[:-1])*np.diff(s))]);pz=-np.concatenate([[0],np.cumsum(np.cos(th[:-1])*np.diff(s))])
    q=np.clip(-c[:,2],0,Lz);t=np.interp(q,s,th);X=np.interp(q,s,px);Z=np.interp(q,s,pz);i=0 if axis=='x' else 1;d=c[:,i].copy();up=np.maximum(c[:,2],0)
    c[:,i]=X+d*np.cos(t);c[:,2]=Z+d*np.sin(t)+up;me.vertices.foreach_set('co',c.ravel());me.update();o.data=me

def two(p,c,l1,l2,pole):
    p,c,pole=Vector(p),Vector(c),Vector(pole);d=c-p;q=min(max(d.length,abs(l1-l2)+.01),l1+l2-.002);d.normalize();x=(l1*l1-l2*l2+q*q)/(2*q);w=pole-d*pole.dot(d);w.normalize();return p+d*x+w*math.sqrt(max(0,l1*l1-x*x)),p+d*q
def put(n,p,z=None,x=(1,0,0),m=1,R=None):
    if R is None: k=-Vector(z).normalized();f=Vector(x);f=(f-k*f.dot(k)).normalized();s=k.cross(f);R=Matrix((f,s,k)).transposed()
    else: R=Euler(R).to_matrix() if isinstance(R,tuple) else R
    o=bpy.data.objects.new(n+'_v',parts[n].data);sc.collection.objects.link(o);o.matrix_world=Matrix.Translation(Vector(p))@R.to_4x4()@Matrix.Diagonal((1,m,1,1));return o
hip=Vector((0,0,g('hz',.785)));lean=g('lean',.10);tw=math.radians(g('twist',-8.));put('QPelvis',hip,R=(.05,.02,tw*.4));ch=Matrix.Translation(hip+Vector((0,.004,.06)))@Euler((-.05,lean,tw)).to_matrix().to_4x4();put('QChest',ch.translation,R=ch.to_3x3())
nk=ch@Vector((.015,0,.475));hd=Matrix.Translation(nk)@Euler((g('hr',.05),g('hp',.06),g('hy',.05))).to_matrix().to_4x4();put('QHead',nk,R=hd.to_3x3())
a=put('QHairA',hd@Vector((-.11,0,.34)),hd.to_3x3()@Vector((-1,.35,-.05)));b=put('QHairB',hd@Vector((-.12,0,.20)),hd.to_3x3()@Vector((-.75,.45,-.75)));bend(a,g('ha',-40.),'x',1.);bend(b,g('hb',38.),'x',1.)
for m,h,f in ((1,(0,-.09,-.04),(g('nfx',.10),g('nfy',-.22),.122)),(-1,(0,.09,-.04),(g('ffx',-.10),g('ffy',.22),.122))):
    h=hip+Vector(h);k,e=two(h,f,.35,.345,(1,-.45*m,.1));put('QThigh',h,k-h,m=m);put('QShin',k,e-k,m=m);put('QFoot',e,R=(0,0,-.42*m),m=m)
for m,w,r in ((1,near,(0,-aim+.14,0)),(-1,far,(g('rx',-1.35),g('ry',-.2),g('rz',.25)))):
    s=ch@Vector((0,-.222*m,.355));e,q=two(s,w,.265,.27,(-.7,-.6*m,-.35));put('QArm',s,e-s,m=m);put('QFore',e,q-e,m=m);put('QHand',q,R=r,m=m)
bz=Euler((g('br',.10),0,g('by',-.75))).to_matrix()@Matrix.Rotation(-math.pi/2+g('bt',-.06),3,'Y')@Matrix.Rotation(math.pi,3,'X')
if g('board',1.): put('QBoard',(g('bx',-.10),g('bpy',.66),g('bz',.86)),R=bz)
if g('gun',1.):
    b=bpy.data.objects.new('gun',parts['Bazooka'].data);sc.collection.objects.link(b);b.matrix_world=Matrix.Translation(grip)@Euler((0,-aim,0)).to_matrix().to_4x4()@Matrix.Scale(gs,4)
# ---- światło (kierunki względem kamery)
def area(p,t,e,c,s):
    l=bpy.data.lights.new('l','AREA');l.energy=e;l.color=lin(c);l.size=s;o=bpy.data.objects.new('l',l);sc.collection.objects.link(o);o.location=p;o.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler()
V=dict(menu=dict(az=44,el=4,t=(.08,-.04,.86),h=2.15,lens=70,asp=1.0),twarz=dict(az=52,el=2,t=(.06,.0,1.55),h=.62,lens=85,asp=1.0))[VIEW]
az=math.radians(g('az',float(V['az'])));el=math.radians(g('el',float(V['el'])));T=Vector((g('tx',V['t'][0]),g('ty',V['t'][1]),g('tz',V['t'][2])));hh=g('h',V['h']);asp=g('asp',V['asp'])
dv=Vector((math.sin(az)*math.cos(el),-math.cos(az)*math.cos(el),math.sin(el)));rt=Vector((math.cos(az),math.sin(az),0));up=rt.cross(-dv)
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));sc.collection.objects.link(cam);sc.camera=cam;cam.data.lens=V['lens'];cam.data.sensor_fit='VERTICAL';cam.data.sensor_height=24;dist=hh*V['lens']/24;cam.location=T+dv*dist;cam.rotation_euler=(-dv).to_track_quat('-Z','Y').to_euler()
at_=lambda r,u,f:T+rt*r+Vector((0,0,1))*u+dv*f
k=g('key',1.2);C=Vector((.08,0,1.0))
area(at_(1.9,1.7,1.9),C,230*k,'ffe0bd',.9)                       # niskie ciepłe słońce, od strony pyska
area(at_(-1.9,1.5,-1.7),C,230*g('rim',1.),'7fd0ff',.8)           # zimny kontur z tyłu
area(at_(1.7,.9,-1.9),C,150*g('rim2',1.),'ff8a4a',.7)            # ciepły kontur z drugiej strony
area(at_(-1.8,.2,2.6),C,46*g('fill',1.),'6fa8e8',2.2)            # wypełnienie
area(at_(.2,-1.5,1.0),C,14*g('low',1.),'3aa0ff',1.0)             # żar od dołu
w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND');bg.inputs[0].default_value=(*lin('3a5a78'),1);bg.inputs[1].default_value=g('amb',.22)
r=sc.render;r.engine='CYCLES';sc.cycles.samples=SPP;sc.cycles.use_denoising=True;sc.cycles.max_bounces=5;sc.cycles.sample_clamp_indirect=4;r.film_transparent=True;r.resolution_y=HPX;r.resolution_x=int(HPX*asp);r.image_settings.file_format='PNG';r.image_settings.color_mode='RGBA';r.image_settings.color_depth='8';r.threads_mode='FIXED';r.threads=g('thr',4)
sc.view_settings.view_transform=g('vt','Filmic');sc.view_settings.look=g('look','Medium High Contrast');sc.view_settings.exposure=g('ev',.3)
r.filepath=OUT;bpy.ops.render.render(write_still=True)

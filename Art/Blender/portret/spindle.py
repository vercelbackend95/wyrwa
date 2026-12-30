# python spindle.py <menu|twarz> <out.png> <wysokość> <próbki> <katalog z częściami p_*.blend> [klucz=wartość...]     części: HI=1 ONLY=... SAVE=<katalog>/p_X.blend python ../m_spindle.py -P m_spindle.py --
import sys,os,math,glob
import bpy
from mathutils import Vector
VIEW,OUT,HPX,SPP,DIR=sys.argv[1],os.path.abspath(sys.argv[2]),int(sys.argv[3]),int(sys.argv[4]),sys.argv[5]
O=dict(a.split('=',1) for a in sys.argv[6:]);g=lambda k,d:type(d)(float(O[k])) if k in O and not isinstance(d,str) else O.get(k,d)
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..'));sys.argv=['b','-P','m_spindle.py','--']
import m_spindle as S
sc=bpy.context.scene;S.sc=sc;lin=S.lin;parts={}
for b in sorted(glob.glob(DIR+'/p_*.blend')):
    with bpy.data.libraries.load(b) as (s,d): d.objects=[n for n in s.objects if n[0]=='S' or n[:2] in ('MP','MA','MF','MR','MS')]
    for o in d.objects: parts[o.name]=o
# ---- materiał z danych w wierzchołkach, jak w Toon.shader
m=bpy.data.materials.new('h');m.use_nodes=True;nt=m.node_tree;N=nt.nodes;L=nt.links;P=next(n for n in N if n.type=='BSDF_PRINCIPLED')
def ma(op,a,b,c=None):
    n=N.new('ShaderNodeMath');n.operation=op
    for i,v in enumerate((a,b,c)):
        if v is None: continue
        if isinstance(v,(int,float)): n.inputs[i].default_value=v
        else: L.new(v,n.inputs[i])
    return n.outputs[0]
def mx(a,b,f,bt):
    x=N.new('ShaderNodeMix');x.data_type='RGBA';x.blend_type=bt;D={s.identifier:s for s in x.inputs}
    for k,v in (('Factor_Float',f),('A_Color',a),('B_Color',b)):
        if hasattr(v,'node'): L.new(v,D[k])
        else: D[k].default_value=v
    return next(s for s in x.outputs if s.identifier=='Result_Color')
at=N.new('ShaderNodeAttribute');at.attribute_name='Col';ga=N.new('ShaderNodeGamma');ga.inputs[1].default_value=2.2;L.new(at.outputs['Color'],ga.inputs[0]);T=[x*.75 for x in lin(g('team','2f7de0'))]
uv=N.new('ShaderNodeUVMap');uv.uv_map='Mat';sx=N.new('ShaderNodeSeparateXYZ');L.new(uv.outputs[0],sx.inputs[0]);v=sx.outputs[1];ro=ma('SUBTRACT',sx.outputs[0],2.);glow=ma('MAXIMUM',ma('SUBTRACT',v,2.),0.)
tc=N.new('ShaderNodeTexCoord');n1=N.new('ShaderNodeTexNoise');n1.inputs['Scale'].default_value=95;n1.inputs['Detail'].default_value=6;L.new(tc.outputs['Object'],n1.inputs['Vector'])
var=N.new('ShaderNodeMapRange');[setattr(var.inputs[i],'default_value',x) for i,x in ((1,.3),(2,.7),(3,.80),(4,1.16))];L.new(n1.outputs[0],var.inputs[0]);vc=N.new('ShaderNodeCombineColor');[L.new(var.outputs[0],i) for i in vc.inputs]
base=mx(mx(ga.outputs[0],mx((*T,1),(1,1,1,1),at.outputs['Alpha'],'MIX'),1.,'MULTIPLY'),vc.outputs[0],1.,'MULTIPLY');li=N.new('ShaderNodeVectorMath');li.operation='SCALE';li.inputs['Scale'].default_value=g('lift',1.15);L.new(base,li.inputs[0])
bp=N.new('ShaderNodeBump');bp.inputs['Strength'].default_value=g('bump',.22);bp.inputs['Distance'].default_value=.003;L.new(n1.outputs[0],bp.inputs['Height']);L.new(bp.outputs[0],P.inputs['Normal'])
L.new(li.outputs[0],P.inputs['Base Color']);L.new(ma('MINIMUM',ma('MAXIMUM',ma('ADD',ro,ma('MULTIPLY',ma('SUBTRACT',n1.outputs[0],.5),.3)),.1),1.),P.inputs['Roughness']);L.new(ma('MULTIPLY',v,ma('LESS_THAN',v,1.2)),P.inputs['Metallic']);L.new(ga.outputs[0],P.inputs['Emission Color']);L.new(ma('MULTIPLY',glow,g('heat',.9)),P.inputs['Emission Strength'])
for o in parts.values(): o.data.materials.clear();o.data.materials.append(m)
# ---- poza: pięść z przodu, w drugiej ręce detonator
BASE=dict(lean=.20,twist=-.10,head=(0,.02,-.42),near=(.30,-.52,.80),far=(.34,.36,.92),hf=(.1,-.25,-.4),f0=(.15,-.22,.111),f1=(-.14,.20,.111),y0=-.55,y1=.25,hip=.615,pole_1=(-.8,-.7,-.5),roll=(.2,.2,1.),pad=.35)
if 'pose' in O: BASE.update(eval(O['pose']))
objs=S.pose(parts,BASE)
bpy.context.view_layer.update()
def area(p,t,e,c,s):
    l=bpy.data.lights.new('l','AREA');l.energy=e;l.color=lin(c);l.size=s;o=bpy.data.objects.new('l',l);sc.collection.objects.link(o);o.location=p;o.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler()
V=dict(menu=dict(az=42,el=5,t=(.08,-.04,.86),h=1.98,asp=.8),bok=dict(az=0,el=3,t=(.05,0,.86),h=1.95,asp=.8),gra=dict(az=30,el=4,t=(.05,0,.86),h=1.95,asp=.8),tyl=dict(az=-60,el=8,t=(.0,0,.86),h=1.95,asp=.8),twarz=dict(az=50,el=3,t=(.10,.0,1.33),h=.56,asp=1.),piesc=dict(az=30,el=6,t=(.18,-.42,.78),h=.85,asp=1.))[VIEW]
az=math.radians(g('az',float(V['az'])));el=math.radians(g('el',float(V['el'])));T=Vector((g('tx',V['t'][0]),g('ty',V['t'][1]),g('tz',V['t'][2])));hh=g('h',V['h'])
dv=Vector((math.sin(az)*math.cos(el),-math.cos(az)*math.cos(el),math.sin(el)));rt=Vector((math.cos(az),math.sin(az),0))
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));sc.collection.objects.link(cam);sc.camera=cam;cam.data.lens=70;cam.data.sensor_fit='VERTICAL';cam.data.sensor_height=24;cam.location=T+dv*(hh*70/24);cam.rotation_euler=(-dv).to_track_quat('-Z','Y').to_euler()
C=Vector((.1,0,.9));q=lambda r,u,f:C+rt*r+Vector((0,0,1))*u+dv*f;k=g('key',1.)
area(q(1.7,1.7,2.0),C,210*k,'ffd2a0',.9);area(q(-1.9,1.5,-1.7),C,190*k,'9fd8ff',.8);area(q(1.7,.9,-1.9),C,150*k,'ff9a4a',.7);area(q(-1.8,.4,2.6),C,46*k,'7f9cc4',2.2);area(q(.2,-1.5,1.),C,10*k,'ff8a3e',1.)
w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND');bg.inputs[0].default_value=(*lin('4a6478'),1);bg.inputs[1].default_value=g('amb',.35)
r=sc.render;r.engine='CYCLES';sc.cycles.samples=SPP;sc.cycles.use_denoising=True;sc.cycles.max_bounces=4;sc.cycles.sample_clamp_indirect=4;r.film_transparent=True;r.resolution_y=HPX;r.resolution_x=int(HPX*V['asp']);r.image_settings.file_format='PNG';r.image_settings.color_mode='RGBA';r.image_settings.color_depth='8'
sc.view_settings.view_transform='Filmic';sc.view_settings.look='Medium High Contrast';sc.view_settings.exposure=g('ev',.45);r.filepath=OUT;bpy.ops.render.render(write_still=True)

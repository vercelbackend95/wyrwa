# python piesc_ikony.py <katalog z częściami p_*.blend> <katalog wyjściowy>     cztery wersje mechanicznej pięści do skrzynek: piesc0..3.png, 256 x 256
import sys,os,math
D,OUTD=sys.argv[1],os.path.abspath(sys.argv[2]);HERE=os.path.dirname(os.path.abspath(__file__));sys.argv=['x','piesc','/tmp/x.png','256','8',D]
src=open(os.path.join(HERE,'spindle.py')).read();exec(src[:src.index('# ---- poza')])
from mathutils import Matrix
RAR=['ff8a2c','2aa8ff','b04dff','ffb224'];PL=[None,'2c5f8f','5a3a86','c08a1e'];base=Matrix.Rotation(math.radians(-138),4,'Y')@Matrix.Rotation(math.radians(8),4,'Z');keep=[]
for n in ('MFore','MRotor','MSleeve','MRod','MFist'):
    o=bpy.data.objects.new(n+'_i',parts[n].data);sc.collection.objects.link(o);e=.10;o.matrix_world=base@Matrix.Translation((0,0,{'MSleeve':-e*.32,'MRod':-e*.62,'MFist':-.262-e}.get(n,0)))@Matrix.Scale(1.15 if n=='MFist' else 1,4);keep.append(o)
bpy.context.view_layer.update();P_=[o.matrix_world@Vector(c) for o in keep for c in o.bound_box];mid=Vector([(min(p[i] for p in P_)+max(p[i] for p in P_))/2 for i in range(3)]);size=max(max(p[i] for p in P_)-min(p[i] for p in P_) for i in (0,2))
def area(p,t,e,c,s):
    l=bpy.data.lights.new('l','AREA');l.energy=e;l.color=lin(c);l.size=s;o=bpy.data.objects.new('l',l);sc.collection.objects.link(o);o.location=Vector(p)+mid;o.rotation_euler=(mid-o.location).to_track_quat('-Z','Y').to_euler()
area((.8,-1.6,1.2),0,70,'ffe6c8',.8);area((-1.4,-.4,.9),0,40,'9fd8ff',.8);area((1,.9,.6),0,50,'ffb070',.6)
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));sc.collection.objects.link(cam);sc.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=size*1.0;cam.location=mid+Vector((0,-5,0));cam.rotation_euler=(math.pi/2,0,0)
w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND');bg.inputs[0].default_value=(*lin('6a7e90'),1);bg.inputs[1].default_value=.7
import numpy as np
orig={}
for o in keep:
    me=o.data;c=me.attributes['Col'];n=len(c.data);a=np.zeros(n*4,np.float32);c.data.foreach_get('color',a);u=np.zeros(len(me.uv_layers['Mat'].data)*2,np.float32);me.uv_layers['Mat'].data.foreach_get('uv',u);u=u.reshape(-1,2)
    if c.domain=='POINT':
        vi=np.zeros(len(me.loops),np.int32);me.loops.foreach_get('vertex_index',vi);v=np.zeros(n);v[vi]=u[:,1]
    else: v=u[:,1]
    orig[me]=(a.reshape(-1,4),v>1.5)
r=sc.render;r.engine='CYCLES';sc.cycles.samples=48;sc.cycles.use_denoising=True;r.film_transparent=True;r.resolution_x=r.resolution_y=256;r.image_settings.file_format='PNG';r.image_settings.color_mode='RGBA';sc.view_settings.view_transform='Filmic';sc.view_settings.look='Medium High Contrast';sc.view_settings.exposure=.5
def srgb(h): return np.array([int(h[i:i+2],16)/255 for i in (0,2,4)],np.float32)
for k in range(4):
    for me,(a,g) in orig.items():
        b=a.copy()
        if k: b[g,:3]=srgb(RAR[k])*(.55+.45*a[g,:3].max(1,keepdims=True)); t=b[:,3]<.5; b[t,:3]=srgb(PL[k])*(.5+.6*a[t,:3].mean(1,keepdims=True)); b[t,3]=1
        me.attributes['Col'].data.foreach_set('color',b.ravel());me.update()
    r.filepath=os.path.join(OUTD,f'piesc{k}.png');bpy.ops.render.render(write_still=True)

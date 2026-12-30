# Renders the logo, hero portrait and HUD icons from the real models.
# blender -b --factory-startup -P icons.py -- <name>
import bpy, math, sys, os
from mathutils import Vector
name = sys.argv[-1]; HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '..', '..', 'Assets', 'Wyrwa', 'Resources', 'Art', 'Icons')
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
def lin(h): return [((x + .055) / 1.055) ** 2.4 if x > .04045 else x / 12.92 for x in (int(h[i:i+2], 16) / 255 for i in (0, 2, 4))]
def mat(col=None, team='FF8A3C', rough=.45, glow=0):
    m = bpy.data.materials.new('m'); m.use_nodes = True; nt = m.node_tree; b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value = rough
    if col: b.inputs['Base Color'].default_value = (*lin(col), 1); return m
    at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'Col'; mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.inputs['A'].default_value = (*lin(team), 1); nt.links.new(at.outputs['Alpha'], mx.inputs['Factor']); nt.links.new(at.outputs['Color'], mx.inputs['B']); nt.links.new(mx.outputs['Result'], b.inputs['Base Color']); return m
def load(group, names):
    with bpy.data.libraries.load(os.path.join(HERE, f'models_{group}.blend')) as (a, b): b.objects = [n for n in a.objects if n in names]
    r = {}
    for o in b.objects: sc.collection.objects.link(o); o.location = (0, 0, 0); o.data.materials.clear(); o.data.materials.append(mat()); r[o.name] = o
    return r
def ball(p, r, col): bpy.ops.mesh.primitive_uv_sphere_add(segments=40, ring_count=20, radius=r, location=p); o = bpy.context.object; o.data.materials.append(mat(col, rough=.25)); bpy.ops.object.shade_smooth(); return o
def box(p, s, col, bev=.1, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=p, rotation=rot); o = bpy.context.object; o.scale = s; bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); b = o.modifiers.new('b', 'BEVEL'); b.width = bev; b.segments = 4; o.data.materials.append(mat(col)); bpy.ops.object.shade_smooth(); return o
W = H = 256; view = Vector((.25, -1, .22)); fit = 1.12
if name.startswith('bazooka'):
    b = load('hero', ['Bazooka'])['Bazooka']; b.rotation_euler = (0, -.45, 0); i = int(name[-1])
    if i: 
        c = lin(('', '3E9BFF', 'B04CFF', 'FFC81F')[i]); d = b.data.color_attributes['Col'].data; ref = lin('39C9BC')
        for l in d:
            k = l.color[1] / ref[1]
            if abs(l.color[0] - ref[0] * k) < .02 and abs(l.color[2] - ref[2] * k) < .05: l.color = (*[min(1, x * k) for x in c], 1)
elif name == 'drill': load('hero', ['Drill'])['Drill'].rotation_euler = (0, .6, 0)
elif name == 'foam':
    for i, (x, z, r) in enumerate(((0, -.9, .42), (.08, -.3, .48), (-.05, .35, .46), (.05, .95, .38), (.42, -.65, .22), (-.42, .0, .24), (.4, .62, .22), (-.36, -.62, .17), (-.33, .72, .18))): ball((x, (i % 3) * -.12, z), r, ('4FE0D2', '6BEBDD', '38CFC6')[i % 3])
elif name == 'jump':
    for z in (-.35, .35): box((-.32, 0, z), (.95, .3, .32), 'FFC81F', .1, (0, -.75, 0)); box((.32, 0, z), (.95, .3, .32), 'FFC81F', .1, (0, .75, 0))
elif name == 'medkit': box((0, 0, 0), (1.5, .7, 1.15), 'FFF8EC', .16); box((0, 0, .72), (.6, .25, .16), '4A3568', .06); box((0, -.36, 0), (.72, .1, .24), 'FF4D6D', .04); box((0, -.365, 0), (.24, .1, .72), 'FF4D6D', .04)
elif name == 'bomb':
    ball((0, 0, -.1), .7, '3A2E63'); box((.36, 0, .52), (.34, .34, .24), 'FFB938', .06, (0, .6, 0)); box((.6, 0, .85), (.09, .09, .4), 'E9A94A', .03, (0, .5, 0)); ball((.75, 0, 1.1), .17, 'FF7A2F'); ball((-.26, -.56, .18), .12, 'B9A8F0')
elif name == 'skull':
    ball((0, 0, .15), .7, 'FFF8EC').scale = (1, .9, .9); box((0, -.1, -.5), (.72, .8, .5), 'FFF8EC', .12)
    for s in (-1, 1): ball((s * .28, -.52, .1), .2, '2B2146')
    for s in (-1, 0, 1): box((s * .2, -.5, -.66), (.05, .1, .26), '2B2146', .01)
elif name.startswith('crate'): load('items', ['Crate' + name[-1]])['Crate' + name[-1]].rotation_euler = (0, 0, .5)
elif name == 'hero':
    W, H = 720, 900; r = load('hero', ['Torso', 'Head', 'Hand', 'Foot', 'Bazooka', 'Limb']); view = Vector((.95, -1, .10)); fit = 1.04
    def dup(o): c = o.copy(); sc.collection.objects.link(c); return c
    def limb(a, b, r0=1.15):
        l = dup(r['Limb']); d = Vector(b) - Vector(a); l.location = a; l.rotation_euler = d.to_track_quat('Z', 'Y').to_euler(); l.scale = (r0, r0, d.length)
    r['Torso'].location = (0, 0, .48); r['Head'].location = (.06, 0, 1.12); r['Head'].rotation_euler = (0, -.06, -.12)
    r['Foot'].location = (.18, -.22, 0); r['Foot'].rotation_euler = (0, 0, -.35); f = dup(r['Foot']); f.location = (-.16, .2, 0); f.rotation_euler = (0, 0, .25)
    limb((.05, -.18, .55), (.15, -.22, .25)); limb((-.05, .15, .55), (-.18, .2, .25))
    r['Bazooka'].location = (-.02, .50, 1.02); r['Bazooka'].rotation_euler = (0, -.95, .25); r['Bazooka'].scale = (1.15,) * 3; h = r['Hand']; h.location = (.42, -.44, .62); h.rotation_euler = (0, -.5, -.3); limb((.02, -.28, .90), (.36, -.43, .60)); h2 = dup(h); h2.location = (.12, .50, 1.0); h2.rotation_euler = (0, -.9, .3); limb((0, .26, .92), (.08, .48, .98)); r['Limb'].hide_render = True
elif name == 'logo':
    # WYRWA: chunky slabs of ground with moss on top and a bite blown out of them
    W, H = 1400, 520; view = Vector((0, -1, .16)); fit = 1.05; f = bpy.data.fonts.load(os.path.join(HERE, '..', '..', 'Assets', 'Wyrwa', 'Resources', 'Fonts', 'Inter-SemiBold.ttf')); x = 0; ob = []
    for i, ch in enumerate('WYRWA'):
        for k, (col, ext, off, dz, dy) in enumerate((('FF8A4A', .20, .045, 0, 0), ('2B2146', .16, .105, -.02, .16))):
            c = bpy.data.curves.new('t', 'FONT'); c.body = ch; c.font = f; c.size = 2; c.extrude = ext; c.offset = off; c.bevel_depth = .05; c.bevel_resolution = 4; o = bpy.data.objects.new('t', c); sc.collection.objects.link(o); o.rotation_euler = (math.pi / 2, 0, 0); o.location = (x, dy, dz + (.10 if i % 2 else -.04)); o.data.materials.append(mat(col)); bpy.context.view_layer.update()
            if k == 0: w = o.dimensions.x; ob.append(o)
        x += w + .05
    bpy.ops.object.select_all(action='DESELECT')
    for o in ob: o.select_set(True)
    bpy.context.view_layer.objects.active = ob[0]; bpy.ops.object.convert(target='MESH')
    for o in ob:
        me = o.data; me.materials.append(mat('35D3AC')); me.materials.append(mat('E2445F')); mw = o.matrix_world
        md = o.modifiers.new('r', 'REMESH'); md.mode = 'VOXEL'; md.voxel_size = .022; md.use_smooth_shade = True; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='r'); me = o.data; top = max((mw @ v.co).z for v in me.vertices); bot = min((mw @ v.co).z for v in me.vertices)
        for p in me.polygons:
            q = mw @ p.center; drip = .20 + .10 * math.sin(q.x * 9) + .05 * math.sin(q.x * 23); p.material_index = 1 if q.z > top - drip else 2 if q.z < bot + .34 + .08 * math.sin(q.x * 7 + 1) else 0
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4, radius=.44, location=(x * .60, -.32, 1.22)); cut = bpy.context.object; cut.hide_render = True
    for o in ob: b = o.modifiers.new('c', 'BOOLEAN'); b.operation = 'DIFFERENCE'; b.object = cut; b.solver = 'EXACT'
    cut.name = 'cut'; r = load('hero', ['Rocket'])['Rocket']; r.scale = (1.9,) * 3; r.location = (x * .60 + .62, -.4, 1.85); r.rotation_euler = (0, 2.25, 0)
sc.render.film_transparent = True; bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get(); pts = [o.matrix_world @ Vector(c) for o in sc.objects if o.type in ('MESH', 'FONT') and not o.hide_render for c in o.evaluated_get(dg).bound_box]
d = view.normalized(); q = (-d).to_track_quat('-Z', 'Y'); inv = q.inverted(); lp = [inv @ p for p in pts]; x0, x1, y0, y1 = min(p.x for p in lp), max(p.x for p in lp), min(p.y for p in lp), max(p.y for p in lp)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = max(x1 - x0, (y1 - y0) * W / H) * fit if W >= H else max((x1 - x0) * H / W, y1 - y0) * fit; cam.rotation_euler = q.to_euler(); cam.location = q @ Vector(((x0 + x1) / 2, (y0 + y1) / 2, max(p.z for p in lp) + 5))
for rot, e, c in (((.75, -.5, 0), 3.2, (1, .95, .88)), ((1.2, 2.4, 0), 2.0, (.6, .85, 1))): s = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); s.data.energy = e; s.data.color = c; s.data.angle = .3; s.rotation_euler = rot; sc.collection.objects.link(s)
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.7, .8, 1, 1); bg.inputs[1].default_value = .7
sc.render.engine = 'CYCLES'; sc.cycles.samples = 40; sc.cycles.use_denoising = True; sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x, sc.render.resolution_y = W, H; sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'; sc.render.filepath = os.path.join(OUT, name + '.png'); bpy.ops.render.render(write_still=True)

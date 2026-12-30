# Builds every model as smooth low-poly with colours in the vertices, then exports FBX for Unity.
# Vertex alpha: 1 = own colour, 0 = tinted with the team colour in the game.
# blender -b --factory-startup -P m_<group>.py -- [preview.png]
import bpy, math, random, sys, os
from mathutils import Vector, noise
args = sys.argv[sys.argv.index('--') + 1:]; group = os.path.basename(sys.argv[sys.argv.index('-P') + 1])[2:-3]; HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '..', '..', 'Assets', 'Wyrwa', 'Resources', 'Art', 'Models')
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; random.seed(4)
def lin(h): return [((x + .055) / 1.055) ** 2.4 if x > .04045 else x / 12.92 for x in (int(h[i:i+2], 16) / 255 for i in (0, 2, 4))]
CUR = []
def done(o, col, team=False, shade=.22, smooth=True):
    """Bake modifiers, paint vertices with a soft top-to-bottom shade, remember the part."""
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(o.matrix_world); d = bpy.data.objects.new('p', me); sc.collection.objects.link(d); bpy.data.objects.remove(o)
    me.materials.clear(); z = [v.co.z for v in me.vertices]; lo, hi = min(z), max(z); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); c = lin(col)
    for i, l in enumerate(me.loops):
        t = (z[l.vertex_index] - lo) / max(hi - lo, 1e-5); k = 1 - shade + shade * 1.25 * t; a.data[i].color = (*[min(1, x * k) for x in c], 0 if team else 1)
    for p in me.polygons: p.use_smooth = smooth
    CUR.append(d); return d
def act(): return bpy.context.object
def ball(p, s, col, team=False, seg=20, rot=(0, 0, 0), **k):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=seg // 2 + 2, location=p, rotation=rot); o = act(); o.scale = s if hasattr(s, '__len__') else (s, s, s); return done(o, col, team, **k)
def box(p, s, col, team=False, bev=.05, rot=(0, 0, 0), seg=2, **k):
    bpy.ops.mesh.primitive_cube_add(size=1, location=p, rotation=rot); o = act(); o.scale = s; bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); b = o.modifiers.new('b', 'BEVEL'); b.width = bev; b.segments = seg
    o.modifiers.new('w', 'WEIGHTED_NORMAL'); return done(o, col, team, **k)
def cyl(p, r, h, col, team=False, r2=None, rot=(0, 0, 0), bev=.03, v=20, **k):
    bpy.ops.mesh.primitive_cone_add(vertices=v, radius1=r, radius2=r if r2 is None else r2, depth=h, location=p, rotation=rot); o = act()
    if bev: b = o.modifiers.new('b', 'BEVEL'); b.width = bev; b.segments = 2; b.limit_method = 'ANGLE'; b.angle_limit = .7
    o.modifiers.new('w', 'WEIGHTED_NORMAL'); return done(o, col, team, **k)
def ring(p, R, r, col, team=False, rot=(0, 0, 0), **k):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=24, minor_segments=8, location=p, rotation=rot); return done(act(), col, team, **k)
def lump(p, s, col, amp=.25, freq=1.2, flat=False, sub=3, seed=0, team=False, **k):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub, location=(0, 0, 0)); o = act(); o.scale = s if hasattr(s, '__len__') else (s, s, s); bpy.ops.object.transform_apply(scale=True)
    for v in o.data.vertices: v.co *= 1 + amp * noise.noise(v.co * freq + Vector((seed * 9.1, seed, 0)))
    o.location = p; return done(o, col, team, smooth=not flat, **k)
def finish(name, loc=(0, 0, 0)):
    for o in sc.objects: o.select_set(False)
    for o in CUR: o.select_set(True)
    bpy.context.view_layer.objects.active = CUR[0]
    if len(CUR) > 1: bpy.ops.object.join()
    o = act(); o.name = name; o.data.name = name; CUR.clear(); bpy.ops.object.origin_set(type='ORIGIN_CURSOR'); o.location = loc
    return o
X90, Y90 = (math.pi / 2, 0, 0), (0, math.pi / 2, 0)
FUR, FURL, PINK, PINKD, BOOT, BRASS, GLASS, DARK, STEEL = 'F2DCC0', 'FFF1DE', 'FF7196', 'E24B78', '4A3568', 'FFB938', '5FF0E4', '2B2146', '8C9CD8'
# Models face +X (to the right on screen), Z is up, the camera looks from -Y.


def export():
    """Write the FBX for Unity, the .blend, and a preview picture when a path is given."""
    global bpy
    objs = [o for o in sc.objects if o.type == 'MESH']; print('TRIS', {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objs})
    keep = {o: o.location.copy() for o in objs}
    for o in objs: o.location = (0, 0, 0)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, group + '.fbx'), object_types={'MESH'}, colors_type='LINEAR', prioritize_active_color=True, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='OFF', add_leaf_bones=False)
    for o, l in keep.items(): o.location = l
    m = bpy.data.materials.new('v'); m.use_nodes = True; nt = m.node_tree; b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value = .6; at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'Col'; mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.inputs['A'].default_value = (*lin('3E7BFF'), 1); nt.links.new(at.outputs['Alpha'], mx.inputs['Factor']); nt.links.new(at.outputs['Color'], mx.inputs['B']); nt.links.new(mx.outputs['Result'], b.inputs['Base Color'])
    for o in objs: o.data.materials.append(m)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, f'models_{group}.blend'), compress=True)
    if len(args) > 0:
        pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]; bpy.context.view_layer.update(); pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
        x0, x1, z0, z1 = min(p.x for p in pts), max(p.x for p in pts), min(p.z for p in pts), max(p.z for p in pts); cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = (x1 - x0) * 1.05; cam.data.clip_end = 500
        d = Vector((.35, -1, .25)).normalized(); cam.location = Vector(((x0 + x1) / 2, 0, (z0 + z1) / 2)) + d * 60; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
        s = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); s.data.energy = 3; s.rotation_euler = (.7, -.4, 0); sc.collection.objects.link(s); w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.55, .75, .9, 1); bg.inputs[1].default_value = .7
        sc.render.engine = 'CYCLES'; sc.cycles.samples = 16; sc.cycles.use_denoising = True; sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x = 1100; sc.render.resolution_y = max(200, int(1100 * (z1 - z0 + .3) / (x1 - x0))); sc.render.filepath = args[0]; bpy.ops.render.render(write_still=True)


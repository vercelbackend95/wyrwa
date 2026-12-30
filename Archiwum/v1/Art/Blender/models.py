# Builds every model as smooth low-poly with colours in the vertices, then exports FBX for Unity.
# Vertex alpha: 1 = own colour, 0 = tinted with the team colour in the game.
# blender -b --factory-startup -P models.py -- <group> [preview.png]
import bpy, math, random, sys, os
from mathutils import Vector, noise
args = sys.argv[sys.argv.index('--') + 1:]; group = args[0]; HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '..', '..', 'Assets', 'Wyrwa', 'Resources', 'Art', 'Models')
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

def hero():
    # Koper: a star-nosed mole miner. Big digging paws, helmet and dungarees in the team colour.
    ball((0, 0, .30), (.34, .30, .36), FUR); ball((.06, 0, .46), (.27, .24, .16), FURL)
    ball((-.01, 0, .20), (.365, .325, .27), 'FFFFFF', True); ball((.10, 0, .36), (.27, .22, .17), 'FFFFFF', True)
    for s in (-1, 1): box((.06, s * .20, .52), (.46, .08, .06), 'FFFFFF', True, .025); ball((.31, s * .15, .47), .045, BRASS)
    ring((0, 0, .20), .345, .035, BOOT); box((.35, 0, .20), (.05, .14, .10), BRASS, bev=.02); ball((-.40, 0, .12), (.13, .05, .05), PINK, rot=(0, .5, 0)); finish('Torso')
    # head
    ball((0, 0, .30), (.42, .38, .36), FUR); ball((.26, 0, .20), (.27, .25, .20), FURL); ball((.44, 0, .23), (.13, .12, .11), PINK)
    for i in range(11): a = i / 11 * math.tau + .28; ball((.53, math.cos(a) * .125, .23 + math.sin(a) * .125), (.07, .042, .042), PINK if i % 2 else PINKD, seg=10, rot=(0, -math.sin(a) * .6, math.cos(a) * .6))
    ball((.55, 0, .23), .05, PINKD, seg=12)
    box((.36, 0, .055), (.20, .22, .035), DARK, bev=.015, rot=(0, .15, 0)); box((.43, .045, .06), (.03, .07, .06), 'FFFFFF', bev=.01); box((.43, -.045, .06), (.03, .07, .06), 'FFFFFF', bev=.01)
    for s in (-1, 1):
        ball((-.06, s * .36, .28), (.09, .05, .10), PINK)
        ring((.30, s * .17, .40), .125, .038, BRASS, rot=(0, math.pi / 2, s * .35)); ball((.30, s * .17, .40), (.06, .115, .115), 'F7FFFD', rot=(0, 0, s * .35), shade=.05); ball((.35, s * .185, .39), (.032, .062, .075), DARK, seg=12); ball((.378, s * .165, .42), (.012, .02, .022), 'FFFFFF', seg=8, shade=0)
        box((.37, s * .17, .545), (.07, .19, .05), '7A4A3A', bev=.022, rot=(s * -.32, .2, s * .2))
    cyl((-.02, 0, .50), .43, .09, 'FFFFFF', True, bev=.035); ball((-.04, 0, .52), (.37, .36, .30), 'FFFFFF', True); box((-.05, 0, .80), (.52, .10, .07), 'FFFFFF', True, .03, shade=0)
    cyl((.33, 0, .66), .12, .12, BRASS, rot=Y90); ball((.39, 0, .66), (.05, .095, .095), 'FFF9C9', shade=0); finish('Head', (1.6, 0, 0))
    # paw, points along +X
    ball((.05, 0, 0), (.17, .13, .17), PINK); cyl((-.08, 0, 0), .115, .10, 'FFFFFF', True, rot=Y90)
    for i in range(4): a = -.75 + i * .5; ball((.17 + .05 * math.cos(a), 0, .13 * math.sin(a) * 1.3), (.085, .05, .045), PINK, seg=10, rot=(0, -a * .7, 0)); cyl((.29, 0, .20 * math.sin(a)), .035, .13, 'FFF6E6', r2=.005, rot=(0, math.pi / 2 - a * .7, 0), bev=0, v=8)
    finish('Hand', (3, 0, 0))
    ball((.07, 0, .10), (.24, .14, .13), BOOT); ball((-.06, 0, .15), (.14, .13, .16), BOOT); box((.06, 0, .025), (.46, .27, .06), 'FFD9A0', bev=.025); ring((-.06, 0, .27), .11, .04, 'FFFFFF', True); box((.12, 0, .20), (.16, .10, .04), BRASS, bev=.02, rot=(0, .45, 0)); finish('Foot', (4, 0, 0))
    cyl((0, 0, .5), .075, 1, FUR, bev=0, v=12); finish('Limb', (5, 0, 0))
    # bazooka, grip at the origin, barrel along +X
    cyl((.18, 0, .10), .155, 1.25, '39C9BC', rot=Y90); cyl((.86, 0, .10), .24, .24, 'FF8A3C', r2=.19, rot=(0, -math.pi / 2, 0)); cyl((.985, 0, .10), .165, .03, DARK, rot=Y90, bev=0); cyl((-.52, 0, .10), .22, .22, 'FF8A3C', r2=.15, rot=Y90); cyl((-.64, 0, .10), .13, .03, DARK, rot=Y90, bev=0)
    for x in (.0, .42): ring((x, 0, .10), .165, .032, BRASS, rot=Y90)
    box((0, 0, -.12), (.12, .10, .28), BOOT, bev=.04, rot=(0, -.2, 0)); box((.40, 0, -.10), (.10, .09, .22), BOOT, bev=.035); box((.12, 0, .30), (.32, .07, .07), BOOT, bev=.03); cyl((.26, 0, .37), .055, .20, BRASS, rot=Y90); ball((.62, -.13, .14), (.10, .04, .07), 'FFF1DE'); finish('Bazooka', (0, 0, -1.6))
    cyl((.0, 0, 0), .11, .34, 'FFF1DE', rot=Y90); cyl((.27, 0, 0), .115, .22, 'FF4F5E', r2=.02, rot=Y90); ring((.12, 0, 0), .112, .022, BRASS, rot=Y90)
    for i in range(4): a = i * math.pi / 2 + .4; box((-.17, math.cos(a) * .13, math.sin(a) * .13), (.16, .03, .15), '39C9BC', bev=.012, rot=(a - math.pi / 2, 0, 0))
    finish('Rocket', (1.8, 0, -1.6))
    # drill worn on both paws during the dash
    n = 0
    for i in range(7): r = .52 * (1 - i / 7.6); ring((.12 + i * .155, 0, 0), r * .86, .075, BRASS if i % 2 else 'FF8A3C', rot=(0, math.pi / 2 + .22, 0))
    cyl((.62, 0, 0), .46, 1.25, STEEL, r2=.02, rot=Y90, bev=0); cyl((-.08, 0, 0), .54, .18, BOOT, rot=Y90); finish('Drill', (3, 0, -1.6))

def items():
    for n, (a, b) in enumerate((('E9A94A', '9C6A3A'), ('3E9BFF', 'DCEBFF'), ('B04CFF', 'F1DCFF'), ('FFC81F', 'FFF6CF'))):
        box((0, 0, 0), (.80, .74, .80), a if n else 'C98A48', bev=.06)
        for sx in (-1, 1):
            for sz in (-1, 1): box((sx * .37, 0, sz * .37), (.17, .82, .17), b, bev=.04)
            for sy in (-1, 1): box((sx * .37, sy * .34, 0), (.16, .15, .86), b, bev=.04)
        for sz in (-1, 1): box((0, -.35, sz * .37), (.86, .12, .15), b, bev=.04)
        ball((0, -.36, 0), (.20, .08, .20), BRASS if n != 3 else 'FF4F8E'); ball((0, -.42, 0), (.12, .06, .12), 'FFF6CF', shade=0); finish(f'Crate{n}', (n * 1.4, 0, 0))
    cyl((0, 0, .08), 1.15, .16, '2F3D78', bev=.05); cyl((0, 0, .20), .95, .12, 'FF8A3C', bev=.05); ring((0, 0, .27), .72, .06, 'FFF1A8', shade=0); cyl((0, 0, .29), .50, .10, '39C9BC', bev=.04)
    for i in range(3): box((0, -.98, .10), (.18, .05, .08), 'FFF1A8', bev=.01) if i == 0 else box(((i * 2 - 3) * .45, -.92, .10), (.18, .05, .08), 'FFF1A8', bev=.01, rot=(0, 0, (i * 2 - 3) * .4))
    finish('Pad', (0, 0, -2))
    cyl((0, 0, .9), .035, .9, DARK, bev=0, v=8); cyl((0, 0, .36), .26, .10, BRASS, r2=.10); ball((0, 0, .14), (.17, .17, .22), 'FFE9A0', shade=0)
    for i in range(4): a = i * math.pi / 2; box((math.cos(a) * .18, math.sin(a) * .18, .14), (.035, .035, .42), DARK, bev=.01)
    cyl((0, 0, -.08), .2, .06, BRASS); finish('Lamp', (3, 0, -2))
    for i, (x, h, t, r) in enumerate(((0, 1.7, .05, .30), (.36, 1.15, .42, .22), (-.36, 1.25, -.38, .24), (.16, .8, .75, .17), (-.18, .75, -.8, .16))):
        col = ('FF63C1', 'FF8AD4', 'E645B0', 'FFA6E0', 'FF7ACB')[i]; bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=r * .75, radius2=r, depth=h * .7, location=(0, 0, h * .35)); o = act(); o.location = (0, 0, 0)
        for v in o.data.vertices: v.co.z += h * .35
        for f in list(o.data.polygons): pass
        o.rotation_euler = (0, t, .4 + i); o.location = (x * .5, i % 2 * .15, 0); done(o, col, smooth=False, shade=.35); bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=r, radius2=.01, depth=h * .3); o = act()
        for v in o.data.vertices: v.co.z += h * .85
        o.rotation_euler = (0, t, .4 + i); o.location = (x * .5, i % 2 * .15, 0); done(o, 'FFD3F1', smooth=False, shade=.3)
    finish('Crystal', (5, 0, -2))
    lump((0, 0, 0), .5, 'FFFFFF', .5, 1.6, True, 2, 3); finish('Chunk', (6.6, 0, -2))

def nature():
    def tree(name, loc, c1, c2, h, s):
        random.seed(s)
        for i in range(6): t = i / 5; cyl((math.sin(t * 2.2) * .35 * h / 4, 0, t * h * .8), .26 - .13 * t, h * .2, '8A4B5E', r2=.24 - .13 * t, bev=0, v=10)
        tx = math.sin(2.2) * .35 * h / 4
        for i in range(8): a = i * 2.4; r = .95 if i else 0; lump((tx + math.cos(a) * r, math.sin(a) * r * .6, h + (.7 if i == 0 else random.uniform(-.35, .45))), random.uniform(.75, 1.1) if i else 1.15, c1 if i % 3 else c2, .22, 1.3, seed=i + s, sub=3, shade=.45)
        finish(name, loc)
    tree('TreeA', (0, 0, 0), 'FF7E8F', 'FFA58C', 3.2, 1); tree('TreeB', (4, 0, 0), 'FFB24A', 'FFD067', 2.4, 2)
    for i in range(5): lump((-.7 + i * .35, random.uniform(-.1, .2), .22 + .16 * (i % 2)), .42 - .05 * abs(i - 2), '2FC7A6' if i % 2 else '46DDB4', .2, 1.6, seed=i, shade=.4)
    for i in range(6): ball((-.7 + i * .28, -.33, .3 + .2 * (i % 2)), .06, 'FFE36B', seg=8)
    finish('Bush', (7, 0, 0))
    for x, h, r in ((0, .75, .36), (.42, .45, .22), (-.35, .38, .18)): cyl((x, 0, h / 2), .09, h, 'FFF1DE', r2=.07, bev=0, v=10); ball((x, 0, h), (r, r, r * .7), 'FF5D73'); [ball((x + math.cos(a) * r * .6, -abs(math.sin(a)) * r * .7, h + r * .42), .05, 'FFF6E6', seg=8) for a in (0.4, 1.6, 2.7)]
    finish('Mushroom', (9, 0, 0))
    for i in range(7): bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=.07, radius2=0, depth=.6, location=(-.3 + i * .1, 0, .24), rotation=(0, (i - 3) * .16, 0)); done(act(), '3AD6B0' if i % 2 else '27B898', shade=.6)
    finish('Tuft', (10.5, 0, 0))
    # signpost and mine cart give the surface a story
    cyl((0, 0, .7), .07, 1.4, '9C6A3A', bev=0, v=8); box((.18, -.06, 1.15), (.9, .08, .30), 'E9A94A', bev=.03, rot=(0, .08, 0)); box((-.12, -.06, .78), (.8, .08, .26), 'F0B65A', bev=.03, rot=(0, -.1, 0)); finish('Sign', (12, 0, 0))
    box((0, 0, .62), (1.5, .9, .7), '42549A', bev=.08); box((0, 0, .97), (1.62, 1.0, .12), '8FA3DE', bev=.04)
    for s in (-1, 1): [cyl((x, s * .42, .22), .22, .12, DARK, rot=X90) for x in (-.45, .45)]
    for i in range(9): lump((random.uniform(-.55, .55), random.uniform(-.25, .25), 1.02), random.uniform(.16, .28), random.choice(['FF63C1', 'FFC81F', '5FF0E4']), .4, 2, True, 1, i)
    finish('Cart', (14, 0, 0))

def far():
    # Backdrop, seen from far away: floating islands, mine towers, clouds
    def isle(name, loc, w, h, s, tower=False):
        random.seed(s); bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4); o = act()
        for v in o.data.vertices:
            c = v.co; n = noise.noise(c * 2.1 + Vector((s, 0, 0))); r = 1 + .28 * n
            c.x *= w * r; c.y *= w * .5 * r
            c.z = c.z * .10 * w * .3 if c.z > 0 else -h * (abs(c.z) ** .8) * (1 + .7 * noise.noise(Vector((c.x * .8 / w * 3, s, 0))))
        done(o, 'D98C7A', smooth=False, shade=.55); ball((0, 0, .06), (w * 1.02, w * .52, .5), '3CCBAA', shade=.3)
        for i in range(6): x = random.uniform(-.8, .8) * w; lump((x, random.uniform(-.2, .2) * w, random.uniform(.6, 1.1)), random.uniform(.6, 1.1), random.choice(['FF7E8F', 'FFA58C', 'FFB24A']), .25, 1.2, seed=i, shade=.4)
        if tower:
            for sx in (-1, 1): box((sx * .8, 0, 2.6), (.22, .3, 5.4), '5C4A8E', bev=.03, rot=(0, -sx * .22, 0))
            for z in (1.2, 2.6, 3.9): box((0, 0, z), (2.1 - z * .33, .2, .16), '7D68B4', bev=.02)
            box((0, 0, 5.2), (1.5, .8, .3), 'FF8A3C', bev=.05); ring((0, -.1, 5.95), .75, .10, BRASS, rot=X90)
            for i in range(3): box((0, -.1, 5.95), (1.45, .07, .08), BRASS, bev=.01, rot=(0, i * math.pi / 3, 0))
        finish(name, loc)
    isle('IsleA', (0, 0, 0), 5, 5, 1, True); isle('IsleB', (14, 0, 0), 3.4, 4, 2); isle('IsleC', (24, 0, 0), 7, 4.5, 3)
    for k, (n, loc) in enumerate((('CloudA', (0, 0, 12)), ('CloudB', (14, 0, 12)))):
        random.seed(k + 8)
        for i in range(9): x = -4 + i; r = 1.5 - abs(i - 4 + k) * .22 + random.uniform(-.1, .3); ball((x * (1 - .2 * k), random.uniform(-.4, .4), r * .5), (max(r, .5) * 1.1, max(r, .5) * .8, max(r, .5) * .85), 'FFFFFF', shade=.35)
        finish(n, loc)

{'hero': hero, 'items': items, 'nature': nature, 'far': far}[group]()
objs = [o for o in sc.objects if o.type == 'MESH']; print('TRIS', {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objs})
keep = {o: o.location.copy() for o in objs}
for o in objs: o.location = (0, 0, 0)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, group + '.fbx'), object_types={'MESH'}, colors_type='LINEAR', prioritize_active_color=True, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='OFF', add_leaf_bones=False)
for o, l in keep.items(): o.location = l
m = bpy.data.materials.new('v'); m.use_nodes = True; nt = m.node_tree; b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value = .6; at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'Col'; mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.inputs['A'].default_value = (*lin('3E7BFF'), 1); nt.links.new(at.outputs['Alpha'], mx.inputs['Factor']); nt.links.new(at.outputs['Color'], mx.inputs['B']); nt.links.new(mx.outputs['Result'], b.inputs['Base Color'])
for o in objs: o.data.materials.append(m)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, f'models_{group}.blend'), compress=True)
if len(args) > 1:
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]; bpy.context.view_layer.update(); pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    x0, x1, z0, z1 = min(p.x for p in pts), max(p.x for p in pts), min(p.z for p in pts), max(p.z for p in pts); cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = (x1 - x0) * 1.05; cam.data.clip_end = 500
    d = Vector((.35, -1, .25)).normalized(); cam.location = Vector(((x0 + x1) / 2, 0, (z0 + z1) / 2)) + d * 60; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    s = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); s.data.energy = 3; s.rotation_euler = (.7, -.4, 0); sc.collection.objects.link(s); w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.55, .75, .9, 1); bg.inputs[1].default_value = .7
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 16; sc.cycles.use_denoising = True; sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x = 1100; sc.render.resolution_y = max(200, int(1100 * (z1 - z0 + .3) / (x1 - x0))); sc.render.filepath = args[1]; bpy.ops.render.render(write_still=True)

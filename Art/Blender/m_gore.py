# Debris and remains: rock shards, splinters, brick bits, rock columns, bone fragments, torn cloth, a dented iron plate, curse shards.
# blender -b --factory-startup -t 4 -P m_gore.py -- [preview.png]
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
import bmesh

def paint(o, f, flat=False):
    """Bake modifiers and colour every corner with f(position, normal, area) -> r, g, b, a."""
    bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); me.transform(o.matrix_world); bpy.data.objects.remove(o); d = bpy.data.objects.new('p', me); sc.collection.objects.link(d); me.materials.clear(); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER')
    for p in me.polygons:
        p.use_smooth = not flat
        for li in p.loop_indices: l = me.loops[li]; a.data[li].color = f(me.vertices[l.vertex_index].co, p.normal, p.area)
    CUR.append(d); return d
def cut(size, planes, seed, col='EDEDED', bev=.03, stretch=(1, 1, 1), at=(0, 0, 0), taper=1):
    """A block chopped by random planes, with worn pale edges and dark undersides baked into the colours."""
    r = random.Random(seed); bpy.ops.mesh.primitive_cube_add(size=1); o = act(); o.scale = size; bpy.ops.object.transform_apply(scale=True); bm = bmesh.new(); bm.from_mesh(o.data)
    for v in bm.verts:
        if v.co.z > 0: v.co.x *= taper; v.co.y *= taper
    for _ in range(planes):
        n = Vector((r.gauss(0, 1) / stretch[0], r.gauss(0, 1) / stretch[1], r.gauss(0, 1) / stretch[2])).normalized(); ext = max(v.co.dot(n) for v in bm.verts); g = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=n * ext * r.uniform(.62, .86), plane_no=n, clear_outer=True); e = [x for x in g['geom_cut'] if isinstance(x, bmesh.types.BMEdge)]
        if e: bmesh.ops.contextual_create(bm, geom=e)
    bm.to_mesh(o.data); bm.free(); o.location = at; m = o.modifiers.new('b', 'BEVEL'); m.width = bev; m.segments = 1; m.limit_method = 'ANGLE'; m.angle_limit = .35; c = lin(col); big = size[0] * size[2] * .05
    return paint(o, lambda v, n, a: (*[min(1, x * (1.35 if a < big else 1) * (.80 + .22 * n.z) * (.95 + .3 * noise.noise(v * 4))) for x in c], 1), True)
def bone(name, L, R, seed, x):
    r = random.Random(seed); bm = bmesh.new(); N, S = 9, 9; rings = []
    for i in range(N):   # shaft with a knuckle at one end, broken off at the other
        t = i / (N - 1); rad = R * (1.0 + 1.1 * math.exp(-((t - .07) / .11) ** 2) + .25 * t); row = []
        for k in range(S): a = k / S * 6.283; q = rad * (1 + .35 * math.cos(a * 2) * math.exp(-(t / .16) ** 2)) * r.uniform(.94, 1.06); xx = (t - .5) * L + (r.uniform(-.12, .16) * L if i == N - 1 else 0); row.append(bm.verts.new((xx, math.cos(a) * q, math.sin(a) * q + .10 * L * math.sin(t * 3))))
        rings.append(row)
    for i in range(N - 1):
        for k in range(S): bm.faces.new((rings[i][k], rings[i][(k + 1) % S], rings[i + 1][(k + 1) % S], rings[i + 1][k]))
    bm.faces.new(rings[0]); c = bm.verts.new((L * .40, 0, .02))
    for k in range(S): bm.faces.new((rings[-1][(k + 1) % S], c, rings[-1][k]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new('b'); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new('b', me); sc.collection.objects.link(o); cb, cr = lin('C9B99A'), lin('5A0D10')
    def f(v, n, a): b = min(1, max(0, (v.x / L - .12) * 3 + noise.noise(v * 9) * .9)); k = .75 + .3 * n.z + .15 * noise.noise(v * 14); return (*[(p * (1 - b) + q * b) * k for p, q in zip(cb, cr)], 1)
    paint(o, f); finish(name, (x, 0, 0))
def cloth(name, w, h, seed, x):
    r = random.Random(seed); NX, NY = 9, 11; bm = bmesh.new(); g = {}
    for i in range(NX):
        for j in range(NY): u, v = i / (NX - 1) - .5, j / (NY - 1) - .5; g[i, j] = bm.verts.new((u * w * (1 - .25 * (v + .5)) + r.uniform(-.01, .01), math.sin(u * 9 + v * 4 + seed) * .055 + math.sin(v * 7 + seed) * .07, v * h + (r.uniform(-.05, .11) * h if j == 0 else 0)))
    for i in range(NX - 1):
        for j in range(NY - 1):
            if (j < 4 and (i * 7 + seed) % 5 == 0 and r.random() < .75) or (i in (0, NX - 2) and r.random() < .22): continue     # rips and frayed sides
            bm.faces.new((g[i, j], g[i + 1, j], g[i + 1, j + 1], g[i, j + 1]))
    for v in [v for v in bm.verts if not v.link_faces]: bm.verts.remove(v)
    me = bpy.data.meshes.new('c'); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new('c', me); sc.collection.objects.link(o); m = o.modifiers.new('s', 'SOLIDIFY'); m.thickness = .022
    def f(v, n, a): k = max(.12, .50 + .30 * noise.noise(v * 5) + 2.4 * v.y); b = noise.noise(v * 3.1 + Vector((seed, 0, 0))) - v.z / h * .6 > .30; return (*[p * k for p in (lin('5A0D10') if b else (.75, .72, .68))], 1 if b else 0)
    paint(o, f); finish(name, (x, 0, 0))
def plate(x):
    """Half of a riveted iron shoulder guard, bent and torn."""
    bpy.ops.mesh.primitive_uv_sphere_add(segments=26, ring_count=16); o = act(); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < .05 + .22 * math.sin(v.co.x * 5) * (v.co.y > 0)], context='VERTS')
    for v in bm.verts:
        v.co = Vector((v.co.x * .36, v.co.y * .26, v.co.z * .24))
        for c, rad, dep in ((Vector((.10, -.20, .14)), .16, .08), (Vector((-.2, .03, .2)), .13, .05)): d = (v.co - c).length; v.co += (Vector((0, 0, .02)) - c).normalized() * dep * math.exp(-(d / rad) ** 2 * 2)
    bm.to_mesh(o.data); bm.free(); m = o.modifiers.new('s', 'SOLIDIFY'); m.thickness = .03; m.offset = 1; c, rust, bl = lin('4A4B4C'), lin('5C3524'), lin('5A0D10')
    def f(v, n, a): t = min(1, max(0, noise.noise(v * 7) * 1.4 + noise.noise(v * 19) + .3 - v.z)); k = .7 + .5 * noise.noise(v * 11) + v.z * .9; b = noise.noise(v * 5 + Vector((8, 2, 5))) > .32; return (*[max(.004, p * k) for p in (bl if b else [p * (1 - t) + q * t for p, q in zip(c, rust)])], 1)
    paint(o, f); box((0, 0, .245), (.52, .07, .03), '2E2F30', bev=.01, seg=1, smooth=False)
    for i in range(5): ball(((i - 2) * .11, 0, .268 - abs(i - 2) * .012), .022, '8A6630', seg=6)
    box((-.12, -.27, -.04), (.05, .02, .24), '3B2516', bev=.006, rot=(.25, .3, 0), seg=1); finish('PlateOff', (x, 0, 0))

cut((1, .8, .72), 22, 5); finish('ShardA', (0, 0, 0))
cut((1, .55, .5), 15, 12); finish('ShardB', (1.3, 0, 0))
cut((1.25, .17, .22), 5, 7, bev=.012, stretch=(3, 1, 1)); cut((.8, .10, .12), 4, 8, 'D8D8D8', bev=.008, stretch=(3, 1, 1), at=(.12, .02, .1)); finish('Splinter', (2.7, 0, 0))
cut((1, .5, .42), 3, 21, bev=.035); finish('BrickBit', (4.1, 0, 0))
bone('BoneA', .62, .052, 2, 5.2); bone('BoneB', .36, .042, 5, 6.0); cloth('ClothA', .62, .85, 1, 6.8); cloth('ClothB', .42, .55, 3, 7.7); plate(8.6)
cut((.62, .55, 2), 7, 31, bev=.04, stretch=(1, 1, 3), taper=.62); cut((.40, .40, 1.3), 5, 34, bev=.035, stretch=(1, 1, 3), taper=.5, at=(.36, -.1, -.34)); finish('Column', (9.8, 0, 0))
cut((.17, .10, 1), 6, 41, bev=.012, stretch=(1, 1, 5), taper=.35); finish('CurseShard', (10.9, 0, 0))
export()

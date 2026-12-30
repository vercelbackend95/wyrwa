# Dressing of the mine and the deep: old iron, split timber, bones, roots, fungus, one huge fossil.
# Vertex alpha 0 marks parts that glow by themselves (flame coals, fungus caps). Origin: where the thing is held.
# blender -b --factory-startup -t 4 -P m_under.py -- [preview.png]
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
import kit
IRON, RUST, WOOD, WOODD, BONE, BONED, ROOT, STONE = '3A3633', '6B3B22', '5B3F2A', '3E2B1E', 'B7A585', '8C7A5E', '3D2C22', '46444A'
R = random.uniform
# Pictures of the surfaces: every part is unwrapped along its own length and takes timber, iron, bone, slate or bark (see m_nature.py and Dress.hlsl)
KIND = {IRON: ((9, 1), 'B2B4B6'), RUST: ((9, 1), 'B68C70'), '2A211B': ((9, 3), '6A5C50'), WOOD: ((9, 0), 'BEAC98'), WOODD: ((9, 0), '9A8878'), 'A07A50': ((9, 0), 'E0C8A4'), BONE: ((9, 2), 'C6BCA4'), BONED: ((9, 2), 'A4977E'), 'C9BB97': ((9, 2), 'D4CAB0'), 'C2B28C': ((9, 2), 'D0C4A4'), '6A5A45': ((9, 2), '8C7C64'), STONE: ((1, None), 'B4B4BC'), ROOT: ((7, None), 'B4A494'), '4A3629': ((7, None), 'C4B09C')}
plain = kit.done
def done(o, col, team=False, shade=.22, smooth=True):
    k = None if team else KIND.get(col); d = plain(o, k[1] if k else col, team, shade, smooth); me = d.data; ul = me.uv_layers.get('UV') or me.uv_layers.new(name='UV')
    for l in list(me.uv_layers):
        if l.name != 'UV': me.uv_layers.remove(l)
    ul = me.uv_layers['UV']
    if not k or len(me.vertices) < 3:
        for q in ul.data: q.uv = (0, 0)
        return d
    import numpy as np
    (layer, strip), _ = k; P = np.array([v.co for v in me.vertices]); m = P.mean(0); w, E = np.linalg.eigh(np.cov((P - m).T) + np.eye(3) * 1e-9); ax = Vector(E[:, 2]); a2 = Vector(E[:, 1]); o1, o2 = R(0, 3), R(0, 1); du, dv = (.36, 1.4) if strip is not None else (.30, .30)
    if strip == 2: du, dv = .22, .85
    for p in me.polygons:
        n = p.normal; t = ax if abs(n.dot(ax)) < .8 else a2; u = (t - n * t.dot(n)).normalized(); s = n.cross(u)
        for i in p.loop_indices: q = me.vertices[me.loops[i].vertex_index].co - Vector(m); x, y = q.dot(u) * du + o1, q.dot(s) * dv + o2; x, y = (y, x) if layer == 7 else (x, y); ul.data[i].uv = (x + 100 * (layer + 1), y if strip is None else y + 100 * (strip + 1))
    return d
kit.done = done
def ring(p, R0, r, col, team=False, rot=(0, 0, 0), **k):   # lighter than the one in kit: chains need hundreds
    n = 12 if R0 < .1 else 24; bpy.ops.mesh.primitive_torus_add(major_radius=R0, minor_radius=r, major_segments=n, minor_segments=6 if R0 < .1 else 8, location=p, rotation=rot); return done(act(), col, team, **k)
def sculpt(first, col, voxel, tris, cuts=(), amp=.05, freq=2.5):
    """Melt the parts made since index first into one skin, carve hollows, roughen, thin out. Hollows are painted dark."""
    parts = CUR[first:]; del CUR[first:]
    for o in sc.objects: o.select_set(False)
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1: bpy.ops.object.join()
    o = act(); o.data.color_attributes.remove(o.data.color_attributes['Col'])
    def mod(kind, **k):
        m = o.modifiers.new('m', kind)
        for a, b in k.items(): setattr(m, a, b)
        bpy.ops.object.modifier_apply(modifier='m')
    mod('REMESH', mode='VOXEL', voxel_size=voxel); mod('SMOOTH', factor=.5, iterations=3)
    for p, s in cuts:
        bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, location=p); c = act(); c.scale = s; bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); bpy.context.view_layer.objects.active = o; mod('BOOLEAN', operation='DIFFERENCE', object=c, solver='EXACT'); bpy.data.objects.remove(c)
    for v in o.data.vertices: q = v.co; v.co = q + v.normal * (noise.noise(q * freq) * amp + noise.noise(q * freq * 3.1) * amp * .45)
    n = sum(len(p.vertices) - 2 for p in o.data.polygons); mod('DECIMATE', ratio=min(1, tris * 4 / n)); d = done(o, col, shade=.18); a = d.data.color_attributes['Col'].data
    for l in d.data.loops:
        q = d.data.vertices[l.vertex_index].co
        for p, s in cuts:
            e = Vector([(q[i] - p[i]) / s[i] for i in range(3)]).length
            if e < 1.12: f = .10 if e < 1.04 else .45; c = a[l.index].color; a[l.index].color = (c[0] * f, c[1] * f, c[2] * f, c[3])
    return d

def rough(o, amp, freq, seed=0):
    for v in o.data.vertices: v.co += noise.noise_vector(v.co * freq + Vector((seed * 3.7, seed, seed * 1.9))) * amp
def end(name, loc, wear=.55, dirt=.45, freq=3.0, stain=None):
    """Join, then paint age: pale worn edges, dark hollows, patches of dirt or rust."""
    o = finish(name, loc); me = o.data; me.update(); n = len(me.vertices); cur = [0.0] * n; cnt = [0] * n
    for e in me.edges:
        a, b = e.vertices; d = (me.vertices[b].co - me.vertices[a].co)
        if d.length < 1e-6: continue
        d.normalize(); cur[a] -= me.vertices[a].normal.dot(d); cur[b] += me.vertices[b].normal.dot(d); cnt[a] += 1; cnt[b] += 1
    col = me.color_attributes['Col'].data; st = [min(1, x * 5 + .04) for x in lin(stain)] if stain else None
    for l in me.loops:
        i = l.vertex_index; c = cur[i] / max(cnt[i], 1); p = me.vertices[i].co; q = noise.noise(p * freq) * .5 + noise.noise(p * freq * 2.7) * .3
        k = 1 + wear * max(0, min(1, c * 1.6)) - .5 * max(0, min(1, -c * 1.8)) + dirt * q; r, g, b, a = col[l.index].color
        if st and a > .5: m = max(0, min(1, q * 2.2 + .15)); r, g, b = (x + (y - x) * m * .75 for x, y in zip((r, g, b), st))
        if a > .5: col[l.index].color = (max(0, r * k), max(0, g * k), max(0, b * k), a)
    return o
def beam(a, b, w, col=WOOD, seed=0, d=None, bow=.03):
    """A hand-cut timber from a to b with split, uneven faces."""
    a, b = Vector(a), Vector(b); L = (b - a).length; bpy.ops.mesh.primitive_cube_add(size=1); o = act(); o.scale = (w, d or w, L); bpy.ops.object.transform_apply(scale=True)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.object.mode_set(mode='OBJECT')
    m = o.modifiers.new('s', 'SUBSURF'); m.subdivision_type = 'SIMPLE'; m.levels = 2; bpy.ops.object.modifier_apply(modifier='s')
    for v in o.data.vertices: t = v.co.z / L; n = noise.noise(Vector((v.co.x * 9 + seed, v.co.y * 9, v.co.z * 1.1))); v.co.x += n * w * .16 + math.sin(t * 3 + seed) * bow; v.co.y += noise.noise(Vector((v.co.y * 8, v.co.x * 9 + seed, v.co.z * 1.3))) * w * .14
    m = o.modifiers.new('b', 'BEVEL'); m.width = w * .07; m.segments = 1; m.limit_method = 'ANGLE'; m.angle_limit = .9
    o.location = (a + b) / 2; o.rotation_euler = (b - a).to_track_quat('Z', 'Y').to_euler(); return done(o, col, smooth=False, shade=.12)
def bar(a, b, r, col=IRON, v=6):
    a, b = Vector(a), Vector(b); return cyl((a + b) / 2, r, (b - a).length, col, bev=0, v=v, rot=(b - a).to_track_quat('Z', 'Y').to_euler(), shade=.1)
def tube(pts, rs, col, v=7, seed=0, amp=0, smooth=True, squash=1):
    """A tapering tube through points: roots, ribs, claws, bones."""
    vs, fs = [], []; pts = [Vector(p) for p in pts]; up = Vector((0, 1, 0)); v = max(v, int(v * 1.8)); step = 1
    if len(pts) > 2:                                                             # a round line instead of straight pieces
        step = 3; m = len(pts); P, Q = [], []; g = lambda a, i: a[max(0, min(m - 1, i))]
        for i in range(m - 1):
            for k in range(step): t = k / step; w = (-.5 * t + t * t - .5 * t ** 3, 1 - 2.5 * t * t + 1.5 * t ** 3, .5 * t + 2 * t * t - 1.5 * t ** 3, -.5 * t * t + .5 * t ** 3); P.append(sum((g(pts, i - 1 + j) * w[j] for j in range(4)), Vector())); Q.append(max(.002, sum(g(rs, i - 1 + j) * w[j] for j in range(4))))
        pts, rs = P + [pts[-1]], Q + [rs[-1]]
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); x = t.cross(up); x = x.normalized() if x.length > .01 else Vector((1, 0, 0)); y = x.cross(t)
        for k in range(v): a = k / v * math.tau; q = 1 + amp * noise.noise(Vector((i / step * .8 + seed, math.cos(a) * 1.4, math.sin(a) * 1.4 + seed))); vs.append(p + (x * math.cos(a) + y * math.sin(a) * squash) * rs[i] * q)
    for i in range(len(pts) - 1):
        for k in range(v): fs.append((i * v + k, i * v + (k + 1) % v, (i + 1) * v + (k + 1) % v, (i + 1) * v + k))
    fs += [tuple(reversed(range(v))), tuple(range(len(vs) - v, len(vs)))]; me = bpy.data.meshes.new('t'); me.from_pydata(vs, [], fs); me.update(); o = bpy.data.objects.new('t', me); sc.collection.objects.link(o); return done(o, col, smooth=smooth, shade=.15)
def curve(f, n): return [f(i / (n - 1)) for i in range(n)]
def coals(p, r, n, s, h=.06):
    for i in range(n): a, q = R(0, 6.28), math.sqrt(R(0, 1)) * r; lump((p[0] + math.cos(a) * q, p[1] + math.sin(a) * q, p[2] + R(0, h)), R(.05, .09), 'FF5A18' if i % 3 else '2A1712', .3, 5, True, 1, i + s, team=i % 3 > 0, shade=.3)
def skull(p, s, face=1, col=BONE, horns=False):
    """A beast's skull seen from the side: heavy brow, deep sockets, long jaw. face 1 looks right."""
    x, y, z = p; f = face; k = len(CUR); g = s
    def at(a, b, c): return Vector((x + a * g * f, y + b * g, z + c * g))
    lump(at(-.04, 0, .27), (.25 * g, .18 * g, .20 * g), col, .12, 3, sub=3); lump(at(.24, 0, .20), (.27 * g, .10 * g, .10 * g), col, .1, 3, sub=3); lump(at(.12, 0, .36), (.17 * g, .17 * g, .06 * g), col, sub=2)
    for q in (-1, 1): tube([at(-.02, q * .15, .14), at(.12, q * .16, .15), at(.26, q * .10, .15)], [.035 * g, .04 * g, .03 * g], col)
    sculpt(k, col, .022 * g, 620, [(at(.11, -.15, .27), (.078 * g, .10 * g, .075 * g)), (at(.11, .15, .27), (.078 * g, .10 * g, .075 * g)), (at(.47, 0, .24), (.07 * g, .045 * g, .045 * g)), (at(-.10, -.18, .22), (.06 * g, .06 * g, .09 * g))], .012 * g, 9 / g)
    for q in (-1, 1): tube([at(-.08, q * .12, .16), at(-.02, q * .13, .03), at(.16, q * .10, -.01), at(.44, q * .04, .02)], [.035 * g, .045 * g, .036 * g, .022 * g], col, v=6)
    for i in range(5): h = .07 if i != 3 else .12; cyl(at(.17 + i * .065, -.075, .10 - h * .4), .017 * g, h * g, 'C9BB97', r2=.003, bev=0, v=4, rot=(math.pi, 0, 0))
    if horns:
        for q in (-1, 1): tube(curve(lambda t: at(-.06 - .42 * t, q * (.13 + .20 * math.sin(t * 2)), .40 + .30 * t - .34 * t * t), 8), [.062 * g, .060 * g, .054 * g, .045 * g, .036 * g, .026 * g, .015 * g, .004 * g], '6A5A45', v=7, amp=.25)

def fires():
    # torch in an iron bracket; origin on the wall, fire at (0, -.55, .62)
    box((0, 0, 0), (.20, .07, .46), IRON, bev=.02); [cyl((0, -.05, q), .032, .04, RUST, rot=X90, bev=0, v=6) for q in (-.16, .16)]
    bar((0, -.02, -.10), (0, -.42, .10), .030); ring((0, -.42, .12), .085, .022, IRON); beam((0, -.33, -.26), (0, -.52, .42), .085, WOODD, 3, bow=0)
    for i in range(4): ring((0, -.505 - .012 * i, .36 + i * .055), .062 + .012 * (i % 2), .030, '2A211B', rot=(.28, .1 * i, 0))
    coals((0, -.54, .53), .06, 7, 4); end('UTorch', (0, 0, 0), stain=RUST)
    # fire basket on three chains; origin at the ceiling, coals at z -2.05
    for k in range(3):
        a = k * 2.094 + .5; x, y = math.cos(a) * .40, math.sin(a) * .40
        for i in range(12): t = (i + .5) / 12; ring((x * t, y * t, -.10 - t * 1.80), .052, .015, IRON, rot=(math.pi / 2, 0, a + (i % 2) * 1.57))
    cyl((0, 0, -.05), .09, .10, IRON, v=8); ring((0, 0, -1.92), .41, .032, IRON); ring((0, 0, -2.20), .28, .026, IRON)
    for k in range(10): a = k * .628; bar((math.cos(a) * .42, math.sin(a) * .42, -1.84), (math.cos(a) * .27, math.sin(a) * .27, -2.24), .020, v=5)
    cyl((0, 0, -2.25), .28, .04, IRON, v=12); tube([(0, 0, -2.25), (0, 0, -2.36), (0, 0, -2.52)], [.07, .05, .006], IRON, v=6); coals((0, 0, -2.10), .27, 26, 9, .14); end('UBasket', (3, 0, 3), stain=RUST)
    # low standing brazier; origin at the floor, coals at z .62
    for k in range(3): a = k * 2.094 + .5; tube([(math.cos(a) * .42, math.sin(a) * .30, 0), (math.cos(a) * .16, math.sin(a) * .13, .28), (math.cos(a) * .30, math.sin(a) * .24, .52)], [.035, .03, .03], IRON, v=5)
    cyl((0, 0, .50), .20, .20, IRON, r2=.40, v=12, bev=.02); ring((0, 0, .61), .40, .034, IRON); [cyl((math.cos(a * .785) * .33, math.sin(a * .785) * .33, .52), .028, .03, RUST, bev=0, v=6, rot=(0, 1.2, a * .785)) for a in range(8)]
    coals((0, 0, .60), .32, 30, 2, .10); end('UBrazier', (6, 0, 0), stain=RUST)
    # candle stubs on a melted lump; flames at the wick tips are drawn in the game
    lump((0, 0, .03), (.34, .24, .06), 'B09A72', .3, 5, sub=3)
    for x, y, h, r in ((0, 0, .34, .06), (.16, .05, .20, .05), (-.15, -.03, .24, .052), (.05, -.13, .12, .045), (-.27, .07, .10, .04)):
        cyl((x, y, h / 2), r, h, 'C9B48A', r2=r * .86, bev=.01, v=9, shade=.5); tube([(x + r * .8, y - .02, h), (x + r, y - .03, h * .55), (x + r * 1.05, y - .03, h * .3)], [.012, .018, .010], 'D6C49C', v=5); cyl((x, y, h + .02), .008, .05, '1A1310', bev=0, v=4)
    end('UCandles', (8.5, 0, 0), wear=.2)

def mine():
    # posts carry a slanted, split head piece, so none of it looks like a floor
    beam((0, 0, 0), (.06, 0, 3.0), .30, WOOD, 1); beam((-.42, .02, 2.72), (.50, -.02, 3.02), .24, WOODD, 5); beam((.05, -.10, 2.0), (.55, -.10, 2.82), .13, WOODD, 7); box((.03, -.165, 2.62), (.36, .03, .10), IRON, bev=.01); [cyl((x, -.19, 2.62), .026, .03, RUST, rot=X90, bev=0, v=6) for x in (-.09, .15)]
    end('UPost', (0, 0, 6), stain=WOODD)
    beam((0, 0, 0), (.10, 0, 1.55), .30, WOOD, 11)
    for i in range(6): a = i * 1.05; tube([(.10 + math.cos(a) * .08, math.sin(a) * .08, 1.45), (.11 + math.cos(a) * .10, math.sin(a) * .10, 1.72 + R(0, .28))], [.06, .004], 'A07A50', v=4, smooth=False)
    beam((.85, -.04, .02), (.22, .05, 1.22), .20, WOODD, 13); beam((-.75, -.12, .10), (.10, -.18, .14), .17, WOODD, 17); end('UPostBroken', (2.4, 0, 6), stain=WOODD)
    beam((-.9, 0, -.2), (.75, 0, 1.75), .22, WOOD, 21); beam((.8, .12, -.15), (-.45, .12, 1.45), .18, WOODD, 23); tube([(.75, 0, 1.70), (.92, .02, 2.0)], [.07, .004], 'A07A50', v=4, smooth=False); end('UPlanks', (4.8, 0, 6), stain=WOODD)
    for i in range(17): ring((0, 0, -.09 - i * .175), .068, .022, IRON, rot=(math.pi / 2, 0, (i % 2) * 1.57 + .3))
    tube(curve(lambda t: (math.sin(t * 4.0) * .15 * t, 0, -3.05 - t * .34), 8), [.03, .036, .04, .042, .04, .034, .024, .006], RUST, v=6); end('UChain', (6.6, 0, 9), stain=RUST)
    # empty hanging cage, one bar bent out
    for i in range(7): ring((0, 0, -.09 - i * .165), .062, .020, IRON, rot=(math.pi / 2, 0, (i % 2) * 1.57))
    for r, z in ((.16, -1.24), (.44, -1.52), (.47, -2.10), (.44, -2.66)): ring((0, 0, z), r, .026, IRON)
    for k in range(10):
        a = k * .628; c, s = math.cos(a), math.sin(a); g = .20 if k == 7 else 0; tube([(c * .14, s * .14, -1.24), (c * .44, s * .44, -1.52), (c * (.47 + g), s * (.47 + g), -2.05), (c * .44, s * .44, -2.66)], [.020] * 4, IRON, v=5)
    cyl((0, 0, -2.68), .43, .05, RUST, v=14); lump((.08, 0, -2.60), (.20, .15, .07), BONED, .4, 4, sub=2); end('UCage', (8.6, 0, 9), stain=RUST)
    # torn-up rail: sleepers askew, one rail curling into the air
    for i in range(5): beam((-1.6 + i * .8 + R(-.08, .08), -.55, .04), (-1.6 + i * .8 + R(-.1, .1), .55, .05 + R(0, .05)), .17, WOODD, i + 30, d=.10)
    for y in (-.34, .34): P = curve(lambda t: (-1.9 + 3.9 * t, y, .15 + (max(0, t - .72) ** 2 * 7 if y < 0 else 0)), 9); tube(P, [.045] * 9, RUST, v=4, smooth=False); tube([(p[0], p[1], p[2] - .055) for p in P], [.032] * 9, IRON, v=4, smooth=False, squash=2)
    end('URail', (12, 0, 6), stain=RUST)
    # dead ore cart on its side
    box((0, 0, .42), (1.05, .62, .62), IRON, bev=.04, rot=(0, .42, 0)); box((-.03, 0, .47), (.90, .50, .60), '151210', bev=.03, rot=(0, .42, 0)); ring((-.42, -.36, .20), .17, .04, RUST, rot=X90); ring((.40, -.36, .46), .17, .04, RUST, rot=X90)
    for i in range(6): lump((R(-.95, -.45), R(-.3, .2), .08), R(.08, .17), STONE, .4, 3, True, 1, i)
    end('UOreCart', (15, 0, 6), stain=RUST)

def dead():
    for i in range(11):
        a, x, y = R(-.5, .5), R(-.5, .5), R(-.2, .2); z = .05 + .13 * (1 - abs(x) * 2) * R(.2, 1); d = Vector((math.cos(a), math.sin(a) * .5, R(-.25, .35))) * R(.16, .28); p = Vector((x, y, z)); tube([p - d, p - d * .8, p, p + d * .8, p + d], [.045, .028, .020, .028, .048], BONE if i % 3 else BONED, v=5)
    skull((-.12, -.20, .12), .72, 1); skull((.42, -.12, .02), .50, -1, BONED); end('UBones', (0, 0, 3.6), stain='4A3A28')
    skull((0, 0, 0), 1.25, 1, BONE, True); end('USkull', (2.2, 0, 3.6), stain='4A3A28')
    # a ribcage sunk in the ground
    for i in range(6): h = .85 - abs(i - 2) * .12; x = -.62 + i * .25; [tube(curve(lambda t: (x + .16 * t, q * (.10 + .34 * math.sin(t * 2.6)), h * math.sin(.35 + t * 1.45) - .22), 7), [.032, .036, .036, .032, .027, .02, .007], BONE, v=5) for q in (-1, 1)]
    tube(curve(lambda t: (-.85 + 1.8 * t, 0, .62 + .16 * math.sin(t * 3.1) - .3 * t * t), 10), [.05, .075, .055, .078, .055, .078, .055, .07, .05, .02], BONED, v=6); end('URibs', (4.4, 0, 3.6), stain='4A3A28')
    # the giant in the wall: half relief, back towards +Y. About 15 wide, 6 tall, faces left, neck broken
    S = lambda t: Vector((-3.9 + 11.6 * t, .10 + .25 * t, 1.55 + 2.1 * math.sin(t * 2.6 + .25) - 2.2 * t ** 3 + .16 * math.sin(t * 19)))
    k0 = len(CUR)
    for i in range(27):
        t = i / 26; p = S(t); k = .40 * (1 - .74 * t); q = (S(min(1, t + .02)) - S(max(0, t - .02))).normalized(); n = Vector((-q.z, 0, q.x)); tilt = R(-.25, .25)
        tube([p - q * k * .62, p - q * k * .45, p, p + q * k * .45, p + q * k * .62], [k * .80, k * .92, k * .58, k * .92, k * .80], BONE, v=9); tube([p + n * k * .5, p + n * k * 1.3 + q * k * tilt, p + n * k * (2.5 + .5 * math.sin(i * 1.3)) + q * k * (.9 + tilt)], [k * .34, k * .22, k * .10], BONE, v=6, squash=.5); tube([p, p + Vector((0, -k * 1.1, 0)) - n * k * .5], [k * .34, k * .16], BONE, v=6)
    sculpt(k0, BONE, .06, 3000, amp=.025, freq=4)
    for i in range(12):
        t = .06 + i * .043; p = S(t); L = 2.9 * math.sin(.72 + i * .175); m = (1, 1, .9, 1, .42, 1, 1, .95, .60, 1, 1, .5)[i]; j = R(-.16, .16)
        tube(curve(lambda u: p + Vector((.25 * u + (.75 + j) * math.sin(u * 2.4 * m), -.10 - .40 * math.sin(u * 2.7 * m), -L * u * m)), 9), [.15, .17, .14, .125, .12, .11, .09, .07, .055 if m < .7 else .02], BONE if i % 3 else BONED, v=7, seed=i, amp=.3, squash=.62)
    # skull, jaws torn open
    c = Vector((-5.9, 0, 1.15)); C = lambda a, b, d: c + Vector((a, b, d)); k0 = len(CUR)
    lump(C(.95, .1, .50), (.95, .55, .62), BONE, .15, 1.4, sub=3); lump(C(-.55, .05, .22), (1.75, .36, .36), BONE, .12, 1.6, sub=3); lump(C(-1.75, .05, .20), (.55, .33, .30), BONE, .1, 2, sub=3)
    tube([C(1.7, 0, 1.0), C(.9, -.22, 1.10), C(.0, -.30, .86), C(-.7, -.25, .60)], [.12, .24, .22, .08], BONE); tube([C(1.45, -.30, .10), C(.7, -.46, .02), C(-.3, -.36, .02)], [.14, .15, .10], BONE); tube([C(1.5, -.1, .9), C(1.55, -.35, .4), C(1.35, -.28, -.25)], [.18, .17, .15], BONE); tube([C(1.6, .1, .95), C(2.3, .15, 1.45)], [.22, .05], BONE)
    sculpt(k0, BONE, .05, 2300, [(C(.28, -.50, .48), (.40, .42, .27)), (C(1.08, -.55, .50), (.26, .36, .36)), (C(-.55, -.45, .36), (.26, .22, .11)), (C(-2.0, -.30, .40), (.20, .22, .09))], .035, 3)
    k0 = len(CUR); tube([C(1.42, -.16, -.25), C(1.25, -.24, -.72), C(.5, -.26, -1.12), C(-.8, -.22, -1.30), C(-1.95, -.12, -1.34), C(-2.25, -.06, -1.20)], [.20, .30, .25, .20, .19, .10], BONE, v=9, squash=.6); tube([C(1.2, -.2, -.7), C(1.05, -.2, -.15)], [.22, .07], BONE); sculpt(k0, BONED, .05, 800, amp=.03, freq=4)
    for i in range(12):
        x = -2.12 + i * .235; h = (.50, .30, .62, .26, .34, .30, .36, .28, .30, .24, .22, .18)[i]
        if i != 5: tube([C(x, -.24, .02), C(x + .03, -.29, -h * .55), C(x + .11, -.26, -h)], [.075, .056, .006], 'C2B28C', v=5)
        if i < 10 and i != 3: y0 = -1.16 + .02 * i; tube([C(x + .12, -.18, y0), C(x + .13, -.23, y0 + h * .45), C(x + .19, -.20, y0 + h * .8)], [.062, .048, .006], 'C2B28C', v=5)
    # one arm reaching down, long claws
    a, b, d = S(.09) + Vector((0, -.2, -.3)), Vector((-3.9, -.30, -.75)), Vector((-2.1, -.32, -1.75)); k0 = len(CUR)
    for p, q, w in ((a, b, .19), (b, d, .13), (b + Vector((.05, .05, .2)), d + Vector((0, 0, .12)), .09)): tube([p, p.lerp(q, .10), p.lerp(q, .3), p.lerp(q, .7), p.lerp(q, .90), q], [w * 1.6, w * 1.3, w * .8, w * .75, w * 1.2, w * 1.5], BONE, v=8)
    for i in range(5): lump(d + Vector((.12 + R(0, .2), -.05, R(-.15, .12))), .10, BONE, .2, 4, sub=2, seed=i)
    sculpt(k0, BONE, .045, 1000, amp=.02, freq=4)
    for i in range(4):
        e = d + Vector((.32, -.05, .10 - i * .11)); g = 1 - .1 * abs(i - 1)
        for u, w, r in (((0, .05 - i * 0), (.42, .05 - i * .08), [.075, .045, .07]), ((.45, .05 - i * .085), (.80, -.02 - i * .13), [.065, .04, .06]), ((.83, -.03 - i * .135), (1.25, -.34 - i * .16), [.06, .045, .004])): A, B = e + Vector((u[0] * g, 0, u[1])), e + Vector((w[0] * g, 0, w[1])); tube([A, A.lerp(B, .5) + Vector((0, 0, .02)), B], r, BONE, v=6)
    end('UFossil', (10, 0, -4), wear=.5, dirt=.6, freq=1.6, stain='3A322B')

def grown():
    for name, x, n, s in (('UStalacA', 0, 5, 1), ('UStalacB', 2, 3, 2), ('UStalacC', 4, 7, 3)):
        for i in range(n): L = R(.5, 1.0) * (2.0 if i == 0 else 1.0); q = 0 if i == 0 else R(-.75, .75); w = .17 + L * .09; tube(curve(lambda t: (q + .05 * math.sin(t * 5 + i), R(-.02, .02) + (i % 3 - 1) * .16, .25 - t * (L + .25)), 8), [w * 1.35, w, w * .74, w * .56, w * .42, w * .27, w * .14, .006], STONE, v=7, seed=i + s * 5, amp=.45, smooth=False)
        end(name, (x, 0, -9), wear=.6, dirt=.5, stain='2E2C33')
    for name, x, n, s in (('URootsA', 6.5, 9, 1), ('URootsB', 9, 6, 2)):
        for i in range(n):
            L, q, a = R(.7, 2.3), R(-.8, .8), R(0, 6); P = curve(lambda t: (q + .22 * math.sin(t * 5 + a) * t + (q * .3) * t, .18 * math.sin(t * 4 + a * 2) + (i % 3 - 1) * .12, .2 - t * L), 9); w = R(.03, .085); tube(P, [w * (1 - .9 * j / 8) for j in range(9)], ROOT if i % 2 else '4A3629', v=5, seed=i, amp=.4)
            for j in (3, 5): p = Vector(P[j]); tube([p, p + Vector((R(-.25, .25), 0, -.22)), p + Vector((R(-.35, .35), 0, -.5))], [w * .5, w * .32, .004], '4A3629', v=4)
        end(name, (x, 0, -9), stain='241A14')
    # shelf fungus: glowing rims and small caps
    for name, x, n, s in (('UFungusA', 11.5, 7, 1), ('UFungusB', 13.5, 5, 6)):
        lump((0, .05, .02), (.42, .26, .10), '23221C', .4, 4, sub=2)
        for i in range(n):
            q, h = -.42 + i * .84 / (n - 1) + R(-.05, .05), R(.12, .46) * (1.25 - abs(i / (n - 1) - .5)); r = R(.07, .15); lean = q * .3; tube([(q, 0, 0), (q + lean * .4, 0, h * .6), (q + lean, -.02, h)], [.032, .022, .02], '8A8568', v=5)
            cyl((q + lean, -.02, h + r * .22), r, r * .62, '5E5A34', r2=r * .30, bev=.01, v=10); ring((q + lean, -.02, h - r * .06), r * .86, r * .16, 'A8A03A', team=True, shade=0); [ball((q + lean + math.cos(k * 2 + i) * r * .5, -.02 - abs(math.sin(k * 2 + i)) * r * .5, h + r * .30), r * .12, 'D8D07A', True, seg=6, shade=0) for k in range(3)]
        end(name, (x, 0, -9), wear=.3)
    # cobweb for an upper corner: threads from the origin to the right and down
    V, F = [], []
    def thread(a, b, w=.007): d = (b - a).normalized(); n = Vector((-d.z, 0, d.x)) * w; k = len(V); V.extend([a - n, a + n, b + n, b - n]); F.append((k, k + 1, k + 2, k + 3))
    A = [Vector((math.cos(-t * 1.5) * L, 0, math.sin(-t * 1.5) * L)) for t, L in ((0, 1.5), (.2, 1.25), (.42, 1.35), (.63, 1.1), (.82, 1.3), (1.04, 1.45))]
    for p in A: thread(Vector((0, 0, 0)), p)
    for j in range(1, 7):
        for p, q in zip(A, A[1:]):
            if j == 5 and p is A[2]: continue
            f = j / 6.6; a, b = p * f, q * f; m = (a + b) * .5 * .90; thread(a, m, .005); thread(m, b, .005)
    me = bpy.data.meshes.new('w'); me.from_pydata(V, [], F); o = bpy.data.objects.new('w', me); sc.collection.objects.link(o); done(o, '6A7072', shade=0); finish('UWeb', (15.5, 0, -8.4))

def alive():
    lump((0, 0, 0), (.15, .11, .11), '1E1719', .2, 6, sub=2); ball((.15, 0, .04), (.08, .07, .07), '2A1F20', seg=8); [cyl((.13, q * .045, .13), .03, .10, '2A1F20', r2=.002, bev=0, v=4) for q in (-1, 1)]; [ball((.205, q * .035, .055), .013, 'FF5A30', True, seg=6, shade=0) for q in (-1, 1)]; finish('UBat', (0, 0, -13))
    def wing():
        P = [(.10, 0, 0), (.13, .30, .05), (.02, .62, 0), (-.10, .50, 0), (-.07, .36, 0), (-.17, .28, 0), (-.10, .16, 0), (-.14, .02, 0)]; me = bpy.data.meshes.new('g'); me.from_pydata(P, [], [(0, 1, 4), (1, 2, 3), (1, 3, 4), (0, 4, 6), (4, 5, 6), (0, 6, 7)]); o = bpy.data.objects.new('g', me); sc.collection.objects.link(o); done(o, '2C1D1E', shade=0, smooth=False); bar((.10, 0, .005), (.13, .30, .055), .010, '1A1214', v=4); bar((.13, .30, .055), (.02, .62, 0), .007, '1A1214', v=4)
    wing(); finish('UBatWing', (1.2, 0, -13))
    lump((0, 0, .09), (.20, .09, .09), '2A211D', .15, 6, sub=2); lump((.19, 0, .08), (.10, .06, .06), '32271F', .1, 6, sub=2); [ball((.15, q * .05, .15), (.03, .012, .035), '4A332C', seg=6) for q in (-1, 1)]; [ball((.23, q * .035, .105), .012, 'FF7A40', True, seg=6, shade=0) for q in (-1, 1)]; tube(curve(lambda t: (-.18 - .34 * t, .05 * math.sin(t * 6), .07 - .05 * t), 7), [.018, .015, .013, .011, .009, .006, .002], '4A332C', v=4); finish('URat', (2.6, 0, -13))
    # cracks in the wall: a branching ribbon. Vertex red says how open the crack is
    for name, x, s in (('UCrackA', 5, 3), ('UCrackB', 9, 11), ('UCrackC', 12.5, 27)):
        random.seed(s); V, F, C = [], [], []
        def crack(p, a, L, w, lvl):
            n = max(4, int(L * 5)); prev = None
            for i in range(n + 1):
                t = i / n; ww = w * (1 - t) ** .7 * (.55 + .9 * R(0, 1)) + .004; d = Vector((math.cos(a), 0, math.sin(a))); o = Vector((-d.z, 0, d.x)); k = len(V); g = 1 - t * .75
                V.extend([p - o * ww * 1.7, p, p + o * ww * 1.7]); C.extend([0, g, 0])
                if prev is not None: F.extend([(prev, prev + 1, k + 1, k), (prev + 1, prev + 2, k + 2, k + 1)])
                prev = k
                if lvl < 2 and 0 < i < n and R(0, 1) < .36: crack(p.copy(), a + random.choice((-1, 1)) * R(.6, 1.2), L * (1 - t) * R(.35, .65) + .25, ww * .7, lvl + 1)
                p = p + d * (L / n); a += R(-.55, .55)
        a0 = R(-.4, .4); crack(Vector((0, 0, 0)), a0, 2.4, .085, 0); crack(Vector((0, 0, 0)), a0 + math.pi + .3, 1.9, .085, 0); me = bpy.data.meshes.new('k'); me.from_pydata(V, [], F); at = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER')
        for i, l in enumerate(me.loops): g = C[l.vertex_index]; at.data[i].color = (g, g, g, 1)
        o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); o.data.name = name; o.location = (x, 0, -13)

fires(); mine(); dead(); grown(); alive(); export()

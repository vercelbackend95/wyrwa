# Helpers for dressing: parts unwrapped along their length with a picture from the ground tiles, hand-cut timber, tubes, worn edges.
# The same as at the top of m_under.py, made available to other model files:  from dress import *
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
import kit
IRON, RUST, WOOD, WOODD, BONE, BONED, ROOT, STONE = '3A3633', '6B3B22', '5B3F2A', '3E2B1E', 'B7A585', '8C7A5E', '3D2C22', '46444A'
R = random.uniform; LV = [2]      # LV: how finely a timber is cut up; 1 for spokes and small things
# Pictures of the surfaces: every part is unwrapped along its own length and takes timber, iron, bone, slate or bark (see m_nature.py and Dress.hlsl)
KIND = {IRON: ((9, 1), 'B2B4B6'), RUST: ((9, 1), 'B68C70'), '2A211B': ((9, 3), '6A5C50'), WOOD: ((9, 0), 'BEAC98'), WOODD: ((9, 0), '9A8878'), 'A07A50': ((9, 0), 'E0C8A4'), BONE: ((9, 2), 'C6BCA4'), BONED: ((9, 2), 'A4977E'), 'C9BB97': ((9, 2), 'D4CAB0'), 'C2B28C': ((9, 2), 'D0C4A4'), '6A5A45': ((9, 2), '8C7C64'), STONE: ((1, None), 'B4B4BC'), ROOT: ((7, None), 'B4A494'), '4A3629': ((7, None), 'C4B09C')}
plain = kit.done
def outward(me):
    """Turns a closed part the right way out: the game does not draw the back of a face."""
    v = me.vertices
    if sum(v[p.vertices[0]].co.dot(v[p.vertices[i]].co.cross(v[p.vertices[i + 1]].co)) for p in me.polygons for i in range(1, len(p.vertices) - 1)) < 0: me.flip_normals()
def done(o, col, team=False, shade=.22, smooth=True):
    k = None if team else KIND.get(col); d = plain(o, k[1] if k else col, team, shade, smooth); me = d.data; outward(me); ul = me.uv_layers.get('UV') or me.uv_layers.new(name='UV')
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
    m = o.modifiers.new('s', 'SUBSURF'); m.subdivision_type = 'SIMPLE'; m.levels = LV[0]; bpy.ops.object.modifier_apply(modifier='s')
    for v in o.data.vertices: t = v.co.z / L; n = noise.noise(Vector((v.co.x * 9 + seed, v.co.y * 9, v.co.z * 1.1))); v.co.x += n * w * .16 + math.sin(t * 3 + seed) * bow; v.co.y += noise.noise(Vector((v.co.y * 8, v.co.x * 9 + seed, v.co.z * 1.3))) * w * .14
    if LV[0] > 1: m = o.modifiers.new('b', 'BEVEL'); m.width = w * .07; m.segments = 1; m.limit_method = 'ANGLE'; m.angle_limit = .9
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

# Pictures of the ice sorceress outside the game.   python frost.py <folder with p_*.blend> out.png "view;key=val,..." ...     one tile per view
# The parts: ONLY=FrHead,... SAVE=<folder>/p_X.blend [HI=1] python ../m_frost.py -P m_frost.py --        (HI=1 for the portraits; the calls are in icons_frost.py)
import sys, os, math, glob, bpy, numpy as np
from mathutils import Vector, Matrix, Euler
DIR, out = sys.argv[1:3]; views = sys.argv[3:] or ['az=35']
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; parts = {}
for b in sorted(glob.glob(DIR + '/p_*.blend')):
    with bpy.data.libraries.load(b) as (s, d): d.objects = list(s.objects)
    for o in d.objects:
        if o and o.type == 'MESH': parts[o.name] = o
with bpy.data.libraries.load(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'models_frost.blend')) as (s, d): d.objects = [n for n in s.objects if n in ('FrSpear', 'FrIcicle', 'FrShard')]
for o in d.objects: parts[o.name] = o
lin = lambda h: [((x + .055) / 1.055) ** 2.4 if x > .04045 else x / 12.92 for x in (int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))]
def mat(team, G):
    """The material from the data in the vertices, as Toon.shader reads it; skin and ice let some light through."""
    m = bpy.data.materials.new('hero'); m.use_nodes = True; nt = m.node_tree; N, L = nt.nodes, nt.links; P = next(n for n in N if n.type == 'BSDF_PRINCIPLED')
    def nd(t, **k): n = N.new(t); [setattr(n, a, b) for a, b in k.items()]; return n
    def ma(op, a, b=0.):
        n = nd('ShaderNodeMath', operation=op)
        for i, v in enumerate((a, b)): (n.inputs[i].__setattr__('default_value', v) if isinstance(v, (int, float)) else L.new(v, n.inputs[i]))
        return n.outputs[0]
    at = nd('ShaderNodeAttribute', attribute_name='Col'); g = nd('ShaderNodeGamma'); g.inputs[1].default_value = 2.2; L.new(at.outputs['Color'], g.inputs[0]); r = lambda n: next(s for s in n.outputs if s.identifier == 'Result_Color')
    mx = nd('ShaderNodeMix', data_type='RGBA'); I = {s.identifier: s for s in mx.inputs}; L.new(at.outputs['Alpha'], I['Factor_Float']); I['A_Color'].default_value = (*lin(team), 1); I['B_Color'].default_value = (1, 1, 1, 1)
    mu = nd('ShaderNodeMix', data_type='RGBA', blend_type='MULTIPLY'); J = {s.identifier: s for s in mu.inputs}; J['Factor_Float'].default_value = 1; L.new(g.outputs[0], J['A_Color']); L.new(r(mx), J['B_Color']); base = r(mu)
    uv = nd('ShaderNodeUVMap', uv_map='Mat'); sx = nd('ShaderNodeSeparateXYZ'); L.new(uv.outputs[0], sx.inputs[0]); ro = ma('SUBTRACT', sx.outputs[0], 2.); v = sx.outputs[1]; metal = ma('MULTIPLY', v, ma('LESS_THAN', v, 1.2)); glow = ma('MAXIMUM', ma('SUBTRACT', v, 2.), 0.)
    ul = nd('ShaderNodeUVMap', uv_map='Line'); sl = nd('ShaderNodeSeparateXYZ'); L.new(ul.outputs[0], sl.inputs[0]); cloth = ma('MULTIPLY', ma('GREATER_THAN', sl.outputs[1], .3), ma('LESS_THAN', sl.outputs[1], .7)); tc = nd('ShaderNodeTexCoord'); n1 = nd('ShaderNodeTexNoise'); n1.inputs['Scale'].default_value = 420; n1.inputs['Detail'].default_value = 3; L.new(tc.outputs['Object'], n1.inputs['Vector']); bp = nd('ShaderNodeBump'); bp.inputs['Distance'].default_value = .0015; L.new(ma('ADD', ma('MULTIPLY', cloth, .35), .04), bp.inputs['Strength']); L.new(n1.outputs[0], bp.inputs['Height']); L.new(bp.outputs[0], P.inputs['Normal'])
    L.new(base, P.inputs['Base Color']); L.new(ma('MINIMUM', ma('MAXIMUM', ro, .05), 1.), P.inputs['Roughness']); L.new(metal, P.inputs['Metallic']); L.new(g.outputs[0], P.inputs['Emission Color']); L.new(ma('MULTIPLY', glow, G('heat', .45)), P.inputs['Emission Strength'])
    skin = nd('ShaderNodeSeparateColor'); L.new(g.outputs[0], skin.inputs[0]); warm = ma('MULTIPLY', ma('GREATER_THAN', ma('SUBTRACT', skin.outputs[0], skin.outputs[2]), .025), ma('LESS_THAN', v, .5)); L.new(ma('MULTIPLY', warm, .30), P.inputs['Subsurface Weight']); P.inputs['Subsurface Radius'].default_value = (1, .45, .35); P.inputs['Subsurface Scale'].default_value = .006; return m
def bend(o, ang, pw=1.):
    """Bends a hanging part along an arc."""
    me = o.data.copy(); n = len(me.vertices); c = np.empty(n * 3, np.float32); me.vertices.foreach_get('co', c); c = c.reshape(-1, 3); Lz = -c[:, 2].min(); s = np.linspace(0, Lz, 200); th = np.radians(np.interp(s / Lz, np.linspace(0, 1, len(ang)), ang)); st = Lz / 199; px = np.concatenate([[0], np.cumsum(np.sin(th[:-1]) * st)]); pz = -np.concatenate([[0], np.cumsum(np.cos(th[:-1]) * st)])
    q = np.clip(-c[:, 2], 0, Lz); t = np.interp(q, s, th); X = np.interp(q, s, px); Z = np.interp(q, s, pz); d = c[:, 0].copy(); up = np.maximum(c[:, 2], 0); no = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get('vector', no); no = no.reshape(-1, 3); li = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', li); tl = t[li]; nx = no[:, 0] * np.cos(tl) - no[:, 2] * np.sin(tl); nz = no[:, 0] * np.sin(tl) + no[:, 2] * np.cos(tl); c[:, 0] = X + d * np.cos(t); c[:, 2] = Z + d * np.sin(t) + up; me.vertices.foreach_set('co', c.ravel()); me.update(); me.normals_split_custom_set(np.stack([nx, no[:, 1], nz], 1).tolist()); o.data = me
def two(a, c, l1, l2, pole):
    a, c, pole = Vector(a), Vector(c), Vector(pole); d = c - a; L = min(max(d.length, abs(l1 - l2) + .01), l1 + l2 - .002); d.normalize(); x = (l1 * l1 - l2 * l2 + L * L) / (2 * L); p = pole - d * pole.dot(d); p.normalize(); return a + d * x + p * math.sqrt(max(0, l1 * l1 - x * x)), a + d * L
tiles = []
for vi, vs in enumerate(views):
    O = dict(a.split('=') for a in vs.split(',') if a); G = lambda k, d: float(O.get(k, d)); T3 = lambda k, d: tuple(float(x) for x in O[k].split('/')) if k in O else d
    for o in list(sc.collection.objects): sc.collection.objects.unlink(o)
    m = mat(O.get('team', '3f97f5'), G)
    def hang(z, x): k = -Vector(z).normalized(); f = Vector(x); f = (f - k * f.dot(k)).normalized(); w = k.cross(f); return Matrix((f, w, k)).transposed()
    def put(n, p, z=None, x=(1, 0, 0), mir=1, R=None, s=1):
        if n not in parts: return None
        R = hang(z, x) if R is None else R if isinstance(R, Matrix) else Euler(R).to_matrix(); me = parts[n].data; me.materials.clear(); me.materials.append(m); o = bpy.data.objects.new(n + '_v', me); sc.collection.objects.link(o); o.matrix_world = Matrix.Translation(Vector(p)) @ R.to_4x4() @ Matrix.Diagonal((s, mir * s, s, 1)); return o
    if 'part' in O:
        for i, n in enumerate(O['part'].split('+')): put(n, (0, 0, 0), R=(0, 0, 0))
    else:
        hz = G('hz', .845); HS = G('hs', 1.17); hips = Vector((0, 0, hz)); Pq = Euler((0, .02, G('ptw', .08))).to_matrix(); put('FrPelvis', hips, R=Pq); sp = hips + Pq @ Vector((0, 0, .06)); Cq = Euler((G('roll', 0), G('lean', .03), G('tw', -.16))).to_matrix(); On = lambda x, y, z: sp + Cq @ Vector((x, y, z)); put('FrChest', sp, R=Cq)
        nk = On(-.018, 0, .425); Hq = Euler((G('hr', .03), G('hp', .03), G('hy', -.30))).to_matrix(); put('FrHead', nk, R=Hq, s=HS); br = put('FrBraid', nk + Hq @ Vector((-.080, 0, .150)) * HS, (-.18, -.12, -1)); br and bend(br, [-14, -26, -6, 4, 10])
        for s, foot in ((1, T3('fn', (.12, -.105, .10))), (-1, T3('ff', (-.13, .12, .10)))):
            hp = hips + Pq @ Vector((0, -.074 * s, -.03)); kn, a = two(hp, foot, .36, .37, (1, -.14 * s, .05)); put('FrThigh', hp, kn - hp, (1, -.12 * s, 0), mir=s); put('FrShin', kn, a - kn, (1, -.12 * s, 0), mir=s); put('FrFoot', a, R=(0, 0, -.24 * s), mir=s); O.setdefault('kn', ''); legd = (kn - hp).normalized(); (globals().__setitem__('LN' if s == 1 else 'LF', legd))
        for s, wr, hr, pole in ((1, T3('near', (.10, -.44, 1.06)), T3('hn', (0, -.2, .1)), T3('pn', (-.55, -.5, -.6))), (-1, T3('far', (.40, .30, 1.10)), T3('hf', (.6, -.35, .15)), T3('pf', (-.3, .45, -.8)))):
            sh = On(.004, -.156 * s, .338); el, w = two(sh, wr, .235, .225, pole); A_, B_, C_ = ('FrArmI', 'FrForeI', 'FrHandI') if s == 1 else ('FrArm', 'FrFore', 'FrHand'); put(A_, sh, el - sh, mir=s); put(B_, el, w - el, (.4, 0, 1), mir=s); put(C_, w, R=hr, mir=s)
        lead = LN if LN.x > LF.x else LF; dn = Vector((0, 0, -1)); S = lambda n, p, z, x, b, mir=1: (lambda o: o and bend(o, b))(put(n, p, z, x, mir=mir))
        S('FrCape', On(-.080, 0, .345), (-.16, 0, -1), (-1, 0, 0), [-4, 10, 14, 24, 34]) ; S('FrSkirtF', hips + Pq @ Vector((.098, 0, .035)), dn.lerp(lead, .8) + Vector((.14, 0, 0)), (1, 0, 0), [0, -4, -10, -8]); S('FrSkirtB', hips + Pq @ Vector((-.082, 0, .035)), (-.16, 0, -1), (-1, 0, 0), [0, 4, 6, 14])
        S('FrSkirtS', hips + Pq @ Vector((0, -.148, .035)), dn.lerp(LN, .62) - Vector((0, .20, 0)), (.25, -1, 0), [0, 0, -4, 2]); S('FrSkirtS', hips + Pq @ Vector((0, .148, .035)), dn.lerp(LF, .62) + Vector((0, .20, 0)), (.25, 1, 0), [0, 0, -4, 2], -1)
        if G('spear', 0): h = Vector(T3('near', (.10, -.44, 1.06))); put('FrSpear', h + Vector(T3('sp', (.115, .0, .0))), R=Matrix(((0, 0, -1), (0, 1, 0), (1, 0, 0))).to_3x3() @ Euler((.4, G('st', 0), 0)).to_matrix(), s=G('ss', .86))
        if G('ice', 0):
            q = Vector(T3('far', (.40, .30, 1.10))) + Vector((.14, 0, .23)); put('FrIcicle', q + Vector((0, 0, -.12)), R=(.05, .08, 0), s=.20); g_ = np.random.default_rng(4)
            for i in range(9): a = i * .7 + .2; put('FrShard', q + Vector((math.cos(a) * .17, math.sin(a) * .15, .02 + .10 * math.sin(a * 1.7))), R=tuple(g_.random(3) * 6), s=.24 + .20 * g_.random())
    az, el = math.radians(G('az', 35)), math.radians(G('el', 4)); T = Vector(T3('t', (.02, 0, .93))); hh = G('h', 2.05); dv = Vector((math.cos(az) * math.cos(el), -math.sin(az) * math.cos(el), math.sin(el))); rt = Vector((math.sin(az), math.cos(az), 0))          # az: 0 from the front, 90 as the game sees her
    cd = bpy.data.cameras.new('c'); cam = bpy.data.objects.new('c', cd); sc.collection.objects.link(cam); sc.camera = cam; cd.lens = 90; cd.sensor_fit = 'VERTICAL'; cd.sensor_height = 24; cam.location = T + dv * hh * 90 / 24; cam.rotation_euler = (-dv).to_track_quat('-Z', 'Y').to_euler(); LT = Vector(T3('lt', tuple(T))); k = G('lh', max(hh, .5)) / 2
    def area(r, u, f, e, c, s): p = LT + (rt * r + Vector((0, 0, 1)) * u + dv * f) * k; l = bpy.data.lights.new('l', 'AREA'); l.energy = e * k * k * G('key', 1); l.color = lin(c); l.size = s * k; o = bpy.data.objects.new('l', l); sc.collection.objects.link(o); o.location = p; o.rotation_euler = (LT - p).to_track_quat('-Z', 'Y').to_euler()
    area(1.5, 1.5, 2.4, 150, 'ffe6d2', 1.1); area(-2.2, 1.4, -1.5, 190, '8fd2ff', .9); area(2.0, 1.0, -1.9, 130, 'b9d8ff', .8); area(-1.9, .3, 2.4, 42, 'a9c2ea', 2.4); area(.2, -1.4, 1.6, 12, '9fe6ee', 1.6)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); ge = w.node_tree.nodes.new('ShaderNodeTexCoord'); se = w.node_tree.nodes.new('ShaderNodeSeparateXYZ'); ra = w.node_tree.nodes.new('ShaderNodeValToRGB'); w.node_tree.links.new(ge.outputs['Generated'], se.inputs[0]); w.node_tree.links.new(se.outputs[2], ra.inputs[0]); e_ = ra.color_ramp.elements; e_[0].position = .0; e_[0].color = (*lin(O.get('bg', '46546e')), 1); e_[1].position = .75; e_[1].color = (*[x * 2.6 for x in lin('cfe0f2')], 1); w.node_tree.links.new(ra.outputs[0], bg.inputs[0]); bg.inputs[1].default_value = G('amb', .40)
    r = sc.render; r.engine = 'CYCLES'; sc.cycles.samples = int(G('spp', 16)); sc.cycles.use_denoising = True; sc.cycles.max_bounces = 5; sc.cycles.sample_clamp_indirect = 4; sc.view_settings.view_transform = O.get('vt', 'Standard'); sc.view_settings.look = O.get('look', 'None').replace('_', ' '); sc.view_settings.exposure = G('ev', 0); r.film_transparent = 'alpha' in O; r.resolution_y = int(G('px', 760)); r.resolution_x = int(r.resolution_y * G('asp', 1)); r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGBA'; r.threads_mode = 'FIXED'; r.threads = int(G('thr', 4)); r.filepath = f'/tmp/lf_{os.getpid()}_{vi}.png'; bpy.ops.render.render(write_still=True); tiles.append(r.filepath)
from PIL import Image
im = [Image.open(t) for t in tiles]
if len(im) == 1: im[0].save(out)
else:
    c = min(4, len(im)); W = max(i.width for i in im); H = max(i.height for i in im); S = Image.new('RGB', (W * c, H * -(-len(im) // c)))
    for i, x in enumerate(im): S.paste(x.convert('RGB'), (i % c * W, i // c * H))
    S.save(out)

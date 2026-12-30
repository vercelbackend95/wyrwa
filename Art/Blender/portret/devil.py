# Pictures of the devil outside the game, posed like HeroView.cs.
# usage: devil.py folder_with_parts out.png "key=val,key=val" ...   one tile per view. Keys: az el h t px spp part team aim throw ...
import sys, os, math, bpy, glob
from mathutils import Vector, Matrix, Euler
src, out = os.path.abspath(sys.argv[1]), sys.argv[2]; views = sys.argv[3:] or ['az=27']
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.engine = 'CYCLES'; parts = {}
for f in ([src] if src.endswith('.blend') else glob.glob(src + '/*.blend')):
    with bpy.data.libraries.load(f) as (s, d): d.objects = [n for n in s.objects if n.startswith('D')]
    for o in d.objects: parts[o.name.split('.')[0]] = o
lin = lambda h: [((x + .055) / 1.055) ** 2.4 if x > .04045 else x / 12.92 for x in (int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))]
def mat(O):
    G = lambda k, d: float(O.get(k, d)); m = bpy.data.materials.new('hero'); m.use_nodes = True; nt = m.node_tree; N, L = nt.nodes, nt.links; P = next(n for n in N if n.type == 'BSDF_PRINCIPLED')
    def nd(t, **k):
        n = N.new(t); [setattr(n, a, b) for a, b in k.items()]; return n
    def ma(op, a, b):
        n = nd('ShaderNodeMath', operation=op)
        for i, v in enumerate((a, b)): (n.inputs[i].__setattr__('default_value', v) if isinstance(v, (int, float)) else L.new(v, n.inputs[i]))
        return n.outputs[0]
    def mul(a, b, f=1., bt='MULTIPLY'):
        x = nd('ShaderNodeMix', data_type='RGBA', blend_type=bt); S = {s.identifier: s for s in x.inputs}
        for s, v in ((S['Factor_Float'], f), (S['A_Color'], a), (S['B_Color'], b)): (L.new(v, s) if hasattr(v, 'node') else setattr(s, 'default_value', v))
        return next(s for s in x.outputs if s.identifier == 'Result_Color')
    at = nd('ShaderNodeAttribute', attribute_name='Col'); g = nd('ShaderNodeGamma'); g.inputs[1].default_value = 2.2; L.new(at.outputs['Color'], g.inputs[0]); base = mul(g.outputs[0], mul((*[x * G('cl', .8) for x in lin(O.get('team', '3399f2'))], 1), (1, 1, 1, 1), at.outputs['Alpha'], 'MIX'))
    uv = nd('ShaderNodeUVMap', uv_map='Mat'); sx = nd('ShaderNodeSeparateXYZ'); L.new(uv.outputs[0], sx.inputs[0]); ro = ma('SUBTRACT', sx.outputs[0], 2.); v = sx.outputs[1]; metal = ma('MULTIPLY', v, ma('LESS_THAN', v, 1.2)); glow = ma('MAXIMUM', ma('SUBTRACT', v, 2.), 0.)
    ul = nd('ShaderNodeUVMap', uv_map='Line'); sl = nd('ShaderNodeSeparateXYZ'); L.new(ul.outputs[0], sl.inputs[0]); soft = sl.outputs[1]; bare = ma('LESS_THAN', ma('ADD', metal, soft), .3)
    tc = nd('ShaderNodeTexCoord'); n1 = nd('ShaderNodeTexNoise'); n1.inputs['Scale'].default_value = 130; n1.inputs['Detail'].default_value = 7; n1.inputs['Roughness'].default_value = .62; L.new(tc.outputs['Object'], n1.inputs['Vector']); n2 = nd('ShaderNodeTexVoronoi', feature='DISTANCE_TO_EDGE'); n2.inputs['Scale'].default_value = 170; L.new(tc.outputs['Object'], n2.inputs['Vector'])
    vor = ma('MINIMUM', ma('MULTIPLY', n2.outputs[0], 4.), 1.); hgt = ma('ADD', n1.outputs[0], ma('MULTIPLY', vor, ma('MULTIPLY', bare, .22))); bp = nd('ShaderNodeBump'); bp.inputs['Strength'].default_value = G('bump', .38); bp.inputs['Distance'].default_value = .003; L.new(hgt, bp.inputs['Height']); L.new(bp.outputs[0], P.inputs['Normal'])
    va = nd('ShaderNodeMapRange'); [va.inputs[i].__setattr__('default_value', x) for i, x in ((1, .3), (2, .7), (3, .74), (4, 1.24))]; L.new(n1.outputs[0], va.inputs[0]); vc = nd('ShaderNodeCombineColor'); [L.new(va.outputs[0], i) for i in vc.inputs]; base = mul(base, vc.outputs[0]); sc_ = nd('ShaderNodeVectorMath', operation='SCALE'); sc_.inputs['Scale'].default_value = G('lift', 1.25); L.new(base, sc_.inputs[0])
    L.new(sc_.outputs[0], P.inputs['Base Color']); L.new(ma('MINIMUM', ma('MAXIMUM', ma('ADD', ro, ma('MULTIPLY', ma('SUBTRACT', n1.outputs[0], .5), .35)), .12), 1.), P.inputs['Roughness']); L.new(metal, P.inputs['Metallic']); L.new(g.outputs[0], P.inputs['Emission Color']); L.new(ma('MULTIPLY', glow, G('heat', .9)), P.inputs['Emission Strength']); P.inputs['Subsurface Weight'].default_value = 0; return m
def two(a, c, l1, l2, pole):
    a, c, pole = Vector(a), Vector(c), Vector(pole); d = c - a; L = min(max(d.length, abs(l1 - l2) + .01), l1 + l2 - .002); d.normalize(); x = (l1 * l1 - l2 * l2 + L * L) / (2 * L); p = pole - d * pole.dot(d); p.normalize(); return a + d * x + p * math.sqrt(max(0, l1 * l1 - x * x)), a + d * L
def frame(z, x): z = Vector(z).normalized(); x = Vector(x); x = (x - z * x.dot(z)).normalized(); return Matrix((x, z.cross(x), z)).transposed()          # local z and x given in the world
def bend(o, ang, ax=0, pw=1.):
    import numpy as np
    me = o.data = o.data.copy(); n = len(me.vertices); c = np.empty(n * 3, np.float32); me.vertices.foreach_get('co', c); c = c.reshape(-1, 3); Lz = -c[:, 2].min(); s = np.linspace(0, Lz, 200); th = np.radians(ang) * (s / Lz) ** pw; px = np.concatenate([[0], np.cumsum(np.sin(th[:-1]) * np.diff(s))]); pz = -np.concatenate([[0], np.cumsum(np.cos(th[:-1]) * np.diff(s))]); q = np.clip(-c[:, 2], 0, Lz); t = np.interp(q, s, th); X = np.interp(q, s, px); Z = np.interp(q, s, pz); d = c[:, ax].copy(); up = np.maximum(c[:, 2], 0)
    c[:, ax] = X + d * np.cos(t); c[:, 2] = Z + d * np.sin(t) + up; me.vertices.foreach_set('co', c.ravel()); me.update()
SY = .285; tiles = []
for vi, vs in enumerate(views):
    O = dict(a.split('=') for a in vs.split(',') if a); G = lambda k, d: float(O.get(k, d)); T3 = lambda k, d: tuple(float(x) for x in O[k].split('/')) if k in O else d
    for o in list(sc.collection.objects): sc.collection.objects.unlink(o)
    m = mat(O)
    def put(n, p, R=None, z=None, x=(1, 0, 0), mir=1, s=1):
        if n not in parts: return Matrix()
        if R is None: R = frame(-Vector(z), x)
        elif not isinstance(R, Matrix): R = Euler(R).to_matrix()
        me = parts[n].data; me.materials.clear(); me.materials.append(m); o = bpy.data.objects.new(n + '_v', me); sc.collection.objects.link(o); o.matrix_world = Matrix.Translation(Vector(p)) @ R.to_4x4() @ Matrix.Diagonal((s, mir * s, s, 1)); o['n'] = n; return o.matrix_world.copy()
    def last(n): return [o for o in sc.collection.objects if o.get('n') == n][-1]
    if 'part' in O:
        for i, n in enumerate(O['part'].split('+')): put(n, (0, 0, 0), (0, 0, 0))
    else:
        hz = G('hz', .79); lean = G('lean', .38); hips = Vector((-.03, 0, hz)); put('DvPelvis', hips, (0, .13, 0)); ch = Matrix.Translation(hips + Vector((.008, 0, .055))) @ Euler((G('roll', 0), lean, G('tw', 0))).to_matrix().to_4x4(); cr = ch.to_3x3(); put('DvChest', ch.translation, cr); nk = ch @ Vector((.125, 0, .485))
        hm = put('DvHead', nk, (G('hr', 0), G('hp', .16), G('hy', -.12))); put('DvJaw', hm @ Vector((-.005, 0, .008)), hm.to_3x3() @ Euler((0, G('jaw', .24), 0)).to_matrix()); put('DvChain', ch @ Vector((.215, 0, .365)), z=(.05, 0, -1)); put('DvCape', ch @ Vector((-.165, .0, .43)), z=(-.20, 0, -1)); bend(last('DvCape'), G('cape', -20)) if 'DvCape' in parts else 0
        put('DvClothF', hips + Vector((.150, 0, .0)), z=(.10, 0, -1)); put('DvClothB', hips + Vector((-.145, 0, -.01)), z=(-.18, 0, -1)); put('DvTail', hips + Vector((-.105, .015, -.03)), z=(-1, .30, -.50), x=(0, 0, 1)); bend(last('DvTail'), G('tail', 105), 0, 1.4) if 'DvTail' in parts else 0
        for s, hip, hf in ((1, (0, -.115, -.04), T3('fn', (.24, -.20, .092))), (-1, (0, .115, -.04), T3('ff', (-.22, .19, .092)))):
            hip = hips + Vector(hip); hk = Vector(hf) + Vector((-.092, 0, .20)); kn, hk = two(hip, hk, .29, .32, (1, -.25 * s, .1)); fw = (1, -.18 * s, 0); put('DvThigh', hip, z=kn - hip, x=fw, mir=s); put('DvShin', kn, z=hk - kn, x=fw, mir=s); put('DvCannon', hk, z=Vector(hf) - hk, x=fw, mir=s); put('DvHoof', hf, (0, 0, -.22 * s), mir=s)
        aim = G('aim', .1); D = Vector((math.cos(aim) * math.cos(G('ay', 0)), math.sin(G('ay', 0)), math.sin(aim))); shn = ch @ Vector((0, -SY, .365)); shf = ch @ Vector((0, SY, .365)); hold = Vector(T3('near', (.22, -.45, .86)))                       # hold: where the fist closes round the shaft
        fd = Vector(T3('nf', (.75, .10, -.60))); R = frame(D, fd); grip = R @ Vector((.080, .046, 0)); wr = hold - grip; el, wr = two(shn, wr, .27, .275, T3('np', (-.9, -.35, -.3))); put('DvArm', shn, z=el - shn); put('DvPlate', shn, frame(-(el - shn).normalized().lerp(cr @ Vector((0, 0, -1)), .5), (1, 0, 0))); put('DvFore', el, z=wr - el, x=T3('nx', (.4, 0, 1))); open_ = G('open', 0); put('DvHand' if open_ else 'DvGrip', wr, R if not open_ else (0, .2, 0)); k = int(G('kind', 0)); G('tri', 1) and put('DvTrident' + (str(k) if k else ''), wr + grip, frame(D.cross(Vector((0, 1, 0))) if 0 else D.orthogonal(), D) if 0 else Matrix((D, Vector((0, 1, 0)) - D * D.y, D.cross(Vector((0, 1, 0))))).transposed() @ Euler((G('tr', 0), 0, 0)).to_matrix(), s=G('ts', 1))
        wf = Vector(T3('far', (.40, .42, .95))); el, wf = two(shf, wf, .27, .275, T3('fp', (-.55, .8, -.35))); put('DvArm', shf, z=el - shf, mir=-1); put('DvFore', el, z=wf - el, x=(.4, 0, 1), mir=-1); put('DvHand', wf, T3('hf', (.3, -.7, -.2)), mir=-1)
    az, el = math.radians(G('az', 27)), math.radians(G('el', 4)); T = Vector(T3('t', (.06, 0, .95))); hh = G('h', 2.25); dv = Vector((math.sin(az) * math.cos(el), -math.cos(az) * math.cos(el), math.sin(el))); rt = Vector((math.cos(az), math.sin(az), 0)); ln_ = G('lens', 70)
    cd = bpy.data.cameras.new('c'); cam = bpy.data.objects.new('c', cd); sc.collection.objects.link(cam); sc.camera = cam; cd.lens = ln_; cd.sensor_fit = 'VERTICAL'; cd.sensor_height = 24; cam.location = T + dv * hh * ln_ / 24; cam.rotation_euler = (-dv).to_track_quat('-Z', 'Y').to_euler()
    def area(r, u, f, e, c, s):
        p = T + (rt * r + Vector((0, 0, 1)) * u + dv * f) * (hh / 2); l = bpy.data.lights.new('l', 'AREA'); l.energy = e * (hh / 2) ** 2; l.color = lin(c); l.size = s * hh / 2; o = bpy.data.objects.new('l', l); sc.collection.objects.link(o); o.location = p; o.rotation_euler = (T - p).to_track_quat('-Z', 'Y').to_euler()
    area(1.7, 1.8, 2.0, 230 * G('key', 1), 'ffd9b0', .9); area(-1.9, 1.3, -1.6, 260 * G('rim', 1), '9fd0ff', .8); area(1.8, .7, -1.9, 230 * G('rim2', 1), 'ff7a3a', .8); area(-1.9, .3, 2.4, 45 * G('fill', 1), '8ea6d0', 2.2); area(.1, -1.5, 1.3, 26 * G('low', 1), 'ff5a1e', 1.2)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (*lin(O.get('bg', '4a6070')), 1); bg.inputs[1].default_value = G('amb', .30)
    r = sc.render; sc.cycles.samples = int(G('spp', 24)); sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.cycles.sample_clamp_indirect = 4; sc.view_settings.view_transform = 'Filmic'; sc.view_settings.look = 'Medium High Contrast'; sc.view_settings.exposure = G('ev', .45); r.film_transparent = 'alpha' in O; r.resolution_y = int(G('px', 900)); r.resolution_x = int(r.resolution_y * G('asp', 1)); r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGBA' if 'alpha' in O else 'RGB'; r.filepath = f'/tmp/dv_{os.getpid()}_{vi}.png'; bpy.ops.render.render(write_still=True); tiles.append(r.filepath)
from PIL import Image
im = [Image.open(t) for t in tiles]
if len(im) == 1: im[0].save(out)
else:
    c = min(3, len(im)); W = max(i.width for i in im); H = max(i.height for i in im); S = Image.new('RGB', (W * c, H * -(-len(im) // c)))
    for i, x in enumerate(im): S.paste(x.convert('RGB'), (i % c * W, i // c * H))
    S.save(out)

# Pictures of Grok outside the game, posed like GrokView. The portraits: HI=1 for m_grok.py first, then view keys as in the last lines of icons_grok.py. The shotgun is in the same file.
# usage: look_g.py models.blend out.png "view;key=val..." ...   one tile per view
import sys, os, math, bpy
from mathutils import Vector, Matrix, Euler
src, out = sys.argv[1:3]; views = sys.argv[3:] or ['az=30']
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.engine = 'CYCLES'
parts = {}
for one in src.split(','):                                          # one file, or several with a few parts each
    with bpy.data.libraries.load(one) as (s, d): d.objects = list(s.objects)
    parts.update({o.name: o for o in d.objects if o and o.type == 'MESH'})
lin = lambda h: [((x + .055) / 1.055) ** 2.4 if x > .04045 else x / 12.92 for x in (int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))]
def mat(team):
    m = bpy.data.materials.new('hero'); m.use_nodes = True; nt = m.node_tree; N, L = nt.nodes, nt.links; P = next(n for n in N if n.type == 'BSDF_PRINCIPLED')
    def nd(t, **k):
        n = N.new(t); [setattr(n, a, b) for a, b in k.items()]; return n
    def ma(op, a, b):
        n = nd('ShaderNodeMath', operation=op)
        for i, v in enumerate((a, b)): (n.inputs[i].__setattr__('default_value', v) if isinstance(v, (int, float)) else L.new(v, n.inputs[i]))
        return n.outputs[0]
    at = nd('ShaderNodeAttribute', attribute_name='Col'); g = nd('ShaderNodeGamma'); g.inputs[1].default_value = 2.2; L.new(at.outputs['Color'], g.inputs[0])
    mx = nd('ShaderNodeMix', data_type='RGBA'); I = {s.identifier: s for s in mx.inputs}; L.new(at.outputs['Alpha'], I['Factor_Float']); I['A_Color'].default_value = (*[x for x in lin(team)], 1); I['B_Color'].default_value = (1, 1, 1, 1)
    mu = nd('ShaderNodeMix', data_type='RGBA', blend_type='MULTIPLY'); J = {s.identifier: s for s in mu.inputs}; J['Factor_Float'].default_value = 1; L.new(g.outputs[0], J['A_Color']); L.new(next(s for s in mx.outputs if s.identifier == 'Result_Color'), J['B_Color']); base = next(s for s in mu.outputs if s.identifier == 'Result_Color')
    uv = nd('ShaderNodeUVMap', uv_map='Mat'); sx = nd('ShaderNodeSeparateXYZ'); L.new(uv.outputs[0], sx.inputs[0]); ro = ma('SUBTRACT', sx.outputs[0], 2.); v = sx.outputs[1]; metal = ma('MULTIPLY', v, ma('LESS_THAN', v, 1.2)); glow = ma('MAXIMUM', ma('SUBTRACT', v, 2.), 0.)
    tc = nd('ShaderNodeTexCoord'); n1 = nd('ShaderNodeTexNoise'); n1.inputs['Scale'].default_value = 110; n1.inputs['Detail'].default_value = 5; L.new(tc.outputs['Object'], n1.inputs['Vector']); bp = nd('ShaderNodeBump'); bp.inputs['Strength'].default_value = .30; bp.inputs['Distance'].default_value = .004; L.new(n1.outputs[0], bp.inputs['Height']); L.new(bp.outputs[0], P.inputs['Normal'])
    L.new(base, P.inputs['Base Color']); L.new(ma('MINIMUM', ma('MAXIMUM', ro, .1), 1.), P.inputs['Roughness']); L.new(metal, P.inputs['Metallic']); L.new(g.outputs[0], P.inputs['Emission Color']); L.new(ma('MULTIPLY', glow, 1.), P.inputs['Emission Strength']); return m
def two(a, c, l1, l2, pole):
    a, c, pole = Vector(a), Vector(c), Vector(pole); d = c - a; L = min(max(d.length, abs(l1 - l2) + .01), l1 + l2 - .002); d.normalize(); x = (l1 * l1 - l2 * l2 + L * L) / (2 * L); p = pole - d * pole.dot(d); p.normalize(); return a + d * x + p * math.sqrt(max(0, l1 * l1 - x * x)), a + d * L
tiles = []; HS = 1.0
for vi, vs in enumerate(views):
    O = dict(a.split('=') for a in vs.split(',') if a); G = lambda k, d: float(O.get(k, d)); T3 = lambda k, d: tuple(float(x) for x in O[k].split('/')) if k in O else d
    for o in list(sc.collection.objects): sc.collection.objects.unlink(o)
    m = mat(O.get('team', '3399f2')); 
    def put(n, p, z=None, x=(1, 0, 0), mir=1, R=None, s=1):
        if R is None: k = -Vector(z).normalized(); f = Vector(x); f = (f - k * f.dot(k)).normalized(); w = k.cross(f); R = Matrix((f, w, k)).transposed()
        else: R = R if isinstance(R, Matrix) else Euler(R).to_matrix()
        me = parts[n].data; me.materials.clear(); me.materials.append(m); o = bpy.data.objects.new(n + '_v', me); sc.collection.objects.link(o); o.matrix_world = Matrix.Translation(Vector(p)) @ R.to_4x4() @ Matrix.Diagonal((s, mir * s, s, 1)); return o.matrix_world
    if 'part' in O:
        for i, n in enumerate(O['part'].split('+')): put(n, (0, 0, 0), R=(0, 0, 0))
    else:
        hz = G('hz', .60); lean = G('lean', .12); put('GPelvis', (0, 0, hz), R=(0, .02, 0)); ch = Matrix.Translation((0, 0, hz + .04)) @ Euler((0, lean, G('tw', .0))).to_matrix().to_4x4(); put('GTorso', ch.translation, R=ch.to_3x3())
        put('GPack', ch @ Vector((-.20, 0, .34)), R=ch.to_3x3()); nk = ch @ Vector((.135, 0, .545)); hm = put('GHead', nk, R=(0, G('hp', .0), G('hy', -.25)), s=HS); put('GJaw', hm @ Vector((-.01, 0, .045)), R=hm.to_3x3().normalized() @ Euler((0, G('jaw', .10), 0)).to_matrix(), s=HS); put('GDangle', (.09, -.325, hz + .00), (0, 0, -1), (.6, -1, 0)); put('GRag', ch @ Vector((-.42, 0, .28)), (-.12, 0, -1)); put('GApron', Vector((.275, 0, hz - .035)), (G('ap', .10), 0, -1))
        for s, hip, an in ((1, (0, -.140, hz - .055), T3('fn', (.10, -.23, .10))), (-1, (0, .140, hz - .055), T3('ff', (-.06, .24, .10)))):
            kn, a = two(hip, an, .235, .235, (1, -.35 * s, 0)); put('GThigh', hip, kn - Vector(hip), mir=s); put('GShin', kn, a - kn, mir=s); put('GBoot', a, R=(0, 0, -.30 * s), mir=s)
        for s, wr, hr in ((1, T3('near', (.28, -.44, .66)), T3('hn', (0, .2, 0))), (-1, T3('far', (.52, .40, 1.04)), T3('hf', (0, -.3, .1)))):
            sh = ch @ Vector((-.01, -.315 * s, .445)); el, w = two(sh, wr, .29, .285, (-.55, -.8 * s, -.35)); put('GArm', sh, el - sh, mir=s); put('GFore' if s == 1 else 'GFore2', el, w - el, mir=s); h = put('GHand' if s == 1 else 'GHand2', w, R=hr, mir=s)
            if s == -1 and G('hook', 1):
                g = h @ Vector((.10, 0, 0)); n = int(G('links', 4))
                for i in range(n): put('GLink', g + Vector((.0, 0, -.05 - i * .098)), R=Euler((0, math.pi / 2, 0)).to_matrix() @ Euler((i * math.pi / 2, 0, 0)).to_matrix())
                put('GHook', g + Vector((0, 0, -.05 - n * .098)), R=(0, math.pi / 2, G('hk', 0)), s=1.0)
            if s == 1 and G('gun', 1): put(O.get('gunmesh', 'GShotgun'), Vector(w) + Matrix.Rotation(-G('aim', 0), 3, 'Y') @ Vector((.105, 0, .125)), R=(G('gr', 0), -G('aim', 0), G('gy', 0)), s=1)
    az, el = math.radians(G('az', 30)), math.radians(G('el', 6)); T = Vector(T3('t', (.08, 0, .82))); hh = G('h', 2.0); dv = Vector((math.sin(az) * math.cos(el), -math.cos(az) * math.cos(el), math.sin(el))); rt = Vector((math.cos(az), math.sin(az), 0))
    cd = bpy.data.cameras.new('c'); cam = bpy.data.objects.new('c', cd); sc.collection.objects.link(cam); sc.camera = cam; cd.lens = 70; cd.sensor_fit = 'VERTICAL'; cd.sensor_height = 24; cam.location = T + dv * hh * 70 / 24; cam.rotation_euler = (-dv).to_track_quat('-Z', 'Y').to_euler()
    def area(r, u, f, e, c, s):
        p = T + (rt * r + Vector((0, 0, 1)) * u + dv * f) * (hh / 2); l = bpy.data.lights.new('l', 'AREA'); l.energy = e * (hh / 2) ** 2; l.color = lin(c); l.size = s; o = bpy.data.objects.new('l', l); sc.collection.objects.link(o); o.location = p; o.rotation_euler = (T - p).to_track_quat('-Z', 'Y').to_euler()
    area(1.9, 1.7, 1.9, 270, 'ffe6cc', .9); area(-1.9, 1.5, -1.7, 170, '9fd8e0', .8); area(1.7, .9, -1.9, 110, 'ff8a4a', .7); area(-1.8, .2, 2.6, 60, '8ea6c0', 2.2)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (*lin('4a6570'), 1); bg.inputs[1].default_value = .35
    r = sc.render; sc.cycles.samples = int(G('spp', 20)); sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'; r.film_transparent = 'alpha' in O; r.resolution_y = int(G('px', 760)); r.resolution_x = int(r.resolution_y * G('asp', 1)); r.image_settings.file_format = 'PNG'; r.filepath = f'/tmp/lg_{os.getpid()}_{vi}.png'; bpy.ops.render.render(write_still=True); tiles.append(r.filepath)
from PIL import Image
im = [Image.open(t) for t in tiles]
if len(im) == 1: im[0].save(out)
else:
    c = min(3, len(im)); W = max(i.width for i in im); Hh = max(i.height for i in im); S = Image.new('RGB', (W * c, Hh * -(-len(im) // c)))
    for i, x in enumerate(im): S.paste(x.convert('RGB'), (i % c * W, i // c * Hh))
    S.save(out)

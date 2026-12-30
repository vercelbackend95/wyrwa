# Pictures of Grok's shotgun for the crate toast and the hero list, and the white sign for the scoreboard.
# usage: python icons_shotgun.py models_grok.blend <Resources/Art/Icons> <Resources/UI/ikony>      (bpy as a module, or blender -b -P icons_shotgun.py -- ...)
import sys, os, bpy
import numpy as np
from mathutils import Vector
from PIL import Image
a = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]; src, icons, signs = a[:3]
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
with bpy.data.libraries.load(src) as (s, d): d.objects = [n for n in s.objects if n.startswith('GShotgun')]
guns = {o.name: o for o in d.objects}; m = bpy.data.materials.new('v'); m.use_nodes = True; nt = m.node_tree; P = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); L = nt.links.new
def node(t, **k):
    n = nt.nodes.new(t); [setattr(n, x, y) for x, y in k.items()]; return n
def ma(op, x, y):
    n = node('ShaderNodeMath', operation=op)
    for i, v in enumerate((x, y)): L(v, n.inputs[i]) if not isinstance(v, (int, float)) else setattr(n.inputs[i], 'default_value', v)
    return n.outputs[0]
at = node('ShaderNodeAttribute', attribute_name='Col'); g = node('ShaderNodeGamma'); g.inputs[1].default_value = 2.2; L(at.outputs['Color'], g.inputs[0]); uv = node('ShaderNodeUVMap', uv_map='Mat'); sp = node('ShaderNodeSeparateXYZ'); L(uv.outputs[0], sp.inputs[0]); v = sp.outputs[1]
L(g.outputs[0], P.inputs['Base Color']); L(ma('SUBTRACT', sp.outputs[0], 2.), P.inputs['Roughness']); L(ma('MULTIPLY', v, ma('LESS_THAN', v, 1.2)), P.inputs['Metallic']); L(g.outputs[0], P.inputs['Emission Color']); L(ma('MULTIPLY', ma('MAXIMUM', ma('SUBTRACT', v, 2.), 0.), 2.4), P.inputs['Emission Strength'])
tc = node('ShaderNodeTexCoord'); no = node('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = 90; no.inputs['Detail'].default_value = 6; L(tc.outputs['Object'], no.inputs['Vector']); bp = node('ShaderNodeBump'); bp.inputs['Strength'].default_value = .3; bp.inputs['Distance'].default_value = .003; L(no.outputs[0], bp.inputs['Height']); L(bp.outputs[0], P.inputs['Normal'])
def light(d, e, c, size): d = Vector(d).normalized(); o = bpy.data.objects.new('l', bpy.data.lights.new('l', 'AREA')); o.data.energy = e; o.data.color = c; o.data.size = size; o.location = d * 2; o.rotation_euler = d.to_track_quat('Z', 'Y').to_euler(); sc.collection.objects.link(o)
light((-.4, -.8, 1), 95, (1, .86, .70), .8); light((1, .8, .5), 120, (.55, .72, 1), .7); light((-1, .6, .3), 60, (.55, .7, 1), .7); light((.9, -.7, -.2), 14, (1, .6, .35), 1)
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.34, .40, .52, 1); bg.inputs[1].default_value = .6
r = sc.render; r.engine = 'CYCLES'; sc.cycles.samples = 64; sc.cycles.use_denoising = True; r.film_transparent = True; sc.view_settings.view_transform = 'Standard'; r.image_settings.color_mode = 'RGBA'; r.resolution_x = r.resolution_y = 512; cd = bpy.data.cameras.new('c'); cam = bpy.data.objects.new('c', cd); cd.type = 'ORTHO'; sc.collection.objects.link(cam); sc.camera = cam
view = Vector((.16, -1, .24)).normalized(); q = (-view).to_track_quat('-Z', 'Y'); inv = q.inverted(); cam.rotation_euler = q.to_euler()
for n, o in guns.items():
    o.data.materials.clear(); o.data.materials.append(m); o.location = (0, 0, 0); o.rotation_euler = (0, -.46, .22); sc.collection.objects.link(o); bpy.context.view_layer.update(); p = [inv @ (o.matrix_world @ v.co) for v in o.data.vertices]; x0, x1, y0, y1 = min(k.x for k in p), max(k.x for k in p), min(k.y for k in p), max(k.y for k in p)
    cd.ortho_scale = max(x1 - x0, y1 - y0) * 1.04; cam.location = q @ Vector(((x0 + x1) / 2, (y0 + y1) / 2, 6)); f = os.path.join(icons, 'shotgun' + (n[8:] or '0') + '.png'); r.filepath = f; bpy.ops.render.render(write_still=True); Image.open(f).resize((256, 256), Image.LANCZOS).save(f); sc.collection.objects.unlink(o)
# the sign: a stubby double barrel and three nails leaving it
S = 192 * 4; y, x = np.mgrid[0:S, 0:S]; x = (x + .5) / 4; y = (y + .5) / 4; c, k = np.cos(-.42), np.sin(-.42); u = (x - 88) * c + (y - 108) * k; v = -(x - 88) * k + (y - 108) * c
def box(a0, a1, b0, b1, e=3): return np.hypot(np.maximum(np.abs(u - (a0 + a1) / 2) - (a1 - a0) / 2 + e, 0), np.maximum(np.abs(v - (b0 + b1) / 2) - (b1 - b0) / 2 + e, 0)) < e
s = box(-38, 34, -20, -4) | box(-38, 34, 0, 16) | box(30, 42, -25, 21) | box(-58, -26, -24, 22, 6) | box(-52, -30, -44, -28, 4); s |= (np.abs(v - 30 - (u + 44) * -.0) < 26) & (np.abs(u + 46 + (v - 20) * .35) < 10) & (v > 14); s |= box(-84, -54, -10, 14, 6)
for da, r0 in ((-.34, 54), (0, 60), (.34, 54)): p = u * np.cos(da) + (v + 2) * np.sin(da); n = -u * np.sin(da) + (v + 2) * np.cos(da); s |= (np.abs(n) < 3.4 * np.clip((r0 + 34 - p) / 8, 0, 1)) & (p > r0) & (p < r0 + 34); s |= (np.abs(n) < 8.5) & (p > r0 - 2) & (p < r0 + 4)
Image.fromarray(np.dstack([np.full((S, S, 3), 255, np.uint8), (s * 255).astype(np.uint8)])).resize((192, 192), Image.LANCZOS).save(os.path.join(signs, 'shotgun.png'))

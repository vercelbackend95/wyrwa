# Renders the devil's portrait and the weapon, crate and pickup icons from the sculpted models.
# HI=1 blender -b --factory-startup -t 4 -P icons_items.py -- hero            (hero.png and hero_face.png, dense sculpt, a few minutes)
# blender -b --factory-startup -t 4 -P icons_items.py -- bazooka0 [crate1 bomb ...]
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from m_items import *
names = args; ICONS = os.path.join(HERE, '..', '..', 'Assets', 'Wyrwa', 'Resources', 'Art', 'Icons'); hero_ = names[0] == 'hero'; TEAM = '46a8ff' if 'armor' in names else 'a3301f'          # neutral portrait: dried-blood red cloth; the shield is azure like the light of its crate
m = bpy.data.materials.new('v'); m.use_nodes = True; nt = m.node_tree; bs = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); L = nt.links.new
def node(t, **k):
    n = nt.nodes.new(t)
    for a, b in k.items(): setattr(n, a, b)
    return n
def ma(op, a, b=None):
    n = node('ShaderNodeMath', operation=op)
    for i, v in enumerate((a, b)):
        if v is not None: L(v, n.inputs[i]) if not isinstance(v, (int, float)) else setattr(n.inputs[i], 'default_value', v)
    return n.outputs[0]
at = node('ShaderNodeAttribute', attribute_name='Col'); g = node('ShaderNodeGamma'); g.inputs[1].default_value = 2.2; L(at.outputs['Color'], g.inputs[0]); mu = node('ShaderNodeMix', data_type='RGBA'); mu.inputs['A'].default_value = (*lin(TEAM), 1); mu.inputs['B'].default_value = (1, 1, 1, 1); L(at.outputs['Alpha'], mu.inputs['Factor']); mm = node('ShaderNodeMix', data_type='RGBA', blend_type='MULTIPLY'); mm.inputs['Factor'].default_value = 1; L(g.outputs[0], mm.inputs['A']); L(mu.outputs['Result'], mm.inputs['B'])
uv = node('ShaderNodeUVMap', uv_map='Mat'); sp = node('ShaderNodeSeparateXYZ'); L(uv.outputs[0], sp.inputs[0]); glow = ma('MAXIMUM', ma('SUBTRACT', sp.outputs[1], 2.), 0.); metal = ma('MULTIPLY', ma('MINIMUM', sp.outputs[1], 1.), ma('LESS_THAN', sp.outputs[1], 1.2))
tc = node('ShaderNodeTexCoord'); n1 = node('ShaderNodeTexNoise'); n1.inputs['Scale'].default_value = 55; n1.inputs['Detail'].default_value = 8; n1.inputs['Roughness'].default_value = .65; L(tc.outputs['Object'], n1.inputs['Vector']); vo = node('ShaderNodeTexVoronoi'); vo.inputs['Scale'].default_value = 120; L(tc.outputs['Object'], vo.inputs['Vector'])      # pores and creases of the hide, grain of metal and cloth
bp = node('ShaderNodeBump'); bp.inputs['Strength'].default_value = .42 if hero_ else .25; bp.inputs['Distance'].default_value = .004; L(ma('ADD', n1.outputs[0], ma('MULTIPLY', vo.outputs['Distance'], .5)), bp.inputs['Height']); L(bp.outputs[0], bs.inputs['Normal']); L(mm.outputs['Result'], bs.inputs['Base Color']); L(ma('ADD', ma('SUBTRACT', sp.outputs[0], 2.), ma('MULTIPLY', ma('SUBTRACT', n1.outputs[0], .5), .35)), bs.inputs['Roughness']); L(metal, bs.inputs['Metallic']); L(mm.outputs['Result'], bs.inputs['Emission Color']); L(ma('MULTIPLY', glow, 3.2 if hero_ else 2.4), bs.inputs['Emission Strength'])
def light(d, e, c, size, at_=(0, 0, 1)):
    """Area light shining from direction d on the subject."""
    d = Vector(d).normalized(); o = bpy.data.objects.new('l', bpy.data.lights.new('l', 'AREA')); o.data.energy = e; o.data.color = c; o.data.size = size; o.location = Vector(at_) + d * 4; o.rotation_euler = d.to_track_quat('Z', 'Y').to_euler(); sc.collection.objects.link(o)
def shoot(vis, view, W, H, path, box=None, fit=1.04, lens=0, samples=64):
    for o in vis: o.data.materials.clear(); o.data.materials.append(m)
    bpy.context.view_layer.update(); d = Vector(view).normalized(); q = (-d).to_track_quat('-Z', 'Y'); inv = q.inverted(); P = [inv @ (o.matrix_world @ v.co) for o in vis for v in list(o.data.vertices)[::7]] if box is None else [inv @ Vector(p) for p in box]; x0, x1, y0, y1 = min(p.x for p in P), max(p.x for p in P), min(p.y for p in P), max(p.y for p in P); cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'
    cam.data.ortho_scale = max(x1 - x0, (y1 - y0) * W / H) * fit if W >= H else max((x1 - x0) * H / W, y1 - y0) * fit; cam.rotation_euler = q.to_euler(); cam.location = q @ Vector(((x0 + x1) / 2, (y0 + y1) / 2, 8)); sc.render.resolution_x, sc.render.resolution_y = W, H; sc.cycles.samples = samples; sc.render.filepath = os.path.join(ICONS, path + '.png'); bpy.ops.render.render(write_still=True)
sc.render.engine = 'CYCLES'; sc.cycles.use_denoising = True; sc.render.film_transparent = True; sc.view_settings.view_transform = 'Standard'; sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'; w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.34, .40, .52, 1); bg.inputs[1].default_value = .22 if hero_ else .5
def bomb(): b = ell((0, 0, 0), (.5, .5, .5), cut=.03, seed=4); solid(b, 'black', 3000, (-.6, -.6, -.6), (.6, .6, .6), .02); solid(band(b, (0, 0, 0), (.3, .2, 1), .07, .03), 'iron', 900, (-.6, -.6, -.6), (.6, .6, .6), .02); [rivet(*on(band(b, (0, 0, 0), (.3, .2, 1), .07, .03), (math.cos(a), math.sin(a), -.3 * math.cos(a) - .2 * math.sin(a)), (-math.cos(a), -math.sin(a), .3 * math.cos(a) + .2 * math.sin(a)), 1), .04) for a in [i * math.tau / 10 for i in range(10)]]; solid(cy((.16, 0, .52), .15, .10, .03, (0, .3, 0)), 'brass', 500, (-.1, -.3, .3), (.5, .3, .8), .015); tube([(.19, 0, .6), (.24, 0, .74), (.36, 0, .82), (.48, 0, .80)], [.035] * 4, 'wrap', 7); solid(ell((.52, 0, .80), (.10, .10, .10), cut=.2), 'ember', 200, (.35, -.2, .6), (.7, .2, 1), .015); return close('Bomb')
def medkit():
    b = Disp(bx((0, 0, 0), (.58, .24, .42), .09), 6, .03, 3); red = lambda C, M, P, N: (C * A(1.75, .55, .5), M); solid(b, 'leather', 3000, (-.7, -.4, -.55), (.7, .4, .55), .018, hook=red); fl = And(Grow(b, .03), lambda P: .02 + .10 * np.abs(P[:, 0]) - P[:, 2], k=.02); solid(fl, 'leather', 2000, (-.7, -.4, -.1), (.7, .4, .55), .016, hook=lambda C, M, P, N: (C * A(1.5, .5, .45), M)); solid(U(bx((0, -.285, .10), (.055, .03, .19), .015), bx((0, -.285, .10), (.19, .03, .055), .015)), 'wrap', 900, (-.3, -.4, -.2), (.3, -.2, .4), .012, hook=lambda C, M, P, N: (np.clip(C * 1.5, 0, 1), M))
    for x in (-.38, .38): solid(bx((x, 0, 0), (.045, .285, .47), .02), 'leatherd', 700, (x - .1, -.4, -.55), (x + .1, .4, .55), .014); solid(Cut(bx((x, -.30, -.12), (.075, .02, .065), .012), bx((x, -.3, -.12), (.045, .1, .035), .005)), 'brass', 300, (x - .12, -.4, -.25), (x + .12, -.2, .0), .01)
    solid(And(tor((0, 0, .44), .17, .035, X90), pl((0, 0, -1), -.42)), 'leatherd', 500, (-.25, -.08, .38), (.25, .08, .7), .014); return close('Medkit')
if hero_:
    made = {n: f() for n, f in PARTS.items()}; gunner = bazooka(0); [setattr(o, 'hide_render', True) for o in made.values()]
    vis = pose(made, dict(lean=.36, head=(.06, .10, -.30), jaw=.24, near=(.13, -.42, .66), far=(.40, .44, 1.02), hn=(0, .5, 0), hf=(-.7, -.7, .2))); gunner.scale = (.74,) * 3; gunner.rotation_euler = (0, .42, -.10); gunner.location = (.20, -.36, .72); vis.append(gunner)
    light((.35, -.75, 1.15), 330, (1, .74, .46), 1.1); light((-1, .55, .75), 520, (.42, .62, 1), 1.0); light((1, .9, .35), 200, (.45, .62, 1), .9); light((1, -.5, -.35), 26, (1, .45, .2), 1.6); shoot(vis, (1, -.95, .10), 1322, 2048, 'hero', fit=1.03, samples=110)
    hd = next(o for o in vis if o.name.startswith('DHead')); c = hd.matrix_world @ Vector((.10, 0, .13)); shoot(vis, (1, -.95, .10), 768, 768, 'hero_face', box=[c + Vector(p) for p in ((-.30, -.20, -.25), (.30, .20, .27))], fit=1.0, samples=110)
else:
    from m_crates import cross, shield, flame; MADE = dict(bomb=bomb, medkit=cross, armor=shield, frenzy=flame, drill=drill); light((-.5, -.8, 1), 330, (1, .80, .58), 1.2, (0, 0, 0)); light((1, .8, .5), 480, (.5, .68, 1), 1, (0, 0, 0)); light((-1, .6, .2), 200, (.5, .65, 1), 1, (0, 0, 0)); last = []
    for n in names:
        for o in last: o.hide_render = True
        o = bazooka(int(n[-1])) if n.startswith('bazooka') else crate(int(n[-1])) if n.startswith('crate') else MADE[n](); o.location = (0, 0, 0); o.rotation_euler = (0, -.42, .25) if n.startswith('bazooka') else (0, .55, .3) if n == 'drill' else (0, 0, .48); last = [o]; shoot([o], (.12, -1, .26), 512, 512, n, fit=1.06, samples=48)

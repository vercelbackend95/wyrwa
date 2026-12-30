# Renders seamless terrain textures from real sculpted geometry.
# blender -b --factory-startup -t 6 -P textures.py -- <name>
import bpy, math, random, sys, os
name = sys.argv[sys.argv.index('--') + 1]
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Wyrwa', 'Resources', 'Art', 'Textures')
T = 4.0; random.seed(sum(map(ord, name)) * 7)
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
def hexc(h): 
    c = [int(h[i:i+2], 16) / 255 for i in (0, 2, 4)]; return [((x + .055) / 1.055) ** 2.4 if x > .04045 else x / 12.92 for x in c] + [1]
mats = {}
def mat(h, rough=.75):
    if h in mats: return mats[h]
    m = bpy.data.materials.new(h); m.use_nodes = True; b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = hexc(h); b.inputs['Roughness'].default_value = rough; mats[h] = m; return m
def wrap(o, r=1.2):
    # repeat across the tile edges so the picture is seamless
    x, y = o.location.x, o.location.y
    for dx in (-T, 0, T):
        for dy in (-T, 0, T):
            if dx == dy == 0: continue
            if -r < x + dx < T + r and -r < y + dy < T + r:
                c = o.copy(); c.location.x += dx; c.location.y += dy; sc.collection.objects.link(c)
def slab(poly, h, bevel, m, z=0.0, tilt=0.0, wrapr=1.6, seg=3):
    cx = sum(p[0] for p in poly) / len(poly); cy = sum(p[1] for p in poly) / len(poly); n = len(poly)
    v = [(p[0] - cx, p[1] - cy, 0) for p in poly] + [(p[0] - cx, p[1] - cy, h) for p in poly]
    f = [tuple(range(n - 1, -1, -1)), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
    me = bpy.data.meshes.new('s'); me.from_pydata(v, [], f); me.materials.append(m); o = bpy.data.objects.new('s', me); sc.collection.objects.link(o)
    o.location = (cx, cy, z); o.rotation_euler = (random.uniform(-tilt, tilt), random.uniform(-tilt, tilt), 0)
    b = o.modifiers.new('b', 'BEVEL'); b.width = bevel; b.segments = seg; b.limit_method = 'ANGLE'
    for p in me.polygons: p.use_smooth = True
    wrap(o, wrapr); return o
def clip(poly, a, b, c):  # keep a*x+b*y<=c
    out = []
    for i in range(len(poly)):
        p, q = poly[i], poly[(i + 1) % len(poly)]; dp = a * p[0] + b * p[1] - c; dq = a * q[0] + b * q[1] - c
        if dp <= 0: out.append(p)
        if dp * dq < 0: t = dp / (dp - dq); out.append((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t))
    return out
def cells(n, gap, sy=1.0):
    pts = []; tries = 0; mind = T / math.sqrt(n) * .78
    while len(pts) < n and tries < 9000:
        tries += 1; p = (random.uniform(0, T), random.uniform(0, T))
        if all(math.hypot(min(abs(p[0] - q[0]), T - abs(p[0] - q[0])), min(abs(p[1] - q[1]), T - abs(p[1] - q[1])) / sy) > mind for q in pts): pts.append(p)
    allp = [(x + dx, y + dy) for x, y in pts for dx in (-T, 0, T) for dy in (-T, 0, T)]
    for x, y in pts:
        poly = [(x - 2, y - 2), (x + 2, y - 2), (x + 2, y + 2), (x - 2, y + 2)]
        for qx, qy in allp:
            a, b = qx - x, (qy - y) / sy; l = math.hypot(a, b)
            if l < 1e-6 or l > 4: continue
            a /= l; b /= l; poly = clip(poly, a, b, a * (x + qx) / 2 + b * (y + qy) / 2 - gap)
            if len(poly) < 3: break
        if len(poly) >= 3: yield poly
def ball(x, y, z, r, m, sx=1, sy=1, sz=1):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, radius=r, location=(x, y, z)); o = bpy.context.object; o.scale = (sx, sy, sz); o.rotation_euler.z = random.uniform(0, 3); o.data.materials.append(m); bpy.ops.object.shade_smooth(); wrap(o, r * 2 + .2); return o
def ground(h):
    bpy.ops.mesh.primitive_plane_add(size=30, location=(2, 2, 0)); bpy.context.object.data.materials.append(mat(h, 1))

if name == 'dirt':      # light on purpose: the game tints it by depth
    ground('B99A8C')
    for p in cells(30, .012): slab(p, random.uniform(.05, .17), .09, mat(random.choice(['D8BEB0', 'DEC6B8', 'D0B3A4', 'D6B9AA'])), 0, .05)
    for i in range(26): ball(random.uniform(0, T), random.uniform(0, T), .14, random.uniform(.05, .15), mat(random.choice(['F3E4DA', 'EFD9CC', 'B7978B'])), 1.3, 1, .7)
elif name == 'rock':
    ground('2E2450')
    for p in cells(13, .035): slab(p, random.uniform(.25, .55), .13, mat(random.choice(['7D68B4', '8A74C2', '7260A6', '9480CC'])), 0, .13)
    for p in cells(9, .5): slab(p, .1, .05, mat('A593DA'), .5, .3)
elif name == 'brick':
    ground('6E2A34'); rows = 6; rh = T / rows
    for r in range(rows):
        cols = 3; w = T / cols
        for c in range(cols):
            x0 = c * w + (w / 2 if r % 2 else 0); g = .035; j = lambda: random.uniform(-.02, .02)
            slab([(x0 + g + j(), r * rh + g + j()), (x0 + w - g + j(), r * rh + g + j()), (x0 + w - g + j(), (r + 1) * rh - g + j()), (x0 + g + j(), (r + 1) * rh - g + j())], random.uniform(.2, .3), .075, mat(random.choice(['E0604E', 'D65546', 'EA7058', 'C94B44', 'F08064'])), 0, .04)
elif name == 'wood':
    ground('6B3A1E'); rows = 5; rh = T / rows
    for r in range(rows):
        y0 = r * rh; g = .03; off = random.uniform(0, T); col = random.choice(['E9A94A', 'F0B65A', 'DE9A40'])
        for k in range(2):
            x0 = off + k * T / 2; slab([(x0 + g, y0 + g), (x0 + T / 2 - g, y0 + g), (x0 + T / 2 - g, y0 + rh - g), (x0 + g, y0 + rh - g)], random.uniform(.2, .28), .07, mat(col), 0, .015, 2.2)
            for q in range(4):
                gy = y0 + rh * (.2 + .2 * q); gx = x0 + random.uniform(.15, .5); l = random.uniform(.5, 1.2); slab([(gx, gy), (gx + l, gy + .012), (gx + l, gy + .03), (gx, gy + .035)], .03, .01, mat('B9762C'), .24, 0, 2)
            for ex in (.14, T / 2 - .14): ball((x0 + ex) % T, y0 + rh / 2, .28, .055, mat('5C4A6E', .35), 1, 1, .6)
elif name == 'metal':
    ground('151C3A'); n = 2; w = T / n
    for i in range(n):
        for j in range(n):
            x, y, g = i * w, j * w, .03; slab([(x + g, y + g), (x + w - g, y + g), (x + w - g, y + w - g), (x + g, y + w - g)], .22, .08, mat(random.choice(['3C4C8C', '42549A', '364580']), .45))
            q = .34; slab([(x + q, y + q), (x + w - q, y + q), (x + w - q, y + w - q), (x + q, y + w - q)], .08, .05, mat('5064AC', .4), .2)
            for ax in (.17, w - .17):
                for ay in (.17, w / 2, w - .17): ball(x + ax, y + ay, .23, .07, mat('8FA3DE', .3), 1, 1, .6)
elif name == 'foam':
    ground('0E8E96')
    for r0, n in ((.42, 14), (.26, 34), (.14, 70)):
        for i in range(n): ball(random.uniform(0, T), random.uniform(0, T), random.uniform(0, .12), r0 * random.uniform(.8, 1.15), mat(random.choice(['4FE0D2', '6BEBDD', '38CFC6', '8FF5E8']), .3), 1, 1, .8)

sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy = 2.6; sun.data.angle = .5; sun.rotation_euler = (math.radians(-38), math.radians(-30), 0); sc.collection.objects.link(sun)
wd = bpy.data.worlds.new('w'); sc.world = wd; wd.use_nodes = True; bg = next(n for n in wd.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.85, .88, 1, 1); bg.inputs[1].default_value = .75
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); cam.data.type = 'ORTHO'; cam.data.ortho_scale = T; cam.location = (T / 2, T / 2, 10); sc.collection.objects.link(cam); sc.camera = cam
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 48; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 3
sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x = sc.render.resolution_y = 512; sc.render.filepath = os.path.join(OUT, name + '.png'); sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGB'
bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)), f'tex_{name}.blend'), compress=True)

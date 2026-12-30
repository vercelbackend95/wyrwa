# Interface pictures that did not come with the stone set in Resources/UI: the skull, the sign of Doom, its vignette, and the lit outline for keyboard and gamepad focus.
# The skull is a sculpted relief: a height map drawn with numpy, turned into a mesh and lit in Cycles.
# blender -b --factory-startup -t 4 -P icons_ui.py -- <skull|doom|vignette|focus>
import bpy, math, sys, os
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
name = sys.argv[-1]; RES = os.path.join(HERE, '..', '..', 'Assets', 'Wyrwa', 'Resources'); ICONS = os.path.join(RES, 'Art', 'Icons'); UI = os.path.join(RES, 'UI')
def srgb(h): return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
def lin(c): c = np.asarray(c, float); return np.where(c > .04045, ((c + .055) / 1.055) ** 2.4, c / 12.92)
def L(h): return lin(srgb(h))
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, t): return a + (b - a) * t
def grid(W, H, k=1.): y, x = np.mgrid[0:int(H * k), 0:int(W * k)]; return (x + .5) / k, (y + .5) / k      # picture coordinates, y down

# ---------- noise ----------
def noise(x, y, s, seed=0):
    r = np.random.RandomState(seed).rand(256, 256); u, v = x / s, y / s; i, j = np.floor(u).astype(int), np.floor(v).astype(int); fu, fv = u - i, v - j; fu, fv = fu * fu * (3 - 2 * fu), fv * fv * (3 - 2 * fv)
    a = lambda p, q: r[(j + q) & 255, (i + p) & 255]
    return mix(mix(a(0, 0), a(1, 0), fu), mix(a(0, 1), a(1, 1), fu), fv) * 2 - 1
def fbm(x, y, s, o=4, seed=0, g=.5): return sum(noise(x, y, s / 2 ** i, seed + i * 7) * g ** i for i in range(o)) / sum(g ** i for i in range(o))
def cells(x, y, s, seed=0, jit=.9):
    """Broken-stone pattern: distance to the crack, number of the piece, middle of the piece."""
    r = np.random.RandomState(seed); jx, jy, idn = (r.rand(128, 128) - .5) * jit, (r.rand(128, 128) - .5) * jit, r.rand(128, 128); u, v = x / s, y / s; ci, cj = np.floor(u).astype(int), np.floor(v).astype(int)
    f1 = np.full(x.shape, 9.); f2 = f1.copy(); cx = np.zeros(x.shape); cy = cx.copy(); cid = cx.copy()
    for dj in (-1, 0, 1):
        for di in (-1, 0, 1):
            i, j = ci + di, cj + dj; px, py = i + .5 + jx[j & 127, i & 127], j + .5 + jy[j & 127, i & 127]; d = np.hypot(px - u, py - v); n = d < f1; f2 = np.where(n, f1, np.minimum(f2, d)); f1 = np.where(n, d, f1); cx = np.where(n, px, cx); cy = np.where(n, py, cy); cid = np.where(n, idn[j & 127, i & 127], cid)
    return (f2 - f1) * s * .5, cid, cx * s, cy * s

# ---------- shapes ----------
def shape(contours, x, y):
    """Signed distance to straight-edged outlines, positive inside. Mitred, so bevels meet in sharp ridges like chisel cuts."""
    d = np.full(x.shape, 1e9); ins = np.zeros(x.shape, bool)
    for c in contours:
        for i in range(len(c)):
            (ax, ay), (bx, by) = c[i - 1], c[i]; ex, ey = bx - ax, by - ay; t = np.clip(((x - ax) * ex + (y - ay) * ey) / (ex * ex + ey * ey + 1e-9), 0, 1); d = np.minimum(d, np.hypot(x - ax - ex * t, y - ay - ey * t))
            if ay != by: ins ^= ((ay > y) != (by > y)) & (x < ex * (y - ay) / (by - ay) + ax)
    return np.where(ins, d, -d)
# ---------- lighting ----------
def render(path, W, H, h, alpha, col, rough, metal, emit=None, key=5., keycol='FFD9A8', fill=.55, samples=48, sun=(-.62, .72, .75), soft=.12, rim=1.2, only_emit=False, res=1.):
    """h: height in pixels, col: linear colour. Pixels with alpha under half are left out of the mesh."""
    from mathutils import Vector
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; gh, gw = h.shape; k = gw / W; S = .01
    yy, xx = np.mgrid[0:gh, 0:gw]; co = np.stack(((xx + .5) / k * S, -h * S, -(yy + .5) / k * S), -1).reshape(-1, 3).astype(np.float32); keep = alpha > .5
    idx = np.arange(gh * gw).reshape(gh, gw); q = keep[:-1, :-1] & keep[1:, :-1] & keep[:-1, 1:] & keep[1:, 1:]; f = np.stack((idx[:-1, :-1][q], idx[1:, :-1][q], idx[1:, 1:][q], idx[:-1, 1:][q]), -1).astype(np.int32)
    me = bpy.data.meshes.new('r'); me.vertices.add(len(co)); me.vertices.foreach_set('co', co.ravel()); me.loops.add(f.size); me.loops.foreach_set('vertex_index', f.ravel()); me.polygons.add(len(f)); me.polygons.foreach_set('loop_start', np.arange(0, f.size, 4, dtype=np.int32)); me.polygons.foreach_set('use_smooth', np.ones(len(f), bool)); me.update(calc_edges=True)
    a = me.attributes.new('Col', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.concatenate((np.clip(col, 0, 1).reshape(-1, 3), np.ones((gh * gw, 1))), 1).astype(np.float32).ravel())
    one = np.ones((gh, gw)); e = one * 0 if emit is None else emit; b = me.attributes.new('Mat', 'FLOAT_COLOR', 'POINT'); b.data.foreach_set('color', np.stack((rough * one, metal * one, e, one), -1).astype(np.float32).ravel())
    o = bpy.data.objects.new('r', me); sc.collection.objects.link(o); m = bpy.data.materials.new('m'); m.use_nodes = True; nt = m.node_tree; p = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'Col'; mt = nt.nodes.new('ShaderNodeAttribute'); mt.attribute_name = 'Mat'; sp = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(mt.outputs['Color'], sp.inputs[0])
    if only_emit: p.inputs['Base Color'].default_value = (0, 0, 0, 1); p.inputs['Specular IOR Level'].default_value = 0
    else: nt.links.new(at.outputs['Color'], p.inputs['Base Color']); nt.links.new(sp.outputs[0], p.inputs['Roughness']); nt.links.new(sp.outputs[1], p.inputs['Metallic'])
    ramp = nt.nodes.new('ShaderNodeValToRGB'); ramp.color_ramp.elements[0].color = (0, 0, 0, 1); ramp.color_ramp.elements[1].color = (1, .42, .09, 1); mid = ramp.color_ramp.elements.new(.5); mid.color = (.75, .07, .012, 1); nt.links.new(sp.outputs[2], ramp.inputs[0]); nt.links.new(ramp.outputs[0], p.inputs['Emission Color']); p.inputs['Emission Strength'].default_value = 1.6; me.materials.append(m)
    c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera = c; c.data.type = 'ORTHO'; c.data.ortho_scale = max(W, H) * S; c.location = (W * S / 2, -50, -H * S / 2); c.rotation_euler = (math.pi / 2, 0, 0); c.data.clip_end = 200
    def sunlight(d, e, cl, ang): s = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); s.data.energy = e; s.data.color = L(cl); s.data.angle = ang; s.rotation_euler = Vector(d).to_track_quat('Z', 'Y').to_euler(); sc.collection.objects.link(s)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (*L('9DB4CC'), 1); bg.inputs[1].default_value = 0 if only_emit else fill
    if not only_emit: sunlight((sun[0], -sun[2], sun[1]), key, keycol, soft); sunlight((.8, -.35, -.5), rim, 'FF9A5A', .3)
    sc.render.engine = 'CYCLES'; sc.cycles.samples = samples; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'; sc.render.film_transparent = True; sc.render.resolution_x, sc.render.resolution_y = round(W * res), round(H * res); sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'; sc.render.filepath = path; bpy.ops.render.render(write_still=True)
def save(path, rgb, a):
    """Write an sRGB picture directly."""
    H, W = a.shape; im = bpy.data.images.new('i', W, H, alpha=True); im.alpha_mode = 'STRAIGHT'; im.pixels.foreach_set(np.concatenate((np.clip(rgb, 0, 1), np.clip(a, 0, 1)[..., None]), -1)[::-1].astype(np.float32).ravel()); im.filepath_raw = path; im.file_format = 'PNG'; im.save()

# ---------- the pictures ----------
def soften(m, n):
    for _ in range(n): m = (m + np.roll(m, 1, 0) + np.roll(m, -1, 0) + np.roll(m, 1, 1) + np.roll(m, -1, 1)) / 5
    return m
def skull():
    W = H = 256; x, y = grid(W, H, 3); u, v = (x - 128) / 100, (y - 128) / 100; s = np.abs(u); wob = fbm(x, y, 40, 4, 2)
    def ell(q, cx, cy, rx, ry, rz, n=2.): t = 1 - (np.abs((q - cx) / rx) ** n + np.abs((v - cy) / ry) ** n); return np.where(t > 0, rz * np.sqrt(np.maximum(t, 0)), -.35)
    def su(a, b, k=.12): t = np.clip(.5 + .5 * (a - b) / k, 0, 1); return mix(b, a, t) + k * t * (1 - t)
    h = ell(u, 0, -.28, .86, .80, .80, 2.3); h = su(h, ell(s, .52, .22, .30, .22, .62)); h = su(h, ell(u, 0, .42, .50, .52, .60, 3.2), .1); h = su(h, ell(s, .36, -.16, .36, .15, .86), .1); out = h > 0
    sock = np.maximum(0, 1 - (((s - .37) / .25) ** 2 + ((v - .10 + (s - .37) * .35) / .20) ** 2)); h -= ss(0, .45, sock) * .62; nb = soften(((v > .24) & (v < .50) & (np.abs(u) < (v - .22) * .5)) * 1., 4)
    h -= nb * .4; tooth = (v > .60) & (np.abs(u) < .42); gap = np.minimum.reduce([np.abs(s - k) for k in (.0, .135, .27, .40)]); h -= tooth * ss(.030, .008, gap) * .26; h -= ss(.022, .006, np.abs(v - .735)) * (np.abs(u) < .44) * .16; h -= np.maximum(ell(s, .60, .48, .20, .26, 1), 0) * .22
    crk = np.abs(u + .30 - .16 * noise(x, y, 22, 7) - (v + .6) * .35); h -= ss(.022, .004, crk) * ss(-.2, -.35, v) * .16; h += wob * .035 + noise(x, y, 5, 9) * .008; miss = (u > .14) & (u < .27); h = np.where(tooth & miss & (v > .735), h - .3, h); out &= ~(miss & (v > .80))
    dark = np.clip(ss(0, .3, sock) + nb + tooth * ss(.03, .01, gap) * .8, 0, 1); col = mix(L('9A917F'), L('CFC3AA'), ss(-.1, .5, wob)[..., None]); col = mix(col, L('5B4632'), (ss(.05, .5, fbm(x, y, 26, 4, 12)) * .55)[..., None]); col = mix(col, L('0C0908'), dark[..., None])
    render(os.path.join(ICONS, 'skull.png'), W, H, h * 100, out * 1., col, .5, .35, None, key=4.6, fill=.6, rim=1.6)
def focus():
    """<stone>_fokus.png: the same stone with a thin lamp-coloured line that follows its broken edge."""
    for n in ('btn_glowny', 'btn_ciemny', 'btn_ciemny2', 'btn_maly', 'btn_wybierz'):
        im = bpy.data.images.load(os.path.join(UI, n + '.png')); W, H = im.size; px = np.empty(W * H * 4, np.float32); im.pixels.foreach_get(px); px = px.reshape(H, W, 4)[::-1]; a, body = px[..., 3], px[..., 3] > .93; y, x = np.mgrid[-7:8, -7:8]; line = np.zeros((H, W))
        for i, j in zip(x.ravel(), y.ravel()):
            r = math.hypot(i, j)
            if r <= 7: line = np.maximum(line, np.roll(np.roll(body, i, 1), j, 0) * min(1, 7.5 - r))
        t = (line * (1 - body))[..., None]; save(os.path.join(UI, n + '_fokus.png'), px[..., :3] * (1 - t) + srgb('F0C987') * t, np.maximum(line, a))
def doom():
    """The sign of Doom: a star in a ring, scratched by hand. White, coloured in the game."""
    W = 192; x, y = grid(W, W, 3); X, Y = x + fbm(x, y, 34, 3, 3) * 3.4, y + fbm(x, y, 34, 3, 8) * 3.4; rough = fbm(x, y, 13, 3, 14) * 2.3; r = np.hypot(X - 96, Y - 96); ang = np.arctan2(Y - 96, X - 96)
    ring = 6.6 + 1.6 * np.sin(ang * 2 + .8) + rough - np.abs(r - 81); p = [(96 + 78 * math.sin(k * 4 * math.pi / 5), 96 - 78 * math.cos(k * 4 * math.pi / 5)) for k in range(6)]; star = np.full(x.shape, -99.)
    for (ax, ay), (bx, by) in zip(p, p[1:]):   # five strokes, each heavy where the hand starts and thin where it leaves
        ex, ey = bx - ax, by - ay; t = np.clip(((X - ax) * ex + (Y - ay) * ey) / (ex * ex + ey * ey), -.03, 1.03); star = np.maximum(star, 7.4 - 2.4 * t + rough - np.hypot(X - ax - ex * t, Y - ay - ey * t))
    a = ss(-.7, .7, np.maximum(ring, star)); a = a.reshape(W, 3, W, 3).mean((1, 3)); save(os.path.join(UI, 'ikony', 'doom.png'), np.ones((W, W, 3)), a)
def vignette():
    """winieta_doom.png: violet that creeps in from the edges of the screen while the player is possessed."""
    W, H = 512, 256; x, y = grid(W, H); u, v = np.abs(x / W * 2 - 1), np.abs(y / H * 2 - 1); d = (u ** 3.2 + v ** 3.2) ** (1 / 3.2) + fbm(x, y, 60, 4, 5) * .09; save(os.path.join(UI, 'winieta_doom.png'), np.ones((H, W, 3)) * srgb('7A2FE0'), ss(.70, 1.16, d) * .85)
os.makedirs(UI, exist_ok=True); globals()[name]()

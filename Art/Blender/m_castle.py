# The castles of the map "Dwa Zamki": the flags and their stands, banners, stone frames of windows, what stands about in the halls and on the field.
# blender -b --factory-startup -t 4 -P m_castle.py -- [preview.png]
# Three kinds of models, told apart by the material the game gives them:
#   stone  (Terrain shader, one fixed material)  only the shape counts
#   things (Fog shader)                          vertex alpha 1; 0 would glow
#   cloth  (Foliage shader)                      vertex alpha: how far the wind moves the point
# The flag itself (Toon shader) is bent by the game, FlagView.cs: here it lies flat, x along the cloth from the pole, z up. Its vertex alpha 0 takes the team colour.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from dress import *
import bmesh
BRASS_, BONE_, IRON_ = 'C79A4B', 'E9DFC9', '4A4A4E'
def at(x, z): return (x, 0, z)

# ---------- cloth ----------
# Emblems, half a unit to each side. Ours: a tower. Theirs: the head of a bull. Different in shape, so that nobody has to trust the colour alone.
TOWER = ([(-.34, -.5), (-.25, .16), (-.40, .21), (-.40, .5), (-.22, .5), (-.22, .36), (-.09, .36), (-.09, .5), (.09, .5), (.09, .36), (.22, .36), (.22, .5), (.40, .5), (.40, .21), (.25, .16), (.34, -.5)],
         [[(-.10, -.5), (-.10, -.22), (-.06, -.13), (0, -.10), (.06, -.13), (.10, -.22), (.10, -.5)], [(-.045, .0), (-.045, .14), (.045, .14), (.045, .0)]])
h = [(0, .18), (.12, .23), (.24, .18), (.37, .24), (.42, .50), (.55, .30), (.48, .08), (.30, .02), (.21, .03), (.18, -.16), (.115, -.40), (.07, -.50), (0, -.52)]
BULL = ([(-x, z) for x, z in reversed(h[1:-1])] + h, [[(s * x, z) for x, z in q][::s] for s in (1, -1) for q in ([(.045, -.06), (.155, .02), (.135, -.10)], [(.02, -.37), (.055, -.33), (.05, -.42)])])
def sheet(poly, size, cx, cz, lift, colour, alpha, fine=.10):
    """A flat patch cut to an outline, in small triangles so that it can follow the folds."""
    b = bmesh.new(); b.faces.new([b.verts.new((cx + x * size, 0, cz + z * size)) for x, z in poly]); bmesh.ops.triangulate(b, faces=b.faces[:])
    for _ in range(6):
        long = [e for e in b.edges if e.calc_length() > fine]
        if not long: break
        bmesh.ops.subdivide_edges(b, edges=long, cuts=1); bmesh.ops.triangulate(b, faces=[f for f in b.faces if len(f.verts) > 3])
    V = [v.co.copy() for v in b.verts]; b.verts.index_update(); F = [tuple(v.index for v in f.verts) for f in b.faces]; b.free(); return V, F, lift, colour, alpha
def cloth(name, parts, fold, loc, both):
    """Joins patches into one mesh. fold(x, z) moves a point towards the camera and sideways and gives its slope; both: a second side for the back."""
    V, F, C, N = [], [], [], []
    for side in ((-1, 1) if both else (-1,)):
        for v, f, lift, colour, alpha in parts:
            k = len(V)
            for p in v:
                q, n = fold(p.x, p.z); V.append(Vector((p.x, 0, p.z)) + q + n * (lift if side < 0 else -lift)); N.append(n if side < 0 else -n)
            for t in f:
                g = (v[t[1]] - v[t[0]]).cross(v[t[2]] - v[t[0]]).y; t = t if (g < 0) == (side < 0) else t[::-1]; F.append(tuple(i + k for i in t)); C += [(*colour(v[i]), alpha(v[i])) for i in t] if callable(colour) else [(*colour, alpha(v[i])) for i in t]
    me = bpy.data.meshes.new(name); me.from_pydata(V, [], F); me.update(); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); 
    # from_pydata keeps the order of faces and corners
    for i in range(len(me.loops)): a.data[i].color = C[i]
    for p in me.polygons: p.use_smooth = True
    me.uv_layers.new(name='UV'); [setattr(q, 'uv', (0, 0)) for q in me.uv_layers['UV'].data]; me.normals_split_custom_set_from_vertices([tuple(n.normalized()) for n in N]); o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); o.location = loc; return o
def grid(xs, zs, shape, lift, colour, alpha):
    """A patch over a grid of lines; shape(u, w) says where a crossing lies."""
    n = len(xs); V = [Vector((*[shape(u, w)[0]], 0, shape(u, w)[1])) for w in zs for u in xs]; return V, [(j * n + i, j * n + i + 1, j * n + n + i + 1, j * n + n + i) for j in range(len(zs) - 1) for i in range(n - 1)], lift, colour, alpha
def steps(a, b, n): return [a + (b - a) * i / n for i in range(n + 1)]
def k(c, f): return tuple(x * f for x in lin(c))

def flags():
    L, H, B = 2.45, 1.62, .10                                                    # length, height, width of the border
    def shape(u, w): return u * (L - .52 * (1 - abs(2 * w - 1)) ** .9), w * H - H    # a swallow tail
    flat = lambda x, z: (Vector(), Vector((0, -1, 0))); one = lambda p: 1.0; team = lambda p: 0.0
    for s, (outline, holes) in enumerate((TOWER, BULL)):
        U = lambda a, b, n: steps(a, b, n); mid = grid(U(0, .955, 22), U(B / H, 1 - B / H, 8), shape, .016, (.92, .92, .92), team)
        rim = [grid(U(0, 1, 23), U(0, B / H, 1), shape, .016, k(BRASS_, 1.0), one), grid(U(0, 1, 23), U(1 - B / H, 1, 1), shape, .016, k(BRASS_, 1.0), one), grid(U(.955, 1, 1), U(B / H, 1 - B / H, 8), shape, .016, k(BRASS_, 1.0), one)]
        z = .92 if s == 0 else 1.02; parts = [mid] + rim + [sheet(outline, z * 1.10, .98, -H / 2, .026, k('16130F', .8), one, .15), sheet(outline, z, .98, -H / 2, .040, k(BONE_, 1.0), one, .15)] + [sheet(q, z, .98, -H / 2, .054, k('241C16', 1), one, .15) for q in holes]
        cloth('FlagCloth' + str(s), parts, flat, (s * 4 - 14, 0, 12), True)
    # pole, 4 units, its foot at 0: ash wood, iron shoe, brass collar and spearhead, a cord
    tube([(0, 0, 0), (0, 0, 1.2), (0, 0, 2.6), (0, 0, 3.72)], [.062, .066, .060, .052], '7A5636', v=9); cyl((0, 0, .10), .078, .26, IRON_, v=10, bev=.01); cyl((0, 0, 3.70), .095, .10, BRASS_, v=12, bev=.015); ball((0, 0, 3.80), .10, BRASS_, seg=12); cyl((0, 0, 1.94), .082, .06, BRASS_, v=10, bev=.01)
    me = bpy.data.meshes.new('s'); q = [(0, 0, 3.86), (.13, 0, 4.04), (0, 0, 4.42), (-.13, 0, 4.04), (0, .045, 4.06), (0, -.045, 4.06)]; me.from_pydata(q, [], [(0, 1, 5), (1, 2, 5), (2, 3, 5), (3, 0, 5), (1, 0, 4), (2, 1, 4), (3, 2, 4), (0, 3, 4)]); o = bpy.data.objects.new('s', me); sc.collection.objects.link(o); bpy.context.view_layer.objects.active = o; done(o, 'E6C07A', smooth=False)
    for a in (-.05, .06): tube([(a, -.08, 3.66), (a * 3, -.13, 3.2), (a * 2.2, -.11, 2.7)], [.014, .016, .012], 'D8B25E', v=5); cyl((a * 2.2, -.11, 2.62), .035, .16, BRASS_, r2=.012, v=7, bev=0)
    finish('FlagPole', (-6, 0, 12))
    # stand: two rough steps of stone, drawn with the masonry; a ring let into the top that takes the team colour, and a socket for the pole
    def slab(r, z, hgt, n, seed):
        for i in range(n):
            a = (i + .5) / n * math.tau; w = r * math.tan(math.pi / n) * 1.90; o = box((math.cos(a) * r * .56, math.sin(a) * r * .56 * .62, z + hgt / 2), (r * .86, w * .84, hgt + .02 * noise.noise(Vector((i, seed, 0)))), '808080', bev=.045, rot=(0, 0, math.atan2(math.sin(a) * .62, math.cos(a))))
    slab(1.45, -.1, .30, 10, 1); slab(1.05, .16, .30, 8, 2); cyl((0, 0, .1), .8, .6, '808080', v=16, bev=.04); finish('FlagStand', (-2, 0, 12))
    cyl((0, 0, .49), .15, .16, BRASS_, v=14, bev=.02); ring((0, 0, .47), .62, .045, BRASS_); [box((math.cos(a) * .62, math.sin(a) * .62, .49), (.16, .10, .05), BRASS_, bev=.015, rot=(0, 0, a)) for a in steps(0, math.tau, 6)[:-1]]; finish('FlagSocket', (1, 0, 12))
    ring((0, 0, .455), .40, .075, 'FFFFFF', True, shade=0); finish('FlagRing', (3, 0, 12))
    # beside the stand: a low square slab with an empty socket, and over it the outline of the flag that belongs there, in light. One mesh for each emblem; vertex alpha 0 takes the colour
    for i, (x, y) in enumerate((x, y) for x in (-.86, 0, .86) for y in (-.46, .46)): box((x, y, .04), (.83, .89, .24 + .02 * noise.noise(Vector((i, 7, 0)))), '808080', bev=.05)
    finish('DropStand', (6, 0, 12))
    for y in (-.80, .80): box((0, y, .165), (2.30, .07, .05), BRASS_, bev=.012)
    for x in (-1.13, 1.13): box((x, 0, .165), (.07, 1.53, .05), BRASS_, bev=.012); [ball((x, y, .19), .075, BRASS_, seg=10) for y in (-.80, .80)]
    cyl((0, 0, .20), .17, .14, IRON_, v=14, bev=.02); ring((0, 0, .27), .15, .035, BRASS_); finish('DropSocket', (9, 0, 12))
    for sx in (-1, 1):
        for x in (.42, .72): [box((sx * x + sx * .09, sy * .15, .17), (.30, .09, .03), 'FFFFFF', True, bev=0, rot=(0, 0, -sx * sy * 2.35), shade=0) for sy in (-1, 1)]      # arrows to the socket, from both sides
    for y in (-.68, .68): box((0, y, .17), (2.06, .06, .03), 'FFFFFF', True, bev=0, shade=0)
    for x in (-1.0, 1.0): box((x, 0, .17), (.06, 1.42, .03), 'FFFFFF', True, bev=0, shade=0)
    finish('DropRing', (12, 0, 12))
    L, H, B, P = 1.75, 1.16, .085, 2.62; top = lambda u, w: (u * (L - .38 * (1 - abs(2 * w - 1)) ** .9), P - H + w * H); white = (.95, .95, .95)
    for s, (outline, holes) in enumerate((TOWER, BULL)):
        U = steps; pole = grid(U(0, 1, 1), U(0, 1, 8), lambda u, w: (-.035 + .07 * u, .24 + w * (P - .10)), .012, white, team)
        rim = [grid(U(0, 1, 16), U(0, B / H, 1), top, .014, white, team), grid(U(0, 1, 16), U(1 - B / H, 1, 1), top, .014, white, team), grid(U(1 - B / (L - .38) , 1, 1), U(0, 1, 10), top, .014, white, team)]
        cloth('DropFlag' + str(s), [pole] + rim + [sheet(outline, .66, .74, P - H / 2, .026, white, team, .15)] + [sheet(q, .66, .74, P - H / 2, .040, k('17140F', 1), one, .15) for q in holes], flat, (s * 3 + 15, 0, 12), True)

RED, BLUE = ('A32A24', '5E1517'), ('2B5FB4', '16305F')
def banners():
    for s, (hue, dark) in enumerate((BLUE, RED)):
        outline, holes = (TOWER, BULL)[s]
        for name, W, L, x in (('Long', 1.5, 4.4, 0), ('Short', 1.5, 3.3, 2.2)):
            rag = lambda u, sd=s * 3 + x: .10 * noise.noise(Vector((u * 11, sd, 0))) + .05 * noise.noise(Vector((u * 31, sd, 4)))
            def shape(u, w, L=L, W=W, rag=rag): low = L - .62 * (1 - abs(2 * u - 1)) + rag(u) * w; return (u - .5) * W * (1 - .05 * math.sin(w * 3)), -w * low
            def fold(x, z, L=L, W=W, sd=s * 1.7 + x):
                t = min(1, -z / L); a = x * 6.2 + sd + t * .9; d = .10 * (.35 + .65 * t); g = -6.2 * d * math.cos(a) * .75; return Vector((0, -d * math.sin(a) - .05, 0)), Vector((-g * -1 * .9, -1, .10)).normalized()
            sway = lambda p, L=L: min(1, max(0, -p.z / L)) ** 1.2 * .62
            def dye(p, _=None, L=L, hue=hue, dark=dark, sd=s * 1.7 + x):
                t = min(1, -p.z / L); a = p.x * 6.2 + sd + t * .9; f = .5 + .5 * math.sin(a); dirt = max(0, noise.noise(Vector((p.x * 1.7, p.z * 1.3, sd))) + t * .8 - .45); q = [m + (n - m) * (.75 * (1 - f)) for m, n in zip(lin(hue), lin(dark))]; g = lin('4A3D2E'); return tuple((m + (n - m) * min(.7, dirt)) * (.72 + .45 * f) for m, n in zip(q, g))
            gold = lambda p, _=None, sd=s * 1.7 + x, L=L: tuple(m * (.62 + .5 * (.5 + .5 * math.sin(p.x * 6.2 + sd - p.z / L * .9))) for m in lin('B98A3E')); bone = lambda p, _=None, sd=s * 1.7 + x, L=L: tuple(m * (.60 + .45 * (.5 + .5 * math.sin(p.x * 6.2 + sd - p.z / L * .9))) for m in lin('D9CDB2'))
            e = .075; us = steps(e, 1 - e, 16); ws = steps(0, .955, 20); parts = [grid(us, ws, shape, 0, dye, sway), grid([0, e], ws, shape, 0, gold, sway), grid([1 - e, 1], ws, shape, 0, gold, sway), grid(steps(0, 1, 18), [.955, 1], shape, 0, gold, sway)]
            cz = -L * .36; parts += [sheet(outline, 1.02, 0, cz, .02, bone, sway, .12)] + [sheet(q, 1.02, 0, cz, .035, lambda p, _=None, d=dark: tuple(m * .7 for m in lin(d)), sway) for q in holes]
            for i in range(2 if name == 'Long' else 1): c = -L * .62 - i * .34; parts.append(sheet([(-.42, .10), (0, -.12), (.42, .10), (.42, .22), (0, 0), (-.42, .22)], 1, 0, c, .02, bone, sway, .14))
            cloth('Banner' + name + str(s), parts, fold, (x + s * 5 - 14, 0, 6), False)
        # pennant on the spire of a turret: one long tail that never rests
        def tail(u, w): return u * 2.9, (w - .5) * .92 * (1 - u) ** .8 + .10 * u
        d = lambda p, _=None, hue=hue: tuple(m * (.8 + .4 * math.sin(p.x * 5) ** 2) for m in lin(hue)); move = lambda p: min(1, max(0, p.x / 2.9)) ** .6
        def wave(x, z): a = x * 3.1; return Vector((0, .14 * x * math.sin(a), .06 * x * math.sin(a * .7))), Vector((.45 * math.cos(a), -1, .1)).normalized()
        cloth('Pennant' + str(s), [grid(steps(0, 1, 16), steps(.12, .88, 4), tail, 0, d, move), grid(steps(0, 1, 16), [0, .12], tail, 0, k('B98A3E', .9), move), grid(steps(0, 1, 16), [.88, 1], tail, 0, k('B98A3E', .9), move)], wave, (s * 4 - 4, 0, 7), False)
        # shield over two crossed halberds
        for q in (-1, 1):
            beam((q * -.95, .06, -1.25), (q * .95, .06, 1.15), .075, WOOD, q + 3, bow=.01); d2 = Vector((q * 1.9, 0, 2.4)).normalized(); c = Vector((q * .95, .02, 1.15)); n = Vector((d2.z, 0, -d2.x)) * q
            me = bpy.data.meshes.new('b'); P = [c + d2 * .55, c + d2 * .12 + n * .08, c + d2 * .10 + n * .42, c - d2 * .16 + n * .36, c - d2 * .10 + n * .06, c - d2 * .10 - n * .10, c + d2 * .02 - n * .30, c + d2 * .10 - n * .08]; m = len(P); me.from_pydata([p + Vector((0, y, 0)) for y in (-.03, .03) for p in P], [], [tuple(range(m)), tuple(range(2 * m - 1, m - 1, -1))] + [(i, m + i, m + (i + 1) % m, (i + 1) % m) for i in range(m)]); o = bpy.data.objects.new('b', me); sc.collection.objects.link(o); bpy.context.view_layer.objects.active = o; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT'); done(o, IRON, smooth=False)
        S = [(0, -.72), (.30, -.42), (.50, .05), (.54, .56), (0, .66), (-.54, .56), (-.50, .05), (-.30, -.42)]
        for scale, y, col_ in ((1.10, -.10, IRON), (1.0, -.17, hue), ):
            me = bpy.data.meshes.new('h'); m = len(S); P = [Vector((x * scale, y, z * scale)) for x, z in S]; me.from_pydata(P + [Vector((x * scale, y + .10, z * scale)) for x, z in S] + [Vector((0, y - .12, .06))], [], [(2 * m, i, (i + 1) % m) for i in range(m)] + [((i + 1) % m, i, m + i, m + (i + 1) % m) for i in range(m)]); o = bpy.data.objects.new('h', me); sc.collection.objects.link(o); bpy.context.view_layer.objects.active = o; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT'); done(o, col_, smooth=False, shade=.3)
        v, f, _, _, _ = sheet(outline, .62, 0, .04, 0, None, None, .2); me = bpy.data.meshes.new('e'); me.from_pydata([Vector((p.x, -.315 + abs(p.x) * .20 + abs(p.z - .06) * .12, p.z)) for p in v], [], [t if (v[t[1]] - v[t[0]]).cross(v[t[2]] - v[t[0]]).y < 0 else t[::-1] for t in f]); o = bpy.data.objects.new('e', me); sc.collection.objects.link(o); done(o, BONE_, smooth=False)
        [cyl((x * .94, -.17, z * .94), .035, .05, 'B98A3E', rot=X90, bev=0, v=6) for x, z in S]; end('Trophy' + str(s), (4 + s * 3, 0, 7), dirt=.3)
    # the rod a banner hangs from, 1.8 wide, on two hooks
    cyl((0, 0, .02), .045, 1.86, WOODD, rot=Y90, v=8, bev=0)
    for q in (-1, 1): ball((q * .95, 0, .02), .075, 'B98A3E', seg=10); ring((q * .55, 0, .06), .07, .018, IRON, rot=X90); bar((q * .55, -.02, .12), (q * .55, .30, .22), .022)
    end('BannerRod', (10, 0, 7)); bar((0, 0, -.6), (0, 0, 2.5), .045, IRON, 8); ball((0, 0, 2.55), .09, 'B98A3E', seg=10); ring((0, 0, 1.55), .06, .02, IRON); ring((0, 0, 2.4), .06, .02, IRON); end('Spire', (12, 0, 7))

# ---------- stone ----------
def arch(name, w, hgt, x, thick=.34, deep=.42):
    """Dressed stones around an opening w wide and hgt high with a round head. Origin: middle of the sill, on the face of the wall."""
    r = w / 2; top = hgt - r; n = max(2, round(top / .52)); q = top / n; y = .06; G = '808080'
    for s in (-1, 1):
        for i in range(n): e = thick * (1.35 if i % 2 else .95); box((s * (r + e / 2), y, q * (i + .5)), (e, deep + R(-.03, .05), q - .03), G, bev=.03)
    m = max(5, round(math.pi * (r + thick / 2) / .42)) | 1
    for i in range(m): a = math.pi * (i + .5) / m; big = 1.35 if i == m // 2 else 1; e = thick * big * R(.95, 1.08); box((math.cos(a) * (r + e / 2), y - (.05 if big > 1 else 0), top + math.sin(a) * (r + e / 2)), (e, deep + (.08 if big > 1 else R(-.03, .04)), math.pi * (r + thick * .62) / m - .03), G, bev=.03, rot=(0, -a, 0))
    box((0, y - .08, -.13), (w + thick * 2.3, deep + .16, .26), G, bev=.05); finish(name, (x, 0, 0))
def bars(name, w, hgt, x, nx, nz, low=0, spikes=False):
    r = w / 2; top = hgt - r
    for i in range(nx): a = (i + 1) / (nx + 1) * 2 - 1; z = top + math.sqrt(max(0, 1 - a * a)) * r; bar((a * r, .30, low - (.10 if spikes else .1)), (a * r, .30, z + .1), .035 if not spikes else .06, IRON, 6); spikes and cyl((a * r, .30, low - .24), .075, .30, IRON, r2=.004, rot=(math.pi, 0, 0), bev=0, v=6)
    for i in range(nz):
        z = low + (hgt - low) * (i + .6) / nz; e = r if z < top else math.sqrt(max(.01, r * r - (z - top) ** 2)); bar((-e - .05, .27, z), (e + .05, .27, z), .03 if not spikes else .055, IRON, 6)
        if spikes: [cyl((((j + 1) / (nx + 1) * 2 - 1) * r, .22, z), .05, .06, RUST, rot=X90, bev=0, v=6) for j in range(nx) if abs((j + 1) / (nx + 1) * 2 - 1) * r < e]
    end(name, (x, 0, 0), stain=RUST)
def stones():
    arch('WinTall', 1.7, 3.4, 0); bars('WinTallBars', 1.7, 3.4, 0, 3, 4); arch('WinPair', .9, 2.6, 3, .26); arch('WinTurret', .7, 2.2, 5, .22); arch('WinSlit', .55, 2.0, 7, .22); arch('WinTower', 1.2, 3.0, 9, .30); arch('WinGate', 3.6, 4.2, 13, .46, .62); bars('Portcullis', 3.6, 4.2, 13, 6, 3, 2.15, True)
    # fireplace of the great hall, 3.1 wide, 3.6 high
    G = '808080'
    for s in (-1, 1): box((s * 1.22, -.24, .14), (.62, .80, .28), G, bev=.04); [box((s * (1.22 + R(-.02, .02)), -.18, .28 + .36 * i + .18), (.48 + .06 * (i % 2), .60, .35), G, bev=.04) for i in range(4)]; box((s * 1.16, -.28, 1.86), (.66, .86, .30), G, bev=.05)
    box((0, -.30, 2.16), (3.10, .92, .34), G, bev=.06); box((0, -.2, .06), (2.2, .9, .16), G, bev=.03)
    for i in range(4): w = 2.7 - i * .34; box((0, -.12 + i * .05, 2.5 + i * .40), (w, .70 - i * .11, .39), G, bev=.05)
    finish('Hearth', (18, 0, 0))
    for i in range(4): a = -.35 + i * .23; tube([(-.62 + i * .1, -.15 + .12 * (i % 2), .20 + .07 * i), (.62 - i * .12, -.10 - .1 * (i % 2), .22 + .09 * i + a * .2)], [.085, .075], ROOT, v=7, amp=.25, seed=i)
    for q in (-.55, .55): bar((q, -.42, .14), (q, -.42, .50), .035); bar((q, -.42, .28), (q, .10, .28), .03); ball((q, -.42, .54), .055, IRON, seg=8)
    for i in range(22): lump((R(-.6, .6), R(-.28, .1), R(.18, .28)), R(.05, .10), 'FF5A18' if i % 3 else '2A1712', .3, 5, True, 1, i, team=i % 3 > 0, shade=.3)
    end('HearthLogs', (18, 0, -2.5))

# ---------- things ----------
def sword(p, d, L=1.25, col=IRON):
    p, d = Vector(p), Vector(d).normalized(); s = d.cross(Vector((0, 1, 0))).normalized(); bar(p, p + d * L * .78, .040, col, 4); bar(p + d * L * .78 - s * .16, p + d * L * .78 + s * .16, .032, RUST, 5); bar(p + d * L * .78, p + d * L * .97, .026, '2A211B', 6); ball(p + d * L, .045, RUST, seg=8)
def barrel(p, r, hgt, rot=(0, 0, 0)):
    from mathutils import Euler
    e = Euler(rot).to_matrix(); p = Vector(p); prof = [.82, .95, 1.0, .95, .82]
    bpy.ops.mesh.primitive_cylinder_add(vertices=14, radius=1, depth=1, end_fill_type='NGON'); o = act(); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.object.mode_set(mode='OBJECT'); bpy.data.objects.remove(o)
    V, F, n = [], [], 14
    for i, q in enumerate(prof): V += [p + e @ Vector((math.cos(a / n * math.tau) * r * q * (1.0 if a % 2 else .975), math.sin(a / n * math.tau) * r * q * (1.0 if a % 2 else .975), (i / 4 - .5) * hgt)) for a in range(n)]
    for i in range(4): F += [(i * n + a, i * n + (a + 1) % n, i * n + n + (a + 1) % n, i * n + n + a) for a in range(n)]
    F += [tuple(range(n - 1, -1, -1)), tuple(4 * n + a for a in range(n))]; me = bpy.data.meshes.new('b'); me.from_pydata(V, [], F); o = bpy.data.objects.new('b', me); sc.collection.objects.link(o); done(o, WOOD, smooth=False, shade=.2)
    for t, q in ((-.40, .87), (-.16, 1.0), (.16, 1.0), (.40, .87)): hoop(p + e @ Vector((0, 0, t * hgt)), r * q, .024, IRON, rot)
def hoop(p, r, w, col, rot):
    bpy.ops.mesh.primitive_torus_add(major_radius=r, minor_radius=w, major_segments=18, minor_segments=5, location=p, rotation=rot); return done(act(), col, shade=.1)
def wheel(p, r, spokes=6, turn=0):
    x, y, z = p; hoop(p, r, .075, WOOD, X90); hoop(p, r + .055, .035, IRON, X90); cyl(p, .15, .22, WOODD, rot=X90, v=10, bev=.02); cyl((x, y - .13, z), .07, .06, IRON, rot=X90, v=8, bev=0)
    for i in range(spokes): a = turn + i / spokes * math.tau; beam((x + math.cos(a) * .12, y, z + math.sin(a) * .12), (x + math.cos(a) * r, y, z + math.sin(a) * r), .075, WOOD, i, bow=0)
def things():
    Z = -8; LV[0] = 1
    for x in (-.95, .95): beam((x, .10, 0), (x * .9, .22, 1.75), .13, WOODD, x, bow=.02); beam((x, -.35, .06), (x, .30, .06), .13, WOODD, x + 2, bow=0)
    beam((-1.05, .0, 1.30), (1.05, .0, 1.32), .10, WOOD, 7, bow=0); beam((-1.05, -.12, .22), (1.05, -.12, .22), .12, WOOD, 8, bow=0)
    sword((-.62, -.14, .28), (.05, 0, 1), 1.35); sword((-.22, -.12, .28), (-.04, 0, 1), 1.22); beam((.18, -.08, .24), (.30, -.02, 2.55), .06, WOODD, 3, bow=0); cyl((.312, -.02, 2.74), .075, .42, IRON, r2=.004, v=4, bev=0); beam((.60, -.08, .24), (.62, -.02, 2.25), .06, WOODD, 5, bow=0)
    for q in (-1, 1): cyl((.62 + q * .16, -.02, 2.05), .20, .06, IRON, rot=X90, v=10, bev=.01)
    end('Rack', (0, 0, Z), stain=RUST)
    barrel((-.55, .15, .55), .46, 1.1); barrel((.48, .25, .55), .44, 1.08); barrel((-.02, -.42, .42), .40, .95, rot=(0, math.pi / 2, .25)); lump((1.12, .05, .26), (.36, .30, .30), '8A7550', .2, 3, sub=2); ring((1.12, .05, .50), .10, .03, '2A211B'); end('Barrels', (4, 0, Z), stain=RUST)
    # winch of the drawbridge: a wheel between two posts, chain wound on the drum
    for x in (-.75, .75): beam((x, 0, -.05), (x, 0, 1.55), .20, WOODD, x, bow=0); beam((x, -.45, .05), (x, .35, .05), .16, WOODD, x + 1, bow=0); beam((x, -.38, .10), (x, -.05, .80), .11, WOOD, x + 5, bow=0)
    cyl((0, 0, 1.12), .17, 1.5, WOOD, rot=Y90, v=12, bev=0); [hoop((-.34 + i * .13, 0, 1.12), .20, .055, IRON, Y90) for i in range(6)]
    for i in range(6): a = i / 6 * math.tau; beam((1.02, 0, 1.12), (1.02, math.cos(a) * .62, 1.12 + math.sin(a) * .62), .07, WOOD, i, bow=0)
    ring((1.02, 0, 1.12), .50, .045, WOODD, rot=Y90); end('Winch', (8, 0, Z), stain=RUST)
    # stakes against horsemen
    beam((-1.35, 0, .50), (1.35, 0, .56), .17, WOODD, 1, bow=.03)
    for i in range(6):
        x = -1.1 + i * .44; s = 1 if i % 2 else -1; a, b = Vector((x - .10, s * .52, .0)), Vector((x + .12 + R(-.05, .05), -s * .58, 1.12 + R(-.08, .10))); beam(a, b, .10, WOOD, i, bow=.01); d = (b - a).normalized(); cyl(b + d * .13, .075, .30, WOOD, r2=.006, v=6, bev=0, rot=d.to_track_quat('Z', 'Y').to_euler()); hoop((x, 0, .54), .11, .022, '2A211B', Y90)
    end('Stakes', (12, 0, Z), stain=RUST)
    # a stone thrower that did not come home: one wheel gone, the arm split
    for y in (-.55, .55): beam((-1.9, y, .72), (1.75, y, .42), .22, WOODD, y, bow=.03); beam((-.55, y, .60), (.05, y, 2.35), .17, WOOD, y + 2, bow=0); beam((.80, y, .52), (.10, y, 2.35), .15, WOOD, y + 3, bow=0)
    for x in (-1.6, 1.3): beam((x, -.75, .62), (x, .75, .62), .15, WOOD, x, bow=0)
    beam((.08, -.75, 2.30), (.08, .75, 2.30), .18, WOODD, 9, bow=0); beam((1.15, 0, .85), (-.95, 0, 3.55), .19, WOOD, 11, bow=.05); [hoop((1.02 - i * .10, 0, 1.02 + i * .128), .135, .03, '2A211B', (0, -.66, 0)) for i in range(5)]
    for i in range(4): d = Vector((-.42 - .1 * i, R(-.12, .12), .50 + .06 * i)).normalized(); tube([(-.93, R(-.06, .06), 3.50), Vector((-.93, 0, 3.50)) + d * R(.35, .7)], [.05, .008], WOOD, v=5)
    wheel((-1.55, -.80, .62), .62); wheel((-1.55, .80, .62), .62, turn=.4); wheel((1.35, .80, .50), .58); box((1.15, 0, .80), (.75, .60, .50), WOODD, bev=.04); ring((1.15, 0, .82), .40, .04, IRON); end('Catapult', (17, 0, Z), stain=RUST)
    ring((0, 0, .06), .62, .075, WOOD, rot=(.22, .06, 0)); ring((0, 0, .06), .675, .035, IRON, rot=(.22, .06, 0)); cyl((0, 0, .08), .15, .20, WOODD, rot=(.22, 0, 0), v=10, bev=.02)
    for i in range(7): a = i / 7 * math.tau; beam((math.cos(a) * .12, math.sin(a) * .12, .07), (math.cos(a) * .6, math.sin(a) * .6, .07 + math.sin(a) * .13), .07, WOOD, i, bow=0)
    end('LostWheel', (21, 0, Z), stain=RUST)
    # left on the field: arrows, a sword with a helmet on it, a split shield
    for i in range(6): x, y = -.7 + i * .27 + R(-.08, .08), R(-.2, .3); d = Vector((-.34 + R(-.12, .12), R(-.1, .1), 1)).normalized(); p = Vector((x, y, -.1)); bar(p, p + d * R(.8, 1.0), .016, WOOD, 5); q = p + d * .92; [box(q + d * -.02 + Vector((math.cos(a) * .035, math.sin(a) * .035, 0)), (.075, .008, .20), 'B7A585', bev=.002, seg=1, rot=(0, d.x, a)) for a in (0, 2.1, 4.2)]
    end('Arrows', (24, 0, Z)); sword((0, 0, -.2), (.10, 0, 1), 1.5); k0 = len(CUR); ball((.14, 0, 1.20), (.21, .20, .23), IRON, seg=14); ring((.14, 0, 1.12), .205, .028, RUST); box((.14, -.20, 1.10), (.05, .03, .22), RUST, bev=.008); cyl((.14, 0, 1.45), .03, .12, IRON, r2=.004, v=6, bev=0); lump((0, 0, 0), (.42, .30, .10), STONE, .3, 3, sub=2); end('Fallen', (27, 0, Z), stain=RUST)

flags(); banners(); stones(); things(); export()

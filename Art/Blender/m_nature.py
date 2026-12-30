# The forest that swallows the mine: gnarled trees with real leaves, undergrowth, relics, chains and small creatures.
# blender -b --factory-startup -t 4 -P m_nature.py -- [preview.png]
# Trees come in a light version for phones, about 3000 triangles each. FULL=1 in the environment builds the dense crowns of version 0135 instead.
# Vertex alpha is how much the wind moves a point (0 = stands still). Shown with the Foliage shader.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
FULL = os.environ.get('FULL') == '1'; R = random.Random(); PV, PF, PC, PN, PU = [], [], [], [], []; SLOT = [0]
def nz(p, f=1, s=0): return noise.noise(Vector(p) * f + Vector((s * 7.3, s * 3.1, s)))
def col(h, k=1): return [x * k for x in lin(h)]
def mixc(a, b, t): t = max(0, min(1, t)); return [x + (y - x) * t for x, y in zip(a, b)]
# Pictures: a leaf card has its place in Leaves.png (0..1). Bark, timber and iron take a layer of the ground tiles; the layer is packed into the
# number, u + 100 * (layer + 1), and the strip of the trim tile the same way into v. No picture at all: 0, 0. Read by Dress.hlsl.
BARK, TRIM, TIMBER, IRON, BONE, ROPE = 7, 9, 0, 1, 2, 3
def pic(layer, u, v, strip=None): return (u + 100 * (layer + 1), v if strip is None else v + 100 * (strip + 1))
def add(v, f, c, n=None, uv=None):
    """v: points, f: faces, c: one rgba per point, n: optional normal per point, uv: per face a list of corners."""
    if n and uv:
        v = [Vector(p) for p in v]; g, w = [], []
        for q, t in zip(f, uv): flip = sum(((v[q[1]] - v[q[0]]).cross(v[q[2]] - v[q[0]]).dot(n[i]) for i in q)) < 0; g.append(tuple(reversed(q)) if flip else q); w.append(list(reversed(t)) if flip else t)
        f, uv = g, w
    elif n: v = [Vector(p) for p in v]; f = [q if sum(((v[q[1]] - v[q[0]]).cross(v[q[2]] - v[q[0]]).dot(n[i]) for i in q)) >= 0 else tuple(reversed(q)) for q in f]      # front sides agree with the painted light
    k = len(PV); PV.extend(Vector(p) for p in v); PF.extend(tuple(i + k for i in q) for q in f); PU.extend(uv or [[(0, 0)] * len(q) for q in f]); PC.extend(c); PN.extend(n if n else [None] * len(v))
def make(name):
    me = bpy.data.meshes.new(name); me.from_pydata(PV, [], PF); me.update(); ul = me.uv_layers.new(name='UV'); w = [t for q in PU for t in q]
    for i in range(len(w)): ul.data[i].uv = w[i]
    a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER')
    for i, l in enumerate(me.loops): a.data[i].color = PC[l.vertex_index]
    for p in me.polygons: p.use_smooth = True
    vn = [tuple(PN[i].normalized()) if PN[i] else tuple(me.vertices[i].normal) for i in range(len(me.vertices))]; me.normals_split_custom_set_from_vertices(vn)
    o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); o.location = (SLOT[0], 0, 0); xs = [v.x for v in PV]; SLOT[0] += max(xs) - min(xs) + .8; PV.clear(); PF.clear(); PC.clear(); PN.clear(); PU.clear(); return o
def curve(p, n):
    """Smooth line through the points."""
    out = []; p = [Vector(q) for q in p]; m = len(p)
    for i in range(m - 1):
        a, b, c, d = p[max(i - 1, 0)], p[i], p[i + 1], p[min(i + 2, m - 1)]
        for k in range(n): t = k / n; out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [p[-1]]
def tube(pts, r, c, sides=7, ridge=.0, sway=lambda p: 0, moss=0, twist=0, seed=0, cap=True):
    """Bark tube. r and c may be functions of 0..1 along it. Ridges get dark grooves; moss grows on the upper side."""
    REC.append(('tube', pts, r, c, sides, ridge, sway, moss, twist, seed, cap))
    n = len(pts); rf = r if callable(r) else (lambda t: r); V, F, C = [], [], []; up = Vector((.31, .52, .8)); base = col(c)
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized(); a = d.cross(up).normalized(); b = d.cross(a); t = i / (n - 1)
        for k in range(sides):
            w = 6.2832 * k / sides + twist * t; g = nz((math.cos(w) * 1.6, math.sin(w) * 1.6, t * 1.6 + seed), 1.7, seed); q = rf(t) * (1 + ridge * g * 1.8); o = a * math.cos(w) + b * math.sin(w); V.append(p + o * q)
            s = .60 + .5 * (o.z * .5 + .5) + g * ridge * 2.6; cc = [x * max(.25, s) for x in base]
            if moss and o.z + nz(p, 1.3, seed) * .8 > 1 - moss: cc = mixc(cc, col('5E7A34', .55 + .5 * R.random()), .85)
            C.append((*cc, sway(p)))
    for i in range(n - 1):
        for k in range(sides): j = (k + 1) % sides; F.append((i * sides + k, i * sides + j, (i + 1) * sides + j, (i + 1) * sides + k))
    ln = [0]
    for i in range(1, n): ln.append(ln[-1] + (pts[i] - pts[i - 1]).length)
    rope = c in ('8A7550',); it = c in ('30353B', '3A4149', '5A3A28'); d = 1.6 if rope else .45; ci = 6.2832 * max(rf(.5), .02) * (1.25 if rope or it else .30); W = lambda i, k: pic(TRIM, ln[i] * (1 if rope else .4), k / sides * (1 if rope else ci), ROPE if rope else IRON) if rope or it else pic(BARK, k / sides * ci + seed * .37 % 1, ln[i] * .30)
    if rope or it: g = .30 if rope else .36; C = [(*[g + (x - g) * .25 for x in q[:3]], q[3]) for q in C]
    else: C = [neutral(q, base) for q in C]
    U = [[W(i, k), W(i, k + 1), W(i + 1, k + 1), W(i + 1, k)] for i in range(n - 1) for k in range(sides)]
    if cap: F.append(tuple(range(sides - 1, -1, -1))); F.append(tuple((n - 1) * sides + k for k in range(sides))); U += [[W(0, 0)] * sides, [W(n - 1, 0)] * sides]
    add(V, F, C, None, U)
def neutral(q, base, k=.66):
    """The bark picture brings its own brown: keep only how light the paint was, and moss as a green cast."""
    l = lambda x: x[0] * .3 + x[1] * .55 + x[2] * .15
    if q[1] > q[0] * 1.02: g = min(1.4, l(q) / .20); return (.36 * g, .66 * g, .18 * g, q[3])
    g = max(.4, min(1.7, l(q) / max(l(base), .001) * .85)); return (k * g, k * g, k * g, q[3])
CELL = [1]                                                                       # which sprig of Leaves.png is used: 0 oak, 1 beech, 2 ivy, 3 thin twig
def sprig(p, d, n, s, c, a, cell, light=None, droop=.18, tip=1.0):
    """One card with a painted sprig. p: middle, d: growth, n: which way it faces, light: normal used for shading."""
    d = d.normalized(); q = d.cross(n).normalized(); n = q.cross(d).normalized(); u0, v0 = (cell % 2) * .5, (cell // 2) * .5; V, C, NN = [], [], []; L = light or n; f = R.random() < .5
    for j, t in enumerate((0, .5, 1)):
        m = p + d * s * (t - .45) - n * s * droop * (t - .3) ** 2 * 1.6; k = .72 + .40 * t * tip
        for x in (-1, 1): V.append(m + q * s * .5 * x - n * s * .06 * (1 if j == 1 else .2) * -1); C.append((*[min(1.5, y * k) for y in c], a + .06 * t)); NN.append((L + q * x * .28 + d * .25 * (t - .4)).normalized())
    w = lambda j, x: (u0 + .5 * (.03 + .94 * ((x if not f else 1 - x))), v0 + .5 * (.02 + .96 * j / 2)); add(V, [(0, 1, 3, 2), (2, 3, 5, 4)], C, None, [[w(0, 0), w(0, 1), w(1, 1), w(1, 0)], [w(1, 0), w(1, 1), w(2, 1), w(2, 0)]]); PN[-6:] = NN
def card(p, out, size, c, a, leaves=3, width=.50):
    """A small spray for undergrowth, seen from the front."""
    out = out.normalized(); d = Vector((R.uniform(-1, 1), R.uniform(-.3, .1), R.uniform(-.9, .6))) if CELL[0] == 2 else out + Vector((R.uniform(-.7, .7), R.uniform(-.3, .3), R.uniform(-.2, .5))); n = (out * .5 + Vector((R.uniform(-.35, .35), -1, .15))).normalized(); sprig(p, d, n, size * 1.9, [x * (1.15 if CELL[0] == 2 else 1.45) for x in c], a, CELL[0], (out + n).normalized())
def blade(p, d, q, o, L, W, drop, c, a, dark=.6):
    """One leaf with a round belly and a fine tip, bent along its length: 8 points, 7 triangles. d: along it, q: across, o: outwards."""
    V, C, NN = [p], [(*[x * dark for x in c], a)], [o + q * .1]
    for t, w, k in ((.26, .80, .86), (.52, 1.0, 1.0), (.78, .62, 1.10)):
        m = p + d * L * t - drop * t * t
        for s in (1, -1): V.append(m + q * W * w * s - o * W * .22); C.append((*[min(1, x * k * (1 if s > 0 else .84)) for x in c], a + .13 * t)); NN.append(o + q * .5 * s + d * .3 * t)
    V.append(p + d * L - drop); C.append((*[min(1, x * 1.2) for x in c], a + .14)); NN.append(o + d * .35); add(V, [(0, 1, 2), (1, 3, 4, 2), (3, 5, 6, 4), (5, 7, 6)], C, NN)
def clump(p, r, pal, n, a, size=.34, core=True, flat=.62):
    """Leaf mass: a dark heart with sprays on its shell, lighter and warmer towards the light (upper left, in front)."""
    REC.append(('clump', p, r, pal, a, size, flat))
    if core:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1); o = act(); V = [Vector((v.co.x * r * .66, v.co.y * r * .5, v.co.z * r * flat * .62)) * (1 + .9 * nz(v.co, 1.7, p.x + p.z)) for v in o.data.vertices]; F = [tuple(q.vertices) for q in o.data.polygons]; bpy.data.objects.remove(o); add([p + v for v in V], F, [(*[x * (.20 + .25 * max(0, v.z / r)) for x in pal[0]], a) for v in V])
    for i in range(n):
        z = 1 - 2 * (i + .5) / n; w = i * 2.39996 + R.uniform(-.3, .3); q = math.sqrt(1 - z * z); o = Vector((math.cos(w) * q, math.sin(w) * q, z)); rr = r * (R.uniform(.62, 1.02) + .5 * nz(o, 1.4, p.x * 3 + p.z)); pos = p + Vector((o.x * rr, o.y * rr * .8, o.z * rr * flat)); lit = max(0, min(1, .46 + o.z * .46 - o.x * .20 - o.y * .10 + R.uniform(-.2, .2)))
        c = mixc(mixc(pal[0], pal[1], lit * 1.7), pal[2], (lit - .55) * 2); card(pos, (o + Vector((0, -.15, .35))), size * R.uniform(.8, 1.2), [x * (.55 + .6 * lit) for x in c], a)
UP = Vector((0, 0, 1))
def bark(P, rad, c, sides, lobes, depth, twist, moss, seed):
    """Split bark: deep twisted grooves with pale ridges, moss along the top."""
    n = len(P); V, F, C = [], [], []; base = col(c); pale = col(c, 2.3); dark = col('1A130F')
    for i, p in enumerate(P):
        t = i / (n - 1); d = (P[min(i + 1, n - 1)] - P[max(i - 1, 0)]).normalized(); a = d.cross(Vector((.31, .52, .8))).normalized(); b = d.cross(a)
        for k in range(sides):
            w = 6.28318 * k / sides; g = math.cos(lobes * w + twist * t * 6 + 1.5 * nz((t * 4, seed, 0), 1)); g2 = nz((math.cos(w) * 2.2, math.sin(w) * 2.2, t * 9 + seed), 1.5, seed); o = a * math.cos(w) + b * math.sin(w); q = p + o * rad(t) * (1 + depth * g + .20 * g2); V.append(q)
            l = .50 + .42 * g + .5 * g2 + .5 * nz((math.cos(w) * 5, math.sin(w) * 5, t * 5 + seed), 1.3, seed); cc = mixc(dark, base, .25 + l) if l < .55 else mixc(base, pale, (l - .55) * 1.1); cc = [x * (.74 + .4 * (o.z * .5 + .5)) for x in cc]; m = o.z * .8 + .55 * nz(q, 1.6, seed)
            C.append((*(mixc(cc, col('6F8F3A', .5 + .55 * R.random()), min(1, (m - 1 + moss) * 5)) if m > 1 - moss else cc), 0))
    F = [(i * sides + k, i * sides + (k + 1) % sides, (i + 1) * sides + (k + 1) % sides, (i + 1) * sides + k) for i in range(n - 1) for k in range(sides)]; add(V, F, C)
def hollow(p, d, r, seed=0, k=11):
    """Broken end of a log: rings, a rotted dark heart, a rim of splinters."""
    d = d.normalized(); a = d.cross(Vector((.31, .52, .8))).normalized(); b = d.cross(a); V, C = [p - d * r * .32], [(*col('1A120C'), 0)]
    for i, (q, dep, c) in enumerate(((.34, -.22, '2A1C12'), (.48, 0, '8A6A42'), (.76, .01, 'B08F5E'), (1, 0, '4A3626'))):
        for j in range(k): w = 6.283 * j / k; g = nz((math.cos(w) * 2, math.sin(w) * 2, seed), 1.4); V.append(p + (a * math.cos(w) + b * math.sin(w)) * r * q * (1 + .14 * g) + d * (dep * r + (.17 * abs(nz((j * 3.7, i, seed), 1)) if q > .7 else 0))); C.append((*col(c, R.uniform(.82, 1.12)), 0))
    add(V, [(0, 1 + j, 1 + (j + 1) % k) for j in range(k)] + [(1 + i * k + j, 1 + (i + 1) * k + j, 1 + (i + 1) * k + (j + 1) % k, 1 + i * k + (j + 1) % k) for i in range(3) for j in range(k)], C, [d] * len(V))
def shelf(p, out, r, k=8):
    """Bracket fungus with a pale growing edge."""
    out = out.normalized(); q = out.cross(UP); V = [p + UP * r * .16, p - UP * r * .22]; C = [(*col('6E4A2C'), 0), (*col('A08C68'), 0)]
    for rr, z, c in ((.62, .15, '6E4A2C'), (1, .02, 'D9C08C')):
        for i in range(k): w = -1.65 + 3.3 * i / (k - 1); V.append(p + (out * math.cos(w) + q * math.sin(w)) * r * rr * (1 + .08 * math.sin(i * 2.7)) + UP * r * z); C.append((*col(c, R.uniform(.88, 1.1)), 0))
    F = [(0, 2 + i, 3 + i) for i in range(k - 1)] + [(2 + i, 2 + k + i, 3 + k + i, 3 + i) for i in range(k - 1)] + [(1, 3 + k + i, 2 + k + i) for i in range(k - 1)]; add(V, F, C, [UP, -UP] + [(v - p).normalized() * .4 + UP for v in V[2:]])
REC = []                                                                         # what the dense tree is made of, so the light one grows on the same skeleton
def thin(pts, n):
    """The same line with n points."""
    m = len(pts) - 1; return [pts[min(int(t), m - 1)].lerp(pts[min(int(t), m - 1) + 1], t - min(int(t), m - 1)) for t in (m * i / (n - 1) for i in range(n))]
def foliage(p, r, pal, budget, a, size=.36, flat=.62, cell=1):
    """A crown of painted sprigs: one big and several small clouds grown together, dark inside, warm and light towards the sun (upper left, in front)."""
    blobs = [(p, r * .86)]; k = 5 if r > .6 else 3
    for i in range(k): w = i * 6.283 / k + R.uniform(-.4, .4); q = r * R.uniform(.55, .82); blobs.append((p + Vector((math.cos(w) * q, math.sin(w) * q * .55, r * flat * R.uniform(-.35, .55))), r * R.uniform(.42, .60)))
    area = sum(b[1] ** 2 for b in blobs); s0 = size * (2.05 if r > .6 else 1.7); n = max(10, budget // 4)
    for shell, share, k0 in ((.40, .16, .30), (.74, .32, .62), (1.0, .52, 1.0)):
        for c, br in blobs:
            m = max(3, int(n * share * br * br / area))
            for i in range(m):
                z = 1 - 2 * (i + .5) / m; w = i * 2.39996 + R.uniform(-.4, .4); q = math.sqrt(1 - z * z); o = Vector((math.cos(w) * q, math.sin(w) * q, z)); e = c + Vector((o.x, o.y * .8, o.z * (flat + .18))) * br * shell * R.uniform(.88, 1.10)
                if shell > .5 and any((e - c2).length < b2 * .62 for c2, b2 in blobs if c2 is not c): continue
                out = ((e - p).normalized() + o).normalized(); l = max(0, min(1, .44 + out.z * .42 - out.x * .24 - out.y * .10 + R.uniform(-.16, .16))) * (.55 + .45 * k0); t = mixc(mixc(pal[0], pal[1], l * 1.8), pal[2], (l - .52) * 2.2); hue = R.uniform(-.10, .10); t = [t[0] * (1 + hue), t[1] * (1 - hue * .3), t[2]]
                face = (o * .55 + Vector((R.uniform(-.45, .45), -.95, R.uniform(-.2, .5)))).normalized(); grow = o + Vector((R.uniform(-.6, .6), 0, R.uniform(-.75, .15))); far = shell > .9 and R.random() < .16; sprig(e, grow, face, s0 * R.uniform(.78, 1.18), [x * (.55 + .95 * l) * (.45 + .75 * k0) * 1.12 for x in t], a, 3 if far else cell, (out * .85 + face * .35).normalized())
def lighten(budget, cell=1):
    """Replaces the dense tree just built with a light one on the same skeleton."""
    rec = list(REC); PV.clear(); PF.clear(); PC.clear(); PN.clear(); PU.clear()
    for k in rec:
        if k[0] != 'tube': continue
        _, pts, r, c, sides, ridge, sw, moss, twist, seed, cap = k; n = len(pts); m, q = (54, 24) if sides > 8 else (16, 11) if n > 9 else (12, 9) if n > 3 else (6, 7 if ridge else 5); tube(thin(curve(pts, 4), m) if n > 3 else thin(pts, m), r, c, q, ridge * .85, sw, moss, twist, seed, sides > 8 or (n == 3 and ridge > 0))
    crowns = [k for k in rec if k[0] == 'clump']
    if crowns:
        area = sum(k[2] ** 1.6 for k in crowns)
        for _, p, r, pal, a, size, flat in crowns: foliage(p, r, pal, int(budget * r ** 1.6 / area), a, size * (.84 + .16 * r), flat, cell)
def tree(name, seed, h, lean, pal, r0, spread, n=46, bark='5A4636', leaf=.27, crowns=7, knots=True, cell=1):
    R.seed(seed); REC.clear(); sw = lambda p: min(.62, (max(0, p.z) / h) ** 1.6 * .58); x = z = 0; pts = [(0, 0, -.35)]; a = lean
    for i in range(6): a += (.62 if i % 2 else -.62) * R.uniform(.5, 1.15) - (a - lean) * .45; x += math.sin(a) * h * .115; z += math.cos(a) * h * .125; pts.append((x, R.uniform(-.12, .12), z))
    P = curve(pts, 4); tube(P, lambda t: r0 * (1.2 - .85 * t) * (1 + .7 * max(0, .22 - t) * 4), bark, 14, .55, sw, .42, 3.4, seed)
    for k in range(6):                                                           # root flare gripping the ground
        w = k * 1.05 + R.uniform(-.3, .3); l = r0 * R.uniform(3.2, 5.4); d = Vector((math.cos(w), math.sin(w) * .7, 0)); tube(curve([Vector((0, 0, r0 * 1.7)), d * r0 * 1.2 + Vector((0, 0, r0 * .7)), d * l * .6 + Vector((R.uniform(-.1, .1), 0, .07)), d * l + Vector((0, 0, -.28))], 3), lambda t: r0 * (.50 - .36 * t), bark, 6, .25, lambda p: 0, .5, 0, seed + k)
    if knots: q = P[9]; tube([q, q + Vector((r0 * 1.1, -r0 * .9, .05)), q + Vector((r0 * 1.7, -r0 * 1.1, .16))], lambda t: r0 * (.42 - .16 * t), bark, 6, .3, sw, 0, 0, 5)
    tips = []
    for k in range(crowns):
        t = .52 + .48 * k / (crowns - 1); q = P[min(len(P) - 1, int(t * (len(P) - 1)))]; s = -1 if k % 2 else 1; w = R.uniform(-.5, .5); l = spread * R.uniform(.65, 1.1) * (1.25 - .62 * t); e = q + Vector((s * l * math.cos(w), math.sin(w) * l * .8, l * R.uniform(.12, .62))) if k < crowns - 1 else q + Vector((.1, 0, h * .12)); m = (q + e) / 2 + Vector((R.uniform(-.16, .16), R.uniform(-.1, .1), -l * .16 + R.uniform(-.05, .12)))
        C = curve([q, m, e], 4); tube(C, lambda u: r0 * (.42 - .30 * u) * (1.25 - .5 * t), bark, 6, .25, sw, .35, 0, k); tips.append(e)
        for j in range(2): f = C[5] + Vector((R.uniform(-.5, .5), R.uniform(-.4, .4), R.uniform(.15, .55))) * l * .7; tube([C[5], (C[5] + f) / 2 + Vector((0, 0, -.05)), f], lambda u: r0 * (.17 - .12 * u), bark, 4, 0, sw, 0, 0, j, False)
    if pal:
        for k, e in enumerate(tips): clump(e + Vector((0, 0, .1)), spread * R.uniform(.40, .74), pal, int(n * R.uniform(.8, 1.2)), sw(e), leaf, True, R.uniform(.5, .85))
    lighten(3600, cell)
    return make(name)
GREEN = [col('2E4420'), col('6F8F3A'), col('B7B552')]; AMBER = [col('6B3A16'), col('C2752A'), col('E3A640')]; CRIM = [col('4A2014'), col('984322'), col('CC7A34')]; OLIVE = [col('26381F'), col('56752F'), col('A39A3E')]

def nature():
    tree('TreeA', 3, 4.6, .16, GREEN, .30, 1.75, 135); tree('TreeB', 11, 3.9, -.30, AMBER, .25, 1.6, 125, cell=0); tree('TreeC', 23, 5.4, -.08, CRIM, .28, 1.65, 118, crowns=8, cell=0); tree('TreeD', 31, 3.1, .45, OLIVE, .23, 1.45, 118, crowns=6); tree('TreeDead', 41, 4.0, .34, None, .24, 1.5, bark='4E443C')
    # undergrowth
    R.seed(5)
    for k in range(8):                                                           # fern: arching fronds on real stalks, paired leaflets that shorten towards the tip
        w = k * .785 + R.uniform(-.2, .2); l = R.uniform(.60, .95); d = Vector((math.cos(w), math.sin(w) * .8, 0)); q = d.cross(UP).normalized(); C = curve([Vector((0, 0, -.03)), d * l * .25 + UP * l * .42, d * l * .68 + UP * l * .54, d * l * 1.08 + UP * l * .26], 4); g = mixc(col('3B5A24'), col('8FAA48'), R.random()); m = len(C) - 1; nn = (UP * .9 + Vector((0, -.4, 0)) + d * .25).normalized()
        for i in range(m): u, v = .014 * (1 - i / m) + .003, .014 * (1 - (i + 1) / m) + .003; add([C[i] - q * u, C[i] + q * u, C[i + 1] + q * v, C[i + 1] - q * v], [(0, 1, 2, 3)], [(*col('5A5A2A'), .4 * i / m)] * 4, [nn] * 4)
        for j in range(14):
            t = (j + 1.8) / 16; f = t * m; i = min(m - 1, int(f)); p = C[i].lerp(C[i + 1], f - i); dr = (C[i + 1] - C[i]).normalized(); r = l * .31 * math.sin(math.pi * min(1, .16 + t * .84)) ** .8 + .02; c = [x * (.72 + .55 * t) for x in g]
            for sd in (-1, 1): e = (q * sd + dr * .55 - UP * .15).normalized(); blade(p, e, dr, nn, r, r * .16, UP * r * .22, c, .05 + .42 * t, .55)
    make('Fern')
    for k in range(6): foliage(Vector((R.uniform(-.55, .55), R.uniform(-.1, .3), .26 + .22 * R.random())), R.uniform(.30, .44), OLIVE if k % 2 else GREEN, 150, .16, .20, .85)
    make('Shrub')
    for k in range(8):                                                           # bramble canes with thorns and a few red leaves
        w = R.uniform(0, 6.28); l = R.uniform(.7, 1.5); d = Vector((math.cos(w), math.sin(w) * .5, 0)); C = curve([Vector((R.uniform(-.2, .2), 0, -.05)), d * l * .3 + Vector((0, 0, l * .55)), d * l * .75 + Vector((0, 0, l * .5)), d * l + Vector((0, 0, .02))], 4); tube(C, lambda t: .026 - .015 * t, '4A2E2A', 4, 0, lambda p: min(.3, p.z * .3), 0, 0, k, False)
        for i in range(2, len(C) - 1):
            o = Vector((R.uniform(-1, 1), R.uniform(-1, .3), R.uniform(-.2, 1))).normalized(); add([C[i] + d * .02, C[i] - d * .02, C[i] + o * .075], [(0, 1, 2)], [(*col('6E4A3A'), .1)] * 3)
            if R.random() < .75: card(C[i], o + Vector((0, 0, .5)), .17, mixc(col('4F6A2C'), col('9A3A24'), R.random() ** 2), .28, 3, .6)
    make('Bramble')
    for k in range(9):                                                           # small bone-white star flowers (blue belongs to the team)
        x, y, h = R.uniform(-.45, .45), R.uniform(-.25, .25), R.uniform(.2, .42); top = Vector((x + R.uniform(-.06, .06), y - .03, h)); tube([Vector((x, y, -.03)), top], .009, '4F6A2C', 3, 0, lambda p: p.z * .7, 0, 0, 0, False); n = Vector((R.uniform(-.3, .3), -.8, .75)).normalized(); a = n.cross(Vector((1, 0, 0))).normalized(); b = n.cross(a); r = R.uniform(.045, .07)
        for j in range(5): w = j * 1.2566; d = a * math.cos(w) + b * math.sin(w); q = a * -math.sin(w) + b * math.cos(w); add([top, top + d * r * .7 + q * r * .42, top + d * r * 1.35 + n * .012, top + d * r * .7 - q * r * .42], [(0, 1, 2, 3)], [(*col('B79A5E'), h * .7)] + [(*col('EADFC8', R.uniform(.85, 1.05)), h * .72)] * 3, [n] * 4)
        add([top + a * .02 + n * .014, top + b * .02 + n * .014, top - a * .02 + n * .014, top - b * .02 + n * .014], [(0, 1, 2, 3)], [(*col('E3A640'), h * .7)] * 4, [n] * 4)
    make('Flowers')
    for x, y, h, r in ((0, 0, .36, .17), (.24, -.05, .22, .11), (-.2, .05, .17, .10), (.1, -.16, .12, .07)):      # pale toadstools, thin and crooked
        l = Vector((R.uniform(-.06, .06), 0, h)); tube([Vector((x, y, -.03)), Vector((x + l.x * .3, y, h * .5)), Vector((x, y, 0)) + l], lambda t: r * (.24 - .06 * t), 'B8A98C', 6, .1); c = Vector((x, y, 0)) + l; rings = [(1.0, -.10), (.86, .12), (.5, .34), (.12, .44)]; V = [c + Vector((math.cos(k * .698) * q * r * (1 + .1 * nz((k, q, x), 1)), math.sin(k * .698) * q * r, z * r)) for q, z in rings for k in range(9)]; V.append(c + Vector((0, 0, r * .46))); V.append(c + Vector((0, 0, -r * .02))); F = [(i * 9 + k, i * 9 + (k + 1) % 9, i * 9 + 9 + (k + 1) % 9, i * 9 + 9 + k) for i in range(3) for k in range(9)] + [(27 + k, 27 + (k + 1) % 9, 36) for k in range(9)] + [((k + 1) % 9, k, 37) for k in range(9)]; add(V, F, [(*col(('7A3A24', '9C5530', 'B4713E', 'C08650')[i // 9] if i < 36 else ('C08650' if i == 36 else 'CDBE9E'), R.uniform(.85, 1.1)), 0) for i in range(38)])
    make('Toadstool')
    def cut(p, d, r, c1='A88A5C', c2='6E5234'):                                  # sawn or broken wood face with rings
        d = d.normalized(); a = d.cross(Vector((.2, .9, .3))).normalized(); b = d.cross(a); V = [p]; C = [(*col(c2), 0)]; F = []
        for i, q in enumerate((.35, .7, 1)):
            for k in range(10): w = k * .6283; V.append(p + (a * math.cos(w) + b * math.sin(w)) * r * q * (1 + .12 * nz((k, i, 1), .9)) + d * R.uniform(-.015, .035)); C.append((*col(c1 if i % 2 else c2, R.uniform(.8, 1.1)), 0))
        F = [(0, 1 + k, 1 + (k + 1) % 10) for k in range(10)] + [(1 + i * 10 + k, 11 + i * 10 + k, 11 + i * 10 + (k + 1) % 10, 1 + i * 10 + (k + 1) % 10) for i in range(2) for k in range(10)]; add(V, F, C, [d] * len(V))
    tube([Vector((0, 0, -.2)), Vector((0, 0, .18)), Vector((.03, 0, .52))], lambda t: .46 - .12 * t, '5A4636', 12, .3, lambda p: 0, .5, .5, 9); cut(Vector((.03, 0, .53)), Vector((-.12, -.32, 1)), .33)
    for k in range(6): w = k * 1.05 + .3; d = Vector((math.cos(w), math.sin(w) * .7, 0)); tube(curve([d * .28 + Vector((0, 0, .28)), d * .62 + Vector((0, 0, .08)), d * R.uniform(.9, 1.2) + Vector((0, 0, -.2))], 3), lambda t: .15 - .10 * t, '5A4636', 6, .25, lambda p: 0, .5, 0, k)
    make('Stump')
    # dead log: split bark, both ends rotted hollow, bracket fungi, moss on its back
    L = curve([(-1.5, .1, .27), (-.5, 0, .33), (.6, .05, .30), (1.45, 0, .36)], 4); bark(L, lambda t: .35 - .08 * t, '5A4636', 15, 7, .08, .35, .62, 14); hollow(L[0], Vector((-1, -.35, .1)), .345, 3); hollow(L[-1], Vector((1, -.3, .1)), .27, 7)
    q = L[5]; B = curve([q + Vector((0, -.1, .2)), q + Vector((.12, -.16, .46)), q + Vector((.36, -.2, .68))], 2); tube(B, lambda t: .095 - .055 * t, '5A4636', 6, .2)
    for x, z, r in ((-.92, -.02, .15), (-.76, .10, .12), (-.70, -.11, .09), (.62, .02, .13), (.80, .11, .09)): shelf(Vector((x, -.27, .31 + z)), Vector((.1, -1, 0)), r)
    for k in range(7): card(Vector((-1.2 + k * .38 + R.uniform(-.1, .1), -.10, .62)), Vector((0, -.35, 1)), .17, mixc(col('3F6326'), col('86A045'), R.random()), .1, 3)
    make('Log')
    for k in range(5):                                                           # great roots that grip a slope or an edge and dive in again
        x0 = R.uniform(-1.4, -.6); y = -.1 + k * .16; tube(curve([(x0, y, -.3), (x0 + .5, y, .16 + R.uniform(0, .16)), (R.uniform(-.1, .3), y + R.uniform(-.1, .1), .10 + R.uniform(0, .3)), (R.uniform(.7, 1.0), y, .12), (R.uniform(1.2, 1.8), y, -.35)], 4), lambda t: (.13 + .05 * (k % 2)) * (1 - .55 * abs(t - .3)), '4E3B2C', 7, .3, lambda p: 0, .45, 1, k + 60)
    make('RootKnot')
    for k in range(9):                                                           # roots hanging under a crag
        x = -1 + k * .26 + R.uniform(-.1, .1); l = R.uniform(.7, 2.3); y = R.uniform(-.2, .3); tube(curve([(x, y, .3), (x + R.uniform(-.15, .15), y, -l * .3), (x + R.uniform(-.3, .3), y, -l * .7), (x + R.uniform(-.4, .4), y, -l)], 3), lambda t: R.uniform(.05, .10) * (1.05 - t), '46352A', 5, .25, lambda p: max(0, min(.4, -p.z * .18)), 0, 0, k, False)
    make('RootBeard')
    # ivy that hangs over masonry: one plant. A runner grips the edge, every strand grows out of it, side shoots tie neighbours together, leaves overlap like tiles
    CELL[0] = 2; RED = col('8A4A28'); IV = [col('2B4520'), col('55752F'), col('93A848')]; run = curve([(-.86, .02, .02), (-.45, -.05, .10), (0, -.04, .05), (.42, -.06, .11), (.84, .02, .03)], 3); blow = lambda p: max(0, min(.4, -p.z * .17)); tube(run, lambda t: .034 - .012 * abs(t - .5), '3A3020', 4, .2, lambda p: 0, cap=False)
    def leafy(q, z, k, s): t = max(0, min(1, .62 + z * .30 + R.uniform(-.28, .28))); c = mixc(mixc(IV[0], IV[1], t * 1.8), IV[2], (t - .55) * 2) if R.random() > .035 else RED; card(q + Vector((0, -.03, 0)), Vector((R.uniform(-.35, .35), -1, .30)), s * (1 if c is not RED else .8), c, blow(q), k, .72)
    for i in range(17): t = i / 16 * (len(run) - 1); q = run[min(int(t), len(run) - 2)].lerp(run[min(int(t), len(run) - 2) + 1], t - min(int(t), len(run) - 2)); leafy(q + Vector((R.uniform(-.04, .04), 0, R.uniform(-.07, .06))), .5, 3, .23)
    hang = []
    for i, l in enumerate((.55, 1.15, 1.75, .95, 1.45, 1.95, 1.0, .6)):
        x = -.72 + i * .205; q = min(run, key=lambda v: abs(v.x - x)); C = curve([q, (x + R.uniform(-.05, .05), -.05, -l * .35), (x + R.uniform(-.12, .12), -.03, -l * .7), (x + R.uniform(-.16, .16), 0, -l)], 3); hang.append(C); tube(C, lambda t: .016 - .009 * t, '3A3020', 3, 0, blow, 0, 0, 0, False); m = int(l / .15)
        for j in range(1, m + 1): t = j / m * (len(C) - 1); v = C[min(int(t), len(C) - 2)].lerp(C[min(int(t), len(C) - 2) + 1], t - min(int(t), len(C) - 2)); leafy(v + Vector((R.uniform(-.07, .07) * (1 - .6 * j / m), 0, 0)), -j / m, 3 if j < m * .6 else 2, .25 - .09 * j / m)
    for A, B, i, j in ((0, 1, 4, 6), (1, 2, 3, 5), (2, 3, 6, 4), (3, 4, 4, 5), (4, 5, 6, 5), (5, 6, 3, 5), (6, 7, 4, 6)): a, b = hang[A][i], hang[B][j]; C = [a, (a + b) / 2 + Vector((0, -.03, -.09)), b]; tube(C, .010, '3A3020', 3, 0, blow, 0, 0, 0, False); leafy(C[1], C[1].z * .5, 3, .20)
    make('Ivy'); CELL[0] = 1
    relics(); creatures()

def iron(v): return [(*col(R.choice(('2A2F35', '343A41', '5A3524')), R.uniform(.8, 1.15)), 0) for _ in v]
def bar(a, b, w, c='6B4A2E', d=None, wear=.2, sway=lambda p: 0):
    """A hewn beam or iron bar from a to b with chamfered, slightly crooked edges."""
    a, b = Vector(a), Vector(b); d = d or w; t = (b - a).normalized(); u = t.cross(Vector((0, 1, 0))); u = u.normalized() if u.length > .1 else Vector((1, 0, 0)); s = t.cross(u); V, C = [], []; n = 4
    for i in range(n + 1):
        p = a.lerp(b, i / n)
        for k, (x, y) in enumerate(((-1, -.7), (-.7, -1), (.7, -1), (1, -.7), (1, .7), (.7, 1), (-.7, 1), (-1, .7))): q = p + (u * x * w + s * y * d) * .5 * (1 + wear * nz(p * 2 + Vector((x, y, 0)), 1.7)); V.append(q); C.append((*col(c, R.uniform(.72, 1.1) * (1.15 if k % 2 else .9)), sway(q)))
    F = [(i * 8 + k, i * 8 + (k + 1) % 8, i * 8 + 8 + (k + 1) % 8, i * 8 + 8 + k) for i in range(n) for k in range(8)] + [tuple(range(7, -1, -1)), tuple(n * 8 + k for k in range(8))]; F = [tuple(reversed(f)) for f in F] if (u.cross(s)).dot(t) < 0 else F; nn = []
    for i, q in enumerate(V): k = i % 8; x, y = ((-1, -.4), (-.4, -1), (.4, -1), (1, -.4), (1, .4), (.4, 1), (-.4, 1), (-1, .4))[k]; nn.append(u * x + s * y)
    ir = c in ('30353B', '3A4149', '3A332C') and c != '3A332C'; L = (b - a).length; pr = [0]
    for k in range(8): e = lambda j: Vector(((-1, -.7, .7, 1, 1, .7, -.7, -1)[j % 8] * w, (-.7, -1, -1, -.7, .7, 1, 1, .7)[j % 8] * d)) * .5; pr.append(pr[-1] + (e(k + 1) - e(k)).length)
    o1, o2 = R.random() * 3, R.random(); W = lambda i, k: pic(TRIM, i / n * L * .36 + o1, pr[k] * 1.5 + o2, IRON if ir else TIMBER); back = F and F[0][0] > F[0][-1]; UV = []
    for f in F:
        if len(f) == 8: UV.append([pic(TRIM, V[i].x * .3, .5 + V[i].z * .3, IRON if ir else TIMBER) for i in f]); continue
        ks = [i % 8 for i in f]; UV.append([W(i // 8, 8 if (i % 8 == 0 and 7 in ks) else i % 8) for i in f])
    g = .46 if ir else .52; l0 = sum(col(c)) / 3; C = [(*[g * m * (y / max(l0, .001)) ** .8 * (.62 + .38 * (sum(q[:3]) / 3 / max(y, .001)) ** 0) for y in [sum(q[:3]) / 3] for m in ((1, 1, 1) if ir else (1.10, .98, .84))], q[3]) for q in C]
    add(V, F, C, nn, UV)
def wheel(p, r, c='3A332C', rim='30353B', spokes=6, tilt=0):
    p = Vector(p); ax = Vector((math.sin(tilt), -math.cos(tilt), 0)); a = Vector((0, 0, 1)); b = ax.cross(a); pts = [p + (a * math.cos(k * 6.2832 / 14) + b * math.sin(k * 6.2832 / 14)) * r for k in range(15)]; tube(pts, .05, rim, 5, .1, cap=False)
    for k in range(spokes): w = k * 6.2832 / spokes + .3; bar(p, p + (a * math.cos(w) + b * math.sin(w)) * r, .055, c)
    tube([p - ax * -.09, p - ax * .09], .09, rim, 7, 0)

def relics():
    R.seed(77)
    # mine cart, tipped over, one wheel lost, the forest already inside
    for i in range(5): z = .30 + i * .17; s = .58 + i * .055; bar((-s, -.44, z), (s, -.44, z + .02), .15, ('6B4A2E', '5F4530', '735B44')[i % 3], .07); bar((-s, .44, z), (s, .44, z), .15, '4A3524', .07)
    for sx in (-1, 1):
        for i in range(5): z = .30 + i * .17; s = (.58 + i * .055) * sx; bar((s, -.44, z), (s, .44, z), .15, '5F4530', .07)
        for sy in (-.49, .49): bar((sx * .56, sy, .22), (sx * .84, sy, 1.10), .09, '30353B', .05)
    bar((-.9, -.5, 1.10), (.9, -.5, 1.13), .09, '3A4149', .10); bar((-.7, 0, .22), (.7, 0, .22), .12, '30353B'); wheel((-.45, -.5, .20), .25); wheel((.52, -.62, .12), .25, tilt=.5); foliage(Vector((.1, 0, 1.08)), .5, OLIVE, 200, .1, .24, .5)
    for k in range(3): card(Vector((-.5 + k * .4, -.5, 1.1)), Vector((0, -1, .2)), .3, col('6F8F3A'), .1, 4)
    make('Cart')
    # crane arm of the old head frame, leaning, with a cut rope
    bar((-.5, 0, -.5), (.9, 0, 4.6), .24, '6B4A2E'); bar((.75, .1, -.5), (.35, .1, 2.9), .20, '5F4530'); bar((.86, 0, 4.42), (2.7, 0, 3.75), .18, '735B44'); bar((.42, .02, 3.0), (1.9, .02, 4.02), .13, '5F4530'); bar((-.1, -.1, 1.1), (.62, -.1, 1.35), .13, '735B44')
    for p in ((.80, 0, 4.4), (.38, 0, 2.86), (.0, 0, 1.2)): bar(Vector(p) + Vector((-.17, -.02, -.1)), Vector(p) + Vector((.17, -.02, .1)), .30, '30353B', .30)
    wheel((2.55, -.08, 3.72), .20, spokes=4); tube(curve([(2.72, -.08, 3.7), (2.76, -.08, 2.8), (2.70, -.08, 1.9), (2.78, -.08, 1.35)], 4), lambda t: .03 + .02 * (t > .95), '8A7550', 5, .2, lambda p: max(0, (3.6 - p.z) * .26)); tube(curve([(-.42, -.14, .0), (.0, -.18, 1.2), (.38, -.16, 2.2)], 4), .018, '3A3020', 3)
    for k in range(12): t = k / 12; card(Vector((-.4 + t * 1.0, -.16, t * 2.6)), Vector((R.uniform(-.5, .5), -1, .3)), .24, mixc(col('2F4A22'), col('7F9A40'), R.random()), .08, 3, .7)
    make('Crane')
    # torn banner: heavy cloth, rust red, frayed below, two holes
    bar((-.62, 0, .02), (.62, 0, .05), .07, '5F4530'); W, H = 9, 16; V, F, C, NN = [], [], [], []
    for j in range(H):
        for i in range(W): u, t = i / (W - 1), j / (H - 1); f = math.sin(u * 9 + t * 1.5) * .05 * (.4 + t); low = 2.1 + .35 * nz((u * 5, 1, 0), 1.3) - .45 * abs(u - .5); V.append(Vector(((u - .5) * (1.06 - .16 * t) + .03 * math.sin(t * 5), f - .02, -t * low))); k = .62 + .5 * (math.cos(u * 9 + t * 1.5) * .5 + .5) - .25 * t; c = mixc(col('8E2F25', k), col('4A3A2A', k), .6 * max(0, nz((u * 3, t * 4, 2), 1.4) + t * .4)); c = mixc(c, col('C79A4B', k), .8 if abs(u - .5) > .40 and t < .9 else 0); C.append((*c, t * .75)); NN.append(Vector((-math.cos(u * 9 + t * 1.5) * .45, -1, .15)))
    for j in range(H - 1):
        for i in range(W - 1):
            if (i in (2, 3) and j in (7, 8)) or (i == 6 and j in (11, 12, 13)) or (j > 11 and R.random() < .10 * (j - 11)): continue
            F.append((j * W + i, j * W + i + 1, j * W + W + i + 1, j * W + W + i))
    add(V, F, C, NN); make('Banner')
    # chain: 4 units, links turned a quarter against each other
    for k in range(13):
        c = Vector((0, 0, -.16 - k * .31)); e = Vector((1, 0, 0)) if k % 2 else Vector((0, 1, 0)); tube([c + e * math.cos(w * .6283) * .115 + Vector((0, 0, math.sin(w * .6283) * .21)) for w in range(11)], .036, ('3A4149', '30353B', '5A3A28')[k % 3], 5, .15, cap=False)
    make('Chain')
    # post and rope rail of the hanging bridges, 2.4 units long
    bar((0, 0, -.3), (.05, 0, 1.0), .15, '6B4A2E'); bar((-.04, -.02, .80), (.14, -.02, .82), .20, '8A7550', .2)
    for z0, sag, w in ((.84, .22, .034), (.44, .16, .026)): tube([Vector((t / 8 * 2.4 + .04, 0, z0 - sag * 4 * t / 8 * (1 - t / 8))) for t in range(9)], w, '8A7550', 5, .2, lambda p: .32 * (1 - abs(p.x - 1.2) / 1.2))
    make('Rail')
    # shaft of a viaduct pier, 10 units, in blocks that have shifted; drawn with the masonry of the ground
    R.seed(8); z = 0; V0 = []
    while z < 10:
        h = R.uniform(.45, .8); hw = 1.05 + R.uniform(-.09, .09); hd = .7 + R.uniform(-.05, .05); ox = R.uniform(-.05, .05); b = .07; V = []
        for zz, q in ((z, b), (z + b, 0), (z + h - b, 0), (z + h, b)): V += [Vector((ox + sx * (hw - q - (b if a else 0)), sy * (hd - q - (0 if a else b)), zz)) for sx, sy, a in ((-1, -1, 0), (-1, -1, 1), (1, -1, 1), (1, -1, 0), (1, 1, 0), (1, 1, 1), (-1, 1, 1), (-1, 1, 0))]
        F = [(i * 8 + k, i * 8 + (k + 1) % 8, i * 8 + 8 + (k + 1) % 8, i * 8 + 8 + k) for i in range(3) for k in range(8)] + [tuple(range(7, -1, -1)), tuple(24 + k for k in range(8))]; add(V, F, [(.5, .5, .5, 0)] * 32); z += h
    make('Pier')

def creatures():
    R.seed(3)
    dark, org, gold = '1E1410', 'C9762A', 'E9B050'                                # butterfly: two pairs of wings, dark border with pale dots, body and feelers. Lies flat; the shader beats |x|
    for s in (-1, 1):
        for ring, root in (([(.012, .055), (.085, .150), (.165, .178), (.205, .150), (.190, .085), (.150, .030), (.075, .004)], (.012, .030)), ([(.012, .005), (.085, .000), (.150, -.018), (.165, -.070), (.128, -.128), (.085, -.150), (.050, -.110)], (.012, -.008))):
            fore = ring[0][1] > .03; m = len(ring); cx = sum(q[0] for q in ring) / m; cy = sum(q[1] for q in ring) / m; z = .004 * fore; inn = [Vector((s * (cx + (x - cx) * .78), cy + (y - cy) * .78, z + .001)) for x, y in ring]; out = [Vector((s * x, y, z)) for x, y in ring]
            add(inn + out + [Vector((s * cx, cy, z + .002))], [(2 * m, i, (i + 1) % m) for i in range(m)] + [(i, m + i, m + (i + 1) % m, (i + 1) % m) for i in range(m)], [(*col(gold if i in (2, 3) else org, 1.05 if i % 2 else .8), 1) for i in range(m)] + [(*col(dark), 1)] * m + [(*col(gold if fore else org), 1)], [UP] * (2 * m + 1))
            for i in range(2, 5): e = inn[i].lerp(out[i], .55) + UP * .006; g = .008; add([e + Vector((g, 0, 0)), e + Vector((0, g, 0)), e - Vector((g, 0, 0)), e - Vector((0, g, 0))], [(0, 1, 2, 3)], [(*col('F1E2BC'), 1)] * 4, [UP] * 4)
        add([Vector((s * .004, .078, .008)), Vector((s * .010, .078, .008)), Vector((s * .035, .155, .03))], [(0, 1, 2)], [(*col(dark), 1)] * 3, [UP] * 3)
    tube([Vector((0, y, .008)) for y in (.088, .05, .0, -.06, -.12)], lambda t: .015 * math.sin(math.pi * min(1, .15 + t * .8)) + .002, dark, 5, 0, lambda p: 1, cap=False); make('Butterfly')
    def body(z=0): tube(curve([(0, -.17, z + .02), (0, -.10, z + .05), (0, .02, z + .02), (0, .14, z - .01), (0, .26, z)], 2), lambda t: .015 + .075 * max(0, math.sin(math.pi * min(1, t * 1.12 + .06))) ** .8 * (1 - .35 * t), '3A3F48', 7); add([(-.015, -.17, z + .03), (.015, -.17, z + .03), (0, -.17, z + .005), (0, -.235, z + .012)], [(0, 1, 3), (1, 2, 3), (2, 0, 3)], [(*col('C79A4B'), 0)] * 4)
    body()
    for s in (-1, 1): n = Vector((0, 0, 1)); add([(s * .03, -.08, .03), (s * .20, -.10, .03), (s * .40, .03, .03), (s * .20, .09, .03), (s * .03, .10, .03)], [(0, 1, 3, 4), (1, 2, 3)], [(*col('4A505C'), 0), (*col('5E6674'), 0), (*col('23262C'), 0), (*col('2E3239'), 0), (*col('3A3F48'), 0)], [n] * 5)
    make('Bird')
    # the same bird sitting, seen from the side
    k = len(PV); body(.12); PV[k:] = [Vector((-p.y, p.x, p.z + p.y * -.35)) for p in PV[k:]]; tube([Vector((.0, .02, 0)), Vector((0, .02, .1))], .007, 'C79A4B', 3); tube([Vector((.03, -.02, 0)), Vector((.03, -.02, .1))], .007, 'C79A4B', 3); make('BirdSit')

nature(); export()

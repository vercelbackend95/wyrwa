# blender -b --factory-startup -t 4 -P m_hero.py -- [preview.png]
# Sculpts the devil and his bazooka out of distance fields: soft unions, chisel cuts and chamfers become a dense mesh,
# which is then thinned out while keeping exact normals. Colour, wear and dirt are painted into the vertices.
# Colours are stored sRGB encoded (so black fur does not band). Second UV: 2 + roughness, metal (2 + x = glow x). First UV: outline width, fur.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
import numpy as np, openvdb
HI = os.environ.get('HI') == '1'                                   # the portrait uses a far denser version of the same sculpt
F = np.float32
def A(*v): return np.array(v, F)
def rgb(h): return A(*[int(h[i:i+2], 16) / 255 for i in (0, 2, 4)])
def rotm(r):
    a, b, c = r; ca, sa, cb, sb, cc, s3 = math.cos(a), math.sin(a), math.cos(b), math.sin(b), math.cos(c), math.sin(c)
    return (np.array([[cc, -s3, 0], [s3, cc, 0], [0, 0, 1]]) @ np.array([[cb, 0, sb], [0, 1, 0], [-sb, 0, cb]]) @ np.array([[1, 0, 0], [0, ca, -sa], [0, sa, ca]])).astype(F)
def ln(v): return np.sqrt((v * v).sum(-1) + 1e-12)
def unit(v): return v / ln(v)[..., None]
def mix(a, b, t): return a + (b - a) * t
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

# ---- noise
def hsh(i, s):
    n = (i[..., 0] * 374761393 + i[..., 1] * 668265263 + i[..., 2] * 2147483647 + s * 1274126177) & 0xffffffff; n = ((n ^ (n >> 13)) * 1274126177) & 0xffffffff; return ((n ^ (n >> 16)) & 0xffff).astype(F) / 65535
def vn(P, f, s=0):
    q = P * f; i = np.floor(q).astype(np.int64); t = (q - i).astype(F); t = t * t * (3 - 2 * t); r = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1): r = r + hsh(i + np.array((dx, dy, dz)), s) * (t[..., 0] if dx else 1 - t[..., 0]) * (t[..., 1] if dy else 1 - t[..., 1]) * (t[..., 2] if dz else 1 - t[..., 2])
    return r
def fbm(P, f, s=0): return vn(P, f, s) * .55 + vn(P, f * 2.1, s + 1) * .3 + vn(P, f * 4.3, s + 2) * .15

# ---- distance fields
def smin(a, b, k):
    if k <= 0: return np.minimum(a, b)
    h = np.maximum(k - np.abs(a - b), 0) / k; return np.minimum(a, b) - h * h * k * .25
def smax(a, b, k): return -smin(-a, -b, k)
def merge(op, f, k):
    def g(P):
        r = f[0](P)
        for x in f[1:]: r = op(r, x(P), k)
        return r
    return g
def U(*f, k=0): return merge(smin, f, k)
def And(*f, k=0): return merge(smax, f, k)
def Neg(f): return lambda P: -f(P)
def Cut(a, *b, k=0): return And(a, *[Neg(x) for x in b], k=k)
def Grow(f, d): return lambda P: f(P) - d
def Disp(f, fr, am, s=0): return lambda P: f(P) - (fbm(P, fr, s) - .5) * am
def Line(f, q, w, dep): return lambda P: f(P) + dep * np.exp(-(q(P) / w) ** 2)            # a carved seam where q crosses zero
def At(f, loc=(0, 0, 0), rot=(0, 0, 0), s=1):
    R = rotm(rot); L = A(*loc); S = A(*(s if hasattr(s, '__len__') else (s,) * 3)); m = float(S.min()); return lambda P: f(((P - L) @ R) / S) * m
def Mir(f): return lambda P: f(np.stack([P[:, 0], np.abs(P[:, 1]), P[:, 2]], 1))
def ell(c, r, rot=(0, 0, 0), cut=0, n=26, seed=1, k=.02):
    """Ellipsoid; with cut > 0 chiselled into broad planes."""
    R = rotm(rot); C, r = A(*c), A(*r); g = np.random.default_rng(seed); i = np.arange(n) + .5; ph = np.arccos(1 - 2 * i / n); th = math.pi * (1 + 5 ** .5) * i + g.random() * 6
    D = unit(np.stack([np.cos(th) * np.sin(ph), np.sin(th) * np.sin(ph), np.cos(ph)], 1) + g.normal(0, .16, (n, 3))).astype(F); H = np.sqrt(((D * r) ** 2).sum(1)) * (1 - cut * (.6 + .8 * g.random(n).astype(F)))
    def f(P):
        q = (P - C) @ R; a = ln(q / r); d = a * (a - 1) / np.maximum(ln(q / (r * r)), 1e-6)
        if cut:
            for j in range(n): d = smax(d, q @ D[j] - H[j], k)
        return d
    return f
def rc(a, b, ra, rb):
    a, b = A(*a), A(*b); ba = b - a; bb = float(ba @ ba)
    def f(P): p = P - a; h = np.clip(p @ ba / bb, 0, 1); return ln(p - h[:, None] * ba) - (ra + (rb - ra) * h)
    return f
def bx(c, h, bev=.01, rot=(0, 0, 0)):
    R = rotm(rot); C, h = A(*c), A(*h)
    def f(P): q = np.abs((P - C) @ R) - h; d = q.max(1); return np.maximum(d, np.maximum(np.maximum(q[:, 0] + q[:, 1], q[:, 1] + q[:, 2]), q[:, 0] + q[:, 2]) * .7071 + bev * .7071)
    return f
def cy(c, r, h, bev=.01, rot=(0, 0, 0), r2=None, sq=(1, 1), n=0):
    """Chamfered cylinder along its own Z, h is half its length; n > 0 makes it an n-sided prism."""
    R = rotm(rot); C = A(*c); r2 = r if r2 is None else r2
    def f(P):
        q = (P - C) @ R; t = np.clip(q[:, 2] / h * .5 + .5, 0, 1); x, y = q[:, 0] / sq[0], q[:, 1] / sq[1]
        l = np.sqrt(x * x + y * y + 1e-12) if not n else np.max([x * math.cos(i * math.tau / n) + y * math.sin(i * math.tau / n) for i in range(n)], 0)
        a, b = l - (r + (r2 - r) * t), np.abs(q[:, 2]) - h; return np.maximum(np.maximum(a, b), (a + b + bev) * .7071)
    return f
def tor(c, Rr, r, rot=(0, 0, 0), sq=(1, 1, 1)):
    R = rotm(rot); C = A(*c); S = A(*sq)
    def f(P): q = ((P - C) @ R) / S; return (np.sqrt((np.sqrt(q[:, 0] ** 2 + q[:, 1] ** 2) - Rr) ** 2 + q[:, 2] ** 2) - r) * float(S.min())
    return f
def pl(n, d): n = unit(A(*n)); return lambda P: P @ n - d

# ---- paint: name -> base, hollow, worn edge, roughness, metal, noise, edge strength
PAINT = {
    'iron': ('3a3f45', '14171b', 'b4babd', .46, 1, .5, 1.0), 'steel': ('5a646e', '1c2127', 'd8e0e4', .34, 1, .35, 1.0), 'brass': ('74502a', '22150c', 'd8a85c', .46, 1, .6, .8),
    'leather': ('5b3822', '1f120b', 'a87a50', .62, 0, .45, .7), 'leatherd': ('33231b', '110b08', '7a5a42', .58, 0, .45, .7), 'fur': ('2b2628', '0d0b0d', '4c4346', .85, 0, .5, .4),
    'flesh': ('7d463c', '2c1312', 'b8786a', .5, 0, .4, .5), 'star': ('93332f', '2f0b0d', 'd06a5c', .26, 0, .35, .6), 'claw': ('a8916a', '3a2b1d', 'e9dab4', .34, 0, .5, .8), 'wrap': ('8d7c62', '32281d', 'c8b793', .9, 0, .45, .5),
    'cloth': ('c4c4c4', '303030', 'ececec', .92, 0, .4, .5), 'enamel': ('b0b0b0', '3a3a3a', 'd8d8d8', .42, 0, .4, 0), 'tooth': ('c0a877', '4a3320', 'eadfbe', .3, 0, .5, .5), 'wood': ('5e3f27', '1e120a', 'a37a4e', .7, 0, .5, .7),
    'hide': ('352d2e', '0f0b0d', '6b5450', .5, 0, .5, .45), 'horn': ('4b4038', '15100e', 'b59f80', .42, 0, .5, .7), 'hoof': ('241f1f', '0b0909', '6d6058', .34, 0, .4, .8), 'ember': ('ff7a24', 'e8420e', 'ffd27a', .4, 3.2, .2, 0),
    'black': ('17181b', '060607', '3a3d42', .5, .6, .3, .5), 'glass': ('ffd28a', 'ff9a3c', 'fff2cc', .1, 3, .05, 0), 'eye': ('1a1210', '050303', '3a2a20', .06, 0, .1, 0), 'stone': ('ffffff', '6a6a6a', 'ffffff', .8, 0, .35, .6)}
class Piece:
    team = False; furry = 0; mark = 0; hook = None; along = None; uv = None
    def __init__(s, V, T, N, m, f=None, line=1): s.V, s.T, s.N, s.m, s.f, s.line = V, T, N, m, f, line
CURP = []
def add(p, **k):
    g = np.cross(p.V[p.T[:, 1]] - p.V[p.T[:, 0]], p.V[p.T[:, 2]] - p.V[p.T[:, 0]])
    if (g * p.N[p.T].mean(1)).sum() < 0: p.T = p.T[:, ::-1]
    for a, b in k.items(): setattr(p, a, b)
    CURP.append(p); return p
def grid(f, lo, hi, h):
    """Samples the field only near its surface, then turns it into a mesh."""
    lo, hi = np.array(lo, F), np.array(hi, F); B = 8; n = np.ceil((hi - lo) / h / B).astype(int) + 1; c = np.stack(np.meshgrid(*[np.arange(k) for k in n], indexing='ij'), -1).reshape(-1, 3)
    d = np.concatenate([f((lo + (q + .5) * B * h).astype(F)) for q in np.array_split(c, max(1, len(c) // 60000))]); near = np.abs(d) < B * h * 1.35; s = np.where(d < 0, -4 * h, 4 * h)
    arr = np.repeat(np.repeat(np.repeat(s.reshape(tuple(n)), B, 0), B, 1), B, 2).astype(F); off = np.stack(np.meshgrid(*[np.arange(B)] * 3, indexing='ij'), -1).reshape(-1, 3)
    for part in np.array_split(c[near], max(1, int(near.sum()) // 700)):
        i = (part[:, None, :] * B + off[None]).reshape(-1, 3); arr[i[:, 0], i[:, 1], i[:, 2]] = np.clip(f((lo + i * h).astype(F)), -4 * h, 4 * h)
    g = openvdb.FloatGrid(4 * h); g.copyFromArray(arr); g.gridClass = openvdb.GridClass.LEVEL_SET; p, t, q = g.convertToPolygons(isovalue=0, adaptivity=0); return lo + p.astype(F) * h, np.concatenate([t.reshape(-1, 3), q[:, [0, 1, 2]], q[:, [0, 2, 3]]]).astype(np.int64)
def normals(f, V, e): return unit(np.stack([f(V + A(*d)) - f(V - A(*d)) for d in ((e, 0, 0), (0, e, 0), (0, 0, e))], 1))
def solid(f, m, tris, lo, hi, h=.006, hide=(), line=1, **kw):
    """Adds a sculpted solid to the current part. tris is its budget in the game; faces buried in the hide fields are dropped."""
    if HI: h *= .5
    V, T = grid(f, lo, hi, h); c = V[T].mean(1); keep = np.ones(len(T), bool)
    for q in hide: keep &= q(c) > -.008
    T = T[keep]; used = np.unique(T); re = np.full(len(V), -1); re[used] = np.arange(len(used)); V, T = V[used], re[T]; want = 160000 if HI else int(tris * 1.6)
    if len(T) > want:
        me = bpy.data.meshes.new('t'); me.from_pydata(V.tolist(), [], T.tolist()); o = bpy.data.objects.new('t', me); sc.collection.objects.link(o); d = o.modifiers.new('d', 'DECIMATE'); d.ratio = want / len(T); bpy.context.view_layer.update(); m2 = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); m2.calc_loop_triangles()
        V = np.array([v.co[:] for v in m2.vertices], F); T = np.array([t.vertices[:] for t in m2.loop_triangles]); bpy.data.objects.remove(o); bpy.data.meshes.remove(me)
    return add(Piece(V, T, normals(f, V, h * .7 if HI else .004), m, f, line), **kw)
def tube(pts, rad, m, sides=6, flat=1, line=1, up=(0, 0, 1), **kw):
    """Tapering tube through the points: claws, teeth, cables, nose rays."""
    if len(pts) > 2 or HI: sides *= 3 if HI else 2; k = np.linspace(0, len(pts) - 1, len(pts) * (5 if HI else 2)); j = np.arange(len(pts)); pts = np.stack([np.interp(k, j, np.array(pts)[:, a]) for a in range(3)], 1); rad = np.interp(k, j, rad); [pts.__setitem__(slice(1, -1), (pts[:-2] + pts[1:-1] * 2 + pts[2:]) / 4) for _ in range(5 if HI else 1)]
    pts = np.array(pts, F); n = len(pts); V, N, T = [], [], []; tg = unit(np.gradient(pts, axis=0)); u = A(*up); rad = np.array(rad, F); sl = np.gradient(rad) / np.maximum(ln(np.gradient(pts, axis=0)), 1e-5)
    for i in range(n):
        s = np.cross(tg[i], u); s = unit(s if ln(s) > .05 else np.cross(tg[i], A(1, .1, 0))); w = np.cross(s, tg[i])
        for j in range(sides): a = j / sides * math.tau; V.append(pts[i] + (s * math.cos(a) + w * math.sin(a) * flat) * rad[i]); N.append(unit(unit(s * math.cos(a) * flat + w * math.sin(a)) - tg[i] * sl[i]))
    for i in range(n - 1):
        for j in range(sides): a, b = i * sides + j, i * sides + (j + 1) % sides; T += [(a, a + sides, b), (b, a + sides, b + sides)]
    V.append(pts[-1] + tg[-1] * rad[-1] * .6); N.append(tg[-1]); k = (n - 1) * sides; T += [(k + j, len(V) - 1, k + (j + 1) % sides) for j in range(sides)]
    return add(Piece(np.array(V, F), np.array(T), np.array(N, F), m, None, line), along=np.append(np.repeat(np.linspace(0, 1, n), sides), 1).astype(F), **kw)
def rivet(p, n, r, m='steel', h=.55, **kw):
    n = unit(A(*n)); p = A(*p); s = unit(np.cross(n, A(.3, .9, .2))); w = np.cross(n, s); k = 14 if HI else 10; V, N, T = [], [], []
    for q, z in ((1, 0), (.72, h * .75)):
        for j in range(k): a = j / k * math.tau; e = s * math.cos(a) + w * math.sin(a); V.append(p + e * r * q + n * r * z); N.append(unit(e * .8 + n * (.35 + z)))
    V.append(p + n * r * h); N.append(n)
    for j in range(k): b = (j + 1) % k; T += [(j, b, j + k), (b, b + k, j + k), (j + k, b + k, 2 * k)]
    return add(Piece(np.array(V, F), np.array(T), np.array(N, F), m, None, 0), **kw)
def on(f, p, d, reach=.5):
    """Walks from p along d until the field's surface; returns the point and its normal."""
    d = unit(A(*d)); p = A(*p); t = 0
    for _ in range(80):
        v = float(f((p + d * t)[None])[0]); t += v * .8
        if abs(v) < 4e-4 or t > reach: break
    q = p + d * t; return q, normals(f, q[None], .003)[0]
def rivets(f, spots, r, m='steel'):
    for s, d in spots: p, n = on(f, s, d); rivet(p - n * r * .15, n, r, m)
def fur(src, count, length, width, flow, mask=None, tip='6a5c58', root='171316', lift=.45, seed=3):
    """Clumps of coarse hair as real geometry, growing from a piece along a flow direction."""
    g = np.random.default_rng(seed); V, T = src.V, src.T; tri = V[T]; ar = ln(np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]))
    if mask is not None: ar = ar * mask(tri.mean(1))
    count, width = (int(count * 9), width * .42) if HI else (int(count * 1.5), width * .84)
    W, Nn, Tt, ids = [], [], [], g.choice(len(T), count, p=ar / ar.sum())
    for j, i in enumerate(ids):
        b = g.dirichlet((1, 1, 1)); p = (tri[i] * b[:, None]).sum(0); n = unit((src.N[T[i]] * b[:, None]).sum(0)); fl = unit(unit(np.array(flow(p, n), F)) + g.normal(0, .22, 3)); fl = unit(fl - n * (fl @ n)); s = np.cross(n, fl); l = length * (.55 + .9 * g.random()); w = width * (.6 + .8 * g.random())
        q0 = p - n * .008; q1 = p + (fl * (1 - lift) + n * lift) * l * .5; q2 = q1 + unit(fl * (1 - lift * .4) + n * lift * .15 + g.normal(0, .12, 3)) * l * .55
        W += [q0 + s * w, q0 - s * w, q0 + n * w * .9, q1 + s * w * .7, q1 - s * w * .7, q1 + n * w * .75, q2]; Nn += [unit(n + s * .5), unit(n - s * .5), n, unit(n + s * .5), unit(n - s * .5), n, unit(n + fl * .4)]; k = j * 7; Tt += [(k, k + 2, k + 3), (k + 2, k + 5, k + 3), (k + 2, k + 1, k + 5), (k + 1, k + 4, k + 5), (k + 3, k + 5, k + 6), (k + 5, k + 4, k + 6)]
    al = np.tile(A(0, 0, 0, .5, .5, .55, 1), len(ids)); jit = np.repeat(g.random(len(ids)), 7).astype(F); V2, N2, T2 = np.array(W, F), np.array(Nn, F), np.array(Tt); gg = np.cross(V2[T2[:, 1]] - V2[T2[:, 0]], V2[T2[:, 2]] - V2[T2[:, 0]]); bad = (gg * N2[T2].mean(1)).sum(1) < 0; T2[bad] = T2[bad][:, ::-1]
    return add(Piece(V2, T2, N2, 'fur', None, .35), furry=1, hook=lambda C, M, P, N: (mix(rgb(root), rgb(tip), np.clip(al * (.55 + .7 * jit), 0, 1)[:, None] ** 1.3), M))
def sheet(pos, nu, nv, m='cloth', thick=.012, line=1, **kw):
    """Two-sided cloth from pos(u, v), u and v in 0..1; v runs down to the torn edge."""
    if HI: nu, nv = nu * 4, nv * 4
    u, v = np.meshgrid(np.linspace(0, 1, nu), np.linspace(0, 1, nv), indexing='ij'); P = pos(u.ravel(), v.ravel()).astype(F); q = P.reshape(nu, nv, 3); N = unit(np.cross(np.gradient(q, axis=0), np.gradient(q, axis=1))).reshape(-1, 3); T = []
    for i in range(nu - 1):
        for j in range(nv - 1): a, b, c, d = i * nv + j, (i + 1) * nv + j, (i + 1) * nv + j + 1, i * nv + j + 1; T += [(a, b, c), (a, c, d)]
    T = np.array(T); n = len(P); V = np.concatenate([P + N * thick * .5, P - N * thick * .5]); f = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); 
    if (f * N[T].mean(1)).sum() < 0: T = T[:, ::-1]
    e = {}
    for t in T:
        for a, b in ((t[0], t[1]), (t[1], t[2]), (t[2], t[0])): e[(a, b)] = 1
    R = [x for (a, b) in e if (b, a) not in e for x in ((b, a, a + n), (b, a + n, b + n))]; T = np.concatenate([T, T[:, ::-1] + n, np.array(R)]); p = Piece(V, T, np.concatenate([N, -N]), m, None, line); p.along = np.tile(v.ravel(), 2).astype(F); p.uv = np.tile(np.stack([u.ravel(), v.ravel()], 1), (2, 1)).astype(F)
    for a, b in kw.items(): setattr(p, a, b)
    CURP.append(p); return p
def paint(p, scene):
    base, hol, worn, ro, me, nz, es = PAINT[p.m]; P, N = p.V, p.N; seed = sum(map(ord, p.m)); n1, n2 = fbm(P, 14, seed), fbm(P, 46, seed + 5); C = mix(rgb(base), rgb(hol), np.clip((.62 - n1) * nz * 1.5, 0, 1)[:, None]); ao, edge = np.ones(len(P), F), np.zeros(len(P), F)
    if scene:
        for h, w in ((.014, .55), (.035, .6), (.08, .6)): ao *= 1 - w * np.clip(1 - scene(P + N * h) / h, 0, 1)
    if p.f: e = .011; edge = (sum(p.f(P + A(*d) * s) for d in ((e, 0, 0), (0, e, 0), (0, 0, e)) for s in (1, -1)) - 6 * p.f(P)) / e
    C = mix(C, rgb(hol), np.clip(-edge * 1.1, 0, .85)[:, None]); C = mix(C, rgb(worn), (np.clip((edge - .16) * 1.9, 0, 1) * es * ss(.25, .62, n2 * .6 + n1 * .5))[:, None]); M = np.stack([ro + (n2 - .5) * .25 * (me <= 1), np.full(len(P), me, F)], 1).astype(F)
    if p.m in ('iron', 'steel'): r = ss(.52, .75, fbm(P, 9, 31)) * ss(.95, .4, ao) + np.clip(-edge, 0, .6); r = np.clip(r * .55, 0, .8)[:, None]; C = mix(C, rgb('5d3018'), r * (.5 if p.m == 'steel' else 1)); M[:, 1] *= 1 - r[:, 0] * .6; M[:, 0] += r[:, 0] * .3
    if p.along is not None and p.m in ('claw', 'tooth'): t = p.along[:, None]; C = mix(C * mix(.45, 1, np.clip(t * 2.2, 0, 1)), rgb(worn), np.clip(t - .55, 0, .4))
    if me < 2: C = C * mix(rgb('2a2030') * .55, 1, ao[:, None]) ** .8
    al = np.zeros(len(P), F) if p.team is True else np.ones(len(P), F) if p.team is False else 1 - np.clip(p.team(P), 0, 1).astype(F)
    if p.hook: r = p.hook(C, M, P, N); C, M = r[0], r[1]; al = r[2] if len(r) > 2 else al
    if p.furry: C = C * mix(.55, 1, ao[:, None])
    p.C = np.concatenate([np.clip(C, 0, 1), al[:, None]], 1).astype(F); p.M = M
def close(name, loc=(0, 0, 0), extra=None):
    """Paints and joins the pieces made since the last call into one mesh."""
    fs = [p.f for p in CURP if p.f] + ([extra] if extra else []); scene = U(*fs) if fs else None; T, k = [], 0
    for p in CURP: paint(p, scene); T.append(p.T + k); k += len(p.V)
    V, N, C, M = [np.concatenate([getattr(p, a) for p in CURP]) for a in 'VNCM']; L = np.concatenate([np.tile(A(p.line, 2 if p.mark else 1 if p.m == 'fur' else .5 if p.m in ('cloth', 'wrap') else 0), (len(p.V), 1)) for p in CURP]); T = np.concatenate(T); T = T[ln(np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]])) > 1e-9]; CURP.clear()
    me = bpy.data.meshes.new(name); me.from_pydata(V.tolist(), [], T.tolist()); li = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', li)
    for uvn, D in (('Line', L), ('Mat', np.stack([2 + np.clip(M[:, 0], .03, 1), M[:, 1]], 1))): me.uv_layers.new(name=uvn).data.foreach_set('uv', D[li].astype(F).ravel())
    me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER').data.foreach_set('color', C[li].ravel()); me.polygons.foreach_set('use_smooth', np.ones(len(me.polygons), bool)); me.update(); me.normals_split_custom_set_from_vertices(N.astype(float).tolist())
    o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); o.location = loc; print('PART', name, len(T)); return o

# ---- The devil. Every part has its joint at the origin and faces +X; limbs, cloth and tail hang down -Z. Right side only: the game mirrors the left.
def fold(P, ax, f, a, s=0): return a * np.sin(P[:, ax] * f + vn(P, 7, s) * 9)
def band(f, c, n, w, d, k=.005): n = unit(A(*n)); return And(Grow(f, d), lambda P: np.abs((P - A(*c)) @ n) - w, k=k)          # a strap running round a body
def stick(f, p):
    p = np.array(p, F)
    for _ in range(14): n = normals(f, p[None], .004)[0]; p = p - n * float(f(p[None])[0]) * .9
    return p, normals(f, p[None], .004)[0]
def crack(f, pts, w=.009, seed=1, power=3.4, lift=.003, rough=.0075, sub=4, even=False, **kw):
    """A split in the hide: dark raised lips with embers glowing in the middle. Follows the surface through the given points."""
    g = np.random.default_rng(seed); q = []; pts = np.array(pts, F)
    for i in range(len(pts) - 1):
        for j in range(sub): t = j / sub; q.append(pts[i] * (1 - t) + pts[i + 1] * t + g.normal(0, rough, 3) * (0 if (i + j == 0) else 1))
    q.append(pts[-1]); q = [stick(f, p) for p in q]; n = len(q); V, N, T, al = [], [], [], []
    for i, (p, m) in enumerate(q):
        tg = unit(q[min(i + 1, n - 1)][0] - q[max(i - 1, 0)][0]); s = np.cross(m, tg); t = i / (n - 1); r = w * ((1 if even else min(1, (1 - abs(2 * t - 1)) * 2.6)) * (.75 + .5 * g.random()) + .08)
        for k, h, a in ((-1.9, -.004, 0), (-.95, .0045, .15), (0, lift, 1), (.95, .0045, .15), (1.9, -.004, 0)): V.append(p + s * r * k + m * h); N.append(unit(m + s * k * .35)); al.append(a)
    for i in range(n - 1):
        for k in range(4): a = i * 5 + k; T += [(a, a + 5, a + 1), (a + 1, a + 5, a + 6)]
    al = np.array(al, F)
    def hook(C, M, P, N): c = mix(rgb('120807'), rgb('ff8a2e'), al[:, None] ** 1.5); return c, np.stack([np.full(len(P), .5, F), al * power], 1)
    return add(Piece(np.array(V, F), np.array(T), np.array(N, F), 'ember', None, 0), hook=hook, **kw)
def sign(f, c, right, up, r, w=.007, seed=90, rough=.0022, power=3.2):
    """The mark of possession, a star in a rough circle, cut into the surface f. Flagged, so the game can make it flare."""
    c, a, b = np.array(c, F), unit(A(*right)), unit(A(*up)); q = lambda t, k=1: c + (a * math.sin(t) + b * math.cos(t)) * r * k; P5 = [q(i * math.tau / 5 + .03) for i in range(5)]
    crack(f, [q(i * math.tau / 18, 1.06) for i in range(19)], w, seed, power, rough=rough, sub=1 if not HI else 4, even=True, mark=1)
    for i in range(5): crack(f, [P5[i], P5[(i + 2) % 5]], w * .85, seed + 1 + i, power, rough=rough, sub=5, even=True, mark=1)
def flesh(red, seed=2):
    """Hide: charcoal on the outside, oxblood where red(P) is near 1, veins and old scars between."""
    def hook(C, M, P, N): t = np.clip(red(P) + (fbm(P, 11, seed) - .5) * .9, 0, 1)[:, None]; ox = mix(rgb('5e2320'), rgb('74342b'), fbm(P, 33, seed + 3)[:, None]); L = C.mean(1, keepdims=True) / .18; return mix(C, ox * np.clip(L, .25, 1.5), t * .85), M
    return hook

def skull_f():
    cran = ell((.015, 0, .125), (.125, .098, .105), cut=.07, seed=3, k=.015); bridge = And(U(At(rc((.05, 0, .098), (.300, 0, .026), .072, .049), s=(1, .80, 1.28)), ell((.185, 0, .122), (.105, .034, .036), rot=(0, .34, 0)), k=.02), Mir(pl((.13, 1, .45), .108)), Mir(pl((.10, 1, -.55), .070)), k=.012)
    cheek = Mir(rc((.045, .092, .085), (.175, .052, .062), .034, .018)); brow = Mir(rc((.050, .092, .188), (.158, .026, .150), .030, .021)); nose = And(ell((.318, 0, .050), (.036, .043, .036), cut=.05, seed=6, k=.006), Mir(pl((.0, 1, -.9), .012)), k=.01); chinbone = Mir(rc((-.02, .085, .07), (.02, .078, .01), .026, .018))
    f = U(U(cran, bridge, k=.03), cheek, brow, nose, chinbone, k=.018); sock = Mir(ell((.158, .072, .122), (.050, .027, .022), rot=(.1, .2, .45))); nost = Mir(ell((.346, .021, .056), (.022, .0075, .015), rot=(-.75, .3, .5))); hollow = Mir(ell((.20, .075, .082), (.075, .020, .020), rot=(0, .3, .25)))
    lines = lambda P: .0035 * np.sin((P[:, 0] + .5 * P[:, 2]) * 130) * ss(.17, .21, P[:, 0]) * ss(.32, .28, P[:, 0]) * ss(.03, .06, P[:, 2]); return lambda P: Cut(f, sock, hollow, nost, k=.010)(P) + lines(P), sock
def head():
    f, sock = skull_f(); conv = lambda P: (sum(f(P + A(*d) * s) for d in ((.012, 0, 0), (0, .012, 0), (0, 0, .012)) for s in (1, -1)) - 6 * f(P)) / .012; mouth = rc((.05, 0, -.03), (.31, 0, .0), .045, .024); g = Cut(f, mouth, k=.008)
    def coat(C, M, P, N): C, M = flesh(lambda P: ss(.02, .2, P[:, 0]) * .5 * ss(.2, .1, P[:, 2]) + .12, 4)(C, M, P, N); cvx = ss(.05, .5, conv(P)); bone = np.clip(ss(.40, .66, fbm(P, 20, 9)) * .55 + cvx * .6, 0, .85) * ss(.02, .07, P[:, 2] + .15 * P[:, 0]) * ss(-.02, .06, P[:, 0]); C = mix(C, rgb('8f7f6c') * (.75 + .5 * fbm(P, 60, 2))[:, None], bone[:, None] * .8); C = mix(C, rgb('1d1516'), (ss(.300, .325, P[:, 0]) * .8)[:, None]); C = C * mix(.25, 1, ss(-.006, .02, sock(P)))[:, None]; m = ss(.004, -.004, mouth(P) - .004); return mix(C, rgb('3a0a0a'), m[:, None]), M
    h = solid(g, 'hide', 3400, (-.16, -.17, -.06), (.40, .17, .26), .0045, hook=coat)
    for s in (-1, 1): solid(ell((.137, s * .066, .121), (.019, .016, .011), rot=(0, .2, s * .45)), 'ember', 50, (.10, s * .066 - .04, .09), (.18, s * .066 + .04, .15), .005, line=0, hook=lambda C, M, P, N: (mix(rgb('ff5a12'), rgb('ffe08a'), ss(.147, .158, P[:, 0])[:, None]), M * 0 + A(.2, 4.2)))
    # ram horns with heavy rings; the far one snapped off years ago
    def horn(s, end, n):
        k = np.linspace(0, end, n); a = .50 + k * 5.15; R = (.150 + .095 * np.sin(k * 2.7)) * (1 - .22 * k); pts = np.stack([-.085 + np.cos(a) * R * 1.05, s * (.056 + .165 * k ** 1.1 + .03 * k ** 6), .165 + np.sin(a) * R], 1); saw = (k * 17) % 1; ring = (1 - saw) * ss(0, .22, saw); r = (.060 * (1 - k * .84) ** .75) * (.88 + .17 * ring); r[-1] *= .5 if end == 1 else .92
        dark = lambda C, M, P, N: (mix(C, C * .38, ((1 - np.append(np.repeat(np.interp(np.linspace(0, 1, len(P) // SI), np.linspace(0, 1, n), ring), SI), 1)[:len(P)]) ** 2)[:, None]), M); SI = 36 if HI else 24
        tube(pts, r, 'horn', 12, .80, up=(0, 1, 0), hook=dark); return pts, r
    horn(-1, 1, 78); pts, r = horn(1, .42, 34); e = unit(pts[-1] - pts[-2]); u = np.cross(e, A(0, 1, 0)); w = np.cross(e, u); g_ = np.random.default_rng(3)
    for i in range(7): a = i / 7 * math.tau; o = pts[-1] + (u * math.cos(a) + w * math.sin(a)) * r[-1] * .62; tube([o - e * .02, o + e * (.012 + .035 * g_.random())], [.017, .004], 'horn', 4, line=0)
    for s in (-1, 1): solid(And(ell((.030, s * .062, .222), (.078, .062, .050), rot=(s * -.4, .5, 0), cut=.10, seed=14), Neg(Grow(f, -.012))), 'hide', 150, (-.12, s * .074 - .09, .14), (.12, s * .074 + .09, .32), .006, hide=[Grow(f, -.006)])
    for s in (-1, 1):                                                             # torn goat ears
        tube([(-.03, s * .09, .125), (-.055, s * .15, .118), (-.10, s * .205, .085), (-.145, s * .235, .035)], [.020, .034, .027, .004], 'hide', 6, .35, up=(.5, 0, 1), hook=flesh(lambda P: P[:, 0] * 0 + .5, 5))
    for i, (x, y, l) in enumerate(((.325, .017, .026), (.302, .029, .052), (.272, .034, .024), (.245, .037, .028), (.215, .041, .020), (.185, .044, .024))):
        for s in (-1, 1): q = l * (.4 if (i == 1 and s > 0) else 1); z = .028 - .02 * (i == 0) + (.325 - x) * .05; tube([(x, s * y, z), (x + .004, s * (y + .004), z - q * .55), (x - .002, s * y, z - q)], [.0095, .0075, .0018 if q == l else .006], 'tooth', 5, line=.4)
    solid(And(Grow(mouth, -.004), pl((1, 0, .5), .115)), 'ember', 90, (.0, -.07, -.09), (.2, .07, .05), .007, line=0, hide=[], hook=lambda C, M, P, N: (mix(rgb('ff7a22'), rgb('2a0504'), ss(.08, .13, P[:, 0])[:, None]), np.stack([M[:, 0], 2 + 2.2 * ss(.13, .06, P[:, 0])], 1)))
    crack(g, [(.09, -.105, .07), (.13, -.09, .045), (.18, -.07, .035)], .006, 5, 3.0); crack(g, [(.05, -.08, .19), (.02, -.11, .15), (.03, -.11, .10)], .006, 6, 3.0); crack(g, [(.06, .02, .205), (.12, .012, .18), (.19, .02, .15)], .0055, 7, 2.9)
    fur(h, 105, .15, .0145, lambda p, n: (-1, p[1] * 1.5, -.35), lambda c: ss(-.02, -.06, c[:, 0]) * ss(.24, .2, c[:, 2]), tip='4a3d3a', root='120d0e'); return close('DHead')
def jaw():
    b = U(And(rc((-.015, 0, -.012), (.215, 0, -.020), .076, .040), pl((0, 0, 1), .004), Mir(pl((.05, 1, -.4), .072)), k=.012), Mir(rc((-.03, .070, .01), (.05, .062, -.055), .028, .024)), ell((.205, 0, -.045), (.045, .040, .036), cut=.08, seed=17), k=.022); trough = rc((.0, 0, .02), (.21, 0, .012), .040, .024); f = Cut(b, trough, k=.008)
    def coat(C, M, P, N): C, M = flesh(lambda P: ss(.05, .2, P[:, 0]) * .6, 6)(C, M, P, N); m = ss(.012, .0, trough(P)); M = M.copy(); hot = m * ss(.13, .0, P[:, 0]); C = mix(C, mix(rgb('4a0c0a'), rgb('ff7a22'), hot[:, None]), m[:, None]); M[:, 1] = np.maximum(M[:, 1], hot * 3.6); return C, M
    j = solid(f, 'hide', 1200, (-.13, -.13, -.14), (.30, .13, .06), .005, hook=coat)
    for x, y, l in ((.222, .024, .062), (.198, .034, .024), (.170, .038, .030), (.140, .042, .022), (.110, .045, .026)):
        for s in (-1, 1): tube([(x, s * y, -.012), (x + .010, s * (y + .006), l * .5), (x + .004, s * (y + .004), l)], [.0105, .008, .002], 'tooth', 5, line=.4)
    fur(j, 34, .15, .016, lambda p, n: (-.15, 0, -1), lambda c: ss(-.045, -.065, c[:, 2]) * ss(.10, .16, c[:, 0]), tip='4a3d3a', root='120d0e', lift=.15)
    for s in (-1, 1): tube([(.02, s * .075, -.05), (.0, s * .10, -.085), (-.03, s * .115, -.10)], [.018, .013, .003], 'horn', 5)
    return close('DJaw')

def torso_f():
    rib = ell((.015, 0, .245), (.150, .200, .185), cut=.05, seed=11); waist = rc((-.0, 0, -.03), (.01, 0, .14), .128, .125); pec = Mir(ell((.108, .088, .292), (.075, .100, .078), rot=(.15, -.15, 0), cut=.12, seed=12, k=.007)); lat = Mir(ell((-.035, .150, .235), (.095, .072, .165), rot=(.2, 0, 0), cut=.11, seed=13, k=.008)); trap = Mir(rc((-.045, .045, .455), (-.02, .20, .395), .070, .066)); sh = Mir(ell((.0, .225, .365), (.088, .080, .082), cut=.07, seed=14)); hump = ell((-.085, 0, .355), (.115, .165, .130), cut=.07, seed=15); neck = rc((.015, 0, .40), (.115, 0, .495), .098, .082)
    abd = Mir(U(*[ell((.110 - .008 * i, .040, .175 - .058 * i), (.034, .040, .030), cut=.08, seed=20 + i, k=.006) for i in range(4)])); body = U(U(rib, waist, lat, trap, sh, hump, neck, k=.045), pec, abd, k=.014); clav = Mir(rc((.105, .03, .400), (.045, .19, .420), .017, .020)); ribs = lambda P: .0065 * np.sin((P[:, 2] + .45 * np.abs(P[:, 1]) + .25 * P[:, 0]) * 125) * ss(.075, .12, np.abs(P[:, 1])) * ss(.235, .20, P[:, 2]) * ss(.05, .09, P[:, 2]) * ss(-.13, -.05, P[:, 0]); f = U(body, clav, k=.018); return lambda P: f(P) - ribs(P)
def chest():
    b = torso_f(); n_ = lambda P: fbm(P, 24, 5)
    skin = solid(b, 'hide', 2800, (-.26, -.35, -.17), (.27, .35, .62), .0065, hook=flesh(lambda P: ss(.0, .14, P[:, 0]) * .8, 2))
    nr = lambda P: ln((P - A(.05, 0, .47)) * A(1, .85, 1.2)); cowl = lambda P: b(P) - .026 - .0095 * np.sin(nr(P) * 88 + 5 * vn(P, 6, 3)) * ss(.09, .16, nr(P)); hem = lambda P: .345 - .55 * np.maximum(0, -P[:, 1] - .05) + .25 * np.maximum(0, P[:, 1]) - .035 * ss(.02, .15, P[:, 0]) - .02 * ss(0, -.15, P[:, 0]) + .035 * (np.abs((P[:, 1] * 17 + P[:, 0] * 11 + 40) % 2 - 1) - .5) + .02 * (n_(P) - .5) - P[:, 2]
    cl = And(cowl, hem, lambda P: P[:, 2] - .455 - .2 * np.maximum(0, P[:, 0]), k=.006); c = solid(cl, 'cloth', 2000, (-.27, -.38, .1), (.28, .38, .60), .0065, team=True, hide=[Grow(b, .002)]); 
    old = lambda C, M, P, N: (mix(C, C * .42, ss(.035, .0, -hem(P))[:, None]), M); c.hook = old
    for i, p in enumerate(([(.17, .004, .30), (.165, .010, .24), (.16, -.006, .19), (.155, .004, .12)], [(.17, .004, .285), (.185, .05, .245), (.165, .11, .225)], [(.185, .06, .245), (.185, .09, .29), (.17, .13, .31)], [(.16, -.006, .19), (.15, -.06, .165), (.13, -.10, .12)], [(.155, .004, .12), (.145, .05, .09), (.13, .07, .03)], [(-.0, -.22, .22), (.03, -.21, .17), (.05, -.17, .10)], [(-.05, .22, .24), (.0, .21, .17), (.04, .17, .12)])): crack(b, p, (.0115, .009, .007, .008, .007, .009, .009)[i], 30 + i)
    sign(b, (.165, -.082, .262), (.35, -.92, 0), (-.1, 0, 1), .068, .0072)
    # iron collar with a hasp and rivets
    Rn = (0, .72, 0); cc = (.075, 0, .452); col = And(Cut(cy(cc, .128, .030, .010, Rn, sq=(1, 1.02)), cy(cc, .106, .06, .001, Rn, sq=(1, 1.02))), k=0); solid(col, 'iron', 420, (-.1, -.17, .30), (.25, .17, .60), .0065); R = rotm(Rn)
    for i in range(9): a = i * math.tau / 9 + .18; d = R @ A(math.cos(a), math.sin(a) * 1.02, 0); rivet(A(*cc) + d * .127, d, .012, 'steel')
    fr = A(*cc) + R @ A(.140, 0, 0); solid(U(bx(tuple(fr), (.026, .034, .030), .007, Rn), At(tor((0, 0, 0), .026, .008), tuple(fr + R @ A(.026, 0, -.012)), (math.pi / 2, 0, 0))), 'iron', 170, fr - .09, fr + .09, .006)
    # belt strap across the chest carries nothing: only worn leather holding the shoulder cloth
    st = band(b, (.02, 0, .25), (.12, .62, .70), .021, .017); solid(st, 'leatherd', 420, (-.26, -.33, -.05), (.26, .33, .55), .007, hide=[b, cl]); p, n = on(st, (.5, .045, .215), (-1, 0, 0)); solid(Cut(bx(p + n * .004, (.010, .030, .034), .006, (.7, 0, 0)), bx(p + n * .01, (.03, .018, .020), .004, (.7, 0, 0))), 'brass', 100, p - .07, p + .07, .0055)
    fur(skin, 80, .13, .016, lambda p, n: (-.9, p[1], -.7), lambda c: ss(-.02, -.1, c[:, 0]) * ss(.12, .06, np.abs(c[:, 1])) * (np.abs(cl(c)) > .02) * ss(.0, .1, c[:, 2]), tip='51423f', root='120d0e')
    return close('DChest')
def pelvis():
    b = U(ell((0, 0, .0), (.140, .165, .115), cut=.06, seed=21), Mir(ell((-.02, .095, -.06), (.125, .100, .110), cut=.07, seed=22)), k=.045); solid(b, 'hide', 260, (-.2, -.23, -.2), (.2, .23, .16), .007, hook=flesh(lambda P: P[:, 0] * 0 + .15, 3))
    wr = And(lambda P: b(P) - .028 - .011 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 13 + 4 * vn(P, 7, 6)) * ss(.05, -.05, P[:, 2]), lambda P: P[:, 2] - .065, lambda P: -.085 + .05 * (np.abs((P[:, 1] * 15 + P[:, 0] * 9 + 40) % 2 - 1) - .5) - P[:, 2], k=.008); c = solid(wr, 'cloth', 900, (-.22, -.25, -.2), (.22, .25, .12), .007, team=True, hide=[Grow(b, .002)])
    be = And(Grow(b, .036), lambda P: np.abs(P[:, 2] - .040 + .10 * P[:, 0]) - .034, k=.008); solid(be, 'leatherd', 340, (-.22, -.27, -.05), (.24, .27, .14), .007, hide=[Grow(b, .012)], ); p, n = on(be, (.4, 0, .025), (-1, 0, 0)); solid(U(Cut(bx(p + A(.006, 0, 0), (.012, .060, .046), .012), bx(p + A(.01, 0, 0), (.03, .038, .026), .006)), bx(p + A(.010, .01, 0), (.007, .055, .007), .003)), 'iron', 200, p - .09, p + .09, .005)
    rivets(be, [((math.cos(a) * .5, math.sin(a) * .5, .04 - .05 * math.cos(a)), (-math.cos(a), -math.sin(a), 0)) for a in (-.7, -1.2, -1.7, -2.2, .7, 1.2, 1.7, 2.2, 2.8, 3.4)], .011, 'brass'); return close('DPelvis')

def arm():
    b = U(ell((0, 0, -.015), (.098, .088, .108), cut=.14, seed=31, k=.008), ell((.026, .0, -.150), (.064, .062, .090), cut=.13, seed=32, k=.007), ell((-.032, 0, -.150), (.058, .060, .095), cut=.13, seed=33, k=.007), rc((0, 0, -.08), (.0, 0, -.27), .062, .058), k=.020); solid(b, 'hide', 1000, (-.13, -.12, -.35), (.13, .12, .12), .0065, hook=flesh(lambda P: ss(-.02, .06, P[:, 0]) * .45, 5)); return close('DArm')
def drape():                                                                    # torn shoulder cloth over the near arm
    b = ell((0, -.004, -.005), (.108, .100, .118)); hem = lambda P: -.105 - .10 * ss(.02, -.08, P[:, 0]) + .05 * (np.abs((P[:, 0] * 19 + P[:, 1] * 13 + 40) % 2 - 1) - .5) + .03 * (fbm(P, 20, 8) - .5) - P[:, 2]; sk = lambda P: smax(b(P * A(1, 1, .55) + A(0, 0, 0) * 0), hem(P), .006); g = lambda P: smax(U(b, cy((-.004, -.006, -.12), .104, .12, .01, r2=.100), k=.03)(P) - .013 - .010 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 9 + 4 * vn(P, 7, 3)) * ss(.06, -.10, P[:, 2]), hem(P), .006)
    solid(Cut(g, U(ell((0, 0, -.01), (.100, .092, .110)), cy((0, 0, -.2), .098, .19, .01))), 'cloth', 1300, (-.15, -.15, -.30), (.15, .15, .14), .0065, team=True, hook=lambda C, M, P, N: (mix(C, C * .42, ss(.04, .0, -hem(P))[:, None]), M)); c = (.055, -.118, .035); d = cy(c, .046, .008, .005, (math.pi / 2, .0, .42)); solid(d, 'iron', 150, (-.02, -.19, -.04), (.13, -.05, .11), .0055); n = rotm((math.pi / 2, 0, .42)) @ A(0, 0, 1); sign(d, A(*c) + n * .009 * (1 if n[1] < 0 else -1), np.cross(n, A(0, 0, 1)), (0, 0, 1), .032, .0048, 95, .0008); return close('DDrape')
def fore():
    b = U(ell((.010, 0, -.090), (.082, .076, .115), cut=.14, seed=34, k=.007), rc((0, 0, 0), (.0, 0, -.27), .060, .050), ell((-.028, 0, -.03), (.052, .052, .065), cut=.08, seed=35), k=.022); solid(b, 'hide', 900, (-.13, -.12, -.34), (.13, .12, .1), .0065, hook=flesh(lambda P: ss(.0, .06, P[:, 0]) * .4, 6))
    w = lambda P: b(P) - .013 - .005 * np.abs(np.sin((P[:, 2] + .30 * P[:, 0] - .2 * P[:, 1]) * 95)); solid(And(w, lambda P: np.abs(P[:, 2] + .215) - .052, k=.006), 'cloth', 800, (-.12, -.12, -.30), (.12, .12, -.13), .006, team=True, hide=[b]); tube([(-.03, -.045, -.255), (-.055, -.065, -.29), (-.065, -.07, -.345), (-.09, -.06, -.39)], [.022, .024, .02, .004], 'cloth', 5, .25, team=True, up=(0, 1, 0))
    for i, p in enumerate(([(.05, -.06, -.01), (.03, -.075, -.06), (.05, -.06, -.12), (.03, -.055, -.16)], [(.03, -.075, -.06), (.0, -.075, -.09), (-.02, -.06, -.13)], [(.085, -.01, -.05), (.09, .01, -.10), (.075, .0, -.15)], [(.03, .075, -.05), (.02, .07, -.10), (.04, .055, -.15)])): crack(b, p, (.0105, .007, .009, .009)[i], 50 + i)
    tube([(-.055, 0, -.01), (-.095, 0, .02), (-.135, 0, .065)], [.030, .020, .003], 'horn', 6); return close('DFore')
def hand():
    palm = U(ell((.068, -.004, 0), (.078, .040, .080), cut=.10, seed=41, k=.012), rc((-.03, 0, 0), (.05, 0, 0), .046, .050), k=.028); f = [palm]; claws = []
    for i in range(4):
        z = .066 - i * .043; s = .028 * (1.5 - i) * .5; pts = [(.115, -.016, z * .95), (.166, -.022, z + s * .4), (.197, .010, z + s * .7)]; f += [U(rc(pts[0], pts[1], .024, .022), rc(pts[1], pts[2], .023, .017), ell(pts[1], (.026, .024, .023), cut=.10, seed=50 + i, k=.005), ell(pts[0], (.030, .026, .023), cut=.10, seed=60 + i, k=.005), k=.010)]; k = (1, 1.12, 1.05, .85)[i]; claws.append(([(.190, -.002, z + s * .7), (.222, .020, z + s), (.236 + .012 * k, .058 * k, z + s * 1.2), (.228, .104 * k, z + s * 1.2)], [.0185, .0175, .0125, .0025]))
    f.append(rc((.03, .01, -.060), (.085, .035, -.098), .030, .022)); claws.append(([(.08, .032, -.095), (.112, .054, -.112), (.128, .094, -.114)], [.0185, .015, .003])); g = U(*f, k=.014); solid(g, 'hide', 1500, (-.1, -.08, -.14), (.25, .08, .12), .0048, hook=flesh(lambda P: ss(.02, .15, P[:, 0]) * .55, 7))
    for p, r in claws: tube(p, r, 'hoof', 6, .7, up=(0, 1, 0), line=.7, hook=lambda C, M, P, N: (mix(C, rgb('b79f7c'), ss(.05, .10, P[:, 1])[:, None] * .7), M))
    crack(g, [(.03, -.05, .02), (.07, -.05, .0), (.11, -.05, .015)], .007, 60); return close('DHand')
def shag(p, n, down=-1): return (-.35, 0, down)
def thigh():
    b = U(ell((.0, 0, -.045), (.125, .098, .130), cut=.08, seed=61, k=.014), ell((.035, 0, -.150), (.085, .075, .120), cut=.09, seed=62, k=.012), rc((0, 0, -.08), (.02, 0, -.29), .088, .062), k=.03); t = solid(b, 'hide', 800, (-.16, -.13, -.38), (.16, .13, .11), .007, hook=flesh(lambda P: P[:, 0] * 0 + .1, 8)); fur(t, 135, .125, .0155, shag, lambda c: ss(.02, -.06, c[:, 2]), tip='463a38', root='120d0e'); return close('DThigh')
def shin():                                                                     # knee to hock
    b = U(ell((.0, 0, -.005), (.070, .062, .070), cut=.08, seed=63), ell((-.030, 0, -.110), (.070, .060, .115), cut=.09, seed=64, k=.012), rc((0, 0, -.05), (.0, 0, -.32), .058, .040), k=.025); t = solid(b, 'hide', 700, (-.13, -.1, -.4), (.11, .1, .09), .0065, hook=flesh(lambda P: P[:, 0] * 0 + .1, 9)); crack(b, [(.06, -.03, -.04), (.05, -.045, -.11), (.055, -.025, -.18)], .008, 70); fur(t, 80, .105, .0145, shag, lambda c: (.25 + ss(.03, -.02, c[:, 0])) * ss(.0, -.05, c[:, 2]), tip='4a3d3a', root='120d0e'); return close('DShin')
def cannon():                                                                   # hock to hoof
    b = U(ell((-.012, 0, .0), (.052, .044, .052), cut=.08, seed=65), At(rc((0, 0, -.02), (.0, 0, -.22), .036, .036), s=(1.15, .9, 1)), rc((-.030, 0, -.0), (-.026, 0, -.20), .020, .018), ell((.0, 0, -.215), (.054, .052, .042), cut=.10, seed=66), k=.012); t = solid(b, 'hide', 480, (-.09, -.08, -.3), (.08, .08, .08), .006); fur(t, 26, .085, .0140, shag, lambda c: ss(-.01, -.03, c[:, 0]) * ss(-.03, .03, c[:, 2]), tip='4a3d3a', root='120d0e'); fur(t, 44, .085, .0150, lambda p, n: (p[0] * 3, p[1] * 3, -1), lambda c: ss(-.17, -.20, c[:, 2]), tip='4a3d3a', root='120d0e', seed=5, lift=.55); return close('DCannon')
def hoof():
    t = Mir(And(cy((.034, .036, -.048), .046, .054, .010, (0, -.18, 0), r2=.036, sq=(1.8, 1)), pl((0, 0, -1), .092), pl((0, -1, 0), -.006), k=.008)); solid(t, 'hoof', 640, (-.08, -.1, -.12), (.15, .1, .04), .005); return close('DHoof')

def rag(name, L, W0, W1, seed, curve, rip=.12, folds=.016, nu=11, nv=9):
    """Hanging cloth with a torn hem, top edge at the origin."""
    g = np.random.default_rng(seed); cut = g.random(40); 
    def pos(u, v):
        t = u * 9; i = np.floor(t).astype(int); fr = t - i; e = 1 - rip * (cut[i] * (1 - fr) + cut[i + 1] * fr) * 2 * (.35 + .65 * np.abs(np.sin(u * 21 + seed))); z = v * e * L; w = mix(W0, W1, v); y = (u - .5) * w; x = curve(u, v) + folds * np.sin(u * 17 + seed + v * 2) * (.35 + v) + .006 * np.sin(v * 13 + u * 7); return np.stack([x, y, -z], 1)
    sheet(pos, nu, nv, 'cloth', .012, team=True, hook=lambda C, M, P, N: (mix(C, C * .38, (ss(L * .55, L, -P[:, 2]) * ss(.35, .65, fbm(P, 16, seed)) * .9)[:, None]) * mix(.72, 1.08, ss(-.02, .02, P[:, 0] - curve(P[:, 1] * 0 + .5, -P[:, 2] / L)))[:, None], M)); return close(name)
def cape(): return rag('DCape', .66, .30, .44, 3, lambda u, v: -.05 * np.sin(u * math.pi) * (1 - v) - .02 * v, .20, .020, 13, 10)
def clothf(): return rag('DClothF', .40, .17, .13, 5, lambda u, v: .03 * np.sin(u * math.pi), .20, .012, 9, 8)
def clothb(): return rag('DClothB', .36, .25, .20, 8, lambda u, v: -.04 * np.sin(u * math.pi), .22, .016, 9, 7)
def tail():
    n = 26; z = np.linspace(0, 1, n); r = .046 * (1 - z) ** .75 + .010; r *= 1 + .10 * np.abs(np.sin(z * 34)); tube(np.stack([z * 0, z * 0, -z * .98], 1), r, 'hide', 7, .9, hook=flesh(lambda P: ss(-.4, -.95, P[:, 2]) * .7, 9))
    for i in range(9): k = i / 9; tube([(-.030 * (1 - k * .8), 0, -.08 - k * .72), (-.062 * (1 - k * .55), 0, -.12 - k * .72), (-.080 * (1 - k * .55), 0, -.165 - k * .72)], [.018 * (1 - k * .5), .012 * (1 - k * .5), .002], 'horn', 4, line=.5)
    tube([(0, 0, -.95), (0, .0, -1.0), (.016, 0, -1.06), (.050, 0, -1.13)], [.016, .034, .024, .003], 'horn', 6, .45, up=(0, 1, 0)); tube([(0, 0, -.985), (-.045, 0, -1.0), (-.075, 0, -.97)], [.016, .012, .002], 'horn', 5, .6, up=(0, 1, 0)); return close('DTail')
def chain():
    for i in range(4):
        z = -.028 - i * .046; R = (math.pi / 2, 0, i * math.pi / 2 + .3); f = At(tor((0, 0, 0), .021, .0075, sq=(1, 1.35, 1)), (0, 0, z), R)
        if i == 3: f = Cut(f, bx((.012, 0, z - .03), (.03, .03, .02), .002, (0, .5, 0)))
        solid(f, 'iron', 110, (-.05, -.05, z - .05), (.05, .05, z + .05), .0045, line=.6)
    return close('DChain')

# ---- one bazooka, dearer ones only in other metal; rocket, cursed bolt, old auger
METAL = [None, ('2d4a6e', '101a2a', '9fc4ea'), ('4a3560', '180f24', 'c3a0e6'), ('a87a24', '3a2208', 'ffe08a')]; GLOWC = ['ff9a3c', '4aa8ff', 'b45cff', 'ffc83c']; X = (0, math.pi / 2, 0)
def bazooka(k):
    old = dict(PAINT)
    if k: PAINT['iron'] = (*METAL[k], .32 if k == 3 else .36, 1, .35, 1); PAINT['brass'] = ('6a6f75', '1c1f23', 'dfe4e6', .3, 1, .4, 1) if k in (1, 2) else ('4a3018', '1c1008', 'e0a850', .34, 1, .4, 1)
    tubef = Cut(U(cy((.18, 0, .10), .138, .62, .008, X), cy((.18, 0, .10), .150, .30, .012, X), k=.004), cy((.8, 0, .10), .112, .3, .001, X)); seams = lambda P: np.min([np.abs(P[:, 0] - x) for x in (-.02, .38)], 0); solid(Line(tubef, seams, .006, .006), 'iron', 560, (-.5, -.2, -.1), (.85, .2, .3), .008)
    bell = Cut(U(cy((.80, 0, .10), .172, .085, .012, X, r2=.225), cy((.905, 0, .10), .240, .045, .016, X), k=.006), cy((.96, 0, .10), .165, .2, .001, X, r2=.19)); solid(bell, 'brass', 560, (.68, -.27, -.17), (.98, .27, .37), .008); solid(cy((.84, 0, .10), .19, .008, .002, X), 'black', 40, (.8, -.2, -.1), (.88, .2, .3), .009, line=0)
    rear = Cut(U(cy((-.50, 0, .10), .205, .10, .014, X, r2=.158), cy((-.60, 0, .10), .222, .028, .012, X), k=.006), cy((-.64, 0, .10), .150, .08, .001, X, r2=.13)); solid(rear, 'brass', 380, (-.66, -.25, -.15), (-.36, .25, .35), .008); solid(cy((-.585, 0, .10), .155, .008, .002, X), 'black', 40, (-.62, -.2, -.1), (-.55, .2, .3), .009, line=0)
    for x in (-.10, .47): solid(cy((x, 0, .10), .168, .030, .010, X), 'brass', 200, (x - .05, -.2, -.1), (x + .05, .2, .3), .007, hide=[tubef]); [rivet((x, math.cos(a) * .167, .10 + math.sin(a) * .167), (0, math.cos(a), math.sin(a)), .014) for a in [i * math.tau / 8 + .2 for i in range(8)]]
    for i in range(8): a = i * math.tau / 8 + .2; rivet((.907, math.cos(a) * .238, .10 + math.sin(a) * .238), (0, math.cos(a), math.sin(a)), .016)
    sl = cy((.18, 0, .10), .158, .13, .010, X); solid(lambda P: sl(P) - .004 * np.abs(np.sin((P[:, 0] + .1 * P[:, 2]) * 80)), 'leather', 380, (.02, -.2, -.1), (.34, .2, .3), .007, hide=[tubef]); solid(bx((0, 0, -.13), (.045, .036, .125), .016, (0, .2, 0)), 'leatherd', 110, (-.12, -.06, -.3), (.12, .06, .05), .007); solid(bx((.40, 0, -.11), (.040, .034, .105), .014), 'leatherd', 100, (.3, -.06, -.25), (.5, .06, .03), .007); solid(U(bx((.09, 0, -.075), (.055, .010, .010), .003), bx((.14, 0, -.05), (.010, .010, .03), .003)), 'iron', 60, (0, -.04, -.12), (.2, .04, .0), .007)
    solid(U(bx((.12, 0, .285), (.15, .026, .022), .008), bx((.22, 0, .305), (.018, .022, .03), .006), bx((.02, 0, .305), (.018, .022, .03), .006)), 'iron', 150, (-.1, -.06, .22), (.32, .06, .38), .007); solid(Cut(cy((.12, 0, .355), .050, .13, .010, X), cy((.27, 0, .355), .038, .04, .001, X), cy((-.02, 0, .355), .036, .04, .001, X)), 'brass', 230, (-.05, -.07, .28), (.28, .07, .43), .007)
    gl = lambda C, M, P, N: (C * 0 + rgb(GLOWC[k]), np.stack([M[:, 0] * 0 + .2, M[:, 1] * 0 + (2.6, 3.2, 3.3, 3.2)[k]], 1)); solid(cy((.225, 0, .355), .036, .006, .001, X), 'glass', 30, (.2, -.05, .3), (.25, .05, .4), .007, line=0, hook=gl)
    for s in (-1, 1): solid(cy((.62, s * .142, .10), .048, .020, .008, X90), 'brass', 100, (.55, s * .142 - .05, .03), (.69, s * .142 + .05, .17), .007); solid(cy((.62, s * .162, .10), .034, .006, .002, X90), 'glass', 40, (.57, s * .162 - .02, .05), (.67, s * .162 + .02, .15), .006, line=0, hook=gl)      # charge gauge, tells the rarity
    r = close('Bazooka' + (str(k) if k else ''), (k * 2, 0, -1.6)); PAINT.clear(); PAINT.update(old); return r
def rocket():
    solid(U(cy((0, 0, 0), .098, .17, .012, X), cy((.13, 0, 0), .110, .022, .008, X), cy((-.13, 0, 0), .106, .018, .006, X)), 'iron', 260, (-.2, -.14, -.14), (.2, .14, .14), .007); solid(U(cy((.27, 0, 0), .100, .115, .004, X, r2=.028), ell((.375, 0, 0), (.035, .030, .030)), k=.01), 'cloth', 200, (.14, -.13, -.13), (.42, .13, .13), .007, hook=lambda C, M, P, N: (mix(rgb('8e2b1c'), rgb('c9b99a'), (np.sin(P[:, 0] * 70) > .55)[:, None] * 1.) * (.6 + .5 * fbm(P, 20, 3))[:, None], M * A(.5, 1))); solid(cy((-.185, 0, 0), .060, .035, .006, X, r2=.08), 'brass', 110, (-.24, -.1, -.1), (-.13, .1, .1), .007); solid(cy((-.218, 0, 0), .048, .006, .001, X), 'glass', 30, (-.24, -.07, -.07), (-.2, .07, .07), .008, line=0)
    for i in range(4): a = i * math.pi / 2 + .4; R = rotm((a, 0, 0)); solid(bx(tuple(R @ A(-.15, 0, .125)), (.070, .009, .070), .006, (a, .25, 0)), 'iron', 40, (-.28, -.24, -.24), (-.02, .24, .24), .009)
    return close('Rocket', (8, 0, -1.6))
def doom():
    """The cursed bolt: a shard of black iron, split and burning red inside."""
    g = np.random.default_rng(21); core = ell((.03, 0, 0), (.37, .105, .105), cut=.22, n=16, seed=77, k=.004); sp = [rc((-.12 + .07 * i, 0, 0), (-.34 + .08 * i, math.cos(i * 2.4) * .19, math.sin(i * 2.4) * .19), .045, .004) for i in range(6)]; f = Disp(U(core, *sp, k=.03), 16, .02, 5); solid(f, 'iron', 700, (-.5, -.35, -.35), (.45, .35, .35), .009, hook=lambda C, M, P, N: (C * mix(rgb('4a4450'), rgb('17141c'), fbm(P, 12, 3)[:, None]) * 1.6, M))
    for i in range(7): a = i * math.tau / 7; crack(f, [(.27, math.cos(a) * .06, math.sin(a) * .06), (.10, math.cos(a + .3) * .13, math.sin(a + .3) * .13), (-.08, math.cos(a - .1) * .13, math.sin(a - .1) * .13), (-.24, math.cos(a + .2) * .08, math.sin(a + .2) * .08)], .017, 80 + i, 4)
    solid(tor((0, 0, 0), .235, .021, X90), 'iron', 320, (-.29, -.05, -.29), (.29, .05, .29), .009); q = [(math.sin(i * math.tau / 5) * .228, 0, math.cos(i * math.tau / 5) * .228) for i in range(5)]
    for i in range(5):
        for y in (-1, 1): m_ = [(q[i][k] + q[(i + 2) % 5][k]) / 2 for k in range(3)]; tube([q[i], (m_[0], y * .125, m_[2]), q[(i + 2) % 5]], [.008, .011, .008], 'ember', 5, line=0, hook=lambda C, M, P, N: (C * 0 + rgb('b07cff'), M * 0 + A(.3, 2.95)))
    def violet(h):
        def f_(C, M, P, N): c, m = h(C, M, P, N); return mix(rgb('0d0812'), mix(rgb('8a3cf0'), rgb('cda6ff'), ss(2.2, 3.8, m[:, 1])[:, None]), ss(.2, 1.2, m[:, 1])[:, None]), m
        return f_
    for p in CURP[1:8]: p.hook = violet(p.hook)
    return close('DoomBolt', (12, 0, -1.6))
def drill():
    def auger(P):
        x = P[:, 0]; r = np.sqrt(P[:, 1] ** 2 + P[:, 2] ** 2); a = np.arctan2(P[:, 2], P[:, 1]) / math.tau; R0 = np.clip(.50 * (1.27 - x) / 1.25, .015, .55); t = x / .235 - a; w = np.abs(t - np.round(t)) * .235; blade = np.maximum(w - (.012 + .05 * np.clip((R0 - r) / np.maximum(R0, .05), 0, 1)), r - R0 - .055 * np.clip(R0 * 3, .3, 1)); return np.maximum(smin(r - R0 * .70, blade * .7, .03), np.maximum(-x, x - 1.27)) * .8
    solid(auger, 'steel', 1500, (-.05, -.62, -.62), (1.32, .62, .62), .014); solid(U(cy((-.07, 0, 0), .54, .075, .022, X), cy((-.18, 0, 0), .40, .06, .02, X), k=.01), 'iron', 300, (-.28, -.6, -.6), (.05, .6, .6), .014); return close('Drill', (9.6, 0, -1.6))

PARTS = dict(DHead=head, DJaw=jaw, DChest=chest, DPelvis=pelvis, DArm=arm, DDrape=drape, DFore=fore, DHand=hand, DThigh=thigh, DShin=shin, DCannon=cannon, DHoof=hoof, DCape=cape, DClothF=clothf, DClothB=clothb, DTail=tail, DChain=chain); TWICE = ('DArm', 'DFore', 'DHand', 'DThigh', 'DShin', 'DCannon', 'DHoof')
def two(a, c, l1, l2, pole):
    """Joint between a and c for a limb with two bones, bent towards the pole."""
    a, c, pole = Vector(a), Vector(c), Vector(pole); d = c - a; L = min(max(d.length, abs(l1 - l2) + .01), l1 + l2 - .002); d.normalize(); x = (l1 * l1 - l2 * l2 + L * L) / (2 * L); p = pole - d * pole.dot(d); p.normalize(); return a + d * x + p * math.sqrt(max(0, l1 * l1 - x * x)), a + d * L
def pose(parts, P=None):
    """Places copies of the parts in a standing pose (previews and portrait). HeroView.cs has the live version."""
    P = dict(dict(lean=.42, head=(0, .20, 0), jaw=.10, near=(.20, -.42, .80), far=(.36, .30, .86), hn=(0, .3, 0), hf=(0, .1, 0), cape=.0), **(P or {})); from mathutils import Matrix, Euler; out = []
    def put(n, p, z=None, x=(1, 0, 0), m=1, R=None):
        """z = the direction the part hangs, x = roughly where its front looks."""
        if R is None: k = -Vector(z).normalized(); f = Vector(x); f = (f - k * f.dot(k)).normalized(); s = k.cross(f); R = Matrix((f, s, k)).transposed()
        else: R = Euler(R).to_matrix()
        o = bpy.data.objects.new(n + '_v', parts[n].data); sc.collection.objects.link(o); o.matrix_world = Matrix.Translation(Vector(p)) @ R.to_4x4() @ Matrix.Diagonal((1, m, 1, 1)); out.append(o); return o.matrix_world
    ch = Matrix.Translation((-.03, 0, .86)) @ Euler((0, P['lean'], 0)).to_matrix().to_4x4(); put('DPelvis', (-.03, 0, .80), R=(0, .12, 0)); put('DChest', ch.translation, R=(0, P['lean'], 0)); nk = ch @ Vector((.125, 0, .485)); hm = put('DHead', nk, R=P['head']); j = hm @ Vector((-.005, 0, .008)); put('DJaw', j, R=(P['head'][0], P['head'][1] + P['jaw'], P['head'][2])); put('DChain', ch @ Vector((.190, 0, .345)), (0, 0, -1)); put('DCape', ch @ Vector((-.185, -.03, .40)), (-.25, 0, -1)); put('DClothF', (.135, 0, .80), (.05, 0, -1)); put('DClothB', (-.18, 0, .79), (-.15, 0, -1)); put('DTail', (-.15, .02, .76), (-1, .35, -.55), (0, 0, 1))
    for m, hip, hf, cn in ((1, (-.03, -.115, .76), (.16, -.20, .092), (-.42, 0, 1)), (-1, (-.03, .115, .76), (-.12, .19, .092), (-.52, 0, 1))): hock = Vector(hf) + Vector(cn).normalized() * .22; kn, hk = two(hip, hock, .29, .32, (1, -.25 * m, .1)); put('DThigh', hip, kn - Vector(hip), m=m); put('DShin', kn, hk - kn, m=m); put('DCannon', hk, Vector(hf) - hk, m=m); put('DHoof', hf, R=(0, 0, -.22 * m), m=m)
    for m, wr, hr in ((1, P['near'], P['hn']), (-1, P['far'], P['hf'])): sh = ch @ Vector((.0, -.265 * m, .365)); el, w = two(sh, wr, .27, .28, (-.6, -.7 * m, -.35)); put('DArm', sh, el - sh, m=m); m == 1 and put('DDrape', sh, el - sh, m=m); put('DFore', el, w - el, m=m); put('DHand', w, R=hr, m=m)
    return out
if __name__ == '__main__':
    made = {n: f() for n, f in PARTS.items()}
    for i, o in enumerate(made.values()): o.location = (i * .6, 0, 0)
    for k in range(4): bazooka(k)
    rocket(); doom(); drill(); print('HERO TRIS', sum(len(o.data.polygons) * (2 if n in TWICE else 1) for n, o in made.items())); export()

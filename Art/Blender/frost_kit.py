# The sculpting tools of the ice sorceress: a copy of the first half of m_hero.py, so that the devil can change without breaking her.
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy; sys.path.append(os.path.join(bpy.utils.resource_path('LOCAL'), 'python/lib/python%d.%d/site-packages' % sys.version_info[:2]))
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
# The evening sun of the game is about twice as strong as white paint can bear: skin, hair and fur are darker and richer in contrast there than in the portraits
GRADE = {'pelt': ((.60, .66, .77), 1.7), 'skin': ((.80, .79, .84), 1.4), 'hair': ((.73, .78, .86), 1.7), 'fur': ((.66, .71, .80), 1.9)}
def grade(p):
    if HI or p.m not in GRADE: return
    k, e = GRADE[p.m]; dull = (p.M[:, 1] < 1.2)[:, None]; p.C[:, :3] = np.where(dull, A(*k) * (np.clip(p.C[:, :3], 0, 1) / .92) ** e, p.C[:, :3])
def close(name, loc=(0, 0, 0), extra=None):
    if os.environ.get('SIZES'): print('  SIZES', name, sorted([(len(p.T), p.m) for p in CURP], reverse=True)[:14], len(CURP))
    """Paints and joins the pieces made since the last call into one mesh."""
    fs = [p.f for p in CURP if p.f] + ([extra] if extra else []); scene = U(*fs) if fs else None; T, k = [], 0
    for p in CURP: paint(p, scene); grade(p); T.append(p.T + k); k += len(p.V)
    V, N, C, M = [np.concatenate([getattr(p, a) for p in CURP]) for a in 'VNCM']; L = np.concatenate([np.tile(A(p.line, 2 if p.mark else 1 if p.m == 'fur' else .5 if p.m in ('cloth', 'wrap') else 0), (len(p.V), 1)) for p in CURP]); T = np.concatenate(T); T = T[ln(np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]])) > 1e-9]; CURP.clear()
    me = bpy.data.meshes.new(name); me.from_pydata(V.tolist(), [], T.tolist()); li = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', li)
    for uvn, D in (('Line', L), ('Mat', np.stack([2 + np.clip(M[:, 0], .03, 1), M[:, 1]], 1))): me.uv_layers.new(name=uvn).data.foreach_set('uv', D[li].astype(F).ravel())
    me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER').data.foreach_set('color', C[li].ravel()); me.polygons.foreach_set('use_smooth', np.ones(len(me.polygons), bool)); me.update(); me.normals_split_custom_set_from_vertices(N.astype(float).tolist())
    o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); o.location = loc; print('PART', name, len(T)); return o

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

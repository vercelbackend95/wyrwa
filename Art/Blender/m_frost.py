# blender -b --factory-startup -t 4 -P m_frost.py -- [preview.png]          (or: python m_frost.py -P m_frost.py -- , with the bpy package)
# The ice sorceress, and everything she makes out of ice: spears, icicles, wall crystals, the block round a frozen hero.
# Her face, hands and figure start from a real human body (frost_body.npz: the MakeHuman base mesh, CC0, shaped by frost_body.py); hair, crown, clothes and ice are sculpted onto it with frost_kit.py.
# Joints sit at the origin, she faces +X, limbs, cloth and the braid hang down -Z. The near arm is made of ice, so it is a part of its own; the other limbs are modelled on the right side only.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import frost_kit as H
from frost_kit import *
PAINT.update({
    'skin': ('ecd9d2', 'a98a92', 'fff4ee', .40, 0, .0, .0), 'hair': ('dfe6ea', '7f8fa0', 'ffffff', .42, 0, .25, .3), 'night': ('28304a', '0b0e18', '5d6a8c', .62, 0, .30, .55), 'leatherk': ('20242f', '07080c', '59637a', .42, 0, .30, .7),
    'dark': ('232838', '0a0c13', '5b667f', .6, 0, .3, .5), 'silver': ('c3ccd6', '4a5563', 'ffffff', .26, .92, .2, 1.0), 'pelt': ('dde4e7', '8391a0', 'ffffff', .9, 0, .4, .4),
    'ice': ('a9dedb', '3f8088', 'f4ffff', .10, 2.30, .55, .9), 'deep': ('5fb0b0', '1f5560', 'd9fbf8', .12, 2.24, .6, .8), 'light': ('d8fff8', 'a6f0e6', 'ffffff', .1, 3.6, .05, 0), 'stoneice': ('9fe6ea', '4fb4c2', 'e6fffc', .07, 2.7, .1, 0)})
def sol(f, m, tris, *a, **k): return H.solid(f, m, tris / 1.6, *a, **k)
def solid(f, m, tris, *a, face=False, **k): return H.solid(f, m, tris * (1 if face else .42), *a, **k)
def crystal(a, b, r, sides=5, m='ice', girth=.62, seed=1, line=.6, flat=1, root=.25, waist=.72, up=(0, 0, 1), **kw):
    """One crystal with hard flat faces, from a to b: thin at the root, widest at girth, then a point that is not quite in the middle."""
    g = np.random.default_rng(seed); a, b = np.array(a, F), np.array(b, F); d = unit(b - a); s = np.cross(d, A(*up)); s = unit(s if ln(s) > .05 else np.cross(d, A(1, .2, 0))); w = np.cross(s, d); off = g.random() * 6; rings = []
    for t, k in ((0, waist), (girth * root + .02, waist + (1 - waist) * .7), (girth, 1)):
        rings.append([a + (b - a) * (t + g.normal(0, .02) * (t > 0)) + (s * math.cos(off + j * math.tau / sides + g.normal(0, .06)) + w * flat * math.sin(off + j * math.tau / sides)) * r * k * (1 + g.normal(0, .06)) for j in range(sides)])
    tip = b + (s * g.normal(0, .2) + w * g.normal(0, .2)) * r; V, N, T, al = [], [], [], []
    def face(p, q):
        n = unit(np.cross(p[1] - p[0], p[2] - p[0])); c = sum(p) / len(p); ax = a + d * float((c - a) @ d)
        if n @ (c - ax) < 0: n = -n; p = p[::-1]; q = q[::-1]
        k = len(V); V.extend(p); N.extend([n] * len(p)); al.extend(q); T.extend([(k, k + i, k + i + 1) for i in range(1, len(p) - 1)])
    for j in range(sides):
        k = (j + 1) % sides
        for i in range(2): face([rings[i][j], rings[i][k], rings[i + 1][k], rings[i + 1][j]], [(0, .3, .7)[i]] * 2 + [(0, .3, .7)[i + 1]] * 2)
        face([rings[2][j], rings[2][k], tip], [.7, .7, 1])
    al = np.array(al, F); tone = np.repeat(g.random(len(V) // 3 + 3), 3)[:len(V)].astype(F)
    def hook(C, M, P, N_): f = np.abs(N_ @ unit(A(.4, -.5, .75))); c = mix(C, rgb('eafffb'), (np.clip(al * .55 + f * .35 - .15, 0, .85))[:, None]); return c * (.80 + .30 * f)[:, None], M
    return add(Piece(np.array(V, F), np.array(T), np.array(N, F), m, None, line), hook=kw.pop('hook', hook), **kw)
def cluster(at, n, L, r, d=(0, 0, 1), spread=.6, seed=1, **kw):
    g = np.random.default_rng(seed); d = unit(A(*d)); at = A(*at)
    for i in range(n): v = unit(d + g.normal(0, spread, 3) * (i > 0)); l = L * (1 if i == 0 else .35 + .5 * g.random()); crystal(at - v * r * .5, at + v * l, r * (1 if i == 0 else .5 + .35 * g.random()), 5, seed=seed * 31 + i, **kw)
FURLIFT = .5
def fur(src, count, *a, **k): return H.fur(src, count, *a, **k)

# ---- the body: a distance field made from the human mesh, so that clothes, hair and ice can be grown on it
BODY = np.load(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'frost_body.npz')); BV, BQ = BODY['V'], BODY['Q']; JOINT = dict(zip(BODY['jn'], BODY['jp'])); EYES = BODY['eyes']
def field(keep, h, band=12):
    """Distance field of the part of the body for which keep(vertices) is true. Cut ends are closed with a fan."""
    k = keep(BV); Q = BQ[k[BQ].all(1)]; V = BV; e = {}
    T = np.concatenate([Q[:, [0, 1, 2]], Q[Q[:, 2] != Q[:, 3]][:, [0, 2, 3]]]); used = np.unique(T); re = np.full(len(V), -1); re[used] = np.arange(len(used)); V, T = V[used], re[T]
    for t in T:
        for a, b in ((t[0], t[1]), (t[1], t[2]), (t[2], t[0])): e[(a, b)] = 1
    nx = {}; [nx.setdefault(b, a) for a, b in e if (b, a) not in e]; caps, V = [], list(V)
    while nx:
        s = next(iter(nx)); loop = [s]
        while loop[-1] in nx: loop.append(nx.pop(loop[-1]))
        c = len(V); V.append(np.mean([V[i] for i in set(loop)], 0)); caps += [(loop[i], loop[i + 1], c) for i in range(len(loop) - 1)]
    T = np.concatenate([T, np.array(caps, T.dtype)]) if caps else T; g = openvdb.FloatGrid.createLevelSetFromPolygons(np.array(V, F), triangles=T.astype(np.uint32), transform=openvdb.createLinearTransform(voxelSize=h), halfWidth=float(band))
    bb = g.evalActiveVoxelBoundingBox(); lo = np.array(bb[0]) - 1; n = np.array(bb[1]) - lo + 2; a = np.zeros(n, F); g.copyToArray(a, ijk=tuple(int(x) for x in lo)); L = lo * h
    def f(P):
        q = (P - L) / h; c = np.clip(q, 0, n - 1.001); i = c.astype(np.int64); t = (c - i).astype(F); r = 0
        for x in (0, 1):
            for y in (0, 1):
                wx = (t[:, 0] if x else 1 - t[:, 0]) * (t[:, 1] if y else 1 - t[:, 1]); r = r + wx * (a[i[:, 0] + x, i[:, 1] + y, i[:, 2]] * (1 - t[:, 2]) + a[i[:, 0] + x, i[:, 1] + y, i[:, 2] + 1] * t[:, 2])
        return (r + ln((q - c) * h) * (np.abs(q - c).max(1) > 1e-4)).astype(F)
    return f
def frame(z, x): z = unit(np.array(z, F)); x = np.array(x, F); x = unit(x - z * (x @ z)); return np.stack([x, np.cross(z, x), z], 1)
def local(f, o, R=None):
    """The field seen from a joint: a point p of the part is o + R p of the body."""
    o = np.array(o, F); return (lambda P: f(P + o)) if R is None else (lambda P: f((P @ R.T + o).astype(F)))
NECK = JOINT['neck']; SPINE = A(.017, 0, .116); HIPS = A(.017, 0, .056); SH, EL, WR = JOINT['r-shoulder'], JOINT['r-elbow'], JOINT['r-hand']
RA = frame(SH - EL, (1, 0, 0)); RF = frame(EL - WR, (1, 0, 0)); fx = unit(JOINT['r-finger-3-1'] - WR); RH = frame(unit(np.cross(fx, np.cross(JOINT['r-finger-1-4'] - WR, fx))), fx); RH = np.stack([fx, np.cross(RH[:, 2], fx), RH[:, 2]], 1).astype(F)
_all = field(lambda V: V[:, 2] < 9, .0035 if HI else .004, 14); _head = field(lambda V: V[:, 2] > .50, .0012 if HI else .0016, 22 if HI else 17); _hand = field(lambda V: (V[:, 1] < -.36) & (V[:, 2] < .24), .0012 if HI else .0016, 14)
bodyC, bodyP, bodyH, handR = local(_all, SPINE), local(_all, HIPS), local(_head, NECK), local(_hand, WR, RH)

HEAD = 1.17                                                                     # FrostView.HeadSize
def neckfit(P): return P * mix(1 / HEAD, 1, ss(-.006, .062, P[..., 2]))[..., None]
def spline(p, n):
    """Smooth curve through the points."""
    p = np.array(p, float); p = np.concatenate([[2 * p[0] - p[1]], p, [2 * p[-1] - p[-2]]]); t = np.linspace(0, len(p) - 3 - 1e-6, n); i = t.astype(int); u = (t - i)[:, None]; a, b, c, d = p[i], p[i + 1], p[i + 2], p[i + 3]
    return (.5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u ** 2 + (3 * b - a - 3 * c + d) * u ** 3)).astype(F)
def lock(pts, w, flat=.42, up=(0, 1, 0), n=None, sides=6, ends=(.35, .06), ridges=4, seed=1, m='hair', tone=1, ice=None, wave=0, line=.5, normal=None):
    """One lock of hair: a flat tapering bundle with strands combed into it. normal(p) says which way its flat side looks."""
    n = n or max(6, len(pts) * 3); n, sides = (n * 4, sides * 5) if HI else (n, sides); c = spline(pts, n).astype(float); t = np.linspace(0, 1, n); tg = unit(np.gradient(c, axis=0)); r = w * np.interp(t, (0, .22, .6, 1), (ends[0], 1, .82, ends[1])); V, N, al, ro = [], [], [], []; g = np.random.default_rng(seed); ph = g.random() * 6
    for i in range(n):
        k = np.array(normal(c[i]) if normal else up, float); k = k - tg[i] * (k @ tg[i]); k = k / (np.linalg.norm(k) + 1e-9); s = np.cross(tg[i], k)
        for j in range(sides):
            a = j / sides * math.tau; q = 1 + (.13 if HI else .0) * math.sin(a * ridges * 2 + ph + t[i] * 3) + (.05 if HI else 0) * math.sin(a * ridges * 5 + ph * 2 - t[i] * 2); x, y = math.cos(a), math.sin(a) * flat; V.append(c[i] + (s * x + k * y) * r[i] * q); N.append(s * x * flat + k * math.sin(a)); al.append(t[i]); ro.append(a)
    T = []
    for i in range(n - 1):
        for j in range(sides): a, b = i * sides + j, i * sides + (j + 1) % sides; T += [(a, a + sides, b), (b, a + sides, b + sides)]
    V.append(c[-1] + tg[-1] * w * .5); N.append(tg[-1]); al.append(1); ro.append(0); k = (n - 1) * sides; T += [(k + j, len(V) - 1, k + (j + 1) % sides) for j in range(sides)]; V, N, T, al, ro = np.array(V, F), unit(np.array(N, F)), np.array(T), np.array(al, F), np.array(ro, F)
    if HI:                                                                        # true normals of the combed surface
        fn = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); vn_ = np.zeros_like(V); [np.add.at(vn_, T[:, q], fn) for q in range(3)]; vn_ = unit(vn_); N = np.where(((vn_ * N).sum(1) < 0)[:, None], -vn_, vn_)
    jit = .90 + .20 * g.random()
    def hook(C, M, P, N_):
        st = .5 + .5 * np.sin(ro * ridges * 2 + ph + al * 3); fine = .5 + .5 * np.sin(ro * 23 + ph * 3 + 4 * np.sin(al * 5 + ph)); v = (.66 + .26 * st + (.12 * fine if HI else .06)) * jit * tone * (.62 + .38 * ss(0, .16, al)); C = mix(rgb('8796ab'), rgb('f3f6f7'), np.clip(v, 0, 1)[:, None] ** 1.2)
        if ice is not None: k = ice(P, al)[:, None]; C = mix(C, rgb('9fe3e4'), k * .8)
        return C, np.stack([np.full(len(P), .38, F), np.zeros(len(P), F)], 1)
    return add(Piece(V, T, N, m, None, line if HI else line * .3), hook=hook)
def wire(pts, r, m='silver', sides=5, line=.3, n=None, **kw):
    """Thin metal: silver borders, filigree. In the game three-sided, with exactly n rings."""
    n = n or (len(pts) * (6 if HI else 2)); c = spline(pts, n) if len(pts) > 2 else np.array(pts, F); n = len(c); k = 8 if HI else 3; w = np.full(n, r, F) if np.isscalar(r) else np.interp(np.linspace(0, 1, n), np.linspace(0, 1, len(r)), r); w = w * (1 if HI else 1.25); tg = unit(np.gradient(c, axis=0)); V, N, T = [], [], []; u = None
    for i in range(n):
        u = np.cross(tg[i], A(.31, .52, .79)) if u is None else u - tg[i] * (u @ tg[i]); u = unit(u); q = np.cross(tg[i], u)
        for j in range(k): a = j / k * math.tau; d = u * math.cos(a) + q * math.sin(a); V.append(c[i] + d * w[i]); N.append(d)
    T = [t for i in range(n - 1) for j in range(k) for t in ((i * k + j, (i + 1) * k + j, i * k + (j + 1) % k), (i * k + (j + 1) % k, (i + 1) * k + j, (i + 1) * k + (j + 1) % k))]; return add(Piece(np.array(V, F), np.array(T), np.array(N, F), m, None, line), **kw)
def onto(f, pts, lift=0): return [stick(Grow(f, lift), p)[0] for p in pts]
def gem(p, n, r, h=None, m='stoneice', seed=1, sides=6): p, n = A(*p), unit(A(*n)); return crystal(p - n * r * .3, p + n * (h or r * 1.1), r, sides, m, seed=seed, girth=.35, line=0)

# ---- head: origin at the neck joint
def eye(s):
    """Eyeball in rings round the line of sight, so that iris and pupil have clean edges."""
    e = EYES[0 if s < 0 else 1]; c = e[:3] - NECK; r = float(e[3]) * .995; d = unit(A(1, s * .06 - .10, -.015)); a = unit(np.cross(A(0, 0, 1), d)); b = np.cross(d, a); k = 40 if HI else 14
    R = (0, .05, .150, .170, .21, .29, .38, .445, .475, .505, .54, .8, 1.25) if HI else (0, .160, .175, .30, .445, .50, .8, 1.25); V, N, C, G = [], [], [], []; pal = [rgb(x) for x in ('04070b', '04070b', 'aef3ee', '7fdfe0', '2b8b9c', '0e2f3d', 'dfe3e6', 'b9b6c0')]
    for t in R:
        for j in range(k):
            x = j / k * math.tau; n = d * math.cos(t) + (a * math.cos(x) + b * math.sin(x)) * math.sin(t); V.append(c + n * r * (1 + .045 * max(0, 1 - (t / .5) ** 2))); N.append(n); ray = .5 + .5 * math.sin(x * 17) * math.sin(x * 7 + 1)
            if t < .168: q, w = pal[0], 0
            elif t < .46: u = (t - .168) / .28; q = mix(mix(pal[4], pal[2], min(1, .35 + u * 1.8)), pal[4], min(1, max(0, u - .35) * 1.5 * (.6 + .6 * ray))); w = 2.55 - .35 * u
            elif t < .51: q, w = pal[5], 0
            else: q, w = mix(pal[6], pal[7], (t - .5)), 0
            if math.sin(x) > 0 and t > .2: q = q * (1 - .55 * math.sin(x) * min(1, t / .45))          # shade of the upper lid
            C.append(q); G.append(w)
    T = [(i * k + j, i * k + (j + 1) % k, (i + 1) * k + j) for i in range(len(R) - 1) for j in range(k)] + [(i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j) for i in range(len(R) - 1) for j in range(k)]; C, G = np.array(C, F), np.array(G, F)
    add(Piece(np.array(V, F), np.array(T), np.array(N, F), 'skin', None, 0), hook=lambda *_: (C, np.stack([np.full(len(C), .06, F), G], 1)))
def lids(s, n):
    """The two edges of the eyelids, found by looking out from the middle of the eye."""
    e = EYES[0 if s < 0 else 1]; c = e[:3] - NECK; r = float(e[3]); up, lo = [], []; ph = np.linspace(-1.05, 1.05, 90); th = np.linspace(-.9, .9, 361); D = lambda p, t: np.stack([np.cos(p) * np.cos(t), np.sin(p) * np.cos(t), np.sin(t)], -1).astype(F)
    for p in ph:
        d = D(p, th); q = bodyH((c + d * (r + .0016)).astype(F)); fr = q > .0002; m = np.where(fr & (np.abs(th) < .5))[0]
        if len(m) < 5: continue
        z = m[len(m) // 2]; a = z; b = z
        while a > 0 and fr[a - 1]: a -= 1
        while b < 360 and fr[b + 1]: b += 1
        if b - a > 200: continue
        up.append(c + d[b] * (r + .0022)); lo.append(c + d[a] * (r + .0022))
    up, lo = np.array(up), np.array(lo); out = np.argsort(up[:, 1] * s); up, lo = up[out], lo[out]; sm = lambda q: spline(q[np.linspace(0, len(q) - 1, 9).astype(int)], n); return sm(up), sm(lo)           # from the inner corner to the outer one
def lipshade(P):
    """How much a point belongs to the lips; the dark line between them."""
    y = np.abs(P[:, 1] - .0003); z = P[:, 2] + NECK[2]; u = np.clip(y / .0222, 0, 1); mid = .6293 + .0006 * u; top = mid + (.0116 - .0012 * np.exp(-(y / .0028) ** 2)) * (1 - u ** 1.7) + .0004; bot = mid - .0136 * (1 - u ** 2.3) ** .9 - .0002; d = np.minimum(top - z, z - bot); on_ = (P[:, 0] > .118) * (y < .0226); return ss(-.0006, .0006, d) * on_, np.exp(-((z - mid) / .0011) ** 2) * on_
def face():
    k = BV[:, 2] > .530; c = BV[BQ].mean(1); keep = k[BQ].all(1) & ~((np.abs(c[:, 1]) < .0262) & (c[:, 0] < .121) & (c[:, 0] > .02) & (c[:, 2] > .615) & (c[:, 2] < .650)); inner = np.linalg.norm(c[:, None] - EYES[None, :, :3], axis=2).min(1) < EYES[0, 3] * .97; ear = (np.abs(c[:, 1]) > .0655) & (c[:, 0] > -.005) & (c[:, 0] < .058) & (c[:, 2] > .635) & (c[:, 2] < .725); Q = BQ[keep & ~inner & ~ear]; u = np.unique(Q); re = np.full(len(BV), -1); re[u] = np.arange(len(u))
    me = bpy.data.meshes.new('f'); me.from_pydata((BV[u] - NECK).tolist(), [], [list(dict.fromkeys(q)) for q in re[Q].tolist()]); o = bpy.data.objects.new('f', me); sc.collection.objects.link(o)
    def take(lv, ratio=1):
        o.modifiers.clear()
        if lv: s = o.modifiers.new('s', 'SUBSURF'); s.levels = lv
        if ratio < 1: d = o.modifiers.new('d', 'DECIMATE'); d.ratio = ratio;
        bpy.context.view_layer.update(); m = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); m.calc_loop_triangles(); return np.array([v.co[:] for v in m.vertices], F), np.array([t.vertices[:] for t in m.loop_triangles]), np.array([v.normal[:] for v in m.vertices], F)
    if HI: V, T, N = take(2)
    else:
        V, T, N = take(0); V, T, _ = take(0, 3000 / len(T)); print('  FACE', len(T))
        N = normals(bodyH, V, .0016)
    bpy.data.objects.remove(o); cc = V[T].mean(1); hair_ = (hairline(cc) < -.016) | ((cc[:, 2] > .19) & (hairline(cc) < -.012)); T = T[~hair_]; used = np.unique(T); re = np.full(len(V), -1); re[used] = np.arange(len(used)); V, N, T = V[used], N[used], re[T]
    L = {s: lids(s, 40) for s in (-1, 1)}; low = V[:, 2] < .075; V0 = V; V = np.where(low[:, None], neckfit(V) - N * (.0016 * ss(.02, -.01, V[:, 2]))[:, None], V)          # the game shows her head larger than life; the neck goes back to its own size where it meets the chest
    def coat(C, M, P, N_):
        Z = P[:, 2] + NECK[2]; y = np.abs(P[:, 1]); C = np.ones((len(P), 1), F) * rgb('ecd8d1'); ao = np.ones(len(P), F)
        for h, w in ((.004, .28), (.012, .30), (.03, .28)): ao *= 1 - w * np.clip(1 - bodyH(V0 + N_ * h) / h, 0, 1)
        C = C * mix(rgb('8c6470'), rgb('ffffff'), np.clip(ao, 0, 1)[:, None]); C = mix(C, rgb('d9a09f'), (np.exp(-(((P[:, 0] - .098) / .030) ** 2 + ((y - .050) / .020) ** 2 + ((Z - .662) / .013) ** 2)) * .50)[:, None])          # warmth on the cheekbones, cool shade under them
        C = mix(C, rgb('ad98a8'), (np.exp(-(((y - .052) / .016) ** 2 + ((Z - .636 - .35 * (y - .05)) / .011) ** 2)) * (P[:, 0] > .03) * .40)[:, None]); C = mix(C, rgb('e0aba8'), (np.exp(-((P[:, 1] / .010) ** 2 + ((Z - .661) / .008) ** 2)) * (P[:, 0] > .14) * .30)[:, None]); C = C * (.985 + .03 * fbm(P, 160, 3))[:, None]
        for s in (-1, 1):                                                         # smoky eyes, drawn out towards the temples
            up, lo = L[s]; q = P[:, None] - up[None]; du = np.sqrt((q ** 2).sum(2)).min(1); dl = np.sqrt(((P[:, None] - lo[None]) ** 2).sum(2)).min(1); mu = up.mean(0); a = P[:, 2] - (mu[2] - .001); smoke = np.exp(-(du / .0062) ** 2) * ss(-.004, .002, a); w0, w1 = up[-1], up[-1] + A(-.016, s * .012, .0105); wd = w1 - w0; h_ = np.clip((P - w0) @ wd / (wd @ wd), 0, 1); wing = np.exp(-(ln(P - w0 - h_[:, None] * wd) / (.0050 * (1.15 - h_))) ** 2)
            C = mix(C, rgb('4a3a58'), np.clip(np.maximum(smoke * .92, wing * .72), 0, 1)[:, None]); C = mix(C, rgb('5b4660'), (np.exp(-(dl / .0030) ** 2) * .62)[:, None]); C = mix(C, rgb('17131d'), (np.maximum(np.exp(-(du / .0013) ** 2), np.exp(-(dl / .0009) ** 2) * .8))[:, None])
            hl = np.exp(-((P[:, 1] - s * .0420) / .010) ** 2 - ((Z - .7015) / .0022) ** 2) * (P[:, 0] > .08); C = mix(C, rgb('fff6f2'), (hl * .5)[:, None])
        l, seam = lipshade(P); lip = mix(rgb('86405a' if HI else 'a23a5e'), rgb('b0687c' if HI else 'd0708e'), np.exp(-((Z - .6232) / .0035) ** 2 - (P[:, 1] / .010) ** 2)[:, None]); C = mix(C, lip * np.clip(ao * 1.1, .4, 1)[:, None], (l * .95)[:, None]); C = mix(C, rgb('2c0d1b' if HI else '5a2338'), (seam * .85)[:, None])
        no = np.exp(-(((y - .0068) / .0028) ** 2 + ((Z - .6552) / .0022) ** 2)) * (P[:, 0] > .128); C = mix(C, rgb('5c3640'), (no * .75)[:, None])
        fz = ss(.0, -.11, P[:, 1] + (fbm(P, 50, 4) - .5) * .07) * ss(.625, .56, Z); C = mix(C, rgb('bfeeee'), (fz * .6)[:, None])          # frost creeps up her neck from the arm of ice
        ro = np.full(len(P), .44, F); ro = mix(ro, .22, l); ro = mix(ro, .30, np.exp(-(du / .008) ** 2)); return C, np.stack([ro, np.zeros(len(P), F)], 1)
    add(Piece(V, T, N, 'skin', None, .8 if HI else .5), hook=coat); return L
def hairline(P):
    """Below zero where hair grows on her head: high forehead with a slight peak, back over the ears, down to the nape."""
    y = np.abs(P[:, 1]); x, z = P[:, 0], P[:, 2] + NECK[2]; a = np.arctan2(y, x - .035); line_ = np.interp(a, (0, .12, .45, .80, 1.10, 1.32, 1.5, 1.72, 2.0, 2.5, 3.2), (.7590, .7625, .7640, .7470, .7240, .7010, .6960, .7060, .670, .632, .620)); return line_ - z
def brow(s):
    e = [(.0105, .7025), (.020, .7068), (.032, .7112), (.044, .7138), (.0535, .7105), (.0600, .7035)]; p = spline([(0, s * y, z) for y, z in e], 40 if HI else 12); q = []
    for x in p: a, _ = on(bodyH, (.25, x[1], x[2] - NECK[2]), (-1, 0, 0)); q.append(a)
    q = np.array(q); n = normals(bodyH, q, .003); t = np.linspace(0, 1, len(q)); w = np.interp(t, (0, .12, .55, 1), (.0013, .0023, .0018, .0003)); col = lambda C, M, P, N: (np.ones((len(P), 1), F) * rgb('7d7c8c' if HI else '4b4a60') * (.85 + .3 * fbm(P, 300, 1))[:, None], M * 0 + A(.6, 0))
    if HI: tube([tuple(a + b * .0001) for a, b in zip(q, n)], w, 'black', 5, .38, line=0, up=(1, 0, 0), hook=col)
    else: j = [0, 2, 4, 6, 8, 11]; wire((q + n * .0002)[j], list(w[j] * 1.15), 'black', n=6, line=0, hook=col)
    if HI:
        g = np.random.default_rng(5 + s)
        for i in range(170): j = int(g.random() * (len(q) - 6)); o_ = q[j] + n[j] * .0006 + A(0, 0, g.normal(0, .55)) * w[j]; d = unit(q[j + 5] - q[j]) + A(0, 0, .9 * (1 - t[j]) - .12) ; tube([tuple(o_), tuple(o_ + unit(d) * .0032 + n[j] * .0007), tuple(o_ + unit(d + A(0, 0, -.25)) * .0062 + n[j] * .0004)], [.00022, .00019, .00004], 'black', 3, line=0, hook=lambda C, M, P, N: (np.ones((len(P), 1), F) * rgb('9fa2b0'), M * 0 + A(.6, 0)))
def lashes(L, s):
    up, lo = L[s]; blk = lambda C, M, P, N: (np.ones((len(P), 1), F) * rgb('100d14'), M * 0 + A(.45, 0)); tail = up[-1] + A(-.0085, s * .0062, .0052); k = np.array([*up[2:], tail]); n = len(k); t = np.linspace(0, 1, n); i = np.arange(n) if HI else np.linspace(0, n - 1, 8).astype(int); (tube if HI else lambda p, r, m, a, b, **k: wire(p, list(r), m, n=8, **k))([tuple(k[j] + A(.0007, 0, .0004)) for j in i], np.interp(t[i], (0, .3, .85, 1), (.0005, .0011, .0014, .0002)), 'black', 4, .8, line=0, hook=blk)
    c = EYES[0 if s < 0 else 1][:3] - NECK; m = 26 if HI else 5
    for j in range(m):
        u = .22 + .78 * j / (m - 1); p = up[int(u * (len(up) - 1))]; d = unit(p - c); l = (.0046 + .0052 * u) * (1 if HI else 1.1); sw = A(0, s * (u - .35) * .9, 0); (tube if HI else lambda p, r, m, a, **k: wire(p, r, m, n=3, **k))([tuple(p), tuple(p + unit(d + sw + A(0, 0, .10)) * l * .55), tuple(p + unit(d + sw + A(0, 0, .75)) * l)], [.00042 if HI else .0010, .00030 if HI else .0007, .00004], 'black', 3, line=0, hook=blk)
CROWN = (A(.030, 0, .2235), .30)                                                     # middle of the band and how far it leans back
def ringpt(a, lift):
    """A point of the crown's band, at angle a from the forehead, on top of the hair."""
    c, tl = CROWN; d = unit(A(math.cos(a), math.sin(a), math.cos(a) * tl)); return on(bodyH, c + d * .3, -d)[0] + d * lift
def head():
    L = face(); [eye(s) for s in (-1, 1)]; [brow(s) for s in (-1, 1)]; [lashes(L, s) for s in (-1, 1)]
    cap = And(lambda P: bodyH(P) - .0005 - .0085 * ss(0, -.022, hairline(P)), hairline, lambda P: .045 - P[:, 2], k=.007); sol(cap, 'hair', 380, (-.08, -.11, .03), (.17, .11, .28), .0035, hide=[Grow(bodyH, .001)], line=.6, hook=lambda C, M, P, N: (mix(rgb('8292a8'), rgb('d3dce3'), (.5 + .5 * np.sin(np.arctan2(P[:, 1], P[:, 2] - .15) * 60 + 5 * fbm(P, 20, 2)))[:, None]), M))
    # hair swept back from the forehead and the temples to the root of the braid
    top = A(-.052, 0, .172); mid = A(.035, 0, .165); g = np.random.default_rng(12); out = lambda p: p - mid
    for lay, cnt, lift, wd in ((0, 19, .0095, .0145), (1, 12, .0160, .0140)) if not HI else ((0, 31, .0085, .0105), (1, 26, .0140, .0095), (2, 18, .0185, .0085)):
        for i in range(cnt):
            a = ((i + .5 * (1 + lay * .0)) / cnt * 2 - 1) * (1.52 if lay == 0 else 1.40); y = math.sin(a); r0 = A(.035 + .10 * math.cos(a), .085 * y, 0); al = abs(a); z = float(np.interp(al, (0, .12, .45, .80, 1.10, 1.32, 1.5), (.7590, .7625, .7640, .7470, .7240, .7060, .700))) - NECK[2] + .001; r0[2] = z; r0 = stick(bodyH, r0)[0]; pts = []
            for t in np.linspace(0, 1, 7):
                d = unit(r0 - mid) * (1 - t) + unit(top + A(0, .020 * y, -.012 * al) - mid) * t; d = d + A(0, 0, .55 * math.sin(math.pi * t) * math.cos(a) ** 2) ; lf = -.0035 + (lift + .0035) * math.sin(math.pi / 2 * min(1, t * 3.2)) + .004 * lay * math.cos(a) ** 2 * math.sin(math.pi * t); q = mid + unit(d) * .10; pts.append(stick(Grow(bodyH, lf), q)[0])
            lock(pts, wd * (.85 + .3 * g.random()), .40, n=9, seed=20 + i + lay * 40, sides=4, ends=(.30, .5), normal=out, tone=.94 + .07 * lay)
    sol(ell((-.066, 0, .170), (.030, .040, .042)), 'hair', 90, (-.12, -.06, .10), (-.02, .06, .23), .005, hook=lambda C, M, P, N: (mix(rgb('7787a0'), rgb('dde5ea'), (.5 + .5 * np.sin(P[:, 1] * 260 + P[:, 2] * 120))[:, None]), M))
    # loose locks that frame the face and fall over the fur
    cold = lambda P, t: ss(.55, 1.05, t)
    def fall(s, pts, w, sd, tone=1): lock([(x, s * y, z) for x, y, z in pts], w, .38, up=(.45, s, 0), n=12, seed=sd, sides=5, ends=(.30, .05), tone=tone, ice=cold)
    for s in (-1, 1):
        fall(s, [(.112, .030, .224), (.110, .062, .205), (.086, .082, .168), (.070, .087, .118), (.074, .086, .068), (.066, .092, .018), (.074, .096, -.035), (.066, .098, -.085)], .0125, 60 + s)
        fall(s, [(.090, .050, .224), (.076, .078, .190), (.056, .090, .145), (.044, .091, .095), (.052, .092, .040), (.040, .102, -.015), (.046, .108, -.070), (.036, .106, -.125)], .0155, 63 + s, .94)
        fall(s, [(.060, .062, .222), (.044, .088, .180), (.022, .094, .130), (.014, .090, .075), (.022, .096, .015), (.008, .110, -.045), (.012, .112, -.095)], .0165, 66 + s, .88)
        fall(s, [(.020, .066, .214), (.002, .088, .165), (-.014, .086, .110), (-.018, .080, .050), (-.012, .092, -.010), (-.022, .100, -.060)], .0165, 69 + s, .82)
    if not HI:                                                                    # thin strands over the seams of the big locks, so that at the size of the game it reads as combed hair
        for s in (-1, 1):
            for i, (x, y, z, e, w, tn) in enumerate(((.098, .076, .196, -.02, .0052, 1.06), (.084, .090, .186, -.10, .0060, .74), (.064, .092, .190, -.09, .0050, 1.05), (.049, .098, .176, -.14, .0062, .70), (.030, .101, .176, -.10, .0052, 1.02), (.004, .099, .170, -.11, .0060, .72))):
                g_ = np.random.default_rng(700 + i + s); k_ = lambda a: float(g_.normal(0, a)); lock([(x + .010, s * (y - .010), z), (x - .004, s * (y + .006), z - .05), (x - .010 + k_(.003), s * (y + .009), z - .11), (x - .004 + k_(.004), s * (y + .011), z - .17), (x - .008 + k_(.005), s * (y + .018), z - .23), (x + k_(.006), s * (y + .022), e)], w, .5, up=(.45, s, 0), n=8, seed=90 + i, sides=4, ends=(.2, .05), tone=tn, ice=cold, line=0)
    fall(-1, [(.118, .012, .222), (.128, .030, .207), (.120, .055, .186), (.102, .073, .150), (.092, .080, .108), (.094, .081, .062)], .0062, 77, 1.05); fall(1, [(.118, .012, .222), (.127, .032, .206), (.117, .058, .180), (.098, .076, .142), (.090, .082, .098)], .0055, 78, 1.05)
    # the crown: a band of silver that dips over the forehead, and long thin splinters of ice growing out of it
    A_ = np.linspace(-math.pi, math.pi, 49); dip = lambda a: -.020 * math.exp(-(a / .20) ** 2) + .003 * math.cos(a * 11)
    for dz, r in ((0, .0036), (.0095, .0022)): wire([ringpt(a, .0215) + A(0, 0, dz + dip(a) * (1 if dz == 0 else .45)) for a in A_], r, n=150 if HI else 26, line=.5)
    q = ringpt(0, .0135) + A(.004, 0, -.017); gem(q + A(0, 0, .012), (1, 0, .1), .0085, .008, seed=39); crystal(q + A(.002, 0, .004), q + A(.001, 0, -.020), .0042, 5, 'stoneice', seed=38, girth=.4, line=0)
    for i in range(-9, 10):
        a = i * .285; k = abs(i); l = (.150, .072, .128, .060, .106, .052, .086, .046, .070, .040)[k] * (1.06 if i < 0 else .97); w = (.0098, .0068, .0092, .0062, .0084, .0058, .0078, .0055, .007, .005)[k]; c = ringpt(a, .0215) + A(0, 0, .004); v = unit(A(math.cos(a) * .34 - .16, math.sin(a) * .44, 1)); crystal(c - v * .010, c + v * l, w, 5, seed=340 + i, girth=.26, m='ice', line=.35, root=.4, waist=.62)
        if HI and k % 2 == 0: crystal(c + v * .004, c + v * l * .62, w * .55, 4, 'stoneice', seed=380 + i, girth=.4, line=0, flat=1.6)
    for i, (y, z, l, w) in enumerate(((-.0600, .7000, .0105, .0030), (-.0635, .6935, .0135, .0036), (-.0655, .6860, .0100, .0030), (-.0662, .6795, .0065, .0022))):          # splinters of ice at her temple, on the side of the frozen arm
        p, n = on(bodyH, (.2, y, z - NECK[2]), (-1, 0, 0)); crystal(p - n * .0012, p + unit(n * .75 + A(-.55, -.25, .55 - .25 * i)) * l, w, 5, 'stoneice', seed=400 + i, girth=.35, line=0)
    nk = lambda a, z, l: (lambda q: neckfit(q) + unit(q * A(1, 1, 0) - A(.005, 0, 0)) * l)(on(bodyH, (.005 + .3 * math.cos(a), .3 * math.sin(a), z + .012 * math.cos(a)), (-math.cos(a), -math.sin(a), 0))[0])          # necklace
    for z, r in ((.022, .0026), (.010, .0018)): wire([nk(a, z, .0012) for a in np.linspace(-math.pi, math.pi, 25)], r, n=90 if HI else 16, line=.3)
    for i, a in enumerate((-.80, -.40, 0, .40, .80)): p = nk(a, .010, .003); crystal(p + A(0, 0, .007), p - A(-.002, 0, .032 - .014 * abs(a) / .8), .0052, 5, 'stoneice', seed=84 + i, girth=.45, line=0)
    for s in (-1, 1):                                                             # earrings
        p = A(.030, s * .078, .098); wire([p + A(0, 0, .012), p], .0010); crystal(p + A(0, 0, .002), p + A(0, s * .003, -.034), .0052, 5, 'stoneice', seed=37, girth=.55, line=0)
    return close('FrHead')
def braid():
    """Three strands plaited together, freezing towards the end."""
    Lb = 1.0; n = 9.5; m = 120 if HI else 28; g = np.random.default_rng(3)
    for k in range(3):
        t = np.linspace(0, 1, m); ph = t * n * math.pi * .66 + k * math.tau / 3; w = .036 * (1 - .50 * t) * (1 + .10 * np.sin(t * 7)) * ss(-.06, .08, t); p = np.stack([np.sin(2 * ph) * w * .46, np.sin(ph) * w * .92, -t * Lb * .90], 1)
        lock(p[::1 if HI else 1], .0300, .74, up=(1, 0, 0), n=m if not HI else 110, sides=5, ends=(.55, .30), seed=90 + k, ridges=5, ice=lambda P, t: ss(.55, .98, t))
    for z, r in ((-.030, .040), (-.055, .041), (-.500, .034), (-.520, .034)): wire([(math.cos(a) * r * .86, math.sin(a) * r, z + .004 * math.sin(a * 3)) for a in np.linspace(0, math.tau, 17)], .0052, n=60 if HI else 11)
    gem((.034, 0, -.043), (1, 0, 0), .013, .012, seed=47); gem((-.034, 0, -.043), (-1, 0, 0), .013, .012, seed=48)
    for i in range(6): z = -.60 - i * .055; a = i * 2.4; v = unit(A(math.cos(a), math.sin(a), -1.1)); c = A(0, 0, z); crystal(c, c + v * (.048 + .025 * g.random()), .0095, 4, seed=60 + i)
    crystal((0, 0, -.87), (.010, 0, -1.09), .024, 5, seed=71, girth=.35); crystal((0, .01, -.88), (-.02, .040, -1.01), .013, 5, seed=72, girth=.35); crystal((0, -.01, -.87), (.02, -.040, -.99), .012, 5, seed=73, girth=.35); return close('FrBraid')

# ---- body: chest origin at the waist, pelvis origin between the hips
ang = lambda P: np.arctan2(P[:, 1], P[:, 0] + .005)
def runs(f, pts, r, lift=.001, m='silver', n=None, **kw):
    """A thin metal line that lies on a surface and goes through the given points."""
    p = spline(pts, n or (len(pts) * (10 if HI else 2))); q = []
    for x in p: d = unit(x * A(1, 1, 0)); q.append(on(f, d * .3 + x * A(0, 0, 1), -d)[0] + d * lift)
    return wire(q, r, m, n=len(p), **kw)
def swirl(f, c, d, up, r, turns=1.4, w=.0016, sgn=1, n=14):
    """A curl of filigree on a surface."""
    d, up = unit(A(*d)), unit(A(*up)); q = [A(*c) + (d * math.cos(t) + up * math.sin(t) * sgn) * r * (1 - .72 * t / (turns * math.tau)) - d * r for t in np.linspace(0, turns * math.tau, n)]; return runs(f, q, [w * .6, w * 1.2, w], .0012, n=None if HI else 10)
def neckl(P): y = np.abs(P[:, 1]); return .296 + .030 * ss(.02, .10, y) - .020 * np.exp(-(y / .030) ** 2) + .012 * ss(.02, -.05, P[:, 0])          # upper edge of the bodice
def chest():
    b = And(bodyC, lambda P: np.abs(P[:, 1]) - .168 - .12 * (P[:, 2] - .34), lambda P: -P[:, 2] - .12, lambda P: P[:, 2] - .432, k=.012)
    fz = lambda C, M, P, N: (mix(mix(rgb('ecd8d1'), rgb('c79fa4'), np.clip(.5 - bodyC(P + N * .02) / .02 * .5, 0, 1)[:, None]), rgb('bfeeee'), (ss(.0, -.11, P[:, 1] + (fbm(P, 50, 4) - .5) * .07) * .6)[:, None]), M)
    sol(b, 'skin', 300, (-.12, -.24, .24), (.16, .24, .46), .004, hook=fz, hide=[lambda P: P[:, 2] * 0 + 1])
    seams = (0, .52, 1.02, 1.62, 2.35); carve = lambda P: sum(.0026 * np.exp(-((np.abs(ang(P)) - s - .25 * (P[:, 2] - .1) * (s < 1.3)) / .035) ** 2) for s in seams[1:]); bod = And(lambda P: b(P) - .0085 + carve(P), lambda P: P[:, 2] - neckl(P), lambda P: -.075 - P[:, 2] - .070 * np.exp(-(P[:, 1] / .055) ** 2) * (P[:, 0] > 0), k=.004)
    sol(bod, 'night', 980, (-.14, -.24, -.17), (.17, .24, .44), .0045, hide=[Grow(b, .001)], line=.9, hook=lambda C, M, P, N: (mix(C, rgb('39476e'), (np.exp(-((np.abs(ang(P)) - .26) / .20) ** 2) * ss(-.12, .1, P[:, 2]) * .55)[:, None]), np.stack([.62 - .28 * np.exp(-((np.abs(ang(P)) - .26) / .20) ** 2), M[:, 1]], 1)))
    e = bod; ed = lambda y0, y1, x: [(x if abs(y) < .13 else .02, y, 0) for y in np.linspace(y0, y1, 25)]; top = []
    for y in np.linspace(-.150, .150, 31): p = on(b, (.35, y, float(neckl(A(.05, y, .3)[None])[0]) - .002), (-1, 0, 0))[0]; top.append(p + unit(p * A(1, 1, 0)) * .0095)
    wire(top, .0034, n=110 if HI else 26, line=.5); wire([p + A(0, 0, -.0095) for p in top], .0014, n=110 if HI else 22, line=0)
    # silver work: a stem down the middle, curls to both sides, stones along it
    runs(e, [(.2, 0, z) for z in (.262, .20, .12, .04, -.04, -.125)], [.0026, .0034, .0026], n=70 if HI else 12)
    for i, (z, r) in enumerate(((.235, .030), (.175, .026), (.118, .022), (.066, .018), (.018, .015), (-.026, .012))):
        for s in (-1, 1) if HI or i < 4 else ():
            swirl(e, (.2, s * .004, z), (0, -s, 0), (0, 0, 1), r, 1.25, .0017 * (1.0 if HI else 1.35), n=30 if HI else 9); p = A(.2, s * (r * 1.7 + .012), z + r * .75)
            if HI: runs(e, [(.2, s * .006, z - r * .2), (.2, s * (r * 1.2), z + r * .10), tuple(p)], [.0020, .0015, .0004])
        q, n = on(e, (.3, 0, z - .022), (-1, 0, 0)); crystal(q - A(.002, 0, 0), q + A(.009, 0, 0), .0072 - .0006 * i, 6, 'stoneice', seed=80 + i, girth=.35, line=0)
    q, n = on(e, (.3, 0, .262), (-1, 0, 0)); sol(cy(tuple(q), .0215, .006, .003, (0, math.pi / 2 + .1, 0), n=6), 'silver', 60, q - .035, q + .035, .003); crystal(q, q + n * .020, .0165, 6, 'stoneice', seed=88, girth=.35, line=0)
    # white fur round her shoulders, open in front, closed with a silver chain
    a_ = np.linspace(-2.62, 2.62, 25); path = []
    for a in a_:
        c = math.cos(a); s = math.sin(a); u = abs(a) / 2.62; d = A(-c, s, 0); x = .078 * d[0] + .004; y = .150 * d[1] * (1 + .10 * math.sin(math.pi * u)); z = .408 - .034 * abs(s) ** 1.3 - .125 * ss(.62, 1, u); p = A(x + .055 * ss(.70, 1, u), y * (1 - .02 * ss(.8, 1, u)), z); path.append(stick(Grow(And(b, lambda P: np.abs(P[:, 1]) - .19), .016), p)[0] if True else p)
    path = np.array(path); roll = U(*[rc(tuple(p), tuple(q), .034 * (1 - .45 * ss(.72, 1, abs(a_[i]) / 2.62)), .034 * (1 - .45 * ss(.72, 1, abs(a_[i + 1]) / 2.62))) for i, (p, q) in enumerate(zip(path[:-1], path[1:]))], k=.022)
    r = sol(Disp(roll, 30, .012 if HI else .026, 4), 'pelt', 420, (-.2, -.28, .16), (.2, .28, .48), .006, line=.7, hook=lambda C, M, P, N: (mix(rgb('73819a'), rgb('dfe7ea'), np.clip(.25 + .75 * fbm(P, 45, 3) + .3 * N[:, 2], 0, 1)[:, None]), M))
    def flow(p, n): i = int(np.argmin(((path - p) ** 2).sum(1))); tg = path[min(i + 1, 24)] - path[max(i - 1, 0)]; o_ = p * A(1, 1, 0); return tuple(unit(o_) * .9 + A(0, 0, -.75) + unit(tg) * .35 * np.sign(p[1]) )
    fur(r, 620 if HI else 165, .046 if HI else .034, .0052 if HI else .0105, flow, None, tip='fbfdfd', root='b3bfcd', lift=.30 if HI else .16, seed=5)
    if HI: fur(r, 620, .036, .0036, flow, None, tip='ffffff', root='c6d0da', lift=.55, seed=9)
    ends = [path[2] + A(.028, .0, .0), path[-3] + A(.028, 0, .0)]
    for i, p in enumerate(ends): p, n = on(roll, (p[0] + .2, p[1], p[2]), (-1, 0, 0)); n = unit(A(1, n[1] * .4, .1)); sol(cy(tuple(p + n * .006), .0200, .005, .003, (0, math.pi / 2 - .1, math.atan2(n[1], n[0])), n=6), 'silver', 60, p - .03, p + .035, .003); crystal(p + n * .004, p + n * .026, .0140, 6, 'stoneice', seed=91 + i, girth=.35, line=0); ends[i] = p + n * .012
    for sag, k in ((.030, .0022), (.050, .0018)): m_ = (ends[0] + ends[1]) / 2; wire([ends[0], mix(ends[0], m_, .5) + A(.030, 0, -sag * .72), m_ + A(.046, 0, -sag), mix(ends[1], m_, .5) + A(.030, 0, -sag * .72), ends[1]], k, n=50 if HI else 12, line=.2)
    return close('FrChest')
def belt(x): return lambda P: P[:, 2] - .098 + .30 * np.maximum(0, P[:, 0]) * np.exp(-(P[:, 1] / .10) ** 2) - x
def pelvis():
    b = And(bodyP, lambda P: P[:, 2] - .20, k=.01); hipf = U(b, ell((.004, 0, .02), (.095, .150, .070)), k=.03); sol(And(b, lambda P: -P[:, 2] - .14, k=.01), 'dark', 160, (-.16, -.2, -.17), (.16, .2, .14), .007)
    be = And(Grow(b, .015), lambda P: np.abs(belt(0)(P)) - .0165, k=.004); sol(be, 'leatherk', 260, (-.16, -.2, -.02), (.18, .2, .17), .005, hide=[Grow(b, .004)])
    for x in (-.0165, .0165):
        q = []
        for a in np.linspace(-math.pi, math.pi, 41):
            z = .098
            for _ in range(8): p = on(b, (.4 * math.cos(a), .4 * math.sin(a), z), (-math.cos(a), -math.sin(a), 0))[0]; z = z - float(belt(x)(p[None])[0]) * .8
            q.append(p + A(math.cos(a), math.sin(a), 0) * .0155)
        wire(q, .0032, n=120 if HI else 20, line=.3)
    # petals of dark cloth with silver edges hang from the belt over the skirt
    for i, a in enumerate((-2.75, -2.05, -1.42, -.82, .82, 1.42, 2.05, 2.75)):
        d = A(math.cos(a), math.sin(a), 0); z0 = .092 - .03 * max(0, math.cos(a)); L_ = .170 + .030 * math.sin(abs(a)); p0, _ = on(b, tuple(A(.004, 0, z0) + d * .4), tuple(-d)); t = np.cross(A(0, 0, 1), d); W = .054
        def pos(u, v, p0=p0, d=d, t=t, L_=L_, W=W): w = W * (1 - v ** 2.6) ** .75 * (1 + .25 * v) + .0004; x = (u - .5) * 2; return p0 + d * (.013 + .060 * v ** .9 - .016 * x ** 2 + .004 * np.cos(x * 9))[:, None] + t * (x * w)[:, None] - A(0, 0, 1) * (v * L_)[:, None]
        sheet(pos, 5 if HI else 3, 7 if HI else 5, 'night', .006, line=.5, hook=lambda C, M, P, N: (mix(C, rgb('3c4b76'), .35), M)); u = np.concatenate([np.zeros(9), [.5], np.ones(9)]); v = np.concatenate([np.linspace(.05, .985, 9), [1], np.linspace(.985, .05, 9)]); wire(pos(u, v) + d * .001, .0030, n=60 if HI else 11, line=.3)
        k = pos(np.full(5, .5), np.linspace(.15, .78, 5)) + d * .006; wire(k, [.0005, .0024, .0010], n=20 if HI else 4, line=0); q = pos(np.array([.5]), np.array([1.]))[0]; crystal(q + A(0, 0, .006), q - A(0, 0, .034), .0062, 4, 'stoneice', seed=170 + i, girth=.35, line=0)
    p, n = on(be, (.4, 0, .073), (-1, 0, 0)); sol(cy(tuple(p), .033, .008, .004, (0, math.pi / 2, 0), n=6), 'silver', 110, p - .05, p + .05, .0035); crystal(p, p + A(.032, 0, 0), .024, 6, 'stoneice', seed=90, girth=.35, line=0)
    for s in (-1, 1): crystal(p + A(.004, s * .030, 0), p + A(-.004, s * .066, .012), .009, 5, seed=92 + s, girth=.4)
    return close('FrPelvis')

# ---- limbs, from the same body: straightened so that they hang down
bone = lambda f, L, ln_: (lambda P: f(P * A(1, 1, L / ln_)))
LA, LF = float(np.linalg.norm(SH - EL)), float(np.linalg.norm(EL - WR)); armB = bone(local(_all, SH, RA), LA, .235); foreB = bone(local(_all, EL, RF), LF, .225)
def upper(P): return And(U(And(armB, rc((0, 0, .01), (0, 0, -.26), .064, .056), k=.012), ell((0, 0, -.004), (.048, .046, .052)), k=.02), lambda P: P[:, 2] - .050, lambda P: -.262 - P[:, 2], k=.012)(P)
def lower(P): return And(U(And(foreB, rc((0, 0, 0), (0, 0, -.24), .056, .050), k=.01), ell((0, 0, 0), (.036, .035, .038)), k=.014), lambda P: P[:, 2] - .036, lambda P: -.232 - P[:, 2], k=.008)(P)
def facet(f, m, tris, lo, hi, h, seed=1, amp=.5, line=1, **kw):
    """Cut ice: the sculpture thinned out to broad planes, each one flat and with a tone of its own."""
    p = H.solid(f, m, tris / 1.6 if not HI else tris, lo, hi, h, line=line); V, T = p.V, p.T; g = np.random.default_rng(seed)
    if HI and len(T) > tris * 1.05:
        me = bpy.data.meshes.new('t'); me.from_pydata(V.tolist(), [], T.tolist()); o = bpy.data.objects.new('t', me); sc.collection.objects.link(o); d = o.modifiers.new('d', 'DECIMATE'); d.ratio = tris / len(T); bpy.context.view_layer.update(); m2 = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); m2.calc_loop_triangles(); V = np.array([v.co[:] for v in m2.vertices], F); T = np.array([t.vertices[:] for t in m2.loop_triangles]); bpy.data.objects.remove(o)
    n = unit(np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]])); n = np.where(((normals(f, V[T].mean(1), h) * n).sum(1) < 0)[:, None], -n, n); p.V = V[T].reshape(-1, 3); p.N = np.repeat(n, 3, 0).astype(F); p.T = np.arange(len(T) * 3).reshape(-1, 3); tone = np.repeat(g.random(len(T)), 3).astype(F); fl = (np.cross(p.V[p.T[:, 1]] - p.V[p.T[:, 0]], p.V[p.T[:, 2]] - p.V[p.T[:, 0]]) * n).sum(1) < 0; p.T[fl] = p.T[fl][:, ::-1]; p.f = None; ff = f
    def hook(C, M, P, N): k = np.clip(np.abs(N @ unit(A(.35, -.55, .75))) ** 1.6 * .62 + (tone - .5) * amp + .12, 0, 1); C = mix(mix(rgb('3f8f9c'), rgb('9fdcdc'), np.clip(k * 1.6, 0, 1)[:, None]), rgb('f2fffd'), np.clip(k * 1.7 - .8, 0, 1)[:, None]); return C, np.stack([np.full(len(P), .10, F), np.full(len(P), 2.10, F) + .5 * tone ** 3], 1)
    p.hook = hook; [setattr(p, a, b) for a, b in kw.items()]; return p
def GL(C, M, P, N): l = np.clip((M[:, 1] - 2) * .6 + .2, 0, 1); k = np.clip(C.max(1), 0, 1)[:, None]; return mix(rgb('2f6d74'), rgb('eafffb'), k ** 2), np.stack([np.full(len(P), .2, F), 2 + 1.5 * k[:, 0] ** 2], 1)
def arm_ice():
    b = lambda P: upper(P) - .009; facet(b, 'ice', 260, (-.09, -.09, -.28), (.09, .09, .08), .005, 1)
    # shoulder: long splinters fanned out like a pauldron, lying close to the arm
    for i, (p, q, r) in enumerate((((-.012, -.024, .018), (-.060, -.100, .165), .021), ((.016, -.026, .018), (.018, -.125, .125), .018), ((-.030, -.012, .012), (-.125, -.070, .125), .018), ((.030, -.028, .000), (.070, -.105, .085), .015), ((-.034, -.022, -.012), (-.125, -.090, .060), .016), ((.006, -.036, -.010), (.012, -.125, .062), .016), ((-.020, -.032, -.050), (-.075, -.100, -.018), .012), ((.018, -.034, -.055), (.042, -.090, -.022), .011))): crystal(p, q, r, 6, seed=101 + i, girth=.34, line=.5)
    crack(b, [(.05, -.04, -.03), (.045, -.045, -.08), (.03, -.045, -.14), (.02, -.04, -.20)], .0055, 120, 3.2).hook = GL; return close('FrArmI')
def fore_ice():
    b = lambda P: lower(P) - .008 - .010 * ss(-.02, -.10, P[:, 2]) * ss(-.22, -.12, P[:, 2]); facet(b, 'ice', 260, (-.09, -.09, -.25), (.09, .09, .06), .005, 2)
    for i, (p, q, r) in enumerate((((-.012, -.012, -.020), (-.070, -.030, .105), .018), ((-.022, -.016, -.075), (-.078, -.046, .030), .015), ((-.022, .008, -.11), (-.074, .020, -.015), .013), ((.012, -.026, -.070), (.034, -.070, .020), .012), ((-.018, -.018, -.150), (-.062, -.040, -.075), .012), ((.010, -.024, -.140), (.026, -.056, -.070), .010))): crystal(p, q, r, 5, seed=111 + i, girth=.34, line=.5)
    crack(b, [(.045, -.025, -.02), (.04, -.035, -.08), (.035, -.03, -.14), (.03, -.03, -.20)], .005, 121, 3.2).hook = GL; return close('FrForeI')
def handf(s): return And(At(handR, s=s), lambda P: -P[:, 0] - .030, k=.006)
TIPS = [(RH.T @ (JOINT[f'r-finger-{i}-3'] - WR), RH.T @ (JOINT[f'r-finger-{i}-4'] - WR)) for i in range(1, 6)]
def hand_ice():
    s = 1.22; facet(lambda P: handf(s)(P) - .0022, 'ice', 420, (-.05, -.12, -.12), (.28, .12, .14), .0030, 3, .35)
    for i, (p, q) in enumerate(TIPS): p, q = p * s, q * s; v = unit(q - p); crystal(q - v * .016, q + v * .042, .0095, 5, seed=130 + i, girth=.3, line=.4)
    for i in range(4): p, n = on(handf(s), (.080 + .006 * i, -.15, .038 - i * .024), (0, 1, 0)); p[1] < .11 and crystal(p + A(0, .006, 0), p + A(-.030, -.032, .006), .0085, 5, seed=136 + i, girth=.4, line=.4)          # not where the walk went past the edge of the hand
    return close('FrHandI')
def arm():
    fold_ = lambda P: .0022 * np.sin((P[:, 2] + .5 * P[:, 0]) * 95 + 4 * vn(P, 20, 2)) * ss(-.13, -.21, P[:, 2]); sol(lambda P: upper(P) - .006 - fold_(P), 'night', 230, (-.08, -.08, -.28), (.08, .08, .07), .005)
    # a small shoulder plate of silver over the sleeve
    pl_ = And(Grow(ell((-.002, -.004, .002), (.062, .060, .066)), .002), lambda P: -P[:, 2] - .020 - .35 * np.abs(P[:, 0]) - .5 * np.maximum(0, P[:, 1]) + .0, lambda P: P[:, 1] - .030, k=.004); sol(pl_, 'silver', 170, (-.09, -.09, -.06), (.09, .09, .09), .005, hide=[Grow(upper, .004)], line=.8); runs(Grow(ell((-.002, -.004, .002), (.062, .060, .066)), .002), [(.055, -.03, .0), (.035, -.055, -.004), (0, -.07, -.012), (-.035, -.055, -.004), (-.055, -.03, .0)], .0022, .001); q, n = on(pl_, (0, -.3, .012), (0, 1, 0)); gem(q, n, .012, seed=139)
    for z in (-.120, -.128): wire([on(lambda P: upper(P) - .007, (.2 * math.cos(a), .2 * math.sin(a), z - .010 * math.cos(a)), (-math.cos(a), -math.sin(a), 0))[0] for a in np.linspace(0, math.tau, 17)], .0022, n=50 if HI else 12, line=.2)
    return close('FrArm')
def fore():
    sol(lambda P: lower(P) - .005 - .0016 * np.sin((P[:, 2] + .5 * P[:, 0]) * 110) * ss(-.07, -.02, P[:, 2]), 'night', 260, (-.07, -.07, -.25), (.07, .07, .05), .005); g_ = lambda P: lower(P) - .0095
    br = And(g_, lambda P: P[:, 2] + .062 - .55 * np.maximum(0, P[:, 0]) - .30 * np.maximum(0, -P[:, 0]), lambda P: -P[:, 2] - .212, k=.003); sol(br, 'silver', 220, (-.07, -.07, -.23), (.07, .07, 0), .0040, hide=[lower], line=.8)
    for a0 in (0, math.pi / 2, math.pi, -math.pi / 2): runs(g_, [(.06 * math.cos(a0 + .5 * math.sin(k * 2.2)), .06 * math.sin(a0 + .5 * math.sin(k * 2.2)), -.085 - k * .028) for k in range(5)], [.0008, .0022, .0010], .0015, n=40 if HI else 8, line=0)
    for z in (-.100, -.208): wire([on(g_, (.2 * math.cos(a), .2 * math.sin(a), z), (-math.cos(a), -math.sin(a), 0))[0] for a in np.linspace(0, math.tau, 17)], .0030, n=50 if HI else 12, line=.2)
    q, n = on(g_, (.2, 0, -.13), (-1, 0, 0)); crystal(q, q + n * .018, .0120, 6, 'stoneice', seed=140, girth=.35, line=0)
    # a sleeve of team cloth that opens at the elbow and hangs in a long point
    def pos(u, v): a = (u - .5) * 2 * 2.9 + math.pi; low = np.clip(-np.cos(a), 0, 1) ** 1.4; r = .038 + .016 * v + .0035 * v * np.sin(u * 44); return np.stack([np.cos(a) * r - (.135 * v ** 1.25 + .010 * v * np.sin(u * 30)) * low, np.sin(a) * r * (.95 + .25 * v * low), .026 - v * (.070 + .085 * low)], 1)
    sheet(pos, 14, 6, 'cloth', .005, team=True, hook=lambda C, M, P, N: (mix(C, C * .55, ss(0, -.02, (N * P * A(1, 1, 0)).sum(1))[:, None]), M)); u = np.linspace(0, 1, 40 if HI else 17); wire(pos(u, np.ones(len(u))), .0026, n=len(u) * 2 if HI else 17, line=.2); return close('FrFore')
def hand():
    f = handf(1.06); nl = [q * 1.06 for _, q in TIPS]
    def coat(C, M, P, N): ao = np.clip(.45 + .55 * f(P + N * .008) / .008, 0, 1)[:, None]; C = rgb('ecd8d1') * mix(rgb('9a6c74'), rgb('ffffff'), ao); C = mix(C, rgb('28304a'), ss(.030, .022, P[:, 0])[:, None]); d = np.min([ln(P - q) for q in nl], 0); return mix(C, rgb('d8a3a6'), (np.exp(-(d / .012) ** 2) * .45)[:, None]), M
    sol(f, 'skin', 760, (-.05, -.10, -.10), (.23, .10, .12), .0026, hook=coat, line=.8)
    for i, (p, q) in enumerate(TIPS): p, q = p * 1.06, q * 1.06; v = unit(q - p); q, _ = on(f, tuple(q + v * .05), tuple(-v)); wire([q - v * .008 + A(0, -.0015, 0), q + v * .006 + A(0, -.001, 0), q + v * .022], [.0044, .0040, .0007], n=12 if HI else 3, line=.3)
    q, n = on(f, (.055, -.2, .004), (0, 1, 0)); gem(q, n, .009, .008, seed=141)
    return close('FrHand')

# ---- legs: long dark boots with silver shins
HP, KN, AN = JOINT['r-upper-leg'], JOINT['r-knee'], JOINT['r-ankle']; RT, RS = frame(HP - KN, (1, 0, 0)), frame(KN - AN, (1, 0, 0)); LT, LS = float(np.linalg.norm(HP - KN)), float(np.linalg.norm(KN - AN)); thighB = bone(local(_all, HP, RT), LT, .36); shinB = bone(local(_all, KN, RS), LS, .37)
def thigh():
    f = And(U(And(thighB, ell((0, 0, -.18), (.115, .100, .30)), k=.02), ell((0, 0, .0), (.060, .058, .060)), k=.03), lambda P: -.375 - P[:, 2], lambda P: P[:, 2] - .06, k=.01); sol(f, 'dark', 150, (-.13, -.12, -.40), (.13, .12, .08), .007); boot = And(Grow(f, .0045), lambda P: P[:, 2] + .175 - .9 * np.maximum(0, P[:, 0]), k=.003); sol(boot, 'leatherk', 220, (-.13, -.12, -.40), (.13, .12, -.05), .006, hide=[Grow(f, .0005)])
    wire([on(Grow(f, .005), (.2 * math.cos(a), .2 * math.sin(a), -.175 + .9 * max(0, math.cos(a)) * .055), (-math.cos(a), -math.sin(a), 0))[0] for a in np.linspace(0, math.tau, 21)], .0030, n=50 if HI else 14, line=.3); return close('FrThigh')
def shin():
    f = And(U(shinB, ell((.002, 0, .004), (.046, .043, .046)), k=.014), lambda P: P[:, 2] - .04, lambda P: -.385 - P[:, 2], k=.008); sol(Grow(f, .004), 'leatherk', 210, (-.1, -.09, -.41), (.1, .09, .06), .006); g_ = Grow(f, .010); arch = lambda P: np.abs(P[:, 1]) - .040 - .05 * np.minimum(0, P[:, 2] + .22)
    gr = And(g_, lambda P: .004 - P[:, 0], lambda P: P[:, 2] - .038 + 9 * P[:, 1] ** 2, lambda P: -.335 - P[:, 2] + 6 * P[:, 1] ** 2, arch, k=.003); sol(gr, 'silver', 190, (-.01, -.07, -.36), (.1, .07, .06), .0046, hide=[f], line=.8); runs(g_, [(.12, 0, .0), (.12, 0, -.10), (.12, 0, -.20), (.12, 0, -.325)], [.0032, .0024, .0010], .001, n=40 if HI else 8, line=0)
    for s in (-1, 1): runs(g_, [(.12, s * .004, -.02), (.10, s * .022, -.06), (.11, s * .016, -.11), (.12, s * .003, -.15)], [.0008, .0018, .0008], .001, n=30 if HI else 7, line=0); runs(g_, [(.12, s * .004, -.13), (.10, s * .018, -.17), (.11, s * .012, -.22), (.12, s * .003, -.27)], [.0008, .0016, .0008], .001, n=30 if HI else 7, line=0)
    q, n = on(g_, (.2, 0, .008), (-1, 0, 0)); crystal(q - n * .002, q + n * .018, .0150, 6, 'stoneice', seed=150, girth=.35, line=0); return close('FrShin')
def foot():                                                                     # ankle at the origin, the ground .10 below it
    b = U(rc((-.004, 0, .035), (-.004, 0, -.030), .032, .031), rc((-.022, 0, -.040), (.060, 0, -.070), .029, .024), rc((.060, 0, -.070), (.118, 0, -.080), .024, .013), k=.022); f = And(b, lambda P: -P[:, 2] - .0935, lambda P: -.052 - P[:, 2] - .55 * (P[:, 0] + .035) * 0 - np.where(P[:, 0] > .045, .05, .05 * ss(-.01, .045, P[:, 0])), k=.006); sol(f, 'leatherk', 280, (-.07, -.06, -.11), (.15, .06, .08), .0045); heel = cy((-.034, 0, -.070), .0075, .030, .002, (0, .06, 0), r2=.021, sq=(1, .95)); sol(heel, 'silver', 90, (-.07, -.04, -.11), (.0, .04, -.03), .004)
    tip_ = And(Grow(b, .003), lambda P: .092 - P[:, 0] + 14 * P[:, 1] ** 2, lambda P: -P[:, 2] - .0955, k=.002); sol(tip_, 'silver', 110, (.07, -.05, -.11), (.15, .05, -.04), .004); wire([on(Grow(b, .001), (.2 * math.cos(a), .2 * math.sin(a), .0), (-math.cos(a), -math.sin(a), 0))[0] for a in np.linspace(0, math.tau, 13)], .0026, n=40 if HI else 10, line=.2); return close('FrFoot')

# ---- cloth: heavy skirts and a cloak in deep folds, hemmed with silver, frozen at the bottom
def panel(name, L, a0, r0, r1, seed, folds=4, deep=.020, tip=.06, nu=17, nv=8, team=True, m='cloth', bow=None, hem=True, ice=5, sag=0, sq=1):
    """An arc of cloth: a0 half its angle, r0 and r1 the radius at the top and at the hem. The middle hangs at the origin, its outside looks along +X."""
    g = np.random.default_rng(seed); ph = g.random() * 6
    def pos(u, v):
        x = (u - .5) * 2; a = x * a0; R = r0 + (r1 - r0) * v ** 1.15; w = np.sin(x * folds * math.pi + ph + .5 * np.sin(v * 4 + x * 3)); w = np.sign(w) * np.abs(w) ** .8; e = 1 - tip * (1 - np.cos(x * math.pi)) * .5 * (1 if tip > 0 else 1) - .018 * (w * .5 + .5); f = deep * w * (.12 + .88 * v ** .8); q = R + f; return np.stack([np.cos(a) * q - R + (bow(v) if bow is not None else 0), np.sin(a) * q * sq, -v * e * L + sag * x * x * (1 - v)], 1)
    def hook(C, M, P, N):
        k = ss(.76, 1.02, -P[:, 2] / L + .10 * (fbm(P, 22, seed + 2) - .5)); u, v = p.uv[:, 0], p.uv[:, 1]; w = np.sin((u - .5) * 2 * folds * math.pi + ph + .5 * np.sin(v * 4 + (u - .5) * 6)); C = C * (.40 + .60 * ss(-1, .5, w * np.repeat([1, -1], len(P) // 2)))[:, None]; C = C * mix(1, .80, ss(.35, .75, fbm(P * A(1, 1, .25), 40, seed)))[:, None]; ins = np.repeat([0., 1.], len(P) // 2) if out_first else np.repeat([1., 0.], len(P) // 2)
        C = C * (1 - .55 * ins)[:, None]; al = np.clip(k * .75, 0, 1) if team else np.ones(len(P), F); lace = 0
        if False: b_ = np.abs((1 - v) * L * 1.0); lace = np.exp(-((b_ - .055 - .012 * np.abs(np.sin(u * 60))) / .0022) ** 2) + np.exp(-((b_ - .030) / .0016) ** 2) + np.exp(-((b_ - .043) / .004) ** 2) * (np.abs(np.sin(u * 60)) > .86); lace = np.clip(lace, 0, 1) * (1 - ins); al = np.maximum(al, lace); C = mix(C, rgb('c9d6de'), (lace * .8)[:, None])
        C = mix(C, rgb('d9f3f3'), (k * .75)[:, None]); return C, np.stack([mix(M[:, 0], .38, k), np.maximum(M[:, 1], .8 * (lace > .5))], 1), al.astype(F)
    p = sheet(pos, nu * (2 if HI else 1), nv * (2 if HI else 1), m, .008, team=team); out_first = float((p.N[:len(p.N) // 2, 0]).mean()) > 0; p.hook = hook; n = 90 if HI else nu; u = np.linspace(0, 1, n)
    if hem:
        wire(pos(u, np.ones(n)), .0036, n=n, line=.3)
        out_ = lambda q: q + unit((q - A(-r1, 0, 0)) * A(1, 1, 0)) * .0048                     # embroidery above the hem: two silver lines and, in the portrait, a chain of diamonds between them
        for v_, r_ in ((.945, .0016), (.885, .0022)) if HI else ((.90, .0024),) if team and name != 'FrCape' else (): wire(out_(pos(u, np.full(n, v_))), r_, n=n, line=0)
        if HI:
            w_ = int(26 * a0 * r1 / .3); uu = np.linspace(0, 1, w_ * 8 + 1); z_ = lambda f: .915 + f * .018 * np.abs((uu * w_ * 2) % 2 - 1); [wire(out_(pos(uu, z_(f) - f * .009)), .0010, n=len(uu), line=0) for f in (-1, 1)]
    for s in (0., 1.): v = np.linspace(.02, 1, 40 if HI else nv); wire(pos(np.full(len(v), s), v), .0030, n=len(v), line=.3)
    for i in range(ice): u_ = (i + .5) / ice + g.normal(0, .03); q = pos(np.array([u_]), np.array([1.]))[0]; crystal(q + A(0, 0, .012), q + A(g.normal(0, .006), g.normal(0, .006), -.030 - .035 * g.random()), .0066, 4, seed=seed * 9 + i, girth=.3, line=.3)
    return close(name)
def cape(): return panel('FrCape', .98, .62, .235, .62, 3, 4, .034, .05, 19, 8, ice=6, bow=lambda v: -.02 * v)
def skirtf(): return panel('FrSkirtF', .60, .30, .150, .34, 5, 1.5, .010, -.10, 9, 7, ice=3)
def skirtb(): return panel('FrSkirtB', .68, .92, .135, .36, 8, 4, .030, .04, 13, 6, team=False, m='night', ice=4)
def skirts(): return panel('FrSkirtS', .66, 1.02, .115, .30, 12, 3.5, .032, .06, 15, 7, ice=4)

# ---- what she makes
GLOW = ['8ff5e6', '4aa8ff', 'b45cff', 'ffc83c']
def spear(k):
    """Points along +X, balanced at the origin. Dearer ones are longer, with more blades and light of the crate's colour in the middle."""
    L = 1 + .10 * k; core = rgb(GLOW[k]); glow = lambda C, M, P, N: (mix(core, rgb('ffffff'), .25) * np.ones((len(P), 1), F), np.stack([M[:, 0] * 0 + .2, M[:, 1] * 0 + 3.4], 1)); up = (0, 0, 1)
    crystal((-.10 * L, 0, 0), (.92 * L, 0, 0), .070 + .006 * k, 4, seed=200, girth=.30, flat=.62, waist=.55, root=.3, line=.8, up=up); crystal((.05, 0, 0), (-.98 * L, 0, 0), .036, 5, seed=201, girth=.35, flat=.9, up=up, m='deep')
    crystal((-.02, 0, .0), (.56 * L, 0, .0), .030, 4, 'light', seed=202, girth=.4, hook=glow, line=0, flat=2.1)
    for i in range(3 + k): s = (-1) ** i; x = .10 - .13 * (i // 2) - .05 * (i % 2); crystal((x, 0, s * .02), (x - .20 - .05 * k * (i < 2), (i % 3 - 1) * .05, s * (.135 + .02 * k * (i < 2))), .026, 4, seed=205 + i, girth=.35, flat=.7)
    for i in range(3): crystal((-.72 - i * .07, 0, 0), (-.82 - i * .07, .03 * (i - 1), .05 * (-1) ** i), .014, 4, seed=220 + i, girth=.35)
    return close('FrSpear' + (str(k) if k else ''), (k * 2.4, 0, -1.6))
def icicle():
    """Falls point down; origin at the point."""
    n = 9; z = np.linspace(0, 1.25, n); g = np.random.default_rng(5)
    crystal((0, 0, 1.15), (0, 0, 0), .135, 6, seed=230, girth=.10, waist=.8, line=1); [crystal((math.cos(a) * .05, math.sin(a) * .05, 1.12), (math.cos(a) * .115, math.sin(a) * .115, .42 + .3 * g.random()), .060, 5, seed=231 + i, girth=.12) for i, a in enumerate((.3, 1.7, 2.9, 4.1, 5.3))]
    crystal((0, 0, 1.02), (0, 0, .30), .050, 4, 'light', seed=240, girth=.2, line=0); cluster((0, 0, 1.10), 5, .20, .055, seed=9, spread=.7); return close('FrIcicle', (0, 0, -3.4))
def crystals(k):
    """What breaks out of the face of an ice wall: root at the origin, grows along +Z."""
    cluster((0, 0, 0), (4, 5, 3)[k], (.62, .46, .85)[k], (.120, .10, .115)[k], seed=(3, 11, 27)[k], spread=(.36, .5, .24)[k], line=.8); return close('FrCrystal' + 'ABC'[k], (1.6 + k * 1.2, 0, -3.4))
def block():
    """The block round somebody frozen: standing on z = 0, as tall as a hero. Drawn see-through."""
    f = U(ell((0, 0, .92), (.66, .50, 1.02), cut=.16, n=22, seed=7, k=.002), ell((.05, .02, .30), (.74, .56, .44), cut=.18, n=16, seed=8, k=.002), k=.02); g = And(f, lambda P: -P[:, 2], k=.002); solid(g, 'ice', 520, (-.95, -.75, -.06), (.95, .75, 2.1), .024, line=0)
    for i, (p, q, r) in enumerate((((-.30, 0, 1.45), (-.52, -.10, 2.22), .17), ((.18, .05, 1.55), (.34, .05, 2.30), .15), ((-.02, -.1, 1.6), (-.08, -.2, 2.42), .14), ((.45, 0, .70), (.98, -.12, 1.25), .14), ((-.45, 0, .55), (-.98, .05, 1.02), .15), ((.4, -.1, .15), (.95, -.25, .42), .14), ((-.4, -.1, .1), (-.88, -.28, .36), .13), ((.05, -.35, .1), (.15, -.72, .55), .13))): crystal(p, q, r, 5, seed=250 + i, girth=.35, line=0)
    return close('FrBlock', (5.6, 0, -3.4))
def shard(): crystal((-.10, 0, 0), (.12, 0, 0), .050, 4, seed=260, girth=.5, flat=.45, line=0); return close('FrShard', (7.4, 0, -3.4))
PARTS = dict(FrHead=head, FrBraid=braid, FrChest=chest, FrPelvis=pelvis, FrArmI=arm_ice, FrForeI=fore_ice, FrHandI=hand_ice, FrArm=arm, FrFore=fore, FrHand=hand, FrThigh=thigh, FrShin=shin, FrFoot=foot, FrCape=cape, FrSkirtF=skirtf, FrSkirtB=skirtb, FrSkirtS=skirts); TWICE = ('FrThigh', 'FrShin', 'FrFoot', 'FrSkirtS')
if __name__ == '__main__':
    only = os.environ.get('ONLY'); made = {n: f() for n, f in PARTS.items() if not only or n in only.split(',')}
    if os.environ.get('SAVE'): bpy.ops.wm.save_as_mainfile(filepath=os.environ['SAVE'], compress=True); print('FROST TRIS', sum(len(o.data.polygons) * (2 if n in TWICE else 1) for n, o in made.items())); sys.exit()          # single parts, for the portrait and for trying things out
    for i, o in enumerate(made.values()): o.location = (i * .7, 0, 0)
    for k in range(4): spear(k)
    icicle(); [crystals(k) for k in range(3)]; block(); shard(); print('FROST TRIS', sum(len(o.data.polygons) * (2 if n in TWICE else 1) for n, o in made.items())); export()

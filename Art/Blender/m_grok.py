# blender -b --factory-startup -t 4 -P m_grok.py -- [preview.png]
# Sculpts Grok the Hooker after Bart's picture: a fat pink brute with a grin from ear to ear, a leather harness, iron shackles, orange trousers,
# steel toe caps, a huge blunt hook on a chain, and his nail shotgun in four rarities with the scrap it spits.
# Same tools as the devil (m_hero.py) and the same rules: joints at the origin, front +X, limbs hang down -Z. The near side (towards the camera) is -Y.
# Style: big clean forms with flat planes, few colours, ink lines laid on the surface as thin black tubes. The light is painted by Toon.shader (_Ink).
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import m_hero as H
from m_hero import *
sc = H.sc
PAINT.update({
    'pink': ('d3938c', '84404c', 'e6b0a2', .92, 0, .10, .35), 'ink': ('0d0709', '0d0709', '0d0709', 1, 0, 0, 0), 'crease': ('4a1f2c', '4a1f2c', '4a1f2c', 1, 0, 0, 0), 'gash': ('8c2430', '4c1018', 'b04040', .6, 0, .1, 0), 'iris': ('a8482e', '7a2c1e', 'c86a40', .5, 0, 0, 0), 'mouth': ('6a1c20', '22060a', '9a3a38', .5, 0, .1, 0),
    'toot': ('f0b04c', '9a4c18', 'ffe6a4', .35, 0, .10, .55), 'eyew': ('f4ece2', 'b89a98', 'ffffff', .25, 0, .02, 0), 'nail': ('b4a6a8', '5c4a50', 'e2d8d6', .35, 0, .05, .4),
    'forged': ('5f4d57', '3a2b35', 'b09aa6', .35, 1, .03, .85), 'met': ('4a3b44', '1c1319', '8a7680', .35, 1, .05, .75), 'metd': ('342830', '140d12', '6a5862', .4, 1, .05, .75), 'capm': ('55454d', '21171c', '8c7a82', .35, 1, .05, .6), 'gold': ('9c5a26', '42200f', 'e0a052', .4, 1, .12, .8),
    'strap': ('3c2728', '170d10', '7e5444', .6, 0, .14, .85), 'lea': ('6e4030', '2c1514', 'b87848', .6, 0, .14, .8), 'glove': ('553634', '1f1117', '8a5848', .55, 0, .10, .5), 'dark': ('38262a', '150c11', '6c4c46', .6, 0, .10, .7),
    'oran': ('cc5f0e', '66260f', 'ee8c24', .8, 0, .12, .5), 'patch': ('765240', '35211e', 'a67c5c', .8, 0, .12, .5), 'sole': ('4e3834', '241618', '9a7862', .7, 0, .08, .9), 'hair': ('2a1f26', '0d080c', '5c4a56', .5, 0, .1, .4),
    'wood': ('8a5430', '3a1c12', 'c98a4c', .6, 0, .22, .7), 'rust': ('83503a', '35191a', 'c07e52', .6, 1, .25, .8), 'hot': ('ff7a24', 'c8380e', 'ffd27a', .4, 2.9, .3, 0)})

# ---- paint: flat colours with a few broad brush patches, plum in the hollows, light along the edges
def solid(f, m, tris, lo, hi, h=.006, **kw):
    if hasattr(f, 'forge'): return f.forge(m, **{k: v for k, v in kw.items() if k not in ('hide',)})
    kw.pop('sub', 0); return H.solid(f, m, tris * (.58 if m in ('pink', 'oran', 'dark') else .62), lo, hi, h, **kw)
def paint(p, scene):
    base, hol, worn, ro, me, nz, es = PAINT[p.m]; es = getattr(p, 'es', es); P, N = p.V, p.N; seed = sum(map(ord, p.m)); a, b = fbm(P, 7, seed), fbm(P * A(1, 1, .45), 17, seed + 5); C = mix(rgb(base), rgb(hol), ((ss(.52, .60, a) * .6 + ss(.50, .56, b) * .4) * nz * 1.6)[:, None]); C = mix(C, rgb(worn), ((ss(.44, .38, b)) * nz * 1.4)[:, None]); ao = np.ones(len(P), F)
    if scene:
        for h, w in ((.018, .35), (.05, .40), (.12, .35)): ao *= 1 - w * np.clip(1 - scene(P + N * h) / h, 0, 1)
    if getattr(p, 'rim', None) is not None: C = mix(C, rgb(worn), (p.rim * es * (.35 + .65 * ss(.40, .55, fbm(P, 12, seed + 9))))[:, None])
    elif p.f:
        e = .009; edge = (sum(p.f(P + A(*d) * s) for d in ((e, 0, 0), (0, e, 0), (0, 0, e)) for s in (1, -1)) - 6 * p.f(P)) / e; C = mix(C, rgb(hol), np.clip(-edge * .9, 0, .75)[:, None]); C = mix(C, rgb(worn), (ss(.16, .55, edge) * es)[:, None])
    if p.along is not None and p.m == 'toot': t = p.along[:, None]; C = mix(C * mix(.62, 1, np.clip(t * 2.4, 0, 1)), rgb(worn), ss(.45, .95, t) * .55)
    M = np.stack([np.full(len(P), ro, F), np.full(len(P), me, F)], 1)
    if me < 2 and p.m not in ('ink', 'crease'): C = C * mix(rgb('4a2c42'), 1, ao[:, None])
    al = np.zeros(len(P), F) if p.team is True else np.ones(len(P), F) if p.team is False else 1 - np.clip(p.team(P), 0, 1).astype(F)
    if p.hook: r = p.hook(C, M, P, N); C, M = r[0], r[1]; al = r[2] if len(r) > 2 else al
    p.C = np.concatenate([np.clip(C, 0, 1), al[:, None]], 1).astype(F); p.M = M
H.paint = paint
def tint(h, k, how=mix): return lambda C, M, P, N: (how(C, rgb(h), np.clip(k(P), 0, 1)[:, None]), M)
def both(*hs):
    def hook(C, M, P, N):
        for h in hs: C, M = h(C, M, P, N)[:2]
        return C, M
    return hook
def ball(c, r, soft=.5): c = A(*c); return lambda P: ss(r, r * (1 - soft), ln(P - c))

# ---- forms
def frame(d, up): d = unit(A(*d)); u = A(*up); u = u - d * (u @ d); u = unit(u) if ln(u) > .02 else unit(np.cross(d, A(.3, .8, .2))); return np.stack([d, np.cross(u, d), u], 1)
def obx(c, M, h, bev):
    c, h = A(*c), A(*h)
    def f(P): q = np.abs((P - c) @ M) - h; d = q.max(1); return np.maximum(d, np.maximum(np.maximum(q[:, 0] + q[:, 1], q[:, 1] + q[:, 2]), q[:, 0] + q[:, 2]) * .7071 + bev * .7071)
    f.forge = lambda m, **kw: forge([c - M[:, 0] * h[0], c + M[:, 0] * h[0]], [h[1]] * 2, [h[2]] * 2, bev, M[:, 2], m, f, **kw); return f
def beam(pts, w, t, bev, up, ends=0.0, k=0):
    """A bar forged in straight pieces through the points: w half its width in the plane of the bend, t half its thickness along up."""
    pts = [A(*p) for p in pts]; n = len(pts) - 1; w = [w] * (n + 1) if np.isscalar(w) else w; t = [t] * (n + 1) if np.isscalar(t) else t; ds = [unit(pts[i + 1] - pts[i]) for i in range(n)]; loop = n > 2 and ln(pts[0] - pts[-1]) < 1e-3; segs = []
    for i in range(n):
        L = float(ln(pts[i + 1] - pts[i])); cuts = []
        for j, q, s in ((i - 1, pts[i], -1), (i + 1, pts[i + 1], 1)):
            if loop: j %= n
            cuts.append((unit(ds[i] + ds[j]) * s, q) if 0 <= j < n else (ds[i] * s, q + ds[i] * s * ends))          # clean mitres between the pieces
        segs.append((pts[i], frame(ds[i], up), L, w[i], w[i + 1], t[i], t[i + 1], cuts))
    def one(sg):
        a, M, L, w0, w1, t0, t1, cuts = sg
        def f(P):
            q = (P - a) @ M; h = np.clip(q[:, 0] / L, -.3, 1.3); x, y = np.abs(q[:, 1]) - (w0 + (w1 - w0) * h), np.abs(q[:, 2]) - (t0 + (t1 - t0) * h); d = np.maximum(np.maximum(x, y), (x + y + bev) * .7071)
            for nn, c in cuts: d = np.maximum(d, (P - c) @ nn)
            return d
        return f
    f = U(*[one(g) for g in segs], k=k); f.forge = lambda m, **kw: forge(pts if not ends else [pts[0] - ds[0] * ends] + pts[1:-1] + [pts[-1] + ds[-1] * ends], w, t, bev, up, m, f, **kw); return f
def forge(pts, w, t, bev, up, m, f, sub=1, **kw):
    """The exact mesh of a beam: flat planes that meet in narrow bevels, light along the edges. A closed path makes a ring."""
    pts = [A(*p) for p in pts]; n = len(pts) - 1; loop = n > 2 and ln(pts[0] - pts[-1]) < 1e-3; ds = [unit(pts[i + 1] - pts[i]) for i in range(n)]; V, N, X, T = [], [], [], []; Q = 4 + 2 * (sub - 1); ins = [0, *np.linspace(.18, .82, Q - 2), 1]; first = None; base = 0
    def prof(wi, ti, b, k=1.0):
        o = []
        for a, c in ((1, 0), (0, 1), (-1, 0), (0, -1)):
            for q in ins: s = q * 2 - 1; o.append((a * wi - c * s * (wi - b), c * ti + a * s * (ti - b), a, c, 1.0 if q in (0, 1) else 0.0))
        return np.array(o, F)
    K = 4 * Q; rings = 0
    def ring(P, Nn, e): nonlocal rings; V.append(P); N.append(Nn); X.append(e); rings += 1
    for i in range(n):
        M = frame(ds[i], up); L = float(ln(pts[i + 1] - pts[i])); b = min(bev, *(np.array([w[i], w[i + 1], t[i], t[i + 1]]) * .8)); A0, A1 = prof(w[i], t[i], b), prof(w[i + 1], t[i + 1], b); E = []
        for j, q, Z in ((i - 1, pts[i], A0), (i + 1, pts[i + 1], A1)):
            if loop: j %= n
            P = q + Z[:, :1] * M[:, 1] + Z[:, 1:2] * M[:, 2]
            if 0 <= j < n: nn = unit(ds[i] + ds[j]); P = P + ds[i] * (((q - P) @ nn) / (ds[i] @ nn))[:, None]
            else: P = P - ds[i] * (b if j > 0 else -b)
            E.append(P)
        Nn = unit(A0[:, 2:3] * M[:, 1] + A0[:, 3:4] * M[:, 2]); g = min(.012 / max(L, .013), .2)
        if i == 0 and not loop: Z = prof(w[0] - b, t[0] - b, b * .08); ring(pts[0] + (Z[:, :1] * M[:, 1] + Z[:, 1:2] * M[:, 2]) * .84, np.repeat(-ds[0][None], K, 0), np.zeros(K, F)); ring(pts[0] + Z[:, :1] * M[:, 1] + Z[:, 1:2] * M[:, 2], np.repeat(-ds[0][None], K, 0), np.ones(K, F))
        for h, e in ((g * .4, .35), (g * 1.4, 0), *[(x, 0) for x in np.linspace(g * 1.4, 1 - g * 1.4, sub + 1)[1:-1]], (1 - g * 1.4, 0), (1 - g * .4, .35)): h = 0 if (h < g * .9 and i == 0 and not loop) else 1 if (h > 1 - g * .9 and i == n - 1 and not loop) else h; ring(E[0] + (E[1] - E[0]) * h, Nn, np.maximum(A0[:, 4], e))
        if i == n - 1 and not loop: Z = prof(w[-1] - b, t[-1] - b, b * .08); ring(pts[-1] + Z[:, :1] * M[:, 1] + Z[:, 1:2] * M[:, 2], np.repeat(ds[-1][None], K, 0), np.ones(K, F)); ring(pts[-1] + (Z[:, :1] * M[:, 1] + Z[:, 1:2] * M[:, 2]) * .84, np.repeat(ds[-1][None], K, 0), np.zeros(K, F))
    for i in range(rings - (0 if loop else 1)):
        a, c = i * K, (i + 1) % rings * K
        for j in range(K): k = (j + 1) % K; T += [(a + j, a + k, c + j), (a + k, c + k, c + j)]
    if not loop: T += [q for j in range(1, K - 1) for q in ((0, j + 1, j), ((rings - 1) * K, (rings - 1) * K + j, (rings - 1) * K + j + 1))]
    V = np.concatenate(V); T = np.array(T); T = T[ln(np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]])) > 2e-7]
    return add(Piece(V.astype(F), T, np.concatenate(N).astype(F), m, f), rim=np.concatenate(X), **kw)
def bound(pts, r): p = np.array(pts, F); return p.min(0) - r, p.max(0) + r
def bar(pts, w, t, bev, up, m, tris, h=.0062, ends=0.0, k=0, **kw): f = beam(pts, w, t, bev, up, ends, k); lo, hi = bound(pts, max(np.max(w), np.max(t)) * 1.5 + .02 + ends); return solid(f, m, tris, lo, hi, h, **kw)
def curve(pts, n):
    p = np.array(pts, F); p = np.concatenate([[2 * p[0] - p[1]], p, [2 * p[-1] - p[-2]]]); k = np.linspace(0, len(pts) - 1 - 1e-4, n); i = k.astype(int); t = (k - i)[:, None].astype(F); a, b, c, d = p[i], p[i + 1], p[i + 2], p[i + 3]; return ((2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3) * .5).astype(F)
def lay(f, pts, n, relax=6):
    """A path over the surface f: pulled taut, but never inside."""
    q = np.array([stick(f, p)[0] for p in curve(pts, n)], F)
    for _ in range(relax): q[1:-1] = (q[:-2] + q[1:-1] * 2 + q[2:]) / 4; d = f(q); N = normals(f, q, .004); q = q - N * np.minimum(d, 0)[:, None]
    return q
def line(f, pts, r=.0045, m='ink', n=None, lift=.0012, taper=1, hook=None):
    """An ink stroke on the surface f, thin at both ends."""
    n = (n or max(4, len(pts) * 3)) * (3 if HI else 1); q = lay(f, pts, n, 1); N = normals(f, q, .004); k = np.linspace(0, 1, n); rad = (r * ((np.sin(k * math.pi) ** .55) * taper + (1 - taper) + .06))[:, None]; S = unit(np.cross(N, unit(np.gradient(q, axis=0)))); V = np.stack([q + S * rad - N * .002, q + N * (lift + rad * .7), q - S * rad - N * .002], 1).reshape(-1, 3); T = []
    for i in range(n - 1):
        for a in (i * 3, i * 3 + 1): T += [(a, a + 3, a + 1), (a + 1, a + 3, a + 4)]
    return add(Piece(V.astype(F), np.array(T), np.stack([unit(N + S * .7), N, unit(N - S * .7)], 1).reshape(-1, 3).astype(F), m, None, 0), **({'hook': hook} if hook else {}))
def strap(f, pts, w, m='strap', n=26, th=.016, relax=8, hook=None, cap=True, q=None):
    """A leather strap lying on f, with light worn edges."""
    n = n * 3 if HI else n; q = lay(f, pts, n, relax * (6 if HI else 1)) if q is None else q; n = len(q); Nn = normals(f, q, .012); T = unit(np.gradient(q, axis=0)); S = unit(np.cross(Nn, T)); Nn = np.cross(T, S); prof = [(-1, -.012, -1, 0), (-1, th * .75, -.8, .6), (-.80, th, -.1, 1), (-.62, th * .93, 0, 1), (.62, th * .93, 0, 1), (.80, th, .1, 1), (1, th * .75, .8, .6), (1, -.012, 1, 0)]; k = len(prof); V, N, X = [], [], []
    for a, h, ns, nn in prof: V.append(q + S * (a * w) + Nn * h); N.append(unit(S * ns + Nn * nn)); X.append(np.full(n, abs(a), F))
    V, N, X = [np.stack(z, 1).reshape(-1, *z[0].shape[1:]) for z in (V, N, X)]; tr = []
    for i in range(n - 1):
        for j in range(k - 1): a = i * k + j; tr += [(a, a + k, a + 1), (a + 1, a + k, a + k + 1)]
    if cap:
        for i in (0, n - 1): tr += [((i * k, i * k + j + 1, i * k + j) if i else (i * k, i * k + j, i * k + j + 1)) for j in range(1, k - 1)]
    base, dk, hi = [rgb(PAINT[m][j]) for j in (0, 1, 2)]
    def hk(C, M, P, N_): g = fbm(P, 15, 7); C = mix(base, dk, (ss(.50, .58, g) * .45)[:, None]); C = mix(C, dk, (ss(.62, .60, X) * ss(.52, .60, X) * .7)[:, None]); C = mix(C, hi, (ss(.70, .82, X) * (.55 + .45 * ss(.4, .5, fbm(P, 22, 3))))[:, None]); return hook(C, M, P, N_) if hook else (C, M)
    p = add(Piece(V.astype(F), np.array(tr), N.astype(F), m, None, 1), hook=hk); p.path = q; return p
def near(q, r):
    """1 close to the path q, 0 beyond r: the shade under a strap."""
    q = np.array(q, F)[::2]; return lambda P: ss(r, r * .35, np.sqrt(np.min([((P - c) ** 2).sum(1) for c in q], 0)))
def at_(f, p, d, up):
    """Point where a ray from p along d meets f, and a frame there: x out of the surface, z along up."""
    q, n = on(f, p, d, 2); return q, frame(n, up)
def buckle(f, c, up, a, b, r=.011, m='met', lift=.012, tris=260):
    """A square iron loop lying on f at c."""
    q, n = stick(f, c); M = frame(n, up); q = q + n * lift; P4 = [q + M[:, 1] * (y * a) + M[:, 2] * (z * b) for y, z in ((-1, -1), (1, -1), (1, 1), (-1, 1), (-1, -1))]; fs = beam(P4, r, r * .8, r * .4, n); lo, hi = bound(P4, .04); solid(fs, m, tris, lo, hi, .0052); return q, M
def stitch(f, pts, n, w=.016, r=.0042, m='gash'):
    """An old cut, sewn up."""
    line(f, pts, r, m); q = lay(f, pts, n + 2, 1); g = np.random.default_rng(n)
    for i in range(1, n + 1): t = unit(q[i + 1] - q[i - 1]); nn = normals(f, q[i:i + 1], .004)[0]; s = unit(np.cross(nn, t) + t * g.normal(0, .35)); line(f, [q[i] - s * w, q[i], q[i] + s * w], r * .72, 'ink' if i % 2 else m, 4)
def clink(c, M, L=.090, W=.058, r=.0205, m='metd', tris=420, gap=None):
    """A heavy chain link with flat planes: long side along the first axis of M, lying in the plane of its first two."""
    c = A(*c); P8 = [(L, .45 * W), (.55 * L, W), (-.55 * L, W), (-L, .45 * W), (-L, -.45 * W), (-.55 * L, -W), (.55 * L, -W), (L, -.45 * W), (L, .45 * W)]; P8 = P8[gap:] + P8[1:gap] if gap else P8; pts = [c + M[:, 0] * x + M[:, 1] * y for x, y in P8]; return bar(pts, r, r, r * .55, M[:, 2], m, tris, .0058)

# ---- trunk. Origin: the spine at the hips
def torso_f():
    belly = ell((.125, 0, .285), (.400, .450, .325)); low = ell((.10, 0, .16), (.385, .425, .215)); chest = ell((-.03, 0, .565), (.320, .450, .265)); hump = ell((-.15, 0, .700), (.255, .400, .215)); pec = U(ell((.155, -.275, .580), (.185, .215, .135), rot=(.18, .16, -.15)), ell((.170, .215, .575), (.185, .225, .135), rot=(-.18, .16, 0))); side = Mir(ell((-.03, .30, .30), (.24, .165, .150))); trap = Mir(rc((-.10, .10, .78), (-.05, .42, .700), .13, .12))
    f = U(U(belly, low, k=.05), U(chest, hump, trap, k=.10), k=.045); f = U(f, side, k=.03); return U(f, pec, k=.022)
def torso():
    b = torso_f(); s1 = lay(b, [(-.30, -.30, .85), (-.06, -.36, .84), (.11, -.32, .77), (.23, -.22, .665)], 22, 8); ring = stick(b, (.29, -.180, .600))[0]; s2 = lay(b, [ring, (.37, -.03, .555), (.43, .16, .465), (.35, .36, .33), (.17, .45, .18), (.02, .44, .06)], 30, 8); s3 = lay(b, [ring, (.36, -.22, .50), (.43, -.25, .38), (.43, -.27, .27)], 16, 4); s4 = lay(b, [(-.25, .28, .86), (-.02, .31, .82), (.18, .30, .70), (.30, .27, .55), (.38, .23, .42)], 20, 6)
    nip = [on(b, (.6, y, z), (-1, 0, 0), 2)[0] for y, z in ((-.335, .590), (.235, .600))]; nav = on(b, (1, .035, .205), (-1, 0, 0), 2)[0]; shade = near(np.concatenate([s1, s2, s3, s4]), .085)
    def skin(C, M, P, N):
        C = mix(C, rgb('c06a68'), (ss(.50, .62, fbm(P, 5, 4)) * .16 + ball((.45, 0, .12), .30)(P) * .16 + ball((.0, -.45, .78), .20)(P) * .22)[:, None]); C = mix(C, rgb('f0bcae'), (ball((.40, -.05, .42), .22)(P) * .35)[:, None])
        C = C * mix(rgb('a06a78'), 1, (1 - shade(P) * .75)[:, None])
        for q in nip: C = mix(C, rgb('c86a5c'), ball(q, .050, .7)(P)[:, None] * .6)
        d = ln(P - nav); M[:, 0] = np.where(d < .03, .86, M[:, 0]); C = mix(C, rgb('7a3a2c'), ss(.024, .014, d)[:, None]); C = mix(C, rgb('c8906a'), (ss(.040, .026, d) * ss(.018, .026, d) * .7)[:, None]); return C, M
    s = solid(Cut(b, ell(tuple(nav), (.022, .018, .020)), k=.015), 'pink', 17000, (-.48, -.62, -.12), (.62, .62, .98), .0072, hook=skin)
    for q in nip: n = normals(b, q[None], .004)[0]; solid(ell(tuple(q + n * .004), (.019, .021, .021)), 'pink', 90, q - .05, q + .05, .006, line=.6, hook=lambda C, M, P, N: (C * 0 + rgb('d0522c'), M * A(.9, 1)))
    # folds and creases, drawn as the picture draws them
    for pts, r, m in (([(.02, -.47, .53), (.16, -.43, .485), (.28, -.36, .450), (.36, -.28, .440), (.40, -.23, .455)], .0062, 'ink'), ([(.42, .08, .465), (.39, .25, .45), (.27, .38, .47)], .0052, 'ink'), ([(-.10, -.47, .43), (.05, -.48, .37), (.17, -.45, .345)], .0050, 'crease'), ([(-.12, -.46, .20), (.03, -.48, .15), (.17, -.45, .155)], .0050, 'crease'), ([(.30, -.36, .60), (.25, -.41, .53)], .0040, 'crease'), ([(.45, -.02, .445), (.475, .02, .425)], .0040, 'crease'), ([(.40, .05, -.01), (.43, .09, .03), (.44, .12, .06)], .0040, 'crease'), ([(.50, .05, .25), (.505, .065, .31), (.49, .08, .36)], .0034, 'crease'), ([(.33, .33, .10), (.31, .36, .15)], .0038, 'crease')): line(b, pts, r, m)
    # old cuts on the belly and by the shoulder
    stitch(b, [(.46, -.135, .325), (.48, -.09, .37), (.475, -.03, .425)], 5, .024, .0050); line(b, [(.47, -.06, .455), (.49, -.005, .395)], .0045, 'gash'); stitch(b, [(.45, -.14, .13), (.46, -.12, .18), (.47, -.10, .21)], 2, .018, .0045); line(b, [(.13, -.49, .45), (.10, -.49, .40)], .004, 'gash')
    # the harness
    strap(b, None, .074, 'strap', th=.032, q=s1); strap(b, None, .052, 'strap', th=.025, q=s2); strap(b, None, .040, 'strap', th=.021, q=s3); strap(b, None, .048, 'strap', th=.022, q=s4)
    n = unit(normals(b, ring[None], .01)[0] * .4 + A(.75, -.55, .25)); Mf = frame(n, (0, .3, 1)); solid(beam([ring + n * .050 + (Mf[:, 1] * math.cos(a) + Mf[:, 2] * math.sin(a)) * .086 for a in (i * math.tau / 8 for i in range(9))], .0180, .0200, .009, n), 'met', 620, ring - .15, ring + .15, .0056)
    for q, up, a, b_ in ((s1[12], s1[13] - s1[11], .078, .032), (s2[8], s2[9] - s2[7], .064, .030), (s2[19], s2[20] - s2[18], .062, .032), (s3[4], s3[5] - s3[3], .050, .018), (s4[12], s4[13] - s4[11], .058, .026)): buckle(b, q, up, a, b_, .014, 'met', .026)
    for q in (s1[5], s1[8], s2[13], s2[15], s3[8], s3[10]): p, n = stick(b, q); rivet(p + n * .015, n, .0085, 'gold')
    # the pouch that hangs from the harness on the near side: a flap like a beam, a dark box under it
    p, n = stick(b, (.40, -.285, .235)); M = frame(n, (.10, -.25, 1)); q = p + n * .045; solid(obx(q - M[:, 2] * .065, M, (.050, .068, .085), .022), 'dark', 420, q - .22, q + .22, .0066); solid(obx(q + M[:, 2] * .035 + n * .008, M, (.058, .092, .024), .014), 'lea', 320, q - .22, q + .22, .0062); solid(obx(q + M[:, 2] * .020 + M[:, 1] * -.088 + n * .012, M, (.030, .020, .036), .010), 'lea', 160, q - .2, q + .2, .0062)
    # the holster ring on the far hip
    p, n = stick(b, (.10, .46, .16)); M = frame(n, (0, 0, 1)); solid(obx(p + n * .030, M, (.034, .055, .110), .020), 'dark', 320, p - .2, p + .2, .0066); clink(p + n * .062 + A(0, 0, -.02), np.stack([M[:, 2], M[:, 1], M[:, 0]], 1), .075, .045, .015, 'metd', 260)
    return close('GTorso')
def pack():
    """What he lugs on his back: a rolled hide on a yoke and three lengths of ship's chain that stick up behind his head. Origin: on the hump."""
    roll = U(rc((-.03, -.27, .085), (-.03, .27, .085), .115, .110), rc((-.13, -.24, .02), (-.13, .24, .02), .11, .11), k=.02); solid(Disp(roll, 9, .02, 3), 'lea', 1500, (-.30, -.44, -.13), (.12, .44, .24), .0085, hook=tint('a8621e', lambda P: ss(.05, .13, P[:, 2] + .08 * (fbm(P, 10, 5) - .5)) * .6))
    for y in (-.20, .02, .22): strap(roll, [(.085, y, .03), (.04, y, .15), (-.03, y, .19), (-.13, y, .14), (-.24, y, .05)], .030, 'strap', 14, .016, 3)
    g = np.random.default_rng(4)
    for i in range(9): y = -.26 + i * .062; p = A(-.03 + g.normal(0, .02), y, .165); tube([p, p + A(-.02, g.normal(0, .025), .045 + .03 * g.random()), p + A(-.06, g.normal(0, .05), .070 + .04 * g.random())], [.016, .013, .002], 'oran' if i % 3 else 'gold', 5, .5, line=.8)
    solid(cy((-.02, -.285, .055), .070, .035, .015, X90, n=8), 'dark', 260, (-.12, -.36, -.05), (.08, -.22, .15), .0064)
    # the open hook beside his head, the ring lower on the shoulder, the square block at the elbow
    v = A(.7071, .7071, 0); w = A(-.7071, .7071, 0) * -1; Z = A(0, 0, 1)
    def flat(pts, c, w_, t, m, tris, ends=.0, **k): bar([A(*c) + v * a + Z * b for a, b in pts], w_, t, .014, w, m, tris, .0066, ends, **k)
    flat([(.050, -.13), (.062, -.03), (.058, .055), (.012, .118), (-.058, .128), (-.118, .082), (-.122, .010), (-.070, -.045)], (-.10, -.10, .300), [.056, .054, .052, .054, .055, .052, .044, .024], [.050, .050, .049, .049, .049, .047, .042, .026], 'metd', 1100, .01)
    for z, h in ((-.135, .034), (-.200, .046)): solid(obx(A(-.10, -.10, .300) + v * .05 + Z * z, frame(Z, w), (h * .8, .092 + (z < -.15) * .02, .082), .020), 'dark' if z < -.15 else 'metd', 260, (-.26, -.28, .02), (.12, .12, .32), .0066)
    flat([(math.cos(a) * .094 * k, math.sin(a) * .094 * k) for a, k in zip([math.pi / 6 + i * math.pi / 3 for i in range(7)], (1, 1.12, 1, 1.06, 1, 1.10, 1))], (-.212, -.342, .150), .034, .044, 'met', 1000)
    # chain down from the ring, under the shoulder and up to the shackle at the elbow
    c = A(-.262, -.540, -.080); path = curve([(-.215, -.330, .030), (-.200, -.330, -.060), (-.215, -.400, -.120), (-.255, -.480, -.110), c + v * .02], 6)
    for i in range(5): d = path[i + 1] - path[i]; clink((path[i] + path[i + 1]) / 2, frame(d, unit(w + unit(np.cross(d, w)) * (1.6 if i % 2 else -.5))), .062, .044, .0215, 'metd', 300)
    path = curve([(-.16, -.02, .16), (-.215, .10, .12), (-.225, .22, .10), (-.17, .33, .02)], 6)
    for i in range(5): d = path[i + 1] - path[i]; clink((path[i] + path[i + 1]) / 2, frame(d, A(0, 0, 1) if i % 2 else A(-1, .3, .3)), .064, .044, .0215, 'metd', 300)
    solid(U(obx(c, frame(v, Z), (.066, .054, .066), .026), obx(c + v * .066 - Z * .058, frame(v, Z), (.034, .050, .054), .020)), 'met', 520, c - .2, c + .2, .0066)
    return close('GPack')
def belt_f(b): return And(Grow(b, .020), lambda P: np.abs(P[:, 2] + .20 * P[:, 0] * 0 - .010 + .055 * ss(.05, .35, P[:, 0])) - .036, k=.006)
def patchy(f, spots):
    """Sewn on patches: a point on f, half sizes and a turn."""
    for c, a, b, r in spots:
        q, n = stick(f, c); M = frame(n, (math.sin(r), 0, math.cos(r))); quad = lambda P, M=M, q=q, a=a, b=b: np.maximum(np.maximum(np.abs((P - q) @ M[:, 1] + .18 * ((P - q) @ M[:, 2])) - a, np.abs((P - q) @ M[:, 2] - .15 * ((P - q) @ M[:, 1])) - b), .0 - (P - q) @ n - .04); solid(And(Grow(f, .009), quad, k=.004), 'patch', 260, q - .13, q + .13, .0062, hide=[Grow(f, .001)])
        for t in (-.6, .0, .6):
            for e in (-1, 1): line(Grow(f, .010), [q + M[:, 1] * (a * t) + M[:, 2] * (e * b * .74), q + M[:, 1] * (a * t) + M[:, 2] * (e * b * 1.22)], .0032, n=3)
def grubby(P): return ss(.52, .62, fbm(P, 8, 12)) * .35
def pelvis():
    b = U(ell((.02, 0, -.030), (.345, .385, .150)), Mir(ell((.0, .19, -.09), (.21, .20, .13))), k=.05); f = lambda P: b(P) - .008 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 9 + 5 * vn(P, 6, 6)) * ss(.0, -.08, P[:, 2]); f2 = And(f, lambda P: P[:, 2] - .045); solid(f2, 'oran', 1900, (-.40, -.46, -.27), (.42, .46, .10), .0085, hook=tint('8a3a10', grubby)); 
    for pts in ([(.33, -.02, -.07), (.30, -.02, -.13), (.22, -.02, -.17)], [(.34, -.12, -.06), (.31, -.17, -.11)], [(.30, .20, -.06), (.27, .22, -.12)], [(.12, -.38, -.05), (.14, -.38, -.12)]): line(f, pts, .0050)
    # the torn flap of orange cloth above the near pocket
    q, n = stick(f, (.25, -.31, -.02)); M = frame(n, (0, 0, 1)); T = q + n * .030; tube([T + M[:, 2] * .05, T - M[:, 2] * .03 + n * .012, T - M[:, 2] * .10 + n * .004], [.052, .046, .004], 'oran', 5, .35, up=tuple(n)); line(f, [q + M[:, 1] * .06 + M[:, 2] * .03, q + M[:, 1] * .05 - M[:, 2] * .08], .006)
    solid(belt_f(b), 'lea', 1500, (-.42, -.48, -.12), (.46, .48, .10), .0075, hide=[Grow(b, .004)], hook=tint('2a1614', lambda P: ss(.006, .0, np.abs(np.abs(P[:, 2] - .010 + .055 * ss(.05, .35, P[:, 0])) - .024)) * .6))
    q, n = on(Grow(b, .024), (.9, .02, -.045), (-1, 0, 0), 2); M = frame(n, (0, 0, 1)); P4 = [q + n * .010 + M[:, 1] * (y * .092) + M[:, 2] * (z * .040) for y, z in ((-1, -1), (1, -1), (1, 1), (-1, 1), (-1, -1))]; solid(beam(P4, .017, .016, .008, n), 'gold', 520, q - .16, q + .16, .0056); solid(obx(q + n * .004, M, (.010, .066, .016), .005), 'capm', 200, q - .12, q + .12, .0056)
    for y in (-.20, -.31): q, n = on(Grow(b, .024), (.9, y, -.030), (-1, 0, 0), 2); M = frame(n, (0, 0, 1)); solid(obx(q + n * .006, M, (.012, .020, .050), .007), 'strap', 150, q - .1, q + .1, .0060)
    return close('GPelvis')

# ---- head. Origin: under the chin. The grin runs in polar coordinates round the head: t is 0 at the nose, 1 in the corners
MOUTH = 1.05
def grin(P): t = np.abs(np.arctan2(P[:, 1], P[:, 0] + .02)) / MOUTH; return t, .300 + .092 * t ** 2, .118 + .272 * np.minimum(t, 1.4) ** 3.0
def gap(P):
    """Below zero inside the open mouth, roughly in metres."""
    t, a, b = grin(P); return np.maximum(np.maximum(P[:, 2] - a, b - P[:, 2]), (t - 1) * .2)
def skull0():
    cran = ell((-.015, 0, .395), (.212, .205, .200)); face = ell((.018, 0, .205), (.250, .262, .205)); chin = ell((.058, 0, .085), (.240, .262, .130)); cheek = Mir(ell((.085, .150, .345), (.082, .072, .055))); return U(U(cran, face, k=.10), chin, cheek, k=.06)
def skull():
    f0 = skull0(); brow = U(rc((.115, -.155, .515), (.202, -.042, .446), .016, .036), rc((.115, .160, .492), (.196, .045, .442), .014, .028), rc((.160, -.140, .478), (.208, -.066, .444), .012, .021), k=.02); nose = U(ell((.232, 0, .378), (.052, .050, .034)), Mir(ell((.208, .050, .362), (.036, .032, .028))), rc((.180, 0, .455), (.222, 0, .395), .040, .040), k=.02); f = U(U(f0, brow, k=.055), nose, k=.028)
    f = Cut(f, ell((.206, -.104, .426), (.040, .046, .056)), ell((.222, .106, .418), (.030, .030, .030)), k=.014); nost = Mir(ell((.272, .020, .357), (.014, .011, .009))); f = Cut(f, nost, k=.006); lip = lambda P: f(P) - (.014 + .012 * ss(.27, .20, P[:, 2])) * np.exp(-((gap(P) - .012) / .022) ** 2) * ss(.0, .06, P[:, 0]) * ss(1.25, .95, grin(P)[0]); inner = ell((-.02, 0, .24), (.150, .170, .20)); return Cut(lip, And(lambda P: gap(P), Neg(inner), k=.01), k=.006), f0
EYES = (((.166, -.098, .424), .0430), ((.206, .104, .418), .0165))
def head():
    f, f0 = skull()
    def skin(C, M, P, N):
        g = gap(P); t = grin(P)[0]; fr = ss(-.02, .05, P[:, 0]) * ss(1.3, 1.0, t); hole = (((P - A(-.02, 0, .24)) * N).sum(1) < -.01) | (f0(P) < -.028) & (P[:, 2] < .37); hole &= (P[:, 2] < .40) & (P[:, 2] > .08) & (P[:, 0] > -.1); inside = np.maximum(ss(-.004, -.014, g) * fr, hole); k = np.exp(-((g - .004) / .017) ** 2) * fr; deep = ss(.25, .15, ln((P - A(-.02, 0, .24)) * A(1, .93, .8)))
        C = mix(C, rgb('b4545a'), (ball((.14, -.15, .345), .12, .8)(P) * .35 + ball((.14, .15, .345), .12, .8)(P) * .35 + ball((.26, 0, .36), .06)(P) * .30 + ball(EYES[0][0], .085, .6)(P) * .40 + ball(EYES[1][0], .06, .6)(P) * .40)[:, None]); C = mix(C, rgb('eab4a8'), (ball((.02, -.10, .53), .16)(P) * .35)[:, None])
        C = mix(C, mix(rgb('b8443e'), rgb('d8786c'), ss(.24, .20, P[:, 2])[:, None]), (k * .85)[:, None]); C = mix(C, mix(rgb('7a2022'), rgb('22060a'), np.clip(deep, 0, 1)[:, None]), inside[:, None]); M[:, 1] = np.where(inside > .3, -.5, M[:, 1]); M[:, 0] = np.where(inside > .25, .88, M[:, 0]); return C, M
    solid(f, 'pink', 24000, (-.30, -.34, -.05), (.34, .34, .64), .0052, hook=skin)
    # eyes: the near one wide open, the far one squinting
    for (c, r), look, pr in zip(EYES, ((.86, -.33, -.24), (.90, -.10, -.10)), (.17, .24)):
        c = A(*c); d = unit(A(*look)); solid(ell(tuple(c), (r, r, r * 1.22)), 'eyew', 420 if r > .04 else 260, c - .07, c + .07, .0052, hook=lambda C, M, P, N, c=c, d=d, r=r, pr=pr: (mix(mix(C, rgb('c08a86'), ss(.75, 1.1, 1 - (P - c) @ d / r)[:, None] * .7), rgb('140a0c'), 0), M * 0 + A(.9, 2.8)))
        (rivet(c + d * r * .99, d, r * (pr + .09), 'iris', .12), rivet(c + unit(d + A(-.1, -.42, .20)) * r * 1.0, unit(d + A(-.1, -.42, .20)), r * .10, 'iris', .15)) if r > .04 else None; rivet(c + d * r * 1.03, d, r * pr, 'ink', .2)
    fe = U(f, ell((.166, -.098, .424), (.0435, .0435, .0435 * 1.22))); line(fe, [(.112, -.168, .438), (.146, -.156, .474), (.188, -.124, .472), (.216, -.084, .444), (.232, -.052, .404)], .0085, n=20, taper=.7); line(f, [(.130, -.158, .392), (.170, -.142, .364), (.212, -.092, .366), (.224, -.062, .392)], .0036, 'gash', n=14)
    q, n = stick(f, (.215, .104, .418)); line(f, [(.226, .066, .420), (.222, .090, .446), (.205, .132, .444)], .0095); line(f, [(.226, .072, .410), (.218, .104, .392), (.200, .134, .404)], .0075)
    PO = lambda *q: [on(f, (-.02 + .5 * math.cos(a), .5 * math.sin(a), z), (-math.cos(a), -math.sin(a), 0), 1)[0] for a, z in q]
    # frown, nose, cheeks, chins
    for pts, r in (([(.262, -.045, .352), (.245, -.066, .364), (.232, -.060, .384)], .0050), ([(.268, -.030, .347), (.280, 0, .342), (.268, .030, .347)], .0050), ([(-.02, -.262, .150), (.10, -.240, .080), (.215, -.12, .048), (.250, .02, .045), (.21, .14, .055)], .0050)): line(f, pts, r)
    # teeth: small ones above, a fence of tusks below
    def tooth(ph, low, l, r, blunt, tilt=0):
        c = A(math.cos(ph), math.sin(ph), 0); o = A(-.02, 0, 0); q = (o + c * .2)[None]; _, a, b = grin(q); z = float(b[0]) - .012 if low else float(a[0]) + .012; s = on(f0, o + c * .5 + A(0, 0, z), -c, 1)[0]; p = s - c * ((.026 - .030 * max(0, ph - .3)) if low else .034); d = unit(A(0, 0, 1 if low else -1) + c * (.10 if low else .0) + A(-math.sin(ph), math.cos(ph), 0) * tilt); pts = [p - d * .015, p + d * l * .35 + c * .006, p + d * l * .75 + c * .006, p + d * l]
        n = 5 if not HI else 14; V = r * np.array([1.0, 1.04, .82 if blunt else .60, .52 if blunt else .10]); tube(pts, V, 'toot', 5, .78, up=tuple(c), line=.75)
    for i, (l, r) in enumerate(((.040, .015), (.052, .018), (.042, .015), (.052, .018), (.042, .016), (.054, .019), (.046, .016), (.050, .017), (.040, .015))): tooth((-4 + i) * .195, False, l, r, i % 2 == 1, .05 * (i % 2 * 2 - 1))
    for ph, l, r, bl, ti in ((-.88, .055, .018, 0, .15), (-.70, .092, .028, 0, .12), (-.46, .130, .040, 0, .10), (-.215, .066, .032, 1, -.10), (.02, .084, .027, 1, .06), (.235, .072, .031, 1, -.06), (.46, .125, .035, 0, .02), (.68, .145, .037, 0, -.10), (.88, .070, .022, 0, -.20)): tooth(ph, True, l, r, bl, ti)
    # the ear on the near side, small and pointed
    ear = lambda s: At(U(ell((0, 0, 0), (.056, .020, .080)), rc((-.004, 0, .045), (-.028, .0, .130), .034, .006), k=.03), (-.055, s * .222, .375), (s * -.30, 0, s * -.45)); 
    for s in (-1, 1): e = Cut(ear(s), At(ell((.010, s * .016, .004), (.036, .015, .062)), (-.055, s * .222, .375), (s * -.30, 0, s * -.45)), k=.008); c = A(-.055, s * .222, .375); solid(e, 'pink', 700, c - .18, c + .20, .0056, hook=tint('6a2430', ball(c + A(.005, s * .010, .005), .070, .3)))
    # three black tufts tied on the crown
    for pts, rd in (([(-.145, -.01, .550), (-.180, -.04, .600), (-.225, -.085, .612), (-.262, -.125, .585)], [.014, .026, .023, .003]), ([(-.140, .0, .555), (-.155, -.005, .625), (-.170, -.030, .680), (-.205, -.075, .690)], [.014, .027, .024, .003]), ([(-.135, .01, .555), (-.13, .045, .620), (-.135, .060, .670), (-.170, .040, .700)], [.014, .025, .022, .003])): tube(pts, rd, 'hair', 6, .62)
    solid(cy((-.142, .0, .560), .030, .016, .006, (0, -.4, 0)), 'lea', 160, (-.21, -.06, .50), (-.07, .06, .62), .0056)
    # iron plate over the far temple, its strap, and leather tails behind the far cheek
    q, n = stick(f0, (.10, .175, .49)); M = frame(n, (-.2, 0, 1)); solid(obx(q + n * .008, M, (.018, .050, .062), .016), 'capm', 260, q - .12, q + .12, .0058); rivet(q + n * .024 + M[:, 2] * .03, n, .010, 'gold'); strap(f0, [(.09, .185, .46), (.03, .21, .54), (-.06, .16, .60), (-.12, .06, .60)], .022, 'strap', 12, .013, 2)
    for pts, w in (([(.02, .245, .40), (.045, .285, .30), (.03, .290, .20)], .030), ([(-.04, .235, .38), (-.02, .295, .26), (-.03, .300, .14)], .028)): bar(pts, w, .014, .008, (0, 1, 0), 'lea' if w > .029 else 'strap', 260, .0062)
    solid(obx((.035, .295, .285), frame((0, 1, 0), (0, 0, 1)), (.016, .032, .030), .010), 'met', 160, (-.03, .24, .22), (.10, .34, .35), .0058); return close('GHead')
def ring_dot(p, n, r, m): n = unit(A(*n)); rivet(A(*p) - n * r * .2, n, r, m, .35)

# ---- arms. The near one is much bigger: it is modelled at full size, the far one is drawn smaller by the game
def arm():
    f = U(U(ell((-.005, -.01, -.005), (.215, .200, .200)), rc((-.01, 0, -.06), (-.01, 0, -.34), .180, .165), k=.05), ell((.055, -.045, -.215), (.165, .150, .150)), k=.05); solid(f, 'pink', 5500, (-.27, -.26, -.56), (.28, .26, .24), .0070, hook=both(tint('c06868', lambda P: ball((.05, -.2, .10), .20)(P) * .30 + ss(-.20, -.40, P[:, 2]) * .18)))
    return close('GArm')
def fore_f(): return U(rc((0, 0, 0), (0, 0, -.30), .172, .148), ell((0, 0, -.06), (.182, .178, .14)), k=.03)
def wear(z):
    """The glove starts below z: another colour and another hide."""
    def hook(C, M, P, N): k = ss(z, z - .015, P[:, 2]); C = mix(C, rgb('553634'), k[:, None]); M[:, 0] = np.where(k > .02, .60, M[:, 0]); return C, M
    return hook
def fore():
    """Near: two iron rings with a studded strap between them and the stump of a chain."""
    f = fore_f(); solid(f, 'pink', 1700, (-.24, -.24, -.50), (.24, .24, .22), .0082, hook=both(tint('9a5660', lambda P: ss(-.02, -.10, P[:, 2]) * .7), wear(-.10))); line(f, [(.17, .0, .03), (.15, -.10, -.02), (.08, -.16, -.05)], .0042, 'crease')
    band_ = lambda z, a, r0, r1, bev, m, tl=0, k=12: solid(beam([(math.cos(i * math.tau / k) * (r0 + r1) / 2, math.sin(i * math.tau / k) * (r0 + r1) / 2, z + tl * math.sin(i * math.tau / k)) for i in range(k + 1)], (r1 - r0) / 2, a, bev, (0, 0, 1)), m, 900, 0, 0)
    band_(-.075, .030, .150, .215, .014, 'metd', .012); band_(-.150, .052, .150, .192, .008, 'strap'); band_(-.232, .040, .145, .236, .018, 'met', -.010)
    for i in range(7):
        a = -2.7 + i * .52; d = A(math.cos(a), math.sin(a), 0); M = frame(d, (0, 0, 1)); q = d * .196 + A(0, 0, -.150)
        if i in (1, 3, 5): clink(q + d * .010, np.stack([M[:, 1], M[:, 2], M[:, 0]], 1), .048, .036, .0135, 'metd', 260)
        else: rivet(q - d * .002, d, .016, 'met')
    d = unit(A(-.62, -.78, 0)); M = frame(d, (0, 0, 1)); c = d * .275 + A(0, 0, -.105); clink(c, np.stack([d, M[:, 2], M[:, 1]], 1), .085, .080, .030, 'met', 700, gap=2); solid(obx(d * .205 + A(0, 0, -.160), M, (.045, .050, .050), .016), 'metd', 260, d * .2 + A(0, 0, -.16) - .14, d * .2 + A(0, 0, -.16) + .14, .0066)
    return close('GFore')
def fore2():
    """Far: bare to the wrist, where the glove starts under an iron ring."""
    f = fore_f(); solid(f, 'pink', 1700, (-.24, -.24, -.50), (.24, .24, .22), .0082, hook=both(tint('9a5660', lambda P: ss(-.10, -.20, P[:, 2]) * .6), wear(-.19))); line(f, [(.17, .0, .03), (.15, -.10, -.02), (.08, -.16, -.05)], .0042, 'crease')
    solid(Cut(cy((0, 0, -.265), .178, .075, .022, n=12, r2=.196), cy((0, 0, -.2), .145, .3, .002)), 'dark', 900, (-.26, -.26, -.38), (.26, .26, -.15), .0074); [solid(beam([(math.cos(i * math.tau / 12) * q, math.sin(i * math.tau / 12) * q, z) for i in range(13)], .024, a, .010, (0, 0, 1)), m, 800, 0, 0) for z, a, q, m in ((-.225, .026, .188, 'metd'), (-.325, .020, .180, 'met'))]; return close('GFore2')
def fist(nails):
    """A gloved fist round a bar that stands along Z at (.165, 0, 0): blocks for fingers, each with its own contour."""
    palm = U(ell((.080, -.005, .0), (.165, .118, .185), cut=.07, n=22, seed=4, k=.012), rc((-.10, 0, 0), (.02, 0, 0), .138, .140), k=.05); solid(palm, 'glove', 2200, (-.28, -.24, -.27), (.30, .24, .27), .0076)
    for i in range(4 if nails else 3):
        z = .138 - i * .091 if nails else (.055, -.070, -.180)[i]; r = (.052, .055, .052, .046)[i] if nails else (.068, .066, .060)[i]; q = (1, 1.03, 1.0, .93)[i] if nails else (1.10, 1.03, .90)[i]; pt = [(.165, -.104, z), (.290 * q, -.084, z * 1.03), (.330 * q, .008, z * 1.02), (.272 * q, .092, z), (.200, .108, z * .98)]; f = U(rc(pt[0], pt[1], r * .92, r * 1.05), rc(pt[1], pt[2], r * 1.05, r), rc(pt[2], pt[3], r, r * .94), rc(pt[3], pt[4], r * .94, r * .8), k=.004); solid(f, 'glove', 900, (.08, -.20, z - .10), (.44, .20, z + .10), .0062)
        for a, b in ((1, 2), (2, 3)) if nails else (): m = (A(*pt[a]) * .25 + A(*pt[b]) * .75); line(f, [m + A(.06, .0, -.035), m + A(.07, 0, 0), m + A(.06, 0, .035)], .0040, 'ink', 8)
    th = [(.02, -.050, .165), (.115, -.128, .170), (.205, -.152, .112), (.258, -.138, .056)] if nails else [(-.02, .080, .060), (.045, .130, .140), (.130, .165, .150), (.170, .185, .060)]; f = U(rc(th[0], th[1], .066, .070), rc(th[2], th[3], .068, .058), k=.004) if not nails else U(rc(th[0], th[1], .054, .060), rc(th[1], th[2], .060, .054), rc(th[2], th[3], .054, .045), k=.005); solid(f, 'glove', 900, (-.08, -.26, -.03), (.36, .27, .28), .0064); m = A(*th[2]) * .85 + A(*th[1]) * .15; d = -1 if nails else 1; line(f, [m + A(-.02, .05 * d, .045), m + A(.0, .06 * d, .0), m + A(-.03, .05 * d, -.04)], .0042, 'ink', 8) if nails else None
    if nails: c = A(.232, -.186, .088); M = frame((.1, -1, .25), (-.6, 0, 1)); solid(ell(tuple(c), (.036, .012, .030), rot=(.2, .5, .1)), 'nail', 160, c - .07, c + .07, .0056, line=.8)
def hand(): fist(True); return close('GHand')
def hand2(): fist(False); return close('GHand2')

# ---- legs: baggy orange trousers in heavy boots
def baggy(b, s, a=.010): return lambda P: b(P) - a * np.sin(P[:, 2] * 38 + 3.2 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 1.5 + s) + 4 * vn(P, 6, s))
def thigh(name='GThigh'):
    b = U(ell((.0, 0, -.040), (.205, .195, .185), cut=.10, n=18, seed=3, k=.012), rc((0, 0, -.08), (.015, 0, -.22), .185, .170), k=.05); f = baggy(b, 6, .007); patchy(f, [((.19, -.035, -.045), .060, .050, .35), ((.04, .18, -.10), .055, .050, -.25)]); solid(f, 'oran', 2000, (-.26, -.26, -.44), (.26, .26, .20), .0082, hook=tint('8a3a10', grubby))
    for pts, r in (([(.10, -.17, .02), (.15, -.13, -.06), (.17, -.09, -.13)], .0055), ([(.19, .06, -.13), (.19, .0, -.17), (.17, -.07, -.18)], .0058), ([(.18, .10, -.02), (.19, .07, -.08)], .0045), ([(.02, -.19, -.12), (.08, -.17, -.18)], .0045), ([(.13, .14, -.14), (.05, .17, -.19)], .0055), ([(-.03, .19, -.03), (-.02, .185, -.12)], .0045), ([(.11, .15, -.01), (.14, .13, -.08)], .0045)): line(f, pts, r)
    return close(name)
def shin(name='GShin'):
    b = Cut(U(ell((.012, 0, -.020), (.185, .180, .135), cut=.10, n=18, seed=8, k=.012), rc((0, 0, -.03), (0, 0, -.12), .168, .172), k=.04), lambda P: P[:, 2] + .070 + .014 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 7), k=.008); f = baggy(b, 9, .007); patchy(f, [((.13, .11, -.03), .045, .042, -.3)]); solid(f, 'oran', 1500, (-.24, -.24, -.20), (.24, .24, .16), .0080, hook=tint('8a3a10', lambda P: grubby(P) + ss(-.08, -.13, P[:, 2]) * .4)); solid(cy((0, 0, -.120), .140, .085, .020), 'dark', 420, (-.18, -.18, -.24), (.18, .18, -.01), .0078)
    return close(name)
def knee():
    """Leather and iron cap on the far knee."""
    solid(obx((.175, 0, .005), frame((1, 0, 0), (0, 0, 1)), (.060, .120, .125), .046), 'glove', 420, (.06, -.18, -.18), (.30, .18, .18), .0068); solid(And(obx((.190, 0, .055), frame((1, 0, .5), (0, 0, 1)), (.062, .128, .085), .038), lambda P: -P[:, 0] + .1), 'lea', 420, (.08, -.18, -.08), (.34, .18, .22), .0068)
    return close('GKnee')
def boot(name='GBoot'):
    """Origin at the ankle, sole at z -.15."""
    out_ = lambda g: U(cy((.170, 0, 0), .150 + g, 1, .004, sq=(1.12, 1)), cy((-.045, 0, 0), .122 + g, 1, .004), bx((.06, 0, 0), (.12, .118 + g, 1), .004), k=.05); so = lambda P: np.maximum(np.maximum(out_(.022)(P), np.abs(P[:, 2] + .118) - .032), (np.abs(P[:, 2] + .118) - .032 + out_(.022)(P) + .012) * .7071); notch = bx((.035, 0, -.150), (.040, .3, .018), .010); solid(Cut(so, notch), 'sole', 1000, (-.24, -.22, -.18), (.40, .22, -.06), .0076)
    up = U(ell((-.030, 0, -.010), (.140, .128, .125)), rc((-.035, 0, .0), (-.02, 0, .085), .120, .118), ell((.10, 0, -.045), (.150, .130, .095)), k=.05); f = And(up, lambda P: -P[:, 2] - .092, k=.006); solid(f, 'dark', 1500, (-.24, -.20, -.14), (.30, .20, .24), .0078)
    cap = And(ell((.168, 0, -.074), (.168, .152, .118), cut=.12, n=13, seed=5, k=.010), lambda P: -P[:, 2] - .088, lambda P: .112 - P[:, 0] - .22 * np.abs(P[:, 1]), k=.010); solid(cap, 'capm', 1100, (.02, -.20, -.12), (.38, .20, .09), .0070); line(cap, [(.18, -.02, .06), (.25, -.03, .04), (.32, -.03, -.02)], .0038)
    solid(And(Grow(ell((.168, 0, -.074), (.168, .152, .118)), .010), lambda P: np.abs(P[:, 0] + .22 * np.abs(P[:, 1]) - .108) - .020, lambda P: -P[:, 2] - .088, k=.005), 'lea', 420, (-.05, -.21, -.12), (.18, .21, .12), .0070)
    solid(U(tor((-.022, 0, .078), .124, .034, (0, .10, 0)), tor((-.022, 0, .035), .122, .024, (0, -.08, 0)), k=.012), 'glove', 1100, (-.24, -.21, -.02), (.20, .21, .15), .0074); line(up, [(.02, -.125, .0), (.05, -.12, -.05), (.055, -.125, -.085)], .005); return close(name)

# ---- what hangs and swings
HOOK = [(-.055, .015), (.045, -.012), (.150, .012), (.225, -.075), (.243, -.215), (.195, -.345), (.085, -.445), (-.055, -.492), (-.205, -.508)]
def hook():
    """The big blunt hook, forged in planes. Origin: where the chain holds it. Its back runs along +X, the mouth opens towards -X, the bend goes to -Z."""
    pts = [(x, y, z) for (x, z), y in zip(HOOK[1:], (0, 0, 0, 0, 0, -.005, -.025, -.075))]; w = [.054, .064, .076, .086, .090, .093, .100, .124]; t = [.052, .058, .068, .078, .082, .084, .090, .110]; f = beam(pts, w, t, .044, (0, 1, 0))
    end = lambda P: ss(-.07, -.21, P[:, 0]) * ss(-.28, -.38, P[:, 2]); inn = lambda P: ss(.235, .175, ln(P[:, [0, 2]] - A(.02, -.24)))
    def coat(C, M, P, N): q = unit(A(.02, 0, -.24) - P * A(1, 0, 1)); f_ = (N * q).sum(1); C = mix(C, rgb('241820'), (ss(-.2, .3, f_) * .55)[:, None]); C = mix(C, rgb('e0641a'), (ss(.55, .8, f_) * ss(.42, .56, fbm(P * A(1, 2, 1), 9, 3) + .06) * .9)[:, None]); C = mix(C, rgb('f08a24'), (ss(.30, .95, end(P) * 1.1 + (fbm(P * A(.4, 1, 1), 13, 5) - .5) * .9))[:, None]); C = mix(C, rgb('c85c14'), (ss(-.5, -.8, N[:, 0]) * ss(-.19, -.20, P[:, 0]))[:, None]); return C, M
    solid(f, 'forged', 3600, (-.38, -.14, -.66), (.36, .14, .12), .0074, hook=coat, es=.8, sub=4); solid(beam([(.02, 0, -.012), (-.045, 0, .0)], .044, .044, .018, (0, 1, 0), .02), 'metd', 300, (-.14, -.08, -.08), (.08, .08, .08), .0064)
    for pts, r in (([(.27, -.06, -.14), (.24, -.07, -.18), (.25, -.07, -.21)], .0038), ([(.05, -.08, -.42), (.0, -.09, -.46)], .0036), ([(.20, -.06, -.02), (.21, -.07, -.06)], .0036)): line(f, pts, r)
    return close('GHook')
def link(): clink((0, 0, 0), np.stack([A(1, 0, 0), A(0, 0, 1), A(0, -1, 0)], 1), .082, .052, .0260, 'metd', 460); return close('GLink')      # one chain link along X, .118 from the next
def tail():
    """The end of the chain under his far fist."""
    clink((0, 0, -.045), frame((0, 0, -1), (1, .5, 0)), .064, .046, .022, 'metd', 300); P6 = [(math.sin(a) * .080, 0, -.185 + math.cos(a) * .095) for a in (i * math.tau / 6 for i in range(7))]; bar(P6, .0270, .026, .013, (0, 1, 0), 'met', 620, .0060, hook=tint('e06a1c', lambda P: ss(-.20, -.27, P[:, 2]) * .7)); return close('GTail')
def blade():
    """The sickle that dangles from the near shackle on two links."""
    clink((0, 0, -.055), frame((0, 0, -1), (0, 1, 0)), .062, .040, .017, 'metd', 300); clink((0, 0, -.140), frame((0, 0, -1), (1, 0, 0)), .055, .036, .016, 'metd', 300)
    f = beam([(.0, 0, -.18), (-.05, 0, -.27), (-.06, 0, -.39), (-.01, 0, -.50), (.10, 0, -.56)], [.032, .050, .062, .056, .010], [.026, .026, .026, .024, .008], .014, (0, 1, 0)); solid(f, 'met', 900, 0, 0, sub=2, hook=tint('d88a5c', lambda P: ss(-.44, -.52, P[:, 2]) * .5)); line(f, [(-.02, -.02, -.29), (-.015, -.02, -.38), (.03, -.02, -.46)], .0035); return close('GBlade')
def flap(): strap(lambda P: np.abs(P[:, 0]) - .006, [(.01, 0, .02), (.01, 0, -.05), (.01, .005, -.13), (.01, .01, -.19)], .034, 'lea', 10, .012, 0); [tube([(.018, y, -.17), (.018, y * 1.1, -.205), (.012, y * 1.3, -.225)], [.016, .012, .002], 'lea', 5, .5) for y in (-.018, .022)]; return close('GStrap')

# ---- the shotgun. Origin: where the grip meets the receiver; barrels along +X. Rarity 0..3
def shotgun(rar):
    """Forged by whoever forged the hook: two fat barrels with flared mouths, a hammered block, a funnel heaped with nails, a chain round it and a meat hook under the muzzle."""
    n = (2, 2, 3, 4)[rar]; R = .062; pos = {2: [(-.062, .055), (.062, .055)], 3: [(-.062, .030), (.062, .030), (0, .138)], 4: [(-.062, .020), (.062, .020), (-.062, .144), (.062, .144)]}[n]; pm = 'met'; fit = ('rust', 'capm', 'gold', 'gold')[rar]; end = (.66, .68, .70, .72)[rar]; mid = float(np.mean([p[1] for p in pos])); top = max(p[1] for p in pos) + R; low = min(p[1] for p in pos); E = np.eye(3, dtype=F)
    for i, (y, z) in enumerate(pos):
        L = end - .03 * (i % 2); prof = [(.02, R + .012), (.16, R + .004), (.40, R - .008), (L - .125, R - .004), (L - .085, R + .010), (L - .020, R + .036), (L, R + .034)]; K = 10 if not HI else 20; a = np.arange(8) * math.tau / 8 + math.tau / 16; V, N, T, X = [], [], [], []
        def turn_(x0, r0, x1, r1, m, inner=False, hook=None):
            """One ring of eight flat planes between two radii."""
            V, N, T, X = [], [], [], []; g = 1 if not inner else -1
            for q in range(8):
                e0, e1 = a[q] - math.tau / 16, a[q] + math.tau / 16; c0, c1 = A(0, math.cos(e0), math.sin(e0)), A(0, math.cos(e1), math.sin(e1)); nn = unit(A((r0 - r1), 0, 0) * g / max(abs(x1 - x0), .004) * (1 if x1 > x0 else -1) + (c0 + c1) / 2 * g) if abs(x1 - x0) > 1e-4 else A(1, 0, 0); b = len(V)
                for u, ed in ((0, 1), (.10, 0), (.90, 0), (1, 1)):
                    for x, r_ in ((x0, r0), (x1, r1)): V.append(A(x, 0, 0) + (c0 * (1 - u) + c1 * u) * r_ / math.cos(math.tau / 16) + A(0, y, z)); N.append(unit(nn + (c0 * (1 - u) + c1 * u) * g * .35 * ed)); X.append(ed * .8)
                for u in range(3): k = b + u * 2; t = [(k, k + 2, k + 1), (k + 1, k + 2, k + 3)]; T += t
            V, N, T = np.array(V, F), np.array(N, F), np.array(T); fn = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); fl = (fn * N[T[:, 0]]).sum(1) < 0; T[fl] = T[fl][:, ::-1]; add(Piece(V, T, N, m, None), rim=np.array(X, F), **({'hook': hook} if hook else {}))
        heat = tint('e06a1c', lambda P, L=L: ss(L - .13, L + .01, P[:, 0]) * (.40 + .5 * ss(.45, .55, fbm(P * A(.6, 1, 1), 16, 5))))
        for (x0, r0), (x1, r1) in zip(prof, prof[1:]): turn_(x0, r0, x1, r1, pm, hook=heat)
        turn_(L, R + .034, L, R - .004, 'met', hook=tint('f08a24', lambda P: np.full(len(P), .75))); turn_(L, R - .004, L - .13, R - .012, 'dark', True, tint('ff7a24', lambda P, L=L: ss(L - .04, L, P[:, 0]) * .6)); solid(cy((L - .13, y, z), R * .92, .006, .002, Y90), 'hot' if rar == 3 else 'ink', 60, (L - .16, y - .09, z - .09), (L - .10, y + .09, z + .09), .008, line=0)
    hh = top - mid + .034; w = .118
    # the block: hammered planes, wider at the breech, bolted straps over it
    bar([(-.165, 0, mid - .01), (-.120, 0, mid), (.030, 0, mid), (.085, 0, mid)], [hh * .62, hh, hh * 1.02, hh * .84], [w * .70, w, w, w * .88], .042, (0, 1, 0), 'capm', 900, .0066)
    for x, ww in ((-.105, .020), (.022, .022)): bar([(x, q * (w + .010), mid + e * (hh + .010)) for q, e in ((-1, -.62), (-1, .62), (-.62, 1), (.62, 1), (1, .62), (1, -.62), (.62, -1), (-.62, -1), (-1, -.62))], .011, ww, .007, (1, 0, 0), fit, 500, .0060)
    for x in (-.105, .022):
        for z in (-.42, .42): rivet(A(x, -w - .018, mid + hh * z), (0, -1, 0), .017, 'gold' if rar > 1 else 'met', .8); rivet(A(x, w + .018, mid + hh * z), (0, 1, 0), .017, 'met', .8)
    bars = U(*[cy((.30, y, z), R + .010, .42, .004, Y90, n=8) for y, z in pos], k=.035)
    for x, m, h in (((.215, 'strap', .040), (.300, 'strap', .030), (.480, fit, .026)) if rar < 2 else ((.205, 'strap', .036), (.330, fit, .024), (.500, fit, .026))): solid(And(Grow(bars, .008), lambda P, x=x, h=h: np.abs(P[:, 0] - x) - h, k=.007), m, 560, (x - .06, -.19, mid - .22), (x + .06, .19, mid + .22), .0068, hide=[Grow(bars, -.018)])
    p, m = on(bars, (.485, 0, mid + .4), (0, 0, -1)); bar([(.470, 0, p[2] - .01), (.485, 0, p[2] + .055), (.515, 0, p[2] + .070)], [.022, .015, .005], .012, .007, (0, 1, 0), 'met', 120, .0060)
    # the funnel: thick lips, dented, nails standing out of it
    hz = mid + hh; lip = [(-1, -1), (1, -1), (1, 1), (-1, 1), (-1, -1)]
    for z, a_, r_, m in ((.022, .066, .030, 'metd'), (.074, .088, .026, 'met')): solid(beam([(-.030 + x * a_, y * a_ * .92, hz + z) for x, y in lip], .014, r_, .008, (0, 0, 1)), m, 560, 0, 0)
    solid(ell((-.030, 0, hz + .082), (.082, .076, .036)), 'ink', 160, (-.14, -.11, hz), (.09, .11, hz + .14), .0070, line=0); g = np.random.default_rng(3 + rar)
    for i in range(8 + rar * 2):
        q = i * 2.4; p = A(-.030 + math.cos(q) * .050 * (i % 3) / 2, math.sin(q) * .046 * (i % 3) / 2, hz + .085); d = unit(A((p[0] + .03) * 9 + g.normal(0, .25), p[1] * 9 + g.normal(0, .25), 1)); l = .060 + .055 * g.random(); m = ('met', 'capm', 'rust')[i % 3]; bar([p, p + d * l], .0110, .0110, .004, (0, 1, 0), m, 60, .0062); bar([p + d * l, p + d * (l + .018)], .027, .027, .009, (0, 1, 0), m, 60, .0062)
    # two cocks like bent claws
    for y in (-.056, .056): bar([(-.120, y, mid + hh * .70), (-.175, y, mid + hh * 1.10), (-.225, y, mid + hh * 1.30), (-.262, y, mid + hh * 1.12)], [.026, .024, .018, .007], .019, .010, (0, 1, 0), 'met', 220, .0058, .008)
    # trigger, leather grip, a club of a stock with an iron heel
    bar([(.078, 0, mid - hh + .01), (.092, 0, mid - hh - .085), (.020, 0, mid - hh - .118), (-.035, 0, mid - hh - .070)], .013, .017, .008, (0, 1, 0), 'met', 260, .0056, .006); bar([(-.010, 0, mid - hh + .02), (-.035, 0, mid - hh - .12), (-.058, 0, mid - hh - .240)], [.046, .044, .054], [.040, .038, .046], .024, (0, 1, 0), 'lea', 460, .0068, .01)
    st = bar([(-.14, 0, mid - .01), (-.225, 0, mid - .045), (-.330, 0, mid - .105)], [.058, .060, .084], [.050, .048, .060], .030, (0, 1, 0), 'wood', 700, .0072, .0); bar([(-.318, 0, mid - .098), (-.372, 0, mid - .130)], [.094, .102], [.070, .074], .030, (0, 1, 0), 'capm', 320, .0072, .006)
    for x in (-.205, -.240, -.275): solid(And(Grow(st.f, .009), lambda P, x=x: np.abs(P[:, 0] + .35 * (P[:, 2] - mid) - x) - .014, k=.004), 'strap', 200, (x - .10, -.10, mid - .22), (x + .10, .10, mid + .08), .0064)
    line(st.f, [(-.29, -.06, mid - .07), (-.32, -.06, mid - .11)], .0045)
    # the meat hook under the muzzle: what the nails leave, this takes
    hk = low - R; bar([(.455, 0, hk + .01), (.500, 0, hk - .050), (.575, 0, hk - .085), (.655, 0, hk - .070), (.700, 0, hk - .015), (.690, 0, hk + .035)], [.034, .032, .032, .030, .022, .004], [.026, .024, .024, .022, .018, .004], .014, (0, 1, 0), 'met', 520, .0062, .004, hook=tint('e06a1c', lambda P: ss(hk - .055, hk - .115, P[:, 2]) * .35))
    # a length of chain slung along the near side
    path = curve([(.050, -w - .030, mid + hh * .30), (.120, -w - .045, mid - hh * .35), (.230, -w - .035, mid - hh * .62), (.335, -w - .020, mid - hh * .30), (.395, -w + .010, mid + hh * .20)], 7)
    for i in range(6): d = path[i + 1] - path[i]; clink((path[i] + path[i + 1]) / 2, frame(d, A(0, -1, .55) if i % 2 else A(0, -.45, -1)), .046, .031, .0140, 'metd', 260)
    if rar >= 1:      # a saw blade bolted to the block
        c = A(-.040, -w - .034, mid + .004); q = lambda P: (P - c)[:, [0, 2]]; disc = lambda P: np.maximum(ln(q(P)) - .074 - .022 * ((np.arctan2(q(P)[:, 1], q(P)[:, 0]) * 9 / math.tau) % 1), np.abs(P[:, 1] - c[1]) - .010) * .8; solid(disc, 'capm', 620, c - A(.13, .03, .13), c + A(.13, .03, .13), .0058); solid(cy(tuple(c), .030, .022, .008, X90, n=6), 'gold' if rar > 1 else 'metd', 160, c - .05, c + .05, .0058)
    if rar >= 2:      # claws of iron round the muzzles
        for i in range(6): t = i * math.tau / 6 + .5; d = A(0, math.cos(t), math.sin(t)); p, m = on(bars, A(.52, 0, mid) + d * .4, -d); bar([p - m * .01, p + m * .045 + A(.04, 0, 0), p + m * .055 + A(.13, 0, 0), p + m * .030 + A(.19, 0, 0)], [.026, .024, .017, .004], .016, .009, unit(np.cross(A(1, 0, 0), d)), 'met', 160, .0062)
    return close('GShotgun' + (str(rar) if rar else ''))

# ---- the scrap itself, along +X, a little larger than life so it can be seen in flight
def scrap_nail(): bar([(-.075, 0, 0), (.060, 0, 0)], .012, .012, .004, (0, 0, 1), 'met', 120, .0050); tube([(.060, 0, 0), (.110, 0, 0)], [.013, .001], 'met', 5); solid(cy((-.078, 0, 0), .028, .009, .005, Y90, n=8), 'met', 120, (-.11, -.05, -.05), (-.05, .05, .05), .0050); return close('GScrap0')
def scrap_screw(): b = U(rc((-.05, 0, 0), (.075, 0, 0), .0155, .008), cy((-.070, 0, 0), .032, .014, .006, Y90, n=6)); a = lambda P: np.arctan2(P[:, 2], P[:, 1]); solid(lambda P: (b(P) - .0060 * np.sin(P[:, 0] * 260 + a(P)) * (P[:, 0] > -.05)) * .8, 'gold', 420, (-.10, -.05, -.05), (.10, .05, .05), .0044); return close('GScrap1')
def scrap_nut(): solid(Cut(cy((0, 0, 0), .046, .020, .008, X90, n=6), cy((0, 0, 0), .022, .05, .002, X90)), 'met', 260, (-.07, -.04, -.07), (.07, .04, .07), .0050); return close('GScrap2')
def scrap_shard(): solid(And(ell((0, 0, 0), (.095, .016, .046), cut=.25, n=16, seed=4, k=.002), lambda P: np.abs(P[:, 1]) - .012), 'rust', 260, (-.11, -.03, -.07), (.11, .03, .07), .0050); return close('GScrap3')

PARTS = dict(GHead=head, GTorso=torso, GPack=pack, GPelvis=pelvis, GArm=arm, GFore=fore, GFore2=fore2, GHand=hand, GHand2=hand2, GThigh=thigh, GThigh2=lambda: thigh('GThigh2'), GShin=shin, GShin2=lambda: shin('GShin2'), GKnee=knee, GBoot=boot, GBoot2=lambda: boot('GBoot2'), GHook=hook, GLink=link, GTail=tail, GBlade=blade, GStrap=flap,
             GShotgun=lambda: shotgun(0), GShotgun1=lambda: shotgun(1), GShotgun2=lambda: shotgun(2), GShotgun3=lambda: shotgun(3), GScrap0=scrap_nail, GScrap1=scrap_screw, GScrap2=scrap_nut, GScrap3=scrap_shard)
TWICE = ('GArm',)
if __name__ == '__main__':
    only = os.environ.get('ONLY'); made = {n: f() for n, f in PARTS.items() if not only or n in only.split(',')}
    for i, o in enumerate(made.values()): o.location = (i * .75, 0, 0)
    print('GROK TRIS', sum(len(o.data.polygons) * (3 if n == 'GLink' else 2 if n in TWICE else 1) for n, o in made.items() if 'Shotgun' not in n and 'Scrap' not in n)); import grok_trace; grok_trace.lay(list(made.values())); export()

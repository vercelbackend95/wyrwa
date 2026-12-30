# blender -b --factory-startup -t 4 -P m_devil.py -- [preview.png]
# The devil, second version: a burnt goat skull for a face, great curled horns, bare muscle, black iron and torn cloth in the team colour,
# and his trident in four rarities. Sculpting tools: m_hero.py. Every part has its joint at the origin and faces +X; limbs, cloth and tail hang down -Z.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from m_hero import *
import m_hero as T_

PAINT.update({
    'skin': ('74261f', '1a0809', 'b8604a', .40, 0, .45, .5), 'bone': ('b9a68a', '3b271b', 'efe2c4', .46, 0, .5, .7), 'dhorn': ('2c2422', '0b0808', '8d7a64', .36, 0, .5, .8), 'black iron': ('2b2e33', '0c0d10', '9aa3a8', .38, 1, .45, 1.0),
    'talon': ('1d1819', '070606', '8a7663', .24, 0, .4, .8), 'strap': ('2c1d17', '0e0806', '8a6547', .55, 0, .45, .8)})
T_.PAINT.update(PAINT)

# ---- tools
def solid(f, m, tris, *a, **kw): return T_.solid(f, m, tris if HI else max(36, int(tris * .74)), *a, **kw)      # the game copy is lighter than the one for portraits
def mus(a, b, r, e=.45, k=1.):
    """A muscle from a to b, thick in the middle, thin where it is tied to the bone."""
    a, b = A(*a), A(*b); ba = b - a; bb = float(ba @ ba)
    def f(P): p = P - a; h = np.clip(p @ ba / bb, 0, 1); return (ln(p - h[:, None] * ba) - r * (e + (1 - e) * np.maximum(np.sin(math.pi * h ** k), 0) ** .85)) * .85
    return f
def spline(pts, n):
    """n points on a smooth curve through pts."""
    p = np.array(pts, float); p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); t = np.linspace(0, len(pts) - 1, n); i = np.minimum(t.astype(int), len(pts) - 2); u = (t - i)[:, None]; a, b, c, d = p[i], p[i + 1], p[i + 2], p[i + 3]
    return (.5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u ** 2 + (3 * b - a - 3 * c + d) * u ** 3)).astype(F)
def sweep(pts, rad, m, n=60, sides=14, ref=(0, 1, 0), cap=True, line=1, **kw):
    """A tube with any cross-section: rad(t, angle) with t from 0 to 1. Rings, ridges and twists are real shape."""
    n, sides = (n * 4, sides * 4) if HI else (max(4, round(n * .74)), max(5, round(sides * .8)))
    C = spline(pts, n); tg = unit(np.gradient(C, axis=0)); u = A(*ref); S = unit(u - tg * (tg @ u)[:, None]); W = np.cross(tg, S); t = np.linspace(0, 1, n).astype(F); an = np.arange(sides) / sides * math.tau
    R = np.stack([rad(t, float(a)) for a in an], 1).astype(F); V = C[:, None] + (S[:, None] * np.cos(an)[None, :, None] + W[:, None] * np.sin(an)[None, :, None]) * R[..., None]
    dt = np.gradient(V, axis=0); da = np.roll(V, -1, 1) - np.roll(V, 1, 1); N = unit(np.cross(da, dt)); out = V - C[:, None]; N[(N * out).sum(-1) < 0] *= -1; T = []
    for i in range(n - 1):
        for j in range(sides): a, b = i * sides + j, i * sides + (j + 1) % sides; T += [(a, a + sides, b), (b, a + sides, b + sides)]
    V, N, al = V.reshape(-1, 3), N.reshape(-1, 3), np.repeat(t, sides)
    if cap:
        for r, s in ((0, -1), (n - 1, 1)): k = len(V); V = np.vstack([V, C[r] + tg[r] * s * R[r].mean() * .25]); N = np.vstack([N, tg[r] * s]); al = np.append(al, t[r]); T += [(r * sides + j, k, r * sides + (j + 1) % sides) for j in range(sides)]
    return add(Piece(V.astype(F), np.array(T), N.astype(F), m, None, line), along=al.astype(F), **kw)
def pelt(src, count, length, width, flow, mask=None, tip='4a2a22', root='0c0809', lift=.4, seed=3, bend=.6, clump=.35, m='fur', line=.3):
    """Hair in locks: every blade is a curved, tapering strip that falls with its weight, and neighbours lean together."""
    g = np.random.default_rng(seed); V, T = src.V, src.T; tri = V[T]; ar = ln(np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]))
    if mask is not None: ar = ar * np.clip(mask(tri.mean(1)), 0, None)
    count, width = (int(count * 9), width * .38) if HI else (int(count * 1.05), width * .80)
    ids = g.choice(len(T), count, p=ar / ar.sum()); q = tri[ids]; b = g.dirichlet((1, 1, 1), count)[..., None]; P = (q * b).sum(1); N = unit((src.N[T[ids]] * b).sum(1)); K = max(8, count // (60 if HI else 9)); heads = P[g.integers(0, count, K)]
    near = np.argmin(((P[:, None] - heads[None]) ** 2).sum(-1), 1) if count * K < 4e7 else g.integers(0, K, count); jl = g.random(K)[near]; jd = g.normal(0, .30, (K, 3))[near]; fl = np.array([flow(p, n) for p, n in zip(P, N)], F); fl = unit(unit(fl) + jd + g.normal(0, .10, (count, 3))); tan = unit(fl - N * (fl * N).sum(1)[:, None]); S = np.cross(N, tan)
    L = length * (.60 + .55 * jl + .30 * g.random(count)); w = width * (.65 + .7 * g.random(count)); to = heads[near] - P; to -= tan * (to * tan).sum(1)[:, None]; seg = 5 if HI else 3; W, Nn, al, Tt = [], [], [], []; d = unit(tan * (1 - lift) + N * lift); p = P - N * .006
    for i in range(seg + 1):
        t = i / seg; r = w * (1 - t) ** .7 * (1 if i else .8); mid = p + to * clump * t; W += [mid + S * r[:, None], mid + N * (r * .8)[:, None], mid - S * r[:, None]]; Nn += [unit(N * .7 + S * .7), unit(N + tan * .2), unit(N * .7 - S * .7)]; al += [t, min(1, t + .12), t]
        d = unit(d + (A(0, 0, -1) * bend * .5 + tan * .25) / seg * 1.6); p = p + d * (L / seg)[:, None]
    k = 3 * (seg + 1); W = np.stack(W, 1).reshape(-1, 3); Nn = np.stack(Nn, 1).reshape(-1, 3); one = []
    for i in range(seg): a = i * 3; one += [(a, a + 3, a + 1), (a + 1, a + 3, a + 4), (a + 1, a + 4, a + 2), (a + 2, a + 4, a + 5)] if i < seg - 1 else [(a, a + 4, a + 1), (a + 1, a + 4, a + 2)]
    one = np.array(one); Tt = (one[None] + (np.arange(count) * k)[:, None, None]).reshape(-1, 3); gg = np.cross(W[Tt[:, 1]] - W[Tt[:, 0]], W[Tt[:, 2]] - W[Tt[:, 0]]); bad = (gg * Nn[Tt].mean(1)).sum(1) < 0; Tt[bad] = Tt[bad][:, ::-1]
    al = np.tile(np.array(al, F), count); jit = np.repeat(.6 * jl + .4 * g.random(count), k).astype(F)
    return add(Piece(W.astype(F), Tt, Nn.astype(F), m, None, line), furry=1, hook=lambda C, M, P, N: (mix(rgb(root), rgb(tip), np.clip(al * (.45 + .8 * jit), 0, 1)[:, None] ** 1.2), M))
def hide_(dark=lambda P: P[:, 0] * 0, seed=2):
    """Oxblood skin that is burnt to charcoal where dark(P) is near 1."""
    def hook(C, M, P, N):
        t = np.clip(dark(P) + (fbm(P, 13, seed) - .5) * .7, 0, 1)[:, None]; L = np.clip(C.mean(1, keepdims=True) / .25, .15, 1.9); C = mix(C, rgb('241b1d') * L, t * .92); v = ss(.045, .0, np.abs(fbm(P, 17, seed + 7) - .5)) * ss(.45, .65, fbm(P, 6, seed + 9)); C = C * (1 - .30 * v[:, None]); M = M.copy(); M[:, 0] += .16 * t[:, 0]; return C, M
    return hook
def fissure(f, a, b, w=.008, seed=1, power=3.2, twigs=2, wob=.10, n=9):
    """A crack with side branches; a and b are its ends near the surface f."""
    g = np.random.default_rng(seed); a, b = A(*a), A(*b); L = ln(b - a); q = [a + (b - a) * t + g.normal(0, L * wob, 3) * min(1, math.sin(math.pi * t) * 1.5) for t in np.linspace(0, 1, 6)]; q = list(spline(q, 2 * n if HI else n)); n = len(q); crack(f, q, w, seed, power, lift=.0015, rough=L * .006, sub=1 if not HI else 4)
    for i in range(twigs): k = int(g.integers(2, n - 2)); d = q[k + 1] - q[k - 1]; s = unit(np.cross(d, g.normal(0, 1, 3))); e = q[k] + (unit(d) * .7 + s) * L * g.uniform(.16, .30); crack(f, list(spline([q[k], (q[k] + e) / 2 + g.normal(0, L * .035, 3), e], 6 if HI else 4)), w * .7, seed + 50 + i, power, lift=.0015, rough=L * .005, sub=1 if not HI else 4)
def claw(pts, r, m='talon', flat=.72, up=(0, 1, 0), line=.7): return sweep(pts, lambda t, a: r * (1 - t) ** .62 * (flat + (1 - flat) * abs(math.cos(a))) * (1 + .10 * np.exp(-(t / .06) ** 2)), m, 8, 7, up, line=line)
def shell(f, d0, d1): return lambda P: np.maximum(f(P) - d1, d0 - f(P))
def ember(hot='ffd27a', cold='ff4a12', power=3.4): return lambda C, M, P, N: (mix(rgb(cold), rgb(hot), fbm(P, 30, 3)[:, None]), M * 0 + A(.3, power))

# ---- head: a goat skull that grew into the hide
def skull():
    cran = ell((.006, 0, .138), (.120, .092, .100), cut=.05, seed=3, k=.012); muz = At(rc((.070, 0, .096), (.305, 0, .014), .082, .048), s=(1, .74, 1.0)); nasal = At(rc((.120, 0, .176), (.305, 0, .066), .032, .019), s=(1, .95, 1))
    brow = Mir(U(rc((.176, .020, .160), (.100, .080, .190), .023, .034), rc((.100, .080, .190), (.012, .124, .236), .034, .014), k=.01)); post = Mir(rc((.040, .100, .196), (.046, .108, .098), .026, .025)); zyg = Mir(U(rc((-.03, .098, .092), (.075, .096, .074), .022, .031), rc((.075, .096, .074), (.215, .046, .046), .031, .018), k=.01)); maxi = Mir(rc((.075, .064, .034), (.300, .030, -.010), .024, .021)); tipb = Mir(rc((.280, .016, .022), (.328, .014, -.010), .025, .018))
    f = U(U(cran, muz, k=.03), nasal, brow, post, zyg, maxi, tipb, k=.014); sock = Mir(ell((.118, .086, .134), (.043, .034, .030), rot=(.10, .42, .55))); nost = U(Mir(ell((.296, .0155, .058), (.042, .0110, .022), rot=(0, .50, .10))), ell((.318, 0, .052), (.018, .012, .015)), k=.004); hol = Mir(ell((.190, .078, .020), (.080, .020, .014), rot=(0, .32, .22))); temple = Mir(ell((-.005, .105, .165), (.055, .022, .048)))
    fl = lambda P: .0030 * np.sin((P[:, 0] * .8 + P[:, 2] * 1.1 + .006 * np.sin(P[:, 1] * 90)) * 170) * ss(.19, .24, P[:, 0]) * ss(.33, .30, P[:, 0]) * ss(.02, .05, P[:, 2]); sut = lambda P: P[:, 1] + .006 * np.sin(P[:, 0] * 160) + .004 * np.sin(P[:, 0] * 330)
    base = Cut(f, sock, nost, hol, temple, k=.008); g = lambda P: base(P) + fl(P) + .004 * np.exp(-(sut(P) / .0028) ** 2) * ss(.10, .13, P[:, 2] + .3 * P[:, 0]) * ss(-.02, .06, P[:, 0]); return g, sock, nost
def dhead():
    f, sock, nost = skull(); mouth = rc((.03, 0, -.038), (.33, 0, -.030), .040, .020); neck = U(mus((-.10, 0, -.06), (.02, 0, .10), .095, .8), Mir(ell((-.02, .078, .045), (.055, .036, .060))), k=.03); g = Cut(U(f, neck, k=.022), mouth, k=.006)
    def coat(C, M, P, N):
        edge = ss(.015, .075, P[:, 0] + .55 * P[:, 2] - .035 + .05 * (fbm(P, 22, 9) - .5)) * ss(-.045, -.015, P[:, 2] + .1 * P[:, 0]); H, M2 = hide_(lambda P: P[:, 0] * 0 + .75, 4)(mix(rgb(PAINT['skin'][0]), rgb(PAINT['skin'][1]), np.clip(.9 - fbm(P, 14, 2), 0, 1)[:, None]), M, P, N); C = mix(H, C, edge[:, None])
        rim = np.exp(-((edge - .45) / .22) ** 2); C = mix(C, rgb('3a100c'), (rim * .75)[:, None]); soot = ss(.030, -.004, sock(P)); C = mix(C, rgb('170807'), (soot * .92)[:, None]); C = mix(C, rgb('120706'), (ss(.012, -.002, nost(P)) * .9)[:, None]); C = C * mix(.62, 1.08, ss(.02, .20, P[:, 2] + .25 * P[:, 0]))[:, None]; mo = ss(.006, -.003, mouth(P) - .003); return mix(C, rgb('2b0706'), mo[:, None] * .9), M
    h = solid(g, 'bone', 5200, (-.24, -.18, -.16), (.40, .18, .29), .0042, hook=coat)
    for s in (-1, 1):                                                             # burning eyes with a slit, deep under the brow
        c = A(.118, s * .074, .134); e = And(ell(c, (.029, .022, .021), rot=(s * .1, .30, s * .45)), lambda P, c=c: (P[:, 2] - c[2]) + .62 * (P[:, 0] - c[0]) - .006, k=.002); solid(e, 'ember', 200, c - .045, c + .045, .0036, line=0, hook=lambda C, M, P, N, c=c, s=s: (mix(mix(rgb('ff2200'), rgb('ff8a1c'), ss(.022, .004, ln((P - c - A(.006, 0, -.004)) * A(1, .3, 1.2)))[:, None]), rgb('300500'), ss(.0048, .0022, np.abs((P - c) @ A(.80, -s * .60, .10) - .003))[:, None] * .85), M * 0 + A(.2, 3.55)))
        pass
    # great ram horns: many growth rings on a keeled core. The far one broke off long ago and still glows inside
    way = lambda s: [(.012, s * .050, .200), (-.012, s * .092, .292), (-.085, s * .150, .372), (-.190, s * .205, .388), (-.285, s * .245, .322), (-.312, s * .276, .212), (-.255, s * .305, .118), (-.150, s * .336, .100), (-.060, s * .372, .150), (-.020, s * .400, .225)]
    def ringed(t0, t1, n): 
        def rad(t, a):
            k = t0 + (t1 - t0) * t; u = k * 24 + .16 * math.sin(a * 2 + 1); saw = u % 1; ring = ss(0, .30, saw) * (1 - saw) ** .8; big = np.exp(-(((k * 24 / 4) % 1 - .02) / .06) ** 2); return .073 * (1 - k * .985) ** .66 * (1 + .09 * math.cos(3 * a + .5) + .05 * math.cos(a)) * (.90 + .16 * ring - .06 * big) * (1 + .20 * math.exp(-1) * np.exp(-(k / .03) ** 2))
        return rad
    def horny(C, M, P, N, al, scale): 
        u = (al * scale * 24) % 1; g_ = ss(.35, .0, u) * .6 + ss(.85, 1., u) * .5; k = al * scale; C = C * mix(1, .38, g_)[:, None]; C = mix(C, C * .3 + rgb('9c8568') * .75, (ss(.55, 1.0, k) * .85)[:, None]); return C, M
    for s, end in ((-1, 1.), (1, .47)):
        full = spline(way(s), 200); pts = full[:max(3, int(200 * end))]; r = ringed(0, end, 0); p = sweep(pts[::8 if end == 1 else 6] if end < 1 else way(s), r, 'dhorn', int(120 * (end ** .8)), 16, (0, 1, 0)); al = p.along; p.hook = lambda C, M, P, N, al=al, end=end: horny(C, M, P, N, al, end)
        solid(shell(ell((.010, s * .056, .206), (.090, .072, .050), rot=(s * -.45, .35, 0)), -.012, .004), 'skin', 260, (-.12, s * .066 - .1, .13), (.14, s * .066 + .1, .28), .0055, hide=[Grow(f, -.004)], hook=hide_(lambda P: P[:, 0] * 0 + .8, 14))
        if end < 1:
            e = unit(pts[-1] - pts[-4]); u = unit(np.cross(e, A(0, 1, 0))); w = np.cross(e, u); R = float(r(np.array([1.]), .5)[0]); g_ = np.random.default_rng(3); solid(ell(pts[-1], (R * .74,) * 3), 'ember', 110, pts[-1] - .07, pts[-1] + .07, .005, line=0, hook=ember('ffc060', 'ff3c08', 3.8))
            for i in range(11): a = i / 11 * math.tau; o = pts[-1] + (u * math.cos(a) + w * math.sin(a)) * R * .84; sweep([o - e * .03, o + e * .006, o + e * (.022 + .060 * g_.random() ** 1.5) - (o - pts[-1]) * .15], lambda t, a, : .0165 * (1 - t) ** .6, 'dhorn', 5, 5, line=.4)
    for s in (-1, 1):
        claw([(.075, s * .104, .215), (.055, s * .135, .262), (.015, s * .150, .305)], .020, 'dhorn')                            # brow thorns
        claw([(-.02, s * .105, .055), (-.060, s * .150, .030), (-.085, s * .185, -.025)], .019, 'dhorn')
        ear = spline([(-.045, s * .088, .128), (-.080, s * .150, .150), (-.130, s * .215, .150), (-.190, s * .275, .120)], 9); tube(ear, [.014, .025, .030, .029, .025, .020, .014, .008, .002], 'skin', 7, .30, up=(1, 0, .4), hook=hide_(lambda P: P[:, 0] * 0 + .85, 5))
    g_ = np.random.default_rng(8)
    for i, (x, l) in enumerate(((.322, .026), (.304, .072), (.276, .034), (.252, .040), (.229, .033), (.206, .038), (.184, .030), (.162, .034), (.140, .027), (.118, .024))):
        for s in (-1, 1): y = .010 + .026 * ss(.33, .26, x) + .030 * ss(.26, .10, x); z = -.013 + (.32 - x) * .12; q = l * (.45 if i == 1 and s > 0 else 1) * (.9 + .2 * g_.random()); r = .0125 if i == 1 else .0095; sweep([(x - .004, s * y, z + .012), (x + .004, s * (y + .006), z - q * .5), (x - (.014 if i == 1 else .003), s * (y + .002), z - q)], lambda t, a, r=r: r * (1 - t ** 1.25) ** .80 + .0006, 'tooth', 6, 6, line=.4)
    solid(And(ell((.0, 0, -.035), (.075, .052, .040)), pl((1, 0, .4), .075)), 'ember', 110, (-.09, -.07, -.09), (.10, .07, .03), .006, line=0, hook=ember('ffb040', 'ff3806', 3.8))
    fissure(g, (.13, -.012, .185), (.03, -.045, .235), .0075, 5, 3.2, 2); fissure(g, (.12, .04, .19), (.05, .07, .215), .006, 8, 3.0, 1)
    pelt(h, 210, .19, .0125, lambda p, n: (-1, p[1] * 1.2, -.25), lambda c: ss(-.0, -.05, c[:, 0]) * ss(-.12, -.02, c[:, 2]), tip='5a2a1e', lift=.35, bend=.8); return close('DvHead')
def djaw():
    b = U(And(At(rc((.0, 0, -.022), (.272, 0, -.052), .068, .029), s=(1, .80, 1)), pl((.08, 0, 1), -.006), k=.010), Mir(U(rc((-.030, .074, .022), (.0, .072, -.050), .021, .026), rc((.0, .072, -.050), (.17, .036, -.062), .026, .018), k=.012)), ell((.272, 0, -.055), (.036, .032, .028), cut=.08, seed=17), k=.018); trough = rc((-.02, 0, .006), (.27, 0, -.022), .040, .016); f = Cut(b, trough, k=.006)
    def coat(C, M, P, N): edge = ss(.10, .17, P[:, 0] + .05 * (fbm(P, 22, 3) - .5)) * ss(-.095, -.055, P[:, 2]); H, _ = hide_(lambda P: P[:, 0] * 0 + .6, 6)(mix(rgb(PAINT['skin'][0]), rgb(PAINT['skin'][1]), np.clip(.9 - fbm(P, 14, 2), 0, 1)[:, None]), M, P, N); C = mix(H, C * .9, edge[:, None]); m = ss(.010, .0, trough(P)); M = M.copy(); hot = m * ss(.17, .02, P[:, 0]); C = mix(C, mix(rgb('3a0906'), rgb('ff6a1a'), hot[:, None]), m[:, None]); M[:, 1] = np.where(hot > .15, 2 + hot * 1.9, M[:, 1]); return C, M
    j = solid(f, 'bone', 1700, (-.12, -.14, -.14), (.34, .14, .06), .0045, hook=coat); g_ = np.random.default_rng(9)
    for i, (x, l) in enumerate(((.300, .024), (.284, .066), (.257, .028), (.235, .034), (.213, .028), (.190, .032), (.167, .026), (.145, .030), (.122, .022))):
        for s in (-1, 1): y = .008 + .020 * ss(.32, .26, x) + .024 * ss(.27, .1, x); z = -.030 - (x - .1) * .06; q = l * (.70 + .35 * g_.random()); sweep([(x - .002, s * y, z - .014), (x + .006, s * (y + .006), z + q * .5), (x + (-.006 if i == 1 else .002), s * (y + .004), z + q)], lambda t, a, r=(.0120 if i == 1 else .0084): r * (1 - t ** 1.25) ** .80 + .0006, 'tooth', 6, 6, line=.4)
    solid(ell((.12, 0, -.018), (.120, .026, .013), rot=(0, .05, 0)), 'star', 150, (-.02, -.05, -.05), (.26, .05, .02), .005, line=0, hook=lambda C, M, P, N: (mix(rgb('ff7a22'), rgb('6e1512'), ss(.02, .11, P[:, 0])[:, None]), np.stack([M[:, 0], 2 + 1.8 * ss(.09, .02, P[:, 0])], 1)))
    pelt(j, 120, .25, .0125, lambda p, n: (-.10, -p[1] * 1.5, -1), lambda c: ss(-.050, -.068, c[:, 2]) * ss(.04, .16, c[:, 0]), tip='9a4a28', root='3a1610', lift=.10, bend=1.2, clump=.75, line=.10); pelt(j, 60, .15, .012, lambda p, n: (-.7, p[1] * 2, -1), lambda c: ss(.10, .02, c[:, 0]) * ss(.04, .06, np.abs(c[:, 1])), tip='7a3820', root='2a110c', lift=.15, seed=6, line=.12)
    return close('DvJaw')

# ---- trunk: bare muscle, the brand on the chest, a scarf in the team colour, iron collar and harness
SY = .285                                                                         # half the distance between the shoulder joints, as in HeroView.cs
def trunk():
    rib = ell((.0, 0, .250), (.142, .186, .190)); waist = ell((.008, 0, .055), (.106, .132, .160)); pec = Mir(ell((.104, .094, .306), (.064, .106, .076), rot=(.22, -.18, .10))); lat = Mir(mus((-.055, .185, .345), (-.03, .095, .02), .078, .5, .8)); trap = Mir(mus((-.055, .020, .500), (-.030, .245, .410), .062, .6)); scap = Mir(ell((-.112, .105, .325), (.052, .080, .105), rot=(.2, 0, 0))); ball_ = Mir(ell((-.005, .245, .372), (.078, .066, .074))); neck = At(rc((-.01, 0, .40), (.110, 0, .500), .100, .086), s=(1, .95, 1)); stm = Mir(mus((.128, .020, .430), (.050, .085, .535), .022, .6))
    abd = Mir(U(*[ell((.093 - .003 * i, .035, .200 - .053 * i), (.031, .036, .0290), rot=(0, .06 * i, .25)) for i in range(4)])); obl = Mir(U(mus((.045, .135, .13), (.082, .085, -.02), .034, .5), mus((.0, .140, .10), (.05, .115, -.06), .036, .5), k=.008)); ser = Mir(U(*[mus((.040, .176, .235 - .046 * i), (.098, .128, .205 - .046 * i), .0175, .5) for i in range(4)])); clav = Mir(rc((.108, .028, .408), (.040, .215, .428), .013, .017)); spine_ = U(*[ell((-.150 + .10 * max(0, (z - .30)), 0, z), (.018, .014, .016)) for z in np.arange(-.02, .46, .052)])
    body = U(U(rib, waist, neck, k=.05), lat, trap, scap, ball_, k=.022); f = U(U(U(body, pec, k=.010), abd, k=.013), obl, ser, k=.0085); f = U(f, clav, stm, spine_, k=.010); mid = lambda P: P[:, 1]; return lambda P: f(P) + .009 * np.exp(-(P[:, 1] / .009) ** 2) * ss(.02, .06, P[:, 0]) * ss(.40, .36, P[:, 2]) + .0016 * np.sin((P[:, 0] * .5 + np.abs(P[:, 1]) * .8 + P[:, 2] * .35) * 420) * ss(.10, .16, np.abs(P[:, 1])) * ss(.42, .36, P[:, 2])
def dchest():
    b = trunk(); skin = solid(b, 'skin', 6200, (-.27, -.36, -.17), (.26, .36, .64), .0055, hook=hide_(lambda P: ss(.02, -.13, P[:, 0]) * .9 + ss(.47, .56, P[:, 2]) * .8 + ss(.0, -.08, P[:, 2]) * .3, 2))
    sc, rt, up_ = (.150, -.088, .305), (.42, -.9, 0), (-.30, 0, 1); sign(b, sc, rt, up_, .062, .0062)                                    # the brand, and what it has split open
    for i, (a, e, w, tw) in enumerate((((.155, -.045, .255), (.120, -.004, .06), .0105, 3), ((.160, -.035, .330), (.120, .05, .400), .0080, 2), ((.120, -.150, .300), (.03, -.200, .20), .0085, 2), ((.120, .010, .17), (.09, .085, .06), .0075, 2), ((.155, .02, .26), (.13, .13, .27), .0085, 2), ((.07, -.150, .16), (.085, -.10, .03), .0065, 1), ((.05, .165, .18), (.08, .11, .02), .0065, 1), ((-.13, -.06, .40), (-.13, -.10, .15), .0085, 2))): fissure(b, a, e, w * .74, 30 + 7 * i, 3.6, tw)
    # scarf: a heavy torn roll of cloth round the neck
    Rs = rotm((0, .36, 0)); cs = A(.018, 0, .432)
    def scarf(P):
        q = (P - cs) @ Rs; a = np.arctan2(q[:, 1], q[:, 0]); R = 1 / np.sqrt((np.cos(a) / .150) ** 2 + (np.sin(a) / .178) ** 2); dip = .040 * np.cos(a); w = q[:, 2] + dip; rho = np.sqrt(q[:, 0] ** 2 + q[:, 1] ** 2) - R; tw = a * 2.0 + w * 26; fat = 1 + .28 * np.cos(a) + .10 * np.sin(a * 3 + 1); d = np.sqrt((rho / 1.0) ** 2 + (w / 1.45) ** 2) - .040 * fat; return (d - .0085 * np.sin(tw * 3.0 + 3 * vn(P, 9, 3)) - .004 * np.sin(tw * 7 + 2)) * .72
    sf = solid(scarf, 'cloth', 2600, (-.24, -.27, .28), (.27, .27, .60), .0055, team=True, hide=[Grow(b, .001)], hook=lambda C, M, P, N: (C * mix(.45, 1.05, ss(.35, .65, fbm(P, 10, 4)))[:, None], M))
    # iron collar with spikes, high on the neck
    Rn = (0, .62, 0); cc = (.082, 0, .498); R = rotm(Rn); col = Cut(cy(cc, .122, .026, .008, Rn, sq=(1, 1.0)), cy(cc, .102, .06, .001, Rn, sq=(1, 1.0))); solid(col, 'black iron', 520, (-.09, -.16, .36), (.25, .16, .64), .0055)
    for i in range(10): a = i * math.tau / 10 + .31; d = R @ A(math.cos(a), math.sin(a), 0); o = A(*cc) + d * .119; rivet(o, d, .013, 'steel'); i % 2 == 0 and claw([o, o + d * .022, o + d * .048], .013, 'steel', 1)
    fr = A(*cc) + R @ A(.128, 0, 0); solid(U(bx(tuple(fr), (.018, .028, .026), .006, Rn), At(tor((0, 0, 0), .024, .0075), tuple(fr + R @ A(.022, 0, -.012)), (math.pi / 2, 0, 0))), 'black iron', 200, fr - .08, fr + .08, .005)
    # harness: two worn straps that meet in an iron ring
    for n_, c_, s_ in (((.10, .66, .72), (.02, 0, .215), 1), ((.10, -.70, .66), (.02, 0, .195), 2)):
        st = band(b, c_, n_, .019, .013); solid(st, 'strap', 620, (-.27, -.34, -.08), (.27, .34, .58), .0058, hide=[b, scarf])
        for t in np.linspace(0, 1, 9): 
            y = -.17 + .34 * t; z = c_[2] - (y * n_[1]) / n_[2]
            if z < .37: p, n = on(st, (.45, y, z - .02), (-1, 0, 0)); p[0] < .3 and rivet(p, n, .0085, 'brass')
    p, n = on(b, (.5, .004, .205), (-1, 0, 0)); solid(At(tor((0, 0, 0), .034, .0095), tuple(p + n * .018), (0, math.pi / 2 - .05, 0)), 'black iron', 260, p - .07, p + .09, .0048)
    pelt(skin, 330, .17, .0125, lambda p, n: (-.7, p[1] * .8, -1), lambda c: ss(-.05, -.12, c[:, 0]) * (ss(.13, .05, np.abs(c[:, 1])) + .5 * ss(.40, .46, c[:, 2])) * ss(.02, .12, c[:, 2]), tip='4c241c', lift=.42, bend=.9)
    return close('DvChest')
def skullet(c, s, R=(0, 0, 0)):
    """A small human skull in iron, looking along +X."""
    Q = lambda f: At(f, c, R, s); f = Cut(U(ell((0, 0, .15), (.52, .42, .46)), At(bx((.18, 0, -.28), (.26, .25, .22), .06)), Mir(rc((.36, .30, .02), (.05, .36, -.05), .08, .07)), k=.10), Mir(ell((.44, .17, .06), (.20, .125, .13))), Mir(ell((.50, .035, -.13), (.10, .035, .09), rot=(.25, 0, 0))), k=.03); return Q(lambda P: f(P) + .02 * np.abs(np.sin(P[:, 1] * 30)) * ss(-.22, -.30, P[:, 2]) * ss(.2, .3, P[:, 0]))
def dpelvis():
    b = U(ell((0, 0, .015), (.118, .142, .115)), Mir(ell((-.030, .085, -.050), (.110, .092, .100))), k=.04); sk = solid(b, 'skin', 500, (-.2, -.23, -.2), (.2, .23, .16), .007, hook=hide_(lambda P: P[:, 0] * 0 + .7, 3)); pelt(sk, 190, .13, .013, lambda p, n: (-.3, p[1] * .5, -1), lambda c: ss(.0, -.03, c[:, 2]), tip='3d211b', lift=.35)
    wr = And(lambda P: b(P) - .018 - .010 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 11 + 4 * vn(P, 7, 6)) * ss(.05, -.06, P[:, 2]), lambda P: P[:, 2] - .07, lambda P: -.060 + .06 * (np.abs((P[:, 1] * 15 + P[:, 0] * 9 + 40) % 2 - 1) - .5) - P[:, 2], k=.006); solid(wr, 'cloth', 1100, (-.22, -.25, -.2), (.22, .25, .12), .006, team=True, hide=[Grow(b, .002)])
    be = And(Grow(b, .030), lambda P: np.abs(P[:, 2] - .035 + .10 * P[:, 0]) - .036, k=.007); solid(lambda P: be(P) + .002 * ss(.004, .001, np.abs(np.abs(P[:, 2] - .035 + .10 * P[:, 0]) - .027)), 'strap', 700, (-.22, -.27, -.06), (.24, .27, .14), .006, hide=[Grow(b, .008)])
    for y in (-.115, .115, -.185, .185):                                                 # iron plates riveted on the belt
        a = math.asin(max(-1, min(1, y / .19))); d = (math.cos(a), math.sin(a) * 1.0, 0); p, n = on(be, (d[0] * .5, d[1] * .5, .035 - .05 * d[0]), (-d[0], -d[1], 0)); solid(bx(tuple(p + n * .003), (.007, .026, .031), .005, (0, .08, math.atan2(n[1], n[0]))), 'black iron', 120, p - .06, p + .06, .005); [rivet(p + n * .009 + A(0, 0, z), n, .0065, 'brass') for z in (-.020, .020)]
    p, n = on(be, (.4, 0, .025), (-1, 0, 0)); sk_ = skullet(tuple(p + A(.018, 0, .004)), .098); solid(sk_, 'steel', 900, p - .09, p + .10, .0036)
    for s in (-1, 1): claw([p + A(.012, s * .030, .030), p + A(.020, s * .075, .040), p + A(.018, s * .098, .085)], .015, 'steel', 1); solid(ell(tuple(p + A(.048, s * .0165, .011)), (.010, .010, .010)), 'ember', 40, p + A(.02, s * .0165 - .02, -.02), p + A(.075, s * .0165 + .02, .04), .0036, line=0, hook=ember('ffd080', 'ff5a12', 4))
    for i in range(7):                                                                    # a chain that swings from hip to hip
        t = (i + .5) / 7; y = -.135 + .10 * t; z = -.005 - .055 * math.sin(math.pi * t) - .01; q, m = on(be, (.4, y, .0), (-1, 0, 0)); solid(At(tor((0, 0, 0), .0125, .0045, sq=(1, 1.4, 1)), (q[0] + .012, y, z), (math.pi / 2 * (i % 2) + .4, 0, .3 + math.cos(math.pi * t) * .8)), 'steel', 70, (q[0] - .03, y - .03, z - .03), (q[0] + .05, y + .03, z + .03), .0038, line=.5)
    return close('DvPelvis')

# ---- limbs
def darm():
    delt = U(ell((.0, -.012, .000), (.086, .082, .104), rot=(.18, 0, 0)), mus((.040, -.02, .055), (.022, -.028, -.13), .042, .4), mus((-.045, -.02, .050), (-.012, -.030, -.13), .042, .4), k=.010); bi = mus((.030, .012, -.06), (.026, .004, -.262), .049, .42, .9); tri = U(mus((-.040, .004, -.04), (-.022, .0, -.265), .050, .4, .8), mus((-.022, -.036, -.07), (-.010, -.022, -.25), .034, .4, .85), k=.006); core = rc((0, 0, -.05), (.0, 0, -.27), .048, .044); f = U(U(core, bi, tri, k=.008), delt, k=.010); b = lambda P: f(P) - .0014 * np.sin((P[:, 0] + P[:, 1] * .6 + P[:, 2] * .12) * 420) * ss(.06, .02, P[:, 2]) * ss(-.24, -.15, P[:, 2])
    a = solid(b, 'skin', 2000, (-.13, -.13, -.35), (.13, .12, .13), .0052, hook=hide_(lambda P: ss(-.16, -.27, P[:, 2]) * .7 + ss(.02, -.07, P[:, 0]) * .5, 5)); fissure(b, (.03, -.085, .03), (.02, -.07, -.12), .0075, 41, 3.2, 2); fissure(b, (.06, -.01, -.10), (.055, .0, -.21), .0065, 43, 3.1, 1); vein(b, [(.055, -.030, -.08), (.062, -.020, -.15), (.050, -.026, -.21), (.040, -.03, -.26)]); return close('DvArm')
def vein(f, pts, r=.0050):
    q = [stick(f, p)[0] for p in spline(pts, 10)]; tube(q, [r * (.5 + .5 * math.sin(math.pi * min(1, .15 + i / 9 * .85))) for i in range(10)], 'skin', 4, line=0, hook=hide_(lambda P: P[:, 0] * 0 + .35, 5))
def dfore():
    b = U(mus((.012, -.012, .030), (.006, -.004, -.245), .064, .42, .62), mus((-.020, .012, .010), (-.004, .006, -.26), .058, .45, .65), rc((0, 0, 0), (.0, 0, -.275), .044, .037), ell((-.030, 0, .004), (.044, .044, .050)), k=.012); solid(b, 'skin', 1300, (-.12, -.12, -.34), (.12, .12, .11), .0052, hook=hide_(lambda P: ss(.0, -.20, P[:, 2]) * 1.1 + .1, 6))
    sleeve = U(cy((.0, 0, -.165), .066, .090, .010, r2=.053), k=0); v = shell(sleeve, -.007, .006); cutz = lambda P: np.abs(P[:, 2] + .165 + .10 * P[:, 0]) - .078; vam = And(v, cutz, k=.004); solid(vam, 'black iron', 900, (-.10, -.10, -.28), (.10, .10, -.05), .0050, hide=[b])            # iron vambrace over cloth in the team colour
    for z in (-.098, -.232): solid(And(shell(cy((0, 0, z), .069 if z > -.15 else .058, .014, .005), -.009, .004), lambda P: np.abs(P[:, 2] - z + .10 * P[:, 0]) - .011, k=.003), 'brass', 260, (-.09, -.09, z - .04), (.09, .09, z + .04), .0048); 
    for i in range(6): a = i * math.tau / 6 + .5; rivet((.065 * math.cos(a), .065 * math.sin(a), -.128), (math.cos(a), math.sin(a), 0), .008, 'steel')
    for i, z in enumerate((-.115, -.160, -.205)): a = -1.15; d = A(math.cos(a), math.sin(a), 0); o = d * (.066 - i * .004) + A(0, 0, z); claw([o, o + d * .026 + A(0, 0, .012), o + d * .050 + A(0, 0, .036)], .0145 - i * .0015, 'steel', 1)
    rg = lambda P: And(lambda P: b(P) - .016 - .006 * np.abs(np.sin((P[:, 2] + .4 * P[:, 0] - .2 * P[:, 1]) * 95)), lambda P: np.abs(P[:, 2] + .062 + .02 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 5)) - .030, k=.006)(P); solid(rg, 'cloth', 620, (-.12, -.12, -.13), (.12, .12, .02), .0058, team=True, hide=[b]); w = lambda P: And(lambda P: b(P) - .010 - .004 * np.abs(np.sin((P[:, 2] + .3 * P[:, 0]) * 120)), lambda P: np.abs(P[:, 2] + .262) - .022, k=.004)(P); solid(w, 'cloth', 300, (-.1, -.1, -.31), (.1, .1, -.22), .0055, team=True, hide=[b])
    sweep([(-.030, -.05, -.062), (-.060, -.070, -.10), (-.072, -.076, -.17), (-.098, -.066, -.235)], lambda t, a: (.026 * (1 - t) ** .5 + .002) * (.25 + .75 * abs(math.cos(a))), 'cloth', 10, 7, (0, 1, 0), team=True)
    claw([(-.045, 0, .0), (-.092, 0, .025), (-.150, 0, .085)], .032, 'dhorn', .9); return close('DvFore')
def fingers(rows, thumb, palm, tris, name, dark=.95):
    """rows: joints of each finger from the knuckle to the tip, then the claw as two more points."""
    f = [palm]; cl = []
    for i, (j, r) in enumerate(rows + [thumb]):
        j = [A(*q) for q in j]; bones = j[:-2]; f.append(U(*[mus(bones[k], bones[k + 1], r * (1.02 - .06 * k), .80) for k in range(len(bones) - 1)], *[ell(tuple(bones[k]), (r * (1.16 - .05 * k),) * 3) for k in range(len(bones))], k=.006)); cl.append(([bones[-1] + (bones[-1] - bones[-2]) * .10, j[-2], j[-1]], r * 1.02))
    g = U(U(*f[1:], k=.004), palm, k=.012); solid(g, 'skin', tris, (-.09, -.10, -.15), (.27, .15, .15), .0042, hook=hide_(lambda P: P[:, 0] * 0 + dark, 7)); [claw(p, r) for p, r in cl]; return g
def dhand():
    """The open hand: palm towards +Y, fingers along +X, thumb below."""
    palm = U(ell((.056, .0, .002), (.066, .032, .062)), ell((.030, .022, -.040), (.042, .026, .032)), rc((-.03, 0, 0), (.03, 0, 0), .037, .040), *[mus((.02, -.022, .022 - .018 * i), (.108, -.018, .052 - .034 * i), .0085, .7) for i in range(4)], k=.012); rows = []
    for i in range(4): z = .056 - i * .037; s = (1.5 - i) * .016; k = (.95, 1.08, 1.02, .82)[i]; rows.append(([(.108, -.008, z), (.108 + .054 * k, -.016, z + s), (.108 + .090 * k, .008, z + s * 1.5), (.108 + .106 * k, .036, z + s * 1.7), (.108 + .124 * k, .066, z + s * 1.9), (.108 + .112 * k, .112, z + s * 1.9)], .0185 - .001 * (i == 3)))
    g = fingers(rows, ([(.020, .014, -.046), (.062, .030, -.088), (.094, .052, -.104), (.112, .078, -.112), (.112, .120, -.114)], .0205), palm, 2600, 'DvHand'); fissure(g, (.01, -.045, .02), (.10, -.04, .01), .006, 60, 3.1, 2); return close('DvHand')
GRIP = (.080, .046)                                                               # the shaft runs along Z through this point of the closed hand
def dgrip():
    """The fist round the shaft of the trident, thumb on top."""
    palm = U(ell((.045, -.004, .0), (.062, .030, .058)), ell((.022, .020, .030), (.038, .028, .030)), rc((-.03, 0, 0), (.03, 0, 0), .037, .040), *[mus((.01, -.024, .024 - .018 * i), (.094, -.012, .048 - .032 * i), .0085, .7) for i in range(4)], k=.012); rows = [([(.098, -.004, .050 - .033 * i), (.134, .038, .049 - .033 * i), (.112, .082, .048 - .033 * i), (.078, .092, .047 - .033 * i), (.050, .092, .046 - .033 * i), (.022, .078, .044 - .033 * i)], .0190 - .001 * (i == 3)) for i in range(4)]
    fingers(rows, ([(.016, .016, .040), (.034, .066, .078), (.066, .092, .086), (.092, .100, .086), (.128, .096, .082)], .0205), palm, 2400, 'DvGrip'); return close('DvGrip')
def dpauldron():
    """Shoulder armour of the near arm: three plates of black iron with horns, and torn cloth below."""
    Rp = rotm((-.42, 0, 0)); P0 = lambda P: P @ Rp; base = ell((0, .0, .004), (.112, .104, .122)); el = lambda P: base(P0(P))
    for i, (g0, lo, hi_) in enumerate(((.024, .018, .2), (.016, -.040, .036), (.008, -.092, -.022))):
        f = And(shell(el, g0 - .010, g0), lambda P, lo=lo: lo - P0(P)[:, 2] - .010 * np.cos(np.arctan2(P0(P)[:, 1], P0(P)[:, 0]) * 6 + i), lambda P, h=hi_: P0(P)[:, 2] - h, lambda P: P0(P)[:, 1] - .068, k=.005); solid(f, 'black iron', (1100, 800, 800)[i], (-.17, -.19, -.17), (.17, .15, .18), .0056)
        for a in np.linspace(-2.75, -.40, 7): d = Rp @ A(math.cos(a), math.sin(a), 0); z0 = Rp @ A(0, 0, lo + .013); p, n = on(f, z0 + d * .22, -d, .3); ln(p) < .2 and rivet(p - n * .001, n, .0078, 'brass')
    c = Rp @ A(.0, -.122, .040); 
    for a, b_, l, r in ((-.02, .11, .105, .030), (-.055, .095, .075, .024), (.050, .098, .080, .024)): d = unit(Rp @ A(a * 1.6, -.045, b_)); p, n = on(el, d * .3, -d, .4); q = p + n * .020; claw([q - n * .006, q + n * l * .45 + A(-.010, 0, .004), q + n * l + A(-.040, 0, .030)], r, 'dhorn', .92, line=1); solid(tor(tuple(q + n * .004), r * 1.02, .0065, (math.acos(max(-1, min(1, float(n[2])))) * 0, 0, 0)), 'brass', 10, q - .001, q + .001, .005) if False else None
    dn = unit(Rp @ A(.32, -1, .02)); p, n = on(el, dn * .3, -dn, .4); q = p + n * .026; ax = unit(np.cross(A(0, 0, 1), n)); up2 = np.cross(n, ax); disc = lambda P: np.maximum(ln((P - q) - ((P - q) @ n)[:, None] * n) - .048, np.abs((P - q) @ n) - .007); solid(lambda P: smax(disc(P), -(np.maximum(ln((P - q) - ((P - q) @ n)[:, None] * n) - .040, np.abs((P - q - n * .008) @ n) - .004)), .002), 'black iron', 420, q - .07, q + .07, .0046); sign(disc, q + n * .006, ax, up2, .033, .0044, 95, .0008, 3.6)
    cl = U(ell((0, -.004, -.005), (.096, .090, .104)), cy((-.002, -.004, -.12), .094, .13, .01, r2=.092), k=.03); hem = lambda P: -.150 - .06 * ss(.02, -.08, P[:, 0]) + .070 * (np.abs((P[:, 0] * 21 + P[:, 1] * 15 + 40) % 2 - 1) - .5) + .03 * (fbm(P, 20, 8) - .5) - P[:, 2]; g = lambda P: smax(cl(P) - .010 - .009 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 9 + 4 * vn(P, 7, 3)) * ss(.0, -.12, P[:, 2]), hem(P), .005)
    solid(And(Cut(g, U(ell((0, 0, -.01), (.092, .086, .100)), cy((0, 0, -.2), .090, .19, .01))), lambda P: P[:, 2] - .0), 'cloth', 1500, (-.15, -.15, -.32), (.15, .15, .03), .0058, team=True, hook=lambda C, M, P, N: (mix(C, C * .35, ss(.05, .0, -hem(P))[:, None]), M)); return close('DvPlate')
def down(p, n): return (-.30, n[1] * .3, -1)
def dthigh():
    b = U(U(mus((.030, -.012, .02), (.045, -.004, -.285), .086, .45, .8), mus((-.042, 0, .015), (-.012, 0, -.28), .082, .42, .75), mus((.010, -.050, .0), (.030, -.026, -.26), .058, .4, .85), k=.010), rc((0, 0, -.02), (.02, 0, -.29), .070, .050), ell((.052, 0, -.285), (.034, .034, .038)), k=.014); t = solid(b, 'skin', 1300, (-.17, -.14, -.38), (.17, .13, .12), .0062, hook=hide_(lambda P: P[:, 0] * 0 + .62, 8)); pelt(t, 430, .125, .0125, down, lambda c: ss(.05, -.03, c[:, 2]) * (.40 + .60 * ss(.09, .02, c[:, 0])), tip='5a2c20', bend=.9, clump=.5); return close('DvThigh')
def dshin():                                                                        # knee to hock
    b = U(mus((-.018, 0, .0), (-.030, 0, -.26), .070, .42, .62), mus((.018, -.012, .0), (.004, -.004, -.29), .050, .5, .7), rc((0, 0, .0), (.0, 0, -.32), .046, .032), ell((.012, 0, .0), (.050, .046, .050)), k=.012); t = solid(b, 'skin', 1000, (-.13, -.1, -.4), (.11, .1, .09), .0058, hook=hide_(lambda P: P[:, 0] * 0 + .70, 9)); fissure(b, (.055, -.03, -.06), (.040, -.025, -.22), .0075, 70, 3.2, 2); pelt(t, 260, .115, .0118, down, lambda c: (.12 + ss(.02, -.03, c[:, 0])) * ss(.03, -.03, c[:, 2]), tip='5a2c20', bend=.9, clump=.5); return close('DvShin')
def dcannon():                                                                      # hock to hoof
    b = U(ell((-.012, 0, .0), (.044, .036, .046)), rc((.006, 0, -.02), (.008, 0, -.21), .027, .026), rc((-.030, 0, .0), (-.022, 0, -.20), .0125, .012), *[rc((.026, y, -.03), (.022, y * 1.4, -.20), .008, .008) for y in (-.012, .012)], ell((.0, 0, -.212), (.047, .046, .036)), k=.009); t = solid(b, 'skin', 800, (-.09, -.08, -.3), (.08, .08, .08), .0052, hook=hide_(lambda P: P[:, 0] * 0 + .95, 10))
    cu = Cut(cy((-.002, 0, -.115), .054, .026, .007), cy((-.002, 0, -.115), .040, .06, .001)); solid(cu, 'black iron', 300, (-.08, -.08, -.17), (.08, .08, -.06), .005); [rivet((-.002 + .053 * math.cos(a), .053 * math.sin(a), -.115), (math.cos(a), math.sin(a), 0), .009, 'steel') for a in [i * math.tau / 6 + .3 for i in range(6)]]; solid(At(tor((0, 0, 0), .017, .0055, sq=(1, 1.3, 1)), (.012, -.062, -.140), (1.2, .3, 0)), 'steel', 110, (-.03, -.1, -.19), (.05, -.02, -.09), .0042, line=.5)
    pelt(t, 80, .085, .0110, down, lambda c: ss(-.01, -.03, c[:, 0]) * ss(-.07, -.02, c[:, 2]), tip='5a2c20'); pelt(t, 190, .062, .0085, lambda p, n: (p[0] * 3, p[1] * 3, -1), lambda c: ss(-.17, -.20, c[:, 2]), tip='5a2c20', seed=5, lift=.35, bend=1.2); return close('DvCannon')
def dhoof():
    def one(P):                                                                       # one half of the cloven hoof: a tall wall, a sharp toe, a flat sole
        z = np.clip((P[:, 2] + .092) / .104, 0, 1.2); x = P[:, 0] + .050 * z; y = P[:, 1] - .004; L = .120 - .044 * z; W = .062 - .020 * z; u = np.clip((x + .055) / (L + .055), 0, 1); w = W * np.sqrt(np.clip(1 - u ** 2.4, 0, 1)) * (.80 + .20 * ss(0, .3, u)); d = np.maximum(np.maximum(y - w, -y + .004 * ss(0, .5, u) + .002), np.maximum(-.055 - x, x - L) * .8); return smax(smax(d * .8, -.092 - P[:, 2], .005), P[:, 2] - .010, .010)
    t = Mir(lambda P: one(P) + .0007 * np.sin(P[:, 2] * 520 + P[:, 0] * 60) * ss(-.088, -.07, P[:, 2])); solid(t, 'talon', 1100, (-.08, -.1, -.12), (.16, .1, .04), .0045, hook=lambda C, M, P, N: (mix(C, rgb('6d5a48') * (.6 + .8 * fbm(P, 30, 2))[:, None], (ss(-.070, -.090, P[:, 2]) * .7)[:, None]), M)); solid(bx((.035, 0, -.048), (.050, .003, .030), .002), 'ember', 40, (-.05, -.02, -.1), (.13, .02, .0), .006, line=0, hook=ember('ff9a40', 'c42a06', 2.7)); return close('DvHoof')

# ---- cloth, tail, chain
def torn(name, L, W0, W1, seed, curve, rip=.16, folds=.018, nu=17, nv=14, holes=0):
    g = np.random.default_rng(seed); cut = g.random(60); hs = [(g.uniform(.15, .85), g.uniform(.45, .85), g.uniform(.03, .07)) for _ in range(holes)]
    def pos(u, v):
        t = u * 11; i = np.floor(t).astype(int); fr = t - i; e = 1 - rip * (cut[i] * (1 - fr) + cut[i + 1] * fr) * 2 * (.3 + .7 * np.abs(np.sin(u * 23 + seed))); z = v * e * L; w = mix(W0, W1, v); y = (u - .5) * w; x = curve(u, v) + folds * np.sin(u * 15 + seed + v * 1.6) * (.45 + .8 * v) + folds * .35 * np.sin(u * 37 + v * 5 + seed) * (.3 + v) + .005 * np.sin(v * 13 + u * 7); return np.stack([x, y, -z], 1)
    def hook(C, M, P, N):
        z = -P[:, 2] / L; u = P[:, 1] / np.maximum(mix(W0, W1, z), .01) + .5; C = C * mix(.60, 1.10, ss(-.5, .5, np.sin(u * 15 + seed + z * 1.6)))[:, None]; dirt = ss(.45, 1.0, z + .35 * (fbm(P, 14, seed) - .5)); C = mix(C, rgb('2a2422'), (dirt * .50)[:, None]); b = ss(.030, .018, np.abs(np.abs(u - .5) - .43)) * ss(.95, .8, z); C = mix(C, C * 1.6 + .10, (b * .5)[:, None]); al = np.clip(ss(.80, 1.02, z + .3 * (fbm(P, 18, seed + 1) - .5)), 0, .6); return C, M, al
    sheet(pos, nu, nv, 'cloth', .010, team=True, hook=hook); return close(name)
def dcape(): return torn('DvCape', .82, .30, .56, 3, lambda u, v: -.07 * np.sin(u * math.pi) * (1 - .6 * v) - .03 * v - .030 * v * np.abs(np.sin(u * 10.5 + .4)) ** .8, .24, .030, 34, 14)
def dclothf(): return torn('DvClothF', .50, .17, .15, 5, lambda u, v: .03 * np.sin(u * math.pi), .22, .011, 13, 13)
def dclothb(): return torn('DvClothB', .42, .25, .22, 8, lambda u, v: -.04 * np.sin(u * math.pi), .22, .016, 13, 11)
def dtail():
    f = lambda t, a: (.050 * (1 - t) ** .8 + .011) * (1 + .07 * np.abs(np.sin(t * 60)) + .16 * max(0, math.cos(a - math.pi)) ** 6); sweep([(0, 0, -.98 * i / 6) for i in range(7)], f, 'skin', 46, 11, (1, 0, 0), hook=hide_(lambda P: ss(-.25, -.85, P[:, 2]) * 1.1 + .1, 9))
    for i in range(12): k = i / 12; r = .050 * (1 - k * .92) ** .8 + .008; z = -.05 - k * .84; claw([(-r * .8, 0, z), (-r * 1.6 - .008, 0, z - .026), (-r * 1.9 - .010, 0, z - .064 * (1 - k * .4))], .019 * (1 - k * .55), 'dhorn', .7, line=.6)
    sp = And(U(At(ell((0, 0, 0), (.020, .058, .115)), (0, 0, -1.055)), k=0), lambda P: np.abs(P[:, 0]) - .017 + np.abs(P[:, 1]) * .24 + np.abs(P[:, 2] + 1.04) * .02, lambda P: np.abs(P[:, 1]) * .92 + (-P[:, 2] - 1.155) * .40, k=.003); solid(sp, 'dhorn', 380, (-.04, -.09, -1.19), (.04, .09, -.93), .0048)
    for s in (-1, 1): claw([(0, s * .034, -1.0), (0, s * .072, -.975), (0, s * .090, -.925)], .017, 'dhorn', .7, up=(1, 0, 0))
    fissure(U(rc((0, 0, -.1), (0, 0, -.9), .046, .016)), (.0, -.05, -.10), (.0, -.03, -.60), .0065, 77, 3.0, 2); return close('DvTail')
def dchain():
    for i in range(5):
        z = -.026 - i * .043; R = (math.pi / 2, 0, i * math.pi / 2 + .3); f = At(tor((0, 0, 0), .020, .0070, sq=(1, 1.38, 1)), (0, 0, z), R)
        if i == 4: f = Cut(f, bx((.012, 0, z - .03), (.03, .03, .02), .002, (0, .5, 0)))
        solid(f, 'steel', 150, (-.05, -.05, z - .05), (.05, .05, z + .05), .0042, line=.6)
    return close('DvChain')

# ---- the trident. It points along +X, the hand holds it at the origin. Dearer ones differ in metal and in the colour of the fire
TRI = [(None, 'ff4a10', 'ffd27a'), (('27405e', '0c1420', '9fc4ea'), '1f8cff', 'c8ecff'), (('46305c', '150d20', 'c3a0e6'), '9a3cff', 'e6ccff'), (('a0721f', '331c06', 'ffe39a'), 'ffae18', 'fff2c0')]
def trident(k):
    old = {n: PAINT[n] for n in ('black iron', 'steel')}; met, cold, hot = TRI[k]
    if met: PAINT['steel'] = (*met, .28, 1, .35, 1)
    glow = ember(hot, cold, 3.9); shaft = lambda t, a: .0195 * (1 + .13 * np.cos(2 * a + t * 95)) * (1 + .05 * np.sin(t * 200)); sweep([(-.70, 0, 0), (-.35, 0, 0), (0, 0, 0), (.34, 0, 0)], shaft, 'black iron', 90, 10, (0, 0, 1))
    wrap = lambda t, a: .0245 * (1 + .09 * np.abs(np.sin(t * 34 + a * .5))) ; sweep([(-.17, 0, 0), (0, 0, 0), (.16, 0, 0)], wrap, 'strap', 44, 10, (0, 0, 1)); X_ = (0, math.pi / 2, 0)
    for x, r in ((-.185, .034), (.175, .034), (-.52, .030), (.335, .038)): solid(U(cy((x, 0, 0), r, .013, .005, X_), tor((x, 0, 0), r, .007, X_), k=.003), 'steel', 160, (x - .04, -.06, -.06), (x + .04, .06, .06), .0048)
    solid(U(ell((-.735, 0, 0), (.045, .032, .032), cut=.12, seed=5, n=14, k=.002), cy((-.70, 0, 0), .030, .012, .004, X_), k=.003), 'steel', 220, (-.80, -.05, -.05), (-.66, .05, .05), .0048); sweep([(-.76, 0, 0), (-.80, 0, 0), (-.87, 0, 0)], lambda t, a: .018 * (1 - t) ** .7 + .001, 'steel', 6, 6, (0, 0, 1))
    # the head: a horned yoke that carries three barbed blades
    yoke = Mir2(U(mus((.355, 0, .0), (.395, 0, .120), .030, .75), mus((.395, 0, .115), (.470, 0, .178), .026, .8), mus((.470, 0, .175), (.565, 0, .176), .021, .9), k=.012)); hub = ell((.375, 0, 0), (.062, .040, .050), cut=.10, seed=9, n=18, k=.002); solid(U(yoke, hub, k=.012), 'black iron', 1500, (.28, -.07, -.24), (.62, .07, .24), .0055)
    def blade(x0, z0, L, W, D):
        """A leaf blade with two barbs, a ridge down the middle and hollow-ground faces."""
        def f(P):
            x = (P[:, 0] - x0) / L; z = np.abs(P[:, 2] - z0); w = np.where(x < .28, W * (.40 + .18 * ss(.0, .28, x)), W * (1.06 * np.clip(1 - (x - .28) / .72, 0, 1) ** .80 + .02)); edge = (z - w); thick = D * np.clip(1 - z / np.maximum(w, .004), 0, 1) ** .75 * (1 - .5 * ss(.5, 1, x)) + .0012; return np.maximum(np.maximum(edge * .75, np.abs(P[:, 1]) - thick), np.maximum(-x, x - 1) * L)
        return f
    def barb(x0, z0, s, W): return And(mus((x0, 0, z0 + s * W * .5), (x0 - .062, 0, z0 + s * W * 1.75), .014, .35, .5), lambda P: np.abs(P[:, 1]) - .010, k=.003)
    for x0, z0, L, W, D in ((.40, 0, .50, .046, .021), (.545, .176, .270, .034, .017), (.545, -.176, .270, .034, .017)):
        f = U(blade(x0, z0, L, W, D), barb(x0 + L * .30, z0, 1, W), barb(x0 + L * .30, z0, -1, W), k=.004); solid(f, 'steel', 900 if z0 == 0 else 620, (x0 - .08, -.05, z0 - .12), (x0 + L + .03, .05, z0 + .12), .0046)
        for y in (-1, 1): e = x0 + L * .80; q = [A(x, y * .3, z0 + .0035 * math.sin(x * 60)) for x in np.linspace(x0 + .05, e, 9)]; q = [on(f, p, (0, -y, 0), .5)[0] for p in q]; crackle(q, y, .0095 if z0 == 0 else .0075, cold, hot)
    for s in (-1, 1): claw([(.385, 0, s * .125), (.345, 0, s * .185), (.375, 0, s * .245)], .021, 'steel', .85); claw([(.36, 0, s * .035), (.300, 0, s * .070), (.262, 0, s * .120)], .017, 'steel', .85)
    for y in (-1, 1): solid(ell((.380, y * .036, 0), (.027, .015, .023)), 'ember', 160, (.33, y * .036 - .025, -.04), (.43, y * .036 + .025, .04), .0042, line=0, hook=glow); solid(tor((.380, y * .034, 0), .029, .0062, X90), 'steel', 160, (.33, y * .034 - .02, -.045), (.43, y * .034 + .02, .045), .0044)
    if k == 3: [claw([(.385, 0, s * .06), (.44, 0, s * .098), (.505, 0, s * .092)], .012, 'steel', .9) for s in (-1, 1)]
    if k: [solid(ell((-.60 + .05 * i, 0, 0), (.012, .0245, .0245)), 'ember', 60, (-.63 + .05 * i, -.03, -.03), (-.57 + .05 * i, .03, .03), .0045, line=0, hook=glow) for i in range(k)]
    r = close('DvTrident' + (str(k) if k else ''), (k * 2, 0, -1.6)); PAINT.update(old); return r
def Mir2(f): return lambda P: f(np.stack([P[:, 0], P[:, 1], np.abs(P[:, 2])], 1))
def crackle(q, y, w, cold, hot):
    """A burning groove along the middle of a blade."""
    q = np.array(q, F); n = len(q); V, N, T, al = [], [], [], []; g = np.random.default_rng(4)
    for i in range(n):
        r = w * (.35 + .65 * math.sin(math.pi * min(1, .12 + i / (n - 1) * .88))) * (.8 + .4 * g.random())
        for kz, h, a in ((-1.5, -.001, 0), (-.6, .0022, .5), (0, .0028, 1), (.6, .0022, .5), (1.5, -.001, 0)): V.append(q[i] + A(0, y * h, kz * r)); N.append(unit(A(0, y, kz * .4))); al.append(a)
    for i in range(n - 1):
        for k in range(4): a = i * 5 + k; T += [(a, a + 5, a + 1), (a + 1, a + 5, a + 6)]
    al = np.array(al, F); add(Piece(np.array(V, F), np.array(T), np.array(N, F), 'ember', None, 0), hook=lambda C, M, P, N: (mix(mix(rgb('160503'), rgb(cold), ss(0, .5, al)[:, None]), rgb(hot), ss(.5, 1, al)[:, None]), np.stack([np.full(len(P), .4, F), 2 + 2.0 * ss(.1, .7, al)], 1)))

PARTS = dict(DvHead=dhead, DvJaw=djaw, DvChest=dchest, DvPelvis=dpelvis, DvArm=darm, DvPlate=dpauldron, DvFore=dfore, DvHand=dhand, DvGrip=dgrip, DvThigh=dthigh, DvShin=dshin, DvCannon=dcannon, DvHoof=dhoof, DvCape=dcape, DvClothF=dclothf, DvClothB=dclothb, DvTail=dtail, DvChain=dchain)
TWICE = ('DvArm', 'DvFore', 'DvThigh', 'DvShin', 'DvCannon', 'DvHoof')
if __name__ == '__main__':
    made = {n: f() for n, f in PARTS.items()}
    for i, o in enumerate(made.values()): o.location = (i * .6, 0, 0)
    for k in range(4): trident(k)
    print('DEVIL TRIS', sum(len(o.data.polygons) * (2 if n in TWICE else 1) for n, o in made.items())); export()

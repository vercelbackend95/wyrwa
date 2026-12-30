# blender -b --factory-startup -t 4 -P m_grok.py -- [preview.png]
# Sculpts Grok the Hooker: a rotting butcher, his hook on a chain, his nail shotgun in four rarities and the scrap it spits.
# Same tools as the devil (m_hero.py) and the same rules: joints at the origin, front +X, limbs hang down -Z. The near side (towards the camera) is -Y.
# He is lopsided on purpose: the torn cheek, the open eye and the stapled belly are on the near side, which the game always shows.
# Team colour: trousers, the sash round his belly and the rag on the pack.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import m_hero as H
from m_hero import *
sc = H.sc
PAINT.update({
    'skin': ('8b8566', '33232a', 'b5ad86', .40, 0, .30, .45), 'gum': ('74252c', '22060a', 'a84a4c', .16, 0, .4, .3), 'ivory': ('c4aa60', '3a220e', 'e2d298', .30, 0, .7, .4), 'eyew': ('cfc27e', '7a5a2a', 'efe6b0', .08, 0, .1, 0),
    'apron': ('b9ae93', '3a2c1e', 'd8cfb4', .46, 0, .55, .6), 'gauze': ('9a8c6c', '30241a', 'c4b894', .85, 0, .6, .6), 'welly': ('34362a', '0e0d0a', '74755c', .30, 0, .6, .7), 'sole': ('1d1a18', '080706', '4a423a', .7, 0, .5, .8),
    'rust': ('33281f', '100a07', '604636', .70, .35, .9, .9), 'pipe': ('43403d', '15110f', 'a39c92', .40, 1, .8, 1.0), 'slime': ('8f8c48', '3e3c1a', 'c4c07c', .06, 0, .3, 0), 'drool': ('8a8864', '4a472a', 'c0bf98', .05, 0, .2, 0), 'gore': ('4c070b', '1a0304', '7a1a1a', .12, 0, .5, .2),
    'meat': ('6d2b2a', '1e0a0c', 'a86058', .22, 0, .6, .4), 'fat': ('b5a273', '54402a', 'd8cb9c', .28, 0, .5, .4), 'bone': ('b3a27a', '3a2917', 'dccfa6', .45, 0, .7, .5), 'thread': ('1f1715', '0a0706', '4a3a32', .7, 0, .3, .3), 'hair': ('1c1712', '0a0806', '3a3024', .25, 0, .3, .2), 'tag': ('b8901e', '4a3408', 'e0bc50', .45, 0, .5, .6),
    'hot': ('ff7a24', 'c8380e', 'ffd27a', .4, 2.9, .3, 0)})
def solid(f, m, tris, *a, **k): return H.solid(f, m, tris * (1 if m == 'eyew' else .58), *a, **k)
def tube(pts, rad, m, sides=6, *a, **k): return H.tube(pts, rad, m, sides if HI else max(3, (sides + 1) // 2), *a, **k)       # there are hundreds of teeth, nails and drips
def cell(P, f, s=0):
    """Distance to the nearest of a cloud of random points, and that point's own number 0..1: spots, drops, pores."""
    q = P * f; i = np.floor(q).astype(np.int64); best = np.full(len(P), 9, F); num = np.zeros(len(P), F)
    for d in np.stack(np.meshgrid(*[[-1, 0, 1]] * 3, indexing='ij'), -1).reshape(-1, 3):
        c = i + d; r = ln(c + np.stack([hsh(c, s), hsh(c, s + 7), hsh(c, s + 13)], -1) - q); k = r < best; best[k] = r[k]; num[k] = hsh(c, s + 21)[k]
    return best, num

# ---- skin, blood, filth
def smear(P, seed, cover, runs=.3):
    """Where blood has run and splashed, 0..1; cover is a number or a field."""
    q = np.stack([P[:, 0], P[:, 1], P[:, 2] * runs], 1); k = ss(1 - cover, 1.08 - cover, fbm(q, 13, seed) * .75 + fbm(P, 37, seed + 1) * .25)
    for f, r in ((22, .34), (48, .30)): d, n = cell(P, f, seed + int(f)); k = np.maximum(k, ss(r * n + .04, r * n - .04, d) * (n > .985 - .42 * cover))
    return k
def blood(C, M, P, k, seed=1):
    k = np.clip(k, 0, 1); t = fbm(P, 24, seed + 3); M = M.copy(); C = mix(C, mix(rgb('5a090d'), rgb('220405'), ss(.35, .65, t)[:, None]), (k * .94)[:, None]); M[:, 0] = mix(M[:, 0], .13 + .25 * t, k); M[:, 1] *= 1 - k * .9; return C, M
def dead(seed=2, raw=None, rot=None, wet=None, k=1):
    """Skin of somebody who should be buried: grey-yellow, green and purple blotches, blue veins, sores, cold sweat."""
    def hook(C, M, P, N):
        L = np.clip(C.mean(1, keepdims=True) / .56, .15, 1.35); M = M.copy(); f = lambda a: a[:, None]
        C = mix(C, rgb('76804a') * L, f(ss(.50, .74, fbm(P, 6.5, seed)) * .62 * k)); C = mix(C, rgb('77485c') * L, f(ss(.50, .72, fbm(P, 8, seed + 3)) * .66 * k)); C = mix(C, rgb('d2caa4') * L, f(ss(.46, .26, fbm(P, 11, seed + 6)) * .45))
        v = np.abs(fbm(P, 7.5, seed + 9) - .5); C = mix(C, rgb('3b4058') * np.minimum(L, 1), f(ss(.020, .004, v) * ss(.42, .58, fbm(P, 5, seed + 11)) * .62))
        d, n = cell(P, 30, seed); C = mix(C, rgb('53302a') * L, f(ss(.30 * n, .16 * n, d) * (n > .55) * .6)); d, n = cell(P, 75, seed + 2); C = mix(C, rgb('3f2a28') * L, f(ss(.42, .20, d) * (n > .45) * .35))
        if raw: C = mix(C, rgb('8a302c') * L, f(np.clip(raw(P) * (.6 + .8 * fbm(P, 20, seed + 5)), 0, 1) * .8))
        if rot: g = np.clip(rot(P) * (.55 + .9 * fbm(P, 18, seed + 4)), 0, 1); C = mix(C, rgb('3c4420') * L, f(g * .8)); M[:, 0] = mix(M[:, 0], .16, g)
        M[:, 0] = mix(M[:, 0], .17, ss(.48, .66, fbm(P, 10, seed + 8)) * .8)
        if wet: C, M = blood(C, M, P, wet(P), seed)
        return C, M
    return hook
def flab(f, a=.0045, s=1, fr=17):
    """Loose, lumpy skin with swollen veins and pores."""
    return lambda P: f(P) - (fbm(P, fr, s) - .5) * a - .0024 * ss(.030, .0, np.abs(fbm(P, 7.5, s + 60) - .5)) * ss(.42, .58, fbm(P, 5, s + 62)) + .0010 * ss(.35, .1, cell(P, 95, s)[0]) * HI
def folds(f, n, w, q, a): return lambda P: f(P) - a * np.sin((P @ A(*n) + .010 * fbm(P, 9, 3)) * w) * q(P)
def ring_(p, n, prof, m, hook, sides=8, line=0):
    """A small round thing standing on the skin: prof is (radius, height) from the rim to the tip."""
    s = unit(np.cross(n, A(.3, .9, .2))); w = np.cross(n, s); k = sides * 2 if HI else max(5, sides * 3 // 4); V, N, T = [], [], []; prof = np.array(prof, F); g = np.gradient(prof, axis=0)
    for i, (r, h) in enumerate(prof):
        for j in range(k): a = j / k * math.tau; e = s * math.cos(a) + w * math.sin(a); V.append(p + e * r + n * h); N.append(unit(e * g[i, 1] - n * g[i, 0]))
    for i in range(len(prof) - 1):
        for j in range(k): a, b = i * k + j, i * k + (j + 1) % k; T += [(a, b, a + k), (b, b + k, a + k)]
    al = np.repeat(np.linspace(0, 1, len(prof)), k).astype(F); return add(Piece(np.array(V, F), np.array(T), np.array(N, F), m, None, line), hook=lambda C, M, P, N: hook(al, C, M))
PUS = lambda al, C, M: (np.stack([np.interp(al, [0, .25, .5, .72, 1], c) for c in np.array([rgb(h) for h in ('7c6454', '5e2a26', '4e1c1c', '7c6c3a', 'a39c68')]).T], 1).astype(F), np.stack([np.interp(al, [0, .5, 1], [.40, .28, .16]), al * 0], 1).astype(F))
BLISTER = lambda al, C, M: (np.stack([np.interp(al, [0, .3, 1], c) for c in np.array([rgb(h) for h in ('7a5a56', '4a1a2a', '64163a')]).T], 1).astype(F), np.stack([np.interp(al, [0, 1], [.3, .06]), al * 0], 1).astype(F))
def boil(p, n, r, kind=PUS, h=1.0): ring_(p, n, [(r * a, r * b * h) for a, b in ((2.0, -.22), (1.45, .06), (1.05, .40), (.78, .70), (.45, .92), (.02, 1.0))], 'gum', kind)
def boils(src, count, lo, hi, mask, seed=1, bunch=3, dark=.25):
    """Clusters of sores on a sculpted piece, where mask is high."""
    g = np.random.default_rng(seed); V, T = src.V, src.T; tri = V[T]; ar = ln(np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0])) * mask(tri.mean(1)); got = []
    for i in g.choice(len(T), count * 4, p=ar / ar.sum()):
        c = tri[i].mean(0)
        if any(ln(c - q) < .055 for q in got): continue
        got.append(c)
        for j in range(1 + int(g.random() * bunch)):
            r = (lo + (hi - lo) * g.random() ** 2) * (1 if j == 0 else .55); q, n = stick(src.f, c + (g.normal(0, r * 1.7, 3) if j else 0)); boil(q, n, r, BLISTER if g.random() < dark else PUS, .7 + .5 * g.random())
        if len(got) >= count: break
def chainfield(pts, r):
    pts = [A(*p) for p in pts]; n = len(pts) - 1; rr = [r * (.35 + .65 * math.sin(math.pi * (i + .5) / (n + 1)) ** .5) for i in range(n + 1)]; return U(*[rc(pts[i], pts[i + 1], rr[i], rr[i + 1]) for i in range(n)], k=r * .4)
def staple(f, p, along, w=.030, m='steel', r=.0042):
    """A bent iron staple across a wound."""
    p, n = stick(f, p); s = unit(np.cross(n, unit(A(*along)))); a, na = stick(f, p - s * w); b, nb = stick(f, p + s * w); h = .013; tube([a - na * .008, a + n * h * .8, a + s * w * .25 + n * h, b - s * w * .25 + n * h, b + n * h * .8, b - nb * .008], [r] * 6, m, 5, line=0)
    for q, m_ in ((a, na), (b, nb)): ring_(q, m_, [(.0105, -.002), (.007, .003), (.002, .004)], 'gore', lambda al, C, M: (C, M), 6)
def nail(p, d, l, r=.0055, m='rust', head=2.0, bend=0):
    """A nail: p is where it goes in, d points to the head."""
    p, d = A(*p), unit(A(*d)); s = unit(np.cross(d, A(.2, .9, .3))); tube([p - d * .01, p + d * l * .5 + s * bend * .4, p + d * l + s * bend], [r, r, r], m, 5, line=.4); e = p + d * l + s * bend; ring_(e - d * .001, d, [(r * head * .9, -.002), (r * head, .001), (r * head, .005), (r * .3, .0075)], m, lambda al, C, M: (C, M), 7)
def string(p, l, r, m='drool', sway=(0, 0), n=6, bead=1.7):
    """Spit or slime that hangs, thins out and ends in a drop."""
    k = np.linspace(0, 1, n); pts = np.stack([p[0] + sway[0] * k ** 2, p[1] + sway[1] * k ** 2, p[2] - l * k], 1); rad = r * (.34 + .50 * (1 - k) ** 3) ; rad[-2:] = r * bead * .42, r * bead * .62; tube(pts, rad, m, 5, line=0)
def strand(f, pts, r, m='hair', lift=.002, seed=1):
    g = np.random.default_rng(seed); q = [stick(f, A(*p) + g.normal(0, .004, 3)) for p in pts]; tube([p + n * lift for p, n in q], [r * (1 - .7 * i / (len(q) - 1)) for i in range(len(q))], m, 4, line=0)
def stain(seed, cover, dirt=.35, runs=.3, hem=None):
    """Cloth, rubber and leather of a butcher: old brown grease under fresh blood."""
    def hook(C, M, P, N):
        g = fbm(P, 7, seed + 40); C = mix(C, C * rgb('9a8458') * 1.2, (ss(.42, .62, g) * dirt * 1.1)[:, None]); C = mix(C, rgb('2a1c10'), (ss(.55, .78, fbm(P, 15, seed + 41)) * dirt)[:, None]); C, M = blood(C, M, P, smear(P, seed + 5, (cover(P) if callable(cover) else cover) * .9 + .06, runs) * .55, seed + 1); C, M = blood(C, M, P, smear(P, seed, cover(P) if callable(cover) else cover, runs), seed)
        if hem: C = mix(C, rgb('1c1510'), np.clip(hem(P), 0, 1)[:, None] * .8)
        return C, M
    return hook

# ---- trunk. Origin: the spine at the hips
def torso_f():
    rib = ell((-.03, 0, .33), (.215, .272, .225)); hump = ell((-.135, .03, .50), (.200, .245, .190)); hump2 = ell((-.10, -.115, .575), (.125, .130, .105)); belly = ell((.090, 0, .125), (.255, .288, .235)); low = ell((.115, -.01, .000), (.225, .268, .150))
    side = U(ell((-.03, -.215, .055), (.150, .100, .120)), ell((-.03, .205, .075), (.150, .105, .115)), k=.02); dug = U(ell((.130, -.140, .305), (.092, .112, .112), rot=(.15, .12, 0)), ell((.130, .130, .325), (.092, .112, .100)), k=.02); sh = U(ell((-.010, -.300, .450), (.118, .098, .112)), ell((-.010, .300, .455), (.118, .098, .108)), k=0); trap = Mir(rc((-.03, .05, .575), (-.01, .23, .505), .100, .085)); neck = rc((.0, 0, .50), (.125, 0, .555), .165, .128)
    roll = Mir(U(rc((-.16, .05, .245), (-.03, .240, .215), .080, .064), rc((-.17, .05, .115), (-.05, .250, .080), .088, .072))); nr = U(rc((-.11, -.10, .635), (-.10, .10, .640), .060, .060), rc((-.13, -.12, .560), (-.12, .13, .565), .070, .070), k=.012)
    b = U(U(rib, hump, hump2, trap, sh, neck, k=.05), U(belly, low, k=.020), side, roll, nr, k=.020); b = U(b, dug, k=.016); spine = U(*[ell((-.335 + .16 * ((z - .47) / .2) ** 2, .025, z), (.030, .024, .021)) for z in (.36, .42, .48, .54, .60, .655)], k=.01); b = U(b, spine, k=.03)
    return folds(b, (.45, 0, 1), 88, lambda P: ss(.17, .23, np.abs(P[:, 1])) * ss(.31, .23, P[:, 2]) * ss(.02, .08, P[:, 2]), .0040)
GASH = [(.330, -.060, .245), (.300, -.165, .205), (.235, -.235, .150), (.150, -.275, .080), (.070, -.290, .020)]
def apron_mask(P):
    """How far inside the apron's edge a point is (negative: inside), torn on the near side."""
    y, z = P[:, 1], P[:, 2]; w = .150 + .125 * ss(.42, .12, z); t = .016 * (fbm(P, 16, 5) - .5) * 2 + .055 * ss(.09, .02, np.abs(z - .17)) * (y < 0); return np.maximum(np.maximum(np.abs(y) - w + t, z - .435 - .02 * np.cos(y * 22)), .03 - P[:, 0])
def torso():
    b0 = torso_f(); gash = chainfield([stick(b0, p)[0] for p in GASH], .024); b = flab(Cut(b0, gash, k=.020), .0075, 2)
    pit = lambda P: ss(.15, .02, ln((np.stack([P[:, 0], np.abs(P[:, 1]), P[:, 2]], 1) - A(.02, .30, .335)) * A(1, 1, .8))) + ss(-.12, -.30, P[:, 0]) * .45
    raw = lambda P: ss(.040, .006, gash(P)) + ss(.03, .0, np.abs(P[:, 2] - .245 + .2 * np.abs(P[:, 1]))) * ss(.0, .1, P[:, 0]) * .8
    wet = lambda P: np.maximum(ss(.008, -.004, gash(P)), smear(P, 4, .22 + .36 * ss(.16, .0, gash(P)) * (P[:, 2] < .20) + .20 * ss(.40, .55, P[:, 2]) * ss(.02, .15, P[:, 0]), .22))
    s = solid(b, 'skin', 7600, (-.40, -.46, -.18), (.40, .46, .76), .0070, hook=dead(2, raw, pit, wet)); s.f = b
    # the belly has burst and was closed with whatever lay about
    for i, t in enumerate(np.linspace(.4, 3.7, 7)): j = int(t); p = mix(A(*GASH[j]), A(*GASH[j + 1]), t - j); staple(b, p, A(*GASH[j + 1]) - A(*GASH[j]), .032 + .004 * (i % 2), 'rust' if i % 3 else 'steel', .0050)
    for p, l in ((GASH[2], .050), (GASH[3], .075), (GASH[1], .035)): q, n = stick(b, A(*p) + A(.0, 0, -.022)); string(q + n * .006, l, .0065, 'slime', (.0, -.004))
    # apron: stiff with grease, hung round his neck on a strap, torn open over the wound
    ap = And(Grow(b0, .017), apron_mask, k=.007); ap2 = lambda P: ap(P) - .0045 * np.sin(P[:, 1] * 60 + 6 * vn(P, 5, 2) + P[:, 2] * 9) * ss(.0, .05, P[:, 0]); solid(ap2, 'apron', 3300, (-.02, -.34, -.20), (.42, .34, .48), .0068, hide=[Grow(b0, .003)], hook=stain(11, lambda P: .30 + .26 * ss(.30, .02, P[:, 2]) + .20 * ss(-.02, -.2, P[:, 1]), .5))
    for sd in (-1, 1):
        st = And(band(b0, (.16, 0, .30), (.42, sd * .80, .30), .021, .020), lambda P, sd=sd: .36 - P[:, 2], lambda P, sd=sd: -.02 - sd * P[:, 1], k=.004); solid(st, 'leatherd', 620, (-.36, -.30, .33), (.40, .30, .76), .0070, hide=[Grow(b0, .003)], hook=stain(14, .25))
        p, n = on(Grow(b0, .018), (.7, sd * .118, .405), (-1, 0, 0)); solid(At(tor((0, 0, 0), .022, .0060), tuple(p + n * .006), (0, math.pi / 2 - .3, 0)), 'rust', 150, p - .05, p + .05, .0050)
    # a strap for the pack, sewn cuts, sores, back hair
    girth = band(b0, (-.05, 0, .300), (-.42, 0, 1), .026, .015); solid(And(girth, lambda P: P[:, 0] - .10 - .02 * np.abs(P[:, 1]), k=.004), 'leather', 800, (-.38, -.46, .10), (.16, .46, .50), .0072, hide=[Grow(b0, .003)], hook=stain(17, .3))
    from_ = lambda c, r: (lambda P: ss(r, r * .4, ln(P - A(*c))))
    boils(s, 10, .008, .016, lambda P: ss(-.05, -.18, P[:, 0]) * ss(.38, .50, P[:, 2]) + .7 * from_((.0, -.2, .60), .14)(P), 5); boils(s, 7, .008, .016, lambda P: from_((.02, -.28, .16), .16)(P) * (gash(P) > .05), 6); boils(s, 5, .007, .013, from_((.12, -.20, .37), .12), 8); boils(s, 4, .008, .015, from_((.0, .28, .2), .2), 9)
    fur(s, 60, .070, .0042, lambda p, n: (0, 0, -1), lambda c: ss(.12, .03, ln((np.stack([c[:, 0], np.abs(c[:, 1]), c[:, 2]], 1) - A(.02, .31, .33)))) + .10 * ss(-.05, -.2, c[:, 0]), tip='241a14', root='0c0806', lift=.4, seed=8)
    return close('GTorso')
def pack():
    """A rack of rusty iron on his back: a slab of ribs gone green, his cleaver, his bone saw and the hooks. Origin: where it leans on the back."""
    iron = []
    for y in (-.150, .150): p = [(-.150, y, -.20), (-.165, y, .05), (-.150, y * 1.02, .30), (-.150, y * 1.05, .46), (-.195, y * 1.07, .535), (-.265, y * 1.08, .530), (-.300, y * 1.08, .465), (-.290, y * 1.08, .435)]; tube(p, [.0165, .0165, .0165, .016, .015, .013, .009, .002], 'rust', 7, up=(0, 1, 0))
    for z in (-.15, .30): iron.append(rc((-.158, -.165, z), (-.158, .165, z), .0135, .0135))
    solid(U(*iron), 'rust', 420, (-.20, -.20, -.18), (-.12, .20, .34), .0060); [solid(cy((-.156, y, z), .024, .020, .005, X90), 'pipe', 90, A(-.156, y, z) - .04, A(-.156, y, z) + .04, .006) for y in (-.151, .151) for z in (-.15, .30)]
    # the slab: meat, a cap of yellow fat, and ribs sticking out of the near edge
    m0 = bx((-.225, .015, .075), (.050, .125, .175), .045, (.0, .06, .10)); m1 = lambda P: m0(P) - .015 * (fbm(P, 9, 4) - .5) * 2 - .006 * np.sin(P[:, 2] * 105) * ss(-.02, -.1, P[:, 1]); fat = lambda P: ss(-.245, -.268, P[:, 0] + .02 * (fbm(P, 12, 2) - .5) * 2)
    solid(m1, 'meat', 1300, (-.32, -.17, -.16), (-.13, .19, .30), .0070, hook=lambda C, M, P, N: (mix(mix(C, rgb('b7a876') * np.clip(C.mean(1, keepdims=True) / .2, .5, 1.1), fat(P)[:, None]), rgb('4d5a2c'), (ss(.50, .72, fbm(P, 8, 6)) * .75)[:, None]), np.stack([mix(M[:, 0], .10, ss(.4, .6, fbm(P, 9, 1))), M[:, 1]], 1)))
    for i in range(6): z = -.055 + i * .052; k = 1 - .10 * abs(i - 2.5); tube([(-.235, -.02, z), (-.238, -.13, z + .004), (-.215, -.185 * k, z + .010), (-.175, -.212 * k, z + .020)], [.0135, .0130, .0120, .0125], 'bone', 6, .8, line=.6, hook=lambda C, M, P, N: blood(C, M, P, smear(P, 9, .35) + ss(-.15, -.10, P[:, 1]), 2))
    tube([(-.225, .0, .30), (-.225, .0, .235), (-.205, .0, .205), (-.175, .0, .215), (-.170, .0, .235)], [.011, .011, .010, .007, .002], 'pipe', 6, up=(0, 1, 0))
    # the big cleaver, stuck behind the rack, blade up
    cl = lambda f: At(f, (-.185, .060, .43), (.42, 0, 0)); blade = Cut(And(bx((0, 0, .115), (.012, .100, .135), .010), lambda P: np.abs(P[:, 0]) - .004 - .10 * np.clip(.100 - P[:, 1], 0, .08), k=.002), cy((0, -.065, .215), .016, .05, .003, Y90), ell((0, .102, .10), (.03, .014, .010)), ell((0, .100, .17), (.03, .010, .008)))
    solid(cl(blade), 'steel', 700, (-.23, -.20, .24), (-.14, .22, .72), .0056, hook=lambda C, M, P, N: blood(*[mix(C, rgb('7a4420'), (ss(.45, .70, fbm(P, 14, 3)) * .7)[:, None]), M], P, smear(P, 21, .40, .5), 3)); solid(cl(cy((0, -.03, -.11), .020, .10, .006, sq=(1, 1.3))), 'wood', 200, (-.24, -.10, .15), (-.13, .20, .46), .0062)
    # bone saw across the near side
    sw = lambda f: At(f, (-.160, -.185, .11), (0, .30, 0)); teeth = lambda P: P[:, 0] + .026 + .008 * np.abs(((P[:, 2] * 55) % 1) - .5) * 2; solid(sw(And(bx((.0, 0, .0), (.030, .0045, .165), .002), lambda P: -teeth(P))), 'steel', 360, (-.26, -.20, -.10), (-.05, -.17, .32), .0046, hook=lambda C, M, P, N: blood(mix(C, rgb('7a4420'), (ss(.42, .66, fbm(P, 16, 8)) * .7)[:, None]), M, P, smear(P, 23, .34), 4)); solid(sw(Cut(bx((.004, 0, .205), (.036, .014, .050), .012), bx((.004, 0, .205), (.018, .03, .028), .008))), 'wood', 200, (-.18, -.21, .22), (-.02, -.16, .42), .0060)
    roll = cy((-.150, 0, -.235), .062, .205, .012, X90); solid(lambda P: roll(P) - .006 * np.sin(np.arctan2(P[:, 2] + .235, P[:, 0] + .150) * 6 + ln(P[:, [0, 2]] - A(-.150, -.235)) * 160), 'cloth', 620, (-.24, -.24, -.33), (-.06, .24, -.14), .0078, team=True, hook=lambda C, M, P, N: blood(C, M, P, smear(P, 31, .25), 5))
    for y in (-.12, .12): solid(cy((-.150, y, -.235), .071, .013, .005, X90), 'leatherd', 130, (-.25, y - .03, -.33), (-.05, y + .03, -.14), .008)
    return close('GPack')
def pelvis():
    b = U(ell((.02, 0, -.01), (.215, .262, .130)), Mir(ell((-.01, .125, -.085), (.165, .135, .130))), ell((-.10, 0, -.06), (.130, .20, .12)), k=.05)
    tr = lambda P: b(P) - .010 - .0065 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 11 + 5 * vn(P, 7, 6)) * ss(.03, -.07, P[:, 2]); solid(And(tr, lambda P: P[:, 2] - .06), 'cloth', 1500, (-.27, -.32, -.26), (.28, .32, .10), .0075, team=True, hook=grime(3))
    # the sash in the team colour, wound twice and knotted on the near side
    sash = lambda P: And(Grow(b, .036), lambda P: np.abs(P[:, 2] - .022 + .14 * P[:, 0]) - .046, k=.014)(P) - .0055 * np.sin((P[:, 2] + .14 * P[:, 0] + .05 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 2)) * 150 + 3 * vn(P, 8, 4)); solid(sash, 'cloth', 1000, (-.31, -.34, -.08), (.32, .34, .14), .0076, team=True, hide=[Grow(b, .012)], hook=grime(5, .30))
    p, n = on(sash, (.10, -.6, .010), (0, 1, 0)); solid(lambda P: ell(tuple(p + n * .012), (.044, .036, .040))(P) - .006 * np.sin(P[:, 0] * 120 + P[:, 2] * 70), 'cloth', 240, p - .10, p + .10, .0072, team=True, hook=grime(6, .3))
    # knives and a pouch full of nails
    for (x, l, lean) in ((-.085, .150, .15), (-.145, .120, .05)):
        q, m = on(sash, (x, -.6, .02), (0, 1, 0)); q = q + m * .010; t = A(lean, -.05, -1); t = unit(t); sheath = rc(q, q + t * l, .020, .009); solid(And(sheath, lambda P: np.abs((P - q) @ m) - .010, k=.004), 'leatherd', 150, q - .20, q + .10, .0066); solid(rc(q - t * .02, q - t * .085, .012, .015), 'wood', 90, q - .02, q + .14, .0062); solid(rc(q - t * .012, q - t * .022, .018, .018), 'pipe', 50, q - .05, q + .07, .0062)
    return close('GPelvis')
def grime(seed, cover=.16):
    """Dirt and blood on cloth that still has to show the team colour: only darkens."""
    def hook(C, M, P, N): C = mix(C, C * .42, (ss(.50, .74, fbm(P, 8, seed)) * .75)[:, None]); k = smear(P, seed + 3, cover, .35); C = C * (1 - .80 * k[:, None]); M = M.copy(); M[:, 0] = mix(M[:, 0], .25, k); return C, M
    return hook

# ---- head: origin where it sits on the neck, about .29 tall
def lip(P): x, y = P[:, 0], P[:, 1]; return mix(.045, .040 - 1.25 * y * y + .10 * y, ss(-.02, .09, x))                       # where the jaws meet; the near corner hangs
def torn(P): return ss(-.055, -.085, P[:, 1]) * ss(.165, .125, P[:, 0]) * ss(-.020, .020, P[:, 0])                           # the near cheek is gone
CAV = ell((.066, 0, .034), (.122, .100, .064)); EYE = A(.137, -.057, .152); ARCH = lambda a, r=1: A(.060 + .116 * r * math.cos(a), .096 * r * math.sin(a), 0) if abs(a) < math.pi / 2 else A(.060 - (abs(a) - math.pi / 2) * .115, math.copysign(.096 * r, a), 0)
def skull_f():
    cr = U(ell((-.010, 0, .142), (.140, .128, .118)), ell((-.060, .018, .175), (.100, .104, .086)), k=.03); face = U(ell((.066, 0, .092), (.112, .110, .084)), ell((.092, 0, .058), (.092, .106, .052)), k=.02); cheek = U(ell((.110, -.086, .110), (.046, .032, .024), rot=(0, -.25, 0)), ell((.105, .086, .084), (.060, .050, .056)), k=0); brow = U(rc((.146, -.012, .172), (.098, -.098, .186), .028, .024), rc((.146, .014, .174), (.100, .100, .166), .029, .030), k=.02)
    ridge = rc((.146, 0, .166), (.166, .004, .144), .017, .009); cyst = ell((.133, .064, .150), (.046, .044, .040)); lump = U(ell((-.005, .085, .235), (.050, .048, .044)), ell((-.075, -.070, .215), (.036, .034, .030)), k=.01); f = U(U(cr, face, k=.05), cheek, brow, ridge, k=.020); f = U(f, cyst, lump, k=.016)
    sock = ell(tuple(EYE + A(.012, 0, -.001)), (.043, .035, .031), rot=(.10, .1, -.25)); nose = U(ell((.176, -.021, .110), (.046, .0175, .030), rot=(.38, .30, 0)), ell((.178, .018, .108), (.044, .0130, .026), rot=(-.32, .30, 0)), k=.004); hollow = ell((.095, -.128, .072), (.055, .026, .026)); slit = ell((.176, .068, .146), (.030, .027, .0042), rot=(.25, 0, .3)); f = Cut(f, sock, nose, slit, k=.009); temple = ell((.060, -.150, .165), (.055, .040, .040)); f = Cut(f, temple, hollow, k=.03)
    fw = lambda P: f(P) - .0040 * np.sin((P[:, 2] - .7 * P[:, 0] + .25 * np.abs(P[:, 1])) * 165 + 3 * vn(P, 9, 2)) * ss(.198, .212, P[:, 2]) * ss(.250, .230, P[:, 2]) * ss(.05, .10, P[:, 0]) - .0032 * np.sin(np.arctan2(P[:, 2] - .15, P[:, 0] - .14) * 9 + 2 * vn(P, 14, 5)) * ss(.070, .045, ln((P - EYE)[:, [0, 2]])) * ss(.022, .036, ln((P - EYE)[:, [0, 2]])) * (P[:, 1] < -.03)
    return flab(fw, .0060, 7, 24), sock, nose, slit
def teeth(up, off, n, spans, seed, miss=()):
    """Crooked human teeth, brown at the root, black where they rot."""
    g = np.random.default_rng(seed)
    for i, a in enumerate(np.linspace(-spans, spans, n)):
        if i in miss: continue
        a += g.normal(0, .025); c = ARCH(a, 1.0 + g.normal(0, .025)); z = float(lip(c[None])[0]); o = unit(A(math.cos(a), math.sin(a) * 1.2, 0)); s = np.cross(o, A(0, 0, 1)); l = (.041 + .012 * g.random()) * (1 if abs(a) < 1 else .72); w = (.0104 + .0022 * g.random()) * (1 if abs(a) < .9 else 1.12); lean = s * g.normal(0, .006) + o * g.normal(.003, .003); e = 1 if up else -1; r = z + e * .036; broke = g.random() < .22; l *= .62 if broke else 1; tip = r - e * l
        p = [c + A(0, 0, r + e * .008) - off, c + lean * .35 + A(0, 0, mix(r, tip, .35)) - off, c + lean * .8 + A(0, 0, mix(r, tip, .78)) - off, c + lean + A(0, 0, tip) - off]; bad = g.random()
        def hook(C, M, P, N, r=r, tip=tip, bad=bad, s=i): t = np.clip((P[:, 2] + off[2] - r) / (tip - r), 0, 1); C = mix(rgb('3a1f10'), C * (1 - .45 * bad), ss(.0, .45, t + .4 * (fbm(P, 60, s) - .5))[:, None]); C = mix(C, rgb('160c08'), (ss(.60, .74, fbm(P, 48, s + 4) + .20 * bad) * .9)[:, None]); return blood(C, M, P, ss(.22, .05, t) * .5 + smear(P, s + 60, .18), 2)
        tube(p, [w * .72, w, w * .98, w * (.62 if not broke else .8)], 'ivory', 6, .66, up=tuple(o), line=.4, hook=hook)
def gumline(up, off):
    e = 1 if up else -1
    def f(P):
        Q = P + off; r = (np.sqrt((np.maximum(Q[:, 0] - .060, 0) / .116) ** 2 + (Q[:, 1] / .096) ** 2) - 1) * .104; z = (Q[:, 2] - lip(Q)) * e - .046; a = np.arctan2(Q[:, 1] / .096, (Q[:, 0] - .060) / .116); return np.maximum(np.sqrt(r * r + (z * .62) ** 2) - .0090 - .0034 * np.cos(a * 17), -Q[:, 0] - .010) * .8
    solid(f, 'gum', 620, A(-.02, -.12, -.10) - off, A(.20, .12, .13) - off, .0046, line=0, hook=lambda C, M, P, N: (mix(C * .80, rgb('1c0f12'), (ss(.42, .66, fbm(P, 30, 3)) * .8)[:, None]), M))
def maw(P, seed, reach):
    """Blood and spit round the mouth."""
    d = np.abs(P[:, 2] - lip(P)); run = vn(np.stack([P[:, 1], P[:, 0] * .6, P[:, 2] * .10], 1), 58, seed); return ss(reach, reach * .15, d - reach * .8 * (run - .5)) * ss(.0, .08, P[:, 0]) * ss(.34, .52, fbm(P, 16, seed))
def head():
    f, sock, nose, slit = skull_f(); zero = A(0, 0, 0); edge = lambda P: lip(P) + .013 + .006 * ss(.09, .0, np.abs(P[:, 1])) + .030 * torn(P) + .012 * (fbm(P, 34, 2) - .5) * 2; g = Cut(And(f, lambda P: edge(P) - P[:, 2], k=.008), CAV, k=.005)
    raw = lambda P: ss(.034, .004, P[:, 2] - edge(P)) * ss(.0, .08, P[:, 0]) + ss(.016, .0, nose(P)) + ss(.030, .004, sock(P)) * 1.2 + ss(.014, .0, slit(P)) + .8 * ss(.05, .02, ln(P - A(-.02, -.05, .27)))
    wet = lambda P: np.clip(np.maximum(np.maximum(maw(P, 3, .040), ss(.0, -.006, nose(P))), np.maximum(ss(.004, -.003, CAV(P) - .003), ss(.004, -.008, sock(P)) * .75)) + smear(P, 71, .20 + .22 * ss(.18, .26, P[:, 2]), .25), 0, 1)
    h = solid(g, 'skin', 6400, (-.19, -.20, -.03), (.25, .20, .32), .0046, hook=dead(4, raw, lambda P: ss(-.02, -.12, P[:, 0]) * .5 + 1.3 * ss(.066, .044, ln(P - EYE)), wet)); h.f = g; solid(ell((.030, .0, .034), (.100, .074, .050)), 'gore', 260, (-.09, -.10, -.03), (.15, .10, .10), .0075, line=0, hook=lambda C, M, P, N: (C * .45, M)); gumline(True, zero); teeth(True, zero, 21, 2.05, 12, (7, 14))
    # the open eye: no lids left, dry, bloodshot, a small dead pupil
    r = .0262; look = unit(A(1, -.75, -.06)); 
    def eye(C, M, P, N): q = unit(P - EYE); a = np.arccos(np.clip(q @ look, -1, 1)); s = unit(np.cross(look, A(0, 0, 1))); w = np.arctan2(q @ np.cross(s, look), q @ s); v = ss(.60, .80, vn(np.stack([np.cos(w) * 2.2, np.sin(w) * 2.2, a * .9], 1), 5, 3) + .16 * a); C = mix(rgb('ece6c8'), rgb('8a1c18'), np.clip(v * .9 * ss(.62, .95, a) + ss(1.0, 1.5, a), 0, 1)[:, None]); C = mix(C, rgb('5d6a52'), ss(.54, .47, a)[:, None]); C = mix(C, rgb('3a3a30'), (ss(.05, .0, np.abs(a - .50)))[:, None]); return mix(C, rgb('0a0605'), ss(.27, .22, a)[:, None]), np.stack([np.full(len(P), .05, F), np.zeros(len(P), F)], 1)
    solid(ell(tuple(EYE), (r, r, r)), 'eyew', 700, EYE - .035, EYE + .035, .0030, line=0, hook=eye); rim = U(rc(EYE + A(.013, -.020, .014), EYE + A(.018, .014, .017), .0036, .0034), rc(EYE + A(.013, -.022, -.012), EYE + A(.019, .013, -.017), .0040, .0038), k=.003); solid(lambda P: rim(P) - .0012 * np.sin(P[:, 1] * 420), 'gum', 200, EYE - .05, EYE + .05, .0042, line=0)
    q, n = stick(g, (.182, .062, .143)); string(q + n * .001, .055, .0048, 'slime', (.004, .0), 7, 1.2); q, n = stick(g, (.170, .085, .142)); string(q + n * .001, .034, .0040, 'slime', (.0, .003), 6, 1.2); q, n = stick(g, EYE + A(.03, .0, -.030)); string(q + n * .002, .034, .0050, 'gore', (.004, -.002), 5, 1.2)
    # near ear chewed off at the top with a cattle tag through it; the other one is a hole
    ear0 = At(Cut(ell((0, 0, 0), (.040, .015, .048)), ell((.006, -.013, .004), (.026, .012, .032)), ell((.028, 0, .044), (.024, .03, .018)), ell((-.030, 0, .026), (.014, .03, .010)), k=.005), (-.012, -.138, .140), (0, -.20, .60)); solid(flab(ear0, .004, 3, 40), 'skin', 420, (-.08, -.20, .07), (.06, -.09, .21), .0044, hook=dead(7, lambda P: ss(.170, .185, P[:, 2]) * 1.2))
    solid(At(Cut(bx((0, 0, 0), (.022, .0035, .026), .006), cy((0, 0, .017), .005, .02, .001, X90)), (-.018, -.170, .088), (.22, .12, .5)), 'tag', 130, (-.06, -.20, .04), (.03, -.14, .13), .0044, hook=stain(3, .28)); ring_(A(-.014, -.166, .110), unit(A(-.4, -1, 0)), [(.009, 0), (.009, .004), (.002, .007)], 'rust', lambda al, C, M: (C, M))
    # nails hammered into the skull, one still weeping, and a few greasy hairs
    for p, d, l, b_ in (((.045, -.060, .27), (.45, -.75, 1), .040, .004), ((-.010, -.085, .24), (-.05, -1.2, .9), .030, 0), ((-.045, -.030, .28), (-.6, -.3, 1), .052, .006), ((-.020, .045, .28), (-.2, .45, 1), .036, .004), ((-.100, -.070, .20), (-1, -.7, .6), .034, .004)):
        q, n = stick(g, p); nail(q, d, l, .0046, 'rust', 2.1, b_); ring_(q, n, [(.017, -.003), (.012, .003), (.006, .005)], 'gum', lambda al, C, M: (mix(rgb('7a4a44'), rgb('3a080c'), al[:, None]), np.stack([al * 0 + .15, al * 0], 1).astype(F))); string(q + n * .002 + A(*d) * A(1, 1, 0) * .012, .030, .0045, 'gore', (d[0] * .02, d[1] * .02), 5, 1)
    r_ = np.random.default_rng(4)
    for i in range(13): y = -.10 + .20 * r_.random(); strand(g, [(.03 - .05 * r_.random(), y * .7, .27), (-.05, y, .27), (-.105, y * 1.15, .22), (-.135, y * 1.25, .15), (-.145, y * 1.3, .08)], .0042, 'hair', .003, i)
    for x, l in ((.135, .030), (.105, .042), (.070, .026), (.035, .034)): q, n = stick(g, (x, -.100, .098)); string(q - n * .004, l, .0062, 'gore', (.0, .004), 6, 1.2)      # what is left of the cheek
    boils(h, 7, .006, .0125, lambda P: ss(.05, .02, ln(P - A(.13, .09, .10))) + ss(.06, .03, ln(P - A(.075, -.10, .205))) + .5 * ss(.05, .02, ln(P - A(.13, -.01, .225))), 3); boils(h, 5, .006, .013, lambda P: ss(.0, -.08, P[:, 0]), 14); scar_(g, [(.130, .020, .232), (.095, .055, .252), (.045, .085, .262)], 5); return close('GHead')
def scar_(f, pts, n, w=.024):
    """A cut sewn up with twine."""
    crack(f, pts, .010, 3, 0, lift=.001, rough=.004); q = CURP[-1]; q.m = 'gum'; q.hook = lambda C, M, P, N: (mix(rgb('6a2a2c'), rgb('2a060a'), np.tile(A(0, .4, 1, .4, 0), len(P) // 5)[:, None]), np.stack([np.full(len(P), .15, F), np.zeros(len(P), F)], 1)); c = q.V.reshape(-1, 5, 3)
    for i in range(n): k = int((i + .5) / n * (len(c) - 1)); s = unit(c[k, 4] - c[k, 0]); a, na = stick(f, c[k, 2] - s * w * .8); b, nb = stick(f, c[k, 2] + s * w * .8 + A(.004, 0, .003)); m = (na + nb) * .5; tube([a - na * .004, mix(a, b, .3) + m * .008, mix(a, b, .7) + m * .008, b - nb * .004], [.0036] * 4, 'thread', 4, line=0)
def jaw():
    """Origin at the hinge, (-.01, 0, .045) in the head."""
    d = A(-.01, 0, .045); jf = U(ell((.082, 0, -.018), (.122, .124, .066)), ell((.145, .0, -.034), (.056, .066, .044)), Mir(rc((-.03, .104, .03), (.07, .108, -.010), .034, .034)), k=.03); wattle = U(ell((.045, -.01, -.070), (.125, .128, .058)), ell((.030, .0, -.115), (.115, .130, .055)), ell((.095, -.045, -.082), (.050, .046, .044)), k=.012); jf = U(jf, wattle, k=.014); jf = folds(jf, (.2, 0, 1), 140, lambda P: ss(-.05, -.08, P[:, 2]), .0030)
    edge = lambda P: lip(P) - .014 - .016 * ss(.09, .0, np.abs(P[:, 1])) - .020 * torn(P) - .042 * ss(.040, -.030, P[:, 0]) + .010 * (fbm(P, 34, 8) - .5) * 2; g0 = Cut(And(flab(jf, .0060, 12, 24), lambda P: P[:, 2] - edge(P), k=.008), CAV, k=.005); w = lambda f: (lambda P: f(P + d)); g = w(g0)
    raw = lambda P: ss(.032, .004, edge(P + d) - P[:, 2] - d[2]) * ss(.0, .08, P[:, 0]); wet = lambda P: np.clip(np.maximum(maw(P + d, 8, .105), ss(.004, -.003, CAV(P + d) - .003)) + smear(P, 74, .22, .2), 0, 1)
    s = solid(g, 'skin', 3600, (-.16, -.20, -.24), (.24, .20, .09), .0050, hook=dead(6, raw, lambda P: ss(-.09, -.15, P[:, 2]) * .6, wet)); s.f = g; gumline(False, d); teeth(False, d, 20, 2.0, 5, (6, 12))
    # a swollen tongue that no longer fits
    tg = [A(*p) - d for p in ((.05, .0, .010), (.11, -.012, .030), (.165, -.030, .036), (.198, -.044, .020), (.212, -.052, -.014), (.212, -.056, -.050), (.206, -.056, -.074))]; tube(tg, [.030, .034, .034, .031, .029, .024, .010], 'gum', 8, .48, up=(1, 0, .4), line=.4, hook=lambda C, M, P, N: (mix(mix(rgb('6d3a48'), rgb('8a7a62'), ss(.45, .65, fbm(P, 26, 3))[:, None]), rgb('2c1420'), (ss(.55, .75, fbm(P, 14, 5)) * .7)[:, None]), np.stack([np.full(len(P), .08, F), np.zeros(len(P), F)], 1)))
    for p, l, r, m in (((.207, -.058, -.078), .085, .0062, 'drool'), ((.196, .030, .004), .070, .0052, 'drool'), ((.150, -.094, -.006), .060, .0050, 'gore'), ((.110, -.110, -.012), .046, .0044, 'drool'), ((.182, .056, -.004), .040, .0046, 'gore')):
        q = A(*p) - d
        if l != .085: q, n = stick(g, q); q = q - n * .0025 + A(0, 0, .004)
        string(q, l, r, m, (.004, 0), 7, 1.3)
    boils(s, 8, .007, .015, lambda P: ss(-.05, -.10, P[:, 2]) * (P[:, 1] < .05), 21); fur(s, 26, .030, .0030, lambda p, n: (.3, 0, -1), lambda c: ss(-.03, -.06, c[:, 2]) * ss(.05, .12, c[:, 0]), tip='2a2018', root='0c0806', lift=.6, seed=5); return close('GJaw')

# ---- arms
def arm():
    b = U(ell((0, .0, -.010), (.126, .114, .128)), ell((.030, .0, -.150), (.090, .088, .098)), ell((-.050, .008, -.185), (.084, .084, .118)), rc((0, 0, -.08), (0, 0, -.29), .084, .080), k=.022); cut = chainfield([(.075, -.105, .040), (.098, -.085, -.030), (.100, -.070, -.100)], .015); f = flab(Cut(folds(b, (0, .2, 1), 100, lambda P: ss(-.20, -.28, P[:, 2]), .0028), cut, k=.014), .0070, 21)
    s = solid(f, 'skin', 2300, (-.17, -.16, -.42), (.17, .16, .16), .0068, hook=dead(5, lambda P: ss(.030, .004, cut(P)), lambda P: ss(.10, .02, ln((P - A(.0, .105, -.085)) * A(1, 1, .8))) * .9, lambda P: np.maximum(ss(.004, -.004, cut(P)), smear(P, 33, .22 + .25 * ss(-.05, -.25, P[:, 2]), .25)))); s.f = f
    for z, a in ((.010, (0, 0, 1)), (-.030, (0, .1, 1)), (-.070, (0, 0, 1))): staple(f, (.095, -.085, z), a, .024, 'rust', .0042)
    boils(s, 7, .007, .013, lambda P: ss(.03, -.06, P[:, 1]) * ss(.06, -.0, P[:, 0]), 31); return close('GArm')
def fore_f(): return U(ell((.0, 0, -.080), (.106, .100, .125)), rc((0, 0, 0), (0, 0, -.27), .084, .064), ell((-.02, 0, -.01), (.072, .072, .077)), k=.03)
def fore():
    """Near: rags wound round sores, soaked through."""
    b = flab(fore_f(), .0060, 41); s = solid(b, 'skin', 1100, (-.15, -.14, -.33), (.15, .14, .12), .0070, hook=dead(8, None, None, lambda P: smear(P, 36, .28, .25))); s.f = b; boils(s, 4, .007, .014, lambda P: ss(-.08, -.03, P[:, 2]) * ss(.04, -.04, P[:, 1]), 33)
    w = lambda P: P[:, 2] + .16 * P[:, 0] + .03 * np.sin(np.arctan2(P[:, 1], P[:, 0])); wr = lambda P: And(Grow(b, .013), lambda P: np.abs(w(P) + .175) - .078 - .010 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 3), k=.006)(P) - .0050 * np.sin(w(P) * 205); solid(wr, 'gauze', 1300, (-.16, -.15, -.32), (.16, .15, -.04), .0064, hide=[Grow(b, .001)], hook=stain(44, .42, .6)); sh = lambda u, v: np.stack([-.085 - .02 * v + .012 * np.sin(v * 7), -.055 + .036 * (u - .5) - .02 * v, -.195 - .115 * v], 1); sheet(sh, 4, 6, 'gauze', .008, hook=stain(45, .45, .6)); return close('GFore')
def fore2():
    """Far: the sleeve of a chain mail butcher's glove, buckled above the wrist."""
    b = flab(fore_f(), .0060, 43); s = solid(b, 'skin', 900, (-.15, -.14, -.20), (.15, .14, .12), .0072, hook=dead(9, None, None, lambda P: smear(P, 37, .25))); m = mail(And(U(Grow(b, .012), cy((0, 0, -.245), .080, .05, .02), k=.03), lambda P: P[:, 2] + .115 + .008 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 6), k=.006)); solid(m, 'pipe', 1300, (-.16, -.15, -.34), (.16, .15, -.08), .0064, hide=[b], hook=mailpaint(3)); st = band(U(Grow(b, .012), cy((0, 0, -.245), .080, .05, .02), k=.03), (0, 0, -.165), (.12, 0, 1), .022, .013); solid(st, 'leatherd', 420, (-.17, -.16, -.24), (.17, .16, -.09), .0068, hide=[Grow(b, .012)], hook=stain(46, .3)); p, n = on(st, (.02, -.5, -.165), (0, 1, 0)); solid(Cut(bx(p + n * .004, (.030, .008, .026), .006), bx(p + n * .004, (.017, .03, .014), .004)), 'pipe', 130, p - .06, p + .06, .0055); return close('GFore2')
def mail(f):
    q = lambda P: np.arctan2(P[:, 1], P[:, 0]) * 13; return lambda P: f(P) - .0030 * np.abs(np.sin(P[:, 2] * 235 + (np.floor(q(P)) % 2) * 1.57)) * np.abs(np.sin(q(P) * math.pi))
def mailpaint(seed): return lambda C, M, P, N: blood(mix(C * 1.25, rgb('5a3018'), (ss(.52, .74, fbm(P, 12, seed)) * .7)[:, None]), M, P, smear(P, seed + 50, .38, .5), seed)
def fist(fat):
    """Fingers curled round a bar that stands along Z at (.075, 0, 0)."""
    palm = U(ell((.052, -.006, .002), (.088, .058, .088)), rc((-.05, 0, 0), (.03, 0, 0), .072, .068), k=.03); f = [palm]; nails = []
    for i in range(4):
        z = .072 - i * .047; r = (.0270, .0295, .0285, .0245)[i] * fat; p = [A(.105, -.046, z), A(.166, -.030, z * 1.04), A(.178, .022, z * 1.03), A(.130, .046, z)]; f.append(U(rc(p[0], p[1], r * 1.02, r * .96), rc(p[1], p[2], r * 1.05, r * .90), rc(p[2], p[3], r * .98, r * .82), k=.004)); nails.append((mix(p[2], p[3], .72), unit(A(.55, 1, 0)), r))
    th = [A(.03, .020, .078), A(.090, .056, .098), A(.146, .040, .096), A(.176, .005, .092)]; f.append(U(rc(th[0], th[1], .035, .031), rc(th[1], th[2], .032, .028), rc(th[2], th[3], .029, .023), k=.006)); nails.append((mix(th[2], th[3], .8), unit(A(.25, .2, 1)), .026)); return U(*f, k=.0075), nails
def hand():
    """Near: bare, swollen fingers with black nails, sticky with blood."""
    g0, nails = fist(1.04); g = flab(lambda P: g0(P) - .0018 * np.sin(P[:, 0] * 190 + 6 * vn(P, 11, 1)) * ss(.10, .14, P[:, 0]), .0045, 51, 30); s = solid(g, 'skin', 3000, (-.14, -.13, -.15), (.24, .13, .17), .0054, hook=dead(10, lambda P: ss(.135, .175, P[:, 0]) * .8, None, lambda P: smear(P, 38, .34 + .25 * ss(.10, .18, P[:, 0]), .7))); s.f = g
    for p, n, r in nails: q, m = on(g, p + n * .06, -n); solid(And(ell(tuple(q - m * .003), (r * .62, r * .62, r * .62)), lambda P, q=q, m=m: np.abs((P - q) @ m) - .0035, k=.002), 'ivory', 50, q - .03, q + .03, .0044, line=0, hook=lambda C, M, P, N: (mix(C * .5, rgb('120a08'), ss(.40, .60, fbm(P, 40, 2))[:, None]), M))
    boils(s, 4, .006, .011, lambda P: ss(.06, .0, P[:, 0]) * (P[:, 1] < 0), 35); w = lambda P: P[:, 0] + .1 * P[:, 2]; solid(lambda P: And(Grow(g, .008), lambda P: np.abs(w(P) + .055) - .034, k=.005)(P) - .0032 * np.sin(w(P) * 240), 'gauze', 420, (-.13, -.11, -.12), (.02, .11, .12), .0060, hide=[Grow(g, .001)], hook=stain(48, .45, .6)); return close('GHand')
def hand2():
    """Far: the mail glove."""
    g0, _ = fist(1.10); q = lambda P: P[:, 0] * 105 + P[:, 1] * 60; m = lambda P: g0(P) - .0026 * np.abs(np.sin(P[:, 2] * 190 + (np.floor(q(P)) % 2) * 1.57)) * np.abs(np.sin(q(P) * math.pi)); solid(m, 'pipe', 2600, (-.14, -.13, -.15), (.24, .13, .17), .0054, hook=mailpaint(6)); return close('GHand2')

# ---- legs: patched trousers in dark rubber wellingtons
def fold_(b, s, a=.0075): return lambda P: b(P) - .008 - a * np.sin(P[:, 2] * 52 + 3 * np.sin(np.arctan2(P[:, 1], P[:, 0])) + 5 * vn(P, 7, s)) - .003 * np.sin(P[:, 2] * 120 + 7 * vn(P, 9, s + 2))
def thigh():
    b = U(ell((.0, 0, -.045), (.158, .145, .150)), ell((.025, -.005, -.150), (.128, .122, .130)), rc((0, 0, -.08), (.01, 0, -.25), .125, .110), k=.04); f = fold_(b, 6); hole = ell((.115, -.075, -.150), (.050, .055, .045)); solid(Cut(f, lambda P: hole(P) + .012 * (fbm(P, 40, 2) - .5) * 2, k=.004), 'cloth', 1900, (-.20, -.19, -.38), (.20, .18, .14), .0074, team=True, hook=grime(11, .24)); k = flab(Grow(b, -.004), .006, 61); solid(And(k, lambda P: hole(P) - .02), 'skin', 260, (.04, -.16, -.24), (.18, .02, -.07), .0066, hook=dead(12, lambda P: P[:, 0] * 0 + .6, None, lambda P: smear(P, 39, .4)))
    c, n = stick(f, (.02, -.14, -.05)); u = unit(np.cross(n, A(0, 0, 1))); w = np.cross(u, n); pa = And(Grow(f, .008), lambda P: np.abs((P - c) @ u + .15 * ((P - c) @ w)) - .050, lambda P: np.abs((P - c) @ w) - .046, k=.006); solid(pa, 'leather', 220, c - .10, c + .10, .0066, hide=[f], hook=stain(51, .35))
    for i in range(12): k = i % 3 - 1; e = i // 3; o = (u * (k * .033) + w * .046 * (1 if e == 0 else -1)) if e < 2 else (w * (k * .030) + u * .050 * (1 if e == 2 else -1)); t = w if e < 2 else u; p, m = stick(Grow(f, .008), c + o); tube([p - t * .011, p + m * .005, p + t * .011], [.0030, .0038, .0030], 'thread', 4, line=0)
    return close('GThigh')
def shin():
    b = U(ell((.012, 0, -.010), (.114, .108, .100)), rc((0, 0, -.02), (.0, 0, -.10), .108, .104), k=.03); f = fold_(b, 9, .009); solid(And(f, lambda P: -.115 - P[:, 2]), 'cloth', 900, (-.17, -.16, -.16), (.17, .16, .12), .0074, team=True, hook=grime(13, .3))
    s = U(rc((0, 0, -.13), (0, 0, -.27), .099, .084), cy((0, 0, -.098), .112, .030, .010), k=.018); s = Cut(s, cy((0, 0, -.07), .096, .04, .004)); solid(lambda P: s(P) - .0055 * np.sin(P[:, 2] * 85 + 4 * vn(P, 8, 2) + P[:, 0] * 16) * ss(-.12, -.17, P[:, 2]), 'welly', 1100, (-.15, -.14, -.36), (.15, .14, -.04), .0068, hook=stain(53, lambda P: .34 + .18 * ss(-.15, -.25, P[:, 2]), .6)); return close('GShin')
def boot():
    """Origin at the ankle, sole at z -.10."""
    up = U(ell((-.010, 0, -.010), (.094, .086, .086)), ell((.082, 0, -.040), (.138, .092, .066)), k=.05); f = And(up, lambda P: -P[:, 2] - .076, k=.006); solid(lambda P: f(P) - .0050 * np.sin((P[:, 0] + .6 * P[:, 2]) * 92 + 3 * vn(P, 9, 4)) * ss(.13, .07, P[:, 0]) * ss(-.01, .04, P[:, 0]), 'welly', 1300, (-.14, -.13, -.11), (.26, .13, .11), .0062, hook=stain(55, lambda P: .40 + .22 * ss(-.02, -.07, P[:, 2]), .7, hem=lambda P: ss(-.045, -.075, P[:, 2]) * ss(.35, .6, fbm(P, 15, 2))))
    so = lambda P: np.maximum(np.abs(P[:, 2] + .084) - .017, U(cy((.105, 0, -.084), .100, .03, .004, sq=(1.18, 1)), cy((-.035, 0, -.084), .090, .03, .004), bx((.03, 0, -.084), (.07, .088, .03), .004), k=.03)(P) + .006 * (np.sin(P[:, 0] * 130) > .3) * (P[:, 2] < -.088)); solid(so, 'sole', 520, (-.15, -.13, -.13), (.26, .13, -.05), .0064); return close('GBoot')

# ---- what hangs and swings
def apron():
    """The skirt of the apron: hangs from the belly, soaked at the hem. Origin at its upper edge."""
    q = sheet(lambda u, v: np.stack([.030 - 1.1 * ((u - .5) * .44) ** 2 + .012 * np.sin(u * 21 + v * 2) * (.3 + v) - .012 * v, (u - .5) * (.47 - .06 * v), .030 - v * (.345 + .030 * np.sin(u * 13) + .022 * np.sin(u * 37 + 1))], 1), 22, 18, 'apron', .011); q.hook = stain(11, lambda P: .40 + .34 * ss(-.05, -.28, P[:, 2]), .55, .22); return close('GApron')
def hook_curve():
    t = np.linspace(0, 1, 60); s = np.where(t < .36, t / .36, 1); x = s * .30; z = np.zeros(60); a = np.clip((t - .36) / .64, 0, 1) * 3.75; R = .165; x = x + np.sin(a) * R * (1 - .10 * a / 3.75); z = -(1 - np.cos(a)) * R; return np.stack([x, z], 1).astype(F), t.astype(F)
def hook_f():
    C, t = hook_curve(); wd = np.interp(t, [0, .12, .36, .62, .85, 1], [.034, .036, .046, .066, .050, .004]).astype(F); th = np.interp(t, [0, .36, .62, .88, 1], [.028, .032, .040, .026, .004]).astype(F); mid = A(.30, -.165)
    def f(P):
        q = P[:, [0, 2]]; a, b = C[:-1], C[1:]; ba = b - a; h = np.clip(((q[:, None] - a) * ba).sum(-1) / (ba * ba).sum(-1), 0, 1); d = ln(q[:, None] - a - h[..., None] * ba); i = d.argmin(1); r = np.arange(len(q)); hh = h[r, i]; D = d[r, i]; w = wd[i] * (1 - hh) + wd[i + 1] * hh; k = th[i] * (1 - hh) + th[i + 1] * hh; tt = t[i] * (1 - hh) + t[i + 1] * hh
        inn = np.sign(ln(C[i] * (1 - hh[:, None]) + C[i + 1] * hh[:, None] - mid) - ln(q - mid)) * D * ss(.36, .46, tt); y = np.abs(P[:, 1]); edge = ss(-.2, 1.0, inn / np.maximum(w, .004)); kk = k * (1 - .90 * edge); a1, a2 = D - w, y - kk; return np.maximum(np.maximum(a1, a2), (a1 + a2 + .016 * (1 - edge)) * .7071) * .8
    return f, mid, C
def hook():
    f, mid, C = hook_f(); g = Disp(f, 26, .009, 4); inner = lambda P: ss(.150, .112, ln(P[:, [0, 2]] - mid)) * ss(.26, .32, P[:, 0])
    def coat(C_, M, P, N): C_ = mix(C_, rgb('6b3a1c'), (ss(.40, .66, fbm(P, 9, 3)) * ss(.60, .1, P[:, 0]) * .8)[:, None]); C_ = mix(C_, rgb('b8b4a8'), (inner(P) * .6)[:, None]); return blood(C_, M, P, np.maximum(ss(.20, .05, ln(P[:, [0, 2]] - C[-1])) * ss(.30, .5, fbm(P, 20, 8)), smear(P, 66, .30 + .25 * ss(-.1, -.3, P[:, 2]), .4)), 6)
    solid(g, 'steel', 2800, (-.08, -.08, -.42), (.54, .08, .10), .0058, hook=coat); solid(tor_eye(), 'rust', 330, (-.11, -.05, -.08), (.05, .05, .08), .0060)
    for t, l, m in ((44, .055, 'gore'), (50, .075, 'slime'), (56, .045, 'gore')): pass
    wr = lambda P: ln(P[:, 1:]) - .045 - .0055 * np.abs(np.sin((P[:, 0] + .15 * P[:, 1]) * 95)); solid(And(wr, lambda P: np.abs(P[:, 0] - .155) - .075, k=.006), 'gauze', 640, (.05, -.08, -.08), (.26, .08, .08), .0060, hook=stain(58, .45, .6)); return close('GHook')
def tor_eye(): return At(tor((0, 0, 0), .040, .0165), (-.030, 0, 0), X90)
def link(): solid(Disp(At(tor((0, 0, 0), .030, .0118, sq=(1.55, 1, 1)), (0, 0, 0), X90), 40, .004, 2), 'rust', 280, (-.08, -.04, -.06), (.08, .04, .06), .0050, hook=lambda C, M, P, N: blood(C, M, P, smear(P, 68, .25), 2)); return close('GLink')      # one chain link along X, .105 from the next
def dangle():
    """A chain on his belt with a small cleaver on it."""
    for i in range(3): solid(At(tor((0, 0, 0), .017, .0062, sq=(1, 1.4, 1)), (0, 0, -.022 - i * .038), (math.pi / 2, 0, i * math.pi / 2 + .3)), 'rust', 110, (-.05, -.05, -.072 - i * .038), (.05, .05, .028 - i * .038), .0044, line=.6)
    solid(cy((0, 0, -.155), .0145, .040, .005, sq=(1.25, 1)), 'wood', 130, (-.04, -.04, -.21), (.04, .04, -.10), .0052); bl = Cut(And(bx((.022, 0, -.262), (.052, .008, .070), .008), lambda P: np.abs(P[:, 1]) - .0028 - .07 * np.clip(.074 - P[:, 0], 0, .07), k=.002), cy((-.008, 0, -.312), .0085, .03, .002, X90), ell((.076, 0, -.250), (.012, .03, .009)), ell((.074, 0, -.290), (.009, .03, .006))); solid(bl, 'steel', 420, (-.05, -.03, -.35), (.09, .03, -.18), .0046, hook=lambda C, M, P, N: blood(mix(C, rgb('70401e'), (ss(.45, .68, fbm(P, 18, 3)) * .7)[:, None]), M, P, smear(P, 69, .42, .5) + ss(.055, .075, P[:, 0]) * .8, 3)); return close('GDangle')
def rag_(): r = rag('GRag', .34, .15, .10, 6, lambda u, v: .02 * np.sin(u * math.pi) + .01 * v, .24, .012, 8, 9); return r                 # torn cloth on the pack, team colour

# ---- the shotgun. Origin: middle of the grip where it meets the receiver; barrels along +X. Rarity 0..3
MUZZLE = .66
def shotgun(rar):
    n = (2, 2, 3, 4)[rar]; R = (.044, .048, .044, .044)[rar]; top = .070; pos = {2: [(-.047, top), (.047, top)], 3: [(-.049, top - .028), (.049, top - .028), (0, top + .056)], 4: [(-.049, top - .034), (.049, top - .034), (-.049, top + .064), (.049, top + .064)]}[n]; pm = ('rust', 'pipe', 'pipe', 'pipe')[rar]; fit = ('pipe', 'steel', 'brass', 'brass')[rar]; end = (.62, .64, .66, .68)[rar]; mz = (.018, .024, .026, .032)[rar]
    gore = lambda seed, cover=.26: (lambda C, M, P, N: blood(C, M, P, smear(P, seed, cover, .4), seed)); mid = float(np.mean([p[1] for p in pos]))
    for i, (y, z) in enumerate(pos):
        L = end - .02 * (i % 2); tb = U(cy(((L + .06) / 2, y, z), R, (L - .06) / 2, .004, Y90), cy((L - .035, y, z), R + mz * .3, .035, .006, Y90, r2=R + mz), k=.012); tb = Cut(tb, cy((L, y, z), R * .74, .16, .002, Y90, r2=R * .74 + mz * .7)); hot = lambda C, M, P, N, L=L: (mix(C, rgb('0c0807'), ss(L - .10, L - .01, P[:, 0])[:, None] * .75), M)
        solid(Disp(tb, 30, .0035 if rar else .008, i), pm, 1100, (.03, y - .10, z - .10), (L + .03, y + .10, z + .10), .0056, hook=lambda C, M, P, N, h=hot, i=i: gore(80 + i, .2)(*h(C, M, P, N), P, N))
        if rar == 3: solid(cy((L - .15, y, z), R * .74, .010, .002, Y90), 'hot', 60, (L - .18, y - .05, z - .05), (L - .12, y + .05, z + .05), .007, line=0)
    # receiver: an old iron box, riveted plates; clamps round the barrels
    w = .092 if n > 1 else .06; rec = And(bx((-.015, 0, mid - .010), (.110, w, .082 if n < 3 else .108), .016), lambda P: -(P[:, 2] - mid + .16) - .55 * (P[:, 0] + .10), k=.01); solid(Disp(rec, 24, .006, 3), 'pipe', 900, (-.15, -.13, mid - .15), (.12, .13, mid + .13), .0062, hook=gore(84, .24)); rivets(rec, [((x, -.4, mid + z), (0, 1, 0)) for x in (-.095, .065) for z in (-.045, .040)] + [((x, .4, mid + z), (0, -1, 0)) for x in (-.095, .065) for z in (-.045, .040)], .011, fit)
    bar = U(*[cy((.30, y, z), R + .010, .30, .004, Y90) for y, z in pos], k=.03)
    for x in ((.20, .43), (.18, .31, .46), (.18, .32, .48), (.18, .32, .48))[rar]: solid(And(bar, lambda P, x=x: np.abs(P[:, 0] - x) - .015, k=.004), fit, 420, (x - .04, -.14, mid - .15), (x + .04, .14, mid + .15), .0062, hide=[Grow(bar, -.012)]); p, m = on(bar, (x, 0, mid + .4), (0, 0, -1)); solid(U(bx((x, 0, p[2] + .012), (.013, .020, .014), .004), cy((x, 0, p[2] + .012), .007, .036, .002, X90)), 'steel', 110, (x - .04, -.06, p[2] - .03), (x + .04, .06, p[2] + .05), .0055)
    # a tin of nails feeds it: open, full, spilling
    hz = mid + (.082 if n < 3 else .108); hx = .02; box = Cut(bx((hx, 0, hz + .050), (.075, .070, .052), .006), bx((hx, 0, hz + .070), (.064, .059, .060), .004)); solid(lambda P: box(P) - .0025 * np.sin(P[:, 0] * 130) * (np.abs(P[:, 1]) > .055), ('rust', 'pipe', 'brass', 'brass')[rar], 520, (-.08, -.09, hz - .02), (.12, .09, hz + .12), .0058, hook=gore(86, .22)); solid(lambda P: ell((hx, 0, hz + .058), (.066, .062, .034))(P) - .012 * (fbm(P, 34, 2) - .5) * 2, 'rust', 260, (-.07, -.08, hz + .01), (.11, .08, hz + .12), .0062, line=0); g = np.random.default_rng(3 + rar)
    for i in range(15 + rar * 3): p = A(hx + g.uniform(-.05, .05), g.uniform(-.045, .045), hz + .070); d = unit(A(g.normal(0, .8), g.normal(0, .8), .75 + g.random() * .6)); nail(p, d, .030 + .040 * g.random(), .0042, 'rust' if i % 3 else 'steel', 2.2)
    # hammers, trigger, grip in rags, sawn-off stock
    for y in ((-.045, .045) if n > 2 or rar else (-.045, .045)): solid(U(rc((-.095, y, mid + .060), (-.130, y, mid + .110), .013, .010), rc((-.130, y, mid + .110), (-.160, y, mid + .112), .010, .006), k=.004), fit, 130, (-.19, y - .03, mid + .03), (-.06, y + .03, mid + .14), .0052)
    solid(U(At(tor((0, 0, 0), .036, .0062, sq=(1.25, 1, 1)), (.055, 0, mid - .112), X90), rc((.045, 0, mid - .085), (.056, 0, mid - .125), .006, .004)), 'pipe', 210, (-.01, -.03, mid - .17), (.13, .03, mid - .06), .0048)
    gr = lambda P: rc((-.010, 0, mid - .10), (-.045, 0, mid - .255), .031, .034)(P) - .0040 * np.sin((P[:, 2] + .3 * P[:, 0]) * 190); solid(gr, 'gauze', 460, (-.11, -.06, mid - .32), (.05, .06, mid - .05), .0060, hook=stain(61, .5, .6))
    st = And(U(rc((-.10, 0, mid - .01), (-.215, 0, mid - .055), .048, .040), bx((-.225, 0, mid - .070), (.030, .040, .062), .014, (0, .25, 0)), k=.02), lambda P: np.abs(P[:, 1]) - .038, k=.01); solid(Disp(st, 28, .008, 6), 'wood', 520, (-.29, -.06, mid - .17), (-.06, .06, mid + .06), .0062, hook=stain(62, .34, .4)); solid(And(Grow(st, .005), lambda P: np.abs(P[:, 0] + .165) - .018), fit, 160, (-.20, -.07, mid - .14), (-.13, .07, mid + .05), .0060)
    # the fore-end: a plank held on with barbed wire
    fz = min(z for _, z in pos) - R - .014; solid(Disp(bx((.31, 0, fz), (.115, .052, .026), .012), 26, .008, 2), 'wood', 420, (.17, -.08, fz - .05), (.45, .08, fz + .05), .0062, hook=stain(63, .4, .4)); oval = U(bar, bx((.31, 0, fz), (.13, .056, .030), .012), k=.03); wr = []
    for i in range(97): a = i / 96 * math.tau * 4; d = A(0, math.cos(a), math.sin(a)); c = A(.245 + .13 * i / 96, 0, mid - .01); lo, hi = 0, .3; [None for _ in ()]; p, m = on(oval, c + d * .3, -d); wr.append(p + m * .004)
    tube(wr[::1 if HI else 3], [.0036] * len(wr[::1 if HI else 3]), 'rust', 4, up=(1, 0, 0), line=0)
    for i in range(3, 96, 7): p = wr[i]; c = unit(p - A(p[0], 0, mid)); t = unit(np.cross(c, A(1, 0, 0))); [tube([p - c * .002, p + unit(c + q) * .017], [.0036, .0006], 'steel', 4, line=0) for q in (t * .9 + A(.3, 0, 0), -t * .9 - A(.3, 0, 0))]
    if rar >= 1:      # a saw blade screwed on as a shield
        c = A(.115, -w - .012, mid + .010); disc = lambda P: np.maximum(ln((P - c)[:, [0, 2]]) - .083 - .010 * ((np.arctan2((P - c)[:, 2], (P - c)[:, 0]) * 14 / math.tau) % 1), np.abs(P[:, 1] - c[1]) - .0045) * .8; solid(Cut(disc, cy(c, .014, .03, .002, X90)), 'steel', 520, c - A(.11, .02, .11), c + A(.11, .02, .11), .0048, hook=gore(87, .35)); ring_(c - A(0, .003, 0), A(0, -1, 0), [(.022, 0), (.021, .008), (.006, .011)], fit, lambda al, C, M: (C, M), 6)
    if rar >= 2:      # teeth of iron round the muzzles
        for i in range(6): a = i * math.tau / 6 + .5; d = A(0, math.cos(a), math.sin(a)); p, m = on(bar, A(.50, 0, mid) + d * .3, -d); tube([p - m * .01, p + m * .020 + A(.03, 0, 0), p + m * .030 + A(.085, 0, 0)], [.016, .011, .0015], 'steel', 6, line=.6, hook=gore(88, .4))
    if rar == 3:      # a pig's skull rides on top
        sk = lambda f: At(f, (.30, 0, mid + .125), (0, .10, 0), .62); f = U(ell((-.05, 0, .06), (.110, .095, .085)), rc((.03, 0, .05), (.200, 0, .015), .060, .042), Mir(rc((-.06, .06, .11), (-.12, .10, .175), .030, .010)), k=.03); f = Cut(f, Mir(ell((.030, .070, .080), (.036, .030, .030))), Mir(ell((.245, .018, .018), (.020, .012, .016))), k=.012); solid(sk(Disp(f, 22, .012, 5)), 'bone', 1000, (.17, -.09, mid + .08), (.48, .09, mid + .27), .0054, hook=gore(89, .3)); [solid(ell((.32, y, mid + .172), (.011, .011, .011)), 'hot', 60, (.30, y - .02, mid + .15), (.34, y + .02, mid + .19), .005, line=0) for y in (-.036, .036)]
        for s_ in (-1, 1): tube([A(.405, s_ * .022, mid + .118), A(.425, s_ * .040, mid + .130), A(.425, s_ * .048, mid + .160)], [.009, .007, .001], 'ivory', 6, line=.5)
    return close('GShotgun' + (str(rar) if rar else ''))

# ---- the scrap itself, along +X, a little larger than life so it can be seen in flight
def scrap_nail(): tube([(-.075, 0, 0), (.0, 0, .004), (.070, 0, 0), (.105, 0, 0)], [.010, .010, .010, .001], 'steel', 6, line=.5, hook=lambda C, M, P, N: (mix(C, rgb('6e3a1c'), (ss(.4, .6, fbm(P, 30, 2)) * .7)[:, None]), M)); ring_(A(-.075, 0, 0), A(-1, 0, 0), [(.021, -.004), (.023, .0), (.021, .006), (.002, .009)], 'steel', lambda al, C, M: (C, M), 8); return close('GScrap0')
def scrap_screw():
    b = U(rc((-.05, 0, 0), (.075, 0, 0), .0125, .006), cy((-.070, 0, 0), .026, .012, .005, Y90, n=6)); a = lambda P: np.arctan2(P[:, 2], P[:, 1]); solid(lambda P: (b(P) - .0050 * np.sin(P[:, 0] * 300 + a(P)) * (P[:, 0] > -.05)) * .8, 'steel', 420, (-.10, -.04, -.04), (.10, .04, .04), .0040); return close('GScrap1')
def scrap_nut(): solid(Cut(cy((0, 0, 0), .040, .016, .006, X90, n=6), cy((0, 0, 0), .020, .04, .002, X90)), 'rust', 260, (-.06, -.03, -.06), (.06, .03, .06), .0050); return close('GScrap2')
def scrap_shard(): solid(And(ell((0, 0, 0), (.095, .012, .042), cut=.25, n=16, seed=4, k=.002), lambda P: np.abs(P[:, 1]) - .010), 'steel', 260, (-.11, -.03, -.06), (.11, .03, .06), .0048, hook=lambda C, M, P, N: blood(C, M, P, smear(P, 77, .35), 1)); return close('GScrap3')

PARTS = dict(GHead=head, GJaw=jaw, GTorso=torso, GPack=pack, GPelvis=pelvis, GArm=arm, GFore=fore, GFore2=fore2, GHand=hand, GHand2=hand2, GThigh=thigh, GShin=shin, GBoot=boot, GApron=apron, GHook=hook, GLink=link, GDangle=dangle, GRag=rag_,
             GShotgun=lambda: shotgun(0), GShotgun1=lambda: shotgun(1), GShotgun2=lambda: shotgun(2), GShotgun3=lambda: shotgun(3), GScrap0=scrap_nail, GScrap1=scrap_screw, GScrap2=scrap_nut, GScrap3=scrap_shard)
TWICE = ('GArm', 'GThigh', 'GShin', 'GBoot')
if __name__ == '__main__':
    only = os.environ.get('ONLY'); made = {n: f() for n, f in PARTS.items() if not only or n in only.split(',')}
    for i, o in enumerate(made.values()): o.location = (i * .75, 0, 0)
    print('GROK TRIS', sum(len(o.data.polygons) * (4 if n == 'GLink' else 2 if n in TWICE else 1) for n, o in made.items() if 'Shotgun' not in n and 'Scrap' not in n)); export()

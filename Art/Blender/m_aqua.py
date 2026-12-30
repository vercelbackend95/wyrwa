# blender -b --factory-startup -t 4 -P m_aqua.py -- [preview.png]
# Aqua, the living sea: a body of moving water held together by a few pieces of navy and gold, a crest like a breaking wave, a whirlpool in his chest, and his surfboard.
# Same tools, vertex data and joint rules as the devil (m_hero.py): joint at the origin, front towards +X, limbs hang down -Z, near side only.
# Water is marked in the first UV: v = 3 + how far the surface may swell (0..1). AquaView gives those faces their own shader (AquaBody). There the vertex data mean:
# colour = tint of the water, alpha = 1 - strength of the whirlpool, second UV = 2 + roughness, foam 0..1.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from m_hero import *
import m_hero as H
# name -> base, hollow, worn edge, roughness, metal, noise, edge strength. The water leans to teal and cyan: pure blue is a team colour.
PAINT.update({'water': ('1673a8', '07304f', '6fd6f4', .12, 0, .22, .55), 'foam': ('55bfe0', '126a98', 'f2fdff', .14, 0, .25, .9), 'navy': ('1d2338', '080a14', '66749a', .42, .25, .30, .9), 'plate': ('242c48', '090c18', '8593ba', .30, .55, .30, 1.0),
    'gold': ('b9812b', '43260b', 'ffdc98', .30, .70, .35, 1.0), 'sole': ('151824', '06070c', '525a72', .7, 0, .4, .8), 'deck': ('1f2944', '0a0e1b', '64739a', .22, 0, .20, .6), 'rail': ('8f6428', '35200c', 'e8c07a', .24, .40, .25, .9), 'shell': ('b4b4b4', '3c3c3c', 'e4e4e4', .28, .15, .25, .9)})
ICE = rgb('9ff6ff')
def caustic(P, f, s=3): return np.abs(vn(P + (vn(P, f * .7, s + 4)[:, None] - .5) * .09, f, s) - .5) * 2         # thin bright lines where it is near 0, like light on the bottom of a pool
def glow(col, power): return lambda C, M, P, N: (C * 0 + rgb(col), np.stack([M[:, 0] * 0 + .2, M[:, 0] * 0 + 2 + power], 1))
def water(f, tris, lo, hi, h=.0055, foam=None, wob=.45, core=None, kind='water', seed=3, deep=None, **k):
    """A body of water. foam(P): white, 0..1; wob: how much it may swell, a number or a function; core(P): 1 inside the whirlpool; deep(P): still, dark water, 0..1 (kept as negative foam)."""
    def hook(C, M, P, N):
        fo = np.zeros(len(P), F) if foam is None else np.clip(foam(P), 0, 1).astype(F); c = caustic(P * A(1, 1, .62), 9, seed); C = mix(C, rgb('2f9fcd'), (ss(.8, .1, c) * .30)[:, None]); C = mix(C, rgb('f0fdff'), fo[:, None] * .85)
        return C, np.stack([M[:, 0], fo if deep is None else fo - np.clip(deep(P), 0, 1).astype(F)], 1), np.ones(len(P), F) if core is None else 1 - np.clip(core(P), 0, 1).astype(F)
    p = solid(f, kind, tris, lo, hi, h, hook=hook, **k); p.wob = wob; return p
def seal(name):
    """close(), and the mark that tells the game which vertices are water."""
    w = np.concatenate([np.zeros(len(p.V), F) if not hasattr(p, 'wob') else 3 + np.clip(p.wob(p.V) if callable(p.wob) else np.full(len(p.V), p.wob, F), 0, .98).astype(F) for p in CURP]); o = close(name); me = o.data; n = len(me.loops)
    li = np.empty(n, np.int32); me.loops.foreach_get('vertex_index', li); uv = np.empty(n * 2, F); d = me.uv_layers['Line'].data; d.foreach_get('uv', uv); uv = uv.reshape(-1, 2); q = w[li]; uv[:, 1] = np.where(q > 0, q, uv[:, 1]); d.foreach_set('uv', uv.ravel()); me.update(); return o
def big(o, k): o.data.transform(__import__('mathutils').Matrix.Scale(k, 4)); return o
def blade(pts, r0, r1, flat=.45, bulge=1.3, n=9, axis=1, k=.010, peak=1.7):
    """A tapering curl of water through the points, pressed flat along one axis, thick before its middle, ending in a sharp tip."""
    pts = np.array(pts, F); u = np.linspace(0, len(pts) - 1, n); j = np.arange(len(pts)); q = np.stack([np.interp(u, j, pts[:, a]) for a in range(3)], 1); [q.__setitem__(slice(1, -1), (q[:-2] + q[1:-1] * 2 + q[2:]) / 4) for _ in range(2)]
    t = u / u[-1]; r = (r0 * (1 - t) ** .85 + r1 * t) * (1 + (bulge - 1) * np.sin(np.minimum(t * peak, 1) * math.pi)); s = np.ones(3, F); s[axis] = 1 / flat; c = q * s; f = U(*[rc(c[i], c[i + 1], max(r[i], .002), max(r[i + 1], .002)) for i in range(n - 1)], k=k); return lambda P: f(P * s) * (flat if flat < 1 else 1) ** .5

# ---- head: a hard face, foam for brows and beard, the crest of a wave for hair
def face_f():
    skull = ell((-.016, 0, .215), (.130, .106, .120), cut=.04, seed=3, k=.02); front = ell((.040, 0, .140), (.082, .074, .108), cut=.05, seed=4, k=.015); jaw = Mir(rc((-.022, .078, .110), (.076, .032, .042), .027, .024)); chin = ell((.096, 0, .036), (.027, .036, .026), cut=.09, seed=5, k=.008)
    cheek = Mir(rc((.022, .087, .172), (.098, .050, .140), .021, .015)); brow = Mir(rc((.050, .086, .232), (.124, .014, .200), .021, .019)); nose = And(U(rc((.120, 0, .200), (.150, 0, .140), .012, .0165), Mir(ell((.133, .014, .136), (.015, .010, .010))), k=.010), Mir(pl((.35, 1, 0), .0665)), k=.006); neck = rc((-.025, 0, -.06), (-.014, 0, .10), .076, .068); cord = Mir(rc((.030, .030, -.05), (-.030, .072, .10), .020, .018))
    f = U(U(skull, front, jaw, neck, k=.034), chin, cheek, brow, nose, cord, k=.017); hollow = Mir(ell((.066, .076, .092), (.040, .018, .032), rot=(.2, 0, .5))); lips = U(rc((.112, -.024, .090), (.124, 0, .093), .006, .008), rc((.124, 0, .093), (.112, .024, .090), .008, .006), ell((.114, 0, .077), (.012, .024, .008)), k=.010)
    mouth = U(rc((.112, -.036, .0810), (.134, 0, .0860), .0030, .0036), rc((.134, 0, .0860), (.112, .036, .0810), .0036, .0030)); sock = Mir(ell((.126, .046, .183), (.034, .034, .0165), rot=(.26, .08, .45))); return Cut(U(Cut(f, hollow, k=.02), lips, k=.008), mouth, sock, k=.009)
HAIR = [  # root x, y, z   up, back, lean to the side, width, how far the tip curls over: big ones along the middle, smaller ones beside them
    (.078, .000, .275, .135, -.150, .000, .056, .30), (.034, .010, .295, .215, -.270, .012, .066, .35), (-.036, -.010, .290, .195, -.370, -.012, .066, .42), (-.092, .006, .255, .120, -.420, .008, .058, .55),
    (.050, -.052, .265, .105, -.200, -.030, .046, .45), (-.022, -.070, .272, .130, -.310, -.050, .050, .55), (-.088, -.070, .235, .075, -.320, -.055, .044, .60), (.046, .054, .265, .098, -.205, .034, .046, .45), (-.026, .072, .272, .122, -.310, .052, .050, .55), (-.088, .072, .235, .065, -.320, .055, .044, .60)]
def crest_t(P): return np.clip(((P[:, 2] - .30) * .75 + np.maximum(0, -P[:, 0] - .02) * .62) / .30, 0, 1)
def head():
    f = face_f(); water(f, 1750, (-.18, -.18, -.12), (.20, .18, .36), .0048, wob=lambda P: .06 + .25 * ss(.0, -.1, P[:, 0]), seed=6, deep=lambda P: ss(-.06, .03, P[:, 0]) * ss(-.02, .06, P[:, 2]) * (.62 + .38 * ss(.062, .030, np.sqrt((np.abs(P[:, 1]) - .046) ** 2 + ((P[:, 2] - .183) * 1.35) ** 2))))
    for s in (-1, 1): solid(And(Grow(f, .012), ell((.130, s * .047, .1835), (.042, .037, .0150), rot=(s * .34, .08, s * .45)), k=.002), 'glass', 150, (.07, s * .046 - .045, .15), (.18, s * .046 + .045, .22), .0030, line=0, hook=glow('d8fdff', 5.2))
    # brows and beard are foam, blown back by the wind
    for s in (-1, 1): b = blade([(.137, s * .012, .203), (.124, s * .047, .223), (.076, s * .094, .254), (.006, s * .132, .304)], .0185, .002, .8, 1.3, axis=0); water(b, 170, (-.04, min(s * .16, 0), .16), (.17, max(s * .16, 0), .32), .0042, foam=lambda P: P[:, 0] * 0 + 1, wob=lambda P: ss(.1, .0, P[:, 0]) * .5, kind='foam')
    be = [blade([(.092, 0, .062), (.112, 0, .010), (.104, 0, -.052), (.112, 0, -.104), (.146, 0, -.128)], .040, .002, .8, 1.15, n=11)]
    for s in (-1, 1): be += [blade([(.076, s * .034, .060), (.092, s * .046, .006), (.080, s * .052, -.050), (.090, s * .050, -.086), (.116, s * .044, -.098)], .032, .002, .8, 1.15, n=11), blade([(.036, s * .064, .080), (.042, s * .078, .026), (.026, s * .084, -.020), (.034, s * .086, -.050), (.056, s * .084, -.060)], .027, .002, .8, 1.15, n=11), blade([(-.004, s * .080, .115), (-.010, s * .096, .062), (-.030, s * .098, .020), (-.026, s * .104, -.012), (-.008, s * .106, -.022)], .021, .002, .8, 1.1, n=11)]
    must = [blade([(.137, s * .004, .112), (.130, s * .030, .098), (.110, s * .052, .070), (.108, s * .066, .034)], .0125, .002, .9, 1.3, axis=0) for s in (-1, 1)]; bf = U(*be, k=.020); bm = U(bf, *must, k=.006); water(lambda P: bm(P) - .0022 * np.sin((P[:, 1] * 1.2 + vn(P * A(1, 1, .4), 9, 4) * .08) * 230), 1050, (-.07, -.14, -.16), (.17, .14, .15), .0045, foam=lambda P: .80 + .20 * ss(.02, -.08, P[:, 2] + (fbm(P, 18, 7) - .5) * .09), wob=lambda P: ss(.06, -.08, P[:, 2]) * .7, kind='foam', hide=[Grow(f, -.004)])
    # a circlet across the forehead, its point between the brows, and fins behind the temples
    mid = lambda P: P[:, 2] - .248 - .10 * np.maximum(0, -P[:, 0]) + .040 * ss(.045, .0, np.abs(P[:, 1])) * ss(.05, .1, P[:, 0]); wid = lambda P: .0125 + .012 * ss(.035, .0, np.abs(P[:, 1])) * ss(.05, .1, P[:, 0]); ci = And(Grow(f, .012), lambda P: np.abs(mid(P)) - wid(P), k=.004); solid(ci, 'gold', 720, (-.18, -.16, .17), (.20, .16, .32), .0046, hide=[Grow(f, .001)], line=.6)
    p, n = on(ci, (.3, 0, .222), (-1, 0, 0)); solid(ell(tuple(p), (.010, .0105, .015), cut=.10, n=16, seed=7, k=.001), 'glass', 60, p - .025, p + .025, .0038, line=0, hook=glow('6ff0ff', 1.6))
    for s in (-1, 1):
        ray = [blade([(-.004, s * .104, .165), (-.055, s * (.128 + .006 * i), .172 + .030 * i), (-.120 - .012 * i, s * (.150 + .008 * i), .165 + .062 * i)], .0125, .002, 1, 1.1, n=6) for i in range(3)]; web = And(lambda P, s=s: np.abs((P[:, 1] * s - .108) + .42 * (P[:, 0] + .01)) - .0045, U(rc((-.01, s * .108, .170), (-.10, s * .145, .195), .020, .050)), lambda P: -.088 + .05 * np.abs(np.sin((P[:, 2] - .165 + .25 * (P[:, 0] + .1)) * 52)) - P[:, 0], k=.003)
        solid(U(*ray, k=.004), 'gold', 260, (-.17, min(s * .20, s * .08), .13), (.03, max(s * .20, s * .08), .32), .0046, line=.6); water(web, 150, (-.15, min(s * .20, s * .08), .13), (.03, max(s * .20, s * .08), .30), .0046, foam=lambda P: ss(-.05, -.1, P[:, 0]) * .8, wob=.1)
    def curl(x, y, z, up, ba, sy, w, c): return blade([(x, y, z - .07), (x + .022, y + sy * .2, z + up * .42), (x + ba * .28, y + sy * .6, z + up * .86), (x + ba * .68, y + sy, z + up * 1.04), (x + ba * 1.04, y + sy * 1.1, z + up * (1.04 - c * .35)), (x + ba * 1.16, y + sy * 1.15, z + up * (1.04 - c) - .035)], w, .002, .74, 1.22, n=15, peak=1.5)
    L = [curl(*q) for q in HAIR]
    cap = And(ell((-.026, 0, .222), (.146, .122, .132), cut=.05, seed=9), lambda P: .238 + .36 * np.maximum(0, P[:, 0]) - P[:, 2], k=.02); hair = U(cap, U(*L, k=.030), k=.026); rill = lambda P: hair(P) - .0050 * np.sin((P[:, 1] * 1.25 + vn(P, 6, 4) * .11 + P[:, 0] * .10) * 105)
    water(rill, 3000, (-.56, -.22, .14), (.20, .22, .74), .0060, foam=lambda P: ss(.38, .82, crest_t(P) + (fbm(P, 16, 8) - .5) * .6) + .35 * ss(.18, .0, caustic(P * A(1, 1, .5), 10, 5)), wob=lambda P: .12 + .85 * crest_t(P), kind='foam', hide=[Grow(f, -.004)])
    for i, (p, r) in enumerate((((-.36, -.02, .560), .013), ((-.46, .04, .480), .010), ((-.42, -.05, .520), .008))): water(ell(p, (r, r * .9, r * 1.35)), 60, A(*p) - .03, A(*p) + .03, .004, foam=lambda P: P[:, 0] * 0 + .8, wob=.95, line=.6)
    return seal('QHead')
def hair(name, L, W, n, seed):
    """A long lock that hangs from its root and is moved by a chain of bones; its end breaks up into spray."""
    g = np.random.default_rng(seed); f = []
    for i in range(n): s = (i / max(n - 1, 1) - .5) * 2; l = L * (1 - .34 * abs(s) - .10 * g.random()); y = s * W * .8; f.append(blade([(0, y * .5, .04), (.018, y * .9, -l * .26), (-.022 + .012 * s, y * 1.2, -l * .60), (.026, y * 1.1, -l * .86), (.080, y * .8, -l)], W * .60, .002, .7, 1.25, n=11))
    h = U(*f, k=.018); water(lambda P: h(P) - .0036 * np.sin((P[:, 1] * 1.3 + vn(P * A(1, 1, .4), 8, seed) * .10) * 135), 1300, (-.14, -W * 2 - .03, -L - .05), (.18, W * 2 + .03, .12), .006, foam=lambda P: ss(.50, .98, -P[:, 2] / L + (fbm(P, 16, seed) - .5) * .5) + .3 * ss(.18, .0, caustic(P * A(1, 1, .4), 10, seed)), wob=lambda P: .2 + .7 * ss(0, L, -P[:, 2]), kind='foam')
    for i in range(4): p = A(g.uniform(-.02, .09), g.normal(0, W * .7), -L * g.uniform(.94, 1.10)); r = g.uniform(.007, .013); water(ell(p, (r, r, r * 1.4)), 50, p - .035, p + .035, .004, foam=lambda P: P[:, 0] * 0 + .8, wob=.9, line=.5)
    return seal(name)
def hair1(): return hair('QHairA', .46, .064, 4, 21)
def hair2(): return hair('QHairB', .38, .056, 3, 34)

# ---- body
CORE = (.150, 0, .292)
def torso_f():
    rib = ell((.0, 0, .250), (.136, .190, .178), cut=.05, seed=11); waist = rc((.0, 0, -.03), (.0, 0, .11), .096, .102); pec = Mir(ell((.082, .082, .300), (.062, .094, .066), rot=(.12, -.12, 0), cut=.10, seed=12, k=.006)); lat = Mir(ell((-.030, .142, .238), (.086, .064, .155), rot=(.24, 0, 0), cut=.09, seed=13, k=.007)); trap = Mir(rc((-.030, .036, .462), (-.012, .180, .400), .056, .056)); sh = Mir(ell((.0, .212, .368), (.074, .068, .070), cut=.06, seed=14)); neck = rc((.0, 0, .40), (.012, 0, .51), .082, .072)
    abd = Mir(U(*[ell((.086 - .003 * i, .036, .172 - .056 * i), (.029, .036, .0285), cut=.10, seed=20 + i, k=.004) for i in range(4)])); obl = Mir(ell((.040, .092, .06), (.050, .034, .085), rot=(.25, 0, .5), cut=.08, seed=25, k=.005)); clav = Mir(rc((.076, .028, .405), (.034, .175, .418), .013, .015)); return U(U(rib, waist, lat, trap, sh, neck, k=.040), pec, abd, obl, clav, k=.012)
def lame(c, out, r, a, b, m, tris, seed, team=False, t=.010, rim=True):
    """One shell of a shoulder piece: the part of an egg between two planes across the axis out, with a gold lip along its lower edge."""
    c, o = A(*c), unit(A(*out)); e = ell(tuple(c), r, cut=.045, seed=seed, k=.006); h = lambda P: (P - c) @ o; s = And(e, Neg(Grow(e, -t * 2)), lambda P: a - h(P), lambda P: h(P) - b, k=.004); lo, hi = c - max(r) * 1.25, c + max(r) * 1.25; solid(s, m, tris, lo, hi, .0055, team=team)
    if rim: solid(And(Grow(e, .007), Neg(Grow(e, -t)), lambda P: np.abs(h(P) - a - .004) - .0095, k=.003), 'gold', int(tris * .8), lo - .01, hi + .01, .0055, line=.6)
def chest():
    b = torso_f(); cc = A(*CORE); p, n = on(b, (.4, 0, CORE[2]), (-1, 0, 0)); rot = (0, math.pi / 2 - .10, 0); c = p + n * .002; bowl = ell(tuple(c + A(.012, 0, 0)), (.034, .066, .066)); water(Cut(b, bowl, k=.008), 1950, (-.22, -.32, -.16), (.22, .32, .60), .0060, wob=lambda P: .30 * ss(.20, .10, np.abs(P[:, 1])) + .06, core=lambda P: ss(.150, .02, ln((P - cc) * A(.7, 1, 1))) * ss(.02, .08, P[:, 0]), seed=2)
    # the harness: a gold ring that holds the whirlpool, straps over the shoulders and round the ribs, and a clamp for the board on the back
    ring_ = tor(tuple(c), .074, .0125, rot); solid(U(ring_, *[bx(tuple(c + A(0, math.sin(a), math.cos(a)) * .082), (.012, .010, .014), .004, (-a, 0, 0)) for a in (math.pi / 4, -math.pi / 4, 3 * math.pi / 4, -3 * math.pi / 4)], k=.004), 'gold', 620, c - .12, c + .12, .0050)
    up = unit(A(0, .62, -.78)); dn = unit(A(0, .80, .60)); sx = lambda P: np.stack([P[:, 0], np.abs(P[:, 1]), P[:, 2]], 1); strap = lambda n_, side: And(Grow(b, .013), lambda P: np.abs((sx(P) - A(*c)) @ n_) - .021, lambda P: side * (P[:, 2] - c[2]), lambda P: .072 - ln((P - A(*c)) * A(.3, 1, 1)), k=.004)
    for q, side, tr in ((up, -1, 520), (dn, 1, 520)):
        st = strap(q, side); solid(st, 'navy', tr, (-.24, -.32, -.03), (.24, .32, .58), .0060, hide=[Grow(b, .002)]); solid(And(Grow(b, .017), lambda P, q=q: np.abs(np.abs((sx(P) - A(*c)) @ q) - .021) - .0042, lambda P, side=side: side * (P[:, 2] - c[2]), lambda P: .072 - ln((P - A(*c)) * A(.3, 1, 1)), k=.002), 'gold', int(tr * .8), (-.24, -.32, -.03), (.24, .32, .58), .0056, hide=[Grow(b, .006)], line=.4)
    solid(U(bx((-.150, 0, .27), (.030, .060, .085), .014), bx((-.185, 0, .27), (.016, .034, .11), .008), k=.006), 'plate', 220, (-.23, -.09, .13), (-.09, .09, .41), .0065); 
    # shoulders: three shells on the near side, two on the far one; the upper one wears the colour of the team
    for s, k_ in ((-1, 1.0), (1, .90)):
        cs = A(.0, s * .232, .372); out = (0, s * .66, .75)
        for i in (2, 1, 0) if s < 0 else (1, 0): d = A(0, s * .010, -.040) * i; lame(cs + d, unit(A(0, s * (.66 + .16 * i), .75 - .22 * i)), tuple(A(.118, .110, .106) * k_ * (1 - .050 * i)), .016 - .010 * i, .20 if i == 0 else .070, 'shell' if i == 0 else 'plate', 330 if i == 0 else 230, 31, team=i == 0)
        n_ = 3 if s < 0 else 2
        for i in range(n_): x = (i - (n_ - 1) / 2) * .055; solid(blade([cs + A(x, s * .050, .080), cs + A(x - .022, s * .084, .124), cs + A(x - .075, s * .094, .172 - .02 * abs(i - 1))], .021, .002, .42, 1.1, n=7, axis=0), 'gold', 120, cs + A(-.14, -.15, .02), cs + A(.12, .15, .20), .0050, line=.6)
    return seal('QChest')
def pelvis():
    b = U(ell((0, 0, .0), (.112, .134, .096), cut=.06, seed=21), Mir(ell((-.012, .078, -.055), (.100, .080, .092), cut=.07, seed=22)), k=.04); w = U(b, rc((0, 0, .02), (0, 0, .10), .096, .096), k=.03); water(And(w, lambda P: P[:, 2] - .11, k=.01), 260, (-.17, -.2, .0), (.17, .2, .13), .0065, wob=.05); tr = And(lambda P: b(P) - .012 - .003 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 9 + 5 * vn(P, 8, 6)), lambda P: P[:, 2] - .05, k=.006); solid(tr, 'navy', 620, (-.18, -.21, -.2), (.18, .21, .12), .0065)
    be = And(Grow(w, .024), lambda P: np.abs(P[:, 2] - .048 + .05 * P[:, 0]) - .027, k=.006); solid(be, 'plate', 380, (-.2, -.23, -.02), (.2, .23, .12), .006, hide=[Grow(w, .008)]); solid(And(Grow(w, .030), lambda P: np.abs(np.abs(P[:, 2] - .048 + .05 * P[:, 0]) - .024) - .0062, k=.003), 'gold', 560, (-.2, -.23, -.02), (.2, .23, .12), .0055, hide=[Grow(w, .014)], line=.5)
    p, n = on(be, (.4, 0, .044), (-1, 0, 0)); c = p + A(.004, 0, 0); solid(cy(c, .046, .012, .006, (0, math.pi / 2, 0)), 'plate', 180, c - .07, c + .07, .005); solid(tor(c + A(.010, 0, 0), .043, .0085, (0, math.pi / 2, 0)), 'gold', 260, c - .07, c + .07, .0048, line=.5); swirl(c + A(.014, 0, 0), (0, 1, 0), (0, 0, 1), .031, .0055, 1.6)
    # plates over the hips, two on each side, flaring out so that the legs move freely under them
    for s in (-1, 1):
        for i in (1, 0):
            o = A(.012, s * (.128 + .012 * i), -.010 - .062 * i); sh = ell(tuple(o), (.098 + .008 * i, .058, .088), rot=(s * -.30, 0, 0), cut=.05, seed=41 + i, k=.006); pt = And(sh, Neg(Grow(sh, -.016)), lambda P, s=s: .125 + .006 - P[:, 1] * s, lambda P, i=i: -.066 - .062 * i + .55 * np.maximum(0, np.abs(P[:, 0] - .012) - .028) - P[:, 2], lambda P, i=i: P[:, 2] - .022 + .05 * i, k=.004); lo, hi = o - .15, o + .15; solid(pt, 'plate', 230, lo, hi, .0055)
            solid(And(Grow(sh, .006), Neg(Grow(sh, -.010)), lambda P, s=s: .125 - P[:, 1] * s, lambda P, i=i: np.abs(-.066 - .062 * i + .55 * np.maximum(0, np.abs(P[:, 0] - .012) - .028) - P[:, 2] + .006) - .0085, k=.003), 'gold', 190, lo, hi, .0055, line=.6)
    return seal('QPelvis')
def swirl(c, right, up, r, w, power=2.2, turns=1.35, flip=1, out=None, col='8eeeff'):
    """His sign: a curling wave, two arms of a spiral drawn as raised lit strips."""
    c, a, b = np.array(c, F), unit(A(*right)), unit(A(*up)); n = np.cross(a, b) if out is None else A(*out)
    for k in range(2):
        m = 64 if HI else 34; t = np.linspace(0, 1, m); an = k * math.pi + flip * t * turns * math.tau * .62 + .4; rr = r * (.14 + .86 * t ** .8); P = c + (a * np.cos(an)[:, None] + b * np.sin(an)[:, None]) * rr[:, None]; wd = w * (.12 + 1.5 * np.sin(np.minimum(t * 1.05, 1) * math.pi) ** .8)
        tg = unit(np.gradient(P, axis=0)); s = np.cross(tg, np.tile(n, (m, 1))); V, T, N = [], [], []
        for i in range(m): V += [P[i] - s[i] * wd[i], P[i] + n * w * .30, P[i] + s[i] * wd[i]]; N += [unit(n - s[i] * .5), n, unit(n + s[i] * .5)]
        for i in range(m - 1):
            for j in range(2): q = i * 3 + j; T += [(q, q + 1, q + 3), (q + 1, q + 4, q + 3)]
        add(Piece(np.array(V, F), np.array(T), np.array(N, F), 'glass', None, 0), hook=glow(col, power))
def sash(name, L, w0, w1, seed, notch):
    """A tail of cloth in the colour of the team, gold along its edges; hangs from the belt on a chain of bones."""
    def pos(u, v): z = -v * L * (1 - notch * np.abs(u - .5) * 2 * ss(.6, 1, v) + 0); y = (u - .5) * 2 * (w0 + (w1 - w0) * v); return np.stack([.012 * np.cos(u * math.pi * 5 + 1.5 * v) * (.35 + v) + .010 * np.sin(v * 7), y, z + .02], 1)
    old = lambda C, M, P, N: (C * (.80 + .35 * ss(-.012, .014, P[:, 0]))[:, None] * (1 - .35 * ss(.05, .0, -P[:, 2]))[:, None], M)
    p = sheet(pos, 15, 15, 'cloth', .009, team=True); uv = p.uv; e = lambda: np.maximum(ss(.10, .07, np.minimum(uv[:, 0], 1 - uv[:, 0])), ss(.935, .955, uv[:, 1]))
    def hook(C, M, P, N): C, M = old(C, M, P, N); t = e(); return mix(C, rgb('d9a448') * (.75 + .5 * fbm(P, 30, seed))[:, None], t[:, None]), np.stack([mix(M[:, 0], .35, t), M[:, 1] + .5 * t], 1), t
    p.hook = hook; return seal(name)
def sash1(): return sash('QSashF', .40, .072, .088, 5, .30)
def sash2(): return sash('QSashB', .50, .095, .125, 8, -.22)
def arm():
    b = U(ell((0, .0, -.012), (.080, .078, .092), cut=.11, seed=31, k=.007), ell((.024, .0, -.135), (.052, .050, .082), cut=.10, seed=32, k=.006), ell((-.028, 0, -.128), (.048, .050, .086), cut=.10, seed=33, k=.006), rc((0, 0, -.06), (.0, 0, -.265), .050, .046), k=.017); b = Grow(b, .007); water(b, 950, (-.12, -.11, -.34), (.12, .11, .10), .006, wob=lambda P: .30 * ss(.02, -.08, P[:, 2]) * ss(-.27, -.20, P[:, 2]) + .06, seed=9)
    ba = And(Grow(b, .012), lambda P: np.abs(P[:, 2] + .196 + .10 * P[:, 0]) - .015, k=.005); solid(ba, 'gold', 330, (-.12, -.12, -.25), (.12, .12, -.14), .0052, hide=[Grow(b, .002)], line=.7); return seal('QArm')
def fore():
    """Water under pressure: it winds around itself down to the wrist, where a heavy gold ring lets it out."""
    z_ = lambda P: np.clip(-P[:, 2] / .27, 0, 1); core = lambda P: ln(P[:, :2] * A(1, 1.04)) - (.046 + .036 * np.sin(np.clip(z_(P) * 1.12, 0, 1) ** .75 * math.pi) + .002); body = And(core, lambda P: P[:, 2] - .035, lambda P: -.285 - P[:, 2], k=.03); wind = lambda P: .0075 * np.sin(3 * np.arctan2(P[:, 1], P[:, 0]) + P[:, 2] * 44) * ss(.0, .10, z_(P)) * ss(1, .80, z_(P)); f = lambda P: (body(P) - wind(P)) * .85
    water(f, 1050, (-.12, -.12, -.33), (.12, .12, .08), .0056, foam=lambda P: .55 * ss(.55, .95, np.sin(3 * np.arctan2(P[:, 1], P[:, 0]) + P[:, 2] * 44)) * ss(.25, .60, z_(P)), wob=lambda P: .45 * ss(.0, .3, z_(P)) * ss(.95, .75, z_(P)) + .05, seed=12)
    g = U(tor((0, 0, -.236), .058, .0165), tor((0, 0, -.262), .052, .0105), k=.006); solid(g, 'gold', 520, (-.10, -.10, -.29), (.10, .10, -.2), .0050)
    for i in range(4): a = i * math.tau / 4 + .5; q = A(math.cos(a), math.sin(a), 0); solid(blade([q * .064 + A(0, 0, -.235), q * .084 + A(0, 0, -.185), q * .090 + A(0, 0, -.125), q * .078 + A(0, 0, -.080)], .0150, .002, 1, 1.05, n=7), 'plate', 120, q * .08 + A(-.05, -.05, -.27), q * .08 + A(.05, .05, -.06), .0050, line=.7)
    solid(U(tor((0, 0, -.020), .053, .0100), k=0), 'gold', 260, (-.09, -.09, -.05), (.09, .09, .02), .0050, line=.6); return seal('QFore')
def hand():
    palm = U(ell((.056, -.003, 0), (.064, .033, .066), cut=.10, seed=41, k=.009), rc((-.025, 0, 0), (.04, 0, 0), .040, .042), k=.024); f = [palm]
    for i in range(4): z = .056 - i * .037; s = .024 * (1.5 - i); p = [(.098, -.010, z * .95), (.146, -.016, z + s * .5), (.184, -.004, z + s * .85), (.206, .018, z + s * .95)]; q = 1 - .10 * (i == 3) - .04 * (i == 0); f.append(U(rc(p[0], p[1], .0200 * q, .0185 * q), rc(p[1], p[2], .0190 * q, .0160 * q), rc(p[2], p[3], .0160 * q, .0090 * q), ell(p[1], (.021, .020, .019), cut=.10, seed=50 + i, k=.005), k=.007))
    f.append(U(rc((.02, .01, -.050), (.074, .030, -.086), .025, .019), rc((.074, .030, -.086), (.118, .046, -.092), .019, .009), k=.01)); g = U(*f, k=.010); water(g, 1300, (-.08, -.07, -.15), (.24, .08, .13), .0044, foam=lambda P: .75 * ss(.165, .215, P[:, 0]), wob=.10, seed=16)
    pad = And(Grow(g, .009), ell((.052, -.045, .0), (.040, .040, .046), cut=.08, seed=44), k=.004); solid(pad, 'plate', 210, (0, -.09, -.07), (.13, .02, .07), .005, hide=[Grow(g, .001)]); solid(And(Grow(g, .013), lambda P: np.abs(ell((.052, -.045, .0), (.040, .040, .046))(P)) - .0045, lambda P: P[:, 1] + .012, k=.002), 'gold', 200, (-.01, -.09, -.08), (.14, .02, .08), .0046, hide=[Grow(g, .004)], line=.4); return big(seal('QHand'), 1.04)
def thigh():
    b = U(ell((.0, 0, -.05), (.090, .078, .112), cut=.07, seed=61, k=.010), ell((.026, 0, -.150), (.066, .060, .112), cut=.09, seed=62, k=.008), ell((-.026, 0, -.170), (.050, .052, .105), cut=.08, seed=66, k=.008), rc((0, 0, -.06), (.0, 0, -.355), .070, .050), k=.026); water(b, 900, (-.13, -.11, -.43), (.13, .11, .09), .0062, wob=lambda P: .35 * ss(-.06, -.12, P[:, 2]) * ss(-.34, -.26, P[:, 2]) + .05, seed=15)
    leg = lambda P: smax(b(P) - .011 - .0035 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 7 + 5 * vn(P, 8, 4)), -.112 - .30 * P[:, 0] - P[:, 2], .006); solid(leg, 'navy', 420, (-.14, -.13, -.20), (.14, .13, .10), .0065); solid(And(Grow(b, .017), lambda P: np.abs(-.112 - .30 * P[:, 0] - P[:, 2]) - .008, k=.003), 'gold', 300, (-.14, -.13, -.20), (.14, .13, .0), .0055, hide=[Grow(b, .006)], line=.6); return seal('QThigh')
def shin():
    b = Grow(U(ell((.004, 0, -.01), (.056, .052, .062), cut=.08, seed=63), ell((-.026, 0, -.110), (.058, .054, .105), cut=.09, seed=64, k=.008), rc((0, 0, -.04), (.0, 0, -.34), .050, .036), k=.023), .008); water(b, 620, (-.12, -.09, -.42), (.10, .09, .08), .0062, wob=lambda P: .35 * ss(-.03, -.08, P[:, 2]) * ss(-.24, -.17, P[:, 2]) * ss(.03, -.03, P[:, 0]) + .04, seed=18)
    # greave: open behind the knee, a ridge down its front, a gold cap on the knee and a fin on the calf
    ridge = lambda P: .016 * ss(.030, .0, np.abs(P[:, 1])) * ss(.0, .05, P[:, 0]); g = And(lambda P: b(P) - .015 - ridge(P), lambda P: -.385 - P[:, 2], lambda P: P[:, 2] + .035 + 2.2 * np.maximum(0, .010 - P[:, 0]) * ss(-.26, -.20, P[:, 2]), k=.006); solid(g, 'plate', 700, (-.13, -.11, -.41), (.13, .11, .0), .0058, hide=[Grow(b, .001)])
    solid(And(lambda P: b(P) - .021 - ridge(P), lambda P: np.abs(P[:, 2] + .035 + 2.2 * np.maximum(0, .010 - P[:, 0]) * ss(-.26, -.20, P[:, 2])) - .010, lambda P: -.385 - P[:, 2], k=.003), 'gold', 520, (-.13, -.11, -.41), (.13, .11, .02), .0052, hide=[Grow(b, .008)], line=.6); solid(And(U(blade([(.040, 0, -.085), (.060, 0, -.010), (.060, 0, .030), (.040, 0, .090)], .030, .004, 1.6, 1.25, n=9), k=0), lambda P: .72 * np.abs(P[:, 1]) + P[:, 0] - .088, k=.003), 'gold', 260, (-.03, -.09, -.12), (.12, .09, .12), .0052, hide=[Grow(b, -.004)])
    solid(blade([(-.040, 0, -.290), (-.088, 0, -.235), (-.124, 0, -.160), (-.150, 0, -.080)], .026, .002, .42, 1.1, n=8), 'gold', 160, (-.18, -.04, -.33), (.0, .04, -.05), .0052, hide=[Grow(b, .0)], line=.6); return seal('QShin')
def foot():
    up = U(ell((.006, 0, .0), (.070, .058, .070), cut=.07, seed=71), ell((.085, .004, -.024), (.098, .060, .048), rot=(0, .16, 0), cut=.09, seed=72), rc((.01, 0, .02), (.0, 0, .06), .054, .048), k=.030); u = And(up, lambda P: -.054 - P[:, 2], k=.006); solid(u, 'navy', 520, (-.11, -.1, -.08), (.21, .1, .12), .0056); outl = lambda P: U(ell((.008, 0, -.06), (.082, .066, .2)), ell((.092, .004, -.06), (.102, .068, .2)), k=.05)(P)
    solid(And(outl, lambda P: np.abs(P[:, 2] + .073) - .020, k=.006), 'sole', 280, (-.12, -.11, -.12), (.22, .11, -.02), .006); toe = And(Grow(up, .010), lambda P: .128 + 1.3 * np.abs(P[:, 1]) - .35 * P[:, 2] - P[:, 0], lambda P: -.056 - P[:, 2], k=.005); solid(toe, 'gold', 220, (.05, -.1, -.08), (.23, .1, .08), .0052, hide=[Grow(u, .001)]); solid(And(Grow(up, .009), lambda P: np.abs(P[:, 0] - .040 + .55 * P[:, 2]) - .026, lambda P: -.056 - P[:, 2], k=.004), 'plate', 260, (-.05, -.1, -.08), (.15, .1, .10), .0055, hide=[Grow(u, .001)]); return big(seal('QFoot'), 1.08)
def board():
    """The board lies along X, deck up (+Z), nose towards +X. 1.72 long."""
    hw = lambda x: .245 * np.clip(1 - np.abs((x + .06) / (np.where(x > -.06, .93, .80))) ** 2.5, .0025, 1) ** .56; mid = lambda x: .070 * np.maximum(0, x) ** 2 * 1.6 + .018 * x * x
    def f(P): x, y, z = P[:, 0], P[:, 1], P[:, 2] - mid(P[:, 0]); w = hw(x); th = .030; return smax(smax((np.abs(y) - w) * .75, np.abs(x + .005) - .835, .03), np.abs(z) - th * (1 - .30 * np.minimum(y / .25, 1) ** 2), .024)
    planks = lambda P: np.abs((P[:, 1] + .25) % .098 - .049) * 1.; deck = Line(f, lambda P: .049 - planks(P), .0035, .0035)
    def dk(C, M, P, N):
        g = fbm(P * A(.35, 5, 1), 9, 7); C = C * (.90 + .24 * g)[:, None]; scr = ss(.74, .80, fbm(P * A(.5, 3, 1), 16, 11)); C = mix(C, rgb('7f8db0'), (scr * .25)[:, None]); t = ss(.0, .004, .040 - np.abs(np.abs(P[:, 1]) - .115)); C = mix(C, (.74 + .3 * g)[:, None] * rgb('e8e8e8') * (1 - .3 * scr)[:, None], t[:, None]); return C, M, 1 - t      # two stripes in team colour
    solid(And(deck, lambda P: np.abs(P[:, 1]) - hw(P[:, 0]) + .026, k=.002), 'deck', 2400, (-.9, -.28, -.08), (.92, .28, .18), .0075, hook=dk); solid(And(Grow(f, .006), lambda P: hw(P[:, 0]) - .034 - np.abs(P[:, 1]), k=.004), 'rail', 1500, (-.92, -.30, -.09), (.94, .30, .2), .0072)
    for s in (1, -1): swirl((.02, 0, .0335 * s), (1, 0, 0), (0, 1, 0), .150, .0175, .55, out=(0, 0, s), turns=1.7, col='8fd0f4')
    for y, l in ((0, .11), (.10, .075), (-.10, .075)): solid(And(bx((-.60 + abs(y) * 1.2, y, -.075), (.075, .006, .075), .004, (0, .5, 0)), lambda P, l=l: -.03 - l - P[:, 2], k=.004), 'gold', 90, (-.75, y - .04, -.20), (-.38, y + .04, .02), .006, line=.5)
    return seal('QBoard')
PARTS = dict(QHead=head, QHairA=hair1, QHairB=hair2, QChest=chest, QPelvis=pelvis, QSashF=sash1, QSashB=sash2, QArm=arm, QFore=fore, QHand=hand, QThigh=thigh, QShin=shin, QFoot=foot, QBoard=board); TWICE = ('QArm', 'QFore', 'QHand', 'QThigh', 'QShin', 'QFoot')
if __name__ == '__main__':
    made = {n: f() for n, f in PARTS.items()}
    for i, o in enumerate(made.values()): o.location = (i * .7, 0, 0)
    print('AQUA TRIS', sum(len(o.data.polygons) * (2 if n in TWICE else 1) for n, o in made.items())); export()

# blender -b --factory-startup -t 4 -P m_aqua.py -- [preview.png]
# Aqua the Surfer: a body of sea water in a sleeveless hooded vest, mask, gloves and boots, and his surfboard.
# Same tools, vertex data and joint rules as the devil (m_hero.py): joint at the origin, front towards +X, limbs hang down -Z, near side only.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from m_hero import *
import m_hero as H
# name -> base, hollow, worn edge, roughness, metal, noise, edge strength. The water leans to teal and cyan: pure blue is a team colour.
PAINT.update({'water': ('1a7db0', '08304e', '7fdcf5', .17, 0, .30, .70), 'foam': ('55bfe0', '126a98', 'f2fdff', .14, 0, .30, 1.0), 'navy': ('22283f', '0a0c17', '6a7694', .50, 0, .35, .8), 'mask': ('1a2036', '080a14', '7683a6', .30, .35, .25, 1.0),
    'gold': ('b9812b', '4a2a0d', 'ffd98a', .38, .55, .35, 1.0), 'sole': ('151824', '06070c', '525a72', .7, 0, .4, .8), 'deck': ('1f2944', '0a0e1b', '64739a', .24, 0, .30, .6), 'rail': ('c98f33', '5a3511', 'ffe0a0', .26, .30, .30, .9), 'lip': ('155f78', '06283a', '58b8c6', .2, 0, .2, .4)})
ICE = rgb('9ff6ff'); DEEP = rgb('0b3c5c')
def caustic(P, f, s=3): return np.abs(vn(P + (vn(P, f * .7, s + 4)[:, None] - .5) * .09, f, s) - .5) * 2         # thin bright lines where it is near 0, like light on the bottom of a pool
def flow(k=1., foot=None, seed=3):
    """Skin of water: darker inside, a net of light moving through it, brighter towards the ends of the limbs."""
    def hook(C, M, P, N):
        c = caustic(P * A(1, 1, .62), 9, seed); line = ss(.26, .0, c) * k; soft = ss(.8, .1, c) * .30 * k; C = mix(C, rgb('3fb2dc'), soft[:, None]); C = mix(C, ICE, (line * .55)[:, None]); up = ss(-.2, .9, N[:, 2]) * .16; C = C * (.94 + up)[:, None]; return C, M
    return hook
def glow(col, power): return lambda C, M, P, N: (C * 0 + rgb(col), np.stack([M[:, 0] * 0 + .2, M[:, 0] * 0 + 2 + power], 1))
def gold(f, m='gold', tris=300, lo=None, hi=None, h=.0055, **k): return solid(f, m, tris, lo, hi, h, **k)

# ---- head: hair of breaking water, a dark mask, lit eyes
def face_f():
    skull = ell((-.012, 0, .200), (.138, .118, .132), cut=.04, seed=3, k=.02); jawb = U(ell((.045, 0, .108), (.088, .082, .080), cut=.06, seed=4, k=.015), ell((.092, 0, .060), (.036, .042, .028), cut=.05, seed=5, k=.01), Mir(rc((-.02, .092, .125), (.075, .045, .050), .028, .022)), k=.03)
    cheek = Mir(rc((.055, .078, .155), (.108, .040, .130), .026, .018)); brow = Mir(rc((.040, .092, .232), (.128, .022, .214), .024, .022)); nose = U(rc((.128, 0, .205), (.160, 0, .145), .014, .021), Mir(ell((.142, .015, .140), (.016, .011, .011))), k=.012); neck = rc((-.025, 0, -.05), (-.012, 0, .10), .074, .070)
    f = U(U(skull, jawb, neck, k=.035), cheek, brow, nose, k=.020); lips = U(rc((.118, -.026, .096), (.127, .0, .097), .007, .0085), rc((.127, .0, .097), (.115, .030, .101), .0085, .006), rc((.119, -.016, .085), (.119, .018, .086), .009, .009), k=.012); mouth = U(rc((.120, -.036, .0905), (.1365, .0, .0905), .0036, .0036), rc((.1365, .0, .0905), (.117, .040, .0985), .0036, .0032), k=0)
    sock = Mir(ell((.128, .050, .184), (.030, .032, .020), rot=(.0, .1, .5))); return Cut(U(f, lips, k=.010), mouth, sock, k=.010)
def tongue(pts, r0, r1, flat=.62, seed=1, bulge=1.35, tw=0):
    """One lock of water: a flattened, tapering curl through the points, thick before its middle."""
    pts = np.array(pts, F); k = np.linspace(0, len(pts) - 1, 9); j = np.arange(len(pts)); q = np.stack([np.interp(k, j, pts[:, a]) for a in range(3)], 1); [q.__setitem__(slice(1, -1), (q[:-2] + q[1:-1] * 2 + q[2:]) / 4) for _ in range(2)]
    t = k / k[-1]; r = (r0 * (1 - t) + r1 * t) * (1 + (bulge - 1) * np.sin(np.minimum(t * 1.7, 1) * math.pi)); parts = [rc(q[i], q[i + 1], max(r[i], .003), max(r[i + 1], .003)) for i in range(8)]; return U(*parts, k=.012)
def hairpaint(tip, seed=5):
    def hook(C, M, P, N):
        t = np.clip(tip(P), 0, 1); c = caustic(P * A(1, 1, .45), 9, seed); C = mix(rgb('1670a6'), rgb('66d0f0'), ss(.1, .85, t + (fbm(P, 9, seed) - .5) * .5)[:, None]) * (.80 + .28 * ss(-.5, .8, N[:, 2]))[:, None]; C = mix(C, rgb('d9fbff'), (ss(.30, .0, c) * .55)[:, None]); f = ss(.62, .98, t + (fbm(P, 20, 8) - .5) * .30); C = mix(C, rgb('f4feff'), f[:, None] * .9)
        return C, np.stack([M[:, 0] * 0 + .14 + f * .35, M[:, 0] * 0], 1)
    return hook
def head():
    f = face_f(); ears = Mir(U(ell((-.022, .124, .168), (.034, .016, .044), rot=(.25, .1, .25), cut=.05, seed=8), rc((-.03, .124, .19), (-.055, .140, .245), .014, .004), k=.012)); g = Cut(U(f, ears, k=.012), Mir(ell((-.012, .142, .166), (.016, .012, .025))), k=.006)
    def skin(C, M, P, N): C, M = flow(.75, seed=6)(C, M, P, N); m = ss(.014, .0, np.abs(P[:, 2] - .092 - .1 * np.maximum(P[:, 1], 0))) * ss(.115, .13, P[:, 0]) * ss(.055, .04, np.abs(P[:, 1])); return mix(C, rgb('0a3657'), m[:, None] * .55), M
    solid(g, 'water', 2300, (-.18, -.18, -.10), (.20, .18, .36), .0052, hook=skin)
    # mask: a hard band with a peak between the brows, wider at the temples, knotted behind
    eye = Mir(lambda P: smax(smax(P[:, 2] - .2010 - .42 * (P[:, 1] - .05), .1700 + .10 * (P[:, 1] - .05) - P[:, 2], .003), np.abs(P[:, 1] - .056) - .037, .004)); top = lambda P: P[:, 2] - .238 - .05 * np.abs(P[:, 1]) + .15 * np.maximum(0, .03 - np.abs(P[:, 1])); bot = lambda P: .150 + .16 * np.maximum(0, .045 - np.abs(P[:, 1])) + .07 * np.maximum(0, -P[:, 0]) - P[:, 2]
    band_ = And(Grow(f, .015), top, bot, k=.006); solid(Cut(band_, And(eye, lambda P: .05 - P[:, 0]), k=.004), 'mask', 1100, (-.18, -.17, .10), (.20, .17, .30), .0045, hide=[Grow(f, .001)])
    solid(And(Grow(f, .0185), lambda P: np.maximum(np.abs(top(P) + .006) - .0055, -P[:, 0] - .2), k=.002), 'gold', 340, (-.18, -.17, .2), (.20, .17, .30), .0045, hide=[band_, Grow(f, .002)], line=.4)
    solid(And(Grow(f, .004), eye, lambda P: .05 - P[:, 0]), 'glass', 260, (.02, -.11, .14), (.20, .11, .24), .0035, line=0, hook=lambda C, M, P, N: (mix(rgb('49e6ff'), rgb('f0ffff'), ss(.026, .006, np.abs(np.abs(P[:, 1]) - .055))[:, None]), np.stack([M[:, 0] * 0 + .1, M[:, 0] * 0 + 4.4], 1)))
    # hair that does not move by itself: the front of the wave, standing up from the forehead and curling back
    L = []
    for i, (y, x, h, back, w) in enumerate(((-.024, .098, .215, .00, .050), (.050, .085, .175, .01, .044), (-.080, .055, .175, -.05, .042), (.098, .025, .160, -.08, .038), (-.112, -.005, .135, -.10, .034), (.015, .030, .270, -.07, .056), (-.055, -.030, .260, -.13, .050), (.070, -.045, .235, -.15, .048), (.0, -.075, .215, -.21, .050))):
        b = A(x, y, .270 - .35 * abs(y)); s = .03 if i % 2 else -.03; L.append(tongue([b + A(-.03, 0, -.04), b + A(.030, y * .2 - s * .4, h * .33), b + A(back * .2 - .012, y * .5 + s * .5, h * .70), b + A(back * .8 - .02, y * .8 + s, h * .96), b + A(back - .005, y * .9 + s * .6, h * 1.12)], w, .003, seed=i))
    cap = And(ell((-.026, 0, .215), (.150, .134, .138), cut=.05, seed=9), lambda P: .205 + .30 * np.maximum(0, P[:, 0] - .0) - P[:, 2] + .06 * np.sin(P[:, 1] * 60) * .2, k=.02); hair = U(cap, *L, k=.026); solid(lambda P: hair(P) - .0035 * np.sin((P[:, 1] * 1.3 + P[:, 0] * .35 + vn(P, 7, 4) * .10) * 120), 'foam', 3600, (-.36, -.24, .16), (.22, .24, .62), .0058, hide=[Grow(f, -.002)], hook=hairpaint(lambda P: (P[:, 2] - .25) / .24 + .25 * ss(0, -.2, P[:, 0])))
    for i, (p, r) in enumerate((((.085, -.055, .530), .014), ((-.02, .06, .575), .011), ((.13, .02, .455), .009))): solid(ell(p, (r, r, r * 1.35)), 'foam', 60, A(*p) - .03, A(*p) + .03, .004, line=.6)
    return close('QHead')
def hair(name, L, W, n, seed, crest):
    """A long lock that hangs from its root and is moved by a chain of bones; its end breaks up into spray."""
    g = np.random.default_rng(seed); f = []
    for i in range(n):
        s = (i / max(n - 1, 1) - .5) * 2; l = L * (1 - .30 * abs(s) - .12 * g.random()); y = s * W * .9; f.append(tongue([(0, y * .6, .03), (.012 * crest, y * .9, -l * .28), (-.020 * crest + .015 * s, y * 1.15, -l * .62), (.030 * crest, y * 1.0, -l * .88), (.075 * crest, y * .8, -l)], W * .62, .004, seed=seed + i, bulge=1.2))
    h = U(*f, k=.022); solid(lambda P: h(P) - .0035 * np.sin((P[:, 1] * 1.4 + vn(P * A(1, 1, .4), 8, seed) * .10) * 125), 'foam', 1500, (-.14, -W * 2 - .03, -L - .05), (.18, W * 2 + .03, .11), .006, hook=hairpaint(lambda P: -P[:, 2] / L * 1.05, seed)); 
    for i in range(4): p = A(g.uniform(-.02, .09) * crest, g.normal(0, W * .7), -L * g.uniform(.92, 1.12)); r = g.uniform(.008, .015); solid(ell(p, (r, r, r * 1.4)), 'foam', 50, p - .035, p + .035, .004, line=.5)
    return close(name)
def hair1(): return hair('QHairA', .46, .066, 4, 21, 1)
def hair2(): return hair('QHairB', .38, .058, 3, 34, 1)

# ---- body
def torso_f():
    rib = ell((.0, 0, .235), (.128, .172, .175), cut=.05, seed=11); waist = rc((.0, 0, -.03), (.0, 0, .12), .104, .108); pec = Mir(ell((.082, .072, .285), (.058, .088, .062), rot=(.1, -.1, 0), cut=.09, seed=12, k=.007)); lat = Mir(ell((-.03, .122, .215), (.080, .060, .150), rot=(.2, 0, 0), cut=.08, seed=13, k=.008)); trap = Mir(rc((-.03, .035, .455), (-.01, .17, .385), .056, .054)); sh = Mir(ell((.0, .195, .355), (.070, .066, .068), cut=.06, seed=14)); neck = rc((.0, 0, .40), (.018, 0, .51), .080, .070)
    abd = Mir(U(*[ell((.090 - .003 * i, .034, .165 - .054 * i), (.028, .035, .027), cut=.08, seed=20 + i, k=.005) for i in range(4)])); clav = Mir(rc((.080, .03, .392), (.035, .165, .405), .014, .016)); return U(U(rib, waist, lat, trap, sh, neck, k=.040), pec, abd, clav, k=.014)
def chest():
    b = torso_f(); solid(b, 'water', 2300, (-.22, -.30, -.16), (.22, .30, .60), .0062, hook=flow(1.0, seed=2))
    # sleeveless vest, open in front, gold piping along every edge
    puff = lambda P: b(P) - .022 - .006 * np.sin(P[:, 2] * 46 + 6 * vn(P, 6, 3)) * ss(.32, .05, P[:, 2]); openF = lambda P: np.where(P[:, 0] > 0, .036 + .15 * ss(.10, .42, P[:, 2]) - np.abs(P[:, 1]), -1.) ; hem = lambda P: .020 + .03 * np.abs(P[:, 1]) * 4 - .02 * ss(0, -.1, P[:, 0]) - P[:, 2]; arm = lambda P: np.abs(P[:, 1]) - .205 + .10 * ss(.36, .14, P[:, 2]) * 0; neckl = lambda P: P[:, 2] - .435 - .10 * np.maximum(0, -P[:, 0])
    v = And(puff, openF, hem, arm, neckl, k=.008); solid(v, 'cloth', 2100, (-.24, -.29, -.03), (.25, .29, .55), .0062, team=True, hide=[Grow(b, .002)], hook=lambda C, M, P, N: (mix(C, C * .55, ss(.05, .0, -hem(P))[:, None] * .7), M))
    edge = lambda P: np.max([openF(P), hem(P), arm(P)], 0); solid(And(Grow(puff, .007), lambda P: np.abs(edge(P) + .009) - .011, neckl, k=.004), 'gold', 1100, (-.25, -.30, -.04), (.26, .30, .55), .0055, hide=[Grow(b, .006)], line=.6)
    # the hood lies folded behind the neck and closes into a wide collar in front
    cc = (-.012, 0, .435); Rn = (0, .30, 0); hood = U(tor(cc, .125, .042, Rn, sq=(1, 1.08, 1.0)), ell((-.140, 0, .400), (.080, .128, .105), rot=(0, .35, 0), cut=.06, seed=31), k=.05); hoodc = Cut(lambda P: hood(P) - .006 * np.sin(np.arctan2(P[:, 1], P[:, 0] + .02) * 11 + 5 * vn(P, 7, 2)), ell((-.110, 0, .490), (.075, .100, .080), rot=(0, .35, 0)), lambda P: smax(.10 - P[:, 0], np.abs(P[:, 1]) - .030 - .22 * np.maximum(0, .47 - P[:, 2]) * 0, .004), k=.012)
    solid(hoodc, 'cloth', 1700, (-.27, -.24, .24), (.20, .24, .60), .0062, team=True, hook=lambda C, M, P, N: (C * mix(.62, 1.05, ss(.36, .47, P[:, 2]))[:, None], M)); solid(And(Grow(hoodc, .006), lambda P: np.abs(ln((P - A(-.045, 0, .475)) * A(1, .92, .9)) - .118) - .011, lambda P: .455 - P[:, 2] - .1 * P[:, 0] * 0, k=.004), 'gold', 620, (-.27, -.24, .30), (.20, .24, .62), .0055, line=.6)
    for s in (-1, 1):       # hood cords with gold tips
        tube([(.118, s * .046, .425), (.140, s * .056, .385), (.146, s * .058, .33), (.140, s * .060, .285)], [.0085, .0085, .008, .008], 'gold', 5, line=.4); solid(cy((.139, s * .060, .270), .013, .022, .004), 'gold', 60, A(.139, s * .060, .270) - .04, A(.139, s * .060, .270) + .04, .0045, line=.4)
    # sling that carries the board on his back
    st = band(b, (.0, 0, .24), (.10, -.66, .70), .017, .034); solid(And(st, lambda P: -.02 - P[:, 0] * 0 + P[:, 2] * 0 - .0), 'navy', 520, (-.25, -.30, -.03), (.25, .30, .55), .0062, hide=[Grow(b, .012), hoodc]); return close('QChest')
def pelvis():
    b = U(ell((0, 0, .0), (.118, .138, .100), cut=.06, seed=21), Mir(ell((-.012, .078, -.055), (.104, .082, .095), cut=.07, seed=22)), k=.04); sh = lambda P: b(P) - .022 - .006 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 9 + 5 * vn(P, 8, 6)); solid(And(sh, lambda P: P[:, 2] - .07, k=.006), 'navy', 900, (-.18, -.21, -.2), (.18, .21, .12), .0065)
    be = And(Grow(b, .036), lambda P: np.abs(P[:, 2] - .045 + .06 * P[:, 0]) - .026, k=.006); solid(be, 'gold', 420, (-.2, -.23, -.02), (.2, .23, .12), .006, hide=[Grow(b, .014)]); p, n = on(be, (.4, 0, .040), (-1, 0, 0)); c = p + A(.004, 0, 0)
    solid(cy(c, .044, .012, .006, (0, math.pi / 2, 0)), 'navy', 200, c - .07, c + .07, .005); solid(tor(c + A(.010, 0, 0), .040, .008, (0, math.pi / 2, 0)), 'gold', 220, c - .07, c + .07, .0048, line=.5); swirl(c + A(.014, 0, 0), (0, 1, 0), (0, 0, 1), .027, .0052); return close('QPelvis')
def swirl(c, right, up, r, w, power=2.2, turns=1.35, flip=1, out=None, col='8eeeff'):
    """His sign: a curling wave, two arms of a spiral drawn as raised lit strips."""
    c, a, b = np.array(c, F), unit(A(*right)), unit(A(*up)); n = np.cross(a, b) if out is None else A(*out)
    for k in range(2):
        m = 22; t = np.linspace(0, 1, m); an = k * math.pi + flip * t * turns * math.tau * .62 + .4; rr = r * (.20 + .80 * t ** .8); P = c + (a * np.cos(an)[:, None] + b * np.sin(an)[:, None]) * rr[:, None]; wd = w * (.35 + 1.5 * np.sin(np.minimum(t * 1.15, 1) * math.pi) ** .8)
        tg = unit(np.gradient(P, axis=0)); s = np.cross(tg, np.tile(n, (m, 1))); V, T, N = [], [], []
        for i in range(m): V += [P[i] - s[i] * wd[i], P[i] + n * w * .30, P[i] + s[i] * wd[i]]; N += [unit(n - s[i] * .5), n, unit(n + s[i] * .5)]
        for i in range(m - 1):
            for j in range(2): q = i * 3 + j; T += [(q, q + 1, q + 3), (q + 1, q + 4, q + 3)]
        add(Piece(np.array(V, F), np.array(T), np.array(N, F), 'glass', None, 0), hook=glow(col, power))
def big(o, k): o.data.transform(__import__('mathutils').Matrix.Scale(k, 4)); return o
def arm():
    b = U(ell((0, 0, -.010), (.076, .072, .088), cut=.11, seed=31, k=.008), ell((.020, .0, -.130), (.050, .050, .080), cut=.10, seed=32, k=.007), ell((-.024, 0, -.130), (.046, .048, .082), cut=.10, seed=33, k=.007), rc((0, 0, -.06), (.0, 0, -.265), .050, .045), k=.020); b = Grow(b, .009); solid(b, 'water', 950, (-.11, -.10, -.34), (.11, .10, .10), .006, hook=flow(1, seed=9)); return close('QArm')
def fore():
    b = U(ell((.008, 0, -.075), (.062, .058, .100), cut=.11, seed=34, k=.007), rc((0, 0, 0), (.0, 0, -.27), .047, .039), k=.022); b = Grow(b, .009); solid(b, 'water', 760, (-.1, -.1, -.33), (.1, .1, .08), .006, hook=flow(1, seed=12)); gl = And(lambda P: b(P) - .012 - .003 * np.sin(P[:, 2] * 150), lambda P: np.abs(P[:, 2] + .235) - .055, k=.006); solid(gl, 'navy', 420, (-.1, -.1, -.31), (.1, .1, -.15), .006, hide=[b])
    cuff = And(lambda P: b(P) - .024, lambda P: np.abs(P[:, 2] + .175 - .12 * P[:, 0]) - .020, k=.008); solid(cuff, 'gold', 330, (-.12, -.12, -.24), (.12, .12, -.1), .0055, hide=[b]); return close('QFore')
def hand():
    palm = U(ell((.058, -.003, 0), (.066, .034, .066), cut=.10, seed=41, k=.010), rc((-.025, 0, 0), (.04, 0, 0), .040, .042), k=.024); f = [palm]
    for i in range(4): z = .054 - i * .036; s = .020 * (1.5 - i) * .5; p = [(.098, -.013, z * .95), (.142, -.018, z + s * .4), (.168, .012, z + s * .7), (.166, .040, z + s * .8)]; f.append(U(rc(p[0], p[1], .0205, .019), rc(p[1], p[2], .0195, .017), rc(p[2], p[3], .017, .014), ell(p[1], (.022, .021, .020), cut=.10, seed=50 + i, k=.005), k=.008))
    f.append(U(rc((.02, .01, -.050), (.070, .030, -.080), .025, .020), rc((.070, .030, -.080), (.102, .050, -.082), .020, .015), k=.01)); g = U(*f, k=.012); solid(g, 'navy', 1250, (-.08, -.07, -.12), (.21, .08, .10), .0046); pad = And(Grow(g, .008), ell((.066, -.045, .0), (.036, .040, .044)), k=.004); solid(pad, 'gold', 200, (0, -.09, -.07), (.13, .02, .07), .005, hide=[Grow(g, .001)], line=.5); return big(close('QHand'), 1.14)
def thigh():
    b = U(ell((.0, 0, -.05), (.092, .080, .115), cut=.07, seed=61, k=.012), ell((.022, 0, -.150), (.066, .060, .110), cut=.08, seed=62, k=.010), rc((0, 0, -.06), (.0, 0, -.355), .072, .050), k=.03); solid(b, 'water', 520, (-.13, -.11, -.43), (.13, .11, .09), .0065, hook=flow(1, seed=15)); leg = lambda P: smax(U(b, cy((0, 0, -.12), .088, .14, .02, r2=.082), k=.03)(P) - .016 - .007 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 7 + P[:, 2] * 20 + 5 * vn(P, 8, 4)), -.245 + .02 * np.sin(P[:, 0] * 30) - P[:, 2], .008); legc = Cut(leg, cy((0, 0, -.26), .078, .035, .004), k=.004); solid(legc, 'navy', 1000, (-.15, -.14, -.31), (.15, .14, .10), .0065)
    solid(And(Grow(leg, .007), lambda P: np.abs(P[:, 2] + .232) - .012, k=.004), 'cloth', 360, (-.16, -.15, -.29), (.16, .15, -.18), .006, team=True, hide=[Grow(b, .004)], line=.6); return close('QThigh')
def shin():
    b = U(ell((.004, 0, -.01), (.058, .054, .062), cut=.08, seed=63), ell((-.022, 0, -.110), (.056, .052, .105), cut=.08, seed=64, k=.010), rc((0, 0, -.04), (.0, 0, -.34), .050, .036), k=.025); b = Grow(b, .008); solid(b, 'water', 620, (-.11, -.09, -.42), (.10, .09, .08), .0062, hook=flow(1, seed=18))
    boot = And(lambda P: U(b, cy((-.002, 0, -.32), .058, .08, .02), k=.02)(P) - .014, lambda P: -.40 - P[:, 2], lambda P: P[:, 2] + .235 + .10 * P[:, 0], k=.008); solid(boot, 'navy', 420, (-.12, -.1, -.43), (.11, .1, -.2), .006, hide=[b]); cuff = And(lambda P: U(b, cy((-.002, 0, -.32), .058, .08, .02), k=.02)(P) - .032, lambda P: np.abs(P[:, 2] + .245 + .10 * P[:, 0]) - .024, k=.010); solid(cuff, 'gold', 360, (-.13, -.12, -.3), (.13, .12, -.18), .006, hide=[Grow(b, .004)]); return close('QShin')
def foot():
    up = U(ell((.010, 0, .0), (.075, .062, .072), cut=.06, seed=71), ell((.085, .004, -.025), (.095, .064, .050), rot=(0, .15, 0), cut=.07, seed=72), rc((.01, 0, .02), (.0, 0, .06), .058, .052), k=.035); u = And(up, lambda P: -.052 - P[:, 2], k=.006); solid(u, 'navy', 720, (-.11, -.1, -.08), (.21, .1, .12), .0056); outl = lambda P: U(ell((.010, 0, -.06), (.088, .070, .2)), ell((.090, .004, -.06), (.104, .073, .2)), k=.05)(P)
    solid(And(outl, lambda P: np.abs(P[:, 2] + .070) - .022, k=.006), 'sole', 380, (-.12, -.11, -.12), (.22, .11, -.02), .006); solid(And(Grow(up, .010), Grow(outl, .002), lambda P: np.abs(P[:, 0] - .118 + .35 * P[:, 2]) - .017, lambda P: -.046 - P[:, 2], k=.004), 'gold', 200, (.05, -.1, -.08), (.19, .1, .08), .0055, hide=[u], line=.6); solid(And(Grow(outl, .006), lambda P: np.abs(P[:, 2] + .050) - .007, k=.002), 'gold', 260, (-.13, -.12, -.07), (.23, .12, -.03), .005, line=.5); return big(close('QFoot'), 1.10)
def board():
    """The board lies along X, deck up (+Z), nose towards +X. 1.72 long."""
    hw = lambda x: .245 * np.clip(1 - np.abs((x + .06) / (np.where(x > -.06, .93, .80))) ** 2.5, .0025, 1) ** .56; mid = lambda x: .070 * np.maximum(0, x) ** 2 * 1.6 + .018 * x * x
    def f(P): x, y, z = P[:, 0], P[:, 1], P[:, 2] - mid(P[:, 0]); w = hw(x); th = .030; return smax(smax((np.abs(y) - w) * .75, np.abs(x + .005) - .835, .03), np.abs(z) - th * (1 - .30 * np.minimum(y / .25, 1) ** 2), .024)
    planks = lambda P: np.abs((P[:, 1] + .25) % .098 - .049) * 1.; deck = Line(f, lambda P: .049 - planks(P), .0035, .0035)
    def dk(C, M, P, N):
        g = fbm(P * A(.35, 5, 1), 9, 7); C = C * (.82 + .45 * g)[:, None]; scr = ss(.70, .78, fbm(P * A(.5, 3, 1), 16, 11)); C = mix(C, rgb('7f8db0'), (scr * .35)[:, None]); t = ss(.0, .004, .040 - np.abs(np.abs(P[:, 1]) - .115)); C = mix(C, (.62 + .5 * g)[:, None] * rgb('e8e8e8') * (1 - .5 * scr)[:, None], t[:, None]); return C, M, 1 - t      # two stripes in team colour
    solid(And(deck, lambda P: np.abs(P[:, 1]) - hw(P[:, 0]) + .026, k=.002), 'deck', 3000, (-.9, -.28, -.08), (.92, .28, .18), .0075, hook=dk); solid(And(Grow(f, .006), lambda P: hw(P[:, 0]) - .034 - np.abs(P[:, 1]), k=.004), 'rail', 1700, (-.92, -.30, -.09), (.94, .30, .2), .0072)
    for s in (1, -1): swirl((.02, 0, .0335 * s), (1, 0, 0), (0, 1, 0), .150, .0175, .55, out=(0, 0, s), turns=1.7, col='8fd0f4')
    for y, l in ((0, .11), (.10, .075), (-.10, .075)): solid(And(bx((-.60 + abs(y) * 1.2, y, -.075), (.075, .006, .075), .004, (0, .5, 0)), lambda P, l=l: -.03 - l - P[:, 2], k=.004), 'gold', 90, (-.75, y - .04, -.20), (-.38, y + .04, .02), .006, line=.5)
    return close('QBoard')
PARTS = dict(QHead=head, QHairA=hair1, QHairB=hair2, QChest=chest, QPelvis=pelvis, QArm=arm, QFore=fore, QHand=hand, QThigh=thigh, QShin=shin, QFoot=foot, QBoard=board); TWICE = ('QArm', 'QFore', 'QHand', 'QThigh', 'QShin', 'QFoot')
if __name__ == '__main__':
    made = {n: f() for n, f in PARTS.items()}
    for i, o in enumerate(made.values()): o.location = (i * .7, 0, 0)
    print('AQUA TRIS', sum(len(o.data.polygons) * (2 if n in TWICE else 1) for n, o in made.items())); export()

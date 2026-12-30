# blender -b --factory-startup -t 4 -P m_frost.py -- [preview.png]
# Sculpts the ice sorceress with the tools of m_hero.py, and everything she makes out of ice: spears, icicles, wall crystals, the block round a frozen hero.
# Joints sit at the origin, she faces +X, limbs, cloth and the braid hang down -Z. The near arm is made of ice, so it is a part of its own; the other limbs are modelled on the right side only.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import m_hero as H
from m_hero import *
PAINT.update({
    'skin': ('c3cdd3', '8d98a8', 'e6eef0', .42, 0, .16, .12), 'leatherk': ('262a32', '0a0b0e', '636c77', .5, 0, .45, .7), 'hair': ('d3dcde', '6f7e88', 'ffffff', .5, 0, .35, .35), 'lips': ('4f3646', '22161f', '8c6474', .3, 0, .2, .2),
    'dark': ('2b2f36', '0c0e12', '6d747d', .55, 0, .45, .6), 'silver': ('7f8a8f', '262c31', 'eef4f4', .28, 1, .35, 1.0), 'pelt': ('c9d2d3', '707b80', 'ffffff', .9, 0, .4, .4),
    'ice': ('a9dedb', '3f8088', 'f4ffff', .10, 2.30, .55, .9), 'deep': ('5fb0b0', '1f5560', 'd9fbf8', .12, 2.24, .6, .8), 'light': ('d8fff8', 'a6f0e6', 'ffffff', .1, 3.6, .05, 0)})
def solid(f, m, tris, *a, face=False, **k): return H.solid(f, m, tris * (1 if face else .42), *a, **k)
def fur(src, count, *a, **k): return H.fur(src, count * (1 if HI else .55), *a, **k)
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
def strand(pts, w, m='hair', flat=.30, up=(0, 1, 0), team=False, sides=4, **kw):
    w *= 1.35
    n = len(pts); r = [w * x for x in np.interp(np.linspace(0, 1, n), (0, .25, .6, 1), (.75, 1, .8, .08))]; return tube(pts, r, m, sides, flat, up=up, line=.6, team=team, **kw)

# ---- head: origin at the top of the neck
HS = 1.0
def face_f():
    cran = ell((-.014, 0, .205), (.124, .103, .124)); jaw = U(rc((.026, 0, .130), (.084, 0, .056), .074, .018), Mir(rc((-.014, .059, .130), (.070, .010, .052), .025, .014)), k=.05); cheek = Mir(ell((.066, .050, .132), (.036, .027, .026), rot=(0, -.3, -.5))); fr = ell((.046, 0, .212), (.072, .076, .070))
    brow = Mir(rc((.106, .016, .186), (.080, .070, .203), .009, .007)); nose = U(rc((.108, 0, .176), (.1285, 0, .132), .0062, .0072), ell((.1255, 0, .1275), (.0098, .0098, .0078)), k=.010); chin = ell((.090, 0, .052), (.018, .019, .017))
    f = U(U(cran, jaw, fr, k=.04), cheek, chin, k=.024); f = U(f, brow, nose, k=.014); sock = Mir(ell((.108, .040, .160), (.021, .025, .0145), rot=(.12, .12, .42))); lipU = Mir(ell((.1050, .0085, .0960), (.0085, .0150, .0048), rot=(.14, 0, .30))); lipL = ell((.1035, 0, .0868), (.0095, .0170, .0066)); neck = rc((-.030, 0, -.05), (-.016, 0, .10), .044, .044)
    return U(U(Cut(f, sock, k=.010), lipU, lipL, k=.005), neck, k=.02), sock, U(lipU, lipL)
def head():
    f, sock, lips = face_f(); mouth = lambda P: np.exp(-((P[:, 2] - .0912 - .05 * np.abs(P[:, 1])) / .0016) ** 2) * (np.abs(P[:, 1]) < .0205) * ss(.08, .095, P[:, 0]) * .0035; g = lambda P: f(P) + mouth(P)
    def coat(C, M, P, N):
        C = mix(C, rgb('c98f98'), (ss(.030, .0, ln((P - A(.08, .052, .118)) * A(1, 1, 1.3))) * .30 + ss(.030, .0, ln((P - A(.08, -.052, .118)) * A(1, 1, 1.3))) * .30)[:, None]); s = ss(.013, -.002, sock(P)); C = mix(C, rgb('57506b'), (s * .72)[:, None]); wing = Mir(rc((.098, .056, .168), (.066, .088, .186), .0055, .0008))(P); C = mix(C, rgb('1b1826'), ss(.003, -.0015, wing)[:, None])
        l = ss(.0016, -.0008, lips(P)) * (P[:, 0] > .08); C = mix(C, rgb('7a4660'), (l * .92)[:, None]); C = C * mix(1, .35, np.clip(mouth(P) * 280, 0, 1))[:, None]; M = M.copy(); M[:, 0] = mix(M[:, 0], .20, l)
        fz = ss(.10, -.02, P[:, 2] + .9 * P[:, 0] + .9 * P[:, 1] + (fbm(P, 30, 4) - .5) * .16); C = mix(C, rgb('c4f0ec'), (fz * .8)[:, None]); return C, M          # frost creeps up from the arm of ice
    solid(g, 'skin', 1150, (-.0, -.12, .01), (.17, .12, .30), .0030, face=True, hook=coat, hide=[lambda P: smin(P[:, 0] - .045, P[:, 2] - .035, 0)]); solid(g, 'skin', 260, (-.17, -.15, -.10), (.17, .15, .36), .0060, hook=coat, hide=[lambda P: -smin(P[:, 0] - .045, P[:, 2] - .035, 0), Neg(lambda P: ell((-.02, 0, .25), (.12, .11, .11))(P) * -1)])          # the face gets most of the triangles
    def eye(s):
        c = A(.1005, s * .0395, .1605); fw = unit(A(1, s * .34, 0))
        def look(C, M, P, N): q = P - A(.119, s * .0400, .1610); r = np.sqrt((q[:, 1] * 1.0) ** 2 + q[:, 2] ** 2); c1 = mix(rgb('f4fffd'), rgb('63e6d8'), ss(.003, .0085, r)[:, None]); c1 = mix(c1, rgb('2b6f78'), ss(.0085, .0120, r)[:, None]); return mix(c1, rgb('0d2a30'), ss(.0030, .0022, np.abs(q[:, 1]) + .22 * np.abs(q[:, 2]))[:, None]), np.stack([M[:, 0] * 0 + .12, 2 + 2.3 * ss(.0125, .0080, r) + .35], 1)
        solid(ell(tuple(c), (.0180, .0215, .0118), rot=(s * .12, .1, s * .40)), 'light', 150, c - .035, c + .035, .0026, line=0, hook=look)
        lid = [(.1130, s * .0165, .1605), (.1165, s * .030, .1700), (.1095, s * .047, .1735), (.0935, s * .064, .1700)]; tube(lid, [.0018, .0034, .0036, .0012], 'black', 5, .8, line=0); tube([lid[-1], (.082, s * .077, .1790)], [.0026, .0005], 'black', 5, .8, line=0)
        tube([(.1175, s * .0150, .1890), (.1105, s * .040, .2010), (.0830, s * .076, .2110)], [.0026, .0042, .0008], 'hair', 5, .6, line=0, hook=lambda C, M, P, N: (C * .66, M))
    eye(1); eye(-1)
    # hair: a combed cap with a peak on the forehead, drawn back to the root of the braid
    comb = lambda P: np.sin(np.abs(np.arctan2(P[:, 1], P[:, 2] - .19)) * 19 + P[:, 0] * 14 + 3 * vn(P, 9, 2)); cap = lambda P: ell((-.020, 0, .212), (.140, .121, .134))(P) - .0045 * comb(P); hair_ = lambda C, M, P, N: (C * (.72 + .40 * (comb(P) * .5 + .5))[:, None], M)
    solid(And(cap, lambda P: P[:, 0] - .030 - 1.5 * (P[:, 2] - .212 + .50 * np.abs(P[:, 1])), lambda P: .075 - P[:, 2] + .8 * np.maximum(0, P[:, 0] + .04), k=.010), 'hair', 900, (-.2, -.16, .02), (.16, .16, .38), .005, hide=[Grow(f, -.006)], hook=hair_)
    solid(ell((-.140, 0, .222), (.048, .054, .058)), 'hair', 120, (-.2, -.08, .14), (-.06, .08, .31), .007)
    for s in (-1, 1):                                                             # locks that frame the face, some already stiff with ice
        for i, (p, w) in enumerate((([(.086, .018, .302), (.098, .056, .276), (.070, .096, .232), (.036, .114, .165), (.024, .114, .085), (.038, .106, .0), (.032, .110, -.085)], .027), ([(.050, .055, .305), (.050, .100, .255), (.020, .119, .190), (-.002, .118, .110), (-.004, .110, .030), (.008, .112, -.050)], .031), ([(.010, .080, .295), (.010, .116, .235), (-.014, .123, .160), (-.026, .116, .080), (-.018, .110, .005)], .033), ([(-.045, .088, .270), (-.055, .119, .200), (-.066, .112, .120), (-.075, .098, .045)], .034))):
            strand([(x, s * y, z) for x, y, z in p], w, flat=.30, up=((-.8, s, 0) if i == 0 else (.3, s, 0)), hook=lambda C, M, P, N, i=i: (mix(C * (.70 + .42 * fbm(P * A(4, 4, .5), 30, 2 + i))[:, None], rgb('bdeeea'), ss(.05, -.07, P[:, 2])[:, None] * .7), M))
    strand([(.090, -.008, .302), (.124, -.030, .272), (.127, -.056, .232), (.108, -.080, .180), (.094, -.090, .128)], .017)
    # the crown: icicles that grow out of her head, high behind, none like its neighbour
    band_ = And(Grow(ell((-.022, 0, .212), (.146, .126, .136)), .004), lambda P: np.abs((P - A(-.01, 0, .262)) @ unit(A(-.42, 0, 1))) - .0105, k=.004); solid(band_, 'silver', 420, (-.2, -.17, .16), (.18, .17, .38), .0052)
    for i, (a, l, t) in enumerate(((0, .165, .10), (.40, .115, .14), (-.42, .135, .15), (.82, .215, .24), (-.80, .185, .22), (1.26, .150, .34), (-1.22, .245, .34), (1.72, .235, .40), (-1.68, .160, .42), (2.25, .165, .46), (-2.2, .210, .44))):
        c = A(-.018 + math.cos(a) * .137, math.sin(a) * .119, .262 + .42 * (math.cos(a) * .137)); v = unit(A(math.cos(a) * t - .16, math.sin(a) * t * 1.15, 1)); crystal(c - v * .015, c + v * l, .0195 + .010 * (l > .18), 5, seed=40 + i, girth=.30, m='ice')
    crystal((.112, 0, .300), (.150, 0, .312), .020, 6, 'light', seed=39, girth=.35, line=0); return close('FrHead')

def braid():
    """Three strands plaited together, freezing towards the end."""
    L = .98; n = 9
    for k in range(3):
        t = np.linspace(0, 1, 60 if HI else 27); ph = t * n * math.pi * .66 + k * math.tau / 3; w = .034 * (1 - .52 * t) * (1 + .18 * np.sin(t * 9)); pts = np.stack([np.sin(2 * ph) * w * .42, np.sin(ph) * w * .95, -t * L * .93], 1); r = .031 * (1 - .50 * t) * (.55 + .45 * ss(0, .06, t)); tube(pts, r, 'hair', 4, .78, up=(1, 0, 0), line=.7, hook=lambda C, M, P, N: (mix(C, rgb('aeeae4'), ss(-.55, -.95, P[:, 2])[:, None]) * (.78 + .25 * fbm(P * A(3, 3, .6), 40, 2))[:, None], np.stack([M[:, 0] * (1 - .6 * ss(-.55, -.9, P[:, 2])), 2.18 * (P[:, 2] < -.62)], 1)))
    for z, r in ((-.02, .046), (-.50, .036)): solid(tor((0, 0, z), r, .010, sq=(.85, 1, 1)), 'silver', 150, (-.07, -.07, z - .03), (.07, .07, z + .03), .005)
    g = np.random.default_rng(3)
    for i in range(7): z = -.60 - i * .052; a = i * 2.4; v = unit(A(math.cos(a), math.sin(a), -.9)); c = A(0, 0, z); crystal(c, c + v * (.055 + .035 * g.random()), .011 + .004 * g.random(), 4, seed=60 + i)
    crystal((0, 0, -.88), (.012, 0, -1.12), .030, 5, seed=71, girth=.35); crystal((0, .01, -.90), (-.03, .05, -1.03), .017, 5, seed=72, girth=.35); crystal((0, -.01, -.88), (.02, -.05, -1.01), .016, 5, seed=73, girth=.35); return close('FrBraid')

# ---- body: chest origin at the waist, shoulders .30 above it
def torso_f():
    rib = ell((.005, 0, .185), (.092, .128, .165)); waist = rc((.0, 0, -.03), (.004, 0, .10), .082, .084); bust = ell((.050, 0, .205), (.066, .112, .060)); sh = Mir(ell((-.008, .140, .292), (.050, .052, .046))); trap = Mir(rc((-.020, .035, .345), (-.012, .13, .312), .040, .036)); neck = rc((-.004, 0, .28), (-.012, 0, .40), .054, .048)
    return U(U(rib, waist, sh, trap, neck, k=.05), bust, k=.045)
def chest():
    b = torso_f(); solid(b, 'dark', 900, (-.16, -.25, -.16), (.18, .25, .44), .006)
    # a boned bodice of dark leather with silver edges, high at the neck
    rib = lambda P: .0035 * np.abs(np.sin(np.arctan2(P[:, 1], P[:, 0]) * 7)); bod = And(lambda P: b(P) - .012 - rib(P), lambda P: P[:, 2] - .262 - .05 * np.abs(P[:, 1]) / .1, lambda P: -.06 - .35 * np.maximum(0, .05 - np.abs(P[:, 1])) * (P[:, 0] > 0) - P[:, 2], k=.006); solid(bod, 'leatherk', 900, (-.17, -.2, -.14), (.19, .2, .33), .006, hide=[Grow(b, .001)])
    solid(And(Grow(b, .021), lambda P: np.abs(P[:, 2] - .262 - .05 * np.abs(P[:, 1]) / .1) - .007, k=.004), 'silver', 380, (-.17, -.22, .2), (.19, .22, .38), .0055, hide=[b]); solid(And(Grow(b, .022), lambda P: np.abs(P[:, 1] - 0) - .006, lambda P: -P[:, 0], lambda P: P[:, 2] - .26, lambda P: -.06 - P[:, 2], k=.003), 'silver', 160, (0, -.03, -.1), (.2, .03, .3), .0055, hide=[b])
    for i in range(4): p, n = on(bod, (.3, 0, .02 + i * .055), (-1, 0, 0)); crystal(p - n * .004, p + n * .020, .012, 6, 'light', seed=80 + i, girth=.4)
    col = Cut(cy((-.012, 0, .372), .071, .052, .006, (0, .12, 0), r2=.088), cy((-.010, 0, .38), .058, .08, .001, (0, .12, 0), r2=.078), lambda P: (P[:, 2] - .36 + .55 * (P[:, 0] - .01)) * -1 if False else 1 + P[:, 0] * 0); front = lambda P: P[:, 0] * .9 + (P[:, 2] - .36) - .055; solid(And(col, front, k=.004), 'dark', 480, (-.13, -.13, .28), (.12, .13, .47), .006); solid(And(Grow(col, .004), lambda P: np.abs(front(P)) - .006, k=.002), 'silver', 220, (-.13, -.13, .28), (.13, .13, .47), .006)
    # mantle: team cloth over the shoulders under a heavy collar of white fur
    mb = lambda P: b(P) - .030 - .008 * np.sin(np.arctan2(P[:, 1], P[:, 0] + .02) * 11 + 4 * vn(P, 6, 3)) * ss(.36, .24, P[:, 2]); hem = lambda P: .205 + .16 * ss(.0, .09, P[:, 0]) * ss(.16, .05, np.abs(P[:, 1])) - .16 * ss(.02, -.08, P[:, 0]) + .024 * (np.abs((P[:, 1] * 21 + P[:, 0] * 9 + 40) % 2 - 1) - .5) - P[:, 2]
    solid(And(mb, hem, lambda P: P[:, 2] - .375, k=.006), 'cloth', 1300, (-.2, -.27, -.02), (.2, .27, .42), .006, team=True, hide=[Grow(b, .002)], hook=lambda C, M, P, N: (mix(C, C * .42, ss(.03, .0, -hem(P))[:, None]), M))
    roll = U(*[rc((-.105 * math.cos(a0) - .006, .175 * math.sin(a0), .335 - .02 * abs(math.sin(a0))), (-.105 * math.cos(a1) - .006, .175 * math.sin(a1), .335 - .02 * abs(math.sin(a1))), .034, .034) for a0, a1 in zip(np.linspace(-1.95, 1.95, 10)[:-1], np.linspace(-1.95, 1.95, 10)[1:])], k=.03); r = solid(roll, 'pelt', 700, (-.2, -.27, .24), (.13, .27, .42), .008, hook=lambda C, M, P, N: (C * (.7 + .4 * fbm(P, 30, 3))[:, None], M))
    fur(r, 330, .085, .0105, lambda p, n: (p[0] * 2.2 + .02, p[1] * 2.2, -.55), None, tip='f2f6f5', root='8b979b', lift=.52, seed=5)
    for s in (-1, 1): p = A(.076, s * .118, .315); solid(cy(tuple(p), .026, .008, .005, (0, 1.2, s * .5)), 'silver', 120, p - .05, p + .05, .005); n = rotm((0, 1.2, s * .5)) @ A(0, 0, 1); crystal(p, p + n * .024, .015, 6, 'light', seed=88, girth=.4)
    tube([(.088, -.105, .305), (.118, -.05, .272), (.124, 0, .262), (.118, .05, .272), (.088, .105, .305)], [.0055] * 5, 'silver', 6, line=.4)
    return close('FrChest')
def pelvis():
    b = U(ell((-.006, 0, .0), (.100, .132, .088)), Mir(ell((-.016, .066, -.050), (.088, .076, .092))), k=.04); solid(b, 'dark', 380, (-.16, -.18, -.18), (.13, .18, .12), .007)
    yoke = And(lambda P: b(P) - .016 - .006 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 12), lambda P: P[:, 2] - .05, lambda P: -.075 + .55 * np.maximum(0, .03 - 0 * P[:, 0]) - P[:, 2], k=.006); solid(yoke, 'cloth', 620, (-.17, -.2, -.15), (.16, .2, .1), .007, team=True, hide=[Grow(b, .002)])
    be = And(Grow(b, .028), lambda P: np.abs(P[:, 2] - .038 + .18 * P[:, 0]) - .021, k=.006); solid(be, 'leatherk', 380, (-.18, -.2, -.05), (.17, .2, .12), .0065, hide=[Grow(b, .01)]); be2 = And(Grow(b, .033), lambda P: np.abs(np.abs(P[:, 2] - .038 + .18 * P[:, 0]) - .021) - .0045, k=.002); solid(be2, 'silver', 520, (-.18, -.2, -.05), (.17, .2, .12), .0055, hide=[Grow(b, .012)])
    p, n = on(be, (.4, 0, .02), (-1, 0, 0)); solid(cy(tuple(p), .040, .010, .006, (0, math.pi / 2, 0), n=6), 'silver', 160, p - .06, p + .06, .005); crystal(p, p + A(.040, 0, 0), .027, 6, 'light', seed=90, girth=.35)
    for i, a in enumerate((-2.3, -1.75, -1.2, 1.2, 1.75, 2.3)): q, n = on(be, (math.cos(a) * .4, math.sin(a) * .4, .036 - .18 * math.cos(a) * .1), (-math.cos(a), -math.sin(a), 0)); rivet(q - n * .002, n, .010, 'silver')
    return close('FrPelvis')

# ---- the arm of ice, broken off at the shoulder and grown again, too big for her
def shell(f, m, tris, lo, hi, seed, h=.0055): return solid(f, m, tris, lo, hi, h, hook=lambda C, M, P, N: (mix(C, rgb('eafffb'), np.clip(np.abs(N @ unit(A(.35, -.55, .75))) ** 2 * .7 + (fbm(P, 9, seed) - .5) * .7, 0, .8)[:, None]), M))
def arm_ice():
    b = U(ell((0, 0, -.010), (.072, .066, .078), cut=.20, n=14, seed=31, k=.002), ell((.004, 0, -.125), (.050, .046, .115), cut=.20, n=14, seed=32, k=.002), k=.010); shell(b, 'ice', 620, (-.11, -.1, -.28), (.11, .1, .1), 1)
    for i, (p, q, r) in enumerate((((-.02, -.02, .03), (-.10, -.075, .235), .034), ((.018, -.03, .035), (-.015, -.115, .185), .027), ((-.04, .005, .02), (-.165, -.01, .150), .026), ((.03, -.025, .01), (.075, -.10, .115), .020), ((-.035, -.03, -.03), (-.135, -.075, .02), .020), ((-.02, -.02, -.10), (-.095, -.05, -.075), .015))): crystal(p, q, r, 5, seed=101 + i, girth=.38)
    crack(b, [(.05, -.05, .02), (.045, -.045, -.05), (.03, -.045, -.12), (.02, -.04, -.19)], .010, 120, 3.2).hook = GL; return close('FrArmI')
def GL(C, M, P, N): l = np.clip((M[:, 1] - 2) * .6 + .2, 0, 1); k = np.clip(C.max(1), 0, 1)[:, None]; return mix(rgb('2f6d74'), rgb('eafffb'), k ** 2), np.stack([np.full(len(P), .2, F), 2 + 1.5 * k[:, 0] ** 2], 1)
def fore_ice():
    b = U(ell((.004, 0, -.075), (.056, .052, .105), cut=.20, n=14, seed=34, k=.002), rc((0, 0, -.02), (0, 0, -.225), .038, .044), k=.008); f = Disp(b, 14, .008, 3); shell(f, 'ice', 620, (-.09, -.09, -.29), (.1, .09, .07), 2)
    for i, (p, q, r) in enumerate((((-.02, 0, .0), (-.115, -.005, .115), .026), ((-.025, -.02, -.07), (-.115, -.045, .015), .021), ((-.02, .02, -.13), (-.10, .035, -.065), .018), ((.02, -.03, -.05), (.055, -.09, .03), .015), ((-.02, -.02, -.18), (-.085, -.03, -.13), .015))): crystal(p, q, r, 5, seed=111 + i, girth=.38)
    crack(b, [(.045, -.035, .0), (.04, -.045, -.07), (.035, -.03, -.14), (.03, -.03, -.20)], .009, 121, 3.2).hook = GL; return close('FrForeI')
def hand_f(k=1, cut=.16):
    """Open hand along +X, palm down towards -Z... the thumb points to -Y side of the body when it hangs."""
    f = [U(ell((.058, 0, 0), (.062, .026, .054), cut=cut, n=14, seed=41, k=.004), rc((-.02, 0, 0), (.04, 0, 0), .030, .034), k=.02)]; tips = []
    for i in range(4): z = .040 - i * .027; s = .020 * (1.5 - i); L = (.9, 1.05, 1, .8)[i]; a, b_, c = (.100, 0, z), (.100 + .048 * L, -.004, z + s * .35), (.100 + .085 * L, .010, z + s * .6); f += [rc(a, b_, .0150 * k, .0135 * k), rc(b_, c, .0130 * k, .0095 * k)]; tips.append((b_, c))
    a, b_, c = (.020, .012, .040), (.062, .022, .078), (.098, .030, .090); f += [rc(a, b_, .019 * k, .015 * k), rc(b_, c, .015 * k, .010 * k)]; tips.append((b_, c)); return U(*f, k=.010), tips
def hand_ice():
    f, tips = hand_f(1.12, .2); shell(At(f, s=1.18), 'ice', 1000, (-.06, -.07, -.1), (.27, .08, .14), 3, .0042)
    for i, (p, q) in enumerate(tips): p, q = np.array(p, F) * 1.18, np.array(q, F) * 1.18; v = unit(q - p); crystal(q - v * .012, q + v * .066, .0128, 5, seed=130 + i, girth=.25)
    for i in range(3): crystal((.045 + i * .028, -.012, .025 - i * .025), (.02 + i * .026, -.075, .035 - i * .030), .013, 5, seed=136 + i, girth=.4)
    return close('FrHandI')
# ---- the living arm: a sleeve of dark cloth, a silver bracer, fingers with silver claws
def arm():
    b = U(ell((0, 0, -.012), (.050, .048, .060)), rc((0, 0, -.03), (0, 0, -.235), .042, .034), k=.03); solid(lambda P: b(P) - .004 * np.sin((P[:, 2] + .4 * P[:, 0]) * 70), 'dark', 420, (-.08, -.08, -.29), (.08, .08, .07), .006); return close('FrArm')
def fore():
    b = rc((0, 0, .005), (0, 0, -.225), .036, .026); solid(b, 'dark', 220, (-.06, -.06, -.27), (.06, .06, .05), .006); br = And(Grow(U(ell((0, 0, -.075), (.041, .040, .09)), b, k=.02), .008), lambda P: np.abs(P[:, 2] + .115) - .085, k=.004); solid(lambda P: br(P) - .0025 * (np.abs(np.sin(P[:, 2] * 48)) > .92), 'silver', 420, (-.08, -.08, -.22), (.08, .08, 0), .0055, hide=[b]); crystal((.035, 0, -.11), (.068, 0, -.11), .015, 6, 'light', seed=140, girth=.35)
    flare = lambda P: np.abs(np.sqrt(P[:, 0] ** 2 + P[:, 1] ** 2) - (.046 + .28 * np.maximum(0, .02 - P[:, 2]) * ss(.05, -.05, P[:, 0]))) - .005; hem = lambda P: P[:, 2] - .035; low = lambda P: -.065 - .16 * ss(.03, -.06, P[:, 0]) - P[:, 2]; solid(And(flare, hem, low, k=.004), 'cloth', 620, (-.16, -.13, -.25), (.12, .13, .06), .0065, team=True, hook=lambda C, M, P, N: (mix(C, C * .42, ss(.03, 0, -low(P))[:, None]), M)); return close('FrFore')
def hand():
    f, tips = hand_f(.92, .06); solid(f, 'skin', 760, (-.06, -.06, -.09), (.22, .07, .12), .0040, hook=lambda C, M, P, N: (mix(C, rgb('2b2f36'), ss(.045, .02, P[:, 0])[:, None]), M))
    for i, (p, q) in enumerate(tips): p, q = np.array(p, F), np.array(q, F); v = unit(q - p); tube([q - v * .012, q + v * .012, q + v * .038], [.0118, .0098, .0015], 'silver', 6, line=.5)
    return close('FrHand')

# ---- legs: dark leggings, high boots with a fur edge
def thigh(): b = U(ell((-.004, 0, -.03), (.078, .068, .085)), rc((0, 0, -.04), (.006, 0, -.36), .066, .044), k=.04); solid(b, 'dark', 420, (-.12, -.1, -.43), (.1, .1, .08), .008); return close('FrThigh')
def shin():
    b = U(ell((-.016, 0, -.095), (.050, .044, .10)), rc((0, 0, 0), (-.004, 0, -.37), .045, .030), k=.03); solid(b, 'leatherk', 420, (-.1, -.08, -.42), (.08, .08, .07), .007); cuff = And(Grow(b, .016), lambda P: np.abs(P[:, 2] + .035 - .25 * np.maximum(0, P[:, 0])) - .020, k=.006); c = solid(cuff, 'pelt', 150, (-.1, -.1, -.1), (.1, .1, .05), .008); fur(c, 60, .055, .0115, lambda p, n: (p[0] * 5, p[1] * 5, -.8), None, tip='f2f6f5', root='8b979b', lift=.4)
    g = And(Grow(b, .009), lambda P: -P[:, 0] - .0 + .010, lambda P: P[:, 2] + .085, lambda P: -.325 - P[:, 2], lambda P: np.abs(P[:, 1]) - .038 - .06 * np.minimum(0, P[:, 2] + .15), k=.004); solid(g, 'silver', 260, (0, -.07, -.36), (.09, .07, -.05), .006, hide=[b])
    for i in range(3): z = -.12 - i * .085; crystal((.030, 0, z), (.070 - .008 * i, 0, z + .045), .012, 4, seed=150 + i, girth=.4)
    return close('FrShin')
def foot():                                                                     # ankle at the origin, the ground .10 below it
    b = U(rc((0, 0, .01), (.004, 0, -.045), .034, .034), rc((-.012, 0, -.055), (.095, 0, -.076), .034, .020), k=.03); sole = bx((.045, 0, -.094), (.080, .028, .006), .004); heel = cy((-.030, 0, -.075), .016, .025, .003, r2=.026); f = And(U(b, k=0), lambda P: -P[:, 2] - .092, k=.004); solid(U(f, heel, k=.012), 'leatherk', 420, (-.08, -.06, -.12), (.16, .06, .06), .0055); solid(sole, 'black', 80, (-.06, -.05, -.11), (.15, .05, -.07), .006); tube([(.095, 0, -.075), (.128, 0, -.078), (.160, 0, -.066)], [.0225, .016, .002], 'silver', 6, line=.5); return close('FrFoot')

# ---- cloth
def panel(name, L, W0, W1, seed, curve, rip=.14, folds=.016, nu=11, nv=9, team=True, m='cloth', edge=True, wrap=0):
    """Hanging cloth with a torn hem stiff with ice; wrap bends it round the body."""
    g = np.random.default_rng(seed); cut = g.random(40)
    def pos(u, v):
        t = u * 8; i = np.floor(t).astype(int); fr = t - i; e = 1 - rip * (cut[i] * (1 - fr) + cut[i + 1] * fr) * 2 * (.3 + .7 * np.abs(np.sin(u * 17 + seed))); z = v * e * L; w = mix(W0, W1, v ** .9); y = (u - .5) * w; x = curve(u, v) + folds * np.sin(u * 19 + seed + v * 1.6) * (.25 + v) + .006 * np.sin(v * 13 + u * 7) + wrap * (np.cos((u - .5) * 2.4) - 1) * w; return np.stack([x, y, -z], 1)
    def hook(C, M, P, N):
        d = ss(L * .50, L * .98, -P[:, 2]); C = C * mix(1, .45, d * ss(.35, .62, fbm(P, 15, seed)))[:, None]; fz = ss(L * .72, L, -P[:, 2] + .10 * (fbm(P, 22, seed + 2) - .5)); al = np.clip(fz * .85, 0, 1) if team else np.ones(len(P), F); return mix(C, rgb('dff6f3'), (fz * .8)[:, None]), np.stack([mix(M[:, 0], .35, fz), M[:, 1]], 1), al.astype(F)
    sheet(pos, nu, nv, m, .012, team=team, hook=hook)
    if edge:
        for i in range(edge if edge is not True else 5): u = (i + .5) / 5 + g.normal(0, .04); q = pos(np.array([u]), np.array([.97]))[0]; crystal(q + A(0, 0, .02), q + A(g.normal(0, .015), g.normal(0, .015), -.045 - .05 * g.random()), .0105, 4, seed=seed * 9 + i, girth=.3)
    return close(name)
def cape(): return panel('FrCape', .98, .36, .74, 3, lambda u, v: -.055 * np.sin(u * math.pi) * (1 - v) - .03 * v, .16, .026, 15, 12, wrap=-.10)
def skirtf(): return panel('FrSkirtF', .60, .15, .20, 5, lambda u, v: .02 * np.sin(u * math.pi), .16, .010, 9, 9, edge=3)
def skirtb(): return panel('FrSkirtB', .68, .24, .40, 8, lambda u, v: -.04 * np.sin(u * math.pi), .18, .020, 11, 9, team=False, m='dark', wrap=-.1)
def skirts():                                                                    # at the side, in front of the leg: dark lining with a team edge is too fussy, so plain team cloth
    return panel('FrSkirtS', .66, .20, .32, 12, lambda u, v: .012 * np.sin(u * math.pi), .18, .018, 10, 9)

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
    made = {n: f() for n, f in PARTS.items()}
    for i, o in enumerate(made.values()): o.location = (i * .7, 0, 0)
    for k in range(4): spear(k)
    icicle(); [crystals(k) for k in range(3)]; block(); shard(); print('FROST TRIS', sum(len(o.data.polygons) * (2 if n in TWICE else 1) for n, o in made.items())); export()

# blender -b --factory-startup -t 4 -P m_spindle.py -- [preview.png]          [ONLY=SHead,SHair builds just these]
# Sculpts Spindle the Tech Wiz, his mine, his drill bomb, his spider and its web. The tools (distance fields, paint, wear) are those of m_hero.py.
# Like the devil: every part has its joint at the origin and faces +X, limbs hang down -Z, right side only (the game mirrors the left).
import sys, os, bpy; sys.path[:0] = [os.path.dirname(os.path.abspath(__file__))]; sys.path.append(os.path.join(bpy.utils.resource_path('LOCAL'), 'python', 'lib', 'python%d.%d' % sys.version_info[:2], 'site-packages'))
from m_hero import *
from mathutils import Matrix, Euler
PAINT.update({
    'suit': ('2c2f36', '101216', '596069', .78, 0, .4, .45), 'rubber': ('1d1f24', '08090b', '50565e', .55, 0, .4, .6), 'orange': ('d9741a', '5e2508', 'f3c38c', .40, 0, .35, .75), 'plate': ('a9adb3', '3c4047', 'eceff2', .42, 0, .35, .7),
    'skin': ('edb490', '8f4f3a', 'efc3a2', .55, 0, .15, .25), 'hairw': ('cfd2db', '6f7386', 'fbfcff', .50, 0, .25, .75), 'scarf': ('d4701a', '581f08', 'eba055', .92, 0, .4, .45), 'lens': ('52e6ff', '1296c8', 'd6fbff', .08, 2.75, .05, 0), 'hot': ('ff8a22', 'ff5e10', 'ffc070', .3, 3.0, .05, 0),
    'paint': ('b4b4b4', '3a3a3a', 'dcdcdc', .50, 0, .35, .6), 'gun': ('454b53', '15181c', 'aab2ba', .40, 1, .35, .9), 'silk': ('dfe6e8', '8fa0a6', 'ffffff', .45, 0, .2, .3), 'dim': ('101215', '050607', '2a2e33', .35, 0, .2, .3)})
def close(name, k=1):
    """k = a last change of size round the joint."""
    import m_hero; o = m_hero.close(name)
    if k != 1: o.data.transform(Matrix.Scale(k, 4)); o.data.update()
    return o
def zone(f, d, *r, k=.005): return And(Grow(f, d), *r, k=k)                       # a plate or cloth lying d above the surface f, bounded by r
def above(a, sx=0, sy=0): return lambda P: a + sx * P[:, 0] + sy * np.abs(P[:, 1]) - P[:, 2]
def below(a, sx=0, sy=0): return lambda P: P[:, 2] - a - sx * P[:, 0] - sy * np.abs(P[:, 1])
def creases(f, fr, am, z0, z1, s=0): return lambda P: f(P) - am * np.sin(P[:, 2] * fr + 5 * vn(P, 9, s)) * ss(z0, z0 + .03, P[:, 2]) * ss(z1, z1 - .03, P[:, 2])
def slab(c, h, r, rot=(0, 0, 0)):                                                 # box with really round corners
    R = rotm(rot); C, H = A(*c), A(*h) - r
    def f(P): q = np.abs((P - C) @ R) - H; return ln(np.maximum(q, 0)) + np.minimum(q.max(1), 0) - r
    return f

# ---- body
def chest_f():
    rib = ell((.0, 0, .235), (.132, .172, .165), cut=.03, seed=11); waist = rc((0, 0, -.02), (.0, 0, .12), .118, .118); sh = Mir(ell((-.005, .175, .325), (.080, .080, .072))); neck = rc((.0, 0, .33), (.03, 0, .44), .085, .068)
    return U(rib, waist, sh, neck, k=.05)
def chest():
    b = chest_f(); j = creases(b, 95, .004, -.02, .16, 3); zip_ = lambda P: j(P) + .006 * np.exp(-(P[:, 1] / .006) ** 2) * ss(.02, .06, P[:, 0]); solid(zip_, 'suit', 1500, (-.2, -.28, -.15), (.2, .28, .52), .0065)
    st = Mir(And(Grow(b, .020), lambda P: np.abs(P[:, 1] - .098 - .10 * np.maximum(0, .22 - P[:, 2])) - .024, above(.04), lambda P: .02 - P[:, 0] - 2 * np.maximum(0, P[:, 2] - .30), k=.006)); solid(st, 'orange', 620, (-.22, -.26, -.05), (.22, .26, .45), .006, hide=[b])          # the straps of the pack
    for s in (-1, 1): p, n = on(st, (.5, s * .108, .17), (-1, 0, 0)); solid(bx(p + n * .004, (.010, .032, .022), .006), 'gun', 90, p - .06, p + .06, .005)
    for s in (-1, 1): p, n = on(b, (.5, s * .055, .075), (-1, 0, 0)); solid(slab(p + n * .002, (.022, .036, .040), .012), 'rubber', 120, p - .08, p + .08, .006, hide=[b])          # pockets
    return close('SChest')
def scarf():
    b = chest_f(); fold = lambda P: .0045 * np.sin((P[:, 2] * 1.1 + .35 * np.abs(P[:, 1]) - .25 * P[:, 0]) * 105 + 5 * vn(P, 8, 4)); hem = lambda P: np.where(P[:, 0] > .0, .145 + 1.12 * np.abs(P[:, 1]) + .8 * np.maximum(0, .10 - P[:, 0]), .345) + .012 * (fbm(P, 22, 6) - .5) - P[:, 2]
    roll = lambda P: tor((.018, 0, .405), .118, .056, (0, .16, 0), sq=(1.08, 1.12, 1.12))(P) - .0075 * np.sin(np.arctan2(P[:, 1], P[:, 0] - .02) * 2 + P[:, 2] * 62 + 3 * vn(P, 8, 2)); drape = lambda P: smax(b(P) - .034 - fold(P), hem(P), .008); f = U(roll, And(drape, below(.44)), k=.022)
    solid(Cut(f, rc((.02, 0, .36), (.04, 0, .56), .078, .092), k=.012), 'scarf', 1700, (-.24, -.30, .08), (.28, .30, .54), .006, hide=[Grow(b, .004)]); knot = ell((-.125, -.085, .385), (.045, .050, .042), cut=.08, seed=4); solid(knot, 'scarf', 160, (-.2, -.16, .3), (-.05, .0, .46), .006)
    return close('SScarf')
def scarft():                                                                    # the loose end, flutters behind him
    return rag('SScarfT', .30, .10, .135, 6, lambda u, v: .012 * np.sin(u * math.pi), .14, .012, 8, 8)
def pelvis():
    b = U(ell((0, 0, .0), (.125, .150, .095), cut=.04, seed=21), Mir(ell((-.005, .078, -.055), (.100, .080, .085))), rc((0, 0, 0), (0, 0, .07), .118, .116), k=.04); solid(creases(b, 80, .004, -.12, .03, 5), 'suit', 520, (-.2, -.23, -.17), (.2, .23, .13), .007)
    be = And(Grow(b, .022), lambda P: np.abs(P[:, 2] - .052) - .026, k=.006); solid(be, 'rubber', 340, (-.2, -.22, -.02), (.22, .22, .13), .006, hide=[b]); p, n = on(be, (.4, 0, .052), (-1, 0, 0)); solid(Cut(slab(p + A(.004, 0, 0), (.014, .052, .040), .010), slab(p + A(.020, 0, 0), (.012, .030, .020), .006)), 'plate', 200, p - .08, p + .08, .005)
    for s in (-1, 1):
        solid(slab((.045, s * .165, .015), (.048, .026, .052), .012, (0, 0, s * .15)), 'paint', 200, (-.03, s * .165 - .06, -.06), (.12, s * .165 + .06, .09), .006, team=True); solid(slab((.045, s * .172, .046), (.052, .028, .018), .008, (0, 0, s * .15)), 'rubber', 90, (-.03, s * .17 - .06, .0), (.12, s * .17 + .06, .09), .006)
        solid(slab((-.075, s * .150, .010), (.040, .030, .050), .012, (0, 0, -s * .5)), 'rubber', 150, (-.16, s * .15 - .08, -.06), (.0, s * .15 + .08, .09), .006)
    return close('SPelvis')
def pack():
    """The workshop on his back. Origin: where it lies against the shoulder blades."""
    body = slab((-.125, 0, .02), (.115, .185, .215), .060); solid(lambda P: body(P) + .007 * np.exp(-((P[:, 2] - .055) / .007) ** 2), 'suit', 900, (-.30, -.24, -.25), (.03, .24, .29), .008)
    cage = And(Grow(body, .014), Neg(Grow(body, -.03)), lambda P: smin(smin(np.abs(np.abs(P[:, 1]) - .125) - .024, np.abs(P[:, 2] - .165) - .022, 0), np.abs(P[:, 2] + .125) - .022, 0), k=.005); solid(cage, 'orange', 1300, (-.32, -.24, -.27), (.03, .24, .30), .0065, hide=[body])
    solid(slab((-.235, 0, .015), (.030, .098, .100), .020), 'gun', 420, (-.29, -.13, -.11), (-.18, .13, .14), .006); solid(slab((-.262, 0, .045), (.010, .070, .040), .010), 'lens', 90, (-.29, -.09, -.01), (-.23, .09, .10), .006, line=0, hook=lambda C, M, P, N: (mix(rgb('0a3a52'), rgb('5cecff'), (ss(.012, .004, np.abs(((P[:, 1] * .5 + P[:, 2]) * 28) % 1 - .5) * .036) * .75 + .12)[:, None]), M * 0 + A(.15, 2.5)))
    for y in (-.055, 0, .055): solid(cy((-.264, y, -.048), .014, .010, .003, X), 'hot' if y else 'lens', 40, (-.29, y - .03, -.08), (-.24, y + .03, -.02), .005, line=0)
    for s in (-1, 1):                                                            # side pods with the team's plates, a gas bottle under the far one
        solid(slab((-.115, s * .200, -.045), (.075, .042, .105), .024), 'rubber', 300, (-.21, s * .2 - .06, -.17), (-.02, s * .2 + .06, .08), .007, hide=[body]); solid(slab((-.115, s * .236, -.045), (.056, .014, .080), .010), 'paint', 150, (-.19, s * .236 - .03, -.14), (-.04, s * .236 + .03, .05), .006, team=True)
        solid(cy((-.115, s * .185, .130), .044, .075, .012, (.0, 0, 0)), 'plate', 200, (-.18, s * .185 - .06, .03), (-.05, s * .185 + .06, .23), .006, hide=[body]); solid(cy((-.115, s * .185, .213), .026, .016, .006), 'gun', 60, (-.16, s * .185 - .04, .18), (-.07, s * .185 + .04, .24), .005)
    solid(U(rc((-.10, -.065, .235), (-.10, -.050, .275), .015, .015), rc((-.10, -.050, .275), (-.10, .050, .275), .015, .015), rc((-.10, .050, .275), (-.10, .065, .235), .015, .015), k=.01), 'rubber', 160, (-.13, -.1, .2), (-.07, .1, .31), .006); solid(cy((-.150, .125, .232), .030, .022, .008), 'gun', 90, (-.2, .08, .19), (-.1, .17, .27), .005)
    for z in (.10, .02): tube([(-.02, -.18, z), (-.03, -.235, z - .02), (-.10, -.245, z + .05 - .1 * (z < .05)), (-.15, -.19, z + .07 - .1 * (z < .05))], [.011] * 4, 'rubber', 5)
    return close('SPack', 1.16)
def ant():
    for i in range(3): solid(tor((0, 0, .012 + i * .016), .016, .007), 'gun', 50, (-.04, -.04, i * .016 - .01), (.04, .04, .035 + i * .016), .0045)
    tube([(0, 0, .0), (0, 0, .12), (0, 0, .25)], [.0095, .0080, .0060], 'gun', 5); solid(cy((0, 0, .245), .014, .012, .004), 'rubber', 40, (-.03, -.03, .22), (.03, .03, .27), .005); solid(ell((0, 0, .278), (.031, .031, .031)), 'hot', 110, (-.05, -.05, .23), (.05, .05, .33), .006, line=.6); return close('SAnt')

# ---- head
EY, EZ, EX = .090, .214, .156
def face_f():
    sk = ell((.02, 0, .235), (.172, .168, .180)); jaw = ell((.055, 0, .115), (.128, .118, .088)); chin = ell((.135, 0, .062), (.045, .050, .034)); cheek = Mir(ell((.115, .075, .125), (.060, .050, .050))); nose = ell((.205, 0, .150), (.030, .024, .024)); neck = rc((-.01, 0, -.05), (.0, 0, .10), .070, .075)
    return U(U(sk, jaw, cheek, chin, k=.05), neck, k=.03), nose
def head():
    base, nose = face_f(); f = U(base, nose, k=.018); my = lambda P: P[:, 1]; line = lambda P: P[:, 2] - (.082 + .030 * ss(.0, -.07, P[:, 1]) + .010 * ss(.0, .06, P[:, 1])); wid = lambda P: ss(-.082, -.070, P[:, 1]) * ss(.050, .040, P[:, 1]) * ss(.08, .12, P[:, 0])     # a crooked smirk, higher on the near side
    g = lambda P: f(P) + .010 * np.exp(-(line(P) / .008) ** 2) * wid(P) - .003 * np.exp(-((line(P) + .020) / .010) ** 2) * wid(P)
    def coat(C, M, P, N):
        t = np.clip(np.exp(-(line(P) / .0075) ** 2) * wid(P) * 1.4, 0, 1); C = mix(C, rgb('c9745a'), (np.exp(-ln((P - A(.17, -.10, .125)) * A(1, 1, 1.3)) ** 2 / .0016) * .45 + np.exp(-ln((P - A(.17, .10, .125)) * A(1, 1, 1.3)) ** 2 / .0016) * .45 + np.exp(-ln(P - A(.23, 0, .15)) ** 2 / .0008) * .4)[:, None])
        teeth = ss(-.074, -.064, P[:, 1]) * ss(.0, -.012, P[:, 1]) * ss(.0065, .0035, np.abs(line(P) - .001)) * ss(.08, .12, P[:, 0]); C = mix(C, rgb('3a130f'), t[:, None]); C = mix(C, rgb('f6efe4'), teeth[:, None]); smut = ss(.60, .74, fbm(P, 13, 9)) * .45 * ss(.09, .14, P[:, 2] + .3 * np.abs(P[:, 1])); return mix(C, rgb('4a3a34'), smut[:, None]), M
    solid(g, 'skin', 1500, (-.2, -.22, -.10), (.27, .22, .45), .0050, hook=coat)
    R0 = lambda s: (0, math.pi / 2, s * .36)
    band_ = And(Grow(base, .016), lambda P: np.abs(P[:, 2] - EZ - .06 * np.minimum(0, P[:, 0])) - .030, pl((1, 0, 0), .12), k=.005); solid(band_, 'rubber', 420, (-.22, -.24, .12), (.27, .24, .32), .006, hide=[base])
    mask = U(And(Grow(base, .036), lambda P: np.abs(P[:, 2] - EZ) - .070 + .35 * np.abs(P[:, 1]) * ss(.09, .16, np.abs(P[:, 1])), pl((-1, 0, 0), -.075), k=.012), *[cy((EX, s * EY, EZ), .094, .046, .012, R0(s)) for s in (-1, 1)], k=.012); holes = [cy((EX + .052 * .936, s * (EY + .052 * .352), EZ), .079, .036, .002, R0(s)) for s in (-1, 1)]; solid(Cut(mask, *holes, k=.004), 'gun', 1000, (.0, -.24, .10), (.30, .24, .34), .0055, hide=[base])
    for s in (-1, 1):
        d = A(math.cos(.36), s * math.sin(.36), 0); c = A(EX, s * EY, EZ); q = c + d * .044; solid(And(tor(tuple(q), .079, .0135, R0(s)), k=0), 'rubber', 260, q - .11, q + .11, .0055); e = c + d * .010; u = np.cross(A(0, 0, 1), d)
        def eye(C, M, P, N, c=c, u=u, s=s): x, z = (P - c) @ u, P[:, 2] - EZ; r = np.sqrt(x * x + z * z); t = ss(.072, .018, r); C = mix(rgb('0b84b8'), rgb('66f0ff'), t[:, None]); hl = ss(.017, .011, np.sqrt((x + .020) ** 2 + (z - .024) ** 2)); ring_ = np.exp(-((r - .050) / .0045) ** 2) * .5; C = mix(C, rgb('0a4d70'), ring_[:, None]); C = mix(C, rgb('f4ffff'), hl[:, None]); return C, np.stack([M[:, 0] * 0 + .06, 2.35 + .75 * t + hl * .8], 1)
        solid(And(ell(tuple(c + d * -.002), (.040, .075, .075), (0, 0, s * .36)), lambda P, d=d, c=c: -((P - c) @ d)), 'lens', 330, c - .10, c + .10, .0055, line=0, hook=eye)
        for a in (.8, 2.35, 3.95, 5.5): w = u * math.cos(a) + A(0, 0, 1) * math.sin(a); rivet(c + d * .046 + w * .079 + d * .011, d, .0075, 'steel')
        hx, hz = -.035, .205; solid(cy((hx, s * .182, hz), .082, .034, .014, X90), 'rubber', 380, (hx - .11, s * .182 - .06, hz - .11), (hx + .11, s * .182 + .06, hz + .11), .006, hide=[base]); solid(tor((hx, s * .214, hz), .060, .0145, X90), 'orange', 330, (hx - .09, s * .214 - .03, hz - .09), (hx + .09, s * .214 + .03, hz + .09), .0055)
        solid(cy((hx, s * .216, hz), .040, .010, .005, X90), 'gun', 110, (hx - .06, s * .216 - .03, hz - .06), (hx + .06, s * .216 + .03, hz + .06), .0055); solid(cy((hx, s * .227, hz), .017, .004, .002, X90), 'lens', 40, (hx - .04, s * .227 - .02, hz - .04), (hx + .04, s * .227 + .02, hz + .04), .005, line=0)
    arch = And(tor((-.035, 0, .235), .200, .017, X90, sq=(.9, 1, 1)), pl((0, 0, -1), -.23)); solid(arch, 'rubber', 260, (-.09, -.24, .2), (.02, .24, .47), .006); tube([(-.02, .215, .15), (.06, .200, .075), (.15, .115, .055)], [.008, .0075, .007], 'rubber', 5); solid(ell((.160, .100, .056), (.020, .015, .014)), 'rubber', 60, (.12, .07, .03), (.2, .13, .08), .005)
    return close('SHead', 1.14)
def hair():
    """Big soft-edged spikes. Each lock is a bent, flattened cone; neighbours meet in deep grooves."""
    base = face_f()[0]; g = np.random.default_rng(5); locks = []; cap = And(Grow(base, .030), lambda P: .285 - .55 * np.maximum(0, -P[:, 0] + .02) - P[:, 2] + .04 * ss(.06, .16, P[:, 0]), k=.02)
    def lock(a, el, L, r, bend=(0, 0, .0), root=None):
        """a: 0 = forward, 90 = near side; el: elevation in degrees."""
        a, el = math.radians(a), math.radians(el); d = np.array((math.cos(a) * math.cos(el), -math.sin(a) * math.cos(el), math.sin(el))); o = np.array((-.005, 0, .285)) + d * (.085, .085, .095) if root is None else np.array(root); p = [o + d * L * t + np.array(bend) * L * t * t for t in np.linspace(0, 1, 6)]; rr = [r * k for k in (.95, 1.0, .86, .62, .33, .035)]
        locks.append(U(*[rc(tuple(p[i]), tuple(p[i + 1]), rr[i], rr[i + 1]) for i in range(5)], k=.02))
    for t in ((12, 34, .24, .090, (.22, -.12, -.42)), (48, 30, .25, .078, (.25, -.05, -.25)), (-38, 34, .25, .078, (.25, .05, -.25)), (25, 66, .25, .098, (.30, -.05, .0)), (100, 24, .22, .080, (-.15, -.1, -.15)), (-98, 24, .22, .080, (-.15, .1, -.15)), (85, 50, .25, .096, (-.12, -.16, .06)), (-82, 50, .25, .096, (-.12, .16, .06)),
              (150, 70, .27, .104, (-.38, -.05, .06)), (-140, 58, .27, .098, (-.32, .08, .04)), (180, 42, .33, .102, (-.30, 0, .10)), (140, 26, .29, .092, (-.28, -.12, .04)), (-140, 26, .29, .092, (-.28, .12, .04)), (180, 8, .29, .096, (-.20, 0, .02)), (150, -8, .20, .082, (-.16, -.03, -.12)), (-150, -8, .20, .082, (-.16, .03, -.12)), (180, -26, .16, .078, (-.10, 0, -.16))): lock(*t)
    f0 = U(cap, *locks, k=.012); groove = lambda P: .0042 * ss(.24, .33, P[:, 2]) * ss(-.24, -.10, P[:, 0]) * np.sin(np.arctan2(P[:, 1], P[:, 2] - .20 + .2 * P[:, 0]) * 34 + 6 * vn(P, 6, 8)); f = Cut(lambda P: f0(P) + groove(P), lambda P: Grow(base, .004)(P), k=0)
    def coat(C, M, P, N): t = ss(.26, .60, P[:, 2] + .25 * np.abs(P[:, 0]))[:, None]; C = C * mix(.80, 1.10, t); return mix(C, C * rgb('c2c9ea') * 1.12, .5 * (1 - t)), M
    solid(f, 'hairw', 3000, (-.55, -.45, .02), (.45, .45, .86), .0068, hook=coat, hide=[Grow(base, .006)]); return close('SHair', 1.14)

# ---- arms
def arm():
    b = U(rc((0, 0, .0), (0, 0, -.21), .066, .056), k=0); solid(creases(b, 105, .0045, -.21, -.06, 2), 'suit', 420, (-.1, -.1, -.3), (.1, .1, .09), .006)
    dome = ell((.0, -.012, -.005), (.108, .098, .104), cut=.03, seed=8); pad = And(Cut(dome, Grow(dome, -.020)), above(-.058, 0, -.25), pl((0, 1, 0), .045), k=.007); solid(pad, 'orange', 700, (-.13, -.14, -.12), (.13, .07, .13), .0055); rim = And(Grow(dome, .006), Neg(Grow(dome, -.024)), lambda P: np.abs(P[:, 2] + .052 - .25 * np.abs(P[:, 1])) - .010, pl((0, 1, 0), .045), k=.004); solid(rim, 'rubber', 260, (-.13, -.14, -.12), (.13, .07, .03), .0055)
    p, n = on(dome, (.03, -.5, .02), (0, 1, 0)); solid(And(Grow(dome, .007), slab((.012, -.10, .015), (.040, .06, .034), .012), k=.003), 'plate', 170, (-.05, -.14, -.05), (.08, -.03, .07), .005, hide=[Grow(dome, -.012)]); rivets(dome, [((x, -.3, z), (0, 1, 0)) for x, z in ((-.062, .0), (.074, .0))], .009)
    solid(And(Grow(b, .014), lambda P: np.abs(P[:, 2] + .132) - .024, k=.005), 'paint', 260, (-.1, -.1, -.17), (.1, .1, -.09), .0055, team=True, hide=[b]); return close('SArm')
def fore():
    sl = rc((0, 0, .0), (0, 0, -.075), .060, .064); solid(And(creases(sl, 120, .004, -.10, .04, 7), above(-.082)), 'suit', 260, (-.09, -.09, -.12), (.09, .09, .08), .006); cuffr = And(Grow(sl, .008), lambda P: np.abs(P[:, 2] + .080) - .012, k=.004); solid(cuffr, 'orange', 150, (-.09, -.09, -.11), (.09, .09, -.05), .0055, hide=[sl])
    sk = rc((0, 0, -.06), (0, 0, -.20), .047, .044); solid(sk, 'skin', 160, (-.07, -.07, -.27), (.07, .07, .0), .006, hide=[And(sl, above(-.075))]); solid(ell((-.045, 0, .0), (.036, .042, .046), cut=.08, seed=3), 'rubber', 130, (-.1, -.06, -.06), (.0, .06, .06), .006)
    cf = Cut(cy((0, 0, -.185), .066, .042, .010, r2=.088), cy((0, 0, -.140), .060, .03, .001, r2=.075)); solid(cf, 'paint', 420, (-.11, -.11, -.25), (.11, .11, -.12), .0055, team=True); solid(tor((0, 0, -.146), .080, .0105), 'rubber', 200, (-.11, -.11, -.17), (.11, .11, -.12), .0055); return close('SFore')
def hand():
    """Glove. Same grip as the devil's hand, so both hold the bazooka alike."""
    palm = U(ell((.066, -.006, 0), (.080, .048, .082), cut=.06, seed=41, k=.014), rc((-.045, 0, 0), (.05, 0, 0), .054, .056), k=.03); f = []
    for i in range(4): z = .066 - i * .043; s = .028 * (1.5 - i) * .5; a, b_, c = (.115, -.018, z * .95), (.170, -.024, z + s * .4), (.203, .012, z + s * .7); f.append(U(rc(a, b_, .030, .028), rc(b_, c, .028, .025), rc(c, (.196, .052, z + s), .025, .021), k=.008))
    f.append(U(rc((.03, .01, -.062), (.088, .036, -.100), .036, .030), rc((.088, .036, -.100), (.122, .070, -.104), .030, .025), k=.01)); g = U(palm, U(*f, k=.003), k=.016); solid(g, 'rubber', 1500, (-.12, -.1, -.16), (.26, .1, .13), .0050)
    k_ = And(Grow(g, .010), pl((0, 1, 0), -.018), slab((.066, -.05, 0), (.044, .05, .060), .014), k=.004); solid(k_, 'orange', 300, (.0, -.1, -.08), (.13, .0, .08), .005, hide=[Grow(g, -.004)])
    for i in range(4): z = (.066 - i * .043) * .97; solid(And(Grow(g, .008), pl((0, 1, 0), -.020), slab((.148, -.04, z), (.018, .05, .0135), .006), k=.003), 'plate', 60, (.12, -.1, z - .03), (.18, .0, z + .03), .0045, hide=[Grow(g, -.004)])
    return close('SHand', 1.10)

# ---- legs
def thigh():
    b = U(ell((0, 0, -.03), (.106, .092, .100)), rc((0, 0, -.05), (.005, 0, -.25), .092, .076), k=.03); solid(creases(b, 75, .0055, -.26, -.03, 6), 'suit', 620, (-.14, -.13, -.36), (.14, .13, .1), .007)
    solid(And(Grow(b, .013), lambda P: np.abs(P[:, 2] + .150 + .15 * P[:, 0]) - .015, k=.004), 'rubber', 200, (-.13, -.13, -.21), (.13, .13, -.1), .006, hide=[b]); solid(slab((-.005, -.098, -.140), (.040, .024, .060), .012), 'orange', 170, (-.06, -.14, -.22), (.05, -.05, -.06), .006); return close('SThigh')
def shin():
    b = U(rc((0, 0, 0), (-.005, 0, -.15), .078, .080), k=0); solid(And(creases(b, 85, .0055, -.17, -.05, 4), above(-.165)), 'suit', 380, (-.12, -.12, -.24), (.12, .12, .09), .007)
    kn = ell((.018, 0, -.012), (.098, .090, .108), cut=.07, seed=9, k=.010); pad = And(Cut(kn, Grow(kn, -.022)), pl((-1, 0, 0), -.012), k=.006); solid(pad, 'orange', 560, (-.03, -.12, -.15), (.14, .12, .12), .0055); solid(And(Grow(kn, .008), slab((.1, 0, .006), (.06, .044, .038), .014), k=.003), 'plate', 160, (.03, -.07, -.06), (.15, .07, .07), .005, hide=[Grow(kn, -.014)]); solid(And(Grow(b, .012), lambda P: np.abs(P[:, 2] + .010) - .015, k=.004), 'rubber', 120, (-.11, -.11, -.05), (.05, .11, .03), .006, hide=[b])
    sh = cy((-.004, 0, -.205), .088, .070, .012, r2=.098); solid(Cut(sh, cy((-.004, 0, -.125), .080, .03, .001)), 'rubber', 420, (-.13, -.13, -.3), (.13, .13, -.11), .0065); solid(And(Grow(sh, .010), lambda P: np.abs(P[:, 2] + .172) - .021, k=.004), 'paint', 260, (-.13, -.13, -.21), (.13, .13, -.13), .006, team=True, hide=[sh]); solid(bx((.02, -.112, -.172), (.022, .008, .017), .004), 'gun', 40, (-.03, -.14, -.21), (.07, -.09, -.13), .005); return close('SShin')
def boot():
    up = U(ell((-.015, 0, -.012), (.100, .092, .078)), ell((.105, 0, -.030), (.118, .098, .066)), k=.05); up = And(up, pl((0, 0, -1), .078), k=.012); toe = lambda P: .070 + .10 * (P[:, 2] + .03) - P[:, 0]; solid(up, 'rubber', 520, (-.15, -.13, -.11), (.25, .13, .10), .006, hide=[And(up, toe)])
    solid(And(Grow(up, .010), toe, k=.008), 'plate', 480, (.02, -.13, -.12), (.26, .13, .08), .0055, hide=[Grow(up, -.004)]); solid(And(Grow(up, .014), lambda P: np.abs(P[:, 0] - .045 - .10 * (P[:, 2] + .03)) - .018, k=.004), 'orange', 280, (-.02, -.13, -.1), (.12, .13, .09), .0055, hide=[up])
    out = lambda P: np.sqrt((np.maximum(np.abs(P[:, 0] - .055) - .085, 0)) ** 2 + P[:, 1] ** 2 * 1.05) - .108; tread = lambda P: smax(smax(out(P), np.abs(P[:, 2] + .083) - .021, .006), -.006 + .0 * P[:, 0] - P[:, 2] * 0 - 1 + 0 * P[:, 1], 0) + .009 * ss(-.090, -.098, P[:, 2]) * (np.sin(P[:, 0] * 120) > .2)
    solid(tread, 'suit', 480, (-.16, -.14, -.12), (.27, .14, -.05), .006); return close('SBoot', 1.12)
def remote():
    """The detonator from the picture: held in the fist, its whip pointing up and forward."""
    b = slab((0, 0, .02), (.030, .034, .085), .012); solid(b, 'gun', 260, (-.05, -.05, -.08), (.05, .05, .12), .005); solid(And(Grow(b, .006), lambda P: np.abs(P[:, 2] - .058) - .013, k=.003), 'orange', 150, (-.05, -.05, .03), (.05, .05, .09), .005, hide=[b]); solid(slab((.006, -.036, .026), (.014, .006, .018), .004), 'lens', 50, (-.03, -.05, 0), (.03, -.02, .05), .004, line=0); solid(cy((.030, 0, .080), .013, .010, .004, X), 'hot', 60, (.0, -.03, .05), (.06, .03, .11), .0045, line=0)
    tube([(0, 0, .10), (0, 0, .16), (0, 0, .215)], [.010, .0085, .0065], 'gun', 5); solid(ell((0, 0, .235), (.024, .024, .024)), 'hot', 90, (-.04, -.04, .2), (.04, .04, .27), .005, line=.5); return close('SRemote')

# ---- his things
def mine():
    """Lies on the ground: origin at the ground, 0.62 wide."""
    b = U(cy((0, 0, .085), .235, .040, .020, r2=.205), cy((0, 0, .130), .150, .025, .015, r2=.115), k=.012); cuts = [bx((math.cos(a) * .24, math.sin(a) * .24, .085), (.05, .022, .06), .004, (0, 0, a)) for a in [i * math.tau / 6 + .52 for i in range(6)]]; solid(Cut(b, *cuts, k=.004), 'gun', 560, (-.3, -.3, 0), (.3, .3, .2), .007)
    solid(And(tor((0, 0, .098), .208, .022, sq=(1, 1, 1.1)), Neg(U(*cuts))), 'orange', 420, (-.3, -.3, .04), (.3, .3, .16), .006, hide=[Grow(b, -.01)])
    for i in range(3):
        a = i * math.tau / 3 + .5; R = (0, 0, a); q = lambda r, z: (math.cos(a) * r, math.sin(a) * r, z); solid(U(rc(q(.20, .085), q(.275, .070), .026, .022), rc(q(.275, .070), q(.300, .014), .020, .014), slab(q(.300, .012), (.036, .030, .012), .008, R), k=.008), 'rubber', 130, A(*q(.25, .05)) - .13, A(*q(.25, .05)) + .13, .006)
    solid(ell((0, 0, .150), (.074, .074, .050)), 'hot', 220, (-.1, -.1, .09), (.1, .1, .22), .006, line=.4); solid(And(tor((0, 0, .155), .078, .012)), 'plate', 220, (-.11, -.11, .13), (.11, .11, .18), .005); [rivet((math.cos(a) * .125, math.sin(a) * .125, .150), (math.cos(a) * .3, math.sin(a) * .3, 1), .011) for a in [i * math.tau / 6 for i in range(6)]]; return close('SMine')
def tip():
    """The cutting head of the drill bomb: turns round its own X, base at the origin."""
    LN = .74
    def auger(P):
        x = P[:, 0]; r = np.sqrt(P[:, 1] ** 2 + P[:, 2] ** 2); a = np.arctan2(P[:, 2], P[:, 1]) / math.tau; R0 = np.clip(.40 * (LN + .02 - x) / LN, .012, .42) ** .9; t = 2 * (x / .33 - a); w = np.abs(t - np.round(t)) * .165; blade = np.maximum(w - (.010 + .045 * np.clip((R0 - r) / np.maximum(R0, .05), 0, 1)), r - R0 - .045 * np.clip(R0 * 3, .3, 1)); return np.maximum(smin(r - R0 * .72, blade * .7, .025), np.maximum(-x, x - LN)) * .75
    solid(auger, 'steel', 2300, (-.03, -.5, -.5), (LN + .04, .5, .5), .010, hook=lambda C, M, P, N: (mix(C, rgb('d9741a') * (.6 + .6 * fbm(P, 20, 4))[:, None], (ss(.0, .012, np.sqrt(P[:, 1] ** 2 + P[:, 2] ** 2) - np.clip(.40 * (LN + .02 - P[:, 0]) / LN, .012, .42) ** .9 - .005) * ss(LN - .16, LN - .22, P[:, 0]) * (fbm(P, 30, 7) < .60))[:, None]), M)); return close('SDrillTip')
def drillbody():
    """The bomb behind it, with his goggles looking out. Origin at the base of the cutting head, tail towards -X."""
    b = U(cy((-.05, 0, 0), .405, .050, .022, X), ell((-.30, 0, 0), (.38, .385, .385), cut=.03, seed=6), k=.03); b = And(b, pl((1, 0, 0), .0)); solid(Line(b, lambda P: P[:, 0] + .22, .008, .010), 'suit', 1300, (-.72, -.44, -.44), (.03, .44, .44), .010)
    solid(And(Grow(cy((-.055, 0, 0), .405, .034, .016, X), .012), k=0), 'orange', 620, (-.13, -.46, -.46), (.02, .46, .46), .009, hide=[Grow(b, -.01)]); solid(And(Grow(b, .016), lambda P: np.abs(P[:, 0] + .47) - .030, k=.005), 'orange', 480, (-.55, -.4, -.4), (-.4, .4, .4), .008, hide=[b]); solid(And(Grow(b, .013), lambda P: np.abs(P[:, 0] + .325) - .060, lambda P: np.abs(P[:, 2] + .10) - .07, k=.005), 'paint', 380, (-.42, -.43, -.2), (-.24, .43, .0), .008, team=True, hide=[b])
    for a in [i * math.tau / 10 for i in range(10)]: rivet((-.055, math.cos(a) * .418, math.sin(a) * .418), (0, math.cos(a), math.sin(a)), .018)
    for s in (-1, 1):
        c = A(-.215, s * .275, .235); d = unit(A(.62, s * .70, .42)); rx = (0, math.acos(float(d[2])), math.atan2(float(d[1]), float(d[0]))); solid(Cut(cy(tuple(c), .105, .075, .014, rx), cy(tuple(c + d * .085), .078, .04, .002, rx)), 'gun', 420, c - .17, c + .17, .008, hide=[Grow(b, -.02)]); u = unit(np.cross(d, A(0, 0, 1))); w = np.cross(u, d)
        def eye(C, M, P, N, c=c, d=d, u=u, w=w): x, z = (P - c) @ u, (P - c) @ w; r = np.sqrt(x * x + z * z); t = ss(.078, .02, r); return mix(rgb('0b84b8'), rgb('6cf1ff'), t[:, None]), np.stack([M[:, 0] * 0 + .08, 2.4 + .8 * t], 1)
        solid(And(ell(tuple(c + d * .035), (.080, .080, .034), rx), lambda P, d=d, c=c: -((P - c - d * .03) @ d)), 'lens', 150, c - .15, c + .15, .008, line=0, hook=eye)
    solid(And(Grow(b, .012), lambda P: np.abs(P[:, 0] + .215) - .024, pl((0, 0, -1), .02), k=.004), 'rubber', 240, (-.27, -.43, -.05), (-.16, .43, .43), .009, hide=[b])
    solid(Cut(cy((-.70, 0, 0), .165, .070, .012, X, r2=.120), cy((-.76, 0, 0), .130, .05, .002, X)), 'gun', 420, (-.80, -.21, -.21), (-.58, .21, .21), .008); solid(cy((-.735, 0, 0), .125, .006, .002, X), 'hot', 60, (-.76, -.15, -.15), (-.71, .15, .15), .009, line=0)
    for i in range(4): a = i * math.pi / 2 + math.pi / 4; R = rotm((a, 0, 0)); solid(slab(tuple(R @ A(-.635, 0, .235)), (.095, .014, .085), .008, (a, .45, 0)), 'plate', 150, A(-.63, 0, 0) + R @ A(0, 0, .235) - .17, A(-.63, 0, 0) + R @ A(0, 0, .235) + .17, .008)
    tube([(-.52, 0, .20), (-.56, 0, .34), (-.60, 0, .45)], [.016, .013, .010], 'gun', 5); solid(ell((-.61, 0, .47), (.040, .040, .040)), 'hot', 110, (-.67, -.06, .41), (-.55, .06, .53), .008, line=.5); return close('SDrillBody')
def spider():
    """The robot spider's body, 0.6 long. Origin at the middle of its body, legs are fixed at (x, 0.11, -0.02)."""
    ab = ell((-.185, 0, .055), (.165, .135, .125), cut=.08, seed=5, k=.008); th = U(ell((.030, 0, .0), (.125, .110, .070), cut=.06, seed=7), rc((-.10, 0, .02), (.0, 0, .0), .05, .06), k=.02); hd = ell((.150, 0, .010), (.075, .080, .062), cut=.05, seed=9); solid(U(th, hd, k=.012), 'gun', 700, (-.15, -.15, -.10), (.26, .15, .10), .006); solid(Line(ab, lambda P: P[:, 1], .006, .008), 'rubber', 520, (-.38, -.17, -.10), (.0, .17, .20), .0065)
    solid(Mir(And(Grow(ab, .012), pl((0, -.55, -1.0), -.118), pl((0, -1, 0), -.012), k=.006)), 'orange', 420, (-.38, -.18, .0), (.0, .18, .22), .006, hide=[ab]); solid(And(Grow(th, .012), pl((0, 0, -1), -.030), lambda P: np.abs(P[:, 0] - .02) - .055, k=.005), 'paint', 200, (-.1, -.14, .0), (.1, .14, .1), .006, team=True, hide=[th]); solid(cy((-.335, 0, .060), .034, .030, .008, (0, -1.35, 0), r2=.022), 'plate', 120, (-.40, -.05, .0), (-.28, .05, .12), .0055)
    for s in (-1, 1):
        c = A(.196, s * .036, .022); solid(ell(tuple(c), (.022, .026, .026)), 'lens', 90, c - .04, c + .04, .005, line=0); c = A(.170, s * .068, .040); solid(ell(tuple(c), (.014, .015, .015)), 'lens', 40, c - .03, c + .03, .0045, line=0); tube([(.195, s * .030, -.030), (.245, s * .040, -.045), (.262, s * .016, -.075)], [.016, .013, .003], 'steel', 5)
    solid(ell((-.12, 0, .178), (.026, .020, .016)), 'hot', 50, (-.16, -.04, .15), (-.08, .04, .21), .005, line=0); return close('SSpider')
def lega():
    solid(U(ell((0, 0, 0), (.026, .026, .026)), rc((0, 0, -.02), (0, 0, -.18), .017, .014), ell((0, 0, -.19), (.022, .022, .022)), k=.008), 'gun', 160, (-.05, -.05, -.24), (.05, .05, .05), .005); solid(slab((.012, 0, -.09), (.014, .017, .050), .006), 'orange', 70, (-.03, -.04, -.16), (.05, .04, -.02), .005); return close('SLegA')
def legb(): solid(U(rc((0, 0, 0), (0, 0, -.12), .016, .013), rc((0, 0, -.12), (.012, 0, -.29), .013, .003), k=.004), 'steel', 130, (-.04, -.04, -.31), (.05, .04, .04), .005); solid(tor((0, 0, -.10), .014, .006), 'rubber', 50, (-.04, -.04, -.13), (.04, .04, -.07), .005); return close('SLegB')
def web():
    """Cocoon for whoever is caught: strands wound round a body 1.7 high, origin at his feet."""
    g = np.random.default_rng(12)
    for i in range(64):
        z0 = .12 + 1.44 * i / 63; ti = g.uniform(-.38, .38); ph = g.uniform(0, math.tau); n = 13; a = ph + np.linspace(0, math.tau * g.uniform(.85, 1.1), n); z = np.clip(z0 + ti * .40 * np.sin(a - ph) + .02 * np.sin(a * 3 + i), .04, 1.74); h = (z - .86) / .92; R = .44 * np.sqrt(np.clip(1 - np.abs(h) ** 2.6, .02, 1)) * g.uniform(.96, 1.06); tube(np.stack([np.cos(a) * R, np.sin(a) * R * .86, z], 1), list(g.uniform(.010, .027) * (1 + .35 * np.sin(a * 2 + i))), 'silk', 3, .45, line=.35)
    return close('SWeb')
def strand():
    """One rope of web from the origin to (1, 0, 0), where it sticks with small claws. The game stretches it."""
    g = np.random.default_rng(3); tube([(0, 0, 0), (.3, .004, -.02), (.65, -.004, -.018), (1, 0, 0)], [.022, .014, .014, .026], 'silk', 4, line=.5)
    for i in range(5): a = i * math.tau / 5 + .3; tube([(.955, 0, 0), (1.0, math.cos(a) * g.uniform(.08, .14), math.sin(a) * g.uniform(.10, .17))], [.014, .005], 'silk', 4, line=.4)
    return close('SStrand')

PARTS = dict(SHead=head, SHair=hair, SScarf=scarf, SChest=chest, SPelvis=pelvis, SPack=pack, SAnt=ant, SScarfT=scarft, SArm=arm, SFore=fore, SHand=hand, SThigh=thigh, SShin=shin, SBoot=boot, SRemote=remote, SMine=mine, SDrillTip=tip, SDrillBody=drillbody, SSpider=spider, SLegA=lega, SLegB=legb, SWeb=web, SStrand=strand); TWICE = ('SArm', 'SFore', 'SHand', 'SThigh', 'SShin', 'SBoot')
L1, L2, A1, A2 = .255, .270, .215, .225                                            # thigh, shin, upper arm, forearm
def pose(parts, P=None):
    """Places copies of the parts in a standing pose (previews and portrait). SpindleView.cs has the live version."""
    P = dict(dict(lean=.22, head=(0, -.02, 0), near=(.26, -.36, .62), far=(.34, .26, .74), hn=(0, .15, 0), hf=(0, .1, 0), hip=.585, f0=(.19, -.19, .115), f1=(-.17, .19, .115), y0=-.25, y1=.35, twist=0, ant=.25), **(P or {})); out = []
    def put(n, p, z=None, x=(1, 0, 0), m=1, R=None):
        if n not in parts: return Matrix.Translation(Vector(p)) @ (Euler(R).to_matrix().to_4x4() if R else Matrix())
        if R is None: k = -Vector(z).normalized(); f = Vector(x); f = (f - k * f.dot(k)).normalized(); s = k.cross(f); R = Matrix((f, s, k)).transposed()
        elif isinstance(R, Matrix): R = R.to_3x3()
        else: R = Euler(R).to_matrix()
        o = bpy.data.objects.new(n + '_v', parts[n].data); sc.collection.objects.link(o); o.matrix_world = Matrix.Translation(Vector(p)) @ R.to_4x4() @ Matrix.Diagonal((1, m, 1, 1)); out.append(o); return o.matrix_world
    h = Vector((-.02, 0, P['hip'])); put('SPelvis', h, R=(0, P['lean'] * .3, 0)); cm = Matrix.Translation(h + Vector((0, 0, .055))) @ Euler((0, P['lean'], P['twist'])).to_matrix().to_4x4(); cr = cm.to_3x3(); put('SChest', cm.translation, R=cr); put('SScarf', cm.translation, R=cr); pk = put('SPack', cm @ Vector((-.125, 0, .215)), R=cr); put('SAnt', pk @ Vector((-.174, .145, .284)), R=(0, P['ant'] * -1, 0)); put('SScarfT', cm @ Vector((-.13, -.10, .40)), (-.8, -.35, -.75))
    hm = put('SHead', cm @ Vector((.03, 0, .400)), R=P['head']); put('SHair', hm.translation, R=P['head'])
    for m, k, y in ((1, 'f0', 'y0'), (-1, 'f1', 'y1')):
        hip = h + Vector((0, -.085 * m, -.04)); ft = Vector(P[k]); kn, an = two(hip, ft, L1, L2, (1, -.35 * m, .1)); fw = Vector((math.cos(P[y]), math.sin(P[y]), 0)); put('SThigh', hip, kn - hip, fw, m); put('SShin', kn, an - kn, fw, m); put('SBoot', ft, R=(0, 0, P[y]), m=m)
    for m, wr, hr in ((1, P['near'], P['hn']), (-1, P['far'], P['hf'])): sh = cm @ Vector((-.005, -.205 * m, .325)); el, w = two(sh, wr, A1, A2, P.get('pole%d' % m, (-.6, -.7 * m, -.35))); put('SArm', sh, el - sh, m=m); put('SFore', el, w - el, m=m); q = put('SHand', w, R=hr, m=m); m == -1 and P.get('remote') and put('SRemote', q @ Vector((.135, -.040, .0)), R=(q.to_3x3() @ Matrix.Diagonal((1, -1, 1)) @ Euler(P['remote']).to_matrix()))
    return out
if __name__ == '__main__':
    only = os.environ.get('ONLY'); made = {n: f() for n, f in PARTS.items() if not only or n in only.split(',')}
    for i, o in enumerate(made.values()): o.location = (i * .8, 0, 0)
    print('HERO TRIS', sum(len(o.data.polygons) * (2 if n in TWICE else 1) for n, o in made.items() if n not in ('SRemote', 'SMine', 'SDrillTip', 'SDrillBody', 'SSpider', 'SLegA', 'SLegB', 'SWeb', 'SStrand')))
    if os.environ.get('SAVE'): bpy.ops.wm.save_as_mainfile(filepath=os.environ['SAVE'])
    else: export()

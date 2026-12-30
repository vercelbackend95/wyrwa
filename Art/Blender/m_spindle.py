# blender -b --factory-startup -t 4 -P m_spindle.py -- [preview.png]          [ONLY=SHead,SHair builds just these]
# Sculpts Spindle the Tech Wiz, his mine, his drill bomb, his spider and its web. The tools (distance fields, paint, wear) are those of m_hero.py.
# Like the devil: every part has its joint at the origin and faces +X, limbs hang down -Z, right side only (the game mirrors the left).
import sys, os, bpy; sys.path[:0] = [os.path.dirname(os.path.abspath(__file__))]; sys.path.append(os.path.join(bpy.utils.resource_path('LOCAL'), 'python', 'lib', 'python%d.%d' % sys.version_info[:2], 'site-packages'))
from m_hero import *
from mathutils import Matrix, Euler
PAINT.update({
    'suit': ('2c2f36', '101216', '596069', .78, 0, .4, .45), 'rubber': ('1d1f24', '08090b', '50565e', .55, 0, .4, .6), 'orange': ('d56c14', '5a2206', 'c9c3ba', .40, 0, .40, .8), 'plate': ('a9adb3', '3c4047', 'eceff2', .42, 0, .35, .7),
    'skin': ('edb490', '8f4f3a', 'efc3a2', .55, 0, .15, .25), 'hairw': ('cfd2db', '6f7386', 'fbfcff', .50, 0, .25, .75), 'scarf': ('b4521a', '431606', 'd98a4a', .92, 0, .45, .45), 'lens': ('52e6ff', '1296c8', 'd6fbff', .08, 2.75, .05, 0), 'hot': ('ff7414', 'ff4a08', 'ffa040', .3, 2.75, .05, 0),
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
# Version 2 (Bart: no more toy look): about five heads tall, lean, a grown man's face, hard plates with sharp edges,
# and on the near side the arm he built himself: MPad, MArm, MFore, MRotor (turns round the forearm), MSleeve and MRod (telescope), MFist.
import m_hero as _H
DENSE = .58                                                                        # share of the sculpted detail that goes into the game; the portrait (HI=1) ignores it
def solid(f, m, tris, *a, **k): return _H.solid(f, m, tris * DENSE, *a, **k)
def S(f, m, tris, c, r, h=.005, **k):
    """solid() with a middle and half a size instead of two corners."""
    c = A(*c); r = A(*(r if hasattr(r, '__len__') else (r,) * 3)); return solid(f, m, tris, c - r, c + r, h, **k)
def sides(d, y0=0): return lambda P: d - np.abs(P[:, 1] - y0)
def hazard(fr=30, a=(1, 0, 1), dark='17181b', lim=None):
    """Worn black stripes over whatever paint is there."""
    v = A(*a)
    def hook(C, M, P, N):
        t = ss(-.12, .12, np.sin(P @ v * fr * 5)) * ss(.30, .42, fbm(P, 38, 3) + .12)
        if lim: t = t * lim(P)
        return mix(C, rgb(dark) * (.7 + .6 * fbm(P, 60, 2))[:, None], t[:, None] * .93), M
    return hook
def cable(pts, r, m='rubber', **k): return tube(pts, [r] * len(pts), m, 5, **k)
def screw(p, n, r, m='steel'):
    n = unit(A(*n)); return rivet(p, n, r, m, h=.7)

def chest_f():
    rib = ell((-.004, 0, .245), (.118, .156, .155), cut=.03, seed=11); waist = rc((.004, 0, -.02), (.0, 0, .13), .094, .104); pec = Mir(ell((.066, .066, .285), (.056, .078, .058), rot=(0, -.2, .15))); lat = Mir(ell((-.03, .118, .235), (.070, .052, .115), rot=(.18, 0, 0))); trap = Mir(rc((-.03, .035, .405), (-.015, .150, .355), .046, .050)); sh = Mir(ell((-.008, .180, .335), (.062, .056, .060))); neck = rc((-.012, 0, .34), (.018, 0, .45), .066, .056)
    return U(U(rib, waist, lat, trap, sh, neck, k=.05), pec, k=.02)
def chest():
    b = chest_f(); quilt = lambda P: b(P) - .0050 * np.abs(np.sin((P[:, 2] + .35 * np.abs(P[:, 1])) * 74)) * ss(.17, .13, P[:, 2]) + .006 * np.exp(-(P[:, 1] / .005) ** 2) * ss(.02, .06, P[:, 0])
    solid(quilt, 'suit', 2000, (-.2, -.28, -.13), (.2, .28, .52), .0055)
    # breastplate: two hard halves with a gap, a step and a raised edge
    front = pl((-1, 0, 0), -.012); pl_ = lambda P: np.abs(P[:, 1]); shape = lambda P: np.maximum.reduce([.012 - pl_(P), P[:, 2] - .345 + .30 * np.maximum(0, pl_(P) - .06), .150 + .42 * np.maximum(0, .085 - pl_(P)) - P[:, 2], pl_(P) - .150 - .10 * (P[:, 2] - .15)])
    bp = And(Grow(b, .024), front, shape, k=.007); bp = Line(bp, lambda P: P[:, 2] - .235 - .55 * np.maximum(0, pl_(P) - .055), .0035, .006)
    solid(bp, 'gun', 1500, (-.05, -.24, .08), (.22, .24, .40), .0045, hide=[Grow(b, .002)])
    trim = And(Grow(b, .032), front, lambda P: np.maximum.reduce([.026 - pl_(P), pl_(P) - .105, np.abs(P[:, 2] - .303 - .05 * pl_(P)) - .014]), k=.004); solid(trim, 'orange', 360, (.0, -.16, .24), (.22, .16, .36), .0042, hide=[Grow(b, .018)])
    for s in (-1, 1):
        for y, z in ((.040, .182), (.120, .205), (.128, .312)): p, n = on(bp, (.5, s * y, z), (-1, 0, 0)); screw(p - n * .002, n, .0075)
    # low ribs of armour over the belly
    for i, z in enumerate((.112, .072, .034)): solid(And(Grow(b, .017), front, lambda P, z=z: np.abs(P[:, 2] - z - .10 * pl_(P)) - .015, lambda P, i=i: pl_(P) - .070 + .007 * i, k=.005), 'gun', 260, (.0, -.13, z - .05), (.2, .13, z + .06), .0045, hide=[b])
    col = Cut(cy((.006, 0, .392), .084, .034, .010, (0, .22, 0), r2=.074), cy((.006, 0, .40), .064, .08, .002, (0, .22, 0))); solid(col, 'rubber', 420, (-.12, -.13, .32), (.13, .13, .47), .005)
    # shoulder strap on the far side; on the near side the socket of the arm with its bolts
    st = And(Grow(b, .017), lambda P: np.abs(P[:, 1] - .098) - .020, above(.10), k=.005); solid(st, 'leatherd', 460, (-.2, .05, .06), (.2, .16, .46), .005, hide=[b])
    so = Cut(cy((-.006, -.186, .335), .088, .030, .012, X90), cy((-.006, -.225, .335), .058, .03, .003, X90)); solid(so, 'gun', 520, (-.12, -.25, .23), (.11, -.12, .45), .005, hide=[Grow(b, -.01)])
    for i in range(8): a = i * math.tau / 8 + .2; rivet((-.006 + math.cos(a) * .074, -.215, .335 + math.sin(a) * .074), (0, -1, 0), .0085, 'steel')
    br = U(rc((.02, -.12, .39), (-.05, -.09, .10), .013, .011), rc((-.03, -.165, .275), (-.055, -.10, .10), .011, .010)); solid(And(br, Neg(Grow(b, -.02))), 'steel', 200, (-.12, -.22, .06), (.08, -.05, .44), .0045)
    # bandolier with charges: what he is there for
    n = unit(A(.05, .62, .78)); c0 = A(0, 0, .205); bd = And(Grow(b, .034), lambda P: np.abs((P - c0) @ n) - .017, k=.004); solid(bd, 'leatherd', 760, (-.22, -.26, -.02), (.24, .26, .44), .005, hide=[Grow(b, .010)])
    for i, y in enumerate((-.098, -.050, -.002, .046, .094)):
        z = c0[2] - y * n[1] / n[2]; p, m = on(bd, (.5, y, z), (-1, 0, 0)); u = unit(n - m * (n @ m)); q = p + m * .014; ax = (0, math.acos(float(np.clip(u[2], -1, 1))), math.atan2(float(u[1]), float(u[0])))
        solid(cy(tuple(q), .0175, .034, .003, ax), 'gun', 150, q - .055, q + .055, .0042); [solid(cy(tuple(q + u * w), .0198, .0055, .0015, ax), 'brass', 60, q + u * w - .035, q + u * w + .035, .004) for w in (-.016, .016)]; solid(cy(tuple(q + u * .037), .0105, .006, .003, ax), 'hot', 40, q + u * .037 - .02, q + u * .037 + .02, .004, line=0)
    return close('SChest')
def scarf():
    """Wound twice round the neck, frayed, with one end tucked in at the front."""
    b = chest_f(); an = lambda P: np.arctan2(P[:, 1], P[:, 0] + .01); wr = lambda P: .0055 * np.sin(an(P) * 1.0 + P[:, 2] * 150 + 4 * vn(P, 11, 2)) + .0035 * np.sin(an(P) * 3 + P[:, 2] * 210 + 5 * vn(P, 14, 5))
    r1 = tor((.010, 0, .400), .092, .036, (0, .20, 0), sq=(1.06, 1.16, 1.0)); r2 = tor((.016, .004, .362), .112, .034, (.10, .34, 0), sq=(1.02, 1.16, .95)); roll = lambda P: smin(r1(P), r2(P), .006) - wr(P)
    hem = lambda P: .205 + .9 * np.abs(P[:, 1] + .020) + .022 * (fbm(P, 26, 6) - .5) + .010 * np.sin(P[:, 1] * 240) - P[:, 2]; fr = And(lambda P: b(P) - .040 - .0055 * np.sin((P[:, 2] + .5 * np.abs(P[:, 1] + .02)) * 120 + 5 * vn(P, 9, 4)), hem, above(-.38) if False else below(.36), pl((-1, 0, 0), -.03), k=.007)
    dirt = lambda C, M, P, N: (mix(C, rgb('4a2410'), (ss(.05, .0, -hem(P)) * .55 * (fbm(P, 20, 8) > .42) + ss(.55, .72, fbm(P, 9, 12)) * .35)[:, None]), M)
    f = U(roll, fr, k=.016); solid(Cut(f, rc((-.01, 0, .30), (.02, 0, .56), .070, .078), k=.010), 'scarf', 2600, (-.20, -.24, .15), (.24, .24, .50), .0048, hide=[Grow(b, .004)], hook=dirt)
    solid(lambda P: ell((-.108, -.055, .385), (.036, .042, .036), cut=.08, seed=4)(P) - wr(P) * .6, 'scarf', 260, (-.17, -.12, .31), (-.04, .02, .45), .005); return close('SScarf')
def scarft(): return rag('SScarfT', .46, .12, .19, 6, lambda u, v: .012 * np.sin(u * math.pi), .30, .016, 10, 13)
def pelvis():
    b = U(ell((0, 0, .0), (.098, .122, .080), cut=.04, seed=21), Mir(ell((-.012, .062, -.050), (.082, .064, .072))), rc((0, 0, 0), (0, 0, .07), .094, .094), k=.04); solid(creases(b, 90, .0035, -.12, .03, 5), 'suit', 620, (-.17, -.2, -.17), (.17, .2, .13), .006)
    be = And(Grow(b, .018), lambda P: np.abs(P[:, 2] - .050 + .10 * P[:, 1]) - .022, k=.005); solid(be, 'leatherd', 460, (-.17, -.2, -.02), (.18, .2, .12), .005, hide=[b])
    p, n = on(be, (.4, 0, .050), (-1, 0, 0)); S(Cut(bx(p + A(.004, 0, 0), (.012, .040, .030), .009), bx(p + A(.012, 0, 0), (.010, .024, .015), .004)), 'steel', 260, p, .07, .0042); S(bx(p + A(.006, .006, 0), (.007, .030, .005), .002), 'orange', 60, p, .05, .004)
    # hip plates, pouches, two grenades on the near side
    hp = And(Grow(b, .024), lambda P: .058 - np.abs(P[:, 1]) - .25 * (P[:, 2] + .06), lambda P: P[:, 2] - .022, lambda P: -.105 + .55 * np.maximum(0, np.abs(P[:, 0]) - .02) - P[:, 2], k=.006); solid(hp, 'orange', 560, (-.16, -.19, -.13), (.16, .19, .06), .0048, hide=[Grow(b, .002)])
    for s, x in ((1, .055), (1, -.05), (-1, -.075)): q = A(x, s * .142, .018); S(bx(q, (.030, .022, .040), .008, (0, 0, -s * x * 5)), 'leather', 200, q, (.06, .05, .07), .0045); S(bx(q + A(0, s * .003, .024), (.033, .024, .014), .006, (0, 0, -s * x * 5)), 'leatherd', 110, q + A(0, 0, .024), (.06, .05, .035), .0045); rivet(q + A(0, s * .026, .018), (0, s, 0), .006, 'brass')
    for x in (.062, .012):
        q = A(x, -.148 + .15 * max(0, x - .04), .000); S(ell(tuple(q), (.026, .026, .034), cut=.10, seed=9, k=.004), 'gun', 170, q, .05, .0042); S(cy(tuple(q + A(0, 0, .036)), .013, .010, .003), 'steel', 50, q + A(0, 0, .036), .03, .004); S(tor(tuple(q), .0265, .004), 'hot', 70, q, .04, .0036, line=0)
    return close('SPelvis')
def pack():
    """The power plant on his back. Origin: where it lies against the shoulder blades."""
    body = U(bx((-.098, 0, .00), (.078, .118, .165), .030), bx((-.090, 0, .115), (.062, .090, .080), .026), k=.01); g_ = lambda P: body(P) + .006 * np.exp(-((np.abs(P[:, 2] + .035) - .055) / .004) ** 2); solid(g_, 'gun', 1200, (-.22, -.16, -.2), (.01, .16, .23), .0055)
    sh = And(Grow(body, .013), lambda P: np.maximum.reduce([np.abs(P[:, 2] - .085) - .055, .030 - np.abs(P[:, 1]), P[:, 0] + .055]), k=.006); solid(sh, 'orange', 900, (-.24, -.17, .0), (.0, .17, .18), .005, hide=[body])
    # two pressure bottles, a finned heat sink between them, lamps
    for s in (-1, 1):
        solid(rc((-.150, s * .098, -.095), (-.150, s * .098, .060), .050, .050), 'plate', 420, (-.22, s * .098 - .07, -.17), (-.08, s * .098 + .07, .13), .0055)
        for z in (-.075, .035): solid(And(tor((-.150, s * .098, z), .050, .0085), k=0), 'rubber', 150, (-.22, s * .098 - .07, z - .02), (-.08, s * .098 + .07, z + .02), .0045)
        S(cy((-.150, s * .098, .118), .019, .016, .005), 'brass', 80, (-.150, s * .098, .118), .03, .0045); S(And(Grow(rc((-.150, s * .098, -.095), (-.150, s * .098, .060), .050, .050), .005), lambda P: np.abs(P[:, 2] + .020) - .034, lambda P: P[:, 0] + .150, k=.003), 'paint', 200, (-.150, s * .098, -.02), .07, .0045, team=True)
    fins = And(bx((-.176, 0, -.03), (.030, .040, .088), .004), lambda P: .0042 - np.abs((P[:, 2] * 55 % 1) - .5) / 55 * 1.0 - .0018); solid(fins, 'steel', 700, (-.22, -.06, -.13), (-.14, .06, .07), .0040); solid(bx((-.165, 0, -.03), (.026, .034, .084), .003), 'hot', 60, (-.2, -.05, -.13), (-.13, .05, .07), .006, line=0, hook=lambda C, M, P, N: (C, np.stack([M[:, 0], M[:, 1] * 0 + 2.7], 1)))
    # rocket rack: three charges look over the shoulder
    for i, y in enumerate((-.062, .0, .062)):
        c = A(-.085, y, .235); S(cy(tuple(c - A(0, 0, .035)), .030, .040, .005), 'gun', 200, c - A(0, 0, .035), .06, .0048); S(cy(tuple(c + A(0, 0, .018)), .0225, .040, .004), 'orange', 190, c + A(0, 0, .018), .06, .0046, hook=hazard(46, (.5, .5, 1), lim=lambda P: (P[:, 2] < .262) * 1.)); S(ell(tuple(c + A(0, 0, .060)), (.0225, .0225, .040)), 'plate', 150, c + A(0, 0, .070), .05, .0046); S(cy(tuple(c + A(0, 0, .098)), .006, .010, .002), 'hot', 30, c + A(0, 0, .098), .02, .004, line=0)
    # hoses to the arm
    for k, z in enumerate((.055, .010)): cable([(-.05, -.105, z), (-.055, -.150 - .012 * k, z + .025), (-.035, -.185, z + .075), (-.005, -.180, z + .115 + .01 * k)], .0125)
    for z in (.055, .010): S(cy((-.05, -.120, z), .020, .012, .004, X90), 'brass', 80, (-.05, -.120, z), .035, .0045)
    S(cy((-.150, .040, .190), .016, .018, .005), 'gun', 70, (-.150, .040, .19), .035, .0045); return close('SPack')
def ant():
    for i in range(3): solid(tor((0, 0, .010 + i * .012), .011, .005), 'steel', 50, (-.03, -.03, i * .012 - .01), (.03, .03, .03 + i * .012), .0038)
    tube([(0, 0, .0), (0, 0, .13), (0, 0, .28)], [.0070, .0052, .0036], 'gun', 5); solid(bx((0, 0, .272), (.007, .007, .014), .003), 'gun', 40, (-.02, -.02, .25), (.02, .02, .295), .004); solid(ell((0, 0, .296), (.012, .012, .015)), 'hot', 70, (-.03, -.03, .27), (.03, .03, .325), .004, line=.4); return close('SAnt')

# ---- head: a man of forty who has stood too close to his own work
EY, EZ, EX = .050, .222, .104
def face_f():
    sk = ell((-.012, 0, .262), (.128, .106, .124)); mid = ell((.050, 0, .185), (.082, .078, .092)); jaw = Mir(U(rc((-.018, .074, .150), (.020, .066, .086), .026, .024), rc((.020, .066, .086), (.098, .020, .050), .024, .022))); fl = ell((.030, 0, .095), (.088, .062, .050)); chin = Mir(ell((.112, .011, .052), (.022, .019, .022)))
    cheek = Mir(ell((.078, .062, .176), (.036, .026, .020), rot=(.2, .25, -.5))); brow = Mir(rc((.112, .012, .262), (.080, .078, .268), .020, .018)); mz = ell((.088, 0, .118), (.050, .042, .042)); nk = U(rc((-.040, 0, -.07), (-.022, 0, .13), .054, .056), Mir(rc((.020, .016, -.055), (-.035, .066, .135), .015, .018)), k=.02)
    base = U(U(sk, mid, jaw, fl, k=.035), cheek, brow, mz, chin, k=.022); base = Cut(base, Mir(ell((.110, .078, .120), (.050, .026, .036), rot=(0, 0, -.5))), k=.035); base = U(base, nk, k=.025)
    nose = U(rc((.112, 0, .238), (.158, 0, .168), .0125, .0165), ell((.160, 0, .163), (.0195, .0165, .0150)), Mir(ell((.142, .0155, .157), (.0155, .0095, .0105))), k=.012); nose = Cut(nose, Mir(ell((.151, .0085, .1475), (.0080, .0050, .0060))), k=.004)
    return base, nose
def mouth_l(P): y = P[:, 1]; return P[:, 2] - (.1085 + 3.6 * np.maximum(0, np.abs(y + .004) - .010) ** 1.75 * np.where(y < -.004, 1.35, .75))        # a grin, higher on the near side
def head():
    base, nose = face_f(); f0 = U(base, nose, k=.012); wid = lambda P: ss(-.050, -.044, P[:, 1]) * ss(.040, .034, P[:, 1]) * ss(.05, .08, P[:, 0]); op = lambda P: .0105 * np.sqrt(np.clip(1 - ((P[:, 1] + .005) / .045) ** 2, 0, 1))
    lips = lambda P: .0045 * np.exp(-((np.abs(mouth_l(P)) - op(P) - .004) / .0048) ** 2) * wid(P); gap = lambda P: np.maximum(np.abs(mouth_l(P)) - op(P), .06 - P[:, 0]); fold = lambda P: .0042 * np.exp(-((np.abs(P[:, 1] + .003) - .040 - .22 * (.150 - P[:, 2])) / .0040) ** 2) * ss(.095, .115, P[:, 2]) * ss(.165, .145, P[:, 2]) * ss(.05, .08, P[:, 0])
    skin_ = lambda P: f0(P) - lips(P) + fold(P) + .0022 * np.exp(-((P[:, 2] - .072 - 5 * P[:, 1] ** 2) / .005) ** 2) * ss(.08, .11, P[:, 0]); inner = Grow(f0, -.016); g = And(skin_, Neg(And(gap, Neg(inner))), k=.0025)
    def coat(C, M, P, N):
        n = fbm(P, 60, 4); C = mix(C, rgb('b5604a'), (.38 * np.exp(-ln((P - A(.165, 0, .162)) * A(1, .9, 1)) ** 2 / .0005) + .26 * np.exp(-ln((np.stack([P[:, 0], np.abs(P[:, 1]), P[:, 2]], 1) - A(.09, .066, .165)) * A(1, 1, 1.4)) ** 2 / .0008))[:, None])
        st = ss(.150, .118, P[:, 2] + .25 * (np.abs(P[:, 1]) < .02) * 0) * ss(-.03, .02, P[:, 0]) * ss(.018, .045, P[:, 2]) * (.45 + .7 * (n - .3)); st = np.maximum(st, np.exp(-((P[:, 2] - .132) / .008) ** 2) * (np.abs(P[:, 1]) < .036) * ss(.09, .11, P[:, 0]) * .5); C = mix(C, rgb('77706e'), np.clip(st, 0, .62)[:, None])
        lp = np.exp(-((np.abs(mouth_l(P)) - op(P) - .003) / .0045) ** 2) * wid(P); C = mix(C, rgb('8f4a3c'), (lp * .65)[:, None]); ins = ss(.0015, -.002, gap(P)); C = mix(C, rgb('200a08'), ins[:, None])
        soot = ss(.56, .70, fbm(P, 15, 9)) * .65 * ss(.045, .02, np.abs(P[:, 2] - .185 - .3 * (np.abs(P[:, 1]) - .05))) + ss(.60, .74, fbm(P, 24, 19)) * .4; C = mix(C, rgb('2c2422'), np.clip(soot, 0, .7)[:, None]); scar = np.exp(-(((P[:, 1] + .062) + .45 * (P[:, 2] - .15)) / .0030) ** 2) * ss(.110, .122, P[:, 2]) * ss(.185, .172, P[:, 2]) * (P[:, 0] > .02); return mix(C, rgb('e6b8a4'), (scar * .8)[:, None]), M
    solid(g, 'skin', 4200, (-.16, -.14, -.11), (.20, .14, .40), .0033, hook=coat)
    # teeth: two rows of single teeth, one of them gold
    te = And(Grow(f0, -.0070), Neg(Grow(f0, -.018)), lambda P: np.abs(mouth_l(P)) - op(P) - .004, lambda P: .04 - P[:, 0], lambda P: np.abs(P[:, 1] + .004) - .043); cut = lambda P: te(P) + .0030 * np.exp(-(((P[:, 1] * 84 + .5 * (mouth_l(P) < 0)) % 1 - .5) / .13) ** 2) + .0035 * np.exp(-(mouth_l(P) / .0014) ** 2)
    solid(cut, 'tooth', 900, (.04, -.06, .085), (.17, .055, .145), .0024, line=0, hook=lambda C, M, P, N: (np.where(((P[:, 1] > .0095) & (P[:, 1] < .0185) & (mouth_l(P) > 0))[:, None], rgb('e0a040'), mix(C, rgb('ece2cc'), .75) * mix(.45, 1, ss(.0, .0025, np.minimum(np.abs(((P[:, 1] * 84 + .5 * (mouth_l(P) < 0)) % 1 - .5)) / 84, np.abs(mouth_l(P)))))[:, None]), np.stack([M[:, 0] * 0 + .25, np.where((P[:, 1] > .0095) & (P[:, 1] < .0185) & (mouth_l(P) > 0), 1., 0.)], 1).astype(F)))
    # brows: thick, white, drawn down in the middle
    for s in (-1, 1):
        g_ = np.random.default_rng(7 + s)
        for i in range(9): t = i / 8; q0 = A(.138 - .052 * t, s * (.014 + .076 * t), .272 + .016 * math.sin(t * 2.6) + (.006 if s < 0 else 0)); d = A(-.030 * t + .004, s * (.030 + .006 * t), .010 + .012 * g_.random() - .012 * t); tube([q0, q0 + d * .6 + A(.004, 0, .002), q0 + d * 1.25], [.0082, .0068, .0012], 'hairw', 4, .7, line=.3)
    # goggles: leather mask, two machined tubes, clamps; the near one carries a second lens on a hinge
    band_ = And(Grow(base, .009), lambda P: np.abs(P[:, 2] - EZ - .05 * np.minimum(0, P[:, 0])) - .021, pl((1, 0, 0), .10), k=.004); solid(band_, 'leatherd', 560, (-.17, -.15, .16), (.16, .15, .28), .0048, hide=[base])
    R0 = lambda s: (0, math.pi / 2, s * .26); msk = And(Grow(base, .015), lambda P: np.abs(P[:, 2] - EZ) - .036 + .10 * np.abs(P[:, 1]), pl((-1, 0, 0), -.055), k=.008); solid(Cut(msk, *[cy((EX, s * EY, EZ), .036, .06, .002, R0(s)) for s in (-1, 1)], k=.003), 'leather', 560, (.0, -.13, .15), (.19, .13, .29), .0040, hide=[base])
    solid(U(bx((.140, 0, EZ + .004), (.010, .016, .009), .004), rc((.142, -.014, EZ + .012), (.142, .014, EZ + .012), .005, .005)), 'steel', 110, (.11, -.04, .19), (.17, .04, .26), .0036)
    for s in (-1, 1):
        d = A(math.cos(.26), s * math.sin(.26), 0); c = A(EX, s * EY, EZ) + d * .012; u = np.cross(A(0, 0, 1), d); L = .034 if s < 0 else .028; R1 = .0465
        S(Cut(cy(tuple(c), R1, L, .005, R0(s)), cy(tuple(c + d * L), .0355, .018, .001, R0(s))), 'gun', 700, c + d * .01, .075, .0034, hide=[Grow(base, -.004)]); kn = lambda P, c=c, d=d, u=u, L=L: cy(tuple(c + d * (L - .012)), .0500, .0075, .002, R0(s))(P) + .0024 * (np.sin(np.arctan2(P[:, 2] - EZ, (P - c) @ u) * 26) > 0); S(Cut(kn, cy(tuple(c + d * L), .0400, .05, .001, R0(s))), 'brass', 620, c + d * L, .070, .0030); S(cy(tuple(c + d * (-.006)), .0490, .0050, .002, R0(s)), 'orange', 200, c, .07, .0036)
        def eye(C, M, P, N, c=c, u=u, s=s):
            x, z = (P - c) @ u, P[:, 2] - EZ; r = np.sqrt(x * x + z * z); a = np.arctan2(z, x); t = ss(.036, .006, r); C = mix(rgb('065a86'), rgb('6cf0ff'), t[:, None]); iris = np.exp(-((r - .0205) / .0018) ** 2) + (.6 * (np.sin(a * 9) > .3) * ss(.0205, .024, r) * ss(.033, .030, r)); C = mix(C, rgb('04324c'), np.clip(iris * .75, 0, 1)[:, None]); hl = ss(.0085, .0050, np.sqrt((x + .012 * s * -1) ** 2 + (z - .014) ** 2)); C = mix(C, rgb('f6ffff'), hl[:, None]); return C, np.stack([M[:, 0] * 0 + .06, 2.30 + .9 * t + hl * .8], 1)
        S(And(ell(tuple(c + d * (L - .030)), (.026, .0365, .0365), (0, 0, s * .26)), lambda P, d=d, c=c: -((P - c) @ d)), 'lens', 620, c + d * L, .05, .0030, line=0, hook=eye)
        for a in (.8, 2.35, 3.95, 5.5): w = u * math.cos(a) + A(0, 0, 1) * math.sin(a); rivet(c + d * (L + .0005) + w * .0415, d, .0042, 'steel')
    c = A(EX, -EY, EZ) + A(math.cos(.26), -math.sin(.26), 0) * .050; lp = c + A(.004, -.020, .050); S(Cut(cy(tuple(lp), .024, .006, .002, (0, 1.05, -.26)), cy(tuple(lp), .018, .02, .001, (0, 1.05, -.26))), 'brass', 200, lp, .045, .0030); S(cy(tuple(lp), .0185, .002, .0005, (0, 1.05, -.26)), 'hot', 160, lp, .035, .0030, line=0, hook=lambda C, M, P, N: (mix(rgb('ffcf70'), rgb('b23a06'), ss(.0, .019, ln(P - lp))[:, None]), np.stack([M[:, 0], 2.25 + .9 * ss(.014, .0, ln(P - lp))], 1))); tube([c + A(-.012, -.040, .012), c + A(-.006, -.046, .030), lp + A(-.004, -.020, -.004)], [.0050, .0045, .0040], 'steel', 5)
    # headset: a cup on each ear, a band over the head, a microphone on the far cheek
    for s in (-1, 1):
        hx, hz = -.022, .205; S(cy((hx, s * .112, hz), .050, .018, .008, X90), 'rubber', 420, (hx, s * .112, hz), (.07, .04, .07), .0045, hide=[base]); S(cy((hx, s * .131, hz), .040, .010, .006, X90, n=8), 'gun', 260, (hx, s * .131, hz), (.06, .03, .06), .0040); S(tor((hx, s * .139, hz), .029, .0050, X90), 'orange', 200, (hx, s * .139, hz), (.045, .02, .045), .0036); S(cy((hx, s * .141, hz), .014, .004, .002, X90), 'lens', 60, (hx, s * .141, hz), .025, .0036, line=0)
    arch = And(tor((-.024, 0, .238), .124, .0095, X90, sq=(.9, 1.12, 1)), pl((0, 0, -1), -.225)); solid(arch, 'gun', 300, (-.06, -.15, .2), (.02, .15, .40), .0042); tube([(-.012, .134, .180), (.045, .122, .115), (.112, .070, .078)], [.0050, .0045, .0040], 'gun', 5); S(ell((.118, .062, .076), (.014, .010, .009)), 'rubber', 70, (.118, .062, .076), .025, .0036)
    return close('SHead', HK)
HK = 1.06
def hair():
    """Swept up and back as if by a blast: long flat locks with combed strands, ash-grey at the root, singed at some tips."""
    base = face_f()[0]; g = np.random.default_rng(11); locks = []; cap = And(Grow(base, .009), lambda P: .272 + .062 * ss(-.02, .06, P[:, 0]) - .012 * np.cos(P[:, 1] * 60) * ss(.0, .06, P[:, 0]) + .022 * (fbm(P, 70, 5) - .5) - .75 * np.maximum(0, -P[:, 0] - .005) - P[:, 2], k=.012)
    def lock(a, el, L, r, bend, flat=.62):
        a, el = math.radians(a), math.radians(el); d = np.array((math.cos(a) * math.cos(el), -math.sin(a) * math.cos(el), math.sin(el))); o = np.array((-.016, 0, .285)) + d * (.080, .072, .078); T = np.linspace(0, 1, 9); p = np.array([o + d * L * t + np.array(bend) * L * t * t for t in T], F)
        tv = d + np.array(bend) * .7; sd = np.cross(tv, np.array((-.5, 0, .3)) + d); sd = unit(sd if np.linalg.norm(sd) > .1 else np.array((0, 1., 0))).astype(F); nn = unit(np.cross(tv, sd)).astype(F); ph, tw = g.random() * 6, g.uniform(-5, 5)
        def f(P):
            best = None
            for i in range(8):
                ba = p[i + 1] - p[i]; q = P - p[i]; h = np.clip(q @ ba / float(ba @ ba), 0, 1); w = q - h[:, None] * ba; dd = (w * w).sum(1)
                if best is None: best, t, W = dd, h / 8, w
                else: m = dd < best; best = np.where(m, dd, best); t = np.where(m, (i + h) / 8, t); W = np.where(m[:, None], w, W)
            x, y = W @ sd, W @ nn; R0 = r * np.interp(t, (0, .22, .45, .70, .88, 1), (.85, 1, .92, .60, .28, .015)); l = np.sqrt(np.maximum(best + y * y * (1 / flat ** 2 - 1), 1e-12)); k = np.clip(l / np.maximum(R0, .004), 0, 1); return (l - R0 * (1 + .10 * np.sin(x / r * 9.5 + ph + tw * t) * k + .05 * np.sin(x / r * 19 + ph * 2 + tw * t) * k)) * .72
        locks.append(f)
    e = lambda x: x * g.random(); q = lambda a: math.sin(math.radians(a))
    for a in np.linspace(-74, 74, 11): lock(a, 27 + e(7), .085 + e(.025), .021, (-1.05 - e(.3), -.35 * q(a), .75 + e(.3)))              # the hairline
    for a in np.linspace(-58, 58, 7): lock(a, 50, .120 + e(.035), .030, (-.95 - e(.3), -.18 * q(a), .30 + e(.25)))                      # off the forehead, bent back
    for a in np.linspace(-80, 80, 6): lock(a + 7, 72, .150 + e(.045), .035, (-.95, -.30 * q(a), .10 + e(.25)))
    for a in (95, -95, 122, -122, 150, -150, 180): lock(a, 48 + e(14), .185 + e(.06), .037, (-.55, .02 * q(-a), -.05 + e(.20)))
    for a in (98, -98, 125, -125, 152, -152, 180): lock(a, 20 + e(12), .165 + e(.06), .035, (-.52, .06 * q(a), .02 + e(.16)))
    for a in (112, -112, 138, -138, 165, -165): lock(a, -8 - e(8), .125 + e(.04), .032, (-.40, .05 * q(a), -.10 + e(.2)))
    for a in (125, -125, 155, -155, 180): lock(a, -34, .080 + e(.03), .028, (-.35, 0, -.35))
    for s in (-1, 1): lock(s * 78, -4, .085, .020, (-.10, 0, -.55))                                    # sideburns
    f0 = U(cap, *locks, k=.004); f = Cut(f0, Grow(base, .002), k=0)
    def coat(C, M, P, N):
        d = ln(P - A(-.02, 0, .27)); t = ss(.10, .25, d)[:, None]; u = unit(P - A(-.03, 0, .25)); st = vn(u, 34, 3) * .6 + vn(u, 71, 4) * .4; C = C * mix(.60, 1.10, t) * (.62 + .74 * st)[:, None]; C = mix(C, C * rgb('aab4dc') * 1.12, .45 * (1 - t)); burn = ss(.27, .33, d + .05 * (fbm(P, 7, 3) - .5)) * ss(.50, .62, fbm(P, 5, 21)); return mix(C, rgb('2a2322'), (burn * .85)[:, None]), M
    solid(f, 'hairw', 10000, (-.46, -.32, .04), (.22, .32, .66), .0042, hook=coat, hide=[Grow(base, .003)]); return close('SHair', HK)

# ---- the far arm: his own, in a sleeve and a glove
def arm():
    b = U(ell((0, 0, -.02), (.056, .054, .066)), rc((0, 0, .0), (0, 0, -.225), .050, .042), ell((.010, 0, -.105), (.046, .044, .070)), k=.02); solid(creases(b, 105, .0036, -.23, -.05, 2), 'suit', 620, (-.09, -.09, -.3), (.09, .09, .07), .0048)
    dome = ell((.0, -.008, -.006), (.082, .076, .082), cut=.05, seed=8, k=.006); pad = And(Cut(dome, Grow(dome, -.014)), above(-.040, 0, -.25), pl((0, 1, 0), .030), k=.005); pad = Line(pad, lambda P: P[:, 2] - .012 + .3 * P[:, 0], .003, .005); solid(pad, 'orange', 900, (-.1, -.11, -.1), (.1, .06, .1), .0042); solid(And(Grow(dome, .004), Neg(Grow(dome, -.017)), lambda P: np.abs(P[:, 2] + .038 - .25 * np.abs(P[:, 1])) - .008, pl((0, 1, 0), .030), k=.003), 'gun', 320, (-.1, -.11, -.1), (.1, .06, .03), .0040); rivets(dome, [((x, -.3, z), (0, 1, 0)) for x, z in ((-.045, -.005), (.045, -.012), (.0, .045))], .0065)
    solid(And(Grow(b, .010), lambda P: np.abs(P[:, 2] + .135) - .020, k=.004), 'paint', 260, (-.08, -.08, -.17), (.08, .08, -.1), .0046, team=True, hide=[b]); return close('SArm')
def fore():
    b = U(rc((0, 0, 0), (0, 0, -.22), .042, .031), ell((.006, 0, -.070), (.044, .043, .070)), k=.02); solid(And(creases(b, 125, .0030, -.13, .04, 7), above(-.130)), 'suit', 420, (-.07, -.07, -.16), (.07, .07, .07), .0045); solid(And(b, below(-.115)), 'skin', 200, (-.06, -.06, -.28), (.06, .06, -.09), .0045)
    gl = And(Grow(b, .009), lambda P: np.abs(P[:, 2] + .205) - .035, k=.004); solid(gl, 'leatherd', 330, (-.07, -.07, -.26), (.07, .07, -.15), .0042, hide=[b]); solid(And(Grow(b, .014), lambda P: np.abs(P[:, 2] + .196) - .009, k=.003), 'orange', 200, (-.07, -.07, -.22), (.07, .07, -.17), .004, hide=[Grow(b, .004)])
    pt = And(Grow(b, .013), lambda P: np.maximum.reduce([np.abs(P[:, 2] + .070) - .046, P[:, 1] + .004]), k=.004); solid(pt, 'gun', 420, (-.08, -.08, -.13), (.08, .03, .0), .0042, hide=[Grow(b, .002)]); p, n = on(pt, (.0, -.4, -.070), (0, 1, 0)); S(bx(p, (.018, .005, .028), .003), 'lens', 90, p, .045, .0036, line=0, hook=lambda C, M, P, N: (mix(rgb('0a3a52'), rgb('5cecff'), ((np.sin(P[:, 2] * 520) > 0) * .7 + .15)[:, None]), M * 0 + A(.15, 2.4))); return close('SFore')
def hand():
    palm = U(ell((.050, -.004, 0), (.056, .026, .046), cut=.06, seed=41, k=.008), rc((-.028, 0, 0), (.03, 0, 0), .031, .034), k=.02); f = []
    for i in range(4): z = .039 - i * .0255; s = .012 * (1.5 - i) * .5; a, b_, c, e = (.086, -.012, z * .95), (.128, -.018, z + s * .4), (.146, .010, z + s * .7), (.128, .036, z + s); f.append(U(rc(a, b_, .0160, .0148), rc(b_, c, .0148, .0135), rc(c, e, .0135, .0110), ell(b_, (.0165, .0160, .0150)), k=.004))
    f.append(U(rc((.018, .008, -.036), (.062, .026, -.056), .0190, .0165), rc((.062, .026, -.056), (.098, .044, -.050), .0165, .0130), k=.006)); g = U(palm, U(*f, k=.002), k=.010); tip = lambda P: P[:, 0] * 0 + np.where((P[:, 1] > .012) & (P[:, 0] > .10), 1., 0.)
    solid(g, 'leatherd', 2600, (-.07, -.06, -.09), (.18, .07, .08), .0036, hook=lambda C, M, P, N: (mix(C, rgb('c98f70') * (.8 + .4 * fbm(P, 50, 2))[:, None], tip(P)[:, None]), M)); solid(And(Grow(g, .006), pl((0, 1, 0), -.010), bx((.050, -.03, 0), (.030, .04, .040), .008), k=.003), 'gun', 330, (.0, -.06, -.06), (.1, .0, .06), .0038, hide=[Grow(g, -.002)])
    for i in range(4): z = (.039 - i * .0255) * .97; solid(And(Grow(g, .005), pl((0, 1, 0), -.012), bx((.108, -.03, z), (.013, .04, .0095), .003), k=.002), 'orange', 70, (.085, -.06, z - .02), (.13, .0, z + .02), .0034, hide=[Grow(g, -.002)])
    return close('SHand', 1.04)

# ---- the near arm: his machine. Everything hangs down -Z, the front is +X, the camera sees -Y
Y90N = X90
def gear(c, r, h, n, dep, rot=(0, 0, 0), bev=.003):
    R = rotm(rot); C = A(*c); base = cy(c, r, h, bev, rot)
    def f(P): q = (P - C) @ R; a = np.arctan2(q[:, 1], q[:, 0]); return base(P) + dep * ss(-.25, .25, np.sin(a * n)) * 1.
    return f
def mpad():
    """Shoulder plates over the drive, origin in the shoulder joint."""
    dome = ell((.0, -.026, .010), (.126, .108, .118), cut=.035, seed=18, k=.004); edge = lambda P: P[:, 2] + .040 + .34 * np.minimum(0, P[:, 1] + .03) * -1 * 0 + .30 * np.abs(P[:, 1] + .02) - .05 * np.abs(P[:, 0]) * 0
    sh = And(Cut(dome, Grow(dome, -.016)), lambda P: -edge(P), pl((0, 1, 0), .035), k=.004); sh = Line(Line(sh, lambda P: edge(P) - .034, .0032, .007), lambda P: np.abs(P[:, 0]) - .052 - .12 * P[:, 2], .0028, .005 * 1.0)
    solid(sh, 'orange', 1700, (-.16, -.16, -.13), (.16, .06, .16), .0042, hook=hazard(30, (1, 0, 1), lim=lambda P: ss(.034, .031, edge(P))))
    solid(And(Grow(dome, .007), Neg(Grow(dome, -.020)), lambda P: np.abs(edge(P) + .001) - .0075, pl((0, 1, 0), .035), k=.003), 'steel', 700, (-.16, -.16, -.13), (.16, .06, .10), .0040)
    low = And(Cut(Grow(dome, -.012), Grow(dome, -.026)), lambda P: edge(P) - .0, lambda P: -.040 - edge(P), pl((0, 1, 0), .02), k=.004); solid(low, 'gun', 620, (-.16, -.16, -.17), (.16, .06, .08), .0044)
    solid(And(Grow(dome, .010), lambda P: np.abs(P[:, 0]) - .012, lambda P: .052 - edge(P), pl((0, 1, 0), .035), k=.004), 'steel', 360, (-.04, -.16, -.0), (.04, .06, .16), .0040, hide=[Grow(dome, -.004)])
    p, n = on(dome, (.0, -.5, .045), (0, 1, 0)); S(And(Grow(dome, .006), bx((.0, -.1, .046), (.060, .09, .030), .010), k=.003), 'paint', 420, (.0, -.11, .046), (.08, .07, .05), .0040, team=True, hide=[Grow(dome, -.008)]); rivets(dome, [((x, -.3, z), (0, 1, 0)) for x, z in ((-.076, .008), (.076, .008), (-.060, .072), (.060, .072))], .009)
    for x in (-.028, 0, .028): solid(rc((x - .045, .000, .118 - 2 * x * x), (x - .062, .004, .162), .0115, .0125), 'gun', 110, (x - .09, -.03, .08), (x - .02, .035, .19), .004); solid(cy((x - .0625, .004, .1735), .0090, .003, .001, (0, -.37, 0)), 'hot', 30, (x - .08, -.015, .16), (x - .045, .02, .19), .0035, line=0)
    return close('MPad')
def marm():
    S(cy((0, -.010, 0), .066, .060, .008, X90), 'gun', 620, (0, -.01, 0), (.09, .09, .09), .0045); S(gear((0, -.074, 0), .058, .010, 14, .007, X90), 'steel', 560, (0, -.074, 0), (.08, .03, .08), .0036); S(cy((0, -.088, 0), .032, .008, .005, X90), 'orange', 160, (0, -.088, 0), .045, .004); S(cy((0, -.097, 0), .014, .004, .002, X90, n=6), 'steel', 50, (0, -.097, 0), .025, .0036)
    # frame, two pistons with bright rods, cables
    fr = Cut(U(bx((0, .018, -.125), (.030, .014, .115), .006), bx((0, -.040, -.125), (.026, .012, .115), .006), bx((0, -.01, -.075), (.034, .045, .014), .005), bx((0, -.01, -.175), (.034, .045, .014), .005)), *[cy((0, 0, z), .013, .09, .001, X90) for z in (-.108, -.142)]); solid(fr, 'gun', 900, (-.06, -.08, -.26), (.06, .06, .01), .0042)
    for s in (-1, 1):
        x = s * .050; solid(cy((x, -.012, -.092), .0225, .058, .005), 'orange', 330, (x - .04, -.05, -.17), (x + .04, .03, -.02), .0042); solid(cy((x, -.012, -.152), .0255, .009, .003), 'gun', 110, (x - .04, -.05, -.17), (x + .04, .03, -.13), .004); solid(rc((x, -.012, -.140), (x * .85, -.012, -.232), .0115, .0115), 'plate', 120, (x - .03, -.04, -.26), (x + .03, .02, -.13), .004, hook=lambda C, M, P, N: (mix(C, rgb('d8dee2'), .5), M * 0 + A(.16, 1)))
    cable([(-.020, -.060, .01), (-.052, -.068, -.07), (-.030, -.070, -.155), (-.012, -.062, -.225)], .0095); cable([(.018, -.060, .0), (.046, -.074, -.09), (.030, -.074, -.17), (.010, -.066, -.225)], .0080, 'orange'); return close('MArm')
def octo(z, h, r0, r1, bev=.008, k=0): return cy((0, 0, z), r0, h, bev, (0, 0, math.pi / 8), r2=r1, n=8)
def mfore():
    """Forearm: drive housing, plates, three exhausts at the back. Origin in the elbow."""
    S(cy((0, -.010, 0), .055, .062, .008, X90), 'steel', 560, (0, -.01, 0), (.08, .09, .08), .0044); S(cy((0, -.078, 0), .038, .008, .005, X90), 'gun', 170, (0, -.078, 0), .055, .004); S(cy((0, -.087, 0), .020, .004, .002, X90), 'hot', 60, (0, -.087, 0), .035, .0038, line=0)
    hs = octo(-.118, .078, .098, .066); hs = U(hs, cy((0, 0, -.045), .058, .03, .006), k=.01); solid(Line(Line(hs, lambda P: P[:, 2] + .182, .0032, .006), lambda P: P[:, 2] + .070, .0028, .005), 'gun', 1300, (-.13, -.13, -.21), (.13, .13, -.0), .0048)
    sl = lambda P: .066 + (.098 - .066) * np.clip((-.040 - P[:, 2]) / .156, 0, 1)
    top = And(Grow(hs, .016), lambda P: np.maximum.reduce([np.abs(P[:, 2] + .122) - .056, np.abs(P[:, 0] - .010) - .058 - .10 * (-.122 - P[:, 2]), P[:, 1] + .035]), k=.005); top = Cut(top, bx((.010, -.12, -.118), (.036, .05, .036), .004)); solid(top, 'orange', 1200, (-.1, -.14, -.2), (.12, .0, -.04), .0042, hide=[Grow(hs, -.002)], hook=hazard(30, (1, 0, 1), lim=lambda P: ss(-.148, -.153, P[:, 2])))
    S(And(Grow(hs, .008), bx((.010, -.10, -.118), (.034, .05, .034), .003)), 'paint', 200, (.010, -.09, -.122), (.04, .06, .045), .0042, team=True, hide=[Grow(hs, -.002)])
    ft = And(Grow(hs, .015), lambda P: np.maximum.reduce([np.abs(P[:, 2] + .118) - .050, np.abs(P[:, 1]) - .034, .02 - P[:, 0]]), k=.005); solid(ft, 'plate', 480, (.0, -.06, -.19), (.14, .06, -.05), .0044, hide=[Grow(hs, -.002)])
    for z in (-.095, -.145): p, n = on(ft, (.4, 0, z), (-1, 0, 0)); screw(p - n * .001, n, .010)
    for x, z in ((-.034, -.082), (.054, -.082), (-.040, -.164), (.060, -.164)): p, n = on(top, (x, -.4, z), (0, 1, 0)); screw(p - n * .001, n, .0075)
    for i, y in enumerate((-.045, .0, .045)):                                             # exhausts
        solid(U(rc((-.070, y, -.150), (-.112, y, -.100), .0165, .0165), rc((-.112, y, -.100), (-.125, y, -.030), .0165, .0185), k=.004), 'steel', 260, (-.16, y - .03, -.19), (-.04, y + .03, .0), .0044, hook=lambda C, M, P, N: (mix(C, rgb('7a4a9a') * .5 + rgb('c07030') * .5, (ss(-.09, -.03, P[:, 2]) * .45)[:, None]), M)); solid(cy((-.1275, y, -.0145), .0135, .003, .001, (0, -.18, 0)), 'hot', 40, (-.15, y - .02, -.03), (-.105, y + .02, .0), .0036, line=0)
    cable([(-.02, -.066, .010), (-.056, -.088, -.045), (-.070, -.080, -.110)], .0085); return close('MFore')
def mrotor():
    """The ring between forearm and fist. It spins round the arm."""
    r = Cut(cy((0, 0, -.225), .106, .028, .006), cy((0, 0, -.225), .060, .05, .001)); cuts = [bx((math.cos(a) * .106, math.sin(a) * .106, -.225), (.020, .0125, .040), .003, (0, .0, a + .5)) for a in [i * math.tau / 10 for i in range(10)]]; solid(Cut(r, *cuts, k=.002), 'steel', 1900, (-.13, -.13, -.27), (.13, .13, -.18), .0042); solid(cy((0, 0, -.225), .090, .022, .002), 'hot', 240, (-.12, -.12, -.26), (.12, .12, -.19), .006, line=0)
    for z in (-.196, -.254): solid(tor((0, 0, z), .100, .0065), 'gun', 420, (-.12, -.12, z - .02), (.12, .12, z + .02), .0040)
    for i in range(5): a = i * math.tau / 5 + .31; q = A(math.cos(a) * .104, math.sin(a) * .104, -.225); S(bx(tuple(q), (.008, .014, .016), .003, (0, 0, a)), 'orange', 70, q, .03, .0038)
    return close('MRotor')
def msleeve():
    solid(Cut(cy((0, 0, -.330), .056, .110, .004), cy((0, 0, -.44), .047, .02, .001)), 'gun', 360, (-.08, -.08, -.46), (.08, .08, -.20), .0055)
    for z in (-.300, -.345, -.390): solid(tor((0, 0, z), .056, .0045), 'orange', 160, (-.07, -.07, z - .015), (.07, .07, z + .015), .004)
    return close('MSleeve')
def mrod():
    solid(cy((0, 0, -.330), .034, .120, .004), 'plate', 200, (-.05, -.05, -.47), (.05, .05, -.19), .0055, hook=lambda C, M, P, N: (mix(C, rgb('dfe5e8'), .55), M * 0 + A(.14, 1)))
    for i in range(3): a = i * math.tau / 3 + .5; x, y = math.cos(a) * .043, math.sin(a) * .043; solid(rc((x, y, -.22), (x, y, -.445), .0085, .0085), 'steel', 90, (x - .02, y - .02, -.47), (x + .02, y + .02, -.19), .0042)
    return close('MRod')
def mfist():
    """The fist, origin where it leaves the forearm. Knuckles point down, the back of the hand is -Y, the thumb is in front."""
    wr = cy((0, 0, -.022), .078, .024, .006, r2=.088); solid(wr, 'gun', 460, (-.11, -.11, -.06), (.11, .11, .02), .0046); solid(tor((0, 0, -.030), .084, .0085), 'rubber', 260, (-.11, -.11, -.05), (.11, .11, -.01), .0044)
    palm = bx((0, .004, -.118), (.106, .074, .082), .020); palm = Line(palm, lambda P: P[:, 2] + .080, .0035, .006); solid(palm, 'gun', 1100, (-.14, -.11, -.22), (.14, .11, -.02), .0050)
    W = .0545
    for i in range(4):                                                                # index in front, little finger behind
        x = .0815 - i * W; k = (0, .006, .002, -.010)[i]; w = W * .47; z0 = -.196 - k
        kn = cy((x, -.040, z0), .034, w, .006, Y90); solid(kn, 'gun', 380, (x - .04, -.085, z0 - .045), (x + .04, .005, z0 + .045), .0042); cap = And(Grow(bx((x, -.048, z0 - .014), (w * .86, .030, .026), .009), 0), Neg(cy((x, -.040, z0), .024, w * 2, .001, Y90))); solid(cap, 'steel', 330, (x - .04, -.09, z0 - .055), (x + .04, -.005, z0 + .025), .0040)
        s1 = bx((x, .012, z0 - .016), (w, .034, .024), .007); s2 = bx((x, .066, z0 + .012), (w * .96, .024, .038), .008); s3 = bx((x, .078, z0 + .064), (w * .90, .020, .028), .007); solid(U(s1, s2, s3), 'gun', 760, (x - .04, -.03, z0 - .055), (x + .04, .11, z0 + .11), .0046); solid(cy((x, .050, z0 - .012), .0235, w * 1.01, .003, Y90), 'steel', 170, (x - .04, .015, z0 - .05), (x + .04, .085, z0 + .025), .0044)
        S(cy((x, -.040, z0 - .0415), .0105, .0035, .001), 'hot', 60, (x, -.040, z0 - .0415), .018, .0034, line=0); S(tor((x, -.040, z0 - .040), .0135, .0036), 'steel', 90, (x, -.040, z0 - .040), .022, .0032)
    # thumb across the front
    solid(U(cy((.112, .020, -.085), .033, .028, .006, X90), bx((.128, .026, -.128), (.020, .025, .040), .008, (0, .10, 0)), k=.004), 'gun', 520, (.06, -.05, -.18), (.17, .08, -.04), .0046); solid(bx((.124, .036, -.184), (.021, .024, .030), .008, (.0, -.15, 0)), 'gun', 260, (.08, -.01, -.23), (.17, .08, -.14), .0044); solid(bx((.142, .024, -.126), (.012, .021, .030), .006, (0, .10, 0)), 'orange', 200, (.11, -.02, -.17), (.17, .06, -.08), .0040); solid(cy((.126, .030, -.158), .0225, .026, .004, X90), 'steel', 190, (.09, -.01, -.19), (.16, .07, -.125), .0042)
    # back of the hand: armour, and the charge that fires the last blow
    bk = And(bx((-.004, -.078, -.112), (.092, .020, .066), .012), lambda P: np.abs(P[:, 0] + .004) - .096 - .30 * (P[:, 2] + .112), k=.003); bk = Cut(bk, cy((-.004, -.105, -.108), .046, .03, .002, X90)); solid(bk, 'orange', 1100, (-.12, -.12, -.20), (.12, -.04, -.02), .0042, hook=hazard(30, (1, 0, 1), lim=lambda P: ss(-.150, -.156, P[:, 2])))
    c = (-.004, -.092, -.108); solid(Cut(cy(c, .045, .014, .004, X90), cy((-.004, -.106, -.108), .034, .012, .001, X90)), 'steel', 520, (-.06, -.12, -.17), (.06, -.07, -.05), .0036)
    def core(C, M, P, N): r = np.sqrt((P[:, 0] + .004) ** 2 + (P[:, 2] + .108) ** 2); a = np.arctan2(P[:, 2] + .108, P[:, 0] + .004); t = ss(.034, .004, r); bar = (np.abs(np.sin(a * 1.5)) < .16) & (r > .010); C = mix(mix(rgb('ff5a10'), rgb('ffe09a'), t[:, None]), rgb('2a0c04'), (bar * .85)[:, None]); return C, np.stack([M[:, 0] * 0 + .2, np.where(bar, .0, 2.6 + 1.3 * t)], 1).astype(F)
    solid(ell((-.004, -.094, -.108), (.035, .010, .035)), 'hot', 360, (-.05, -.115, -.155), (.045, -.08, -.06), .0034, line=0, hook=core)
    for x, z in ((-.078, -.062), (.070, -.062), (-.070, -.160), (.062, -.160)): rivet((x, -.0985, z), (0, -1, 0), .0095, 'steel')
    solid(And(Grow(palm, .006), lambda P: np.abs(P[:, 2] + .060) - .010, k=.002), 'paint', 330, (-.13, -.1, -.08), (.13, .1, -.04), .0045, team=True, hide=[palm]); return close('MFist', FK)
FK = 1.12

# ---- legs
def thigh():
    b = U(ell((0, 0, -.03), (.082, .074, .080)), rc((0, 0, -.04), (.006, 0, -.300), .074, .054), ell((.022, 0, -.120), (.062, .060, .110)), k=.03); solid(creases(b, 70, .0040, -.30, -.03, 6), 'suit', 980, (-.12, -.11, -.38), (.12, .11, .08), .0056)
    pt = And(Grow(b, .014), lambda P: np.maximum.reduce([np.abs(P[:, 2] + .150) - .070 + .5 * np.maximum(0, np.abs(P[:, 1]) - .03), .012 - P[:, 0]]), k=.005); pt = Line(pt, lambda P: np.abs(P[:, 2] + .150) - .040, .003, .005); solid(pt, 'paint', 700, (-.02, -.12, -.25), (.14, .12, -.05), .0046, hide=[b], team=True)
    for z in (-.105, -.200): solid(And(Grow(b, .010), lambda P, z=z: np.abs(P[:, 2] - z + .10 * P[:, 0]) - .010, k=.003), 'leatherd', 240, (-.11, -.11, z - .04), (.11, .11, z + .04), .0046, hide=[b])
    q = A(-.012, -.084, -.150); S(bx(tuple(q), (.032, .018, .050), .008), 'leather', 240, q, .075, .0046); S(bx(tuple(q + A(0, -.004, .034)), (.034, .019, .015), .005), 'leatherd', 110, q + A(0, 0, .034), .05, .0044); rivet(q + A(0, -.023, .028), (0, -1, 0), .007, 'brass'); return close('SThigh')
def shin():
    b = U(rc((0, 0, 0), (-.004, 0, -.270), .056, .040), ell((-.022, 0, -.095), (.052, .050, .085)), k=.025); solid(creases(b, 85, .0035, -.17, -.04, 4), 'suit', 520, (-.10, -.09, -.34), (.09, .09, .07), .0054)
    kn = ell((.014, 0, .004), (.074, .066, .082), cut=.10, seed=9, k=.006); pad = And(Cut(kn, Grow(kn, -.016)), pl((-1, 0, 0), -.018), k=.004); pad = Line(pad, lambda P: P[:, 2] - .030, .003, .006); solid(pad, 'orange', 820, (-.01, -.1, -.11), (.11, .1, .11), .0042); solid(And(Grow(kn, .007), bx((.09, 0, -.008), (.05, .030, .026), .008), k=.003), 'steel', 200, (.03, -.05, -.05), (.13, .05, .04), .0040, hide=[Grow(kn, -.010)])
    # greave: a keeled plate, side rails, buckles in team colour
    gr = And(Grow(b, .019), lambda P: np.maximum.reduce([np.abs(P[:, 2] + .165) - .085, .006 - P[:, 0] + .10 * (P[:, 2] + .165)]), k=.005); keel = lambda P: gr(P) - .010 * np.exp(-(P[:, 1] / .012) ** 2) * ss(-.09, -.12, P[:, 2]) * (P[:, 0] > 0); solid(Line(keel, lambda P: P[:, 2] + .205 - .5 * np.abs(P[:, 1]), .003, .006), 'gun', 900, (-.03, -.1, -.27), (.12, .1, -.06), .0044, hide=[b])
    solid(And(Grow(b, .024), lambda P: np.abs(P[:, 2] + .125 + .08 * P[:, 0]) - .013, k=.004), 'paint', 330, (-.11, -.11, -.17), (.11, .11, -.08), .0046, team=True, hide=[b]); solid(And(Grow(b, .013), lambda P: np.abs(P[:, 2] + .215) - .011, k=.003), 'leatherd', 240, (-.1, -.1, -.24), (.1, .1, -.19), .0044, hide=[b])
    q = A(.0, -.082, -.125); S(Cut(bx(tuple(q), (.016, .006, .018), .003), bx(tuple(q), (.008, .02, .010), .002)), 'steel', 110, q, .035, .0036); return close('SShin')
def boot():
    up = U(rc((-.012, 0, .050), (-.012, 0, -.030), .054, .056), ell((.045, 0, -.036), (.090, .054, .042)), rc((.0, 0, -.045), (.112, 0, -.052), .050, .040), k=.035); up = And(up, pl((0, 0, -1), .080), k=.006); laces = lambda P: up(P) - .0032 * np.abs(np.sin((P[:, 0] - P[:, 2]) * 95)) * (np.abs(P[:, 1]) < .022) * ss(.0, .02, P[:, 0]) * ss(.095, .080, P[:, 0]); solid(laces, 'leatherd', 1000, (-.1, -.08, -.1), (.18, .08, .13), .0044)
    toe = lambda P: .082 + .25 * (P[:, 2] + .04) - P[:, 0]; tc = And(Grow(up, .008), toe, k=.004); tc = Line(tc, lambda P: P[:, 0] - .100 - .25 * (P[:, 2] + .04), .003, .005); solid(tc, 'steel', 620, (.04, -.08, -.1), (.19, .08, .02), .0040, hide=[Grow(up, -.002)])
    solid(And(Grow(up, .009), lambda P: np.maximum(P[:, 0] + .030, np.abs(P[:, 2] + .035) - .040), k=.004), 'gun', 330, (-.1, -.08, -.1), (-.01, .08, .02), .0042, hide=[up])
    for x, z, a in ((.006, .012, .5), (.044, -.006, .9)): n = unit(A(math.sin(a), 0, math.cos(a))); solid(And(Grow(up, .008), lambda P, n=n, x=x, z=z: np.abs((P - A(x, 0, z)) @ np.cross(n, A(0, 1, 0)).astype(F)) - .010, k=.003), 'orange' if x < .02 else 'leather', 240, (-.09, -.09, -.08), (.13, .09, .08), .0042, hide=[up])
    sole = lambda P: np.maximum(np.sqrt(np.maximum(np.abs(P[:, 0] - .040) - .075, 0) ** 2 + (P[:, 1] * (1.0 + .10 * (P[:, 0] < .02))) ** 2) - .062, np.abs(P[:, 2] + .083) - .020); tr = Cut(sole, *[bx((x, 0, -.103), (.0065, .1, .010), .001) for x in np.arange(-.075, .17, .030)]); solid(tr, 'rubber', 900, (-.12, -.09, -.12), (.2, .09, -.05), .0046); return close('SBoot', 1.08)
def remote():
    """The detonator, held in the far fist, its whip pointing up."""
    b = bx((0, 0, .012), (.018, .021, .058), .006); solid(b, 'gun', 330, (-.03, -.04, -.06), (.03, .04, .08), .0036); solid(And(Grow(b, .004), lambda P: np.abs(P[:, 2] - .048) - .009, k=.002), 'orange', 160, (-.03, -.04, .03), (.03, .04, .07), .0036, hide=[b], hook=hazard(60, (1, 1, 1))); solid(bx((.004, -.022, .010), (.009, .004, .012), .002), 'lens', 50, (-.02, -.035, -.01), (.025, -.01, .03), .003, line=0); solid(cy((0, 0, .076), .0125, .009, .003), 'hot', 80, (-.02, -.02, .06), (.02, .02, .095), .0034, line=0)
    tube([(.010, .012, .065), (.010, .012, .12), (.012, .012, .175)], [.0048, .0040, .0030], 'gun', 5); solid(ell((.012, .012, .182), (.008, .008, .009)), 'hot', 60, (-.01, -.01, .17), (.03, .03, .2), .0034, line=.4); return close('SRemote')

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

PARTS = dict(SHead=head, SHair=hair, SScarf=scarf, SChest=chest, SPelvis=pelvis, SPack=pack, SAnt=ant, SScarfT=scarft, SArm=arm, SFore=fore, SHand=hand, SThigh=thigh, SShin=shin, SBoot=boot, SRemote=remote, MPad=mpad, MArm=marm, MFore=mfore, MRotor=mrotor, MSleeve=msleeve, MRod=mrod, MFist=mfist, SMine=mine, SDrillTip=tip, SDrillBody=drillbody, SSpider=spider, SLegA=lega, SLegB=legb, SWeb=web, SStrand=strand); TWICE = ('SThigh', 'SShin', 'SBoot')
def _full(f):
    def g():
        global DENSE; was, DENSE = DENSE, 1
        try: return f()
        finally: DENSE = was
    return g
def _warm(f):
    """The sun and lamps of the game are stronger and colder than the light of the portrait. For the game mesh only: orange cloth and plates get a little
    more colour, skin stays below the point where it burns out to yellow, bare metal becomes darker and rougher so that the arm reads as steel."""
    def g():
        o = f()
        if os.environ.get('HI'): return o
        d = o.data.attributes['Col'].data; c = np.zeros(len(d) * 4, np.float32); d.foreach_get('color', c); c = c.reshape(-1, 4); q = c[:, :3].copy(); own = c[:, 3] > .5
        u = o.data.uv_layers['Mat'].data; m = np.zeros(len(u) * 2, np.float32); u.foreach_get('uv', m); m = m.reshape(-1, 2); glow = m[:, 1] > 1.5; iron = np.where(glow, 0, np.clip(m[:, 1], 0, 1))
        r = q[:, 0] - q[:, 2]; w = np.clip(r * 4 - .15, 0, 1) * own * ~glow; skin = np.clip((.56 - r) / .16, 0, 1) * np.clip((q[:, 0] - .55) / .2, 0, 1); l = q.mean(1, keepdims=True)
        k = 1 + w * (.28 * (1 - skin) + .04 * skin); e = np.where(glow, 1, (1 - .16 * w * skin - .08 * w * (1 - skin)) * (1 - .10 * (1 - w)) * (1 - .36 * iron))
        c[:, :3] = np.clip((l + (q - l) * k[:, None]) * e[:, None], 0, 1); d.foreach_set('color', c.ravel()); m[:, 0] += .13 * iron; m[:, 0] = np.minimum(m[:, 0], 3); u.foreach_set('uv', m.ravel()); o.data.update(); return o
    return g
for _n in PARTS:
    if _n[:2] in ('SH', 'SC', 'SS', 'SP', 'SA', 'SF', 'ST', 'SB', 'MP', 'MA', 'MF', 'MR', 'MS') and _n not in ('SSpider', 'SStrand'): PARTS[_n] = _warm(PARTS[_n])
for _n in ('SMine', 'SDrillTip', 'SDrillBody', 'SSpider', 'SLegA', 'SLegB', 'SWeb', 'SStrand'): PARTS[_n] = _full(PARTS[_n])      # his things keep every triangle
L1, L2, A1, A2 = .300, .285, .225, .220                                            # thigh, shin, upper arm, forearm
M1, M2, WR = .235, .262, .262                                                      # his machine arm: upper arm, elbow to wrist
def pose(parts, P=None):
    """Places copies of the parts in a standing pose (previews and portrait). SpindleView.cs has the live version.
    near: wrist of the machine arm, ext: how far the fist has shot out, far: the other hand."""
    P = dict(dict(lean=.14, head=(0, .02, -.1), near=(.20, -.40, .62), far=(.30, .22, .86), hf=(0, -.2, 0), hip=.640, f0=(.17, -.15, .111), f1=(-.17, .15, .111), y0=-.25, y1=.35, twist=0, ant=.25, ext=0, spin=.2, pole_1=(-.8, -.55, -.1), pole1=(-.6, .5, -.45), roll=(1, 0, .6), pad=.3, tail=(-.8, -.35, -.75)), **(P or {})); out = []
    def put(n, p, z=None, x=(1, 0, 0), m=1, R=None):
        if R is None: k = -Vector(z).normalized(); f = Vector(x); f = (f - k * f.dot(k)).normalized(); s = k.cross(f); R = Matrix((f, s, k)).transposed()
        elif isinstance(R, Matrix): R = R.to_3x3()
        else: R = Euler(R).to_matrix()
        W = Matrix.Translation(Vector(p)) @ R.to_4x4() @ Matrix.Diagonal((1, m, 1, 1))
        if n in parts: o = bpy.data.objects.new(n + '_v', parts[n].data); sc.collection.objects.link(o); o.matrix_world = W; out.append(o)
        return W
    h = Vector((-.02, 0, P['hip'])); put('SPelvis', h, R=(0, P['lean'] * .3, P['twist'] * .4)); cm = Matrix.Translation(h + Vector((0, 0, .055))) @ Euler((0, P['lean'], P['twist'])).to_matrix().to_4x4(); cr = cm.to_3x3(); put('SChest', cm.translation, R=cr); put('SScarf', cm.translation, R=cr); pk = put('SPack', cm @ Vector((-.100, 0, .215)), R=cr); put('SAnt', pk @ Vector((-.130, .085, .180)), R=(0, P['ant'] * -1, 0)); put('SScarfT', cm @ Vector((-.10, -.06, .39)), P['tail'])
    hm = put('SHead', cm @ Vector((.018, 0, .425)), R=P['head']); put('SHair', hm.translation, R=P['head'])
    for m, k, y in ((1, 'f0', 'y0'), (-1, 'f1', 'y1')):
        hip = h + Vector((0, -.066 * m, -.035)); ft = Vector(P[k]); kn, an = two(hip, ft, L1, L2, (1, -.35 * m, .1)); fw = Vector((math.cos(P[y]), math.sin(P[y]), 0)); put('SThigh', hip, kn - hip, fw, m); put('SShin', kn, an - kn, fw, m); put('SBoot', ft, R=(0, 0, P[y]), m=m)
    sh = cm @ Vector((-.005, .185, .335)); el, w = two(sh, P['far'], A1, A2, P['pole1']); put('SArm', sh, el - sh, m=-1); put('SFore', el, w - el, m=-1); q = put('SHand', w, R=P['hf'], m=-1); put('SRemote', q @ Vector((.100, .020, .012)), R=q.to_3x3() @ Matrix.Diagonal((1, -1, 1)))
    sh = cm @ Vector((-.006, -.262, .335)); el, w = two(sh, P['near'], M1, M2, P['pole_1']); a = put('MArm', sh, el - sh, P['roll']); put('MPad', sh, R=cr @ Euler((0, -P['pad'], 0)).to_matrix()); f = put('MFore', el, w - el, P['roll']); e = P['ext']; put('MRotor', f.translation, R=f.to_3x3() @ Euler((0, 0, P['spin'])).to_matrix()); put('MSleeve', f @ Vector((0, 0, -e * .32)), R=f); put('MRod', f @ Vector((0, 0, -e * .62)), R=f); put('MFist', f @ Vector((0, 0, -WR - e)), R=f)
    return out
if __name__ == '__main__':
    only = os.environ.get('ONLY'); made = {n: f() for n, f in PARTS.items() if not only or n in only.split(',')}
    for i, o in enumerate(made.values()): o.location = (i * .8, 0, 0)
    print('HERO TRIS', sum(len(o.data.polygons) * (2 if n in TWICE else 1) for n, o in made.items() if n not in ('SMine', 'SDrillTip', 'SDrillBody', 'SSpider', 'SLegA', 'SLegB', 'SWeb', 'SStrand')))
    if os.environ.get('SAVE'): bpy.ops.wm.save_as_mainfile(filepath=os.environ['SAVE'])
    else: export()

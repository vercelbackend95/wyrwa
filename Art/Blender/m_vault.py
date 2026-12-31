# blender -b --factory-startup -t 4 -P m_vault.py -- [preview.png]
# What stands in the vault of the blacksmith, at the bottom of the mine: the round door, heaps of gold, chests, his forge and anvil, stacks of bars, columns.
# Made with the tools of m_smith.py and shown with the same shader as he is, only darker (MatchView.Hoard.cs). Built at half size; feet at z = 0.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from m_smith import *
import m_hero as T_

PAINT.update({'brick': ('4a342b', '120b09', '80665a', .9, 0, .7, .5), 'block': ('45423f', '100f0f', '7d7872', .88, 0, .6, .6), 'oak': ('4b301e', '130a06', '86603d', .72, 0, .6, .7), 'dull': ('6d6a66', '1c1b1c', 'a5a29d', .42, 1, .5, .9)}); T_.PAINT.update(PAINT)
FWD = (math.pi / 2, 0, 0)                                                        # a disc turned towards the camera (-Y)

def coins(n, where, seed=1, r=.036, hook=None):
    """Loose coins as small discs. where(g) gives a place and the way the ground leans there."""
    g = np.random.default_rng(seed); V, N, T = [], [], []; K = 7
    for _ in range(n):
        p, u = where(g); u = unit(A(*u) + g.normal(0, .33, 3).astype(F)); a = unit(np.cross(u, A(.3, .9, .2))); b = np.cross(u, a); q = r * (.85 + .3 * g.random()); h = q * .20; k = len(V)
        for z, s in ((h, 1), (h * .1, 0)):
            for j in range(K): t = j / K * math.tau; e = a * math.cos(t) + b * math.sin(t); V.append(p + e * q * (.9 if s else 1) + u * z); N.append(unit(u * (1.2 if s else .15) + e * .7))
        V.append(p + u * h); N.append(u)
        for j in range(K): i = (j + 1) % K; T += [(k + j, k + i, k + 2 * K), (k + K + j, k + i, k + j), (k + K + j, k + K + i, k + i)]
    return add(Piece(np.array(V, F), np.array(T), np.array(N, F), 'gold', None, .3), hook=hook or (lambda C, M, P, N: (np.clip(C * A(1.55, 1.5, 1.35), 0, 1), M)))
def bar_(p, yaw=0, m='gold', s=.62, tilt=0):
    f0 = ingot_f(); R = rotm((tilt, 0, yaw)); c = A(*p); f = lambda P: f0(((P - c) @ R) / s) * s; e = .20 * s + .02; return solid(f, m, 60, c - e, c + e, .009, line=.6)
def bounds(x, y, z0, z1): return (-x, -y, z0), (x, y, z1)

def heap(name, w, h, seed, n, extra=True, gems=4, bed=.30, back=.35):
    """A heap of gold with cups, bars and stones stuck in it."""
    g = np.random.default_rng(seed); hs = [(0, h, w * .62)] + [(g.uniform(-.55, .55) * w, h * g.uniform(.35, .62), w * g.uniform(.25, .4)) for _ in range(4)]
    H = lambda x, y: np.maximum.reduce([a * np.exp(-(((x - c) / r) ** 2 + (y / (r * .72)) ** 2) * 1.5) for c, a, r in hs]) * ss(1.0, .72, np.abs(x) / w)
    f = lambda P: smax((P[:, 2] - H(P[:, 0], P[:, 1]) - .010 * (vn(P, 42, seed) - .5) * 2) * .62, P[:, 2] * 0 + .012 - H(P[:, 0], P[:, 1]), .004)
    f0_ = f; f = lambda P: smax(f0_(P), -P[:, 2] - .02, .004); solid(f, 'gold', 620, (-w * 1.05, -w * .62, -.05), (w * 1.05, w * .62, h * 1.15), max(.011, w * .017), line=.5, hook=lambda C, M, P, N: (C * (bed + .5 * vn(P, 34, 6))[:, None], M))
    def on_(g):
        while True:
            x, y = g.uniform(-w, w), g.uniform(-w * .5, w * back); z = float(H(A(x), A(y))[0])
            if z > .014 or g.random() < .04: break
        e = .02; dx, dy = (float(H(A(x + e), A(y))[0]) - z) / e, (float(H(A(x), A(y + e))[0]) - z) / e; return A(x, y, z - .002), (-dx, -dy, 1)
    coins(n, on_, seed + 9)
    if extra:
        for i in range(3): p, u = on_(g); bar_(p + A(0, 0, .012), g.uniform(0, 3), 'gold', .60, g.uniform(-.4, .4))
        for i in range(gems):
            p, u = on_(g); c = [('ff3a3a', 'b0121c'), ('3ac47a', '0e6a3a'), ('4a8cff', '1a3aa8'), ('c070ff', '5c1c9a')][i]; k = rotm((g.uniform(-.6, .6), g.uniform(-.6, .6), 0)); q = A(*p) + A(0, 0, .016); gem = cy(tuple(q), .034, .022, .001, (g.uniform(-.7, .7), g.uniform(-.7, .7), 0), r2=.018, n=6); solid(gem, 'stone', 40, q - .05, q + .05, .0075, line=.4, hook=lambda C, M, P, N, c=c: (mix(rgb(c[1]), rgb(c[0]), np.clip(N[:, 2] * .5 + .4, 0, 1)[:, None]), M * 0 + A(.08, .35)))
        p, u = on_(g); q = A(p[0], -w * .20, float(H(A(p[0]), A(-w * .20))[0]) + .055); R = (g.uniform(-.5, .5), g.uniform(-.7, .7), 0)
        pr = np.array([(-.115, .058), (-.100, .055), (-.085, .020), (-.04, .014), (-.01, .022), (.02, .058), (.07, .070), (.115, .074)]); cup = lambda P: Cut(lambda P: smax(np.hypot(P[:, 0], P[:, 1]) - np.interp(P[:, 2], pr[:, 0], pr[:, 1]), np.abs(P[:, 2]) - .115, .004) * .8, ell((0, 0, .125), (.060, .060, .095)), k=.004)(P); solid(At(cup, tuple(q), R, .8), 'gold', 220, q - .13, q + .13, .008, line=.6)
    return close(name)
def heapa(): return heap('VtHeapA', .80, .42, 3, 330)
def heapb(): return heap('VtHeapB', .55, .24, 8, 210)
def heapc(): return heap('VtHeapC', .34, .09, 5, 95, False)

def coffer(name, opened):
    W, D, H = .30, .185, .17; box = Cut(bx((0, 0, H), (W, D, H), .012), bx((0, 0, H * 2.1), (W - .03, D - .03, H * .4), .004)) if opened else bx((0, 0, H), (W, D, H), .012)
    plank = lambda P: .005 * (np.abs(np.sin(P[:, 2] * 46)) < .16); solid(lambda P: box(P) + plank(P), 'oak', 900, *bounds(.34, .22, -.03, .40), .009)
    for x in (-.23, 0, .23): solid(And(Cut(bx((x, 0, H), (.028, D + .012, H + .008), .006), bx((x, 0, H + .02), (.05, D - .012, H + .01), .001))), 'dull', 170, (x - .05, -.23, -.03), (x + .05, .23, .38), .009)
    solid(Cut(bx((0, 0, 2 * H - .016), (W + .012, D + .012, .018), .005), bx((0, 0, 2 * H), (W - .02, D - .02, .06), .001)), 'gold', 260, *bounds(.34, .22, .28, .37), .009)
    lid = And(shell(At(cy((0, 0, 0), D, W, .008, (0, math.pi / 2, 0)), s=(1, 1, .8)), -.026, 0), lambda P: -P[:, 2], k=.003) if 0 else And(Cut(cy((0, 0, 0), D, W, .008, (0, math.pi / 2, 0)), cy((0, 0, 0), D - .028, W - .028, .008, (0, math.pi / 2, 0))), lambda P: -P[:, 2], k=.003)
    bands = [And(Cut(cy((x, 0, 0), D + .013, .028, .004, (0, math.pi / 2, 0)), cy((x, 0, 0), D - .01, .05, .001, (0, math.pi / 2, 0))), lambda P: -P[:, 2]) for x in (-.23, 0, .23)]
    a = -1.25 if opened else 0; hinge = A(0, D, 2 * H); R = rotm((a, 0, 0)); mv = lambda f: (lambda P: f((P - hinge) @ R + A(0, D, 0))); lo, hi = ((-.34, -.05, .25), (.34, .52, .80)) if opened else ((-.34, -.24, .30), (.34, .24, .58))
    solid(mv(lambda P: lid(P) + .005 * (np.abs(np.sin(np.arctan2(P[:, 2], P[:, 1]) * 5)) < .16)), 'oak', 520, lo, hi, .010); [solid(mv(b), 'dull', 170, lo, hi, .010) for b in bands]
    c = A(0, -D - .016, 2 * H - .05); solid(Cut(bx(tuple(c), (.050, .012, .058), .012), U(cy(tuple(c + A(0, -.01, .012)), .013, .02, .001, FWD), bx(tuple(c + A(0, -.01, -.014)), (.006, .02, .022), .001))), 'gold', 180, c - .08, c + .08, .007)
    for s in (-1, 1): solid(tor((s * (W + .020), 0, H * 1.1), .050, .010, (0, math.pi / 2, 0)), 'dull', 110, (s * W - .05, -.07, .09), (s * W + .06, .07, .28), .008)
    if opened:
        fill = lambda P: smax((P[:, 2] - .33 - .075 * np.exp(-((P[:, 0] + .05) / .2) ** 2) - .012 * (vn(P, 40, 4) - .5)) * .7, bx((0, 0, .3), (W - .024, D - .024, .2), .004)(P), .003); solid(fill, 'gold', 260, *bounds(.32, .20, .20, .45), .010, line=.4)
        coins(64, lambda g: ((lambda x: A(x, g.uniform(-D + .03, D - .04), .332 + .075 * math.exp(-((x + .05) / .2) ** 2)))(g.uniform(-W + .04, W - .04)), (0, 0, 1)), 11); bar_((.10, -.06, .385), .5, 'gold', .55, .35)
    return close(name)
def chesto(): return coffer('VtChestOpen', True)
def chests(): return coffer('VtChest', False)
def stack():
    """Bars of gold, stacked like bricks."""
    g = np.random.default_rng(5)
    for r, n in enumerate((4, 3, 2)):
        for i in range(n):
            for y in (-.115, .115): bar_(((i - (n - 1) / 2) * .235 + g.uniform(-.008, .008), y + r * .012, .036 + r * .070), g.uniform(-.05, .05), 'gold', .66)
    bar_((.05, 0, .25), .7, 'gold', .66); return close('VtStack')

def door():
    """The great round door of the vault, radius 1 without its frame: iron, six gold bolts, a wheel in the middle."""
    solid(Cut(cy((0, .10, 0), 1.20, .13, .03, FWD), cy((0, 0, 0), 1.0, .5, .01, FWD)), 'block', 1200, *bounds(1.25, .28, -1.25, 1.25), .024)
    for i in range(16): a = (i + .5) * math.tau / 16; solid(At(bx((0, 0, 0), (.012, .02, .11), .004), (math.sin(a) * 1.10, -.035, math.cos(a) * 1.10), (0, a, 0)), 'black', 14, A(math.sin(a) * 1.10, -.035, math.cos(a) * 1.10) - .13, A(math.sin(a) * 1.10, -.035, math.cos(a) * 1.10) + .13, .02, line=0)
    solid(cy((0, .06, 0), .985, .08, .025, FWD), 'dull', 700, *bounds(1.03, .2, -1.03, 1.03), .024)
    for R0, r, m in ((.93, .030, 'gold'), (.60, .036, 'gold'), (1.02, .032, 'black iron')): solid(tor((0, -.02, 0), R0, r, FWD), m, 620, *bounds(1.08, .06 + r, -1.08, 1.08), .017)
    for i in range(6):
        a = i * math.tau / 6; d = A(math.sin(a), 0, math.cos(a)); solid(rc(d * .24 + A(0, -.05, 0), d * .90 + A(0, -.05, 0), .060, .060), 'black iron', 180, np.minimum(d * .24, d * .9) - A(.08, .13, .08), np.maximum(d * .24, d * .9) + A(.08, .03, .08), .016); solid(cy(tuple(d * .80 + A(0, -.05, 0)), .085, .055, .014, (0, a, 0)), 'gold', 140, d * .80 - .15, d * .80 + .12, .015)
    for i in range(24): a = (i + .5) * math.tau / 24; rivet((math.sin(a) * .765, -.018, math.cos(a) * .765), (0, -1, 0), .032, 'dull')
    solid(cy((0, -.10, 0), .22, .06, .02, FWD), 'gold', 320, *bounds(.26, .2, -.26, .26), .014); solid(tor((0, -.20, 0), .33, .026, FWD), 'dull', 420, (-.38, -.25, -.38), (.38, -.15, .38), .013)
    for i in range(3): a = i * math.pi / 3 + .3; d = A(math.sin(a), 0, math.cos(a)) * .34; solid(rc(A(0, -.20, 0) - d, A(0, -.20, 0) + d, .020, .020), 'dull', 90, A(0, -.2, 0) - np.abs(d) - .04, A(0, -.2, 0) + np.abs(d) + .04, .013)
    solid(U(cy((0, -.165, .035), .042, .02, .002, FWD), bx((0, -.165, -.045), (.020, .02, .065), .002)), 'ember', 60, (-.06, -.2, -.13), (.06, -.13, .1), .010, line=0, hook=ember('ffd27a', 'ff5a12', 2.6)); return close('VtDoor')
def forge():
    """His hearth: a brick furnace with a round mouth, an iron hood and a chimney."""
    bricks = lambda P, k=1.: .010 * np.maximum(np.abs(((P[:, 2] * 8.5) % 1) - .5) > .43, np.abs(((P[:, 0] * 3.6 + np.floor(P[:, 2] * 8.5) * .5) % 1) - .5) > .465); mouth = U(cy((0, -.2, .42), .27, .5, .01, FWD), bx((0, -.2, .27), (.27, .5, .15), .01))
    solid(lambda P: Cut(U(bx((0, .08, .42), (.56, .30, .42), .03), bx((0, .0, .06), (.66, .42, .07), .02)), Cut(mouth, bx((0, .30, .4), (1, .10, 1), 0)), k=.01)(P) + bricks(P), 'brick', 1500, *bounds(.72, .48, -.03, .92), .015)
    solid(And(Cut(mouth, U(cy((0, -.2, .42), .225, .6, .01, FWD), bx((0, -.2, .24), (.225, .6, .18), .01))), lambda P: np.abs(P[:, 1] + .235) - .030) if 0 else And(lambda P: np.abs(mouth(P) - .022) - .022, lambda P: np.abs(P[:, 1] + .235) - .030, lambda P: .13 - P[:, 2]), 'black iron', 420, (-.36, -.29, .10), (.36, -.18, .76), .013)
    solid(lambda P: smax(P[:, 2] - .20 - .07 * np.exp(-(P[:, 0] / .18) ** 2) - .05 * (vn(P, 16, 3) - .5), bx((0, 0, .15), (.26, .19, .2), .004)(P), .01), 'ember', 300, (-.29, -.22, .10), (.29, .22, .33), .013, line=0, hook=lambda C, M, P, N: (mix(rgb('2a0a05'), rgb('ffb04a'), ss(.35, .62, fbm(P, 14, 5))[:, None]), np.stack([np.full(len(P), .8, F), 2 + 2.4 * ss(.35, .6, fbm(P, 14, 5))], 1)))
    hood = lambda P: smax(smax(np.abs(P[:, 0]) - np.interp(P[:, 2], [.84, 1.25], [.52, .20]), np.abs(P[:, 1] - .08) - np.interp(P[:, 2], [.84, 1.25], [.30, .17]), .02) * .75, np.abs(P[:, 2] - 1.045) - .205, .01); solid(hood, 'dull', 420, *bounds(.6, .42, .80, 1.3), .015); solid(bx((0, .08, .87), (.56, .33, .030), .008), 'gold', 160, *bounds(.62, .45, .80, .94), .014); solid(bx((0, .08, 1.75), (.19, .16, .52), .02), 'brick', 260, (-.25, -.15, 1.2), (.25, .3, 2.32), .02, line=.5)
    for x, a in ((.62, .10), (.70, .16)): solid(rc((x, -.10, .04), (x + a * .6, .16, .98), .017, .015), 'black iron', 60, (x - .05, -.16, 0), (x + .16, .24, 1.03), .013)
    return close('VtForge')
def anvil():
    """The anvil on its oak stump; the horn points to +X."""
    solid(lambda P: cy((0, 0, .16), .205, .16, .02, r2=.18)(P) + .004 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 11 + 3 * vn(P, 5, 2)), 'oak', 420, *bounds(.25, .25, -.03, .36), .011)
    for z in (.08, .25): solid(Cut(cy((0, 0, z), .212 - (z - .16) * .08, .020, .004), cy((0, 0, z), .16, .1, .001)), 'black iron', 160, *bounds(.25, .25, z - .04, z + .04), .010)
    waist = lambda P: smax(np.abs(P[:, 0]) - np.interp(P[:, 2], [.32, .36, .42, .47, .50], [.20, .19, .105, .13, .22]), np.abs(P[:, 1]) - np.interp(P[:, 2], [.32, .36, .42, .47, .50], [.115, .11, .07, .085, .098]), .02) * .7
    body_ = U(And(waist, lambda P: np.abs(P[:, 2] - .41) - .09, k=.008), bx((-.02, 0, .545), (.235, .098, .050), .010), k=.012); horn = At(rc((.20, 0, 0), (.46, 0, .012), .075, .012), (0, 0, .555), s=(1, 1.1, .62)); solid(U(body_, horn, k=.02), 'dull', 1100, (-.30, -.15, .30), (.52, .15, .63), .0085)
    solid(bx((-.02, 0, .597), (.232, .095, .006), .002), 'steel', 90, (-.28, -.12, .57), (.24, .12, .62), .010); return close('VtAnvil')
def pillar():
    """A column of iron plates against the far wall, 2 high, ringed with gold."""
    solid(bx((0, 0, 1.0), (.135, .10, .98), .03), 'dull', 340, *bounds(.2, .16, -.02, 2.02), .018)
    for z, w, h in ((.07, .20, .07), (1.93, .20, .07), (.17, .165, .03), (1.83, .165, .03)): solid(bx((0, 0, z), (w, w * .78, h), .018), 'black iron' if h > .05 else 'gold', 130, *bounds(.25, .2, z - .1, z + .1), .014)
    for z in (.62, 1.0, 1.38):
        solid(bx((0, 0, z), (.150, .115, .030), .008), 'gold', 110, *bounds(.2, .16, z - .06, z + .06), .013)
        for x in (-.09, 0, .09): rivet((x, -.116, z), (0, -1, 0), .016, 'steel')
    for z in np.linspace(.28, 1.74, 9):
        for x in (-.105, .105): abs(z - .62) > .05 and abs(z - 1.0) > .05 and abs(z - 1.38) > .05 and rivet((x, -.101, z), (0, -1, 0), .014, 'dull')
    return close('VtPillar')
def tools():
    """A board on the wall with his hammers, tongs and the moulds for the bars. 1.3 wide."""
    solid(lambda P: bx((0, 0, .45), (.62, .025, .36), .01)(P) + .006 * (np.abs(np.sin(P[:, 2] * 19)) < .14), 'oak', 360, *bounds(.67, .06, .05, .85), .016)
    for x in (-.56, .56): solid(bx((x, -.01, .45), (.022, .032, .38), .006), 'black iron', 70, (x - .05, -.06, .03), (x + .05, .05, .87), .014)
    for x, l, w, t in ((-.40, .40, .10, 0), (-.18, .46, .075, 1), (.06, .36, .12, 0)): solid(rc((x, -.06, .72), (x + .01, -.06, .72 - l), .014, .016), 'haft', 70, (x - .04, -.10, .68 - l), (x + .05, -.02, .76), .011); solid(bx((x, -.065, .735), (w, .038, .040), .012), 'black iron' if t else 'dull', 130, (x - .15, -.12, .67), (x + .15, -.01, .80), .011); solid(bx((x, -.065, .735), (.022, .043, .046), .005), 'gold', 40, (x - .04, -.12, .67), (x + .04, 0, .80), .011)
    for s in (-1, 1): solid(U(rc((.36 + s * .035, -.055, .22), (.36 - s * .02, -.055, .56), .011, .012), rc((.36 - s * .02, -.055, .56), (.36 - s * .045, -.055, .70), .012, .016), rc((.36 - s * .045, -.055, .70), (.36, -.055, .765), .016, .010), k=.006), 'dull', 130, (.26, -.09, .19), (.47, -.02, .80), .010)
    return close('VtTools')

PARTS = dict(VtDoor=door, VtHeapA=heapa, VtHeapB=heapb, VtHeapC=heapc, VtChestOpen=chesto, VtChest=chests, VtStack=stack, VtForge=forge, VtAnvil=anvil, VtPillar=pillar, VtTools=tools)
if __name__ == '__main__':
    made = {n: f() for n, f in PARTS.items()}
    for i, o in enumerate(made.values()): o.location = (i * 1.6, 0, 0)
    print('VAULT TRIS', sum(len(o.data.polygons) for o in made.values())); export()

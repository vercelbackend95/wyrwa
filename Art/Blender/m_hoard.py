# blender -b --factory-startup -t 4 -P m_hoard.py -- [preview.png]
# The vault behind the round door, where one goes in when the smith is beaten (MatchView.Ring.cs): the door in two parts, so that it can roll aside, and a ring of gold:
# posts and chains, heaps, chests of solid gold, lamps, a throne of bars. Gold and nothing else: no stones. Built at half size like m_vault.py; feet at z = 0.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from m_vault import *
import m_hero as T_

# the chests of m_vault.py again, but of gold from lid to feet: panels of old gold, bands of bright gold
PAINT.update({'oak': ('7a4c12', '1f1002', 'd9a24a', .38, 1, .6, .9), 'dull': ('b07a26', '3a1f05', 'ffdc8a', .24, 1, .5, 1.0), 'old': ('6b4110', '1a0d02', 'c9923c', .42, 1, .7, .8)}); T_.PAINT.update(PAINT); IRON = ('6d6a66', '1c1b1c', 'a5a29d', .42, 1, .5, .9)
PAINT['lead'] = T_.PAINT['lead'] = IRON

def frame():
    """What stays in the wall: a ring of blocks, radius 1 inside, with a gold lip."""
    solid(Cut(cy((0, .10, 0), 1.20, .13, .03, FWD), cy((0, 0, 0), 1.0, .5, .01, FWD)), 'block', 1200, *bounds(1.25, .28, -1.25, 1.25), .024)
    for i in range(16): a = (i + .5) * math.tau / 16; q = A(math.sin(a) * 1.10, -.035, math.cos(a) * 1.10); solid(At(bx((0, 0, 0), (.012, .02, .11), .004), tuple(q), (0, a, 0)), 'black', 14, q - .13, q + .13, .012)
    for i in range(8): a = i * math.tau / 8; rivet((math.sin(a) * 1.10, -.030, math.cos(a) * 1.10), (0, -1, 0), .034, 'gold')
    solid(tor((0, -.02, 0), 1.02, .034, FWD), 'gold', 620, *bounds(1.09, .06, -1.09, 1.09), .017); return close('HdFrame')
def leaf():
    """The door itself, radius .985, its middle at the origin: it rolls aside like a coin."""
    solid(cy((0, .06, 0), .985, .08, .025, FWD), 'lead', 700, *bounds(1.03, .2, -1.03, 1.03), .024)
    for i in range(40): a = i * math.tau / 40; d = A(math.sin(a), 0, math.cos(a)); q = d * .985 + A(0, .03, 0); solid(At(bx((0, 0, 0), (.034, .07, .026), .006), tuple(q), (0, a, 0)), 'black iron', 14, q - .09, q + .09, .012)      # teeth on its rim
    for R0, r, m in ((.90, .030, 'gold'), (.60, .036, 'gold')): solid(tor((0, -.02, 0), R0, r, FWD), m, 620, *bounds(1.0, .06 + r, -1.0, 1.0), .017)
    for i in range(6):
        a = i * math.tau / 6; d = A(math.sin(a), 0, math.cos(a)); solid(rc(d * .24 + A(0, -.05, 0), d * .87 + A(0, -.05, 0), .060, .060), 'black iron', 180, np.minimum(d * .24, d * .9) - A(.08, .13, .08), np.maximum(d * .24, d * .9) + A(.08, .03, .08), .016); solid(cy(tuple(d * .74 + A(0, -.05, 0)), .085, .075, .02, FWD), 'gold', 90, d * .74 - A(.11, .16, .11), d * .74 + A(.11, .06, .11), .013)
    for i in range(24): a = (i + .5) * math.tau / 24; rivet((math.sin(a) * .765, -.018, math.cos(a) * .765), (0, -1, 0), .032, 'lead')
    solid(cy((0, -.10, 0), .22, .06, .02, FWD), 'gold', 320, *bounds(.26, .2, -.26, .26), .014); solid(tor((0, -.20, 0), .33, .026, FWD), 'lead', 420, (-.38, -.25, -.38), (.38, -.15, .38), .013)
    for i in range(3): a = i * math.pi / 3 + .3; d = A(math.sin(a), 0, math.cos(a)) * .34; solid(rc(A(0, -.20, 0) - d, A(0, -.20, 0) + d, .020, .020), 'lead', 90, A(0, -.2, 0) - np.abs(d) - .04, A(0, -.2, 0) + np.abs(d) + .04, .013)
    solid(U(cy((0, -.165, .035), .042, .02, .002, FWD), bx((0, -.165, -.045), (.020, .02, .065), .002)), 'ember', 60, (-.06, -.2, -.13), (.06, -.13, .1), .010, line=0, hook=ember('ffd27a', 'ff5a12', 2.6)); return close('HdLeaf')
DISC = [(math.sin(i * math.tau / 56), math.cos(i * math.tau / 56)) for i in range(56)]
def clip(p):
    """A convex polygon cut to the round opening."""
    for i in range(56):
        (ax, az), (bx_, bz) = DISC[i], DISC[(i + 1) % 56]; nx, nz = ax + bx_, az + bz; lim = nx * ax + nz * az; out = []
        for j in range(len(p)):
            u, w = p[j], p[(j + 1) % len(p)]; du, dw = lim - nx * u[0] - nz * u[1], lim - nx * w[0] - nz * w[1]
            if du >= 0: out.append(u)
            if du * dw < 0: k = du / (du - dw); out.append((u[0] + (w[0] - u[0]) * k, u[1] + (w[1] - u[1]) * k))
        p = out
        if len(p) < 3: return []
    return p
def paint(polys):
    """A painted view behind the door. Each polygon: points (x, z), depth, colour, or a colour for each place. It shines by itself, so no lamp of the room changes it."""
    V, T, K = [], [], []
    for pts, y, col in polys:
        q = clip(list(pts))
        if not q: continue
        if sum(q[i - 1][0] * q[i][1] - q[i][0] * q[i - 1][1] for i in range(len(q))) < 0: q = q[::-1]
        k = len(V); V += [A(x, y, z) for x, z in q]; K += [col(x, z) if callable(col) else col for x, z in q]; T += [(k, k + i, k + i + 1) for i in range(1, len(q) - 1)]
    K = np.clip(np.array(K, F), 0, 1); add(Piece(np.array(V, F), np.array(T), np.tile(A(0, -1, 0), (len(V), 1)), 'gold', None, 0), hook=lambda C, M, P, N: (K, M * 0 + A(.5, 2.8)))
def glow():
    """What one sees through the open door from the hall: heaps of coins in the blaze of their own gold."""
    hill = lambda x: -.40 + .36 * np.exp(-((x + .40) / .36) ** 2) + .26 * np.exp(-((x - .44) / .30) ** 2) + .05 * np.sin(x * 9)
    def hook(C, M, P, N): t = np.clip(1 - np.hypot(P[:, 0], P[:, 2] + .10) / 1.05, 0, 1); return mix(rgb('8a3c08'), rgb('ffe7a0'), ss(0, .85, t)[:, None]), M * 0 + np.stack([M[:, 0] * 0 + .5, 2.35 + 1.5 * t], 1)
    n = 14; V, T = [A(0, 0, 0)], []
    for r in range(1, n + 1):
        for j in range(56): V.append(A(DISC[j][0], 0, DISC[j][1]) * (r / n))
    for j in range(56): T.append((0, 1 + j, 1 + (j + 1) % 56))
    for r in range(n - 1):
        for j in range(56): a, b = 1 + r * 56 + j, 1 + r * 56 + (j + 1) % 56; T += [(a, a + 56, b), (b, a + 56, b + 56)]
    add(Piece(np.array(V, F), np.array(T), np.tile(A(0, -1, 0), (len(V), 1)), 'gold', None, 0), hook=hook)
    lit = lambda x, z: .35 + .65 * np.clip(1 - np.hypot(x, z + .02) / .95, 0, 1); xs = np.linspace(-1, 1, 41); paint([([(xs[i], -1), (xs[i + 1], -1), (xs[i + 1], float(hill(xs[i + 1]))), (xs[i], float(hill(xs[i])))], -.004, lambda x, z: rgb('8a4a0c') * lit(x, z)) for i in range(40)])
    def gold(C, M, P, N):      # one tone for each coin, brighter where it faces the light behind the heaps
        k = len(P) // 15; g = np.random.default_rng(4); tone = np.repeat(g.uniform(.72, 1.12, k), 15); up = np.clip(.62 + .5 * N[:, 2], .3, 1.15); l = lit(P[:, 0], P[:, 2]) * tone * up
        return np.clip(mix(rgb('c86410'), rgb('ffd070'), np.clip(l * 1.25 - .25, 0, 1)[:, None]) * (.30 + .85 * l[:, None]), 0, 1), M * 0 + A(.5, 2.85)
    places = []; g = np.random.default_rng(9)
    while len(places) < 430:
        x, z = g.uniform(-.98, .98), g.uniform(-1, .25)
        if z < hill(x) + .01 and math.hypot(x, z) < .97: places.append((x, z))
    places.sort(key=lambda q: -q[1]); it = iter(places)
    def where(g_): x, z = next(it); return A(x, -.012 - .05 * (float(hill(x)) - z), z), (g_.uniform(-.5, .5), -1, g_.uniform(.1, 1.1))
    coins(430, where, 3, .062, gold); return close('HdGlow')
def view():
    """What one sees through it from within: the hall of the smith in the light of his forge, dark against the gold."""
    fire = lambda x, z: .42 + 1.0 * math.exp(-((x + .50) ** 2 + (z + .34) ** 2) / .20) + .42 * math.exp(-((x - .56) ** 2 + (z - .22) ** 2) / .07); warm = lambda c, k=1: (lambda x, z: rgb(c) * k * min(1.6, fire(x, z)) * A(1, .93, .86)); g = np.random.default_rng(12); L = []
    for i in range(16):
        for j in range(16): a, b = -1 + i * .125, -1 + j * .125; L.append(([(a, b), (a + .125, b), (a + .125, b + .125), (a, b + .125)], 0, warm('3a2418', .8)))
    for r in range(15):      # the wall of bricks
        z = -.60 + r * .115; x = -1.1 - (r % 2) * .12
        while x < 1: w = g.uniform(.19, .27); e = [g.uniform(0, .010) for _ in range(4)]; L.append(([(x + .012 + e[0], z + .012), (x + w - e[1], z + .010 + e[1]), (x + w - e[2], z + .104 - e[2]), (x + .012 + e[3], z + .104)], -.004, warm(('9a5a36', '8a4e30', 'a8663c', '7d4a32')[g.integers(4)], g.uniform(.8, 1.05)))); x += w + .012
    for i in range(9): a, b = (-1.6 + i * .4), (-1.2 + i * .4); L.append(([(a * 1.5, -1), (b * 1.5 - .03, -1), (b * .62 - .012, -.62), (a * .62, -.62)], -.006, warm('8f8276', .95)))      # plates of the floor
    L.append(([(-1, -.62), (1, -.62), (1, -.595), (-1, -.595)], -.007, warm('5a4a3c')))
    for x in (-.93, .80): L += [([(x, -.6), (x + .13, -.6), (x + .13, .62), (x, .62)], -.010, warm('4a4440')), ([(x - .025, .56), (x + .155, .56), (x + .155, .66), (x - .025, .66)], -.012, warm('6a625a')), ([(x - .012, -.02), (x + .142, -.02), (x + .142, .02), (x - .012, .02)], -.012, warm('b8782c'))]
    L += [([(-.74, -.62), (-.26, -.62), (-.26, -.16), (-.74, -.16)], -.014, warm('a05a38')), ([(-.80, -.18), (-.20, -.18), (-.36, .06), (-.64, .06)], -.016, warm('77706a')), ([(-.62, .05), (-.38, .05), (-.38, 1), (-.62, 1)], -.015, warm('8a6048'))]      # the forge
    ring = lambda x, z, a, b, n=14: [(x + a * math.sin(i * math.tau / n), z + b * math.cos(i * math.tau / n)) for i in range(n)]
    L += [([(-.64, -.56)] + [(-.50 + .14 * math.cos(t), -.42 + .15 * math.sin(t)) for t in np.linspace(math.pi, 0, 9)] + [(-.36, -.56)], -.018, rgb('c23c08'))]
    for x, w, h in ((-.545, .055, .20), (-.455, .050, .17), (-.50, .060, .235)): L.append(([(x - w, -.55), (x + w, -.55), (x + w * .75, -.55 + h * .45), (x, -.55 + h), (x - w * .75, -.55 + h * .45)], -.020 - h * .01, rgb('ffb33c') if h < .2 else rgb('ffe9a4')))
    L += [([(.545, -.06), (.575, -.06), (.585, .14), (.535, .14)], -.018, warm('7a4a24')), ([(.52, .14), (.60, .14), (.595, .24), (.56, .36), (.52, .24)], -.020, rgb('ffc257')), ([(.542, .15), (.580, .15), (.572, .22), (.56, .28), (.545, .22)], -.022, rgb('fff3c4'))]      # a torch
    ink = lambda x, z: rgb('140c0a') + rgb('7a3a14') * max(0, min(1, (.10 - x) / .16)) * .8; L += [([(-.02, -.80), (.22, -.80), (.20, -.62), (.0, -.62)], -.024, ink), ([(.05, -.63), (.15, -.63), (.16, -.54), (.04, -.54)], -.025, ink), ([(-.03, -.545), (.23, -.545), (.23, -.46), (-.03, -.46)], -.026, ink), ([(.22, -.50), (.22, -.46), (.36, -.465)], -.026, ink)]      # his anvil
    paint(L); return close('HdView')
def steps():
    """Three steps of iron with a gold edge, up to the sill of the door. 1.7 wide."""
    for i in range(3): y, h, w = .26 - i * .13, .10 + .10 * (2 - i) * 1.0, .85 + i * .10; y = .20 - (2 - i) * .0 - i * .15; solid(bx((0, y, h / 2), (w, .15, h / 2), .012), 'lead', 160, *bounds(w + .04, .6, -.03, h + .03), .016); solid(bx((0, y - .145, h - .016), (w + .008, .018, .018), .006), 'gold', 90, (-w - .04, y - .2, h - .06), (w + .04, y - .09, h + .03), .010)
    return close('HdSteps')
def rail():
    """The rack the door rolls on, 3.2 long from the middle of the door to its place beside it."""
    solid(bx((1.0, .04, 0), (1.75, .055, .030), .008), 'black iron', 160, (-.8, -.05, -.06), (2.8, .13, .06), .016)
    for x in np.linspace(-.65, 2.65, 23): solid(bx((x, .04, .036), (.028, .05, .016), .004), 'lead', 14, (x - .05, -.03, 0), (x + .05, .11, .07), .010)
    for x in (-.7, .15, 1.0, 1.85, 2.7): solid(bx((x, .06, -.10), (.035, .05, .085), .01), 'black iron', 30, (x - .06, -.01, -.21), (x + .06, .13, 0), .013); rivet((x, .005, -.10), (0, -1, 0), .018, 'gold')
    return close('HdRail')

def post():
    """A corner post of the ring, .62 high, with a ball on top and a ring for the chains."""
    pr = np.array([(0, .105), (.035, .105), (.05, .070), (.075, .050), (.30, .040), (.42, .046), (.47, .062), (.485, .062), (.50, .040), (.53, .036)])
    solid(lambda P: smax((np.hypot(P[:, 0], P[:, 1]) - np.interp(P[:, 2], pr[:, 0], pr[:, 1])) * .75, np.abs(P[:, 2] - .265) - .265, .004), 'gold', 420, *bounds(.13, .13, -.02, .55), .009)
    solid(ell((0, 0, .575), (.066, .066, .066)), 'dull', 220, *bounds(.09, .09, .49, .66), .009)
    for z in (.13, .20, .27, .34): solid(tor((0, 0, z), .044, .010), 'dull', 80, *bounds(.07, .07, z - .03, z + .03), .007)
    for s in (-1, 1): solid(tor((s * .070, 0, .425), .024, .008, (math.pi / 2, 0, 0)), 'dull', 60, A(s * .07 - .05, -.05, .37), A(s * .07 + .05, .05, .48), .006)
    return close('HdPost')
def chain():
    """A heavy gold chain, 1 long, hanging between two posts whose rings are .425 high."""
    n = 17; sag = .10; at = lambda t: A(t - .5, 0, .425 - sag * (1 - (2 * t - 1) ** 2))
    for i in range(n):
        t = (i + .5) / n; p = at(t); d = at(min(1, t + .02)) - at(max(0, t - .02)); a = math.atan2(d[2], d[0]); f = tor((0, 0, 0), .024, .0085, (math.pi / 2, 0, 0) if i % 2 else (0, 0, 0), (1.45, 1, 1)); R = rotm((0, -a, 0)); g = lambda P, p=p, R=R, i=i: tor((0, 0, 0), .024, .0085, (math.pi / 2, 0, 0) if i % 2 else (.25, 0, 0))(((P - p) @ R) * A(.72, 1, 1))
        solid(g, 'dull', 64, p - .05, p + .05, .0055, line=.7)
    return close('HdChain')
def lamp():
    """A lamp of gold on a chain, its flame behind bars. Hangs down from z = 0."""
    for i in range(9): z = -.03 - i * .055; solid(tor((0, 0, z), .020, .007, (math.pi / 2, 0, math.pi / 2 * (i % 2)), (1, 1.5, 1)), 'dull', 44, (-.05, -.05, z - .05), (.05, .05, z + .05), .006)
    solid(cy((0, 0, -.56), .10, .022, .01, r2=.03), 'gold', 120, *bounds(.13, .13, -.60, -.52), .009); solid(cy((0, 0, -.83), .085, .020, .008), 'gold', 120, *bounds(.12, .12, -.87, -.79), .009); solid(ell((0, 0, -.885), (.03, .03, .04)), 'dull', 60, *bounds(.05, .05, -.94, -.84), .007)
    for i in range(6): a = i * math.tau / 6; d = A(math.cos(a), math.sin(a), 0) * .078; solid(rc(d + A(0, 0, -.58), d + A(0, 0, -.82), .008, .008), 'dull', 30, d + A(-.03, -.03, -.85), d + A(.03, .03, -.55), .007)
    solid(ell((0, 0, -.70), (.052, .052, .085)), 'ember', 120, *bounds(.08, .08, -.81, -.59), .009, line=0, hook=ember('fff2c0', 'ffa030', 4.6)); return close('HdLamp')
def throne():
    """The heart of the ring: a crown as wide as a man's arms on a block of gold bars."""
    for r, n in enumerate((3, 2)):
        for i in range(n):
            for y in (-.115, .115): bar_(((i - (n - 1) / 2) * .235, y, .036 + r * .070), 0, 'gold', .66)
    solid(cy((0, 0, .175), .19, .022, .012), 'old', 150, *bounds(.23, .23, .14, .21), .009); R0 = .165
    teeth = lambda P: .30 + .10 * np.abs(((np.arctan2(P[:, 1], P[:, 0]) / math.tau * 8) % 1) * 2 - 1) ** 1.2; crown = lambda P: smax(np.abs(np.hypot(P[:, 0], P[:, 1]) - R0 - .10 * np.clip(P[:, 2] - .2, 0, 1)) - .012, smax(P[:, 2] - teeth(P), .195 - P[:, 2], .004) * .6, .004); solid(crown, 'gold', 900, *bounds(.24, .24, .17, .45), .0075)
    for z in (.212, .262): solid(tor((0, 0, z), R0 + .012, .012), 'dull', 220, *bounds(.21, .21, z - .03, z + .03), .008)
    for i in range(8): a = (i + 0) * math.tau / 8; q = A(math.cos(a) * (R0 + .022), math.sin(a) * (R0 + .022), .412); solid(ell(tuple(q), (.021, .021, .021)), 'dull', 40, q - .035, q + .035, .007)
    return close('HdCrown')
def vase():
    """A great jar filled to the brim with coins."""
    pr = np.array([(0, .10), (.03, .10), (.05, .075), (.12, .13), (.24, .175), (.34, .155), (.42, .10), (.46, .10), (.485, .13), (.50, .13)]); g_ = lambda P: np.interp(P[:, 2], pr[:, 0], pr[:, 1])
    solid(lambda P: smax((np.hypot(P[:, 0], P[:, 1]) - g_(P)) * .7, np.abs(P[:, 2] - .25) - .25, .005), 'old', 700, *bounds(.21, .21, -.02, .53), .010); solid(tor((0, 0, .49), .128, .014), 'dull', 160, *bounds(.17, .17, .46, .52), .009)
    for z, r in ((.17, .152), (.30, .170)): solid(tor((0, 0, z), r, .010), 'dull', 200, *bounds(.21, .21, z - .03, z + .03), .008)
    for s in (-1, 1): solid(tor((s * .165, 0, .36), .060, .014, (math.pi / 2, 0, 0)), 'dull', 110, A(s * .165 - .09, -.04, .27), A(s * .165 + .09, .04, .45), .008)
    coins(70, lambda g: ((lambda a, r: A(math.cos(a) * r, math.sin(a) * r, .50 + .05 * (1 - (r / .12) ** 2)))(g.uniform(0, 6.283), .12 * math.sqrt(g.random())), (0, 0, 1)), 21); return close('HdJar')
def chesto_(): return coffer('HdChestOpen', True)
def chests_(): return coffer('HdChest', False)
def pile(name, w, h, seed, n, extra=True): return lambda: heap(name, w, h, seed, n, extra, 0, .95, .5)

PARTS = dict(HdFrame=frame, HdLeaf=leaf, HdGlow=glow, HdView=view, HdSteps=steps, HdRail=rail, HdPost=post, HdChain=chain, HdLamp=lamp, HdCrown=throne, HdJar=vase, HdChestOpen=chesto_, HdChest=chests_,
             HdHeapA=pile('HdHeapA', .90, .50, 13, 720), HdHeapB=pile('HdHeapB', .60, .30, 28, 390), HdHeapC=pile('HdHeapC', .36, .10, 35, 95, False))
if __name__ == '__main__':
    made = {n: f() for n, f in PARTS.items()}
    for i, o in enumerate(made.values()): o.location = (i % 5 * 2.6, 0, -(i // 5) * 2.3)
    print('HOARD TRIS', sum(len(o.data.polygons) for o in made.values())); export()

# blender -b --factory-startup -t 4 -P m_smith.py -- [preview.png]
# The blacksmith who owns the vault at the bottom of the mine: a giant of soot and scars, half hidden under an iron helm, a grey beard bound in gold,
# a leather apron, the keys of the vault at his belt, and a hammer as big as a chest. Sculpting tools: m_hero.py and m_devil.py.
# Every part has its joint at the origin and faces +X; limbs, apron and keys hang down -Z. He is built in the size of a hero; the game doubles him.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from m_devil import *
import m_hero as T_

PAINT.update({
    'soot': ('75503f', '180c09', 'b48a6e', .56, 0, .6, .5), 'gold': ('8a5a18', '241204', 'eec06a', .30, 1, .6, .9), 'apron': ('3f281b', '120a07', '93694a', .56, 0, .5, .8),
    'trouser': ('2f2b29', '0e0c0c', '5c5550', .88, 0, .5, .5), 'boot': ('2b1d16', '0c0705', '7d5a40', .5, 0, .5, .8), 'grey': ('6f6a66', '1b1818', 'b9b2aa', .7, 0, .5, .4), 'haft': ('4a2f1d', '150c07', '8f6843', .6, 0, .5, .7)})
T_.PAINT.update(PAINT)
X90 = (math.pi / 2, 0, 0)

def skin(dark=lambda P: P[:, 0] * 0, seed=2):
    """Skin of a man who has stood at the fire for a hundred years: soot in every hollow, red where the heat strikes it."""
    def hook(C, M, P, N):
        t = np.clip(dark(P) + (fbm(P, 9, seed) - .45) * 1.3, 0, 1)[:, None]; r = ss(.55, .75, fbm(P, 15, seed + 7))[:, None]; C = mix(C, C * A(1.12, .72, .62), r * .5); return mix(C, C * A(.30, .27, .27), t * .85), M
    return hook
def embers(f, pts, w=.008, seed=1, power=3.0, **k): return crack(f, pts, w, seed, power, **k)
def edging(f, r, m='gold', tris=200, box=None, h=.0055): return solid(f, m, tris, *box, h, **{}) if box else None
def plait(pts, r, n=22, turns=5):
    """A heavy braid of the beard."""
    def rad(t, a): return r * (1 - .35 * t) * (.80 + .22 * np.abs(np.sin(t * turns * math.pi + a)) + .08 * math.cos(3 * a))
    return sweep(pts, rad, 'grey', n, 9, line=.8, hook=lock)
def lock(C, M, P, N): t = ss(-.10, -.42, P[:, 2] - .1)[:, None]; s = (.7 + .6 * vn(P * A(1, 1, .25), 85, 3))[:, None]; return C * s * mix(1, A(.62, .50, .44), t), M
def strand(a, b, c, r, m='grey', flat=.6): return sweep([a, b, c], lambda t, q: r * (np.maximum(np.sin(np.clip(t * .86 + .14, 0, 1) * math.pi), 0) ** .6 + .02) * (flat + (1 - flat) * abs(math.cos(q))), m, 9, 7, line=.6, hook=lock)

# ---- head
def shead():
    skull = ell((.015, 0, .145), (.118, .100, .125), cut=.05, seed=3, k=.012); face = ell((.070, 0, .085), (.072, .078, .085), cut=.06, seed=5, k=.01); brow = Mir(rc((.112, .014, .150), (.082, .080, .152), .023, .020)); cheek = Mir(ell((.098, .052, .092), (.032, .028, .024))); nose = U(rc((.128, 0, .140), (.160, 0, .088), .015, .024), Mir(ell((.146, .020, .080), (.020, .015, .014))), k=.012); neck = rc((-.03, 0, -.10), (.0, 0, .06), .110, .098)
    f = U(U(skull, face, neck, k=.035), brow, cheek, nose, k=.014); sock = Mir(ell((.128, .038, .121), (.026, .022, .013), rot=(0, .1, .35))); g = Cut(f, sock, k=.008)
    solid(g, 'soot', 1500, (-.17, -.15, -.2), (.22, .15, .30), .0052, hook=skin(lambda P: ss(.10, .02, P[:, 0]) * .5 + .15, 4))
    for s in (-1, 1): solid(ell((.112, s * .038, .121), (.015, .014, .009)), 'ember', 60, (.08, s * .038 - .03, .10), (.14, s * .038 + .03, .145), .0045, line=0, hook=ember('fff0a0', 'ff7a1c', 5.2))
    embers(g, [(.085, -.082, .125), (.10, -.075, .085), (.095, -.078, .05)], .0065, 5); embers(g, [(.12, .055, .15), (.125, .066, .10), (.11, .07, .06)], .006, 6)
    # the helm: a beaten iron dome with a gold rim, a ridge like the back of an axe and a guard for the nose
    dome = ell((-.004, 0, .168), (.140, .124, .136), cut=.035, seed=8, k=.006); rim = lambda P: .150 - .10 * ss(.05, -.06, P[:, 0]) + .012 * np.cos(np.arctan2(P[:, 1], P[:, 0]) * 2) - P[:, 2]
    solid(And(shell(dome, -.012, .008), rim, k=.004), 'black iron', 1500, (-.18, -.16, .02), (.18, .16, .33), .0052)
    solid(And(shell(dome, -.004, .017), rim, lambda P: -rim(P) - .026, k=.004), 'gold', 620, (-.19, -.17, .02), (.19, .17, .22), .005)
    solid(U(And(Grow(dome, .030), lambda P: np.abs(P[:, 1]) - .013 - .008 * ss(.0, -.1, P[:, 0]), lambda P: .185 - .12 * ss(.05, -.06, P[:, 0]) - P[:, 2], k=.006), bx((.150, 0, .142), (.012, .014, .058), .006, (0, .16, 0))), 'gold', 640, (-.20, -.06, .02), (.20, .06, .36), .005)
    for s in (-1, 1):
        solid(And(shell(ell((.0, 0, .10), (.128, .118, .15)), -.004, .010), lambda P, s=s: -s * P[:, 1] + .02, bx((.040, s * .10, .070), (.052, .05, .080), .02, (0, .22, 0)), k=.004), 'black iron', 330, (-.08, s * .09 - .08, -.05), (.14, s * .09 + .08, .18), .005)
        claw([(-.010, s * .118, .215), (-.018, s * .170, .235), (.000, s * .205, .295), (.045, s * .205, .345)], .030, 'horn', .9)
        solid(tor((-.012, s * .128, .219), .027, .008, (0, 0, 0) if 0 else (math.pi / 2 - .3 * s, 0, 0)), 'gold', 120, (-.06, s * .128 - .04, .17), (.04, s * .128 + .04, .27), .005)
    for a in np.linspace(-2.6, 2.6, 13): d = A(math.cos(a), math.sin(a), 0); z = .163 - .10 * float(ss(.05, -.06, d[0] * .12)); p, n = on(Grow(dome, .017), A(0, 0, z) + d * .3, -d, .4); rivet(p - n * .001, n, .0075, 'steel')
    # beard: a dense core, locks over it, three plaits bound in gold
    core = U(ell((.075, 0, -.02), (.080, .095, .080)), ell((.075, 0, -.12), (.060, .080, .11)), k=.05); solid(lambda P: core(P) + .006 * np.sin(P[:, 1] * 160 + 3 * vn(P, 14, 2)), 'grey', 700, (-.05, -.14, -.28), (.2, .14, .09), .0062, hook=lock)
    r = np.random.default_rng(4)
    for i in range(26):
        a = (i % 13 / 12 - .5) * 2; row = i // 13; y = a * (.098 - .012 * row); x = .125 + .030 * row - .075 * a * a; z = .052 - .035 * row + .035 * abs(a) ** 2; l = .20 + .10 * (1 - abs(a)) + .05 * r.random()
        strand((x - .02, y, z), (x + .035 - .02 * abs(a), y * 1.18 + .012 * r.normal(), z - l * .45), (x - .005 + .02 * r.normal(), y * .86 + .02 * r.normal(), z - l), .026 + .006 * r.random())
    for s in (-1, 1): strand((.158, s * .006, .062), (.165, s * .055, .038), (.110, s * .125, -.055), .024, flat=.8); strand((.150, s * .012, .055), (.150, s * .07, .015), (.095, s * .115, -.105), .021)
    for y0, x1, z1, r0 in ((0, .115, -.44, .036), (-.062, .075, -.36, .027), (.062, .075, -.36, .027)):
        p = [(.13, y0 * .8, -.10), (.155, y0 * 1.15, -.20), (x1 + .03, y0 * 1.25, (z1 - .2) / 2 - .02), (x1, y0 * 1.1, z1)]; plait(p, r0); q = spline(p, 21)
        for i, k in ((9, 1.12), (18, .95)): d = unit(q[i + 1] - q[i - 1]) if i < 20 else unit(q[20] - q[19]); c = cy(tuple(q[i]), r0 * k, .016, .005, (0, math.atan2(d[0], d[2]), 0)); solid(c, 'gold', 150, q[i] - .06, q[i] + .06, .005)
        strand(tuple(q[-1] + A(0, 0, .01)), tuple(q[-1] - A(0, 0, .035)), tuple(q[-1] - A(.01, 0, .085)), r0 * .9)
    return close('SmHead')

# ---- body
def trunk_():
    rib = ell((.0, 0, .245), (.205, .275, .230), cut=.04, seed=11); belly = ell((.045, 0, .045), (.215, .240, .185), cut=.03, seed=12); pec = Mir(ell((.140, .115, .300), (.090, .120, .085), rot=(.12, -.2, 0), cut=.09, seed=12, k=.008)); lat = Mir(ell((-.045, .200, .245), (.125, .095, .190), rot=(.2, 0, 0), cut=.09, seed=13, k=.01)); trap = Mir(rc((-.045, .05, .500), (-.02, .27, .425), .095, .085)); hump = ell((-.115, 0, .385), (.140, .215, .150), cut=.06, seed=15); sh = Mir(ell((0, .315, .385), (.115, .100, .110), cut=.06, seed=14))
    return U(U(rib, belly, lat, trap, sh, hump, k=.05), pec, k=.016)
def schest():
    b = trunk_(); solid(b, 'soot', 2600, (-.33, -.46, -.2), (.33, .46, .66), .0078, hook=skin(lambda P: ss(.05, -.15, P[:, 0]) * .4 + ss(.2, .0, P[:, 2]) * .3, 3))
    for i, p in enumerate(([(-.02, -.36, .46), (.05, -.34, .40), (.10, -.30, .33), (.09, -.31, .24)], [(.10, -.30, .33), (.16, -.24, .35), (.20, -.20, .33)], [(.0, .36, .46), (.07, .33, .38), (.09, .30, .28)], [(-.12, -.25, .30), (-.06, -.29, .22), (-.02, -.28, .12)], [(-.15, -.12, .5), (-.18, -.17, .42), (-.17, -.22, .34)])): embers(b, p, (.0105, .008, .010, .009, .009)[i], 30 + i, 3.2)
    # bib of the apron, hung from two straps
    top = lambda P: P[:, 2] - .340 + .9 * np.maximum(0, np.abs(P[:, 1]) - .13); bib = And(shell(b, .004, .026), top, lambda P: .04 - P[:, 0], lambda P: np.abs(P[:, 1]) - .235, k=.006); solid(bib, 'apron', 1100, (-.02, -.30, -.2), (.36, .30, .40), .0072, hide=[Grow(b, .006)])
    seam = And(shell(b, .018, .034), top, lambda P: -top(P) - .024, lambda P: .05 - P[:, 0], lambda P: np.abs(P[:, 1]) - .235, k=.004); solid(seam, 'leather', 420, (.0, -.30, .15), (.36, .30, .40), .0065, hide=[Grow(b, .02)])
    for s in (-1, 1):
        st = band(b, (.0, s * .165, .3), (0, 1, .10 * s), .024, .024); solid(And(st, lambda P: .24 - P[:, 2], k=.004), 'leather', 480, (-.33, s * .17 - .10, .15), (.33, s * .17 + .10, .64), .0072, hide=[Grow(b, .006)])
        p, n = on(st, (.5, s * .155, .300), (-1, 0, 0)); solid(cy(p + n * .004, .032, .010, .006, (0, math.pi / 2, 0)), 'gold', 160, p - .06, p + .06, .0055); rivet(p + n * .012, n, .013, 'steel')
    for i in range(7): y = (i - 3) * .037; p, n = on(bib, (.5, y, .315), (-1, 0, 0)); rivet(p + n * .008, n, .0085, 'gold')
    # a chain of gold as thick as a wrist, and the lock of the vault on it
    m = 27
    for i in range(m):
        t = i / (m - 1) * 2 - 1; y = t * .215; z = .475 - .235 * (1 - abs(t) ** 1.9); q, n = on(Grow(b, .030), (.6, y, z) if abs(t) < .86 else (.5, y, z + .05), (-1, 0, 0), .9); R = (0, (0 if i % 2 else 1.25), math.atan2(n[1], n[0])); d = tor(tuple(q), .021, .0076, (math.pi / 2 * (i % 2), .5 * t, math.atan2(n[1], n[0]) + math.pi / 2), (1.25, .9, 1)); solid(d, 'gold', 70, q - .045, q + .045, .0058, line=.7)
    q, n = on(Grow(b, .040), (.6, 0, .195), (-1, 0, 0), .9); e = q; pl_ = cy(tuple(e), .062, .015, .008, (0, math.pi / 2, 0)); hole = U(cy(tuple(e + A(.01, 0, .012)), .014, .03, .001, (0, math.pi / 2, 0)), bx(tuple(e + A(.01, 0, -.012)), (.03, .007, .022), .001)); solid(Cut(pl_, hole, k=.002), 'gold', 520, e - .085, e + .085, .005); solid(ell(tuple(e - A(.004, 0, 0)), (.012, .03, .036)), 'ember', 60, e - .05, e + .05, .006, line=0, hook=ember('ffe08a', 'ff5a12', 4.0)); solid(tor(tuple(e + A(.012, 0, 0)), .054, .0065, (0, math.pi / 2, 0)), 'steel', 260, e - .085, e + .085, .005)
    return close('SmChest')
def spelvis():
    b = U(ell((.02, 0, .0), (.205, .235, .135), cut=.05, seed=21), Mir(ell((-.01, .120, -.075), (.140, .125, .135), cut=.06, seed=22)), k=.05); solid(lambda P: b(P) - fold(P, 2, 60, .004, 3), 'trouser', 520, (-.28, -.32, -.26), (.30, .32, .19), .0078)
    be = And(Grow(b, .034), lambda P: np.abs(P[:, 2] - .035 + .12 * P[:, 0]) - .050, k=.010); solid(be, 'leather', 520, (-.30, -.33, -.09), (.33, .33, .17), .0072, hide=[Grow(b, .012)])
    for z in (-.044, .044): solid(And(shell(b, .028, .042), lambda P, z=z: np.abs(P[:, 2] - .035 - z + .12 * P[:, 0]) - .007, k=.003), 'gold', 300, (-.30, -.33, -.12), (.33, .33, .2), .0062, hide=[Grow(b, .03)])
    p, n = on(be, (.5, 0, .0), (-1, 0, 0)); solid(Cut(bx(p + A(.008, 0, .008), (.018, .085, .070), .018), bx(p + A(.02, 0, .008), (.014, .064, .050), .010), k=.003), 'gold', 420, p - .11, p + .11, .0055); solid(U(ell(tuple(p + A(.02, 0, .008)), (.018, .040, .040), cut=.1, seed=5, k=.004)), 'ember', 140, p - .07, p + .07, .0055, line=0, hook=ember('ffd27a', 'c8260a', 3.0))
    rivets(be, [((math.cos(a) * .6, math.sin(a) * .6, .035 - .10 * math.cos(a) * .3), (-math.cos(a), -math.sin(a), 0)) for a in np.linspace(.6, 5.7, 14)], .014, 'gold'); return close('SmPelvis')
def sapron():
    """The apron below the belt: thick leather, burnt through at the hem, a strip of gold studs down each side."""
    g = np.random.default_rng(7); L, W0, W1 = .66, .46, .56; ed = [g.uniform(-1, 1) for _ in range(30)]
    def pos(u, v): w = W0 + (W1 - W0) * v; e = np.interp(u, np.linspace(0, 1, 30), ed); y = (u - .5) * w; return np.stack([.055 * np.sin(u * math.pi) - .11 * (np.abs(u - .5) * 2) ** 2 + .016 * v * np.sin(u * 15 + 1), y, -v * (L + .035 * e * v + .03 * np.cos(u * math.tau))], 1)
    sheet(pos, 15, 13, 'apron', .022, hook=lambda C, M, P, N: (mix(C, A(.03, .02, .02), (ss(-.50, -.66, P[:, 2]) * .85 + ss(.55, .75, fbm(P, 11, 4)) * .5).clip(0, 1)[:, None]), M))
    for s in (-1, 1):
        sheet(lambda u, v, s=s: pos(.5 + s * (.44 + .045 * (u - .5) * 2), v * .93) + A(.004, 0, 0), 3, 11, 'leather', .040, .6)
        for i in range(8): u, v = .5 + s * .44, .05 + i * .115; p = pos(np.array([u]), np.array([v]))[0]; rivet(p + A(.021, 0, 0), (1, s * .5, 0), .0105, 'gold')
    # pocket with tongs and a file
    p = pos(np.array([.36]), np.array([.36]))[0]; solid(bx(p + A(.018, 0, 0), (.020, .062, .070), .012, (0, .05, -.35)), 'leather', 160, p - .11, p + .11, .007)
    for y, l in ((-.022, .10), (.010, .13), (.035, .075)): solid(rc(p + A(.022, y, 0), p + A(.030, y * 1.3, l), .010, .009), 'black iron' if y else 'steel', 60, p + A(-.03, y - .05, -.04), p + A(.08, y + .06, l + .04), .006)
    return close('SmApron')
def skeys():
    """The keys of the vault on their ring. They hang from the belt."""
    solid(tor((0, 0, -.045), .046, .0085, X90), 'black iron', 240, (-.07, -.03, -.12), (.07, .03, .03), .0055); K = ((-.28, .22, 'gold', -.012), (.02, .27, 'black iron', .008), (.30, .20, 'gold', .022))
    for a, l, m, y in K:
        o = A(math.sin(a) * .046, y, -.045 - math.cos(a) * .046); d = A(math.sin(a) * .8, 0, -math.cos(a)); d = unit(d); s = A(d[2], 0, -d[0]); h = o + d * .030; e = o + d * l; f = U(tor(tuple(h), .027, .0085, X90), rc(h + d * .025, e, .0088, .0088), *[rc(e - d * k, e - d * k + s * w, .0078, .0078) for k, w in ((.004, .042), (.028, .034), (.046, .040))], rc(e - d * .004 + s * .042, e - d * .02 + s * .042, .0078, .0078), k=.004); lo = np.minimum(o, e) - .07; hi = np.maximum(o, e) + .07; solid(f, m, 330, lo, hi, .0054)
    return close('SmKeys')

# ---- limbs
def sarm():
    b = U(ell((0, 0, -.010), (.118, .108, .125), cut=.10, seed=31, k=.01), mus((.035, 0, .02), (.012, 0, -.31), .085, .5), mus((-.045, 0, .02), (-.012, 0, -.31), .078, .5), rc((0, 0, -.08), (0, 0, -.30), .070, .066), k=.022); solid(b, 'soot', 900, (-.17, -.15, -.40), (.17, .15, .15), .0068, hook=skin(lambda P: ss(-.1, -.3, P[:, 2]) * .3, 5))
    embers(b, [(.03, -.10, -.02), (.06, -.09, -.09), (.03, -.10, -.15), (.05, -.08, -.21)], .010, 51, 3.2); embers(b, [(-.06, -.08, -.10), (-.05, -.085, -.17), (-.07, -.05, -.22)], .008, 52)
    solid(And(Grow(b, .012), lambda P: np.abs(P[:, 2] + .205 + .1 * P[:, 0]) - .022, k=.005), 'gold', 300, (-.15, -.15, -.27), (.15, .15, -.14), .006, hide=[b]); return close('SmArm')
def splate():
    """The shoulder of his armour, made from the lid of a chest: iron ribs, gold bands and a keyhole."""
    Rp = rotm((-.40, 0, 0)); P0 = lambda P: P @ Rp; base = ell((0, 0, .0), (.150, .135, .150)); el = lambda P: base(P0(P)); inner = lambda P: P0(P)[:, 1] - .085
    for i, (g0, lo, hi_) in enumerate(((.030, .010, .3), (.020, -.055, .030), (.010, -.115, -.035))):
        f = And(shell(el, g0 - .012, g0), lambda P, lo=lo: lo - P0(P)[:, 2], lambda P, h=hi_: P0(P)[:, 2] - h, inner, k=.005); solid(f, 'black iron', (900, 520, 480)[i], (-.22, -.24, -.20), (.22, .20, .22), .0066)
        solid(And(shell(el, g0 - .008, g0 + .008), lambda P, lo=lo: lo - P0(P)[:, 2], lambda P, lo=lo: P0(P)[:, 2] - lo - .017, inner, k=.003), 'gold', (420, 380, 340)[i], (-.22, -.24, -.20), (.22, .20, .22), .0062)
        for a in np.linspace(-2.7, -.45, 6): d = Rp @ A(math.cos(a), math.sin(a), 0); z0 = Rp @ A(0, 0, lo + .034); p, n = on(f, z0 + d * .3, -d, .4); ln(p) < .26 and rivet(p - n * .001, n, .0095, 'steel')
    for x in (-.075, .075): solid(And(shell(el, .026, .044), lambda P, x=x: np.abs(P0(P)[:, 0] - x) - .014, lambda P: .012 - P0(P)[:, 2], inner, k=.004), 'gold', 330, (-.22, -.24, -.05), (.22, .20, .22), .0062)
    d = unit(Rp @ A(0, -1, .75)); p, n = on(Grow(el, .032), d * .35, -d, .4); ax = unit(np.cross(A(0, 0, 1), n)); up = np.cross(n, ax); q = lambda P: (P - p); disc = lambda P: np.maximum(ln(q(P) - (q(P) @ n)[:, None] * n) - .040, np.abs(q(P) @ n) - .010); hole = lambda P: np.minimum(np.hypot(q(P) @ ax, q(P) @ up - .010) - .010, np.maximum(np.abs(q(P) @ ax) - .005, np.abs(q(P) @ up + .012) - .016)); solid(lambda P: smax(disc(P), -hole(P), .002), 'gold', 320, p - .06, p + .06, .0045); solid(lambda P: np.maximum(ln(q(P) - (q(P) @ n)[:, None] * n) - .025, np.abs(q(P) @ n) - .003), 'ember', 40, p - .04, p + .04, .005, line=0, hook=ember('ffe08a', 'ff5a12', 4.0))
    return close('SmPlate')
def sfore():
    b = U(mus((.016, -.012, .035), (.008, -.004, -.29), .092, .42, .6), mus((-.028, .012, .015), (-.004, .006, -.30), .080, .45, .62), rc((0, 0, 0), (0, 0, -.31), .058, .054), k=.016); solid(b, 'soot', 760, (-.15, -.15, -.38), (.15, .15, .13), .0066, hook=skin(lambda P: ss(.0, -.22, P[:, 2]) * .8, 6))
    sl = cy((0, 0, -.195), .090, .095, .012, r2=.074); v = shell(sl, -.009, .008); solid(And(v, lambda P: np.abs(P[:, 2] + .195) - .082, k=.004), 'black iron', 640, (-.13, -.13, -.32), (.13, .13, -.08), .006, hide=[b])
    for z, r in ((-.112, .094), (-.278, .083)): solid(And(shell(cy((0, 0, z), r, .03, .004), -.012, .006), lambda P, z=z: np.abs(P[:, 2] - z) - .013, k=.003), 'gold', 300, (-.13, -.13, z - .04), (.13, .13, z + .04), .0058)
    for i in range(7): a = i * math.tau / 7 + .5; rivet((.094 * math.cos(a), .094 * math.sin(a), -.150), (math.cos(a), math.sin(a), 0), .0095, 'steel')
    embers(b, [(.03, -.09, -.0), (.055, -.08, -.05), (.04, -.085, -.09)], .009, 61); return close('SmFore')
def sfist():
    """A closed fist; the haft of the hammer runs along Z through (.085, .035)."""
    palm = U(ell((.055, -.012, 0), (.075, .042, .078), cut=.06, seed=41, k=.01), rc((-.04, 0, 0), (.03, 0, 0), .055, .054), k=.024); fs = []
    for i in range(4): z = .060 - i * .040; q = [(.110, -.022, z), (.152, .026, z), (.135, .082, z), (.085, .096, z)]; fs.append(U(*[rc(q[j], q[j + 1], (.0275, .026, .024)[j], (.026, .024, .022)[j]) for j in range(3)], ell(q[0], (.030, .030, .024), cut=.08, seed=50 + i, k=.005), k=.006))
    th = U(rc((.03, .02, .058), (.070, .070, .094), .029, .026), rc((.070, .070, .094), (.115, .085, .092), .026, .022), k=.01); solid(U(U(palm, *fs, k=.007), th, k=.007), 'soot', 1500, (-.11, -.09, -.12), (.21, .15, .15), .0058, hook=skin(lambda P: P[:, 0] * 0 + .55, 8))
    wr = lambda P: And(lambda P: palm(P) - .012 - .004 * np.abs(np.sin((P[:, 0] + .3 * P[:, 2]) * 110)), lambda P: np.abs(P[:, 0] - .035) - .038, k=.004)(P); solid(wr, 'leather', 420, (-.02, -.08, -.11), (.10, .07, .11), .006, hide=[palm]); return close('SmFist')
def sthigh():
    b = U(mus((.03, 0, .06), (.02, 0, -.34), .118, .62, .7), mus((-.03, 0, .04), (-.01, 0, -.34), .105, .6, .7), rc((0, 0, .0), (0, 0, -.34), .098, .080), k=.03); solid(lambda P: b(P) - fold(P, 2, 55, .006, 4) * ss(.0, -.2, P[:, 2]), 'trouser', 620, (-.19, -.18, -.44), (.19, .18, .16), .0078)
    st = And(Grow(b, .016), lambda P: np.abs(P[:, 2] + .16 + .35 * P[:, 0]) - .020, k=.004); solid(st, 'leather', 260, (-.18, -.18, -.28), (.18, .18, -.04), .007, hide=[b]); return close('SmThigh')
def sshin():
    b = U(mus((-.022, 0, .02), (0, 0, -.30), .098, .60, .55), rc((0, 0, 0), (0, 0, -.31), .078, .074), k=.03); solid(b, 'boot', 460, (-.16, -.15, -.40), (.16, .15, .12), .0075)
    gr = And(shell(U(ell((.010, 0, -.13), (.112, .102, .20)), ell((.040, 0, .015), (.080, .080, .070)), k=.03), -.006, .008), lambda P: .018 - P[:, 0], lambda P: P[:, 2] - .075, lambda P: -.285 - P[:, 2], k=.005); solid(gr, 'black iron', 620, (-.03, -.14, -.32), (.17, .14, .11), .0066); ks = ell((.075, 0, .015), (.052, .062, .058), cut=.10, seed=77, k=.005); solid(ks, 'gold', 260, (.0, -.09, -.07), (.16, .09, .10), .006)
    solid(And(Grow(U(ell((.010, 0, -.13), (.112, .102, .20)), k=0), .016), lambda P: .03 - P[:, 0], lambda P: np.abs(P[:, 2] + .265) - .012, k=.003), 'gold', 200, (-.0, -.14, -.31), (.17, .14, -.22), .006)
    for z in (-.09, -.19): solid(And(Grow(b, .012), lambda P, z=z: np.abs(P[:, 2] - z) - .014, lambda P: P[:, 0] - .03, k=.003), 'leather', 160, (-.15, -.15, z - .04), (.06, .15, z + .04), .007, hide=[b])
    return close('SmShin')
def sfoot():
    b = And(U(ell((.075, 0, -.045), (.175, .095, .075), cut=.05, seed=81, k=.01), rc((0, 0, .02), (0, 0, -.05), .080, .082), ell((-.03, 0, -.06), (.085, .080, .06)), k=.03), lambda P: -.108 - P[:, 2], k=.006); solid(b, 'boot', 520, (-.15, -.13, -.13), (.29, .13, .12), .007)
    cap = And(Grow(b, .010), lambda P: .135 - P[:, 0] - .25 * np.abs(P[:, 1]), lambda P: -.104 - P[:, 2], k=.005); solid(cap, 'black iron', 330, (.08, -.13, -.13), (.30, .13, .06), .0062, hide=[Grow(b, .001)]); solid(And(Grow(b, .017), lambda P: np.abs(P[:, 0] + .25 * np.abs(P[:, 1]) - .140) - .009, lambda P: -.102 - P[:, 2], k=.003), 'gold', 200, (.05, -.13, -.13), (.22, .13, .07), .006, hide=[Grow(b, .006)])
    solid(And(Grow(b, .010), lambda P: P[:, 2] + .092, lambda P: -.114 - P[:, 2]), 'black iron', 180, (-.15, -.14, -.13), (.30, .14, -.07), .0065); return close('SmFoot')

# ---- the hammer
def shammer():
    """An anvil on a pole: a block of black iron with gold at both faces, and letters in it that take fire when he is angry."""
    z0 = .80; solid(cy((0, 0, .18), .027, .56, .006, n=8), 'haft', 340, (-.05, -.05, -.42), (.05, .05, .78), .0068)
    for z, h in ((0, .10), (.30, .055), (-.24, .045)): solid(lambda P, z=z, h=h: And(cy((0, 0, z), .0345, h, .004), k=0)(P) + .003 * np.abs(np.sin((P[:, 2] + .02 * np.arctan2(P[:, 1], P[:, 0])) * 130)), 'leather', 260, (-.05, -.05, z - h - .02), (.05, .05, z + h + .02), .0062)
    solid(U(cy((0, 0, -.40), .044, .028, .008, r2=.036), ell((0, 0, -.44), (.034, .034, .030), cut=.1, seed=9, k=.004)), 'gold', 220, (-.06, -.06, -.49), (.06, .06, -.36), .006)
    body = bx((0, 0, z0), (.185, .118, .118), .030); waist = lambda P: np.abs(P[:, 0]) * -.0 + body(P) + .020 * ss(.13, .06, np.abs(P[:, 0])); groove = Mir2_(z0, waist); solid(groove, 'black iron', 1500, (-.22, -.16, z0 - .16), (.22, .16, z0 + .16), .0068)
    for s in (-1, 1):
        solid(bx((s * .205, 0, z0), (.040, .142, .142), .026), 'black iron', 420, (s * .205 - .06, -.17, z0 - .17), (s * .205 + .06, .17, z0 + .17), .0068); solid(bx((s * .158, 0, z0), (.013, .136, .136), .020), 'gold', 340, (s * .158 - .03, -.16, z0 - .16), (s * .158 + .03, .16, z0 + .16), .0062)
        for y in (-1, 1):
            for z in (-1, 1): rivet((s * .205, y * .142, z0 + z * .088), (0, y, 0), .017, 'gold')
    solid(U(bx((0, 0, z0 + .118), (.050, .060, .028), .010), claw_(z0)), 'gold', 260, (-.08, -.09, z0 + .07), (.08, .09, z0 + .24), .0065); solid(bx((0, 0, z0 - .135), (.052, .062, .040), .012), 'gold', 200, (-.08, -.09, z0 - .20), (.08, .09, z0 - .08), .0065)
    for y in (-1, 1):
        f = groove; c = lambda x, z: (x, y * .15, z0 + z)
        ring_ = [(math.sin(a) * .030, .022 + math.cos(a) * .030) for a in np.linspace(2.7, 2.7 + 5.0, 9)]          # the keyhole of the vault, and three strokes to each side of it
        embers(f, [c(*p) for p in ring_] + [c(-.030, -.066), c(.030, -.066), c(*ring_[0])], .0085, 70, 3.6, rough=.0008, even=True, mark=1, sub=2)
        for s in (-1, 1):
            for k, l in ((.062, .062), (.090, .046)): embers(f, [c(s * (k - .010), l), c(s * (k + .010), 0), c(s * (k - .010), -l)], .0075, int(74 + k * 100), 3.6, rough=.0008, even=True, mark=1)
    embers(groove, [(-.10, -.05, z0 + .15), (-.02, .03, z0 + .15), (.09, -.03, z0 + .15)], .007, 88, 3.2); return close('SmHammer')
def Mir2_(z0, f): return f
def claw_(z0): return ell((0, 0, z0 + .150), (.030, .036, .050), cut=.14, seed=12, k=.005)

# ---- what he throws and what jumps out of him
def ingot_f(l=.17, w=.075, h=.052):
    def f(P): t = np.clip((P[:, 2] + h) / (2 * h), 0, 1); q = np.stack([np.abs(P[:, 0]) - (l - .035 * t), np.abs(P[:, 1]) - (w - .026 * t), np.abs(P[:, 2]) - h], 1); return smax(smax(q[:, 0], q[:, 1], .012), q[:, 2], .010)
    return f
def dent(f): return Cut(f, bx((0, 0, .058), (.105, .026, .014), .008), k=.004)
def lingot(): solid(dent(ingot_f()), 'gold', 300, (-.20, -.11, -.08), (.20, .11, .08), .0062); return close('SmIngot')
def lhot(): solid(dent(ingot_f()), 'ember', 300, (-.20, -.11, -.08), (.20, .11, .08), .0062, hook=lambda C, M, P, N: (mix(rgb('ff5a14'), rgb('ffe9a8'), ss(.35, .7, fbm(P, 16, 3))[:, None]), M * 0 + A(.4, 3.4))); return close('SmIngotHot')
def lcoin(): solid(U(And(cy((0, 0, 0), .060, .010, .003), k=0), And(shell(cy((0, 0, 0), .056, .014, .002), -.008, .004), k=0), cy((0, 0, 0), .024, .014, .004, n=4)), 'gold', 110, (-.08, -.08, -.03), (.08, .08, .03), .0052, line=.5); return close('SmCoin')
def lgem(): solid(cy((0, 0, .012), .075, .050, .001, r2=.045, n=6), 'stone', 90, (-.10, -.10, -.06), (.10, .10, .10), .006, line=.7, hook=facet); return close('SmGem')
def facet(C, M, P, N): return C * 0 + .92, np.stack([np.full(len(P), .10, F), np.full(len(P), .25, F)], 1), np.zeros(len(P), F)
def lcup():
    pr = np.array([(-.115, .058), (-.100, .055), (-.085, .020), (-.04, .014), (-.01, .022), (.02, .058), (.07, .070), (.115, .074)]); r = lambda z: np.interp(z, pr[:, 0], pr[:, 1]); f = lambda P: smax(np.hypot(P[:, 0], P[:, 1]) - r(P[:, 2]), np.abs(P[:, 2]) - .115, .004) * .8; solid(Cut(f, ell((0, 0, .125), (.060, .060, .095)), k=.004), 'gold', 420, (-.10, -.10, -.14), (.10, .10, .14), .0056)
    for i in range(5): a = i * math.tau / 5; solid(ell((.066 * math.cos(a), .066 * math.sin(a), .055), (.014, .014, .014)), 'ember', 30, (.066 * math.cos(a) - .03, .066 * math.sin(a) - .03, .03), (.066 * math.cos(a) + .03, .066 * math.sin(a) + .03, .08), .0052, line=0, hook=lambda C, M, P, N: (C * 0 + rgb('b81420'), M * 0 + A(.12, .3)))
    return close('SmCup')

PARTS = dict(SmHead=shead, SmChest=schest, SmPelvis=spelvis, SmApron=sapron, SmKeys=skeys, SmArm=sarm, SmPlate=splate, SmFore=sfore, SmFist=sfist, SmThigh=sthigh, SmShin=sshin, SmFoot=sfoot, SmHammer=shammer, SmIngot=lingot, SmIngotHot=lhot, SmCoin=lcoin, SmGem=lgem, SmCup=lcup)
TWICE = ('SmArm', 'SmPlate', 'SmFore', 'SmFist', 'SmThigh', 'SmShin', 'SmFoot')
if __name__ == '__main__':
    made = {n: f() for n, f in PARTS.items()}
    for i, o in enumerate(made.values()): o.location = (i * .7, 0, 0)
    print('SMITH TRIS', sum(len(o.data.polygons) * (2 if n in TWICE else 1) for n, o in made.items())); export()

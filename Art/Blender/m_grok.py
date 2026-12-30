# blender -b --factory-startup -t 4 -P m_grok.py -- [preview.png]
# Sculpts Grok the Hooker, his hook and chain with the devil's tools (m_hero.py). Same rules: joints at the origin, front +X, limbs hang down -Z,
# only the right side is made (outside = -Y), the game mirrors the left. Team colour: trousers, the rag on the pack and the wraps.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import m_hero as H
from m_hero import *
sc = H.sc
PAINT.update({'skin': ('ad7b69', '47201f', 'd8a690', .44, 0, .42, .50), 'glove': ('4a2f22', '150b08', '9a6a44', .55, 0, .5, .8), 'boot': ('2f2723', '0e0a09', '7a5f4a', .5, 0, .45, .8), 'burnt': ('a8501e', '3a1508', 'e08a3c', .6, 0, .5, .6),
              'gum': ('7a2a2c', '2a0709', 'b0504c', .22, 0, .3, .2), 'ivory': ('b99a62', '452a14', 'e6d4a2', .28, 0, .7, .5), 'eyew': ('d9d08a', '8a7a3a', 'fff6c0', .12, 2.25, .15, 0), 'thread': ('1f1715', '0a0706', '4a3a32', .7, 0, .3, .3)})
def solid(f, m, tris, *a, **k): return H.solid(f, m, tris * (1 if m == 'eyew' else .72), *a, **k)
def hide_(pit=None, red=None, seed=2):
    """Pale, greasy skin: red where it rubs, bruised and mottled, and a green tinge round the armpits, where the stench comes from."""
    def hook(C, M, P, N):
        L = np.clip(C.mean(1, keepdims=True) / .52, .2, 1.35); b = fbm(P, 9, seed); C = mix(C, rgb('8a4a48') * L, (ss(.52, .78, b) * .55)[:, None]); C = mix(C, rgb('b9a78c') * L, (ss(.50, .28, b) * .30)[:, None])
        if red: C = mix(C, rgb('9c4440') * L, np.clip(red(P), 0, 1)[:, None] * .6)
        v = np.abs(fbm(P, 13, seed + 9) - .5); C = mix(C, rgb('5d4a58') * L, (ss(.018, .0, v) * .28)[:, None])                      # veins
        M = M.copy()
        if pit: g = np.clip(pit(P) * (.65 + .7 * fbm(P, 22, seed + 4)), 0, 1); C = mix(C, rgb('6f8a34') * L, (g * .78)[:, None]); M[:, 0] = mix(M[:, 0], .22, g)
        s = ss(.60, .72, fbm(P, 52, seed + 6)); C = mix(C, rgb('7a4038') * L, (s * .28)[:, None]); return C, M                      # spots
    return hook
def scar(f, pts, w=.010, n=5, seed=1, stitch=True, l=.026):
    """An old cut: a raised pink lip, sewn up with black thread."""
    crack(f, pts, w, seed, 0, lift=.002, rough=.004); q = CURP[-1]; g = np.random.default_rng(seed + 50); T = np.linspace(0, 1, len(q.V) // 5)
    q.m = 'gum'; q.hook = lambda C, M, P, N: (mix(rgb('a5605a'), rgb('4c1618'), np.tile(A(0, .35, 1, .35, 0), len(P) // 5)[:, None]), np.stack([np.full(len(P), .3, F), np.zeros(len(P), F)], 1))
    if not stitch: return
    c = q.V.reshape(-1, 5, 3); k = len(c)
    for i in range(n):
        t = (i + .8 + g.normal(0, .12)) / (n + .6) * (k - 1); j = int(min(t, k - 2)); p = c[j, 2] * (1 - t + j) + c[j + 1, 2] * (t - j); s = unit(c[j, 4] - c[j, 0]); s = unit(s + g.normal(0, .15, 3)); a, na = stick(f, p - s * l * .8); b, nb = stick(f, p + s * l * .8); m = (na + nb) * .5
        tube([a - na * .004, mix(a, b, .25) + m * .0085, mix(a, b, .75) + m * .0085, b - nb * .004], [.0045, .0052, .0052, .0045], 'thread', 4, line=0)
def buckle(f, p, d, up, w=.032, h=.038, m='steel'):
    """A square buckle lying on the surface f."""
    q, n = on(f, p, d); u = unit(A(*up) - n * float(A(*up) @ n)); s = np.cross(u, n); R = np.stack([n, s, u], 1)
    def loc(g): return lambda P: g((P - q) @ R)
    solid(loc(U(Cut(bx((.004, 0, 0), (.010, w, h), .006), bx((.0, 0, 0), (.04, w * .60, h * .62), .004)), bx((.010, 0, 0), (.006, .0055, h * .9), .003))), m, 130, q - .08, q + .08, .0052)

# ---- body
def torso_f():
    rib = ell((-.02, 0, .36), (.205, .275, .205), cut=.03, seed=11); hump = ell((-.10, 0, .43), (.165, .235, .165), cut=.05, seed=15); belly = ell((.090, 0, .125), (.250, .285, .235)); low = ell((.110, 0, .020), (.215, .262, .150)); love = Mir(ell((-.03, .205, .075), (.150, .105, .120)))
    pec = Mir(ell((.120, .125, .365), (.092, .135, .092), rot=(.10, .10, .12), cut=.08, seed=12, k=.012)); trap = Mir(rc((-.04, .05, .575), (-.01, .23, .500), .095, .085)); sh = Mir(ell((-.005, .290, .455), (.115, .100, .110), cut=.06, seed=14, k=.015)); neck = rc((-.02, 0, .50), (.085, 0, .585), .150, .125)
    roll = Mir(U(rc((-.15, .05, .235), (-.03, .235, .215), .078, .062), rc((-.16, .05, .115), (-.05, .245, .085), .085, .070))); b = U(U(rib, hump, trap, sh, neck, k=.05), U(belly, low, k=.022), love, roll, k=.022); b = U(b, pec, k=.022); navel = ell((.345, 0, .115), (.035, .013, .024)); b = Cut(b, navel, k=.020)
    return lambda P: b(P) - .0035 * np.sin((P[:, 2] + .6 * P[:, 0]) * 90 + 3 * vn(P, 6, 8)) * ss(.20, .24, np.abs(P[:, 1])) * ss(.30, .22, P[:, 2]) * ss(.02, .08, P[:, 2])
def torso():
    b = torso_f(); pit = lambda P: ss(.13, .02, ln((np.stack([P[:, 0], np.abs(P[:, 1]), P[:, 2]], 1) - A(.02, .30, .335)) * A(1, 1, .8)))
    solid(b, 'skin', 5200, (-.34, -.45, -.18), (.40, .45, .74), .0072, hook=hide_(pit, lambda P: ss(.24, .36, P[:, 0]) * .7 + ss(.03, .0, np.abs(P[:, 2] - .275 + .2 * np.abs(P[:, 1]))) * ss(.0, .1, P[:, 0]) * .8, 2))
    # harness: two straps over the shoulders meeting in an iron ring, one round the ribs
    straps = []
    for s in (-1, 1):
        st = And(band(b, (.20, 0, .275), (.10, s * .80, .62), .026, .014), lambda P, s=s: .262 - P[:, 2] - .4 * np.maximum(0, -P[:, 0]), k=.004); straps.append(st); solid(st, 'leather', 900, (-.36, -.42, .1), (.40, .42, .74), .0075, hide=[Grow(b, .001)])
    girth = band(b, (0, 0, .255), (-.10, 0, 1), .024, .013); solid(girth, 'leather', 800, (-.36, -.45, .12), (.42, .45, .40), .0075, hide=[Grow(b, .001)]); allst = U(b, girth, *straps)
    p, n = on(allst, (.6, 0, .262), (-1, 0, 0)); rx = math.pi / 2; solid(At(tor((0, 0, 0), .046, .0125), tuple(p + n * .010), (0, math.pi / 2 - .1, 0)), 'steel', 420, p - .10, p + .10, .0055); solid(ell(tuple(p + n * .004), (.012, .030, .030), cut=.12, seed=9), 'iron', 90, p - .06, p + .06, .0055)
    for s in (-1, 1):
        buckle(straps[(s + 1) // 2], (.5, s * .150, .43), (-1, 0, 0), (0, s * .45, 1)); buckle(girth, (.6, s * .215, .262), (-1, s * -.25, 0), (0, 0, 1), .034, .032)
        rivets(U(*straps, girth), [((.5, s * y, z), (-1, 0, 0)) for y, z in ((.085, .335), (.108, .372), (.19, .49))] + [((.5, s * .12, .270), (-1, 0, 0)), ((.3, s * .7, .245), (-.35, s * -1, 0)), ((-.1, s * .8, .24), (.05, s * -1, 0))], .0115)
    # iron staples and sewn cuts: he has been opened more than once
    scar(b, [(.33, -.07, .03), (.345, -.095, .09), (.33, -.105, .15), (.30, -.10, .20)], .011, 6, 3); scar(b, [(.27, .13, .14), (.265, .165, .09), (.23, .20, .03)], .010, 5, 4); scar(b, [(.19, .05, .42), (.185, .10, .40), (.17, .155, .415)], .009, 4, 5); scar(b, [(.03, -.37, .47), (.07, -.35, .49), (.09, -.30, .51)], .009, 4, 6); scar(b, [(.24, -.20, .13), (.21, -.235, .08)], .008, 3, 7); scar(b, [(-.24, .10, .33), (-.25, .02, .29), (-.24, -.06, .31)], .010, 5, 8)
    for s in (-1, 1): e, m = on(b, (.5, s * .135, .345), (-1, 0, 0)); solid(ell(tuple(e), (.010, .016, .015)), 'gum', 50, e - .03, e + .03, .0055, line=0)
    fur(CURP[0], 34, .055, .006, lambda p, n: (0, 0, -1), lambda c: ss(.10, .03, ln((np.stack([c[:, 0], np.abs(c[:, 1]), c[:, 2]], 1) - A(.02, .31, .33)))), tip='2a1c18', root='120b0a', lift=.5, seed=8)      # armpit hair
    return close('GTorso')
def pack():
    """Leather chest on his back, with more hooks than anyone needs. Origin: where it leans on the back."""
    b = bx((-.105, 0, .02), (.095, .185, .165), .030); f = lambda P: b(P) - .006 * np.sin(P[:, 2] * 55 + 4 * vn(P, 6, 2)) * ss(.02, .12, .20 - np.abs(P[:, 1])); solid(f, 'leather', 900, (-.25, -.24, -.2), (.03, .24, .24), .0085); lid = U(bx((-.108, 0, .180), (.108, .200, .040), .018), cy((-.108, 0, .195), .095, .198, .012, X90, sq=(1, .5)), k=.02); solid(lid, 'leatherd', 520, (-.26, -.25, .1), (.05, .25, .28), .0085)
    for s in (-1, 1): sb = band(U(f, lid), (0, s * .105, 0), (0, 1, 0), .019, .010); solid(sb, 'burnt', 420, (-.28, -.2, -.22), (.06, .2, .30), .0085, hide=[f, lid]); buckle(sb, (-.6, s * .105, .10), (1, 0, 0), (0, 0, 1), .028, .032, 'brass')
    solid(bx((-.206, 0, -.03), (.022, .070, .075), .014), 'leatherd', 150, (-.25, -.1, -.13), (-.15, .1, .07), .008); rivets(b, [((-.5, s * .165, z), (1, 0, 0)) for s in (-1, 1) for z in (-.11, .10)], .014)
    roll = cy((-.115, 0, -.185), .066, .215, .012, X90); solid(lambda P: roll(P) - .006 * np.sin(np.arctan2(P[:, 2] + .185, P[:, 0] + .115) * 6 + ln(P[:, [0, 2]] - A(-.115, -.185)) * 160), 'cloth', 560, (-.21, -.25, -.28), (-.02, .25, -.09), .008, team=True)      # rolled blanket in the team colour
    for y in (-.12, .12): solid(cy((-.115, y, -.185), .075, .013, .005, X90), 'leatherd', 130, (-.21, y - .03, -.28), (-.02, y + .03, -.09), .008)
    # butcher's hooks stuck in behind his shoulders
    for (y, h, r, lean, tw) in ((-.150, .17, .058, -.25, .5), (.145, .20, .062, .25, -.35), (.03, .13, .046, .05, .15)):
        k = np.linspace(0, 1, 16); a = np.clip((k - .38) / .62, 0, 1) * 3.9; x = np.where(k < .38, 0, r - r * np.cos(a)); z = np.where(k < .38, k / .38 * h, h + r * np.sin(a)); c, s = math.cos(tw), math.sin(tw); pts = np.stack([-.11 - x * c, y + x * s + z * lean, .20 + z], 1)
        tube(pts, .0165 * (1 - .82 * np.clip((k - .6) / .4, 0, 1) ** 1.5), 'steel', 7, up=(s, c, 0))
    return close('GPack')
def pelvis():
    b = U(ell((.02, 0, -.01), (.215, .262, .130)), Mir(ell((-.01, .125, -.085), (.165, .135, .130))), ell((-.10, 0, -.06), (.130, .20, .12)), k=.05)
    tr = lambda P: b(P) - .010 - .0065 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 11 + 5 * vn(P, 7, 6)) * ss(.03, -.07, P[:, 2]); solid(And(tr, lambda P: P[:, 2] - .06), 'cloth', 1500, (-.27, -.32, -.26), (.28, .32, .10), .0075, team=True)
    be = And(Grow(b, .032), lambda P: np.abs(P[:, 2] - .030 + .12 * P[:, 0]) - .034, k=.008); solid(be, 'leatherd', 620, (-.30, -.33, -.06), (.31, .33, .14), .008, hide=[Grow(b, .012)]); p, n = on(be, (.5, 0, .002), (-1, 0, 0))
    solid(U(Cut(bx(p + A(.006, 0, 0), (.014, .072, .052), .014), bx(p + A(.01, 0, 0), (.03, .046, .028), .006)), bx(p + A(.012, .01, 0), (.008, .066, .008), .003)), 'iron', 260, p - .11, p + .11, .0055)
    rivets(be, [((math.cos(a) * .6, math.sin(a) * .6, .03 - .07 * math.cos(a)), (-math.cos(a), -math.sin(a), 0)) for a in (-.55, -.95, -1.35, -1.8, -2.3, .55, .95, 1.35, 1.8, 2.3, 2.9)], .0125, 'brass')
    q = sheet(lambda u, v: np.stack([.235 - .02 * v - .25 * (u - .5) ** 2 + .008 * np.sin(u * 19 + v * 3), (u - .5) * (.21 - .05 * v), -.02 - v * (.185 + .025 * np.sin(u * 23))], 1), 10, 8, 'leather', .013)      # apron flap
    q.hook = lambda C, M, P, N: (mix(C, rgb('3a0b0c'), (ss(.45, .65, fbm(P, 13, 4)) * .75)[:, None]), M); return close('GPelvis')

# ---- head
def lip(P): return .036 + 3.0 * P[:, 1] ** 2 - .10 * np.maximum(0, .12 - P[:, 0])                         # where the jaws meet: a wide crooked grin
def skull_f():
    cr = ell((.005, 0, .140), (.150, .146, .148), cut=.02, seed=5); face = ell((.085, 0, .085), (.115, .128, .082)); cheek = Mir(ell((.110, .090, .098), (.062, .050, .046))); brow = Mir(rc((.150, .014, .164), (.100, .112, .200), .034, .026)); nose = U(ell((.186, 0, .118), (.040, .040, .032), cut=.04, seed=6), rc((.150, 0, .160), (.185, 0, .125), .020, .026), k=.02); wing = Mir(ell((.176, .030, .108), (.028, .020, .020)))
    f = U(U(cr, face, k=.05), cheek, brow, nose, wing, k=.022); sock = Mir(ell((.166, .060, .148), (.036, .030, .021), rot=(.18, .1, .35))); nost = Mir(ell((.214, .018, .102), (.014, .0095, .011))); f = Cut(f, sock, nost, k=.010)
    return lambda P: f(P) - .0045 * np.sin((P[:, 2] - .8 * P[:, 0]) * 150) * ss(.196, .215, P[:, 2]) * ss(.245, .225, P[:, 2]) * ss(.06, .10, P[:, 0]), sock
def gore(C, M, P, reach, seed):
    """Dried and fresh blood running from the mouth."""
    d = np.abs(P[:, 2] - lip(P)); run = vn(np.stack([P[:, 1], P[:, 0] * .5, P[:, 2] * .10], 1), 62, seed); k = ss(reach, reach * .1, d - reach * .9 * (run - .5)) * ss(.05, .11, P[:, 0]) * ss(.36, .54, fbm(P, 17, seed)); C = mix(C, mix(rgb('5c0a10'), rgb('2c0608'), fbm(P, 40, seed)[:, None]), (k * .92)[:, None]); M = M.copy(); M[:, 0] = mix(M[:, 0], .16, k * .8); return C, M
def decay(C, M, P, N): k = 15 if os.environ.get('HI') == '1' else 10; t = np.append(np.repeat(np.linspace(0, 1, (len(P) - 1) // k), k), 1)[:len(P), None]; C = mix(rgb('4a2212'), C, ss(.25, .62, t[:, 0] + .5 * (fbm(P, 45, 2) - .5))[:, None]); return mix(C, rgb('6a1216'), (ss(.52, .7, fbm(P, 24, 6)) * .7)[:, None]), M
CAV = ell((.075, 0, .040), (.128, .108, .066))
def head():
    f, sock = skull_f(); g = Cut(And(f, lambda P: lip(P) + .004 - P[:, 2], k=.010), CAV, k=.006)
    def coat(C, M, P, N):
        C, M = hide_(None, lambda P: ss(.17, .21, P[:, 0]) * .9 + ss(.05, .0, ln((np.stack([P[:, 0], np.abs(P[:, 1]), P[:, 2]], 1) - A(.12, .10, .10)))) * .7 + ss(.03, .0, np.abs(P[:, 2] - lip(P))) * ss(.04, .1, P[:, 0]) * .9, 4)(C, M, P, N)
        C = mix(C, rgb('2e1014'), (ss(.012, -.008, sock(P)) * .85)[:, None]); m = ss(.004, -.003, CAV(P) - .003); return gore(mix(C, rgb('3a0a0c'), m[:, None]), M, P, .062, 3)
    h = solid(g, 'skin', 4200, (-.19, -.20, -.03), (.26, .20, .32), .0050, hook=coat)
    for s, r in ((-1, .0205), (1, .0170)):                                      # mismatched, bulging eyes
        c = A(.158, s * .061, .147); solid(ell(tuple(c), (r, r, r)), 'eyew', 420, c - .035, c + .035, .0032, line=0, hook=lambda C, M, P, N, c=c, s=s, r=r: (mix(mix(rgb('e2dc9a'), rgb('8c3a22'), ss(.55, 1.0, ln((P - c)[:, 1:] - A(.0, 0)) / r)[:, None]), rgb('0a0504'), ss(.0062, .0046, ln((P - c - A(r, -s * .003, -.001)) * A(.4, 1, 1)))[:, None]), np.stack([M[:, 0] * 0 + .12, 2 + .75 * ss(.0046, .0062, ln((P - c - A(r, -s * .003, -.001)) * A(.4, 1, 1)))], 1)))
        solid(And(ell(tuple(c + A(-.002, 0, .003)), (r + .008, r + .010, r + .007)), (lambda P, c=c, s=s: (c[2] + (.0035 if s < 0 else .0060) + .55 * (P[:, 0] - c[0]) + .60 * (s * P[:, 1] - .061) - P[:, 2]) * .8), k=.003), 'skin', 90, c - .05, c + .05, .0045, line=.5, hook=hide_(None, lambda P: P[:, 0] * 0 + .8, 9))
        ear0 = At(Cut(ell((0, 0, 0), (.042, .017, .052), cut=.05, seed=7), ell((.006, -.014, .004), (.026, .012, .034))), (-.010, -.152, .132), (0, -.25, .55)); ear = lambda P, s=s: ear0(P * A(1, -s, 1)); solid(ear, 'skin', 260, A(-.010, s * .152, .132) - .08, A(-.010, s * .152, .132) + .08, .0050, hook=hide_(None, lambda P: P[:, 0] * 0 + .55, 7))
    solid(At(tor((0, 0, 0), .019, .0052), (-.012, -.168, .078), X90), 'brass', 150, (-.05, -.20, .04), (.03, -.13, .12), .0045, line=.5)
    # upper teeth: broad, broken, no two alike
    r_ = np.random.default_rng(12)
    for i, a in enumerate(np.linspace(-1.18, 1.18, 11)):
        l = (.026, .020, .042, .016, .030, .036, .014, .042, .024, .034, .018)[i]; c = A(.068 + .132 * math.cos(a), .124 * math.sin(a), 0); z = float(lip(c[None])[0]) + .013; o = unit(A(math.cos(a) * .9, math.sin(a), 0)); w = .0150 + .003 * r_.random()
        tube([c + A(0, 0, z + .006), c + o * .005 + A(0, 0, z - l * .5), c + o * .001 + A(0, 0, z - l)], [w, w * .92, w * (.16 if l > .025 else .55)], 'ivory', 5, .62, up=tuple(np.cross(o, A(0, 0, 1))), line=.5, hook=decay)
    # an iron hook grown into the scalp
    k = np.linspace(0, 1, 18); a = k * 4.3; tube(np.stack([-.03 - .046 * np.sin(a) * (1 - .35 * k), .02 + .012 * k, .282 + .046 - .046 * np.cos(a) * (1 - .30 * k)], 1), .0150 * (1 - .75 * k ** 2), 'steel', 7, up=(0, 1, 0)); pt, n = on(f, (-.03, .02, .5), (0, 0, -1)); solid(ell(tuple(pt), (.036, .030, .012), cut=.10, seed=8), 'iron', 90, pt - .06, pt + .06, .006); rivets(U(ell(tuple(pt), (.036, .030, .012))), [((pt[0] + x, pt[1] + y, .5), (0, 0, -1)) for x, y in ((.022, 0), (-.022, .006))], .007)
    scar(g, [(.115, -.050, .235), (.06, -.075, .262), (.0, -.080, .275)], .008, 5, 11, l=.020); scar(g, [(.145, .055, .195), (.12, .095, .205), (.08, .125, .195)], .007, 3, 12, l=.017); scar(g, [(.135, -.112, .110), (.10, -.140, .120), (.05, -.150, .115)], .007, 4, 13, l=.018); return close('GHead')
def jaw():
    """Origin at the hinge, (-.01, 0, .045) in the head."""
    d = A(-.01, 0, .045); jf = U(ell((.082, 0, -.020), (.134, .148, .074), cut=.05, seed=17), ell((.150, 0, -.030), (.055, .072, .046)), ell((.010, 0, -.065), (.125, .130, .062)), Mir(rc((-.03, .112, .03), (.07, .118, -.005), .038, .036)), k=.03); g = Cut(And(jf, lambda P: P[:, 2] - lip(P) + .002, k=.010), CAV, k=.006); w = lambda f: (lambda P: f(P + d))
    def coat(C, M, P, N): Q = P + d; C, M = hide_(None, lambda P: ss(.03, .0, np.abs(P[:, 2] + .045 - lip(P + d))) * .9 + ss(.17, .20, P[:, 0]) * .5, 6)(C, M, P, N); m = ss(.004, -.003, CAV(Q) - .003); return gore(mix(C, rgb('4a0e10'), m[:, None]), M, Q, .125, 8)
    solid(w(g), 'skin', 2000, (-.16, -.19, -.20), (.24, .19, .09), .0052, hook=coat); solid(w(And(ell((.070, 0, .000), (.105, .062, .030)), lambda P: -P[:, 2] - .03)), 'gum', 160, (-.06, -.09, -.10), (.20, .09, .02), .007, line=0); r_ = np.random.default_rng(5)
    for i, a in enumerate(np.linspace(-1.12, 1.12, 10)):
        l = (.026, .058, .030, .040, .018, .036, .024, .040, .068, .030)[i]; c = A(.072 + .124 * math.cos(a), .118 * math.sin(a), 0); z = float(lip(c[None])[0]) - .016; o = unit(A(math.cos(a), math.sin(a), 0)); wd = .0155 + .003 * r_.random(); wd *= 1.18 if l > .05 else 1; c = c - d
        tube([c + A(0, 0, z - .008), c + o * .006 + A(0, 0, z + l * .5), c + o * .003 + A(0, 0, z + l)], [wd, wd * .9, wd * (.14 if l > .03 else .5)], 'ivory', 5, .64, up=tuple(np.cross(o, A(0, 0, 1))), line=.5, hook=decay)
    scar(w(g), [(.165, .02, -.04), (.16, .035, -.075), (.13, .045, -.10)], .008, 3, 14, l=.018); return close('GJaw')

# ---- arms: huge, with leather gloves and iron cuffs
def arm():
    b = U(ell((0, .0, -.010), (.124, .114, .128), cut=.09, seed=31, k=.012), ell((.034, .0, -.155), (.090, .088, .098), cut=.08, seed=32, k=.010), ell((-.040, .010, -.165), (.082, .084, .110), cut=.08, seed=33, k=.010), rc((0, 0, -.08), (0, 0, -.29), .084, .078), k=.022); solid(b, 'skin', 1300, (-.16, -.15, -.40), (.16, .15, .15), .0072, hook=hide_(lambda P: ss(.10, .02, ln((P - A(.0, .105, -.085)) * A(1, 1, .8))) * .9, lambda P: ss(-.25, -.31, P[:, 2]) * .6, 5))
    st = band(b, (0, 0, -.165), (.15, 0, 1), .020, .012); solid(st, 'leather', 330, (-.17, -.16, -.26), (.17, .16, -.08), .0075, hide=[Grow(b, .001)]); buckle(st, (.02, -.5, -.165), (0, 1, 0), (0, 0, 1), .026, .028); scar(b, [(.07, -.085, -.02), (.09, -.075, -.07), (.085, -.055, -.115)], .009, 4, 21); scar(b, [(-.05, -.09, .03), (-.02, -.115, -.01)], .008, 3, 22); return close('GArm')
def fore():
    b = U(ell((.0, 0, -.085), (.104, .098, .125)), rc((0, 0, 0), (0, 0, -.27), .082, .070), ell((-.02, 0, -.01), (.070, .070, .075)), k=.03); solid(b, 'skin', 700, (-.14, -.13, -.20), (.14, .13, .12), .0075, hook=hide_(None, None, 6))
    gl = lambda P: b(P) - .014 - .006 * np.sin((P[:, 2] + .3 * P[:, 0]) * 70 + 3 * vn(P, 8, 3)); solid(And(U(gl, cy((0, 0, -.235), .080, .06, .02), k=.03), lambda P: P[:, 2] + .125 + .012 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 5), k=.008), 'glove', 900, (-.15, -.14, -.34), (.15, .14, -.08), .0072, hide=[b])
    cuff = Cut(cy((0, 0, -.190), .114, .040, .012, r2=.108), cy((0, 0, -.190), .092, .08, .002)); solid(cuff, 'iron', 520, (-.15, -.15, -.26), (.15, .15, -.12), .0068)
    for i in range(6): a = i * math.tau / 6 + .35; u = A(math.cos(a), math.sin(a), 0); c = A(0, 0, -.190) + u * .108; rivet(c, u, .020, 'steel', .4); tube([c, c + u * .026, c + u * .050], [.0165, .0105, .0015], 'steel', 6, line=.6)
    for i in range(3): solid(At(tor((0, 0, 0), .019, .0066, sq=(1, 1.35, 1)), (-.075 - .004 * i, -.092 - .003 * i, -.225 - i * .040), (math.pi / 2, 0, i * math.pi / 2 + .4)), 'steel', 110, A(-.08, -.095, -.225 - i * .04) - .05, A(-.08, -.095, -.225 - i * .04) + .05, .0048, line=.6)      # broken shackle
    scar(b, [(.09, -.03, .0), (.10, -.02, -.05), (.095, -.0, -.09)], .008, 4, 25); return close('GFore')
def hand():
    """A gloved fist, fingers curled round a bar along Y at (.075, 0, -.0)."""
    palm = U(ell((.060, -.006, 0), (.088, .060, .090), cut=.05, seed=41, k=.012), rc((-.05, 0, 0), (.03, 0, 0), .074, .070), k=.03); f = [palm]; caps = []
    for i in range(4):
        z = .072 - i * .048; r = (.0285, .0305, .0300, .0265)[i]; p = [(.118, -.040, z), (.168, -.020, z * 1.03), (.172, .030, z * 1.02), (.128, .048, z)]; f.append(U(rc(p[0], p[1], r, r * .97), rc(p[1], p[2], r * .97, r * .92), rc(p[2], p[3], r * .92, r * .84), k=.006)); caps.append((p[1], r))
    f.append(U(rc((.03, .020, .080), (.095, .055, .098), .034, .031), rc((.095, .055, .098), (.150, .060, .072), .031, .026), k=.008)); g = U(*f, k=.010); solid(lambda P: g(P) - .0022 * np.sin(P[:, 0] * 160 + 5 * vn(P, 9, 1)), 'glove', 2200, (-.14, -.13, -.15), (.24, .13, .17), .0056)
    for p, r in caps: n = unit(A(.75, -.7, 0)); c = A(*p) + n * r * .78; solid(ell(tuple(c), (.017, .017, .019), cut=.10, seed=3), 'steel', 60, c - .035, c + .035, .0055, line=.6)      # studs on the knuckles
    solid(bx((.035, -.058, 0), (.048, .012, .060), .008, (0, 0, .12)), 'leatherd', 90, (-.04, -.10, -.09), (.11, -.02, .09), .0065); return close('GHand')

# ---- legs: short, in patched trousers and iron-toed boots
def fold_(b, s, a=.0075): return lambda P: b(P) - .008 - a * np.sin(P[:, 2] * 52 + 3 * np.sin(np.arctan2(P[:, 1], P[:, 0])) + 5 * vn(P, 7, s))
def thigh():
    b = U(ell((.0, 0, -.045), (.158, .145, .150)), ell((.025, -.005, -.150), (.128, .122, .130)), rc((0, 0, -.08), (.01, 0, -.25), .125, .108), k=.04); f = fold_(b, 6); solid(f, 'cloth', 1400, (-.20, -.19, -.38), (.20, .18, .14), .0078, team=True, hook=lambda C, M, P, N: (mix(C, C * .55, (ss(.55, .75, fbm(P, 8, 4)) * .6)[:, None]), M))
    # a leather patch on the thigh, sewn on
    c, n = stick(f, (.10, -.09, -.12)); u = unit(np.cross(n, A(0, 0, 1))); w = np.cross(u, n); pa = And(Grow(f, .009), lambda P: np.abs((P - c) @ u + .15 * ((P - c) @ w)) - .056, lambda P: np.abs((P - c) @ w) - .052, k=.006); solid(pa, 'burnt', 200, c - .10, c + .10, .0068, hide=[f])
    for i in range(12):
        k = i % 3 - 1; e = i // 3; o = (u * (k * .036) + w * .050 * (1 if e == 0 else -1)) if e < 2 else (w * (k * .034) + u * .054 * (1 if e == 2 else -1)); d = w if e < 2 else u; p, m = stick(Grow(f, .009), c + o); tube([p - d * .012, p + m * .006, p + d * .012], [.0035, .0042, .0035], 'thread', 4, line=0)
    return close('GThigh')
def shin():
    b = U(ell((.012, 0, -.015), (.112, .106, .100)), rc((0, 0, -.03), (.0, 0, -.13), .108, .112), k=.03); hem = lambda P: -.152 + .020 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 7 + 1) + .012 * (fbm(P, 18, 3) - .5) - P[:, 2]; f = fold_(b, 9, .009); solid(And(f, hem, k=.006), 'cloth', 900, (-.17, -.16, -.24), (.17, .16, .12), .0078, team=True, hook=lambda C, M, P, N: (mix(C, rgb('3a2a22'), (ss(.05, .0, -hem(P)) * .6)[:, None]), M))
    s = U(rc((0, 0, -.10), (0, 0, -.27), .090, .082), ell((.0, 0, -.13), (.100, .098, .030)), k=.015); solid(lambda P: s(P) - .004 * np.sin(P[:, 2] * 110 + 3 * vn(P, 8, 2)), 'boot', 700, (-.14, -.13, -.32), (.14, .13, -.06), .0072)
    st = band(s, (0, 0, -.205), (.12, 0, 1), .017, .010); solid(st, 'leather', 240, (-.14, -.13, -.27), (.14, .13, -.14), .0072, hide=[s]); buckle(st, (.03, -.5, -.205), (0, 1, 0), (0, 0, 1), .024, .024); k = ell((.095, -.012, -.010), (.034, .072, .070), cut=.10, seed=9, k=.006); solid(k, 'iron', 220, (.03, -.11, -.10), (.16, .09, .08), .0065); rivets(k, [((.4, y - .012, z - .01), (-1, 0, 0)) for y, z in ((-.045, .025), (.045, .025), (0, -.045))], .010); return close('GShin')
def boot():
    """Origin at the ankle, sole at z -.10."""
    up = U(ell((-.010, 0, -.010), (.092, .086, .085)), ell((.080, 0, -.045), (.135, .092, .062)), k=.05); f = And(up, lambda P: -P[:, 2] - .076, k=.006); solid(lambda P: f(P) - .004 * np.sin((P[:, 0] + .6 * P[:, 2]) * 100) * ss(.12, .07, P[:, 0]) * ss(.0, .04, P[:, 0]), 'boot', 900, (-.14, -.13, -.11), (.26, .13, .11), .0065)
    so = lambda P: np.maximum(np.abs(P[:, 2] + .084) - .017, U(cy((.105, 0, -.084), .098, .03, .004, sq=(1.18, 1)), cy((-.035, 0, -.084), .088, .03, .004), bx((.03, 0, -.084), (.07, .086, .03), .004), k=.03)(P)); solid(so, 'leatherd', 420, (-.15, -.13, -.13), (.26, .13, -.05), .0068)
    cap = And(Grow(up, .010), lambda P: .118 - P[:, 0] + .12 * (P[:, 2] + .05), lambda P: -P[:, 2] - .070, k=.007); solid(cap, 'iron', 420, (.06, -.13, -.11), (.27, .13, .06), .0065, hide=[Grow(up, .002)]); rivets(cap, [((.142, y, .3), (0, 0, -1)) for y in (-.045, 0, .045)], .010); return close('GBoot')

# ---- the hook: hammered out of one bar, ground to an edge inside. Origin at the eye, point of the throw along +X
def hook_curve():
    t = np.linspace(0, 1, 60); s = np.where(t < .36, t / .36, 1); x = s * .30; z = np.zeros(60); a = np.clip((t - .36) / .64, 0, 1) * 3.75; R = .165; x = x + np.sin(a) * R * (1 - .10 * a / 3.75); z = -(1 - np.cos(a)) * R; return np.stack([x, z], 1).astype(F), t.astype(F)
def hook_f():
    C, t = hook_curve(); wd = np.interp(t, [0, .12, .36, .62, .85, 1], [.034, .036, .046, .066, .050, .004]).astype(F); th = np.interp(t, [0, .36, .62, .88, 1], [.028, .032, .040, .026, .004]).astype(F); mid = A(.30, -.165)
    def f(P):
        q = P[:, [0, 2]]; a, b = C[:-1], C[1:]; ba = b - a; h = np.clip(((q[:, None] - a) * ba).sum(-1) / (ba * ba).sum(-1), 0, 1); d = ln(q[:, None] - a - h[..., None] * ba); i = d.argmin(1); r = np.arange(len(q)); hh = h[r, i]; D = d[r, i]; w = wd[i] * (1 - hh) + wd[i + 1] * hh; k = th[i] * (1 - hh) + th[i + 1] * hh; tt = t[i] * (1 - hh) + t[i + 1] * hh
        inn = np.sign(ln(C[i] * (1 - hh[:, None]) + C[i + 1] * hh[:, None] - mid) - ln(q - mid)) * D * ss(.36, .46, tt); y = np.abs(P[:, 1]); edge = ss(-.2, 1.0, inn / np.maximum(w, .004)); kk = k * (1 - .90 * edge); a1, a2 = D - w, y - kk; return np.maximum(np.maximum(a1, a2), (a1 + a2 + .016 * (1 - edge)) * .7071) * .8
    return f, mid, C
def hook():
    f, mid, C = hook_f(); g = Disp(f, 26, .007, 4); inner = lambda P: ss(.150, .112, ln(P[:, [0, 2]] - mid)) * ss(.26, .32, P[:, 0])
    def coat(C_, M, P, N): r = ss(.45, .7, fbm(P, 9, 3)) * ss(.36, .1, P[:, 0]); C_ = mix(C_, rgb('8a4418'), (r * .6)[:, None]); b = inner(P); C_ = mix(C_, rgb('d8823a'), (b * .75)[:, None]); tip = ss(.13, .02, ln(P[:, [0, 2]] - C[-1])); C_ = mix(C_, rgb('5a0c10'), (tip * ss(.35, .6, fbm(P, 24, 8)) * .9)[:, None]); return C_, M
    solid(g, 'steel', 2600, (-.08, -.08, -.42), (.54, .08, .10), .0060, hook=coat); solid(U(At(tor((0, 0, 0), .040, .0165), (-.030, 0, 0), X90), k=0), 'iron', 330, (-.11, -.05, -.08), (.05, .05, .08), .0060)
    wr = lambda P: ln(P[:, 1:]) - .047 - .006 * np.abs(np.sin((P[:, 0] + .15 * P[:, 1]) * 95)); solid(And(wr, lambda P: np.abs(P[:, 0] - .155) - .075, k=.006), 'burnt', 600, (.05, -.08, -.08), (.26, .08, .08), .0062); return close('GHook')
def link(): solid(At(tor((0, 0, 0), .030, .0115, sq=(1.55, 1, 1)), (0, 0, 0), X90), 'iron', 260, (-.08, -.04, -.06), (.08, .04, .06), .0052); return close('GLink')      # one chain link along X, .105 from the next
def dangle():
    """A short chain with a small hook, hanging from the belt."""
    for i in range(5): solid(At(tor((0, 0, 0), .019, .0070, sq=(1, 1.4, 1)), (0, 0, -.026 - i * .042), (math.pi / 2, 0, i * math.pi / 2 + .3)), 'steel', 110, (-.05, -.05, -.076 - i * .042), (.05, .05, .024 - i * .042), .0045, line=.6)
    k = np.linspace(0, 1, 20); a = np.clip((k - .25) / .75, 0, 1) * 3.8; r = .042; tube(np.stack([np.where(k < .25, 0, r - r * np.cos(a)), k * 0, np.where(k < .25, -.215 - k / .25 * .05, -.265 - r * np.sin(a))], 1), .0125 * (1 - .8 * np.clip((k - .6) / .4, 0, 1) ** 1.4), 'steel', 7, up=(0, 1, 0)); return close('GDangle')
def rag_(): return rag('GRag', .34, .15, .10, 6, lambda u, v: .02 * np.sin(u * math.pi) + .01 * v, .24, .012, 8, 9)                 # torn cloth on the pack, team colour

PARTS = dict(GHead=head, GJaw=jaw, GTorso=torso, GPack=pack, GPelvis=pelvis, GArm=arm, GFore=fore, GHand=hand, GThigh=thigh, GShin=shin, GBoot=boot, GHook=hook, GLink=link, GDangle=dangle, GRag=rag_); TWICE = ('GArm', 'GFore', 'GHand', 'GThigh', 'GShin', 'GBoot')
if __name__ == '__main__':
    only = os.environ.get('ONLY'); made = {n: f() for n, f in PARTS.items() if not only or n in only.split(',')}
    for i, o in enumerate(made.values()): o.location = (i * .75, 0, 0)
    print('GROK TRIS', sum(len(o.data.polygons) * (2 if n in TWICE else 1) for n, o in made.items())); export()

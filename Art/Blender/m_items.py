# blender -b --factory-startup -t 4 -P m_items.py -- [preview.png]
# Crates (common, rare, legendary), spring pad and rock shard, sculpted with the tools of m_hero.py. Lamp and Crystal are simple stand-ins.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from m_hero import *
RGLOW = {0: 'fff0d2', 1: '2fb4ff', 3: 'ffb52e'}      # pale, blue, gold: the same three as Art.Rarity in the game
KIND = (0, 1, 3)                                  # common, rare, legendary. 2 (epic) is not dropped any more
PAINT.update({
    'plank': ('8b7355', '2c2118', 'd9c39c', .72, 0, .55, .8), 'post': ('6b5640', '1f1610', 'c2a981', .7, 0, .5, .8), 'rope': ('b39a6c', '43341f', 'dcc697', .9, 0, .45, .5), 'zinc': ('6d747a', '22262b', 'e2e9ec', .38, 1, .4, 1),
    'cobalt': ('1d4f8c', '081a38', '6fb8f2', .30, .55, .4, .9), 'silver': ('8494a4', '1d2834', 'e4eef6', .30, 1, .5, .9), 'ice': ('3fb2ff', '0a4fae', 'e2f8ff', .08, 2.50, .5, 1),
    'lacquer': ('4a1016', '14050a', 'a13a34', .24, 0, .45, .7), 'gold': ('ac6c12', '321503', 'f6c85c', .28, 1, .6, .85), 'bonegold': ('c08a2c', '2a1204', 'ffe49c', .34, .8, .6, 1), 'dark': ('0c0708', '050203', '1a0e0c', .8, 0, .2, 0)})
def burn(col, power, core=None):
    """Light of one colour; with core = (point, radius) it is nearly white in the middle."""
    def h(C, M, P, N):
        c = C * 0 + rgb(col)
        if core: c = mix(mix(c, A(1, 1, 1), .72), c, ss(0, core[1], ln(P - A(*core[0])))[:, None])
        return c, M * 0 + A(.3, 2 + power)
    return h
def blaze(C, M, P, N):
    """What shines out of the legendary chest: white gold in the middle, deep orange towards the sides and corners."""
    t = ss(.10, .60, np.abs(P[:, 0])) + (fbm(P, 11, 8) - .5) * 1.3 + ss(.6, 1, N[:, 2]) * .15; return mix(mix(rgb('fff0b4'), rgb('ffb224'), ss(0, .45, t)[:, None]), rgb('e0560a'), ss(.45, 1.1, t)[:, None]), M * 0 + np.stack([M[:, 0] * 0 + .4, 2 + 1.7 * mix(1, .45, ss(.3, 1.1, t))], 1)
def turn(p, piv, a): c, s = math.cos(a), math.sin(a); y, z = p[1] - piv[1], p[2] - piv[2]; return (p[0], piv[1] + y * c - z * s, piv[2] + y * s + z * c)
def gem(c, d, L, r, seed=0, tris=70, m='ice'):
    """Six-sided crystal growing from c along d, sharpened at the end."""
    d = unit(A(*d)); rot = Vector(d.tolist()).to_track_quat('Z', 'Y').to_euler(); R = (rot.x, rot.y, rot.z); body = cy((0, 0, L * .5), r * .86, L * .5, .004, r2=r, n=6); k = r * 1.75
    tip = lambda P: np.max([(P[:, 0] * math.cos(i * math.tau / 6) + P[:, 1] * math.sin(i * math.tau / 6)) * k + (P[:, 2] - L) * r * (1 + .25 * math.sin(seed + i * 2)) for i in range(6)], 0) / math.hypot(k, r)
    f = At(And(body, tip), c, R); e = A(*c) + d * L; lo, hi = np.minimum(A(*c), e) - r * 1.3, np.maximum(A(*c), e) + r * 1.3
    grow = lambda C, M, P, N: (mix(mix(rgb('053a9c'), rgb('1f9dff'), ss(0, .8, ((P - A(*c)) @ d) / L)[:, None]), rgb('e8fbff'), np.clip(ss(.72, 1, ((P - A(*c)) @ d) / L) * .55 + np.clip(C.mean(1) - .62, 0, 1), 0, 1)[:, None]), M)
    return solid(f, m, tris, lo, hi, max(.006, r / 14), hook=grow, line=.6)
def lid(R, h, w, y0, z0, bev=.02):
    """Barrel lid: a flat arch, h high and 2 R deep, along X."""
    return And(At(cy((0, 0, 0), R, w, bev, X), (0, y0, z0), s=(1, 1, h / R)), pl((0, 0, -1), -z0))
def crate(k):
    """Three containers that differ in shape before colour: a nailed plank box (common), a banded steel chest with crystals (rare), a horned gold reliquary (legendary).
    The front looks along -Y, the floor is at z -.45 (the hit box of the rules), rarer ones are larger."""
    F0 = -.45; g = RGLOW[k]
    if k == 0:
        W, D, H = .46, .37, .33; zc = F0 + H + .03
        seams = lambda P: np.abs(((P[:, 2] - F0 - .03) / .165 + .5) % 1 - .5) * .165; grain = lambda f: lambda P: f(P) + .0016 * np.sin((P[:, 2] + .012 * np.sin(P[:, 0] * 7 + P[:, 1] * 5)) * 230 + 3 * vn(P, 4, 2))
        tone = lambda C, M, P, N: (C * (.74 + .5 * hsh(np.stack([np.floor((P[:, 2] - F0 - .03) / .165).astype(np.int64), (N[:, 0] > .7).astype(np.int64), (N[:, 1] > 0).astype(np.int64)], 1), 5))[:, None], M)
        solid(Line(grain(bx((0, 0, zc), (W - .03, D - .03, H), .012)), seams, .010, .030), 'plank', 1300, (-W, -D, F0), (W, D, zc + H + .03), .009, hook=tone)
        for sx in (-1, 1):                                                       # corner posts and feet
            for sy in (-1, 1): solid(Disp(bx((sx * (W - .045), sy * (D - .045), zc), (.060, .060, H + .025), .014), 16, .012, 7 + sx), 'post', 120, (sx * W - .12, sy * D - .12, F0 - .02), (sx * W + .12, sy * D + .12, zc + H + .05), .010)
        a = math.atan2(2 * H - .10, 2 * W - .22); solid(Disp(bx((0, -D + .010, zc), (.445, .020, .046), .008, (0, a, 0)), 18, .008, 4), 'post', 200, (-W, -D - .04, F0), (W, -D + .06, zc + H), .008)            # one brace across the front
        for sx in (-1, 1): solid(Disp(bx((sx * (W - .012), 0, zc), (.020, .30, .046), .008, (a * sx, 0, 0)), 18, .008, 4), 'post', 130, (sx * W - .06, -D, F0), (sx * W + .05, D, zc + H), .009)
        for sx in (-1, 1):                                                       # zinc shoes on the corners, with nails
            for z in (F0 + .085, zc + H - .06):
                c = (sx * (W - .045), -D + .045, z); solid(Cut(bx(c, (.076, .076, .070), .008), bx((c[0] - sx * .03, c[1] + .03, z), (.092, .092, .1), .004)), 'zinc', 110, (c[0] - .12, c[1] - .12, z - .10), (c[0] + .12, c[1] + .12, z + .10), .007); [rivet((c[0] + dx, -D - .031, z + dz), (0, -1, 0), .015, 'zinc') for dx in (-.045, .045) for dz in (-.038, .038)]
        # the lid was forced once: it sits crooked, and pale light leaks from under it
        zt = zc + H + .066; rot = (-.050, .035, .03); L = U(*[bx((x, 0, 0), (.118, D + .045, .032), .010) for x in (-.372, -.124, .124, .372)]); solid(At(Disp(L, 14, .012, 6), (0, 0, zt), rot), 'plank', 620, (-W - .12, -D - .12, zt - .12), (W + .12, D + .12, zt + .12), .009, hook=lambda C, M, P, N: (C * (.85 + .4 * hsh(np.stack([np.floor((P[:, 0] + .496) / .248).astype(np.int64)] * 3, 1), 9))[:, None], M))
        for y in (-.27, .27): solid(At(Disp(bx((0, y, .045), (W + .015, .042, .018), .008), 18, .008, 4), (0, 0, zt), rot), 'post', 150, (-W - .1, y - .12, zt - .05), (W + .1, y + .12, zt + .15), .009)
        solid(bx((0, 0, zc + H + .012), (W - .050, D - .045, .030), .004), 'ember', 40, (-W, -D, zc + H - .04), (W, D, zc + H + .08), .012, line=0, hook=burn('ffdca0', .62))
        # rope round the middle with a knot, and the padlock hanging from it
        for x in (.0,):
            hoop = [(x + .012 * math.sin(i * 2.1), y, z) for i, (y, z) in enumerate(((0, zt + .072), (-.25, zt + .075), (-D - .062, zt + .03), (-D - .05, zt - .06), (-D - .035, zc + .15), (-D - .040, zc), (-D - .035, zc - .2), (-D - .03, F0 + .02)))]
            for dx in (-.022, .022): tube([(p[0] + dx, p[1], p[2]) for p in hoop], [.021] * len(hoop), 'rope', 6)
        body = U(bx((0, 0, 0), (.088, .034, .078), .018), cy((0, -.036, .005), .030, .008, .004, X90)); c = (0, -D - .085, zc + .07); solid(At(Cut(body, U(cy((0, -.05, .012), .012, .03, .001, X90), bx((0, -.05, -.012), (.006, .03, .022), .001))), c, (0, .10, 0)), 'zinc', 320, (c[0] - .13, c[1] - .08, c[2] - .13), (c[0] + .13, c[1] + .06, c[2] + .13), .006); solid(And(tor((0, c[1], c[2] + .075), .052, .015, X90), pl((0, 0, -1), -(c[2] + .06))), 'zinc', 130, (-.09, c[1] - .04, c[2] + .05), (.09, c[1] + .04, c[2] + .16), .006)
    elif k == 1:
        W, D = .52, .40; z1 = .10; b = And(bx((0, 0, (F0 + z1) / 2 + .02), (W, D, (z1 - F0) / 2 - .02), .05), pl((1, 0, -.16), W - .015), pl((-1, 0, -.16), W - .015), pl((0, -1, -.16), D - .015), k=.01)
        solid(Disp(b, 9, .008, 2), 'cobalt', 620, (-W - .05, -D - .05, F0 - .03), (W + .05, D + .05, z1 + .04), .010); zl = z1 + .045; ar = lid(D, .31, W - .005, 0, zl, .04); solid(Disp(ar, 9, .008, 3), 'cobalt', 640, (-W - .05, -D - .05, zl - .03), (W + .05, D + .05, zl + .37), .010)
        solid(bx((0, 0, z1 + .022), (W - .028, D - .022, .024), .006), 'ember', 60, (-W, -D, z1 - .03), (W, D, z1 + .08), .010, line=0, hook=burn(g, 1.3))                    # the seam glows all the way round
        for z, h in ((z1 - .018, .026), (zl + .024, .026)): solid(Cut(bx((0, 0, z), (W + .028, D + .028, h), .010), bx((0, 0, z), (W - .03, D - .03, .1), .01)), 'silver', 320, (-W - .06, -D - .06, z - .05), (W + .06, D + .06, z + .05), .009)
        for x in (-.375, .375):                                                  # two heavy bands over body and lid
            out = U(And(At(cy((0, 0, 0), D + .034, .058, .014, X), (x, 0, zl), s=(1, 1, .345 / (D + .034))), pl((0, 0, -1), -zl)), And(bx((x, 0, (F0 + z1) / 2), (.058, D + .034, (z1 - F0) / 2 + .01), .014), pl((0, -1, -.16), D + .022))); solid(Cut(out, bx((x, 0, -.2), (.1, D - .04, .34), .01), At(cy((0, 0, 0), D - .02, .1, .01, X), (x, 0, zl), s=(1, 1, .29 / (D - .02)))), 'silver', 560, (x - .1, -D - .08, F0 - .03), (x + .1, D + .08, zl + .40), .010)
            sg = 1 if x > 0 else -1; [rivet((x, -D - .036 + .16 * (z - F0) * 0 + dy, z), (0, -1, .1), .026, 'silver', .7) for z, dy in ((-.33, .058), (-.08, .012))]
            solid(And(bx((x, -.02, F0 + .035), (.088, D + .070, .055), .022)), 'silver', 190, (x - .13, -D - .13, F0 - .03), (x + .13, D + .12, F0 + .12), .010)                      # feet
        for sx in (-1, 1):                                                       # carrying rings on the sides
            solid(bx((sx * (W - .005), 0, -.08), (.030, .10, .055), .012), 'silver', 90, (sx * W - .07, -.14, -.16), (sx * W + .07, .14, 0), .009); solid(tor((sx * (W + .035), 0, -.165), .085, .018, Y90), 'silver', 220, (sx * W + sx * .035 - .04, -.13, -.29), (sx * W + sx * .035 + .04, .13, -.04), .008)
        # lock: a six-sided silver plate that holds a burning blue stone
        c = (0, -D - .022, .075); solid(Cut(cy(c, .185, .030, .014, X90, n=6), cy((0, -D - .06, .075), .118, .030, .004, X90, n=6)), 'silver', 420, (-.23, -D - .08, -.14), (.23, -D + .03, .30), .008); solid(And(ell((0, -D - .030, .075), (.128, .075, .128), cut=.13, n=16, seed=6, k=.002)), 'ice', 260, (-.16, -D - .13, -.08), (.16, -D + .03, .23), .007, line=0, hook=burn(g, 1.5, ((0, -D - .10, .10), .15)))
        [rivet((math.sin(a) * .160, -D - .052, .075 + math.cos(a) * .160), (0, -1, 0), .017, 'silver', .7) for a in [i * math.tau / 6 + math.tau / 12 for i in range(6)]]
        # crystals have broken through the lid
        for q in (((-.13, .02, .34), (-.45, -.18, 1), .40, .084, 1), ((.03, .06, .36), (.10, .02, 1), .56, .108, 2), ((.18, -.02, .34), (.62, -.20, 1), .35, .076, 3), ((-.03, -.15, .33), (-.14, -.72, 1), .27, .064, 4), ((-.24, .06, .32), (-1, .05, .9), .27, .056, 5), ((.12, -.14, .33), (.38, -.8, .9), .22, .050, 6), ((.27, .05, .32), (1.2, .1, .8), .20, .044, 7)): gem(*q)
        solid(Cut(ell((.0, 0, .405), (.29, .21, .062), cut=.28, n=18, seed=9, k=.003)), 'silver', 190, (-.36, -.28, .33), (.36, .28, .50), .010)                    # torn rim round them
    else:
        W, D = .56, .42; z1 = .06; b = And(bx((0, 0, (F0 + .10 + z1) / 2), (W, D, (z1 - F0 - .10) / 2), .03), pl((1, 0, -.22), W - .01), pl((-1, 0, -.22), W - .01), pl((0, -1, -.22), D - .01), k=.012)
        solid(Disp(b, 10, .006, 2), 'lacquer', 520, (-W - .05, -D - .05, F0), (W + .05, D + .05, z1 + .04), .010)
        for z, h, o in ((z1 - .012, .034, .034), (F0 + .125, .036, .012)): solid(Cut(bx((0, 0, z), (W + o, D + o, h), .014), bx((0, 0, z), (W - .07, D - .07, .1), .01)), 'gold', 360, (-W - .07, -D - .07, z - .06), (W + .07, D + .07, z + .06), .009)
        slope = lambda z: D - .01 + .22 * z * .976
        for x in (-.44, .44): solid(And(bx((x, 0, (F0 + .1 + z1) / 2), (.070, D + .030, (z1 - F0 - .1) / 2), .012), pl((0, -1, -.22), D + .016)), 'gold', 240, (x - .1, -D - .07, F0 + .05), (x + .1, D + .07, z1 + .03), .010); [rivet((x, -slope(z) - .020, z), (0, -1, -.2), .030, 'gold', .8) for z in (-.22, -.06)]
        for sx in (-1, 1):                                                       # lion feet: three claws each
            for sy in (-1, 1):
                q = (sx * (W - .07), sy * (D - .06), F0 + .07); solid(U(ell(q, (.095, .095, .070)), *[rc((q[0] + sx * .03 * j, q[1] + sy * .04, q[2] - .01), (q[0] + sx * (.05 + .035 * j), q[1] + sy * (.115 - .02 * abs(j)), F0 + .030), .036, .026) for j in (-1, 0, 1)], k=.02), 'gold', 230 if sy < 0 else 120, (q[0] - .19, q[1] - .19, F0 - .02), (q[0] + .19, q[1] + .19, F0 + .17), .009)
        # treasure light: a burning heap between body and lid, whiter in the middle and in the hollows
        solid(And(Disp(ell((0, .03, z1 - .03), (W + .02, D + .02, .165), cut=.10, n=34, seed=12, k=.004), 11, .05, 5), bx((0, 0, z1 + .05), (W - .045, D - .045, .12), .01)), 'ember', 300, (-W, -D, z1 - .08), (W, D, z1 + .19), .010, line=0, hook=blaze)
        # the lid stands ajar, hinged at the back
        piv = (0, D, z1 + .02); op = -.21; T = lambda f: At(lambda P: f(P + A(*piv)), piv, (op, 0, 0)); lo, hi = (-W - .12, -D - .16, z1 - .02), (W + .12, D + .16, z1 + .66); zl = z1 + .02
        solid(T(Disp(lid(D, .30, W - .015, 0, zl, .03), 10, .006, 3)), 'lacquer', 700, lo, hi, .011); solid(T(Cut(bx((0, 0, zl + .032), (W + .036, D + .036, .036), .014), bx((0, 0, zl), (W - .06, D - .06, .1), .01))), 'gold', 400, lo, hi, .010)
        for x in (-.44, 0, .44): w = .070 if x else .052; solid(T(And(At(cy((0, 0, 0), D + .034, w, .014, X), (x, 0, zl), s=(1, 1, .342 / (D + .034))), Neg(At(cy((0, 0, 0), D - .03, .2, .01, X), (x, 0, zl), s=(1, 1, .28 / (D - .03)))), pl((0, 0, -1), -zl))), 'gold', 330, (x - .1, lo[1], lo[2]), (x + .1, hi[1], hi[2]), .010)
        for i in range(7): x = (i - 3) * .145; h = .19 - .032 * abs(i - 3); q = [turn(p, piv, op) for p in ((x, .0, zl + .31), (x, -.01, zl + .33 + h * .45), (x + .018 * (i - 3), .01, zl + .32 + h))]; tube(q, [.044, .030, .003], 'gold', 5, .6, up=(0, 1, 0))            # a crown of thorns along the ridge
        # horns sweep out of the lid: the outline nothing else has
        for sx in (-1, 1):
            n = 22; t = np.linspace(0, 1, n); a = -.35 + t * 2.75; R = .30 * (1 - .30 * t); pts = np.stack([sx * (W - .02 + .145 + np.sin(a) * R * .72 - .02), -.08 - .10 * t, zl + .20 + .16 - np.cos(a) * R * .92 + .20 * t], 1); saw = (t * 9) % 1; ring = (1 - saw) * ss(0, .25, saw); r = .078 * (1 - t * .93) ** .8 * (.90 + .16 * ring)
            tube([turn(p, piv, op) for p in pts], r, 'bonegold', 10, up=(0, 1, 0), hook=lambda C, M, P, N, ring=ring, n=n: (C * (.55 + .5 * np.append(np.repeat(ring, 10), 1))[:, None], M)); q = turn((sx * (W - .01), -.08, zl + .13), piv, op); solid(cy(q, .115, .035, .016, (0, sx * 1.35, 0), n=8), 'gold', 160, (q[0] - .14, q[1] - .14, q[2] - .14), (q[0] + .14, q[1] + .14, q[2] + .14), .010)
        # the lock is a golden skull that bites into the rim, with light behind its eyes
        y = -D - .055; Z = .085; S = lambda x, dy, z: (x, y + dy, Z + z); cran = U(ell(S(0, .02, .07), (.168, .120, .150), cut=.05, seed=3, k=.02), rc(S(-.105, -.02, -.02), S(.105, -.02, -.02), .050, .050), ell(S(0, -.035, -.075), (.088, .070, .080), cut=.05, seed=5, k=.01), k=.035); brow = Mir2(rc(S(.020, -.100, .066), S(.128, -.055, .112), .024, .021))
        socks = Mir2(ell(S(.066, -.105, .020), (.054, .078, .046), rot=(0, .35, 0))); nose = U(rc(S(-.016, -.12, -.060), S(0, -.12, -.022), .017, .009), rc(S(.016, -.12, -.060), S(0, -.12, -.022), .017, .009)); teeth = lambda P: np.where((P[:, 2] < Z - .098) & (P[:, 1] < y), .016 * np.exp(-((np.abs((P[:, 0] / .036) % 1 - .5) * .036) / .0055) ** 2), 0); f = Cut(U(cran, brow, k=.014), socks, nose, k=.004); solid(lambda P: f(P) + teeth(P), 'bonegold', 1500, (-.22, y - .16, Z - .20), (.22, y + .16, Z + .26), .0065, hook=lambda C, M, P, N: (mix(rgb('1a0602'), C, ss(-.010, .012, np.minimum(socks(P), nose(P)))[:, None]), M))
        for sx in (-1, 1): solid(ell(S(sx * .066, -.074, .018), (.030, .026, .024)), 'ember', 60, S(sx * .066 - .05, -.12, -.03), S(sx * .066 + .05, -.02, .07), .005, line=0, hook=burn('ff7a10', 2.0))
        for sx in (-1, 1): tube([S(sx * .10, .0, .165), S(sx * .150, -.03, .235), S(sx * .135, -.06, .315)], [.032, .022, .002], 'gold', 6)
        for sx in (-1, 1): solid(ell((sx * .285, -slope(-.14) - .004, -.14), (.060, .040, .060), cut=.12, n=14, seed=8, k=.002), 'ember', 110, (sx * .285 - .09, -D - .06, -.24), (sx * .285 + .09, -D + .10, -.04), .007, line=0, hook=burn(g, 1.1, ((sx * .285 - .015, -D - .02, -.12), .07))); solid(Cut(cy((sx * .285, -slope(-.14) + .002, -.14), .084, .020, .010, X90, n=8), cy((sx * .285, -D, -.14), .058, .1, .004, X90)), 'gold', 200, (sx * .285 - .11, -D - .06, -.25), (sx * .285 + .11, -D + .10, -.03), .007)
    return close(f'Crate{k}', (k * 1.6, 0, 0))
def Mir2(f): return lambda P: f(np.stack([np.abs(P[:, 0]), P[:, 1], P[:, 2]], 1))      # mirrored left to right
def pad():
    solid(cy((0, 0, .055), 1.13, .055, .03, n=12), 'iron', 420, (-1.3, -1.3, -.02), (1.3, 1.3, .13), .022); [solid(tor((0, 0, .115 + i * .035), .80 - .03 * i, .022), 'steel', 300, (-.9, -.9, .08 + i * .035), (.9, .9, .15 + i * .035), .016) for i in range(2)]
    plate = Cut(cy((0, 0, .215), .97, .045, .022), cy((0, 0, .275), .60, .03, .01)); st = lambda P: ss(.42, .58, ((np.arctan2(P[:, 1], P[:, 0]) / math.tau * 12) % 1) * 1.) * ss(.66, .68, ln(P[:, :2])) * ss(.94, .92, ln(P[:, :2]))
    def worn(C, M, P, N): t = st(P) * ss(.38, .52, fbm(P, 9, 4)) * ss(.5, .8, N[:, 2]); M = M.copy(); M[:, 1] *= 1 - t; M[:, 0] = mix(M[:, 0], .75, t); return mix(C, rgb('b5852a') * (.6 + .5 * fbm(P, 25, 6))[:, None], t[:, None]), M
    solid(plate, 'iron', 1500, (-1.05, -1.05, .15), (1.05, 1.05, .30), .016, hook=worn); [rivet((math.cos(a) * .63, math.sin(a) * .63, .26), (0, 0, 1), .035) for a in [i * math.tau / 10 for i in range(10)]]
    solid(cy((0, 0, .27), .30, .035, .02, n=8), 'steel', 160, (-.4, -.4, .2), (.4, .4, .34), .014); solid(ell((0, 0, .30), (.15, .15, .05)), 'ember', 90, (-.2, -.2, .27), (.2, .2, .38), .012, line=0, hook=burn('ff8a2e', .7))
    for a in (-1.57, -.9, -2.25): c, s_ = math.cos(a), math.sin(a); solid(bx((c * 1.06, s_ * 1.06, .105), (.05, .10, .045), .014, (0, 0, a)), 'brass', 90, (c * 1.06 - .15, s_ * 1.06 - .15, .03), (c * 1.06 + .15, s_ * 1.06 + .15, .18), .013)
    return close('Pad', (0, 0, -2))
def chunk(): solid(ell((0, 0, 0), (.50, .42, .45), cut=.24, n=15, seed=5, k=.012), 'stone', 110, (-.6, -.6, -.6), (.6, .6, .6), .03); return close('Chunk', (6.6, 0, -2))
def stand_ins():
    cyl((0, 0, .9), .035, .9, DARK, bev=0, v=8); cyl((0, 0, .36), .26, .10, BRASS, r2=.10); ball((0, 0, .14), (.17, .17, .22), 'FFE9A0', shade=0)
    for i in range(4): a = i * math.pi / 2; box((math.cos(a) * .18, math.sin(a) * .18, .14), (.035, .035, .42), DARK, bev=.01)
    cyl((0, 0, -.08), .2, .06, BRASS); finish('Lamp', (3, 0, -2))
    for i, (x, h, t, r) in enumerate(((0, 1.7, .05, .30), (.36, 1.15, .42, .22), (-.36, 1.25, -.38, .24), (.16, .8, .75, .17), (-.18, .75, -.8, .16))):
        col = ('FF63C1', 'FF8AD4', 'E645B0', 'FFA6E0', 'FF7ACB')[i]; bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=r * .75, radius2=r, depth=h * .7, location=(0, 0, h * .35)); o = act(); o.location = (0, 0, 0)
        for v in o.data.vertices: v.co.z += h * .35
        for f in list(o.data.polygons): pass
        o.rotation_euler = (0, t, .4 + i); o.location = (x * .5, i % 2 * .15, 0); done(o, col, smooth=False, shade=.35); bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=r, radius2=.01, depth=h * .3); o = act()
        for v in o.data.vertices: v.co.z += h * .85
        o.rotation_euler = (0, t, .4 + i); o.location = (x * .5, i % 2 * .15, 0); done(o, 'FFD3F1', smooth=False, shade=.3)
    finish('Crystal', (5, 0, -2))

if __name__ == '__main__':
    for k in KIND: crate(k)
    pad(); chunk(); stand_ins(); export()

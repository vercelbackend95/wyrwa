# blender -b --factory-startup -t 4 -P m_agent.py -- [preview.png]          (or: python m_agent.py -P m_agent.py -- , with the bpy package)
# The Agent: a soldier of a special unit, and his rifle in four versions with the grenade launcher under its barrel, his knife, a grenade, a cartridge case and the injector.
# Between helmet and scarf one sees a real face: agent_body.npz, the MakeHuman base mesh (CC0), shaped by agent_body.py. Everything else is sculpted with frost_kit.py.
# Joints sit at the origin, he faces +X, limbs and the scarf hang down -Z. Limbs are modelled for the right side, the one towards the camera; what differs on the left has a mesh of its own.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import frost_kit as H
from frost_kit import *
PAINT.update({
    'uni': ('5a5f49', '14170f', '9a9f86', .86, 0, .35, .35), 'gear': ('564837', '1a140d', 'a58a66', .74, 0, .45, .7), 'strap': ('33302a', '0f0e0b', '777060', .8, 0, .35, .6), 'helm': ('4b5148', '101310', 'b4bbac', .52, 0, .45, 1.0),
    'gun': ('2b2f34', '0b0d10', '9aa3aa', .36, .9, .35, 1.0), 'poly': ('24272a', '0a0b0d', '6a7076', .55, 0, .3, .9), 'tan': ('8a6e4b', '33261a', 'd0ad7c', .56, 0, .45, 1.0), 'rubber': ('1b1c1e', '070708', '45484c', .7, 0, .3, .5),
    'glove': ('2f3230', '0d0e0e', '6d726c', .7, 0, .35, .8), 'boot': ('35291f', '100b07', '80664a', .6, 0, .5, .8), 'gold': ('b98236', '3a220c', 'ffdf96', .30, .95, .35, .9), 'edge': ('8f9aa2', '2a3036', 'f4f9fb', .20, 1, .25, 1.0), 'skinm': ('c08e74', '5c342a', 'e2b597', .48, 0, .0, .0),
    'lens': ('ffb347', 'e0651a', 'fff0c0', .10, 2.9, .05, 0), 'green': ('8dffb0', '2fbf62', 'eafff0', .1, 3.0, .05, 0), 'red': ('a8261e', '3c0a08', 'e8684e', .5, 0, .4, .7), 'white': ('d9d6cb', '77736a', 'ffffff', .6, 0, .4, .6)})
def solid(f, m, tris, *a, line=1, **k): return H.solid(f, m, tris * (1 if m == 'skinm' else .74) / 1.6, *a, line=line, **k)
def camo(C, M, P, N):
    """Three tones in broad flakes, worn paler where cloth rubs."""
    a, b = fbm(P * A(1, 1, 1.5), 11, 41), fbm(P * A(1, 1, 1.5), 13, 77); k = C / (rgb('5a5f49') + 1e-3); q = np.ones((len(P), 1), F); c = q * rgb('4c5347'); c = mix(c, q * rgb('252d27'), ss(.50, .54, a)[:, None]); c = mix(c, q * rgb('767260'), ss(.58, .61, b)[:, None]); c = mix(c, q * rgb('121512'), (ss(.63, .66, fbm(P * A(1, 1, 1.5), 16, 12)))[:, None]); return c * np.clip(k, 0, 1.5), M
def glow(h, power=3.0): return lambda C, M, P, N: (np.ones((len(P), 1), F) * rgb(h), np.stack([M[:, 0] * 0 + .2, M[:, 1] * 0 + 2 + (power - 2)], 1))
def creases(f, am, fr=8, s=1, st=(1, 1, 2.2)): st = A(*st); return lambda P: f(P) - am * (1 - np.abs(vn(P * st, fr, s) * 2 - 1) * 2)            # folds of heavy cloth
def spline(p, n):
    p = np.array(p, float); p = np.concatenate([[2 * p[0] - p[1]], p, [2 * p[-1] - p[-2]]]); t = np.linspace(0, len(p) - 3 - 1e-6, n); i = t.astype(int); u = (t - i)[:, None]; a, b, c, d = p[i], p[i + 1], p[i + 2], p[i + 3]
    return (.5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u ** 2 + (3 * b - a - 3 * c + d) * u ** 3)).astype(F)
def cord(pts, r, m='rubber', sides=5, line=0, n=None, **kw):
    n = n or (len(pts) * (6 if HI else 2)); c = spline(pts, n) if len(pts) > 2 else np.array(pts, F); n = len(c); k = 10 if HI else sides; tg = unit(np.gradient(c, axis=0)); V, N, T = [], [], []; u = None
    for i in range(n):
        u = np.cross(tg[i], A(.31, .52, .79)) if u is None else u - tg[i] * (u @ tg[i]); u = unit(u); q = np.cross(tg[i], u)
        for j in range(k): a = j / k * math.tau; d = u * math.cos(a) + q * math.sin(a); V.append(c[i] + d * r); N.append(d)
    T = [t for i in range(n - 1) for j in range(k) for t in ((i * k + j, (i + 1) * k + j, i * k + (j + 1) % k), (i * k + (j + 1) % k, (i + 1) * k + j, (i + 1) * k + (j + 1) % k))]; return add(Piece(np.array(V, F), np.array(T), np.array(N, F), m, None, line), **kw)

# ---- the face
BODY = np.load(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'agent_body.npz')); BV, BQ = BODY['V'], BODY['Q']; NECK = BODY['jp'][list(BODY['jn']).index('neck')].astype(F); EYES = BODY['eyes'][:, :3] - NECK; EYER = float(BODY['eyes'][0, 3])
def field(V, Q, h, band=14):
    """Distance field of a mesh. Cut ends are closed with a fan."""
    e = {}; T = np.concatenate([Q[:, [0, 1, 2]], Q[Q[:, 2] != Q[:, 3]][:, [0, 2, 3]]])
    for t in T:
        for a, b in ((t[0], t[1]), (t[1], t[2]), (t[2], t[0])): e[(a, b)] = 1
    nx = {}; [nx.setdefault(b, a) for a, b in e if (b, a) not in e]; caps, V = [], list(V)
    while nx:
        s = next(iter(nx)); loop = [s]
        while loop[-1] in nx: loop.append(nx.pop(loop[-1]))
        c = len(V); V.append(np.mean([V[i] for i in set(loop)], 0)); caps += [(loop[i], loop[i + 1], c) for i in range(len(loop) - 1)]
    T = np.concatenate([T, np.array(caps, T.dtype)]) if caps else T; g = openvdb.FloatGrid.createLevelSetFromPolygons(np.array(V, F), triangles=T.astype(np.uint32), transform=openvdb.createLinearTransform(voxelSize=h), halfWidth=float(band))
    bb = g.evalActiveVoxelBoundingBox(); lo = np.array(bb[0]) - 1; n = np.array(bb[1]) - lo + 2; a = np.zeros(n, F); g.copyToArray(a, ijk=tuple(int(x) for x in lo)); L = lo * h
    def f(P):
        q = (P - L) / h; c = np.clip(q, 0, n - 1.001); i = c.astype(np.int64); t = (c - i).astype(F); r = 0
        for x in (0, 1):
            for y in (0, 1):
                wx = (t[:, 0] if x else 1 - t[:, 0]) * (t[:, 1] if y else 1 - t[:, 1]); r = r + wx * (a[i[:, 0] + x, i[:, 1] + y, i[:, 2]] * (1 - t[:, 2]) + a[i[:, 0] + x, i[:, 1] + y, i[:, 2] + 1] * t[:, 2])
        return (r + ln((q - c) * h) * (np.abs(q - c).max(1) > 1e-4)).astype(F)
    return f
face_f = field(BV - NECK, BQ, .0012 if HI else .0018, 22 if HI else 16)
def eye(s):
    c = EYES[0 if s < 0 else 1]; r = EYER * .99; d = unit(A(1, s * .05 - .06, .0)); a = unit(np.cross(A(0, 0, 1), d)); b = np.cross(d, a); k = 40 if HI else 12
    R = (0, .05, .15, .17, .21, .29, .38, .445, .475, .505, .54, .8, 1.25) if HI else (0, .17, .20, .44, .50, .8, 1.2); V, N, C = [], [], []
    for t in R:
        for j in range(k):
            x = j / k * math.tau; n = d * math.cos(t) + (a * math.cos(x) + b * math.sin(x)) * math.sin(t); V.append(c + n * r * (1 + .045 * max(0, 1 - (t / .5) ** 2))); N.append(n); ray = .5 + .5 * math.sin(x * 17) * math.sin(x * 7 + 1)
            q = rgb('030405') if t < .168 else mix(rgb('9fc4d6'), rgb('35586c'), min(1, max(0, (t - .2) / .26)) * (.5 + .5 * ray)) if t < .46 else rgb('10181e') if t < .51 else rgb('d8d2c8')
            if math.sin(x) > 0 and t > .2: q = q * (1 - .55 * math.sin(x) * min(1, t / .45))
            C.append(q)
    T = [(i * k + j, i * k + (j + 1) % k, (i + 1) * k + j) for i in range(len(R) - 1) for j in range(k)] + [(i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j) for i in range(len(R) - 1) for j in range(k)]; C = np.array(C, F)
    add(Piece(np.array(V, F), np.array(T), np.array(N, F), 'skinm', None, 0), hook=lambda *_: (C, np.stack([np.full(len(C), .06, F), np.zeros(len(C), F)], 1)))
def head():
    Z = float(EYES[0, 2]); e = np.abs(EYES[0, 1])
    def paintface(C, M, P, N):
        y, z = np.abs(P[:, 1]), P[:, 2] - Z; ao = np.ones(len(P), F)
        for h, w in ((.004, .3), (.012, .3), (.03, .25)): ao *= 1 - w * np.clip(1 - face_f(P + N * h) / h, 0, 1)
        C = np.ones((len(P), 1), F) * rgb('b9876c') * (.94 + .12 * fbm(P, 90, 3))[:, None] * mix(rgb('6a3a34'), rgb('ffffff'), np.clip(ao, 0, 1)[:, None])
        d = np.sqrt(((y - e) / .026) ** 2 + ((z + .001) / .0165) ** 2); C = mix(C, rgb('191713'), (ss(1.25, .8, d + (fbm(P, 60, 8) - .5) * .7) * .86)[:, None])          # black grease round the eyes
        st = np.sin((P[:, 2] * 1.1 + P[:, 1] * .55) * 150 + 4 * fbm(P, 25, 5)); C = mix(C, rgb('39402b'), (ss(.25, .6, st) * (z < -.014) * .8)[:, None])                    # and two stripes across the cheeks
        br = np.exp(-(((z - .0225 - .20 * (y - e) - .004) / .0048) ** 2)) * ss(.010, .018, y) * ss(.056, .046, y) * (P[:, 0] > .05); C = mix(C, rgb('241a14'), (br * .9)[:, None]); sc_ = np.exp(-((P[:, 1] + .036 + .25 * (z - .01)) / .0013) ** 2) * ss(.05, .035, z) * ss(-.045, -.03, z); C = mix(C, rgb('e9b6a0'), (sc_ * .8)[:, None]); return C, np.stack([np.full(len(P), .46, F), np.zeros(len(P), F)], 1)
    solid(And(face_f, lambda P: P[:, 2] - Z - .058, lambda P: Z - .066 - P[:, 2], lambda P: .03 - P[:, 0], k=.001), 'skinm', 1100, (.02, -.10, Z - .08), (.20, .10, Z + .07), .0032, line=.3, hook=paintface); [eye(s) for s in (-1, 1)]
    nape = And(Grow(face_f, .004), lambda P: P[:, 2] - .15, lambda P: -.045 - P[:, 2], k=.004); solid(nape, 'poly', 260, (-.12, -.12, -.06), (.16, .12, .17), .006, hide=[lambda P: .06 - P[:, 0]])                      # a dark hood under it all
    # the helmet: high above the ears, with a seam, rails and pads
    c = A(.036, 0, Z + .040); sh = ell(tuple(c + A(-.006, 0, .002)), (.140, .113, .124)); rim = lambda P: Z + .038 + .020 * ss(.03, -.02, P[:, 0]) - .060 * ss(-.03, -.09, P[:, 0]) + .012 * ss(.05, .0, np.abs(P[:, 1])) * (P[:, 0] > .05) - P[:, 2]
    shell = And(sh, Neg(Grow(sh, -.014)), rim, k=.004); shell = Line(shell, lambda P: np.abs(P[:, 1]) - .052 - .10 * (P[:, 2] - Z - .10), .0030, .0035); solid(shell, 'helm', 1050, (-.13, -.13, Z - .06), (.19, .13, Z + .19), .0052, hook=camo_helm)
    solid(And(Grow(sh, .004), Neg(Grow(sh, -.004)), lambda P: np.abs(rim(P) + .007) - .0065, k=.002), 'rubber', 260, (-.14, -.13, Z - .06), (.20, .13, Z + .1), .005, line=.4)
    for s in (-1, 1):
        solid(And(Grow(sh, .013), Neg(Grow(sh, -.002)), bx((.000, s * .115, Z + .083), (.066, .05, .011), .004, (0, .10, 0)), k=.003), 'gun', 150, (-.09, s * .115 - .06, Z + .05), (.09, s * .115 + .06, Z + .12), .0045, line=.6)
        # ear cups with a bow over the helmet's edge
        q = A(.012, s * .100, Z - .012); solid(U(cy(tuple(q), .040, .022, .010, (math.pi / 2, 0, 0), sq=(.86, 1.1)), cy(tuple(q + A(0, s * .022, 0)), .026, .008, .005, (math.pi / 2, 0, 0), sq=(.86, 1.15)), k=.004), 'gear', 330, q - .07, q + .07, .0046); solid(tor(tuple(q - A(0, s * .012, 0)), .036, .011, (math.pi / 2, 0, 0), sq=(.88, 1.1, 1)), 'rubber', 150, q - .07, q + .07, .005, line=.4); cord([q + A(0, s * .016, .036), q + A(-.004, s * .020, .068), q + A(-.004, s * .012, .095)], .0060, 'gun', 6, .4)
        cord([q + A(.012, -s * .004, -.03), (.052, s * .076, Z - .066), (.088, s * .036, Z - .100)], .0050, 'strap', 5, .3)
    cord([(.052, -.112, Z - .022), (.110, -.094, Z - .060), (.150, -.040, Z - .072)], .0034, 'rubber', 5, .3); solid(ell((.153, -.030, Z - .072), (.010, .014, .009)), 'rubber', 40, (.13, -.055, Z - .09), (.17, -.01, Z - .055), .0045, line=.3)                                    # microphone
    # night vision, turned up: a mount, a bridge and four tubes that look at the sky
    m0 = on(sh, (.4, 0, Z + .085), (-1, 0, 0))[0]; solid(U(bx(tuple(m0 + A(.002, 0, .004)), (.010, .022, .026), .005, (0, -.35, 0)), bx(tuple(m0 + A(.022, 0, .030)), (.020, .010, .010), .004, (0, -.7, 0)), k=.004), 'gun', 190, m0 - .06, m0 + .08, .0042)
    ax = unit(A(.55, 0, .84)); b0 = m0 + A(.034, 0, .046); solid(bx(tuple(b0), (.014, .062, .011), .005, (0, -.6, 0)), 'poly', 130, b0 - .09, b0 + .09, .005)
    for y, sp in ((-.055, -.32), (-.020, 0), (.020, 0), (.055, .32)):
        d = unit(ax + A(0, sp * .8, 0)); p0 = b0 + A(0, y, 0) - d * .022; p1 = p0 + d * .066; solid(U(rc(p0, p1 - d * .004, .0165, .0175), rc(p1 - d * .010, p1, .0205, .0205), k=.002), 'poly', 150, np.minimum(p0, p1) - .03, np.maximum(p0, p1) + .03, .0042, line=.7)
        cap = p1 + d * .0185; solid(And(ell(tuple(cap), (.0165, .0165, .0165)), pl(d, float(d @ cap) + .004), k=.001), 'green', 40, cap - .025, cap + .025, .0040, line=0, hook=glow('7dffa6', 2.75))
    b_ = on(sh, (-.4, 0, Z + .035), (1, 0, 0))[0]; solid(bx(tuple(b_ + A(-.008, 0, 0)), (.016, .034, .022), .006, (0, .2, 0)), 'poly', 110, b_ - .06, b_ + .06, .005); t = on(sh, (-.035, 0, Z + .4), (0, 0, -1))[0]; solid(U(cy(tuple(t + A(0, 0, .006)), .017, .008, .004), k=0), 'red', 70, t - .03, t + .04, .0042, line=.5, team=True)      # battery, and a lamp of his team on top
    return close('AgHead')
def camo_helm(C, M, P, N): c, m = camo(C * rgb('5a5f49') / rgb('4b5148'), M, P, N); return mix(c, C, .35), m

# ---- body
def torso(): return U(ell((-.004, 0, .285), (.128, .176, .165)), rc((-.002, -.02, -.02), (-.002, .02, -.02), .108, .108), rc((0, -.03, .10), (0, .03, .10), .112, .112), Mir(ell((-.010, .165, .365), (.076, .070, .072))), Mir(rc((-.022, .04, .430), (-.012, .160, .400), .052, .056)), rc((-.012, 0, .40), (.004, 0, .50), .070, .064), k=.045)
def box_on(f, c, h, d=(1, 0, 0), sink=.4, roll=0, bev=.008):
    """A pouch: a box that sits on the surface of f where one looks along -d at c."""
    d = unit(A(*d)); c = A(*c); p, n = on(f, c + d * .35, -d, .7); yaw_ = math.atan2(d[1], d[0]); return p + d * h[0] * (1 - sink), (tuple(p + d * h[0] * (1 - sink)), h, bev, (0, roll, yaw_))
def chest():
    b = torso(); cl = creases(b, .0065, 9, 3); solid(And(cl, lambda P: P[:, 2] - .47, k=.004), 'uni', 1000, (-.22, -.30, -.15), (.2, .30, .50), .0072, hook=camo, hide=[lambda P: And(Grow(b, .012), lambda Q: .13 - Q[:, 2], lambda Q: np.abs(Q[:, 1]) - .10)(P)])
    # plate carrier: front and back plates, sides, shoulder straps
    y = lambda P: np.abs(P[:, 1]); plate = And(Grow(b, .024), lambda P: y(P) - .128 - .12 * np.minimum(0, .32 - P[:, 2]) * 1.0, lambda P: P[:, 2] - .400 + .9 * np.maximum(0, .05 - y(P)) , lambda P: .055 - P[:, 2], lambda P: .012 - np.abs(P[:, 0]), k=.012); solid(plate, 'gear', 900, (-.20, -.17, .03), (.20, .17, .43), .0062, hide=[Grow(b, .002)])
    solid(And(Grow(b, .018), lambda P: np.abs(P[:, 2] - .135) - .058, k=.008), 'gear', 420, (-.20, -.25, .05), (.20, .25, .22), .0066, hide=[Grow(b, .002), plate]); solid(And(Grow(b, .022), lambda P: np.abs(y(P) - .098 - .10 * (P[:, 2] - .38)) - .026, lambda P: .37 - P[:, 2], k=.006), 'gear', 420, (-.2, -.2, .34), (.2, .2, .55), .006, hide=[Grow(b, .002)])
    # three magazines across the belly, one of them half drawn
    for i, yy in enumerate((-.074, 0, .074)):
        p, a = box_on(plate, (0, yy, .150), (.019, .033, .052), sink=.15); solid(bx(*a), 'gear', 170, p - .09, p + .09, .0052); solid(bx(tuple(p + A(.002, 0, .064 + .008 * (i == 0))), (.012, .025, .030), .004), 'gun', 70, p - .06, p + .13, .005, line=.6); solid(bx(tuple(p + A(.004, 0, .038)), (.018, .034, .010), .004), 'strap', 90, p - .09, p + .09, .005, line=.4); rivet(p + A(.022, 0, .038), (1, 0, 0), .006, 'gun')
    # a row of brass grenades above them, on a strap that runs over the chest
    ps = [on(plate, (.4, yy, .272 + .30 * yy), (-1, 0, 0))[0] for yy in (-.098, -.060, -.022, .016, .054, .092)]
    solid(And(Grow(plate, .008), lambda P: np.abs(P[:, 2] - .262 - .30 * P[:, 1]) - .016, lambda P: .02 - P[:, 0], k=.003), 'strap', 260, (0, -.17, .19), (.22, .17, .34), .0052, line=.5)
    for i, q in enumerate(ps):
        up = unit(A(0, -.30, 1)); a = q + A(.016, 0, -.006) - up * .030; m = q + A(.016, 0, -.006) + up * .012; solid(rc(a, m, .0175, .0175), 'poly', 80, a - .03, m + .04, .0046, line=.6); solid(U(rc(m, m + up * .010, .0165, .0165), ell(tuple(m + up * .022), (.0150, .0150, .0175)), k=.003), 'gold', 90, m - .03, m + .06, .0042, line=.5)
    # radio on his left shoulder blade side, its aerial, a hose, a patch in the colour of the team
    p, a = box_on(plate, (0, .100, .345), (.018, .024, .040), sink=.2); solid(bx(*a), 'poly', 130, p - .07, p + .07, .005); cord([p + A(0, .010, .035), p + A(-.02, .030, .12), p + A(-.06, .050, .23)], .0042, 'rubber', 5, .4); cord([p + A(.012, -.012, .030), p + A(.030, -.05, .05), p + A(.0, -.075, .085)], .0052, 'rubber', 5, .3)
    p, a = box_on(plate, (0, -.085, .355), (.007, .032, .022), sink=.1); solid(bx(*a), 'cloth', 70, p - .05, p + .05, .0046, team=True, line=.5)
    # the pack on his back, with a rolled cloth in the colour of the team under it
    pk = U(bx((-.182, 0, .235), (.050, .105, .125), .024), bx((-.236, 0, .200), (.022, .074, .070), .016), k=.010); solid(creases(pk, .004, 10, 9), 'gear', 560, (-.29, -.15, .08), (-.10, .15, .40), .0068)
    for yy in (-.062, .062): solid(And(Grow(pk, .005), lambda P: np.abs(P[:, 1] - yy) - .010, k=.002), 'strap', 130, (-.30, -.15, .08), (-.10, .15, .40), .0055, line=.4)
    roll = rc((-.190, -.135, .078), (-.190, .135, .078), .040, .040); solid(creases(roll, .004, 16, 5, (1, .3, 1)), 'cloth', 260, (-.26, -.20, .02), (-.13, .20, .14), .006, team=True); [solid(And(Grow(roll, .004), lambda P: np.abs(P[:, 1] - yy) - .009, k=.002), 'strap', 80, (-.26, -.20, .02), (-.13, .20, .14), .0055, line=.4) for yy in (-.075, .075)]
    # the scarf: heavy rolls round the neck, up over the mouth
    rolls = [tor((.004, 0, .438), .098, .043, (0, .10, .0), (1, 1.12, 1)), tor((.012, 0, .482), .082, .040, (.10, .18, .2), (1.05, 1.08, 1)), tor((.022, 0, .520), .073, .034, (-.10, .16, 0), (1.12, 1.0, 1.1)), ell((.085, 0, .410), (.058, .092, .058)), ell((.076, .01, .372), (.045, .055, .050))]; s_ = U(*rolls, k=.020); wr = lambda P: s_(P) - .0055 * np.sin((P[:, 2] * 1.0 + .35 * P[:, 1] + .06 * vn(P, 9, 6)) * 150) - .004 * (fbm(P, 14, 2) - .5)
    solid(wr, 'cloth', 1300, (-.17, -.19, .30), (.20, .19, .60), .0062, team=True, hook=lambda C, M, P, N: (C * (.72 + .36 * ss(-1, 1, np.sin((P[:, 2] + .35 * P[:, 1] + .06 * vn(P, 9, 6)) * 150)))[:, None], M))
    return close('AgChest', extra=None)
def pelvis():
    b = U(rc((0, -.045, .02), (0, .045, .02), .100, .100), Mir(rc((-.004, .080, -.02), (-.004, .092, -.10), .092, .080)), k=.04); solid(And(creases(b, .007, 9, 8), lambda P: P[:, 2] - .10, k=.004), 'uni', 520, (-.16, -.21, -.21), (.16, .21, .12), .0072, hook=camo)
    be = And(Grow(b, .014), lambda P: np.abs(P[:, 2] - .040) - .026, k=.005); solid(be, 'strap', 330, (-.16, -.2, .0), (.16, .2, .08), .006); q = on(be, (.4, 0, .040), (-1, 0, 0))[0]; solid(U(bx(tuple(q), (.008, .026, .020), .004), k=0), 'gun', 70, q - .04, q + .04, .0046)
    for d, h, kd in (((.45, -.9, 0), (.024, .034, .044), 'gear'), ((-.35, -.95, 0), (.026, .040, .050), 'gear'), ((.30, .95, 0), (.024, .036, .046), 'gear'), ((-.55, .85, 0), (.028, .044, .044), 'gear'), ((-1, -.1, 0), (.028, .060, .040), 'gear')):
        p, a = box_on(be, (0, 0, .022), h, d, sink=.15); solid(bx(*a), kd, 150, p - .1, p + .1, .0058); u = unit(A(*d)); solid(bx(tuple(p + A(0, 0, h[2] * .55)), (h[0] * 1.12, h[1] * 1.05, h[2] * .42), .006, a[3]), 'strap' if d[1] < -.92 else 'gear', 90, p - .1, p + .1, .0058, line=.5); rivet(p + u * h[0] * 1.10 + A(0, 0, h[2] * .30), u, .0055, 'gun')
    # first aid: a white cross on a red pouch would belong to doctors, so his has a green lamp
    return close('AgPelvis')
def arm():
    f = U(ell((0, 0, -.012), (.070, .066, .076)), rc((0, 0, -.03), (0, 0, -.250), .062, .052), k=.02); solid(And(creases(f, .0085, 9, 12), lambda P: -.262 - P[:, 2], k=.004), 'uni', 520, (-.10, -.10, -.29), (.10, .10, .08), .0068, hook=camo)
    pad = And(ell((.004, -.016, .006), (.094, .086, .100), cut=.03, seed=4), Neg(Grow(ell((.004, -.016, .006), (.094, .086, .100)), -.013)), lambda P: -.052 - P[:, 2] - .25 * P[:, 1], lambda P: P[:, 1] - .035, k=.004); solid(pad, 'cloth', 330, (-.11, -.12, -.09), (.12, .06, .12), .0058, team=True); solid(And(Grow(ell((.004, -.016, .006), (.094, .086, .100)), .004), Neg(Grow(ell((.004, -.016, .006), (.094, .086, .100)), -.012)), lambda P: np.abs(-.052 - P[:, 2] - .25 * P[:, 1] + .004) - .007, lambda P: P[:, 1] - .035, k=.002), 'poly', 170, (-.12, -.13, -.10), (.13, .06, .02), .0052, line=.6)
    band_ = And(Grow(f, .009), lambda P: np.abs(P[:, 2] + .150) - .024, k=.004); solid(band_, 'cloth', 190, (-.1, -.1, -.19), (.1, .1, -.11), .0058, team=True, line=.6); return close('AgArm')
def fore():
    f = U(ell((0, 0, 0), (.050, .048, .050)), rc((0, 0, -.02), (0, 0, -.130), .054, .046), k=.015); solid(And(creases(f, .008, 11, 15), lambda P: -.140 - P[:, 2], k=.004), 'uni', 330, (-.09, -.09, -.16), (.09, .09, .07), .0062, hook=camo)
    g = rc((0, 0, -.120), (0, 0, -.250), .042, .034); solid(And(g, lambda P: -.252 - P[:, 2], k=.004), 'glove', 170, (-.07, -.07, -.27), (.07, .07, -.06), .0055); solid(And(Grow(g, .008), lambda P: np.abs(P[:, 2] + .205) - .015, k=.003), 'strap', 110, (-.07, -.07, -.24), (.07, .07, -.17), .005, line=.5)
    el = And(ell((-.018, 0, -.006), (.050, .046, .064), cut=.10, seed=6), lambda P: P[:, 0] + .008, k=.004); solid(el, 'poly', 170, (-.09, -.07, -.09), (.03, .07, .08), .0052); w = A(.0, -.040, -.168); solid(bx(tuple(w), (.020, .010, .022), .005), 'poly', 80, w - .04, w + .04, .0045); solid(bx(tuple(w + A(0, -.0105, 0)), (.014, .001, .016), .0005), 'green', 14, w - .03, w + .03, .0042, line=0, hook=glow('8affc0', 2.55)); return close('AgFore')
def hand():
    """A fist round something as thick as a grip that stands along Z in front of the palm; the thumb is on top."""
    palm = U(rc((-.018, 0, 0), (.020, -.004, .004), .034, .036), bx((.048, -.010, .004), (.036, .017, .040), .014), k=.016); f = [palm]
    for i in range(4):
        z = .036 - i * .0235; r = .0128 - .0010 * (i == 3); q = [(.080, -.014, z), (.106, .010, z), (.098, .046, z), (.070, .056, z)] if i else [(.080, -.012, z), (.112, .012, z + .004), (.120, .040, z + .004), (.104, .054, z + .002)]; f.append(U(rc(q[0], q[1], r * 1.05, r), rc(q[1], q[2], r, r * .95), rc(q[2], q[3], r * .95, r * .8), k=.004))
    f.append(U(rc((.014, .010, .030), (.044, .038, .046), .018, .015), rc((.044, .038, .046), (.078, .050, .044), .015, .011), k=.004)); g = U(*f, k=.007); solid(g, 'glove', 780, (-.07, -.06, -.07), (.15, .09, .09), .0040); kn = And(U(*[ell((.086, -.022, .036 - i * .0235), (.020, .010, .0125)) for i in range(4)], bx((.058, -.026, .001), (.030, .006, .034), .005), k=.005), k=0); solid(kn, 'poly', 210, (0, -.06, -.06), (.13, .01, .07), .0042, line=.6); return close('AgHand')
def thigh_f(): return U(ell((0, 0, -.03), (.092, .086, .10)), rc((0, 0, -.06), (.004, 0, -.350), .084, .062), k=.03)
def cargo(f, d, z):
    p, a = box_on(f, (0, 0, z), (.016, .046, .056), d, sink=.2); solid(creases(bx(*a), .003, 14, 4), 'uni', 170, p - .1, p + .1, .006, hook=camo); solid(bx(tuple(p + A(0, 0, .040)), (.021, .049, .016), .005, a[3]), 'uni', 90, p - .1, p + .1, .006, hook=camo, line=.6)
def thigh(side):
    f = thigh_f(); solid(And(creases(f, .009, 8, 21), lambda P: -.372 - P[:, 2], lambda P: P[:, 2] - .05, k=.004), 'uni', 640, (-.12, -.12, -.40), (.12, .12, .08), .0072, hook=camo)
    for z in (-.120, -.205): solid(And(Grow(f, .010), lambda P, z=z: np.abs(P[:, 2] - z) - .011, k=.003), 'strap', 150, (-.12, -.12, -.24), (.12, .12, -.08), .006, line=.4)
    if side == 0:                                                              # towards the camera: a pistol in its holster
        p, a = box_on(f, (.0, 0, -.165), (.020, .036, .074), (.12, -1, 0), sink=.1); solid(bx(*a), 'poly', 170, p - .11, p + .11, .0055); q = p + A(.0, -.004, .082); solid(U(bx(tuple(q + A(-.004, 0, .008)), (.052, .014, .020), .004, (0, .12, 0)), bx(tuple(q + A(-.036, 0, .034)), (.017, .014, .030), .005, (0, -.25, 0)), k=.002), 'gun', 170, q - .1, q + .1, .0046)
    else:                                                                      # the other side: the sheath of his knife
        p, a = box_on(f, (.0, 0, -.160), (.012, .024, .078), (.05, -1, 0), sink=.1); solid(bx(*a), 'poly', 130, p - .11, p + .11, .0055); q = p + A(0, -.002, .100); solid(U(rc(q - A(0, 0, .02), q + A(0, 0, .046), .013, .015), bx(tuple(q - A(0, 0, .018)), (.026, .008, .006), .003), k=.003), 'rubber', 120, q - .06, q + .08, .0046)
    return close('AgThigh' + 'NF'[side])
def thighn(): return thigh(0)
def thighf(): return thigh(1)
def shin():
    f = U(ell((0, 0, 0), (.066, .062, .066)), rc((0, 0, -.03), (-.010, 0, -.200), .064, .058), k=.02); solid(And(creases(f, .010, 9, 31), lambda P: -.232 - P[:, 2], k=.006), 'uni', 430, (-.11, -.10, -.26), (.10, .10, .08), .007, hook=camo)
    bo = U(rc((-.004, 0, -.200), (0, 0, -.385), .052, .043), ell((-.012, 0, -.250), (.054, .050, .07)), k=.02); solid(And(bo, lambda P: P[:, 2] + .205, lambda P: -.398 - P[:, 2], k=.005), 'boot', 330, (-.09, -.08, -.42), (.09, .08, -.18), .0062); solid(And(Grow(bo, .005), lambda P: np.abs(P[:, 2] + .213) - .010, k=.003), 'strap', 110, (-.09, -.08, -.24), (.09, .08, -.18), .0055, line=.4)
    for i in range(4): z = -.250 - i * .034; q = [on(bo, (.2, y_, z + dz), (-1, 0, 0))[0] + A(.003, 0, 0) for y_, dz in ((-.024, .010), (.024, -.010))]; cord(q, .0036, 'rubber', 4, 0)
    kn = U(ell((.028, 0, .006), (.056, .062, .082), cut=.12, seed=9, k=.004)); kp = And(kn, Neg(Grow(kn, -.016)), lambda P: .018 - P[:, 0], k=.004); solid(kp, 'poly', 330, (-.01, -.09, -.10), (.11, .09, .12), .0054); solid(And(Grow(kn, .009), ell((.070, 0, .004), (.040, .032, .046), cut=.1, seed=3), k=.003), 'tan', 170, (.03, -.05, -.06), (.13, .05, .07), .005, line=.7)
    for z in (.045, -.045): solid(And(Grow(f, .008), lambda P, z=z: np.abs(P[:, 2] - z) - .008, lambda P: P[:, 0] - .03, k=.002), 'strap', 80, (-.10, -.09, -.07), (.05, .09, .07), .0055, line=.3)
    return close('AgShin')
def foot():                                                                     # ankle at the origin, the ground .10 below it
    b = U(rc((-.004, 0, .035), (-.006, 0, -.035), .043, .042), rc((-.030, 0, -.055), (.070, 0, -.062), .036, .038), rc((.070, 0, -.062), (.120, 0, -.066), .038, .030), k=.026); up = And(b, lambda P: -.082 - P[:, 2], k=.005); solid(up, 'boot', 430, (-.09, -.07, -.11), (.17, .07, .09), .0056)
    so = And(Grow(b, .007), lambda P: P[:, 2] + .072, lambda P: -.100 - P[:, 2], lambda P: -.006 - np.maximum(P[:, 2] + .092, -(np.abs(((P[:, 0] + 1) % .030) - .015) - .0045)) , k=.002); solid(And(Grow(b, .007), lambda P: P[:, 2] + .070, lambda P: -.100 - P[:, 2], k=.003), 'rubber', 260, (-.09, -.07, -.11), (.17, .07, -.05), .0055); toe = And(Grow(b, .004), lambda P: .100 - P[:, 0], lambda P: -.074 - P[:, 2], k=.003); solid(toe, 'strap', 110, (.08, -.06, -.09), (.17, .06, -.02), .0052, line=.4)
    for i in range(3): x = .030 + i * .020; q = [on(b, (x + dx, y_, .2), (0, 0, -1))[0] + A(0, 0, .002) for y_, dx in ((-.022, .006), (.022, -.006))]; cord(q, .0036, 'rubber', 4, 0)
    return close('AgFoot')
def scarf():
    """The loose end of his scarf, on a chain of bones."""
    L = .62
    def pos(u, v): x = (u - .5) * 2; w = .055 + .075 * v ** .8; e = 1 - .13 * np.abs(x) ** 1.5 - .05 * np.sin(u * 23) ** 2 * (v > .9); return np.stack([.020 * np.sin(x * 4.2 + v * 3) * (.4 + v) + .012 * np.sin(v * 9), x * w, -v * L * e + .02], 1)
    p = sheet(pos, 13, 12, 'cloth', .010, team=True); uv = p.uv
    def hook(C, M, P, N): t = np.minimum(np.abs(uv[:, 1] - .86), np.abs(uv[:, 1] - .93)); k = ss(.022, .012, t); C = C * (.62 + .50 * ss(-.03, .03, P[:, 0]))[:, None] * (1 - .35 * ss(.10, 0, uv[:, 1]))[:, None]; return mix(C, C * .25, k[:, None]), M
    p.hook = hook; g = np.random.default_rng(4)
    for i in range(9): u = (i + .5) / 9; q = pos(np.array([u]), np.array([1.]))[0]; cord([q + A(0, 0, .006), q + A(g.normal(0, .006), g.normal(0, .005), -.022), q + A(g.normal(0, .010), g.normal(0, .008), -.045 - .02 * g.random())], .0042, 'cloth', 4, .3, n=3, team=True)
    return close('AgScarf')

# ---- what he carries. Points along +X; the origin is the middle of the pistol grip
GLOW = [None, '4aa8ff', 'b45cff', 'ffc83c']; BODYM = ['tan', 'poly', 'poly', 'gun']; TRIM = [None, '2f6fd0', '8b45d6', 'd99a2b']
def rifle(k):
    """Four versions: tan; then black with blue, violet and gold. Dearer ones have a longer barrel, a bigger sight and lamps of the crate's colour."""
    bm = BODYM[k]; tr = (lambda C, M, P, N: (np.ones((len(P), 1), F) * rgb(TRIM[k]) * (.55 + .7 * C.max(1) / .6)[:, None], np.stack([np.full(len(P), .3, F), np.full(len(P), .85 if k == 3 else .2, F)], 1))) if k else None; lamp = glow(GLOW[k], 3.1) if k else None; L = .040 * k
    S = lambda f, m, t, lo, hi, h=.0046, **q: solid(f, m, t, lo, hi, h, **q)
    S(U(bx((-.010, 0, .082), (.150, .021, .030), .006), bx((.020, 0, .052), (.070, .019, .016), .005), bx((-.13, 0, .070), (.040, .016, .016), .006), k=.004), 'gun', 460, (-.20, -.05, .0), (.18, .05, .15))                                  # receiver
    S(U(bx((-.012, 0, -.004), (.020, .017, .054), .009, (0, .28, 0)), bx((-.004, 0, .040), (.026, .016, .014), .006), k=.008), 'poly', 210, (-.08, -.04, -.08), (.06, .04, .07)); S(Cut(bx((.046, 0, .022), (.030, .006, .022), .006), bx((.044, 0, .026), (.022, .02, .015), .006)), 'gun', 90, (0, -.02, -.01), (.09, .02, .06), .0042, line=.4)          # grip, trigger guard
    mg = lambda P: bx((0, 0, 0), (.023, .014, .078), .004)(np.stack([P[:, 0] - .098 - 1.8 * (P[:, 2] + .03) ** 2 - .10 * (.05 - P[:, 2]), P[:, 1], P[:, 2] + .022], 1)); S(mg, 'poly' if k else 'gun', 200, (.04, -.04, -.12), (.20, .04, .07)); [S(And(Grow(mg, .003), lambda P, z=z: np.abs(P[:, 2] - z) - .005), 'gun', 50, (.04, -.04, -.12), (.20, .04, .07), .0042, line=.3, hook=tr) for z in (-.045, -.070)]      # curved magazine
    S(U(bx((-.270, 0, .074), (.070, .015, .024), .008), bx((-.318, 0, .046), (.022, .018, .062), .010, (0, .06, 0)), rc((-.21, 0, .080), (-.15, 0, .080), .016, .016), k=.008), bm, 330, (-.36, -.05, -.04), (-.12, .05, .13)); S(bx((-.342, 0, .044), (.007, .019, .062), .004, (0, .06, 0)), 'rubber', 80, (-.37, -.04, -.04), (-.32, .04, .13), line=.6)                                # stock
    hg = bx((.262 + L * .3, 0, .086), (.128 + L * .3, .025, .027), .008); hg = Cut(hg, *[bx((.185 + i * .052, s * .030, .086), (.017, .009, .009), .004) for i in range(4) for s in (-1, 1)], k=.002); S(hg, bm, 520, (.12, -.05, .04), (.44 + L, .05, .13), .0044)                                    # handguard
    S(U(*[bx((x, 0, .120), (.0085, .012, .006), .002) for x in np.arange(-.13, .38 + L * .5, .030)], bx((.12 + L * .2, 0, .114), (.258 + L * .3, .010, .004), .001)), 'gun', 420, (-.17, -.03, .10), (.45 + L, .03, .14), .0040, line=.4)                          # rail
    X = .50 + L; S(U(rc((.38, 0, .086), (X, 0, .086), .0105, .0105), k=0), 'gun', 90, (.34, -.03, .06), (X + .03, .03, .12), line=.6); mu = cy((X + .040, 0, .086), .022, .055, .006, (0, math.pi / 2, 0)); S(Cut(mu, *[cy((X + .025 + i * .026, 0, .086), .007, .05, .001, (math.pi / 2, 0, 0)) for i in range(3)], cy((X + .10, 0, .086), .010, .03, .001, (0, math.pi / 2, 0)), k=.001), 'gun', 330, (X - .03, -.04, .05), (X + .11, .04, .125), .0040)                  # barrel, muzzle brake
    # the grenade launcher: a fat tube with a ribbed sleeve and a trigger of its own
    gl = U(cy((.300, 0, .026), .0335, .115, .006, (0, math.pi / 2, 0)), cy((.198, 0, .026), .037, .022, .005, (0, math.pi / 2, 0)), cy((.408, 0, .026), .038, .012, .005, (0, math.pi / 2, 0)), bx((.250, 0, .058), (.070, .012, .014), .004), k=.003); S(Cut(gl, cy((.44, 0, .026), .0265, .06, .001, (0, math.pi / 2, 0)), k=.001), 'gun', 520, (.16, -.05, -.03), (.44, .05, .09), .0044)
    S(U(*[tor((.262 + i * .022, 0, .026), .0335, .0062, (0, math.pi / 2, 0)) for i in range(5)]), 'poly', 420, (.23, -.05, -.03), (.38, .05, .08), .0042, line=.3, hook=tr); S(ell((.392, 0, .026), (.020, .0255, .0255)), 'gold', 70, (.36, -.04, -.01), (.42, .04, .06), .0044, line=0); S(Cut(bx((.176, 0, -.012), (.022, .005, .020), .005), bx((.176, 0, -.008), (.015, .02, .013), .005)), 'gun', 70, (.14, -.02, -.04), (.21, .02, .02), .0042, line=.4)
    # sight
    if k < 2: S(Cut(bx((.010, 0, .160), (.036, .022, .026), .008), bx((.010, 0, .163), (.06, .016, .018), .006), k=.001), 'gun', 230, (-.05, -.04, .12), (.07, .04, .20), .0040); S(bx((.010, 0, .163), (.002, .016, .018), .0008), 'lens', 24, (-.01, -.03, .13), (.03, .03, .20), .0040, line=0, hook=glow('ff7a3a' if k == 0 else GLOW[k], 2.6))
    else: S(U(cy((.000, 0, .163), .020, .075, .005, (0, math.pi / 2, 0)), cy((.078, 0, .163), .029, .022, .006, (0, math.pi / 2, 0)), cy((-.076, 0, .163), .025, .018, .005, (0, math.pi / 2, 0)), cy((0, 0, .186), .011, .012, .003), bx((-.02, 0, .138), (.030, .014, .014), .003), k=.004), 'gun', 330, (-.11, -.04, .12), (.12, .04, .21), .0042); S(ell((.098, 0, .163), (.006, .024, .024)), 'lens', 40, (.08, -.03, .13), (.12, .03, .20), .0044, line=0, hook=lamp)
    S(cy((.300 + L * .4, -.034, .092), .012, .034, .004, (0, math.pi / 2, 0)), 'gun', 90, (.25, -.06, .06), (.37, -.01, .12), .0042, line=.5); S(ell((.336 + L * .4, -.034, .092), (.004, .0095, .0095)), 'lens', 24, (.32, -.05, .07), (.37, -.02, .11), .0038, line=0, hook=glow('fff3cf', 2.7) if not k else lamp)                             # torch
    if k:
        for s in (-1, 1): S(bx((-.01, s * .0215, .092), (.090, .0022, .0045), .001), 'lens', 30, (-.12, s * .0215 - .01, .07), (.10, s * .0215 + .01, .11), .0038, line=0, hook=lamp); S(bx((-.270, s * .0155, .074), (.045, .0016, .009), .001), 'gun', 30, (-.33, s * .0155 - .01, .05), (-.21, s * .0155 + .01, .10), .0038, line=0, hook=tr)
    if k == 3: S(U(*[bx((.262 + L * .3, s * .026, .086 + z * .022), (.128 + L * .3, .0018, .0025), .001) for s in (-1, 1) for z in (-1, 1)]), 'gold', 130, (.10, -.04, .05), (.45 + L, .04, .12), .0040, line=0); S(tor((X + .000, 0, .086), .022, .005, (0, math.pi / 2, 0)), 'gold', 90, (X - .02, -.04, .05), (X + .02, .04, .12), .0040, line=.3)
    if HI: [rivet((x, s * .0208, z), (0, s, 0), .0050, 'steel') for s in (-1, 1) for x, z in ((-.09, .07), (.06, .098), (.10, .066))]; cord([(-.30, -.016, .02), (-.16, -.05, -.06), (.02, -.05, -.10)], .006, 'strap', 6)
    return close('AgRifle' + (str(k) if k else ''), (k * 1.3, 0, -1.6))
def knife():
    """Held like a rod along Z in the fist, the blade points up."""
    solid(U(rc((0, 0, -.052), (0, 0, .042), .0135, .0145), ell((0, 0, -.060), (.017, .015, .010)), k=.004), 'rubber', 170, (-.03, -.03, -.08), (.03, .03, .06), .0040); solid(bx((0, 0, .050), (.030, .010, .006), .003), 'gun', 60, (-.04, -.02, .03), (.04, .02, .07), .0040)
    n = 11; V, N, T = [], [], []; t = np.linspace(0, 1, n)
    for i in range(n):
        z = .054 + .225 * t[i]; e = .021 * (1 - max(0, (t[i] - .55) / .45) ** 2.0) + .001; b = -.017 * (1 - max(0, (t[i] - .70) / .30) ** 1.3) + (.004 if i % 2 and t[i] < .5 else 0); th = .0052 * (1 - .8 * t[i])
        for x, y in ((e, 0), (.002, -th), (b, 0), (.002, th)): V.append((x, y, z))
    T = [q for i in range(n - 1) for j in range(4) for q in ((i * 4 + j, i * 4 + (j + 1) % 4, (i + 1) * 4 + j), (i * 4 + (j + 1) % 4, (i + 1) * 4 + (j + 1) % 4, (i + 1) * 4 + j))]; P = np.array(V, F)[np.array(T)].reshape(-1, 3); T = np.arange(len(P)).reshape(-1, 3); fn = unit(np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]])); fn = np.where((fn[:, 1] * P[T].mean(1)[:, 1] < 0)[:, None], -fn, fn)
    add(Piece(P, T, np.repeat(fn, 3, 0), 'edge', None, .8), hook=lambda C, M, P, N: (mix(rgb('6d767d'), rgb('ffffff'), ss(.004, .018, P[:, 0])[:, None]), M)); return close('AgKnife', (0, 0, -3))
def grenade():
    solid(U(cy((-.030, 0, 0), .042, .045, .008, (0, math.pi / 2, 0)), k=0), 'gun', 170, (-.10, -.07, -.07), (.06, .07, .07), .006); solid(U(cy((.020, 0, 0), .045, .010, .004, (0, math.pi / 2, 0)), ell((.034, 0, 0), (.066, .040, .040)), k=.004), 'gold', 190, (-.01, -.07, -.07), (.12, .07, .07), .006); solid(tor((-.045, 0, 0), .042, .006, (0, math.pi / 2, 0)), 'red', 110, (-.07, -.07, -.07), (-.02, .07, .07), .0055, line=.4); return close('AgGrenade', (1, 0, -3))
def case(): solid(U(cy((0, 0, 0), .012, .032, .003, (0, math.pi / 2, 0)), cy((-.032, 0, 0), .014, .003, .001, (0, math.pi / 2, 0))), 'gold', 60, (-.05, -.02, -.02), (.05, .02, .02), .0040); return close('AgCase', (1.6, 0, -3))
def needle():
    """The injector: held like the knife, the needle points down."""
    solid(U(cy((0, 0, .010), .019, .062, .006), cy((0, 0, .078), .013, .010, .004), k=.002), 'white', 190, (-.03, -.03, -.07), (.03, .03, .10), .0044); solid(And(cy((0, 0, .012), .0215, .030, .004)), 'green', 80, (-.03, -.03, -.03), (.03, .03, .05), .0044, line=0, hook=glow('7dffa6', 3.0)); solid(cy((0, 0, -.060), .012, .012, .004), 'poly', 60, (-.03, -.03, -.08), (.03, .03, -.04), .0042); cord([(0, 0, -.07), (0, 0, -.115)], .0024, 'edge', 5); return close('AgNeedle', (2.2, 0, -3))
PARTS = dict(AgHead=head, AgChest=chest, AgPelvis=pelvis, AgArm=arm, AgFore=fore, AgHand=hand, AgThighN=thighn, AgThighF=thighf, AgShin=shin, AgFoot=foot, AgScarf=scarf); TWICE = ('AgArm', 'AgFore', 'AgHand', 'AgShin', 'AgFoot'); THINGS = dict(AgKnife=knife, AgGrenade=grenade, AgCase=case, AgNeedle=needle, **{'AgRifle' + (str(k) if k else ''): (lambda k=k: rifle(k)) for k in range(4)})
if __name__ == '__main__':
    only = os.environ.get('ONLY'); made = {n: f() for n, f in PARTS.items() if not only or n in only.split(',')}
    if os.environ.get('SAVE'): [f() for n, f in THINGS.items() if only and n in only.split(',')]; bpy.ops.wm.save_as_mainfile(filepath=os.environ['SAVE'], compress=True); sys.exit()          # single parts, for the portrait
    for i, o in enumerate(made.values()): o.location = (i * .7, 0, 0)
    [f() for f in THINGS.values()]; print('AGENT TRIS', sum(len(o.data.polygons) * (2 if n in TWICE else 1) for n, o in made.items())); export()

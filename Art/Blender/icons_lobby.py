# Slabs and frames of the interface: dark slate held by riveted iron, the same iron that cannot be broken in the mines. Every picture is a relief (height map) lit in Cycles.
# blender -b --factory-startup -t 4 -P icons_lobby.py -- <name,name,...>      without names: all of them
# Drawn at three times the size on the screen, with 30 empty pixels around for the shadow (the score frame hangs from the upper edge, so it has none there).
import sys, os
sys.argv, NAMES = sys.argv[:-1] + ['focus_none'], sys.argv[-1]
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'icons_ui.py'), encoding='utf-8').read().rsplit('os.makedirs(UI', 1)[0]; exec(compile(src, 'icons_ui.py', 'exec'))
K = 2       # points of the relief for each pixel
SLATE, SLATE2, CHIP, IRON, BRASS, DUST = (L(c) for c in ('2C343A', '1B2125', '7B8582', '3A3F44', 'B98D45', '6B6251'))
BLUE, RED, SOOT, BONEC = (L(c) for c in ('17567C', '80161A', '121314', 'D9CDAE'))

def blur(a, r):
    for ax in (0, 1):
        for _ in range(3): c = np.cumsum(np.pad(a, [(r + 1, r) if i == ax else (0, 0) for i in (0, 1)], mode='edge'), ax); n = a.shape[ax]; a = (np.take(c, range(2 * r + 1, n + 2 * r + 1), ax) - np.take(c, range(0, n), ax)) / (2 * r + 1)
    return a
def rough_edge(x, y, d, amp=5, seed=0): return d + fbm(x, y, 34, 4, seed, .55) * amp + np.minimum(0, fbm(x, y, 90, 2, seed + 40) + .12) * amp * 2.2
def rock(x, y, seed):
    """Split slate: flat facets, each tilted its own way, thin cracks between some of them, fine grain."""
    s = 74; e, idn, cx, cy = cells(x + fbm(x, y, 40, 2, seed) * 9, y + fbm(x, y, 40, 2, seed + 3) * 9, s, seed); t = idn * 6.283 * 3; h = ((x - cx) * np.cos(t) + (y - cy) * np.sin(t)) * .050 + (idn - .5) * 1.6
    crack = ss(2.2, .2, e) * (fbm(x, y, 120, 2, seed + 9) > .02); return h - crack * 2.4 + fbm(x, y, 22, 4, seed + 5) * 1.0 + noise(x, y, 3.2, seed + 6) * .16, crack
def rivet(h, col, met, x, y, px, py, r, c=BRASS):
    d = np.hypot(x - px, y - py); b = np.sqrt(np.maximum(0, 1 - (d / r) ** 2)); ring = ss(r + 3.5, r, d) * (d >= r); h = np.where(d < r, h + b * r * .62, h - ring * 1.6); w = (d < r)[..., None]; return h, np.where(w, c * (.75 + .25 * noise(x, y, 6, 3))[..., None], mix(col, col * .35, ring[..., None])), np.where(d < r, .9, met)
def finish(name, W, H, h, inside, col, rough, metal, emit=None, key=4.4, shadow=.62, drop=9, fill=.75):
    path = os.path.join(UI, name + '.png'); render(path, W, H, h, inside * 1., col, rough, metal, emit, key=key, keycol='FFE2BC', fill=fill, samples=40, sun=(-.45, .78, .72), soft=.09, rim=1.5)
    im = bpy.data.images.load(path, check_existing=False); px = np.empty(W * H * 4, np.float32); im.pixels.foreach_get(px); px = px.reshape(H, W, 4)[::-1].astype(float); a = px[..., 3]; bpy.data.images.remove(im)
    s = np.zeros((H, W)); s[drop:] = a[:-drop]; s = np.clip(blur(s, 7), 0, 1) * shadow; out = a + s * (1 - a); save(path, px[..., :3] * (a / np.maximum(out, 1e-4))[..., None], out); print('done', name, flush=True)

def slab(name, W, H, pts, seed, face='slate', frame=0, cap=0, rivets=(), tear=None, ember=False, tint=None, deep=0, bevel=9, bright=1., calm=1.):
    """pts: outline. frame: width of an iron band around it. cap: iron strap at the left end. deep: how far the face lies below the band. tear: (x, strength) broken end on the right."""
    x, y = grid(W, H, K); d0 = shape([pts], x, y); d = rough_edge(x, y, d0, 2.2 if frame else 4.2, seed)
    if tear: tx, amp = tear; saw = fbm(x * .4, y, 26, 4, seed + 21, .62) * amp + np.abs(noise(x, y, 17, seed + 22)) * amp * .5; d = np.minimum(d, (tx - x) * .8 + saw)
    inside = d > 0; r, crack = rock(x, y, seed); r, crack = r * (.35 + .65 * calm), crack * calm; h = r + np.minimum(d, bevel) * 1.05; edge = ss(bevel + 5, 1, d)
    base = {'slate': mix(SLATE2, SLATE, ss(-.5, .6, fbm(x, y, 90, 3, seed + 2))[..., None]), 'soot': np.broadcast_to(SOOT * .42, x.shape + (3,)), 'iron': np.broadcast_to(IRON, x.shape + (3,))}[face] * bright
    if tint is not None: base = mix(base, tint * (.72 + .5 * ss(-.4, .5, fbm(x, y, 60, 3, seed + 12)))[..., None], .82)
    col = mix(base, CHIP, (edge * ss(-.15, .45, fbm(x, y, 20, 3, seed + 7)) * .75)[..., None]); col = mix(col, SOOT, (crack * .7)[..., None]); col = mix(col, DUST, (ss(.25, .6, fbm(x, y, 46, 4, seed + 30)) * (.05 if face == 'soot' else .13))[..., None]); rough = np.full(x.shape, .62); met = np.zeros(x.shape)
    if face == 'soot': h = h * .45
    band = np.zeros(x.shape)
    if frame:
        q = d0 + fbm(x, y, 60, 3, seed + 15) * 1.2; band = ss(frame + 1.2, frame - 1.2, q) * inside; h = np.where(q > frame, h * .5 - deep - ss(frame + 7, frame, q) * 2.5, h)
    if cap: band = np.maximum(band, ss(cap + 1.2, cap - 1.2, x + fbm(x, y, 50, 3, seed + 16) * 2) * inside); lip = np.exp(-((x - cap + 5) / 3.2) ** 2) * 2.0
    if frame or cap:
        w = frame or 99; q = np.minimum(d0, w - d0) if frame else np.minimum(d0, cap - x); ir = 5.5 + np.minimum(np.maximum(q, 0), 6) * .95 + fbm(x, y, 16, 4, seed + 17) * 1.1 - ss(.35, .7, fbm(x, y, 24, 3, seed + 18)) * 1.4
        h = mix(h, ir, band); c = mix(IRON, IRON * .45, ss(-.1, .5, fbm(x, y, 30, 4, seed + 19))[..., None]); c = mix(c, L('6A3A20'), (ss(.22, .6, fbm(x, y, 34, 4, seed + 20)) * .55)[..., None]); worn = ss(3.5, .5, np.abs(q - 1.8)); c = mix(c, L('8E979B'), (worn * .5 * ss(-.3, .3, fbm(x, y, 18, 3, seed + 23)))[..., None])
        col = mix(col, c, band[..., None]); met = np.maximum(met, band * .75); rough = mix(rough, .42, band)
    for p in rivets: h, col, met = rivet(h, col, met, x, y, *p)
    e = None
    if ember and tear: tx, amp = tear; e = ss(26, 2, d) * ss(tx - 70, tx - 8, x) * .85
    return x, y, d, h, inside, col, rough, met, e
def box(W, H, m=30, cut=10, notch=None):
    """Rectangle with clipped corners; notch: a piece broken out of the upper right corner."""
    a, b, c, d = m, m, W - m, H - m
    if notch: n, k = notch; return [(a + cut, b), (c - n, b), (c - n + 7, b + k * .42), (c - n * .52, b + k * .62), (c - n * .40, b + k), (c, b + k * 1.12), (c, d - cut), (c - cut, d), (a + cut, d), (a, d - cut), (a, b + cut)]
    return [(a + cut, b), (c - cut, b), (c, b + cut), (c, d - cut), (c - cut, d), (a + cut, d), (a, d - cut), (a, b + cut)]
def put(name, W, H, r, **k): x, y, d, h, inside, col, rough, met, e = r; finish(name, W, H, h, inside, col, rough, met, e, **k)

# ---------- buttons ----------
def btn(name, seed): put(name, 960, 198, slab(name, 960, 198, box(960, 198, cut=12), seed, cap=82, rivets=((56, 60, 8), (56, 138, 8)), tear=(912, 26), calm=.8))
def btn_ciemny(): btn('btn_ciemny', 3)
def btn_ciemny2(): btn('btn_ciemny2', 11)
def btn_maly(): put('btn_maly', 192, 192, slab('btn_maly', 192, 192, box(192, 192, cut=16), 5, frame=13, deep=1, bevel=6))
def poziom(): put('poziom', 342, 246, slab('poziom', 342, 246, box(342, 246, cut=16), 7, frame=12, deep=2, bevel=6))
def poziom_wybrany(): put('poziom_wybrany', 342, 246, slab('poziom_wybrany', 342, 246, box(342, 246, cut=16), 7, frame=12, deep=2, bevel=6, tint=L('6A4419')), key=4.8)
# ---------- surfaces ----------
def corners(W, H, m=30, r=9, i=13): return [(px, py, r) for px in (m + i, W - m - i) for py in (m + i, H - m - i)]
def panel(): put('panel', 768, 510, slab('panel', 768, 510, box(768, 510, cut=18), 21, frame=26, deep=5, bevel=8, rivets=corners(768, 510, r=8), bright=.62, calm=.45), key=4.2)
def pole(): put('pole', 510, 192, slab('pole', 510, 192, box(510, 192, cut=10), 23, face='soot', frame=11, deep=7, bevel=5, calm=.3))
def belka(): put('belka', 588, 144, slab('belka', 588, 144, box(588, 144, cut=14), 25, face='soot', cap=0, tear=(548, 14), calm=.3, bevel=6), shadow=.5)
def gracz(): put('gracz', 594, 204, slab('gracz', 594, 204, box(594, 204, cut=12), 27, cap=0, tear=(556, 20), bright=.8, calm=.5))
def druzyna(name, tint, seed): put(name, 690, 186, slab(name, 690, 186, box(690, 186, cut=12), seed, frame=11, deep=3, bevel=6, tint=tint, calm=.5), key=4.6)
def gracz_nasz(): druzyna('gracz_nasz', BLUE * .26, 31)
def gracz_wrog(): druzyna('gracz_wrog', RED * .26, 33)
# ---------- niches for faces ----------
def niche(name, S, band, r, bright=False, m=30, cut=16):
    x, y, d, h, inside, col, rough, met, e = slab(name, S, S, box(S, S, m, cut), 35 + S, face='soot', frame=band, deep=9, bevel=5, calm=.3, rivets=[(px, py, r) for px in (m + band * .5, S - m - band * .5) for py in (m + band * .5, S - m - band * .5)] if r else ())
    if bright: b = (np.minimum(d, band + 1) < band)[..., None]; col = np.where(b & (met < .85)[..., None], mix(BRASS, BONEC, .35) * (.8 + .3 * fbm(x, y, 20, 3, 4))[..., None], col)
    finish(name, S, S, h, inside, col, rough, met, None, key=5.4 if bright else 4.4)
def kafel(): niche('kafel', 276, 15, 0)
def kafel_wybrany(): niche('kafel_wybrany', 276, 18, 0, True)
def kafel_maly(): niche('kafel_maly', 210, 12, 0)
def open_frame(name, band, bright):
    """A frame with nothing in it, laid over a picture."""
    W, H = 384, 256; x, y, d, h, inside, col, rough, met, e = slab(name, W, H, box(W, H, cut=14), 51, face='soot', frame=band, bevel=5, rivets=corners(W, H, r=6, i=band * .5 + 1)); d0 = shape([box(W, H, cut=14)], x, y)
    if bright: col = np.where((met < .85)[..., None], mix(BRASS, BONEC, .30) * (.8 + .3 * fbm(x, y, 20, 3, 4))[..., None], col)
    finish(name, W, H, h, inside & (d0 < band), col, rough, met, None, key=5.4 if bright else 4.4, shadow=.4, drop=5)
def rama(): open_frame('rama', 14, False)
def rama_wybrana(): open_frame('rama_wybrana', 17, True)
def glowa(): niche('glowa', 108, 7, 0, m=14, cut=6)
# ---------- the score: a keystone and two enamelled wings, bolted to the upper edge of the screen ----------
def wynik_rama():
    W, H = 876, 210; x, y = grid(W, H, K); s = np.abs(x - W / 2); seed = 41
    wing = shape([[(30, -60), (W - 30, -60), (W - 30, 70), (W - 52, 112), (52, 112), (30, 70)]], x, y); key = shape([[(W / 2 - 168, -60), (W / 2 + 168, -60), (W / 2 + 150, 118), (W / 2 + 112, 156), (W / 2 - 112, 156), (W / 2 - 150, 118)]], x, y)
    n = fbm(x, y, 34, 4, seed, .55) * 2.4 + np.minimum(0, fbm(x, y, 80, 2, seed + 40) + .1) * 6; dw, dk = wing + n, key + n; r, crack = rock(x, y, seed); stone = key > 13; q = np.minimum(key, 13 - key); rust = ss(.2, .6, fbm(x, y, 34, 4, seed + 20))
    iron = mix(mix(IRON, IRON * .45, ss(-.1, .5, fbm(x, y, 30, 4, seed + 19))[..., None]), L('6A3A20'), (rust * .5)[..., None]); grain = fbm(x, y, 16, 4, seed + 17) * 1.1
    # wings: iron band, enamel below it, and a groove along the lower edge that the game fills with light
    qw = np.minimum(wing, 12 - wing); enamel = (wing > 12) & (dk < 0); side = np.where((x < W / 2)[..., None], BLUE, RED); crz = cells(x, y, 26, 6)[0]; h = np.where(enamel, 1.5 + fbm(x, y, 40, 3, 8) * 1.4 - ss(1.1, .1, crz) * .7 + ss(20, 12, wing) * -1.5, 6 + np.clip(qw, 0, 5) + grain); col = np.where(enamel[..., None], side * (.62 + .5 * ss(-.5, .5, fbm(x, y, 70, 3, 9)))[..., None], iron); col = mix(col, SOOT, (enamel * ss(1.2, .1, crz) * .5)[..., None]); chip = enamel & (fbm(x, y, 30, 4, 77) > .34); col = np.where(chip[..., None], IRON * .5, col); h = np.where(chip, h - 1.2, h)
    groove = enamel & (y > 80) & (y < 95) & (s > 176) & (s < 372); h = np.where(groove, -5, h); col = np.where(groove[..., None], SOOT * .6, col); met = np.where(enamel, .12, .75); rough = np.where(enamel, .30, .42); rough = np.where(groove, .8, rough)
    # keystone in front of them, with a thin brass line inlaid
    k = dk > 0; hk = np.where(stone, 14 + r * .7, 19 + np.clip(q, 0, 6) + grain); ck = np.where(stone[..., None], mix(SLATE2, SLATE, ss(-.5, .6, fbm(x, y, 70, 3, 2))[..., None]) * .75, iron); ck = np.where((stone & (crack > .4))[..., None], SOOT, ck); line = np.abs(key - 23) < 2.0; hk = np.where(line, hk + 1.6, hk); ck = np.where(line[..., None], BRASS, ck)
    h = np.where(k, hk, h - ss(-16, -1, dk) * 2.5); col = np.where(k[..., None], ck, col * (1 - .55 * ss(-18, 0, dk))[..., None]); met = np.where(k, np.where(stone & ~line, 0, .8), met); rough = np.where(k, np.where(stone & ~line, .6, .4), rough); inside = (dw > 0) | k
    for px in (W / 2 - 139, W / 2 + 139): h, col, met = rivet(h, col, met, x, y, px, 116, 7)
    finish('wynik_rama', W, H, h, inside, col, rough, met, None, key=4.8, fill=.85)
def focus():
    globals()['UI_NAMES'] = ('btn_ciemny', 'btn_ciemny2', 'btn_maly')
    for n in UI_NAMES:
        im = bpy.data.images.load(os.path.join(UI, n + '.png'), check_existing=False); W, H = im.size; px = np.empty(W * H * 4, np.float32); im.pixels.foreach_get(px); px = px.reshape(H, W, 4)[::-1]; a, body = px[..., 3], px[..., 3] > .93; yy, xx = np.mgrid[-7:8, -7:8]; line = np.zeros((H, W))
        for i, j in zip(xx.ravel(), yy.ravel()):
            r = math.hypot(i, j)
            if r <= 7: line = np.maximum(line, np.roll(np.roll(body, i, 1), j, 0) * min(1, 7.5 - r))
        t = (line * (1 - body))[..., None]; save(os.path.join(UI, n + '_fokus.png'), px[..., :3] * (1 - t) + srgb('F0C987') * t, np.maximum(line, a))
ALL = 'btn_ciemny,btn_ciemny2,btn_maly,poziom,poziom_wybrany,panel,pole,belka,gracz,gracz_nasz,gracz_wrog,kafel,kafel_wybrany,kafel_maly,glowa,rama,rama_wybrana,wynik_rama,focus'
for n in (NAMES if NAMES in ALL or ',' in NAMES else ALL).split(','): n and globals()[n]()

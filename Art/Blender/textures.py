# Sculpts the six seamless ground textures as height fields and paints them: cavity, edge wear, stains.
# blender -b --factory-startup -t 4 -P textures.py -- [name ...]     (uses only the numpy that ships with Blender)
# Writes <name>.png (colour) and <name>_n.png (normal in rg, height in b).
import numpy as np, math, os, sys, zlib, struct
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Wyrwa', 'Textures')
N = 1024; T = 8.0; PX = N / T                       # one tile covers 8 x 8 world units
Y, X = np.mgrid[0:N, 0:N].astype(np.float32); U = X / N; V = 1 - (Y + .5) / N      # V grows upwards, like in the game
def lin(h): return np.array([int(h[i:i+2], 16) / 255 for i in (0, 2, 4)], np.float32)
def save(name, rgb):
    a = (np.clip(rgb, 0, 1) * 255 + .5).astype(np.uint8); raw = b''.join(b'\0' + a[y].tobytes() for y in range(N))
    c = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
    open(os.path.join(OUT, name + '.png'), 'wb').write(b'\x89PNG\r\n\x1a\n' + c(b'IHDR', struct.pack('>IIBBBBB', N, N, 8, 2, 0, 0, 0)) + c(b'IDAT', zlib.compress(raw, 6)) + c(b'IEND', b''))
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, t): return a + (b - a) * t
def vnoise(fx, fy, seed, u=None, v=None):
    """Smooth periodic noise 0..1 with fx by fy cells on the tile."""
    r = np.random.default_rng(seed); g = r.random((fy, fx)).astype(np.float32); u = (U if u is None else u) * fx; v = (V if v is None else v) * fy
    i = np.floor(u).astype(int); j = np.floor(v).astype(int); a = u - i; b = v - j; a = a * a * a * (a * (a * 6 - 15) + 10); b = b * b * b * (b * (b * 6 - 15) + 10); q = lambda x, y: g[y % fy, x % fx]
    return mix(mix(q(i, j), q(i + 1, j), a), mix(q(i, j + 1), q(i + 1, j + 1), a), b)
def fbm(fx, fy, seed, o=4, gain=.5, u=None, v=None):
    s = 0; w = 1; t = 0
    for k in range(o): s = s + w * vnoise(fx << k, fy << k, seed + k * 17, u, v); t += w; w *= gain
    return s / t
def blur(a, r):
    """Periodic Gaussian blur."""
    f = np.fft.rfft2(a); ky = np.fft.fftfreq(N)[:, None]; kx = np.fft.rfftfreq(N)[None]; return np.fft.irfft2(f * np.exp(-2 * (math.pi * r) ** 2 * (kx * kx + ky * ky)), s=(N, N)).astype(np.float32)
def patch(cx, cy, r):
    """Wrapped window around a point: array indices and local offsets in units."""
    px, py = cx * PX, (T - cy) * PX; k = int(r * PX) + 2; xs = np.arange(int(px) - k, int(px) + k + 1); ys = np.arange(int(py) - k, int(py) + k + 1)
    return np.ix_(ys % N, xs % N), ((xs - px) / PX)[None, :].astype(np.float32), (-(ys - py) / PX)[:, None].astype(np.float32)
class Sculpt:
    """Height field in units plus a colour layer; pieces are pushed in with max, so overlaps look stacked."""
    def __init__(s, h, col, seed=1): s.h = h.astype(np.float32); s.c = np.empty((N, N, 3), np.float32); s.c[:] = col; s.rng = np.random.default_rng(seed)
    def put(s, ix, h, col):
        m = h > s.h[ix]; s.h[ix] = np.where(m, h, s.h[ix]); s.c[ix] = np.where(m[..., None], col, s.c[ix])
    def rock(s, cx, cy, rx, ry, hgt, col, faces=9, base=0.0, rot=None, rough=.03):
        """A broken stone: the upper hull of tilted planes, so it gets a few big facets with hard edges."""
        r = s.rng; ix, dx, dy = patch(cx, cy, max(rx, ry) * 1.35); a = r.uniform(0, 6.28) if rot is None else rot; x = (dx * math.cos(a) + dy * math.sin(a)) / rx; y = (-dx * math.sin(a) + dy * math.cos(a)) / ry
        h = 1 + r.uniform(-.22, .22) * x + r.uniform(-.22, .22) * y
        for k in range(faces):
            t = 6.283 * (k + r.uniform(-.32, .32)) / faces; d = r.uniform(.74, 1.0); h = np.minimum(h, (d - (x * math.cos(t) + y * math.sin(t))) * r.uniform(1.6, 5.0) + r.uniform(0, .1))
        for k in range(3): t = r.uniform(0, 6.28); h = np.minimum(h, .86 + (r.uniform(.1, .5) - (x * math.cos(t) + y * math.sin(t))) * r.uniform(.25, .7))
        h = base + hgt * (h + (NOI[ix] - .5) * rough * 4); s.put(ix, np.where(h > base, h, -9), col)
    def root(s, pts, r0, r1, col, z):
        """A tapering root through points; the ends dive into the ground."""
        n = len(pts); P = []
        for i in range(n - 1):
            p0, p1, p2, p3 = pts[max(i - 1, 0)], pts[i], pts[i + 1], pts[min(i + 2, n - 1)]
            for k in range(14): t = k / 14; P.append(tuple(.5 * (2 * p1[d] + (p2[d] - p0[d]) * t + (2 * p0[d] - 5 * p1[d] + 4 * p2[d] - p3[d]) * t * t + (3 * p1[d] - p0[d] - 3 * p2[d] + p3[d]) * t ** 3) for d in (0, 1)))
        for i, (x, y) in enumerate(P):
            q = i / len(P); r = mix(r0, r1, q); ix, dx, dy = patch(x, y, r * 1.1); d = np.sqrt(dx * dx + dy * dy) / r; dive = min(1, (1 - q) * 5) * min(1, q * 8 + .2)
            s.put(ix, np.where(d < 1, np.sqrt(np.clip(1 - d * d, 0, 1)) * r * .9 + z - r * .25 + (dive - 1) * r, -9), col)
NOI = fbm(24, 24, 5, 4, .55)

def finish(name, h, c, edge_k=.55, cav=1.0, light=.35, wear='C8BCA6', seed=0):
    """Cavity shading, worn bright edges, a little painted light from the upper left, then both pictures."""
    b1, b2, b3 = blur(h, 2.2), blur(h, 7), blur(h, 22); ao = np.clip((b1 - h) * 9 + (b2 - h) * 5 + (b3 - h) * 2.2, 0, 1); edge = np.clip((h - b1) * 26 + (h - b2) * 5, 0, 1)
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * PX / 2; gy = (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * PX / 2      # slope along +x and +y (up)
    paint = np.clip((gx * .55 - gy * .8) * .5, -1, 1)                          # facets turned to the upper left are lighter
    c = c * (1 - .78 * cav * ao)[..., None] * (1 + light * paint)[..., None]
    k = edge * edge_k * (.35 + .65 * ss(.35, .7, fbm(9, 9, seed + 40, 3))); c = mix(c, c * 1.25 + lin(wear) * .28, k[..., None])
    save(name, c * (.90 + .20 * fbm(3, 3, seed + 60, 3))[..., None])
    l = np.sqrt(gx * gx + gy * gy + 1); hh = (h - h.min()) / (np.percentile(h, 99.5) - h.min())
    save(name + '_n', np.stack([-gx / l * .5 + .5, -gy / l * .5 + .5, np.clip(hh, 0, 1)], -1)); print('TEX', name, 'mean', (c.mean((0, 1)) * 255).astype(int))

def dirt():
    """Forest loam: clods in bands, embedded stones of very different size, a few roots."""
    warp = (fbm(4, 4, 11, 3) - .5) * .5; clod = fbm(10, 14, 3, 5, .6); lay = fbm(3, 16, 21, 3, .5, U, V + warp * .10); h = clod * .20 - np.abs(fbm(13, 13, 8, 4, .6) - .5) * .30 + lay * .08
    c = mix(lin('3A2A20'), lin('6A4E39'), np.clip(lay * 1.5 - .25, 0, 1)[..., None]); c = mix(c, lin('7A5B3F'), (.55 * ss(.52, .75, fbm(7, 7, 71, 3)))[..., None]); c = mix(c, lin('2C2320'), (.6 * ss(.55, .75, fbm(5, 9, 81, 4)))[..., None])
    s = Sculpt(h, 0, 12); s.c[:] = c; r = s.rng; pal = [lin(x) for x in ('544B43', '5E5247', '4A423C', '63543F', '584839', '46454A')]
    for i in range(130): q = r.uniform(.03, .085); s.rock(r.uniform(0, T), r.uniform(0, T), q * r.uniform(1, 1.6), q, .06, pal[r.integers(6)] * .9, 6, .06)
    for i in range(11):
        a = r.uniform(-2.6, -.5); pts = [(r.uniform(0, T), r.uniform(0, T))]; w = r.uniform(.045, .10)
        for _ in range(6): pts.append((pts[-1][0] + math.cos(a + r.uniform(-.8, .8)) * .42, pts[-1][1] + math.sin(a + r.uniform(-.8, .8)) * .42))
        s.root(pts, w, w * .3, lin('4C382A') * r.uniform(.85, 1.15), .13)
    taken = []; gap = lambda a, b: min(abs(a - b), T - abs(a - b))
    for n, lo, hi in ((8, .42, .66), (13, .22, .36), (16, .12, .19)):
        for i in range(n):
            q = r.uniform(lo, hi)
            for _ in range(400):
                p = (r.uniform(0, T), r.uniform(0, T))
                if all(math.hypot(gap(p[0], o[0]), gap(p[1], o[1])) > (q + o[2]) * .95 for o in taken): taken.append((*p, q)); s.rock(*p, q, q * r.uniform(.55, .85), .10 + q * .34, pal[r.integers(6)] * r.uniform(.8, 1.12), r.integers(7, 10), .07, r.uniform(-.5, .5)); break
    finish('dirt', s.h, s.c * (.88 + .24 * NOI[..., None]), .55, .95, .42, seed=1)

def rock():
    """Slate: thick tilted beds split into slabs, each set forward or back, dark with a few pale veins."""
    warp = (fbm(2, 2, 31, 3) - .5) * .13 + (fbm(9, 5, 32, 3) - .5) * .018; v = (V + warp) % 1.0; r = np.random.default_rng(7); n = 13; b = np.sort(r.random(n) * .55 / n + np.arange(n) / n); h = np.full((N, N), -1.0, np.float32); c = np.zeros((N, N, 3), np.float32)
    pal = [lin(x) for x in ('4B4E58', '42444E', '565761', '3B3D47', '4E4A50', '5E5F66')]
    for i in range(n):
        lo, hi = b[i], b[(i + 1) % n] + (1 if i == n - 1 else 0); t = (v - lo) % 1.0; inb = t < hi - lo; t = t / (hi - lo); wv = (fbm(5, 5, 100 + i, 3) - .5) * .05; k = int(r.integers(3, 6)); cuts = np.sort((np.arange(k) + r.uniform(-.33, .33, k)) / k); u = (U + wv + (t - .5) * r.uniform(-.05, .05)) % 1.0
        for j in range(k):
            a, e = cuts[j] % 1, (cuts[(j + 1) % k] - cuts[j]) % 1; q = ((u - a) % 1.0) / e; m = inb & (q < 1); d = np.minimum(np.minimum(q, 1 - q) * e * T, np.minimum(t, 1 - t) * (hi - lo) * T)
            f = r.uniform(.02, .17) + (q - .5) * r.uniform(-.10, .10) + (t - .5) * r.uniform(-.02, .14); f = np.minimum(f, d * 2.6 - .02 + (NOI - .5) * .16)      # broken edges
            chip = r.uniform(.15, .85); f = f - .05 * ss(-.02, .02, (q - chip) * e * T * r.choice((-1, 1)) + (t - .5) * r.uniform(-.8, .8) + (NOI - .5) * .25); h = np.where(m, f, h); c = np.where(m[..., None], pal[r.integers(6)] * r.uniform(.85, 1.15), c)
    h += (fbm(8, 40, 55, 3) - .5) * .035 + (NOI - .5) * .02; vein = np.abs(fbm(2, 5, 91, 5, .6) - .5); c = mix(c, lin('8C8378'), (.26 * ss(.010, .002, vein) * ss(.45, .6, vnoise(5, 5, 92)))[..., None]); c = mix(c, lin('57342E'), (.45 * ss(.60, .78, fbm(4, 6, 95, 4)))[..., None])
    finish('rock', h, c, .62, .95, .45, 'AEB4C4', 2)

def brick():
    """Old keep masonry: uneven courses of hewn blocks, chipped corners, long cracks, crumbled joints."""
    s = Sculpt(fbm(30, 30, 6, 3) * .05, lin('3B332C'), 23); r = s.rng; pal = [lin(x) for x in ('7A5444', '6B4A3F', '86604A', '74594A', '5E4640', '8C6C55', '6F5F54')]
    rows = 13; e = np.cumsum(r.uniform(.8, 1.25, rows)); e = np.concatenate([[0], e / e[-1]]) * T
    for i in range(rows):
        k = int(r.integers(7, 10)); w = r.uniform(.65, 1.35, k); cx = np.concatenate([[0], np.cumsum(w) / w.sum()]) * T + r.uniform(0, 1)
        for j in range(k):
            hw, hh = (cx[j + 1] - cx[j]) / 2 - .028, (e[i + 1] - e[i]) / 2 - .026; ix, dx, dy = patch((cx[j] + cx[j + 1]) / 2, (e[i] + e[i + 1]) / 2, max(hw, hh) + .02)
            d = np.minimum(hw - np.abs(dx), hh - np.abs(dy)) - (NOI[ix] - .5) * .06; h = np.minimum(r.uniform(.14, .24) + dx * r.uniform(-.06, .06) + dy * r.uniform(-.10, .10), d * 3.2)
            for sx in (-1, 1):
                for sy in (-1, 1):
                    if r.random() < .55: h = np.minimum(h, ((hw + hh) * r.uniform(.72, .97) - (sx * dx + sy * dy)) * r.uniform(1.5, 3.5))
            for _ in range(2): t = r.uniform(0, 6.28); h = np.minimum(h, .15 + (r.uniform(.12, .5) - (dx * math.cos(t) + dy * math.sin(t))) * r.uniform(.12, .32))
            if r.random() < .07: h = h * .35 - .02                                # a block that has crumbled away
            s.put(ix, np.where(d > 0, h, -9), pal[r.integers(7)] * r.uniform(.82, 1.15))
    crack = 0
    for i in range(3): p = U if i % 2 == 0 else V; w = np.abs((p + (fbm(5, 5, 300 + i, 4) - .5) * .32 - r.random() + .5) % 1.0 - .5); crack = np.maximum(crack, ss(.0052, .0012, w) * ss(.36, .52, vnoise(5, 5, 320 + i)))
    h = s.h - crack * .16 + (NOI - .5) * .035; c = mix(s.c, lin('241C1A'), (crack * .75)[..., None]); c = mix(c, lin('4C5236'), (.42 * ss(.56, .74, fbm(4, 4, 340, 4)) * ss(.16, .04, h))[..., None]); c = mix(c, lin('3E3632'), (.5 * ss(.52, .8, fbm(3, 7, 350, 4)))[..., None])
    finish('brick', h, c * (.86 + .28 * NOI[..., None]), .6, 1, .38, 'D8C2A4', 3)

def wood():
    """Hewn oak: heavy planks with split grain and knots, held by forged straps."""
    r = np.random.default_rng(41); h = np.full((N, N), -.05, np.float32); c = np.empty((N, N, 3), np.float32); c[:] = lin('1E1511'); rows = 14; e = np.cumsum(r.uniform(.85, 1.2, rows)); e = np.concatenate([[0], e / e[-1]]); pal = [lin(x) for x in ('7A5636', '6B4A2E', '86613F', '5F4530', '735B44', '8A6A48')]
    for i in range(rows):
        t = (V - e[i]) / (e[i + 1] - e[i]); m0 = (t >= 0) & (t < 1); H = (e[i + 1] - e[i]) * T; off = r.random(); k = int(r.integers(2, 4)); cut = (np.arange(k) + r.uniform(-.2, .2, k)) / k
        for j in range(k):
            L = (cut[(j + 1) % k] - cut[j]) % 1; q = ((U + off - cut[j]) % 1.0) / L; m = m0 & (q < 1); W = L * T; kx, ky = r.uniform(.2, .8), r.uniform(.3, .7); dk = np.sqrt(((q - kx) * W * .8) ** 2 + ((t - ky) * H * 1.6) ** 2); bend = .5 * np.exp(-dk * 5) * np.sign(t - ky)
            g = fbm(3, 90, 500 + i * 7 + j, 3, .6, U, V + bend * .02 + (vnoise(4, 4, 600 + i) - .5) * .012); split = ss(.36, .28, fbm(3, 46, 700 + i * 7 + j, 2, .5, U, V + (vnoise(5, 5, 650 + i) - .5) * .014)) * ss(.4, .62, vnoise(5, 9, 710 + i + j))
            wob = (fbm(16, 16, 720 + i, 2) - .5) * .05; d = np.minimum(np.minimum(q, 1 - q) * W * 1.1 - .012 + wob, np.minimum(t, 1 - t) * H - .010 + wob * .8); f = r.uniform(.11, .19) + (t - .5) * r.uniform(-.09, .09) + (g - .5) * .055 - split * .09 - .05 * np.exp(-(dk * 14) ** 2); f = np.minimum(f, d * 3.0)
            cc = pal[r.integers(6)] * r.uniform(.88, 1.14) * (.62 + .76 * g)[..., None]; cc = mix(cc, lin('2A1C13'), (np.exp(-(dk * 11) ** 2) * .8 + split * .55).clip(0, 1)[..., None]); cc = mix(cc, lin('8D8576') * (.7 + .5 * g)[..., None], (.38 * ss(.45, .7, fbm(3, 5, 730 + i, 3)))[..., None])     # sun-bleached
            h = np.where(m, f, h); c = np.where(m[..., None], cc, c)
    s = Sculpt(h, 0); s.c[:] = c; s.rng = r
    for x in (.16, .66):                                                         # forged straps with square nails
        d = np.abs(U - x) * T; f = np.where(d < .15, np.minimum(.27, (.13 - d + (NOI - .5) * .03) * 4) + (fbm(20, 20, 800, 2) - .5) * .03, -9); m = f > s.h; s.h = np.where(m, f, s.h); s.c = np.where(m[..., None], mix(lin('2B3035'), lin('5A3524'), ss(.5, .72, fbm(10, 14, 810, 3))[..., None]), s.c)
        for i in range(rows): s.rock(x * T, (e[i] + e[i + 1]) / 2 * T, .062, .062, .10, lin('50575E'), 4, .26, r.uniform(-.2, .2))
    finish('wood', s.h, s.c, .55, .95, .30, 'D9BE94', 4)

def metal():
    """Black iron plates, hammered, with fat rivets, scratched edges and rust creeping out of the seams."""
    s = Sculpt(np.full((N, N), -.04), lin('100F10'), 51); r = s.rng; ham = blur(np.abs(fbm(26, 26, 900, 2) - .5), 1.5); rows = 8; k = 4
    for i in range(rows):
        for j in range(k):
            hw, hh = T / k / 2 - .022, T / rows / 2 - .022; X0, Y0 = (j + .5 + (i % 2) * .5) / k * T, (i + .5) / rows * T; ix, dx, dy = patch(X0, Y0, hw + .02); d = np.minimum(hw - np.abs(dx), hh - np.abs(dy)); d = np.minimum(d, (hw + hh - .10 - np.abs(dx) - np.abs(dy)) * .7)
            lift = r.uniform(.10, .15); f = np.minimum(lift + dx * r.uniform(-.02, .02) + dy * r.uniform(-.03, .03), d * 2.4) - .045 * ss(.20, .225, d) - ham[ix] * .22 * ss(.2, .26, d); s.put(ix, np.where(d > 0, f, -9), lin(['343B43', '2E343B', '3A4149'][r.integers(3)]) * r.uniform(.9, 1.1))
            for qx in np.linspace(-hw + .11, hw - .11, 4):
                for qy in (-hh + .11, hh - .11): s.rock(X0 + qx, Y0 + qy, .068, .068, .085, lin('59636D'), 7, lift - .01, .25, 0)
    h, c = s.h, s.c; low = np.clip((blur(h, 6) - h) * 14, 0, 1); rust = ss(.42, .75, fbm(6, 8, 910, 4) * .8 + low * .5); c = mix(c, lin('5A3222') * (.7 + .6 * NOI[..., None]), (rust * .62)[..., None])
    c = mix(c, lin('6A3D26'), (.28 * ss(.60, .78, fbm(60, 3, 920, 3)) * ss(.35, .6, fbm(5, 5, 921, 2)))[..., None]); scr = ss(.012, .002, np.abs(fbm(14, 5, 930, 2) - .5)) * ss(.6, .8, vnoise(9, 9, 931)); c = mix(c, lin('7F8B96'), (scr * .3)[..., None])
    finish('metal', h, c, .75, .9, .30, 'A9BCCB', 5)

def foam():
    """Mine-sealing foam that has crusted over: swollen lumps, a rough skin, burst bubbles, dust in the folds."""
    s = Sculpt(fbm(14, 14, 62, 4) * .06, lin('5E5644'), 61); r = s.rng; pal = [lin(x) for x in ('A3946E', '948868', 'AD9C72', '8A806A', '9C8A5E')]; skin = fbm(34, 34, 63, 3, .6)
    for n, lo, hi in ((60, .55, .85), (110, .3, .5), (170, .14, .26)):            # lumps that swelled and set
        for i in range(n):
            q = r.uniform(lo, hi); ix, dx, dy = patch(r.uniform(0, T), r.uniform(0, T), q * 1.25); a = r.uniform(0, 6.28); sq = r.uniform(.7, 1); x, y = dx * math.cos(a) + dy * math.sin(a), (dy * math.cos(a) - dx * math.sin(a)) / sq; d = np.sqrt(x * x + y * y) / q + (NOI[ix] - .5) * .5
            s.put(ix, np.where(d < 1, np.sqrt(np.clip(1 - d * d, 0, 1)) * (.10 + q * .22) + r.uniform(0, .09), -9), pal[r.integers(5)] * r.uniform(.88, 1.1))
    h = s.h - .05 * ss(.52, .70, skin) + (NOI - .5) * .07; c = s.c
    for i in range(330):                                                         # burst bubbles leave pits with a raised rim
        q = r.uniform(.025, .085) * (1.5 if i % 9 == 0 else 1); ix, dx, dy = patch(r.uniform(0, T), r.uniform(0, T), q * 1.7); d = np.sqrt(dx * dx + dy * dy) / q; h[ix] += -.085 * ss(1.0, .55, d) + .022 * np.exp(-((d - 1.15) * 4) ** 2); c[ix] *= (1 - .45 * ss(1, .6, d))[..., None]
    c = mix(c, lin('6B665C'), (.55 * ss(.45, .72, fbm(5, 5, 68, 4)))[..., None]); c = mix(c, lin('4A4236'), (.5 * ss(.05, -.06, h - blur(h, 16)))[..., None])
    finish('foam', h, c * (.84 + .3 * NOI[..., None]), .45, .9, .40, 'CDBF9A', 6)

def moss():
    """Meadow skin: thousands of short curved strands lying over each other in tufts, a few dry ones, clover between them."""
    s = Sculpt(fbm(9, 9, 1001, 4) * .10, 0, 1000); r = s.rng; tuft = fbm(7, 7, 1002, 3); dry = ss(.55, .78, fbm(4, 4, 1003, 3)); s.c[:] = mix(lin('161F0E'), lin('2A3216'), NOI[..., None]); pal = [lin(x) for x in ('4E6B25', '5F7D2C', '3F5A20', '728B36', '54702A')]; straw = lin('A08C46')
    for i in range(15000):
        x, y = r.uniform(0, T), r.uniform(0, T); q = int((T - y) * PX) % N, int(x * PX) % N; L = r.uniform(.10, .24) * (.6 + .9 * tuft[q]); a = 1.57 + r.normal(0, .65); w = r.uniform(.010, .019); z = .06 + .22 * tuft[q] * r.uniform(.5, 1.2); ix, dx, dy = patch(x, y, L * .62)
        u = (dx * math.cos(a) + dy * math.sin(a)) / L + .5; v = (-dx * math.sin(a) + dy * math.cos(a)) + r.uniform(-.3, .3) * L * (u - .5) ** 2 * 2; ww = w * np.sqrt(np.clip(1 - u * u, 0, 1)); d = np.abs(v) / np.maximum(ww, 1e-4); m = (u > 0) & (u < 1) & (d < 1); c = pal[r.integers(5)] * r.uniform(.75, 1.25); c = mix(c, straw, .75) if r.random() < dry[q] * .7 else c
        s.put(ix, np.where(m, z + .07 * u + w * np.sqrt(np.clip(1 - d * d, 0, 1)), -9), c * (.55 + .62 * np.clip(u, 0, 1))[..., None])
    for i in range(150):                                                         # clover: three round leaves
        x, y, q, a = r.uniform(0, T), r.uniform(0, T), r.uniform(.028, .048), r.uniform(0, 6.28); c = lin('4A6A2C') * r.uniform(.8, 1.15); z = r.uniform(.20, .27)
        for k in range(3): ix, dx, dy = patch(x + math.cos(a + k * 2.094) * q, y + math.sin(a + k * 2.094) * q, q * 1.1); d = np.sqrt(dx * dx + dy * dy) / q; s.put(ix, np.where(d < 1, z - .02 * d * d, -9), c * (1.1 - .35 * (d < .35))[..., None])
    finish('moss', s.h, s.c, .12, .62, .22, 'C8C878', 7)

todo = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
for f in (dirt, rock, brick, wood, metal, foam, moss):
    if not todo or f.__name__ in todo: f()

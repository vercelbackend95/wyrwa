# Sculpts the seamless ground textures as height fields and paints them: chiselled planes, big bevels, soft shade in the
# hollows, worn light edges. Needs numpy and scipy:  python textures.py [name ...]     (SIZE=1024 for a quick look)
# Writes <name>.png (colour) and <name>_n.png (normal in rg, height in b). One tile covers 8 x 8 world units.
import numpy as np, math, os, sys, zlib, struct
from scipy.spatial import cKDTree, Delaunay
from scipy.interpolate import LinearNDInterpolator
OUT = os.environ.get('OUT') or os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Wyrwa', 'Textures')
N = int(os.environ.get('SIZE', 2048)); T = 8.0; PX = N / T; F32 = np.float32
Y, X = np.mgrid[0:N, 0:N].astype(F32); U = (X + .5) / N; V = 1 - (Y + .5) / N      # V grows upwards, like in the game
def lin(h): return np.array([int(h[i:i+2], 16) / 255 for i in (0, 2, 4)], F32)
def save(name, rgb):
    a = (np.clip(rgb, 0, 1) * 255 + .5).astype(np.uint8); raw = b''.join(b'\0' + a[y].tobytes() for y in range(N))
    c = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
    open(os.path.join(OUT, name + '.png'), 'wb').write(b'\x89PNG\r\n\x1a\n' + c(b'IHDR', struct.pack('>IIBBBBB', N, N, 8, 2, 0, 0, 0)) + c(b'IDAT', zlib.compress(raw, 6)) + c(b'IEND', b''))
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, t): return a + (b - a) * t
def m3(a, b, t): return a + (b - a) * np.clip(t, 0, 1)[..., None]
def smin(a, b, k): h = np.clip(.5 + .5 * (b - a) / k, 0, 1); return b + (a - b) * h - k * h * (1 - h)
def vnoise(fx, fy, seed, u=None, v=None):
    """Smooth periodic noise 0..1 with fx by fy cells on the tile."""
    r = np.random.default_rng(seed); g = r.random((fy, fx)).astype(F32); u = (U if u is None else u) * fx; v = (V if v is None else v) * fy
    i = np.floor(u).astype(int); j = np.floor(v).astype(int); a = (u - i).astype(F32); b = (v - j).astype(F32); a = a * a * a * (a * (a * 6 - 15) + 10); b = b * b * b * (b * (b * 6 - 15) + 10); q = lambda x, y: g[y % fy, x % fx]
    return mix(mix(q(i, j), q(i + 1, j), a), mix(q(i, j + 1), q(i + 1, j + 1), a), b)
def fbm(fx, fy, seed, o=4, gain=.5, u=None, v=None):
    s = 0; w = 1; t = 0
    for k in range(o): s = s + w * vnoise(fx << k, fy << k, seed + k * 17, u, v); t += w; w *= gain
    return s / t
def blur(a, r):
    """Periodic Gaussian blur, r in 1/128 of a unit, so that every picture size looks the same."""
    r = r * N / 1024; f = np.fft.rfft2(a); ky = np.fft.fftfreq(N)[:, None]; kx = np.fft.rfftfreq(N)[None]; return np.fft.irfft2(f * np.exp(-2 * (math.pi * r) ** 2 * (kx * kx + ky * ky)), s=(N, N)).astype(F32)
def dots(nx, ny, seed, jit=.85):
    """Jittered grid of points on the tile, in units; odd rows are shifted."""
    r = np.random.default_rng(seed); j, i = np.mgrid[0:ny, 0:nx]; return np.stack([((i + .5 + (j % 2) * .5 + (r.random((ny, nx)) - .5) * jit) / nx % 1).ravel() * T, ((j + .5 + (r.random((ny, nx)) - .5) * jit) / ny % 1).ravel() * T], -1)
class Cells:
    """Broken ground: which piece a point belongs to, its place in it, and the distance to the nearest joint. sy squeezes the pieces flat."""
    def __init__(s, nx, ny, seed, warp=.0, sy=1.0, jit=.85, wf=6):
        p = dots(nx, ny, seed, jit); s.n = len(p); s.r = np.random.default_rng(seed + 1); x = U * T; y = V * T
        if warp: x = x + (fbm(wf, wf, seed + 2, 3) - .5) * warp * 2; y = y + (fbm(wf, wf, seed + 3, 3) - .5) * warp * 2
        box = np.array([T, T * sy]); P = np.stack([p[:, 0], p[:, 1] * sy], -1) % box; q = (np.stack([x % T, (y % T) * sy], -1) % box).reshape(-1, 2); d, i = cKDTree(P, boxsize=box).query(q, k=4)
        w = lambda a: a - box * np.round(a / box); s.id = i[:, 0].reshape(N, N); a = P[i[:, 0]]; o = w(q - a); e = np.full(N * N, 9., F32)
        for k in (1, 2, 3): b = w(P[i[:, k]] - a); l = np.sqrt((b * b).sum(1)) + 1e-6; e = np.minimum(e, l / 2 - (o * b).sum(1) / l)
        s.dx = o[:, 0].reshape(N, N).astype(F32); s.dy = (o[:, 1] / sy).reshape(N, N).astype(F32); s.edge = e.reshape(N, N).astype(F32)
    def rnd(s, a, b): return s.r.uniform(a, b, s.n).astype(F32)[s.id]
    def some(s, p): return (s.r.random(s.n) < p).astype(F32)[s.id]
    def pick(s, pal): return np.stack([lin(x) for x in pal])[s.r.integers(0, len(pal), s.n)][s.id]
def facet(nx, ny, seed):
    """Low-poly noise -.5 .. .5: flat triangles with hard creases, the chisel marks of everything here."""
    p = dots(nx, ny, seed, .9); h = np.random.default_rng(seed + 5).random(len(p)); P = np.concatenate([p + np.array((a, b)) for a in (-T, 0, T) for b in (-T, 0, T)]); H = np.tile(h, 9); m = ((P > -T * .3) & (P < T * 1.3)).all(1)
    return LinearNDInterpolator(Delaunay(P[m]), H[m])(U * T, V * T).astype(F32) - .5
def patch(cx, cy, r):
    """Wrapped window around a point: array indices and local offsets in units."""
    px, py = cx * PX, (T - cy) * PX; k = int(r * PX) + 2; xs = np.arange(int(px) - k, int(px) + k + 1); ys = np.arange(int(py) - k, int(py) + k + 1)
    return np.ix_(ys % N, xs % N), ((xs - px) / PX)[None, :].astype(F32), (-(ys - py) / PX)[:, None].astype(F32)
class Sculpt:
    """Height field in units plus a colour layer; pieces are pushed in with max, so overlaps look stacked."""
    def __init__(s, h, col, seed=1):
        s.h = (h + np.zeros((N, N), F32)).astype(F32); s.c = np.empty((N, N, 3), F32); s.c[:] = col; s.rng = np.random.default_rng(seed); s.own = np.zeros((N, N), F32)
    def put(s, ix, h, col, own=0):
        m = h > s.h[ix]; s.h[ix] = np.where(m, h, s.h[ix]); s.c[ix] = np.where(m[..., None], col, s.c[ix]); s.own[ix] = np.where(m, own, s.own[ix])
    def rock(s, cx, cy, rx, ry, hgt, col, faces=7, base=0.0, rot=None, bevel=.05, own=1):
        """A broken stone: few big flat planes cut from a block, edges rounded by a bevel, each plane its own shade."""
        r = s.rng; ix, dx, dy = patch(cx, cy, max(rx, ry) * 1.3); a = r.uniform(0, 6.28) if rot is None else rot; x = (dx * math.cos(a) + dy * math.sin(a)) / rx; y = (-dx * math.sin(a) + dy * math.cos(a)) / ry
        h = .92 + r.uniform(-.16, .16) * x + r.uniform(-.16, .16) * y; tone = np.ones_like(h)
        for k in range(faces): t = 6.283 * (k + r.uniform(-.30, .30)) / faces; d = r.uniform(.80, 1.0); h = smin(h, (d - (x * math.cos(t) + y * math.sin(t))) * r.uniform(1.5, 3.4) + .02, bevel)
        for k in range(3): t = r.uniform(0, 6.28); q = .92 + (r.uniform(.0, .42) - (x * math.cos(t) + y * math.sin(t))) * r.uniform(.35, .8); tone = np.where(q < h, r.uniform(.84, 1.14), tone); h = smin(h, q, bevel * .6)
        s.put(ix, np.where(h > 0, base + hgt * h, -9), col * tone[..., None], own)
    def root(s, pts, r0, r1, col, z, own=2):
        """A tapering root through points; the ends dive into the ground."""
        n = len(pts); P = []
        for i in range(n - 1):
            p0, p1, p2, p3 = pts[max(i - 1, 0)], pts[i], pts[i + 1], pts[min(i + 2, n - 1)]
            for k in range(26): t = k / 26; P.append(tuple(.5 * (2 * p1[d] + (p2[d] - p0[d]) * t + (2 * p0[d] - 5 * p1[d] + 4 * p2[d] - p3[d]) * t * t + (3 * p1[d] - p0[d] - 3 * p2[d] + p3[d]) * t ** 3) for d in (0, 1)))
        for i in range(len(P) - 1):
            (x, y), (x2, y2) = P[i], P[i + 1]; a = math.atan2(y2 - y, x2 - x); q = i / len(P); r = mix(r0, r1, q) * (1 + .12 * math.sin(i * .55)); ix, dx, dy = patch(x, y, r * 1.1); d = np.sqrt(dx * dx + dy * dy) / r; dive = min(1, (1 - q) * 5) * min(1, q * 8 + .2); c = (-dx * math.sin(a) + dy * math.cos(a)) / r
            groove = .5 + .5 * np.cos(c * 7 + 2 * math.sin(i * .11)); s.put(ix, np.where(d < 1, np.sqrt(np.clip(1 - d * d, 0, 1)) * r * .9 + z - r * .25 + (dive - 1) * r - groove * r * .10, -9), col * (1.12 - .40 * groove)[..., None], own)
def hollow(h, reach=.55, dirs=12, steps=6):
    """How much of the sky a point sees, 0 (buried) .. 1: true horizon search in a circle."""
    o = 0
    for k in range(dirs):
        a = 6.2832 * k / dirs; m = 0
        for j in range(steps): d = reach * ((j + 1) / steps) ** 1.8; m = np.maximum(m, (np.roll(h, (int(round(math.sin(a) * d * PX)), int(round(-math.cos(a) * d * PX))), (0, 1)) - h) / d)
        o = o + m / np.sqrt(1 + m * m)
    return (1 - o / dirs).astype(F32)
MEAN = dict(dirt=(84, 62, 45), rock=(76, 75, 81), brick=(102, 76, 61), wood=(110, 84, 58), metal=(66, 68, 72), moss=(64, 78, 31), bark=(82, 66, 51), path=(124, 109, 91))      # how light and warm each one is on the whole
def finish(name, h, c, wear='C8BCA6', edge_k=.5, light=.34, ao_k=1.0, warm=.06, relief=1.0, seed=0, var=.16, gain=1.0):
    """Sky shade in the hollows, a cast of painted light from the upper left, worn bright ridges, then both pictures."""
    sky = hollow(h * 1.35); b1, b2 = blur(h, 1.3), blur(h, 4.5); gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * PX / 2; gy = (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * PX / 2      # slope along +x and +y (up)
    l = np.sqrt(gx * gx + gy * gy + .6); paint = (gx * .55 - gy * .83) / l; ao = np.clip((1 - sky) * 1.9 * ao_k, 0, 1)
    c = c * (1 - .70 * ss(0, 1.15, ao))[..., None] * (1 + light * paint)[..., None]; c = c * (1 + np.stack([ao, ao * 0, -ao], -1) * warm * 2 + np.stack([paint, paint * 0, -paint], -1) * .04)      # hollows glow a little warm, lit planes lean to yellow
    ridge = np.clip((h - b1) * 34 + (h - b2) * 7, 0, 1) * np.clip(sky * 1.4 - .5, 0, 1); k = ridge * edge_k * (.45 + .55 * ss(.35, .65, fbm(9, 9, seed + 40, 2))); c = m3(c, c * 1.30 + lin(wear) * .24, k)
    c = c * (1 - var / 2 + var * fbm(3, 3, seed + 60, 2))[..., None] * gain; c = np.clip(c, 0, None); c = c * (np.array(MEAN.get(name, c.mean((0, 1)) * 255), F32) / 255 / c.mean((0, 1))); save(name, c); l = np.sqrt((gx * gx + gy * gy) * relief * relief + 1); lo = np.percentile(h, .5); hh = (h - lo) / (np.percentile(h, 99.5) - lo)
    save(name + '_n', np.stack([-gx * relief / l * .5 + .5, -gy * relief / l * .5 + .5, np.clip(hh, 0, 1)], -1)); print('TEX', name, 'mean', (np.clip(c, 0, 1).mean((0, 1)) * 255).astype(int), flush=True)
gap = lambda a, b: min(abs(a - b), T - abs(a - b))
def scatter(s, sizes, tight, flat, base, height, pal, bevel, rot=None):
    """Stones of falling size that never overlap."""
    r = s.rng; taken = []
    for n, lo, hi in sizes:
        for i in range(n):
            q = r.uniform(lo, hi)
            for _ in range(400):
                p = (r.uniform(0, T), r.uniform(0, T))
                if all(math.hypot(gap(p[0], o[0]), gap(p[1], o[1])) > (q + o[2]) * tight for o in taken): taken.append((*p, q)); s.rock(*p, q, q * r.uniform(*flat), height(q), pal[r.integers(len(pal))] * r.uniform(.85, 1.13), r.integers(6, 9), base, None if rot is None else r.uniform(-rot, rot), bevel); break

def dirt():
    """Forest loam: big lumps, small lumps on them, crumbs between, all cut in planes; embedded stones and roots."""
    a = Cells(9, 12, 3, .26, 1.3, 1.1, 9); b = Cells(24, 28, 13, .12, 1, 1.1, 14); g1, g2, g3 = facet(13, 16, 33), facet(30, 36, 34), facet(74, 80, 35)
    lump = smin(a.rnd(.08, .20) + a.dx * a.rnd(-.2, .2) + a.dy * a.rnd(-.24, .10), a.edge * 1.1 + a.rnd(.02, .14), .08); crumb = b.some(.38) * smin(b.rnd(.03, .08) + b.dy * b.rnd(-.3, .1), b.edge * 1.2, .03); h = lump * .75 + g1 * .24 + g2 * .11 + g3 * .035 + crumb * .7 + fbm(4, 5, 36, 2) * .16
    band = fbm(2, 7, 21, 3, .5, U, V + (fbm(3, 3, 11, 2) - .5) * .12); c = m3(lin('4A3325'), lin('7A5639'), ss(.30, .70, band)); c = m3(c, lin('8E6A45'), .5 * ss(.50, .72, fbm(5, 6, 71, 3))); c = m3(c, lin('38291F'), .55 * ss(.54, .74, fbm(4, 7, 81, 3)))
    c = c * (a.rnd(.92, 1.08) * (1 + crumb * 1.6) * (1 + g1 * .16 + g2 * .20 + g3 * .10))[..., None]; s = Sculpt(h, 0, 12); s.c[:] = c; r = s.rng; pal = [lin(x) for x in ('5E554A', '66594B', '544B43', '6C5B47', '604E3E', '524C46')]
    for i in range(60): q = r.uniform(.03, .075); s.rock(r.uniform(0, T), r.uniform(0, T), q * r.uniform(1, 1.5), q, .06, pal[r.integers(6)] * r.uniform(.8, 1.05), 6, .24, None, .12)
    rc = lin('6A4A33')
    for i in range(8):
        t = r.uniform(-2.7, -.4); pts = [(r.uniform(0, T), r.uniform(0, T))]; w = r.uniform(.045, .10)
        for _ in range(6): pts.append((pts[-1][0] + math.cos(t + r.uniform(-.8, .8)) * .42, pts[-1][1] + math.sin(t + r.uniform(-.8, .8)) * .42))
        s.root(pts, w, w * .25, rc * r.uniform(.85, 1.15), .34)
        for _ in range(2): p = pts[r.integers(1, 5)]; e = t + r.choice((-1, 1)) * r.uniform(.6, 1.2); s.root([p, (p[0] + math.cos(e) * .25, p[1] + math.sin(e) * .25), (p[0] + math.cos(e + .5) * .5, p[1] + math.sin(e + .5) * .5)], w * .5, w * .15, rc * r.uniform(.8, 1.1), .33)
    scatter(s, ((8, .38, .60), (11, .20, .34), (15, .10, .16)), 1.0, (.58, .85), .20, lambda q: .12 + q * .42, pal, .07, .5)
    st = s.own == 1; s.c = np.where(st[..., None], s.c * (1 + facet(34, 34, 77) * .22)[..., None], s.c); finish('dirt', s.h + np.where(st, facet(30, 30, 78) * .035, 0), s.c, 'D9C3A0', .34, .34, .80, seed=1)

def rock():
    """Slate: heavy slabs in tilted beds, split by joints, every slab hewn in a few planes. Stains, no fine streaks."""
    a = Cells(5, 11, 40, .20, 2.6, 1.0, 4); b = Cells(13, 26, 50, .10, 2.0, .9, 5); c0 = facet(9, 15, 61); c1 = facet(26, 36, 62); face = a.rnd(.14, .42) + a.dx * a.rnd(-.12, .12) + a.dy * a.rnd(-.34, .10)
    h = face + c0 * .22 + c1 * .055 - b.rnd(0, .09) * b.some(.55); h = smin(h, a.edge * 3.4 - .01 + c1 * .16 + a.rnd(0, .10), .05); split = ss(.018, .0, b.edge) * b.some(.10); h = h - split * .05
    c = a.pick(('5B606C', '4F545F', '686A72', '494D59', '5E5A61', '717580')) * a.rnd(.86, 1.16)[..., None]; c = c * (1 + c0 * .30 + c1 * .22)[..., None] * b.rnd(.92, 1.08)[..., None]; c = m3(c, lin('6B5547'), .42 * ss(.56, .74, fbm(4, 6, 95, 3))); c = m3(c, lin('7C8070'), .35 * ss(.58, .72, fbm(6, 6, 97, 3)) * ss(.2, .4, h)); c = m3(c, lin('2E3038'), .7 * split)
    finish('rock', h, c, 'C0C8D8', .55, .40, .95, warm=.02, seed=2)

def brick():
    """Old keep masonry: uneven courses of hewn blocks with soft fat edges, knocked-off corners, crumbled lime between them."""
    grit = Cells(90, 90, 6); s = Sculpt(.115 + facet(30, 30, 7) * .06 + np.minimum(grit.rnd(.02, .04), grit.edge * .5), 0, 23); s.c[:] = lin('8C7E6B') * grit.rnd(.90, 1.08)[..., None]; r = s.rng; pal = [lin(x) for x in ('8E5F4B', '7D5344', '9A6E53', '86654F', '6E5046', 'A07B5E', '7C6A5E', '93553F')]
    c1 = facet(24, 24, 24); c2 = facet(60, 60, 25); rows = 13; e = np.cumsum(r.uniform(.8, 1.25, rows)); e = np.concatenate([[0], e / e[-1]]) * T
    for i in range(rows):
        k = int(r.integers(7, 10)); w = r.uniform(.65, 1.35, k); cx = np.concatenate([[0], np.cumsum(w) / w.sum()]) * T + r.uniform(0, 1)
        for j in range(k):
            hw, hh = (cx[j + 1] - cx[j]) / 2 - .024, (e[i + 1] - e[i]) / 2 - .022; ix, dx, dy = patch((cx[j] + cx[j + 1]) / 2, (e[i] + e[i + 1]) / 2, max(hw, hh) + .02); cc = c1[ix]; x, y = dx + cc * .035, dy - cc * .03
            rad = .07; qx, qy = np.abs(x) - (hw - rad), np.abs(y) - (hh - rad); d = rad - (np.sqrt(np.maximum(qx, 0) ** 2 + np.maximum(qy, 0) ** 2) + np.minimum(np.maximum(qx, qy), 0)); top = r.uniform(.17, .27) + dx * r.uniform(-.09, .09) + dy * r.uniform(-.16, .10); h = smin(top + cc * .035, d * 3.4, .05); tone = np.ones_like(h)
            for sx in (-1, 1):
                for sy in (-1, 1):
                    if r.random() < .42: q = ((hw + hh) * r.uniform(.74, .95) - (sx * dx + sy * dy)) * r.uniform(1.0, 2.4) + cc * .05; tone = np.where(q < h, 1.10, tone); h = smin(h, q, .02)
            for _ in range(2): t = r.uniform(0, 6.28); q = top + (r.uniform(.05, .45) - (dx * math.cos(t) + dy * math.sin(t))) * r.uniform(.12, .34); tone = np.where(q < h, tone * r.uniform(.90, 1.10), tone); h = smin(h, q, .012)
            if r.random() < .05: h = h * .4 - .01; tone = tone * .8
            s.put(ix, np.where(d > 0, h, -9), pal[r.integers(8)] * r.uniform(.84, 1.14) * (tone * (1 + cc * .20 + c2[ix] * .12))[..., None], 1)
    crack = 0
    for i in range(3): p = U if i % 2 == 0 else V; w = np.abs((p + (fbm(5, 5, 300 + i, 4) - .5) * .16 - r.random() + .5) % 1.0 - .5); crack = np.maximum(crack, ss(.0032, .0008, w) * ss(.40, .54, vnoise(5, 5, 320 + i)))
    pit = Cells(46, 46, 26, .02); hole = pit.some(.10) * ss(.045, .075, pit.edge) * s.own; h = s.h - crack * .16 - hole * .018 + c2 * .012 * s.own; c = m3(s.c, lin('2A201D'), crack * .8) * (1 - .22 * hole)[..., None]
    c = m3(c, lin('5F6B38'), .60 * ss(.52, .70, fbm(4, 4, 340, 3)) * ss(.19, .10, h)); c = m3(c, lin('4A3E38'), .42 * ss(.54, .78, fbm(3, 5, 350, 3))); c = m3(c, lin('C2AE92'), .20 * ss(.60, .78, fbm(5, 4, 360, 3)) * s.own); finish('brick', h, c, 'E6CBA6', .50, .34, .82, seed=3)

def planks(seed, rows, pal, H0=.14):
    r = np.random.default_rng(seed); h = np.full((N, N), .0, F32); c = np.empty((N, N, 3), F32); c[:] = lin('1E1511'); e = np.cumsum(r.uniform(.85, 1.2, rows)); e = np.concatenate([[0], e / e[-1]]); mid = []
    for i in range(rows):
        t = (V - e[i]) / (e[i + 1] - e[i]); ys = np.where(((t >= 0) & (t < 1)).any(1))[0]; sl = slice(ys[0], ys[-1] + 1); u, v, tt = U[sl], V[sl], t[sl]; m0 = (tt >= 0) & (tt < 1); H = (e[i + 1] - e[i]) * T; off = r.random(); k = int(r.integers(2, 4)); cut = (np.arange(k) + r.uniform(-.2, .2, k)) / k; mid.append((e[i] + e[i + 1]) / 2 * T)
        for j in range(k):
            L = (cut[(j + 1) % k] - cut[j]) % 1 or 1; q = ((u + off - cut[j]) % 1.0) / L; m = m0 & (q < 1); W = L * T; kx, ky = r.uniform(.15, .85), r.uniform(.3, .7); ox, oy = (q - kx) * W, (tt - ky) * H; dk = np.sqrt((ox * .55) ** 2 + (oy * 1.5) ** 2)
            wv = (vnoise(3, 6, 600 + i * 5 + j, u, v) - .5) * .30 + (vnoise(9, 11, 640 + i * 5 + j, u, v) - .5) * .06; f = oy + wv * H * .5; f = np.sign(f) * np.sqrt(f * f + .055 * np.exp(-dk * 7)); g = f * r.uniform(17, 24) + r.random() * 9      # growth rings run round the knot
            ring = np.abs((g % 1) - .38) / np.where((g % 1) > .38, .62, .38); rt = r.random(64).astype(F32)[np.floor(g).astype(int) % 64]; gr = ss(1.0, .35, ring); fine = vnoise(7, 260, 700 + i * 3 + j, u, v + wv * .05); split = ss(.035, .008, np.abs(oy + wv * .3 - r.uniform(-.15, .15) * H)) * ss(.40, .62, vnoise(4, 3, 710 + i * 3 + j, u, v))
            d = np.minimum(np.minimum(q, 1 - q) * W, np.minimum(tt, 1 - tt) * H) - -.002 - .022 * vnoise(22, 30, 720 + i, u, v); top = H0 + r.uniform(-.03, .05) + (tt - .5) * r.uniform(-.09, .09) + gr * .018 * (.4 + rt) + (fine - .5) * .010; f = smin(top, d * 3.6, .04) - split * .07 - .03 * np.exp(-(dk * 11) ** 2)
            cc = pal[r.integers(len(pal))] * r.uniform(.88, 1.14) * (.74 + .34 * gr * (.5 + .8 * rt) + .16 * (fine - .5))[..., None]; cc = m3(cc, lin('3A2618'), np.exp(-(dk * 9) ** 2) * .85 + split * .8); cc = m3(cc, lin('A59A86') * (.75 + .3 * gr)[..., None], .32 * ss(.50, .72, fbm(3, 5, 730 + i, 2, .5, u, v)))     # sun-bleached
            h[sl] = np.where(m, f, h[sl]); c[sl] = np.where(m[..., None], cc, c[sl])
    return h, c, mid, r
def wood():
    """Hewn oak: heavy planks whose rings flow round the knots, held by forged straps."""
    h, c, mid, r = planks(41, 14, [lin(x) for x in ('8C623D', '7A5536', '9A7048', '6E5139', '84684C', '9E7B53')]); s = Sculpt(h, 0); s.c[:] = c; s.rng = r; ch = facet(26, 26, 801)
    for x in (.16, .66):
        d = np.abs(U - x) * T + ch * .02; f = np.where(d < .16, smin(.24 + ch * .03, (.155 - d) * 2.6 + .10, .03), -9); m = f > s.h; s.h = np.where(m, f, s.h); s.c = np.where(m[..., None], m3(np.broadcast_to(lin('3C434A'), (N, N, 3)), lin('6E4128'), .8 * ss(.5, .68, fbm(10, 14, 810, 3))) * (1 + ch * .5)[..., None], s.c)
        for y in mid: s.rock(x * T, y, .070, .070, .10, lin('6A737C'), 6, .25, r.uniform(-.2, .2), .16)
    finish('wood', s.h, s.c, 'E6CB9E', .42, .30, .95, seed=4)

def metal():
    """Black iron plates in raised frames, hammered flat in planes, with fat rivets, bare edges and rust running down from them."""
    s = Sculpt(np.full((N, N), .02), lin('1C1B1D'), 51); r = s.rng; ham = facet(30, 30, 901) * .6 + facet(13, 13, 902) * .4; rows = 8; k = 4; pit = facet(80, 80, 903); riv = []
    for i in range(rows):
        for j in range(k):
            hw, hh = T / k / 2 - .024, T / rows / 2 - .024; X0, Y0 = (j + .5 + (i % 2) * .5) / k * T, (i + .5) / rows * T; ix, dx, dy = patch(X0, Y0, hw + .02); d = np.minimum(hw - np.abs(dx), hh - np.abs(dy)); d = np.minimum(d, (hw + hh - .12 - np.abs(dx) - np.abs(dy)) * .72)
            lift = r.uniform(.13, .17); frame = smin(lift + ham[ix] * .012, d * 2.0, .035); inner = lift - .075 + ham[ix] * .060 + dx * r.uniform(-.03, .03) + dy * r.uniform(-.05, .05); f = np.where(d > .20, np.minimum(frame, np.maximum(inner, lift - (d - .20) * 2.4)), frame); s.put(ix, np.where(d > 0, f, -9), lin(['4A525B', '424951', '525A63', '474C52'][r.integers(4)]) * r.uniform(.9, 1.1) * (1 + ham[ix] * .35)[..., None], 1)
            for qx in np.linspace(-hw + .115, hw - .115, 4):
                for qy in (-hh + .115, hh - .115): ix, dx, dy = patch(X0 + qx, Y0 + qy, .075); q = np.sqrt(dx * dx + dy * dy) / .066; s.put(ix, np.where(q < 1, lift + .069 * np.sqrt(np.clip(1 - q * q, 0, 1)), -9), lin('6E7883'), 2); riv.append((X0 + qx, Y0 + qy))
    h, c = s.h + pit * .006, s.c; run = np.zeros((N, N), F32)
    for x, y in riv: L = r.uniform(.05, .38); ix, dx, dy = patch(x, y - L / 2, L / 2 + .06); run[ix] = np.maximum(run[ix], ss(.045, .0, np.abs(dx + .01 * np.sin(dy * 30))) * ss(-L / 2, L / 2, dy) * (dy < L / 2) * r.uniform(.3, 1))      # rust runs down from the rivets
    low = np.clip((blur(h, 5) - h) * 12, 0, 1); rust = ss(.46, .72, fbm(5, 7, 910, 4) * .8 + low * .45); c = m3(c, lin('7A4428') * (1 + pit * .7)[..., None], np.clip(rust * .60 + run * .50, 0, .85)); c = m3(c, lin('9A5B34'), .35 * ss(.60, .75, fbm(9, 9, 921, 3)) * rust)
    finish('metal', h, c, 'C2D0DC', .75, .34, .9, warm=.03, seed=5)

def foam():
    """Mine-sealing foam that has crusted over: swollen lumps, burst bubbles, dust in the folds."""
    s = Sculpt(fbm(14, 14, 62, 2) * .05, lin('6A614C'), 61); r = s.rng; pal = [lin(x) for x in ('B5A57B', 'A59773', 'BFAD80', '9A8E74', 'AD9A68')]
    for n, lo, hi in ((60, .55, .85), (110, .3, .5), (170, .14, .26)):
        for i in range(n): q = r.uniform(lo, hi); ix, dx, dy = patch(r.uniform(0, T), r.uniform(0, T), q * 1.2); a = r.uniform(0, 6.28); sq = r.uniform(.7, 1); x, y = dx * math.cos(a) + dy * math.sin(a), (dy * math.cos(a) - dx * math.sin(a)) / sq; d = np.sqrt(x * x + y * y) / q; s.put(ix, np.where(d < 1, np.sqrt(np.clip(1 - d * d, 0, 1)) * (.10 + q * .22) + r.uniform(0, .09), -9), pal[r.integers(5)] * r.uniform(.88, 1.1))
    h = s.h + facet(30, 30, 63) * .05; c = s.c
    for i in range(330): q = r.uniform(.025, .085) * (1.5 if i % 9 == 0 else 1); ix, dx, dy = patch(r.uniform(0, T), r.uniform(0, T), q * 1.7); d = np.sqrt(dx * dx + dy * dy) / q; h[ix] += -.05 * ss(1.0, .3, d) + .022 * np.exp(-((d - 1.15) * 4) ** 2); c[ix] *= (1 - .35 * ss(1, .6, d))[..., None]
    c = m3(c, lin('7B7466'), .5 * ss(.48, .72, fbm(5, 5, 68, 3))); finish('foam', h, c, 'E0D2AC', .40, .36, .9, seed=6)

def moss():
    """Meadow skin: tufts of broad soft blades that fall over each other like fur, with clover and a few dry patches."""
    s = Sculpt(.05 + fbm(9, 9, 1001, 3) * .10, 0, 1000); r = s.rng; s.c[:] = lin('3A4B1E'); pal = [lin(x) for x in ('5F7F2C', '729236', '4F7026', '86A044', '668732')]; dry = ss(.58, .76, fbm(4, 4, 1003, 2)); young = lin('A7A94E'); straw = lin('B9A256')
    for cx, cy in dots(17, 19, 1002):
        z0 = r.uniform(.04, .20); lean = r.normal(0, .35); tone = r.uniform(.80, 1.16); hue = r.uniform(0, 1)
        for i in range(60):
            x, y = cx + r.normal(0, .17), cy + r.normal(0, .13); q = int((T - y) * PX) % N, int(x * PX) % N; L = r.uniform(.16, .34); a = 1.5708 + lean + (x - cx) * -2.2 + r.normal(0, .25); w = r.uniform(.014, .027); ix, dx, dy = patch(x, y, L * .62); u = (dx * math.cos(a) + dy * math.sin(a)) / L + .5; b = r.uniform(-.35, .35) * L
            v = (-dx * math.sin(a) + dy * math.cos(a)) + b * (u - .5) ** 2 * 2; ww = w * np.sqrt(np.clip(np.where(u < .3, .55 + u * 1.5, (1 - u) / .7), 0, 1)); d = np.abs(v) / np.maximum(ww, 1e-4); m = (u > 0) & (u < 1) & (d < 1); c = mix(pal[r.integers(5)], young, hue * .35) * tone * r.uniform(.86, 1.14); c = mix(c, straw, .7) if r.random() < dry[q] * .55 else c
            s.put(ix, np.where(m, z0 + .11 * u - .03 * d + r.uniform(0, .03), -9), c * ((.48 + .72 * np.clip(u, 0, 1)) * np.where(v > 0, 1.05, .90))[..., None])
    for i in range(110):
        x, y, q, a = r.uniform(0, T), r.uniform(0, T), r.uniform(.034, .055), r.uniform(0, 6.28); c = lin('5E8436') * r.uniform(.85, 1.15); z = r.uniform(.26, .33)
        for k in range(3): ix, dx, dy = patch(x + math.cos(a + k * 2.094) * q, y + math.sin(a + k * 2.094) * q, q * 1.1); d = np.sqrt(dx * dx + dy * dy) / q; s.put(ix, np.where(d < 1, z - .03 * d * d, -9), c * (1.1 - .30 * np.exp(-((d - .5) * 6) ** 2))[..., None])
    finish('moss', s.h, s.c, 'E0E08C', .10, .16, .80, warm=.0, seed=7, gain=1.25)

def bark():
    """Old oak bark, running upwards: long plates split by winding cracks, cut in planes, moss in the shade."""
    a = Cells(17, 6, 1100, .14, .34, .8, 5); b = Cells(34, 17, 1110, .06, .5, .9, 9); c1 = facet(40, 14, 1121); c2 = facet(70, 40, 1122); h = smin(a.rnd(.10, .22) + a.dx * a.rnd(-.5, .5) + c1 * .09 - b.some(.4) * .03, a.edge * 1.5, .04); h = smin(h, b.edge * 1.6 + b.rnd(.05, .14), .02) + c2 * .015
    c = a.pick(('7A6350', '6C5646', '866D56', '5F4D40', '78685A')) * (a.rnd(.88, 1.12) * b.rnd(.88, 1.12) * (1 + c1 * .30 + c2 * .15))[..., None]; c = m3(c, lin('8F8C78'), .45 * ss(.55, .72, fbm(5, 4, 1130, 3)) * ss(.05, .12, h)); c = m3(c, lin('6B7A3A'), .55 * ss(.60, .74, fbm(4, 3, 1131, 3))); finish('bark', h, c, 'DCC8A8', .45, .34, 1.0, seed=8)

def path():
    """Trodden mine floor seen from above: packed grit, sunk flat stones, pebbles, a few chips."""
    a = Cells(20, 20, 1200, .08); g = Cells(84, 84, 1210); h = smin(a.rnd(.02, .08) + facet(16, 16, 1221) * .05, a.edge * .5 + .02, .03) + np.minimum(g.rnd(-.012, .022), g.edge * .6) * g.some(.6); s = Sculpt(h, 0, 1201); s.c[:] = m3(lin('8A7A66'), lin('A3917A'), ss(.35, .65, fbm(5, 5, 1222, 3))) * (a.rnd(.88, 1.1) * g.rnd(.88, 1.12))[..., None]
    scatter(s, ((16, .34, .56), (30, .17, .30), (60, .07, .14), (160, .025, .055)), .92, (.65, .9), .03, lambda q: .10 + min(q, .2) * .22, [lin(x) for x in ('9C9080', '8A8178', 'AA9A84', '7E7A78', '94836E')], .10)
    st = s.own == 1; s.c = np.where(st[..., None], s.c * (1 + facet(30, 30, 1223) * .25)[..., None], s.c); finish('path', s.h + np.where(st, facet(26, 26, 1224) * .03, 0), s.c, 'E4D8C0', .40, .26, .85, seed=9)

def trim():
    """Four strips for beams and small props, each a quarter of the tile high and seamless on its own: split timber, forged iron, old bone, twisted rope. From bottom to top."""
    W = (V * 4) % 1; row = np.minimum(np.floor(V * 4), 3).astype(int); h = np.zeros((N, N), F32); c = np.zeros((N, N, 3), F32); n4 = lambda fx, fy, sd, dv=0: vnoise(fx, fy, sd, U, (W + dv) % 1)
    wv = (n4(3, 2, 1301) - .5) * .22 + (n4(9, 3, 1302) - .5) * .05; g = (W + wv) * 11; fr = g % 1; rt = np.random.default_rng(1303).random(11).astype(F32)[np.floor(g).astype(int) % 11]; ring = ss(1.0, .3, np.abs(fr - .38) / np.where(fr > .38, .62, .38)); fine = n4(10, 60, 1304, wv); split = ss(.05, .012, np.abs(((W + wv + .13) * 3) % 1 - .5) / 3) * ss(.46, .66, n4(6, 3, 1305)); hew = n4(14, 3, 1306)
    ht = .12 + ring * .026 * (.4 + rt) + (fine - .5) * .016 + hew * .05 - split * .10; ct = m3(lin('8E7256'), lin('B39470'), ring * (.4 + .6 * rt)) * (.80 + .28 * hew + .22 * (fine - .5))[..., None]; ct = m3(ct, lin('3C2C20'), split * .85); ct = m3(ct, lin('A8A090'), .45 * ss(.5, .8, n4(4, 2, 1307)))
    d = n4(22, 6, 1311) * .6 + n4(46, 12, 1312) * .4; sk = lambda fx, fy, sd, m: vnoise(fx, fy, sd, U, (W + U * m) % 1); d = d * .5 + sk(20, 6, 1316, 5) * .5; pit = ss(.60, .74, (n4(60, 16, 1313) + sk(56, 15, 1317, 9) + sk(60, 16, 1318, -7)) / 3); hi = .1 + d * .06 - pit * .012; ci = m3(lin('6E7780'), lin('8C959D'), d) * (1 - .25 * pit)[..., None]; ci = m3(ci, lin('96603C'), .75 * ss(.52, .72, n4(7, 2, 1314) * .7 + n4(24, 6, 1315) * .3))
    b = n4(8, 2, 1321) * .6 + n4(20, 5, 1322) * .4; por = ss(.60, .72, (n4(64, 16, 1323) + sk(60, 16, 1328, 8) + sk(64, 15, 1329, -9)) / 3) * ss(.35, .6, n4(6, 2, 1324)); crk = ss(.016, .004, np.abs(n4(5, 3, 1325) - .5)) * ss(.5, .6, n4(7, 3, 1326)); hb = .1 + b * .06 - por * .016 - crk * .05; cb = m3(lin('A39878'), lin('C9BE9E'), b) * (1 - .35 * por)[..., None]; cb = m3(cb, lin('5E4C38'), crk * .8 + .35 * ss(.55, .8, n4(5, 2, 1327)))
    q = (U * 20 + W * 3) % 1; tw = np.sqrt(np.clip(1 - (2 * q - 1) ** 2, 0, 1)); fib = n4(40, 40, 1331, U * 5 % 1); hr = tw * .10 + (fib - .5) * .02; cr = m3(lin('6E5C40'), lin('B79F74'), tw) * (.75 + .5 * fib)[..., None]
    for k, (a, e) in enumerate(((ht, ct), (hi, ci), (hb, cb), (hr, cr))): m = row == k; h = np.where(m, a, h); c = np.where(m[..., None], e, c)
    finish('trim', h, c, 'E8DCC4', .35, .30, .8, warm=.02, seed=10, var=.0)

def leaves():
    """Sprigs for the crowns, in greys so that the model gives the colour: oak, beech, ivy, a thin twig. Alpha is the cut-out."""
    M = 2048; C = M // 2; r = np.random.default_rng(1400); rgb = np.full((M, M, 3), .5, F32); al = np.zeros((M, M), F32)
    def leaf(cx, cy, a, L, kind, tone, k0):
        R0 = int(L * 1.15); x0, y0 = int(cx), int(cy); ys, xs = np.mgrid[max(0, y0 - R0):min(M, y0 + R0), max(0, x0 - R0):min(M, x0 + R0)]; dx = (xs - cx) / L; dy = -(ys - cy) / L; s = dx * math.cos(a) + dy * math.sin(a); t = -dx * math.sin(a) + dy * math.cos(a); t = t - .10 * bendy * np.sin(np.clip(s, 0, 1) * 3.0); q = np.clip(s, 0, 1)
        if kind == 0: w = .30 * np.sin(np.pi * q ** .80) ** .7 * (1 + .30 * np.cos(q * 6.2832 * 3.4 - 1.6)) * (.75 + .5 * q)
        elif kind == 1: w = .27 * np.sin(np.pi * q ** .78) ** .95 * (1 + .05 * np.abs((q * 13) % 1 - .5))
        else: th = np.arctan2(t, s - .30); rr = np.sqrt((s - .30) ** 2 + t * t); lobe = np.maximum.reduce([np.exp(-((np.angle(np.exp(1j * (th - o))) / .42) ** 2)) * z for o, z in ((0, .68), (1.15, .46), (-1.15, .46), (2.3, .34), (-2.3, .34))]); w = None; sd = (.15 + lobe * .95) * .95 - rr
        if w is not None: sd = np.where((s > 0) & (s < 1), w - np.abs(t), -.2)
        m = np.clip(sd * L / 1.5 + .5, 0, 1); stem = ((s > -.16) & (s <= .04) & (np.abs(t) < .012)).astype(F32); m = np.maximum(m, stem); ix = (slice(ys[0, 0], ys[-1, 0] + 1), slice(xs[0, 0], xs[0, -1] + 1)); o = int(L * .045); sh = np.roll(np.clip(sd * 9 + .55, 0, 1), (o, o // 2), (0, 1)); rgb[ix] *= (1 - .50 * sh * al[ix])[..., None]      # shade on the leaves below
        rib = ss(.016, .004, np.abs(t)); vein = np.abs(((s - np.abs(t) * .9) * (7 if kind < 2 else 5)) % 1 - .5); vv = ss(.44, .50, vein); fold = np.where(t > 0, 1.10, .86); v = (.60 + .30 * q) * fold * (1 + .20 * np.clip(.12 - sd, 0, .12) / .12) * (1 + .16 * vv) * (1 + .35 * rib * (s > .03)) * np.where(s < .03, .55, 1) * tone * (1 + .10 * np.sin(vein * 6.28 + s * 3)); hue = np.stack([v * (1 + k0), v, v * (1 - k0 * .8)], -1)
        rgb[ix] = np.where((m > .02)[..., None], mix(rgb[ix], hue, np.maximum(m, (al[ix] < .02))[..., None]), rgb[ix]); al[ix] = np.maximum(al[ix], m)
    bendy = 0
    for cell, (kind, n, lo, hi) in enumerate(((0, 13, .30, .40), (1, 17, .27, .37), (2, 11, .30, .40), (1, 7, .24, .32))):
        ox, oy = (cell % 2) * C, M - C - (cell // 2) * C; P = lambda t: (ox + C * (.5 + .05 * math.sin(t * 4 + cell)), oy + C * (.95 - .74 * t)); jobs = []
        for i in range(60): t = i / 59 * .92; x, y = P(t); ww = C * .010 * (1.3 - t); ys, xs = np.mgrid[int(y - ww * 2):int(y + ww * 2) + 1, int(x - ww * 2):int(x + ww * 2) + 1]; m = (xs - x) ** 2 + (ys - y) ** 2 < ww * ww; ys, xs = np.clip(ys, 0, M - 1), np.clip(xs, 0, M - 1); rgb[ys[m], xs[m]] = (.34, .27, .20); al[ys[m], xs[m]] = 1
        for i in range(n): t = i / (n - 1); side = 1 if i % 2 else -1; jobs.append((.10 + .84 * t if cell != 3 else .2 + .75 * t, side * (1.25 - .95 * t) * r.uniform(.8, 1.15), r.uniform(lo, hi) * (1.02 - .22 * t)))
        for i in range(n // 3): jobs.append((r.uniform(.25, .8), r.uniform(-1.0, 1.0), r.uniform(lo, hi) * .8))
        for t, a, L in jobs:
            x, y = P(t); bendy = r.uniform(-1, 1); ang = math.pi / 2 - a; L = L * C; ex, ey = x + math.cos(ang) * L, y - math.sin(ang) * L; mg = C * .03; L *= min(1, (ex - x) and max(.3, min(1, (ox + C - mg - x) / (ex - x) if ex > ox + C - mg else 1, (ox + mg - x) / (ex - x) if ex < ox + mg else 1))); L *= min(1, max(.3, (y - oy - mg) / max(1, y - ey)) if ey < oy + mg else 1); leaf(x, y, ang, L, kind, r.uniform(.78, 1.16), r.uniform(-.07, .13))
    f = lambda a: a.reshape(M // 2, 2, M // 2, 2, -1).mean((1, 3)); A = f(al)[..., 0]; col = f(rgb * al[..., None]) / np.maximum(f(al), 1e-3); w = (A > .3).astype(F32); acc = col * w[..., None]                # spread the colour outwards, so far-away pictures get no pale rims
    from scipy.ndimage import gaussian_filter as gf
    for k in (2, 6, 18, 50): b = np.stack([gf(acc[..., i], k) for i in range(3)], -1) / np.maximum(gf(w, k), 1e-5)[..., None]; g = (w == 0) & (gf(w, k) > 1e-3); col = np.where(g[..., None], b, col); acc = np.where(g[..., None], b, acc); w = np.maximum(w, g)
    a = (np.clip(np.concatenate([col, A[..., None]], -1), 0, 1) * 255 + .5).astype(np.uint8); S = M // 2; raw = b''.join(b'\0' + a[y].tobytes() for y in range(S)); c = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
    f = os.environ.get('OUT') or os.path.join(OUT, '..', 'Resources', 'Art'); open(os.path.join(f, 'Leaves.png'), 'wb').write(b'\x89PNG\r\n\x1a\n' + c(b'IHDR', struct.pack('>IIBBBBB', S, S, 8, 6, 0, 0, 0)) + c(b'IDAT', zlib.compress(raw, 9)) + c(b'IEND', b'')); print('TEX leaves', [round(float(A[(1 - k // 2) * S // 2:(2 - k // 2) * S // 2, (k % 2) * S // 2:(k % 2 + 1) * S // 2].mean()), 2) for k in range(4)], flush=True)

if __name__ == '__main__':
    todo = [a for a in sys.argv[1:] if not a.startswith('-')]
    for f in (dirt, rock, brick, wood, metal, foam, moss, bark, path, trim, leaves):
        if not todo or f.__name__ in todo: f()

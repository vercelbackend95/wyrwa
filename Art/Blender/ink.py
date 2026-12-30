# Draws Blender parts in the ink style of the game (Toon.shader with _Ink = 1) on the processor: same light ramp, rims and contour.
# usage: ink.py "a.blend,b.blend" out.png "key=val,..."      needs moderngl with EGL. Parts are cached beside the .blend files as .npz
import sys, os, math, numpy as np
FR = '''#version 330
in vec3 ws; in vec3 nn; in vec4 col; in vec2 mt; in vec4 sh; in vec3 pt; out vec4 o; uniform sampler2D paint; uniform vec3 eye, key, front, up; uniform sampler2DShadow sm; uniform vec3 rimc, warm; uniform float rimk; uniform int flat_;
vec3 dec(vec3 c){ return c * (c * (c * .305306011 + .682171111) + .012522878); }
void main(){
  vec3 n = normalize(nn), v = normalize(eye - ws); vec3 c = dec(col.rgb); float metal = clamp(mt.y, 0, 1) * step(mt.y, 1.2), glow = max(0, mt.y - 2), rough = clamp(mt.x - 2, 0, 1);
  float s = 0; vec3 q = sh.xyz / sh.w; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) s += texture(sm, vec3(q.xy + vec2(i, j) / 1500., q.z - .0018)); s /= 9;
  // three painted tones with soft edges, shadows towards plum
  float d = dot(n, key) * .5 + .5; d = min(d, mix(.40, 1, s)); float a = smoothstep(.34, .50, d), b = smoothstep(.68, .82, d);
  vec3 r = c * mix(vec3(.62, .52, .62), vec3(1), smoothstep(-.75, .25, n.z)) * mix(vec3(.30, .19, .27), mix(vec3(.68, .54, .60), vec3(1.24, 1.16, 1.08), b), a);
  r = mix(r, dec(texture(paint, pt.xy).rgb) * mix(vec3(.34, .20, .32), vec3(1), col.a) * mix(vec3(.74, .62, .70), vec3(1.04), s) * mix(.80, 1.06, smoothstep(.15, .75, dot(n, key) * .5 + .5)), pt.z);
  float ndv = clamp(dot(n, v), 0, 1); vec3 h = normalize(key + v); float hs = dot(n, h);
  r += c * metal * (smoothstep(.93, .965, hs) * .30 + smoothstep(.60, .9, n.z) * .12) * mix(.35, 1, s);               // planes of iron that catch the light
  r += vec3(1, .93, .88) * (1 - metal) * smoothstep(.30 + rough * .5, .0, 1 - pow(max(hs, 0), 60)) * (1 - rough) * .55 * s * (1 - .9 * pt.z);                          // wet and polished things
  float fr = 1 - ndv; float w = smoothstep(.56 - metal * .12, .74 - metal * .10, fr * (.10 + 1.0 * clamp(dot(n, front), 0, 1))) , k = smoothstep(.44, .58, fr * (.25 + .80 * clamp(dot(n, up), 0, 1)));
  r += warm * (c * 1.4 + .30) * w * 1.7 * rimk * step(-.25, mt.y) * (1 - .55 * pt.z) + rimc * (c * .8 + .20 + metal * .25) * k * rimk * (1 - .35 * pt.z);
  r = mix(r, c * (1 + glow * .35), clamp(glow, 0, 1)); o = vec4(pow(max(r, 0), vec3(1 / 2.2)), 1); }'''
VX = '''#version 330
in vec3 p; in vec3 n; in vec4 c; in vec2 u; in vec2 l; out vec3 ws; out vec3 nn; out vec4 col; out vec2 mt; out vec4 sh; in vec2 q; out vec3 pt; uniform mat4 vp, lp;
void main(){ ws = p; nn = n; col = c; mt = u; pt = vec3(q, clamp(l.y, 0, 1)); sh = lp * vec4(p, 1); gl_Position = vp * vec4(p, 1); }'''
OV = '''#version 330
in vec3 p; in vec3 n; in vec4 c; in vec2 l; out vec3 oc; uniform mat4 vp; uniform float line;
void main(){ gl_Position = l.x < .05 ? vec4(2, 2, 2, 1) : vp * vec4(p + n * line * l.x, 1); vec3 k = pow(c.rgb, vec3(2.2)); oc = mix(vec3(.0060, .0030, .0050), k * .06, .35); }'''
OF = '''#version 330
in vec3 oc; out vec4 o; void main(){ o = vec4(pow(oc, vec3(1 / 2.2)), 1); }'''
SV = '''#version 330
in vec3 p; uniform mat4 lp; void main(){ gl_Position = lp * vec4(p, 1); }'''
def load(src):
    parts = {}
    for one in src.split(','):
        z = one[:-6] + '.npz'
        if not os.path.exists(z) or os.path.getmtime(z) < os.path.getmtime(one):
            import bpy
            bpy.ops.wm.read_factory_settings(use_empty=True)
            with bpy.data.libraries.load(one) as (s, d): d.objects = list(s.objects)
            D = {}
            for o in d.objects:
                if not o or o.type != 'MESH': continue
                me = o.data; n = len(me.loops); g = lambda a, k, m, f=np.float32: (lambda b: (a.foreach_get(k, b), b.reshape(-1, m))[1])(np.empty(n * m, f)); vi = g(me.loops, 'vertex_index', 1, np.int32)[:, 0]; co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', co); no = np.empty(n * 3, np.float32); me.corner_normals.foreach_get('vector', no)
                D[o.name] = np.concatenate([co.reshape(-1, 3)[vi], no.reshape(-1, 3), g(me.color_attributes['Col'].data, 'color', 4), g(me.uv_layers['Mat'].data, 'uv', 2), g(me.uv_layers['Line'].data, 'uv', 2)], 1)
            np.savez(z, **D)
        with np.load(z) as f: parts.update({k: f[k] for k in f.files})
    import grok_trace as tr; out = tr.trace(parts) if set(n for n, *_ in tr.WHO) <= set(parts) and not os.environ.get('BARE') else {}
    for k, a in parts.items(): parts[k] = np.concatenate([a, np.zeros((len(a), 2), np.float32)], 1)
    for k, t in out.items(): a = parts[k]; a[:, 13], a[:, 9], a[:, 14:16] = t[:, 2], np.where(t[:, 2] > 0, t[:, 3], 1), t[:, :2]
    return parts
def R(rx=0, ry=0, rz=0):
    from numpy import cos, sin
    X = np.array([[1, 0, 0], [0, cos(rx), -sin(rx)], [0, sin(rx), cos(rx)]]); Y = np.array([[cos(ry), 0, sin(ry)], [0, 1, 0], [-sin(ry), 0, cos(ry)]]); Z = np.array([[cos(rz), -sin(rz), 0], [sin(rz), cos(rz), 0], [0, 0, 1]]); return Z @ Y @ X
unit = lambda v: np.asarray(v, float) / np.linalg.norm(v)
def hang(z, x=(1, 0, 0)):
    k = -unit(z); f = np.array(x, float); f = unit(f - k * (f @ k)); return np.stack([f, np.cross(k, f), k], 1)
def two(a, c, l1, l2, pole):
    a, c, pole = [np.array(v, float) for v in (a, c, pole)]; d = c - a; L = min(max(np.linalg.norm(d), abs(l1 - l2) + .01), l1 + l2 - .002); d = unit(d); x = (l1 * l1 - l2 * l2 + L * L) / (2 * L); p = unit(pole - d * (pole @ d)); return a + d * x + p * math.sqrt(max(0, l1 * l1 - x * x)), a + d * L
class Scene:
    def __init__(s, parts): s.parts, s.V, s.missing = parts, [], set()
    def put(s, n, p, M=None, mir=1, k=1.0, team=(1, 1, 1)):
        """Adds part n at p, turned by the 3x3 matrix M; mir=-1 mirrors left and right."""
        if n not in s.parts: s.missing.add(n); return
        a = s.parts[n].copy(); M = np.eye(3) if M is None else M; S = np.array([1, mir, 1.]); a[:, :3] = (a[:, :3] * S * np.asarray(k)) @ M.T + np.array(p); a[:, 3:6] = (a[:, 3:6] * S) @ M.T; t = np.where(a[:, 13:14] > 0, 1, a[:, 9:10]); a[:, 6:9] *= t + (1 - t) * np.array(team)
        if mir < 0: a = a.reshape(-1, 3, a.shape[1])[:, ::-1].reshape(-1, a.shape[1])
        s.V.append(a.astype('f4'))
    def draw(s, W, H, T, h, az, el, line=.0075, fov=24, ss=2, key=(.10, -.80, .75), rimc=(.62, .74, 1.0), rimk=1.0, front=None, bg=None, flip=1):
        import moderngl; from PIL import Image
        az, el = math.radians(az), math.radians(el); dv = np.array([math.sin(az) * math.cos(el), -math.cos(az) * math.cos(el), math.sin(el)]); dist = h / 2 / math.tan(math.radians(fov) / 2); T = np.array(T, float); eye = T + dv * dist
        def view(e, t): f = unit(t - e); r = unit(np.cross(f, (0, 0, 1))); u = np.cross(r, f); M = np.eye(4); M[0, :3], M[1, :3], M[2, :3] = r, u, -f; M[:3, 3] = -M[:3, :3] @ e; return M
        n, f = dist * .25, dist * 3; q = 1 / math.tan(math.radians(fov) / 2); P = np.array([[q * H / W, 0, 0, 0], [0, q, 0, 0], [0, 0, (f + n) / (n - f), 2 * f * n / (n - f)], [0, 0, -1, 0]]); VP = P @ view(eye, T)
        rt = np.array([math.cos(az), math.sin(az), 0]); K = unit(rt * -.30 * flip + dv * .62 + np.array([0, 0, .72])); K = unit(K); c = np.array([.1, 0, .9]); O = np.diag([1 / 1.8, 1 / 1.8, -1 / 4., 1]); LP = O @ view(c + K * 3, c); LP[2, 3] -= 3 / 4. * 0 + .75 * 0; B = np.diag([.5, .5, .5, 1.]); B[:3, 3] = .5
        ctx = moderngl.create_standalone_context(backend='egl'); a = np.concatenate(s.V); vb = ctx.buffer(a.tobytes()); un = lambda p, k, v: p[k].write(np.asarray(v, 'f4').tobytes()) if k in p else None
        def prog(v, f): return ctx.program(vertex_shader=v, fragment_shader=f)
        def vao(p): names = [('p', 12), ('n', 12), ('c', 16), ('u', 8), ('l', 8), ('q', 8)]; ks = [('3f' if k in 'pn' else '4f' if k == 'c' else '2f') if k in p else f'{b}x' for k, b in names]; return ctx.vertex_array(p, [(vb, ' '.join(ks), *[k for k, _ in names if k in p])])
        z = np.array([[1, 0, 0, 0], [0, 1, 0, 0], [0, 0, 1, 0], [0, 0, 0, 1.]]); L2 = LP.copy(); mid = L2 @ np.array([*c, 1]); L2[2, 3] -= mid[2]
        ctx.enable(moderngl.DEPTH_TEST); dt = ctx.depth_texture((3000, 3000)); fb = ctx.framebuffer(depth_attachment=dt); fb.use(); ctx.viewport = (0, 0, 3000, 3000); fb.clear(depth=1); sp = prog(SV, '#version 330\nvoid main(){}'); un(sp, 'lp', L2.T); vao(sp).render(); dt.compare_func = '<='; dt.filter = (moderngl.LINEAR, moderngl.LINEAR)
        W2, H2 = W * ss, H * ss; ms = ctx.framebuffer([ctx.renderbuffer((W2, H2), 4, samples=4)], ctx.depth_renderbuffer((W2, H2), samples=4)); out = ctx.framebuffer([ctx.renderbuffer((W2, H2), 4)]); ms.use(); ctx.viewport = (0, 0, W2, H2); ms.clear(0, 0, 0, 0, depth=1)
        p = prog(VX, FR); fr = unit(rt * .90 * flip - np.array([0, 0, .35]) + dv * .0) if front is None else unit(front)
        for k, v in dict(vp=VP.T, lp=(B @ L2).T, eye=eye, key=K, front=fr, up=unit(rt * -.55 * flip + np.array([0, 0, .85])), rimc=rimc, warm=(1.0, .42, .07)).items(): un(p, k, v)
        p['rimk'].value = rimk; pi = Image.open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Wyrwa/Resources/Art/Icons/grok_paint.png')).convert('RGB').transpose(Image.FLIP_TOP_BOTTOM); tx = ctx.texture(pi.size, 3, pi.tobytes(), alignment=1); tx.build_mipmaps(); tx.use(1); p['paint'].value = 1; dt.use(0); ctx.disable(moderngl.CULL_FACE); vao(p).render(); o = prog(OV, OF); un(o, 'vp', VP.T); o['line'].value = line; ctx.enable(moderngl.CULL_FACE); ctx.front_face = 'ccw'; ctx.cull_face = 'front'; vao(o).render()
        ctx.copy_framebuffer(out, ms); im = Image.frombytes('RGBA', (W2, H2), out.read(components=4)).transpose(Image.FLIP_TOP_BOTTOM); im = np.asarray(im).astype(np.float32); al = im[..., 3:] / 255; im = im.reshape(H, ss, W, ss, 4); A_ = im[..., 3:4] / 255; rgb = (im[..., :3] * A_).sum((1, 3)) / np.maximum(A_.sum((1, 3)), 1e-4); im = np.concatenate([rgb, A_.mean((1, 3)) * 255], -1); ctx.release(); im = Image.fromarray(im.round().astype(np.uint8), 'RGBA')
        if bg is None: return im
        g = np.linspace(0, 1, H)[:, None, None]; b = np.broadcast_to((np.array(bg[0]) * (1 - g) + np.array(bg[1]) * g), (H, W, 3)); B2 = Image.fromarray(b.astype(np.uint8)).convert('RGBA'); B2.alpha_composite(im); return B2.convert('RGB')
def grok(S, O):
    """Grok as he stands in the picture; the same numbers as the resting pose of GrokView."""
    G = lambda k, d: float(O.get(k, d)); T3 = lambda k, d: np.array([float(x) for x in O[k].split('/')]) if k in O else np.array(d, float)
    hz = G('hz', .55); S.put('GPelvis', (0, 0, hz)); ch = R(0, G('lean', .10), G('tw', .0)); o = np.array([0, 0, hz + .04]); on = lambda x, y, z: o + ch @ np.array([x, y, z]); S.put('GTorso', o, ch); S.put('GPack', on(-.23, .01, .82), ch)
    hm = R(G('hr', 0), G('hp', .0), G('hy', -.17)); hd = on(*T3('neck', (.21, .035, .66))); S.put('GHead', hd, hm, 1, T3('hk', (.95, .96, .80)))
    for s, an, yaw in ((1, T3('fn', (-.12, -.50, .18)), G('yn', -1.15)), (-1, T3('ff', (.19, .57, .18)), G('yf', .5))):
        hip = np.array([0, -.19 * s, hz - .03]); kn, a = two(hip, an, .23, .22, (1, -.75 * s, 0)); fw = (1, -.55 * s, 0); S.put('GThigh' if s > 0 else 'GThigh2', hip, hang(kn - hip, fw), s, 1.1); S.put('GShin' if s > 0 else 'GShin2', kn, hang(a - kn, fw), s, 1.1); S.put('GBoot' if s > 0 else 'GBoot2', a, R(0, 0, yaw), s, 1.08)
        if s < 0: S.put('GKnee', kn, hang(a - kn, fw), s, 1.12)
    for s, wr, hr, k in ((1, T3('near', (-.16, -.69, .80)), T3('hn', (0, 1.26, -.35)), G('kn', 1.0)), (-1, T3('far', (.53, .67, .95)), T3('hf', (0, -.1, .15)), G('kf', .90))):
        sh = on(-.07, -.50 * s, .71); el, w = two(sh, wr, G('l1', .27) * k, .30 * k, (-.55, -.8 * s, -.1)); S.put('GArm', sh, hang(el - sh), s, k); S.put('GFore' if s == 1 else 'GFore2', el, hang(w - el, (1, -.4 * s, 0)), s, k); H = R(*hr); S.put('GHand' if s == 1 else 'GHand2', w, H, s, k)
        if s == 1:
            if G('gun', 1): S.put(O.get('gunmesh', 'GShotgun'), w + H @ np.array([.165, 0, .16]), H, 1, .92)
            f = hang(w - el, (1, -.4, 0)); S.put('GBlade', el + f @ np.array([-.14, -.20, -.25]), hang(T3('dg', (-.05, -.1, -1)), (.4, -1, 0)))
        else:
            g = w + H @ (np.array([.13, 0, 0]) * k); up = H @ unit(T3('hu', (.18, 0, 1)))
            for i in range(3): S.put('GLink', g + up * (.17 + i * .118), hang(-up, (1, 1, 0)) @ R(0, 0, math.radians(62 if i % 2 else -16)) @ R(0, math.pi / 2, 0))
            S.put('GHook', g + up * .51, hang(-up, (1, 1, 0) if 'hx' not in O else T3('hx', 0)) @ R(0, -math.pi / 2, 0), 1, 1.18); S.put('GTail', g - up * .16, hang((0, 0, -1), (1, .6, 0)))
    S.put('GStrap', (.29, -.12, hz - .06), hang((.05, 0, -1), (1, -.3, 0)))
if __name__ == '__main__':
    O = dict(a.split('=') for a in sys.argv[3].split(',') if a); S = Scene(load(sys.argv[1])); G = lambda k, d: float(O.get(k, d))
    if 'part' in O: [S.put(n, (0, 0, 0)) for n in O['part'].split('+')]
    else: grok(S, O)
    if S.missing: print('missing', sorted(S.missing))
    im = S.draw(int(G('w', G('px', 800) * 1.417)), int(G('px', 800)), [float(x) for x in O.get('t', '.155/.155/.90').split('/')], G('h', 2.05), G('az', 45), G('el', 4), G('line', .0095), G('fov', 15), int(G('ss', 2)), rimk=G('rim', 1), bg=None if 'alpha' in O else ((36, 48, 92), (128, 128, 190))); im.save(sys.argv[2])

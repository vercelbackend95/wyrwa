# blender -b --factory-startup -t 4 -P m_crates.py -- [preview.png]
# The three signs that float over an open crate and tell what is in it: a cross (medkit), a shield (armour), a flame (frenzy).
# They differ in outline before colour. The middle of the shield takes the colour the game gives it: azure on a crate, the side's colour on the small copies that circle a hero who wears armour. Made with the tools of m_hero.py; about .9 high, the middle at 0.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from m_hero import *
PAINT.update({'rim': ('4a4438', '15110c', 'c9b88e', .34, 1, .5, 1), 'plate': ('8494a4', '1d2834', 'e4eef6', .30, .45, .5, .9), 'edge': ('6e7b88', '141b22', 'e2ecf4', .34, .6, .5, 1), 'char': ('2a1510', '0c0504', '8a4a2c', .5, .6, .5, .9)})
def smooth(p, n=3):
    """Rounds an outline: Chaikin's corner cutting. Points marked with a third value stay sharp."""
    for _ in range(n):
        q = []
        for i, a in enumerate(p):
            b, z = p[(i + 1) % len(p)], p[i - 1]
            if len(a) > 2: q.append(a); continue
            q += [(a[0] * .75 + z[0] * .25, a[1] * .75 + z[1] * .25), (a[0] * .75 + b[0] * .25, a[1] * .75 + b[1] * .25)]
        p = q
    return [(a[0], a[1]) for a in p]
def flat(p, h, bev=.03, y=0, swell=0):
    """A plate cut to an outline in x and z, h thick to each side, with a chamfer; swell bulges its middle towards both sides."""
    a = np.array(p, F); b = np.roll(a, -1, 0); e = b - a; l2 = (e * e).sum(1)
    def f(P):
        q = P[:, [0, 2]]; d = np.full(len(q), 1e9, F); s = np.ones(len(q), F)
        for i in range(len(a)):
            w = q - a[i]; t = np.clip((w @ e[i]) / l2[i], 0, 1); d = np.minimum(d, ((w - t[:, None] * e[i]) ** 2).sum(1)); c = np.stack([q[:, 1] >= a[i, 1], q[:, 1] < b[i, 1], e[i, 0] * w[:, 1] > e[i, 1] * w[:, 0]]); s = np.where(c.all(0) | (~c).all(0), -s, s)
        d = np.sqrt(d) * s; k = np.abs(P[:, 1] - y) - h - swell * ss(0, .25, -d); return np.maximum(np.maximum(d, k), (d + k + bev) * .7071)
    return f
def glow(lo, hi, z0, z1, power):
    """Light of its own, from one colour below to another above."""
    def h(C, M, P, N): return mix(rgb(lo), rgb(hi), ss(z0, z1, P[:, 2])[:, None]), M * 0 + A(.35, 2 + power)
    return h
BOX = ((-.55, -.20, -.60), (.55, .20, .62))
def cross():
    def p(w, r): return [(w, r), (w, w), (r, w), (r, -w), (w, -w), (w, -r), (-w, -r), (-w, -w), (-r, -w), (-r, w), (-w, w), (-w, r)]
    solid(Cut(flat(p(.185, .44), .075, .035), flat(p(.125, .38), .2, .0, -.23)), 'rim', 1100, *BOX, .010); solid(flat(p(.128, .383), .070, .03, 0, .02), 'ember', 420, *BOX, .012, line=0, hook=glow('18b85a', '8effb0', -.4, .4, .75)); return close('SignMed')
def shield():
    o = smooth([(0, .43), (.22, .40), (.40, .45, 1), (.41, .10), (.30, -.24), (0, -.50, 1), (-.30, -.24), (-.41, .10), (-.40, .45, 1), (-.22, .40)]); inn = [(x * .80, z * .80 + .004) for x, z in o]
    solid(Cut(flat(o, .075, .035), flat(inn, .2, 0, -.225)), 'edge', 1000, *BOX, .010); mid = flat(inn, .045, .02, 0, .07); solid(Line(mid, lambda P: P[:, 0], .014, .014), 'plate', 900, *BOX, .010)
    solid(flat([(x * .48, z * .48 + .02) for x, z in o], .145, .03), 'enamel', 260, *BOX, .010, line=0, team=True, hook=lambda C, M, P, N: (mix(rgb('c4c4c4'), rgb('ffffff'), ss(-.2, .2, P[:, 2])[:, None]), M * 0 + A(.35, 0))); [solid(ell((x, -.085, z), (.030, .020, .030)), 'edge', 40, (x - .05, -.13, z - .05), (x + .05, -.04, z + .05), .006, line=0) for x, z in ((-.345, .375), (.345, .375), (-.31, -.10), (.31, -.10), (0, -.415))]
    return close('SignArmor')
def flame():
    o = smooth([(-.02, -.48), (-.24, -.43), (-.37, -.22), (-.36, .02), (-.27, .27, 1), (-.20, .12), (-.13, .10), (-.12, .30), (.05, .60, 1), (.09, .34), (.20, .20), (.25, .36, 1), (.38, .08), (.37, -.22), (.22, -.43)]); k = lambda s, dz: [(x * s, z * s + dz) for x, z in o]
    solid(flat(o, .060, .035), 'char', 1100, *BOX, .010); solid(flat(k(.86, -.022), .085, .035), 'ember', 520, *BOX, .010, line=0, hook=glow('ff3c08', 'ffa030', -.4, .5, 1.0)); solid(flat(k(.50, -.145), .115, .035), 'ember', 260, *BOX, .010, line=0, hook=glow('ffc04a', 'fff2b8', -.4, .1, 1.3)); return close('SignFrenzy')
if __name__ == '__main__':
    for i, f in enumerate((cross, shield, flame)): f().location = (i * 1.1, 0, 0)
    export()

# Every picture of Grok for the menus: portrait, face, the shotgun in four rarities, and its white sign for the scoreboard. Drawn by ink.py, in the same style as the game.
# usage: python icons_shotgun.py "a.blend,b.blend (m_grok.py with HI=1)" <Resources/Art/Icons> <Resources/UI/ikony>
import sys, os, math
import numpy as np
from PIL import Image
import ink
src, icons, signs = sys.argv[1:4]; parts = ink.load(src)
def draw(put, *a, **k): S = ink.Scene(parts); put(S); return S.draw(*a, **k)
draw(lambda S: ink.grok(S, dict(far='.34/.56/1.10', near='-.12/-.66/.80',hk='.95/.96/.80')), 1638, 2048, (.20, .20, 1.0), 3.30, 45, 4, .0095, 15).save(os.path.join(icons, 'grok.png'))
draw(lambda S: ink.grok(S, dict(gun=0, hy=-.25)), 512, 512, (.27, .025, 1.34), .74, 45, 4, .0085, 15, 3).save(os.path.join(icons, 'grok_face.png'))
for n in range(4):
    im = draw(lambda S: S.put('GShotgun' + (str(n) if n else ''), (0, 0, 0), ink.R(0, -.46, .22)), 1024, 1024, (.15, 0, .1), 1.7, 9, 14, .012, 10, 1); x0, y0, x1, y1 = im.getbbox(); q = max(x1 - x0, y1 - y0) * 1.02 / 2; cx, cy = (x0 + x1) / 2, (y0 + y1) / 2; im.crop((int(cx - q), int(cy - q), int(cx + q), int(cy + q))).resize((256, 256), Image.LANCZOS).save(os.path.join(icons, f'shotgun{n}.png'))
# the sign: a stubby double barrel and three nails leaving it
S = 192 * 4; y, x = np.mgrid[0:S, 0:S]; x = (x + .5) / 4; y = (y + .5) / 4; c, k = np.cos(-.42), np.sin(-.42); u = (x - 88) * c + (y - 108) * k; v = -(x - 88) * k + (y - 108) * c
def box(a0, a1, b0, b1, e=3): return np.hypot(np.maximum(np.abs(u - (a0 + a1) / 2) - (a1 - a0) / 2 + e, 0), np.maximum(np.abs(v - (b0 + b1) / 2) - (b1 - b0) / 2 + e, 0)) < e
s = box(-38, 34, -20, -4) | box(-38, 34, 0, 16) | box(30, 42, -25, 21) | box(-58, -26, -24, 22, 6) | box(-52, -30, -44, -28, 4); s |= (np.abs(v - 30 - (u + 44) * -.0) < 26) & (np.abs(u + 46 + (v - 20) * .35) < 10) & (v > 14); s |= box(-84, -54, -10, 14, 6)
for da, r0 in ((-.34, 54), (0, 60), (.34, 54)): p = u * np.cos(da) + (v + 2) * np.sin(da); n = -u * np.sin(da) + (v + 2) * np.cos(da); s |= (np.abs(n) < 3.4 * np.clip((r0 + 34 - p) / 8, 0, 1)) & (p > r0) & (p < r0 + 34); s |= (np.abs(n) < 8.5) & (p > r0 - 2) & (p < r0 + 4)
Image.fromarray(np.dstack([np.full((S, S, 3), 255, np.uint8), (s * 255).astype(np.uint8)])).resize((192, 192), Image.LANCZOS).save(os.path.join(signs, 'shotgun.png'))

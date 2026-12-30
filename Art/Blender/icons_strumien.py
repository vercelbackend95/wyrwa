# the sign of Aqua's jet, 192x192 white (UI/ikony/strumien.png): python icons_strumien.py out_dir. A whirl of water that lets out a jet, like the coloured pictures Art/Icons/strumien0..3.png
from PIL import Image, ImageDraw
import math, sys
S = 1024; A = math.radians(-38); C = (.30, .68); R = .185
def sign():
    im = Image.new('L', (S, S), 0); d = ImageDraw.Draw(im); at = lambda x, y: ((C[0] + x * math.cos(A) - y * math.sin(A)) * S, (C[1] + x * math.sin(A) + y * math.cos(A)) * S)
    def dot(x, y, r, f=255): u, v = at(x, y); d.ellipse((u - r * S, v - r * S, u + r * S, v + r * S), fill=f)
    def poly(p, f=255): d.polygon([at(*q) for q in p], fill=f)
    # the jet: three tongues that open towards the end, the middle one the longest
    poly([(.17, -.040), (.62, -.085), (.72, -.020), (.72, .020), (.62, .085), (.17, .040)]); poly([(.17, -.070), (.17, -.115), (.40, -.150), (.60, -.205), (.50, -.115)]); poly([(.17, .070), (.17, .115), (.40, .150), (.60, .205), (.50, .115)])
    poly([(.30, -.006), (.60, -.022), (.60, .022), (.30, .006)], 0)
    for x, y, r in ((.795, -.060, .026), (.700, -.165, .030), (.700, .165, .030), (.800, .075, .020)): dot(x, y, r)
    dot(0, 0, R + .028, 0); dot(0, 0, R)
    for k in range(2):          # two arms of the whirl cut out of the disc
        a = [(.030 + .150 * t / 40, k * math.pi + 3.6 * t / 40) for t in range(41)]; w = lambda t: .006 + .020 * math.sin(min(1, t / 34) * math.pi * .62)
        poly([((r - w(i)) * math.cos(q), (r - w(i)) * math.sin(q)) for i, (r, q) in enumerate(a)] + [((r + w(i)) * math.cos(q), (r + w(i)) * math.sin(q)) for i, (r, q) in reversed(list(enumerate(a)))], 0)
    return im
if __name__ == '__main__': o = Image.new('RGBA', (192, 192), (255, 255, 255, 0)); o.putalpha(sign().resize((192, 192), Image.LANCZOS)); o.save(sys.argv[1] + '/strumien.png')

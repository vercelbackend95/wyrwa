# Spindle's signs for his fist and the three skill buttons, white on nothing like the others in Resources/UI/ikony.
# python icons_spindle.py
import os, math, numpy as np, cv2
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Wyrwa', 'Resources', 'UI', 'ikony'); N, K = 192, 6
def board(): return np.zeros((N * K, N * K), np.uint8)
def P(p): return np.round((np.array(p, float)) * K * 16).astype(np.int32)
def poly(im, p, v=255): cv2.fillPoly(im, [P(p)], v, cv2.LINE_AA, 4)
def dot(im, x, y, r, v=255): cv2.circle(im, tuple(int(q) for q in P((x, y))), int(r * K * 16), v, -1, cv2.LINE_AA, 4)
def line(im, p, w, v=255):
    cv2.polylines(im, [P(p)], False, v, int(w * K), cv2.LINE_AA, 4)
    for q in p: dot(im, *q, w / 2, v)
def save(n, im): a = cv2.resize(im, (N, N), interpolation=cv2.INTER_AREA); cv2.imwrite(os.path.join(OUT, n + '.png'), np.dstack([np.full((N, N, 3), 255, np.uint8), a]), [cv2.IMWRITE_PNG_COMPRESSION, 9])

# a mine on the ground: a flat body with rivets, the pressure plate, the lamp and its flash
m = board(); poly(m, [(36, 116), (156, 116), (178, 138), (170, 164), (22, 164), (14, 138)]); line(m, [(58, 96), (134, 96)], 20); poly(m, [(86, 88), (86, 66), (106, 66), (106, 88)]); dot(m, 96, 62, 14)
[line(m, [(96 + 29 * math.cos(a), 60 + 29 * math.sin(a)), (96 + 47 * math.cos(a), 60 + 47 * math.sin(a))], 11) for a in (-math.pi / 2, -math.pi / 2 - .95, -math.pi / 2 + .95)]; [dot(m, x, 140, 7.5, 0) for x in (52, 96, 140)]; save('mina', m)

# a drill that points down to the right: head with a groove, three turns of the bit
c, s = math.cos(math.pi / 4), math.sin(math.pi / 4); R = lambda u, v: (96 + u * c - v * s, 96 + u * s + v * c); d = board()
poly(d, [R(-84, -30), R(-74, -40), R(-34, -40), R(-34, 40), R(-74, 40), R(-84, 30)]); poly(d, [R(-58, -44), R(-49, -44), R(-49, 44), R(-58, 44)], 0)
W = lambda u: 44 * (1 - (u + 24) / 118) + 2
for a, b in ((-24, 6), (17, 43), (54, 94)): poly(d, [R(a, -W(a)), R(b, -W(b) if b < 90 else 0), R(b + 8 if b < 90 else b, W(b + 8) if b < 90 else 0), R(a + 8, W(a + 8))])
save('wiertlo', d)

# a spider seen from above
b = board(); dot(b, 96, 122, 30); dot(b, 96, 76, 19)
for q in (-1, 1):
    X = lambda x: 96 + q * x
    for p in (((10, 70), (44, 44), (34, 12)), ((14, 78), (62, 66), (78, 32)), ((14, 88), (60, 98), (84, 132)), ((12, 96), (44, 128), (52, 176))): line(b, [(X(x), y) for x, y in p], 11.5)
poly(b, [(84, 112), (108, 112), (96, 124)], 0); poly(b, [(84, 138), (108, 138), (96, 126)], 0); save('pajak', b)

# his mechanical fist, thrown to the upper right: four knuckles, the thumb across them, a cuff with a ring, and the piston behind it
f = board(); G = lambda u, v: (96 + (u * c + v * s), 96 + (-u * s + v * c))
def slab(u0, u1, v0, v1, e, v=255): poly(f, [G(u0 + e, v0), G(u1 - e, v0), G(u1, v0 + e), G(u1, v1 - e), G(u1 - e, v1), G(u0 + e, v1), G(u0, v1 - e), G(u0, v0 + e)], v)
slab(-14, 74, -50, 50, 13); slab(-40, -22, -40, 40, 5); slab(-94, -34, -15, 15, 2); slab(-104, -86, -28, 28, 5)
[line(f, [G(38, y), G(84, y)], 6.5, 0) for y in (-25, 0, 25)]; line(f, [G(34, -60), G(34, 12)], 6.5, 0); line(f, [G(34, 12), G(4, 26)], 6.5, 0); dot(f, *G(8, -14), 11, 0); save('piesc', f)

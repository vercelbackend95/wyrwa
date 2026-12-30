# white sign of the devil's trident for the hero sheet and the list of eliminations: python icons_devil.py
from PIL import Image, ImageDraw
import math, os
S = 192; K = 8; D = os.path.dirname(os.path.abspath(__file__)) + '/../../Assets/Wyrwa/Resources/UI/ikony/'
m = Image.new('L', (2 * S * K, 2 * S * K), 0); d = ImageDraw.Draw(m); R = .7071
def q(u, v): return ((S + u * R + v * R) * K, (S - u * R + v * R) * K)          # u along the shaft towards the top right, v across
def P(p, c=255): d.polygon([q(*x) for x in p], fill=c)
def bow(s):                                                                       # a horned arm of the fork
    a = [(14 + 34 * (1 - math.cos(t)), s * (6 + 38 * math.sin(t))) for t in [i / 14 * 1.5708 for i in range(15)]]; b = [(3 + 45 * (1 - math.cos(t)), s * (6 + 50 * math.sin(t))) for t in [i / 14 * 1.5708 for i in range(15)]]; P(a + b[::-1])
P([(24, 5.5), (-108, 5.5), (-122, 0), (-108, -5.5), (24, -5.5)])
for s in (1, -1):
    bow(s); P([(46, s * 40), (62, s * 28), (106, s * 46), (62, s * 66), (46, s * 54)]); P([(66, s * 66), (40, s * 72), (58, s * 56)]); P([(66, s * 28), (42, s * 26), (58, s * 38)]); P([(12, s * 30), (-14, s * 46), (20, s * 44)])
P([(20, 7), (54, 9), (44, 24), (72, 15), (126, 0), (72, -15), (44, -24), (54, -9), (20, -7)]); d.ellipse([q(14, 0)[0] - 15 * K, q(14, 0)[1] - 15 * K, q(14, 0)[0] + 15 * K, q(14, 0)[1] + 15 * K], fill=255); d.ellipse([q(14, 0)[0] - 7 * K, q(14, 0)[1] - 7 * K, q(14, 0)[0] + 7 * K, q(14, 0)[1] + 7 * K], fill=0)
P([(108, 0), (60, 3), (60, -3)], 0)
for u in (-62, -84): P([(u, 10), (u - 8, 10), (u - 8, -10), (u, -10)])
b = m.getbbox(); c = m.crop(b); k = 184 * K / max(c.size); c = c.resize((int(c.width * k), int(c.height * k)), Image.LANCZOS); m = Image.new('L', (S * K, S * K), 0); m.paste(c, ((S * K - c.width) // 2, (S * K - c.height) // 2)); m = m.resize((S, S), Image.LANCZOS); i = Image.new('RGBA', (S, S), (255, 255, 255, 0)); i.putalpha(m); i.save(D + 'trident.png')

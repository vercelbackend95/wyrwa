# Interface icons of capture the flag: a flag and a castle, white on nothing like the others in Resources/UI/ikony. Plain Python with Pillow: python icons_castle.py
import os
from math import sin, pi
from PIL import Image, ImageDraw
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Wyrwa', 'Resources', 'UI', 'ikony'); S, N = 192, 8
DARK = (17, 24, 27, 255); WHITE = (255, 255, 255, 255)
def icon(name, draw):
    im = Image.new('RGBA', (S * N, S * N), (255, 255, 255, 0)); d = ImageDraw.Draw(im)
    def poly(p, c=WHITE): d.polygon([(x * N, y * N) for x, y in p], fill=c)
    def bar(x0, y0, x1, y1, r, c=WHITE): d.rounded_rectangle((x0 * N, y0 * N, x1 * N, y1 * N), r * N, fill=c)
    def dot(x, y, r, c=WHITE): d.ellipse(((x - r) * N, (y - r) * N, (x + r) * N, (y + r) * N), fill=c)
    draw(poly, bar, dot); im.resize((S, S), Image.LANCZOS).save(os.path.join(OUT, name + '.png'))
def flag(poly, bar, dot):
    bar(34, 24, 50, 180, 8); dot(42, 22, 13); n = 24; x0, x1 = 58, 172
    wave = lambda t: 9 * sin(t * 2 * pi); top = [(x0 + (x1 - x0) * i / n, 34 + wave(i / n)) for i in range(n + 1)]; low = [(x0 + (x1 - x0) * i / n, 118 + wave(i / n)) for i in range(n + 1)]
    poly(top + [(146, 77)] + low[::-1])
def castle(poly, bar, dot):
    for x in (18, 132):      # two towers with battlements, a lower wall and a gate between them
        poly([(x, 22), (x + 12, 22), (x + 12, 36), (x + 18, 36), (x + 18, 22), (x + 28, 22), (x + 28, 36), (x + 34, 36), (x + 34, 22), (x + 42, 22), (x + 42, 60), (x + 37, 68), (x + 37, 172), (x + 5, 172), (x + 5, 68), (x, 60)])
    poly([(57, 78), (74, 78), (74, 92), (88, 92), (88, 78), (104, 78), (104, 92), (118, 92), (118, 78), (135, 78), (135, 172), (57, 172)])
    dot(96, 134, 16, DARK); bar(80, 134, 112, 172, 0, DARK)
icon('flaga', flag); icon('zamek', castle)

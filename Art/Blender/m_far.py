# blender -b --factory-startup -t 4 -P m_far.py -- [preview.png]
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

def far():
    # Backdrop, seen from far away: floating islands, mine towers, clouds
    def isle(name, loc, w, h, s, tower=False):
        random.seed(s); bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4); o = act()
        for v in o.data.vertices:
            c = v.co; n = noise.noise(c * 2.1 + Vector((s, 0, 0))); r = 1 + .28 * n
            c.x *= w * r; c.y *= w * .5 * r
            c.z = c.z * .10 * w * .3 if c.z > 0 else -h * (abs(c.z) ** .8) * (1 + .7 * noise.noise(Vector((c.x * .8 / w * 3, s, 0))))
        done(o, 'D98C7A', smooth=False, shade=.55); ball((0, 0, .06), (w * 1.02, w * .52, .5), '3CCBAA', shade=.3)
        for i in range(6): x = random.uniform(-.8, .8) * w; lump((x, random.uniform(-.2, .2) * w, random.uniform(.6, 1.1)), random.uniform(.6, 1.1), random.choice(['FF7E8F', 'FFA58C', 'FFB24A']), .25, 1.2, seed=i, shade=.4)
        if tower:
            for sx in (-1, 1): box((sx * .8, 0, 2.6), (.22, .3, 5.4), '5C4A8E', bev=.03, rot=(0, -sx * .22, 0))
            for z in (1.2, 2.6, 3.9): box((0, 0, z), (2.1 - z * .33, .2, .16), '7D68B4', bev=.02)
            box((0, 0, 5.2), (1.5, .8, .3), 'FF8A3C', bev=.05); ring((0, -.1, 5.95), .75, .10, BRASS, rot=X90)
            for i in range(3): box((0, -.1, 5.95), (1.45, .07, .08), BRASS, bev=.01, rot=(0, i * math.pi / 3, 0))
        finish(name, loc)
    isle('IsleA', (0, 0, 0), 5, 5, 1, True); isle('IsleB', (14, 0, 0), 3.4, 4, 2); isle('IsleC', (24, 0, 0), 7, 4.5, 3)
    for k, (n, loc) in enumerate((('CloudA', (0, 0, 12)), ('CloudB', (14, 0, 12)))):
        random.seed(k + 8)
        for i in range(9): x = -4 + i; r = 1.5 - abs(i - 4 + k) * .22 + random.uniform(-.1, .3); ball((x * (1 - .2 * k), random.uniform(-.4, .4), r * .5), (max(r, .5) * 1.1, max(r, .5) * .8, max(r, .5) * .85), 'FFFFFF', shade=.35)
        finish(n, loc)

far(); export()

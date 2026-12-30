#ifndef WYRWA_DRESS
#define WYRWA_DRESS
// Pictures on plants, relics and mine dressing. The models pack into their uv what they are made of (m_nature.py, m_under.py):
//   0, 0                    plain vertex colour
//   0..1                    a sprig from Leaves.png, cut out by alpha
//   u + 100 * (layer + 1)   a layer of the ground tiles; the trim tile (last) holds four strips, chosen the same way in v
TEXTURE2D(_Leaves); SAMPLER(sampler_Leaves);
TEXTURE2D_ARRAY(_DressT); SAMPLER(sampler_DressT); TEXTURE2D_ARRAY(_DressN); SAMPLER(sampler_DressN);
#define TRIM 9
bool IsLeaf(float2 uv) { return uv.x > .001 && uv.x < 2; }
bool IsTile(float2 uv) { return uv.x > 50; }
// Cut-out that stays sharp near and far; what is left at the rim is smoothed by the 4x antialiasing
half LeafCut(half a) { return saturate((a - .42) / max(fwidth(a), .0001) + .5); }
struct Skin { half3 c, n; half h; int kind; };     // colour, normal, height 0..1, kind: 0 timber 1 iron 2 bone 3 rope 4 bark or stone
// Slopes are taken by the caller, outside any branch: DRESS_SLOPES(uv, ws)
#define DRESS_SLOPES(uv, ws) float2 dx = ddx(uv), dy = ddy(uv); float3 px = ddx(ws), py = ddy(ws)
Skin Dress(float2 uv, float2 dx, float2 dy, float3 px, float3 py, half3 n)
{
    Skin s; int l = (int)floor(uv.x * .01 + .5) - 1; float2 t = float2(uv.x - 100 * (l + 1), uv.y); s.kind = 4;
    if (l == TRIM) { int k = (int)floor(uv.y * .01 + .5) - 1; t.y = (k + clamp(frac(t.y - 100 * (k + 1)), .02, .98)) * .25; s.kind = k; dx.y *= .25; dy.y *= .25; }
    s.c = SAMPLE_TEXTURE2D_ARRAY_GRAD(_DressT, sampler_DressT, t, l, dx, dy).rgb; half3 r = SAMPLE_TEXTURE2D_ARRAY_GRAD(_DressN, sampler_DressN, t, l, dx, dy).rgb; s.h = r.b;
    // Directions of u and v on the surface, the same over a whole triangle
    float3 a = cross(py, n), b = cross(n, px), tu = a * dx.x + b * dy.x, tv = a * dx.y + b * dy.y; float m = rsqrt(max(max(dot(tu, tu), dot(tv, tv)), 1e-20)); half2 g = r.rg * 2 - 1; s.n = normalize(n + (tu * g.x + tv * g.y) * m); return s;
}
#endif

// What all ice shares: the ground made of ice (Terrain.shader) and loose pieces (Ice.shader). Needs Common.hlsl.
#ifndef WYRWA_ICE
#define WYRWA_ICE
float2 Flat(float3 p) { return p.xy + p.z * float2(.71, .43); }
// Straight cracks between crystals. xy: number of the crystal, z: distance to its border
float3 Crystals(float2 p)
{
    float2 i = floor(p), f = p - i, id = 0, best = 0; float d = 9;
    [unroll] for (int k = 0; k < 9; k++) { float2 g = float2(k % 3 - 1, k / 3 - 1), h = float2(Hash21(i + g + .5), Hash21(i + g + 31.7)), r = g + h - f; float q = dot(r, r); if (q < d) { d = q; best = r; id = i + g; } }
    float e = 9;
    [unroll] for (int j = 0; j < 9; j++) { float2 g = float2(j % 3 - 1, j / 3 - 1), h = float2(Hash21(i + g + .5), Hash21(i + g + 31.7)), r = g + h - f, w = r - best; float m = dot(w, w); if (m > 1e-4) e = min(e, dot(.5 * (r + best), w / sqrt(m))); }
    return float3(id, e);
}
half Flaw(float2 p, float w) { return smoothstep(w, 0, abs(Noise2(p) + .35 * Noise2(p * 2.7 + 3) - .67)); }
// Hard cold highlights: from the sun outside, from a light at the upper left that is always there inside
half3 Gleam(half3 n, half3 v, float3 ws, half power)
{
    Light sun = GetMainLight(); half open = SkyVis(ws); half s = pow(saturate(dot(n, normalize(v + sun.direction))), power), k = pow(saturate(dot(n, normalize(v + half3(-.45, .85, -.25)))), power * .7);
    return sun.color * s * open + half3(.55, .75, .74) * k * lerp(.9, .5, open);
}
#endif

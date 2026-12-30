// Stand-in stage: the ground read straight from the density grid, painted by the game's own Stain.hlsl and Lit()
#include "Common.hlsl"
#include "Stain.hlsl"
Texture2D _Dens; SamplerState sampler_Dens; float4 _Hero[4]; float4 _HeroB[4];
struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
V v(uint id : SV_VertexID) { V o; o.uv = float2(id & 1, id >> 1) * 4 - 1; o.p = float4(o.uv, .5, 1); return o; }
float4x4 _IVP;
float2 De(float2 p) { return _Dens.SampleLevel(sampler_Dens, (p * 4 + .5) / float2(449, 257), 0).rb; }
float Cap(float3 p, float3 a, float3 b, float r) { float3 q = p - a, d = b - a; return length(q - d * saturate(dot(q, d) / dot(d, d))) - r; }
float Body(float3 p, float4 h, float4 hb) { p -= float3(h.x, h.y, 0); p.x *= hb.y; float d = Cap(p, float3(0, .75, 0), float3(.06, 1.2, 0), .27); d = min(d, Cap(p, float3(.1, 1.62, 0), float3(.12, 1.66, 0), .19)); d = min(d, Cap(p, float3(-.16, .62, .1), float3(-.2, .08, .1), .11)); d = min(d, Cap(p, float3(.12, .62, -.1), float3(.2, .08, -.1), .11)); d = min(d, Cap(p, float3(.05, 1.2, -.3), float3(.62, 1.02, -.3), .08)); d = min(d, Cap(p, float3(-.1, 1.75, -.12), float3(-.26, 2.0, -.2), .05)); return d; }
struct F { float4 c : SV_Target; float d : SV_Depth; };
F f(V i)
{
    float4 h = mul(_IVP, float4(i.uv, 1, 1)); float3 ro = _WorldSpaceCameraPos, rd = normalize(h.xyz / h.w - ro); F o; float t = (-.76 - ro.z) / rd.z; float3 p = ro + rd * t, n = float3(0, 0, -1); half3 al; int kind = 0;
    if (De(p.xy).r >= .5) kind = 1;
    else { float dz = .05 / rd.z; for (int k = 0; k < 88; k++) { t += dz; p = ro + rd * t; if (De(p.xy).r >= .5) { float a = t - dz, b = t; for (int j = 0; j < 7; j++) { float m = (a + b) * .5; if (De((ro + rd * m).xy).r >= .5) b = m; else a = m; } t = b; p = ro + rd * t; kind = 2; break; } if (p.z > 3.6) break; }
        if (kind == 0) { t = (3.6 - ro.z) / rd.z; p = ro + rd * t; kind = De(p.xy).g > .5 ? 3 : 4; } }
    // heroes: plain figures
    float th = (-1.2 - ro.z) / rd.z; for (int k = 0; k < 28; k++) { float3 q = ro + rd * th; float d = 9; int who = 0; for (int j = 0; j < 4; j++) if (_Hero[j].z > 0) { float e = Body(q, _Hero[j], _HeroB[j]); if (e < d) { d = e; who = j; } }
        if (d < .012 && th < t) { t = th; p = q; float2 e = float2(.02, 0); n = normalize(float3(Body(q + e.xyy, _Hero[who], _HeroB[who]) - d, Body(q + e.yxy, _Hero[who], _HeroB[who]) - d, Body(q + e.yyx, _Hero[who], _HeroB[who]) - d)); kind = 5 + who; break; } th += d; if (th > t) break; }
    if (kind >= 5) { al = kind == 5 ? half3(.26, .07, .05) : half3(.20, .20, .22); o.c.rgb = Lit(al, n, p, 1) + al * HeroRim(n, -rd, p); }
    else if (kind == 4) { o.c.rgb = lerp(half3(.62, .60, .42), half3(.13, .34, .44), saturate(rd.y * 3 + .5)); }
    else {
        if (kind == 2) { float e = .12; float2 g = float2(De(p.xy - float2(e, 0)).r - De(p.xy + float2(e, 0)).r, De(p.xy - float2(0, e)).r - De(p.xy + float2(0, e)).r); n = normalize(float3(g + 1e-5, 0)); }
        float2 q = kind == 2 ? (abs(n.y) > abs(n.x) ? p.xz : p.zy) : p.xy; float b = Noise2(q * 3.1) * .5 + Noise2(q * 7.3 + 4) * .3 + Noise2(q * 17 + 9) * .2; float e = .08; float bx = Noise2((q + float2(e, 0)) * 3.1) * .5 + Noise2((q + float2(e, 0)) * 7.3 + 4) * .3, by = Noise2((q + float2(0, e)) * 3.1) * .5 + Noise2((q + float2(0, e)) * 7.3 + 4) * .3, b0 = Noise2(q * 3.1) * .5 + Noise2(q * 7.3 + 4) * .3;
        al = LevelTint(p.y) * lerp(.5, 1.4, b); if (kind == 3) al *= .30; float3 nn = n; if (kind != 2) nn = normalize(n + float3(b0 - bx, b0 - by, 0) * 2.2); else nn = normalize(n + float3(0, 0, b0 - bx) * 1.4);
        al = Stain(al, p, nn); o.c.rgb = Lit(al, nn, p, 1);
#ifdef STAIN_GLOW
        o.c.rgb += stainGlow;
#endif
    }
    o.c.a = 1; float4 cp = mul(_VP, float4(p, 1)); o.d = cp.z / cp.w * .5 + .5; return o;
}

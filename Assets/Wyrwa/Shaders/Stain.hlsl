#ifndef WYRWA_STAIN
#define WYRWA_STAIN
// Blood, soot and hot crater edges painted on the ground at run time (see Stains.cs). ws: world position, n: normal.
// Works on front faces, floors, side walls and the back wall alike: one paint layer over x and y of the map.
// In full precision on purpose: in half precision the compiler for Android and iOS breaks here ("Incompatible min precision type") and the ground has no picture at all.
// Returns a new albedo and leaves the light it gives off (hot rims, wet shine) in stainGlow: the caller adds that after lighting.
TEXTURE2D(_StainTex); SAMPLER(sampler_StainTex); TEXTURE2D(_FxNoise); SAMPLER(sampler_FxNoise);   // blood, soot, blood clock, heat clock
float4 _StainNow, _StainBlood;                                                                       // clock, seconds until blood fades, on, seconds it takes to fade; colour of a stain
static float3 stainGlow = 0;
#define STAIN_HEAT 42        // tenths of a second until a crater rim is cold
float3 Stain(float3 albedo, float3 ws, float3 n)
{
    if (_StainNow.z < .5) return albedo;
    float3 an = abs(n); float2 q = an.z > .5 ? ws.xy : an.y > an.x ? ws.xz : ws.zy;
    float4 big = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, q * .37), fine = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, q * 1.45 + .37);
    float2 p = ws.xy - n.xy * .20 + (big.ba - .5) * .22 + (fine.ba - .5) * .16;                       // look a little inside the ground, along a ragged line
    float4 t = SAMPLE_TEXTURE2D(_StainTex, sampler_StainTex, p / float2(112, 64)); if (max(t.r, max(t.g, t.a)) < .02) return albedo;
    if (an.z < .5) { float far = ws.z + (big.r - .5) * 3 + (fine.r - .5); t.r *= 1 - smoothstep(.5, 1.7, far); t.g *= 1 - .7 * smoothstep(1, 3, far); }     // floors and walls run away from the viewer: marks stay near the fight

    // Soot: dry, matt, breaks up over the grain of the stone
    float soot = saturate(t.g * 1.25 - (1 - t.g) * (fine.r * .55 + big.g * .35)); float3 c = lerp(albedo, albedo * .16 + float3(.006, .005, .005), soot * .93);

    // Blood: sharp edge from the noise, thick dark rim, dries from bright and wet to brown and matt
    float b0 = t.r + (big.r - .5) * .22 + (fine.g - .5) * .26 * saturate(t.r * 3), b = smoothstep(.36, .43, b0) * step(.03, t.r), thick = smoothstep(.42, .85, b0);
    b = max(b, step(.80, fine.g) * step(.10, t.r) * .9);                                             // fine spatter around the pool
    float old = (_StainNow.x - t.b * 255) * .1, wet = saturate(1 - old / 6); b *= 1 - smoothstep(0, 1, (old - _StainNow.y) / _StainNow.w + (fine.r - .5) * .6);
    float3 blood = lerp(_StainBlood.rgb * .55, _StainBlood.rgb * 1.05, wet) * lerp(1.15, .55, thick) * (.8 + .4 * fine.r);
    c = lerp(c, blood + albedo * .025, b * .985);
    float3 V = normalize(_WorldSpaceCameraPos - ws), m = normalize(n + float3((big.ba - .5) * 1.3 + (fine.ba - .5) * .45, 0)); Light sun = GetMainLight();
    float s = pow(saturate(dot(m, normalize(V + sun.direction))), 42) * SkyVis(ws) * .9 + pow(saturate(dot(m, normalize(V + float3(-.2, .9, .1)))), 26) * .10;
    stainGlow = s * b * (wet * .28 + .02) * (.35 + .65 * Ambient(n, ws.y));

    // Heat: the fresh rim of a crater. Molten for a blink, then a crust closes over it and only the cracks go on glowing, longest in the deepest ones
    if (t.a > 0)
    {
        float cool = saturate((_StainNow.x - t.a * 255) / STAIN_HEAT), grain = fine.r * .45 + big.r * .55, crack = 1 - smoothstep(0, .07, abs(big.r * .7 + fine.r * .3 - .45)); float h = saturate((1 - cool) * (1 - cool) * 1.35 - grain * lerp(.45, 1.5, cool)); h = max(h, crack * saturate(1 - cool * 1.08) * lerp(.85, .50, cool));
        h *= smoothstep(.10, .55, t.g + .25); if (an.z < .5) h *= .85 * (1 - smoothstep(-.3, 1.4, ws.z)); h *= .86 + .14 * sin(_StainNow.x * 1.3 + big.g * 30); stainGlow += float3(2.9 * pow(h, 1.35), .95 * pow(h, 3.2), .16 * pow(h, 5)) * lerp(1, .48, saturate(SkyVis(ws))) /* daylight outshines embers */; c *= 1 - .6 * h;
    }
#ifndef STAIN_GLOW
    c += min(stainGlow / max(Ambient(n, ws.y), .08), 5);      // caller does not add stainGlow itself: hide it in the albedo
#endif
    return c;
}
#endif

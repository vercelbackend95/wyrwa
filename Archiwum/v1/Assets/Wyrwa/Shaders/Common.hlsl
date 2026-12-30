#ifndef WYRWA_COMMON
#define WYRWA_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Every depth has its own colour, so players always know which level they are on.
half3 LevelTint(float y)
{
    half3 c = lerp(half3(.52, .33, .86), half3(.93, .36, .62), smoothstep(5, 15, y));
    c = lerp(c, half3(1.0, .47, .36), smoothstep(15, 26, y));
    c = lerp(c, half3(1.0, .63, .33), smoothstep(26, 38, y));
    return lerp(c, half3(1.0, .78, .46), smoothstep(38, 52, y));
}
// Sky light from above, warm bounce from the ground, cooler and dimmer underground
half3 Ambient(half3 n, float y)
{
    half depth = smoothstep(33, 12, y);
    half3 up = lerp(half3(.62, .78, .98), half3(.50, .40, .74), depth), dn = lerp(half3(.60, .42, .46), half3(.34, .22, .46), depth);
    return lerp(dn, up, n.y * .5 + .5) * .80;
}
half Band(half x) { return smoothstep(.0, .22, x) * .72 + smoothstep(.45, .75, x) * .28; }

half3 Lit(half3 albedo, half3 n, float3 ws, half extra)
{
    Light l = GetMainLight(TransformWorldToShadowCoord(ws));
    half3 c = albedo * (Ambient(n, ws.y) + l.color * (Band(dot(n, l.direction)) * l.shadowAttenuation));
    #if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0; inputData.positionWS = ws; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(TransformWorldToHClip(ws));
    uint count = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(count)
        Light a = GetAdditionalLight(lightIndex, ws);
        c += albedo * a.color * (a.distanceAttenuation * (.35 + .65 * saturate(dot(n, a.direction))) * extra);
    LIGHT_LOOP_END
    #endif
    return c;
}
float Hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float Noise2(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x), lerp(Hash21(i + float2(0, 1)), Hash21(i + 1), f.x), f.y);
}
half3 Haze(half3 c, float z) { return lerp(c, half3(.62, .80, .93), saturate((z - 6) / 95) * .82); }
#endif

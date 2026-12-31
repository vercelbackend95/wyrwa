#ifndef WYRWA_COMMON
#define WYRWA_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// How much light reaches each point of the map (SkyLight.cs, half a unit per texel).
// r: open sky, g: direct sun, b: inside the original hill, dug out or not, a: ground mist, thick just above floors
TEXTURE2D(_SkyMap); SAMPLER(sampler_SkyMap);
half4 SkyMap(float2 p) { if (p.y > 72) return half4(.12, 0, 1, 0); return SAMPLE_TEXTURE2D_LOD(_SkyMap, sampler_SkyMap, p / float2(112, 64), 0); }
// Above 72 (Terrain.Loft) lies the vault of the smith, a closed room with its own light.
// 1 = open to the sky, 0 = deep in a closed tunnel
half SkyVis(float3 ws) { return SkyMap(ws.xy).r; }

// Colour of plain earth at each depth: warm loam, grey-brown stone, near-black slate 
half3 LevelTint(float y)
{
    half3 c = lerp(half3(.066, .070, .078), half3(.15, .125, .115), smoothstep(6, 17, y));
    return lerp(c, half3(.27, .165, .105), smoothstep(23, 32, y));
}
// Light without a source. Under open sky: cool from above, warm bounce from below.
float _Dusk;          // 0 late day, 1 the last light. Set by MapLook.cs, 0 when nobody sets it
half3 Ambient(half3 n, float y)
{
    half depth = smoothstep(33, 10, y);
    half3 up = lerp(half3(.72, .96, 1.25), half3(.30, .44, .60), depth), dn = lerp(half3(.66, .46, .32), half3(.13, .14, .18), depth);
    up = lerp(up, half3(.50, .66, 1.02), _Dusk * (1 - depth)); dn = lerp(dn, half3(.62, .36, .24), _Dusk * (1 - depth));
    return lerp(dn, up, n.y * .5 + .5);
}
// The little light that is left in a closed tunnel. Upward faces keep more, so floors carry a pale lip.
float _Darkness;      // 1 = as designed. Set in one place: MatchView.Darkness
half3 DarkAmbient(half3 n, float y)
{
    half d = smoothstep(26, 8, y); half3 base = lerp(half3(.074, .072, .074), half3(.034, .041, .053), d) * exp2(2 * (1 - _Darkness));
    half lip = saturate(n.y * 1.25 - .15); return base * (n.y * .35 + .65) + lip * lerp(half3(.13, .125, .12), half3(.090, .110, .135), d);
}
half Band(half x) { return saturate(x * .92 + .08); }
// Inverse square, but without a burnt white spot right next to the flame
half SoftFall(half a) { return a / (1 + .55 * a); }

// Every lamp on screen (never more than about 17, see MatchView.Light.cs), skipping those out of reach.
// Phones and PC: the plain list of the clustered renderer. Its screen tiles are not used: they left hard edges in mist. Browser: the list per object.
#if defined(_CLUSTER_LIGHT_LOOP)
    #define LAMPS_BEGIN(ws) { uint lampCount = min(URP_FP_PROBES_BEGIN, 24u); for (uint k = 0u; k < lampCount; k++) { uint id = k + URP_FP_DIRECTIONAL_LIGHTS_COUNT; float3 gap = _AdditionalLightsPosition[id].xyz - ws; if (dot(gap, gap) * _AdditionalLightsAttenuation[id].x >= 1) continue; Light a = GetAdditionalPerObjectLight(id, ws);
#else
    #define LAMPS_BEGIN(ws) { uint lampCount = GetAdditionalLightsCount(); for (uint k = 0u; k < lampCount; k++) { Light a = GetAdditionalLight(k, ws);
#endif
#define LAMPS_END } }

// Soft contact shade where heroes stand. xy: feet, z: strength (0 when in the air or unused)
float4 _Feet[4];
half Contact(float3 ws, half3 n)
{
    half o = 1; [unroll] for (int i = 0; i < 4; i++) { float3 d = float3(ws.x - _Feet[i].x, ws.y - _Feet[i].y, ws.z) * float3(1.35, 2.4, 1.1); o *= 1 - _Feet[i].z * .62 * exp(-dot(d, d) * 1.6) * smoothstep(.2, .7, n.y); }
    return o;
}

half3 Lit(half3 albedo, half3 n, float3 ws, half extra)
{
    half4 sky = SkyMap(ws.xy + n.xy * .40);
    // Solid ground in front always stays brighter than the open space behind it, so tunnels read at a glance
    half away = smoothstep(-.6, 3.2, ws.z), shut = 1 - sky.r;
    half3 amb = Ambient(n, ws.y) * half3(1 + .35 * sky.g, 1, 1 - .15 * sky.g) * sky.r + DarkAmbient(n, ws.y) * (shut * lerp(1.9, .30, away));
    Light l = GetMainLight(TransformWorldToShadowCoord(ws));
    half3 c = albedo * (amb + l.color * (Band(dot(n, l.direction)) * l.shadowAttenuation * sky.g));
    #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
    half near = 1 - .35 * away * shut;
    LAMPS_BEGIN(ws)
        c += albedo * a.color * (SoftFall(a.distanceAttenuation) * (.16 + .84 * saturate(dot(n, a.direction))) * extra * near);
    LAMPS_END
    #endif
    return c * Contact(ws, n);
}
// All torches and lamps reaching a point of air, for mist and dust
half3 AirLights(float3 ws)
{
    half3 c = 0;
    #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
    LAMPS_BEGIN(ws)
        c += a.color * SoftFall(a.distanceAttenuation);
    LAMPS_END
    #endif
    return c;
}
// Edge light that lifts heroes off the dark: warm on the left, cool on the right. Nothing in daylight. v: towards the camera.
half3 HeroRim(half3 n, half3 v, float3 ws)
{
    half dark = 1 - SkyMap(ws.xy).r, edge = pow(1 - saturate(dot(n, v)), 2.2) * (.65 + .35 * n.y), side = smoothstep(-.35, .35, n.x);
    return lerp(half3(1.0, .44, .16), half3(.26, .50, .92), side) * (edge * dark * 1.7);
}
float Hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float Noise2(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x), lerp(Hash21(i + float2(0, 1)), Hash21(i + 1), f.x), f.y);
}
// Value and exact slope of the same kind of noise. Never take the slope of a pattern with ddx/ddy: the graphics card answers in blocks of 2 x 2 pixels, and the surface looks pixelated.
float3 NoiseG(float2 p)
{
    float2 i = floor(p), f = frac(p), u = f * f * f * (f * (f * 6 - 15) + 10), d = 30 * f * f * (f * (f - 2) + 1); float a = Hash21(i), b = Hash21(i + float2(1, 0)), c = Hash21(i + float2(0, 1)), e = Hash21(i + 1), k = a - b - c + e;
    return float3(a + (b - a) * u.x + (c - a) * u.y + k * u.x * u.y, d * (float2(b - a, c - a) + k * u.yx));
}
half3 Haze(half3 c, float z) { return lerp(c, half3(.36, .52, .55), saturate((z - 6) / 95) * .82); }
#endif

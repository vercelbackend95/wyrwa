#ifndef FAKE_LIGHT
#define FAKE_LIGHT
struct Light { float3 direction; float3 color; float distanceAttenuation; float shadowAttenuation; };
float4 TransformWorldToShadowCoord(float3 p) { return float4(p, 1); }
Light GetMainLight() { Light l; l.direction = _SunDir.xyz; l.color = _SunCol.rgb; l.distanceAttenuation = 1; l.shadowAttenuation = 1; return l; }
Light GetMainLight(float4 c) { return GetMainLight(); }
uint GetAdditionalLightsCount() { return (uint)_LampN; }
Light GetAdditionalLight(uint i, float3 ws) { Light l; float3 d = _LampP[i].xyz - ws; float q = max(dot(d, d), 1e-4), f = q / (_LampP[i].w * _LampP[i].w); f = saturate(1 - f * f); l.direction = d / sqrt(q); l.color = _LampC[i].rgb; l.distanceAttenuation = f * f / q; l.shadowAttenuation = 1; return l; }
float3 ApplyShadowBias(float3 p, float3 n, float3 d) { return p; }
float4 ApplyShadowClamping(float4 p) { return p; }
#endif

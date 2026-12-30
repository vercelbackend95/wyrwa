#ifndef FAKE_CORE
#define FAKE_CORE
#define half float
#define half2 float2
#define half3 float3
#define half4 float4
#define CBUFFER_START(n) cbuffer n {
#define CBUFFER_END };
#define TEXTURE2D(n) Texture2D n
#define TEXTURE2D_ARRAY(n) Texture2DArray n
#define SAMPLER(n) SamplerState n
#define SAMPLE_TEXTURE2D(t,s,u) t.Sample(s,u)
#define SAMPLE_TEXTURE2D_LOD(t,s,u,l) t.SampleLevel(s,u,l)
#define SAMPLE_TEXTURE2D_GRAD(t,s,u,x,y) t.SampleGrad(s,u,x,y)
#define SAMPLE_TEXTURE2D_ARRAY_GRAD(t,s,u,i,x,y) t.SampleGrad(s,float3(u,i),x,y)
#define LOAD_TEXTURE2D(t,p) t.Load(int3(p,0))
float4x4 _VP; float3 _WorldSpaceCameraPos; float4 _Time; float4 _SunDir, _SunCol; int _LampN; float4 _LampP[12], _LampC[12];
float3 TransformObjectToWorld(float3 p) { return p; }
float3 TransformObjectToWorldNormal(float3 p) { return p; }
float4 TransformWorldToHClip(float3 p) { return mul(_VP, float4(p, 1)); }
#endif
#ifndef FAKE2
#define FAKE2
#define UNITY_BRANCH
float3 TransformObjectToWorldDir(float3 p) { return p; }
float3 GetWorldSpaceViewDir(float3 p) { return _WorldSpaceCameraPos - p; }
float2 GetNormalizedScreenSpaceUV(float4 p) { return p.xy; }
struct InputData { float3 positionWS; float2 normalizedScreenSpaceUV; };
#define LIGHT_LOOP_BEGIN(n) for (uint lightIndex = 0u; lightIndex < n; lightIndex++) {
#define LIGHT_LOOP_END }
#endif

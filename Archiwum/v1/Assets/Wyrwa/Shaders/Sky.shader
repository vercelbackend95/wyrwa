Shader "Wyrwa/Sky"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" } ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #include "Common.hlsl"
            struct O { float4 p : SV_POSITION; float2 w : TEXCOORD0; };
            O v(float4 p : POSITION) { O o; float3 w = TransformObjectToWorld(p.xyz); o.p = TransformWorldToHClip(w); o.w = w.xy; return o; }
            half4 f(O i) : SV_Target
            {
                float y = i.w.y;                                              // late afternoon: deep teal over peach
                half3 c = lerp(half3(.93, .47, .42), half3(.98, .70, .52), smoothstep(-70, 15, y));
                c = lerp(c, half3(.38, .76, .84), smoothstep(5, 78, y)); c = lerp(c, half3(.10, .44, .70), smoothstep(60, 170, y));
                float2 s = (i.w - float2(95, 62)) / 1.0; float d = length(s);
                c = lerp(c, half3(1, .97, .80), smoothstep(17.5, 16.6, d)); c += half3(1, .72, .42) * .42 * exp(-d * .022);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}

Shader "Wyrwa/Sky"
{
    // Only air: a painted late-day gradient, the glow of a sun out of the picture, and very wide soft haze.
    // Nothing here may ever have an edge, because an edge in the sky reads as a platform.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" } ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #include "Common.hlsl"
            struct O { float4 p : SV_POSITION; float3 w : TEXCOORD0; };
            O v(float4 p : POSITION) { O o; o.w = TransformObjectToWorld(p.xyz); o.p = TransformWorldToHClip(o.w); return o; }
            half4 f(O i) : SV_Target
            {
                float y = i.w.y;
                half3 c = lerp(half3(.80, .40, .175), half3(.62, .50, .36), smoothstep(-30, 18, y));
                c = lerp(c, half3(.26, .43, .44), smoothstep(6, 66, y)); c = lerp(c, half3(.045, .125, .21), smoothstep(48, 128, y));
                float2 s = (i.w.xy - float2(-6, 92)) / float2(1.25, 1); float d = length(s);
                c += half3(1, .55, .22) * (.62 * exp(-d * .030) + .20 * exp(-d * .010));
                float2 h = i.w.xy * float2(.010, .026) + float2(_Time.y * .004, 0); half haze = Noise2(h) * .6 + Noise2(h * 2.1 + 7) * .4;
                c *= .93 + .16 * haze;
                // Where this ray crosses the map: beside and below the hill the air sinks into night
                float3 e = GetCameraPositionWS(); float py = e.y + (i.w.y - e.y) * (-e.z / (i.w.z - e.z));
                c = lerp(half3(.010, .020, .026), c, smoothstep(6, 33, py));
                c += (Hash21(i.p.xy) - .5) / 255;                                      // hides banding
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}

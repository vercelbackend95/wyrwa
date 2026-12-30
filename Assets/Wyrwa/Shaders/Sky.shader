Shader "Wyrwa/Sky"
{
    // Only air: a painted late-day gradient, the glow of a sun out of the picture, and very wide soft haze.
    // Nothing here may ever have an edge, because an edge in the sky reads as a platform.
    // The colours come from MapLook.cs; the defaults are those of the first map.
    Properties
    {
        _Low ("Lowest air", Vector) = (.80,.40,.175,0)
        _Mid ("Haze", Vector) = (.62,.50,.36,0)
        _High ("Upper air", Vector) = (.26,.43,.44,0)
        _Top ("Zenith", Vector) = (.045,.125,.21,0)
        _Glow ("Glow of the sun", Vector) = (1,.55,.22,0)
        _SunAt ("Sun: x, y, strength, width", Vector) = (-6,92,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" } ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #include "Common.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Low, _Mid, _High, _Top, _Glow, _SunAt;
            CBUFFER_END
            struct O { float4 p : SV_POSITION; float3 w : TEXCOORD0; };
            O v(float4 p : POSITION) { O o; o.w = TransformObjectToWorld(p.xyz); o.p = TransformWorldToHClip(o.w); return o; }
            half4 f(O i) : SV_Target
            {
                float y = i.w.y;
                half3 c = lerp(_Low.rgb, _Mid.rgb, smoothstep(-30, 18, y));
                c = lerp(c, _High.rgb, smoothstep(6, 66, y)); c = lerp(c, _Top.rgb, smoothstep(48, 128, y));
                float2 s = (i.w.xy - _SunAt.xy) / float2(1.25 * _SunAt.w, 1); float d = length(s);
                c += _Glow.rgb * _SunAt.z * (.62 * exp(-d * .030) + .20 * exp(-d * .010));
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

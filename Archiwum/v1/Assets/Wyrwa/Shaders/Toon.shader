Shader "Wyrwa/Toon"
{
    Properties
    {
        _Team ("Team colour", Color) = (1,1,1,1)
        _Flash ("Flash", Color) = (1,1,1,0)
        _Tint ("Tint", Color) = (1,1,1,1)
        _Glow ("Glow", Float) = 0
        _Far ("Backdrop haze", Float) = 0
        _Line ("Outline width", Float) = 0
        _LineColor ("Outline colour", Color) = (.10,.06,.20,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Common.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Team, _Flash, _LineColor, _Tint; float _Glow, _Far, _Line;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; };
        struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; };
        V vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; return o; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            half4 frag(V i) : SV_Target
            {
                half3 n = normalize(i.n), v = normalize(GetWorldSpaceViewDir(i.ws));
                half3 c = i.c.rgb * _Tint.rgb * lerp(_Team.rgb, 1, i.c.a);
                if (_Far > .5)
                {
                    Light l = GetMainLight(); half3 r = c * (Ambient(n, 60) + l.color * Band(dot(n, l.direction)) * .8);
                    return half4(Haze(r, i.ws.z), 1);
                }
                half3 r = Lit(c, n, i.ws, 1);
                r += pow(1 - saturate(dot(n, v)), 3) * (n.y * .5 + .6) * half3(.75, .85, 1) * .45;      // sky rim
                r = lerp(r, c * 1.6, _Glow); r = lerp(r, _Flash.rgb, _Flash.a);
                return half4(r, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Outline" Tags { "LightMode"="SRPDefaultUnlit" } Cull Front
            HLSLPROGRAM
            #pragma vertex ov
            #pragma fragment of
            float4 ov(A i) : SV_POSITION
            {
                float3 w = TransformObjectToWorld(i.p.xyz), n = TransformObjectToWorldNormal(i.n);
                float4 p = TransformWorldToHClip(w + n * _Line); if (_Line <= 0) p = float4(2, 2, 2, 1); return p;
            }
            half4 of() : SV_Target { return _LineColor; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex sv
            #pragma fragment sf
            float3 _LightDirection;
            float4 sv(A i) : SV_POSITION { float3 w = TransformObjectToWorld(i.p.xyz); float4 p = TransformWorldToHClip(ApplyShadowBias(w, TransformObjectToWorldNormal(i.n), _LightDirection)); return ApplyShadowClamping(p); }
            half4 sf() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment df
            half4 df(V i) : SV_Target { return i.p.z; }
            ENDHLSL
        }
    }
}

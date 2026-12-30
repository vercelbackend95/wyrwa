Shader "Wyrwa/Foliage"
{
    // Grass, leaves, bark, relics, cloth, ropes. Vertex colour is the colour, vertex alpha how much the wind moves the point, uv the picture on it (Dress.hlsl).
    Properties { _Tint ("Tint", Color) = (1,1,1,1) _Sway ("Wind strength", Float) = 1 _Leaf ("Light passing through", Float) = .5 _Flap ("Wing beat", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Common.hlsl"
        #include "Dress.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tint; float _Sway, _Leaf, _Flap;
        CBUFFER_END
        float4 _Gust;                                                             // last explosion: x, y, age in seconds, radius
        struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; };
        struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; float2 uv : TEXCOORD2; };
        float3 Bend(float3 w, half a)
        {
            float t = _Time.y, k = a * a * _Sway; float slow = sin(t * .9 + w.x * .21 + w.y * .1) + .5 * sin(t * 2.1 + w.x * .63 + w.z), fast = sin(t * 5.3 + dot(w, float3(2.1, 1.7, 2.9)));
            w.x += k * (.13 + .15 * slow + .035 * fast); w.y += k * (.04 * fast - .03 * slow); w.z += k * .06 * sin(t * 1.7 + w.x);
            float2 d = w.xy - _Gust.xy; float l = length(d) + .01; w.xy += d / l * k * saturate(1 - l / max(_Gust.w, .1)) * exp(-_Gust.z * 3) * cos(_Gust.z * 13) * 1.1; return w;
        }
        V vert(A i)
        {
            float3 o = i.p.xyz; if (_Flap > 0) { float s = sin(_Time.y * _Flap + dot(UNITY_MATRIX_M._m03_m13, float2(7, 3))); o.y += abs(o.x) * s * .9; o.x *= 1 - .35 * abs(s); }
            V v; v.ws = Bend(TransformObjectToWorld(o), _Flap > 0 ? 0 : i.c.a); v.p = TransformWorldToHClip(v.ws); v.n = TransformObjectToWorldNormal(i.n); v.c = i.c; v.uv = i.uv; return v;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Cull Off AlphaToMask On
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
                half3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.ws), c = i.c.rgb * _Tint.rgb; half leaf = _Leaf * step(.02, i.c.a), cut = 1, shine = 0;
                DRESS_SLOPES(i.uv, i.ws); half4 p = SAMPLE_TEXTURE2D(_Leaves, sampler_Leaves, i.uv); half rim = LeafCut(p.a);
                UNITY_BRANCH if (IsTile(i.uv))
                {
                    Skin s = Dress(i.uv, dx, dy, px, py, n); c *= s.c * 2 * lerp(.70, 1.15, s.h); n = s.n; leaf = 0; shine = s.kind == 1 ? .55 : s.kind == 4 ? .10 : .16;
                }
                else if (IsLeaf(i.uv))
                {
                    cut = rim; clip(cut - .02); c *= p.rgb * 1.9; shine = .10;
                }
                else c *= .72 + .36 * Noise2(i.ws.xy * float2(23, 5) + i.ws.z * 9) + .20 * Noise2(i.ws.xy * float2(47, 31));
                half3 o = Lit(c, n, i.ws, 1); half thin = pow(1 - saturate(dot(n, v)), 2);
                o += c * half3(1.0, .80, .42) * (leaf * (.10 + .35 * thin * saturate(n.y * .5 + .6)) * SkyVis(i.ws));      // evening sun through the leaves
                o += o / max(c, .04) * (pow(saturate(dot(n, normalize(v + half3(-.45, .85, -.25)))), 22) * shine * .22);
                return half4(o, cut);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" } ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex sv
            #pragma fragment sf
            float3 _LightDirection;
            struct S { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            S sv(A i) { S o; float3 w = Bend(TransformObjectToWorld(i.p.xyz), i.c.a); float4 p = TransformWorldToHClip(ApplyShadowBias(w, TransformObjectToWorldNormal(i.n), _LightDirection)); o.p = ApplyShadowClamping(p); o.uv = i.uv; return o; }
            half4 sf(S i) : SV_Target { if (IsLeaf(i.uv)) clip(SAMPLE_TEXTURE2D(_Leaves, sampler_Leaves, i.uv).a - .4); return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment df
            half4 df(V i) : SV_Target { if (IsLeaf(i.uv)) clip(SAMPLE_TEXTURE2D(_Leaves, sampler_Leaves, i.uv).a - .42); return i.p.z; }
            ENDHLSL
        }
    }
}

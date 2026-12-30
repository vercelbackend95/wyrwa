Shader "Wyrwa/Fx"
{
    // Soft round sprites for smoke, sparks, glows and rings. Vertex colour; alpha premultiplied.
    // Red over 1 is not needed: _Add moves from smoke (0) to pure light (1).
    Properties { _Add ("Additive", Range(0,1)) = 0 _Shape ("0 puff, 1 glow, 2 ring", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" } ZWrite Off Cull Off Blend One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #include "Common.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Add, _Shape;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; }; struct O { float4 p : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
            O v(A i) { O o; o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv * 2 - 1; o.c = i.c; return o; }
            half4 f(O i) : SV_Target
            {
                float d = length(i.uv); half a; half3 c = i.c.rgb;
                if (_Shape < .5) { a = smoothstep(1, .90, d); c *= lerp(.72, 1.12, smoothstep(-.7, .6, i.uv.y - i.uv.x * .5)); }   // drawn puff with a lit top
                else if (_Shape < 1.5) { a = pow(saturate(1 - d), 2.2); }
                else { a = smoothstep(1, .96, d) * smoothstep(.70, .88, d); }
                a *= i.c.a; return half4(c * a, a * (1 - _Add));
            }
            ENDHLSL
        }
    }
}

// Clear ice: the crystals of the wall, the block round somebody frozen, falling icicles and splinters.
// Lit like everything else, with light of its own so it can be read in a dark tunnel. Lies in Resources, so a build always has it.
// Alpha is premultiplied: a white edge covers what is behind it, the middle of the block lets it through.
Shader "Wyrwa/Ice"
{
    Properties
    {
        _Color ("Colour", Color) = (.78,.96,.94,1)
        _See ("How much one sees through it", Range(0,1)) = 0
        _Crack ("Cracked", Range(0,1)) = 0
        _Lift ("Own light", Float) = .16
        _Size ("Size of the pattern", Float) = 1
        [Enum(Off,0,On,1)] _ZW ("Write depth", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" } ZWrite [_ZW] Cull Back Blend One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Assets/Wyrwa/Shaders/Common.hlsl"
            #include "Assets/Wyrwa/Resources/Art/Fx/Ice.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; float _See, _Crack, _Lift, _Size, _ZW;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float3 o : TEXCOORD2; float3 eye : TEXCOORD3; };
            V vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.o = i.p.xyz; o.eye = TransformWorldToObject(_WorldSpaceCameraPos); return o; }
            half4 frag(V i) : SV_Target
            {
                half3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.ws); half ndv = saturate(dot(n, v)), edge = pow(1 - ndv, 2.5); float3 look = normalize(i.o - i.eye);
                // Two flaws at different depths inside: they slide against each other when the camera or the piece moves
                float2 a = Flat(i.o) * _Size, b = Flat(i.o + look * .16) * _Size, c = Flat(i.o + look * .34) * _Size;
                half veil = Noise2(b * 3.1 + 4) * .6 + Noise2(c * 6.3) * .4, line1 = Flaw(b * 2.3, .035), line2 = Flaw(c * 3.7 + 9, .05) * .5, snow = Noise2(a * 9) * Noise2(a * 23 + 7);
                half burst = _Crack * smoothstep(.02 + .13 * _Crack, .0, abs(Noise2(a * 4.1 + 2) + Noise2(a * 9.7) * .35 - .66)); half white = saturate(edge * 1.5 + (.35 - .35 * _See) * saturate(n.y + .2) + line1 * .55 + line2 * .4 + burst + smoothstep(.35, .7, snow) * .5 + smoothstep(.45, .95, n.y) * .35);
                half open = SkyVis(i.ws); half3 body = lerp(half3(.040, .085, .110), half3(.170, .270, .300), saturate(.10 + veil * .8)); body = lerp(body, half3(.32, .43, .47), white) * (_Color.rgb * 1.1);      // cold and dark enough to stay ice in the warm evening sun
                half3 l = Lit(body, n, i.ws, 1) + Lit(body * .35, -n, i.ws, .7) + body * _Lift * lerp(3.4, .7, open);
                l += Gleam(n, v, i.ws, 46) * (1.1 + .9 * white);
                half cover = lerp(1, saturate(.20 + veil * .16 + white * .85), _See); return half4(l * cover, cover);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" } ColorMask 0 ZWrite On
            HLSLPROGRAM
            #pragma vertex sv
            #pragma fragment sf
            #include "Assets/Wyrwa/Shaders/Common.hlsl"
            float3 _LightDirection;
            float4 sv(float4 p : POSITION, float3 n : NORMAL) : SV_POSITION { float4 q = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(p.xyz), TransformObjectToWorldNormal(n), _LightDirection)); return ApplyShadowClamping(q); }
            half4 sf() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}

Shader "Wyrwa/Terrain"
{
    Properties
    {
        _Tiles ("Material tiles", 2DArray) = "" {}
        [NoScaleOffset] _Grid ("Density, material, moss, depth", 2D) = "black" {}
        _Back ("Back wall", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Common.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Back;
        CBUFFER_END
        TEXTURE2D_ARRAY(_Tiles); SAMPLER(sampler_Tiles); TEXTURE2D(_Grid); SAMPLER(sampler_Grid);
        struct A { float4 p : POSITION; float3 n : NORMAL; };
        struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; };
        V vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); return o; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            static const float2 GRID = float2(449, 257);

            half3 Tile(int m, float2 uv, float y)
            {
                half3 c = SAMPLE_TEXTURE2D_ARRAY(_Tiles, sampler_Tiles, uv * .25, m).rgb;
                if (m == 0) { c *= LevelTint(y) * 1.02; c *= .90 + .20 * Noise2(uv * .35); }
                else if (m == 1) c *= lerp(half3(.80, .78, 1.0), half3(1.06, .96, .92), smoothstep(5, 34, y));
                return c;
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 n = normalize(i.n); float3 ws = i.ws;
                // Colour source: front faces use x,y. Walls use depth so the stones wrap around the edge.
                float2 uv = abs(n.z) > .5 ? ws.xy : abs(n.y) > abs(n.x) ? float2(ws.x, ws.z + ws.y) : float2(ws.z + ws.x, ws.y);
                float2 in2 = ws.xy - n.xy * .20;                                   // look a little inside the ground
                float2 wob = (float2(Noise2(ws.xy * 2.1), Noise2(ws.xy * 2.1 + 17)) - .5) * .30;
                float2 g = (in2 + wob) * 4; float2 b = floor(g), f = g - b;
                // Material of the four nearest nodes; blend only where they differ
                int4 ms; int2 mx = int2(448, 256);
                ms.x = (int)(LOAD_TEXTURE2D(_Grid, clamp(int2(b), 0, mx)).g * 255 + .5); ms.y = (int)(LOAD_TEXTURE2D(_Grid, clamp(int2(b) + int2(1, 0), 0, mx)).g * 255 + .5);
                ms.z = (int)(LOAD_TEXTURE2D(_Grid, clamp(int2(b) + int2(0, 1), 0, mx)).g * 255 + .5); ms.w = (int)(LOAD_TEXTURE2D(_Grid, clamp(int2(b) + 1, 0, mx)).g * 255 + .5);
                int m = f.y < .5 ? (f.x < .5 ? ms.x : ms.y) : (f.x < .5 ? ms.z : ms.w);
                // Built things keep straight edges; only natural ground blends with a rough border
                int2 q = clamp(int2(floor(in2 * 4 + .5)), 0, mx); int plain = (int)(LOAD_TEXTURE2D(_Grid, q).g * 255 + .5);
                if ((plain >= 2 && plain <= 4) || (m >= 2 && m <= 4)) m = plain;
                half3 c = Tile(m, uv, ws.y);
                float2 guv = (ws.xy * 4 + .5) / GRID;
                half4 grid = SAMPLE_TEXTURE2D(_Grid, sampler_Grid, guv);

                if (_Back > .5)
                {
                    c = lerp(dot(c, half3(.3, .5, .2)).xxx, c, .60); c = lerp(c, .42, .35) * half3(.27, .20, .38);
                    half3 r = Lit(c, half3(0, .2, -.98), ws, 1.5);
                    return half4(r, 1);
                }
                bool isFront = n.z < -.5;
                // Moss grows on original dirt surfaces and hangs over the edge in uneven drips
                half moss = SAMPLE_TEXTURE2D(_Grid, sampler_Grid, ((ws.xy + float2(0, -.12)) * 4 + .5) / GRID).b;
                float drip = .34 + .34 * abs(frac(ws.x * .9 + Noise2(ws.xx * .7) * 1.3) * 2 - 1) + .16 * Noise2(ws.xx * 3);
                float below = grid.a * 255 * .125 * .25;                             // distance under open air, in units
                half onTop = smoothstep(.35, .6, n.y);
                half covered = moss > .3 && m == 0 ? saturate(max(onTop, step(below, drip) * step(-.2, n.y))) : 0;
                half3 green = lerp(half3(.10, .62, .56), half3(.38, .93, .68), saturate(1 - below / .7) * .75 + .35 * Noise2(ws.xz * 2.3 + ws.y));
                half edge = covered * smoothstep(.13, .0, drip - below) * (1 - onTop);
                c = lerp(c, green * (1 - .35 * edge), covered);
                // Dark ink line and a light lip near every edge keep the silhouette readable on a phone
                if (isFront) { half d = grid.r; c *= lerp(.62, 1, smoothstep(.50, .74, d)); c = lerp(c, dot(c, half3(.4, .4, .2)) * lerp(half3(1, 1, 1), LevelTint(ws.y), .6), .22); c *= 1 - .38 * saturate((below - .6) / 6.5); }
                half3 r = Lit(c, n, ws, 1);
                if (!isFront) r *= lerp(1, .55, saturate((ws.z - .6) / 3.2));
                return half4(r, 1);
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
            float4 sv(A i) : SV_POSITION { float3 w = TransformObjectToWorld(i.p.xyz); float4 p = TransformWorldToHClip(ApplyShadowBias(w, TransformObjectToWorldNormal(i.n), _LightDirection)); return ApplyShadowClamping(p); }
            half4 sf() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment df
            half4 df(V i) : SV_Target { return i.p.z; }
            ENDHLSL
        }
    }
}

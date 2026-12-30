Shader "Wyrwa/Water"
{
    // Two pieces of Aqua's water that are painted by formula: the wall of water around his board, and the jet from his hands. His waves and all free water are in Flood.shader.
    // It lies in a Resources folder, so it is part of every build without touching the project settings.
    Properties { _Kind ("2 shield, 3 jet", Float) = 2 _Grow ("Height 0..1", Float) = 1 _Tear ("Falling apart 0..1", Float) = 0 _Flow ("Its own clock", Float) = 0 _Hit ("Last blow: direction xy, age", Vector) = (1,0,9,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" } ZWrite Off Cull Off Blend One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #pragma target 3.5
            #include "Assets/Wyrwa/Shaders/Common.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Hit; float _Kind, _Grow, _Tear, _Flow;
            CBUFFER_END
            TEXTURE2D(_FxNoise); SAMPLER(sampler_FxNoise);          // r billows, g fine grain, ba slope of r
            float4 _Blast[4];
            struct A { float4 p : POSITION; float4 uv : TEXCOORD0; };          // see the two branches below; w: opacity
            struct O { float4 p : SV_POSITION; float4 uv : TEXCOORD0; half3 amb : TEXCOORD1; half3 sun : TEXCOORD2; half3 fire : TEXCOORD3; };
            O v(A i)
            {
                O o; float3 w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(w); o.uv = i.uv; o.amb = Ambient(half3(0, .4, -.9), w.y); half s = SkyVis(w); o.amb *= lerp(.55, 1, s); o.sun = GetMainLight().color * s;
                half3 sum = 0; for (int k = 0; k < 4; k++) { float2 d = _Blast[k].xy - w.xy; sum += half3(1.6, .8, .4) * (_Blast[k].w / (1 + dot(d, d) * .22)); } o.fire = sum; return o;
            }
            half4 N0(float2 p) { return SAMPLE_TEXTURE2D_LOD(_FxNoise, sampler_FxNoise, p, 1); }      // around a circle: no seam where the angle jumps
            half4 N(float2 p) { return SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, p); }

            // Colours of the sea, from the dark belly to the thin lip with the light behind it
            static const half3 Deep = half3(.006, .050, .120), Mid = half3(.012, .200, .400), Thin = half3(.10, .66, .80), White = half3(.80, .93, 1.0);

            half4 f(O i) : SV_Target
            {
                float2 p = i.uv.xy; float lay = i.uv.z, t = _Flow; half3 light = i.amb * .72 + lerp(i.sun, dot(i.sun, half3(.3, .5, .2)), .6) * .20 + i.fire * .5; light = clamp(light, half3(.36, .42, .46), 1.5);      // water keeps a gleam of its own, so it reads in the deepest tunnel
                if (_Kind > 2.5)
                {   // the jet. p.x: how far from his hands, in units; p.y: across, -1 to 1; lay: 0 at the hands .. 1 at the end. Water pressed so hard that it stays together, with threads winding around it as they race along, torn by the air more and more, white where it strikes
                    float u = lay, run = p.x - t * 21; half4 a = N(float2(run * .060, p.y * .13 + t * .12)), b = N(float2(run * .150 + .37, p.y * .30 - t * .17) + (a.ba - .5) * .16), c = N(float2(run * .37, p.y * .62 + .21) + (b.ba - .5) * .22);
                    half torn = b.r * .48 + c.r * .40 + (a.r - .5) * .35, fresh = smoothstep(0, .30, u); float y = p.y + (a.r - .5) * .34 * fresh + (b.r - .5) * .12, wide = lerp(.40, .50, u) + (torn - .45) * lerp(.12, .62, u), d = abs(y), r = d / max(wide, .05), ny = clamp(y / max(wide, .05), -1, 1);
                    // the body: dark water between bright threads that wind around it, thin and lit through at its edges
                    half body = smoothstep(1, .86 - fwidth(r), r), wind = N(float2(run * .11 + ny * .16, ny * .20 + t * .55 + p.x * .10)).r, thread = smoothstep(.44, .70, wind * .60 + b.r * .42), vein = smoothstep(.085, .0, abs(c.r * .55 + wind * .45 - .47)), rimW = smoothstep(.50, 1, r);
                    half3 col = lerp(Deep, Mid, saturate(thread * .9 + b.r * .45)); col = lerp(col, Thin, saturate(rimW * .55 + thread * thread * .45)); col = col * light * 1.55 + Thin * light * vein * .55; col *= lerp(.50, 1.30, smoothstep(-.95, .75, ny + (b.r - .5) * .5)); half high = smoothstep(.24, .0, abs(ny - .42 - (b.r - .5) * .45)) * smoothstep(.34, .58, b.r * .6 + c.r * .4); col += White * light * high * 1.1;
                    half fo = smoothstep(.50, .80, torn * .62 + rimW * .34 + u * u * .50 + .05 + (c.g - .5) * .22), fold = saturate(.62 + (c.b - .5) * 1.4 + (c.a - .5) * -1.5 + (b.a - .5) * -.8 - ny * -.18); col = lerp(col, lerp(half3(.12, .42, .58), White, fold) * light, fo * .94);
                    half al = body * lerp(.93, .97, fo);          // around it: spray that the air tears off, more and more towards the end
                    half fringe = smoothstep(1, .35, d) * smoothstep(.40, .62, c.r * .55 + b.r * .35 + (1 - d) * .16 + u * .08) * fresh * (.30 + .70 * u), veil = smoothstep(1, .25, d) * (.06 + .20 * u) * a.r * fresh, off = saturate(fringe * .80 + veil) * (1 - al);
                    half3 mist = lerp(Thin, White, saturate(fringe + .35)) * light * .95; al *= i.uv.w; off *= i.uv.w; return half4(col * al + mist * off, al + off * .8);
                }
                {   // the shield: p from -1 to 1. A film of water thrown around him, thick at the rim, running round and round; blows send rings through it
                    float d = length(p), an = atan2(p.y, p.x); half4 a = N0(float2(an * .47746 + t * .55, d * .55 - t * .10)), b = N0(float2(an * .95493 - t * .32, d * 1.3 + .4) + (a.ba - .5) * .22), c = N(p * .9 + (b.ba - .5) * .35 + float2(t * .1, -t * .35));
                    float2 h = _Hit.xy; float hd = length(p - h * .9), wave = sin(hd * 16 - _Hit.z * 30) * exp(-hd * 1.7) * saturate(1 - _Hit.z * 2.2);
                    float e = d + (a.r - .5) * .13 + (b.r - .5) * .06 + wave * .035, rim = smoothstep(.52, .93, e) * smoothstep(1.0, .955, e), edge = smoothstep(.80, .90, e) * smoothstep(1.0, .95, e);
                    half veins = smoothstep(.10, .0, abs(b.r - .52)) * smoothstep(.25, .85, e), lace = smoothstep(.58, .70, c.g * .55 + b.r * .5) * edge * (.25 + .75 * saturate(dot(p, h))), front = saturate(dot(p / max(d, .01), h) * .5 + .5);
                    half al = (.05 + .42 * rim * rim + .30 * veins * rim + edge * .16) * (.22 + .78 * front * front) + abs(wave) * .30 + lace * .5; al *= smoothstep(1.0, .955, e); half gleam = pow(saturate(1 - length(p - float2(-.40, .66)) * 2.1), 3) * (.5 + b.r);
                    half3 col = lerp(Mid, Thin, saturate(rim * .9 + veins * .5 + wave)) * light * 1.5 + White * light * (lace * .9 + edge * .10 + gleam * .7 + max(0, wave) * .9 + veins * rim * .25); al = saturate(al + gleam * .3) * i.uv.w * _Grow; return half4(col * al, al * .92);
                }
            }
            ENDHLSL
        }
    }
}

Shader "Wyrwa/Water"
{
    // Aqua's water, painted by formula: the big breaking wave, the swell he rides on, the wall of water around his board, and the jet from his hands.
    // The sheets hug the ground (WaterSheet in AquaStage.cs builds them); every wave is drawn as several sheets one behind the other, so it has depth from this side view.
    // It lies in a Resources folder, so it is part of every build without touching the project settings.
    Properties { _Kind ("0 breaker, 1 swell, 2 shield, 3 jet", Float) = 0 _Grow ("Height 0..1", Float) = 1 _Tear ("Falling apart 0..1", Float) = 0 _Flow ("Its own clock", Float) = 0 _Hit ("Last blow: direction xy, age", Vector) = (1,0,9,0) }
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
            struct A { float4 p : POSITION; float4 uv : TEXCOORD0; };          // forward and up in wave heights, layer (0 back .. 1 front), opacity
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
                    half3 col = lerp(Deep, Mid, saturate(thread * .9 + b.r * .45)); col = lerp(col, Thin, saturate(rimW * .55 + thread * thread * .45)); col = col * light * 1.55 + Thin * light * vein * .55; half high = smoothstep(.20, .0, abs(ny - .38 - (b.r - .5) * .55)) * smoothstep(.40, .62, b.r * .6 + c.r * .4); col += White * light * high * .8;
                    half fo = smoothstep(.50, .80, torn * .62 + rimW * .30 + u * u * .42 + (c.g - .5) * .22), fold = saturate(.62 + (c.b - .5) * 1.4 + (c.a - .5) * -1.5 + (b.a - .5) * -.8 - ny * -.18); col = lerp(col, lerp(half3(.12, .42, .58), White, fold) * light, fo * .94);
                    half al = body * lerp(.93, .97, fo);          // around it: spray that the air tears off, more and more towards the end
                    half fringe = smoothstep(1, .35, d) * smoothstep(.40, .62, c.r * .55 + b.r * .35 + (1 - d) * .16 + u * .08) * fresh * (.30 + .70 * u), veil = smoothstep(1, .25, d) * (.06 + .20 * u) * a.r * fresh, off = saturate(fringe * .80 + veil) * (1 - al);
                    half3 mist = lerp(Thin, White, saturate(fringe + .35)) * light * .95; al *= i.uv.w; off *= i.uv.w; return half4(col * al + mist * off, al + off * .8);
                }
                if (_Kind > 1.5)
                {   // the shield: p from -1 to 1. A film of water thrown around him, thick at the rim, running round and round; blows send rings through it
                    float d = length(p), an = atan2(p.y, p.x); half4 a = N0(float2(an * .47746 + t * .55, d * .55 - t * .10)), b = N0(float2(an * .95493 - t * .32, d * 1.3 + .4) + (a.ba - .5) * .22), c = N(p * .9 + (b.ba - .5) * .35 + float2(t * .1, -t * .35));
                    float2 h = _Hit.xy; float hd = length(p - h * .9), wave = sin(hd * 16 - _Hit.z * 30) * exp(-hd * 1.7) * saturate(1 - _Hit.z * 2.2);
                    float e = d + (a.r - .5) * .13 + (b.r - .5) * .06 + wave * .035, rim = smoothstep(.52, .93, e) * smoothstep(1.0, .955, e), edge = smoothstep(.80, .90, e) * smoothstep(1.0, .95, e);
                    half veins = smoothstep(.10, .0, abs(b.r - .52)) * smoothstep(.25, .85, e), lace = smoothstep(.58, .70, c.g * .55 + b.r * .5) * edge * (.25 + .75 * saturate(dot(p, h))), front = saturate(dot(p / max(d, .01), h) * .5 + .5);
                    half al = (.05 + .42 * rim * rim + .30 * veins * rim + edge * .16) * (.22 + .78 * front * front) + abs(wave) * .30 + lace * .5; al *= smoothstep(1.0, .955, e); half gleam = pow(saturate(1 - length(p - float2(-.40, .66)) * 2.1), 3) * (.5 + b.r);
                    half3 col = lerp(Mid, Thin, saturate(rim * .9 + veins * .5 + wave)) * light * 1.5 + White * light * (lace * .9 + edge * .10 + gleam * .7 + max(0, wave) * .9 + veins * rim * .25); al = saturate(al + gleam * .3) * i.uv.w * _Grow; return half4(col * al, al * .92);
                }
                p.x += (lay - .5) * .16; p.y /= max(.05, _Grow); float push = lay * 3.7;
                half4 big = N(p * float2(.17, .21) + float2(-t * .13 + push, t * .05)); float2 w2 = (big.ba - .5); half4 mid = N(p * float2(.52, .60) + w2 * .30 + float2(-t * .30 + push, -t * .12)); p += w2 * .10 + (mid.ba - .5) * .045;

                // ---- the shape: how deep this point lies in the water (body), measured in wave heights; s runs with the flow, n across it
                float body, s, n, lip = 0, tube = 0, crest; bool swell = _Kind > .5; float2 c = swell ? float2(-.30, .74) : float2(.40, .53); float Ri = swell ? .20 : .37, tip = swell ? .35 : -.75, wide = swell ? .085 : .150;
                float2 q = (p - c) * float2(swell ? .85 : .90, 1); float r = length(q), th = atan2(q.y, q.x), top; if (th < -1.9) th += 6.28319;          // the seam of the angle lies under the floor
                float x0 = c.x - .06; if (p.x < x0) top = (c.y + Ri + wide) * exp(-pow(max(0, x0 - p.x) / (swell ? 1.75 : 1.05), 1.55)); else top = 9;
                float floorY; if (swell) { float u = saturate((p.x - c.x) / 1.55); floorY = (c.y - Ri + .03) * pow(1 - u, 1.7) - .012; } else floorY = .17 * smoothstep(1.62, .70, p.x) + .02 * sin(p.x * 11 - t * 9) - .015;
                float inBack = min(top - p.y, max(r - Ri, floorY - p.y)); float k = saturate((1.5708 - th) / (1.5708 - tip)), wLip = wide * pow(1 - k, .62) + .008 * k, inLip = th <= 1.62 && th > tip ? wLip * .5 - abs(r - (Ri + wLip * .5)) : -1;
                if (p.x < x0) body = inBack; else body = max(inLip, floorY - p.y);
                bool inside = r < Ri && p.y > floorY && p.x > c.x - Ri * 1.2; tube = inside ? saturate((Ri - r) * 14) * smoothstep(Ri * .95, -Ri * .55, q.x) : 0;
                float curl = smoothstep(Ri + wide * 2.6, Ri + wide * .5, r) * smoothstep(-.1, .2, p.y - floorY); s = lerp(p.x * .9 + p.y * .5, -th * .42, curl); float join = smoothstep(x0 - .70, x0, p.x) * smoothstep(.15, 0, p.y - floorY), deepIn = lerp(top - p.y, floorY - p.y, join);      // the back of the wave melts into its front, no line between them
                n = lerp(p.x < x0 ? deepIn : floorY - p.y, r - Ri, curl); crest = p.x < x0 ? deepIn : inLip > floorY - p.y ? Ri + wLip - r : floorY - p.y;

                // ---- what the water looks like: long threads drawn up the face and over the lip, veins of foam that tear open, small glitter
                half4 thr = N(float2(s * .75 - t * .62, n * 2.3 + push) + (mid.ba - .5) * .10), fine = N(float2(s * 1.9 - t * 1.15, n * 5.2 - push) + (thr.ba - .5) * .16), lac = N(p * 1.45 + (mid.ba - .5) * .28 + float2(-t * .42, push));
                half thin = exp(-max(0, crest) * 5.5), threads = smoothstep(.44, .72, thr.r * .62 + fine.r * .42), vein = smoothstep(.075, .0, abs(lac.r - .5 + (fine.r - .5) * .22)) * smoothstep(.62, .25, crest);
                half3 col = lerp(Deep, Mid, saturate(threads * .75 + mid.r * .45)); col = lerp(col, Thin, saturate(thin * .62 + threads * thin * .5 + (p.y - .45) * .22)); col *= .55 + .55 * thr.r + .55 * threads;
                half shine = smoothstep(.62, .80, fine.r) * smoothstep(.45, .75, thr.g) * (.35 + .65 * thin);                       // light that breaks on the threads

                // ---- foam: the crest, the end of the lip, the boiling foot of the wave
                half boil = lac.r * .5 + fine.r * .32 + lac.g * .24, along = p.x < x0 ? smoothstep(-1.5, min(.1, x0), p.x) : 1, fc = smoothstep(.13 + .10 * _Tear, .0, crest + (boil - .5) * .22) * along, fl = p.x >= x0 && inLip > -1 ? smoothstep(.30, .95, k + (boil - .5) * .6) : 0;
                half foot = smoothstep(.30, .02, p.y + (boil - .5) * .42 - (swell ? 0 : .10 * smoothstep(.1, 1.0, p.x))) * (swell ? .75 : smoothstep(-1.9, .5, p.x)), fo = saturate(max(max(fc, fl), foot) + vein * .55 + (swell ? smoothstep(.10, 0, floorY - p.y) * join * smoothstep(.40, .55, boil) : 0));
                fo = smoothstep(.18, .75, fo * (.55 + boil * .9)); half fold = saturate(.62 + (lac.b - .5) * 1.1 + (lac.a - .5) * -1.3 + (fine.a - .5) * -.6 + (lac.r - .5) * .7);         // foam has little hills of its own
                half3 foam = lerp(half3(.10, .36, .54), White, fold * fold * (3 - 2 * fold));
                col = lerp(col * 1.55 * light, foam * light * .98, fo) + White * light * shine * .55 * (1 - fo * .7) + Thin * thin * (1 - fo) * (.10 + i.sun * .22);

                // ---- edge: torn, never smooth
                float torn = body + (boil - .52) * (.05 + .10 * fo) + .006, px = fwidth(p.y) * 1.2 + .004; half al = smoothstep(0, px + .012, torn) * lerp(.86, .97, fo); al *= lerp(1, .80, thin * (1 - fo));
                half4 tw = N(float2(th * .36 - t * .55, r * 1.5 + push));
                if (inside && al < .95)
                {   // looking into the tube: its far wall, dark and streaked, open towards the front
                    half3 back = lerp(Deep * .8, Mid * .9, smoothstep(.35, .75, tw.r)) * light * 1.3 + Thin * light * smoothstep(.60, .78, tw.r) * .30 * smoothstep(0, Ri, r); half ta = tube * .82; col = lerp(back, col, al); al = al + ta * (1 - al);
                }
                // front sheet: only the water in front of the feet, so nobody inside the wave disappears. Back sheets: darker and calmer
                if (lay > .9) al *= smoothstep(swell ? .50 : .62, .12, p.y + (boil - .5) * .35) * .80; else col *= lerp(.52, 1, saturate(lay * 1.35));
                if (swell) al *= smoothstep(-2.45, -1.2, p.x); else al *= smoothstep(-2.45, -1.4, p.x);
                al *= smoothstep(_Tear * 1.25 - .22, _Tear * 1.25 + .02, boil * .9 + .06 + (1 - _Tear) * .4) * i.uv.w; return half4(col * al, al);
            }
            ENDHLSL
        }
    }
}

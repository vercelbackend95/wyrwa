Shader "Wyrwa/Flood"
{
    // All free water of the match: the waves of Aqua and everything that becomes of them. WaterField.cs pours it into two small pictures:
    // _FloodA: r how much water, g foam, ba speed. _FloodB: r water above this place, g air between it and the ground (both up to 2.55 units), b hollow of a breaking wave, a 1 in a body of water .. 0 a single drop.
    // The sheets show the same water at different depths. The surface, the threads that run with the current, foam and light are worked out here.
    Properties { _FloodA ("Water", 2D) = "black" {} _FloodB ("Depth", 2D) = "black" {} _Flow ("Its own clock", Float) = 0 _CellSize ("Size of a cell", Float) = .1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" } ZWrite Off Cull Off Blend One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #pragma target 3.5
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Assets/Wyrwa/Shaders/Common.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Flow, _CellSize;
            CBUFFER_END
            TEXTURE2D(_FloodA); SAMPLER(sampler_FloodA); TEXTURE2D(_FloodB); SAMPLER(sampler_FloodB); TEXTURE2D(_FxNoise); SAMPLER(sampler_FxNoise);          // noise: r billows, g fine grain, ba slope of r
            float4 _Blast[4];
            struct A { float4 p : POSITION; float4 uv : TEXCOORD0; };
            struct O { float4 p : SV_POSITION; float4 uv : TEXCOORD0; float3 ws : TEXCOORD1; };
            O v(A i) { O o; o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.uv = i.uv; return o; }
            half4 N(float2 p) { return SAMPLE_TEXTURE2D_LOD(_FxNoise, sampler_FxNoise, p, 0); }
            half4 Nm(float2 p) { return SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, p); }
            // the noise is laid down turned, once to each side (Rb undoes Ra): its squares would show on something as smooth as water
            float2 Ra(float2 p) { return float2(p.x * .82 - p.y * .572, p.x * .572 + p.y * .82); }
            float2 Rb(float2 p) { return float2(p.x * .82 + p.y * .572, p.y * .82 - p.x * .572); }
            #define FA(u) SAMPLE_TEXTURE2D_LOD(_FloodA, sampler_FloodA, u, 0)
            static const float2 Texel = float2(1.0 / 288, 1.0 / 160);
            static const half3 Deep = half3(.004, .045, .125), Mid = half3(.010, .185, .400), Thin = half3(.075, .62, .78), White = half3(.86, .96, 1.0);

            // The skin of water that lies on the ground, seen from above
            half4 Skin(O i)
            {
                float tall = -1 - i.uv.z, t = _Flow; bool under = i.uv.w < .5; float3 ws = i.ws; float2 w = float2(ws.x, ws.z * 1.15), uv = i.uv.xy; half4 a = FA(uv); float run = (a.b - .498) * 56.2; half white = a.g, quick = saturate(abs(run) / 9), still = 1 - smoothstep(1.2, 4.0, length((a.ba - .498) * 56.2));
                const float Life = .4; float f0 = frac(t / Life), f1 = frac(t / Life + .5); half mixB = abs(f0 * 2 - 1); float2 s0 = float2(run * (f0 - .5) * Life, 0) + floor(t / Life) * .37, s1 = float2(run * (f1 - .5) * Life, 0) + floor(t / Life + .5) * .37 + .5, drift = float2(t * .05, t * .035);
                half4 big = lerp(Nm((w - s0) * .24 + drift), Nm((w - s1) * .24 + drift), mixB), fine = lerp(Nm((w - s0) * .85 - drift), Nm((w - s1) * .85 - drift), mixB);
                float2 sd = w * .13 + .31; float d = tall + ((N(sd).r - .5) * .62 + (N(sd * 2.7).r - .5) * .22) * smoothstep(.65, .15, tall) * saturate(tall * 16) + (fine.r - .5) * .10 * quick * saturate(tall * 7) - .055, soft = clamp(fwidth(d), .006, .06) + .025; half al = smoothstep(-soft, soft, d) * (under ? smoothstep(.55, .95, tall) : max(smoothstep(1.05, .60, tall), still)); al *= under ? saturate(i.uv.w * 2.5) : saturate(i.uv.w - 1); if (al < .01) discard;          // steep: it falls there, it does not lie
                half3 n = normalize(half3((big.b - .5) * .8 + (fine.b - .5) * .6, 1, (big.a - .5) * .8 + (fine.a - .5) * .6)); Light sun = GetMainLight(); half open = SkyVis(float3(ws.x, ws.y + .5, 0)); half3 sc = sun.color * (saturate(dot(n, sun.direction) * .7 + .3) * open), light = clamp(Ambient(half3(0, .8, -.5), open) * .85 + sc * .30, half3(.42, .50, .56), 1.6), view = normalize(_WorldSpaceCameraPos - ws);
                half thick = 1 - exp(-max(d, 0) * 4.5), net = smoothstep(.06, .0, abs(big.r * .5 + fine.r * .5 - .48)); half3 r = lerp(Thin * .42, lerp(Mid, Deep, .35), saturate(thick * 1.1)) * (.45 + 1.0 * fine.r) * light * 1.35 + Thin * net * light * .22;
                half fres = pow(1 - saturate(dot(n, view)), 3); r = lerp(r, lerp(half3(.07, .12, .16), half3(.40, .66, .78), open), saturate(fres * .16 * (.5 + big.r))); half sp = pow(saturate(dot(n, normalize(sun.direction + view))), 60); r += (sc * .5 + .12) * sp * open;
                half cell = big.r * .4 + fine.r * .6, need = lerp(.80, .42, saturate(white * .8 + quick * .10)), fo = smoothstep(need, need + .10, cell) * smoothstep(.04, .3, white + quick * .2); fo = max(fo, smoothstep(.05, .015, d) * .55 * (.3 + .7 * quick)); r = lerp(r, White * max(light, half3(.62, .68, .72)) * (.72 + .5 * fine.r), fo * .9);
                if (under) { r = lerp(Deep, Mid, .25 + .6 * fine.r) * light * 1.1; return half4(r, 1) * (al * .82); }
                half see = al * lerp(lerp(.50, .94, thick), .96, max(fo, fres * .6)); return half4(r * see, see);
            }

            half4 f(O i) : SV_Target
            {
                if (i.uv.z < -.5) return Skin(i); float lay = round(i.uv.z * 2) * .5, t = _Flow; float2 w = i.ws.xy, uv = i.uv.xy; half front = step(.95, lay);
                half4 a0 = FA(uv); half4 b0 = SAMPLE_TEXTURE2D_LOD(_FloodB, sampler_FloodB, uv, 0); if (a0.r < .02 && b0.b < .02) discard;
                float2 vel = ((FA(uv + Texel * float2(1.2, .5)).ba + FA(uv - Texel * float2(1.2, .5)).ba) * .5 - .4980) * (56.2 - 56.2 * b0.b); float speed = length(vel), quick = saturate(speed / 11);

                // A pattern that is carried by the current: two copies, each swept along for a moment and then laid down anew while the other one shows
                const float Life = .30; float f0 = frac(t / Life), f1 = frac(t / Life + .5), k0 = floor(t / Life) * .37, k1 = floor(t / Life + .5) * .37 + .5; half mixB = abs(f0 * 2 - 1);
                float2 c0 = w - vel * (f0 - .5) * Life, c1 = w - vel * (f1 - .5) * Life, side = float2(lay * 2.7, lay * 1.3);
                half4 big = Nm(Ra(w) * .15 + side - float2(t * .07, t * .05)), m0 = lerp(Nm(Ra(c0) * .42 + side + k0), Nm(Ra(c1) * .42 + side + k1), mixB), m1 = lerp(Nm(Rb(c0) * 1.05 - side + k0), Nm(Rb(c1) * 1.05 - side + k1), mixB);
                big.ba = Rb(big.ba - .5) + .5; m0.ba = Rb(m0.ba - .5) + .5; m1.ba = Ra(m1.ba - .5) + .5;

                // the surface, bent and torn by the pattern: a calm pool stays smooth, a breaking wave does not
                float2 bend = b0.a * ((big.ba - .5) * .30 + (m0.ba - .5) * .26 + (m1.ba - .5) * .10) * (.10 + 1.15 * quick * quick + .25 * a0.g); float2 q = uv + bend / _CellSize * Texel; q.y += (sin(w.x * 1.7 + t * 2.1 + lay * 9) * .5 + sin(w.x * 3.9 - t * 3.3 + lay * 5) * .3) * .035 / _CellSize * Texel.y;
                half4 fa = FA(q); half4 b = SAMPLE_TEXTURE2D_LOD(_FloodB, sampler_FloodB, q, 0); float d = fa.r * 2.008; half white = fa.g;
                float2 g = float2(FA(q + float2(Texel.x * 1.6, 0)).r - fa.r, FA(q + float2(0, Texel.y * 1.6)).r - fa.r) * 2.6;
                if (abs(lay - .5) > .2) d *= smoothstep(.25, .8, b.a);          // a single drop is there once, not on every sheet
                half still = (1 - smoothstep(1.2, 4.0, speed)) * b0.a;          // water that has come to rest: one clear front, one calm surface
                if (front < .5) d *= 1 - smoothstep(.75, 1, still) * .9; if (front < .5) d *= smoothstep(.45, 1.0, (b.r + b.g) * 2.55 + quick * .1);          // what lies flat on the ground is drawn as a skin
                d += (m1.r - .5) * .16 * quick * b.a; float cut = .40, soft = clamp(fwidth(d), .015, .2); half al = smoothstep(cut - soft, cut + soft, d), inside = smoothstep(cut, cut + .62, d);

                // which way the skin looks: outwards at the edges, rippled everywhere
                half3 n = normalize(half3(-g * 1.5 * (1 - inside * .6) + (m0.ba - .5) * (.55 + .8 * quick) + (m1.ba - .5) * (.35 + .5 * quick), -.62)); half up = saturate(n.y * .5 + .5);
                half open = SkyVis(float3(w + float2(0, .35), 0)); Light sun = GetMainLight(); half3 amb = Ambient(half3(0, .35, -.8), w.y) * lerp(.40, 1, open), sc = lerp(sun.color, dot(sun.color, half3(.3, .5, .2)), .55) * open, warm = 0;
                #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
                LAMPS_BEGIN(float3(w, i.ws.z))
                    warm += a.color * (SoftFall(a.distanceAttenuation) * (.3 + .7 * saturate(dot(n, a.direction))));
                LAMPS_END
                #endif
                [unroll] for (int z = 0; z < 4; z++) { float2 bd = _Blast[z].xy - w; warm += half3(1.6, .8, .4) * (_Blast[z].w / (1 + dot(bd, bd) * .22)); }
                half3 light = clamp(amb * .80 + sc * .24, half3(.46, .54, .60), 1.6) + min(warm * .35, 1.2);

                // the body: light comes in through the top and dies on the way down
                half deep = b.r * 2.55, thinV = exp(-deep * 1.9), thinE = 1 - inside, threads = smoothstep(.40, .68, m0.r * .62 + m1.r * .40); half3 col = lerp(Deep, Mid, saturate(exp(-deep * 1.0) * .62 + threads * .42)); col = lerp(col, Thin, saturate(thinV * .30 + thinE * .24 + threads * thinV * .50 + quick * threads * .10));
                col *= (.42 + .80 * up) * (.40 + 1.10 * m0.r); col += Thin * smoothstep(.055, .0, abs(m0.r * .55 + m1.r * .45 - .47)) * (.10 + .34 * thinV) * (.4 + .6 * big.r);          // a net of light under the surface
                half3 r = col * light * 1.45;

                half low = max(1 - smoothstep(.45, 1.1, (b.r + b.g) * 2.55), still); r = lerp(r, lerp(Mid, Deep, .25) * (.45 + 1.1 * m0.r) * light * 1.35, low * .85);          // the front of a puddle is clear and blue
                // foam: born white where the water breaks, torn into lace, gone when it calms down
                half cell = m1.r * .55 + m0.r * .45, need = lerp(.74, .34, white), fo = smoothstep(need, need + .13, cell) * smoothstep(.04, .30, white); half crest = smoothstep(.62, .12, deep + (cell - .5) * .3) * smoothstep(.0, .5, g.y * -2.2 + .15) * quick * (1 - .75 * low); fo = saturate(max(fo * (1 - .72 * low), crest * smoothstep(.42, .60, cell + crest * .12) * .95));
                half hill = saturate(.60 + dot(m1.ba - .5, half2(1.1, -1.7)) + dot(m0.ba - .5, half2(.8, -1.2)) + n.y * .22); half3 foam = lerp(half3(.24, .50, .66), White * 1.10, hill * hill * (3 - 2 * hill)) * max(light * 1.15, lerp(half3(.62, .68, .72), half3(1.0, 1.02, 1.05), open)); r = lerp(r, foam, fo * .95);

                // light on the skin: the sun, the sky along the upper edge, a thin bright line where water ends
                half3 view = half3(0, .10, -.995), hv = normalize(sun.direction + view); half sp = pow(saturate(dot(n, hv)), 40) * (1 - .65 * quick) * (1 - .6 * low); r += (sc * .55 + .16) * sp * (1 - fo * .7) * 1.4; half line0 = smoothstep(cut + .30, cut + .05, d) * smoothstep(.05, .5, n.y + .15); r += White * light * line0 * .42 * (1 - fo) * (1 - .8 * low);
                half fres = pow(1 - saturate(-n.z), 3); r += lerp(half3(.05, .09, .12), half3(.34, .62, .74), open) * fres * .55 * saturate(n.y + .4) * (1 - fo * .8);

                // The far sheets are the back of the same water: darker. The front one covers feet and puddles, and thins out higher up
                half body = lerp(.86, .97, saturate(inside + fo)) * al; half hollow = smoothstep(.38, .58, b.b + (m1.r - .5) * .35) * (1 - front) * .94; half3 cave = (lerp(Deep * .9, Mid * .85, smoothstep(.35, .7, m0.r)) + Thin * smoothstep(.55, .75, m1.r) * .16) * light * 1.2;
                r *= lerp(.55, 1, saturate(lay * 1.6)); if (front > .5) { half air = b.g * 2.55 + (cell - .5) * .5; body = lerp(body, al * .99, low); body *= lerp(.94 + .05 * low, lerp(.08, .20, fo), smoothstep(.30, 1.05, air) * (1 - smoothstep(0, .75, still))); }
                half rest = saturate(hollow) * (1 - body); half oa = body + rest; return half4(r * body + cave * rest, oa);
            }
            ENDHLSL
        }
    }
}

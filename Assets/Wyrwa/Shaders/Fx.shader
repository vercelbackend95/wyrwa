Shader "Wyrwa/Fx"
{
    // Everything that flies, burns or splashes. One quad per particle, all in one draw call; the look is chosen per particle.
    // Colour is alpha premultiplied, so smoke (alpha 1) and pure light (alpha 0) can share it.
    // On plain meshes _Shape picks the look: 0 puff, 1 glow, 2 ring; _Add moves from paint (0) to light (1). _Shape -1 = particle mesh.
    // Looks 9..12 are animation sheets (Resources/Art/Fx): 8x8 pictures of gas and liquid simulated in advance (Tools and sources: see the readme of the sheets), stored as data, not as colour,
    // so the game lights and tints them itself. r heat, g light, b smoke, a cover; for blood r body, g shine, b thickness, a cover.
    Properties { _Add ("Additive", Range(0,1)) = 0 _Shape ("Look, -1 = per particle", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" } ZWrite Off Cull Off Blend One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #pragma target 3.5
            #include "Common.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Add, _Shape;
            CBUFFER_END
            TEXTURE2D(_FxNoise); SAMPLER(sampler_FxNoise);          // r billows, g fine grain, ba slope of r
            TEXTURE2D(_SheetFire); SAMPLER(sampler_SheetFire); TEXTURE2D(_SheetWisp); SAMPLER(sampler_SheetWisp); TEXTURE2D(_SheetBreath); SAMPLER(sampler_SheetBreath); TEXTURE2D(_SheetSpray); SAMPLER(sampler_SheetSpray);
            float4 _Blast[4];                                       // recent explosions: position, strength of their light
            struct A { float4 p : POSITION; half4 c : COLOR; float4 uv : TEXCOORD0; float4 e : TEXCOORD1; };   // uv, age 0..1, random; look, heat, opacity, softness
            struct O { float4 p : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; nointerpolation float4 e : TEXCOORD1; nointerpolation float2 ar : TEXCOORD5; half3 amb : TEXCOORD2; half3 sun : TEXCOORD3; half3 fire : TEXCOORD4; };
            O v(A i)
            {
                O o; float3 w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(w); o.uv = i.uv.xy * 2 - 1; o.ar = i.uv.zw; o.e = i.e; o.c = i.c;
                if (_Shape >= 0) { o.ar = float2(0, .3); o.e = float4(_Shape, 0, 1, 0); } else o.c.rgb *= o.c.rgb;
                o.amb = Ambient(half3(0, .3, -.95), w.y); o.sun = GetMainLight().color * SkyVis(w);
                // Smoke is lit from the side of the fire: direction in xy, strength in z
                float3 sum = 0;
                for (int k = 0; k < 4; k++) { float2 d = _Blast[k].xy - w.xy; float q = _Blast[k].w / (1 + dot(d, d) * .22); sum += float3(d / (length(d) + .3) * q, q); }
                o.fire = sum; return o;
            }
            // Glowing gas: black, deep red, orange, white
            half3 Burn(half h) { return half3(3.3 * pow(h, 1.25), 1.45 * pow(h, 2.8), .45 * pow(h, 6)); }

            half3 Gore(half h) { return half3(1.35 * pow(h, 1.4), .045 * pow(h, 4), .025 * pow(h, 4)); }                 // blood red: the devil's own sign
            half3 Curse(half h) { return half3(1.9 * pow(h, 1.7), .95 * pow(h, 2.6), 3.6 * pow(h, 1.2)); }         // violet: only the curse burns like this

            // Two neighbouring pictures of a sheet, mixed, so 64 pictures move smoothly at any speed
            float2 Cell(float2 p, float n) { p = clamp(p * .5 + .5, .006, .994); float row = floor(n / 8); return float2((n - row * 8 + p.x) * .125, 1 - (row + 1 - p.y) * .125); }
            #define SHEET(t, p, n) lerp(SAMPLE_TEXTURE2D(t, sampler##t, Cell(p, floor(n))), SAMPLE_TEXTURE2D(t, sampler##t, Cell(p, min(floor(n) + 1, 63))), frac(n))
            // Distance to the lines of the star and its circle; id: which of the five points this place belongs to
            float Star(float2 s, float R, out float id)
            {
                static const float2 K[5] = { float2(0, 1), float2(-.95106, .30902), float2(-.58779, -.80902), float2(.58779, -.80902), float2(.95106, .30902) }; float l = length(s), near = abs(l - R), tip = -9, o = max(0, l - R) * 4; id = 0;
                for (int k = 0; k < 5; k++) { float g = dot(s, K[k]); near = min(near, abs(g + .30902 * R) + o); if (g > tip) { tip = g; id = k; } } return near;
            }

            half4 f(O i) : SV_Target
            {
                float2 p = i.uv; float d = length(p), age = i.ar.x, r = i.ar.y; half look = i.e.x, heat = i.e.y, op = i.e.z * i.c.a; half3 c = i.c.rgb; half a;
                float2 q = p * .27 + r * float2(7.31, 3.17);
                if (look < .5)
                {   // smoke, fire, dust, mist: a lumpy body eaten away from the edge. Three sizes of noise, each pushed along by the one before, so the gas curls and tears into threads
                    half4 nA = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, q + float2(0, -age * .10));
                    half4 nB = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, q * 2.6 + (nA.ba - .5) * (.18 + .30 * age) + float2(.3, -age * .3));
                    half4 nC = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, q * 6.7 + (nB.ba - .5) * (.22 + .40 * age) + float2(r, -age * .5));
                    half lump = nA.r * .58 + nB.r * .30 + nC.r * .12, body = (1 - d) + (lump - .5) * 1.25 + (nC.r - .5) * smoothstep(.1, .8, d) * .38; body *= smoothstep(1, .72, d);
                    half cut = lerp(.10, .92, age * age * .6 + age * .4), soft = lerp(.17, .50, i.e.w); a = smoothstep(cut, cut + soft, body) * op;
                    half2 slope = p * .85 + ((nA.ba - .5) * 1.7 + (nB.ba - .5) + (nC.ba - .5) * .55) * (1 - i.e.w * .6); half3 n = normalize(half3(slope, -.75));
                    half3 light = i.amb * (.75 + .45 * n.y) + i.sun * saturate(dot(n, normalize(half3(-.5, .75, -.45))) * .75 + .25) + half3(3.4, 1.15, .30) * max(0, dot(i.fire.xy, n.xy) * .8 + i.fire.z * .30);
                    c *= light * lerp(.45, 1.15, smoothstep(.25, .7, lump));
                    if (heat != 0) { bool evil = heat < 0; heat = abs(heat); half h = saturate(heat * (1.02 - age * 2.0) + (body - .55) * .45 * heat + (lump - .5) * 1.25 + (nC.r - .5) * .55 - .04); h *= saturate(heat * 3 - age * 3); c = c * (1 - h) * (1 - h) + (evil ? Curse(h) : Burn(h)); }
                    return half4(c * a, a);
                }
                if (look < 1.5) { a = saturate(1 - d); a *= a * a * (1 - age) * op; return half4(c * a, a * (_Shape >= 0 ? 1 - _Add : 0)); }                       // glow
                if (look < 2.5) { a = smoothstep(1, .955, d) * (smoothstep(.80, .955, d) * .8 + smoothstep(.2, 1, d) * .10) * op; return half4(c * a, a * (1 - _Add)); }   // thin shell around a protected player
                if (look < 3.5)
                {   // spark: a hot streak that cools to dull red
                    half w = saturate(1 - abs(p.y)), l = smoothstep(-1, .55, p.x) * smoothstep(1, .75, p.x), h = saturate(1 - age * age); a = w * w * l * op;
                    return half4(lerp(c * h, half3(2.8, 1.55, .55), w * w * w * saturate(h * 1.4 - .55) * heat) * a * (1.2 + heat * 1.6), a * .25 * (1 - heat));
                }
                if (look < 4.5)
                {   // flying drop, liquid: fat head, thin tail, one hard highlight
                    half w = lerp(.10, .80, smoothstep(-1, .7, p.x)) * sqrt(saturate(1 - pow(abs(p.x), 3))) * (.82 + .18 * sin(p.x * 7 + r * 40)); a = smoothstep(w, w * .7, abs(p.y)) * op;
                    half ny = clamp(p.y / max(w, .05), -1, 1) + .22 * sin(p.x * 9 + r * 60), hi = pow(saturate(1 - abs(ny - .42) * 1.25), 7) * smoothstep(-.7, .1, p.x);                     // wet: the light breaks along the strand
                    half3 l = clamp(i.amb + i.sun * .7 + i.fire.z * half3(1.6, .8, .4), .34, .95); return half4((c * l * lerp(1.25, .5, saturate(ny * ny)) + hi * half3(.16, .10, .10) * l) * a, a);
                }
                if (look < 5.5)
                {   // core: a torn white star, one or two frames long
                    half s = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, float2(atan2(p.y, p.x) * .4775 + r * 3, r)).g; half e = d / lerp(.72, 1, s); a = smoothstep(1, .35, e) * op; half h = saturate(1.15 - e * .8); return half4((heat < 0 ? Curse(h) : Burn(h) * 1.5) * a * (1 - age * .5), a);
                }
                if (look > 11.5)
                {   // blood spray: thick where it is dark, thin where light comes through, one wet gleam
                    half4 t = SHEET(_SheetSpray, p, age * 63); half3 l = clamp(i.amb + i.sun * .7 + i.fire.z * half3(1.6, .8, .4), .34, .95); a = saturate(t.a * 1.15) * op;
                    return half4((c * l * (.45 + 1.1 * t.r) * lerp(1.25, .60, t.b) + t.g * half3(.20, .13, .13) * l) * a, a);
                }
                if (look > 8.5)
                {   // fire and smoke from the sheets. heat: how hot the fire burns, below zero in the violet of the curse; softness above 1: the picture itself (streams), below -1: the last 16 pictures from there on, otherwise age drives it
                    float n = i.e.w > 1 ? i.e.w - 1 : i.e.w < -1 ? age * 15 - i.e.w - 1 : age * 63; half4 t; if (look < 9.5) t = SHEET(_SheetFire, p, n); else if (look < 10.5) t = SHEET(_SheetWisp, p, n); else t = SHEET(_SheetBreath, p, n);
                    half h = look > 9.5 && look < 10.5 ? 0 : t.r * abs(heat); half3 light = i.amb * (.55 + .55 * t.g) + i.sun * (.12 + .75 * t.g) + half3(3.4, 1.15, .30) * i.fire.z * (.10 + .30 * t.g); half3 l = c * light * lerp(.42, 1.1, t.g) * (1 - saturate(h * 1.2)) * (1 - saturate(h * 1.2));
                    a = t.a * op; return half4((l + (heat < 0 ? Curse(h) : half3(3.3 * pow(h, 1.25), 1.60 * pow(h, 2.1), .5 * pow(h, 6)))) * a, a * lerp(1, .82, saturate(h)));
                }
                if (look > 7.5)
                {   // grit: a tumbling flake of stone, a few pixels wide
                    float an = r * 6.28 + age * (r - .5) * 50, s, k; sincos(an, s, k); float2 g = float2(p.x * k - p.y * s, (p.x * s + p.y * k) * (1.2 + r * 1.6)); half e = max(abs(g.x) + abs(g.y) * .45, abs(g.y) * 1.1 - g.x * .3);
                    a = (1 - smoothstep(.62, .80, e)) * op * saturate((1 - age) * 6); return half4(c * (i.amb + i.sun * (.3 + .7 * abs(sin(an * 1.3))) + i.fire.z * half3(1.7, .75, .28)) * a, a);
                }
                if (look > 6.5)
                {   // the sign of Doom: a five-pointed star in a rough circle, cut into the air by claws and burning. Violet for the curse, blood red when its colour has no green (the slam), thin lines of blood when it has blue as well (the landing). heat 0..5 = points still whole, softness 0..1 = how far it has burned open, r = its turn, so that flames rise straight up
                    float an = r * 6.28319; float2 up = float2(sin(an), cos(an)), v = float2(dot(p, float2(up.y, -up.x)), dot(p, up)); const float R = .74; float id, id2;
                    if (c.b > .3 && c.g < .1)
                    {   // the big sign around the devil's landing (its colour: red and blue, no green): thin even lines of dark blood. It wanders only a little and carries no flames, so the star reads at a glance and hides nobody
                        half4 wa = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, p * .31 + .37), gr = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, p * 1.9 + .11); float px = length(fwidth(p)) * .7, near1 = Star(p + (wa.ba - .5) * .022, R, id), w1 = max(.0050 + .0165 * gr.r * gr.r, px);
                        half left1 = saturate(i.e.y - id), on = smoothstep(0, .12, i.e.w * 1.5 - abs(atan2(p.x, -p.y)) * .175 - wa.g * .3) * smoothstep(-.05, .10, left1 * 1.15 - gr.g);
                        half ink = 1 - smoothstep(w1 - px * .5, w1 + px * .5, near1), hot = 1 - smoothstep(0, w1 * .8, near1), rim = 1 - smoothstep(w1, w1 * 2.6 + px, near1), air = exp(-near1 * 34);      // the line, its wet middle, the dark edge that lifts it off a bright sky, a breath of red around it
                        half3 b1 = lerp(half3(.20, .004, .004), half3(.80, .018, .014), hot * (.55 + .6 * gr.g)) * ink + half3(.010, .0005, .0005) * rim * (1 - ink) + half3(.10, .002, .002) * air * (1 - ink); half k1 = on * op * (1 - smoothstep(.90, 1, d));
                        return half4(b1 * k1, saturate(max(ink, max(rim * .55, air * .25))) * k1);
                    }
                    half4 nA = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, p * .42 + .37), nF = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, v * float2(1.15, .55) + float2(.1, -_Time.y * .62)), nG = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, p * 2.3 + .11);
                    float2 s = p + (nA.ba - .5) * .10 + (nG.ba - .5) * .018; float near = Star(s + (nG.ba - .5) * .03, R, id), claw = min(abs(near - .042 - (nA.g - .5) * .05), abs(near - .075 - (nG.r - .5) * .07));       // the cut, and thinner scratches running beside it
                    float rise = nF.r * .30 * smoothstep(-.9, .5, v.y + .4), tongue = Star(s - up * rise + (nF.ba - .5) * .07, R, id2);                                                               // the same star seen through rising hot air: flames that lick upwards from every line
                    Star(s + (nF.ba - .5) * .34 + (nG.ba - .5) * .14, R, id); half whole = saturate(heat - id),                // a point that is lost crumbles away along a ragged edge
                        open = i.e.w * 1.5 - abs(atan2(p.x, -p.y)) * .175 - nA.g * .45, burn = smoothstep(0, .16, open) * smoothstep(-.05, .12, whole * 1.15 - nG.g), beat = .80 + .35 * nF.g;
                    half w = lerp(.010, .030, nA.r), cut = (1 - smoothstep(w * .35, w, near)) * smoothstep(.10, .34, nG.r + nA.g * .5), thin = (1 - smoothstep(.002, .011, claw)) * smoothstep(.50, .66, nG.g) * .8, lick = exp(-tongue * 34) * saturate(nF.r * 2.1 - .45), halo = exp(-near * 10);
                    half edge = 1 - smoothstep(.86, 1, d), live = op * (1 - age * age), dark = (1 - smoothstep(R * .70, R * 1.12, d + (nF.r - .5) * .30)) * smoothstep(0, .3, open) * (.30 + .45 * nF.r);           // the air inside turns black
                    bool gore = c.g < .3 * c.r;
                    if (gore)
                    {   // blood hides what is behind it, so it stays deep red even in front of a bright sky
                        half fill = lick * lick, body = saturate(max(cut, fill)), glow = exp(-near * 17); half3 b = half3(1.75, .030, .022) * cut + half3(1.0, .022, .016) * thin + Gore(fill) + half3(.42, .008, .006) * glow * beat;
                        return half4((b * burn * edge + half3(.030, .001, .001) * dark) * live, saturate(max(dark * .75, (body + glow * .75) * burn) * edge) * .95 * live);
                    }
                    half3 l = (half3(2.3, 1.55, 3.3) * cut + half3(1.0, .42, 2.1) * thin) * beat + Curse(saturate(lick * 1.05)) * .85 + half3(.26, .060, .80) * halo * beat; l *= burn * edge;
                    return half4((l + half3(.010, .004, .020) * dark) * live, saturate(max(dark, (cut + lick * .8 + halo * .5) * burn) * edge) * .86 * live);
                }
                // shock ring: bright leading edge, dark trailing edge, so the air itself seems to bend
                half n = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, p * .8 + r).r, w = lerp(.16, .05, age), lead = smoothstep(1, 1 - w * .5, d) * smoothstep(1 - w, 1 - w * .5, d), trail = smoothstep(1 - w * .6, 1 - w * 1.4, d) * smoothstep(1 - w * 4.5, 1 - w * 1.4, d);
                half fade = (1 - age) * op * smoothstep(.42, .80, n + .12); half3 l = min(i.amb + i.sun * .8 + i.fire.z * half3(.5, .3, .18), 1.1); a = (lead * .50 + trail * .42) * fade; return half4((c * l * lead * .50 + c * l * .18 * trail) * fade, a);
            }
            ENDHLSL
        }
    }
}

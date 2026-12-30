Shader "Wyrwa/Fog"
{
    // Everything that makes the air and the dressing of the underground. One material uses one of the two passes:
    // Prop: lit old iron, timber and bone. Vertex alpha 0 marks parts that glow by themselves.
    // Air: see-through light. _Mode 0 mist and sun shafts, 1 flame, 2 glowing cracks, 3 dust and embers, 4 soft halo
    Properties
    {
        _Mode ("Air kind", Float) = 0
        _Tint ("Colour", Color) = (1,1,1,1)
        _Sway ("Sway", Float) = 0
        _Wet ("Wet shine", Float) = .3
        _Glow ("Own light", Float) = 2
        _Grain ("Surface: 0 stone and bone, 1 iron, 2 timber", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #pragma target 3.5
        #pragma multi_compile _ _ADDITIONAL_LIGHTS
        #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
        #include "Common.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tint; float _Mode, _Sway, _Wet, _Glow, _Grain;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "Prop" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex v
            #include "Dress.hlsl"
            #pragma fragment f
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; }; struct O { float4 p : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 os : TEXCOORD2; half4 c : COLOR; float2 uv : TEXCOORD3; };
            O v(A i)
            {   // hanging things swing from their top (local y 0)
                O o; float3 w = TransformObjectToWorld(i.p.xyz); float2 at = UNITY_MATRIX_M._m03_m13; float drop = max(0, at.y - w.y);
                w.x += _Sway * drop * (sin(_Time.y * 1.1 + at.x * 1.9) * .7 + sin(_Time.y * 2.3 + at.x * 5 + drop) * .3) * .06; w.z += _Sway * drop * sin(_Time.y * .8 + at.x * 3.1) * .02;
                o.ws = w; o.p = TransformWorldToHClip(w); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.uv = i.uv; o.os = float4(i.p.xyz + frac(at.x) * 7, abs(w.y - at.y)); return o;
            }
            float Noise3(float3 p) { float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); float2 a = i.xy + i.z * float2(37, 17), b = a + float2(37, 17); return lerp(lerp(lerp(Hash21(a), Hash21(a + float2(1, 0)), f.x), lerp(Hash21(a + float2(0, 1)), Hash21(a + 1), f.x), f.y), lerp(lerp(Hash21(b), Hash21(b + float2(1, 0)), f.x), lerp(Hash21(b + float2(0, 1)), Hash21(b + 1), f.x), f.y), f.z); }
            // The same noise with its exact slope (see NoiseG)
            float4 Noise3G(float3 p)
            {
                float3 i = floor(p), f = frac(p), u = f * f * f * (f * (f * 6 - 15) + 10), d = 30 * f * f * (f * (f - 2) + 1); float2 a = i.xy + i.z * float2(37, 17), b = a + float2(37, 17);
                float4 lo = float4(Hash21(a), Hash21(a + float2(1, 0)), Hash21(a + float2(0, 1)), Hash21(a + 1)), hi = float4(Hash21(b), Hash21(b + float2(1, 0)), Hash21(b + float2(0, 1)), Hash21(b + 1)), m = lerp(lo, hi, u.z), z = hi - lo;
                return float4(lerp(lerp(m.x, m.y, u.x), lerp(m.z, m.w, u.x), u.y), d.x * lerp(m.y - m.x, m.w - m.z, u.y), d.y * lerp(m.z - m.x, m.w - m.y, u.x), d.z * lerp(lerp(z.x, z.y, u.x), lerp(z.z, z.w, u.x), u.y));
            }
            half4 f(O i) : SV_Target
            {
                half3 n = normalize(i.n), e = normalize(GetWorldSpaceViewDir(i.ws)); if (dot(n, e) < 0) n = -n;
                half3 c; half rust = 0, h = .5, iron = 0; float big = .5;
                DRESS_SLOPES(i.uv, i.ws);
                if (IsTile(i.uv)) { Skin s = Dress(i.uv, dx, dy, px, py, n); n = s.n; h = s.h; iron = s.kind == 1; c = i.c.rgb * _Tint.rgb * s.c * 2 * lerp(.62, 1.15, h); }
                else {
                // Fine surface: timber has long fibres and dark splits, iron is pitted and flakes into rust, bone is porous
                float3 q = i.os.xyz * (_Grain > 1.5 ? float3(15, 1.5, 15) : float3(9, 9, 9)); float3 qx = ddx(q), qy = ddy(q); half thin = saturate(1.4 - max(length(qx), length(qy)) * 8); big = Noise3(q * .45); float4 gm = Noise3G(q * 1.3 + 5), gf = Noise3G(q * 4.1 + 11); float mid = gm.x, fine = lerp(.5, gf.x, thin); h = mid * .55 + fine * .45; iron = _Grain > .5 && _Grain < 1.5;
                half split = _Grain > 1.5 ? smoothstep(.30, .16, mid) : 0; rust = _Grain > .5 && _Grain < 1.5 ? smoothstep(.42, .72, big * .6 + mid * .4) : 0;
                c = i.c.rgb * _Tint.rgb * lerp(.72, 1.42, h) * lerp(.82, 1.12, big); c = lerp(c, half3(.17, .062, .022) * lerp(.6, 1.6, fine), rust * .8 * i.c.a); c *= 1 - .72 * split;
                float3 r1 = cross(py, n), r2 = cross(n, px); float det = dot(px, r1), st = saturate((.30 - mid) / .14); float3 gq = (gm.yzw * (1.3 * (.55 + (_Grain > 1.5 ? .6 * 6 * st * (1 - st) / .14 : 0))) + gf.yzw * (4.1 * .45 * thin)) * (_Grain > 1.5 ? .030 : .022); n = normalize(abs(det) * n - sign(det) * (dot(gq, qx) * r1 + dot(gq, qy) * r2) * i.c.a);
                }
                c *= lerp(.38, 1, smoothstep(0, .22, i.os.w));                        // dark where it meets floor or ceiling
                half grime = h;
                half3 r = Lit(c, n, i.ws, 1);
                half sh = pow(saturate(dot(n, normalize(e + half3(-.45, .85, -.25)))), 24) * (1 - rust) * (iron > .5 ? .55 : .14); r += r / max(c, .04) * sh * .5;
                // A faint wet edge from the light around, so shapes stay legible in the dark
                half rim = pow(1 - saturate(dot(n, e)), 3) * saturate(n.y * .6 + .5); r += rim * _Wet * (SkyMap(i.ws.xy).r * half3(.30, .40, .50) + half3(.020, .034, .038)) * (.4 + grime);
                r = lerp(i.c.rgb * _Tint.rgb * _Glow * (.85 + .3 * sin(_Time.y * 1.3 + i.ws.x * 2)), r, i.c.a);
                return half4(r, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Air" Tags { "LightMode"="SRPDefaultUnlit" } ZWrite Off Cull Off Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; }; struct O { float4 p : SV_POSITION; float3 ws : TEXCOORD0; float3 uv : TEXCOORD1; half4 c : COLOR; };
            O v(A i) { O o; o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.uv = float3(i.uv, frac(UNITY_MATRIX_M._m03 * .37 + UNITY_MATRIX_M._m13 * .71) * 40); o.c = i.c; return o; }

            half4 Mist(float3 ws)
            {
                half4 m = SkyMap(ws.xy); float t = _Time.y; clip(m.b - .01);
                float2 q = ws.xy * float2(.16, .42) + float2(t * .10, t * .015); half n = Noise2(q) * .55 + Noise2(q * 2.3 + float2(-t * .17, 3)) * .30 + Noise2(ws.xy * .11 + 9) * .15;
                half deep = smoothstep(19, 5, ws.y), low = m.a * smoothstep(.22, .75, n);
                // Shafts: the sun map drawn out along the sun, broken into rays
                float across = ws.x + ws.y * .595; half rays = .55 + .45 * Noise2(float2(across * 1.3, t * .12)) + .25 * Noise2(float2(across * 4.1, t * .2 + 5)); half shaft = m.g * m.b * rays * smoothstep(33, 27, ws.y);
                half3 glow = AirLights(ws); half thick = .008 + .026 * low + .010 * n;
                half3 c = glow * thick * half3(1, .92, .84) + half3(1, .56, .24) * shaft * .15 + m.r * half3(.16, .25, .32) * ((.05 + .22 * low) * lerp(.25, 1, smoothstep(31, 21, ws.y)));      // little in the mouths of the pits, or it hangs there like a grey sheet
                half cold = low * smoothstep(12, 4, ws.y); c += half3(.012, .018, .026) * cold * (.6 + .8 * n);
                half heat = smoothstep(9, 1, ws.y) * m.b * (1 - m.r); c += half3(.060, .011, .003) * heat * n;
                half edge = smoothstep(.05, .95, m.b); return half4(c * edge, saturate(low * .12 + deep * .03) * edge);      // fades out before the edge of the hill
            }
            half4 Flame(float2 uv, float seed)
            {
                float t = _Time.y; float y = uv.y; float2 p = float2(uv.x * 2 - 1, y);
                p.x += (Noise2(float2(y * 2.6 - t * 3.1, seed)) - .5) * 1.0 * y + (Noise2(float2(y * 6 - t * 6.3, seed + 9)) - .5) * .42 * y;
                float lick = Noise2(float2(p.x * 2.4 + seed, y * 2.2 - t * 3.6)) * .6 + Noise2(float2(p.x * 5.5 - seed, y * 5 - t * 6.5)) * .4;
                float w = .62 * sqrt(saturate(y * 5)) * pow(saturate(1 - y), .8); float body = saturate(1 - abs(p.x) / max(w, .001)) * smoothstep(0, .06, y);
                float f = saturate(body * 1.7 - (1 - lick) * (.25 + 1.35 * y)); float core = smoothstep(.35, .95, f);
                half3 c = lerp(half3(1.0, .10, .012), half3(1, .42, .07), smoothstep(.08, .45, f)); c = lerp(c, half3(1, .78, .38), core);
                float a = smoothstep(.02, .30, f); return half4(c * a * (1.6 + 3.4 * core), a * .5);
            }
            half4 f(O i) : SV_Target
            {
                if (_Mode < .5) { half4 m = Mist(i.ws); m.rgb = max(0, m.rgb + (Hash21(i.p.xy + frac(_Time.y) * 61) - .5) * .0022); return m; }
                if (_Mode < 1.5) return Flame(i.uv.xy, i.uv.z) * _Tint.a;
                if (_Mode < 2.5)
                {   // embers under the rock: heat wanders along the cracks. Vertex colour red: how open the crack is
                    half w = Noise2(i.ws.xy * .7 + float2(_Time.y * .13, -_Time.y * .09)), q = Noise2(i.ws.xy * 3.1 + _Time.y * .3); half h = i.c.r * saturate(w * 1.5 - .15) * (.6 + .6 * q);
                    half3 c = lerp(half3(.35, .02, .006), half3(1, .20, .03), smoothstep(.1, .5, h)); c = lerp(c, half3(1, .50, .14), smoothstep(.55, .95, h)); return half4(c * h * _Glow, i.c.r * .8);
                }
                float d = length(i.uv.xy * 2 - 1);
                if (_Mode < 3.5)
                {   // dust is seen only where light falls on it; embers (vertex alpha over a half) shine by themselves
                    half s = pow(saturate(1 - d), 1.6); half4 m = SkyMap(i.ws.xy); half own = step(.5, i.c.a);
                    half3 c = own ? i.c.rgb * 3 : i.c.rgb * (half3(1, .66, .36) * m.g * m.b * 1.3 + AirLights(i.ws) * .30); return half4(c * s * saturate(i.c.a * 2), 0);
                }
                half s = saturate(1 - d); return half4(_Tint.rgb * s * s * _Glow, 0);
            }
            ENDHLSL
        }
    }
}

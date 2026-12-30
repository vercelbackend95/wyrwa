// The body of Aqua: living water. One opaque skin with everything painted under it by formula: a dark deep middle, currents that run down his limbs, a net of light, rising bubbles, foam, and a whirlpool in the chest.
// Vertex data (m_aqua.py, AquaView.BodyMesh): colour = tint, alpha = 1 - whirlpool. uv0 = contour width, 3 + how far the skin may swell. uv1 = 2 + roughness, foam (below 0: still, dark water). uv2 = resting place in the part, w = seed, negative where the water climbs (head, hair).
// uv3 = resting normal; the tangent carries the turn from rest to pose, so that what lies under the skin stays under the skin when he moves.
Shader "Wyrwa/AquaBody"
{
    Properties
    {
        _Team ("Team colour", Color) = (1,1,1,1)
        _Flash ("Flash", Color) = (1,1,1,0)
        _Line ("Outline width", Float) = .02
        _LineColor ("Outline colour", Color) = (.01,.05,.09,1)
        _Rim ("Rim light", Float) = 1
        _Hex ("Possessed", Float) = 0
        _Lift ("Own light in the dark", Float) = .3
        _Flow ("Its own clock", Float) = 0
        _Surge ("Power 0..1", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Assets/Wyrwa/Shaders/Common.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Team, _Flash, _LineColor; float _Line, _Rim, _Hex, _Lift, _Flow, _Surge;
        CBUFFER_END
        TEXTURE2D(_FxNoise); SAMPLER(sampler_FxNoise);          // r billows, g fine grain, ba slope of r
        struct A { float4 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; half4 c : COLOR; float2 u0 : TEXCOORD0; float2 u1 : TEXCOORD1; float4 u2 : TEXCOORD2; float3 u3 : TEXCOORD3; };
        half3 Decode(half3 c) { return c * (c * (c * .305306011h + .682171111h) + .012522878h); }
        // The skin breathes: waves run along the limbs, bigger where the sculptor allowed it, and swell when he lets the water go
        float3 Swell(A i, float3 n)
        {
            float w = saturate(i.u0.y - 3), s = abs(i.u2.w), y = i.u2.y * (i.u2.w < 0 ? -1 : 1) + i.u2.x * .35; float a = sin(y * 26 + _Flow * 8.5 + s) * .5 + sin(y * 43 + i.u2.z * 21 + _Flow * 12.5 + s * 2) * .3 + sin(i.u2.x * 31 - i.u2.z * 27 + _Flow * 5.1) * .3;
            return n * (a * w * (.011 + .008 * _Surge));
        }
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
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; float4 r : TEXCOORD2; float3 vr : TEXCOORD3; half3 m : TEXCOORD4; };          // vr: towards the camera, seen from the resting part; m = foam, swell, roughness
            V vert(A i)
            {
                V o; float3 n = TransformObjectToWorldNormal(i.n); o.ws = TransformObjectToWorld(i.p.xyz) + Swell(i, n); o.p = TransformWorldToHClip(o.ws); o.n = n; o.c = half4(Decode(i.c.rgb), i.c.a); o.r = i.u2; o.m = half3(i.u1.y, i.u0.y - 3, i.u1.x - 2);
                float3 t = TransformObjectToWorldDir(i.t.xyz), b = cross(n, t) * i.t.w, v = normalize(GetWorldSpaceViewDir(o.ws)), n0 = i.u3, t0 = normalize(cross(n0, abs(n0.y) < .9 ? float3(0, 1, 0) : float3(1, 0, 0))), b0 = cross(n0, t0); o.vr = n0 * dot(v, n) + t0 * dot(v, t) + b0 * dot(v, b); return o;
            }
            half4 N(float2 p) { return SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, p); }
            static const half3 Deep = half3(.003, .050, .110), Mid = half3(.008, .250, .420), Thin = half3(.080, .720, .840), White = half3(.80, .94, 1.0);
            half4 frag(V i) : SV_Target
            {
                half3 n = normalize(i.n), v = normalize(GetWorldSpaceViewDir(i.ws)); float3 vr = normalize(i.vr); half dark = saturate(-i.m.x); float t = _Flow, s = abs(i.r.w), up = i.r.w < 0 ? -1 : 1;
                // Looking down into it: the same point, two and five centimetres under the skin (bent as light bends in water)
                float3 p0 = i.r.xyz, in1 = p0 - vr * .035, in2 = p0 - vr * .085; float2 k = float2(.83, 0); float2 q0 = float2(p0.x + p0.z * k.x, p0.y * up) + s * .37, q1 = float2(in1.x + in1.z * k.x, in1.y * up) + s * .61, q2 = float2(in2.x + in2.z * k.x, in2.y * up) + s * .23;
                half4 big = N(q2 * float2(1.25, .55) + float2(0, t * .15)); float2 warp = big.ba - .5;
                half4 cur = N(q1 * float2(2.3, .62) + warp * .30 + float2(t * .03, t * .30)), skin = N(q0 * float2(1.7, .95) + (cur.ba - .5) * .20 + float2(-t * .05, t * .20));
                // ripples on the skin bend the light
                half3 nn = normalize(n + half3((big.ba - .5) * .5 + (cur.ba - .5) * .8 + (skin.ba - .5) * .7, 0) * (.40 + i.m.y * .5)); half ndv = saturate(dot(nn, v)), thin = pow(1 - saturate(dot(n, v)), 2.2);
                // ---- the depth: dark in the middle, threads of current, a net of light thrown on the far wall
                half threads = smoothstep(.40, .78, cur.r * .70 + big.r * .36), net = smoothstep(.050, .0, abs(skin.r * .5 + cur.r * .5 - .47)) * smoothstep(.35, .65, big.r), net2 = smoothstep(.05, 0, abs(big.r - .45 + (cur.r - .5) * .20));
                half3 c = lerp(Deep, Mid, saturate(threads * .95 + big.r * .22 - .06)); c = lerp(c, Thin, saturate(thin * .60 + threads * threads * .24)); c += Thin * (net * .55 + net2 * .20); c *= lerp(1, i.c.rgb / half3(.008, .17, .39), .25); c = lerp(c, Deep * .55 + c * .16, dark);       // still water in his face, so that eyes, brows and beard stand out
                // bubbles climb slowly, against the current
                float2 bq = q1 * 17 + float2(0, -t * 1.5 * up), bi = floor(bq), bf = frac(bq) - .5; float h = Hash21(bi + s); float2 bo = (float2(h, frac(h * 17.3)) - .5) * .5; float br = .07 + .15 * frac(h * 41.7), bd = length(bf - bo + float2(sin(t * 2 + h * 40) * .06, 0)); half bub = step(.80, h) * (smoothstep(br, br - .05, bd) * smoothstep(br * .35, br, bd) + smoothstep(.07, .0, length(bf - bo - br * .35)) * .9);
                c += Thin * bub * .45;
                // ---- the whirlpool in his chest
                half core = 1 - i.c.a; half glare = 0;
                UNITY_BRANCH if (core > .01)
                {
                    float2 e = float2(p0.z, p0.y - .292) - vr.zy * .045 * core; float d = length(e) + 1e-4, an = atan2(e.y, e.x), l = log(d * 14); half4 w = SAMPLE_TEXTURE2D_LOD(_FxNoise, sampler_FxNoise, float2(an * .31831 + l * .75 + t * .55, l * .55 + t * .75), 1.5); half arm = sin(an * 2 + l * 4.6 + t * 6.5 + (w.r - .5) * 3) * .5 + .5; arm = smoothstep(.35, .95, arm * .75 + w.r * .35);
                    half eye = smoothstep(.020, .006, d), ring = exp(-abs(d - .018) * 60); half3 wc = lerp(Deep * .7, Mid * 1.3, arm); wc += Thin * arm * arm * (1.1 + ring * 1.5) + White * (ring * arm * .8 + smoothstep(.78, .98, arm) * .55); wc = lerp(wc, half3(.55, 1.1, 1.25), eye * (.55 + _Surge)); half f = smoothstep(.12, .55, core); c = lerp(c, wc, f); glare = f * (arm * .30 + ring * .5 + eye * .8) * (.55 + 1.6 * _Surge);
                }
                // ---- foam: white water that boils and drifts with the current
                half boil = skin.r * .62 + cur.r * .30 + skin.g * .10, fo = saturate(i.m.x); fo = smoothstep(.40, .74, fo * (.42 + boil * 1.15) + net * .10 * step(.02, fo)); half fold = saturate(.60 + dot(skin.ba - .5, half2(1.2, -1.6)) + (boil - .5) * .9);
                // ---- light
                half open = SkyVis(i.ws); half3 lit = Lit(1, normalize(n * .7 + half3(0, .25, -.25)), i.ws, 1); lit = lerp(dot(lit, half3(.3, .5, .2)), lit, .45); lit = clamp(lit * .62, half3(.34, .40, .44), 1.05);          // a gleam of its own, so he reads in the deepest tunnel
                c *= lerp(.60, 1.10, smoothstep(.04, .48, c.g));        // the lens and the haze of the match lift the darks: keep the deep water deep
                half3 r = c * lit * 1.25 + c * _Lift * 1.5; half3 foam = lerp(half3(.16, .58, .72), White * 1.25, fold) * lit; r = lerp(r, foam, fo * .92);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws)); half3 hv = normalize(sun.direction + v), ns = normalize(n + half3((big.ba - .5) * .7 + (cur.ba - .5) * .45, 0) * (.40 + i.m.y * .5)); half hd = saturate(dot(ns, hv)), sp = smoothstep(.968, .994, hd) * .62 + pow(hd, 60) * .12; r += (lerp(sun.color, 2.6, .6) * (sun.shadowAttenuation * open * .55) + .22) * sp * (1 - fo * .8) * (1 - dark * .75);
                #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
                LAMPS_BEGIN(i.ws)
                    half lh = saturate(dot(nn, normalize(a.direction + v))); r += a.color * (SoftFall(a.distanceAttenuation) * (pow(lh, 60) * .8 + thin * saturate(dot(-v, a.direction) * .5 + .5) * .16));
                LAMPS_END
                #endif
                half3 w2 = reflect(-v, nn); half fres = .03 + .60 * pow(1 - ndv, 4); half3 sky = lerp(half3(.05, .09, .11), lerp(half3(.16, .24, .30), half3(.36, .78, .92), open), smoothstep(-.1, .55, w2.y)); r += sky * fres * (1 - fo * .8) * (1 - dark * .6);
                r += half3(.30, .95, 1.10) * glare + Thin * (threads * .30 + net * .5) * _Surge;
                // rim in the colour of the team, only along the upper and back edges: the thin bright edge of the water stays his own
                half fr = pow(1 - saturate(dot(n, v)), 3.0), edge = fr * (n.y * .45 + .62); bool team = min(_Team.r, min(_Team.g, _Team.b)) < .95; half3 rim = team ? lerp(_Team.rgb, 1, .12) * lerp(1.5, .85, open) : half3(.70, .80, 1) * lerp(.55, .9, open); r += rim * (smoothstep(.20, .62, edge) * .70 + edge * .25) * _Rim;
                UNITY_BRANCH if (_Hex > .01) { half vein = smoothstep(.06, .012, abs(cur.r * .6 + skin.r * .4 - .5)); r = lerp(r, r * half3(.55, .35, .75), _Hex * .6); r = lerp(r, half3(.05, .01, .10), vein * _Hex * .85); }
                r = lerp(r, _Flash.rgb, _Flash.a); return half4(r, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Outline" Tags { "LightMode"="SRPDefaultUnlit" } Cull Front
            HLSLPROGRAM
            #pragma vertex ov
            #pragma fragment of
            #pragma target 3.5
            struct O { float4 p : SV_POSITION; half3 c : COLOR; };
            O ov(A i) { O o; float3 n = TransformObjectToWorldNormal(i.n), w = TransformObjectToWorld(i.p.xyz) + Swell(i, n); float k = _Line * .42 * i.u0.x * lerp(1.45, .4, saturate(n.y * .5 + .5)); float4 p = TransformWorldToHClip(w + n * k); o.p = _Line < .002 || i.u0.x < .05 ? float4(2, 2, 2, 1) : p; o.c = lerp(lerp(_LineColor.rgb, half3(.02, .16, .24), saturate(i.u1.y) * .7), _Flash.rgb, _Flash.a); return o; }
            half4 of(O i) : SV_Target { return half4(i.c, 1); }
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
            #pragma vertex dv
            #pragma fragment df
            float4 dv(A i) : SV_POSITION { float3 n = TransformObjectToWorldNormal(i.n); return TransformWorldToHClip(TransformObjectToWorld(i.p.xyz) + Swell(i, n)); }
            half4 df(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}

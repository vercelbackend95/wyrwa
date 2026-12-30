// Characters and props: painterly light, metal and hide from vertex data, rim light in the team colour, a fine dark contour.
// Vertex data: colour (alpha 0 = team colour). uv0 = contour width, softness (1 fur, .5 cloth, 2 the mark of possession). uv1 = 2 + roughness, metal (2 + x = burns with strength x).
// uv2 = resting position for skinned meshes (w = 2). Models without uv1 are plain matt props with linear colours.
Shader "Wyrwa/Toon"
{
    Properties
    {
        _Team ("Team colour", Color) = (1,1,1,1)
        _Flash ("Flash", Color) = (1,1,1,0)
        _Tint ("Tint", Color) = (1,1,1,1)
        _Glow ("Glow", Float) = 0
        _Far ("Backdrop haze", Float) = 0
        _Line ("Outline width", Float) = 0
        _LineColor ("Outline colour", Color) = (.05,.035,.04,1)
        _Rim ("Rim light", Float) = .4
        _Heat ("Ember strength", Float) = 1
        _Sign ("Flare of the mark", Float) = 0
        _Hex ("Possessed", Float) = 0
        _Lift ("Own light in the dark", Float) = 0
        _Ink ("Drawn like a comic", Float) = 0
        _Front ("Where he faces, for the drawn light", Vector) = (1,0,0,0)
        [NoScaleOffset] _Paint ("Light painted by hand, laid on with uv3", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Common.hlsl"
        TEXTURE2D(_Paint); SAMPLER(sampler_Paint);
        CBUFFER_START(UnityPerMaterial)
            half4 _Team, _Flash, _LineColor, _Tint, _Front; float _Glow, _Far, _Line, _Rim, _Heat, _Lift, _Sign, _Hex, _Ink;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 u0 : TEXCOORD0; float2 u1 : TEXCOORD1; float4 u2 : TEXCOORD2; float2 u3 : TEXCOORD3; };
        struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; half4 m : TEXCOORD2; float3 r : TEXCOORD3; float2 q : TEXCOORD4; };   // m = roughness, metal and glow, softness, sculpted
        half3 Decode(half3 c) { return c * (c * (c * .305306011h + .682171111h) + .012522878h); }
        V vert(A i)
        {
            V o; o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); bool own = i.u1.x > 1.5;
            o.c = half4(own ? Decode(i.c.rgb) : i.c.rgb, i.c.a); o.m = own ? half4(i.u1.x - 2, i.u1.y, i.u0.y, 1) : half4(.8, 0, 0, 0); o.r = i.u2.w > 1.5 ? i.u2.xyz : i.p.xyz; o.q = i.u3; return o;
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
            // Highlight that keeps a hard painted core
            half Spec(half3 n, half3 v, half3 l, half gloss) { half h = saturate(dot(n, normalize(l + v))); half e = exp2(gloss * 8 + 1.5); half s = pow(h, e); return (s * .6 + smoothstep(.35, .75, s) * .4) * (.25 + gloss * 2.2) * saturate(dot(n, l) * 4); }
            // The look of a drawing: three flat tones that fade to plum, planes of iron, a warm edge in front and one in the team colour behind.
            // The light is part of the drawing, so it always falls from above, over the shoulder of whoever looks; the world only sets how bright it is and tints it a little. Art/Blender/ink.py draws the same.
            half4 Drawn(V i, half3 c, half3 n, half3 v)
            {
                half metal = saturate(i.m.y) * step(i.m.y, 1.2), glow = max(0, i.m.y - 2), rough = saturate(i.m.x); half2 f = normalize(half2(_Front.x, .0001)); half4 sky = SkyMap(i.ws.xy);
                half3 key = normalize(half3(-.30 * f.x, .72, -.62)), front = normalize(half3(.90 * f.x, -.35, 0)), back = normalize(half3(-.55 * f.x, .85, 0));
                half paint = saturate(i.m.z); half s = lerp(1, GetMainLight(TransformWorldToShadowCoord(i.ws)).shadowAttenuation, .55 * sky.g), d = min(dot(n, key) * .5 + .5, lerp(.40, 1, s)), a = smoothstep(.34, .50, d), b = smoothstep(.68, .82, d);
                half3 r = c * lerp(half3(.62, .52, .62), 1, smoothstep(-.75, .25, n.y)) * lerp(half3(.30, .19, .27), lerp(half3(.68, .54, .60), half3(1.24, 1.16, 1.08), b), a);
                r = lerp(r, SAMPLE_TEXTURE2D(_Paint, sampler_Paint, i.q).rgb * lerp(half3(.34, .20, .32), 1, i.c.a) * lerp(half3(.74, .62, .70), 1.04, s) * lerp(.80, 1.06, smoothstep(.15, .75, dot(n, key) * .5 + .5)), paint);      // what the picture shows there
                half ndv = saturate(dot(n, v)), hs = saturate(dot(n, normalize(key + v))), fr = 1 - ndv; r += c * metal * (smoothstep(.93, .965, hs) * .30 + smoothstep(.60, .9, n.y) * .12) * lerp(.35, 1, s);
                r += half3(1, .93, .88) * ((1 - metal) * smoothstep(.30 + rough * .5, 0, 1 - pow(hs, 60)) * (1 - rough) * .55 * s * (1 - .9 * paint));
                half w = smoothstep(.56 - metal * .12, .74 - metal * .10, fr * (.10 + saturate(dot(n, front)))) * step(-.25, i.m.y) * (1 - .55 * paint), k = smoothstep(.44, .58, fr * (.25 + .80 * saturate(dot(n, back)))); bool team = min(_Team.r, min(_Team.g, _Team.b)) < .95; half3 cool = team ? lerp(half3(.62, .74, 1), _Team.rgb * 1.25, .75) : half3(.62, .74, 1);
                r += half3(1, .42, .07) * (c * 1.4 + .30) * (w * 1.7) + cool * (c * .8 + .20 + metal * .25) * (k * (.55 + _Rim * .75) * (1 - .35 * paint));
                half3 world = Lit(1, half3(0, .45, -.89), i.ws, 1); half l = max(.001, dot(world, half3(.3, .55, .15))); r *= lerp(1, world / l, .30) * clamp(pow(l, .55) * .92, .30 + _Lift, 1.15);
                r = lerp(r, c * (1 + glow * .35), saturate(glow)); half hex = _Hex; UNITY_BRANCH if (hex > .01) { float2 e = i.r.xy * 13 + i.r.z * float2(9, 11); half q = abs(Noise2(e) * .7 + Noise2(e * 2.3 + 5) * .3 - .5); r = lerp(r, r * half3(.45, .30, .75), hex * .55) * (1 - hex * (1 - metal) * .8 * smoothstep(.055, .012, q)); }
                return half4(lerp(r, _Flash.rgb, _Flash.a), 1);
            }
            half4 frag(V i) : SV_Target
            {
                half3 n = normalize(i.n), v = normalize(GetWorldSpaceViewDir(i.ws));
                half3 c = i.c.rgb * _Tint.rgb * lerp(_Team.rgb, 1, _Ink > .5 && i.m.z > 0 ? 1 : i.c.a);
                UNITY_BRANCH if (_Ink > .5) return Drawn(i, c, n, v);
                if (_Far > .5)
                {
                    Light l = GetMainLight(); half3 r = c * (Ambient(n, 60) + l.color * Band(dot(n, l.direction)) * .8);
                    return half4(Haze(r, i.ws.z), 1);
                }
                half rough = saturate(i.m.x), metal = saturate(i.m.y) * step(i.m.y, 1.2), glow = max(0, i.m.y - 2), mark = step(1.5, i.m.z), soft = i.m.z * (1 - mark), own = i.m.w;
                // Fine grain: pores, scratches or weave, only while it is larger than a pixel
                float2 q = i.r.xy * 70 + i.r.z * float2(47, 53), st = metal > .5 ? float2(.35, 2.6) : soft > .7 ? float2(2.8, .45) : 1, qx = ddx(q), qy = ddy(q); float px = max(length(qx * st), length(qy * st)); half near = own * saturate(1.4 - px * 2.0);
                // Where the shape turns faster than the pixels can follow, highlights get wider instead of breaking into sparks
                half3 nx = ddx(n), ny = ddy(n); rough = sqrt(saturate(rough * rough + min(.30, (dot(nx, nx) + dot(ny, ny)) * .5)));
                UNITY_BRANCH if (near > .01)
                {
                    half far2 = saturate(1.4 - px * 5.4); float3 g1 = NoiseG(q * st), g2 = NoiseG(q * st * 2.7 + 9); half h = .5 + (g1.x - .5) * .65 + (g2.x - .5) * .35 * far2; float2 gq = st * (g1.yz * .65 + g2.yz * (2.7 * .35 * far2));
                    if (soft > .3 && soft < .7) { float2 sn = sin(q * 6), cs = cos(q * 6); h = lerp(h, sn.x * sn.y * .5 + .5, .35); gq = gq * .65 + float2(cs.x * sn.y, sn.x * cs.y) * (3 * .35); }
                    float3 dx = ddx(i.ws), dy = ddy(i.ws); float2 g = float2(dot(gq, qx), dot(gq, qy)) * (metal > .5 ? .0011 : .0030); float3 r1 = cross(dy, i.n), r2 = cross(i.n, dx); float det = dot(dx, r1); n = normalize(abs(det) * n - near * sign(det) * (g.x * r1 + g.y * r2)); c *= lerp(1, .80 + h * .40, near); rough = saturate(rough + (h - .5) * .25 * near);
                }
                // Possession: black veins spread under the hide
                half hex = _Hex * own; UNITY_BRANCH if (hex > .01) { float2 e = i.r.xy * 13 + i.r.z * float2(9, 11); half k = abs(Noise2(e) * .7 + Noise2(e * 2.3 + 5) * .3 - .5); c *= 1 - hex * i.c.a * (1 - metal) * .82 * smoothstep(.055, .012, k); }
                half vio = max(hex, mark * saturate(_Sign)); half3 ember = lerp(i.c.rgb, lerp(half3(.37, .10, 1), half3(.50, .26, 1), i.c.g) * dot(i.c.rgb, half3(.5, .6, .2)) * 1.5, vio); c = lerp(c, ember, vio * max(mark, step(1.2, i.m.y))); half burn = mark > .5 ? lerp(.55 * min(_Heat, 1.3), 1, saturate(_Sign)) + max(0, _Sign - 1) : _Heat;
                half open = SkyVis(i.ws), ndv = saturate(dot(n, v)), gloss = 1 - rough;
                half3 r = Lit(c * (1 - metal * .62), n, i.ws, 1) + c * _Lift;
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws)); half3 f0 = lerp(half3(.05, .05, .055), c * 1.6 + .04, metal);
                half3 s = sun.color * (Spec(n, v, sun.direction, gloss) * sun.shadowAttenuation);
                #if defined(_ADDITIONAL_LIGHTS) && !defined(SHADER_API_GLES3)
                InputData inputData = (InputData)0; inputData.positionWS = i.ws; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.p); uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light a = GetAdditionalLight(lightIndex, i.ws); s += a.color * (a.distanceAttenuation * Spec(n, v, a.direction, gloss));
                LIGHT_LOOP_END
                #endif
                half3 w = reflect(-v, n); half3 env = lerp(half3(.07, .06, .06), lerp(half3(.20, .22, .27), half3(.62, .66, .74), open), smoothstep(-.15, .45, w.y)) + half3(1, .72, .42) * (smoothstep(.55, .8, w.y) * open * .5);     // painted sky for polished iron
                r += s * f0 * 3.2 * (1 - soft * .7) * own + env * f0 * (metal * (.18 + gloss * .75) + own * gloss * .5 * (1 - soft));
                // Rim: strongest on the upper and back edges, stronger still where the cave is dark
                half fr = pow(1 - ndv, 2.6), edge = fr * (n.y * .45 + .62); bool team = min(_Team.r, min(_Team.g, _Team.b)) < .95; half3 rim = team ? lerp(_Team.rgb, 1, .12) * lerp(1.5, .85, open) : half3(.70, .80, 1) * lerp(.55, .9, open);
                r += rim * (smoothstep(.16, .62, edge) * .75 + edge * .35) * _Rim * (1 - metal * .25);
                half beat = .86 + .14 * sin(_Time.y * 3.1 + i.ws.y * 7 + i.ws.x * 3); r = lerp(r, ember * glow * 1.25 * beat, saturate(glow * 1.5) * saturate(burn * 1.4)); r += ember * glow * max(0, burn - 1) * .8;
                r = lerp(r, c * 1.6, _Glow); r = lerp(r, _Flash.rgb, _Flash.a);
                return half4(r, 1);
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
            // Thin on lit upper forms, heavier underneath, nothing on fine details. A line that fades out goes for the whole model at once: decided per vertex, a triangle can lose one corner and stretch across the screen
            O ov(A i)
            {
                O o; float3 w = TransformObjectToWorld(i.p.xyz), n = TransformObjectToWorldNormal(i.n); bool own = i.u1.x > 1.5; float k = _Line * .42 * (own ? i.u0.x : 1) * lerp(lerp(1.45, .4, saturate(n.y * .5 + .5)), 2.4, _Ink);
                float4 p = TransformWorldToHClip(w + n * k); o.p = _Line < .002 || (own && i.u0.x < .05) ? float4(2, 2, 2, 1) : p; o.c = lerp(_LineColor.rgb, (own ? Decode(i.c.rgb) : i.c.rgb) * lerp(_Team.rgb, 1, i.c.a) * .10, .55); o.c = lerp(o.c, _LineColor.rgb + o.c * .15, _Ink * .8); o.c = lerp(o.c, _Flash.rgb, _Flash.a); return o;
            }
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
            #pragma vertex vert
            #pragma fragment df
            half4 df(V i) : SV_Target { return i.p.z; }
            ENDHLSL
        }
    }
}

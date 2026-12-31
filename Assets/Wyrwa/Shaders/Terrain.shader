Shader "Wyrwa/Terrain"
{
    Properties
    {
        _Tiles ("Material tiles", 2DArray) = "" {}
        _TilesN ("Relief: normal in rg, height in b", 2DArray) = "" {}
        [NoScaleOffset] _Grid ("Distance to air, material, moss or fresh cut, depth", 2D) = "black" {}
        _Back ("Back wall", Float) = 0
        _Stone ("Cast on the masonry, alpha: how much of its red it takes away", Color) = (1,1,1,0)
        _Moss ("Moss on that scenery", Float) = 1
        _Prop ("One fixed material, for scenery (-1: from the grid)", Float) = -1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Common.hlsl"
        #define STAIN_GLOW          // hot rims and wet shine are light of their own, added after lighting
        #include "Stain.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Stone; float _Back, _Prop, _Moss;
        CBUFFER_END
        #include "Assets/Wyrwa/Resources/Art/Fx/Ice.hlsl"
        TEXTURE2D_ARRAY(_Tiles); SAMPLER(sampler_Tiles); TEXTURE2D_ARRAY(_TilesN); SAMPLER(sampler_TilesN); TEXTURE2D(_Grid); SAMPLER(sampler_Grid);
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
            static const float2 GRID = float2(449, 353);
            #define LUM half3(.30, .55, .15)

            #define ICE 7                       // tile 6 is moss, so ice, which has no tile, moves up by one
            int Node(int2 p) { int m = (int)(LOAD_TEXTURE2D(_Grid, clamp(p, int2(0, 0), int2(448, 352))).g * 255 + .5); return m == 6 ? ICE : m; }
            bool Built(int m) { return m >= 2 && m <= 4; }
            half4 Relief(int m, float2 uv, float2 dx, float2 dy) { return SAMPLE_TEXTURE2D_ARRAY_GRAD(_TilesN, sampler_TilesN, uv, m, dx, dy); }
            float4 _IceEnd[4];                  // walls about to break: middle, reach, how far cracked (FrostStage)
            // Ground made of ice: straight-edged crystals grown together, clear and dark in the middle, white with rime along every edge
            half4 IceLook(float3 ws, half3 n, float3 au, float3 av, float2 uv, half inside)
            {
                half3 v = normalize(_WorldSpaceCameraPos - ws); float2 q = float2(uv.x * 1.55 + uv.y * .32, uv.y * .80), slide = float2(dot(v, au), dot(v, av)); float3 a = Crystals(q * 1.7), b = Crystals(q * 2.9 - slide * .9 + 5); float2 t = float2(Hash21(a.xy + 3), Hash21(a.xy + 17)) - .5, t2 = float2(Hash21(b.xy + 3), Hash21(b.xy + 17)) - .5;
                half crack = 0; [unroll] for (int k = 0; k < 4; k++) { float2 d = ws.xy - _IceEnd[k].xy; crack = max(crack, _IceEnd[k].w * step(dot(d, d), _IceEnd[k].z * _IceEnd[k].z)); }
                half rim = smoothstep(.16, .02, a.z), rime = smoothstep(.34, .02, inside + (Noise2(ws.xy * 5) - .5) * .30), dust = Noise2(uv * 9) * Noise2(uv * 21 + 7), flaw = smoothstep(.055, .0, b.z) * .45 + Flaw(q * 2.1 - slide * 1.6, .035) * .5, broken = crack * smoothstep(.03 + .10 * crack, 0, abs(Noise2(uv * 3.3) + .35 * Noise2(uv * 8.7) - .67));
                n = normalize(n + au * (t.x * .95) + av * (t.y * .95)); half white = saturate(rim * .50 + rime * .60 + flaw * .45 + smoothstep(.38, .75, dust) * .45 + smoothstep(.45, .95, n.y) * .45 + broken);
                half open = SkyVis(ws); half3 c = lerp(half3(.020, .050, .070), half3(.120, .215, .250), saturate(.26 + t.x * .7 + t2.y * .55 + .2 * Noise2(ws.xy * 1.3))); c = lerp(c, half3(.30, .41, .45), white); half back = saturate((ws.z - .2) / 3); c *= lerp(1, .55, back);
                half3 o = Lit(c, n, ws, 1) + Lit(c * .30, -n, ws, .6) + c * (lerp(.55, .12, open) * (1 - back * .7)) + Gleam(n, v, ws, 60) * (1.3 - back) + Gleam(normalize(n + au * t2.x + av * t2.y), v, ws, 90) * .5; return half4(o, 1);
            }
            // Colour of one material. Natural ground turns from warm loam to grey stone to near-black slate with depth.
            half3 Tile(int m, float2 uv, float2 dx, float2 dy, float3 ws)
            {
                half3 c = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Tiles, sampler_Tiles, uv, m, dx, dy).rgb; half l = dot(c, LUM); half big = Noise2(ws.xy * .17 + 3);
                half mid = smoothstep(31, 24, ws.y + big * 5), deep = smoothstep(15, 9, ws.y + big * 5);
                if (m == 0) { c = lerp(c, l * half3(1.18, 1.0, .88), mid * .75); c = lerp(c, l * lerp(half3(.62, .66, .80), half3(1.05, .50, .47), smoothstep(.45, .8, Noise2(ws.xy * .23 + 40))), deep * .85); }
                else if (m == 1) { c *= lerp(1, half3(.74, .76, .84), max(mid * .4, deep)); }
                else if (m == 5) c *= 1.05;
                else { c = lerp(c, l * half3(1.02, .96, .96), deep * .45); if (m == 2) { c *= lerp(half3(1.10, 1.02, 1.0), half3(1.30, 1.16, 1.12), mid); c = lerp(c, dot(c, LUM) * _Stone.rgb, _Stone.a); } }
                return c * (.80 + .40 * Noise2(ws.xy * .41 + 11));
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 n = normalize(i.n); float3 ws = i.ws; float2 xy = ws.xy - n.xy * .20;      // look a little inside the ground
                // Texture axes: the front uses x,y; tops and sides use depth, joined so stones wrap around the edge
                float3 au = float3(1, 0, 0), av = float3(0, 1, 0); float2 uv = ws.xy;
                if (abs(n.z) < .55) { if (abs(n.y) > abs(n.x)) { float k = n.y < 0 ? -.45 : 1; uv = float2(ws.x, ws.y + k * (ws.z + .6)); av = float3(0, 0, sign(k)); } else { float k = n.x < 0 ? -1 : 1; uv = float2(ws.x + k * (ws.z + .6), ws.y); au = float3(0, 0, k); } }      // the sign keeps depth from cancelling height on ceilings and left walls, which smeared the picture
                uv *= .125; float2 dx = ddx(uv), dy = ddy(uv);
                if (_Back > 1.5)
                {   // The far walls of a castle: the same stone, one storey of air behind the fight. Darker, cooler, softer than anything one can stand on
                    float2 bu = uv * .82 + .21; half4 rb = Relief(2, bu, dx * .82, dy * .82); half3 cb = Tile(2, bu, dx * .82, dy * .82, ws); half big = Noise2(ws.xy * .26) * .6 + Noise2(ws.xy * .83 + 9) * .4;
                    cb = lerp(dot(cb, LUM) * half3(.90, .99, 1.12), cb, .45); half wash = smoothstep(.50, .62, Noise2(ws.xy * .31 + 21) * .7 + Noise2(ws.xy * 1.7 + 4) * .3 - rb.b * .10); cb = lerp(cb * lerp(.62, 1.14, rb.b), dot(cb, LUM) * half3(.98, 1.0, 1.02) * 1.10, wash * .55);      // old plaster still sticks to it here and there
                    half2 tb = (rb.rg * 2 - 1) * lerp(.9, .25, wash); cb *= .40 * lerp(.70, 1.16, big); half run = smoothstep(.55, .85, Noise2(float2(ws.x * 2.7, ws.y * .22)) * .75 + Noise2(ws.xy * 1.1) * .25); cb *= 1 - .38 * run;      // rain has run down it
                    float away = max(0, .5 - SAMPLE_TEXTURE2D(_Grid, sampler_Grid, ((ws.xy + float2(-.30, .60)) * 4 + .5) / GRID).r) * 255 / 36, near = max(0, .5 - SAMPLE_TEXTURE2D(_Grid, sampler_Grid, (ws.xy * 4 + .5) / GRID).r) * 255 / 36;
                    cb *= lerp(.30, 1, smoothstep(0, 1.7, away)) * lerp(.45, 1, smoothstep(0, .7, near)); half3 nb = normalize(n + au * tb.x + av * tb.y); if (ws.y > 72) cb = dot(cb, LUM) * half3(2.9, 1.85, .95); cb = Stain(cb, ws, nb); return half4(Lit(cb, nb, ws, 1.25) + stainGlow, 1);
                }
                if (_Back > .5)
                {   // Back wall: another plane, never to be mistaken for ground. Big soft shapes, dark, cool, almost without contrast
                    float2 mu = uv * 1.6; half earth = smoothstep(27, 31, ws.y + (Noise2(ws.xy * .6 + 5) - .5) * 5); uv = uv * .6 + .37; half4 rb = lerp(Relief(1, uv, dx * .6, dy * .6), Relief(0, uv, dx * .6, dy * .6), earth); half2 tb = (rb.rg * 2 - 1) * lerp(.55, .85, earth);
                    half3 soil = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Tiles, sampler_Tiles, uv, 0, dx * .6, dy * .6).rgb; half l = dot(SAMPLE_TEXTURE2D_ARRAY_GRAD(_Tiles, sampler_Tiles, uv, 1, dx * .6, dy * .6).rgb, LUM);
                    half big = Noise2(ws.xy * .22) * .6 + Noise2(ws.xy * .71 + 9) * .4, v0 = .62 * lerp(.028, l, .20) * lerp(.62, 1.25, big) * lerp(.80, 1.12, rb.b) * lerp(1, 1.7, smoothstep(26, 34, ws.y));
                    float away = max(0, .5 - SAMPLE_TEXTURE2D(_Grid, sampler_Grid, ((ws.xy + float2(-.25, .55)) * 4 + .5) / GRID).r) * 255 / 36, near = max(0, .5 - SAMPLE_TEXTURE2D(_Grid, sampler_Grid, (ws.xy * 4 + .5) / GRID).r) * 255 / 36;      // units to the ground in front
                    v0 *= lerp(.22, 1, smoothstep(0, 1.7, away)) * lerp(.45, 1, smoothstep(0, .7, near));
                    half3 cb = v0 * lerp(lerp(half3(.86, .98, 1.10), half3(1.05, 1.0, .92), smoothstep(26, 34, ws.y)), half3(.80, .98, 1.16), smoothstep(16, 6, ws.y));
                    // Near the top it is the far bank of the pit: shaded soil with a skin of grass, not a bare grey sheet
                    cb = lerp(cb, soil * .50 * lerp(.70, 1.10, big) * lerp(.35, 1, smoothstep(0, 1.7, away)) * lerp(.55, 1, smoothstep(0, .7, near)), earth); half turf = smoothstep(.62, .40, SkyMap(ws.xy + float2(0, .55 + .5 * Noise2(ws.xx * 1.7))).b) * step(29, ws.y); turf = max(turf, smoothstep(.25, .5, n.y) * step(29, ws.y));
                    UNITY_BRANCH if (turf > .01) { half4 mr = Relief(6, mu, dx * 1.6, dy * 1.6); half3 g = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Tiles, sampler_Tiles, mu, 6, dx * 1.6, dy * 1.6).rgb; turf = smoothstep(.3, .6, turf + (mr.b - .5) * .6); cb = lerp(cb, g * .62, turf); tb = lerp(tb, mr.rg * 2 - 1, turf); }
                    half3 nb = normalize(n + au * tb.x + av * tb.y); cb = Stain(cb, ws, nb); return half4(Lit(cb, nb, ws, 1.15) + stainGlow, 1);
                }
                if (_Prop > -.5)
                {   // piers behind the play line: same masonry, held back in value so nobody tries to stand on them
                    int k = (int)(_Prop + .5); half3 cp = Tile(k, uv, dx, dy, ws); half4 rp = Relief(k, uv, dx, dy); half2 tp = rp.rg * 2 - 1; cp = lerp(dot(cp, LUM) * half3(.98, 1.0, 1.02), cp, .50) * .58 * half3(.95, 1.0, 1.06) * lerp(.72, 1.1, rp.b);
                    cp = lerp(cp, half3(.055, .085, .028), .8 * _Moss * smoothstep(.62, .80, Noise2(ws.xy * .7 + 5) + .22 * saturate(n.y))); return half4(Lit(cp, normalize(n + au * tp.x + av * tp.y), ws, 1) + half3(.010, .012, .013) * SkyVis(ws), 1);      // solid stone: no veil over it, or it looks like glass
                }
                // The two strongest materials around this point. Built things keep straight borders, natural ones a ragged border.
                int here = Node(int2(floor(xy * 4 + .5))); float wob = Built(here) ? 0 : .34; xy += (float2(Noise2(ws.xy * 2.3), Noise2(ws.xy * 2.3 + 17)) - .5) * wob;
                float2 g = xy * 4, b = floor(g), f = g - b; int4 m = int4(Node(int2(b)), Node(int2(b) + int2(1, 0)), Node(int2(b) + int2(0, 1)), Node(int2(b) + int2(1, 1)));
                float4 w = float4((1 - f.x) * (1 - f.y), f.x * (1 - f.y), (1 - f.x) * f.y, f.x * f.y); int ma = m.x, mb = m.x; float wa = 0, wb = 0;
                [unroll] for (int k = 0; k < 4; k++) { float t = dot(w, float4(m == m[k])); if (m[k] == ma) { wa = max(wa, t); } else if (t > wa) { mb = ma; wb = wa; ma = m[k]; wa = t; } else if (t > wb) { mb = m[k]; wb = t; } }
                UNITY_BRANCH if (max(ma, mb) == ICE)
                {   // a ragged border of rime where it has frozen to the ground
                    half own = ma == ICE ? wa : wb, other = ma == ICE ? wb : wa; if (own + (Noise2(ws.xy * 6) - .5) * .5 >= other) return IceLook(ws, n, au, av, uv * 8, max(0, SAMPLE_TEXTURE2D(_Grid, sampler_Grid, (ws.xy * 4 + .5) / GRID).r - .5) * 255 / 36);
                    if (ma == ICE) ma = mb; wb = 0;
                }
                // Seen from far away loam calms down, so that masonry, iron and the players stand out from it
                half far = smoothstep(.0045, .0090, max(length(dx), length(dy))); float calm = 1 + (ma == 0 ? 1.8 : 0) * far;
                half3 c = Tile(ma, uv, dx * calm, dy * calm, ws); half4 r = Relief(ma, uv, dx * calm, dy * calm); half seam = 1;
                if (wb > .01)
                {
                    half3 c2 = Tile(mb, uv, dx, dy, ws); half4 r2 = Relief(mb, uv, dx, dy); bool built = Built(ma) || Built(mb);
                    half q = built ? step(wa, wb) : smoothstep(-.12, .12, (wb + r2.b * .45) - (wa + r.b * .45)); c = lerp(c, c2, q); r = lerp(r, r2, q); seam = lerp(.42, 1, smoothstep(0, built ? .5 : .28, abs(wa - wb))); if (q > .5) ma = mb;
                }
                half4 grid = SAMPLE_TEXTURE2D(_Grid, sampler_Grid, (ws.xy * 4 + .5) / GRID); float inside = max(0, grid.r - .5) * 255 / 36, below = grid.a * 255 / 32;      // both in units
                #if !defined(SHADER_API_GLES3)
                {   // second, finer layer of the same relief: grit and hairline cracks up close, gone by itself in the wide view
                    half4 fine = Relief(ma, uv * 5.3 + .21, dx * 5.3, dy * 5.3); c *= lerp(.88, 1.10, fine.b); r.rg += (fine.rg - .5) * .28;
                }
                #endif
                half moss = saturate(grid.b * 2 - 1), fresh = saturate(1 - grid.b * 2) * smoothstep(.9, .2, inside); if (ma == 4) fresh = 0;
                {   // stones and blocks throw small shadows on what lies lower, away from the light at the upper left
                    static const float D[4] = { .035, .08, .15, .25 }; float2 to = float2(-.56, .83) * .125; half up = 0; [unroll] for (int k = 0; k < 4; k++) up = max(up, Relief(ma, uv + to * D[k], dx, dy).b - r.b - D[k] * 1.1); c *= 1 - .38 * smoothstep(.02, .30, up);
                }
                c *= seam * lerp(.86, 1.10, r.b); if (ws.y > 72 && ma == 4) c = lerp(c, dot(c, LUM) * half3(2.35, 1.42, .46), smoothstep(1.10, 1.02, inside));      // the vault: iron, plated with gold where one can touch it

                bool isFront = n.z < -.5; half onTop = smoothstep(.35, .7, n.y); half2 tn = (r.rg * 2 - 1) * (1.15 + fresh) * (ma == 0 ? 1 - .35 * far : 1); half under = smoothstep(34, 26, ws.y);
                // Moss: a thick skin on the old surface that hangs over the edge in uneven tongues
                float drip = .20 + .46 * pow(Noise2(float2(ws.x * 1.9, 3)), 2) + .22 * Noise2(float2(ws.x * 6.1, 9)); half cover = moss > .3 && ma < 2 ? saturate(max(onTop, smoothstep(.0, -.05, below - drip) * step(-.3, n.y))) : 0;
                half tuft = Noise2(ws.xz * 7 + ws.y * 7);
                UNITY_BRANCH if (cover > .01)
                {
                    float2 mu = uv * 1.6; half4 mr = Relief(6, mu, dx * 1.6, dy * 1.6); half3 green = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Tiles, sampler_Tiles, mu, 6, dx * 1.6, dy * 1.6).rgb * half3(1.35, 1.30, 1.0); cover = saturate(cover * smoothstep(.0, .10, drip + .10 * (mr.b - .4) - below + onTop));
                    green *= lerp(.62, 1.25, saturate(.35 + .45 * tuft + .30 * (1 - below / drip))); green = lerp(green, dot(green, LUM) * half3(1.9, 1.35, .42), .60 * smoothstep(.50, .85, Noise2(ws.xz * .55 + 7))); green *= lerp(.55, 1, smoothstep(0, .16, drip - below + onTop));      // sunburnt patches, and shade under the hem
                    c = lerp(c, green, cover); tn = lerp(tn, (mr.rg * 2 - 1) * 1.2, cover);
                }
                c *= 1 - .45 * (1 - cover) * step(.3, moss) * smoothstep(.30, .0, below - drip) * step(below, drip + .3) * (1 - onTop);   // shadow under the moss
                // Trodden floor: packed grit and sunk stones wherever one can walk on bare ground. It ends in a ragged edge
                half tread = (1 - cover) * (1 - fresh) * (ma < 2 ? 1 : 0) * max(smoothstep(.45, .75, n.y), smoothstep(.24, .10, below) * smoothstep(.05, .30, n.y) * smoothstep(.25, .5, abs(n.z))), floorLit = 0;
                UNITY_BRANCH if (tread > .01)
                {
                    float2 pu = uv * 1.3 + .13; half4 pr = Relief(8, pu, dx * 1.3, dy * 1.3); half3 pc = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Tiles, sampler_Tiles, pu, 8, dx * 1.3, dy * 1.3).rgb; half l = dot(pc, LUM); tread = smoothstep(.25, .60, tread + (pr.b - .4) * .5 + (Noise2(ws.xz * 1.7 + ws.y) - .5) * .35);
                    pc = lerp(pc, l * half3(1.02, 1.0, 1.0), smoothstep(26, 14, ws.y) * .5); pc = lerp(pc, l * half3(.88, .98, 1.10), smoothstep(14, 8, ws.y)); pc *= lerp(half3(.60, .46, .34), .95, smoothstep(32, 24, ws.y)) * lerp(.75, 1.10, pr.b);      // up in the daylight it is trodden loam, down in the mine pale grit
                    c = lerp(c, pc, tread); tn = lerp(tn, (pr.rg * 2 - 1) * 1.2, tread); floorLit = tread;
                }
                // Raw ground where something exploded: darker, damp, no worn edge
                if (ma < 2) c = lerp(c, dot(c, LUM) * lerp(half3(1.0, .98, 1.0), half3(1.75, 1.02, .58), smoothstep(16, 28, ws.y)), fresh * .75); c *= lerp(1, lerp(.42, .80, tuft), fresh);
                // Worn pale lip along every edge one can stand on
                half rimUp = smoothstep(.20, .06, below) * smoothstep(.08, .32, n.y) * smoothstep(.25, .5, abs(n.z)), brow = max(onTop * .75, rimUp); if (isFront || abs(n.z) > .3) c *= lerp(1, .34, smoothstep(.15, .03, inside) * (1 - saturate(brow * 2)) * (1 - cover));   // thin dark edge where one cannot stand
                half lip = (1 - cover) * (1 - fresh * (ma < 2 ? .95 : .55)) * brow * (ma == 4 ? .35 : 1); half3 pale = lerp(dot(c, LUM).xxx, half3(.58, .49, .36), .30) * 1.5 * lerp(.50, 1.18, smoothstep(.10, .75, r.b)) * lerp(.80, 1.12, Noise2(ws.xz * 1.3 + ws.y));
                c = lerp(c, lerp(pale, pale * half3(.88, .98, 1.08), smoothstep(14, 8, ws.y)), lip * lerp(.38, .72, under) * (1 - floorLit * .85));
                // The inside of the ground falls off into shade: eyes go to the edges, where the game is
                if (isFront) c *= lerp(1, lerp(.66, .64, under), smoothstep(.35, 3.2, inside));
                else c *= lerp(1, .60, saturate((ws.z - .8) / 3) * (1 - onTop * .5));

                n = normalize(n + au * tn.x + av * tn.y); c = Stain(c, ws, n); half3 o = Lit(c, n, ws, 1) + stainGlow;
                // Damp slate and iron answer the light that falls on them
                half gloss = ma == 4 ? .95 : ma == 1 ? .55 : ma == 0 ? .16 + .30 * smoothstep(20, 6, ws.y) + fresh * .4 : ma == 2 ? .16 : .14; gloss *= 1 - cover; half3 v = normalize(_WorldSpaceCameraPos - ws);
                half s = pow(saturate(dot(n, normalize(v + half3(-.45, .85, -.25)))), 26); half fres = pow(1 - saturate(dot(n, v)), 4); o += (o / max(c, .03)) * (s * .30 + fres * .10) * gloss * (.35 + .65 * r.b);
                o += lip * under * half3(.030, .026, .021);                       // a breath of light so floors read even in the darkest corner
                return half4(o, 1);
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

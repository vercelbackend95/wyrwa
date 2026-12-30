// The light around a crate, so its rarity is read from across the screen: a soft halo, a pillar of light, rising motes and, for legendary, turning rays.
// One quad per crate, no textures. uv0 = position in world units: x from the middle, y from the floor.
Shader "Wyrwa/CrateGlow"
{
    Properties
    {
        _Color ("Rarity colour", Color) = (1,1,1,1)
        _Show ("Strength", Float) = 1
        _Tall ("Height of the pillar, 0 = none", Float) = 0
        _Rays ("Turning rays", Float) = 0
        _Seed ("Seed", Float) = 0
        _Day ("Density in daylight", Float) = 3.2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" } ZWrite Off Cull Off Blend One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Common.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; float _Show, _Tall, _Rays, _Seed, _Day;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; };
            V vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.uv = i.uv; return o; }

            // Small sparks that drift upwards; every cell holds at most one
            half Motes(float2 p, float size, float speed, float t)
            {
                float2 q = float2(p.x, p.y - t * speed) / size, id = floor(q); float r = Hash21(id + _Seed), s = Hash21(id * 1.7 + 11.3 + _Seed); q = frac(q) - .5 - float2(sin(t * (1 + r) + r * 40) * .22, s * .5 - .25);
                return step(.55, r) * smoothstep(.15, .02, length(q) * lerp(1, 2.2, s)) * (.55 + .45 * sin(t * (3 + 5 * s) + r * 30));
            }
            half4 frag(V i) : SV_Target
            {
                float2 p = i.uv; float t = _Time.y + _Seed * 7.3; half open = SkyVis(i.ws), beat = .92 + .08 * sin(t * 2.3);
                // Halo behind the crate. The floor cuts it off softly
                float2 h = float2(p.x, p.y - .38); half halo = max(0, exp(-dot(h, h) * 1.9) - .06) * .62, sole = smoothstep(-.05, .30, p.y);
                half sum = halo, line_ = 0, day = 0;      // day: the pillar as paint, held denser towards the top than the light
                if (_Tall > 0)
                {   // pillar: a thin bright core in a wide veil, with slow streaks climbing through it
                    half up = saturate(p.y / _Tall), fade = (1 - up) * (1 - up) * (1 + up * .8), wide = lerp(.34, .20, up), k = p.x / wide;
                    half streak = .55 + .9 * Noise2(float2(p.x * 11 + _Seed * 5, p.y * .8 - t * 1.1)) * Noise2(float2(p.x * 23 - 7, p.y * 1.7 - t * 2.1)) * 2;
                    half veil = exp(-k * k) * fade * streak, core = exp(-k * k * 14) * fade; line_ = core * .55; sum += veil * .62 + core * .30; day = exp(-k * k * .8) * smoothstep(1, .30, up) * (.55 + .45 * streak) * 1.1;
                    half dust = Motes(p, .30, .75, t) + Motes(p + 3.1, .19, 1.15, t) * .8; sum += dust * exp(-p.x * p.x * 3.2) * saturate(1.15 - p.y / (_Tall * .85)) * 1.1; line_ += dust * .25;
                }
                if (_Rays > 0) { float a = atan2(h.x, h.y), d = length(h); half f = saturate(sin(a * 7 + t * .35) * .5 + sin(a * 11 - t * .27 + 2) * .5 - .15) * smoothstep(.35, .75, d) * smoothstep(1.75, .7, d); sum += f * _Rays; }
                half show = sole * _Show * beat; sum *= show;
                half3 light = lerp(_Color.rgb, 1, saturate(line_ * .8)) * sum * 1.15;
                // Under the open sky pure light drowns: the sky is already as bright. There the glow is painted instead, as a dense veil in a deep
                // version of the colour that covers what is behind it, and the bright core stands out against that veil. _Day: how dense
                half cover = saturate(1 - exp(-(day * show + sum * .55) * _Day)); half3 deep = _Color.rgb * half3(.90, lerp(.75, 1.0, _Color.b), .86);
                half3 paint = lerp(deep, _Color.rgb * 1.5 + .22, saturate(line_ * show * 1.6)) * cover;
                return half4(lerp(light, paint, open), cover * open);
            }
            ENDHLSL
        }
    }
}

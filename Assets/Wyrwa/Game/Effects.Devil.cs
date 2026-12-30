using UnityEngine;

namespace Wyrwa
{
    /// <summary>Hellfire: the devil's trident as it leaves his hand, flies, strikes, burns in the ground and takes shape again. Called by DevilStage.</summary>
    public sealed partial class Effects
    {
        static readonly Color Hell = new Color(1, .48f, .16f);

        void Flame(Vector2 at, float z, Vector2 v, float s0, float s1, float life, float heat = 1.05f) { ref var b = ref Add(Smoke, 2, V(at, z), V(v, 0), s0, s1, life, Oil); b.heat = heat; b.soft = .1f; b.drag = 4; b.grav = -5; }
        /// <summary>A soft curl of fire from the sheet, for flames that lie close to the trident and must not hide it.</summary>
        void Curl(Vector2 at, float z, Vector2 v, float size, float life, float heat = 1) { if (!sheets) { Flame(at, z, v, size * .6f, size * .3f, life, heat); return; } ref var b = ref Sheet(FireBall, 1, V(at, z), V(v, 0), size * 1.7f, 1.25f, R(0, 6.28f), life, Oil, heat); b.drag = 4; b.flip = Random.value < .5f; }
        void Soot(Vector2 at, float z, Vector2 v, float s0, float s1, float life, float alpha) { ref var b = ref Add(Smoke, 0, V(at, z), V(v, 0), s0, s1, life, FxTune.SmokeLate); b.alpha = alpha; b.soft = .7f; b.drag = 3; b.grav = -2; }
        void Spit(Vector2 at, float z, Vector2 v, float size, float life, Color32 c, float heat) { ref var b = ref Add(Spark, 4, V(at, z), V(v, 0), size, size * .3f, life, c); b.heat = heat; b.len = .055f; b.grav = 14; b.drag = 1.6f; b.hit = Bounce; }
        /// <summary>Embers of the common trident are amber and hot, those of a dearer one burn in its own colour.</summary>
        static float Warm(int kind) => kind == 0 ? 1 : .22f;

        /// <summary>It leaves his hand. d: where it goes.</summary>
        public void TridentThrow(Vector2 at, Vector2 d, Color32 core, int kind)
        {
            Blaze(V(at, -1.4f), kind == 0 ? Hell : (Color)core, 6, 8, 11); core.a = 150; Add(Glow, 5, V(at, -.6f), default, 1.4f, .9f, .12f, core).drag = 0; ref var r = ref Add(Shock, 3, V(at, -.6f), V(d * 4, 0), .25f, 1.0f, .18f, new Color32(255, 190, 140, 255)); r.alpha = .6f; core.a = 255;
            for (int i = 0; i < 6; i++) Curl(at - d * R(.2f, 1.1f) + Random.insideUnitCircle * .10f, .30f, d * R(2, 7) + Random.insideUnitCircle * 1.2f, R(.12f, .20f), R(.10f, .20f)); for (int i = 0; i < 10; i++) Spit(at, -.4f, d * R(6, 20) + Random.insideUnitCircle * 5, .05f, R(.15f, .4f), core, Warm(kind)); for (int i = 0; i < 3; i++) Soot(at - d * .4f, .7f, d * R(2, 5) + Random.insideUnitCircle, .16f, R(.4f, .6f), R(.35f, .7f), .4f);
        }
        /// <summary>One frame of the flight: a comet's tail of fire streaming back from the points behind the trident, sparks and a thin wake of soot. flown: metres since it left the hand.</summary>
        public void TridentTail(Vector2 tip, Vector2 v, float dt, Color32 core, int kind, float flown)
        {
            float go = v.magnitude * dt; if (go < .001f) return; var d = v.normalized; var side = new Vector2(-d.y, d.x); int k = Mathf.Max(1, Mathf.CeilToInt(go / .3f));
            if (sheets && flown > .5f)
            {
                float half = Mathf.Min(1.45f, .25f + flown * .38f), back = Mathf.Atan2(-d.y, -d.x), n = 16 + Time.time * 46 % 31; ref var a = ref Sheet(Stream, 1, V(tip - d * (half + .18f), .22f), default, half, 1, back, Once, Oil, 1.05f); a.soft = 1 + n;
                ref var b = ref Sheet(Stream, 1, V(tip - d * (half * .62f + .30f), .12f), default, half * .62f, 1, back + .04f, Once, Oil, 1.12f); b.soft = 1 + 16 + (n - 16 + 13) % 31; b.alpha = .75f;
            }
            for (int i = 0; i < k; i++)
            {
                var p = tip - d * (.30f + go * i / k); if (!sheets) Flame(p - d * .3f + side * R(-.15f, .15f), .1f, v * .3f, .10f, .04f, R(.10f, .16f), 1);
                if (Random.value < .6f) Spit(p + side * R(-.22f, .22f), .05f, d * R(2, 9) + Random.insideUnitCircle * 2, .04f, R(.2f, .55f), core, Warm(kind)); if (Random.value < .4f) Soot(p - d * 1.4f, .5f, d * 2 + Random.insideUnitCircle * .4f, .10f, R(.24f, .40f), R(.35f, .7f), .30f);
            }
            core.a = 120; Add(Glow, 5, V(tip - d * .3f, .30f), default, 1.15f, 1.15f, Once, core).drag = 0; if (kind == 3) { core.a = 90; Add(Glow, 5, V(tip - d * .9f, .30f), default, 1.7f, 1.7f, Once, core).drag = 0; }
        }
        /// <summary>It goes into somebody.</summary>
        public void TridentHit(Vector2 at, Vector2 d, Color32 core, int kind)
        {
            Blaze(V(at, -1.5f), kind == 0 ? Hell : (Color)core, 8, 9, 8); ref var c = ref Add(Core, 5, V(at, -.9f), default, .55f, .7f, .035f, White); c.drag = 0; c.alpha = Budget(); core.a = 170; Add(Glow, 5, V(at, -.8f), default, 1.9f, 1.2f, .20f, core).drag = 0; core.a = 255; ref var r = ref Add(Shock, 3, V(at, -.8f), default, .3f, 1.5f, .2f, new Color32(255, 180, 130, 255)); r.alpha = .8f;
            for (int i = 0; i < 9; i++) { float a = i / 8f * 2 - 1; Flame(at, -.6f, Dir(Mathf.Atan2(d.y, d.x) + a * .8f) * R(6, 13), .16f, R(.28f, .46f), R(.16f, .32f)); } for (int i = 0; i < 16; i++) Spit(at, -.6f, d * R(4, 18) + Random.insideUnitCircle * 8, .06f, R(.2f, .6f), core, Warm(kind));
        }
        /// <summary>It strikes the ground: a short blast, then fire out of the hole against the way it came.</summary>
        public void TridentLand(Vector2 at, Vector2 d, float r, Color32 core, int kind)
        {
            Boom(at, r * .80f, false); var n = Vector2.Lerp(Normal(at), -d, .35f).normalized; core.a = 150; Add(Glow, 5, V(at, -.9f), default, r * 1.6f, r, .3f, core).drag = 0; core.a = 255;
            for (int i = 0; i < 10; i++) { float u = i / 9f; Flame(at + n * u * .5f, R(-.8f, -.2f), n * Mathf.Lerp(5, 17, u) * Mathf.Sqrt(r) * .8f + Random.insideUnitCircle * 2.2f, .22f, R(.24f, .5f) * Mathf.Sqrt(r), R(.28f, .52f)); } for (int i = 0; i < 14; i++) Spit(at, -.6f, n * R(6, 17) + Random.insideUnitCircle * 6, .06f, R(.4f, .9f), core, Warm(kind));
        }
        /// <summary>One frame of it standing in the ground. left: from 1 to 0.</summary>
        public void TridentBurns(Vector2 tip, Vector2 d, float left, float dt, Color32 core, int kind)
        {
            for (float a = dt * Mathf.Lerp(85, 40, left); a > 0; a--) { if (a < 1 && Random.value > a) break; float u = R(.15f, 1.55f); Curl(tip - d * u + Random.insideUnitCircle * .08f, R(-.1f, .3f), Vector2.up * R(1, 3.2f), R(.10f, .20f), R(.18f, .40f), .98f); }
            if (Random.value < dt * 14) Spit(tip - d * R(.2f, 1.5f), -.2f, new Vector2(R(-2, 2), R(2, 6)), .045f, R(.4f, .9f), core, Warm(kind)); core.a = (byte)(80 + 50 * left); Add(Glow, 5, V(tip - d * .5f, -.4f), default, 1.3f, 1.3f, Once, core).drag = 0;
        }
        /// <summary>It falls to embers, from the points to the end of the shaft.</summary>
        public void TridentAsh(Vector2 tip, Vector2 d, Color32 core, int kind)
        {
            for (int i = 0; i < 26; i++) { float u = i / 25f; var p = tip - d * (u * 1.6f); Spit(p + Random.insideUnitCircle * .06f, R(-.3f, .2f), new Vector2(R(-1.6f, 1.6f), R(.5f, 4.5f)), .05f, R(.3f, 1), core, Warm(kind)); if (i % 3 == 0) { Flame(p, -.2f, Vector2.up * 2, .14f, .22f, .22f); Soot(p, .3f, Vector2.up * R(.5f, 1.4f), .12f, .34f, R(.5f, .9f), .35f); } }
        }
        /// <summary>One frame of a new one taking shape in his fist: fire runs out along the shaft both ways. u: from 0 to 1.</summary>
        public void Rekindle(Vector3 fist, Vector2 d, float u, float dt, Color32 core, int kind)
        {
            Vector2 at = fist; float reach = Ease(u); for (float a = dt * 150; a > 0; a--) { if (a < 1 && Random.value > a) break; float q = R(-.8f, .85f) * reach; Curl(at + d * q + Random.insideUnitCircle * .05f, fist.z + .10f, d * (q * 5) + Vector2.up * R(.5f, 2), R(.09f, .15f), R(.10f, .22f), 1.05f); if (Random.value < .3f) Spit(at + d * q, fist.z - .2f, d * (q * 8) + Random.insideUnitCircle * 2, .035f, R(.15f, .4f), core, Warm(kind)); }
            core.a = (byte)(150 * (1 - u * .6f)); Add(Glow, 5, V(at, fist.z - .3f), default, .9f, .9f, Once, core).drag = 0;
        }
    }
}

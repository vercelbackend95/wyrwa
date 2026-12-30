using UnityEngine;

namespace Wyrwa
{
    /// <summary>Cold: frost, splinters of ice and the pale light of the ice sorceress. Called by FrostStage.</summary>
    public sealed partial class Effects
    {
        static readonly Color32 Rime = new Color32(200, 244, 240, 255), Snow = new Color32(238, 252, 250, 255), Fog = new Color32(206, 230, 230, 255), Foe = new Color32(255, 62, 58, 255);
        static readonly Color Cold = new Color(.66f, .98f, .92f);
        Rocks splinters;
        /// <summary>Clear ice. see: how much one looks through it.</summary>
        public static Material IceMaterial(string name, float see, float lift, float size, bool depth)
        {
            var m = new Material(Shader.Find("Wyrwa/Ice")) { name = name }; m.SetFloat("_See", see); m.SetFloat("_Lift", lift); m.SetFloat("_Size", size); m.SetFloat("_ZW", depth ? 1 : 0); return m;
        }
        public void FrostBegin(Material ice) { splinters = Meshes("Ice splinters", ice, MaxRocks / 2, "FrShard", "FrIcicle"); }
        /// <summary>Every frame, before the other effects: the splinters fly like stones.</summary>
        public void FrostTick(float dt) { if (hold > 0 && holdIn <= 0) dt *= .06f; Stones(splinters, Mathf.Min(dt, .05f)); }

        void Mist(Vector2 at, float z, Vector2 v, float s0, float s1, float life, float alpha, byte layer) { ref var b = ref Add(Smoke, layer, V(at, z), V(v, 0), s0, s1, life, Fog); b.alpha = alpha; b.soft = .85f; b.drag = 3; }
        void Glint(Vector2 at, float z, Vector2 v, float size, float life, float grav = 3) { ref var b = ref Add(Spark, 4, V(at, z), V(v, 0), size, size * .3f, life, Snow); b.heat = .22f; b.len = .05f; b.drag = 2.2f; b.grav = grav; }
        void Flake(Vector2 at, float z, Vector2 v, float size, float life) { ref var b = ref Add(Glow, (byte)(z < 0 ? 4 : 1), V(at, z), V(v, 0), size * 2, size, life, Snow); b.drag = 1.2f; b.grav = .8f; }

        /// <summary>Ice breaks: splinters, fine white dust and a cold flash. push: where it is thrown, power 1 = a spear.</summary>
        public void IceBurst(Vector2 at, Vector2 push, float power, float spread = .15f)
        {
            int c = (int)(9 * power); for (int i = 0; i < c && splinters.n < splinters.a.Length; i++)
            {
                var d = Random.insideUnitCircle; float big = Random.value; splinters.a[splinters.n++] = new Rock { p = V(at + d * spread, R(-.6f, .5f)), v = V(d * R(3, 8) + push * R(.3f, 1) + Vector2.up * R(1, 6), R(-4, 2)), q = Random.rotationUniform, spin = Random.insideUnitSphere * 1100, size = .7f + big * big * 1.9f, life = R(.7f, 1.7f), c = White };
            }
            for (int i = 0; i < c; i++) { var d = Dir(R(0, 6.283f)); ref var b = ref Add(Grit, 4, V(at + d * spread, R(-.7f, .5f)), V(d * R(2, 9) + push * R(.3f, 1) + Vector2.up * 2, 0), R(.02f, .06f), .02f, R(.4f, 1), Snow); b.grav = 26; b.drag = 1; b.hit = Bounce; }
            for (int i = 0; i < 3 + 3 * power; i++) { var d = Random.insideUnitCircle; Mist(at + d * spread, i % 2 == 0 ? -.5f : .8f, d * 5 + push * .3f, .10f, R(.28f, .55f) * (.6f + power * .25f), R(.18f, .42f), .36f, (byte)(i % 2 == 0 ? 3 : 0)); }
            for (int i = 0; i < 6 * power; i++) Glint(at, -.5f, Dir(R(0, 6.283f)) * R(3, 11) + push * .4f, .045f, R(.15f, .5f), 9);
            Color32 g = Rime; g.a = 150; Add(Glow, 5, V(at, -.8f), default, .9f + .5f * power, .7f, .16f, g).drag = 0; Blaze(V(at, -1.4f), Cold, 2.5f + 2 * power, 5 + power, 7, true);
        }

        // ---------- spear ----------

        public void SpearThrow(Vector2 at, Vector2 d, Color32 core)
        {
            Blaze(V(at, -1.4f), Cold, 5, 7, 11, true); core.a = 120; Add(Glow, 5, V(at, -.6f), default, 1.2f, .8f, .10f, core).drag = 0; ref var r = ref Add(Shock, 3, V(at, -.6f), V(d * 3, 0), .25f, .85f, .18f, Snow); r.alpha = .8f;
            for (int i = 0; i < 9; i++) Glint(at, -.4f, d * R(6, 20) + Random.insideUnitCircle * 4, .04f, R(.10f, .3f)); for (int i = 0; i < 5; i++) Mist(at, i < 2 ? -.4f : .6f, d * R(3, 11) + Random.insideUnitCircle, .10f, R(.28f, .5f), R(.2f, .45f), .45f, (byte)(i < 2 ? 3 : 0));
        }
        /// <summary>One frame of the flight: a straight thread of rime that hangs in the air for a moment.</summary>
        public void SpearTail(Vector2 p, Vector2 v, float dt, Color32 core)
        {
            float go = v.magnitude * dt; var d = v.normalized; if (go < .001f) return; int k = Mathf.Max(1, Mathf.CeilToInt(go / .30f));
            for (int i = 0; i < k; i++)
            {
                var q = p - d * (.55f + go * i / k); ref var b = ref Add(Smoke, 0, V(q, .25f), V(d * 2, 0), .15f, R(.20f, .30f), R(.18f, .34f), Fog); b.alpha = .42f; b.soft = .8f; b.drag = 4; if (Random.value < .7f) Glint(q + Random.insideUnitCircle * .10f, -.3f, d * R(2, 9) + Random.insideUnitCircle * 1.4f, .032f, R(.15f, .42f), 5);
            }
            ref var s = ref Add(Spark, 4, V(p - d * 1.15f, -.05f), V(d * .02f, 0), .12f, .12f, Once, Snow); s.len = 120; s.drag = 0; s.heat = .15f; core.a = 105; Add(Glow, 5, V(p, -.35f), default, .85f, .85f, Once, core).drag = 0;
        }
        /// <summary>It goes through somebody: a white star of frost on both sides.</summary>
        public void SpearHit(Vector2 at, Vector2 d) { IceBurst(at, d * 9, .7f); ref var r = ref Add(Shock, 3, V(at, -.9f), default, .3f, 1.25f, .22f, Snow); r.alpha = .9f; for (int i = 0; i < 7; i++) Glint(at + d * .4f, -.6f, d * R(10, 22) + Random.insideUnitCircle * 5, .05f, R(.12f, .3f)); }

        // ---------- wall ----------

        /// <summary>A piece of the wall appears.</summary>
        public void IceGrows(Vector2 at, float r)
        {
            for (int i = 0; i < 3; i++) { var d = Random.insideUnitCircle; Mist(at + d * r, i == 0 ? -.75f : .6f, d * 3, .16f, R(.4f, .7f), R(.3f, .6f), .45f, (byte)(i == 0 ? 3 : 0)); } for (int i = 0; i < 4; i++) { var d = Dir(R(0, 6.283f)); Glint(at + d * r, -.7f, d * R(2, 6) + Vector2.up * 2, .04f, R(.2f, .5f), 8); }
            if (Random.value < .4f) Blaze(V(at, -1.6f), Cold, 3, 7, 5, true);
        }
        /// <summary>It is about to give way: bits fall off.</summary>
        public void IceCrumbles(Vector2 at) { Glint(at, -.8f, new Vector2(R(-1, 1), -1), .035f, .5f, 14); ref var b = ref Add(Grit, 4, V(at, -.8f), new Vector3(R(-1, 1), R(-1, 1), 0), .04f, .03f, 1, Snow); b.grav = 26; b.hit = Bounce; if (splinters.n < splinters.a.Length && Random.value < .5f) splinters.a[splinters.n++] = new Rock { p = V(at, -.85f), v = new Vector3(R(-1, 1), 0, -1), q = Random.rotationUniform, spin = Random.insideUnitSphere * 500, size = R(.25f, .5f), life = 1, c = White }; }

        // ---------- step ----------

        /// <summary>Her body bursts into cold, or gathers again out of it.</summary>
        public void FrostBody(Vector2 mid, Vector2 d, bool leaves)
        {
            Blaze(V(mid, -1.6f), Cold, leaves ? 8 : 11, 9, 4.5f, true); Color32 g = Rime; g.a = 170; Add(Glow, 5, V(mid, -.8f), default, 1.7f, 1.1f, .22f, g).drag = 0; ref var r = ref Add(Shock, 3, V(mid, -.8f), default, leaves ? .4f : 1.9f, leaves ? 1.9f : .5f, .24f, Snow); r.alpha = .9f;
            for (int i = 0; i < 26; i++)
            {
                var o = new Vector2(R(-.4f, .4f), R(-.9f, .9f)); if (leaves) Glint(mid + o, R(-.6f, .4f), d * R(4, 22) + o * 3, .05f, R(.2f, .5f), 2); else { var q = Dir(R(0, 6.283f)) * R(1.2f, 2.2f); Glint(mid + q, R(-.6f, .4f), -q * 6, .05f, .18f, 0); }
            }
            for (int i = 0; i < 9; i++) { var o = new Vector2(R(-.35f, .35f), R(-.8f, .8f)); Mist(mid + o, i < 3 ? -.6f : .7f, leaves ? d * R(2, 9) : o * 2.5f, .22f, R(.5f, .9f), R(.3f, .7f), .6f, (byte)(i < 3 ? 3 : 0)); }
        }
        /// <summary>The wave she leaves behind: frost streams from a to b.</summary>
        public void FrostWave(Vector2 a, Vector2 b)
        {
            var go = b - a; float len = go.magnitude; if (len < .3f) return; var d = go / len; var side = new Vector2(-d.y, d.x); int k = Mathf.CeilToInt(len / .22f);
            for (int i = 0; i <= k; i++)
            {
                var p = a + go * i / k; float u = i / (float)k; Mist(p + side * R(-.8f, .5f), .8f, d * R(3, 9) + side * R(-1, .4f), .22f, R(.4f, .75f), R(.35f, .8f), .38f, 0); if (i % 2 == 0) Mist(p + side * R(-.9f, .9f), -.7f, d * R(3, 8), .14f, R(.25f, .45f), R(.2f, .45f), .28f, 3);
                for (int q = 0; q < 3; q++) Glint(p + side * R(-1.1f, 1.1f), R(-.7f, .6f), d * R(3, 16) + side * R(-2, 2), .045f, R(.2f, .8f), 2); Flake(p + side * R(-1, 1), R(-.7f, .7f), d * R(0, 2) + Vector2.up * R(-.3f, .6f), R(.03f, .07f), R(.6f, 1.5f));
            }
            // two long threads of light, the path of her heart and an echo of it
            for (int i = 0; i < 2; i++) { ref var s = ref Add(Spark, 4, V((a + b) * .5f + side * (i * .35f - .1f), -.4f), V(d * .02f, 0), .22f - i * .10f, .04f, .30f + i * .12f, Snow); s.len = len * 50; s.drag = 0; s.heat = .3f; }
            Blaze(V((a + b) * .5f, -1.8f), Cold, 9, 8 + len, 3.5f, true);
        }

        // ---------- block ----------

        public void FreezeIn(Vector2 mid) { IceBurst(mid, default, .5f, .6f); ref var r = ref Add(Shock, 3, V(mid, -1), default, 2.0f, .7f, .20f, Snow); r.alpha = 1; for (int i = 0; i < 8; i++) { var d = Dir(i * .785f); Mist(mid + d * 1.1f, -.8f, -d * 4, .5f, .3f, .25f, .5f, 3); } Blaze(V(mid, -1.6f), Cold, 9, 8, 5, true); }
        /// <summary>The block falls apart into small crystals that hang in the air and sparkle.</summary>
        public void FreezeOut(Vector2 mid)
        {
            for (int i = 0; i < 4; i++) IceBurst(mid + new Vector2(R(-.4f, .4f), -.75f + i * .5f), default, 1, .35f); for (int i = 0; i < 34; i++) { var d = Dir(R(0, 6.283f)); Flake(mid + new Vector2(d.x * .5f, d.y * .9f), R(-.8f, .6f), d * R(1, 5) + Vector2.up, R(.03f, .08f), R(.5f, 1.5f)); Glint(mid + d * .5f, -.7f, d * R(4, 13), .05f, R(.2f, .7f), 6); } Freeze(.03f);
        }
        /// <summary>One frame of moving slowly: breath of cold round the legs, a flake now and then.</summary>
        public void Chill(Vector2 feet, float power, float dt)
        {
            if (Random.value < dt * 16 * power) Mist(feet + new Vector2(R(-.5f, .5f), R(.05f, .5f)), Random.value < .5f ? -.6f : .6f, new Vector2(R(-.5f, .5f), R(0, .6f)), .14f, R(.3f, .5f), R(.3f, .6f), .42f * power, (byte)(Random.value < .5f ? 3 : 0));
            if (Random.value < dt * 22 * power) Flake(feet + new Vector2(R(-.5f, .5f), R(.3f, 1.9f)), -.6f, new Vector2(R(-.4f, .4f), -.4f), R(.025f, .05f), R(.4f, .8f));
        }

        // ---------- rain ----------

        /// <summary>One frame of the marked place. half: half its width, left: 1 .. 0 until the first icicle, on: 1 while it lasts. enemy: the player at this screen should run.</summary>
        public void RainMark(Vector2 at, float half, float left, float on, bool enemy, float dt)
        {
            float tm = Time.time, beat = .75f + .25f * Mathf.Sin(tm * Mathf.Lerp(24, 9, left)); var c = enemy ? Foe : Rime; float show = Mathf.Clamp01((1 - left) * 7) * on;
            // the ground itself: a band of light that follows it, with a bright end on both sides
            for (int i = 0; i <= 14; i++) { float x = at.x + (i / 7f - 1) * half; if (!Floor(x, at.y + .8f, 2.6f, out float h)) continue; ref var g = ref Add(Glow, 5, new Vector3(x, h + .05f, -.85f), default, .70f, .70f, Once, c); g.wide = .55f; g.alpha = show * beat; }
            for (int s = -1; s <= 1; s += 2)
            {   // two thin curtains of light mark how far it reaches
                float x = at.x + s * half; if (!Floor(x, at.y + .8f, 2.6f, out float h)) h = at.y; ref var g = ref Add(Glow, 5, new Vector3(x, h + 1.5f, -.7f), default, .24f, .24f, Once, c); g.wide = 11; g.alpha = show * beat; ref var k = ref Add(Glow, 5, new Vector3(x, h + 1.2f, -.72f), default, .10f, .10f, Once, Snow); k.wide = 20; k.alpha = show * beat; if (Random.value < dt * 30) Glint(new Vector2(x, h + R(0, 2)), -.7f, new Vector2(0, R(1, 4)), .045f, R(.3f, .6f), 0);
            }
            // cold air sinks from above; flakes run ahead of the icicles
            for (float a = dt * 70 * on; a > 0; a--) { if (a < 1 && Random.value > a) break; float x = at.x + R(-1, 1) * half; Flake(new Vector2(x, at.y + R(1, 6)), R(-.7f, .7f), new Vector2(R(-.4f, .4f), -R(2, 6)), R(.03f, .06f), R(.3f, .8f)); if (Random.value < .30f) Mist(new Vector2(x, at.y + R(.1f, .5f)), Random.value < .4f ? -.7f : .8f, new Vector2(R(-1, 1), .4f), .2f, R(.4f, .7f), R(.4f, .8f), .30f, (byte)(Random.value < .4f ? 3 : 0)); }
        }
        /// <summary>One frame of a falling icicle.</summary>
        public void IcicleTail(Vector2 tip, float speed, float dt) { float go = speed * dt; ref var s = ref Add(Spark, 4, V(tip + Vector2.up * 1.7f, -.05f), new Vector3(0, -.02f, 0), .13f, .13f, Once, Snow); s.len = 130; s.drag = 0; s.heat = .1f; for (float a = go / .5f; a > 0; a--) { if (a < 1 && Random.value > a) break; Mist(tip + new Vector2(R(-.1f, .1f), 1 + R(0, go)), .5f, new Vector2(0, -3), .12f, R(.2f, .32f), R(.15f, .3f), .35f, 0); } }
        /// <summary>It strikes. through: it goes on below the platform.</summary>
        public void IcicleHit(Vector2 at, float thick, bool through, bool ground)
        {
            IceBurst(at, Vector2.up * (ground ? 6 : 3), 1.15f, .2f); ref var r = ref Add(Shock, 3, V(at, -.9f), default, .25f, 1.1f, .2f, Snow); r.alpha = .7f; if (through) IceBurst(at + Vector2.down * thick, Vector2.down * 9, .8f, .2f); Shake(.03f);
        }
    }
}

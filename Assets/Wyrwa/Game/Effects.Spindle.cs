using UnityEngine;

namespace Wyrwa
{
    /// <summary>Spindle's effects: steel and sparks, the drill's plume of earth, silk.</summary>
    public sealed partial class Effects
    {
        static readonly Color32 Cyan = new Color32(108, 232, 228, 255), Silk = new Color32(226, 232, 234, 255), Hot = new Color32(255, 116, 34, 255);

        void Threads(Vector2 at, int count, float speed, float size, float life) { for (int i = 0; i < count; i++) { var d = Dir(R(0, 6.283f)); ref var b = ref Add(Spark, 4, V(at + d * R(.1f, .5f), R(-.8f, .4f)), V(d * speed * R(.35f, 1) + Vector2.up * 1.5f, 0), size, size * .3f, life * R(.6f, 1.3f), Silk); b.drag = 5; b.grav = 7; b.len = .07f; b.hit = Bounce; } }

        // ---------- the fist ----------

        /// <summary>A rare fist glows while it waits.</summary>
        public void FistGlow(Vector3 at, Color c, float size) { Color32 k = c; k.a = 90; Add(Glow, 5, new Vector3(at.x, at.y, at.z - .15f), default, size, size, Once, k).drag = 0; }
        /// <summary>The way the fist has come since the last picture: a burning streak, wide where it is fast. Sparks fly off its end.</summary>
        public void FistTrail(Vector3 a, Vector3 b, Color c, float power, int blow)
        {
            float len = (b - a).magnitude; int n = Mathf.Clamp((int)(len / .11f) + 1, 1, 14); Color32 hot = Color.Lerp(c, Color.white, .55f), warm = c; hot.a = (byte)((blow == 2 ? 170 : 110) * power); warm.a = (byte)((blow == 2 ? 140 : 90) * power); float w = blow == 3 ? .62f : blow == 2 ? .52f : .42f; var d = len > .001f ? (b - a) / len : Vector3.right;
            for (int i = 0; i < n; i++) { var p = Vector3.Lerp(a, b, (i + 1f) / n); p.z += blow == 2 ? .10f : .45f; float life = blow == 2 ? .17f : .11f; Add(Glow, 4, p, default, w, w * .35f, life, warm).drag = 0; Add(Glow, 4, p + Vector3.back * .02f, default, w * .5f, w * .12f, life * .8f, hot).drag = 0; }
            if (Random.value < power) { ref var s = ref Add(Spark, 4, b, d * R(2, 7) + (Vector3)(Random.insideUnitCircle * 3), .045f, .02f, R(.12f, .3f), Amber); s.heat = 1; s.len = .05f; s.grav = 14; s.hit = Bounce; }
        }
        /// <summary>The third blow gathers strength: steam from the valves, a glow drawn together.</summary>
        public void FistCharge(Vector2 at, Vector2 d, Color c)
        {
            ref var r = ref Add(Shock, 3, V(at, -.7f), default, 1.5f, .3f, .15f, c); r.alpha = .5f; Color32 k = c; k.a = 150; Add(Glow, 5, V(at, -.8f), default, .5f, 1.3f, .17f, k).drag = 0;
            for (int i = 0; i < 4; i++) { ref var b = ref Add(Smoke, 0, V(at, .7f), V(-d * R(2, 6) + Random.insideUnitCircle * 2, 0), .10f, R(.35f, .55f), R(.2f, .4f), new Color32(214, 214, 210, 255)); b.drag = 5; b.alpha = .20f; b.soft = .9f; }
        }
        /// <summary>Steel on a body: short, hard, sparks in the direction of the blow. 2 is the turn of the arm.</summary>
        public void FistHit(Vector2 at, Vector2 d, int blow, Color c)
        {
            float k = blow == 2 ? 1.25f : 1; ref var core = ref Add(Core, 5, V(at, -1), default, .70f * k, .45f, .055f, White); core.drag = 0; core.alpha = .8f * Budget(); Color32 g = c; g.a = 170; Add(Glow, 5, V(at, -.95f), default, 1.8f * k, .9f, .16f, g).drag = 0; ref var ring = ref Add(Shock, 3, V(at, -.9f), V(d * 3, 0), .25f, 1.5f * k, .22f, new Color32(255, 214, 170, 255)); ring.alpha = .7f;
            Embers(at, (int)(13 * k), 9, d * 9, .35f, .05f, Amber); Blaze(V(at, -1.4f), new Color(1, .72f, .42f), 4 * k, 5, 12); for (int i = 0; i < 3; i++) { ref var b = ref Add(Smoke, 1, V(at, -.6f), V(d * R(2, 5) + Random.insideUnitCircle * 2, 0), .12f, R(.3f, .5f), R(.15f, .3f), new Color32(190, 178, 166, 255)); b.drag = 5; b.alpha = .35f; b.soft = .8f; }
        }
        /// <summary>Steel on ground (TerrainOp brings the earth itself), or on metal that does not give way.</summary>
        public void FistWall(Vector2 at, Vector2 d, bool metal) { Embers(at, metal ? 22 : 7, metal ? 9 : 5, -d * (metal ? 9 : 4), .4f, .05f, Amber); if (metal) Blaze(V(at, -1.3f), new Color(1, .74f, .46f), 5, 6, 13); ref var r = ref Add(Shock, 3, V(at, -.8f), default, .2f, metal ? 1.0f : 1.3f, .15f, new Color32(230, 214, 196, 255)); r.alpha = .45f; }
        /// <summary>The strong blow: no fireball but a hammer. A white core, two rings, a fan of earth and sparks thrown on in the direction of the fist.</summary>
        public void FistBoom(Vector2 at, Vector2 d, float r, Color c)
        {
            var m = t.MatAt(at.x + d.x * .5f, at.y + d.y * .5f); Blaze(V(at, -2.6f), c, 9, 3 + r * 2.2f, 7); ref var core = ref Add(Core, 5, V(at, -1.1f), default, r * .60f, r * .75f, .06f, White); core.drag = 0; core.alpha = Budget(); Color32 g = c; g.a = 190; Add(Glow, 5, V(at, -1), default, r * 2.2f, r * 1.4f, .30f, g).drag = 0;
            ref var one = ref Add(Shock, 3, V(at, -.95f), V(d * 4, 0), r * .35f, r * 2.4f, .30f, new Color32(255, 226, 190, 255)); one.alpha = .85f; ref var two = ref Add(Shock, 3, V(at + d * .3f, -.85f), V(d * 7, 0), r * .2f, r * 1.4f, .32f, g); two.alpha = .55f;
            Embers(at, 30, 13, d * 13, .55f, .065f, Amber); Shards(at, r * .4f, 9, m, d * 7, 8, .7f); for (int i = 0; i < 11; i++) { float a = R(-.9f, .9f); var q = new Vector2(d.x * Mathf.Cos(a) - d.y * Mathf.Sin(a), d.x * Mathf.Sin(a) + d.y * Mathf.Cos(a)); ref var b = ref Add(Smoke, (byte)(i % 2), V(at + q * .3f, i % 2 == 0 ? .8f : -.5f), V(q * R(4, 12), 0), .25f, R(.7f, 1.2f), R(.35f, .8f), Earth(Art.MatColor(m, at.y), 1.15f)); b.drag = 4.5f; b.alpha = FxTune.DustDense; b.soft = .8f; }
            stains.Cracks(at, r * .6f, r * 1.5f, 9);
        }

        // ---------- mine, drill, spider ----------

        /// <summary>A touched mine jumps up: earth, a red glow, a ring.</summary>
        public void MineUp(Vector2 at)
        {
            Shards(at, .35f, 5, t.MatAt(at.x, at.y - .3f), default, 7, .55f); Dust(at, .9f, Art.MatColor(t.MatAt(at.x, at.y - .3f), at.y), 5); Embers(at + Vector2.up * .25f, 9, 5, Vector2.up * 4, .4f, .05f, Hot); Blaze(V(at + Vector2.up * .4f, -1.4f), new Color(1, .38f, .12f), 6, 7, 3.2f);
            ref var ring = ref Add(Shock, 3, V(at + Vector2.up * .2f, -.7f), default, .3f, 1.7f, .26f, new Color32(255, 150, 80, 255)); ring.alpha = .45f;
        }
        /// <summary>One blink of a mine that is about to go off. Called every frame while it is bright.</summary>
        public void MineGlow(Vector2 at, float size) => Add(Glow, 5, V(at, -.75f), default, size, size, Once, new Color32(255, 78, 26, 150)).alpha = .8f;

        /// <summary>He folds up into the drill, or out of it.</summary>
        public void Morph(Vector2 at)
        {
            Blaze(V(at, -1.8f), new Color(1, .66f, .34f), 8, 9, 7); ref var c = ref Add(Core, 5, V(at, -1.0f), default, .9f, .6f, .05f, White); c.drag = 0; c.alpha = Budget(); Embers(at, 26, 11, Vector2.up * 2, .5f, .055f, Amber); Embers(at, 10, 8, default, .4f, .05f, Cyan, .3f);
            ref var ring = ref Add(Shock, 3, V(at, -.8f), default, .5f, 2.2f, .22f, new Color32(220, 212, 200, 255)); ring.alpha = .4f; for (int i = 0; i < 6; i++) { ref var b = ref Add(Smoke, (byte)(i % 2), V(at + Random.insideUnitCircle * .4f, i % 2 == 0 ? .9f : -.5f), V(Random.insideUnitCircle * 4, 0), .2f, R(.5f, .8f), R(.25f, .5f), new Color32(118, 108, 100, 255)); b.drag = 5; b.alpha = .45f; b.soft = .8f; }
        }
        /// <summary>The working drill, called about thirty times a second: earth thrown back out of the tunnel, sparks where it meets something hard, hot gas from the tail.</summary>
        public void Drilling(Vector2 at, float angle)
        {
            var d = Dir(angle); var nose = at + d * .95f; var tail = at - d * .75f; bool bites = Solid(nose.x, nose.y) || Solid(nose.x - d.y * .6f, nose.y + d.x * .6f) || Solid(nose.x + d.y * .6f, nose.y - d.x * .6f);
            { ref var f = ref Add(Smoke, 2, V(tail, -.1f), V(-d * R(3, 7), 0), .16f, R(.22f, .32f), R(.10f, .18f), Oil); f.heat = 1.05f; f.drag = 5; f.soft = .1f; } Add(Glow, 5, V(tail, -.4f), default, .9f, .6f, .05f, new Color32(255, 128, 40, 130));
            if (!bites) { ref var b = ref Add(Smoke, 0, V(tail, .7f), V(-d * 2 + Random.insideUnitCircle, 0), .15f, R(.35f, .55f), R(.4f, .7f), new Color32(112, 104, 100, 255)); b.alpha = .4f; b.soft = .8f; return; }
            var m = t.MatAt(nose.x, nose.y); Color32 earth = Earth(Art.MatColor(m, nose.y), 1.2f); bool hard = m == Mat.Metal || m == Mat.Rock;
            for (int i = 0; i < 5; i++) { float q = R(-1.0f, 1.0f); var side = new Vector2(-d.y, d.x) * q; ref var g = ref Add(Grit, (byte)(i % 3 == 0 ? 1 : 3), V(at + d * R(.1f, .8f) + side * .8f, R(-.7f, .9f)), V(-d * R(5, 13) + side * R(4, 9), 0), R(.03f, .075f), .03f, R(.4f, .9f), earth); g.grav = 30; g.drag = .8f; g.hit = Bounce; }
            if (Random.value < .6f) { ref var b = ref Add(Smoke, (byte)(Random.value < .35f ? 1 : 0), V(at - d * .3f + Random.insideUnitCircle * .5f, R(.4f, 1.4f)), V(-d * R(3, 6) + Random.insideUnitCircle, 0), .22f, R(.55f, .85f), R(.35f, .7f), earth); b.drag = 4; b.alpha = FxTune.DustDense; b.soft = .8f; }
            for (int i = 0; i < (hard ? 5 : 1); i++) { ref var b = ref Add(Spark, 4, V(nose + Random.insideUnitCircle * .3f, -.6f), V(-d * R(4, 14) + Random.insideUnitCircle * 9, 0), .05f, .02f, R(.15f, .4f), Amber); b.heat = 1; b.len = .05f; b.grav = 20; b.hit = Bounce; } if (hard && Random.value < .3f) Blaze(V(nose, -1.2f), new Color(1, .72f, .42f), 3, 5, 14);
        }
        /// <summary>On top of a bomb's explosion: the shell of the drill flies apart.</summary>
        public void DrillBurst(Vector2 at, float r) { Embers(at, 34, 26, default, .8f, .07f, Amber); Embers(at, 12, 18, default, .6f, .06f, Cyan, .4f); Shards(at, r * .4f, 12, Mat.Metal, default, 12, .8f); ref var ring = ref Add(Shock, 3, V(at, -1.0f), default, r * .5f, r * 3.1f, .32f, new Color32(255, 190, 130, 255)); ring.alpha = .55f; }

        public void SpiderSpark(Vector2 at, int count) { Embers(at, count, 4, Vector2.up * 2, .35f, .045f, Cyan, .3f); Add(Glow, 5, V(at, -.6f), default, .9f, .5f, .25f, new Color32(108, 232, 228, 110)); }
        public void SpiderBreak(Vector2 at) { Embers(at, 20, 11, Vector2.up * 3, .6f, .055f, Amber); SpiderSpark(at, 8); Shards(at, .25f, 7, Mat.Metal, default, 8, .45f); Dust(at, .9f, new Color(.4f, .4f, .42f), 5); Blaze(V(at, -1.3f), new Color(1, .7f, .4f), 5, 6, 9); }
        /// <summary>Web shoots out and closes round somebody.</summary>
        public void WebBurst(Vector2 at) { Threads(at, 20, 13, .045f, .30f); ref var ring = ref Add(Shock, 3, V(at, -.8f), default, 1.5f, .5f, .18f, Silk); ring.alpha = .35f; for (int i = 0; i < 4; i++) { ref var b = ref Add(Smoke, 1, V(at + Random.insideUnitCircle * .5f, -.6f), V(Random.insideUnitCircle * 2, 0), .3f, .55f, R(.18f, .3f), Silk); b.alpha = .30f; b.soft = .9f; } }
        public void WebTear(Vector2 at) { Threads(at, 26, 9, .05f, .7f); for (int i = 0; i < 9; i++) { ref var g = ref Add(Grit, 3, V(at + Random.insideUnitCircle * .5f, R(-.6f, .3f)), V(Random.insideUnitCircle * 6 + Vector2.up * 2, 0), R(.03f, .06f), .03f, R(.5f, 1), Silk); g.grav = 9; g.drag = 3; g.hit = Bounce; } }
    }
}

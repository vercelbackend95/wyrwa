using UnityEngine;

namespace Wyrwa
{
    /// <summary>Spindle's effects: steel and sparks, the drill's plume of earth, silk.</summary>
    public sealed partial class Effects
    {
        static readonly Color32 Cyan = new Color32(108, 232, 228, 255), Silk = new Color32(226, 232, 234, 255), Hot = new Color32(255, 116, 34, 255);

        void Threads(Vector2 at, int count, float speed, float size, float life) { for (int i = 0; i < count; i++) { var d = Dir(R(0, 6.283f)); ref var b = ref Add(Spark, 4, V(at + d * R(.1f, .5f), R(-.8f, .4f)), V(d * speed * R(.35f, 1) + Vector2.up * 1.5f, 0), size, size * .3f, life * R(.6f, 1.3f), Silk); b.drag = 5; b.grav = 7; b.len = .07f; b.hit = Bounce; } }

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

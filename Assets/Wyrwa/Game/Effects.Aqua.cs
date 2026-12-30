using UnityEngine;

namespace Wyrwa
{
    /// <summary>Drops, foam and mist of Aqua's skills. The bodies of the waves are drawn by Water.shader; this is everything that flies off them.</summary>
    public sealed partial class Effects
    {
        static readonly Color32 Brine = new Color32(132, 214, 236, 255), Foam = new Color32(236, 250, 255, 255), Haze = new Color32(196, 226, 238, 255), Sea = new Color32(120, 236, 226, 255); static readonly Color SeaLight = new Color(.50f, .95f, .92f); float waveAcc, surfAcc, domeAcc, dripAcc;

        /// <summary>One flying drop: falls, and is gone where it lands.</summary>
        ref Bit Droplet(Vector2 at, float z, Vector2 v, float size, float life) { z = Mathf.Max(z, -.74f); ref var b = ref Add(Liquid, (byte)(z < 0 ? 3 : 1), V(at, z), V(v, 0), size, size * .7f, life, Random.value < .5f ? Foam : Brine); b.drag = .7f; b.grav = 28; b.hit = Die; b.len = .045f; return ref b; }
        /// <summary>A rope of water: drops on one path, stretched until they touch, torn apart by gravity.</summary>
        void Rope(Vector2 at, float z, Vector2 v, float w) { const int Beads = 7; float v0 = v.magnitude; for (int i = 0; i < Beads; i++) { float u = (i + 1f) / Beads; ref var b = ref Add(Liquid, 3, V(at, z), V(v * u, 0), w * (1.15f - u * .7f), w * (.7f - u * .4f), 1.4f, i % 3 == 0 ? Foam : Brine); b.drag = .6f; b.grav = 28; b.hit = Die; b.link = v0 / Beads * .78f; } }
        void Mist(Vector2 at, float z, Vector2 v, float size, float grow, float life, float alpha) { ref var b = ref Add(Smoke, (byte)(z < 0 ? 3 : 0), V(at, z), V(v, 0), size * 1.5f, size * 1.5f * grow, life, Haze); b.alpha = alpha * .38f; b.drag = 3; b.soft = 1; }
        /// <summary>A torn sheet of water, from the simulated spray.</summary>
        void Splat(Vector2 at, float z, Vector2 dir, float size, float life) { if (!sheets) return; ref var b = ref Sheet(Spray, (byte)(z < 0 ? 3 : 1), V(at, z), V(dir * 2, 0), size, 1.25f, Mathf.Atan2(dir.y, dir.x), life, Random.value < .5f ? Foam : Brine); b.grav = 5; b.drag = 1; b.alpha = .9f; }
        /// <summary>Water thrown up and to the sides. power 1: a man falls into a pool.</summary>
        void Gush(Vector2 at, Vector2 dir, float power)
        {
            int c = (int)(7 * power); for (int i = 0; i < c; i++) { var d = (dir + Random.insideUnitCircle * .75f).normalized; Rope(at + Random.insideUnitCircle * .3f, R(-.75f, .5f), d * R(8, 15) * Mathf.Sqrt(power), R(.045f, .10f)); }
            c = (int)(26 * power); for (int i = 0; i < c; i++) { var d = dir + Random.insideUnitCircle * .95f; Droplet(at + Random.insideUnitCircle * .4f, R(-.8f, .9f), d * R(3, 15) * Mathf.Sqrt(power), Mathf.Lerp(.025f, .11f, Random.value * Random.value), R(.7f, 1.6f)); }
            for (int i = 0; i < 2 + power; i++) { var d = (dir + Random.insideUnitCircle * .5f).normalized; Splat(at + d * .7f * power, i % 2 == 0 ? -.72f : .8f, d, R(.9f, 1.4f) * Mathf.Sqrt(power), R(.38f, .55f)); }
            for (int i = 0; i < 5 * power; i++) Mist(at + Random.insideUnitCircle * .5f, i % 3 == 0 ? -.8f : R(.6f, 1.8f), dir * R(1, 5) + Random.insideUnitCircle * 2.5f, .3f, R(2, 3.4f), R(.4f, .9f), .38f);
        }

        // ---------- the big wave ----------

        public void WaveBorn(Vector2 at, float dir)
        {
            Gush(at + new Vector2(dir * 1.7f, .1f), new Vector2(dir * .7f, .9f), 1.4f); ref var r = ref Add(Shock, 3, V(at + new Vector2(dir * .6f, .5f), -.9f), default, .6f, 3.4f, .26f, Haze); r.alpha = .55f; Blaze(V(at + new Vector2(dir, 1), -1.8f), SeaLight, 6, 9, 4, true); punch = Mathf.Max(punch, .35f);
        }
        /// <summary>One frame of the rolling wave. h: its height now.</summary>
        public void WaveRuns(Vector2 at, float dir, float h, float dt)
        {
            float lipX = at.x + dir * .86f * h, topX = at.x + dir * .36f * h; waveAcc += dt * 150;
            for (; waveAcc >= 1; waveAcc--)
            {
                float q = Random.value;
                if (q < .30f) { var p = new Vector2(topX + dir * R(-.35f, .25f) * h, at.y + h * R(.94f, 1.08f)); Droplet(p, R(-.6f, 1.6f), new Vector2(dir * R(2, 13), R(2, 9)), Mathf.Lerp(.022f, .085f, Random.value * Random.value), R(.4f, .9f)); }                          // the wind tears drops off the crest
                else if (q < .52f) { var p = new Vector2(lipX, at.y + h * R(.30f, .62f)); Droplet(p, R(-.75f, 1.2f), new Vector2(dir * R(12, 20), R(-6, 3)), Mathf.Lerp(.03f, .10f, Random.value * Random.value), R(.3f, .7f)); }                                      // the lip rains down in front
                else if (q < .80f) { var p = new Vector2(at.x + dir * R(.7f, 1.5f) * h, at.y + R(.05f, .35f)); Droplet(p, R(-.85f, .9f), new Vector2(dir * R(14, 24), R(3, 11)), Mathf.Lerp(.03f, .11f, Random.value * Random.value), R(.3f, .7f)); }          // and boils up where it lands
                else if (q < .87f) Mist(new Vector2(topX - dir * R(0, .6f) * h, at.y + h * R(.9f, 1.1f)), R(.5f, 2), new Vector2(dir * R(4, 10), R(1, 3)), .25f, R(2.4f, 4), R(.35f, .8f), .30f);
                else if (q < .94f) Mist(new Vector2(at.x + dir * R(1.0f, 1.6f) * h, at.y + .3f), Random.value < .4f ? -.8f : R(.4f, 1.6f), new Vector2(dir * R(10, 17), R(1, 4)), .28f, R(2, 3.2f), R(.25f, .55f), .42f);
                else if (q < .97f) Splat(new Vector2(at.x + dir * R(1.0f, 1.4f) * h, at.y + .45f), Random.value < .5f ? -.74f : .7f, new Vector2(dir, R(.4f, 1.1f)).normalized, R(.55f, .95f), R(.25f, .4f));
                else Mist(new Vector2(at.x - dir * R(.8f, 2.2f) * h, at.y + .15f), R(.2f, 1.4f), new Vector2(dir * R(1, 4), R(.2f, 1)), .2f, 3, R(.6f, 1.1f), .25f);                                                               // a wet haze stays behind
            }
            ref var g = ref Add(Glow, 0, V(at + new Vector2(dir * .3f * h, h * .6f), 1.5f), default, h * 1.15f, h, Once, Sea); g.alpha = .16f;
        }
        public void WaveBreaks(Vector2 at, float dir, float h, bool wall)
        {
            if (wall) { Gush(at + new Vector2(dir * .5f, h * .35f), new Vector2(-dir * .35f, 1.1f), 2.0f); Gush(at + new Vector2(dir * .4f, h * .8f), new Vector2(-dir * .2f, 1), 1); Shake(.05f); }
            else for (int i = -2; i <= 2; i++) Gush(at + new Vector2(dir * (.5f + i * .7f), h * .25f), new Vector2(dir * .9f, .7f), .45f);
        }
        /// <summary>Somebody is caught by the water.</summary>
        public void Drench(Vector2 at, float dir) { Gush(at, new Vector2(dir * .8f, .8f), 1.1f); ref var r = ref Add(Shock, 3, V(at, -.95f), default, .4f, 2.1f, .20f, Haze); r.alpha = .6f; }

        // ---------- the ride ----------

        public void RideStarts(Vector2 at, float dir) { Gush(at + Vector2.down * .1f, new Vector2(-dir * .5f, 1), 1.2f); Blaze(V(at, -1.6f), SeaLight, 4, 7, 4, true); }
        /// <summary>One frame of surfing: a rooster tail behind the board, spray along its edge, a cut of foam in front.</summary>
        public void SurfRuns(Vector2 feet, Vector2 board, Vector2 v, float dir, float dt)
        {
            surfAcc += dt * 165; var tail = board + new Vector2(-dir * .75f, .02f);
            for (; surfAcc >= 1; surfAcc--)
            {
                float q = Random.value;
                if (q < .42f) Droplet(tail + new Vector2(-dir * R(0, .4f), R(-.1f, .15f)), R(-.8f, .6f), new Vector2(v.x * .35f - dir * R(0, 5), R(4, 13)), Mathf.Lerp(.025f, .10f, Random.value * Random.value), R(.4f, .9f));                                // thrown up behind him
                else if (q < .62f) Droplet(board + new Vector2(dir * R(-.6f, .8f), -.05f), -.8f, new Vector2(v.x * R(.55f, .95f), R(1, 6)), R(.02f, .06f), R(.25f, .5f));
                else if (q < .82f) Droplet(board + new Vector2(dir * R(.7f, 1.0f), -.15f), R(-.8f, .3f), new Vector2(v.x + dir * R(1, 6), R(1, 7)), Mathf.Lerp(.02f, .07f, Random.value), R(.2f, .45f));                                                        // cut open by the nose
                else if (q < .91f) Mist(tail + new Vector2(-dir * R(0, .8f), R(-.2f, .4f)), Random.value < .35f ? -.8f : R(.5f, 1.5f), new Vector2(v.x * .3f, R(1, 4)), .22f, R(2.2f, 3.8f), R(.35f, .7f), .38f);
                else if (q < .97f) Splat(tail + new Vector2(-dir * .35f, .30f), Random.value < .5f ? -.76f : .7f, new Vector2(-dir * R(.3f, .8f), 1).normalized, R(.5f, .95f), R(.24f, .38f));
                else { ref var b = ref Add(Spark, 1, V(feet + new Vector2(-dir * R(1, 2.4f), R(-.6f, 1.6f)), 1), V(new Vector2(v.x * .8f, 0), 0), .035f, .02f, .16f, Foam); b.len = .13f; b.drag = 0; b.alpha = .5f; }                         // the wind of his speed
            }
        }
        public void RideEnds(Vector2 at, float dir) => Gush(at + Vector2.down * .5f, new Vector2(dir * .8f, .8f), 1.1f);

        // ---------- the block ----------

        public void ShieldRises(Vector2 at) { for (int i = 0; i < 16; i++) { float a = i * .3927f; var d = Dir(a); Droplet(at + d * .5f, R(-.8f, .6f), new Vector2(-d.y, d.x) * 6 + d * R(4, 8), R(.03f, .08f), R(.3f, .6f)); } ref var r = ref Add(Shock, 3, V(at, -.98f), default, .5f, 1.9f, .22f, Haze); r.alpha = .6f; Blaze(V(at, -1.7f), SeaLight, 4, 6, 4, true); }
        /// <summary>One frame of the wall of water: drops circle on its rim.</summary>
        public void ShieldRuns(Vector2 at, float r, float dt) { for (domeAcc += dt * 34; domeAcc >= 1; domeAcc--) { var d = Dir(R(0, 6.283f)); ref var b = ref Droplet(at + d * r * R(.88f, 1), R(-1, -.8f), new Vector2(-d.y, d.x) * R(4, 7), R(.02f, .05f), R(.2f, .4f)); b.grav = 8; } }
        /// <summary>A blow stopped by the board. from: where it came from.</summary>
        public void ShieldHit(Vector2 at, Vector2 from, bool bite)
        {
            if (bite) { Mist(at, -.9f, from * 2 + Vector2.up * 3, .16f, 3, .5f, .5f); for (int i = 0; i < 3; i++) Droplet(at + Random.insideUnitCircle * .3f, -.9f, from * R(2, 7) + Random.insideUnitCircle * 4, R(.02f, .05f), .4f); return; }          // flames turn to steam
            Gush(at, from, .9f); ref var r = ref Add(Shock, 3, V(at, -1.0f), default, .3f, 1.9f, .20f, Foam); r.alpha = .8f; ref var c = ref Add(Glow, 5, V(at, -1), default, 1.3f, .8f, .14f, Sea); c.drag = 0; Blaze(V(at, -1.8f), SeaLight, 6, 7, 6, true);
        }
        /// <summary>His hair never dries.</summary>
        public void Drip(Vector3 at, Vector2 v, float dt) { dripAcc += dt * (2.2f + Mathf.Min(8, v.magnitude * .5f)); if (dripAcc < 1) return; dripAcc = 0; ref var b = ref Droplet((Vector2)at + Random.insideUnitCircle * .06f, at.z - .1f, v * .4f, R(.022f, .045f), .7f); b.grav = 16; }
    }
}

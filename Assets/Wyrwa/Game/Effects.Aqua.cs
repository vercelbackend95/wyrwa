using UnityEngine;

namespace Wyrwa
{
    /// <summary>Drops, foam and mist of Aqua's skills. The bodies of the waves are drawn by Water.shader; this is everything that flies off them.</summary>
    public sealed partial class Effects
    {
        static readonly Color32 Brine = new Color32(132, 214, 236, 255), Foam = new Color32(236, 250, 255, 255), Haze = new Color32(196, 226, 238, 255), Sea = new Color32(120, 236, 226, 255); static readonly Color SeaLight = new Color(.50f, .95f, .92f); float waveAcc, surfAcc, domeAcc, dripAcc; readonly float[] jetAcc = new float[Tune.MaxPlayers], jetSpill = new float[Tune.MaxPlayers];

        /// <summary>The free water of the match. Everything that is more than a drop goes there and obeys the ground.</summary>
        public WaterField water;
        /// <summary>One flying drop: falls, and is gone where it lands.</summary>
        ref Bit Droplet(Vector2 at, float z, Vector2 v, float size, float life) { z = Mathf.Max(z, -.74f); ref var b = ref Add(Liquid, (byte)(z < 0 ? 3 : 1), V(at, z), V(v, 0), size, size * .6f, life, Random.value < .6f ? Foam : Brine); b.drag = .9f; b.grav = 28; b.hit = Die; b.len = .024f; return ref b; }
        void Mist(Vector2 at, float z, Vector2 v, float size, float grow, float life, float alpha) { ref var b = ref Add(Smoke, (byte)(z < 0 ? 3 : 0), V(at, z), V(v, 0), size * 1.5f, size * 1.5f * grow, life, Haze); b.alpha = alpha * .25f; b.drag = 3; b.soft = 1; }
        /// <summary>Water thrown up and to the sides: a heavy part that runs over the ground afterwards, drops, and a breath of mist. power 1: a man falls into a pool.</summary>
        void Gush(Vector2 at, Vector2 dir, float power)
        {
            if (water) water.Throw(at, dir, 11 * Mathf.Sqrt(power), .75f, (int)(26 * power), .85f, 2.6f, .3f);
            int c = (int)(18 * power); for (int i = 0; i < c; i++) { var d = dir + Random.insideUnitCircle * .95f; Droplet(at + Random.insideUnitCircle * .4f, R(-.74f, .9f), d * R(3, 14) * Mathf.Sqrt(power), Mathf.Lerp(.022f, .085f, Random.value * Random.value), R(.7f, 1.4f)); }
            for (int i = 0; i < 2 * power; i++) Mist(at + Random.insideUnitCircle * .5f, i % 3 == 0 ? -.8f : R(.6f, 1.8f), dir * R(1, 5) + Random.insideUnitCircle * 2.5f, .3f, R(2, 3.4f), R(.4f, .9f), .30f);
        }

        // ---------- the jet ----------

        /// <summary>The first burst as the water breaks out of his hands.</summary>
        public void JetStarts(Vector3 at, Vector2 dir)
        {
            for (int i = 0; i < 12; i++) { var d = (dir + Random.insideUnitCircle * .55f).normalized; Droplet((Vector2)at + d * .1f, at.z + R(-.25f, .15f), d * R(6, 20), Mathf.Lerp(.02f, .06f, Random.value), R(.2f, .45f)); } Mist(at, -.75f, dir * 4, .16f, 3, .35f, .5f);
        }
        /// <summary>One frame of the jet, from his hands to its end. struck: 0 it ends in the air, 1 solid ground, 2 somebody. The body of the water is a WaterSheet; this is what flies off it.</summary>
        public void JetRuns(int who, Vector3 from, Vector3 to, Vector2 dir, int struck, float dt)
        {
            Vector2 a = from, b = to, side = new Vector2(-dir.y, dir.x); float len = Vector2.Distance(a, b), z = to.z;
            ref float acc = ref jetAcc[who]; for (acc += dt * (struck == 0 ? 95 : 150); acc >= 1; acc--)
            {
                float q = Random.value;
                if (q < .16f) { float u = Random.value; Droplet(Vector2.Lerp(a, b, u) + side * R(-.10f, .10f), R(-.6f, .2f), dir * R(14, 24) + side * R(-3.2f, 3.2f) * (.4f + u), R(.014f, .04f), R(.15f, .4f)); }           // torn off on the way
                else if (struck == 0)
                {   // the pressure is gone: it falls apart into heavy drops
                    if (q < .80f) Droplet(b + dir * R(-.8f, .2f) + side * R(-.16f, .16f), R(-.6f, .4f), dir * R(9, 19) + side * R(-3, 3), Mathf.Lerp(.025f, .085f, Random.value * Random.value), R(.35f, .8f)); else Mist(b + dir * R(-1, 0), R(-.8f, .6f), dir * R(5, 10), .16f, R(2.4f, 3.6f), R(.25f, .5f), .26f);
                }
                else
                {   // it bursts: a flat crown of water thrown back and to the sides
                    float k = Random.value < .5f ? -1 : 1; var back = side * (k * R(.55f, 1)) - dir * R(.10f, .85f);
                    if (q < .66f) Droplet(b - dir * .12f + side * R(-.12f, .12f), R(-.74f, .3f), back * R(5, 15), Mathf.Lerp(.018f, .075f, Random.value * Random.value), R(.25f, .65f)); else if (q < .90f) Mist(b - dir * .2f, Random.value < .6f ? -.78f : .5f, back * R(2, 5), .20f, R(2, 3.2f), R(.22f, .5f), .42f);
                    else { ref var r = ref Add(Shock, 3, V(b - dir * .1f, -.92f), default, .12f, R(.5f, .8f), .13f, Foam); r.alpha = .55f; }
                }
            }
            // what has lost its pressure goes on as ordinary water: it splashes back, runs down the slope and collects in the hole it has dug
            if (water) for (jetSpill[who] += dt * (struck == 0 ? 60 : struck == 1 ? 105 : 80); jetSpill[who] >= 1; jetSpill[who]--)
            {
                if (struck == 0) water.sim.Add(b.x + R(-.1f, .1f), b.y + R(-.1f, .1f), dir.x * R(9, 16) + R(-1.5f, 1.5f), dir.y * R(9, 16) + R(-1.5f, 1.5f), .8f, R(1, 2.2f));
                else { float k = Random.value < .5f ? -1 : 1; var d = side * (k * R(.35f, 1)) - dir * R(.15f, .75f); water.sim.Add(b.x - dir.x * .25f + R(-.08f, .08f), b.y - dir.y * .25f + R(-.08f, .08f), d.x * R(4, 11), d.y * R(4, 11), .9f, R(1.4f, 3.4f)); }
            }
            if (struck > 0) { ref var g = ref Add(Glow, 3, V(b - dir * .15f, Mathf.Min(z, 0) - .85f), default, .55f, .5f, Once, Foam); g.alpha = .34f; } ref var h = ref Add(Glow, 0, V(Vector2.Lerp(a, b, .4f), 1.2f), default, len * .5f, len * .5f, Once, Sea); h.alpha = .07f;
        }
        /// <summary>The hard water hits somebody: a slap of drops, no blood.</summary>
        public void JetBites(Vector2 at, Vector2 dir) { if (water) water.Throw(at - dir * .3f, -dir * .5f + Vector2.up * .4f, 7, .9f, 2, .9f, 1.4f, .15f); for (int i = 0; i < 5; i++) { var d = (Random.insideUnitCircle - dir * .4f).normalized; Droplet(at - dir * .25f + Random.insideUnitCircle * .3f, R(-.8f, -.3f), d * R(4, 11), R(.02f, .06f), R(.25f, .5f)); } }

        // ---------- the big wave ----------

        public void WaveBorn(Vector2 at, float dir)
        {
            Gush(at + new Vector2(dir * 1.7f, .1f), new Vector2(dir * .5f, .9f), .7f); ref var r = ref Add(Shock, 3, V(at + new Vector2(dir * .6f, .5f), -.9f), default, .6f, 3.4f, .26f, Haze); r.alpha = .55f; Blaze(V(at + new Vector2(dir, 1), -1.8f), SeaLight, 6, 9, 4, true); punch = Mathf.Max(punch, .35f);
        }
        /// <summary>One frame of the rolling wave: what the wind and the fall tear off it. h: its height now, curl: how far the lip is over.</summary>
        public void WaveRuns(Vector2 at, float dir, float h, float curl, float dt)
        {
            float lipX = at.x + dir * .84f * h, topX = at.x + dir * .36f * h; waveAcc += dt * 110;
            for (; waveAcc >= 1; waveAcc--)
            {
                float q = Random.value;
                if (q < .40f) { var p = new Vector2(topX + dir * R(-.45f, .25f) * h, at.y + h * R(1.0f, 1.10f)); Droplet(p, R(-.6f, 1.6f), new Vector2(dir * R(3, 13), R(2, 8)), Mathf.Lerp(.018f, .065f, Random.value * Random.value), R(.4f, .9f)); }                          // the wind tears drops off the crest
                else if (q < .60f) { if (curl > .6f) Droplet(new Vector2(lipX, at.y + h * R(.25f, .55f)), R(-.70f, 1.2f), new Vector2(dir * R(13, 20), R(-6, 2)), Mathf.Lerp(.02f, .075f, Random.value * Random.value), R(.3f, .6f)); }                    // the lip rains down in front
                else if (q < .80f) { var p = new Vector2(at.x + dir * R(.8f, 1.5f) * h, at.y + R(.05f, .35f)); Droplet(p, R(-.74f, .9f), new Vector2(dir * R(14, 24), R(3, 10)), Mathf.Lerp(.02f, .085f, Random.value * Random.value), R(.3f, .7f)); }          // and boils up where it lands
                else if (q < .88f) Mist(new Vector2(topX - dir * R(0, .6f) * h, at.y + h * R(.9f, 1.1f)), R(.5f, 2), new Vector2(dir * R(6, 12), R(1, 3)), .25f, R(2.4f, 4), R(.35f, .7f), .22f);
                else if (q < .95f) Mist(new Vector2(at.x + dir * R(1.0f, 1.6f) * h, at.y + .3f), R(.4f, 1.6f), new Vector2(dir * R(10, 17), R(1, 4)), .28f, R(2, 3.2f), R(.25f, .55f), .38f);
                else if (water && curl > .5f) water.sim.Add(at.x + dir * R(1.15f, 1.45f) * h, at.y + .25f, dir * R(17, 24), R(4, 11), 1, R(1.2f, 2.4f));                                                               // thrown ahead of it
            }
            ref var g = ref Add(Glow, 0, V(at + new Vector2(dir * .3f * h, h * .6f), 1.5f), default, h * 1.15f, h, Once, Sea); g.alpha = .16f;
        }
        public void WaveBreaks(Vector2 at, float dir, float h, bool wall)
        {
            if (wall) { Gush(at + new Vector2(dir * .5f, h * .35f), new Vector2(-dir * .35f, 1.1f), 2.0f); Gush(at + new Vector2(dir * .4f, h * .8f), new Vector2(-dir * .2f, 1), 1); Shake(.05f); }
            else for (int i = -1; i <= 1; i++) Gush(at + new Vector2(dir * (1.1f + i * .7f) , h * .22f), new Vector2(dir * .9f, .8f), .35f);
        }
        /// <summary>Somebody is caught by the water.</summary>
        public void Drench(Vector2 at, float dir) { Gush(at, new Vector2(dir * .8f, .8f), 1.1f); ref var r = ref Add(Shock, 3, V(at, -.95f), default, .4f, 2.1f, .20f, Haze); r.alpha = .6f; }

        // ---------- the ride ----------

        public void RideStarts(Vector2 at, float dir) { Gush(at + Vector2.down * .1f, new Vector2(-dir * .5f, 1), 1.2f); Blaze(V(at, -1.6f), SeaLight, 4, 7, 4, true); }
        /// <summary>One frame of surfing: a rooster tail behind the board, spray along its edge, a cut of foam in front.</summary>
        public void SurfRuns(Vector2 feet, Vector2 board, Vector2 v, float dir, float dt)
        {
            surfAcc += dt * 120; var tail = board + new Vector2(-dir * .75f, .02f);
            for (; surfAcc >= 1; surfAcc--)
            {
                float q = Random.value;
                if (q < .42f) Droplet(tail + new Vector2(-dir * R(0, .4f), R(-.1f, .15f)), R(-.8f, .6f), new Vector2(v.x * .35f - dir * R(0, 5), R(4, 13)), Mathf.Lerp(.025f, .10f, Random.value * Random.value), R(.4f, .9f));                                // thrown up behind him
                else if (q < .62f) Droplet(board + new Vector2(dir * R(-.6f, .8f), -.05f), -.8f, new Vector2(v.x * R(.55f, .95f), R(1, 6)), R(.02f, .06f), R(.25f, .5f));
                else if (q < .82f) Droplet(board + new Vector2(dir * R(.7f, 1.0f), -.15f), R(-.8f, .3f), new Vector2(v.x + dir * R(1, 6), R(1, 7)), Mathf.Lerp(.02f, .07f, Random.value), R(.2f, .45f));                                                        // cut open by the nose
                else if (q < .91f) Mist(tail + new Vector2(-dir * R(0, .8f), R(-.2f, .4f)), R(.5f, 1.5f), new Vector2(v.x * .3f, R(1, 4)), .22f, R(2.2f, 3.8f), R(.35f, .7f), .38f);
                else if (q < .97f) { if (water) water.Throw(tail, new Vector2(dir * .25f, 1), 10, .35f, 3, .95f, 1.8f, .12f); }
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

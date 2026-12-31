using UnityEngine;

namespace Wyrwa
{
    /// <summary>Grok's shotgun, his stench, his hook striking and his teeth. The stench is a sick yellow-green: neither a team, nor Doom, nor fire.</summary>
    public sealed partial class Effects
    {
        static readonly Color32 Stench = new Color32(140, 154, 40, 255), Mire = new Color32(92, 104, 36, 255), Bile = new Color32(196, 214, 84, 255);
#if UNITY_WEBGL || UNITY_ANDROID || UNITY_IOS
        const float FumeRate = 26;
#else
        const float FumeRate = 62;
#endif
        readonly float[] fumeAcc = new float[Tune.MaxPlayers];

        /// <summary>The shotgun goes off: a wide tongue of fire, a fan of sparks as broad as the scrap flies, and filthy smoke.</summary>
        public void Scatter(Vector3 at, Vector2 dir, int weapon)
        {
            float big = 1 + .14f * weapon, aim = Mathf.Atan2(dir.y, dir.x); Vector2 p = at; var root = at - (Vector3)dir * .06f; Blaze(at + Out * 1.2f, new Color(1, .60f, .28f), 10 * big, 11, 12); ref var c = ref Add(Core, 5, root + (Vector3)dir * .16f + Out * .5f, default, .50f * big, .34f, .05f, White); c.drag = 0; Add(Glow, 5, at + (Vector3)dir * .30f + Out * .4f, default, 1.5f * big, 1.0f, .12f, new Color32(255, 146, 56, 200));
            // Seven licks stay at the mouths of the barrels, which jump back with the kick; the rest is thrown forward
            for (int i = 0; i < 7; i++) { ref var b = ref Add(Smoke, 2, root + (Vector3)dir * (.05f * i), V(Dir(aim + R(-.5f, .5f)) * R(.2f, 2.2f), 0), .14f * big, R(.20f, .32f) * big, R(.12f, .24f), Oil); b.heat = 1.15f; b.drag = 5; b.soft = .1f; b.hit = Lick; }
            for (int i = 0; i < 14; i++) { float a = R(-1, 1); ref var b = ref Add(Smoke, 2, root, V(Dir(aim + a * .30f) * (R(1.5f, 17) * (1.15f - .45f * Mathf.Abs(a))), 0), .15f * big, R(.28f, .52f) * big, R(.09f, .22f), Oil); b.heat = 1.15f; b.drag = 7; b.soft = .1f; b.hit = Lick; }
            for (int i = 0; i < 9; i++) { ref var b = ref Add(Smoke, (byte)(i < 2 ? 3 : 0), at + Vector3.forward * (i < 2 ? -.2f : 1), V(Dir(aim + R(-.4f, .4f)) * R(2, 9) + Vector2.up * R(0, 1.2f), 0), .22f, R(.55f, 1.0f) * big, R(.5f, 1.2f), new Color32(104, 96, 88, 255)); b.drag = 4; b.alpha = i < 2 ? .28f : .58f; b.soft = .8f; }
            var tint = weapon > 0 ? (Color32)Color.Lerp(Art.Rarity[Mathf.Min(weapon, 3)], new Color(1, .58f, .2f), .45f) : Amber;
            for (int i = 0; i < 24; i++) { ref var b = ref Add(Spark, 4, at, V(Dir(aim + R(-1, 1) * ScrapTune.Cone * 1.7f) * R(12, 34), R(-2, 2)), .060f, .02f, R(.12f, .42f), tint); b.heat = 1; b.len = .05f; b.grav = 16; b.drag = 1.6f; b.hit = Bounce; }
            for (int i = 0; i < 6; i++) { ref var b = ref Add(Spark, 4, V(p - dir * .75f, -.3f), new Vector3(-dir.x * R(1, 5) + R(-1, 1), R(2, 6), R(-1, 1)), .035f, .015f, R(.3f, .7f), Amber); b.heat = .7f; b.grav = 20; b.len = .04f; b.hit = Bounce; }      // spits out of the back as well
            if (Floor(p.x, p.y, 1.6f, out float h)) Dust(new Vector2(p.x, h), 1.2f, Art.MatColor(t.MatAt(p.x, h - .3f), h), 6);
        }
        /// <summary>The short bright line behind one flying piece: hot at the gun, cold iron further out. That is how far the shot still hurts.</summary>
        public void ScrapStreak(Vector3 at, Vector2 v, float far, int weapon)
        {
            var hot = weapon > 0 ? Color.Lerp(Art.Rarity[Mathf.Min(weapon, 3)], new Color(1, .62f, .25f), .5f) : new Color(1, .62f, .25f); ref var b = ref Add(Spark, 4, at - (Vector3)v * .008f, (Vector3)v, Mathf.Lerp(.055f, .020f, far), .02f, Once, Color.Lerp(hot, new Color(.55f, .54f, .52f), far * 1.5f)); b.drag = 0; b.heat = Mathf.Lerp(1, .05f, far * 1.6f); b.len = Mathf.Lerp(.040f, .018f, far); b.alpha = Mathf.Lerp(1, .35f, far);
        }
        /// <summary>A load of nails goes in: rags of red and a few sparks where iron meets armour. share 0..1 is how much of the full force arrived.</summary>
        public void Riddled(Vector2 at, Vector2 dir, float share)
        {
            Embers(at - dir * .2f, 3 + (int)(share * 7), 6, -dir * 5, .3f, .045f, Amber); if (FxTune.BloodAmount <= 0) return; int c = 2 + (int)(share * 7);
            for (int i = 0; i < c; i++) { var from = at + new Vector2(-dir.y, dir.x) * R(-.55f, .55f); ref var b = ref Add(Smoke, 3, V(from, -.7f), V(dir * R(3, 9) + Random.insideUnitCircle * 2, 0), .06f, R(.18f, .34f), R(.12f, .26f), new Color32(118, 10, 20, 255)); b.drag = 7; b.alpha = .8f; b.soft = .4f; }
            for (int i = 0; i < c * 3; i++) { var from = at + new Vector2(-dir.y, dir.x) * R(-.6f, .6f); ref var b = ref Add(Liquid, 3, V(from, R(-.6f, .1f)), V((dir + Random.insideUnitCircle * .35f) * R(6, 15) + Vector2.up * R(0, 2), R(-1, 6)), R(.03f, .07f), .03f, 1.6f, Red); b.drag = .8f; b.grav = 28; b.hit = Wet; b.len = .05f; b.soft = i % 3; }
        }
        /// <summary>One piece strikes the ground.</summary>
        public void Nailed(Vector2 at, Vector2 dir)
        {
            var m = t.MatAt(at.x + dir.x * .3f, at.y + dir.y * .3f); Embers(at - dir * .1f, 4, 5, -dir * 5 + Normal(at) * 3, .35f, .04f, Amber); Shards(at, .18f, 2, m, -dir * 4, 4, .45f); if (Random.value < .4f) Dust(at - dir * .15f, .6f, Art.MatColor(m, at.y), 2);
        }
        /// <summary>One frame of the stench: it pours out from under both arms, fills the air as far as it hurts and crawls along the ground. power 0..1.</summary>
        public void Fumes(Vector3 near, Vector3 far, Vector2 feet, float power, int i, float dt)
        {
            float tm = Time.time; var mid = feet + Vector2.up * 1.0f; const float Reach = GrokTune.RotReach;
            ref var g = ref Add(Glow, 0, V(mid, 1.5f), default, Reach * 1.15f, Reach * 1.15f, Once, Stench); g.alpha = .16f * power;
            ref float acc = ref fumeAcc[i]; acc += dt * FumeRate * power; for (; acc >= 1; acc--)
            {
                bool left = Random.value < .5f; var from = left ? near : far; float q = Random.value, side = Random.value < .5f ? -1 : 1;
                if (q < .50f)
                {   // the body of the cloud hangs behind the players: it may colour the air, not hide the fight
                    float a = R(-.35f, 1.15f); var v = new Vector2(Mathf.Cos(a) * side, Mathf.Sin(a)) * R(1.5f, 9f); ref var b = ref Add(Smoke, 0, new Vector3(from.x, from.y, R(.45f, 1.7f)), V(v, 0), .22f, R(.95f, 1.65f), R(1.2f, 2.1f), Random.value < .5f ? Stench : Mire); b.drag = 2.8f; b.grav = .35f; b.alpha = .44f; b.soft = 1; b.hit = Lick;
                }
                else if (q < .62f) { float a = R(-.2f, .9f); ref var b = ref Add(Smoke, 3, new Vector3(from.x, from.y, -.78f), V(new Vector2(Mathf.Cos(a) * side, Mathf.Sin(a)) * R(2, 6), 0), .10f, R(.35f, .6f), R(.5f, .9f), Stench); b.drag = 3; b.alpha = .26f; b.soft = .85f; }
                else if (q < .78f && Floor(feet.x + side * R(.3f, Reach * .8f), feet.y + .4f, 2, out float h))
                {   // heavy fog along the ground
                    float x = feet.x + side * R(.3f, Reach * .75f); if (!Floor(x, feet.y + .4f, 2, out h)) continue; ref var b = ref Add(Smoke, (byte)(Random.value < .3f ? 1 : 0), new Vector3(x, h + .12f, R(.3f, 1.6f)), new Vector3(side * R(.6f, 2.2f), R(.05f, .35f), 0), .30f, R(.6f, 1.0f), R(.9f, 1.6f), Mire); b.drag = 1.4f; b.alpha = .42f; b.soft = 1;
                }
                else if (q < .93f) { var d = Random.insideUnitCircle; ref var b = ref Add(Spark, 4, V(mid + d * Reach * .8f, R(-.7f, .9f)), new Vector3(R(-.4f, .4f), R(.3f, 1.3f), 0), .030f, .012f, R(.5f, 1.1f), Bile); b.heat = .05f; b.len = .03f; b.drag = .6f; b.alpha = .75f; }
                else if (sheets) Thread(new Vector2(from.x + side * R(0, .5f), from.y - .1f), Random.value < .3f ? -.7f : R(.4f, .9f), R(.6f, 1.15f), R(.9f, 1.6f), Stench, R(.55f, .8f), (byte)(Random.value < .3f ? 3 : 1));
            }
            // Flies. They like him
            for (int k = 0; k < 6; k++) { float a = tm * (2.1f + k * .37f) + k * 1.9f + i; var p = mid + new Vector2(Mathf.Cos(a) * (.62f + .16f * Mathf.Sin(tm * 3.1f + k * 2)) + .07f * Mathf.Sin(tm * 23 + k * 5), .62f + .34f * Mathf.Sin(a * 1.37f + k) + .06f * Mathf.Sin(tm * 29 + k * 3)); ref var b = ref Add(Grit, 4, V(p, Mathf.Sin(a) * .7f - .1f), default, .030f, .030f, Once, new Color32(20, 18, 14, 255)); b.drag = 0; b.rnd = .2f + .1f * k; b.alpha = power; }
        }
        /// <summary>The arms go up: a burst from both armpits and a ring that shows how far it reaches.</summary>
        public void Belch(Vector3 near, Vector3 far, Vector2 at)
        {
            ref var ring = ref Add(Shock, 3, V(at, -.9f), default, .5f, GrokTune.RotReach * 1.08f, .42f, Bile); ring.alpha = .9f;
            for (int k = 0; k < 2; k++)
            {
                var from = k == 0 ? near : far; float side = Mathf.Sign(from.x - at.x + .001f) * (k == 0 ? 1 : -1); if (k == 1) side = -side;
                for (int i = 0; i < 9; i++) { var d = Dir(R(-.6f, .9f)); d.x *= i % 2 == 0 ? side : -side; ref var b = ref Add(Smoke, (byte)(i < 2 ? 3 : 0), new Vector3(from.x, from.y, i < 2 ? -.75f : R(.4f, 1.2f)), V(d * R(6, 14), 0), .14f, R(.55f, .95f), R(.5f, 1.2f), i % 3 == 0 ? Mire : Stench); b.drag = 4; b.alpha = i < 2 ? .35f : .62f; b.soft = .6f; b.hit = Lick; }
                for (int i = 0; i < 8; i++) { ref var b = ref Add(Liquid, 3, new Vector3(from.x, from.y, R(-.6f, .2f)), V(Random.insideUnitCircle * 5 + Vector2.up * 2, 0), R(.02f, .05f), .015f, .9f, Mire); b.grav = 24; b.drag = .8f; b.hit = Die; b.len = .04f; }
            }
        }
        /// <summary>Someone breathes it in.</summary>
        public void Choke(Vector2 at, int count)
        {
            for (int i = 0; i < count; i++) { ref var b = ref Add(Smoke, 3, V(at + new Vector2(R(-.3f, .3f), R(.1f, .7f)), -.72f), new Vector3(R(-1, 1), R(.6f, 1.8f), 0), .09f, R(.24f, .42f), R(.35f, .65f), Stench); b.drag = 2; b.alpha = .5f; b.soft = .6f; }
            if (count > 1) { ref var b = ref Add(Liquid, 3, V(at + Vector2.up * .55f, -.5f), new Vector3(R(-2, 2), R(1, 3), 0), .04f, .02f, .8f, Mire); b.grav = 22; b.hit = Die; b.len = .04f; }
        }
        /// <summary>The hook bites into somebody: iron, sparks, a jerk. The blood comes with the damage.</summary>
        public void Hooked(Vector2 at, Vector2 dir)
        {
            ref var c = ref Add(Core, 5, V(at, -.9f), default, .55f, .35f, .035f, White); c.drag = 0; c.alpha = .8f; Embers(at, 12, 7, -dir * 6, .45f, .05f, Amber); Blaze(V(at, -1.6f), new Color(1, .72f, .45f), 4, 6, 12); ref var r = ref Add(Shock, 3, V(at, -.8f), default, .2f, 1.1f, .18f, new Color32(224, 208, 190, 255)); r.alpha = .5f;
        }
        /// <summary>The hook scrapes along stone and falls back.</summary>
        public void Clank(Vector2 at, Vector2 dir) { Embers(at - dir * .1f, 14, 6, -dir * 5 + Normal(at) * 4, .5f, .05f, Amber); Shards(at, .25f, 5, t.MatAt(at.x + dir.x * .3f, at.y + dir.y * .3f), -dir * 4, 5, .55f); Dust(at - dir * .15f, .8f, Art.MatColor(t.MatAt(at.x + dir.x * .3f, at.y + dir.y * .3f), at.y), 4); Blaze(V(at, -1.4f), new Color(1, .7f, .4f), 3, 5, 12); }
        /// <summary>One bite. A short spray upwards, and what runs from his mouth.</summary>
        public void Gnaw(Vector2 at, Vector2 dir)
        {
            if (FxTune.BloodAmount <= 0) return; dir = dir.sqrMagnitude > .01f ? dir.normalized : Vector2.up; Blood(at, dir * .5f + Vector2.up, .11f);
            for (int i = 0; i < 7; i++) { ref var b = ref Add(Liquid, 3, V(at + Random.insideUnitCircle * .12f, R(-.75f, -.35f)), new Vector3(R(-1.2f, 1.2f), R(-1, 2.2f), 0), R(.03f, .065f), .03f, 1.4f, Red); b.grav = 26; b.drag = .6f; b.hit = Wet; b.len = .05f; b.soft = i % 3; }
        }
    }
}

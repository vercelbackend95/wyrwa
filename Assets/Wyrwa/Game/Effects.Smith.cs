using UnityEngine;

namespace Wyrwa
{
    /// <summary>Hammer blows, the shock in the iron floor, glowing ingots and the gleam of gold.</summary>
    public sealed partial class Effects
    {
        static readonly Color32 Gilt = new Color32(255, 206, 112, 255);
        /// <summary>Iron on iron with a giant's strength: sparks low over the floor to both sides, dust, a flash. The floor itself holds.</summary>
        public void HammerFalls(Vector2 at, float power)
        {
            Blaze(V(at + Vector2.up * .8f, -1.8f), new Color(1, .60f, .26f), 11 * power * Budget(), 13, 7); ref var r = ref Add(Shock, 3, V(at + Vector2.up * .3f, -.9f), default, .5f, 3.4f * power, .26f, Amber); r.alpha = .75f; Color32 g = Amber; g.a = 170; Add(Glow, 5, V(at + Vector2.up * .3f, -1), default, 3.2f * power, 1.6f, .16f, g).drag = 0;
            for (int i = 0; i < 44 * power; i++) { float d = i % 2 == 0 ? 1 : -1; Spit(at + new Vector2(d * R(.2f, 1.2f), R(.05f, .3f)), R(-.8f, .6f), new Vector2(d * R(4, 22), R(1.5f, 13)), R(.04f, .10f), R(.3f, .9f), Amber, 1.05f); }
            for (int i = 0; i < 10; i++) { float d = i % 2 == 0 ? 1 : -1; Flame(at + new Vector2(d * R(.3f, 1.4f), .12f), R(-.7f, .2f), new Vector2(d * R(3, 10), R(1, 4)), .20f, R(.3f, .55f), R(.14f, .28f)); } Shards(at + Vector2.up * .2f, 1.2f * power, (int)(9 * power), Mat.Brick, default, 11, .7f); Dust(at, 2.0f * power, new Color(.46f, .40f, .34f), 10);
        }
        /// <summary>One step of the shock that runs along the floor. left: from 1 to 0.</summary>
        public void QuakeRuns(Vector2 at, float dir, float left)
        {
            for (int i = 0; i < 3; i++) { float z = R(-.8f, .9f); Flame(at + new Vector2(R(-.15f, .15f), .06f), z, new Vector2(dir * R(1, 5), R(3, 8.5f) * (.4f + .6f * left)), .16f, R(.26f, .44f) * (.5f + .5f * left), R(.16f, .30f)); }
            Spit(at + Vector2.up * .1f, R(-.7f, .3f), new Vector2(dir * R(3, 10), R(3, 9)), .06f, R(.25f, .6f), Amber, 1.05f); if (Random.value < .6f) Dust(at, .8f * left + .25f, new Color(.42f, .37f, .32f), 2); Color32 g = Amber; g.a = 90; Add(Glow, 5, V(at + Vector2.up * .3f, -.9f), default, 1.5f, .7f, .10f, g).drag = 0;
        }
        public void IngotTail(Vector2 at, Vector2 v, float dt)
        {
            for (float a = dt * 70; a > 0; a--) { if (a < 1 && Random.value > a) break; Flame(at - v * R(0, .02f) + Random.insideUnitCircle * .08f, R(-.1f, .2f), v * .15f + Random.insideUnitCircle * .8f, R(.16f, .24f), .05f, R(.12f, .26f)); } if (Random.value < dt * 26) Spit(at, -.3f, v * .2f + Random.insideUnitCircle * 3, .05f, R(.3f, .7f), Amber, 1);
            Color32 g = Amber; g.a = 130; Add(Glow, 5, V(at, -.5f), default, 1.3f, 1.3f, Once, g).drag = 0;
        }
        public void IngotBursts(Vector2 at, Vector2 dir)
        {
            var n = Vector2.Lerp(Normal(at), -dir, .3f).normalized; Blaze(V(at + n * .4f, -1.5f), new Color(1, .56f, .22f), 7 * Budget(), 9, 8); Color32 g = Amber; g.a = 190; Add(Glow, 5, V(at, -.9f), default, 2.6f, 1.4f, .18f, g).drag = 0; ref var r = ref Add(Shock, 3, V(at, -.8f), default, .3f, 1.5f, .20f, Amber); r.alpha = .6f;
            for (int i = 0; i < 24; i++) Spit(at, R(-.7f, .4f), n * R(3, 12) + Random.insideUnitCircle * 7, R(.04f, .10f), R(.35f, .9f), Amber, 1.05f); for (int i = 0; i < 9; i++) Flame(at + Random.insideUnitCircle * .2f, R(-.6f, .1f), n * R(2, 7) + Random.insideUnitCircle * 3, .22f, R(.3f, .5f), R(.16f, .32f)); for (int i = 0; i < 3; i++) Soot(at, .3f, n * R(1, 3) + Vector2.up, .25f, R(.6f, .9f), R(.5f, .9f), .45f);
        }
        /// <summary>A blow on the anvil.</summary>
        public void Forged(Vector3 at) { for (int i = 0; i < 16; i++) { float a = R(.1f, 3.04f); Spit(at, at.z - .1f, Dir(a) * R(3, 9), R(.025f, .06f), R(.25f, .6f), Amber, 1.05f); } Color32 g = Amber; g.a = 150; Add(Glow, 5, at + Out * .3f, default, 1.5f, .8f, .12f, g).drag = 0; Blaze(at + Out * .7f, new Color(1, .60f, .28f), 3.5f, 6, 12); }
        /// <summary>He falls to ash and embers.</summary>
        public void SmithCrumbles(Vector2 at)
        {
            for (int i = 0; i < 60; i++) { var p = at + new Vector2(R(-1.6f, 1.6f), R(.1f, 1.3f)); Spit(p, R(-.6f, .6f), new Vector2(R(-2, 2), R(1, 8)), R(.04f, .10f), R(.5f, 1.4f), Amber, 1); if (i % 4 == 0) Flame(p, R(-.4f, .2f), Vector2.up * R(1, 4), .3f, .5f, R(.3f, .5f)); if (i % 5 == 0) Soot(p, .3f, new Vector2(R(-1, 1), R(.6f, 2)), .4f, R(.9f, 1.5f), R(.8f, 1.5f), .5f); } Dust(at, 1.8f, new Color(.32f, .28f, .26f), 8); Blaze(V(at + Vector2.up, -1.6f), new Color(1, .52f, .20f), 7, 11, 3);
        }
        /// <summary>His treasure bursts out of him.</summary>
        public void Hoarded(Vector2 at)
        {
            Blaze(V(at, -1.8f), new Color(1, .78f, .38f), 13 * Budget(), 15, 4); Color32 g = Gilt; g.a = 200; Add(Glow, 5, V(at, -1), default, 5, 3, .35f, g).drag = 0; ref var r = ref Add(Shock, 3, V(at, -.9f), default, .6f, 4.4f, .40f, Gilt); r.alpha = .8f;
            for (int i = 0; i < 70; i++) { var d = Dir(R(0, 6.283f)); ref var b = ref Add(Spark, 4, V(at + d * R(0, .8f), R(-.8f, .6f)), V(d * R(3, 15) + Vector2.up * 5, 0), R(.05f, .11f), .02f, R(.5f, 1.5f), Gilt); b.heat = .5f; b.grav = 9; b.drag = 1.8f; b.len = .05f; b.hit = Bounce; }
        }
        /// <summary>A small star on a coin.</summary>
        public void Glint(Vector3 at) { ref var c = ref Add(Core, 5, at + Out * .15f, default, .05f, .30f, .13f, Gilt); c.drag = 0; Color32 g = Gilt; g.a = 90; Add(Glow, 5, at + Out * .15f, default, .5f, .2f, .2f, g).drag = 0; }
    }
}

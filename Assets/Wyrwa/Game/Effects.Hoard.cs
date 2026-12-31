using UnityEngine;

namespace Wyrwa
{
    /// <summary>The gleam of the vault: gold that flies to whoever loots it, the blaze when it is done, and the weapon it leaves behind.</summary>
    public sealed partial class Effects
    {
        /// <summary>One coin's worth of light from a heap to a hero, in a low arc.</summary>
        public void GoldFlies(Vector3 from, Vector3 to)
        {
            float t = R(.45f, .75f); var d = to - from; const float g = 9; ref var b = ref Add(Spark, 4, from, new Vector3(d.x / t, d.y / t + g * t * .5f, d.z / t), R(.07f, .12f), .05f, t, Gilt); b.heat = .5f; b.grav = g; b.drag = 0; b.len = .035f;
            if (Random.value < .3f) Glint(from);
        }
        /// <summary>He has it all: a ring of light, a fountain of gold.</summary>
        public void Looted(Vector2 at)
        {
            Hoarded(at); ref var r = ref Add(Shock, 3, V(at, -.9f), default, .4f, 6.5f, .55f, Gilt); r.alpha = .9f; Color32 c = Gilt; c.a = 220; Add(Glow, 5, V(at, -1.2f), default, 7, 2, .6f, c).drag = 0;
            for (int i = 0; i < 60; i++) { ref var b = ref Add(Spark, 4, V(at + new Vector2(R(-.6f, .6f), R(-.8f, .2f)), R(-.8f, .4f)), new Vector3(R(-3.5f, 3.5f), R(9, 19), 0), R(.06f, .12f), .02f, R(.7f, 1.6f), Gilt); b.heat = .5f; b.grav = 15; b.drag = .8f; b.len = .045f; b.hit = Bounce; }
        }
        /// <summary>New strength runs through a hero: his team has looted the vault.</summary>
        public void Blessed(Vector2 feet) { Sparkle(feet + Vector2.up, new Color(1, .82f, .44f), 26); ref var r = ref Add(Shock, 3, V(feet + Vector2.up, -.9f), default, 1.6f, .3f, .35f, Gilt); r.alpha = .7f; }
        /// <summary>The golden weapon, every frame: it blazes, sheds sparks, and its light lies on the hero, so that everyone sees who has it.</summary>
        public void Golden(Vector3 at, Vector2 feet, float dt)
        {
            float beat = Mathf.Sin(Time.time * 6); Color32 c = Gilt; c.a = (byte)(80 + 25 * beat); Add(Glow, 5, at + Out * .1f, default, .9f, .9f, Once, c).drag = 0; ref var back = ref Add(Glow, 0, at - Out * .5f, default, 2.0f, 2.0f, Once, Gilt); back.drag = 0; back.alpha = .75f + .12f * beat;
            ref var halo = ref Add(Glow, 0, V(feet + Vector2.up, 1.1f), default, 2.9f, 2.9f, Once, Gilt); halo.alpha = .30f + .05f * beat; halo.drag = 0; if (Random.value < dt * 12) Glint(at + (Vector3)(Random.insideUnitCircle * .3f));
            if (Random.value < dt * 30) { ref var b = ref Add(Spark, 4, (Random.value < .6f ? at : V(feet + new Vector2(R(-.5f, .5f), R(.1f, 1.7f)), -.4f)) + (Vector3)(Random.insideUnitCircle * .2f), new Vector3(R(-.6f, .6f), R(.6f, 2.0f), 0), .06f, .01f, R(.4f, .8f), Gilt); b.heat = .4f; b.grav = 4; b.drag = 1; b.len = .03f; }
        }
    }
}

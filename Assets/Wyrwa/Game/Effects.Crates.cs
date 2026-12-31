using UnityEngine;

namespace Wyrwa
{
    /// <summary>What comes out of crates: healing light, armour closing and bursting, and the heat of a hero in frenzy.</summary>
    public sealed partial class Effects
    {
        static readonly Color32 Steel = new Color32(214, 228, 240, 255), Mend = new Color32(96, 255, 156, 255);
        /// <summary>Green light climbs up along him.</summary>
        public void Healed(Vector2 at)
        {
            Blaze(V(at, -1.6f), new Color(.30f, 1, .52f), 5, 7, 4); Color32 g = Mend; g.a = 130; Add(Glow, 5, V(at, -.8f), default, 2.2f, 1.5f, .45f, g).drag = 0;
            for (int i = 0; i < 30; i++) { ref var b = ref Add(Spark, 4, V(at + new Vector2(R(-.7f, .7f), R(-1, .7f)), R(-.8f, .5f)), new Vector3(R(-.3f, .3f), R(2, 5.5f), 0), R(.035f, .07f), .02f, R(.5f, 1.1f), Mend); b.heat = .25f; b.len = .06f; b.drag = 1.8f; b.grav = -1; }
        }
        /// <summary>The plates snap into place around him.</summary>
        public void Armored(Vector2 at)
        {
            Blaze(V(at, -1.6f), new Color(.70f, .86f, 1), 6, 7, 6); ref var r = ref Add(Shock, 3, V(at, -.9f), default, 1.9f, .7f, .22f, Steel); r.alpha = .8f; Color32 g = Steel; g.a = 120; Add(Glow, 5, V(at, -.8f), default, 2, 1, .2f, g).drag = 0;
            for (int i = 0; i < 22; i++) { var d = Dir(R(0, 6.283f)); ref var b = ref Add(Spark, 4, V(at + d * R(.9f, 1.3f), R(-.7f, .4f)), V(d * R(2, 7) + Vector2.up * 2, 0), R(.03f, .06f), .02f, R(.2f, .55f), Steel); b.heat = .4f; b.len = .05f; b.grav = 12; b.drag = 1.6f; b.hit = Bounce; }
        }
        /// <summary>The armour took a blow and is gone. dir: where the blow was going.</summary>
        public void ArmorBursts(Vector2 at, Vector2 dir)
        {
            Blaze(V(at, -1.8f), new Color(.80f, .90f, 1), 9 * Budget(), 9, 9); ref var c = ref Add(Core, 5, V(at, -1.1f), default, .8f, .4f, .05f, White); c.drag = 0; ref var r = ref Add(Shock, 3, V(at, -.9f), default, .5f, 2.7f, .26f, Steel); r.alpha = .9f;
            for (int i = 0; i < 46; i++) { var d = Dir(R(0, 6.283f)); ref var b = ref Add(Spark, 4, V(at + d * R(.4f, .9f), R(-.9f, .5f)), V(d * R(4, 15) + dir * R(2, 9) + Vector2.up * 3, 0), R(.04f, .09f), .02f, R(.25f, .8f), i % 3 == 0 ? Amber : Steel); b.heat = .6f; b.len = .055f; b.grav = 18; b.drag = 1.5f; b.hit = Bounce; }
        }
        /// <summary>A tongue of fire that shrinks as it climbs, so it is gone before it turns into smoke. Used behind the hero (z above .4): his face and hands stay clear.</summary>
        void Tongue(Vector2 at, float z, Vector2 v, float size, float life) { ref var b = ref Add(Smoke, 1, V(at, z), V(v, 0), size, size * .24f, life, Oil); b.heat = 1.2f; b.soft = .1f; b.drag = 3; b.grav = -6; }
        /// <summary>Frenzy takes hold: he catches fire from the feet up.</summary>
        public void FrenzyStarts(Vector2 at)
        {
            Blaze(V(at, -1.7f), new Color(1, .50f, .18f), 11 * Budget(), 11, 5); ref var r = ref Add(Shock, 3, V(at, -.9f), default, .5f, 3.0f, .28f, Amber); r.alpha = .8f; Color32 g = Amber; g.a = 190; Add(Glow, 5, V(at, -.9f), default, 3, 1.6f, .25f, g).drag = 0;
            for (int i = 0; i < 26; i++) { float x = R(-.9f, .9f); Tongue(at + new Vector2(x, R(-.95f, .05f)), R(.45f, 1.1f), new Vector2(x * R(.5f, 2), R(3, 8)), R(.20f, .34f), R(.25f, .45f)); } for (int i = 0; i < 46; i++) Spit(at + Random.insideUnitCircle * .5f, R(.3f, .9f), Dir(R(0, 6.283f)) * R(3, 12) + Vector2.up * 4, R(.04f, .09f), R(.4f, 1), Amber, 1.05f);
        }
        /// <summary>Every frame of the frenzy. at: the middle of him; v: how he moves; power: 1, near the end it flickers down.</summary>
        public void FrenzyBurns(Vector2 at, Vector2 v, float power, float dt)
        {
            float fast = Mathf.Clamp01(v.magnitude / 10);
            for (float a = dt * (55 + 45 * fast) * power; a > 0; a--) { if (a < 1 && Random.value > a) break; Tongue(at + new Vector2(R(-.55f, .55f), R(-.90f, .75f)) - v.normalized * (fast * R(0, .40f)), R(.5f, 1.1f), v * .12f + new Vector2(R(-.4f, .4f), R(1.5f, 4)), R(.30f, .46f), R(.28f, .46f)); }
            if (Random.value < dt * 22 * power) Spit(at + new Vector2(R(-.5f, .5f), R(-.8f, .8f)), R(-.7f, .4f), v * .1f + new Vector2(R(-1.5f, 1.5f), R(1, 5)), R(.03f, .06f), R(.35f, .8f), Amber, 1);
            Color32 g = Amber; g.a = (byte)(70 * power); Add(Glow, 1, V(at, .9f), default, 1.9f, 1.9f, Once, g).drag = 0;
        }
    }
}

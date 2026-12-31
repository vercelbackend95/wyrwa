using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>What the devil's normal attack brings into the picture: tridents in flight and in the ground, the fire in which a new one takes shape, and their sounds. His skills are drawn by Effects.</summary>
    public sealed class DevilStage : HeroStage
    {
        sealed class Flying { public Transform t; public MeshRenderer r; public float stuck, flown; public bool seen; }
        static readonly int HeatId = Shader.PropertyToID("_Heat"); static Material flying; static Material[] burning;
        readonly Dictionary<int, Flying> all = new Dictionary<int, Flying>(); readonly List<int> gone = new List<int>();

        static Vector2 U(V2 v) => new Vector2(v.x, v.y);
        static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        /// <summary>The colour of its fire: orange, or the colour of its rarity.</summary>
        static Color32 Core(int kind) => kind <= 0 ? new Color32(255, 128, 40, 255) : (Color32)Art.Rarity[Mathf.Min(kind, 3)];

        protected override void Begin()
        {
            if (flying) return; flying = Art.Toon("trident flying", .024f); flying.SetColor("_LineColor", new Color(.035f, .022f, .028f)); flying.SetFloat("_Lift", .22f); flying.SetFloat("_Rim", .8f); flying.SetFloat(HeatId, 1.7f);
            burning = new Material[4]; for (int i = 0; i < burning.Length; i++) { burning[i] = new Material(flying) { name = "trident burning " + i }; burning[i].SetFloat(HeatId, 1.4f + i * .9f); burning[i].SetColor("_Flash", new Color(1, .40f, .10f, i * .22f)); }
        }

        public override void Tick(float dt)
        {
            foreach (var f in all.Values) f.seen = false;
            foreach (var q in s.tridents)
            {
                if (!all.TryGetValue(q.id, out var f) || !f.t) { var g = Art.Make("DvTrident", flying, view.Live, default, HeroView.TridentSize); g.GetComponent<MeshFilter>().sharedMesh = HeroView.TridentMesh(q.weapon); all[q.id] = f = new Flying { t = g.transform, r = g.GetComponent<MeshRenderer>() }; }
                f.seen = true; var v = U(q.vel); var d = v.normalized; float turn = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg; var tip = U(q.pos); var core = Core(q.weapon);
                if (q.stuck > 0)
                {   // it shivers from the blow, glows hotter and hotter, and is gone
                    f.stuck += dt; float left = Mathf.Clamp01(q.stuck / DevilTune.Stuck), shiver = Mathf.Sin(f.stuck * 85) * 7 * Mathf.Exp(-f.stuck * 9); f.r.sharedMaterial = burning[Mathf.Clamp((int)((1 - left) * 5) - 1, 0, 3)]; Place(f.t, tip, turn + shiver, 0); fx.TridentBurns(tip, d, left, dt, core, q.weapon); continue;
                }
                Place(f.t, tip, turn, Mathf.Sin(Time.time * 17 + q.id) * 16); f.flown += v.magnitude * dt; fx.TridentTail(tip, v, dt, core, q.weapon, f.flown);
            }
            gone.Clear(); foreach (var k in all) if (!k.Value.seen) gone.Add(k.Key); foreach (var k in gone) { if (all[k].t) Object.Destroy(all[k].t.gameObject); all.Remove(k); }
            for (int i = 0; i < view.heroes.Length; i++) if (view.heroes[i] is HeroView h && h.Kindling >= 0) fx.Rekindle(h.Fist, ((Vector2)h.Along).normalized, h.Kindling, dt, Core(s.players[i].weapon), s.players[i].weapon);
        }
        /// <summary>Puts its three points at tip.</summary>
        static void Place(Transform t, Vector2 tip, float turn, float roll) { t.rotation = Quaternion.Euler(0, 0, turn) * Quaternion.Euler(roll, 0, 0); t.position = new Vector3(tip.x, tip.y, -.12f) - t.right * (HeroView.Points - .12f); }

        public override bool Event(in GameEvent e, Sfx sfx)
        {
            var at = U(e.pos); var d = Dir(e.value); bool mine = e.a >= 0 && s.Local(e.a); float close = view.Close(at); int kind = Mathf.Min((int)e.kind, 3);
            switch (e.type)
            {
                case Ev.TridentThrow: if (e.a >= 0 && view.heroes[e.a]) view.heroes[e.a].Shoot(); fx.TridentThrow(at, d, Core(kind), kind); sfx.At("trident", at, mine ? .7f : .5f, kind == 3 ? -.12f : 0); if (mine) fx.Shake(.05f, d); return true;
                case Ev.TridentHit: fx.TridentHit(at, d, Core(kind), kind); sfx.At("tridenthit", at, .9f); fx.Shake(.10f * close, d); return true;
                case Ev.TridentLand: fx.TridentLand(at, d, DevilRules.Tridents[kind].blast, Core(kind), kind); sfx.At("tridentland", at, .9f, kind == 3 ? -.14f : kind * -.03f); fx.Shake((.14f + DevilRules.Tridents[kind].blast * .07f) * close, d); return true;
                case Ev.TridentBlast: fx.stains.Ground(at, e.value, true, false); return true;
                case Ev.TridentEnd: fx.TridentAsh(at, d, Core(kind), kind); sfx.At("tridentash", at, .45f); return true;
            }
            return false;
        }
        public override void Rumble(in GameEvent e, System.Action<int, float, float, float> shake)
        {
            switch (e.type)
            {
                case Ev.TridentThrow: shake(e.a, .18f, .35f, .09f); break;
                case Ev.TridentHit: shake(e.a, .65f, .45f, .20f); shake(e.b, .10f, .35f, .08f); break;
                case Ev.TridentLand: shake(e.a, .20f, .15f, .10f); break;
            }
        }
    }
}

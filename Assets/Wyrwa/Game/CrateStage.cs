using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>What crates do to a hero, whoever he is: the shields that circle him while he wears armour, the fire around him in a frenzy, and the sounds of both.</summary>
    public sealed class CrateStage : HeroStage
    {
        const int Plates = 3; const float Around = .92f, High = 1.0f, Size = .46f;
        /// <summary>A plate that was knocked off.</summary>
        struct Bit { public Transform t; public Vector3 v, spin; public float left; }
        readonly Transform[][] worn = new Transform[Tune.MaxPlayers][]; readonly float[] since = new float[Tune.MaxPlayers], heat = new float[Tune.MaxPlayers]; readonly List<Bit> bits = new List<Bit>();
        static Vector2 U(V2 v) => new Vector2(v.x, v.y);
        static Vector2 Mid(in PlayerState p) => new Vector2(p.pos.x, p.pos.y + .95f);

        public override void Tick(float dt)
        {
            for (int i = 0; i < s.players.Length && i < worn.Length; i++)
            {
                ref var p = ref s.players[i]; bool here = p.used && p.alive && view.heroes[i]; if (here && p.armor) Circle(i, p, dt); else if (worn[i] != null) Fling(i, default);
                float left = here ? p.frenzy : 0; if (left > 0) fx.FrenzyBurns(Mid(p), U(p.vel), left > 2 ? 1 : .35f + .65f * Mathf.Abs(Mathf.Sin(left * 7)), dt); else if (heat[i] > 0 && here) Sfx.I.At("frenzyend", Mid(p), s.Local(i) ? .7f : .35f); heat[i] = left;
            }
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i]; b.left -= dt; if (b.left <= 0 || !b.t) { if (b.t) Object.Destroy(b.t.gameObject); bits.RemoveAt(i); continue; }
                b.v.y -= 24 * dt; b.t.position += b.v * dt; b.t.Rotate(b.spin * dt, Space.World); if (b.left < .25f) b.t.localScale = Vector3.one * (Size * b.left / .25f); bits[i] = b;
            }
        }
        void Circle(int i, in PlayerState p, float dt)
        {
            if (worn[i] == null)
            {   // the middle of each plate shows whose man he is
                int side = s.Side(p.team); worn[i] = new Transform[Plates]; since[i] = 0; for (int k = 0; k < Plates; k++) worn[i][k] = Art.Make("SignArmor", CrateView.SignLook("armor plate" + side, Art.Team[side]), view.Live, default, .05f, false).transform;
            }
            float t = since[i] += dt, near = Mathf.Clamp01(t / .3f); near = 1 - (1 - near) * (1 - near); var at = view.heroes[i].transform.position;
            for (int k = 0; k < Plates; k++)
            {
                float a = t * 95 + k * 360f / Plates, r = a * Mathf.Deg2Rad, far = Mathf.Lerp(2.4f, Around, near); var q = worn[i][k]; if (!q) continue;
                q.position = at + new Vector3(Mathf.Sin(r) * far, High + .06f * Mathf.Sin(t * 2.6f + k * 2), -Mathf.Cos(r) * far * .8f); q.rotation = Quaternion.Euler(0, -a, 0) * Art.Flip; q.localScale = Vector3.one * (Size * near);
            }
        }
        /// <summary>The plates fly off and are gone.</summary>
        void Fling(int i, Vector2 push)
        {
            var w = worn[i]; worn[i] = null; if (w == null) return; var mid = (Vector3)Mid(s.players[i]);
            foreach (var q in w) if (q) { var d = (q.position - mid).normalized; bits.Add(new Bit { t = q, v = d * Random.Range(4f, 8f) + (Vector3)(push * Random.Range(3f, 7f)) + Vector3.up * Random.Range(4f, 7f), spin = Random.onUnitSphere * Random.Range(500, 1100), left = Random.Range(.7f, 1f) }); }
        }

        public override bool Event(in GameEvent e, Sfx sfx)
        {
            var at = U(e.pos); bool mine = s.Local(e.a);
            switch (e.type)
            {
                case Ev.Reveal: if (!Signed(e)) return false; fx.Sparkle(at, CrateView.Light((CrateContent)e.b), 14); sfx.At("reveal", at, .6f); return true;
                case Ev.Pickup:
                    if (!Signed(e) || e.a < 0) return false; at = Mid(s.players[e.a]);
                    if (e.b == (sbyte)CrateContent.Medkit) { fx.Healed(at); sfx.At("mend", at, mine ? .75f : .45f); }
                    else if (e.b == (sbyte)CrateContent.Armor) { fx.Armored(at); sfx.At("armorup", at, mine ? .8f : .5f); }
                    else { fx.FrenzyStarts(at); sfx.At("frenzy", at, mine ? .95f : .65f); if (mine) fx.Shake(.18f); }
                    return true;
                case Ev.ArmorBreak:
                {
                    var dir = e.b >= 0 && e.b != e.a ? (at - U(s.players[e.b].pos)).normalized : Vector2.up; at = Mid(s.players[e.a]); fx.ArmorBursts(at, dir); if (worn[e.a] != null) Fling(e.a, dir); sfx.At("armorbreak", at, mine || s.Local(e.b) ? .95f : .6f); fx.Shake((mine ? .30f : .12f) * view.Close(at), dir); if (mine) fx.Freeze(.035f); return true;
                }
            }
            return false;
        }
        static bool Signed(in GameEvent e) => e.b == (sbyte)CrateContent.Medkit || e.b == (sbyte)CrateContent.Armor || e.b == (sbyte)CrateContent.Frenzy;
        public override void Rumble(in GameEvent e, System.Action<int, float, float, float> shake)
        {
            if (e.type == Ev.ArmorBreak) shake(e.a, .6f, .8f, .20f); else if (e.type == Ev.Pickup && e.b == (sbyte)CrateContent.Frenzy) shake(e.a, .5f, .3f, .30f);
        }
    }
}

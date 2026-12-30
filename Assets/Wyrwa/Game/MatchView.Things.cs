using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Wyrwa
{
    /// <summary>Rockets, falling rubble and crates.</summary>
    public sealed partial class MatchView
    {
        readonly Dictionary<int, Transform> things = new Dictionary<int, Transform>(); readonly List<int> gone = new List<int>(); readonly HashSet<int> seen = new HashSet<int>();
        readonly Dictionary<int, (CrateView view, Lamp lamp)> crates = new Dictionary<int, (CrateView, Lamp)>(); readonly HashSet<int> open = new HashSet<int>();

        void Things(float dt)
        {
            seen.Clear(); Transform Get(int id, string mesh, Material m, float scale) { seen.Add(id); if (!things.TryGetValue(id, out var t) || !t) things[id] = t = Art.Make(mesh, m, live, default, scale).transform; return t; }
            foreach (var r in s.rockets)
            {
                var p = new Vector3(r.pos.x, r.pos.y, -.1f); var along = Quaternion.Euler(0, 0, Mathf.Atan2(r.vel.y, r.vel.x) * Mathf.Rad2Deg); var back = p - new Vector3(r.vel.x, r.vel.y).normalized * .5f;
                if (r.weapon == Weapons.Doom)
                {   // the cursed bolt: the sign in an iron ring, kept roughly face-on so it can be read; its index is not a weapon
                    var d = Get(r.id, "DoomBolt", Doomed(), 1.15f); d.position = p; d.rotation = along * Quaternion.Euler(Mathf.Sin(Time.time * 11 + r.id) * 32, 0, 0) * Art.Flip; fx.Trail(back, .46f, new Color(.64f, .36f, 1f, .8f)); continue;
                }
                var t = Get(r.id, "Rocket", Art.Toon("rocket", .03f), r.weapon == 3 ? 1.7f : 1.1f + r.weapon * .12f); t.position = p; t.rotation = along * Quaternion.Euler(Time.time * 500, 0, 0) * Art.Flip;
                fx.Trail(back, .42f + .12f * r.weapon, r.weapon == 0 ? new Color(.86f, .80f, .74f, .9f) : Color.Lerp(Art.Rarity[r.weapon], Color.white, .35f));
            }
            foreach (var r in s.rubble) { var t = Get(1 << 17 | r.id, "Chunk", Rock((Mat)r.mat, r.pos.y), r.radius * 2.1f); t.position = new Vector3(r.pos.x, r.pos.y, 0); t.Rotate(50 * dt, 90 * dt, 130 * dt); }
            foreach (var c in s.crates)
            {
                if (!crates.TryGetValue(c.id, out var q)) { q.view = CrateView.Create(c, live); var (power, range) = CrateView.Lamp(c.rarity); if (power > 0) { q.lamp = Glow(default, Art.Rarity[(int)c.rarity], range, power, .5f); q.lamp.yields = true; } crates[c.id] = q; }
                q.view.Pose(c.pos, dt); if (q.lamp != null) q.lamp.l.transform.position = new Vector3(c.pos.x, c.pos.y + .25f, -1.1f); open.Add(c.id);
            }
            gone.Clear(); foreach (var k in crates.Keys) if (!open.Contains(k)) gone.Add(k); foreach (var k in gone) { if (crates[k].view) Destroy(crates[k].view.gameObject); if (crates[k].lamp != null) crates[k].lamp.dead = true; crates.Remove(k); } open.Clear();
            gone.Clear(); foreach (var k in things.Keys) if (!seen.Contains(k)) gone.Add(k); foreach (var k in gone) { if (things[k]) Destroy(things[k].gameObject); things.Remove(k); }
        }
        static Material Doomed() { var m = Art.Toon("doom", .02f); m.SetFloat("_Rim", 1.3f); m.SetColor("_Team", new Color(.64f, .36f, 1f)); m.SetFloat("_Heat", 1.6f); return m; }
        static Material Rock(Mat m, float y) { var r = Art.Toon("rubble" + (int)m, .04f); r.SetColor("_Tint", Art.MatColor(m, y)); return r; }
    }
}

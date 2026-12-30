using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wyrwa
{
    /// <summary>The forest and the relics standing on the ground, what carries the upper levels, pads, sealed rooms.</summary>
    public sealed partial class MatchView
    {
        readonly List<(Transform t, Vector2 foot, bool big)> deco = new List<(Transform, Vector2, bool)>(); readonly List<(Transform t, float v)> pads = new List<(Transform, float)>(); readonly List<V2> covers = new List<V2>(); readonly HashSet<Transform> rooted = new HashSet<Transform>(); Critters critters;
        /// <summary>One bay of a rope rail at the castles. Its own post is the left one; the right one belongs to the next bay, or to the reversed copy when no bay goes on from there.</summary>
        sealed class Bay { public Transform rail, end; public Vector2 a, b; public Bay next; public bool gone; }
        readonly List<Bay> bays = new List<Bay>();

        /// <summary>Top of the ground at x, searching down from a height. False when there is none, or no room above it.</summary>
        bool Top(float x, float from, out float y, out bool moss)
        {
            var t = s.terrain; y = 0; moss = false; int ix = Mathf.Clamp(Mathf.RoundToInt(x * 4), 1, Terrain.NX - 2);
            for (int iy = Mathf.Min(Terrain.NY - 2, (int)(from * 4)); iy > 4; iy--) { int i = Terrain.Idx(ix, iy); if (t.dens[i] < 128) continue; if (t.dens[i + Terrain.NX] >= 128) return false; y = iy * .25f + (t.dens[i] - 128) / 127f * .12f; moss = s.map.moss[i] != 0; return true; }
            return false;
        }
        Transform Plant(string mesh, Material m, float x, float y, float z, float scale, float turn, bool big = false, bool shadow = false)
        {
            var g = Art.Make(mesh, m, props, new Vector3(x, y + TerrainView.Rise(x, y, z) * (z > .75f ? 1 : 0) - .05f, z), scale, shadow); g.transform.localRotation = Quaternion.Euler(0, turn, 0) * Art.Flip; deco.Add((g.transform, new Vector2(x, y), big)); return g.transform;
        }
        bool NearPad(float x, float y, float d) { foreach (var p in s.map.pads) if (Mathf.Abs(p.x - x) < d && Mathf.Abs(p.y - y) < 3) return true; return false; }

        /// <summary>The field between the castles has few trees left; the rocks in the sky keep theirs.</summary>
        static readonly (float x, float from, string m, float k)[] BattleTrees =
        {
            (45.0f, 34, "TreeDead", .80f), (66.6f, 34, "TreeDead", .72f), (38.4f, 52, "TreeD", .62f), (73.6f, 52, "TreeD", .62f), (50.0f, 54, "TreeB", .66f), (62.4f, 54, "TreeC", .62f), (56.4f, 54, "TreeDead", .60f)
        };
        void Decorate()
        {
            var t = s.terrain; var map = s.map; var r = new System.Random(5); float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var leaf = Art.Foliage("tree", 1, .7f); var low = Art.Foliage("low", .8f, .5f); var dead = Art.Foliage("relic", 1, 0); var perch = new List<Vector3>(); var bloom = new List<Vector3>(); var crowns = new List<Vector3>();

            // Trees are placed by hand: x, height to search from, model, size. They stand behind the play line.
            (float x, float from, string m, float k)[] trees = map.arena == Arenas.Castles ? BattleTrees : new (float x, float from, string m, float k)[]
            {
                (2.6f, 41, "TreeD", .70f), (7.4f, 41, "TreeA", .86f), (19.2f, 37, "TreeB", 1.0f), (29.2f, 36.5f, "TreeC", .84f), (41.6f, 38, "TreeA", .98f), (45.2f, 38, "TreeDead", .86f), (50.6f, 36, "TreeB", .92f), (56.9f, 36, "TreeC", 1.12f), (62.2f, 36, "TreeD", .95f), (67.6f, 38, "TreeB", .95f), (71.2f, 38, "TreeC", .86f), (83.6f, 36.5f, "TreeA", .8f), (92.2f, 37, "TreeC", 1.0f), (102.6f, 41, "TreeB", .95f), (109.2f, 41, "TreeDead", .74f),
                (3.4f, 50, "TreeC", .92f), (42.8f, 45, "TreeD", .92f), (69.8f, 45, "TreeB", .82f), (107.8f, 50, "TreeA", 1.0f), (50.8f, 58, "TreeDead", .62f), (57.4f, 58, "TreeA", .84f), (60.9f, 58, "TreeD", .66f), (93.9f, 52, "TreeD", .55f)
            };
            foreach (var q in trees)
            {
                if (!Top(q.x, q.from, out float y, out bool moss) || !moss || !t.Solid(q.x - .6f, y - .6f) || !t.Solid(q.x + .6f, y - .6f)) continue; float z = R(2.0f, 2.7f), k = q.k * 1.22f; var g = Plant(q.m, leaf, q.x, y, z, k, R(-35, 35), true, true); rooted.Add(g);
                crowns.Add(new Vector3(q.x, y + 3.3f * k, z)); perch.Add(new Vector3(q.x + R(-.5f, .5f), y + (q.m == "TreeDead" ? 3.75f : 4.3f) * k, z - .3f));
            }
            // What the mine left behind
            if (map.arena == Arenas.Mine) foreach (var q in new (float x, float from, string m, float k, float turn)[] { (27.4f, 36.5f, "Cart", 1.15f, 14), (11.2f, 40, "Crane", 1.0f, 0), (86.2f, 36.5f, "Cart", 1.1f, -24), (73.4f, 38, "Crane", 1.0f, 180), (104.4f, 50, "Cart", .8f, 30) })
                if (!NearPad(q.x, 0, .1f) && Top(q.x, q.from, out float y, out bool moss) && moss) Plant(q.m, dead, q.x, y, q.m == "Crane" ? 2.6f : 1.9f, q.k, q.turn, true, true);

            // Undergrowth: low things may stand in front, everything above the knee stays behind
            for (float x = 1.5f; x < Terrain.Width - 1.5f; x += R(.28f, .62f))
                foreach (float from in new[] { 41.5f, 47.5f, 51f, 58f })
                {
                    if (!Top(x, from, out float y, out bool moss) || !moss || y < (from < 42 ? 20 : from - 7) || NearPad(x, y, 2)) continue; float wood = MapBuilder.Noise(x * .35f + from, 91), q = R(0, 1); if (q > .35f + wood) continue; q = R(0, 1);
                    string m = q < .34f ? "Fern" : q < .52f ? "Flowers" : q < .66f ? "Shrub" : q < .77f ? "Bramble" : q < .87f ? "Toadstool" : q < .92f ? "RootKnot" : q < .96f ? "Stump" : "Log"; bool tiny = m == "Flowers" || m == "Toadstool"; float z = tiny ? R(-.28f, 1.6f) : m == "Log" || m == "Stump" || m == "RootKnot" ? R(1.7f, 2.5f) : R(1.1f, 3.1f);
                    Plant(m, low, x, y, z, tiny ? R(.75f, 1.15f) : m == "Log" ? R(.6f, .85f) : m == "Fern" ? R(.8f, 1.35f) : R(.7f, 1.05f), m == "Log" ? R(-25, 25) : R(0, 360)); if (m == "Flowers") bloom.Add(new Vector3(x, y, z));
                }
            // Ivy over the masonry, roots under the crags
            for (float x = 1; x < Terrain.Width - 1; x += R(.7f, 2.2f))
                foreach (float from in new[] { 42f, 47.5f, 51f, 59f })
                {
                    if (!Top(x, from, out float y, out bool moss) || y < 31) continue; bool stone = t.MatAt(x, y - .3f) == Mat.Brick;
                    if (stone && t.Solid(x - .4f, y - 1.1f) && t.Solid(x + .4f, y - 1.1f)) { var g = Art.Make("Ivy", low, props, new Vector3(x, y - .02f, -.70f), R(.5f, .8f), false); g.transform.localRotation = Quaternion.Euler(0, R(-8, 8), 0) * Art.Flip; deco.Add((g.transform, new Vector2(x, y), false)); }
                    if (y < 41 || !(moss || stone && R(0, 1) < .4f)) continue; float b = y; while (b > y - 8 && t.Solid(x, b - .2f)) b -= .2f; if (b < y - 7.5f || s.map.arena == Arenas.Castles && (stone || !t.Solid(x - 1.2f, b + .3f) || !t.Solid(x + 1.2f, b + .3f))) continue;      // walls have no roots, and none may hang past an edge
                    var h = Art.Make("RootBeard", low, props, new Vector3(x, b + .12f, R(.7f, 2.4f)), R(.45f, .95f), false); h.transform.localRotation = Quaternion.Euler(0, R(-30, 30), 0) * Art.Flip; deco.Add((h.transform, new Vector2(x, b + .55f), false));
                }

            // What carries the upper levels. Everything here is mirrored like the ground itself
            var stoneMat = Masonry; var chain = Art.Foliage("chain", 0, 0);
            for (int side = 0; side < 2; side++)
            {
                float X(float x) => side == 0 ? x : Terrain.Width - x;
                foreach (var p in map.piers)
                {
                    // The shaft goes on into the ground as its footing, so it never hangs in the air when someone digs beside it
                    float foot = p[1]; while (foot > p[1] - 7 && t.Solid(X(p[0]), foot - .6f) && t.Solid(X(p[0]) - .9f, foot - .6f) && t.Solid(X(p[0]) + .9f, foot - .6f)) foot -= .25f;
                    int n = Mathf.Max(1, Mathf.RoundToInt((p[2] - foot) / 10)); float h = (p[2] - foot) / n; for (int i = 0; i < n; i++) { var g = Art.Make("Pier", stoneMat, props, new Vector3(X(p[0]), foot + h * i, p[3])); g.transform.localScale = new Vector3(.86f, h / 10, .9f); g.transform.localRotation = Quaternion.Euler(0, (i + side) % 2 * 180, 0); }
                    if (p[2] < 50) continue; var c = Art.Make("Banner", dead, props, new Vector3(X(p[0]) + R(-.1f, .1f), p[2] - 1.6f, p[3] - .78f), R(1.05f, 1.35f)); c.transform.localRotation = Quaternion.Euler(0, 0, R(-3, 3)) * Art.Flip;
                }
                foreach (var c in map.chains)
                {
                    // Hang it from something: move aside until there is ground at the upper end
                    float cx = X(c[0]); for (int i = 0; i < 13; i++) { float d = (i + 1) / 2 * .2f * (i % 2 == 0 ? 1 : -1); if (!t.Solid(cx + d - .15f, c[2]) || !t.Solid(cx + d + .15f, c[2]) || !(t.Solid(cx + d, c[1] - .3f) || t.Solid(cx + d, c[1] - .1f) || t.Solid(cx + d, c[1] + .1f))) continue; cx += d; break; }
                    int n = Mathf.Max(1, Mathf.RoundToInt((c[2] - c[1]) / 4)); float l = (c[2] - c[1]) / n; for (int i = 0; i < n; i++) Art.Make("Chain", chain, props, new Vector3(cx, c[2] - i * l, 1.7f)).transform.localScale = new Vector3(1, l / 4, 1);
                }
                foreach (var b in map.bridges)
                {
                    float Y(float x) { float u = Mathf.Clamp01((x - b[0]) / (b[2] - b[0])); return b[1] + (b[3] - b[1]) * u - b[4] * 4 * u * (1 - u); } int n = Mathf.Max(1, Mathf.RoundToInt((b[2] - b[0]) / 2.4f)); float w = (b[2] - b[0]) / n; if (side == 1 && b[2] > 57) continue; Bay last = null;
                    for (int i = 0; i < n; i++) { float x0 = b[0] + i * w, x1 = x0 + w; if (side == 1) (x0, x1) = (Terrain.Width - x1, Terrain.Width - x0); float y0 = Y(side == 1 ? Terrain.Width - x0 : x0), y1 = Y(side == 1 ? Terrain.Width - x1 : x1); var g = Art.Make("Rail", dead, props, new Vector3(x0, y0 - .02f, 3.1f)); g.transform.localScale = new Vector3(w / 2.4f, 1, 1); g.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(y1 - y0, w) * Mathf.Rad2Deg) * Art.Flip; if (map.arena != Arenas.Castles) { deco.Add((g.transform, new Vector2(x0 + .15f, y0), false)); continue; }
                        var o = Art.Make("Rail", dead, props, new Vector3(x1, y1 - .02f, 3.1f)); o.transform.localScale = g.transform.localScale; o.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(y1 - y0, w) * Mathf.Rad2Deg) * Quaternion.Euler(0, 180, 0) * Art.Flip;      // the same piece the other way round: a post for the end of the rope
                        var bay = new Bay { rail = g.transform, end = o.transform, a = new Vector2(x0 + .15f, y0), b = new Vector2(x1 - .15f, y1) }; if (side == 1) bay.next = last; else if (last != null) last.next = bay; last = bay; bays.Add(bay);
                    }
                }
            }
            Ropes(); foreach (var p in map.pads) pads.Add((Art.Make("Pad", Art.Toon("pad", .02f), props, new Vector3(p.x, p.y - .02f, .3f)).transform, 0));
            if (!Resources.Load<GameObject>("Art/Models/under"))         // plain light until the tunnels have their own dressing
                foreach (var l in map.lamps) Glow(new Vector3(l.x, l.y - .5f, 1), new Color(1, .62f, .28f), 11, 13);
            critters = new Critters(live, s.terrain, bloom, perch, crowns);
        }
        /// <summary>Sealed rooms look like solid masonry until someone breaks in.</summary>
        void Cover() { foreach (var v in s.map.vaults) covers.Add(v); }

        void Fell()
        {
            for (int i = covers.Count - 1; i >= 0; i--) { var v = covers[i]; if (World.VaultSealed(s.terrain, s.map, v)) continue; fx.Debris(U(v) + Vector2.up * .7f, 2, 26, Mat.Brick); fx.Dust(U(v), 1.6f, Pale(U(v)), 8); ground.Cover(v, false); covers.RemoveAt(i); }
            for (int i = 0; i < s.fx.Count; i++) if (s.fx[i].type == Ev.TerrainOp && s.fx[i].op.kind == OpKind.Carve) critters.Scare(U(s.fx[i].op.Pos), s.fx[i].op.Radius);
            Roots(); Ropes(); UnderFell();
        }
        /// <summary>Plants whose ground is gone go with it.</summary>
        void Roots()
        {
            for (int i = deco.Count - 1; i >= 0; i--) { var (t, f, big) = deco[i]; var gr = s.terrain; bool torn = rooted.Contains(t) && !(gr.Solid(f.x - .6f, f.y - .75f) && gr.Solid(f.x + .6f, f.y - .75f)); if (!torn && (gr.Solid(f.x, f.y - .22f) || gr.Solid(f.x, f.y - .45f))) continue; if (big)      // a tree falls as soon as one side of its roots hangs free
                fx.Debris(f + Vector2.up * 1.1f, .9f, 9, Mat.Wood); critters.Leaves(new Vector3(f.x, f.y + (big ? 2.6f : .4f), 1), big ? 16 : 3); Destroy(t.gameObject); deco.RemoveAt(i); }
        }

        /// <summary>A bay of a rope rail stands as long as the bridge under it is whole, and every rope that is left ends at a post.</summary>
        void Ropes()
        {
            bool Holds(Bay q) { for (int i = 0; i <= 8; i++) { var p = Vector2.Lerp(q.a, q.b, i / 8f); if (!s.terrain.Solid(p.x, p.y - .22f) && !s.terrain.Solid(p.x, p.y - .45f)) return false; } return true; }
            foreach (var q in bays) if (!q.gone && !Holds(q)) { q.gone = true; q.rail.gameObject.SetActive(false); fx.Debris((q.a + q.b) / 2 + Vector2.up * .5f, .5f, 5, Mat.Wood); }
            foreach (var q in bays) q.end.gameObject.SetActive(!q.gone && (q.next == null || q.next.gone));
        }

        void WorldTick(float dt)
        {
            float tm = Time.time; critters.Tick(dt, focus);
            for (int i = 0; i < pads.Count; i++) { var (t, v) = pads[i]; v = Mathf.MoveTowards(v, 0, dt * 3); t.localScale = new Vector3(1, 1 + .5f * v * Mathf.Cos(v * 14) + .12f * Mathf.Sin(tm * 4 + i), 1); pads[i] = (t, v); }
        }
    }
}

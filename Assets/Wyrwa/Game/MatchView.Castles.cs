using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>
    /// The dressing of the castles, and the two flags. Stone frames, banners and shields hang on the far wall, which nothing breaks;
    /// what stands on a floor goes when the floor goes. Everything is behind the play line and mirrored like the map itself.
    /// </summary>
    public sealed partial class MatchView
    {
        readonly FlagView[] flags = new FlagView[2]; readonly FlagDrop[] drops = new FlagDrop[2]; readonly Lamp[] flagLamp = new Lamp[2]; readonly float[] trail = new float[2]; readonly List<(MeshFilter m, string name, int team)> colours = new List<(MeshFilter, string, int)>(); int blueTeam = -1;
        Material masonry; Material Masonry { get { if (!masonry) { masonry = new Material(ground.Material); masonry.SetFloat("_Prop", (int)Mat.Brick); masonry.SetFloat("_Back", 0); } return masonry; } }
        /// <summary>The same stone, dressed and scrubbed: frames, the hearth, the stands of the flags.</summary>
        Material dressed; Material Dressed { get { if (!dressed) { dressed = new Material(Masonry); var c = look0.stone * 1.55f; c.a = .9f; dressed.SetColor("_Stone", c); dressed.SetFloat("_Moss", .15f); } return dressed; } }
        /// <summary>Open air in front of a castle's own far wall.</summary>
        bool Walled(float x, float y) => s.map.keep != null && s.map.keep[Terrain.Idx(Mathf.Clamp(Mathf.RoundToInt(x * 4), 0, Terrain.NX - 1), Mathf.Clamp(Mathf.RoundToInt(y * 4), 0, Terrain.NY - 1))] >= 128;

        void Castles()
        {
            if (s.map.keep == null || s.map.arena != Arenas.Castles) return; var cloth = Art.Foliage("cloth", 1.5f, .25f); var tail = Art.Foliage("pennant", 3.4f, .4f); const float Wall = 3.46f;
            for (int side = 0; side < 2; side++)
            {
                int team = side; float f = side == 0 ? 1 : -1; float X(float x) => side == 0 ? x : Terrain.Width - x;
                Transform Put(string m, Material mat, float x, float y, float z, float scale = 1, float turn = 0, bool shadow = false) { var g = Art.Make(m, mat, props, new Vector3(X(x), y, z), scale, shadow); g.transform.localRotation = Quaternion.Euler(0, turn * f, 0) * Art.Flip; return g.transform; }
                Transform Team(string m, Material mat, float x, float y, float z, float scale = 1, float turn = 0) { var g = Put(m + "0", mat, x, y, z, scale, turn); colours.Add((g.GetComponent<MeshFilter>(), m, team)); return g; }
                // Things on a floor; mirrored ones are turned round instead of flipped, so their light stays right
                void Stand(string m, Material mat, float x, float y, float z, float scale = 1, float turn = 0, bool shadow = true) { if (!Floor(X(x), y + .8f, 2.6f, out float at)) return; bool grass = z > .75f && Top(X(x), at + .5f, out _, out bool moss) && moss; var g = Put(m, mat, x, at - .06f + (grass ? TerrainView.Rise(X(x), at, z) : 0), z, scale, 0, shadow); g.localRotation = Quaternion.Euler(0, side == 0 ? turn : 180 - turn, 0) * Art.Flip; deco.Add((g, new Vector2(X(x), at), true)); }

                foreach (var w in s.map.windows)
                {
                    string kind = w[2] > 1.5f ? "WinTall" : w[2] > 1 ? "WinTower" : w[2] > .8f ? "WinPair" : w[2] > .6f ? "WinTurret" : "WinSlit"; Put(kind, Dressed, w[0], w[1], Wall); if (kind == "WinTall") Put("WinTallBars", Iron, w[0], w[1], Wall);
                }
                Put("WinGate", Dressed, 31, 29, Wall); Put("Portcullis", Iron, 31, 29, Wall + .1f);
                foreach (var b in s.map.banners)
                {
                    bool lng = b[2] > 3.8f; float k = b[2] / (lng ? 4.4f : 3.3f), at = b[4] - .22f; Team(lng ? "BannerLong" : "BannerShort", cloth, b[0], b[1] - .03f, at, k); Put("BannerRod", Iron, b[0], b[1], at + .02f, k);
                }
                // pennants on the two turrets: from afar they tell whose castle it is
                foreach (var (x, y, k) in new[] { (3.7f, 57.1f, 1.15f), (32.9f, 46.1f, .72f) }) { Put("Spire", Iron, x, y, Wall + .35f, k); Team("Pennant", tail, x, y + 1.92f * k, Wall + .35f, k * .96f).localRotation = Art.Flip; }

                // the great hall: a fire, a shield over it, casks
                var h = Put("Hearth", Dressed, 12.6f, 28, Wall - .18f); Put("HearthLogs", Iron, 12.6f, 28.04f, Wall - .22f); var fire = new Vector3(X(12.6f), 28.36f, Wall - .30f); Quad(Air("flame", 1), props, fire + new Vector3(-.28f, .46f, 0), 1.0f, 1.15f); Quad(Air("flame", 1), props, fire + new Vector3(.30f, .40f, -.05f), .85f, .95f); hot.Add(fire); Glow(fire + new Vector3(0, .6f, -1.4f), Hex(0xFF8A34), 12, 30);
                Team("Trophy", Iron, 12.6f, 33.15f, Wall - .14f, .72f); Stand("Barrels", Wood, 4.3f, 28.2f, 2.5f, 1, -12); Stand("Rack", Wood, 6.7f, 36.2f, 2.8f, .85f, 10); Stand("Rack", Wood, 4.6f, 44.2f, 2.7f, .95f, -14); Stand("Barrels", Wood, 11.3f, 44.2f, 2.6f, .92f, 25);
                // yard, gatehouse and cellar
                Stand("Winch", Wood, 30.4f, 36.2f, 2.5f, 1.0f, 24); Stand("Barrels", Wood, 19.7f, 28.2f, 2.5f, .95f, 40); Stand("Barrels", Wood, 9.6f, 17.2f, 2.5f, 1, 15); Stand("Rack", Wood, 24.7f, 17.2f, 2.8f, .95f, -8); Stand("Barrels", Wood, 31.8f, 17.2f, 2.6f, .9f, -30);
                Chained(new Vector2(X(36.05f), 35.3f), new Vector2(X(39.25f), 28.05f));
                // the field, where the last attack broke
                if (side == 0) Stand("Catapult", Wood, 53.3f, 51.4f, 2.5f, .80f, 8); else { Stand("Cart", Art.Foliage("relic", 1, 0), 53.2f, 51.4f, 2.1f, 1.05f, 14); Stand("LostWheel", Wood, 51.2f, 51.4f, 1.9f, .95f, 20); }
                Stand("Stakes", Wood, 43.9f, 27.6f, 2.0f, 1, 22); Stand("Arrows", Wood, 46.3f, 27.4f, 1.35f, 1, 0, false); Stand("Fallen", Iron, 53.3f, 30.0f, 1.9f, .9f, 10); Stand("LostWheel", Wood, 40.9f, 28.2f, 2.3f, .8f, 25); Stand("Arrows", Wood, 52.0f, 29.4f, 1.7f, .95f, 200, false); Stand("Stakes", Wood, 50.7f, 28.8f, 2.9f, .85f, -30);
                Stand("Arrows", Wood, 14.2f, 51.2f, 1.6f, .9f, 30, false); Stand("Rack", Wood, 10.6f, 51.2f, 2.75f, .9f, 8);
            }
            if (s.map.arena == Arenas.Castles) for (int t = 0; t < 2; t++) { var at = U(s.map.flagBase[t]); flags[t] = FlagView.Create(t, new Vector3(at.x, at.y, 1.35f), Dressed, props); flagLamp[t] = Glow(new Vector3(at.x, at.y + 3, -.6f), Color.white, 8.5f, 10, .4f); at = U(s.map.flagDrop[t]); drops[t] = FlagDrop.Create(t, new Vector3(at.x, at.y, 1.2f), Dressed, props); }
            Colours();
        }
        /// <summary>A taut chain between two points.</summary>
        void Chained(Vector2 a, Vector2 b)
        {
            var m = Art.Foliage("chain", 0, 0); var d = b - a; int n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 4)); float l = d.magnitude / n; var turn = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90);
            for (int i = 0; i < n; i++) { var g = Art.Make("Chain", m, props, new Vector3(a.x + d.x * i / n, a.y + d.y * i / n, 2.7f)).transform; g.localRotation = turn * Art.Flip; g.localScale = new Vector3(1.15f, l / 4, 1.15f); deco.Add((g, b, false)); }
        }
        /// <summary>Own colours are blue at every screen, so the cloth in the castles is dyed for whoever looks.</summary>
        void Colours() { int b = s.Side(0) == 0 ? 0 : 1; if (b == blueTeam) return; blueTeam = b; foreach (var (m, name, team) in colours) if (m) m.sharedMesh = Art.Mesh(name + (team == b ? "0" : "1")); }

        void Flags(float dt)
        {
            if (!flags[0]) return; Colours();
            for (int t = 0; t < 2; t++)
            {
                ref var f = ref s.flags[t]; var v = flags[t]; int side = s.Side(t); Transform body = null; int facing = 1; Vector2 speed = default; bool carried = f.state == FlagState.Carried && f.by >= 0 && f.by < heroes.Length && heroes[f.by];
                if (carried) { ref var p = ref s.players[f.by]; body = heroes[f.by].transform; facing = p.facing >= 0 ? 1 : -1; speed = U(p.vel); }
                v.Pose(f, side, body, facing, speed, dt);
                // The place beside a stand calls while its team carries the other flag and its own is at home
                drops[t].Pose(side, s.flags[1 - t].state == FlagState.Carried, f.state == FlagState.Home, dt);
                var q = flagLamp[t]; var c = Art.Team[side]; q.l.color = Color.Lerp(c, Color.white, .18f); var m = v.Middle; q.l.transform.position = new Vector3(m.x, m.y - .4f, -.7f);
                if (!carried || (trail[t] -= dt) > 0 || speed.sqrMagnitude < 9) continue; trail[t] = .07f; c.a = 1; Mote(m + new Vector3(Random.Range(-.7f, .1f) * Mathf.Sign(speed.x), Random.Range(-.6f, .7f), 0), new Vector3(speed.x * .12f, Random.Range(-.8f, .3f), 0), Random.Range(.07f, .13f), Random.Range(.4f, .9f), c);
            }
        }
        void FlagEvent(in GameEvent e, Vector2 at, float close, bool mine)
        {
            int team = Mathf.Clamp(e.b, 0, 1); var c = Art.Team[s.Side(team)]; var home = U(e.type == Ev.FlagScored ? s.map.flagDrop[team] : s.map.flagBase[team]); var up = Vector2.up;
            switch (e.type)
            {
                case Ev.FlagTaken: fx.Sparkle(at + up * 1.6f, c, 22); if (e.kind == 1) fx.Dust(home, 1.1f, Pale(home), 5); if (mine) fx.Shake(.10f, up); break;
                case Ev.FlagDropped: fx.Dust(at, 1, Pale(at), 6); fx.Sparkle(at + up * .9f, c, 9); break;
                case Ev.FlagHome: fx.Sparkle(at + up * 1.2f, c, 14); fx.Sparkle(home + up * 1.8f, c, 20); break;
                case Ev.FlagScored:
                    if (drops[team]) drops[team].Cheer();
                    for (int i = 0; i < 3; i++) fx.Sparkle(home + new Vector2((i - 1) * .9f, 1 + i % 2 * 1.4f), i == 1 ? new Color(1, .80f, .40f) : c, 24); fx.Clang(home); fx.Shake(.30f * close, up); if (close > .5f) fx.Freeze(.035f);
                    for (int i = 0; i < 60; i++) { var k = i % 3 == 0 ? new Color(1, .74f, .30f, 1) : new Color(c.r, c.g, c.b, 1); Mote(new Vector3(home.x + Random.Range(-1.6f, 1.6f), home.y + Random.Range(.4f, 1.4f), Random.Range(-.6f, 1.6f)), new Vector3(Random.Range(-3.2f, 3.2f), Random.Range(2.5f, 8), Random.Range(-1f, 1)), Random.Range(.08f, .17f), Random.Range(.8f, 2.0f), k); } break;
            }
        }
    }
}

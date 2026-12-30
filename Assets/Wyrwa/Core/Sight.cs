using System;
using System.Collections.Generic;

namespace Wyrwa
{
    /// <summary>
    /// The one rule for "A sees B". Bots use it for everything they know about opponents, and the red arrow uses it
    /// to decide whether a team mate sees someone. It asks the terrain every time, so a blown hole opens the view.
    /// </summary>
    public static class Sight
    {
        /// <summary>About what the camera shows around a hero on a wide phone (MatchView.Cam), measured centre to centre.</summary>
        public const float HalfWidth = 19f, HalfHeight = 11f;
        const float Eye = 1.35f;
        static readonly float[] body = { 0.85f, 1.45f, 0.3f };        // chest, head, legs: one of them in the open is enough

        public static bool InRange(V2 a, V2 b) => Math.Abs(a.x - b.x) <= HalfWidth && Math.Abs(a.y - b.y) <= HalfHeight;

        public static bool Clear(Terrain t, V2 from, V2 to)
        {
            var d = to - from; t.Ray(from, d.Norm, d.Len, out bool hit); return !hit;
        }

        public static bool Sees(Terrain t, in PlayerState a, in PlayerState b) => Sees(t, a, b, out _);

        /// <param name="at">The part of B that is in the open.</param>
        public static bool Sees(Terrain t, in PlayerState a, in PlayerState b, out V2 at)
        {
            at = b.Center; if (!a.used || !b.used || !a.alive || !b.alive || !InRange(a.pos, b.pos)) return false;
            var eye = a.pos + new V2(0, Eye);
            float tall = b.High / Tune.Height; foreach (float h in body) { at = b.pos + new V2(0, h * tall); if (Clear(t, eye, at)) return true; }
            at = b.Center; return false;
        }
    }

    /// <summary>
    /// What the team mates of one player see right now. Works on the plain player list, so it gives the same answer
    /// on the host and on a phone that joined over wifi. An opponent nobody sees is never in the list.
    /// </summary>
    public sealed class AllySight
    {
        /// <summary>A sighting stays this long after it ends, against flicker. Its position stands still meanwhile.</summary>
        public const float Hold = 0.2f;
        public struct Mark { public int ally, enemy; public V2 pos; public float left; }
        public readonly List<Mark> marks = new List<Mark>();          // at most one per opponent

        /// <param name="shown">The players as drawn, for a smooth arrow. Who sees whom is always decided by the first list.</param>
        public void Update(Terrain t, PlayerState[] players, int me, float dt, PlayerState[] shown = null)
        {
            if (me < 0 || me >= players.Length || !players[me].used) { marks.Clear(); return; }
            byte team = players[me].team;
            for (int k = 0; k < players.Length; k++)
            {
                int i = marks.FindIndex(m => m.enemy == k);
                if (!players[k].used || !players[k].alive || players[k].team == team || Heroes.All[players[k].hero].boss) { if (i >= 0) marks.RemoveAt(i); continue; }
                int by = -1; float best = 1e9f;                       // the nearest team mate who sees him, but do not jump between two
                for (int j = 0; j < players.Length; j++)
                {
                    if (j == me || players[j].team != team || !Sight.Sees(t, players[j], players[k])) continue;
                    float d = (players[j].pos - players[k].pos).Len - (i >= 0 && marks[i].ally == j ? 3 : 0); if (d < best) { best = d; by = j; }
                }
                if (by >= 0) { var m = new Mark { ally = by, enemy = k, pos = (shown ?? players)[k].Center, left = Hold }; if (i >= 0) marks[i] = m; else marks.Add(m); }
                else if (i >= 0) { var m = marks[i]; m.left -= dt; if (m.left <= 0 || !players[m.ally].alive) marks.RemoveAt(i); else marks[i] = m; }
            }
        }
    }
}

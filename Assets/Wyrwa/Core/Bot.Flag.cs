using System;

namespace Wyrwa
{
    /// <summary>
    /// What a bot does in capture the flag. It decides which place to go to and whether that is more important than a fight; the rest of Bot stays the same.
    /// Where the flags are everybody may know, so this file reads World.flags. It never reads an opponent.
    /// </summary>
    public sealed partial class Bot
    {
        /// <summary>He has something to do that does not wait: keep running and shoot on the way.</summary>
        bool errand;
        /// <summary>Way across the map for this life, as a place in MapData.ways, -1 when he has passed it. guard: this life he stays at home.</summary>
        int way = -1; bool guard, fresh = true;
        V2 post; float postLeft;

        /// <summary>How long he has been hanging about in each piece of the map (4 x 4 units) lately. Paths through such places cost more, so he does not run in circles for ever.</summary>
        readonly float[] bore = new float[28 * 16];

        void NewLife() { fresh = true; errand = false; Array.Clear(bore, 0, bore.Length); }
        /// <summary>For tests: this way, and never as a guard.</summary>
        public void Force(int w) { way = w; guard = fresh = false; }
        public string Report() { string s = $"goal ({goal.x:0},{goal.y:0}) {(errand ? "errand " : "")}step {step}:"; for (int i = Math.Max(0, step - 1); i < Math.Min(path.Count, step + 9); i++) s += $" {path[i].x:0},{path[i].y:0}"; return s; }
        /// <summary>He has been trying to get through here for a while: the hole must be too small, so he shoots at its edges.</summary>
        bool Tight(in PlayerState p) => bore[M.Clamp((int)p.pos.y >> 2, 0, 15) * 28 + M.Clamp((int)p.pos.x >> 2, 0, 27)] > 3.5f;
        float Bore(int x, int y) { float b = bore[(y >> 2) * 28 + (x >> 2)]; return b > 3 ? Math.Min(b - 3, 12) * 0.7f : 0; }

        /// <summary>Changes the goal that Choose has set.</summary>
        void FlagGoal(World w, in PlayerState p)
        {
            errand = false; if (!w.mode.Flags) return; for (int i = 0; i < bore.Length; i++) bore[i] *= 0.975f; if (Math.Abs(goal.x - p.pos.x) + Math.Abs(goal.y - p.pos.y) > 5) bore[M.Clamp((int)p.pos.y >> 2, 0, 15) * 28 + M.Clamp((int)p.pos.x >> 2, 0, 27)] += 0.4f;
            int t = p.team, foe = 1 - t; ref var own = ref w.flags[t]; ref var his = ref w.flags[foe]; V2 home = w.map.flagBase[t], prize = w.map.flagBase[foe];
            if (fresh) { fresh = false; way = w.map.ways.Count > 0 ? rng.Range(0, rng.Value < 0.75f ? Math.Min(3, w.map.ways.Count) : w.map.ways.Count) : -1; guard = !Mate(w, t, true) && rng.Value < 0.28f; }
            float fight = target >= 0 && eyes.Sees(target) ? (eyes.Seen(target).pos - p.pos).Len : 99;

            if (p.flag)
            {   // home, by a way of his own, to the place beside the stand. While his own flag is gone he waits near by
                hasCrate = false; errand = true; home = w.map.flagDrop[t];
                if (own.state == FlagState.Home || (home - p.pos).Len > 9) { goal = Via(w, p, home, foe); return; }
                errand = fight > 8; goal = Post(w, home, 7); return;
            }
            if (own.state == FlagState.Dropped && Nearest(w, t, own.pos)) { hasCrate = false; errand = (own.pos - p.pos).Len < 14 || fight > 7; goal = own.pos; return; }
            if (own.state == FlagState.Carried && (his.state != FlagState.Home || guard || Nearest(w, t, own.pos)))
            {   // after the thief: straight at him when he is near, otherwise to where he has to pass
                hasCrate = false; var at = own.pos; float far = (at - p.pos).Len, run = (at - prize).Len, cut = (p.pos - prize).Len;
                goal = far < 16 || run < 14 || cut > run ? at : prize; errand = fight > 9; return;
            }
            if (his.state == FlagState.Dropped && Nearest(w, t, his.pos)) { hasCrate = false; errand = (his.pos - p.pos).Len < 14 || fight > 7; goal = his.pos; return; }
            if (hasCrate) return;
            if (his.state == FlagState.Carried)
            {   // a friend has it: go with him
                var at = his.pos; goal = (at - p.pos).Len > 5 ? at : target >= 0 ? eyes.Seen(target).pos : at; errand = (at - p.pos).Len > 10 && fight > 9; return;
            }
            if (guard) { if (target >= 0 && (eyes.Seen(target).pos - home).Len < 24) return; goal = Post(w, home, 11); return; }
            // off to the castle over there. Somebody in the way is worth a fight, but the flag comes first when it is close
            float left = (prize - p.pos).Len; errand = left < 16 || fight > 7 && rng.Value < 0.6f; if (fight < 9 && !errand) return; goal = Via(w, p, prize, t);
        }

        /// <summary>First to the middle of the map by his own way, then to the end. from: the team whose half he comes from.</summary>
        V2 Via(World w, in PlayerState p, V2 end, int from)
        {
            if (way < 0 || way >= w.map.ways.Count) return end; var q = w.map.ways[way]; bool past = from == 0 ? p.pos.x > q.x - 4 : p.pos.x < q.x + 4;
            return past ? end : q;
        }
        /// <summary>A place to stand near home. Another one every few seconds.</summary>
        V2 Post(World w, V2 home, float r)
        {
            postLeft -= 0.4f; if (postLeft > 0 && (post - home).Len < r + 3) return post; postLeft = 4 + 5 * rng.Value; post = home;
            for (int n = 0; n < 5; n++) if (w.RandomStand(out var c, M.Clamp(home.x - r, 3, Terrain.Width - 3), M.Clamp(home.x + r, 3, Terrain.Width - 3), home.y - 6, home.y + 5)) { post = c; if ((c - home).Len > 2.5f) break; }
            return post;
        }
        /// <summary>Of all bots of his team without a flag he is the closest. People are left out: nobody knows what they are up to.</summary>
        bool Nearest(World w, int team, V2 at)
        {
            float mine = (w.players[me].pos - at).Len;
            for (int k = 0; k < w.players.Length; k++) if (k != me && w.players[k].used && w.players[k].alive && w.players[k].bot && w.players[k].team == team && !w.players[k].flag && (w.players[k].pos - at).Len < mine - (k < me ? 0 : 0.01f)) return false;
            return true;
        }
        /// <summary>Another bot of his team already stays at home.</summary>
        bool Mate(World w, int team, bool home) { for (int k = 0; k < w.players.Length; k++) if (k != me && w.players[k].alive && w.players[k].team == team && w.BotAt(k) is Bot b && b.guard == home) return true; return false; }
    }

    public sealed partial class World { public Bot BotAt(int k) => players[k].bot ? bots[k] : null; }
}

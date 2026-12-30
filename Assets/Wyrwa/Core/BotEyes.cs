using System;

namespace Wyrwa
{
    /// <summary>
    /// Everything one bot knows about opponents. A bot must never read an opponent from World.players itself: it asks here,
    /// and here an opponent is copied only while Sight.Sees him. Afterwards the copy stands still, and is soon forgotten.
    /// </summary>
    public sealed class BotEyes
    {
        /// <summary>Seconds an opponent is remembered where he was last seen, and seconds a passing rocket is worth a look.</summary>
        public const float Remember = 5f, Curious = 4f;
        const float Never = 1e6f;
        readonly PlayerState[] seen = new PlayerState[Tune.MaxPlayers]; readonly float[] ago = new float[Tune.MaxPlayers];
        float clueLeft, roamLeft; V2 clue, roam; int lastRocket = -1;

        public BotEyes() { Forget(); }
        public void Forget() { for (int i = 0; i < ago.Length; i++) ago[i] = Never; clueLeft = roamLeft = 0; }

        /// <summary>In sight at this moment.</summary>
        public bool Sees(int k) => ago[k] == 0;
        /// <summary>In sight, or seen a moment ago.</summary>
        public bool Knows(int k) => ago[k] < Remember;
        public float Ago(int k) => ago[k];
        /// <summary>The opponent as he was when last seen.</summary>
        public PlayerState Seen(int k) => seen[k];

        /// <summary>Call once a tick. True when somebody has just come into sight.</summary>
        public bool Look(World w, int me)
        {
            var p = w.players[me]; bool news = false; clueLeft -= Tune.Dt; roamLeft -= Tune.Dt;
            for (int k = 0; k < ago.Length; k++)
            {
                if (!w.players[k].used || w.players[k].team == p.team) continue;
                if (!w.players[k].alive) { ago[k] = Never; continue; }               // everyone reads that in the kill list
                if (Sight.Sees(w.terrain, p, w.players[k])) { news |= ago[k] > 0; seen[k] = w.players[k]; ago[k] = 0; clueLeft = 0; continue; }
                ago[k] += Tune.Dt; if ((seen[k].pos - p.pos).LenSq < 4) ago[k] = Never;      // been there, nobody home
            }
            // A rocket flying past in plain view shows the direction it came from, not who fired it or from where
            foreach (var r in w.rockets)
                if (r.id != lastRocket && w.players[r.owner].team != p.team && Sight.InRange(p.pos, r.pos) && Sight.Clear(w.terrain, p.Center, r.pos))
                { lastRocket = r.id; clue = r.pos - r.vel.Norm * 9; clue = new V2(M.Clamp(clue.x, 2, Terrain.Width - 2), M.Clamp(clue.y, 2, Terrain.HeightU - 4)); clueLeft = Curious; }
            return news;
        }

        /// <summary>Where to go when no opponent is known: towards the last clue, otherwise on patrol.</summary>
        public V2 Wander(World w, in PlayerState p)
        {
            if (clueLeft > 0) { roamLeft = 0; return clue; }
            if (roamLeft > 0 && (roam - p.pos).LenSq > 9) return roam;
            roamLeft = 12; roam = p.pos; float best = -1;
            for (int n = 0; n < 4; n++) if (w.RandomStand(out var c)) { float d = (c - p.pos).Len; if (d > 40) d = 80 - d; if (d > best) { best = d; roam = c; } }
            return roam;
        }
    }
}
